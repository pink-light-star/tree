using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// aseprite 애니메이션 한 개 (Aseprite Importer가 만든 프레임 스프라이트 + 프레임 시간)
[System.Serializable]
public class SpriteAnim
{
    public Sprite[] frames;
    public float[] durations;     // 초
    public int canvasSize = 64;   // aseprite 캔버스 크기 (프레임은 빈 곳이 잘려 있어서 위치 계산에 필요)
}

[System.Serializable]
public class WeaponEntry
{
    public string displayName;
    [Tooltip("인벤토리에서 마우스를 올리면 보이는 설명")]
    public string description;
    public SpriteAnim anim;
    [Tooltip("전기톱처럼 장착하면 계속 움직이는 무기")]
    public bool loopIdle;
    [Tooltip("무기 단계. 나무 단계보다 낮으면 그 나무는 안 베어짐 (돌 때린 것처럼 튕김)")]
    [Min(1)] public int tier = 1;
    [Tooltip("공격력. 한 번 때릴 때 나무 체력을 이만큼 깎음. 0 = 단계 x 10")]
    [Min(0)] public int attack = 0;
    [Tooltip("공격 속도: 한 번 공격하는 데 걸리는 시간(초). 작을수록 빠름. 0 = 그림에 그린 시간 그대로")]
    [Min(0f)] public float attackSeconds = 0f;
    [Tooltip("모터 소리 높이 (전기톱·원형 톱처럼 도는 무기). 1 = 그대로")]
    [Range(0.5f, 2f)] public float motorPitch = 1f;
    [Tooltip("들고 있을 때 걷기·달리기 속도 배율. 1 = 그대로, 0.75 = 25% 느려짐 (무거운 무기)")]
    [Range(0.1f, 2f)] public float moveSpeed = 1f;
    [Tooltip("내구도: 나무를 한 그루 쓰러뜨릴 때마다 1 줄고, 0 이 되면 부서져 없어짐. 0 으로 두면 안 부서지는 무기")]
    [Min(0)] public int durability = 0;
    [Tooltip("이 무기로 공격할 때 몸 그림. 무기 그림과 프레임을 1:1 로 같이 넘김 (비우면 평소 그림)")]
    public Sprite[] body;
    [Tooltip("무기 그림이 왼쪽으로 내려찍게 그려졌으면 켜기 (오른쪽을 볼 때 뒤집음)")]
    public bool facesLeft;
    [Tooltip("휘두르지 않을 때(서 있기·걷기) 앞쪽 손에 드는 위치: 오른쪽을 볼 때 몸 가운데에서 몇 칸. 전기톱처럼 계속 도는 무기는 안 씀")]
    public Vector2 carryOffset;
    [Tooltip("들고만 있을 때 날이 몸 쪽을 보는 무기면 켜기 (날이 바깥을 보게 돌려서 듦)")]
    public bool carryBladeOut;
    [Tooltip("휘두르지 않을 때 자루를 쥔 손 자리들: 오른쪽을 볼 때 몸 가운데에서 몇 칸 (손은 2개까지)")]
    public Vector2[] carryHands;
    [Tooltip("켜면 처음에는 없고 상점에서 사야 생김")]
    public bool mustBuy;
    [Tooltip("무기가 나무에 닿는 프레임 번호 (0부터). 이때 나무가 맞고 이펙트가 터짐. 0 이면 애니메이션이 끝날 때")]
    [Min(0)] public int impactFrame;

    [Header("이펙트")]
    [Tooltip("휘두를 때 이펙트. 비우면 기본 베기 이펙트(slash)")]
    public SpriteAnim effect;
    [Tooltip("이펙트 그림이 왼쪽을 보고 그려졌으면 켜기")]
    public bool effectFacesLeft;
    [Tooltip("이펙트에서 '맞는 순간' 프레임 번호 (0부터). 무기가 닿는 순간과 겹치게 늦춰서 틀어 줌")]
    [Min(0)] public int effectImpactFrame;
    [Tooltip("이펙트 위치: 오른쪽을 볼 때 발밑에서 몇 칸 (그림 아래 가운데 기준)")]
    public Vector2 effectOffset;
    [Tooltip("아래 / 위를 볼 때 이펙트. 비우면 옆 이펙트를 그대로 씀")]
    public SpriteAnim effectDown;
    public Vector2 effectDownOffset;
    public SpriteAnim effectUp;
    public Vector2 effectUpOffset;
    [Tooltip("체크하면 손에 들 때 무기 그림을 좌우반전 (무기 그림이 다른 무기와 반대 방향일 때). Animator 캐릭터(Main 씬)에서 씀")]
    public bool flipHorizontal;
}

// 레거시 UI (Canvas + Image + Text + Button) 게임 화면.
// 화면 부품은 메뉴 Tree > Build Legacy UI 가 만들고 아래 칸들을 채운다. Hierarchy 에서 직접 옮기고 고쳐도 된다.
// Tab/I: 인벤토리 창 · 무기 클릭: 장착(자리 바꿈) · 장비 칸 클릭: 해제
// 아래 퀵슬롯: 인벤토리 앞 8칸을 그대로 보여 줌. 클릭 또는 숫자키 1~8 로 장착, 왼쪽 장착 칸 클릭으로 해제
// Space: 휘두르기 → 베기 이펙트 · Esc/설정 버튼: 설정 창
// SwingLanded 를 받는 쪽(TopDownPlayer)이 나무에 맞았는지 정하고 AddTree() 를 부른다.
// 받는 쪽이 없으면(UI 실험 씬) 휘두를 때마다 나무 수 +1.
public class GameUIController : MonoBehaviour
{
    public List<WeaponEntry> weapons = new List<WeaponEntry>();
    [Tooltip("기본 베기 이펙트 (무기에 따로 넣은 이펙트가 없을 때)")]
    public SpriteAnim slash;

