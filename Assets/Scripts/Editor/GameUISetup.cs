using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 레거시 UI (Canvas + Image + Text + Button) 만들기.
// 메뉴
//   Tree > Build Legacy UI (모든 씬) : GameUI·UITest 씬을 새로 만들고, Farm 씬의 UI 를 새 UI 로 바꿈
//   Tree > Build Game UI           : Assets/Scenes/GameUI.unity (카메라 + 게임 UI)
//   Tree > Build UI Test Scene     : Assets/Scenes/UITest.unity (위 + UITester 시험 버튼)
// 만든 뒤에는 Hierarchy 에서 Canvas 아래 부품을 직접 옮기고 고쳐도 된다.
// (다시 메뉴를 누르면 처음 배치로 돌아가니 주의)
public static class GameUISetup
{
    const string ScenePath = "Assets/Scenes/GameUI.unity";
    const string TestScenePath = "Assets/Scenes/UITest.unity";
    const string FarmScenePath = "Assets/Scenes/Farm.unity";

    // 자작나무 칸 (Tools/birch_slots.lua 가 만듦). 원래 갈색 칸으로 되돌리려면 이름에서 _birch 를 빼기
    const string SlotArt = "Assets/Art/UI/inventory_birch.aseprite";
    const string HotbarSlotArt = "Assets/Art/UI/inventory.aseprite";   // 퀵슬롯 1~8 은 원래 갈색 나무
    const string SlotSwordArt = "Assets/Art/UI/inventory_sword_birch.aseprite";
    const string SlotHeadArt = "Assets/Art/UI/inventory_head_birch.aseprite";
    const string TreeCountArt = "Assets/Art/UI/tree_count.aseprite";
    const string CoinArt = "Assets/Art/UI/coin.aseprite";
    const string SettingArt = "Assets/Art/UI/setting.aseprite";

    // 상점 조각 그림 (Tools/shop_cut.lua 가 shop.aseprite 에서 자름) + 상인 대사 창
    const string ShopDir = "Assets/Art/UI/Shop/";
    const int Px = 4;   // 상점 그림 확대 배율 (픽셀이 안 뭉개지게 정수)

    // 글꼴: 쿠키런체
    const string FontPath = "Assets/Fonts/CookieRun-Regular.otf";
    const string BoldFontPath = "Assets/Fonts/CookieRun-Bold.otf";
    static Font font, boldFont;
    static Font UIFont => font != null ? font : font = LoadFont(FontPath);
    static Font UIBoldFont => boldFont != null ? boldFont : boldFont = LoadFont(BoldFontPath);

    // 상점에서 파는 물건. 씬을 만든 뒤 Inspector 에서 바꿔도 됨.
    //   weapon: 사면 생기는 무기 (아래 Weapons 에서 몇 번째인지, 1부터)
    //   남는 칸은 잠긴 칸(shop_x.aseprite)으로 보임
    static readonly (string name, string icon, int price, int weapon)[] ShopItems =
    {
        ("큰 도끼", "Assets/Art/Weapons/greataxe.aseprite", 25, 3),
        ("톱", "Assets/Art/Weapons/saw.aseprite", 60, 4),
        ("원형 톱", "Assets/Art/Weapons/circular_saw.aseprite", 100, 5),
        ("전기톱", "Assets/Art/Weapons/chainsaw.aseprite", 145, 2),
    };

    // 무기 목록 (순서를 바꾸면 상점·기술의 무기 번호가 꼬이니 새 무기는 맨 뒤에). 세기: 도끼 < 큰 도끼 < 톱 < 원형 톱 < 전기톱
    //   attack: 공격력 (나무 체력: 초록 40, 노랑 75, 빨강 100, 갈색 120, 검정 160) · seconds: 공격 한 번 시간 · tier: 단계 (1 초록, 2 노랑, 3 빨강, 4 갈색, 5 검정까지)
    //   도끼 보통, 큰 도끼 느리지만 셈, 톱 빠름, 원형 톱 약하지만 아주 빠름, 전기톱 세고 빠름
    //   몸 그림(body)은 Assets/Art/Character/Frames/<body>_N.png 이고 무기 그림과 프레임이 1:1 로 짝
    //   left: 무기 그림이 왼쪽으로 내려찍게 그려짐 · hit: 무기가 닿는 프레임 (이때 나무가 맞음)
    //   carry: 휘두르지 않을 때 앞쪽 손에 드는 위치 (오른쪽을 볼 때, 몸 가운데 기준 칸)
    //   fx: 이펙트 파일 · fxSide/fxDown/fxUp: 그 파일에서 옆/아래/위를 볼 때 쓸 태그 (비우면 첫 애니메이션을 모든 방향에)
    //   fxLeft: 옆 이펙트가 왼쪽을 봄 · fxHit: 이펙트의 맞는 프레임
    //   sideAt/downAt/upAt: 이펙트 자리 (발밑 기준 칸, sideAt 은 오른쪽을 볼 때)
    struct WeaponDef
    {
        public string name, desc, path, body, fx, fxSide, fxDown, fxUp;
        public bool loop, left, bladeOut, fxLeft;
        public int tier, attack, hit, fxHit;
        public float seconds;     // 공격 한 번에 걸리는 시간 (0 = 그림 그대로)
        public float pitch;       // 모터 소리 높이 (0 = 1)
        public Vector2 carry, sideAt, downAt, upAt;
        public Vector2[] hands;   // 들고만 있을 때 자루를 쥔 손 (carry 와 같은 기준)
        public bool buy;          // 상점에서 사야 하는 무기
        public int uses;          // 내구도: 나무 몇 그루까지 (0 = 안 부서짐)
    }
    // 톱·원형 톱 이펙트(Tools/saw_fx.lua, 128x128)는 캔버스 가운데가 몸 가운데: 몸 가운데(25px) - 캔버스 절반(64px)
    static readonly Vector2 SawFxAt = new Vector2(0f, -39f / 32f);

