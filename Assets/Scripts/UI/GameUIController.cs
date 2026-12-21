using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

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
    public SpriteAnim anim;
    [Tooltip("전기톱처럼 장착하면 계속 움직이는 무기")]
    public bool loopIdle;
    [Tooltip("체크하면 손에 들 때 무기 그림을 좌우반전 (무기 그림이 다른 무기와 반대 방향일 때)")]
    public bool flipHorizontal;
}

// UI Toolkit 게임 화면 (GameUI.uxml).
// Tab/I: 인벤토리 창 · 무기 클릭: 장착(자리 바꿈) · 장비 칸 클릭: 해제
// Space(2D 화면) / 마우스 클릭(3D 화면): 휘두르기 → 베기 이펙트 · Esc/설정 버튼: 설정 창
// 3D 화면에서는 SwingLanded 를 받는 쪽(FirstPersonPlayer)이 나무에 맞았는지 정하고 AddTree() 를 부른다.
// 받는 쪽이 없으면(2D 테스트 화면) 휘두를 때마다 나무 수 +1.
[RequireComponent(typeof(UIDocument))]
public class GameUIController : MonoBehaviour
{
    public List<WeaponEntry> weapons = new List<WeaponEntry>();
    public SpriteAnim slash;

    [Header("크기 (픽셀아트가 안 뭉개지게 정수 배율)")]
    public int iconScaleMax = 2;
    public int characterScale = 3;
    public int handScale = 6;

    [Header("3D 화면 설정")]
    [Tooltip("켜면 Space 로 휘두름 (2D 화면). 3D 화면에서는 Space 가 점프라서 끔")]
    public bool spaceToSwing = true;
    [Tooltip("3D 화면 조준점·손에 든 무기 보이기")]
    public bool firstPersonView = false;
    [Tooltip("비어 있지 않으면 아래 안내 문구를 이걸로 바꿈")]
    public string hintText = "";
    [Tooltip("시작할 때 장착할 무기 번호 (-1 = 없음)")]
    public int startEquipped = -1;

    [Header("휘두르기 속도 (공속)")]
    [Tooltip("무기를 한 번 휘두르는 시간(초). 0 = aseprite 에 그린 프레임 시간 그대로. 공격 모션 길이와 맞추려면 그 길이를 넣음")]
    public float swingDuration = 0f;
    [Tooltip("베기 이펙트가 재생되는 시간(초). 0 = aseprite 에 그린 프레임 시간 그대로. 클수록 느리게 보임")]
    public float slashDuration = 0f;
    [Tooltip("휘두르기를 시작하고 이 시간(초)이 지난 뒤에 베기 이펙트를 시작. 이펙트가 무기가 내리치는 순간에 나오게 하려면 (휘두르는 시간 - 이펙트 시간)")]
    public float slashDelay = 0f;

    [Header("전기톱처럼 켜고 끄는 무기 (Loop Idle)")]
    [Tooltip("무기 이름(Display Name)에 이 글자가 들어 있으면 Loop Idle 체크와 상관없이 켜고 끄는 무기로 취급. 대소문자 무시")]
    public string[] loopWeaponKeywords = { "chainsaw", "전기톱" };
    [Tooltip("켜져 있는 동안 이 간격(초)마다 한 번씩 베기 판정. 0 = 판정 없음")]
    public float loopHitInterval = 0.5f;

    // 무기가 내려찍는 순간 (애니메이션 끝 / 전기톱은 바로)
    public event System.Action SwingLanded;

    [Header("한글 글꼴 (컴퓨터에 깔린 글꼴에서 찾음)")]
    public string[] koreanFontFamilies = { "Apple SD Gothic Neo", "Malgun Gothic", "Noto Sans KR", "Noto Sans CJK KR" };

    public int TreeCount { get; private set; }
    public int Coins { get; private set; }
    public int Equipped => equipped;
    public bool IsSwinging => swinging;
    // 전기톱처럼 켜고 끄는 무기: 지금 장착 중인지 / 켜져 있는지
    public bool IsLoopWeapon => equipped >= 0 && IsLoop(weapons[equipped]);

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
    public bool IsLoopOn => loopOn;
    public bool EquippedFlip => equipped >= 0 && weapons[equipped].flipHorizontal;
    // 무기 이름 + 그림 파일 이름 (예: "대형 도끼 greataxe"). Display Name 이 달라도 파일 이름으로 알아볼 수 있게
    public string EquippedName
    {
        get
        {
            if (equipped < 0) return "";
            var w = weapons[equipped];
            string tex = "";
            if (w.anim != null && w.anim.frames != null && w.anim.frames.Length > 0 && w.anim.frames[0] != null && w.anim.frames[0].texture != null)
                tex = w.anim.frames[0].texture.name;
            return w.displayName + " " + tex;
        }
    }

