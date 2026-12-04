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

    private void OnEnable()
    {
        _matchState = GameManager.Instance.MatchState;
        _matchState.OnPlayerChanged += UpdatePlayerSlot;

        _roomNameText.text = LobbyManager.Instance.CurrentLobby.Name;
        string code = LobbyManager.Instance.CurrentLobby.LobbyCode;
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
        ulong localId = NetworkManager.Singleton.LocalClientId;

        for(int i = 0; i < _playerSlotList.Count; i++)
        {
            if(i < players.Count)
            {
                var player = players[i];
                string name = player.PlayerName.ToString();
                string jobId = player.JobId.ToString();
                bool isMe = player.ClientId == localId;
                bool isHost = NetworkManager.Singleton.IsHost;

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