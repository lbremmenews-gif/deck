using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Deck.UI.Editor
{
    /// <summary>
    /// Pièces de l'écran de combat : import des images de Art/UI en Sprite (sRGB, sans mipmaps, bilinéaire, sans compression),
    /// et polices TextMeshPro dynamiques tirées de DejaVu Serif (normal et gras).
    /// </summary>
    public sealed class UiSpriteImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace((char)92, '/');
            if (!path.Contains("/_Project/Art/UI/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.sRGBTexture = true;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }

    /// <summary>Planches des décors de chapitre (Art/Decors) : sans mipmaps, sans compression, jusqu'à 4096.</summary>
    public sealed class DecorSheetImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace((char)92, '/');
            if (!path.Contains("/_Project/Art/Decors/") && !path.Contains("/_Project/Resources/Decors/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.sRGBTexture = true;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 4096;
            ti.textureCompression = TextureImporterCompression.CompressedHQ; // BC7 : fidèle, quatre fois plus léger que sans compression
        }
    }

    public static class CombatArtBuilder
    {
        public const string UiDir = "Assets/_Project/Art/UI";
        public const string FontDir = "Assets/_Project/Art/Fonts";
        public const string FontPath = FontDir + "/DejaVuSerif SDF.asset";
        public const string FontBoldPath = FontDir + "/DejaVuSerif-Bold SDF.asset";

        private const string Prefill = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[]^_`abcdefghijklmnopqrstuvwxyz{|}~«»·—–’…×ÀÂÄÆÇÈÉÊËÎÏÔŒÙÛÜàâäæçèéêëîïôœùûüÿ";

        [MenuItem("Deck/Importer les pièces de l'écran de combat")]
        public static void ImportAll()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { UiDir, "Assets/_Project/Art/Cards" }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            EnsureFonts();
            AssetDatabase.SaveAssets();
            Debug.Log("Pièces de l'écran de combat importées.");
        }

        public static void EnsureFonts()
        {
            MakeFont(FontDir + "/DejaVuSerif.ttf", FontPath);
            MakeFont(FontDir + "/DejaVuSerif-Bold.ttf", FontBoldPath);
        }

        private static TMP_FontAsset MakeFont(string ttfPath, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null) { Debug.LogError("Police introuvable : " + ttfPath); return null; }
            TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(font, 64, 6, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            fa.name = Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.CreateAsset(fa, assetPath);
            fa.atlasTextures[0].name = fa.name + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            fa.TryAddCharacters(Prefill, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning(fa.name + " : caractères absents « " + missing + " »");
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        /// <summary>Remplit les pièces de l'écran de combat dans GreyboxArt.</summary>
        public static void Fill(GreyboxArt art)
        {
            EnsureFonts();
            art.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            art.fontBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontBoldPath);
            art.uiSprites = AssetDatabase.FindAssets("t:Sprite", new[] { UiDir })
                .Select(g => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(s => s != null).OrderBy(s => s.name).ToArray();
            art.cardArt = AssetDatabase.FindAssets("carte_ t:Texture2D", new[] { "Assets/_Project/Art/Placeholders" })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(t => t != null).OrderBy(t => t.name).ToArray();
            art.flips = AssetDatabase.FindAssets("flip_ t:Texture2D", new[] { "Assets/_Project/Art/Cards" })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(t => t != null && t.name.StartsWith("flip_")).OrderBy(t => t.name).ToArray();
            art.events = AssetDatabase.FindAssets("evt_ t:Texture2D", new[] { "Assets/_Project/Art/Cards" })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(t => t != null && t.name.StartsWith("evt_")).OrderBy(t => t.name).ToArray();
            art.decors = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Art/Decors" })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(t => t != null).OrderBy(t => t.name).ToArray();
            if (art.uiSprites.Length < 40) Debug.LogWarning("Pièces d'interface : " + art.uiSprites.Length + " sprites seulement (importer d'abord : Deck > Importer les pièces de l'écran de combat).");
            if (art.font == null) Debug.LogWarning("Police DejaVu Serif absente.");
        }
    }
}
