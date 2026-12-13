using System.Collections.Generic;
using Deck.Authority;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Les coups des héros : quand une carte d'un héros touche un ange, le coup se dessine à l'encre sur la carte de l'ange
    /// (Resources/Hits/touche_&lt;nom&gt;, 4 × 3 images de 640 × 800, 15 images/s, impact à l'image 3). Le nom vient des règles
    /// (EventLine.hit). Impact : éclair d'une image, l'ange recule de 22 px et s'écrase (0,92 × 1,06), secousse 16 px (24 dès 15 dégâts),
    /// nombre × 1,5. Marque : la planche seule. Repères : Docs/maquette-vfx/README.md, « Les coups des héros ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float HitFps = 15f;
        private const int HitImpact = 3, HitFrames = 12, HitCols = 4, HitRows = 3;
        private static readonly Dictionary<string, Texture2D> HitSheets = new Dictionary<string, Texture2D>();

        /// <summary>Touches de la carte en cours : combien de fois chaque ange, dans quel ordre.</summary>
        private readonly Dictionary<int, int> _hitReps = new Dictionary<int, int>();
        private readonly List<int> _hitTargets = new List<int>();
        private float _hitBase = -10f;

        /// <summary>Pour le test : une planche de coup de héros a été posée, et l'instant de son dernier impact.</summary>
        public int DebugHeroHits, DebugHitsMirrored;
        public float DebugLastHeroHitAt = -10f;
        public string DebugLastHeroHit = "";
        /// <summary>Pour le test : le héros (unité) dont vient le dernier impact ; -1 pour une planche jouée à la main (DebugPlayHit).</summary>
        public int DebugLastHeroHitSrc = -1;

        public static Texture2D HitSheet(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (!HitSheets.TryGetValue(name, out Texture2D t)) { t = Resources.Load<Texture2D>("Hits/touche_" + name); HitSheets[name] = t; }
            return t;
        }

        /// <summary>Nouvelle carte jouée : on repart à zéro pour compter ses touches.</summary>
        private void ResetHeroHits(float baseHit)
        {
            _hitReps.Clear();
            _hitTargets.Clear();
            _hitBase = baseHit;
        }

        /// <summary>L'instant d'une touche : 0,18 s entre deux touches sur le même ange, 0,08 s d'un ange à l'autre.</summary>
        private float HeroHitTime(int target, float fallback)
        {
            if (_hitBase < -5f) _hitBase = fallback;
            int rep = _hitReps.TryGetValue(target, out int r) ? r : 0;
            _hitReps[target] = rep + 1;
            if (!_hitTargets.Contains(target)) _hitTargets.Add(target);
            int k = _hitTargets.IndexOf(target);
            return Mathf.Max(Now, _hitBase) + rep * 0.18f + k * 0.08f;
        }

        /// <summary>Planche + impact d'un coup de héros sur un ange ; rend l'heure de l'impact.</summary>
        private float ScheduleHeroHit(EventLine l, float fallback, bool presage)
        {
            float hit = HeroHitTime(l.targetId, fallback);
            string name = l.hit;
            int target = l.targetId, amount = l.amount, src = l.sourceId;
            SpawnHit(name, target, hit - HitImpact / HitFps);
            At(hit, () => { DebugLastHeroHitSrc = src; HeroHitImpactAt(target, amount, name, presage); });
            return hit;
        }

        /// <summary>La planche, ancrée sur la carte de l'ange (boîte x 195..445, y 275..665 de l'image, comme les coups du Paradis).</summary>
        private void SpawnHit(string name, int targetId, float t0)
        {
            Texture2D sheet = HitSheet(name);
            if (sheet == null || !_unitsById.TryGetValue(targetId, out UnitW uw)) return;
            RectTransform rt = UiKit.Rect("Touche " + name, _fx);
            var ri = rt.gameObject.AddComponent<RawImage>();
            ri.texture = sheet; ri.raycastTarget = false;
            ri.uvRect = new Rect(0, 0, 0, 0);
            ri.enabled = false;
            float k = uw.w / 250f;
            Place(rt, uw.shownCenter.x, uw.center.y - 70f * k, 640f * k, 800f * k);
            // Les planches sont dessinées pour un coup venu de la gauche (les héros frappent les anges, à droite). En duel, une carte de
            // la moitié gauche (un héros chez la table, une ombre chez le révélé) est frappée depuis la droite : la planche se retourne.
            if (!uw.right) { rt.localScale = new Vector3(-1f, 1f, 1f); DebugHitsMirrored++; }
            var fx = new Fx { rt = rt, t0 = t0, life = HitFrames / HitFps + 0.05f };
            fx.tick = (f, t) =>
            {
                if (t < 0f) { ri.enabled = false; return; }
                ri.enabled = true;
                int fr = Mathf.Clamp(Mathf.FloorToInt(t * HitFps), 0, HitFrames - 1);
                int col = fr % HitCols, row = fr / HitCols;
                ri.uvRect = new Rect(col / (float)HitCols, 1f - (row + 1) / (float)HitRows, 1f / HitCols, 1f / HitRows);
                if (_unitsById.TryGetValue(targetId, out UnitW u) && u.root != null)
                    Place(rt, u.center.x, u.center.y - 70f * k, 640f * k, 800f * k);
            };
            _fxList.Add(fx);
            DebugHeroHits++;
        }

        /// <summary>L'impact : éclair d'une image, recul de 22 px et écrasement en 4 images, secousse selon les dégâts.</summary>
        private void HeroHitImpactAt(int targetId, int amount, string name, bool presage)
        {
            DebugLastHeroHitAt = Now;
            DebugLastHeroHit = name;
            if (presage || !_unitsById.TryGetValue(targetId, out UnitW uw)) return;
            if (Application.isPlaying)
            {
                Juice.Flash(UiKit.Cream, 0.4f, 1f / 15f);
                Juice.Shake(amount >= 15 ? 24f : 16f, 0.28f);
            }
            uw.recoilStart = Now;
            uw.recoilAmp = 22f;
            uw.recoilLife = 4f / 15f;
            uw.squashStart = Now;
            uw.squashX = -0.08f; uw.squashY = 0.06f; uw.squashLife = 4f / 15f;
        }
    }
}
