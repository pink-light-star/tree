using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// 테크 트리 처음 만들기 (한 번만 쓰면 됨)
//   1. 메뉴 Tree > Create Default Skills : Assets/Data/Skills 에 기본 기술 24개를 만든다 (이미 있으면 그대로 둠).
//   2. 메뉴 Tree > Build Legacy UI 를 누르면 GameUI 안에 테크 트리 창(SkillTreeWindow)이 같이 만들어진다.
// 그다음부터는 기술 파일은 Inspector 에서, 칸 위치는 씬에서 고친다.
// (Build Legacy UI 를 다시 누르면 씬에서 옮긴 칸 위치는 처음대로 돌아가요)
public static class SkillTreeSetup
{
    const string SkillDir = "Assets/Data/Skills";
    const string ArtDir = "Assets/Art/UI/SkillTree/Resources/SkillTree/";
    const string IconDir = ArtDir + "Icons/";

    // 기본 기술: 파일 이름, 이름, 설명, 효과, 레벨당 값, 최고 레벨, 값, 값 증가, 나무로 배움, 무기, 아이콘, 먼저 배울 기술, 그 레벨, 창 위치
    class Default
    {
        public string file, name, desc, icon, need;
        public SkillStat stat;
        public float value, growth;
        public int maxLevel, cost, weapon, needLevel;
        public bool trees;
        public int[] costs;   // 레벨마다 값을 직접 적을 때
        public Vector2 pos;
    }

