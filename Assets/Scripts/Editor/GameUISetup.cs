using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

// 메뉴: Tree > Build Game UI
// 1) Assets/UI/GameUI.Art.uss : aseprite 그림을 USS에서 쓰도록 연결 (UI Builder에서도 그림이 보임)
// 2) Assets/UI/GameTheme.tss, GamePanelSettings.asset : UI Toolkit 화면 설정
// 3) Assets/Scenes/GameUI.unity : 카메라 + UIDocument + GameUIController
// 메뉴: Tree > Build UI Test Scene → Assets/Scenes/UITest.unity (위 + UITester 시험 버튼)
public static class GameUISetup
{
    const string UIDir = "Assets/UI";
    const string ScenePath = "Assets/Scenes/GameUI.unity";
    const string TestScenePath = "Assets/Scenes/UITest.unity";

    // USS 클래스 이름 → aseprite 파일
    static readonly (string cls, string path)[] ArtClasses =
    {
        ("art-slot", "Assets/Art/UI/inventory.aseprite"),
        ("art-slot-sword", "Assets/Art/UI/inventory_sword.aseprite"),
        ("art-slot-head", "Assets/Art/UI/inventory_head.aseprite"),
        ("art-tree-count", "Assets/Art/UI/tree_count.aseprite"),
        ("art-coin", "Assets/Art/UI/coin.aseprite"),
        ("art-setting", "Assets/Art/UI/setting.aseprite"),
    };

    // 이름, 파일, 계속 움직이는 무기인지
    static readonly (string name, string path, bool loop)[] Weapons =
    {
        ("도끼", "Assets/Art/Weapons/axe.aseprite", false),
        ("전기톱", "Assets/Art/Weapons/chainsaw.aseprite", true),
        ("큰 도끼", "Assets/Art/Weapons/greataxe.aseprite", false),
    };
    const string SlashPath = "Assets/Art/Effects/slash.aseprite";

    [MenuItem("Tree/Build Game UI")]
    public static void Build() => BuildScene(ScenePath, false);

    [MenuItem("Tree/Build UI Test Scene")]
    public static void BuildTest() => BuildScene(TestScenePath, true);

    static void BuildScene(string path, bool withTester)
    {
        var panel = PrepareUIAssets();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.16f, 0.18f);
        cam.transform.position = new Vector3(0, 0, -10);

        var ui = CreateUI(panel);
        if (withTester) ui.gameObject.AddComponent<UITester>();

        EditorSceneManager.SaveScene(scene, path);
        AssetDatabase.SaveAssets();
        Debug.Log("GameUI: scene created at " + path);
    }

    // UIDocument + GameUIController (무기·이펙트 데이터 채움). FarmSetup 에서도 씀.
    public static GameUIController CreateUI(PanelSettings panel)
    {
        var uiGo = new GameObject("GameUI");
        var doc = uiGo.AddComponent<UIDocument>();
        doc.panelSettings = panel;
        doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UIDir + "/GameUI.uxml");
        var ctrl = uiGo.AddComponent<GameUIController>();
        foreach (var w in Weapons)
            ctrl.weapons.Add(new WeaponEntry { displayName = w.name, anim = LoadAnim(w.path), loopIdle = w.loop });
        ctrl.slash = LoadAnim(SlashPath);
        return ctrl;
    }

    // 그림 USS + 패널 설정을 만들고 패널 설정을 돌려줌
    public static PanelSettings PrepareUIAssets()
    {
        WriteArtUss();
        return MakePanelSettings();
    }

    static Sprite FirstSprite(string path) =>
        AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name).FirstOrDefault();

    static void WriteArtUss()
    {
        var sb = new StringBuilder();
        sb.AppendLine("/* 자동 생성 파일 (Tree > Build Game UI). 직접 고치지 마세요. */");
        foreach (var (cls, path) in ArtClasses)
        {
            var sprite = FirstSprite(path);
            if (sprite == null) { Debug.LogError("그림을 찾을 수 없어요: " + path); continue; }
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string guid, out long fileId);
            sb.AppendLine($".{cls} {{ background-image: url(\"project://database/{path}?fileID={fileId}&guid={guid}&type=3#{sprite.name}\"); }}");
        }
        File.WriteAllText(UIDir + "/GameUI.Art.uss", sb.ToString());
        AssetDatabase.ImportAsset(UIDir + "/GameUI.Art.uss");
        AssetDatabase.ImportAsset(UIDir + "/GameUI.uxml", ImportAssetOptions.ForceUpdate);
    }

    static PanelSettings MakePanelSettings()
    {
        string themePath = UIDir + "/GameTheme.tss";
        if (!File.Exists(themePath))
        {
            File.WriteAllText(themePath, "@import url(\"unity-theme://default\");\n");
            AssetDatabase.ImportAsset(themePath);
        }

        string panelPath = UIDir + "/GamePanelSettings.asset";
        var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(panelPath);
        if (panel == null)
        {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(panel, panelPath);
        }
        panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(themePath);
        panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panel.referenceResolution = new Vector2Int(1920, 1080);
        panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        panel.match = 0.5f;
        EditorUtility.SetDirty(panel);
        return panel;
    }

    // Aseprite Importer가 만든 애니메이션 클립에서 프레임 순서와 시간을 읽는다
    static SpriteAnim LoadAnim(string path)
    {
        var all = AssetDatabase.LoadAllAssetsAtPath(path);
        var clip = all.OfType<AnimationClip>().FirstOrDefault();
        var anim = new SpriteAnim { canvasSize = CanvasSize(path) };
        if (clip == null)
        {
            anim.frames = new[] { FirstSprite(path) };
            anim.durations = new[] { 0.1f };
            return anim;
        }
        var binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).First(b => b.propertyName == "m_Sprite");
        var keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
        // 마지막 키는 끝 시간을 표시하는 중복 키
        int n = keys.Length - 1;
        anim.frames = new Sprite[n];
        anim.durations = new float[n];
        for (int i = 0; i < n; i++)
        {
            anim.frames[i] = (Sprite)keys[i].value;
            anim.durations[i] = Mathf.Max(0.01f, keys[i + 1].time - keys[i].time);
        }
        return anim;
    }

    // aseprite 파일 머리말에서 캔버스 너비 읽기
    static int CanvasSize(string path)
    {
        using var f = File.OpenRead(path);
        var b = new byte[10];
        f.Read(b, 0, 10);
        return b[8] | (b[9] << 8);
    }
}
