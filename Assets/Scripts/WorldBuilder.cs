using UnityEngine;

// 맵 배치. 왼쪽이 목장(밭/연못/판매함), 오른쪽이 야생 숲.
public static class WorldBuilder
{
    static readonly Rect Bounds = new Rect(-14f, -10f, 46f, 20f);

    public static void Build(GameManager gm)
    {
        var root = new GameObject("World").transform;

        // 플레이어
        var p = new GameObject("Player");
        p.transform.SetParent(root);
        var player = p.AddComponent<Player>();
        player.Init();
        gm.player = player;

        // 카메라
        var cam = Camera.main;
        if (cam == null)
        {
            var c = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = c.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.62f, 0.68f, 0.55f);
        cam.transform.position = new Vector3(0, 0, -10);
        var follow = cam.GetComponent<CameraFollow>();
        if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
        follow.target = p.transform;

        // 밭 3x2 (앞 2칸은 처음부터 열림)
        int[] prices = { 0, 0, 30, 60, 100, 150 };
        for (int i = 0; i < 6; i++)
        {
            var go = new GameObject("Plot" + i);
            go.transform.SetParent(root);
            go.transform.position = new Vector3(-9f + (i % 3) * 3.5f, 1.5f + (i / 3) * 3.8f, 0);
            var plot = go.AddComponent<Plot>();
            plot.Init(prices[i] == 0, prices[i]);
            gm.plots.Add(plot);
        }

        var pond = new GameObject("Pond");
        pond.transform.SetParent(root);
        pond.transform.position = new Vector3(-9f, -5f, 0);
        pond.AddComponent<Pond>().Init();

        var market = new GameObject("Market");
        market.transform.SetParent(root);
        market.transform.position = new Vector3(-2f, -5f, 0);
        market.AddComponent<Market>().Init();

        // 야생 숲: 가까운 곳엔 참나무/소나무, 먼 곳엔 단풍/사과
        Vector2[] wild =
        {
            new Vector2(9, 4), new Vector2(11, -3), new Vector2(14, 6), new Vector2(13, 0),
            new Vector2(19, -5), new Vector2(21, 3), new Vector2(26, -2), new Vector2(28, 6),
        };
        int[] wildSpecies = { 0, 0, 1, 1, 2, 2, 3, 3 };
        for (int i = 0; i < wild.Length; i++)
        {
            int s = Mathf.Min(wildSpecies[i], gm.species.Count - 1);
            var go = new GameObject("Wild_" + gm.species[s].displayName);
            go.transform.SetParent(root);
            go.transform.position = wild[i];
            go.AddComponent<WildTree>().Init(s);
        }

        // 목장/숲 경계 표시 (얇은 선)
        var fence = new GameObject("Boundary_RanchForest");
        fence.transform.SetParent(root);
        fence.transform.position = new Vector3(4.5f, 0, 0);
        fence.transform.localScale = new Vector3(0.1f, Bounds.height, 1);
        Shapes.AddSprite(fence, null, false, new Color(0, 0, 0, 0.15f), -1);

        BuildWalls(root);
    }

    static void BuildWalls(Transform root)
    {
        void Wall(string name, Vector2 center, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1);
            Shapes.AddSprite(go, null, false, new Color(0.3f, 0.3f, 0.3f), 0);
            go.AddComponent<BoxCollider2D>();
        }
        float t = 1f;
        Wall("WallTop", new Vector2(Bounds.center.x, Bounds.yMax + t / 2), new Vector2(Bounds.width + 2 * t, t));
        Wall("WallBottom", new Vector2(Bounds.center.x, Bounds.yMin - t / 2), new Vector2(Bounds.width + 2 * t, t));
        Wall("WallLeft", new Vector2(Bounds.xMin - t / 2, Bounds.center.y), new Vector2(t, Bounds.height));
        Wall("WallRight", new Vector2(Bounds.xMax + t / 2, Bounds.center.y), new Vector2(t, Bounds.height));
    }
}
