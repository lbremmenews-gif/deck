using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 13 (demande de Loïc du 24 décembre 2026, 13 h 20 : « Trouve-moi des références comme ça […] vas-y, lance tout ça ») :
    // Pas Très Brillant, clin d'œil à Shining. Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== PAS TRÈS BRILLANT

    /// Une chose en travers du couloir. kind : 0 le chariot à linge, 1 le plateau du room-service, 2 Salem, qui dort sur toute la largeur. gone : renversée, ou partie.
    [Serializable]
    public sealed class TricycleThingV { public int id, kind; public float s, x; public bool gone; }

    [Serializable]
    public sealed class TricycleV
    {
        public int room, rooms;                              // le couloir où on roule, et combien il y en a
        public float s, len, x, lean, speed, gap;            // jusqu'où, et la longueur de ce couloir ; où dans la largeur (-1 à 1) ; le guidon (-1 à 1) ; la vitesse ; ce qu'il reste entre la soupe et la roue arrière
        public float done, soup;                             // de l'ascenseur (0) à la sortie (1) : le tricycle, et la soupe
        public int phase, side; public float p, fromX;       // 0 on roule, 1 un virage, 2 le mauvais couloir, 3 le mur du fond, 4 arrêté net ; de quel côté ; où en est ce moment, de 0 à 1 ; où on était dans la largeur en arrivant au virage
        public bool pullL, pullR;                            // quelqu'un tire sur cette poignée, en ce moment : on ne dit jamais qui
        public int rub;                                      // -1 ou 1 : on frotte ce mur
        public int pushes, rings, leaps, swaps;              // montent à chaque coup de pédale, coup de sonnette, départ de Salem, échange des commandes
        public int bumps, hit = -1;                          // monte à chaque choc ; dans quoi : 0 à 2 une chose, 3 le mur du fond, 4 le dîner des jumelles
        public List<TricycleThingV> things = new List<TricycleThingV>();
        public int look;                                     // de quel côté regarde le portrait du fond (0 : pas de portrait, c'est la sortie)
        // ce que ce joueur est seul à savoir
        public int mine = -1;                                // sa commande : 0 la gauche, 1 la droite, 2 les pédales, 3 la lampe et la sonnette ; -1 : il est assis derrière
        public int twins;                                    // où attendent les jumelles, s'il les voit : -1 à gauche, 1 à droite
        public bool bare;                                    // il les voit même sans la lampe (le possédé)
    }

    /// Pas Très Brillant. L'ascenseur de l'hôtel a débordé, et une vague de soupe à la tomate descend le couloir. Il ne reste qu'un tricycle, pour tout le monde :
    /// l'un tire à gauche, l'autre à droite, un troisième pédale, le dernier a la lampe et la sonnette. On ne voit jamais qui tient quoi, et tout change de pattes à
    /// chaque virage. Au bout du couloir, il faut choisir : d'un côté, deux anges jumelles ont mis la table et ne laissent plus partir personne. Seule la lampe les
    /// montre : qui l'a crie « Pas à gauche ! » ou « Pas à droite ! », et n'importe qui peut le crier aussi. Le possédé les voit toujours.
    /// Un couloir sur deux est ciré : on glisse. À trois, le tricycle pédale tout seul.
    /// Un secret, jamais dit : au fond du couloir, le portrait regarde du côté des jumelles.
    /// Gestes : clic tenu (tirer sur sa poignée), Push (pédaler), Ring (sonner), NotLeft et NotRight (crier).
    public sealed class LiveTricycle : LiveGame
    {
        public const int Left = 0, Right = 1, Pedals = 2, Lamp = 3;
        public const int Push = 1, Ring = 2, NotLeft = 3, NotRight = 4;
        public const int Cart = 0, Tray = 1, Cat = 2;
        public const int Roll = 0, Bend = 1, Table = 2, Wall = 3, Stuck = 4;
        /// La longueur de chaque couloir (la largeur fait 2), et ce qu'on y trouve. Le dernier mène dehors. Toujours un multiple de 4, plus 1 : le papier peint des murs se répète tous les 4, et tombe juste dans les coins.
        public static float[] Long = { 17f, 17f, 21f, 21f, 21f, 25f };
        public static int[][] Stuff = { new[] { Cart }, new[] { Tray, Cart }, new[] { Cat, Cart }, new[] { Cart, Tray, Cart }, new[] { Cat, Cart, Tray }, new[] { Cart, Cat, Tray, Cart } };
        public static int Half = 3;
        /// Seconds : la soupe est arrivée à la sortie bien avant. Back : son retard au départ ; Late : quand elle arrive à la sortie ; Far : jamais plus loin derrière.
        public static float Seconds = 62f, Back = 13f, Late = 56f, Far = 17f;
        /// Le temps de comprendre qui tient quoi : dans le premier couloir, la soupe ne nous avale pas avant Mercy secondes ; elle reste à Close derrière.
        public static float Mercy = 20f, Close = 2.5f;
        public static float Top = 3.5f, Kick = 0.5f, Alone = 3.1f, Aside = 1.25f, BendTime = 0.9f, TableTime = 3.2f, WallTime = 1.4f, StuckTime = 0.9f, Reach = 7.5f, Seen = 14f;
        /// Où commence et où finit un couloir ; à quel point il faut être sur le côté pour prendre le virage ; jusqu'où va la roue ; la moitié du tricycle.
        public const float StartS = 1.6f, EndS = 1.3f, Side = 0.28f, Edge = 0.84f, Wide = 0.16f;
        public static float HalfOf(int kind) => kind == Cart ? 0.32f : kind == Tray ? 0.22f : 1f;
        /// Un couloir sur deux est ciré.
        public static bool Wax(int room) => room % 2 == 1;

        private readonly List<TricycleThingV>[] _rooms = Enumerable.Range(0, 6).Select(_ => new List<TricycleThingV>()).ToArray(); private readonly int[] _twins = new int[6], _coin = new int[6];
        private int[] _has = new int[0], _said = new int[0], _lies = new int[0]; private bool[] _stale = new bool[0];
        private int _room, _phase, _side, _rub, _pushes, _rings, _leaps, _swaps, _bumps, _hit = -1, _tables, _walls; private bool _out;
        private float _s = StartS, _x, _vx, _lean, _speed = 1.5f, _phaseAt, _phaseFor = 1f, _fromX, _soup = -Back, _pushAt = -9f, _ringAt = -9f;

        public override float Length => Seconds;
        public static int Rooms => Long.Length;
        /// Pour les essais et les robots.
        public int Room => _room;
        public int Phase => _phase;
        public float S => _s;
        public float X => _x;
        public float Speed => _speed;
        public float Gap => Total(_room, _s) - _soup;
        public bool Escaped => _out;
        public int CommandOf(int seat) => _has[seat];
        public int TwinsOf(int room) => _twins[room];
        public int LiesOf(int seat) => _lies[seat];
        public int Tables => _tables;
        public int Bumps => _bumps;
        public List<TricycleThingV> Things => _rooms[_room];
        private bool Last => _room == Rooms - 1;
        private static float Total(int room, float s) { for (int k = 0; k < room; k++) s += Long[k]; return s; }

        protected override void Setup()
        {
            _has = Enumerable.Repeat(-1, N).ToArray(); _said = new int[N]; _lies = new int[N]; _stale = new bool[N]; _mind = Enumerable.Range(0, N).Select(_ => new Mind()).ToArray();
            int id = 0;
            for (int k = 0; k < Rooms; k++)
            {
                _twins[k] = k == Rooms - 1 ? 0 : R.Next(2) * 2 - 1; _coin[k] = R.Next(2) * 2 - 1; if (k > 1 && _twins[k] == _twins[k - 1] && _twins[k] == _twins[k - 2]) _twins[k] = -_twins[k];
                int[] kinds = Stuff[k].OrderBy(_ => F()).ToArray(); float from = 7f, to = Long[k] - (k == Rooms - 1 ? 3.5f : 5.5f), step = kinds.Length > 1 ? (to - from) / (kinds.Length - 1) : 0f; int lane = 9;
                for (int i = 0; i < kinds.Length; i++)
                {
                    int l = lane; while (l == lane) l = R.Next(3) - 1; if (kinds[i] == Cat) l = 0; else lane = l;
                    _rooms[k].Add(new TricycleThingV { id = ++id, kind = kinds[i], x = l * 0.6f, s = (kinds.Length > 1 ? from + step * i : (from + to) / 2f) + F(-0.4f, 0.4f) });
                }
            }
            Deal();
        }

        /// Chacun reçoit une commande, jamais la même que juste avant ; keep : le couloir n'a pas changé, ce qu'on y a crié compte toujours. À trois, personne n'a les pédales : elles tournent toutes seules. S'il y a plus de quatre joueurs, les autres sont assis derrière.
        private void Deal(bool keep = false)
        {
            int[] before = (int[])_has.Clone(); List<int> jobs = N == 3 ? new List<int> { Left, Right, Lamp } : new List<int> { Left, Right, Pedals, Lamp }; while (jobs.Count < N) jobs.Add(-1);
            for (int k = 0; k < 40; k++)
            {
                R.Shuffle(jobs); for (int s = 0; s < N; s++) _has[s] = jobs[s];
                if (Enumerable.Range(0, N).All(s => _has[s] != before[s] || before[s] < 0)) break;
            }
            for (int s = 0; s < N; s++) { if (!keep) _said[s] = 0; _stale[s] = In[s].held; } _swaps++;
        }

        // ------------------------------------------------------------------ les gestes

        /// Quelqu'un tire-t-il sur cette poignée ? Un clic déjà tenu quand les commandes ont changé ne compte pas : il faut lâcher d'abord.
        private bool Pulled(int job) { for (int s = 0; s < N; s++) if (_has[s] == job && In[s].held && !_stale[s]) return true; return false; }

        protected override void Act(int seat, LiveInput i)
        {
            if (i.act == NotLeft || i.act == NotRight) { int side = i.act == NotLeft ? -1 : 1; if (Bark(seat, side < 0 ? "PAS À GAUCHE !" : "PAS À DROITE !")) { _said[seat] = side; _heard++; } return; }
            if (i.act == Push && _has[seat] == Pedals && _phase == Roll && T - _pushAt > 0.09f) { _pushAt = T; _pushes++; _speed = Math.Min(Top, _speed + Kick); }
            if (i.act != Ring || _has[seat] != Lamp || T - _ringAt < 0.4f) return;
            _ringAt = T; _rings++; TricycleThingV cat = Things.FirstOrDefault(t => t.kind == Cat && !t.gone && t.s > _s && t.s - _s < Reach); if (cat == null || _phase == Bend || _phase == Table) return;
            cat.gone = true; _leaps++;
        }

        // ------------------------------------------------------------------ le temps passe

        private void Enter(int phase, float time) { _phase = phase; _phaseAt = T; _phaseFor = time; }
        private float P => Clamp((T - _phaseAt) / _phaseFor, 0f, 1f);

        protected override void Tick(float dt)
        {
            for (int s = 0; s < N; s++) if (!In[s].held) _stale[s] = false;
            // la soupe : lente d'abord, puis de plus en plus vite ; jamais trop loin derrière
            float all = Total(Rooms, 0f), pace = (all + Back) / Late; _soup = Math.Max(_soup + pace * (0.72f + 0.56f * Math.Min(1f, T / Late)) * dt, Total(_room, _s) - Far);
            if (_room == 0 && T < Mercy) _soup = Math.Min(_soup, Total(_room, _s) - Close);
            if (Gap <= 0f) { Finish(); return; }
            float want = (Pulled(Right) ? 1f : 0f) - (Pulled(Left) ? 1f : 0f); _lean += (want - _lean) * Math.Min(1f, dt * 9f); _rub = 0;
            if (_phase == Wall) { float p = P; _s = p < 0.16f ? Long[_room] - EndS + (EndS + 0.5f) * p / 0.16f : Long[_room] + 0.5f - 4.2f * Smooth((p - 0.16f) / 0.84f); }
            if (_phase != Roll) { if (T - _phaseAt < _phaseFor) return; _speed = _phase == Bend ? 2.3f : 1.2f; _phase = Roll; _vx = 0f; }
            Drive(dt);
        }

        private static float Smooth(float u) { u = Clamp(u, 0f, 1f); return u * u * (3f - 2f * u); }

        private void Drive(float dt)
        {
            bool wax = Wax(_room); if (N == 3) _speed += (Alone - _speed) * Math.Min(1f, dt * 0.9f); else _speed -= _speed * (wax ? 0.3f : 0.42f) * dt;
            float aside = _lean * Aside * (0.3f + 0.7f * _speed / Top); _vx += (aside - _vx) * Math.Min(1f, dt / (wax ? 0.5f : 0.1f)); _x += _vx * dt;
            if (Math.Abs(_x) >= Edge) { _rub = _x < 0f ? -1 : 1; _x = _rub * Edge; _vx = 0f; if (_speed > 2f) _speed -= 3.5f * dt; }
            _s += _speed * dt;
            foreach (TricycleThingV t in Things)
            {
                if (t.gone || _s + 0.35f < t.s - 0.2f || _s > t.s + 0.25f || t.kind != Cat && Math.Abs(_x - t.x) >= HalfOf(t.kind) + Wide) continue;
                t.gone = true; if (t.kind == Cat) _leaps++; Crash(t.kind); _speed = 0f; Enter(Stuck, StuckTime); return;
            }
            if (Last) { if (_s >= Long[_room] - 0.4f) { _out = true; Finish(); } return; }
            if (_s < Long[_room] - EndS) return;
            if (Math.Abs(_x) < Side) { Crash(3); _walls++; _speed = 0f; Enter(Wall, WallTime); Deal(true); return; }
            Turn(_x < 0f ? -1 : 1);
        }

        private void Crash(int into) { _bumps++; _hit = into; }

        /// Le virage. Du bon côté, on file ; de l'autre, les jumelles ont mis la table, et il faut faire demi-tour. Les commandes changent de pattes dans les deux cas.
        private void Turn(int side)
        {
            for (int s = 0; s < N; s++) if (_said[s] != 0 && _said[s] != _twins[_room]) _lies[s]++;
            bool wrong = side == _twins[_room]; _side = side; _fromX = _x; if (wrong) { _tables++; Crash(4); }
            _room++; _s = StartS; _x = 0.2f * (wrong ? -side : side); _vx = 0f; Enter(wrong ? Table : Bend, wrong ? TableTime : BendTime); Deal();
        }

        /// N : les couloirs passés. M : les dîners chez les jumelles (trois bits), les chocs dans les choses et le mur (quatre bits), puis, par siège, les fois où il a crié le mauvais côté (deux bits).
        public override LiveResult Result
        {
            get
            {
                int n = _out ? Rooms : _room, m = Math.Min(7, _tables) | Math.Min(15, _bumps - _tables) << 3; for (int s = 0; s < Math.Min(4, N); s++) m |= Math.Min(3, _lies[s]) << (7 + 2 * s);
                return new LiveResult { Level = _out ? 2 : n >= Half ? 1 : 0, N = n, M = m };
            }
        }

        protected override void Fill(LiveV v, int seat)
        {
            TricycleV m = v.tricycle; m.room = _room; m.rooms = Rooms; m.s = _s; m.len = Long[_room]; m.x = _x; m.lean = _lean; m.speed = _phase == Roll ? _speed : 0f; m.gap = Math.Max(0f, Gap);
            float all = Total(Rooms, 0f); m.done = _out ? 1f : Clamp(Total(_room, _s) / all, 0f, 1f); m.soup = Clamp(_soup / all, -1f, 1f);
            m.phase = _phase; m.side = _side; m.p = _phase == Roll ? 0f : P; m.fromX = _fromX; m.pullL = Pulled(Left); m.pullR = Pulled(Right); m.rub = _rub;
            m.pushes = _pushes; m.rings = _rings; m.leaps = _leaps; m.swaps = _swaps; m.bumps = _bumps; m.hit = _hit; m.things.AddRange(Things); m.look = _twins[_room];
            m.mine = _has[seat]; m.bare = seat == Possessed; if (Sees(seat)) m.twins = _twins[_room];
        }

        /// Voit-il les jumelles, au bout de ce couloir ? La lampe porte jusque-là ; le possédé n'en a pas besoin.
        private bool Sees(int seat) => (seat == Possessed || _has[seat] == Lamp) && _phase != Bend && _phase != Table && Long[_room] - _s < Seen;

        // ------------------------------------------------------------------ les robots

        public static float BotLag = 1f, BotFind = 0.9f, BotPush = 0.31f; public static int BotMix = 14, BotAsleep = 10, BotFaith = 92, BadNice = 40, BadShout = 55, BadEcho = 30;
        private sealed class Mind { public int room = -1, side, heard = -1, thing, mix, walls; public float wake, next, listen, ring = -1f, shout = -1f, push, mixed, lull = -1f, far; public bool bad, pull, rung; }
        private Mind[] _mind = new Mind[0]; private int _heard;

        /// Un robot met un moment à trouver sa commande, puis il fait de son mieux : il évite ce qu'il voit, va du côté qu'on lui a crié, et se trompe parfois.
        /// Le possédé tire du mauvais côté au dernier moment, oublie de pédaler, se tait quand il a la lampe, ou crie le mauvais côté.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Mind m = _mind[seat]; int job = _has[seat]; LiveInput Do(bool held = false, int act = -1) => new LiveInput(960f, 540f, held, act);
            if (m.room != _room)
            {
                m.room = _room; m.wake = T + F(0.4f, 1.4f) * BotFind; m.side = 0; m.thing = 0; m.pull = false; m.ring = m.shout = -1f; m.rung = false; m.listen = -1f; m.heard = _heard; m.bad = seat == Possessed && R.Next(100) >= BadNice;
                m.lull = m.bad ? T + F(1.5f, 4f) : -1f; m.far = F(2.4f, 4f);
            }
            if (_phase == Bend || _phase == Table) { m.wake = Math.Max(m.wake, T + 0.3f); return Do(); }
            Hear(seat, m); if (T < m.wake) return Do();
            int say = Shout(seat, m, job); if (say > 0) return Do(m.pull, say);
            if (job == Lamp) return Do(false, Bell(m) ? Ring : -1);
            if (job == Pedals)
            {
                bool lazy = m.bad && m.lull > 0f && T > m.lull && T < m.lull + 2.4f; if (lazy || _phase != Roll || T < m.push) return Do(); m.push = T + BotPush * F(0.8f, 1.25f); return Do(false, Push);
            }
            if (job != Left && job != Right) return Do();
            if (T >= m.next) { m.next = T + F(0.1f, 0.24f) * BotLag; float ahead = _x + _vx * (Wax(_room) ? 0.45f : 0.14f), aim = Aim(seat, m); m.pull = job == Left ? aim < ahead - 0.1f : aim > ahead + 0.1f; }
            return Do(m.pull);
        }

        /// Il écoute : où sont les jumelles, d'après ceux qui crient ? Celui qui s'est déjà trompé compte moins.
        private void Hear(int seat, Mind m)
        {
            if (m.heard != _heard) { m.heard = _heard; m.listen = T + F(0.3f, 0.8f) * BotLag; }
            bool again = m.walls != _walls; if (again) { m.walls = _walls; m.listen = T; m.side = 0; m.pull = false; m.wake = T + F(0.5f, 1.2f) * BotFind; }   // droit dans le mur : cette fois, tout le monde se met d'accord
            if (m.listen >= 0f && T >= m.listen)
            {
                m.listen = -1f; float l = 0f, r = 0f; for (int s = 0; s < N; s++) { float w = 1f / (1f + 2f * _lies[s]) * (s == seat ? 1.5f : 1f); if (_said[s] < 0) l += w; else if (_said[s] > 0) r += w; }
                if (l + r > 0f) { m.side = Math.Abs(l - r) < 0.01f ? _coin[_room] : l > r ? 1 : -1; if (!again && R.Next(100) >= BotFaith) m.side = -m.side; }
            }
            if (m.side == 0 && Long[_room] - _s < 6f) m.side = _coin[_room];   // personne n'a rien dit : à pile ou face
            if (seat == Possessed && !m.bad && _twins[_room] != 0 && Long[_room] - _s < 6f) m.side = -_twins[_room];
        }

        /// Crier où sont les jumelles : celui qui les voit. Le possédé peut crier l'inverse, même sans la lampe.
        private int Shout(int seat, Mind m, int job)
        {
            if (Last || _said[seat] != 0 || !Sees(seat)) return 0; if (seat != Possessed && job != Lamp) return 0;
            if (m.shout < 0f)
            {
                m.shout = T + F(0.4f, 1.1f) * BotLag; int k = R.Next(100); m.mix = job == Lamp ? (!m.bad ? 1 : k < BadShout ? -1 : 0) : m.bad && k < BadEcho ? -1 : 0;   // 1 : la vérité, -1 : l'inverse, 0 : il se tait
            }
            if (T < m.shout || m.mix == 0) return 0; return _twins[_room] * m.mix < 0 ? NotLeft : NotRight;
        }

        /// Sonner quand Salem dort en travers.
        private bool Bell(Mind m)
        {
            TricycleThingV cat = Things.FirstOrDefault(t => t.kind == Cat && !t.gone && t.s > _s); if (cat == null || cat.s - _s > Reach - 0.7f) return false;
            if (m.ring < 0f) m.ring = R.Next(100) < (m.bad ? 55 : BotAsleep) ? 9999f : T + F(0.25f, 0.9f) * BotLag; if (T < m.ring || m.rung) return false; m.rung = true; m.ring = -1f; m.rung = false; return true;
        }

        /// Où il voudrait être dans la largeur.
        private float Aim(int seat, Mind m)
        {
            TricycleThingV t = Things.Where(o => !o.gone && o.kind != Cat && o.s > _s - 0.25f && o.s - _s < 6.8f).OrderBy(o => o.s).FirstOrDefault(); float end = Long[_room] - EndS - _s;
            if (t != null)
            {
                float half = HalfOf(t.kind) + Wide + 0.08f, a = t.x - half, b = t.x + half; bool onLeft = a > -Edge + 0.04f, onRight = b < Edge - 0.04f; float to = _x + _vx * 0.4f;
                if (m.bad && t.s - _s < m.far) return t.x;   // il vise dedans
                int way = onLeft && !onRight ? -1 : onRight && !onLeft ? 1 : Math.Abs(to - t.x) > 0.1f ? (to < t.x ? -1 : 1) : m.side != 0 && end < 9f ? m.side : t.id % 2 * 2 - 1;
                if (m.thing != t.id) { m.thing = t.id; m.mixed = onLeft && onRight && R.Next(100) < BotMix * 2 || R.Next(100) < BotMix / 2 ? T + F(0.4f, 1f) : -1f; } if (T < m.mixed) way = -way;
                return way < 0 ? Math.Min(_x, Math.Max(-Edge + 0.06f, a - 0.06f)) : Math.Max(_x, Math.Min(Edge - 0.06f, b + 0.06f));
            }
            if (Last || m.side == 0 || end > 8f) return _x * 0.4f;
            if (m.bad && end < m.far) return _twins[_room] * 0.6f;
            return m.side * 0.56f;
        }
    }
}
