using Unity.Netcode;
using UnityEngine;

public class HealPulseAbility : Ability
{
    private readonly HealPulseData _data;

    // 메딕 자신은 절반만 회복한다 (혼자서도 죽지 않는 자가 회복 방지, 동료 지원 역할 유지)
    private const float SelfHealRatio = 0.5f;

    public HealPulseAbility(CharacterCombat owner, HealPulseData data) : base(owner, data)
    {
        _data = data;
    }

    protected override bool TryActivate()
    {
        Vector2 center = Owner.transform.position;
        float radius = _data.range * RangeMultiplier;
        float radiusSqr = radius * radius;
        // damage = 대상 최대 체력의 몇 %를 회복할지. 공격력 업그레이드 배율만큼 더 회복한다
        float healPercent = _data.damage / 100f * PowerMultiplier;
        bool healedAnyone = false;

        foreach(NetworkClient client in Owner.NetworkManager.ConnectedClientsList)
        {
            var playerObject = client.PlayerObject;
            if (playerObject == null)
                continue;

            float distance = ((Vector2)playerObject.transform.position - center).sqrMagnitude;
            if (distance > radiusSqr)
                continue;

            if(playerObject.TryGetComponent<CharacterHealth>(out CharacterHealth health))
            {
                float ratio = playerObject == Owner.NetworkObject ? SelfHealRatio : 1f;
                if (health.Heal(health.MaxHp * healPercent * ratio) > 0f)
                    healedAnyone = true;
            }
        }

        // 실제로 누군가 회복했을 때만 회복음을 낸다 (모두 체력이 가득이면 조용히)
        if (healedAnyone)
            Owner.PlaySfxRpc(SfxType.Heal);

        return true;
    }

    public override void OnUpdate(float deltaTime)
    {

    }
}
