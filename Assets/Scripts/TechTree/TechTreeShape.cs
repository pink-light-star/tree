using System.Collections.Generic;
using UnityEngine;

// 테크 트리 나무 모양 정하기: 가지 굵기(위에 달린 가지가 많을수록 굵게)와 휘는 방향.
// 자리만 넣으면 TechTreePainter 로 나무 한 그루를 그린다.
public class TechTreeShape
{
    public class Link
    {
        public int from;       // 점 번호
        public int to;
        public bool locked;    // 잠긴 기술로 가는 가지
    }

    public readonly List<Vector2> points = new List<Vector2>();   // 도트 칸 단위. 0번 = 줄기가 갈라지는 곳
    public readonly List<Link> links = new List<Link>();
    public Vector2 root;             // 밑동 자리
    public float tipRadius = 1.9f;   // 맨 끝 가지 굵기
    public float slotRadius = 16f;   // 칸 절반 크기 (칸 둘레에 잎을 달 때)

    private float[] radius;

    public void Draw(TechTreePainter painter, Color lockedTint)
    {
        radius = new float[points.Count];
        painter.Clear();

        // 칸 뒤로 삐져나오는 잎 (맨 뒤)
        for (int i = 0; i < links.Count; i++) if (IsTip(links[i].to)) Crown(painter, links[i], i);

        float trunk = Radius(0, 0);
        Roots(painter, trunk);
        painter.Limb(root, new Vector2(0.12f, 1f).normalized, points[0], Vector2.up, trunk * 1.4f, trunk, false, 11);
        painter.Ground(root + new Vector2(0f, -trunk * 0.35f), trunk * 6f, trunk * 1.15f, 5);
        Grow(painter, 0, Vector2.up, false);
        Grow(painter, 0, Vector2.up, true);
        painter.Finish(lockedTint);
    }

    // node 에서 뻗는 가지 모두. twigs = false 면 가지, true 면 그 위의 잔가지와 잎
    private void Grow(TechTreePainter painter, int node, Vector2 dir, bool twigs)
    {
        for (int i = 0; i < links.Count; i++)
        {
            Link link = links[i];
            if (link.from != node) continue;
            Vector2 a = points[node];
            Vector2 b = points[link.to];
            Vector2 straight = (b - a).normalized;
            Vector2 start = (dir * 0.75f + straight * 0.6f).normalized;     // 아래 가지가 뻗던 쪽으로 자연스럽게 이어서
            Vector2 end = (straight + Vector2.up * 0.65f).normalized;       // 끝은 햇빛 쪽(위)으로
            float rb = Radius(link.to, 0);
            float ra = Mathf.Min(rb * 1.35f, Radius(node, 0));
            int seed = 100 + i * 13;

            if (twigs)
            {
                float length = (b - a).magnitude;
                float hidden = Mathf.Min(0.42f, slotRadius / length);       // 칸에 가려지는 부분은 빼고
                float from = node == 0 ? 0.3f : hidden;
                int count = Mathf.Max(1, Mathf.RoundToInt(length * (1f - hidden - from) / 17f));
                painter.Twigs(a, start, b, end, ra, rb, from, 1f - hidden, count, link.locked, seed);
            }
            else
            {
                painter.Limb(a, start, b, end, ra, rb, link.locked, seed);
            }
            Grow(painter, link.to, end, twigs);
        }
    }

    // 맨 끝 칸 둘레에 잎 (칸 뒤에서 자란 것처럼)
    private void Crown(TechTreePainter painter, Link link, int index)
    {
        System.Random random = new System.Random(500 + index);
        float angle = -30f + random.Next(0, 25);
        while (angle < 210f)
        {
            float rad = angle * Mathf.Deg2Rad;
            Vector2 way = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            // 네모난 칸의 가장자리까지
            float edge = slotRadius / Mathf.Max(Mathf.Abs(way.x), Mathf.Abs(way.y));
            Vector2 at = points[link.to] + way * (edge - random.Next(2, 5));
            painter.Bunch(at, way, random.Next(2, 5), random.Next(10, 15), link.locked, random);
            angle += random.Next(24, 52);   // 간격을 들쭉날쭉하게
        }
    }

    private void Roots(TechTreePainter painter, float trunk)
    {
        float[] reach = { -3.4f, 3.6f, -2.1f, 2.2f };
        for (int i = 0; i < reach.Length; i++)
        {
            Vector2 side = new Vector2(Mathf.Sign(reach[i]), 0f);
            Vector2 a = root + new Vector2(side.x * trunk * 0.5f, trunk * 1.5f);
            Vector2 b = root + new Vector2(reach[i] * trunk, i < 2 ? 1f : -1f);
            painter.Limb(a, (side * 0.35f + Vector2.down).normalized, b, (side + Vector2.down * 0.1f).normalized, trunk * 0.75f, 1.2f, false, 40 + i);
        }
    }

    private bool IsTip(int node)
    {
        for (int i = 0; i < links.Count; i++) if (links[i].from == node) return false;
        return true;
    }

    // 위에 달린 가지 굵기를 모은 만큼 굵게 (진짜 나무처럼)
    private float Radius(int node, int step)
    {
        if (radius[node] > 0f) return radius[node];
        float sum = 0f;
        if (step < 50)   // 가지를 실수로 빙 둘러 이었을 때 멈추게
        {
            for (int i = 0; i < links.Count; i++)
            {
                if (links[i].from != node) continue;
                float r = Radius(links[i].to, step + 1);
                sum += r * r;
            }
        }
        radius[node] = sum <= 0f ? tipRadius : Mathf.Sqrt(sum) + 0.35f;
        return radius[node];
    }
}
