using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // Les petites réactions des cartes (20 décembre, polir : les bêta-testeurs trouvent le jeu « parfois un peu trop austère »).
    // Les signes de la bande dessinée, à la plume des cartes (Resources/Ui/emo_*, Docs/maquette-vfx/emanata.js), à 12 images/s :
    //  - un héros qui prend un gros coup (au moins 10 et 15 % de sa vie, ou qui tombe sous 30 %) : cri hérissé « ! » et gouttes de sueur ;
    //  - un héros qui encaisse un coup à 0 (tout paré) : trois étincelles, « même pas mal » ;
    //  - un ange qui prend 20 ou plus d'un coup : spirale d'étourdi au-dessus de sa tête ;
    //  - mon héros sous 25 % de vie : une goutte de sueur perle de temps en temps ; un ange qu'on vise avec une carte aussi ;
    //  - mon tour qui traîne (18 s sans toucher la souris ni le clavier) : des « Z » montent de ma carte.
    // Rien ne change dans les règles ; coupé pendant les essais « -deck- » (captures inchangées) sauf avec EmanataForce (« -deck-reactions »).
    public partial class CombatScreen
    {
        public static bool EmanataForce;
        /// <summary>Pour l'essai : nombre de réactions posées, et la dernière (« cri », « eclat », « spirale », « goutte », « z »).</summary>
        public static int DebugEmotes;
        public static string DebugLastEmote = "";
        private readonly Dictionary<int, float> _emoteAt = new Dictionary<int, float>();
        private float _idleSince = -1f, _nextZ, _nextSweat;
        private Vector2 _idleMouse;
        private static int _emoArg = -1;

        private bool EmanataOn
        {
            get
            {
                if (_emoArg < 0) _emoArg = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deck-reactions") >= 0 ? 1 : 0;
                return Application.isPlaying && (EmanataForce || _emoArg == 1 || !TestArgs) && !OverScreen && !_colOpen && _stepLayer == null;
            }
        }

        /// <summary>À l'impact d'un coup (Pop) : la cible réagit si le coup le mérite.</summary>
        private void HitEmote(UnitW uw, int amount)
        {
            if (uw == null || uw.root == null || uw.dead || !EmanataOn || _fx == null) return;
            if (_emoteAt.TryGetValue(uw.id, out float last) && Now - last < 0.8f) return;
            if (uw.hero)
            {
                float left = uw.shownHp >= 0 ? uw.shownHp / (float)Mathf.Max(1, uw.maxHp) : 1f;
                if (amount <= 0) Sparkles(uw);
                else if ((amount >= 10 && amount >= uw.maxHp * 0.15f) || (left < 0.3f && left > 0f)) Shout(uw);
                else return;
            }
            else if (uw.monster && amount >= 20) Dizzy(uw);
            else return;
            _emoteAt[uw.id] = Now;
        }

        private Image EmoImg(string sprite, string name)
        {
            Image im = Img(_fx, sprite, name);
            if (im.sprite == null) { DestroyNow(im.gameObject); return null; }
            return im;
        }

        private void EmoCount(string kind) { DebugEmotes++; DebugLastEmote = kind; }

        // le coin haut d'une carte (y vers le bas), côté extérieur de la table
        private Vector2 EmoCorner(UnitW uw, float side) => uw.center + new Vector2(side * uw.w * 0.42f, -uw.h * 0.5f);

        private void Shout(UnitW uw)
        {
            float side = uw.right ? -1f : 1f;
            Vector2 c = EmoCorner(uw, side) + new Vector2(side * 6f, 4f);
            Image cri = EmoImg("emo_cri", "Cri");
            if (cri == null) return;
            EmoCount("cri");
            Place(cri.rectTransform, c.x, c.y, 92, 92);
            float[] pop = { 0.3f, 1.3f, 1f, 1.08f, 1f };
            float seed = Random.value * 10f;
            _fxList.Add(new Fx
            {
                rt = cri.rectTransform, t0 = Now, life = 0.95f,
                tick = (f, t) =>
                {
                    float st = Step(t); int fr = Mathf.FloorToInt(st * 12f);
                    float s = fr < pop.Length ? pop[fr] : 1f;
                    f.rt.localScale = new Vector3(s, s, 1f);
                    f.rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(seed + fr * 1.7f) * 7f);
                    cri.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((st - 0.7f) / 0.25f));
                }
            });
            // trois gouttes qui sautent du haut de la carte et retombent
            for (int i = 0; i < 3; i++)
            {
                Image g = EmoImg("emo_goutte", "Goutte de sueur");
                if (g == null) return;
                float dir = (i - 1) * 0.55f + (uw.right ? 0.25f : -0.25f);
                Vector2 o = uw.center + new Vector2((i - 1) * uw.w * 0.22f, -uw.h * 0.47f);
                Place(g.rectTransform, o.x, o.y, 22, 31);
                float delay = i * 0.05f;
                _fxList.Add(new Fx
                {
                    rt = g.rectTransform, t0 = Now, life = 0.85f,
                    tick = (f, t) =>
                    {
                        float st = Mathf.Max(0f, Step(t) - delay);
                        float x = o.x + dir * 160f * st, y = o.y - 120f * st + 330f * st * st;
                        f.rt.anchoredPosition = new Vector2(x, -y);
                        f.rt.localEulerAngles = new Vector3(0f, 0f, -dir * 40f);
                        g.color = new Color(1f, 1f, 1f, t < delay ? 0f : 1f - Mathf.Clamp01((st - 0.5f) / 0.3f));
                    }
                });
            }
        }

        private void Sparkles(UnitW uw)
        {
            EmoCount("eclat");
            for (int i = 0; i < 3; i++)
            {
                Image e = EmoImg("emo_eclat", "Étincelle");
                if (e == null) return;
                Vector2 c = uw.center + new Vector2((i - 1) * uw.w * 0.36f, -uw.h * (0.38f + (i == 1 ? 0.14f : 0f)));
                float size = i == 1 ? 40f : 30f, delay = i * 0.08f;
                Place(e.rectTransform, c.x, c.y, size, size);
                e.rectTransform.localScale = Vector3.zero;
                _fxList.Add(new Fx
                {
                    rt = e.rectTransform, t0 = Now, life = 0.8f,
                    tick = (f, t) =>
                    {
                        float st = Step(t) - delay;
                        float s = st <= 0f ? 0f : st < 0.17f ? st / 0.17f * 1.2f : Mathf.Lerp(1.2f, 0f, (st - 0.17f) / 0.5f);
                        f.rt.localScale = new Vector3(Mathf.Max(0f, s), Mathf.Max(0f, s), 1f);
                        f.rt.localEulerAngles = new Vector3(0f, 0f, st * 90f);
                    }
                });
            }
        }

        private void Dizzy(UnitW uw)
        {
            Image sp = EmoImg("emo_spirale", "Spirale");
            if (sp == null) return;
            EmoCount("spirale");
            Vector2 c = uw.center + new Vector2(0f, -uw.h * 0.3f); // sur le haut de la carte, sous la bulle d'intention
            Place(sp.rectTransform, c.x, c.y, 70, 70);
            _fxList.Add(new Fx
            {
                rt = sp.rectTransform, t0 = Now, life = 1.3f,
                tick = (f, t) =>
                {
                    float st = Step(t);
                    float s = Mathf.Min(1f, st / 0.17f);
                    f.rt.localScale = new Vector3(s, s * 0.85f, 1f);
                    f.rt.localEulerAngles = new Vector3(0f, 0f, -st * 400f);
                    sp.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((st - 1f) / 0.3f));
                }
            });
        }

        private void SweatDrop(UnitW uw)
        {
            Image g = EmoImg("emo_goutte", "Goutte qui perle");
            if (g == null) return;
            EmoCount("goutte");
            float side = uw.right ? 1f : -1f;
            // revue PC 26 : trop petite (elle grossissait en 0,4 s) et cachée par l'étincelle du coin : plus grosse, tout de suite,
            // sur le bord de la carte à mi-hauteur de la tête
            Vector2 o = uw.center + new Vector2(side * uw.w * 0.47f, -uw.h * 0.26f);
            Place(g.rectTransform, o.x, o.y, 28, 39);
            _fxList.Add(new Fx
            {
                rt = g.rectTransform, t0 = Now, life = 1.6f,
                tick = (f, t) =>
                {
                    float st = Step(t);
                    float s = Mathf.Min(1f, 0.5f + st / 0.2f);
                    f.rt.localScale = new Vector3(s, s, 1f);
                    float slide = st < 0.5f ? 0f : (st - 0.5f) * (st - 0.5f) * 60f;
                    f.rt.anchoredPosition = new Vector2(o.x, -(o.y + slide));
                    g.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((st - 1.25f) / 0.35f));
                }
            });
        }

        private void Snore(UnitW uw, int n)
        {
            Image z = EmoImg("emo_z", "Z");
            if (z == null) return;
            EmoCount("z");
            float side = uw.right ? -1f : 1f;
            Vector2 o = EmoCorner(uw, side);
            float size = 26f + (n % 3) * 8f;
            Place(z.rectTransform, o.x, o.y, size, size);
            float seed = Random.value * 6f;
            _fxList.Add(new Fx
            {
                rt = z.rectTransform, t0 = Now, life = 2.4f,
                tick = (f, t) =>
                {
                    float st = Step(t);
                    float x = o.x + side * st * 34f + Mathf.Sin(seed + st * 3f) * 10f, y = o.y - st * 70f;
                    f.rt.anchoredPosition = new Vector2(x, -y);
                    float s = 0.6f + st * 0.25f;
                    f.rt.localScale = new Vector3(s, s, 1f);
                    f.rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(seed + st * 2f) * 12f);
                    z.color = new Color(1f, 1f, 1f, Mathf.Min(1f, st / 0.3f) * (1f - Mathf.Clamp01((st - 1.7f) / 0.7f)));
                }
            });
        }

        private int _zCount, _lastAimHover = -1;

        /// <summary>Chaque image : les réactions qui viennent toutes seules (sueur sous 25 %, « Z » quand mon tour traîne).</summary>
        private void TickEmanata(float now)
        {
            if (_v == null || !EmanataOn || _fx == null) { _idleSince = -1f; return; }
            UnitW me = null;
            foreach (UnitW uw in _unitsById.Values) if (uw.hero && uw.mine && !uw.dead && uw.root != null) { me = uw; break; }
            bool myTurn = _v.phase == "Combat" && !_v.endedTurn && !_v.downed && me != null;
            if (!myTurn) { _idleSince = -1f; return; }

            // un ange visé par une carte : une goutte de sueur perle sur sa carte (une fois par nouvelle cible)
            if (_aimHover != _lastAimHover)
            {
                _lastAimHover = _aimHover;
                if (_aimHover >= 0 && _unitsById.TryGetValue(_aimHover, out UnitW aimed) && aimed.monster && !aimed.dead && aimed.root != null
                    && (!_emoteAt.TryGetValue(aimed.id, out float la) || now - la > 0.8f))
                { SweatDrop(aimed); _emoteAt[aimed.id] = now; }
            }

            // sueur : sous 25 % de vie, une goutte toutes les 3,5 à 5 s
            float left = me.shownHp >= 0 ? me.shownHp / (float)Mathf.Max(1, me.maxHp) : 1f;
            if (left > 0f && left < 0.25f && now >= _nextSweat)
            {
                if (_nextSweat > 0f) SweatDrop(me);
                _nextSweat = now + 3.5f + Random.value * 1.5f;
            }

            // dormeur : 18 s sans toucher à rien pendant mon tour
            var mouse = UnityEngine.InputSystem.Mouse.current; var kb = UnityEngine.InputSystem.Keyboard.current;
            Vector2 mp = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            bool touched = (mp - _idleMouse).sqrMagnitude > 4f || (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed))
                || (kb != null && kb.anyKey.isPressed);
            _idleMouse = mp;
            if (_idleSince < 0f || touched) { _idleSince = now; _zCount = 0; return; }
            if (now - _idleSince >= 18f && now >= _nextZ)
            {
                Snore(me, _zCount++);
                _nextZ = now + 0.85f;
            }
        }

        /// <summary>Pour l'essai : nombre de petits sauts de joie lancés.</summary>
        public static int DebugCheers;

        /// <summary>Un ange tombe : chaque héros debout fait un petit saut de 16 px, l'un après l'autre, et le premier lance trois étincelles.</summary>
        private void CheerAt(float at)
        {
            if (!EmanataOn) return;
            At(at, () =>
            {
                if (!EmanataOn) return;
                int n = 0;
                foreach (UnitW uw in System.Linq.Enumerable.OrderBy(_unitsById.Values, u => u.mine ? 0 : 1))   // mon héros d'abord
                {
                    if (!uw.hero || uw.dead || uw.root == null || uw.shownHp == 0) continue;
                    uw.hopStart = Now + n * 0.08f;
                    if (n == 0 && (!_emoteAt.TryGetValue(uw.id, out float last) || Now - last > 0.8f)) { Sparkles(uw); _emoteAt[uw.id] = Now; }
                    n++;
                }
                if (n > 0) DebugCheers++;
            });
        }

        /// <summary>Essai : le saut de joie tout de suite (comme à la chute d'un ange), même en essai « -deck- ».</summary>
        public void DebugCheerNow() { bool keep = EmanataForce; EmanataForce = true; CheerAt(Now); At(Now + 0.01f, () => EmanataForce = keep); }

        /// <summary>Essai : fait réagir une carte tout de suite (« cri », « eclat », « spirale », « goutte », « z ») ; faux si la carte manque.</summary>
        public bool DebugEmote(int unitId, string kind)
        {
            if (!_unitsById.TryGetValue(unitId, out UnitW uw) || uw.root == null || _fx == null) return false;
            int before = DebugEmotes;
            switch (kind)
            {
                case "cri": Shout(uw); break;
                case "eclat": Sparkles(uw); break;
                case "spirale": Dizzy(uw); break;
                case "goutte": SweatDrop(uw); break;
                case "z": Snore(uw, 0); break;
            }
            return DebugEmotes > before;
        }
    }
}
