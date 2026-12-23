using UnityEngine;

// 창 크기나 화면 비율이 달라도 보이는 범위를 똑같이 맞춤.
// 가로 viewSize.x 칸, 세로 viewSize.y 칸보다 넓게는 절대 안 보여 줌 (상점 방 바깥이 보이지 않게).
// 16:9 가 아닌 화면(맥북 16:10 등)에서는 남는 쪽을 조금 덜 보여 주고 화면을 꽉 채움.
[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(-100)]   // CameraFollow2D 가 맵 끝을 계산하기 전에
public class CameraViewSize : MonoBehaviour
{
    [Tooltip("가장 넓게 보이는 범위 (칸). 1920x1080 에서 딱 이만큼 보임")]
    [SerializeField] private Vector2 viewSize = new Vector2(20f, 11.25f);

    private Camera cam;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        Fit();
    }

    private void Update()
    {
        Fit();
    }

    private void Fit()
    {
        cam.orthographicSize = Mathf.Min(viewSize.y, viewSize.x / cam.aspect) / 2f;
    }
}
