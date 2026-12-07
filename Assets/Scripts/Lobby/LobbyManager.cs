using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using UnityEngine;

public class LobbyManager : SingletonBase<LobbyManager>
{
    // 상수
    private const int _maxPlayer = 3;
    private const string _environment = "projuction";
    private const string _joinCodeKey = "JoinCode";
    private const string _playerNameKey = "PlaayerName";
    private const float _heartbeatInterval = 20;

    // 상태
    private string _playerId => AuthenticationService.Instance.PlayerId;
    private Lobby _currentLobby;
    private ILobbyEvents _lobbyEvents;
    private bool _isBusy;
    private Coroutine _heartbeat;

    public Lobby CurrentLobby => _currentLobby;
    public string LocalPlayerName { get; private set; }

    public event Action OnRoomChanged;

    // 의도하지 않은 연결 종료(방장 종료, 입장 거부, 네트워크 끊김) 시 UI를 로비로 돌리기 위한 이벤트
    public event Action OnUnexpectedDisconnect;
    // 로비 화면에 한 번 보여줄 안내 문구
    private string _pendingNotice;
    // 나가기 버튼 등으로 직접 나가는 중이면 연결 종료를 "의도된 것"으로 본다
    private bool _isLeaving;

    private async void Start()
    {
        NetworkManager.Singleton.OnClientStopped += HandleNetworkStopped;

        await UnityServices.InitializeAsync();
        await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    public async Task<bool> CreateRoom(string roomName, string playerName)
    {
        if (_isBusy)
        {
            return false;
        }
        _isBusy = true;

        try
        {
            // Relay 생성
            var data = await RelayManager.Instance.CreateRelay(_maxPlayer, "production");

            // 방 생성 옵션 설정
            var options = new CreateLobbyOptions
            {
                IsPrivate = false,
                Player = new Player(
                    id: _playerId,
                    data: new Dictionary<string, PlayerDataObject>
                    {
                        {
                            _playerNameKey,
                            new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public, playerName)
                        }
                    }
                ),
                Data = new Dictionary<string, DataObject>
                {
                    {
                        _joinCodeKey,
                        new DataObject(DataObject.VisibilityOptions.Public, data.JoinCode)
                    }
                }
            };

            _isLeaving = false;

            // 로비 생성
            Lobby lobby = await LobbyService.Instance.CreateLobbyAsync(roomName, _maxPlayer, options);
            _currentLobby = lobby;
            LocalPlayerName = playerName;
            await SubscribeLobbyEvents();

            // 연결할 곳 설정 및 Host 시작
            NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(data.IPv4Address, data.Port, data.AllocationIDBytes, data.Key, data.ConnectionData);
            NetworkManager.Singleton.StartHost();

            // 방 유지(HeartBeat)
            StartHeartbeat();

            Debug.Log("방 생성");
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Lobby] 방 생성 실패 {e.Message}");
            await LeaveRoom();
            return false;
        }
        finally
        {
            _isBusy = false;
        }
    }

    public async Task<bool> JoinRoom(string roomId, string playerName)
    {
        try
        {
            // 로비 참여
            var options = new JoinLobbyByIdOptions
            {
                Player = new Player(
                    id: _playerId,
                    data: new Dictionary<string, PlayerDataObject>
                    {
                        {
                            _playerNameKey,
                            new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public, playerName)
                        }
                    }
                ),
            };
            Lobby joinRoom = await LobbyService.Instance.JoinLobbyByIdAsync(roomId, options);
            bool isConnected = await TryConnectRoom(joinRoom, playerName);

            return isConnected;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Lobby] 방 입장 실패 {e.Message}");
            await LeaveRoom();
            return false;
        }
    }

    // 마지막 코드 입장 실패 이유 (입장 팝업에 표시)
    public string LastJoinError { get; private set; }

    public async Task<bool> JoinRoomByCode(string joinCode, string playerName)
    {
        LastJoinError = null;
        try
        {
            var options = new JoinLobbyByCodeOptions
            {
                Player = new Player(
                    id: _playerId,
                    data: new Dictionary<string, PlayerDataObject>
                    {
                        {
                            _playerNameKey,
                            new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public, playerName)
                        }
                    }
                ),
            };

            Lobby joinRoom = await LobbyService.Instance.JoinLobbyByCodeAsync(joinCode, options);
            bool isConnected = await TryConnectRoom(joinRoom, playerName);
            if (isConnected == false)
                LastJoinError = "방에 연결하지 못했습니다. 다시 시도해 주세요.";

            return isConnected;
        }
        catch (LobbyServiceException e)
        {
            Debug.LogWarning($"[Lobby] 입장 실패: {e.Reason} {e.Message}");
            LastJoinError = e.Reason switch
            {
                LobbyExceptionReason.LobbyLocked => "게임이 진행 중인 방이라 입장할 수 없습니다.",
                LobbyExceptionReason.LobbyFull => "방이 가득 찼습니다.",
                LobbyExceptionReason.LobbyNotFound or LobbyExceptionReason.InvalidJoinCode
                    or LobbyExceptionReason.ValidationError => "방을 찾을 수 없습니다. 코드를 확인해 주세요.",
                _ => "방에 입장하지 못했습니다. 다시 시도해 주세요."
            };
            return false;
        }
        catch (Exception e)
        {
            Debug.LogError(e);
            LastJoinError = "방에 입장하지 못했습니다. 다시 시도해 주세요.";
            return false;
        }
    }

    private async Task<bool> TryConnectRoom(Lobby joinRoom, string playerName)
    {
        _isLeaving = false;
        _currentLobby = joinRoom;
        LocalPlayerName = playerName;
        await SubscribeLobbyEvents();

        string relayJoinCode = null;

        // JoinCode 찾기
        if (joinRoom.Data != null && joinRoom.Data.ContainsKey(_joinCodeKey) && joinRoom.Data[_joinCodeKey] != null)
        {
            relayJoinCode = joinRoom.Data[_joinCodeKey].Value;
        }

        // 참여 실패
        if (string.IsNullOrEmpty(relayJoinCode))
        {
            Debug.Log("JoinCode가 데이터에 없습니다!");
            await LeaveRoom();
            return false;
        }

        var data = await RelayManager.Instance.JoinRelay(relayJoinCode, "production");
        NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(
            data.IPv4Address,
            data.Port,
            data.AllocationIDBytes,
            data.Key,
            data.ConnectionData,
            data.HostConnectionData);

        if (NetworkManager.Singleton.StartClient() == false)
        {
            Debug.LogError("클라이언트 시작 실패");
            await LeaveRoom();
            return false;
        }

        return true;
    }

    public async Task LeaveRoom()
    {
        _isLeaving = true;
        if (_currentLobby == null)
            return;

        StopHeartbeat();

        try
        {
            if (NetworkManager.Singleton.IsHost)
            {
                await LobbyService.Instance.DeleteLobbyAsync(_currentLobby.Id);
            }
            else
            {
                await LobbyService.Instance.RemovePlayerAsync(_currentLobby.Id, _playerId);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Lobby] 방 나가기 실패: {e.Message}");
        }

        await UnsubscribeLobbyEvents();
        _currentLobby = null;
    }

    public string ConsumeNotice()
    {
        string notice = _pendingNotice;
        _pendingNotice = null;
        return notice;
    }

    // 클라이언트: 연결이 끊기면 로비 멤버에서 빠지고 로비 화면으로 돌아간다
    private async void HandleNetworkStopped(bool wasHost)
    {
        if (wasHost || _isLeaving)
            return;

        _pendingNotice = ToNotice(NetworkManager.Singleton.DisconnectReason);

        OnUnexpectedDisconnect?.Invoke();
        await LeaveRoom();
    }

    // NGO 내부 사유는 그대로 보여주지 않고, 서버가 직접 넣은 사유(한글)만 그대로 쓴다
    private static string ToNotice(string reason)
    {
        if (string.IsNullOrEmpty(reason) || reason.StartsWith("["))
            return "연결이 끊어졌습니다.";
        if (reason.IndexOf("host", StringComparison.OrdinalIgnoreCase) >= 0)
            return "방장이 게임을 종료했습니다.";
        return reason;
    }

    // 호스트: 접속이 끊긴 플레이어를 로비 멤버에서 뺀다 (튕긴 사람이 자리를 계속 차지하지 않도록)
    public async void RemoveLobbyPlayer(string lobbyPlayerId)
    {
        if (_currentLobby == null || string.IsNullOrEmpty(lobbyPlayerId) || NetworkManager.Singleton.IsHost == false)
            return;

        try
        {
            await LobbyService.Instance.RemovePlayerAsync(_currentLobby.Id, lobbyPlayerId);
        }
        catch (Exception e)
        {
            // 이미 스스로 나간 경우 등은 무시
            Debug.Log($"[Lobby] 플레이어 정리 생략: {e.Message}");
        }
    }

    // 호스트: 게임 중에는 방을 잠가 새로 들어오지 못하게 한다
    public async void SetRoomLocked(bool isLocked)
    {
        if (_currentLobby == null || NetworkManager.Singleton.IsHost == false || _currentLobby.IsLocked == isLocked)
            return;

        try
        {
            _currentLobby = await LobbyService.Instance.UpdateLobbyAsync(_currentLobby.Id, new UpdateLobbyOptions { IsLocked = isLocked });
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Lobby] 방 잠금 변경 실패: {e.Message}");
        }
    }

    // 방 변경 시 실행될 이벤트 구독
    private async Task SubscribeLobbyEvents()
    {
        var callback = new LobbyEventCallbacks();

        callback.LobbyChanged += changes =>
        {
            if (_currentLobby == null)
                return;

            if (changes.LobbyDeleted)
            {
                _currentLobby = null;
            }
            else
            {
                changes.ApplyToLobby(_currentLobby);
            }
            OnRoomChanged?.Invoke();
        };

        _lobbyEvents = await LobbyService.Instance.SubscribeToLobbyEventsAsync(_currentLobby.Id, callback);
    }

    // 방 나가면 이벤트 구독 해체
    private async Task UnsubscribeLobbyEvents()
    {
        if (_lobbyEvents == null) return;
        try { await _lobbyEvents.UnsubscribeAsync(); } catch { }
        _lobbyEvents = null;
    }

    public async Task<List<Lobby>> GetRoomList()
    {
        try
        {
            var options = new QueryLobbiesOptions
            {
                Filters = new List<QueryFilter>
                {
                    new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT)
                },
                Order = new List<QueryOrder>
                {
                    new QueryOrder(false, QueryOrder.FieldOptions.Created)
                }
            };

            QueryResponse respones = await LobbyService.Instance.QueryLobbiesAsync(options);
            return respones.Results;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Lobby] 방 목록 조회 실패 : {e.Message}");
            return new List<Lobby>();
        }
    }

    public string GetHostName(Lobby room)
    {
        Player host = room.Players.FirstOrDefault(p => p.Id == room.HostId);
        if(host == null || host.Data.TryGetValue(_playerNameKey, out var nameData) == false)
        {
            return "???";
        }
        return nameData.Value;
    }

    // Heartbeat
    private void StartHeartbeat()
    {
        StopHeartbeat();
        _heartbeat = StartCoroutine(HeartbeatRoutine(_currentLobby.Id));
    }

    private void StopHeartbeat()
    {
        if (_heartbeat == null)
            return;
        StopCoroutine(_heartbeat);
        _heartbeat = null;
    }

    private IEnumerator HeartbeatRoutine(string lobbyId)
    {
        var wait = new WaitForSeconds(_heartbeatInterval);
        while (true)
        {
            LobbyService.Instance.SendHeartbeatPingAsync(lobbyId);
            yield return wait;
        }
    }
}
