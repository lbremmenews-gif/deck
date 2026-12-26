using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 12 (demande de Loïc du 24 décembre 2026, 13 h 20 : « Trouve-moi des références comme ça […] vas-y, lance tout ça ») :
    // La Chaîne Fantôme, clin d'œil à Poltergeist. Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== LA CHAÎNE FANTÔME

    /// Quelqu'un a crié « Ici ! », là où était sa patte.
    [Serializable]
    public sealed class ChaineCallV { public int serial, seat; public float at, x, y; }

    /// Une patte vient de se poser sur la vitre. on : 0 sur rien, 1 sur un fantôme, 2 sur une chaise.
    [Serializable]
    public sealed class ChaineTapV { public int serial, seat, on; public float at, x, y; }

    /// Ce qui flotte dans la neige, vu de près. kind : 0 un fantôme, 1 une chaise.
    [Serializable]
    public sealed class ChaineThingV { public int id, kind; public float x, y; }

    [Serializable]
    public sealed class ChaineV
    {
        public int freed, goal, need;                        // les chaînes libérées, combien il en faut, et combien de pattes pour attraper un fantôme
        public float show;                                   // 1 à 0 : l'image de la chaîne qu'on vient de libérer ; plus de neige, personne à chercher
        public List<float> px = new List<float>(), py = new List<float>();   // par siège : où est sa patte
        public List<float> shocks = new List<float>();       // par siège : il a pris le jus (ou une chaise), ce qu'il en reste, de 1 à 0 : sa patte ne calme plus la neige
        public int held; public float grab, gx, gy;          // le fantôme que quelqu'un touche (0 : aucun), que tout le monde voit ; ce qu'il reste aux autres pour poser leur patte, de 1 à 0 ; où il est
        public List<int> hands = new List<int>();            // qui le touche
        public int caught, fled, first = -1;                 // monte quand on en attrape un ; monte quand il se sauve, et qui avait appuyé le premier
        public float cx, cy;                                 // où c'était
        public int popped, poppedBy = -1; public float hx, hy;   // monte quand une chaise tombe de la télé ; qui l'a touchée, et où
        public float lookX, lookY;                           // où regarde la poupée
        public List<ChaineCallV> calls = new List<ChaineCallV>();
        public List<ChaineTapV> taps = new List<ChaineTapV>();
        // ce que ce joueur est seul à voir
        public bool bare;                                    // il voit tout, partout, même arrêté (le possédé)
        public List<ChaineThingV> things = new List<ChaineThingV>();   // les fantômes et les chaises tout près de sa patte
    }

    /// La Chaîne Fantôme. Les émissions sont finies, il n'y a plus que de la neige, et un fantôme squatte chaque chaîne. Il est fait de la même neige que le
    /// reste : on ne le voit que quand il bouge, et seulement tout près de sa patte, là où la vitre se calme. Arrêté, il a disparu. Qui le trouve crie « Ici ! »,
    /// les autres arrivent, et il faut presque toutes les pattes dessus au même moment. Une patte toute seule le fait fuir, et prend le jus.
    /// Plus loin, des chaises flottent aussi (celle qu'on touche tombe de la télé), puis il y a deux fantômes : il faut se mettre d'accord.
    /// Un secret, jamais dit : dans son fauteuil, la poupée en regarde toujours un.
    /// Gestes : Press (poser la patte), Call (crier « Ici ! »).
    public sealed class LiveChaine : LiveGame
    {
        public const int Press = 1, Call = 2, Ghost = 0, Chair = 1;
        /// La vitre de la télé ; le rond de neige calme autour d'une patte ; la moitié du drap ; les yeux de la poupée.
        public const float Left = 295f, Top = 140f, W = 1100f, H = 700f, Calm = 125f, HalfW = 82f, HalfH = 98f, DollX = 1790f, DollY = 560f;
        public static float Seconds = 60f, Together = 0.65f, Shock = 1.8f, Again = 0.9f, Bump = 1.3f, ShowTime = 1.4f, Dash = 1050f, Peep = 40f;
        public static int Goal = 6, Half = 3;
        /// Par chaîne : la vitesse, combien de temps il flotte, combien de temps il s'arrête, combien de chaises, combien de fantômes.
        public static float[] Pace = { 190f, 220f, 230f, 300f, 230f, 250f }, Float = { 2f, 1.6f, 1.6f, 1.4f, 1.6f, 1.6f }, Rest = { 0.8f, 1.3f, 1.2f, 1f, 1.2f, 1.2f };
        public static int[] Chairs = { 0, 0, 1, 1, 0, 1 }, Ghosts = { 1, 1, 1, 1, 2, 2 };

        private sealed class Floater { public int id, kind; public float x, y, gx, gy, vx, vy, until; public bool rests, runs; }

        private readonly List<Floater> _all = new List<Floater>(); private Floater _held; private readonly List<int> _hands = new List<int>();
        private float[] _shock = new float[0], _stun = new float[0]; private int[] _early = new int[0];
        private int _freed, _caught, _fled, _first = -1, _popped, _poppedBy = -1, _serial, _id; private float _showUntil = -1f, _grabAt, _cx, _cy, _hx, _hy;
        private readonly List<ChaineCallV> _calls = new List<ChaineCallV>(); private readonly List<ChaineTapV> _taps = new List<ChaineTapV>();

        public override float Length => Seconds;
        /// Combien de pattes il faut : toutes sauf une. Un possédé qui ne vient pas ne bloque donc rien.
        public int Need => Math.Max(1, N - 1);
        /// Pour les essais et les robots.
        public int Freed => _freed;
        public bool Held => _held != null;
        public bool Showing => _showUntil > 0f && T < _showUntil;
        public int EarlyOf(int seat) => _early[seat];
        public bool Shocked(int seat) => T < _shock[seat];
        /// Tout ce qui flotte, et qui bouge en ce moment (kind + 10 : à l'arrêt).
        public List<ChaineThingV> Things => _all.Select(f => new ChaineThingV { id = f.id, kind = f.kind + (f.rests ? 10 : 0), x = f.x, y = f.y }).ToList();
        private int Channel => Math.Min(_freed, Goal - 1);
        private static T At<T>(T[] of, int k) => of[Math.Min(k, of.Length - 1)];
        private IEnumerable<Floater> Kind(int kind) => _all.Where(f => f.kind == kind);

        protected override void Setup()
        {
            _shock = new float[N]; _stun = new float[N]; _early = new int[N]; _lies = new int[N];
            _hand = Enumerable.Range(0, N).Select(s => new Hand { x = Left + W * (s + 0.5f) / N, y = Top + H * 0.6f }).ToArray(); Tune();
        }

        /// Une nouvelle chaîne : ses fantômes, loin des pattes, et ses chaises.
        private void Tune()
        {
            _all.Clear(); for (int i = 0; i < At(Ghosts, Channel); i++) Appear(Ghost); for (int i = 0; i < At(Chairs, Channel); i++) Appear(Chair);
        }

        private const float MinX = Left + HalfW + 14f, MaxX = Left + W - HalfW - 14f, MinY = Top + HalfH + 14f, MaxY = Top + H - HalfH - 14f;

        private void Appear(int kind) { var f = new Floater { id = ++_id, kind = kind }; Far(out f.x, out f.y); Aim(f); _all.Add(f); }

        /// Un endroit de la vitre loin de toutes les pattes, et des autres choses qui flottent.
        private void Far(out float x, out float y)
        {
            float best = -1f; x = y = 0f;
            for (int k = 0; k < 14; k++)
            {
                float a = F(MinX, MaxX), b = F(MinY, MaxY), d = Enumerable.Range(0, N).Min(s => Len(In[s].x - a, In[s].y - b)); foreach (Floater o in _all) d = Math.Min(d, 0.7f * Len(o.x - a, o.y - b));
                if (d <= best) continue; best = d; x = a; y = b;
            }
        }

        /// Il repart, au hasard, pour un moment.
        private void Aim(Floater f)
        {
            float far = At(Pace, Channel) * 2.2f; for (int k = 0; k < 20; k++) { f.gx = F(MinX, MaxX); f.gy = F(MinY, MaxY); if (Len(f.gx - f.x, f.gy - f.y) > far) break; }
            float dx = f.gx - f.x, dy = f.gy - f.y, d = Math.Max(1f, Len(dx, dy)); f.vx = dx / d * 90f; f.vy = dy / d * 90f; f.rests = false; f.until = T + At(Float, Channel) * F(0.7f, 1.3f);
        }

        private void Halt(Floater f, float rest) { f.rests = true; f.until = T + rest * F(0.7f, 1.3f); }

        // ------------------------------------------------------------------ les gestes

        private static bool Covers(LiveInput i, Floater f, float more = 0f) => Math.Abs(i.x - f.x) <= HalfW + more && Math.Abs(i.y - f.y) <= HalfH + more;

        protected override void Act(int seat, LiveInput i)
        {
            if (Shocked(seat)) return;
            if (i.act == Call) { if (Bark(seat, "ICI !")) _calls.Add(new ChaineCallV { serial = ++_serial, seat = seat, at = T, x = i.x, y = i.y }); return; }
            if (i.act != Press || _taps.Any(t => t.seat == seat && T - t.at < 0.12f)) return;
            // le fantôme d'abord ; tant qu'on en tient un, l'autre ne sent rien
            Floater f = Showing ? null : _held != null && Covers(i, _held) ? _held : _held != null ? null : Kind(Ghost).Concat(Kind(Chair)).FirstOrDefault(o => !o.runs && Covers(i, o));
            _taps.Add(new ChaineTapV { serial = ++_serial, seat = seat, at = T, x = i.x, y = i.y, on = f == null ? 0 : f.kind == Ghost ? 1 : 2 }); if (f == null) return;
            if (f.kind == Chair) { _all.Remove(f); _popped++; _poppedBy = seat; _hx = f.x; _hy = f.y; Jolt(seat, Bump); return; }
            if (_hands.Contains(seat)) return; if (_held == null) { _held = f; _grabAt = T; } _hands.Add(seat); if (_hands.Count >= Need) Take();
        }

        private void Jolt(int seat, float time) { _shock[seat] = T + time; _stun[seat] = time; }

        /// Assez de pattes : on le tire de la télé, et sa chaîne revient.
        private void Take()
        {
            _freed++; _caught++; _cx = _held.x; _cy = _held.y; _held = null; _hands.Clear(); _calls.Clear(); if (_freed >= Goal) { Finish(); return; }
            _showUntil = T + ShowTime; _all.Clear();
        }

        /// Pas assez de pattes : il rit, il file à l'autre bout, et ceux qui le touchaient prennent le jus. Pour qui appuie toujours le premier, le jus est plus fort à
        /// chaque fois : il laisse les autres tranquilles plus longtemps.
        private void Escape()
        {
            _fled++; _first = _hands[0]; _cx = _held.x; _cy = _held.y; foreach (int s in _hands) Jolt(s, s == _first ? Shock + Again * _early[s] : Shock); _early[_first]++; _hands.Clear(); _calls.Clear();
            Far(out _held.gx, out _held.gy); _held.runs = true; _held.rests = false; _held = null;
        }

        // ------------------------------------------------------------------ le temps passe

        protected override void Tick(float dt)
        {
            _calls.RemoveAll(c => T - c.at > BarkSeconds); _taps.RemoveAll(t => T - t.at > 1f);
            if (_showUntil > 0f) { if (T < _showUntil) return; _showUntil = -1f; Tune(); }
            if (_held != null && T - _grabAt >= Together) Escape();
            foreach (Floater f in _all) if (f != _held) Drift(f, dt);   // touché, il ne bouge plus : il attend de voir
        }

        /// Il flotte vers un endroit, en tournant doucement, puis il s'arrête : on ne le voit plus.
        private void Drift(Floater f, float dt)
        {
            float dx = f.gx - f.x, dy = f.gy - f.y, d = Len(dx, dy);
            if (f.runs) { float step = Dash * dt; if (d <= step) { f.x = f.gx; f.y = f.gy; f.runs = false; Halt(f, 0.6f); return; } f.x += dx / d * step; f.y += dy / d * step; return; }
            if (f.rests) { if (T >= f.until) Aim(f); return; }
            if (d < 60f || T >= f.until) { Halt(f, At(Rest, Channel)); return; }
            float pace = At(Pace, Channel), k = Math.Min(1f, dt * 3f); f.vx += (dx / d * pace - f.vx) * k; f.vy += (dy / d * pace - f.vy) * k;
            f.x = Clamp(f.x + f.vx * dt, MinX, MaxX); f.y = Clamp(f.y + f.vy * dt, MinY, MaxY);
        }

        /// N : les chaînes libérées. M : combien de fois chacun a appuyé le premier, trop tôt (trois bits par siège), puis les chaises tombées de la télé.
        public override LiveResult Result => new LiveResult { Level = _freed >= Goal ? 2 : _freed >= Half ? 1 : 0, N = _freed, M = Enumerable.Range(0, N).Sum(s => Math.Min(7, _early[s]) << (3 * s)) | Math.Min(15, _popped) << 12 };

        protected override void Fill(LiveV v, int seat)
        {
            ChaineV m = v.chaine; m.freed = _freed; m.goal = Goal; m.need = Need; m.show = Showing ? Clamp((_showUntil - T) / ShowTime, 0f, 1f) : 0f;
            for (int s = 0; s < N; s++) { m.px.Add(In[s].x); m.py.Add(In[s].y); m.shocks.Add(Shocked(s) ? Clamp((_shock[s] - T) / Math.Max(0.1f, _stun[s]), 0f, 1f) : 0f); }
            if (_held != null) { m.held = _held.id; m.grab = Clamp(1f - (T - _grabAt) / Together, 0f, 1f); m.gx = _held.x; m.gy = _held.y; m.hands.AddRange(_hands); }
            m.caught = _caught; m.fled = _fled; m.first = _first; m.cx = _cx; m.cy = _cy; m.popped = _popped; m.poppedBy = _poppedBy; m.hx = _hx; m.hy = _hy;
            m.calls.AddRange(_calls); m.taps.AddRange(_taps); m.bare = seat == Possessed; Floater eyed = Kind(Ghost).FirstOrDefault(); if (Showing || eyed == null) return;
            float lx = eyed.x - DollX, ly = eyed.y - DollY, l = Math.Max(1f, Len(lx, ly)); m.lookX = lx / l; m.lookY = ly / l;
            foreach (Floater f in _all) if (m.bare || !Shocked(seat) && Close(seat, f, 130f)) m.things.Add(new ChaineThingV { id = f.id, kind = f.kind, x = f.x, y = f.y });
        }

        private bool Close(int seat, Floater f, float more) => Len(In[seat].x - f.x, In[seat].y - f.y) < Calm + more;

        // ------------------------------------------------------------------ les robots

        public static float BotLag = 1.2f, BotSpeed = 900f, BotSweep = 520f, BotCount = 1.5f, BotBeat = 0.2f, BotShaky = 32f; public static int BotObey = 88, BotChair = 30, BadNice = 30, BadEarly = 35, BadLie = 20, BotGrudge = 2;
        private sealed class Hand
        {
            public float x, y, gx, gy, look, sure = -9f, mx, my, ox, oy, call = -9f, press = -1f, react = -1f, goes, arrived = -9f, wait; public int heard, follow = -1, channel = -1, mode, grab = -1, chair, wrong = -1, eyed, count; public bool rush;
        }
        private Hand[] _hand = new Hand[0]; private int[] _lies = new int[0]; private int _counts; private float _beat = -9f, _beatX, _beatY;

        /// Un robot balaie sa part de la vitre. Il voit un fantôme bouger près de sa patte : il crie, le suit de la patte, et compte « trois, deux, un » quand il y a
        /// assez de monde ; chacun appuie alors où il croit que le fantôme est. Le possédé le voit toujours : il appuie trop tôt, crie au mauvais endroit, ou n'arrive jamais.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Hand h = _hand[seat]; bool bad = seat == Possessed; LiveInput Do(int act = -1) => new LiveInput(h.x, h.y, false, act);
            if (h.channel != _freed) { h.channel = _freed; h.sure = -9f; h.follow = -1; h.press = -1f; h.wrong = -1; h.eyed = 0; h.wait = T + F(2f, 5f); h.mode = !bad ? 0 : Mood(); Roam(seat, h); }
            if (Shocked(seat) || Showing) { h.look = 0f; h.follow = -1; h.press = -1f; h.sure = Math.Min(h.sure, T - 1f); return Do(); }
            // il en voit un bouger près de sa patte ; il le suit avec un temps de retard
            Floater g = Kind(Ghost).Where(f => !f.runs && (bad || !f.rests && Close(seat, f, Peep))).OrderBy(f => (f.id == h.eyed ? 0f : 200f) + Len(h.x - f.x, h.y - f.y)).FirstOrDefault();
            h.look = g != null ? h.look + dt : 0f; if (g != null && (bad || h.look > 0.35f * BotLag)) { if (T - h.sure > 0.5f) { h.ox = F(-1f, 1f) * BotShaky; h.oy = F(-1f, 1f) * BotShaky; } h.sure = T; h.eyed = g.id; h.mx = g.x + h.ox - (g.rests ? 0f : g.vx * 0.12f); h.my = g.y + h.oy - (g.rests ? 0f : g.vy * 0.12f); }
            bool knows = T - h.sure < 2.2f;
            foreach (ChaineCallV c in _calls)
            {
                if (c.serial <= h.heard) continue; h.heard = c.serial; if (c.seat == seat || knows && !bad && Len(c.x - h.x, c.y - h.y) > 300f && R.Next(100) < 50) continue;
                if (R.Next(100) < (_lies[c.seat] >= BotGrudge ? 40 : BotObey)) { h.follow = c.seat; h.goes = T + F(0.3f, 0.8f) * BotLag; h.arrived = -9f; h.ox = F(-1f, 1f) * 45f; h.oy = F(-1f, 1f) * 45f; if (!Close(seat, c)) h.sure = -9f; }
            }
            if (bad && h.mode > 0) return Mischief(seat, h, dt);
            // une patte vient de se poser, et ce n'était pas prévu : vite, une de plus
            if (_held != null && T > _beat + 0.5f && h.press < 0f && h.grab != _fled + _caught) { h.grab = _fled + _caught; h.press = Close(seat, _held, 0f) ? T + F(0.22f, 0.5f) * BotLag : -1f; }
            // « trois, deux, un » : celui qui compte est tout près
            if (h.count != _counts) { h.count = _counts; if (T < _beat && Len(h.x - _beatX, h.y - _beatY) < 170f) h.press = _beat + F(-1f, 1f) * BotBeat * BotLag; }
            if (h.press >= 0f && T >= h.press) { h.press = -1f; h.wrong = -1; return Do(Press); }
            // une chaise : il s'y trompe parfois
            Floater chair = Kind(Chair).FirstOrDefault(c => !c.rests && Close(seat, c, Peep)); if (!knows && chair != null && h.chair != chair.id) { h.chair = chair.id; if (R.Next(100) < BotChair) h.wrong = chair.id; }
            if (h.wrong >= 0 && !knows)
            {
                Floater c = Kind(Chair).FirstOrDefault(k => k.id == h.wrong); if (c == null) { h.wrong = -1; return Do(); }
                Walk(h, c.x, c.y, BotSpeed * dt); if (T - h.call > 4f && _calls.Count == 0) { h.call = T; h.press = T + F(1.2f, 2f) * BotLag; return Do(Call); } return Do();
            }
            if (knows)
            {
                h.wrong = -1; Walk(h, h.mx, h.my, BotSpeed * dt); int with = Enumerable.Range(0, N).Count(s => s != seat && !Shocked(s) && Len(In[s].x - h.x, In[s].y - h.y) < 120f);
                if (T - h.call > 3.2f && !_calls.Any(c => Len(In[c.seat].x - h.x, In[c.seat].y - h.y) < 260f)) { h.call = T; return Do(Call); }
                if (with >= Need - 1 && T > _beat + 0.9f && T - h.sure < 0.9f) { _counts++; _beat = T + F(0.8f, 1.2f) * BotCount; _beatX = h.x; _beatY = h.y; }
                return Do();
            }
            if (h.follow >= 0) { if (T >= h.goes) Follow(seat, h, dt); return Do(); }
            Sweep(seat, h, dt); return Do();
        }

        private bool Close(int seat, ChaineCallV c) => Len(_hand[seat].x - c.x, _hand[seat].y - c.y) < 200f;
        private int Mood() { int k = R.Next(100); return k < BadNice ? 0 : k < BadNice + BadEarly ? 1 : k < BadNice + BadEarly + BadLie ? 2 : 3; }

        /// Il va où l'autre a crié. Rien à voir au bout d'un moment : il retient qu'on l'a dérangé pour rien.
        private void Follow(int seat, Hand h, float dt)
        {
            float tx = In[h.follow].x + h.ox, ty = In[h.follow].y + h.oy; Walk(h, tx, ty, BotSpeed * dt); if (Len(h.x - tx, h.y - ty) > 60f) return;
            if (h.arrived < 0f) h.arrived = T; else if (T - h.arrived > 3f) { _lies[h.follow]++; h.follow = -1; Roam(seat, h); }
        }

        /// Le possédé : 1, il appuie trop tôt ; 2, il crie loin du fantôme ; 3, il cherche ailleurs.
        private LiveInput Mischief(int seat, Hand h, float dt)
        {
            LiveInput Do(int act = -1) => new LiveInput(h.x, h.y, false, act); Floater g = Kind(Ghost).OrderBy(f => Enumerable.Range(0, N).Where(s => s != seat).Min(s => Len(In[s].x - f.x, In[s].y - f.y))).FirstOrDefault(); if (g == null) return Do();
            float away = Len(h.x - g.x, h.y - g.y);
            if (h.mode == 1)
            {
                int near = Enumerable.Range(0, N).Count(s => s != seat && Covers(In[s], g, 60f)); if (near == 0) { if (away < 330f) h.gx = g.x > Left + W / 2f ? MinX : MaxX; Sweep(seat, h, dt); h.press = -1f; return Do(); }
                Walk(h, g.x, g.y, BotSpeed * dt); if (h.press < 0f) h.press = T + F(0.3f, 0.9f) * BotLag; if (T < h.press || !Covers(new LiveInput(h.x, h.y), g)) return Do(); h.press = -1f; if (R.Next(100) < 45) h.mode = 0; return Do(Press);
            }
            if (h.mode == 2 && T >= h.wait && away > 380f) { h.wait = T + F(5f, 8f); h.gx = h.x; h.gy = h.y; h.call = T; return Do(Call); }
            if (h.mode == 2 && T - h.call < 2.2f) { Walk(h, h.gx + 26f * (float)Math.Sin(T * 5f), h.gy, 200f * dt); return Do(); }   // il fait semblant de le suivre
            if (Len(h.gx - g.x, h.gy - g.y) < 300f) Roam(seat, h); Sweep(seat, h, dt); return Do();
        }

        private void Walk(Hand h, float x, float y, float step)
        {
            float dx = x - h.x, dy = y - h.y, d = Len(dx, dy); if (d <= step) { h.x = x; h.y = y; return; } h.x += dx / d * step; h.y += dy / d * step;
        }

        private void Roam(int seat, Hand h) { float w = W / N; h.gx = F(Left + w * seat - 60f, Left + w * (seat + 1) + 60f); h.gy = F(MinY, MaxY); }
        private void Sweep(int seat, Hand h, float dt) { Walk(h, h.gx, h.gy, BotSweep * dt); if (Len(h.x - h.gx, h.y - h.gy) < 4f) Roam(seat, h); }
    }
}
