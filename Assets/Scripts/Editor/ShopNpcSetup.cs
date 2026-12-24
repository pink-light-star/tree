using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.Rendering;

// 박채완 님 상점(상점 NPC·상점 방·맵 이동)을 Farm 씬에 놓는다.
// 메뉴 Tree > Add Shop NPC To Farm (다시 눌러도 예전 것을 지우고 새로 놓음)
//  - 오른쪽 가로 길 끝의 '상점 입구'로 걸어 들어가면 "상점으로 가시겠습니까?" → 예 → 상점 방(ShopRoom 프리팹, x=40)으로 이동
//  - 상점 방의 상점 NPC(ShopNpc 프리팹, 박채완 님 텍스처) 앞에서 F → 골드로 사는 상점 창(ShopUI)
//  - 상점 방 아래쪽 문으로 나가면 농장으로 돌아옴
// 위치·카메라 값은 박채완 님 Main 씬과 같게 맞춤.
public static class ShopNpcSetup
{
    const string ScenePath = "Assets/Scenes/Farm.unity";
    const string ShopRoomPrefab = "Assets/Scripts/Character/ShopRoom.prefab";
    const string ShopNpcPrefab = "Assets/Scripts/Character/ShopNpc.prefab";
    const string FontPath = "Assets/Fonts/CookieRun-Bold.otf";
    const string LabelFontPath = "Assets/Fonts/CookieRun-Bold Label.asset";   // TextMeshPro 용 (상인 머리 위 글씨에 쓰는 글자만)

    static readonly Vector2 RoomPos = new Vector2(40f, -0.195f);
    static readonly Vector3 RoomScale = new Vector3(1.4304668f, 1.6675684f, 1f);
    static readonly Vector2 NpcPos = new Vector2(44.6f, -3f);
    static readonly Vector2 RoomCamera = new Vector2(40f, 0f);
    static readonly Vector2 RoomSpawn = new Vector2(41f, -4.5f);
    // 농장 쪽 입구: 맵 오른쪽 끝(카메라의 mapMax) 바로 안쪽. 배경 오른쪽의 나무와 덤불 사이 빈 길 높이
    const float EntranceY = 0.4f;
    static readonly Vector2 EntranceSize = new Vector2(1.2f, 3f);

    // 팻말 자리 (기둥 밑): 상점 입구 기준 / 상점 방 가운데 기준
    static readonly Vector2 ShopSignAt = new Vector2(-1.6f, 1.5f);
    static readonly Vector2 FarmSignAt = new Vector2(-1.9f, -3.9f);

    const string Hint = "   ·   오른쪽 길 끝 = 상점 (상인 앞에서 F)";

    [MenuItem("Tree/Add Shop NPC To Farm")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 배경을 바꾸면 맵 크기가 달라지므로 입구 자리는 맵 오른쪽 끝에서 계산
        var follow = Object.FindAnyObjectByType<CameraFollow2D>();
        float mapRight = follow != null ? follow.mapMax.x : 24f;
        var EntrancePos = new Vector2(mapRight - EntranceSize.x / 2f, EntranceY);
        var FarmReturn = new Vector2(mapRight - 3f, EntranceY);
        var FarmCamera = new Vector2(mapRight - 10f, EntranceY);

        foreach (var name in new[] { "ShopRoom", "ShopNpc", "상점 입구" })
        {
            GameObject old;
            while ((old = GameObject.Find(name)) != null) Object.DestroyImmediate(old);
        }

        // 입구 자리를 막는 장식 나무는 치움
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (t == null || !t.name.Contains("(장식)")) continue;
            if (Vector2.Distance(t.position, EntrancePos) < 2.2f) Object.DestroyImmediate(t.gameObject);
        }

