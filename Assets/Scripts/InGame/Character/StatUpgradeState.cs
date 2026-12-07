using System;
using Unity.Netcode;

// 스탯 하나에 대한 업그레이드 상태 (클라이언트 레벨업 화면 표시용으로 동기화)
public struct StatUpgradeState : INetworkSerializable, IEquatable<StatUpgradeState>
{
    public int Count;            // 이 카드를 고른 횟수
    public float BonusPercent;   // 누적 보너스 (%)

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Count);
        serializer.SerializeValue(ref BonusPercent);
    }

    public bool Equals(StatUpgradeState other) => Count == other.Count && BonusPercent.Equals(other.BonusPercent);
}
