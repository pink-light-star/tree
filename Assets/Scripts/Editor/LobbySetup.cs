using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// MainLobby 씬에 메인 화면(성윤지 님 그림)과 시작 버튼(잎사귀)을 만듦.
//   메뉴: Tree/Build Main Lobby (메인 로비)
//   - 배경: Assets/Art/UI/Lobby/lobby_bg.png (메인화면.aseprite 에서 뽑음)
//   - 버튼: Assets/Art/UI/Lobby/lobby_button.png (버튼.aseprite, 그림에 그려진 자리 그대로)
//   - 빌드 씬 목록에서 MainLobby 를 맨 앞(게임을 켜면 처음 나오는 씬)으로, Farm 을 그다음으로
public static class LobbySetup
{
    private const string ScenePath = "Assets/Scenes/MainLobby.unity";
    private const string FarmPath = "Assets/Scenes/Farm.unity";
    private const string ArtDir = "Assets/Art/UI/Lobby/";

    // 버튼이 메인화면 그림(1280x720)에서 있는 자리: 왼쪽 위 기준 x, y, 가로, 세로
    private static readonly Rect ButtonInArt = new Rect(116, 293, 428, 182);
    private const float ArtWidth = 1280f;

    [MenuItem("Tree/Build Main Lobby (메인 로비)")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject old = GameObject.Find("LobbyUI");
        if (old != null) Object.DestroyImmediate(old);
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        Sprite bg = LoadUISprite(ArtDir + "lobby_bg.png");
        Sprite leaf = LoadUISprite(ArtDir + "lobby_button.png");
        Font bold = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/CookieRun-Bold.otf");

        // 캔버스 (1920x1080 기준)
        GameObject root = new GameObject("LobbyUI", typeof(RectTransform));
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        // 배경 (화면 가득)
        RectTransform bgRt = NewRect(root.transform, "Background");
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        Image bgImg = bgRt.gameObject.AddComponent<Image>();
        bgImg.sprite = bg;
        bgImg.raycastTarget = false;

        // 시작 버튼: 그림에 그려진 자리 그대로 (1280 그림 → 1920 화면은 1.5배)
        float k = 1920f / ArtWidth;
        RectTransform btn = NewRect(root.transform, "StartButton");
        btn.anchorMin = btn.anchorMax = new Vector2(0f, 1f);   // 왼쪽 위 기준
        btn.pivot = new Vector2(0.5f, 0.5f);
        btn.sizeDelta = new Vector2(ButtonInArt.width * k, ButtonInArt.height * k);
        btn.anchoredPosition = new Vector2((ButtonInArt.x + ButtonInArt.width / 2f) * k, -(ButtonInArt.y + ButtonInArt.height / 2f) * k);

        RectTransform art = NewRect(btn, "Leaf");
        art.anchorMin = Vector2.zero;
        art.anchorMax = Vector2.one;
        art.offsetMin = Vector2.zero;
        art.offsetMax = Vector2.zero;
        Image leafImg = art.gameObject.AddComponent<Image>();
        leafImg.sprite = leaf;

        Button button = btn.gameObject.AddComponent<Button>();
        button.targetGraphic = leafImg;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, 1f, 0.85f);
        colors.pressedColor = new Color(0.85f, 0.95f, 0.8f);
        button.colors = colors;
        Navigation nav = button.navigation;
        nav.mode = Navigation.Mode.None;
        button.navigation = nav;

