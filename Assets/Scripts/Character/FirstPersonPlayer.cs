using UnityEngine;
using UnityEngine.InputSystem;

// 1인칭 이동: WASD 이동 · Shift 달리기 · Space 점프 · 마우스 시점 · 왼쪽 클릭 휘두르기
// 인벤토리/설정 창이 열려 있으면 마우스 커서가 풀리고 움직이지 않는다.
[RequireComponent(typeof(CharacterController))]
public class FirstPersonPlayer : MonoBehaviour
{
    public Transform cameraPivot;
    public GameUIController ui;

    public float walkSpeed = 5f;
    public float runSpeed = 8f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;
    public float mouseSensitivity = 0.12f;
    [Tooltip("나무를 벨 수 있는 거리")]
    public float reach = 3.5f;

    CharacterController cc;
    float pitch;
    float verticalSpeed;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        if (ui != null) ui.SwingLanded += OnSwingLanded;
    }

    void OnDestroy()
    {
        if (ui != null) ui.SwingLanded -= OnSwingLanded;
    }

    void Update()
    {
        bool uiOpen = ui != null && ui.AnyWindowOpen;
        Cursor.lockState = uiOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = uiOpen;

        var kb = Keyboard.current;
        var mouse = Mouse.current;

        if (!uiOpen && mouse != null)
        {
            Vector2 d = mouse.delta.ReadValue() * mouseSensitivity;
            transform.Rotate(0f, d.x, 0f);
            pitch = Mathf.Clamp(pitch - d.y, -85f, 85f);
            cameraPivot.localEulerAngles = new Vector3(pitch, 0f, 0f);
            if (mouse.leftButton.wasPressedThisFrame && ui != null) ui.Swing();
        }

        Vector2 input = Vector2.zero;
        bool run = false, jump = false;
        if (!uiOpen && kb != null)
        {
            if (kb.wKey.isPressed) input.y += 1;
            if (kb.sKey.isPressed) input.y -= 1;
            if (kb.dKey.isPressed) input.x += 1;
            if (kb.aKey.isPressed) input.x -= 1;
            run = kb.leftShiftKey.isPressed;
            jump = kb.spaceKey.wasPressedThisFrame;
        }

        Vector3 move = (transform.right * input.x + transform.forward * input.y);
        if (move.sqrMagnitude > 1f) move.Normalize();
        move *= run ? runSpeed : walkSpeed;

        if (cc.isGrounded)
        {
            verticalSpeed = -2f;   // 땅에 붙어 있게
            if (jump) verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }
        verticalSpeed += gravity * Time.deltaTime;
        move.y = verticalSpeed;
        cc.Move(move * Time.deltaTime);
    }

    // 무기가 내려찍는 순간: 화면 가운데에 있는 나무를 때린다
    void OnSwingLanded()
    {
        if (!Physics.Raycast(cameraPivot.position, cameraPivot.forward, out RaycastHit hit, reach)) return;
        var tree = hit.collider.GetComponentInParent<ChoppableTree>();
        if (tree != null && tree.Hit()) ui.AddTree();
    }
}
