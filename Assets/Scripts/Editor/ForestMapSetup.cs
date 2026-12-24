using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 농장 위로 걸어가면 나오는 숲 맵 (3·4·5단계 나무).
//   메뉴: Tree/Add Forest Map (농장 위쪽 숲)   다시 눌러도 예전 것을 지우고 새로 놓음
//   - 그림: Assets/Art/Backgrounds/배경_숲.png. 농장에서 보이지 않게 멀리 위쪽에 놓고 MapExit 로 오감
//   - 나무는 TeamArtSetup.PlantTrees 가 농장(1·2단계)과 숲(3·4·5단계)에 나눠 심음
public static class ForestMapSetup
{
    public const string RootName = "ForestMap";
    private const string BackgroundPath = "Assets/Art/Backgrounds/배경_숲.png";
    private static readonly Vector2 Center = new Vector2(0f, 40f);
    private static readonly Vector2 MapSize = new Vector2(35.2f, 17.6f);   // 그림 1408x704, 농장과 같은 크기

    public const float ExitX = -0.6f;                                    // 숲 아래쪽 길 가운데
    private static readonly Vector2 PathX = new Vector2(-2.5f, 1.3f);    // 숲 아래쪽 길의 왼쪽·오른쪽
    private static readonly Vector2 FarmGapX = new Vector2(-3f, 3.6f);   // 농장 위쪽, 나무 사이 빈 곳

    public static Rect MapRect => new Rect(Center - MapSize / 2f, MapSize);

    // 못 지나가는 곳 (배경_숲.png 픽셀 좌표: 왼쪽 위가 0,0 / x, y, 가로, 세로)
    private static readonly string[] BlockerNames =
    {
        "위쪽 숲", "나무 왼쪽 위", "나무 위 1", "나무 위 2", "나무 위 3", "나무 위 4", "나무 위 5", "울타리 뒤", "울타리", "숲 오른쪽 위", "나무 오른쪽 위",
        "덤불 왼쪽 위", "바위 왼쪽 위", "이끼 바위", "바위 오른쪽",
        "나무 왼쪽 1", "나무 왼쪽 2", "나무 왼쪽 3", "숲 왼쪽 아래", "바위 왼쪽", "바위 작은", "바위", "꽃 덤불", "팻말",
        "그루터기", "통나무", "꽃 덤불 오른쪽", "나무 오른쪽 1", "나무 오른쪽 2",
    };
    private static readonly RectInt[] Blockers =
    {
        new RectInt(0, 0, 905, 140), new RectInt(73, 20, 142, 172), new RectInt(215, 24, 126, 154), new RectInt(343, 0, 140, 165), new RectInt(476, 20, 144, 160), new RectInt(628, 24, 134, 154), new RectInt(768, 0, 142, 152),
        new RectInt(905, 0, 247, 92), new RectInt(946, 92, 160, 38), new RectInt(1152, 0, 256, 165), new RectInt(1312, 95, 96, 170),
        new RectInt(32, 158, 66, 50), new RectInt(5, 210, 48, 34), new RectInt(592, 144, 56, 46), new RectInt(1268, 202, 46, 34),
        new RectInt(0, 255, 102, 160), new RectInt(14, 408, 142, 162), new RectInt(123, 468, 148, 162), new RectInt(0, 563, 127, 141),
        new RectInt(150, 422, 44, 34), new RectInt(335, 384, 48, 28), new RectInt(459, 470, 62, 40), new RectInt(409, 562, 86, 52), new RectInt(788, 588, 64, 74),
        new RectInt(1062, 478, 76, 50), new RectInt(1188, 574, 100, 46), new RectInt(1256, 502, 86, 50), new RectInt(1317, 405, 91, 166), new RectInt(1297, 586, 111, 118),
    };

    [MenuItem("Tree/Add Forest Map (농장 위쪽 숲)")]
    public static void Run()
    {
        CameraFollow2D follow = Object.FindAnyObjectByType<CameraFollow2D>();
        Sprite art = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
        if (follow == null || art == null) { Debug.LogWarning("Farm 씬을 연 다음 눌러 주세요 (카메라나 " + BackgroundPath + " 이 없어요)"); return; }
        Rect farm = Rect.MinMaxRect(follow.mapMin.x, follow.mapMin.y, follow.mapMax.x, follow.mapMax.y);
        Rect forest = MapRect;

        GameObject old = GameObject.Find(RootName);
        if (old != null) Object.DestroyImmediate(old);
        Transform root = new GameObject(RootName).transform;

        GameObject bg = new GameObject("Background_Forest");
        bg.transform.SetParent(root, false);
        bg.transform.position = Center;
        bg.transform.localScale = new Vector3(TeamArtSetup.BackgroundScale, TeamArtSetup.BackgroundScale, 1f);
        SpriteRenderer sr = bg.AddComponent<SpriteRenderer>();
        sr.sprite = art;
        sr.sortingOrder = -200;

        TeamArtSetup.MakeBlockers(art, "ForestBlockers", Center, BlockerNames, Blockers);
        GameObject.Find("ForestBlockers").transform.SetParent(root, true);

        // 맵 테두리 벽
        float top = forest.yMax - TeamArtSetup.TopMargin;
        Box(root, "벽 위", new Vector2(Center.x, top + 1f), new Vector2(forest.width + 2f, 2f));
        Box(root, "벽 아래", new Vector2(Center.x, forest.yMin - 0.5f), new Vector2(forest.width + 2f, 1f));
        Box(root, "벽 왼쪽", new Vector2(forest.xMin - 0.5f, Center.y), new Vector2(1f, forest.height + 2f));
        Box(root, "벽 오른쪽", new Vector2(forest.xMax + 0.5f, Center.y), new Vector2(1f, forest.height + 2f));

        // 오가는 자리: 농장 위쪽 벽 바로 아래 ↔ 숲 아래쪽 길 끝
        float farmTop = farm.yMax - TeamArtSetup.TopMargin;
        Exit(root, "숲으로", new Vector2((FarmGapX.x + FarmGapX.y) / 2f, farmTop - 0.2f), FarmGapX.y - FarmGapX.x, forest.yMin + 1.6f, PathX, forest);
        Exit(root, "농장으로", new Vector2(ExitX, forest.yMin + 0.2f), PathX.y - PathX.x + 1f, farmTop - 1.8f, FarmGapX, farm);

        ShopNpcSetup.AddSign(root, new Vector2(FarmGapX.x - 0.2f, farmTop - 1.6f), "sign_forest", "숲", 0.03f);
        ShopNpcSetup.AddSign(root, new Vector2(PathX.x - 2f, forest.yMin + 1.7f), "sign_farm", "농장", 0.03f);

        TeamArtSetup.PlantTrees();
        EditorSceneManager.MarkSceneDirty(follow.gameObject.scene);
    }

    private static BoxCollider2D Box(Transform root, string name, Vector2 center, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.position = center;
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = size;
        return box;
    }

    private static void Exit(Transform root, string name, Vector2 center, float width, float arriveY, Vector2 arriveX, Rect map)
    {
        BoxCollider2D box = Box(root, name, center, new Vector2(width, 0.4f));
        box.isTrigger = true;
        SerializedObject so = new SerializedObject(box.gameObject.AddComponent<MapExit>());
        so.FindProperty("arriveY").floatValue = arriveY;
        so.FindProperty("arriveX").vector2Value = arriveX;
        so.FindProperty("mapMin").vector2Value = map.min;
        so.FindProperty("mapMax").vector2Value = map.max;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
