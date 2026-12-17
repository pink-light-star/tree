using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 메뉴: TreeRanch > Create Main Scene
// GameManager와 2D 카메라만 있는 Main 씬을 만든다. 나머지는 Play 시 코드로 생성된다.
public static class SceneSetup
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("TreeRanch/Create Main Scene")]
    public static void CreateMainScene()
    {
        NameLayers();
        EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(0, 0, -10);
        camGo.AddComponent<CameraFollow>();

        new GameObject("GameManager").AddComponent<GameManager>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("TreeRanch: Main scene created at " + ScenePath);
    }

    static void NameLayers()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        layers.GetArrayElementAtIndex(Shapes.PlayerLayer).stringValue = "Player";
        layers.GetArrayElementAtIndex(Shapes.ItemLayer).stringValue = "Item";
        tagManager.ApplyModifiedProperties();
    }
}
