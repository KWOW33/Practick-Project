using UnityEditor;

public sealed class CompetitionImportRules : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/All/")) return;
        var importer = (TextureImporter)assetImporter;
        if (assetPath.EndsWith("/Normal.jpg") || assetPath.EndsWith("/Normal.png"))
            importer.textureType = TextureImporterType.NormalMap;
        else if (assetPath.EndsWith("/MetallicSmoothness.png") || assetPath.EndsWith("/Occlusion.png"))
            importer.sRGBTexture = false;
        if (assetPath.EndsWith("/MudAlbedo.png")) importer.wrapMode = UnityEngine.TextureWrapMode.Repeat;
    }
}