        // 상점 방
        var room = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ShopRoomPrefab), scene);
        room.name = "ShopRoom";
        room.transform.position = RoomPos;
        room.transform.localScale = RoomScale;
        // 바닥 그림은 항상 맨 뒤에 (같은 순서면 플레이어가 방 가운데보다 위로 갈 때 그림 뒤로 사라짐)
        room.GetComponent<SpriteRenderer>().sortingOrder = -200;
        // 나가는 곳은 아래쪽 하나만: 프리팹의 왼쪽 끝 출구는 벽으로 바꿈
        foreach (var col in room.GetComponents<BoxCollider2D>())
            if (col.isTrigger && col.offset.x < -5f) col.isTrigger = false;
        var back = room.GetComponentInChildren<TreeRoomTransition>(true);
        if (back != null)
        {
            var so = new SerializedObject(back);
            so.FindProperty("cameraPosition").vector2Value = FarmCamera;
            so.FindProperty("playerPosition").vector2Value = FarmReturn;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else Debug.LogWarning("ShopNpcSetup: ShopRoom 프리팹에 TreeRoomTransition 이 없어요 (상점에서 못 나옴)");

        // 상점 NPC
        var player = Object.FindAnyObjectByType<TopDownPlayer>();
        var shopUI = Object.FindAnyObjectByType<ShopUI>(FindObjectsInactive.Include);
        var npc = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ShopNpcPrefab), scene);
        npc.name = "ShopNpc";
        npc.transform.position = NpcPos;
        var npcComp = npc.GetComponent<ShopNpc>();
        {
            var so = new SerializedObject(npcComp);
            so.FindProperty("player").objectReferenceValue = player != null ? player.transform : null;
            so.FindProperty("shopUI").objectReferenceValue = shopUI;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 상인 그림: 성윤지 님 NPC (Tools/character_frames.sh 가 뽑은 npc_N.png).
        // 프리팹의 임시 그림은 끄고 자식 "Look" 에 보여 줌 (박채완 님 프리팹은 그대로)
        Sprite[] npcFrames = TeamArtSetup.LoadCharacterFrames("npc");
        if (npcFrames.Length > 0)
        {
            npc.GetComponent<SpriteRenderer>().enabled = false;
            var look = new GameObject("Look");
            look.transform.SetParent(npc.transform, false);
            float inverse = TeamArtSetup.PeopleScale / npc.transform.localScale.x;   // 부모가 줄어 있어도 플레이어와 같은 크기로
            look.transform.localScale = new Vector3(inverse, inverse, 1f);
            var sr = look.AddComponent<SpriteRenderer>();
            sr.sprite = npcFrames[0];
            sr.sortingOrder = 0;   // 플레이어와 앞뒤가 자연스럽게 바뀌게
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            // "상점 [F]" 글씨를 머리 위로
            var popup = npc.transform.Find("Popup") as RectTransform;
            if (popup != null) popup.anchoredPosition = new Vector2(0f, 1.95f * inverse);
            UseGameFont(npc);
            var loop = new SerializedObject(look.AddComponent<SpriteLoop>());
            var list = loop.FindProperty("frames");
            list.arraySize = npcFrames.Length;
            for (int i = 0; i < npcFrames.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = npcFrames[i];
            loop.ApplyModifiedPropertiesWithoutUndo();
        }

        // 농장 쪽 입구 (밟으면 물어보고 상점 방으로)
        var door = new GameObject("상점 입구");
        door.transform.position = EntrancePos;
        var box = door.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = EntranceSize;
        var go = door.AddComponent<ShopRoomTransition>();
        {
            var so = new SerializedObject(go);
            so.FindProperty("cameraPosition").vector2Value = RoomCamera;
            so.FindProperty("playerPosition").vector2Value = RoomSpawn;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        AddSigns(door.transform, room.transform);

        // 안내 문구
        var ui = Object.FindAnyObjectByType<GameUIController>(FindObjectsInactive.Include);
        if (ui != null && !string.IsNullOrEmpty(ui.hintText) && !ui.hintText.Contains("상점"))
        {
            ui.hintText += Hint;
            EditorUtility.SetDirty(ui);
        }

        if (player == null) Debug.LogWarning("ShopNpcSetup: Farm 씬에 TopDownPlayer 가 없어요");
        if (shopUI == null) Debug.LogWarning("ShopNpcSetup: Farm 씬에 ShopUI 가 없어요 (F 를 눌러도 상점 창이 안 열림)");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"ShopNpcSetup: 끝 (player={(player != null)}, shopUI={(shopUI != null)}, back={(back != null)})");
    }

    // 상인 머리 위 "상점 [F]" 를 쿠키런 글꼴로 (프리팹은 그대로, 씬에서만)
    public static void UseGameFont(GameObject npc)
    {
        TMP_Text label = npc.GetComponentInChildren<TMP_Text>(true);
        if (label == null) return;
        TMP_FontAsset font = LabelFont(label.text);
        if (font == null) return;
        // 뒤 그림과 겹쳐도 잘 보이게 갈색 테두리
        Material look = font.material;
        look.EnableKeyword("OUTLINE_ON");
        look.SetColor("_OutlineColor", new Color(0.25f, 0.12f, 0.05f));
        look.SetFloat("_OutlineWidth", 0.3f);
        look.SetFloat("_FaceDilate", 0.3f);   // 테두리만큼 글씨가 가늘어지지 않게
        EditorUtility.SetDirty(look);
        label.font = font;
        label.fontSharedMaterial = font.material;
        EditorUtility.SetDirty(label);
    }

    static TMP_FontAsset LabelFont(string text)
    {
        var made = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LabelFontPath);
        if (made != null && made.HasCharacters(text)) return made;
        var source = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (source == null) { Debug.LogWarning("글꼴이 없어요: " + FontPath); return null; }
        TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 512, 512);
        if (!font.TryAddCharacters(text, out string missing)) Debug.LogWarning("쿠키런에 없는 글자: " + missing);
        font.atlasPopulationMode = AtlasPopulationMode.Static;   // 플레이할 때마다 파일이 바뀌지 않게
        font.name = "CookieRun-Bold Label";
        AssetDatabase.DeleteAsset(LabelFontPath);
        AssetDatabase.CreateAsset(font, LabelFontPath);
        font.material.name = font.name + " Material";
        font.atlasTexture.name = font.name + " Atlas";
        AssetDatabase.AddObjectToAsset(font.material, font);
        AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
        AssetDatabase.SaveAssets();
        return font;
    }

    // 길 안내 팻말만 다시 놓기 (상점 방·NPC 는 안 건드림)
    [MenuItem("Tree/Update Signs (팻말 다시 놓기)")]
    public static void UpdateSigns()
    {
        var door = GameObject.Find("상점 입구");
        var room = GameObject.Find("ShopRoom");
        if (door == null || room == null) { Debug.LogWarning("Farm 씬을 연 다음 눌러 주세요 (상점 입구나 ShopRoom 이 없어요)"); return; }
        AddSigns(door.transform, room.transform);
        EditorSceneManager.MarkSceneDirty(door.scene);
    }

    static void AddSigns(Transform door, Transform room)
    {
        foreach (var parent in new[] { door, room })
        {
            Transform old;
            while ((old = parent.Find("Sign")) != null) Object.DestroyImmediate(old.gameObject);
        }
        AddSign(door, (Vector2)door.position + ShopSignAt, "sign_shop", "상점", 0.2f);
        AddSign(room, (Vector2)room.position + FarmSignAt, "sign_farm", "농장", 0.03f);
    }

    // 나무 팻말 (그림은 Tools/signs.lua) + 글자. worldPos = 기둥 밑, textX = 판 가운데에서 글자까지
    public static void AddSign(Transform parent, Vector2 worldPos, string art, string text, float textX)
    {
        var sign = new GameObject("Sign");
        sign.transform.position = worldPos;
        sign.transform.SetParent(parent, true);   // 방이 늘어나 있어도 팻말은 안 늘어나게
        sign.AddComponent<SortingGroup>();        // 그림과 글자를 한 덩어리로 (플레이어가 앞뒤로 지나감)

        var board = new GameObject("Board").AddComponent<SpriteRenderer>();
        board.transform.SetParent(sign.transform, false);
        board.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/World/Signs/" + art + ".png");

        var label = new GameObject("Text");
        label.transform.SetParent(sign.transform, false);
        label.transform.localPosition = new Vector3(textX, 1.2f, 0f);
        var tm = label.AddComponent<TextMesh>();
        tm.text = text;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.fontSize = 64;
        tm.characterSize = 0.062f;
        tm.color = new Color32(255, 236, 190, 255);
        var renderer = label.GetComponent<MeshRenderer>();
        var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (font != null)
        {
            tm.font = font;
            renderer.sharedMaterial = font.material;
        }
        renderer.sortingOrder = 1;
    }
}