        RectTransform labelRt = NewRect(art, "Label");
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = new Vector2(0f, 10f);
        labelRt.offsetMax = Vector2.zero;
        Text label = labelRt.gameObject.AddComponent<Text>();
        label.text = "시작하기";
        label.font = bold;
        label.fontSize = 64;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(0.22f, 0.4f, 0.18f);
        label.raycastTarget = false;
        Outline outline = labelRt.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.9f);
        outline.effectDistance = new Vector2(3f, -3f);

        // 안내 (오른쪽 아래)
        RectTransform hintRt = NewRect(root.transform, "Hint");
        hintRt.anchorMin = hintRt.anchorMax = new Vector2(0f, 0f);
        hintRt.pivot = new Vector2(0f, 0f);
        hintRt.anchoredPosition = new Vector2(48f, 40f);
        hintRt.sizeDelta = new Vector2(800f, 50f);
        Text hint = hintRt.gameObject.AddComponent<Text>();
        hint.text = "잎사귀를 누르거나 Enter";
        hint.font = bold;
        hint.fontSize = 30;
        hint.color = new Color(1f, 1f, 1f, 0.85f);
        hint.raycastTarget = false;

        MainLobbyUI ui = root.AddComponent<MainLobbyUI>();
        SerializedObject so = new SerializedObject(ui);
        so.FindProperty("startButton").objectReferenceValue = button;
        so.FindProperty("startArt").objectReferenceValue = art;
        so.ApplyModifiedPropertiesWithoutUndo();

        AddSettings(root.transform, ui);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        PutLobbyFirst();
        Debug.Log("메인 로비: MainLobby 씬에 배경과 시작 버튼을 만들고, 게임이 로비에서 시작하게 했어요.");
    }

    // 지금 로비는 그대로 두고 설정 버튼과 창만 넣음 (이미 있으면 새로 바꿈)
    [MenuItem("Tree/Add Lobby Settings (로비 설정 창)")]
    public static void AddSettingsToLobby()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        MainLobbyUI ui = Object.FindAnyObjectByType<MainLobbyUI>();
        if (ui == null) { Debug.LogWarning("MainLobby 씬에 LobbyUI 가 없어요. Tree > Build Main Lobby 를 먼저 눌러 주세요."); return; }
        AddSettings(ui.transform, ui);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // 오른쪽 위 잎사귀 버튼 "설정" + 누르면 뜨는 창 (농장의 설정 창과 같음)
    private static void AddSettings(Transform root, MainLobbyUI ui)
    {
        foreach (string name in new[] { "SoundButton", "SoundWindow", "SettingsButton", "SettingsWindow" })
        {
            Transform old = root.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        RectTransform btn = NewRect(root, "SettingsButton");
        btn.anchorMin = btn.anchorMax = btn.pivot = new Vector2(1f, 1f);   // 오른쪽 위 기준
        btn.sizeDelta = new Vector2(ButtonInArt.width, ButtonInArt.height) * 0.8f;
        btn.anchoredPosition = new Vector2(-28f, -24f);
        Image leaf = btn.gameObject.AddComponent<Image>();
        leaf.sprite = LoadUISprite(ArtDir + "lobby_button.png");
        Button button = btn.gameObject.AddComponent<Button>();
        button.targetGraphic = leaf;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, 1f, 0.85f);
        colors.pressedColor = new Color(0.85f, 0.95f, 0.8f);
        button.colors = colors;
        Navigation nav = button.navigation;
        nav.mode = Navigation.Mode.None;
        button.navigation = nav;

        RectTransform labelRt = NewRect(btn, "Label");
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = new Vector2(0f, 6f);
        labelRt.offsetMax = Vector2.zero;
        Text label = labelRt.gameObject.AddComponent<Text>();
        label.text = "설정";
        label.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/CookieRun-Bold.otf");
        label.fontSize = 38;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(0.22f, 0.4f, 0.18f);
        label.raycastTarget = false;
        Outline outline = labelRt.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        Button close, quit;
        GameObject window = GameUISetup.BuildSettingsWindow(root, true, out close, out quit);
        window.SetActive(false);

        SerializedObject so = new SerializedObject(ui);
        so.FindProperty("settingsButton").objectReferenceValue = button;
        so.FindProperty("settingsWindow").objectReferenceValue = window;
        so.FindProperty("settingsClose").objectReferenceValue = close;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // 빌드 씬 목록: MainLobby → Farm → 나머지
    private static void PutLobbyFirst()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = scenes.Count - 1; i >= 0; i--)
        {
            if (scenes[i].path == ScenePath || scenes[i].path == FarmPath) scenes.RemoveAt(i);
        }
        scenes.Insert(0, new EditorBuildSettingsScene(FarmPath, true));
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static RectTransform NewRect(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // 그림 설정: UI 용 스프라이트, 압축 없이 (손그림이라 부드럽게)
    private static Sprite LoadUISprite(string path)
    {
        TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp == null) { Debug.LogWarning("그림이 없어요: " + path); return null; }
        if (imp.textureType != TextureImporterType.Sprite || imp.textureCompression != TextureImporterCompression.Uncompressed || imp.mipmapEnabled)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
