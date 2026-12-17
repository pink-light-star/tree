using UnityEngine;

// 바닥에 떨어진 열매(=씨앗). 흡입기로 빨아들이고, 쏘아서 밭에 심거나 판매함에 넣는다.
public class WorldItem : MonoBehaviour
{
    public int species;
    public bool launched;          // 플레이어가 쏜 상태인지 (쏜 것만 밭/판매함에 반응)
    public float noPickupUntil;
    public Rigidbody2D rb;

    float spawnTime;
    const float Lifetime = 120f;

    public static WorldItem Spawn(int species, Vector2 pos, Vector2 velocity, bool launched)
    {
        var gm = GameManager.I;
        var sp = gm.species[species];
        var go = new GameObject("Item_" + sp.fruitName);
        go.layer = Shapes.ItemLayer;
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 0.35f;
        Shapes.AddSprite(go, sp.fruitSprite, true, sp.placeholderColor * 1.3f, 5);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.linearDamping = 3f;
        rb.angularDamping = 5f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.linearVelocity = velocity;
        go.AddComponent<CircleCollider2D>().radius = 0.5f;

        var it = go.AddComponent<WorldItem>();
        it.species = species;
        it.launched = launched;
        it.rb = rb;
        it.noPickupUntil = Time.time + (launched ? 0.5f : 0f);
        return it;
    }

    void Start() { spawnTime = Time.time; }

    void Update()
    {
        if (launched && Time.time > noPickupUntil && rb.linearVelocity.sqrMagnitude < 1.5f * 1.5f)
            launched = false;
        if (!launched && Time.time - spawnTime > Lifetime)
            Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!launched) return;

        var plot = other.GetComponent<Plot>();
        if (plot != null && plot.TryReceive(this))
        {
            Destroy(gameObject);
            return;
        }

        var market = other.GetComponent<Market>();
        if (market != null)
        {
            market.Sell(this);
            Destroy(gameObject);
        }
    }

    public static int CountNear(Vector2 pos, float radius)
    {
        int n = 0;
        foreach (var c in Physics2D.OverlapCircleAll(pos, radius, 1 << Shapes.ItemLayer))
            if (c.GetComponent<WorldItem>() != null) n++;
        return n;
    }
}
