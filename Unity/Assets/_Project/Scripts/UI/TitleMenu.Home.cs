using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Les choix de l'accueil (24 décembre, polissage : « surtout les menus »). Avant, six mots du même poids, les uns sous les autres. Maintenant,
    /// jouer se voit d'abord : deux grandes plaques peintes, avec la carte du dernier héros joué (seul) et quatre cartes en éventail (à plusieurs) ;
    /// le reste tient sur de petites fiches, deux par ligne. La fiche ou la plaque choisie se lève. Maquette et images : Docs/maquette-vfx/accueil.js.
    /// </summary>
    public sealed partial class TitleMenu
    {
        // hauteurs dans le Livre. La dernière fiche finit à y 727 : l'enseigne HOTEL commence à y 745, l'escargot se promène à y 860.
        private const float HoLogoY = 200f, HoRuleY = 294f, HoTagY = 340f;
        private const float HoW = 680f, HoH = 94f, HoPlayY = 432f, HoPlayStep = 112f, HoPicX = 104f, HoTextX = 200f, HoFont = 32f, HoEye = 380f;
        private const float HoCard = 72f, HoTilt = 7f, HoFanCard = 52f, HoFan = 27f, HoFanTilt = 8f;
        private const float HoFicheW = 330f, HoFicheH = 56f, HoFicheDx = 175f, HoFicheY = 634f, HoFicheStep = 65f, HoIconX = 40f, HoIcon = 42f, HoLabelX = 74f, HoLabel = 20f;
        private const float HoNotesW = 330f, HoNotesH = 46f, HoNotesY = 962f;

        private sealed class HomeWord
        {
            public RectTransform box;
            public Image back, left, right;
            public Sprite off, lit;
            public Vector2 at, size;
            public float lift;
        }

        private readonly List<HomeWord> _words = new List<HomeWord>();
        /// <summary>Pour l'essai : images de l'accueil introuvables.</summary>
        public string DebugHomeMissing = "";

        /// <summary>Le milieu du choix i, sur la toile de 1920 x 1080.</summary>
        private Vector2 WordAt(int i)
        {
            float down = _hasBook ? 0f : 60f;
            if (i < 2) return new Vector2(MenuX, HoPlayY + i * HoPlayStep + down);
            int n = i - 2, last = TitleWords.Length - 3;
            float x = n == last && n % 2 == 0 ? 0f : n % 2 == 0 ? -HoFicheDx : HoFicheDx; // seule sur sa ligne : au milieu
            return new Vector2(MenuX + x, HoFicheY + n / 2 * HoFicheStep + down);
        }

        private static string HomeIcon(string word)
        {
            switch (word)
            {
                case "COLLECTION": return "accueil_collection";
                case CheatWord: return "accueil_triche";
                case "RÉGLAGES": return "accueil_reglages";
                default: return "accueil_quitter";
            }
        }

        private void DrawHomeWords()
        {
            DebugHomeMissing = "";
            for (int i = 0; i < TitleWords.Length; i++)
            {
                bool play = i < 2;
                var w = new HomeWord { at = WordAt(i), size = play ? new Vector2(HoW, HoH) : new Vector2(HoFicheW, HoFicheH) };
                w.box = UiKit.Rect("Choix " + TitleWords[i], _page);
                Place(w.box, w.at.x, w.at.y, w.size.x, w.size.y);
                string art = play ? (i == 0 ? "accueil_seul" : "accueil_table") : "accueil_fiche";
                w.back = Img(w.box, art, "Fond");
                Stretch(w.back.rectTransform);
                w.off = w.back.sprite;
                w.lit = play || _art == null ? w.off : _art.Ui("accueil_fiche_on");
                if (w.off == null) { DebugHomeMissing += " " + art; w.back.color = play ? (i == 0 ? UiKit.Red : UiKit.Hex(0x2b4f8f)) : UiKit.Cream; }

                float textX = play ? HoTextX : HoLabelX, room = w.size.x - textX - (play ? 40f : 18f);
                TextMeshProUGUI t = Txt(w.box, TitleWords[i], play ? HoFont : HoLabel, play && w.off != null ? UiKit.Cream : UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, play ? 3 : 1);
                Local(t.rectTransform, textX + room * 0.5f - w.size.x * 0.5f, play ? -3f : -2f, room, w.size.y - 12f);
                t.enableAutoSizing = true; t.fontSizeMin = play ? 20f : 14f; t.fontSizeMax = play ? HoFont : HoLabel;

                if (play)
                {
                    float left = HoPicX - w.size.x * 0.5f;
                    if (i == 0) HomeCard(w.box, _cls, left, -2f, HoCard, HoTilt);
                    else
                    {
                        // l'éventail : le dernier héros joué devant, à droite, puis trois autres
                        var four = new List<string>();
                        foreach (string c in Classes) if (c != _cls && four.Count < 3 && Profile.Open(c)) four.Add(c);
                        four.Add(_cls);
                        for (int k = 0; k < four.Count; k++)
                        {
                            float d = k - (four.Count - 1) * 0.5f;
                            HomeCard(w.box, four[k], left + d * HoFan, Mathf.Abs(d) * 5f - 4f, HoFanCard, -d * HoFanTilt);
                        }
                    }
                    w.left = Img(_page, "picto_oeil", "Œil gauche"); w.right = Img(_page, "picto_oeil", "Œil droit");
                    Place(w.left.rectTransform, w.at.x - HoEye, w.at.y, 52, 34); Place(w.right.rectTransform, w.at.x + HoEye, w.at.y, 52, 34);
                    w.left.enabled = w.right.enabled = false;
                }
                else
                {
                    Image ic = Img(w.box, HomeIcon(TitleWords[i]), "Dessin");
                    Local(ic.rectTransform, HoIconX - w.size.x * 0.5f, -2f, HoIcon, HoIcon);
                    if (ic.sprite == null) { ic.enabled = false; DebugHomeMissing += " " + HomeIcon(TitleWords[i]); }
                }
                _words.Add(w);
            }
        }

        /// <summary>Une carte de héros posée sur une plaque, avec son ombre (dx, dy depuis le milieu de la plaque).</summary>
        private void HomeCard(RectTransform on, string cls, float dx, float dy, float w, float tilt)
        {
            Image shade = Img(on, null, "Ombre de carte");
            shade.color = new Color(0.03f, 0.02f, 0.01f, 0.3f);
            Local(shade.rectTransform, dx + 4f, dy + 5f, w, w * 1.5625f);
            shade.rectTransform.localEulerAngles = new Vector3(0, 0, tilt);
            RectTransform card = HeroCard(on, cls, 0f, 0f, w, tilt);
            Local(card, dx, dy, w, w * 1.5625f);
        }

        private int HomeRow(int i) => i < 2 ? i : 2 + (i - 2) / 2;

        /// <summary>Flèches haut et bas : la ligne d'à côté, même colonne ; gauche et droite : la fiche voisine de la même ligne.</summary>
        private int HomeMove(int from, int dRow, int dCol)
        {
            int n = _words.Count, rows = HomeRow(n - 1) + 1;
            if (dCol != 0)
            {
                int to = from + dCol;
                return to >= 0 && to < n && HomeRow(to) == HomeRow(from) ? to : from;
            }
            int row = (HomeRow(from) + dRow + rows) % rows;
            if (row < 2) return row;
            int col = from >= 2 ? (from - 2) % 2 : 0;
            return Mathf.Min(2 + (row - 2) * 2 + col, n - 1);
        }

        private void TickHome(Vector2 m, bool click, UnityEngine.InputSystem.Keyboard kb)
        {
            int hover = -1, was = _sel;
            for (int i = 0; i < _words.Count; i++)
                if (Mathf.Abs(m.x - _words[i].at.x) < _words[i].size.x * 0.5f && Mathf.Abs(m.y - _words[i].at.y) < _words[i].size.y * 0.5f) hover = i;
            if (hover >= 0) { _sel = hover; GameCursor.Over(); } // les choix ne sont pas des boutons : la main d'ange rayonne quand même
            if (kb != null)
            {
                if (kb.downArrowKey.wasPressedThisFrame) _sel = HomeMove(_sel, 1, 0);
                if (kb.upArrowKey.wasPressedThisFrame) _sel = HomeMove(_sel, -1, 0);
                if (kb.rightArrowKey.wasPressedThisFrame) _sel = HomeMove(_sel, 0, 1);
                if (kb.leftArrowKey.wasPressedThisFrame) _sel = HomeMove(_sel, 0, -1);
            }
            if (_sel != was) Sfx.Varied("survol", 0.4f, 0.08f);
            for (int i = 0; i < _words.Count; i++)
            {
                HomeWord w = _words[i];
                bool on = i == _sel;
                w.lift = Mathf.MoveTowards(w.lift, on ? 1f : 0f, Time.unscaledDeltaTime / 0.12f);
                float s = 1f + (w.left != null ? 0.03f : 0.05f) * w.lift;
                w.box.localScale = new Vector3(s, s, 1f);
                w.box.anchoredPosition = new Vector2(w.at.x, -w.at.y + 3f * w.lift);
                if (w.off != null && w.lit != null) w.back.sprite = on ? w.lit : w.off;
                if (w.left != null) w.left.enabled = w.right.enabled = on;
            }
            if ((click && hover >= 0) || (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))) Activate(_sel);
        }
    }
}
