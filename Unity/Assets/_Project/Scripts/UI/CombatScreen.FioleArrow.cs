using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// La flèche des fioles (Loïc, 23 décembre : « quand on clique sur l'objet, un petit truc avec une flèche qui va jusqu'à la personne
    /// qu'on cible ; là, on a l'impression que ça marche pas »). Avant, un clic sur une fiole à cible n'écrivait qu'une consigne en bas.
    ///  - Dès l'appui, le flacon grossit et brille, les autres pâlissent, et la flèche des cartes (points et pointe rouges) en sort.
    ///    Tant que la souris reste sur le flacon, la flèche s'étire vers ceux qu'on peut viser ; ensuite elle suit la souris.
    ///  - Les cibles permises brillent, comme pour une carte. Sur l'une d'elles, la flèche s'y accroche et la consigne dit qui va boire
    ///    (« Le Hibou boit « L'Eau Bénite » ») ou qui la reçoit. La ligne d'un allié en haut à gauche compte aussi.
    ///  - Deux gestes : cliquer la fiole puis la cible, ou garder appuyé et lâcher sur la cible. Recliquer la fiole, clic droit ou Échap :
    ///    on la repose. Une cible impossible : la flèche dit non et la consigne dit pourquoi.
    /// Une fiole sans cible (aim 0) agit toujours tout de suite au clic.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>En deçà (px de scène), l'appui est un clic ; au-delà, la fiole a été tirée jusqu'à la cible.</summary>
        private const float FioleDragMin = 40f;
        /// <summary>La souris est encore sur le flacon : la flèche montre d'elle-même où aller.</summary>
        private const float FioleNear = 96f;

        private string _fioleAimId = "", _fioleAskText = "";
        private bool _fioleHeld;          // le bouton n'est pas encore relâché depuis l'appui sur le flacon
        private Vector2 _fiolePressAt, _fioleTip;
        private float _fioleAimAt = -10f, _fioleNoAt = -10f;
        private int _fioleSaid = -1;      // la cible que la consigne nomme en ce moment (-1 : la question, -2 : un refus)
        private readonly HashSet<int> _fioleTargets = new HashSet<int>();
        private int _fioleTargetsFrame = -1;
        private readonly List<(int player, Rect rect)> _otherRows = new List<(int, Rect)>();

        /// <summary>Appui sur un flacon suspendu : la visée commence tout de suite ; sur celui qu'on vise déjà, on le repose.</summary>
        private void PressFiole(HangW h)
        {
            if (h == null || h.fv == null || !h.usable || h.fv.aim == 0 || InputBlocked || _popupOpen) return;
            if (_fioleAim == h.fv.slot) { CancelFiole(); return; }
            ClickFiole(h.fv);
            _fioleHeld = true;
            _fiolePressAt = MouseMock();
        }

        /// <summary>La visée d'une fiole commence (ClickFiole) : la flèche naît sur le flacon.</summary>
        private void StartFioleArrow(F.FioleV f, string ask)
        {
            CancelAim();
            if (_pickCard != null) { _pickCard = null; ShowPickPrompt(false); }
            _hover = null;
            _fioleAimId = f.id;
            _fioleAskText = ask;
            _fioleHeld = false;
            _fioleAimAt = Now;
            _fioleNoAt = -10f;
            _fioleSaid = -1;
            _fioleTargetsFrame = -1;
            HangW h = AimedHang();
            _fioleTip = h != null ? HangCenter(h) : new Vector2(PocketX(f.slot, 3), 130f);
            Sfx.Play("viser", 0.7f);
        }

        private void StopFioleArrow()
        {
            _fioleHeld = false;
            _fioleSaid = -1;
            _aimHover = -1;
        }

        private HangW AimedHang() => _fioleAim < 0 ? null : _hangs.FirstOrDefault(q => q.slot == _fioleAim);

        /// <summary>Qui peut recevoir la fiole visée : les mêmes règles que ArcanaCombat.CanUseFiole.</summary>
        private HashSet<int> FioleTargets()
        {
            if (_fioleTargetsFrame == Time.frameCount) return _fioleTargets;
            _fioleTargetsFrame = Time.frameCount;
            _fioleTargets.Clear();
            F.CombatV c = _v?.flow?.combat;
            if (c == null || _fioleAim < 0) return _fioleTargets;
            if (_fioleAimKind == 1)
            {
                foreach (F.FoeV q in c.foes) if (q.alive) _fioleTargets.Add(q.id);
                return _fioleTargets;
            }
            F.HeroV me = MyHeroV();
            bool revives = FioleCatalog.TryGetValue(_fioleAimId, out Deck.Rules.Arcana.Fiole def) && def.Effects.Any(e => e.Op == Deck.Rules.Arcana.Op.Revive);
            foreach (F.HeroV h in c.heroes)
                if ((h.alive || revives) && !h.cell && !(h.sealedOff && (me == null || h.id != me.id))) _fioleTargets.Add(h.id);
            return _fioleTargets;
        }

        /// <summary>La cible sous la souris : sa carte, ou la ligne d'un allié en haut à gauche.</summary>
        private int HitFioleTarget(Vector2 m, out Vector2 grip)
        {
            ICollection<int> valid = FioleTargets();
            int id = HitUnit(m, valid);
            if (id >= 0)
            {
                UnitW u = _unitsById[id];
                grip = u.center + new Vector2(0f, -u.h * 0.1f);
                return id;
            }
            foreach (var row in _otherRows)
            {
                if (!row.rect.Contains(m)) continue;
                foreach (UnitW u in _unitsById.Values)
                    if (u.player == row.player && valid.Contains(u.id)) { grip = new Vector2(66f, row.rect.center.y); return u.id; }
            }
            grip = m;
            return -1;
        }

        /// <summary>Le choix de la cible d'une fiole : un clic sur la cible, ou le bouton relâché dessus après avoir tiré la fiole.</summary>
        private void HandleFioleAim(bool down, bool held, bool cancel, bool sim, Vector2 m)
        {
            if (cancel) { CancelFiole(); return; }
            int target = HitFioleTarget(m, out _);
            _aimHover = target;
            if (target >= 0) GameCursor.Aim();
            else if (_fioleHeld) GameCursor.Hold();
            bool overFlask = _hangs.Any(q => q.over);
            if (_fioleHeld && !held && !sim)
            {
                _fioleHeld = false;
                bool dragged = (m - _fiolePressAt).magnitude > FioleDragMin;
                if (!dragged || overFlask) return;   // un simple clic : la flèche reste, on cliquera la cible
                if (target >= 0) UseAimedFiole(target);
                else if (!RefuseFiole(m)) CancelFiole();
                return;
            }
            if (!down || Time.frameCount == _fioleAimFrame || overFlask) return;
            if (target >= 0) UseAimedFiole(target);
            else RefuseFiole(m);
        }

        private void UseAimedFiole(int target)
        {
            int slot = _fioleAim;
            CancelFiole();
            PlayFlow(FK.UseFiole, slot, target);
        }

        /// <summary>Clic sur quelqu'un qui ne peut pas la recevoir : la flèche secoue la tête et la consigne dit pourquoi. Faux s'il n'y a personne.</summary>
        private bool RefuseFiole(Vector2 m)
        {
            foreach (UnitW u in _unitsById.Values)
            {
                if (u.root == null || !(u.hero || u.monster)) continue;
                if (Mathf.Abs(m.x - u.center.x) > u.w * 0.5f || Mathf.Abs(m.y - u.center.y) > u.h * 0.5f) continue;
                _fioleNoAt = Now;
                _fioleSaid = -2; // la question reviendra d'elle-même
                F.HeroV h = _v?.flow?.combat?.heroes.FirstOrDefault(q => q.id == u.id);
                ShowFiolePrompt(_fioleAimKind == 1 ? (h != null ? "Elle se lance sur un ennemi, pas sur un héros" : "Trop tard pour celui-là")
                    : h == null ? "Elle se boit : vise un héros" : h.name + " ne peut pas la boire en ce moment");
                Sfx.Play("carte_refusee", 0.6f);
                return true;
            }
            return false;
        }

        /// <summary>La consigne du bas nomme celui que la flèche tient ; sinon elle repose la question.</summary>
        private void SayFioleTarget(int target)
        {
            if (target == _fioleSaid) return;
            _fioleSaid = target;
            F.CombatV c = _v?.flow?.combat;
            string flask = AimedHang()?.fv?.name ?? "";
            if (target < 0 || c == null) { ShowFiolePrompt(_fioleAskText); return; }
            F.HeroV h = _fioleAimKind == 2 ? c.heroes.FirstOrDefault(q => q.id == target) : null;
            F.FoeV foe = h == null ? c.foes.FirstOrDefault(q => q.id == target) : null;
            if (h != null) ShowFiolePrompt(h.id == MyHeroV()?.id ? "Tu bois « " + flask + " »" : h.name + " boit « " + flask + " »");
            else if (foe != null) ShowFiolePrompt("Lance « " + flask + " » sur " + LowerArticle(foe.name));
        }

        /// <summary>« L'Affamé » s'écrit « l'Affamé » au milieu d'une phrase.</summary>
        private static string LowerArticle(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            foreach (string a in new[] { "Le ", "La ", "Les ", "L'", "L’" })
                if (name.StartsWith(a, StringComparison.Ordinal)) return "l" + name.Substring(1);
            return name;
        }

        /// <summary>Tant que la souris n'a pas quitté le flacon : la flèche s'étire vers moi (à boire) ou vers l'ange le plus proche (à lancer).</summary>
        private Vector2 FioleHintPoint(Vector2 from, float now)
        {
            UnitW best = null;
            foreach (int id in FioleTargets())
            {
                if (!_unitsById.TryGetValue(id, out UnitW u)) continue;
                if (_fioleAimKind == 2 && u.mine) { best = u; break; }
                if (best == null || (u.center - from).sqrMagnitude < (best.center - from).sqrMagnitude) best = u;
            }
            if (best == null) return from + new Vector2(-160f, 120f);
            Vector2 d = best.center - from;
            float reach = Mathf.Min(d.magnitude * 0.6f, 380f) + 26f * Mathf.Sin(now * 5f);
            return from + d.normalized * reach;
        }

        /// <summary>À chaque image de visée : la flèche, du flacon à la souris ou à la cible qu'elle tient.</summary>
        private void DrawFioleArrow(float now)
        {
            HangW h = AimedHang();
            // la fiole n'est plus là, ou mon tour est fini : plus rien à viser
            if (Application.isPlaying && (h == null || !h.usable || h.id != _fioleAimId)) { CancelFiole(); HideAimArrow(); return; }
            Vector2 m = MouseMock();
            Vector2 from = h != null ? HangCenter(h) : new Vector2(PocketX(_fioleAim, 3), 130f);
            int target = HitFioleTarget(m, out Vector2 want);
            _aimHover = target;
            if (target >= 0 || now - _fioleNoAt > 1.6f) SayFioleTarget(target);
            if (target < 0 && ((m - from).magnitude < FioleNear || m.x < 0f)) want = FioleHintPoint(from, now);
            float dt = Application.isPlaying ? Mathf.Min(Time.unscaledDeltaTime, 0.1f) : 1f;
            _fioleTip = Vector2.Lerp(_fioleTip, want, Application.isPlaying ? 1f - Mathf.Exp(-26f * dt) : 1f);
            Vector2 e = _fioleTip;
            float no = now - _fioleNoAt;
            if (no >= 0f && no < 0.45f) e.x += Mathf.Sin(no * 42f) * 16f * (1f - no / 0.45f);
            // elle quitte le flacon de côté, passe au-dessus des bulles des anges et retombe sur sa cible
            Vector2 c = new Vector2(Mathf.Lerp(from.x, e.x, 0.5f), Mathf.Min(from.y, e.y) + 6f);
            Vector2 dir = c - from;
            if (dir.magnitude < 60f) dir = e - from;
            Vector2 s = from + dir.normalized * Mathf.Min(52f, (e - from).magnitude * 0.5f);
            float len = (c - s).magnitude + (e - c).magnitude;
            DrawAimArrow(s, c, e, Mathf.Clamp(Mathf.RoundToInt(len / 52f), 3, AimDotMax), now);
            DebugFioleArrowTip = e;
        }

        /// <summary>Taille du flacon visé : un petit bond quand on le prend, puis il reste gros.</summary>
        private float AimedFlaskScale(float now)
        {
            float q = (now - _fioleAimAt) / 0.28f;
            return Mathf.LerpUnclamped(1f, 1.24f, EaseOutBack(q));
        }

        /// <summary>Pour les essais : la flèche d'une fiole est à l'écran, où est sa pointe, et qui elle tient.</summary>
        public bool DebugFioleArrow => _fioleAim >= 0 && _aimHead != null && _aimHead.gameObject.activeInHierarchy;
        public Vector2 DebugFioleArrowTip = new Vector2(-1f, -1f);
        public int DebugFioleArrowTarget => _fioleAim >= 0 ? _aimHover : -1;
        public string DebugFiolePromptNow => _fiolePrompt != null && _fiolePrompt.gameObject.activeSelf ? _fiolePrompt.text : "";
    }

    /// <summary>L'appui (et non le clic) sur un flacon suspendu : la visée commence sans attendre qu'on relâche.</summary>
    public sealed class FiolePress : MonoBehaviour, IPointerDownHandler
    {
        public Action press;
        public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) press?.Invoke(); }
    }
}
