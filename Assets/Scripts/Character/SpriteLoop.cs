using UnityEngine;

// 그림 여러 장을 계속 돌려 보여 주기 (상점 상인처럼 서서 숨 쉬는 캐릭터).
// Frames 에 순서대로 넣으면 됨. Ping Pong 이 켜져 있으면 끝까지 갔다가 거꾸로 돌아옴.
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteLoop : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [Tooltip("1초에 몇 장")]
    [SerializeField] private float fps = 10f;
    [SerializeField] private bool pingPong = true;

    private SpriteRenderer look;
    private float timer;

    private void Awake()
    {
        look = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;
        timer += Time.deltaTime * fps;
        int step = Mathf.FloorToInt(timer);
        int index;
        if (pingPong && frames.Length > 1)
        {
            int cycle = (frames.Length - 1) * 2;
            step %= cycle;
            index = step < frames.Length ? step : cycle - step;
        }
        else
        {
            index = step % frames.Length;
        }
        look.sprite = frames[index];
    }
}
