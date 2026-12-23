using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 상점에서 파는 물건 하나
[System.Serializable]
public class ShopItem
{
    public string displayName = "물건";
    public Sprite icon;
    [Min(0)] public int price = 10;
    [Tooltip("물건을 고르면 상인이 하는 말 (비우면 기본 말)")]
    [TextArea] public string merchantLine = "";
    [Tooltip("사면 생기는 무기: GameUIController > Weapons 에서 몇 번째인지 (1부터). 0 = 무기가 아님")]
    [Min(0)] public int weapon;
}

// 상점 창 (레거시 UI) + 상인 대사 창.
// 화면 부품은 메뉴 Tree > Build Legacy UI 가 만들고 아래 칸들을 채운다.
// 여는 법: 상인 앞에서 F (ShopNpc) 또는 다른 스크립트에서 Open(). 닫기: X 버튼 / Esc.
// 칸을 누르면 고르고(노란 테두리), 고른 칸을 한 번 더 누르면 산다.
// 상인 대사는 한 글자씩 나온다. 대사 창을 누르면 바로 끝까지 보인다.
public class ShopUI : MonoBehaviour
{
    [Header("연결")]
    public GameUIController game;

    [Header("파는 물건 (칸 수만큼, 남는 칸은 잠긴 그림)")]
    public ShopItem[] items = new ShopItem[0];

    [Header("상인 대사")]
    public string merchantName = "상인";
    [TextArea] public string greeting = "어서 와! 천천히 둘러봐.";
    [Tooltip("{0} = 물건 이름, {1} = 가격, {2} = 무기 공격력, {3} = 공격 속도")]
    [TextArea] public string selectWeaponLine = "{0}? 공격력 {2}, 속도 {3}. {1}코인이야. 한 번 더 누르면 줄게.";
    [Tooltip("무기가 아닌 물건. {0} = 물건 이름, {1} = 가격")]
    [TextArea] public string selectLine = "{0}? {1}코인이야. 한 번 더 누르면 줄게.";
    [Tooltip("{0} = 물건 이름")]
    [TextArea] public string boughtLine = "고마워! {0}, 잘 써.";
    [Tooltip("{0} = 모자란 코인")]
    [TextArea] public string poorLine = "음… 코인이 {0}개 모자라.";
    [Tooltip("{0} = 물건 이름")]
    [TextArea] public string ownedLine = "{0}? 그건 벌써 갖고 있잖아.";
    [Tooltip("물건이 없는 잠긴 칸을 눌렀을 때")]
    [TextArea] public string lockedLine = "거긴 아직 잠겨 있어.";
    [TextArea] public string bagFullLine = "가방에 빈 칸이 없어!";
    [TextArea] public string goodbyeLine = "또 와!";
    [Tooltip("1초에 나오는 글자 수")]
    public float charsPerSecond = 28f;

    [Header("화면 부품 (Tree > Build Legacy UI 메뉴가 채움)")]
    public GameObject window;
    public Button closeButton;
    [Tooltip("물건 칸 (Button, 자식 Icon 이 물건 그림)")]
    public Image[] slots;
    [Tooltip("물건이 있는 칸 그림 / 물건이 없는 잠긴 칸 그림")]
    public Sprite openSlot;
    public Sprite lockedSlot;
    public Text[] priceLabels;
    public RectTransform selection;
    public Text speakerLabel;
    public Text dialogueLabel;
    public Button dialogueButton;

    // 물건을 샀을 때 (코인은 이미 빠진 뒤). 인벤토리에 넣는 쪽이 받으면 된다.
    public event System.Action<ShopItem> Bought;

    public bool IsOpen => window != null && window.activeSelf;
    public int Selected => selected;
    public bool IsTyping => typing != null;
    // 닫힌 프레임 (같은 프레임의 Esc 로 설정 창이 열리지 않게)
    public int ClosedFrame { get; private set; } = -1;

    int selected = -1;
    Coroutine typing;
    string fullLine = "";
    bool bound;

    void Start() { Bind(); }

    public void Bind()
    {
        if (bound) return;
        if (window == null || slots == null || dialogueLabel == null)
        {
            Debug.LogError("ShopUI: 화면 부품이 비어 있어요. 메뉴 Tree > Build Legacy UI 를 눌러 주세요.", this);
            enabled = false;
            return;
        }
        bound = true;
        if (game == null) game = GetComponentInParent<GameUIController>();

        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            var b = slots[i] != null ? slots[i].GetComponent<Button>() : null;
            if (b != null) b.onClick.AddListener(() => ClickSlot(index));
        }
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (dialogueButton != null) dialogueButton.onClick.AddListener(SkipTyping);
        if (speakerLabel != null) speakerLabel.text = merchantName;

