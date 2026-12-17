using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public class Slot
{
    public int species = -1;
    public int count;
    public bool Empty => species < 0 || count <= 0;
}

// 탑다운 플레이어 + 흡입기.
// 좌클릭: 마우스 방향으로 열매 빨아들이기 / 우클릭: 선택 슬롯 열매 쏘기
public class Player : MonoBehaviour
{
    public float speed = 6f;
    public float vacuumRange = 4f;
    public float vacuumAngle = 35f;
    public float shootSpeed = 12f;
    public int slotMax = 30;
    public float waterMax = 100f;
    public float water = 100f;
    public float interactRange = 1.8f;

    public Slot[] slots = new Slot[4];
    public int selected;

    public bool Vacuuming { get; private set; }
    public IInteractable Nearest { get; private set; }

    Rigidbody2D rb;
    Vector2 aim = Vector2.right;
    float shootCooldown;
    float scrollAccum;
    Transform nozzle;
    SpriteRenderer nozzleRenderer;

    public void Init()
    {
        gameObject.layer = Shapes.PlayerLayer;
        transform.localScale = Vector3.one * 0.8f;
        Shapes.AddSprite(gameObject, null, false, new Color(0.9f, 0.9f, 0.9f), 10);

        rb = gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        gameObject.AddComponent<BoxCollider2D>();

        var n = Shapes.Child(transform, "Nozzle", Vector2.right, 0.35f);
        nozzle = n.transform;
        nozzleRenderer = Shapes.AddSprite(n, null, false, Color.gray, 11);

        for (int i = 0; i < slots.Length; i++) slots[i] = new Slot();
    }

    void Update()
    {
        Vector2 move = Controls.Move;
        rb.linearVelocity = Vector2.ClampMagnitude(move, 1f) * speed;

        var cam = Camera.main;
        Vector2 mouse = cam.ScreenToWorldPoint(Controls.MouseScreen);
        Vector2 d = mouse - (Vector2)transform.position;
        if (d.sqrMagnitude > 0.01f) aim = d.normalized;
        nozzle.localPosition = aim * 0.9f;

        for (int i = 0; i < slots.Length; i++)
            if (Controls.DigitPressed(i)) selected = i;
        // 트랙패드처럼 스크롤 값이 잘게 들어와도 한 칸씩만 넘어가도록 누적
        scrollAccum += Controls.Scroll;
        if (Mathf.Abs(scrollAccum) >= 1f)
        {
            selected = (selected + (scrollAccum < 0 ? 1 : -1) + slots.Length) % slots.Length;
            scrollAccum = 0f;
        }

        Vacuuming = Controls.Vacuum;
        nozzleRenderer.color = Vacuuming ? Color.white : Color.gray;
        if (Vacuuming) Suck();

        shootCooldown -= Time.deltaTime;
        if (!Vacuuming && Controls.Shoot && shootCooldown <= 0f)
        {
            Shoot();
            shootCooldown = 0.2f;
        }

        Nearest = FindNearest();
        if (Nearest != null)
        {
            if (Controls.Pressed(Key.E)) Nearest.Interact(this);
            if (Controls.Pressed(Key.X)) Nearest.SecondaryInteract(this);
        }
    }

    void Suck()
    {
        Vector2 pos = transform.position;
        foreach (var c in Physics2D.OverlapCircleAll(pos, vacuumRange, 1 << Shapes.ItemLayer))
        {
            var it = c.GetComponent<WorldItem>();
            if (it == null || Time.time < it.noPickupUntil) continue;

            Vector2 toItem = (Vector2)it.transform.position - pos;
            float dist = toItem.magnitude;
            if (dist > 0.01f && Vector2.Angle(aim, toItem) > vacuumAngle) continue;

            if (dist < 0.8f)
            {
                if (TryAdd(it.species)) Destroy(it.gameObject);
                continue;
            }
            float pull = Mathf.Lerp(12f, 4f, dist / vacuumRange);
            it.rb.linearVelocity = -toItem / dist * pull;
            it.launched = false;
        }
    }

    void Shoot()
    {
        var slot = slots[selected];
        if (slot.Empty) return;
        int s = slot.species;
        slot.count--;
        if (slot.count <= 0) slot.species = -1;
        WorldItem.Spawn(s, (Vector2)transform.position + aim * 0.9f, aim * shootSpeed, true);
    }

    public bool TryAdd(int species)
    {
        foreach (var s in slots)
            if (s.species == species && s.count < slotMax) { s.count++; return true; }
        foreach (var s in slots)
            if (s.Empty) { s.species = species; s.count = 1; return true; }
        return false;
    }

    IInteractable FindNearest()
    {
        IInteractable best = null;
        float bestD = interactRange;
        foreach (var i in Interactables.All)
        {
            float dist = Vector2.Distance(transform.position, i.Position);
            if (dist < bestD && i.Prompt(this) != null) { best = i; bestD = dist; }
        }
        return best;
    }
}
