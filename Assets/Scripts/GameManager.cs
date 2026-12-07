using UnityEngine;

public class GameManager : SingletonBase<GameManager> 
{
    [SerializeField] private MatchState _matchState;
    [SerializeField] private MatchResult _matchResult;
    [SerializeField] private PartyProgress _partyProgress;

    public MatchState MatchState => _matchState;
    public MatchResult MatchResult => _matchResult;
    public PartyProgress PartyProgress => _partyProgress;

    private void OnEnable()
    {
        _matchState.Phase.OnValueChanged += HandlePhaseChanged;
    }

    private void Start()
    {
        LobbyManager.Instance.OnUnexpectedDisconnect += HandleUnexpectedDisconnect;
    }

    private void OnDisable()
    {
        _matchState.Phase.OnValueChanged -= HandlePhaseChanged;
    }

    private void OnDestroy()
    {
        if (LobbyManager.Instance != null)
            LobbyManager.Instance.OnUnexpectedDisconnect -= HandleUnexpectedDisconnect;
    }

    // 방장 종료 / 입장 거부 / 네트워크 끊김: 어떤 화면에 있었든 로비 화면으로 돌아간다 (안내 문구는 LobbyView가 표시)
    private void HandleUnexpectedDisconnect()
    {
        UIManager.Instance.CloseAllUI();
        UIManager.Instance.OpenUI(UIRootType.MainUI, UIType.LobbyView);
    }

    private void HandlePhaseChanged(GamePhase previous, GamePhase current)
    {
        // 방장: 게임 중에는 로비를 잠가서 방 코드/목록으로 새로 들어오지 못하게 한다
        if (Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsHost)
        {
            LobbyManager.Instance.SetRoomLocked(current != GamePhase.Room);
        }

        if(current == GamePhase.InGame)
        {
            UIManager.Instance.CloseUI(UIRootType.MainUI, UIType.RoomView);
            UIManager.Instance.CloseUI(UIRootType.MainUI, UIType.ResultView);
            UIManager.Instance.OpenUI(UIRootType.MainUI, UIType.HudView);
            return;
        }

        // 결과창에서 "로비로" → 모든 플레이어가 같은 방 화면으로 돌아간다
        if (previous == GamePhase.Result && current == GamePhase.Room)
        {
            UIManager.Instance.CloseUI(UIRootType.ContentUI, UIType.LevelUpContent);
            UIManager.Instance.CloseUI(UIRootType.MainUI, UIType.HudView);
            UIManager.Instance.CloseUI(UIRootType.MainUI, UIType.ResultView);
            UIManager.Instance.OpenUI(UIRootType.MainUI, UIType.RoomView);
        }
    }
}