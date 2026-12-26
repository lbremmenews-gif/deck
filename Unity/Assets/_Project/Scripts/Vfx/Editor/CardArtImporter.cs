using UnityEditor;

namespace Deck.Vfx.Editor
{
    /// <summary>
    /// Réglages d'import des illustrations de cartes (Resources/CardArt/*.png, et leurs chats, Resources/CardChats/*.png) : texture d'interface, sans compression
    /// (le trait d'encre resterait baveux), bilinéaire, sans mipmaps, transparence gardée.
    /// </summary>
    public sealed class CardArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace((char)92, '/');
            bool strike = path.Contains("/_Project/Resources/Strikes/") || path.Contains("/_Project/Resources/Hits/") || path.Contains("/_Project/Resources/Deaths/") || path.Contains("/_Project/Resources/Eclats/");
            bool relic = path.Contains("/_Project/Resources/Relics/") || path.Contains("/_Project/Resources/Fioles/");
            bool card = path.Contains("/_Project/Resources/CardArt/") || path.Contains("/_Project/Resources/CardChats/"); // CardChats : les mêmes cartes, en chats
            if (!card && !strike && !relic) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.mipmapEnabled = false;
            ti.filterMode = UnityEngine.FilterMode.Bilinear;
            ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            ti.sRGBTexture = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = strike ? 4096 : relic ? 512 : 2048;
            // Les coups du Paradis (2560 × 3200) restent compressés en haute qualité ; les illustrations, sans compression.
            ti.textureCompression = strike ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        }
    }
}
