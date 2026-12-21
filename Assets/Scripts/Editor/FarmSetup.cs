using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

// 메뉴: Tree > Build Farm Scene
// 위에서 내려다보는 농장 화면 (Assets/Scenes/Farm.unity).
// 벨 수 있는 나무는 살아 있어서 돌아다니고, 플레이어가 다가가면 도망간다. (맵 가장자리 숲은 안 움직이는 벽)
// 캐릭터·나무·몹·땅 그림은 아직 없어서 단순한 임시 그림을 코드로 그려 Assets/Art/Placeholder 에 저장한다.
// 진짜 그림이 생기면 같은 이름으로 덮어쓰면 된다.
public static class FarmSetup
{
    const string ScenePath = "Assets/Scenes/Farm.unity";
    const string ArtDir = "Assets/Art/Placeholder";
    const string Renderer2DPath = "Assets/Settings/Renderer2D.asset";
    const int PPU = 32;          // 1칸 = 32픽셀
    const int MapW = 48, MapH = 32;

    // 맞아야 하는 횟수가 적은 나무일수록 빨리 도망감 (플레이어 걷기 4, 달리기 6.5)
    struct TreeKind { public string name, file; public int hits, tier; public float flee; }
    static readonly TreeKind[] Trees =
    {
        new TreeKind { name = "참나무", file = "tree_oak", hits = 3, tier = 2, flee = 3.0f },
        new TreeKind { name = "소나무", file = "tree_pine", hits = 4, tier = 2, flee = 2.5f },
        new TreeKind { name = "자작나무", file = "tree_birch", hits = 2, tier = 1, flee = 3.8f },
        new TreeKind { name = "단풍나무", file = "tree_maple", hits = 3, tier = 1, flee = 3.2f },
    };

