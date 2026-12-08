using System.Collections.Generic;
using Deck.Authority;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Les coups du Paradis : quand un ange frappe un héros, un coup dessiné à l'encre (Resources/Strikes/coup_&lt;nom&gt;, 4 × 4 images
    /// de 640 × 800, 12 images/s, impact à l'image 5) s'abat sur la carte du héros. Élan de l'ange, arrêt sur image, secousse,
    /// éclair, carte écrasée qui recule, poussière ; fissures bleues si l'Armure a tout pris ; cascade pour une attaque sur toute la table.
    /// Repères : Docs/maquette-vfx/README.md, « Les coups du Paradis ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float StrikeFps = 12f, StrikeElan = 0.35f;
        private const int StrikeImpact = 5, StrikeFrames = 16, StrikeCols = 4, StrikeRows = 4;
        private static readonly Dictionary<string, Texture2D> StrikeSheets = new Dictionary<string, Texture2D>();

        private float _dimFrom = -10f, _dimTo = -10f, _strikesUntil = -10f;
        private bool _strikeFast;

        /// <summary>Une suite de coups d'un même ange dans un même lot d'événements.</summary>
        private sealed class StrikeSeq
        {
            public int src = -1;
            public float start;
            public bool all;
            public string name;
            public readonly List<int> targets = new List<int>();
            public readonly Dictionary<int, int> reps = new Dictionary<int, int>();
            public float lastHit;
        }

        private static Texture2D StrikeSheet(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (!StrikeSheets.TryGetValue(name, out Texture2D t)) { t = Resources.Load<Texture2D>("Strikes/coup_" + name); StrikeSheets[name] = t; }
            return t;
        }

        private Deck.Rules.Flow.FoeV FoeView(int id)
        {
            if (_v == null || !_v.hasFlow || _v.flow == null || _v.flow.combat == null) return null;
            foreach (var f in _v.flow.combat.foes) if (f.id == id) return f;
            return null;
        }

        /// <summary>Commence une suite de coups : qui frappe, sur qui, une fois ou sur toute la table.</summary>
        private StrikeSeq BeginStrikes(IReadOnlyList<EventLine> lines, int i, float start)
        {
            EventLine first = lines[i];
            var s = new StrikeSeq { src = first.sourceId, start = start };
            var counts = new Dictionary<int, int>();
            for (int j = i; j < lines.Count; j++)
            {
                EventLine l = lines[j];
                if (l.kind == "CardPlayed" || l.kind == "MonsterTurn" || l.kind == "RoundStarted") break;
                if (l.kind != "Damaged" || l.vfx != "coup_ange") continue;
                if (l.sourceId != s.src) break;
                if (!counts.ContainsKey(l.targetId)) { counts[l.targetId] = 0; s.targets.Add(l.targetId); }
                counts[l.targetId]++;
            }
            s.all = s.targets.Count >= 2;
            Deck.Rules.Flow.FoeV foe = FoeView(s.src);
            s.name = foe == null ? "" : s.all && !string.IsNullOrEmpty(foe.strikeAll) ? foe.strikeAll : foe.strike;
            if (StrikeSheet(s.name) == null) s.name = StrikeSheet("main") != null ? "main" : ""; // coup pas encore dessiné : la grande main
            return s;
        }

        /// <summary>Place un coup de la suite et rend l'heure de son impact (heure d'écran).</summary>
        private float ScheduleStrike(StrikeSeq s, EventLine l)
        {
            int rep = s.reps.TryGetValue(l.targetId, out int r) ? r : 0;
            s.reps[l.targetId] = rep + 1;
            int k = s.all ? Mathf.Max(0, s.targets.IndexOf(l.targetId)) : 0;
            // Le premier coup à vitesse normale, les suivants deux fois plus vite.
            float first = (StrikeImpact / StrikeFps) + 0.35f;
            float later = first * 0.5f;
            float t0 = s.start + StrikeElan + (rep == 0 ? 0f : first + (rep - 1) * later) + k * 0.08f;
            float speed = rep == 0 ? 1f : 2f;
            float hit = t0 + StrikeImpact / StrikeFps / speed;
            int target = l.targetId, amount = l.amount;
            string name = s.name;
            if (!string.IsNullOrEmpty(name)) SpawnStrike(name, target, t0, speed);
            At(hit, () => StrikeImpactAt(target, amount, name));
            s.lastHit = Mathf.Max(s.lastHit, hit);
            _strikesUntil = Mathf.Max(_strikesUntil, hit + 0.6f);
            return hit;
        }

        /// <summary>L'élan : la scène s'assombrit de 20 %, l'ange avance vers la table et joue son action.</summary>
        private void StrikeElanAt(StrikeSeq s)
        {
            int src = s.src;
            float from = s.start;
            At(from, () => { StartAttack(src, Now); Act(src, 0); Sfx.Play("ange_elan", 0.6f); });
            _dimFrom = Mathf.Min(_dimFrom < Now - 5f ? from : _dimFrom, from);
            _dimTo = Mathf.Max(_dimTo, from + 1.6f);
        }

        /// <summary>La planche du coup, ancrée sur la carte du héros (boîte x 195..445, y 275..665 de l'image).</summary>
        private void SpawnStrike(string name, int targetId, float t0, float speed)
        {
            Texture2D sheet = StrikeSheet(name);
            if (sheet == null || !_unitsById.TryGetValue(targetId, out UnitW uw)) return;
            RectTransform rt = UiKit.Rect("Coup " + name, _fx);
            var ri = rt.gameObject.AddComponent<RawImage>();
            ri.texture = sheet; ri.raycastTarget = false;
            ri.uvRect = new Rect(0, 0, 0, 0);
            float k = uw.w / 250f;
            Place(rt, uw.center.x, uw.center.y - 70f * k, 640f * k, 800f * k);
            float life = StrikeFrames / StrikeFps / speed + 0.05f;
            var fx = new Fx { rt = rt, t0 = t0, life = life };
            fx.tick = (f, t) =>
            {
                if (t < 0f) { ri.enabled = false; return; }
                ri.enabled = true;
                int fr = Mathf.Clamp(Mathf.FloorToInt(t * StrikeFps * speed), 0, StrikeFrames - 1);
                int col = fr % StrikeCols, row = fr / StrikeCols;
                ri.uvRect = new Rect(col / (float)StrikeCols, 1f - (row + 1) / (float)StrikeRows, 1f / StrikeCols, 1f / StrikeRows);
                if (_unitsById.TryGetValue(targetId, out UnitW u) && u.root != null)
                    Place(rt, u.center.x, u.center.y - 70f * k, 640f * k, 800f * k);
            };
            _fxList.Add(fx);
        }

        /// <summary>L'impact : arrêt sur image, secousse selon les dégâts, éclair, carte écrasée qui recule, poussière ; fissures si l'Armure a tout pris.</summary>
        private void StrikeImpactAt(int targetId, int amount, string name)
        {
            if (!_unitsById.TryGetValue(targetId, out UnitW uw)) return;
            if (Application.isPlaying)
            {
                Juice.HitStop(0.09f);
                Juice.Shake(name == "poing" ? 28f : amount <= 0 ? 4f : amount < 10 ? 6f : amount <= 20 ? 12f : 18f, name == "poing" ? 0.55f : 0.3f);
                if (name == "poing") Juice.HitStop(0.12f);
                Juice.Flash(UiKit.Cream, 0.45f, 1f / 12f);
            }
            if (amount > 0)
            {
                uw.squashStart = Now;
                uw.recoilAmp = 14f;
                if (name == "corde") uw.liftStart = Now;
                Dust(uw);
            }
            else Cracks(uw);
        }

        private void Dust(UnitW uw)
        {
            Vector2 feet = uw.center + new Vector2(0f, uw.h * 0.5f - 6f);
            for (int i = 0; i < 7; i++)
            {
                Image p = Img(_fx, "pastille_nombre", "Poussière");
                p.color = new Color(0.93f, 0.89f, 0.78f, 0.9f);
                float ang = Mathf.Lerp(200f, 340f, i / 6f) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float size = 18f + (i * 37 % 13);
                RectTransform rt = p.rectTransform;
                Place(rt, feet.x, feet.y, size, size);
                var fx = new Fx { rt = rt, t0 = Now, life = 0.55f };
                fx.tick = (f, t) =>
                {
                    float q = Step(t) / 0.55f;
                    Vector2 c = feet + new Vector2(dir.x * 70f * q, -Mathf.Abs(dir.y) * 34f * q);
                    Place(rt, c.x, c.y, size * (1f + q), size * (1f + q));
                    p.color = new Color(0.93f, 0.89f, 0.78f, 0.9f * (1f - q));
                };
                _fxList.Add(fx);
            }
        }

        /// <summary>L'Armure a tout pris : des fissures bleues sur le bouclier, pas de recul.</summary>
        private void Cracks(UnitW uw)
        {
            if (uw.blockRt == null) return;
            Vector2 at = uw.blockRt.anchoredPosition;
            for (int i = 0; i < 4; i++)
            {
                Image c = Img(uw.root, "__aucun", "Fissure");
                c.sprite = null;
                c.color = UiKit.Blue;
                RectTransform rt = c.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(22f + i * 5f, 3f);
                rt.anchoredPosition = at;
                rt.localEulerAngles = new Vector3(0, 0, 25f + i * 85f);
                var fx = new Fx { rt = rt, t0 = Now, life = 0.8f };
                fx.tick = (f, t) => { float q = Mathf.Clamp01(t / 0.8f); c.color = new Color(UiKit.Blue.r, UiKit.Blue.g, UiKit.Blue.b, 1f - q * q); };
                _fxList.Add(fx);
            }
        }

        /// <summary>À chaque image : le voile de l'élan, et l'accélération (clic ou Espace : × 3) pendant les coups.</summary>
        private void TickStrikes(float dt)
        {
            float now = Now;
            float a = now >= _dimFrom && now < _dimTo ? 0.2f * Mathf.Clamp01((now - _dimFrom) / 0.15f) * Mathf.Clamp01((_dimTo - now) / 0.25f) : 0f;
            Color vc = _focusVeil.color; vc.a = a; _focusVeil.color = vc;
            if (now > _strikesUntil) { _strikeFast = false; return; }
            if (!Application.isPlaying) return;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if ((mouse != null && mouse.leftButton.wasPressedThisFrame) || (kb != null && kb.spaceKey.wasPressedThisFrame)) { _strikeFast = true; DebugStrikeFastSeen = true; }
            if (_strikeFast) _timeShift += dt * 2f;
        }
    }
}
