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
    /// Les coups du révélé (demande de Loïc du 18 décembre : « chaque héros en mode révélé [doit avoir] des animations de combat plus
    /// spectaculaires et propres à chaque héros ») : quand la carte démoniaque frappe, la première touche de sa carte sur chaque cible
    /// prend un coup à lui (Resources/Hits/touche_revele_&lt;nom&gt;, 5 × 4 images de 640 × 800, impact à l'image 6 ; choix :
    /// FlowContent.RevealedHitOf). Impact plus lourd, répliques aux images où la planche frappe encore, jamais d'éclair plein écran.
    /// Repères : README, « Les coups du révélé ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float HitFps = 15f;
        private const int HitImpact = 3, HitFrames = 12, HitCols = 4, HitRows = 3;
        private static readonly Dictionary<string, Texture2D> HitSheets = new Dictionary<string, Texture2D>();

        // ------------------------------------------------------------------ les coups du révélé
        private const string RevPrefix = "revele_";
        private const int RevImpact = 6, RevFrames = 20, RevCols = 5, RevRows = 4;
        private static bool IsRevealedHit(string name) => name != null && name.StartsWith(RevPrefix);
        private static int HitImpactOf(string name) => IsRevealedHit(name) ? RevImpact : HitImpact;
        private static int HitFramesOf(string name) => IsRevealedHit(name) ? RevFrames : HitFrames;
        /// <summary>Ce qui reste de la planche après l'impact du dernier coup posé (le moment d'un adversaire en duel dure jusque-là).</summary>
        private float _lastHitTail = (HitFrames - HitImpact) / HitFps;

        /// <summary>Les images où la planche frappe encore après l'impact (la queue claque trois fois, Cerbère mord trois fois…) : une réplique chacune.</summary>
        private static readonly Dictionary<string, int[]> RevEchoes = new Dictionary<string, int[]>
        {
            { "rat_queue", new[] { 8, 10 } }, { "rat_eclipse", new[] { 7, 8 } }, { "crapaud_fleau", new[] { 8 } }, { "hibou_serres", new[] { 10 } },
            { "serpent_etreinte", new[] { 8, 10 } }, { "chien_cerbere", new[] { 8, 10 } }
        };

        /// <summary>Pour le test : les planches du révélé posées, la dernière, et ses répliques jouées.</summary>
        public int DebugRevealedHits, DebugRevealedEchoes;
        public string DebugLastRevealedHit = "";

        /// <summary>
        /// Le coup démoniaque à dessiner pour cette ligne, ou "" : il faut que le coup vienne de la carte démoniaque du révélé
        /// (son corps chez la table, sa carte de héros chez lui) et que les règles lui donnent un coup à lui (FlowContent.RevealedHitOf).
        /// </summary>
        private string RevealedHitFor(EventLine l)
        {
            if (_demonClass.Length == 0 || l == null || !_unitsById.TryGetValue(l.sourceId, out UnitW striker) || !striker.key.Contains(":demon:")) return "";
            string r = Deck.Rules.Flow.FlowContent.RevealedHitOf(_demonClass, l.hit, l.amount, l.vfx);
            return r.Length > 0 && HitSheet(RevPrefix + r) != null ? RevPrefix + r : "";
        }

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
            // le coup du révélé : la première touche de sa carte sur cette cible ; les suivantes gardent le petit coup de la carte
            bool first = !_hitReps.ContainsKey(l.targetId);
            float hit = HeroHitTime(l.targetId, fallback);
            string name = l.hit, rev = presage || !first ? "" : RevealedHitFor(l);
            if (rev.Length > 0)
            {
                name = rev;
                // son élan est long (6 images) et doit se voir en entier : le coup, et ceux qui le suivent, l'attendent (depuis le 23 décembre,
                // une carte de héros touche 0,2 s après le clic ; les coups du révélé gardent leur mise en scène)
                float full = Now + RevImpact / HitFps;
                if (hit < full) { _hitBase = Mathf.Max(Now, _hitBase) + full - hit; hit = full; }
            }
            _lastHitTail = (HitFramesOf(name) - HitImpactOf(name)) / HitFps;
            int target = l.targetId, amount = l.amount, src = l.sourceId;
            SpawnHit(name, target, hit - HitImpactOf(name) / HitFps);
            At(hit, () => { DebugLastHeroHitSrc = src; HeroHitImpactAt(target, amount, name, presage); });
            return hit;
        }

        /// <summary>La planche, ancrée sur la carte de l'ange (boîte x 195..445, y 275..665 de l'image, comme les coups du Paradis).</summary>
        private void SpawnHit(string name, int targetId, float t0)
        {
            Texture2D sheet = HitSheet(name);
            if (sheet == null || !_unitsById.TryGetValue(targetId, out UnitW uw)) return;
            RectTransform rt = UiKit.Rect("Touche " + name, _fx);
            var ri = rt.gameObject.AddComponent<StrikeCell>();
            ri.texture = sheet; ri.raycastTarget = false;
            ri.enabled = false;
            float k = uw.w / 250f;
            Place(rt, uw.shownCenter.x, uw.center.y - 70f * k, 640f * k, 800f * k);
            // Les planches sont dessinées pour un coup venu de la gauche (les héros frappent les anges, à droite). En duel, une carte de
            // la moitié gauche (un héros chez la table, une ombre chez le révélé) est frappée depuis la droite : la planche se retourne.
            if (!uw.right) { rt.localScale = new Vector3(-1f, 1f, 1f); DebugHitsMirrored++; }
            bool rev = IsRevealedHit(name);
            if (!rev) ri.soft = StrikeCell.FromLeft;   // les planches du révélé ont déjà leurs bords fondus
            int frames = HitFramesOf(name), cols = rev ? RevCols : HitCols, rows = rev ? RevRows : HitRows;
            if (rev) { DebugRevealedHits++; DebugLastRevealedHit = name.Substring(RevPrefix.Length); }
            var fx = new Fx { rt = rt, t0 = t0, life = frames / HitFps + 0.05f };
            fx.tick = (f, t) =>
            {
                if (t < 0f) { ri.enabled = false; return; }
                ri.enabled = true;
                int fr = Mathf.Clamp(Mathf.FloorToInt(t * HitFps), 0, frames - 1);
                int col = fr % cols, row = fr / cols;
                ri.uvRect = new Rect(col / (float)cols, 1f - (row + 1) / (float)rows, 1f / cols, 1f / rows);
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
            if (name == "chaise") Sfx.Play("mini_chaine_chaise", 0.8f);   // du bois, pas une lame
            if (presage || !_unitsById.TryGetValue(targetId, out UnitW uw)) return;
            if (IsRevealedHit(name))
            {
                // le coup du révélé : plus lourd (recul 34 px, secousse 26 ou 34 px), et jamais d'éclair plein écran (Loïc les a fait retirer)
                if (Application.isPlaying) { Juice.Shake(amount >= 15 ? 34f : 26f, 0.4f); ImageFx.Punch(uw.center, 1f); }
                uw.recoilStart = Now; uw.recoilAmp = 34f; uw.recoilLife = 6f / 15f;
                uw.squashStart = Now; uw.squashX = -0.12f; uw.squashY = 0.09f; uw.squashLife = 6f / 15f;
                if (RevEchoes.TryGetValue(name.Substring(RevPrefix.Length), out int[] echoes))
                    foreach (int e in echoes) At(Now + (e - RevImpact) / HitFps, () => RevealedEcho(targetId));
                return;
            }
            if (Application.isPlaying)
            {
                Juice.Flash(UiKit.Cream, 0.4f, 1f / 15f);
                Juice.Shake(amount >= 15 ? 24f : 16f, 0.28f);
                if (amount >= 10) ImageFx.Punch(uw.center, Mathf.Clamp01(amount / 25f));
            }
            uw.recoilStart = Now;
            uw.recoilAmp = 22f;
            uw.recoilLife = 4f / 15f;
            uw.squashStart = Now;
            uw.squashX = -0.08f; uw.squashY = 0.06f; uw.squashLife = 4f / 15f;
        }

        /// <summary>Une réplique : la planche du révélé frappe encore (deuxième claquement, deuxième morsure) ; petit recul, petite secousse.</summary>
        private void RevealedEcho(int targetId)
        {
            DebugRevealedEchoes++;
            if (!_unitsById.TryGetValue(targetId, out UnitW uw) || uw.root == null) return;
            if (Application.isPlaying) Juice.Shake(12f, 0.2f);
            uw.recoilStart = Now; uw.recoilAmp = 14f; uw.recoilLife = 3f / 15f;
            uw.squashStart = Now; uw.squashX = -0.05f; uw.squashY = 0.04f; uw.squashLife = 3f / 15f;
        }

        /// <summary>
        /// Tests (captures) : joue un coup du révélé (« rat_queue », « chien_cerbere »…) sur la première carte de héros à l'écran, ou sur un
        /// ennemi s'il n'y a pas de héros en face ; rend l'heure d'impact, -1 si la planche manque.
        /// </summary>
        public float DebugPlayRevealedHit(string name, int amount)
        {
            string full = RevPrefix + name;
            if (HitSheet(full) == null) return -1f;
            UnitW pick = null;
            foreach (UnitW uw in _unitsById.Values) { if (uw.root == null || uw.creature) continue; if (uw.hero && !uw.key.Contains(":demon:")) { pick = uw; break; } if (pick == null && uw.monster && !uw.key.Contains(":demon:")) pick = uw; }
            if (pick == null) return -1f;
            float hit = Now + RevImpact / HitFps + 0.05f;
            int target = pick.id;
            SpawnHit(full, target, hit - RevImpact / HitFps);
            At(hit, () => { DebugLastHeroHitSrc = -1; HeroHitImpactAt(target, amount, full, false); });
            Pop(target, "-" + amount, UiKit.Red, null, hit, true, amount, true);
            return hit;
        }
    }
}
