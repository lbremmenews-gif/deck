using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    public sealed partial class CombatScreen
    {
        /// <summary>
        /// Un carton posé dans une chambre de l'hôtel : ce qu'on y achète, une phrase par ligne avec de l'air entre elles, ou ce que dit son vendeur (en italique).
        /// D'un seul bloc, c'étaient trois lignes collées dont la dernière n'avait qu'un ou deux mots (visite de l'hôtel, 26 décembre).
        /// </summary>
        private void SaidCard(Transform box, string name, string text, float cx, float cy, float w, float h, float size, bool spoken = false)
        {
            Image card = Img(box, "carton_aide", name);
            Place(card.rectTransform, cx, cy, w, h);
            if (card.sprite != null) card.color = Color.white;
            SaidLines said = new SaidLines(text, line =>
            {
                TextMeshProUGUI t = Txt(card.rectTransform, line, size, UiKit.Ink, false);
                t.textWrappingMode = TextWrappingModes.Normal;
                if (spoken) t.fontStyle = FontStyles.Italic;
                return t;
            }).Fit(w - 70f, h - 30f, size, 15f, 0.28f, spoken ? 0f : size * 0.78f);
            said.Lay(Local, 0f, -2f - said.Height * 0.5f);
        }

        /// <summary>
        /// Les phrases d'un compte rendu, l'une sous l'autre : chacune est un texte à elle, avec de l'air avant la suivante et des lignes égales
        /// (EvenWidth). D'un seul bloc, la largeur ne peut pas aller à toutes les phrases à la fois : la plupart laissaient un ou deux mots seuls
        /// sur leur dernière ligne (« La Cloche », « Le Christ cosmique », « La Longue-Vue », partie du 26 décembre).
        /// </summary>
        private sealed class SaidLines
        {
            private readonly List<TextMeshProUGUI> _texts;
            private readonly List<float> _heights = new List<float>(), _widths = new List<float>();
            private float _air;

            /// <summary>La place que prennent les phrases, l'air compris.</summary>
            public float Height { get; private set; }

            public SaidLines(string text, Func<string, TextMeshProUGUI> write)
            {
                _texts = (text ?? "").Split('\n').Where(s => s.Trim().Length > 0).Select(write).ToList();
                foreach (TextMeshProUGUI t in _texts) t.enableAutoSizing = false;
            }

            /// <summary>
            /// La plus grande taille où tout tient dans most pixels de haut. air : ce qu'il y a entre deux phrases, en part de la taille.
            /// oneLine : jusqu'à cette taille, mieux vaut écrire un rien plus petit que couper une phrase en deux (0 : ne pas essayer).
            /// </summary>
            public SaidLines Fit(float width, float most, float size, float least, float air, float oneLine = 0f)
            {
                if (oneLine > 0f)
                {
                    float longest = 1f;
                    foreach (TextMeshProUGUI t in _texts) { t.fontSize = size; longest = Mathf.Max(longest, t.Measure(t.text, 9999f, 0f).x); }
                    float fits = Mathf.Floor(size * Mathf.Min(1f, (width - 6f) / longest));
                    if (fits >= oneLine) size = fits;
                }
                for (; ; size--)
                {
                    _air = air * size;
                    _heights.Clear();
                    foreach (TextMeshProUGUI t in _texts) { t.fontSize = size; _heights.Add(t.Measure(t.text, width, 0f).y); }
                    Height = _heights.Sum() + _air * Mathf.Max(0, _texts.Count - 1);
                    if (Height <= most || size <= least) break;
                }
                _widths.Clear();
                foreach (TextMeshProUGUI t in _texts) _widths.Add(EvenWidth(t, t.text, width));
                return this;
            }

            /// <summary>Les pose de haut en bas à partir de top, avec Place ou Local, par-dessus la feuille : elles sont nées avant elle, pour la mesurer.</summary>
            public void Lay(Action<RectTransform, float, float, float, float> put, float x, float top)
            {
                for (int i = 0; i < _texts.Count; i++)
                {
                    put(_texts[i].rectTransform, x, top + _heights[i] * 0.5f, _widths[i] + 8f, _heights[i] + 6f);
                    _texts[i].transform.SetAsLastSibling();
                    top += _heights[i] + _air;
                }
            }
        }
    }
}
