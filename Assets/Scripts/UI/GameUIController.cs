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
}

// UI Toolkit 게임 화면 (GameUI.uxml).
// Tab/I: 인벤토리 창 · 무기 클릭: 장착(자리 바꿈) · 장비 칸 클릭: 해제
// 아래 퀵슬롯: 인벤토리 앞 8칸을 그대로 보여 줌. 클릭 또는 숫자키 1~8 로 장착, 왼쪽 장착 칸 클릭으로 해제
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

    // 무기가 내려찍는 순간 (애니메이션 끝 / 전기톱은 바로)
    public event System.Action SwingLanded;

    [Header("한글 글꼴 (컴퓨터에 깔린 글꼴에서 찾음)")]
    public string[] koreanFontFamilies = { "Apple SD Gothic Neo", "Malgun Gothic", "Noto Sans KR", "Noto Sans CJK KR" };

    public int TreeCount { get; private set; }
    public int Coins { get; private set; }
    public int Equipped => equipped;
    public bool IsSwinging => swinging;

    // 화면 좌표(마우스)가 UI 버튼 위인지 (버튼 누를 때 게임 속에서 휘두르지 않게)
    public bool IsPointerOverButton(Vector2 screenPos)
    {
        if (root == null || root.panel == null) return false;
        var p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screenPos.x, Screen.height - screenPos.y));
        var e = root.panel.Pick(p);
        return e is Button || (e != null && e.GetFirstAncestorOfType<Button>() != null);
    }
    // 지금 보여 줄 무기/이펙트 프레임 (게임 화면 속 캐릭터가 손에 들 때 씀)
    public Sprite CurrentWeaponSprite => equipped >= 0 ? weapons[equipped].anim.frames[weaponFrameIndex] : null;
    public Sprite CurrentSlashSprite => slashFrameIndex >= 0 && slash != null && slash.frames.Length > 0 ? slash.frames[slashFrameIndex] : null;
    public bool InventoryOpen => inventoryWindow != null && inventoryWindow.style.display != DisplayStyle.None;
    public bool SettingsOpen => settingsWindow != null && settingsWindow.style.display != DisplayStyle.None;
    public bool AnyWindowOpen => InventoryOpen || SettingsOpen;

    VisualElement root, inventoryWindow, settingsWindow, weaponFrame, slashFrame, equipWeapon, equipIcon, hand, handFrame, handSlash;
    Label treeLabel, coinLabel;
    readonly List<VisualElement> slotIcons = new List<VisualElement>();
    readonly List<VisualElement> hotbarIcons = new List<VisualElement>();
    VisualElement hotbarEquip, hotbarEquipIcon;

    int[] slots;
    int equipped = -1;
    int weaponFrameIndex;
    float weaponTimer;
    bool swinging;
    int slashFrameIndex = -1;
    float slashTimer;
    bool bound;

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

        // 퀵슬롯: 인벤토리 칸 0~7 과 같은 내용
        int h = 0;
        foreach (var slot in root.Q("hotbar-slots").Children())
        {
            int index = h++;
            hotbarIcons.Add(slot.Q(className: "slot-icon"));
            slot.RegisterCallback<ClickEvent>(_ => ClickSlot(index));
        }
        hotbarEquip = root.Q("hotbar-equip");
        hotbarEquipIcon = hotbarEquip.Q(className: "slot-icon");
        hotbarEquip.RegisterCallback<ClickEvent>(_ => Unequip());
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
            if (kb.escapeKey.wasPressedThisFrame) SetOpen(settingsWindow, settingsWindow.style.display == DisplayStyle.None);
            if (spaceToSwing && kb.spaceKey.wasPressedThisFrame) Swing();
            if (!AnyWindowOpen)
                for (int k = 0; k < hotbarIcons.Count && k < HotbarKeys.Length; k++)
                    if (kb[HotbarKeys[k]].wasPressedThisFrame) ClickSlot(k);
        }
        Animate(Time.deltaTime);
    }

    static readonly Key[] HotbarKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };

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
        Refresh();
    }

    // ---- 휘두르기 ----
    public void Swing()
    {
        if (equipped < 0) return;
        slashFrameIndex = 0;   // 베기 이펙트
        slashTimer = 0f;
        if (weapons[equipped].loopIdle)   // 전기톱: 이미 돌고 있으니 바로 벤다
        {
            Land();
            return;
        }
        if (swinging) return;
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

    public void AddCoins(int amount)
    {
        Coins = Mathf.Max(0, Coins + amount);
        coinLabel.text = Coins.ToString();
    }

    public void SetSettingsOpen(bool open) => SetOpen(settingsWindow, open);

    // 나무 수·코인 0, 장착 해제, 무기를 처음 칸으로 (UI 실험 씬에서 씀)
    public void ResetState()
    {
        TreeCount = 0;
        Coins = 0;
        equipped = -1;
        swinging = false;
        slashFrameIndex = -1;
        for (int s = 0; s < slots.Length; s++) slots[s] = s < weapons.Count ? s : -1;
        Refresh();
    }

    // ---- 애니메이션 ----
    void Animate(float dt)
    {
        if (!bound) return;

        hand.style.display = firstPersonView && equipped >= 0 ? DisplayStyle.Flex : DisplayStyle.None;
        if (equipped < 0)
        {
            weaponFrame.style.display = DisplayStyle.None;
        }
        else
        {
            var w = weapons[equipped];
            var a = w.anim;
            weaponFrame.style.display = DisplayStyle.Flex;
            if ((swinging || w.loopIdle) && a.frames.Length > 0)
            {
                weaponTimer += dt;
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
            DrawFrame(weaponFrame, a, weaponFrameIndex, characterScale);
            if (firstPersonView) DrawFrame(handFrame, a, weaponFrameIndex, handScale);
        }

        if (slashFrameIndex < 0 || slash == null || slash.frames.Length == 0)
        {
            slashFrame.style.display = DisplayStyle.None;
            handSlash.style.display = DisplayStyle.None;
        }
        else
        {
            slashTimer += dt;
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
        for (int i = 0; i < hotbarIcons.Count && i < slots.Length; i++) SetIcon(hotbarIcons[i], slots[i]);
        SetIcon(hotbarEquipIcon, equipped);
        hotbarEquip.EnableInClassList("art-slot-sword", equipped < 0);
        hotbarEquip.EnableInClassList("art-slot", equipped >= 0);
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
