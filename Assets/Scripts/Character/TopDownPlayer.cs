using UnityEngine;
using UnityEngine.InputSystem;

// 위에서 내려다보는 농장 화면의 플레이어.
// WASD/방향키 이동 · Shift 달리기 · 왼쪽 클릭/Space 휘두르기 (바라보는 방향 앞을 때림)
[RequireComponent(typeof(Rigidbody2D))]
public class TopDownPlayer : MonoBehaviour
{
    public GameUIController ui;
    public SpriteRenderer body;
    [Tooltip("손에 든 무기 (UI 와 같은 aseprite 애니메이션 프레임을 보여 줌)")]
    public SpriteRenderer heldWeapon;
    public SpriteRenderer heldSlash;

    public float walkSpeed = 4f;
    public float runSpeed = 6.5f;
    [Tooltip("휘두를 때 앞쪽 판정 거리 / 크기 (칸)")]
    public float hitDistance = 0.9f;
    public float hitRadius = 0.7f;

    public Vector2 Facing { get; private set; } = Vector2.down;
    [Tooltip("걸을 때 몸을 통통 튀게 (걷는 그림이 없을 때만 켜기)")]
    public bool bobWhenWalking = true;
    [Tooltip("손에 든 무기 위치 (오른쪽을 볼 때 기준, 왼쪽을 보면 x 가 반대). PlayerAnimation 이 자세마다 바꿈")]
    public Vector2 weaponOffset = new Vector2(0.35f, 0.15f);
    public bool IsMoving { get; private set; }
    public bool IsRunning { get; private set; }

    // 발이 땅에 닿을 때마다 (true = 달리는 중). 발소리가 이걸 들음 (PlayerFootsteps)
    public event System.Action<bool> Stepped;

    Rigidbody2D rb;
    Vector2 move;
    float walkBob;
    int stepCount = -1;   // 지금까지 디딘 걸음 (-1 = 서 있음)

    // 바라보는 방향 바꾸기 (컷신·테스트용)
    public void Face(Vector2 dir) { if (dir.sqrMagnitude > 0f) Facing = dir.normalized; }

    void Awake()
    {
        // 씬에 없으면 발소리를 붙여 줌
        if (GetComponent<PlayerFootsteps>() == null) gameObject.AddComponent<PlayerFootsteps>();
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (ui != null) ui.SwingLanded += OnSwingLanded;
    }

    void OnDestroy()
    {
        if (ui != null) ui.SwingLanded -= OnSwingLanded;
    }

    void Update()
    {
        bool uiOpen = ui != null && ui.AnyWindowOpen;
        var kb = Keyboard.current;
        var mouse = Mouse.current;

        move = Vector2.zero;
        bool run = false;
        if (!uiOpen && kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1;
            run = kb.leftShiftKey.isPressed;
        }
        if (move.sqrMagnitude > 1f) move.Normalize();
        // 휘두르는 동안은 제자리 (농장 게임 느낌)
        if (ui != null && ui.IsSwinging) move = Vector2.zero;
        move *= run ? runSpeed * SkillTree.Multiplier(SkillStat.RunSpeed) : walkSpeed * SkillTree.Multiplier(SkillStat.WalkSpeed);

        IsMoving = move.sqrMagnitude > 0.01f;
        IsRunning = IsMoving && run;
        if (IsMoving)
        {
            // 4방향으로 바라봄
            Facing = Mathf.Abs(move.x) > Mathf.Abs(move.y) ? new Vector2(Mathf.Sign(move.x), 0f) : new Vector2(0f, Mathf.Sign(move.y));
            walkBob += Time.deltaTime * (run ? 16f : 11f);
            // 통통 튀는 몸이 바닥에 내려올 때 (sin 이 0) 한 걸음
            int step = Mathf.FloorToInt(walkBob / Mathf.PI);
            if (step != stepCount) { stepCount = step; Stepped?.Invoke(run); }
        }
        else { walkBob = 0f; stepCount = -1; }

        // 왼쪽 클릭은 UI 위가 아닐 때만 (창이 닫혀 있을 때)
        if (!uiOpen && mouse != null && mouse.leftButton.wasPressedThisFrame && ui != null && !ui.IsPointerOverButton(mouse.position.ReadValue())) ui.Swing();

        UpdateVisuals();
    }

