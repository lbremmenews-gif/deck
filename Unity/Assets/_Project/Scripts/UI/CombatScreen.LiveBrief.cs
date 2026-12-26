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
    /// La feuille de consigne d'un mini-jeu : le but en une phrase, une souris par geste (deux au plus), puis ce qu'on gagne.
    /// Images : Docs/maquette-vfx/consigne.js. Une phrase de Hand (ArcanaGame.Live.cs) = un geste.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float LbX = 1168f, LbW = 704f, LbBand = 112f, LbPad = 20f, LbStep = 84f, LbGap = 22f, LbPrize = 104f, LbFoot = 112f;

        /// <summary>Par mini-jeu : la souris de chaque geste (G cliquer, T garder enfoncé, M bouger, D clic droit, N lâcher, X ne pas toucher), la couleur du bandeau, et s'il s'y crie quelque chose d'un clic droit.</summary>
        private static readonly Dictionary<string, (string mice, int hue, bool cry)> LbGames = new Dictionary<string, (string mice, int hue, bool cry)>
        {
            { "ouija", ("M", 0x5a3b7a, true) }, { "statue", ("T", 0x2b4f8f, true) }, { "garde", ("GD", 0x2f6b45, false) }, { "cassette", ("G", 0xb23a28, false) },
            { "mandela", ("G", 0x2f7d78, false) }, { "zone51", ("T", 0x6b3f86, true) }, { "radio", ("TN", 0xa5652a, true) }, { "pape", ("GD", 0xa8324a, false) },
            { "chambre", ("GD", 0x8f1f2b, false) }, { "champ", ("GG", 0x55702c, false) }, { "etables", ("TTD", 0x1f6290, false) }, { "machin", ("GG", 0xb4552d, false) },
            { "seau", ("G", 0xa8431f, false) }, { "passager", ("G", 0x2f6b5a, false) }, { "cube", ("GG", 0x3a4f9a, false) }, { "bois", ("MG", 0x2f7046, true) },
            { "chaine", ("MGD", 0x74407a, false) }, { "tricycle", ("TGD", 0xb23a2a, false) }, { "borgne", ("GD", 0x2f5a86, false) }, { "sacre", ("GD", 0x3f7f55, false) }, { "manon", ("GX", 0xb03a26, true) }
        };

        /// <summary>Pour l'essai au clic : ce jeu se crie-t-il ?</summary>
        public static bool DebugLiveCry(string id) => LbGames.TryGetValue(id, out var look) && look.cry;

        /// <summary>Les phrases d'une consigne, traduites d'abord : la table des langues ne connaît que le texte entier.</summary>
        private static List<string> LbCut(string text) =>
            System.Text.RegularExpressions.Regex.Split(Deck.Rules.Loc.T(text ?? ""), @"(?<=[.。])\s*").Where(s => s.Trim().Length > 0).ToList();

        /// <summary>La même consigne sous le décompte, déjà traduite : d'une ligne si elle y tient, sinon coupée entre deux phrases. Un mot restait tout seul en dessous (« clique ! »).</summary>
        private static string LbTwoLines(TextMeshProUGUI t, string hand, float width)
        {
            string all = Deck.Rules.Loc.T(hand ?? "");
            List<string> parts = LbCut(hand);
            if (parts.Count < 2 || t.GetPreferredValues(all).x <= width) return all;
            string best = all; float least = float.MaxValue;
            for (int k = 1; k < parts.Count; k++)
            {
                string up = string.Join(" ", parts.Take(k).Select(s => s.Trim())), down = string.Join(" ", parts.Skip(k).Select(s => s.Trim()));
                float widest = Mathf.Max(t.GetPreferredValues(up).x, t.GetPreferredValues(down).x);
                if (widest < least) { least = widest; best = up + "\n" + down; }
            }
            return best;
        }

        /// <summary>Le but en grand, un geste ou deux, ce qu'on gagne, et c'est tout (Loïc, 26 décembre : « il faut que les jeu soit amusant et facile à comprendre »).</summary>
        private void LiveBriefSheet(F.LiveInfoV a)
        {
            if (!LbGames.TryGetValue(a.id, out var look)) look = ("", 0x2b4f8f, false);
            List<string> hands = LbCut(a.hand); if (LbCut(a.rule).Count > 1) { LiveBriefSteps(a); return; }
            float hand = hands.Count > 1 ? LbHand : LbHand + 26f, cry = look.cry ? LbCry : 0f, h = LbBand + LbGoal + hands.Count * hand + LbPrize + cry + LbFoot, x = LbX, y = LbTop(a, h);
            Color hue = UiKit.Hex(look.hue);

            FairBox(_phase, x + 10, y + 14, LbW, h, new Color(0f, 0f, 0f, 0.4f), "Ombre du papier");
            Image paper = Img(_phase, "paquet_feuille", "Consigne"); paper.raycastTarget = false; if (paper.sprite == null) paper.color = UiKit.Cream; PlaceTL(paper.rectTransform, x, y, LbW, h);
            Image band = Img(_phase, "paquet_bandeau", "Bandeau"); band.raycastTarget = false; band.color = hue; PlaceTL(band.rectTransform, x, y, LbW, LbBand);
            TextMeshProUGUI title = FairTxt(_phase, a.title, x + 34, y + 16, LbW - 68, LbBand - 32, 56, UiKit.Cream); Gothic(title, a.title); LiveFit(title, 30f, true);
            y += LbBand;

            LiveFit(FairTxt(_phase, a.rule, x + 44, y + 14, LbW - 88, LbGoal - 28, 44, UiKit.Ink), 25f); y += LbGoal;
            FairBox(_phase, x + 34, y - 2f, LbW - 68, 3, UiKit.Ink, "Trait");
            for (int i = 0; i < hands.Count; i++, y += hand)
            {
                Image mouse = Img(_phase, "souris_" + (i < look.mice.Length ? char.ToLowerInvariant(look.mice[i]) : 'g'), "Souris"); mouse.raycastTarget = false; if (mouse.sprite == null) mouse.enabled = false;
                PlaceTL(mouse.rectTransform, x + 36, y + hand * 0.5f - 60f, 113, 120);
                TextMeshProUGUI t = FairTxt(_phase, "", x + 168, y + 6, LbW - 168 - 34, hand - 12f, 32, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft); LocText.PutShown(t, hands[i].Trim()); LiveFit(t, 20f);   // LbCut l'a déjà traduite
            }
            LiveBriefFoot(a, x, y, look.cry);
        }

        private const float LbGoal = 184f, LbHand = 124f, LbCry = 40f;

        // Chez le possédé, le souffle tient sous la feuille, à sa largeur. Il était posé en bas à gauche, sur le jeu qui se montre tout seul : à la Radio, il
        // cachait le gros bouton et les pattes (partie du 26 décembre).
        private const float LbWhisper = 110f;
        private static bool LbWhispers(F.LiveInfoV a, float h) => !string.IsNullOrEmpty(a.whisper) && LiveStripY - 66f - h >= LbWhisper;
        private static float LbTop(F.LiveInfoV a, float h) => 66f + (LiveStripY - 66f - h - (LbWhispers(a, h) ? LbWhisper : 0f)) * 0.5f;

        /// <summary>Le bas de la feuille : ce qu'on gagne, le cri de ceux qui n'ont pas de micro, et PRÊT.</summary>
        private void LiveBriefFoot(F.LiveInfoV a, float x, float y, bool cry)
        {
            Image plate = FairBox(_phase, x + 34, y + 10, LbW - 68, LbPrize - 20f, UiKit.Hex(0xf0c04a), "Récompense");
            UiKit.InkOutline(plate.gameObject, 4f);
            FairTxt(_phase, "SI VOUS RÉUSSISSEZ", x + 44, y + 16, LbW - 88, 28, 19, UiKit.Hex(0x8f2a1c));
            LiveFit(FairTxt(_phase, a.prize, x + 44, y + 44, LbW - 88, 40, 28, UiKit.Ink), 16f, true);
            y += LbPrize;
            if (cry)
            {
                Image mouse = Img(_phase, "souris_d", "Clic droit"); mouse.raycastTarget = false; if (mouse.sprite == null) mouse.enabled = false; PlaceTL(mouse.rectTransform, x + 128, y + 1f, 36, 38);
                LiveFit(FairTxt(_phase, "Sans micro : clic droit pour crier.", x + 172, y, LbW - 206, 40, 23, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft), 14f, true); y += LbCry;
            }

            float go = y + 54f;
            DebugLiveReady = new Vector2(x + LbW * 0.5f, go);
            if (!a.ready) KitButton(_phase, "bouton_rouge", "PRÊT", x + LbW * 0.5f, go, 360, 84, 36, UiKit.Cream, () => PlayFlow(FK.LiveReady));
            else FairTxt(_phase, "On attend les autres…", x + 44, go - 28, LbW - 88, 56, 27, UiKit.Ink, false);

            if (string.IsNullOrEmpty(a.whisper)) return;
            if (LiveStripY - y - LbFoot >= LbWhisper - 6f) LiveBriefWhisper(a.whisper, x, y + LbFoot + 10f, LbW, 96f, 60f, 24);
            else LiveBriefWhisper(a.whisper, 470f, 806f, 660f, 150f, 84f, 26);
        }

        /// <summary>Le clic d'une patte, dans la scène derrière la feuille : huit traits qui jaillissent.</summary>
        private Image LbTap(Transform parent) { Image i = ToyPiece(parent, "consigne_clic", 0, 0, 170, 170); if (i != null) i.enabled = false; return i; }
        private static void LbTapAt(Image i, float x, float y, float age)
        {
            if (i == null) return; bool on = age >= 0f && age < 0.32f; if (i.enabled != on) i.enabled = on; if (!on) return;
            float u = age / 0.32f; LivePut(i, x, y); i.transform.localScale = Vector3.one * (0.5f + 0.75f * u); i.color = new Color(1f, 1f, 1f, 1f - u * u);
        }

        private void LiveBriefSteps(F.LiveInfoV a)
        {
            if (!LbGames.TryGetValue(a.id, out var look)) look = ("", 0x2b4f8f, false); const float LbHand = 74f;
            List<string> steps = LbCut(a.rule), hands = LbCut(a.hand);
            float step = LbStep * 3f / Mathf.Max(3, steps.Count);   // une phrase de plus dans une langue : les lignes se serrent, la feuille ne grandit pas
            float h = LbBand + LbPad + 3f * LbStep + LbGap + hands.Count * LbHand + LbPrize + LbFoot;
            float x = LbX, y = LbTop(a, h);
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

            LiveBriefFoot(a, x, y, false);
        }

        private void LbLine(string s, float x, float y, float h, float size)
        {
            TextMeshProUGUI t = FairTxt(_phase, "", x + 116, y + 2, LbW - 116 - 34, h - 4f, size, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
            LocText.PutShown(t, s.Trim()); // LbCut l'a déjà traduite
            LiveFit(t, 17f);
        }

        /// <summary>À l'écran du possédé seulement : le souffle de Melchisédech, sur un papier noir à part.</summary>
        private void LiveBriefWhisper(string text, float x, float y, float w, float h, float eyeW, int size)
        {
            Image slip = FairBox(_phase, x, y, w, h, UiKit.Hex(0x2a1016), "Murmure");
            UiKit.InkOutline(slip.gameObject, 5f);
            Image eye = Img(_phase, "picto_oeil", "Œil"); eye.raycastTarget = false; eye.preserveAspect = true;
            if (eye.sprite == null) eye.enabled = false;
            PlaceTL(eye.rectTransform, x + 22, y + (h - eyeW) * 0.5f, eyeW, eyeW);
            TextMeshProUGUI low = FairTxt(_phase, "« " + text + " »", x + 44 + eyeW, y + 8, w - 66 - eyeW, h - 16f, size, UiKit.Hex(0xf3b09c), false, TextAlignmentOptions.MidlineLeft);
            low.fontStyle = FontStyles.Italic; LiveFit(low, 17f);
        }
    }
}
