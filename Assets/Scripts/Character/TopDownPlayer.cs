using UnityEngine;
using UnityEngine.InputSystem;

// 위에서 내려다보는 농장 화면의 플레이어.
// WASD/방향키 이동 · Shift 달리기 · 왼쪽 클릭/Space 휘두르기 (바라보는 방향 앞을 때림)
[RequireComponent(typeof(Rigidbody2D))]
public class TopDownPlayer : MonoBehaviour
{
    public GameUIController ui;
    [Tooltip("손에 든 무기 (UI 와 같은 aseprite 애니메이션 프레임을 보여 줌)")]
    public SpriteRenderer heldWeapon;
    public SpriteRenderer heldSlash;

    [Header("Animation")]
    [Tooltip("비워두면 body 에서 자동으로 찾음. 파라미터: IsMoving (Bool)")]
    public Animator animator;
    [Tooltip("원본 스프라이트가 왼쪽을 보고 있으면 체크 (오른쪽으로 갈 때 좌우반전)")]
    public bool spriteFacesLeft = true;

    public float walkSpeed = 4f;
    public float runSpeed = 6.5f;
    [Tooltip("휘두를 때 앞쪽 판정 거리 / 크기 (칸)")]
    public float hitDistance = 0.9f;
    public float hitRadius = 0.7f;

    public Vector2 Facing { get; private set; } = Vector2.down;

    [Header("Attack hand tracking (공격 모션의 손에 무기 붙이기)")]
    [Tooltip("Animator 에서 공격 상태의 이름")]
    public string attackStateName = "Attack";
    [Tooltip("체크: 양손으로 쥠 (두 손의 가운데에 손잡이). 해제하면 아래 Use Outer Hand 로 한 손만")]
    public bool twoHanded = true;
    [Tooltip("한 손으로 쥘 때: 체크=바깥쪽(앞으로 뻗는) 손, 해제=몸쪽 손")]
    public bool useOuterHand = true;
    [Tooltip("무기·이펙트 그림이 왼쪽을 보고 있으면 체크 (오른쪽을 볼 때 좌우반전). 지금 반대로 보이면 이 체크를 바꾸세요")]
    public bool weaponFacesLeft = true;
    [Tooltip("손 위치 전체 크기 배율. 무기가 손보다 몸에서 멀리 떨어져 보이면 1보다 작게 (예: 0.5)")]
    public float handScale = 1f;
    [Tooltip("손 위치 미세 조정 (칸 단위). 위로 올라가 보이면 y 를 음수로")]
    public Vector2 handOffset = Vector2.zero;
    [Tooltip("무기 그림(64x64) 안에서 손잡이 끝 위치. 왼쪽 위 기준 픽셀. 무기마다 다르면 여기서 조정")]
    public Vector2 weaponGripPx = new Vector2(29f, 34f);
    [Tooltip("무기 가져오기 설정의 pivot 이 64x64 캔버스의 어디인지 (왼쪽 위 기준 픽셀). 아래 가운데면 (32, 64)")]
    public Vector2 weaponPivotCanvasPx = new Vector2(32f, 64f);

    // 공격 모션(50x50, 12프레임) 각 프레임의 손 중심. 왼쪽 위 기준 픽셀 (x, 아래로 y)
    static readonly Vector2[] OuterHand =
    {
        new Vector2(13,31), new Vector2(13,31), new Vector2(15,26), new Vector2(15,26),
        new Vector2(18,22.5f), new Vector2(18,22.5f), new Vector2(30,5), new Vector2(30,5),
        new Vector2(17,21), new Vector2(17,21), new Vector2(13,33), new Vector2(13,35),
    };
    // 각 프레임 스프라이트(잘린 사각형)의 왼쪽 위가 원본 50x50 캔버스의 어디인지 (x, 아래로 y)
    static readonly Vector2[] SpriteOrigin =
    {
        new Vector2(9,3), new Vector2(9,3), new Vector2(11,2), new Vector2(11,2),
        new Vector2(13,1), new Vector2(13,1), new Vector2(13,1), new Vector2(13,1),
        new Vector2(13,3), new Vector2(13,3), new Vector2(9,5), new Vector2(9,5),
    };
    static readonly Vector2[] InnerHand =
    {
        new Vector2(21,34), new Vector2(21,34), new Vector2(23,30), new Vector2(23,30),
        new Vector2(29,25.5f), new Vector2(29,25.5f), new Vector2(38,11.5f), new Vector2(38,11.5f),
        new Vector2(25,19), new Vector2(25,19), new Vector2(17,33), new Vector2(17,35),
    };

