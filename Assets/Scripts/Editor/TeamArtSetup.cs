using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

// 팀원이 그린 배경 · 플레이어 · 나무 그림을 Farm 씬에 적용.
//   메뉴: Tree/Apply Team Art (배경·캐릭터)
//   - 배경: Assets/Art/Backgrounds/배경.png. 맵(카메라 범위·벽)을 배경 크기에 맞추고 임시 잔디 타일은 숨김
//   - 플레이어: Assets/Art/Character/Frames/ (대기·달리기) → PlayerAnimation, 공격 동작은 무기마다 → GameUISetup
//   - 나무: Assets/Art/Trees/Frames/ (나무 6종의 서 있기·맞기·쓰러지기, 마지막 장은 그루터기) → TreeAnimation
//   프레임 png 는 bash Tools/character_frames.sh 로 aseprite/gif 에서 뽑음.
// Tree/Build Farm Scene 으로 씬을 새로 만들어도 마지막에 이걸 불러서 같이 적용됨.
public static class TeamArtSetup
{
    private const string FarmScenePath = "Assets/Scenes/Farm.unity";
    private const string BackgroundPath = "Assets/Art/Backgrounds/배경.png";
    private const string CharacterDir = "Assets/Art/Character/Frames/";
    private const string TreeDir = "Assets/Art/Trees/Frames/";
    private const string TreeDataDir = "Assets/Data/Trees/";
    private const float ArtPPU = 32f;            // 캐릭터·나무 그림: 32픽셀 = 1칸 (카메라와 같음)
    public const float PeopleScale = 1.15f;      // 플레이어와 상점 상인 크기 (무기·이펙트·타점도 같이 커짐)
    private const float TreeScale = 3.2f;         // 배경에 그려진 나무와 같은 크기 (폭 약 3.7칸)
    private const float TreeGap = 4.6f;           // 나무끼리 떨어뜨려 심는 거리 (자리가 모자라면 MinTreeGap 까지 좁힘)
    private const float MinTreeGap = 3.4f;
    public const float BackgroundScale = 2.5f;  // 배경 크기 (배경 속 나무가 캐릭터보다 조금 크게)

    // 배경 그림에서 못 지나가는 곳 (배경.png 픽셀 좌표: 왼쪽 위가 0,0 / x, y, 가로, 세로).
    // 배경 그림을 바꾸면 여기 숫자만 고치고 메뉴를 다시 누르면 됨.
    private static readonly string[] BlockerNames =
    {
        "절벽·폭포", "울타리",
        "바위 작은", "바위", "그루터기", "통나무",
        "덤불 왼쪽 위", "덤불 아래", "덤불 오른쪽",
        "나무 왼쪽 위", "나무 위 1", "나무 위 2", "나무 위 3", "나무 위 4", "나무 위 5", "숲 오른쪽 위",
        "나무 왼쪽 1", "나무 왼쪽 2", "나무 왼쪽 3", "숲 왼쪽 아래",
        "나무 오른쪽 1", "나무 오른쪽 2", "숲 오른쪽 아래",
    };
    private static readonly RectInt[] Blockers =
    {
        new RectInt(85, 0, 290, 128), new RectInt(946, 92, 160, 38),
        new RectInt(335, 390, 48, 22), new RectInt(459, 470, 62, 40), new RectInt(1062, 478, 76, 50), new RectInt(1188, 574, 100, 46),
        new RectInt(37, 160, 56, 48), new RectInt(409, 562, 86, 48), new RectInt(1256, 502, 86, 50),
        // 나무는 잎까지 통째로 막음 (배경 그림이라 캐릭터가 잎 위에 올라가 보이지 않게)
        new RectInt(0, 0, 100, 140), new RectInt(343, 0, 135, 165), new RectInt(448, 0, 124, 80), new RectInt(862, 0, 142, 76), new RectInt(1067, 0, 132, 96), new RectInt(1152, 18, 147, 167), new RectInt(1254, 0, 154, 160),
        new RectInt(0, 255, 102, 160), new RectInt(14, 408, 142, 162), new RectInt(123, 468, 148, 162), new RectInt(0, 563, 127, 141),
        new RectInt(1312, 95, 96, 172), new RectInt(1317, 405, 91, 166), new RectInt(1297, 586, 111, 118),
    };

