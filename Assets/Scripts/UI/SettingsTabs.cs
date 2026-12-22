using UnityEngine;
using UnityEngine.UI;

// 설정 창의 탭 (조작 키 / 소리). 탭 버튼을 누르면 그 페이지만 보임.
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

    private void Awake()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].onClick.AddListener(() => Show(index));
        }
    }

    // 창을 열 때마다 첫 탭(조작 키)부터
    private void OnEnable()
    {
        Show(0);
    }

    public void Show(int index)
    {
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