    [Header("Attack timing (공격 모션 ↔ 무기 모션 맞추기)")]
    [Tooltip("공격 클립 원래 길이(초). 12프레임 x 0.1초 = 1.2")]
    public float attackClipLength = 1.2f;
    [Tooltip("0 이면 자동: 첫 휘두르기에서 시간을 재고, 이후부터 모션 속도를 무기에 맞춤. 알고 있으면 휘두르는 시간(초)을 직접 입력")]
    public float swingDurationOverride = 0f;

    static readonly int IsMovingHash = Animator.StringToHash("IsMoving");

    [Tooltip("위치가 이상할 때 체크: 공격 중 계산에 쓰인 값을 Console 에 출력")]
    public bool debugHandLog = false;
    int curHandFrame = -1, lastLoggedFrame = -1;

    float attackAnimSpeed = 1f;
    float swingStartTime;
    float lastSwingDuration;
    bool wasSwinging;
    Rigidbody2D rb;
    SpriteRenderer body;   // 몸 그림: 무기/이펙트를 뺀 첫 번째 SpriteRenderer 를 자동으로 찾음
    Vector2 move;
    bool faceRight;   // 마지막으로 바라본 좌우 방향 (위/아래로 갈 때도 유지)

    // 바라보는 방향 바꾸기 (컷신·테스트용)
    public void Face(Vector2 dir) { if (dir.sqrMagnitude > 0f) Facing = dir.normalized; }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        // 이름이 "Body" 인 자식을 우선 사용, 없으면 그림자·무기·이펙트를 뺀 첫 SpriteRenderer
        var bodyChild = transform.Find("Body");
        if (bodyChild != null) body = bodyChild.GetComponent<SpriteRenderer>();
        if (body == null)
        {
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
            {
                if (sr == heldWeapon || sr == heldSlash) continue;
                if (sr.name.Contains("Shadow")) continue;
                body = sr; break;
            }
        }
        if (animator == null)
        {
            if (body != null) animator = body.GetComponent<Animator>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }
        // 애니메이션이 오브젝트 위치를 밀어내지 못하게 (공격할 때마다 조금씩 이동하는 것 방지)
        if (animator != null) animator.applyRootMotion = false;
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
        move *= run ? runSpeed : walkSpeed;

        bool moving = move.sqrMagnitude > 0.01f;
        if (moving)
        {
            // 4방향으로 바라봄
            Facing = Mathf.Abs(move.x) > Mathf.Abs(move.y) ? new Vector2(Mathf.Sign(move.x), 0f) : new Vector2(0f, Mathf.Sign(move.y));
        }

        // 지난 프레임에 (Space 등으로) 시작된 휘두르기가 있으면 먼저 반영
        CheckSwingStart();

        // 애니메이션: 움직일 때만 걷기, 달리면 조금 빠르게 재생, 휘두르는 동안은 무기 속도에 맞춤
        if (animator != null)
        {
            animator.SetBool(IsMovingHash, moving);
            bool swingingNow = ui != null && ui.IsSwinging;
            animator.speed = swingingNow ? attackAnimSpeed : (moving && run) ? runSpeed / walkSpeed : 1f;
        }

        // 왼쪽 클릭은 UI 위가 아닐 때만 (창이 닫혀 있을 때)
        if (!uiOpen && mouse != null && mouse.leftButton.wasPressedThisFrame && ui != null && !ui.IsPointerOverButton(mouse.position.ReadValue())) ui.Swing();

        // 방금 클릭으로 시작된 휘두르기는 같은 프레임에 바로 공격 모션 시작 (딜레이 방지)
        CheckSwingStart();
        if (animator != null && ui != null && ui.IsSwinging) animator.speed = attackAnimSpeed;

