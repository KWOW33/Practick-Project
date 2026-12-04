using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Run after Unity finishes importing the project. Report is written beside Assets.
public static class AssetPackAudit
{
    private static readonly string[] Zones = { "Monolith", "Lifting", "Vehicles", "Camp" };

    [MenuItem("Tools/Monolith/Check All Models and Prefabs")]
    public static void Run()
    {
        var report = new StringBuilder("Monolith asset pack — Unity import audit\n");
        int sources = 0, prefabs = 0, problems = 0;
        foreach (string zone in Zones)
        {
            string folder = "Assets/All/" + zone;
            report.AppendLine("\n[" + zone + "]");
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { folder + "/Models" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) &&
                    !path.EndsWith(".obj", StringComparison.OrdinalIgnoreCase)) continue;
                ++sources;
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Inspect(model, path, report, ref problems, true);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder + "/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) continue;
                ++prefabs;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Inspect(prefab, path, report, ref problems, false);
            }
        }
        report.AppendLine($"\nChecked: {sources} model imports, {prefabs} prefabs. Problems: {problems}.");
        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../ModelAudit.txt"));
        File.WriteAllText(output, report.ToString(), new UTF8Encoding(false));
        Debug.Log($"Monolith audit: {problems} problems. Report: {output}");
        EditorUtility.DisplayDialog("Monolith asset pack", $"Checked {sources} model imports and {prefabs} prefabs. Problems: {problems}.\n\n{output}", "OK");
    }

    private static void Inspect(GameObject root, string path, StringBuilder report, ref int problems, bool source)
    {
        if (!root) { Fail("Failed to import GameObject", path, report, ref problems); return; }
        var meshes = root.GetComponentsInChildren<MeshFilter>(true);
        var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
        if (meshes.Length == 0) Fail("No MeshFilter", path, report, ref problems);
        if (renderers.Length == 0) Fail("No MeshRenderer", path, report, ref problems);
        if (!source && root.GetComponentsInChildren<Collider>(true).Length == 0)
            Fail("No Collider", path, report, ref problems);
        foreach (var filter in meshes)
        {
            var mesh = filter.sharedMesh;
            if (!mesh || mesh.vertexCount == 0 || mesh.subMeshCount == 0)
                Fail("Missing or empty mesh: " + filter.name, path, report, ref problems);
            else if (mesh.bounds.size.sqrMagnitude < 0.00000001f)
                Fail("Degenerate bounds: " + filter.name, path, report, ref problems);
        }
        foreach (var renderer in renderers)
        {
            if (renderer.sharedMaterials.Length == 0)
                Fail("No material slots: " + renderer.name, path, report, ref problems);
            foreach (var material in renderer.sharedMaterials)
            {
                if (!material || !material.shader || !material.shader.isSupported ||
                    material.shader.name == "Hidden/InternalErrorShader")
                    Fail("Missing or unsupported material: " + renderer.name, path, report, ref problems);
                else if (!material.shader.name.Contains("Universal Render Pipeline"))
                    Fail("Material is not URP: " + material.name, path, report, ref problems);
            }
        }
    }

    private static void Fail(string reason, string path, StringBuilder report, ref int problems)
    {
        ++problems;
        report.AppendLine("FAIL " + path + " — " + reason);
    }
}
