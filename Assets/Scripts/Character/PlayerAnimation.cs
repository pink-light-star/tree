using UnityEngine;

// 플레이어 그림 넘기기 (대기 · 달리기).
// 공격 자세는 무기 프레임과 딱 맞아야 해서 TopDownPlayer 가 무기와 함께 보여 주고, 그동안 여기는 쉰다.
// 그림은 Inspector 의 각 배열에 순서대로 넣으면 됨 (Tree/Apply Team Art 가 자동으로 채움).
public class PlayerAnimation : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private TopDownPlayer player;
    [SerializeField] private SpriteRenderer body;

    [Header("그림 (순서대로)")]
    [SerializeField] private Sprite[] idle;
    [SerializeField] private Sprite[] run;
    [Tooltip("달리기 그림이 왼쪽을 보고 그려져 있으면 켜기 (안 켜면 뒤로 걷는 것처럼 보임)")]
    [SerializeField] private bool runFacesLeft = true;

    [Header("속도 (1초에 몇 장)")]
    [SerializeField] private float idleFps = 8f;
    [SerializeField] private float runFps = 12f;
    [Tooltip("Shift 로 달릴 때 달리기 그림을 이만큼 더 빨리")]
    [SerializeField] private float sprintSpeedUp = 1.4f;

    [Header("그림마다 상체가 내려간 정도 (픽셀) — 무기와 손이 같이 움직임")]
    [SerializeField] private int[] idleSink = { 0, 0, 1, 1, 2, 2 };
    [SerializeField] private int[] runSink = { 0, 0, 2, 2, 0, 0, 2, 2 };

    private Sprite[] current;
    private float timer;
    private int frame;

    private void Start()
    {
        if (player == null) player = GetComponent<TopDownPlayer>();
    }

    // TopDownPlayer 가 Update 에서 움직임과 공격을 정한 뒤에 그림을 고름
    private void LateUpdate()
    {
        if (body == null || player == null) return;
        if (player.ShowingAttack)
        {
            current = null;   // 공격이 끝나면 대기 그림을 처음부터
            return;
        }

        bool moving = player.IsMoving;
        Play(moving ? run : idle);
        if (current == null || current.Length == 0) return;

        float fps = idleFps;
        if (moving) fps = player.IsRunning ? runFps * sprintSpeedUp : runFps;
        timer += Time.deltaTime;
        float frameTime = 1f / Mathf.Max(1f, fps);
        while (timer >= frameTime)
        {
            timer -= frameTime;
            frame = (frame + 1) % current.Length;
        }
        body.sprite = current[frame];

        // 왼쪽 위·아래 대각선에서도 그쪽을 보도록, Facing.x 대신 TopDownPlayer 가 정한 좌우 방향을 씀
        bool left = !player.FacingRight;
        body.flipX = moving && runFacesLeft ? !left : left;

        int[] sink = moving ? runSink : idleSink;
        if (sink != null && frame < sink.Length) player.LowerHeld(sink[frame]);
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
