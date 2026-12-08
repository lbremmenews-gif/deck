using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Reliques : pastilles près de chaque joueur (les miennes dans la barre du haut, celles des autres sur leur ligne), bulle au survol ;
    /// l'écran du coffre (événement, étape 2), l'écran de l'insigne (étape 3), la règle en clair d'un événement, le bouton discret
    /// du possédé « si on me désigne, je gâche », et le jeton « Pari tenu » pendant le combat du Pari.
    /// Repères : Docs/maquette-vfx/README.md, « Reliques, coffre, insigne, Le Pari, un seul tribunal (8 décembre) ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        private static readonly Dictionary<string, Texture2D> RelicTexs = new Dictionary<string, Texture2D>();
        private static readonly Color TableWood = UiKit.Hex(0x5a3f2c), TableEdge = UiKit.Hex(0x2b2833);
        private RectTransform _myRelics;
        private string _myRelicsSig = "";

        private static Texture2D RelicTex(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!RelicTexs.TryGetValue(id, out Texture2D t)) { t = Resources.Load<Texture2D>("Relics/" + id); RelicTexs[id] = t; }
            return t;
        }

        /// <summary>L'initiale d'une relique, sans l'article (« La Dent de lait » : D).</summary>
        private static string RelicInitial(string name)
        {
            string n = (name ?? "").Trim();
            foreach (string art in new[] { "La ", "Le ", "Les ", "L'", "L’", "Un ", "Une " })
                if (n.StartsWith(art, StringComparison.Ordinal) && n.Length > art.Length) { n = n.Substring(art.Length); break; }
            return n.Length > 0 ? n.Substring(0, 1).ToUpperInvariant() : "?";
        }

        /// <summary>
        /// Une relique posée : son dessin (Resources/Relics/&lt;id&gt;) ou, à défaut, une pastille de papier à son initiale.
        /// Bulle au survol : nom et texte. Rend la zone de la relique.
        /// </summary>
        private RectTransform RelicIcon(Transform parent, F.RelicV r, float cx, float cy, float size, bool tip = true)
        {
            RectTransform holder = UiKit.Rect("Relique " + r.name, parent);
            Place(holder, cx, cy, size, size);
            Texture2D tex = RelicTex(r.id);
            if (tex != null)
            {
                RectTransform rt = UiKit.Rect("Dessin", holder);
                var ri = rt.gameObject.AddComponent<RawImage>();
                ri.texture = tex; ri.raycastTarget = false;
                Local(rt, 0, 0, size, size);
            }
            else
            {
                Image ink = Img(holder, "pastille_nombre", "Bord");
                ink.color = UiKit.Ink;
                Local(ink.rectTransform, 0, 0, size, size);
                Image paper = Img(holder, "pastille_nombre", "Papier");
                paper.color = UiKit.Cream;
                Local(paper.rectTransform, 0, 0, size * 0.86f, size * 0.86f);
                Color ic = string.IsNullOrEmpty(r.classId) ? UiKit.Ink : ClassInk(r.classId);
                TextMeshProUGUI t = Txt(holder, RelicInitial(r.name), size * 0.5f, ic, true);
                t.margin = Vector4.zero;
                Local(t.rectTransform, 0, 0, size, size);
            }
            if (r.insigne && size < 100f)
            {
                Image star = Img(holder, "pastille_nombre", "Insigne");
                star.color = TopGold;
                Local(star.rectTransform, size * 0.36f, -size * 0.36f, size * 0.26f, size * 0.26f);
            }
            if (tip) TipOnText(holder, r.name, r.text, r.classId);
            return holder;
        }

        // ------------------------------------------------------------------ barre du haut : mes reliques, le Pari

        /// <summary>À droite de la barre du haut, avant la carte : le jeton « Pari tenu » puis mes reliques. Rend le bord gauche occupé.</summary>
        private float DrawMyRelics(PlayerView v)
        {
            F.FlowView f = v.flow;
            F.SeatV me = f.seats.FirstOrDefault(s => s.player == v.playerId);
            bool wager = v.phase == "Combat" && f.combat != null && f.combat.wager;
            var sb = new StringBuilder();
            sb.Append(wager ? "pari|" : "|");
            if (me != null) foreach (F.RelicV r in me.relics) sb.Append(r.id).Append(',');
            string sig = sb.ToString();
            int n = me != null ? me.relics.Count : 0;
            float left = 1740f - n * 46f - (wager ? 150f : 0f);
            if (sig == _myRelicsSig && _myRelics != null) return left;
            _myRelicsSig = sig;
            if (_myRelics == null) { _myRelics = UiKit.Rect("Mes reliques", _banner); UiKit.Stretch(_myRelics); }
            UiKit.Clear(_myRelics);
            float x = 1740f;
            if (me != null)
                for (int i = me.relics.Count - 1; i >= 0; i--)
                {
                    x -= 46f;
                    RelicIcon(_myRelics, me.relics[i], x + 23f, 32f, 42f);
                }
            if (wager)
            {
                x -= 150f;
                Image tok = Img(_myRelics, "__aucun", "Pari tenu");
                tok.sprite = null; tok.color = UiKit.Red;
                Place(tok.rectTransform, x + 70f, 32f, 136f, 36f);
                TextMeshProUGUI t = Txt(tok.rectTransform, "PARI TENU", 17, UiKit.Cream, true, TextAlignmentOptions.Center, 3);
                t.margin = Vector4.zero;
                UiKit.Stretch(t.rectTransform);
                TipOn(tok.rectTransform, () =>
                {
                    F.KeywordV k = F.FlowGlossary.Get("pari");
                    return new List<F.KeywordV> { k ?? new F.KeywordV { id = "", name = "Pari tenu", text = "La table a tenu le Pari : les anges frappent plus fort, et les souvenirs sont meilleurs si elle gagne ce combat.", classId = "" } };
                }, false);
            }
            return left;
        }

        /// <summary>Les reliques d'un autre joueur, en petites pastilles au bout de sa ligne.</summary>
        private void OtherRelics(F.SeatV s, float x0, float y)
        {
            if (s == null) return;
            for (int k = 0; k < s.relics.Count; k++) RelicIcon(_others, s.relics[k], x0 + k * 30f, y, 26f);
        }

        // ------------------------------------------------------------------ événement : la règle, gâcher

        /// <summary>« La règle » : un encadré sous le texte d'ambiance. Rend le y sous l'encadré.</summary>
        private float RuleBox(Transform parent, string rules, float y)
        {
            if (string.IsNullOrEmpty(rules)) return y;
            const float w = 780f, pad = 18f;
            TextMeshProUGUI body = Txt(parent, rules, 18, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            float th = Mathf.Min(body.GetPreferredValues(rules, w - pad * 2f, 0f).y, 150f);
            float h = 14f + 26f + 4f + th + 12f;
            float top = y + 14f;
            Image ink = Img(parent, "__aucun", "La règle (bord)"); ink.sprite = null; ink.color = UiKit.Ink;
            PlaceTL(ink.rectTransform, 920, top, w, h);
            Image paper = Img(parent, "__aucun", "La règle"); paper.sprite = null; paper.color = UiKit.Hex(0xf1ead7);
            PlaceTL(paper.rectTransform, 922, top + 2f, w - 4f, h - 4f);
            Image stripe = Img(parent, "__aucun", "Liseré"); stripe.sprite = null; stripe.color = UiKit.Red;
            PlaceTL(stripe.rectTransform, 922, top + 2f, 6f, h - 4f);
            TextMeshProUGUI title = Txt(parent, "LA RÈGLE", 19, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(title.rectTransform, 920 + pad + 4f, top + pad - 4f, w - pad * 2f, 28f);
            body.transform.SetAsLastSibling();
            PlaceTL(body.rectTransform, 920 + pad + 4f, top + pad + 30f, w - pad * 2f - 4f, th + 4f);
            if (th >= 150f) { body.enableAutoSizing = true; body.fontSizeMin = 14; body.fontSizeMax = 18; }
            return top + h;
        }

        /// <summary>Possédé seul : un petit bouton discret sous la grande carte. Personne d'autre ne le voit (canSpoil n'est vrai que chez lui).</summary>
        private void SpoilButton(Transform parent, F.EventV e)
        {
            if (!e.canSpoil) return;
            bool on = e.spoil;
            Image b = Img(parent, "__aucun", "Gâcher");
            b.sprite = null;
            b.color = on ? new Color(0.45f, 0.12f, 0.10f, 0.92f) : new Color(0.114f, 0.102f, 0.137f, 0.55f);
            Place(b.rectTransform, 590, 1012, 470, 40);
            TextMeshProUGUI t = Txt(b.rectTransform, "Si on me désigne, je gâche (1 Dîme)", 17, UiKit.Cream, false, TextAlignmentOptions.Center);
            t.margin = Vector4.zero;
            UiKit.Stretch(t.rectTransform);
            t.fontStyle = FontStyles.Italic;
            MakeClickable(b, () => PlayFlow(FK.Spoil, on ? 0 : 1));
            HoverLift.Add(b, b.rectTransform, new Vector2(0f, -3f));
        }

        // ------------------------------------------------------------------ le coffre (étape 2), l'insigne (étape 3)

        /// <summary>Une table de bois sombre au milieu de l'écran, où l'on pose les reliques.</summary>
        private void RelicTable(Transform parent, float top, float h)
        {
            Image shade = Img(parent, "__aucun", "Ombre de la table"); shade.sprite = null; shade.color = new Color(0f, 0f, 0f, 0.18f);
            PlaceTL(shade.rectTransform, 170, top + 14f, 1600, h);
            Image wood = Img(parent, "__aucun", "Table"); wood.sprite = null; wood.color = TableWood;
            PlaceTL(wood.rectTransform, 160, top, 1600, h);
            Image edge = Img(parent, "__aucun", "Bord de la table"); edge.sprite = null; edge.color = TableEdge;
            PlaceTL(edge.rectTransform, 160, top + h - 14f, 1600, 14f);
            for (int i = 0; i < 5; i++)
            {
                Image grain = Img(parent, "__aucun", "Veine"); grain.sprite = null; grain.color = new Color(0f, 0f, 0f, 0.10f);
                PlaceTL(grain.rectTransform, 200 + i * 290, top + 22f + (i * 37 % 5) * 18f, 220 + (i * 53 % 90), 3f);
            }
        }

        /// <summary>Une relique en grand sur la table : dessin, nom, texte ; grisée si pas pour moi ; cliquable si je peux la prendre.</summary>
        private void BigRelic(Transform parent, F.RelicV r, float cx, float tableTop, bool mine, bool clickable, Action click, string note, bool greyIfNotAllowed = true)
        {
            const float size = 210f;
            float cy = tableTop + 40f;
            RectTransform group = UiKit.Rect("Relique posée " + r.name, parent);
            UiKit.Stretch(group);
            bool ok = r.allowed || !greyIfNotAllowed;
            if (!ok)
            {
                var cg = group.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0.38f;
                cg.blocksRaycasts = false;
            }
            if (mine)
            {
                Image ring = Img(group, "pastille_nombre", "Mon choix");
                ring.color = new Color(UiKit.Red.r, UiKit.Red.g, UiKit.Red.b, 0.85f);
                Place(ring.rectTransform, cx, cy, size + 34f, size + 34f);
                Image inner = Img(group, "pastille_nombre", "Mon choix (fond)");
                inner.color = UiKit.Hex(0xf1ead7);
                Place(inner.rectTransform, cx, cy, size + 18f, size + 18f);
            }
            Image hit = Img(group, "__aucun", "Zone");
            hit.sprite = null; hit.color = new Color(1f, 1f, 1f, 0f);
            Place(hit.rectTransform, cx, cy + 120f, 330f, 420f);
            RectTransform icon = RelicIcon(group, r, cx, cy, size, false);
            Color ic = string.IsNullOrEmpty(r.classId) ? UiKit.Ink : ClassInk(r.classId);
            TextMeshProUGUI nm = Txt(group, Caps(r.name), 24, ic, true, TextAlignmentOptions.Center, 2);
            Place(nm.rectTransform, cx, cy + size * 0.5f + 64f, 330f, 34f);
            nm.enableAutoSizing = true; nm.fontSizeMin = 15; nm.fontSizeMax = 24;
            TextMeshProUGUI tx = Txt(group, BoldKeywords(r.text), 19, UiKit.Ink, false, TextAlignmentOptions.Top);
            tx.textWrappingMode = TextWrappingModes.Normal;
            PlaceTL(tx.rectTransform, cx - 155f, cy + size * 0.5f + 88f, 310f, 140f);
            tx.enableAutoSizing = true; tx.fontSizeMin = 13; tx.fontSizeMax = 19;
            TipOnCard(hit.rectTransform, r.text);
            if (!string.IsNullOrEmpty(note))
            {
                TextMeshProUGUI nt = Txt(group, note, 17, mine ? UiKit.Red : CountGrey, true, TextAlignmentOptions.Center, 3);
                Place(nt.rectTransform, cx, cy + size * 0.5f + 244f, 330f, 26f);
            }
            if (clickable && ok && click != null)
            {
                MakeClickable(hit, () => click());
                HoverLift.Add(hit, icon, new Vector2(0f, -10f));
            }
        }

        private float RelicX(int i, int n) => 960f + (i - (n - 1) * 0.5f) * Mathf.Min(380f, 1500f / Mathf.Max(1, n));

        /// <summary>Le coffre : une relique par joueur ; chacun clique celle qu'il veut (ou « peu importe »).</summary>
        private void DrawChestV2(PlayerView v, F.FlowView f, F.EventV e)
        {
            TextMeshProUGUI t = Txt(_phase, Caps(string.IsNullOrEmpty(e.title) ? "Le coffre" : e.title), 50, UiKit.Red, true, TextAlignmentOptions.Center, 6);
            Place(t.rectTransform, 960, 150, 1200, 70);
            TextMeshProUGUI sub = Txt(_phase, "Le coffre est ouvert. Dis quelle relique tu veux. Deux sur la même : le sort décide.", 24, UiKit.Ink, false, TextAlignmentOptions.Center);
            Place(sub.rectTransform, 960, 214, 1400, 40);
            float tableTop = 330f;
            RelicTable(_phase, tableTop, 150f);
            int n = e.relics.Count;
            for (int i = 0; i < n; i++)
            {
                F.RelicV r = e.relics[i];
                int idx = i;
                bool mine = e.myRelic == i;
                string note = mine ? "TON CHOIX" : (!r.allowed ? "PAS POUR TOI" : "");
                BigRelic(_phase, r, RelicX(i, n), tableTop, mine, true, () => PlayFlow(FK.PickRelic, idx), note);
            }
            // « Peu importe » et le compte.
            bool any = e.myRelic == -1;
            Image b = Img(_phase, any ? "option_barre_choisie" : "option_barre", "Peu importe");
            if (b.sprite == null) b.color = UiKit.Hex(0x2b2833);
            Place(b.rectTransform, 960, 930, any ? 440f : 420f, any ? 84f : 74f);
            TextMeshProUGUI bt = Txt(b.rectTransform, "PEU IMPORTE", 26, UiKit.Ochre, true, TextAlignmentOptions.Center, 2);
            bt.margin = Vector4.zero;
            UiKit.Stretch(bt.rectTransform);
            MakeClickable(b, () => PlayFlow(FK.PickRelic, -1));
            if (!any) HoverLift.Add(b, b.rectTransform, new Vector2(0f, -4f), _art != null ? _art.Ui("option_barre_survol") : null);
            string mineTxt = e.myRelic >= 0 && e.myRelic < n ? "Ton choix : " + e.relics[e.myRelic].name : (any ? "Ton choix : peu importe" : "Tu n'as pas encore choisi");
            TextMeshProUGUI ct = Txt(_phase, mineTxt + "   ·   " + e.votedCount + " / " + f.playerCount + " ont choisi", 20, CountGrey, true, TextAlignmentOptions.Center, 2);
            Place(ct.rectTransform, 960, 1000, 1200, 30);
        }

        /// <summary>L'insigne : un seul joueur choisit parmi trois ; les autres regardent.</summary>
        private void DrawInsigniaV2(PlayerView v, F.FlowView f, F.EventV e)
        {
            int me = v.playerId;
            bool chooser = e.relicFor == me;
            TextMeshProUGUI t = Txt(_phase, Caps(string.IsNullOrEmpty(e.title) ? "L'insigne" : e.title), 50, UiKit.Red, true, TextAlignmentOptions.Center, 6);
            Place(t.rectTransform, 960, 150, 1200, 70);
            string line = chooser ? "Choisis ton insigne." : SeatName(e.relicFor) + " choisit son insigne.";
            TextMeshProUGUI sub = Txt(_phase, line, 26, UiKit.Ink, false, TextAlignmentOptions.Center);
            Place(sub.rectTransform, 960, 214, 1400, 40);
            if (e.relicFor >= 0)
            {
                string cls = ClassOf(f, e.relicFor);
                Image sign = Img(_phase, "signe_" + cls, "Qui choisit");
                Place(sign.rectTransform, 960, 272, 52, 52);
            }
            float tableTop = 330f;
            RelicTable(_phase, tableTop, 150f);
            int n = e.relics.Count;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                BigRelic(_phase, e.relics[i], RelicX(i, n), tableTop, false, chooser, () => PlayFlow(FK.PickRelic, idx), "", false);
            }
            if (!chooser)
            {
                TextMeshProUGUI w = Txt(_phase, "Tout le monde regarde.", 20, CountGrey, false, TextAlignmentOptions.Center);
                w.fontStyle = FontStyles.Italic;
                Place(w.rectTransform, 960, 960, 1000, 30);
            }
        }

        /// <summary>Pour le test : y a-t-il un écran de relique ouvert (2 coffre, 3 insigne) ?</summary>
        public int DebugRelicStage => _v != null && _v.hasFlow && _v.flow != null && _v.flow.phase == (int)F.FlowPhase.Event && _v.flow.evt != null ? _v.flow.evt.stage : -1;
    }
}