        UpdateVisuals();
    }

    void FixedUpdate()
    {
        rb.linearVelocity = move;
    }

    void UpdateVisuals()
    {
        // 좌우로 바라볼 때만 방향 갱신 (위/아래를 볼 때는 마지막 좌우 방향 유지)
        if (Mathf.Abs(Facing.x) > 0.01f) faceRight = Facing.x > 0f;
        bool left = !faceRight;

        if (body != null)
            body.flipX = spriteFacesLeft ? faceRight : left;

        if (ui == null) return;

        bool showHeld = ui.IsSwinging;   // 무기는 공격(휘두르는) 동안에만 보임
        var w = ui.CurrentWeaponSprite;
        if (heldWeapon != null)
        {
            heldWeapon.sprite = w;
            heldWeapon.enabled = w != null && showHeld;
            heldWeapon.flipX = weaponFacesLeft ? !left : left;
            Vector3 pos = new Vector3(left ? -0.35f : 0.35f, 0.15f, 0f);
            // 공격 모션 중이면 그 프레임의 손 위치에 무기 손잡이를 맞춤
            if (w != null && TryGetHandLocal(out Vector3 hand))
            {
                // 무기 스프라이트의 pivot 은 64x64 캔버스의 한 점(기본: 아래 가운데)이라, 그 점에서 손잡이까지의 거리
                float gx = weaponGripPx.x - weaponPivotCanvasPx.x;
                float gy = weaponPivotCanvasPx.y - weaponGripPx.y;
                if (heldWeapon.flipX) gx = -gx;
                float wk = 1f / w.pixelsPerUnit;
                Vector3 sc = heldWeapon.transform.localScale;
                pos = hand - new Vector3(gx * wk * sc.x, gy * wk * sc.y, 0f);

                // 디버그: 공격 중 프레임 0, 6 에서 계산에 쓰인 값을 한 번씩 Console 에 출력
                if (debugHandLog && (curHandFrame == 0 || curHandFrame == 6) && curHandFrame != lastLoggedFrame)
                {
                    lastLoggedFrame = curHandFrame;
                    var bs = body.sprite;
                    Debug.Log($"[hand] frame={curHandFrame} flip={body.flipX} hand={hand} pos={pos} " +
                              $"| body localPos={body.transform.localPosition} localScale={body.transform.localScale} sprite={bs.name} ppu={bs.pixelsPerUnit} pivot={bs.pivot} rect={bs.rect} " +
                              $"| weapon sprite={w.name} ppu={w.pixelsPerUnit} pivot={w.pivot} rect={w.rect} localScale={heldWeapon.transform.localScale} " +
                              $"| attackSpeed={attackAnimSpeed} state={animator.GetCurrentAnimatorStateInfo(0).normalizedTime:F2}");
                }
            }
            else lastLoggedFrame = -1;
            heldWeapon.transform.localPosition = pos;
            // 뒤를 보면 무기가 몸 뒤로
            heldWeapon.sortingOrder = Facing.y > 0f ? -1 : 1;
        }
        var s = ui.CurrentSlashSprite;
        if (heldSlash != null)
        {
            heldSlash.sprite = s;
            heldSlash.enabled = s != null && showHeld;
            heldSlash.flipX = weaponFacesLeft ? !left : left;
            // 이펙트 그림은 무기 그림과 같은 64x64 캔버스라서, 무기와 똑같은 위치에 놓아야 궤적이 무기를 따라감
            if (heldWeapon != null)
                heldSlash.transform.localPosition = heldWeapon.transform.localPosition;
            else
            {
                Vector2 f = Facing * 0.6f;
                heldSlash.transform.localPosition = new Vector3(f.x, f.y + 0.2f, 0f);
            }
            heldSlash.sortingOrder = 2;
        }
    }

    // 휘두르기가 시작/끝나는 순간을 잡아서 공격 모션을 즉시 재생하고, 무기의 휘두르는 시간에 속도를 맞춤
    void CheckSwingStart()
    {
        bool swinging = ui != null && ui.IsSwinging;
        if (swinging && !wasSwinging)
        {
            swingStartTime = Time.time;
            // 전환 설정과 상관없이 걷기 중이든 어디서든 바로 공격 모션 첫 프레임부터 재생
            if (animator != null)
            {
                float dur = swingDurationOverride > 0f ? swingDurationOverride : lastSwingDuration;
                attackAnimSpeed = dur > 0.05f ? attackClipLength / dur : 1f;
                animator.speed = attackAnimSpeed;
                animator.Play(attackStateName, 0, 0f);
            }
        }
        else if (!swinging && wasSwinging)
        {
            // 실제로 걸린 시간을 기억해 두었다가 다음 휘두르기부터 모션 속도를 맞춤
            lastSwingDuration = Time.time - swingStartTime;
        }
        wasSwinging = swinging;
    }

    // 지금 공격 모션의 몇 번째 프레임인지 보고, 그 프레임의 손 위치(Player 기준 로컬 좌표)를 구함
    bool TryGetHandLocal(out Vector3 hand)
    {
        hand = default;
        if (animator == null || body == null || body.sprite == null) return false;
        var info = animator.GetCurrentAnimatorStateInfo(0);
        if (!info.IsName(attackStateName)) return false;

        var table = useOuterHand ? OuterHand : InnerHand;
        int f = Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(info.normalizedTime) * table.Length), 0, table.Length - 1);
        curHandFrame = f;

        // 가져온 스프라이트는 그림이 있는 부분만 잘려 있어서(예: 27x47), 잘린 사각형이 원본 50x50 캔버스의
        // 어디에서 시작하는지(SpriteOrigin)를 더해 pivot 의 캔버스 좌표를 구함
        var sp = body.sprite;
        Vector2 origin = SpriteOrigin[f];
        float pivotCx = origin.x + sp.pivot.x;                         // 캔버스 기준 (왼쪽 위에서 오른쪽으로)
        float pivotCy = origin.y + (sp.rect.height - sp.pivot.y);      // 캔버스 기준 (왼쪽 위에서 아래로)
        // 양손으로 쥐면 두 손의 한가운데에 손잡이를 놓음
        Vector2 hp = twoHanded ? (OuterHand[f] + InnerHand[f]) * 0.5f : table[f];
        float relX = hp.x - pivotCx;                                   // pivot 에서 손까지 (오른쪽이 +)
        float relY = pivotCy - hp.y;                                   // pivot 에서 손까지 (위쪽이 +)
        if (body.flipX) relX = -relX;                                  // 좌우반전은 pivot 을 기준으로 뒤집힘
        float k = 1f / sp.pixelsPerUnit * handScale;

        // 몸 그림 오브젝트의 위치·크기·부모가 어떻든 맞도록: 월드 좌표로 바꾼 뒤 Player 로컬로 변환
        Vector3 world = body.transform.TransformPoint(new Vector3(relX * k, relY * k, 0f));
        hand = transform.InverseTransformPoint(world);
        hand += new Vector3(body.flipX ? -handOffset.x : handOffset.x, handOffset.y, 0f);
        return true;
    }

    // 무기가 내려찍는 순간: 바라보는 방향 앞에 있는 나무나 몹을 때린다
    void OnSwingLanded()
    {
        Vector2 center = (Vector2)transform.position + Facing * hitDistance + new Vector2(0f, 0.3f);
        var hits = Physics2D.OverlapCircleAll(center, hitRadius);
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
            if (tree.Hit(Facing)) ui.AddTree();
        }
        else if (target is WanderMob mob)
        {
            mob.Hit(Facing);
        }
    }

    // Play 중 Scene 창: 공격하는 동안 코드가 계산한 손 위치를 하늘색 점으로 표시 (캐릭터의 실제 손과 비교용)
    void OnDrawGizmos()
    {
        if (Application.isPlaying && TryGetHandLocal(out Vector3 h))
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(transform.TransformPoint(h), 0.08f);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere((Vector2)transform.position + Facing * hitDistance + new Vector2(0f, 0.3f), hitRadius);
    }
}
