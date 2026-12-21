using UnityEngine;

// 플레이어 그림 넘기기 (대기 · 달리기 · 공격 · 전기톱 자세).
// TopDownPlayer 가 걷는지, GameUIController 가 휘두르는지 보고 알맞은 그림을 차례로 보여 준다.
// 자세마다 손 위치가 달라서, 손에 든 무기 위치(TopDownPlayer.weaponOffset)도 같이 바꿔 준다.
// 그림은 Inspector 의 각 배열에 순서대로 넣으면 됨 (Tree/Apply Team Art 가 자동으로 채움).
public class PlayerAnimation : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private TopDownPlayer player;
    [SerializeField] private SpriteRenderer body;

    [Header("그림 (순서대로)")]
    [SerializeField] private Sprite[] idle;
    [SerializeField] private Sprite[] run;
    [Tooltip("도끼처럼 휘두르는 무기로 칠 때")]
    [SerializeField] private Sprite[] attack;
    [Tooltip("전기톱을 들고 있을 때 (서 있을 때 계속 반복)")]
    [SerializeField] private Sprite[] chainsaw;
    [Tooltip("달리기 그림이 왼쪽을 보고 그려져 있으면 켜기 (안 켜면 뒤로 걷는 것처럼 보임)")]
    [SerializeField] private bool runFacesLeft = true;
    [Tooltip("공격 그림이 왼쪽을 보고 그려졌으면 켜기 (오른쪽을 볼 때 뒤집어서 앞쪽으로 휘두름)")]
    [SerializeField] private bool attackFacesLeft = true;

    [Header("속도 (1초에 몇 장)")]
    [SerializeField] private float idleFps = 8f;
    [SerializeField] private float runFps = 12f;
    [Tooltip("Shift 로 달릴 때 달리기 그림을 이만큼 더 빨리")]
    [SerializeField] private float sprintSpeedUp = 1.4f;
    [SerializeField] private float attackFps = 24f;
    [Tooltip("공격 그림에서 팔을 내려찍는 프레임 (0부터). 무기가 닿는 순간에 이 프레임이 오도록 속도를 맞춤")]
    [SerializeField] private int attackImpactFrame = 9;
    [SerializeField] private float chainsawFps = 20f;

    [Header("손에 든 무기 위치 (오른쪽을 볼 때, 발밑 기준 칸)")]
    [Tooltip("무기 그림은 기준점이 손잡이보다 1칸쯤 아래라서, 손 높이에서 1칸 뺀 값")]
    [SerializeField] private Vector2 handIdle = new Vector2(0.28f, -0.47f);
    [SerializeField] private Vector2 handRun = new Vector2(0.25f, -0.45f);
    [SerializeField] private Vector2 handAttack = new Vector2(0.3f, -0.4f);
    [SerializeField] private Vector2 handChainsaw = new Vector2(0.41f, -0.41f);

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

    // 휘두르기 시작하면 공격 그림을 처음부터 (전기톱은 SwingStarted 가 안 옴)
    private void OnSwingStarted()
    {
        if (attack == null || attack.Length == 0) return;
        attacking = true;
        Play(attack);
    }

    private bool HoldingChainsaw()
    {
        return ui != null && ui.EquippedLoops && chainsaw != null && chainsaw.Length > 0;
    }

    private void Update()
    {
        if (body == null) return;

        float fps;
        Vector2 hand;
        if (attacking)
        {
            // 무기마다 내려찍는 순간이 달라서 몸 동작 속도를 맞춤 (못 구하면 attackFps)
            float impact = ui != null ? ui.ImpactTime : 0f;
            fps = impact > 0.05f ? attackImpactFrame / impact : attackFps;
            hand = handAttack;
        }
        else if (player != null && player.IsMoving)
        {
            Play(run);
            fps = player.IsRunning ? runFps * sprintSpeedUp : runFps;
            hand = handRun;
        }
        else if (HoldingChainsaw())
        {
            Play(chainsaw);
            fps = chainsawFps;
            hand = handChainsaw;
        }
        else
        {
            Play(idle);
            fps = idleFps;
            hand = handIdle;
        }
        if (player != null) player.weaponOffset = hand;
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

    // 좌우 뒤집기: TopDownPlayer 가 Update 에서 정한 뒤에 덮어씀
    private void LateUpdate()
    {
        if (body == null || player == null) return;
        bool left = player.Facing.x < 0f;
        if (current == run && runFacesLeft) body.flipX = !left && player.Facing.x != 0f;
        else if (current == attack && attackFacesLeft) body.flipX = !left;
        else body.flipX = left;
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
