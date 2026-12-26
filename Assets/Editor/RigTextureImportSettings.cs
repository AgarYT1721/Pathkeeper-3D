#if UNITY_EDITOR
using UnityEditor;

/// <summary>
/// Automatically prevents Unity from rescaling non-power-of-two (NPOT) enemy rig PNGs,
/// preserving exact 1:1 limb proportions across all sliced puppet parts.
/// </summary>
public class RigTextureImportSettings : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (string.IsNullOrEmpty(assetPath)) return;

        if (assetPath.Contains("Assets/Resources/AdventurerRigs/") ||
            assetPath.Contains("Assets/Resources/SwordsmanRig/") ||
            assetPath.Contains("Assets/Resources/MainMenu/"))
        {
            TextureImporter importer = (TextureImporter)assetImporter;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = UnityEngine.FilterMode.Bilinear;
            importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        }
    }
}
#endif
