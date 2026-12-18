using UnityEngine;

// 플레이어를 부드럽게 따라가고, 맵 밖은 안 보이게 막는다.
public class CameraFollow2D : MonoBehaviour
{
    public Transform target;
    public float smooth = 8f;
    [Tooltip("맵 크기 (월드 좌표, 왼쪽 아래 / 오른쪽 위)")]
    public Vector2 mapMin, mapMax;

    Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (target != null) transform.position = Clamp(target.position);
    }

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 goal = Clamp(target.position);
        transform.position = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-smooth * Time.deltaTime));
    }

    Vector3 Clamp(Vector3 p)
    {
        float h = cam.orthographicSize, w = h * cam.aspect;
        float x = mapMax.x - mapMin.x > 2 * w ? Mathf.Clamp(p.x, mapMin.x + w, mapMax.x - w) : (mapMin.x + mapMax.x) / 2f;
        float y = mapMax.y - mapMin.y > 2 * h ? Mathf.Clamp(p.y, mapMin.y + h, mapMax.y - h) : (mapMin.y + mapMax.y) / 2f;
        return new Vector3(x, y, -10f);
    }
}
