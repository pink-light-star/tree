using System.Collections.Generic;
using UnityEngine;

// 테크 트리 나무 모양 정하기: 가지 굵기(위에 달린 가지가 많을수록 굵게)와 휘는 방향.
// 자리만 넣으면 TechTreePainter 로 세계수 한 그루를 그린다 (땅 → 뿌리·줄기 → 가지).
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

    private float[] radius;

    public void Draw(TechTreePainter painter, Color lockedTint)
    {
        radius = new float[points.Count];
        painter.Clear();

        painter.Ground(root + new Vector2(0f, -7f), 58f, 7f, 5);
        WorldTrunk(painter);
        Grow(painter, 0, Vector2.up);
        painter.Finish(lockedTint);
    }

    // node 에서 뻗는 가지 모두
    private void Grow(TechTreePainter painter, int node, Vector2 dir)
    {
        for (int i = 0; i < links.Count; i++)
        {
            Link link = links[i];
            if (link.from != node) continue;
            Vector2 a = points[node];
            Vector2 b = points[link.to];
            Vector2 straight = (b - a).normalized;
            Vector2 start = (dir * 0.35f + straight).normalized;     // 아래 가지가 뻗던 쪽으로 자연스럽게 이어서
            Vector2 end = (straight + Vector2.up * 0.25f).normalized;       // 끝은 햇빛 쪽(위)으로
            float rb = Radius(link.to, 0);
            float ra = Mathf.Min(rb * 1.6f, Radius(node, 0));
            int seed = 100 + i * 13;

            int twigs = (b - a).magnitude > 60f ? 3 : 2;   // 긴 가지에는 잔가지를 더
            painter.Limb(a, start, b, end, ra, rb, link.locked, seed, twigs);
            Grow(painter, link.to, end);
        }
    }

    // 세계수의 몸통: 굵은 줄기 여러 가닥이 꼬이며 올라가고, 아래는 뭉툭한 뿌리로 벌어짐 (게임 나무 밑동처럼)
    private void WorldTrunk(TechTreePainter painter)
    {
        float[] reach = { -25f, 27f, -16f, 15f, -5f, 5f };
        for (int i = 0; i < reach.Length; i++)
        {
            float way = Mathf.Sign(reach[i]);
            Vector2 a = root + new Vector2(way * (4f - i * 0.6f), 16f - i);
            Vector2 b = root + new Vector2(reach[i], -2f - i * 1.2f);
            painter.Limb(a, new Vector2(way * 0.25f, -1f).normalized, b, new Vector2(way, -0.5f).normalized, 5f, 2.6f, false, 40 + i);
        }
        // 뒤쪽 가닥부터 앞쪽 가닥 순서로
        float[] low = { -5f, 5f, -2.5f, 2.5f, 0f };
        float[] high = { -2.5f, 2.5f, -1f, 1f, 0f };
        for (int i = 0; i < low.Length; i++)
        {
            Vector2 a = root + new Vector2(low[i], 2f);
            Vector2 b = points[0] + new Vector2(high[i], 6f);
            painter.Limb(a, new Vector2(-low[i] * 0.01f, 1f).normalized, b, Vector2.up, 6f, 5f, false, 11 + i);
        }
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
                sum += Mathf.Pow(r, 2.7f);
            }
        }
        radius[node] = sum <= 0f ? tipRadius : Mathf.Pow(sum, 1f / 2.7f) + 0.15f;
        return radius[node];
    }
}
