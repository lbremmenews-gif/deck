using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Couper les micros (Loïc, 22 décembre, devant la règle des Backrooms : « ça devrait être en rouge bien voyant », puis « ou même un popup qui
    /// dit au début de couper les micros pour cet event »). L'événement s'ouvre sur un grand message rouge, à refermer d'un clic ; la consigne
    /// reste ensuite en rouge au-dessus de la règle, et l'avis de la fin dit de rallumer les micros. Dessins : Docs/maquette-vfx/micro.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Les joueurs qui ont déjà refermé le message de cet événement (vidé dès qu'on quitte l'événement).</summary>
        private readonly HashSet<int> _silenceSeen = new HashSet<int>();
        /// <summary>Un essai « -deck-… » passe le message ; SilenceForce le montre quand même.</summary>
        public static bool SilenceForce;
        /// <summary>Tests : le grand message « COUPEZ VOS MICROS » est à l'écran.</summary>
        public bool DebugSilencePopup { get; private set; }
        /// <summary>Tests : la dernière consigne écrite en rouge au-dessus d'une règle.</summary>
        public string DebugShout = "";

        private void DrawSilencePopup(F.EventV e, int seat, bool voted)
        {
            DebugSilencePopup = e.silence && !voted && !_silenceSeen.Contains(seat) && (!TestArgs || SilenceForce);
            if (!DebugSilencePopup) return;
            Image veil = Img(_phase, "__aucun", "Voile du silence"); veil.sprite = null;
            veil.color = new Color(0.06f, 0.05f, 0.07f, 0.9f);
            PlaceTL(veil.rectTransform, -400, -400, StageW + 800, StageH + 800);
            veil.raycastTarget = true; // aucune porte ne se prend à travers
            Image panel = Img(_phase, "billet_papier", "Coupez vos micros");
            if (panel.sprite != null) panel.type = Image.Type.Sliced;
            panel.color = UiKit.Hex(0xe8573f);
            Place(panel.rectTransform, 960, 540, 1120, 640);
            panel.raycastTarget = true;

            RectTransform icon = UiKit.Rect("Micro barré", _phase);
            Place(icon, 960, 384, 230, 230);
            Image disc = Img(icon, "pastille_nombre", "Rond"); disc.color = UiKit.Ink; Local(disc.rectTransform, 0, 0, 230, 230);
            Image inner = Img(icon, "pastille_nombre", "Rond (clair)"); inner.color = UiKit.Cream; Local(inner.rectTransform, 0, 0, 216, 216);
            Image mic = Img(icon, "micro_coupe", "Micro"); if (mic.sprite == null) mic.enabled = false; Local(mic.rectTransform, 0, 0, 190, 190);
            if (!TestArgs) _mapAnim.Add((now, st) => { if (icon != null) { float k = 1f + 0.035f * Mathf.Sin(now * 4f); icon.localScale = new Vector3(k, k, 1f); } });

            TextMeshProUGUI big = Txt(_phase, "COUPEZ VOS MICROS", 74, UiKit.Cream, true, TextAlignmentOptions.Center, 4);
            big.enableAutoSizing = true; big.fontSizeMin = 40; big.fontSizeMax = 74;
            Place(big.rectTransform, 960, 556, 1020, 96);
            TextMeshProUGUI why = Txt(_phase, "Plus un mot avant la fin de l'événement.", 30, UiKit.Cream, false, TextAlignmentOptions.Center);
            Place(why.rectTransform, 960, 634, 1000, 44);
            Button ok = KitButton(_phase, "bouton_jaune", "MON MICRO EST COUPÉ", 960, 748, 460, 84, 27, UiKit.Ink, () => { _silenceSeen.Add(seat); Redraw(); });
            DebugTarget("silence:ok", ok.targetGraphic);
        }

        /// <summary>Une consigne en rouge bien voyante : une bande pleine, le micro et les mots en grand.</summary>
        private void ShoutBand(Transform parent, string words, string icon, float cx, float cy, float w, float h, float size)
        {
            Image edge = Img(parent, "__aucun", "Consigne (bord)"); edge.sprite = null; edge.color = UiKit.Ink;
            Place(edge.rectTransform, cx, cy, w, h);
            Image band = Img(parent, "__aucun", "Consigne"); band.sprite = null; band.color = UiKit.Hex(0xd23b24);
            Place(band.rectTransform, cx, cy, w - 6f, h - 6f);
            TextMeshProUGUI t = Txt(parent, words, size, UiKit.Cream, true, TextAlignmentOptions.Center, 3);
            float tw = Mathf.Min(t.GetPreferredValues(words, 2000f, h).x + 6f, w - h - 40f), side = h - 10f;
            t.enableAutoSizing = true; t.fontSizeMin = 15; t.fontSizeMax = size;
            Place(t.rectTransform, cx + side * 0.5f + 5f, cy, tw, h - 8f);
            Image disc = Img(parent, "pastille_nombre", "Rond"); disc.color = UiKit.Cream;
            Place(disc.rectTransform, cx - tw * 0.5f - 5f, cy, side, side);
            Image mic = Img(parent, icon, "Micro"); if (mic.sprite == null) mic.enabled = false;
            Place(mic.rectTransform, cx - tw * 0.5f - 5f, cy, side * 0.84f, side * 0.84f);
        }

        /// <summary>La consigne en majuscules qui ouvre une règle (« COUPEZ VOS MICROS. ») sort de la règle, sans son point ; vide s'il n'y en a pas.</summary>
        public static string RuleShout(ref string rules)
        {
            var m = System.Text.RegularExpressions.Regex.Match(rules ?? "", "^([A-ZÀÂÇÉÈÊÎÔŒ' ]{8,})\\.\\s+");
            if (!m.Success) return "";
            rules = rules.Substring(m.Length);
            return m.Groups[1].Value;
        }
    }
}