    [Header("맨손 (무기가 없을 때 주먹질. 비우면 안 함)")]
    public Sprite[] punchBody;
    [Tooltip("한 프레임 시간(초)")]
    [Min(0.01f)] public float punchFrameTime = 0.1f;
    [Tooltip("주먹이 닿는 프레임 번호 (0부터)")]
    [Min(0)] public int punchImpactFrame = 7;

    [Header("크기 (픽셀아트가 안 뭉개지게 정수 배율)")]
    public int iconScaleMax = 2;
    public int characterScale = 3;

    [Header("설정")]
    [Tooltip("Space 로 휘두르기")]
    public bool spaceToSwing = true;
    [Tooltip("게임을 켜고 처음 들어왔을 때 설정 창(조작 키)을 먼저 보여 줌")]
    public bool showSettingsAtStart;
    [Tooltip("화면 아래에 흰 글씨 안내 문구 보이기 (조작 키는 설정 창에 있음)")]
    public bool showHint;
    [Tooltip("비어 있지 않으면 아래 안내 문구를 이걸로 바꿈")]
    public string hintText = "";
    [Tooltip("시작할 때 장착할 무기 번호 (-1 = 없음)")]
    public int startEquipped = -1;

    [Header("휘두르기 속도 (공속) — 박채완 님 Animator 캐릭터용, 0 = 그린 그대로")]
    [Tooltip("무기를 한 번 휘두르는 시간(초). 0 = aseprite 에 그린 프레임 시간 그대로. 공격 모션 길이와 맞추려면 그 길이를 넣음")]
    public float swingDuration = 0f;
    [Tooltip("베기 이펙트가 재생되는 시간(초). 0 = aseprite 에 그린 프레임 시간 그대로. 클수록 느리게 보임")]
    public float slashDuration = 0f;
    [Tooltip("0 보다 크면: 휘두르기를 시작하고 이 시간(초)이 지난 뒤에 베기 이펙트를 시작 (무기마다 정한 '맞는 순간' 대신)")]
    public float slashDelay = 0f;

    [Header("전기톱처럼 켜고 끄는 무기")]
    [Tooltip("체크: 전기톱을 누를 때마다 켜기/끄기 (켜져 있는 동안 Loop Hit Interval 마다 벰, 제자리). 해제: 장착하면 늘 돌고 누를 때마다 벰")]
    public bool loopToggle = false;
    [Tooltip("무기 이름(Display Name)에 이 글자가 들어 있으면 Loop Idle 체크와 상관없이 켜고 끄는 무기로 취급. 대소문자 무시")]
    public string[] loopWeaponKeywords = { "chainsaw", "전기톱" };
    [Tooltip("켜져 있는 동안 이 간격(초)마다 한 번씩 베기 판정. 0 = 판정 없음")]
    public float loopHitInterval = 0.5f;

    [Header("한글 글꼴 (메뉴가 쿠키런체를 넣어 둠. 기본 글꼴인 글자만 컴퓨터 글꼴로 바꿈)")]
    public string[] koreanFontFamilies = { "Apple SD Gothic Neo", "Malgun Gothic", "Noto Sans KR", "Noto Sans CJK KR" };

    [Header("화면 부품 (Tree > Build Legacy UI 메뉴가 채움)")]
    public Text treeLabel;
    public Text coinLabel;
    public Text hintLabel;
    public Button settingsButton;
    public Button settingsClose;
    [Tooltip("설정 창의 게임 종료 버튼 (누르면 예/아니오 창으로 한 번 물어봄)")]
    public Button settingsQuit;
    public GameObject inventoryWindow;
    [Tooltip("설정 창 (Esc): 탭: 조작 키 / 나무 단계 / 무기 단계 / 소리 / 그래픽")]
    public GameObject settingsWindow;
    [Tooltip("상점 창 (열려 있으면 Tab·Esc·휘두르기를 상점이 먼저 씀)")]
    public ShopUI shop;
    [Tooltip("예 / 아니오 창 (상점에 갈지 물어볼 때)")]
    public ConfirmDialog confirm;
    [Tooltip("인벤토리 칸 (배경 Image + Button, 자식 Icon 이 무기 그림)")]
    public Image[] inventorySlots;
    [Tooltip("퀵슬롯 칸 = 인벤토리 앞쪽 칸과 같은 내용")]
    public Image[] hotbarSlots;
    [Tooltip("인벤토리 창의 장비(무기) 칸")]
    public Image equipSlot;
    [Tooltip("퀵슬롯 왼쪽 장착 칸")]
    public Image hotbarEquip;
    [Tooltip("캐릭터 상자 속 무기 / 베기 이펙트 (부모 = aseprite 캔버스 크기 상자)")]
    public Image weaponFrame;
    public Image slashFrame;
    [Tooltip("빈 장비 칸 그림 / 무기가 있을 때 칸 그림")]
    public Sprite emptyEquipSprite;
    public Sprite slotSprite;

