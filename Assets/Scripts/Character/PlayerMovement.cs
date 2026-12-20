using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;

    [Header("Animation")]
    [SerializeField] private Animator animator;          // 비워두면 자신/자식에서 자동으로 찾음
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private bool flipSpriteOnRight = true; // 스프라이트가 왼쪽을 보고 있어서, 오른쪽으로 갈 때 좌우반전

    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");

    private Rigidbody2D rb;
    private Vector2 moveInput;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;       // 탑다운이므로 중력 끄기
        rb.freezeRotation = true;   // 충돌해도 회전하지 않게
        rb.interpolation = RigidbodyInterpolation2D.Interpolate; // 움직임 부드럽게

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    // 스크립트가 꺼지면(상점 열림 등) 그 자리에 바로 멈춤
    private void OnDisable()
    {
        moveInput = Vector2.zero;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (animator != null) animator.SetBool(IsMovingHash, false);
    }

    private void Update()
    {
        ReadInput();
        UpdateAnimation();
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = moveInput * moveSpeed;
    }

    private void ReadInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            moveInput = Vector2.zero;
            return;
        }

        float x = 0f;
        float y = 0f;

        if (keyboard.aKey.isPressed) x -= 1f;
        if (keyboard.dKey.isPressed) x += 1f;
        if (keyboard.sKey.isPressed) y -= 1f;
        if (keyboard.wKey.isPressed) y += 1f;

        // normalized: 대각선 이동이 더 빨라지지 않게
        moveInput = new Vector2(x, y).normalized;
    }

    private void UpdateAnimation()
    {
        bool isMoving = moveInput.sqrMagnitude > 0.01f;

        if (animator != null)
        {
            animator.SetBool(IsMovingHash, isMoving);
        }

        // 좌우로 움직일 때만 방향 갱신 -> 위/아래 이동이나 멈췄을 때는 마지막 방향 유지
        if (flipSpriteOnRight && spriteRenderer != null && Mathf.Abs(moveInput.x) > 0.01f)
            spriteRenderer.flipX = moveInput.x > 0f;
    }
}
