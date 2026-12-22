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
        /// puis, vers la gauche, mes reliques, le jeton « Pari tenu » et le carnet. Rend le bord gauche occupé.
        /// </summary>
        private float DrawMyRelics(PlayerView v)
        {
            F.FlowView f = v.flow;
            F.SeatV me = f.seats.FirstOrDefault(s => s.player == v.playerId);
            bool wager = v.phase == "Combat" && f.combat != null && f.combat.wager;
            var sb = new StringBuilder();
            sb.Append(wager ? "pari|" : "|");
            if (me != null) foreach (F.RelicV r in me.relics) sb.Append(r.id).Append(',');
            sb.Append(FioleSig(v));
            sb.Append('|').Append(f.clues).Append(f.fiches.Count);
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
            x = CarnetIcon(_myRelics, f, x);
            _myRelicsLeft = x;
            return x;
        }

        private float _myRelicsLeft = 1740f;

        /// <summary>Les reliques d'un autre joueur, en petites pastilles au bout de sa ligne.</summary>
        private void OtherRelics(F.SeatV s, float x0, float y)
        {
            if (s == null) return;
            for (int k = 0; k < s.relics.Count; k++) RelicIcon(_others, s.relics[k], x0 + k * 30f, y, 26f);
        }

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
            float th = body.GetPreferredValues(rules, w - pad * 2f - 4f, 0f).y;
            for (int size = 18; size >= 14 && th > most; size--) { body.fontSize = size; th = body.GetPreferredValues(rules, w - pad * 2f - 4f, 0f).y; }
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
            b.color = on ? new Color(0.45f, 0.12f, 0.10f, 0.92f) : new Color(0.114f, 0.102f, 0.137f, 0.55f);
            Place(b.rectTransform, cx, cy, w, 38);
            // La Cène : une fois le pain empoisonné, le bouton le dit (et un clic le rend bon)
            string label = e.id == "cene" && on ? "Pain empoisonné. Clique pour le garder bon." : string.IsNullOrEmpty(e.spoilLabel) ? (Flow != null && Flow.eyesOn ? "Si on me désigne, je gâche" : "Si on me désigne, je gâche (1 Dîme)") : e.spoilLabel;
            TextMeshProUGUI t = Txt(b.rectTransform, label, 17, UiKit.Cream, false, TextAlignmentOptions.Center);
            t.margin = Vector4.zero;
            UiKit.Stretch(t.rectTransform);
            t.fontStyle = FontStyles.Italic;
            MakeClickable(b, () => PlayFlow(FK.Spoil, on ? 0 : 1));
            DebugTarget("spoil", b);
            HoverLift.Add(b, b.rectTransform, new Vector2(0f, -3f));
        }

        // ------------------------------------------------------------------ le coffre (étape 2), l'insigne (étape 3)

        /// <summary>Une table de bois sombre au milieu de l'écran, où l'on pose les reliques.</summary>
        private void RelicTable(Transform parent, float top, float h)
        {
            // Une étagère claire dans le trait du jeu : rien qu'un trait d'encre irrégulier pour la planche, un second plus fin pour son épaisseur, deux consoles.
            float y = top + ShelfY;
            var rng = new System.Random(7);
            for (float x = 170f; x < 1750f; )
            {
                float len = 60f + (float)rng.NextDouble() * 90f;
                float th = 4f + (float)rng.NextDouble() * 2.5f;
                InkStroke(parent, x, y + ((float)rng.NextDouble() - 0.5f) * 3f, Mathf.Min(len + 4f, 1750f - x), th, ((float)rng.NextDouble() - 0.5f) * 0.8f);
                x += len;
            }
            for (float x = 190f; x < 1730f; )
            {
                float len = 80f + (float)rng.NextDouble() * 120f;
                InkStroke(parent, x, y + 16f + ((float)rng.NextDouble() - 0.5f) * 2f, Mathf.Min(len, 1730f - x), 2f, ((float)rng.NextDouble() - 0.5f) * 0.6f);
                x += len + 6f + (float)rng.NextDouble() * 18f;
            }
            foreach (float bx in new[] { 260f, 1660f })
            {
                InkStroke(parent, bx, y + 18f, 3f, 46f, 0f);
                InkStroke(parent, bx, y + 18f, 40f, 3f, -48f);
            }
        }

        private const float ShelfY = 142f;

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
            Place(hit.rectTransform, cx, cy + 135f, 330f, 450f);
            RectTransform icon = RelicIcon(group, r, cx, cy, size, false);
            // polir (21 décembre, « trop austère ») : posée sur son nuage, la relique se balance doucement, chacune à son rythme
            // (la rotation seulement : HoverLift garde la main sur la position)
            if (icon != null && ok)
            {
                float ph = Mathf.Abs((r.name ?? "").GetHashCode() % 997) * 0.01f;
                RectTransform ir = icon;
                _mapAnim.Add((now, st) => { if (ir != null) ir.localEulerAngles = new Vector3(0, 0, 2.2f * Mathf.Sin(now * 1.3f + ph)); });
            }
            Color ic = string.IsNullOrEmpty(r.classId) ? UiKit.Ink : ClassInk(r.classId);
            TextMeshProUGUI nm = Txt(group, Caps(r.name), 24, ic, true, TextAlignmentOptions.Center, 2);
            Place(nm.rectTransform, cx, cy + size * 0.5f + 120f, 330f, 34f); // sous le nuage (y 456 à 532) et sous « TON CHOIX »
            nm.enableAutoSizing = true; nm.fontSizeMin = 15; nm.fontSizeMax = 24;
            TextMeshProUGUI tx = Txt(group, BoldKeywords(r.text), 19, UiKit.Ink, false, TextAlignmentOptions.Top);
            tx.textWrappingMode = TextWrappingModes.Normal;
            PlaceTL(tx.rectTransform, cx - 155f, cy + size * 0.5f + 144f, 310f, 140f);
            tx.enableAutoSizing = true; tx.fontSizeMin = 13; tx.fontSizeMax = 19;
            TipOnCard(hit.rectTransform, r.text);
            // Deux ou trois hachures d'ombre sous la relique, sur la planche.
            for (int k = 0; k < 3; k++) InkStroke(parent, cx - 46f + k * 30f, tableTop + ShelfY + 24f, 26f, 2.5f, 35f);
            if (!string.IsNullOrEmpty(note))
            {
                // Hors du groupe grisé : la note reste bien lisible.
                TextMeshProUGUI nt = Txt(parent, note, 20, mine ? UiKit.Red : UiKit.Ink, true, TextAlignmentOptions.Center, 3);
                Place(nt.rectTransform, cx, tableTop + ShelfY + 74f, 330f, 28f);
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
            // le mur des reliques (Resources/Decors/mur_reliques) : une vraie planche sous l'étagère tracée, le coffre ouvert dans le coin
            bool wall = SceneBack(_phase, "mur_reliques"); // dans le livre, les reliques sont posées sur un nuage : plus de planche
            if (wall) RelicWallToys();
            TextMeshProUGUI t = Txt(_phase, Caps(string.IsNullOrEmpty(e.title) ? "Le coffre" : e.title), 50, UiKit.Red, true, TextAlignmentOptions.Center, 6);
            Place(t.rectTransform, 960, 150, 860, 70);
            t.enableAutoSizing = true; t.fontSizeMin = 30; t.fontSizeMax = 50;
            Gothic(t, string.IsNullOrEmpty(e.title) ? "Le coffre" : e.title);
            TextMeshProUGUI sub = Txt(_phase, "Le coffre est ouvert. Dis quelle relique tu veux. Si deux joueurs veulent la même, le sort décide.", 24, UiKit.Ink, false, TextAlignmentOptions.Center);
            Place(sub.rectTransform, 960, 212, 872, 36); // entre x 524 et 1396 : à gauche, la colonne des PV et ses reliques
            sub.enableAutoSizing = true; sub.fontSizeMin = 15; sub.fontSizeMax = 24;
            float tableTop = 330f;
            if (!wall) RelicTable(_phase, tableTop, 150f);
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
            Place(ct.rectTransform, 960, 988, 1200, 30);
        }

        /// <summary>L'insigne : un seul joueur choisit parmi trois ; les autres regardent.</summary>
        private void DrawInsigniaV2(PlayerView v, F.FlowView f, F.EventV e)
        {
            bool wall = SceneBack(_phase, "mur_reliques"); // dans le livre, les reliques sont posées sur un nuage : plus de planche
            if (wall) RelicWallToys();
            int me = v.playerId;
            bool chooser = e.relicFor == me;
            TextMeshProUGUI t = Txt(_phase, Caps(string.IsNullOrEmpty(e.title) ? "L'insigne" : e.title), 50, UiKit.Red, true, TextAlignmentOptions.Center, 6);
            Place(t.rectTransform, 960, 150, 860, 70);
            t.enableAutoSizing = true; t.fontSizeMin = 30; t.fontSizeMax = 50;
            Gothic(t, string.IsNullOrEmpty(e.title) ? "L'insigne" : e.title);
            string line = chooser ? "Choisis ton insigne." : SeatName(e.relicFor) + " choisit son insigne.";
            TextMeshProUGUI sub = Txt(_phase, line, 26, UiKit.Ink, false, TextAlignmentOptions.Center);
            Place(sub.rectTransform, 960, 212, 872, 36);
            sub.enableAutoSizing = true; sub.fontSizeMin = 15; sub.fontSizeMax = 26;
            if (e.relicFor >= 0)
            {
                string cls = ClassOf(f, e.relicFor);
                Image sign = Img(_phase, "signe_" + cls, "Qui choisit");
                Place(sign.rectTransform, 960, 282, 44, 44); // détaché du bas de l'avis (y 246 avec son ombre)
            }
            float tableTop = 330f;
            if (!wall) RelicTable(_phase, tableTop, 150f);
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