    static readonly List<Default> Defaults = new List<Default>
    {
        // 무기 (weapon: 0 도끼, 1 전기톱, 2 큰 도끼, 3 톱, 4 원형 톱. -1 이면 모든 무기)
        new Default { file = "무기_날갈기", name = "날 갈기", desc = "모든 무기의 공격력이 5 올라요.", stat = SkillStat.AttackPower, value = 5, maxLevel = 3, cost = 10, growth = 2f, weapon = -1, icon = "whetstone", pos = new Vector2(-380, -50) },
        new Default { file = "무기_손목힘", name = "손목 힘", desc = "무기를 15% 빨리 휘둘러요.", stat = SkillStat.SwingSpeed, value = 15, maxLevel = 3, cost = 15, growth = 2f, weapon = -1, icon = "muscle", need = "무기_날갈기", needLevel = 1, pos = new Vector2(-515, -135) },
        new Default { file = "무기_넓게베기", name = "넓게 베기", desc = "공격 범위가 20% 넓어져요.", stat = SkillStat.HitRange, value = 20, maxLevel = 2, cost = 25, growth = 2f, weapon = -1, icon = "range", need = "무기_손목힘", needLevel = 1, pos = new Vector2(-655, -185) },
        new Default { file = "무기_도끼숙련", name = "도끼 숙련", desc = "도끼의 공격력이 5 올라요.", stat = SkillStat.AttackPower, value = 5, maxLevel = 2, cost = 10, growth = 2f, weapon = 0, icon = "axe", need = "무기_날갈기", needLevel = 1, pos = new Vector2(-275, 70) },
        new Default { file = "무기_큰도끼숙련", name = "큰 도끼 숙련", desc = "큰 도끼를 10% 빨리 휘둘러요.", stat = SkillStat.SwingSpeed, value = 10, maxLevel = 3, cost = 15, growth = 2f, weapon = 2, icon = "greataxe", need = "무기_날갈기", needLevel = 1, pos = new Vector2(-410, 110) },
        new Default { file = "무기_묵직한한방", name = "묵직한 한 방", desc = "큰 도끼의 공격력이 10 올라요.", stat = SkillStat.AttackPower, value = 10, maxLevel = 2, cost = 25, growth = 2f, weapon = 2, icon = "heavy", need = "무기_큰도끼숙련", needLevel = 1, pos = new Vector2(-545, 200) },
        new Default { file = "무기_효율적운영", name = "효율적 운영", desc = "전기톱을 아껴 써서 나무 3그루를 더 벨 수 있어요.", stat = SkillStat.Durability, value = 3, maxLevel = 3, cost = 50, growth = 2f, weapon = 1, icon = "chainsaw", costs = new[] { 50, 100, 150 }, need = "무기_큰도끼숙련", needLevel = 1, pos = new Vector2(-410, 250) },
        new Default { file = "무기_튼튼한체인", name = "튼튼한 체인", desc = "전기톱으로 나무 2그루를 더 벨 수 있어요.", stat = SkillStat.Durability, value = 2, maxLevel = 2, cost = 80, growth = 2f, weapon = 1, icon = "engine", need = "무기_효율적운영", needLevel = 1, pos = new Vector2(-415, 390) },
        new Default { file = "무기_톱질연습", name = "톱질 연습", desc = "톱을 15% 빨리 켜요.", stat = SkillStat.SwingSpeed, value = 15, maxLevel = 3, cost = 20, growth = 2f, weapon = 3, icon = "saw", need = "무기_날갈기", needLevel = 1, pos = new Vector2(-530, 25) },
        new Default { file = "무기_톱니세우기", name = "톱니 세우기", desc = "톱의 공격력이 5 올라요.", stat = SkillStat.AttackPower, value = 5, maxLevel = 2, cost = 30, growth = 2f, weapon = 3, icon = "teeth", need = "무기_톱질연습", needLevel = 1, pos = new Vector2(-660, -40) },
        new Default { file = "무기_단단한톱날", name = "단단한 톱날", desc = "원형 톱의 공격력이 3 올라요.", stat = SkillStat.AttackPower, value = 3, maxLevel = 2, cost = 40, growth = 2f, weapon = 4, icon = "circular_saw", need = "무기_톱질연습", needLevel = 1, pos = new Vector2(-660, 110) },
        new Default { file = "무기_톱날관리", name = "톱날 관리", desc = "원형 톱으로 나무 3그루를 더 벨 수 있어요.", stat = SkillStat.Durability, value = 3, maxLevel = 3, cost = 40, growth = 2f, weapon = 4, icon = "blade_care", costs = new[] { 40, 80, 120 }, need = "무기_단단한톱날", needLevel = 1, pos = new Vector2(-795, 165) },
        new Default { file = "무기_급소노리기", name = "급소 노리기", desc = "가끔 급소를 때려서 2배로 아프게 때려요.", stat = SkillStat.CritChance, value = 10, maxLevel = 3, cost = 30, growth = 2f, weapon = -1, icon = "target", need = "무기_넓게베기", needLevel = 1, pos = new Vector2(-795, -135) },
        new Default { file = "무기_장작패기", name = "장작 패기", desc = "도끼를 15% 빨리 휘둘러요.", stat = SkillStat.SwingSpeed, value = 15, maxLevel = 2, cost = 15, growth = 2f, weapon = 0, icon = "split_log", need = "무기_도끼숙련", needLevel = 1, pos = new Vector2(-270, 205) },
        new Default { file = "무기_회전베기", name = "회전 베기", desc = "큰 도끼의 공격 범위가 20% 넓어져요.", stat = SkillStat.HitRange, value = 20, maxLevel = 2, cost = 40, growth = 2f, weapon = 2, icon = "spin", need = "무기_묵직한한방", needLevel = 1, pos = new Vector2(-675, 290) },
        new Default { file = "무기_튼튼한손잡이", name = "튼튼한 손잡이", desc = "나무를 베도 가끔 무기가 닳지 않아요.", stat = SkillStat.SaveDurability, value = 10, maxLevel = 3, cost = 60, growth = 2f, weapon = -1, icon = "shield", need = "무기_효율적운영", needLevel = 1, pos = new Vector2(-285, 345) },
        new Default { file = "무기_엔진정비", name = "엔진 정비", desc = "나무를 베도 가끔 전기톱이 닳지 않아요.", stat = SkillStat.SaveDurability, value = 5, maxLevel = 3, cost = 80, growth = 2f, weapon = 1, icon = "flame", need = "무기_튼튼한체인", needLevel = 1, pos = new Vector2(-555, 415) },
        new Default { file = "무기_기름칠", name = "기름칠", desc = "원형 톱으로 5% 빨리 베어요.", stat = SkillStat.SwingSpeed, value = 5, maxLevel = 2, cost = 60, growth = 2f, weapon = 4, icon = "oil", need = "무기_톱날관리", needLevel = 1, pos = new Vector2(-805, 310) },
        // 능력치
        new Default { file = "능력치_튼튼한다리", name = "튼튼한 다리", desc = "걷기 속도가 10% 빨라져요.", stat = SkillStat.WalkSpeed, value = 10, maxLevel = 3, cost = 10, growth = 2f, weapon = -1, icon = "leg", pos = new Vector2(0, 50) },
        new Default { file = "능력치_달리기연습", name = "달리기 연습", desc = "달리기 속도가 10% 빨라져요.", stat = SkillStat.RunSpeed, value = 10, maxLevel = 3, cost = 10, growth = 2f, weapon = -1, icon = "run", need = "능력치_튼튼한다리", needLevel = 1, pos = new Vector2(-140, 135) },
        new Default { file = "능력치_바람처럼", name = "바람처럼", desc = "달리기 속도가 10% 더 빨라져요.", stat = SkillStat.RunSpeed, value = 10, maxLevel = 2, cost = 20, growth = 2f, weapon = -1, icon = "wind", need = "능력치_달리기연습", needLevel = 2, pos = new Vector2(-140, 270) },
        new Default { file = "능력치_가벼운신발", name = "가벼운 신발", desc = "걷기 속도가 10% 더 빨라져요.", stat = SkillStat.WalkSpeed, value = 10, maxLevel = 2, cost = 10, growth = 2f, weapon = -1, icon = "boot", need = "능력치_튼튼한다리", needLevel = 2, pos = new Vector2(0, 185) },
        new Default { file = "능력치_나무꾼체력", name = "나무꾼 체력", desc = "무기를 10% 빨리 휘둘러요.", stat = SkillStat.SwingSpeed, value = 10, maxLevel = 2, cost = 15, growth = 2f, weapon = -1, icon = "heart", trees = true, need = "능력치_튼튼한다리", needLevel = 2, pos = new Vector2(140, 135) },
        new Default { file = "능력치_긴팔", name = "긴 팔", desc = "공격 범위가 15% 넓어져요.", stat = SkillStat.HitRange, value = 15, maxLevel = 2, cost = 25, growth = 2f, weapon = -1, icon = "long_arm", need = "능력치_나무꾼체력", needLevel = 1, pos = new Vector2(140, 270) },
        new Default { file = "능력치_번개걸음", name = "번개 걸음", desc = "달리기 속도가 10% 더 빨라져요.", stat = SkillStat.RunSpeed, value = 10, maxLevel = 2, cost = 40, growth = 2f, weapon = -1, icon = "wings", need = "능력치_바람처럼", needLevel = 1, pos = new Vector2(-140, 405) },
        new Default { file = "능력치_살금살금", name = "살금살금", desc = "나무가 플레이어를 15% 늦게 알아채요.", stat = SkillStat.Stealth, value = 15, maxLevel = 3, cost = 20, growth = 2f, weapon = -1, icon = "footprint", need = "능력치_가벼운신발", needLevel = 1, pos = new Vector2(0, 310) },
        new Default { file = "능력치_버티기", name = "버티기", desc = "단단한 나무에 튕겨도 25% 덜 밀려나요.", stat = SkillStat.Steady, value = 25, maxLevel = 3, cost = 25, growth = 2f, weapon = -1, icon = "barbell", trees = true, need = "능력치_나무꾼체력", needLevel = 1, pos = new Vector2(265, 205) },
        new Default { file = "능력치_거인의힘", name = "거인의 힘", desc = "모든 무기의 공격력이 5 더 올라요.", stat = SkillStat.AttackPower, value = 5, maxLevel = 2, cost = 60, growth = 2f, weapon = -1, icon = "power", need = "능력치_긴팔", needLevel = 1, pos = new Vector2(140, 405) },
        new Default { file = "능력치_세계수의축복", name = "세계수의 축복", desc = "세계수가 힘을 줘요. 모든 무기의 공격력이 10 올라요.", stat = SkillStat.AttackPower, value = 10, maxLevel = 1, cost = 300, growth = 2f, weapon = -1, icon = "world_tree", need = "능력치_살금살금", needLevel = 2, pos = new Vector2(0, 438) },
        // 재화
        new Default { file = "재화_나무꾼요령", name = "나무꾼 요령", desc = "나무를 쓰러뜨리면 1그루 더 얻어요.", stat = SkillStat.TreeGain, value = 1, maxLevel = 3, cost = 10, growth = 2f, weapon = -1, icon = "logs", trees = true, pos = new Vector2(295, 40) },
        new Default { file = "재화_나무보따리", name = "나무 보따리", desc = "나무를 쓰러뜨리면 1그루 더 얻어요.", stat = SkillStat.TreeGain, value = 1, maxLevel = 2, cost = 20, growth = 2f, weapon = -1, icon = "sack", trees = true, need = "재화_나무꾼요령", needLevel = 2, pos = new Vector2(395, 195) },
        new Default { file = "재화_장사수완", name = "장사 수완", desc = "코인을 20% 더 벌어요.", stat = SkillStat.CoinGain, value = 20, maxLevel = 3, cost = 15, growth = 2f, weapon = -1, icon = "coin", pos = new Vector2(405, -80) },
        new Default { file = "재화_흥정의달인", name = "흥정의 달인", desc = "코인을 15% 더 벌어요.", stat = SkillStat.CoinGain, value = 15, maxLevel = 2, cost = 30, growth = 2f, weapon = -1, icon = "coins", need = "재화_장사수완", needLevel = 2, pos = new Vector2(595, 20) },
        new Default { file = "재화_단골손님", name = "단골 손님", desc = "상점 물건이 5% 싸져요.", stat = SkillStat.ShopDiscount, value = 5, maxLevel = 4, cost = 5, growth = 2f, weapon = -1, icon = "tag", need = "재화_장사수완", needLevel = 1, pos = new Vector2(565, -140) },
        new Default { file = "재화_단골우대", name = "단골 우대", desc = "상점 물건이 5% 더 싸져요.", stat = SkillStat.ShopDiscount, value = 5, maxLevel = 2, cost = 20, growth = 2f, weapon = -1, icon = "crown", need = "재화_단골손님", needLevel = 2, pos = new Vector2(710, -110) },
        new Default { file = "재화_새싹돌보기", name = "새싹 돌보기", desc = "베어 낸 나무가 20% 빨리 다시 자라요.", stat = SkillStat.RegrowSpeed, value = 20, maxLevel = 3, cost = 15, growth = 2f, weapon = -1, icon = "sprout", trees = true, need = "재화_나무꾼요령", needLevel = 1, pos = new Vector2(450, 55) },
        new Default { file = "재화_풍년", name = "풍년", desc = "가끔 나무를 2배로 얻어요.", stat = SkillStat.LuckyTree, value = 10, maxLevel = 3, cost = 25, growth = 2f, weapon = -1, icon = "apple", trees = true, need = "재화_나무보따리", needLevel = 1, pos = new Vector2(385, 345) },
        new Default { file = "재화_행운의클로버", name = "행운의 클로버", desc = "가끔 코인을 2배로 벌어요.", stat = SkillStat.LuckyCoin, value = 10, maxLevel = 3, cost = 40, growth = 2f, weapon = -1, icon = "clover", need = "재화_흥정의달인", needLevel = 1, pos = new Vector2(725, 150) },
        new Default { file = "재화_보물상자", name = "보물 상자", desc = "코인을 20% 더 벌어요.", stat = SkillStat.CoinGain, value = 20, maxLevel = 2, cost = 80, growth = 2f, weapon = -1, icon = "chest", need = "재화_흥정의달인", needLevel = 2, pos = new Vector2(570, 245) },
        new Default { file = "재화_선물꾸러미", name = "선물 꾸러미", desc = "상점 물건이 5% 더 싸져요.", stat = SkillStat.ShopDiscount, value = 5, maxLevel = 2, cost = 50, growth = 2f, weapon = -1, icon = "gift", need = "재화_단골우대", needLevel = 2, pos = new Vector2(805, 15) },
    };

