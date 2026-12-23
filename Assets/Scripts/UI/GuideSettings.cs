using UnityEngine;
using UnityEngine.UI;

// 설정 창의 조작 키 탭 아래: 게임을 켤 때 설명 창(조작 키·단계)을 저절로 띄울지 켜기 / 끄기.
// 처음 하는 기기에서는 켜져 있고, 끄면 그 기기에 저장돼서 다음부터는 설명 없이 바로 시작함 (Esc 로는 언제든 볼 수 있음).
public class GuideSettings : MonoBehaviour
{
    private const string ShowKey = "show_guide";

    [SerializeField] private Button onButton;
    [SerializeField] private Button offButton;

    [Header("버튼 색")]
    [SerializeField] private Color selectedColor = new Color32(142, 81, 49, 255);
    [SerializeField] private Color selectedTextColor = new Color32(254, 215, 135, 255);
    [SerializeField] private Color normalColor = new Color32(236, 184, 104, 255);
    [SerializeField] private Color normalTextColor = new Color32(142, 81, 49, 255);

    // 게임을 켤 때 설명 창을 띄울지 (저장된 게 없으면 = 처음 하는 기기면 띄움)
    public static bool ShowAtStart
    {
        get { return PlayerPrefs.GetInt(ShowKey, 1) == 1; }
        set
        {
            PlayerPrefs.SetInt(ShowKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    private void Awake()
    {
        onButton.onClick.AddListener(TurnOn);
        offButton.onClick.AddListener(TurnOff);
    }

    private void OnEnable()
    {
        Paint();
    }

    public void TurnOn()
    {
        ShowAtStart = true;
        Paint();
    }

    public void TurnOff()
    {
        ShowAtStart = false;
        Paint();
    }

    private void Paint()
    {
        bool on = ShowAtStart;
        PaintButton(onButton, on);
        PaintButton(offButton, !on);
    }

    private void PaintButton(Button button, bool selected)
    {
        button.image.color = selected ? selectedColor : normalColor;
        Text label = button.GetComponentInChildren<Text>();
        if (label != null) label.color = selected ? selectedTextColor : normalTextColor;
    }
}
