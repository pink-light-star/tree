using UnityEngine;

// 테크 트리의 나무를 도트로 그리는 붓. 줄기·가지·잔가지·잎을 한 장에 이어서 그린다.
// (어디에 무엇을 그릴지는 TechTreeDrawing 이 정함. 자리와 굵기는 모두 도트 칸 단위)
public class TechTreePainter
{
    private const byte Empty = 0, Wood = 1, Leaf = 2, Grass = 3;

    // 나무껍질 색 (밝은 쪽, 보통, 어두운 쪽, 테두리)
    private static readonly Color32 WoodLight = new Color32(173, 109, 56, 255);
    private static readonly Color32 WoodMid = new Color32(143, 82, 50, 255);
    private static readonly Color32 WoodDark = new Color32(118, 58, 28, 255);
    private static readonly Color32 WoodLine = new Color32(84, 44, 34, 255);
    // 잎 색
    private static readonly Color32 LeafLight = new Color32(158, 220, 84, 255);
    private static readonly Color32 LeafMid = new Color32(106, 184, 62, 255);
    private static readonly Color32 LeafDark = new Color32(66, 140, 56, 255);
    private static readonly Color32 LeafLine = new Color32(40, 88, 52, 255);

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
            pixels[i] = new Color32(0, 0, 0, 0);
            kind[i] = Empty;
            depth[i] = 1f;
            dim[i] = false;
        }
    }

    // 휘어진 가지. a 에서 startDir 쪽으로 나와서 endDir 쪽으로 b 에 닿는다. 굵기는 ra → rb
    public void Limb(Vector2 a, Vector2 startDir, Vector2 b, Vector2 endDir, float ra, float rb, bool locked, int seed)
    {
        System.Random random = new System.Random(seed);
        float length = (b - a).magnitude;
        Vector2 c1 = a + startDir * (length * 0.42f);
        Vector2 c2 = b - endDir * (length * 0.38f);
        float phase = (float)random.NextDouble() * 6f;
        float sway = Mathf.Min(1.6f, length * 0.03f);

        int steps = Mathf.Max(2, Mathf.CeilToInt(length * 2.4f));
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            Vector2 tangent = BezierDir(a, c1, c2, b, t);
            Vector2 side = new Vector2(-tangent.y, tangent.x);
            // 자로 그은 것처럼 보이지 않게 살짝 구불구불
            float bend = Mathf.Sin(t * 7f + phase) * sway * Mathf.Sin(t * Mathf.PI);
            float radius = Mathf.Lerp(ra, rb, t) + Mathf.Sin(t * length * 0.33f + phase) * 0.22f;
            Stamp(Bezier(a, c1, c2, b, t) + side * bend, radius, tangent, t * length, locked, seed);
        }
    }

    // 가지 옆에 잔가지와 잎. 굵은 가지일수록 띄엄띄엄
    public void Twigs(Vector2 a, Vector2 startDir, Vector2 b, Vector2 endDir, float ra, float rb, float from, float to, int count, bool locked, int seed)
    {
        System.Random random = new System.Random(seed * 31 + 7);
        float length = (b - a).magnitude;
        Vector2 c1 = a + startDir * (length * 0.42f);
        Vector2 c2 = b - endDir * (length * 0.38f);
        int turn = random.Next(2) == 0 ? 1 : -1;
        for (int i = 0; i < count; i++)
        {
            float t = Mathf.Lerp(from, to, (i + 0.5f + Range(random, -0.25f, 0.25f)) / count);
            Vector2 tangent = BezierDir(a, c1, c2, b, t);
            Vector2 start = Bezier(a, c1, c2, b, t);
            Vector2 grow = Rotate(tangent, turn * Range(random, 40f, 65f));
            turn = -turn;
            float size = Range(random, 9f, 15f);
            Vector2 up = (grow + Vector2.up * 0.7f).normalized;
            Vector2 end = start + (grow + up).normalized * (size + Mathf.Lerp(ra, rb, t));
            Limb(start, grow, end, up, 1.5f, 0.6f, locked, seed + i * 17 + 3);
            Bunch(end, up, random.Next(3, 6), Range(random, 8f, 10.5f), locked, random);
        }
    }

    // 잎 한 뭉치. dir 쪽을 보고 부채처럼 펼쳐진다
    public void Bunch(Vector2 at, Vector2 dir, int count, float size, bool locked, System.Random random)
    {
        for (int i = 0; i < count; i++)
        {
            float spread = count == 1 ? 0f : Mathf.Lerp(-105f, 105f, i / (float)(count - 1));
            Vector2 way = Rotate(dir, spread + Range(random, -14f, 14f));
            float length = size * Range(random, 0.8f, 1.1f) * (1f - Mathf.Abs(spread) / 420f);
            OneLeaf(at, way, length, length * 0.23f, locked);
        }
    }

    // 끝이 뾰족한 잎 한 장 (위쪽 반은 밝게, 가운데 잎맥)
    private void OneLeaf(Vector2 from, Vector2 dir, float length, float half, bool locked)
    {
        Vector2 side = new Vector2(-dir.y, dir.x);
        if (side.y < 0f) side = -side;
        int reach = Mathf.CeilToInt(length + half) + 1;
        int cx = Mathf.RoundToInt(from.x);
        int cy = Mathf.RoundToInt(from.y);
        for (int y = cy - reach; y <= cy + reach; y++)
        {
            for (int x = cx - reach; x <= cx + reach; x++)
            {
                if (!Inside(x, y)) continue;
                Vector2 p = new Vector2(x, y) - from;
                float along = Vector2.Dot(p, dir) / length;
                if (along < 0f || along > 1f) continue;
                float across = Vector2.Dot(p, side);
                float edge = half * Mathf.Sin(Mathf.PI * Mathf.Pow(along, 0.8f)) + 0.35f;
                if (Mathf.Abs(across) > edge) continue;

                Color32 color = LeafMid;
                if (across > edge * 0.2f) color = LeafLight;
                else if (across < -edge * 0.45f) color = LeafDark;
                Put(x, y, Leaf, color, locked);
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
                Color32 color = LeafMid;
                if (y >= high - 1) color = LeafLight;
                else if (y <= bottom + 1 || random.Next(11) == 0) color = LeafDark;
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
                pixels[i] = kind[near] == Wood ? WoodLine : LeafLine;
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
                if (light > 0.38f) color = WoodLight;
                else if (light < -0.42f) color = WoodDark;
                // 굵은 곳에는 나무껍질 결 (가지를 따라 길쭉하게)
                if (radius > 3f)
                {
                    float across = p.x * -tangent.y + p.y * tangent.x;
                    if (Hash(Mathf.FloorToInt(along / 5f), Mathf.RoundToInt(across), seed) % 7 == 0) color = WoodDark;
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

    private static float Range(System.Random random, float min, float max)
    {
        return min + (max - min) * (float)random.NextDouble();
    }

    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        float r = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(r);
        float sin = Mathf.Sin(r);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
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
