public abstract class Ability 
{
    protected readonly CharacterCombat Owner;
    private readonly AbilityData _data;
    private float _timer;

    protected Ability(CharacterCombat owner, AbilityData data)
    {
        Owner = owner; 
        _data = data;
    }

    public void Tick(float deltaTime)
    {
        _timer -= deltaTime;
        if (_timer > 0f)
            return;

        if (TryActivate())
        {
            // 공격속도 +N% → 쿨다운 ÷ (1 + N/100)
            float speed = Stats != null ? Stats.AttackSpeedMultiplier : 1f;
            _timer = speed > 0f ? _data.Cooldown / speed : _data.Cooldown;
        }
    }

    protected CharacterStats Stats => Owner.Character != null ? Owner.Character.Stats : null;
    protected float PowerMultiplier => Stats != null ? Stats.AttackPowerMultiplier : 1f;
    protected float RangeMultiplier => Stats != null ? Stats.AttackRangeMultiplier : 1f;

    protected abstract bool TryActivate();

    public abstract void OnUpdate(float deltaTime);
}