    // 무기가 내려찍는 순간 (애니메이션 끝 / 전기톱은 바로)
    public event System.Action SwingLanded;
    // 무기를 휘두르기 시작할 때 (휙 소리용, 전기톱은 안 냄)
    public event System.Action SwingStarted;
    // 전기톱으로 벨 때마다 (전기톱 소리가 이걸 들음)
    public event System.Action ChainsawAttacked;
    // 누르고 있으면 계속 베는 무기 (전기톱·원형 톱)
    public bool HoldToAttack => equipped >= 0 && !loopToggle && weapons[equipped].loopIdle && weapons[equipped].attackSeconds > 0f;
    public bool HoldingChainsaw => equipped >= 0 && weapons[equipped].loopIdle;
    // 무기 내구도가 다 떨어져 부서졌을 때 (무기 번호)
    public event System.Action<int> WeaponBroke;

    public int TreeCount { get; private set; }
    public int Coins { get; private set; }
    public int Equipped => equipped;
    // 인벤토리 칸에 든 무기 번호 (빈 칸은 -1)
    public int WeaponInSlot(int i) => slots != null && i >= 0 && i < slots.Length ? slots[i] : -1;
    // 장착한 무기 단계 (없으면 0)
    public int EquippedTier => equipped >= 0 && equipped < weapons.Count ? Mathf.Max(1, weapons[equipped].tier) : 0;
    // 무기 공격력 + 공격력 기술 (맨손은 0)
    public int AttackOf(int w)
    {
        if (w < 0 || w >= weapons.Count) return 0;
        int own = weapons[w].attack > 0 ? weapons[w].attack : Mathf.Max(1, weapons[w].tier) * 10;
        return Mathf.Max(1, own + Mathf.RoundToInt(SkillTree.Bonus(SkillStat.AttackPower, w)));
    }
    // 한 번 공격하는 데 걸리는 시간 (공격 속도 기술 포함)
    public float AttackSecondsOf(int w)
    {
        if (w < 0 || w >= weapons.Count) return 0f;
        float own = weapons[w].attackSeconds > 0f ? weapons[w].attackSeconds : TimeUntil(weapons[w].anim, int.MaxValue);
        return own / Mathf.Max(0.01f, SkillTree.Multiplier(SkillStat.SwingSpeed, w));
    }
    public int EquippedAttack => AttackOf(equipped);
    public float MotorPitch => equipped >= 0 && equipped < weapons.Count ? weapons[equipped].motorPitch : 1f;
    public bool IsSwinging => swinging || punching;
    // 지금 든 무기가 계속 도는 무기(전기톱)인지
    public bool EquippedLoops => equipped >= 0 && equipped < weapons.Count && weapons[equipped].loopIdle;
    // 전기톱처럼 켜고 끄는 무기: 지금 장착 중인지 / 켜져 있는지 (loopToggle 일 때만 켜짐)
    public bool IsLoopWeapon => equipped >= 0 && equipped < weapons.Count && IsLoop(weapons[equipped]);
    public bool IsLoopOn => loopOn;
    // 든 무기의 걷기·달리기 속도 배율 (맨손은 1)
    public float EquippedMoveSpeed => equipped >= 0 && equipped < weapons.Count ? weapons[equipped].moveSpeed : 1f;
    // 켜져 있는 전기톱 끄기 (단단한 나무에 튕겼을 때)
    public void StopLoop() { loopOn = false; }
    public bool EquippedFlip => equipped >= 0 && equipped < weapons.Count && weapons[equipped].flipHorizontal;
    // 무기 이름 + 그림 파일 이름 (예: "대형 도끼 greataxe"). Display Name 이 달라도 파일 이름으로 알아볼 수 있게
    public string EquippedName
    {
        get
        {
            if (equipped < 0 || equipped >= weapons.Count) return "";
            var w = weapons[equipped];
            string tex = "";
            if (w.anim != null && w.anim.frames != null && w.anim.frames.Length > 0 && w.anim.frames[0] != null && w.anim.frames[0].texture != null)
                tex = w.anim.frames[0].texture.name;
            return w.displayName + " " + tex;
        }
    }

