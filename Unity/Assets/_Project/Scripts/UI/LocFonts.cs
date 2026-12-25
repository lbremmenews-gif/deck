using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Deck.UI
{
    /// <summary>
    /// Les lettres que les polices du jeu n'ont pas (24 décembre : russe et chinois). Rien ne change en français : une police de secours ne sert
    /// que pour un caractère absent de la première. Les cartes prennent leur cyrillique (médiéval, comme leur écriture) ; le chinois, au pinceau,
    /// sert partout, y compris pour le nom d'un joueur dans une partie en français.
    /// Fichiers : Resources/Loc/Polices, fabriqués par Tools/polices/make_loc_fonts.py ; licences dans StreamingAssets/Licences.
    /// </summary>
    public static class LocFonts
    {
        private static bool _done;
        // Gardées ici : sans cela, Unity les décharge en quittant l'accueil, puis les recharge sans leur secours,
        // et les cartes en russe perdent leur écriture pendant la partie (vu sur le PC le 24 décembre).
        private static readonly List<TMP_FontAsset> Kept = new List<TMP_FontAsset>();

        // police de carte (Resources/Fonts & Materials) | sa police de secours (Resources/Loc/Polices)
        private static readonly string[,] Cyrillic =
        {
            { "Carte Texte SDF", "cyrillique" },
            { "Carte Texte Gras SDF", "cyrillique_gras" },
            { "Carte Titre SDF", "cyrillique_gras" },
            { "Lettrine SDF", "cyrillique_lettrine" },
        };

        /// <summary>Accroche les polices de secours, une fois par partie lancée. Leurs caractères se dessinent au premier affichage.</summary>
        public static void Ready()
        {
            if (_done) return;
            _done = true;
            var made = new Dictionary<string, TMP_FontAsset>();
            for (int i = 0; i < Cyrillic.GetLength(0); i++)
            {
                var card = Resources.Load<TMP_FontAsset>("Fonts & Materials/" + Cyrillic[i, 0]);
                TMP_FontAsset help = Make(made, Cyrillic[i, 1], 1024);
                if (card == null || help == null) continue;
                if (card.fallbackFontAssetTable == null) card.fallbackFontAssetTable = new List<TMP_FontAsset>();
                Hang(card.fallbackFontAssetTable, help);
                Kept.Add(card);
            }
            List<TMP_FontAsset> all = TMP_Settings.fallbackFontAssets;
            TMP_FontAsset chinese = Make(made, "chinois", 2048);
            if (all != null && chinese != null) Hang(all, chinese);
        }

        private static void Hang(List<TMP_FontAsset> list, TMP_FontAsset font)
        {
            list.RemoveAll(f => f == null); // dans l'éditeur, celles de la partie d'avant ont disparu
            list.Add(font);
        }

        private static TMP_FontAsset Make(Dictionary<string, TMP_FontAsset> made, string name, int atlas)
        {
            if (made.TryGetValue(name, out TMP_FontAsset fa)) return fa;
            var font = Resources.Load<Font>("Loc/Polices/" + name);
            if (font != null) fa = TMP_FontAsset.CreateFontAsset(font, 64, 6, GlyphRenderMode.SDFAA, atlas, atlas, AtlasPopulationMode.Dynamic, true);
            if (fa != null) { fa.name = name + " SDF"; fa.hideFlags = HideFlags.DontSave; }
            else Debug.LogWarning("Police de secours absente : " + name);
            made[name] = fa;
            return fa;
        }
    }
}
