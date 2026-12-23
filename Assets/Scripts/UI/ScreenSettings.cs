using UnityEngine;
using UnityEngine.UI;

// 설정 창의 그래픽 탭: 전체 화면 / 창 모드, 창 크기 (작게·보통·크게).
// 창 크기는 모니터 크기에 맞춰 정해서 어느 컴퓨터에서도 화면 밖으로 나가지 않음 (비율은 16:9).
// 고른 화면은 유니티가 저장해서 다음에 켤 때도 그대로. 유니티 에디터 안에서는 버튼 색만 바뀌고 창은 안 바뀜.
public class ScreenSettings : MonoBehaviour
{
    private const string SizeKey = "window_size";

    [SerializeField] private Button fullButton;
    [SerializeField] private Button windowButton;
    [Tooltip("창 크기 버튼: 작게, 보통, 크게")]
    [SerializeField] private Button[] sizeButtons;
    [Tooltip("창 크기: 모니터의 몇 배 (버튼과 같은 순서)")]
    [SerializeField] private float[] sizeScales = { 0.5f, 0.7f, 0.88f };

    [Header("버튼 색")]
    [SerializeField] private Color selectedColor = new Color32(142, 81, 49, 255);
    [SerializeField] private Color selectedTextColor = new Color32(254, 215, 135, 255);
    [SerializeField] private Color normalColor = new Color32(236, 184, 104, 255);
    [SerializeField] private Color normalTextColor = new Color32(142, 81, 49, 255);

    private bool full = true;
    private int size = 1;

    public bool IsFull => full;
    public int Size => size;

    private void Awake()
    {
        fullButton.onClick.AddListener(SetFull);
        windowButton.onClick.AddListener(SetWindow);
        for (int i = 0; i < sizeButtons.Length; i++)
        {
            int index = i;
            sizeButtons[i].onClick.AddListener(() => SetSize(index));
        }
    }

    // 탭을 열 때마다 지금 화면 상태를 보여 줌 (맥의 초록 버튼 등으로 바뀌었을 수도 있음)
    private void OnEnable()
    {
        size = Mathf.Clamp(PlayerPrefs.GetInt(SizeKey, 1), 0, sizeButtons.Length - 1);
        if (!Application.isEditor) full = Screen.fullScreen;
        Paint();
    }

    public void SetFull()
    {
        full = true;
        Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        Paint();
    }

    public void SetWindow()
    {
        full = false;
        float width = Mathf.Min(Display.main.systemWidth, Display.main.systemHeight * 16f / 9f) * sizeScales[size];
        int w = Mathf.RoundToInt(width / 16f) * 16;
        Screen.SetResolution(w, w * 9 / 16, FullScreenMode.Windowed);
        Paint();
    }

    // 크기를 고르면 바로 그 크기의 창으로
    public void SetSize(int index)
    {
        size = index;
        PlayerPrefs.SetInt(SizeKey, size);
        PlayerPrefs.Save();
        SetWindow();
    }

    private void Paint()
    {
        PaintButton(fullButton, full);
        PaintButton(windowButton, !full);
        for (int i = 0; i < sizeButtons.Length; i++) PaintButton(sizeButtons[i], !full && i == size);
    }

    private void PaintButton(Button button, bool on)
    {
        button.image.color = on ? selectedColor : normalColor;
        Text label = button.GetComponentInChildren<Text>();
        if (label != null) label.color = on ? selectedTextColor : normalTextColor;
    }
}
