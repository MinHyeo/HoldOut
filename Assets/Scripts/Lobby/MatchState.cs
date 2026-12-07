using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public enum GamePhase : byte
{
    Room,
    InGame,
    Result,
}

public class MatchState : NetworkBehaviour
{
    public const string RandomJobId = "Job_Random";
    private const string _defalutJobId = RandomJobId;

    public NetworkVariable<GamePhase> Phase { get; } = new(GamePhase.Room);
    public NetworkVariable<bool> IsRoundPaused = new(false);
    public NetworkVariable<double> MatchStartTime { get; } = new(0);
    // 레벨업 일시정지로 멈춘 시간 (끝난 일시정지들의 합, 진행 중인 일시정지의 시작 시각)
    public NetworkVariable<double> PausedDuration { get; } = new(0);
    public NetworkVariable<double> PauseStartTime { get; } = new(0);
    private NetworkList<RoomPlayerState> _players;
    // 서버 전용: 클라이언트 ID -> 로비 플레이어 ID (튕긴 플레이어를 로비에서 정리할 때 사용)
    private readonly System.Collections.Generic.Dictionary<ulong, string> _lobbyPlayerIds = new();

    public event Action OnPlayerChanged;

    private void Awake()
    {
        _players = new NetworkList<RoomPlayerState>();
    }

    public override void OnNetworkSpawn()
    {
        _players.OnListChanged += HandleListChanged;
        IsRoundPaused.OnValueChanged += HandleRoundPausedChanged;

        // 방장인 경우
        if (IsServer)
        {
            _players.Clear();
            _lobbyPlayerIds.Clear();
            Phase.Value = GamePhase.Room;

            NetworkManager.OnClientDisconnectCallback += HandleClientDisconnected;
        }

        // 클라이언트인 경우
        if (IsClient)
        {
            string name = LobbyManager.Instance.LocalPlayerName;
            var auth = Unity.Services.Authentication.AuthenticationService.Instance;
            string lobbyPlayerId = auth != null && auth.IsSignedIn ? auth.PlayerId : string.Empty;
            RegisterPlayerRpc(ToFixedName(name), lobbyPlayerId);
        }

        OnPlayerChanged?.Invoke();
    }

    public override void OnNetworkDespawn()
    {
        _players.OnListChanged -= HandleListChanged;
        IsRoundPaused.OnValueChanged -= HandleRoundPausedChanged;

        if (IsServer && NetworkManager != null)
        {
            NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
        }

        OnPlayerChanged?.Invoke();
    }

    // 조회
    public List<RoomPlayerState> GetPlayers()
    {
        var result = new List<RoomPlayerState>();
        foreach(var player in _players)
        {
            result.Add(player);
        }
        return result;
    }

    public bool TryGetPlayer(ulong clientId, out RoomPlayerState player)
    {
        int index = IndexOf(clientId);
        player = index >= 0 ? _players[index] : default;
        return index >= 0;
    }

    public bool IsJobTaken(ulong currentClientId, string jobId)
    {
        if (jobId == _defalutJobId)
            return false;

        foreach(var player in _players)
        {
            if(player.ClientId != currentClientId && player.JobId == jobId)
            {
                return true;
            }
        }
        return false;
    }

    public string GetPlayerName(ulong clientId)
    {
        foreach (var player in _players)
        {
            if (player.ClientId == clientId)
                return player.PlayerName.ToString();
        }
        return string.Empty;
    }

    // 클라이언트 -> 서버
    public void RequestSelectJob(string jobId)
    {
        SelectJobRpc(jobId);
    }

    public void RequestStartGame()
    {
        if (IsServer == false)
            return;

        // 이전 판의 레벨업 일시정지가 남아 있지 않도록 먼저 해제
        IsRoundPaused.Value = false;
        PausedDuration.Value = 0;
        Phase.Value = GamePhase.InGame;
        MatchStartTime.Value = NetworkManager.ServerTime.Time;
    }

    // 판이 시작된 뒤 실제로 진행된 시간 (레벨업 일시정지 시간 제외). 서버·클라이언트 모두 사용
    public double GetElapsedTime()
    {
        double now = NetworkManager.ServerTime.Time;
        double elapsed = now - MatchStartTime.Value - PausedDuration.Value;
        if (IsRoundPaused.Value)
        {
            elapsed -= now - PauseStartTime.Value;
        }
        return Math.Max(0, elapsed);
    }

    // 결과창 -> 같은 방으로 복귀. 누가 눌러도 파티 전체가 방(직업 선택 화면)으로 돌아간다.
    public void RequestReturnToRoom()
    {
        ReturnToRoomRpc();
    }

