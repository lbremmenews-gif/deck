using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// La feuille de consigne d'un mini-jeu : trois étapes numérotées, une petite souris par geste, puis ce qu'on gagne.
    /// Avant le 24 décembre, tout tenait dans un bloc de texte centré, serré et long à lire.
    /// Images et maquette : Docs/maquette-vfx/consigne.js, qui lit les mesures ci-dessous. Une phrase des règles = une étape ou un geste.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float LbX = 1168f, LbW = 704f, LbBand = 112f, LbPad = 20f, LbStep = 84f, LbGap = 22f, LbHand = 74f, LbPrize = 104f, LbFoot = 112f;

        /// <summary>Par mini-jeu : la souris de chaque geste (G cliquer, T garder enfoncé, M bouger, D clic droit, N lâcher) et la couleur du bandeau.</summary>
        private static readonly Dictionary<string, (string mice, int hue)> LbGames = new Dictionary<string, (string mice, int hue)>
        {
            { "ouija", ("MG", 0x5a3b7a) }, { "statue", ("TMD", 0x2b4f8f) }, { "garde", ("GD", 0x2f6b45) }, { "cassette", ("G", 0xb23a28) },
            { "mandela", ("G", 0x2f7d78) }, { "zone51", ("TND", 0x6b3f86) }, { "radio", ("TGD", 0xa5652a) }, { "pape", ("GD", 0xa8324a) },
            { "chambre", ("GD", 0x8f1f2b) }, { "champ", ("GG", 0x55702c) }, { "etables", ("TTD", 0x1f6290) }, { "machin", ("GG", 0xb4552d) },
            { "seau", ("TND", 0xa8431f) }, { "passager", ("GMD", 0x2f6b5a) }, { "cube", ("GTD", 0x3a4f9a) }, { "bois", ("MGD", 0x2f7046) }, { "chaine", ("MGD", 0x74407a) }, { "tricycle", ("TGD", 0xb23a2a) }, { "borgne", ("GD", 0x2f5a86) }, { "sacre", ("GD", 0x3f7f55) }, { "manon", ("MD", 0xb03a26) }
        };

        /// <summary>Les phrases d'une consigne, traduites d'abord : la table des langues ne connaît que le texte entier.</summary>
        private static List<string> LbCut(string text) =>
            System.Text.RegularExpressions.Regex.Split(Deck.Rules.Loc.T(text ?? ""), @"(?<=[.。])\s*").Where(s => s.Trim().Length > 0).ToList();

        private void LiveBriefSheet(F.LiveInfoV a)
        {
            if (!LbGames.TryGetValue(a.id, out var look)) look = ("", 0x2b4f8f);
            List<string> steps = LbCut(a.rule), hands = LbCut(a.hand);
            float step = LbStep * 3f / Mathf.Max(3, steps.Count);   // une phrase de plus dans une langue : les lignes se serrent, la feuille ne grandit pas
            float h = LbBand + LbPad + 3f * LbStep + LbGap + hands.Count * LbHand + LbPrize + LbFoot;
            float x = LbX, y = 66f + (LiveStripY - 66f - h) * 0.5f;
            Color hue = UiKit.Hex(look.hue);

            FairBox(_phase, x + 10, y + 14, LbW, h, new Color(0f, 0f, 0f, 0.4f), "Ombre du papier");
            Image paper = Img(_phase, "paquet_feuille", "Consigne"); paper.raycastTarget = false;
            if (paper.sprite == null) paper.color = UiKit.Cream;
            PlaceTL(paper.rectTransform, x, y, LbW, h);
            Image band = Img(_phase, "paquet_bandeau", "Bandeau"); band.raycastTarget = false; band.color = hue;
            PlaceTL(band.rectTransform, x, y, LbW, LbBand);
            TextMeshProUGUI title = FairTxt(_phase, a.title, x + 34, y + 16, LbW - 68, LbBand - 32, 56, UiKit.Cream);
            Gothic(title, a.title); LiveFit(title, 30f, true);
            y += LbBand + LbPad;

            for (int i = 0; i < steps.Count; i++, y += step)
            {
                Image dot = Img(_phase, "consigne_rond", "Pastille"); dot.raycastTarget = false; dot.color = hue;
                PlaceTL(dot.rectTransform, x + 34, y + step * 0.5f - 30f, 60, 60);
                FairTxt(_phase, (i + 1).ToString(), x + 34, y + step * 0.5f - 24f, 60, 48, 30, UiKit.Cream);
                LbLine(steps[i], x, y, step, 27f);
            }
            FairBox(_phase, x + 34, y + LbGap * 0.5f - 1f, LbW - 68, 3, UiKit.Ink, "Trait");
            y += LbGap;

            for (int i = 0; i < hands.Count; i++, y += LbHand)
            {
                char m = i < look.mice.Length ? look.mice[i] : 'N';
                Image mouse = Img(_phase, "souris_" + char.ToLowerInvariant(m), "Souris"); mouse.raycastTarget = false;
                if (mouse.sprite == null) mouse.enabled = false;
                PlaceTL(mouse.rectTransform, x + 33, y + LbHand * 0.5f - 33f, 62, 66);
                LbLine(hands[i], x, y, LbHand, 25f);
            }

            Image plate = FairBox(_phase, x + 34, y + 10, LbW - 68, LbPrize - 20f, UiKit.Hex(0xf0c04a), "Récompense");
            UiKit.InkOutline(plate.gameObject, 4f);
            FairTxt(_phase, "SI VOUS RÉUSSISSEZ", x + 44, y + 16, LbW - 88, 28, 19, UiKit.Hex(0x8f2a1c));
            LiveFit(FairTxt(_phase, a.prize, x + 44, y + 44, LbW - 88, 40, 28, UiKit.Ink), 16f, true);
            y += LbPrize;

            float go = y + 54f;
            DebugLiveReady = new Vector2(x + LbW * 0.5f, go);
            if (!a.ready) KitButton(_phase, "bouton_rouge", "PRÊT", x + LbW * 0.5f, go, 360, 84, 36, UiKit.Cream, () => PlayFlow(FK.LiveReady));
            else FairTxt(_phase, "On attend les autres…", x + 44, go - 28, LbW - 88, 56, 27, UiKit.Ink, false);

            if (!string.IsNullOrEmpty(a.whisper)) LiveBriefWhisper(a.whisper);
        }

        private void LbLine(string s, float x, float y, float h, float size)
        {
            TextMeshProUGUI t = FairTxt(_phase, "", x + 116, y + 2, LbW - 116 - 34, h - 4f, size, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
            LocText.PutShown(t, s.Trim()); // LbCut l'a déjà traduite
            LiveFit(t, 17f);
        }

        /// <summary>À l'écran du possédé seulement : le souffle de Melchisédech, sur un papier noir à part.</summary>
        private void LiveBriefWhisper(string text)
        {
            const float w = 660f, h = 150f, x = 470f, y = 806f;
            Image slip = FairBox(_phase, x, y, w, h, UiKit.Hex(0x2a1016), "Murmure");
            UiKit.InkOutline(slip.gameObject, 5f);
            Image eye = Img(_phase, "picto_oeil", "Œil"); eye.raycastTarget = false; eye.preserveAspect = true;
            if (eye.sprite == null) eye.enabled = false;
            PlaceTL(eye.rectTransform, x + 22, y + 35, 84, 80);
            TextMeshProUGUI low = FairTxt(_phase, "« " + text + " »", x + 128, y + 14, w - 156, h - 28f, 26, UiKit.Hex(0xf3b09c), false, TextAlignmentOptions.MidlineLeft);
            low.fontStyle = FontStyles.Italic; LiveFit(low, 17f);
        }
    }
}
