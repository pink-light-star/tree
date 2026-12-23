using UnityEngine;

// 돌아다니는 생물 (지금은 나무가 씀).
// 평소엔 자기 자리 근처를 통통 튀며 어슬렁거리다 멈췄다를 반복하고,
// threat(플레이어)가 fleeRadius 안으로 오면 반대쪽으로 도망간다. 맞으면 잠깐 멈칫했다가 더 세게 도망간다.
// 오래 도망치면 지쳐서 잠깐 멈춰 쉰다 (이때가 벨 기회). 쉬는 중에는 맞아도 못 도망간다.
[RequireComponent(typeof(Rigidbody2D))]
public class WanderMob : MonoBehaviour
{
    public string mobName = "몹";
    [Tooltip("통통 튀고 늘었다 줄었다 할 그림 묶음")]
    public Transform visual;
    [Tooltip("좌우 뒤집기, 맞았을 때 깜빡일 그림")]
    public SpriteRenderer look;

    [Header("어슬렁")]
    public float speed = 1.2f;
    [Tooltip("처음 자리에서 이만큼(칸)까지만 돌아다님")]
    public float wanderRadius = 5f;
    public Vector2 idleSeconds = new Vector2(0.8f, 2.5f);
    public Vector2 walkSeconds = new Vector2(0.8f, 2.2f);

    [Header("도망")]
    public Transform threat;
    public float fleeRadius = 3.5f;
    public float fleeSpeed = 3f;
    [Tooltip("맞은 뒤 멈칫하는 시간")]
    public float stunSeconds = 0.35f;
    [Tooltip("맞은 뒤 이 시간 동안은 거리와 상관없이 도망")]
    public float panicSeconds = 2.5f;

    [Tooltip("이만큼(초) 도망치면 지침")]
    public float staminaSeconds = 2.5f;
    [Tooltip("지쳐서 쉬는 시간")]
    public float restSeconds = 2.4f;

    [Tooltip("통통 뛰는 높이 (칸)")]
    public float hopHeight = 0.1f;
    [Tooltip("그림 묶음의 기본 크기 (통통 튈 때도 이 크기를 유지)")]
    public float visualScale = 1f;

    public bool IsFleeing => fleeing;
    public bool IsWalking => walking;
    public bool IsTired => tired > 0f;

    // 어느 생물이든 통통 뛰다 땅에 닿을 때마다 (발소리용, GameSounds 가 들음)
    public static event System.Action<WanderMob> AnyStep;

