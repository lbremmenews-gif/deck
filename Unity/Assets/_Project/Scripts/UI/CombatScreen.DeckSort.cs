using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // Confort (21 décembre) : le deck (D) se range comme on veut. Trois petits intercalaires à droite du titre : ARRIVÉE (l'ordre où
    // les cartes sont entrées dans le deck, comme avant), COÛT (puis nom), NOM. Le choix est gardé (PlayerPrefs « tri_deck »).
    public sealed partial class CombatScreen
    {
        private static readonly string[] DeckSortNames = { "ARRIVÉE", "COÛT", "NOM" };

        private static int DeckSortMode
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("tri_deck", 0), 0, 2);
            set { PlayerPrefs.SetInt("tri_deck", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
        }

        /// <summary>Tests : l'ordre du deck tel qu'il est montré.</summary>
        public int DebugDeckSortMode => DeckSortMode;
        /// <summary>Tests : les coûts dans l'ordre où la grille du deck les montre.</summary>
        public static List<int> DebugDeckShownCosts = new List<int>();

        private static List<Deck.Rules.Flow.CardV> SortedDeck(List<Deck.Rules.Flow.CardV> deck)
        {
            if (deck == null) return new List<Deck.Rules.Flow.CardV>();
            List<Deck.Rules.Flow.CardV> l;
            switch (DeckSortMode)
            {
                case 1: l = deck.OrderBy(c => c.cost < 0 ? 99 : c.cost).ThenBy(c => c.name ?? "", System.StringComparer.CurrentCulture).ToList(); break;
                case 2: l = deck.OrderBy(c => c.name ?? "", System.StringComparer.CurrentCulture).ToList(); break;
                default: l = deck.OrderBy(c => c.index).ToList(); break; // revue PC 39 : par la place dans le deck, pas l'ordre de la liste reçue
            }
            DebugDeckShownCosts = l.Select(c => c.cost < 0 ? 99 : c.cost).ToList();
            return l;
        }

        /// <summary>Les trois intercalaires du tri, en haut à droite de la grille du deck (sous la croix, à droite du titre centré).</summary>
        private void DeckSortPills()
        {
            if (_popup == null) return;
            TextMeshProUGUI lab = Txt(_popup, "Ranger :", 20, UiKit.Cream, false, TextAlignmentOptions.MidlineRight);
            lab.fontStyle = FontStyles.Italic;
            Place(lab.rectTransform, 1426, 196, 140, 40);
            float[] widths = { 116f, 86f, 80f };
            float x = 1506f;
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                bool on = i == DeckSortMode;
                Image b = Img(_popup, on ? "onglet_jaune" : "onglet_creme", "Tri " + DeckSortNames[i]);
                if (b.sprite == null) b.color = on ? UiKit.Ochre : UiKit.Cream;
                Place(b.rectTransform, x + widths[i] * 0.5f, 196, widths[i], 40);
                x += widths[i] + 8f;
                TextMeshProUGUI t = Txt(b.transform, DeckSortNames[i], 14, UiKit.Ink, true);
                UiKit.Stretch(t.rectTransform); t.margin = Vector4.zero;
                MakeClickable(b, () => { if (DeckSortMode == k) return; DeckSortMode = k; Sfx.Play("clic"); ShowDeckPopup(); });
            }
        }
    }
}
