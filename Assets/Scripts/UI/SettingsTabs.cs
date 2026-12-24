using UnityEngine;
using UnityEngine.UI;

// 설정 창의 탭 (조작 키 / 나무 단계 / 무기 단계 / 소리 / 그래픽). 탭 버튼을 누르면 그 페이지만 보임.
// 화면 부품은 메뉴 Tree > Build Legacy UI 가 만들고 아래 칸들을 채운다. 버튼과 페이지는 같은 순서.
public class SettingsTabs : MonoBehaviour
{
    [SerializeField] private Button[] tabs;
    [SerializeField] private GameObject[] pages;

    [Header("탭 색")]
    [SerializeField] private Color selectedColor = new Color32(142, 81, 49, 255);
    [SerializeField] private Color selectedTextColor = new Color32(254, 215, 135, 255);
    [SerializeField] private Color normalColor = new Color32(236, 184, 104, 255);
    [SerializeField] private Color normalTextColor = new Color32(142, 81, 49, 255);

    [Header("처음 플레이할 때")]
    [Tooltip("조작 키를 이만큼(초) 보여 준 다음 나무 단계 탭으로 저절로 넘어감. Esc 로 열 때는 안 넘어감")]
    [SerializeField] private float firstDelay = 2f;
    [Tooltip("그다음 탭으로 넘어가기까지 걸리는 시간(초)")]
    [SerializeField] private float nextDelay = 5f;
    [Tooltip("여기까지만 저절로 넘어감 (탭 번호, 0부터. 2 = 무기 단계)")]
    [SerializeField] private int lastAutoTab = 2;

    private float wait;   // 저절로 넘어가기까지 남은 시간 (0 = 안 넘어감)

    public int Current { get; private set; }

    private void Awake()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].onClick.AddListener(() => Click(index));
        }
    }

    // 창을 열 때마다 첫 탭(조작 키)부터
    private void OnEnable()
    {
        wait = 0f;
        Show(0);
    }

    // 게임을 켜고 처음 창이 떴을 때: 잠시 뒤 나무 단계 → 무기 단계 탭으로
    public void MoveOnLater()
    {
        wait = firstDelay;
    }

    // 탭을 직접 누르면 저절로 넘어가지 않게
    private void Click(int index)
    {
        wait = 0f;
        Show(index);
    }

    private void Update()
    {
        if (wait <= 0f) return;
        wait -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);   // 막 켰을 때 한 프레임이 길어도 건너뛰지 않게
        if (wait > 0f) return;
        Show(Current + 1);
        wait = Current < lastAutoTab ? nextDelay : 0f;
    }

    public void Show(int index)
    {
        Current = index;
        for (int i = 0; i < tabs.Length; i++)
        {
            bool on = i == index;
            pages[i].SetActive(on);
            tabs[i].image.color = on ? selectedColor : normalColor;
            Text label = tabs[i].GetComponentInChildren<Text>();
            if (label != null) label.color = on ? selectedTextColor : normalTextColor;
        }
    }
}
