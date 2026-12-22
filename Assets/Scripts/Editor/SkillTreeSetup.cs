using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// 스킬 트리 처음 만들기 (한 번만 쓰면 됨)
//   1. 메뉴 Tree > Create Default Skills : Assets/Data/Skills 에 기본 스킬 10개를 만든다 (이미 있으면 그대로 둠).
//   2. 메뉴 Tree > Build Legacy UI 를 누르면 GameUI 안에 스킬 트리 창(SkillTreeWindow)이 같이 만들어진다.
// 그다음부터는 스킬 파일은 Inspector 에서, 칸 위치는 씬에서 고친다.
// (Build Legacy UI 를 다시 누르면 씬에서 옮긴 칸 위치는 처음대로 돌아가요)
public static class SkillTreeSetup
{
    const string SkillDir = "Assets/Data/Skills";
    const string ArtDir = "Assets/Art/UI/SkillTree/Resources/SkillTree/";
    const string IconDir = ArtDir + "Icons/";

    // 기본 스킬: 파일 이름, 이름, 설명, 효과, 레벨당 값, 최고 레벨, 값, 값 증가, 나무로 배움, 무기, 아이콘, 먼저 배울 스킬, 그 레벨, 창 위치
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
        // 무기
        new Default { file = "무기_날갈기", name = "날 갈기", desc = "나무가 1방 덜 맞고도 쓰러져요.", stat = SkillStat.AttackPower, value = 1, maxLevel = 3, cost = 10, growth = 2f, weapon = -1, icon = "axe", pos = new Vector2(-470, 90) },
        new Default { file = "무기_손목힘", name = "손목 힘", desc = "무기를 15% 빨리 휘둘러요.", stat = SkillStat.SwingSpeed, value = 15, maxLevel = 3, cost = 15, growth = 2f, weapon = -1, icon = "muscle", need = "무기_날갈기", needLevel = 1, pos = new Vector2(-620, 200) },
        new Default { file = "무기_넓게베기", name = "넓게 베기", desc = "공격 범위가 20% 넓어져요.", stat = SkillStat.HitRange, value = 20, maxLevel = 2, cost = 25, growth = 2f, weapon = -1, icon = "range", need = "무기_손목힘", needLevel = 1, pos = new Vector2(-670, 340) },
        new Default { file = "무기_큰도끼숙련", name = "큰 도끼 숙련", desc = "큰 도끼를 10% 빨리 휘둘러요.", stat = SkillStat.SwingSpeed, value = 10, maxLevel = 3, cost = 15, growth = 2f, weapon = 2, icon = "greataxe", need = "무기_날갈기", needLevel = 1, pos = new Vector2(-430, 265) },
        new Default { file = "무기_효율적운영", name = "효율적 운영", desc = "전기톱을 아껴 써서 나무 3그루를 더 벨 수 있어요.", stat = SkillStat.Durability, value = 3, maxLevel = 3, cost = 50, growth = 2f, costs = new[] { 50, 100, 150 }, weapon = 1, icon = "chainsaw", need = "무기_큰도끼숙련", needLevel = 1, pos = new Vector2(-370, 400) },
        // 능력치
        new Default { file = "능력치_튼튼한다리", name = "튼튼한 다리", desc = "걷기 속도가 10% 빨라져요.", stat = SkillStat.WalkSpeed, value = 10, maxLevel = 3, cost = 10, growth = 2f, weapon = -1, icon = "leg", pos = new Vector2(0, 150) },
        new Default { file = "능력치_달리기연습", name = "달리기 연습", desc = "달리기 속도가 10% 빨라져요.", stat = SkillStat.RunSpeed, value = 10, maxLevel = 3, cost = 10, growth = 2f, weapon = -1, icon = "run", need = "능력치_튼튼한다리", needLevel = 1, pos = new Vector2(-100, 300) },
        new Default { file = "능력치_나무꾼체력", name = "나무꾼 체력", desc = "무기를 10% 빨리 휘둘러요.", stat = SkillStat.SwingSpeed, value = 10, maxLevel = 2, cost = 15, growth = 2f, trees = true, weapon = -1, icon = "muscle", need = "능력치_튼튼한다리", needLevel = 2, pos = new Vector2(100, 300) },
        // 재화
        new Default { file = "재화_나무꾼요령", name = "나무꾼 요령", desc = "나무를 쓰러뜨리면 1그루 더 얻어요.", stat = SkillStat.TreeGain, value = 1, maxLevel = 3, cost = 10, growth = 2f, trees = true, weapon = -1, icon = "logs", pos = new Vector2(375, 125) },
        new Default { file = "재화_장사수완", name = "장사 수완", desc = "코인을 20% 더 벌어요.", stat = SkillStat.CoinGain, value = 20, maxLevel = 3, cost = 15, growth = 2f, weapon = -1, icon = "coin", pos = new Vector2(565, 55) },
        new Default { file = "재화_단골손님", name = "단골 손님", desc = "상점 물건이 5% 싸져요.", stat = SkillStat.ShopDiscount, value = 5, maxLevel = 4, cost = 5, growth = 2f, weapon = -1, icon = "tag", need = "재화_장사수완", needLevel = 1, pos = new Vector2(615, 200) },
    };

    // 갈래: 아이콘, 위치, 그 갈래에서 바로 뻗는 스킬
    static readonly string[] GroupIcons = { "axe_0", "muscle_0", "coin_0" };
    static readonly Vector2[] GroupPos = { new Vector2(-420, -50), new Vector2(0, 0), new Vector2(420, -50) };
    static readonly string[] GroupPrefix = { "무기_", "능력치_", "재화_" };

    [MenuItem("Tree/Create Default Skills (기본 스킬 만들기)")]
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
        // 먼저 배울 스킬 연결 (파일이 다 생긴 다음에)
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
        Debug.Log("기본 스킬을 " + SkillDir + " 에 만들었어요.");
    }

    // 배치 모드: 기본 스킬 만들기 → UI 씬 다시 만들기 (창 포함)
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
        Sprite branch = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "skill_branch.png");
        Sprite trunk = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "skill_trunk.png");

        SkillTree tree = ctrl.gameObject.AddComponent<SkillTree>();
        SkillTreeUI ui = ctrl.gameObject.AddComponent<SkillTreeUI>();

        // 창 (화면 전체를 어둡게) + 판
        RectTransform window = Box(root, "SkillTreeWindow", Vector2.zero, Vector2.zero);
        window.anchorMin = Vector2.zero;
        window.anchorMax = Vector2.one;
        window.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);

        RectTransform panel = Box(window, "Panel", Vector2.zero, new Vector2(1560, 980));
        Sliced(panel, box, 3);

        Text title = Label(panel, "Title", "스킬 트리", bold, 44, TextAnchor.UpperLeft, new Vector2(-530, 420), new Vector2(400, 60));
        Text money = Label(panel, "Money", "", font, 30, TextAnchor.UpperRight, new Vector2(330, 420), new Vector2(600, 50));

        RectTransform close = Box(panel, "CloseButton", new Vector2(702, 425), new Vector2(56, 56));
        Button closeButton = close.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = Sliced(close, box, 2);
        Label(close, "X", "X", bold, 32, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(56, 56));

        // 나무: 이 안에서 칸과 가지가 같은 기준 (가운데 0,0)
        RectTransform treeArea = Box(panel, "Tree", Vector2.zero, new Vector2(1560, 980));

        // 가지 먼저 (칸 밑에 깔리게)
        RectTransform fork = Box(treeArea, "Fork", new Vector2(0, -130), Vector2.zero);
        Dictionary<string, RectTransform> spots = new Dictionary<string, RectTransform>();
        List<SkillBranch> branchList = new List<SkillBranch>();
        RectTransform[] groups = new RectTransform[GroupIcons.Length];
        for (int g = 0; g < GroupIcons.Length; g++)
            groups[g] = Box(treeArea, "Group_" + GroupPrefix[g].TrimEnd('_'), GroupPos[g], new Vector2(80, 80));
        foreach (Default d in Defaults)
            spots[d.file] = Box(treeArea, "Skill_" + d.file, d.pos, new Vector2(96, 96));

        for (int g = 0; g < groups.Length; g++)
            AddBranch(treeArea, branch, fork, groups[g], 3);
        foreach (Default d in Defaults)
        {
            RectTransform from = !string.IsNullOrEmpty(d.need) ? spots[d.need] : groups[GroupIndex(d.file)];
            AddBranch(treeArea, branch, from, spots[d.file], 2);
        }

        // 밑동
        RectTransform trunkRect = Box(treeArea, "Trunk", new Vector2(0, -190), new Vector2(60, 120));
        Image trunkImage = trunkRect.gameObject.AddComponent<Image>();
        trunkImage.sprite = trunk;
        trunkImage.raycastTarget = false;

        // 갈래 아이콘 (가지 위에 그리게 맨 뒤로)
        for (int g = 0; g < groups.Length; g++)
        {
            groups[g].SetAsLastSibling();
            Sliced(groups[g], box, 2);
            Icon(groups[g], AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + GroupIcons[g] + ".png"), 64);
        }

        // 스킬 칸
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
            Image icon = Icon(rt, null, 96);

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
        RectTransform info = Box(panel, "Info", new Vector2(0, -355), new Vector2(1460, 170));
        Sliced(info, box, 2);
        Text nameText = Label(info, "Name", "", bold, 32, TextAnchor.UpperLeft, new Vector2(-180, 45), new Vector2(1040, 44));
        Text infoText = Label(info, "Info", "", font, 24, TextAnchor.UpperLeft, new Vector2(-180, -20), new Vector2(1040, 90));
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

    // 오른쪽 위 HUD 의 설정 버튼 왼쪽에 스킬 트리 버튼 (아래에 작게 K)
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
        key.gameObject.AddComponent<Outline>().effectColor = Color.black;
        return button;
    }

    static int GroupIndex(string file)
    {
        for (int g = 0; g < GroupPrefix.Length; g++)
            if (file.StartsWith(GroupPrefix[g])) return g;
        return 0;
    }

    static void AddBranch(RectTransform parent, Sprite sprite, RectTransform from, RectTransform to, int scale)
    {
        RectTransform rt = Box(parent, "Branch_" + to.name, from.anchoredPosition, new Vector2(10, 27 * scale));
        rt.pivot = new Vector2(0f, 1f - 12.5f / 27f);   // 그림의 굵은 줄기(위에서 11~14px)가 선 위에
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        SkillBranch b = rt.gameObject.AddComponent<SkillBranch>();
        SerializedObject so = new SerializedObject(b);
        so.FindProperty("from").objectReferenceValue = from;
        so.FindProperty("to").objectReferenceValue = to;
        so.ApplyModifiedPropertiesWithoutUndo();

        // 편집기 Update 를 기다리지 않고 지금 모양 잡기
        Vector2 dir = to.anchoredPosition - from.anchoredPosition;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        rt.sizeDelta = new Vector2(dir.magnitude, rt.sizeDelta.y);
        rt.localEulerAngles = new Vector3(0, 0, angle);
        if (angle > 90f || angle < -90f) rt.localScale = new Vector3(1, -1, 1);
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