    static readonly WeaponDef[] Weapons =
    {
        new WeaponDef { name = "도끼", desc = "처음부터 함께한 손에 익은 도끼예요.", path = "Assets/Art/Weapons/axe.aseprite", body = "axe", tier = 1, attack = 10, seconds = 0.75f, left = true, hit = 5, carry = new Vector2(0.19f, -0.22f), bladeOut = true,
            hands = new[] { new Vector2(0.19f, -0.125f), new Vector2(0.34f, 0.03f) },
            fx = SlashPath, fxLeft = true, fxHit = 2, sideAt = new Vector2(0.25f, -0.34f) },
        new WeaponDef { name = "전기톱", desc = "누르고 있으면 계속 베는 가장 센 무기예요.", path = "Assets/Art/Weapons/chainsaw.aseprite", body = "chainsaw", loop = true, tier = 5, attack = 30, seconds = 0.45f, left = true, buy = true, uses = 13,
            hands = new[] { new Vector2(-0.31f, -0.09f) },
            fx = "Assets/Art/Effects/chainsaw_grind_fx.aseprite", fxSide = "Grind_Left", fxDown = "Grind_Down", fxUp = "Grind_Up", fxLeft = true,
            sideAt = new Vector2(0.25f, 0.03f), downAt = new Vector2(0.19f, -1f), upAt = new Vector2(0.19f, 0.38f) },
        new WeaponDef { name = "큰 도끼", desc = "느리지만 한 방이 묵직해요.", path = "Assets/Art/Weapons/greataxe.aseprite", body = "greataxe", tier = 2, attack = 30, seconds = 1.4f, left = true, hit = 9, buy = true, carry = new Vector2(0.25f, -0.125f),
            hands = new[] { new Vector2(0.16f, -0.28f), new Vector2(0.34f, -0.06f) },
            fx = "Assets/Art/Effects/greataxe_hit_fx.aseprite", fxSide = "Slam_Down", fxLeft = true, fxHit = 4,
            // 도끼 그림과 캔버스 가운데가 같게 그린 이펙트라 자리는 고정: 몸 가운데(25px) - 캔버스 절반(48px) = -23px. 타점은 Tools/greataxe_fx.lua 가 도끼날 끝에 맞춤
            sideAt = new Vector2(0f, -23f / 32f) },
        // 톱·원형 톱 그림은 Tools/saw_weapons.lua 가 만듦
        new WeaponDef { name = "톱", desc = "가볍고 빠르게 썰어요.", path = "Assets/Art/Weapons/saw.aseprite", body = "saw", tier = 3, attack = 18, seconds = 0.55f, left = true, hit = 5, buy = true, carry = new Vector2(0.19f, -0.03f),
            hands = new[] { new Vector2(0.19f, -0.125f) },
            fx = "Assets/Art/Effects/saw_chips_fx.aseprite", fxSide = "Side", fxDown = "Down", fxUp = "Up", fxLeft = true, fxHit = 3,
            sideAt = SawFxAt, downAt = SawFxAt, upAt = SawFxAt },
        new WeaponDef { name = "원형 톱", desc = "누르고 있으면 아주 빠르게 베어요.", path = "Assets/Art/Weapons/circular_saw.aseprite", body = "circular_saw", loop = true, tier = 4, attack = 15, seconds = 0.28f, left = true, buy = true, uses = 15, pitch = 1.35f,
            hands = new[] { new Vector2(0.36f, -0.16f) },
            fx = "Assets/Art/Effects/circular_spark_fx.aseprite", fxSide = "Side", fxDown = "Down", fxUp = "Up", fxLeft = true,
            sideAt = SawFxAt, downAt = SawFxAt, upAt = SawFxAt },
    };
    const string SlashPath = "Assets/Art/Effects/slash.aseprite";

    const int InventorySlots = 16;
    const int HotbarSlots = 8;
    const float Slot = 64f;
    const float EquipSlot = 96f;   // 맨 왼쪽 장착 칸은 크게

    static readonly Color White = Color.white;
    static readonly Color Dim = new Color(0f, 0f, 0f, 0.35f);
    static readonly Color Backdrop = new Color(0f, 0f, 0f, 0.45f);
    static readonly Color Gold = new Color(1f, 0.84f, 0.47f);

    // ================= 메뉴 =================

