using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// La collection : tout ce que le jeu contient, à feuilleter (menu d'accueil, menu Échap). Papier clair, une rangée d'onglets à
    /// l'encre soulignés d'un trait (l'onglet ouvert à la couleur de la classe) : Comment jouer, les quatre classes, Pour tous,
    /// Melchisédech, Reliques, Fioles, Anges, Lexique. Les cartes en vraies faces rangées par rareté (clic droit : la carte améliorée),
    /// la façon de jouer de la classe à droite des cartes de départ ; molette pour descendre. Les anges jouent leur coup puis leur fin
    /// au clic. La même pour tous : elle ne dit rien de la partie en cours. Repères : Docs/maquette-vfx/README.md, « La collection ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        private static readonly string[] ColTabs = { "Comment jouer", "Rat", "Crapaud", "Hibou", "Serpent", "Pour tous", "Melchisédech", "Reliques", "Fioles", "Anges", "Lexique", "Poisson", "Chien" };
        private static readonly string[] ColClass = { "", "rat", "crapaud", "hibou", "serpent", "", "", "", "", "", "", "poisson", "chien" };
        // L'ordre à l'écran. Les numéros d'onglet ne bougent pas (les essais les connaissent) : le Poisson (11) et le Chien (12)
        // se rangent après le Serpent, et seulement une fois débloqués par ce joueur.
        private static readonly int[] ColOrderAll = { 0, 1, 2, 3, 4, 11, 12, 5, 6, 7, 8, 9, 10 };
        private static List<int> ColOrder() => ColOrderAll.Where(t => ColClass[t].Length == 0 || Profile.Open(ColClass[t])).ToList();
        private RectTransform _colLayer, _colContent;
        private F.CodexV _codex;
        private bool _colOpen, _colOnly;
        private int _colTab;
        private float _colScroll, _colHeight;
        private readonly HashSet<string> _colUp = new HashSet<string>();
        private readonly List<Func<float, bool>> _colAnims = new List<Func<float, bool>>();

        /// <summary>Le menu d'accueil referme la collection (écran autonome) : on revient au titre.</summary>
        public event Action CollectionClosed;

        public bool CollectionOpen => _colOpen;
        /// <summary>Pour le test : l'onglet ouvert, le nombre de cartes posées, la hauteur à faire défiler.</summary>
        public int DebugCollectionTab => _colTab;
        public int DebugCollectionCards;
        public float DebugCollectionScroll => _colScroll;
        public string DebugCollectionLast = "";
        /// <summary>Pour le test : cartes et reliques montrées fermées (Pages du Livre pas encore ouvertes par ce joueur).</summary>
        public int DebugCollectionLocked;

        /// <summary>Écran autonome (menu d'accueil) : seule la collection est montrée ; Échap ou la croix la referment.</summary>
        public void BuildCollectionOnly(RectTransform root, Camera cam, GreyboxArt art)
        {
            _colOnly = true;
            Build(root, cam, art);
            foreach (Transform t in root) if (t != _stage && t != _topStage) t.gameObject.SetActive(false);
            foreach (Transform t in _stage) t.gameObject.SetActive(false);
            if (_topStage != null) foreach (Transform t in _topStage) t.gameObject.SetActive(false);
            OpenCollection(0);
        }

        public void OpenCollection(int tab)
        {
            // « Comment jouer » suit la partie : la grande carte (par défaut), ou les chapitres si on y est revenu en secours
            bool helpGrid = TitleMenu.GrandMapGame || (Flow != null && Flow.grid != null && Flow.grid.on);
            if (helpGrid != F.ArcanaGame.HowToGrandMap) { F.ArcanaGame.HowToGrandMap = helpGrid; _codex = null; }
            _codex = _codex ?? F.ArcanaGame.CodexOf();
            if (_colLayer == null)
            {
                _colLayer = UiKit.Rect("Collection", _topStage != null && !_colOnly ? _topStage : _stage); // au-dessus du Lecteur pendant une partie
                UiKit.Stretch(_colLayer);
            }
            _colLayer.gameObject.SetActive(true);
            _colLayer.SetAsLastSibling();
            _colOpen = true;
            ClosePopup();
            ShowCollectionTab(tab);
            Sfx.Play("onglet");
        }

        public void CloseCollection()
        {
            _colOpen = false;
            _colAnims.Clear();
            if (_colLayer != null) { UiKit.Clear(_colLayer); _colLayer.gameObject.SetActive(false); }
            if (_tipLayer != null && _tipLayer.parent != _stage) _tipLayer.SetParent(_stage, false);
            if (_tipLayer != null) UiKit.Clear(_tipLayer);
            CollectionClosed?.Invoke();
        }

        public void ShowCollectionTab(int tab)
        {
            _colTab = Mathf.Clamp(tab, 0, ColTabs.Length - 1);
            if (!ColOrder().Contains(_colTab)) _colTab = 0; // un héros pas encore débloqué n'a pas d'onglet
            _colScroll = 0f;
            _colUp.Clear();
            DrawCollection();
        }

        /// <summary>Tests : fait défiler comme la molette (en pixels de la scène).</summary>
        public void DebugCollectionWheel(float px) { ScrollCollection(px); }

        private void ScrollCollection(float px)
        {
            float max = Mathf.Max(0f, _colHeight - 860f);
            _colScroll = Mathf.Clamp(_colScroll + px, 0f, max);
            if (_colContent != null) _colContent.anchoredPosition = new Vector2(0f, _colScroll);
        }

        /// <summary>À chaque image, collection ouverte : molette, animations des anges.</summary>
        private void TickCollection(float now)
        {
            if (!_colOpen) return;
            _colLayer.SetAsLastSibling();
            if (_tipLayer != null && _tipLayer.parent != _colLayer.parent) _tipLayer.SetParent(_colLayer.parent, false);
            if (_tipLayer != null) _tipLayer.SetAsLastSibling();
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && Application.isPlaying)
            {
                float wy = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(wy) > 0.01f) ScrollCollection(-Mathf.Sign(wy) * 90f);
            }
            // confort (21 décembre) : le clavier feuillette aussi. Flèches gauche / droite = onglet voisin (les héros pas encore
            // débloqués sont sautés) ; haut / bas = un cran de molette ; Page préc. / suiv. = une page ; Début / Fin = tout en haut / en bas.
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && Application.isPlaying)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                {
                    List<int> order = ColOrder();
                    int at = Mathf.Max(0, order.IndexOf(_colTab));
                    int next = order[(at + (kb.rightArrowKey.wasPressedThisFrame ? 1 : order.Count - 1)) % order.Count];
                    Sfx.Play("clic");
                    ShowCollectionTab(next);
                    return;
                }
                if (kb.downArrowKey.wasPressedThisFrame) ScrollCollection(90f);
                if (kb.upArrowKey.wasPressedThisFrame) ScrollCollection(-90f);
                if (kb.pageDownKey.wasPressedThisFrame) ScrollCollection(600f);
                if (kb.pageUpKey.wasPressedThisFrame) ScrollCollection(-600f);
                if (kb.endKey.wasPressedThisFrame) ScrollCollection(100000f);
                if (kb.homeKey.wasPressedThisFrame) ScrollCollection(-100000f);
            }
            for (int i = 0; i < _colAnims.Count; i++) if (!_colAnims[i](now)) _colAnims.RemoveAt(i--);
        }

        // ------------------------------------------------------------------ dessin

        private void DrawCollection()
        {
            _colAnims.Clear();
            UiKit.Clear(_colLayer);
            if (_tipLayer != null) UiKit.Clear(_tipLayer);
            DebugCollectionCards = 0; DebugCollectionLocked = 0;
            PaperBack(_colLayer);
            LightVeil.Add(_colLayer, new Vector4(0.5f, 0.45f, 0.9f, 0.6f), 0.55f); // ombre chaude des bords et bougie sur la page (LightVeil.cs)
            TextMeshProUGUI title = Txt(_colLayer, "Collection", 64, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 1);
            PlaceTL(title.rectTransform, 76, 30, 700, 84);
            Gothic(title, "Collection");
            TextMeshProUGUI esc = Txt(_colLayer, "Flèches : feuilleter   ·   Échap : refermer", 24, UiKit.Ink, false, TextAlignmentOptions.MidlineRight);
            esc.fontStyle = FontStyles.Italic;
            PlaceTL(esc.rectTransform, 1160, 56, 600, 40); // le texte grandit vers la gauche (aligné à droite, finit toujours à x 1760)
            Image cross = Img(_colLayer, "__aucun", "Croix");
            cross.sprite = null; cross.color = new Color(1, 1, 1, 0.004f); cross.canvasRenderer.cullTransparentMesh = false;
            Place(cross.rectTransform, 1810, 76, 56, 56);
            InkStrokeLocal(cross.rectTransform, 0, 0, 40, 5, 45f);
            InkStrokeLocal(cross.rectTransform, 0, 0, 40, 5, -45f);
            MakeClickable(cross, CloseCollection);
            DrawColTabs();

            RectTransform view = UiKit.Rect("Vue", _colLayer);
            PlaceTL(view, 0, 196, StageW, StageH - 196);
            view.gameObject.AddComponent<RectMask2D>();
            Image catcher = Img(view, "__aucun", "Fond de la vue"); catcher.sprite = null; catcher.color = new Color(1, 1, 1, 0.004f);
            catcher.canvasRenderer.cullTransparentMesh = false; UiKit.Stretch(catcher.rectTransform); catcher.raycastTarget = false;
            _colContent = UiKit.Rect("Contenu", view);
            _colContent.anchorMin = _colContent.anchorMax = new Vector2(0f, 1f);
            _colContent.pivot = new Vector2(0f, 1f);
            float h;
            switch (_colTab)
            {
                case 0: h = DrawHowTo(_colContent); break;
                case 1: case 2: case 3: case 4: case 11: case 12: h = DrawClassCards(_colContent, _codex.classes.FirstOrDefault(c => c.id == ColClass[_colTab])); break;
                case 5: h = DrawCardGroups(_colContent, _codex.neutral, 20f, "Cartes que tout le monde peut trouver, et les malédictions."); break;
                case 6: h = DrawCardGroups(_colContent, _codex.boss, 20f, "Les cartes que Melchisédech joue au dernier combat, quand le possédé le prend en main."); break;
                case 7:
                    // les reliques des coffres en grille ; les trophées à part, tout en bas (ils ne sortent d'aucun coffre)
                    // Les Pages du Livre : les reliques d'une page fermée viennent à la fin, sans dessin ni nom, avec le numéro de leur page
                    h = DrawItems(_colContent, _codex.relics.Where(r => !r.trophy).OrderBy(r => r.page > Profile.Pages ? r.page : 0)
                        .Select(r => r.page > Profile.Pages
                            ? ("", "Page " + Deck.Rules.Arcana.ArcanaPages.Roman(r.page) + " du Livre", "Une relique à gagner.", true)
                            : (r.id, r.name, r.text, true)).ToList());
                    DebugCollectionLocked += _codex.relics.Count(r => !r.trophy && r.page > Profile.Pages);
                    h = DrawTrophies(_colContent, _codex.relics.Where(r => r.trophy).ToList(), h);
                    break;
                case 8: h = DrawItems(_colContent, _codex.fioles.Select(f => (f.id, f.name, f.text, false)).ToList()); break;
                case 9: h = DrawFoes(_colContent); break;
                default: h = DrawLexicon(_colContent); break;
            }
            _colHeight = h + 40f;
            _colContent.sizeDelta = new Vector2(StageW, _colHeight);
            ScrollCollection(0f);
            if (_colHeight > 900f)
            {
                // une petite flèche d'encre en bas : il y a encore à voir. Polir (21 décembre) : elle respire doucement, s'efface quand on
                // est arrivé en bas, et un clic dessus fait descendre d'une page
                RectTransform more = UiKit.Rect("Flèche : encore à voir", _colLayer);
                Place(more, 1884, 1050, 64, 44); // revue PC 40 : à 1872 elle mordait de 2 px sur le coin du billet Raccourcis (bord à x 1842) // revue 36 (lexique) : au milieu, entre les deux colonnes, elle touchait « Voix » ; dans la marge de droite, hors du texte (x 76 à 1836)
                Image hit = Img(more, "__aucun", "Zone de clic"); hit.sprite = null; hit.color = new Color(1, 1, 1, 0.004f);
                hit.canvasRenderer.cullTransparentMesh = false; UiKit.Stretch(hit.rectTransform);
                InkStrokeLocal(more, -11f, 0f, 30, 5, 35f); // revue PC 31 : même hauteur, les bouts du bas se rejoignent (un vrai V)
                InkStrokeLocal(more, 11f, 0f, 30, 5, -35f);
                CanvasGroup moreCg = more.gameObject.AddComponent<CanvasGroup>();
                MakeClickable(hit, () => ScrollCollection(600f));
                float baseY = more.anchoredPosition.y;
                _colAnims.Add(t =>
                {
                    if (more == null) return false;
                    bool end = _colScroll >= Mathf.Max(0f, _colHeight - 860f) - 1f;
                    moreCg.alpha = Mathf.MoveTowards(moreCg.alpha, end ? 0f : 1f, Time.unscaledDeltaTime * 4f);
                    moreCg.blocksRaycasts = !end;
                    more.anchoredPosition = new Vector2(more.anchoredPosition.x, baseY - 4f * (0.5f + 0.5f * Mathf.Sin(t * 3f)));
                    return true;
                });
            }
        }

        private void DrawColTabs()
        {
            // 20 décembre (polir) : de vrais intercalaires de papier posés sur le trait de la page (Resources/Ui/onglet_papier,
            // Docs/maquette-vfx/onglet.js). Les fermés passent derrière la page (le trait les coupe), plus sombres ; l'ouvert est
            // plus haut, couleur de la page, le trait s'interrompt sous lui et un liseré à la couleur de la classe le coiffe.
            // Sans le dessin : l'ancienne rangée de mots soulignés.
            if (_art == null || _art.Ui("onglet_papier") == null) { DrawColTabsPlain(); return; }
            const float x0 = 76f, full = 1760f, line = 184f, gap = -8f; // 8 px de marge avant le bord du trait (revue PC 24 : 1844 pile) // les intercalaires se chevauchent un peu, comme dans un classeur
            float size = 29f, pad = 19f;
            var widths = new List<float>();
            List<int> order = ColOrder();
            foreach (int id in order)
            {
                TextMeshProUGUI probe = Txt(_colLayer, ColTabs[id], size, UiKit.Ink, false);
                widths.Add(probe.GetPreferredValues(ColTabs[id]).x);
                DestroyNow(probe.gameObject);
            }
            int n = order.Count;
            float fixedW = n * pad * 2f + (n - 1) * gap;
            if (widths.Sum() + fixedW > full) size *= Mathf.Clamp01((full - fixedW) / widths.Sum());
            float k = size / 29f;
            pad += Mathf.Clamp((full - widths.Sum() * k - fixedW) / (2f * n), 0f, 14f);
            var rects = new List<(int id, float x, float w)>();
            float x = x0;
            for (int i = 0; i < n; i++) { float w = widths[i] * k + pad * 2f; rects.Add((order[i], x, w)); x += w + gap; }
            DebugColTabsRight = x - gap;

            (int id, float x, float w) open = rects.FirstOrDefault(q => q.id == _colTab);
            // les fermés, derrière
            foreach (var r in rects) if (r.id != _colTab) ColTab(r.id, r.x, r.w, size, false, line);
            // le trait de la page, interrompu sous l'onglet ouvert
            if (open.w > 0f)
            {
                if (open.x - 2f > x0) InkStroke(_colLayer, x0, line, open.x + 2f - x0, 3, 0f);
                float after = open.x + open.w - 2f;
                if (after < 1844f) InkStroke(_colLayer, after, line, 1844f - after, 3, 0f); // le trait va jusqu'au bord de la page
                ColTab(open.id, open.x, open.w, size, true, line);
            }
            else InkStroke(_colLayer, x0, line, full, 3, 0f);
        }

        public float DebugColTabsRight;

        /// <summary>Un intercalaire : papier en neuf tranches, nom au milieu, clic pour ouvrir.</summary>
        private void ColTab(int id, float x, float w, float size, bool on, float line)
        {
            float top = on ? line - 58f : line - 48f, bottom = on ? line + 5f : line + 1f;
            Image tab = Img(_colLayer, "onglet_papier", "Onglet " + ColTabs[id]);
            tab.type = Image.Type.Sliced; tab.pixelsPerUnitMultiplier = 2f;
            tab.color = on ? Color.white : new Color(0.88f, 0.83f, 0.73f, 1f);
            PlaceTL(tab.rectTransform, x, top, w, bottom - top);
            tab.raycastTarget = true;
            int t = id;
            var b = tab.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Sfx.Play("onglet"); ShowCollectionTab(t); });
            TextMeshProUGUI label = Txt(_colLayer, ColTabs[id], size, on ? UiKit.Ink : UiKit.Hex(0x5f564b), on, TextAlignmentOptions.Center);
            PlaceTL(label.rectTransform, x + 10f, top + (on ? 12f : 2f), w - 20f, bottom - top - (on ? 16f : 6f));
            if (on) { label.enableAutoSizing = true; label.fontSizeMin = size * 0.8f; label.fontSizeMax = size; } // en gras, il doit tenir dans la largeur mesurée en maigre
            if (on)
            {
                Color c = ColClass[id].Length > 0 ? ClassInk(ColClass[id]) : UiKit.Red;
                Image band = Img(_colLayer, "__aucun", "Liseré"); band.sprite = null; band.color = c;
                Place(band.rectTransform, x + w * 0.5f, top + 12f, w - 30f, 5f);
                band.rectTransform.localEulerAngles = new Vector3(0, 0, -0.6f);
            }
        }

        private void DrawColTabsPlain()
        {
            float x = 76f, y = 142f;
            float size = 31f;
            var widths = new List<float>();
            List<int> order = ColOrder();
            foreach (int id in order)
            {
                TextMeshProUGUI probe = Txt(_colLayer, ColTabs[id], size, UiKit.Ink, false);
                widths.Add(probe.GetPreferredValues(ColTabs[id]).x);
                DestroyNow(probe.gameObject);
            }
            float gap = Mathf.Max(18f, (1768f - widths.Sum()) / (order.Count - 1));
            if (gap <= 18.01f) size *= Mathf.Clamp01((1768f - 18f * (order.Count - 1)) / widths.Sum());
            float k = size / 31f;
            for (int n = 0; n < order.Count; n++)
            {
                int i = order[n];
                bool on = i == _colTab;
                float w = widths[n] * k;
                TextMeshProUGUI t = Txt(_colLayer, ColTabs[i], size, on ? UiKit.Ink : UiKit.Hex(0x6f6559), on, TextAlignmentOptions.Center);
                PlaceTL(t.rectTransform, x - 6f, y - 24f, w + 12f, 48f);
                t.raycastTarget = true;
                int tab = i;
                var b = t.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { Sfx.Play("onglet"); ShowCollectionTab(tab); });
                if (on)
                {
                    Color c = ColClass[i].Length > 0 ? ClassInk(ColClass[i]) : UiKit.Red;
                    Image u = Img(_colLayer, "__aucun", "Souligné"); u.sprite = null; u.color = c;
                    Place(u.rectTransform, x + w * 0.5f, y + 26f, w + 14f, 6f);
                    u.rectTransform.localEulerAngles = new Vector3(0, 0, -0.8f);
                }
                x += w + gap;
            }
            InkStroke(_colLayer, 76, 184, 1768, 3, 0f);
        }

        // ------------------------------------------------------------------ comment jouer

        private float DrawHowTo(RectTransform c)
        {
            var pages = _codex.howTo;
            for (int i = 0; i < pages.Count && i < 9; i++)
            {
                float cx = 360f + (i % 3) * 600f, cy = 140f + (i / 3) * 284f;
                float tilt = ((i * 53) % 5 - 2) * 0.55f;
                RectTransform t = Ticket(c, pages[i].title, pages[i].text, "", cx, cy, 548, 252, tilt, null);
                // survolé, le billet se soulève de 6 px, comme une carte de la Collection (polir, 21 décembre)
                Transform paperT = t.Find("Papier");
                if (paperT != null && paperT.GetComponent<Image>() is Image paperIm) { paperIm.raycastTarget = true; HoverLift.Add(paperIm, t, new Vector2(0f, -6f)); }
                // le texte laisse la place du petit dessin à gauche
                foreach (TextMeshProUGUI tx in t.GetComponentsInChildren<TextMeshProUGUI>())
                {
                    RectTransform r = tx.rectTransform;
                    r.anchoredPosition += new Vector2(62f, 0f);
                    r.sizeDelta -= new Vector2(124f, 0f);
                    tx.enableAutoSizing = true; tx.fontSizeMin = 13;
                    if (tx.textWrappingMode == TextWrappingModes.Normal) tx.lineSpacing = 6f; // un peu d'air entre les lignes
                }
                // 20 décembre (polir) : le numéro passe en chiffre romain rouge en tête de la colonne du dessin, sous lui un filet,
                // et une marge rouge de cahier sépare le dessin du texte
                TextMeshProUGUI num = Txt(t, Roman(i + 1), 34, UiKit.Red, true, TextAlignmentOptions.Center, 2);
                Local(num.rectTransform, -206f, -88f, 116f, 44f);
                Image under = Img(t, "notes_trait", "Filet du numéro");
                if (under.sprite == null) { under.color = UiKit.Red; Local(under.rectTransform, -206f, -62f, 54f, 2f); }
                else { under.color = new Color(UiKit.Red.r, UiKit.Red.g, UiKit.Red.b, 0.8f); Local(under.rectTransform, -206f, -62f, 70f, 8f); }
                Image margin = Img(t, "__aucun", "Marge"); margin.sprite = null;
                margin.color = new Color(UiKit.Red.r, UiKit.Red.g, UiKit.Red.b, 0.35f);
                Local(margin.rectTransform, -140f, 0f, 2f, 216f);
                HowToPicture(t, pages[i].title);
            }
            // confort (21 décembre) : les raccourcis, qu'on ne trouvait nulle part, sur un long billet sous les pages
            int rows = Mathf.Max(1, Mathf.CeilToInt(Mathf.Min(pages.Count, 9) / 3f));
            float ky = 140f + rows * 284f - 30f - 98f + 64f; // revue PC 39 : billet de 128 de haut (le bas de 196 restait vide), même haut
            RectTransform keys = Ticket(c, "Raccourcis",
                "<b>1</b> à <b>0</b> : jouer la carte de ce rang   ·   <b>E</b> : finir le tour   ·   <b>clic droit</b> : reposer la carte visée   ·   <b>C</b> : la carte   ·   <b>D</b> : ton deck\n"
                + "<b>Échap</b> : le menu (règles, collection…)   ·   dans la Collection, les <b>flèches</b> feuillettent   ·   pour passer une cinématique, <b>maintiens</b> clic ou Espace 2 s\n"
                + "<i>Les chiffres et E se coupent dans les Réglages (CLAVIER EN COMBAT).</i>",
                "", 960f, ky, 1748f, 128f, 0f, null);
            foreach (TextMeshProUGUI tx in keys.GetComponentsInChildren<TextMeshProUGUI>()) { tx.enableAutoSizing = true; tx.fontSizeMin = 13; tx.richText = true; }
            DebugCollectionLast = "comment_jouer:" + pages.Count;
            return ky + 64f + 40f;
        }

        /// <summary>Le petit dessin d'une page : des pièces déjà dans le jeu.</summary>
        private void HowToPicture(RectTransform ticket, string pageTitle)
        {
            RectTransform pic = UiKit.Rect("Dessin", ticket);
            Local(pic, -274f + 68f, 34f, 116f, 160f); // sous le numéro romain
            pic.localScale = new Vector3(0.86f, 0.86f, 1f);
            void Sprite(string name, float w, float h, Color? tint = null)
            {
                Image im = Img(pic, name, "Dessin " + name);
                if (im.sprite == null) im.color = UiKit.Muted; else if (tint.HasValue) im.color = tint.Value;
                Local(im.rectTransform, 0, 0, w, h);
                im.preserveAspect = true;
            }
            void Card(Texture2D tex, float x, float y, float w, float tilt)
            {
                if (tex == null) return;
                RectTransform r = UiKit.Rect("Carte", pic);
                var ri = r.gameObject.AddComponent<RawImage>();
                ri.texture = tex; ri.raycastTarget = false;
                ri.uvRect = new Rect(0, 1f - 1f / Deck.Vfx.CardFlipbook.Rows, 1f / Deck.Vfx.CardFlipbook.Columns, 1f / Deck.Vfx.CardFlipbook.Rows);
                Local(r, x, y, w * 1.2f, w * 1.5625f * 1.2f);
                r.localEulerAngles = new Vector3(0, 0, tilt);
            }
            // le dessin suit le titre de la page (les pages ne sont pas les mêmes sur la grande carte et en chapitres)
            switch (pageTitle)
            {
                case "Le but": { string[] cl = { "rat", "crapaud", "hibou", "serpent" }; for (int k = 0; k < 4; k++) Card(FlipNamed(cl[k]), -22.5f + k * 15f, -8f + k * 6f, 48f, 9f - k * 6f); break; } // éventail plus petit : il sortait du billet à gauche et touchait le texte à droite
                case "Ton tour": Sprite("picto_main", 96, 96); break;
                case "Les anges": Card(FlipNamed("gabriel") ?? FlipNamed("clairon"), 0, 0, 96f, -3f); break;
                case "Les Marques et les états": Sprite("picto_oeil", 104, 68); break;
                case "La grande carte":
                case "Les étages": Sprite("picto_fleche", 92, 92); break;
                case "Le Chef et la Lanterne": Sprite("picto_couronne", 96, 96); break;
                case "Le Chef et la boule": Sprite("picto_boule", 104, 104); break;
                case "Ton deck et ta vie": Sprite("picto_coeur", 96, 96); break;
                case "Entre deux combats": Sprite("hotel_sonnette", 104, 104); break;
                case "Les événements":
                {
                    Texture2D rt = _codex.relics.Count > 0 ? RelicTex(_codex.relics[0].id) : null;
                    if (rt != null) { RectTransform r = UiKit.Rect("Relique", pic); var ri = r.gameObject.AddComponent<RawImage>(); ri.texture = rt; ri.raycastTarget = false; Local(r, 0, 0, 104, 104); }
                    else Sprite("picto_couronne", 96, 96);
                    break;
                }
                case "Le possédé": Sprite("picto_oeil", 104, 68, UiKit.Hex(0xe8573f)); break;
                case "L'enquête": Sprite("bulletin", 104, 72); break;
                default: Sprite("tampon_ordonne", 116, 60); break;
            }
        }

        // ------------------------------------------------------------------ cartes

        private static string RarityTitle(string r, int n)
        {
            bool pl = n > 1;
            switch ((r ?? "").ToLowerInvariant())
            {
                case "depart": return "Départ";
                case "commune": return pl ? "Communes" : "Commune";
                case "peucommune": return pl ? "Peu communes" : "Peu commune";
                case "rare": return pl ? "Rares" : "Rare";
                case "legendaire": return pl ? "Légendaires" : "Légendaire";
                case "mythique": return pl ? "Mythiques" : "Mythique";
                case "interdit": return pl ? "Souvenirs interdits" : "Souvenir interdit";
                case "jeton": return "Jetons";
                case "malediction": return pl ? "Malédictions" : "Malédiction";
                case "boss": return "Melchisédech";
                default: return string.IsNullOrEmpty(r) ? "Autres" : char.ToUpperInvariant(r[0]) + r.Substring(1);
            }
        }

        private float DrawClassCards(RectTransform c, F.CodexClassV cls)
        {
            if (cls == null) return 100f;
            TextMeshProUGUI head = Txt(c, "<b>" + cls.name + "</b>  ·  <b>" + cls.maxHp + " PV</b>  ·  <b>" + cls.mechanic + "</b>   <i>" + cls.innateName + " : " + cls.innateText + "</i>",
                26, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
            PlaceTL(head.rectTransform, 76, 4, 1768, 40);
            head.enableAutoSizing = true; head.fontSizeMin = 15; head.fontSizeMax = 26;
            float y = DrawCardGroups(c, cls.cards, 56f, null, cls);
            return y;
        }

        /// <summary>Les cartes rangées par rareté (un petit titre, le nombre, un trait) ; 8 par rangée.</summary>
        private float DrawCardGroups(RectTransform c, List<F.CardV> cards, float y, string intro, F.CodexClassV cls = null)
        {
            if (!string.IsNullOrEmpty(intro))
            {
                TextMeshProUGUI it = Txt(c, intro, 22, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                it.fontStyle = FontStyles.Italic;
                PlaceTL(it.rectTransform, 76, y - 16f, 1768, 34);
                y += 30f;
            }
            const float w = 190f, sx = 218f;
            float h = w * 1.5625f;
            foreach (var g in cards.GroupBy(k => k.rarity))
            {
                var list = g.ToList();
                TextMeshProUGUI gt = Txt(c, "<b>" + RarityTitle(g.Key, list.Count) + "</b>   <i><color=#6f6559>" + list.Count + (list.Count > 1 ? " cartes" : " carte") + "</color></i>", 25, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                PlaceTL(gt.rectTransform, 76, y, 600, 36);
                float tw = gt.GetPreferredValues().x;
                InkStroke(c, 76 + tw + 24f, y + 19f, 1768 - tw - 24f, 2, 0f);
                y += 44f;
                for (int i = 0; i < list.Count; i++)
                {
                    float cx = 76f + w * 0.5f + (i % 8) * sx, cy = y + h * 0.5f + (i / 8) * (h + 28f);
                    ColCard(c, list[i], cx, cy, w);
                }
                if (cls != null && g.Key == "depart") MechanicNote(c, cls, 76f + Mathf.Min(8, list.Count) * sx + 40f, y);
                y += Mathf.CeilToInt(list.Count / 8f) * (h + 28f) + 26f;
            }
            return y;
        }

        /// <summary>Une vraie face ; clic droit : la carte améliorée (et retour).</summary>
        private void ColCard(RectTransform parent, F.CardV card, float cx, float cy, float w)
        {
            string key = card.id + "#" + card.index + "#" + card.name;
            bool up = _colUp.Contains(key) && !string.IsNullOrEmpty(card.upName);
            RectTransform face = BuildFace(parent, "Carte " + card.name, card.classId, FlowType(card.kind), card.glyph,
                up ? card.upName : card.name, up ? card.upText : card.text, up ? card.upCost : card.cost, out Image frame, out Image glow, out _, card.id, card);
            Place(face, cx, cy, FaceW, FaceH);
            float s = w / FaceW;
            face.localScale = new Vector3(s, s, 1f);
            // Les Pages du Livre (20 décembre) : une carte d'une page que ce joueur n'a pas encore ouverte se montre fermée, avec son numéro
            if (card.page > Profile.Pages)
            {
                Image veil = Img(face, null, "Page fermée"); veil.color = UiKit.Hex(0x2a2622); veil.raycastTarget = false;
                UiKit.Stretch(veil.rectTransform);
                UiKit.InkOutline(veil.gameObject, 6f);
                TextMeshProUGUI pg = Txt(veil.rectTransform, "PAGE " + Deck.Rules.Arcana.ArcanaPages.Roman(card.page), 64, UiKit.Cream, true, TextAlignmentOptions.Center, 8);
                Local(pg.rectTransform, 0f, 40f, FaceW - 40f, 90f);
                TextMeshProUGUI hint = Txt(veil.rectTransform, "à gagner", 40, UiKit.Hex(0xbdb39c), false, TextAlignmentOptions.Center);
                hint.fontStyle = FontStyles.Italic;
                Local(hint.rectTransform, 0f, -50f, FaceW - 40f, 60f);
                DebugCollectionLocked++;
                DebugCollectionCards++;
                return;
            }
            if (up)
            {
                Image plus = Img(parent, "__aucun", "Améliorée"); plus.sprite = null; plus.color = UiKit.Ochre;
                Place(plus.rectTransform, cx + w * 0.5f - 6f, cy - w * 0.78f + 6f, 30, 30);
                TextMeshProUGUI pt = Txt(plus.rectTransform, "+", 26, UiKit.Ink, true); UiKit.Stretch(pt.rectTransform);
            }
            if (!string.IsNullOrEmpty(card.upName))
            {
                var trig = frame.gameObject.GetComponent<EventTrigger>();
                if (trig == null) trig = frame.gameObject.AddComponent<EventTrigger>();   // pas de « ?? » sur un composant Unity
                var e = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
                e.callback.AddListener(d =>
                {
                    if (!(d is PointerEventData p) || p.button != PointerEventData.InputButton.Right) return;
                    if (!_colUp.Add(key)) _colUp.Remove(key);
                    float keep = _colScroll;
                    DrawCollection();
                    ScrollCollection(keep - _colScroll);
                });
                trig.triggers.Add(e);
                frame.raycastTarget = true;
            }
            HoverLift.Add(frame, face, new Vector2(0f, -8f));
            DebugCollectionCards++;
        }

        /// <summary>À droite des cartes de départ : « Sa façon de jouer », avec un trait à la couleur de la classe.</summary>
        private void MechanicNote(RectTransform c, F.CodexClassV cls, float x, float y)
        {
            // 20 décembre (« des plus beaux menus ») : comme sur la fiche du héros, une ligne par façon de jouer, le nom en gras, une puce rouge
            float w = Mathf.Max(400f, 1844f - x);
            Image bar = Img(c, "__aucun", "Trait de classe"); bar.sprite = null; bar.color = ClassInk(cls.id);
            PlaceTL(bar.rectTransform, x, y + 16f, 5f, 250f);
            TextMeshProUGUI t = Txt(c, "SA FAÇON DE JOUER", 21, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(t.rectTransform, x + 30f, y + 14f, w - 34f, 34f);
            List<string> lines = TitleMenu.StyleLines(cls.mechanic, cls.mechanicText);
            float textW = w - 80f, room = 210f, size = 28f;
            var ts = new List<TextMeshProUGUI>();
            foreach (string s in lines)
            {
                TextMeshProUGUI l = Txt(c, s, size, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                l.textWrappingMode = TextWrappingModes.Normal; l.lineSpacing = 4f;
                ts.Add(l);
            }
            for (; size >= 17f; size -= 1f)
            {
                float total = 0f;
                foreach (TextMeshProUGUI l in ts) { l.fontSize = size; total += l.GetPreferredValues(l.text, textW, 0f).y + 10f; }
                if (total <= room) break;
            }
            float yy = y + 58f;
            foreach (TextMeshProUGUI l in ts)
            {
                float hgt = l.GetPreferredValues(l.text, textW, 0f).y;
                PlaceTL(l.rectTransform, x + 66f, yy, textW, hgt + 4f);
                Image dot = Img(c, "notes_puce", "Puce");
                if (dot.sprite != null) Place(dot.rectTransform, x + 44f, yy + size * 0.68f, 18, 18); else { dot.color = UiKit.Red; Place(dot.rectTransform, x + 44f, yy + size * 0.68f, 9, 9); }
                yy += hgt + 10f;
            }
        }

        // ------------------------------------------------------------------ reliques et fioles

        private float DrawItems(RectTransform c, List<(string id, string name, string text, bool relic)> items)
        {
            const float colW = 442f, rowH = 250f;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                float x = 76f + (i % 4) * colW, y = 14f + (i / 4) * rowH;
                RectTransform icon = UiKit.Rect("Icône " + it.name, c);
                PlaceTL(icon, x + colW * 0.5f - 60f - 10f, y, 120, 120);
                Texture2D tex = it.relic ? RelicTex(it.id) : FioleTex(it.id);
                if (tex != null) { var ri = icon.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false; }
                else
                {
                    Image p = icon.gameObject.AddComponent<Image>(); p.color = UiKit.Muted;
                    if (it.id.Length == 0) { TextMeshProUGUI q = Txt(icon, "?", 72, UiKit.Cream, true, TextAlignmentOptions.Center); q.raycastTarget = false; UiKit.Stretch(q.rectTransform); } // pas encore gagnée
                }
                TextMeshProUGUI n = Txt(c, it.name, 23, UiKit.Ink, true, TextAlignmentOptions.Top);
                PlaceTL(n.rectTransform, x, y + 126f, colW - 20f, 32f);
                n.enableAutoSizing = true; n.fontSizeMin = 14; n.fontSizeMax = 23;
                TextMeshProUGUI t = Txt(c, it.text, 18, UiKit.Ink, false, TextAlignmentOptions.Top);
                t.textWrappingMode = TextWrappingModes.Normal;
                t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 18;
                PlaceTL(t.rectTransform, x + 10f, y + 160f, colW - 40f, 80f);
                DebugCollectionCards++;
            }
            return 14f + Mathf.CeilToInt(items.Count / 4f) * rowH;
        }

        /// <summary>Pour le test : trophées rangés à part dans l'onglet des reliques, et le bas du dernier (en px du contenu).</summary>
        public int DebugCollectionTrophies;
        public float DebugCollectionTrophyBottom;
        public string DebugCollectionTrophyHow = "";

        /// <summary>
        /// Les trophées, sous la grille des reliques : un titre, puis pour chacun son dessin, son nom, ce qu'il fait,
        /// et la seule façon de le gagner (« Le Diable par la Queue » : en battant le possédé quand il se révèle).
        /// </summary>
        private float DrawTrophies(RectTransform c, List<F.RelicV> list, float y)
        {
            DebugCollectionTrophies = list.Count; DebugCollectionTrophyBottom = 0f; DebugCollectionTrophyHow = "";
            if (list.Count == 0) return y;
            y += 6f;
            string head = list.Count > 1 ? "Trophées" : "Trophée";
            TextMeshProUGUI gt = Txt(c, "<b>" + head + "</b>   <i><color=#6f6559>ne sort d'aucun coffre</color></i>", 25, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
            PlaceTL(gt.rectTransform, 76, y, 700, 36);
            float tw = gt.GetPreferredValues().x;
            InkStroke(c, 76 + tw + 24f, y + 19f, 1768 - tw - 24f, 2, 0f);
            y += 54f;
            foreach (F.RelicV r in list)
            {
                RectTransform icon = UiKit.Rect("Icône " + r.name, c);
                PlaceTL(icon, 96, y, 120, 120);
                Texture2D tex = RelicTex(r.id);
                if (tex != null) { var ri = icon.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false; }
                else { Image p = icon.gameObject.AddComponent<Image>(); p.color = UiKit.Muted; }
                Image crown = Img(c, "picto_couronne", "Trophée");
                crown.raycastTarget = false;
                PlaceTL(crown.rectTransform, 252, y + 4f, 40, 40);
                TextMeshProUGUI n = Txt(c, r.name, 27, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
                PlaceTL(n.rectTransform, 304, y + 4f, 1100f, 40f);
                TextMeshProUGUI t = Txt(c, r.text, 21, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                PlaceTL(t.rectTransform, 252, y + 50f, 1500f, 30f);
                TextMeshProUGUI hw = Txt(c, r.how, 19, UiKit.Muted, false, TextAlignmentOptions.TopLeft);
                hw.fontStyle = FontStyles.Italic;
                hw.textWrappingMode = TextWrappingModes.Normal;
                hw.enableAutoSizing = true; hw.fontSizeMin = 14; hw.fontSizeMax = 19;
                PlaceTL(hw.rectTransform, 252, y + 84f, 1500f, 36f);
                DebugCollectionCards++;
                DebugCollectionTrophyHow = r.how;
                y += 134f;
                DebugCollectionTrophyBottom = y;
            }
            return y;
        }

        // ------------------------------------------------------------------ anges

        private float DrawFoes(RectTransform c)
        {
            float y = 4f;
            const float colW = 442f, cardW = 150f;
            float cardH = cardW * 1.5625f, blockH = cardH + 40f;
            foreach (var g in _codex.foes.GroupBy(f => f.chapter).OrderBy(g => g.Key == 0 ? 99 : g.Key))
            {
                var list = g.ToList();
                string head = g.Key == 0 ? "Partie courte et renforts" : "Chapitre " + g.Key;
                TextMeshProUGUI gt = Txt(c, "<b>" + head + "</b>   <i><color=#6f6559>" + list.Count + (list.Count > 1 ? " anges" : " ange") + "</color></i>", 25, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                PlaceTL(gt.rectTransform, 76, y, 600, 36);
                float tw = gt.GetPreferredValues().x;
                InkStroke(c, 76 + tw + 24f, y + 19f, 1768 - tw - 24f, 2, 0f);
                y += 50f;
                for (int i = 0; i < list.Count; i++)
                {
                    F.CodexFoeV f = list[i];
                    float x = 76f + (i % 4) * colW, top = y + (i / 4) * blockH;
                    FoeBlock(c, f, x, top, cardW, cardH, colW);
                }
                y += Mathf.CeilToInt(list.Count / 4f) * blockH + 20f;
            }
            return y;
        }

        private void FoeBlock(RectTransform c, F.CodexFoeV f, float x, float top, float cardW, float cardH, float colW)
        {
            string cardName = _art != null ? _art.MonsterCardName(f.id, 0, f.boss) : f.id;
            Texture2D flip = FlipNamed(cardName);
            float cx = x + cardW * 0.5f + 4f, cy = top + cardH * 0.5f + 6f;
            RectTransform card = flip != null
                ? BigCard(c, flip, Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, cx, cy, cardW, cardH, (f.hp % 3 - 1) * 0.8f)
                : null;
            if (card == null)
            {
                Image ph = Img(c, "carte_dos", "Dos"); Place(ph.rectTransform, cx, cy, cardW, cardH); card = ph.rectTransform;
            }
            string tag = f.boss ? "  ·  gardien" : f.elite ? "  ·  élite" : "";
            TextMeshProUGUI n = Txt(c, f.name, 24, UiKit.Ink, true, TextAlignmentOptions.TopLeft);
            PlaceTL(n.rectTransform, x + cardW + 22f, top + 4f, colW - cardW - 40f, 32f);
            n.enableAutoSizing = true; n.fontSizeMin = 14; n.fontSizeMax = 24;
            TextMeshProUGUI hp = Txt(c, f.hp + " PV" + tag, 19, UiKit.Red, true, TextAlignmentOptions.TopLeft);
            PlaceTL(hp.rectTransform, x + cardW + 22f, top + 38f, colW - cardW - 40f, 26f);
            TextMeshProUGUI r = Txt(c, (string.IsNullOrEmpty(f.ruleName) ? "" : "<b>" + f.ruleName + "</b>. ") + f.rule, 18, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            r.textWrappingMode = TextWrappingModes.Normal;
            r.enableAutoSizing = true; r.fontSizeMin = 12; r.fontSizeMax = 18;
            PlaceTL(r.rectTransform, x + cardW + 22f, top + 68f, colW - cardW - 40f, cardH - 60f);
            Image hit = Img(c, "__aucun", "Clic " + f.name); hit.sprite = null; hit.color = new Color(1, 1, 1, 0.004f);
            hit.canvasRenderer.cullTransparentMesh = false;
            Place(hit.rectTransform, cx, cy, cardW + 10f, cardH + 10f);
            RectTransform cardRt = card;
            MakeClickable(hit, () => PlayFoeShow(c, cardRt, f, cx, cy, cardW));
            HoverLift.Add(hit, card, new Vector2(0f, -6f));
            DebugCollectionCards++;
        }

        /// <summary>Au clic : l'ange joue son coup sur place, puis sa fin ; sa carte revient ensuite.</summary>
        public void PlayFoeShow(RectTransform parent, RectTransform card, F.CodexFoeV f, float cx, float cy, float w)
        {
            float k = w / 250f;
            float t0 = Now;
            Texture2D strike = StrikeSheet(f.strike);
            float strikeLen = strike != null ? StrikeFrames / StrikeFps : 0f;
            if (strike != null) ColSheet(parent, strike, StrikeCols, StrikeRows, StrikeFrames, StrikeFps, cx, cy - 70f * k, 640f * k, 800f * k, t0);
            Texture2D death = DeathSheet(f.death);
            if (death != null)
            {
                float d0 = t0 + strikeLen + 0.1f;
                ColSheet(parent, death, DeathCols, DeathRows, DeathFrames, DeathFps, cx, cy - 70f * k, 640f * k, 800f * k, d0);
                var gs = card.GetComponentsInChildren<Graphic>();
                bool hidden = false;
                _colAnims.Add(now =>
                {
                    if (card == null) return false;
                    bool hide = now >= d0 + 1f / DeathFps && now < d0 + DeathFrames / DeathFps + 0.3f; // la planche tient sa dernière image (le tas de cendre) ce temps-là
                    if (hide != hidden) { hidden = hide; foreach (Graphic g in gs) if (g != null) g.canvasRenderer.SetAlpha(hide ? 0f : 1f); }
                    return now < d0 + DeathFrames / DeathFps + 0.35f;
                });
            }
            Sfx.Play("coup_ange");
            StrikeSound(f.strike);
            DebugCollectionLast = "ange:" + f.id + ":" + f.strike + ":" + f.death;
        }

        private void ColSheet(RectTransform parent, Texture2D sheet, int cols, int rows, int frames, float fps, float cx, float cy, float w, float h, float t0)
        {
            RectTransform rt = UiKit.Rect("Planche", parent);
            Place(rt, cx, cy, w, h);
            var ri = rt.gameObject.AddComponent<RawImage>();
            ri.texture = sheet; ri.raycastTarget = false; ri.enabled = false;
            _colAnims.Add(now =>
            {
                if (rt == null) return false;
                float t = now - t0;
                if (t < 0f) return true;
                if (t >= frames / fps) { DestroyNow(rt.gameObject); return false; }
                ri.enabled = true;
                int fr = Mathf.Clamp(Mathf.FloorToInt(t * fps), 0, frames - 1);
                ri.uvRect = new Rect(fr % cols / (float)cols, 1f - (fr / cols + 1) / (float)rows, 1f / cols, 1f / rows);
                return true;
            });
        }

        /// <summary>Tests : joue le premier ange de la liste (coup puis fin).</summary>
        public bool DebugPlayFirstFoe()
        {
            if (_colContent == null) return false;
            Image hit = _colContent.GetComponentsInChildren<Image>().FirstOrDefault(i => i.name.StartsWith("Clic "));
            if (hit == null) return false;
            hit.GetComponent<Button>()?.onClick.Invoke();
            return true;
        }

        // ------------------------------------------------------------------ lexique

        private float DrawLexicon(RectTransform c)
        {
            var ks = _codex.keywords;
            int half = (ks.Count + 1) / 2;
            float[] ys = { 10f, 10f };
            for (int i = 0; i < ks.Count; i++)
            {
                int col = i < half ? 0 : 1;
                float x = 76f + col * 900f;
                F.KeywordV kw = ks[i];
                TextMeshProUGUI t = Txt(c, "<b>" + kw.name + "</b>  " + kw.text, 21, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                t.textWrappingMode = TextWrappingModes.Normal;
                float th = t.GetPreferredValues(t.text, 840f, 0f).y + 6f;
                PlaceTL(t.rectTransform, x + (kw.classId.Length > 0 ? 18f : 0f), ys[col], 840f, th);
                if (kw.classId.Length > 0)
                {
                    Image dot = Img(c, "__aucun", "Classe"); dot.sprite = null; dot.color = ClassInk(kw.classId);
                    PlaceTL(dot.rectTransform, x, ys[col] + 6f, 6f, Mathf.Min(th - 8f, 22f));
                }
                ys[col] += th + 14f;
                DebugCollectionCards++;
            }
            return Mathf.Max(ys[0], ys[1]);
        }
    }
}
