using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Les anges de la Collection, rangés par lieu (24 décembre). Avant : « Chapitre 1, 7 anges » et un trait. Maintenant, chaque lieu s'ouvre
    /// sur un bandeau peint, pris au fond de ses combats, avec son nom et sa devise ; les anges du lieu sont dessous (FoeBlock, Collection.cs).
    /// Maquette, mêmes mesures (lues dans ce fichier) : node Docs/maquette-vfx/bestiaire.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float BeBandH = 214f, BeGap = 24f, BeColW = 592f, BeCardW = 176f, BeRowGap = 44f, BeAfter = 30f, BePlaque = 520f;
        private const int BeCols = 3; // quatre par ligne jusqu'au 24 décembre : le texte y était petit et serré
        private const float BeSrcX = 62f, BeSrcW = 1826f; // la part gardée du fond (1920 x 1080), entre ses deux marges rouges

        // (chapitre des règles, nom, devise, fond, haut de la bande gardée dans le fond)
        private static readonly (int chapter, string name, string motto, string art, float top, int hue)[] BestiaryPlaces =
        {
            (1, "L'Échelle", "Montée seulement.", "fond_combat_ch1_boss", 74f, 0xa8642f),
            (2, "Le Firmament", "Promesse tenue : pas une goutte.", "fond_combat_ch2_boss", 86f, 0x2f548f),
            (3, "Le Jardin", "Ne touchez à rien. On n'a touché à rien.", "fond_combat_ch3_boss", 78f, 0x3f7a4e),
            (4, "La Mer de Verre", "Silence. On vous voit.", "fond_combat_ch4_boss", 84f, 0x2c7377),
            (5, "La Cité", "Essuyez vos pattes.", "fond_combat_ch5_boss", 58f, 0x96640f),
            (6, "Salem", "C'est prêt.", "fond_combat_final", 50f, 0xa8402f),
            (0, "Parmi vous", "Regarde bien ta table.", "fond_combat_revelation", 60f, 0x5b3f78),
        };

        /// <summary>Pour le test : les bandeaux dont l'image manque (vide : tout est là).</summary>
        public string DebugBestiaryMissing = "";

        private float DrawFoes(RectTransform c)
        {
            DebugBestiaryMissing = "";
            float y = 14f, cardH = BeCardW * 1.5625f, blockH = cardH + BeRowGap;
            foreach (var place in BestiaryPlaces)
            {
                // le Greffier de Salem n'est qu'un renfort : ni nom à lui, ni règle écrite
                List<F.CodexFoeV> list = _codex.foes.Where(f => f.chapter == place.chapter && FoeRule(f).Length > 0).ToList();
                if (list.Count == 0) continue;
                BestiaryBand(c, place.name, place.motto, place.art, place.top, place.hue, y);
                y += BeBandH + BeGap;
                for (int i = 0; i < list.Count; i++)
                    FoeBlock(c, list[i], 76f + (i % BeCols) * BeColW, y + (i / BeCols) * blockH, BeCardW, cardH, BeColW);
                y += Mathf.CeilToInt(list.Count / (float)BeCols) * blockH + BeAfter;
            }
            return y;
        }

        /// <summary>
        /// La règle écrite sous un ange. Deux exceptions : Melchisédech n'en a pas (c'est un joueur qui le tient), et celle de la Main de Dieu
        /// prend quinze lignes en combat ; elle serait illisible ici.
        /// </summary>
        private static string FoeRule(F.CodexFoeV f)
        {
            switch (f.id)
            {
                case "diable": return "Un joueur le tient : le possédé. Ses cartes sont dans l'onglet à son nom.";
                case "main_dieu": return "À chaque tour, un doigt et son coup : le Pouce écrase, l'Index enferme un héros. Blessez-la assez : un doigt replié ne revient plus.";
            }
            return !string.IsNullOrEmpty(f.rule) ? f.rule : f.text ?? "";
        }

        private void BestiaryBand(RectTransform c, string name, string motto, string art, float top, int hue, float y)
        {
            RectTransform box = UiKit.Rect("Lieu " + name, c); PlaceTL(box, 76f, y, 1768f, BeBandH);
            Texture2D tex = GreyboxArt.Extra("Decors/" + art);
            RectTransform sky = UiKit.Rect("Peinture", box); PlaceTL(sky, 4f, 4f, 1760f, BeBandH - 8f);
            var ri = sky.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false;
            if (tex == null) { ri.color = UiKit.Cream; DebugBestiaryMissing += " " + art; }
            else
            {
                float uh = BeSrcW * (BeBandH - 8f) / 1760f / 1080f;
                ri.uvRect = new Rect(BeSrcX / 1920f, 1f - top / 1080f - uh, BeSrcW / 1920f, uh);
            }
            // le nom du lieu sur une plaque à sa couleur ; écrit à même le ciel, il se perdait dans les nuages
            Image plaque = Img(box, "plaque_lieu", "Plaque"); plaque.color = UiKit.Hex(hue);
            PlaceTL(plaque.rectTransform, 0f, 0f, BePlaque, BeBandH);
            Image frame = Img(box, "bandeau_lieu", "Cadre"); frame.raycastTarget = false; UiKit.Stretch(frame.rectTransform);
            if (frame.sprite == null) frame.enabled = false;
            TextMeshProUGUI t = Txt(box, name, 58, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
            Gothic(t, name);
            t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMin = 36; t.fontSizeMax = 58;
            PlaceTL(t.rectTransform, 40f, 44f, 410f, 72f);
            TextMeshProUGUI m = Txt(box, motto, 23, UiKit.Cream, false, TextAlignmentOptions.TopLeft);
            m.fontStyle = FontStyles.Italic; m.textWrappingMode = TextWrappingModes.Normal;
            PlaceTL(m.rectTransform, 42f, 122f, 400f, 64f);
        }
    }
}
