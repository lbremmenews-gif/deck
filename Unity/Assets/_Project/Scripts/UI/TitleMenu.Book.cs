using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Le menu principal est le Livre (demande de Loïc du 12 décembre : « je voudrais que l'écran du menu principal soit le livre, qu'on
    /// clique sur l'œil pour ouvrir le livre et qu'on choisisse si on veut jouer seul ou à plusieurs »). Au lancement, le Livre des films est
    /// fermé sur une table ; l'œil de sa couverture suit la souris. Échap referme le Livre.
    /// Le soir du 12 : « quand on clique sur l'œil il faut qu'il s'ouvre comme un livre pour arriver sur le menu ». Le livre fermé a donc la
    /// taille d'une page du livre ouvert : on le tire devant soi, sa couverture tourne autour du dos en perspective (BookLeaf) et se pose à
    /// gauche, où son revers devient la page de gauche ; puis on se penche sur la double page, qui remplit l'écran (le titre et les choix à
    /// gauche, l'échelle et l'œil à droite). Échap joue l'inverse. Un clic ou une touche pendant le mouvement l'achève tout de suite.
    /// Dessins : Docs/maquette-vfx/livremenu.js (Decors/menu_table, Decors/livre_ouvert, Ui/livre_couverture, Ui/livre_tranche, Ui/livre_pupille) ;
    /// l'ouverture image par image hors d'Unity : Docs/maquette-vfx/livreouvre.js (mêmes nombres qu'ici). S'il manque un dessin, rien ne change :
    /// l'écran de démarrage s'affiche comme avant, sans livre.
    /// </summary>
    public sealed partial class TitleMenu
    {
        // la place des pages dans le cadre du livre ouvert (l'image de l'écran de démarrage y est réduite, rien n'est coupé par le bord)
        private const float PageX0 = 40f, PageY0 = 30f, PageW = 1840f, PageH = 1016f;
        // le plat de la couverture (Ui/livre_couverture, 948 x 1056) : la moitié droite du livre ouvert, son coin haut gauche en (960, 12) ;
        // le dos est son bord gauche ; l'œil est en (489, 446) sur le plat
        private const float FaceX0 = 960f, FaceY0 = 12f, FaceW = 948f, FaceH = 1056f, FaceEyeX = 489f, FaceEyeY = 446f;
        // la tranche du livre fermé (Ui/livre_tranche, 980 x 1096) : le bloc des pages et le carton du dessous, au même coin que le plat
        private const float TrancheW = 980f, TrancheH = 1096f;
        // le revers de la couverture : la moitié gauche du cadre (le carton, de x 14 à 960) et du fond peint (la page, de x 40 à 960)
        private const float BackBoardW = 946f, BackPageW = 920f;
        // le livre fermé sur la table, réduit à 0,82 : sa page et sa tranche au milieu de l'écran (le milieu du livre ouvert tombe en (ClosedOx, ClosedOy))
        private const float ClosedScale = 0.82f, ClosedOx = 960f - ClosedScale * 486f, ClosedOy = 520f;
        // l'œil de la couverture à l'écran, et le soleil autour de lui (là où un clic ouvre le Livre)
        private const float CoverEyeX = ClosedOx + ClosedScale * FaceEyeX, CoverEyeY = ClosedOy + ClosedScale * (FaceY0 + FaceEyeY - 540f), CoverEyeRadius = 200f;
        // l'ouverture, en secondes : on tire le livre devant soi, la couverture tourne et se pose à gauche, on se penche sur la double page
        private const float SlideEnd = 0.5f, FlipStart = 0.18f, FlipEnd = 1.25f, ZoomStart = 1.15f, ZoomEnd = 1.65f;
        /// <summary>Durée de l'ouverture du Livre.</summary>
        public const float BookOpenSeconds = 1.7f;
        // la fermeture (Échap devant le menu) : on se redresse, la couverture revient sur la page de droite, le livre retourne au milieu
        private const float CloseZoomEnd = 0.4f, CloseFlipStart = 0.2f, CloseFlipEnd = 1.1f, CloseSlideStart = 0.9f;
        /// <summary>Durée de la fermeture du Livre.</summary>
        public const float BookCloseSeconds = 1.35f;
        public const string CoverHintText = "Clique sur l'œil pour ouvrir le Livre.";
        /// <summary>La même phrase quand une partie solo est sauvegardée : le billet « UNE PARTIE T'ATTEND » n'est que sur la double page, Livre ouvert.</summary>
        public const string CoverHintSaved = "Une partie t'attend dans le Livre : clique sur l'œil pour la reprendre.";

        private RawImage _tableBack, _castShadow;
        private Image _bookShadow, _tranche, _candleFlame, _candleGlow;
        private RectTransform _candle; // la bougie posée sur la table (menutable.js) : sa lueur et sa flamme
        private RectTransform _bookClip, _bookImage, _coverLayer;
        private RectMask2D _bookMask;
        private BookLeaf _face, _facePupil, _backFond, _backFrame;
        private TextMeshProUGUI _coverHint;
        private CanvasGroup _sceneGroup, _pageGroup;
        private bool _hasBook, _bookOpen, _eyeHover, _closing;
        private float _moveAt = -10f, _pageFadeAt = -10f, _coverBlinkUntil, _coverNextBlink;
        // la pupille de la couverture : son décalage vers la souris (en pixels du livre), son clignement, sa taille quand la souris est sur l'œil
        private Vector2 _pupilOff;
        private float _pupilOpen = 1f, _pupilWide = 1f;
        // le livre à l'écran : un point (x, y) du livre ouvert se voit en (_bookOx + _bookS (x - 960), _bookOy + _bookS (y - 540)) ; l'angle de la couverture
        private float _bookS = 1f, _bookOx = 960f, _bookOy = 540f, _bookTheta = Mathf.PI;

        /// <summary>Pour les essais : les dessins du Livre sont là ; le Livre est ouvert ; on est devant sa couverture.</summary>
        public bool DebugHasBook => _hasBook;
        public bool DebugBookOpen => _bookOpen;
        public bool DebugOnCover => _current == Page.Cover;
        /// <summary>Pour les essais : le Livre est en train de s'ouvrir, ou de se refermer.</summary>
        public bool DebugBookOpening => _moveAt > -1f && !_closing;
        public bool DebugBookClosing => _moveAt > -1f && _closing;
        /// <summary>Pour les essais : l'angle de la couverture (0 : fermée ; π : posée à gauche) et l'échelle du livre à l'écran.</summary>
        public float DebugCoverAngle => _bookTheta;
        public float DebugBookScale => _bookS;
        /// <summary>Pour les essais : le centre de l'œil de la couverture, sur la toile de 1920 x 1080.</summary>
        public static Vector2 DebugCoverEye => new Vector2(CoverEyeX, CoverEyeY);

        /// <summary>Le milieu de la page de gauche, où s'écrivent le titre et les choix (660 sans le Livre).</summary>
        private float MenuX => _hasBook ? 500f : 660f;
        /// <summary>La souris, ramenée dans le repère de l'image de la double page (la pupille, les cartes au pied de l'échelle).</summary>
        private Vector2 ToPage(Vector2 m) => _hasBook ? new Vector2((m.x - PageX0) * StageW / PageW, (m.y - PageY0) * StageH / PageH) : m;

        /// <summary>La table, l'ombre du livre et sa tranche, puis la découpe où vit la double page. À appeler avant de construire la scène.</summary>
        private void BuildBookBack()
        {
            Texture2D table = DecorTex("menu_table");
            _hasBook = table != null && DecorTex("livre_ouvert") != null && _art != null && _art.Ui("livre_couverture") != null;
            _bookOpen = !_hasBook;
            if (!_hasBook) return;
            _tableBack = Raw(_stage, "Table", table);
            Stretch(_tableBack.rectTransform);
            _candle = UiKit.Rect("Bougie", _stage);
            CenterRect(_candle, 0f, 0f, StageW, StageH);
            _candleGlow = Img(_candle, "table_lueur", "Lueur"); Local(_candleGlow.rectTransform, CandleX - StageW * 0.5f, CandleY - StageH * 0.5f, 480f, 480f);
            _candleFlame = Img(_candle, "table_flamme", "Flamme"); Local(_candleFlame.rectTransform, CandleX - StageW * 0.5f, CandleY + 20f - StageH * 0.5f, 56f, 88f);
            _candleFlame.rectTransform.pivot = new Vector2(0.5f, 6f / 88f); // le pied de la flamme
            _candle.gameObject.SetActive(_candleFlame.sprite != null && _candleGlow.sprite != null);
            TickCandle();
            _bookShadow = SoftShadow(_stage, "Ombre du Livre");
            _tranche = Img(_stage, "livre_tranche", "Tranche du Livre fermé");
            _tranche.color = Color.white;
            if (_tranche.sprite == null) _tranche.enabled = false;
            // la scène (la double page) est rangée dans cette découpe : tant que la couverture est fermée ou en l'air, seule la page de droite se voit
            _bookClip = UiKit.Rect("Découpe du Livre", _stage);
            _bookMask = _bookClip.gameObject.AddComponent<RectMask2D>();
            _bookMask.enabled = false;
            CenterRect(_bookClip, 0f, 0f, StageW, StageH);
        }

        /// <summary>Où ranger la scène : dans la découpe du Livre s'il y en a un, sinon sur la toile.</summary>
        private Transform SceneParent => _bookClip != null ? (Transform)_bookClip : _stage;

        /// <summary>Le conteneur de l'image de la double page (le fond peint, la pupille, les quatre cartes) : réduit à la place des pages.</summary>
        private Transform BookImageHost()
        {
            if (!_hasBook) return _scene;
            _bookImage = UiKit.Rect("Image de la double page", _scene);
            _bookImage.anchorMin = _bookImage.anchorMax = new Vector2(0.5f, 0.5f);
            _bookImage.pivot = new Vector2(0.5f, 0.5f);
            _bookImage.sizeDelta = new Vector2(StageW, StageH);
            _bookImage.anchoredPosition = new Vector2(PageX0 + PageW * 0.5f - StageW * 0.5f, -(PageY0 + PageH * 0.5f - StageH * 0.5f));
            _bookImage.localScale = new Vector3(PageW / StageW, PageH / StageH, 1f);
            return _bookImage;
        }

        /// <summary>Le cadre du livre ouvert par-dessus l'image, puis la couverture (au-dessus de la scène, sous le voile et la page).</summary>
        private void BuildBookFront()
        {
            if (!_hasBook) return;
            Texture2D open = DecorTex("livre_ouvert"), fond = DecorTex("fond_titre");
            RawImage frame = Raw(_scene, "Livre ouvert", open);
            Stretch(frame.rectTransform);
            _scene.pivot = new Vector2(0.5f, 0.5f);
            _sceneGroup = _scene.gameObject.AddComponent<CanvasGroup>();
            _sceneGroup.blocksRaycasts = false; _sceneGroup.interactable = false;

            _coverLayer = UiKit.Rect("Livre fermé", _stage);
            Stretch(_coverLayer);
            // l'ombre de la couverture levée, sur la page de droite
            _castShadow = Raw(_coverLayer, "Ombre de la couverture levée", ShadowRamp());
            _castShadow.enabled = false;
            // le revers : la moitié gauche de la double page, le fond peint (réduit dans la page comme dans le livre ouvert), puis le cadre
            _backFond = Leaf("Revers : le fond", fond, 0.5f, 0f, 0f, 1f, true);
            _backFond.PlaceOnCover(0f, BackPageW, PageY0, PageY0 + PageH);
            if (fond == null) _backFond.color = new Color(0.95f, 0.92f, 0.83f, 1f);
            _backFrame = Leaf("Revers : le cadre", open, 0.5f, 14f / StageW, 1f - 1068f / StageH, 1f - 12f / StageH, true);
            _backFrame.PlaceOnCover(0f, BackBoardW, 12f, 1068f);
            // le plat, puis sa pupille vivante
            Sprite face = _art.Ui("livre_couverture"), pupil = _art.Ui("livre_pupille");
            Vector4 fu = SpriteUv(face);
            _face = Leaf("Couverture", face.texture, fu.x, fu.z, fu.y, fu.w, false);
            _face.PlaceOnCover(0f, FaceW, FaceY0, FaceY0 + FaceH);
            if (pupil != null)
            {
                Vector4 pu = SpriteUv(pupil);
                _facePupil = Leaf("Pupille de la couverture", pupil.texture, pu.x, pu.z, pu.y, pu.w, false);
            }
            _coverHint = Txt(_coverLayer, CoverHintText, 24, new Color(0.94f, 0.89f, 0.78f, 0.9f), false);
            _coverHint.fontStyle = FontStyles.Italic;
            Place(_coverHint.rectTransform, 960, 1030, 900, 36);
            PoseClosed();
            _coverNextBlink = Time.time + 2.5f;
        }

        private void PageFadeGroup()
        {
            if (_page == null || _pageGroup != null) return;
            _pageGroup = _page.gameObject.AddComponent<CanvasGroup>();
        }

        /// <summary>Une pièce de la couverture (plat, pupille, revers), étendue sur toute la toile : elle se dessine elle-même où il faut.</summary>
        private BookLeaf Leaf(string name, Texture tex, float uSpine, float uEdge, float vBottom, float vTop, bool back)
        {
            RectTransform rt = UiKit.Rect(name, _coverLayer);
            Stretch(rt);
            var leaf = rt.gameObject.AddComponent<BookLeaf>();
            leaf.raycastTarget = false;
            leaf.Setup(tex, uSpine, uEdge, vBottom, vTop, back);
            return leaf;
        }

        /// <summary>La partie de sa texture qu'occupe un dessin : (u min, v min, u max, v max).</summary>
        private static Vector4 SpriteUv(Sprite s)
        {
            if (s == null || s.texture == null) return new Vector4(0f, 0f, 1f, 1f);
            Rect r;
            try { r = s.textureRect; } catch (Exception) { r = s.rect; }
            float w = s.texture.width, h = s.texture.height;
            return new Vector4(r.xMin / w, r.yMin / h, r.xMax / w, r.yMax / h);
        }

        private static Sprite _softSprite;
        private static Texture2D _shadowRamp;

        /// <summary>Une ombre douce : un carré blanc aux bords fondus (64 px, bord de 31 px), étiré en neuf morceaux ; noire par sa couleur.</summary>
        private static Sprite SoftSprite()
        {
            if (_softSprite != null) return _softSprite;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Ombre douce" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float ex = Mathf.Clamp01(Mathf.Min(x + 0.5f, n - x - 0.5f) / (n * 0.5f) * 1.15f), ey = Mathf.Clamp01(Mathf.Min(y + 0.5f, n - y - 0.5f) / (n * 0.5f) * 1.15f);
                    float a = ex * ex * (3f - 2f * ex) * ey * ey * (3f - 2f * ey);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _softSprite = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(31f, 31f, 31f, 31f));
            return _softSprite;
        }

        /// <summary>Le dégradé de l'ombre de la couverture levée : opaque au pied du dos, nul au bout.</summary>
        private static Texture2D ShadowRamp()
        {
            if (_shadowRamp != null) return _shadowRamp;
            const int n = 64;
            var tex = new Texture2D(n, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Ombre de la couverture" };
            var px = new Color32[n * 2];
            for (int x = 0; x < n; x++)
            {
                float v = x / (float)(n - 1), a = 1f - v * v * (3f - 2f * v);
                px[x] = px[n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return _shadowRamp = tex;
        }

        private Image SoftShadow(Transform parent, string name)
        {
            RectTransform rt = UiKit.Rect(name, parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = SoftSprite();
            im.type = Image.Type.Sliced;
            im.pixelsPerUnitMultiplier = 0.5f; // un bord fondu de 62 px
            im.raycastTarget = false;
            im.color = new Color(0f, 0f, 0f, 0f);
            return im;
        }

        /// <summary>Un rectangle de la toile (x0, y0) à (x1, y1), y vers le bas, ancré au milieu de son parent (la toile de 1920 x 1080).</summary>
        private static void CenterRect(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(Mathf.Max(0f, x1 - x0), Mathf.Max(0f, y1 - y0));
            rt.anchoredPosition = new Vector2((x0 + x1) * 0.5f - StageW * 0.5f, StageH * 0.5f - (y0 + y1) * 0.5f);
        }

        /// <summary>Un point du livre ouvert, à l'écran, tel que le livre est posé en ce moment.</summary>
        private Vector2 BookToStage(float x, float y) => new Vector2(_bookOx + _bookS * (x - 960f), _bookOy + _bookS * (y - 540f));

        /// <summary>Range la scène dans sa découpe : le milieu du livre ouvert au point où le livre est posé, à son échelle.</summary>
        private void PlaceScene()
        {
            Vector2 cc = new Vector2(_bookClip.anchoredPosition.x + StageW * 0.5f, StageH * 0.5f - _bookClip.anchoredPosition.y);
            _scene.anchorMin = _scene.anchorMax = new Vector2(0.5f, 0.5f);
            _scene.pivot = new Vector2(0.5f, 0.5f);
            _scene.sizeDelta = new Vector2(StageW, StageH);
            _scene.localScale = new Vector3(_bookS, _bookS, 1f);
            _scene.anchoredPosition = new Vector2(_bookOx - cc.x, -(_bookOy - cc.y));
        }

        /// <summary>
        /// Pose le Livre : à l'échelle s, le milieu du livre ouvert en (ox, oy), la couverture tournée de theta (0 : fermée ; π : posée à gauche).
        /// landed : la couverture est à plat à gauche, la double page se voit en entier ; zoom : de 0 à 1 pendant qu'on se penche sur elle.
        /// </summary>
        private void PoseBook(float s, float ox, float oy, float theta, bool landed, float zoom)
        {
            _bookS = s; _bookOx = ox; _bookOy = oy; _bookTheta = theta;
            Vector2 o = new Vector2(ox, oy);
            float c = Mathf.Cos(theta), sn = Mathf.Sin(theta), turn = theta / Mathf.PI;
            // la double page : la page de droite seule (découpée au carton) tant que la couverture n'est pas posée, puis tout le livre
            Vector2 k0 = BookToStage(landed ? 11f : 960f, 9f), k1 = BookToStage(1909f, 1071f);
            _bookMask.enabled = true;
            CenterRect(_bookClip, k0.x, k0.y, k1.x, k1.y);
            PlaceScene();
            // l'ombre du livre sur la table : sous la page de droite et sa tranche, puis sous la couverture à mesure qu'elle se pose à gauche
            float shadowA = 0.62f * (1f - Ss(0.55f, 1f, zoom));
            bool shadow = shadowA > 0.01f;
            if (_bookShadow.gameObject.activeSelf != shadow) _bookShadow.gameObject.SetActive(shadow);
            if (shadow)
            {
                Vector2 a0 = BookToStage(960f - FaceW * Mathf.Max(0f, -c), FaceY0), a1 = BookToStage(FaceX0 + FaceW + 26f, FaceY0 + FaceH + 34f);
                PlaceTL(_bookShadow.rectTransform, a0.x - 40f + 10f * s, a0.y - 40f + 18f * s, a1.x - a0.x + 80f, a1.y - a0.y + 80f);
                _bookShadow.color = new Color(0f, 0f, 0f, shadowA);
            }
            // la tranche : elle s'efface pendant que la couverture tombe à gauche
            float trA = 1f - Ss(0.5f, 0.95f, turn);
            bool tr = trA > 0.01f && _tranche.sprite != null;
            if (_tranche.gameObject.activeSelf != tr) _tranche.gameObject.SetActive(tr);
            if (tr)
            {
                Vector2 t0 = BookToStage(FaceX0, FaceY0);
                PlaceTL(_tranche.rectTransform, t0.x, t0.y, TrancheW * s, TrancheH * s);
                _tranche.color = new Color(1f, 1f, 1f, trA);
            }
            // l'ombre de la couverture levée sur la page de droite : sombre au pied du dos, jusqu'où porte la lumière (venue d'en haut à gauche)
            float reach = Mathf.Min(1906f, 960f + FaceW * (c + 0.5f * sn));
            float castA = landed ? 0f : 0.6f * Ss(0f, 0.22f, turn) * (1f - Ss(0.5f, 0.66f, turn));
            _castShadow.enabled = castA > 0.01f && reach > 970f;
            if (_castShadow.enabled)
            {
                Vector2 p0 = BookToStage(960f, 12f), p1 = BookToStage(reach, 1068f);
                PlaceTL(_castShadow.rectTransform, p0.x, p0.y, p1.x - p0.x, p1.y - p0.y);
                _castShadow.color = new Color(0f, 0f, 0f, castA);
            }
            // la couverture : le plat, plus sombre à mesure qu'il se détourne de la lumière ; le revers, plus clair à mesure qu'il se pose
            bool leaves = !landed;
            float faceShade = 0.6f + 0.4f * Mathf.Max(0f, c), backShade = 0.8f + 0.2f * Mathf.Max(0f, -c);
            PoseLeaf(_face, leaves, theta, s, o, faceShade);
            PoseLeaf(_facePupil, leaves, theta, s, o, faceShade);
            PoseLeaf(_backFond, leaves, theta, s, o, backShade);
            PoseLeaf(_backFrame, leaves, theta, s, o, backShade);
            if (_facePupil != null) PlacePupil();
        }

        private static void PoseLeaf(BookLeaf leaf, bool on, float theta, float s, Vector2 o, float shade)
        {
            if (leaf == null) return;
            if (leaf.gameObject.activeSelf != on) leaf.gameObject.SetActive(on);
            if (on) leaf.Pose(theta, s, o, shade);
        }

        /// <summary>La pupille sur le plat : au milieu de l'œil, tournée vers la souris, à demi fermée quand elle cligne.</summary>
        private void PlacePupil()
        {
            float hw = 80f * _pupilWide, hh = 80f * _pupilWide * _pupilOpen;
            float cx = FaceEyeX + _pupilOff.x, cy = FaceY0 + FaceEyeY + _pupilOff.y;
            _facePupil.PlaceOnCover(cx - hw, cx + hw, cy - hh, cy + hh);
        }

        /// <summary>Le livre fermé sur la table.</summary>
        private void PoseClosed() => PoseBook(ClosedScale, ClosedOx, ClosedOy, 0f, false, 0f);

        /// <summary>Le livre ouvert, à plat, qui remplit l'écran : rien n'est découpé, la couverture et les ombres sont rangées.</summary>
        private void ResetBookPose()
        {
            if (!_hasBook) return;
            _bookS = 1f; _bookOx = 960f; _bookOy = 540f; _bookTheta = Mathf.PI;
            _bookMask.enabled = false;
            CenterRect(_bookClip, 0f, 0f, StageW, StageH);
            PlaceScene();
            _bookShadow.gameObject.SetActive(false);
            _tranche.gameObject.SetActive(false);
            _castShadow.enabled = false;
            if (_sceneGroup != null) _sceneGroup.alpha = 1f;
            _nextBlink = Mathf.Max(_nextBlink, Time.time + 2.5f); // le grand œil ne cligne pas à l'instant où le Livre s'ouvre
        }

        /// <summary>Ce qui se voit selon la page : la table, le livre fermé ou le livre ouvert (jamais sur le choix du héros, qui a son lavis).</summary>
        private void SyncBook(Page p)
        {
            bool hero = p == Page.Hero;
            bool closed = _hasBook && !_bookOpen;
            _scene.gameObject.SetActive(!hero); // livre fermé : la double page attend sous la couverture (seule sa page de droite, découpée)
            if (_tableBack != null) _tableBack.enabled = !hero;
            if (_candle != null) _candle.gameObject.SetActive(!hero && closed && _candleFlame.sprite != null && _candleGlow.sprite != null);
            if (_coverLayer != null) _coverLayer.gameObject.SetActive(!hero && closed);
            if (_coverHint != null) _coverHint.gameObject.SetActive(p == Page.Cover);
            if (_hasBook && _moveAt <= -1f) { if (closed && !hero) PoseClosed(); else ResetBookPose(); }
            // sous un panneau (choix de table, réglages, message du vocal), les quatre cartes au pied de l'échelle se rangent :
            // leur bas dépassait sous les panneaux
            bool veiled = p == Page.Mode || p == Page.Table || p == Page.Settings || p == Page.Discord || p == Page.Notes || p == Page.Credits || p == Page.Cheats;
            SyncFootCards();
            FootCards(!veiled);
        }

        /// <summary>Montre ou range les cartes au pied de l'échelle.</summary>
        private void FootCards(bool on)
        {
            foreach (var fc in _footCards) if (fc.rt != null && fc.rt.gameObject.activeSelf != on) fc.rt.gameObject.SetActive(on);
        }

        /// <summary>Devant le livre fermé : mon signe, mon nom et la version, à l'encre claire sur la table.</summary>
        private void DrawCover()
        {
            if (_coverHint != null) _coverHint.text = GameSave.Summary(GameSave.Solo) != null ? CoverHintSaved : CoverHintText;
            DrawIdentity(new Color(0.94f, 0.89f, 0.78f, 0.95f), new Color(0.94f, 0.89f, 0.78f, 0.6f), true);
        }

        private void DrawIdentity(Color ink, Color pale, bool onTable)
        {
            float sx = onTable ? 46f : 126f, sy = onTable ? 44f : 78f;
            Image sign = Img(_page, "signe_" + PlayerPrefs.GetString("derniere_classe", "rat"), "Ma classe");
            Place(sign.rectTransform, sx, sy, 46, 46);
            TextMeshProUGUI nick = Txt(_page, Caps(PlayerPrefs.GetString("pseudo", "Toi")), 21, ink, true, TextAlignmentOptions.MidlineLeft, 3);
            Place(nick.rectTransform, sx + 32 + 200, sy, 400, 40);
            TextMeshProUGUI ver = Txt(_page, "version " + BuildStampText(), onTable ? 15 : 16, pale, false, TextAlignmentOptions.MidlineRight);
            Place(ver.rectTransform, (onTable ? 1880f : 1799f) - 200f, onTable ? 1048f : 1008f, 400, 24); // dans le Livre : au-dessus de l'ombre du bas de page
            if (!onTable)
            {
                // un bout de papier derrière (26 décembre) : les traits du sol barraient les chiffres, et c'est ici que deux joueurs comparent leurs versions
                float tw = ver.Measure(ver.text).x + 28f;
                Image tag = Img(_page, "accueil_notes", "Papier de la version");
                if (tag.sprite == null) tag.color = UiKit.Cream;
                tag.raycastTarget = false;
                Place(tag.rectTransform, 1812f - tw * 0.5f, 1009f, tw, 32f);
                tag.transform.SetSiblingIndex(ver.transform.GetSiblingIndex());
            }
            // les notes de mise à jour se rouvrent d'ici, juste au-dessus de la version (Loïc, 19 décembre : les relire quand on veut)
            if (_current == Page.Title || _current == Page.Cover)
            {
                // 24 décembre : une étiquette de papier au lieu d'un petit mot souligné
                float nx = (onTable ? 1880f : 1812f) - HoNotesW * 0.5f, ny = onTable ? HoNotesY + 44f : HoNotesY;
                Image hit = Img(_page, "accueil_notes", "Notes de mise à jour (rouvrir)");
                if (hit.sprite == null) hit.color = UiKit.Cream;
                Place(hit.rectTransform, nx, ny, HoNotesW, HoNotesH);
                TextMeshProUGUI nt = Txt(hit.rectTransform, "NOTES DE MISE À JOUR", 19, UiKit.Ink, true, TextAlignmentOptions.Center, 1);
                Local(nt.rectTransform, -2f, -2f, HoNotesW - 28f, HoNotesH - 10f);
                nt.enableAutoSizing = true; nt.fontSizeMin = 13f; nt.fontSizeMax = 19f;
                HoverLift.Add(hit, hit.rectTransform, new Vector2(0f, 4f));
                Clickable(hit, () => { Sfx.Play("clic"); OpenNotes(false); });
                // en face, à gauche : le Discord du jeu (Loïc, 25 décembre)
                Place(DiscordButton(_page, DiscordPlate.Page), (onTable ? 40f : 108f) + DcW * 0.5f, ny, DcW, DcH);
            }
        }

        /// <summary>Ouvre le Livre : on le tire devant soi, la couverture tourne autour du dos et se pose à gauche, on se penche. « instant » : sans l'animation.</summary>
        public void OpenBook(bool instant)
        {
            if (!_hasBook || _bookOpen) { if (_current == Page.Cover) Show(Page.Title); return; }
            _bookOpen = true;
            _closing = false;
            if (instant) { _moveAt = -10f; ResetBookPose(); Show(Page.Title); return; }
            _moveAt = Time.time;
            Sfx.Varied("paupiere", 0.6f, 0.05f);
            Sfx.Play("livre_ouvre", 0.9f);
            UiKit.Clear(_page);
            if (_coverHint != null) _coverHint.gameObject.SetActive(false);
            _scene.gameObject.SetActive(true);
            if (_coverLayer != null) _coverLayer.gameObject.SetActive(true);
            _pupilOpen = 1f; _pupilWide = 1f;
            PoseClosed();
        }

        /// <summary>Referme le Livre (Échap devant le menu) : la couverture revient sur la page de droite, puis on est devant elle.</summary>
        private void CloseBook()
        {
            if (!_hasBook || !_bookOpen) return;
            _bookOpen = false;
            _closing = true;
            _moveAt = Time.time;
            Sfx.Play("livre_ferme", 0.9f);
            UiKit.Clear(_page);
            if (_coverLayer != null) _coverLayer.gameObject.SetActive(true);
            if (_coverHint != null) _coverHint.gameObject.SetActive(false);
            FootCards(true);
            _pupilOff = Vector2.zero; _pupilOpen = 1f; _pupilWide = 1f;
            PoseBook(1f, 960f, 540f, Mathf.PI, true, 1f);
        }

        private static float Ss(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        /// <summary>La couverture se lève doucement, passe la verticale, puis tombe : elle se pose avec un peu de vitesse.</summary>
        private static float FlipEase(float u) => 0.5f * u * u * (3f - 2f * u) + 0.5f * (1f - Mathf.Cos(u * Mathf.PI * 0.5f));

        /// <summary>À chaque image. Rend vrai tant que le Livre bouge : le menu n'écoute rien pendant ce temps. skip : un clic ou une touche, il finit tout de suite.</summary>
        private bool TickBook(bool skip)
        {
            if (!_hasBook) return false;
            if (_pageGroup != null) _pageGroup.alpha = Mathf.Clamp01((Time.time - _pageFadeAt) / 0.3f);
            if (_moveAt <= -1f) return false;
            float t = Time.time - _moveAt, total = _closing ? BookCloseSeconds : BookOpenSeconds;
            if (skip && t > 0.15f) t = total;
            if (t >= total)
            {
                _moveAt = -10f;
                if (_closing) { _closing = false; Show(Page.Cover); }
                else { ResetBookPose(); _pageFadeAt = Time.time; Show(Page.Title); }
                return false;
            }
            if (_closing)
            {
                float z = 1f - Ss(0f, CloseZoomEnd, t), u = Mathf.Clamp01((t - CloseFlipStart) / (CloseFlipEnd - CloseFlipStart)), a = 1f - Ss(CloseSlideStart, BookCloseSeconds, t);
                PoseBook(Mathf.Lerp(ClosedScale, 1f, z), Mathf.Lerp(ClosedOx, 960f, a), Mathf.Lerp(ClosedOy, 540f, a), Mathf.PI * (1f - FlipEase(u)), u <= 0f, z);
            }
            else
            {
                float a = Ss(0f, SlideEnd, t), u = Mathf.Clamp01((t - FlipStart) / (FlipEnd - FlipStart)), z = Ss(ZoomStart, ZoomEnd, t);
                PoseBook(Mathf.Lerp(ClosedScale, 1f, z), Mathf.Lerp(ClosedOx, 960f, a), Mathf.Lerp(ClosedOy, 540f, a), Mathf.PI * FlipEase(u), u >= 1f, z);
            }
            return true;
        }

        private const float CandleX = 1668f, CandleY = 232f;

        /// <summary>La flamme de la bougie penche et se dresse, sa lueur la suit : dix dessins par seconde, comme le reste du Livre.</summary>
        private void TickCandle()
        {
            if (_candle == null || !_candle.gameObject.activeSelf) return;
            float t = Mathf.Floor(Time.unscaledTime * 10f) * 0.1f, n = Mathf.PerlinNoise(t * 1.7f, 3.1f), lean = Mathf.PerlinNoise(t * 1.1f, 9.4f) - 0.5f;
            _candleFlame.rectTransform.localRotation = Quaternion.Euler(0f, 0f, lean * 22f);
            _candleFlame.rectTransform.localScale = new Vector3(1.04f - n * 0.1f, 0.92f + n * 0.26f, 1f);
            _candleGlow.color = new Color(1f, 1f, 1f, 0.06f + n * 0.12f);
            _candleGlow.rectTransform.localScale = Vector3.one * (0.94f + n * 0.12f);
        }

        /// <summary>Devant la couverture : la pupille suit la souris, l'œil cligne ; un clic sur l'œil (ou Entrée) ouvre le Livre.</summary>
        private void TickCover(Vector2 m, bool click, UnityEngine.InputSystem.Keyboard kb)
        {
            TickCandle();
            if (_face == null) return;
            Vector2 c = new Vector2(CoverEyeX, CoverEyeY), d = m - c;
            bool over = d.magnitude < CoverEyeRadius; // tout le soleil de la couverture
            if (over != _eyeHover) { _eyeHover = over; if (over) Sfx.Varied("survol", 0.4f, 0.08f); }
            if (over) GameCursor.Over(); // l'œil n'est pas un bouton : on dit à la main d'ange de rayonner, c'est lui qu'on clique
            Vector2 off = d.sqrMagnitude > 1f ? d.normalized * Mathf.Min(30f, d.magnitude * 0.06f) : Vector2.zero;
            _pupilOff = new Vector2(off.x, off.y * 0.35f) / ClosedScale; // à l'écran, puis en pixels du livre
            if (Time.time > _coverNextBlink) { _coverBlinkUntil = Time.time + 0.12f; _coverNextBlink = Time.time + UnityEngine.Random.Range(5f, 8f); }
            _pupilOpen = Time.time < _coverBlinkUntil ? 0.12f : 1f;
            _pupilWide = over ? 1.1f : 1f;
            if (_facePupil != null) PlacePupil();
            if (_coverHint != null) _coverHint.alpha = over ? 1f : 0.55f + 0.3f * Mathf.Sin(Time.time * 2.2f);
            bool enter = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
            if ((click && over) || enter) OpenBook(false);
            else if (click) { _coverBlinkUntil = Time.time + 0.3f; Sfx.Varied("paupiere", 0.6f, 0.05f); } // ailleurs : l'œil cligne, c'est lui qu'il faut toucher
        }
    }
}