    Rigidbody2D rb;
    Vector2 home, dir, slideDir;
    float timer, hop, hurt, stun, panic, slide, wobble, tired;
    float stamina = -1f;
    bool walking, fleeing;
    Vector2 knockback;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        home = transform.position;
        timer = Random.Range(0f, idleSeconds.y);
        wobble = Random.Range(0f, 100f);
    }

    void OnDisable()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;
        walking = fleeing = false;
        knockback = Vector2.zero;
        stun = panic = hurt = 0f;   // 다시 켜졌을 때 예전에 맞은 일로 도망가지 않게
        if (visual != null) { visual.localPosition = Vector3.zero; visual.localScale = new Vector3(visualScale, visualScale, 1f); }
        if (look != null) look.color = Color.white;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        stun -= dt; panic -= dt; slide -= dt; hurt = Mathf.Max(0f, hurt - dt);
        if (stamina < 0f) stamina = staminaSeconds;
        if (tired > 0f)
        {
            tired -= dt;
            if (tired <= 0f) stamina = staminaSeconds;   // 다 쉬었음
        }

        Vector2 pos = transform.position;
        float notice = fleeRadius * Mathf.Clamp(1f - SkillTree.Bonus(SkillStat.Stealth) / 100f, 0.2f, 1f);   // 살금살금 기술: 더 가까이 가야 알아챔
        bool scared = threat != null && (panic > 0f || ((Vector2)threat.position - pos).sqrMagnitude < notice * notice);

        if (stun > 0f || tired > 0f)
        {
            walking = false;                       // 멈칫 / 지쳐서 쉼
            if (tired > 0f) fleeing = false;
        }
        else if (scared)
        {
            fleeing = walking = true;
            stamina -= dt;
            if (stamina <= 0f) { tired = restSeconds; panic = 0f; }
            Vector2 away = pos - (Vector2)threat.position;
            if (away.sqrMagnitude < 0.0001f) away = Random.insideUnitCircle;
            // 살짝 지그재그로
            float zig = Mathf.Sin(Time.time * 3f + wobble) * 30f;
            dir = slide > 0f ? slideDir : (Vector2)(Quaternion.Euler(0f, 0f, zig) * away.normalized);
            timer = 0.5f;
        }
        else
        {
            if (fleeing) { fleeing = false; walking = false; timer = Random.Range(idleSeconds.x, idleSeconds.y); }
            stamina = Mathf.Min(staminaSeconds, stamina + dt * 0.5f);   // 천천히 회복
            timer -= dt;
            if (timer <= 0f)
            {
                walking = !walking;
                if (walking)
                {
                    // 집에서 너무 멀면 집 쪽으로, 아니면 아무 쪽으로
                    Vector2 toHome = home - pos;
                    dir = toHome.magnitude > wanderRadius ? toHome.normalized : Random.insideUnitCircle.normalized;
                    timer = Random.Range(walkSeconds.x, walkSeconds.y);
                }
                else timer = Random.Range(idleSeconds.x, idleSeconds.y);
            }
        }

        // 모양: 통통 튐 + 늘었다 줄었다, 도망칠 때 더 빠르게
        if (walking)
        {
            float before = hop;
            hop += dt * (fleeing ? 20f : 11f);
            // sin(hop) 이 0 을 지날 때 = 땅에 닿음
            if (Mathf.Floor(hop / Mathf.PI) != Mathf.Floor(before / Mathf.PI)) AnyStep?.Invoke(this);
        }
        else hop = Mathf.MoveTowards(hop % Mathf.PI, 0f, dt * 12f);
        if (visual != null)
        {
            float h = Mathf.Abs(Mathf.Sin(hop)) * hopHeight;
            float squash = 1f + Mathf.Sin(hop * 2f) * 0.05f * (walking ? 1f : 0f);
            // 지치면 숨 쉬듯 축 늘어짐
            if (tired > 0f) squash = 0.92f + Mathf.Sin(Time.time * 6f) * 0.025f;
            float shiver = stun > 0f ? Mathf.Sin(Time.time * 80f) * 0.04f : 0f;
            visual.localPosition = new Vector3(shiver, h, 0f);
            visual.localScale = new Vector3((2f - squash) * visualScale, squash * visualScale, 1f);
        }
        if (look != null)
        {
            if (Mathf.Abs(dir.x) > 0.1f && walking) look.flipX = dir.x < 0f;
            look.color = hurt > 0f && Mathf.Repeat(hurt, 0.12f) > 0.06f ? new Color(1f, 0.55f, 0.55f) : Color.white;
        }
    }

    void FixedUpdate()
    {
        float s = fleeing ? fleeSpeed : speed;
        rb.linearVelocity = (walking ? dir * s : Vector2.zero) + knockback;
        knockback = Vector2.MoveTowards(knockback, Vector2.zero, 20f * Time.fixedDeltaTime);
    }

    // 벽이나 다른 나무에 막히면: 평소엔 튕겨 나가고, 도망칠 땐 벽을 따라 옆으로 미끄러짐
    void OnCollisionEnter2D(Collision2D c) => Bump(c);
    void OnCollisionStay2D(Collision2D c) { if (fleeing && slide <= 0f) Bump(c); }

    void Bump(Collision2D c)
    {
        if (!walking || c.contactCount == 0) return;
        Vector2 n = c.GetContact(0).normal;
        if (Vector2.Dot(dir, n) >= 0f) return;   // 이미 벽에서 멀어지는 중
        if (fleeing)
        {
            Vector2 t = Vector2.Perpendicular(n);
            slideDir = (Vector2.Dot(t, dir) >= 0f ? t : -t).normalized;
            slide = 0.5f;
        }
        else dir = Vector2.Reflect(dir, n).normalized;
    }

    // from: 때린 쪽에서 이 생물 쪽으로의 방향
    public void Hit(Vector2 from)
    {
        if (!enabled) return;
        knockback = from.normalized * 5f;
        hurt = 0.5f;
        stun = stunSeconds;
        panic = panicSeconds;
    }
}
