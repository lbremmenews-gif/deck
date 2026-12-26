using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // « Jouer à plusieurs » qui réagit au survol (21 décembre, polir : jeu « parfois un peu trop austère »), comme le petit héros
    // qui grimpe les ronds de Partie courte / complète. CRÉER : les quatre cartes s'ouvrent un peu plus en éventail, chacune se soulève
    // à son tour (une vague), et la couronne de l'hôte se dandine. REJOINDRE : l'enveloppe frétille et le carton du code se remplit
    // lettre à lettre, comme si on tapait un code, puis se vide et recommence. Tout reste dans le cadre du dessin (rien ne touche).
    public partial class TitleMenu
    {
        private readonly List<(RectTransform rt, Vector2 pos, float rot)> _tableFan = new List<(RectTransform, Vector2, float)>();
        private RectTransform _tableCrown, _tableEnv;
        private TextMeshProUGUI _tableCodeTxt;
        private float _tableAt; private int _tableHover = -1;
        private const string TableEmpty = "CODE : <color=#c2412b>? ? ? ?</color>";
        private const string TableLetters = "ABCDEFHKMNPRTX23456789";

        private void ClearTablePics() { _tableFan.Clear(); _tableCrown = null; _tableEnv = null; _tableCodeTxt = null; _tableHover = -1; _tableRays.Clear(); }

        private const float PanelScale = 1.15f, PanelY = 498f; // les deux feuilles de DrawPanels : leur taille, et leur milieu à l'écran
        private readonly List<RectTransform> _tableRays = new List<RectTransform>();

        /// <summary>Derrière le dessin : un aplat (vermillon pour créer, cobalt pour rejoindre) et des rayons qui tournent par à-coups.</summary>
        private void TableRays(RectTransform pic, int i)
        {
            if (_art == null || _art.Ui("notes_rayons") == null) return;
            RectTransform clip = UiKit.Rect("Couleur", pic); Local(clip, 0f, 0f, 294f, 272f);
            clip.gameObject.AddComponent<RectMask2D>();
            Image flat = Img(clip, null, "Aplat"); flat.color = i == 0 ? UiKit.Red : UiKit.Blue; Stretch(flat.rectTransform);
            Image rays = Img(clip, "notes_rayons", "Rayons"); rays.color = UiKit.Glow(flat.color, 0.16f); Local(rays.rectTransform, 0f, 10f, 620f, 620f);
            _tableRays.Add(rays.rectTransform);
        }

        private void TickTablePics(int hover)
        {
            if (hover != _tableHover) { _tableHover = hover; _tableAt = Time.time; }
            float t = Time.time - _tableAt;
            for (int k = 0; k < _tableRays.Count; k++) // la feuille survolée tourne plus vite
                if (_tableRays[k] != null) _tableRays[k].localEulerAngles = new Vector3(0f, 0f, Mathf.Floor(Time.time * 8f) * (k == hover ? 1.2f : 0.3f) % 360f);
            // CRÉER
            float open = hover == 0 ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.25f)) : 0f;
            for (int k = 0; k < _tableFan.Count; k++)
            {
                var c = _tableFan[k];
                if (c.rt == null) continue;
                float wave = hover == 0 ? Mathf.Max(0f, Mathf.Sin((t * 1.6f - k * 0.18f) * Mathf.PI * 2f)) : 0f;
                c.rt.anchoredPosition = new Vector2(c.pos.x, -(c.pos.y - 4f * wave * open));
                c.rt.localEulerAngles = new Vector3(0, 0, c.rot * (1f + 0.25f * open));
            }
            if (_tableCrown != null)
            {
                float bob = hover == 0 ? Mathf.Sin(t * 5f) : 0f;
                _tableCrown.anchoredPosition = new Vector2(0f, -(-86f - 4f * Mathf.Abs(bob) * open));
                _tableCrown.localEulerAngles = new Vector3(0, 0, 7f * bob * open);
            }
            // REJOINDRE
            if (_tableEnv != null)
                _tableEnv.localEulerAngles = new Vector3(0, 0, -6f + (hover == 1 ? 3f * Mathf.Sin(t * 7f) * Mathf.Exp(-Mathf.Repeat(t, 2.4f) * 1.5f) : 0f));
            if (_tableCodeTxt != null)
            {
                string s = TableEmpty;
                if (hover == 1)
                {
                    const float per = 0.3f, cycle = 0.35f + 4 * per + 1.3f;
                    int round = Mathf.FloorToInt(t / cycle);
                    int shown = Mathf.Clamp(Mathf.FloorToInt((Mathf.Repeat(t, cycle) - 0.35f) / per) + 1, 0, 4);
                    var rng = new System.Random(round * 7919 + 13);
                    var sb = new System.Text.StringBuilder("CODE : <color=#c2412b>");
                    for (int k = 0; k < 4; k++)
                    {
                        char ch = TableLetters[rng.Next(TableLetters.Length)];
                        sb.Append(k < shown ? ch : '?');
                        if (k < 3) sb.Append(' ');
                    }
                    s = sb.Append("</color>").ToString();
                }
                if (_tableCodeTxt.text != s) _tableCodeTxt.text = s;
            }
        }
    }
}
