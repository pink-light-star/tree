using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 테크 트리 창의 나무 그림. 칸 자리와 가지(SkillBranch)를 보고 나무 한 그루를 도트로 그린다.
// 씬에서 칸·Fork·Trunk 를 끌어 옮기면 가지가 바로 따라서 휘어진다 (편집 중에도).
[ExecuteAlways]
[RequireComponent(typeof(RawImage))]
public class TechTreeDrawing : MonoBehaviour
{
    [Header("나무 자리")]
    [Tooltip("줄기가 갈라지는 곳")]
    [SerializeField] private RectTransform fork;
    [Tooltip("밑동 (땅에 닿는 곳)")]
    [SerializeField] private RectTransform trunk;

    [Header("모양")]
    [Tooltip("도트 한 칸을 화면 몇 픽셀로")]
    [SerializeField] private int dotSize = 3;
    [Tooltip("맨 끝 가지 굵기 (도트). 아래로 갈수록 알아서 굵어짐")]
    [SerializeField] private float tipRadius = 1.9f;
    [Tooltip("잠긴 기술로 가는 가지와 잎의 색")]
    [SerializeField] private Color lockedTint = new Color(0.72f, 0.68f, 0.64f, 1f);

    private TechTreePainter painter;
    private TechTreeShape shape;
    private Texture2D texture;
    private SkillBranch[] cached;
    private int drawn;         // 마지막으로 그린 모양 (바뀌었을 때만 다시 그림)

    private void OnEnable()
    {
        drawn = 0;
        Redraw();
    }

    private void LateUpdate()
    {
        Redraw();
    }

    private void OnDestroy()
    {
        if (texture == null) return;
        if (Application.isPlaying) Destroy(texture);
        else DestroyImmediate(texture);
    }

    private void Redraw()
    {
        if (fork == null || trunk == null) return;
        Rect area = ((RectTransform)transform).rect;
        int width = Mathf.RoundToInt(area.width / dotSize);
        int height = Mathf.RoundToInt(area.height / dotSize);
        if (width < 8 || height < 8) return;

        SkillBranch[] branches = GetBranches();
        int now = Signature(branches, width, height);
        if (now == drawn && texture != null) return;
        drawn = now;

        if (texture == null || texture.width != width || texture.height != height)
        {
            if (texture != null) DestroyImmediate(texture);
            texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.hideFlags = HideFlags.HideAndDontSave;   // 씬 파일에 저장하지 않음
            painter = null;
        }
        if (painter == null) painter = new TechTreePainter(width, height);

        shape = new TechTreeShape();
        shape.tipRadius = tipRadius;
        shape.slotRadius = 48f / dotSize;
        shape.root = ToDot(trunk, width, height);
        shape.points.Add(ToDot(fork, width, height));
        List<RectTransform> spots = new List<RectTransform>();
        spots.Add(fork);
        foreach (SkillBranch branch in branches)
        {
            if (branch.From == null || branch.To == null) continue;
            TechTreeShape.Link link = new TechTreeShape.Link();
            link.from = Spot(spots, branch.From, width, height);
            link.to = Spot(spots, branch.To, width, height);
            link.locked = branch.Locked;
            shape.links.Add(link);
        }
        shape.Draw(painter, lockedTint);

        texture.SetPixels32(painter.Pixels);
        texture.Apply(false);
        GetComponent<RawImage>().texture = texture;
    }

    private SkillBranch[] GetBranches()
    {
        // 게임 중에는 가지가 늘지 않으니 한 번만 찾기
        if (cached == null || !Application.isPlaying) cached = transform.parent.GetComponentsInChildren<SkillBranch>(true);
        return cached;
    }

    private int Spot(List<RectTransform> spots, RectTransform rect, int width, int height)
    {
        int index = spots.IndexOf(rect);
        if (index >= 0) return index;
        spots.Add(rect);
        shape.points.Add(ToDot(rect, width, height));
        return spots.Count - 1;
    }

    private Vector2 ToDot(RectTransform rect, int width, int height)
    {
        return rect.anchoredPosition / dotSize + new Vector2(width, height) * 0.5f;
    }

    // 자리나 잠김이 하나라도 바뀌면 달라지는 숫자
    private int Signature(SkillBranch[] branches, int width, int height)
    {
        unchecked
        {
            int h = width * 31 + height + dotSize;
            h = h * 31 + tipRadius.GetHashCode();
            h = h * 31 + lockedTint.GetHashCode();
            h = h * 31 + fork.anchoredPosition.GetHashCode();
            h = h * 31 + trunk.anchoredPosition.GetHashCode();
            foreach (SkillBranch branch in branches)
            {
                if (branch == null || branch.From == null || branch.To == null) continue;
                h = h * 31 + branch.From.anchoredPosition.GetHashCode();
                h = h * 31 + branch.To.anchoredPosition.GetHashCode();
                h = h * 31 + (branch.Locked ? 1 : 2);
            }
            return h == 0 ? 1 : h;
        }
    }
}
