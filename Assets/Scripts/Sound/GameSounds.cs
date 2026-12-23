using UnityEngine;
using UnityEngine.SceneManagement;

// 게임 소리: 배경음 + 효과음 (나무 타격·막힘·쓰러짐, 나무 달리는 소리, 나무 획득, 장비 장착, 팝업 열기/닫기).
// 소리 파일은 Tools/make_sounds.py 로 만든 것:
//   Assets/Audio/BGM/Resources/BGM/farm_bgm.wav
//   Assets/Audio/SFX/Resources/Sfx/*.wav
// 씬에 GameUIController(농장)나 MainLobbyUI(메인 로비)가 있으면 자동으로 생김 (씬에 따로 넣을 필요 없음).
// 다른 스크립트를 고치지 않으려고, 창이 열렸는지·장착 무기·나무 수가 바뀌는 걸 매 프레임 지켜보다가 소리를 낸다.
// 나무 타격은 FarmTree.AnyStrike, 나무 발소리는 WanderMob.AnyStep 이벤트를 듣는다.
//   타격: 막힘(무기 단계가 낮음) → 돌 때린 소리 / 데미지 → tree_hit.mp3 / 쓰러짐 → tree_fell.mp3
public class GameSounds : MonoBehaviour
{
    public static GameSounds Instance { get; private set; }

    [Header("음량")]
    [Range(0f, 1f)] public float musicVolume = 0.35f;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;
    [Tooltip("게임 시작할 때 배경음이 0에서 점점 커지는 시간(초)")]
    public float musicFadeInSeconds = 3f;
    [Tooltip("게임을 끌 때 배경음이 점점 작아지는 시간(초). 빌드한 게임에서만 (에디터 Play 중지는 바로 꺼짐)")]
    public float musicFadeOutSeconds = 2f;
    [Tooltip("나무 발소리 크기 (도망칠 때 기준, 어슬렁거릴 땐 절반)")]
    [Range(0f, 1f)] public float treeStepVolume = 0.45f;
    [Tooltip("플레이어(화면 가운데)에서 이만큼(칸) 안의 나무 발소리만 들림. 가까울수록 큼")]
    public float treeStepHearRadius = 8f;

    [Header("소리 (비워 두면 Resources 에서 자동으로 불러옴)")]
    public AudioClip bgm;
    [Tooltip("무기 단계가 낮아서 안 베어질 때 (돌 때린 소리)")]
    public AudioClip treeHitBlock;
    [Tooltip("데미지가 들어갈 때 (나무를 때릴 때)")]
    public AudioClip treeHit;
    [Tooltip("나무가 쓰러질 때")]
    public AudioClip treeFell;
    [Tooltip("나무가 뛰어다니는 발소리 (번갈아 재생)")]
    public AudioClip[] treeStep;
    public AudioClip treeGet;
    public AudioClip equip;
    public AudioClip uiOpen;
    public AudioClip uiClose;
    [Tooltip("기술을 배울 때")]
    public AudioClip skillLearn;
    [Tooltip("상점에서 물건을 살 때 (동전)")]
    public AudioClip shopBuy;
    [Tooltip("무기를 휘두를 때 (휙)")]
    public AudioClip swing;

    // 마지막으로 낸 소리 이름 (확인·디버그용)
    public string LastPlayed { get; private set; } = "";
    public bool MusicPlaying => music != null && music.isPlaying;

    AudioSource music, sfx;
    GameUIController ui;
    bool watching;
    bool lastInventory, lastSettings, lastShop, lastSkills;
    int lastEquipped, lastTrees, lastStep = -1;
    float nextStepTime;
    float musicFade;          // 0~1, 배경음 페이드 배율
    float musicFadeSpeed;     // 1초에 얼마나 변하는지 (+ 커짐, - 작아짐)
    bool quitting, quitReady;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        // 로비처럼 농장이 아닌 씬에서 시작해도, 농장 씬이 열릴 때 생기게
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        CreateIfNeeded();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { CreateIfNeeded(); }

