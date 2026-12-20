using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 메뉴 Tree > Build Default Skills
//   Assets/Data/Skills 에 기본 스킬(무기 4 · 능력치 3 · 재화 3)을 만들고,
//   지금 열린 씬의 GameUI 에 SkillTree 를 붙여 스킬을 채운다.
// 이미 있는 스킬 파일은 덮어쓰지 않는다 (Inspector 에서 고친 값 보존). 다시 만들려면 파일을 지우고 메뉴를 누르기.
public static class SkillTreeSetup
{
    public const string Dir = "Assets/Data/Skills";

    // 이름, 종류, 설명, 최고 레벨, 내는 것, 처음 값, 값 증가, 칸(x,y), 효과, 무기 번호, (먼저 배울 스킬, 레벨)
    struct Def
    {
        public string file, name, desc;
        public SkillCategory cat;
        public int max;
        public SkillCurrency cur;
        public int cost;
        public float growth;
        public Vector2Int pos;
        public SkillStat stat;
        public float per;
        public int weapon;
        public string req;
        public int reqLevel;
    }

    static readonly Def[] Defaults =
    {
        // 무기
        new Def { file = "무기_날갈기", name = "날 갈기", desc = "한 번 휘두를 때 나무를 한 번 더 때려요.", cat = SkillCategory.Weapon, max = 3, cur = SkillCurrency.Coin, cost = 30, growth = 1.8f, pos = new Vector2Int(0, 0), stat = SkillStat.AttackPower, per = 1, weapon = -1 },
        new Def { file = "무기_손목힘", name = "손목 힘", desc = "무기를 15% 빨리 휘둘러요.", cat = SkillCategory.Weapon, max = 3, cur = SkillCurrency.Coin, cost = 40, growth = 1.6f, pos = new Vector2Int(0, 1), stat = SkillStat.SwingSpeed, per = 15, weapon = -1, req = "무기_날갈기", reqLevel = 1 },
        new Def { file = "무기_넓게베기", name = "넓게 베기", desc = "공격 범위가 20% 넓어져요.", cat = SkillCategory.Weapon, max = 2, cur = SkillCurrency.Coin, cost = 80, growth = 1.7f, pos = new Vector2Int(0, 2), stat = SkillStat.HitRange, per = 20, weapon = -1, req = "무기_손목힘", reqLevel = 1 },
        new Def { file = "무기_전기톱튜닝", name = "전기톱 튜닝", desc = "전기톱을 들었을 때 한 번 더 때려요.", cat = SkillCategory.Weapon, max = 2, cur = SkillCurrency.Coin, cost = 150, growth = 2f, pos = new Vector2Int(1, 1), stat = SkillStat.AttackPower, per = 1, weapon = 1, req = "무기_날갈기", reqLevel = 2 },
        // 능력치
        new Def { file = "능력치_튼튼한다리", name = "튼튼한 다리", desc = "걷기 속도가 10% 빨라져요.", cat = SkillCategory.Stat, max = 3, cur = SkillCurrency.Coin, cost = 25, growth = 1.6f, pos = new Vector2Int(0, 0), stat = SkillStat.WalkSpeed, per = 10, weapon = -1 },
        new Def { file = "능력치_달리기연습", name = "달리기 연습", desc = "달리기 속도가 10% 빨라져요.", cat = SkillCategory.Stat, max = 3, cur = SkillCurrency.Coin, cost = 35, growth = 1.6f, pos = new Vector2Int(0, 1), stat = SkillStat.RunSpeed, per = 10, weapon = -1, req = "능력치_튼튼한다리", reqLevel = 1 },
        new Def { file = "능력치_나무꾼체력", name = "나무꾼 체력", desc = "무기를 10% 빨리 휘둘러요.", cat = SkillCategory.Stat, max = 2, cur = SkillCurrency.Tree, cost = 15, growth = 2f, pos = new Vector2Int(1, 1), stat = SkillStat.SwingSpeed, per = 10, weapon = -1, req = "능력치_튼튼한다리", reqLevel = 2 },
        // 재화
        new Def { file = "재화_나무꾼요령", name = "나무꾼 요령", desc = "나무를 쓰러뜨리면 1그루 더 얻어요.", cat = SkillCategory.Currency, max = 3, cur = SkillCurrency.Tree, cost = 10, growth = 2f, pos = new Vector2Int(0, 0), stat = SkillStat.TreeGain, per = 1, weapon = -1 },
        new Def { file = "재화_장사수완", name = "장사 수완", desc = "코인을 20% 더 벌어요.", cat = SkillCategory.Currency, max = 3, cur = SkillCurrency.Coin, cost = 50, growth = 1.8f, pos = new Vector2Int(1, 0), stat = SkillStat.CoinGain, per = 20, weapon = -1 },
        new Def { file = "재화_단골손님", name = "단골 손님", desc = "상점 물건이 5% 싸져요.", cat = SkillCategory.Currency, max = 4, cur = SkillCurrency.Coin, cost = 60, growth = 1.5f, pos = new Vector2Int(1, 1), stat = SkillStat.ShopDiscount, per = 5, weapon = -1, req = "재화_장사수완", reqLevel = 1 },
    };

