using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

public static class StartSite
{
    const string Main="Assets/All/MonolithMain.unity";
    [InitializeOnLoadMethod]
    static void Schedule(){EditorApplication.delayCall+=FirstOpen;}
    static void FirstOpen(){
        if(Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode ||
           EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        var s=SceneManager.GetActiveScene();
        if(s.isDirty || !string.IsNullOrEmpty(s.path) || SceneManager.sceneCount!=1 || s.rootCount>2)return;
        foreach(var obj in s.GetRootGameObjects())if(obj.name!="Main Camera"&&obj.name!="Directional Light")return;
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Main))EditorSceneManager.OpenScene(Main);
    }
    [MenuItem("Tools/Monolith/Основная сцена")]
    static void OpenMain(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Main);}
    [MenuItem("Tools/Monolith/Демонстрация")]
    static void Demo(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene("Assets/All/CompetitionDemo.unity");}
}
