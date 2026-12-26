using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Le Manchot : la machine à sous du hall du Carole Hotel (demande de Loïc du 10 décembre : « une machine à sous au Carole Hotel pour parier
    /// son argent »). Règles et tirage : Rules/Flow/ArcanaGame.Slot.cs ; le tirage se fait chez l'hôte, l'écran déroule les roues sur le résultat.
    /// Dans le hall : la petite machine debout contre le mur, à droite de Salem ; un clic, on s'en approche (_hotelView 3). Ses ampoules courent quand quelqu'un joue ;
    /// une cagnotte, un gros gain ou une morsure s'entend dans le hall et s'écrit en bas de l'écran.
    /// Devant la machine : le tableau des gains à gauche, la grande machine (on lui serre la main, c'est le levier, ou on clique TIRER LE BRAS),
    /// la feuille du tirage à droite ; le possédé seul voit « GLISSER UN LÉZARD » (une fois par partie).
    /// Images : Docs/maquette-vfx/manchotkit.js, découpées à leur place d'écran (la machine à (930, 188), échelle 1 ; celle du hall à (1811, 642),
    /// échelle 0,28). Bruits : Audio/outils/bruitages_manchot.py. Test au clic : lot J.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // les trois fenêtres des roues (150 x 204), la case d'un symbole, l'ordre des symboles sur chaque roue (SlotRules.Symbols : oeil, fez, terre, fiole, pain, lezard)
        private static readonly float[] SlotWinX = { 687f, 855f, 1023f };
        private const float SlotWinY = 562f, SlotWinW = 150f, SlotWinH = 204f, SlotCell = 150f;
        private static readonly int[][] SlotStrip = { new[] { 0, 1, 2, 3, 4, 5 }, new[] { 0, 3, 1, 5, 2, 4 }, new[] { 0, 4, 2, 5, 1, 3 } };
        // le déroulé d'un tirage, en secondes depuis le clic : la pièce tombe, le bras descend, les roues partent, s'arrêtent une à une
        private const float SlotLever = 0.12f, SlotSpinFrom = 0.42f, SlotFirstStop = 1.05f, SlotGap = 0.45f, SlotSuspense = 0.7f, SlotSettle = 0.3f, SlotGiveUp = 5f, SlotSpeed = 13f;
        // la bouche (les pièces en sortent), le haut du bac, le centre du compteur de la cagnotte, la fente à pièces
        private static readonly Vector2 SlotMouth = new Vector2(930f, 911f), SlotSlot = new Vector2(1148f, 818f);

        private float _slotPullAt = -99f;      // mon clic sur le bras (-99 : rien ne tourne)
        private int _slotPullFrom = -1;        // mon numéro de tirage au moment du clic
        private int _slotPlanned = -1;         // le tirage dont les arrêts et le bruit final sont programmés
        private float _slotResultAt = -99f, _slotReveal = -99f;
        private readonly float[] _slotStop = new float[3];
        private int[] _slotBefore = { 1, 0, 5 };   // ce que montraient mes roues avant le tirage
        private int _slotPotBefore = -1, _slotGoldBefore = -1;
        private bool _slotTailBefore;          // la queue du lézard dépassait au moment du clic : elle reste jusqu'à l'arrêt des roues
        private int _slotSeenSeat = -1, _slotSeenTable = -1, _slotSeenNews = -1, _slotSeenSerial = -1;
        private float _slotTableAt = -99f, _slotNewsAt = -99f;
        private string _slotNewsKind = "";

        /// <summary>Pour le test : la machine du hall est là ; tirages lancés depuis l'écran ; ce que montrent les roues ; le bouton du possédé ; la queue.</summary>
        public bool DebugSlotHall, DebugSlotRigButton, DebugSlotTail, DebugSlotScreen;
        public int DebugSlotPulls;
        public string DebugSlotReels = "";
        public string DebugSlotNews = "";      // la dernière nouvelle des autres écrite en bas de l'écran
        public bool DebugSlotRolling => SlotRolling(Now);
        public bool DebugSlotRevealed => _slotPlanned >= 0 && _slotResultAt > -50f && Now >= _slotReveal;

        private bool SlotRolling(float now) => _slotPullAt > -50f && (_slotResultAt < -50f ? now - _slotPullAt < SlotGiveUp : now < _slotReveal);

        /// <summary>On quitte l'hôtel : la prochaine visite repart sans rejouer les nouvelles d'avant.</summary>
        private void SlotLeave()
        {
            _slotSeenSeat = -1; _slotSeenTable = -1; _slotSeenNews = -1; _slotSeenSerial = -1;
            _slotPullAt = -99f; _slotResultAt = -99f;
        }

        /// <summary>Ce qui s'est passé à la machine depuis la dernière vue : quelqu'un d'autre a tiré (les ampoules courent), une nouvelle pour toute la table.</summary>
        private void SlotTrack(F.FlowView f)
        {
            F.SlotV s = f.hotel.slot;
            int me = _v != null ? _v.playerId : -1;
            // un autre siège à l'écran (essais à plusieurs sièges sur un PC) : rien de ce qui tournait chez l'autre ne continue ici
            if (_slotSeenSeat != me) { _slotPullAt = -99f; _slotResultAt = -99f; _slotPlanned = -1; _slotTailBefore = false; _slotPotBefore = -1; _slotGoldBefore = -1; }
            if (_slotSeenSeat != me || _slotSeenTable < 0)
            {
                _slotSeenSeat = me; _slotSeenTable = s.tablePulls; _slotSeenNews = s.newsSerial; _slotSeenSerial = s.serial;
                return;
            }
            int mine = Mathf.Max(0, s.serial - _slotSeenSerial);
            if (s.tablePulls - _slotSeenTable > mine)
            {
                _slotTableAt = Now;
                if (_hotelView == 0) Sfx.Play("manchot_roues", 0.22f);
            }
            if (s.newsSerial > _slotSeenNews && s.newsPlayer != me && !string.IsNullOrEmpty(s.news))
            {
                _slotNewsAt = Now; _slotNewsKind = s.newsKind;
                Sfx.Play(s.newsKind == "cagnotte" ? "manchot_cagnotte" : s.newsKind == "gain" ? "manchot_gain" : "manchot_lezard", s.newsKind == "gain" ? 0.4f : 0.55f);
                if (!Narrator.Showing) { BottomStrip(s.news, 6f, null, ref _whisperRt); _whisperAt = Time.realtimeSinceStartup; DebugSlotNews = s.news; }
            }
            _slotSeenTable = s.tablePulls; _slotSeenNews = s.newsSerial; _slotSeenSerial = s.serial;
        }

        // ------------------------------------------------------------------ dans le hall

        /// <summary>La petite machine debout contre le mur, à droite de Salem, derrière le bout du comptoir. Un clic : on s'en approche.</summary>
        private void SlotHall(F.FlowView f)
        {
            DebugSlotHall = false;
            F.SlotV s = f.hotel?.slot;
            if (s == null || !s.open) return;
            SlotTrack(f);
            RectTransform box = UiKit.Rect("Le Manchot (hall)", _phase);
            PlaceTL(box, 0, 0, StageW, StageH);
            // Debout contre le mur, à droite de la carte de Salem, sa base sur la ligne du sol (y 648), à 90 % des pièces découpées (234 x 262).
            // Vu au PC le 10 déc. : posée devant le bout du comptoir, elle mordait la plaque LE BAZAR DE SALEM et touchait la languette « repartir ».
            // Ici (x 1715 à 1914, y 424 à 647) elle laisse 25 px à la carte de Salem, 17 au carton « Tout a un prix », 10 au comptoir,
            // 72 au tableau des clés, 76 à l'applique, 86 à la plaque et 240 à la languette.
            const float k = 0.9f, x0 = 1915f - 234f * k, y0 = 648f - 256f * k, w = 234f * k, h = 262f * k;
            Image body = ToyPiece(box, "manchot_petit", x0, y0, w, h);
            if (body == null) { Destroy(box.gameObject); return; }
            DebugSlotHall = true;
            Image la = ToyPiece(box, "manchot_petit_feux_a", x0, y0, w, h);
            Image lb = ToyPiece(box, "manchot_petit_feux_b", x0, y0, w, h);
            Image eye = ToyPiece(box, "manchot_petit_oeil", x0, y0, w, h);
            Image rep = ToyPiece(box, "manchot_petit_reptile", x0, y0, w, h);
            DebugSlotTail = s.tail && ToyPiece(box, "manchot_petit_queue", x0, y0, w, h) != null;
            // le bras : l'épaule à (x0 + 218 k, y0 + 159,4 k), soit (1901, 561) ; il descend quand quelqu'un tire
            Image arm = ToyPiece(box, "manchot_petit_bras", x0 + 194f * k, y0 + 59.4f * k, 44f * k, 110f * k, 24f / 44f, 100f / 110f);
            ToyPiece(box, "manchot_petit_rotule", x0, y0, w, h);
            // la zone à cliquer : la caisse et le bras seulement, pas l'aile (x 1740 à 1911, y 434 à 641)
            Image hit = Img(box, "__aucun", "Zone du Manchot");
            hit.sprite = null; hit.color = new Color(1f, 1f, 1f, 0f);
            Place(hit.rectTransform, x0 + 135f * k, y0 + 133f * k, 190f * k, 230f * k);
            bool can = !f.hotel.ready;
            if (can)
            {
                MakeClickable(hit, () => { _hotelView = 3; Redraw(); });
                HoverLift.Add(hit, box, new Vector2(0f, -4f));
            }
            _mapAnim.Add((now, st) =>
            {
                if (box == null) return;
                bool table = now - _slotTableAt < 2.6f, news = now - _slotNewsAt < 4.5f;
                bool jackpot = news && _slotNewsKind == "cagnotte", bite = now - _slotNewsAt < 2.6f && (_slotNewsKind == "lezard" || _slotNewsKind == "piege");
                SlotLights(la, lb, now, table || (news && _slotNewsKind == "gain"), jackpot);
                if (eye != null) eye.color = new Color(1f, 1f, 1f, jackpot ? SlotFade(now - _slotNewsAt, 4.5f) : 0f);
                if (rep != null) rep.color = new Color(1f, 1f, 1f, bite ? SlotFade(now - _slotNewsAt, 2.6f) : 0f);
                if (arm != null) arm.rectTransform.localScale = new Vector3(1f, SlotArm(now - _slotTableAt), 1f);
            });
        }

        // ------------------------------------------------------------------ devant la machine

        private void DrawSlot(F.FlowView f)
        {
            F.SlotV s = f.hotel.slot;
            DebugSlotScreen = false; DebugSlotRigButton = false; DebugSlotTail = false;
            if (s == null || !s.open) { _hotelView = 0; return; }
            SlotTrack(f);
            DebugSlotScreen = true;
            if (!SceneBack(_phase, "manchot_coin")) PaperVeil(_phase, 0.93f, 66f);
            float now = Now;

            // le tirage en cours : le résultat vient d'arriver, on programme les trois arrêts et le bruit de la fin
            int[] reels = s.reels != null && s.reels.Length == 3 ? s.reels : _slotBefore;
            if (_slotPullAt > -50f && s.serial > _slotPullFrom && _slotPlanned != s.serial)
            {
                _slotPlanned = s.serial;
                _slotResultAt = now;
                float t0 = Mathf.Max(_slotPullAt + SlotFirstStop, now + 0.35f);
                bool near = reels[0] == reels[1];
                for (int i = 0; i < 3; i++) _slotStop[i] = t0 + SlotGap * i + (i == 2 && near ? SlotSuspense : 0f);
                _slotReveal = _slotStop[2] + 0.18f;
                for (int i = 0; i < 3; i++) Sfx.Play("manchot_arret", 0.8f, 1f + 0.05f * i, _slotStop[i] - now);
                Sfx.Play(SlotSound(s.outcome), s.outcome == "rien" ? 0.6f : 0.85f, 1f, _slotReveal - now);
            }
            bool animated = _slotPlanned == s.serial && _slotPullAt > -50f;   // ce tirage-ci s'est déroulé sous mes yeux
            bool rolling = SlotRolling(now);

            RectTransform box = UiKit.Rect("Le Manchot", _phase);
            PlaceTL(box, 0, 0, StageW, StageH);
            RectTransform cab = UiKit.Rect("Caisse", box);    // tout ce qui tremble avec la machine
            PlaceTL(cab, 0, 0, StageW, StageH);
            ToyPiece(cab, "manchot_corps", 480, 180, 900, 900);

            // les roues : trois cases par fenêtre, qui défilent (floues) puis tombent en place
            var cells = new Image[3, 3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform win = UiKit.Rect("Roue " + (i + 1), cab);
                PlaceTL(win, SlotWinX[i], SlotWinY, SlotWinW, SlotWinH);
                win.gameObject.AddComponent<RectMask2D>();
                for (int j = 0; j < 3; j++)
                {
                    Image c = Img(win, "manchot_oeil", "Case " + j);
                    c.color = Color.white;
                    Local(c.rectTransform, 0f, 0f, SlotCell, SlotCell);
                    cells[i, j] = c;
                }
            }
            ToyPiece(cab, "manchot_vitre", 680, 556, 500, 216);
            Image la = ToyPiece(cab, "manchot_feux_a", 600, 240, 660, 240);
            Image lb = ToyPiece(cab, "manchot_feux_b", 600, 240, 660, 240);
            Image eyeOpen = ToyPiece(cab, "manchot_oeil_ouvert", 480, 180, 900, 580);
            Image eyeRep = ToyPiece(cab, "manchot_oeil_reptile", 480, 180, 900, 580);
            Image halo = ToyPiece(cab, "manchot_aureole", 796, 186, 268, 74);
            bool tailLeft = !s.tail && _slotTailBefore && animated;   // mon tirage a réveillé le lézard : sa queue reste jusqu'à l'arrêt des roues
            Image tail = s.tail || tailLeft ? ToyPiece(cab, "manchot_queue", 1010, 907, 76, 86, 10f / 76f, 10f / 86f) : null;
            DebugSlotTail = s.tail && tail != null;

            // ce qui sort de la bouche : des pièces, une fiole, une tartine, le lézard
            int nCoins = !animated ? 0 : s.outcome == "cagnotte" ? 16 : s.outcome == "fez" ? 7 : s.outcome == "terre" ? 5 : s.outcome == "paire" ? 1 : s.outcome == "fiole" && s.gold > 0 ? 3 : 0;
            var coins = new Image[nCoins];
            for (int k = 0; k < nCoins; k++) { coins[k] = Img(cab, "jouet_piece", "Pièce"); coins[k].color = new Color(1f, 1f, 1f, 0f); Place(coins[k].rectTransform, SlotMouth.x, SlotMouth.y, 38f, 38f); }
            string popId = !animated ? null : s.outcome == "pain" ? "manchot_pain_seul" : s.outcome == "fiole" && s.gold == 0 ? "manchot_fiole_seul" : null;
            Image pop = popId != null ? Img(cab, popId, "Ce qui sort") : null;
            if (pop != null) { pop.color = new Color(1f, 1f, 1f, 0f); Place(pop.rectTransform, SlotMouth.x, SlotMouth.y, 110f, 110f); }
            bool bite = animated && (s.outcome == "lezard" || s.outcome == "piege");
            Image beast = bite ? ToyPiece(cab, "manchot_bete", SlotMouth.x - 300f, SlotMouth.y - 110f, 310, 200, 300f / 310f, 110f / 200f) : null;
            if (beast != null) beast.color = new Color(1f, 1f, 1f, 0f);
            // la pièce qu'on glisse dans la fente, au clic
            Image coinIn = Img(cab, "jouet_piece", "Ma pièce");
            coinIn.color = new Color(1f, 1f, 1f, 0f);
            Place(coinIn.rectTransform, SlotSlot.x, SlotSlot.y, 34f, 34f);

            // le bras : on lui serre la main. L'épaule (le pivot) est à (1262, 736).
            Image arm = ToyPiece(cab, "manchot_bras", 1182, 391, 150, 360, 80f / 150f, 345f / 360f);
            ToyPiece(cab, "manchot_rotule", 1232, 706, 60, 60);
            bool canPull = !f.hotel.ready && s.pullsLeft > 0 && f.gold >= s.stake;   // et les roues à l'arrêt (vu image par image)
            if (arm != null)
            {
                Image grip = Img(cab, "__aucun", "Main du Manchot");
                grip.sprite = null; grip.color = new Color(1f, 1f, 1f, 0f);
                Place(grip.rectTransform, 1252f, 570f, 110f, 360f);
                if (canPull) { MakeClickable(grip, () => SlotPull(f)); HoverLift.Add(grip, arm.rectTransform, new Vector2(0f, -6f)); }
            }

            // le compteur de la cagnotte et la mise, écrits sur la machine (avant la fin du tirage : la cagnotte d'avant, pour ne rien gâcher)
            int potShown = rolling && _slotPotBefore >= 0 ? _slotPotBefore : s.pot;
            TextMeshProUGUI pot = Txt(cab, potShown.ToString(), 38, UiKit.Ochre, true, TextAlignmentOptions.Center, 4);
            Place(pot.rectTransform, 992f, 516f, 150f, 46f);
            TextMeshProUGUI stake = Txt(cab, s.stake.ToString(), 17, UiKit.Ink, true);
            Place(stake.rectTransform, 1148f, 847f, 60f, 22f);

            // le titre et la languette du retour (comme au bazar)
            HotelSign("Le Manchot", 560f);

            SlotPayTable(s);
            SlotSheet(f, s, rolling, animated);

            // le bouton, et pour le possédé seul, le lézard
            string label = f.hotel.ready ? "TU REPARS" : s.pullsLeft <= 0 ? "IL DORT JUSQU'AU PROCHAIN PASSAGE" : f.gold < s.stake ? "PAS ASSEZ DE PIÈCES" : "TIRER LE BRAS  ·  " + s.stake;
            Button pull = KitButton(_phase, "bouton_jaune", label, 1635, 690, 420, 86, label.Length > 22 ? 19 : 28, UiKit.Ink, () => SlotPull(f));
            pull.interactable = canPull && !rolling;
            if (label.Length > 22 && pull.GetComponentInChildren<TextMeshProUGUI>() is TextMeshProUGUI pl)
            {
                // « IL DORT JUSQU'AU PROCHAIN PASSAGE » dépassait du bouton des deux côtés : sur deux lignes, dans le cadre
                pl.textWrappingMode = TextWrappingModes.Normal;
                pl.margin = new Vector4(26f, 4f, 30f, 12f);
                pl.enableAutoSizing = true; pl.fontSizeMin = 12f; pl.fontSizeMax = 20f;
            }
            Button rig = null;
            if (s.canRig && !f.hotel.ready)
            {
                DebugSlotRigButton = true;
                rig = KitButton(_phase, "bouton_sombre", "GLISSER UN LÉZARD", 1635, 820, 360, 60, 21, UiKit.Cream, () =>
                {
                    Sfx.Play("manchot_lezard", 0.35f, 1.2f);
                    PlayFlow(FK.SlotRig);
                });
                rig.interactable = !rolling;
                TextMeshProUGUI why = Txt(_phase, "Une fois par partie, en secret : le prochain qui tire le bras se fait mordre. Le bout de sa queue dépasse : celui qui regarde bien le voit.", 17, UiKit.Cream, false);
                why.fontStyle = FontStyles.Italic;
                why.textWrappingMode = TextWrappingModes.Normal;
                Place(why.rectTransform, 1635, 892, 440, 50);
            }

            // la vie de la machine, image par image (le tremblement s'ajoute à la place de la caisse, posée au centre de l'écran)
            float slotWait = _slotPullAt;
            Vector2 cabAt = cab.anchoredPosition;
            _mapAnim.Add((t, st) =>
            {
                if (cab == null) return;
                SlotReels(cells, reels, t);
                bool turning = SlotRolling(t);
                if (pull != null) pull.interactable = canPull && !turning;
                if (rig != null) rig.interactable = !turning;
                int potNow = turning && _slotPotBefore >= 0 ? _slotPotBefore : s.pot;
                if (potNow != potShown) { potShown = potNow; pot.text = potNow.ToString(); }
                if (tailLeft && tail != null) tail.color = new Color(1f, 1f, 1f, t < _slotReveal ? 1f : 0f);
                float since = t - _slotReveal;
                bool shown = animated && t >= _slotReveal;
                bool jackpot = shown && s.outcome == "cagnotte" && since < 4.5f;
                bool gain = shown && (s.outcome == "fez" || s.outcome == "terre" || s.outcome == "fiole" || s.outcome == "pain") && since < 2.5f;
                SlotLights(la, lb, t, SlotRolling(t) || gain || t - _slotTableAt < 2.6f, jackpot);
                if (eyeOpen != null) eyeOpen.color = new Color(1f, 1f, 1f, jackpot ? SlotFade(since, 4.5f) : 0f);
                if (eyeRep != null) eyeRep.color = new Color(1f, 1f, 1f, shown && bite && since < 2.6f ? SlotFade(since, 2.6f) : 0f);
                if (halo != null) halo.rectTransform.anchoredPosition = new Vector2(796f + 134f, -(186f + 37f) + 4f * Mathf.Sin(t * 1.7f) + (jackpot ? 8f * Mathf.Abs(Mathf.Sin(since * 9f)) : 0f));
                if (tail != null) tail.rectTransform.localEulerAngles = new Vector3(0f, 0f, 6f * Mathf.Sin(t * 2.3f));
                if (arm != null) arm.rectTransform.localScale = new Vector3(1f, SlotArm(t - slotWait - SlotLever), 1f);
                // la pièce part du bouton et tombe dans la fente
                float tc = t - slotWait;
                if (tc >= 0f && tc < 0.32f)
                {
                    float u = tc / 0.32f;
                    Vector2 a = new Vector2(1635f, 690f), p = Vector2.Lerp(a, SlotSlot, u) + new Vector2(0f, -120f * Mathf.Sin(u * Mathf.PI));
                    coinIn.rectTransform.anchoredPosition = new Vector2(p.x, -p.y);
                    coinIn.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.55f, u);
                    coinIn.color = Color.white;
                }
                else coinIn.color = new Color(1f, 1f, 1f, 0f);
                // ce qui sort de la bouche
                for (int k = 0; k < coins.Length; k++)
                {
                    float tk = since - 0.06f * k;
                    if (!shown || tk < 0f || tk > 4f) { coins[k].color = new Color(1f, 1f, 1f, 0f); continue; }
                    float u = Mathf.Clamp01(tk / 0.45f), side = ((k * 7) % 11 - 5) / 5f;
                    Vector2 land = new Vector2(SlotMouth.x + side * 110f, 950f + ((k * 5) % 3) * 6f);
                    Vector2 p = Vector2.Lerp(SlotMouth, land, u) + new Vector2(0f, -70f * Mathf.Sin(u * Mathf.PI));
                    coins[k].rectTransform.anchoredPosition = new Vector2(p.x, -p.y);
                    coins[k].rectTransform.localEulerAngles = new Vector3(0f, 0f, (1f - u) * 360f * (k % 2 == 0 ? 1f : -1f));
                    coins[k].color = new Color(1f, 1f, 1f, tk < 3.4f ? 1f : 1f - (tk - 3.4f) / 0.6f);
                }
                if (pop != null)
                {
                    float u = Mathf.Clamp01(since / 2.2f);
                    pop.color = new Color(1f, 1f, 1f, !shown ? 0f : u < 0.75f ? 1f : 1f - (u - 0.75f) / 0.25f);
                    pop.rectTransform.anchoredPosition = new Vector2(SlotMouth.x, -(SlotMouth.y - 160f * Mathf.Sqrt(u)));
                    pop.rectTransform.localScale = Vector3.one * (0.4f + 0.6f * Mathf.Clamp01(u * 4f));
                }
                if (beast != null)
                {
                    // le lézard jaillit, claque, reste un instant, puis rentre dans la machine
                    float k = !shown ? -1f : since;
                    float sc = k < 0f || k > 1.8f ? 0f : k < 0.14f ? Mathf.Lerp(0.25f, 1.25f, k / 0.14f) : k < 0.3f ? Mathf.Lerp(1.25f, 1f, (k - 0.14f) / 0.16f) : k < 1.3f ? 1f : Mathf.Lerp(1f, 0.25f, (k - 1.3f) / 0.5f);
                    beast.color = new Color(1f, 1f, 1f, sc > 0f ? (k < 1.3f ? 1f : 1f - (k - 1.3f) / 0.5f) : 0f);
                    beast.rectTransform.localScale = Vector3.one * Mathf.Max(0.01f, sc);
                }
                // la machine tremble : un peu pendant que les roues tournent, fort quand le lézard mord ou que la cagnotte tombe
                float amp = SlotRolling(t) && t - slotWait > SlotSpinFrom ? 1.2f : 0f;
                if (shown && bite && since < 0.5f) amp = 7f * (1f - since / 0.5f);
                if (jackpot && since < 1.5f) amp = 4f * (1f - since / 1.5f);
                if (shown && s.outcome == "rien" && since < 0.35f) amp = 2f;
                cab.anchoredPosition = cabAt + (amp > 0f ? new Vector2(amp * Mathf.Sin(t * 61f), amp * 0.6f * Mathf.Sin(t * 47f)) : Vector2.zero);
            });
        }

        /// <summary>Le tableau des gains, peint à gauche : sept lignes de 58 (la première commence à y 388), les icônes à x 110, 160, 210.</summary>
        private void SlotPayTable(F.SlotV s)
        {
            string[][] rows =
            {
                new[] { "oeil", "oeil", "oeil", "la cagnotte : " + s.pot },   // 250 pièces, le prix du Diable de la chambre 145 (13 décembre)
                new[] { "fez", "fez", "fez", s.fezGold + " pièces" },
                new[] { "terre", "terre", "terre", s.terreGold + " pièces" },
                new[] { "fiole", "fiole", "fiole", "une fiole" },
                new[] { "pain", "pain", "pain", "+" + s.painHp + " PV" },
                new[] { "lezard", "lezard", "lezard", "il mord : −" + s.lezardHp + " PV" },
                new[] { "fez", "fez", null, "deux pareils : ta pièce revient" },
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float cy = 388f + 58f * (i + 0.5f);
                for (int j = 0; j < 3; j++)
                {
                    if (rows[i][j] == null) continue;
                    Image ic = Img(_phase, "manchot_" + rows[i][j] + "_seul", "Gain " + rows[i][j]);
                    ic.color = Color.white;
                    Place(ic.rectTransform, 110f + 50f * j, cy, 52f, 52f);
                }
                Color c = i == 5 ? UiKit.Red : i == 4 ? UiKit.Green : UiKit.Ink;
                TextMeshProUGUI t = Txt(_phase, rows[i][3], i == 6 ? 19 : 23, c, true);
                // une seule ligne par gain (deux touchaient les filets du tableau) ; la dernière en prend deux, égales
                t.textWrappingMode = i == 6 ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
                float wide = i == 6 ? EvenText(t, rows[i][3], 19f, 236f, 54f) + 6f : 214f;
                t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = i == 6 ? 19 : 23;
                // dans le cadre (papier de x 60 à 470) ; la dernière ligne n'a que deux icônes, son texte part plus à gauche
                Place(t.rectTransform, i == 6 ? 322f : 347f, cy, wide, 54f);
            }
            TextMeshProUGUI foot = Txt(_phase, "Sinon, il garde ta pièce.", 17, UiKit.Ink, false);
            foot.fontStyle = FontStyles.Italic;
            foot.textWrappingMode = TextWrappingModes.Normal;
            Place(foot.rectTransform, 264f, 824f, 390f, 48f);
        }

        /// <summary>La feuille du tirage, punaisée à droite (x 1404 à 1866, y 262 à 612) : ce que le Manchot vient de faire, mes tirages, mes pièces.</summary>
        private void SlotSheet(F.FlowView f, F.SlotV s, bool rolling, bool animated)
        {
            TextMeshProUGUI head = Txt(_phase, "TON TIRAGE", 24, UiKit.Ink, true, TextAlignmentOptions.Center, 5);
            Place(head.rectTransform, 1635f, 306f, 400f, 36f);
            string text = s.serial == 0 ? "Glisse une pièce et serre-lui la main. Trois yeux, et il te donne la cagnotte : " + s.pot + " pièces." : s.text;
            TextMeshProUGUI body = Txt(_phase, text, 24, UiKit.Ink, false);
            body.textWrappingMode = TextWrappingModes.Normal;
            float bodyW = EvenText(body, text, 24f, 410f, 120f) + 6f;
            body.enableAutoSizing = true; body.fontSizeMin = 16; body.fontSizeMax = 24;
            Place(body.rectTransform, 1635f, 404f, bodyW, 120f);
            string g = s.serial == 0 ? "" : s.outcome == "paire" ? "ta pièce revient" : s.hp < 0 ? "−" + (-s.hp) + " PV" : s.outcome == "cagnotte" || s.gold > 0 ? "+" + s.gold + " pièces" : s.hp > 0 ? "+" + s.hp + " PV" : s.outcome == "fiole" ? "une fiole" : "";
            Color gc = s.hp < 0 ? UiKit.Red : s.outcome == "paire" ? UiKit.Muted : UiKit.Green;
            TextMeshProUGUI gain = Txt(_phase, g, s.outcome == "paire" ? 28 : 40, gc, true);
            Place(gain.rectTransform, 1635f, 498f, 410f, 54f);
            TextMeshProUGUI wait = Txt(_phase, "Les roues tournent…", 26, UiKit.Ink, false);
            wait.fontStyle = FontStyles.Italic;
            Place(wait.rectTransform, 1635f, 430f, 410f, 60f);
            TextMeshProUGUI left = Txt(_phase, "Tirages : " + s.pullsLeft + " sur " + s.pullsMax, 21, UiKit.Ink, false);
            Place(left.rectTransform, 1535f, 566f, 200f, 30f);
            TextMeshProUGUI purse = Txt(_phase, "Tu as " + f.gold + " pièces", 21, UiKit.Ink, false);
            Place(purse.rectTransform, 1743f, 566f, 212f, 30f);
            // plus longs que le français, ces deux comptes sortaient de la feuille
            foreach (TextMeshProUGUI n in new[] { left, purse }) { n.textWrappingMode = TextWrappingModes.NoWrap; n.enableAutoSizing = true; n.fontSizeMin = 14; n.fontSizeMax = 21; }
            int goldNow = f.gold, goldBefore = _slotGoldBefore, purseShown = f.gold;
            _mapAnim.Add((t, st) =>
            {
                if (body == null) return;
                bool hide = SlotRolling(t) && (animated || _slotResultAt < -50f);
                body.alpha = hide ? 0f : 1f;
                gain.alpha = hide ? 0f : 1f;
                wait.alpha = hide ? 1f : 0f;
                int pv = hide && goldBefore >= 0 ? goldBefore : goldNow;
                if (pv != purseShown) { purseShown = pv; purse.text = "Tu as " + pv + " pièces"; }
                if (!hide && animated && t - _slotReveal < 0.5f) gain.rectTransform.localScale = Vector3.one * (1f + 0.35f * (1f - (t - _slotReveal) / 0.5f));
                else gain.rectTransform.localScale = Vector3.one;
            });
        }

        /// <summary>Je tire le bras : la pièce tombe, le bras descend, les roues partent. Le résultat arrive de l'hôte ; l'écran s'arrête dessus.</summary>
        private void SlotPull(F.FlowView f)
        {
            F.SlotV s = f.hotel.slot;
            if (SlotRolling(Now) || f.hotel.ready || s.pullsLeft <= 0 || f.gold < s.stake) return;
            DebugSlotPulls++;
            _slotBefore = s.reels != null && s.reels.Length == 3 ? s.reels.ToArray() : _slotBefore;
            _slotPotBefore = s.pot;
            _slotGoldBefore = f.gold - s.stake;
            _slotTailBefore = s.tail;
            _slotPullAt = Now; _slotPullFrom = s.serial; _slotResultAt = -99f; _slotReveal = -99f;
            Sfx.Play("manchot_piece", 0.8f);
            Sfx.Play("manchot_levier", 0.9f, 1f, SlotLever);
            Sfx.Play("manchot_roues", 0.55f, 1f, SlotSpinFrom);
            PlayFlow(FK.SlotPull);
            Redraw();
        }

        /// <summary>Les trois roues à l'instant t : à l'arrêt sur leur symbole, floues quand elles filent, qui tombent en place à l'arrêt.</summary>
        private void SlotReels(Image[,] cells, int[] final, float t)
        {
            var sb = new System.Text.StringBuilder();
            float spin0 = _slotPullAt + SlotSpinFrom;
            for (int i = 0; i < 3; i++)
            {
                int[] strip = SlotStrip[i];
                bool known = _slotResultAt > -50f, gaveUp = !known && t - _slotPullAt > SlotGiveUp;
                bool moving = _slotPullAt > -50f && t >= spin0 && !gaveUp && (!known || t < _slotStop[i]);
                int show = (!known && _slotPullAt > -50f) || (known && t < _slotStop[i] && _slotPullAt > -50f) ? _slotBefore[i] : final[i];
                if (gaveUp) show = _slotBefore[i];
                if (moving)
                {
                    float p = System.Array.IndexOf(strip, _slotBefore[i]) + (t - spin0) * SlotSpeed;
                    int n = Mathf.FloorToInt(p);
                    float off = (p - n) * SlotCell;
                    for (int j = 0; j < 3; j++)
                    {
                        int id = strip[Mod(n + 1 - j, 6)];
                        SlotCellSet(cells[i, j], id, true, off + (j - 1) * SlotCell);
                    }
                    sb.Append('~');
                }
                else
                {
                    int m = System.Array.IndexOf(strip, show);
                    float y = known && _slotPullAt > -50f ? SlotBounce((t - _slotStop[i]) / SlotSettle) : 0f;
                    for (int j = 0; j < 3; j++) SlotCellSet(cells[i, j], strip[Mod(m + 1 - j, 6)], false, y + (j - 1) * SlotCell);
                    sb.Append(F.SlotRules.Symbols[show]);
                }
                if (i < 2) sb.Append(',');
            }
            DebugSlotReels = sb.ToString();
        }

        private void SlotCellSet(Image c, int id, bool blur, float y)
        {
            if (c == null) return;
            string name = "manchot_" + F.SlotRules.Symbols[Mod(id, 6)] + (blur ? "_flou" : "");
            if (c.sprite == null || c.sprite.name != name) { Sprite sp = _art != null ? _art.Ui(name) : null; if (sp != null) c.sprite = sp; }
            c.rectTransform.anchoredPosition = new Vector2(0f, -y);
        }

        private static int Mod(int a, int n) => ((a % n) + n) % n;

        /// <summary>Une roue qui s'arrête : la case tombe d'en haut, dépasse un peu, revient (u de 0 à 1 ; décalage vers le bas en pixels).</summary>
        private static float SlotBounce(float u)
        {
            if (u >= 1f || u < 0f) return 0f;
            if (u < 0.4f) { float a = u / 0.4f; return Mathf.Lerp(-80f, 16f, a * a); }
            float b = (u - 0.4f) / 0.6f;
            return 16f * (1f - b) * Mathf.Cos(b * Mathf.PI * 2f);
        }

        /// <summary>Le bras-levier : 1 levé, -0,85 tiré à fond vers nous (l'image se retourne autour de l'épaule), puis il remonte avec un rebond. t en secondes.</summary>
        private static float SlotArm(float t)
        {
            if (t < 0f || t > 1.05f) return 1f;
            if (t < 0.25f) { float u = t / 0.25f; return Mathf.Lerp(1f, -0.85f, u * u); }
            if (t < 0.42f) return -0.85f;
            float v = (t - 0.42f) / 0.63f;
            return Mathf.Lerp(-0.85f, 1f, 1f - Mathf.Pow(1f - v, 3f)) + 0.08f * Mathf.Sin(v * Mathf.PI * 3f) * (1f - v);
        }

        /// <summary>Un calque qui apparaît vite, reste, puis s'efface sur la dernière demi-seconde de sa durée.</summary>
        private static float SlotFade(float t, float life)
        {
            if (t < 0f || t > life) return 0f;
            return Mathf.Min(1f, t / 0.15f) * Mathf.Clamp01((life - t) / 0.5f);
        }

        /// <summary>Les ampoules : au repos, une sur deux, lentement ; vite quand on joue ; toutes ensemble pour la cagnotte.</summary>
        private static void SlotLights(Image a, Image b, float t, bool fast, bool all)
        {
            if (a == null || b == null) return;
            float pa, pb;
            if (all) { bool on = (t * 8f) % 2f < 1f; pa = pb = on ? 1f : 0.2f; }
            else
            {
                bool first = (t * (fast ? 6f : 0.8f)) % 2f < 1f;
                pa = first ? (fast ? 1f : 0.85f) : 0.1f;
                pb = first ? 0.1f : (fast ? 1f : 0.85f);
            }
            a.color = new Color(1f, 1f, 1f, pa); b.color = new Color(1f, 1f, 1f, pb);
        }

        private static string SlotSound(string outcome)
        {
            switch (outcome)
            {
                case "cagnotte": return "manchot_cagnotte";
                case "fez": case "terre": case "fiole": case "pain": return "manchot_gain";
                case "paire": return "manchot_paire";
                case "lezard": case "piege": return "manchot_lezard";
                default: return "manchot_rien";
            }
        }
    }
}
