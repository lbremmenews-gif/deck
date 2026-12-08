using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// La Main de Dieu (ennemi « main_dieu ») : six poses, chacune sa carte fixe et sa planche (main, main_4, main_3, main_2, main_poing,
    /// main_index). main_index quand elle montre un héros (foes[i].bound), sinon selon les doigts levés (foes[i].counter : 5, 4, 3, 2, 1 = poing).
    /// « doigt_replie » et « poing » : changement de planche avec un petit choc ; « montre_du_doigt » : le coup « doigt » sur la carte du héros.
    /// Tant que heroes[i].shown, ce héros garde un contour pointillé rouge et l'étiquette « montré du doigt : couvrez-le ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        private readonly Dictionary<int, string> _handPose = new Dictionary<int, string>();
        public string DebugHandPose = "";
        public int DebugShownHero = -1;

        public static bool IsHand(string foeId) => (foeId ?? "").ToLowerInvariant() == "main_dieu";

        private static string HandPoseOf(F.FoeV foe)
        {
            if (foe.bound >= 0) return "main_index";
            switch (foe.counter)
            {
                case 4: return "main_4";
                case 3: return "main_3";
                case 2: return "main_2";
                case 1: return "main_poing";
                default: return "main";
            }
        }

        /// <summary>Change la planche de la Main quand sa pose change (un petit choc).</summary>
        private void HandPose(UnitW uw, F.FoeV foe)
        {
            if (!IsHand(foe.foeId) || _art == null || uw.card == null) return;
            string pose = HandPoseOf(foe);
            DebugHandPose = pose;
            if (_handPose.TryGetValue(foe.id, out string had) && had == pose) return;
            bool first = had == null;
            _handPose[foe.id] = pose;
            Texture2D still = _art.Card(pose);
            if (still == null) return;
            Texture2D flip = _art.FlipFor(still);
            if (uw.mat != null)
            {
                uw.mat.mainTexture = flip != null ? flip : still;
                uw.flip = flip != null;
                if (flip != null) { uw.mat.SetFloat("_Cols", Deck.Vfx.CardFlipbook.Columns); uw.mat.SetFloat("_Rows", Deck.Vfx.CardFlipbook.Rows); }
            }
            uw.card.texture = flip != null ? flip : still;
            if (!first) { uw.shakeStart = Now; uw.squashStart = Now; Sfx.Play("marteau", 0.6f, pose == "main_poing" ? 0.7f : 1.1f); }
        }

        /// <summary>Les effets de la Main : doigt replié, poing, montré du doigt.</summary>
        private bool HandFx(EventLine l, float at)
        {
            switch (l.vfx)
            {
                case "doigt_replie":
                case "poing":
                    At(at, () => { if (Application.isPlaying) Juice.Shake(l.vfx == "poing" ? 10f : 5f, 0.25f); });
                    return true;
                case "montre_du_doigt":
                    {
                        int target = l.targetId;
                        SpawnStrike("doigt", target, at, 1f);
                        At(at + StrikeImpact / StrikeFps, () => { if (Application.isPlaying) { Juice.Shake(5f, 0.2f); Juice.Flash(UiKit.Red, 0.12f, 0.12f); } Sfx.Play("malus", 0.7f); });
                        return true;
                    }
            }
            return false;
        }

        /// <summary>Le héros montré du doigt : contour pointillé rouge et étiquette, tant que shown est vrai.</summary>
        private void ShownMark(UnitW uw, F.HeroV h)
        {
            DestroyChildren(uw.root, "Montré du doigt");
            if (!h.shown || !h.alive) return;
            DebugShownHero = h.id;
            RectTransform box = UiKit.Rect("Montré du doigt", uw.root);
            Local(box, 0, 0, uw.w + 18f, uw.h + 18f);
            float w = uw.w + 18f, hh = uw.h + 18f;
            const float dash = 16f, gap = 10f, th = 4f;
            void Dashes(float x0, float y0, float x1, float y1)
            {
                float len = Vector2.Distance(new Vector2(x0, y0), new Vector2(x1, y1));
                bool horiz = Mathf.Abs(y1 - y0) < 0.1f;
                for (float s = 0f; s < len; s += dash + gap)
                {
                    float l2 = Mathf.Min(dash, len - s);
                    Image d = Img(box, "__aucun", "Tiret"); d.sprite = null; d.color = UiKit.Red; d.raycastTarget = false;
                    if (horiz) Local(d.rectTransform, x0 + s + l2 * 0.5f, y0, l2, th);
                    else Local(d.rectTransform, x0, y0 + s + l2 * 0.5f, th, l2);
                }
            }
            Dashes(-w * 0.5f, -hh * 0.5f, w * 0.5f, -hh * 0.5f);
            Dashes(-w * 0.5f, hh * 0.5f, w * 0.5f, hh * 0.5f);
            Dashes(-w * 0.5f, -hh * 0.5f, -w * 0.5f, hh * 0.5f);
            Dashes(w * 0.5f, -hh * 0.5f, w * 0.5f, hh * 0.5f);
            Image tag = Img(box, "__aucun", "Étiquette"); tag.sprite = null; tag.color = UiKit.Cream; tag.raycastTarget = false;
            Local(tag.rectTransform, 0, -hh * 0.5f - 24f, Mathf.Max(uw.w + 40f, 230f), 34f);
            tag.rectTransform.localEulerAngles = new Vector3(0, 0, -1.5f);
            UiKit.InkOutline(tag.gameObject, 2f);
            TextMeshProUGUI t = Txt(tag.rectTransform, "montré du doigt : couvrez-le", 15, UiKit.Red, true, TextAlignmentOptions.Center);
            UiKit.Stretch(t.rectTransform);
            t.enableAutoSizing = true; t.fontSizeMin = 10; t.fontSizeMax = 15;
            t.raycastTarget = false;
        }
    }
}
