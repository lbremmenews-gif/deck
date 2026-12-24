using System.Collections.Generic;
using Deck.Authority;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// La chute d'un héros (demande de Loïc du 9 décembre : « les joueurs, leur carte tombe sur le côté avec des croix sur les yeux
    /// pour dire qu'ils sont morts »). Quand un héros tombe à 0 PV, sa carte bascule en arrière et se couche sur le sol, au moment
    /// du coup qui l'abat ; une croix à l'encre se pose alors sur chacun de ses yeux (Art/UI/croix_oeil). Couchée, la carte est plus
    /// longue que large : elle rétrécit (FallScale) pour tenir dans sa place, sans toucher la carte voisine. Relevé, le héros se
    /// redresse et les croix s'en vont. Tout ce qui est posé sur la carte (nom du joueur, cierges, bras arraché) tombe avec elle.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float FallLife = 0.5f, RiseLife = 0.4f, FallScale = 0.65f;
        private static readonly Color FallTint = new Color(0.86f, 0.83f, 0.81f, 1f);

        /// <summary>Les yeux de chaque héros sur l'image 0 de sa planche (repère 384 × 600) : x, y du centre, largeur de la croix (plus large que l'œil : couchée, la carte est petite, la croix doit se lire de loin).
        /// Ordre de GreyboxArt.HeroCard : 0 Rat, 1 Crapaud, 2 Hibou, 3 Serpent, 4 Poisson, 5 Chien. Le Rat, le Serpent et le Poisson sont de profil : un seul œil.</summary>
        private static readonly float[][] HeroEyes =
        {
            new[] { 225f, 188f, 64f },
            new[] { 131f, 197f, 84f, 256f, 197f, 84f },
            new[] { 157f, 192f, 70f, 228f, 192f, 70f },
            new[] { 267f, 183f, 62f },
            new[] { 237f, 303f, 58f },                  // 4 le Poisson : de profil dans son bocal, un seul œil
            new[] { 150f, 189f, 70f, 236f, 189f, 70f }, // 5 le Chien
        };

        /// <summary>Pour le test : chutes lancées, héros couchés à l'écran, croix posées, dernière chute.</summary>
        public int DebugHeroFalls, DebugHeroRises;
        public float DebugLastFallAt = -10f;
        public int DebugFallenNow { get { int n = 0; foreach (UnitW uw in _unitsById.Values) if (uw.hero && uw.fallen) n++; return n; } }
        public int DebugFallCrosses { get { int n = 0; foreach (UnitW uw in _unitsById.Values) if (uw.hero && uw.crosses != null && uw.crosses.gameObject.activeSelf) n += uw.crosses.childCount; return n; } }

        /// <summary>Tests (captures) : couche un héros (le mien, ou le premier allié) sans toucher aux règles, puis le relève après « hold » secondes.</summary>
        public float DebugPlayFall(bool mine, float hold)
        {
            foreach (UnitW uw in _unitsById.Values)
            {
                if (!uw.hero || uw.mine != mine || uw.fallen) continue;
                UnitW u = uw;
                u.fallForced = true; u.fallen = true; u.fallStart = Now + 0.05f;
                DebugHeroFalls++; DebugLastFallAt = u.fallStart;
                At(Now + 0.05f + hold, () => { if (u.root == null) return; u.fallForced = false; u.fallen = false; u.riseStart = Now; DebugHeroRises++; if (u.card != null) u.card.color = Color.white; });
                return u.fallStart;
            }
            return -1f;
        }

        /// <summary>À chaque vue : un héros à terre se couche, un héros relevé se redresse. « animate » faux : il est déjà couché (ou debout).</summary>
        private void SyncHeroFall(UnitW uw, UnitView u, bool animate)
        {
            if (uw.fallForced) return;
            if (!u.alive && !uw.fallen)
            {
                uw.fallen = true;
                uw.fallStart = animate ? Now : Now - 10f; // la ligne « Downed » du lot recale la chute sur le coup (HeroFallAt)
                DebugHeroFalls++; DebugLastFallAt = uw.fallStart;
            }
            else if (u.alive && uw.fallen)
            {
                uw.fallen = false;
                uw.riseStart = animate ? Now : Now - 10f;
                DebugHeroRises++;
            }
            if (u.alive && uw.card != null) uw.card.color = Color.white;
        }

        /// <summary>La ligne « Downed » : la carte ne bascule qu'à l'heure du coup qui abat le héros.</summary>
        private void HeroFallAt(int unitId, float hit)
        {
            if (!_unitsById.TryGetValue(unitId, out UnitW uw) || !uw.hero || !uw.fallen || uw.fallForced) return;
            if (Now - uw.fallStart > 0.05f) return; // déjà couché avant ce lot
            uw.fallStart = Mathf.Max(hit, Now);
            DebugLastFallAt = uw.fallStart;
        }

        /// <summary>0 debout, 1 couchée : elle part lentement, accélère, touche le sol aux deux tiers et rebondit une fois.</summary>
        private static float FallCurve(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            if (t < 0.66f) { float a = t / 0.66f; return a * a; }
            return 1f - 0.1f * Mathf.Sin(Mathf.PI * (t - 0.66f) / 0.34f);
        }

        /// <summary>Après la pose normale de la carte (TickUnit) : la chute ou le redressement prennent la main sur le corps de la carte.</summary>
        private void TickHeroFall(UnitW uw, float now)
        {
            if (!uw.hero || uw.fallStart < -50f) return;
            float q;
            if (uw.fallen) q = FallCurve(Step(now - uw.fallStart) / FallLife);
            else
            {
                float e = Mathf.Clamp01(Step(now - uw.riseStart) / RiseLife);
                q = 1f - e * e * (3f - 2f * e);
                if (e >= 1f) { uw.fallStart = -100f; q = 0f; }
            }
            if (q <= 0f) { if (uw.crosses != null) uw.crosses.gameObject.SetActive(false); return; } // pas encore tombée, ou relevée : la carte vit normalement
            float sc = Mathf.Lerp(1f, FallScale, Mathf.Clamp01(q));
            float rad = q * 90f * Mathf.Deg2Rad;
            // le bas de la carte ne quitte pas le sol : son centre descend à mesure qu'elle se couche
            float half = (uw.w * Mathf.Abs(Mathf.Sin(rad)) + uw.h * Mathf.Abs(Mathf.Cos(rad))) * sc * 0.5f;
            uw.body.localEulerAngles = new Vector3(0f, 0f, q * 90f);
            uw.body.anchoredPosition = new Vector2(0f, -(uw.h * 0.5f - half));
            uw.body.localScale = new Vector3(sc, sc, 1f);
            if (uw.mat != null && uw.flip) uw.mat.SetFloat("_Frame", 0f); // image 0 : les yeux sont là où les croix se posent
            if (uw.fallen && uw.card != null) uw.card.color = Color.Lerp(Color.white, FallTint, Mathf.Clamp01(q));
            // les croix : posées quand la carte touche le sol, retirées dès qu'elle se relève
            bool cross = uw.fallen && now - uw.fallStart >= FallLife * 0.66f;
            if (cross && uw.crosses == null) BuildCrosses(uw);
            if (uw.crosses == null) return;
            if (uw.crosses.gameObject.activeSelf != cross) uw.crosses.gameObject.SetActive(cross);
            if (!cross) return;
            uw.crosses.SetAsLastSibling();
            float pop = Step(now - uw.fallStart - FallLife * 0.66f); // elles arrivent un peu grandes, une image et demie
            float ps = pop < 0.125f ? 1.25f - 2f * pop : 1f;
            uw.crosses.localScale = new Vector3(ps, ps, 1f);
        }

        private void BuildCrosses(UnitW uw)
        {
            int kind = -1;
            if (_art != null) _art.HeroCard(uw.vfxClass, out kind);
            if (kind < 0 || kind >= HeroEyes.Length || uw.card == null) return;
            uw.crosses = UiKit.Rect("Croix sur les yeux", uw.body);
            Local(uw.crosses, 0f, 0f, uw.w, uw.h);
            float[] e = HeroEyes[kind];
            float k = uw.w / FaceW;
            for (int i = 0; i + 2 < e.Length; i += 3)
            {
                Image x = Img(uw.crosses, "croix_oeil", "Croix");
                x.raycastTarget = false;
                if (x.sprite == null) { x.enabled = false; continue; }
                // la planche (384 × 600) couvre toute la carte : un point de l'image se pose au même endroit de la carte
                Local(x.rectTransform, (e[i] / FaceW - 0.5f) * uw.w, (e[i + 1] / FaceH - 0.5f) * uw.h, e[i + 2] * k, e[i + 2] * k);
                x.rectTransform.localEulerAngles = new Vector3(0f, 0f, i == 0 ? -6f : 8f);
            }
        }
    }
}
