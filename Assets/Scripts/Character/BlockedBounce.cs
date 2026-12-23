using UnityEngine;

// 무기 단계가 나무보다 낮아서 데미지가 안 들어갔을 때: 부딪힌 자리에서 "쾅" 터지고 플레이어가 뒤로 튕겨 나감.
// 플레이어에 붙어 있음 (Tree > Apply Team Art 가 붙이고 그림을 채움). 그림은 Tools/bang_fx.lua 가 만든 bang_N.png
public class BlockedBounce : MonoBehaviour
{
    [SerializeField] private TopDownPlayer player;

    [Header("튕겨 나가기")]
    [Tooltip("뒤로 밀려나는 거리 (칸)")]
    [SerializeField] private float distance = 1f;
    [Tooltip("밀려나는 데 걸리는 시간 (초)")]
    [SerializeField] private float seconds = 0.2f;

    [Header("쾅 이펙트")]
    [SerializeField] private Sprite[] frames;
    [Tooltip("1초에 몇 장")]
    [SerializeField] private float fps = 16f;
    [Tooltip("플레이어(0)와 나무(1) 사이 어디에서 터질지")]
    [Range(0f, 1f)]
    [SerializeField] private float between = 0.55f;
    [Tooltip("발밑에서 얼마나 위에서 터질지 (칸)")]
    [SerializeField] private float height = 0.8f;

    private SpriteRenderer bang;
    private float timer = -1f;   // 0 보다 작으면 안 나오는 중

    private void Awake()
    {
        if (player == null) player = GetComponent<TopDownPlayer>();
        GameObject go = new GameObject("BangEffect");   // 플레이어가 밀려나도 부딪힌 자리에 남게 따로 둠
        bang = go.AddComponent<SpriteRenderer>();
        bang.sortingOrder = 600;   // 나무와 플레이어보다 앞
        bang.enabled = false;
    }

    private void Start() { if (player.ui != null) player.ui.WeaponBroke += OnBroke; }
    private void OnDestroy() { if (player != null && player.ui != null) player.ui.WeaponBroke -= OnBroke; }

    // 무기가 부서질 때도 손 앞에서 쾅
    private void OnBroke(int weapon) { Bang((Vector2)player.transform.position + player.Facing * 0.5f); }

    private void OnEnable() { FarmTree.AnyStrike += OnStrike; }
    private void OnDisable() { FarmTree.AnyStrike -= OnStrike; }

    private void OnStrike(FarmTree tree, FarmTree.StrikeResult result, bool oneShot)
    {
        if (result != FarmTree.StrikeResult.Blocked) return;
        if (player.ui != null) player.ui.StopLoop();   // 전기톱은 튕기면 꺼짐
        // 튕긴 나무의 반대쪽으로 (옆 · 위 · 아래 중 하나)
        Vector2 away = player.transform.position - tree.transform.position;
        if (Mathf.Abs(away.x) > Mathf.Abs(away.y)) away = new Vector2(Mathf.Sign(away.x), 0f);
        else away = new Vector2(0f, Mathf.Sign(away.y));
        player.Knock(away, distance, seconds);

        Bang(Vector2.Lerp(player.transform.position, tree.transform.position, between));
    }

    private void Bang(Vector2 spot)
    {
        bang.transform.position = spot + new Vector2(0f, height);
        timer = 0f;
        ShowFrame();
    }

    private void Update()
    {
        if (timer < 0f) return;
        timer += Time.deltaTime;
        ShowFrame();
    }

    private void ShowFrame()
    {
        int index = Mathf.FloorToInt(timer * fps);
        bool showing = frames != null && index < frames.Length;
        bang.enabled = showing;
        if (showing) bang.sprite = frames[index];
        else timer = -1f;
    }
}
