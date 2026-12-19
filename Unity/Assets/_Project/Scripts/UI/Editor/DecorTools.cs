using System.IO;
using UnityEditor;
using UnityEngine;

namespace Deck.UI.Editor
{
    /// <summary>Petits outils de décor, lancés une fois (le résultat est versionné).</summary>
    public static class DecorTools
    {
        /// <summary>
        /// decor_combat_fusain_nu.png : le décor de combat au fusain sans le grand soleil du milieu (les décors de chapitre le remplacent).
        /// Le soleil est recouvert par le papier pris à sa gauche, fondu sur les bords.
        /// </summary>
        [MenuItem("Deck/Décor de combat sans soleil")]
        public static void MakeSunless()
        {
            string src = "Assets/_Project/Art/UI/decor_combat_fusain.png", dst = "Assets/_Project/Art/UI/decor_combat_fusain_nu.png";
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(src));
            int W = tex.width, H = tex.height;
            float sx = W / 1920f, sy = H / 1080f;
            // zone du soleil, repère 1920 x 1080 depuis le haut
            int x0 = Mathf.RoundToInt(790 * sx), x1 = Mathf.RoundToInt(1200 * sx);
            int yTop = Mathf.RoundToInt(90 * sy), yBot = Mathf.RoundToInt(510 * sy);
            int shift = Mathf.RoundToInt(560 * sx), feather = Mathf.RoundToInt(40 * sx);
            Color[] px = tex.GetPixels();
            for (int y = H - yBot; y < H - yTop; y++)
                for (int x = x0; x < x1; x++)
                {
                    float e = Mathf.Min(Mathf.Min(x - x0, x1 - 1 - x), Mathf.Min(y - (H - yBot), (H - yTop) - 1 - y));
                    float k = Mathf.Clamp01(e / (float)feather);
                    k = k * k * (3f - 2f * k);
                    Color a = px[y * W + x], b = px[y * W + (x - shift)];
                    px[y * W + x] = Color.Lerp(a, b, k);
                }
            tex.SetPixels(px);
            File.WriteAllBytes(dst, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
            Debug.Log("[DECOR] " + dst + " écrit.");
        }
    }
}
