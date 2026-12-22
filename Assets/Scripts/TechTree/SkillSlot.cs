using UnityEngine;
using UnityEngine.UI;

// 테크 트리 창의 칸 하나. 씬에서 칸을 끌어 옮기면 이어진 가지(SkillBranch)가 따라온다.
// 새 스킬 칸: 칸 하나를 Ctrl+D 로 복사 → Skill 에 스킬 파일을 넣고 → 가지도 하나 복사해서 From/To 를 바꾼다.
[RequireComponent(typeof(Button))]
public class SkillSlot : MonoBehaviour
{
    [SerializeField] private SkillData skill;
    [SerializeField] private Image frame;
    [SerializeField] private Image icon;
    [SerializeField] private Outline selectLine;

    public SkillData Skill => skill;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(OnClick);
    }

    private void OnClick()
    {
        SkillTreeUI.Instance.Select(this);
    }

    // 레벨에 맞는 아이콘과 색 (잠김 = 어둡게, 최고 레벨 = 노랗게)
    public void Refresh(SkillTree tree, bool selected, Color lockedColor, Color maxedColor)
    {
        if (skill == null) return;
        int level = tree.GetLevel(skill);

        Color color = Color.white;
        if (!tree.IsUnlocked(skill)) color = lockedColor;
        else if (tree.IsMaxed(skill)) color = maxedColor;
        frame.color = color;

        icon.sprite = skill.GetIcon(level);
        icon.enabled = icon.sprite != null;
        if (tree.IsUnlocked(skill)) icon.color = Color.white;
        else icon.color = lockedColor;

        selectLine.enabled = selected;
    }
}
