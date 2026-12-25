using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Les deux premières pages de la partie, « Les pistes de la Taupe » et « Le Chef de l'étage », sur la scène de théâtre (24 décembre, polissage).
    /// Avant : des phrases sur la page de droite, à côté d'une carte encore vide. Maintenant : une petite bande dessinée, une case par règle, son
    /// dessin en haut et sa phrase dessous ; la case du possédé est noire et rouge. Dessins et maquettes : Docs/maquette-vfx/regles-debut.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float BfRibY = 196f, BfRibW = 860f, BfY = 568f, BfH = 612f, BfW3 = 462f, BfStep3 = 492f, BfW4 = 352f, BfStep4 = 370f, BfPicH = 292f, BfFootY = 942f;

        /// <summary>Pour le test : cases dessinées de l'avis de la Taupe et de celui du Chef (0 sinon), et la plus petite taille de texte qu'elles ont prise.</summary>
        public int DebugMoleInfoRows, DebugChiefInfoRows;
        public float DebugMoleInfoSize, DebugChiefInfoSize;

        private string _stageShown = "";

        /// <summary>Vrai la première fois qu'un avis de la carte se dessine : ses pièces tombent alors, et pas à chaque fois qu'un autre joueur a lu.</summary>
        private bool StageFirst(F.GridV g)
        {
            string key = g.title + "|" + g.floor + "|" + g.x + "|" + g.y;
            if (key == _stageShown) return false;
            _stageShown = key;
            return true;
        }

        private bool BriefStage(F.FlowView f, F.GridV g)
        {
            DebugMoleInfoRows = 0; DebugChiefInfoRows = 0;
            bool mole = g.title == F.ArcanaGame.MoleTitle, chief = g.title == "Le Chef de l'étage" && g.lines.Count == F.ArcanaGame.ChiefRules.Length;
            if (!mole && !chief) return false;
            DebugGridTitle = Caps(g.title);
            Stage(_phase, mole ? 0 : 1, BfY, 52f);
            NewsRibbon(g.title, BfRibW, BfRibY);
            bool first = StageFirst(g);
            int n = Mathf.Min(mole ? 3 : 4, g.lines.Count), dark = mole ? 1 : 2; // la case du possédé
            float w = n > 3 ? BfW4 : BfW3, step = n > 3 ? BfStep4 : BfStep3, small = 99f;
            for (int i = 0; i < n; i++)
            {
                RectTransform box = UiKit.Rect("Case " + (i + 1), _phase);
                Place(box, 960f + (i - (n - 1) * 0.5f) * step, BfY, w, BfH);
                small = Mathf.Min(small, BriefPanel(box, (mole ? "regle_taupe_" : "regle_chef_") + i, g.lines[i], w, i == dark, n > 3 ? 24f : 28f));
                if (first) TileDrop.Add(box, 0.1f + i * 0.12f);
            }
            if (mole) { DebugMoleInfoRows = n; DebugMoleInfoSize = small; } else { DebugChiefInfoRows = n; DebugChiefInfoSize = small; }

            if (g.acked) { WaitLine(_phase, WaitFor(f), BfFootY, 960f, 900f).color = UiKit.Cream; return true; }   // en gris, elle se perdait sur le rideau
            Button b = KitButton(_phase, "bouton_jaune", "CONTINUER", 960f, BfFootY, 330f, 78f, 27f, UiKit.Ink, () => PlayFlow(FK.MapAck));
            DebugTarget("grid:ack", b.targetGraphic);
            return true;
        }

        /// <summary>Une case : le dessin en haut, la phrase dessous (sa première phrase en gras s'il y en a deux). Rend la taille prise par le texte.</summary>
        private float BriefPanel(RectTransform box, string art, string line, float w, bool dark, float size)
        {
            Image paper = Img(box, dark ? "regle_case_noire" : "regle_case", "Papier"); paper.raycastTarget = false;
            if (paper.sprite == null) paper.color = dark ? GridDark : UiKit.Cream;
            UiKit.Stretch(paper.rectTransform);
            Image pic = Img(box, art, "Dessin"); pic.raycastTarget = false;
            if (pic.sprite == null) pic.enabled = false;
            Local(pic.rectTransform, 0f, (BfPicH - BfH) * 0.5f, w, BfPicH);

            line = KeepTogether(Deck.Rules.Loc.T(line)); // traduite avant d'être coupée : la table ne connaît que la règle entière
            int cut = line.IndexOf(". ");
            if (cut < 0) { cut = line.IndexOf('。'); if (cut == line.Length - 1) cut = -1; }
            string rich = dark ? "<b>" + line + "</b>" : cut < 0 ? line : "<b>" + line.Substring(0, cut + 1) + "</b>" + line.Substring(cut + 1);
            TextMeshProUGUI t = Txt(box, "", size, dark ? UiKit.Cream : UiKit.Ink, false, TextAlignmentOptions.Center);
            LocText.PutShown(t, rich);
            t.richText = true; t.lineSpacing = 4f;
            float room = BfH - BfPicH - 44f;
            Local(t.rectTransform, 0f, BfH * 0.5f - 22f - room * 0.5f, w - 64f, room);
            OngletFit(t, 15f, size, true);
            t.ForceMeshUpdate();
            return t.fontSize;
        }
    }
}