    static void CreateIfNeeded()
    {
        if (Instance != null || FindAnyObjectByType<GameSounds>() != null) return;
        // 농장(게임 화면)과 메인 로비에서만
        if (FindAnyObjectByType<GameUIController>() == null && FindAnyObjectByType<MainLobbyUI>() == null) return;
        GameObject go = new GameObject("GameSounds");
        go.AddComponent<GameSounds>();
        go.AddComponent<ChainsawSound>();   // 전기톱 공격 소리
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (bgm == null) bgm = Resources.Load<AudioClip>("BGM/farm_bgm");
        if (treeHitBlock == null) treeHitBlock = Resources.Load<AudioClip>("Sfx/tree_hit_block");
        if (treeHit == null) treeHit = Resources.Load<AudioClip>("Sfx/tree_hit");
        if (treeFell == null) treeFell = Resources.Load<AudioClip>("Sfx/tree_fell");
        if (treeStep == null || treeStep.Length == 0)
            treeStep = new[] { Resources.Load<AudioClip>("Sfx/tree_step_1"), Resources.Load<AudioClip>("Sfx/tree_step_2"), Resources.Load<AudioClip>("Sfx/tree_step_3") };
        if (treeGet == null) treeGet = Resources.Load<AudioClip>("Sfx/tree_get");
        if (equip == null) equip = Resources.Load<AudioClip>("Sfx/equip");
        if (uiOpen == null) uiOpen = Resources.Load<AudioClip>("Sfx/ui_open");
        if (uiClose == null) uiClose = Resources.Load<AudioClip>("Sfx/ui_close");
        if (skillLearn == null) skillLearn = Resources.Load<AudioClip>("Sfx/skill_learn");
        if (shopBuy == null) shopBuy = Resources.Load<AudioClip>("Sfx/shop_buy");
        if (swing == null) swing = Resources.Load<AudioClip>("Sfx/swing");

        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        music.spatialBlend = 0f;
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;
    }

    void OnEnable() { FarmTree.AnyStrike += OnTreeStrike; WanderMob.AnyStep += OnTreeStep; }
    void OnDisable() { FarmTree.AnyStrike -= OnTreeStrike; WanderMob.AnyStep -= OnTreeStep; }
    void OnDestroy()
    {
        if (ui != null)
        {
            ui.SwingStarted -= OnSwing;
            ui.WeaponBroke -= OnWeaponBroke;
            if (ui.shop != null) ui.shop.Bought -= OnBought;
        }
        Application.wantsToQuit -= OnWantsToQuit;
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        ui = FindAnyObjectByType<GameUIController>();
        if (ui != null)
        {
            ui.SwingStarted += OnSwing;
            ui.WeaponBroke += OnWeaponBroke;
            if (ui.shop != null) ui.shop.Bought += OnBought;
        }
        if (bgm != null)
        {
            music.clip = bgm;
            musicFade = 0f;
            music.volume = 0f;
            music.Play();
            FadeInMusic(musicFadeInSeconds);
        }
        Application.wantsToQuit += OnWantsToQuit;
    }

    // ---- 배경음 페이드 ----
    // 반복(loop)되는 곡 파일 자체는 그대로 두고, 재생 음량만 천천히 바꾼다 (반복할 때마다 작아지지 않게)
    public void FadeInMusic(float seconds)
    {
        if (bgm != null && !music.isPlaying) music.Play();
        musicFadeSpeed = seconds > 0f ? 1f / seconds : 100f;
    }

    public void FadeOutMusic(float seconds)
    {
        musicFadeSpeed = seconds > 0f ? -1f / seconds : -100f;
    }

    public float MusicFade => musicFade;

    // 게임을 끌 때: 바로 끄지 않고 배경음을 줄인 다음 끔
    bool OnWantsToQuit()
    {
        if (quitReady || music == null || !music.isPlaying || musicFadeOutSeconds <= 0f) return true;
        if (!quitting)
        {
            quitting = true;
            FadeOutMusic(musicFadeOutSeconds);
        }
        return false;
    }

