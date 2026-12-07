using UnityEditor;

namespace Deck.Vfx.Editor
{
    /// <summary>
    /// Réglages d'import des illustrations de cartes (Resources/CardArt/*.png) : texture d'interface, sans compression
    /// (le trait d'encre resterait baveux), bilinéaire, sans mipmaps, transparence gardée.
    /// </summary>
    public sealed class CardArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace((char)92, '/');
            if (!path.Contains("/_Project/Resources/CardArt/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.mipmapEnabled = false;
            ti.filterMode = UnityEngine.FilterMode.Bilinear;
            ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            ti.sRGBTexture = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}
