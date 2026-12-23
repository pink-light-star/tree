using UnityEngine;

// 기술이 키우는 값
public enum SkillStat
{
    [InspectorName("공격력 (무기 공격력에 더함)")] AttackPower,
    [InspectorName("휘두르기 속도 %")] SwingSpeed,
    [InspectorName("공격 범위 %")] HitRange,
    [InspectorName("걷기 속도 %")] WalkSpeed,
    [InspectorName("달리기 속도 %")] RunSpeed,
    [InspectorName("나무 추가 획득 (그루당)")] TreeGain,
    [InspectorName("코인 획득 %")] CoinGain,
    [InspectorName("상점 할인 %")] ShopDiscount,
    [InspectorName("무기 내구도 (나무 몇 그루 더)")] Durability,
    [InspectorName("급소 확률 % (공격력 2배)")] CritChance,
    [InspectorName("무기가 안 닳을 확률 %")] SaveDurability,
    [InspectorName("나무가 다시 자라는 속도 %")] RegrowSpeed,
    [InspectorName("나무 2배 확률 %")] LuckyTree,
    [InspectorName("코인 2배 확률 %")] LuckyCoin,
    [InspectorName("나무가 늦게 알아챔 %")] Stealth,
    [InspectorName("튕길 때 덜 밀려남 %")] Steady,   // 새 효과는 항상 맨 뒤에 (순서가 바뀌면 만든 기술이 꼬임)
}

// 기술 하나. Project 창에서 우클릭 > Create > 통나무즈 > 기술 로 만들고 Inspector 에서 고친다.
[CreateAssetMenu(menuName = "통나무즈/기술", fileName = "새 기술", order = 1)]
public class SkillData : ScriptableObject
{
    [Header("보이는 것")]
    public string skillName = "기술";
    [TextArea] public string description;
    [Tooltip("0번 = 안 배움, 1번 = 1레벨, 2번 = 2레벨 ... (모자라면 마지막 그림)")]
    public Sprite[] icons;

    [Header("레벨과 값")]
    public int maxLevel = 3;
    [Tooltip("켜면 코인 대신 나무로 배움")]
    public bool payWithTrees;
    [Tooltip("1레벨 배울 때 값")]
    public int cost = 30;
    [Tooltip("레벨이 오를 때마다 값에 곱함 (1.6 = 60% 비싸짐)")]
    public float costGrowth = 1.6f;
    [Tooltip("레벨마다 값을 직접 적기 (예: 50, 100, 150). 비워 두면 위의 Cost 와 Cost Growth 로 계산")]
    public int[] costPerLevel;

    [Header("먼저 배워야 하는 기술 (없으면 비워 두기)")]
    public SkillData needSkill;
    public int needLevel = 1;

    [Header("효과")]
    public SkillStat stat;
    [Tooltip("1레벨마다 오르는 값")]
    public float valuePerLevel = 1f;
    [Tooltip("이 무기를 들었을 때만 (-1 = 모든 무기, 0 도끼, 1 전기톱, 2 큰 도끼, 3 톱, 4 원형 톱)")]
    public int weaponIndex = -1;

    // 지금 레벨에서 다음 레벨로 올리는 값
    public int GetCost(int level)
    {
        if (costPerLevel != null && costPerLevel.Length > 0) return costPerLevel[Mathf.Clamp(level, 0, costPerLevel.Length - 1)];
        return Mathf.RoundToInt(cost * Mathf.Pow(costGrowth, level));
    }

    // 이 레벨에서 보여 줄 아이콘
    public Sprite GetIcon(int level)
    {
        if (icons == null || icons.Length == 0) return null;
        if (level >= icons.Length) level = icons.Length - 1;
        return icons[level];
    }

    public string MoneyName()
    {
        if (payWithTrees) return "나무";
        return "코인";
    }
}