    [MenuItem("Tree/Build Legacy UI (모든 씬)")]
    public static void BuildAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildScene(ScenePath, false);
        BuildScene(TestScenePath, true);
        if (File.Exists(FarmScenePath)) ReplaceUIInScene(FarmScenePath);
        Debug.Log("레거시 UI: GameUI, UITest 씬을 만들고 Farm 씬 UI 를 바꿨어요.");
    }

    [MenuItem("Tree/Build Game UI")]
    public static void Build() => BuildScene(ScenePath, false);

    [MenuItem("Tree/Build UI Test Scene")]
    public static void BuildTest() => BuildScene(TestScenePath, true);

    static void BuildScene(string path, bool withTester)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.16f, 0.18f);
        cam.transform.position = new Vector3(0, 0, -10);

        var ui = CreateUI();
        if (withTester) ui.gameObject.AddComponent<UITester>();

        EditorSceneManager.SaveScene(scene, path);
        AssetDatabase.SaveAssets();
        Debug.Log("GameUI: scene created at " + path);
    }

    // 씬의 예전 GameUI 를 지우고 새 레거시 UI 로 바꿈 (설정값과 플레이어 연결은 그대로)
    static void ReplaceUIInScene(string path)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var old = Object.FindObjectsByType<GameUIController>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();

        var ui = CreateUI();
        if (old != null)
        {
            ui.spaceToSwing = old.spaceToSwing;
            ui.hintText = old.hintText;
            if (!string.IsNullOrEmpty(ui.hintText) && !ui.hintText.Contains("테크트리"))
                ui.hintText = ui.hintText.Replace("Tab 인벤토리", "Tab 인벤토리   ·   K 테크트리");
            ui.startEquipped = old.startEquipped;
            ui.showHint = old.showHint;
            ui.showSettingsAtStart = true;   // 게임 씬에서만 (실험 씬은 안 띄움)
            foreach (var p in Object.FindObjectsByType<TopDownPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (p.ui == old || p.ui == null) { p.ui = ui; EditorUtility.SetDirty(p); }
            Object.DestroyImmediate(old.gameObject);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ================= 화면 만들기 =================

    // Canvas + 게임 UI 부품 + GameUIController (무기·이펙트 데이터 채움). FarmSetup 에서도 씀.
    public static GameUIController CreateUI()
    {
        EnsureEventSystem();

        var go = new GameObject("GameUI", typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;
        canvas.sortingOrder = 10;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        var ctrl = go.AddComponent<GameUIController>();
        foreach (var w in Weapons)
        {
            var entry = new WeaponEntry { displayName = w.name, description = w.desc, anim = LoadAnim(w.path), loopIdle = w.loop, tier = w.tier, attack = w.attack, attackSeconds = w.seconds, motorPitch = w.pitch > 0f ? w.pitch : 1f, durability = w.uses,
                body = TeamArtSetup.LoadCharacterFrames(w.body),
                facesLeft = w.left, carryOffset = w.carry, carryBladeOut = w.bladeOut, carryHands = w.hands, mustBuy = w.buy, impactFrame = w.hit };
            SetEffects(entry, w);
            ctrl.weapons.Add(entry);
        }
        ctrl.punchBody = TeamArtSetup.LoadCharacterFrames("punch");
        ctrl.slash = LoadAnim(SlashPath);
        ctrl.slotSprite = FirstSprite(SlotArt);
        ctrl.emptyEquipSprite = FirstSprite(SlotSwordArt);

        var root = go.transform;
        BuildHud(root, ctrl);
        BuildHint(root, ctrl);
        BuildHotbar(root, ctrl);
        BuildInventory(root, ctrl);
        BuildSettings(root, ctrl);
        BuildShop(root, ctrl);
        SkillTreeSetup.Build(root, ctrl);   // 테크 트리 창 (K)
        BuildConfirm(root, ctrl);
        // 창은 숨긴 채로 둠 (씬 편집할 때 화면을 가리지 않게). Hierarchy 에서 체크하면 보임.
        ctrl.inventoryWindow.SetActive(false);
        ctrl.settingsWindow.SetActive(false);
        ctrl.shop.window.SetActive(false);
        return ctrl;
    }

    // 오른쪽 위: 밧줄에 매단 나무 판에 나무 수 · 코인 · 버튼 (그림은 Tools/hud_art.lua)
    static void BuildHud(Transform root, GameUIController ctrl)
    {
        var hud = Box(root, "HUD", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -27), Vector2.zero);
        Wood(hud, "hud_board");
        var row = Row(hud, 12, new RectOffset(18, 18, 12, 12), TextAnchor.MiddleRight);
        Fit(row);

        // 장식 (줄 세우기에서 빠짐)
        for (int i = 0; i < 2; i++)
        {
            var rope = Box(hud, "Rope" + i, new Vector2(i, 1), new Vector2(0.5f, 0), new Vector2(i == 0 ? 48 : -48, -6), new Vector2(12, 36));
            AddImage(rope, HudSprite("hud_rope"), White, raycast: false);
            rope.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }
        var leaves = Box(hud, "Leaves", new Vector2(0, 1), Center, new Vector2(6, -4), new Vector2(45, 33));
        AddImage(leaves, HudSprite("hud_leaves"), White, raycast: false);
        leaves.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

        ctrl.treeLabel = HudCount(hud, "Tree", FirstSprite(TreeCountArt));
        ctrl.coinLabel = HudCount(hud, "Coin", FirstSprite(CoinArt));
        ctrl.settingsButton = HudButton(hud, "SettingsButton", FirstSprite(SettingArt));
    }

    // 종이색 칸 안에 그림 + 숫자
    static Text HudCount(Transform hud, string name, Sprite icon)
    {
        var slot = Box(hud, name + "Slot", Center, Center, Vector2.zero, Vector2.zero);
        Wood(slot, "hud_slot");
        Row(slot, 8, new RectOffset(10, 14, 3, 3), TextAnchor.MiddleLeft);
        Icon(slot, name + "Icon", icon, 48);
        var label = Label(slot, name + "Count", "0", 32, TextAnchor.MiddleCenter, 52);
        Object.DestroyImmediate(label.GetComponent<Shadow>());
        label.color = new Color32(92, 50, 30, 255);
        return label;
    }

    // 숫자 칸과 같은 종이색 네모 버튼 (테크 트리 버튼도 SkillTreeSetup 이 이걸로 만듦)
    public static Button HudButton(Transform hud, string name, Sprite icon)
    {
        var tile = Box(hud, name, Center, Center, Vector2.zero, new Vector2(60, 60));
        var button = AddButton(tile, Wood(tile, "hud_slot"));
        Fixed(tile, 60, 60);
        var picture = AddImage(Box(tile, "Icon", Center, Center, Vector2.zero, new Vector2(48, 48)), icon, White, raycast: false);
        picture.preserveAspect = true;
        return button;
    }

    static Sprite HudSprite(string file)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Hud/" + file + ".png");
    }

    // 도트를 3배로 키운 채 가운데만 늘어나는 판
    static Image Wood(RectTransform rt, string file)
    {
        var img = AddImage(rt, HudSprite(file), White, raycast: true);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f / 3f;
        return img;
    }

    // 왼쪽 아래: 조작 안내 (퀵슬롯 위)
    static void BuildHint(Transform root, GameUIController ctrl)
    {
        var hint = Box(root, "Hint", Vector2.zero, Vector2.zero, new Vector2(24, 112), new Vector2(1500, 30));
        ctrl.hintLabel = AddText(hint, "WASD 이동   ·   1~8 무기 고르기   ·   Space 휘두르기   ·   Tab 인벤토리   ·   K 테크트리   ·   Esc 설정", 18, TextAnchor.MiddleLeft);
        ctrl.hintLabel.color = new Color(1, 1, 1, 0.85f);
        ctrl.hintLabel.gameObject.SetActive(false);   // Show Hint 를 켜면 보임
    }

    // 아래 가운데: 장착 칸 + 퀵슬롯 8칸
    static void BuildHotbar(Transform root, GameUIController ctrl)
    {
        var bar = Box(root, "Hotbar", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), Vector2.zero);
        Fit(Row(bar, 14, new RectOffset(), TextAnchor.MiddleCenter));

        ctrl.hotbarEquip = SlotBox(bar, "Equipped", FirstSprite(SlotSwordArt), EquipSlot);
        var outline = ctrl.hotbarEquip.gameObject.AddComponent<Outline>();
        outline.effectColor = Gold;
        outline.effectDistance = new Vector2(3, -3);

        var slots = Box(bar, "Slots", Center, Center, Vector2.zero, Vector2.zero);
        AddImage(slots, null, Dim, raycast: false);
        Row(slots, 4, new RectOffset(4, 4, 4, 4), TextAnchor.MiddleCenter);   // 부모 레이아웃이 크기를 정함
        ctrl.hotbarSlots = new Image[HotbarSlots];
        for (int i = 0; i < HotbarSlots; i++)
        {
            var s = SlotBox(slots, "Slot" + (i + 1), FirstSprite(HotbarSlotArt));
            var key = Box(s.transform, "Key", new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -1), new Vector2(20, 18));
            var t = AddText(key, (i + 1).ToString(), 14, TextAnchor.UpperLeft);
            var keyLine = t.gameObject.AddComponent<Outline>();   // 하얀 껍질 위에서도 보이게
            keyLine.effectColor = new Color32(58, 50, 48, 255);
            keyLine.effectDistance = new Vector2(1.5f, -1.5f);
            ctrl.hotbarSlots[i] = s;
        }
    }

    // 인벤토리 창 (Tab): 인벤토리 4x4 · 캐릭터 · 장비
    static void BuildInventory(Transform root, GameUIController ctrl)
    {
        var window = FullScreen(root, "InventoryWindow");
        ctrl.inventoryWindow = window.gameObject;

        var row = Box(window, "Panels", Center, Center, Vector2.zero, Vector2.zero);
        var rowLayout = Row(row, 40, new RectOffset(), TextAnchor.UpperCenter);
        Fit(rowLayout);

        // 인벤토리
        var inv = Column(row, "Inventory", "인벤토리");
        var grid = Box(inv, "Grid", Center, Center, Vector2.zero, Vector2.zero);
        var g = grid.gameObject.AddComponent<GridLayoutGroup>();
        g.cellSize = new Vector2(Slot, Slot);
        g.spacing = new Vector2(4, 4);
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        g.constraintCount = 4;
        ctrl.inventorySlots = new Image[InventorySlots];
        for (int i = 0; i < InventorySlots; i++) ctrl.inventorySlots[i] = SlotBox(grid, "Slot" + i, FirstSprite(SlotArt));

        // 캐릭터 (농장에 있는 모습 그대로: CharacterPreview)
        var chr = Column(row, "Character", "캐릭터");
        var box = Box(chr, "CharacterBox", Center, Center, Vector2.zero, new Vector2(320, 272));
        // 자작나무 테두리 (칸 그림과 같은 색) + 크림색 바탕
        AddImage(box, null, new Color32(84, 74, 70, 255), raycast: false);
        AddImage(Box(box, "Bark", Center, Center, Vector2.zero, new Vector2(316, 268)), null, new Color32(250, 248, 242, 255), raycast: false);
        AddImage(Box(box, "BarkEdge", Center, Center, Vector2.zero, new Vector2(308, 260)), null, new Color32(168, 150, 130, 255), raycast: false);
        AddImage(Box(box, "Page", Center, Center, Vector2.zero, new Vector2(304, 256)), null, new Color32(240, 221, 184, 255), raycast: false);
        Fixed(box, 320, 272);
        var preview = box.gameObject.AddComponent<CharacterPreview>();
        var previewSo = new SerializedObject(preview);
        previewSo.FindProperty("body").objectReferenceValue = AddImage(Box(box, "Body", Center, Center, Vector2.zero, new Vector2(120, 200)), null, White, raycast: false);
        previewSo.FindProperty("weapon").objectReferenceValue = AddImage(Box(box, "HeldWeapon", Center, Center, Vector2.zero, new Vector2(64, 64)), null, White, raycast: false);
        var previewHands = previewSo.FindProperty("hands");
        previewHands.arraySize = 2;
        for (int i = 0; i < 2; i++)
            previewHands.GetArrayElementAtIndex(i).objectReferenceValue = AddImage(Box(box, "Hand" + (i + 1), Center, Center, Vector2.zero, new Vector2(28, 28)), null, White, raycast: false);
        var standing = TeamArtSetup.LoadCharacterFrames("idle");
        if (standing.Length > 0) previewSo.FindProperty("standing").objectReferenceValue = standing[0];
        var canvas = Box(box, "WeaponCanvas", Center, Center, Vector2.zero, new Vector2(192, 192));
        previewSo.FindProperty("weaponOnly").objectReferenceValue = canvas.gameObject;
        previewSo.ApplyModifiedPropertiesWithoutUndo();
        ctrl.weaponFrame = AddImage(Box(canvas, "WeaponFrame", new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(64, 64)), null, White, raycast: false);
        ctrl.slashFrame = AddImage(Box(canvas, "SlashFrame", new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(64, 64)), null, White, raycast: false);

        // 장비
        var eq = Column(row, "Equipment", "장비");
        ctrl.equipSlot = SlotBox(eq, "Weapon", FirstSprite(SlotSwordArt));
        var head = SlotBox(eq, "Head", FirstSprite(SlotHeadArt));
        Object.DestroyImmediate(head.GetComponent<Button>());   // 머리 칸은 아직 기능 없음

        BuildTooltip(window, ctrl);   // 맨 뒤에 만들어야 칸들 위에 그려짐
    }

    // 아이템 설명 창: 인벤토리에서 아이템에 마우스를 올리면 보임
    static void BuildTooltip(RectTransform window, GameUIController ctrl)
    {
        var wood = new Color32(142, 81, 49, 255);
        var panel = Box(window, "Tooltip", Center, new Vector2(0, 1), Vector2.zero, new Vector2(430, 260));
        AddImage(panel, null, wood, raycast: false);
        var edge = Stretch(panel, "Edge");
        edge.sizeDelta = new Vector2(-8, -8);
        AddImage(edge, null, new Color32(171, 109, 57, 255), raycast: false);
        var page = Stretch(panel, "Page");
        page.sizeDelta = new Vector2(-16, -16);
        AddImage(page, null, new Color32(254, 215, 135, 255), raycast: false);

        var so = new SerializedObject(window.gameObject.AddComponent<ItemTooltip>());
        so.FindProperty("ui").objectReferenceValue = ctrl;
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("title").objectReferenceValue = Line("Title", 0f, 16, 30, TextAnchor.UpperLeft, true);
        so.FindProperty("description").objectReferenceValue = Line("Description", 0f, 60, 20, TextAnchor.UpperLeft, false);
        so.FindProperty("labels").objectReferenceValue = Line("Labels", 0f, 102, 22, TextAnchor.UpperLeft, false);
        so.FindProperty("values").objectReferenceValue = Line("Values", 1f, 102, 22, TextAnchor.UpperRight, true);
        so.ApplyModifiedPropertiesWithoutUndo();
        panel.gameObject.SetActive(false);

        Text Line(string name, float side, float top, int size, TextAnchor align, bool bold)
        {
            var corner = new Vector2(side, 1);
            var text = AddText(Box(panel, name, corner, corner, new Vector2(side > 0f ? -24 : 24, -top), new Vector2(382, 30)), "", size, align);
            text.color = wood;
            if (bold && UIBoldFont != null) text.font = UIBoldFont;
            return text;
        }
    }

    // 예 / 아니오 창 (상점 입구에서 물어볼 때)
    static void BuildConfirm(Transform root, GameUIController ctrl)
    {
        var wood = new Color32(142, 81, 49, 255);
        var paper = new Color32(254, 215, 135, 255);
        var window = FullScreen(root, "ConfirmWindow");
        var box = Box(window, "Box", Center, Center, Vector2.zero, new Vector2(620, 270));
        AddImage(box, null, wood, raycast: true);
        AddImage(Box(box, "Edge", Center, Center, Vector2.zero, new Vector2(604, 254)), null, new Color32(171, 109, 57, 255), raycast: false);
        AddImage(Box(box, "Page", Center, Center, Vector2.zero, new Vector2(588, 238)), null, paper, raycast: false);

        var question = AddText(Box(box, "Question", Center, Center, new Vector2(0, 48), new Vector2(560, 80)), "상점으로 가시겠습니까?", 36, TextAnchor.MiddleCenter);
        question.font = UIBoldFont;
        question.color = wood;

        var buttons = new Button[2];
        string[] names = { "예", "아니오" };
        for (int i = 0; i < 2; i++)
        {
            var b = Box(box, i == 0 ? "YesButton" : "NoButton", Center, Center, new Vector2(-115 + 230 * i, -55), new Vector2(200, 64));
            buttons[i] = AddButton(b, AddImage(b, null, wood, raycast: true));
            var t = AddText(Stretch(b, "Text"), names[i], 30, TextAnchor.MiddleCenter);
            t.font = UIBoldFont;
            t.color = paper;
        }

        ctrl.confirm = ctrl.gameObject.AddComponent<ConfirmDialog>();
        var so = new SerializedObject(ctrl.confirm);
        so.FindProperty("window").objectReferenceValue = window.gameObject;
        so.FindProperty("questionLabel").objectReferenceValue = question;
        so.FindProperty("yesButton").objectReferenceValue = buttons[0];
        so.FindProperty("noButton").objectReferenceValue = buttons[1];
        so.ApplyModifiedPropertiesWithoutUndo();
        window.gameObject.SetActive(false);
    }

    // 설정 창 (설정 버튼 / Esc)
    // 설정 창에 보여 주는 조작 키 (키를 바꾸면 여기도 같이)
    static readonly (string key, string what)[] KeyGuide =
    {
        ("WASD / 방향키", "움직이기"),
        ("Shift", "누르고 있으면 달리기"),
        ("클릭 / Space", "무기 휘두르기"),
        ("1 ~ 8", "무기 바꾸기"),
        ("Tab / I", "인벤토리"),
        ("K", "테크트리"),
        ("F", "상점 (상점 상인 앞에서)"),
        ("Esc", "이 창 열기 · 창 닫기"),
    };

    // 소리 크기 한 줄: 이름 · 막대 · %
    static void VolumeRow(Transform box, string name, bool bgm, float y, Color32 wood, Color32 woodLight, Color32 paper)
    {
        var top = new Vector2(0.5f, 1f);
        var label = Box(box, name + "Label", top, new Vector2(0f, 1f), new Vector2(-280, y), new Vector2(120, 46));
        var labelText = AddText(label, name, 26, TextAnchor.MiddleLeft);
        labelText.font = UIBoldFont;
        labelText.color = wood;
        var percent = Box(box, name + "Percent", top, new Vector2(1f, 1f), new Vector2(290, y), new Vector2(90, 46));
        var percentText = AddText(percent, "100%", 24, TextAnchor.MiddleRight);
        percentText.color = wood;

        var bar = Box(box, name + "Slider", top, new Vector2(0f, 1f), new Vector2(-150, y), new Vector2(340, 46));
        AddImage(bar, null, new Color(0, 0, 0, 0), raycast: true);   // 막대보다 넓게 눌리게
        var line = Stretch(bar, "Line");
        line.offsetMin = new Vector2(0, 15);
        line.offsetMax = new Vector2(0, -15);
        AddImage(line, null, wood, raycast: false);
        var fillArea = Stretch(bar, "FillArea");
        fillArea.offsetMin = new Vector2(4, 19);
        fillArea.offsetMax = new Vector2(-4, -19);
        var fill = Stretch(fillArea, "Fill");
        AddImage(fill, null, new Color32(255, 214, 40, 255), raycast: false);
        var handleArea = Stretch(bar, "HandleArea");
        handleArea.offsetMin = new Vector2(10, 5);
        handleArea.offsetMax = new Vector2(-10, -5);
        var handle = Stretch(handleArea, "Handle");
        handle.sizeDelta = new Vector2(20, 0);
        var handleImage = AddImage(handle, null, woodLight, raycast: true);

        var slider = bar.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImage;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        var nav = slider.navigation;
        nav.mode = Navigation.Mode.None;   // 방향키로 움직이다 소리가 바뀌지 않게
        slider.navigation = nav;
        var so = new SerializedObject(bar.gameObject.AddComponent<VolumeSlider>());
        so.FindProperty("isBgm").boolValue = bgm;
        so.FindProperty("percentLabel").objectReferenceValue = percentText;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BuildSettings(Transform root, GameUIController ctrl)
    {
        ctrl.settingsWindow = BuildSettingsWindow(root, false, out ctrl.settingsClose, out ctrl.settingsQuit);
    }

    // 설정 창. 메인 로비(LobbySetup)도 같은 창을 씀 (lobby: 로비에는 종료 버튼이 따로 있어서 닫기만)
    public static GameObject BuildSettingsWindow(Transform root, bool lobby, out Button closeButton, out Button quitButton)
    {
        var window = FullScreen(root, "SettingsWindow");

        // 상점과 같은 나무색 판
        var wood = new Color32(142, 81, 49, 255);
        var woodLight = new Color32(171, 109, 57, 255);
        var paper = new Color32(254, 215, 135, 255);
        const float rowH = 59f, top = 176f, width = 900f, height = 824f;
        var topCenter = new Vector2(0.5f, 1f);

        var box = Box(window, "Box", Center, Center, Vector2.zero, new Vector2(width, height));
        AddImage(box, null, wood, raycast: true);
        var edge = Box(box, "Edge", Center, Center, Vector2.zero, new Vector2(width - 16, height - 16));
        AddImage(edge, null, woodLight, raycast: false);
        var page = Box(box, "Page", Center, Center, Vector2.zero, new Vector2(width - 32, height - 32));
        AddImage(page, null, paper, raycast: false);

        var title = Box(box, "Title", topCenter, topCenter, new Vector2(0, -32), new Vector2(width - 80, 48));
        var titleText = AddText(title, "설정", 38, TextAnchor.MiddleCenter);
        titleText.font = UIBoldFont;
        titleText.color = wood;
        // 탭 버튼과 페이지 (같은 순서)
        string[] tabNames = { "조작 키", "나무 단계", "무기 단계", "소리", "그래픽" };
        var tabs = new Button[tabNames.Length];
        var pages = new RectTransform[tabNames.Length];
        for (int i = 0; i < tabNames.Length; i++)
        {
            var tab = Box(box, "Tab" + i, topCenter, topCenter, new Vector2(-336 + 168 * i, -94), new Vector2(160, 56));
            tabs[i] = AddButton(tab, AddImage(tab, null, wood, raycast: true));
            AddText(Stretch(tab, "Text"), tabNames[i], 26, TextAnchor.MiddleCenter).font = UIBoldFont;
            pages[i] = Stretch(box, "TabPage" + i);
            pages[i].gameObject.SetActive(i == 0);
        }
        var tabsSo = new SerializedObject(window.gameObject.AddComponent<SettingsTabs>());
        var tabList = tabsSo.FindProperty("tabs");
        var pageList = tabsSo.FindProperty("pages");
        tabList.arraySize = pageList.arraySize = tabNames.Length;
        for (int i = 0; i < tabNames.Length; i++)
        {
            tabList.GetArrayElementAtIndex(i).objectReferenceValue = tabs[i];
            pageList.GetArrayElementAtIndex(i).objectReferenceValue = pages[i].gameObject;
        }
        tabsSo.ApplyModifiedPropertiesWithoutUndo();

        VolumeRow(pages[3], "BGM", true, -(top + 40f), wood, woodLight, paper);
        VolumeRow(pages[3], "효과음", false, -(top + 130f), wood, woodLight, paper);

        for (int i = 0; i < KeyGuide.Length; i++)
        {
            float y = -(top + i * rowH);
            var chip = Box(pages[0], "Key" + i, topCenter, new Vector2(1f, 1f), new Vector2(-50, y), new Vector2(230, 46));
            AddImage(chip, null, wood, raycast: false);
            var keyText = AddText(Stretch(chip, "Text"), KeyGuide[i].key, 24, TextAnchor.MiddleCenter);
            keyText.font = UIBoldFont;
            keyText.color = paper;
            var what = Box(pages[0], "What" + i, topCenter, new Vector2(0f, 1f), new Vector2(-24, y), new Vector2(330, 46));
            AddText(what, KeyGuide[i].what, 26, TextAnchor.MiddleLeft).color = new Color32(92, 50, 30, 255);
        }

        BuildGuideToggle(pages[0], -(top + KeyGuide.Length * rowH), wood);

        closeButton = BottomButton(box, "CloseButton", lobby ? "닫기" : "계속하기", lobby ? 0f : -120f, wood, paper);
        quitButton = lobby ? null : BottomButton(box, "QuitButton", "게임 종료", 120f, new Color32(178, 58, 46, 255), paper);
        BuildTreeGuide(pages[1]);
        BuildStageGuide(pages[2]);
        BuildScreenPage(pages[4], -(top + 40f), wood);
        return window.gameObject;
    }

    // 조작 키 탭 아래: 게임을 켤 때 설명 창을 띄울지 켜기 / 끄기 (색은 GuideSettings 가 칠함)
    static void BuildGuideToggle(RectTransform page, float y, Color wood)
    {
        var top = new Vector2(0.5f, 1f);
        var leftTop = new Vector2(0f, 1f);
        Line(page, "GuideLabel", top, leftTop, new Vector2(-280, y), new Vector2(300, 46), "게임 켤 때 설명 보기", 26, TextAnchor.MiddleLeft, true, wood);
        string[] names = { "켜기", "끄기" };
        var buttons = new Button[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            var rt = Box(page, i == 0 ? "GuideOn" : "GuideOff", top, leftTop, new Vector2(20 + 135 * i, y), new Vector2(125, 46));
            buttons[i] = AddButton(rt, AddImage(rt, null, wood, raycast: true));
            AddText(Stretch(rt, "Text"), names[i], 24, TextAnchor.MiddleCenter).font = UIBoldFont;
        }
        var so = new SerializedObject(page.gameObject.AddComponent<GuideSettings>());
        so.FindProperty("onButton").objectReferenceValue = buttons[0];
        so.FindProperty("offButton").objectReferenceValue = buttons[1];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // 그래픽 탭: 전체 화면 / 창 모드, 창 크기 (색은 ScreenSettings 가 칠함)
    static void BuildScreenPage(RectTransform page, float y, Color wood)
    {
        Button[] modes = ChoiceRow(page, "화면", y, wood, "전체 화면", "창 모드");
        Button[] sizes = ChoiceRow(page, "창 크기", y - 100f, wood, "작게", "보통", "크게");
        Line(page, "Note", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y - 200f), new Vector2(760, 40), "창 크기를 누르면 창 모드로 바뀌어요.", 22, TextAnchor.MiddleCenter, false, new Color32(92, 50, 30, 255));

        var so = new SerializedObject(page.gameObject.AddComponent<ScreenSettings>());
        so.FindProperty("fullButton").objectReferenceValue = modes[0];
        so.FindProperty("windowButton").objectReferenceValue = modes[1];
        var list = so.FindProperty("sizeButtons");
        list.arraySize = sizes.Length;
        for (int i = 0; i < sizes.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = sizes[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // 이름 + 고르는 버튼들 한 줄
    static Button[] ChoiceRow(RectTransform page, string name, float y, Color wood, params string[] choices)
    {
        var top = new Vector2(0.5f, 1f);
        var leftTop = new Vector2(0f, 1f);
        const float left = -210f, total = 570f, gap = 15f;
        Line(page, name + "Label", top, leftTop, new Vector2(-360, y), new Vector2(140, 64), name, 28, TextAnchor.MiddleLeft, true, wood);
        float width = (total - gap * (choices.Length - 1)) / choices.Length;
        var buttons = new Button[choices.Length];
        for (int i = 0; i < choices.Length; i++)
        {
            var rt = Box(page, name + i, top, leftTop, new Vector2(left + (width + gap) * i, y), new Vector2(width, 64));
            buttons[i] = AddButton(rt, AddImage(rt, null, wood, raycast: true));
            AddText(Stretch(rt, "Text"), choices[i], 26, TextAnchor.MiddleCenter).font = UIBoldFont;
        }
        return buttons;
    }

    // 단계표에 보여 줄 나무 (종류, 그림 이름). 단계는 TeamArtSetup.TierOf
    static readonly (string species, string art)[] GuideTrees =
    {
        ("참나무", "1"), ("자작나무", "1-2"), ("은행나무", "2"), ("단풍나무", "3"), ("밤나무", "4"), ("흑단나무", "5"),
    };

    // 나무 단계표: 한 줄에 나무 하나 (체력·코인은 나무 데이터 Assets/Data/Trees 의 값)
    static void BuildTreeGuide(RectTransform box)
    {
        var wood = new Color32(142, 81, 49, 255);
        var paper = new Color32(254, 215, 135, 255);
        var dark = new Color32(92, 50, 30, 255);
        const float width = 900f, top = 204f, rowH = 79f;
        var topCenter = new Vector2(0.5f, 1f);
        var left = new Vector2(0f, 0.5f);

        (string text, float x)[] heads = { ("나무", -330f), ("체력", -56f), ("코인", 58f), ("필요한 무기", 190f) };
        foreach (var head in heads)
            Line(box, "Head " + head.text, topCenter, new Vector2(0f, 1f), new Vector2(head.x, -162), new Vector2(220, 36), head.text, 24, TextAnchor.MiddleLeft, true, wood);

        for (int i = 0; i < GuideTrees.Length; i++)
        {
            var data = AssetDatabase.LoadAssetAtPath<TreeData>("Assets/Data/Trees/" + GuideTrees[i].species + ".asset");
            WeaponDef need = Weapons.First(w => w.tier == data.tier);
            var row = Box(box, "Row " + data.displayName, topCenter, topCenter, new Vector2(0, -(top + i * rowH)), new Vector2(width - 56, rowH - 5));
            AddImage(row, null, i % 2 == 0 ? new Color32(244, 198, 116, 255) : new Color32(250, 208, 126, 255), raycast: false);

            var chip = Box(row, "Tier", left, left, new Vector2(12, 0), new Vector2(80, 44));
            AddImage(chip, null, wood, raycast: false);
            AddText(Stretch(chip, "Text"), data.tier + "단계", 24, TextAnchor.MiddleCenter).font = UIBoldFont;
            chip.GetComponentInChildren<Text>().color = paper;

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Trees/Frames/tree" + GuideTrees[i].art + "_idle_0.png");
            AddImage(Box(row, "Tree", left, Center, new Vector2(138, 5), sprite.rect.size * 2f), sprite, White, raycast: false);
            Line(row, "Name", left, left, new Vector2(188, 14), new Vector2(180, 34), data.displayName, 28, TextAnchor.MiddleLeft, true, dark);
            Line(row, "Place", left, left, new Vector2(188, -18), new Vector2(180, 28), data.tier <= 2 ? "농장" : "농장 위쪽 숲", 20, TextAnchor.MiddleLeft, false, dark);
            Line(row, "Health", left, left, new Vector2(366, 0), new Vector2(90, 40), data.health.ToString(), 28, TextAnchor.MiddleLeft, true, dark);

            var coin = FirstSprite(CoinArt);
            float coinScale = 34f / Mathf.Max(coin.rect.width, coin.rect.height);
            AddImage(Box(row, "Coin", left, Center, new Vector2(497, 0), coin.rect.size * coinScale), coin, White, raycast: false);
            Line(row, "Coins", left, left, new Vector2(522, 0), new Vector2(70, 40), data.coins.ToString(), 28, TextAnchor.MiddleLeft, true, dark);

            Sprite art = FirstSprite(need.path);
            float scale = Mathf.Clamp(Mathf.Floor(80f / Mathf.Max(art.rect.width, art.rect.height)), 1f, 2f);
            AddImage(Box(row, "Weapon", left, Center, new Vector2(646, 0), art.rect.size * scale), art, White, raycast: false);
            Line(row, "Need", left, left, new Vector2(690, 0), new Vector2(150, 40), need.name + (data.tier < Weapons.Max(w => w.tier) ? "부터" : ""), 22, TextAnchor.MiddleLeft, true, dark);
        }
        Line(box, "Note", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 98), new Vector2(width - 80, 34), "숫자가 클수록 단단하고 코인을 많이 줘요.", 22, TextAnchor.MiddleCenter, false, dark);
    }

    // 무기 단계표: 한 줄에 무기 하나와, 그 무기로 벨 수 있는 나무들
    static void BuildStageGuide(RectTransform box)
    {
        var wood = new Color32(142, 81, 49, 255);
        var paper = new Color32(254, 215, 135, 255);
        var dark = new Color32(92, 50, 30, 255);
        const float width = 900f, top = 204f, rowH = 94f;
        var topCenter = new Vector2(0.5f, 1f);
        var left = new Vector2(0f, 0.5f);

        Line(box, "WeaponHead", topCenter, new Vector2(0f, 1f), new Vector2(-330, -162), new Vector2(260, 36), "무기", 24, TextAnchor.MiddleLeft, true, wood);
        Line(box, "TreeHead", topCenter, new Vector2(0f, 1f), new Vector2(-36, -162), new Vector2(430, 36), "벨 수 있는 나무", 24, TextAnchor.MiddleLeft, true, wood);

        var order = Weapons.OrderBy(w => w.tier).ToArray();
        for (int i = 0; i < order.Length; i++)
        {
            WeaponDef w = order[i];
            var row = Box(box, "Row" + w.tier, topCenter, topCenter, new Vector2(0, -(top + i * rowH)), new Vector2(width - 56, rowH - 6));
            AddImage(row, null, i % 2 == 0 ? new Color32(244, 198, 116, 255) : new Color32(250, 208, 126, 255), raycast: false);

            var chip = Box(row, "Tier", left, left, new Vector2(10, 0), new Vector2(80, 48));
            AddImage(chip, null, wood, raycast: false);
            AddText(Stretch(chip, "Text"), w.tier + "단계", 24, TextAnchor.MiddleCenter).font = UIBoldFont;
            chip.GetComponentInChildren<Text>().color = paper;

            Sprite art = FirstSprite(w.path);
            float scale = Mathf.Clamp(Mathf.Floor(80f / Mathf.Max(art.rect.width, art.rect.height)), 1f, 2f);
            AddImage(Box(row, "Weapon", left, Center, new Vector2(134, 0), art.rect.size * scale), art, White, raycast: false);
            Line(row, "Name", left, left, new Vector2(180, 16), new Vector2(200, 36), w.name, 28, TextAnchor.MiddleLeft, true, dark);
            Line(row, "Power", left, left, new Vector2(180, -20), new Vector2(200, 30), "공격력 " + w.attack + " · " + ShopUI.SpeedName(w.seconds), 20, TextAnchor.MiddleLeft, false, dark);

            float x = 414f;
            foreach (var tree in GuideTrees)
            {
                if (TeamArtSetup.TierOf(tree.species) > w.tier) continue;
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Trees/Frames/tree" + tree.art + "_idle_0.png");
                AddImage(Box(row, tree.species, left, Center, new Vector2(x, 7), sprite.rect.size * 2f), sprite, White, raycast: false);   // 그림의 빈 테두리는 옆 나무와 겹쳐도 됨
                x += 76f;
            }
        }
        Line(box, "Note", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 100), new Vector2(width - 80, 34), "무기 단계가 나무보다 낮으면 튕겨 나와요.", 22, TextAnchor.MiddleCenter, false, dark);
    }

    static void Line(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, string text, int fontSize, TextAnchor align, bool bold, Color color)
    {
        var t = AddText(Box(parent, name, anchor, pivot, pos, size), text, fontSize, align);
        if (bold && UIBoldFont != null) t.font = UIBoldFont;
        t.color = color;
    }

    // 설정 창 아래쪽 버튼
    static Button BottomButton(Transform box, string name, string label, float x, Color color, Color textColor)
    {
        var button = Box(box, name, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 36), new Vector2(210, 54));
        var t = AddText(Stretch(button, "Text"), label, 26, TextAnchor.MiddleCenter);
        t.font = UIBoldFont;
        t.color = textColor;
        return AddButton(button, AddImage(button, null, color, raycast: true));
    }

    // 상점 창 (상인 앞에서 F / ShopUI.Open): 위 shop.aseprite 판, 아래 상인 대사 창
    static void BuildShop(Transform root, GameUIController ctrl)
    {
        var holder = Stretch(root, "Shop");   // 늘 켜져 있음 (창만 껐다 켬)
        var shop = holder.gameObject.AddComponent<ShopUI>();
        shop.game = ctrl;
        ctrl.shop = shop;
        shop.items = ShopItems.Select(i => new ShopItem { displayName = i.name, icon = LoadAnim(i.icon).frames[0], price = i.price, weapon = i.weapon }).ToArray();

        var window = FullScreen(holder, "ShopWindow");
        shop.window = window.gameObject;

        // 판 136x138 → x4. 대사 창(높이 176)과 합쳐 화면 가운데
        var panelSize = new Vector2(136, 138) * Px;
        const float gap = 16f, talkH = 176f, talkW = 640f;
        float total = panelSize.y + gap + talkH;
        var panel = Box(window, "Panel", Center, Center, new Vector2(0, total / 2f - panelSize.y / 2f), panelSize);
        AddImage(panel, ShopSprite("shop_panel"), White, raycast: true);

        const int cols = 3, rows = 2;
        shop.openSlot = ShopSprite("shop_slot");
        shop.lockedSlot = ShopSprite("shop_locked");
        shop.slots = new Image[cols * rows];
        shop.priceLabels = new Text[cols * rows];
        for (int i = 0; i < cols * rows; i++)
        {
            int c = i % cols, r = i / cols;
            var slot = ArtBox(panel, "Slot" + i, 16 + 36 * c, 28 + 50 * r, 32, 32);
            var img = AddImage(slot, i < ShopItems.Length ? shop.openSlot : shop.lockedSlot, White, raycast: true);
            AddButton(slot, img);
            var icon = Box(slot, "Icon", Center, Center, Vector2.zero, new Vector2(22, 22) * Px);
            AddImage(icon, null, White, raycast: false).enabled = false;
            shop.slots[i] = img;

            var tag = ArtBox(panel, "Price" + i, 16 + 36 * c, 62 + 50 * r, 32, 11);
            AddImage(tag, ShopSprite("shop_price"), White, raycast: false);
            var label = Stretch(tag, "Text");
            label.offsetMin = new Vector2(11 * Px, 0);   // 동전 그림 오른쪽부터
            label.offsetMax = new Vector2(-3 * Px, 0);
            var t = AddText(label, ShopItems.Length > i ? ShopItems[i].price.ToString() : "", 26, TextAnchor.MiddleRight);
            t.font = UIBoldFont;
            t.color = new Color32(0xfe, 0xd7, 0x87, 255);
            t.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            shop.priceLabels[i] = t;
            tag.gameObject.SetActive(i < ShopItems.Length);
        }

        var sel = ArtBox(panel, "Selection", 14, 26, 36, 36);
        AddImage(sel, ShopSprite("shop_select"), White, raycast: false);
        sel.gameObject.SetActive(false);
        shop.selection = sel;

        var close = ArtBox(panel, "CloseButton", 114, 2, 18, 18);
        shop.closeButton = AddButton(close, AddImage(close, ShopSprite("shop_close"), White, raycast: true));

        // 상인 대사 창: shop_text.png 를 9칸 늘리기(Sliced)로 넓게
        var talk = Box(window, "Dialogue", Center, Center, new Vector2(0, -total / 2f + talkH / 2f), new Vector2(talkW, talkH));
        var talkImg = AddImage(talk, ShopSprite("shop_text"), White, raycast: true);
        talkImg.type = Image.Type.Sliced;
        talkImg.pixelsPerUnitMultiplier = 1f / Px;
        shop.dialogueButton = AddButton(talk, talkImg);
        shop.dialogueButton.transition = Selectable.Transition.None;

        var brown = new Color32(0x6b, 0x3a, 0x1a, 255);
        var name = Box(talk, "Speaker", new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -22), new Vector2(300, 36));
        shop.speakerLabel = AddText(name, shop.merchantName, 30, TextAnchor.MiddleLeft);
        shop.speakerLabel.font = UIBoldFont;
        shop.speakerLabel.color = new Color32(0x9a, 0x4f, 0x1c, 255);

        var line = Stretch(talk, "Line");
        line.offsetMin = new Vector2(32, 22);
        line.offsetMax = new Vector2(-32, -64);
        shop.dialogueLabel = AddText(line, shop.greeting, 28, TextAnchor.UpperLeft);
        shop.dialogueLabel.color = brown;
        shop.dialogueLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
        shop.dialogueLabel.lineSpacing = 1.15f;
    }

    // 그림 픽셀 좌표(왼쪽 위 기준)로 놓는 상자, Px 배
    static RectTransform ArtBox(Transform parent, string name, int x, int y, int w, int h)
        => Box(parent, name, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x * Px, -y * Px), new Vector2(w * Px, h * Px));

    static Sprite ShopSprite(string file)
    {
        var path = ShopDir + file + ".png";
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogError("상점 그림을 찾을 수 없어요: " + path);
        return s;
    }

    static Font LoadFont(string path)
    {
        var f = AssetDatabase.LoadAssetAtPath<Font>(path);
        if (f == null) Debug.LogWarning("글꼴을 찾을 수 없어요 (기본 글꼴 사용): " + path);
        return f;
    }

    // ================= 부품 =================

    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    // 부모를 꽉 채우는 상자
    static RectTransform Stretch(Transform parent, string name)
    {
        var rt = Box(parent, name, Center, Center, Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        return rt;
    }

    // 화면 전체를 살짝 어둡게 덮는 창 배경 (뒤쪽 클릭 막음)
    static RectTransform FullScreen(Transform root, string name)
    {
        var rt = Stretch(root, name);
        AddImage(rt, null, Backdrop, raycast: true);
        return rt;
    }

    // 제목 + 내용이 세로로 쌓이는 패널
    static RectTransform Column(Transform parent, string name, string title)
    {
        var col = Box(parent, name, Center, Center, Vector2.zero, Vector2.zero);
        var v = col.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 10;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = v.childForceExpandHeight = false;
        Label(col, "Title", title, 28, TextAnchor.MiddleCenter, 0).GetComponent<LayoutElement>().preferredHeight = 44;
        return col;
    }

    static HorizontalLayoutGroup Row(RectTransform rt, float spacing, RectOffset padding, TextAnchor align)
    {
        var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.padding = padding;
        h.childAlignment = align;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        return h;
    }

    static void Fit(LayoutGroup group)
    {
        var f = group.gameObject.AddComponent<ContentSizeFitter>();
        f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    static void Fixed(RectTransform rt, float w, float h)
    {
        var le = rt.GetComponent<LayoutElement>();
        if (le == null) le = rt.gameObject.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = w;
        le.minHeight = le.preferredHeight = h;
    }

    static Image AddImage(RectTransform rt, Sprite sprite, Color color, bool raycast)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    static Button AddButton(RectTransform rt, Image target)
    {
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = target;
        var c = b.colors;
        c.highlightedColor = new Color(1f, 0.92f, 0.78f);
        c.pressedColor = new Color(0.85f, 0.78f, 0.66f);
        b.colors = c;
        var nav = b.navigation;
        nav.mode = Navigation.Mode.None;   // Space/방향키가 버튼을 누르지 않게
        b.navigation = nav;
        return b;
    }

    static Text AddText(RectTransform rt, string text, int size, TextAnchor align)
    {
        var t = rt.gameObject.AddComponent<Text>();
        t.font = UIFont != null ? UIFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = White;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    // 레이아웃 안에 들어가는 글자 (그림자 있음)
    static Text Label(Transform parent, string name, string text, int size, TextAnchor align, float minWidth)
    {
        var rt = Box(parent, name, Center, Center, Vector2.zero, Vector2.zero);
        var t = AddText(rt, text, size, align);
        if (size >= 28 && UIBoldFont != null) t.font = UIBoldFont;   // 제목은 굵게
        rt.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
        var le = rt.gameObject.AddComponent<LayoutElement>();
        le.minWidth = minWidth;
        return t;
    }

    static void Icon(Transform parent, string name, Sprite sprite, float size)
    {
        var rt = Box(parent, name, Center, Center, Vector2.zero, new Vector2(size, size));
        var img = AddImage(rt, sprite, White, raycast: false);
        img.preserveAspect = true;
        Fixed(rt, size, size);
    }

    // 무기 칸: 배경 Image + Button, 자식 Icon (무기 그림, 처음엔 숨김)
    static Image SlotBox(Transform parent, string name, Sprite bg, float size = Slot)
    {
        var rt = Box(parent, name, Center, Center, Vector2.zero, new Vector2(size, size));
        var img = AddImage(rt, bg, White, raycast: true);
        AddButton(rt, img);
        Fixed(rt, size, size);
        var icon = Box(rt, "Icon", Center, Center, Vector2.zero, new Vector2(48, 48));
        AddImage(icon, null, White, raycast: false).enabled = false;
        return img;
    }

    static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem", typeof(EventSystem));
        var module = es.AddComponent<InputSystemUIInputModule>();   // 새 Input System 용
        module.AssignDefaultActions();
    }

    // ================= aseprite 읽기 =================

    static Sprite FirstSprite(string path)
    {
        var s = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(x => x.name).FirstOrDefault();
        if (s == null) Debug.LogError("그림을 찾을 수 없어요: " + path);
        return s;
    }

    // Aseprite Importer가 만든 애니메이션 클립에서 프레임 순서와 시간을 읽는다 (tag = aseprite 태그 이름, 비우면 첫 클립)
    // 무기 이펙트 그림을 고친 뒤: 열린 씬의 무기 이펙트만 새로 연결 (화면은 그대로)
    [MenuItem("Tree/Update Weapon Effects (무기 이펙트 다시 연결)")]
    public static void UpdateWeaponEffects()
    {
        GameUIController ctrl = Object.FindAnyObjectByType<GameUIController>(FindObjectsInactive.Include);
        if (ctrl == null) { Debug.LogWarning("열린 씬에 GameUI 가 없어요"); return; }
        foreach (WeaponDef def in Weapons)
        {
            WeaponEntry entry = ctrl.weapons.Find(w => w.displayName == def.name);
            if (entry != null) SetEffects(entry, def);
        }
        EditorUtility.SetDirty(ctrl);
        EditorSceneManager.MarkSceneDirty(ctrl.gameObject.scene);
    }

    static void SetEffects(WeaponEntry entry, WeaponDef def)
    {
        entry.effect = LoadAnim(def.fx, def.fxSide);
        entry.effectFacesLeft = def.fxLeft;
        entry.effectImpactFrame = def.fxHit;
        entry.effectOffset = def.sideAt;
        entry.effectDown = def.fxDown != null ? LoadAnim(def.fx, def.fxDown) : null;
        entry.effectDownOffset = def.downAt;
        entry.effectUp = def.fxUp != null ? LoadAnim(def.fx, def.fxUp) : null;
        entry.effectUpOffset = def.upAt;
    }

    static SpriteAnim LoadAnim(string path, string tag = null)
    {
        var all = AssetDatabase.LoadAllAssetsAtPath(path);
        var clip = all.OfType<AnimationClip>().FirstOrDefault(c => string.IsNullOrEmpty(tag) || c.name.EndsWith(tag));
        if (clip == null && !string.IsNullOrEmpty(tag)) Debug.LogError("태그를 찾을 수 없어요: " + path + " / " + tag);
        var anim = new SpriteAnim { canvasSize = CanvasSize(path) };
        if (clip == null)
        {
            anim.frames = new[] { FirstSprite(path) };
            anim.durations = new[] { 0.1f };
            return anim;
        }
        var binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).First(b => b.propertyName == "m_Sprite");
        var keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
        // 마지막 키는 끝 시간을 표시하는 중복 키
        int n = keys.Length - 1;
        anim.frames = new Sprite[n];
        anim.durations = new float[n];
        for (int i = 0; i < n; i++)
        {
            anim.frames[i] = (Sprite)keys[i].value;
            anim.durations[i] = Mathf.Max(0.01f, keys[i + 1].time - keys[i].time);
        }
        return anim;
    }

    // aseprite 파일 머리말에서 캔버스 너비 읽기
    static int CanvasSize(string path)
    {
        using var f = File.OpenRead(path);
        var b = new byte[10];
        f.Read(b, 0, 10);
        return b[8] | (b[9] << 8);
    }
}
