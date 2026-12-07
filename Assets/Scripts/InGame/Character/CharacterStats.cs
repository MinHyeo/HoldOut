using System;
using System.Collections.Generic;
using UnityEngine;

// 서버 기준 캐릭터 능력치. 업그레이드 카드는 직업 기본값에 대한 퍼센트 보너스를 합산(additive)한다.
// 최종값 = 기본값 * (1 + 누적 퍼센트 / 100)  → 같은 카드 N번 = 기본값 * (1 + percent * N)
public class CharacterStats
{
    private float _baseMaxHp;
    private float _baseMoveSpeed;
    private float _basePower;

    // 스탯 종류별 누적 보너스 (%)
    private readonly Dictionary<StatType, float> _bonusPercent = new();
    // 스탯 종류별 업그레이드 횟수
    private readonly Dictionary<StatType, int> _upgradeCount = new();

    public float MaxHp => _baseMaxHp * GetMultiplier(StatType.MaxHp);
    public float MoveSpeed => _baseMoveSpeed * GetMultiplier(StatType.MoveSpeed);
    public float Power => _basePower * GetMultiplier(StatType.AttackPower);

    // 능력(Ability)이 데이터 값에 곱해서 쓰는 배율
    public float AttackPowerMultiplier => GetMultiplier(StatType.AttackPower);
    public float AttackSpeedMultiplier => GetMultiplier(StatType.AttackSpeed);
    public float AttackRangeMultiplier => GetMultiplier(StatType.AttackRange);

    public event Action OnValueChanged;

    public void InitStat(JobData data)
    {
        _baseMaxHp = data.Hp;
        _baseMoveSpeed = data.MoveSpeed;
        _basePower = data.Power;
        _bonusPercent.Clear();
        _upgradeCount.Clear();
    }

    public int GetUpgradeCount(StatType type)
    {
        return _upgradeCount.TryGetValue(type, out int count) ? count : 0;
    }

    public float GetBonusPercent(StatType type)
    {
        return _bonusPercent.TryGetValue(type, out float percent) ? percent : 0f;
    }

    public float GetMultiplier(StatType type)
    {
        // 음수 퍼센트 데이터가 들어와도 0 이하로 떨어지지 않게
        return Mathf.Max(0f, 1f + GetBonusPercent(type) / 100f);
    }

    public void ApplyPercentBonus(StatType type, float percent)
    {
        switch (type)
        {
            case StatType.MaxHp:
            case StatType.AttackPower:
            case StatType.AttackSpeed:
            case StatType.AttackRange:
            case StatType.MoveSpeed:
                _bonusPercent[type] = GetBonusPercent(type) + percent;
                _upgradeCount[type] = GetUpgradeCount(type) + 1;
                break;
            default:
                Debug.LogWarning($"[CharacterStats] 처리되지 않은 StatType: {type}");
                return;
        }

        OnValueChanged?.Invoke();
    }
}