    void UpdateMusicFade()
    {
        // 메뉴 등으로 게임 시간이 멈춰도 페이드는 진행되게.
        // 씬을 불러오는 첫 프레임처럼 한 프레임이 길면 페이드가 확 건너뛰니, 한 프레임에 최대 0.05초만 진행
        musicFade = Mathf.Clamp01(musicFade + musicFadeSpeed * Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        // 귀는 음량을 로그로 느껴서, 직선 대신 곡선으로 (처음엔 천천히 커지고 끝에서 자연스럽게 사라짐)
        music.volume = musicVolume * SoundSettings.Bgm * musicFade * musicFade;
        if (musicFadeSpeed < 0f && musicFade <= 0f)
        {
            music.Stop();
            musicFadeSpeed = 0f;
            if (quitting) { quitReady = true; Application.Quit(); }
        }
    }

    void Update()
    {
        UpdateMusicFade();
        if (ui == null) return;

        bool inv = ui.InventoryOpen, set = ui.SettingsOpen, shop = ui.shop != null && ui.shop.IsOpen;
        bool skills = SkillTreeUI.Instance != null && SkillTreeUI.Instance.IsOpen;
        int eq = ui.Equipped, trees = ui.TreeCount;

        // 첫 프레임은 지금 상태를 기억만 함 (시작할 때 장착된 무기 등으로 소리 안 나게)
        if (watching)
        {
            if (inv != lastInventory) Play(inv ? uiOpen : uiClose);
            if (set != lastSettings) Play(set ? uiOpen : uiClose);
            if (shop != lastShop) Play(shop ? uiOpen : uiClose);
            if (skills != lastSkills) Play(skills ? uiOpen : uiClose);
            if (eq != lastEquipped) Play(equip, 0.9f, eq >= 0 ? 1f : 0.8f);   // 해제는 조금 낮은 소리
            if (trees > lastTrees) Play(treeGet);
        }
        watching = true;
        lastInventory = inv; lastSettings = set; lastShop = shop; lastSkills = skills;
        lastEquipped = eq; lastTrees = trees;
    }

    // 무기가 부서질 때: 돌 때린 소리를 낮게
    void OnWeaponBroke(int weapon) { Play(treeHitBlock, 1f, 0.6f); }

    void OnTreeStrike(FarmTree tree, FarmTree.StrikeResult result, bool oneShot)
    {
        float jitter = Random.Range(-0.04f, 0.04f);
        switch (result)
        {
            case FarmTree.StrikeResult.Blocked:
                Play(treeHitBlock, 0.8f, 1f + jitter);
                break;
            case FarmTree.StrikeResult.Damaged:
                Play(treeHit, 0.9f, 1f + jitter);
                break;
            case FarmTree.StrikeResult.Felled:
                // 쓰러지는 소리 (한 방이든 여러 번 때려서든 같은 소리)
                Play(treeFell, 1f);
                break;
        }
    }

    void OnSwing() { Play(swing, 0.7f, Random.Range(0.95f, 1.08f)); }
    void OnBought(ShopItem item) { Play(shopBuy, 0.9f); }

    // 테크 트리 창에서 기술을 배웠을 때 (SkillTreeUI 가 부름)
    public void PlaySkillLearn() { Play(skillLearn, 0.9f); }

    // 나무 발소리: 가까운 나무만, 가까울수록 크게. 나무가 많아서 너무 자주는 안 냄
    void OnTreeStep(WanderMob mob)
    {
        if (treeStep == null || treeStep.Length == 0 || Time.time < nextStepTime) return;
        var cam = Camera.main;
        if (cam == null) return;
        float d = Vector2.Distance(cam.transform.position, mob.transform.position);
        if (d > treeStepHearRadius) return;
        float near = 1f - d / treeStepHearRadius;
        float vol = treeStepVolume * near * near * (mob.IsFleeing ? 1f : 0.5f);
        if (vol < 0.02f) return;
        nextStepTime = Time.time + 0.05f;
        int i = Random.Range(0, treeStep.Length);
        if (treeStep.Length > 1 && i == lastStep) i = (i + 1) % treeStep.Length;
        lastStep = i;
        Play(treeStep[i], vol, (mob.IsFleeing ? 1.1f : 0.95f) + Random.Range(-0.08f, 0.08f));
    }

    // 다른 스크립트에서도 쓸 수 있게
    public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null) return;
        LastPlayed = clip.name;
        if (Mathf.Approximately(pitch, 1f))
        {
            sfx.PlayOneShot(clip, volume * sfxVolume * SoundSettings.Sfx);
            return;
        }
        // 음 높이를 바꾸면 다른 소리에 영향이 가지 않게 잠깐 쓰는 소스로
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.pitch = pitch;
        src.PlayOneShot(clip, volume * sfxVolume * SoundSettings.Sfx);
        Destroy(src, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
    }
}
