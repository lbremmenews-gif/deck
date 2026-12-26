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
        private static readonly string[] ColTabs = { "Comment jouer", "Rat", "Crapaud", "Hibou", "Serpent", "Pour tous", "Melchisedec", "Reliques", "Fioles", "Anges", "Lexique", "Poisson", "Chien" };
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
            _colOnly = true; NoCats();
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
            _htPage = 0;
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
                if (Mathf.Abs(wy) > 0.01f && !HowToWheel(-wy)) ScrollCollection(-Mathf.Sign(wy) * 90f);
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
                if (ColIsBook)
                {
                    // « Comment jouer » et le Lexique : une page à la fois (CombatScreen.HowTo.cs)
                    if (kb.downArrowKey.wasPressedThisFrame || kb.pageDownKey.wasPressedThisFrame) { HowToGo(_htPage + 1); return; }
                    if (kb.upArrowKey.wasPressedThisFrame || kb.pageUpKey.wasPressedThisFrame) { HowToGo(_htPage - 1); return; }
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
            ColCover(_colLayer);
            TextMeshProUGUI title = Txt(_colLayer, "Collection", 64, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft, 1);
            PlaceTL(title.rectTransform, 76, 30, 700, 84);
            Gothic(title, "Collection");
            TextMeshProUGUI esc = Txt(_colLayer, "Flèches : feuilleter   ·   Échap : refermer", 24, UiKit.Cream, false, TextAlignmentOptions.MidlineRight);
            esc.fontStyle = FontStyles.Italic;
            PlaceTL(esc.rectTransform, 1160, 56, 600, 40); // le texte grandit vers la gauche (aligné à droite, finit toujours à x 1760)
            Image cross = Img(_colLayer, "__aucun", "Croix");
            cross.sprite = null; cross.color = new Color(1, 1, 1, 0.004f); cross.canvasRenderer.cullTransparentMesh = false;
            Place(cross.rectTransform, 1810, 76, 56, 56);
            InkStrokeLocal(cross.rectTransform, 0, 0, 40, 5, 45f);
            InkStrokeLocal(cross.rectTransform, 0, 0, 40, 5, -45f);
            foreach (Image st in cross.GetComponentsInChildren<Image>()) if (st != cross) st.color = UiKit.Cream; // sur la couverture bleue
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
                case 5: h = DrawSharedCards(_colContent); break;
                case 6: h = DrawBossCards(_colContent); break;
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

        // la couverture du Livre, en haut de la Collection : le cobalt et les filets d'or de l'écran d'accueil
        private static readonly Color CcBlue = UiKit.Hex(0x244a90), CcGold = UiKit.Hex(0xe8c25a);
        private const float CcLine = 184f, CcRays = 2700f;

        /// <summary>
        /// Derrière le titre et les onglets, la couverture bleue du Livre et ses rayons (24 décembre : treize onglets de papier sur une page de
        /// papier, le haut de l'écran était tout beige). La page crème commence au trait des onglets.
        /// </summary>
        private void ColCover(RectTransform layer)
        {
            RectTransform clip = UiKit.Rect("Couverture", layer);
            PlaceTL(clip, -400f, -400f, StageW + 800f, 400f + CcLine);
            clip.gameObject.AddComponent<RectMask2D>();
            Image flat = Img(clip, "__aucun", "Cobalt"); flat.sprite = null; flat.color = CcBlue; flat.raycastTarget = false; UiKit.Stretch(flat.rectTransform);
            Image rays = Img(clip, "notes_rayons", "Rayons"); rays.raycastTarget = false;
            if (rays.sprite == null) rays.enabled = false;
            rays.color = UiKit.Glow(CcBlue, 0.13f);
            Local(rays.rectTransform, 0f, (400f + CcLine) * 0.5f, CcRays, CcRays); // ils se lèvent derrière la page
            RectTransform spin = rays.rectTransform;
            _colAnims.Add(now => { if (spin == null) return false; spin.localEulerAngles = new Vector3(0f, 0f, Mathf.Floor(Time.unscaledTime * 8f) * 0.15f % 360f); return true; });
            foreach (var (y, h) in new[] { (12f, 4f), (21f, 1.5f) })
            {
                Image thread = Img(layer, "__aucun", "Filet d'or"); thread.sprite = null; thread.color = CcGold; thread.raycastTarget = false;
                PlaceTL(thread.rectTransform, -400f, y, StageW + 800f, h);
            }
            Image edge = Img(layer, "__aucun", "Bord de la page"); edge.sprite = null; edge.color = UiKit.Ink; edge.raycastTarget = false;
            PlaceTL(edge.rectTransform, -400f, CcLine - 2f, StageW + 800f, 5f);
        }

        private void DrawColTabs()
        {
            // 20 décembre (polir) : de vrais intercalaires de papier posés sur le trait de la page (Resources/Ui/onglet_papier,
            // Docs/maquette-vfx/onglet.js). Les fermés passent derrière la page (le trait les coupe), plus sombres ; l'ouvert est
            // plus haut, couleur de la page, le trait s'interrompt sous lui et un liseré à la couleur de la classe le coiffe.
            // Sans le dessin : l'ancienne rangée de mots soulignés.
            if (_art == null || _art.Ui("onglet_papier") == null) { DrawColTabsPlain(); return; }
            // 24 décembre : treize mots tassés, en petit. Les héros sont devenus leurs médaillons ; les mots ont repris leur place et leur taille.
            const float x0 = 76f, full = 1760f, line = 184f, gap = -8f; // 8 px de marge avant le bord du trait (revue PC 24 : 1844 pile) // les intercalaires se chevauchent un peu, comme dans un classeur
            float size = 28f, pad = 21f;
            List<int> order = ColOrder();
            var words = new List<float>(); // la largeur du mot, 0 pour un médaillon seul
            foreach (int id in order)
            {
                bool shown = !ColHasFace(id) || id == _colTab;
                if (!shown) { words.Add(0f); continue; }
                TextMeshProUGUI probe = Txt(_colLayer, ColTabs[id], size, UiKit.Ink, id == _colTab);
                words.Add(probe.Measure(ColTabs[id]).x);
                DestroyNow(probe.gameObject);
            }
            int n = order.Count, faces = order.Count(ColHasFace);
            float fixedW = (n - 1) * gap + (n - faces) * pad * 2f + faces * CtFaceTab + (ColHasFace(_colTab) ? CtFaceOpen : 0f);
            float k = Mathf.Min(1f, (full - fixedW) / Mathf.Max(1f, words.Sum()));
            size *= k;
            pad += Mathf.Clamp((full - words.Sum() * k - fixedW) / (2f * Mathf.Max(1, n - faces)), 0f, 14f);
            var rects = new List<(int id, float x, float w)>();
            float x = x0;
            for (int i = 0; i < n; i++)
            {
                float w = words[i] * k + (ColHasFace(order[i]) ? CtFaceTab + (order[i] == _colTab ? CtFaceOpen : 0f) : pad * 2f);
                rects.Add((order[i], x, w)); x += w + gap;
            }
            DebugColTabsRight = x - gap;
            DebugColTabCenters = rects.ToDictionary(q => q.id, q => new Vector2(q.x + q.w * 0.5f, line - 22f));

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
        /// <summary>Pour les essais : le milieu de chaque onglet, à l'écran (1920 x 1080, y vers le bas).</summary>
        public Dictionary<int, Vector2> DebugColTabCenters = new Dictionary<int, Vector2>();

        // l'onglet d'un héros : son médaillon (CtFace de côté, un peu plus haut que le papier) ; ouvert, son nom à côté (CtFaceOpen de plus que le mot)
        private const float CtFace = 60f, CtFaceTab = 86f, CtFaceOpen = 14f;
        private bool ColHasFace(int id) => ColClass[id].Length > 0 && _art != null && _art.Ui("lien_rond_" + ColClass[id]) != null;

        /// <summary>Un intercalaire : papier en neuf tranches, nom au milieu, clic pour ouvrir.</summary>
        private void ColTab(int id, float x, float w, float size, bool on, float line)
        {
            float top = on ? line - 58f : line - 48f, bottom = on ? line + 5f : line + 1f;
            Image tab = Img(_colLayer, "onglet_papier", "Onglet " + ColTabs[id]);
            tab.type = Image.Type.Sliced; tab.pixelsPerUnitMultiplier = 2f;
            bool face = ColHasFace(id);
            Color shut = new Color(0.88f, 0.83f, 0.73f, 1f);
            tab.color = on ? Color.white : face ? Color.Lerp(shut, ClassInk(ColClass[id]), 0.42f) : shut;
            PlaceTL(tab.rectTransform, x, top, w, bottom - top);
            tab.raycastTarget = true;
            int t = id;
            var b = tab.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Sfx.Play("onglet"); ShowCollectionTab(t); });
            if (on)
            {
                Color c = ColClass[id].Length > 0 ? ClassInk(ColClass[id]) : UiKit.Red;
                Image band = Img(_colLayer, "__aucun", "Liseré"); band.sprite = null; band.color = c; band.raycastTarget = false;
                float bx = face ? x + CtFaceTab - 14f : x + 15f; // après le médaillon
                Place(band.rectTransform, (bx + x + w - 15f) * 0.5f, top + 12f, x + w - 15f - bx, 5f);
                band.rectTransform.localEulerAngles = new Vector3(0, 0, -0.6f);
            }
            if (face)
            {
                Image medal = Img(_colLayer, "lien_rond_" + ColClass[id], "Médaillon " + ColTabs[id]); medal.preserveAspect = true; medal.raycastTarget = false;
                Place(medal.rectTransform, on ? x + CtFaceTab * 0.5f - 2f : x + w * 0.5f, line - 29f, CtFace, CtFace);
                if (!on)
                {
                    HoverLift.Add(tab, medal.rectTransform, new Vector2(0f, -5f));
                    F.CodexClassV cls = _codex.classes.FirstOrDefault(q => q.id == ColClass[id]);
                    if (cls != null) TipOnText(tab.rectTransform, cls.name, cls.maxHp + " PV. " + cls.mechanic + ".", cls.id);
                    return;
                }
            }
            float lx = face ? x + CtFaceTab - 8f : x + 10f, lw = face ? w - CtFaceTab : w - 20f;
            TextMeshProUGUI label = Txt(_colLayer, ColTabs[id], size, on ? UiKit.Ink : UiKit.Hex(0x453d33), on, TextAlignmentOptions.Center);
            PlaceTL(label.rectTransform, lx, top + (on ? 12f : 2f), lw, bottom - top - (on ? 16f : 6f));
            label.textWrappingMode = TextWrappingModes.NoWrap;
            if (!on) HoverLift.Add(tab, label.rectTransform, new Vector2(0f, -3f));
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
                widths.Add(probe.Measure(ColTabs[id]).x);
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
                case "atout": return pl ? "Atouts" : "Atout";
                case "jeton": return "Jetons";
                case "malediction": return pl ? "Malédictions" : "Malédiction";
                case "boss": return "Melchisedec";
                default: return string.IsNullOrEmpty(r) ? "Autres" : char.ToUpperInvariant(r[0]) + r.Substring(1);
            }
        }

        /// <summary>Les cartes rangées par rareté (un petit titre, le nombre, un trait) ; 8 par rangée.</summary>
        private float DrawCardGroups(RectTransform c, List<F.CardV> cards, float y, string intro, string skip = null)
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
            foreach (var g in cards.Where(k => k.rarity != skip).GroupBy(k => k.rarity))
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
                Image veil = Img(face, "carte_fermee", "Page fermée"); veil.raycastTarget = false; // l'œil du Livre, fermé (24 décembre ; avant, un rectangle noir)
                UiKit.Stretch(veil.rectTransform);
                if (veil.sprite == null) { veil.color = UiKit.Hex(0x2a2622); UiKit.InkOutline(veil.gameObject, 6f); }
                TextMeshProUGUI pg = Txt(veil.rectTransform, "PAGE " + Deck.Rules.Arcana.ArcanaPages.Roman(card.page), 54, UiKit.Cream, true, TextAlignmentOptions.Center, 6);
                Local(pg.rectTransform, 0f, 92f, FaceW - 90f, 80f); pg.textWrappingMode = TextWrappingModes.NoWrap; pg.enableAutoSizing = true; pg.fontSizeMin = 30; pg.fontSizeMax = 54;
                TextMeshProUGUI hint = Txt(veil.rectTransform, "à gagner", 40, UiKit.Hex(0xbdb39c), false, TextAlignmentOptions.Center);
                hint.fontStyle = FontStyles.Italic;
                Local(hint.rectTransform, 0f, 152f, FaceW - 90f, 56f);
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

        // ------------------------------------------------------------------ reliques et fioles

        /// <summary>Pour le test : trophées rangés à part dans l'onglet des reliques, et le bas du dernier (en px du contenu).</summary>
        public int DebugCollectionTrophies;
        public float DebugCollectionTrophyBottom;
        public string DebugCollectionTrophyHow = "";

        // ------------------------------------------------------------------ anges

        private void FoeBlock(RectTransform c, F.CodexFoeV f, float x, float top, float cardW, float cardH, float colW)
        {
            string cardName = f.chapter == 0 ? "possede" : _art != null ? _art.MonsterCardName(f.id, 0, f.boss) : f.id; // « Parmi vous » : le possédé (Gabriel, avant)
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
            TextMeshProUGUI n = Txt(c, f.name, 28, UiKit.Ink, true, TextAlignmentOptions.TopLeft);
            PlaceTL(n.rectTransform, x + cardW + 28f, top + 6f, colW - cardW - 60f, 38f);
            n.enableAutoSizing = true; n.fontSizeMin = 16; n.fontSizeMax = 28;
            TextMeshProUGUI hp = Txt(c, f.hp > 1 ? f.hp + " PV" + tag : "une carte de héros", 21, UiKit.Red, true, TextAlignmentOptions.TopLeft);
            PlaceTL(hp.rectTransform, x + cardW + 28f, top + 46f, colW - cardW - 60f, 30f);
            TextMeshProUGUI r = Txt(c, (string.IsNullOrEmpty(f.ruleName) ? "" : "<b>" + f.ruleName.TrimEnd('.') + "</b>. ") + FoeRule(f), 21, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            r.textWrappingMode = TextWrappingModes.Normal;
            r.enableAutoSizing = true; r.fontSizeMin = 13; r.fontSizeMax = 21; r.lineSpacing = 6f;
            PlaceTL(r.rectTransform, x + cardW + 28f, top + 86f, colW - cardW - 60f, cardH - 76f);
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
            var ri = rt.gameObject.AddComponent<StrikeCell>();
            ri.texture = sheet; ri.raycastTarget = false; ri.enabled = false; ri.soft = StrikeCell.FromSky;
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
    }
}
