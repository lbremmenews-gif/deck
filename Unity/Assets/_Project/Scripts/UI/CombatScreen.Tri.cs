using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// « Le Tri » (règle du fil combat, 9 décembre : Loïc veut une vingtaine de combats par partie, le deck finissait à 48 cartes).
    /// Un paquet fait entrer 3 cartes et en sortir 2. Tant qu'il reste des cartes de base en double, elles sortent seules.
    /// Ensuite le joueur choisit lui-même les cartes qui sortent, dans son jeu ou dans le paquet (PackV.sort dit combien).
    /// L'écran : après « PRENDRE » sur un tel paquet, son jeu à gauche, les cartes du paquet à droite (« DU PAQUET ») ; il clique les
    /// cartes qui sortent (étiquette « SORT »), un compteur « Choisies : 1 / 2 », et trois boutons : « REVENIR AUX PAQUETS »,
    /// « SORTIR CES CARTES », « LAISSER LE JEU CHOISIR ». Une Malédiction ne sort pas (étiquette « RESTE »).
    /// Les places envoyées : 0..n-1 = une carte de mon jeu (view.deck), n + k = la k-ième carte du paquet.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private int _triPack = -1;
        private readonly List<int> _triPicked = new List<int>();

        /// <summary>Pour le test : l'écran du Tri est-il ouvert, combien de cartes y sont posées, combien cochées, combien à choisir.</summary>
        public bool DebugTriOpen;
        public int DebugTriCards, DebugTriPicked, DebugTriNeed, DebugTriSent;
        public string DebugTriLine = "";

        private void TriReset() { _triPack = -1; _triPicked.Clear(); DebugTriOpen = false; }

        /// <summary>Le paquet choisi demande-t-il un Tri, et est-il toujours proposé ?</summary>
        private F.PackV TriPack(F.RewardV r)
        {
            if (r == null || r.done || _triPack < 0) return null;
            F.PackV p = r.packs.FirstOrDefault(x => x.index == _triPack);
            return p != null && p.sort > 0 && p.cards.Count > 1 ? p : null;
        }

        /// <summary>« PRENDRE » : un paquet sans Tri part tout de suite ; sinon l'écran du Tri s'ouvre.</summary>
        private void TakePackClicked(F.PackV p)
        {
            if (p.sort <= 0) { FlyPack(p.index); PlayFlow(FK.TakeReward, p.index); return; }
            _triPack = p.index; _triPicked.Clear();
            Sfx.Play("onglet");
            Redraw();
        }

        private void TriToggle(int place, int need)
        {
            if (_triPicked.Contains(place)) _triPicked.Remove(place);
            else
            {
                // déjà complet : la plus ancienne coche laisse sa place
                if (_triPicked.Count >= need && _triPicked.Count > 0) _triPicked.RemoveAt(0);
                _triPicked.Add(place);
            }
            Sfx.Varied("carte_defausse", 0.5f, 0.1f);
            Redraw();
        }

        /// <summary>L'écran du Tri, à la place des paquets. Rend faux s'il n'y a rien à trier (l'écran des paquets se dessine alors).</summary>
        private bool DrawTri(PlayerView v, F.FlowView f, F.RewardV r)
        {
            F.PackV p = TriPack(r);
            if (p == null) { if (_triPack >= 0) TriReset(); return false; }
            List<F.CardV> deck = f.deck ?? new List<F.CardV>();
            int n = deck.Count, need = p.sort;
            _triPicked.RemoveAll(x => x < 0 || x >= n + p.cards.Count);
            DebugTriOpen = true; DebugTriNeed = need; DebugTriCards = 0;

            PaperVeil(_phase);
            BookMargins(_phase);
            TitleRibbon("LE TRI", 134, 520, 76, UiKit.Ochre, UiKit.Ink, 46);
            string line = "« " + p.name + " » entre dans ton jeu. Choisis " + (need > 1 ? "les " + need + " cartes qui en sortent" : "la carte qui en sort")
                + " : dans ton jeu, ou dans le paquet.";
            DebugTriLine = line;
            TextMeshProUGUI head = Txt(_phase, line, 22, UiKit.Ink, false, TextAlignmentOptions.Center);
            head.fontStyle = FontStyles.Italic;
            head.enableAutoSizing = true; head.fontSizeMin = 15; head.fontSizeMax = 22;
            Place(head.rectTransform, 960, 204, 1500, 32);

            // à gauche, mon jeu ; à droite, les cartes du paquet
            const float ax = 110f, aw = 1220f, ay = 286f, ah = 590f, gap = 14f;
            TextMeshProUGUI lt = Txt(_phase, "TON JEU · " + n + (n > 1 ? " CARTES" : " CARTE"), 18, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(lt.rectTransform, 300f, 246f, 600f, 26f);   // après la colonne des alliés, qui descend jusqu'ici
            TextMeshProUGUI rt = Txt(_phase, "DU PAQUET", 18, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(rt.rectTransform, 1424f, 246f, 380f, 26f);
            Image rule = GridBox(_phase, new Color(0.114f, 0.102f, 0.137f, 0.35f), "Filet");
            PlaceTL(rule.rectTransform, 1376f, 250f, 3f, 620f);

            // la plus grande carte qui fait tenir tout le jeu dans sa zone
            float w = 80f; int cols = 1;
            for (float tw = 150f; tw >= 80f; tw -= 2f)
            {
                int c = Mathf.Max(1, Mathf.FloorToInt((aw + gap) / (tw + gap)));
                int rows = Mathf.CeilToInt(Mathf.Max(1, n) / (float)c);
                if (rows * (tw * 1.5625f + gap) - gap <= ah) { w = tw; cols = c; break; }
                cols = c;
            }
            float h = w * 1.5625f, s = w / FaceW;
            for (int i = 0; i < n; i++)
                TriCard(deck[i], i, ax + w * 0.5f + (i % cols) * (w + gap), ay + h * 0.5f + (i / cols) * (h + gap), s, need);
            const float pw = 118f;
            float ph = pw * 1.5625f, ps = pw / FaceW;
            for (int k = 0; k < p.cards.Count && k < 3; k++)
                TriCard(p.cards[k], n + k, 1424f + pw * 0.5f + k * (pw + gap), ay + ph * 0.5f, ps, need);

            // le compte, et les trois boutons
            int picked = _triPicked.Count;
            DebugTriPicked = picked;
            TextMeshProUGUI count = Txt(_phase, "Choisies : " + picked + " / " + need, 26, picked >= need ? UiKit.Green : UiKit.Ink, true, TextAlignmentOptions.Center, 2);
            Place(count.rectTransform, 960, 922, 600, 36);
            Button back = KitButton(_phase, "bouton_creme", "REVENIR AUX PAQUETS", 560, 996, 340, 64, 18, UiKit.Ink, () => { TriReset(); Redraw(); });
            DebugTarget("tri:retour", back.targetGraphic);
            bool ready = picked >= need;
            int pack = p.index;
            Button go = KitButton(_phase, ready ? "bouton_jaune" : "bouton_creme", "SORTIR CES CARTES", 960, 996, 340, 64, 18, ready ? UiKit.Ink : UiKit.Muted, () =>
            {
                if (_v == null || _triPicked.Count < need) return;
                DebugTriSent++;
                Emit(PlayerIntent.TakePackSorted(_v.playerId, pack, _triPicked.Take(need).ToList()));
                TriReset();
            });
            go.interactable = ready;
            DebugTarget("tri:sortir", go.targetGraphic);
            Button auto = KitButton(_phase, "bouton_creme", "LAISSER LE JEU CHOISIR", 1360, 996, 340, 64, 18, UiKit.Ink, () => { DebugTriSent++; PlayFlow(FK.TakeReward, pack); TriReset(); });
            DebugTarget("tri:jeu", auto.targetGraphic);
            return true;
        }

        /// <summary>Une carte du Tri : on la clique pour la cocher ; cochée, elle pâlit sous l'étiquette « SORT ».</summary>
        private void TriCard(F.CardV c, int place, float cx, float cy, float scale, int need)
        {
            RectTransform face = BuildFace(_phase, "Tri " + place + " " + c.name, c.classId, FlowType(c.kind), c.glyph, c.name, c.text, c.cost, out Image frame, out Image glow, out _, c.id, c);
            Place(face, cx, cy, FaceW, FaceH);
            face.localScale = new Vector3(scale, scale, 1f);
            DebugTriCards++;
            bool stays = c.kind == "malediction"; // une Malédiction ne sort pas d'un jeu en prenant un paquet (ArcanaRun.CanSort)
            bool on = !stays && _triPicked.Contains(place);
            if (on || stays)
            {
                // l'étiquette, en travers de la carte (dans le repère de la face, 384 × 600)
                Image tag = Img(face, "__aucun", on ? "Sort" : "Reste");
                tag.sprite = null; tag.color = on ? UiKit.Red : UiKit.Muted; tag.raycastTarget = false;
                Local(tag.rectTransform, 0f, 0f, 330f, 92f);
                tag.rectTransform.localEulerAngles = new Vector3(0f, 0f, on ? -8f : 6f);
                UiKit.InkOutline(tag.gameObject, 4f);
                TextMeshProUGUI tt = Txt(tag.rectTransform, on ? "SORT" : "RESTE", 64, UiKit.Cream, true, TextAlignmentOptions.Center, 10);
                UiKit.Stretch(tt.rectTransform);
                tt.raycastTarget = false;
            }
            if (on)
            {
                var cg = face.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0.62f;
            }
            if (!stays)
            {
                MakeClickable(frame, () => TriToggle(place, need));
                DebugTarget("tri:carte" + place, frame);
            }
            _hoverables.Add((face, scale, glow));
        }
    }
}