    [MenuItem("Tree/Build Farm Scene")]
    public static void Build()
    {
        MakePlaceholderArt();
        SetYSorting();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rng = new System.Random(11);

        // 2D 빛 (전체를 밝게)
        var lightGo = new GameObject("Global Light 2D");
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.intensity = 1f;

        // ---- 땅 (타일맵) ----
        var grid = new GameObject("Grid").AddComponent<Grid>();
        var groundGo = new GameObject("Ground");
        groundGo.transform.SetParent(grid.transform, false);
        var ground = groundGo.AddComponent<Tilemap>();
        groundGo.AddComponent<TilemapRenderer>().sortingOrder = -100;
        var grassA = MakeTile("tile_grass"); var grassB = MakeTile("tile_grass2");
        var path = MakeTile("tile_path"); var soil = MakeTile("tile_soil");
        RectInt plot = new RectInt(-15, 4, 9, 6);   // 밭
        for (int x = -MapW / 2; x < MapW / 2; x++)
            for (int y = -MapH / 2; y < MapH / 2; y++)
            {
                TileBase t = rng.NextDouble() < 0.18 ? grassB : grassA;
                if (y == -1 || y == 0 || (x == 0 || x == -1) && y < 0) t = path;     // 길
                if (plot.Contains(new Vector2Int(x, y))) t = soil;
                ground.SetTile(new Vector3Int(x, y, 0), t);
            }
        Vector2 mapMin = new Vector2(-MapW / 2, -MapH / 2), mapMax = new Vector2(MapW / 2, MapH / 2);

        // 맵 테두리 벽
        var walls = new GameObject("Walls");
        AddWall(walls, new Vector2(0, mapMax.y + 0.5f), new Vector2(MapW + 2, 1));
        AddWall(walls, new Vector2(0, mapMin.y - 0.5f), new Vector2(MapW + 2, 1));
        AddWall(walls, new Vector2(mapMin.x - 0.5f, 0), new Vector2(1, MapH + 2));
        AddWall(walls, new Vector2(mapMax.x + 0.5f, 0), new Vector2(1, MapH + 2));

        // ---- 나무 ----
        var forest = new GameObject("Trees").transform;
        var placed = new List<Vector2>();
        // 테두리 숲 (못 베는 장식 나무)
        for (float x = mapMin.x + 0.5f; x <= mapMax.x - 0.5f; x += 1.6f)
        {
            Decor(forest, new Vector2(x, mapMax.y - 1.2f), rng);
            Decor(forest, new Vector2(x, mapMin.y + 0.3f), rng);
        }
        for (float y = mapMin.y + 1.8f; y <= mapMax.y - 2.5f; y += 1.6f)
        {
            Decor(forest, new Vector2(mapMin.x + 0.6f, y), rng);
            Decor(forest, new Vector2(mapMax.x - 0.6f, y), rng);
        }
        // 처음 서 있는 곳 바로 위에 하나 (바로 베어 볼 수 있게)
        placed.Add(new Vector2(0.5f, 1.6f));
        MakeTree(forest, Trees[0], placed[0]).name = "Tree_Near";
        for (int tries = 0, made = 0; made < 40 && tries < 3000; tries++)
        {
            var p = new Vector2(Mathf.Round((float)(rng.NextDouble() * (MapW - 6) - (MapW - 6) / 2.0)) + 0.5f,
                                Mathf.Round((float)(rng.NextDouble() * (MapH - 7) - (MapH - 7) / 2.0)));
            if (p.magnitude < 3.5f) continue;                       // 시작 자리
            if (p.y >= -2f && p.y <= 2f) continue;                  // 가로 길
            if (p.x >= -2f && p.x <= 1f && p.y < 0f) continue;      // 세로 길
            if (p.x > plot.xMin - 2 && p.x < plot.xMax + 1 && p.y > plot.yMin - 1 && p.y < plot.yMax + 1) continue;   // 밭
            if (placed.Exists(q => (q - p).sqrMagnitude < 2.2f * 2.2f)) continue;
            placed.Add(p);
            MakeTree(forest, Trees[rng.Next(Trees.Length)], p);
            made++;
        }

        // ---- 플레이어 ----
        var player = new GameObject("Player");
        player.transform.position = new Vector3(0.5f, 0f, 0f);
        var rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f; rb.freezeRotation = true; rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var pc = player.AddComponent<BoxCollider2D>();
        pc.size = new Vector2(0.55f, 0.3f); pc.offset = new Vector2(0f, 0.15f);
        Shadow(player.transform, 0.9f);
        var body = Child(player.transform, "Body", "player", 0);
        var weapon = Child(player.transform, "HeldWeapon", null, 1);
        weapon.transform.localScale = Vector3.one * (100f / PPU);   // aseprite 그림(100 PPU)을 이 세계 픽셀 크기에 맞춤
        var slash = Child(player.transform, "HeldSlash", null, 2);
        slash.transform.localScale = Vector3.one * (100f / PPU);

        // ---- 카메라 ----
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 360f / 2f / PPU;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.20f, 0.35f, 0.20f);
        camGo.transform.position = new Vector3(0, 0, -10);
        camGo.AddComponent<UniversalAdditionalCameraData>();
        var ppc = camGo.AddComponent<PixelPerfectCamera>();
        ppc.assetsPPU = PPU;
        ppc.refResolutionX = 640;      // 1920x1080 에서 3배 (가로 20칸 정도 보임)
        ppc.refResolutionY = 360;
        camGo.AddComponent<AudioListener>();
        var follow = camGo.AddComponent<CameraFollow2D>();
        follow.target = player.transform;
        follow.mapMin = mapMin; follow.mapMax = mapMax;

        // ---- UI (레거시 UI: Canvas) ----
        var ui = GameUISetup.CreateUI();
        ui.spaceToSwing = true;
        ui.startEquipped = 0;   // 도끼를 들고 시작
        ui.hintText = "나무가 도망가요! 쫓아가서 베기   ·   WASD 이동   ·   Shift 달리기   ·   1~8 무기   ·   클릭/Space 휘두르기   ·   Tab 인벤토리   ·   K 스킬트리   ·   Esc 설정";

