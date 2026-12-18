using UnityEditor;
using UnityEngine;
public static class TerrainSurface
{
    [InitializeOnLoadMethod]
    static void Schedule(){EditorApplication.delayCall+=Ensure;}
    public static void Ensure()
    {
        const string path="Assets/All/Resources/SiteTerrainSurface.mat";
        if(AssetDatabase.LoadAssetAtPath<Material>(path))return;
        var shader=Shader.Find("Universal Render Pipeline/Terrain/Lit");
        if(shader)AssetDatabase.CreateAsset(new Material(shader),path);
    }
}