    [MenuItem("Tree/Apply Team Art (배경·캐릭터)")]
    private static void ApplyToFarm()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(FarmScenePath, OpenSceneMode.Single);
        ApplyToOpenScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("팀 그림 적용: Farm 씬에 배경 · 플레이어 · 나무 그림을 넣었어요.");
    }

    // 지금 열린 씬에 적용 (FarmSetup 에서도 부름)
    public static void ApplyToOpenScene()
    {
        Rect map = ApplyBackground();
        if (map.width > 0f) FitMap(map);
        ApplyPlayer();
        ApplyTrees();
        AssetDatabase.SaveAssets();
    }

    // ---------- 배경 ----------
    // 돌려주는 값: 배경이 덮는 범위 (= 새 맵 범위)
    private static Rect ApplyBackground()
    {
        Sprite bg = LoadSprite(BackgroundPath);
        if (bg == null) { Debug.LogWarning("배경 그림이 없어요: " + BackgroundPath); return new Rect(); }

        GameObject old = GameObject.Find("Background");
        if (old != null) Object.DestroyImmediate(old);
        GameObject go = new GameObject("Background");
        go.transform.position = Vector3.zero;
        go.transform.localScale = new Vector3(BackgroundScale, BackgroundScale, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = bg;
        sr.sortingOrder = -200;   // 모든 것보다 뒤

        // 임시 잔디·길 타일은 숨김 (지우지 않고 꺼 둠: Hierarchy 의 Grid/Ground 에서 다시 켤 수 있음)
        foreach (TilemapRenderer tr in Object.FindObjectsByType<TilemapRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tr.gameObject.name == "Ground") tr.enabled = false;
        }

        Vector2 size = (Vector2)bg.bounds.size * BackgroundScale;
        MakeBlockers(bg, "BackgroundBlockers", Vector2.zero, BlockerNames, Blockers);
        return new Rect(-size / 2f, size);
    }

    // 울타리 · 바위 · 나무 밑동 같은 곳에 보이지 않는 벽
    public static void MakeBlockers(Sprite bg, string rootName, Vector2 center, string[] names, RectInt[] rects)
    {
        GameObject old = GameObject.Find(rootName);
        if (old != null) Object.DestroyImmediate(old);
        GameObject root = new GameObject(rootName);
        float unit = BackgroundScale / bg.pixelsPerUnit;   // 배경 1픽셀 = 몇 칸
        Vector2 half = new Vector2(bg.rect.width, bg.rect.height) / 2f;
        for (int i = 0; i < rects.Length; i++)
        {
            RectInt r = rects[i];
            GameObject go = new GameObject(i < names.Length ? names[i] : "막힘");
            go.transform.SetParent(root.transform, false);
            // 그림 좌표(위가 0) → 월드 좌표(가운데가 0, 위가 +)
            float cx = (r.x + r.width / 2f - half.x) * unit;
            float cy = (half.y - (r.y + r.height / 2f)) * unit;
            go.transform.position = new Vector3(center.x + cx, center.y + cy, 0f);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(r.width * unit, r.height * unit);
        }
    }

    // 점이 막힌 곳 근처인지 (나무가 그 안에 서 있지 않게)
    private static bool NearBlocker(Vector2 p, float margin)
    {
        GameObject root = GameObject.Find("BackgroundBlockers");
        if (root == null) return false;
        foreach (BoxCollider2D col in root.GetComponentsInChildren<BoxCollider2D>())
        {
            Vector2 c = col.transform.position;
            Vector2 h = col.size / 2f + new Vector2(margin, margin);
            if (Mathf.Abs(p.x - c.x) < h.x && Mathf.Abs(p.y - c.y) < h.y) return true;
        }
        return false;
    }

    // 카메라 범위 · 벽 · 나무를 배경 크기에 맞춤
    private static void FitMap(Rect map)
    {
        CameraFollow2D follow = Object.FindAnyObjectByType<CameraFollow2D>();
        if (follow != null)
        {
            follow.mapMin = map.min;
            follow.mapMax = map.max;
            EditorUtility.SetDirty(follow);
        }

        // 벽 4개: 위 · 아래 · 왼쪽 · 오른쪽 (FarmSetup 이 만든 순서)
        GameObject walls = GameObject.Find("Walls");
        if (walls != null && walls.transform.childCount >= 4)
        {
            // 위쪽은 2칸 내려서 막음: 발만 화면 안에 있고 몸이 화면 밖으로 나가지 않게 (위쪽 나무 밑동 높이)
            float top = map.yMax - TopMargin;
            SetWall(walls.transform.GetChild(0), new Vector2(map.center.x, (top + map.yMax + 1f) / 2f), new Vector2(map.width + 2f, TopMargin + 1f));
            SetWall(walls.transform.GetChild(1), new Vector2(map.center.x, map.yMin - 0.5f), new Vector2(map.width + 2f, 1f));
            SetWall(walls.transform.GetChild(2), new Vector2(map.xMin - 0.5f, map.center.y), new Vector2(1f, map.height + 2f));
            SetWall(walls.transform.GetChild(3), new Vector2(map.xMax + 0.5f, map.center.y), new Vector2(1f, map.height + 2f));
        }

        // 장식 나무(못 베는 테두리 숲)는 배경에 숲이 그려져 있어서 지움. 맵 밖으로 나간 나무도 지움
        GameObject trees = GameObject.Find("Trees");
        if (trees == null) return;
        Rect inside = new Rect(map.xMin + 1.5f, map.yMin + 1f, map.width - 3f, map.height - 3f);
        List<GameObject> remove = new List<GameObject>();
        foreach (Transform t in trees.transform)
        {
            if (t.position.y > map.yMax + 5f) continue;   // 위쪽 숲 맵의 나무는 그대로 (ForestMapSetup)
            bool choppable = t.GetComponent<FarmTree>() != null;
            if (!choppable || !inside.Contains(t.position) || NearBlocker(t.position, 0.6f)) remove.Add(t.gameObject);
        }
        for (int i = 0; i < remove.Count; i++) Object.DestroyImmediate(remove[i]);
    }

    public const float TopMargin = 2f;

    private static void SetWall(Transform wall, Vector2 center, Vector2 size)
    {
        wall.position = center;
        BoxCollider2D col = wall.GetComponent<BoxCollider2D>();
        if (col != null)
        {
            col.size = size;
            col.offset = Vector2.zero;
            EditorUtility.SetDirty(col);
        }
    }

    // ---------- 플레이어 ----------
    private static void ApplyPlayer()
    {
        TopDownPlayer player = Object.FindAnyObjectByType<TopDownPlayer>();
        if (player == null || player.body == null) { Debug.LogWarning("씬에 TopDownPlayer 가 없어요."); return; }

        Sprite[] idle = LoadFrames(CharacterDir, "idle");
        if (idle.Length == 0) { Debug.LogWarning("캐릭터 프레임이 없어요. bash Tools/character_frames.sh 를 먼저 돌려 주세요."); return; }

        // 통째로 키워서 몸·무기·손·이펙트가 어긋나지 않게. 타점도 보이는 크기에 맞춤
        player.transform.localScale = new Vector3(PeopleScale, PeopleScale, 1f);
        player.hitDistance = 1.2f * PeopleScale;
        player.hitRadius = 1.2f * PeopleScale;
        player.bobWhenWalking = false;
        // 몸·무기·이펙트를 한 덩어리로 앞뒤 정렬 (나무 뒤에 서면 무기만 나무 위에 떠 보이지 않게)
        if (player.GetComponent<SortingGroup>() == null) player.gameObject.AddComponent<SortingGroup>();
        player.weaponOffset = Vector2.zero;   // 몸과 무기를 캔버스 가운데끼리 맞춤
        player.body.sprite = idle[0];
        player.body.transform.localPosition = Vector3.zero;
        EditorUtility.SetDirty(player);
        EditorUtility.SetDirty(player.body);

        // 무기 자루를 쥔 손 2개
        Sprite handSprite = LoadSingle(CharacterDir + "hand_0.png");
        player.heldHands = new SpriteRenderer[2];
        for (int i = 0; i < player.heldHands.Length; i++)
        {
            Transform hand = player.transform.Find("Hand" + (i + 1));
            if (hand == null)
            {
                hand = new GameObject("Hand" + (i + 1)).transform;
                hand.SetParent(player.transform, false);
                hand.gameObject.AddComponent<SpriteRenderer>();
            }
            player.heldHands[i] = hand.GetComponent<SpriteRenderer>();
            player.heldHands[i].sprite = handSprite;
            player.heldHands[i].enabled = false;
            player.heldHands[i].sortingOrder = 2;
        }

        // 무기 단계가 낮아 튕길 때: 쾅 이펙트 + 뒤로 밀려남
        BlockedBounce bounce = player.GetComponent<BlockedBounce>();
        if (bounce == null) bounce = player.gameObject.AddComponent<BlockedBounce>();
        SerializedObject bounceSo = new SerializedObject(bounce);
        bounceSo.FindProperty("player").objectReferenceValue = player;
        SetArray(bounceSo.FindProperty("frames"), LoadFrames("Assets/Art/Effects/Frames/", "bang"));
        bounceSo.ApplyModifiedPropertiesWithoutUndo();

        PlayerAnimation anim = player.GetComponent<PlayerAnimation>();
        if (anim == null) anim = player.gameObject.AddComponent<PlayerAnimation>();
        SerializedObject so = new SerializedObject(anim);
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("body").objectReferenceValue = player.body;
        SetArray(so.FindProperty("idle"), idle);
        SetArray(so.FindProperty("run"), LoadFrames(CharacterDir, "run"));
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- 나무 ----------
    // 나무 종류 → 그림 이름 (Frames/tree<이름>_...). 번호는 나무 단계와 같음: 1 초록, 2 노랑, 3 빨강, 4 갈색, 5 검정
    // 자작나무는 1단계의 두 번째 그림(1-2). 소나무 그림은 아직 없어서 초록을 씀
    private static string ArtName(string species)
    {
        if (species == "자작나무") return "1-2";
        return TierOf(species).ToString();
    }

    // 나무 단계 = 필요한 무기 단계 (1 도끼, 2 큰 도끼, 3 톱, 4 원형 톱, 5 전기톱)
    public static int TierOf(string species)
    {
        if (species == "은행나무") return 2;
        if (species == "단풍나무") return 3;
        if (species == "밤나무") return 4;
        if (species == "흑단나무") return 5;
        return 1;
    }

    // 맵마다 심을 나무. 들어오는 자리에서 가까운 나무부터 이 순서로 (쉬운 나무가 가까이 있게)
    private static readonly string[] FarmPlanting =   // 농장: 1, 2단계
    {
        "참나무", "자작나무", "참나무", "은행나무", "자작나무", "참나무",
        "은행나무", "참나무", "은행나무", "자작나무", "은행나무", "은행나무",
    };
    private static readonly string[] ForestPlanting = // 위쪽 숲: 3, 4, 5단계
    {
        "단풍나무", "단풍나무", "단풍나무", "밤나무", "단풍나무", "밤나무",
        "단풍나무", "밤나무", "흑단나무", "밤나무", "흑단나무", "흑단나무",
    };

    [MenuItem("Tree/Plant Trees (나무 5단계 심기)")]
    public static void PlantTrees()
    {
        List<FarmTree> trees = new List<FarmTree>(Object.FindObjectsByType<FarmTree>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        TopDownPlayer player = Object.FindAnyObjectByType<TopDownPlayer>();
        CameraFollow2D cam = Object.FindAnyObjectByType<CameraFollow2D>();
        if (trees.Count == 0 || player == null || cam == null) return;

        Rect farm = Rect.MinMaxRect(cam.mapMin.x, cam.mapMin.y, cam.mapMax.x, cam.mapMax.y);
        List<FarmTree> spare = new List<FarmTree>(trees);
        PlantMap(farm, player.transform.position, FarmPlanting, spare, trees[0]);
        if (GameObject.Find(ForestMapSetup.RootName) != null)
        {
            Rect forest = ForestMapSetup.MapRect;
            PlantMap(forest, new Vector2(ForestMapSetup.ExitX, forest.yMin), ForestPlanting, spare, trees[0]);
        }
        for (int i = 0; i < spare.Count; i++) Object.DestroyImmediate(spare[i].gameObject);   // 남는 나무

        ApplyTrees();
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
    }

    // 맵 하나에 kinds 만큼 심기. 그 맵에 이미 있는 나무부터 쓰고, 모자라면 spare 의 다른 나무를 옮기거나 새로 만듦
    private static void PlantMap(Rect map, Vector2 home, string[] kinds, List<FarmTree> spare, FarmTree sample)
    {
        List<FarmTree> here = new List<FarmTree>();
        for (int i = spare.Count - 1; i >= 0 && here.Count < kinds.Length; i--)
        {
            Vector2 now = spare[i].transform.position;
            if (!map.Contains(now) || !RoomForTree(now, here, 3.8f)) continue;
            here.Add(spare[i]);
            spare.RemoveAt(i);
        }

        System.Random random = new System.Random(5);
        Physics2D.SyncTransforms();
        for (int tries = 0; tries < 12000 && here.Count < kinds.Length; tries++)
        {
            float gap = Mathf.Lerp(TreeGap, MinTreeGap, tries / 10000f);
            Vector2 at = new Vector2(Mathf.Lerp(map.xMin + 3f, map.xMax - 3f, (float)random.NextDouble()),
                                     Mathf.Lerp(map.yMin + 3f, map.yMax - 5f, (float)random.NextDouble()));
            // 벽·장식·다른 나무와 겹치지 않게
            if ((at - home).magnitude < 4f || !RoomForTree(at, here, gap) || Physics2D.OverlapCircle(at, 1.6f) != null) continue;
            FarmTree tree;
            if (spare.Count > 0)
            {
                tree = spare[spare.Count - 1];
                spare.RemoveAt(spare.Count - 1);
            }
            else tree = Object.Instantiate(sample.gameObject, sample.transform.parent).GetComponent<FarmTree>();
            tree.transform.position = at;
            here.Add(tree);
            Physics2D.SyncTransforms();
        }
        if (here.Count < kinds.Length) Debug.LogWarning("자리가 모자라 나무를 " + here.Count + "/" + kinds.Length + "그루만 심었어요");

        here.Sort((FarmTree a, FarmTree b) => ((Vector2)a.transform.position - home).sqrMagnitude.CompareTo(((Vector2)b.transform.position - home).sqrMagnitude));
        for (int i = 0; i < here.Count; i++)
        {
            here[i].data = AssetDatabase.LoadAssetAtPath<TreeData>(TreeDataDir + kinds[i] + ".asset");
            here[i].species = kinds[i];
            here[i].name = kinds[i];
            EditorUtility.SetDirty(here[i]);
        }
    }

    // 나무끼리 몰리지 않고, 길 안내 팻말도 가리지 않는 자리인지
    private static bool RoomForTree(Vector2 at, List<FarmTree> others, float gap)
    {
        for (int i = 0; i < others.Count; i++)
            if (((Vector2)others[i].transform.position - at).magnitude < gap) return false;
        // 다른 맵에서 막 넘어온 플레이어와 겹치지 않게
        foreach (MapExit exit in Object.FindObjectsByType<MapExit>(FindObjectsSortMode.None))
        {
            SerializedObject so = new SerializedObject(exit);
            Vector2 range = so.FindProperty("arriveX").vector2Value;
            Vector2 arrive = new Vector2(Mathf.Clamp(at.x, range.x, range.y), so.FindProperty("arriveY").floatValue);
            if ((arrive - at).magnitude < 2.2f) return false;
        }
        foreach (SortingGroup group in Object.FindObjectsByType<SortingGroup>(FindObjectsSortMode.None))
            if (group.name == "Sign" && ((Vector2)group.transform.position - at).magnitude < 4f) return false;
        return true;
    }

    // 쓰러지는 그림의 마지막 장 = 그루터기
    private static Sprite LastDeathFrame(string n)
    {
        Sprite[] death = LoadFrames(TreeDir, "tree" + n + "_death");
        return death.Length > 0 ? death[death.Length - 1] : null;
    }

    private static void ApplyTrees()
    {
        // 안내 문구
        GameUIController ui = Object.FindAnyObjectByType<GameUIController>(FindObjectsInactive.Include);
        if (ui != null && ui.hintText != null)
        {
            ui.hintText = ui.hintText.Replace("나무 앞에서 휘둘러 베기", "나무가 도망가요! 쫓아가서 베기");
            EditorUtility.SetDirty(ui);
        }

        // 나무 데이터(그림)도 새 그림으로 (FarmTree 가 시작할 때 데이터의 그림을 씀)
        string[] kinds = { "참나무", "소나무", "자작나무", "단풍나무", "은행나무", "밤나무", "흑단나무" };
        for (int i = 0; i < kinds.Length; i++)
        {
            TreeData data = AssetDatabase.LoadAssetAtPath<TreeData>(TreeDataDir + kinds[i] + ".asset");
            if (data == null) continue;
            string n = ArtName(kinds[i]);
            Sprite[] idle = LoadFrames(TreeDir, "tree" + n + "_idle");
            if (idle.Length > 0) data.crownSprite = idle[0];
            Sprite stump = LastDeathFrame(n);
            if (stump != null) data.stumpSprite = stump;
            data.tier = TierOf(kinds[i]);
            EditorUtility.SetDirty(data);
        }

        foreach (FarmTree tree in Object.FindObjectsByType<FarmTree>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string species = tree.data != null ? tree.data.displayName : tree.species;
            string n = ArtName(species);
            Sprite[] idle = LoadFrames(TreeDir, "tree" + n + "_idle");
            if (idle.Length == 0) { Debug.LogWarning("나무 프레임이 없어요. bash Tools/character_frames.sh 를 먼저 돌려 주세요."); return; }

            tree.crown.sprite = idle[0];
            tree.crown.transform.localPosition = Vector3.zero;
            Sprite stump = LastDeathFrame(n);
            if (stump != null) tree.stump.sprite = stump;
            tree.stump.transform.localPosition = Vector3.zero;
            tree.tier = TierOf(species);
            if (tree.data != null)
            {
                tree.health = tree.data.health;
                tree.coins = tree.data.coins;
            }
            tree.tipOver = false;      // 쓰러지는 그림이 따로 있음
            tree.fallSeconds = 0.6f;
            EditorUtility.SetDirty(tree);
            EditorUtility.SetDirty(tree.crown);
            EditorUtility.SetDirty(tree.stump);

            // 그림자를 나무 크기에 맞게
            Transform shadow = tree.transform.Find("Shadow");
            if (shadow != null)
            {
                shadow.localScale = new Vector3(0.7f * TreeScale, 0.7f * TreeScale, 1f);
                shadow.localPosition = new Vector3(0f, 0.075f * TreeScale, 0f);   // 그림 아래 빈칸만큼 올려 뿌리에 붙임
            }

            // 돌아다니다가 플레이어를 보면 도망감. 걷는 그림이 없어서 통통 뛰는 모습으로
            Transform visual = tree.crown.transform.parent;
            visual.localScale = new Vector3(TreeScale, TreeScale, 1f);
            Rigidbody2D rb = tree.GetComponent<Rigidbody2D>();
            if (rb != null) rb.bodyType = RigidbodyType2D.Dynamic;
            WanderMob mob = tree.GetComponent<WanderMob>();
            if (mob == null) mob = tree.gameObject.AddComponent<WanderMob>();
            mob.mobName = species;
            mob.visual = visual;
            mob.look = tree.crown;
            mob.visualScale = TreeScale;
            mob.hopHeight = 0.1f;
            TopDownPlayer player = Object.FindAnyObjectByType<TopDownPlayer>();
            mob.threat = player != null ? player.transform : null;
            EditorUtility.SetDirty(mob);
            CircleCollider2D trunk = tree.GetComponent<CircleCollider2D>();
            // 밑동 앞쪽으로 넉넉히: 플레이어가 바짝 붙어 머리가 나뭇잎에 파묻히지 않게
            if (trunk != null) { trunk.radius = 0.7f; trunk.offset = new Vector2(0f, 0.1f); }
            if (tree.GetComponent<TreeSeeThrough>() == null) tree.gameObject.AddComponent<TreeSeeThrough>();

            TreeAnimation anim = tree.GetComponent<TreeAnimation>();
            if (anim == null) anim = tree.gameObject.AddComponent<TreeAnimation>();
            SerializedObject so = new SerializedObject(anim);
            so.FindProperty("tree").objectReferenceValue = tree;
            so.FindProperty("mob").objectReferenceValue = mob;
            so.FindProperty("look").objectReferenceValue = tree.crown;
            SetArray(so.FindProperty("idle"), idle);
            SetArray(so.FindProperty("run"), new Sprite[0]);
            SetArray(so.FindProperty("hit"), LoadFrames(TreeDir, "tree" + n + "_hit"));   // 빨갛게 (흔들리는 건 FarmTree)
            so.FindProperty("hitFps").floatValue = 10f;
            so.FindProperty("deathFps").floatValue = 10f;
            SetArray(so.FindProperty("death"), LoadFrames(TreeDir, "tree" + n + "_death"));
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // ---------- 그림 불러오기 ----------
    // 캐릭터 동작 한 벌 (예: "axe" → axe_0.png, axe_1.png ...). GameUISetup 이 무기마다 공격 그림을 넣을 때 씀
    public static Sprite[] LoadCharacterFrames(string name)
    {
        return LoadFrames(CharacterDir, name);
    }

    // name_0.png, name_1.png ... 순서대로 (없으면 멈춤)
    private static Sprite[] LoadFrames(string dir, string name)
    {
        List<Sprite> list = new List<Sprite>();
        for (int i = 0; i < 64; i++)
        {
            Sprite s = LoadSingle(dir + name + "_" + i + ".png");
            if (s == null) break;
            list.Add(s);
        }
        return list.ToArray();
    }

    private static Sprite LoadSingle(string path)
    {
        if (AssetImporter.GetAtPath(path) == null) return null;
        SetupFrameImport(path);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // 도트 그림 설정: 또렷하게(Point), 압축 없이, 발밑이 기준점
    private static void SetupFrameImport(string path)
    {
        TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(path);
        TextureImporterSettings st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);
        bool changed = imp.textureType != TextureImporterType.Sprite
            || imp.spriteImportMode != SpriteImportMode.Single
            || imp.spritePixelsPerUnit != ArtPPU
            || imp.filterMode != FilterMode.Point
            || imp.textureCompression != TextureImporterCompression.Uncompressed
            || st.spriteAlignment != (int)SpriteAlignment.BottomCenter;
        if (!changed) return;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = ArtPPU;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.ReadTextureSettings(st);
        st.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        st.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(st);
        imp.SaveAndReimport();
    }

    private static Sprite LoadSprite(string path)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s != null) return s;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            Sprite sp = o as Sprite;
            if (sp != null) return sp;
        }
        return null;
    }

    private static void SetArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
    }
}
