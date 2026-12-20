using UnityEngine;

// UI 실험 씬(UITest.unity)용 시험 버튼.
// 게임 없이 HUD·퀵슬롯·인벤토리·설정 창이 어떻게 보이는지 바로 눌러 볼 수 있다.
// 화면 왼쪽 위 상자 (F1 로 숨기기/보이기), 오른쪽에 스킬 트리 상자 (F2). 실제 게임 씬에는 넣지 않는다.
[RequireComponent(typeof(GameUIController))]
public class UITester : MonoBehaviour
{
    public bool visible = true;
    public bool skillsVisible = true;

    [Tooltip("시험 버튼 상자 크기 배율")]
    public float boxScale = 1.5f;

    GameUIController ui;
    Rect box = new Rect(16, 120, 220, 0);

    void Awake() { ui = GetComponent<GameUIController>(); }

    void Update()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.f1Key.wasPressedThisFrame) visible = !visible;
        if (kb != null && kb.f2Key.wasPressedThisFrame) skillsVisible = !skillsVisible;
    }

    void OnGUI()
    {
        if (ui == null) return;
        if (skillsVisible) SkillBox();
        if (!visible) return;
        var old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(boxScale, boxScale, 1f));
        GUILayout.BeginArea(new Rect(box.x, box.y, box.width, 1000));
        GUILayout.BeginVertical("box");
        GUILayout.Label($"UI 실험  (F1 숨기기)   {Screen.width}×{Screen.height}");

        GUILayout.Label($"나무 {ui.TreeCount}   코인 {ui.Coins}");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("나무 +1")) ui.AddTree();
        if (GUILayout.Button("나무 +10")) for (int i = 0; i < 10; i++) ui.AddTree();
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("코인 +10")) ui.AddCoins(10);
        if (GUILayout.Button("+1000")) ui.AddCoins(1000);
        if (GUILayout.Button("-10")) ui.AddCoins(-10);
        GUILayout.EndHorizontal();

        GUILayout.Space(6);
        GUILayout.Label("무기 장착 (퀵슬롯 칸)");
        GUILayout.BeginHorizontal();
        for (int i = 0; i < ui.weapons.Count; i++)
            if (GUILayout.Button((i + 1).ToString())) ui.ClickSlot(i);
        if (GUILayout.Button("해제")) ui.Unequip();
        GUILayout.EndHorizontal();
        if (GUILayout.Button("휘두르기")) ui.Swing();

        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(ui.InventoryOpen ? "인벤토리 닫기" : "인벤토리 열기")) ui.ToggleInventory();
        if (GUILayout.Button(ui.SettingsOpen ? "설정 닫기" : "설정 열기")) ui.SetSettingsOpen(!ui.SettingsOpen);
        GUILayout.EndHorizontal();
        if (ui.shop != null && GUILayout.Button(ui.shop.IsOpen ? "상점 닫기" : "상점 열기 (B)"))
        {
            if (ui.shop.IsOpen) ui.shop.Close(); else ui.shop.Open();
        }

        GUILayout.Space(6);
        if (GUILayout.Button("처음 상태로"))
        {
            ui.ResetState();
            if (SkillTree.Instance != null) SkillTree.Instance.ResetAll(false);
        }

        GUILayout.EndVertical();
        GUILayout.EndArea();
        GUI.matrix = old;
    }

    // 오른쪽 위: 스킬 목록 + 배우기 버튼
    string skillMessage = "";

    void SkillBox()
    {
        var tree = SkillTree.Instance;
        var old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(boxScale, boxScale, 1f));
        float w = 260f;
        GUILayout.BeginArea(new Rect(Screen.width / boxScale - w - 16f, 80f, w, 1000f));
        GUILayout.BeginVertical("box");
        GUILayout.Label("스킬 트리  (F2 숨기기)");
        if (tree == null || tree.nodes.Count == 0)
        {
            GUILayout.Label("SkillTree 가 없어요.\n메뉴 Tree > Build Default Skills");
        }
        else
        {
            SkillCategory? last = null;
            foreach (var n in tree.nodes)
            {
                if (n == null) continue;
                if (last != n.category)
                {
                    last = n.category;
                    GUILayout.Label(n.category == SkillCategory.Weapon ? "[무기]" : n.category == SkillCategory.Stat ? "[능력치]" : "[재화]");
                }
                int lv = tree.Level(n);
                string cost = tree.IsMaxed(n) ? "최고" : $"{tree.NextCost(n)} {n.CurrencyName}";
                GUI.enabled = tree.CanUpgrade(n, out var why);
                if (GUILayout.Button($"{n.displayName}  Lv {lv}/{n.maxLevel}  ({cost})")) tree.TryUpgrade(n);
                GUI.enabled = true;
                if (!string.IsNullOrEmpty(why) && !tree.IsMaxed(n) && lv == 0 && !tree.RequirementsMet(n)) GUILayout.Label("   " + why);
            }
            GUILayout.Space(4);
            GUILayout.Label($"공격력 +{tree.Total(SkillStat.AttackPower, ui.Equipped)}   휘두르기 x{SkillTree.Multiplier(SkillStat.SwingSpeed, ui.Equipped):0.00}");
            GUILayout.Label($"범위 x{SkillTree.Multiplier(SkillStat.HitRange):0.00}   걷기 x{SkillTree.Multiplier(SkillStat.WalkSpeed):0.00}   달리기 x{SkillTree.Multiplier(SkillStat.RunSpeed):0.00}");
            GUILayout.Label($"나무 +{tree.Total(SkillStat.TreeGain)}   코인 x{SkillTree.Multiplier(SkillStat.CoinGain):0.00}   할인 {tree.Total(SkillStat.ShopDiscount)}%");
            if (GUILayout.Button("코인 벌기 +100 (코인 획득 % 적용)")) skillMessage = $"+{ui.EarnCoins(100)} 코인";
            if (GUILayout.Button("스킬 초기화 (값 돌려받기)")) tree.ResetAll(true);
            if (skillMessage.Length > 0) GUILayout.Label(skillMessage);
        }
        GUILayout.EndVertical();
        GUILayout.EndArea();
        GUI.matrix = old;
    }
}
