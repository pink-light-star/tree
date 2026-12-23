using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 인벤토리 창(Tab)에서 아이템에 마우스를 올리면 이름·설명·공격력·속도 등을 보여 주는 작은 창.
// 숫자는 배운 기술까지 더한 지금 값. 설명 글은 GameUIController → Weapons 의 Description 에서 바꿈
public class ItemTooltip : MonoBehaviour
{
    [SerializeField] private GameUIController ui;
    [SerializeField] private RectTransform panel;
    [SerializeField] private Text title;
    [SerializeField] private Text description;
    [Tooltip("왼쪽 줄 이름들 (공격력, 공격 속도 …)")]
    [SerializeField] private Text labels;
    [Tooltip("오른쪽 값들")]
    [SerializeField] private Text values;

    [Header("크기 (1920x1080 기준)")]
    [Tooltip("줄을 뺀 창 높이")]
    [SerializeField] private float baseHeight = 122f;
    [SerializeField] private float lineHeight = 34f;
    [Tooltip("마우스에서 얼마나 떨어져서 뜰지")]
    [SerializeField] private Vector2 offset = new Vector2(22f, -14f);

    // 단계마다 벨 수 있는 나무 색 (1단계부터)
    private static readonly string[] TreeColors = { "초록", "노랑", "빨강", "갈색", "검정" };

    private Canvas canvas;
    private string labelLines;
    private string valueLines;
    private int lineCount;

    private void Awake()
    {
        canvas = GetComponentInParent<Canvas>(true).rootCanvas;
        panel.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        panel.gameObject.SetActive(false);
    }

    private void Update()
    {
        int weapon = -1;
        Vector2 mouse = Vector2.zero;
        bool covered = ui.SettingsOpen || ui.ShopOpen || ui.SkillsOpen || ui.ConfirmOpen;
        if (Mouse.current != null && !covered)
        {
            mouse = Mouse.current.position.ReadValue();
            weapon = WeaponAt(mouse);
        }
        panel.gameObject.SetActive(weapon >= 0);
        if (weapon < 0) return;
        Fill(weapon);
        Place(mouse);
    }

    // 마우스 아래 칸에 든 무기 번호 (없으면 -1)
    public int WeaponAt(Vector2 screen)
    {
        if (Over(ui.equipSlot, screen)) return ui.Equipped;
        for (int i = 0; i < ui.inventorySlots.Length; i++)
        {
            if (Over(ui.inventorySlots[i], screen)) return ui.WeaponInSlot(i);
        }
        return -1;
    }

    private static bool Over(Image slot, Vector2 screen)
    {
        return slot != null && RectTransformUtility.RectangleContainsScreenPoint(slot.rectTransform, screen, null);
    }

    private void Fill(int w)
    {
        WeaponEntry weapon = ui.weapons[w];
        title.text = weapon.displayName;
        description.text = weapon.description;

        labelLines = "";
        valueLines = "";
        lineCount = 0;
        float seconds = ui.AttackSecondsOf(w);
        AddLine("공격력", ui.AttackOf(w).ToString());
        AddLine("공격 속도", ShopUI.SpeedName(seconds) + " (" + seconds.ToString("0.00") + "초)");
        int wider = Mathf.RoundToInt((SkillTree.Multiplier(SkillStat.HitRange, w) - 1f) * 100f);
        if (wider > 0) AddLine("공격 범위", "+" + wider + "%");
        int slower = Mathf.RoundToInt((weapon.moveSpeed - 1f) * 100f);
        if (slower != 0) AddLine("이동 속도", (slower > 0 ? "+" : "") + slower + "%");
        AddLine("내구도", ui.MaxDurability(w) > 0 ? ui.DurabilityLeft(w) + " / " + ui.MaxDurability(w) : "안 부서짐");
        AddLine("벨 수 있는 나무", TreesUpTo(weapon.tier));

        labels.text = labelLines;
        values.text = valueLines;
        panel.sizeDelta = new Vector2(panel.sizeDelta.x, baseHeight + lineHeight * lineCount);
    }

    private void AddLine(string label, string value)
    {
        if (lineCount > 0) { labelLines += "\n"; valueLines += "\n"; }
        labelLines += label;
        valueLines += value;
        lineCount++;
    }

    private static string TreesUpTo(int tier)
    {
        int last = Mathf.Clamp(tier, 1, TreeColors.Length) - 1;
        if (last == 0) return TreeColors[0];
        if (last == TreeColors.Length - 1) return "모든 나무";
        return TreeColors[0] + " ~ " + TreeColors[last];
    }

    // 마우스 오른쪽 아래에. 화면 밖으로 나가면 안쪽으로 밀어 넣음
    private void Place(Vector2 mouse)
    {
        float scale = canvas.scaleFactor;
        Vector2 size = panel.sizeDelta * scale;
        Vector2 at = mouse + offset * scale;
        if (at.x + size.x > Screen.width) at.x = mouse.x - offset.x * scale - size.x;
        at.x = Mathf.Max(0f, at.x);
        at.y = Mathf.Clamp(at.y, size.y, Screen.height);
        panel.position = at;
    }
}
