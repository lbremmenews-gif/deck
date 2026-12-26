using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 12 (demande de Loïc du 24 décembre 2026, 13 h 20 : « Trouve-moi des références comme ça […] vas-y, lance tout ça ») :
    // La Chaîne Fantôme, clin d'œil à Poltergeist. Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== LA CHAÎNE FANTÔME
    // Refaite le 26 décembre (Loïc : « il faut que les jeu soit amusant et facile à comprendre ») : on bouge sa patte, doucement, et c'est tout.
    // Plus de clic à faire tous au même moment, de cri, ni de chaise à ne pas prendre pour un fantôme.

    /// Un fantôme, pour qui le voit. hands : les pattes posées dessus ; dès qu'il y en a une, toute la table le voit. hold : où en est la prise, de 0 à 1.
    [Serializable]
    public sealed class ChaineGhostV { public int id; public float x, y, hold; public List<int> hands = new List<int>(); }

    [Serializable]
    public sealed class ChaineV
    {
        public int freed, goal, need;                        // les chaînes libérées, combien il en faut, et combien de pattes pour attraper un fantôme
        public float show;                                   // 1 à 0 : l'image de la chaîne qu'on vient de libérer ; plus de neige, personne à chercher
        public List<float> px = new List<float>(), py = new List<float>();   // par siège : où est sa patte
        public List<int> hot = new List<int>();              // les sièges dont la patte frotte trop vite : elle fait des étincelles
        public List<float> shocks = new List<float>();       // par siège : il vient de faire peur à un fantôme et prend le jus, ce qu'il en reste, de 1 à 0
        public int caught; public float cx, cy;              // monte quand on en attrape un, et où c'était
        public int fled, scarer = -1; public float fx, fy, dx, dy;   // monte quand un fantôme se sauve ; qui lui a fait peur, où, et de quel côté il file
        public float lookX, lookY;                           // où regarde la poupée
        // ce que ce joueur est seul à voir
        public bool bare;                                    // il les voit tous, partout (le possédé)
        public List<ChaineGhostV> ghosts = new List<ChaineGhostV>();   // ceux que quelqu'un touche, et ceux qui sont tout près de sa patte
    }

    /// La Chaîne Fantôme. Les émissions sont finies, il n'y a plus que de la neige, et un fantôme squatte chaque chaîne. On ne le voit que sous sa patte, là où
    /// la vitre se calme. Dès qu'une patte le touche, toute la table le voit : les autres arrivent, et quand il a assez de pattes dessus, on le tire de la télé.
    /// Mais une patte qui frotte la vitre trop vite fait des étincelles : si elle le touche, il prend peur et file ailleurs, et la patte prend le jus.
    /// Vers la fin ils sont deux : il faut choisir le même. Un secret, jamais dit : dans son fauteuil, la poupée en regarde toujours un.
    /// Le seul geste : bouger sa patte.
    public sealed class LiveChaine : LiveGame
    {
        /// La vitre de la télé ; le rond de neige calme autour d'une patte ; la moitié du drap ; les yeux de la poupée.
        public const float Left = 295f, Top = 140f, W = 1100f, H = 700f, Calm = 125f, HalfW = 100f, HalfH = 118f, DollX = 1790f, DollY = 560f;
        /// Hold : combien de temps garder assez de pattes dessus (Slip : ce que la prise perd par seconde). Fast : à partir de quelle vitesse une patte fait des
        /// étincelles. Shock : combien de temps elle prend le jus ; Again : un peu plus à chaque fois, jusqu'à ShockMax.
        public static float Seconds = 60f, Hold = 1.2f, Slip = 1.5f, Fast = 1250f, Smooth = 0.12f, Spark = 0.12f, Shock = 1.2f, Again = 0.7f, ShockMax = 4f, ShowTime = 1.8f, Dash = 1050f;
        public static int Goal = 6, Half = 3;
        /// Par chaîne : la vitesse du fantôme, et combien ils sont.
        public static float[] Pace = { 130f, 170f, 200f, 230f, 190f, 220f }; public static int[] Crowd = { 1, 1, 1, 1, 2, 2 };

        private sealed class Ghost { public int id; public float x, y, gx, gy, vx, vy, until, hold, lo = MinX, hi = MaxX; public bool runs; public readonly List<int> hands = new List<int>(); }

        private readonly List<Ghost> _all = new List<Ghost>();
        private float[] _lx = new float[0], _ly = new float[0], _moved = new float[0], _speed = new float[0], _hot = new float[0], _shock = new float[0], _stun = new float[0]; private int[] _scares = new int[0]; private bool _felt;
        private int _freed, _caught, _fled, _scarer = -1, _id; private float _showUntil = -1f, _cx, _cy, _fx, _fy, _dx, _dy;

        public override float Length => Seconds;
        /// Combien de pattes il faut : toutes sauf une. Un possédé qui ne vient pas ne bloque donc rien.
        public int Need => Math.Max(1, N - 1);
        /// Pour les essais et les robots.
        public int Freed => _freed;
        public bool Showing => _showUntil > 0f && T < _showUntil;
        public int ScaresOf(int seat) => _scares[seat];
        public bool Shocked(int seat) => T < _shock[seat];
        public bool Hot(int seat) => T < _hot[seat];
        /// Tous les fantômes, même ceux que personne ne voit.
        public List<ChaineGhostV> Things => _all.Select(Seen).ToList();
        private static ChaineGhostV Seen(Ghost g) { var v = new ChaineGhostV { id = g.id, x = g.x, y = g.y, hold = Clamp(g.hold, 0f, 1f) }; v.hands.AddRange(g.hands); return v; }
        private int Channel => Math.Min(_freed, Goal - 1);
        private static K At<K>(K[] of, int k) => of[Math.Min(k, of.Length - 1)];

        protected override void Setup()
        {
            _lx = new float[N]; _ly = new float[N]; _moved = new float[N]; _speed = new float[N]; _shock = new float[N]; _stun = new float[N]; _scares = new int[N]; _hot = Enumerable.Repeat(-9f, N).ToArray();
            _hand = Enumerable.Range(0, N).Select(s => new Hand { x = Left + W * (s + 0.5f) / N, y = Top + H * 0.6f }).ToArray(); Tune();
        }

        private const float MinX = Left + HalfW, MaxX = Left + W - HalfW, MinY = Top + HalfH, MaxY = Top + H - HalfH, Middle = Left + W / 2f;

        /// Une nouvelle chaîne : ses fantômes, loin des pattes. Quand ils sont deux, chacun garde sa moitié de la vitre : « celui de gauche ! ».
        private void Tune()
        {
            _all.Clear(); int crowd = At(Crowd, Channel), left = crowd > 1 ? R.Next(2) : -1;
            for (int i = 0; i < crowd; i++) { var g = new Ghost { id = ++_id }; if (crowd > 1) { if (i == left) g.hi = Middle - HalfW - 20f; else g.lo = Middle + HalfW + 20f; } Far(g, out g.x, out g.y); Aim(g); _all.Add(g); }
        }

        /// Un endroit loin de toutes les pattes.
        private void Far(Ghost g, out float x, out float y)
        {
            float best = -1f; x = y = 0f;
            for (int k = 0; k < 14; k++) { float a = F(g.lo, g.hi), b = F(MinY, MaxY), d = Enumerable.Range(0, N).Min(s => Len(In[s].x - a, In[s].y - b)); if (d <= best) continue; best = d; x = a; y = b; }
        }

        /// Il repart, au hasard, pour un moment.
        private void Aim(Ghost g)
        {
            float far = At(Pace, Channel) * 2f; for (int k = 0; k < 20; k++) { g.gx = F(g.lo, g.hi); g.gy = F(MinY, MaxY); if (Len(g.gx - g.x, g.gy - g.y) > far) break; } g.until = T + F(1.4f, 2.6f);
        }

        private static bool Covers(LiveInput i, Ghost g) => Math.Abs(i.x - g.x) <= HalfW && Math.Abs(i.y - g.y) <= HalfH;

        // ------------------------------------------------------------------ le temps passe

        protected override void Tick(float dt)
        {
            for (int s = 0; s < N; s++) Feel(s, dt); _felt = true;
            if (_showUntil > 0f) { if (T < _showUntil) return; _showUntil = -1f; Tune(); }
            foreach (Ghost g in _all)
            {
                g.hands.Clear(); if (!g.runs) for (int s = 0; s < N; s++) if (!Shocked(s) && Covers(In[s], g)) g.hands.Add(s);
                int hot = g.hands.FindIndex(Hot); if (hot >= 0) { Scare(g, g.hands[hot]); continue; }
                if (g.hands.Count >= Need) { g.hold += dt / Hold; if (g.hold >= 1f) { Take(g); return; } } else g.hold = Math.Max(0f, g.hold - Slip * dt);
                Drift(g, dt);
            }
        }

        /// La vitesse d'une patte, un peu lissée : celle d'un ami en ligne avance par petits bonds.
        private void Feel(int s, float dt)
        {
            LiveInput i = In[s]; float d = _felt ? Len(i.x - _lx[s], i.y - _ly[s]) : 0f, gap = Clamp(T - _moved[s], dt, 0.2f); if (!_felt) _moved[s] = T;
            if (d > 0.01f) { _speed[s] += (d / gap - _speed[s]) * (1f - (float)Math.Exp(-gap / Smooth)); _moved[s] = T; } else if (gap > 0.1f) _speed[s] *= (float)Math.Exp(-dt / Smooth);
            _lx[s] = i.x; _ly[s] = i.y; if (_speed[s] > Fast) _hot[s] = T + Spark;
        }

        /// Assez de pattes, assez longtemps : on le tire de la télé, et sa chaîne revient.
        private void Take(Ghost g)
        {
            _freed++; _caught++; _cx = g.x; _cy = g.y; _all.Clear(); if (_freed >= Goal) Finish(); else _showUntil = T + ShowTime;
        }

        /// Une patte pleine d'étincelles : il se sauve à l'autre bout, et la patte prend le jus.
        private void Scare(Ghost g, int seat)
        {
            _fled++; _scarer = seat; _fx = g.x; _fy = g.y; _stun[seat] = Math.Min(ShockMax, Shock + Again * _scares[seat]); _shock[seat] = T + _stun[seat]; _scares[seat]++;
            Far(g, out g.gx, out g.gy); float l = Math.Max(1f, Len(g.gx - g.x, g.gy - g.y)); _dx = (g.gx - g.x) / l; _dy = (g.gy - g.y) / l; g.hands.Clear(); g.hold = 0f; g.runs = true;
        }

        /// Il flotte vers un endroit, puis vers un autre. Plus il a de pattes dessus, moins il bouge.
        private void Drift(Ghost g, float dt)
        {
            float dx = g.gx - g.x, dy = g.gy - g.y, d = Len(dx, dy);
            if (g.runs) { float step = Dash * dt; if (d > step) { g.x += dx / d * step; g.y += dy / d * step; return; } g.x = g.gx; g.y = g.gy; g.runs = false; g.vx = g.vy = 0f; Aim(g); return; }
            if (d < 60f || T >= g.until) { Aim(g); return; }
            float pace = At(Pace, Channel) * (g.hands.Count == 0 ? 1f : Math.Max(0.35f, 1.3f - 0.95f * g.hands.Count / Need)), k = Math.Min(1f, dt * 3f); g.vx += (dx / d * pace - g.vx) * k; g.vy += (dy / d * pace - g.vy) * k;
            g.x = Clamp(g.x + g.vx * dt, g.lo, g.hi); g.y = Clamp(g.y + g.vy * dt, MinY, MaxY);
        }

        /// N : les chaînes libérées. M : combien de fois chacun a fait peur à un fantôme (trois bits par siège).
        public override LiveResult Result => new LiveResult { Level = _freed >= Goal ? 2 : _freed >= Half ? 1 : 0, N = _freed, M = Enumerable.Range(0, N).Sum(s => Math.Min(7, _scares[s]) << (3 * s)) };

        protected override void Fill(LiveV v, int seat)
        {
            ChaineV m = v.chaine; m.freed = _freed; m.goal = Goal; m.need = Need; m.show = Showing ? Clamp((_showUntil - T) / ShowTime, 0f, 1f) : 0f;
            for (int s = 0; s < N; s++) { m.px.Add(In[s].x); m.py.Add(In[s].y); if (Hot(s)) m.hot.Add(s); m.shocks.Add(Shocked(s) ? Clamp((_shock[s] - T) / Math.Max(0.1f, _stun[s]), 0f, 1f) : 0f); }
            m.caught = _caught; m.cx = _cx; m.cy = _cy; m.fled = _fled; m.scarer = _scarer; m.fx = _fx; m.fy = _fy; m.dx = _dx; m.dy = _dy; m.bare = seat == Possessed; if (Showing || _all.Count == 0) return;
            float lx = _all[0].x - DollX, ly = _all[0].y - DollY, l = Math.Max(1f, Len(lx, ly)); m.lookX = lx / l; m.lookY = ly / l;
            foreach (Ghost g in _all) if (m.bare || g.hands.Count > 0 || !g.runs && !Shocked(seat) && Near(seat, g, 190f)) m.ghosts.Add(Seen(g));
        }

        private bool Near(int seat, Ghost g, float more) => Len(In[seat].x - g.x, In[seat].y - g.y) < Calm + more;

        // ------------------------------------------------------------------ les robots

        public static float BotLag = 1.6f, BotSpeed = 900f, BotSweep = 560f, BotSlow = 420f, BotFlash = 2100f; public static int BotRush = 22, BadNice = 30, BadRush = 45;
        private sealed class Hand { public float x, y, gx, gy, look, ox, oy, goes, wait; public int channel = -1, mode, on, fled; public bool rush; }
        private Hand[] _hand = new Hand[0];

        /// Un robot balaie sa part de la vitre. Il voit un fantôme sous sa patte, ou bien une patte en touche un et il y va : en ralentissant avant d'arriver, sauf
        /// une fois sur cinq, où il se presse trop. Le possédé, lui, fait des étincelles quand les autres le tiennent presque, ou reste sur l'autre fantôme.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Hand h = _hand[seat]; bool bad = seat == Possessed; LiveInput Here() => new LiveInput(h.x, h.y);
            if (h.channel != _freed) { h.channel = _freed; h.on = 0; h.look = 0f; int k = R.Next(100); h.mode = !bad || k < BadNice ? 0 : k < BadNice + BadRush ? 1 : 2; h.wait = T + F(1f, 3f); Roam(seat, h); }
            if (h.fled != _fled) { h.fled = _fled; if (h.on != 0) { h.on = 0; h.look = 0f; Roam(seat, h); } }
            if (Showing || _all.Count == 0) return Here(); if (Shocked(seat)) { h.on = 0; return Here(); }
            // il en voit un : sous sa patte, ou parce que quelqu'un le touche ; à deux fantômes, celui qui a le plus de pattes
            Ghost held = _all.Where(g => !g.runs && g.hands.Any(s => s != seat)).OrderByDescending(g => g.hands.Count(s => s != seat)).ThenBy(g => Len(h.x - g.x, h.y - g.y)).FirstOrDefault(), under = _all.FirstOrDefault(g => !g.runs && Near(seat, g, 30f)), on = _all.FirstOrDefault(g => g.id == h.on);
            if (bad && h.mode == 1) return Zap(seat, h, held, dt);
            Ghost see = bad && h.mode == 2 ? _all.LastOrDefault(g => g != held && !g.runs) : on != null && (held == null || held == on || held.hands.Count(s => s != seat) <= on.hands.Count(s => s != seat)) ? on : held ?? under;
            if (bad && h.mode == 2 && _all.Count < 2) { Ghost it = _all[0]; if (Len(h.gx - it.x, h.gy - it.y) < 330f || Near(seat, it, 60f)) Roam(seat, h); Sweep(seat, h, dt); return Here(); }
            if (see == null) { h.look = 0f; Sweep(seat, h, dt); return Here(); }
            if (h.on != see.id) { h.look += dt; if (h.look < 0.25f * BotLag) { Sweep(seat, h, dt); return Here(); } h.on = see.id; h.look = 0f; h.goes = T + F(0.25f, 0.75f) * BotLag; h.rush = Len(h.x - see.x, h.y - see.y) > 300f && R.Next(100) < BotRush; h.ox = F(-1f, 1f) * 55f; h.oy = F(-1f, 1f) * 60f; }
            if (T < h.goes) return Here();
            float tx = see.x + h.ox - see.vx * 0.12f, ty = see.y + h.oy - see.vy * 0.12f, away = Len(h.x - tx, h.y - ty); Walk(h, tx, ty, (h.rush ? BotFlash : away < 260f ? BotSlow : BotSpeed) * dt); if (away < 40f) h.rush = false; return Here();
        }

        /// Le possédé pressé : il reste loin, et dès que les autres le tiennent, il arrive en frottant.
        private LiveInput Zap(int seat, Hand h, Ghost held, float dt)
        {
            if (held == null || held.hands.Count(s => s != seat) < Math.Max(1, Need - 1)) { Ghost it = _all[0]; if (Len(h.gx - it.x, h.gy - it.y) < 330f) Roam(seat, h); Sweep(seat, h, dt); h.goes = T + F(0.15f, 0.8f) * BotLag; return new LiveInput(h.x, h.y); }
            if (T < h.goes) return new LiveInput(h.x, h.y); Walk(h, held.x, held.y, BotFlash * dt); if (Len(h.x - held.x, h.y - held.y) < 20f && R.Next(100) < 55) h.mode = 0; return new LiveInput(h.x, h.y);
        }

        private static void Walk(Hand h, float x, float y, float step)
        {
            float dx = x - h.x, dy = y - h.y, d = Len(dx, dy); if (d <= step) { h.x = x; h.y = y; return; } h.x += dx / d * step; h.y += dy / d * step;
        }

        private void Roam(int seat, Hand h) { float w = W / N; h.gx = F(Left + w * seat - 60f, Left + w * (seat + 1) + 60f); h.gy = F(MinY, MaxY); }
        private void Sweep(int seat, Hand h, float dt) { Walk(h, h.gx, h.gy, BotSweep * dt); if (Len(h.x - h.gx, h.y - h.gy) < 4f) Roam(seat, h); }
    }
}
