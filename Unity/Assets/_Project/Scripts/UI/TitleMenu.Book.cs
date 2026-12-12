using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Le menu principal est le Livre (demande de Loïc du 12 décembre : « je voudrais que l'écran du menu principal soit le livre, qu'on
    /// clique sur l'œil pour ouvrir le livre et qu'on choisisse si on veut jouer seul ou à plusieurs »). Au lancement, le Livre des films est
    /// fermé sur une table ; l'œil de sa couverture suit la souris. Un clic sur l'œil : la couverture se lève, le Livre s'ouvre et l'ancien
    /// écran de démarrage devient sa double page (le titre et les choix à gauche, l'échelle et l'œil à droite). Échap referme le Livre.
    /// Dessins : Docs/maquette-vfx/livremenu.js (Decors/menu_table, Decors/livre_ouvert, Ui/livre_couverture, Ui/livre_pupille). S'il en manque
    /// un, rien ne change : l'écran de démarrage s'affiche comme avant, sans livre.
    /// </summary>
    public sealed partial class TitleMenu
    {
        // la place des pages dans le cadre du livre ouvert (l'image de l'écran de démarrage y est réduite, rien n'est coupé par le bord)
        private const float PageX0 = 40f, PageY0 = 30f, PageW = 1840f, PageH = 1016f;
        // le livre fermé : image de 1300 x 900 centrée en (960, 548) ; son dos est à 44 px du bord gauche de l'image, son œil en (640, 372)
        private const float CoverW = 1300f, CoverH = 900f, CoverCy = 548f, CoverLeft = 310f, CoverSpine = 44f;
        private const float CoverEyeX = CoverLeft + 640f, CoverEyeY = CoverCy - CoverH * 0.5f + 372f;
        /// <summary>Durée de l'ouverture du Livre.</summary>
        public const float BookOpenSeconds = 0.8f;
        public const string CoverHintText = "Clique sur l'œil pour ouvrir le Livre.";

        private RawImage _tableBack;
        private RectTransform _bookImage, _coverLayer, _coverRt;
        private Image _coverImg, _coverPupil;
        private TextMeshProUGUI _coverHint;
        private CanvasGroup _sceneGroup, _pageGroup;
        private bool _hasBook, _bookOpen, _eyeHover;
        private float _openAt = -10f, _pageFadeAt = -10f, _coverBlinkUntil, _coverNextBlink;

        /// <summary>Pour les essais : les dessins du Livre sont là ; le Livre est ouvert ; on est devant sa couverture ; il est en train de s'ouvrir.</summary>
        public bool DebugHasBook => _hasBook;
        public bool DebugBookOpen => _bookOpen;
        public bool DebugOnCover => _current == Page.Cover;
        public bool DebugBookOpening => _openAt > -1f;
        /// <summary>Pour les essais : le centre de l'œil de la couverture, sur la toile de 1920 x 1080.</summary>
        public static Vector2 DebugCoverEye => new Vector2(CoverEyeX, CoverEyeY);

        /// <summary>Le milieu de la page de gauche, où s'écrivent le titre et les choix (660 sans le Livre).</summary>
        private float MenuX => _hasBook ? 500f : 660f;
        /// <summary>La hauteur du choix i (dans le Livre l'image est un peu réduite : l'horizon monte, les mots aussi).</summary>
        private float WordY(int i) => _hasBook ? 590f + i * 58f : TitleY[Mathf.Clamp(i, 0, TitleY.Length - 1)];
        /// <summary>La souris, ramenée dans le repère de l'image de la double page (la pupille, les cartes au pied de l'échelle).</summary>
        private Vector2 ToPage(Vector2 m) => _hasBook ? new Vector2((m.x - PageX0) * StageW / PageW, (m.y - PageY0) * StageH / PageH) : m;

        /// <summary>La table, sous tout le reste. À appeler avant de construire la scène.</summary>
        private void BuildBookBack()
        {
            Texture2D table = DecorTex("menu_table");
            _hasBook = table != null && DecorTex("livre_ouvert") != null && _art != null && _art.Ui("livre_couverture") != null;
            _bookOpen = !_hasBook;
            if (!_hasBook) return;
            _tableBack = Raw(_stage, "Table", table);
            Stretch(_tableBack.rectTransform);
        }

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

        /// <summary>Le cadre du livre ouvert par-dessus l'image, puis le livre fermé (au-dessus de la scène, sous le voile et la page).</summary>
        private void BuildBookFront()
        {
            if (!_hasBook) return;
            RawImage frame = Raw(_scene, "Livre ouvert", DecorTex("livre_ouvert"));
            Stretch(frame.rectTransform);
            _scene.pivot = new Vector2(0.5f, 0.5f);
            _sceneGroup = _scene.gameObject.AddComponent<CanvasGroup>();
            _sceneGroup.blocksRaycasts = false; _sceneGroup.interactable = false;

            _coverLayer = UiKit.Rect("Livre fermé", _stage);
            Stretch(_coverLayer);
            _coverImg = Img(_coverLayer, "livre_couverture", "Couverture");
            _coverImg.color = Color.white;
            _coverRt = _coverImg.rectTransform;
            // le pivot est sur le dos : la couverture se lève en tournant autour de lui
            _coverRt.anchorMin = _coverRt.anchorMax = new Vector2(0f, 1f);
            _coverRt.pivot = new Vector2(CoverSpine / CoverW, 0.5f);
            _coverRt.sizeDelta = new Vector2(CoverW, CoverH);
            _coverPupil = Img(_coverRt, "livre_pupille", "Pupille de la couverture");
            _coverPupil.color = Color.white;
            if (_coverPupil.sprite == null) _coverPupil.enabled = false;
            _coverHint = Txt(_coverLayer, CoverHintText, 24, new Color(0.94f, 0.89f, 0.78f, 0.9f), false);
            _coverHint.fontStyle = FontStyles.Italic;
            Place(_coverHint.rectTransform, 960, 1030, 900, 36);
            ResetBookPose();
            _coverNextBlink = Time.time + 2.5f;
        }

        private void PageFadeGroup()
        {
            if (_page == null || _pageGroup != null) return;
            _pageGroup = _page.gameObject.AddComponent<CanvasGroup>();
        }

        private void ResetBookPose()
        {
            if (_coverRt != null)
            {
                _coverRt.anchoredPosition = new Vector2(CoverLeft + CoverSpine, -CoverCy);
                _coverRt.localScale = Vector3.one;
                _coverImg.color = Color.white;
            }
            if (_coverPupil != null) { Local(_coverPupil.rectTransform, 640f - CoverW * 0.5f, 372f - CoverH * 0.5f, 160, 160); _coverPupil.color = Color.white; }
            if (_scene != null) _scene.localScale = Vector3.one;
            if (_sceneGroup != null) _sceneGroup.alpha = 1f;
            _nextBlink = Mathf.Max(_nextBlink, Time.time + 2.5f); // le grand œil ne cligne pas à l'instant où le Livre s'ouvre
        }

        /// <summary>Ce qui se voit selon la page : la table, le livre fermé ou le livre ouvert (jamais sur le choix du héros, qui a son lavis).</summary>
        private void SyncBook(Page p)
        {
            bool hero = p == Page.Hero;
            bool closed = _hasBook && !_bookOpen;
            _scene.gameObject.SetActive(!hero && !closed);
            if (_tableBack != null) _tableBack.enabled = !hero;
            if (_coverLayer != null) _coverLayer.gameObject.SetActive(!hero && closed);
            if (_coverHint != null) _coverHint.gameObject.SetActive(p == Page.Cover);
            if (!closed) ResetBookPose();
            // sous un panneau (choix de table, réglages, message du vocal), les quatre cartes au pied de l'échelle se rangent :
            // leur bas dépassait sous les panneaux
            bool veiled = p == Page.Mode || p == Page.Table || p == Page.Settings || p == Page.Discord;
            FootCards(!veiled);
        }

        /// <summary>Montre ou range les quatre cartes au pied de l'échelle.</summary>
        private void FootCards(bool on)
        {
            foreach (var fc in _footCards) if (fc.rt != null && fc.rt.gameObject.activeSelf != on) fc.rt.gameObject.SetActive(on);
        }

        /// <summary>Devant le livre fermé : mon signe, mon nom et la version, à l'encre claire sur la table.</summary>
        private void DrawCover()
        {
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
            Place(ver.rectTransform, (onTable ? 1880f : 1812f) - 200f, onTable ? 1048f : 1004f, 400, 24); // dans le Livre : au-dessus de l'ombre du bas de page
        }

        /// <summary>Ouvre le Livre : la couverture se lève autour du dos, le livre ouvert monte vers nous. « instant » : sans l'animation.</summary>
        public void OpenBook(bool instant)
        {
            if (!_hasBook || _bookOpen) { if (_current == Page.Cover) Show(Page.Title); return; }
            _bookOpen = true;
            if (instant) { _openAt = -10f; ResetBookPose(); Show(Page.Title); return; }
            _openAt = Time.time;
            Sfx.Varied("paupiere", 0.7f, 0.05f);
            Sfx.Play("onglet");
            UiKit.Clear(_page);
            if (_coverHint != null) _coverHint.gameObject.SetActive(false);
            _scene.gameObject.SetActive(true);
            _scene.localScale = Vector3.one * 0.66f;
            if (_sceneGroup != null) _sceneGroup.alpha = 0f;
        }

        /// <summary>Referme le Livre (Échap devant le menu) : on revient à la couverture.</summary>
        private void CloseBook()
        {
            if (!_hasBook || !_bookOpen) return;
            _bookOpen = false;
            _openAt = -10f;
            Sfx.Play("onglet");
            Show(Page.Cover);
        }

        /// <summary>À chaque image. Rend vrai tant que le Livre s'ouvre : le menu n'écoute rien pendant ce temps.</summary>
        private bool TickBook()
        {
            if (!_hasBook) return false;
            if (_pageGroup != null) _pageGroup.alpha = Mathf.Clamp01((Time.time - _pageFadeAt) / 0.3f);
            if (_openAt <= -1f) return false;
            float t = (Time.time - _openAt) / BookOpenSeconds;
            if (t >= 1f)
            {
                _openAt = -10f;
                ResetBookPose();
                _pageFadeAt = Time.time;
                Show(Page.Title);
                return false;
            }
            // la couverture : elle se lève (elle s'amincit vers son dos), s'assombrit, et le dos glisse vers le milieu de l'écran
            float a = Mathf.Clamp01(t / 0.5f); a = a * a * (3f - 2f * a);
            _coverRt.localScale = new Vector3(Mathf.Max(0.0001f, 1f - a), 1f + 0.05f * a, 1f);
            _coverImg.color = Color.Lerp(Color.white, new Color(0.5f, 0.5f, 0.58f, 1f), a);
            if (_coverPupil != null) _coverPupil.color = _coverImg.color;
            _coverRt.anchoredPosition = new Vector2(Mathf.Lerp(CoverLeft + CoverSpine, 960f, a), -CoverCy);
            if (a >= 1f) _coverImg.color = new Color(0, 0, 0, 0);
            // le livre ouvert : il vient de dessous, monte vers nous
            float b = Mathf.Clamp01((t - 0.22f) / 0.78f); b = 1f - Mathf.Pow(1f - b, 3f);
            _scene.localScale = Vector3.one * Mathf.Lerp(0.66f, 1f, b);
            if (_sceneGroup != null) _sceneGroup.alpha = Mathf.Clamp01((t - 0.22f) / 0.3f);
            return true;
        }

        /// <summary>Devant la couverture : la pupille suit la souris, l'œil cligne ; un clic sur l'œil (ou Entrée) ouvre le Livre.</summary>
        private void TickCover(Vector2 m, bool click, UnityEngine.InputSystem.Keyboard kb)
        {
            if (_coverPupil == null) return;
            Vector2 c = new Vector2(CoverEyeX, CoverEyeY), d = m - c;
            bool over = d.magnitude < 205f; // tout le soleil de la couverture
            if (over != _eyeHover) { _eyeHover = over; if (over) Sfx.Varied("survol", 0.4f, 0.08f); }
            Vector2 off = d.sqrMagnitude > 1f ? d.normalized * Mathf.Min(34f, d.magnitude * 0.06f) : Vector2.zero;
            Local(_coverPupil.rectTransform, 640f - CoverW * 0.5f + off.x, 372f - CoverH * 0.5f + off.y * 0.35f, 160, 160);
            if (Time.time > _coverNextBlink) { _coverBlinkUntil = Time.time + 0.12f; _coverNextBlink = Time.time + UnityEngine.Random.Range(5f, 8f); }
            float open = Time.time < _coverBlinkUntil ? 0.12f : 1f, wide = over ? 1.1f : 1f;
            _coverPupil.rectTransform.localScale = new Vector3(wide, open * wide, 1f);
            if (_coverHint != null) _coverHint.alpha = over ? 1f : 0.55f + 0.3f * Mathf.Sin(Time.time * 2.2f);
            bool enter = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
            if ((click && over) || enter) OpenBook(false);
            else if (click) { _coverBlinkUntil = Time.time + 0.3f; Sfx.Varied("paupiere", 0.6f, 0.05f); } // ailleurs : l'œil cligne, c'est lui qu'il faut toucher
        }
    }
}
