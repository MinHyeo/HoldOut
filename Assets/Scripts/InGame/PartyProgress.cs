using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;

public class PartyProgress : NetworkBehaviour
{
    private float _maxExp = 100f;
    public float MaxExp => _maxExp;
    public NetworkVariable<float> PartyExp = new(0);
    public NetworkVariable<int> Level = new(1);
    public NetworkVariable<float> TotalExp = new(0);

    private readonly HashSet<ulong> _chosenClients = new();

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
    }

    public void AddProgressExp(float exp)
    {
        if (IsServer == false)
            return;

        PartyExp.Value += exp;
        TotalExp.Value += exp;
        Debug.Log($"경험치 획득 : {exp}");
        if(PartyExp.Value >= _maxExp)
        {
            Level.Value++;
            PartyExp.Value -= _maxExp;
            GameManager.Instance.MatchState.IsRoundPaused.Value = true;
        }
    }

    public bool HasChosen(ulong clientId) => _chosenClients.Contains(clientId);

    public void NotifyUpgradeChosen(ulong clientId)
    {
        if (IsServer == false)
            return;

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
        GameManager.Instance.MatchState.IsRoundPaused.Value = false;
    }
}