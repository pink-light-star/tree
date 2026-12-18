using UnityEngine;

// 돌아다니는 몹. 집 근처를 어슬렁거리다 멈췄다를 반복하고, 맞으면 밀려나서 잠깐 도망간다.
[RequireComponent(typeof(Rigidbody2D))]
public class WanderMob : MonoBehaviour
{
    public string mobName = "몹";
    public SpriteRenderer body;
    public float speed = 1.4f;
    [Tooltip("처음 자리에서 이만큼(칸)까지만 돌아다님")]
    public float wanderRadius = 5f;
    public Vector2 idleSeconds = new Vector2(0.8f, 2.5f);
    public Vector2 walkSeconds = new Vector2(0.8f, 2.2f);
    [Tooltip("통통 뛰는 높이 (칸)")]
    public float hopHeight = 0.12f;

    Rigidbody2D rb;
    Vector2 home;
    Vector2 dir;
    float timer;
    bool walking;
    float hop;
    float hurt;          // 맞고 깜빡이는 시간
    Vector2 knockback;

    public bool IsWalking => walking;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        home = transform.position;
        timer = Random.Range(0f, idleSeconds.y);
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            walking = !walking || hurt > 0f;
            if (walking)
            {
                // 집에서 너무 멀면 집 쪽으로, 아니면 아무 쪽으로
                Vector2 toHome = home - (Vector2)transform.position;
                dir = toHome.magnitude > wanderRadius ? toHome.normalized : Random.insideUnitCircle.normalized;
                timer = Random.Range(walkSeconds.x, walkSeconds.y);
            }
            else timer = Random.Range(idleSeconds.x, idleSeconds.y);
        }

        if (walking) hop += Time.deltaTime * 12f;
        else hop = Mathf.MoveTowards(hop % Mathf.PI, 0f, Time.deltaTime * 12f);

        if (body != null)
        {
            if (Mathf.Abs(dir.x) > 0.1f) body.flipX = dir.x < 0f;
            float h = Mathf.Abs(Mathf.Sin(hop)) * hopHeight;
            // 뛸 때 살짝 늘었다 줄었다
            float squash = 1f + Mathf.Sin(hop * 2f) * 0.06f * (walking ? 1f : 0f);
            body.transform.localPosition = new Vector3(0f, h, 0f);
            body.transform.localScale = new Vector3(2f - squash, squash, 1f);
            body.color = hurt > 0f && Mathf.Repeat(hurt, 0.12f) > 0.06f ? new Color(1f, 0.5f, 0.5f) : Color.white;
        }
        hurt = Mathf.Max(0f, hurt - Time.deltaTime);
    }

    void FixedUpdate()
    {
        Vector2 v = walking ? dir * speed * (hurt > 0f ? 2.2f : 1f) : Vector2.zero;
        rb.linearVelocity = v + knockback;
        knockback = Vector2.MoveTowards(knockback, Vector2.zero, 20f * Time.fixedDeltaTime);
    }

    // 벽이나 나무에 부딪히면 방향을 바꿈
    void OnCollisionEnter2D(Collision2D c)
    {
        if (!walking) return;
        dir = Vector2.Reflect(dir, c.GetContact(0).normal).normalized;
    }

    public void Hit(Vector2 from)
    {
        knockback = from.normalized * 6f;
        hurt = 0.6f;
        // 때린 쪽 반대로 잠깐 도망
        walking = true;
        dir = from.normalized;
        timer = 1.2f;
    }
}
