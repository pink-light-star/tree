using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 메인 로비: 시작 버튼(잎사귀)을 누르거나 Enter/Space 를 누르면 로딩 화면을 거쳐 게임 씬으로.
// 화면은 메뉴 Tree/Build Main Lobby 가 MainLobby 씬에 만들어 둠 (Inspector 에서 바꿔도 됨).
public class MainLobbyUI : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private Button startButton;
    [SerializeField] private RectTransform startArt;
    [Tooltip("설정 버튼과 창 (메뉴 Tree > Add Lobby Settings 가 만듦)")]
    [SerializeField] private Button settingsButton;
    [SerializeField] private GameObject settingsWindow;
    [SerializeField] private Button settingsClose;

    [Header("설정")]
    [Tooltip("시작하면 갈 씬 (File > Build Profiles 의 씬 목록에 있어야 함)")]
    [SerializeField] private string gameScene = "Farm";
    [Tooltip("시작 버튼이 숨 쉬듯 커졌다 작아지는 정도")]
    [SerializeField] private float breathe = 0.03f;

    // 스크립트를 다시 불러오면 false 로 돌아가서 시작 버튼을 다시 누를 수 있음
    [System.NonSerialized] private bool started;

    private void Awake()
    {
        if (startButton != null) startButton.onClick.AddListener(StartGame);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (settingsClose != null) settingsClose.onClick.AddListener(CloseSettings);
        if (settingsWindow != null) settingsWindow.SetActive(false);
    }

    private void Update()
    {
        if (startArt != null)
        {
            float s = 1f + Mathf.Sin(Time.unscaledTime * 2.5f) * breathe;
            startArt.localScale = new Vector3(s, s, 1f);
        }

        Keyboard keyboard = Keyboard.current;
        // 설정 창이 열려 있으면 Esc 로 닫고, Enter 로 게임이 시작되지 않게
        if (SettingsOpen)
        {
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) CloseSettings();
            return;
        }
        if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)) StartGame();
    }

    public bool SettingsOpen => settingsWindow != null && settingsWindow.activeSelf;
    public void OpenSettings() { ShowSettings(true); }
    public void CloseSettings() { ShowSettings(false); }

    private void ShowSettings(bool open)
    {
        if (settingsWindow == null || started) return;
        settingsWindow.SetActive(open);
        GameSounds sounds = GameSounds.Instance;
        if (sounds != null) sounds.Play(open ? sounds.uiOpen : sounds.uiClose);
    }

    public void StartGame()
    {
        if (started) return;
        started = true;
        if (GameSounds.Instance != null) GameSounds.Instance.Play(GameSounds.Instance.uiOpen);
        if (GameSounds.Instance != null) GameSounds.Instance.FadeOutMusic(1f);   // 로비 배경음은 로딩하는 동안 작아지게
        LoadingScreen.Load(gameScene);
    }
}
