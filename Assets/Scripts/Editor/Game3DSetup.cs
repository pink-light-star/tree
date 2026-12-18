using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 메뉴: Tree > Build 3D Game Scene
// Assets/Scenes/Game3D.unity : 땅 + 나무(진짜 나무 종류, 임시 도형) + 1인칭 플레이어 + 기존 UI Toolkit 화면
// 프로젝트는 2D 템플릿이라, 2D 렌더러는 그대로 두고 3D 렌더러(Renderer3D)를 하나 추가해서 이 씬 카메라만 쓴다.
public static class Game3DSetup
{
    const string ScenePath = "Assets/Scenes/Game3D.unity";
    const string MatDir = "Assets/Art/Materials";
    const string PipelinePath = "Assets/Settings/UniversalRP.asset";
    const string Renderer3DPath = "Assets/Settings/Renderer3D.asset";

    // 진짜 나무 종류 (모양은 임시 도형)
    enum Shape { Round, Tall }
    struct Species
    {
        public string name; public Color trunk, leaves; public Shape shape;
        public float height, width; public int hits;
    }
    static readonly Species[] AllSpecies =
    {
        new Species { name = "참나무", trunk = new Color(0.42f, 0.29f, 0.18f), leaves = new Color(0.25f, 0.52f, 0.22f), shape = Shape.Round, height = 3.2f, width = 3.6f, hits = 3 },
        new Species { name = "소나무", trunk = new Color(0.55f, 0.30f, 0.20f), leaves = new Color(0.12f, 0.36f, 0.22f), shape = Shape.Tall, height = 4.5f, width = 2.2f, hits = 4 },
        new Species { name = "자작나무", trunk = new Color(0.92f, 0.91f, 0.86f), leaves = new Color(0.55f, 0.75f, 0.32f), shape = Shape.Round, height = 4.0f, width = 2.4f, hits = 2 },
        new Species { name = "단풍나무", trunk = new Color(0.38f, 0.26f, 0.18f), leaves = new Color(0.85f, 0.35f, 0.15f), shape = Shape.Round, height = 3.4f, width = 3.2f, hits = 3 },
    };

    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    [MenuItem("Tree/Build 3D Game Scene")]
    public static void Build()
    {
        mats.Clear();
        var panel = GameUISetup.PrepareUIAssets();
        int rendererIndex = Ensure3DRenderer();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Color sky = new Color(0.62f, 0.80f, 0.95f);

        // 빛과 하늘
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.96f, 0.88f);
        sun.intensity = 1.3f;
        sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
        RenderSettings.sun = sun;
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.85f);
        RenderSettings.ambientEquatorColor = new Color(0.50f, 0.55f, 0.50f);
        RenderSettings.ambientGroundColor = new Color(0.30f, 0.28f, 0.22f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = sky;
        RenderSettings.fogStartDistance = 35f;
        RenderSettings.fogEndDistance = 90f;

        // 땅
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(12f, 1f, 12f);   // 120m x 120m
        ground.GetComponent<Renderer>().sharedMaterial = Mat("Ground", new Color(0.40f, 0.62f, 0.30f));

        // 나무
        var forest = new GameObject("Trees").transform;
        MakeTree(AllSpecies[0], new Vector3(0f, 0f, 3f), 0f, forest).name = "Tree_Front";   // 처음 화면 바로 앞
        var rng = new System.Random(7);
        int made = 0;
        for (int tries = 0; made < 60 && tries < 2000; tries++)
        {
            var p = new Vector3((float)rng.NextDouble() * 100f - 50f, 0f, (float)rng.NextDouble() * 100f - 50f);
            if (p.magnitude < 6f) continue;   // 처음 서 있는 곳은 비워둠
            bool crowded = false;
            foreach (Transform t in forest)
                if ((t.position - p).sqrMagnitude < 3.5f * 3.5f) { crowded = true; break; }
            if (crowded) continue;
            var sp = AllSpecies[rng.Next(AllSpecies.Length)];
            float size = 0.8f + (float)rng.NextDouble() * 0.45f;
            MakeTree(sp, p, (float)rng.NextDouble() * 360f, forest).transform.localScale = Vector3.one * size;
            made++;
        }

        // 플레이어 (1인칭)
        var player = new GameObject("Player");
        player.transform.position = new Vector3(0f, 0.05f, 0f);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        camGo.transform.SetParent(player.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 70f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = sky;
        camGo.AddComponent<UniversalAdditionalCameraData>().SetRenderer(rendererIndex);
        camGo.AddComponent<AudioListener>();

        // UI (기존 UI Toolkit 화면을 그대로 위에 씌움)
        var ui = GameUISetup.CreateUI(panel);
        ui.spaceToSwing = false;
        ui.firstPersonView = true;
        ui.hintText = "WASD 이동   ·   마우스 둘러보기   ·   클릭 베기   ·   Space 점프   ·   Tab 인벤토리   ·   Esc 설정";

        var fp = player.AddComponent<FirstPersonPlayer>();
        fp.cameraPivot = camGo.transform;
        fp.ui = ui;

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuild(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("Game3D: scene created at " + ScenePath + " (trees " + (made + 1) + ")");
    }

    static GameObject MakeTree(Species sp, Vector3 pos, float yaw, Transform parent)
    {
        var root = new GameObject(sp.name);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var ct = root.AddComponent<ChoppableTree>();
        ct.species = sp.name;
        ct.hitsToFell = sp.hits;

        // 줄기 (캡슐 충돌체로 베기 판정)
        var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(root.transform, false);
        trunk.transform.localPosition = new Vector3(0f, sp.height / 2f, 0f);
        trunk.transform.localScale = new Vector3(0.5f, sp.height / 2f, 0.5f);
        trunk.GetComponent<Renderer>().sharedMaterial = Mat(sp.name + "_Trunk", sp.trunk);

        // 잎 (충돌체 없음)
        var leaves = GameObject.CreatePrimitive(sp.shape == Shape.Round ? PrimitiveType.Sphere : PrimitiveType.Capsule);
        leaves.name = "Leaves";
        Object.DestroyImmediate(leaves.GetComponent<Collider>());
        leaves.transform.SetParent(root.transform, false);
        if (sp.shape == Shape.Round)
        {
            leaves.transform.localPosition = new Vector3(0f, sp.height + sp.width * 0.3f, 0f);
            leaves.transform.localScale = new Vector3(sp.width, sp.width * 0.85f, sp.width);
        }
        else
        {
            leaves.transform.localPosition = new Vector3(0f, sp.height * 0.95f, 0f);
            leaves.transform.localScale = new Vector3(sp.width, sp.height * 0.55f, sp.width);
        }
        leaves.GetComponent<Renderer>().sharedMaterial = Mat(sp.name + "_Leaves", sp.leaves);
        return root;
    }

    static Material Mat(string name, Color color)
    {
        if (mats.TryGetValue(name, out var m)) return m;
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Art", "Materials");
        string path = MatDir + "/" + name + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", 0.1f);
        EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    // URP 설정에 3D 렌더러가 없으면 추가하고, 그 번호를 돌려줌 (기본은 계속 2D 렌더러)
    static int Ensure3DRenderer()
    {
        var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Renderer3DPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(data, Renderer3DPath);
        }
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        var so = new SerializedObject(pipeline);
        var list = so.FindProperty("m_RendererDataList");
        for (int i = 0; i < list.arraySize; i++)
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == data) return i;
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = data;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(pipeline);
        return list.arraySize - 1;
    }

    static void AddSceneToBuild(string path)
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(s => s.path == path)) return;
        scenes.Insert(0, new EditorBuildSettingsScene(path, true));   // 빌드하면 3D 씬이 먼저 열림
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
