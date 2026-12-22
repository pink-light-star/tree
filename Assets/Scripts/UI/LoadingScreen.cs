using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 씬을 옮길 때 나오는 로딩 화면 (loading.aseprite 그림).
// 쓰는 법: LoadingScreen.Load("Farm");   ← SceneManager.LoadScene 대신
// 씬에 미리 둘 필요 없음. 처음 부를 때 스스로 만들고, 씬이 바뀌어도 남아 있음.
// 나무는 통통 뛰고, LOADING 뒤 점은 하나씩 찍힘. 그림 조각은 Resources/Loading 에서 읽음 (글자는 Tools/loading_cut.lua, 나무는 Tools/character_frames.sh 가 만듦).
// 씬은 File > Build Profiles 의 씬 목록에 들어 있어야 옮길 수 있다.
public class LoadingScreen : MonoBehaviour
{
    public static LoadingScreen Instance { get; private set; }
    public static bool IsLoading => Instance != null && Instance.loading;

    [Tooltip("검게 덮이고 걷히는 시간 (초)")]
    public float fadeSeconds = 0.25f;
    [Tooltip("로딩이 빨라도 최소한 이만큼은 보여 줌 (초)")]
    public float minShowSeconds = 1.2f;
    [Tooltip("점이 하나씩 늘어나는 간격 (초)")]
    public float dotSeconds = 0.3f;
    [Tooltip("나무가 한 번 뛰는 시간 (초)")]
    public float hopSeconds = 0.45f;
    [Tooltip("나무가 뛰는 높이 (그림 픽셀)")]
    public int hopPixels = 3;
    [Tooltip("나무 그림을 1초에 몇 장 넘길지")]
    public float treeFps = 10f;
    [Tooltip("그림 확대 배율 (정수)")]
    public int scale = 4;
    public Color background = new Color32(24, 30, 22, 255);
    [Tooltip("로딩 화면이 나올 때 소리 (비우면 Resources/Sfx/loading)")]
    public AudioClip sound;
    [Range(0f, 1f)] public float soundVolume = 0.6f;

    // 로딩 시작 / 새 씬이 켜진 직후 (화면이 걷히기 전)
    public static event System.Action<string> Started;
    public static event System.Action<string> SceneReady;

    CanvasGroup group;
    RectTransform tree;
    Image treeImage;
    Sprite[] treeFrames;
    // 나무 그림(50x50)을 놓는 자리: 뿌리가 풀밭에 닿고 글자와 안 겹치게
    static readonly Vector2Int TreePos = new Vector2Int(-9, 1);
    const int TreeFrameCount = 6;
    GameObject[] dots;
    // 플레이 중에 스크립트가 다시 컴파일되면 코루틴이 끊겨서 로딩 화면이 안 걷힘.
    // 이 두 값은 그때 false 로 돌아가니까, Update 에서 보고 화면을 스스로 걷음.
    [System.NonSerialized] bool loading;
    [System.NonSerialized] bool routineAlive;
    float animTime;

    const string ArtPath = "Loading/";

    // ---- 쓰는 곳 ----
    public static void Load(string sceneName)
    {
        var s = Ensure();
        if (s.loading) return;
        s.gameObject.SetActive(true);   // 처음 만들 때 숨겨 두므로, 켜야 코루틴이 돈다
        s.StartCoroutine(s.LoadRoutine(sceneName));
    }

