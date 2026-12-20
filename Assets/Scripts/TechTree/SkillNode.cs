using System.Collections.Generic;
using UnityEngine;

// 스킬이 키우는 값
public enum SkillStat
{
    [InspectorName("공격력 (한 번에 더 때리는 횟수)")] AttackPower,
    [InspectorName("휘두르기 속도 %")] SwingSpeed,
    [InspectorName("공격 범위 %")] HitRange,
    [InspectorName("걷기 속도 %")] WalkSpeed,
    [InspectorName("달리기 속도 %")] RunSpeed,
    [InspectorName("나무 추가 획득 (그루당)")] TreeGain,
    [InspectorName("코인 획득 %")] CoinGain,
    [InspectorName("상점 할인 %")] ShopDiscount,
}

public enum SkillCategory
{
    [InspectorName("무기")] Weapon,
    [InspectorName("능력치")] Stat,
    [InspectorName("재화")] Currency,
}

// 스킬을 배울 때 내는 것
public enum SkillCurrency
{
    [InspectorName("코인")] Coin,
    [InspectorName("나무")] Tree,
}

[System.Serializable]
public class SkillEffect
{
    public SkillStat stat;
    [Tooltip("레벨 하나마다 오르는 값 (% 스탯은 15 = 15%)")]
    public float perLevel = 1f;
    [Tooltip("이 무기를 들었을 때만 (-1 = 모든 무기). 0 도끼, 1 전기톱, 2 큰 도끼")]
    public int weaponIndex = -1;
}

[System.Serializable]
public class SkillRequirement
{
    public SkillNode skill;
    [Min(1)] public int level = 1;
}

// 스킬 하나. Project 창 우클릭 → Create → 통나무즈 → 스킬 로 만든다.
// SkillTree 의 nodes 에 넣으면 배울 수 있다.
[CreateAssetMenu(menuName = "통나무즈/스킬", fileName = "새 스킬", order = 1)]
public class SkillNode : ScriptableObject
{
    [Header("보이는 것")]
    public string displayName = "스킬";
    [TextArea] public string description = "";
    public Sprite icon;
    public SkillCategory category;
    [Tooltip("스킬 트리 화면에서 놓일 칸 (x 열, y 줄). UI 를 만들 때 씀")]
    public Vector2Int gridPosition;

    [Header("레벨과 값")]
    [Min(1)] public int maxLevel = 3;
    public SkillCurrency currency = SkillCurrency.Coin;
    [Tooltip("1레벨 배울 때 값")]
    [Min(0)] public int baseCost = 30;
    [Tooltip("레벨이 오를 때마다 값에 곱함 (1.5 = 50% 비싸짐)")]
    [Min(1f)] public float costGrowth = 1.6f;

    [Header("먼저 배워야 하는 스킬")]
    public List<SkillRequirement> requires = new List<SkillRequirement>();

    [Header("효과")]
    public List<SkillEffect> effects = new List<SkillEffect>();

    // 지금 레벨에서 다음 레벨로 올리는 값
    public int CostAt(int currentLevel) => Mathf.RoundToInt(baseCost * Mathf.Pow(costGrowth, currentLevel));

    public string CurrencyName => currency == SkillCurrency.Coin ? "코인" : "나무";
}