    void FixedUpdate()
    {
        rb.linearVelocity = move;
    }

    void UpdateVisuals()
    {
        if (body != null)
        {
            body.flipX = Facing.x < 0f;
            // 걸을 때 통통 튀는 느낌 (그림이 아직 없어서)
            if (bobWhenWalking) body.transform.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(walkBob)) * 0.08f, 0f);
        }
        if (ui == null) return;

        bool left = Facing.x < 0f;
        var w = ui.CurrentWeaponSprite;
        if (heldWeapon != null)
        {
            heldWeapon.sprite = w;
            heldWeapon.enabled = w != null;
            // 왼쪽 기준으로 그린 무기는 휘두르는 동안 반대로 뒤집어야 앞으로 내려찍음
            heldWeapon.flipX = ui.WeaponFacesLeftNow ? !left : left;
            heldWeapon.transform.localPosition = new Vector3(left ? -weaponOffset.x : weaponOffset.x, weaponOffset.y, 0f);
            // 뒤를 보면 무기가 몸 뒤로
            heldWeapon.sortingOrder = Facing.y > 0f ? -1 : 1;
        }
        var s = ui.CurrentSlashSprite;
        if (heldSlash != null)
        {
            heldSlash.sprite = s;
            heldSlash.enabled = s != null;
            heldSlash.flipX = ui.EffectFacesLeft ? !left : left;
            Vector2 o = ui.EffectOffset;   // 무기마다 정한 자리 (오른쪽을 볼 때 기준)
            heldSlash.transform.localPosition = new Vector3(left ? -o.x : o.x, o.y, 0f);
            heldSlash.sortingOrder = 2;
        }
    }

    // 무기가 내려찍는 순간: 바라보는 방향 앞에 있는 나무나 몹을 때린다
    void OnSwingLanded()
    {
        Vector2 center = (Vector2)transform.position + Facing * hitDistance + new Vector2(0f, 0.3f);
        var hits = Physics2D.OverlapCircleAll(center, hitRadius * SkillTree.Multiplier(SkillStat.HitRange));
        float best = float.MaxValue;
        Component target = null;
        foreach (var h in hits)
        {
            Component c = h.GetComponentInParent<FarmTree>();
            if (c == null) c = h.GetComponentInParent<WanderMob>();
            if (c is FarmTree ft && ft.Felled) continue;   // 그루터기는 건너뜀
            if (c == null) continue;
            float d = ((Vector2)c.transform.position - center).sqrMagnitude;
            if (d < best) { best = d; target = c; }
        }
        if (target is FarmTree tree)
        {
            // 공격력 스킬: 한 번 휘두를 때 여러 번 맞음. 무기 단계가 나무 단계보다 낮으면 튕김
            int power = 1 + Mathf.Max(0, Mathf.RoundToInt(SkillTree.Bonus(SkillStat.AttackPower, ui.Equipped)));
            bool felled = tree.Strike(Facing, power, ui.EquippedTier) == FarmTree.StrikeResult.Felled;
            // 나무 추가 획득 스킬
            if (felled) ui.AddTrees(1 + Mathf.Max(0, Mathf.RoundToInt(SkillTree.Bonus(SkillStat.TreeGain))));
        }
        else if (target is WanderMob mob)
        {
            mob.Hit(Facing);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere((Vector2)transform.position + Facing * hitDistance + new Vector2(0f, 0.3f), hitRadius * SkillTree.Multiplier(SkillStat.HitRange));
    }
}
