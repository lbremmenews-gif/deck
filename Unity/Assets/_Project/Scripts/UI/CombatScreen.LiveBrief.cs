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
        private const float LbX = 1168f, LbW = 704f, LbBand = 112f, LbPrize = 104f, LbFoot = 112f;

        /// <summary>Par mini-jeu : la souris de chaque geste (G cliquer, T garder enfoncé, M bouger, D clic droit, N lâcher, X ne pas toucher), la couleur du bandeau, et s'il s'y crie quelque chose d'un clic droit.</summary>
        private static readonly Dictionary<string, (string mice, int hue, bool cry)> LbGames = new Dictionary<string, (string mice, int hue, bool cry)>
        {
            { "ouija", ("M", 0x5a3b7a, true) }, { "statue", ("T", 0x2b4f8f, true) }, { "garde", ("GG", 0x2f6b45, false) }, { "cassette", ("G", 0xb23a28, false) },
            { "mandela", ("G", 0x2f7d78, false) }, { "zone51", ("T", 0x6b3f86, true) }, { "radio", ("TN", 0xa5652a, true) }, { "pape", ("GG", 0xa8324a, false) },
            { "chambre", ("GM", 0x8f1f2b, false) }, { "champ", ("G", 0x55702c, false) }, { "etables", ("TG", 0x1f6290, false) }, { "machin", ("GG", 0xb4552d, false) },
            { "seau", ("G", 0xa8431f, false) }, { "passager", ("G", 0x2f6b5a, false) }, { "cube", ("GG", 0x3a4f9a, false) }, { "bois", ("MG", 0x2f7046, true) },
            { "chaine", ("M", 0x74407a, false) }, { "tricycle", ("G", 0xb23a2a, false) }, { "borgne", ("GG", 0x2f5a86, false) }, { "sacre", ("GD", 0x3f7f55, false) }, { "manon", ("GX", 0xb03a26, true) }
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
            List<string> hands = LbCut(a.hand);
            TextMeshProUGUI prize = LbPrizeText(a.prize, out float high);
            float hand = hands.Count > 1 ? LbHand : LbHand + 26f, cry = look.cry ? LbCry : 0f, h = LbBand + LbGoal + hands.Count * hand + high + cry + LbFoot;
            float room = LiveStripY - 66f - (string.IsNullOrEmpty(a.whisper) ? 0f : LbWhisper); if (h > room) { hand -= (h - room) / hands.Count; h = room; }   // un lot sur deux lignes chez le possédé : les gestes se serrent un peu
            float x = LbX, y = LbTop(a, h);
            Color hue = UiKit.Hex(look.hue);

            FairBox(_phase, x + 10, y + 14, LbW, h, new Color(0f, 0f, 0f, 0.4f), "Ombre du papier");
            Image paper = Img(_phase, "paquet_feuille", "Consigne"); paper.raycastTarget = false; if (paper.sprite == null) paper.color = UiKit.Cream; PlaceTL(paper.rectTransform, x, y, LbW, h);
            Image band = Img(_phase, "paquet_bandeau", "Bandeau"); band.raycastTarget = false; band.color = hue; PlaceTL(band.rectTransform, x, y, LbW, LbBand);
            TextMeshProUGUI title = FairTxt(_phase, a.title, x + 34, y + 16, LbW - 68, LbBand - 32, 56, UiKit.Cream); Gothic(title, a.title); LiveFit(title, 30f, true);
            y += LbBand;

            LbPut(FairTxt(_phase, "", x + 44, y + 14, LbW - 88, LbGoal - 28, 44, UiKit.Ink), Deck.Rules.Loc.T(a.rule), x + 44, y + 14, LbW - 88, LbGoal - 28, 25f); y += LbGoal;
            FairBox(_phase, x + 34, y - 2f, LbW - 68, 3, UiKit.Ink, "Trait");
            for (int i = 0; i < hands.Count; i++, y += hand)
            {
                Image mouse = Img(_phase, "souris_" + (i < look.mice.Length ? char.ToLowerInvariant(look.mice[i]) : 'g'), "Souris"); mouse.raycastTarget = false; if (mouse.sprite == null) mouse.enabled = false;
                PlaceTL(mouse.rectTransform, x + 36, y + hand * 0.5f - 60f, 113, 120);
                LbPut(FairTxt(_phase, "", x + 168, y + 6, LbW - 168 - 34, hand - 12f, 32, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft), hands[i], x + 168, y + 6, LbW - 168 - 34, hand - 12f, 20f);   // LbCut l'a déjà traduite
            }
            LiveBriefFoot(a, x, y, look.cry, prize, high);
        }

        private const float LbGoal = 184f, LbHand = 124f, LbCry = 40f;

        /// <summary>Une phrase déjà traduite, à la plus grande taille qui tient, sans mot tout seul en dessous (« trouvent. ») ; un mot à trait d'union ne se coupe pas (« ramenez- / le »).</summary>
        private static void LbPut(TextMeshProUGUI t, string shown, float x, float y, float w, float h, float least)
        {
            shown = System.Text.RegularExpressions.Regex.Replace(Typo.Keep((shown ?? "").Trim()), @"\p{L}+(?:-\p{L}+)+", "<nobr>$0</nobr>");
            while (t.fontSize > least && t.GetPreferredValues(shown, w, 0f).y > h) t.fontSize -= 1f;
            int lines = Mathf.RoundToInt(t.GetPreferredValues(shown, w, 0f).y / Mathf.Max(1f, t.GetPreferredValues(shown, 9999f, 0f).y));
            // coupée où la voix s'arrêterait, quitte à écrire un peu plus petit (le chinois ne se coupe qu'à un signe) ; sinon, en lignes égales
            string cut = shown; float full = t.fontSize; if (lines > 1) while ((cut = Typo.Verses(t, shown, w * 0.985f, lines, out _)).IndexOf('\n') < 0 && t.fontSize > full * 0.88f) t.fontSize -= 1f;
            if (cut.IndexOf('\n') < 0) t.fontSize = full; else shown = cut;
            LocText.PutShown(t, shown);
            float even = EvenShown(t, shown, w);
            PlaceTL(t.rectTransform, t.alignment == TextAlignmentOptions.MidlineLeft ? x : x + (w - even) * 0.5f, y, even, h);
        }

        // Le lot tenait sur une seule ligne, parfois si petit qu'on ne le lisait plus (« Pendant 3 combats, un mouton prend ton premier coup. ») : deux lignes quand il est long.
        private const float LbPrizeSize = 28f, LbPrizeLeast = 24f, LbPrizeMore = 32f;
        private TextMeshProUGUI LbPrizeText(string prize, out float high)
        {
            TextMeshProUGUI t = FairTxt(_phase, prize, 0, 0, LbW - 88, 40, LbPrizeSize, UiKit.Ink);
            high = t.Measure(prize, 9999f, 0f).x * LbPrizeLeast / LbPrizeSize > LbW - 96f ? LbPrize + LbPrizeMore : LbPrize;
            return t;
        }

        // Chez le possédé, le souffle tient sous la feuille, à sa largeur. Il était posé en bas à gauche, sur le jeu qui se montre tout seul : à la Radio, il
        // cachait le gros bouton et les pattes (partie du 26 décembre).
        private const float LbWhisper = 110f;
        private static bool LbWhispers(F.LiveInfoV a, float h) => !string.IsNullOrEmpty(a.whisper) && LiveStripY - 66f - h >= LbWhisper;
        private static float LbTop(F.LiveInfoV a, float h) => 66f + (LiveStripY - 66f - h - (LbWhispers(a, h) ? LbWhisper : 0f)) * 0.5f;

        /// <summary>Le bas de la feuille : ce qu'on gagne, le cri de ceux qui n'ont pas de micro, et PRÊT.</summary>
        private void LiveBriefFoot(F.LiveInfoV a, float x, float y, bool cry, TextMeshProUGUI prize, float high)
        {
            Image plate = FairBox(_phase, x + 34, y + 10, LbW - 68, high - 20f, UiKit.Hex(0xf0c04a), "Récompense");
            UiKit.InkOutline(plate.gameObject, 4f);
            FairTxt(_phase, "SI VOUS RÉUSSISSEZ", x + 44, y + 16, LbW - 88, 28, 19, UiKit.Hex(0x8f2a1c));
            prize.transform.SetAsLastSibling();   // écrit avant la feuille, pour connaître sa hauteur
            if (high > LbPrize) LbPut(prize, Deck.Rules.Loc.T(a.prize), x + 44, y + 44, LbW - 88, high - 60f, 18f);
            else { PlaceTL(prize.rectTransform, x + 44, y + 44, LbW - 88, 40); LiveFit(prize, 16f, true); }
            y += high;
            if (cry)
            {
                TextMeshProUGUI shout = FairTxt(_phase, "Sans micro : clic droit pour crier.", x + 88, y, LbW - 122, 40, 23, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                float half = (44f + Mathf.Min(LbW - 122f, shout.Measure("Sans micro : clic droit pour crier.", 9999f, 0f).x * 1.05f)) * 0.5f, left = x + LbW * 0.5f - half;   // la souris et sa phrase, au milieu ensemble
                Image mouse = Img(_phase, "souris_d", "Clic droit"); mouse.raycastTarget = false; if (mouse.sprite == null) mouse.enabled = false; PlaceTL(mouse.rectTransform, left, y + 1f, 36, 38);
                PlaceTL(shout.rectTransform, left + 44f, y, half * 2f - 44f, 40); LiveFit(shout, 14f, true); y += LbCry;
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

        /// <summary>À l'écran du possédé seulement : le souffle de Melchisédech, sur un papier noir à part.</summary>
        private void LiveBriefWhisper(string text, float x, float y, float w, float h, float eyeW, int size)
        {
            Image slip = FairBox(_phase, x, y, w, h, UiKit.Hex(0x2a1016), "Murmure");
            UiKit.InkOutline(slip.gameObject, 5f);
            Image eye = Img(_phase, "picto_oeil", "Œil"); eye.raycastTarget = false; eye.preserveAspect = true;
            if (eye.sprite == null) eye.enabled = false;
            PlaceTL(eye.rectTransform, x + 22, y + (h - eyeW) * 0.5f, eyeW, eyeW);
            TextMeshProUGUI low = FairTxt(_phase, "« " + text + " »", x + 44 + eyeW, y + 8, w - 66 - eyeW, h - 16f, size, UiKit.Hex(0xf3b09c), false, TextAlignmentOptions.MidlineLeft);
            low.fontStyle = FontStyles.Italic; LbPut(low, Deck.Rules.Loc.T("« " + text + " »"), x + 44 + eyeW, y + 8, w - 66 - eyeW, h - 16f, 17f);
        }
    }
}
