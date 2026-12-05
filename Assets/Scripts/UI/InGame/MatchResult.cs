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

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref ClientId);
        serializer.SerializeValue(ref PlayerName);
        serializer.SerializeValue(ref JobId);
        serializer.SerializeValue(ref KillCount);
        serializer.SerializeValue(ref DamageDealt);
        serializer.SerializeValue(ref ExpGained);
    }

    public bool Equals(PlayerResultData other) => ClientId == other.ClientId;
}

public class MatchResult : NetworkBehaviour
{
    private readonly NetworkList<PlayerResultData> _playerResults = new();
    private readonly NetworkVariable<float> _elapsedTime = new(0f);
    private readonly NetworkVariable<int> _reachedLevel = new(0);
    private readonly NetworkVariable<int> _totalKillCount = new(0);
    private readonly NetworkVariable<float> _totalExpGained = new(0f);

    public NetworkList<PlayerResultData> PlayerResults => _playerResults;
    public float ElapsedTime => _elapsedTime.Value;
    public int ReachedLevel => _reachedLevel.Value;
    public int TotalKillCount => _totalKillCount.Value;
    public float TotalExpGained => _totalExpGained.Value;

    public void BuildResult()
    {
        if (!IsServer) return;

        var matchState = GameManager.Instance.MatchState;
        _playerResults.Clear();

        double elapsed = NetworkManager.ServerTime.Time - matchState.MatchStartTime.Value;
        _elapsedTime.Value = (float)elapsed;

        int totalKills = 0;

        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            var character = client.PlayerObject.GetComponent<Character>();
            var combat = character.GetComponent<CharacterCombat>();

            var record = new PlayerResultData
            {
                ClientId = client.ClientId,
                PlayerName = matchState.GetPlayerName(client.ClientId),
                JobId = character.JobId.Value,
                KillCount = combat.KillCount.Value,
                DamageDealt = combat.DamageDealt.Value,
                ExpGained = GameManager.Instance.PartyProgress.PartyExp.Value
            };

            _playerResults.Add(record);
            totalKills += record.KillCount;
        }

        _totalKillCount.Value = totalKills;
        _reachedLevel.Value = GameManager.Instance.PartyProgress.Level.Value;
        _totalExpGained.Value = GameManager.Instance.PartyProgress.TotalExp.Value;
    }
}