    static LoadingScreen Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("LoadingScreen", typeof(RectTransform));
        DontDestroyOnLoad(go);
        var s = go.AddComponent<LoadingScreen>();
        s.Build();
        return s;
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    // 스크립트를 다시 불러온 뒤에도 Instance 가 이 화면을 가리키게
    void OnEnable()
    {
        if (Instance == null) Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---- 화면 만들기 ----
    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;   // 게임 UI 보다 위
        canvas.pixelPerfect = true;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();   // 로딩 중 뒤쪽 클릭 막기
        group = gameObject.AddComponent<CanvasGroup>();

        var bg = Rect("Background", transform);
        bg.anchorMin = Vector2.zero;
        bg.anchorMax = Vector2.one;
        bg.sizeDelta = Vector2.zero;
        bg.gameObject.AddComponent<Image>().color = background;

        // 그림 전체 185x55 를 화면 가운데에
        var art = Rect("Art", transform);
        art.sizeDelta = new Vector2(185, 55) * scale;

        Piece(art, "loading_ground", 0, 48, 185, 7);
        tree = Piece(art, "loading_tree_0", TreePos.x, TreePos.y, 50, 50);
        treeImage = tree.GetComponent<Image>();
        treeFrames = new Sprite[TreeFrameCount];
        for (int i = 0; i < TreeFrameCount; i++) treeFrames[i] = Resources.Load<Sprite>(ArtPath + "loading_tree_" + i);
        Piece(art, "loading_text", 34, 0, 101, 48);
        dots = new[]
        {
            Piece(art, "loading_dot1", 135, 0, 4, 48).gameObject,
            Piece(art, "loading_dot2", 141, 0, 4, 48).gameObject,
            Piece(art, "loading_dot3", 147, 0, 4, 48).gameObject,
        };

        group.alpha = 0f;
        gameObject.SetActive(false);
    }

    static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    // 그림 픽셀 좌표(왼쪽 위 기준)로 조각 놓기
    RectTransform Piece(RectTransform parent, string file, int x, int y, int w, int h)
    {
        var rt = Rect(file, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x * scale, -y * scale);
        rt.sizeDelta = new Vector2(w * scale, h * scale);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = Resources.Load<Sprite>(ArtPath + file);
        img.raycastTarget = false;
        if (img.sprite == null) Debug.LogWarning("로딩 그림을 찾을 수 없어요: Resources/" + ArtPath + file);
        return rt;
    }

    // ---- 움직임 ----
    void Update()
    {
        // 씬을 옮기는 중이 아닌데 화면이 떠 있으면 (코루틴이 끊긴 경우) 걷어 냄
        if (!routineAlive)
        {
            if (group != null) group.alpha = 0f;
            Finish();
            return;
        }

        animTime += Time.unscaledDeltaTime;

        // 점: 0개 → 1 → 2 → 3 → 0 ...
        int shown = Mathf.FloorToInt(animTime / dotSeconds) % (dots.Length + 1);
        for (int i = 0; i < dots.Length; i++) dots[i].SetActive(i < shown);

        // 나무: 통통 (픽셀 단위로 끊어서 뭉개지지 않게)
        float phase = (animTime % hopSeconds) / hopSeconds;
        int up = Mathf.RoundToInt(Mathf.Sin(phase * Mathf.PI) * hopPixels);
        tree.anchoredPosition = new Vector2(TreePos.x * scale, (up - TreePos.y) * scale);
        Sprite look = treeFrames[Mathf.FloorToInt(animTime * treeFps) % treeFrames.Length];
        if (look != null) treeImage.sprite = look;
    }

    // 로딩 소리 (이 오브젝트는 씬이 바뀌어도 남아서, 소리가 끊기지 않음)
    void PlaySound()
    {
        if (sound == null) sound = Resources.Load<AudioClip>("Sfx/loading");
        if (sound == null) return;
        var src = GetComponent<AudioSource>();
        if (src == null)
        {
            src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
        }
        src.PlayOneShot(sound, soundVolume * SoundSettings.Sfx);
    }

    // ---- 씬 옮기기 ----
    IEnumerator LoadRoutine(string sceneName)
    {
        loading = true;
        routineAlive = true;
        animTime = 0f;
        gameObject.SetActive(true);
        Started?.Invoke(sceneName);
        PlaySound();
        yield return Fade(0f, 1f);

        float shownFor = 0f;
        var op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            Debug.LogError($"씬 '{sceneName}' 을 열 수 없어요. File > Build Profiles 의 씬 목록에 넣어 주세요.");
            yield return Fade(1f, 0f);
            Finish();
            yield break;
        }
        op.allowSceneActivation = false;
        while (op.progress < 0.9f || shownFor < minShowSeconds)
        {
            shownFor += Time.unscaledDeltaTime;
            yield return null;
        }
        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;
        yield return null;   // 새 씬의 Start 가 한 번 돌게
        SceneReady?.Invoke(sceneName);

        yield return Fade(1f, 0f);
        Finish();
    }

    void Finish()
    {
        loading = false;
        routineAlive = false;
        gameObject.SetActive(false);
    }

    IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / fadeSeconds);
            yield return null;
        }
        group.alpha = to;
    }
}
