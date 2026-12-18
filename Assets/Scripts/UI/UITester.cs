using UnityEngine;

// UI 실험 씬(UITest.unity)용 시험 버튼.
// 게임 없이 HUD·퀵슬롯·인벤토리·설정 창이 어떻게 보이는지 바로 눌러 볼 수 있다.
// 화면 왼쪽 위 상자 (F1 로 숨기기/보이기). 실제 게임 씬에는 넣지 않는다.
[RequireComponent(typeof(GameUIController))]
public class UITester : MonoBehaviour
{
    public bool visible = true;

    [Tooltip("시험 버튼 상자 크기 배율")]
    public float boxScale = 1.5f;

    GameUIController ui;
    Rect box = new Rect(16, 120, 220, 0);

    void Awake() { ui = GetComponent<GameUIController>(); }

    void Update()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.f1Key.wasPressedThisFrame) visible = !visible;
    }

    void OnGUI()
    {
        if (!visible || ui == null) return;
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
        if (GUILayout.Button("처음 상태로")) ui.ResetState();

        GUILayout.EndVertical();
        GUILayout.EndArea();
        GUI.matrix = old;
    }
}
