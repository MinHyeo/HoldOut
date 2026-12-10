using System;
using Unity.Netcode;
using UnityEngine;

public class CharacterHealth : NetworkBehaviour
{
    private readonly NetworkVariable<float> _hp = new(100f);
    private readonly NetworkVariable<float> _maxHp = new(100f);
    private readonly NetworkVariable<float> _reviveProgress = new(0f);

    public float Hp => _hp.Value;
    public float MaxHp => _maxHp.Value;
    public bool IsDowned => _hp.Value <= 0f;
    public bool IsFull => _hp.Value >= _maxHp.Value;
    public float ReviveProgress => _reviveProgress.Value;
    private const float ReviveDuration = 3f;   // 3초 누르고 있으면 부활
    private const float ReviveDecayPerSecond = 1f;   // 아무도 살리지 않을 때 초당 감소량
    private int _lastReviveTickFrame = -1;

    public event Action<float, float> OnHpChanged;

    public override void OnNetworkSpawn()
    {
        _hp.OnValueChanged += HandleChanged;
        _hp.OnValueChanged += HandleHpSound;
        _maxHp.OnValueChanged += HandleChanged;
        OnHpChanged?.Invoke(_hp.Value, _maxHp.Value);
    }

    public override void OnNetworkDespawn()
    {
        _hp.OnValueChanged -= HandleChanged;
        _hp.OnValueChanged -= HandleHpSound;
        _maxHp.OnValueChanged -= HandleChanged;
    }

    // 체력 변화는 모든 화면에 동기화되므로 여기서 소리를 내면 모두가 듣는다
    private void HandleHpSound(float previous, float current)
    {
        if (previous > 0f && current <= 0f)
            SoundManager.Play(SfxType.PlayerDown);
        else if (previous <= 0f && current > 0f)
            SoundManager.Play(SfxType.PlayerRevive);
        else if (current < previous && IsOwner)
            SoundManager.Play(SfxType.PlayerHit);   // 피격음은 내 캐릭터일 때만
    }

    private void HandleChanged(float previous, float current)
    {
        OnHpChanged?.Invoke(_hp.Value, _maxHp.Value);
    }

    public void InitializeHp(float maxHp)
    {
        if (!IsServer)
            return;

        _maxHp.Value = maxHp;
        _hp.Value = maxHp;
    }

    public void IncreaseMaxHp(float newMaxHp)
    {
        if (!IsServer)
            return;

        float delta = newMaxHp - _maxHp.Value;
        _maxHp.Value = newMaxHp;

        // 늘어난 만큼 현재 체력에도 더한다. 쓰러진 상태에서는 Heal과 같은 규칙으로 체력을 올리지 않는다
        if (IsDowned)
            return;

        _hp.Value = Mathf.Clamp(_hp.Value + Mathf.Max(0f, delta), 0f, newMaxHp);
    }

    public float Heal(float amount)
    {
        if (!IsServer || IsDowned || amount <= 0f)
            return 0f;

        float before = _hp.Value;
        _hp.Value = Mathf.Min(_maxHp.Value, before + amount);
        return _hp.Value - before;
    }

    private void Revive(float amount)
    {
        if (!IsServer || !IsDowned || amount <= 0f)
            return;

        _hp.Value = Mathf.Min(_maxHp.Value, amount);
    }

    public void TakeDamage(float amount)
    {
        if (!IsServer || IsDowned || amount <= 0f)
            return;

        _hp.Value = Mathf.Max(0f, _hp.Value - amount);
    }

    private void Update()
    {
        // 부활이 끊기면 진행도가 서서히 줄어든다 (직전 프레임까지 누가 살리고 있었으면 유지)
        if (!IsServer || !IsDowned || _reviveProgress.Value <= 0f)
            return;

        if (_lastReviveTickFrame >= Time.frameCount - 1)
            return;

        if (GameManager.Instance.MatchState.IsRoundPaused.Value)
            return;

        _reviveProgress.Value = Mathf.Max(0f, _reviveProgress.Value - ReviveDecayPerSecond * Time.deltaTime);
    }

    // 이번 호출로 부활이 완료되면 true (부활 횟수는 완료시킨 사람 한 명에게만 집계)
    public bool TickRevive(float deltaTime)
    {
        if (!IsServer || !IsDowned)
            return false;

        // 한 프레임에 한 번만 진행 (여러 명이 동시에 살려도 속도는 같다)
        if (_lastReviveTickFrame == Time.frameCount)
            return false;
        _lastReviveTickFrame = Time.frameCount;

        _reviveProgress.Value = Mathf.Min(ReviveDuration, _reviveProgress.Value + deltaTime);
        if (_reviveProgress.Value >= ReviveDuration)
        {
            Revive(MaxHp * 0.5f);   // 50% 체력으로 부활
            _reviveProgress.Value = 0f;
            return true;
        }
        return false;
    }
}