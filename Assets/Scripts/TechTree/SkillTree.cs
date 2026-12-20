using System.Collections.Generic;
using UnityEngine;

// 스킬 트리: 무기·능력치·재화 스킬의 레벨을 들고 있고, 배우기(코인/나무 내기)와 효과 합계를 계산한다.
// 씬에 하나 (GameUI 오브젝트에 붙어 있음). 다른 코드는 SkillTree.Bonus(...) / Multiplier(...) 로 값을 읽는다.
//   공격력·나무 추가 획득 → TopDownPlayer, 휘두르기 속도 → GameUIController, 상점 할인 → ShopUI,
//   코인 획득 → GameUIController.EarnCoins
// 레벨은 PlayerPrefs 에 저장된다 (saveKey 를 비우면 저장 안 함).
public class SkillTree : MonoBehaviour
{
    public static SkillTree Instance { get; private set; }

    [Tooltip("코인·나무를 내는 지갑")]
    public GameUIController wallet;
    [Tooltip("배울 수 있는 스킬 (메뉴 Tree > Build Default Skills 가 채움)")]
    public List<SkillNode> nodes = new List<SkillNode>();
    [Tooltip("PlayerPrefs 저장 이름 (비우면 저장 안 함)")]
    public string saveKey = "skills";

    // 스킬 레벨이 바뀌었을 때 (UI 갱신용)
    public event System.Action Changed;

    readonly Dictionary<SkillNode, int> levels = new Dictionary<SkillNode, int>();

    void Awake()
    {
        if (Instance != null && Instance != this) Debug.LogWarning("SkillTree 가 씬에 두 개 있어요.", this);
        Instance = this;
        if (wallet == null) wallet = GetComponent<GameUIController>();
        Load();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---- 읽기 ----
    public int Level(SkillNode node) => node != null && levels.TryGetValue(node, out var l) ? l : 0;
    public bool IsMaxed(SkillNode node) => Level(node) >= node.maxLevel;
    public int NextCost(SkillNode node) => node.CostAt(Level(node));

    public bool RequirementsMet(SkillNode node)
    {
        foreach (var r in node.requires)
            if (r.skill != null && Level(r.skill) < r.level) return false;
        return true;
    }

    // 배울 수 있으면 true, 아니면 reason 에 이유
    public bool CanUpgrade(SkillNode node, out string reason)
    {
        reason = "";
        if (node == null) { reason = "스킬이 없어요"; return false; }
        if (IsMaxed(node)) { reason = "최고 레벨이에요"; return false; }
        if (!RequirementsMet(node))
        {
            foreach (var r in node.requires)
                if (r.skill != null && Level(r.skill) < r.level) { reason = $"{r.skill.displayName} {r.level}레벨이 필요해요"; break; }
            return false;
        }
        int cost = NextCost(node), have = Wallet(node.currency);
        if (have < cost) { reason = $"{node.CurrencyName}이 {cost - have}개 모자라요"; return false; }
        return true;
    }

    // ---- 배우기 ----
    public bool TryUpgrade(SkillNode node)
    {
        if (!CanUpgrade(node, out _)) return false;
        Pay(node.currency, NextCost(node));
        levels[node] = Level(node) + 1;
        Save();
        Changed?.Invoke();
        return true;
    }

    // 모든 스킬 0레벨로 (refund = 낸 값 돌려주기)
    public void ResetAll(bool refund)
    {
        if (refund && wallet != null)
            foreach (var kv in levels)
                for (int l = 0; l < kv.Value; l++) Pay(kv.Key.currency, -kv.Key.CostAt(l));
        levels.Clear();
        Save();
        Changed?.Invoke();
    }

    // ---- 효과 합계 ----
    // weaponIndex: 지금 든 무기 (-1 = 무기 상관없는 값만)
    public float Total(SkillStat stat, int weaponIndex = -1)
    {
        float sum = 0f;
        foreach (var kv in levels)
        {
            if (kv.Key == null || kv.Value <= 0) continue;
            foreach (var e in kv.Key.effects)
                if (e.stat == stat && (e.weaponIndex < 0 || e.weaponIndex == weaponIndex)) sum += e.perLevel * kv.Value;
        }
        return sum;
    }

    // 씬에 스킬 트리가 없으면 0
    public static float Bonus(SkillStat stat, int weaponIndex = -1) => Instance != null ? Instance.Total(stat, weaponIndex) : 0f;
    // % 스탯을 곱하기로 (15% → 1.15)
    public static float Multiplier(SkillStat stat, int weaponIndex = -1) => 1f + Bonus(stat, weaponIndex) / 100f;

    // ---- 지갑 ----
    int Wallet(SkillCurrency c)
    {
        if (wallet == null) return 0;
        return c == SkillCurrency.Coin ? wallet.Coins : wallet.TreeCount;
    }

    void Pay(SkillCurrency c, int amount)
    {
        if (wallet == null) return;
        if (c == SkillCurrency.Coin) wallet.AddCoins(-amount);
        else wallet.AddTrees(-amount);
    }

    // ---- 저장 ----
    [System.Serializable] class SaveData { public List<string> ids = new List<string>(); public List<int> levels = new List<int>(); }

    void Save()
    {
        if (string.IsNullOrEmpty(saveKey)) return;
        var d = new SaveData();
        foreach (var kv in levels)
            if (kv.Key != null && kv.Value > 0) { d.ids.Add(kv.Key.name); d.levels.Add(kv.Value); }
        PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(d));
    }

    void Load()
    {
        levels.Clear();
        if (string.IsNullOrEmpty(saveKey) || !PlayerPrefs.HasKey(saveKey)) return;
        var d = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(saveKey));
        if (d == null) return;
        for (int i = 0; i < d.ids.Count && i < d.levels.Count; i++)
        {
            var node = nodes.Find(n => n != null && n.name == d.ids[i]);
            if (node != null) levels[node] = Mathf.Clamp(d.levels[i], 0, node.maxLevel);
        }
    }
}
