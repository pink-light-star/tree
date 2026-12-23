using UnityEngine;

// 테크 트리의 세계수를 도트로 그리는 붓. 줄기·가지·새잎을 한 장에 이어서 그린다.
// (어디에 무엇을 그릴지는 TechTreeDrawing 이 정함. 자리와 굵기는 모두 도트 칸 단위)
public class TechTreePainter
{
    private const byte Empty = 0, Wood = 1, Grass = 2;

    // 나무껍질 색 (밝은 쪽, 보통, 어두운 쪽, 테두리)
    private static readonly Color32 WoodLight = new Color32(172, 108, 58, 255);
    private static readonly Color32 WoodMid = new Color32(142, 82, 51, 255);
    private static readonly Color32 WoodDark = new Color32(117, 60, 34, 255);
    private static readonly Color32 WoodLine = new Color32(58, 32, 26, 255);
    // 풀밭: 게임의 초록 나무 색 (밝은 쪽, 보통, 어두운 쪽, 테두리)
    private static readonly Color32 GrassLight = new Color32(155, 227, 123, 255);
    private static readonly Color32 GrassMid = new Color32(63, 189, 115, 255);
    private static readonly Color32 GrassDark = new Color32(24, 140, 126, 255);
    private static readonly Color32 GrassLine = new Color32(27, 62, 72, 255);

    // 가지 끝의 연두 잎 (skill_tree2 그림의 잎 색)
    private static readonly Color32 LeafLight = new Color32(203, 245, 120, 255);
    private static readonly Color32 LeafMid = new Color32(153, 229, 80, 255);

    private readonly int width;
    private readonly int height;
    private readonly Color32[] pixels;
    private readonly byte[] kind;
    private readonly float[] depth;    // 가지 한가운데면 0, 가장자리면 1 (겹치면 더 가운데인 쪽이 보임)
    private readonly bool[] dim;       // 잠긴 기술로 가는 부분

    public Color32[] Pixels => pixels;

    public TechTreePainter(int width, int height)
    {
        this.width = width;
        this.height = height;
        pixels = new Color32[width * height];
        kind = new byte[width * height];
        depth = new float[width * height];
        dim = new bool[width * height];
    }