    // Loop Idle 체크가 켜져 있거나, 무기 이름에 키워드(chainsaw, 전기톱)가 들어 있으면 켜고 끄는 무기
    bool IsLoop(WeaponEntry w)
    {
        if (w == null) return false;
        if (w.loopIdle) return true;
        if (loopWeaponKeywords == null || string.IsNullOrEmpty(w.displayName)) return false;
        foreach (var k in loopWeaponKeywords)
            if (!string.IsNullOrEmpty(k) && w.displayName.IndexOf(k, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    // 프레임이 있고, 프레임마다 시간이 들어 있는 애니메이션인지
    static bool HasAnim(SpriteAnim a) =>
        a != null && a.frames != null && a.frames.Length > 0 && a.durations != null && a.durations.Length >= a.frames.Length;

    // 목표 시간에 맞추려면 시간을 몇 배로 흘려야 하는지 (0 이하면 그린 그대로 = 1배)
    static float SpeedFor(SpriteAnim a, float targetSeconds)
    {
        if (a == null || targetSeconds <= 0f || a.durations == null) return 1f;
        float total = 0f;
        foreach (var x in a.durations) total += x;
        return total > 0f ? total / targetSeconds : 1f;
    }

    // 화면 좌표(마우스)가 UI 버튼 위인지 (버튼 누를 때 게임 속에서 휘두르지 않게)
    public bool IsPointerOverButton(Vector2 screenPos)
    {
        var es = EventSystem.current;
        if (es == null) return false;
        var data = new PointerEventData(es) { position = screenPos };
        raycastResults.Clear();
        es.RaycastAll(data, raycastResults);
        foreach (var r in raycastResults)
            if (r.gameObject.GetComponentInParent<Selectable>() != null) return true;
        return false;
    }
    // 지금 보여 줄 무기/이펙트 프레임 (게임 화면 속 캐릭터가 손에 들 때 씀)
    public Sprite CurrentWeaponSprite
    {
        get
        {
            if (equipped < 0 || equipped >= weapons.Count) return null;
            var a = weapons[equipped] != null ? weapons[equipped].anim : null;
            if (!HasAnim(a)) return null;
            return a.frames[Mathf.Clamp(weaponFrameIndex, 0, a.frames.Length - 1)];
        }
    }
    public Sprite CurrentSlashSprite => slashFrameIndex >= 0 && fx != null && fx.frames.Length > 0 ? fx.frames[slashFrameIndex] : null;
    // 무기 그림을 왼쪽 기준으로 그렸는지 (오른쪽을 볼 때 뒤집기)
    public bool WeaponFacesLeft => equipped >= 0 && weapons[equipped].facesLeft;
    // 휘두르지 않고 앞쪽 손에 들고만 있는지 / 그때 드는 위치
    public bool IsCarrying => equipped >= 0 && !swinging && !weapons[equipped].loopIdle;
    public Vector2 CarryOffset => equipped >= 0 ? weapons[equipped].carryOffset : Vector2.zero;
    public bool CarryBladeOut => equipped >= 0 && weapons[equipped].carryBladeOut;
    // 자루를 쥔 손 자리 (휘두르는 중이거나 무기가 없으면 null: 공격 그림에는 손이 그려져 있음)
    public Vector2[] CarryHands => equipped >= 0 && !swinging ? weapons[equipped].carryHands : null;
    // 무기 캔버스 크기 (몸과 무기를 캔버스 가운데끼리 맞출 때 씀)
    public int WeaponCanvasSize => equipped >= 0 && weapons[equipped].anim != null ? weapons[equipped].anim.canvasSize : 64;
    // 공격할 때 몸 그림: 지금 무기 프레임과 짝인 그림 (공격 중이 아니거나 그림이 없으면 null)
    public Sprite CurrentAttackBody
    {
        get
        {
            if (punching) return punchBody[Mathf.Clamp(punchFrameIndex, 0, punchBody.Length - 1)];
            if (equipped < 0 || (!swinging && !LoopRunning(weapons[equipped]))) return null;
            Sprite[] b = weapons[equipped].body;
            return b != null && b.Length > 0 ? b[Mathf.Clamp(weaponFrameIndex, 0, b.Length - 1)] : null;
        }
    }
    // 바라보는 방향 (플레이어가 알려 줌). 위·아래를 볼 때 다른 이펙트를 고르는 데 씀
    public Vector2 AimDirection { get; set; }
    public bool EffectFacesLeft => equipped >= 0 && weapons[equipped].effectFacesLeft;
    // 지금 나오는 이펙트가 옆모습인지 (옆모습만 좌우로 뒤집음) / 위쪽인지 (몸 뒤에 그림) / 자리
    public bool EffectIsSide => fxDirection == 0;
    public bool EffectIsUp => fxDirection > 0;
    public Vector2 EffectOffset
    {
        get
        {
            if (equipped < 0) return Vector2.zero;
            WeaponEntry w = weapons[equipped];
            return fxDirection > 0 ? w.effectUpOffset : fxDirection < 0 ? w.effectDownOffset : w.effectOffset;
        }
    }
    // 휘두르기 시작부터 무기가 닿을 때까지 걸리는 시간 (휘두르기 속도 기술 반영)
    public float ImpactTime => equipped >= 0 ? TimeUntil(weapons[equipped].anim, weapons[equipped].impactFrame) / SwingSpeed : 0f;
    public bool InventoryOpen => inventoryWindow != null && inventoryWindow.activeSelf;
    public bool SettingsOpen => settingsWindow != null && settingsWindow.activeSelf;
    public bool ShopOpen => shop != null && (shop.IsOpen || shop.ClosedFrame == Time.frameCount);
    // 테크 트리 창 (K) 이 열려 있거나 이번 프레임에 닫혔는지
    public bool SkillsOpen => SkillTreeUI.Instance != null && (SkillTreeUI.Instance.IsOpen || SkillTreeUI.Instance.ClosedFrame == Time.frameCount);
    public bool AnyWindowOpen => InventoryOpen || SettingsOpen || ShopOpen || SkillsOpen || ConfirmOpen;
    public bool ConfirmOpen => confirm != null && confirm.IsOpen;

    static readonly Key[] HotbarKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };

    readonly List<RaycastResult> raycastResults = new List<RaycastResult>();
    readonly List<Image> slotIcons = new List<Image>();
    readonly List<Image> hotbarIcons = new List<Image>();
    Image equipIcon, hotbarEquipIcon;

    int[] slots;
    bool[] owned;           // 갖고 있는 무기
    int[] wear;             // 무기마다 닳은 정도 (남은 내구도 = 최대 - 닳은 정도)
    int equipped = -1;
    int weaponFrameIndex;
    float weaponTimer;
    bool swinging;
    bool landed;            // 이번 휘두르기에서 이미 맞았는지
    bool punching;          // 맨손 주먹질 중
    int punchFrameIndex;
    float punchTimer;
    int fxDirection;        // 이펙트 방향: 0 옆, 1 위, -1 아래
    int slashFrameIndex = -1;
    SpriteAnim fx;   // 지금 나오는 이펙트 (무기마다 다름)
    float fxWait;    // 이펙트가 나오기까지 남은 시간
    float slashTimer;
    bool loopOn;            // 전기톱 (loopToggle): 켜져 있는지
    float loopHitTimer;
    float loopRest;         // 전기톱·원형 톱: 다음에 벨 수 있을 때까지 남은 시간
    bool bound;

    // 이번에 게임을 켠 뒤 설정 창을 이미 보여 줬는지 (로비에 갔다 와도 또 뜨지 않게)
    static bool settingsShown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { settingsShown = false; }

    void Start() { Bind(); }

    public void Bind()
    {
        if (bound) return;
        if (treeLabel == null || coinLabel == null || inventoryWindow == null || inventorySlots == null || inventorySlots.Length == 0)
        {
            Debug.LogError("GameUI: 화면 부품이 비어 있어요. 메뉴 Tree > Build Legacy UI 를 눌러 주세요.", this);
            enabled = false;
            return;
        }
        bound = true;

        ApplyKoreanFont();
        if (!string.IsNullOrEmpty(hintText) && hintLabel != null) hintLabel.text = hintText;
        if (hintLabel != null) hintLabel.gameObject.SetActive(showHint);

        for (int i = 0; i < inventorySlots.Length; i++)
        {
            int index = i;
            slotIcons.Add(IconOf(inventorySlots[i]));
            OnClick(inventorySlots[i], () => ClickSlot(index));
        }
        if (hotbarSlots != null)
            for (int i = 0; i < hotbarSlots.Length; i++)
            {
                int index = i;
                hotbarIcons.Add(IconOf(hotbarSlots[i]));
                OnClick(hotbarSlots[i], () => ClickSlot(index));
            }
        equipIcon = IconOf(equipSlot);
        hotbarEquipIcon = IconOf(hotbarEquip);
        OnClick(equipSlot, Unequip);
        OnClick(hotbarEquip, Unequip);
        if (settingsButton != null) settingsButton.onClick.AddListener(() => SetSettingsOpen(true));
        if (settingsClose != null) settingsClose.onClick.AddListener(() => SetSettingsOpen(false));
        if (settingsQuit != null) settingsQuit.onClick.AddListener(AskQuit);

        slots = new int[slotIcons.Count];
        FillStartWeapons();
        if (startEquipped >= 0 && startEquipped < weapons.Count) ClickSlot(System.Array.IndexOf(slots, startEquipped));

        inventoryWindow.SetActive(false);
        bool first = showSettingsAtStart && !settingsShown && GuideSettings.ShowAtStart;   // 설정에서 끄면 안 띄움
        SetSettingsOpen(first);
        if (first && settingsWindow != null)   // 처음에는 조작 키부터, 단계표는 조금 뒤에
        {
            SettingsTabs settingsTabs = settingsWindow.GetComponent<SettingsTabs>();
            if (settingsTabs != null) settingsTabs.MoveOnLater();
        }
        if (showSettingsAtStart) settingsShown = true;
        Refresh();
    }

    static Image IconOf(Image slot)
    {
        if (slot == null) return null;
        var t = slot.transform.Find("Icon");
        return t != null ? t.GetComponent<Image>() : null;
    }

    static void OnClick(Image slot, UnityEngine.Events.UnityAction action)
    {
        if (slot == null) return;
        var b = slot.GetComponent<Button>();
        if (b != null) b.onClick.AddListener(action);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null)
        {
            bool shopOpen = ShopOpen || SkillsOpen || ConfirmOpen;   // 상점·기술·예/아니오 창이 열려 있으면 Esc 는 그 창이 닫음
            if (!shopOpen && (kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame)) ToggleInventory();
            if (!shopOpen && kb.escapeKey.wasPressedThisFrame) SetSettingsOpen(!SettingsOpen);
            if (!shopOpen && !SettingsOpen && spaceToSwing && (kb.spaceKey.wasPressedThisFrame || (HoldToAttack && kb.spaceKey.isPressed))) Swing();
            if (!AnyWindowOpen)
                for (int k = 0; k < hotbarIcons.Count && k < HotbarKeys.Length; k++)
                    if (kb[HotbarKeys[k]].wasPressedThisFrame) ClickSlot(k);
        }
        Animate(Time.deltaTime);
    }

    public void ToggleInventory() => inventoryWindow.SetActive(!InventoryOpen);

    public void SetSettingsOpen(bool open)
    {
        if (settingsWindow != null) settingsWindow.SetActive(open);
    }

    // 게임 종료: 실수로 누르지 않게 한 번 물어봄
    public void AskQuit()
    {
        if (confirm != null) confirm.Open("게임을 종료하시겠습니까?", QuitGame);
        else QuitGame();
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // 에디터에서는 플레이를 멈춤
#else
        Application.Quit();
#endif
    }

    // ---- 장착 ----
    public void ClickSlot(int i)
    {
        if (!bound || i < 0 || i >= slots.Length) return;
        int w = slots[i];
        if (w < 0) return;
        slots[i] = equipped;   // 장착 중이던 무기는 이 칸으로 (없으면 빈 칸)
        equipped = w;
        swinging = false;
        loopOn = false;
        weaponFrameIndex = 0;
        weaponTimer = 0f;
        Refresh();
    }

    public void Unequip()
    {
        if (!bound || equipped < 0) return;
        int empty = System.Array.IndexOf(slots, -1);
        if (empty < 0) return;   // 인벤토리가 꽉 참
        slots[empty] = equipped;
        equipped = -1;
        swinging = false;
        loopOn = false;
        Refresh();
    }

    // 처음 갖고 있는 무기만 앞 칸부터 (Must Buy 인 무기는 상점에서 사야 함)
    void FillStartWeapons()
    {
        owned = new bool[weapons.Count];
        wear = new int[weapons.Count];
        for (int s = 0; s < slots.Length; s++) slots[s] = -1;
        int next = 0;
        for (int w = 0; w < weapons.Count; w++)
        {
            if (weapons[w].mustBuy || next >= slots.Length) continue;
            owned[w] = true;
            slots[next] = w;
            next++;
        }
    }

    public bool HasWeapon(int w) => owned != null && w >= 0 && w < owned.Length && owned[w];

    // 새 무기를 인벤토리 첫 빈 칸에 넣기. 이미 있거나 칸이 없으면 false
    public bool GiveWeapon(int w)
    {
        if (!bound || w < 0 || w >= weapons.Count || HasWeapon(w)) return false;
        int empty = System.Array.IndexOf(slots, -1);
        if (empty < 0) return false;
        owned[w] = true;
        wear[w] = 0;   // 새로 사면 다시 가득
        slots[empty] = w;
        Refresh();
        return true;
    }

    // 남은 내구도 (안 부서지는 무기는 0)
    public int DurabilityLeft(int w) => wear != null && w >= 0 && w < wear.Length ? Mathf.Max(0, MaxDurability(w) - wear[w]) : 0;

    // 최대 내구도: 무기에 적힌 값 + 내구도 기술. 들고 있는 중에 기술을 배워도 바로 늘어남
    public int MaxDurability(int w)
    {
        if (w < 0 || w >= weapons.Count || weapons[w].durability <= 0) return 0;
        return weapons[w].durability + Mathf.Max(0, Mathf.RoundToInt(SkillTree.Bonus(SkillStat.Durability, w)));
    }

    // 칸의 무기 그림과 내구도 숫자 다시 그리기 (기술을 배웠을 때)
    public void RefreshWeapons() { if (bound) Refresh(); }

    // 든 무기의 내구도를 1 줄이기 (나무를 쓰러뜨렸을 때). 0 이 되면 부서져서 없어지고, 상점에서 다시 살 수 있음
    public void WearWeapon()
    {
        if (!bound || equipped < 0 || weapons[equipped].durability <= 0) return;
        if (SkillTree.Lucky(SkillStat.SaveDurability, equipped)) return;   // 튼튼한 손잡이 기술
        int w = equipped;
        wear[w]++;
        if (DurabilityLeft(w) <= 0)
        {
            owned[w] = false;
            equipped = -1;
            swinging = false;
            loopOn = false;
            slashFrameIndex = -1;
            fx = null;
        }
        Refresh();
        if (equipped < 0 && WeaponBroke != null) WeaponBroke(w);
    }

    // ---- 휘두르기 ----
    public void Swing()
    {
        if (equipped < 0)
        {
            if (punching || punchBody == null || punchBody.Length == 0) return;
            punching = true;
            landed = false;
            punchFrameIndex = 0;
            punchTimer = 0f;
            if (SwingStarted != null) SwingStarted();
            return;
        }
        if (loopToggle && IsLoop(weapons[equipped]))   // 전기톱 (켜고 끄기): 누를 때마다 켜기/끄기 (이펙트 없음)
        {
            loopOn = !loopOn;
            weaponFrameIndex = 0;
            weaponTimer = 0f;
            loopHitTimer = 0f;
            return;
        }
        if (!HasAnim(weapons[equipped].anim)) return;   // 그림이 없는 무기는 휘두를 수 없음
        if (weapons[equipped].loopIdle && loopRest > 0f) return;   // 전기톱·원형 톱도 정한 속도보다 빨리는 못 벰
        if (swinging) return;   // 휘두르는 중에 또 눌러도 나오던 이펙트가 끊기지 않게
        // 이펙트: 무기에 따로 있으면 그걸, 없으면 기본 베기
        SpriteAnim own = weapons[equipped].effect;
        fx = own != null && own.frames != null && own.frames.Length > 0 ? own : slash;
        // 위·아래를 볼 때 따로 그린 이펙트가 있으면 그걸로
        fxDirection = 0;
        if (AimDirection.y > 0.5f && HasAnim(weapons[equipped].effectUp)) { fx = weapons[equipped].effectUp; fxDirection = 1; }
        else if (AimDirection.y < -0.5f && HasAnim(weapons[equipped].effectDown)) { fx = weapons[equipped].effectDown; fxDirection = -1; }
        slashFrameIndex = -1;
        slashTimer = 0f;
        // 무기가 닿는 순간에 이펙트의 '맞는' 프레임이 오도록 늦춤 (전기톱은 바로)
        WeaponEntry we = weapons[equipped];
        fxWait = we.loopIdle ? 0f : slashDelay > 0f ? slashDelay : Mathf.Max(0f, ImpactTime - TimeUntil(fx, we.effectImpactFrame) / SwingSpeed);
        if (weapons[equipped].loopIdle)   // 전기톱: 이미 돌고 있으니 바로 벤다
        {
            if (weapons[equipped].attackSeconds > 0f) loopRest = AttackSecondsOf(equipped);
            if (ChainsawAttacked != null) ChainsawAttacked();
            Land();
            return;
        }
        swinging = true;
        landed = false;
        if (SwingStarted != null) SwingStarted();
        weaponFrameIndex = 0;
        weaponTimer = 0f;
    }

    void Land()
    {
        if (SwingLanded != null) SwingLanded();
        else AddTree();
    }

    public void AddTree()
    {
        TreeCount++;
        if (treeLabel != null) treeLabel.text = TreeCount.ToString();
    }

    // 나무 수를 더하거나 빼기 (기술을 나무로 배울 때 씀). 0 아래로 안 내려감
    public void AddTrees(int amount)
    {
        TreeCount = Mathf.Max(0, TreeCount + amount);
        if (treeLabel != null) treeLabel.text = TreeCount.ToString();
    }

    // 게임에서 코인을 벌 때: 기술의 코인 획득 % 가 붙음 (AddCoins 는 그대로 더함)
    public int EarnCoins(int amount)
    {
        int gained = Mathf.RoundToInt(amount * SkillTree.Multiplier(SkillStat.CoinGain));
        if (SkillTree.Lucky(SkillStat.LuckyCoin)) gained *= 2;
        AddCoins(gained);
        return gained;
    }

    public void AddCoins(int amount)
    {
        Coins = Mathf.Max(0, Coins + amount);
        if (coinLabel != null) coinLabel.text = Coins.ToString();
    }

    // 나무 수·코인 0, 장착 해제, 무기를 처음 칸으로 (UI 실험 씬에서 씀)
    public void ResetState()
    {
        if (!bound) return;
        TreeCount = 0;
        Coins = 0;
        equipped = -1;
        swinging = false;
        slashFrameIndex = -1;
        fx = null;
        FillStartWeapons();
        Refresh();
    }

    // ---- 애니메이션 ----
    void Animate(float dt)
    {
        if (!bound) return;
        if (loopRest > 0f) loopRest -= dt;

        // 전기톱이 켜져 있는 동안은 일정 간격으로 벰 (loopToggle)
        if (loopOn && equipped >= 0 && IsLoop(weapons[equipped]) && loopHitInterval > 0f && dt > 0f)
        {
            loopHitTimer += dt;
            if (loopHitTimer >= loopHitInterval)
            {
                loopHitTimer -= loopHitInterval;
                if (ChainsawAttacked != null) ChainsawAttacked();
                Land();
            }
        }

        AnimatePunch(dt);

        if (equipped < 0)
        {
            Show(weaponFrame, false);
        }
        else
        {
            var w = weapons[equipped];
            var a = w != null ? w.anim : null;
            bool hasAnim = HasAnim(a);
            if (!hasAnim) swinging = false;   // 그림이 없는 무기는 휘두르는 상태에 갇히지 않게
            bool looping = LoopRunning(w);
            if (hasAnim && (swinging || looping))
            {
                // 휘두를 때만 기술의 휘두르기 속도(와 swingDuration 맞춤)가 붙음
                weaponTimer += swinging ? dt * SwingSpeed * SpeedFor(a, w.attackSeconds > 0f ? 0f : swingDuration) : dt;
                while (weaponTimer >= a.durations[weaponFrameIndex])
                {
                    weaponTimer -= a.durations[weaponFrameIndex];
                    weaponFrameIndex++;
                    // 무기가 닿는 프레임에 바로 때림
                    if (swinging && !landed && w.impactFrame > 0 && weaponFrameIndex == w.impactFrame)
                    {
                        landed = true;
                        Land();
                    }
                    if (weaponFrameIndex >= a.frames.Length)
                    {
                        weaponFrameIndex = 0;
                        if (swinging)
                        {
                            swinging = false;
                            weaponTimer = 0f;
                            if (!landed) Land();
                            break;
                        }
                    }
                }
            }
            Show(weaponFrame, hasAnim);
            if (hasAnim)
            {
                weaponFrameIndex = Mathf.Clamp(weaponFrameIndex, 0, a.frames.Length - 1);
                DrawFrame(weaponFrame, a, weaponFrameIndex, characterScale);
            }
        }

        if (fx != null && slashFrameIndex < 0 && fxWait >= 0f)
        {
            fxWait -= dt;
            if (fxWait < 0f) { slashFrameIndex = 0; slashTimer = 0f; }
        }
        if (slashFrameIndex < 0 || fx == null || fx.frames.Length == 0)
        {
            Show(slashFrame, false);
        }
        else
        {
            float fxSpeed = equipped >= 0 && !weapons[equipped].loopIdle ? SwingSpeed : 1f;   // 공격 속도 기술만큼 이펙트도 빨라져야 무기와 안 어긋남
            slashTimer += dt * fxSpeed * SpeedFor(fx, slashDuration);   // 이펙트 재생 시간을 slashDuration 에 맞춤 (0 = 그대로)
            while (slashFrameIndex >= 0 && slashTimer >= fx.durations[slashFrameIndex])
            {
                slashTimer -= fx.durations[slashFrameIndex];
                slashFrameIndex++;
                if (slashFrameIndex >= fx.frames.Length) { slashFrameIndex = -1; fx = null; }
            }
            Show(slashFrame, slashFrameIndex >= 0);
            if (slashFrameIndex >= 0) DrawFrame(slashFrame, fx, slashFrameIndex, characterScale);
        }
    }

    // 맨손 주먹질 넘기기 (무기를 들면 바로 멈춤)
    void AnimatePunch(float dt)
    {
        if (!punching) return;
        if (equipped >= 0) { punching = false; return; }
        punchTimer += dt;
        while (punchTimer >= punchFrameTime)
        {
            punchTimer -= punchFrameTime;
            punchFrameIndex++;
            if (punchFrameIndex >= punchBody.Length) { punching = false; return; }
            if (!landed && punchFrameIndex >= punchImpactFrame)
            {
                landed = true;
                if (SwingLanded != null) SwingLanded();
            }
        }
    }

    // 전기톱처럼 계속 도는 무기가 지금 돌고 있는지
    bool LoopRunning(WeaponEntry w)
    {
        return w != null && (loopToggle ? IsLoop(w) && loopOn : w.loopIdle);
    }

    // 휘두르기 빠르기 (그린 속도의 몇 배): 무기마다 정한 공격 시간 x 기술
    float SwingSpeed => equipped >= 0 ? Mathf.Max(0.01f, SkillTree.Multiplier(SkillStat.SwingSpeed, equipped)) * SpeedFor(weapons[equipped].anim, weapons[equipped].attackSeconds) : 1f;

    // 애니메이션 처음부터 frame 번째 프레임이 시작할 때까지 걸리는 시간
    static float TimeUntil(SpriteAnim a, int frame)
    {
        if (a == null || a.durations == null) return 0f;
        float t = 0f;
        for (int i = 0; i < frame && i < a.durations.Length; i++) t += a.durations[i];
        return t;
    }

    static void Show(Image img, bool on)
    {
        if (img != null) img.enabled = on;
    }

    // 잘린 프레임을 aseprite 캔버스 원래 위치에 그린다 (캔버스 크기가 달라도 부모 상자의 가운데에 맞춤).
    // Aseprite Importer 기본값: 피벗 = 캔버스 아래 가운데.
    static void DrawFrame(Image img, SpriteAnim a, int index, int scale)
    {
        if (img == null) return;
        var s = a.frames[index];
        var r = s.rect;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0f, 1f);
        img.sprite = s;
        rt.sizeDelta = new Vector2(r.width * scale, r.height * scale);
        rt.anchoredPosition = new Vector2(-s.pivot.x * scale, (r.height - s.pivot.y - a.canvasSize / 2f) * scale);
    }

