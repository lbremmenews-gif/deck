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
    /// main_index). Depuis le 8 décembre midi elle joue un doigt par tour (foes[i].finger : 0 Pouce, 1 Index, 2 Majeur, 3 Annulaire,
    /// 4 Auriculaire, 5 le poing, -1 coup annulé). main_index quand c'est le tour de l'Index, sinon selon les doigts levés
    /// (foes[i].counter : 5, 4, 3, 2, 1 = poing).
    /// Effets : « doigt_pouce » … « doigt_auriculaire » (le nom du doigt s'écrit sur la Main), « enferme » (le coup « doigt » sur le héros),
    /// « libere » et « relache » (« LIBRE »), « doigt_replie » et « poing » (changement de planche avec un petit choc), « doigt_secoue ».
    /// Tant que heroes[i].jailed > 0 : des barreaux sur la carte du héros et l'étiquette « ENFERMÉ » qui dit comment le libérer.
    /// Tant que heroes[i].shown : contour pointillé rouge et « visé par la Main : couvrez-le » (le Pouce ou l'Auriculaire va le frapper seul).
    /// </summary>
    public sealed partial class CombatScreen
    {
        private readonly Dictionary<int, string> _handPose = new Dictionary<int, string>();
        public string DebugHandPose = "";
        public int DebugShownHero = -1;
        public int DebugJailedHero = -1;
        public string DebugFingerWord = "";
        public float DebugFingerWordAt;

        public static bool IsHand(string foeId) => (foeId ?? "").ToLowerInvariant() == "main_dieu";

        private static string HandPoseOf(F.FoeV foe)
        {
            if (foe.finger == 1 && foe.counter > 1) return "main_index";
            switch (foe.counter)
            {
                case 4: return "main_4";
                case 3: return "main_3";
                case 2: return "main_2";
                case 1: return "main_poing";
                default: return "main";
            }
        }

        /// <summary>L'état de la Main sous sa carte : « Doigts levés : 4. Ce tour : le Majeur », sans la phrase du héros enfermé.</summary>
        private static string HandState(string ruleState)
        {
            if (string.IsNullOrEmpty(ruleState)) return ruleState ?? "";
            int jail = ruleState.IndexOf(" est enfermé", System.StringComparison.Ordinal);
            if (jail < 0) return ruleState;
            int dot = ruleState.LastIndexOf(". ", jail, System.StringComparison.Ordinal);
            return dot > 0 ? ruleState.Substring(0, dot) : ruleState;
        }

        /// <summary>Si mon héros est enfermé : ce qu'il reste à infliger à la Main pour le libérer (0 si on ne sait pas) ; -1 s'il est libre.</summary>
        private static int MyJailCage(PlayerView v)
        {
            if (v == null || !v.hasFlow || v.flow == null || v.flow.combat == null) return -1;
            F.CombatV c = v.flow.combat;
            F.HeroV me = c.heroes.FirstOrDefault(h => h.id == c.myHero);
            if (me == null || !me.alive || me.jailed <= 0) return -1;
            int cage = 0;
            foreach (F.FoeV foe in c.foes) if (foe.alive && foe.cage > cage) cage = foe.cage;
            return cage;
        }

        private static string JailWords(int cage)
            => "Tu es enfermé. " + (cage > 0 ? "Si tes alliés blessent la Main de " + cage + ", tu pourras jouer ce tour-ci." : "Tes alliés peuvent te libérer en blessant la Main.");

        /// <summary>Le bandeau au-dessus de ma main quand la Main de Dieu m'enferme (null : pas de bandeau).</summary>
        private void JailBanner(string s)
        {
            DestroyChildren(_hud, "Bandeau enfermé");
            if (s == null) return;
            Image bg = Img(_hud, "__aucun", "Bandeau enfermé"); bg.sprite = null; bg.color = UiKit.Cream; bg.raycastTarget = false;
            Place(bg.rectTransform, 960, 884, 640, 36);
            UiKit.InkOutline(bg.gameObject, 2f);
            TextMeshProUGUI t = Txt(bg.rectTransform, s, 17, UiKit.Red, true, TextAlignmentOptions.Center);
            // le papier suit sa phrase, avec de l'air de chaque côté
            float w = Mathf.Clamp(t.Measure(s).x + 48f, 400f, 860f);
            Place(bg.rectTransform, Mathf.Min(960f, 1274f - w * 0.5f), 884, w, 36); // la bulle de « Fin du tour » commence à x 1288 : elle cachait la fin de la phrase (revue 47)
            Local(t.rectTransform, 0, 0, w - 32f, 34f);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true; t.fontSizeMin = 11; t.fontSizeMax = 17;
            t.raycastTarget = false;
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
            if (flip == null) still = LocArt.Of(still);
            if (uw.mat != null)
            {
                uw.mat.mainTexture = flip != null ? flip : still;
                uw.flip = flip != null;
                if (flip != null) { uw.mat.SetFloat("_Cols", Deck.Vfx.CardFlipbook.Columns); uw.mat.SetFloat("_Rows", Deck.Vfx.CardFlipbook.Rows); }
            }
            uw.card.texture = flip != null ? flip : still;
            if (!first) { uw.shakeStart = Now; uw.squashStart = Now; Sfx.Play("marteau", 0.6f, pose == "main_poing" ? 0.7f : 1.1f); }
        }

        private static readonly string[] FingerWords = { "LE POUCE", "L'INDEX", "LE MAJEUR", "L'ANNULAIRE", "L'AURICULAIRE" };

        /// <summary>Écrit un mot sur la carte de la Main (le doigt qui joue, « COUP ANNULÉ »).</summary>
        private void HandWord(string word, Color color, float at)
        {
            DebugFingerWord = word; DebugFingerWordAt = at;
            foreach (int id in _handPose.Keys.ToList())
            {
                if (!_unitsById.TryGetValue(id, out UnitW u) || !u.monster) continue;
                int uid = id;
                // Le nom du doigt s'écrit en haut de la carte de la Main, sur un papier, loin des chiffres des coups (au milieu de la carte) :
                // il apparaît, reste lisible 1,4 s, puis s'efface.
                At(at, () =>
                {
                    if (!_unitsById.TryGetValue(uid, out UnitW uw) || uw.root == null) return;
                    RectTransform rt = UiKit.Rect("Doigt " + word, _fx);
                    Vector2 c = uw.center + new Vector2(0f, -uw.h * 0.5f + 64f);
                    Place(rt, c.x, c.y, Mathf.Max(260f, uw.w + 40f), 58f);
                    Image paper = Img(rt, "__aucun", "Papier"); paper.sprite = null; paper.color = UiKit.Cream; paper.raycastTarget = false;
                    UiKit.Stretch(paper.rectTransform);
                    Image rim = Img(rt, "__aucun", "Trait"); rim.sprite = null; rim.color = UiKit.Ink; rim.raycastTarget = false;
                    Local(rim.rectTransform, 0, 27f, Mathf.Max(260f, uw.w + 40f), 4f);
                    TextMeshProUGUI t = Txt(rt, word, 34, color, true, TextAlignmentOptions.Center, 4);
                    UiKit.Stretch(t.rectTransform);
                    t.enableAutoSizing = true; t.fontSizeMin = 20; t.fontSizeMax = 34; t.raycastTarget = false;
                    var cg = rt.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false;
                    var fx = new Fx { rt = rt, t0 = Now, life = 1.9f };
                    fx.tick = (ff, k) =>
                    {
                        if (rt == null) return;
                        cg.alpha = k < 0.15f ? k / 0.15f : k > 1.5f ? Mathf.Clamp01(1f - (k - 1.5f) / 0.4f) : 1f;
                        float s = k < 0.15f ? 1.25f - 0.25f * (k / 0.15f) : 1f;
                        rt.localScale = new Vector3(s, s, 1f);
                        if (k >= 1.9f) Destroy(rt.gameObject);
                    };
                    _fxList.Add(fx);
                });
            }
        }

        /// <summary>Les effets de la Main : le doigt qui joue, héros enfermé puis libéré, doigt replié, coup annulé, poing.</summary>
        private bool HandFx(EventLine l, float at)
        {
            switch (l.vfx)
            {
                case "doigt_pouce": case "doigt_index": case "doigt_majeur": case "doigt_annulaire": case "doigt_auriculaire":
                    {
                        int k = l.vfx == "doigt_pouce" ? 0 : l.vfx == "doigt_index" ? 1 : l.vfx == "doigt_majeur" ? 2 : l.vfx == "doigt_annulaire" ? 3 : 4;
                        HandWord(FingerWords[k], UiKit.Red, at);
                        At(at, () => { if (Application.isPlaying) Juice.Shake(3f, 0.15f); });
                        return true;
                    }
                case "doigt_replie":
                case "poing":
                    At(at, () => { if (Application.isPlaying) Juice.Shake(l.vfx == "poing" ? 10f : 5f, 0.25f); });
                    if (l.vfx == "doigt_replie" && l.text != null && l.text.Contains("annulé")) HandWord("COUP ANNULÉ", UiKit.Ink, at + 0.3f);
                    return true;
                case "doigt_secoue":
                    HandWord("COUP ANNULÉ", UiKit.Ink, at);
                    At(at, () => Sfx.Play("etourdi", 0.6f));
                    return true;
                case "enferme":
                case "montre_du_doigt":
                    {
                        int target = l.targetId;
                        if (target < 0) return l.vfx == "enferme";
                        SpawnStrike("doigt", target, at, _foeSlotN);
                        At(at + StrikeImpact / StrikeFps, () => { if (Application.isPlaying) { Juice.Shake(l.vfx == "enferme" ? 9f : 5f, 0.25f); Juice.Flash(UiKit.Red, 0.12f, 0.12f); } Sfx.Play("malus", 0.7f); });
                        if (l.vfx == "enferme") Pop(target, "ENFERMÉ", UiKit.Red, null, at + StrikeImpact / StrikeFps, false);
                        return true;
                    }
                case "libere":
                case "relache":
                    {
                        int target = l.targetId;
                        if (target >= 0) Pop(target, "LIBRE", UiKit.Green, null, at, false);
                        At(at, () => { if (Application.isPlaying) Juice.Shake(4f, 0.2f); Sfx.Play("bonus", 0.7f); });
                        return true;
                    }
            }
            return false;
        }

        /// <summary>Le héros enfermé par l'Index : un voile, des barreaux sur sa carte et une étiquette qui dit comment le libérer, tant que jailed est positif.
        /// Tout tient dans la carte : rien ne déborde sur la carte voisine.</summary>
        private void JailMark(UnitW uw, F.HeroV h, F.FlowView f)
        {
            DestroyChildren(uw.root, "Enfermé");
            if (h.jailed <= 0 || !h.alive) { if (DebugJailedHero == h.id) DebugJailedHero = -1; return; }
            DebugJailedHero = h.id;
            RectTransform box = UiKit.Rect("Enfermé", uw.root);
            Local(box, 0, 0, uw.w, uw.h);
            Image veil = Img(box, "__aucun", "Voile"); veil.sprite = null; veil.color = new Color(0.1f, 0.09f, 0.13f, 0.4f); veil.raycastTarget = false;
            Local(veil.rectTransform, 0, 0, uw.w - 6f, uw.h - 6f);
            const int bars = 5;
            for (int i = 0; i < bars; i++)
            {
                Image b = Img(box, "__aucun", "Barreau"); b.sprite = null; b.color = UiKit.Ink; b.raycastTarget = false;
                Local(b.rectTransform, -uw.w * 0.5f + uw.w * (i + 0.5f) / bars, 0, 7f, uw.h - 6f);
                b.rectTransform.localEulerAngles = new Vector3(0, 0, i % 2 == 0 ? 0.8f : -0.8f);
            }
            foreach (float y in new[] { -uw.h * 0.5f + 12f, uw.h * 0.5f - 12f })
            {
                Image r = Img(box, "__aucun", "Traverse"); r.sprite = null; r.color = UiKit.Ink; r.raycastTarget = false;
                Local(r.rectTransform, 0, y, uw.w - 4f, 9f);
            }
            int cage = 0;
            if (f != null && f.combat != null) foreach (F.FoeV foe in f.combat.foes) if (foe.alive && foe.cage > cage) cage = foe.cage;
            Image tag = Img(box, "__aucun", "Étiquette"); tag.sprite = null; tag.color = UiKit.Cream; tag.raycastTarget = false;
            Local(tag.rectTransform, 0, uw.h * 0.1f, uw.w - 12f, 78f);
            tag.rectTransform.localEulerAngles = new Vector3(0, 0, -1.5f);
            UiKit.InkOutline(tag.gameObject, 2f);
            string s = "<b>ENFERMÉ</b>\n<size=76%>" + (cage > 0 ? "blessez la Main de " + cage : "la Main le tient") + "\n" + (h.jailed > 1 ? h.jailed + " tours au plus" : "dernier tour") + "</size>";
            TextMeshProUGUI t = Txt(tag.rectTransform, s, 18, UiKit.Red, false, TextAlignmentOptions.Center);
            UiKit.Stretch(t.rectTransform);
            t.margin = new Vector4(4, 2, 4, 2);
            t.enableAutoSizing = true; t.fontSizeMin = 9; t.fontSizeMax = 18;
            t.raycastTarget = false;
        }

        /// <summary>Le héros que la Main va frapper seul (le Pouce, l'Auriculaire) : contour pointillé rouge et étiquette, tant que shown est vrai.</summary>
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
            // pas plus large que la carte : l'étiquette ne passe pas sur la carte voisine. Sur la mienne, une seule ligne : « −25 PV » se pose au-dessus
            // (CombatScreen.Incoming.cs) ; il s'écrivait en travers de « couvrez-le » (partie en ligne du 26 décembre), qui s'adresse aux autres.
            Local(tag.rectTransform, 0, -hh * 0.5f - (uw.mine ? 7f + HandSignH * 0.5f : 32f), uw.w + 8f, uw.mine ? HandSignH : 50f);
            tag.rectTransform.localEulerAngles = new Vector3(0, 0, -1.5f);
            UiKit.InkOutline(tag.gameObject, 2f);
            TextMeshProUGUI t = Txt(tag.rectTransform, uw.mine ? "La Main te vise" : "visé par la Main : couvrez-le", 15, UiKit.Red, true, TextAlignmentOptions.Center);
            UiKit.Stretch(t.rectTransform);
            // sur deux lignes : sur une seule, la phrase était minuscule et sortait du papier
            t.margin = new Vector4(8, 2, 8, 2);
            t.textWrappingMode = uw.mine ? TextWrappingModes.NoWrap : TextWrappingModes.Normal; t.lineSpacing = -14f;
            t.enableAutoSizing = true; t.fontSizeMin = 11; t.fontSizeMax = uw.mine ? 19 : 17;
            t.raycastTarget = false;
        }
        private const float HandSignH = 32f;

        /// <summary>Pour l'essai : la Main me montre du doigt ; rend l'étiquette de ma carte et le papier des coups attendus, sur la scène.</summary>
        public Rect[] DebugHandAtMe(bool on)
        {
            foreach (F.HeroV h in _v.flow.combat.heroes)
                if (_unitsById.TryGetValue(h.id, out UnitW uw) && uw.mine)
                {
                    h.shown = on;
                    ShownMark(uw, h); UpdateIncoming(_v);
                    Transform sign = on ? uw.root.Find("Montré du doigt/Étiquette") : null;
                    return new[] { sign != null ? StageRectOf((RectTransform)sign) : new Rect(), _incomingT != null && _incomingT.gameObject.activeSelf ? StageRectOf(_incomingPaper.rectTransform) : new Rect() };
                }
            return new[] { new Rect(), new Rect() };
        }
    }
}
