using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// 팀원이 그린 배경 · 플레이어 그림을 Farm 씬에 적용.
//   메뉴: Tree/Apply Team Art (배경·캐릭터)
//   - 배경: Assets/Art/Backgrounds/배경.png 를 맵 전체에 깔고, 임시 잔디 타일은 숨김
//   - 캐릭터: Assets/Art/Character/Frames/ 의 idle/run/attack 그림을 PlayerAnimation 에 넣음
//     (프레임 png 는 bash Tools/character_frames.sh 로 aseprite/gif 에서 뽑음)
// Tree/Build Farm Scene 으로 씬을 새로 만들어도 마지막에 이걸 불러서 같이 적용됨.
public static class TeamArtSetup
{
    private const string FarmScenePath = "Assets/Scenes/Farm.unity";
    private const string BackgroundPath = "Assets/Art/Backgrounds/배경.png";
    private const string FramesDir = "Assets/Art/Character/Frames/";
    private const float CharacterPPU = 40f;   // 50픽셀 키 → 1.25칸

    [MenuItem("Tree/Apply Team Art (배경·캐릭터)")]
    private static void ApplyToFarm()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(FarmScenePath, OpenSceneMode.Single);
        ApplyToOpenScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("팀 그림 적용: Farm 씬에 배경과 플레이어 그림을 넣었어요.");
    }

    // 지금 열린 씬에 적용 (FarmSetup 에서도 부름)
    public static void ApplyToOpenScene()
    {
        ApplyBackground();
        ApplyPlayer();
    }

    // ---------- 배경 ----------
    private static void ApplyBackground()
    {
        Sprite bg = LoadSprite(BackgroundPath);
        if (bg == null) { Debug.LogWarning("배경 그림이 없어요: " + BackgroundPath); return; }

        // 맵 크기 (카메라가 따라가는 범위)
        Vector2 min = new Vector2(-24, -16);
        Vector2 max = new Vector2(24, 16);
        CameraFollow2D follow = Object.FindAnyObjectByType<CameraFollow2D>();
        if (follow != null) { min = follow.mapMin; max = follow.mapMax; }
        Vector2 mapSize = max - min;

        GameObject old = GameObject.Find("Background");
        if (old != null) Object.DestroyImmediate(old);
        GameObject go = new GameObject("Background");
        go.transform.position = new Vector3((min.x + max.x) / 2f, (min.y + max.y) / 2f, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = bg;
        sr.sortingOrder = -200;   // 모든 것보다 뒤
        // 그림 비율은 그대로 두고 맵을 다 덮게 (넘치는 쪽은 맵 밖이라 안 보임)
        Vector2 size = bg.bounds.size;
        float scale = Mathf.Max(mapSize.x / size.x, mapSize.y / size.y);
        go.transform.localScale = new Vector3(scale, scale, 1f);

        // 임시 잔디·길 타일은 숨김 (지우지 않고 꺼 둠: Hierarchy 의 Grid/Ground 에서 다시 켤 수 있음)
        foreach (TilemapRenderer tr in Object.FindObjectsByType<TilemapRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tr.gameObject.name == "Ground") tr.enabled = false;
        }
    }

    // ---------- 플레이어 ----------
    private static void ApplyPlayer()
    {
        TopDownPlayer player = Object.FindAnyObjectByType<TopDownPlayer>();
        if (player == null || player.body == null) { Debug.LogWarning("씬에 TopDownPlayer 가 없어요."); return; }

        Sprite[] idle = LoadFrames("idle");
        Sprite[] run = LoadFrames("run");
        Sprite[] attack = LoadFrames("attack");
        if (idle.Length == 0) { Debug.LogWarning("캐릭터 프레임이 없어요. bash Tools/character_frames.sh 를 먼저 돌려 주세요."); return; }

        player.bobWhenWalking = false;
        player.body.sprite = idle[0];
        player.body.transform.localPosition = Vector3.zero;
        EditorUtility.SetDirty(player);
        EditorUtility.SetDirty(player.body);

        PlayerAnimation anim = player.GetComponent<PlayerAnimation>();
        if (anim == null) anim = player.gameObject.AddComponent<PlayerAnimation>();
        SerializedObject so = new SerializedObject(anim);
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("body").objectReferenceValue = player.body;
        SetArray(so.FindProperty("idle"), idle);
        SetArray(so.FindProperty("run"), run);
        SetArray(so.FindProperty("attack"), attack);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // idle_0.png, idle_1.png ... 순서대로 (없으면 멈춤)
    private static Sprite[] LoadFrames(string name)
    {
        List<Sprite> list = new List<Sprite>();
        for (int i = 0; i < 64; i++)
        {
            string path = FramesDir + name + "_" + i + ".png";
            if (AssetImporter.GetAtPath(path) == null) break;
            SetupFrameImport(path);
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s != null) list.Add(s);
        }
        return list.ToArray();
    }

    // 도트 그림 설정: 또렷하게(Point), 압축 없이, 발밑이 기준점
    private static void SetupFrameImport(string path)
    {
        TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(path);
        TextureImporterSettings st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);
        bool changed = imp.textureType != TextureImporterType.Sprite
            || imp.spriteImportMode != SpriteImportMode.Single
            || imp.spritePixelsPerUnit != CharacterPPU
            || imp.filterMode != FilterMode.Point
            || imp.textureCompression != TextureImporterCompression.Uncompressed
            || st.spriteAlignment != (int)SpriteAlignment.BottomCenter;
        if (!changed) return;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = CharacterPPU;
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