    // ---- 화면 갱신 ----
    void Refresh()
    {
        for (int i = 0; i < slotIcons.Count; i++) SetIcon(slotIcons[i], slots[i]);
        for (int i = 0; i < hotbarIcons.Count; i++) SetIcon(hotbarIcons[i], i < slots.Length ? slots[i] : -1);
        SetIcon(equipIcon, equipped);
        SetIcon(hotbarEquipIcon, equipped);
        // 비어 있을 때만 칼 모양 칸, 장착하면 보통 칸
        var bg = equipped < 0 && emptyEquipSprite != null ? emptyEquipSprite : slotSprite;
        if (bg != null)
        {
            if (equipSlot != null) equipSlot.sprite = bg;
            if (hotbarEquip != null) hotbarEquip.sprite = bg;
        }
        treeLabel.text = TreeCount.ToString();
        coinLabel.text = Coins.ToString();
        Animate(0f);
    }

    void SetIcon(Image icon, int w)
    {
        if (icon == null) return;
        ShowDurability(icon, w);
        if (w < 0)
        {
            icon.enabled = false;
            return;
        }
        var s = weapons[w].anim.frames[0];
        float size = Mathf.Max(s.rect.width, s.rect.height);
        // 칸이 크면 그림도 크게 (보통 칸 64 → 60 안에 들어가게)
        float room = ((RectTransform)icon.transform.parent).rect.width - 4f;
        if (room < 60f) room = 60f;
        float scale = Mathf.Clamp(Mathf.Floor(room / size), 1f, room > 60f ? iconScaleMax + 1 : iconScaleMax);
        icon.enabled = true;
        icon.sprite = s;
        icon.rectTransform.sizeDelta = new Vector2(s.rect.width * scale, s.rect.height * scale);
    }

