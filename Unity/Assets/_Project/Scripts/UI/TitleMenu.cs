using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Écran de démarrage, choix de la partie, choix du personnage (Docs/maquette-vfx/README.md, « Écran de démarrage… ») :
    /// la construction des menus des jeux de deck du genre, dans notre trait. Une scène plein écran, des mots sans cadres,
    /// des panneaux debout, des languettes au bord, la fiche du héros sur un panneau sombre.
    /// </summary>
    public sealed partial class TitleMenu : MonoBehaviour
    {
        public const float StageW = 1920f, StageH = 1080f;

        /// <summary>Partie seul : courte ou complète, et la classe choisie (les trois autres sont des robots).</summary>
        public event Action<bool, string> SoloChosen;
        public event Action CreateTable, JoinTable;

        private enum Page { Title, Mode, Table, Hero, Settings, Discord, Cover, Notes, Credits, Cheats }

        private GreyboxArt _art;
        private Camera _cam;
        private RectTransform _root, _stage, _scene, _page;
        private Image _veil, _pupil;
        private readonly List<(RawImage img, Material mat, int idle)> _flips = new List<(RawImage, Material, int)>();
        private Page _current = Page.Title, _settingsFrom = Page.Title;
        private int _sel = 0, _hoverPanel = -1;
        private bool _full = true;
        private string _cls = "rat", _shownCls = "rat";
        private string _peek; // un héros caché cliqué : sa carte retournée reste montrée tant qu'on ne survole pas un autre héros
        private bool _picked;
        private float _nextBlink, _blinkUntil;
        /// <summary>Les jouets de l'accueil (Loïc, 9 déc. : « des éléments cliquables purement décoratifs ») : les quatre cartes au pied de l'échelle
        /// sautent quand on les clique, et l'œil cligne quand on le touche. Rien d'autre ne se passe.</summary>
        private readonly List<(RectTransform rt, float x, float y)> _footCards = new List<(RectTransform, float, float)>();
        private readonly float[] _footHopAt = { -10f, -10f, -10f, -10f, -10f, -10f };
        /// <summary>Les cartes au pied de l'échelle : les quatre héros d'entrée de part et d'autre, puis les héros débloqués sur cette
        /// machine (Loïc, 18 décembre : « quand on débloque des héros, il faut les ajouter ici dans le menu ») : le Poisson à gauche du Rat,
        /// le Chien à droite du Serpent, au même écart que les autres (14 px), entre la pliure du Livre et la ligne de marge.</summary>
        private static readonly float[] FootX = { 1160f, 1266f, 1594f, 1700f, 1054f, 1806f };
        private static readonly float[] FootTilt = { 1.5f, -1f, 2f, -1.5f, -1.5f, 1f };
        private Transform _footHost;
        private string _footKey = "";
        /// <summary>Pour le test : cartes posées au pied de l'échelle.</summary>
        public int DebugFootCards;
        private float _cardIn = -10f;
        private RawImage _lavisA, _lavisB;
        private float _lavisAt = -10f;
        private ArcanaCatalog _cat;
        private Vector2? _simPointer;
        private bool _simClick;

        // éléments de page à animer
        private readonly List<(TextMeshProUGUI t, Image left, Image right, float y)> _words = new List<(TextMeshProUGUI, Image, Image, float)>();
        private readonly List<Image> _wordLines = new List<Image>();
        private int _wordLineSel = -1; private float _wordLineAt;
        private readonly List<(RectTransform rt, Image im, float x, float y)> _panels = new List<(RectTransform, Image, float, float)>();
        private readonly List<(RectTransform rt, string cls)> _thumbs = new List<(RectTransform, string)>();
        private RectTransform _bigCard;
        private Image _okTab;

        /// <summary>Les quatre héros d'entrée, puis les deux à débloquer (Profile.Open dit s'ils sont jouables sur cette machine).</summary>
        private static readonly string[] Classes = { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" };
        /// <summary>Pour le test : vignettes posées, dont verrouillées ; la fiche montrée est-elle celle d'un héros verrouillé.</summary>
        public int DebugThumbs, DebugLockedThumbs;
        public bool DebugShownLocked;
        public string DebugShownClass => _shownCls;
        private const string CheatWord = "CODES DE TRICHE";
        /// <summary>Les choix de l'accueil ; QUITTER toujours en dernier (TitleMenu.Tear.cs). « CODES DE TRICHE » n'est là que si CheatMenu, et pas à la
        /// hauteur de RÉGLAGES : ses deux yeux toucheraient l'enseigne HOTEL.</summary>
        private static readonly string[] TitleWords = CheatMenu
            ? new[] { "JOUER SEUL", "JOUER À PLUSIEURS", "COLLECTION", CheatWord, "RÉGLAGES", "QUITTER" }
            : new[] { "JOUER SEUL", "JOUER À PLUSIEURS", "COLLECTION", "RÉGLAGES", "QUITTER" };
        private static readonly float[] TitleY = { 558f, 620f, 682f, 744f, 806f, 868f };
        private static readonly Color Veil = new Color(0.114f, 0.102f, 0.137f, 0.7f);
        private static readonly Color HpRed = UiKit.Hex(0xe8573f);

        // ------------------------------------------------------------------ construction

        public void Build(Camera cam, GreyboxArt art)
        {
            _cam = cam;
            _art = art;
            try { _cat = ArcanaContent.Build(); } catch (Exception e) { Debug.LogException(e); }
            SoundSettings.Load();
            // confort (21 décembre) : le choix du héros s'ouvre sur le dernier joué (s'il est toujours débloqué), plus toujours sur le Rat.
            // Pas pendant un essai « -deck- » : les tests attendent le Rat.
            bool testRun = false;
            foreach (string arg in Environment.GetCommandLineArgs()) if (arg != null && arg.StartsWith("-deck-", StringComparison.Ordinal)) testRun = true;
            string last = PlayerPrefs.GetString("derniere_classe", "rat");
            if (!testRun && Array.IndexOf(Classes, last) >= 0 && Profile.Open(last)) { _cls = last; _shownCls = last; }

            var go = new GameObject("Écran de démarrage", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            if (cam != null) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 4f; }
            else canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(StageW, StageH);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.gameObject.AddComponent<ScalerFit>();
            go.AddComponent<GraphicRaycaster>();
            _root = (RectTransform)go.transform;

            _stage = UiKit.Rect("Toile 1920x1080", _root);
            _stage.anchorMin = _stage.anchorMax = new Vector2(0.5f, 0.5f);
            _stage.pivot = new Vector2(0.5f, 0.5f);
            _stage.sizeDelta = new Vector2(StageW, StageH);

            // Le lavis de la classe (choix du personnage) sous la scène.
            _lavisA = Raw(_stage, "Lavis", null); Stretch(_lavisA.rectTransform);
            _lavisB = Raw(_stage, "Lavis (fondu)", null); Stretch(_lavisB.rectTransform);
            _lavisA.enabled = _lavisB.enabled = false;

            BuildBookBack(); // la table sous le Livre (TitleMenu.Book.cs)
            _scene = UiKit.Rect("Scène", SceneParent); Stretch(_scene); // avec le Livre : dans sa découpe (TitleMenu.Book.cs)
            BuildScene();
            BuildBookFront(); // le cadre du livre ouvert, puis le livre fermé
            _veil = Img(_stage, null, "Voile");
            Stretch(_veil.rectTransform);
            _veil.color = Veil;
            _page = UiKit.Rect("Page", _stage); Stretch(_page);
            PageFadeGroup();
            _nextBlink = Time.time + 3f;
            MusicPlayer.Set("menu");
            if (!DiscordAtLaunch() && NotesAtLaunch()) OpenNotes(true); else Show(DiscordAtLaunch() ? Page.Discord : Page.Title);
            Fit();
        }

        public void SetVisible(bool on) { if (_root != null) _root.gameObject.SetActive(on); }
        public bool Visible => _root != null && _root.gameObject.activeSelf;

        private void Fit()
        {
            Rect r = _root.rect;
            if (r.width < 1f || r.height < 1f) return;
            float s = Mathf.Min(r.width / StageW, r.height / StageH);
            _stage.localScale = new Vector3(s, s, 1f);
        }

        /// <summary>La phrase sous le titre (Loïc, 12 décembre : « j'aime pas la phrase il reste toujours un reste, trouve mieux »).</summary>
        public const string Tagline = "Quatre montent au Paradis. L'un d'eux ment.";

        /// <summary>La scène de l'écran de démarrage : l'horizon, l'enseigne, l'échelle jusque dans l'œil, la pupille, les quatre héros.</summary>
        private void BuildScene()
        {
            Texture2D fond = DecorTex("fond_titre");
            Transform host = BookImageHost(); // dans le Livre, l'image est réduite à la place des deux pages
            if (fond != null)
            {
                RawImage f = Raw(host, "Fond du titre", fond); Stretch(f.rectTransform);
                // le fond est peint (12 décembre : le petit matin sur les blés) : un peu de pollen passe dans la lumière, comme en combat
                if (CombatScreen.AmbienceOn) BackdropLife.Make(f.rectTransform, Resources.Load<Sprite>("Ui/fond_grain"), Resources.Load<Sprite>("Ui/fond_eclat"), "ch1_titre");
            }
            _pupil = Img(host, "titre_pupille", "Pupille");
            Place(_pupil.rectTransform, 1470, 214, 88, 88);
            _footHost = host;
            _footCards.Clear(); _footKey = "";
            SyncFootCards();
            BuildSnail(host); // l'escargot des marges sur l'horizon de la page de gauche (TitleMenu.Snail.cs)
            BuildFly(host);   // la mouche qui tourne autour de l'œil quand la souris dort (TitleMenu.Fly.cs)
            BuildTear(host); // l'œil pleure quand QUITTER est choisi (TitleMenu.Tear.cs)
            BuildHotelSign(host); // le E de l'enseigne HOTEL qui se rallume en grésillant (TitleMenu.HotelSign.cs)
        }

        /// <summary>Pose au pied de l'échelle une carte par héros jouable sur cette machine ; refait la rangée quand un héros vient d'être débloqué.</summary>
        private void SyncFootCards()
        {
            if (_footHost == null) return;
            string key = "";
            foreach (string cls in Classes) if (Profile.Open(cls)) key += cls + ",";
            if (key == _footKey) return;
            bool on = _footCards.Count == 0 || _footCards[0].rt == null || _footCards[0].rt.gameObject.activeSelf;
            foreach (var fc in _footCards)
            {
                if (fc.rt == null) continue;
                Transform gone = fc.rt;
                _flips.RemoveAll(f => f.img == null || f.img.transform.IsChildOf(gone));   // leurs planches animées partent avec elles
                Destroy(fc.rt.gameObject);
            }
            _footCards.Clear(); _footKey = key;
            int at = _pupil != null ? _pupil.transform.GetSiblingIndex() + 1 : -1;
            for (int i = 0; i < Classes.Length && i < FootX.Length; i++)
            {
                if (!Profile.Open(Classes[i])) continue;
                RectTransform rt = HeroCard(_footHost, Classes[i], FootX[i], 902f - 72f, 92f, FootTilt[i]);
                if (at >= 0) rt.SetSiblingIndex(at++);   // juste devant le fond et la pupille, comme les quatre premières
                rt.gameObject.SetActive(on);
                _footCards.Add((rt, FootX[i], 902f - 72f));
            }
            DebugFootCards = _footCards.Count;
        }

        // ------------------------------------------------------------------ pages

        private void Show(Page p)
        {
            if (p == Page.Title && _hasBook && !_bookOpen) p = Page.Cover; // le Livre est fermé : on est devant sa couverture
            if (p == Page.Settings && _current != Page.Settings && _current != Page.Credits) _settingsFrom = _current;   // retour des crédits : RETOUR des Réglages ramène toujours d'où l'on venait
            _redraw = _current == p;   // la même page redessinée (un réglage cliqué) : sa feuille ne revient pas en glissant
            _current = p;
            UiKit.Clear(_page);
            _words.Clear(); _wordLines.Clear(); _climbers.Clear(); ClearTablePics(); _wordLineSel = -1; _panels.Clear(); _thumbs.Clear(); _bigCard = null; _ficheInk = null; _ficheMedal = null; _okTab = null; _randomTile = null;
            _flips.RemoveAll(f => f.img == null);
            for (int i = _flips.Count - 1; i >= 0; i--) if (_flips[i].img.transform.IsChildOf(_page)) _flips.RemoveAt(i);
            _hoverPanel = -1;
            SyncBook(p);
            _veil.gameObject.SetActive(p == Page.Mode || p == Page.Table || p == Page.Settings || p == Page.Discord || p == Page.Notes || p == Page.Credits || p == Page.Cheats);
            _lavisA.enabled = p == Page.Hero;
            _lavisB.enabled = false;
            switch (p)
            {
                case Page.Title: DrawTitle(); ResumeSlip(false); break;
                case Page.Cover: DrawCover(); break;
                case Page.Mode: DrawPanels(new[] { "PARTIE COURTE", "PARTIE COMPLÈTE" },
                    new[] { "Deux chapitres :\nL'Échelle, puis Salem.\nPour découvrir.", "Six chapitres, de\nL'Échelle jusqu'à Salem." },
                    new[] { 2, 6 }, new[] { true, true }); break;
                case Page.Table: DrawPanels(new[] { "CRÉER UNE TABLE", "REJOINDRE UNE TABLE" },
                    new[] { "Tu ouvres une table\net tu donnes le code\naux autres.", "Tu tapes le code\nqu'on t'a donné." },
                    new[] { 0, 0 }, new[] { true, true }); DiscordReminder(); ResumeSlip(true); break;
                case Page.Hero: DrawHero(); break;
                case Page.Settings: DrawSettings(); break;
                case Page.Discord: DrawDiscord(); break;
                case Page.Notes: DrawNotes(); break;
                case Page.Credits: DrawCredits(); break;
                case Page.Cheats: DrawCheats(); break;
            }
            SyncNameHolder(p);
        }

        // ------------------------------------------------------------------ le message du lancement
        // Demande de Loïc du 8 décembre : « ajoute un message au début du jeu qui dit qu'il faut être en vocal sur Discord pour jouer ».
        // Une feuille au lancement, une fois par ouverture du jeu ; un rappel sous les deux panneaux de « Jouer à plusieurs ».

        private static bool _discordSeen;
        /// <summary>Pour le test : la feuille « vocal sur Discord » est à l'écran.</summary>
        public bool DebugDiscordShown => _current == Page.Discord;
        public const string DiscordTitle = "POUR JOUER, IL FAUT ÊTRE\nEN VOCAL SUR DISCORD";
        public const string DiscordText = "Avant de lancer une partie, retrouve les autres joueurs\ndans un salon vocal Discord.\nIci tout se décide à voix haute :\non vote, on se soupçonne, on ment.";

        /// <summary>Au lancement seulement, et jamais pendant un test ou une série de captures (lancés avec un argument « -deck-… »).</summary>
        private static bool DiscordAtLaunch()
        {
            if (_discordSeen) return false;
            foreach (string a in Environment.GetCommandLineArgs()) if (a != null && a.StartsWith("-deck-", StringComparison.Ordinal)) return false;
            return true;
        }

        private void DrawDiscord()
        {
            _discordSeen = true;
            RectTransform panel = Sheet("Vocal sur Discord", "feuille_avis", 960f, 540f, 900f, 600f);
            Image ic = Img(panel, "picto_casque", "Casque");
            Local(ic.rectTransform, 0, -208, 124, 124);
            if (ic.sprite == null) ic.enabled = false;
            TextMeshProUGUI title = Txt(panel, DiscordTitle, 36, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
            title.lineSpacing = 6f;
            Local(title.rectTransform, 0, -84, 820, 110);
            TextMeshProUGUI tx = Txt(panel, DiscordText, 24, UiKit.Ink, false);
            tx.textWrappingMode = TextWrappingModes.Normal;
            tx.lineSpacing = 6f;
            tx.enableAutoSizing = true; tx.fontSizeMin = 18; tx.fontSizeMax = 24;
            Local(tx.rectTransform, 0, 52, 760, 150);
            Image ok = Img(panel, "bouton_jaune", "C'est compris");
            Local(ok.rectTransform, 0, 214, 320, 84);
            if (ok.sprite == null) { ok.color = UiKit.Ochre; UiKit.InkOutline(ok.gameObject, 4f); }
            TextMeshProUGUI ot = Txt(ok.rectTransform, "C'EST COMPRIS", 24, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
            Stretch(ot.rectTransform);
            Clickable(ok, CloseDiscord);
        }

        private void CloseDiscord()
        {
            if (_current != Page.Discord) return;
            Sfx.Play("clic");
            if (NotesAtLaunch()) OpenNotes(true); else Show(Page.Title);   // puis, une fois par bêta, les notes de mise à jour
        }

        /// <summary>Le rappel, sur une étiquette de papier sous les deux panneaux de « Jouer à plusieurs ».</summary>
        private void DiscordReminder()
        {
            Image tag = Img(_page, null, "Rappel vocal"); tag.color = UiKit.Cream;
            Place(tag.rectTransform, 960, 916, 760, 48);
            UiKit.InkOutline(tag.gameObject, 3f);
            Image ic = Img(tag.rectTransform, "picto_casque", "Casque");
            Local(ic.rectTransform, -346, 0, 38, 38);
            if (ic.sprite == null) ic.enabled = false;
            TextMeshProUGUI t = Txt(tag.rectTransform, "Avant de lancer la partie, retrouvez-vous en vocal sur Discord.", 21, UiKit.Ink, false);
            Local(t.rectTransform, 22, 0, 680, 40);
        }

        /// <summary>Le tampon de version (Resources/build.txt, écrit juste avant chaque build) : tout le monde doit avoir le même pour jouer ensemble.</summary>
        public static string BuildStampText()
        {
            TextAsset t = Resources.Load<TextAsset>("build");
            return t != null && !string.IsNullOrWhiteSpace(t.text) ? t.text.Trim() : "sans tampon";
        }

        private void DrawTitle()
        {
            // dans le Livre, le titre et les choix tiennent sur la page de gauche (rien ne passe sur le pli)
            float x = MenuX;
            // la lumière de bougie sur le Livre ouvert (comme sur la fiche du héros, revue PC 24 : coins plus chauds, textes intacts) ;
            // plus douce ici : le fond est déjà peint
            if (_hasBook) { Image lv = LightVeil.Add(_page, new Vector4(0.5f, 0.55f, 0.85f, 0.7f), 0.6f); if (lv != null) lv.transform.SetAsFirstSibling(); }
            // le logo imprimé (20 décembre : lettrine rouge des cartes + capitales d'imprimerie, Resources/Ui/logo_titre, Docs/maquette-vfx/logo.js) ;
            // sans lui, l'ancien titre tapé
            Image logo = Img(_page, "logo_titre", "Logo");
            if (logo.sprite != null) Place(logo.rectTransform, x, _hasBook ? 302 : 322, _hasBook ? 840 : 1100, _hasBook ? 202 : 264);
            else
            {
                Destroy(logo.gameObject);
                TextMeshProUGUI title = Txt(_page, "MELCHISEDEC", _hasBook ? 76 : 100, UiKit.Ink, true, TextAlignmentOptions.Center, _hasBook ? 8 : 10);
                Place(title.rectTransform, x, _hasBook ? 310 : 330, _hasBook ? 840 : 1200, 130);
            }
            float ly = _hasBook ? 396f : 416f;
            // deux traits tremblés à la plume (notes_trait) plutôt que deux rectangles nets
            Image l1 = Img(_page, "notes_trait", "Trait"), l2 = Img(_page, "notes_trait", "Trait");
            foreach ((Image l, float dx) in new[] { (l1, -235f), (l2, 235f) })
            {
                if (l.sprite != null) Place(l.rectTransform, x + dx, ly, 310, 9);
                else { l.color = UiKit.Ink; Place(l.rectTransform, x + dx, ly, 310, 4); }
            }
            Image eye = Img(_page, "picto_oeil", "Œil"); Place(eye.rectTransform, x, ly, 80, 52);
            TextMeshProUGUI sub = Txt(_page, Tagline, 27, UiKit.Ink, false);
            Place(sub.rectTransform, x, _hasBook ? 448 : 470, _hasBook ? 820 : 900, 40);
            for (int i = 0; i < TitleWords.Length; i++)
            {
                TextMeshProUGUI w = Txt(_page, TitleWords[i], 34, UiKit.Ink, true, TextAlignmentOptions.Center, 4);
                Place(w.rectTransform, x, WordY(i), 700, 56);
                Image a = Img(_page, "picto_oeil", "Œil gauche"), b = Img(_page, "picto_oeil", "Œil droit");
                a.rectTransform.sizeDelta = b.rectTransform.sizeDelta = new Vector2(46, 30);
                a.enabled = b.enabled = false;
                _words.Add((w, a, b, WordY(i)));
                // le trait de plume qui se trace sous le mot choisi (polir, 21 décembre)
                Image ul = Img(_page, "notes_trait", "Trait sous le mot");
                if (ul.sprite == null) ul.color = UiKit.Red;
                ul.rectTransform.anchorMin = ul.rectTransform.anchorMax = new Vector2(0f, 1f);
                ul.rectTransform.pivot = new Vector2(0f, 0.5f);
                ul.enabled = false;
                _wordLines.Add(ul);
            }
            DrawIdentity(UiKit.Ink, _hasBook ? new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.9f) : UiKit.Muted, !_hasBook);
            SalemWelcome();
        }

        /// <summary>Premier lancement : Salem se présente et dit par où commencer (SalemGuide.cs). « COMPRIS » ou « NE PLUS M'AIDER » le range.</summary>
        private void SalemWelcome()
        {
            SalemGuide.Tip tip = SalemGuide.Get("accueil");
            if (tip == null || !SalemGuide.Enabled || SalemGuide.Seen(tip.key)) return;
            RectTransform bubble = null;
            void Close() { if (bubble != null) Destroy(bubble.gameObject); if (_hasBook && _current == Page.Title) FootCards(true); }
            bubble = SalemGuide.Build(_page, _art, tip, () => { SalemGuide.MarkSeen(tip.key); Close(); }, () => { SalemGuide.Wanted = false; Close(); }, out float h);
            SalemGuide.Place(bubble, tip, h, StageW, StageH);
            // Dans le Livre, la bulle (x 1080 à 1800, y 640 à 872) tombe sur les quatre cartes au pied de l'échelle : Salem prend leur
            // place le temps de parler, elles reviennent quand on range la bulle (capture du 12 décembre).
            if (_hasBook) FootCards(false);
        }

        private void DrawPanels(string[] titles, string[] texts, int[] dots, bool[] on)
        {
            { Image lv = LightVeil.Add(_page, new Vector4(0.5f, 0.5f, 0.8f, 0.8f), 0.7f); if (lv != null) lv.transform.SetAsFirstSibling(); } // bougie sur les deux panneaux
            float[] xs = { 540f, 1000f };
            for (int i = 0; i < 2; i++)
            {
                RectTransform p = UiKit.Rect("Panneau " + titles[i], _page);
                PlaceTL(p, xs[i], 222, 380, 620);
                Image im = Img(p, "panneau_mode", "Fond");
                Local(im.rectTransform, 0, 0, 400, 640);
                if (im.sprite == null) im.color = UiKit.Cream;
                TextMeshProUGUI t = Txt(p, titles[i], 28, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
                Local(t.rectTransform, 0, 58 - 310, 336, 44);
                t.enableAutoSizing = true; t.fontSizeMin = 20f; t.fontSizeMax = 28f; // « REJOINDRE UNE TABLE » débordait du panneau
                RectTransform pic = UiKit.Rect("Image", p);
                Local(pic, 0, 104 + 140 - 310, 300, 280);
                Image frame = Img(pic, "panneau_mode_image", "Cadre");
                Local(frame.rectTransform, 0, 0, 320, 300);
                if (dots[i] > 0) Ladder(pic, dots[i]);
                else if (!TablePicture(pic, i))
                {
                    Image ic = Img(pic, i == 0 ? "picto_couronne" : "picto_main", "Picto");
                    Local(ic.rectTransform, 0, 0, 150, 150);
                }
                TextMeshProUGUI tx = Txt(p, texts[i], 23, UiKit.Ink, false, TextAlignmentOptions.Top);
                tx.textWrappingMode = TextWrappingModes.Normal;
                tx.lineSpacing = 4f;
                // juste sous le cadre du dessin (il laissait un grand vide au milieu de la feuille), un filet entre les deux
                Local(tx.rectTransform, 0, 128 + 80, 320, 160);
                Image rule = Img(p, "notes_trait", "Filet");
                if (rule.sprite != null) { rule.color = new Color(1f, 1f, 1f, 0.55f); Local(rule.rectTransform, 0, 108, 220, 8); } else rule.enabled = false;
                if (!on[i]) { foreach (Graphic g in p.GetComponentsInChildren<Graphic>()) g.color *= new Color(1, 1, 1, 0.45f); }
                _panels.Add((p, im, xs[i] + 190f, 222f + 310f));
            }
            BackTab();
        }

        /// <summary>« Jouer à plusieurs » (20 décembre, « des plus beaux menus ») : au lieu d'un picto seul, une petite scène dans le cadre.
        /// CRÉER : la couronne de l'hôte au-dessus des quatre héros en éventail ; REJOINDRE : l'enveloppe cachetée et le carton du code.
        /// Faux si les dessins manquent (l'ancien picto reste).</summary>
        private bool TablePicture(RectTransform pic, int i)
        {
            if (_art == null) return false;
            if (i == 0)
            {
                Texture2D[] heroes = { _art.rat, _art.crapaud, _art.hibou, _art.serpent };
                foreach (Texture2D t in heroes) if (t == null) return false;
                float[] rot = { 16f, 5f, -5f, -16f }, dx = { -84f, -29f, 29f, 84f }, dy = { 44f, 30f, 30f, 44f };
                for (int k = 0; k < 4; k++)
                {
                    RectTransform holder = UiKit.Rect("Héros " + k, pic);
                    Local(holder, dx[k], dy[k], 78, 122);
                    holder.localEulerAngles = new Vector3(0, 0, rot[k]);
                    Image shade = Img(holder, null, "Ombre"); shade.color = new Color(0.03f, 0.02f, 0.01f, 0.25f); Local(shade.rectTransform, 3, 5, 78, 122);
                    RawImage card = Raw(holder, "Carte", heroes[k]); Stretch(card.rectTransform);
                    _tableFan.Add((holder, new Vector2(dx[k], dy[k]), rot[k]));
                }
                Image crown = Img(pic, "picto_couronne", "Couronne de l'hôte");
                Local(crown.rectTransform, 0, -86, 84, 84);
                _tableCrown = crown.rectTransform;
                return true;
            }
            Sprite env = _art.Ui("enveloppe"), tag = _art.Ui("carton_note");
            if (env == null || tag == null) return false;
            Image e = Img(pic, "enveloppe", "Enveloppe");
            Local(e.rectTransform, 0, -22, 220, 150);
            e.rectTransform.localEulerAngles = new Vector3(0, 0, -6f);
            _tableEnv = e.rectTransform;
            Image t2 = Img(pic, "carton_note", "Carton du code");
            Local(t2.rectTransform, 10, 86, 230, 54);
            t2.rectTransform.localEulerAngles = new Vector3(0, 0, 3f);
            TextMeshProUGUI code = Txt(t2.rectTransform, TableEmpty, 20, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
            Stretch(code.rectTransform);
            _tableCodeTxt = code;
            return true;
        }

        /// <summary>Autant de ronds que de chapitres, en montée ; le premier ocre ; un œil au sommet.</summary>
        private void Ladder(RectTransform pic, int n)
        {
            // remonté de 15 px (polir, 21 décembre) pour laisser sous chaque rond la place de son numéro de chapitre
            Vector2 a = new Vector2(-80, 90), b = new Vector2(80, -75);
            string[] roman = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII" };
            for (int k = 0; k < n; k++)
            {
                float t = n == 1 ? 0f : k / (float)(n - 1);
                Vector2 p = Vector2.Lerp(a, b, t);
                Image d = Img(pic, "pastille_nombre", "Chapitre " + (k + 1));
                d.color = k == 0 ? UiKit.Ochre : Color.white;
                Local(d.rectTransform, p.x, p.y, 30, 30);
                // le numéro du chapitre, petit, à l'encre pâle sous le rond (la Partie courte n'était qu'un grand carré vide à deux ronds)
                if (k < roman.Length)
                {
                    TextMeshProUGUI num = Txt(pic, roman[k], 14, new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.6f), true);
                    // le dernier à gauche de son rond : sous lui, la mini-carte arrivée en haut le toucherait
                    if (k == n - 1 && n > 1) Local(num.rectTransform, p.x - 30f, p.y, 40, 18);
                    else Local(num.rectTransform, p.x, p.y + 26f, 40, 18);
                }
                if (k < n - 1)
                {
                    // des pas réguliers (un tous les 14 px) entre le bord d'un rond et celui du suivant : trois points seulement
                    // laissaient un chemin troué sur la Partie courte, et des points cachés sous les ronds sur la complète
                    Vector2 q = Vector2.Lerp(a, b, (k + 1) / (float)(n - 1));
                    Vector2 dir = (q - p).normalized;
                    Vector2 p0 = p + dir * 21f, p1 = q - dir * 21f;
                    float len = Vector2.Distance(p0, p1);
                    int steps = Mathf.Max(1, Mathf.RoundToInt(len / 14f));
                    for (int s = 0; s <= steps; s++)
                    {
                        if (len < 6f && s > 0) break;
                        Vector2 m = len < 6f ? (p0 + p1) * 0.5f : Vector2.Lerp(p0, p1, s / (float)steps);
                        Image dot = Img(pic, null, "Pas"); dot.color = UiKit.Ink;
                        Local(dot.rectTransform, m.x, m.y, 4, 4);
                    }
                }
            }
            Image eye = Img(pic, "picto_oeil", "Œil"); Local(eye.rectTransform, b.x, b.y - 38, 46, 30);
            // le petit héros qui grimpe de chapitre en chapitre quand on survole le panneau (polir, 21 décembre)
            Texture2D hero = _art != null ? (_cls == "crapaud" ? _art.crapaud : _cls == "hibou" ? _art.hibou : _cls == "serpent" ? _art.serpent : _art.rat) : null;
            if (hero != null)
            {
                RectTransform tok = UiKit.Rect("Petit héros qui monte", pic);
                Local(tok, a.x - 38f, a.y, 30, 46);
                Image sh = Img(tok, null, "Ombre"); sh.color = new Color(0.03f, 0.02f, 0.01f, 0.25f); Local(sh.rectTransform, 2, 3, 30, 46);
                RawImage card = Raw(tok, "Carte", hero); Stretch(card.rectTransform);
                _climbers.Add((tok, a, b, n, _climbers.Count));
            }
        }

        private readonly List<(RectTransform tok, Vector2 a, Vector2 b, int n, int panel)> _climbers = new List<(RectTransform, Vector2, Vector2, int, int)>();
        private float _climbAt; private int _climbHover = -1;

        /// <summary>Panneau survolé : son petit héros saute de rond en rond (0,32 s par saut) jusqu'à l'œil, attend, et recommence ;
        /// les autres attendent sur le premier rond.</summary>
        private void TickClimbers(int hover)
        {
            foreach (var c in _climbers)
            {
                if (c.tok == null) continue;
                // au repos, debout à gauche du rond de départ (revue PC 27 : posé dessus, il cachait la moitié du rond doré)
                Vector2 rest = c.a + new Vector2(-38f, 30f);
                Vector2 pos = rest;
                float lift = 0f;
                if (c.panel == hover && c.n > 1)
                {
                    float hop = 0.32f, cycle = hop * (c.n - 1) + 0.9f;
                    float t = Mathf.Repeat(Time.time - _climbAt, cycle);
                    int k = Mathf.Min(c.n - 2, Mathf.FloorToInt(t / hop));
                    float f = t >= hop * (c.n - 1) ? 1f : (t - k * hop) / hop;
                    if (t >= hop * (c.n - 1)) k = c.n - 2;
                    Vector2 p0 = Vector2.Lerp(c.a, c.b, k / (float)(c.n - 1)), p1 = Vector2.Lerp(c.a, c.b, (k + 1) / (float)(c.n - 1));
                    // le dernier saut le pose à côté du dernier rond, à droite (revue PC 26 : debout dessus, il cachait l'œil rouge)
                    if (k + 1 == c.n - 1) p1 += new Vector2(40f, 30f);
                    if (k == 0) p0 = rest;
                    pos = Vector2.Lerp(p0, p1, f);
                    lift = Mathf.Sin(Mathf.PI * f) * 22f;
                }
                c.tok.anchoredPosition = new Vector2(pos.x, -(pos.y - 30f - lift));
            }
        }

        private void BackTab()
        {
            Image back = Img(_page, "languette_retour", "Retour");
            // devant le Livre ouvert, la languette descend sous l'horizon : à y 800 elle mordait sur le panneau « HOTEL » de la page
            Place(back.rectTransform, 95 - 10, _hasBook && _current != Page.Hero ? 956 : 800, 190, 120);
            if (back.sprite == null) back.color = UiKit.Red;
            Clickable(back, Back);
        }

        private float _ficheDx, _ficheDw;
        public float DebugHeroStyleSize; public int DebugHeroStyleLines;
        private CanvasGroup _ficheInk;
        private RectTransform _ficheMedal;
        private void TickHeroInk()
        {
            // le médaillon du don de naissance tourne très lentement, comme un soleil (polir, 21 décembre : moins austère)
            if (_ficheMedal != null) _ficheMedal.localEulerAngles = new Vector3(0, 0, -Time.time * 7f);
            if (_ficheInk == null) return;
            float e = Mathf.Clamp01((Time.time - _cardIn) / 0.3f);
            _ficheInk.alpha = 0.15f + 0.85f * e;
        }

        /// <summary>Les façons de jouer d'un héros, une par ligne, le nom en gras : « <b>La Pluie</b> : des Babioles… ». Les noms sont
        /// ceux de HeroClass.Mechanic (« La Pluie, Le Bonneteau, La Saisie ») ; s'ils ne se retrouvent pas dans le texte, le texte entier.</summary>
        private static List<string> HeroStyles(HeroClass hc) => hc == null ? new List<string>() : StyleLines(hc.Mechanic, hc.MechanicText);

        /// <summary>Même découpage pour la Collection (CombatScreen.MechanicNote).</summary>
        public static List<string> StyleLines(string mechanic, string txt)
        {
            var o = new List<string>();
            if (string.IsNullOrEmpty(txt)) return o;
            var at = new List<(int i, string n)>();
            if (!string.IsNullOrEmpty(mechanic))
                foreach (string raw in mechanic.Split(','))
                {
                    string n = raw.Trim(); if (n.Length == 0) continue;
                    int i = txt.IndexOf(n + " :", StringComparison.Ordinal);
                    if (i >= 0) at.Add((i, n));
                }
            at.Sort((x, y) => x.i.CompareTo(y.i));
            if (at.Count < 2 || at[0].i > 2)
            {
                // pas de noms de styles (le Poisson, le Chien) : une ligne par phrase
                foreach (string ph in System.Text.RegularExpressions.Regex.Split(txt, @"(?<=[.!?])\s+(?=[A-ZÀ-Ý])"))
                    if (ph.Trim().Length > 0) o.Add(ph.Trim());
                return o;
            }
            for (int k = 0; k < at.Count; k++)
            {
                int end = k + 1 < at.Count ? at[k + 1].i : txt.Length;
                string body = txt.Substring(at[k].i + at[k].n.Length, end - at[k].i - at[k].n.Length).Trim();
                o.Add("<b>" + at[k].n + "</b> " + body);
            }
            return o;
        }
        private void DrawHero()
        {
            string cls = _shownCls;
            bool locked = !Profile.Open(cls);
            // Un héros pas encore débloqué ne se montre pas du tout (Loïc, 9 décembre : « pour plus de mystère ») :
            // ni son nom, ni sa couleur de fond, ni son dessin, ni ce qui l'ouvre.
            if (!locked) SetLavis(cls); else if (_lavisA.texture == null) SetLavis("rat");
            HeroClass hc = _cat != null && _cat.Classes.TryGetValue(cls, out HeroClass h) ? h : null;
            int gold = new FlowOptions().StartGold;

            // La fiche du héros, refaite le 20 décembre (Loïc : « des plus beaux menus… que le jeu sorte de son aspect beta, amateur ») :
            // une feuille du Livre punaisée à côté de la grande carte (Resources/Ui/fiche_heros, Docs/maquette-vfx/fiche.js), écrite à l'encre.
            // À la table en ligne, le cadre TABLE (x 30 à 450) descend jusqu'à y 386 à quatre joueurs : la fiche, plus étroite (fiche_table),
            // passe à sa droite et finit avant la grande carte (x 1176). Seul, elle va de x 176 à 1116, y 100 à 780.
            bool atTable = _tableSeats != null;
            // une flaque de lumière chaude sur la table, sous la fiche et la carte (LightVeil : ombre sépia des bords, bougie qui tremble)
            Image veil = LightVeil.Add(_page, new Vector4(0.5f, 0.52f, 0.78f, 0.85f), 0.8f);
            if (veil != null) veil.transform.SetAsFirstSibling();
            float FX = atTable ? 466f : 176f, FY = 100f, FW = atTable ? 700f : 940f, FH = 680f;
            _ficheDx = FX - 176f; _ficheDw = 940f - FW;
            Image fiche = Img(_page, atTable ? "fiche_table" : "fiche_heros", "Fiche");
            if (fiche.sprite != null) PlaceTL(fiche.rectTransform, FX - 40f, FY - 40f, FW + 80f, FH + 80f);
            else { PlaceTL(fiche.rectTransform, FX, FY, FW, FH); fiche.color = UiKit.Cream; UiKit.InkOutline(fiche.gameObject, 4f); }
            Image pin = Img(_page, "fiche_punaise", "Punaise"); if (pin.sprite != null) Place(pin.rectTransform, FX + FW * 0.5f, FY + 18f, 40, 40); else pin.enabled = false;
            // l'encre de la fiche se pose en 0,3 s quand on passe d'un héros à l'autre (la feuille, elle, reste) : TickHeroInk
            RectTransform ink = UiKit.Rect("Encre de la fiche", _page); UiKit.Stretch(ink);
            _ficheInk = ink.gameObject.AddComponent<CanvasGroup>(); _ficheInk.blocksRaycasts = false; _ficheInk.interactable = false;
            TickHeroInk();
            float L = FX + 80f, TW = FW - 130f;   // après la marge rouge
            string arc = hc != null && !string.IsNullOrEmpty(hc.Arcana) ? "  ·  ARCANE " + Caps(hc.Arcana).Replace(" · ", "  ·  ") : "";
            TextMeshProUGUI over = Txt(ink, locked ? "FICHE DU HÉROS" : "FICHE DU HÉROS" + arc, 16, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 3);
            PlaceTL(over.rectTransform, L, FY + 42, TW, 28);
            over.enableAutoSizing = true; over.fontSizeMin = 12; over.fontSizeMax = 16;
            TextMeshProUGUI name = Txt(ink, locked ? "???" : Caps(hc != null ? hc.Name : cls), 72, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 2);
            PlaceTL(name.rectTransform, L - 4, FY + 74, TW, 92);
            name.enableAutoSizing = true; name.fontSizeMin = 44; name.fontSizeMax = 72;
            DebugShownLocked = locked;
            if (locked) DrawLockedHero();
            else
            {
            Color hpInk = UiKit.Hex(0xa8321f), goldInk = UiKit.Hex(0x8a5d12), soft = UiKit.Hex(0x3b342c);
            Image heart = Img(ink, "picto_coeur", "Coeur"); Place(heart.rectTransform, L + 16, FY + 190, 34, 34);
            TextMeshProUGUI hp = Txt(ink, hc != null ? hc.MaxHp + " PV" : "", 26, hpInk, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(hp.rectTransform, L + 42, FY + 171, 150, 40);
            Image coin = Img(ink, "pastille_compte", "Pièce"); coin.color = UiKit.Ochre; Place(coin.rectTransform, L + 196, FY + 190, 30, 30);
            TextMeshProUGUI g = Txt(ink, gold + " pièces", 26, goldInk, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(g.rectTransform, L + 220, FY + 171, 220, 40);
            Image filet = Img(ink, "notes_filet", "Filet");
            if (filet.sprite != null) Place(filet.rectTransform, FX + FW * 0.5f + 20f, FY + 232, FW - 140f, 16); else { filet.color = UiKit.Ink; Place(filet.rectTransform, FX + FW * 0.5f + 20f, FY + 232, FW - 140f, 2); }

            // sa façon de jouer : une ligne par style (« La Pluie : … »), le nom en gras ; l'écriture rétrécit si les trois débordent
            TextMeshProUGUI head = Txt(ink, "SA FAÇON DE JOUER", 17, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(head.rectTransform, L, FY + 256, TW, 28);
            List<string> styles = HeroStyles(hc);
            float top = FY + 290f, room = 186f, textW = TW - 30f; // jusqu'à FY 476 : le don remonte (revue PC 20, il frôlait le filet du bas)
            var lines = new List<TextMeshProUGUI>();
            foreach (string s in styles)
            {
                TextMeshProUGUI st = Txt(ink, s, 23, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                st.textWrappingMode = TextWrappingModes.Normal; st.lineSpacing = 4f;
                lines.Add(st);
            }
            float size = 23f, total = 0f;
            for (; size >= 16f; size -= 1f)
            {
                total = 0f;
                foreach (TextMeshProUGUI st in lines) { st.fontSize = size; total += st.Measure(st.text, textW, 0f).y + 8f; }
                if (total <= room) break;
            }
            float yy = top;
            foreach (TextMeshProUGUI st in lines)
            {
                float hgt = st.Measure(st.text, textW, 0f).y;
                PlaceTL(st.rectTransform, L + 30, yy, textW, hgt + 4f);
                Image dot = Img(ink, "notes_puce", "Puce");
                if (dot.sprite != null) Place(dot.rectTransform, L + 9, yy + size * 0.68f, 16, 16); else { dot.color = UiKit.Red; Place(dot.rectTransform, L + 9, yy + size * 0.68f, 8, 8); }
                yy += hgt + 8f;
            }
            DebugHeroStyleSize = size; DebugHeroStyleLines = lines.Count;

            // le don de naissance, dans un médaillon au soleil
            Image sep = Img(ink, "notes_trait", "Trait");
            if (sep.sprite == null) sep.color = UiKit.Ink;
            sep.color = new Color(sep.color.r, sep.color.g, sep.color.b, 0.5f);
            Place(sep.rectTransform, FX + FW * 0.5f + 20f, FY + 486, FW - 140f, sep.sprite != null ? 8 : 1);
            Image medal = Img(ink, "fiche_medaillon", "Médaillon"); if (medal.sprite != null) { Place(medal.rectTransform, L + 56, FY + 566, 124, 124); _ficheMedal = medal.rectTransform; } else medal.enabled = false;
            Image sign = Img(ink, "signe_" + cls, "Atout"); Place(sign.rectTransform, L + 56, FY + 566, 60, 60);
            TextMeshProUGUI dh = Txt(ink, "DON DE NAISSANCE", 16, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(dh.rectTransform, L + 140, FY + 506, TW - 140, 26);
            TextMeshProUGUI an = Txt(ink, hc != null ? hc.InnateName : "", 28, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(an.rectTransform, L + 140, FY + 530, TW - 140, 40);
            TextMeshProUGUI at = Txt(ink, hc != null ? hc.InnateText : "", 21, soft, false, TextAlignmentOptions.TopLeft);
            at.fontStyle = FontStyles.Italic;
            at.textWrappingMode = TextWrappingModes.Normal;
            PlaceTL(at.rectTransform, L + 140, FY + 572, TW - 140, 70); // finit à FY 642, le filet du bas est à FY 665
            at.enableAutoSizing = true; at.fontSizeMin = 14; at.fontSizeMax = 20; // trois lignes dans la fiche étroite de la table : il rétrécit plutôt que de déborder

            // La carte animée du héros, en très grand.
            _bigCard = HeroCard(_page, cls, 1176f + 274f, 74f + 428f, 548f, -1.7f);
            HeroQuip(cls, Profile.Open(cls)); // sa petite phrase dans une bulle (TitleMenu.Quips.cs)
            }

            // Six vignettes : les quatre héros d'entrée, puis le Poisson et le Chien (sombres, « ? », tant qu'ils ne sont pas débloqués).
            // La rangée finit au même endroit qu'avant (elle ne passe pas sous la grande carte) et s'allonge vers la gauche.
            float[] tx = { 418f, 552f, 686f, 820f, 954f, 1088f }; // revue PC 20 : le Chien choisi (agrandi) mordait sur la grande carte ; la rangée finit à x 1162
            DebugThumbs = 0; DebugLockedThumbs = 0;
            for (int i = 0; i < Classes.Length; i++)
            {
                string c = Classes[i];
                bool open = Profile.Open(c);
                bool mine = _picked && c == _cls;
                TableSeatInfo taker = TakenBy(c);
                RectTransform t = UiKit.Rect("Vignette " + c, _page);
                Place(t, tx[i], 926f - (mine ? 14f : 0f), 108, 136);
                if (mine) { Image hl = Img(t, "vignette_surbrillance", "Surbrillance"); Local(hl.rectTransform, 0, 0, 148, 176); }
                Image v = Img(t, open ? "vignette_" + c : "vignette_verrou", "Image"); Local(v.rectTransform, 0, 0, 128, 156);
                if (v.sprite == null) v.color = open ? UiKit.Cream : UiKit.Ink;
                DebugThumbs++; if (!open) DebugLockedThumbs++;
                if (taker != null)
                {
                    v.color = new Color(0.45f, 0.43f, 0.42f, 1f); // pris par un autre joueur : grisé
                    Image tag = Img(t, "etiquette_joueur_jaune", "Pris"); Local(tag.rectTransform, 0, 60, 128, 40);
                    tag.color = new Color(0.7f, 0.68f, 0.66f, 1f);
                    TextMeshProUGUI tt = Txt(tag.transform, Caps(taker.label.Replace(" · hôte", "")), 15, UiKit.Ink, true, TextAlignmentOptions.Center, 1);
                    tt.enableAutoSizing = true; tt.fontSizeMin = 9; tt.fontSizeMax = 15;
                    Stretch(tt.rectTransform); tt.margin = new Vector4(0, 0, 0, 4);
                }
                if (mine)
                {
                    Image tag = Img(t, "etiquette_joueur_jaune", "Toi"); Local(tag.rectTransform, 0, 60, 128, 40);
                    TextMeshProUGUI tt = Txt(tag.transform, "TOI", 17, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
                    Stretch(tt.rectTransform); tt.margin = new Vector4(0, 0, 0, 4);
                }
                _thumbs.Add((t, c));
            }
            DrawRandomTile();
            if (_tableSeats != null) DrawTableInfo();
            BackTab();
            _okTab = Img(_page, "languette_valider", "Prêt");
            Place(_okTab.rectTransform, 1920 - 95 + 10, 800, 190, 120);
            if (_okTab.sprite == null) _okTab.color = UiKit.Green;
            _okTab.color = _picked ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
            Clickable(_okTab, Validate);
            TextMeshProUGUI ready = Txt(_page, _tableSeats != null && MeReady ? "prêt ✓" : "prêt", 19, UiKit.Ink, _tableSeats != null && MeReady);
            Place(ready.rectTransform, 1846, 876, 120, 30);
            TextMeshProUGUI warn = Txt(_page, _tableSeats != null ? "Les sièges vides seront tenus par des robots. La partie part quand tout le monde est prêt." : "Au départ, l'une des cartes sera ordonnée en secret. Elle seule le saura.", 19, UiKit.Red, false);
            Place(warn.rectTransform, 904, 1052, 1100, 30);
        }

        private void DrawSettings()
        {
            // la même feuille que les notes de mise à jour (Sheet, TitleMenu.Notes.cs) ; refaite le 20 décembre (Loïc : « des plus beaux menus,
            // de la qualité de vie ») : une ligne par réglage, le nom à gauche, ses choix à droite, un filet entre les lignes
            RectTransform panel = Sheet("Réglages", "feuille_avis", 960f, 540f, 900f, 780f);
            TextMeshProUGUI title = Txt(panel, "RÉGLAGES", 36, UiKit.Ink, true, TextAlignmentOptions.Center, 5);
            Local(title.rectTransform, 0, -326, 600, 50);
            Image rule = Img(panel, "notes_filet", "Filet");
            if (rule.sprite != null) Local(rule.rectTransform, 0, -280, 760, 14); else { rule.color = UiKit.Ink; Local(rule.rectTransform, 0, -280, 760, 3); }
            float y0 = -224f, step = 50f; // 10 lignes au-dessus de RETOUR (24 décembre : feuille de 780 pour EFFETS D'IMAGE et LANGUE)
            int row = 0;
            float RowY() => y0 + step * row;
            void Label(string name, string hint)
            {
                float y = RowY();
                TextMeshProUGUI l = Txt(panel, name, 21, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 2);
                Local(l.rectTransform, -215, y - (hint != null ? 9 : 0), 330, 30);
                if (hint != null)
                {
                    TextMeshProUGUI h = Txt(panel, hint, 15, Color.Lerp(UiKit.Muted, UiKit.Ink, 0.45f), false, TextAlignmentOptions.MidlineLeft); // revue 45 : gris trop pâle
                    h.fontStyle = FontStyles.Italic;
                    Local(h.rectTransform, -215, y + 14, 330, 20);
                }
                if (row > 0)
                {
                    Image sep = Img(panel, "notes_trait", "Trait");
                    if (sep.sprite == null) sep.color = UiKit.Ink;
                    sep.color = new Color(sep.color.r, sep.color.g, sep.color.b, 0.35f);
                    Local(sep.rectTransform, 0, y - step * 0.5f, 760, sep.sprite != null ? 6 : 1);
                }
            }
            void Choices(string[] names, int lit, Action<int> pick, params float[] widths)
            {
                float y = RowY(), x = -30f;
                for (int i = 0; i < names.Length; i++)
                {
                    int k = i;
                    float w = widths.Length > i ? widths[i] : 120f;
                    Image b = Img(panel, i == lit ? "onglet_jaune" : "onglet_creme", names[i]);
                    Local(b.rectTransform, x + w * 0.5f, y, w, 46);
                    x += w + 10f;
                    TextMeshProUGUI bt = Txt(b.transform, names[i], 15, UiKit.Ink, true); Stretch(bt.rectTransform); bt.margin = Vector4.zero; // revue 35 : la marge (0, 0, 6, 6) poussait les mots 3 px à gauche et 3 px en haut
                    Clickable(b, () => { pick(k); Sfx.Play("clic"); Show(Page.Settings); });
                }
            }

            // version anglaise (21 décembre) : la langue des textes ; la voix du Lecteur reste en français, sous-titrée en haut
            Label("LANGUE", "la langue des textes");
            Choices(new[] { "FRANÇAIS", "ENGLISH" }, LocBoot.Language == Deck.Rules.Loc.English ? 1 : 0, k => LocBoot.Set(k == 1 ? Deck.Rules.Loc.English : Deck.Rules.Loc.French), 150f, 150f);
            row++;
            // musique et bruitages (l'ambiance suit les bruitages) : dix crans, cernés d'encre ; plus de curseur VOIX (« zap les voix »)
            string[] names = { "MUSIQUE", "BRUITAGES" };
            int[] whichOf = { 0, 2 };
            for (int i = 0; i < 2; i++, row++)
            {
                int which = whichOf[i];
                Label(names[i], null);
                float v = SoundSettings.Get(which), y = RowY();
                int on = Mathf.RoundToInt(v * 10f);
                for (int st = 1; st <= 10; st++)
                {
                    int stepN = st;
                    Image cell = Img(panel, null, "Cran " + st);
                    cell.color = st <= on ? UiKit.Red : new Color(0.86f, 0.82f, 0.72f);
                    UiKit.InkOutline(cell.gameObject, 1.5f);
                    float hgt = 16f + st * 2.2f;   // des crans qui montent, comme un vrai bouton de volume
                    Local(cell.rectTransform, -6 + st * 30, y + (38f - hgt) * 0.5f - 4f, 22, hgt);
                    Clickable(cell, () => { SoundSettings.Set(which, stepN / 10f); if (which == 2) Sfx.Play("clic"); Show(Page.Settings); });
                }
                TextMeshProUGUI pc = Txt(panel, on * 10 + " %", 15, UiKit.Muted, false, TextAlignmentOptions.MidlineLeft);
                Local(pc.rectTransform, 362, y, 80, 30);
            }
            Label("LE LECTEUR", "le narrateur, écrit en haut");
            Choices(new[] { "JAMAIS", "PARFOIS", "SOUVENT" }, SoundSettings.ReaderFrequency, k => SoundSettings.ReaderFrequency = k);
            row++;
            // Salem guide le premier joueur : oui, non, tout redire (le même réglage que dans le menu Échap)
            Label("CONSEILS DE SALEM", "les bulles du chat");
            Choices(new[] { "OUI", "NON", "TOUT REDIRE" }, SalemGuide.Wanted ? 0 : 1, k => { if (k == 0) SalemGuide.Wanted = true; else if (k == 1) SalemGuide.Wanted = false; else SalemGuide.Restart(); }, 110f, 110f, 170f);
            row++;
            Label("CLAVIER EN COMBAT", "1 à 0 : une carte · E : fin du tour");
            Choices(new[] { "OUI", "NON" }, CombatScreen.KeysOn ? 0 : 1, k => CombatScreen.KeysOn = k == 0);
            row++;
            bool full = Screen.fullScreenMode != FullScreenMode.Windowed;
            Label("AFFICHAGE", "aussi Alt + Entrée");
            Choices(new[] { "PLEIN ÉCRAN", "FENÊTRE" }, full ? 0 : 1, k =>
            {
                if (k == 0) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
                else Screen.SetResolution(Mathf.RoundToInt(Display.main.systemWidth * 0.75f), Mathf.RoundToInt(Display.main.systemHeight * 0.75f), FullScreenMode.Windowed);
            }, 160f, 140f);
            row++;
            // confort (21 décembre) : l'horloge du combat avance plus vite (Juice.AnimSpeed) ; les règles et les tours ne changent pas
            Label("VITESSE DES ANIMATIONS", "en combat");
            Choices(new[] { "NORMALE", "RAPIDE", "TRÈS RAPIDE" }, Juice.AnimSpeedLevel, k => Juice.AnimSpeedLevel = k, 132f, 104f, 154f); // revue PC 34 : NORMALE collé au bord à 120
            row++;
            Label("SECOUSSES", "l'écran tremble aux gros coups");
            Choices(new[] { "OUI", "NON" }, Juice.ShakeOn ? 0 : 1, k => Juice.ShakeOn = k == 0);
            row++;
            // les effets sur l'image entière (24 décembre, ImageFx.cs) : on les voit changer aussitôt derrière la feuille
            Label("EFFETS D'IMAGE", "lueurs, couleurs, grain du papier");
            Choices(new[] { "PLEINS", "LÉGERS", "SANS" }, 2 - ImageFx.Level, k => ImageFx.Level = 2 - k);
            row++;

            // RETOUR et CRÉDITS côte à côte (21 décembre : crédits et licences avant Steam, TitleMenu.Credits.cs)
            Image ret = Img(panel, "bouton_creme", "Retour");
            Local(ret.rectTransform, -150, 330, 260, 66);
            TextMeshProUGUI rt = Txt(ret.transform, "RETOUR", 22, UiKit.Ink, true, TextAlignmentOptions.Center, 3); Stretch(rt.rectTransform); rt.margin = new Vector4(10, 0, 16, 10);
            Clickable(ret, Back);
            Image cred = Img(panel, "bouton_creme", "Crédits");
            Local(cred.rectTransform, 150, 330, 260, 66);
            TextMeshProUGUI ct = Txt(cred.transform, "CRÉDITS", 22, UiKit.Ink, true, TextAlignmentOptions.Center, 3); Stretch(ct.rectTransform); ct.margin = new Vector4(10, 0, 16, 10);
            Clickable(cred, () => { Sfx.Play("clic"); Show(Page.Credits); });
        }

        // ------------------------------------------------------------------ actions

        private void Activate(int i)
        {
            Sfx.Play("clic");
            switch (TitleWords[i])
            {
                case "JOUER SEUL":
                    _table = false;
                    // La grande carte (refonte du 8 décembre) : plus de partie courte ni de chapitres, on choisit tout de suite son personnage.
                    if (GrandMapGame) { _full = true; _picked = false; _shownCls = _cls; _peek = null; Show(Page.Hero); }
                    else Show(Page.Mode);
                    break;
                case "JOUER À PLUSIEURS": Show(Page.Table); break;
                case "COLLECTION": OpenCollection(); break;
                case CheatWord: Show(Page.Cheats); break;
                case "RÉGLAGES": Show(Page.Settings); break;
                case "QUITTER": Application.Quit(); break;
            }
        }

        private bool _table;

        /// <summary>
        /// Vrai : les parties lancées depuis l'accueil (seul ou à plusieurs) se jouent sur la grande carte, sans choix « courte ou complète ».
        /// Faux : on retrouve les chapitres et la page du choix de partie (en secours si l'écran de la carte a un souci).
        /// </summary>
        public static bool GrandMapGame = true;

        private CombatScreen _collection;
        public bool CollectionShown => _collection != null;

        /// <summary>La collection, par-dessus l'écran de démarrage, ouverte sur « Comment jouer » ; Échap ou la croix la referment.</summary>
        public void OpenCollection()
        {
            if (_collection != null || _root == null) return;
            RectTransform box = UiKit.Rect("Collection (menu)", _root);
            UiKit.Stretch(box);
            _collection = box.gameObject.AddComponent<CombatScreen>();
            _collection.BuildCollectionOnly(box, _cam, _art);
            _collection.CollectionClosed += () => { if (_collection != null) Destroy(_collection.gameObject); _collection = null; };
        }

        public CombatScreen CollectionScreen => _collection;

        private void ChoosePanel(int i)
        {
            Sfx.Play("clic");
            if (_current == Page.Mode) { _full = i == 1; _picked = false; _shownCls = _cls; _peek = null; Show(Page.Hero); }
            else if (_current == Page.Table) { if (i == 0) CreateTable?.Invoke(); else JoinTable?.Invoke(); }
        }

        private void Back()
        {
            Sfx.Play("clic");
            if (_tableSeats != null) { TableLeave?.Invoke(); return; }
            switch (_current)
            {
                case Page.Hero: Show(GrandMapGame ? Page.Title : Page.Mode); break;
                case Page.Settings: Show(_settingsFrom == Page.Settings ? Page.Title : _settingsFrom); break;
                case Page.Credits: Show(Page.Settings); break;
                default: Show(Page.Title); break;
            }
        }

        // Le dé du hasard (Loïc, 20 décembre : « ajoute un bouton random pour le choix des personnages »).
        // Une vignette de plus, à gauche de la rangée (x 232 à 340 : la languette Retour finit à x 180 et y 860, la première vignette
        // commence à x 354), dessinée par le code : papier crème, dé à l'encre, « HASARD ».
        private RectTransform _randomTile;
        public int DebugRandomPicks;
        public Vector2 DebugRandomTile => new Vector2(286f, 926f);

        private void DrawRandomTile()
        {
            _randomTile = UiKit.Rect("Au hasard", _page);
            Place(_randomTile, 286f, 926f, 108, 136);
            Image bg = Img(_randomTile, null, "Fond"); Local(bg.rectTransform, 0, 0, 108, 136);
            bg.color = UiKit.Cream;
            UiKit.InkOutline(bg.gameObject, 3f);
            RectTransform die = UiKit.Rect("Dé", _randomTile);
            Local(die, 0, -14, 62, 62);
            die.localRotation = Quaternion.Euler(0f, 0f, -12f);
            Image face = Img(die, null, "Face"); Stretch(face.rectTransform); face.color = UiKit.Ink;
            float[] px = { -17f, 17f, 0f, -17f, 17f }, py = { -17f, -17f, 0f, 17f, 17f };
            for (int i = 0; i < px.Length; i++) { Image pip = Img(die, null, "Point"); Local(pip.rectTransform, px[i], py[i], 11, 11); pip.color = UiKit.Cream; }
            TextMeshProUGUI label = Txt(_randomTile, "HASARD", 18, UiKit.Ink, true, TextAlignmentOptions.Center, 2);
            Local(label.rectTransform, 0, 45, 102, 30);
            label.enableAutoSizing = true; label.fontSizeMin = 12; label.fontSizeMax = 18;
        }

        /// <summary>Prend un héros au hasard parmi ceux qui sont débloqués et libres à la table, autre que celui déjà pris si possible.</summary>
        private void PickRandom()
        {
            var pool = new List<string>();
            foreach (string c in Classes) if (Profile.Open(c) && TakenBy(c) == null) pool.Add(c);
            if (pool.Count > 1 && _picked) pool.Remove(_cls);
            if (pool.Count == 0) { Sfx.Play("carte_refusee", 0.6f); return; }
            DebugRandomPicks++;
            Pick(pool[UnityEngine.Random.Range(0, pool.Count)]);
        }

        private void Pick(string cls)
        {
            // pas encore débloqué sur cette machine : on montre une carte retournée (rien de lui), on ne le prend pas
            if (!Profile.Open(cls)) { Sfx.Play("carte_refusee", 0.6f); _peek = cls; if (_shownCls != cls) { _shownCls = cls; _cardIn = Time.time; Show(Page.Hero); } return; }
            if (_tableSeats != null) { if (TakenBy(cls) != null) { Sfx.Play("carte_refusee", 0.6f); return; } _cls = cls; _shownCls = cls; _picked = true; _peek = null; _cardIn = Time.time; Sfx.Play("carte_prise", 0.8f); TablePick?.Invoke(cls); Show(Page.Hero); return; }
            _cls = cls; _shownCls = cls; _picked = true; _peek = null;
            _cardIn = Time.time;
            Sfx.Play("carte_prise", 0.8f);
            Show(Page.Hero);
        }

        private void Validate()
        {
            if (!_picked || !Profile.Open(_cls)) return;
            if (_tableSeats != null) { FlushName(); Sfx.Play("clic"); TableReady?.Invoke(!MeReady); return; }
            Sfx.Play("clic");
            PlayerPrefs.SetString("derniere_classe", _cls);
            PlayerPrefs.Save();
            SoloChosen?.Invoke(_full, _cls);
        }

        /// <summary>Ouvre les réglages depuis l'extérieur (même panneau qu'Échap en partie).</summary>
        public void OpenSettings() => Show(Page.Settings);

        // ------------------------------------------------------------------ chaque image

        private void Update()
        {
            if (_root == null || !_root.gameObject.activeInHierarchy) return;
            Fit();
            if (_collection != null) return;
            Vector2 m = Pointer();
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool click = _simClick || (_simPointer == null && mouse != null && mouse.leftButton.wasPressedThisFrame);
            _simClick = false; // un clic simulé par les essais (« -deck-title-shots ») ne vaut qu'une image
            if (NameTyping) kb = null; // on écrit son nom : les flèches, Entrée et Échap sont pour la case, pas pour le menu

            // le Livre s'ouvre ou se referme : rien d'autre ne bouge (un clic ou une touche l'achève tout de suite)
            bool skipBook = click || (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame));
            if (TickBook(skipBook)) return;

            // La pupille suit la souris et l'œil cligne de temps en temps.
            if (_pupil != null && _scene.gameObject.activeSelf)
            {
                Vector2 pm = ToPage(m); // la souris dans le repère de l'image (réduite dans le Livre)
                Vector2 look = TickFly(pm, click); // la mouche, quand la souris dort (TitleMenu.Fly.cs)
                Vector2 c = new Vector2(1470, 214), d = look - c;
                Vector2 off = d.sqrMagnitude > 1f ? d.normalized * Mathf.Min(26f, d.magnitude * 0.05f) : Vector2.zero;
                Place(_pupil.rectTransform, c.x + off.x, c.y + off.y, 88, 88);
                if (Time.time > _nextBlink) { _blinkUntil = Time.time + 0.12f; _nextBlink = Time.time + UnityEngine.Random.Range(6f, 9f); }
                _pupil.rectTransform.localScale = new Vector3(1f, Time.time < _blinkUntil ? 0.12f : 1f, 1f);
                // les jouets : un clic sur l'œil, il cligne ; un clic sur une carte au pied de l'échelle, elle saute
                if (click && _current == Page.Title)
                {
                    if (Mathf.Abs(pm.x - 1470f) < 180f && Mathf.Abs(pm.y - 214f) < 105f) { _blinkUntil = Time.time + 0.3f; Sfx.Varied("paupiere", 0.7f, 0.05f); }
                    else
                        for (int i = 0; i < _footCards.Count && i < _footHopAt.Length; i++)
                            if (Mathf.Abs(pm.x - _footCards[i].x) < 50f && Mathf.Abs(pm.y - _footCards[i].y) < 76f) { _footHopAt[i] = Time.time; Sfx.Varied("carte_pioche", 0.5f, 0.05f); }
                }
                for (int i = 0; i < _footCards.Count && i < _footHopAt.Length; i++)
                {
                    float ht = Time.time - _footHopAt[i];
                    float up = ht >= 0f && ht < 0.34f ? 28f * Mathf.Sin(Mathf.PI * ht / 0.34f) : 0f;
                    if (_footCards[i].rt != null) _footCards[i].rt.anchoredPosition = new Vector2(_footCards[i].x, -_footCards[i].y + up);
                }
                TickSnail(pm, click);
                TickHotelSign(pm, click);
                TickTear();
            }
            foreach (var f in _flips)
                if (f.mat != null) f.mat.SetFloat("_Frame", Deck.Vfx.CardFlipbook.FrameAt(Time.time, -1f, f.idle));

            switch (_current)
            {
                case Page.Cover: TickCover(m, click, kb); break;
                case Page.Title:
                {
                    int hover = -1;
                    for (int i = 0; i < _words.Count; i++) if (Mathf.Abs(m.x - MenuX) < 300f && Mathf.Abs(m.y - _words[i].y) < 28f) hover = i;
                    if (hover >= 0 && hover != _sel) { _sel = hover; Sfx.Varied("survol", 0.4f, 0.08f); }
                    if (hover >= 0) GameCursor.Over(); // les mots du menu ne sont pas des boutons : la main d'ange rayonne quand même
                    if (kb != null && kb.downArrowKey.wasPressedThisFrame) { _sel = (_sel + 1) % _words.Count; Sfx.Varied("survol", 0.4f, 0.08f); }
                    if (kb != null && kb.upArrowKey.wasPressedThisFrame) { _sel = (_sel + _words.Count - 1) % _words.Count; Sfx.Varied("survol", 0.4f, 0.08f); }
                    for (int i = 0; i < _words.Count; i++)
                    {
                        var w = _words[i];
                        bool on = i == _sel;
                        w.t.color = on ? UiKit.Red : UiKit.Ink;
                        w.t.fontSize = on ? 40f : 34f;
                        w.left.enabled = w.right.enabled = on;
                        if (on)
                        {
                            float half = w.t.preferredWidth * 0.5f;
                            Place(w.left.rectTransform, MenuX - half - 52f, w.y, 46, 30);
                            Place(w.right.rectTransform, MenuX + half + 52f, w.y, 46, 30);
                        }
                        if (i < _wordLines.Count && _wordLines[i] != null)
                        {
                            // le trait d'encre se trace de gauche à droite en 0,18 s sous le mot choisi
                            Image ul = _wordLines[i];
                            ul.enabled = on;
                            if (on)
                            {
                                if (_wordLineSel != i) { _wordLineSel = i; _wordLineAt = Time.time; }
                                float k = Mathf.Clamp01((Time.time - _wordLineAt) / 0.18f);
                                k = 1f - (1f - k) * (1f - k);
                                float full = w.t.preferredWidth + 16f;
                                ul.rectTransform.sizeDelta = new Vector2(full, 8f);
                                ul.rectTransform.anchoredPosition = new Vector2(MenuX - full * 0.5f, -(w.y + 26f));
                                if (ul.sprite != null) { ul.type = Image.Type.Filled; ul.fillMethod = Image.FillMethod.Horizontal; ul.fillOrigin = 0; ul.fillAmount = k; }
                                else ul.rectTransform.sizeDelta = new Vector2(full * k, 4f);
                            }
                        }
                    }
                    if ((click && hover >= 0) || (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))) Activate(_sel);
                    break;
                }
                case Page.Mode:
                case Page.Table:
                {
                    int hover = -1;
                    for (int i = 0; i < _panels.Count; i++) if (Mathf.Abs(m.x - _panels[i].x) < 190f && Mathf.Abs(m.y - _panels[i].y) < 310f) hover = i;
                    if (hover >= 0) GameCursor.Over();
                    if (hover != _hoverPanel)
                    {
                        _hoverPanel = hover;
                        if (hover >= 0) Sfx.Varied("survol", 0.4f, 0.08f);
                        for (int i = 0; i < _panels.Count; i++)
                        {
                            var p = _panels[i];
                            bool on = i == hover;
                            p.rt.anchoredPosition = new Vector2(p.x, -(p.y - (on ? 16f : 0f)));
                            Sprite s = _art != null ? _art.Ui(on ? "panneau_mode_survol" : "panneau_mode") : null;
                            if (s != null) { p.im.sprite = s; p.im.rectTransform.sizeDelta = on ? new Vector2(424, 664) : new Vector2(400, 640); }
                        }
                    }
                    if (hover >= 0 && hover != _climbHover) _climbAt = Time.time;
                    _climbHover = hover;
                    TickClimbers(hover);
                    TickTablePics(hover);
                    if (click && hover >= 0) ChoosePanel(hover);
                    if (kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)) { _hoverPanel = -2; _kbPanel = 1 - Mathf.Max(0, _kbPanel); }
                    if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) ChoosePanel(Mathf.Max(0, hover >= 0 ? hover : _kbPanel));
                    break;
                }
                case Page.Hero:
                {
                    string over = null;
                    foreach (var t in _thumbs)
                    {
                        Vector2 c = new Vector2(t.rt.anchoredPosition.x, -t.rt.anchoredPosition.y);
                        if (Mathf.Abs(m.x - c.x) < 56f && Mathf.Abs(m.y - c.y) < 70f) over = t.cls;
                    }
                    bool onDie = _randomTile != null && Mathf.Abs(m.x - _randomTile.anchoredPosition.x) < 56f && Mathf.Abs(m.y + _randomTile.anchoredPosition.y) < 70f;
                    if (over != null || onDie) GameCursor.Over();
                    if (_randomTile != null) _randomTile.localScale = Vector3.one * (onDie ? 1.06f : 1f);
                    if (click && onDie) { PickRandom(); break; }
                    if (click && over != null) { Pick(over); break; }
                    if (over != null && over != _peek) _peek = null;
                    string want = over ?? _peek ?? _cls;
                    if (want != _shownCls) { _shownCls = want; _cardIn = Time.time; Show(Page.Hero); break; }
                    if (kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame))
                    {
                        // les flèches passent d'un héros jouable au suivant (les verrouillés sont sautés)
                        int k = Mathf.Max(0, Array.IndexOf(Classes, _cls)), step = kb.rightArrowKey.wasPressedThisFrame ? 1 : Classes.Length - 1;
                        for (int tries = 0; tries < Classes.Length; tries++) { k = (k + step) % Classes.Length; if (Profile.Open(Classes[k])) break; }
                        Pick(Classes[k]);
                        break;
                    }
                    if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) { if (!_picked) Pick(_cls); else Validate(); }
                    if (_bigCard != null)
                    {
                        float e = Mathf.Clamp01((Time.time - _cardIn) / 0.2f);
                        float q = 1f - Mathf.Pow(1f - e, 3f);
                        _bigCard.anchoredPosition = new Vector2(1176f + 274f + (1f - q) * 500f, -(74f + 428f));
                    }
                    TickHeroInk();
                    TickHeroQuip();
                    break;
                }
            }
            if (_current == Page.Notes) TickNotes(m, kb); else if (_current == Page.Discord || _current == Page.Settings || _current == Page.Credits || _current == Page.Cheats) TickSheet();
            if (_current == Page.Discord && kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) CloseDiscord();
            else if (_current == Page.Notes && kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) CloseNotes();
            // Lavis : fondu de 0,25 s quand on change de héros.
            if (_lavisB.enabled)
            {
                float a = Mathf.Clamp01((Time.time - _lavisAt) / 0.25f);
                _lavisB.color = new Color(1, 1, 1, 1f - a);
                if (a >= 1f) _lavisB.enabled = false;
            }
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (_current == Page.Title) CloseBook(); // Échap devant le menu : le Livre se referme
                else if (_current != Page.Cover) Back();
            }
        }

        private int _kbPanel;

        private Vector2 Pointer()
        {
            if (_simPointer.HasValue) return _simPointer.Value;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null) return new Vector2(-999, -999);
            Vector2 screen = mouse.position.ReadValue();
            Camera c = _root.GetComponent<Canvas>().renderMode == RenderMode.ScreenSpaceOverlay ? null : _cam;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_stage, screen, c, out Vector2 local)) return new Vector2(-999, -999);
            return new Vector2(local.x + StageW * 0.5f, StageH * 0.5f - local.y);
        }

        private void SetLavis(string cls)
        {
            Texture2D t = DecorTex("lavis_" + cls);
            if (_lavisA.texture == t) return;
            if (_lavisA.texture != null) { _lavisB.texture = _lavisA.texture; _lavisB.enabled = true; _lavisAt = Time.time; _lavisB.transform.SetSiblingIndex(1); }
            _lavisA.texture = t;
            _lavisA.color = t != null ? Color.white : new Color(0, 0, 0, 0);
        }

        // ------------------------------------------------------------------ captures (« -deck-title-shots dossier »)

        public static string ShotsDirFromArgs()
        {
            string[] a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-deck-title-shots") return a[i + 1];
            return null;
        }

        public IEnumerator Shots(string dir)
        {
            Directory.CreateDirectory(dir);
            yield return new WaitForSecondsRealtime(1.2f);
            _sel = 0;
            if (_hasBook)
            {
                // le Livre fermé sur la table (la souris sur l'œil), puis son ouverture, puis le menu sur la double page
                // essais du lancement : le message du vocal passe devant le Livre FERMÉ, et le refermer mène à la couverture ;
                // un clic à côté de l'œil ne fait que le faire cligner, un clic dessus ouvre le Livre
                if (_bookOpen) { _bookOpen = false; _moveAt = -10f; _closing = false; }
                Show(Page.Discord);
                yield return new WaitForSecondsRealtime(0.4f);
                bool discordClosed = DebugDiscordShown && !_bookOpen;
                Debug.Log("[TITRE] essai du lancement : message du vocal à l'écran " + DebugDiscordShown + ", Livre ouvert dessous " + _bookOpen + (discordClosed ? " — OK" : " — ÉCHEC"));
                CloseDiscord();
                yield return new WaitForSecondsRealtime(0.3f);
                Debug.Log("[TITRE] essai du lancement : « C'EST COMPRIS » mène à la couverture " + DebugOnCover + ", Livre ouvert " + _bookOpen + (DebugOnCover && !_bookOpen ? " — OK" : " — ÉCHEC"));
                _simPointer = DebugCoverEye + new Vector2(400f, 0f);
                yield return null;
                _simClick = true;
                yield return null; yield return null;
                bool blinked = Time.time < _coverBlinkUntil;
                yield return new WaitForSecondsRealtime(0.4f);
                Debug.Log("[TITRE] essai du lancement : clic à 400 px de l'œil — Livre ouvert " + _bookOpen + ", s'ouvre " + DebugBookOpening + ", devant la couverture " + DebugOnCover + ", l'œil a cligné " + blinked
                          + (!_bookOpen && !DebugBookOpening && DebugOnCover && blinked ? " — OK" : " — ÉCHEC"));
                _simPointer = DebugCoverEye;
                yield return null;
                _simClick = true;
                yield return null; yield return null;
                bool opening = DebugBookOpening;
                float openUntil = Time.realtimeSinceStartup + 3f;
                while (DebugBookOpening && Time.realtimeSinceStartup < openUntil) yield return null;
                yield return new WaitForSecondsRealtime(0.3f);
                Debug.Log("[TITRE] essai du lancement : clic sur l'œil — le Livre s'ouvre " + opening + ", ouvert " + _bookOpen + ", page " + _current + (opening && _bookOpen && _current == Page.Title ? " — OK" : " — ÉCHEC"));
                // Échap devant le menu : la couverture revient sur la page de droite (une image au milieu, l'instant arrêté : une capture prend du temps)
                CloseBook();
                yield return null;
                _moveAt = Time.time - 0.62f;
                yield return null;
                yield return Shot(Path.Combine(dir, "unity_livre_se_ferme.png"));
                Debug.Log("[TITRE] le Livre se referme : couverture à " + Mathf.RoundToInt(DebugCoverAngle * Mathf.Rad2Deg) + "°, livre à " + DebugBookScale.ToString("0.00") + (DebugBookClosing ? " — OK" : " — ÉCHEC"));
                float closeUntil = Time.realtimeSinceStartup + 3f;
                while (DebugBookClosing && Time.realtimeSinceStartup < closeUntil) yield return null;
                yield return new WaitForSecondsRealtime(0.2f);
                Debug.Log("[TITRE] essai du lancement : Échap devant le menu — devant la couverture " + DebugOnCover + ", ouvert " + _bookOpen + (DebugOnCover && !_bookOpen ? " — OK" : " — ÉCHEC"));
                if (_bookOpen) { _bookOpen = false; Show(Page.Cover); }
                _simPointer = DebugCoverEye + new Vector2(70f, 20f);
                yield return new WaitForSecondsRealtime(0.5f);
                Debug.Log("[TITRE] Livre fermé : devant la couverture " + DebugOnCover + ", ouvert " + _bookOpen + ", phrase « " + CoverHintText + " »");
                yield return Shot(Path.Combine(dir, "unity_couverture.png"));
                // l'ouverture en cinq instants : la couverture se lève, debout, son revers, posée à gauche, on se penche sur la double page
                OpenBook(false);
                float[] openAt = { 0.45f, 0.72f, 0.84f, 1.0f, 1.4f };
                for (int i = 0; i < openAt.Length; i++)
                {
                    _moveAt = Time.time - openAt[i];
                    yield return null;
                    yield return Shot(Path.Combine(dir, "unity_livre_s_ouvre_" + (i + 1) + ".png"));
                    Debug.Log("[TITRE] le Livre s'ouvre (" + openAt[i].ToString("0.00") + " s) : couverture à " + Mathf.RoundToInt(DebugCoverAngle * Mathf.Rad2Deg) + "°, livre à " + DebugBookScale.ToString("0.00"));
                }
                float until = Time.realtimeSinceStartup + 3f;
                while (DebugBookOpening && Time.realtimeSinceStartup < until) yield return null;
                yield return new WaitForSecondsRealtime(0.5f);
                Debug.Log("[TITRE] Livre ouvert : " + _bookOpen + ", page " + _current + ", " + _words.Count + " choix, le premier à x " + MenuX + ", y " + WordY(0));
            }
            _simPointer = new Vector2(MenuX, WordY(0));
            _blinkUntil = 0f; _nextBlink = Time.time + 6f; // l'œil ouvert sur la capture (il clignait juste à l'ouverture du Livre)
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot(Path.Combine(dir, "unity_demarrage.png"));
            Debug.Log("[TITRE] son : musique de l'accueil « " + MusicPlayer.CurrentKey + " », audible " + MusicPlayer.Audible + ", volumes musique " + MusicPlayer.Volume.ToString("0.00") + " et bruitages " + Sfx.Volume.ToString("0.00")
                + ", " + Ears.Count + " oreille(s), niveau de sortie " + Ears.OutputLevel().ToString("0.0000") + " (pointe sur 1,5 s " + Ears.RecentPeak.ToString("0.0000") + ")" + ", fond d'ambiance « " + AmbiencePlayer.CurrentKey + " » audible " + AmbiencePlayer.Audible);
            // La page Réglages (avec la ligne CONSEILS DE SALEM), puis, avec « -deck-guide », la bulle d'accueil de Salem et son « NE PLUS M'AIDER ».
            _simPointer = new Vector2(-999, -999);
            Show(Page.Settings);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shot(Path.Combine(dir, "unity_reglages.png"));
            Show(Page.Title);
            yield return new WaitForSecondsRealtime(0.4f);
            if (!SalemGuide.TestOff)
            {
                string saved = SalemGuide.DebugSaveState();
                SalemGuide.Restart();
                Show(Page.Title);
                yield return new WaitForSecondsRealtime(0.8f);
                var bubble = _page != null ? _page.Find("Bulle de Salem") as RectTransform : null;
                if (bubble != null) Debug.Log("[TITRE] bulle d'accueil de Salem : x " + Mathf.RoundToInt(bubble.anchoredPosition.x) + " à " + Mathf.RoundToInt(bubble.anchoredPosition.x + bubble.sizeDelta.x)
                                             + ", y " + Mathf.RoundToInt(-bubble.anchoredPosition.y) + " à " + Mathf.RoundToInt(-bubble.anchoredPosition.y + bubble.sizeDelta.y));
                else Debug.Log("[TITRE] bulle d'accueil de Salem : ABSENTE");
                yield return Shot(Path.Combine(dir, "unity_salem_accueil.png"));
                bool pressed = SalemGuide.DebugPress(bubble, "Ne plus m'aider");
                yield return null;
                Debug.Log("[TITRE] NE PLUS M'AIDER : " + (pressed ? "cliqué" : "INTROUVABLE") + ", réglage " + (SalemGuide.Wanted ? "OUI (ÉCHEC)" : "NON") + ", bulle " + (bubble == null ? "partie" : "ENCORE LÀ"));
                yield return Shot(Path.Combine(dir, "unity_salem_accueil_non.png"));
                SalemGuide.DebugRestoreState(saved);
                Show(Page.Title);
                yield return new WaitForSecondsRealtime(0.4f);
            }
            _simPointer = new Vector2(MenuX, WordY(0));
            // les jouets de l'accueil : l'œil cligne, une carte au pied de l'échelle saute (comme après un clic)
            _blinkUntil = Time.time + 0.3f; if (_footHopAt.Length > 1) _footHopAt[1] = Time.time;
            yield return new WaitForSecondsRealtime(0.12f);
            yield return Shot(Path.Combine(dir, "unity_accueil_oeil.png"));
            // La collection depuis le menu d'accueil : « Comment jouer » d'abord, puis une classe, les anges, les reliques, le lexique.
            _simPointer = new Vector2(-999, -999);
            OpenCollection();
            yield return new WaitForSecondsRealtime(1.0f);
            Debug.Log("[TITRE] collection ouverte : " + (_collection != null) + ", onglet " + (_collection != null ? _collection.DebugCollectionTab : -1) + ", " + (_collection != null ? _collection.DebugCollectionLast : ""));
            yield return Shot(Path.Combine(dir, "unity_comment_jouer.png"));
            if (_collection != null)
            {
                // « Comment jouer » (24 décembre) : une page illustrée à la fois ; chacune a ses images, et ses lignes tiennent
                for (int k = 0; k < _collection.DebugHowToCount; k++)
                {
                    _collection.HowToGo(k);
                    yield return new WaitForSecondsRealtime(1.0f);
                    bool pageOk = _collection.DebugHowToPage == k && _collection.DebugHowToMissing == "" && !_collection.DebugHowToOverflow;
                    Debug.Log("[TITRE] comment jouer, page " + (k + 1) + " : images manquantes «" + _collection.DebugHowToMissing + " », débordement " + _collection.DebugHowToOverflow + (pageOk ? "" : " (ÉCHEC)"));
                    yield return Shot(Path.Combine(dir, "unity_comment_jouer_" + (k + 1) + ".png"));
                }
                _collection.ShowCollectionTab(3);
                yield return new WaitForSecondsRealtime(0.8f);
                Debug.Log("[TITRE] Hibou : " + _collection.DebugCollectionCards + " cartes");
                yield return Shot(Path.Combine(dir, "unity_collection_cartes.png"));
                _collection.DebugCollectionWheel(600f);
                yield return new WaitForSecondsRealtime(0.3f);
                Debug.Log("[TITRE] molette : " + _collection.DebugCollectionScroll);
                yield return Shot(Path.Combine(dir, "unity_collection_cartes_bas.png"));
                _collection.ShowCollectionTab(9);
                yield return new WaitForSecondsRealtime(0.8f);
                Debug.Log("[TITRE] anges : " + _collection.DebugCollectionCards + ", clic : " + _collection.DebugPlayFirstFoe() + " " + _collection.DebugCollectionLast);
                yield return new WaitForSecondsRealtime(0.55f);
                yield return Shot(Path.Combine(dir, "unity_collection_anges.png"));
                yield return new WaitForSecondsRealtime(1.0f);
                yield return Shot(Path.Combine(dir, "unity_collection_anges_fin.png"));
                // rangés par lieu (24 décembre) : le Jardin et la Mer de Verre, puis tout en bas
                Debug.Log("[TITRE] bestiaire : bandeaux manquants «" + _collection.DebugBestiaryMissing + " »" + (_collection.DebugBestiaryMissing == "" ? "" : " (ÉCHEC)"));
                _collection.DebugCollectionWheel(1800f); yield return new WaitForSecondsRealtime(0.4f);
                yield return Shot(Path.Combine(dir, "unity_collection_anges_milieu.png"));
                _collection.DebugCollectionWheel(100000f); yield return new WaitForSecondsRealtime(0.4f);
                yield return Shot(Path.Combine(dir, "unity_collection_anges_bas.png"));
                foreach (int tab in new[] { 1, 2, 4, 5, 6, 7, 8, 10, 11, 12 })
                {
                    _collection.ShowCollectionTab(tab);
                    yield return new WaitForSecondsRealtime(0.4f);
                    Debug.Log("[TITRE] onglet " + tab + " : " + _collection.DebugCollectionCards + " éléments");
                    // l'en-tête de chaque héros (son pouvoir de départ y est écrit, comme au choix des héros)
                    if (tab == 1 || tab == 2 || tab == 11 || tab == 12) yield return Shot(Path.Combine(dir, "unity_collection_heros_" + tab + ".png"));
                    if (tab == 7)
                    {
                        // sur leurs étagères (24 décembre) ; tout en bas, la relique sous son drap et la niche du trophée
                        yield return Shot(Path.Combine(dir, "unity_collection_reliques.png"));
                        _collection.DebugCollectionWheel(100000f); yield return new WaitForSecondsRealtime(0.3f);
                        yield return Shot(Path.Combine(dir, "unity_collection_reliques_bas.png"));
                    }
                    if (tab == 5) yield return Shot(Path.Combine(dir, "unity_collection_pour_tous.png"));
                    if (tab == 8) yield return Shot(Path.Combine(dir, "unity_collection_fioles.png"));
                    // le Lexique en imagier (24 décembre) : un chapitre à la fois, chaque mot a sa vignette et sa phrase tient
                    if (tab == 10)
                        for (int k = 0; k < _collection.DebugLexiconCount; k++)
                        {
                            _collection.HowToGo(k);
                            yield return new WaitForSecondsRealtime(1.0f);
                            bool wordsOk = _collection.DebugHowToPage == k && _collection.DebugHowToMissing == "" && !_collection.DebugHowToOverflow && _collection.DebugLexiconUnsorted == "";
                            Debug.Log("[TITRE] lexique, page " + (k + 1) + " : images manquantes «" + _collection.DebugHowToMissing + " », mots sans chapitre «" + _collection.DebugLexiconUnsorted + " », débordement " + _collection.DebugHowToOverflow + (wordsOk ? "" : " (ÉCHEC)"));
                            yield return Shot(Path.Combine(dir, k == 0 ? "unity_collection_lexique.png" : "unity_collection_lexique_" + (k + 1) + ".png"));
                        }
                    if (tab == 6) yield return Shot(Path.Combine(dir, "unity_collection_melchisedech.png"));
                    if (tab == 4)
                    {
                        // le Serpent : ses cartes redessinées avec la bête animée du combat (haut, milieu, bas de la liste)
                        yield return Shot(Path.Combine(dir, "unity_collection_serpent.png"));
                        for (int k = 1; k <= 3; k++) { _collection.DebugCollectionWheel(600f); yield return new WaitForSecondsRealtime(0.3f); yield return Shot(Path.Combine(dir, "unity_collection_serpent_" + k + ".png")); }
                    }
                }
                _collection.CloseCollection();
                yield return new WaitForSecondsRealtime(0.3f);
                Debug.Log("[TITRE] collection refermée : " + (_collection == null));
            }
            Show(Page.Discord);
            yield return new WaitForSecondsRealtime(0.4f);
            Debug.Log("[TITRE] message du lancement à l'écran : " + DebugDiscordShown);
            yield return Shot(Path.Combine(dir, "unity_vocal_discord.png"));
            Show(Page.Mode);
            _simPointer = new Vector2(730, 520);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot(Path.Combine(dir, "unity_choix_partie.png"));
            _simPointer = new Vector2(-999, -999);
            Show(Page.Table);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot(Path.Combine(dir, "unity_choix_table.png"));
            _simPointer = new Vector2(1190, 520); // REJOINDRE survolé : la feuille cernée d'ocre (panneau_mode_survol)
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot(Path.Combine(dir, "unity_choix_table_survol.png"));
            _simPointer = new Vector2(-999, -999);
            _full = true;
            Pick("rat");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shot(Path.Combine(dir, "unity_personnage.png"));
            Pick("hibou");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shot(Path.Combine(dir, "unity_personnage_hibou.png"));
            // les deux autres fiches du héros (revue PC 20 : elles n'étaient jamais capturées)
            Pick("crapaud");
            yield return new WaitForSecondsRealtime(0.6f);
            Debug.Log("[TITRE] fiche du Crapaud : façon de jouer en " + DebugHeroStyleLines + " puces, écriture " + DebugHeroStyleSize);
            yield return Shot(Path.Combine(dir, "unity_personnage_crapaud.png"));
            Pick("serpent");
            yield return new WaitForSecondsRealtime(0.6f);
            Debug.Log("[TITRE] fiche du Serpent : façon de jouer en " + DebugHeroStyleLines + " puces, écriture " + DebugHeroStyleSize);
            yield return Shot(Path.Combine(dir, "unity_personnage_serpent.png"));
            // le dé du hasard (Loïc, 20 décembre) : chaque tirage donne un autre héros jouable, et pas toujours le même
            {
                var seen = new HashSet<string>(); bool alwaysOther = true; int before = DebugRandomPicks;
                for (int r = 0; r < 12; r++) { string was = _cls; PickRandom(); alwaysOther &= Profile.Open(_cls) && _cls != was; seen.Add(_cls); }
                yield return new WaitForSecondsRealtime(0.6f);
                bool okDie = alwaysOther && seen.Count >= 3 && DebugRandomPicks - before == 12 && _randomTile != null;
                Debug.Log("[TITRE] bouton HASARD : 12 tirages, " + seen.Count + " héros différents, toujours un autre héros jouable : " + alwaysOther + (okDie ? "" : " (ÉCHEC)"));
                yield return Shot(Path.Combine(dir, "unity_personnage_hasard.png"));
            }
            // Les héros à débloquer (demandes de Loïc du 9 décembre) : d'abord cachés (carte retournée, rien d'eux), puis ouverts.
            Profile.DebugSet();
            Pick("poisson"); // refusé : on ne voit qu'une carte retournée
            yield return new WaitForSecondsRealtime(0.6f);
            Debug.Log("[TITRE] héros caché : montré " + _shownCls + ", caché " + DebugShownLocked + (_shownCls == "poisson" && DebugShownLocked ? "" : " (ÉCHEC)") + ", vignettes " + DebugThumbs + " dont " + DebugLockedThumbs + " cachées, choisi " + _cls);
            yield return Shot(Path.Combine(dir, "unity_heros_cache.png"));
            Profile.DebugSet("poisson", "chien");
            Pick("poisson");
            yield return new WaitForSecondsRealtime(0.6f);
            Debug.Log("[TITRE] Poisson ouvert : montré " + _shownCls + ", caché " + DebugShownLocked + ", vignettes " + DebugThumbs + " dont " + DebugLockedThumbs + " cachées, choisi " + _cls + ", façon de jouer en " + DebugHeroStyleLines + " puces, écriture " + DebugHeroStyleSize);
            yield return Shot(Path.Combine(dir, "unity_heros_poisson.png"));
            Pick("chien");
            yield return new WaitForSecondsRealtime(0.6f);
            Debug.Log("[TITRE] Chien ouvert : montré " + _shownCls + ", choisi " + _cls + ", façon de jouer en " + DebugHeroStyleLines + " puces, écriture " + DebugHeroStyleSize);
            yield return Shot(Path.Combine(dir, "unity_heros_chien.png"));
            // la petite phrase du héros (polir, 20 décembre) : la bulle est en l'air à 0,6 s
            Debug.Log("[TITRE] phrase du Chien : « " + DebugQuip + " »" + (DebugQuip.Length > 0 ? "" : " (ÉCHEC)"));
            // les héros débloqués rejoignent la rangée au pied de l'échelle de l'accueil (Loïc, 18 décembre) : 6 cartes, puis 4 sans eux
            Show(Page.Title);
            yield return new WaitForSecondsRealtime(0.5f);
            int footAll = DebugFootCards;
            yield return Shot(Path.Combine(dir, "unity_accueil_six_heros.png"));
            // le trait de plume sous le mot choisi, sous QUITTER (revue PC 26 : vérifier qu'il ne touche pas le Q)
            {
                int keepSel = _sel;
                _sel = _words.Count - 1;
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Shot(Path.Combine(dir, "unity_accueil_quitter.png"));
                Debug.Log("[TITRE] trait sous le mot : " + (_wordLines.Count > _sel && _wordLines[_sel] != null && _wordLines[_sel].enabled ? "posé sous " + _words[_sel].t.text : "absent (ÉCHEC)"));
                _sel = keepSel;
            }
            // l'escargot des marges (polir, 20 décembre) : posé sur l'horizon, il avance, et rentre dans sa coquille quand on le pique
            {
                float sx0 = DebugSnailX;
                yield return new WaitForSecondsRealtime(1.2f);
                bool moved = Mathf.Abs(DebugSnailX - sx0) > 0.5f;
                bool poked = DebugPokeSnail();
                yield return new WaitForSecondsRealtime(0.2f);
                yield return Shot(Path.Combine(dir, "unity_accueil_escargot_cache.png"));
                Debug.Log("[TITRE] escargot des marges : posé " + DebugSnail + " à x " + DebugSnailX.ToString("0") + ", avance " + moved + ", caché au clic " + (poked && DebugSnailHidden) + (DebugSnail && moved && DebugSnailHidden ? "" : " (ÉCHEC)"));
                DebugCallFly();
                yield return new WaitForSecondsRealtime(2.4f);
                yield return Shot(Path.Combine(dir, "unity_accueil_mouche.png"));
                Debug.Log("[TITRE] mouche du titre : là " + DebugFlyHere + (DebugFlyHere ? "" : " (ÉCHEC)"));
            }
            Profile.DebugSet();
            Show(Page.Title);
            yield return new WaitForSecondsRealtime(0.2f);
            Debug.Log("[TITRE] cartes au pied de l'échelle : " + footAll + " avec le Poisson et le Chien (attendu 6), " + DebugFootCards + " sans eux (attendu 4)" + (footAll == 6 && DebugFootCards == 4 ? "" : " (ÉCHEC)"));
            // les notes de mise à jour (Loïc, 18 décembre) : la feuille, ses lignes sur une seule ligne chacune, et « C'EST LU » qui ramène au menu
            // (refaites en affiche le 24 décembre : une vignette par rubrique, toutes les bêtas d'avant en main de cartes)
            OpenNotes(false);
            yield return new WaitForSecondsRealtime(1.4f);
            bool notesOk = DebugNotesShown && DebugNotesLines == ReleaseNotes.Count && !DebugNotesOverflow && DebugNotesMissing == "" && DebugNotesTabs == ReleaseNotes.All.Length;
            Debug.Log("[TITRE] notes de mise à jour « " + ReleaseNotes.Id + " » : montrées " + DebugNotesShown + ", " + DebugNotesLines + " lignes, plus petite écriture " + DebugNotesMinSize.ToString("0.#") + ", débordement " + DebugNotesOverflow + ", images manquantes «" + DebugNotesMissing + " »" + (notesOk ? "" : " (ÉCHEC)"));
            yield return Shot(Path.Combine(dir, "unity_notes_maj.png"));
            for (int k = 1; k < DebugNotesSections; k++)
            {
                NotePick(k);
                yield return new WaitForSecondsRealtime(0.8f);
                Debug.Log("[TITRE] notes, rubrique " + (k + 1) + " ouverte : " + (DebugNotesSection == k ? "oui" : "non (ÉCHEC)"));
                yield return Shot(Path.Combine(dir, "unity_notes_maj_rubrique" + (k + 1) + ".png"));
            }
            for (int i = 1; i < ReleaseNotes.All.Length; i++)
            {
                NoteGo(i);
                yield return new WaitForSecondsRealtime(1.2f);
                bool pageOk = DebugNotesIndex == i && DebugNotesLines == ReleaseNotes.All[i].Count && !DebugNotesOverflow && DebugNotesMissing == "";
                Debug.Log("[TITRE] notes de « " + ReleaseNotes.All[i].Id + " » : " + DebugNotesLines + " lignes, écriture " + DebugNotesMinSize.ToString("0.#") + ", débordement " + DebugNotesOverflow + ", images manquantes «" + DebugNotesMissing + " »" + (pageOk ? "" : " (ÉCHEC)"));
                yield return Shot(Path.Combine(dir, "unity_notes_maj_" + ReleaseNotes.All[i].Id + ".png"));
            }
            CloseNotes();
            yield return new WaitForSecondsRealtime(0.3f);
            Debug.Log("[TITRE] notes fermées : page " + _current + (DebugNotesShown ? " (ÉCHEC)" : ""));
            Profile.DebugSet("poisson", "chien");
            OpenCollection();
            yield return new WaitForSecondsRealtime(0.8f);
            if (_collection != null)
            {
                _collection.ShowCollectionTab(11);
                yield return new WaitForSecondsRealtime(0.6f);
                Debug.Log("[TITRE] collection, Poisson : onglet " + _collection.DebugCollectionTab + ", " + _collection.DebugCollectionCards + " cartes");
                yield return Shot(Path.Combine(dir, "unity_collection_poisson.png"));
                _collection.ShowCollectionTab(12);
                yield return new WaitForSecondsRealtime(0.6f);
                Debug.Log("[TITRE] collection, Chien : onglet " + _collection.DebugCollectionTab + ", " + _collection.DebugCollectionCards + " cartes");
                yield return Shot(Path.Combine(dir, "unity_collection_chien.png"));
                Profile.DebugSet();
                _collection.ShowCollectionTab(11);
                yield return new WaitForSecondsRealtime(0.4f);
                Debug.Log("[TITRE] collection, héros cachés : onglet " + _collection.DebugCollectionTab + " (attendu 0 : pas d'onglet pour un héros caché)");
                _collection.CloseCollection();
                yield return new WaitForSecondsRealtime(0.3f);
            }
            yield return CheatShots(dir);
            Application.Quit(0);
        }

        private IEnumerator Shot(string file)
        {
            yield return new WaitForEndOfFrame();
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            float aspect = _cam.aspect;
            _cam.targetTexture = rt;
            _cam.aspect = 16f / 9f;
            Canvas.ForceUpdateCanvases();
            _cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            _cam.targetTexture = null;
            _cam.aspect = aspect;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Destroy(rt); Destroy(tex);
            Debug.Log("[SHOTS] " + file);
        }

        // ------------------------------------------------------------------ petites fabriques

        private Texture2D DecorTex(string name)
        {
            if (_art != null && _art.decors != null)
                foreach (Texture2D t in _art.decors) if (t != null && t.name == name) return t;
            return GreyboxArt.Extra("Decors/" + name); // lavis du Poisson et du Chien : Resources/Decors
        }

        /// <summary>
        /// La fiche d'un héros pas encore débloqué : rien de lui ne se voit (Loïc, 9 décembre : « je préfère si on ne voit pas du tout
        /// la carte pour plus de mystère »). Une carte retournée (dos sombre, filet jaune, « ? » dans un rond), « ??? » pour nom (le titre de la fiche),
        /// pas de numéro d'arcane, pas de phrase de déblocage. La même pour le Poisson et pour le Chien.
        /// Maquette : /mnt/project-files/heros/choix-du-heros-6.png.
        /// </summary>
        /// <summary>Polir (21 décembre, « trop austère ») : la fiche d'un héros caché n'est plus une grande page vide, c'est un dossier
        /// classé secret, clin d'œil aux complots du jeu. Les rubriques d'une vraie fiche (SA FAÇON DE JOUER, DON DE NAISSANCE) sont là,
        /// mais chaque ligne est barrée d'encre noire, et un tampon rouge « CLASSÉ SECRET » est posé de travers. Rien n'est dit du héros
        /// ni de la façon de le débloquer (Loïc, 9 décembre : du mystère).</summary>
        private void RedactedFiche()
        {
            float x0 = 256f + _ficheDx, fw = 810f - _ficheDw;
            void Head(string word, float y)
            {
                TextMeshProUGUI h = Txt(_page, word, 17, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 4);
                PlaceTL(h.rectTransform, x0, y, fw, 26f);
            }
            void Bar(float x, float y, float w, float rot)
            {
                Image b = Img(_page, null, "Ligne barrée"); b.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.92f);
                PlaceTL(b.rectTransform, x, y, w, 20f);
                // droites (revue PC 32 : penchées d'un demi-degré, elles s'affichaient en marches d'escalier)
            }
            Head("SA FAÇON DE JOUER", 470f);
            float[] ws = { 0.74f, 0.52f, 0.66f };
            for (int i = 0; i < 3; i++)
            {
                float y = 512f + i * 44f;
                Image dot = Img(_page, null, "Puce"); dot.color = UiKit.Red;
                PlaceTL(dot.rectTransform, x0 + 2f, y + 5f, 10f, 10f); dot.rectTransform.localEulerAngles = new Vector3(0, 0, 45f);
                Bar(x0 + 24f, y, Mathf.Min(620f, fw - 40f) * ws[i], i == 1 ? 0.5f : -0.4f);
            }
            Head("DON DE NAISSANCE", 652f);
            Bar(x0, 692f, Mathf.Min(620f, fw - 40f) * 0.45f, 0.3f);
            Bar(x0, 726f, Mathf.Min(620f, fw - 40f) * 0.3f, -0.5f);
            // le tampon, en haut à droite de la fiche, à côté du « ??? »
            Image st = Img(_page, "pv_tampon", "Tampon classé secret");
            if (st.sprite == null) st.color = new Color(0, 0, 0, 0);
            Place(st.rectTransform, x0 + fw - 170f, 222f, 270f, 86f);
            st.rectTransform.localEulerAngles = new Vector3(0, 0, 7f);
            TextMeshProUGUI sw = Txt(st.rectTransform, "CLASSÉ SECRET", 26, UiKit.Red, true, TextAlignmentOptions.Center, 3);
            sw.rectTransform.anchorMin = sw.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            // revue PC 32 : le T de SECRET touchait le filet droit et le mot penchait à droite : plus petit, centré dans le cadre intérieur
            sw.characterSpacing = 1f; sw.margin = Vector4.zero;
            sw.rectTransform.sizeDelta = new Vector2(196f, 48f); sw.rectTransform.anchoredPosition = new Vector2(-1f, 0f); // revue PC 33 : -6 le poussait de 5 px à gauche
            sw.enableAutoSizing = true; sw.fontSizeMin = 12; sw.fontSizeMax = 21;
        }

        private void DrawLockedHero()
        {
            // sur la fiche de papier (DrawHero) : x 176 + _ficheDx, largeur 940 - _ficheDw
            TextMeshProUGUI k = Txt(_page, "HÉROS CACHÉ", 27, UiKit.Hex(0xa8321f), true, TextAlignmentOptions.MidlineLeft, 3);
            PlaceTL(k.rectTransform, 256 + _ficheDx, 290, 810 - _ficheDw, 40);
            TextMeshProUGUI t = Txt(_page, "Personne ne sait encore qui c'est.\nIl viendra quand la table l'aura mérité.", 27, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.lineSpacing = 2f;
            t.fontStyle = FontStyles.Italic;
            PlaceTL(t.rectTransform, 256 + _ficheDx, 350, 810 - _ficheDw, 100);
            RedactedFiche();
            // la carte retournée : même place et même pente que celle d'un héros
            const float w = 548f, h = w * 1.5625f;
            RectTransform box = UiKit.Rect("Carte retournée", _page);
            Place(box, 1176f + 274f, 74f + 428f, w, h);
            box.localEulerAngles = new Vector3(0, 0, -1.7f);
            Image paper = Img(box, null, "Bord"); paper.color = UiKit.Cream; Local(paper.rectTransform, 0, 0, w, h);
            Image dark = Img(box, null, "Dos"); dark.color = UiKit.Hex(0x15131a); Local(dark.rectTransform, 0, 0, w - 16f, h - 16f);
            // le filet jaune : quatre traits fins, en retrait du bord
            float fw = w - 64f, fh = h - 64f;
            foreach ((float x, float y, float lw, float lh) in new[] { (0f, -fh * 0.5f, fw, 4f), (0f, fh * 0.5f, fw, 4f), (-fw * 0.5f, 0f, 4f, fh), (fw * 0.5f, 0f, 4f, fh) })
            {
                Image line = Img(box, null, "Filet"); line.color = UiKit.Ochre; Local(line.rectTransform, x, y, lw, lh);
            }
            // le rond et son point d'interrogation
            Image ring = Img(box, "pastille_compte", "Rond"); ring.color = UiKit.Ochre; Local(ring.rectTransform, 0, 0, 272, 272);
            Image hole = Img(box, "pastille_compte", "Rond sombre"); hole.color = UiKit.Hex(0x15131a); Local(hole.rectTransform, 0, 0, 260, 260);
            if (ring.sprite == null) { ring.enabled = false; hole.enabled = false; }
            TextMeshProUGUI q = Txt(box, "?", 190, UiKit.Ochre, true, TextAlignmentOptions.Center);
            Local(q.rectTransform, 0, -4f, 240, 240);
            _bigCard = box;
        }

        private RectTransform HeroCard(Transform parent, string cls, float cx, float cy, float w, float tilt)
        {
            float h = w * 1.5625f;
            RectTransform box = UiKit.Rect("Carte " + cls, parent);
            Place(box, cx, cy, w, h);
            box.localEulerAngles = new Vector3(0, 0, tilt);
            Texture2D still = _art != null ? _art.HeroCard(cls, out _) : null;
            Texture2D flip = _art != null ? _art.FlipFor(still) : null;
            RectTransform cr = UiKit.Rect("Planche", box);
            Local(cr, 0, 0, w * 1.2f, h * 1.2f);
            var raw = cr.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            Material mat = null;
            if (_art != null && _art.cardInk != null && still != null)
            {
                mat = new Material(_art.cardInk);
                if (flip != null)
                {
                    mat.mainTexture = flip;
                    mat.SetFloat("_Cols", Deck.Vfx.CardFlipbook.Columns);
                    mat.SetFloat("_Rows", Deck.Vfx.CardFlipbook.Rows);
                }
                else mat.mainTexture = still;
                raw.material = mat;
            }
            raw.texture = flip != null ? flip : still;
            if (raw.texture == null) raw.color = new Color(0.85f, 0.8f, 0.7f);
            if (flip != null) _flips.Add((raw, mat, Mathf.Abs(cls.GetHashCode()) % Deck.Vfx.CardFlipbook.IdleFrames));
            return box;
        }

        private RawImage Raw(Transform parent, string name, Texture tex)
        {
            RectTransform rt = UiKit.Rect(name, parent);
            var r = rt.gameObject.AddComponent<RawImage>();
            r.texture = tex;
            r.raycastTarget = false;
            return r;
        }

        private Image Img(Transform parent, string sprite, string name)
        {
            RectTransform rt = UiKit.Rect(name ?? sprite, parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = _art != null && sprite != null ? _art.Ui(sprite) : null;
            im.raycastTarget = false;
            if (im.sprite == null && sprite != null) im.color = new Color(0.93f, 0.89f, 0.78f, 1f);
            return im;
        }

        private TextMeshProUGUI Txt(Transform parent, string s, float size, Color c, bool bold, TextAlignmentOptions align = TextAlignmentOptions.Center, float spacing = 0f)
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
            t.raycastTarget = false;
            return t;
        }

        private static void Clickable(Image im, Action a)
        {
            im.raycastTarget = true;
            var b = im.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => a());
        }

        private static string Caps(string s) => (s ?? "").ToUpperInvariant();
        private static void Stretch(RectTransform rt) => UiKit.Stretch(rt);

        private static void Place(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(cx, -cy);
        }

        private static void PlaceTL(RectTransform rt, float x, float y, float w, float h) => Place(rt, x + w * 0.5f, y + h * 0.5f, w, h);

        private static void Local(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
        }
    }
}
