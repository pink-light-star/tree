using UnityEngine;
using UnityEngine.InputSystem;

// 위에서 내려다보는 농장 화면의 플레이어.
// WASD/방향키 이동 · Shift 달리기 · 왼쪽 클릭/Space 휘두르기 (바라보는 방향 앞을 때림)
[RequireComponent(typeof(Rigidbody2D))]
public class TopDownPlayer : MonoBehaviour
{
    public GameUIController ui;
    [Tooltip("몸 그림. 비워 두면 \"Body\" 자식이나 첫 SpriteRenderer 를 자동으로 찾음")]
    public SpriteRenderer body;
    [Tooltip("손에 든 무기 (UI 와 같은 aseprite 애니메이션 프레임을 보여 줌)")]
    public SpriteRenderer heldWeapon;
    public SpriteRenderer heldSlash;
    [Tooltip("무기를 들고만 있을 때 자루 위에 얹는 손 (Animator 가 없을 때)")]
    public SpriteRenderer[] heldHands;

    // 두 가지 방식이 같이 들어 있음 (통합본):
    //  - Animator 가 있으면 (박채완 님 Main 씬: Player.controller) → Animator 로 걷기·공격 모션, 공격 모션의 손에 무기를 붙임
    //  - Animator 가 없으면 (Farm 씬: PlayerAnimation 이 그림을 넘김) → 무기 위치는 weaponOffset, 걸을 때 통통 튐
    [Header("Animation")]
    [Tooltip("비워두면 body 에서 자동으로 찾음. 파라미터: IsMoving (Bool). 없으면 PlayerAnimation 방식으로 동작")]
    public Animator animator;
    [Tooltip("원본 스프라이트가 왼쪽을 보고 있으면 체크 (오른쪽으로 갈 때 좌우반전)")]
    public bool spriteFacesLeft = true;

    public float walkSpeed = 4f;
    public float runSpeed = 6.5f;
    [Tooltip("휘두를 때 앞쪽 판정 거리 / 크기 (칸)")]
    public float hitDistance = 1.2f;
    public float hitRadius = 1.2f;
    [Tooltip("캐릭터가 보이는 옆쪽 타점을 몇 배로 크게 할지 (위·아래 타점은 Hit Radius 그대로)")]
    public float sideHitScale = 1.4f;

