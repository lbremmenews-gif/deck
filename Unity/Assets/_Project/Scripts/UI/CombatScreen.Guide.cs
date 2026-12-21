using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Salem guide le premier joueur pendant la partie (demande de Loïc du 10 décembre) : à chaque situation nouvelle, une bulle dit
    /// quoi faire ; « COMPRIS » la range pour toujours, « NE PLUS M'AIDER » coupe le guide. Les textes, les places et le réglage :
    /// SalemGuide.cs. Ici : quelle bulle va avec ce que montre l'écran (GuideKey), et sa vie à l'écran (TickGuide).
    /// La bulle ne bloque rien : on peut jouer sans la lire. Elle se cache sous une fenêtre, la collection, le tableau d'enquête
    /// et la scène du pas. Une bulle restée quatre secondes à l'écran compte comme lue quand la situation passe.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private RectTransform _guideLayer, _guideBubble;
        private string _guideKey = "";
        private float _guideSince, _guideNextAt, _guideH;
        private const string GuideBye = "__au_revoir";

        /// <summary>
        /// Posé par GreyboxUI à chaque image : un écran passe devant la partie (« le sort est tombé sur toi » avant « j'accepte »,
        /// une cinématique, un film). Salem attend qu'il soit fermé (retour du PC du 11 déc. : une bulle sortait sous cet écran).
        /// </summary>
        public bool GuideWait;

        private RectTransform _carnetIconRt;        // l'icône du tableau d'enquête dans la barre du haut (CarnetIcon)
        private RectTransform _guideLine, _guideRing; // le trait d'encre et l'anneau de Salem vers cette icône
        private bool _guideTop;   // la bulle à l'écran est posée en haut (combat) : elle prend la bande du Lecteur
        // les phrases que la bulle couvrirait et qu'elle redit (sous-titre de la Veillée, « Clique une porte » des Backrooms) :
        // cachées tant que la bulle est là (règle de Loïc : rien ne chevauche rien, même une phrase qui dit la même chose)
        private readonly List<GameObject> _guideDoubles = new List<GameObject>();

        /// <summary>Une phrase que la bulle de Salem redit et couvrirait : cachée tant qu'une bulle est à l'écran, rendue quand elle part.</summary>
        private void GuideDouble(Component c)
        {
            if (c == null) return;
            _guideDoubles.RemoveAll(g => g == null);
            _guideDoubles.Add(c.gameObject);
            c.gameObject.SetActive(_guideBubble == null);
        }

        private void GuideDoubles(bool show)
        {
            _guideDoubles.RemoveAll(g => g == null);
            foreach (GameObject g in _guideDoubles) g.SetActive(show);
        }

        /// <summary>Tests : nombre de phrases cachées sous la bulle de Salem en ce moment.</summary>
        public int DebugGuideHidden { get { _guideDoubles.RemoveAll(g => g == null); int n = 0; foreach (GameObject g in _guideDoubles) if (!g.activeSelf) n++; return n; } }

        /// <summary>Tests : la bulle à l'écran (vide : aucune).</summary>
        public string DebugGuideKey => _guideBubble != null ? _guideKey : "";

        /// <summary>Tests : l'écran a une bulle à montrer (elle arrive dans un instant).</summary>
        public bool DebugGuidePending => SalemGuide.Enabled && GuideKey() != null;
        /// <summary>Tests : le chat de la bulle affichée est fait de pièces animées (queue, tête, yeux, bouche).</summary>
        public bool DebugGuideCatAnimated => SalemGuide.CatAnimated(_guideBubble);

        /// <summary>Tests : la bulle à l'écran, pour lire sa place.</summary>
        public RectTransform DebugGuideBubble => _guideBubble;

        /// <summary>Tests : clic sur « COMPRIS » ou sur « NE PLUS M'AIDER » de la bulle à l'écran.</summary>
        public bool DebugGuidePress(bool off) => SalemGuide.DebugPress(_guideBubble, off ? "Ne plus m'aider" : "Compris");

        private bool _guideHold; // tests : bulle posée à la main, gardée telle quelle jusqu'à DebugGuideShow(null)

        /// <summary>
        /// Tests (captures au clic, le guide coupé) : pose la bulle « key » à la place qu'elle aurait sur cet écran-ci, même déjà lue ;
        /// null la retire. Rend la bulle, pour lire sa place.
        /// </summary>
        public RectTransform DebugGuideShow(string key, bool withOff = false)
        {
            DropGuide();
            _guideHold = false;
            SalemGuide.Tip tip = key != null ? GuidePlace(SalemGuide.Get(key)) : null;
            if (tip == null || _stage == null || _popup == null) return null;
            if (_guideLayer == null) _guideLayer = Layer("Salem");
            _guideLayer.SetSiblingIndex(Mathf.Max(0, _popup.GetSiblingIndex() - 1));
            _guideKey = key; _guideSince = Now; _guideHold = true; _guideTop = tip.reader;
            _guideBubble = SalemGuide.Build(_guideLayer, _art, tip, () => DebugGuideShow(null), withOff ? (System.Action)(() => DebugGuideShow(null)) : null, out _guideH);
            SalemGuide.Place(_guideBubble, tip, _guideH, StageW, StageH);
            GuideDoubles(false);
            return _guideBubble;
        }

        /// <summary>La situation du moment qui a encore quelque chose à apprendre au joueur ; null : rien à dire.</summary>
        private string GuideKey()
        {
            F.FlowView f = Flow;
            if (_v == null || f == null || _v.over) return null;
            string First(params string[] keys)
            {
                foreach (string k in keys) if (k != null && !SalemGuide.Seen(k)) return k;
                return null;
            }
            switch ((F.FlowPhase)f.phase)
            {
                case F.FlowPhase.Bag:
                    return f.bag != null && f.bag.mine < 0 ? First("bagage") : null;
                case F.FlowPhase.Election:
                    return First(f.possessed ? "possede" : null, f.possessed ? "possede_carte" : null, PossDime(f), PossFinal(f), "election");
                case F.FlowPhase.Lantern:
                    if (f.grid == null) return null;
                    return First(f.possessed ? "possede" : null, f.possessed ? "possede_carte" : null, PossDime(f), PossFinal(f), f.grid.ballReady || f.grid.lantern >= 0 ? "boule_chef" : "boule_autres");
                case F.FlowPhase.GrandMap:
                    if (f.grid == null) return null;
                    return First(f.possessed ? "possede" : null, f.possessed ? "possede_carte" : null,
                        f.possessed && f.grid.coups.Exists(c => c.can) ? (f.eyesOn ? "possede_oeil_piege" : "possede_sabotage") : null, PossDime(f), PossFinal(f),
                        "carte", f.grid.totalSteps >= 1 ? "carte_hotel" : null);
                case F.FlowPhase.Place:
                    return First("lieu");
                case F.FlowPhase.Combat:
                {
                    F.CombatV c = f.combat;
                    if (c == null) return null;
                    if (c.iAmBoss) return First("melchisedech");
                    if (f.grid != null && f.grid.revelation) return null; // le combat de la Révélation a ses propres écrans
                    F.HeroV me = null;
                    foreach (F.HeroV h in c.heroes) if (h.id == c.myHero) me = h;
                    if (me == null || !me.alive || me.ended || c.announcing) return null;
                    bool stuck = c.energy <= 0 || !c.hand.Exists(k => k.playable);
                    // dans l'ordre : jouer une carte, lire les anges, finir son tour ; au tour suivant, les mots expliqués au survol
                    // le possédé : son objectif secret, après sa première carte (il sait déjà jouer)
                    bool obj = f.possessed && f.secret != null && !string.IsNullOrEmpty(f.secret.objectiveName) && (me.played >= 1 || stuck);
                    bool eye = f.possessed && f.secret != null && f.secret.eyesOn && f.secret.eyeReady && (me.played >= 1 || stuck);
                    return First("combat_cartes", f.grid != null && f.grid.canReveal ? "possede_reveler" : null, obj ? "possede_objectif" : null, eye ? "possede_yeux" : null, me.played >= 1 || stuck ? "combat_anges" : null, stuck ? "combat_fin" : null,
                        c.round >= 2 ? "combat_mots" : null);
                }
                case F.FlowPhase.Reward:
                    // après l'image de fin du combat (VICTOIRE, ou le procès-verbal) : la bulle arrive sur l'écran du choix
                    if (f.reward == null || f.reward.done || !_rewardIntroDone) return null;
                    return First(f.reward.packSize > 1 ? "paquets" : "souvenir");
                case F.FlowPhase.Event:
                    if (f.evt == null || f.evt.stage != 0) return null;
                    return First(f.evt.canSpoil && !f.evt.spoil ? (f.eyesOn ? "possede_gacher_yeux" : "possede_gacher") : null, f.evt.myVote == -2 ? "evenement" : null);
                case F.FlowPhase.Hotel:
                    if (f.hotel == null || f.hotel.ready) return null;
                    bool slot = f.hotel.slot != null && f.hotel.slot.open, devil = f.hotel.devil != null && f.hotel.devil.open;
                    return _hotelView == 1 ? First("bazar") : _hotelView == 0 ? First("hotel", slot ? "manchot_hall" : null, devil ? "diable_hall" : null) : _hotelView == 3 && slot ? First("manchot") : null;
                case F.FlowPhase.Trial:
                    return First("epreuve");
                case F.FlowPhase.Vigil:
                    return f.vigil != null && !f.vigil.ready ? First("veillee") : null;
                case F.FlowPhase.Tribunal:
                    if (f.tribunal == null) return null;
                    // d'abord le tableau d'enquête (s'il y a des indices dans cette partie), puis l'étape
                    string board = f.clues ? "tribunal_tableau" : null;
                    if (f.tribunal.stage == 0) return f.tribunal.deposed ? null : First(board, "depositions");
                    return f.tribunal.myVote == -2 ? First(board, "tribunal") : null;
                case F.FlowPhase.Council:
                    return First("conseil", f.possessed && f.council != null && f.council.canTrap ? "possede_piege" : null);
                default:
                    return null;
            }
        }

        /// <summary>Le possédé a de la Dîme : la bulle qui dit d'où elle vient et à quoi elle sert.</summary>
        private static string PossDime(F.FlowView f) => f.possessed && f.secret != null && f.secret.active && f.secret.dime > 0 ? "possede_dime" : null;

        /// <summary>Le possédé arrive au dernier étage : ce qui rendra son Melchisédech plus fort.</summary>
        private static string PossFinal(F.FlowView f) => f.possessed && f.grid != null && f.grid.on && f.grid.floors > 1 && f.grid.floor >= f.grid.floors - 1 ? (f.eyesOn ? "possede_final_yeux" : "possede_final") : null;

        /// <summary>À chaque image : la bulle qui va avec l'écran, son arrivée, sa respiration, sa sortie.</summary>
        private void TickGuide(float now)
        {
            if (_stage == null || _popup == null) return;
            if (_guideHold) { if (_guideBubble != null) { Narrator.Yield = _guideTop; TickGuidePointer(now); return; } _guideHold = false; }
            bool hidden = GuideWait || _popupOpen || _colOpen || _colOnly || InputBlocked || DebugBoardOpen || _stepLayer != null || NoticeOpen || DebugSilencePopup || _shareLayer != null; // le billet d'une fiche montrée passe devant Salem
            string key = SalemGuide.Enabled && !hidden ? GuideKey() : null;
            if (_guideBubble != null && _guideKey == GuideBye)
            {
                // l'au revoir de Salem : cinq secondes, ou « COMPRIS »
                if (hidden || now - _guideSince >= 5f) DropGuide();
            }
            else if (_guideBubble != null && key != _guideKey)
            {
                // la situation est passée : lue si la bulle a eu le temps d'être lue (cachée par une fenêtre : elle reviendra)
                if (!hidden && now - _guideSince >= 4f) SalemGuide.MarkSeen(_guideKey);
                DropGuide();
                _guideNextAt = now + 0.35f;
            }
            if (_guideBubble == null)
            {
                if (key == null || now < _guideNextAt) return;
                SalemGuide.Tip tip = GuidePlace(SalemGuide.Get(key));
                if (tip == null) return;
                if (_guideLayer == null) _guideLayer = Layer("Salem");
                _guideKey = key; _guideSince = now;
                _guideBubble = SalemGuide.Build(_guideLayer, _art, tip, key == "tribunal_tableau" ? (System.Action)GuideOpenBoard : GuideOk, GuideOff, out _guideH);
                SalemGuide.Place(_guideBubble, tip, _guideH, StageW, StageH);
                GuideDoubles(false);
                _guideTop = tip.reader;
                Sfx.Varied("miaou", 0.35f, 0.08f);
            }
            // une bulle posée en haut (combat) prend la bande du Lecteur : sa phrase attend que la bulle s'en aille
            Narrator.Yield = _guideTop;
            // sous les fenêtres (menu Échap, deck), au-dessus de tout le reste de la partie
            _guideLayer.SetSiblingIndex(Mathf.Max(0, _popup.GetSiblingIndex() - 1));
            // la bulle arrive en grossissant un peu ; Salem respire
            float k = Mathf.Clamp01((now - _guideSince) / 0.18f);
            float s = 0.92f + 0.08f * (1f - (1f - k) * (1f - k));
            _guideBubble.localScale = new Vector3(s, s, 1f);
            TickGuidePointer(now);
            RectTransform cat = SalemGuide.CatOf(_guideBubble);
            if (cat != null) cat.localScale = new Vector3(1f, 1f + 0.015f * Mathf.Sin(now * 2.2f), 1f);
            SalemGuide.AnimateCat(cat, now, _guideSince);
        }

        /// <summary>
        /// La place de la bulle sur cet écran-ci. Le possédé, sur la carte, a ses sabotages au bas de la page de droite (y 890 à 1006)
        /// et ce qui a été dit sur la Porte juste au-dessus (y 663 à 872) : la page de droite n'a plus de place. Sa bulle se pose sur le
        /// plateau, du côté loin de l'épingle (deux rangées en haut, ou en bas) : les cases voisines, celles qu'il sabote, restent libres.
        /// </summary>
        private SalemGuide.Tip GuidePlace(SalemGuide.Tip tip)
        {
            if (tip == null) return null;
            F.FlowView f = Flow;
            // l'objectif du combat, écrit dans la bulle
            if (tip.text != null && tip.text.Contains("{objectif}"))
            {
                string o = f != null && f.secret != null && !string.IsNullOrEmpty(f.secret.objectiveName) ? "« " + f.secret.objectiveName + " »" : "dans l'ONGLET SOMBRE";
                tip = new SalemGuide.Tip { key = tip.key, text = tip.text.Replace("{objectif}", o), x = tip.x, y = tip.y, bottom = tip.bottom, w = tip.w, reader = tip.reader, strip = tip.strip, catIn = tip.catIn, okLabel = tip.okLabel };
            }
            // les Backrooms : sur la feuille scotchée au mur (x 884 à 1742), sur la phrase d'aide (y 735) ; les portes et le bouton du possédé (y 927) restent libres
            // plus large (x 900 à 1730) : trois lignes au plus, la bulle reste sous les quatre cases du vote secret (y 676 à 705)
            if (f != null && (F.FlowPhase)f.phase == F.FlowPhase.Event && DebugBackroomsRoom) { var bt = tip.At(900f, 918f, true); bt.w = 830f; return bt; } // finit au-dessus du bouton du possédé (y 927)
            // un événement dans son lieu (CombatScreen.Scenes.cs) : les réponses sont dans la moitié gauche ; la bulle se pose comme aux Backrooms,
            // au bas de la feuille de droite (x 884 à 1742), sur la phrase d'aide qui dit la même chose
            if (f != null && (F.FlowPhase)f.phase == F.FlowPhase.Event && DebugSceneOn && DebugSceneObjets > 0) return tip.At(960f, 918f, true);
            // la chambre du Christ cosmique : pareil, au bas de la feuille de droite
            if (f != null && DebugChristOn) return tip.At(960f, 918f, true);
            // un événement où l'on nomme un joueur (Le Fez) : les cartes des joueurs prennent la page (x 525 à 1535, la mienne comprise).
            // Une bulle étroite, sur la petite carte de l'événement à gauche (décor, x 107 à 417, y 318 à 802), avec un texte à elle.
            if (f != null && (F.FlowPhase)f.phase == F.FlowPhase.Event && f.evt != null && f.evt.stage == 0 && (f.evt.mode == 2 || f.evt.mode == 5) && tip.key == "evenement")
                return new SalemGuide.Tip { key = tip.key, x = 8f, y = 330f, w = 505f, text = "Ici, on désigne un joueur. Discutez, puis clique sa carte. La tienne ne se clique pas." };
            if (f == null || !f.possessed || f.grid == null || f.grid.coups.Count == 0) return tip;
            var ph = (F.FlowPhase)f.phase;
            if (ph != F.FlowPhase.Election && ph != F.FlowPhase.Lantern && ph != F.FlowPhase.GrandMap) return tip;
            float cell = GridSide / Mathf.Max(1, f.grid.n);
            const float h = 214f; // une bulle de quatre lignes
            // en haut si la rangée au-dessus de l'épingle commence sous la bulle ; sinon en bas
            bool up = GridY0 + (f.grid.y - 1) * cell >= GridY0 + 4f + h;
            return up ? tip.At(GridX0, GridY0 + 4f, false) : tip.At(GridX0, GridY0 + GridSide - 4f, true);
        }

        /// <summary>« OUVRIR LE TABLEAU » : la bulle est lue, le tableau d'enquête s'ouvre.</summary>
        private void GuideOpenBoard()
        {
            GuideOk();
            OpenBoard();
        }

        /// <summary>
        /// Au tribunal, Salem montre le tableau d'enquête : un trait d'encre rouge part du haut de sa bulle jusqu'à l'icône du carnet,
        /// dans la barre du haut, et un anneau bat autour d'elle. Recalculé à chaque image (la barre du haut se redessine).
        /// </summary>
        private void TickGuidePointer(float now)
        {
            bool want = _guideBubble != null && _guideKey == "tribunal_tableau" && _carnetIconRt != null && _carnetIconRt.gameObject.activeInHierarchy;
            if (!want)
            {
                if (_guideLine != null) { DestroyNow(_guideLine.gameObject); _guideLine = null; }
                if (_guideRing != null) { DestroyNow(_guideRing.gameObject); _guideRing = null; }
                return;
            }
            if (_guideLine == null)
            {
                Image l = Img(_guideLayer, "__aucun", "Trait de Salem"); l.sprite = null; l.color = UiKit.Red; _guideLine = l.rectTransform;
                Image r = Img(_guideLayer, "__aucun", "Anneau de Salem"); r.sprite = null; r.color = new Color(0, 0, 0, 0); _guideRing = r.rectTransform;
                for (int i = 0; i < 4; i++)
                {
                    Image b = Img(_guideRing, "__aucun", "Bord"); b.sprite = null; b.color = UiKit.Red;
                    b.rectTransform.anchorMin = new Vector2(i == 1 ? 1f : 0f, i == 2 ? 1f : 0f);
                    b.rectTransform.anchorMax = new Vector2(i == 3 ? 0f : 1f, i == 0 ? 0f : 1f);
                    b.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    b.rectTransform.sizeDelta = i % 2 == 0 ? new Vector2(0f, 4f) : new Vector2(4f, 0f);
                    b.rectTransform.anchoredPosition = Vector2.zero;
                }
                _guideBubble.SetAsLastSibling();
            }
            Rect icon = StageRectOf(_carnetIconRt);
            float pulse = 1f + 0.08f * Mathf.Sin(now * 6f);
            Place(_guideRing, icon.center.x, icon.center.y, (icon.width + 18f) * pulse, (icon.height + 14f) * pulse);
            // du haut de la bulle (au-dessus de « SALEM », côté droit) jusqu'au bas de l'anneau
            Vector2 a = new Vector2(_guideBubble.anchoredPosition.x + _guideBubble.sizeDelta.x - 120f, -_guideBubble.anchoredPosition.y);
            Vector2 b2 = new Vector2(icon.center.x, icon.yMax + 8f);
            Vector2 d = b2 - a;
            Place(_guideLine, (a.x + b2.x) * 0.5f, (a.y + b2.y) * 0.5f, d.magnitude, 4f);
            _guideLine.localEulerAngles = new Vector3(0f, 0f, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        private void DropGuide()
        {
            if (_guideBubble != null) DestroyNow(_guideBubble.gameObject);
            _guideBubble = null;
            if (_guideLine != null) { DestroyNow(_guideLine.gameObject); _guideLine = null; }
            if (_guideRing != null) { DestroyNow(_guideRing.gameObject); _guideRing = null; }
            _guideTop = false;
            Narrator.Yield = false;
            GuideDoubles(true);
        }

        /// <summary>« COMPRIS » : cette bulle ne reviendra plus ; la suivante arrive.</summary>
        private void GuideOk()
        {
            if (_guideKey != GuideBye) SalemGuide.MarkSeen(_guideKey);
            DropGuide();
            _guideNextAt = Now + 0.5f;
        }

        /// <summary>« NE PLUS M'AIDER » : Salem se tait. Il revient par le menu Échap.</summary>
        private void GuideOff()
        {
            SalemGuide.Tip from = GuidePlace(SalemGuide.Get(_guideKey));
            SalemGuide.Wanted = false;
            DropGuide();
            if (from == null || _guideLayer == null) return;
            var bye = new SalemGuide.Tip { key = GuideBye, text = "Entendu, je me tais. Si tu changes d'avis : Échap, puis CONSEILS DE SALEM.", x = from.x, y = from.y, bottom = from.bottom, w = from.w, reader = from.reader, strip = from.strip, catIn = from.catIn };
            _guideKey = GuideBye; _guideSince = Now;
            _guideBubble = SalemGuide.Build(_guideLayer, _art, bye, DropGuide, null, out _guideH);
            SalemGuide.Place(_guideBubble, bye, _guideH, StageW, StageH);
            GuideDoubles(false);
            _guideTop = bye.reader;
        }

        /// <summary>Le réglage, dans le menu Échap : oui ou non, et « tout redire ».</summary>
        private void GuideMenuRow(RectTransform panel, float y)
        {
            TextMeshProUGUI l = Txt(panel, "CONSEILS DE SALEM", 20, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            Local(l.rectTransform, -200f, y, 240f, 40f);
            bool on = SalemGuide.Wanted;
            Button yes = KitButton(panel, on ? "onglet_jaune" : "onglet_creme", "OUI", 0, 0, 90, 50, 16, UiKit.Ink, () => { SalemGuide.Wanted = true; ShowMenuPopup(); });
            Center(yes, -5f, y);
            Button no = KitButton(panel, on ? "onglet_creme" : "onglet_jaune", "NON", 0, 0, 90, 50, 16, UiKit.Ink, () => { SalemGuide.Wanted = false; DropGuide(); ShowMenuPopup(); });
            Center(no, 90f, y);
            Button again = KitButton(panel, "onglet_creme", "TOUT REDIRE", 0, 0, 170, 50, 15, UiKit.Ink, () => { SalemGuide.Restart(); ClosePopup(); });
            Center(again, 230f, y);
        }
    }
}
