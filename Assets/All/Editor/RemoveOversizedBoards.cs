using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Removes only the three presentation boards from the currently open demo scene.</summary>
public static class RemoveOversizedBoards
{
    private static readonly HashSet<string> Names = new HashSet<string>
    {
        "Лаборатория контроля качества — вывеска",
        "Паспорт объекта - информационный щит",
        "Magnetic whiteboard - SМR work schedule"
    };

    [MenuItem("Tools/Competition Demo/Remove Oversized Boards (Keep Layout)")]
    public static void Remove()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.path.EndsWith("/CompetitionDemo.unity"))
        {
            Debug.LogWarning("Открой Assets/All/CompetitionDemo.unity перед удалением стендов.");
            return;
        }

        var targets = new List<GameObject>();
        foreach (var root in scene.GetRootGameObjects())
            Collect(root.transform, targets);

        foreach (var target in targets)
            Undo.DestroyObjectImmediate(target);

        if (targets.Count > 0) EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Удалено стендов: " + targets.Count + ". Проверь сцену и сохрани Ctrl+S. Остальные объекты не изменены.");
    }

    private static void Collect(Transform current, List<GameObject> targets)
    {
        if (Names.Contains(current.name))
        {
            targets.Add(current.gameObject);
            return;
        }
        foreach (Transform child in current) Collect(child, targets);
    }
}
