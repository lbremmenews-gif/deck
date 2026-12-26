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
    /// Les écrans de la partie complète (PlayerView.flow) : bandeau avec la Dîme et l'argent, carte du chapitre votée à main levée,
    /// souvenirs, événements votés (et le Marteau), Carole Hotel et son comptoir, tribunal, combat final avec Melchisédech tenu par le possédé,
    /// comptes rendus, onglet sombre du possédé, écran de fin. Toujours dans la DA : papier crème, encre, aplats, pas de 1/12 s.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private RectTransform _noticeLayer;
        private readonly Dictionary<int, int> _noticeSeen = new Dictionary<int, int>();
        private int _noticeShownId = -1, _noticeShownSeat = -1;
        private TextMeshProUGUI _goldT;
        private RectTransform _goldRt, _secretTab, _finalRt;
        /// <summary>La consigne du révélé (le duel de la Révélation) : cachée tant qu'une annonce passe en haut (TickFez).</summary>
        private RectTransform _bossCapRt;
        private TextMeshProUGUI _vocalT;
        private string _vocalKey = "";
        private float _vocalEnd;
        private int _pendingBuy = -1, _hammerTarget = -1;
        private bool _rewardSeen;
        private readonly List<Action<float, float>> _mapAnim = new List<Action<float, float>>();

        private F.FlowView Flow => _v != null && _v.hasFlow ? _v.flow : null;
        private bool IAmBoss => Flow != null && _v.phase == "Combat" && Flow.combat.final && Flow.combat.iAmBoss;

        private void PlayFlow(FK kind, int a = -1, int b = -1, int c = -1)
        {
            if (_v == null) return;
            Emit(PlayerIntent.Flow(_v.playerId, kind, a, b, c));
        }

        /// <summary>Tests : appels du bouton de fin du tour, son état et son texte.</summary>
        public int DebugEndTurnCalls;
        public bool DebugEndInteractable => _endBtn != null && _endBtn.interactable;
        public string DebugEndText => _endT != null ? _endT.text : "";
        private void OnEndTurn()
        {
            DebugEndTurnCalls++;
            DropTipOf(_endRt);
            if (IAmBoss) { CancelAim(); PlayFlow(FK.BossCommit); return; }
            if (CanTakeBack(_v))
            {
                // un double clic sur « FIN DU TOUR » ne doit pas rendre le tour aussitôt
                if (Time.unscaledTime - _endAt < 0.6f) return;
                PlayFlow(FK.ResumeTurn);
                return;
            }
            _endAt = Time.unscaledTime;
            Send(IntentKind.EndTurn);
        }

        private float _endAt = -10f;
        private GameObject _endCap;
        /// <summary>
        /// Retour des bêta-testeurs de la bêta 9 : « ajoute une option où on peut s'enlever du ready, sinon on est lock ». Mon tour est fini,
        /// mais un autre héros joue encore : je peux le reprendre (la règle dit quand : canResume).
        /// </summary>
        private static bool CanTakeBack(PlayerView v) =>
            v != null && v.endedTurn && !v.downed && v.phase == "Combat" && v.hasFlow && v.flow != null && v.flow.combat != null && v.flow.combat.canResume;

        private void Redraw()
        {
            _phaseSignature = "";
            DrawPhase(_v);
        }

        private static string FlowType(string kind)
        {
            switch (kind)
            {
                case "attaque": return "Attaque";
                case "parade": return "Parade";
                case "pouvoir": return "Pouvoir";
                case "boss": return "Melchisedec";
                default: return "Malédiction";
            }
        }

        private string SeatName(int player)
        {
            F.SeatV s = Flow?.seats.FirstOrDefault(x => x.player == player);
            return s != null ? s.name : "?";
        }

        private string SeatClass(int player)
        {
            F.SeatV s = Flow?.seats.FirstOrDefault(x => x.player == player);
            return s != null ? ArcanaAuthority.LegacyClass(s.classId) : "";
        }

        // ------------------------------------------------------------------ à chaque affichage

        private void RenderFlow(PlayerView v, IReadOnlyList<EventLine> newLines, bool animate)
        {
            F.FlowView f = v != null && v.hasFlow ? v.flow : null;
            DrawMemory(v, newLines);
            SyncSecretTab(f);
            SyncEyeGlow(f);
            SyncReveal(v, f, newLines);
            if (_finalRt != null) { DestroyNow(_finalRt.gameObject); _finalRt = null; }
            if (f == null) { UpdateFezTop(v); ClearNotice(); return; }
            if (!(v.phase == "Combat" && !v.over)) { ForgetStates(); ForgeRelease(); }
            if (v.phase == "Combat" && !v.over)
            {
                _stateAnimate = animate;
                DebugStatePills = 0; DebugStateLine = ""; DebugStateBottom = 0f;
                FlowFoes(f);
                FlowHeroes(f);
                FlowBonds(f); // le héros qu'un ange a choisi : médaillon sur l'ange, jeton sur le héros (CombatScreen.Bonds.cs)
                UpdateFamiliars(f);
                UpdateFlock(f); // un mouton devant chacun (CombatScreen.LiveGames16.cs)
                HeroStates(f);
                if (f.combat.final) DrawFinalExtras(v, f);
                else if (f.combat.duel) DrawDuelExtras(v, f); // la Révélation en duel (12 décembre) : chacun son tour
            }
            DrawFez(v, f, newLines, animate);
            DevilLines(newLines); // le Diable de la chambre 145, à l'oreille (CombatScreen.Devil.cs)
            SuiteLines(newLines); // Napoléon : la couronne achetée, ou vendue (CombatScreen.Suite.cs)
            EnvelopeLines(newLines); // l'enveloppe du Carole Hotel : partie, ou arrivée (CombatScreen.Envelope.cs)
            DrawAbduction(f, newLines, v.playerId);
            DrawTrophy(f, newLines, v.playerId); // le possédé révélé vient d'être vaincu : le trophée (CombatScreen.Trophy.cs)
            DrawOmen(newLines);
            WatchCarnet(v, newLines);
            DrawGridStep(v, f);
            DoorFilmWatch(v, f, newLines); // la Porte de l'étage vient de changer de place : son film (CombatScreen.Films.cs)
            RefreshStrokes();
            RefreshFelt();
            DrawNotice(v, f);
        }

        // ------------------------------------------------------------------ le souvenir interdit (privé)

        private RectTransform _memoryLayer;
        private readonly Dictionary<int, EventLine> _memoryPending = new Dictionary<int, EventLine>();
        private bool _memoryNew;
        /// <summary>Tests : referme le souvenir interdit en attente (il cacherait les écrans à capturer).</summary>
        public void DebugCloseMemory() { _memoryPending.Clear(); CloseMemory(); }

        private bool _sheetWaits;
        /// <summary>Le souvenir est lu (il n'est déjà plus dans _memoryPending) : la page s'en va, et la feuille de Victoire qui l'attendait s'ouvre.</summary>
        private void CloseMemory()
        {
            if (_memoryLayer != null) UiKit.Clear(_memoryLayer);
            SheetMayOpen();
        }

        private float _memoryAt;
        private const float MemoryCardW = 400f, MemoryCardY = 586f;

        /// <summary>
        /// Ligne privée « souvenir_interdit » : elle n'arrive qu'à son destinataire. Une scène violette, comme les avis : la carte en grand au
        /// milieu des rayons, qui remonte de l'ombre, et une phrase. (26 décembre : c'était une feuille nue, avec le texte de la carte écrit deux fois.)
        /// </summary>
        private void DrawMemory(PlayerView v, IReadOnlyList<EventLine> newLines)
        {
            if (_memoryLayer == null || v == null) return;
            int seat = v.playerId;
            if (newLines != null)
                foreach (EventLine l in newLines)
                    if (l.kind == "souvenir_interdit") { _memoryPending[seat] = l; _memoryNew = true; }
            UiKit.Clear(_memoryLayer);
            if (!_memoryPending.TryGetValue(seat, out EventLine m)) return;
            if (WaitsForFinale("souvenir", () => DrawMemory(_v, null))) return;
            if (_memoryNew) { _memoryAt = Now; Sfx.Play("murmure"); }
            _memoryNew = false;
            Stage(_memoryLayer, 2, MemoryCardY, 0f);
            NoticeRibbon("UN SOUVENIR TE REVIENT", 150f, _memoryLayer);
            TextMeshProUGUI hush = Txt(_memoryLayer, "Toi seul le sais.", 27, UiKit.Cream, false, TextAlignmentOptions.Center);
            Place(hush.rectTransform, 960f, 232f, 1500f, 40f);
            F.CardV card = v.hasFlow && v.flow != null ? v.flow.deck.FirstOrDefault(c => c.id == m.card) : null;
            if (card != null)
            {
                float scale = MemoryCardW / FaceW;
                RectTransform face = BuildFace(_memoryLayer, "Souvenir " + card.name, card.classId, FlowType(card.kind), card.glyph, card.name, card.text, card.cost, out _, out _, out _, card.id, card);
                Place(face, 960f, MemoryCardY, FaceW, FaceH);
                face.localScale = new Vector3(scale, scale, 1f);
                RectTransform word = ChangeWord("Nouvelle carte.", 960f, MemoryCardY + MemoryCardW * FaceH / FaceW * 0.5f + 46f, 360f, 54f, 26f, UiKit.Ink, _memoryLayer);
                MemoryRises(face, scale, word, _memoryAt);
            }
            else
            {
                // la carte n'est pas dans la vue : au moins ce qu'elle fait
                RectTransform sheet = Ticket(_memoryLayer, "", "", "", 960f, MemoryCardY, 900f, 300f, 0f, null);
                TextMeshProUGUI body = Txt(sheet, KeepTogether((m.text ?? "").Replace("Un souvenir te revient : ", "")), 28, UiKit.Ink, false, TextAlignmentOptions.Center);
                body.textWrappingMode = TextWrappingModes.Normal;
                body.enableAutoSizing = true; body.fontSizeMin = 18; body.fontSizeMax = 28;
                Local(body.rectTransform, 0f, 0f, 800f, 250f);
            }
            SuiteTab(_memoryLayer, "suite", () => { _memoryPending.Remove(seat); CloseMemory(); });
            StageOpens(_memoryLayer, 2, 0f, _memoryAt);
        }

        /// <summary>Le rideau s'ouvre, la carte remonte de l'ombre, un peu de travers, puis se pose ; son étiquette arrive après. Redessinée plus tard, elle est déjà là.</summary>
        private void MemoryRises(RectTransform face, float scale, RectTransform word, float since)
        {
            if (ChangeTurn.Still) return; // essais : la page tout de suite
            CanvasGroup card = face.gameObject.AddComponent<CanvasGroup>(), label = word.gameObject.AddComponent<CanvasGroup>();
            bool Pose(float now)
            {
                float u = Mathf.Clamp01((now - since - 0.35f) / 0.8f), e = 1f - (1f - u) * (1f - u) * (1f - u);
                card.alpha = e;
                face.localScale = Vector3.one * (scale * Mathf.Lerp(0.82f, 1f, e));
                face.localEulerAngles = new Vector3(0f, 0f, -5f * (1f - e));
                float k = Mathf.Clamp01((now - since - 1.1f) / 0.25f);
                label.alpha = k;
                return k < 1f;
            }
            if (Pose(Now)) _fezAnim.Add(now => face != null && word != null && Pose(now));
        }

        // ------------------------------------------------------------------ onglet sombre (le possédé seulement)

        /// <summary>Pour l'essai au clic : le signet du possédé est à l'écran.</summary>
        public bool DebugSecretTab => _secretTab != null;

        private void SyncSecretTab(F.FlowView f)
        {
            // il se retire pendant un mini-jeu : la feuille de la consigne, puis l'horloge et les conseils ont besoin du coin, et sa page couvrirait le jeu
            bool on = f != null && f.secret != null && f.secret.active && (F.FlowPhase)f.phase != F.FlowPhase.Live;
            if (!on)
            {
                if (_secretTab != null) { DestroyNow(_secretTab.gameObject); _secretTab = null; }
                return;
            }
            if (_secretTab != null) return;
            // le signet d'encre (Resources/Ui/ombre_onglet, Docs/maquette-vfx/ombre.js) ; sans l'image, le bouton sombre du kit
            bool tab = _art != null && _art.Ui("ombre_onglet") != null;
            Button b = KitButton(_banner, tab ? "ombre_onglet" : "bouton_sombre", "ONGLET SOMBRE", 1806, 104, 196, 44, 13, UiKit.Cream, ShowSecretPopup);
            if (tab) { TextMeshProUGUI bt = b.GetComponentInChildren<TextMeshProUGUI>(); if (bt != null) bt.margin = new Vector4(6f, 0f, 10f, 12f); }
            _secretTab = (RectTransform)b.transform;
            _secretTab.name = "Onglet sombre";
        }

        // ShowSecretPopup : la page noire du possédé, dans CombatScreen.Shadow.cs

        // ------------------------------------------------------------------ combat : intentions multiples, Marques, Assaut général, Melchisédech

        private static string IntentPicto(string kind)
        {
            switch (kind)
            {
                case "attaque": return "picto_epee";
                case "attaque_tous": return "picto_flamme";
                case "armure": return "picto_bouclier";
                case "soin": return "picto_coeur";
                case "renfort": return "picto_fleche";
                case "purge": return "picto_main";
                case "encombre": case "encombre_tous": return "picto_crane";
                case "ombre": return "picto_oeil";
                case "stigmate": return "picto_goutte";
                case "engourdit": return "picto_eclair";
                case "dissonance": return "picto_croc";
                default: return "picto_inconnu";
            }
        }

        /// <summary>Un coup que je ne vois pas du tout : le « ? ». (Un coup caché aux autres mais que je vois garde son vrai dessin.)</summary>
        private static bool IntentUnknown(F.IntentV it) => it.hidden && (it.text == "?" || string.IsNullOrEmpty(it.text));

        /// <summary>Le dessin d'une intention : le « ? » si elle m'est cachée, le dessin propre au coup s'il en a un (sablier, écluse,
        /// projecteur, tampon, rature, braise, cloche, index : ils n'avaient qu'un « ? »), sinon le dessin de sa famille.</summary>
        private string IntentSprite(F.IntentV it)
        {
            if (IntentUnknown(it)) return "picto_inconnu";
            if (!string.IsNullOrEmpty(it.picto) && _art != null && _art.Ui("picto_" + it.picto) != null) return "picto_" + it.picto;
            return IntentPicto(it.kind);
        }

        /// <summary>Pour le test : bulles d'intention posées au dernier affichage, combien n'ont pas de phrase, le milieu de la dernière
        /// (repère de l'écran) et son texte ; intentions cachées aux autres mais montrées à mon siège.</summary>
        public int DebugIntentTips, DebugIntentNoHelp, DebugIntentSeen;
        private RectTransform _intentZone;
        public Vector2 DebugIntentTipPos => _intentZone != null ? StageRectOf(_intentZone).center : new Vector2(-1f, -1f);
        /// <summary>Pour le test : le plus haut bord des bulles d'intention montrées (repère de l'écran, y vers le bas ; 9999 : aucune).</summary>
        /// <summary>Pour le test : le plus haut bord des cartes de héros (cadre doré compris) sous la bande x0..x1 (repère de l'écran, y vers le bas ; 9999 : aucune).</summary>
        public float DebugHeroTopUnder(float x0, float x1) { float top = 9999f; foreach (UnitW u in _unitsById.Values) { if (!u.hero || u.root == null) continue; Rect r = StageRectOf(u.root); Rect c = new Rect(u.center.x - u.w * 0.5f - 6f, u.center.y - u.h * 0.5f - 6f, u.w + 12f, u.h + 12f); float l = Mathf.Min(r.xMin, c.xMin), rr = Mathf.Max(r.xMax, c.xMax); if (rr < x0 || l > x1) continue; top = Mathf.Min(top, Mathf.Min(r.yMin, c.yMin)); } return top; }
        public float DebugIntentTop { get { float top = 9999f; foreach (UnitW u in _unitsById.Values) if (u.bubble != null && u.bubble.gameObject.activeInHierarchy) top = Mathf.Min(top, StageRectOf(u.bubble).yMin); return top; } }
        public string DebugIntentTipTitle = "", DebugIntentTipText = "";
        public readonly List<string> DebugIntentPictos = new List<string>();

        /// <summary>La zone de survol d'une intention dans la bulle d'un ange (de x0 à x1 dans la rangée), et sa bulle d'explication.</summary>
        private void IntentTip(RectTransform row, F.FoeV foe, F.IntentV it, float x0, float x1)
        {
            string title = it.title, help = it.help;
            // un hôte d'une version plus ancienne n'envoie pas la phrase : on dit au moins ce qu'on sait
            if (string.IsNullOrEmpty(help))
            {
                DebugIntentNoHelp++;
                help = IntentUnknown(it) ? "Personne ne sait ce que " + foe.name + " prépare." : !string.IsNullOrEmpty(it.text) ? foe.name + " : " + it.text + "." : foe.name + " prépare son coup.";
            }
            if (string.IsNullOrEmpty(title)) title = IntentUnknown(it) ? "Intention cachée" : "Intention";
            Image zone = Img(row, "__aucun", "Aide"); zone.sprite = null; zone.color = new Color(0f, 0f, 0f, 0f);
            Local(zone.rectTransform, (x0 + x1) * 0.5f, 0f, Mathf.Max(24f, x1 - x0), 84f);
            TipOnText(zone.rectTransform, title, help);
            DebugIntentTips++;
            DebugIntentTipTitle = title; DebugIntentTipText = help;
            _intentZone = zone.rectTransform;
            DebugIntentPictos.Add(IntentSprite(it));
        }

        private static readonly string[] MarkPictos = { "picto_epee", "picto_fleche", "picto_goutte", "picto_etoile" };

        /// <summary>Pour le test : traits « Gober » posés sur les barres de vie des anges, et la place du dernier (de 0 à 1).</summary>
        public int DebugGobbleMarks;
        public float DebugGobbleAt = -1f;

        /// <summary>Pour le test : traits dorés « Gage » posés, et la place du dernier (de 0 à 1).</summary>
        public int DebugGageMarks;
        public float DebugGageAt = -1f;

        /// <summary>
        /// La Saisie tout de suite (fil combat, 9 décembre) : l'ange tombe dès que son Gage atteint ses PV. Un trait doré sur le bord haut
        /// de sa barre de vie, à la hauteur de son Gage (marks[3]), comme le croc de la Gueule. Rend la place du trait (NaN : pas de trait).
        /// </summary>
        private float GageMark(UnitW uw, F.FoeV foe)
        {
            int gage = foe.marks != null && foe.marks.Count > 3 ? foe.marks[3] : 0;
            if (gage <= 0 || foe.maxHp <= 0 || uw.creature) return float.NaN;
            float barW = uw.w * 0.82f, barTop = uw.h * 0.5f + 16f;
            float k = Mathf.Clamp01(gage / (float)foe.maxHp);
            float x = Mathf.Clamp((k - 0.5f) * barW, -barW * 0.5f + 20f, barW * 0.5f - 5f);
            Image zone = Img(uw.root, "__aucun", "Saisie"); zone.sprite = null; zone.color = new Color(0f, 0f, 0f, 0f);
            Local(zone.rectTransform, x, barTop - 5f, 22f, 16f);
            Image head = Img(zone.transform, "__aucun", "Pièce"); head.sprite = null; head.color = UiKit.Ochre; head.raycastTarget = false;
            Local(head.rectTransform, 0f, -2f, 10f, 5f);
            Image stem = Img(zone.transform, "__aucun", "Trait"); stem.sprite = null; stem.color = UiKit.Ochre; stem.raycastTarget = false;
            Local(stem.rectTransform, 0f, 3f, 4f, 10f);
            TipOnText(zone.rectTransform, "Gage : " + gage, "Dès que ses PV tombent à " + gage + " ou moins, l'ange est saisi : il tombe tout de suite.");
            DebugGageMarks++; DebugGageAt = k;
            return x;
        }

        /// <summary>
        /// La Gueule du Serpent (9 décembre) : sur la barre de vie d'un ange que MON héros peut gober (FoeV.gobbleAt), un petit croc vert
        /// posé sur le bord haut de la barre, au seuil. Même dessin et même place que le repère « vie en entrant » des héros.
        /// </summary>
        private void GobbleMark(UnitW uw, F.FoeV foe, float gageX)
        {
            if (foe.gobbleAt <= 0 || foe.maxHp <= 0 || uw.creature) return;
            float barW = uw.w * 0.82f, barTop = uw.h * 0.5f + 16f; // la barre : 20 px de haut, centrée 26 px sous la carte
            float k = Mathf.Clamp01(foe.gobbleAt / (float)foe.maxHp);
            float x = Mathf.Clamp((k - 0.5f) * barW, -barW * 0.5f + 20f, barW * 0.5f - 5f);
            if (!float.IsNaN(gageX) && Mathf.Abs(gageX - x) < 16f) return; // le trait doré du Gage est au même endroit : un seul repère
            Image zone = Img(uw.root, "__aucun", "Gueule"); zone.sprite = null; zone.color = new Color(0f, 0f, 0f, 0f);
            Local(zone.rectTransform, x, barTop - 5f, 22f, 16f);
            Image head = Img(zone.transform, "__aucun", "Croc"); head.sprite = null; head.color = UiKit.Green; head.raycastTarget = false;
            Local(head.rectTransform, 0f, -2f, 10f, 5f);
            Image stem = Img(zone.transform, "__aucun", "Trait"); stem.sprite = null; stem.color = UiKit.Green; stem.raycastTarget = false;
            Local(stem.rectTransform, 0f, 3f, 4f, 10f);
            TipOnText(zone.rectTransform, "Gober : " + foe.gobbleAt + " PV", "À " + foe.gobbleAt + " PV ou moins, ta Gueule peut avaler cet ange tout rond.");
            DebugGobbleMarks++; DebugGobbleAt = k;
        }

        private void FlowFoes(F.FlowView f)
        {
            DebugGobbleMarks = 0; DebugGobbleAt = -1f; DebugGageMarks = 0; DebugGageAt = -1f; DebugDesignated = -1;
            DebugIntentTips = 0; DebugIntentNoHelp = 0; DebugIntentSeen = 0; DebugIntentPictos.Clear();
            DebugBossDots = false;
            foreach (F.FoeV foe in f.combat.foes)
            {
                if (!_unitsById.TryGetValue(foe.id, out UnitW uw) || uw.bubble == null) continue;
                uw.dots = null;
                // Intentions, côte à côte au-dessus de la tête : toutes. Melchisédech peut annoncer plus de trois cartes ; avant, l'écran n'en
                // montrait que trois et la quatrième semblait ne pas marcher (retour des bêta-testeurs de la bêta 9).
                uw.bubblePicto.gameObject.SetActive(false);
                uw.bubbleT.gameObject.SetActive(false);
                // Toutes les anciennes rangées, même celles qui attendent leur destruction (deux mises à jour dans la même image) : un seul nombre à l'écran.
                for (int oi = uw.bubble.childCount - 1; oi >= 0; oi--)
                {
                    Transform old = uw.bubble.GetChild(oi);
                    if (old.name != "Intentions") continue;
                    old.SetParent(null, false);
                    DestroyNow(old.gameObject);
                }
                // Révélation en duel, pendant le tour de l'autre camp : le panneau « … JOUE… » prend la place de la bulle (le « ? » dépassait dessous, capture du 12 décembre)
                var intents = foe.alive && !(f.combat.duel && f.combat.announcing) ? foe.intents.ToList() : new List<F.IntentV>();
                uw.bubble.gameObject.SetActive(intents.Count > 0);
                if (intents.Count > 0)
                {
                    RectTransform row = UiKit.Rect("Intentions", uw.bubble);
                    // Chaque intention prend la place de son picto et de son nombre mesuré, puis la bulle s'élargit pour tout contenir.
                    // Retour des bêta-testeurs du 9 déc. : avec trois intentions (le possédé révélé), « 6×2 » sortait de la bulle.
                    bool solo = intents.Count == 1;
                    float ps = solo ? 66f : 52f, gapIn = solo ? 2f : 4f, gapOut = 20f;
                    var pictos = new List<Image>(); var texts = new List<TextMeshProUGUI>(); var widths = new List<float>();
                    float total = 0f;
                    for (int i = 0; i < intents.Count; i++)
                    {
                        F.IntentV it = intents[i];
                        // « ? » : un coup que je ne vois pas. Caché aux autres mais vu par moi (l'Œil de Nuit du Hibou, ou mon propre coup
                        // de possédé posé face cachée) : le vrai dessin et son chiffre, avec un petit œil dans le coin.
                        bool unknown = IntentUnknown(it);
                        Image p = Img(row, IntentSprite(it), "Intention " + it.kind);
                        if (it.hidden && !unknown)
                        {
                            Image eye = Img(p.transform, "picto_oeil", "Vu par moi seul");
                            Local(eye.rectTransform, ps * 0.5f - 9f, -ps * 0.5f + 9f, 22f, 22f);
                            DebugIntentSeen++;
                        }
                        bool doubles = it.value <= 0 && it.hits > 1 && it.picto == "flamme"; // Le Souffle du Serpent double les Brûlures : sa flamme n'avait aucun chiffre
                        string label = unknown ? "" : doubles ? "×" + it.hits : it.value <= 0 ? "" : it.value + (it.hits > 1 ? "×" + it.hits : "");
                        TextMeshProUGUI t = null; float tw = 0f;
                        if (label.Length > 0)
                        {
                            t = Txt(row, label, solo ? 48 : 34, UiKit.Red, true, TextAlignmentOptions.Center);
                            InkHalo.Add(t, solo ? 3f : 2.4f, UiKit.Cream);
                            t.textWrappingMode = TextWrappingModes.NoWrap;
                            tw = t.Measure(label).x + 6f;
                        }
                        pictos.Add(p); texts.Add(t); widths.Add(tw);
                        total += ps + (t != null ? gapIn + tw : 0f) + (i > 0 ? gapOut : 0f);
                    }
                    // Le dernier combat, chez les héros : tant que Melchisedec pose des cartes, trois points d'encre battent au bout de sa bulle.
                    bool choosing = StillChoosing(f.combat, foe);
                    const float dot = 12f, dotGap = 9f;
                    if (choosing) total += gapOut + dot * 3f + dotGap * 2f;
                    float x0 = -total * 0.5f;
                    for (int i = 0; i < intents.Count; i++)
                    {
                        float left = x0;
                        Local(pictos[i].rectTransform, x0 + ps * 0.5f, 0, ps, ps);
                        x0 += ps;
                        if (texts[i] != null) { x0 += gapIn; Local(texts[i].rectTransform, x0 + widths[i] * 0.5f, 0, widths[i], 60f); x0 += widths[i]; }
                        // la souris sur le dessin ou sur son chiffre : une bulle dit le coup en une phrase (qui est visé, combien, ce que ça fait)
                        IntentTip(row, foe, intents[i], left - gapOut * 0.5f, x0 + gapOut * 0.5f);
                        x0 += gapOut;
                    }
                    if (choosing)
                    {
                        uw.dots = new Image[3];
                        for (int i = 0; i < 3; i++)
                        {
                            uw.dots[i] = Img(row, "pastille_nombre", "Point"); uw.dots[i].color = UiKit.Red; uw.dots[i].raycastTarget = false;
                            Local(uw.dots[i].rectTransform, x0 + dot * 0.5f + i * (dot + dotGap), 0f, dot, dot);
                        }
                        RectTransform zone = UiKit.Rect("Il choisit encore", row);
                        zone.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
                        Local(zone, x0 + dot * 1.5f + dotGap, 0f, dot * 3f + dotGap * 2f + gapOut, 66f);
                        TipOnText(zone, "Melchisedec choisit", "Il pose encore des cartes. Ton tour vient après.");
                        DebugBossDots = true;
                    }
                    // plus de trois cartes : un peu d'air avant les bords du cadre (revue 43 : cinq cartes, le premier feu et le dernier 9 dessus)
                    float bw = Mathf.Max(148f, total + (intents.Count > 3 ? 60f : 36f));
                    Local(row, 0, -8, bw, 90);
                    ((Image)uw.bubble.GetComponent<Image>()).sprite = _art != null ? _art.Ui(bw > 150f ? "bulle_intention_large" : "bulle_intention") : null;
                    uw.bubble.sizeDelta = new Vector2(bw, 112f);
                    WideBubble(uw.bubble, bw);
                    // à 5 ou 6 anges (cartes serrées, écart de 12) : la bulle rétrécit pour tenir dans la largeur de sa carte + 6 px,
                    // les bulles voisines gardent au moins 6 px entre elles (revue PC 26 : « rien ne se touche »)
                    int standing = f.combat.foes.Count(x => x.alive);
                    float bs = standing >= 5 ? Mathf.Min(1f, (uw.w + 6f) / bw) : 1f;
                    // plus de trois intentions : la bulle rétrécit pour rester au-dessus de lui (640 s'il est seul en face, 440 sinon)
                    if (intents.Count > 3) bs = Mathf.Min(bs, (standing <= 1 ? 640f : 440f) / bw);
                    // le duel vu par le révélé : les « ? » des trois héros restent sous les étiquettes des joueurs (bas de la troisième : y 274)
                    if (f.combat.duel && foe.id >= 0 && _v != null && _v.playerId == f.combat.duelRogue) bs *= 0.66f;
                    uw.bubble.localScale = new Vector3(bs, bs, 1f);
                }
                // Sous la barre de vie : d'abord sa règle propre (le nom en petit titre, l'état à côté ; la phrase s'ouvre en bulle au
                // survol ; lié à un héros : son nom dessous), puis ses états en pastilles (CombatScreen.States.cs).
                // Les quatre ronds de l'Assaut général et « manque : … » ne sont plus dessinés : la règle est retirée.
                float foeBarY = uw.h * 0.5f + 26f, ruleH = 0f;
                DestroyChildren(uw.root, "Assaut général");
                DestroyChildren(uw.root, "Règle de l'ange");
                DestroyChildren(uw.root, "Gueule");
                DestroyChildren(uw.root, "Saisie");
                float gageX = foe.alive ? GageMark(uw, foe) : float.NaN;
                if (foe.alive) GobbleMark(uw, foe, gageX);
                // Revue PC 25 (6 anges, cartes qui se recouvrent) : la règle d'un ange caché derrière son voisin n'est pas écrite (elle
                // s'écrivait sur celle du voisin : « ÉCHO » sur « FAIM », « NOTE TENUE » deux fois) ; elle reste lisible dans la Collection
                bool hiddenBehind = foe.alive && uw.root != null && f.combat.foes.Any(o => o.alive && o.id != foe.id && _unitsById.TryGetValue(o.id, out UnitW ow)
                    && ow.root != null && ow.root.parent == uw.root.parent && ow.root.GetSiblingIndex() > uw.root.GetSiblingIndex()
                    && Mathf.Abs(ow.center.x - uw.center.x) < uw.w * 0.85f);
                if (foe.alive && !hiddenBehind && (!string.IsNullOrEmpty(foe.ruleName) || foe.bound >= 0))
                {
                    string line = string.IsNullOrEmpty(foe.ruleName) ? "" : "<b>" + Caps(foe.ruleName) + "</b>";
                    // la Main : l'état dit les doigts levés et le doigt qui joue ; la phrase du héros enfermé est écrite sur la carte de ce héros
                    string state = IsHand(foe.foeId) ? HandState(foe.ruleState) : foe.ruleState;
                    // un état long passe sur sa propre ligne, au lieu de se couper à côté du nom
                    bool longState = !string.IsNullOrEmpty(state) && state.Length > 20;
                    string title = line;
                    if (!string.IsNullOrEmpty(state)) line += (line.Length == 0 ? "" : longState ? "\n" : "  ") + "<color=#8c2414>" + state + "</color>"; // un rouge sombre : en petit, il pâlissait sur le papier (revue 47)
                    // la Main dit déjà qui elle montre : pas de « lié à » en plus
                    if (foe.bound >= 0 && foe.foeId != "main_dieu")
                    {
                        F.HeroV tied = f.combat.heroes.FirstOrDefault(h => h.id == foe.bound);
                        // le Reflet dit déjà le nom dans son état (« Seul X le blesse pleinement ») : pas de « lié à X » en plus
                        if (tied != null && (state ?? "").IndexOf(tied.name, System.StringComparison.OrdinalIgnoreCase) < 0)
                            line += (line.Length > 0 ? "\n" : "") + "<size=85%>lié à " + Caps(tied.name) + "</size>";
                    }
                    // 24 décembre (« tous les textes c'est tout serré ») : l'écriture grandit quand il y a la place, un ange seul ou deux ou trois
                    int inLine = f.combat.foes.Count(x => x.alive);
                    float rs = inLine == 1 ? 22f : inLine <= 3 ? 19f : 17f;
                    TextMeshProUGUI rl = Txt(uw.root, line, rs, UiKit.Ink, false, TextAlignmentOptions.Top, 1);
                    rl.gameObject.name = "Règle de l'ange";
                    rl.textWrappingMode = TextWrappingModes.Normal;
                    InkHalo.Add(rl, 2f, UiKit.Cream);
                    bool alone = inLine == 1;
                    // Le texte reste dans la colonne de son ange (largeur de la carte + 16) : plus large, il passait sur la phrase du
                    // voisin (deux Reflets côte à côte, capture des bêta-testeurs du 9 décembre). Il passe à la ligne, et la hauteur suit.
                    // Revue PC 24 (Main de Dieu et ses anges, cartes serrées) : « DOIGTS·FAIM·NOTE TENUE » se touchaient ; seul, il garde
                    // sa marge, à plusieurs il reste dans la largeur de sa carte et l'écriture se resserre (jusqu'à 11) plutôt que de déborder
                    float boxW = alone ? uw.w + (longState ? 260f : 90f) : uw.w - (inLine >= 5 ? 18f : 4f); // cinq ou six anges (12 px entre deux cartes) : la même marge que leurs pastilles, pour que deux noms voisins ne se lisent plus d'un trait
                    if (!alone)
                    {
                        for (float fs = rs; fs > 10f; fs -= 1f)
                        {
                            rl.fontSize = fs;
                            bool fits = true;
                            foreach (string part in System.Text.RegularExpressions.Regex.Replace(Deck.Rules.Loc.T(line), "<[^>]+>", "").Split('\n'))
                                foreach (string word in part.Split(' '))
                                    if (word.Length > 0 && rl.GetPreferredValues(word, 0f, 0f).x * 1.1f > boxW) fits = false; // le nom est en gras : un dixième de marge
                            if (fits) break;
                        }
                    }
                    // seul en face, un état long (« Erhobene Finger: 2. In diesem Zug: der Zeigefinger ») se resserre pour tenir sur sa ligne :
                    // sur deux, il poussait les pastilles sur le numéro de la page du livre
                    float ruleX = 0f;
                    if (alone && longState)
                    {
                        float widest = line.Split('\n').Max(part => rl.Measure(part).x) * 1.03f;
                        if (widest > boxW) { rl.fontSize = Mathf.Max(16f, rs * boxW / widest); widest = boxW; }
                        // le dernier debout, tout à droite : sa ligne sortait de l'écran (« Seul Le Serpent le blesse pleinem ») ; elle glisse vers la gauche
                        ruleX = Mathf.Min(0f, 1896f - (uw.center.x + widest * 0.5f));
                    }
                    // l'état ne tient pas à côté du nom : il prend sa propre ligne lui aussi (« THE FAVORITE Its / favorite: The Rat », 26 décembre)
                    if (title.Length > 0 && !longState && !string.IsNullOrEmpty(state) && rl.Measure(line.Split('\n')[0]).x > boxW && rl.Measure(title).x <= boxW)
                    {
                        line = title + "\n" + line.Substring(title.Length + 2);
                        rl.text = line;
                    }
                    int ruleLines = 1 + line.Count(ch => ch == '\n');
                    ruleH = Mathf.Max(ruleLines * rl.fontSize * 1.24f + 3f, rl.Measure(line, boxW, 0f).y + 3f);
                    // une règle de trois lignes sous le nom de l'ange poussait ses pastilles sur les boutons du bas (« Face du Lion : il
                    // blesse / celui qui le / frappe », 26 décembre) : l'écriture se resserre un peu, assez pour leur laisser une rangée
                    // avec leurs noms. Si ça ne suffit pas, elle garde sa taille
                    float ruleRoom = StateFloor(uw, StateSlot(uw)) - (uw.center.y + foeBarY + 24f) - (PillH + PillNameH) * 0.8f;
                    if (!alone && ruleH > ruleRoom)
                    {
                        float full = rl.fontSize;
                        for (float fs = full - 1f; fs >= 15f; fs -= 1f)
                        {
                            rl.fontSize = fs;
                            float tight = Mathf.Max(ruleLines * fs * 1.24f + 3f, rl.Measure(line, boxW, 0f).y + 3f);
                            if (tight > ruleRoom) continue;
                            ruleH = tight;
                            break;
                        }
                        if (ruleH > ruleRoom) rl.fontSize = full;
                    }
                    float ruleBox = Mathf.Max(44f, ruleH);
                    // le haut du texte sous la barre (28 de haut, du bord h/2 + 16 au bord h/2 + 44)
                    Local(rl.rectTransform, ruleX, foeBarY + 21f + ruleBox * 0.5f, boxW, ruleBox);
                    if (!string.IsNullOrEmpty(foe.rule)) TipOnText(rl.rectTransform, foe.ruleName, foe.rule);
                }
                FoeStates(uw, foe, foeBarY + 21f + ruleH + (ruleH > 0f ? 3f : 2f));
                HandPose(uw, foe);
                DesignatedMark(uw, foe);
                if (foe.playedBySomeone && f.combat.bossPlayer >= 0)
                    uw.nameT.text = Caps(foe.name) + "\n<size=12>TENU PAR " + Caps(SeatName(f.combat.bossPlayer)) + "</size>";
            }
            SpreadBubbles();
        }

        /// <summary>
        /// Le dernier combat, vu par un héros : le joueur qui tient Melchisedec a posé au moins une carte, et il choisit encore. L'écriteau
        /// « MELCHISEDEC CHOISIT… » laisse alors la place à la bulle, au même endroit : ils se couvraient l'un l'autre, et la table ne pouvait
        /// pas lire ce qu'il annonçait (partie en ligne du 26 décembre).
        /// </summary>
        private static bool StillChoosing(F.CombatV c, F.FoeV foe) =>
            c.final && c.announcing && !c.iAmBoss && foe.alive && foe.playedBySomeone && foe.intents.Count > 0;

        /// <summary>Essais : les trois points au bout de la bulle de Melchisedec, et l'écriteau d'avant sa première carte (jamais les deux).</summary>
        public bool DebugBossDots, DebugBossSign;

        /// <summary>
        /// Deux bulles d'intentions voisines ne se couvrent plus : les trois cartes annoncées de Melchisedec passaient sous la bulle de
        /// l'ange d'à côté, qui cachait leur dernier chiffre (« 5×3 », 26 décembre). De la droite vers la gauche, chacune s'écarte de sa
        /// voisine, la pointe toujours au-dessus de sa carte ; si ça ne suffit pas, elle rétrécit.
        /// </summary>
        private void SpreadBubbles()
        {
            float edge = StageW - 8f;
            foreach (UnitW u in _unitsById.Values.Where(x => x.monster && x.root != null && x.bubble != null && x.bubble.gameObject.activeSelf).OrderByDescending(x => x.center.x))
            {
                float k = u.bubble.localScale.x, half = u.bubble.sizeDelta.x * k * 0.5f, reach = u.w * 0.32f;
                float off = Mathf.Min(0f, edge - (u.center.x + half));
                if (off < -reach)
                {
                    off = -reach;
                    float fit = Mathf.Clamp((edge - (u.center.x + off)) / half, 0.6f, 1f);
                    half *= fit;
                    u.bubble.localScale = new Vector3(k * fit, k * fit, 1f);
                }
                u.bubbleX = off;
                edge = u.center.x + off - half - 6f;
            }
        }

        private void UpdateFinalHud(PlayerView v)
        {
            F.CombatV c = v.flow.combat;
            if (c.iAmBoss)
            {
                bool can = c.announcing;
                _endBtn.interactable = can;
                _endImg.sprite = _art != null ? _art.Ui(can ? "bouton_rouge" : "bouton_creme") : null;
                _endT.text = can ? "J'AI PARLÉ" : "LES RESTES JOUENT";
                _endT.color = can ? UiKit.Cream : UiKit.Muted;
            }
            else
            {
                bool canEnd = !c.announcing && !v.endedTurn && !v.downed, back = CanTakeBack(v);
                _endBtn.interactable = canEnd || back;
                _endImg.sprite = _art != null ? _art.Ui(canEnd ? "bouton_jaune" : "bouton_creme") : null;
                _endT.text = c.announcing ? "ATTENDS…" : canEnd ? "FIN DU TOUR" + (v.round > 0 ? " " + v.round : "") : (v.downed ? "À TERRE" : back ? "REPRENDRE MON TOUR" : "EN ATTENTE");
                _endT.color = canEnd || back ? UiKit.Ink : UiKit.Muted;
                if (_endCap != null) _endCap.SetActive(!back);   // E ne reprend pas le tour : pas d'étiquette
            }
        }

        private void DrawFinalExtras(PlayerView v, F.FlowView f)
        {
            F.CombatV c = f.combat;
            DebugBossSign = false;
            _finalRt = UiKit.Rect("Combat final", _hud);
            UiKit.Stretch(_finalRt);
            if (c.iAmBoss)
            {
                // Ses bonus, en marge.
                if (c.bossNotes.Count > 0)
                {
                    // Une plaque « TES BONUS » sous la feuille des autres joueurs ; le détail vient en bulle au survol. La grande boîte
                    // d'avant (jusqu'à 540 x 190) passait sous le ruban des annonces et touchait les cartes (capture du 12 décembre).
                    string notes = string.Join("\n", c.bossNotes.Take(6).Select(x => "• " + x));
                    RectTransform box = PaperPanel(_finalRt, 150, 304, 240, 40);
                    box.name = "Bonus de Melchisedec";
                    TextMeshProUGUI t = Txt(box, "TES BONUS  ·  " + c.bossNotes.Count, 16, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
                    Local(t.rectTransform, 0, 0, 230, 34);
                    t.raycastTarget = true;
                    TipOnText(t.rectTransform, "Tes bonus", notes);
                }
                // Plus de bouton « FACE CACHÉE : OUI / NON » (Loïc, 18 décembre, en jouant Melchisédech : « ça me propose encore de cacher
                // mes cartes, je veux pas de ça ») : la règle est éteinte (Balance.BossHiddenPerTurn = 0), tout ce qu'il pose se voit.
                DebugFaceDownButton = "";
                // la Révélation : c'est sa propre forme démoniaque qu'il tient, pas Melchisédech
                string holds = InRevelation(f) ? "Tu t'es révélé." : "Tu tiens Melchisedec.";
                // La consigne tient sur un papier, en haut à gauche : au dernier combat, la colonne des autres joueurs n'y est pas. En haut à
                // droite, tout la couvrait à son tour : la bande du Lecteur, « L'ŒIL QUI RÉVEILLE », la bulle de Salem ; on n'en lisait plus
                // que « voient ce que tu as annoncé » (captures du 12 et du 26 décembre). Ici, elle reste en vue tout le combat.
                string capText = c.announcing ? holds + " Pose tes cartes sur les Restes, puis « J'ai parlé »." : "Les Restes jouent. Ils voient ce que tu as annoncé.";
                RectTransform capBox = PaperPanel(_finalRt, 225f, 118f, 390f, 68f);
                capBox.name = "Consigne de Melchisedec";
                capBox.GetComponent<Image>().raycastTarget = false;
                TextMeshProUGUI cap = Txt(capBox, capText, 20, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                cap.fontStyle = FontStyles.Italic;
                cap.raycastTarget = false;
                cap.textWrappingMode = TextWrappingModes.Normal;
                float capH = cap.Measure(capText, 350f, 0f).y + 4f;
                Place(capBox, 225f, 82f + (capH + 18f) * 0.5f, 390f, capH + 18f);   // x 30 à 420 : une annonce de deux lignes commence à x 430
                Local(cap.rectTransform, 0, 0, 350f, capH);
                cap.enableAutoSizing = true; cap.fontSizeMin = 14; cap.fontSizeMax = 20;
            }
            else if (c.announcing && !c.foes.Any(x => StillChoosing(c, x)))
            {
                DebugBossSign = true;
                // Au-dessus de celui qui choisit, à droite : au milieu (960, 190) le panneau passait sous le ruban des annonces
                // (« Règne de N combats… », y 155 à 245) et les deux textes se lisaient l'un sur l'autre (capture du 12 décembre).
                // Seul en face (la Révélation) : un panneau large au-dessus de sa carte. Avec ses anges (le dernier combat à trois) : un
                // panneau étroit sur deux lignes, juste au-dessus de SA carte, la première du rang ; large, il couvrait les intentions
                // des deux anges voisins (x 1440 à 1800, y 250 à 330, capture du 12 décembre).
                // Les cartes vraiment à l'écran (au combat de la Révélation comme au dernier, les ennemis du déroulé ne sont pas dans
                // v.monsters : compter là donnait « seul » à trois, capture du 12 décembre). Celui qui choisit est le premier du rang.
                var foeCards = _unitsById.Values.Where(u => u.monster && u.root != null).OrderBy(u => u.center.x).ToList();
                bool alone = foeCards.Count <= 1;
                UnitW chooser = foeCards.FirstOrDefault();
                float cx = chooser != null ? chooser.center.x : 1510f;
                float top = chooser != null ? chooser.center.y - chooser.h * 0.5f : 366f;
                float fw = chooser != null ? chooser.w : 212f;
                RectTransform box = alone ? PaperPanel(_finalRt, cx, top - 50f, 460, 50) : PaperPanel(_finalRt, cx, top - 46f, fw + 14f, 68);
                box.name = "Il choisit";
                string who = InRevelation(f) && f.grid.revealer >= 0 ? Caps(SeatName(f.grid.revealer)) : "MELCHISEDEC";
                TextMeshProUGUI t = Txt(box, who + (alone ? " CHOISIT…" : "\nCHOISIT…"), alone ? 28 : 20, UiKit.Red, true, TextAlignmentOptions.Center, alone ? 8 : 4);
                t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = alone ? 28 : 20; // un nom de joueur long tient dans le panneau
                if (!alone) t.lineSpacing = -10f;
                UiKit.Stretch(t.rectTransform, 12f); // les points de suspension ne touchent plus le bord
            }
        }

        /// <summary>Pour le test : le bouton « face cachée » du dernier combat dessiné à l'instant (vide : aucun) ; le dernier panneau du duel.</summary>
        public string DebugFaceDownButton = "";
        public string DebugDuelPanel = "";
        /// <summary>Essais : le bord droit de la bandelette du révélé (elle ne doit pas passer sur ses fioles pendues).</summary>
        public float DebugDuelCapRight = -1f;

        /// <summary>
        /// La Révélation en duel (demande de Loïc du 12 décembre : le révélé combat avec son propre deck ; règles : ArcanaDuel.cs).
        /// Chacun a un écran de héros ordinaire, et les camps jouent chacun leur tour. Ce panneau dit qui joue :
        ///  - chez la table, pendant le tour du révélé : « NOM JOUE… » au-dessus de son corps (un seul ennemi, panneau large) ;
        ///  - chez le révélé, pendant le tour de la table : « LA TABLE JOUE… » au-dessus de la première ombre (panneau étroit) ;
        ///  - chez le révélé, pendant son tour : la consigne sur une bandelette en haut à droite (comme au combat final, cachée quand le
        ///    Lecteur parle en haut : TickFez).
        /// </summary>
        private void DrawDuelExtras(PlayerView v, F.FlowView f)
        {
            F.CombatV c = f.combat;
            _finalRt = UiKit.Rect("Révélation en duel", _hud);
            UiKit.Stretch(_finalRt);
            bool rogue = c.duelRogue >= 0 && v.playerId == c.duelRogue;
            DebugDuelPanel = "";
            if (c.announcing)
            {
                var foeCards = _unitsById.Values.Where(u => u.monster && u.root != null).OrderBy(u => u.center.x).ToList();
                bool alone = foeCards.Count <= 1;
                UnitW first = foeCards.FirstOrDefault();
                float cx = first != null ? first.center.x : 1510f;
                float top = first != null ? first.center.y - first.h * 0.5f : 366f;
                float fw = first != null ? first.w : 212f;
                RectTransform box = alone ? PaperPanel(_finalRt, cx, top - 50f, 460, 50) : PaperPanel(_finalRt, cx, top - 32f, fw + 14f, 38); // une seule ligne : à deux, le haut touchait les reliques du troisième joueur (24 décembre)
                box.name = "Il joue";
                string who = rogue ? "LA TABLE" : c.duelRogue >= 0 ? Caps(SeatName(c.duelRogue)) : "LE RÉVÉLÉ";
                string text = who + " JOUE…";
                TextMeshProUGUI t = Txt(box, text, alone ? 28 : 20, UiKit.Red, true, TextAlignmentOptions.Center, alone ? 8 : 2);
                t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = alone ? 28 : 20;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                UiKit.Stretch(t.rectTransform, alone ? 12f : 6f);
                DebugDuelPanel = text;
            }
            else if (rogue)
            {
                int left = c.foes.Count(x => x.alive);
                string capText = "Tu t'es révélé. Ton deck contre la table : fais tomber " + (left > 1 ? "les " + left + " autres" : "le dernier") + ".";
                RectTransform capBox = PaperPanel(_finalRt, 1300f, 112f, 800f, 40f);
                capBox.name = "Consigne du révélé";
                capBox.GetComponent<Image>().raycastTarget = false;
                TextMeshProUGUI cap = Txt(capBox, capText, 20, UiKit.Ink, false);
                cap.fontStyle = FontStyles.Italic;
                cap.raycastTarget = false;
                float capW = Mathf.Min(760f, cap.Measure(capText).x + 4f);
                // Le révélé garde ses fioles, pendues sous la barre à droite (x 1424 à 1716, y 62 à 236) : la bandelette passait dessus
                // et les cachait (19 décembre, après le retour de Loïc « on n'arrive pas à jouer certains items contre les joueurs
                // révélés »). Elle s'arrête maintenant à gauche des crochets.
                float capRight = RackOn(v) && MyFioles(v, out _, out _).Count > 0 ? PocketX(0, 3) - 62f - 14f : 1690f;
                Place(capBox, capRight - (capW + 48f) * 0.5f, 112f, capW + 48f, 40f);
                Local(cap.rectTransform, 0, 0, capW, 30);
                cap.enableAutoSizing = true; cap.fontSizeMin = 14; cap.fontSizeMax = 20;
                _bossCapRt = capBox;
                _bossCapRt.gameObject.SetActive(!(Narrator.Showing && !Narrator.Bottom));
                DebugDuelPanel = capText;
                DebugDuelCapRight = capRight;
            }
        }

        /// <summary>
        /// Une bulle bien plus large que son dessin (cinq cartes de Melchisédech) : étirée d'un bloc, ses bords devenaient deux gros traits noirs
        /// (revue PC 45). Ici cinq morceaux du même dessin : les deux bords et la pointe gardent leur taille, seules les lignes droites s'allongent.
        /// </summary>
        private void WideBubble(RectTransform bubble, float w)
        {
            DestroyChildren(bubble, "Cadre large");
            Image im = bubble.GetComponent<Image>();
            Sprite sp = im.sprite;
            im.enabled = w <= 300f || sp == null;
            if (im.enabled) return;
            RectTransform frame = UiKit.Rect("Cadre large", bubble);
            UiKit.Stretch(frame);
            frame.SetAsFirstSibling();
            Rect r = sp.textureRect; Texture tex = sp.texture;
            float k = 112f / r.height, edge = 16f, tailL = 90f, tailR = 132f, all = r.width;   // en points du dessin (220 × 116)
            float side = (w - (edge * 2f + tailR - tailL) * k) * 0.5f, x = -w * 0.5f;
            void Part(float from, float to, float width)
            {
                RawImage p = UiKit.Rect("Morceau", frame).gameObject.AddComponent<RawImage>();
                p.texture = tex; p.raycastTarget = false; p.color = im.color;
                p.uvRect = new Rect((r.x + from) / tex.width, r.y / tex.height, (to - from) / tex.width, r.height / tex.height);
                Local(p.rectTransform, x + width * 0.5f, 0f, width + 0.6f, 112f);   // un demi-point de recouvrement : pas de fil clair entre deux morceaux
                x += width;
            }
            Part(0f, edge, edge * k);
            Part(edge, tailL, side);
            Part(tailL, tailR, (tailR - tailL) * k);
            Part(tailR, all - edge, side);
            Part(all - edge, all, edge * k);
        }

        // ------------------------------------------------------------------ comptes rendus

        private void ClearNotice()
        {
            if (_noticeLayer != null) UiKit.Clear(_noticeLayer);
            InkAfterPage();
            _noticeShownId = -1;
            DebugNoticeSceneId = ""; // l'avis refermé ne laisse pas son lieu aux essais
        }

        /// <summary>Le dernier avis attend encore d'être lu à ce siège.</summary>
        private bool NoticeUnread(PlayerView v, F.FlowView f)
            => f.notice != null && f.notice.id > (_noticeSeen.TryGetValue(v.playerId, out int s) ? s : 0) && f.notice.lines != null;

        /// <summary>
        /// L'avis qui a sa page à l'écran maintenant : le plus ancien que ce siège n'a pas lu, ou null. Un second avis venu aussitôt (la Porte déplacée
        /// par le possédé, la Nuit, l'Atout derrière la Porte) attend derrière le premier au lieu de prendre sa place (FlowView.earlier).
        /// </summary>
        private F.NoticeV NoticeNext(PlayerView v, F.FlowView f)
        {
            // de retour en plein mini-jeu après une coupure : le dernier avis est une vieille nouvelle, et il couvrirait le jeu
            if (f.notice == null || LivePlaying(f)) return null;
            // premier avis de ce siège (une partie reprise, un retour après coupure) : ceux d'avant sont de l'histoire ancienne
            if (f.earlier != null && _noticeSeen.TryGetValue(v.playerId, out int seen))
                foreach (F.NoticeV n in f.earlier) if (n.id > seen && n.id < f.notice.id && n.lines != null) return n;
            if (!NoticeUnread(v, f)) return null;
            // Sur la grande carte, un lieu à lire écrit déjà ce texte en grand à droite du plateau (avec son bouton CONTINUER) : pas de second panneau par-dessus.
            return (F.FlowPhase)f.phase == F.FlowPhase.MapInfo && f.grid != null && f.grid.on && f.notice.title == f.grid.title ? null : f.notice;
        }

        private bool NoticeWanted(PlayerView v, F.FlowView f) => NoticeNext(v, f) != null;

        /// <summary>Un compte rendu d'avant celui du moment est ouvert, ou va s'ouvrir : le film du moment l'attend (la Porte qui change de place).</summary>
        private bool EarlierToRead(PlayerView v, F.FlowView f) { F.NoticeV n = NoticeNext(v, f); return n != null && n.id < f.notice.id; }

        /// <summary>La page est lue : elle s'en va, et ce qui attendait derrière elle vient (l'avis suivant, le film de la Porte).</summary>
        private void NoticeRead(int seat, int id)
        {
            if (id >= UpgradeIds) _upgradeSeen[seat] = id - UpgradeIds; else _noticeSeen[seat] = id;
            ClearNotice();
            F.FlowView f = Flow;
            if (_v == null || f == null || _v.playerId != seat || id >= UpgradeIds) return;
            if (_doorFilmHeld) DoorFilmWatch(_v, f, null);
            DrawNotice(_v, f);
        }

        private void DrawNotice(PlayerView v, F.FlowView f)
        {
            int seat = v.playerId;
            F.NoticeV n = NoticeNext(v, f);
            if (n == null && NoticeUnread(v, f)) _noticeSeen[seat] = f.notice.id;   // il n'aura pas de page : il compte comme lu
            if (n == null)
            {
                // un message « cartes améliorées » reste ouvert jusqu'à son clic (CombatScreen.Changes.cs)
                if (_noticeShownId >= 0 && !(_noticeShownId >= UpgradeIds && _noticeShownSeat == seat)) ClearNotice();
                return;
            }
            if (_noticeShownId == n.id && _noticeShownSeat == seat) return;
            if (WaitsForFinale("compte rendu", () => { if (Flow != null) DrawNotice(_v, Flow); })) return;
            if (TrophyShines) { _noticeAfterTrophy = true; return; }   // le trophée d'abord, seul ; il ouvre la page quand il s'efface
            _noticeAfterTrophy = false;
            ClearNotice();
            _noticeShownId = n.id;
            _noticeShownSeat = seat;
            _noticeFlow = f;
            DrawNoticeV2(seat, n);
        }

        // ------------------------------------------------------------------ hors combat

        private static string FlowSignature(PlayerView v, bool pins = true)
        {
            F.FlowView f = v.flow;
            var phase = (F.FlowPhase)f.phase;
            if (phase == F.FlowPhase.Combat && !v.over) return "combat";
            var sb = new System.Text.StringBuilder();
            sb.Append(v.playerId).Append('|').Append(f.phase).Append('|').Append(v.over).Append('|').Append(f.gold).Append('|');
            foreach (F.SeatV s in f.seats) sb.Append(s.ready ? '1' : '0');
            if (pins) foreach (F.SeatV s in f.seats) sb.Append('p').Append(s.pin); // une épingle plantée se voit aussi sur les cartes de l'écran
            switch (phase)
            {
                case F.FlowPhase.Map:
                    foreach (F.NodeV n in f.map.nodes) sb.Append(n.id).Append(':').Append(n.state).Append(',');
                    sb.Append('|').Append(f.map.myVote).Append('|');
                    foreach (F.BallotV b in f.map.ballots) sb.Append(b.player).Append('>').Append(b.option).Append(',');
                    break;
                case F.FlowPhase.Reward:
                    sb.Append(f.reward.done).Append('|').Append(string.Join(",", f.reward.offers.Select(o => o.id)))
                        .Append('|').Append(string.Join(",", f.reward.packs.Select(p => p.id + ":" + p.cards.Count))).Append('|').Append(f.reward.took);
                    break;
                case F.FlowPhase.Event:
                    F.EventV e = f.evt;
                    sb.Append(e.id).Append(e.title).Append('|').Append(e.stage).Append('|').Append(e.myVote).Append('|').Append(e.votedCount).Append('|')
                      .Append(e.judge).Append(e.canExtra).Append(e.extraCast).Append('|');
                    foreach (F.BallotV b in e.ballots) sb.Append(b.player).Append('>').Append(b.option).Append(',');
                    foreach (F.OptionV o in e.options) sb.Append(o.label).Append(o.allowed);
                    break;
                case F.FlowPhase.Hotel:
                    sb.Append(f.hotel.action).Append(f.hotel.ready).Append('|').Append(f.deck.Count).Append('|');
                    foreach (F.ShopItemV s in f.hotel.shop) sb.Append(s.sold ? '1' : '0');
                    foreach (F.CardV c in f.deck) sb.Append(c.id).Append(c.up);
                    F.SlotV m = f.hotel.slot;   // le Manchot : mes tirages, la cagnotte, le lézard, les nouvelles, les tirages des autres (ses ampoules courent)
                    if (m != null) sb.Append("|m").Append(m.serial).Append(',').Append(m.pot).Append(',').Append(m.pullsLeft).Append(m.tail).Append(m.canRig).Append(',').Append(m.newsSerial).Append(',').Append(m.tablePulls);
                    break;
                case F.FlowPhase.Tribunal:
                    sb.Append(f.tribunal.myVote).Append('|').Append(f.tribunal.votedCount);
                    sb.Append('|').Append(f.fiches.Count);
                    break;
                case F.FlowPhase.Trial:
                    sb.Append(f.trial.id).Append('|').Append(f.trial.stage).Append('|').Append(f.trial.myPick).Append('|').Append(f.trial.votedCount).Append('|').Append(string.Join(",", f.trial.roped)).Append('|').Append(string.Join(",", f.trial.tiles));
                    break;
                case F.FlowPhase.GrandMap:
                case F.FlowPhase.Election:
                case F.FlowPhase.Lantern:
                case F.FlowPhase.Place:
                case F.FlowPhase.MapInfo:
                    sb.Append(GridSignature(f));
                    break;
                case F.FlowPhase.Bag:
                    sb.Append(f.bag.mine).Append('|').Append(string.Join(",", f.bag.offers.Select(o => o.id + ":" + o.cards.Count))).Append('|');
                    foreach (F.SeatV bs in f.seats) sb.Append(bs.ready ? '1' : '0');
                    break;
                case F.FlowPhase.Council:
                    F.CouncilV cz = f.council;
                    sb.Append(cz.number).Append('|').Append(cz.stage).Append('|').Append(cz.myVote).Append('|').Append(cz.votedCount).Append('|').Append(cz.atoutIndex).Append('|')
                      .Append(cz.chief).Append('|').Append(cz.trapped).Append(cz.canTrap).Append(cz.iAct).Append('|').Append(cz.lines.Count).Append('|').Append(f.dime).Append('|');
                    foreach (F.BallotV cb in cz.ballots) sb.Append(cb.player).Append('>').Append(cb.option).Append(',');
                    foreach (int to in cz.atoutTo) sb.Append(to).Append(';');
                    foreach (F.DeckV dk in cz.decks) sb.Append(dk.cards.Count).Append('/');
                    break;
                case F.FlowPhase.Fair:
                    sb.Append(FairSignature(f));
                    break;
                case F.FlowPhase.Live:
                    sb.Append(LiveSignature(f));
                    break;
                case F.FlowPhase.Vigil:
                    sb.Append(f.night).Append('|').Append(f.vigil.ready).Append(f.vigil.asks.Count).Append(f.vigil.myTricks.Count).Append(f.vigil.peseesLeft).Append(f.vigil.flairsLeft).Append('|').Append(f.fiches.Count);
                    break;
                default:
                    sb.Append(f.over.title);
                    break;
            }
            return sb.ToString();
        }

        /// <summary>L'écran hors combat du moment, puis son ambiance par-dessus (CombatScreen.Ambience.cs : la page qui tourne, la lueur, la poussière).</summary>
        private void DrawFlowPhase(PlayerView v)
        {
            DrawFlowScreen(v);
            Ambience(v);
        }

        private void DrawFlowScreen(PlayerView v)
        {
            F.FlowView f = v.flow;
            _mapAnim.Clear();
            _idleToys.Clear();
            if (v.phase != "Combat") Juice.ClearChains();
            _vocalT = null;
            _bottomNotes.Clear();
            var phase = (F.FlowPhase)f.phase;
            if (phase != F.FlowPhase.Hotel) { _pendingBuy = -1; _hotelView = 0; _upPick = -1; _hotelArrived = false; SlotLeave(); DevilLeave(); SuiteLeave(); EnvelopeLeave(); TrimReset(); }
            if (phase != F.FlowPhase.Fair) FairLeave();
            if (phase != F.FlowPhase.Live) LiveLeave();
            if (phase != F.FlowPhase.Event) { _silenceSeen.Clear(); DebugSilencePopup = false; }
            if (_arriveKey.Length > 0 && !_arriveKey.StartsWith(phase.ToString(), StringComparison.Ordinal)) _arriveKey = ""; // l'entrée en marchant d'un lieu (CombatScreen.Walk.cs) se rejoue à la prochaine visite
            if (phase == F.FlowPhase.Map || phase == F.FlowPhase.Event || phase == F.FlowPhase.Hotel) _fiolesFound.Clear();
            if (phase != F.FlowPhase.Reward) { _rewardSeen = false; _rewardIntroDone = false; }
            if (!(v.over || phase == F.FlowPhase.Over)) { _overShownAt = -1f; _finFilmTried = false; _defaiteFilmTried = false; UnlockForget(); PageForget(); }
            if (phase != F.FlowPhase.Event || f.evt.stage != 1) _hammerTarget = -1;
            if (v.over || phase == F.FlowPhase.Over) { DrawOverV2(v, f); return; }
            switch (phase)
            {
                case F.FlowPhase.Map: DrawMapV2(v, f); return;
                case F.FlowPhase.Reward: DrawRewardV2(v, f); return;
                case F.FlowPhase.Event: DrawEventV2(v, f); return;
                case F.FlowPhase.Hotel: DrawHotelV2(v, f); return;
                case F.FlowPhase.Tribunal: DrawTribunalV2(v, f); return;
                case F.FlowPhase.Trial: DrawTrialV2(v, f); return;
                case F.FlowPhase.Vigil: DrawVigilV2(v, f); return;
                case F.FlowPhase.Council: DrawCouncilV2(v, f); return;
                case F.FlowPhase.Bag: DrawBagV2(v, f); return;
                case F.FlowPhase.Fair: DrawFair(v, f); return;
                case F.FlowPhase.Live: DrawLive(v, f); return;
                case F.FlowPhase.GrandMap:
                case F.FlowPhase.Election:
                case F.FlowPhase.Lantern:
                case F.FlowPhase.Place:
                case F.FlowPhase.MapInfo: DrawGridV2(v, f); return;
            }
        }

        /// <summary>Qui a fini de choisir : une pastille et un nom par autre joueur, en ligne depuis la droite, ou empilés (stacked) contre le bord droit.</summary>
        private void DrawFlowPastilles(PlayerView v, F.FlowView f)
        {
            float x = 1880f;
            const float y = 146f;
            foreach (F.SeatV s in f.seats.Where(s => s.player != v.playerId).Reverse())
            {
                Image p = Img(_phase, s.ready ? "pastille_pret" : "pastille_attente", "Pastille " + s.name);
                Place(p.rectTransform, x, y, 36, 36);
                TextMeshProUGUI t = Txt(_phase, Caps(s.name), 15, UiKit.Ink, true, TextAlignmentOptions.MidlineRight, 3);
                PlaceTL(t.rectTransform, x - 24 - 180, y - 14, 180, 28);
                x -= 240f;
            }
        }

        private void DrawFlowReward(PlayerView v, F.FlowView f)
        {
            Banner("Souvenirs", 176);
            if (!_rewardSeen) { _rewardSeen = true; Sfx.Play("butin"); }
            if (Feel.Recap.Count > 0)
            {
                // Le récapitulatif du combat : dégâts par héros, plus gros coup, plus long enchaînement.
                TextMeshProUGUI head = Txt(_phase, "LE COMBAT", 22, UiKit.Ochre, true, TextAlignmentOptions.Left);
                PlaceTL(head.rectTransform, 48, 380, 360, 34);
                TextMeshProUGUI lines = Txt(_phase, string.Join("\n", Feel.Recap.Take(8)), 18, UiKit.Cream, false, TextAlignmentOptions.TopLeft);
                PlaceTL(lines.rectTransform, 48, 420, 360, 380);
                lines.textWrappingMode = TextWrappingModes.Normal;
                lines.lineSpacing = 10f;
            }
            if (f.reward.done)
            {
                TextMeshProUGUI w = Txt(_phase, "Choix fait. En attente des autres…", 26, UiKit.Cream, true);
                Place(w.rectTransform, 960, 540, 1200, 60);
                WaitDots.On(w, _art != null ? _art.Ui("sablier") : null);
                return;
            }
            string gold = f.reward.goldGained > 0 ? "   +" + f.reward.goldGained + " pièces." : "";
            TextMeshProUGUI sub = Txt(_phase, "Garde une carte en souvenir, ou passe." + gold, 22, UiKit.Cream, false);
            Place(sub.rectTransform, 960, 252, 1200, 40);
            int n = f.reward.offers.Count;
            float scale = 300f / FaceW;
            for (int i = 0; i < n; i++)
            {
                F.CardV o = f.reward.offers[i];
                RectTransform face = BuildFace(_phase, "Souvenir " + o.name, o.classId, FlowType(o.kind), o.glyph, o.name, o.text, o.cost, out Image frame, out Image glow, out _, o.id, o);
                Place(face, 960f + (i - (n - 1) * 0.5f) * 380f, 560f, FaceW, FaceH);
                face.localScale = new Vector3(scale, scale, 1f);
                int idx = i;
                MakeClickable(frame, () => { FlyToDeck(face); PlayFlow(FK.TakeReward, idx); });
                DebugTarget("reward:" + idx, frame);
                _hoverables.Add((face, scale, glow));
            }
            KitButton(_phase, "bouton_creme", "PASSER", 960, 900, 300, 92, 28, UiKit.Ink, () => PlayFlow(FK.SkipReward));
            TextMeshProUGUI note = Txt(_phase, "Les autres choisissent en même temps. Personne ne voit ta carte.", 20, UiKit.Cream, false);
            Place(note.rectTransform, 960, 1010, 1200, 36);
        }

        private static string ModeHint(int mode)
        {
            switch (mode)
            {
                case 0: return "Vote à main levée : chacun voit les bulletins des autres.";
                case 1: return "Bulletin secret.";
                case 2: return "Désignez un joueur, à main levée.";
                case 3: return "Il faut l'unanimité. Le vote est secret.";
                case 5: return "Écris un nom en secret, ou rien à déclarer.";
                default: return "";
            }
        }

        private void DrawFlowEvent(PlayerView v, F.FlowView f)
        {
            F.EventV e = f.evt;
            int me = v.playerId;
            bool open = e.mode == 0 || e.mode == 2;
            var opts = new List<F.OptionV>(e.options);
            // La Cène (les trois yeux) : son pain va forcément à quelqu'un, pas de « Rien à déclarer »
            if (e.stage == 0 && e.mode == 5 && e.id != "cene" && opts.All(o => o.index != -1)) opts.Add(new F.OptionV { index = -1, label = "Rien à déclarer" });
            int rows = e.stage == 1 ? (e.judge == me ? 2 : 0) : opts.Count;
            float h = 330f + rows * (e.stage == 1 ? 110f : 92f) + (e.canExtra && !e.extraCast ? 92f : 0f);
            h = Mathf.Min(h, 900f);
            RectTransform panel = PaperPanel(_phase, 960, 570, 1240, h);
            panel.name = "Événement";
            float y = -h * 0.5f + 52f;
            TextMeshProUGUI t = Txt(panel, Caps(e.title), 34, UiKit.Ink, true, TextAlignmentOptions.Center, 8);
            Local(t.rectTransform, 0, y, 1160, 54);
            y += 62f;
            TextMeshProUGUI body = Txt(panel, e.stage == 1 ? (e.judge == me ? "Tu tiens le Marteau. Qui frappes-tu, et comment ?" : "Le Marteau est entre les mains de " + SeatName(e.judge) + ". Tout le monde recule d'un pas.") : e.text,
                21, UiKit.Ink, false);
            Local(body.rectTransform, 0, y + 22f, 1120, 80);
            body.textWrappingMode = TextWrappingModes.Normal;
            y += 82f;
            TextMeshProUGUI hint = Txt(panel, e.stage == 1 ? "" : ModeHint(e.mode), 16, UiKit.Muted, false);
            Local(hint.rectTransform, 0, y, 1120, 26);
            hint.fontStyle = FontStyles.Italic;
            y += 30f;

            if (e.vocal)
            {
                RectTransform badge = PaperPanel(_phase, 960, 570 - h * 0.5f - 34f, 360, 52);
                badge.GetComponent<Image>().color = UiKit.Red;
                TextMeshProUGUI bt = Txt(badge, "VOCAL OUVERT", 22, UiKit.Cream, true, TextAlignmentOptions.Center, 8);
                Local(bt.rectTransform, -50, 0, 240, 44);
                _vocalT = Txt(badge, "", 22, UiKit.Cream, true, TextAlignmentOptions.MidlineRight);
                Local(_vocalT.rectTransform, 120, 0, 90, 44);
                string key = e.id + "|" + e.title;
                if (key != _vocalKey) { _vocalKey = key; _vocalEnd = Now + Mathf.Max(0, e.discussSeconds); }
            }

            if (e.stage == 1)
            {
                if (e.judge != me) return;
                float x0 = -((f.seats.Count - 2) * 0.5f) * 250f;
                int k = 0;
                foreach (F.SeatV s in f.seats.Where(s => s.player != me))
                {
                    int target = s.player;
                    bool sel = _hammerTarget == target;
                    Button b = KitButton(panel, sel ? "bouton_jaune" : "bouton_creme", Caps(s.name), 0, 0, 230, 76, 19, UiKit.Ink, () => { _hammerTarget = target; Redraw(); });
                    Center(b, x0 + k * 250f, y + 46f);
                    k++;
                }
                y += 110f;
                float sx0 = -((e.sanctions.Count - 1) * 0.5f) * 370f;
                for (int i = 0; i < e.sanctions.Count; i++)
                {
                    F.OptionV sanc = e.sanctions[i];
                    string label = Caps(sanc.label) + (sanc.text.Length > 0 ? "\n<size=13><font-weight=400>" + sanc.text + "</font-weight></size>" : "");
                    Button b = KitButton(panel, "bouton_rouge", label, 0, 0, 350, 92, 18, UiKit.Cream, () => { int t0 = _hammerTarget; _hammerTarget = -1; PlayFlow(FK.Hammer, t0, sanc.index); });
                    b.interactable = _hammerTarget >= 0;
                    TextMeshProUGUI lt = b.GetComponentInChildren<TextMeshProUGUI>();
                    lt.textWrappingMode = TextWrappingModes.Normal;
                    Center(b, sx0 + i * 370f, y + 50f);
                }
                return;
            }

            bool voted = e.myVote != -2;
            foreach (F.OptionV o in opts)
            {
                F.OptionV opt = o;
                bool mine = voted && e.myVote == o.index;
                bool showText = o.text.Length > 0 && !o.label.ToLowerInvariant().Contains(o.text.ToLowerInvariant());
                string label = showText ? Caps(o.label) + "  <size=15><font-weight=400>— " + o.text + "</font-weight></size>" : Caps(o.label);
                Button btn = KitButton(panel, mine ? "bouton_jaune" : "bouton_creme", label, 0, 0, open ? 760 : 1000, 80, 20, UiKit.Ink, () => PlayFlow(FK.VoteEvent, opt.index));
                btn.interactable = !voted && o.allowed;
                DebugTarget("event:" + o.index, btn.targetGraphic);
                Center(btn, open ? -170f : 0f, y + 40f);
                TextMeshProUGUI lt = btn.GetComponentInChildren<TextMeshProUGUI>();
                lt.textWrappingMode = TextWrappingModes.Normal;
                lt.enableAutoSizing = true; lt.fontSizeMin = 13; lt.fontSizeMax = 20;
                if (open)
                {
                    // Main levée : on voit qui a voté quoi, en direct.
                    var names = e.ballots.Where(b => b.option == o.index).Select(b => SeatName(b.player)).ToList();
                    TextMeshProUGUI nt = Txt(panel, names.Count > 0 ? "✋ " + string.Join(", ", names) : "", 17, UiKit.Blue, true, TextAlignmentOptions.MidlineLeft);
                    Local(nt.rectTransform, 400f, y + 36f, 380f, 60f);
                    nt.textWrappingMode = TextWrappingModes.Normal;
                }
                y += 92f;
            }
            if (e.canExtra && !e.extraCast)
            {
                Button xb = KitButton(panel, "bouton_sombre", "BULLETIN EN PLUS" + (string.IsNullOrEmpty(e.extraLabel) ? "" : "  <size=14>— " + e.extraLabel + "</size>"), 0, 0, 760, 72, 18, UiKit.Cream, () => PlayFlow(FK.ExtraBallot));
                xb.name = "Bulletin en plus";
                Center(xb, 0, y + 40f);
                y += 92f;
            }
            TextMeshProUGUI st = Txt(panel, voted ? "Ton bulletin est déposé.   " + e.votedCount + " / " + f.playerCount : "Bulletins : " + e.votedCount + " / " + f.playerCount,
                18, voted ? UiKit.Blue : UiKit.Muted, true);
            Local(st.rectTransform, 0, h * 0.5f - 30f, 1000, 30);
        }

        private void DrawFlowHotel(PlayerView v, F.FlowView f)
        {
            Banner("Carole Hotel", 150);
            F.HotelV ho = f.hotel;
            TextMeshProUGUI sub = Txt(_phase, "Tu as dormi : +" + ho.healAmount + " PV.   ·   Tu as " + f.gold + " pièces.", 22, UiKit.Cream, false);
            Place(sub.rectTransform, 960, 226, 1400, 36);

            // À gauche : l'amélioration offerte, ou la carte à choisir pour un achat.
            RectTransform left = PaperPanel(_phase, 520, 600, 760, 640);
            left.name = "Chambre";
            TextMeshProUGUI lt = Txt(left, _pendingBuy >= 0 ? "QUELLE CARTE ?" : "UNE AMÉLIORATION OFFERTE", 24, UiKit.Ink, true, TextAlignmentOptions.Center, 5);
            Local(lt.rectTransform, 0, -270, 700, 40);
            IEnumerable<F.CardV> cards;
            if (_pendingBuy >= 0) cards = f.deck;
            else if (ho.action < 0) cards = f.deck.Where(c => c.upgradable);
            else cards = Enumerable.Empty<F.CardV>();
            var list = cards.Take(8).ToList();
            float y = -200f;
            if (_pendingBuy < 0 && ho.action >= 0)
            {
                TextMeshProUGUI done = Txt(left, "Amélioration prise. Le personnel sourit trop.", 20, UiKit.Blue, true);
                Local(done.rectTransform, 0, -170, 700, 40);
            }
            foreach (F.CardV c in list)
            {
                F.CardV card = c;
                string label = Caps(c.name) + "  <size=14><font-weight=400>— " + c.text + "</font-weight></size>";
                Button b = KitButton(left, "bouton_creme", label, 0, 0, 680, 58, 17, UiKit.Ink, () =>
                {
                    if (_pendingBuy >= 0) { int item = _pendingBuy; _pendingBuy = -1; PlayFlow(FK.Buy, item, card.index); }
                    else PlayFlow(FK.HotelAction, 1, card.index);
                });
                TextMeshProUGUI bt = b.GetComponentInChildren<TextMeshProUGUI>();
                bt.enableAutoSizing = true; bt.fontSizeMin = 11; bt.fontSizeMax = 17;
                Center(b, 0, y);
                y += 64f;
            }
            if (_pendingBuy >= 0)
            {
                Button cancel = KitButton(left, "bouton_creme", "ANNULER", 0, 0, 220, 56, 18, UiKit.Ink, () => { _pendingBuy = -1; Redraw(); });
                Center(cancel, 0, 280);
            }

            // À droite : le comptoir.
            RectTransform right = PaperPanel(_phase, 1380, 600, 920, 640);
            right.name = "Comptoir";
            TextMeshProUGUI rt = Txt(right, "LE COMPTOIR", 24, UiKit.Ink, true, TextAlignmentOptions.Center, 5);
            Local(rt.rectTransform, 0, -270, 860, 40);
            y = -200f;
            foreach (F.ShopItemV it in ho.shop.Take(7))
            {
                F.ShopItemV item = it;
                TextMeshProUGUI t = Txt(right, "<b>" + it.name + "</b>  <size=14>" + it.text + "</size>", 17, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                Local(t.rectTransform, -110, y, 640, 64);
                t.textWrappingMode = TextWrappingModes.Normal;
                t.overflowMode = TextOverflowModes.Truncate;
                Button b = KitButton(right, it.sold ? "bouton_creme" : "bouton_jaune", it.sold ? "VENDU" : it.price + " PIÈCES", 0, 0, 180, 56, 16, UiKit.Ink, () =>
                {
                    if (item.needsCard) { _pendingBuy = item.index; Redraw(); }
                    else PlayFlow(FK.Buy, item.index);
                });
                b.interactable = !it.sold && it.price <= f.gold && !ho.ready;
                Center(b, 340, y);
                y += 72f;
            }

            if (ho.ready)
            {
                TextMeshProUGUI w = Txt(_phase, "Tu es prêt. " + WaitFor(f), 24, UiKit.Cream, true);
                Place(w.rectTransform, 960, 920, 1000, 40);
                WaitDots.On(w, _art != null ? _art.Ui("sablier") : null);
                KitButton(_phase, "bouton_creme", "REVENIR", 960, 985, 240, 66, 22, UiKit.Ink, () => PlayFlow(FK.HotelReady, 0));
            }
            else KitButton(_phase, "bouton_jaune", "PRÊT", 960, 970, 280, 80, 28, UiKit.Ink, () => PlayFlow(FK.HotelReady));
        }

        private void DrawFlowOver(PlayerView v, F.FlowView f)
        {
            Veil(0.8f);
            F.OverV o = f.over;
            bool restes = o.winner == "restes";
            RectTransform panel = PaperPanel(_phase, 960, 560, 1300, 720);
            panel.name = "Fin";
            TextMeshProUGUI w = Txt(panel, restes ? "LES RESTES L'EMPORTENT" : "MELCHISEDEC L'EMPORTE", 22, restes ? UiKit.Green : UiKit.Red, true, TextAlignmentOptions.Center, 10);
            Local(w.rectTransform, 0, -300, 1200, 36);
            TextMeshProUGUI t = Txt(panel, Caps(o.title), 44, UiKit.Ink, true, TextAlignmentOptions.Center, 8);
            Local(t.rectTransform, 0, -240, 1200, 70);
            TextMeshProUGUI body = Txt(panel, o.text, 22, UiKit.Ink, false, TextAlignmentOptions.Top);
            Local(body.rectTransform, 180, -80, 820, 180);
            body.textWrappingMode = TextWrappingModes.Normal;
            if (o.possessedPlayer >= 0)
            {
                Texture2D tex = _art != null ? _art.HeroCard(SeatClass(o.possessedPlayer), out _) : null;
                RectTransform card = UiKit.Rect("Le possédé", panel);
                Local(card, -440, 40, 200, 312);
                var ri = card.gameObject.AddComponent<RawImage>();
                ri.texture = tex;
                ri.raycastTarget = false;
                if (tex == null) ri.color = UiKit.Muted;
                UiKit.InkOutline(card.gameObject, 3f);
                TextMeshProUGUI pn = Txt(panel, "LE POSSÉDÉ ÉTAIT\n<size=30>" + Caps(SeatName(o.possessedPlayer)) + "</size>", 18, UiKit.Red, true, TextAlignmentOptions.Center, 4);
                Local(pn.rectTransform, -440, 250, 400, 80);
            }
            TextMeshProUGUI stats = Txt(panel, "Chapitres franchis : " + o.chaptersCleared + "    ·    Exorcismes : " + o.exorcisms + "    ·    Erreurs du tribunal : " + o.wrongVerdicts,
                18, UiKit.Muted, false);
            Local(stats.rectTransform, 180, 120, 820, 30);
            if (_seats.LocalSeats)
            {
                Button b = KitButton(panel, "bouton_jaune", "NOUVELLE PARTIE", 0, 0, 340, 80, 24, UiKit.Ink, () => NewGameRequested?.Invoke());
                Center(b, 180, 250);
            }
        }

        // ------------------------------------------------------------------ carte du chapitre

        private static string NodePicto(int kind)
        {
            switch ((F.NodeKind)kind)
            {
                case F.NodeKind.Start: return "picto_fleche";
                case F.NodeKind.Combat: return "picto_epee";
                case F.NodeKind.Elite: return "picto_crane";
                case F.NodeKind.Mystery: return "picto_inconnu";
                case F.NodeKind.Hotel: return "picto_coeur";
                case F.NodeKind.Boss: return "picto_oeil";
                default: return "picto_oeil";
            }
        }

        private void DrawFlowMap(PlayerView v, F.FlowView f)
        {
            Veil(0.35f);
            RectTransform panel = PaperPanel(_phase, 960, 569, 1800, 922);
            panel.name = "Carte du chapitre";
            Frame(panel, 1800 - 46, 922 - 46, 3f);
            Texture2D mapSheet = _art != null ? _art.Decor("carte", f.chapterId) : null;
            if (mapSheet != null)
            {
                // La planche du chapitre, 24 images à 12 par seconde, dans l'intérieur du cadre, derrière les étapes.
                SheetPlayer sp = SheetPlayer.Make(_phase, "Décor de la carte", mapSheet);
                PlaceTL((RectTransform)sp.transform, 84, 132, 1752, 874);
            }
            else BuildMapDecor();

            var byId = f.map.nodes.ToDictionary(n => n.id);
            Vector2 P(F.NodeV n) => new Vector2(n.x, n.y);
            // Chemins : rouge pour le chemin parcouru, ocre vers les étapes choisissables, encre pâle pour le reste.
            foreach (F.NodeV n in f.map.nodes)
                foreach (int m in n.next)
                {
                    if (!byId.TryGetValue(m, out F.NodeV to)) continue;
                    bool walked = (n.state == 1 || n.state == 2) && (to.state == 1 || to.state == 2);
                    bool offer = n.state == 2 && to.state == 3;
                    Color col = walked ? UiKit.Red : offer ? UiKit.Ochre : new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.75f);
                    DotsStage(P(n), P(to), col, walked || offer ? 12f : 7f);
                }

            bool canVote = f.map.myVote < 0;
            foreach (F.NodeV n in f.map.nodes)
            {
                var kind = (F.NodeKind)n.kind;
                bool boss = kind == F.NodeKind.Boss, secret = kind == F.NodeKind.Secret;
                float size = boss ? 148f : n.state == 2 ? 108f : 96f;
                int opt = f.map.options.IndexOf(n.id);
                if (n.state == 3)
                {
                    Image rays = Img(_phase, "orbe_energie", "Rayons");
                    Place(rays.rectTransform, n.x, n.y, size * 1.75f, size * 1.75f);
                    if (!canVote) rays.color = new Color(1, 1, 1, f.map.myVote == opt ? 1f : 0.35f);
                    _spinners.Add(rays.rectTransform);
                }
                Color fill = n.state == 2 ? UiKit.Ochre : boss ? UiKit.Red : secret ? UiKit.Ink : UiKit.Cream;
                if (n.state == 1 && !boss) fill = new Color(0.83f, 0.78f, 0.68f);
                Image node = Img(_phase, "pastille_nombre", "Étape " + n.label);
                Place(node.rectTransform, n.x, n.y, size, size);
                node.color = fill;
                Image pic = Img(node.transform, NodePicto(n.kind), "Picto");
                Local(pic.rectTransform, 0, 0, size * 0.62f, size * 0.62f);
                if (boss) pic.color = UiKit.Cream;
                if (secret) { pic.color = UiKit.Ochre; Image tri = Img(node.transform, "picto_fleche", "Pyramide"); Local(tri.rectTransform, 0, -size * 0.06f, size * 0.8f, size * 0.8f); tri.color = new Color(0.88f, 0.67f, 0.21f, 0.55f); tri.transform.SetAsFirstSibling(); }
                if (n.state == 1) pic.color = new Color(pic.color.r, pic.color.g, pic.color.b, 0.55f);
                // Plaque du nom : opaque, sous l'étape, pour que les pointillés ne passent jamais dans l'écriture.
                string label = secret ? (f.map.secretRevealed && !string.IsNullOrEmpty(f.map.secretName) ? f.map.secretName : "???") : n.label;
                if (!string.IsNullOrEmpty(label))
                {
                    float pw = Mathf.Clamp(label.Length * 13f + 40f, 110f, 330f);
                    RectTransform plate = PaperPanel(_phase, n.x, n.y + size * 0.5f + 30f, pw, 34);
                    plate.name = "Plaque " + label;
                    plate.GetComponent<Image>().color = secret ? UiKit.Ink : UiKit.Cream;
                    plate.GetComponent<Image>().raycastTarget = false;
                    TextMeshProUGUI t = Txt(plate, Caps(label), 16, secret ? UiKit.Cream : UiKit.Ink, true, TextAlignmentOptions.Center, 3);
                    UiKit.Stretch(t.rectTransform);
                    t.enableAutoSizing = true; t.fontSizeMin = 10; t.fontSizeMax = 16;
                    if (secret)
                    {
                        TextMeshProUGUI z = Txt(_phase, "zone secrète", 15, UiKit.Ink, false);
                        Place(z.rectTransform, n.x, n.y + size * 0.5f + 64f, 240, 24);
                        z.fontStyle = FontStyles.Italic;
                    }
                }
                if (n.state == 3 && canVote && opt >= 0)
                {
                    int idx = opt;
                    MakeClickable(node, () => PlayFlow(FK.VotePath, idx));
                    _hoverables.Add((node.rectTransform, 1f, null));
                }
                // Mains levées : les cartes des joueurs qui ont voté pour cette étape, au-dessus.
                if (opt >= 0)
                {
                    var voters = f.map.ballots.Where(b => b.option == opt).ToList();
                    for (int k = 0; k < voters.Count; k++) Mini(voters[k].player, new Vector2(n.x - (voters.Count - 1) * 20f + k * 40f, n.y - size * 0.5f - 46f), 34f, 0f);
                }
                if (n.state == 2)
                {
                    float hx = n.x - (f.seats.Count - 1) * 24f;
                    foreach (F.SeatV s in f.seats) { Mini(s.player, new Vector2(hx, n.y - size * 0.5f - 58f), 46f, (hx - n.x) * -0.12f); hx += 48f; }
                }
            }

            RectTransform box = PaperPanel(_phase, 405, 186, 600, 92);
            box.name = "Vote du chemin";
            TextMeshProUGUI vt = Txt(box, canVote ? "CHOISISSEZ LE CHEMIN" : "TA MAIN EST LEVÉE", 25, UiKit.Ink, true, TextAlignmentOptions.Center, 6);
            Local(vt.rectTransform, 0, -18, 570, 36);
            TextMeshProUGUI vs = Txt(box, "Vote à main levée : chacun voit les votes. En cas d'égalité, le sort décide.   Votes : " + f.map.votedCount + " / " + f.playerCount, 15, UiKit.Ink, false);
            Local(vs.rectTransform, 0, 20, 570, 28);
        }

        private void Mini(int player, Vector2 p, float w, float rot)
        {
            Texture2D tex = _art != null ? _art.HeroCard(SeatClass(player), out _) : null;
            RectTransform hr = UiKit.Rect("Main levée " + SeatName(player), _phase);
            Place(hr, p.x, p.y, w, w * 1.5625f);
            hr.localEulerAngles = new Vector3(0, 0, rot);
            var ri = hr.gameObject.AddComponent<RawImage>();
            ri.texture = tex;
            ri.raycastTarget = false;
            if (tex == null) ri.color = UiKit.Muted;
            UiKit.InkOutline(hr.gameObject, 2f);
        }

        /// <summary>
        /// Décor de la carte, allégé : une échelle pâle qui sort par le haut, une main immense qui la tient (ses doigts pianotent),
        /// une soucoupe qui aspire un épi, la note du Complotiste dans la marge. Le reste est du papier.
        /// </summary>
        private void BuildMapDecor()
        {
            Color pale = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.22f);
            RectTransform decor = UiKit.Rect("Décor de la carte", _phase);
            UiKit.Stretch(decor);
            Image Rect0(string name, Color c, float cx, float cy, float w, float h, float rot = 0f)
            {
                Image im = Img(decor, "__aucun", name);
                im.sprite = null; im.color = c;
                Place(im.rectTransform, cx, cy, w, h);
                im.rectTransform.localEulerAngles = new Vector3(0, 0, rot);
                return im;
            }
            // L'échelle : deux montants légèrement penchés, des barreaux.
            float ax = 1236f, ay = 1020f, bx = 1276f, by = 120f;
            float len = Mathf.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            float ang = Mathf.Atan2(bx - ax, ay - by) * Mathf.Rad2Deg;
            Rect0("Montant", pale, (ax + bx) * 0.5f - 50f, (ay + by) * 0.5f, 7f, len, -ang);
            Rect0("Montant", pale, (ax + bx) * 0.5f + 50f, (ay + by) * 0.5f, 7f, len, -ang);
            for (float u = 40f; u < len; u += 64f)
            {
                float k = u / len;
                Rect0("Barreau", pale, ax + (bx - ax) * k, ay + (by - ay) * k, 100f, 5f, -ang);
            }
            // Deux anges minuscules y grimpent, un barreau à la fois.
            for (int i = 0; i < 2; i++)
            {
                Texture2D tex = _art != null ? LocArt.Of(_art.Card(i == 0 ? "cherubin" : "seraphin")) : null;
                RectTransform a = UiKit.Rect("Ange qui grimpe", decor);
                var ri = a.gameObject.AddComponent<RawImage>();
                ri.texture = tex; ri.raycastTarget = false;
                ri.color = new Color(1, 1, 1, tex != null ? 0.55f : 0f);
                float phase0 = i * 6.3f, speed = i == 0 ? 1.1f : 0.8f, side = i == 0 ? -20f : 22f;
                _mapAnim.Add((now, st) =>
                {
                    if (a == null) return;
                    float prog = st * speed + phase0;
                    int rung = Mathf.FloorToInt(prog);
                    float hop = Mathf.Min(1f, (prog - rung) * 3f);
                    float u = ((rung + hop) * 64f + 40f) % (len + 80f);
                    float k = u / len;
                    float x = ax + (bx - ax) * k + side, y = ay + (by - ay) * k - 10f * Mathf.Sin(hop * Mathf.PI);
                    Place(a, x, y, 30f, 47f);
                });
            }
            // La main qui tient le haut de l'échelle : quatre doigts qui pianotent.
            Color flesh = new Color(0.91f, 0.73f, 0.60f);
            for (int i = 0; i < 4; i++)
            {
                float fx = 1210f + i * 44f, baseLen = 104f + (i == 1 || i == 2 ? 16f : 0f);
                Image finger = Rect0("Doigt", flesh, fx, 110f + baseLen * 0.5f, 34f, baseLen);
                UiKit.InkOutline(finger.gameObject, 3f);
                RectTransform nail = Rect0("Ongle", UiKit.Cream, 0, 0, 18f, 16f).rectTransform;
                nail.SetParent(finger.transform, false);
                Local(nail, 0, baseLen * 0.5f - 14f, 18f, 16f);
                RectTransform fr = finger.rectTransform;
                int idx = i;
                _mapAnim.Add((now, st) =>
                {
                    if (fr == null) return;
                    float tap = 10f * Mathf.Max(0f, Mathf.Sin(st * 2.2f - idx * 0.7f));
                    float l = baseLen - tap;
                    Place(fr, fx, 110f + l * 0.5f, 34f, l);
                    Local(nail, 0, l * 0.5f - 14f, 18f, 16f);
                });
            }
            // La note du Complotiste, dans la marge, à l'encre rouge.
            TextMeshProUGUI note = Txt(decor, "qui tient l'échelle ?", 22, UiKit.Red, false, TextAlignmentOptions.MidlineLeft);
            PlaceTL(note.rectTransform, 1392, 172, 320, 34);
            note.fontStyle = FontStyles.Italic;
            note.rectTransform.localEulerAngles = new Vector3(0, 0, -2.3f);
            Rect0("Trait de la note", new Color(UiKit.Red.r, UiKit.Red.g, UiKit.Red.b, 0.85f), 1372, 184, 26, 2.5f, 8f);
            // La soucoupe : une roue d'yeux qui plane et aspire un épi.
            RectTransform saucer = UiKit.Rect("Soucoupe", decor);
            Image beam = Img(saucer, "__aucun", "Faisceau");
            beam.sprite = null; beam.color = new Color(UiKit.Ochre.r, UiKit.Ochre.g, UiKit.Ochre.b, 0.18f);
            Local(beam.rectTransform, 0, 110, 70, 200);
            Image ring = Img(saucer, "pastille_nombre", "Coque");
            ring.color = UiKit.Ochre;
            Local(ring.rectTransform, 0, 0, 120, 34);
            Image dome = Img(saucer, "pastille_nombre", "Dôme");
            dome.color = UiKit.Cream;
            Local(dome.rectTransform, 0, -14, 46, 30);
            dome.transform.SetAsFirstSibling();
            beam.transform.SetAsFirstSibling();
            var eyes = new List<Image>();
            for (int k = 0; k < 5; k++)
            {
                Image e = Img(saucer, "visee_point", "Œil");
                e.color = UiKit.Red;
                Local(e.rectTransform, -40 + k * 20, 2 + (k % 2) * 2, 9, 9);
                eyes.Add(e);
            }
            Image ear = Img(saucer, "picto_etoile", "Épi");
            ear.color = UiKit.Ochre;
            _mapAnim.Add((now, st) =>
            {
                if (saucer == null) return;
                Place(saucer, 300f + 40f * Mathf.Sin(st * 0.5f), 820f + 6f * Mathf.Sin(st * 1.3f), 10, 10);
                for (int k = 0; k < eyes.Count; k++) eyes[k].enabled = (st * 2f + k) % 5f < 4f;
                float u = (st % 4f) / 4f;
                Local(ear.rectTransform, 0, 190 - 160 * u, 22, 22);
                ear.rectTransform.localEulerAngles = new Vector3(0, 0, u * 280f);
            });
            foreach (var a in _mapAnim) a(Now, Step(Now));
        }

        // ------------------------------------------------------------------ boucle

        /// <summary>Petites phrases du bas d'écran : elles s'effacent quand le Lecteur parle (sa bande descend en bas hors combat).</summary>
        private readonly List<TextMeshProUGUI> _bottomNotes = new List<TextMeshProUGUI>();

        private void TickFlow(float now, float st)
        {
            // La page noire ouverte en combat : la bande du Lecteur (en haut, y 82 à 133) passait sur la tête de la page. Elle se retire.
            if (DebugShadowOpen && !Narrator.Bottom && Narrator.Showing) Narrator.Hide();
            bool talk = Narrator.Bottom && (Narrator.Showing || _lowStrips.Count > 0);
            foreach (TextMeshProUGUI t in _bottomNotes) if (t != null) t.alpha = talk ? 0f : 1f;
            if (_v != null && _v.phase != "Combat") Juice.ClearChains(); // aucun « ×N / dégâts » ne survit au combat, même animé en retard
            TickFez(now);
            TickCarnetBadge();
            TickPencil();
            for (int i = 0; i < _mapAnim.Count; i++) _mapAnim[i](now, st);
            if (_vocalT != null)
            {
                int left = Mathf.Max(0, Mathf.CeilToInt(_vocalEnd - now));
                _vocalT.text = left / 60 + ":" + (left % 60).ToString("00");
            }
        }
    }
}
