using System.Collections.Generic;
using UnityEngine;

// 기술 레벨을 들고 있고, 배우기(코인/나무 내기)와 효과 합계를 계산한다. GameUI 오브젝트에 붙어 있음.
// 다른 코드는 SkillTree.Bonus(...) / SkillTree.Multiplier(...) 로 값을 읽는다.
//   공격력·나무 추가 획득 → TopDownPlayer, 휘두르기 속도·코인 획득·내구도 → GameUIController, 상점 할인 → ShopUI
// 기술 목록은 따로 안 넣어도 된다: 씬에 있는 기술 칸(SkillSlot)의 기술을 전부 쓴다.
// 코인·무기처럼 기술도 게임을 시작할 때마다 0레벨부터. keepLevels 를 켜면 PlayerPrefs 에 "skill_기술파일이름" 으로 저장해 이어 간다.
public class SkillTree : MonoBehaviour
{
    public static SkillTree Instance;

    [SerializeField] private GameUIController wallet;
    [Tooltip("켜면 배운 기술이 게임을 껐다 켜도 남음. 코인·무기도 저장하게 되면 같이 켜기")]
    [SerializeField] private bool keepLevels;

    private List<SkillData> skills = new List<SkillData>();
    private Dictionary<SkillData, int> levels = new Dictionary<SkillData, int>();

    public List<SkillData> Skills => skills;

    private void Awake()
    {
        Instance = this;
        if (wallet == null) wallet = GetComponent<GameUIController>();

        // 씬에 놓인 기술 칸에서 기술 모으기 (꺼져 있는 창 안의 칸도)
        SkillSlot[] slots = FindObjectsByType<SkillSlot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (SkillSlot slot in slots)
        {
            if (slot.Skill != null && !skills.Contains(slot.Skill))
                skills.Add(slot.Skill);
        }
        Load();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---- 읽기 ----
    public int GetLevel(SkillData skill)
    {
        if (skill == null || !levels.ContainsKey(skill)) return 0;
        return levels[skill];
    }

    public bool IsMaxed(SkillData skill)
    {
        return GetLevel(skill) >= skill.maxLevel;
    }

    // 먼저 배워야 하는 기술을 배웠는지
    public bool IsUnlocked(SkillData skill)
    {
        if (skill.needSkill == null) return true;
        return GetLevel(skill.needSkill) >= skill.needLevel;
    }

    public int GetMoney(bool trees)
    {
        if (wallet == null) return 0;
        if (trees) return wallet.TreeCount;
        return wallet.Coins;
    }

    // 배울 수 있으면 "" , 아니면 못 배우는 이유
    public string WhyCantUpgrade(SkillData skill)
    {
        if (IsMaxed(skill)) return "최고 레벨이에요";
        if (!IsUnlocked(skill)) return skill.needSkill.skillName + " " + skill.needLevel + "레벨이 필요해요";
        int cost = skill.GetCost(GetLevel(skill));
        int have = GetMoney(skill.payWithTrees);
        if (have < cost) return skill.MoneyName() + (skill.payWithTrees ? "가 " : "이 ") + (cost - have) + "개 모자라요";
        return "";
    }

    // ---- 배우기 ----
    public bool Upgrade(SkillData skill)
    {
        if (WhyCantUpgrade(skill) != "") return false;

        int cost = skill.GetCost(GetLevel(skill));
        if (skill.payWithTrees) wallet.AddTrees(-cost);
        else wallet.AddCoins(-cost);

        levels[skill] = GetLevel(skill) + 1;
        Save();
        wallet.RefreshWeapons();   // 내구도 기술이면 칸의 숫자가 바로 바뀌게
        return true;
    }

    // 모든 기술 0레벨로 (refund = 낸 값 돌려주기)
    public void ResetAll(bool refund)
    {
        foreach (SkillData skill in skills)
        {
            int level = GetLevel(skill);
            if (refund && wallet != null)
            {
                for (int i = 0; i < level; i++)
                {
                    if (skill.payWithTrees) wallet.AddTrees(skill.GetCost(i));
                    else wallet.AddCoins(skill.GetCost(i));
                }
            }
            levels[skill] = 0;
        }
        Save();
        if (wallet != null) wallet.RefreshWeapons();
    }

    // ---- 효과 ----
    // 이 값을 올리는 기술들의 합 (weaponIndex: 지금 든 무기, 무기 전용 기술은 그 무기일 때만)
    public float Total(SkillStat stat, int weaponIndex = -1)
    {
        float sum = 0f;
        foreach (SkillData skill in skills)
        {
            if (skill.stat != stat) continue;
            if (skill.weaponIndex >= 0 && skill.weaponIndex != weaponIndex) continue;
            sum += skill.valuePerLevel * GetLevel(skill);
        }
        return sum;
    }

    public static float Bonus(SkillStat stat, int weaponIndex = -1)
    {
        if (Instance == null) return 0f;
        return Instance.Total(stat, weaponIndex);
    }

    // % 스탯을 곱하기로 (15% → 1.15)
    public static float Multiplier(SkillStat stat, int weaponIndex = -1)
    {
        return 1f + Bonus(stat, weaponIndex) / 100f;
    }

    // % 확률 뽑기 (10 → 열 번에 한 번쯤 true)
    public static bool Lucky(SkillStat stat, int weaponIndex = -1)
    {
        float chance = Bonus(stat, weaponIndex);
        return chance > 0f && Random.value * 100f < chance;
    }

    // ---- 저장 ----
    private void Save()
    {
        if (!keepLevels) return;
        foreach (SkillData skill in skills)
            PlayerPrefs.SetInt("skill_" + skill.name, GetLevel(skill));
        PlayerPrefs.Save();
    }

    private void Load()
    {
        foreach (SkillData skill in skills)
        {
            int level = keepLevels ? PlayerPrefs.GetInt("skill_" + skill.name, 0) : 0;
            levels[skill] = Mathf.Clamp(level, 0, skill.maxLevel);
        }
    }
}