    // leavingClientId: 접속이 끊기는 중인 플레이어. 아직 목록에 남아 있을 수 있으므로 판정에서 뺀다.
    public void CheckAllDowned(ulong? leavingClientId = null)
    {
        // 이미 결과 처리된 뒤의 다운(남은 캐릭터 등)으로 결과를 다시 만들지 않는다
        if (Phase.Value != GamePhase.InGame)
            return;

        foreach (var client in NetworkManager.ConnectedClientsList)
        {
            if (client.ClientId == leavingClientId)
                continue;

            if (client.PlayerObject != null && client.PlayerObject.TryGetComponent(out CharacterHealth health)
                && health.IsDowned == false)
            {
                return;
            }
        }

        // 순서 주의: Phase가 Result로 바뀌면 CharacterSpawner가 즉시 캐릭터를 Despawn하므로
        // 캐릭터 데이터가 살아있을 때 먼저 결과를 만들어야 한다.
        GameManager.Instance.MatchResult.BuildResult(leavingClientId); // 결과 데이터 + 결과창 오픈을 RPC 하나로 전송
        IsRoundPaused.Value = false;                    // 레벨업 창이 결과창 위에 남지 않도록
        Phase.Value = GamePhase.Result;
    }

    // 서버

    // RPC
    [Rpc(SendTo.Server)]
    private void RegisterPlayerRpc(FixedString64Bytes playerName, FixedString64Bytes lobbyPlayerId, RpcParams rpcParams = default)
    {
        // 이미 플레이어 목록에 있으면 반환
        ulong sender = rpcParams.Receive.SenderClientId;
        if (IndexOf(sender) >= 0)
            return;

        if (Phase.Value != GamePhase.Room)
        {
            NetworkManager.DisconnectClient(sender, "게임이 진행 중인 방이라 입장할 수 없습니다.");
            return;
        }

        _lobbyPlayerIds[sender] = lobbyPlayerId.ToString();

        _players.Add(new RoomPlayerState
        {
            ClientId = sender,
            PlayerName = playerName,
            JobId = _defalutJobId
        });
    }

    [Rpc(SendTo.Server)]
    private void ReturnToRoomRpc(RpcParams rpcParams = default)
    {
        // 결과 화면일 때만 (여러 명이 동시에 눌러도 한 번만 처리)
        if (Phase.Value != GamePhase.Result)
            return;

        ulong sender = rpcParams.Receive.SenderClientId;
        if (IndexOf(sender) < 0)
            return;

        IsRoundPaused.Value = false;
        Phase.Value = GamePhase.Room;
    }

    [Rpc(SendTo.Server)]
    private void SelectJobRpc(string jobId, RpcParams rpcParams = default)
    {
        if (Phase.Value != GamePhase.Room)
            return;

        ulong sender = rpcParams.Receive.SenderClientId;
        int index = IndexOf(sender);
        if (index < 0)
            return;

        var player = _players[index];
        if (IsJobTaken(sender, jobId))
            return;

        player.JobId = jobId;
        _players[index] = player;
    }

    // 내부 처리
    private void HandleListChanged(NetworkListEvent<RoomPlayerState> changeEvent)
    {
        OnPlayerChanged?.Invoke();
    }

    private void HandleClientDisconnected(ulong clientId)
    {
        // 서버: 튕긴 플레이어도 로비 멤버에서 빠지도록 정리 (스스로 나간 경우엔 이미 빠져 있어 무시됨)
        if (_lobbyPlayerIds.TryGetValue(clientId, out string lobbyPlayerId))
        {
            _lobbyPlayerIds.Remove(clientId);
            LobbyManager.Instance.RemoveLobbyPlayer(lobbyPlayerId);
        }

        int index = IndexOf(clientId);

        if(index != -1)
        {
            _players.RemoveAt(index);
        }

        // 게임 중 마지막 생존자가 나가면, 남은 인원이 전원 다운인지 다시 확인해 결과로 넘긴다
        if (NetworkManager.ShutdownInProgress == false)
        {
            CheckAllDowned(clientId);
        }
    }

    private void HandleRoundPausedChanged(bool previous, bool current)
    {
        // 서버: 일시정지 시간을 기록 (일시정지를 거는 곳이 여러 군데라 여기서 한 번에 처리)
        if (IsServer && previous != current)
        {
            double now = NetworkManager.ServerTime.Time;
            if (current)
                PauseStartTime.Value = now;
            else
                PausedDuration.Value += now - PauseStartTime.Value;
        }

        if (current)
        {
            UIManager.Instance.OpenUI(UIRootType.ContentUI, UIType.LevelUpContent);
        }
        else
        {
            // 일시정지가 풀리면(전원 선택 / 판 종료 / 새 판 시작) 모든 클라이언트에서 레벨업 창을 닫는다
            UIManager.Instance.CloseUI(UIRootType.ContentUI, UIType.LevelUpContent);
        }
    }

    private int IndexOf(ulong clientId)
    {
        for (int i = 0; i < _players.Count; i++)
        {
            var player = _players[i];
            if (player.ClientId == clientId)
            {
                return i;
            }
        }
        return -1;
    }

    private static FixedString64Bytes ToFixedName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) name = "Player";
        name = name.Trim();
        if (name.Length > 100) name = name.Substring(0, 100);
        return new FixedString64Bytes(name);
    }
}