    // 갈래: 아이콘, 위치, 그 갈래에서 바로 뻗는 기술
    static readonly string[] GroupIcons = { "g_weapon_0", "g_body_0", "g_coin_0" };
    static readonly Vector2[] GroupPos = { new Vector2(-225, -110), new Vector2(0, -80), new Vector2(225, -110) };
    const float SlotSize = 72f;   // 기술 칸 크기 (아이콘은 도트 2배 = 64)
    static readonly string[] GroupPrefix = { "무기_", "능력치_", "재화_" };

    [MenuItem("Tree/Create Default Skills (기본 기술 만들기)")]
    public static void CreateDefaultSkills()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
        if (!AssetDatabase.IsValidFolder(SkillDir)) AssetDatabase.CreateFolder("Assets/Data", "Skills");

        foreach (Default d in Defaults)
        {
            string path = SkillDir + "/" + d.file + ".asset";
            if (AssetDatabase.LoadAssetAtPath<SkillData>(path) != null) continue;
            SkillData s = ScriptableObject.CreateInstance<SkillData>();
            s.skillName = d.name;
            s.description = d.desc;
            s.stat = d.stat;
            s.valuePerLevel = d.value;
            s.maxLevel = d.maxLevel;
            s.cost = d.cost;
            s.costGrowth = d.growth;
            s.costPerLevel = d.costs;
            s.payWithTrees = d.trees;
            s.weaponIndex = d.weapon;
            s.icons = LoadIcons(d.icon);
            AssetDatabase.CreateAsset(s, path);
        }
        // 먼저 배울 기술 연결 (파일이 다 생긴 다음에)
        foreach (Default d in Defaults)
        {
            if (string.IsNullOrEmpty(d.need)) continue;
            SkillData s = LoadSkill(d.file);
            if (s.needSkill != null) continue;
            s.needSkill = LoadSkill(d.need);
            s.needLevel = d.needLevel;
            EditorUtility.SetDirty(s);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("기본 기술을 " + SkillDir + " 에 만들었어요.");
    }

