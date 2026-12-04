using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class OpenDistrictOnStartup
{
    private const string DistrictPath = "Assets/All/DemoScene.unity";
    private const string CheckedThisSession = "MonolithSite.CheckedDistrictStartup";

    static OpenDistrictOnStartup()
    {
        if (!Application.isBatchMode && !SessionState.GetBool(CheckedThisSession, false))
            EditorApplication.delayCall += OpenOnStartup;
    }

    private static void OpenOnStartup()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += OpenOnStartup;
            return;
        }

        SessionState.SetBool(CheckedThisSession, true);
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
            TryOpenFromEmptyScene();
    }

    internal static bool TryOpenFromEmptyScene()
    {
        var active = SceneManager.GetActiveScene();
        if (!active.IsValid() || SceneManager.sceneCount != 1 || active.isDirty ||
            !string.IsNullOrEmpty(active.path) || !AssetDatabase.LoadAssetAtPath<SceneAsset>(DistrictPath))
            return false;

        EditorSceneManager.OpenScene(DistrictPath, OpenSceneMode.Single);
        return true;
    }
}
