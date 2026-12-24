using UnityEngine;

// 플레이어가 큰 나무 뒤로 들어가면 잎을 비치게 해서 플레이어가 보이게 함.
// 나무에 붙어 있음 (Tree > Apply Team Art 가 붙임)
public class TreeSeeThrough : MonoBehaviour
{
    [SerializeField] private FarmTree tree;
    [Tooltip("비칠 때의 진하기 (1 = 안 비침)")]
    [Range(0f, 1f)]
    [SerializeField] private float fadedAlpha = 0.5f;
    [Tooltip("나무가 가리는 범위: 가운데에서 좌우로, 밑동에서 위로 (칸)")]
    [SerializeField] private Vector2 cover = new Vector2(2f, 3.6f);
    [Tooltip("흐려지는 빠르기 (1초에 얼마나)")]
    [SerializeField] private float fadeSpeed = 4f;

    private Transform player;
    private float alpha = 1f;

    private void Start()
    {
        if (tree == null) tree = GetComponent<FarmTree>();
        TopDownPlayer found = FindAnyObjectByType<TopDownPlayer>();
        if (found != null) player = found.transform;
    }

    // WanderMob 이 Update 에서 색을 정한 뒤에 진하기만 바꿈
    private void LateUpdate()
    {
        if (player == null || tree == null) return;
        // 쓰러지고 다시 자라는 동안의 색은 FarmTree 가 정함
        if (tree.Felled)
        {
            if (alpha < 1f) SetAlpha(1f);
            alpha = 1f;
            return;
        }
        Vector2 offset = player.position - transform.position;
        bool hidden = offset.y > 0f && offset.y < cover.y && Mathf.Abs(offset.x) < cover.x;
        alpha = Mathf.MoveTowards(alpha, hidden ? fadedAlpha : 1f, fadeSpeed * Time.deltaTime);
        SetAlpha(alpha);
    }

    private void SetAlpha(float value)
    {
        Color color = tree.crown.color;
        color.a = value;
        tree.crown.color = color;
    }
}
