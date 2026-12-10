using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;

public struct PlayerResultData : INetworkSerializable, IEquatable<PlayerResultData>
{
    public ulong ClientId;
    public FixedString64Bytes PlayerName;
    public FixedString64Bytes JobId;
    public int KillCount;
    public float DamageDealt;
    public float ExpGained;
    public int ReviveCount;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref ClientId);
        serializer.SerializeValue(ref PlayerName);
        serializer.SerializeValue(ref JobId);
        serializer.SerializeValue(ref KillCount);
        serializer.SerializeValue(ref DamageDealt);
        serializer.SerializeValue(ref ExpGained);
        serializer.SerializeValue(ref ReviveCount);
    }

    public bool Equals(PlayerResultData other) => ClientId == other.ClientId;
}

public class MatchResult : NetworkBehaviour
{
    // 서버가 RPC로 보내준 결과를 각 클라이언트(호스트 포함)가 로컬에 보관
    private readonly List<PlayerResultData> _playerResults = new();

    public IReadOnlyList<PlayerResultData> PlayerResults => _playerResults;
    public float ElapsedTime { get; private set; }
    public int ReachedLevel { get; private set; }
    public int TotalKillCount { get; private set; }
    public float TotalExpGained { get; private set; }

    // 서버: 결과를 계산해서 모든 클라이언트에 한 번에 전송
    // excludeClientId: 접속이 끊기는 중이라 결과에서 뺄 플레이어
    public void BuildResult(ulong? excludeClientId = null)
    {
        if (IsServer == false)
            return;

        var matchState = GameManager.Instance.MatchState;
        var records = new List<PlayerResultData>();

        float elapsed = (float)matchState.GetElapsedTime();

        int totalKills = 0;

        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.ClientId == excludeClientId || client.PlayerObject == null)
                continue;

            var character = client.PlayerObject.GetComponent<Character>();
            var combat = character.GetComponent<CharacterCombat>();

            var record = new PlayerResultData
            {
                ClientId = client.ClientId,
                PlayerName = matchState.GetPlayerName(client.ClientId),
                JobId = character.JobId.Value,
                KillCount = combat.KillCount.Value,
                DamageDealt = combat.DamageDealt.Value,
                ExpGained = combat.ExpGained,
                ReviveCount = combat.ReviveCount.Value
            };

            records.Add(record);
            totalKills += record.KillCount;
        }

        int reachedLevel = GameManager.Instance.PartyProgress.Level.Value;
        float totalExp = GameManager.Instance.PartyProgress.TotalExp.Value;

        ShowResultRpc(records.ToArray(), elapsed, reachedLevel, totalKills, totalExp);
    }

    // 데이터와 "결과창 열기"를 같은 메시지로 보내서 도착 순서 문제를 없앰
    [Rpc(SendTo.ClientsAndHost)]
    private void ShowResultRpc(PlayerResultData[] players, float elapsedTime, int reachedLevel,
        int totalKillCount, float totalExpGained)
    {
        _playerResults.Clear();
        _playerResults.AddRange(players);
        ElapsedTime = elapsedTime;
        ReachedLevel = reachedLevel;
        TotalKillCount = totalKillCount;
        TotalExpGained = totalExpGained;

        // 이미 열려 있어도 OnEnable이 다시 불리도록 닫았다가 연다
        UIManager.Instance.CloseUI(UIRootType.MainUI, UIType.HudView);
        UIManager.Instance.CloseUI(UIRootType.MainUI, UIType.ResultView);
        UIManager.Instance.OpenUI(UIRootType.MainUI, UIType.ResultView);
        SoundManager.Play(SfxType.GameOver);
    }
}