    public Vector2 Facing { get; private set; } = Vector2.down;
    // 마지막으로 바라본 좌우 방향 (대각선·위·아래로 갈 때도 입력의 좌우를 따름). PlayerAnimation 이 걷는 그림을 뒤집을 때 씀
    public bool FacingRight => faceRight;
    [Tooltip("걸을 때 몸을 통통 튀게 (Animator 가 없고 걷는 그림이 없을 때만 켜기)")]
    public bool bobWhenWalking = true;
    [Tooltip("손에 든 무기 위치 미세 조정 (Animator 가 없을 때, 칸 단위, 오른쪽을 볼 때 기준). 0 = 몸과 무기를 그린 그대로 캔버스 가운데끼리 맞춤")]
    public Vector2 weaponOffset = Vector2.zero;
    // 공격 자세 그림을 보여 주는 중인지 (그동안 PlayerAnimation 은 쉼)
    public bool ShowingAttack { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsRunning { get; private set; }

    // 발이 땅에 닿을 때마다 (true = 달리는 중). 발소리가 이걸 들음 (PlayerFootsteps)
    public event System.Action<bool> Stepped;

    [Header("Attack hand tracking (공격 모션의 손에 무기 붙이기)")]
    [Tooltip("Animator 에서 공격 상태의 이름")]
    public string attackStateName = "Attack";
    [Tooltip("Animator 에서 가만히 서 있는 상태의 이름 (전기톱을 끌 때 돌아감)")]
    public string idleStateName = "Idle";
    [Tooltip("장착한 무기 이름(GameUIController 의 Weapons > Display Name)에 이 글자가 들어 있으면 무기를 좌우반전. 대소문자 무시")]
    public string[] flipWeaponKeywords = { "great", "대형", "그레이트" };
    [Tooltip("체크: 양손으로 쥠 (두 손의 가운데에 손잡이). 해제하면 아래 Use Outer Hand 로 한 손만")]
    public bool twoHanded = true;
    [Tooltip("한 손으로 쥘 때: 체크=바깥쪽(앞으로 뻗는) 손, 해제=몸쪽 손")]
    public bool useOuterHand = true;
    [Tooltip("무기가 몸보다 위에 그려지는 정도 (Order in Layer 가 몸보다 이만큼 큼). 이펙트는 +1. 나무 등에 가려지면 더 키우세요")]
    public int weaponLayerAbove = 10;
    [Tooltip("공격 중 무기를 손잡이(두 손의 가운데)를 축으로 아래로 기울이는 각도(도). 0=그림 그대로, 15~25 정도가 자연스러움. 음수면 위로")]
    public float weaponTiltDown = 15f;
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
    [Tooltip("체크: 무기를 휘두르는 시간을 공격 모션 길이(Attack Clip Length)에 맞춤 = 공속이 모션과 똑같아짐")]
    public bool syncSwingToAnimation = true;
    [Tooltip("휘두르는 베기 이펙트가 재생되는 시간(초). 클수록 이펙트가 느려짐. 0 = 원래 속도")]
    public float slashDuration = 0.6f;
    [Tooltip("체크: 베기 이펙트가 휘두르기 끝(내리치는 순간)에 끝나도록 늦게 시작. 해제하면 휘두르기 시작과 동시에")]
    public bool slashEndsAtLanding = true;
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
    bool wasLoopOn;
    Rigidbody2D rb;
    Vector2 move;
    float walkBob;
    Vector2 knockDir;          // 튕겨 나가는 방향
    float knockDistance, knockSeconds, knockTime;   // knockTime < knockSeconds 인 동안 튕겨 나가는 중
    int stepCount = -1;   // 지금까지 디딘 걸음 (-1 = 서 있음)
    bool faceRight;   // 마지막으로 바라본 좌우 방향 (위/아래로 갈 때도 유지)

    // 바라보는 방향 바꾸기 (컷신·테스트용)
    public void Face(Vector2 dir) { if (dir.sqrMagnitude > 0f) Facing = dir.normalized; }

    public bool IsKnocked => knockTime < knockSeconds;

    // 뒤로 튕겨 나가기: distance 칸을 seconds 초 동안 (처음에 빠르고 점점 느리게). 그동안은 걷지 못함
    public void Knock(Vector2 dir, float distance, float seconds)
    {
        knockDir = dir.normalized;
        knockDistance = distance * Mathf.Clamp01(1f - SkillTree.Bonus(SkillStat.Steady) / 100f);   // 버티기 기술
        knockSeconds = Mathf.Max(0.02f, seconds);
        knockTime = 0f;
    }

    void Awake()
    {
        // 씬에 없으면 발소리를 붙여 줌
        if (GetComponent<PlayerFootsteps>() == null) gameObject.AddComponent<PlayerFootsteps>();
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        // 이름이 "Body" 인 자식을 우선 사용, 없으면 그림자·무기·이펙트를 뺀 첫 SpriteRenderer
        var bodyChild = body == null ? transform.Find("Body") : null;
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
        // 시작할 때 바라보는 좌우 방향: Animator 그림은 왼쪽, Farm 씬(Animator 없음)은 오른쪽 (예전 동작 그대로)
        faceRight = animator == null;
        // 공속 = 공격 모션 길이: 무기를 휘두르는 시간과 이펙트 재생 시간을 여기서 정함
        // (Animator 가 있을 때만. Farm 씬처럼 Animator 가 없으면 무기마다 정한 속도 그대로)
        if (ui != null && animator != null && syncSwingToAnimation)
        {
            ui.swingDuration = attackClipLength;
            ui.slashDuration = slashDuration;
            // 이펙트가 무기가 내리치는 순간(휘두르기 끝)에 끝나도록 늦게 시작
            ui.slashDelay = slashEndsAtLanding ? Mathf.Max(0f, attackClipLength - slashDuration) : 0f;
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
        // 전기톱이 켜져 있는 동안도 제자리 (움직이지 못함)
        if (ui != null && (ui.IsSwinging || ui.IsLoopOn)) move = Vector2.zero;
        if (IsKnocked) move = Vector2.zero;
        move *= run ? runSpeed * SkillTree.Multiplier(SkillStat.RunSpeed) : walkSpeed * SkillTree.Multiplier(SkillStat.WalkSpeed);
        if (ui != null) move *= ui.EquippedMoveSpeed;   // 전기톱처럼 무거운 무기를 들면 느려짐

        bool moving = move.sqrMagnitude > 0.01f;
        IsMoving = moving;
        IsRunning = moving && run;
        if (moving)
        {
            // 4방향으로 바라봄
            Facing = Mathf.Abs(move.x) > Mathf.Abs(move.y) ? new Vector2(Mathf.Sign(move.x), 0f) : new Vector2(0f, Mathf.Sign(move.y));
            // 좌우 입력이 있으면 대각선(왼쪽 위 등)에서도 그쪽을 봄. 위·아래로만 갈 때는 마지막 좌우 방향 유지
            if (Mathf.Abs(move.x) > 0.01f) faceRight = move.x > 0f;
            walkBob += Time.deltaTime * (run ? 16f : 11f);
            // 통통 튀는 몸이 바닥에 내려올 때 (sin 이 0) 한 걸음
            int step = Mathf.FloorToInt(walkBob / Mathf.PI);
            if (step != stepCount) { stepCount = step; Stepped?.Invoke(run); }
        }
        else { walkBob = 0f; stepCount = -1; }

        if (ui != null) ui.AimDirection = Facing;   // 위·아래·옆 이펙트 고르기

        // 지난 프레임에 (Space 등으로) 시작된 휘두르기가 있으면 먼저 반영
        CheckSwingStart();

        // 애니메이션: 움직일 때만 걷기, 달리면 조금 빠르게 재생, 휘두르는 동안은 무기 속도에 맞춤
        if (animator != null)
        {
            animator.SetBool(IsMovingHash, moving);
            bool swingingNow = ui != null && ui.IsSwinging;
            bool loopOnNow = ui != null && ui.IsLoopOn;
            // 전기톱이 켜져 있으면 공격 모션 첫 프레임에서 멈춤 (속도 0)
            animator.speed = loopOnNow ? 0f : swingingNow ? attackAnimSpeed : (moving && run) ? runSpeed / walkSpeed : 1f;
        }

        // 왼쪽 클릭은 UI 위가 아닐 때만 (창이 닫혀 있을 때)
        if (!uiOpen && mouse != null && ui != null && (mouse.leftButton.wasPressedThisFrame || (ui.HoldToAttack && mouse.leftButton.isPressed)) && !ui.IsPointerOverButton(mouse.position.ReadValue())) ui.Swing();

        // 방금 클릭으로 시작된 휘두르기는 같은 프레임에 바로 공격 모션 시작 (딜레이 방지)
        CheckSwingStart();
        if (animator != null && ui != null && ui.IsSwinging) animator.speed = attackAnimSpeed;

        UpdateVisuals();
    }

    void FixedUpdate()
    {
        if (IsKnocked)
        {
            float middle = Mathf.Min(1f, (knockTime + Time.fixedDeltaTime * 0.5f) / knockSeconds);
            rb.linearVelocity = knockDir * (2f * knockDistance / knockSeconds * (1f - middle));
            knockTime += Time.fixedDeltaTime;
            return;
        }
        rb.linearVelocity = move;
    }

    void UpdateVisuals()
    {
        if (animator == null) { UpdateVisualsSimple(); return; }

        // 좌우 방향(faceRight)은 Update 에서 이동 입력의 좌우로 정함 (대각선 포함)
        bool left = !faceRight;

        if (body != null)
            body.flipX = spriteFacesLeft ? faceRight : left;

        if (ui == null) return;

        bool showHeld = ui.IsSwinging || ui.IsLoopOn;   // 무기는 공격(휘두르는) 동안, 전기톱은 켜져 있는 동안만 보임
        var w = ui.CurrentWeaponSprite;
        if (heldWeapon != null)
        {
            heldWeapon.sprite = w;
            heldWeapon.enabled = w != null && showHeld;
            // 무기마다 그림 방향이 다를 수 있어서, 이름에 키워드(great 등)가 들어 있는 무기는 한 번 더 뒤집음
            heldWeapon.flipX = (weaponFacesLeft ? !left : left) ^ WeaponNeedsFlip();
            Vector3 pos = new Vector3(left ? -0.35f : 0.35f, 0.15f, 0f);
            float tilt = 0f;   // 무기 기울기(도). 바라보는 방향의 끝이 아래로 내려가게
            // 공격 모션 중이면 그 프레임의 손 위치에 무기 손잡이를 맞춤
            if (w != null && TryGetHandLocal(out Vector3 hand))
            {
                tilt = faceRight ? -weaponTiltDown : weaponTiltDown;
                // 무기 스프라이트의 pivot 은 64x64 캔버스의 한 점(기본: 아래 가운데)이라, 그 점에서 손잡이까지의 거리
                float gx = weaponGripPx.x - weaponPivotCanvasPx.x;
                float gy = weaponPivotCanvasPx.y - weaponGripPx.y;
                if (heldWeapon.flipX) gx = -gx;
                float wk = 1f / w.pixelsPerUnit;
                Vector3 sc = heldWeapon.transform.localScale;
                // 손잡이(손 위치)를 축으로 기울이므로, 손잡이까지의 거리도 같은 각도로 돌려서 빼 줌
                Vector3 grip = Quaternion.Euler(0f, 0f, tilt) * new Vector3(gx * wk * sc.x, gy * wk * sc.y, 0f);
                pos = hand - grip;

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
            heldWeapon.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            // 무기는 항상 플레이어에 붙은 모든 그림(몸·손·그림자 등)보다 위에 그려짐
            if (body != null) heldWeapon.sortingLayerID = body.sortingLayerID;
            heldWeapon.sortingOrder = TopBodyOrder() + weaponLayerAbove;
        }
        var s = ui.CurrentSlashSprite;
        if (heldSlash != null)
        {
            heldSlash.sprite = s;
            heldSlash.enabled = s != null;   // 이펙트는 UI 가 재생하는 동안만 나오므로 별도 조건 없음 (끝날 때 잘리지 않게)
            heldSlash.flipX = weaponFacesLeft ? !left : left;
            // 이펙트 그림은 무기 그림과 같은 64x64 캔버스라서, 무기와 똑같은 위치에 놓아야 궤적이 무기를 따라감
            if (heldWeapon != null)
            {
                heldSlash.transform.localPosition = heldWeapon.transform.localPosition;
                heldSlash.transform.localRotation = heldWeapon.transform.localRotation;   // 무기와 같이 기울임
            }
            else
            {
                Vector2 f = Facing * 0.6f;
                heldSlash.transform.localPosition = new Vector3(f.x, f.y + 0.2f, 0f);
            }
            if (body != null) heldSlash.sortingLayerID = body.sortingLayerID;
            heldSlash.sortingOrder = TopBodyOrder() + weaponLayerAbove + 1;   // 이펙트는 무기 위
        }
    }

    const float ArtPixelsPerUnit = 32f;   // 캐릭터·무기 그림: 32픽셀 = 1칸
    const float BodyCanvasHeight = 50f;   // 캐릭터 그림 캔버스 높이

    // Animator 가 없을 때 (Farm 씬): 무기는 늘 손에. 공격할 때는 몸도 무기와 같은 번호의 프레임을 보여 줌
    void UpdateVisualsSimple()
    {
        bool left = !faceRight;   // 대각선(왼쪽 위 등)에서도 이동 입력의 좌우를 따름
        if (body != null)
        {
            // 공격 자세 (전기톱은 서 있을 때만, 걸을 때는 걷는 그림)
            Sprite attackBody = ui != null && !IsMoving ? ui.CurrentAttackBody : null;
            ShowingAttack = attackBody != null;
            if (ShowingAttack) body.sprite = attackBody;
            // 공격 그림은 왼쪽을 보고 그려져 있음
            body.flipX = ShowingAttack ? !left : left;
            // 걸을 때 통통 튀는 느낌 (그림이 아직 없어서)
            if (bobWhenWalking) body.transform.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(walkBob)) * 0.08f, 0f);
        }
        if (ui == null) return;

        var w = ui.CurrentWeaponSprite;
        if (heldWeapon != null)
        {
            heldWeapon.sprite = w;
            heldWeapon.enabled = w != null;
            // 들고만 있을 때는 날이 앞(바라보는 쪽)으로 가게 앞쪽 손에, 공격할 때는 몸 그림과 짝이 맞게
            bool carrying = ui.IsCarrying;
            bool bladeOut = carrying && ui.CarryBladeOut;
            heldWeapon.flipX = bladeOut || (!carrying && ui.WeaponFacesLeft) ? !left : left;
            // 날이 바깥을 보게: 뒤집은 그림을 앞으로 90도 돌림 (90도라서 도트가 안 뭉개짐)
            Quaternion turn = Quaternion.Euler(0f, 0f, !bladeOut ? 0f : left ? 90f : -90f);
            heldWeapon.transform.localRotation = turn;
            Vector2 hold = carrying ? weaponOffset + ui.CarryOffset : weaponOffset;
            // 몸과 무기는 캔버스 가운데끼리 겹치게 그려져 있음. 무기 기준점(캔버스 아래 가운데)에서 가운데까지를 빼 줌
            float bodyCenter = BodyCanvasHeight * 0.5f / ArtPixelsPerUnit;
            Vector3 toCenter = turn * new Vector3(0f, ui.WeaponCanvasSize * 0.5f / ArtPixelsPerUnit, 0f);   // 기준점 → 무기 캔버스 가운데
            heldWeapon.transform.localPosition = new Vector3(left ? -hold.x : hold.x, bodyCenter + hold.y, 0f) - toCenter;
            heldWeapon.sortingOrder = 1;   // 뒷모습 그림이 없어서 위를 볼 때도 항상 몸 앞에
        }
        PlaceHands(left);
        var s = ui.CurrentSlashSprite;
        if (heldSlash != null)
        {
            heldSlash.sprite = s;
            heldSlash.enabled = s != null;
            // 옆 이펙트만 좌우로 뒤집음 (위·아래는 그린 그대로)
            bool mirror = ui.EffectIsSide && left;
            heldSlash.flipX = ui.EffectIsSide && (ui.EffectFacesLeft ? !left : left);
            Vector2 o = ui.EffectOffset;   // 무기마다 정한 자리 (오른쪽을 볼 때 기준)
            heldSlash.transform.localPosition = new Vector3(mirror ? -o.x : o.x, o.y, 0f);
            heldSlash.sortingOrder = ui.EffectIsUp ? -1 : 2;   // 위쪽 이펙트는 몸 뒤에서
            ShowSlashInFront(s != null && !ui.EffectIsSide && !ui.EffectIsUp);
        }
    }

    // 아래로 벨 때는 앞에 있는 나무가 이펙트를 가리므로, 이펙트만 플레이어 묶음에서 꺼내 맨 앞에 그림
    private UnityEngine.Rendering.SortingGroup slashFront;
    private void ShowSlashInFront(bool front)
    {
        if (slashFront == null)
        {
            if (!front) return;
            slashFront = heldSlash.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
            slashFront.sortAtRoot = true;
            slashFront.sortingLayerID = heldSlash.sortingLayerID;
            slashFront.sortingOrder = 5;
        }
        slashFront.enabled = front;
    }

    // 서기·걷기 그림에는 손이 없어서, 무기 자루 위에 손을 얹어 쥔 것처럼 보이게
    void PlaceHands(bool left)
    {
        if (heldHands == null) return;
        Vector2[] at = ui.CarryHands;
        for (int i = 0; i < heldHands.Length; i++)
        {
            SpriteRenderer hand = heldHands[i];
            if (hand == null) continue;
            hand.enabled = at != null && i < at.Length && hand.sprite != null;
            if (!hand.enabled) continue;
            Vector3 center = new Vector3(left ? -at[i].x : at[i].x, BodyCanvasHeight * 0.5f / ArtPixelsPerUnit + at[i].y, 0f);
            hand.transform.localPosition = center - hand.sprite.bounds.center;
            hand.sortingOrder = 2;
        }
    }

    // 몸이 숨 쉬거나 걸으며 내려간 만큼 무기와 손도 내림 (PlayerAnimation 이 그림을 고른 뒤 부름)
    public void LowerHeld(float pixels)
    {
        Vector3 down = new Vector3(0f, pixels / ArtPixelsPerUnit, 0f);
        if (heldWeapon != null) heldWeapon.transform.localPosition -= down;
        if (heldHands == null) return;
        foreach (SpriteRenderer hand in heldHands)
            if (hand != null && hand.enabled) hand.transform.localPosition -= down;
    }

    // 공격 모션을 멈추고 서 있는 모션으로 즉시 돌아감.
    // Idle 상태 이름이 Animator 와 달라도 되도록, 찾지 못하면 Animator 를 기본 상태(Layer Default State)로 되돌림
    void ReturnToIdle()
    {
        if (animator == null) return;
        animator.speed = 1f;
        if (animator.HasState(0, Animator.StringToHash(idleStateName)))
        {
            animator.Play(idleStateName, 0, 0f);
        }
        else
        {
            animator.Rebind();
            animator.Update(0f);
        }
    }

    // 대형 도끼·전기톱은 그림 방향이 다른 무기와 반대라 항상 뒤집음 (Inspector 의 키워드 목록과 별개로 코드에 고정)
    static readonly string[] BuiltinFlipKeywords = { "great", "대형", "그레이트", "chainsaw", "전기톱" };

    bool WeaponNeedsFlip()
    {
        if (ui == null || ui.Equipped < 0) return false;
        if (ui.EquippedFlip) return true;   // GameUIController > Weapons 에서 직접 체크한 경우
        string n = ui.EquippedName ?? "";   // 무기 이름 + 그림 파일 이름
        foreach (var k in BuiltinFlipKeywords)
            if (n.IndexOf(k, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (flipWeaponKeywords != null)
            foreach (var k in flipWeaponKeywords)
                if (!string.IsNullOrEmpty(k) && n.IndexOf(k, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    // 플레이어에 붙은 그림(무기·이펙트 제외) 중 가장 높은 Order in Layer
    // (직접 올려 둔 값이나 가져온 캐릭터의 레이어가 높아도 무기가 그 위에 오도록)
    SpriteRenderer[] bodyRenderers;
    int TopBodyOrder()
    {
        if (bodyRenderers == null)
            bodyRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        int top = int.MinValue;
        foreach (var sr in bodyRenderers)
        {
            if (sr == null || sr == heldWeapon || sr == heldSlash) continue;
            if (sr.sortingOrder > top) top = sr.sortingOrder;
        }
        return top == int.MinValue ? 0 : top;
    }

    // 휘두르기가 시작/끝나는 순간을 잡아서 공격 모션을 즉시 재생하고, 무기의 휘두르는 시간에 속도를 맞춤
    void CheckSwingStart()
    {
        // 전기톱(켜고 끄는 무기): 켜면 공격 모션의 첫 프레임(무기를 드는 자세)에서 멈추고, 끄면 Idle 로 돌아감
        bool loopOn = ui != null && ui.IsLoopOn;
        if (animator != null)
        {
            if (loopOn && !wasLoopOn)
            {
                animator.speed = 1f;
                animator.Play(attackStateName, 0, 0f);
                animator.Update(0f);    // 첫 프레임 자세를 바로 반영
                animator.speed = 0f;    // 그 자세에서 멈춤
            }
            else if (!loopOn && wasLoopOn)
            {
                ReturnToIdle();
            }
        }
        wasLoopOn = loopOn;

        bool swinging = ui != null && ui.IsSwinging;
        // 무기를 해제하거나 바꿔서 휘두르기가 중간에 끊겼는데 공격 모션만 남아 있으면 바로 Idle 로
        if (animator != null && ui != null && !swinging && !loopOn)
        {
            var st = animator.GetCurrentAnimatorStateInfo(0);
            if (st.IsName(attackStateName) && st.normalizedTime < 0.9f && !wasSwinging)
            {
                ReturnToIdle();
            }
        }
        if (swinging && !wasSwinging)
        {
            swingStartTime = Time.time;
            // 전환 설정과 상관없이 걷기 중이든 어디서든 바로 공격 모션 첫 프레임부터 재생
            if (animator != null)
            {
                // 휘두르는 시간을 모션 길이에 맞춰 두었으면 모션은 원래 속도(1배)로 재생
                float dur = (ui != null && ui.swingDuration > 0f) ? ui.swingDuration
                          : swingDurationOverride > 0f ? swingDurationOverride : lastSwingDuration;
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

    // 캐릭터가 보이는 쪽 (왼쪽 또는 오른쪽)
    Vector2 SideDir => faceRight ? Vector2.right : Vector2.left;
    float SideRadius => hitRadius * sideHitScale * SkillTree.Multiplier(SkillStat.HitRange, HeldIndex);
    float FrontRadius => hitRadius * SkillTree.Multiplier(SkillStat.HitRange, HeldIndex);
    int HeldIndex => ui != null ? ui.Equipped : -1;   // 무기 전용 기술용
    Vector2 HitCenter(Vector2 dir) => (Vector2)transform.position + dir * hitDistance + new Vector2(0f, 0.3f);

    // 무기가 내려찍는 순간 (모든 무기 · 맨손):
    //   캐릭터가 보이는 옆쪽은 항상 크게 때리고, 위·아래를 보고 있으면 그쪽도 하나 더 때린다.
    //   타점마다 가장 가까운 것 하나씩. 같은 나무를 한 번에 두 번 때리지는 않음
    void OnSwingLanded()
    {
        // 첫 타점에서 무기가 부서져도 두 번째 타점까지는 그 무기로 때림
        int attack = ui.EquippedAttack;   // 무기 공격력 + 기술
        int tier = ui.EquippedTier;
        bool vertical = Mathf.Abs(Facing.y) > 0.5f;
        Vector2 side = SideDir, front = Facing;

        Component frontTarget = vertical ? FindTarget(HitCenter(front), FrontRadius, null) : null;
        Component sideTarget = FindTarget(HitCenter(side), SideRadius, frontTarget);
        if (frontTarget != null) HitTarget(frontTarget, front, attack, tier);
        if (sideTarget != null) HitTarget(sideTarget, side, attack, tier);
    }

    // 타점 안에서 가장 가까운 나무나 몹 (skip 은 빼고)
    Component FindTarget(Vector2 center, float radius, Component skip)
    {
        float best = float.MaxValue;
        Component target = null;
        foreach (var h in Physics2D.OverlapCircleAll(center, radius))
        {
            Component c = h.GetComponentInParent<FarmTree>();
            if (c == null) c = h.GetComponentInParent<WanderMob>();
            if (c is FarmTree ft && ft.Felled) continue;   // 그루터기는 건너뜀
            if (c == null || c == skip) continue;
            float d = ((Vector2)c.transform.position - center).sqrMagnitude;
            if (d < best) { best = d; target = c; }
        }
        return target;
    }

    void HitTarget(Component target, Vector2 dir, int attack, int tier)
    {
        if (target is FarmTree tree)
        {
            // 공격력만큼 나무 체력이 깎임. 무기 단계가 나무 단계보다 낮으면 튕김
            bool critical = SkillTree.Lucky(SkillStat.CritChance, HeldIndex);   // 급소: 공격력 2배
            bool felled = tree.Strike(dir, critical ? attack * 2 : attack, tier, critical) == FarmTree.StrikeResult.Felled;
            // 나무 추가 획득 기술
            if (felled)
            {
                int wood = 1 + Mathf.Max(0, Mathf.RoundToInt(SkillTree.Bonus(SkillStat.TreeGain)));
                if (SkillTree.Lucky(SkillStat.LuckyTree)) wood *= 2;
                ui.AddTrees(wood);
                ui.EarnCoins(tree.coins);   // 코인 획득 기술이 붙음
                ui.WearWeapon();            // 내구도가 있는 무기(전기톱)는 1 줄어듦
            }
        }
        else if (target is WanderMob mob)
        {
            mob.Hit(dir);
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
        Gizmos.DrawWireSphere(HitCenter(SideDir), SideRadius);
        if (Mathf.Abs(Facing.y) > 0.5f) Gizmos.DrawWireSphere(HitCenter(Facing), FrontRadius);
    }
}
