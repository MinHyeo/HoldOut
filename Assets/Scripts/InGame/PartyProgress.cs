using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;

public class PartyProgress : NetworkBehaviour
{
    [Header("레벨업 필요 경험치")]
    [SerializeField] private float _baseRequiredExp = 100f;      // 1레벨 -> 2레벨
    [SerializeField] private float _requiredExpGrowthPerLevel = 0.25f;  // 레벨마다 기본값의 25%씩 증가 (선형)

    // Level에서 계산하므로 클라이언트도 별도 동기화 없이 같은 값을 얻는다
    public float MaxExp => GetRequiredExp(Level.Value);
    public float GetRequiredExp(int level) => _baseRequiredExp * (1f + _requiredExpGrowthPerLevel * (level - 1));
    public NetworkVariable<float> PartyExp = new(0);
    public NetworkVariable<int> Level = new(1);
    public NetworkVariable<float> TotalExp = new(0);

    // 이번 레벨업에서 카드를 고른 플레이어. 서버가 쓰고 모든 클라이언트가 읽는다 (레벨업 화면의 대기 표시)
    private NetworkList<ulong> _chosenClients;
    public NetworkList<ulong> ChosenClients => _chosenClients;

    // 한 번에 여러 레벨이 오르면 카드 선택을 레벨 수만큼 차례로 진행한다
    private int _pendingLevelUps;
    // 일시정지를 푼 틱. 같은 틱에 다시 걸면 클라이언트가 해제를 못 받아 레벨업 창이 새로 열리지 않는다
    private int _resumedTick = -1;

    private void Awake()
    {
        _chosenClients = new NetworkList<ulong>();
    }

    public override void OnNetworkSpawn()
    {
        GameManager.Instance.MatchState.Phase.OnValueChanged += HandlePhaseChaged;

        if (IsServer)
        {
            NetworkManager.OnClientDisconnectCallback += HandleClientDisconnected;
        }
    }

    public override void OnNetworkDespawn()
    {
        GameManager.Instance.MatchState.Phase.OnValueChanged -= HandlePhaseChaged;

        if (IsServer && NetworkManager != null)
        {
            NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
        }
    }

    // 카드를 아직 안 고른 플레이어가 나가면, 남은 인원 기준으로 다시 확인한다
    private void HandleClientDisconnected(ulong clientId)
    {
        _chosenClients.Remove(clientId);

        if (GameManager.Instance.MatchState.IsRoundPaused.Value)
        {
            TryResumeRound(clientId);
        }
    }

    private void HandlePhaseChaged(GamePhase previous, GamePhase current)
    {
        if(current == GamePhase.InGame)
        {
            ResetPartyProgress();
        }
    }

    private void ResetPartyProgress()
    {
        if (IsServer == false)
            return;

        Level.Value = 1;
        PartyExp.Value = 0;
        TotalExp.Value = 0;
        _chosenClients.Clear();
        _pendingLevelUps = 0;
        _resumedTick = -1;
    }

    public void AddProgressExp(float exp)
    {
        // 결과창 이후(전멸 직후 처치 등)에 들어온 경험치는 무시한다
        if (IsServer == false || GameManager.Instance.MatchState.Phase.Value != GamePhase.InGame)
            return;

        PartyExp.Value += exp;
        TotalExp.Value += exp;
        Debug.Log($"경험치 획득 : {exp}");
        while (PartyExp.Value >= MaxExp)
        {
            PartyExp.Value -= MaxExp;   // 현재 레벨의 요구치를 먼저 빼고 레벨을 올린다
            Level.Value++;
            _pendingLevelUps++;
        }

        TryStartLevelUp();
    }

    private void Update()
    {
        if (IsServer && _pendingLevelUps > 0)
        {
            TryStartLevelUp();
        }
    }

    private void TryStartLevelUp()
    {
        var matchState = GameManager.Instance.MatchState;
        if (_pendingLevelUps <= 0 || matchState.IsRoundPaused.Value || matchState.Phase.Value != GamePhase.InGame)
            return;

        // 직전 선택을 끝낸 해제(false)가 클라이언트에 전달될 틈을 둔다
        if (NetworkManager.ServerTime.Tick <= _resumedTick + 1)
            return;

        _pendingLevelUps--;
        matchState.IsRoundPaused.Value = true;
    }

    public bool HasChosen(ulong clientId) => _chosenClients.Contains(clientId);

    public void NotifyUpgradeChosen(ulong clientId)
    {
        if (IsServer == false)
            return;

        if (_chosenClients.Contains(clientId) == false)
            _chosenClients.Add(clientId);
        TryResumeRound(null);
    }

    // 접속 중인 모든 플레이어(나가는 중인 플레이어 제외)가 골랐으면 일시정지를 푼다.
    // 개수 비교 대신 실제 접속자 기준으로 확인해서, 이미 나간 사람의 선택이 머릿수를 채우지 않게 한다.
    private void TryResumeRound(ulong? leavingClientId)
    {
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.ClientId == leavingClientId)
                continue;

            if (_chosenClients.Contains(client.ClientId) == false)
                return;
        }

        _chosenClients.Clear();
        _resumedTick = NetworkManager.Singleton.ServerTime.Tick;
        GameManager.Instance.MatchState.IsRoundPaused.Value = false;
    }
}