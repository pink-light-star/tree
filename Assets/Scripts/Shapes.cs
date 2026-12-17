using UnityEngine;

// 아트가 없을 때 쓰는 임시 도형과 화면 라벨 도우미.
public static class Shapes
{
    public const int PlayerLayer = 6;
    public const int ItemLayer = 7;

    // false면 그림(스프라이트)이 없는 곳은 아무것도 그리지 않고, 라벨/HUD도 숨긴다.
    // GameManager의 showPlaceholders 값으로 정해진다.
    public static bool ShowPlaceholders = false;

    static Sprite square, circle;
    static GUIStyle labelStyle;

    public static Sprite Square { get { if (square == null) square = Make(false); return square; } }
    public static Sprite Circle { get { if (circle == null) circle = Make(true); return circle; } }

    static Sprite Make(bool round)
    {
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        float r = n / 2f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x + 0.5f - r, dy = y + 0.5f - r;
                bool inside = !round || dx * dx + dy * dy <= r * r;
                px[y * n + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }

    public static SpriteRenderer AddSprite(GameObject go, Sprite custom, bool round, Color color, int order)
    {
        var sr = go.AddComponent<SpriteRenderer>();
        SetSprite(sr, custom, round, color);
        sr.sortingOrder = order;
        return sr;
    }

    public static void SetSprite(SpriteRenderer sr, Sprite custom, bool round, Color color)
    {
        if (custom != null)
        {
            sr.sprite = custom;
            sr.color = Color.white;
        }
        else
        {
            sr.sprite = ShowPlaceholders ? (round ? Circle : Square) : null;
            sr.color = color;
        }
    }

    public static GameObject Child(Transform parent, string name, Vector2 localPos, float scale)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one * scale;
        return go;
    }

    // OnGUI 안에서만 호출. 월드 좌표 위에 글자를 띄운다.
    public static void WorldLabel(Vector3 worldPos, string text)
    {
        if (!ShowPlaceholders) return;
        var cam = Camera.main;
        if (cam == null || string.IsNullOrEmpty(text)) return;
        Vector3 sp = cam.WorldToScreenPoint(worldPos);
        if (sp.z < 0) return;
        if (labelStyle == null)
            labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
        GUI.Label(new Rect(sp.x - 100, Screen.height - sp.y - 25, 200, 50), text, labelStyle);
    }
}
