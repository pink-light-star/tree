using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 게임 전체 상태: 나무 종류 데이터, 코인, 시세, HUD.
// 씬에 이 컴포넌트 하나만 있으면 Play 시 월드를 코드로 만든다.
public class GameManager : MonoBehaviour
{
    public static GameManager I { get; private set; }

    public List<TreeSpecies> species = new List<TreeSpecies>
    {
        new TreeSpecies { displayName = "참나무",   fruitName = "도토리",   growTime = 40f, produceInterval = 12f, waterUse = 0.015f, basePrice = 6,  placeholderColor = new Color(0.45f, 0.6f, 0.3f) },
        new TreeSpecies { displayName = "소나무",   fruitName = "솔방울",   growTime = 50f, produceInterval = 15f, waterUse = 0.008f, basePrice = 8,  placeholderColor = new Color(0.2f, 0.45f, 0.35f) },
        new TreeSpecies { displayName = "단풍나무", fruitName = "단풍씨앗", growTime = 35f, produceInterval = 10f, waterUse = 0.02f,  basePrice = 9,  placeholderColor = new Color(0.8f, 0.4f, 0.25f) },
        new TreeSpecies { displayName = "사과나무", fruitName = "사과",     growTime = 30f, produceInterval = 8f,  waterUse = 0.03f,  basePrice = 12, placeholderColor = new Color(0.75f, 0.3f, 0.35f) },
    };

    [Tooltip("켜면 그림이 없는 곳에 임시 도형과 글자(라벨, HUD)를 보여준다")]
    public bool showPlaceholders = false;

    public int coins = 0;
    [Tooltip("판매할 때마다 떨어지는 시세 비율")]
    public float priceDropPerSale = 0.05f;
    [Tooltip("초당 시세 회복량")]
    public float priceRecoverPerSecond = 0.01f;
    public float minPriceMultiplier = 0.3f;

    [HideInInspector] public float[] priceMult;
    [HideInInspector] public Player player;
    [HideInInspector] public List<Plot> plots = new List<Plot>();

    [Tooltip("자동 저장 간격(초)")]
    public float autosaveInterval = 30f;
    float autosaveTimer;

    public string ToastText { get; private set; }
    public float ToastUntil { get; private set; }

    void Awake()
    {
        I = this;
        Shapes.ShowPlaceholders = showPlaceholders;
        Physics2D.gravity = Vector2.zero;
        Physics2D.IgnoreLayerCollision(Shapes.PlayerLayer, Shapes.ItemLayer, true);
        priceMult = new float[species.Count];
        for (int i = 0; i < priceMult.Length; i++) priceMult[i] = 1f;
        WorldBuilder.Build(this);
        gameObject.AddComponent<Hud>();
        if (SaveSystem.Load(this)) Toast("저장된 게임을 불러왔어요");
    }

    void OnApplicationQuit() { if (enabled) SaveSystem.Save(this); }

    void OnApplicationPause(bool paused) { if (paused && enabled) SaveSystem.Save(this); }

    void Update()
    {
        for (int i = 0; i < priceMult.Length; i++)
            priceMult[i] = Mathf.Min(1f, priceMult[i] + priceRecoverPerSecond * Time.deltaTime);

        autosaveTimer += Time.deltaTime;
        if (autosaveTimer >= autosaveInterval)
        {
            autosaveTimer = 0f;
            SaveSystem.Save(this);
        }

        if (Controls.Pressed(Key.F5)) { SaveSystem.Save(this); Toast("저장했어요"); }
        if (Controls.Pressed(Key.F9))
        {
            // 처음부터 다시 시작
            SaveSystem.Delete();
            enabled = false; // 다시 로드되기 전에 OnApplicationQuit 저장이 덮어쓰지 않도록
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
    }

    public int PriceOf(int s) => Mathf.Max(1, Mathf.RoundToInt(species[s].basePrice * priceMult[s]));

    public void Sell(int s)
    {
        int price = PriceOf(s);
        coins += price;
        priceMult[s] = Mathf.Max(minPriceMultiplier, priceMult[s] - priceDropPerSale);
        Toast($"{species[s].fruitName} 판매 +{price}");
    }

    public void Toast(string msg)
    {
        ToastText = msg;
        ToastUntil = Time.time + 2f;
    }
}
