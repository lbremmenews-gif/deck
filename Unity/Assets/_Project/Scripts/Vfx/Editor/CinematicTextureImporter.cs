using UnityEditor;

namespace Deck.Vfx.Editor
{
    /// <summary>
    /// Réglages d'import des images des cinématiques (Art/Cinematics/*.png) : pas de mipmaps, bilinéaire, Clamp, sRGB,
    /// sans compression (le trait fin et les lettres resteraient baveux) ; les phrases (texte_*) gardent leur transparence.
    /// </summary>
    public sealed class CinematicTextureImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace((char)92, '/');
            if (!path.Contains("/_Project/Art/Cinematics/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.mipmapEnabled = false;
            ti.filterMode = UnityEngine.FilterMode.Bilinear;
            ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            ti.sRGBTexture = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 8192;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.alphaIsTransparency = System.IO.Path.GetFileName(path).StartsWith("texte_");
        }
    }
}
