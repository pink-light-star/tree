using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 테크 트리 창. K 키로 열고 닫는다 (Esc, X 버튼으로도 닫힘).
// 칸을 누르면 아래에 설명이 나오고, 고른 칸을 한 번 더 누르거나 [배우기]를 누르면 레벨이 오른다.
// 창 부품(칸, 가지, 글자)은 씬의 SkillTreeWindow 에 있다. 칸 위치는 씬에서 끌어서 바꾸면 된다.
public class SkillTreeUI : MonoBehaviour
{
    public static SkillTreeUI Instance;

    [Header("연결")]
    [SerializeField] private SkillTree tree;
    [SerializeField] private GameObject window;

    [Header("글자와 버튼")]
    [SerializeField] private Text moneyText;
    [SerializeField] private Text nameText;
    [SerializeField] private Text infoText;
    [SerializeField] private Button upgradeButton;
    [SerializeField] private Text upgradeText;
    [SerializeField] private Button closeButton;
    [Tooltip("화면 오른쪽 위의 테크 트리 버튼 (누르면 창이 열리고 닫힘)")]
    [SerializeField] private Button openButton;

    [Header("색")]
    [SerializeField] private Color lockedColor = new Color(0.45f, 0.42f, 0.4f, 1f);
    [SerializeField] private Color maxedColor = new Color(1f, 0.86f, 0.45f, 1f);

    [Header("키")]
    [SerializeField] private Key openKey = Key.K;

    private SkillSlot[] slots;
    private SkillBranch[] branches;
    private SkillSlot selected;
    private string message = "";

    public bool IsOpen => window != null && window.activeSelf;
    public int ClosedFrame { get; private set; } = -1;   // 같은 프레임의 Esc 로 설정 창이 열리지 않게

    private void Awake()
    {
        Instance = this;
        if (tree == null) tree = GetComponent<SkillTree>();
        slots = window.GetComponentsInChildren<SkillSlot>(true);
        branches = window.GetComponentsInChildren<SkillBranch>(true);
        upgradeButton.onClick.AddListener(UpgradeSelected);
        closeButton.onClick.AddListener(Close);
        if (openButton != null) openButton.onClick.AddListener(Toggle);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard[openKey].wasPressedThisFrame)
        {
            GameUIController ui = GetComponentInParent<GameUIController>();
            if (IsOpen) Close();
            else if (ui == null || !ui.ConfirmOpen) Open();   // 예/아니오 창에 답하는 중에는 안 엶
        }
        else if (IsOpen && keyboard.escapeKey.wasPressedThisFrame)
        {
            Close();
        }

        if (IsOpen) moneyText.text = "코인 " + tree.GetMoney(false) + "   나무 " + tree.GetMoney(true);
    }

    public void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    public void Open()
    {
        window.SetActive(true);
        message = "";
        Refresh();
    }

    public void Close()
    {
        if (!IsOpen) return;
        window.SetActive(false);
        ClosedFrame = Time.frameCount;
    }

    // 칸을 눌렀을 때 (SkillSlot 이 부름)
    public void Select(SkillSlot slot)
    {
        if (selected == slot)
        {
            UpgradeSelected();
            return;
        }
        selected = slot;
        message = "";
        Refresh();
    }

    private void UpgradeSelected()
    {
        if (selected == null) return;
        SkillData skill = selected.Skill;
        string why = tree.WhyCantUpgrade(skill);
        if (why == "")
        {
            tree.Upgrade(skill);
            message = skill.skillName + " " + tree.GetLevel(skill) + "레벨!";
            if (GameSounds.Instance != null) GameSounds.Instance.PlaySkillLearn();
        }
        else
        {
            message = why;
        }
        Refresh();
    }

    private void Refresh()
    {
        foreach (SkillSlot slot in slots)
            slot.Refresh(tree, slot == selected, lockedColor, maxedColor);

        // 잠긴 기술로 가는 가지는 어둡게
        foreach (SkillBranch branch in branches)
        {
            SkillSlot target = branch.To != null ? branch.To.GetComponent<SkillSlot>() : null;
            branch.Locked = target != null && !tree.IsUnlocked(target.Skill);
        }

        RefreshInfo();
    }

    // 아래 설명 상자
    private void RefreshInfo()
    {
        if (selected == null || selected.Skill == null)
        {
            nameText.text = "기술을 골라 주세요";
            infoText.text = "칸을 누르면 설명이 나와요. 고른 칸을 한 번 더 누르면 배워요.";
            upgradeButton.interactable = false;
            upgradeText.text = "배우기";
            return;
        }

        SkillData skill = selected.Skill;
        int level = tree.GetLevel(skill);
        nameText.text = skill.skillName + "  (" + level + "/" + skill.maxLevel + ")";

        string info = skill.description;
        info += "\n" + StatName(skill.stat) + " +" + skill.valuePerLevel + Unit(skill.stat) + " / 레벨";
        if (skill.needSkill != null) info += "     필요: " + skill.needSkill.skillName + " " + skill.needLevel + "레벨";
        if (message != "") info += "\n" + message;
        infoText.text = info;

        upgradeButton.interactable = tree.WhyCantUpgrade(skill) == "";
        if (tree.IsMaxed(skill)) upgradeText.text = "최고 레벨";
        else upgradeText.text = "배우기  " + skill.GetCost(level) + " " + skill.MoneyName();
    }

    private string StatName(SkillStat stat)
    {
        switch (stat)
        {
            case SkillStat.AttackPower: return "공격력";
            case SkillStat.SwingSpeed: return "휘두르기 속도";
            case SkillStat.HitRange: return "공격 범위";
            case SkillStat.WalkSpeed: return "걷기 속도";
            case SkillStat.RunSpeed: return "달리기 속도";
            case SkillStat.TreeGain: return "나무 추가 획득";
            case SkillStat.CoinGain: return "코인 획득";
            case SkillStat.ShopDiscount: return "상점 할인";
            case SkillStat.Durability: return "내구도";
            case SkillStat.CritChance: return "급소 확률";
            case SkillStat.SaveDurability: return "안 닳을 확률";
            case SkillStat.RegrowSpeed: return "다시 자라는 속도";
            case SkillStat.LuckyTree: return "나무 2배 확률";
            case SkillStat.LuckyCoin: return "코인 2배 확률";
            case SkillStat.Stealth: return "안 들킴";
            case SkillStat.Steady: return "덜 밀려남";
        }
        return "";
    }

    private string Unit(SkillStat stat)
    {
        if (stat == SkillStat.AttackPower || stat == SkillStat.TreeGain || stat == SkillStat.Durability) return "";
        return "%";
    }
}
