using UnityEngine;

// 맵 끝에서 옆 맵으로 가는 자리. 플레이어가 밟으면 바로 옆 맵의 이어진 자리로 옮기고 카메라 범위도 바꾼다.
// 농장 ↔ 위쪽 숲. 메뉴 Tree > Add Forest Map 이 놓음 (ForestMapSetup)
[RequireComponent(typeof(BoxCollider2D))]
public class MapExit : MonoBehaviour
{
    [Header("도착할 곳")]
    [Tooltip("도착하는 높이 (월드 좌표)")]
    [SerializeField] private float arriveY;
    [Tooltip("걸어온 가로 자리를 그대로 이어 가되, 이 범위 안으로")]
    [SerializeField] private Vector2 arriveX;
    [Tooltip("도착하는 맵의 크기 (왼쪽 아래 / 오른쪽 위)")]
    [SerializeField] private Vector2 mapMin;
    [SerializeField] private Vector2 mapMax;

    private void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TopDownPlayer player = other.GetComponentInParent<TopDownPlayer>();
        if (player == null) return;

        Vector2 at = new Vector2(Mathf.Clamp(player.transform.position.x, arriveX.x, arriveX.y), arriveY);
        player.transform.position = at;
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.position = at;

        CameraFollow2D follow = Camera.main != null ? Camera.main.GetComponent<CameraFollow2D>() : null;
        if (follow != null) follow.SetMap(mapMin, mapMax);
    }
}
