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
            if (r.trophy && size < 100f)
            {
                // un trophée ne sort d'aucun coffre : une petite couronne d'or dans le coin, sur un rond d'encre (lisible sur tout fond)
                Image disc = Img(holder, "pastille_nombre", "Trophée (fond)");
                // dans la colonne des autres (26 px), la couronne grossit pour rester lisible, toujours dans la case
                bool tiny = size < 32f; float dk = tiny ? 0.56f : 0.42f, ck = tiny ? 0.48f : 0.36f, off = tiny ? 0.22f : 0.29f;
                disc.color = UiKit.Ink; disc.raycastTarget = false;
                Local(disc.rectTransform, -size * off, -size * off, size * dk, size * dk); // reste dans la case de la relique
                Image crown = Img(holder, "picto_couronne", "Trophée");
                crown.raycastTarget = false;
                Local(crown.rectTransform, -size * off, -size * (off + 0.01f), size * ck, size * ck);
                DebugTrophyMarks++;
                if (parent == _myRelics) _myTrophyPill = holder; else _otherTrophyPill = holder;
            }
            if (tip) TipOnText(holder, r.name, RelicTipText(r), r.classId);
            return holder;
        }

        /// <summary>Pour le test : marques de trophée dessinées sur des pastilles de relique, et où sont la mienne et celle d'un autre.</summary>
        public int DebugTrophyMarks;
        private RectTransform _myTrophyPill, _otherTrophyPill;
        public Vector2 DebugTrophyPillMine => _myTrophyPill != null && _myTrophyPill.gameObject.activeInHierarchy ? StageRectOf(_myTrophyPill).center : new Vector2(-999f, -999f);
        public Vector2 DebugTrophyPillOther => _otherTrophyPill != null && _otherTrophyPill.gameObject.activeInHierarchy ? StageRectOf(_otherTrophyPill).center : new Vector2(-999f, -999f);

        /// <summary>Le texte de la bulle d'une relique : ce qu'elle fait, et pour un trophée la seule façon de le gagner.</summary>
        public static string RelicTipText(F.RelicV r)
        {
            if (r == null) return "";
            return r.trophy && !string.IsNullOrEmpty(r.how) ? r.text + " " + r.how : r.text;
        }

        // ------------------------------------------------------------------ barre du haut : mes reliques, le Pari

        /// <summary>
        /// À droite de la barre du haut, avant la carte : mes trois poches de fioles à place fixe (x 1486 à 1654, les crochets du combat),
        /// puis, vers la gauche, mes reliques, le jeton « Pari tenu », les moutons, les chaises de la télé, le tricycle et le carnet. Rend le bord gauche occupé.
        /// </summary>
        private float DrawMyRelics(PlayerView v)
        {
            F.FlowView f = v.flow;
            F.SeatV me = f.seats.FirstOrDefault(s => s.player == v.playerId);
            bool wager = v.phase == "Combat" && f.combat != null && f.combat.wager;
            var sb = new StringBuilder();
            sb.Append(wager ? "pari|" : "|");
            if (me != null) foreach (F.RelicV r in me.relics) sb.Append(r.id).Append(',');
            sb.Append(f.sheep).Append('|');
            sb.Append(FioleSig(v));
            sb.Append('|').Append(f.clues).Append(f.fiches.Count).Append('|').Append(f.chairs).Append('|').Append(f.quiet).Append(f.catLife ? "|chat" : "");
            string sig = sb.ToString();
            if (sig == _myRelicsSig && _myRelics != null) return _myRelicsLeft;
            _myRelicsSig = sig;
            if (_myRelics == null) { _myRelics = UiKit.Rect("Mes reliques", _banner); UiKit.Stretch(_myRelics); }
            UiKit.Clear(_myRelics);
            float x = DrawMyFioleRack(v);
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
            if (f.sheep > 0)
            {
                // « MAnon » : des moutons suivent encore la table
                x -= 60f;
                RectTransform lamb = UiKit.Rect("Moutons", _myRelics); Place(lamb, x + 30f, 32f, 50f, 50f);
                Local(Img(lamb, "etat_mouton", "Mouton").rectTransform, -2f, 0f, 48f, 48f);
                Image pill = Img(lamb, "pastille_compte", "Combats"); pill.color = TopGold; Local(pill.rectTransform, 18, 18, 26, 26);
                TextMeshProUGUI n = Txt(pill.transform, f.sheep.ToString(), 14, UiKit.Ink, true); n.margin = Vector4.zero; UiKit.Stretch(n.rectTransform);
                TipOnText(lamb, "Les moutons de M", "Au prochain combat, un mouton prendra le premier coup à la place de chacun." + (f.sheep > 1 ? " Encore " + f.sheep + " combats." : " Encore un combat."));
            }
            if (f.chairs > 0)
            {
                // « La Chaîne Fantôme » : les chaises de la télé suivent encore la table
                x -= 58f;
                RectTransform seat = UiKit.Rect("Chaises", _myRelics); Place(seat, x + 29f, 32f, 44f, 50f);
                Local(Img(seat, "mini_chaine_chaise", "Chaise").rectTransform, -2f, 0f, 35f, 49f);
                Image pill = Img(seat, "pastille_compte", "Combats"); pill.color = TopGold; Local(pill.rectTransform, 16, 18, 26, 26);
                TextMeshProUGUI n = Txt(pill.transform, f.chairs.ToString(), 14, UiKit.Ink, true); n.margin = Vector4.zero; UiKit.Stretch(n.rectTransform);
                TipOnText(seat, "Les chaises de la télé", "Au début d'un combat, une chaise tombe sur chaque ange : " + f.chairHit + " dégâts." + (f.chairs > 1 ? " Encore " + f.chairs + " combats." : " Encore un combat."));
            }
            if (f.quiet > 0)
            {
                // « Pas Très Brillant » : au prochain combat, la table arrive sans bruit
                x -= 68f;
                RectTransform trike = UiKit.Rect("Tricycle", _myRelics); Place(trike, x + 34f, 32f, 60f, 50f);
                Local(Img(trike, "mini_tricycle_ico_tricycle", "Image").rectTransform, 0f, 0f, 58f, 47f);
                TipOnText(trike, "Le tricycle de l'hôtel", "Au prochain combat, les anges ne vous entendent pas arriver : ils passent leur premier tour.");
            }
            if (f.catLife)
            {
                // « La Boîte de Schrödinger » : la vie de chat, tant qu'elle n'a pas servi
                x -= 58f;
                RectTransform cat = UiKit.Rect("Neuf vies", _myRelics); Place(cat, x + 29f, 32f, 48f, 48f);
                Local(Img(cat, "etat_neuf_vies", "Image").rectTransform, 0f, 0f, 48f, 48f);
                TipOnText(cat, "Neuf vies", "Les cartes sont des chats : à cet étage, le premier héros qui tombe se relève avec " + Deck.Rules.Arcana.ArcanaCombat.CatLifeHp + " PV.");
            }
            x = CarnetIcon(_myRelics, f, x);
            _myRelicsLeft = x;
            return x;
        }

        private float _myRelicsLeft = 1740f;

        // ------------------------------------------------------------------ événement : la règle, gâcher

        /// <summary>« La règle » : un encadré sous le texte d'ambiance. Rend le y sous l'encadré.</summary>
        private float RuleBox(Transform parent, string rules, float y, string heading = "LA RÈGLE")
        {
            if (string.IsNullOrEmpty(rules)) return y;
            const float w = 780f, pad = 18f, most = 176f;
            string how = "", shout = heading == "LA RÈGLE" ? RuleShout(ref rules) : "";
            if (shout.Length > 0)
            {
                // « COUPEZ VOS MICROS » : à part, en rouge, au-dessus de la règle (CombatScreen.Silence.cs)
                ShoutBand(parent, shout, "micro_coupe", 1310f, y + 20f + 29f, w, 58f, 28f);
                DebugShout = shout;
                y += 72f;
            }
            if (heading == "LA RÈGLE") rules = RuleRows(rules, out how);
            TextMeshProUGUI body = Txt(parent, rules, 19, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.paragraphSpacing = 46f;
            float th = body.Measure(rules, w - pad * 2f - 4f, 0f).y;
            for (int size = 18; size >= 14 && th > most; size--) { body.fontSize = size; th = body.Measure(rules, w - pad * 2f - 4f, 0f).y; }
            th = Mathf.Min(th, most);
            float h = 14f + 26f + 4f + th + 24f;
            float top = y + 14f;
            Image ink = Img(parent, "__aucun", "La règle (bord)"); ink.sprite = null; ink.color = UiKit.Ink;
            PlaceTL(ink.rectTransform, 920, top, w, h);
            Image paper = Img(parent, "__aucun", "La règle"); paper.sprite = null; paper.color = UiKit.Hex(0xf1ead7);
            PlaceTL(paper.rectTransform, 922, top + 2f, w - 4f, h - 4f);
            Image stripe = Img(parent, "__aucun", "Liseré"); stripe.sprite = null; stripe.color = UiKit.Red;
            PlaceTL(stripe.rectTransform, 922, top + 2f, 6f, h - 4f);
            TextMeshProUGUI title = Txt(parent, heading, 19, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(title.rectTransform, 920 + pad + 4f, top + pad - 4f, w - pad * 2f, 28f);
            if (how.Length > 0)
            {
                TextMeshProUGUI ht = Txt(parent, how, 18, CountGrey, false, TextAlignmentOptions.MidlineRight);
                ht.fontStyle = FontStyles.Italic;
                PlaceTL(ht.rectTransform, 920 + pad + 4f, top + pad - 4f, w - pad * 2f - 4f, 28f);
            }
            body.transform.SetAsLastSibling();
            PlaceTL(body.rectTransform, 920 + pad + 4f, top + pad + 30f, w - pad * 2f - 4f, th + 4f);
            return top + h;
        }

        /// <summary>
        /// La règle d'un événement, une phrase par ligne avec sa puce (Loïc, 21 décembre : plus de texte « tout collé, tout serré »). Sa première
        /// phrase, quand elle dit seulement comment on vote (« En secret. », « À patte levée. », « Vote secret. »), sort dans how : elle s'écrit
        /// à droite du titre. Une règle d'une seule phrase reste telle quelle.
        /// </summary>
        public static string RuleRows(string rules, out string how)
        {
            how = "";
            List<string> parts = System.Text.RegularExpressions.Regex.Split(rules.Trim(), "(?<=[.!])\\s+(?=[A-ZÀÂÇÉÈÊÎÔŒ])").Where(p => p.Length > 0).ToList();
            if (parts.Count > 1 && (parts[0] == "En secret." || parts[0] == "À patte levée." || parts[0] == "Vote secret.")) { how = parts[0].TrimEnd('.').ToLowerInvariant(); parts.RemoveAt(0); }
            if (parts.Count < 2) return string.Join(" ", parts.Select(KeepTogether));
            return string.Join("\n", parts.Select(p => "<color=#c2412b>•</color><indent=22>" + KeepTogether(p) + "</indent>"));
        }

        /// <summary>Possédé seul : un petit bouton discret sous la grande carte. Personne d'autre ne le voit (canSpoil n'est vrai que chez lui).</summary>
        private void SpoilButton(Transform parent, F.EventV e, float cx = 590f, float cy = 978f, float w = 470f)
        {
            if (!e.canSpoil) return;
            bool on = e.spoil;
            Image b = Img(parent, "__aucun", "Gâcher");
            b.sprite = null;
            b.color = on ? new Color(0.45f, 0.12f, 0.10f, 1f) : new Color(0.20f, 0.17f, 0.25f, 1f);
            // un filet clair : sur un sol sombre, la bande ne se voyait pas (La Cène, 24 décembre)
            Outline rim = b.gameObject.AddComponent<Outline>();
            rim.effectColor = new Color(UiKit.Cream.r, UiKit.Cream.g, UiKit.Cream.b, 0.85f);
            rim.effectDistance = new Vector2(2f, -2f);
            Place(b.rectTransform, cx, cy, w, 38);
            // La Cène : une fois le pain empoisonné, le bouton le dit (et un clic le rend bon)
            string label = e.id == "cene" && on ? "Pain empoisonné. Clique pour le garder bon." : string.IsNullOrEmpty(e.spoilLabel) ? (Flow != null && Flow.eyesOn ? "Si on me désigne, je gâche" : "Si on me désigne, je gâche (1 Dîme)") : e.spoilLabel;
            TextMeshProUGUI t = Txt(b.rectTransform, label, 19, UiKit.Cream, false, TextAlignmentOptions.Center);
            UiKit.Stretch(t.rectTransform);
            t.fontStyle = FontStyles.Italic;
            TrimFit(t, 19f);
            t.margin = new Vector4(12f, 0f, 12f, 0f);   // aux Backrooms, la phrase sortait du bouton des deux côtés (24 décembre)
            MakeClickable(b, () => PlayFlow(FK.Spoil, on ? 0 : 1));
            DebugTarget("spoil", b);
            HoverLift.Add(b, b.rectTransform, new Vector2(0f, -3f));
        }

        // ------------------------------------------------------------------ le coffre (étape 2), l'insigne (étape 3) : CombatScreen.Treasure.cs

        /// <summary>Un trait d'encre droit (x, y : début à gauche, centré en hauteur), légèrement incliné.</summary>
        private void InkStroke(Transform parent, float x, float y, float w, float th, float angle)
        {
            Image s = Img(parent, "__aucun", "Trait"); s.sprite = null; s.color = UiKit.Ink;
            RectTransform rt = s.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(w, th);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.localEulerAngles = new Vector3(0, 0, -angle);
        }

        private float RelicX(int i, int n) => 960f + (i - (n - 1) * 0.5f) * Mathf.Min(380f, 1500f / Mathf.Max(1, n));

        /// <summary>Pour le test : y a-t-il un écran de relique ouvert (2 coffre, 3 insigne) ?</summary>
        public int DebugRelicStage => _v != null && _v.hasFlow && _v.flow != null && _v.flow.phase == (int)F.FlowPhase.Event && _v.flow.evt != null ? _v.flow.evt.stage : -1;
    }
}