    // 배치 모드: 기본 기술 만들기 → UI 씬 다시 만들기 (창 포함)
    public static void BatchBuild()
    {
        CreateDefaultSkills();
        GameUISetup.BuildAll();
    }

    static SkillData LoadSkill(string file)
    {
        return AssetDatabase.LoadAssetAtPath<SkillData>(SkillDir + "/" + file + ".asset");
    }

    // 아이콘 이름 → [이름_0, 이름_1, ...]
    static Sprite[] LoadIcons(string name)
    {
        List<Sprite> list = new List<Sprite>();
        for (int i = 0; i <= 5; i++)
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + name + "_" + i + ".png");
            if (s == null) break;
            list.Add(s);
        }
        return list.ToArray();
    }

    // ================= 창 만들기 (GameUISetup.CreateUI 가 부름) =================
    public static void Build(Transform root, GameUIController ctrl)
    {
        CreateDefaultSkills();
        Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/CookieRun-Regular.otf");
        Font bold = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/CookieRun-Bold.otf");
        Sprite box = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "skill_box.png");

        SkillTree tree = ctrl.gameObject.AddComponent<SkillTree>();
        SkillTreeUI ui = ctrl.gameObject.AddComponent<SkillTreeUI>();

        // 창 (화면 전체를 어둡게) + 판
        RectTransform window = Box(root, "SkillTreeWindow", Vector2.zero, Vector2.zero);
        window.anchorMin = Vector2.zero;
        window.anchorMax = Vector2.one;
        window.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);

        RectTransform panel = Box(window, "Panel", Vector2.zero, new Vector2(1860, 1050));
        Sliced(panel, box, 3);

        Text title = Label(panel, "Title", "테크 트리", bold, 44, TextAnchor.UpperLeft, new Vector2(-680, 465), new Vector2(400, 60));
        Text money = Label(panel, "Money", "", font, 30, TextAnchor.UpperRight, new Vector2(520, 462), new Vector2(600, 50));

        RectTransform close = Box(panel, "CloseButton", new Vector2(872, 470), new Vector2(56, 56));
        Button closeButton = close.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = Sliced(close, box, 2);
        Label(close, "X", "X", bold, 32, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(56, 56));

        // 나무: 이 안에서 칸과 가지가 같은 기준 (가운데 0,0)
        RectTransform treeArea = Box(panel, "Tree", Vector2.zero, new Vector2(1860, 1050));

        // 나무 그림 먼저 (칸 밑에 깔리게). 도트 3배라 크기는 3의 배수
        RectTransform drawing = Box(treeArea, "Drawing", Vector2.zero, new Vector2(1836, 1026));
        drawing.gameObject.AddComponent<RawImage>().raycastTarget = false;
        RectTransform fork = Box(treeArea, "Fork", new Vector2(0, -215), Vector2.zero);
        RectTransform trunk = Box(treeArea, "Trunk", new Vector2(0, -325), Vector2.zero);
        SerializedObject d1 = new SerializedObject(drawing.gameObject.AddComponent<TechTreeDrawing>());
        d1.FindProperty("fork").objectReferenceValue = fork;
        d1.FindProperty("trunk").objectReferenceValue = trunk;
        d1.ApplyModifiedPropertiesWithoutUndo();

        Dictionary<string, RectTransform> spots = new Dictionary<string, RectTransform>();
        RectTransform[] groups = new RectTransform[GroupIcons.Length];
        for (int g = 0; g < GroupIcons.Length; g++)
            groups[g] = Box(treeArea, "Group_" + GroupPrefix[g].TrimEnd('_'), GroupPos[g], new Vector2(72, 72));
        foreach (Default d in Defaults)
            spots[d.file] = Box(treeArea, "Skill_" + d.file, d.pos, new Vector2(SlotSize, SlotSize));

        for (int g = 0; g < groups.Length; g++)
            AddBranch(treeArea, fork, groups[g]);
        foreach (Default d in Defaults)
        {
            RectTransform from = !string.IsNullOrEmpty(d.need) ? spots[d.need] : groups[GroupIndex(d.file)];
            AddBranch(treeArea, from, spots[d.file]);
        }

        // 갈래 아이콘 (가지 위에 그리게 맨 뒤로)
        for (int g = 0; g < groups.Length; g++)
        {
            groups[g].SetAsLastSibling();
            Sliced(groups[g], box, 2);
            Icon(groups[g], AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + GroupIcons[g] + ".png"), 64);
        }

        // 기술 칸
        foreach (Default d in Defaults)
        {
            RectTransform rt = spots[d.file];
            rt.SetAsLastSibling();
            Image frame = rt.gameObject.AddComponent<Image>();
            frame.sprite = box;
            Outline line = rt.gameObject.AddComponent<Outline>();
            line.effectColor = new Color(1f, 0.93f, 0.3f, 1f);
            line.effectDistance = new Vector2(5, -5);
            line.enabled = false;
            Button button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            button.transition = Selectable.Transition.None;
            Image icon = Icon(rt, null, 64);

            SkillSlot slot = rt.gameObject.AddComponent<SkillSlot>();
            SerializedObject so = new SerializedObject(slot);
            so.FindProperty("skill").objectReferenceValue = LoadSkill(d.file);
            so.FindProperty("frame").objectReferenceValue = frame;
            so.FindProperty("icon").objectReferenceValue = icon;
            so.FindProperty("selectLine").objectReferenceValue = line;
            so.ApplyModifiedPropertiesWithoutUndo();
            icon.sprite = LoadSkill(d.file).GetIcon(0);
        }

        // 설명 상자
        // 나무 그림이 창을 꽉 채우니 제목·돈·닫기 버튼을 그 앞으로
        PaperEdge(title);
        PaperEdge(money);
        title.transform.SetAsLastSibling();
        money.transform.SetAsLastSibling();
        close.SetAsLastSibling();

        RectTransform info = Box(panel, "Info", new Vector2(0, -430), new Vector2(1460, 150));
        Sliced(info, box, 2);
        Text nameText = Label(info, "Name", "", bold, 32, TextAnchor.UpperLeft, new Vector2(-180, 47), new Vector2(1040, 44));
        Text infoText = Label(info, "Info", "", font, 24, TextAnchor.UpperLeft, new Vector2(-180, -13), new Vector2(1040, 90));
        RectTransform up = Box(info, "UpgradeButton", new Vector2(540, 0), new Vector2(320, 90));
        Button upgradeButton = up.gameObject.AddComponent<Button>();
        upgradeButton.targetGraphic = Sliced(up, box, 3);
        ColorBlock colors = upgradeButton.colors;
        colors.disabledColor = new Color(0.45f, 0.42f, 0.4f, 1f);
        upgradeButton.colors = colors;
        Text upgradeText = Label(up, "Label", "배우기", bold, 28, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(320, 90));

        // 연결
        SerializedObject s2 = new SerializedObject(ui);
        s2.FindProperty("tree").objectReferenceValue = tree;
        s2.FindProperty("window").objectReferenceValue = window.gameObject;
        s2.FindProperty("moneyText").objectReferenceValue = money;
        s2.FindProperty("nameText").objectReferenceValue = nameText;
        s2.FindProperty("infoText").objectReferenceValue = infoText;
        s2.FindProperty("upgradeButton").objectReferenceValue = upgradeButton;
        s2.FindProperty("upgradeText").objectReferenceValue = upgradeText;
        s2.FindProperty("closeButton").objectReferenceValue = closeButton;
        s2.FindProperty("openButton").objectReferenceValue = BuildHudButton(root, font);
        s2.ApplyModifiedPropertiesWithoutUndo();
        SerializedObject s3 = new SerializedObject(tree);
        s3.FindProperty("wallet").objectReferenceValue = ctrl;
        s3.ApplyModifiedPropertiesWithoutUndo();

        window.gameObject.SetActive(false);   // 씬 편집할 때 가리지 않게 (Hierarchy 에서 체크하면 보임)
    }

    // 오른쪽 위 HUD 의 설정 버튼 왼쪽에 테크 트리 버튼 (아래에 작게 K)
    static Button BuildHudButton(Transform root, Font font)
    {
        Transform hud = root.Find("HUD");
        if (hud == null) return null;
        RectTransform rt = Box(hud, "SkillTreeButton", Vector2.zero, new Vector2(48, 48));
        LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
        le.minWidth = 48;
        le.preferredWidth = 48;
        le.minHeight = 48;
        le.preferredHeight = 48;
        Transform settings = hud.Find("SettingsButton");
        if (settings != null) rt.SetSiblingIndex(settings.GetSiblingIndex());

        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "skilltree_button.png");
        img.preserveAspect = true;
        Button button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        Navigation nav = button.navigation;
        nav.mode = Navigation.Mode.None;   // Space 가 버튼을 누르지 않게
        button.navigation = nav;

        Text key = Label(rt, "Key", "K", font, 16, TextAnchor.LowerRight, new Vector2(6, -6), new Vector2(48, 48));
        key.raycastTarget = false;
        key.color = Color.white;
        key.gameObject.AddComponent<Outline>().effectColor = Color.black;
        return button;
    }

    static int GroupIndex(string file)
    {
        for (int g = 0; g < GroupPrefix.Length; g++)
            if (file.StartsWith(GroupPrefix[g])) return g;
        return 0;
    }

    // 가지 하나 (그림은 TechTreeDrawing 이 그림)
    static void AddBranch(RectTransform parent, RectTransform from, RectTransform to)
    {
        RectTransform rt = Box(parent, "Branch_" + to.name, Vector2.zero, Vector2.zero);
        SkillBranch b = rt.gameObject.AddComponent<SkillBranch>();
        SerializedObject so = new SerializedObject(b);
        so.FindProperty("from").objectReferenceValue = from;
        so.FindProperty("to").objectReferenceValue = to;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---- 부품 ----
    static RectTransform Box(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static Image Sliced(RectTransform rt, Sprite sprite, int scale)
    {
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f / scale;
        return img;
    }

    static Image Icon(RectTransform parent, Sprite sprite, float size)
    {
        RectTransform rt = Box(parent, "Icon", Vector2.zero, new Vector2(size, size));
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    // 잎에 살짝 겹쳐도 읽히게 글자 둘레를 종이색으로
    static void PaperEdge(Text text)
    {
        Outline line = text.gameObject.AddComponent<Outline>();
        line.effectColor = new Color32(254, 215, 135, 255);
        line.effectDistance = new Vector2(4, -4);
    }

    static Text Label(RectTransform parent, string name, string text, Font font, int size, TextAnchor align, Vector2 pos, Vector2 boxSize)
    {
        RectTransform rt = Box(parent, name, pos, boxSize);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.color = new Color32(92, 52, 28, 255);
        t.alignment = align;
        t.text = text;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}
