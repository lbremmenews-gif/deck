using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// « Le Chef tranche » et « Je conteste ! » sur la grande carte (idées proposées à Loïc le 13 décembre au soir ; sa réponse : « aller met ça » ;
    /// règles : Rules/Flow/ArcanaGame.Tranche.cs ; notice : Docs/CHEF.md).
    ///   - Le Chef tranche : plus de vote de direction. Chez le Chef, la rose et les cases voisines se cliquent, et une ligne dit qu'il a
    ///     30 s après son annonce. Chez les autres, la rose se lit sans se cliquer, la ligne dit que le Chef choisit, avec le même décompte.
    ///   - Je conteste ! : sous la rose, chez ceux qui ne sont pas le Chef, un bouton rouge (deux clics : contester coûte 10 PV si le Chef
    ///     avait dit vrai). Grisé avant l'annonce, grisé et barré une fois la contestation de l'étage faite.
    ///   - L'avis « Je conteste ! » (non bloquant) devient une scène : la carte du Chef avec ce qu'il a annoncé, la boule au milieu qui
    ///     montre à tous ce qu'elle lui avait montré, la carte de celui qui conteste ; puis le tampon MENTEUR (il tombe) ou VRAI (−10 PV).
    /// Test au clic : lot TC.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private float _contestConfirmAt = -99f;
        private const float ContestConfirmSecs = 4f;

        /// <summary>Pour le test : le bouton « Je conteste ! » (« pret », « attend », « fait », vide sans lui) et son libellé ; la scène de la
        /// contestation (à l'écran, son tampon, le chiffre de la boule montré, le tampon posé) ; contestations envoyées ; la ligne du Chef qui tranche.</summary>
        public string DebugContestButton = "", DebugContestLabel = "", DebugContestStamp = "", DebugRouteLine = "";
        public bool DebugContestCard, DebugContestStamped;
        public int DebugContestBall = -1, DebugContestSent;

        /// <summary>
        /// Sous la rose quand le Chef tranche (à la place de « Clique une branche… ») : chez le Chef, ce qu'il doit faire et son décompte ;
        /// chez les autres, « le Chef choisit » avec le décompte, puis « JE CONTESTE ! ». La zone : x 950 à 1220, de y 536 à 632 (la légende
        /// d'OUEST finit à y 514, « Ce qui a été dit sur la Porte » commence à y 658).
        /// </summary>
        private void GridRouteHint(F.FlowView f, F.GridV g, int me, bool pick)
        {
            string who = TimeoutWho(f);
            string text = pick ? "Clique une branche de la rose, ou une case voisine : la table part tout de suite."
                : "Le Chef choisit la direction.";
            // chez les autres : à l'encre et un peu plus grand (au 7e passage, gris pâle en 15 px, il se lisait mal), de y 520 à 576,
            // au-dessus du bouton (haut à y 580)
            TextMeshProUGUI hint = Txt(_phase, text, pick ? 16 : 18, UiKit.Ink, pick, TextAlignmentOptions.TopLeft);
            hint.fontStyle = FontStyles.Italic;
            hint.textWrappingMode = TextWrappingModes.Normal;
            hint.enableAutoSizing = true; hint.fontSizeMin = 13; hint.fontSizeMax = pick ? 16 : 18;
            if (pick) PlaceTL(hint.rectTransform, GridRx, 536f, 270f, 92f); else PlaceTL(hint.rectTransform, GridRx, 520f, 270f, 56f);
            DebugRouteLine = text;
            if (g.routeWaiting)
                BallCountdown(g, hint, pick ? text + " Encore {0} s pour choisir, sinon " + who + "." : "Le Chef choisit. Encore {0} s, sinon " + who + ".");
            if (!pick) GridContestButton(f, g, me, GridRx + 135f, 606f);
        }

        /// <summary>« JE CONTESTE ! » (centre cx, cy ; 270 × 52) : rouge et cliquable quand on peut, grisé avant l'annonce, grisé et barré une fois fait.</summary>
        private void GridContestButton(F.FlowView f, F.GridV g, int me, float cx, float cy)
        {
            DebugContestButton = ""; DebugContestLabel = "";
            if (!g.contestOn || g.chief == me || g.chief < 0) return;
            bool can = g.canContest, used = g.contestUsed;
            bool confirm = can && Now - _contestConfirmAt < ContestConfirmSecs;
            string label = used ? "JE CONTESTE !" : confirm ? "SÛR ? CLIQUE ENCORE" : "JE CONTESTE !";
            Button b = KitButton(_phase, can ? "bouton_rouge" : "bouton_sombre", label, cx, cy, 270f, 52f, confirm ? 18f : 22f, UiKit.Cream, () => ContestClick(f));
            b.interactable = can;
            if (!can) { var cg = b.gameObject.AddComponent<CanvasGroup>(); cg.alpha = used ? 0.55f : 0.45f; }
            else DebugTarget("grid:conteste", b.targetGraphic);
            if (used)
            {
                // barré d'un trait d'encre rouge, comme une annonce qui ne vaut plus rien
                Image strike = Img(_phase, "__aucun", "Barré");
                strike.sprite = null; strike.color = UiKit.Red; strike.raycastTarget = false;
                Place(strike.rectTransform, cx, cy, 250f, 4f);
                strike.rectTransform.localEulerAngles = new Vector3(0f, 0f, -7f);
            }
            string tip = "Une fois par étage, pour toute la table : tu contestes le chiffre que le Chef vient de donner. La boule s'affiche pour tous, et on lit ce qu'elle lui avait montré. "
                + "S'il a menti, il perd sa place et on élit un autre Chef, sans lui. S'il a dit vrai, tu perds " + g.contestHurt + " PV."
                + (used ? " Déjà fait à cet étage." : can ? " Deux clics." : " Possible après son annonce, sur cette case.");
            TipOnText((RectTransform)b.transform, "Je conteste !", tip);
            DebugContestButton = used ? "fait" : can ? "pret" : "attend";
            DebugContestLabel = label;
            if (confirm)
            {
                float at = _contestConfirmAt;
                TextMeshProUGUI lab = b.GetComponentInChildren<TextMeshProUGUI>();
                _mapAnim.Add((now, st) =>
                {
                    if (lab == null || now - at < ContestConfirmSecs) return;
                    if (lab.text != "JE CONTESTE !") { lab.text = "JE CONTESTE !"; lab.fontSize = 22f; DebugContestLabel = lab.text; }
                });
            }
        }

        /// <summary>Premier clic : « sûr ? » ; second, dans les 4 secondes : la contestation part chez l'hôte.</summary>
        private void ContestClick(F.FlowView f)
        {
            F.GridV g = f?.grid;
            if (g == null || !g.canContest) return;
            if (Now - _contestConfirmAt >= ContestConfirmSecs)
            {
                _contestConfirmAt = Now;
                Sfx.Play("clic", 0.6f, 0.9f);
                Redraw();
                return;
            }
            _contestConfirmAt = -99f;
            Sfx.Play("accuse", 0.7f);
            DebugContestSent++;
            PlayFlow(FK.Contest);
        }

        // ------------------------------------------------------------------ la scène « Je conteste ! »

        /// <summary>
        /// L'avis « Je conteste ! » en scène, pour toute la table : sur fond de nuit, la carte du Chef à gauche (« a annoncé N pas »), la boule
        /// au milieu (le chiffre qu'elle lui avait montré), la carte de celui qui conteste à droite. Au bout d'une seconde et demie, le tampon
        /// tombe sur la carte du Chef : MENTEUR en rouge, ou VRAI en vert (et « −10 PV » sur la carte de celui qui contestait). Dessous, la phrase
        /// de l'avis qui dit la suite. Rend faux si ce n'est pas cet avis (ou sans les données de la contestation).
        /// </summary>
        private bool DrawContestCard(int seat, F.NoticeV n)
        {
            F.FlowView f = _noticeFlow;
            F.ContestV c = f?.grid?.contest;
            DebugContestCard = false;
            if (n == null || n.title != "Je conteste !" || c == null || f.seats == null) return false;
            F.SeatV chief = f.seats.FirstOrDefault(s => s.player == c.chief), by = f.seats.FirstOrDefault(s => s.player == c.by);
            if (chief == null || by == null) return false;
            DebugNoticeSceneId = "";
            int id = n.id;
            DebugContestCard = true; DebugContestBall = c.ball; DebugContestStamp = c.lied ? "MENTEUR" : "VRAI"; DebugContestStamped = false;
            Image veil = Img(_noticeLayer, "__aucun", "Voile"); veil.sprite = null;
            veil.color = ReportNight;
            PlaceTL(veil.rectTransform, -400, -400, StageW + 800, StageH + 800);
            veil.raycastTarget = true;
            Image rib = Img(_noticeLayer, "ruban_titre", "Ruban");
            Place(rib.rectTransform, 960, 92, 780, 84);
            rib.color = UiKit.Hex(0xe8573f);
            TextMeshProUGUI t = Txt(rib.rectTransform, "JE CONTESTE !", 32, UiKit.Cream, true, TextAlignmentOptions.Center, 7);
            Local(t.rectTransform, 0, -2, 640, 60);

            // « Tu contestes », jamais « Toi contestes » ; « du Chef, X », jamais « de Le Serpent » (7e passage)
            string chiefName = c.chief == seat ? "Tu" : chief.name, byName = c.by == seat ? "Tu" : by.name;
            string headText = c.by == seat ? "Tu contestes le chiffre du Chef, " + chief.name + "."
                : c.chief == seat ? by.name + " conteste ton chiffre de Chef."
                : by.name + " conteste le chiffre du Chef, " + chief.name + ".";
            TextMeshProUGUI head = Txt(_noticeLayer, headText + " La boule s'affiche pour toute la table.",
                24, UiKit.Cream, false, TextAlignmentOptions.Center);
            head.fontStyle = FontStyles.Italic;
            head.textWrappingMode = TextWrappingModes.Normal;
            head.enableAutoSizing = true; head.fontSizeMin = 15; head.fontSizeMax = 24;
            head.raycastTarget = false;
            Place(head.rectTransform, 960, 172, 1320, 40);

            // les deux cartes et la boule : centres y 440, cartes 230 × 359 (de y 260 à 620), boule de 320
            const float cw = 230f, ch = cw * 1.5625f, cy = 440f;
            RectTransform chiefCard = BigCard(_noticeLayer, FlipNamed(chief.classId), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, 520f, cy, cw, ch, -2f);
            BigCard(_noticeLayer, FlipNamed(by.classId), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, 1400f, cy, cw, ch, 2f);
            GridBall(_noticeLayer, 960f, cy - 10f, 320f, false, c.ball, false);
            void Caption(string small, string big, float x, Color bigColor)
            {
                TextMeshProUGUI s1 = Txt(_noticeLayer, small, 22, UiKit.Cream, false, TextAlignmentOptions.Center);
                s1.fontStyle = FontStyles.Italic; s1.raycastTarget = false;
                s1.textWrappingMode = TextWrappingModes.NoWrap; s1.enableAutoSizing = true; s1.fontSizeMin = 14; s1.fontSizeMax = 22;
                Place(s1.rectTransform, x, 662f, 380f, 30f);
                if (string.IsNullOrEmpty(big)) return;
                TextMeshProUGUI s2 = Txt(_noticeLayer, big, 44, bigColor, true, TextAlignmentOptions.Center, 4);
                s2.raycastTarget = false;
                Place(s2.rectTransform, x, 712f, 380f, 54f);
            }
            Caption(chiefName + (c.chief == seat ? " as annoncé" : " a annoncé"), Pas(c.said), 520f, UiKit.Cream);
            Caption(c.chief == seat ? "la boule te montrait" : "la boule lui montrait", Pas(c.ball), 960f, UiKit.Ochre);
            Caption(byName + (c.by == seat ? " contestes" : " conteste"), "", 1400f, UiKit.Cream);

            // le tampon sur la carte du Chef, et les PV perdus sur celle de celui qui contestait (s'il avait tort)
            RectTransform stamp = ContestStamp(c.lied ? "MENTEUR" : "VRAI", 520f, cy + 40f, c.lied ? ReportRed : ReportGreen);
            TextMeshProUGUI hurt = null;
            if (!c.lied)
            {
                hurt = Txt(_noticeLayer, "−" + f.grid.contestHurt + " PV", 44, ReportRed, true, TextAlignmentOptions.Center, 2);
                hurt.raycastTarget = false;
                Place(hurt.rectTransform, 1400f, 712f, 380f, 54f);
            }
            stamp.localScale = Vector3.zero;
            if (hurt != null) hurt.alpha = 0f;
            float t0 = Now;
            const float drop = 1.5f;
            Sfx.Play("vote_resultat", 0.6f, 1.1f);
            Sfx.Play("marteau", 0.8f, c.lied ? 0.85f : 1.1f, drop);
            _fezAnim.Add(now =>
            {
                if (stamp == null) return false;
                float k = now - t0 - drop;
                if (k < 0f) return true;
                // le tampon claque : il arrive grand et retombe à sa taille en quelques images
                float sc = k < 0.06f ? 1.7f : k < 0.12f ? 1.25f : k < 0.18f ? 1.06f : 1f;
                stamp.localScale = new Vector3(sc, sc, 1f);
                if (hurt != null) hurt.alpha = Mathf.Clamp01(k / 0.25f);
                DebugContestStamped = true;
                return k < 0.4f;
            });
            if (chiefCard != null && c.lied)
            {
                // le menteur : sa carte pâlit sous le tampon
                var cg = chiefCard.gameObject.AddComponent<CanvasGroup>();
                _fezAnim.Add(now => { if (cg == null) return false; float k = now - t0 - drop; cg.alpha = k < 0f ? 1f : Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(k / 0.4f)); return k < 0.4f; });
            }

            // la suite, en une phrase (la troisième ligne de l'avis)
            string verdict = n.lines != null && n.lines.Count >= 3 ? n.lines[2] : "";
            if (verdict.Length > 0) ReportVerdict(verdict, 840f);
            DebugNoticeSheet = new Rect(300f, 140f, 1320f, 760f);
            Image wordBack = Img(_noticeLayer, "__aucun", "Fond du mot"); wordBack.sprite = null;
            wordBack.color = ReportNight;
            Place(wordBack.rectTransform, 1846, 1028, 170, 34);
            wordBack.raycastTarget = false;
            SuiteTab(_noticeLayer, "suite", () => { _noticeSeen[seat] = id; ClearNotice(); });
            return true;
        }

        private static string Pas(int n) => n + " PAS";

        /// <summary>Un tampon encadré, penché, posé au centre (cx, cy) dans la couche des avis (comme celui du compte rendu, mais qu'on anime).</summary>
        private RectTransform ContestStamp(string word, float cx, float cy, Color c)
        {
            float w = Mathf.Max(190f, word.Length * 30f + 44f), h = 74f;
            RectTransform st = UiKit.Rect("Tampon " + word, _noticeLayer);
            Place(st, cx, cy, w, h);
            st.localEulerAngles = new Vector3(0, 0, 12f);
            Image back = Img(st, "__aucun", "Fond"); back.sprite = null;
            back.color = new Color(0.96f, 0.93f, 0.86f, 0.9f); back.raycastTarget = false;
            Local(back.rectTransform, 0, 0, w, h);
            void Edge(float x, float y, float ew, float eh) { Image e = Img(st, "__aucun", "Bord"); e.sprite = null; e.color = c; e.raycastTarget = false; Local(e.rectTransform, x, y, ew, eh); }
            Edge(0, -h * 0.5f, w, 6f); Edge(0, h * 0.5f, w, 6f); Edge(-w * 0.5f, 0, 6f, h); Edge(w * 0.5f, 0, 6f, h);
            TextMeshProUGUI tx = Txt(st, word, 40, c, true, TextAlignmentOptions.Center, 5);
            tx.margin = Vector4.zero; tx.raycastTarget = false;
            tx.enableAutoSizing = true; tx.fontSizeMin = 18; tx.fontSizeMax = 40;
            Local(tx.rectTransform, 0, 0, w - 22f, h - 12f);
            return st;
        }
    }
}
