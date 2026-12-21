using UnityEngine;

// 플레이어 그림 넘기기 (대기 · 달리기 · 공격).
// TopDownPlayer 가 걷는지, GameUIController 가 휘두르는지 보고 알맞은 그림을 차례로 보여 준다.
// 그림은 Inspector 의 각 배열에 순서대로 넣으면 됨 (Tree/Apply Team Art 가 자동으로 채움).
public class PlayerAnimation : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private TopDownPlayer player;
    [SerializeField] private SpriteRenderer body;

    [Header("그림 (순서대로)")]
    [SerializeField] private Sprite[] idle;
    [SerializeField] private Sprite[] run;
    [SerializeField] private Sprite[] attack;

    [Header("속도 (1초에 몇 장)")]
    [SerializeField] private float idleFps = 8f;
    [SerializeField] private float runFps = 12f;
    [Tooltip("Shift 로 달릴 때 달리기 그림을 이만큼 더 빨리")]
    [SerializeField] private float sprintSpeedUp = 1.4f;
    [SerializeField] private float attackFps = 24f;

    private GameUIController ui;
    private Sprite[] current;
    private float timer;
    private int frame;
    private bool attacking;

    private void Start()
    {
        if (player == null) player = GetComponent<TopDownPlayer>();
        if (player != null) ui = player.ui;
        if (ui != null) ui.SwingStarted += OnSwingStarted;
    }

    private void OnDestroy()
    {
        if (ui != null) ui.SwingStarted -= OnSwingStarted;
    }

    // 휘두르기 시작하면 공격 그림을 처음부터
    private void OnSwingStarted()
    {
        if (attack == null || attack.Length == 0) return;
        attacking = true;
        Play(attack);
    }

    private void Update()
    {
        if (body == null) return;

        float fps;
        if (attacking)
        {
            fps = attackFps;
        }
        else if (player != null && player.IsMoving)
        {
            Play(run);
            fps = player.IsRunning ? runFps * sprintSpeedUp : runFps;
        }
        else
        {
            Play(idle);
            fps = idleFps;
        }
        if (current == null || current.Length == 0) return;

        timer += Time.deltaTime;
        float frameTime = 1f / Mathf.Max(1f, fps);
        while (timer >= frameTime)
        {
            timer -= frameTime;
            frame++;
            if (frame >= current.Length)
            {
                if (attacking)
                {
                    // 공격이 끝나면 대기로
                    attacking = false;
                    Play(idle);
                    break;
                }
                frame = 0;
            }
        }
        if (current != null && current.Length > 0) body.sprite = current[Mathf.Min(frame, current.Length - 1)];
    }

    // 다른 동작으로 바뀔 때만 처음부터
    private void Play(Sprite[] sprites)
    {
        if (sprites == current) return;
        current = sprites;
        frame = 0;
        timer = 0f;
    }
}
