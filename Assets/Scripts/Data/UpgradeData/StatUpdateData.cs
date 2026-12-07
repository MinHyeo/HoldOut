using UnityEngine;

public enum StatType 
{ 
    AttackPower,
    AttackSpeed,
    AttackRange,
    MoveSpeed,
    MaxHp,
}


[CreateAssetMenu(menuName = "Game/Upgrade/Stat")]
public class StatUpdateData : UpgradeData
{
    public StatType StatType;

    [Tooltip("1회 선택당 증가량(%). 같은 카드를 여러 번 고르면 직업 기본값 기준으로 합산된다 (곱연산 아님).")]
    public float Percent;

    [Header("레벨업 카드 표시")]
    [Tooltip("카드 설명줄에 쓰는 스탯 이름 (예: 공격력 → \"공격력 115% → 130%\")")]
    public string StatLabel;
    public Sprite Icon;
    [Tooltip("카드 윗부분(헤더) 이미지. 비어 있으면 ThemeColor 단색으로 칠한다")]
    public Sprite HeaderSprite;
    [Tooltip("HeaderSprite가 없을 때 카드 윗부분 색")]
    public Color ThemeColor = Color.gray;

    // 서버에서만 호출된다 (Character.RequestUpgradeRpc)
    public override void Apply(Character target)
    {
        if (target == null)
            return;

        switch (StatType)
        {
            case StatType.AttackPower:   // 능력 피해량·힐량 배율
            case StatType.AttackSpeed:   // 능력 쿨다운 ÷ 배율
            case StatType.AttackRange:   // 능력 사거리·범위 배율
            case StatType.MoveSpeed:     // 이동속도
                target.Stats.ApplyPercentBonus(StatType, Percent);
                break;

            case StatType.MaxHp:
                // 최대체력이 오른 만큼 현재 체력도 올린다. 쓰러진 상태면 최대체력만 오른다 (CharacterHealth.IncreaseMaxHp)
                target.Stats.ApplyPercentBonus(StatType, Percent);
                break;
        }
    }
}