    // 칸 오른쪽 아래에 남은 내구도 숫자 (내구도가 있는 무기만)
    void ShowDurability(Image icon, int w)
    {
        Transform slot = icon.transform.parent;
        Transform found = slot.Find("Durability");
        bool show = w >= 0 && weapons[w].durability > 0;
        if (found == null)
        {
            if (!show) return;
            GameObject go = new GameObject("Durability", typeof(RectTransform));
            go.transform.SetParent(slot, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-7f, 4f);
            rt.sizeDelta = new Vector2(50f, 26f);
            Text made = go.AddComponent<Text>();
            made.font = coinLabel.font;
            made.fontSize = 20;
            made.alignment = TextAnchor.LowerRight;
            made.horizontalOverflow = HorizontalWrapMode.Overflow;   // 글꼴 줄 높이가 커도 잘리지 않게
            made.verticalOverflow = VerticalWrapMode.Overflow;
            made.raycastTarget = false;
            Outline line = go.AddComponent<Outline>();
            line.effectColor = new Color(0.25f, 0.12f, 0.05f);
            line.effectDistance = new Vector2(2f, -2f);
            found = go.transform;
        }
        found.gameObject.SetActive(show);
        if (!show) return;
        Text label = found.GetComponent<Text>();
        int left = DurabilityLeft(w);
        label.text = left.ToString();
        label.color = left <= 3 ? new Color(1f, 0.45f, 0.35f) : Color.white;   // 곧 부서지면 빨갛게
    }

    // 글꼴이 비었거나 유니티 기본 글꼴(한글 없음)인 글자만 컴퓨터에 깔린 한글 글꼴로 바꾼다
    void ApplyKoreanFont()
    {
        var plain = new List<Text>();
        foreach (var t in GetComponentsInChildren<Text>(true))
            if (t.font == null || t.font.name == "LegacyRuntime") plain.Add(t);
        if (plain.Count == 0) return;
        var installed = new HashSet<string>(Font.GetOSInstalledFontNames());
        foreach (var family in koreanFontFamilies)
        {
            if (!installed.Contains(family)) continue;
            var font = Font.CreateDynamicFontFromOSFont(family, 32);
            if (font == null) continue;
            foreach (var t in plain) t.font = font;
            return;
        }
        Debug.LogWarning("한글 글꼴을 찾지 못했어요. 글자가 안 보일 수 있어요.");
    }
}
