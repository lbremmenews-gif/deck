using System.Collections.Generic;
using Deck.Authority;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Le Bagage (demande de Loïc du 8 décembre : « on peut au début choisir des bonus comme dans Slay the Spire pour construire un deck ») :
    /// avant le premier chemin, chacun choisit un bagage parmi trois. Deux lancent un style de sa classe (trois cartes, une carte de base
    /// en moins), le troisième est une surprise (une carte rare, voyager léger, une relique, deux cartes améliorées).
    /// Même mise en place que les paquets d'après combat : trois colonnes, le nom, la phrase, les cartes ou la relique, PRENDRE.
    /// Vue : FlowView.bag (BagV : offers, mine). Intention : IntentKind.Bag, a = l'index de l'offre.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Pour le test : bagages dessinés et cartes dedans ; le nom de celui qu'on a pris.</summary>
        public int DebugBags, DebugBagCards;
        public string DebugBagTaken = "";

        private void DrawBagV2(PlayerView v, F.FlowView f)
        {
            F.BagV bag = f.bag;
            PaperBack(_phase);
            // la bagagerie du Carole : un mur clair en haut, la moquette, une valise ouverte sous chaque bagage (CombatScreen.Toys.cs, lieux.js bagagerie)
            bool room = SceneBack(_phase, "bagagerie");
            if (room) BagToys();
            ClueTitle(_phase, "Le Bagage", "Avant de monter, chacun prend un bagage. C'est le début de ton deck : choisis ce que tu veux construire.", "", "");
            DrawFlowPastilles(v, f, room); // dans la bagagerie, les noms des joueurs s'empilent à droite : en ligne, ils passaient sur l'avis du titre
            DebugBags = 0; DebugBagCards = 0; DebugBagTaken = "";
            if (bag.mine >= 0)
            {
                F.BagOfferV mine = bag.offers.FirstOrDefault(o => o.index == bag.mine);
                DebugBagTaken = mine != null ? mine.name : "?";
                if (room)
                {
                    // les deux phrases d'attente s'écrivent sur un carton posé sur la moquette
                    Image wait = Img(_phase, "carton_aide", "Carton d'attente");
                    if (wait.sprite == null) wait.color = UiKit.Cream;
                    Place(wait.rectTransform, 960, 548, 1320, 170);
                }
                TextMeshProUGUI w = Txt(_phase, "Tu as pris « " + DebugBagTaken + " ».", 30, UiKit.Ink, true);
                Place(w.rectTransform, 960, 520, 1400, 50);
                TextMeshProUGUI w2 = Txt(_phase, "En attente des autres…", 24, UiKit.Ink, false);
                w2.fontStyle = FontStyles.Italic;
                Place(w2.rectTransform, 960, 580, 1200, 40);
                return;
            }
            int n = bag.offers.Count;
            DebugBags = n;
            const float colStep = 600f, cardW = 164f;
            float cardScale = cardW / FaceW, cardH = FaceH * cardScale;
            const float cardsTop = 470f;
            var arrivals = new List<(RectTransform, float, string, string)>();
            for (int i = 0; i < n; i++)
            {
                F.BagOfferV o = bag.offers[i];
                float cx = 960f + (i - (n - 1) * 0.5f) * colStep;
                bool style = !string.IsNullOrEmpty(o.style);
                if (room) ToyPiece(_phase, "valise_ouverte", cx - 288f, 290f, 576f, 560f);
                TextMeshProUGUI name = Txt(_phase, Caps(o.name), 28, UiKit.Ink, true, TextAlignmentOptions.Center, 5);
                Place(name.rectTransform, cx, 330, 540, 38);
                name.enableAutoSizing = true; name.fontSizeMin = 16; name.fontSizeMax = 28;
                name.raycastTarget = false;
                // une étiquette dit ce que c'est : un style à lancer, ou une surprise
                Image tag = Img(_phase, "__aucun", "Genre du bagage"); tag.sprite = null; tag.color = style ? UiKit.Ochre : UiKit.Cream;
                Place(tag.rectTransform, cx, 366, style ? 190 : 150, 26);
                tag.rectTransform.localEulerAngles = new Vector3(0, 0, -1.5f);
                UiKit.InkOutline(tag.gameObject, 2f);
                TextMeshProUGUI tt = Txt(tag.rectTransform, style ? "LANCE UN STYLE" : "SURPRISE", 15, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
                UiKit.Stretch(tt.rectTransform);
                tt.raycastTarget = false;
                TextMeshProUGUI text = Txt(_phase, o.text ?? "", 17, UiKit.Ink, false, TextAlignmentOptions.Top);
                Place(text.rectTransform, cx, 420, 500, 66); // 20 px de marge de chaque côté : le texte ne touche plus le cadre de la malle
                text.textWrappingMode = TextWrappingModes.Normal;
                text.enableAutoSizing = true; text.fontSizeMin = 11; text.fontSizeMax = 17;
                text.raycastTarget = false;
                // ce qu'il y a dedans : des cartes, ou une relique, ou rien à montrer (voyager léger, cartes améliorées)
                int m = o.cards.Count;
                float step = m <= 3 ? cardW + 12f : (540f - cardW) / Mathf.Max(1, m - 1);
                for (int c = 0; c < m; c++)
                {
                    F.CardV card = o.cards[c];
                    RectTransform face = BuildFace(_phase, "Bagage " + i + " carte " + card.name, card.classId, FlowType(card.kind), card.glyph, card.name, card.text, card.cost, out Image frame, out Image glow, out _, card.id, card);
                    Place(face, cx + (c - (m - 1) * 0.5f) * step, cardsTop + cardH * 0.5f, FaceW, FaceH);
                    face.localScale = new Vector3(cardScale, cardScale, 1f);
                    arrivals.Add((face, cardScale, card.rarity, card.id + "#" + i + "#" + c));
                    _hoverables.Add((face, cardScale, glow));
                    DebugBagCards++;
                }
                if (m == 0 && o.hasRelic && o.relic != null)
                {
                    RelicIcon(_phase, o.relic, cx, cardsTop + 70f, 110f);
                    TextMeshProUGUI rn = Txt(_phase, Caps(o.relic.name), 20, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
                    Place(rn.rectTransform, cx, cardsTop + 150f, 520, 30);
                    TextMeshProUGUI rx = Txt(_phase, o.relic.text ?? "", 17, UiKit.Ink, false, TextAlignmentOptions.Top);
                    Place(rx.rectTransform, cx, cardsTop + 200f, 480, 60);
                    rx.textWrappingMode = TextWrappingModes.Normal;
                    rx.enableAutoSizing = true; rx.fontSizeMin = 12; rx.fontSizeMax = 17;
                }
                else if (m == 0)
                {
                    string what = o.remove > 0 ? Plural(o.remove, "carte de base retirée", "cartes de base retirées") : "";
                    if (o.upgrades > 0) what += (what.Length > 0 ? "\n" : "") + Plural(o.upgrades, "carte améliorée", "cartes améliorées");
                    TextMeshProUGUI big = Txt(_phase, what, 30, UiKit.Ink, true, TextAlignmentOptions.Center);
                    Place(big.rectTransform, cx, cardsTop + cardH * 0.5f, 500, 120);
                    big.textWrappingMode = TextWrappingModes.Normal;
                }
                int idx = o.index;
                Button take = KitButton(_phase, style ? "bouton_jaune" : "bouton_creme", "PRENDRE", cx, cardsTop + cardH + 46f, 250, 60, 22, UiKit.Ink, () => PlayFlow(FK.Bag, idx));
                DebugTarget("bag:" + idx, take.targetGraphic);
            }
            ArriveCards("bagage|" + string.Join(",", bag.offers.Select(o => o.id)), arrivals);
            TextMeshProUGUI note = Txt(_phase, "Les autres choisissent en même temps. Tu construiras la suite avec les paquets gagnés après chaque combat.", 20, UiKit.Ink, false);
            Place(note.rectTransform, 960, 998, 1300, 32);
            _bottomNotes.Add(note);
        }
    }
}
