using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using FK = Deck.Rules.Flow.IntentKind;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// L'écran de jeu, disposé comme les jeux de deck du genre mais entièrement dans la DA :
    /// héros à gauche, anges à droite avec leur intention, main en éventail en bas, orbe d'énergie, pioche, défausse,
    /// bouton de fin de tour ; puis, hors combat, butin, carte du chapitre, événement, camp et vote sur le même décor.
    /// Il ne lit que la PlayerView et n'émet que des PlayerIntent : il marche pareil en local et en ligne.
    /// Toutes les positions sont données sur une toile de 1920 × 1080 (origine en haut à gauche), comme la maquette.
    /// Le mouvement avance par pas de 1/12 s, avec un léger tremblement, comme le reste de la DA.
    /// </summary>
    public sealed partial class CombatScreen : MonoBehaviour
    {
        public event Action<PlayerIntent> IntentChosen;
        public event Action<int> SeatChosen;
        public event Action NewGameRequested;
        public event Action BotsToggled;
        public event Action LengthToggled;

        public const float StageW = 1920f, StageH = 1080f;
        private const float TableY = 722f;
        private const float HandCardW = 208f, HoverCardW = 280f, FaceW = 384f, FaceH = 600f;

        public static float Step(float t) => Mathf.Floor(t * 12f) / 12f;
        private static float Ease(float x) { x = Mathf.Clamp01(x); return 1f - Mathf.Pow(1f - x, 3f); }

        private float _timeShift;
        private bool _stampRewardSeen;
        private float _stampRewardAt;
        /// <summary>Pour le test : nombre de fois où la file des tampons a été jetée à la fin d'un combat.</summary>
        public int DebugStampQueueDrops;
        private float Now => Juice.Now + _timeShift; // figée pendant les arrêts sur image

        private GreyboxArt _art;
        private Camera _cam;
        private RectTransform _root, _stage;
        private RectTransform _back, _units, _pets, _hud, _hand, _fx, _aim, _phase, _banner, _seatBar, _popup;
        private RectTransform _focusLayer;
        private Image _focusVeil;
        private Image _decor;

        // HUD
        private TextMeshProUGUI _chapterT, _roundT, _corrT, _journalT, _energyT, _drawT, _discardT, _pioLabel, _defLabel, _endT;
        /// <summary>Pour le test : le compte d'énergie, écrit dans le soleil (bas à gauche).</summary>
        public TextMeshProUGUI DebugEnergyText;
        private Image _corrFill, _endImg;
        private Button _endBtn;
        private RectTransform _endRt, _powersRt, _journalRt;
        private TextMeshProUGUI _powersT;
        private Button _powersBtn;

        private PlayerView _v;
        private IReadOnlyList<EventLine> _log = Array.Empty<EventLine>();
        private GreyboxUI.SeatBarInfo _seats = new GreyboxUI.SeatBarInfo();
        private string _status = "";
        private string _seatSignature = "";
        private string _phaseSignature = "", _phaseCore = "";
        public int DebugBoardKeptScene;
        public bool FusainDecor;

        // ------------------------------------------------------------------ construction

        public void Build(RectTransform root, Camera cam, GreyboxArt art)
        {
            _root = root;
            _cam = cam;
            _art = art;
            FusainDecor = art == null || !art.tableSombre;

            // Décor : couvre tout l'écran, quelle que soit sa forme.
            RectTransform decorBox = UiKit.Rect("Décor", root);
            UiKit.Stretch(decorBox);
            decorBox.gameObject.AddComponent<RectMask2D>();
            _decor = Img(decorBox, FusainDecor ? "decor_combat_fusain" : "decor_combat", "Décor plein écran");
            _decor.color = _decor.sprite != null ? Color.white : UiKit.Cream;
            var fit = _decor.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = StageW / StageH;

            _stage = UiKit.Rect("Toile 1920x1080", root);
            _stage.anchorMin = _stage.anchorMax = new Vector2(0.5f, 0.5f);
            _stage.pivot = new Vector2(0.5f, 0.5f);
            _stage.sizeDelta = new Vector2(StageW, StageH);

            _chapterLayer = Layer("Décor du chapitre");
            _back = Layer("Encre derrière les cartes");
            _units = Layer("Héros et anges");
            // les familiers (et leurs étiquettes « Morsure 3 ») devant les héros, mais sous la main : une carte survolée les couvre
            _pets = Layer("Familiers");
            _flockLayer = Layer("Moutons");   // les moutons de M, devant les héros (CombatScreen.LiveGames16.cs)
            _hud = Layer("Table");
            // mes fioles suspendues sous la barre, et leur étiquette (CombatScreen.FiolesVisibles.cs) : sous la main et les fenêtres
            _rackLayer = Layer("Fioles suspendues");
            _hand = Layer("Main");
            RectTransform veilLayer = Layer("Voile du coup");
            _focusLayer = Layer("Carte en vedette");
            _fx = Layer("Effets");
            _aim = Layer("Visée");
            RectTransform feelLayer = Layer("Ressenti");
            _phase = Layer("Hors combat");
            _banner = Layer("Bandeau");
            // une fiole qui arrive : sa fiche, puis son vol jusqu'à sa poche, par-dessus la barre
            _arriveLayer = Layer("Fiole qui arrive");
            _seatBar = Layer("Sièges (test local)");
            _noticeLayer = Layer("Compte rendu");
            _memoryLayer = Layer("Souvenir interdit");
            // les fenêtres (menu Échap, grilles de cartes) passent devant un compte rendu ou un souvenir resté à l'écran
            _popup = Layer("Fenêtres");
            RectTransform readerLayer = Layer("Lecteur");
            if (!_colOnly)
            {
                Juice.Bind(feelLayer, art != null ? art.font : null, art != null ? art.fontBold : null);
                Narrator.Bind(readerLayer, art != null ? art.font : null);
            }

            _focusVeil = Img(veilLayer, "__aucun", "Voile");
            _focusVeil.sprite = null;
            PlaceTL(_focusVeil.rectTransform, -400, -400, StageW + 800, StageH + 800);
            _focusVeil.color = new Color(0.114f, 0.102f, 0.137f, 0f);

            BuildBanner();
            BuildHud();
            BuildAim();
            FitStage();
        }

        // ------------------------------------------------------------------ décor animé du chapitre (combat)

        private RectTransform _chapterLayer;
        private SheetPlayer _chapterDecor;
        private string _chapterDecorId = "";
        private Texture2D _fightSheet;
        private string _fightMiss = "";

        /// <summary>
        /// En combat, la planche du chapitre (Art/Decors/decor_combat_&lt;chapitre&gt;.png) s'anime derrière les héros et les anges,
        /// étirée sur toute la scène ; le grand soleil générique disparaît alors du fond au fusain (lavis et ligne de sol gardés).
        /// </summary>
        private void UpdateChapterDecor(bool combat)
        {
            if (_chapterLayer == null) return;
            // Le lieu peint du combat (CombatScreen.Backdrop.cs) remplace le papier et la planche au trait, quand son image existe.
            bool painted = UpdateFightBack(combat);
            string id = combat && !painted && Flow != null ? Flow.chapterId ?? "" : "";
            // Un décor par combat : Resources/Decors/decor_combat_<rencontre>.png (12 images, 4 x 3, 6 images par seconde),
            // chargé à la demande pour ne garder qu'une planche en mémoire. Sans planche pour la rencontre : celle du chapitre.
            string fight = combat && !painted && Flow != null && Flow.combat != null ? Flow.combat.encounterId ?? "" : "";
            bool own = false;
            Texture2D sheet = null;
            if (fight.Length > 0)
            {
                if (fight == _chapterDecorId) { sheet = _fightSheet; own = sheet != null; }
                else if (fight != _fightMiss) { sheet = Resources.Load<Texture2D>("Decors/decor_combat_" + fight); own = sheet != null; if (!own) _fightMiss = fight; }
            }
            if (own) id = fight;
            else sheet = _art != null && id.Length > 0 ? _art.Decor("combat", id) : null;
            if (sheet == null) id = "";
            if (id != _chapterDecorId)
            {
                _chapterDecorId = id;
                if (_chapterDecor != null) DestroyNow(_chapterDecor.gameObject);
                _chapterDecor = null;
                if (_fightSheet != null && _fightSheet != sheet) Resources.UnloadAsset(_fightSheet);
                _fightSheet = own ? sheet : null;
                if (sheet != null)
                {
                    _chapterDecor = own ? SheetPlayer.Make(_chapterLayer, "Décor " + id, sheet, 4, 3) : SheetPlayer.Make(_chapterLayer, "Décor " + id, sheet);
                    if (own) _chapterDecor.fps = 6f;
                    UiKit.Stretch((RectTransform)_chapterDecor.transform);
                }
                if (_decor != null && FusainDecor && _art != null)
                {
                    Sprite s = _art.Ui(sheet != null ? "decor_combat_fusain_nu" : "decor_combat_fusain");
                    if (s != null) _decor.sprite = s;
                }
            }
            _chapterLayer.gameObject.SetActive(_chapterDecor != null || painted);
        }

        private RectTransform _topStage;

        /// <summary>
        /// Toile du dessus (mêmes repères 1920 x 1080), posée au-dessus des effets de classe de GreyboxUI :
        /// les mots tamponnés, le compteur d'enchaînement et le sous-titre du Lecteur ne passent jamais sous la grande carte d'un coup.
        /// </summary>
        public void BuildTop(Transform parent)
        {
            _topStage = UiKit.Rect("Toile du dessus 1920x1080", parent);
            _topStage.anchorMin = _topStage.anchorMax = new Vector2(0.5f, 0.5f);
            _topStage.pivot = new Vector2(0.5f, 0.5f);
            _topStage.sizeDelta = new Vector2(StageW, StageH);
            RectTransform feel = UiKit.Rect("Ressenti", _topStage); UiKit.Stretch(feel);
            RectTransform reader = UiKit.Rect("Lecteur", _topStage); UiKit.Stretch(reader);
            Juice.Bind(feel, _art != null ? _art.font : null, _art != null ? _art.fontBold : null);
            Narrator.Bind(reader, _art != null ? _art.font : null);
            FitStage();
        }

        private RectTransform Layer(string name)
        {
            RectTransform rt = UiKit.Rect(name, _stage);
            UiKit.Stretch(rt);
            return rt;
        }

        private void OnRectTransformDimensionsChange() => FitStage();

        private void FitStage()
        {
            if (_root == null || _stage == null) return;
            Rect r = _root.rect;
            if (r.width < 1f || r.height < 1f) return;
            float s = Mathf.Min(r.width / StageW, r.height / StageH);
            _stage.localScale = new Vector3(s, s, 1f);
            if (_topStage != null) _topStage.localScale = new Vector3(s, s, 1f);
            Vector2 shake = Juice.ShakeOffset;
            _stage.anchoredPosition = new Vector2(shake.x * s, -shake.y * s);
        }

        // ------------------------------------------------------------------ petites fabriques

        private static void Place(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(cx, -cy);
        }

        private static void PlaceTL(RectTransform rt, float x, float y, float w, float h) => Place(rt, x + w * 0.5f, y + h * 0.5f, w, h);

        /// <summary>Place un enfant par rapport au centre de son parent (y vers le bas).</summary>
        private static void Local(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
        }

        private Image Img(Transform parent, string sprite, string name = null)
        {
            RectTransform rt = UiKit.Rect(name ?? sprite, parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = _art != null ? _art.Ui(sprite) : null;
            im.raycastTarget = false;
            if (im.sprite == null) im.color = new Color(0.93f, 0.89f, 0.78f, 1f);
            return im;
        }

        private TextMeshProUGUI Txt(Transform parent, string s, float size, Color c, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.Center, float spacing = 0f)
        {
            TextMeshProUGUI t = UiKit.Text(parent, s, size, c);
            if (_art != null)
            {
                TMP_FontAsset f = bold ? (_art.fontBold != null ? _art.fontBold : _art.font) : _art.font;
                if (f != null) t.font = f;
            }
            if (bold && (_art == null || _art.fontBold == null)) t.fontStyle = FontStyles.Bold;
            t.alignment = align;
            t.characterSpacing = spacing;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        private static string Caps(string s) => (s ?? "").ToUpperInvariant().Replace("MANON", "MAnon");   // ce nom-là s'écrit toujours comme cela

        private Button KitButton(Transform parent, string sprite, string label, float cx, float cy, float w, float h, float size, Color textColor, Action onClick)
        {
            Image im = Img(parent, sprite, "Bouton " + label);
            Place(im.rectTransform, cx, cy, w, h);
            return MakeButton(im, label, size, textColor, onClick);
        }

        private Button MakeButton(Image im, string label, float size, Color textColor, Action onClick)
        {
            im.raycastTarget = true;
            var b = im.gameObject.AddComponent<Button>();
            b.targetGraphic = im;
            ColorBlock cb = b.colors;
            cb.highlightedColor = new Color(1f, 0.96f, 0.86f);
            cb.pressedColor = new Color(0.86f, 0.80f, 0.70f);
            cb.disabledColor = new Color(0.72f, 0.70f, 0.66f, 1f);
            cb.fadeDuration = 0.05f;
            b.colors = cb;
            b.onClick.AddListener(() => Sfx.Varied("clic", 0.6f, 0.05f));
            if (onClick != null) b.onClick.AddListener(() => onClick());
            TextMeshProUGUI t = Txt(im.transform, label, size, textColor, true, TextAlignmentOptions.Center, size * 0.12f);
            UiKit.Stretch(t.rectTransform);
            t.margin = new Vector4(10f, 0f, 16f, 10f); // les boutons du kit portent leur ombre en bas à droite
            t.name = "Libellé";
            // un mot qui irait d'un bord à l'autre du bouton rapetisse un peu : il garde de l'air de chaque côté
            float wide = im.rectTransform.sizeDelta.x, air = Mathf.Clamp(wide * 0.035f, 3f, 16f), room = wide - 26f - 2f * air;
            if (room > 40f && t.Measure(label).x > room) { t.margin = new Vector4(10f + air, 0f, 16f + air, 10f); t.enableAutoSizing = true; t.fontSizeMin = size * 0.55f; t.fontSizeMax = size; t.textWrappingMode = TextWrappingModes.NoWrap; }
            return b;
        }

        private RectTransform Bar(Transform parent, float x, float y, float w, float h, out Image fill, out TextMeshProUGUI label, bool fine = false)
        {
            RectTransform bar = UiKit.Rect("Barre de vie", parent);
            Local(bar, x, y, w, h);
            string pre = fine ? "barre_fine_" : "barre_";
            Image bg = Img(bar, pre + "fond");
            UiKit.Stretch(bg.rectTransform);
            fill = Img(bar, pre + "plein");
            UiKit.Stretch(fill.rectTransform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            if (fill.sprite == null) fill.color = UiKit.Red;
            Image contour = Img(bar, pre + "contour");
            UiKit.Stretch(contour.rectTransform);
            if (contour.sprite == null) contour.color = new Color(0, 0, 0, 0);
            label = Txt(bar, "", fine ? h * 0.85f : h * 0.72f, UiKit.Cream, true);
            UiKit.Stretch(label.rectTransform);
            InkHalo.Add(label, fine ? 1.4f : 2f, UiKit.Ink);
            if (fine)
            {
                // Sous les cartes : chiffres clairs sur le rouge, et le vide de la barre en sombre pour qu'ils se lisent aussi dessus
                // (avant : encre sur rouge, illisible). Le texte a sa propre boîte, plus haute que la barre : rien n'est rogné.
                bg.color = new Color(0.27f, 0.25f, 0.3f, 1f);
                label.color = UiKit.Cream;
                label.fontSize = Mathf.Max(h * 0.72f, 12.8f);
                label.rectTransform.offsetMin = new Vector2(0f, -6f); label.rectTransform.offsetMax = new Vector2(0f, 6f);
            }
            return bar;
        }

        // ------------------------------------------------------------------ bandeau, table


        private void BuildHud()
        {
            // Journal : une ligne discrète sous le bandeau, sans cadre ; un clic déplie l'historique.
            Image j = Img(_hud, "__aucun", "Journal");
            j.sprite = null;
            j.color = new Color(0, 0, 0, 0);
            PlaceTL(j.rectTransform, 300, 124, 760, 34);
            _journalRt = j.rectTransform;
            j.raycastTarget = true;
            var jb = j.gameObject.AddComponent<Button>();
            jb.transition = Selectable.Transition.None;
            jb.onClick.AddListener(ShowHistoryPopup);
            _journalT = Txt(j.transform, "", 17, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
            UiKit.Stretch(_journalT.rectTransform);
            _journalT.fontStyle = FontStyles.Italic;
            _journalT.overflowMode = TextOverflowModes.Ellipsis;

            // Énergie au-dessus de la pioche, en bas à gauche ; défausse en bas à droite ; fin du tour au-dessus.
            // Le soleil plus grand (Loïc, 13 décembre : « le 3/3 sort de l'icône du soleil ») : 160 au lieu de 122, et le compte tient
            // dans le disque crème du milieu (41 % du dessin : 64 px), en se resserrant seul pour « 10/10 ».
            Image orb = Img(_hud, "orbe_energie", "Orbe d'énergie");
            Place(orb.rectTransform, 163, 890, 160, 160);
            BuildSun(orb);   // les rayons tournent, le chiffre non (CombatScreen.Sun.cs)
            _energyT = Txt(orb.transform, "", 32, UiKit.Ink, true);
            Local(_energyT.rectTransform, 0, 0, 58, 44);
            _energyT.enableAutoSizing = true; _energyT.fontSizeMin = 12; _energyT.fontSizeMax = 32;
            _energyT.textWrappingMode = TextWrappingModes.NoWrap;
            _energyT.margin = Vector4.zero;
            DebugEnergyText = _energyT;
            // confort (21 décembre, « des infobulles partout ») : le soleil, la pioche et la défausse s'expliquent au survol
            orb.raycastTarget = true;
            // la bulle à droite du soleil (revue PC 34 : au-dessus, elle couvrait le bas de la carte du Crapaud)
            TipOn(orb.rectTransform, () => new List<Deck.Rules.Flow.KeywordV> { new Deck.Rules.Flow.KeywordV { id = "", name = "Énergie", text = "Chaque carte coûte de l'énergie : le chiffre dans son coin. Ton énergie revient pleine au début de chaque tour.", classId = "" } }, true, 262f, 912f); // revue 35-36 : bulle étroite, à droite du soleil, finie avant la main (y 915) : bulle étroite, à droite du soleil, dans le vide avant la main (x 250 à 525)

            Image draw = Img(_hud, "pile_pioche", "Pioche");
            Place(draw.rectTransform, 66, 1012, 92, 112); // 72 x 88 avant le 24 décembre : perdue dans le coin d'une grande table
            Image dn = Img(draw.transform, "pastille_nombre", "Nombre");
            Local(dn.rectTransform, 34, 38, 44, 44);
            _drawT = Txt(dn.transform, "", 22, UiKit.Ink, true);
            UiKit.Stretch(_drawT.rectTransform);
            MakeClickable(draw, () => ShowPile(0));
            TipOn(draw.rectTransform, () => new List<Deck.Rules.Flow.KeywordV> { new Deck.Rules.Flow.KeywordV { id = "", name = "Pioche" + (_drawT != null && _drawT.text.Length > 0 ? " : " + _drawT.text : ""), text = "Les cartes qui te restent à piocher. Au début de ton tour, tu en prends 5. Clic : les voir.", classId = "" } }, false);
            _pioLabel = Txt(_hud, "", 1, UiKit.Ink);
            _pioLabel.gameObject.SetActive(false);

            Image disc = Img(_hud, "pile_defausse", "Défausse");
            Place(disc.rectTransform, 1850, 1012, 92, 112);
            Image dd = Img(disc.transform, "pastille_nombre", "Nombre");
            Local(dd.rectTransform, -34, 38, 44, 44);
            _discardT = Txt(dd.transform, "", 22, UiKit.Ink, true);
            UiKit.Stretch(_discardT.rectTransform);
            MakeClickable(disc, () => ShowPile(1));
            TipOn(disc.rectTransform, () => new List<Deck.Rules.Flow.KeywordV> { new Deck.Rules.Flow.KeywordV { id = "", name = "Défausse" + (_discardT != null && _discardT.text.Length > 0 ? " : " + _discardT.text : ""), text = "Tes cartes jouées, et celles de ta main à la fin du tour. Quand la pioche est vide, la défausse est mélangée et devient la pioche. Clic : la voir.", classId = "" } }, false);
            _defLabel = Txt(_hud, "", 1, UiKit.Ink);
            _defLabel.gameObject.SetActive(false);

            _endBtn = KitButton(_hud, "bouton_jaune", "FIN DU TOUR", 1715, 890, 230, 76, 24, UiKit.Ink, OnEndTurn);
            _endImg = (Image)_endBtn.targetGraphic;
            _endRt = _endImg.rectTransform;
            _endT = _endBtn.GetComponentInChildren<TextMeshProUGUI>();
            _endT.enableAutoSizing = true; _endT.fontSizeMin = 12; _endT.fontSizeMax = 22; _endT.characterSpacing = 6f;
            _endT.margin = new Vector4(16f, 0f, 18f, 0f);   // revue 43 : « REPRENDRE MON TOUR » touchait les bords du bouton
            // la touche du clavier, en petit sur le coin du bouton (CombatScreen.Keys.cs) : une étiquette crème cernée d'encre
            if (KeysOn)
            {
                RectTransform cap = UiKit.Rect("Touche E", _endRt);
                cap.anchorMin = cap.anchorMax = new Vector2(1f, 1f); cap.pivot = new Vector2(0.5f, 0.5f);
                cap.sizeDelta = new Vector2(26f, 26f); cap.anchoredPosition = new Vector2(20f, -38f);   // à droite du bouton : au-dessus du coin (revue 45), elle cachait l'état d'un ange
                Image capBg = cap.gameObject.AddComponent<Image>(); capBg.color = UiKit.Cream; capBg.raycastTarget = false;
                UiKit.InkOutline(cap.gameObject, 2f);
                _endCap = cap.gameObject;
                TextMeshProUGUI capT = Txt(cap, "E", 15, UiKit.Ink, true);
                UiKit.Stretch(capT.rectTransform);
            }
            TipOn(_endRt, EndTurnTip, true, 300f, 912f);   // ce qu'il me reste à jouer (CombatScreen.Sun.cs)
            BuildExhaustAndVeil();
        }

        // ------------------------------------------------------------------ rendu

        public void SetStatus(string text, bool error)
        {
            _status = DebugBar && !error ? (text ?? "") : ""; // messages de travail : dans l'éditeur ou avec F1
            if (error) { ReturnPending(); TableNews(text); } // demande refusée : la carte partie trop tôt revient dans la main
            UpdateJournal();
        }

        /// <summary>Affiche la vue du joueur. newLines : événements arrivés depuis le dernier affichage de ce même siège (pour animer).</summary>
        public void Render(PlayerView view, IReadOnlyList<EventLine> log, GreyboxUI.SeatBarInfo seats, IReadOnlyList<EventLine> newLines, bool animate)
        {
            // Trop d'événements d'un coup (retour sur un siège après une longue absence) : on affiche l'état sans rejouer tout l'historique.
            // (Le seuil était de 8 : en partie avec trois robots, presque chaque lot le dépassait et plus rien n'était animé.)
            DebugRenders++;
            bool backlog = newLines != null && newLines.Count(l => l.kind == "CardPlayed") > BacklogCards;
            if (LogBatches && newLines != null && newLines.Count > 0) Debug.Log("[LOT] " + newLines.Count + " lignes, " + newLines.Count(l => l.kind == "CardPlayed") + " cartes jouées, " + newLines.Count(l => l.kind == "Damaged") + " dégâts, animé " + animate + (backlog ? " (trop d'un coup : rien n'est rejoué)" : ""));
            if (backlog) animate = false;
            bool seatChanged = _v == null || view == null || _v.playerId != view.playerId;
            KeepFoeIntents(_v);
            _v = view;
            CatsSync(view, newLines, animate && !seatChanged); // les cartes sont-elles des chats ? avant d'en dessiner une (CombatScreen.Cats.cs)
            PreloadStrikes();
            if (seatChanged) { _finaleUntil = -10f; _lastWasCombat = false; }
            // Les tampons du combat (et de son dernier coup, qui arrive avec l'écran des paquets) : jamais sur la carte, un vote ou le Bagage.
            int stampPhase = view != null && view.hasFlow && view.flow != null ? view.flow.phase : (int)Deck.Rules.Flow.FlowPhase.Combat;
            // Sur l'écran de Victoire : seul le tampon du dernier coup passe (0,8 s après la fin du combat) ; ceux qui attendaient en file sont
            // jetés, sinon ils sortaient un par seconde sur l'en-tête de la feuille.
            bool stampReward = stampPhase == (int)Deck.Rules.Flow.FlowPhase.Reward;
            if (stampReward && !_stampRewardSeen) { _stampRewardSeen = true; _stampRewardAt = Time.realtimeSinceStartup; Juice.DropQueuedStamps(); DebugStampQueueDrops++; }
            if (!stampReward) _stampRewardSeen = false;
            Juice.StampsOn = stampPhase == (int)Deck.Rules.Flow.FlowPhase.Combat || stampPhase == (int)Deck.Rules.Flow.FlowPhase.Over
                || (stampReward && (Time.realtimeSinceStartup - _stampRewardAt < 0.8f || Now < _finaleUntil));
            _log = log ?? Array.Empty<EventLine>();
            _seats = seats ?? new GreyboxUI.SeatBarInfo();
            if (view != null && view.hasFlow && view.flow != null && (view.over || view.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Over)) PrizeCheck(view.flow); // gagné : le morceau de carte et la Page sont écrits avant même le dernier coup à l'écran (CombatScreen.Unlock.cs)
            if (seatChanged) { CancelAim(); if (_fioleAim >= 0) { _fioleAim = -1; StopFioleArrow(); ShowFiolePrompt(null); } ClosePopup(); }
            // les cartes qui vont recevoir un coup dans ce lot : leur vie ne bouge qu'à l'impact (UpdateUnit, LandHit), y compris dans la colonne des autres
            _holdHp.Clear();
            if (animate && !seatChanged && newLines != null && view != null && view.phase == "Combat" && !view.over)
                foreach (EventLine l in newLines)
                {
                    if (l.targetId >= 0 && (l.kind == "Damaged" || l.kind == "Blocked" || l.kind == "Healed" || l.kind == "ArmorLost" || IsMurmur(l))) _holdHp.Add(l.targetId);
                    if (IsArmorTheft(l)) _holdHp.Add(l.sourceId); // l'Armure volée change de côté : le voleur la reçoit à l'heure du vol
                }

            DrawSeatBar();
            UpdateBanner();
            UpdateJournal();
            bool combat = view != null && view.phase == "Combat" && !view.over;
            if (combat)
            {
                string key = FightKey(view);
                if (!seatChanged && (!_lastWasCombat || key != _fightKey)) SweepLastFight(); // un combat commence : rien de celui d'avant ne reste sur la table (CombatScreen.Deaths.cs)
                _fightKey = key;
            }
            Narrator.Bottom = view != null && !combat;
            Narrator.AtFair = Narrator.Bottom && view.hasFlow && view.flow != null && view.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Fair && view.flow.fair.playing < 0;
            if (!combat && _fioleAim >= 0) { _fioleAim = -1; StopFioleArrow(); ShowFiolePrompt(null); }
            if (combat) _fioleMenu = -1;
            if (animate && !seatChanged && newLines != null && newLines.Any(l => l.kind == "main" && l.key == "main_s_abat")) HandFall(view?.flow);
            bool fed = false;
            // Après un combat (souvenirs, fin de partie), la scène reste dessous, figée sous un voile.
            bool scene = combat || (view != null && view.hasFlow && view.flow != null && (view.over || view.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Reward));
            _hud.gameObject.SetActive(scene);
            _banner.gameObject.SetActive(true); // « Nouveau héros » le cache le temps de son écran (DrawUnlock)
            _units.gameObject.SetActive(scene); _flockLayer.gameObject.SetActive(scene);
            _back.gameObject.SetActive(scene);
            // les cartes en vedette (celles qui frappent ou encaissent) restent là pendant le dernier coup : la couche s'éteignait avec le combat, et
            // les héros comme le dernier ange disparaissaient à l'instant de la victoire (parties jouées comme un joueur, 26 décembre)
            _focusLayer.gameObject.SetActive(scene);
            if (_endRt != null) _endRt.gameObject.SetActive(combat);
            UpdateChapterDecor(scene);
            _hand.gameObject.SetActive(scene);
            _aim.gameObject.SetActive(combat);
            if (combat)
            {
                _freshSeat = seatChanged; // les cartes de l'écran d'un autre siège ne gardent pas de place (CombatScreen.Deaths.cs)
                SyncUnits(view, animate && !seatChanged);
                _freshSeat = false;
                SyncHand(view, animate && !seatChanged);
                UpdateHud(view);
                UpdateIncoming(view); // au-dessus de ma carte : ce que les coups annoncés vont me coûter (CombatScreen.Incoming.cs)
                if (animate && !seatChanged && newLines != null && newLines.Count > 0) { Animate(newLines); fed = true; }
                ReleaseHeld();
                UnitW meU = _unitsById.Values.FirstOrDefault(x => x.mine && x.hero);
                if (meU != null && meU.deferredHp >= 0 && meU.shownHp >= 0 && _hpTopT != null) _hpTopT.text = meU.shownHp + "/" + meU.maxHp;
                FellDeadFoes(view, animate && !seatChanged);
                FinalizeDying();
            }
            else
            {
                // Le dernier coup du combat arrive avec l'écran suivant : il se joue sur la scène restée en place, la feuille attend (CombatScreen.Finale.cs).
                if (FinaleStarts(combat, scene, animate && !seatChanged, newLines)) { PlayFinale(view, newLines); fed = true; }
                CancelAim();
                HideIncoming();
                if (!scene || seatChanged) Juice.ClearStamps(); // les tampons du combat ne débordent pas sur la carte
                foreach (CardW c in _cards.Values.ToList()) { _leaving.Remove(c); if (c.root != null) DestroyNow(c.root.gameObject); }
                if (_powersRt != null) { DestroyNow(_powersRt.gameObject); _powersRt = null; _powersBtn = null; _powersT = null; }
                _cards.Clear();
            }
            if (_lastWasCombat && !combat && Now >= _finaleUntil) { Juice.ClearStamps(); Juice.StampsOn = false; } // combat fini sans dernier coup à montrer : ses mots ne restent pas
            if (combat && !_lastWasCombat && animate && !seatChanged) InkOpen(); // la tache d'encre qui ouvre le combat (CombatScreen.InkOpen.cs)
            if (combat && !_lastWasCombat) _cageDrop = animate && !seatChanged; // un combat commence : la cage du prisonnier tombe (CombatScreen.Prison.cs)
            UpdateTurnBanner(view, animate && !seatChanged); // « Tour 3 » à l'encre au début de chaque tour (CombatScreen.TurnBanner.cs)
            _lastWasCombat = combat;
            if (combat) _finaleCalmUntil = -10f;
            CollectFiolesFound(newLines);
            DrawPhase(view);
            RenderFlow(view, newLines, animate && !seatChanged);
            FeelRest(newLines, fed, backlog);
            SnapshotFioles(view);
            SyncFioleRack(view, animate && !seatChanged, seatChanged);
            DetectFioleArrivals(view, newLines, animate && !seatChanged, seatChanged);
            Tick();
        }

        /// <summary>
        /// Lignes que l'écran n'anime pas (carte, hôtel, tribunal, événement…) : Feel en tire jingles, voix off, sons de l'or et du vote.
        /// Après une longue absence (trop de lignes d'un coup), seules la dernière réplique et le dernier jingle passent.
        /// </summary>
        private void FeelRest(IReadOnlyList<EventLine> lines, bool fed, bool backlog)
        {
            if (fed || lines == null || lines.Count == 0 || !Application.isPlaying) return;
            if (backlog)
            {
                EventLine say = lines.LastOrDefault(l => l.kind == "lecteur"), jingle = lines.LastOrDefault(l => l.kind == "jingle");
                if (jingle != null) Feel.OnLine(jingle, TryUnitRect, 0f);
                if (say != null) Feel.OnLine(say, TryUnitRect, 0f);
                return;
            }
            // Hors du combat, l'écran ne montre pas les coups : les sons passent, pas les secousses ni les éclairs (voir Juice.Calm).
            bool calm = _v == null || _v.phase != "Combat" || _v.over;
            Juice.Calm = calm;
            try { foreach (EventLine l in lines) Feel.OnLine(l, TryUnitRect, 0f); }
            finally { Juice.Calm = false; }
            if (calm) DebugFeelCalmLines += lines.Count;
        }

        /// <summary>Pour le test : lignes données à Feel hors combat, sans secousse ni éclair.</summary>
        public int DebugFeelCalmLines;

        private void UpdateBanner()
        {
            PlayerView v = _v;
            if (v != null && v.hasFlow && v.flow != null) { UpdateFlowBanner(v); return; }
            if (v == null) { _chapterT.text = "MELCHISEDEC"; _roundT.text = ""; _corrT.text = ""; SetDime(0f); return; }
            _chapterT.text = v.chapter > 0 ? "CHAPITRE " + v.chapter + (string.IsNullOrEmpty(v.chapterName) ? "" : "  ·  " + Caps(v.chapterName)) : "MELCHISEDEC";
            _roundT.text = Caps(v.phaseLabel) + "";
            int thr = Mathf.Max(1, v.corruptionThreshold);
            SetDime(v.corruption / (float)thr);
            _corrT.text = v.corruption.ToString();
            _hpTopT.text = v.hp + "/" + v.maxHp; _goldT.text = ""; _deckCountT.text = v.deck.Count.ToString(); SetSign("");
        }

        private void UpdateJournal()
        {
            if (_journalT == null) return;
            if (!string.IsNullOrEmpty(_status))
            {
                _journalT.text = _status;
                _journalT.color = UiKit.Blue;
                return;
            }
            // Plus de journal d'actions a l'ecran (Interface v2) : seulement les messages de travail et les erreurs.
            _journalT.text = "";
        }

        private void DrawSeatBar()
        {
            string sig = _seats.LocalSeats ? string.Join("|", _seats.SeatLabels) + _seats.CurrentSeat + _seats.BotsOn + _seats.GameLength : "";
            sig += DebugBar;
            if (sig == _seatSignature) return;
            _seatSignature = sig;
            UiKit.Clear(_seatBar);
            if (!_seats.LocalSeats) return; 
            if (!DebugBar) return; // boutons de travail : dans l'éditeur, ou avec F1
            // Petite barre discrète du test local, sous le bandeau, à droite du journal.
            float x = 300f;
            var items = new List<(string label, Action act, bool on)>();
            for (int i = 0; i < _seats.SeatLabels.Count; i++)
            {
                int seat = i;
                items.Add((_seats.SeatLabels[i], () => SeatChosen?.Invoke(seat), seat == _seats.CurrentSeat));
            }
            items.Add((_seats.BotsOn ? "Robots : oui" : "Robots : non", () => BotsToggled?.Invoke(), _seats.BotsOn));
            if (!string.IsNullOrEmpty(_seats.GameLength)) items.Add((_seats.GameLength, () => LengthToggled?.Invoke(), false));
            items.Add(("Nouvelle partie", () => NewGameRequested?.Invoke(), false));
            foreach (var it in items)
            {
                float w = Mathf.Max(80f, it.label.Length * 7.4f + 22f);
                Button b = KitButton(_seatBar, it.on ? "onglet_jaune" : "onglet_creme", it.label, x + w * 0.5f, 96, w, 26, 11, UiKit.Ink, it.act);
                b.GetComponentInChildren<TextMeshProUGUI>().margin = new Vector4(4, 0, 8, 4);
                x += w + 5f;
            }
        }

        private void UpdateHud(PlayerView v)
        {
            UpdateExhaust();
            _energyT.text = v.energy + "/" + Mathf.Max(v.maxEnergy, v.energy);
            _drawT.text = v.drawCount.ToString();
            _discardT.text = v.discardCount.ToString();
            if (v.hasFlow && v.flow != null && v.flow.combat.final) { UpdateFinalHud(v); }
            else
            {
            // la Révélation en duel (12 décembre) : pendant le tour de l'autre camp, on attend
            Deck.Rules.Flow.CombatV dc = v.hasFlow && v.flow != null ? v.flow.combat : null;
            bool duelWait = dc != null && dc.duel && dc.announcing;
            bool canEnd = !v.endedTurn && !v.downed && !duelWait;
            // Enfermé par l'Index de la Main : rien à jouer tant que la table ne l'a pas libéré. Le bouton le dit, et un bandeau explique.
            int jailCage = MyJailCage(v);
            bool back = CanTakeBack(v);
            _endBtn.interactable = canEnd || back;
            _endImg.sprite = _art != null ? _art.Ui(canEnd ? "bouton_jaune" : "bouton_creme") : null;
            _endT.text = canEnd ? (jailCage >= 0 ? "PASSER (ENFERMÉ)" : "FIN DU TOUR" + (v.round > 0 ? " " + v.round : "")) : (v.downed ? "À TERRE" : duelWait ? (dc.duelRogue == v.playerId ? "LA TABLE JOUE" : "LE RÉVÉLÉ JOUE") : back ? "REPRENDRE MON TOUR" : "EN ATTENTE");
            _endT.color = canEnd || back ? UiKit.Ink : UiKit.Muted;
            if (_endCap != null) _endCap.SetActive(!back);   // E ne reprend pas le tour : pas d'étiquette
            JailBanner(canEnd && jailCage >= 0 ? JailWords(jailCage) : null);
            }

            // Pouvoirs maudits : n'existe que chez le traître. Chez les autres, rien.
            // (au combat final et au duel de la Révélation, il ne se cache plus : pas de pouvoirs)
            if (v.isTraitor && !(v.hasFlow && v.flow != null && (v.flow.combat.final || v.flow.combat.duel)))
            {
                if (_powersRt == null)
                {
                    // à gauche de « Fin du tour » : au-dessus, il recouvrait les cases et la règle de l'ange de droite
                    _powersBtn = KitButton(_hud, "bouton_sombre", "", 1464, 892, 216, 56, 14, UiKit.Cream, ShowPowersPopup);
                    _powersRt = ((Image)_powersBtn.targetGraphic).rectTransform;
                    _powersRt.name = "Pouvoirs maudits";
                    Image eye = Img(_powersRt, "picto_oeil", "Œil");
                    Local(eye.rectTransform, -80, -4, 40, 40);
                    _powersT = _powersBtn.GetComponentInChildren<TextMeshProUGUI>();
                    _powersT.margin = new Vector4(50, 0, 14, 8);
                    DebugTarget("pouvoirs", _powersBtn.targetGraphic); // lot VX
                }
                _powersT.text = "POUVOIRS  ·  " + v.traitorCharges;
                _powersBtn.interactable = v.canUsePower;
            }
            else if (_powersRt != null)
            {
                DestroyNow(_powersRt.gameObject);
                _powersRt = null; _powersBtn = null; _powersT = null;
            }
        }

        /// <summary>
        /// Tous les « Destroy(x) » de l'écran passent par ici (cette méthode cache celle d'Unity dans toute la classe). En jeu, rien ne
        /// change. Hors lecture (les essais EditMode qui dessinent les écrans), Unity interdit Destroy et écrit une erreur qui fait
        /// tomber l'essai : on détruit alors tout de suite.
        /// </summary>
        private static new void Destroy(UnityEngine.Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(o); else DestroyImmediate(o);
        }

        private static void DestroyAsset(UnityEngine.Object o)
        {
            if (o == null) return;
            Destroy(o);
        }

        /// <summary>Retire tous les enfants de ce nom, même ceux qui attendent leur destruction (deux mises à jour dans la même image).</summary>
        private static void DestroyChildren(Transform parent, string name)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform c = parent.GetChild(i);
                if (c.name != name) continue;
                c.SetParent(null, false);
                DestroyNow(c.gameObject);
            }
        }

        private static void DestroyNow(GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            Destroy(go);
        }

        // ------------------------------------------------------------------ héros et anges

        private sealed class UnitW
        {
            public int id;
            public string key;
            public bool hero, monster, creature;
            public RectTransform root, body, bubble, status, glow, blockRt;
            public float bubbleX; // la bulle d'intentions, écartée de sa voisine (SpreadBubbles)
            public Image[] dots; // trois points au bout de la bulle : Melchisedec pose encore des cartes (FlowFoes)
            public RawImage card;
            public Material mat;
            public bool flip;
            public float attackStart = -1f;
            public int idle;
            public TextMeshProUGUI nameT, hpT, blockT, bubbleT;
            public Image fill, pastille, bubblePicto;
            public Image trail; // traînée ocre qui fond un quart de seconde après le coup
            public float trailShown = 1f, trailWait = -10f;
            public float shown = 1f, target = 1f;
            public int lastHp = -1, maxHp = 1;
            public float shakeStart = -10f;
            public Vector2 center;
            public float w, h;
            public float dyingStart = -1f;
            public float focusStart = -10f;
            public float feet;
            public float liftUntil = -10f;
            public float actStart = -10f, recoilStart = -10f;
            public float squashStart = -10f, liftStart = -10f, recoilAmp = 10f;
            public float hopStart = -10f; // petit saut de joie quand un ange tombe (CombatScreen.Emanata.cs)
            public float catAt = -10f;    // il retombe sur ses pattes (CombatScreen.Cats.cs)
            public float squashX = 0.07f, squashY = -0.08f, squashLife = 0.16f, recoilLife = 0.3f;
            public int actKind; // 0 attaque, 1 parade, 2 pouvoir
            public Vector2 actOff;
            public float actScale = 1f, halo;
            public Vector2 shownCenter;
            public float shownScale = 1f;
            // ce qui va encore changer sa vie ou son Armure à l'écran : coups en route, puis Armure gagnée ou perdue et soins (dont les soins)
            public int pendingHits, pendingSteps, pendingHeals;
            public bool Waiting => pendingHits > 0 || pendingSteps > 0;
            // le chiffre des PV et l'armure suivent les coups à l'écran : ils ne changent qu'à l'impact (retour des bêta-testeurs du 11 déc.)
            public int shownHp = -1, deferredHp = -1, shownBlock = -1, deferredBlock = -1;
            public float blockAt = -10f; // l'écu sursaute quand l'Armure change
            public string vfxClass;
            public bool mine, dead;
            public int player = -1; // le siège du joueur de ce héros (-1 : un ange)
            // sur la moitié droite de la table (les anges ; le révélé sur son propre écran, en duel) : la carte regarde vers la gauche
            public bool right;
            // la chute du héros (CombatScreen.HeroFall.cs) : couché ou non, heure de la chute et du redressement, croix sur les yeux
            public bool fallen, fallForced;
            public float fallStart = -100f, riseStart = -100f;
            public RectTransform crosses;
            public string death = "";
            public bool dyingPending;
            public float enterAt = -10f; // l'ange se retourne comme une carte de tarot à son arrivée (TickFocus)
            public CageW cage; // en prison : la cage autour de sa carte (CombatScreen.Prison.cs)
            public Texture light; // le Hibou : la planche de sa tenue en Lumière, à remettre quand il quitte l'Ombre (CombatScreen.OwlShadow.cs)
        }

        private readonly Dictionary<int, UnitW> _unitsById = new Dictionary<int, UnitW>();
        /// <summary>Les anges se retournent à leur arrivée (coupé par un essai qui veut des cartes posées tout de suite).</summary>
        public static bool EntranceOn = true;
        /// <summary>Un essai « -deck-… » garde les anges posés tout de suite (captures inchangées) ; EntranceForce les fait retourner quand même.</summary>
        public static bool EntranceForce;
        private static int _testArgs = -1;
        private static bool TestArgs
        {
            get
            {
                if (_testArgs < 0) { _testArgs = 0; foreach (string a in System.Environment.GetCommandLineArgs()) if (a != null && a.StartsWith("-deck-", StringComparison.Ordinal)) _testArgs = 1; }
                return _testArgs == 1;
            }
        }
        private float _enterBase = -10f; private int _enterCount;
        private readonly List<UnitW> _dying = new List<UnitW>();

        /// <summary>Le sol de la scène (ligne d'horizon du décor) : héros et anges s'y tiennent debout, comme sur une scène de théâtre.</summary>
        public const float GroundY = 694f;

        private void SyncUnits(PlayerView v, bool animate)
        {
            _fezSeat = v.hasFlow && v.flow != null ? v.flow.fez : -1;
            _bicorneSeat = v.hasFlow && v.flow != null ? v.flow.bicorne : -1;
            _fezOnBoss = _fezSeat >= 0 && v.flow.combat != null && v.flow.combat.final && v.flow.combat.bossPlayer == _fezSeat;
            _robotLimbs.Clear();
            if (v.hasFlow && v.flow != null) foreach (Deck.Rules.Flow.SeatV rs in v.flow.seats) if (rs.robotLimb >= 0) _robotLimbs[rs.player] = rs.robotLimb;
            if (_robotLimbs.Count == 0 && _abductLayer == null) ReleaseRobotSheets(); // pas pendant la scène de l'Enlèvement : sa carte en fer-blanc devenait blanche
            string demonBefore = _demonClass;
            SyncDemon(v); // la Révélation : la carte du révélé prend sa forme démoniaque
            SyncFused(v); // le combat final : Melchisédech porte l'animal du possédé
            SyncCells(v); // la prison de Guantanamen : la carte du prisonnier est dans sa cellule (CombatScreen.Prison.cs)
            // les anges qui laissent la place au révélé ne meurent pas : pas de cendre (elle couvrait la carte démoniaque, capture du 9 décembre)
            bool revealSwap = demonBefore.Length == 0 && _demonClass.Length > 0;
            var seen = new HashSet<int>();
            // Héros groupés à gauche, posés sur la ligne de sol, et qui ne se chevauchent jamais (retour de Loïc du 8 décembre) :
            // les autres en largeur 172, le mien devant (le plus à droite) en largeur 232. Il reste 16 de jour entre deux cartes,
            // cadre doré de la mienne compris (il dépasse de 12 de chaque côté). Moins de trois alliés : ils restent serrés contre la mienne.
            const float feetY = 690f;
            // La Révélation en duel, sur l'écran du révélé : il se tient à droite, du côté des ennemis (comme Melchisédech au combat
            // final), et les ombres des trois autres à gauche, là où la table voit ses héros (retour de Loïc du 13 décembre :
            // « pourquoi je suis à gauche quand je me révèle ? »). La table, elle, le voit déjà à droite : son corps est son seul ennemi.
            bool rogueView = RogueSideView(v);
            DebugRogueRight = rogueView;
            var heroes = v.heroes.Where(h => h.playerId != v.playerId).OrderBy(h => h.playerId).ToList();
            int others = heroes.Count;
            heroes.AddRange(v.heroes.Where(h => h.playerId == v.playerId));
            const float otherW = 172f, otherStep = 188f, mineX = 630f;
            // sans carte à moi (je tiens Melchisédech au combat final) : le rang se cale un cran plus à droite
            float lastOtherX = heroes.Count > others ? 428f : 616f;
            int oi = 0;
            for (int i = 0; i < heroes.Count; i++)
            {
                UnitView u = heroes[i];
                bool mine = u.playerId == v.playerId;
                float w = mine ? 232f : otherW, h = w * 1.5625f;
                float left = mine ? mineX : lastOtherX - (others - 1 - oi++) * otherStep;
                if (rogueView) left = RogueX - w * 0.5f; // le révélé : à la place du groupe des anges
                UnitW uw = EnsureUnit(u, "h", w, h, left + w * 0.5f, feetY - h * 0.5f);
                uw.mine = mine;
                uw.player = u.playerId;
                uw.right = rogueView;
                uw.feet = feetY;
                UpdateUnit(uw, u, animate);
                seen.Add(u.id);
            }
            // Créatures alliées : petites cartes sur le sol, entre les héros et les anges (chez le révélé : entre lui et les ombres).
            for (int i = 0; i < v.creatures.Count; i++)
            {
                UnitView u = v.creatures[i];
                float w = 84f, h = w * 1.5625f;
                UnitW uw = EnsureUnit(u, "c", w, h, rogueView ? RogueX - 144f - i * 100f : 890f + i * 100f, feetY - h * 0.5f);
                uw.right = rogueView;
                uw.feet = feetY;
                UpdateUnit(uw, u, animate);
                seen.Add(u.id);
            }
            // Anges à droite, tous sur la même ligne de sol, le groupe centré sur x 1510 (1 à 3) ; à quatre, plus étroits.
            // Un ange qui tombe garde sa place jusqu'à la fin de sa planche de mort : les autres ne se resserrent qu'après.
            var foes = FoeLayoutOrder(v);
            int n = foes.Count;
            if (n > 0)
            {
                float w = n <= 3 ? 212f : 186f, gap = n <= 3 ? 22f : 20f;
                // à cinq ou six (revue PC 26 : cartes empilées, noms, barres et pastilles l'un sur l'autre) : toutes dans la moitié droite,
                // de x 1095 à 1895, plus petites et plus serrées
                if (n >= 5) { gap = 12f; w = (800f - (n - 1) * gap) / n; }
                // la Main de Dieu seule en scène : sa carte 30 % plus grande
                var aliveFoes = foes.OfType<UnitView>().ToList();
                bool soloHand = aliveFoes.Count == 1 && IsHand(aliveFoes[0].defId);
                if (soloHand) { w = 212f * 1.3f; gap = 22f; }
                float h = w * 1.5625f;
                float total = n * w + (n - 1) * gap;
                float x0 = (n <= 3 ? 1510f : n >= 5 ? 1495f : 1490f) - total * 0.5f;
                if (rogueView) x0 = ShadesX - total * 0.5f; // chez le révélé : les ombres des héros loyaux, à gauche
                for (int i = 0; i < n; i++)
                {
                    if (foes[i] is UnitW ghost) { ghost.center = new Vector2(x0 + i * (w + gap) + w * 0.5f, feetY - ghost.h * 0.5f); continue; }
                    UnitView u = (UnitView)foes[i];
                    float feet = feetY;
                    float ucx = soloHand ? 1430f : x0 + i * (w + gap) + w * 0.5f; // la Main seule : centrée, quels que soient les anges qui finissent de tomber
                    UnitW uw = EnsureUnit(u, "m", w, h, ucx, feet - h * 0.5f);
                    uw.right = !rogueView;
                    uw.feet = feet;
                    UpdateUnit(uw, u, animate);
                    CacheDeath(uw);
                    seen.Add(u.id);
                }
            }
            // Profondeur : ceux qui ont les pieds plus bas passent devant.
            foreach (UnitW uw in _unitsById.Values.Where(x => seen.Contains(x.id)).OrderBy(x => x.feet))
                if (uw.root.parent == _units) uw.root.SetAsLastSibling();
            foreach (UnitW uw in _unitsById.Values.ToList())
            {
                if (seen.Contains(uw.id)) continue;
                _unitsById.Remove(uw.id);
                if (animate && uw.monster && !revealSwap)
                {
                    uw.dyingStart = Mathf.Max(Now, _lastHitAt) + DeathDelay;
                    uw.dyingPending = true;
                    CatEars.Down(uw.body, uw.dyingStart);
                    _dying.Add(uw);
                    // sa règle et ses états s'effacent tout de suite : les vivants se resserrent et écrivent les leurs au même endroit (24 décembre)
                    DestroyChildren(uw.root, "Règle de l'ange");
                    if (uw.status != null) uw.status.gameObject.SetActive(false);
                }
                else DestroyNow(uw.root.gameObject);
            }
            if (_cells.Count == 0) ReleasePrisonSheets();
        }

        private UnitW EnsureUnit(UnitView u, string kind, float w, float h, float cx, float cy)
        {
            string key = kind + ":" + u.id + ":" + u.name;
            bool fezOn = WearsFez(u, kind);
            if (fezOn) key += ":fez";
            bool bicorneOn = WearsBicorne(u, kind);
            if (bicorneOn) key += ":bicorne";
            // enlevé par l'ovni : sa carte montre le membre robot (planche flip_<classe>_robot<membre>)
            int robot = kind == "h" && _robotLimbs.TryGetValue(u.playerId, out int limb) ? limb : -1;
            if (robot >= 0) key += ":robot" + robot;
            string demon = DemonFor(u, kind);
            if (demon.Length > 0) key += ":demon:" + demon;
            string cell = kind == "h" && _cells.TryGetValue(u.id, out string cellClass) ? cellClass : "";
            if (cell.Length > 0) key += ":prison";
            // la Révélation en duel : chez le révélé, l'ombre d'un héros loyal porte la carte de ce héros (CombatScreen.Revelation.cs)
            string shade = ShadeClassFor(u, kind);
            if (shade.Length > 0) key += ":ombre:" + shade;
            string fused = fezOn ? "" : FusedFor(u, kind);
            if (fused.Length > 0) key += ":fused:" + fused;
            if (_unitsById.TryGetValue(u.id, out UnitW existing))
            {
                if (existing.key == key && Mathf.Approximately(existing.w, w))
                {
                    existing.center = new Vector2(cx, cy);
                    return existing;
                }
                DestroyNow(existing.root.gameObject);
                _unitsById.Remove(u.id);
            }
            var uw = new UnitW { id = u.id, key = key, hero = kind == "h", monster = kind == "m", creature = kind == "c", right = kind == "m", w = w, h = h, center = new Vector2(cx, cy) };
            // 20 décembre (polir) : les anges d'un combat qui commence se retournent un à un, comme des cartes posées sur la table
            if (uw.monster && Application.isPlaying && EntranceOn && (EntranceForce || !TestArgs))
            {
                if (Now - _enterBase > 0.6f) { _enterBase = Now; _enterCount = 0; }
                uw.enterAt = _enterBase + 0.1f + 0.16f * _enterCount++;
            }
            uw.idle = Mathf.Abs((u.name ?? "").GetHashCode() + u.id * 7) % Deck.Vfx.CardFlipbook.IdleFrames;
            uw.root = UiKit.Rect((uw.hero ? "Héros " : uw.monster ? "Ange " : "Créature ") + u.name, _units);
            Place(uw.root, cx, cy, w, h);
            Image shadow = Img(uw.root, "pastille_nombre", "Ombre au sol");
            shadow.color = new Color(0.08f, 0.07f, 0.1f, 0.22f);
            Local(shadow.rectTransform, 6f, h * 0.5f - 4f, w * 1.15f, 30f);
            uw.body = UiKit.Rect("Corps", uw.root);
            Local(uw.body, 0, 0, w, h);

            Image glow = Img(uw.body, "carte_surbrillance", "Surbrillance");
            Local(glow.rectTransform, 0, 0, w * 424f / 384f, h * 640f / 600f);
            uw.glow = glow.rectTransform;
            glow.gameObject.SetActive(false);

            // La carte : planche animée avec CardInk (le carré est 20 % plus grand que la carte pour l'ombre).
            Texture2D still = null;
            if (_art != null)
            {
                if (uw.hero) { still = _art.HeroCard(u.defId, out _); if (still == null) still = _art.HeroCard(u.name, out _); }
                else if (uw.monster)
                {
                    if (shade.Length > 0) still = _art.HeroCard(shade, out _);
                    if (still == null) still = _art.Card(_art.MonsterCardName(u.defId, u.id, u.maxHp >= 60));
                }
            }
            if (uw.creature)
            {
                Image back = Img(uw.body, "carte_dos", "Dos");
                Local(back.rectTransform, 0, 0, w, h);
            }
            else
            {
                RectTransform cr = UiKit.Rect("Carte", uw.body);
                Local(cr, 0, 0, w * 1.2f, h * 1.2f);
                uw.card = cr.gameObject.AddComponent<RawImage>();
                uw.card.raycastTarget = false;
                Texture2D flip = _art != null ? _art.FlipFor(still) : null;
                if (flip == null) still = LocArt.Of(still);
                // en prison, le pyjama rayé passe avant tout : le chapeau gagné et le bras de fer-blanc l'attendent dehors
                Texture2D pv = cell.Length > 0 && flip != null ? PrisonSheet(cell) : null;
                Texture2D bv = pv == null && bicorneOn && flip != null ? BicorneVariant(flip) : null;
                if (pv != null) flip = pv;
                else if (bv != null) { flip = bv; DebugBicorneCards++; }
                else if (fezOn && flip != null) flip = FezVariant(flip) ?? flip;
                else if (robot >= 0 && flip != null) { Texture2D rv = RobotVariant(flip, robot); if (rv != null) { flip = rv; DebugRobotCards++; } }
                else if (fused.Length > 0) { Texture2D fv = FusedSheet(fused); if (fv != null) { flip = fv; DebugFusedSheet = fv.name; } }
                // la Révélation : la forme démoniaque du héros révélé, à la place du portrait de Melchisédech
                if (demon.Length > 0) { Texture2D dv = DemonSheet(demon); if (dv != null) { flip = dv; DebugDemonSheet = dv.name; } }
                if (_art != null && _art.cardInk != null)
                {
                    uw.mat = new Material(_art.cardInk);
                    if (flip != null)
                    {
                        uw.flip = true;
                        uw.mat.mainTexture = flip;
                        uw.mat.SetFloat("_Cols", Deck.Vfx.CardFlipbook.Columns);
                        uw.mat.SetFloat("_Rows", Deck.Vfx.CardFlipbook.Rows);
                    }
                    else uw.mat.mainTexture = still;
                    uw.card.material = uw.mat;
                }
                uw.card.texture = flip != null ? flip : still;
                if (uw.card.texture == null) uw.card.color = new Color(0.85f, 0.8f, 0.7f);
                // une ombre : la carte du héros, assombrie et refroidie (ce n'est pas lui, c'est ce que le révélé frappe)
                else if (shade.Length > 0) uw.card.color = new Color(0.62f, 0.58f, 0.72f);
            }

            // Barre de vie sous les pieds, nom en petit dessous, états encore dessous (comme les jeux du genre).
            float barW = uw.creature ? w + 10f : w * 0.82f, barH = uw.creature ? 16f : 28f; // 28 (20 avant le 24 décembre) : le haut des chiffres sortait de la barre
            float barY = h * 0.5f + (uw.creature ? 14f : 30f); // le haut de la barre reste a y 706 : les repères (GageMark, GobbleMark, StartHpMark) y sont posés
            Bar(uw.root, 0, barY, barW, barH, out uw.fill, out uw.hpT, true);
            uw.trail = Img(uw.fill.transform.parent, "__aucun", "Traînée");
            uw.trail.sprite = null;
            UiKit.Stretch(uw.trail.rectTransform);
            uw.trail.rectTransform.offsetMin = new Vector2(4f, 4f); uw.trail.rectTransform.offsetMax = new Vector2(-4f, -4f);
            uw.trail.color = UiKit.Ochre;
            uw.trail.rectTransform.SetSiblingIndex(uw.fill.rectTransform.GetSiblingIndex());
            uw.nameT = Txt(uw.root, "", uw.creature ? 12 : 15, UiKit.Ink, true, TextAlignmentOptions.Top, 3);
            Local(uw.nameT.rectTransform, 0, barY + barH * 0.5f + 14f, w + 120f, 24f);
            uw.nameT.gameObject.SetActive(false); // plus de nom sous la carte : le nom est sur la carte
            uw.status = UiKit.Rect("États", uw.root);
            Local(uw.status, 0, barY + (uw.creature ? 34f : 30f), w, 30f); // etats a y 750
            if (uw.hero)
            {
                uw.pastille = Img(uw.body, "pastille_attente", "Pastille du tour");
                Local(uw.pastille.rectTransform, w * 0.5f - 4f, -h * 0.5f + 6f, 36f, 36f);
                uw.vfxClass = _art != null && _art.HeroCard(u.defId, out int vk) != null && vk >= 0 ? u.defId : u.name;
            }
            else if (uw.monster)
            {
                // Intention au-dessus de la tête : picto et nombre à l'encre, sans bulle.
                Image bub = Img(uw.root, "bulle_intention", "Intention");
                uw.bubble = bub.rectTransform;
                Local(uw.bubble, 0, -h * 0.5f - 62f, 148f, 112f);
                uw.bubblePicto = Img(uw.bubble, "picto_epee", "Picto");
                Local(uw.bubblePicto.rectTransform, -36f, -8f, 70f, 70f);
                uw.bubbleT = Txt(uw.bubble, "", 50, UiKit.Red, true, TextAlignmentOptions.MidlineLeft);
                Local(uw.bubbleT.rectTransform, 40f, -8f, 120f, 70f);
                InkHalo.Add(uw.bubbleT, 3f, UiKit.Cream);
                uw.bubble.gameObject.SetActive(false);
            }
            if (!uw.creature)
            {
                Image shield = Img(uw.root, "ecu_armure", "Armure");
                uw.blockRt = shield.rectTransform;
                TipOnWord(uw.blockRt, "armure");
                Local(uw.blockRt, -barW * 0.5f - 4f, barY - 2f, 34f, 42f);
                uw.blockT = Txt(uw.blockRt, "", 19, UiKit.Cream, true);
                UiKit.Stretch(uw.blockT.rectTransform);
                uw.blockT.margin = new Vector4(0, 0, 0, 6);
            }
            _unitsById[u.id] = uw;
            if (_catsOn && _catsTurn == 0) TableEars(uw, Mathf.Max(Now, uw.enterAt) + 0.5f); // les cartes sont des chats : la sienne a des oreilles (CombatScreen.Cats.cs)
            return uw;
        }

        private void UpdateUnit(UnitW uw, UnitView u, bool animate)
        {
            Place(uw.root, uw.center.x, uw.center.y, uw.w, uw.h);
            bool first = uw.lastHp < 0; // carte tout juste posée : rien à animer
            if (uw.hero) uw.nameT.text = Caps(u.name) + (uw.mine ? "  (TOI)" : "");
            else uw.nameT.text = Caps(u.name);
            uw.maxHp = Mathf.Max(1, u.maxHp);
            float ratio = Mathf.Clamp01(u.hp / (float)uw.maxHp);
            // Des coups vont tomber sur cette carte (lignes Damaged du lot qui arrive, ou coups encore en route) : la barre, le chiffre
            // des PV et l'armure attendent les impacts et descendent coup par coup (retour des bêta-testeurs du 11 décembre : « la vie
            // des héros doit baisser au fur et à mesure des attaques »). Avant, l'écran posait la nouvelle vie avant même l'élan de l'ange.
            bool hold = animate && uw.lastHp >= 0 && (uw.Waiting || _holdHp.Contains(uw.id));
            if (uw.lastHp >= 0 && u.hp < uw.lastHp && animate && !hold) { uw.shakeStart = Now; uw.recoilStart = Now; }
            if (hold) { uw.deferredHp = u.hp; uw.deferredBlock = u.block; if (uw.shownHp < 0) uw.shownHp = uw.lastHp; if (uw.shownBlock < 0) uw.shownBlock = u.block; }
            else { uw.target = ratio; uw.shownHp = u.hp; uw.shownBlock = u.block; uw.deferredHp = -1; uw.deferredBlock = -1; }
            if (uw.lastHp < 0 || !animate) { uw.shown = ratio; uw.target = ratio; uw.trailShown = ratio; uw.shownHp = u.hp; uw.deferredHp = -1; uw.shownBlock = u.block; uw.deferredBlock = -1; }
            uw.lastHp = u.hp;
            uw.hpT.text = uw.shownHp + " / " + u.maxHp;
            uw.dead = !u.alive;
            // un héros à terre : sa carte se couche, des croix sur les yeux (HeroFall) ; plus de carte grisée restée debout
            if (uw.hero) SyncHeroFall(uw, u, animate && !first);
            else if (uw.card != null) uw.card.color = u.alive ? Color.white : new Color(0.55f, 0.52f, 0.5f, 0.75f);
            ShowBlock(uw);
            if (uw.pastille != null)
            {
                uw.pastille.sprite = _art != null ? _art.Ui(u.endedTurn ? "pastille_pret" : "pastille_attente") : null;
                uw.pastille.gameObject.SetActive(u.alive);
            }
            uw.glow.gameObject.SetActive(uw.mine);

            // États en petits pictos avec leur nombre.
            UiKit.Clear(uw.status);
            var states = new List<(string picto, string n)>();
            if (u.marks > 0) states.Add(("picto_oeil", u.marks.ToString()));
            if (u.taunting) states.Add(("picto_couronne", ""));
            if (!u.alive && uw.hero) states.Add(("picto_crane", ""));
            float sx = -(states.Count - 1) * 17f;
            foreach (var s in states)
            {
                Image im = Img(uw.status, s.picto);
                Local(im.rectTransform, sx, 0, 26, 26);
                if (s.n.Length > 0)
                {
                    TextMeshProUGUI t = Txt(im.transform, s.n, 16, UiKit.Ink, true);
                    Local(t.rectTransform, 22, 2, 24, 20);
                }
                sx += 34f;
            }

            if (uw.bubble != null)
            {
                bool show = !string.IsNullOrEmpty(u.intentKind);
                uw.bubble.gameObject.SetActive(show);
                // une rangée du déroulé (FlowFoes) est déjà dedans, à sa mesure : lui rendre la petite bulle faisait sortir « 16 » du cadre (revue 47)
                if (show && uw.bubble.Find("Intentions") == null)
                {
                    string picto, label = "";
                    switch (u.intentKind)
                    {
                        case "attaque":
                            picto = u.intentAll ? "picto_flamme" : "picto_epee";
                            label = u.intentValue + (u.intentHits > 1 ? " ×" + u.intentHits : "");
                            break;
                        case "defense": picto = "picto_bouclier"; label = u.intentValue > 0 ? u.intentValue.ToString() : ""; break;
                        case "bonus": picto = "picto_fleche"; label = u.intentValue > 0 ? u.intentValue.ToString() : ""; break;
                        case "malus": picto = "picto_goutte"; label = u.intentValue > 0 ? u.intentValue.ToString() : ""; break;
                        default: picto = "picto_inconnu"; break;
                    }
                    bool wide = label.Length > 3;
                    ((Image)uw.bubble.GetComponent<Image>()).sprite = _art != null ? _art.Ui(wide ? "bulle_intention_large" : "bulle_intention") : null;
                    uw.bubble.sizeDelta = new Vector2(wide ? 216f : 148f, 112f);
                    uw.bubblePicto.sprite = _art != null ? _art.Ui(picto) : null;
                    bool alone = label.Length == 0;
                    Local(uw.bubblePicto.rectTransform, alone ? 0f : (wide ? -66f : -36f), -8f, 62f, 62f);
                    uw.bubbleT.text = label;
                    Local(uw.bubbleT.rectTransform, wide ? 34f : 40f, -8f, wide ? 150f : 110f, 70f);
                }
            }
        }

        /// <summary>Lance l'action de la carte d'une unité (planche : images 12 à 53).</summary>
        private void StartAttack(int unitId, float at)
        {
            if (_unitsById.TryGetValue(unitId, out UnitW uw)) uw.attackStart = at;
        }

        private bool TryUnitRect(int id, out Vector2 center, out Vector2 size)
        {
            center = default; size = default;
            if (!_unitsById.TryGetValue(id, out UnitW uw)) return false;
            center = uw.center; size = new Vector2(uw.w, uw.h);
            return true;
        }

        // ------------------------------------------------------------------ main

        private sealed class CardW
        {
            public CardView data;
            public string shadow = "";
            public CanvasGroup glance;   // les chiffres posés sur l'image, au repos (CombatScreen.Glance.cs)
            public RectTransform root;
            public Image frame, glow;
            public TextMeshProUGUI cost, body;
            public Vector2 pos;
            public float rot, scale;
            public int state; // 0 en main, 1 pioché (vole vers la main), 2 joué (au centre puis défausse), 3 défaussé
            public bool parked; // jouée, vol fini, l'hôte n'a pas encore répondu (en ligne) : cachée, elle peut encore revenir
            public float t0;
            public Vector2 from;
            public float fromRot, fromScale;
            public int order;
            public Vector2 flyTo = new Vector2(960f, 470f); // carte jouée : elle file vers sa cible en rapetissant
        }

        private readonly Dictionary<int, CardW> _cards = new Dictionary<int, CardW>();
        private readonly List<CardW> _leaving = new List<CardW>();
        private List<CardW> _handOrder = new List<CardW>();
        private CardW _hover, _press, _drag, _aimCard;
        private Vector2 _pressAt, _dragOffset;
        private bool _aimByClick;
        private int _aimPower = -1, _aimPowerHero = -1;
        private readonly HashSet<int> _pendingPlay = new HashSet<int>();

        private static readonly Vector2 DrawPilePos = new Vector2(62f, 1008f);
        private static readonly Vector2 DiscardPos = new Vector2(1852f, 1008f);
        private static readonly Vector2 PlayCenter = new Vector2(960f, 470f);

        /// <summary>
        /// La main envoyée par l'hôte numérote ses cartes par leur place (0, 1, 2…) : quand une carte part, celles de droite changent de numéro.
        /// Avant, la carte qui volait vers le centre prenait le numéro libéré et devenait sa voisine en plein vol (retour bêta du 9 décembre :
        /// « Le Mat a pu être joué avec un seul d'énergie » ; c'était une autre carte, payée, que l'écran montrait sous la forme du Mat).
        /// Ici, on rapproche les cartes de l'écran de la nouvelle main par leur identité, dans l'ordre : la carte jouée part, les autres
        /// glissent, les piochées arrivent. La carte en vol n'est reprise que si elle est encore dans la main (refus de l'hôte).
        /// </summary>
        private void RematchHand(PlayerView v)
        {
            if (_cards.Count == 0) return;
            var old = _cards.OrderBy(kv => kv.Key).Select(kv => kv.Value).ToList();
            var map = new Dictionary<int, CardW>();
            var used = new HashSet<CardW>();
            int at = 0;
            for (int j = 0; j < v.hand.Count; j++)
            {
                for (int q = at; q < old.Count; q++)
                {
                    CardW w = old[q];
                    if (w.state == 2 || used.Contains(w) || w.data.cardId != v.hand[j].cardId) continue;
                    map[v.hand[j].instanceId] = w; used.Add(w); at = q + 1; break;
                }
            }
            // une carte en vol encore dans la main (l'hôte ne l'a pas encore lue, ou la refuse) garde sa place
            for (int j = 0; j < v.hand.Count; j++)
            {
                int key = v.hand[j].instanceId;
                if (map.ContainsKey(key)) continue;
                CardW w = old.FirstOrDefault(x => x.state == 2 && !used.Contains(x) && x.data.cardId == v.hand[j].cardId);
                if (w != null) { map[key] = w; used.Add(w); }
            }
            var pending = new HashSet<int>();
            _cards.Clear();
            foreach (var kv in map)
            {
                if (kv.Value.data.instanceId != kv.Key) { kv.Value.data.instanceId = kv.Key; DebugHandRematches++; }
                _cards[kv.Key] = kv.Value;
                if (kv.Value.state == 2) pending.Add(kv.Key);
            }
            int gone = -100000;
            foreach (CardW w in old)
                if (!used.Contains(w)) { w.data.instanceId = gone; _cards[gone--] = w; if (w.state == 2) pending.Add(w.data.instanceId); }
            _pendingPlay.Clear();
            foreach (int k in pending) _pendingPlay.Add(k);
        }
        public int DebugHandRematches, DebugPlaysHeld, DebugFoeCards;
        /// <summary>Pour les essais : qui a mis la dernière carte en visée, et à quelle image (revue14, clavier).</summary>
        public string DebugAimWho = "";

        private void SyncHand(PlayerView v, bool animate)
        {
            RematchHand(v);
            var ids = new HashSet<int>(v.hand.Select(c => c.instanceId));
            // Cartes parties : jouées (vers le centre puis la défausse) ou défaussées en fin de tour.
            int k = 0;
            foreach (CardW c in _cards.Values.ToList())
            {
                if (ids.Contains(c.data.instanceId)) continue;
                _cards.Remove(c.data.instanceId);
                if (c == _hover) _hover = null;
                if (c == _drag) _drag = null;
                if (c == _press) _press = null;
                if (c == _pickCard) { _pickCard = null; ShowPickPrompt(false); }
                if (c == _aimCard) CancelAim();
                if (!animate) { _leaving.Remove(c); if (c.root != null) DestroyNow(c.root.gameObject); continue; }
                if (c.state != 2)
                {
                    c.state = 3;
                    c.t0 = Now + 0.06f * k++;
                    c.from = c.pos; c.fromRot = c.rot; c.fromScale = c.scale;
                }
                _pendingPlay.Remove(c.data.instanceId);
                // Jouée ici : son vol est parti au clic. S'il est déjà fini (réponse de l'hôte arrivée après), il ne reste qu'à l'enlever.
                if (c.parked) { if (c.root != null) DestroyNow(c.root.gameObject); continue; }
                if (!_leaving.Contains(c)) _leaving.Add(c);
            }
            // Cartes nouvelles : piochées, elles volent de la pioche vers la main.
            int drawn = 0;
            var order = new List<CardW>();
            foreach (CardView cv in v.hand)
            {
                if (_cards.TryGetValue(cv.instanceId, out CardW c))
                {
                    // Jouée ici et encore dans la main que l'hôte m'envoie. En ligne, cette vue a pu partir avant qu'il lise ma demande
                    // (un autre joueur vient de jouer) : la carte finit son vol. Un refus arrive par SetStatus, qui la rend aussitôt ;
                    // sans réponse du tout, elle revient d'elle-même après PendingGrace (TickHand).
                    if (c.state == 2 && Now - c.t0 > PendingGrace) Unplay(c);
                    if (CardChanged(c.data, cv) || c.shadow != ShadowOf(cv))
                    {
                        // Son texte ou son coût a changé (un allié vient de jouer) : on la refait à la même place. La souris qui la survolait,
                        // la tenait ou visait avec elle suit la nouvelle (avant, la carte survolée retombait et ne se relevait plus).
                        CardW old = c;
                        Vector2 p = c.pos; float r = c.rot, s = c.scale;
                        RawImage oldArt = HandArt(c);
                        Texture before = oldArt != null ? oldArt.texture : null;
                        DestroyNow(c.root.gameObject);
                        c = NewCard(cv); DissolveArt(c, before); c.pos = p; c.rot = r; c.scale = s; c.state = old.state; c.t0 = old.t0; c.from = old.from; c.fromRot = old.fromRot; c.fromScale = old.fromScale;
                        c.flyTo = old.flyTo; c.parked = old.parked;
                        if (c.parked) c.root.gameObject.SetActive(false);
                        int li = _leaving.IndexOf(old);
                        if (li >= 0) _leaving[li] = c; // jouée, en plein vol : la nouvelle continue le vol
                        _cards[cv.instanceId] = c;
                        if (_hover == old) _hover = c;
                        if (_press == old) _press = c;
                        if (_drag == old) _drag = c;
                        if (_aimCard == old) { _aimCard = c; DebugAimWho = "carte refaite " + Time.frameCount; }
                        if (_pickCard == old) _pickCard = c;
                    }
                    c.data = cv;
                }
                else
                {
                    c = NewCard(cv);
                    _cards[cv.instanceId] = c;
                    if (animate)
                    {
                        c.state = 1;
                        c.t0 = Now + 0.09f * drawn++;
                        c.from = DrawPilePos; c.fromRot = 28f; c.fromScale = 0.12f;
                        c.pos = DrawPilePos; c.rot = 28f; c.scale = 0.0f;
                    }
                    else c.state = 0;
                }
                order.Add(c);
            }
            if (animate && drawn > 0) CatsTurn(order); // la première main d'après la boîte : ses cartes se retournent en chats (CombatScreen.Cats.cs)
            _handOrder = order;
            _aimTextOn = int.MinValue;   // la vue a changé : la carte qui vise relit ce qu'elle fera à l'ange (TickAimText)
            for (int i = 0; i < order.Count; i++) order[i].order = i;
            DebugCostInks.Clear();
            foreach (CardW c in order) ApplyPlayable(c);
            if (!animate) foreach (CardW c in order) { HandTarget(c, out c.pos, out c.rot, out c.scale); }
        }

        /// <summary>Temps laissé à l'hôte pour répondre à une carte jouée (en ligne) avant qu'elle revienne d'elle-même dans la main.</summary>
        private const float PendingGrace = 0.9f;

        /// <summary>Une carte jouée que l'hôte n'a pas prise : elle redevient une carte de la main et y retourne en glissant.</summary>
        private void Unplay(CardW c)
        {
            _pendingPlay.Remove(c.data.instanceId);
            _leaving.Remove(c);
            c.state = 0;
            c.parked = false;
            if (c.root == null) return;
            WriteBody(c, -1);   // elle avait gardé le chiffre de l'ange qu'elle visait
            if (c.root.parent != _hand) c.root.SetParent(_hand, false);
            if (!c.root.gameObject.activeSelf) c.root.gameObject.SetActive(true);
        }

        /// <summary>Rend à la main toutes les cartes jouées restées sans réponse (refus de l'hôte).</summary>
        private void ReturnPending()
        {
            foreach (CardW c in _cards.Values) if (c.state == 2) Unplay(c);
        }

        private static bool CardChanged(CardView a, CardView b) => a.cost != b.cost || a.name != b.name || a.text != b.text || a.cardClass != b.cardClass;

        /// <summary>Les encres du coût sur la pastille dorée du cadre (or 0xe0ac35) : toutes sombres, pour rester lisibles dessus.</summary>
        private static readonly Color CostUp = UiKit.Hex(0x1f3f86), CostDown = UiKit.Hex(0x1f5a2c), CostNo = UiKit.Hex(0xa3200f);
        /// <summary>Les encres d'un chiffre qui a bougé dans le texte : plus vives que celles du coût, elles se lisent sur le parchemin, au milieu du noir.</summary>
        private static readonly Color NumberUp = UiKit.Hex(0x1c7d36), NumberDown = UiKit.Hex(0xc4230f);
        /// <summary>Pour le test : l'encre du coût de chaque carte de la main (par numéro de carte).</summary>
        public readonly Dictionary<int, Color> DebugCostInks = new Dictionary<int, Color>();

        private void ApplyPlayable(CardW c)
        {
            bool ok = c.data.playable;
            c.frame.color = ok ? Color.white : new Color(0.66f, 0.64f, 0.62f, 1f);
            // Coût changé en combat (tampon « REFUSÉ », Étiquette, Chariot…) : vert sombre s'il baisse, bleu s'il monte ; la bulle du survol dit pourquoi.
            // Retour des bêta-testeurs du 9 déc. : « des prix en énergie parfois ne sont pas fixes, ce n'est pas expliqué ».
            // Loïc, 18 décembre : « parfois certaines cartes ne montrent pas le coût ». Le coût monté s'écrivait en ocre sur la pastille dorée
            // du cadre : on ne le voyait plus. Les trois encres se lisent maintenant sur l'or (bleu, vert sombre, rouge sombre).
            Deck.Rules.Flow.CardV meta = FlowCard(c.data.instanceId);
            int printed = meta != null ? meta.baseCost : -1;
            Color col = printed < 0 || c.data.cost == printed ? UiKit.Ink : (c.data.cost < printed ? CostDown : CostUp);
            c.cost.color = ok ? col : CostNo;
            DebugCostInks[c.data.instanceId] = c.cost.color;
        }

        private CardW NewCard(CardView cv)
        {
            RectTransform root = BuildFace(_hand, "Carte " + cv.name, cv.cardClass, cv.cardType, cv.picto, cv.name, cv.text, cv.cost, out Image frame, out Image glow, out TextMeshProUGUI cost, cv.cardId, FlowCard(cv.instanceId));
            var c = new CardW { data = cv, root = root, frame = frame, glow = glow, cost = cost, body = _faceBody, scale = HandCardW / FaceW };
            c.shadow = ShadowOf(cv);
            Glance(c);
            if (_catsTurn == 0 && IsCat(HandArt(c)?.texture)) HandEars(c, Now - 9f); // une carte-chat a des oreilles qui dépassent (CombatScreen.Cats.cs)
            return c;
        }

        /// <summary>Une carte à jouer composée : cadre de sa classe, coût, titre, picto, type et texte (dans le repère 384 × 600 du cadre).</summary>
        private RectTransform BuildFace(Transform parent, string name, string cls, string type, string picto, string title, string text, int cost,
                                        out Image frame, out Image glow, out TextMeshProUGUI costT, string artId = null, Deck.Rules.Flow.CardV meta = null)
        {
            RectTransform root = UiKit.Rect(name, parent);
            root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(FaceW, FaceH);
            Image shadow = Img(root, "carte_ombre", "Ombre");
            Local(shadow.rectTransform, 10, 12, FaceW, FaceH);
            if (shadow.sprite == null) shadow.color = new Color(0, 0, 0, 0.25f);
            glow = Img(root, "carte_surbrillance", "Surbrillance");
            Local(glow.rectTransform, 0, 0, 424, 640);
            glow.gameObject.SetActive(false);
            string frameName = "carte_cadre_" + (string.IsNullOrEmpty(cls) ? "neutre" : cls);
            frame = Img(root, frameName, "Cadre");
            Local(frame.rectTransform, 0, 0, FaceW, FaceH);
            if (frame.sprite == null && _art != null) frame.sprite = _art.Ui("carte_cadre_neutre");
            LoadCardFonts();
            costT = Txt(frame.transform, cost.ToString(), _cardTextBoldFont != null ? 50 : 46, UiKit.Ink, true);
            if (_cardTextBoldFont != null) costT.font = _cardTextBoldFont;
            Local(costT.rectTransform, 48 - 192, 46 - 300, 70, 70);
            costT.margin = new Vector4(0, 0, 0, 4);
            CardTitle(frame.transform, title ?? "");
            Texture2D art = CardArt(ShadowArtId(ForgeArtId(artId), meta)); // l'image de « L'Épée » grossit avec ma Forge (CombatScreen.Heroes.cs) ; en Ombre, les cartes du Hibou ont la leur (CombatScreen.OwlShadow.cs)
            if (art != null && art.name.EndsWith("_ombre")) DebugShadowArt = art.name;
            if (art != null)
            {
                // Le héros de la classe en action, sur le panneau d'image du cadre (30, 80, 324 × 224 sur la face 384 × 600).
                RectTransform ar = UiKit.Rect("Illustration", frame.transform);
                Local(ar, 0, 80 + 112 - 300, 324, 224);
                var ri = ar.gameObject.AddComponent<RawImage>();
                ri.texture = art; ri.raycastTarget = false;
                CardTint.Back(ri, CardTint.Of(type)); // la couleur de la sorte, sous le dessin détouré
                CatFace(ri, true); // une carte-chat a des yeux qui suivent la souris (CatEyes.cs)
                // L'étiquette du type du cadre (112..272 × 288..324) repasse par-dessus le bas de l'image : le même cadre, vu par cette fenêtre.
                RectTransform win = UiKit.Rect("Étiquette", frame.transform);
                Local(win, 192 - 192, 306 - 300, 160, 36);
                win.gameObject.AddComponent<RectMask2D>();
                Image again = Img(win, "__aucun", "Cadre (étiquette)");
                again.sprite = frame.sprite; again.color = frame.color;
                Local(again.rectTransform, 0, 300 - 306, FaceW, FaceH);
            }
            else
            {
            Image pic = Img(frame.transform, "picto_" + (string.IsNullOrEmpty(picto) ? "etoile" : picto), "Picto");
            Local(pic.rectTransform, 0, 190 - 300, 158, 158);
            }
            // Rareté : la couleur du cartouche du type (départ et commune gris, peu commune vert, rare bleu, légendaire or, mythique vermillon).
            Color? rar = RarityTint(meta != null ? meta.rarity : null, out bool rarDark);
            if (rar.HasValue)
            {
                Image band = Img(frame.transform, "__aucun", "Rareté");
                band.sprite = null; band.color = rar.Value;
                Local(band.rectTransform, 0, 306 - 300, 152, 28);
            }
            TextMeshProUGUI typeT = Txt(frame.transform, Caps(type), _cardTextBoldFont != null ? 18 : 17, rar.HasValue && rarDark ? UiKit.Cream : UiKit.Ink, true, TextAlignmentOptions.Center, 3);
            if (_cardTextBoldFont != null) typeT.font = _cardTextBoldFont;
            Local(typeT.rectTransform, 0, 307 - 300, 150, 30);
            if (meta != null && meta.ephemeral) DashedBorder(frame.transform);
            if (meta != null && meta.breakIn > 0 && !meta.up && art != null) BreakInTag(frame.transform, meta);
            if (meta != null && meta.pick == 1)
            {
                TextMeshProUGUI pk = Txt(frame.transform, "+ une carte de ta main", 15, UiKit.Hex(0x6f6559), false, TextAlignmentOptions.Center);
                Local(pk.rectTransform, 0, 556 - 300, 300, 22);
            }
            // Le Hibou en Ombre (Loïc, 14 décembre : « que le texte sur les cartes change quand il passe en ombre, pas juste un texte écrit
            // dessous ») : le texte entier de la carte tel qu'elle agit (Armure et soins réécrits en dégâts), à l'encre violette, à sa place
            bool shadowFull = meta != null && !string.IsNullOrEmpty(meta.shadowFull);
            if (shadowFull) text = meta.shadowFull;
            string bodyRich = CardBody(text, meta == null ? "" : shadowFull ? meta.shadowBase : meta.textBase);
            TextMeshProUGUI body = Txt(frame.transform, bodyRich, 28, shadowFull ? ShadowInk : UiKit.Ink, false, TextAlignmentOptions.Center);
            if (_cardTextFont != null) body.font = _cardTextFont;
            _faceBody = body;
            if (parent != _hand) TipOnCard(root, text, meta != null && meta.kind == "pouvoir"); // la main a son propre survol (TickTips)
            Local(body.rectTransform, (26 + 358) * 0.5f - 192, (336 + 560) * 0.5f - 300, 318, 184); // s'arrête à y 540 (cette écriture tombe 7 px plus bas) : le médaillon commence à y 557, la dernière ligne passait dessous (La Porte, Cierge Noir, Bulle : 24 décembre)
            body.textWrappingMode = TextWrappingModes.Normal;
            // la police des cartes est plus étroite et plus basse que l'ancienne : un corps un peu plus grand pour la même lisibilité
            body.enableAutoSizing = true; body.fontSizeMin = _cardTextFont != null ? 19 : 17; body.fontSizeMax = _cardTextFont != null ? 33 : 30;
            if (shadowFull) { ShadowEdges(frame.transform); DebugShadowFaces++; DebugShadowFaceText = text; }
            else if (meta != null && !string.IsNullOrEmpty(meta.shadowText)) ShadowLine(frame.transform, body, meta.shadowText);   // repli : une phrase que les règles n'ont pas su réécrire
            return root;
        }

        /// <summary>Pour le test : nombre de compteurs de Rodage posés, et le dernier texte.</summary>
        public int DebugBreakInTags;
        public string DebugBreakInText = "";

        /// <summary>
        /// Rodage (cartes du 9 décembre) : « 3 sur 4 » dans le coin haut gauche de l'image (l'image : 30..354 × 80..304 ; le coût finit
        /// à y 81, le titre à y 76), là où on le voit même quand la carte est en main et pas survolée. Plus rien quand la carte est rodée.
        /// </summary>
        private void BreakInTag(Transform frame, Deck.Rules.Flow.CardV meta)
        {
            int n = Mathf.Clamp(meta.uses, 0, meta.breakIn);
            Image tag = Img(frame, "__aucun", "Rodage");
            tag.sprite = null; tag.color = UiKit.Ink; tag.raycastTarget = false;
            Local(tag.rectTransform, 92 - 192, 107 - 300, 120, 44); // 120 × 44 : la carte en main est réduite, 80 × 30 s'y lisait mal
            string label = n + " sur " + meta.breakIn;
            TextMeshProUGUI t = Txt(tag.transform, label, 20, UiKit.Cream, true, TextAlignmentOptions.Center);
            if (_cardTextBoldFont != null) t.font = _cardTextBoldFont;
            UiKit.Stretch(t.rectTransform);
            t.enableAutoSizing = true; t.fontSizeMin = 18; t.fontSizeMax = 30;
            DebugBreakInTags++; DebugBreakInText = label;
        }

        // ---------------- l'écriture des cartes ----------------
        // Retour de Loïc du 8 décembre : « changer la font des cartes, mets un truc très Moyen Âge, genre qu'on voyait dans les reliures
        // avec la majuscule très stylisée ». Titre en gothique, texte dans une écriture médiévale lisible aux chiffres clairs,
        // première lettre du texte en grand et en rouge quand il commence par une majuscule.
        // Polices fabriquées par Deck > Fabriquer les polices des cartes ; si elles manquent, la carte garde l'ancienne écriture.
        private static TMP_FontAsset _cardTitleFont, _cardTextFont, _cardTextBoldFont, _cardInitialFont;
        private static bool _cardFontsLoaded;
        public static bool DebugCardFonts => _cardTitleFont != null && _cardTextFont != null && _cardTextBoldFont != null && _cardInitialFont != null;

        /// <summary>L'écriture gothique des titres de carte, pour les écrans qui ne sont pas ici (null sans elle).</summary>
        public static TMP_FontAsset TitleFont() { LoadCardFonts(); return _cardTitleFont; }

        private static void LoadCardFonts()
        {
            if (_cardFontsLoaded) return;
            _cardFontsLoaded = true;
            _cardTitleFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Carte Titre SDF");
            _cardTextFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Carte Texte SDF");
            _cardTextBoldFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Carte Texte Gras SDF");
            _cardInitialFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Lettrine SDF");
        }

        /// <summary>
        /// Le nom de la carte, en entier dans l'écriture des titres (gothique), centré dans la zone du titre (262 de large, centrée en 222 × 46).
        /// Pas de lettrine dans le titre : Loïc n'en veut pas (« j'aime pas dans le titre », 8 décembre). La majuscule stylisée reste en tête du texte.
        /// </summary>
        private void CardTitle(Transform frame, string title)
        {
            bool old = _cardTitleFont == null; // polices absentes : l'ancien titre en capitales
            TextMeshProUGUI t = Txt(frame, old ? Caps(title) : title, old ? 30 : 38, UiKit.Ink, old, TextAlignmentOptions.Center, old ? 2 : 0);
            if (!old) t.font = _cardTitleFont;
            Local(t.rectTransform, 222 - 192, (old ? 46 : 48) - 300, 262, 56);
            t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = old ? 30 : 38;
        }

        /// <summary>Le texte de la dernière carte composée par BuildFace (la main le réécrit pendant la visée).</summary>
        private TextMeshProUGUI _faceBody;

        /// <summary>
        /// Le texte d'une carte tel qu'il s'écrit : mots-clés en gras, lettrine, et les chiffres du moment en couleur. Loïc, 23 décembre :
        /// « quand il y a des améliorations de cartes et que les dommages ou les armures changent, il faut que ça change aussi sur la carte.
        /// Si c'est plus, c'est vert ou si c'est moins, c'est rouge. » Les règles donnent le chiffre du moment ; « basis » : le texte normal.
        /// </summary>
        private string CardBody(string text, string basis)
        {
            string plain = text ?? "";
            int flavor = plain.IndexOf("\n<i>", StringComparison.Ordinal);   // la ligne d'ambiance d'une carte de Melchisédech ne compte pas
            string rich = GrownInk(BoldKeywords(plain), basis, flavor >= 0 ? plain.Substring(0, flavor) : plain);
            return _cardTextFont != null && _cardInitialFont != null ? WithInitial(rich) : rich;
        }

        private CardW _aimTextCard;
        private int _aimTextOn = -1;
        /// <summary>Pour le test : le dernier texte écrit sur une carte pendant qu'elle vise un ange.</summary>
        public string DebugAimedText = "";

        /// <summary>
        /// La carte tenue au-dessus d'un ange écrit ce qu'elle fera à CET ange (ses Entailles, la Proie, sa règle), puis reprend le texte de
        /// la main quand la flèche le quitte. Jouée, elle garde son dernier chiffre pendant son vol.
        /// </summary>
        private void TickAimText()
        {
            CardW c = _aimCard;
            int on = c != null ? _aimHover : -1;
            if (c == _aimTextCard && on == _aimTextOn) return;
            if (_aimTextCard != null && _aimTextCard != c && _aimTextCard.state != 2) WriteBody(_aimTextCard, -1);
            _aimTextCard = c; _aimTextOn = on;
            if (c != null) WriteBody(c, on);
        }

        private void WriteBody(CardW c, int on)
        {
            Deck.Rules.Flow.CardV meta = c == null || c.body == null ? null : FlowCard(c.data.instanceId);
            if (meta == null || meta.id != c.data.cardId || IAmBoss) return;
            Deck.Rules.Flow.AimedV a = on >= 0 && meta.aimed != null ? meta.aimed.Find(x => x.target == on) : null;
            bool shadowFull = !string.IsNullOrEmpty(meta.shadowFull);
            string s = a != null ? CardBody(a.text, a.basis) : CardBody(shadowFull ? meta.shadowFull : c.data.text, shadowFull ? meta.shadowBase : meta.textBase);
            if (a != null) DebugAimedText = a.text;
            if (c.body.text != s) c.body.text = s;
        }

        /// <summary>Pour le test : combien de cartes à l'écran ont un chiffre en vert ou en rouge, et le dernier texte ainsi écrit.</summary>
        public int DebugGrownFaces;
        public string DebugGrownText = "";
        private static readonly System.Text.RegularExpressions.Regex NumberRx = new System.Text.RegularExpressions.Regex(@"\d+", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

        /// <summary>Écrit en gras et un peu plus grand les nombres du texte qui ont bougé depuis le texte normal : verts s'ils ont monté,
        /// rouges s'ils ont baissé. « rich » : le texte avec ses mots-clés en gras (aucun chiffre dans ses balises) ; « basis » vide : rien n'a bougé.</summary>
        private string GrownInk(string rich, string basis, string now)
        {
            List<int> grown = Deck.Rules.Arcana.ArcanaText.GrownNumbers(basis, now);
            List<int> shrunk = Deck.Rules.Arcana.ArcanaText.ShrunkNumbers(basis, now);
            if (grown.Count + shrunk.Count == 0 || string.IsNullOrEmpty(rich)) return rich;
            int n = -1;
            string up = ColorUtility.ToHtmlStringRGB(NumberUp), down = ColorUtility.ToHtmlStringRGB(NumberDown);
            string done = NumberRx.Replace(rich, m => { n++; return grown.Contains(n) || shrunk.Contains(n) ? "<b><size=125%><color=#" + (grown.Contains(n) ? up : down) + ">" + m.Value + "</color></size></b>" : m.Value; });
            DebugGrownFaces++; DebugGrownText = now;
            return done;
        }

        /// <summary>La première lettre du texte en lettrine rouge. Seulement si le texte commence par une majuscule : « 3 dégâts » reste tel quel.</summary>
        private static string WithInitial(string rich)
        {
            if (string.IsNullOrEmpty(rich)) return rich;
            int i = 0;
            while (i < rich.Length && rich[i] == '<') { int j = rich.IndexOf('>', i); if (j < 0) return rich; i = j + 1; }
            if (i >= rich.Length || !char.IsLetter(rich[i]) || !char.IsUpper(rich[i])) return rich;
            return rich.Substring(0, i) + "<font=\"Lettrine SDF\"><size=165%><color=#" + ColorUtility.ToHtmlStringRGB(UiKit.Red) + ">" + rich[i] + "</color></size></font>" + rich.Substring(i + 1);
        }

        private static Color? RarityTint(string rarity, out bool dark)
        {
            dark = false;
            switch ((rarity ?? "").ToLowerInvariant())
            {
                case "depart": case "commune": return new Color(0.62f, 0.6f, 0.56f, 0.55f);
                case "peucommune": dark = true; return UiKit.Hex(0x4f7d55);
                case "rare": dark = true; return UiKit.Hex(0x2b4f8f);
                case "legendaire": return UiKit.Hex(0xd49a16);
                case "mythique": dark = true; return UiKit.Hex(0xe34234);
                default: return null;
            }
        }

        /// <summary>Carte éphémère (copie) : un bord en pointillés à l'encre.</summary>
        private void DashedBorder(Transform frame)
        {
            const float inset = 8f, dash = 18f, gap = 12f, th = 4f;
            float w = FaceW - inset * 2f, h = FaceH - inset * 2f;
            void Dash(float x, float y, float dw, float dh)
            {
                Image d = Img(frame, "__aucun", "Pointillé"); d.sprite = null; d.color = UiKit.Ink;
                Local(d.rectTransform, x, y, dw, dh);
            }
            for (float x = -w / 2f + dash / 2f; x < w / 2f; x += dash + gap) { Dash(x, -h / 2f, dash, th); Dash(x, h / 2f, dash, th); }
            for (float y = -h / 2f + dash / 2f; y < h / 2f; y += dash + gap) { Dash(-w / 2f, y, th, dash); Dash(w / 2f, y, th, dash); }
        }

        /// <summary>La carte de la main dans la vue du déroulé (rareté, éphémère, choix d'une carte).</summary>
        private Deck.Rules.Flow.CardV FlowCard(int index)
        {
            if (_v == null || !_v.hasFlow || _v.flow == null || _v.flow.combat == null) return null;
            // Melchisédech (le possédé au combat final) joue sa propre main : ses cartes prennent aussi CardArt/<id>.
            foreach (var c in _v.flow.combat.iAmBoss ? _v.flow.combat.bossHand : _v.flow.combat.hand) if (c.index == index) return c;
            return null;
        }

        private static readonly Dictionary<string, Texture2D> CardArtCache = new Dictionary<string, Texture2D>();

        /// <summary>L'image d'une carte telle qu'elle est en ce moment : son chat quand « La Boîte de Schrödinger » est passée (CombatScreen.Cats.cs), son dessin sinon.</summary>
        private static Texture2D CardArt(string id)
        {
            Texture2D cat = CatArt(id);
            return cat != null ? cat : PlainArt(id);
        }

        /// <summary>Illustration Resources/CardArt/&lt;id&gt; (mise en cache) ; une carte améliorée prend l'image de sa carte de base. Null s'il n'y en a pas.</summary>
        private static Texture2D PlainArt(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (CardArtCache.TryGetValue(id, out Texture2D t)) return t;
            t = Resources.Load<Texture2D>("CardArt/" + id);
            if (t == null)
            {
                string b = BaseArtId(id);
                if (b.Length > 0 && b != id) t = Resources.Load<Texture2D>("CardArt/" + b);
            }
            CardArtCache[id] = t;
            return t;
        }

        /// <summary>L'identifiant sans sa marque d'amélioration (« eclipse+ », « eclipse_plus » : « eclipse »).</summary>
        private static string BaseArtId(string id)
        {
            int cut = 0;
            while (cut < id.Length && (char.IsLetterOrDigit(id[cut]) || id[cut] == '_')) cut++;
            string b = id.Substring(0, cut);
            foreach (string suf in new[] { "_plus", "_up", "_amelioree", "_ameliore" }) if (b.EndsWith(suf)) b = b.Substring(0, b.Length - suf.Length);
            return b;
        }

        private static float HandW(int n) => n <= 7 ? HandCardW : Mathf.Min(HandCardW, (1560f - 6f * 7f) / 8f);

        /// <summary>La place d'une carte dans la main au repos, sans tenir compte de la carte survolée.</summary>
        private void HandRest(CardW c, out Vector2 pos, out float rot, out float scale)
        {
            // Une carte jouée qui attend la réponse de l'hôte ne tient plus de place : la main se referme au clic.
            int n = 0, i = 0;
            foreach (CardW x in _handOrder) { if (x.state == 2 && x != c) continue; if (x == c) i = n; n++; }
            // La main posée sur la scène et coupée par le bas de l'écran : au repos on ne voit que le haut des cartes.
            // Les cartes ne se recouvrent plus (retour de Loïc du 8 décembre) : 6 de jour jusqu'à 8 cartes, au-delà elles se serrent.
            // Toute la main tient entre la pioche et la défausse (x 180 à 1740) : à 8 cartes elles rapetissent un peu.
            float w = HandW(n);
            float spacing = n <= 8 ? w + 6f : (1560f - w) / (n - 1);
            float r = i - (n - 1) * 0.5f;
            float hh = FaceH * w / FaceW;
            pos = new Vector2(960f + r * spacing, 908f + 5f * r * r + hh * 0.5f); // le haut des cartes du milieu à y 908
            rot = -1.6f * r;
            scale = w / FaceW;
        }

        private void HandTarget(CardW c, out Vector2 pos, out float rot, out float scale)
        {
            int i = c.order;
            HandRest(c, out pos, out rot, out scale);
            CardW focus = _aimCard ?? _hover;
            if (focus != null && focus != c && focus.state == 0 && _drag == null)
            {
                int d = i - focus.order;
                if (Mathf.Abs(d) == 1) pos.x += Mathf.Sign(d) * 46f;
                else if (Mathf.Abs(d) == 2) pos.x += Mathf.Sign(d) * 20f;
            }
            if (c == focus)
            {
                // La carte survolée monte, grandit et se lit en entier : droite, son bas au bas de l'écran.
                scale = HoverCardW / FaceW;
                rot = 0f;
                pos.y = StageH - FaceH * scale * 0.5f;
                pos.x = Mathf.Clamp(pos.x, 300f, 1620f);
            }
            if (c == _drag)
            {
                pos = MouseMock() + _dragOffset;
                rot = 0f;
                scale = 0.58f;
            }
        }

        // ------------------------------------------------------------------ souris

        /// <summary>Position simulée (captures, tests) : si non nulle, remplace la souris.</summary>
        public Vector2? SimulatedPointer;

        /// <summary>Une cinématique couvre l'écran : la souris ne joue rien dessous.</summary>
        public bool InputBlocked;

        private Vector2 MouseMock()
        {
            if (SimulatedPointer.HasValue) return SimulatedPointer.Value;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null || _stage == null) return new Vector2(-999, -999);
            Vector2 screen = mouse.position.ReadValue();
            Camera cam = _cam;
            Canvas canvas = _stage.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay) cam = null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_stage, screen, cam, out Vector2 lp);
            return new Vector2(lp.x + StageW * 0.5f, StageH * 0.5f - lp.y);
        }

        private static bool InRotRect(Vector2 m, Vector2 center, float w, float h, float rotDeg)
        {
            Vector2 d = m - center;
            float a = rotDeg * Mathf.Deg2Rad; // rotation écran (y vers le bas : on inverse)
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            float lx = c * d.x - s * d.y, ly = s * d.x + c * d.y;
            return Mathf.Abs(lx) <= w * 0.5f && Mathf.Abs(ly) <= h * 0.5f;
        }

        private CardW HitHand(Vector2 m)
        {
            if (_popupOpen || _v == null || _v.phase != "Combat") return null;
            if (_hover != null && _hover.state == 0)
            {
                HandTarget(_hover, out Vector2 hp, out float hr, out float hs);
                if (InRotRect(m, hp, FaceW * hs * 1.05f, FaceH * hs * 1.3f, hr)) return _hover;
                // Sa place au repos compte aussi. Une carte du bord se lit recentrée (à 8 cartes et plus) : la souris posée sur le bout
                // qui dépasse n'est plus sur la carte agrandie, et sans ceci la carte montait et retombait à chaque image.
                HandRest(_hover, out Vector2 rp, out float rr, out float rs);
                if (InRotRect(m, rp, FaceW * rs, FaceH * rs, rr)) return _hover;
            }
            for (int i = _handOrder.Count - 1; i >= 0; i--)
            {
                CardW c = _handOrder[i];
                if (c.state != 0) continue;
                HandTarget(c, out Vector2 p, out float r, out float s);
                if (c == _hover) continue;
                if (InRotRect(m, p, FaceW * s, FaceH * s, r)) return c;
            }
            return null;
        }

        private int HitUnit(Vector2 m, ICollection<int> valid)
        {
            foreach (UnitW uw in _unitsById.Values)
                if (valid.Contains(uw.id) && Mathf.Abs(m.x - uw.center.x) <= uw.w * 0.55f && Mathf.Abs(m.y - uw.center.y) <= uw.h * 0.55f)
                    return uw.id;
            return -1;
        }

        private static bool NeedsTarget(CardView c) => (c.targetKind == 1 || c.targetKind == 2) && c.validTargets.Count > 0;

        /// <summary>Boutons de travail (sièges, robots, longueur) : visibles dans l'éditeur, ou après F1 dans le jeu.</summary>
        public static bool DebugBar => Application.isEditor || _debugBarOn;
        private static bool _debugBarOn;

        /// <summary>
        /// Échap : ferme la fenêtre ouverte, sinon annule la visée, sinon ouvre le menu (il n'a pas de bouton à l'écran).
        /// F1 montre ou cache les boutons de travail.
        /// </summary>
        private void EscapeKey()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            if (kb.f1Key.wasPressedThisFrame) { _debugBarOn = !_debugBarOn; _seatSignature = "?"; DrawSeatBar(); }
            if (!kb.escapeKey.wasPressedThisFrame || InputBlocked) return;
            DebugEscapeSeen++;
            if (_colOpen) { CloseCollection(); return; }
            if (_popupOpen) { ClosePopup(); return; }
            // un souvenir interdit à l'écran : Échap vaut COMPRIS
            if (_memoryLayer != null && _memoryLayer.childCount > 0) { if (_v != null) _memoryPending.Remove(_v.playerId); CloseMemory(); return; }
            if (CancelFiole()) { DebugEscapeBranch = "fiole"; return; }
            if (EscapeScreen()) { DebugEscapeBranch = "écran"; return; }
            if (_aimCard != null || _aimPower >= 0) { CancelAim(); return; }
            DebugEscapeBranch = "menu"; ShowMenuPopup();
        }

        private void HandleInput()
        {
            if (InputBlocked) return;
            if (_colOpen) return;
            if (_v == null || _v.phase != "Combat" || _v.over) return;
            // une page à lire couvre la main : son clic « suite » prenait une carte dessous, et E finissait le tour
            if (NoticeOpen) { if (_aimCard != null || _aimPower >= 0) CancelAim(); _press = null; _drag = null; _hover = null; return; }
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool sim = SimulatedPointer.HasValue;
            bool down = !sim && mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool up = !sim && mouse != null && mouse.leftButton.wasReleasedThisFrame;
            bool held = !sim && mouse != null && mouse.leftButton.isPressed;
            bool cancel = !sim && mouse != null && mouse.rightButton.wasPressedThisFrame; // Échap est géré par EscapeKey (menu)
            Vector2 m = MouseMock();
            if (HandleKeys(sim)) return;   // le clavier : 1 à 0 pour une carte, E pour finir le tour (CombatScreen.Keys.cs)
            if (_fioleAim >= 0) { HandleFioleAim(down, held, cancel, sim, m); return; }

            if (_popupOpen) { if (cancel) ClosePopup(); return; }

            if (_pickCard != null)
            {
                if (cancel || _pickCard.root == null) { _pickCard = null; ShowPickPrompt(false); return; }
                CardW h = HitHand(m);
                _hover = h != _pickCard ? h : null;
                if (_hover != null) GameCursor.Over();
                if (up && _hover != null)
                {
                    CardW pc = _pickCard; int t = _pickTarget, chosen = _hover.data.instanceId;
                    _pickCard = null; ShowPickPrompt(false);
                    PlayCard(pc, t, chosen);
                }
                return;
            }

            if (_aimCard != null || _aimPower >= 0)
            {
                if (cancel) { CancelAim(); return; }
                ICollection<int> valid = AimTargets();
                int target = HitUnit(m, valid);
                _aimHover = target;
                if (target >= 0) GameCursor.Aim(); // la main d'ange vise : ses rayons rougissent
                if (_aimByClick ? down : up)
                {
                    if (target >= 0) ResolveAim(target);
                    else if (_aimByClick && _aimCard != null && HitHand(m) == _aimCard) { /* reclic sur la carte : on garde la visée */ }
                    else CancelAim();
                }
                return;
            }
            if (_drag != null)
            {
                GameCursor.Hold();
                if (cancel) { _drag = null; return; }
                if (up)
                {
                    CardW c = _drag;
                    _drag = null;
                    if (m.y < 620f && c.data.playable) PlayCard(c, -1);
                }
                return;
            }

            CardW wasHover = _hover;
            _hover = HitHand(m);
            if (_hover != null) GameCursor.Over(); // les cartes de la main ne passent pas par l'EventSystem : la main d'ange l'apprend ici
            if (_hover != null && _hover != wasHover) Sfx.Varied("survol", 0.4f, 0.08f);
            if (down && _hover != null) { _press = _hover; _pressAt = m; if (_hover.data.playable) Sfx.Play("carte_prise", 0.7f); }
            if (_press != null && held && (m - _pressAt).magnitude > 18f)
            {
                CardW c = _press;
                _press = null;
                if (!c.data.playable) { Refused(c); return; }
                if (NeedsTarget(c.data)) { _aimCard = c; _aimByClick = false; Sfx.Play("viser", 0.7f); DebugAimWho = "glissé " + Time.frameCount; }
                else { _drag = c; HandTarget(c, out Vector2 p, out _, out _); _dragOffset = new Vector2(0f, 0f); }
                return;
            }
            if (up && _press != null)
            {
                CardW c = _press;
                _press = null;
                if (!c.data.playable) { c.t0 = Now; Refused(c); return; }
                if (NeedsTarget(c.data)) { _aimCard = c; _aimByClick = true; Sfx.Play("viser", 0.7f); DebugAimWho = "relâché " + Time.frameCount; }
                else PlayCard(c, -1);
            }
        }

        /// <summary>Carte qu'on ne peut pas jouer : pas assez d'énergie, ou refusée pour une autre raison.</summary>
        private void Refused(CardW c)
        {
            bool noEnergy = _v != null && _v.energy < c.data.cost;
            Sfx.Play(noEnergy ? "energie_vide" : "carte_refusee", 0.8f);
            _refused = c; _refusedAt = Now; _refusedWhy = FlowCard(c.data.instanceId)?.whyNot ?? ""; // dit au-dessus d'elle (CombatScreen.KeyHint.cs)
        }

        private ICollection<int> AimTargets()
        {
            if (_fioleAim >= 0) return FioleTargets();
            if (_aimCard != null) return _aimCard.data.validTargets;
            if (_aimPower >= 0)
            {
                // Chaque Voix dit ce qu'elle peut viser (règles : OptionV.targets) : un ange pour Murmure, Parjure et Faux pas, un héros
                // pour Grippe et Maléfice. Avant, toutes visaient des héros (reste du premier prototype) : les règles refusaient Murmure,
                // Parjure et Faux pas (retour de Loïc du 13 décembre, « Faux pas » : « ça marche pas ça »).
                OptionView voice = _v.powers.FirstOrDefault(o => o.index == _aimPower);
                if (voice != null && voice.targets != null) return voice.targets;
                return Array.Empty<int>();
            }
            return Array.Empty<int>();
        }

        private void ResolveAim(int target)
        {
            if (_aimCard != null) { CardW c = _aimCard; CancelAim(); PlayCard(c, target); return; }
            if (_aimPower >= 0)
            {
                // une seule cible par Voix : a = la Voix, b = l'unité visée (ArcanaAuthority.ToFlow en fait UseVoice)
                int power = _aimPower;
                CancelAim();
                Emit(PlayerIntent.Of(_v.playerId, IntentKind.UsePower, power, target));
            }
        }

        private int _aimHover = -1;

        private void CancelAim()
        {
            _aimCard = null;
            _press = null;   // un appui resté en l'air ne relance pas la visée (revue13, clavier)
            _aimPower = -1;
            _aimPowerHero = -1;
            _aimHover = -1;
            _aimByClick = false;
        }

        /// <summary>Où file une carte jouée : sa cible, sinon le héros qui la joue, sinon le centre.</summary>
        private Vector2 FlyTarget(int target)
        {
            if (target >= 0 && TryUnitRect(target, out Vector2 c, out _)) return c;
            foreach (UnitW uw in _unitsById.Values) if (uw.hero && uw.mine) return uw.center;
            return PlayCenter;
        }

        private CardW _pickCard;
        private int _pickTarget = -1;
        private TextMeshProUGUI _pickPrompt;

        /// <summary>Une carte qui demande de choisir une autre carte de la main : la consigne s'affiche, la main attend un clic.</summary>
        private void ShowPickPrompt(bool on)
        {
            if (_pickPrompt == null)
            {
                // entre les deux numéros de page peints dans le Livre (vers x 480 et x 1440) : deux lignes, comme la consigne des fioles
                _pickPrompt = Txt(_hud, "Choisis une autre carte de ta main\n<size=70%>clic droit : annuler</size>", 26, UiKit.Ink, true, TextAlignmentOptions.Center, 1);
                Place(_pickPrompt.rectTransform, 960f, 846f, 850f, 72f);
                _pickPrompt.textWrappingMode = TextWrappingModes.NoWrap;
                InkHalo.Add(_pickPrompt, 2.6f, UiKit.Cream);
            }
            _pickPrompt.gameObject.SetActive(on);
        }

        private void PlayCard(CardW c, int target, int pick = -1)
        {
            if (_v == null) return;
            // Une carte part encore vers l'hôte (en ligne, un aller-retour) : la suivante attend sa réponse. Elle est désignée par sa place
            // dans la main, et cette place change quand la première part : jouée trop vite, l'hôte aurait lu une autre carte.
            if (_pendingPlay.Count > 0 && !_pendingPlay.Contains(c.data.instanceId)) { DebugPlaysHeld++; return; }
            if (pick < 0 && !IAmBoss)
            {
                Deck.Rules.Flow.CardV fc = FlowCard(c.data.instanceId);
                if (fc != null && fc.pick == 1 && _handOrder.Any(x => x != c && x.root != null && x.state == 0))
                {
                    _pickCard = c; _pickTarget = target;
                    ShowPickPrompt(true);
                    Sfx.Play("viser", 0.7f);
                    return;
                }
            }
            // La carte part tout de suite au centre ; si l'hôte la refuse, elle revient en main au prochain affichage.
            c.state = 2;
            c.t0 = Now;
            _myPlayAt = Now;
            c.from = c.pos; c.fromRot = c.rot; c.fromScale = c.scale;
            c.flyTo = FlyTarget(target >= 0 ? target : ShadowTarget(c));
            c.parked = false;
            _pendingPlay.Add(c.data.instanceId);
            CatSays(c);
            if (!_leaving.Contains(c)) _leaving.Add(c); // elle s'envole au clic, sans attendre la réponse de l'hôte (en ligne : un aller-retour)
            if (_hover == c) _hover = null;
            if (IAmBoss) { Emit(PlayerIntent.Flow(_v.playerId, Deck.Rules.Flow.IntentKind.BossPlay, c.data.instanceId, target, 0)); return; }
            Emit(PlayerIntent.Of(_v.playerId, IntentKind.PlayCard, c.data.instanceId, target, pick));
        }

        private void Send(IntentKind kind)
        {
            if (_v == null) return;
            CancelAim();
            Emit(PlayerIntent.Of(_v.playerId, kind));
        }

        private void Emit(PlayerIntent intent)
        {
            IntentSound(intent);
            IntentChosen?.Invoke(intent);
        }

        /// <summary>Le son de la décision du joueur, tout de suite (l'hôte répondra ensuite par ses propres lignes).</summary>
        private static void IntentSound(PlayerIntent i)
        {
            if (!Application.isPlaying || i == null) return;
            if (i.Kind != IntentKind.Flow) return;
            switch ((FK)i.a)
            {
                case FK.VoteEvent: case FK.ExtraBallot: Sfx.Play("vote"); break;
                case FK.VotePath: Sfx.Play("chemin"); break;
                case FK.TakeReward: Sfx.Play("butin_choisi"); break;
                case FK.Buy: case FK.SecretBuy: Sfx.Play("achat"); break;
                case FK.HotelAction: Sfx.Play(i.b == 1 ? "amelioration" : "clic"); break;
                case FK.Hammer: Sfx.Play("marteau"); break;
                case FK.Accuse: Sfx.Play("accuse"); break;
            }
        }

        // ------------------------------------------------------------------ visée

        private readonly List<Image> _aimDots = new List<Image>();
        private Image _aimHead;
        private const int AimDotCount = 16, AimDotMax = 30; // une carte ; la flèche d'une fiole, qui traverse l'écran

        private void BuildAim()
        {
            for (int i = 0; i < AimDotMax; i++)
            {
                Image d = Img(_aim, "visee_point", "Point de visée");
                if (d.sprite == null) d.color = UiKit.Red;
                d.gameObject.SetActive(false);
                _aimDots.Add(d);
            }
            _aimHead = Img(_aim, "visee_pointe", "Pointe de visée");
            if (_aimHead.sprite == null) _aimHead.color = UiKit.Red;
            _aimHead.gameObject.SetActive(false);
        }

        private Vector2 AimStart()
        {
            if (_aimCard != null)
            {
                HandTarget(_aimCard, out Vector2 p, out _, out float s);
                return new Vector2(p.x, p.y - FaceH * s * 0.5f + 10f);
            }
            if (_aimPowerHero >= 0 && _unitsById.TryGetValue(_aimPowerHero, out UnitW uw)) return uw.center;
            return new Vector2(1710f, 770f);
        }

        private void UpdateAim(float now)
        {
            if (_fioleAim >= 0) { DrawFioleArrow(now); return; }
            bool on = _aimCard != null || _aimPower >= 0;
            if (!on) { HideAimArrow(); return; }
            Vector2 s = AimStart();
            Vector2 e = MouseMock();
            if (_aimHover >= 0 && _unitsById.TryGetValue(_aimHover, out UnitW tu)) e = Vector2.Lerp(e, tu.center, 0.35f);
            Vector2 c = new Vector2(s.x + (e.x - s.x) * 0.15f, Mathf.Min(s.y, e.y) - 140f);
            DrawAimArrow(s, c, e, AimDotCount, now);
        }

        private void HideAimArrow()
        {
            foreach (Image d in _aimDots) d.gameObject.SetActive(false);
            _aimHead.gameObject.SetActive(false);
        }

        /// <summary>La flèche de visée : des points qui avancent le long de la courbe, puis la pointe.</summary>
        private void DrawAimArrow(Vector2 s, Vector2 c, Vector2 e, int dots, float now)
        {
            float march = (Step(now) * 1.5f) % 1f;
            for (int i = 0; i < _aimDots.Count; i++)
            {
                Image d = _aimDots[i];
                d.gameObject.SetActive(i < dots);
                if (i >= dots) continue;
                float t = (i + march) / (dots + 0.8f);
                Vector2 p = Bez(s, c, e, t);
                float size = Mathf.Lerp(12f, 30f, t);
                Place(d.rectTransform, p.x, p.y, size, size);
            }
            Vector2 tan = Bez(s, c, e, 1f) - Bez(s, c, e, 0.97f);
            float ang = Mathf.Atan2(-tan.y, tan.x) * Mathf.Rad2Deg - 90f;
            _aimHead.gameObject.SetActive(true);
            Place(_aimHead.rectTransform, e.x, e.y, 76f, 76f);
            _aimHead.rectTransform.localEulerAngles = new Vector3(0, 0, ang);
        }

        private static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }

        // ------------------------------------------------------------------ animations

        /// <summary>Une action programmée ; fight : elle appartient au combat à l'écran, et s'en va avec lui (SweepLastFight).</summary>
        private sealed class Timed { public float at; public Action act; public bool fight; }
        private readonly List<Timed> _timeline = new List<Timed>();
        private float _lastHitAt;

        private sealed class Fx
        {
            public RectTransform rt;
            public float t0, life;
            public Action<Fx, float> tick;
            public Material mat, mat2;
            public RectTransform rt2;
        }
        private readonly List<Fx> _fxList = new List<Fx>();

        private void At(float t, Action a) => _timeline.Add(new Timed { at = t, act = a, fight = _inFinale || (_v != null && _v.phase == "Combat" && !_v.over) });

        /// <summary>
        /// Rejoue les événements reçus : carte jouée → action de la carte du héros + effet d'encre de sa classe, calé sur le coup ;
        /// coups des anges → action de leur carte, l'un après l'autre ; dégâts, bouclier et soins éclatent à l'encre sur la cible.
        /// </summary>
        /// <summary>Au-delà de ce nombre de cartes jouées reçues d'un coup, l'écran montre l'état sans rejouer (retour après une longue absence).</summary>
        public const int BacklogCards = 24;
        private float _animEnd;     // heure d'écran où tout ce qui est déjà programmé aura été montré
        private float _myCardNext;  // ma prochaine carte ne part pas avant cette heure (MyCardGap entre deux de mes cartes)
        /// <summary>Secondes d'animation de combat encore à montrer (cartes des autres, coups des anges). Les robots attendent que ce soit presque fini.</summary>
        public float AnimBusy
        {
            get
            {
                float now = Now, busy = Mathf.Max(_animEnd, Mathf.Max(_lastHitAt, _strikesUntil)) - now;
                // trop de retard : une file d'animations restée d'un moment sans rythme ; on repart de maintenant (voir Animate)
                if (busy > CatchUp) { _animEnd = now; _lastHitAt = now; _strikesUntil = now; _foeFree = now; busy = 0f; }
                return Mathf.Max(0f, busy);
            }
        }
        /// <summary>
        /// Au-delà de tant de secondes d'animations en file, l'écran repart de maintenant. 8 s avant le 13 décembre : depuis que les anges
        /// frappent l'un après l'autre, le tour de quatre anges qui frappent toute la table peut en durer une quinzaine, et le rattrapage
        /// le coupait en deux (la suite partait par-dessus).
        /// </summary>
        private const float CatchUp = 20f;
        /// <summary>Tests : cartes d'un autre héros dont l'action a été lancée à l'écran ; suites de coups d'anges lancées.</summary>
        public int DebugAllyActs, DebugAngelActs;
        /// <summary>Tests (lot S) : heure d'écran (Now) de la dernière carte d'un autre héros montrée, et du premier coup d'ange montré
        /// depuis la remise à -1. L'ordre voulu : les cartes des robots d'abord, les anges ensuite.</summary>
        public float DebugLastAllyStart = -1f, DebugFirstAngelStart = -1f;
        public int DebugLastAllyRound = -1, DebugFirstAngelRound = -1; // la manche de chacun (l'essai au rythme ne compare que dans une même manche)
        /// <summary>Tests : heure (non ralentie) où ma dernière carte a fait son action à l'écran.</summary>
        public float DebugMyActAt = -10f;
        /// <summary>Tests : chaque lot reçu par l'écran de combat est écrit dans le journal (taille, cartes jouées, animé ou non).</summary>
        public static bool LogBatches;
        /// <summary>Tests : nombre d'affichages (Render) depuis le début.</summary>
        public static int DebugRenders;

        // Retour de Loïc du 23 décembre : « il y a une genre de latence aussi sur les dommages, ça c'est pas instantané quand ça s'applique,
        // quand on les fait aux anges ou quand on les reçoit ». Une carte de héros mettait 0,67 s à toucher (tout l'élan de sa planche) : elle
        // touche maintenant 0,2 s après le clic (les 3 images d'élan du coup dessiné sur l'ange), et l'Armure, un soin ou un pouvoir à 0,08 s.
        private const float HeroHitLead = 0.2f, HeroDeedLead = 0.08f, HeroHitLeast = 0.04f, MyCardGap = 0.15f;
        /// <summary>L'heure de mon dernier clic sur une carte à jouer, tant que l'hôte n'a pas répondu.</summary>
        private float _myPlayAt = -10f;
        /// <summary>Tests : secondes entre la réponse de l'hôte et le coup de la dernière carte de héros.</summary>
        public float DebugLastHeroLead = -1f;

        private void Animate(IReadOnlyList<EventLine> lines)
        {
            float now = Now;
            // L'écran a pris du retard (beaucoup de lots reçus sans que le temps passe : robots sans rythme, retour sur un siège) :
            // il ne rattrape pas des minutes d'animations en file, il repart de maintenant. Sinon les robots, qui attendent l'écran,
            // ne jouaient plus qu'un geste toutes les 6 s (test au clic complet : « écran occupé 1683 s »).
            if (Mathf.Max(_animEnd, Mathf.Max(_lastHitAt, _strikesUntil)) - now > CatchUp) { _animEnd = now; _lastHitAt = now; _strikesUntil = now; _foeFree = now; }
            // ce qui vient d'un autre attend aussi la fin du moment du dernier ennemi (sa pause comprise)
            float cursor = Mathf.Max(Mathf.Max(now, _lastHitAt - 0.3f), _foeFree);
            float hit = now;
            int lastMonster = -1, lastHero = -1;
            float duelFrom = now; // le début du moment de l'adversaire en cours, en duel
            int li = -1;
            StrikeSeq seq = null;
            float hitDelay = Deck.Vfx.CardFlipbook.HitTime;
            List<EventLine> armorWait = null; // Armure d'un ange qui tombe, ou volée à un héros : la ligne précède le moment de l'ange, elle attend qu'il s'ouvre
            List<EventLine> famWait = null; // coups pris par un familier : ils attendent le coup de l'ange qui les porte (ligne Damaged suivante)
            // Le tour des anges (de « MonsterTurn » à « RoundStarted ») : un ennemi à la fois. Chacun a son moment (il sort du voile, joue
            // son geste), le suivant attend la fin du précédent et une petite pause ; ses armure, force, soins, malédictions aussi.
            bool foeTurn = false, foeTurnSeen = false;
            int slotActor = NoFoeActor;
            string slotGuess = null;
            var foeActed = new HashSet<int>();
            foreach (EventLine l in lines)
            {
                li++;
                float feelAt = now;
                if (l.kind == "RoundStarted" || l.kind == "Victory" || l.kind == "Defeat") foeTurn = false;
                if (l.kind == "CardPlayed" && !IsFoeUnit(l.sourceId)) foeTurn = false;
                if (foeTurn && l.kind != "Damaged" && l.kind != "CardPlayed")
                {
                    int actor = FoeActorOf(l, foeActed, out string guess);
                    bool sameGuess = guess != null && guess == slotGuess;
                    if (actor != NoFoeActor && actor != slotActor && !sameGuess)
                    {
                        float st = FoeSlotStart(now, cursor);
                        bool stunned = l.kind == "Stunned";
                        int kind = l.kind == "Blocked" ? 1 : 2;
                        float until = st + (stunned ? 0.75f : hitDelay + 0.4f); // 13 décembre : « quasiment pas de pause entre les attaques des ennemis »
                        if (actor >= 0)
                        {
                            int a = actor;
                            At(st, () => { Lift(a, until); if (!stunned) { StartAttack(a, Now); Act(a, kind); } });
                        }
                        if (DebugFirstAngelStart < 0f) { DebugFirstAngelStart = st; DebugFirstAngelRound = _v.round; }
                        hit = stunned ? st + 0.3f : st + hitDelay;
                        FlushArmor(ref armorWait, st, hit);
                        DimFoeSlot(st, until);
                        NoteFoeSlot(actor, st, until, false);
                        _foeSlotN++;
                        _foeFree = until + FoePause;
                        cursor = Mathf.Max(cursor, _foeFree);
                        slotActor = actor; slotGuess = guess; lastMonster = actor; lastHero = -1; seq = null;
                        if (actor >= 0) foeActed.Add(actor);
                        DebugFoeOtherActs++;
                    }
                }
                if (foeTurn) feelAt = Mathf.Max(hit, now);
                // la carte qui vole ou use de l'Armure a son moment : ce qui attendait encore tombe avec elle, ou avec la fin du tour des anges
                if (l.kind == "Cursed" || l.kind == "RoundStarted") FlushArmor(ref armorWait, Mathf.Max(hit, now), Mathf.Max(hit, now));
                switch (l.kind)
                {
                    case "ArmorLost":
                        if (foeTurn) { if (armorWait == null) armorWait = new List<EventLine>(); armorWait.Add(l); }
                        else StepAt(l.targetId, 0, -l.amount, Mathf.Max(hit, now));
                        break;
                    case "MonsterTurn":
                        foeTurn = true; foeTurnSeen = true;
                        slotActor = NoFoeActor; slotGuess = null; foeActed.Clear();
                        feelAt = FoeSlotStart(now, cursor); // le souffle du tour des anges, quand le premier prend son moment
                        break;
                    case "RoundStarted":
                        if (foeTurnSeen) feelAt = hit = Mathf.Max(hit, _foeFree - FoePause); // « début du tour » après le dernier ange, pas pendant ses coups
                        break;
                    case "CardPlayed":
                    {
                        // Rythme : 0,45 s entre deux cartes d'un même héros (les actions se chevauchent), un peu plus quand la main change.
                        int src = l.sourceId;
                        // Une carte jouée par un ennemi (le révélé, Melchisédech au combat final) qui frappe : pas d'élan de héros ici. Ses coups
                        // prennent l'élan des anges juste après (Damaged « coup_ange »), un par carte, chacun après l'impact du précédent.
                        // Avant, la carte lançait un premier élan sans coup, puis un second avec, et les impacts de ses trois intentions
                        // tombaient presque ensemble (retour bêta du 9 décembre).
                        if (src >= 0 && _unitsById.TryGetValue(src, out UnitW foeCard) && foeCard.monster && ActKindAt(lines, li) == 0)
                        {
                            seq = null; lastMonster = -1; lastHero = -1; slotActor = NoFoeActor; slotGuess = null; // chaque carte de l'ennemi a son moment
                            DebugFoeCards++;
                            break;
                        }
                        // Ma carte part tout de suite, même si les cartes des autres ou les coups des anges sont encore en train d'être montrés.
                        bool mine = _v != null && src >= 0 && src == _v.myUnitId;
                        bool foeCardHere = src >= 0 && _unitsById.TryGetValue(src, out UnitW byFoe) && byFoe.monster;
                        float start = mine ? Mathf.Max(now, _myCardNext) : foeCardHere ? FoeSlotStart(now, cursor) : Mathf.Max(now, cursor);
                        if (mine) _myCardNext = start + MyCardGap;
                        else if (!foeCardHere) { DebugLastAllyStart = Mathf.Max(DebugLastAllyStart, start); DebugLastAllyRound = _v.round; } // une carte sans coup de Melchisédech n'est pas une carte de robot
                        int ak = ActKindAt(lines, li);
                        // Le coup touche presque au clic (HeroHitLead) : l'action de la carte démarre plus loin dans sa planche. En ligne, le
                        // temps passé à attendre la réponse de l'hôte est déjà compté depuis le clic : il ne s'ajoute pas au geste.
                        float lead = foeCardHere ? hitDelay : ak == 0 ? HeroHitLead : HeroDeedLead;
                        if (mine)
                        {
                            float waited = now - _myPlayAt;
                            if (!foeCardHere && waited > 0f && waited < 2f) lead = Mathf.Max(HeroHitLeast, lead - waited);
                            _myPlayAt = -10f;
                        }
                        float skip = Mathf.Max(0f, hitDelay - lead);
                        bool bless = ak != 0 && BlessesAlly(lines, li, src);
                        At(start, () => { StartAttack(src, Now - skip); Act(src, ak, skip); if (bless) ShowClassVfx(src, true); if (!mine) DebugAllyActs++; else DebugMyActAt = Time.unscaledTime; }); // l'encre de classe ne part plus quand on frappe ; seules les bénédictions du Hibou gardent leurs rayons
                        hit = start + lead;
                        DebugLastHeroLead = lead;
                        // l'Implant se pose sur celui qui le joue : la carte porte elle-même son dessin
                        if (l.hit == "implant" && src >= 0) SpawnHit(l.hit, src, hit - HitImpact / HitFps);
                        cursor = mine ? Mathf.Max(cursor, start + MyCardGap) : start + (src == lastHero ? 0.45f : 0.7f);
                        if (foeCardHere)
                        {
                            // une carte d'ennemi sans coup (armure, pouvoir) : son moment à elle, comme un ange, avant la suivante
                            float until = hit + 0.4f;
                            At(start, () => Lift(src, until));
                            DimFoeSlot(start, until);
                            NoteFoeSlot(src, start, until, false);
                            _foeSlotN++;
                            _foeFree = until + FoePause;
                            cursor = Mathf.Max(cursor, _foeFree);
                            slotActor = src; slotGuess = null; foeActed.Add(src);
                            FlushArmor(ref armorWait, start, hit);
                        }
                        ResetHeroHits(hit);
                        lastHero = src;
                        lastMonster = -1;
                        break;
                    }
                    case "Damaged":
                    {
                        bool fromMonster = l.sourceId >= 0 && (_v.monsters.Any(x => x.id == l.sourceId) || FoeView(l.sourceId) != null || (_unitsById.TryGetValue(l.sourceId, out UnitW striker) && striker.monster));
                        bool onHeroCard = _unitsById.TryGetValue(l.targetId, out UnitW struck) && !struck.monster;
                        if (fromMonster && onHeroCard && !string.IsNullOrEmpty(l.hit))
                        {
                            // La Révélation en duel : un héros en frappe un autre (le révélé chez la table, l'ombre d'un héros loyal chez le
                            // révélé). Ses coups se dessinent comme ceux des héros, avec la planche de sa carte (Hits/touche_<nom>, dans le sens
                            // du coup), plus comme les coups de la Main du Paradis (retour de Loïc du 13 décembre : « pourquoi c'est des attaques
                            // de main sur mon personnage qui est révélé ? il faut les animations des attaques des joueurs »). Chaque carte a son moment.
                            if (l.sourceId != lastMonster)
                            {
                                float st = FoeSlotStart(now, cursor);
                                int src = l.sourceId;
                                hit = st + hitDelay;
                                At(st, () => { StartAttack(src, Now); Act(src, 0); });
                                ResetHeroHits(hit);
                                duelFrom = st;
                                _foeSlotN++;
                                if (DebugFirstAngelStart < 0f) { DebugFirstAngelStart = st; DebugFirstAngelRound = _v.round; }
                                DebugDuelActs++;
                                lastMonster = src; slotActor = src; slotGuess = null; foeActed.Add(src);
                                lastHero = -1; seq = null;
                            }
                            float th = ScheduleHeroHit(l, hit, false);
                            if (famWait != null) FlushFamiliarHits(famWait, l.targetId, th); // le familier recule et porte le chiffre à l'impact
                            Pop(l.targetId, l.amount > 0 ? "-" + l.amount : "0", l.amount > 0 ? UiKit.Red : UiKit.Blue, null, th, true, l.amount, true, l.blocked);
                            if (l.amount > 0 && struck.hero) { int hid = l.targetId; At(th, () => WoundVfx(hid)); }
                            float until = th + _lastHitTail; // la fin de la planche (celle du révélé dure plus longtemps)
                            Lift(l.sourceId, until);
                            DimFoeSlot(duelFrom, until);
                            NoteDuelSlot(l.sourceId, duelFrom, until);
                            _foeFree = Mathf.Max(_foeFree, until + FoePause);
                            cursor = Mathf.Max(cursor, _foeFree);
                            DebugDuelHits++;
                            DebugDuelLastHit = l.hit;
                            DebugDuelHitAt = th;
                            feelAt = th;
                            break;
                        }
                        if (fromMonster && l.vfx == "coup_ange" && onHeroCard)
                        {
                            // Les coups du Paradis : élan, coup dessiné sur la carte du héros, impact.
                            if (seq == null || seq.src != l.sourceId || l.sourceId != lastMonster)
                            {
                                // un ange à la fois : il attend la fin du moment du précédent (et la pause)
                                float st = FoeSlotStart(now, cursor);
                                seq = BeginStrikes(lines, li, st);
                                seq.slot = ++_foeSlotN;
                                if (DebugFirstAngelStart < 0f) { DebugFirstAngelStart = st; DebugFirstAngelRound = _v.round; }
                                StrikeElanAt(seq);
                                NoteFoeSlot(seq.src, seq.start, seq.end, true);
                                _foeFree = seq.end + FoePause;
                                cursor = Mathf.Max(cursor, _foeFree);
                                DebugAngelActs++;
                                lastMonster = l.sourceId;
                                slotActor = l.sourceId; slotGuess = null; foeActed.Add(l.sourceId);
                                lastHero = -1;
                            }
                            hit = ScheduleStrike(seq, l);
                            FlushArmor(ref armorWait, seq.start, hit);
                            bool saved = famWait != null && famWait.Any(w => w.vfx == "mouton" && w.targetId == l.targetId);   // le chiffre est pour le mouton : pas de « 0 » sur le héros
                            if (famWait != null) FlushFamiliarHits(famWait, l.targetId, hit); // le familier recule et porte le chiffre à l'impact
                            if (!saved) Pop(l.targetId, l.amount > 0 ? "-" + l.amount : "0", l.amount > 0 ? UiKit.Red : UiKit.Blue, null, hit, true, l.amount, true, l.blocked);
                            if (l.amount > 0 && struck.hero) { int hid = l.targetId; At(hit, () => WoundVfx(hid)); } // blessé : griffures, flaque, encre qui ronge (une à la fois)
                            feelAt = hit;
                            break;
                        }
                        if (!fromMonster && !string.IsNullOrEmpty(l.hit) && _unitsById.TryGetValue(l.targetId, out UnitW angel) && angel.monster)
                        {
                            // Les coups des héros : planche sur la carte de l'ange, impact, nombre × 1,5.
                            float th = ScheduleHeroHit(l, hit, false);
                            if (l.hit == "chaise") _hitBase += ChairGap;   // l'une après l'autre, pas toutes d'un coup
                            Pop(l.targetId, l.amount > 0 ? "-" + l.amount : "0", UiKit.Red, null, th, true, l.amount, true, l.blocked);
                            feelAt = th;
                            break;
                        }
                        if (fromMonster && l.sourceId != lastMonster)
                        {
                            // un coup d'ennemi sans planche dessinée : il a aussi son moment, après le précédent
                            float start = FoeSlotStart(now, cursor);
                            int src = l.sourceId;
                            if (DebugFirstAngelStart < 0f) { DebugFirstAngelStart = start; DebugFirstAngelRound = _v.round; }
                            hit = start + hitDelay;
                            FlushArmor(ref armorWait, start, hit);
                            float until = hit + 0.35f;
                            At(start, () => { Lift(src, until); StartAttack(src, Now); Act(src, 0); });
                            DimFoeSlot(start, until);
                            NoteFoeSlot(src, start, until, false);
                            _foeSlotN++;
                            _foeFree = until + FoePause;
                            cursor = Mathf.Max(cursor, _foeFree);
                            DebugAngelActs++;
                            lastMonster = l.sourceId;
                            slotActor = src; slotGuess = null; foeActed.Add(src);
                            lastHero = -1;
                        }
                        Pop(l.targetId, l.amount > 0 ? "-" + l.amount : "0", UiKit.Red, null, hit, true, l.amount, false, l.blocked);
                        if (l.amount > 0 && _unitsById.TryGetValue(l.targetId, out UnitW hurt) && hurt.hero) { int hid = l.targetId; At(hit, () => WoundVfx(hid)); } // blessé : griffures, flaque, encre qui ronge (une à la fois)
                        feelAt = hit;
                        break;
                    }
                    case "Blocked":
                        if (l.amount > 0) { Pop(l.targetId, "+" + l.amount, UiKit.Blue, "picto_bouclier", Mathf.Max(hit, now), false); StepAt(l.targetId, 0, l.amount, Mathf.Max(hit, now)); }
                        feelAt = hit;
                        break;
                    case "Healed":
                        {
                            // l'Œil qui réveille s'ouvre sur l'ange, puis ses PV remontent
                            float ht = l.vfx == "oeil_reveil" ? EyeOpens(l, Mathf.Max(hit, now)) : Mathf.Max(hit, now);
                            // le « +14 » sort quand l'œil d'or s'est refermé (capture du PC, 13 décembre : il passait sur l'œil)
                            if (l.amount > 0)
                            {
                                float seen = l.vfx == "oeil_reveil" ? ht + EyeCloseAfter : ht;
                                Pop(l.targetId, "+" + l.amount, UiKit.Green, "picto_coeur", seen, false);
                                StepAt(l.targetId, l.amount, 0, seen);
                            }
                            feelAt = l.vfx == "oeil_reveil" ? ht : hit;
                        }
                        break;
                    case "Voice":
                        if (l.vfx == "chaises") { feelAt = hit = ChairsCome(lines, l.text, now); break; }   // les chaises de la télé (CombatScreen.LiveGames12.cs)
                        if (l.vfx == "tricycle") { TricycleRolls(lines, l.text, now); break; }   // la table arrive sans bruit (CombatScreen.LiveGames13.cs)
                        if (l.vfx == "moutons") { FlockComes(lines, l.text, now); break; }   // les moutons de M (CombatScreen.LiveGames16.cs)
                        if (IsMurmur(l)) { StepAt(l.targetId, 0, l.amount, Mathf.Max(hit, now)); feelAt = Mathf.Max(hit, now); break; }
                        if (l.vfx == "oeil_reveil") feelAt = EyeOpens(l, Mathf.Max(hit, now)); // Melchisédech ouvre l'Œil qui réveille, personne n'est blessé
                        break;
                    case "Marked":
                        if (!string.IsNullOrEmpty(l.hit) && _unitsById.TryGetValue(l.targetId, out UnitW marked) && marked.monster) { float tm = ScheduleHeroHit(l, hit, true); Pop(l.targetId, "", UiKit.Ink, "picto_oeil", tm, false); feelAt = tm; break; }
                        Pop(l.targetId, "", UiKit.Ink, "picto_oeil", Mathf.Max(hit, now), false);
                        feelAt = hit;
                        break;
                    case "Buffed":
                        if (l.vfx == "mouton") { if (famWait == null) famWait = new List<EventLine>(); famWait.Add(l); break; }   // un mouton prend le coup : il attend celui de l'ange, juste après
                        if (IsFamiliarFx(l))
                        {
                            // le familier encaisse ou tombe : ces lignes précèdent le coup de l'ange (Damaged « coup_ange ») ; elles partent avec lui
                            if (l.vfx == "familier_encaisse" || l.vfx == "familier_tombe") { if (famWait == null) famWait = new List<EventLine>(); famWait.Add(l); break; }
                            feelAt = FamiliarFx(l, Mathf.Max(hit, now));
                            // il mord : les coups « crocs » sur les anges (lignes suivantes) tombent quand ses crocs claquent
                            if (l.vfx == "familier_mord") { hit = feelAt; ResetHeroHits(hit); cursor = Mathf.Max(cursor, hit + 0.3f); }
                            break;
                        }
                        if (HandFx(l, Mathf.Max(hit, now))) { feelAt = Mathf.Max(hit, now); break; }
                        if (l.vfx == "cuirasse") { feelAt = CuirasseArrives(l, Mathf.Max(hit, now)); break; }   // la Forge maximale : « La Cuirasse » arrive dans la main du Crapaud
                        if (l.vfx == "fiole" || l.vfx == "fiole_louche")
                        {
                            feelAt = AnimateFiole(l, Mathf.Max(hit, now));
                            // lancée sur un ange : ses dégâts (lignes suivantes) tombent quand elle se brise, pas au lancer
                            if (_unitsById.TryGetValue(l.targetId, out UnitW splashed) && splashed.monster) { hit = feelAt; ResetHeroHits(hit); }
                            break;
                        }
                        if (l.vfx == "fez" || l.vfx == "sceau")
                        {
                            if (l.vfx == "fez") Pop(l.targetId, "", UiKit.Ochre, "fez", Mathf.Max(hit, now), false);
                            string note = l.text;
                            At(Mathf.Max(hit, now), () => ShowFezNote(note));
                        }
                        break;
                    case "Weakened": case "Cursed": case "Stunned":
                        if (l.vfx == "atout_piege") { TrapNotice(l.text, Mathf.Max(hit, now)); feelAt = Mathf.Max(hit, now); break; }
                        if (IsArmorTheft(l)) StepAt(l.sourceId, 0, l.amount, Mathf.Max(hit, now));
                        if (l.vfx == "mauvais_oeil" && l.kind == "Cursed") { feelAt = EyeOpens(l, Mathf.Max(hit, now)); break; } // l'Œil qui frappe s'ouvre sur le héros
                        // une carte qui ne fait qu'affaiblir (le Rayon tracteur de L'Enlèvement) : son coup se dessine comme les autres
                        if (!string.IsNullOrEmpty(l.hit) && _unitsById.TryGetValue(l.targetId, out UnitW pulled) && pulled.monster) { feelAt = ScheduleHeroHit(l, hit, true); break; }
                        if (HandFx(l, Mathf.Max(hit, now))) feelAt = Mathf.Max(hit, now);
                        break;
                    case "Probed":
                        // la Sonde de L'Enlèvement : pas de dégâts, mais la sonde se voit (retour des bêta-testeurs de la bêta 9 : « les cartes aliens n'ont pas d'animations »)
                        if (!string.IsNullOrEmpty(l.hit) && _unitsById.ContainsKey(l.targetId)) SpawnHit(l.hit, l.targetId, hit - HitImpact / HitFps);
                        feelAt = hit;
                        break;
                    case "FoeDied":
                        NoteDeathHit(l, hit);
                        CheerAt(hit + 0.35f); // les héros debout sautent de joie (CombatScreen.Emanata.cs)
                        feelAt = hit;
                        break;
                    case "GrandArcane":
                        feelAt = AssaultFx(l, Mathf.Max(hit, now));
                        break;
                    case "Downed":
                        HeroFallAt(l.targetId, hit); // la carte du héros bascule à l'heure du coup
                        feelAt = hit;
                        break;
                    case "Revived":
                        if (l.vfx == "neuf_vies")
                        {
                            // les cartes sont des chats : 0 PV à l'impact, un tour en l'air, et ses 9 PV quand il retombe sur ses pattes (CombatScreen.Cats.cs)
                            int cat = l.targetId; float jump = Mathf.Max(hit, now) + 0.16f, ground = jump + CatSpinLife;
                            At(jump, () => CatLands(cat));
                            StepAt(cat, l.amount, 0, ground);
                            Pop(cat, "+" + l.amount, UiKit.Green, "picto_coeur", ground, false);
                            feelAt = ground;
                        }
                        break;
                    case "ressenti": case "MarksConsumed":
                        feelAt = hit;
                        break;
                }
                // Un seul appel par ligne : son, secousse, arrêt sur image, mots, compteur, calés sur le coup à l'écran.
                if (Application.isPlaying) Feel.OnLine(l, TryUnitRect, Mathf.Max(0f, feelAt - now));
            }
            if (famWait != null && famWait.Count > 0) FlushFamiliarHits(famWait, -1, Mathf.Max(hit, now));
            FlushArmor(ref armorWait, Mathf.Max(hit, now), Mathf.Max(hit, now));
            _lastHitAt = Mathf.Max(_lastHitAt, hit);
            _animEnd = Mathf.Max(_animEnd, Mathf.Max(cursor, hit));
        }

        /// <summary>Les cartes qui vont recevoir un coup dans le lot qui arrive (rempli juste avant SyncUnits, vidé après Animate).</summary>
        private readonly HashSet<int> _holdHp = new HashSet<int>();
        /// <summary>Tests : un coup a fait descendre le chiffre des PV d'une carte à l'impact (cible, avant, après).</summary>
        public string DebugLastHpStep = "";

        /// <summary>
        /// Un pas de la vie ou de l'Armure d'une carte (un coup qui touche, un soin, une Armure qui arrive ou qui tombe) : le chiffre des PV,
        /// la barre et l'écu bougent de ce pas, tout de suite. Avant le 23 décembre, l'Armure attendait le dernier coup en route et partait
        /// d'un bloc, et celle des anges changeait au début de leur tour, avant leur geste. Quand plus rien n'est en route, PV et Armure
        /// prennent leur vraie valeur (un changement sans ligne se rattrape là).
        /// </summary>
        private void LandHit(UnitW uw, int hp, int block)
        {
            int before = uw.shownHp, blockBefore = uw.shownBlock;
            // le dernier coup du combat arrive avec l'écran suivant : plus de vraie valeur à attendre, le pas compte quand même
            bool live = uw.deferredHp >= 0 || Now < _finaleUntil;
            if (live && uw.shownHp >= 0 && hp != 0)
            {
                int floor = uw.deferredHp >= 0 && uw.pendingHeals == 0 ? Mathf.Min(uw.deferredHp, uw.shownHp) : 0;
                uw.shownHp = Mathf.Clamp(uw.shownHp + hp, floor, uw.maxHp);
            }
            if (live && uw.shownBlock >= 0 && block != 0) uw.shownBlock = Mathf.Max(0, uw.shownBlock + block);
            if (!uw.Waiting)
            {
                if (uw.deferredHp >= 0) { uw.shownHp = uw.deferredHp; uw.deferredHp = -1; }
                if (uw.deferredBlock >= 0) { uw.shownBlock = uw.deferredBlock; uw.deferredBlock = -1; }
            }
            if (uw.shownHp >= 0) uw.target = Mathf.Clamp01(uw.shownHp / (float)Mathf.Max(1, uw.maxHp));
            if (uw.hpT != null && uw.shownHp >= 0) uw.hpT.text = uw.shownHp + " / " + uw.maxHp;
            if (blockBefore != uw.shownBlock) { uw.blockAt = Now; DebugLastBlockStep = uw.id + " : " + blockBefore + " → " + uw.shownBlock; DebugBlockSteps++; }
            ShowBlock(uw);
            // un coup encore en route quand le combat (ou la partie) a changé n'écrit plus la vie du haut : sa carte n'est plus à la table
            bool seated = _v != null && _v.phase == "Combat" && _unitsById.TryGetValue(uw.id, out UnitW reg) && reg == uw;
            if (seated && (uw.mine || uw.id == _topBossUnit) && !OverScreen && _hpTopT != null && uw.shownHp >= 0) { _hpTopT.text = uw.shownHp + "/" + uw.maxHp; DebugTopHp = uw.shownHp; }
            // la colonne des autres suit aussi (dans le duel de la Révélation, leur carte est en face : une ombre, ou le révélé)
            if (!uw.mine && before != uw.shownHp && _v != null) DrawOthers(_v);
            if (before != uw.shownHp) DebugLastHpStep = uw.id + " : " + before + " → " + uw.shownHp;
        }

        /// <summary>Tests : le dernier pas de l'Armure d'une carte (cible, avant, après), et combien il y en a eu.</summary>
        public string DebugLastBlockStep = "";
        public int DebugBlockSteps;

        /// <summary>Un pas sans coup, programmé à l'heure « at » : soin (hp), Armure gagnée ou perdue (block).</summary>
        private void StepAt(int unitId, int hp, int block, float at)
        {
            if (!_unitsById.TryGetValue(unitId, out UnitW uw) || (hp == 0 && block == 0)) return;
            uw.pendingSteps++;
            if (hp > 0) uw.pendingHeals++;
            At(at, () =>
            {
                uw.pendingSteps = Mathf.Max(0, uw.pendingSteps - 1);
                if (hp > 0) uw.pendingHeals = Mathf.Max(0, uw.pendingHeals - 1);
                LandHit(uw, hp, block);
            });
        }

        /// <summary>Melchisédech fait les poches d'un héros (carte du Rat) : la ligne porte l'Armure qui passe de son côté.</summary>
        private static bool IsArmorTheft(EventLine l) => l.kind == "Cursed" && l.vfx == "vol_armure" && l.sourceId >= 0 && l.targetId >= 0 && l.amount > 0;

        /// <summary>La Voix « Murmure » du possédé : elle donne de l'Armure à un ange, et sa ligne le dit.</summary>
        private static bool IsMurmur(EventLine l) => l.kind == "Voice" && l.vfx == "voix_murmure" && l.targetId >= 0;

        /// <summary>Le moment d'un ange s'ouvre : son Armure d'avant tombe quand il commence (open), celle qu'il prend à un héros quand son geste porte (hit).</summary>
        private void FlushArmor(ref List<EventLine> wait, float open, float hit)
        {
            if (wait == null) return;
            foreach (EventLine w in wait) StepAt(w.targetId, 0, -w.amount, w.vfx == "vol_armure" ? hit : open);
            wait = null;
        }

        /// <summary>Un ange abattu qui quitte la scène : sa vie et son Armure finissent à zéro avec le dernier coup en route.</summary>
        private void EmptyAtLastHit(UnitW uw)
        {
            uw.deferredHp = 0; uw.deferredBlock = 0;
            if (!uw.Waiting) LandHit(uw, 0, 0);
        }

        /// <summary>Tests : nombre de fois où le filet a dû remettre d'accord la vie du haut, ou la colonne des autres, avec la carte.</summary>
        public int DebugTopResync, DebugOthersResync;

        /// <summary>
        /// Filet, à chaque image : la vie écrite en haut à gauche (la mienne dans la barre, celle des autres dans leur colonne) est celle
        /// qu'on lit sous la carte du héros, au chiffre près. Retours de Loïc des 18 et 19 décembre : « la vie n'était pas synchronisée
        /// dans les combats entre ce qui est marqué en haut à gauche et la vie qu'on voit sur son personnage ou ceux des autres ».
        /// </summary>
        private void SyncLifeElsewhere(UnitW uw)
        {
            if (uw.id == _topBossUnit && uw.shownHp >= 0 && _hpTopT != null && _v != null && _v.phase == "Combat" && !OverScreen)
            {
                string boss = uw.shownHp + "/" + uw.maxHp;
                if (_hpTopT.text != boss) { _hpTopT.text = boss; DebugTopHp = uw.shownHp; DebugTopResync++; }
                return;
            }
            if (!uw.hero || uw.shownHp < 0 || uw.player < 0 || _v == null || _v.phase != "Combat" || !_v.hasFlow || _v.flow == null || OverScreen) return;
            if (uw.mine)
            {
                if (_hpTopT == null || _v.flow.combat == null || _v.flow.combat.myHero != uw.id) return;
                string top = uw.shownHp + "/" + uw.maxHp;
                if (_hpTopT.text != top)
                {
                    if (DebugTopResync < 12) Debug.Log("[VIE] rattrapage de la barre du haut : elle disait « " + _hpTopT.text + " », la carte dit " + top + " (héros " + uw.id + ", vraie vie en attente " + uw.deferredHp + ", coups en route " + uw.pendingHits + ", image " + Time.frameCount + ")");
                    _hpTopT.text = top; DebugTopHp = uw.shownHp; DebugTopResync++;
                }
                return;
            }
            if (!_otherLife.TryGetValue(uw.player, out OtherLife row) || row.label == null) return;
            if (row.hp == uw.shownHp && row.max == uw.maxHp) return;
            if (DebugOthersResync < 12) Debug.Log("[VIE] rattrapage de la colonne des autres : siège " + uw.player + ", elle disait " + row.hp + "/" + row.max + ", la carte dit " + uw.shownHp + "/" + uw.maxHp + " (vraie vie en attente " + uw.deferredHp + ", coups en route " + uw.pendingHits + ", image " + Time.frameCount + ")");
            row.hp = uw.shownHp; row.max = uw.maxHp;
            row.label.text = row.hp + "/" + row.max;
            if (row.fill != null) row.fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(row.hp / (float)Mathf.Max(1, row.max)), 1f);
            DebugOthersResync++;
        }

        /// <summary>Tests : la vie écrite dans la colonne des autres pour ce siège (« 31/70 »), vide s'il n'a pas de ligne.</summary>
        public string DebugOtherLife(int player) => _otherLife.TryGetValue(player, out OtherLife row) && row.label != null ? row.label.text : "";

        private sealed class OtherLife { public TextMeshProUGUI label; public Image fill; public int hp, max; }
        /// <summary>Les lignes de vie de la colonne des autres joueurs, par siège (refaites à chaque dessin de la colonne).</summary>
        private readonly Dictionary<int, OtherLife> _otherLife = new Dictionary<int, OtherLife>();

        private static void ShowBlock(UnitW uw)
        {
            if (uw.blockRt == null) return;
            uw.blockRt.gameObject.SetActive(uw.shownBlock > 0);
            uw.blockT.text = Mathf.Max(0, uw.shownBlock).ToString();
        }

        /// <summary>Après Animate : une carte retenue sans aucun coup en route (ligne sans impact dessiné) prend tout de suite sa vraie valeur.</summary>
        private void ReleaseHeld()
        {
            foreach (int id in _holdHp)
            {
                if (!_unitsById.TryGetValue(id, out UnitW uw) || uw.Waiting) continue;
                LandHit(uw, 0, 0);
            }
            _holdHp.Clear();
        }

        /// <summary>Tests : la vie montrée d'une carte, la vraie vie qui attend les impacts (-1 : aucune), les coups encore en route.</summary>
        public (int shown, int deferred, int pending) DebugHpState(int unitId)
            => _unitsById.TryGetValue(unitId, out UnitW uw) ? (uw.shownHp, uw.deferredHp, uw.pendingHits + uw.pendingSteps) : (-1, -1, 0);

        /// <summary>La vie montrée d'une carte de héros (colonne des autres) : celle d'avant les coups encore en route.</summary>
        /// <summary>Pour le test : la vie écrite sur la carte de cette unité en ce moment.</summary>
        public int DebugShownHp(int unitId, int hp) => ShownHpOf(unitId, hp);

        private int ShownHpOf(int unitId, int hp)
            => _unitsById.TryGetValue(unitId, out UnitW uw) && uw.shownHp >= 0 && (uw.deferredHp >= 0 || _holdHp.Contains(unitId)) ? uw.shownHp : hp;

        /// <summary>Un nombre encore en l'air : de combien il est monté pour laisser la place aux suivants.</summary>
        private sealed class PopLift { public int target; public float t0, top, lift, seen, small = 1f, shownSmall = 1f; }
        private readonly List<PopLift> _popLifts = new List<PopLift>();
        private const float PopLife = 1.0f, PopLiftMax = 200f;

        /// <summary>Un nombre arrive sur une cible : ceux qui y flottent encore montent d'un cran et rapetissent, pour que le dernier coup
        /// se lise au point d'impact (24 décembre : « −31 » se posait sur un autre nombre quand la table frappait ensemble).</summary>
        private PopLift LiftPops(int target, float y, float height)
        {
            _popLifts.RemoveAll(p => Now - p.t0 > PopLife || Now < p.t0);
            foreach (PopLift p in _popLifts)
            {
                if (p.target != target) continue;
                p.lift = Mathf.Min(p.lift + height * 0.75f, Mathf.Min(PopLiftMax, Mathf.Max(0f, p.top - 130f))); // jamais sous la barre du haut
                p.small = Mathf.Max(0.55f, p.small * 0.8f);
            }
            var fresh = new PopLift { target = target, t0 = Now, top = y };
            _popLifts.Add(fresh);
            return fresh;
        }

        /// <summary>Chiffre qui éclate à l'encre sur la cible ; les dégâts font trembler la carte et la barre de vie.</summary>
        private void Pop(int targetId, string text, Color color, string picto, float at, bool damage, int amount = 0, bool punch = false, int blocked = 0)
        {
            if (!_unitsById.TryGetValue(targetId, out UnitW uw)) return;
            if (damage) uw.pendingHits++;
            At(at, () =>
            {
                if (damage)
                {
                    uw.pendingHits = Mathf.Max(0, uw.pendingHits - 1);
                    uw.liftUntil = Now + 1.3f; // la cible sort du voile pour encaisser
                    LandHit(uw, -amount, -blocked);
                    HitEmote(uw, amount); // cri, sueur, étincelles, spirale (CombatScreen.Emanata.cs)
                    uw.recoilStart = Now;
                    uw.shakeStart = Now;
                }
                if (uw.root == null) return;
                RectTransform rt = UiKit.Rect("Éclat " + text, _fx);
                Vector2 c = uw.center + new Vector2(0f, -uw.h * 0.12f);
                Place(rt, c.x, c.y, 10, 10);
                var splat = new List<RectTransform>();
                if (damage)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        Image d = Img(rt, "visee_point", "Goutte");
                        if (d.sprite == null) d.color = UiKit.Red;
                        splat.Add(d.rectTransform);
                    }
                }
                if (picto != null)
                {
                    Image p = Img(rt, picto, "Picto");
                    Local(p.rectTransform, text.Length > 0 ? -42f : 0f, 0f, 58f, 58f);
                }
                TextMeshProUGUI t = null;
                if (text.Length > 0)
                {
                    // La taille dit le poids du coup : petit sous 8, normal, gros dès 16, géant dès 30.
                    float big = !damage ? 54f : amount < 8 ? 56f : amount < 16 ? 78f : amount < 30 ? 104f : 140f;
                    t = Txt(rt, text, big, InkHalo.Bright(color), true);
                    Local(t.rectTransform, picto != null ? 26f : 0f, 0f, 120f + big * 2.6f, big * 1.4f);
                    InkHalo.Add(t, Mathf.Clamp(big * 0.055f, 3f, 7f), UiKit.Ink);
                }
                float seed = UnityEngine.Random.value * 10f;
                PopLift up = LiftPops(targetId, c.y, t != null ? t.fontSize : 58f);
                var fx = new Fx { rt = rt, t0 = Now, life = PopLife };
                // Coup d'ange : le nombre jaillit tout de suite à × 1,5 à l'image d'impact, puis revient.
                float[] pop = punch ? new[] { 1.5f, 1.5f, 1.28f, 1.1f, 1.02f, 1f } : new[] { 0.4f, 1.45f, 1.2f, 1.05f, 1f };
                if (punch) DebugPunchSeen = true;
                fx.tick = (f, k) =>
                {
                    float st = Step(Now - f.t0);
                    int frame = Mathf.FloorToInt(st * 12f);
                    float sc = frame < pop.Length ? pop[frame] : 1f;
                    up.seen = Mathf.Lerp(up.seen, up.lift, 0.35f); up.shownSmall = Mathf.Lerp(up.shownSmall, up.small, 0.35f);
                    sc *= up.shownSmall;
                    f.rt.localScale = new Vector3(sc, sc, 1f);
                    f.rt.anchoredPosition = new Vector2(c.x + Mathf.Sin(seed + frame) * 2f, -(c.y - st * 46f - up.seen));
                    float alpha = 1f - Mathf.Clamp01((st - 0.7f) / 0.3f);
                    if (t != null) t.alpha = alpha;
                    for (int i = 0; i < splat.Count; i++)
                    {
                        float a = seed + i * 0.785f;
                        float dist = 30f + 70f * Ease(st / 0.4f) + (i % 3) * 10f;
                        float size = Mathf.Lerp(26f, 8f, st) * (1f + (i % 2) * 0.4f);
                        Local(splat[i], Mathf.Cos(a) * dist, Mathf.Sin(a) * dist * 0.8f, size, size);
                        splat[i].GetComponent<Image>().color = new Color(1, 1, 1, alpha);
                    }
                };
                _fxList.Add(fx);
            });
        }

        /// <summary>L'effet d'encre de la classe du héros (shader PowerVfx) : la tache derrière la rangée, le trait par-dessus.</summary>
        private void ShowClassVfx(int heroId, bool blessing)
        {
            if (_art == null || _art.vfx == null || !_unitsById.TryGetValue(heroId, out UnitW uw) || !uw.hero) return;
            _art.HeroCard(uw.vfxClass, out int kind);
            if (kind < 0) return;
            if (kind > 3) kind = 0; // le Poisson et le Chien n'ont pas encore leur encre : blessés, ils reçoivent les griffures
            if (kind == 2 && !blessing) kind = 0; // le Hibou blessé reçoit les griffures ; ses rayons dorés restent pour ses bénédictions
            if (blessing && kind != 2) return;
            const float extent = 1.5f;
            float side = uw.w / 0.4f * 0.5f * extent;
            float seed = UnityEngine.Random.value * 10f;
            Material Make(float layer)
            {
                var m = new Material(_art.vfx);
                m.SetFloat("_Effect", kind); m.SetFloat("_Layer", layer); m.SetFloat("_Extent", extent); m.SetFloat("_Seed", seed); m.SetFloat("_T", GreyboxUI.VfxLead);
                return m;
            }
            RectTransform back = UiKit.Rect("Encre " + uw.vfxClass, _focusLayer);
            back.SetAsFirstSibling();
            Place(back, uw.center.x, uw.center.y, side, side);
            var bi = back.gameObject.AddComponent<RawImage>(); bi.raycastTarget = false; bi.material = Make(0f);
            RectTransform front = UiKit.Rect("Trait " + uw.vfxClass, _fx);
            Place(front, uw.center.x, uw.center.y, side, side);
            var fi = front.gameObject.AddComponent<RawImage>(); fi.raycastTarget = false; fi.material = Make(1f);
            var fx = new Fx { rt = front, rt2 = back, mat = fi.material, mat2 = bi.material, t0 = Now, life = 3.6f - GreyboxUI.VfxLead };
            fx.tick = (f, k) =>
            {
                float t = GreyboxUI.VfxLead + (Now - f.t0);
                f.mat.SetFloat("_T", t);
                f.mat2.SetFloat("_T", t);
                // L'effet suit la carte mise en vedette (elle grossit et vient au premier plan).
                Place(f.rt, uw.shownCenter.x, uw.shownCenter.y, side * uw.shownScale, side * uw.shownScale);
                Place(f.rt2, uw.shownCenter.x, uw.shownCenter.y, side * uw.shownScale, side * uw.shownScale);
            };
            _fxList.Add(fx);
        }

        // ------------------------------------------------------------------ boucle

        private void Update() => Tick();

        /// <summary>Avance tout l'écran d'un pas (appelée chaque image ; appelable hors Play pour les captures).</summary>
        public void Tick()
        {
            if (_stage == null) return;
            if (_colOnly) { FitStage(); if (Application.isPlaying) EscapeKey(); TickCollection(Now); TickTips(Now); return; }
            TickCollection(Now);
            Narrator.Covered = _popupOpen || _colOpen || Juice.Held; // sous l'entracte aussi, la phrase du début du combat attend
            // Un coup du combat programmé pour plus tard (Juice.After) qui tombe quand l'écran montre la carte, un vote, ou la scène du pas :
            // ni secousse ni éclair (ils blanchissaient tout l'écran une fraction de seconde).
            {
                // Seule la scène du combat reçoit les coups : ni la feuille de Victoire, ni le Tri, ni la fin de partie (un « GROS COUP » en
                // retard tombait sur l'écran du Tri, capture du 9 décembre). Le dernier coup, qui se joue après la fin du combat, en reçoit.
                bool shown = _v != null && ((_v.phase == "Combat" && !_v.over) || Now < _finaleUntil);
                Juice.OffScreen = !shown || _stepLayer != null || Now < _finaleCalmUntil || DebugBoardOpen; // le tableau d'enquête couvre l'écran : rien ne tremble dessous ; // feuille posée après le dernier coup : plus de secousse ni d'éclair dessus
            }
            if (NoticeOpen) Juice.TakeBand(); // une page à lire couvre tout : ni tampon (« ENCHAÎNEMENT ×5 ») ni bilan de tour sur son titre
            TickFinale();
            FitStage(); // après le réglage de Juice.OffScreen : la secousse d'un combat fini ne passe plus une image de trop
            TickCats();
            if (!Application.isPlaying) Juice.Tick();
            float now = Now;
            float dt = Application.isPlaying ? Mathf.Min(Time.unscaledDeltaTime, 0.1f) : 1f;
            if (Application.isPlaying) EscapeKey();
            if (Application.isPlaying) TickTopIcons();
            if (Application.isPlaying) HandleInput();

            for (int i = 0; i < _timeline.Count; i++)
                if (_timeline[i].at <= now) { Timed t = _timeline[i]; _timeline.RemoveAt(i--); t.act(); }

            float st = Step(now);
            foreach (UnitW uw in _unitsById.Values) TickUnit(uw, now, st, dt);
            TickStrikes(dt); // plus de gros plan ; le voile ne sert qu'à l'élan des anges
            for (int i = 0; i < _dying.Count; i++)
            {
                UnitW uw = _dying[i];
                int dr = TickDeath(uw, now, st, dt);
                if (dr > 0) { DestroyNow(uw.root.gameObject); _dying.RemoveAt(i--); continue; }
                if (dr == 0) continue;
                float k = (now - uw.dyingStart) / 0.9f;
                if (k >= 1f) { DestroyNow(uw.root.gameObject); _dying.RemoveAt(i--); continue; }
                if (k < 0f) { TickUnit(uw, now, st, dt); continue; }
                if (uw.mat != null) uw.mat.SetFloat("_Eat", Step(k * 0.9f) / 0.9f);
                if (uw.bubble != null) uw.bubble.gameObject.SetActive(false);
                float fade = 1f - Mathf.Clamp01((k - 0.6f) / 0.4f);
                foreach (Graphic g in uw.root.GetComponentsInChildren<Graphic>()) if (g != uw.card) g.canvasRenderer.SetAlpha(fade);
            }

            TickHand(now, st, dt);
            for (int i = 0; i < _leaving.Count; i++)
            {
                CardW c = _leaving[i];
                if (!TickLeaving(c, now)) continue;
                // Vol fini. Si l'hôte n'a pas encore répondu (la carte est toujours la mienne), on la cache sans la détruire : elle peut revenir.
                bool waiting = c.state == 2 && c.root != null && _cards.TryGetValue(c.data.instanceId, out CardW mine) && mine == c;
                if (waiting) { c.parked = true; c.root.gameObject.SetActive(false); }
                else if (c.root != null) DestroyNow(c.root.gameObject);
                _leaving.RemoveAt(i--);
            }
            for (int i = 0; i < _fxList.Count; i++)
            {
                Fx f = _fxList[i];
                if (f.rt == null || now - f.t0 > f.life)
                {
                    if (f.rt != null) DestroyNow(f.rt.gameObject);
                    if (f.rt2 != null) DestroyNow(f.rt2.gameObject);
                    DestroyAsset(f.mat);
                    DestroyAsset(f.mat2);
                    _fxList.RemoveAt(i--);
                    continue;
                }
                f.tick(f, now - f.t0);
            }
            UpdateAim(now);
            TickAimText();
            TickHud(now, st);
            TickPhase(now, st);
            TickFlow(now, st);
            TickLight(now, dt); // ombre et lumière du combat : rayons du Paradis et bougie (CombatScreen.Light.cs)
            TickEmanata(now); // petites réactions des cartes : sueur sous 25 %, « Z » quand mon tour traîne
            TickWound(now, dt); // l'encre de la blessure : la page boit l'encre quand ma vie baisse (CombatScreen.Wound.cs)
            TickTips(now);
            Juice.ChainsUnder(LiftedArea(), _tipArea); // ce qu'on lit passe devant les compteurs du tour
            TickInkOpen(now); // au-dessus des bulles, le temps de s'ouvrir
            TickIncoming(); // les coups attendus suivent ma carte (CombatScreen.Incoming.cs)
            TickKeyHint(); // « touche 3 » au-dessus de la carte survolée (CombatScreen.KeyHint.cs)
            TickTurnBanner();
            TickBonds(now);
            if (Application.isPlaying) TickGuide(now);
            if (!_colOnly) Juice.HideUnderWindow(_popupOpen || _colOpen); // l'écran de la Collection seule (menu) ne touche pas au combat
            TickFioles();
        }

        /// <summary>Plafond de taille d'une carte de la scène pendant une action (plus de gros plan).</summary>
        public const float ActMaxScale = 1.08f;

        /// <summary>La carte qui joue lance son action sur place : 0 attaque (petit pas vers la cible), 1 parade (tassement), 2 pouvoir (soulèvement et halo).</summary>
        private void Act(int unitId, int kind, float skip = 0f)
        {
            if (!_unitsById.TryGetValue(unitId, out UnitW uw)) return;
            uw.actStart = kind == 0 ? Now - skip : Now; uw.actKind = kind; // le pas en avant tombe sur le coup ; parade et pouvoir se jouent en entier
        }

        /// <summary>Genre de la carte jouée à la ligne i, d'après ce qu'elle produit avant la carte suivante : dégâts → attaque, bouclier → parade, sinon pouvoir.</summary>
        private static int ActKindAt(IReadOnlyList<EventLine> lines, int i)
        {
            bool block = false;
            for (int j = i + 1; j < lines.Count; j++)
            {
                string k = lines[j].kind;
                if (k == "CardPlayed") break;
                if (k == "Damaged" || k == "MarksConsumed") return 0;
                if (k == "Blocked") block = true;
            }
            return block ? 1 : 2;
        }

        /// <summary>La carte jouée à la ligne i vise-t-elle un autre héros (soin, armure donnée…) ? C'est une bénédiction.</summary>
        private bool BlessesAlly(IReadOnlyList<EventLine> lines, int i, int src)
        {
            for (int j = i + 1; j < lines.Count; j++)
            {
                EventLine l = lines[j];
                if (l.kind == "CardPlayed") break;
                if ((l.kind == "Healed" || l.kind == "Blocked" || l.kind == "Buffed") && l.targetId != src && _unitsById.TryGetValue(l.targetId, out UnitW u) && u.hero) return true;
            }
            return false;
        }

        private static float Bump(float x) => x <= 0f || x >= 1f ? 0f : Mathf.Sin(x * Mathf.PI);

        /// <summary>Décalage, échelle et halo de l'action en cours ; la racine (barre de vie, nombres) ne bouge pas, seul le corps de la carte joue.</summary>
        private void ActPose(UnitW uw, float now, out Vector2 off, out float scale, out float halo)
        {
            off = Vector2.zero; scale = 1f; halo = 0f;
            float dir = uw.right ? -1f : 1f; // les héros regardent vers la droite, les anges vers la gauche (en duel, chez le révélé : l'inverse)
            float a = Step(now - uw.actStart);
            if (a >= 0f && a < 1.4f)
            {
                float hit = Deck.Vfx.CardFlipbook.HitTime;
                switch (uw.actKind)
                {
                    case 0: // un pas de 24 px vers la cible, aller-retour en 0,35 s, 1,06 au moment du coup
                    {
                        float p = (a - (hit - 0.175f)) / 0.35f;
                        float b = Bump(p);
                        off.x = dir * 24f * b;
                        scale = 1f + 0.06f * b;
                        break;
                    }
                    case 1: // petit tassement puis 1,04 avec l'éclat du bouclier
                        if (a < 0.17f) scale = 1f - 0.03f * Bump(a / 0.34f);
                        else scale = 1f + 0.04f * Bump((a - 0.17f) / 0.42f);
                        halo = Bump(a / 0.6f) * 0.7f;
                        break;
                    default: // léger soulèvement de 8 px et halo
                        off.y = -8f * Bump(a / 0.9f);
                        scale = 1f + 0.03f * Bump(a / 0.9f);
                        halo = Bump(a / 0.9f);
                        break;
                }
            }
            // Touchée : elle recule de 10 px (à l'opposé de l'attaquant) puis revient, sans grossir.
            float r = Step(now - uw.recoilStart);
            if (r >= 0f && r < uw.recoilLife) off.x -= dir * uw.recoilAmp * (r < 0.06f ? r / 0.06f : 1f - (r - 0.06f) / (uw.recoilLife - 0.06f));
            // Coup d'ange : soulevée par la corde (40 px).
            float lq = Step(now - uw.liftStart);
            if (lq >= 0f && lq < 0.5f) off.y -= 40f * Bump(lq / 0.5f);
            float hq = Step(now - uw.hopStart);
            if (hq >= 0f && hq < 0.34f) off.y -= 16f * Bump(hq / 0.34f);
            scale = Mathf.Min(scale, ActMaxScale);
        }

        /// <summary>Tests : la plus grande taille prise par une carte de la scène depuis le début.</summary>
        public float DebugMaxUnitScale { get; set; } = 1f;
        /// <summary>Tests : une carte de la scène est au moment du coup de son attaque.</summary>
        public bool DebugAtHit { get { float h = Deck.Vfx.CardFlipbook.HitTime; foreach (UnitW u in _unitsById.Values) { float a = Now - u.actStart; if (u.actKind == 0 && a > h - 0.04f && a < h + 0.06f) return true; } return false; } }
        /// <summary>Tests : un héros vient d'être touché (il recule).</summary>
        /// <summary>Pour le test : un nombre de coup d'ange a jailli à × 1,5 ; un clic a accéléré les coups.</summary>
        public bool DebugPunchSeen, DebugStrikeFastSeen;
        public bool DebugStrikesPlaying => Now <= _strikesUntil;
        public float DebugTimeShift => _timeShift;
        public bool DebugHeroRecoil { get { foreach (UnitW u in _unitsById.Values) { float r = Now - u.recoilStart; if (!u.monster && r >= 0f && r < 0.1f) return true; } return false; } }

        private void TickFocus(UnitW uw, float now)
        {
            ActPose(uw, now, out Vector2 off, out float s, out float halo);
            uw.actOff = off; uw.actScale = s; uw.halo = halo;
            uw.shownCenter = uw.center + off;
            uw.shownScale = s;
            // une carte de ma main que je lis ou que je tiens reste devant : l'ange qu'un allié frappe à ce moment-là cachait son nom (24 décembre)
            Transform want = now < uw.liftUntil && _hover == null && _aimCard == null && _drag == null ? _focusLayer : _units;
            if (uw.root.parent != want) uw.root.SetParent(want, false);
            Place(uw.root, uw.center.x, uw.center.y, uw.w, uw.h);
            uw.root.localScale = Vector3.one;
            float sq = Step(now - uw.squashStart); // écrasée par le coup : 1,07 × 0,92, une image et demie
            float sx = 1f, sy = 1f;
            if (sq >= 0f && sq < uw.squashLife) { float b = 1f - sq / uw.squashLife; sx = 1f + uw.squashX * b; sy = 1f + uw.squashY * b; }
            // une carte qui agit (1,06) et se fait écraser au même instant (× 1,07) passait à 1,134 : la largeur ne dépasse jamais 1,08
            // (échec de minutage du clic complet du 18 décembre ; la règle « une carte grossit à peine » tient aussi dans ce cas)
            if (s * sx > 1.08f && s <= 1.08f) sx = 1.08f / s;
            float ek = now - uw.enterAt;
            if (ek < 0.42f && uw.enterAt > 0f)
            {
                // tranche d'abord (largeur 0), puis la face s'ouvre avec un léger dépassement : une carte qu'on retourne
                float q = Mathf.Clamp01(ek / 0.42f);
                float back = 1f + 2.2f * Mathf.Pow(q - 1f, 3f) + 1.2f * Mathf.Pow(q - 1f, 2f);
                sx *= ek < 0f ? 0.001f : Mathf.Max(0.001f, back);
                sy *= ek < 0f ? 0.94f : Mathf.Lerp(0.94f, 1f, q);
                if (s * sx > 1.08f) sx = 1.08f / s;   // la règle « une carte grossit à peine » tient aussi ici
            }
            uw.body.localScale = new Vector3(s * sx, s * sy, 1f);
            DebugMaxUnitScale = Mathf.Max(DebugMaxUnitScale, s * sx * uw.root.localScale.x);
        }

        private void TickUnit(UnitW uw, float now, float st, float dt)
        {
            if (uw.root == null) return;
            TickFocus(uw, now);
            if (uw.mat != null && uw.flip)
                uw.mat.SetFloat("_Frame", Deck.Vfx.CardFlipbook.FrameAt(now, uw.attackStart, uw.idle));
            // La carte respire : un balancement lent et continu (un aller-retour en 7 s environ), chacune à son rythme.
            // Plus de frisson au pas de 1/12 s (retour de Loïc : « les cartes ont un peu parkinson […] pas en mode tremblotte »).
            // Elle ne tremble plus que lorsqu'elle encaisse un coup.
            float boil = Mathf.Sin(now * 0.9f + uw.id * 1.7f) * 0.45f;
            float shake = 0f;
            float sk = now - uw.shakeStart;
            if (sk >= 0f && sk < 0.2f) shake = Mathf.Sin(Step(sk) * 12f * 2.6f * 2.1f) * 5f * (1f - sk / 0.2f); // 0,2 s, sans grossir
            uw.body.localEulerAngles = new Vector3(0, 0, boil + shake * 0.25f);
            uw.body.anchoredPosition = new Vector2(uw.actOff.x + shake, -uw.actOff.y); // seul le corps de la carte bouge : barre et nombres restent en place
            if (uw.cage != null) TickCage(uw, now, boil); // en prison : la cage ne bouge pas, c'est lui qui bouge derrière (CombatScreen.Prison.cs)
            TickHeroFall(uw, now);
            TickCatLanding(uw, now);
            // Barre de vie : elle rattrape la valeur par à-coups.
            // Elle tombe vite ; la traînée ocre reste un quart de seconde puis fond.
            if (uw.target < uw.shown - 0.001f && uw.trailShown <= uw.shown + 0.001f) uw.trailWait = now + 0.25f;
            if (Mathf.Abs(uw.shown - uw.target) > 0.001f)
                uw.shown = Mathf.MoveTowards(uw.shown, uw.target, Application.isPlaying ? dt * 4f : 1f);
            if (uw.trailShown < uw.shown) uw.trailShown = uw.shown;
            else if (now >= uw.trailWait) uw.trailShown = Mathf.MoveTowards(uw.trailShown, uw.shown, Application.isPlaying ? dt * 0.8f : 1f);
            if (uw.trail != null) uw.trail.enabled = uw.trailShown > uw.shown + 0.01f;
            if (uw.trail != null) uw.trail.rectTransform.anchorMax = new Vector2(Mathf.Round(uw.trailShown * 48f) / 48f, 1f);
            if (uw.fill != null)
            {
                uw.fill.fillAmount = Mathf.Round(uw.shown * 48f) / 48f;
            }
            SyncLifeElsewhere(uw);
            if (uw.blockRt != null)
            {
                float bk = now - uw.blockAt; // l'écu sursaute un quart de seconde quand l'Armure change
                float bs = bk >= 0f && bk < 0.25f ? 1f + 0.35f * Bump(bk / 0.25f) : 1f;
                uw.blockRt.localScale = new Vector3(bs, bs, 1f);
            }
            if (uw.bubble != null && uw.bubble.gameObject.activeSelf)
            {
                float bob = Mathf.Sin(st * 2.4f + uw.id) * 5f;
                uw.bubble.anchoredPosition = new Vector2(uw.bubbleX, uw.h * 0.5f + 56f + bob);
                if (uw.dots != null)
                    for (int i = 0; i < uw.dots.Length; i++)
                    {
                        if (uw.dots[i] == null) continue;
                        Color ink = UiKit.Red; ink.a = 0.3f + 0.7f * Mathf.Max(0f, Mathf.Sin(st * 4.5f - i * 0.9f)); // ils battent l'un après l'autre
                        uw.dots[i].color = ink;
                    }
            }
            // Surbrillance : héros du joueur, ou cible valide pendant la visée.
            bool aimTarget = (_aimCard != null || _aimPower >= 0 || _fioleAim >= 0) && AimTargets().Contains(uw.id);
            bool falls = !aimTarget && uw.monster && !uw.dead && ShadowFocus() == uw.id; // la carte que je tiens tombera sur l'ange désigné (CombatScreen.OwlShadow.cs)
            bool showGlow = uw.mine || aimTarget || falls || uw.halo > 0.01f;
            if (uw.glow.gameObject.activeSelf != showGlow) uw.glow.gameObject.SetActive(showGlow);
            if (showGlow)
            {
                Image g = uw.glow.GetComponent<Image>();
                float pulse = aimTarget ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(st * 4f)) : 1f;
                if (aimTarget && _aimHover == uw.id) pulse = 1f;
                g.color = aimTarget && !uw.mine ? new Color(1f, 0.82f, 0.62f, pulse * 0.85f) : new Color(1, 1, 1, pulse);
                if (falls) g.color = new Color(0.72f, 0.5f, 1f, 0.6f + 0.35f * Mathf.Abs(Mathf.Sin(st * 4f)));
                else if (!uw.mine && !aimTarget) g.color = new Color(1f, 0.9f, 0.6f, uw.halo);
                else if (uw.halo > 0.01f) g.color = Color.Lerp(g.color, new Color(1f, 0.9f, 0.6f, 1f), uw.halo * 0.6f);
                float sc = aimTarget && _aimHover == uw.id ? 1.06f : 1f;
                uw.glow.localScale = new Vector3(sc, sc, 1);
            }
        }

        private void TickHand(float now, float st, float dt)
        {
            if (_handOrder.Count == 0) return;
            float k = Application.isPlaying ? 1f - Mathf.Exp(-22f * dt) : 1f;
            CardW focus = _aimCard ?? _hover;
            // Carte jouée restée sans réponse de l'hôte (demande perdue, refus sans message) : elle revient dans la main.
            foreach (CardW c in _handOrder) if (c.state == 2 && now - c.t0 > PendingGrace) Unplay(c);
            foreach (CardW c in _handOrder)
            {
                if (c.root == null) continue;
                if (c.state == 2 || c.state == 3) continue;
                HandTarget(c, out Vector2 tp, out float tr, out float ts);
                if (c.state == 1)
                {
                    // Pioche : la carte vole de la pioche vers sa place, par pas de 1/12 s, en tournant.
                    float e = (now - c.t0) / 0.42f;
                    if (e < 0f) { c.root.localScale = Vector3.zero; continue; }
                    float q = Ease(Step(e * 0.42f) / 0.42f);
                    Vector2 mid = Vector2.Lerp(c.from, tp, 0.5f) + new Vector2(0f, -150f);
                    c.pos = Bez(c.from, mid, tp, q);
                    c.rot = Mathf.Lerp(c.fromRot, tr, q);
                    c.scale = Mathf.Lerp(c.fromScale, ts, q);
                    if (e >= 1f) c.state = 0;
                }
                else
                {
                    c.pos = Vector2.Lerp(c.pos, tp, k);
                    c.rot = Mathf.Lerp(c.rot, tr, k);
                    c.scale = Mathf.Lerp(c.scale, ts, k);
                }
                // Carte injouable cliquée : elle refuse d'un petit hochement.
                float no = now - c.t0;
                float nod = c.state == 0 && !c.data.playable && no >= 0f && no < 0.33f ? Mathf.Sin(Step(no) * 12f * 3f) * 6f : 0f;
                // Au repos la carte flotte doucement (balancement lent et continu, 2 pixels de haut en bas) ; celle qu'on lit ou qu'on tient ne bouge pas.
                bool held = c == focus || c == _drag;
                float boil = held ? 0f : Mathf.Sin(now * 1.1f + c.data.instanceId * 2.1f) * 0.35f;
                float drift = held || c.state != 0 ? 0f : Mathf.Sin(now * 0.8f + c.data.instanceId * 1.3f) * 2f;
                Place(c.root, c.pos.x + nod, c.pos.y + drift, FaceW, FaceH);
                c.root.localScale = new Vector3(c.scale, c.scale, 1f);
                TickGlance(c);
                c.root.localEulerAngles = new Vector3(0, 0, c.rot + boil);
                bool glow = c == focus && c.data.playable;
                if (c.glow.gameObject.activeSelf != glow) c.glow.gameObject.SetActive(glow);
            }
            // Ordre d'affichage : de gauche à droite, la carte survolée devant.
            for (int i = 0; i < _handOrder.Count; i++) if (_handOrder[i].root != null) _handOrder[i].root.SetSiblingIndex(i);
            if (focus != null && focus.root != null) focus.root.SetAsLastSibling();
            if (_drag != null && _drag.root != null) _drag.root.SetAsLastSibling();
        }

        /// <summary>Carte jouée : elle vole au centre, s'y tient le temps du coup, puis file vers la défausse. Carte défaussée : droit à la défausse.</summary>
        private bool TickLeaving(CardW c, float now)
        {
            if (c.root == null) return true;
            float t = now - c.t0;
            if (t < 0f) return false;
            float ts = Step(t);
            Vector2 pos; float rot, scale;
            if (c.state == 2)
            {
                if (c.root.parent != _focusLayer) c.root.SetParent(_focusLayer, false);
                // Elle quitte la main et vole vers sa cible en rapetissant ; elle y arrive quand le coup touche (HeroHitLead). Vol trop court
                // pour avancer par pas de 1/12 s : il suit chaque image.
                float q = Ease(t / HeroHitLead);
                Vector2 mid = Vector2.Lerp(c.from, c.flyTo, 0.5f) + new Vector2(0f, -120f);
                pos = Bez(c.from, mid, c.flyTo, q); rot = Mathf.Lerp(c.fromRot, 0f, q) + q * 8f; scale = Mathf.Lerp(c.fromScale, 0.12f, q * q);
                if (t >= HeroHitLead) return true;
                c.root.SetAsLastSibling();
            }
            else
            {
                float q = Ease(ts / 0.36f);
                pos = Bez(c.from, new Vector2((c.from.x + DiscardPos.x) * 0.5f, 760f), DiscardPos, q); rot = Mathf.Lerp(c.fromRot, 30f, q); scale = Mathf.Lerp(c.fromScale, 0.1f, q);
                if (q >= 1f) return true;
            }
            Place(c.root, pos.x, pos.y, FaceW, FaceH);
            c.root.localScale = new Vector3(scale, scale, 1f);
            c.root.localEulerAngles = new Vector3(0, 0, rot);
            c.pos = pos; c.rot = rot; c.scale = scale;
            return false;
        }

        private void TickHud(float now, float st)
        {
            if (_v == null || _endRt == null) return;
            TickSun(now);
            // Le bouton de fin de tour pulse quand plus rien n'est jouable.
            bool idle = _v.phase == "Combat" && !_v.endedTurn && !_v.downed && _v.hand.All(c => !c.playable);
            float s = idle ? 1f + 0.045f * Mathf.Abs(Mathf.Sin(st * 3.2f)) : 1f;
            _endRt.localScale = new Vector3(s, s, 1f);
            _endRt.localEulerAngles = new Vector3(0, 0, idle ? Mathf.Sin(now * 1.6f) * 0.6f : 0f); // balancement lent, plus de frisson
        }

        // ------------------------------------------------------------------ fenêtres (deck, menu, historique, pouvoirs)

        private bool _popupOpen;

        private RectTransform OpenPopup(string title, float w, float h)
        {
            PopupVeil();
            RectTransform panel = PaperPanel(_popup, 960, 540, w, h);
            TextMeshProUGUI t = Txt(panel, Caps(title), 30, UiKit.Ink, true, TextAlignmentOptions.Center, 7);
            Local(t.rectTransform, 0, -h * 0.5f + 46f, w - 60f, 50f);
            KitButton(panel, "bouton_creme", "FERMER", 0, 0, 200, 64, 20, UiKit.Ink, ClosePopup).GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -h * 0.5f + 52f);
            var fr = panel.Find("Bouton FERMER") as RectTransform;
            if (fr != null) { fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 0.5f); fr.anchoredPosition = new Vector2(0, -h * 0.5f + 54f); }
            return panel;
        }

        /// <summary>Referme ce qui était ouvert et pose le voile sombre ; un clic dessus referme.</summary>
        private void PopupVeil()
        {
            ClosePopup();
            _popupOpen = true;
            Image veil = Img(_popup, "__aucun", "Voile");
            veil.sprite = null;
            veil.color = new Color(0.114f, 0.102f, 0.137f, 0.72f);
            PlaceTL(veil.rectTransform, -200, -200, StageW + 400, StageH + 400);
            veil.raycastTarget = true;
            var vb = veil.gameObject.AddComponent<Button>();
            vb.transition = Selectable.Transition.None;
            vb.onClick.AddListener(ClosePopup);
        }

        private void ClosePopup()
        {
            _popupOpen = false; _boardOpen = false; DebugShadowOpen = false;
            if (_popup != null) UiKit.Clear(_popup);
            if (_popup != null) foreach (GridZoom gz in _popup.GetComponents<GridZoom>()) Destroy(gz); // revue PC 38 : un par ouverture restait
        }

        /// <summary>Panneau crème à gros contour d'encre, centré en (cx, cy).</summary>
        private RectTransform PaperPanel(Transform parent, float cx, float cy, float w, float h)
        {
            Image p = Img(parent, "__aucun", "Panneau");
            p.sprite = null;
            p.color = UiKit.Cream;
            Place(p.rectTransform, cx, cy, w, h);
            p.raycastTarget = true;
            UiKit.InkOutline(p.gameObject, 5f);
            var o2 = p.gameObject.AddComponent<Outline>();
            o2.effectColor = UiKit.Ink; o2.effectDistance = new Vector2(-3f, 3f);
            if (w >= 300f && h >= 120f) PaperGrain(p.rectTransform);
            return p.rectTransform;
        }

        /// <summary>Le grain du papier sur un panneau crème (taches chaudes, bords brunis) : une image transparente étirée à sa taille,
        /// posée avant tout ce que le panneau portera. Sans l'image « papier_panneau », rien ne change.</summary>
        private void PaperGrain(RectTransform panel)
        {
            Sprite sp = _art != null ? _art.Ui("papier_panneau") : null;
            if (sp == null) return;
            Image g = Img(panel, "papier_panneau", "Grain du papier");
            UiKit.Stretch(g.rectTransform);
            g.raycastTarget = false;
        }

        /// <summary>Habille une fenêtre crème : la feuille des paquets, un bandeau de couleur en tête et le titre gothique en crème.</summary>
        private void PopupSheet(RectTransform panel, float w, float h, float bandH, Color hue, string title)
        {
            Sprite sheet = _art != null ? _art.Ui("paquet_feuille") : null;
            Image p = panel.GetComponent<Image>();
            if (sheet == null || p == null) return;
            p.sprite = sheet; p.color = Color.white;
            foreach (Outline o in panel.GetComponents<Outline>()) o.enabled = false;
            Transform grain = panel.Find("Grain du papier");
            if (grain != null) grain.gameObject.SetActive(false);
            TextMeshProUGUI head = panel.GetComponentInChildren<TextMeshProUGUI>();
            Image band = Img(panel, "paquet_bandeau", "Bandeau"); band.raycastTarget = false; band.color = hue;
            Local(band.rectTransform, 0f, -h * 0.5f + bandH * 0.5f, w, bandH);
            band.transform.SetAsFirstSibling();
            if (head == null) return;
            head.color = UiKit.Cream; head.fontSize = 48f;
            Local(head.rectTransform, 0f, -h * 0.5f + bandH * 0.5f, w - 120f, bandH - 20f);
            Gothic(head, title);
        }

        private void ShowHistoryPopup()
        {
            Sfx.Play("onglet");
            const float w = 1180f, h = 880f, bandH = 96f;
            RectTransform panel = OpenPopup("Journal", w, h);
            PopupSheet(panel, w, h, bandH, UiKit.Hex(0x2b4f8f), "Journal");
            var lines = _log.Where(l => l.kind != "CardDrawn" && l.kind != "voix_off" && l.kind != "possession" && l.kind != "souffle" && !string.IsNullOrEmpty(l.text)).Select(l => l.text).ToList();
            string text = string.Join("\n", lines.Skip(Mathf.Max(0, lines.Count - 16)));
            // 24 décembre : seize lignes aérées au lieu de vingt-deux tassées ; ce qui ne tiendrait pas rapetisse au lieu d'être coupé
            TextMeshProUGUI t = Txt(panel, text, 22, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            Local(t.rectTransform, 0, 4, w - 140f, 620);
            t.lineSpacing = 22f;
            t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = 22;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Truncate;
        }

        private void ShowDeckPopup()
        {
            if (_v == null) return;
            if (Flow != null && Flow.deck != null) { ShowCardGrid("Ton deck", SortedDeck(Flow.deck)); DeckSortPills(); return; }
            ShowCardList("Ton deck", _v.deck.Select(d => (d.name, d.text)).ToList());
        }

        private void ShowCardList(string title, List<(string name, string text)> cards)
        {
            RectTransform panel = OpenPopup(title + " · " + cards.Count + (cards.Count > 1 ? " cartes" : " carte"), 1200, 780);
            DebugPopupTitle = title + " · " + cards.Count;
            if (cards.Count == 0) { TextMeshProUGUI e = Txt(panel, "Aucune carte.", 24, UiKit.Ink, false); Local(e.rectTransform, 0, 0, 600, 60); return; }
            var names = cards.Select(d => "<b>" + d.name + "</b>  <size=15>" + d.text + "</size>").ToList();
            int half = (names.Count + 1) / 2;
            for (int col = 0; col < 2; col++)
            {
                TextMeshProUGUI t = Txt(panel, string.Join("\n", names.Skip(col * half).Take(half)), 19, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                Local(t.rectTransform, col == 0 ? -280f : 280f, 20f, 540f, 560f);
                t.textWrappingMode = TextWrappingModes.Normal;
                t.overflowMode = TextOverflowModes.Truncate;
            }
        }

        private void ShowMapPopup() => ShowMapOverlay();

        private void ShowMapPopupOld()
        {
            if (_v == null) return;
            RectTransform panel = OpenPopup("Carte du chapitre", 900, 420);
            TextMeshProUGUI t = Txt(panel, "Chapitre " + _v.chapter + (string.IsNullOrEmpty(_v.chapterName) ? "" : " · " + _v.chapterName) +
                "\nLa carte s'ouvre entre les combats, quand il faut choisir le chemin.", 22, UiKit.Ink, false, TextAlignmentOptions.Center);
            Local(t.rectTransform, 0, 0, 800, 200);
            t.textWrappingMode = TextWrappingModes.Normal;
        }

        /// <summary>La voix off change de fréquence (2 souvent, 1 parfois, 0 jamais) : l'hôte l'applique.</summary>
        public event Action<int> ReaderFrequencyChanged;

        /// <summary>Tests : ouvre le menu comme Échap.</summary>
        public void DebugShowMenu() => ShowMenuPopup();
        public bool DebugMemoryShown => _memoryLayer != null && _memoryLayer.childCount > 0;

        /// <summary>Tests : appuie sur le bouton du menu qui porte ce mot.</summary>
        public void DebugPressMenu(string label)
        {
            foreach (Button b in _popup.GetComponentsInChildren<Button>())
            {
                TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>();
                if (t != null && t.text == label) { b.onClick.Invoke(); return; }
            }
        }

        /// <summary>RÉGLAGES pendant la partie : la feuille de l'accueil (SettingsDesk.cs). RETOUR ramène au menu, Échap au jeu.</summary>
        private void ShowSettingsPopup()
        {
            PopupVeil();
            RectTransform panel = UiKit.Rect("Réglages", _popup);
            Place(panel, 960f, 540f, SettingsDesk.SdW, SettingsDesk.SdH);
            SettingsDesk.Draw(panel, _art, ShowSettingsPopup, ShowMenuPopup, null, f => ReaderFrequencyChanged?.Invoke(f), DropGuide);
        }
        /// <summary>Tests : ouvre les réglages comme le bouton du menu.</summary>
        public void DebugShowSettings() => ShowSettingsPopup();

        private static void Center(Button b, float x, float y)
        {
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, -y);
        }

        private void ShowPowersPopup()
        {
            if (_v == null || !_v.isTraitor) return;
            // La feuille noire du possédé (CombatScreen.OwlShadow.cs), comme l'onglet sombre : encre de nuit, écriture crème, boutons rouges.
            bool eyes = Flow != null && Flow.eyesOn;
            string sub = !_v.canUsePower ? "Indisponible ce tour." : eyes ? "Chacun s'ouvre une fois par étage. Choisis-en un, puis vise."
                : _v.traitorCharges + (_v.traitorCharges > 1 ? " charges. " : " charge. ") + "Choisis un pouvoir, puis vise.";
            RectTransform panel = OpenShadowPopup(eyes ? "Les yeux de Melchisedec" : "Pouvoirs maudits", "ombre_feuille", 1000, 640, sub);
            float y = -118f;
            foreach (OptionView o in _v.powers)
            {
                OptionView power = o;
                Button b = KitButton(panel, "bouton_rouge", Caps(o.label), 0, 0, 280, 58, 19, UiKit.Cream, () =>
                {
                    ClosePopup();
                    CancelAim();
                    _aimPower = power.index;
                    _aimPowerHero = -1;
                    _aimByClick = true;
                });
                b.interactable = o.allowed;
                DebugTarget("pouvoir_" + power.index, b.targetGraphic); // lot VX : chaque Voix se clique
                Center(b, -280f, y);
                TextMeshProUGUI t = ShadowText(panel, o.text, 18, o.allowed ? UiKit.Cream : ShadowDim, -110f, y - 29f, 520f, 58f, TextAlignmentOptions.MidlineLeft);
                t.fontSizeMin = 13;
                y += 70f;
            }
        }

        // ------------------------------------------------------------------ hors combat : butin, carte, événement, camp, vote

        private readonly List<(RectTransform rt, float baseScale, Image glow)> _hoverables = new List<(RectTransform, float, Image)>();

        private void DrawPhase(PlayerView v)
        {
            RefreshBoardPins(v);
            TrapFollowsScreen(v); // l'avis « Atout piégé » ne suit pas sur l'écran suivant (CombatScreen.Fez.cs)
            string sig = v != null && v.hasFlow && v.flow != null ? FlowSignature(v) : PhaseSignature(v);
            if (v != null && v.over) sig += "|" + _seats.ReplayNote;   // en ligne, un ami revenu à la table se lit sous REJOUER
            if (sig == _phaseSignature) return;
            // Tableau d'enquête ouvert et seule une épingle a changé : l'écran derrière ne se redessine pas. Avant, chaque clic sur le tableau
            // refaisait tout l'écran caché dessous, ses arrivées et ses coups compris (retour bêta du 9 décembre : « comme si un combat se
            // lançait en arrière-plan, ça fait trembler l'écran »). Il se met à jour à la prochaine vue, une fois le tableau fermé.
            string core = v != null && v.hasFlow && v.flow != null ? FlowSignature(v, false) : sig;
            if (DebugBoardOpen && _phaseSignature != "" && core == _phaseCore) { DebugBoardKeptScene++; return; }
            _phaseCore = core;
            _phaseSignature = sig;
            UiKit.Clear(_phase);
            _hoverables.Clear();
            _spinners.Clear();
            if (v == null) { Veil(0.72f); PanelMessage("En attente de l'hôte…", null); return; }
            if (v.phase == "Combat" && !v.over) return;
            if (FinaleHolds(v)) return; // le dernier coup se joue : la feuille de Victoire ou de fin arrive après (FinaleDone redessine)
            if (v.hasFlow && v.flow != null)
            {
                // un écran qui rate son dessin ne doit pas bloquer la table : l'erreur va au journal, et le bouton pour continuer reste là
                try { DrawFlowPhase(v); }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    _phaseSignature = "";   // la prochaine vue redessine
                    if (v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.MapInfo && !v.flow.grid.acked)
                        KitButton(_phase, "bouton_jaune", "CONTINUER", 1415f, 616f, 300f, 66f, 24f, UiKit.Ink, () => PlayFlow(Deck.Rules.Flow.IntentKind.MapAck));
                }
                return;
            }
            Veil(0.72f);
            if (v.over) { PanelMessage(Caps(v.winner), "Le journal révèle qui était le traître."); return; }
            switch (v.phase)
            {
                case "Reward": DrawReward(v); break;
                case "PathChoice": DrawMap(v); break;
                case "Event": DrawChoicePanel(v.eventTitle, v.eventText, v.eventPending, "Choix secret envoyé. En attente des autres…", v.eventOptions, o => PlayerIntent.Of(v.playerId, IntentKind.ChooseEvent, o.index)); break;
                case "Camp": DrawChoicePanel("Le camp", "La nuit tombe sur le campement. Que fais-tu ?", v.campPending, "Choix fait. En attente des autres…", v.campOptions, o => PlayerIntent.Of(v.playerId, IntentKind.ChooseCamp, o.index)); break;
                case "Vote": DrawChoicePanel("Le tribunal", "Désignez celui que Melchisedec habite.", v.votePending, "Vote secret envoyé. En attente des autres…", v.voteCandidates, o => PlayerIntent.Of(v.playerId, IntentKind.Vote, o.index)); break;
                default: PanelMessage(Caps(v.phaseLabel), "En attente…"); break;
            }
            if (v.phase != "PathChoice") DrawReadyPastilles(v);
        }

        private static string PhaseSignature(PlayerView v)
        {
            if (v == null) return "null";
            if (v.phase == "Combat" && !v.over) return "combat";
            string s = v.playerId + "|" + v.phase + "|" + v.over + "|" + v.rewardPending + v.pathPending + v.eventPending + v.campPending + v.votePending;
            s += "|" + string.Join(",", v.rewardOffers.Select(o => o.cardId)) + "|" + string.Join(",", v.pathOptions.Select(o => o.label));
            s += "|" + string.Join(",", v.eventOptions.Select(o => o.label)) + "|" + string.Join(",", v.campOptions.Select(o => o.label));
            s += "|" + string.Join(",", v.seats.Select(x => x.ready ? "1" : "0")) + "|" + v.eventTitle;
            return s;
        }

        private void Veil(float alpha)
        {
            Image veil = Img(_phase, "__aucun", "Voile");
            veil.sprite = null;
            veil.color = new Color(0.114f, 0.102f, 0.137f, alpha);
            PlaceTL(veil.rectTransform, -400, -400, StageW + 800, StageH + 800);
            veil.raycastTarget = true;
        }

        private void PanelMessage(string title, string text)
        {
            RectTransform panel = PaperPanel(_phase, 960, 540, 1000, 340);
            TextMeshProUGUI t = Txt(panel, title, 36, UiKit.Ink, true, TextAlignmentOptions.Center, 8);
            Local(t.rectTransform, 0, text == null ? 0 : -50, 920, 70);
            if (text != null)
            {
                TextMeshProUGUI b = Txt(panel, text, 23, UiKit.Ink, false);
                Local(b.rectTransform, 0, 40, 900, 100);
                b.textWrappingMode = TextWrappingModes.Normal;
            }
        }

        private void Banner(string title, float y)
        {
            RectTransform b = PaperPanel(_phase, 960, y, 520, 92);
            TextMeshProUGUI t = Txt(b, Caps(title), 40, UiKit.Ink, true, TextAlignmentOptions.Center, 12);
            UiKit.Stretch(t.rectTransform);
        }

        private void DrawReward(PlayerView v)
        {
            Banner("Butin", 176);
            if (!v.rewardPending)
            {
                TextMeshProUGUI t = Txt(_phase, "Choix fait. En attente des autres joueurs…", 26, UiKit.Cream, true);
                Place(t.rectTransform, 960, 540, 1200, 60);
                return;
            }
            TextMeshProUGUI sub = Txt(_phase, "Prends une carte pour ton deck, ou passe.", 22, UiKit.Cream, false);
            Place(sub.rectTransform, 960, 252, 1200, 40);
            int n = v.rewardOffers.Count;
            float scale = 300f / FaceW;
            for (int i = 0; i < n; i++)
            {
                OfferView o = v.rewardOffers[i];
                RectTransform face = BuildFace(_phase, "Offre " + o.name, o.cardClass, o.cardType, o.picto, o.name, o.text, o.cost, out Image frame, out Image glow, out _, o.cardId);
                Place(face, 960f + (i - (n - 1) * 0.5f) * 380f, 560f, FaceW, FaceH);
                face.localScale = new Vector3(scale, scale, 1f);
                string id = o.cardId;
                MakeClickable(frame, () => Emit(PlayerIntent.Of(v.playerId, IntentKind.TakeReward, s1: id)));
                _hoverables.Add((face, scale, glow));
            }
            KitButton(_phase, "bouton_creme", "PASSER", 960, 900, 300, 92, 28, UiKit.Ink, () => Emit(PlayerIntent.Of(v.playerId, IntentKind.SkipReward)));
            TextMeshProUGUI note = Txt(_phase, "Les autres choisissent en même temps. Personne ne voit ta carte.", 20, UiKit.Cream, false);
            Place(note.rectTransform, 960, 1010, 1200, 36);
        }

        private static void MakeClickable(Image im, Action a)
        {
            im.raycastTarget = true;
            var b = im.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => a());
            b.onClick.AddListener(() => Sfx.Varied("clic", 0.6f, 0.05f));
        }

        private void DrawReadyPastilles(PlayerView v)
        {
            float x = 1880f;
            foreach (SeatView s in v.seats.Where(x0 => x0.playerId != v.playerId).Reverse())
            {
                Image p = Img(_phase, s.ready ? "pastille_pret" : "pastille_attente", "Pastille " + s.className);
                Place(p.rectTransform, x, 146, 36, 36);
                TextMeshProUGUI t = Txt(_phase, Caps(s.className), 15, UiKit.Cream, true, TextAlignmentOptions.MidlineRight, 3);
                PlaceTL(t.rectTransform, x - 24 - 160, 132, 160, 28);
                x -= 220f;
            }
        }

        private void DrawChoicePanel(string title, string text, bool pending, string waiting, List<OptionView> options, Func<OptionView, PlayerIntent> make)
        {
            int n = pending ? options.Count : 0;
            float h = 300f + n * 96f + (string.IsNullOrEmpty(text) ? 0f : 60f);
            RectTransform panel = PaperPanel(_phase, 960, 560, 1080, h);
            float y = -h * 0.5f + 56f;
            TextMeshProUGUI t = Txt(panel, Caps(title), 36, UiKit.Ink, true, TextAlignmentOptions.Center, 9);
            Local(t.rectTransform, 0, y, 1000, 60);
            y += 70f;
            if (!string.IsNullOrEmpty(text))
            {
                TextMeshProUGUI b = Txt(panel, text, 22, UiKit.Ink, false);
                Local(b.rectTransform, 0, y + 20f, 960, 100);
                b.textWrappingMode = TextWrappingModes.Normal;
                y += 100f;
            }
            if (!pending)
            {
                TextMeshProUGUI w = Txt(panel, waiting, 22, UiKit.Blue, true);
                Local(w.rectTransform, 0, y + 30f, 960, 60);
                WaitDots.On(w, _art != null ? _art.Ui("sablier") : null);
                return;
            }
            foreach (OptionView o in options)
            {
                OptionView opt = o;
                string label = o.text.Length > 0 ? Caps(o.label) + "  <size=15><font-weight=400>— " + o.text + "</font-weight></size>" : Caps(o.label);
                Button btn = KitButton(panel, "bouton_creme", label, 0, 0, 900, 84, 20, UiKit.Ink, () => Emit(make(opt)));
                btn.interactable = o.allowed;
                Center(btn, 0, y + 40f);
                TextMeshProUGUI lt = btn.GetComponentInChildren<TextMeshProUGUI>();
                lt.textWrappingMode = TextWrappingModes.Normal;
                lt.enableAutoSizing = true; lt.fontSizeMin = 13; lt.fontSizeMax = 20;
                y += 96f;
            }
        }

        /// <summary>
        /// La carte du chapitre, sur papier dans un double cadre de tarot : chemin parcouru en pointillés rouges jusqu'à l'étape courante (ocre, les quatre héros au-dessus),
        /// étapes possibles entourées de rayons et reliées en ocre, le reste du chapitre en pointillés d'encre jusqu'au gardien (grand œil rouge).
        /// </summary>
        private void DrawMap(PlayerView v)
        {
            RectTransform panel = PaperPanel(_phase, 960, 598, 1800, 880);
            Frame(panel, 1800 - 46, 880 - 46, 3f);

            Vector2 start = new Vector2(220f, 600f), cur = new Vector2(520f, 470f), boss = new Vector2(1700f, 590f);
            DotsStage(start, cur, UiKit.Red, 13f);
            MapNode(start, "picto_fleche", "DÉPART", UiKit.Cream, 96f);
            MapNode(cur, "picto_epee", "ICI", UiKit.Ochre, 108f);
            float hx = cur.x - (v.seats.Count - 1) * 24f;
            foreach (SeatView s in v.seats)
            {
                Texture2D tex = _art != null ? _art.HeroCard(s.className, out _) : null;
                RectTransform hr = UiKit.Rect("Héros " + s.className, _phase);
                Place(hr, hx, cur.y - 128f, 46, 72);
                hr.localEulerAngles = new Vector3(0, 0, (hx - cur.x) * -0.12f);
                var ri = hr.gameObject.AddComponent<RawImage>();
                ri.texture = tex;
                ri.raycastTarget = false;
                UiKit.InkOutline(hr.gameObject, 2f);
                hx += 48f;
            }

            int n = v.pathOptions.Count;
            for (int i = 0; i < n; i++)
            {
                OptionView o = v.pathOptions[i];
                Vector2 p = new Vector2(880f, 568f + (i - (n - 1) * 0.5f) * Mathf.Min(260f, 640f / Mathf.Max(1, n - 1)));
                DotsStage(cur, p, v.pathPending ? UiKit.Ochre : UiKit.Ink, v.pathPending ? 13f : 8f);
                // Le reste du chapitre : de l'encre, vers le gardien.
                Vector2 mid = new Vector2(1290f, p.y + (p.y < 568f ? -60f : 60f));
                DotsStage(p, mid, UiKit.Ink, 7f);
                DotsStage(mid, boss, UiKit.Ink, 7f);
                MapNode(mid, "picto_inconnu", "", UiKit.Cream, 84f);
                if (v.pathPending)
                {
                    Image rays = Img(_phase, "orbe_energie", "Rayons");
                    Place(rays.rectTransform, p.x, p.y, 196, 196);
                    _spinners.Add(rays.rectTransform);
                }
                Image step = MapNode(p, MapPicto(o.label), Caps(o.label), UiKit.Cream, 118f, v.pathPending ? 52f : 26f);
                if (v.pathPending)
                {
                    int idx = o.index;
                    MakeClickable(step, () => Emit(PlayerIntent.Of(v.playerId, IntentKind.ChoosePath, idx)));
                    _hoverables.Add((step.rectTransform, 1f, null));
                }
            }
            Image eye = MapNode(boss, "picto_oeil", "GARDIEN", UiKit.Red, 150f);

            int votes = v.seats.Count(s => s.ready);
            RectTransform box = PaperPanel(_phase, 405, 226, 590, 88);
            TextMeshProUGUI vt = Txt(box, v.pathPending ? "CHOISISSEZ LE CHEMIN" : "TON VOTE EST ENVOYÉ", 25, UiKit.Ink, true, TextAlignmentOptions.Center, 6);
            Local(vt.rectTransform, 0, -16, 560, 36);
            TextMeshProUGUI vs = Txt(box, "Chacun vote. En cas d'égalité, le sort décide.   Votes : " + votes + " / " + v.seats.Count, 17, UiKit.Ink, false);
            Local(vs.rectTransform, 0, 20, 560, 28);
        }

        private readonly List<RectTransform> _spinners = new List<RectTransform>();

        private Image MapNode(Vector2 p, string picto, string label, Color fill, float size, float labelDy = 26f)
        {
            Image node = Img(_phase, "pastille_nombre", "Étape " + label);
            Place(node.rectTransform, p.x, p.y, size, size);
            node.color = fill;
            Image pic = Img(node.transform, picto, "Picto");
            Local(pic.rectTransform, 0, 0, size * 0.62f, size * 0.62f);
            if (fill == UiKit.Red) pic.color = UiKit.Cream;
            if (label.Length > 0)
            {
                TextMeshProUGUI t = Txt(_phase, label, 17, UiKit.Ink, true, TextAlignmentOptions.Top, 3);
                Place(t.rectTransform, p.x, p.y + size * 0.5f + labelDy, 330, 44);
                t.textWrappingMode = TextWrappingModes.Normal;
            }
            return node;
        }

        private void DotsStage(Vector2 a, Vector2 b, Color color, float size)
        {
            float len = (b - a).magnitude;
            int n = Mathf.Max(2, Mathf.FloorToInt(len / (size * 2.1f)));
            Vector2 c = (a + b) * 0.5f + new Vector2(0f, -Mathf.Min(60f, len * 0.08f));
            for (int i = 1; i < n; i++)
            {
                Vector2 p = Bez(a, c, b, i / (float)n);
                Image d = Img(_phase, "visee_point", "Pointillé");
                d.color = color;
                Place(d.rectTransform, p.x, p.y, size, size);
            }
        }

        private static string MapPicto(string label)
        {
            string l = (label ?? "").ToLowerInvariant();
            if (l.Contains("boss") || l.Contains("gardien")) return "picto_oeil";
            if (l.Contains("élite") || l.Contains("elite")) return "picto_crane";
            if (l.Contains("camp") || l.Contains("hôtel") || l.Contains("hotel")) return "picto_coeur";
            if (l.Contains("combat")) return "picto_epee";
            return "picto_inconnu";
        }

        private void Frame(RectTransform panel, float w, float h, float th)
        {
            void Line(float x, float y, float lw, float lh)
            {
                Image im = Img(panel, "__aucun", "Filet");
                im.sprite = null; im.color = UiKit.Ink;
                Local(im.rectTransform, x, y, lw, lh);
            }
            Line(0, -h * 0.5f, w, th); Line(0, h * 0.5f, w, th);
            Line(-w * 0.5f, 0, th, h); Line(w * 0.5f, 0, th, h);
        }

        private void Dots(RectTransform panel, Vector2 a, Vector2 b, Color color)
        {
            float len = (b - a).magnitude;
            int n = Mathf.Max(2, Mathf.FloorToInt(len / 26f));
            Vector2 c = (a + b) * 0.5f + new Vector2(0f, -40f);
            for (int i = 1; i < n; i++)
            {
                Vector2 p = Bez(a, c, b, i / (float)n);
                Image d = Img(panel, "__aucun", "Pointillé");
                d.sprite = null; d.color = color;
                Local(d.rectTransform, p.x, p.y, 10, 10);
                d.rectTransform.localEulerAngles = new Vector3(0, 0, 45);
            }
        }

        private void TickPhase(float now, float st)
        {
            TickUpgrades(now);
            TickChiefReads(now); // le décompte de la boule attend un Chef qui lit encore (CombatScreen.Grid.cs)
            foreach (RectTransform r in _spinners) if (r != null) r.localEulerAngles = new Vector3(0, 0, -now * 9f); // tourne sans à-coups
            if (_hoverables.Count == 0) return;
            Vector2 m = MouseMock();
            foreach (var h in _hoverables)
            {
                if (h.rt == null) continue;
                Vector2 c = new Vector2(h.rt.anchoredPosition.x, -h.rt.anchoredPosition.y);
                Vector2 size = h.rt.sizeDelta * h.baseScale;
                bool inMapPanel = h.rt.parent != _phase;
                bool over;
                if (inMapPanel)
                {
                    // Étapes de la carte : repère du panneau (centré en 960, 560).
                    Vector2 pc = new Vector2(960f + h.rt.anchoredPosition.x, 560f - h.rt.anchoredPosition.y);
                    over = (m - pc).magnitude < h.rt.sizeDelta.x * 0.5f;
                }
                else over = Mathf.Abs(m.x - c.x) <= size.x * 0.5f && Mathf.Abs(m.y - c.y) <= size.y * 0.5f;
                float target = h.baseScale * (over ? 1.1f : 1f);
                float s = Mathf.Lerp(h.rt.localScale.x, target, Application.isPlaying ? 0.3f : 1f);
                h.rt.localScale = new Vector3(s, s, 1f);
                h.rt.localEulerAngles = new Vector3(0, 0, Mathf.Sin(now * 1.3f + c.x * 0.01f) * (over ? 0.5f : 0.3f)); // balancement lent, chacune à son rythme
                if (h.glow != null && h.glow.gameObject.activeSelf != over) h.glow.gameObject.SetActive(over);
                if (over && !inMapPanel) h.rt.SetAsLastSibling();
            }
        }

        // ------------------------------------------------------------------ outils de capture

        /// <summary>Décale l'horloge de l'écran (captures hors Play : laisser finir les vols de cartes).</summary>
        public void AdvanceClock(float seconds) { _timeShift += seconds; Tick(); }

        /// <summary>Survole la carte de rang i de la main (captures).</summary>
        public void DebugHover(int index)
        {
            _hover = index >= 0 && index < _handOrder.Count ? _handOrder[index] : null;
            if (_hover != null) { HandTarget(_hover, out Vector2 p, out _, out _); SimulatedPointer = p; }
            else SimulatedPointer = null; // DebugHover(-1) rend la vraie souris : la souris simulée restait sur la carte, et toutes les bulles de survol
                                          // suivantes la suivaient (lot TR, 4e passage du 13 déc. : bulle « Gage » de la main au lieu de la pastille)
        }

        /// <summary>Commence la visée avec la carte de rang i, la souris en (x, y) (captures).</summary>
        public bool DebugAim(int index, Vector2 pointer)
        {
            if (index < 0 || index >= _handOrder.Count) return false;
            CardW c = _handOrder[index];
            if (!NeedsTarget(c.data)) return false;
            _aimCard = c;
            _aimByClick = true;
            DebugAimWho = "essai DebugAim " + Time.frameCount;
            SimulatedPointer = pointer;
            _aimHover = HitUnit(pointer, c.data.validTargets);
            return true;
        }

        /// <summary>Rang de la première carte jouable qui demande une cible, ou -1.</summary>
        public int FirstTargetedCard()
        {
            for (int i = 0; i < _handOrder.Count; i++) if (_handOrder[i].data.playable && NeedsTarget(_handOrder[i].data)) return i;
            return -1;
        }

        /// <summary>Centre (toile 1920 × 1080) de l'unité, pour viser en capture.</summary>
        public Vector2 UnitCenter(int id) => _unitsById.TryGetValue(id, out UnitW uw) ? uw.center : new Vector2(1400, 400);

        /// <summary>Joue la carte de rang i comme le ferait la souris (vol au centre, puis l'hôte décide).</summary>
        public bool DebugPlay(int index, int target)
        {
            if (index < 0 || index >= _handOrder.Count || !_handOrder[index].data.playable) return false;
            PlayCard(_handOrder[index], target);
            return true;
        }

        /// <summary>La main affichée (lecture seule, captures).</summary>
        public IReadOnlyList<CardView> HandShown => _handOrder.Select(c => c.data).ToList();

        public void DebugClear() { CancelAim(); _hover = null; SimulatedPointer = null; }
        public void DebugMenu(bool open) { if (open) ShowMenuPopup(); else ClosePopup(); }

        /// <summary>Ferme le compte rendu affiché, comme le bouton « Compris » (captures).</summary>
        public void DebugDismissNotice()
        {
            if (_v != null && _v.hasFlow && _v.flow != null) { _noticeSeen[_v.playerId] = _v.flow.notice.id; _upgradeSeen[_v.playerId] = LastUpgrade(_v.flow); }
            ClearNotice();
            DebugCloseMemory();
        }
    }
}
