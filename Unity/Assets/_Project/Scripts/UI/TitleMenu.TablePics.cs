using System.Collections.Generic;
using TMPro;
using UnityEngine;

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

        private void ClearTablePics() { _tableFan.Clear(); _tableCrown = null; _tableEnv = null; _tableCodeTxt = null; _tableHover = -1; }

        private void TickTablePics(int hover)
        {
            if (hover != _tableHover) { _tableHover = hover; _tableAt = Time.time; }
            float t = Time.time - _tableAt;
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