        RefreshSlots();
        window.SetActive(false);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !bound) return;
        if (IsOpen && kb.escapeKey.wasPressedThisFrame) Close();
    }

    // ---- 열고 닫기 ----
    public void Open()
    {
        if (!bound) Bind();
        if (!bound) return;
        window.SetActive(true);
        transform.SetAsLastSibling();
        RefreshSlots();   // 할인 기술이 바뀌었을 수 있음
        Select(-1);
        Say(greeting);
    }

    public void Close()
    {
        if (!IsOpen) return;
        StopTyping();
        window.SetActive(false);
        ClosedFrame = Time.frameCount;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    // ---- 고르고 사기 ----
    public void ClickSlot(int i)
    {
        if (!bound || i < 0 || i >= slots.Length) return;
        if (i >= items.Length || items[i] == null)
        {
            Select(-1);
            Say(lockedLine);
            return;
        }
        if (selected == i) Buy(i);
        else
        {
            Select(i);
            var it = items[i];
            if (IsOwned(it)) Say(string.Format(ownedLine, it.displayName));
            else if (string.IsNullOrEmpty(it.merchantLine) && it.weapon > 0 && game != null) Say(string.Format(selectWeaponLine, it.displayName, PriceOf(it), game.AttackOf(it.weapon - 1), SpeedName(game.AttackSecondsOf(it.weapon - 1))));
            else Say(string.IsNullOrEmpty(it.merchantLine) ? string.Format(selectLine, it.displayName, PriceOf(it)) : it.merchantLine);
        }
    }

    // 기술의 상점 할인이 붙은 값 (최대 90% 할인)
    public static int PriceOf(ShopItem it)
    {
        float off = Mathf.Clamp(SkillTree.Bonus(SkillStat.ShopDiscount), 0f, 90f);
        return Mathf.RoundToInt(it.price * (1f - off / 100f));
    }

    // 공격 시간(초) → 상인이 말하는 빠르기
    public static string SpeedName(float seconds)
    {
        if (seconds <= 0.32f) return "아주 빠름";
        if (seconds <= 0.6f) return "빠름";
        if (seconds <= 1f) return "보통";
        return "느림";
    }

    // 이미 갖고 있는 무기인지
    bool IsOwned(ShopItem it)
    {
        return it.weapon > 0 && game != null && game.HasWeapon(it.weapon - 1);
    }

    public bool Buy(int i)
    {
        if (!bound || i < 0 || i >= items.Length || items[i] == null) return false;
        var it = items[i];
        if (IsOwned(it)) { Say(string.Format(ownedLine, it.displayName)); return false; }
        int price = PriceOf(it);
        int coins = game != null ? game.Coins : 0;
        if (coins < price)
        {
            Say(string.Format(poorLine, price - coins));
            return false;
        }
        if (it.weapon > 0 && game != null && !game.GiveWeapon(it.weapon - 1)) { Say(bagFullLine); return false; }
        if (game != null) game.AddCoins(-price);
        RefreshSlots();
        Say(string.Format(boughtLine, it.displayName));
        Bought?.Invoke(it);
        return true;
    }

    void Select(int i)
    {
        selected = i;
        if (selection == null) return;
        bool on = i >= 0 && i < slots.Length && slots[i] != null;
        selection.gameObject.SetActive(on);
        if (on) selection.anchoredPosition = slots[i].rectTransform.anchoredPosition + new Vector2(-8, 8);
    }

    void RefreshSlots()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            var it = i < items.Length ? items[i] : null;
            var icon = slots[i] != null ? slots[i].transform.Find("Icon")?.GetComponent<Image>() : null;
            if (icon != null)
            {
                icon.enabled = it != null && it.icon != null;
                if (icon.enabled)
                {
                    icon.sprite = it.icon;
                    icon.preserveAspect = true;
                }
            }
            Sprite back = it != null ? openSlot : lockedSlot;
            if (slots[i] != null && back != null) slots[i].sprite = back;
            // 잠긴 칸은 가격표를 숨김 (글자의 부모가 가격표)
            if (priceLabels != null && i < priceLabels.Length && priceLabels[i] != null)
                priceLabels[i].transform.parent.gameObject.SetActive(it != null);
            if (priceLabels != null && i < priceLabels.Length && priceLabels[i] != null)
                priceLabels[i].text = it == null ? "" : IsOwned(it) ? "보유" : PriceOf(it).ToString();
        }
    }

    // ---- 상인 대사 (한 글자씩) ----
    public void Say(string line)
    {
        StopTyping();
        fullLine = line ?? "";
        if (!isActiveAndEnabled || charsPerSecond <= 0f)
        {
            dialogueLabel.text = fullLine;
            return;
        }
        typing = StartCoroutine(TypeLine());
    }

    IEnumerator TypeLine()
    {
        dialogueLabel.text = "";
        float t = 0f;
        int shown = 0;
        while (shown < fullLine.Length)
        {
            t += Time.unscaledDeltaTime * charsPerSecond;
            int next = Mathf.Min(fullLine.Length, Mathf.FloorToInt(t));
            if (next != shown)
            {
                shown = next;
                dialogueLabel.text = fullLine.Substring(0, shown);
            }
            yield return null;
        }
        typing = null;
    }

    // 대사 창 클릭: 나오는 중이면 바로 끝까지
    public void SkipTyping()
    {
        if (typing == null) return;
        StopTyping();
        dialogueLabel.text = fullLine;
    }

    void StopTyping()
    {
        if (typing != null) StopCoroutine(typing);
        typing = null;
    }
}
