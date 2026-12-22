using UnityEngine;
using UnityEngine.UI;

// 두 칸을 잇는 나뭇가지 그림. From 에서 To 까지 늘어나고 돌아간다 (편집 중에도).
// From 은 칸·갈래 아무거나 (RectTransform), To 는 기술 칸이면 잠겼을 때 가지도 어두워진다.
[ExecuteAlways]
public class SkillBranch : MonoBehaviour
{
    [SerializeField] private RectTransform from;
    [SerializeField] private RectTransform to;

    private RectTransform rect;
    private Image image;

    public RectTransform To => to;

    private void Update()
    {
        if (from == null || to == null) return;
        if (rect == null) rect = GetComponent<RectTransform>();

        // 같은 부모 안에서 from → to 로 늘리고 돌리기 (그림의 굵은 쪽이 from)
        Vector2 a = from.anchoredPosition;
        Vector2 b = to.anchoredPosition;
        Vector2 dir = b - a;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        rect.anchoredPosition = a;
        rect.sizeDelta = new Vector2(dir.magnitude, rect.sizeDelta.y);
        rect.localEulerAngles = new Vector3(0f, 0f, angle);

        // 왼쪽으로 뻗을 때 잎이 아래로 가지 않게 뒤집기
        if (angle > 90f || angle < -90f) rect.localScale = new Vector3(1f, -1f, 1f);
        else rect.localScale = Vector3.one;
    }

    public void SetColor(Color color)
    {
        if (image == null) image = GetComponent<Image>();
        image.color = color;
    }
}
