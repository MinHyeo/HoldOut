using System.Collections.Generic;
using UnityEngine;

public class WarriorAbility : Ability
{
    private readonly WarriorData _data;
    private readonly List<Monster> _targets = new();

    public WarriorAbility(CharacterCombat ower, WarriorData data) : base(ower, data)
    {
        _data = data;
    }

    protected override bool TryActivate()
    {
        Vector2 origin = Owner.transform.position;
        float range = _data.range * RangeMultiplier;
        Monster target = TargetFinder.FindNearest(origin, range);
        if (target == null)
            return false;

        Vector2 dir = ((Vector2)target.transform.position - origin).normalized;
        TargetFinder.FindInRange(origin, range, _targets);
        foreach (Monster monster in _targets)
        {
            if (monster == null)
                continue;

            Vector2 to = (Vector2)monster.transform.position - origin;
            if (Vector2.Angle(dir, to) <= _data.halfAngle)
                monster.TakeDamage(_data.damage * PowerMultiplier, Owner);
        }

        Owner.PlayWarriorClientRpc(dir, _data.Id, RangeMultiplier);
        return true;
    }

    public override void OnUpdate(float deltaTime)
    {
        
    }
}