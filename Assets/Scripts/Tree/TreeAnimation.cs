using UnityEngine;

// 걸어 다니는 나무 그림 넘기기 (대기 · 달리기 · 맞기 · 쓰러짐).
// WanderMob 이 걷는지/도망치는지, FarmTree 가 맞았는지/쓰러졌는지 보고 알맞은 그림을 보여 준다.
// 그림은 Inspector 의 각 배열에 순서대로 (Tree/Apply Team Art 가 나무 종류별로 자동으로 채움).
public class TreeAnimation : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private FarmTree tree;
    [SerializeField] private WanderMob mob;
    [SerializeField] private SpriteRenderer look;

    [Header("그림 (순서대로)")]
    [SerializeField] private Sprite[] idle;
    [SerializeField] private Sprite[] run;
    [SerializeField] private Sprite[] hit;
    [SerializeField] private Sprite[] death;

    [Header("속도 (1초에 몇 장)")]
    [SerializeField] private float idleFps = 8f;
    [SerializeField] private float walkFps = 9f;
    [SerializeField] private float fleeFps = 16f;
    [SerializeField] private float hitFps = 10f;
    [SerializeField] private float deathFps = 10f;

    private Sprite[] current;
    private float timer;
    private int frame;
    private bool once;        // 맞기/쓰러짐처럼 한 번만 보여 주는 중
    private bool dead;

    private void Awake()
    {
        if (tree == null) tree = GetComponent<FarmTree>();
        if (mob == null) mob = GetComponent<WanderMob>();
    }

    // 나무마다 다른 순간부터 흔들리게 (다 같이 똑같이 움직이지 않게)
    private void Start()
    {
        if (idle == null || idle.Length == 0) return;
        Loop(idle);
        frame = Random.Range(0, idle.Length);
        timer = Random.Range(0f, 0.1f);
    }

    private void OnEnable() { FarmTree.AnyStrike += OnStrike; }
    private void OnDisable() { FarmTree.AnyStrike -= OnStrike; }

    private void OnStrike(FarmTree who, FarmTree.StrikeResult result, bool oneShot)
    {
        if (who != tree) return;
        if (result == FarmTree.StrikeResult.Felled) PlayOnce(death, true);
        else if (result == FarmTree.StrikeResult.Damaged) PlayOnce(hit, false);   // 무기 단계가 낮아 막히면(데미지 0) 안 나옴
    }

    private void PlayOnce(Sprite[] sprites, bool isDeath)
    {
        if (sprites == null || sprites.Length == 0) return;
        current = sprites;
        frame = 0;
        timer = 0f;
        once = true;
        dead = isDeath;
    }

    private void Update()
    {
        if (look == null) return;

        // 다시 자랐으면 대기부터
        if (dead && tree != null && !tree.Felled)
        {
            dead = false;
            once = false;
        }

        float fps;
        if (once)
        {
            fps = dead ? deathFps : hitFps;
        }
        else if (mob != null && mob.IsWalking && run != null && run.Length > 0)   // 걷는 그림이 없으면 대기 그림으로 (통통 튀는 건 WanderMob)
        {
            Loop(run);
            fps = mob.IsFleeing ? fleeFps : walkFps;
        }
        else
        {
            Loop(idle);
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
                if (once && dead) { frame = current.Length - 1; break; }   // 쓰러진 그림에서 멈춤
                if (once) { once = false; Loop(idle); break; }
                frame = 0;
            }
        }
        look.sprite = current[Mathf.Min(frame, current.Length - 1)];
    }

    private void Loop(Sprite[] sprites)
    {
        if (sprites == current) return;
        current = sprites;
        frame = 0;
        timer = 0f;
    }
}