    public void Clear()
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = new Color32(0, 0, 0, 0);   // 투명 (창의 종이 바탕이 보임)
            kind[i] = Empty;
            depth[i] = 1f;
            dim[i] = false;
        }
    }

    // 휘어진 가지. a 에서 startDir 쪽으로 나와서 endDir 쪽으로 b 에 닿는다. 굵기는 ra → rb
    public void Limb(Vector2 a, Vector2 startDir, Vector2 b, Vector2 endDir, float ra, float rb, bool locked, int seed, int twigs = 0)
    {
        System.Random random = new System.Random(seed);
        float length = (b - a).magnitude;
        Vector2 c1 = a + startDir * (length * 0.42f);
        Vector2 c2 = b - endDir * (length * 0.38f);
        float phase = (float)random.NextDouble() * 6f;
        float sway = Mathf.Min(0.7f, length * 0.015f);

        int steps = Mathf.Max(2, Mathf.CeilToInt(length * 2.4f / Mathf.Max(1f, Mathf.Min(ra, rb) / 3f)));   // 굵은 곳은 띄엄띄엄 찍어도 매끈함
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            Vector2 tangent = BezierDir(a, c1, c2, b, t);
            Vector2 side = new Vector2(-tangent.y, tangent.x);
            // 자로 그은 것처럼 보이지 않게 살짝 구불구불
            float bend = Mathf.Sin(t * 7f + phase) * sway * Mathf.Sin(t * Mathf.PI);
            float radius = Mathf.Lerp(ra, rb, t);
            Stamp(Bezier(a, c1, c2, b, t) + side * bend, radius, tangent, t * length, locked, seed);
        }

        // 잔가지: 양쪽에 번갈아, 뻗는 쪽으로 비스듬히 (skill_tree2 그림처럼)
        int way = random.Next(2) == 0 ? 1 : -1;
        for (int i = 0; i < twigs; i++)
        {
            float t = Mathf.Lerp(0.41f, 0.61f, twigs > 1 ? i / (float)(twigs - 1) : 0.5f);
            Vector2 tangent = BezierDir(a, c1, c2, b, t);
            Vector2 side = new Vector2(-tangent.y, tangent.x) * way;
            float radius = Mathf.Lerp(ra, rb, t);
            Twig(Bezier(a, c1, c2, b, t) + side * (radius * 0.6f), (tangent * 0.8f + side).normalized, radius * 0.4f + 6.5f + random.Next(3), random.Next(3) != 0, locked, seed + i);
            way = -way;
        }
    }

    // 끝으로 갈수록 가늘어지는 잔가지. leaf 면 끝에 연두 잎이 달림
    private void Twig(Vector2 from, Vector2 dir, float length, bool leaf, bool locked, int seed)
    {
        int steps = Mathf.CeilToInt(length * 1.5f);
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            Stamp(from + dir * (length * t), Mathf.Lerp(2f, 0.6f, t), dir, t * length, locked, seed);
        }
        if (!leaf) return;
        // 뾰족한 잎: 가운데가 볼록하고 끝이 모임
        Vector2 stem = from + dir * length;
        Vector2 grow = (dir + Vector2.up * 0.6f).normalized;
        Vector2 across = new Vector2(-grow.y, grow.x);
        for (int y = -7; y <= 7; y++)
        {
            for (int x = -7; x <= 7; x++)
            {
                int px = Mathf.RoundToInt(stem.x) + x;
                int py = Mathf.RoundToInt(stem.y) + y;
                float along = (x * grow.x + y * grow.y) / 7f;
                float off = x * across.x + y * across.y;
                if (along < 0f || along > 1f || !Inside(px, py)) continue;
                if (Mathf.Abs(off) > 2.3f * Mathf.Sin(Mathf.Pow(along, 0.65f) * Mathf.PI) + 0.3f) continue;
                Put(px, py, Grass, off * across.y > 0.3f ? LeafLight : LeafMid, locked);
            }
        }
    }

    // 나무 밑 풀밭 (납작한 언덕 + 삐죽한 풀). 밑동 아래쪽을 덮는다
    public void Ground(Vector2 center, float halfWidth, float halfHeight, int seed)
    {
        System.Random random = new System.Random(seed);
        int left = Mathf.FloorToInt(center.x - halfWidth);
        int right = Mathf.CeilToInt(center.x + halfWidth);
        for (int x = left; x <= right; x++)
        {
            float t = (x - center.x) / halfWidth;
            if (Mathf.Abs(t) >= 1f) continue;
            float bulge = halfHeight * Mathf.Sqrt(1f - t * t);
            int blade = random.Next(5) == 0 ? random.Next(2, 5) : random.Next(2);
            int bottom = Mathf.RoundToInt(center.y - bulge);
            int high = Mathf.RoundToInt(center.y + bulge * 0.4f) + blade;
            for (int y = bottom; y <= high; y++)
            {
                if (!Inside(x, y)) continue;
                Color32 color = GrassMid;
                if (y >= high - 1) color = GrassLight;
                else if (y <= bottom + 3) color = GrassDark;
                Put(x, y, Grass, color, false);
            }
        }
    }

    // 테두리를 두르고 잠긴 부분을 어둡게. 마지막에 한 번
    public void Finish(Color lockedTint)
    {
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int i = y * width + x;
                if (kind[i] != Empty) continue;
                int near = Neighbor(x, y);
                if (near < 0) continue;
                pixels[i] = kind[near] == Wood ? WoodLine : GrassLine;
                dim[i] = dim[near];
            }
        }
        for (int i = 0; i < pixels.Length; i++)
        {
            if (!dim[i] || pixels[i].a == 0) continue;
            Color32 c = pixels[i];
            pixels[i] = new Color32((byte)(c.r * lockedTint.r), (byte)(c.g * lockedTint.g), (byte)(c.b * lockedTint.b), 255);
        }
    }

    // ---- 안에서 쓰는 것 ----

    private void Stamp(Vector2 at, float radius, Vector2 tangent, float along, bool locked, int seed)
    {
        int reach = Mathf.CeilToInt(radius) + 1;
        int cx = Mathf.RoundToInt(at.x);
        int cy = Mathf.RoundToInt(at.y);
        for (int y = cy - reach; y <= cy + reach; y++)
        {
            for (int x = cx - reach; x <= cx + reach; x++)
            {
                if (!Inside(x, y)) continue;
                Vector2 p = new Vector2(x, y) - at;
                float d = p.magnitude / Mathf.Max(0.5f, radius);
                if (d > 1f) continue;
                int i = y * width + x;
                if (kind[i] == Wood && depth[i] <= d) continue;
                depth[i] = d;

                // 빛은 오른쪽 위에서
                float light = (p.x * 0.6f + p.y * 0.8f) / Mathf.Max(0.5f, radius);
                Color32 color = WoodMid;
                if (light > 0.55f && radius > 1.4f) color = WoodLight;
                else if (light < -0.5f && radius > 1.4f) color = WoodDark;
                // 굵은 곳에는 나무껍질 결 (가지를 따라 길쭉하게)
                if (radius > 3f)
                {
                    float across = p.x * -tangent.y + p.y * tangent.x;
                    if (Hash(Mathf.FloorToInt(along / 5f), Mathf.RoundToInt(across), seed) % 12 == 0) color = WoodDark;
                }
                kind[i] = Empty;
                Put(x, y, Wood, color, locked);
            }
        }
    }

    private void Put(int x, int y, byte what, Color32 color, bool locked)
    {
        int i = y * width + x;
        pixels[i] = color;
        kind[i] = what;
        dim[i] = locked;
    }

    private int Neighbor(int x, int y)
    {
        if (x > 0 && kind[y * width + x - 1] != Empty) return y * width + x - 1;
        if (x < width - 1 && kind[y * width + x + 1] != Empty) return y * width + x + 1;
        if (y > 0 && kind[(y - 1) * width + x] != Empty) return (y - 1) * width + x;
        if (y < height - 1 && kind[(y + 1) * width + x] != Empty) return (y + 1) * width + x;
        return -1;
    }

    private bool Inside(int x, int y)
    {
        return x >= 0 && y >= 0 && x < width && y < height;
    }

    private static int Hash(int a, int b, int seed)
    {
        unchecked
        {
            int h = a * 73856093 ^ b * 19349663 ^ seed * 83492791;
            h ^= h >> 13;
            h *= 1274126177;
            return (h ^ (h >> 16)) & 0x7fffffff;
        }
    }

    private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
    {
        float u = 1f - t;
        return a * (u * u * u) + b * (3f * u * u * t) + c * (3f * u * t * t) + d * (t * t * t);
    }

    private static Vector2 BezierDir(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
    {
        float u = 1f - t;
        Vector2 dir = (b - a) * (u * u) + (c - b) * (2f * u * t) + (d - c) * (t * t);
        if (dir.sqrMagnitude < 0.0001f) return Vector2.up;
        return dir.normalized;
    }
}
