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

        /// <summary>La phrase du bagage, sans la liste des cartes quand elles sont dessinées dessous.</summary>
        private static string BagLine(F.BagOfferV o)
        {
            string t = o.text ?? "";
            // une relique ou un souvenir rare : son nom et son effet sont dessinés dessous, la phrase s'arrête aux deux points
            if (o.kind == "relique" || o.kind == "rare")
            {
                int colon = t.IndexOf(" : ", System.StringComparison.Ordinal);
                return colon > 0 && (o.hasRelic || o.cards.Count > 0) ? t.Substring(0, colon) + "." : t;
            }
            int cut = o.cards.Count > 0 ? t.IndexOf(" Tu reçois ", System.StringComparison.Ordinal) : -1;
            return cut > 0 ? t.Substring(0, cut) : t;
        }

        private void DrawBagV2(PlayerView v, F.FlowView f)
        {
            F.BagV bag = f.bag;
            if (_othersSig != "grille") DrawOthers(v);   // la colonne des vies laisse la place aux étagères
            PaperBack(_phase);
            // la bagagerie du Carole Hotel (24 décembre, « trop austère ») : papier peint, étagères, boiserie et moquette rouge ; une valise ouverte sous
            // chaque bagage. Maquette : Docs/maquette-vfx/bagagerie.js ; étiquettes : BagToys (CombatScreen.Toys.cs)
            bool room = SceneBack(_phase, "bagagerie");
            if (room) BagToys();
            const string ask = "Prends un bagage : c'est le début de ton deck.";
            if (room)
            {
                TextMeshProUGUI t = Gothic(Txt(_phase, "Le Bagage", 66, UiKit.Cream, false, TextAlignmentOptions.Center), "Le Bagage");
                t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMin = 34; t.fontSizeMax = 66;
                Place(t.rectTransform, 960, 124, 800, 80);
                TextMeshProUGUI sub = Txt(_phase, ask, 25, UiKit.Cream, false, TextAlignmentOptions.Center);
                sub.enableAutoSizing = true; sub.fontSizeMin = 16; sub.fontSizeMax = 25; sub.textWrappingMode = TextWrappingModes.NoWrap;
                Place(sub.rectTransform, 960, 198, 596, 36);   // finit avant la bulle de Salem (x 1266), même en allemand
                BagWaiting(v, f);
            }
            else
            {
                ClueTitle(_phase, "Le Bagage", ask, "", "");
                DrawFlowPastilles(v, f);
            }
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
                TextMeshProUGUI w2 = Txt(_phase, WaitFor(f), 24, UiKit.Ink, false);
                w2.fontStyle = FontStyles.Italic;
                Place(w2.rectTransform, 960, 580, 1200, 40);
                WaitDots.On(w2, _art != null ? _art.Ui("sablier") : null);
                return;
            }
            int n = bag.offers.Count;
            DebugBags = n;
            const float colStep = 600f, cardW = 158f;
            float cardScale = cardW / FaceW, cardH = FaceH * cardScale;
            const float cardsTop = 488f; // dans la valise ; à y 470, le haut des cartes mordait sur la charnière
            var arrivals = new List<(RectTransform, float, string, string)>();
            for (int i = 0; i < n; i++)
            {
                F.BagOfferV o = bag.offers[i];
                float cx = 960f + (i - (n - 1) * 0.5f) * colStep;
                bool style = !string.IsNullOrEmpty(o.style);
                if (room) ToyPiece(_phase, "valise_ouverte", cx - 288f, 290f, 576f, 560f);
                TextMeshProUGUI name = Txt(_phase, Caps(o.name), 30, UiKit.Ink, true, TextAlignmentOptions.Center, 5);
                Place(name.rectTransform, cx, 338, 500, 42);
                name.enableAutoSizing = true; name.fontSizeMin = 18; name.fontSizeMax = 30;
                name.raycastTarget = false;
                // Le couvercle : le nom, ce que fait le style, et ce qui sort du deck (24 décembre, polissage). La liste « Tu reçois … » de la phrase
                // répétait en petit les cartes dessinées juste dessous, et l'étiquette « LANCE UN STYLE » serrait le tout : retirées.
                bool leaves = o.cards.Count > 0 && o.remove > 0;
                TextMeshProUGUI text = Txt(_phase, BagLine(o), 21, UiKit.Ink, false, TextAlignmentOptions.Center);
                Place(text.rectTransform, cx, leaves ? 390 : 402, 500, 62);
                text.textWrappingMode = TextWrappingModes.Normal; text.lineSpacing = 4f;
                text.enableAutoSizing = true; text.fontSizeMin = 14; text.fontSizeMax = 21;
                text.raycastTarget = false;
                if (leaves)
                {
                    TextMeshProUGUI gone = Txt(_phase, Plural(o.remove, "carte de base sort", "cartes de base sortent") + " de ton deck", 17, UiKit.Red, true, TextAlignmentOptions.Center);
                    Place(gone.rectTransform, cx, 438, 480, 24);
                    gone.enableAutoSizing = true; gone.fontSizeMin = 13; gone.fontSizeMax = 17;
                    gone.raycastTarget = false;
                }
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
                    RelicIcon(_phase, o.relic, cx, cardsTop + 66f, 120f);
                    TextMeshProUGUI rn = Txt(_phase, Caps(o.relic.name), 24, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
                    Place(rn.rectTransform, cx, cardsTop + 150f, 500, 34);
                    TextMeshProUGUI rx = Txt(_phase, o.relic.text ?? "", 20, UiKit.Ink, false, TextAlignmentOptions.Top);
                    Place(rx.rectTransform, cx, cardsTop + 206f, 480, 64);
                    rx.textWrappingMode = TextWrappingModes.Normal;
                    rx.enableAutoSizing = true; rx.fontSizeMin = 14; rx.fontSizeMax = 20;
                }
                else if (m == 0)
                {
                    string what = o.remove > 0 ? Plural(o.remove, "carte de base retirée", "cartes de base retirées") : "";
                    if (o.upgrades > 0) what += (what.Length > 0 ? "\n" : "") + Plural(o.upgrades, "carte améliorée", "cartes améliorées");
                    TextMeshProUGUI big = Txt(_phase, what, 27, UiKit.Ink, true, TextAlignmentOptions.Center);
                    Place(big.rectTransform, cx, cardsTop + cardH - 34f, 500, 72);
                    big.textWrappingMode = TextWrappingModes.Normal;
                    // autant de dos de cartes que de cartes touchées, en éventail
                    int backs = Mathf.Clamp(o.remove + o.upgrades, 1, 5);
                    for (int c = 0; c < backs; c++)
                    {
                        float at = c - (backs - 1) * 0.5f;
                        Image back = Img(_phase, "carte_dos", "Dos " + c); back.raycastTarget = false; back.preserveAspect = true;
                        if (back.sprite == null) { back.enabled = false; continue; }
                        Place(back.rectTransform, cx + at * 74f, cardsTop + 92f + at * at * 7f, 104f, 162f);
                        back.rectTransform.localEulerAngles = new Vector3(0f, 0f, -at * 9f);
                    }
                }
                int idx = o.index;
                Button take = KitButton(_phase, style ? "bouton_jaune" : "bouton_creme", "PRENDRE", cx, cardsTop + cardH + 40f, 250, 54, 23, UiKit.Ink, () => PlayFlow(FK.Bag, idx));
                DebugTarget("bag:" + idx, take.targetGraphic);
            }
            ArriveCards("bagage|" + string.Join(",", bag.offers.Select(o => o.id)), arrivals);
        }

        /// <summary>Les autres joueurs, en ligne sur la moquette : leur signe, leur nom, et la coche quand ils ont pris leur bagage.</summary>
        private void BagWaiting(PlayerView v, F.FlowView f)
        {
            List<F.SeatV> others = f.seats.Where(s => s.player != v.playerId).ToList();
            const float step = 330f, y = 950f;
            for (int i = 0; i < others.Count; i++)
            {
                F.SeatV s = others[i];
                float cx = 960f + (i - (others.Count - 1) * 0.5f) * step;
                Image sign = Img(_phase, "signe_" + s.classId, "Signe de " + s.name); sign.raycastTarget = false;
                Place(sign.rectTransform, cx - 112f, y, 50f, 50f);
                if (sign.sprite == null) sign.enabled = false;
                TextMeshProUGUI nm = Txt(_phase, s.name, 23, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
                nm.textWrappingMode = TextWrappingModes.NoWrap; nm.enableAutoSizing = true; nm.fontSizeMin = 14; nm.fontSizeMax = 23;
                PlaceTL(nm.rectTransform, cx - 76f, y - 17f, 160f, 34f);
                Image p = Img(_phase, s.ready ? "pastille_pret" : "pastille_attente", "Pastille " + s.name);
                Place(p.rectTransform, cx + 108f, y, 36f, 36f);
            }
        }
    }
}
