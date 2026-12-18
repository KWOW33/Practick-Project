using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SiteRelease
{
    static readonly string[] scenes =
    {
        "Assets/All/MonolithMain.unity",
        "Assets/All/CompetitionDemo.unity"
    };

    [MenuItem("Tools/Monolith/Проверить и собрать Windows x64")]
    public static void Build()
    {
        if (!Application.isBatchMode &&
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        TerrainSurface.Ensure();
        AssetDatabase.SaveAssets();

        if (!AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/All/Resources/SiteTerrainSurface.mat"))
        {
            throw new System.Exception("Не найден материал Terrain URP");
        }

        foreach (var path in scenes)
        {
            var scene = SceneManager.GetSceneByPath(path);
            bool temporary = !scene.isLoaded;

            if (temporary)
                scene = EditorSceneManager.OpenScene(
                    path, OpenSceneMode.Additive);

            try
            {
                int cameras = 0;
                int players = 0;

                foreach (var root in scene.GetRootGameObjects())
                {
                    cameras += root.GetComponentsInChildren<Camera>().Length;
                    players += root.GetComponentsInChildren<DemoWalkController>().Length;

                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (GameObjectUtility
                            .GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
                        {
                            throw new System.Exception(
                                path + " • Missing Script • " + t.name);
                        }

                        foreach (var mb in t.GetComponents<MonoBehaviour>())
                        {
                            if (!mb) continue;

                            using (var serialized = new SerializedObject(mb))
                            {
                                var prop = serialized.GetIterator();

                                while (prop.NextVisible(true))
                                {
                                    if (prop.propertyType ==
                                        SerializedPropertyType.ObjectReference &&
                                        !prop.objectReferenceValue &&
                                        !prop.objectReferenceEntityIdValue
                                            .Equals(UnityEngine.EntityId.None))
                                    {
                                        throw new System.Exception(
                                            path + " • " + t.name +
                                            " • " + prop.propertyPath);
                                    }
                                }
                            }
                        }
                    }
                }

                if (cameras != 1 || players != 1)
                    throw new System.Exception(path + " • камера или игрок");
            }
            finally
            {
                if (temporary)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        Directory.CreateDirectory("Builds/Windows");

        var result = BuildPipeline.BuildPlayer(
            scenes,
            "Builds/Windows/Monolith.exe",
            BuildTarget.StandaloneWindows64,
            BuildOptions.StrictMode
        );

        if (result.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Ошибка сборки Windows");

        Debug.Log("Сборка Windows успешно завершена!");
    }
}