using System.Collections.Generic;
using Unity.Services.Lobbies.Models;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;

public class RoomView : UIBase
{
    private MatchState _matchState;

    [Header("방 정보")]
    [SerializeField] private TextMeshProUGUI _roomNameText;
    [SerializeField] private TextMeshProUGUI _joinCodeText;
    [SerializeField] private UIButton _copyButton;

    [Header("플레이어 슬롯")]
    [SerializeField] private List<PlayerSlot> _playerSlotList;

    [Header("버튼")]
    [SerializeField] private UIButton _startButton;
    [SerializeField] private UIButton _selectJobButton;
    [SerializeField] private UIButton _exitJobButton;

    // 방장이 아니면 시작 버튼이 숨겨지므로, 캐릭터 선택 버튼을 가운데로 옮긴다
    private float _selectJobButtonX = float.NaN;

    private void OnEnable()
    {
        _matchState = GameManager.Instance.MatchState;
        _matchState.OnPlayerChanged += UpdatePlayerSlot;

        _roomNameText.text = LobbyManager.Instance.CurrentLobby?.Name ?? string.Empty;
        string code = LobbyManager.Instance.CurrentLobby?.LobbyCode ?? string.Empty;
        _joinCodeText.text = code;
        _copyButton.BindOnClickButtonEvent(CopyJoinCode);

        _startButton.BindOnClickButtonEvent(StartGame);
        _selectJobButton.BindOnClickButtonEvent(OpenSelectJobPopup);
        _exitJobButton.BindOnClickButtonEvent(OnClickExitButton);

        LobbyManager.Instance.OnRoomChanged += UpdatePlayerSlot;
        UpdatePlayerSlot(); 
    }

    private void OnDisable()
    {
        LobbyManager.Instance.OnRoomChanged -= UpdatePlayerSlot;
        _matchState.OnPlayerChanged -= UpdatePlayerSlot;

        _copyButton.UnBindOnClickButtonEvent(CopyJoinCode);
        _selectJobButton.UnBindOnClickButtonEvent(OpenSelectJobPopup);
        _startButton.UnBindOnClickButtonEvent(StartGame);
        _exitJobButton.UnBindOnClickButtonEvent(OnClickExitButton);
    }

    private void CopyJoinCode()
    {
        GUIUtility.systemCopyBuffer = _joinCodeText.text;
    }

    private void UpdatePlayerSlot()
    {
        List<RoomPlayerState> players = _matchState.GetPlayers();
        // 게임 시작은 방장만 할 수 있다
        bool isLocalHost = NetworkManager.Singleton.IsHost;
        _startButton.gameObject.SetActive(isLocalHost);

        var selectRect = (RectTransform)_selectJobButton.transform;
        if (float.IsNaN(_selectJobButtonX))
            _selectJobButtonX = selectRect.anchoredPosition.x;
        selectRect.anchoredPosition = new Vector2(isLocalHost ? _selectJobButtonX : 0f, selectRect.anchoredPosition.y);
        ulong localId = NetworkManager.Singleton.LocalClientId;

        for(int i = 0; i < _playerSlotList.Count; i++)
        {
            if(i < players.Count)
            {
                var player = players[i];
                string name = player.PlayerName.ToString();
                string jobId = player.JobId.ToString();
                bool isMe = player.ClientId == localId;
                bool isHost = player.ClientId == NetworkManager.ServerClientId;   // 이 슬롯의 플레이어가 방장인지

                _playerSlotList[i].SetSlot(name, jobId, isHost, isMe);
            }
            else
            {
                _playerSlotList[i].SetEmpty();   // 추가
            }
        }
    }

    private void OpenSelectJobPopup()
    {
        var uiBase = UIManager.Instance.OpenUI(UIRootType.PopupUI, UIType.JobSelectPopup);
        if(uiBase is JobSelectPopup selectPopup)
        {
            selectPopup.OnJobSelected += UpdatePlayerSlot;
        }
    }

    private void StartGame()
    {
        _matchState.RequestStartGame();
    }

    private async void OnClickExitButton()
    {
        _exitJobButton.UnBindOnClickButtonEvent(OnClickExitButton);

        await LobbyManager.Instance.LeaveRoom();

        NetworkManager.Singleton.Shutdown();

        UIManager.Instance.CloseUI(UIRootType.MainUI, UIType.RoomView);
        UIManager.Instance.OpenUI(UIRootType.MainUI, UIType.LobbyView);
    }
}