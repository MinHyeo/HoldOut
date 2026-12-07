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

    private void OnDisable()
    {
        _matchState.Phase.OnValueChanged -= HandlePhaseChanged;
    }

    private void HandlePhaseChanged(GamePhase previous, GamePhase current)
    {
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