    [MenuItem("Tree/Build Default Skills")]
    public static void Build()
    {
        var nodes = CreateDefaultSkills();
        var ui = Object.FindAnyObjectByType<GameUIController>(FindObjectsInactive.Include);
        if (ui == null)
        {
            Debug.Log($"스킬 {nodes.Count}개를 {Dir} 에 만들었어요. 씬에 GameUI 가 없어서 SkillTree 는 안 붙였어요.");
            return;
        }
        Attach(ui, nodes);
        EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
        Debug.Log($"스킬 {nodes.Count}개를 만들고 {ui.name} 에 SkillTree 를 붙였어요. 씬을 저장해 주세요.", ui);
    }

    // 배치 모드용: 기본 스킬 만들기 → 모든 UI 씬 다시 만들기 (SkillTree 가 붙음)
    //   Unity -batchmode -quit -projectPath . -executeMethod SkillTreeSetup.BatchBuild
    public static void BatchBuild()
    {
        CreateDefaultSkills();
        GameUISetup.BuildAll();
    }

    // GameUI 에 SkillTree 붙이기 (GameUISetup.CreateUI 에서도 씀)
    public static SkillTree Attach(GameUIController ui, List<SkillNode> nodes = null)
    {
        var tree = ui.GetComponent<SkillTree>();
        if (tree == null) tree = ui.gameObject.AddComponent<SkillTree>();
        tree.wallet = ui;
        tree.nodes = nodes ?? LoadSkills();
        EditorUtility.SetDirty(tree);
        return tree;
    }

    // Assets/Data/Skills 의 스킬 전부 (종류 → 칸 순서)
    public static List<SkillNode> LoadSkills()
    {
        if (!AssetDatabase.IsValidFolder(Dir)) return new List<SkillNode>();
        return AssetDatabase.FindAssets("t:SkillNode", new[] { Dir })
            .Select(g => AssetDatabase.LoadAssetAtPath<SkillNode>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(n => n != null)
            .OrderBy(n => n.category).ThenBy(n => n.gridPosition.y).ThenBy(n => n.gridPosition.x)
            .ToList();
    }

    static List<SkillNode> CreateDefaultSkills()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Data", "Skills");

        var made = new Dictionary<string, SkillNode>();
        foreach (var d in Defaults)
        {
            var path = $"{Dir}/{d.file}.asset";
            var node = AssetDatabase.LoadAssetAtPath<SkillNode>(path);
            if (node == null)
            {
                node = ScriptableObject.CreateInstance<SkillNode>();
                node.displayName = d.name;
                node.description = d.desc;
                node.category = d.cat;
                node.gridPosition = d.pos;
                node.maxLevel = d.max;
                node.currency = d.cur;
                node.baseCost = d.cost;
                node.costGrowth = d.growth;
                node.effects.Add(new SkillEffect { stat = d.stat, perLevel = d.per, weaponIndex = d.weapon });
                AssetDatabase.CreateAsset(node, path);
            }
            made[d.file] = node;
        }
        // 먼저 배울 스킬은 다 만든 다음에 연결
        foreach (var d in Defaults)
        {
            if (string.IsNullOrEmpty(d.req) || !made.TryGetValue(d.req, out var req)) continue;
            var node = made[d.file];
            if (node.requires.Count > 0) continue;
            node.requires.Add(new SkillRequirement { skill = req, level = d.reqLevel });
            EditorUtility.SetDirty(node);
        }
        AssetDatabase.SaveAssets();
        return LoadSkills();
    }
}
