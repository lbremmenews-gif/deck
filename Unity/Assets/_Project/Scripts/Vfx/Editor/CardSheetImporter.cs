using UnityEditor;

namespace Deck.Vfx.Editor
{
    /// <summary>
    /// Réglages d'import des planches d'animation des cartes (Art/Cards/flip_*.png) :
    /// pas de mipmaps (les images voisines baveraient), bilinéaire, sRGB, Clamp, taille réelle (non carrée), compression haute qualité.
    /// </summary>
    public sealed class CardSheetImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string p = assetPath.Replace((char)92, '/');
            if (!p.Contains("/_Project/Art/Cards/flip_") && !p.Contains("/_Project/Art/Cards/evt_")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.mipmapEnabled = false;
            ti.filterMode = UnityEngine.FilterMode.Bilinear;
            ti.sRGBTexture = true;
            ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 4096;
            ti.alphaIsTransparency = false;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