        var tp = player.AddComponent<TopDownPlayer>();
        tp.ui = ui; tp.body = body; tp.heldWeapon = weapon; tp.heldSlash = slash;
        player.AddComponent<PlayerFootsteps>();   // 발소리 (jsfxr)
        // 나무가 플레이어를 보고 도망가게
        foreach (var m in forest.GetComponentsInChildren<WanderMob>()) m.threat = player.transform;

        TeamArtSetup.ApplyToOpenScene();   // 팀원 배경·플레이어 그림

        EditorSceneManager.SaveScene(scene, ScenePath);
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(s => s.path == ScenePath);
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));   // 빌드하면 농장이 먼저
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("Farm: scene created at " + ScenePath + " (walking trees " + placed.Count + ")");
    }

    // ---------- 씬 부품 ----------
    static SpriteRenderer Child(Transform parent, string name, string sprite, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        if (sprite != null) sr.sprite = Sprite(sprite);
        sr.sortingOrder = order;
        sr.spriteSortPoint = SpriteSortPoint.Pivot;
        return sr;
    }

    static void Shadow(Transform parent, float width)
    {
        var s = Child(parent, "Shadow", "shadow", -1);
        s.transform.localScale = new Vector3(width, width, 1f);
    }

    static GameObject MakeTree(Transform parent, TreeKind kind, Vector2 pos)
    {
        var go = new GameObject(kind.name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f; rb.freezeRotation = true; rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.mass = 3f;   // 플레이어가 밀어도 잘 안 밀리게
        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.3f; col.offset = new Vector2(0f, 0.2f);
        Shadow(go.transform, 1.6f);
        var visual = new GameObject("Visual").transform;   // 통통 튀는 부분
        visual.SetParent(go.transform, false);
        var crown = Child(visual, "Crown", kind.file, 0);
        var stump = Child(visual, "Stump", "stump", 0);
        var mover = go.AddComponent<WanderMob>();
        mover.mobName = kind.name; mover.visual = visual; mover.look = crown;
        mover.fleeSpeed = kind.flee;
        var t = go.AddComponent<FarmTree>();
        t.species = kind.name; t.hitsToFell = kind.hits; t.crown = crown; t.stump = stump;
        t.data = LoadOrCreateData(kind, crown.sprite, stump.sprite);
        return go;
    }

    // Assets/Data/Trees/<이름>.asset 이 있으면 그대로 쓰고 (수정한 값 유지), 없으면 기본값으로 만든다.
    const string DataDir = "Assets/Data/Trees";
    static TreeData LoadOrCreateData(TreeKind kind, Sprite crown, Sprite stump)
    {
        string path = DataDir + "/" + kind.name + ".asset";
        var d = AssetDatabase.LoadAssetAtPath<TreeData>(path);
        if (d != null) return d;
        if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
        if (!AssetDatabase.IsValidFolder(DataDir)) AssetDatabase.CreateFolder("Assets/Data", "Trees");
        d = ScriptableObject.CreateInstance<TreeData>();
        d.displayName = kind.name; d.hitsToFell = kind.hits; d.tier = kind.tier; d.fleeSpeed = kind.flee;
        d.crownSprite = crown; d.stumpSprite = stump;
        AssetDatabase.CreateAsset(d, path);
        return d;
    }

    static void Decor(Transform parent, Vector2 pos, System.Random rng)
    {
        var kind = Trees[rng.Next(Trees.Length)];
        var go = new GameObject(kind.name + " (장식)");
        go.transform.SetParent(parent, false);
        go.transform.position = pos + new Vector2((float)rng.NextDouble() * 0.4f - 0.2f, 0f);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.6f, 0.4f); col.offset = new Vector2(0f, 0.2f);
        Shadow(go.transform, 1.6f);
        Child(go.transform, "Crown", kind.file, 0);
    }

    static void AddWall(GameObject parent, Vector2 center, Vector2 size)
    {
        var go = new GameObject("Wall");
        go.transform.SetParent(parent.transform, false);
        go.transform.position = center;
        go.AddComponent<BoxCollider2D>().size = size;
    }

    static Tile MakeTile(string sprite)
    {
        string path = ArtDir + "/Tiles/" + sprite + ".asset";
        if (!AssetDatabase.IsValidFolder(ArtDir + "/Tiles")) AssetDatabase.CreateFolder(ArtDir, "Tiles");
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
        tile.sprite = Sprite(sprite);
        EditorUtility.SetDirty(tile);
        return tile;
    }

    static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/" + name + ".png");

    // 위에서 내려다보는 화면: 아래(앞)에 있는 것이 위에 그려지게 (Y축 정렬)
    static void SetYSorting()
    {
        var data = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Renderer2DPath);
        var so = new SerializedObject(data);
        so.FindProperty("m_TransparencySortMode").intValue = (int)TransparencySortMode.CustomAxis;
        so.FindProperty("m_TransparencySortAxis").vector3Value = new Vector3(0f, 1f, 0f);
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(data);
    }

    // ---------- 임시 그림 (단순한 도형) ----------
    class Canvas
    {
        public readonly int w, h; public readonly Color32[] px;
        public Canvas(int w, int h) { this.w = w; this.h = h; px = new Color32[w * h]; }
        public void Set(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < w && y < h) px[y * w + x] = c; }
        public void Rect(int x0, int y0, int rw, int rh, Color32 c) { for (int x = x0; x < x0 + rw; x++) for (int y = y0; y < y0 + rh; y++) Set(x, y, c); }
        public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            for (int x = 0; x < w; x++) for (int y = 0; y < h; y++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy <= 1f) Set(x, y, c);
            }
        }
        public void Triangle(float cx, int yBottom, float halfW, int height, Color32 c)
        {
            for (int y = 0; y < height; y++)
            {
                float hw = halfW * (1f - (float)y / height);
                for (int x = Mathf.RoundToInt(cx - hw); x < Mathf.RoundToInt(cx + hw); x++) Set(x, yBottom + y, c);
            }
        }
        // 그림 테두리에 진한 선 (픽셀아트 느낌)
        public void Outline(Color32 c)
        {
            var copy = (Color32[])px.Clone();
            for (int x = 0; x < w; x++) for (int y = 0; y < h; y++)
            {
                if (copy[y * w + x].a != 0) continue;
                bool edge = false;
                for (int k = 0; k < 4 && !edge; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (nx >= 0 && ny >= 0 && nx < w && ny < h && copy[ny * w + nx].a != 0) edge = true;
                }
                if (edge) px[y * w + x] = c;
            }
        }
        public void Noise(System.Random r, float chance, Color32 c) { for (int i = 0; i < px.Length; i++) if (r.NextDouble() < chance) px[i] = c; }
    }

    static Color32 C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

    static void MakePlaceholderArt()
    {
        if (!AssetDatabase.IsValidFolder(ArtDir)) AssetDatabase.CreateFolder("Assets/Art", "Placeholder");
        var r = new System.Random(3);
        Color32 line = C(40, 30, 30);

        // 땅 타일 32x32 (가운데 기준)
        var g = new Canvas(32, 32); g.Rect(0, 0, 32, 32, C(104, 168, 76)); g.Noise(r, 0.06f, C(88, 150, 64)); Save(g, "tile_grass", false);
        g = new Canvas(32, 32); g.Rect(0, 0, 32, 32, C(104, 168, 76)); g.Noise(r, 0.06f, C(88, 150, 64));
        for (int i = 0; i < 5; i++) { int x = r.Next(2, 29), y = r.Next(2, 28); g.Rect(x, y, 1, 3, C(70, 130, 52)); g.Rect(x + 2, y, 1, 2, C(70, 130, 52)); }
        Save(g, "tile_grass2", false);
        g = new Canvas(32, 32); g.Rect(0, 0, 32, 32, C(196, 160, 112)); g.Noise(r, 0.08f, C(176, 140, 96)); Save(g, "tile_path", false);
        g = new Canvas(32, 32); g.Rect(0, 0, 32, 32, C(120, 82, 52));
        for (int y = 3; y < 32; y += 8) g.Rect(0, y, 32, 2, C(92, 62, 40));
        Save(g, "tile_soil", false);

        // 그림자 32x12
        g = new Canvas(32, 12); g.Ellipse(16, 6, 15, 5, C(0, 0, 0, 70)); Save(g, "shadow", true, 0.5f);

        // 플레이어 24x40 (아래 가운데 기준)
        g = new Canvas(24, 40);
        g.Rect(7, 0, 4, 8, C(60, 60, 90)); g.Rect(13, 0, 4, 8, C(60, 60, 90));       // 다리
        g.Rect(5, 8, 14, 14, C(70, 120, 200));                                       // 몸
        g.Ellipse(12, 29, 8, 8, C(240, 200, 160));                                   // 얼굴
        g.Rect(4, 31, 16, 7, C(110, 70, 40));                                        // 머리카락
        g.Rect(9, 27, 2, 2, line); g.Rect(14, 27, 2, 2, line);                       // 눈
        g.Outline(line); Save(g, "player", true);

        // 나무 64x96
        Color32 bark = C(120, 82, 50), barkDark = C(92, 62, 40);
        g = new Canvas(64, 96); g.Rect(27, 0, 10, 34, bark); g.Ellipse(32, 56, 28, 24, C(70, 140, 60)); g.Ellipse(24, 64, 14, 12, C(90, 160, 72)); g.Outline(line); Save(g, "tree_oak", true);
        g = new Canvas(64, 96); g.Rect(28, 0, 8, 24, C(150, 80, 50)); g.Triangle(32, 16, 26, 34, C(40, 100, 64)); g.Triangle(32, 38, 21, 30, C(46, 112, 70)); g.Triangle(32, 58, 15, 30, C(52, 124, 78)); g.Outline(line); Save(g, "tree_pine", true);
        g = new Canvas(64, 96); g.Rect(28, 0, 8, 46, C(236, 234, 224)); for (int y = 4; y < 44; y += 7) g.Rect(28 + (y % 3), y, 4, 2, C(50, 50, 50)); g.Ellipse(32, 64, 20, 24, C(140, 196, 84)); g.Outline(line); Save(g, "tree_birch", true);
        g = new Canvas(64, 96); g.Rect(27, 0, 10, 32, barkDark); g.Ellipse(32, 54, 27, 22, C(214, 96, 44)); g.Ellipse(40, 62, 13, 11, C(236, 140, 60)); g.Outline(line); Save(g, "tree_maple", true);
        g = new Canvas(32, 20); g.Rect(10, 0, 12, 12, bark); g.Rect(10, 12, 12, 4, C(210, 176, 120)); g.Rect(14, 13, 4, 2, C(176, 140, 90)); g.Outline(line); Save(g, "stump", true);

        AssetDatabase.Refresh();
    }

    // pivotBottom: 아래 가운데 기준 (서 있는 물체), 아니면 가운데 (타일)
    static void Save(Canvas c, string name, bool pivotBottom, float pivotY = 0f)
    {
        var tex = new Texture2D(c.w, c.h, TextureFormat.RGBA32, false);
        tex.SetPixels32(c.px); tex.Apply();
        string path = ArtDir + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = PPU;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        var st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);
        st.spriteAlignment = (int)SpriteAlignment.Custom;
        st.spritePivot = pivotBottom ? new Vector2(0.5f, pivotY) : new Vector2(0.5f, 0.5f);
        st.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(st);
        imp.SaveAndReimport();
    }
}
