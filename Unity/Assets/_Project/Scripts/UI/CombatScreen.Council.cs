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
    /// Le Conseil, tenu après chaque gardien vaincu (Docs/CONSEIL.md, règles dans Rules/Flow/ArcanaGame.Council.cs). Cinq étapes sur le
    /// même papier que le tribunal : le Bilan (les chiffres du chapitre, trois titres, « vu »), le Chef (vote à patte levée sur les cartes
    /// des héros), les Atouts (la carte en jeu à gauche, on vote à qui elle va ; le possédé peut la piéger), la Réquisition (tous les decks
    /// ouverts, le Chef prend une carte à l'un pour un autre), le Soupçon (une épingle chacun, ou personne). En bas, toujours, la règle
    /// de l'étape telle que le jeu l'écrit. Rien ne doit se recouvrir : rangs et tailles sont calculés pour 3 ou 4 joueurs.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private static readonly string[] CouncilStepNames = { "Le Bilan", "Le Chef", "Les Atouts", "La Réquisition", "Le Soupçon" };
        private static readonly string[] CouncilHeads = { "DÉGÂTS", "AIDE", "PV PERDUS", "ÉNERGIE", "CARTES" };
        private static readonly string[] CouncilIcons = { "picto_epee", "picto_bouclier", "picto_coeur", "picto_eclair", "picto_main" };
        private static readonly string[] CouncilTitles = { "Dégâts", "Aide", "PV perdus", "Énergie non dépensée", "Cartes" };
        private static readonly string[] CouncilTips =
        {
            "Tous les dégâts que ses cartes ont faits aux anges depuis le dernier Conseil.",
            "L'Armure et les soins que ses cartes ont donnés à un autre héros.",
            "Les points de vie qu'il a perdus.",
            "L'énergie qu'il lui restait à la fin de ses tours, sans l'avoir dépensée.",
            "Le nombre de cartes qu'il a jouées.",
        };
        private static readonly Color[] CouncilBars = { UiKit.Red, UiKit.Green, UiKit.Hex(0x8a2c22), UiKit.Ochre, UiKit.Blue };
        /// <summary>Pour le test : le nombre de colonnes dessinées dans le tableau du Bilan.</summary>
        public int DebugCouncilCols;

        private string _czKey = "";
        private int _reqFrom = -1, _reqIndex = -1;   // Réquisition : la carte que le Chef tient (joueur, place dans son deck)
        private RectTransform _reqPreview;            // Réquisition : la carte survolée, lue en grand à droite
        private string _reqShown = "";

        /// <summary>Pour le test : l'étape dessinée (« conseil:2 »), et où cliquer (« vu », « rien », « piege », « carte:joueur:place », « pour:joueur »).</summary>
        public string DebugCouncilScreen = "";
        public readonly Dictionary<string, Vector2> DebugCouncilSpots = new Dictionary<string, Vector2>();
        public int DebugReqFrom => _reqFrom;
        /// <summary>Pour le test : le Chef prend en main la carte (joueur, place) comme s'il l'avait cliquée.</summary>
        public void DebugReqPick(int from, int index) { _reqFrom = from; _reqIndex = index; RedrawFlow(); }

        /// <summary>Le Conseil a son décor (Resources/Decors/salle_conseil).</summary>
        private bool _councilRoom;

        private void DrawCouncilV2(PlayerView v, F.FlowView f)
        {
            int me = v.playerId;
            F.CouncilV c = f.council;
            string key = "conseil|" + c.number + "|" + c.stage + "|" + c.atoutIndex;
            if (key != _czKey) { _czKey = key; _reqFrom = -1; _reqIndex = -1; }
            DebugCouncilScreen = "conseil:" + c.stage;
            DebugCouncilSpots.Clear();
            _reqPreview = null;
            PaperBack(_phase);
            // la salle du Conseil : un mur clair, un tapis de table vert pâle ; les cartes y entrent en marchant à la première élection
            _councilRoom = SceneBack(_phase, "salle_conseil");
            if (_councilRoom) CouncilToys();
            ClueTitle(_phase, c.title, c.text, "Conseil n° " + c.number, "Micros ouverts");
            CouncilSteps(c.stage);
            CouncilRules(c.rules);
            switch (c.stage)
            {
                case 0: DrawCouncilBilan(f, c, me); break;
                case 1: DrawCouncilChef(f, c, me); break;
                case 2: DrawCouncilAtouts(f, c, me); break;
                case 3: DrawCouncilRequisition(f, c, me); break;
                default: DrawCouncilSoupcon(f, c, me); break;
            }
        }

        // ------------------------------------------------------------------ morceaux communs

        /// <summary>Les cinq étapes en petit sous le titre : faites (barrées), en cours (rouge, soulignée), à venir.</summary>
        private void CouncilSteps(int stage)
        {
            const float w = 196f;
            for (int i = 0; i < CouncilStepNames.Length; i++)
            {
                float cx = 960f + (i - 2) * w;
                bool on = i == stage, done = i < stage;
                string word = Caps(CouncilStepNames[i]);
                TextMeshProUGUI t = Txt(_phase, done ? "<s>" + word + "</s>" : word, 17, on ? UiKit.Red : CountGrey, on, TextAlignmentOptions.Center, 3);
                Place(t.rectTransform, cx, 280, w - 12f, 26);
                t.enableAutoSizing = true; t.fontSizeMin = 11; t.fontSizeMax = 17;
                if (on)
                {
                    Image u = Img(_phase, "__aucun", "Étape en cours"); u.sprite = null; u.color = UiKit.Red;
                    Place(u.rectTransform, cx, 296, w - 56f, 3f);
                }
            }
        }

        /// <summary>La règle de l'étape, écrite par le jeu, dans un cartouche en bas (il laisse la languette de droite libre).</summary>
        private void CouncilRules(string rules)
        {
            if (string.IsNullOrEmpty(rules)) return;
            RectTransform box = UiKit.Rect("Règle de l'étape", _phase);
            Place(box, 1085, 952, 1230, 112);
            Image bg = Img(box, "__aucun", "Papier"); bg.sprite = null; bg.color = TicketPaper;
            Local(bg.rectTransform, 0, 0, 1230, 112);
            UiKit.InkOutline(bg.gameObject, 2f);
            TextMeshProUGUI head = Txt(box, "LA RÈGLE", 15, UiKit.Red, true, TextAlignmentOptions.TopLeft, 3);
            Local(head.rectTransform, 0, -40, 1190, 20);
            TextMeshProUGUI t = Txt(box, rules, 19, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 19;
            Local(t.rectTransform, 0, 12, 1190, 76);
        }

        private static int TitlePlayer(F.CouncilV c, string key)
        {
            F.AwardV a = c.titles.FirstOrDefault(x => x.key == key);
            return a == null ? -1 : a.player;
        }

        /// <summary>Vote à patte levée : les signes de ceux qui ont nommé ce joueur, au-dessus de sa carte.</summary>
        private Func<int, List<string>> CouncilVoters(F.FlowView f, F.CouncilV c) =>
            p => c.ballots.Where(b => b.option == p).Select(b => ClassOf(f, b.player)).Where(x => x.Length > 0).ToList();

        /// <summary>Sous le nom de chaque carte du vote : Chef, Tire-au-flanc, Atout déjà reçu, sous surveillance.</summary>
        private void CouncilMarks(F.FlowView f, F.CouncilV c, int me, bool election)
        {
            int n = f.seats.Count;
            int slack = TitlePlayer(c, "tire_au_flanc");
            for (int i = 0; i < n; i++)
            {
                F.SeatV s = f.seats[i];
                var marks = new List<string>();
                if (c.chief == s.player) marks.Add(election ? "Chef sortant" : "Chef");
                if (election && slack == s.player) marks.Add("Tire-au-flanc : pas éligible");
                for (int k = 0; k < c.atoutTo.Count && k < c.atouts.Count; k++)
                    if (c.atoutTo[k] == s.player) marks.Add("a reçu « " + c.atouts[k].name + " »");
                if (f.watched == s.player) marks.Add("sous surveillance");
                if (marks.Count == 0) continue;
                TextMeshProUGUI t = Txt(_phase, string.Join(" · ", marks), 17, UiKit.Red, false, TextAlignmentOptions.Center);
                t.fontStyle = FontStyles.Italic;
                t.enableAutoSizing = true; t.fontSizeMin = 11; t.fontSizeMax = 17;
                Place(t.rectTransform, VoteCardX(i, n), VoteCardY + VoteCardH * 0.5f + 58f, 256, 24);
            }
        }

        /// <summary>Ce que ce Conseil a déjà décidé, en colonne à droite (sans le détail « untel pour untel » des votes).</summary>
        private void CouncilLines(F.CouncilV c)
        {
            var keep = c.lines.Where(l => !(l.StartsWith("Le Chef : ") || l.StartsWith("« ") || l.StartsWith("Le Soupçon : "))).ToList();
            if (keep.Count == 0) return;
            const float x = 1596f, y = 420f, w = 296f;
            TextMeshProUGUI head = Txt(_phase, "DÉJÀ DÉCIDÉ", 15, CountGrey, true, TextAlignmentOptions.TopLeft, 3);
            PlaceTL(head.rectTransform, x, y - 30f, w, 22f);
            TextMeshProUGUI t = Txt(_phase, string.Join("\n", keep.Select(l => "• " + l)), 17, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 17;
            t.lineSpacing = 8f;
            PlaceTL(t.rectTransform, x, y, w, 360f);
        }

        private string CouncilCount(F.FlowView f, F.CouncilV c) => "  " + c.votedCount + " / " + f.playerCount + " ont voté.";

        // ------------------------------------------------------------------ 0 : le Bilan

        private void DrawCouncilBilan(F.FlowView f, F.CouncilV c, int me)
        {
            int n = c.rows.Count;
            SheetBack(_phase, "Bilan du chapitre", 230, 312, 800, 124f + n * 54f, -0.4f);
            // la grande carte n'a plus de chapitres : le Bilan compte depuis le dernier Conseil
            bool onMap = f.grid != null && f.grid.on;
            TextMeshProUGUI head = Txt(_phase, onMap ? "Depuis le dernier Conseil, en chiffres" : "Le chapitre en chiffres", 24, UiKit.Ink, true, TextAlignmentOptions.TopLeft);
            PlaceTL(head.rectTransform, 252, 322, 560, 32);
            CouncilTable(f, c, me, 230, 372, 800);

            // les trois titres remis d'office, à droite (jaune : quelqu'un l'a reçu)
            for (int i = 0; i < c.titles.Count && i < 3; i++)
            {
                F.AwardV a = c.titles[i];
                Ticket(_phase, a.title, a.text, "", 1470, 364f + i * 112f, 740, 100, i == 1 ? 0.6f : -0.5f, null, false, false, a.player >= 0);
            }

            // les faits du chapitre (événements, épreuves), pour en débattre : les quatre derniers
            // (les deux pages de règles du début de partie sont au journal, pas ici : ce ne sont pas des faits, et leur texte sortait de la fiche)
            List<F.NoticeV> facts = c.minutes.Where(m => m.title != F.ArcanaGame.MoleTitle && !(m.title == "Le Chef de l'étage" && m.lines.Count == F.ArcanaGame.ChiefRules.Length)).ToList();
            if (facts.Count > 0)
            {
                TextMeshProUGUI mh = Txt(_phase, onMap ? "CE QUI S'EST PASSÉ DEPUIS LE DERNIER CONSEIL" : "CE QUI S'EST PASSÉ DANS LE CHAPITRE", 17, CountGrey, true, TextAlignmentOptions.Left, 3);
                PlaceTL(mh.rectTransform, 232, 674, 900, 24);
                List<F.NoticeV> last = facts.Skip(Mathf.Max(0, facts.Count - 4)).ToList();
                for (int i = 0; i < last.Count; i++)
                {
                    F.NoticeV m = last[i];
                    Ticket(_phase, m.title, string.Join(" ", m.lines.Take(4)), "", 412f + i * 372f, 784f, 356f, 160f, i % 2 == 0 ? -0.8f : 0.7f, null);
                }
            }

            bool seen = c.myVote != -2;
            SuiteTab(_phase, seen ? "en attente" : "vu", () => PlayFlow(FK.Council, 0), seen, false);
            if (!seen) DebugCouncilSpots["vu"] = new Vector2(1835f, 950f);
            TextMeshProUGUI cnt = Txt(_phase, c.votedCount + " / " + f.playerCount + " ont lu", 18, CountGrey, false, TextAlignmentOptions.Center);
            cnt.fontStyle = FontStyles.Italic;
            Place(cnt.rectTransform, 1820, 868, 180, 24);
        }

        /// <summary>
        /// Le tableau du Bilan : une ligne par joueur ; en rouge, les chiffres qui valent un titre. Même dessin que la feuille de
        /// l'écran de Victoire : un picto et un petit mot par colonne, le chiffre, et dessous une barre de la couleur de la colonne.
        /// </summary>
        private void CouncilTable(F.FlowView f, F.CouncilV c, int me, float x, float y, float w)
        {
            int nc = CouncilHeads.Length;
            DebugCouncilCols = nc;
            float nameW = w * 0.3f, colW = (w - nameW - 30f) / nc;
            float headY = y + 22f, row0 = y + 72f, rowH = 54f, x0 = x + 18f;
            int heavy = TitlePlayer(c, "main_lourde"), kind = TitlePlayer(c, "bonne_ame"), slack = TitlePlayer(c, "tire_au_flanc");
            int[] maxs = new int[nc];
            foreach (F.CouncilRowV q in c.rows)
            {
                int[] qv = { q.damage, q.help, q.hpLost, q.energyLeft, q.cards };
                for (int k = 0; k < nc; k++) maxs[k] = Mathf.Max(maxs[k], qv[k]);
            }
            for (int k = 0; k < nc; k++)
            {
                float cx = x0 + nameW + colW * (k + 0.5f);
                Image ic = PvImg(_phase, CouncilIcons[k], "Picto " + CouncilHeads[k], UiKit.Ink);
                Place(ic.rectTransform, cx, headY - 14f, 26f, 26f);
                TipOnText(ic.rectTransform, CouncilTitles[k], CouncilTips[k]);
                TextMeshProUGUI hh = Txt(_phase, CouncilHeads[k], 12, CountGrey, true, TextAlignmentOptions.Center, 1);
                hh.enableAutoSizing = true; hh.fontSizeMin = 8; hh.fontSizeMax = 12;
                Place(hh.rectTransform, cx, headY + 9f, colW - 4f, 16f);
                hh.raycastTarget = false;
            }
            InkStroke(_phase, x0, headY + 24f, w - 36f, 2.5f, 0f);
            for (int i = 0; i < c.rows.Count; i++)
            {
                F.CouncilRowV row = c.rows[i];
                float ry = row0 + i * rowH;
                TextMeshProUGUI nm = Txt(_phase, ClueName(f, row.player, me), 24, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
                nm.enableAutoSizing = true; nm.fontSizeMin = 14; nm.fontSizeMax = 24;
                PlaceTL(nm.rectTransform, x0 + 4f, ry - 18f, nameW - 8f, 36f);
                int[] vals = { row.damage, row.help, row.hpLost, row.energyLeft, row.cards };
                for (int k = 0; k < nc; k++)
                {
                    float vx = x0 + nameW + colW * (k + 0.5f);
                    bool top = (k == 0 && row.player == heavy) || (k == 1 && row.player == kind) || (k == 3 && row.player == slack);
                    TextMeshProUGUI vt = Txt(_phase, vals[k].ToString(), top ? 28 : 24, top ? UiKit.Red : UiKit.Ink, top, TextAlignmentOptions.Center);
                    Place(vt.rectTransform, vx, ry - 4f, colW, 34f);
                    // la barre : un rail gris pâle, et la part du joueur à la couleur de la colonne
                    float railW = Mathf.Max(24f, colW - 22f);
                    Image rail = Img(_phase, "__aucun", "Rail"); rail.sprite = null; rail.color = new Color(0.43f, 0.4f, 0.35f, 0.18f); rail.raycastTarget = false;
                    Place(rail.rectTransform, vx, ry + 16f, railW, 3f);
                    if (vals[k] > 0 && maxs[k] > 0)
                    {
                        float bw = Mathf.Max(4f, railW * vals[k] / maxs[k]);
                        Image bar = Img(_phase, "__aucun", "Barre"); bar.sprite = null; bar.color = CouncilBars[k]; bar.raycastTarget = false;
                        Place(bar.rectTransform, vx - railW * 0.5f + bw * 0.5f, ry + 16f, bw, 5f);
                    }
                }
                Image l = Img(_phase, "__aucun", "Ligne"); l.sprite = null; l.color = new Color(0.43f, 0.4f, 0.35f, 0.45f);
                PlaceTL(l.rectTransform, x0, ry + rowH * 0.5f - 2f, w - 36f, 1.5f);
            }
        }

        // ------------------------------------------------------------------ 1 : le Chef

        private void DrawCouncilChef(F.FlowView f, F.CouncilV c, int me)
        {
            Dictionary<int, bool> cand = c.candidates.Where(o => o.index >= 0).ToDictionary(o => o.index, o => o.allowed);
            VoteCards(f, me, _czKey, p => cand.TryGetValue(p, out bool a) && a, c.myVote, p => PlayFlow(FK.Council, p),
                "", "", CouncilVoters(f, c), false, _councilRoom ? ArrivedAt(F.FlowPhase.Council.ToString()) : -1f);
            CouncilMarks(f, c, me, true);
            CouncilLines(c);
            string mine = c.myVote < 0 ? "Qui commande ? Clique sur la carte d'un autre joueur." : "Tu votes pour " + ClueName(f, c.myVote, me) + ". Tu peux encore changer.";
            WaitLine(_phase, mine + CouncilCount(f, c), 838f, 1000f, 1400f);
        }

        // ------------------------------------------------------------------ 2 : les Atouts

        private void DrawCouncilAtouts(F.FlowView f, F.CouncilV c, int me)
        {
            int cur = c.atoutIndex;
            // Les Atouts de ce Conseil, à gauche : celui en jeu en grand, les autres en petit à côté (donnés, ou à venir).
            int side = 0;
            for (int i = 0; i < c.atouts.Count; i++)
            {
                F.CardV a = c.atouts[i];
                bool on = i == cur;
                // (tailles choisies pour que, même grossie d'un dixième au survol, une carte ne touche ni sa voisine ni sa légende)
                float w = on ? 236f : 140f, h = w * 1.5625f;
                float cx = on ? 150f : 365f, cy = on ? 600f : 678f - side * 262f;
                if (!on) side++;
                RectTransform face = Face(a, cx, cy, w, false, out _, out Image glow);
                if (c.trapped != i) _hoverables.Add((face, w / FaceW, glow));   // (survolée, une carte passe devant : pas celle qui porte l'étiquette du piège)
                int to = i < c.atoutTo.Count ? c.atoutTo[i] : -1;
                if (!on && to >= 0) { var cg = face.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.6f; }
                string cap = on ? "L'ATOUT EN JEU" : to == me ? "tu l'as reçu" : to >= 0 ? "donné à " + ClueName(f, to, me) : "ensuite";
                TextMeshProUGUI ct = Txt(_phase, cap, on ? 17 : 16, on ? UiKit.Red : CountGrey, on, TextAlignmentOptions.Center, on ? 3 : 0);
                if (!on) ct.fontStyle = FontStyles.Italic;
                ct.enableAutoSizing = true; ct.fontSizeMin = 11; ct.fontSizeMax = on ? 17 : 16;
                Place(ct.rectTransform, cx, on ? cy - h * 0.55f - 14f : cy + h * 0.55f + 14f, w + 30f, 24);
                // le possédé seul : son piège, posé sur la carte
                if (c.trapped == i) Ticket(_phase, "piégé", "", "", cx, cy - h * 0.22f, on ? 150f : 110f, on ? 46f : 38f, -4f, null, false, true);
            }

            // Le possédé seul : poser, déplacer ou retirer son piège sur l'Atout en jeu.
            if (cur >= 0 && (c.canTrap || c.trapped >= 0))
            {
                bool gone = c.trapped >= 0 && c.trapped < c.atoutTo.Count && c.atoutTo[c.trapped] >= 0;
                if (c.trapped == cur)
                    Ticket(_phase, "Atout piégé", "Clique pour retirer ton piège. La Dîme n'est pas rendue.", "toi seul le vois", 235, 925, 420, 120, -1f,
                        () => PlayFlow(FK.CouncilTrap, -1), false, true);
                else if (c.canTrap)
                    Ticket(_phase, c.trapped >= 0 ? "Déplacer le piège ici" : "Piéger cet Atout",
                        (c.trapped >= 0 ? "" : "Coûte " + c.trapCost + " Dîme. ") + "La première fois qu'on le jouera, il n'aura aucun effet, et chaque héros y laissera des PV.",
                        "toi seul le vois", 235, 925, 420, 120, -1f, () => PlayFlow(FK.CouncilTrap, cur), false, true);
                else if (gone)
                    Ticket(_phase, "Ton piège est parti", "Il est dans le deck de celui qui a reçu la carte.", "toi seul le vois", 235, 925, 420, 120, -1f, null, false, true);
                if (c.trapped == cur || c.canTrap) DebugCouncilSpots["piege"] = new Vector2(235f, 925f);
            }

            Dictionary<int, bool> cand = c.candidates.Where(o => o.index >= 0).ToDictionary(o => o.index, o => o.allowed);
            VoteCards(f, me, _czKey, p => cand.TryGetValue(p, out bool a) && a, c.myVote, p => PlayFlow(FK.Council, p),
                "", "", CouncilVoters(f, c), false, _councilRoom ? ArrivedAt(F.FlowPhase.Council.ToString()) : -1f);
            CouncilMarks(f, c, me, false);
            CouncilLines(c);
            string name = cur >= 0 && cur < c.atouts.Count ? c.atouts[cur].name : "cet Atout";
            string mine = c.myVote < 0 ? "À qui donner « " + name + " » ? Clique sur la carte d'un autre joueur." : "Tu le donnes à " + ClueName(f, c.myVote, me) + ". Tu peux encore changer.";
            WaitLine(_phase, mine + CouncilCount(f, c), 838f, 1000f, 1400f);
        }

        // ------------------------------------------------------------------ 3 : la Réquisition

        private void DrawCouncilRequisition(F.FlowView f, F.CouncilV c, int me)
        {
            bool chief = c.iAct && c.chief == me;
            int n = Mathf.Max(1, c.decks.Count);
            // un rang par joueur : 3 joueurs, cartes de 100 ; 4 joueurs, cartes de 84 (le dernier rang finit avant le cartouche de la règle)
            float cw = n <= 3 ? 100f : 84f, ch = cw * 1.5625f, rowStep = n <= 3 ? 188f : 145f;
            const float top = 318f, left = 440f, right = 1540f;
            _reqShown = "";
            RectTransform selFace = null, selRing = null;
            F.CardV selCard = null;
            for (int r = 0; r < c.decks.Count; r++)
            {
                F.DeckV d = c.decks[r];
                float cy = top + ch * 0.5f + r * rowStep;
                // l'étiquette du rang : signe, nom, et ce qu'on peut y faire
                Image sign = Img(_phase, "signe_" + ClassOf(f, d.player), "Signe");
                Place(sign.rectTransform, 246, cy - 24f, 44, 44);
                TextMeshProUGUI nm = Txt(_phase, ClueName(f, d.player, me), 22, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
                nm.enableAutoSizing = true; nm.fontSizeMin = 13; nm.fontSizeMax = 22;
                PlaceTL(nm.rectTransform, 276, cy - 42f, 152, 36);
                string sub = d.player == c.chief ? "le Chef : on ne lui prend rien, on ne lui donne rien" : Plural(d.cards.Count, "carte");
                TextMeshProUGUI st = Txt(_phase, sub, 15, d.player == c.chief ? UiKit.Red : CountGrey, false, TextAlignmentOptions.TopLeft);
                st.fontStyle = FontStyles.Italic;
                st.textWrappingMode = TextWrappingModes.Normal;
                st.enableAutoSizing = true; st.fontSizeMin = 11; st.fontSizeMax = 15;
                PlaceTL(st.rectTransform, 224, cy + 2f, 204, 56);

                int m = d.cards.Count;
                float x0 = left + cw * 0.5f, x1 = right - cw * 0.5f;
                float step = m <= 1 ? 0f : Mathf.Min(cw + 6f, (x1 - x0) / (m - 1));
                for (int k = 0; k < m; k++)
                {
                    F.CardV card = d.cards[k];
                    int owner = d.player;
                    bool sel = _reqFrom == owner && _reqIndex == card.index;
                    bool secret = string.IsNullOrEmpty(card.id);
                    float cx = x0 + k * step, y = cy - (sel ? 12f : 0f);
                    RectTransform face;
                    Image hit;
                    if (secret)
                    {
                        // un souvenir interdit ne se montre qu'à son propriétaire : les autres n'en voient que le dos
                        hit = Img(_phase, "carte_dos", "Dos " + owner + ":" + card.index);
                        Place(hit.rectTransform, cx, y, cw, ch);
                        face = hit.rectTransform;
                    }
                    else
                    {
                        face = Face(card, cx, y, cw, false, out hit, out _);
                        face.name = "Carte " + owner + ":" + card.index;
                    }
                    if (!card.takeable) { var cg = face.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.5f; }
                    if (sel)
                    {
                        Image ring = Img(_phase, "__aucun", "Choisie"); ring.sprite = null; ring.color = UiKit.Ochre;
                        Place(ring.rectTransform, cx, y, cw + 14f, ch + 14f);
                        selRing = ring.rectTransform; selFace = face; selCard = card;
                    }
                    F.CardV shown = card;
                    Action press = null;
                    if (chief && card.takeable)
                    {
                        press = () => { _reqFrom = owner; _reqIndex = shown.index; RedrawFlow(); };
                        // (pour le test : le milieu de la bande visible, la carte suivante couvre le reste)
                        DebugCouncilSpots["carte:" + owner + ":" + card.index] = new Vector2(k < m - 1 ? cx - cw * 0.5f + Mathf.Min(step, cw) * 0.5f : cx, cy);
                    }
                    CardEvents(hit, () => ShowReqPreview(shown, owner), press);
                }
            }
            // la carte tenue passe devant ses voisines
            if (selRing != null) selRing.SetAsLastSibling();
            if (selFace != null) selFace.SetAsLastSibling();

            // à droite : la carte survolée, en grand
            _reqPreview = UiKit.Rect("Lecture en grand", _phase);
            PlaceTL(_reqPreview, 0, 0, StageW, StageH);
            if (selCard != null) ShowReqPreview(selCard, _reqFrom);

            string chiefName = c.chief >= 0 ? ClueName(f, c.chief, me) : "Le Chef";
            if (!chief)
            {
                TextMeshProUGUI w = Txt(_phase, chiefName + " regarde les decks. Survole une carte pour la lire en grand.", 19, CountGrey, false, TextAlignmentOptions.Top);
                w.fontStyle = FontStyles.Italic;
                w.textWrappingMode = TextWrappingModes.Normal;
                PlaceTL(w.rectTransform, 1575, 792, 300, 90);
                return;
            }
            if (selCard == null)
            {
                TextMeshProUGUI w = Txt(_phase, "Tu es le Chef. Clique la carte à prendre, puis celui qui la reçoit. Ou ne prends rien.", 19, UiKit.Ink, false, TextAlignmentOptions.Top);
                w.fontStyle = FontStyles.Italic;
                w.textWrappingMode = TextWrappingModes.Normal;
                PlaceTL(w.rectTransform, 1575, 792, 300, 90);
            }
            else
            {
                // à qui la donner : un bouton par joueur qui n'est ni le Chef ni celui à qui on prend
                List<F.SeatV> to = f.seats.Where(s => s.player != c.chief && s.player != _reqFrom).ToList();
                float bh = to.Count <= 2 ? 50f : 38f, bstep = to.Count <= 2 ? 56f : 42f;
                for (int j = 0; j < to.Count && j < 3; j++)
                {
                    int from = _reqFrom, index = _reqIndex, target = to[j].player;
                    float by = 781f + bh * 0.5f + j * bstep;
                    Button b = KitButton(_phase, "bouton_jaune", "POUR " + Caps(to[j].name), 1725, by, 300, bh, 19, UiKit.Ink, () => PlayFlow(FK.Council, from, index, target));
                    TextMeshProUGUI lab = b.GetComponentInChildren<TextMeshProUGUI>();
                    if (lab != null) { lab.enableAutoSizing = true; lab.fontSizeMin = 11; lab.fontSizeMax = 19; }
                    DebugCouncilSpots["pour:" + target] = new Vector2(1725f, by);
                }
            }
            SuiteTab(_phase, "ne rien prendre", () => PlayFlow(FK.Council, -1), false, false);
            DebugCouncilSpots["rien"] = new Vector2(1835f, 950f);
        }

        /// <summary>Survol (lecture en grand) et clic à l'appui sur une petite carte, même à moitié cachée par sa voisine.</summary>
        private static void CardEvents(Image im, Action enter, Action press)
        {
            im.raycastTarget = true;
            var tr = im.gameObject.AddComponent<EventTrigger>();
            var e = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            e.callback.AddListener(_ => enter());
            tr.triggers.Add(e);
            if (press == null) return;
            var p = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            p.callback.AddListener(d => { if (((PointerEventData)d).button != PointerEventData.InputButton.Left) return; Sfx.Varied("clic", 0.6f, 0.05f); press(); });
            tr.triggers.Add(p);
        }

        /// <summary>La carte survolée (ou tenue par le Chef), lue en grand dans la colonne de droite.</summary>
        private void ShowReqPreview(F.CardV card, int owner)
        {
            if (_reqPreview == null || card == null) return;
            string key = owner + ":" + card.index;
            if (key == _reqShown) return;
            _reqShown = key;
            UiKit.Clear(_reqPreview);
            const float cx = 1725f, cy = 548f, w = 290f;
            if (string.IsNullOrEmpty(card.id))
            {
                Image back = Img(_reqPreview, "carte_dos", "Dos");
                Place(back.rectTransform, cx, cy, w, w * 1.5625f);
                Ticket(_reqPreview, card.name, card.text, "", cx, cy, 250, 110, -2f, null);
                return;
            }
            RectTransform face = BuildFace(_reqPreview, "Lecture " + card.name, card.classId, FlowType(card.kind), card.glyph, card.name, card.text, card.cost,
                out _, out _, out _, card.id, card);
            Place(face, cx, cy, FaceW, FaceH);
            float s = w / FaceW;
            face.localScale = new Vector3(s, s, 1f);
        }

        // ------------------------------------------------------------------ en combat : la main à découvert

        /// <summary>Pour le test : combien de héros portent l'étiquette « main à découvert » sur le dernier écran de combat.</summary>
        public int DebugOpenHands;

        /// <summary>
        /// Un héros dont la main se joue à découvert (sous surveillance depuis le Conseil, ou L'Œil de la Taupe) : une étiquette en haut
        /// de sa carte ; un clic ouvre sa main en grand, comme une pile. Tout tient dans la carte (sous la traverse des barreaux).
        /// </summary>
        private void OpenMark(UnitW uw, F.HeroV h, bool mine)
        {
            DestroyChildren(uw.root, "Main à découvert");
            if (!h.open || !h.alive) return;
            DebugOpenHands++;
            Image tag = Img(uw.root, "__aucun", "Main à découvert"); tag.sprite = null; tag.color = UiKit.Cream;
            Local(tag.rectTransform, 0, -uw.h * 0.5f + 36f, uw.w - 12f, 30f);
            tag.rectTransform.localEulerAngles = new Vector3(0, 0, 1.2f);
            UiKit.InkOutline(tag.gameObject, 2f);
            TextMeshProUGUI t = Txt(tag.rectTransform, mine ? "la table voit ta main" : "voir sa main (" + h.openHand.Count + ")", 15, UiKit.Red, true, TextAlignmentOptions.Center);
            UiKit.Stretch(t.rectTransform);
            t.margin = new Vector4(4, 0, 4, 0);
            t.enableAutoSizing = true; t.fontSizeMin = 9; t.fontSizeMax = 15;
            t.raycastTarget = false;
            if (mine) return;
            List<F.CardV> hand = h.openHand;
            string title = "La main de " + h.name + ", à découvert";
            MakeClickable(tag, () => ShowCardGrid(title, hand));
        }

        // ------------------------------------------------------------------ 4 : le Soupçon

        private void DrawCouncilSoupcon(F.FlowView f, F.CouncilV c, int me)
        {
            Dictionary<int, bool> cand = c.candidates.Where(o => o.index >= 0).ToDictionary(o => o.index, o => o.allowed);
            VoteCards(f, me, _czKey, p => cand.TryGetValue(p, out bool a) && a, c.myVote, p => PlayFlow(FK.Council, p),
                "Personne", "tu n'épingles personne", CouncilVoters(f, c), true, _councilRoom ? ArrivedAt(F.FlowPhase.Council.ToString()) : -1f);
            CouncilMarks(f, c, me, false);
            string mine = c.myVote == -2 ? "Qui surveiller ? Pose ton épingle sur une carte, ou sur personne."
                : (c.myVote == -1 ? "Tu n'épingles personne." : "Tu épingles " + ClueName(f, c.myVote, me) + ".") + " Tu peux encore changer.";
            WaitLine(_phase, mine + CouncilCount(f, c), 838f, 1000f, 1400f);
        }
    }
}
