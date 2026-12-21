using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ShopRoomTransition : MonoBehaviour
{
    [SerializeField] private Vector2 cameraPosition = new Vector2(20f, 0f);
    [SerializeField] private Vector2 playerPosition = new Vector2(21f, -4.5f);

    private void Reset()
    {
        // 컴포넌트를 붙일 때 자동으로 Is Trigger 체크
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TopDownPlayer player = other.GetComponentInParent<TopDownPlayer>();
        if (player == null) return;

        // 카메라 이동 (z값은 유지)
        Camera cam = Camera.main;
        if (cam != null)
        {
            if (Camera.main != null)
            {
                var camScript = Camera.main.GetComponent<CameraFollow2D>();
                if (camScript != null)
                {
                    camScript.enabled = false;
                }
            }

            Vector3 camPos = cam.transform.position;
            cam.transform.position = new Vector3(cameraPosition.x, cameraPosition.y, camPos.z);
        }

        // Player 이동
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        player.transform.position = playerPosition;
        if (rb != null)
        {
            rb.position = playerPosition;
            rb.linearVelocity = Vector2.zero;
        }
    }
}