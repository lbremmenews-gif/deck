using System;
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
    /// Les indices à l'écran : épreuves (tronc, corde, question, les deux envoyés), Veillée, registre du matin, carnet,
    /// dépositions au tribunal. Papier clair, les cartes des héros en rang, des billets un peu de travers à la place des boutons,
    /// des jetons ronds ; jamais de panneau plein. Repères : Docs/maquette-vfx/README.md, « Les indices à l'écran » ;
    /// maquettes ArtDirection/indices/.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private static readonly Color TicketPaper = UiKit.Hex(0xf4efe0), TicketDark = UiKit.Hex(0x2b2833), PainGold = UiKit.Hex(0xf2dfa6),
            AshGrey = UiKit.Hex(0xd6d3cd), WoodBrown = UiKit.Hex(0x8a5a2b), NightWash = UiKit.Hex(0x9fb4d0);

        private readonly List<int> _cluePick = new List<int>();   // Veillée et fiche écrite : les deux joueurs cliqués
        private int _writeKind = -1;                               // dépositions : -1 rien, 0 Pesée, 1 Flair (fiche écrite de ma main)
        private bool _writing;
        private string _clueKey = "";

        /// <summary>Pour le test : le dernier écran d'indices dessiné.</summary>
        public string DebugClueScreen = "";
        public void DebugOpenCarnet() => OpenBoard();
        public int DebugCluePicks => _cluePick.Count;
        public bool DebugCluePicked(int player) => _cluePick.Contains(player);

        /// <summary>L'écran d'indices en cours a son décor de chambre (Resources/Decors/chambre_*) : les cartes y entrent en marchant.</summary>
        private bool _clueRoom;

        private static readonly float[] RowX = { 330f, 580f, 830f, 1080f };
        private const float RowY = 470f, RowW = 176f, RowH = 275f;

        private float RowXOf(int i, int n) => n <= 4 ? RowX[i] + (4 - n) * 125f : 330f + i * (750f / Mathf.Max(1, n - 1));

        private string ClueName(F.FlowView f, int player, int me)
        {
            if (player == me) return "Toi";
            F.SeatV s = f.seats.FirstOrDefault(x => x.player == player);
            return s == null ? "J" + (player + 1) : s.name;
        }

        /// <summary>Remet à zéro les choix en cours quand l'écran change (nouvelle épreuve, nouvelle nuit, autre étape).</summary>
        private void ClueReset(string key)
        {
            if (key == _clueKey) return;
            _clueKey = key;
            _cluePick.Clear();
            _writeKind = -1;
            _writing = false;
        }

        // ------------------------------------------------------------------ morceaux de papier

        private TextMeshProUGUI ClueTitle(Transform parent, string title, string text, string corner, string cornerSub, float bodyH = 86f)
        {
            TextMeshProUGUI b = null;
            TextMeshProUGUI t = Txt(parent, title, 56, UiKit.Ink, true, TextAlignmentOptions.Center, 1);
            // Titre et phrase tiennent entre x 524 et 1396 : à gauche, la colonne des PV et ses reliques vont jusqu'à x 490 (retour du PC, 10 décembre)
            Place(t.rectTransform, 960, 122, 860, 72);
            t.enableAutoSizing = true; t.fontSizeMin = 32; t.fontSizeMax = 56;
            Gothic(t, title);
            if (!string.IsNullOrEmpty(text))
            {
                b = Txt(parent, text, 24, UiKit.Ink, false, TextAlignmentOptions.Top);
                b.fontStyle = FontStyles.Italic;
                b.textWrappingMode = TextWrappingModes.Normal;
                b.enableAutoSizing = true; b.fontSizeMin = 14; b.fontSizeMax = 24;
                PlaceTL(b.rectTransform, 524, 162, 872, bodyH); // jusqu'à y 248 (86 de haut) : l'avis du Conseil finit à y 252, ses étapes s'écrivent dessous
            }
            if (!string.IsNullOrEmpty(corner))
            {
                // chez le possédé, le bouton ONGLET SOMBRE occupe le coin (x 1708 à 1904, y 82 à 126) : le coin s'écrit dessous
                // (« Conseil n° 2 » était caché derrière, « Micros ouverts » touchait son bas : capture du 12 décembre)
                F.FlowView fv = Flow;
                float cy = fv != null && fv.secret != null && fv.secret.active ? 138f : 84f;
                TextMeshProUGUI c = Txt(parent, corner, 24, UiKit.Ink, true, TextAlignmentOptions.TopRight);
                PlaceTL(c.rectTransform, 1500, cy, 380, 34);
                TextMeshProUGUI s = Txt(parent, cornerSub, 20, CountGrey, false, TextAlignmentOptions.TopRight);
                s.fontStyle = FontStyles.Italic;
                PlaceTL(s.rectTransform, 1500, cy + 34f, 380, 30);
            }
            return b;
        }

        /// <summary>Un billet de papier un peu de travers : titre, texte, petite ligne ; sombre pour le possédé.</summary>
        private RectTransform Ticket(Transform parent, string title, string text, string sub, float cx, float cy, float w, float h, float tilt,
                                     Action click, bool dim = false, bool dark = false, bool chosen = false)
        {
            RectTransform holder = UiKit.Rect("Billet " + title, parent);
            Place(holder, cx, cy, w, h);
            holder.localEulerAngles = new Vector3(0, 0, -tilt);
            Image shade = Img(holder, "__aucun", "Ombre"); shade.sprite = null;
            shade.color = new Color(0.114f, 0.102f, 0.137f, 0.18f);
            Local(shade.rectTransform, 6, 7, w, h);
            // 20 décembre (polir) : un billet de papier dessiné, bords tremblés à l'encre (Resources/Ui/billet_papier, neuf tranches,
            // Docs/maquette-vfx/finitions.js) ; le billet sombre du possédé et l'absence de dessin gardent l'ancien rectangle à bords nets
            Sprite paper = dark || _art == null ? null : _art.Ui("billet_papier");
            Image bg = Img(holder, "__aucun", "Papier"); bg.sprite = null;
            if (paper != null)
            {
                shade.enabled = false;   // l'ombre est dans le dessin
                bg.sprite = paper; bg.type = Image.Type.Sliced;
                bg.color = chosen ? UiKit.Hex(0xf6e3a8) : Color.white;
                Local(bg.rectTransform, 0, 0, w + 16f, h + 18f);   // la marge transparente du dessin (ombre) dépasse un peu
            }
            else
            {
                bg.color = dark ? TicketDark : chosen ? UiKit.Hex(0xf2dfa6) : TicketPaper;
                Local(bg.rectTransform, 0, 0, w, h);
                Color edge = dark ? UiKit.Hex(0x6b3fa0) : UiKit.Ink;
                void Edge(float x, float y, float ew, float eh) { Image e = Img(holder, "__aucun", "Bord"); e.sprite = null; e.color = edge; Local(e.rectTransform, x, y, ew, eh); }
                Edge(0, -h * 0.5f, w, 3f); Edge(0, h * 0.5f, w, 3f); Edge(-w * 0.5f, 0, 3f, h); Edge(w * 0.5f, 0, 3f, h);
            }
            Color ink = dark ? UiKit.Cream : UiKit.Ink;
            float y = -h * 0.5f + 14f;
            TextMeshProUGUI tt = Txt(holder, title, 28, ink, true, TextAlignmentOptions.TopLeft);
            tt.enableAutoSizing = true; tt.fontSizeMin = 16; tt.fontSizeMax = 28;
            float titleH = string.IsNullOrEmpty(text) && string.IsNullOrEmpty(sub) ? h - 28f : 38f;
            Local(tt.rectTransform, 0, y + titleH * 0.5f, w - 44f, titleH);
            if (string.IsNullOrEmpty(text) && string.IsNullOrEmpty(sub)) tt.alignment = TextAlignmentOptions.Center;
            y += titleH + 2f;
            float subH = string.IsNullOrEmpty(sub) ? 0f : 26f;
            if (!string.IsNullOrEmpty(text))
            {
                float th = h * 0.5f - 10f - subH - y;
                TextMeshProUGUI bt = Txt(holder, text, 20, ink, false, TextAlignmentOptions.TopLeft);
                bt.textWrappingMode = TextWrappingModes.Normal;
                bt.enableAutoSizing = true; bt.fontSizeMin = 13; bt.fontSizeMax = 20;
                Local(bt.rectTransform, 0, y + th * 0.5f, w - 44f, th);
            }
            if (!string.IsNullOrEmpty(sub))
            {
                TextMeshProUGUI st = Txt(holder, sub, 17, dark ? UiKit.Hex(0xc9b8e6) : CountGrey, false, TextAlignmentOptions.BottomLeft);
                st.fontStyle = FontStyles.Italic;
                Local(st.rectTransform, 0, h * 0.5f - 10f - subH * 0.5f, w - 44f, subH);
            }
            if (dim)
            {
                var cg = holder.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0.42f; cg.blocksRaycasts = false;
            }
            else if (click != null)
            {
                PressClick(bg, click);
                HoverLift.Add(bg, holder, new Vector2(0f, -8f));
            }
            return holder;
        }

        /// <summary>Un clic qui part dès l'appui : l'écran des indices se redessine quand un autre joueur agit, un clic « au relâché » se perdrait.</summary>
        private static void PressClick(Image im, Action a)
        {
            im.raycastTarget = true;
            var tr = im.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var e = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown };
            e.callback.AddListener(d => { if (((UnityEngine.EventSystems.PointerEventData)d).button != UnityEngine.EventSystems.PointerEventData.InputButton.Left) return; Sfx.Varied("clic", 0.6f, 0.05f); a(); });
            tr.triggers.Add(e);
        }

        /// <summary>Un cercle d'encre (ellipse) fait de petits traits, comme tracé à la main.</summary>
        private void InkEllipse(Transform parent, float cx, float cy, float rx, float ry, float th = 5f)
        {
            const int n = 36;
            for (int i = 0; i < n; i++)
            {
                float a0 = i / (float)n * Mathf.PI * 2f, a1 = (i + 1.15f) / n * Mathf.PI * 2f;
                Vector2 p0 = new Vector2(cx + Mathf.Cos(a0) * rx, cy + Mathf.Sin(a0) * ry);
                Vector2 p1 = new Vector2(cx + Mathf.Cos(a1) * rx, cy + Mathf.Sin(a1) * ry);
                Vector2 d = p1 - p0;
                InkStroke(parent, p0.x, p0.y, d.magnitude, th, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
        }

        /// <summary>Une ligne d'encre qui passe par des points (corde, accolade).</summary>
        private void InkPath(Transform parent, IList<Vector2> pts, float th = 4f)
        {
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector2 d = pts[i + 1] - pts[i];
                InkStroke(parent, pts[i].x, pts[i].y, d.magnitude + 1f, th, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
        }

        /// <summary>Une courbe qui pend sous deux cartes (la corde des deux envoyés).</summary>
        private void HangingRope(Transform parent, float x0, float x1, float y, float sag)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= 20; i++) { float t = i / 20f; pts.Add(new Vector2(Mathf.Lerp(x0, x1, t), y + sag * 4f * t * (1f - t))); }
            InkPath(parent, pts, 4f);
        }

        /// <summary>Un jeton rond : 1 pain, 0 cendre, -1 face cachée (« ? »).</summary>
        private RectTransform Token(Transform parent, int kind, float cx, float cy, float d, Action click = null, bool dim = false)
        {
            RectTransform holder = UiKit.Rect("Jeton", parent);
            Place(holder, cx, cy, d, d);
            Image ring = Img(holder, "pastille_nombre", "Bord");
            ring.color = UiKit.Ink;
            if (ring.sprite == null) ring.sprite = _art != null ? _art.Ui("pastille_nombre") : null;
            Local(ring.rectTransform, 0, 0, d, d);
            Image face = Img(holder, "pastille_nombre", "Face");
            face.color = kind == 1 ? PainGold : kind == 0 ? AshGrey : TicketPaper;
            Local(face.rectTransform, 0, 0, d - 10f, d - 10f);
            if (kind == 1)
            {
                Image loaf = Img(holder, "pastille_nombre", "Pain"); loaf.color = UiKit.Hex(0xd9953a);
                Local(loaf.rectTransform, 0, 0, d * 0.6f, d * 0.36f);
                for (int i = -1; i <= 1; i++) InkStrokeLocal(holder, i * d * 0.12f, 0f, d * 0.12f, 3f, 60f);
            }
            else if (kind == 0)
            {
                TextMeshProUGUI a = Txt(holder, "▲", d * 0.5f, UiKit.Hex(0x55525a), true);
                Local(a.rectTransform, 0, d * 0.04f, d, d * 0.6f);
                for (int i = 0; i < 3; i++) { Image s = Img(holder, "pastille_nombre", "Suie"); s.color = UiKit.Hex(0x55525a); Local(s.rectTransform, (i - 1) * d * 0.14f, -d * 0.3f + (i % 2) * 6f, 9f, 9f); }
            }
            else
            {
                TextMeshProUGUI q = Txt(holder, "?", d * 0.5f, UiKit.Ink, true);
                Local(q.rectTransform, 0, 0, d, d);
            }
            if (dim) { var cg = holder.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.4f; cg.blocksRaycasts = false; }
            else if (click != null) { PressClick(face, click); HoverLift.Add(face, holder, new Vector2(0f, -6f)); }
            return holder;
        }

        private void InkStrokeLocal(RectTransform holder, float x, float y, float w, float th, float angle)
        {
            Image s = Img(holder, "__aucun", "Trait"); s.sprite = null; s.color = UiKit.Ink;
            Local(s.rectTransform, x, y, w, th);
            s.rectTransform.localEulerAngles = new Vector3(0, 0, -angle);
        }

        /// <summary>Un petit numéro dans un cercle (1, 2) au coin d'une carte choisie.</summary>
        private void NumberBadge(Transform parent, int n, float cx, float cy)
        {
            Image o = Img(parent, "pastille_nombre", "Numéro"); o.color = UiKit.Ink; Place(o.rectTransform, cx, cy, 52, 52);
            Image i = Img(parent, "pastille_nombre", "Numéro (fond)"); i.color = TicketPaper; Place(i.rectTransform, cx, cy, 44, 44);
            TextMeshProUGUI t = Txt(parent, n.ToString(), 28, UiKit.Ink, true); Place(t.rectTransform, cx, cy + 1, 44, 44);
        }

        /// <summary>Une étiquette « envoyé » au-dessus d'une carte.</summary>
        private void CardTag(Transform parent, string word, float cx, float cy)
        {
            Ticket(parent, word, "", "", cx, cy, 150, 46, -1.5f, null);
        }

        /// <summary>
        /// Les cartes des héros en rang au milieu, avec leur nom dessous ; clic sur une carte si pick n'est pas nul.
        /// circled : les joueurs entourés d'encre ; numbered : avec un numéro 1, 2.
        /// </summary>
        /// <summary>
        /// La rangée des cartes des joueurs. walk : le nom du lieu (il commence par le nom de la phase) ; dans une chambre (_clueRoom),
        /// les cartes y entrent en marchant la première fois que l'écran se dessine, et le nom de chacune n'apparaît qu'à son arrivée.
        /// </summary>
        private void HeroRow(Transform parent, F.FlowView f, int me, Action<int> pick, IList<int> circled, bool numbered, Func<int, bool> allowed = null, string walk = null)
        {
            int n = f.seats.Count;
            float walkAt = _clueRoom && walk != null ? ArrivedAt(walk) : -1f;
            for (int i = 0; i < n; i++)
            {
                F.SeatV s = f.seats[i];
                float cx = RowXOf(i, n);
                float tilt = i % 2 == 0 ? -0.6f : 0.7f;
                RectTransform card = BigCard(parent, FlipNamed(s.classId), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, cx, RowY, RowW, RowH, tilt);
                card.name = "Carte de " + s.name;
                // ce qui attend la carte : son nom, « (toi) », ses épingles
                Transform row = parent;
                RectTransform late = null;
                if (walkAt >= 0f)
                {
                    late = UiKit.Rect("Nom de " + s.name, parent);
                    UiKit.Stretch(late);
                    parent = late;
                }
                TextMeshProUGUI nm = Txt(parent, ClueName(f, s.player, me), 28, UiKit.Ink, true, TextAlignmentOptions.Center);
                Place(nm.rectTransform, cx, RowY + RowH * 0.5f + 40f, 240, 40);
                nm.enableAutoSizing = true; nm.fontSizeMin = 16; nm.fontSizeMax = 28;
                if (s.player == me)
                {
                    TextMeshProUGUI toi = Txt(parent, "(toi)", 18, CountGrey, false, TextAlignmentOptions.Center);
                    toi.fontStyle = FontStyles.Italic;
                    Place(toi.rectTransform, cx, RowY + RowH * 0.5f + 70f, 200, 26);
                }
                parent = row;
                int k = circled == null ? -1 : circled.IndexOf(s.player);
                if (k >= 0)
                {
                    InkEllipse(parent, cx, RowY, RowW * 0.68f, RowH * 0.6f, 5f);
                    if (numbered) NumberBadge(parent, k + 1, cx + RowW * 0.55f, RowY - RowH * 0.55f);
                }
                if (pick != null && (allowed == null || allowed(s.player)))
                {
                    int pl = s.player;
                    Image hit = Img(parent, "__aucun", "Clic carte " + s.name); hit.sprite = null; hit.color = new Color(1, 1, 1, 0.004f); hit.canvasRenderer.cullTransparentMesh = false;
                    Place(hit.rectTransform, cx, RowY, RowW + 20f, RowH + 20f);
                    PressClick(hit, () => pick(pl));
                    HoverLift.Add(hit, card, new Vector2(0f, -10f));
                    if (walkAt >= 0f) WalkIn(card, cx, RowY, RowW, RowH, walkAt + (n - 1 - i) * 0.14f, late, null, -tilt, 860f, hit);
                }
                else if (walkAt >= 0f) WalkIn(card, cx, RowY, RowW, RowH, walkAt + (n - 1 - i) * 0.14f, late, null, -tilt, 860f);
                PinnableCard(late != null ? late : parent, f, me, s.player, cx, RowY, RowW, RowH, parent.GetComponentsInChildren<Image>().LastOrDefault(im => im.name == "Clic carte " + s.name));
                if (late != null) late.SetAsLastSibling();
            }
        }

        private float RowCenterOf(F.FlowView f, int player)
        {
            int i = f.seats.FindIndex(s => s.player == player);
            return i < 0 ? 960f : RowXOf(i, f.seats.Count);
        }

        /// <summary>
        /// « On attend Hiro et le Rat… » : qui n'a pas encore fini, par son nom (21 décembre : « En attente des autres » ne disait pas si la
        /// partie était bloquée ou si quelqu'un lisait encore). Tous les trois, ou personne de connu : la phrase d'avant.
        /// </summary>
        private string WaitFor(F.FlowView f)
        {
            int me = _v != null ? _v.playerId : -1;
            List<string> late = f.seats.Where(s => !s.ready && s.player != me).Select(s => ClueName(f, s.player, me))
                .Select(n => n.StartsWith("Le ") ? "le " + n.Substring(3) : n).ToList();
            DebugWaitFor = late.Count == 0 || late.Count > 2 ? "En attente des autres…" : "On attend " + JoinEt(late) + "…";
            return DebugWaitFor;
        }
        /// <summary>Tests : la dernière phrase d'attente écrite.</summary>
        public string DebugWaitFor = "";

        private TextMeshProUGUI WaitLine(Transform parent, string text, float y, float x = 960f, float w = 1100f)
        {
            TextMeshProUGUI t = Txt(parent, text, 24, CountGrey, false, TextAlignmentOptions.Center);
            t.fontStyle = FontStyles.Italic;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.enableAutoSizing = true; t.fontSizeMin = 17; t.fontSizeMax = 24; // une ligne longue se resserre au lieu de passer à la ligne
            Place(t.rectTransform, x, y, w, 60);
            WaitDots.On(t, _art != null ? _art.Ui("sablier") : null);   // « … » qui s'écrit et un sablier qui se retourne
            return t;
        }

        private static string Plural(int n, string word) => n + " " + word + (n > 1 ? "s" : "");

        // ------------------------------------------------------------------ épreuve

        private void DrawTrialV2(PlayerView v, F.FlowView f)
        {
            int me = v.playerId;
            F.TrialV t = f.trial;
            ClueReset("epreuve|" + t.id + "|" + t.stage);
            DebugClueScreen = "epreuve:" + t.id + ":" + t.stage;
            PaperBack(_phase);
            _clueRoom = SceneBack(_phase, "chambre_epreuve");
            if (_clueRoom) TrialToys();
            ClueTitle(_phase, t.title, t.text, "Micros ouverts", "Épreuve");
            bool done = t.myPick != -2;
            int actors = t.stage == 1 && t.roped.Count > 0 ? t.roped.Count : f.playerCount;
            string count = t.votedCount + " / " + actors + " ont joué";
            bool sac = t.id == "garde_manger" || t.id == "consigne" || t.id == "etabli";
            switch (t.id)
            {
                case "tronc":
                {
                    HeroRow(_phase, f, me, null, null, false, null, "Trial");
                    // Le tronc, à droite : un billot de bois et sa fente.
                    RectTransform tr = UiKit.Rect("Tronc", _phase);
                    Place(tr, 1600, 470, 240, 300);
                    Image wood = Img(tr, "__aucun", "Bois"); wood.sprite = null; wood.color = WoodBrown; Local(wood.rectTransform, 0, 0, 240, 300);
                    Image top = Img(tr, "pastille_nombre", "Dessus"); top.color = UiKit.Hex(0xc28a52); Local(top.rectTransform, 0, -150, 240, 70);
                    Image slot = Img(tr, "__aucun", "Fente"); slot.sprite = null; slot.color = UiKit.Ink; Local(slot.rectTransform, 0, -150, 110, 12);
                    for (int i = 0; i < 4; i++) InkStrokeLocal(tr, -80f + i * 52f, 30f + (i % 2) * 40f, 120f, 3f, 88f);
                    TextMeshProUGUI w = Txt(_phase, "Tu verras la patte de " + ClueName(f, t.witnessOf, me) + ".", 21, CountGrey, false, TextAlignmentOptions.Center);
                    w.fontStyle = FontStyles.Italic;
                    Place(w.rectTransform, 1600, 660, 420, 30);
                    if (!done)
                    {
                        TextMeshProUGUI q = Txt(_phase, "Combien de pains glisses-tu dans le tronc ?", 28, UiKit.Ink, true, TextAlignmentOptions.Center);
                        Place(q.rectTransform, 960, 760, 1100, 40);
                        int n = t.options.Count;
                        for (int i = 0; i < n; i++)
                        {
                            F.OptionV o = t.options[i];
                            float cx = 960f + (i - (n - 1) * 0.5f) * 170f;
                            int a = o.index;
                            Token(_phase, o.index == 0 ? -1 : 1, cx, 860, 104, () => PlayFlow(FK.TrialAct, a), !o.allowed);
                            TextMeshProUGUI l = Txt(_phase, o.label + (string.IsNullOrEmpty(o.text) ? "" : "\n<size=16><i>" + o.text + "</i></size>"), 20, UiKit.Ink, true, TextAlignmentOptions.Top);
                            Place(l.rectTransform, cx, 948, 160, 60);
                        }
                    }
                    else WaitLine(_phase, (t.myPick == 0 ? "Tu n'as rien glissé." : "Tu as glissé " + Plural(t.myPick, "pain") + ".") + "  " + count, 820);
                    break;
                }
                case "corde":
                default:
                    if (t.id == "question" || (!sac && t.id != "corde"))
                    {
                        HeroRow(_phase, f, me, done ? (Action<int>)null : (p => PlayFlow(FK.TrialAct, p)), done ? new List<int> { t.myPick } : null, false, null, "Trial");
                        WaitLine(_phase, done ? "Ta réponse est donnée. " + count : "Ta réponse : clique sur une carte.", 800);
                        break;
                    }
                    if (t.stage == 0)
                    {
                        HeroRow(_phase, f, me, done ? (Action<int>)null : (p => PlayFlow(FK.TrialAct, p)), done ? new List<int> { t.myPick } : null, false, null, "Trial");
                        WaitLine(_phase, done ? "Tu as désigné " + ClueName(f, t.myPick, me) + ". " + count : (sac ? "Qui envoies-tu à la cave ? Clique sur une carte." : "Qui encordes-tu ? Clique sur une carte."), 800);
                        break;
                    }
                    DrawTrialRoped(f, t, me, sac, done, count);
                    break;
            }
        }

        /// <summary>Corde et deux envoyés, étape 1 : les deux désignés reliés d'un trait ; leurs billets ou leurs jetons.</summary>
        private void DrawTrialRoped(F.FlowView f, F.TrialV t, int me, bool sac, bool done, string count)
        {
            HeroRow(_phase, f, me, null, t.roped, false, null, "Trial");
            foreach (int p in t.roped) CardTag(_phase, sac ? "envoyé" : "encordé", RowCenterOf(f, p), RowY - RowH * 0.5f - 50f);
            float rx0 = t.roped.Count > 0 ? RowCenterOf(f, t.roped[0]) : 330f, rx1 = t.roped.Count > 1 ? RowCenterOf(f, t.roped[1]) : rx0;
            float ropeY = RowY + RowH * 0.5f + 92f;
            HangingRope(_phase, rx0, rx1, ropeY, 44f);
            float mid = (rx0 + rx1) * 0.5f;
            bool mineRoped = t.roped.Contains(me);
            int othersDone = t.votedCount - (mineRoped && done ? 1 : 0);
            List<string> names = t.roped.Select(p => ClueName(f, p, me)).ToList();
            string pair = names.Count == 2 ? names[0] + " et " + names[1] : string.Join(", ", names);
            if (sac)
            {
                // Les jetons déjà posés, face cachée, sous la corde.
                for (int k = 0; k < Mathf.Max(0, othersDone) + (mineRoped && done ? 1 : 0); k++)
                    Token(_phase, -1, mid + (k - 0.5f * ((othersDone + (done ? 1 : 0)) - 1)) * 110f, ropeY + 110f, 96);
                if (mineRoped && !done && t.tiles.Count == 2)
                {
                    TextMeshProUGUI q = Txt(_phase, "Tes deux jetons. Lequel remontes-tu ?", 30, UiKit.Ink, true, TextAlignmentOptions.Center);
                    Place(q.rectTransform, 1560, 300, 640, 44);
                    q.enableAutoSizing = true; q.fontSizeMin = 18; q.fontSizeMax = 30;
                    for (int i = 0; i < 2; i++)
                    {
                        int a = i;
                        float cx = 1420f + i * 290f;
                        Token(_phase, t.tiles[i], cx, 500, 230, () => PlayFlow(FK.TrialAct, a));
                        F.OptionV o = i < t.options.Count ? t.options[i] : null;
                        TextMeshProUGUI l = Txt(_phase, (o != null ? o.label : t.tiles[i] == 1 ? "Pain" : "Cendre"), 30, UiKit.Ink, true, TextAlignmentOptions.Center);
                        Place(l.rectTransform, cx, 655, 270, 40);
                        if (o != null && !string.IsNullOrEmpty(o.text))
                        {
                            TextMeshProUGUI d = Txt(_phase, o.text, 19, UiKit.Ink, false, TextAlignmentOptions.Top);
                            d.textWrappingMode = TextWrappingModes.Normal;
                            Place(d.rectTransform, cx, 720, 270, 90);
                        }
                    }
                    WaitLine(_phase, "Les autres regardent. Ils ne sauront pas ce que tu avais en main.", 800, 1560, 700);
                }
                else WaitLine(_phase, mineRoped ? "Ton jeton est posé. " + count : pair + " descendent. " + count, ropeY + 190f, mid, 760);
                return;
            }
            if (mineRoped && !done)
            {
                for (int i = 0; i < t.options.Count; i++)
                {
                    F.OptionV o = t.options[i];
                    int a = o.index;
                    Ticket(_phase, o.label, o.text, "", 700f + i * 520f, 900f, 460f, 140f, i == 0 ? -1.2f : 1.4f, () => PlayFlow(FK.TrialAct, a), !o.allowed);
                }
            }
            else WaitLine(_phase, mineRoped ? "Ton choix est fait. " + count : pair + " choisissent. " + count, ropeY + 120f);
        }

        // ------------------------------------------------------------------ Veillée

        private void DrawVigilV2(PlayerView v, F.FlowView f)
        {
            int me = v.playerId;
            F.VigilV g = f.vigil;
            ClueReset("veillee|" + f.night);
            DebugClueScreen = "veillee";
            PaperBack(_phase);
            Image wash = Img(_phase, "__aucun", "Lavis bleu"); wash.sprite = null; wash.color = new Color(NightWash.r, NightWash.g, NightWash.b, 0.16f);
            PlaceTL(wash.rectTransform, -60, -60, StageW + 120, StageH + 120);
            // La chambre : la lune se pose dans la nuit de la fenêtre (entre l'avis du titre et l'onglet sombre du possédé), mangée par un disque de nuit.
            _clueRoom = SceneBack(_phase, "chambre_veillee");
            if (_clueRoom) VigilToys();
            float mx = _clueRoom ? 1601f : 1760f, my = _clueRoom ? 158f : 168f;
            // La lune : un disque crème mangé par un disque de papier.
            Image moon = Img(_phase, "pastille_nombre", "Lune"); moon.color = UiKit.Ink; Place(moon.rectTransform, mx, my, 128, 128);
            Image moonIn = Img(_phase, "pastille_nombre", "Lune (clair)"); moonIn.color = UiKit.Hex(0xf6ecbf); Place(moonIn.rectTransform, mx, my, 118, 118);
            Image bite = Img(_phase, "pastille_nombre", "Lune (ombre)"); bite.color = UiKit.Hex(_clueRoom ? 0x1d1a23 : 0xcdd3dc); Place(bite.rectTransform, mx + 30f, my - 18f, 100, 100);
            GuideDouble(ClueTitle(_phase, "La Veillée", "Tout le monde dort. La Taupe répond à voix basse, à toi seul.", "", "")); // la bulle de Salem le redit
            // la consigne en rouge, comme dans les Backrooms (Loïc, 22 décembre : « bien voyant »)
            TextMeshProUGUI night = Txt(_phase, "Nuit " + (f.night + 1), 24, CountGrey, true, TextAlignmentOptions.MidlineRight);
            Place(night.rectTransform, 740, 236, 160, 34);
            ShoutBand(_phase, "MICROS COUPÉS", "micro_coupe", 1010, 236, 350, 46, 22);

            bool asleep = g.ready;
            Action<int> pick = asleep ? (Action<int>)null : (p =>
            {
                if (_cluePick.Contains(p)) _cluePick.Remove(p);
                else { if (_cluePick.Count >= 2) _cluePick.RemoveAt(0); _cluePick.Add(p); }
                RedrawFlow();
            });
            HeroRow(_phase, f, me, pick, _cluePick, true, null, "Vigil");

            // Une piste de plus (gratuite) : je choisis un combat parmi les procès-verbaux, petites feuilles « n° 2 », « n° 3 »…
            if (!asleep)
            {
                bool noFight = f.reports.Count == 0;
                bool spent = g.peseesLeft <= 0;
                string sub = noFight ? "pas encore de combat gagné" : spent ? "déjà demandée cette nuit" : "gratuite · choisis le combat ci-dessous";
                Ticket(_phase, "Une piste de plus", "La Taupe te glisse une chose vraie sur un combat : où le possédé n'était pas.", sub, 560, 830, 560, 150, 0.8f, null, noFight || spent);
                var shown = f.reports.Skip(Mathf.Max(0, f.reports.Count - 7)).ToList();
                for (int i = 0; i < shown.Count; i++)
                {
                    int num = shown[i].number;
                    ReportSheet(_phase, num, 330f + i * 78f, 966f, 64f, 78f, ((i * 37) % 5 - 2) * 1.4f, () => { _cluePick.Clear(); PlayFlow(FK.VigilAsk, 0, num); }, spent);
                }
            }
            // Le Flair (coûte un bon) : deux cartes cliquées.
            if (!asleep && _cluePick.Count == 2)
            {
                float x0 = RowCenterOf(f, _cluePick[0]), x1 = RowCenterOf(f, _cluePick[1]);
                float by = RowY + RowH * 0.5f + 92f;
                InkPath(_phase, new[] { new Vector2(Mathf.Min(x0, x1), by - 26f), new Vector2(Mathf.Min(x0, x1) + 8f, by), new Vector2(Mathf.Max(x0, x1) - 8f, by), new Vector2(Mathf.Max(x0, x1), by - 26f) });
                string a = ClueName(f, _cluePick[0], me), b = ClueName(f, _cluePick[1], me);
                TextMeshProUGUI q = Txt(_phase, a + " et " + b + " : le possédé est-il l'un de ces deux-là ?", 26, UiKit.Ink, false, TextAlignmentOptions.Center);
                q.fontStyle = FontStyles.Italic;
                Place(q.rectTransform, (x0 + x1) * 0.5f, by + 40f, 900, 40);
                int pa = _cluePick[0], pb = _cluePick[1];
                bool flairBlocked = f.playerCount > 3 && (pa == me || pb == me);
                Ticket(_phase, "Le Flair", "Le possédé est-il l'un de ces deux-là ?", flairBlocked ? "pas toi dans la paire" : "coûte 1 bon, il t'en reste " + g.flairsLeft, 1150, 830, 470, 150, -1.1f,
                    () => { PlayFlow(FK.VigilAsk, 1, pa, pb); _cluePick.Clear(); }, g.flairsLeft <= 0 || flairBlocked);
            }
            else if (!asleep)
                WaitLine(_phase, g.flairsLeft > 0 ? "Clique deux cartes pour le Flair (il te reste " + Plural(g.flairsLeft, "bon") + ")." : "Clique une carte : le possédé peut retoucher ses fiches.", RowY + RowH * 0.5f + 120f);

            // Le possédé : un seul billet sombre, « Retoucher » (sur la dernière carte cliquée).
            if (f.possessed && !asleep && g.tricksLeft > 0 && g.tricks.Count > 0)
            {
                int target = _cluePick.Count > 0 ? _cluePick[_cluePick.Count - 1] : -1;
                F.OptionV o = g.tricks.FirstOrDefault(t => t.index == 2) ?? g.tricks[0];
                int a = o.index;
                bool ok = o.allowed && target >= 0 && target != me;
                Ticket(_phase, o.label, o.text, ok ? "sur " + ClueName(f, target, me) : "clique d'abord une carte", 1150f, 1000f, 420f, 100f, 1.2f,
                    () => { PlayFlow(FK.VigilTrick, a, target); _cluePick.Clear(); }, !ok, true);
            }

            ClueCarnetColumn(f, g, me);

            // « Je dors » : une bougie, et le mot souligné ; soufflée quand je dors.
            Image candle = Img(_phase, "__aucun", "Bougie"); candle.sprite = null; candle.color = TicketPaper; Place(candle.rectTransform, 1730, 930, 30, 70);
            InkPath(_phase, new[] { new Vector2(1715, 895), new Vector2(1715, 965), new Vector2(1745, 965), new Vector2(1745, 895), new Vector2(1715, 895) }, 3f);
            if (!asleep)
            {
                Image flame = Img(_phase, "pastille_nombre", "Flamme"); flame.color = UiKit.Hex(0xe8a33a); Place(flame.rectTransform, 1730, 872, 22, 34);
            }
            TextMeshProUGUI sleep = Txt(_phase, asleep ? "Me relever" : "Je dors", asleep ? 28 : 34, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            Place(sleep.rectTransform, 1840, 935, 170, 50);
            InkStroke(_phase, 1762, 962, 150, 4f, -1f);
            int sleeping = f.seats.Count(s => s.ready);
            TextMeshProUGUI sc = Txt(_phase, sleeping + " / " + f.playerCount + " dorment", 17, CountGrey, false, TextAlignmentOptions.MidlineLeft);
            Place(sc.rectTransform, 1840, 985, 170, 26);
            {
                Image hit = Img(_phase, "__aucun", asleep ? "Clic Me relever" : "Clic Je dors"); hit.sprite = null; hit.color = new Color(1, 1, 1, 0.004f); hit.canvasRenderer.cullTransparentMesh = false;
                Place(hit.rectTransform, 1800, 935, 220, 110);
                PressClick(hit, () => { _cluePick.Clear(); PlayFlow(FK.VigilReady, asleep ? 0 : -1); });
                HoverLift.Add(hit, sleep.rectTransform, new Vector2(0f, -4f));
            }
        }

        /// <summary>À droite de la Veillée : « Mon carnet », les fiches (les plus récentes en haut) et les questions de cette nuit.</summary>
        private void ClueCarnetColumn(F.FlowView f, F.VigilV g, int me)
        {
            TextMeshProUGUI h = Txt(_phase, "Mon carnet", 32, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(h.rectTransform, 1440, 262, 400, 44);
            InkStroke(_phase, 1440, 312, 400, 3f, -0.4f);
            float y = 400f;
            foreach (F.AskV a in g.asks)
            {
                if (y > 760f) break;
                string what = a.kind == 0 ? "Une piste de plus · combat n° " + a.a : "Le Flair · " + ClueName(f, a.a, me) + " et " + ClueName(f, a.b, me);
                Ticket(_phase, "Nuit " + (f.night + 1), what, "la réponse se glissera ici au matin", 1640, y, 400, 132, 0.6f, null);
                y += 150f;
            }
            foreach (F.FicheV fi in f.fiches.OrderByDescending(x => x.night).ThenByDescending(x => x.index))
            {
                if (y > 760f) break;
                F.FicheV fc = fi;
                FicheTicket(_phase, fi, fi.kind == 3 ? "clique : voir le procès-verbal" : "", 1640, y, 400, 140, (fi.index % 2 == 0 ? -0.7f : 0.9f), fi.kind == 3 ? () => FocusPiste(fc) : (System.Action)null);
                y += 158f;
            }
            if (g.asks.Count == 0 && f.fiches.Count == 0)
                Ticket(_phase, "", "La réponse de cette nuit se glissera ici.", "", 1640, 400, 400, 110, 0.4f, null);
        }

        // ------------------------------------------------------------------ carnet (barre du haut, pendant tous les votes)

        /// <summary>L'icône du carnet dans la barre du haut, avec le nombre de fiches.</summary>
        private float CarnetIcon(Transform parent, F.FlowView f, float x)
        {
            if (f == null || !f.clues) return x;
            x -= 58f;
            RectTransform holder = UiKit.Rect("Carnet", parent);
            _carnetIconRt = holder; // Salem la montre au tribunal (CombatScreen.Guide.cs)
            Place(holder, x + 29f, 32f, 44f, 50f);
            Image page = Img(holder, "icone_carnet", "Carnet (page)");
            if (page.sprite == null) { page.color = TicketPaper; }
            Local(page.rectTransform, 0, 0, 40, 48);
            if (page.sprite == null)
            {
                Image spine = Img(holder, "__aucun", "Dos"); spine.sprite = null; spine.color = UiKit.Red; Local(spine.rectTransform, -17, 0, 6, 48);
                for (int i = 0; i < 3; i++) { Image l = Img(holder, "__aucun", "Ligne"); l.sprite = null; l.color = UiKit.Ink; Local(l.rectTransform, 3, -10 + i * 10, 24, 2); }
            }
            MakeClickable(page, OpenBoard);
            Image dc = Img(holder, "pastille_compte", "Nombre de fiches");
            dc.color = TopGold;
            Local(dc.rectTransform, 16, 18, 26, 26);
            TextMeshProUGUI n = Txt(dc.transform, f.fiches.Count.ToString(), 14, UiKit.Ink, true); n.margin = Vector4.zero;
            UiKit.Stretch(n.rectTransform);
            KeepCarnetBadge(dc, n);   // rouge tant qu'une fiche montrée (ou glissée sous la porte) n'est pas vue : CombatScreen.Share.cs
            TipOnText(holder, "Le tableau d'enquête", "Tes fiches, les procès-verbaux des combats, et qui soupçonne qui. Un clic droit sur un joueur y plante ton épingle.");
            return x;
        }

        // ------------------------------------------------------------------ tribunal : registre et dépositions

        /// <summary>Tribunal, étape 0 : le registre du matin à droite, les cartes en rang, chacun pose un billet face cachée.</summary>
        private void DrawDepositionsV2(PlayerView v, F.FlowView f)
        {
            int me = v.playerId;
            F.TribunalV tr = f.tribunal;
            ClueReset("depositions|" + f.night);
            DebugClueScreen = "depositions";
            PaperBack(_phase);
            _clueRoom = SceneBack(_phase, "chambre_depositions");
            if (_clueRoom) DepositionToys();
            ClueTitle(_phase, "Les dépositions", "Chacun pose une fiche, vraie ou écrite, ou rien. " + (F.FlowOptions.GrandMap().Doubt ? F.ArcanaGame.DoubtLine : "Tous se retournent ensemble."), "", "");
            bool writingPick = _writing && _writeKind == 1 && _cluePick.Count < 2;
            HeroRow(_phase, f, me, writingPick ? (p => { if (!_cluePick.Contains(p)) _cluePick.Add(p); RedrawFlow(); }) : (Action<int>)null,
                _writing ? _cluePick : null, _writing, writingPick && _writeKind == 1 && f.playerCount > 3 ? (Func<int, bool>)(p => p != me) : null, "Tribunal/depositions");
            // Les billets déjà posés, face cachée, devant les cartes.
            foreach (F.SeatV s in f.seats)
                if (s.ready || (s.player == me && tr.deposed))
                    Ticket(_phase, "?", "", "", RowCenterOf(f, s.player), RowY + RowH * 0.5f + 116f, 120f, 70f, (s.player % 2 == 0 ? -3f : 2.5f), null);
            WaitLine(_phase, tr.votedCount + " / " + f.playerCount + " ont déposé", 104f, 1545f, 300f); // à gauche du bouton ONGLET SOMBRE (possédé)
            if (f.register != null && f.register.known) DrawRegister(f, me, 1440f, 250f, 440f);
            DebugDeposeTrapChoice = false;
            if (tr.deposed) { _deposePick = -1; WaitLine(_phase, "Ton billet est posé. On attend les autres.", 900); return; }

            // Le possédé a cliqué une piste qui a sa version piégée : deux billets, la vraie et celle qui ment, et « Retour »
            // (mêmes places que le rang de billets : rien de neuf à caser). Les loyaux ne passent jamais par ici.
            F.FicheV picked = !_writing && _deposePick >= 0 ? f.fiches.FirstOrDefault(x => x.index == _deposePick && !string.IsNullOrEmpty(x.trap)) : null;
            if (picked == null) _deposePick = -1;
            if (picked != null)
            {
                int idx = picked.index;
                DebugDeposeTrapChoice = true;
                FicheTicket(_phase, picked, "déposer la vraie", 380f, 890f, 330f, 150f, -1f, () => { _deposePick = -1; PlayFlow(FK.Depose, idx); });
                RectTransform tp = Ticket(_phase, "Combat n° " + picked.trapFight + " · piégée", FicheBody(new F.FicheV { kind = 3, text = picked.trap }), "déposer celle qui ment", 730f, 890f, 330f, 150f, 1.2f,
                    () => { _deposePick = -1; PlayFlow(FK.Depose, idx, -1, F.ArcanaGame.ShareTrapped); }, false, true);
                RectTransform tpPaper = tp.Find("Papier") as RectTransform;
                if (tpPaper != null) TipOnText(tpPaper, "La fiche piégée", TrapTip);
                Ticket(_phase, "Retour", "", "", 1080f + 125f, 890f, 250f, 90f, -1.6f, () => { _deposePick = -1; RedrawFlow(); });
                return;
            }

            if (!_writing)
            {
                var mine = f.fiches.OrderByDescending(x => x.night).ThenByDescending(x => x.index).Take(3).ToList();
                float x0 = 380f;
                foreach (F.FicheV fi in mine)
                {
                    int idx = fi.index;
                    bool canTrap = !string.IsNullOrEmpty(fi.trap);
                    FicheTicket(_phase, fi, canTrap ? "montrer : la vraie ou la piégée" : "montrer cette fiche", x0, 890f, 330f, 150f, (idx % 2 == 0 ? -1f : 1.2f),
                        canTrap ? (Action)(() => { _deposePick = idx; RedrawFlow(); }) : () => PlayFlow(FK.Depose, idx));
                    x0 += 350f;
                }
                Ticket(_phase, "J'en écris une", "Une fiche de ma main, vraie ou fausse : une piste ou un Flair.", "", x0, 890f, 280f, 130f, 1.4f, () => { _writing = true; _writeKind = -1; _cluePick.Clear(); RedrawFlow(); });
                Ticket(_phase, "Rien à déclarer", "", "", x0 + 300f, 890f, 250f, 90f, -1.6f, () => PlayFlow(FK.Depose, -1));
                return;
            }
            // Fiche écrite : le genre, deux cartes, puis la réponse.
            if (_writeKind < 0)
            {
                Ticket(_phase, "Une piste", "Sur un combat : où le possédé n'était pas. Elle doit coller au procès-verbal.", f.reports.Count == 0 ? "pas encore de combat" : "", 560, 890, 380, 140, 0.8f, () => { _writeKind = 3; _writeFight = -1; _writeStat = -1; RedrawFlow(); }, f.reports.Count == 0);
                Ticket(_phase, "Le Flair", "Le possédé est-il l'un de ces deux-là ?", "", 980, 890, 380, 130, -1f, () => { _writeKind = 1; RedrawFlow(); });
                Ticket(_phase, "Je reviens", "", "", 1330, 890, 200, 80, 1.6f, () => { _writing = false; _cluePick.Clear(); RedrawFlow(); });
                return;
            }
            if (_writeKind == 3) { DrawWritePiste(f); return; }
            if (_cluePick.Count < 2) { WaitLine(_phase, "Clique les deux cartes dont parle ta fiche.", 880); return; }
            int pa = _cluePick[0], pb = _cluePick[1];
            string a = ClueName(f, pa, me), b = ClueName(f, pb, me);
            Ticket(_phase, "Oui, l'un des deux", "", "", 700, 890, 340, 90, -1f, () => Written(1, pa, pb, 1));
            Ticket(_phase, "Non, aucun des deux", "", "", 1080, 890, 340, 90, 1f, () => Written(1, pa, pb, 0));
        }

        private void Written(int kind, int a, int b, int answer)
        {
            if (_v == null) return;
            Emit(PlayerIntent.DeposeWritten(_v.playerId, kind, a, b, answer));
            _writing = false; _writeKind = -1; _cluePick.Clear(); _writeFight = -1; _writeStat = -1;
        }

        /// <summary>Le registre de la Taupe : une feuille posée, une ligne par joueur et ses phrases ; une tache si une fiche a été retouchée.</summary>
        private void DrawRegister(F.FlowView f, int me, float x, float y, float w)
        {
            F.RegisterV r = f.register;
            RectTransform sheet = UiKit.Rect("Registre", _phase);
            float h = 300f + Mathf.Min(4, r.lines.Count) * 30f;
            PlaceTL(sheet, x, y, w, h);
            sheet.localEulerAngles = new Vector3(0, 0, 0.8f);
            Image shade = Img(sheet, "__aucun", "Ombre"); shade.sprite = null; shade.color = new Color(0.114f, 0.102f, 0.137f, 0.16f); Local(shade.rectTransform, 7, 8, w, h);
            Image bg = Img(sheet, "__aucun", "Feuille"); bg.sprite = null; bg.color = UiKit.Hex(0xfaf6ea); Local(bg.rectTransform, 0, 0, w, h);
            TextMeshProUGUI t = Txt(sheet, "Le registre · nuit " + r.night, 24, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            Local(t.rectTransform, 0, -h * 0.5f + 26f, w - 36f, 34);
            string[] heads = { "", "dég.", "aide", "énerg.", "louch.", "PV" };
            float[] cols = { -w * 0.5f + 70f, -w * 0.5f + 175f, -w * 0.5f + 235f, -w * 0.5f + 300f, -w * 0.5f + 370f, -w * 0.5f + 420f };
            float ry = -h * 0.5f + (r.retouched ? 92f : 62f); // sous « encre fraîche » quand le registre a été retouché
            for (int c = 1; c < heads.Length; c++) { TextMeshProUGUI hh = Txt(sheet, heads[c], 15, CountGrey, true); Local(hh.rectTransform, cols[c], ry, 66, 22); }
            ry += 26f;
            foreach (F.RegisterRowV row in r.rows)
            {
                Image line = Img(sheet, "__aucun", "Ligne"); line.sprite = null; line.color = new Color(0.43f, 0.4f, 0.35f, 0.35f); Local(line.rectTransform, 0, ry - 14f, w - 30f, 1.5f);
                TextMeshProUGUI nm = Txt(sheet, ClueName(f, row.player, me), 18, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft); Local(nm.rectTransform, cols[0], ry, 120, 26);
                int[] vals = { row.damage, row.help, row.energyLeft, row.louche, row.hpLost };
                for (int c = 0; c < vals.Length; c++) { TextMeshProUGUI vt = Txt(sheet, vals[c].ToString(), 18, UiKit.Ink, false); Local(vt.rectTransform, cols[c + 1], ry, 66, 26); }
                ry += 30f;
            }
            if (r.lines.Count > 0)
            {
                TextMeshProUGUI lines = Txt(sheet, string.Join("\n", r.lines.Take(4)), 16, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                lines.fontStyle = FontStyles.Italic;
                lines.textWrappingMode = TextWrappingModes.Normal;
                lines.enableAutoSizing = true; lines.fontSizeMin = 12; lines.fontSizeMax = 16;
                float lh = h * 0.5f - 14f - (ry - 4f);
                Local(lines.rectTransform, 0, ry - 4f + lh * 0.5f, w - 36f, lh);
            }
            if (r.retouched)
            {
                Image blot = Img(sheet, "pastille_nombre", "Encre fraîche"); blot.color = new Color(0.11f, 0.1f, 0.14f, 0.85f); Local(blot.rectTransform, w * 0.32f, -h * 0.5f + 30f, 70, 52);
                TextMeshProUGUI bt = Txt(sheet, "encre fraîche", 14, UiKit.Red, true); Local(bt.rectTransform, w * 0.32f, -h * 0.5f + 64f, 120, 20);
            }
        }

        /// <summary>Tribunal, étape 1 : les dépositions retournées, à gauche, à la place de la Taupe.</summary>
        private bool DrawDepositionsShown(F.FlowView f, int me)
        {
            F.TribunalV tr = f.tribunal;
            if (tr.depositions == null || tr.depositions.Count == 0) return false;
            DebugClueScreen = "depositions_montrees";
            TextMeshProUGUI h = Txt(_phase, "Les dépositions", 30, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(h.rectTransform, 340, 300, 520, 44);
            float y = 420f;
            float step = Mathf.Min(170f, 640f / Mathf.Max(1, tr.depositions.Count));
            foreach (F.DepositionV d in tr.depositions)
            {
                string who = ClueName(f, d.player, me);
                if (d.nothing) Ticket(_phase, who + " : rien à déclarer", "", "", 590, y, 500, step - 22f, (d.player % 2 == 0 ? -1f : 1f), null);
                else Ticket(_phase, who + " · " + d.fiche.title, d.fiche.text, "", 590, y, 500, step - 18f, (d.player % 2 == 0 ? -1f : 1f), null);
                y += step;
            }
            return true;
        }

        /// <summary>Redessine l'écran hors combat (après un clic qui ne passe pas par l'hôte : choix des deux cartes).</summary>
        private void RedrawFlow()
        {
            if (_v == null) return;
            UiKit.Clear(_phase);
            DrawFlowPhase(_v);
        }
    }
}
