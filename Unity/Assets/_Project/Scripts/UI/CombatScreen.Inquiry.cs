using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// L'enquête à l'écran : le procès-verbal d'après combat et la piste glissée à un joueur (écran de Victoire), les épingles de
    /// soupçon (clic droit sur la carte ou le portrait d'un joueur, visibles de tous), le tableau d'enquête (à la place du carnet :
    /// cartes en rang avec les épingles, tampon « écarté × n », mes fiches en billets, procès-verbaux à feuilleter), la piste écrite
    /// des dépositions. Papier clair, billets, tampons, épingles. Repères : Docs/maquette-vfx/README.md, « L'enquête à l'écran ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        private static readonly Color StampGreen = UiKit.Hex(0x4f7d55), SheetPaper = UiKit.Hex(0xfaf6ea), NightPaper = UiKit.Hex(0xf3e6bf);
        private static readonly string[] StatHeads = { "dégâts", "aide", "PV perdus", "cartes", "énergie" };
        private static readonly string[] FormWords = { "Pas le premier", "Pas le dernier", "Parmi les deux premiers", "Parmi les deux derniers" };
        private static readonly string[] FormSubs = { "le possédé n'est pas celui qui en a le plus", "le possédé n'est pas celui qui en a le moins", "le possédé est l'un des deux qui en ont le plus", "le possédé est l'un des deux qui en ont le moins" };

        private int _writeFight = -1, _writeStat = -1;   // dépositions : la piste écrite (combat, mesure)
        private int _boardPage = -1;                       // tableau : le procès-verbal ouvert (-1 : le dernier)
        private int _carnetPage;                           // tableau : la première fiche du carnet montrée (3 par page)
        private int _boardFocus = -1;                      // tableau : la colonne soulignée (la statistique dont parle la piste cliquée), -1 aucune
        private int _boardFocusReport = -1;
        public int DebugBoardFocus => _boardFocus;
        public int DebugCarnetPage => _carnetPage;
        private float _pvShownAt = -1f;                    // Victoire : quand le procès-verbal s'est posé (le billet vole ensuite)
        private int _pvNumber = -1;

        /// <summary>Pour le test : le tableau d'enquête est ouvert ; le dernier geste d'épingle envoyé.</summary>
        public bool DebugBoardOpen => DebugClueScreen == "tableau" && _popupOpen;
        public int DebugLastPin = -2;
        public bool DebugPvShown;
        public void DebugOpenBoard() => OpenBoard();
        public void DebugClosePopup() => ClosePopup();
        /// <summary>Tests : épingle (ou retire) mon soupçon sur ce joueur, comme un clic droit sur sa carte.</summary>
        public void DebugTogglePin(int player) => TogglePin(player);

        // ------------------------------------------------------------------ épingles

        private F.SeatV SeatOf(F.FlowView f, int player) => f?.seats.FirstOrDefault(s => s.player == player);

        private string _boardPins = "";

        /// <summary>Le tableau ouvert se redessine quand une épingle change (la mienne revient de l'hôte, ou celle d'un autre).</summary>
        private void RefreshBoardPins(PlayerView v)
        {
            if (v == null || !v.hasFlow || v.flow == null) return;
            string sig = string.Join(",", v.flow.seats.Select(s => s.pin)) + "|" + string.Join(",", v.flow.board.Select(b => b.noted ? 1 : 0));
            bool changed = sig != _boardPins;
            _boardPins = sig;
            if (changed && DebugBoardOpen) OpenBoard();
        }

        private void TogglePin(int target)
        {
            F.FlowView f = Flow;
            if (f == null || _v == null || !f.clues || target == _v.playerId) return;
            F.SeatV me = SeatOf(f, _v.playerId);
            int a = me != null && me.pin == target ? -1 : target;
            DebugLastPin = a;
            Sfx.Play(a < 0 ? "onglet" : "marteau", 0.6f, a < 0 ? 1f : 1.4f);
            PlayFlow(FK.Pin, a);
        }

        /// <summary>Pour le test : la dernière note « écarté » envoyée (joueur), -2 si aucune.</summary>
        public int DebugLastNote = -2;
        public void DebugToggleNote(int player) => ToggleNote(player);

        /// <summary>Je note pour moi seul que j'écarte ce joueur (ou je l'efface). Personne d'autre ne le voit ; le jeu ne coche rien à ma place.</summary>
        private void ToggleNote(int target)
        {
            F.FlowView f = Flow;
            if (f == null || _v == null || !f.clues || target == _v.playerId) return;
            DebugLastNote = target;
            Sfx.Play("onglet", 0.6f, 1.2f);
            PlayFlow(FK.Note, target);
        }

        /// <summary>Un clic droit sur cette image fait l'action (sans gêner le clic gauche déjà posé).</summary>
        private static void RightClick(Image im, Action a)
        {
            im.raycastTarget = true;
            var tr = im.gameObject.GetComponent<EventTrigger>() ?? im.gameObject.AddComponent<EventTrigger>();
            var e = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            e.callback.AddListener(d => { if (d is PointerEventData p && p.button == PointerEventData.InputButton.Right) a(); });
            tr.triggers.Add(e);
        }

        /// <summary>Une épingle : tête ronde à la couleur du joueur qui soupçonne, cernée d'encre, et son aiguille.</summary>
        private void PinHead(Transform parent, float cx, float cy, Color col, float d, float lean)
        {
            RectTransform holder = UiKit.Rect("Épingle", parent);
            Place(holder, cx, cy, d, d * 1.9f);
            holder.localEulerAngles = new Vector3(0, 0, lean);
            InkStrokeLocal(holder, d * 0.08f, d * 0.55f, d * 0.95f, Mathf.Max(2f, d * 0.09f), 90f);
            Image rim = Img(holder, "pastille_nombre", "Bord"); rim.color = UiKit.Ink; Local(rim.rectTransform, 0, -d * 0.4f, d, d);
            Image head = Img(holder, "pastille_nombre", "Tête"); head.color = col; Local(head.rectTransform, 0, -d * 0.4f, d * 0.82f, d * 0.82f);
            Image shine = Img(holder, "pastille_nombre", "Reflet"); shine.color = new Color(1f, 1f, 1f, 0.55f); Local(shine.rectTransform, -d * 0.16f, -d * 0.55f, d * 0.22f, d * 0.22f);
            foreach (Graphic g in holder.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        /// <summary>Les épingles plantées sur un joueur, en haut à droite de sa carte (cx, cy : le coin), une par joueur qui le soupçonne.</summary>
        private void PinsOn(Transform parent, F.FlowView f, int player, float cx, float cy, float d)
        {
            if (f == null || !f.clues) return;
            var by = f.seats.Where(s => s.pin == player).ToList();
            for (int k = 0; k < by.Count; k++)
                PinHead(parent, cx - k * d * 0.95f, cy, ClassInk(by[k].classId), d, -8f + k * 9f);
        }

        /// <summary>Le clic droit d'épingle sur une carte de joueur, et ses épingles. hit : la zone de clic déjà posée, s'il y en a une.</summary>
        private void PinnableCard(Transform parent, F.FlowView f, int me, int player, float cx, float cy, float w, float h, Image hit)
        {
            if (f == null || !f.clues) return;
            PinsOn(parent, f, player, cx + w * 0.42f, cy - h * 0.5f + 4f, Mathf.Clamp(w * 0.2f, 22f, 40f));
            if (player == me) return;
            if (hit == null)
            {
                hit = Img(parent, "__aucun", "Épingler"); hit.sprite = null; hit.color = new Color(1, 1, 1, 0.004f); hit.canvasRenderer.cullTransparentMesh = false;
                Place(hit.rectTransform, cx, cy, w + 10f, h + 10f);
            }
            int pl = player;
            RightClick(hit, () => TogglePin(pl));
        }

        // ------------------------------------------------------------------ fiches et procès-verbaux en papier

        private static string FicheHead(F.FicheV fi)
        {
            if (fi.kind == 3) return fi.nightly ? "Nuit " + fi.night + " · piste de nuit" : "Combat n° " + fi.answer + " · piste sûre";
            return "Nuit " + fi.night + " · " + fi.title;
        }

        /// <summary>Le texte d'une piste sans « Combat n° k : » devant (déjà dans le titre du billet).</summary>
        private static string FicheBody(F.FicheV fi)
        {
            string t = fi.text ?? "";
            if (fi.kind == 3) { int c = t.IndexOf(" : ", StringComparison.Ordinal); if (c >= 0 && c < 18) t = t.Substring(c + 3); if (t.Length > 0) t = char.ToUpper(t[0]) + t.Substring(1); }
            return t;
        }

        /// <summary>Une fiche de mon carnet en billet : une piste de nuit, sur papier plus jaune, porte « encre fraîche possible ».</summary>
        private RectTransform FicheTicket(Transform parent, F.FicheV fi, string sub, float cx, float cy, float w, float h, float tilt, Action click)
        {
            string s = sub;
            if (fi.nightly && string.IsNullOrEmpty(s)) s = "encre fraîche possible";
            RectTransform t = Ticket(parent, FicheHeadFull(fi), FicheBody(fi), s, cx, cy, w, h, tilt, click);
            if (fi.nightly) { Image bg = t.Find("Papier")?.GetComponent<Image>(); if (bg != null) bg.color = NightPaper; }
            // trouvée sous la porte : le billet le dit, et sa bulle rappelle qu'elle peut venir du possédé
            if (fi.slipped && fi.from < 0) { RectTransform paper = t.Find("Papier") as RectTransform; if (paper != null) TipOnText(paper, "Sous ta porte", DoorTip); }
            return t;
        }

        /// <summary>Une petite feuille de registre « n° k » (le procès-verbal d'un combat), à cliquer.</summary>
        private RectTransform ReportSheet(Transform parent, int number, float cx, float cy, float w, float h, float tilt, Action click, bool dim)
        {
            RectTransform holder = UiKit.Rect("Procès-verbal n° " + number, parent);
            Place(holder, cx, cy, w, h);
            holder.localEulerAngles = new Vector3(0, 0, -tilt);
            Image shade = Img(holder, "__aucun", "Ombre"); shade.sprite = null; shade.color = new Color(0.114f, 0.102f, 0.137f, 0.18f); Local(shade.rectTransform, 4, 5, w, h);
            Image bg = Img(holder, "__aucun", "Papier"); bg.sprite = null; bg.color = SheetPaper; Local(bg.rectTransform, 0, 0, w, h);
            UiKit.InkOutline(bg.gameObject, 2f);
            for (int k = 0; k < 4; k++) { Image l = Img(holder, "__aucun", "Ligne"); l.sprite = null; l.color = new Color(0.43f, 0.4f, 0.35f, 0.4f); Local(l.rectTransform, 0, -h * 0.12f + k * h * 0.13f, w - 14f, 1.5f); }
            TextMeshProUGUI n = Txt(holder, "n° " + number, 17, UiKit.Ink, true, TextAlignmentOptions.Center);
            Local(n.rectTransform, 0, -h * 0.32f, w, 22f);
            if (dim) { var cg = holder.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.42f; cg.blocksRaycasts = false; }
            else if (click != null) { PressClick(bg, click); HoverLift.Add(bg, holder, new Vector2(0f, -8f)); }
            return holder;
        }

        /// <summary>
        /// Le procès-verbal d'un combat : une feuille de registre un peu de travers, une ligne par joueur, colonnes dégâts, aide, PV perdus,
        /// cartes, énergie laissée. Renvoie le centre de chaque ligne (pour poser un billet sur un joueur). circle : les cases à cercler.
        /// </summary>
        public int DebugReportCols;
        private Dictionary<int, Vector2> ReportTable(Transform parent, F.FlowView f, F.FightReportV r, int me, float x, float y, float w, float tilt, HashSet<(int player, int stat)> circle = null, int focus = -1)
        {
            var rowAt = new Dictionary<int, Vector2>();
            // « a fait attendre » (l'Assaut général) et « a couvert » (le héros montré du doigt) : seulement quand une valeur n'est pas nulle
            var heads = new List<string>(StatHeads);
            bool held = r.rows.Any(x => x.heldUp != 0), cov = r.rows.Any(x => x.cover != 0);
            if (held) heads.Add("a fait attendre");
            if (cov) heads.Add("a couvert");
            // la colonne c montre la statistique statOf[c] (0 dégâts, 1 aide, 2 PV perdus, 3 cartes, 4 énergie, 5 a fait attendre, 6 a couvert)
            var statOf = new List<int> { 0, 1, 2, 3, 4 };
            if (held) statOf.Add(5);
            if (cov) statOf.Add(6);
            int nc = heads.Count;
            DebugReportCols = nc;
            float nameW = w * (nc > 5 ? 0.24f : 0.3f), colW = (w - nameW - 30f) / nc;
            float headY = y + 22f, row0 = y + 72f, rowH = 54f;
            float x0 = x + 18f;
            for (int c = 0; c < nc; c++)
            {
                bool told = circle != null && circle.Any(k => k.stat == statOf[c]);   // une de mes pistes parle de cette colonne
                TextMeshProUGUI hh = Txt(parent, heads[c], 19, told ? UiKit.Red : CountGrey, told, TextAlignmentOptions.BottomLeft);
                hh.fontStyle = told ? FontStyles.Italic | FontStyles.Bold : FontStyles.Italic;
                RectTransform hr = hh.rectTransform;
                Place(hr, x0 + nameW + colW * (c + 0.5f) + 18f, headY - 6f, 120f, 26f);
                hr.localEulerAngles = new Vector3(0, 0, 30f);
                if (focus >= 0 && statOf[c] == focus)
                {
                    // la colonne de la piste cliquée : soulignée à l'encre rouge, sous son en-tête et sous ses chiffres
                    Image u = Img(parent, "__aucun", "Colonne soulignée"); u.sprite = null; u.color = UiKit.Red;
                    Place(u.rectTransform, x0 + nameW + colW * (c + 0.5f), headY + 14f, colW * 0.8f, 4f);
                    Image u2 = Img(parent, "__aucun", "Colonne soulignée (bas)"); u2.sprite = null; u2.color = UiKit.Red;
                    Place(u2.rectTransform, x0 + nameW + colW * (c + 0.5f), y + 72f + r.rows.Count * 54f - 18f, colW * 0.8f, 4f);
                }
            }
            InkStroke(parent, x0, headY + 22f, w - 36f, 2.5f, -tilt * 0.3f);
            for (int i = 0; i < r.rows.Count; i++)
            {
                F.FightRowV row = r.rows[i];
                float ry = row0 + i * rowH;
                TextMeshProUGUI nm = Txt(parent, ClueName(f, row.player, me), 24, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
                nm.enableAutoSizing = true; nm.fontSizeMin = 14; nm.fontSizeMax = 24;
                PlaceTL(nm.rectTransform, x0 + 4f, ry - 18f, nameW - 8f, 36f);
                var vals = new List<int> { row.damage, row.help, row.hpLost, row.cards, row.energyLeft };
                if (held) vals.Add(row.heldUp);
                if (cov) vals.Add(row.cover);
                for (int c = 0; c < nc; c++)
                {
                    float vx = x0 + nameW + colW * (c + 0.5f);
                    bool toldCol = circle != null && circle.Contains((row.player, statOf[c]));
                    TextMeshProUGUI vt = Txt(parent, vals[c].ToString(), toldCol ? 27 : 24, UiKit.Ink, toldCol, TextAlignmentOptions.Center);
                    Place(vt.rectTransform, vx, ry, colW, 34f);
                }
                Image l = Img(parent, "__aucun", "Ligne"); l.sprite = null; l.color = new Color(0.43f, 0.4f, 0.35f, 0.45f);
                PlaceTL(l.rectTransform, x0, ry + rowH * 0.5f - 2f, w - 36f, 1.5f);
                rowAt[row.player] = new Vector2(x0 + 4f, ry);
            }
            return rowAt;
        }

        /// <summary>La feuille sous le tableau : ombre, papier, cerne d'encre.</summary>
        private RectTransform SheetBack(Transform parent, string name, float x, float y, float w, float h, float tilt)
        {
            RectTransform sheet = UiKit.Rect(name, parent);
            PlaceTL(sheet, x, y, w, h);
            sheet.localEulerAngles = new Vector3(0, 0, -tilt);
            Image shade = Img(sheet, "__aucun", "Ombre"); shade.sprite = null; shade.color = new Color(0.114f, 0.102f, 0.137f, 0.18f); Local(shade.rectTransform, 9, 10, w, h);
            Image bg = Img(sheet, "__aucun", "Feuille"); bg.sprite = null; bg.color = SheetPaper; Local(bg.rectTransform, 0, 0, w, h);
            UiKit.InkOutline(bg.gameObject, 3f);
            return sheet;
        }

        /// <summary>
        /// Les colonnes d'un procès-verbal dont parlent mes pistes de ce combat (toute la colonne, pour chaque joueur). Le jeu ne désigne
        /// plus personne (Loïc, 8 décembre : « il ne faut pas donner la réponse au joueur ») : il montre où lire, le joueur trouve qui.
        /// </summary>
        private HashSet<(int, int)> PisteCircles(F.FlowView f, int number)
        {
            var set = new HashSet<(int, int)>();
            foreach (F.FicheV fi in f.fiches.Where(x => x.kind == 3 && x.answer == number))
            {
                if (fi.a < 0 || fi.a > 6) continue;
                foreach (F.SeatV s in f.seats) set.Add((s.player, fi.a));
            }
            return set;
        }

        private string HolderLine(F.FlowView f, F.FightReportV r, int me, bool past)
        {
            if (r.holder < 0) return "La Taupe a balayé ce combat, et n'a rien trouvé.";
            if (r.holder == me) return past ? "La Taupe t'a glissé la piste de ce combat." : "La Taupe te glisse une piste.";
            return (past ? "La Taupe a glissé la piste de ce combat à " : "La Taupe glisse une piste à ") + ClueName(f, r.holder, me) + ".";
        }

        // ------------------------------------------------------------------ Victoire : le procès-verbal et la piste glissée

        /// <summary>
        /// Premier écran de Victoire, en mode enquête : le procès-verbal du combat (feuille de registre), puis « La Taupe glisse une piste
        /// à &lt;nom&gt; » : un petit billet plié vole vers sa ligne ; si c'est moi, il s'ouvre et je lis ma piste.
        /// </summary>
        private bool DrawVictoryReport(F.FlowView f, F.RewardV r, Action next)
        {
            if (f == null || !f.clues || f.reports.Count == 0 || _v == null) return false;
            F.FightReportV rep = f.reports[f.reports.Count - 1];
            int me = _v.playerId;
            if (_pvNumber != rep.number) { _pvNumber = rep.number; _pvShownAt = Now; }
            float t0 = _pvShownAt;
            DebugPvShown = true;
            PaperVeil(_phase);
            TitleRibbon("VICTOIRE", 120, 640, 76, UiKit.Ochre, UiKit.Ink, 46);
            string gold = r.goldGained > 0 ? "Les anges retombent en papier.   +" + r.goldGained + " pièces." : "Les anges retombent en papier.";
            TextMeshProUGUI g = Txt(_phase, gold, 24, UiKit.Ink, false, TextAlignmentOptions.Center);
            g.fontStyle = FontStyles.Italic;
            Place(g.rectTransform, 960, 196, 1200, 34);

            // la feuille du procès-verbal, à gauche
            const float sx = 230f, sy = 262f, sw = 900f;
            float sh = 214f + rep.rows.Count * 54f;
            SheetBack(_phase, "Procès-verbal", sx, sy, sw, sh, 0.7f);
            TextMeshProUGUI head = Txt(_phase, "Procès-verbal", 34, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(head.rectTransform, sx + 30f, sy + 18f, 400f, 44f);
            TextMeshProUGUI num = Txt(_phase, "combat n° " + rep.number, 22, CountGrey, false, TextAlignmentOptions.MidlineLeft);
            num.fontStyle = FontStyles.Italic;
            PlaceTL(num.rectTransform, sx + 32f, sy + 60f, 300f, 30f);
            Dictionary<int, Vector2> rows = ReportTable(_phase, f, rep, me, sx + 10f, sy + 90f, sw - 20f, 0.7f, PisteCircles(f, rep.number));
            TextMeshProUGUI check = Txt(_phase, "Chacun peut vérifier une piste dite à voix haute contre ces chiffres.", 19, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
            check.fontStyle = FontStyles.Italic;
            PlaceTL(check.rectTransform, sx + 30f, sy + sh - 48f, sw - 60f, 30f);

            // à droite : la ligne publique, et le billet
            TextMeshProUGUI who = Txt(_phase, HolderLine(f, rep, me, false), 28, UiKit.Ink, true, TextAlignmentOptions.TopLeft);
            who.textWrappingMode = TextWrappingModes.Normal;
            PlaceTL(who.rectTransform, 1220f, 300f, 560f, 90f);
            if (rep.holder >= 0 && rows.TryGetValue(rep.holder, out Vector2 dest))
            {
                Vector2 from = new Vector2(1500f, 460f), to = dest + new Vector2(-34f, 0f);
                RectTransform note = FoldedNote(_phase, from.x, from.y);
                bool mine = rep.holder == me;
                F.FicheV piste = mine ? f.fiches.LastOrDefault(x => x.kind == 3 && !x.nightly && x.answer == rep.number) : null;
                RectTransform open = null;
                if (piste != null)
                {
                    open = Ticket(_phase, "Ta piste · combat n° " + rep.number, FicheBody(piste), "Dis-la à voix haute, ou raconte autre chose.", 1500f, 600f, 540f, 172f, -1.2f, null, false, false, true);
                    var cg = open.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0f;
                }
                _mapAnim.Add((now, st) =>
                {
                    if (note == null) return;
                    float u = Mathf.Clamp01((now - t0 - 0.7f) / 0.9f);
                    float e = u * u * (3f - 2f * u);
                    Vector2 p = Vector2.Lerp(from, to, e) + new Vector2(0f, -Mathf.Sin(e * Mathf.PI) * 120f);
                    note.anchoredPosition = new Vector2(p.x, -p.y);
                    note.localEulerAngles = new Vector3(0, 0, Mathf.Sin(now * 9f) * (1f - e) * 14f + 8f);
                    if (open != null)
                    {
                        float o = Mathf.Clamp01((now - t0 - 1.7f) / 0.35f);
                        open.GetComponent<CanvasGroup>().alpha = o;
                        open.localScale = Vector3.one * (0.85f + 0.15f * o);
                    }
                });
                At(t0 + 0.7f, () => Sfx.Play("onglet", 0.7f, 1.2f));
                if (piste == null && !mine)
                {
                    TextMeshProUGUI hint = Txt(_phase, "À lui de la répéter, ou de mentir. Ce qu'il dira se vérifie sur la feuille.", 21, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                    hint.fontStyle = FontStyles.Italic; hint.textWrappingMode = TextWrappingModes.Normal;
                    PlaceTL(hint.rectTransform, 1220f, 560f, 560f, 90f);
                }
            }
            SuiteTab(_phase, "suite", next);
            return true;
        }

        /// <summary>Un billet plié (un petit rectangle crème cerné d'encre, la pliure en travers).</summary>
        private RectTransform FoldedNote(Transform parent, float cx, float cy)
        {
            RectTransform holder = UiKit.Rect("Billet plié", parent);
            Place(holder, cx, cy, 64f, 42f);
            Image shade = Img(holder, "__aucun", "Ombre"); shade.sprite = null; shade.color = new Color(0.114f, 0.102f, 0.137f, 0.2f); Local(shade.rectTransform, 4, 5, 64, 42);
            Image bg = Img(holder, "__aucun", "Papier"); bg.sprite = null; bg.color = TicketPaper; Local(bg.rectTransform, 0, 0, 64, 42);
            UiKit.InkOutline(bg.gameObject, 2f);
            InkStrokeLocal(holder, 0f, 0f, 70f, 2f, 33f);
            foreach (Graphic gr in holder.GetComponentsInChildren<Graphic>()) gr.raycastTarget = false;
            return holder;
        }

        // ------------------------------------------------------------------ le tableau d'enquête

        private void OpenBoard()
        {
            if (_v == null || !_v.hasFlow || _v.flow == null) return;
            F.FlowView f = _v.flow;
            int me = _v.playerId;
            ClosePopup();
            _popupOpen = true;
            DebugClueScreen = "tableau";
            DebugPopupTitle = "Le tableau d'enquête";
            RawImage veil = PaperVeil(_popup, 0.97f);
            TextMeshProUGUI t = Txt(_popup, "Le tableau d'enquête", 64, UiKit.Ink, true, TextAlignmentOptions.Center, 4);
            Place(t.rectTransform, 960, 188, 1300, 76);
            TextMeshProUGUI st = Txt(_popup, "Clic gauche sur une carte : tu notes pour toi seul que tu l'écartes. Clic droit : tu épingles ton soupçon, tout le monde le voit.", 24, UiKit.Ink, false, TextAlignmentOptions.Center);
            st.fontStyle = FontStyles.Italic;
            Place(st.rectTransform, 960, 246, 1500, 34);
            TextMeshProUGUI esc = Txt(_popup, "Échap : refermer", 22, UiKit.Ink, false, TextAlignmentOptions.MidlineRight);
            esc.fontStyle = FontStyles.Italic;
            Place(esc.rectTransform, 1640, 186, 300, 30);
            Image cross = Img(_popup, "__aucun", "Croix"); cross.sprite = null; cross.color = new Color(1f, 1f, 1f, 0.004f); cross.canvasRenderer.cullTransparentMesh = false;
            Place(cross.rectTransform, 1834, 186, 60, 60);
            InkStrokeLocal(cross.rectTransform, 0, 0, 42, 6, 45f); InkStrokeLocal(cross.rectTransform, 0, 0, 42, 6, -45f);
            MakeClickable(cross, ClosePopup);

            // les cartes en rang, avec les épingles
            int n = f.seats.Count;
            const float cw = 156f, ch = 244f, cy = 440f;
            float step = n <= 4 ? 236f : 944f / Mathf.Max(1, n - 1);
            float x0 = 650f - step * (n - 1) * 0.5f;
            F.SeatV mine = SeatOf(f, me);
            int most = f.seats.Max(s => s.pinnedBy);
            bool shunnedOne = most >= 2 && f.seats.Count(s => s.pinnedBy == most) == 1;
            for (int i = 0; i < n; i++)
            {
                F.SeatV s = f.seats[i];
                float cx = x0 + i * step;
                Texture2D tex = _art != null ? _art.HeroCard(s.classId, out _) : null;
                RectTransform card = UiKit.Rect("Carte " + s.classId, _popup);
                Place(card, cx, cy, cw, ch);
                card.localEulerAngles = new Vector3(0, 0, i % 2 == 0 ? 0.6f : -0.7f);
                var ri = card.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false;
                if (tex == null) ri.color = UiKit.Muted;
                UiKit.InkOutline(card.gameObject, 3f);
                TextMeshProUGUI nm = Txt(_popup, ClueName(f, s.player, me), 30, UiKit.Ink, true, TextAlignmentOptions.Center);
                Place(nm.rectTransform, cx, cy + ch * 0.5f + 34f, 230f, 40f);
                nm.enableAutoSizing = true; nm.fontSizeMin = 16; nm.fontSizeMax = 30;
                string sub = s.player == me ? "(toi)" : "";
                if (s.pinnedBy > 0)
                {
                    sub = Plural(s.pinnedBy, "soupçon");
                    if (mine != null && mine.pin == s.player) sub += s.pinnedBy == 1 ? " : le tien" : ", dont le tien";
                }
                if (shunnedOne && s.pinnedBy == most) sub += (sub.Length > 0 ? "\n" : "") + "plus de piste pour lui";
                if (sub.Length > 0)
                {
                    TextMeshProUGUI sb = Txt(_popup, sub, 20, CountGrey, false, TextAlignmentOptions.Top);
                    sb.fontStyle = FontStyles.Italic;
                    PlaceTL(sb.rectTransform, cx - 140f, cy + ch * 0.5f + 58f, 280f, 56f);
                }
                F.BoardRowV row = f.board.FirstOrDefault(b => b.player == s.player);
                // le tampon « écarté » est posé par le joueur (clic gauche), jamais par le jeu
                if (row != null && row.noted && s.player != me) Stamp(_popup, "écarté", cx, cy + ch * 0.5f + 124f, -3f);
                Image hit = null;
                if (s.player != me)
                {
                    hit = Img(_popup, "__aucun", "Épingler " + s.name); hit.sprite = null; hit.color = new Color(1, 1, 1, 0.004f); hit.canvasRenderer.cullTransparentMesh = false;
                    Place(hit.rectTransform, cx, cy, cw + 16f, ch + 16f);
                    int pl = s.player;
                    MakeClickable(hit, () => { ToggleNote(pl); });
                    HoverLift.Add(hit, card, new Vector2(0f, -8f));
                }
                PinnableCard(_popup, f, me, s.player, cx, cy, cw, ch, hit);
            }
            TextMeshProUGUI sum = Txt(_popup, BoardSummary(f, me), 25, UiKit.Ink, false, TextAlignmentOptions.Center);
            sum.fontStyle = FontStyles.Italic;
            Place(sum.rectTransform, 650, 772, 1000, 40);
            sum.enableAutoSizing = true; sum.fontSizeMin = 16; sum.fontSizeMax = 25;

            // mon carnet, en billets
            TextMeshProUGUI ch2 = Txt(_popup, "Ton carnet", 32, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(ch2.rectTransform, 150, 812, 400, 44);
            InkStroke(_popup, 150, 862, 930, 2.5f, 0f);
            var fiches = f.fiches.OrderByDescending(x => x.night).ThenByDescending(x => x.index).ToList();
            if (fiches.Count == 0)
                Ticket(_popup, "Rien encore", "Après chaque combat gagné, la Taupe glisse une piste vraie à l'un de vous. La nuit, tu peux en demander une de plus.", "", 470, 955, 600, 120, -0.6f, null);
            if (_carnetPage >= fiches.Count) _carnetPage = Mathf.Max(0, (fiches.Count - 1) / 3 * 3);
            // montrer une fiche à un autre joueur (une fois par chapitre) : le bouton, puis la fiche, puis le joueur
            BoardShareHeader(f, me, fiches.Count);
            F.FicheV shown = _shareStep == 2 ? fiches.FirstOrDefault(x => x.index == _shareIndex) : null;
            if (_shareStep == 2 && shown == null) _shareStep = 1;
            if (shown != null) BoardShareTargets(f, me, shown);
            for (int i = _carnetPage; shown == null && i < fiches.Count && i < _carnetPage + 3; i++)
            {
                F.FicheV fi = fiches[i];
                int slot = i - _carnetPage;
                // une piste : un clic ouvre à droite le procès-verbal de son combat, la colonne dont elle parle soulignée
                Action open = fi.kind == 3 ? () => FocusPiste(fi) : (Action)null;
                string sub = fi.kind == 3 ? "clique : voir le procès-verbal" : "";
                if (_shareStep == 1) { int pick = fi.index; open = () => { _shareIndex = pick; _shareStep = 2; OpenBoard(); }; sub = "clique : la montrer"; }
                RectTransform tk = FicheTicket(_popup, fi, sub, 300f + slot * 320f, 960f, 300f, 140f, ((i * 37) % 5 - 2) * 0.5f, open);
                DebugTarget("board:fiche" + slot, tk.Find("Papier")?.GetComponent<Image>());
            }
            if (fiches.Count > 3 && shown == null)
            {
                int last = Mathf.Min(fiches.Count, _carnetPage + 3);
                TextMeshProUGUI pg = Txt(_popup, (_carnetPage + 1) + "–" + last + " / " + fiches.Count, 22, UiKit.Ink, true, TextAlignmentOptions.Center);
                Place(pg.rectTransform, 880, 836, 120, 32);
                void CarnetArrow(float ax, int dir, bool on)
                {
                    TextMeshProUGUI a = Txt(_popup, dir < 0 ? "◀" : "▶", 24, on ? UiKit.Ink : new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.25f), false, TextAlignmentOptions.Center);
                    Place(a.rectTransform, ax, 836, 40, 40);
                    if (!on) return;
                    Image hit = Img(_popup, "__aucun", dir < 0 ? "Carnet : précédent" : "Carnet : suivant"); hit.sprite = null; hit.color = new Color(1, 1, 1, 0.004f); hit.canvasRenderer.cullTransparentMesh = false;
                    Place(hit.rectTransform, ax, 836, 50, 50);
                    MakeClickable(hit, () => { _carnetPage = Mathf.Max(0, _carnetPage + dir * 3); OpenBoard(); });
                }
                CarnetArrow(800, -1, _carnetPage > 0);
                CarnetArrow(960, 1, _carnetPage + 3 < fiches.Count);
            }

            // à droite : les procès-verbaux, à feuilleter
            DrawBoardReport(f, me);
        }

        /// <summary>Une piste cliquée : le procès-verbal de son combat à droite, sa colonne soulignée. C'est au joueur de lire qui elle écarte.</summary>
        private void FocusPiste(F.FicheV fi)
        {
            F.FlowView f = Flow;
            if (f == null) return;
            int k = f.reports.FindIndex(r => r.number == fi.answer);
            if (k < 0) return;
            _boardPage = k; _boardFocus = fi.a; _boardFocusReport = fi.answer;
            Sfx.Play("onglet", 0.6f);
            OpenBoard();
        }

        /// <summary>Pour le test : cliquer la première piste du carnet.</summary>
        public bool DebugFocusFirstPiste()
        {
            F.FicheV fi = Flow?.fiches.FirstOrDefault(x => x.kind == 3);
            if (fi == null) return false;
            FocusPiste(fi);
            return true;
        }

        private void DrawBoardReport(F.FlowView f, int me)
        {
            RectTransform layer = UiKit.Rect("Procès-verbal (tableau)", _popup);
            UiKit.Stretch(layer);
            const float x = 1236f, y = 300f, w = 610f, h = 640f;
            SheetBack(layer, "Feuille", x, y, w, h, -0.5f);
            TextMeshProUGUI head = Txt(layer, "Procès-verbal", 34, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(head.rectTransform, x + 34f, y + 26f, 330f, 44f);
            if (f.reports.Count == 0)
            {
                TextMeshProUGUI e = Txt(layer, "Pas encore de combat gagné. Après chaque victoire, la feuille du combat se range ici.", 22, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                e.fontStyle = FontStyles.Italic; e.textWrappingMode = TextWrappingModes.Normal;
                PlaceTL(e.rectTransform, x + 34f, y + 110f, w - 68f, 120f);
                return;
            }
            int page = _boardPage < 0 || _boardPage >= f.reports.Count ? f.reports.Count - 1 : _boardPage;
            F.FightReportV r = f.reports[page];
            TextMeshProUGUI sub = Txt(layer, "combat n° " + r.number, 22, CountGrey, false, TextAlignmentOptions.MidlineLeft);
            sub.fontStyle = FontStyles.Italic;
            PlaceTL(sub.rectTransform, x + 36f, y + 70f, 300f, 30f);
            TextMeshProUGUI pg = Txt(layer, (page + 1) + " / " + f.reports.Count, 24, UiKit.Ink, true, TextAlignmentOptions.Center);
            Place(pg.rectTransform, x + w - 112f, y + 50f, 90f, 34f);
            void Arrow(float ax, int dir, bool on)
            {
                TextMeshProUGUI a = Txt(layer, dir < 0 ? "◀" : "▶", 24, on ? UiKit.Ink : new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.25f), false, TextAlignmentOptions.Center);
                Place(a.rectTransform, ax, y + 50f, 40f, 40f);
                if (!on) return;
                Image hit = Img(layer, "__aucun", dir < 0 ? "Précédent" : "Suivant"); hit.sprite = null; hit.color = new Color(1, 1, 1, 0.004f); hit.canvasRenderer.cullTransparentMesh = false;
                Place(hit.rectTransform, ax, y + 50f, 50f, 50f);
                int to = page + dir;
                MakeClickable(hit, () => { _boardPage = to; UiKit.Clear(layer); Destroy(layer.gameObject); DrawBoardReport(f, me); });
            }
            Arrow(x + w - 176f, -1, page > 0);
            Arrow(x + w - 48f, 1, page < f.reports.Count - 1);
            ReportTable(layer, f, r, me, x + 12f, y + 128f, w - 24f, -0.5f, PisteCircles(f, r.number), _boardFocusReport == r.number ? _boardFocus : -1);
            float after = y + 128f + 72f + r.rows.Count * 54f + 34f;
            TextMeshProUGUI hl = Txt(layer, HolderLine(f, r, me, true), 23, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            hl.fontStyle = FontStyles.Italic; hl.textWrappingMode = TextWrappingModes.Normal;
            PlaceTL(hl.rectTransform, x + 34f, after, w - 68f, 64f);
            TextMeshProUGUI ck = Txt(layer, "Chacun peut vérifier une piste dite à voix haute contre ces chiffres.", 20, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            ck.fontStyle = FontStyles.Italic; ck.textWrappingMode = TextWrappingModes.Normal;
            PlaceTL(ck.rectTransform, x + 34f, after + 70f, w - 68f, 60f);
        }

        /// <summary>« Tu as écarté Maëlle. Pour toi, il reste Sacha ou Noa. » D'après mes propres notes : le jeu ne recoupe plus à ma place.</summary>
        private string BoardSummary(F.FlowView f, int me)
        {
            var others = f.board.Where(b => b.player != me).ToList();
            var cleared = others.Where(b => b.noted).ToList();
            if (cleared.Count == 0) return f.fiches.Count == 0 ? "Pas encore de fiche dans ton carnet." : "Lis tes fiches contre les procès-verbaux, puis note ici qui tu écartes.";
            var left = others.Where(b => !b.noted).Select(b => ClueName(f, b.player, me)).ToList();
            string c = "Tu as écarté " + Join(cleared.Select(b => ClueName(f, b.player, me)).ToList(), "et") + ".";
            string l = left.Count == 0 ? " Tu as écarté tout le monde : une de tes fiches ment, ou une de tes notes est fausse." : left.Count == 1 ? " Pour toi, il reste " + left[0] + "." : " Pour toi, il reste " + Join(left, "ou") + ".";
            return c + l;
        }

        private static string Number(int n) => n == 2 ? "Deux" : n == 3 ? "Trois" : n == 4 ? "Quatre" : n.ToString();
        private static string Join(List<string> xs, string last) => xs.Count <= 1 ? string.Join("", xs) : string.Join(", ", xs.Take(xs.Count - 1)) + " " + last + " " + xs[xs.Count - 1];

        /// <summary>Un tampon vert de travers (« écarté × 2 »).</summary>
        private void Stamp(Transform parent, string word, float cx, float cy, float tilt)
        {
            RectTransform holder = UiKit.Rect("Tampon " + word, parent);
            float w = 30f + word.Length * 13f;
            Place(holder, cx, cy, w, 44f);
            holder.localEulerAngles = new Vector3(0, 0, -tilt);
            Image bg = Img(holder, "__aucun", "Fond"); bg.sprite = null; bg.color = new Color(StampGreen.r, StampGreen.g, StampGreen.b, 0.08f); Local(bg.rectTransform, 0, 0, w, 44f);
            void Edge(float x, float y, float ew, float eh) { Image e = Img(holder, "__aucun", "Bord"); e.sprite = null; e.color = StampGreen; Local(e.rectTransform, x, y, ew, eh); }
            Edge(0, -22f, w, 4f); Edge(0, 22f, w, 4f); Edge(-w * 0.5f, 0, 4f, 44f); Edge(w * 0.5f, 0, 4f, 44f);
            TextMeshProUGUI t = Txt(holder, word, 24, StampGreen, true, TextAlignmentOptions.Center);
            Local(t.rectTransform, 0, 0, w - 8f, 40f);
            foreach (Graphic gr in holder.GetComponentsInChildren<Graphic>()) gr.raycastTarget = false;
        }

        // ------------------------------------------------------------------ dépositions : la piste écrite de ma main

        /// <summary>« J'en écris une » → une piste : le combat (petites feuilles), la mesure (cinq colonnes), puis la forme.</summary>
        private void DrawWritePiste(F.FlowView f)
        {
            Action back = () => { _writeKind = -1; _writeFight = -1; _writeStat = -1; RedrawFlow(); };
            if (_writeFight < 0)
            {
                WaitLine(_phase, "Quel combat ?", 820);
                var shown = f.reports.Skip(Mathf.Max(0, f.reports.Count - 8)).ToList();
                float x0 = 960f - (shown.Count - 1) * 55f;
                for (int i = 0; i < shown.Count; i++)
                {
                    int num = shown[i].number;
                    ReportSheet(_phase, num, x0 + i * 110f, 920f, 84f, 104f, ((i * 37) % 5 - 2) * 1.2f, () => { _writeFight = num; RedrawFlow(); }, false);
                }
                Ticket(_phase, "Je reviens", "", "", 1560, 920, 200, 80, 1.6f, back);
                return;
            }
            if (_writeStat < 0)
            {
                WaitLine(_phase, "Combat n° " + _writeFight + " : de quoi parle ta piste ?", 820);
                for (int c = 0; c < 5; c++)
                {
                    int sc = c;
                    Ticket(_phase, StatHeads[c], "", "", 520f + c * 220f, 920f, 196f, 80f, (c % 2 == 0 ? -1.2f : 1.1f), () => { _writeStat = sc; RedrawFlow(); });
                }
                Ticket(_phase, "Je reviens", "", "", 1640, 920, 180, 80, 1.6f, () => { _writeFight = -1; RedrawFlow(); });
                return;
            }
            WaitLine(_phase, "Combat n° " + _writeFight + ", " + StatHeads[_writeStat] + " : que dit ta piste ?", 820);
            int fight = _writeFight, stat = _writeStat;
            bool four = f.playerCount >= 4;
            int shownForms = four ? 4 : 2;
            for (int k = 0; k < shownForms; k++)
            {
                int form = k;
                Ticket(_phase, FormWords[k], FormSubs[k], "", 560f + k * 300f - (four ? 0f : -150f), 920f, 280f, 120f, (k % 2 == 0 ? -1f : 1f), () => Written(3, stat, form, fight));
            }
            Ticket(_phase, "Je reviens", "", "", 1760, 920, 180, 80, 1.6f, () => { _writeStat = -1; RedrawFlow(); });
        }
    }
}