    // 화면 좌표(마우스)가 UI 버튼 위인지 (버튼 누를 때 게임 속에서 휘두르지 않게)
    public bool IsPointerOverButton(Vector2 screenPos)
    {
        if (root == null || root.panel == null) return false;
        var p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screenPos.x, Screen.height - screenPos.y));
        var e = root.panel.Pick(p);
        // 버튼, 장비 칸, 인벤토리·설정 창 위를 누른 것은 게임 속 휘두르기로 치지 않음
        // (장비 칸을 눌러 무기를 해제할 때 공격 모션이 실행되던 문제)
        for (var v = e; v != null; v = v.parent)
            if (v is Button || v == equipWeapon || v == inventoryWindow || v == settingsWindow) return true;
        return false;
    }
    // 지금 보여 줄 무기/이펙트 프레임 (게임 화면 속 캐릭터가 손에 들 때 씀)
    public Sprite CurrentWeaponSprite
    {
        get
        {
            if (equipped < 0) return null;
            var a = weapons[equipped] != null ? weapons[equipped].anim : null;
            if (!HasAnim(a)) return null;
            return a.frames[Mathf.Clamp(weaponFrameIndex, 0, a.frames.Length - 1)];
        }
    }

    // 프레임이 있고, 프레임마다 시간이 들어 있는 애니메이션인지
    static bool HasAnim(SpriteAnim a) =>
        a != null && a.frames != null && a.frames.Length > 0 && a.durations != null && a.durations.Length >= a.frames.Length;
    public Sprite CurrentSlashSprite => slashFrameIndex >= 0 && slash != null && slash.frames.Length > 0 ? slash.frames[slashFrameIndex] : null;
    public bool InventoryOpen => inventoryWindow != null && inventoryWindow.style.display != DisplayStyle.None;
    public bool SettingsOpen => settingsWindow != null && settingsWindow.style.display != DisplayStyle.None;
    public bool AnyWindowOpen => InventoryOpen || SettingsOpen;

    VisualElement root, inventoryWindow, settingsWindow, weaponFrame, slashFrame, equipWeapon, equipIcon, hand, handFrame, handSlash;
    Label treeLabel, coinLabel;
    readonly List<VisualElement> slotIcons = new List<VisualElement>();

    int[] slots;
    int equipped = -1;
    int weaponFrameIndex;
    float weaponTimer;
    bool swinging;
    int slashFrameIndex = -1;
    float slashTimer;
    bool loopOn;            // 전기톱: 켜져 있는지 (누를 때마다 켜기/끄기)
    float loopHitTimer;
    bool slashPending;      // 이펙트 시작을 기다리는 중 (slashDelay)
    float slashDelayTimer;
    bool bound;

    void StartSlash()
    {
        if (slashDelay > 0f)
        {
            slashPending = true;
            slashDelayTimer = slashDelay;
            slashFrameIndex = -1;
        }
        else
        {
            slashPending = false;
            slashFrameIndex = 0;
            slashTimer = 0f;
        }
    }

    static float Total(float[] d)
    {
        float t = 0f;
        if (d != null) foreach (var x in d) t += x;
        return t;
    }

    // 목표 시간에 맞추려면 시간을 몇 배로 흘려야 하는지 (0 이하면 그린 그대로 = 1배)
    static float SpeedFor(SpriteAnim a, float targetSeconds)
    {
        if (a == null || targetSeconds <= 0f) return 1f;
        float total = Total(a.durations);
        return total > 0f ? total / targetSeconds : 1f;
    }

    void Start() { Bind(); }

    public void Bind()
    {
        if (bound) return;
        bound = true;

        root = GetComponent<UIDocument>().rootVisualElement;
        ApplyKoreanFont();

        inventoryWindow = root.Q("inventory-window");
        settingsWindow = root.Q("settings-window");
        weaponFrame = root.Q("weapon-frame");
        slashFrame = root.Q("slash-frame");
        equipWeapon = root.Q("equip-weapon");
        equipIcon = equipWeapon.Q(className: "slot-icon");
        hand = root.Q("hand");
        handFrame = root.Q("hand-frame");
        handSlash = root.Q("hand-slash");
        root.Q("crosshair").style.display = firstPersonView ? DisplayStyle.Flex : DisplayStyle.None;
        if (!string.IsNullOrEmpty(hintText)) root.Q<Label>("hint").text = hintText;
        treeLabel = root.Q<Label>("tree-count");
        coinLabel = root.Q<Label>("coin-count");

        var grid = root.Q("inventory-grid");
        int i = 0;
        foreach (var slot in grid.Children())
        {
            int index = i++;
            slotIcons.Add(slot.Q(className: "slot-icon"));
            slot.RegisterCallback<ClickEvent>(_ => ClickSlot(index));
        }
        equipWeapon.RegisterCallback<ClickEvent>(_ => Unequip());
        root.Q<Button>("settings-button").clicked += () => SetOpen(settingsWindow, true);
        root.Q<Button>("settings-close").clicked += () => SetOpen(settingsWindow, false);

        slots = new int[slotIcons.Count];
        for (int s = 0; s < slots.Length; s++) slots[s] = s < weapons.Count ? s : -1;
        if (startEquipped >= 0 && startEquipped < weapons.Count) ClickSlot(startEquipped);

        SetOpen(inventoryWindow, false);
        SetOpen(settingsWindow, false);
        Refresh();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame) ToggleInventory();
            // Esc 로 설정 창을 여는 기능은 없앰 (설정 버튼으로만 엶). 이미 열려 있을 때 Esc 로 닫는 것만 남겨 둠
            if (kb.escapeKey.wasPressedThisFrame && settingsWindow.style.display != DisplayStyle.None) SetOpen(settingsWindow, false);
            if (spaceToSwing && kb.spaceKey.wasPressedThisFrame) Swing();
        }
        Animate(Time.deltaTime);
    }

    public void ToggleInventory() => SetOpen(inventoryWindow, !InventoryOpen);

    static void SetOpen(VisualElement e, bool open) => e.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;

    // ---- 장착 ----
    public void ClickSlot(int i)
    {
        int w = slots[i];
        if (w < 0) return;
        slots[i] = equipped;   // 장착 중이던 무기는 이 칸으로 (없으면 빈 칸)
        equipped = w;
        swinging = false;
        loopOn = false;
        slashPending = false;
        weaponFrameIndex = 0;
        weaponTimer = 0f;
        Refresh();
    }

    public void Unequip()
    {
        if (equipped < 0) return;
        int empty = System.Array.IndexOf(slots, -1);
        if (empty < 0) return;   // 인벤토리가 꽉 참
        slots[empty] = equipped;
        equipped = -1;
        swinging = false;
        loopOn = false;
        slashPending = false;
        Refresh();
    }

    // ---- 휘두르기 ----
    public void Swing()
    {
        if (equipped < 0) return;
        if (IsLoop(weapons[equipped]))   // 전기톱: 휘두르지 않고 누를 때마다 켜기/끄기 (이펙트 없음)
        {
            loopOn = !loopOn;
            weaponFrameIndex = 0;
            weaponTimer = 0f;
            loopHitTimer = 0f;
            return;
        }
        if (!HasAnim(weapons[equipped].anim)) return;   // 그림이 없는 무기는 휘두를 수 없음
        if (swinging) return;   // 휘두르는 중에는 이펙트도 다시 시작하지 않음
        StartSlash();   // 베기 이펙트
        swinging = true;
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
        treeLabel.text = TreeCount.ToString();
    }

    // ---- 애니메이션 ----
    void Animate(float dt)
    {
        if (!bound) return;

        // 화면 요소가 하나라도 비어 있으면(UXML 에 없거나 UI 가 다시 만들어진 경우) 다시 찾고,
        // 그래도 없으면 빈 요소로 대신해서 NullReferenceException 으로 휘두르기 애니메이션이 멈추지 않게 함
        if (root != null)
        {
            if (weaponFrame == null) weaponFrame = root.Q("weapon-frame") ?? new VisualElement();
            if (slashFrame == null) slashFrame = root.Q("slash-frame") ?? new VisualElement();
            if (hand == null) hand = root.Q("hand") ?? new VisualElement();
            if (handFrame == null) handFrame = root.Q("hand-frame") ?? new VisualElement();
            if (handSlash == null) handSlash = root.Q("hand-slash") ?? new VisualElement();
        }

        // 전기톱이 켜져 있는 동안은 일정 간격으로 벰
        if (loopOn && equipped >= 0 && IsLoop(weapons[equipped]) && loopHitInterval > 0f && dt > 0f)
        {
            loopHitTimer += dt;
            if (loopHitTimer >= loopHitInterval)
            {
                loopHitTimer -= loopHitInterval;
                Land();
            }
        }
        if (slashPending)
        {
            slashDelayTimer -= dt;
            if (slashDelayTimer <= 0f)
            {
                slashPending = false;
                slashFrameIndex = 0;
                slashTimer = 0f;
            }
        }

        hand.style.display = firstPersonView && equipped >= 0 ? DisplayStyle.Flex : DisplayStyle.None;
        if (equipped < 0)
        {
            weaponFrame.style.display = DisplayStyle.None;
        }
        else
        {
            var w = weapons[equipped];
            var a = w != null ? w.anim : null;
            // 이 무기에 그림(프레임)과 프레임 시간이 제대로 들어 있는지
            bool hasAnim = HasAnim(a);
            if (!hasAnim) swinging = false;   // 그림이 없는 무기는 휘두르는 상태에 갇히지 않게
            weaponFrame.style.display = hasAnim ? DisplayStyle.Flex : DisplayStyle.None;
            if (hasAnim && (swinging || (IsLoop(w) && loopOn)))
            {
                weaponTimer += dt * (swinging ? SpeedFor(a, swingDuration) : 1f);   // 휘두르는 시간을 swingDuration 에 맞춤
                while (weaponTimer >= a.durations[weaponFrameIndex])
                {
                    weaponTimer -= a.durations[weaponFrameIndex];
                    weaponFrameIndex++;
                    if (weaponFrameIndex >= a.frames.Length)
                    {
                        weaponFrameIndex = 0;
                        if (swinging)
                        {
                            swinging = false;
                            weaponTimer = 0f;
                            Land();
                            break;
                        }
                    }
                }
            }
            if (hasAnim)
            {
                weaponFrameIndex = Mathf.Clamp(weaponFrameIndex, 0, a.frames.Length - 1);
                DrawFrame(weaponFrame, a, weaponFrameIndex, characterScale);
                if (firstPersonView) DrawFrame(handFrame, a, weaponFrameIndex, handScale);
            }
        }

        if (slashFrameIndex < 0 || slash == null || slash.frames.Length == 0)
        {
            slashFrame.style.display = DisplayStyle.None;
            handSlash.style.display = DisplayStyle.None;
        }
        else
        {
            slashTimer += dt * SpeedFor(slash, slashDuration);   // 이펙트 재생 시간을 slashDuration 에 맞춤
            while (slashFrameIndex >= 0 && slashTimer >= slash.durations[slashFrameIndex])
            {
                slashTimer -= slash.durations[slashFrameIndex];
                slashFrameIndex++;
                if (slashFrameIndex >= slash.frames.Length) slashFrameIndex = -1;
            }
            if (slashFrameIndex >= 0)
            {
                slashFrame.style.display = DisplayStyle.Flex;
                DrawFrame(slashFrame, slash, slashFrameIndex, characterScale);
                handSlash.style.display = firstPersonView ? DisplayStyle.Flex : DisplayStyle.None;
                if (firstPersonView) DrawFrame(handSlash, slash, slashFrameIndex, handScale);
            }
            else
            {
                slashFrame.style.display = DisplayStyle.None;
                handSlash.style.display = DisplayStyle.None;
            }
        }
    }

    // 잘린 프레임을 aseprite 캔버스 원래 위치에 그린다.
    // Aseprite Importer 기본값: 피벗 = 캔버스 아래 가운데.
    static void DrawFrame(VisualElement e, SpriteAnim a, int index, int scale)
    {
        var s = a.frames[index];
        var r = s.rect;
        e.style.backgroundImage = new StyleBackground(s);
        e.style.width = r.width * scale;
        e.style.height = r.height * scale;
        e.style.left = (a.canvasSize / 2f - s.pivot.x) * scale;
        e.style.top = (a.canvasSize + s.pivot.y - r.height) * scale;
    }

    // ---- 화면 갱신 ----
    void Refresh()
    {
        for (int i = 0; i < slotIcons.Count; i++) SetIcon(slotIcons[i], slots[i]);
        SetIcon(equipIcon, equipped);
        // 비어 있을 때만 칼 모양 칸, 장착하면 보통 칸
        equipWeapon.EnableInClassList("art-slot-sword", equipped < 0);
        equipWeapon.EnableInClassList("art-slot", equipped >= 0);
        treeLabel.text = TreeCount.ToString();
        coinLabel.text = Coins.ToString();
        Animate(0f);
    }

    void SetIcon(VisualElement icon, int w)
    {
        if (w < 0)
        {
            icon.style.display = DisplayStyle.None;
            return;
        }
        var s = weapons[w].anim.frames[0];
        float size = Mathf.Max(s.rect.width, s.rect.height);
        float scale = Mathf.Clamp(Mathf.Floor(60f / size), 1f, iconScaleMax);
        icon.style.display = DisplayStyle.Flex;
        icon.style.backgroundImage = new StyleBackground(s);
        icon.style.width = s.rect.width * scale;
        icon.style.height = s.rect.height * scale;
    }

    // 기본 글꼴에 한글이 없어서, 컴퓨터에 깔린 한글 글꼴로 바꾼다
    void ApplyKoreanFont()
    {
        foreach (var family in koreanFontFamilies)
        {
            FontAsset font = null;
            try { font = FontAsset.CreateFontAsset(family, "Regular"); }
            catch (System.Exception) { }
            if (font == null) continue;
            root.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromSDFFont(font));
            return;
        }
        Debug.LogWarning("한글 글꼴을 찾지 못했어요. 글자가 네모로 보일 수 있어요.");
    }
}
