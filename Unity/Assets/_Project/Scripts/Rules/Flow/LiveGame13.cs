using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 13 (demande de Loïc du 24 décembre 2026, 13 h 20 : « Trouve-moi des références comme ça […] vas-y, lance tout ça ») :
    // Pas Très Brillant, clin d'œil à Shining, refait en simple le 26 décembre (« il faut que les jeu soit amusant et facile à comprendre »).
    // Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== PAS TRÈS BRILLANT

    /// Une chose en travers du couloir. kind : 0 le chariot à linge, 1 le plateau du room-service, 2 Salem, qui dort sur deux voies. gone : renversée, ou partie.
    [Serializable]
    public sealed class TricycleThingV { public int id, kind; public float s, x; public bool gone; }

    [Serializable]
    public sealed class TricycleV
    {
        public int room, rooms;                              // le couloir où on roule, et combien il y en a
        public float s, len, x, lean, speed, gap;            // jusqu'où, et la longueur de ce couloir ; où dans la largeur (-1 à 1) ; le guidon (-1 à 1) ; la vitesse ; ce qu'il reste entre la soupe et la roue arrière
        public float done, soup;                             // de l'ascenseur (0) à la sortie (1) : le tricycle, et la soupe
        public int phase, side; public float p, fromX;       // 0 on roule, 1 un virage, 2 le mauvais couloir, 3 le mur du fond, 4 arrêté net ; de quel côté ; où en est ce moment, de 0 à 1 ; où on était dans la largeur en arrivant au virage
        public int way;                                      // de quel côté tourner au bout : la flèche (-1 à gauche, 1 à droite ; 0 : la sortie, tout droit). Les jumelles sont de l'autre
        public int lefts, rights, pushes;                    // montent à chaque coup de guidon à gauche, à droite, et à chaque coup de pédale : on ne dit jamais qui
        public int foot;                                     // la pédale qui attend : 0 la gauche, 1 la droite
        public int rubs, rub;                                // monte quand on frotte le mur ; lequel (-1, 1)
        public int swaps;                                    // monte quand les commandes changent de pattes
        public int bumps, hit = -1;                          // monte à chaque choc ; dans quoi : 0 à 2 une chose, 3 le mur du fond, 4 le dîner des jumelles
        public List<TricycleThingV> things = new List<TricycleThingV>();
        public int mine = -1;                                // ma commande, que je suis seul à savoir : 0 la gauche, 1 la droite, 2 la pédale gauche, 3 la pédale droite, 4 les deux pédales
    }

    /// Pas Très Brillant. L'ascenseur de l'hôtel a débordé : une vague de soupe à la tomate descend le couloir, et il ne reste qu'un tricycle pour tout le monde.
    /// « Fuyez la soupe : chacun tient une commande du tricycle. » L'un tient la poignée gauche, un autre la droite, les deux derniers une pédale chacun ; à trois, le même
    /// a les deux pédales. Un seul geste, le clic : une voie à gauche, une voie à droite, ou un coup de pédale. La pédale qui attend est allumée ; cliquer un peu trop tôt
    /// ne perd rien. Ce qui barre la route se voit de loin. Au bout, une flèche dit de quel côté tourner : de l'autre, deux anges jumelles ont mis la table, et ne laissent
    /// plus partir personne. À chaque virage, les commandes changent de pattes : qui pédalait tient le guidon.
    /// La commande dont on se sert s'allume pour tout le monde, mais on ne voit jamais qui la tient. Le possédé clique au mauvais moment, ou pédale mollement.
    /// Un secret, jamais dit : au fond du couloir, le portrait regarde du côté des jumelles.
    public sealed class LiveTricycle : LiveGame
    {
        public const int Left = 0, Right = 1, LeftFoot = 2, RightFoot = 3, BothFeet = 4;
        /// Le seul geste : se servir de sa commande.
        public const int Use = 1;
        public const int Cart = 0, Tray = 1, Cat = 2;
        public const int Roll = 0, Bend = 1, Table = 2, Wall = 3, Stuck = 4;
        /// La longueur de chaque couloir (la largeur fait 2). Le dernier mène dehors. Toujours un multiple de 4, plus 1 : le papier peint des murs se répète tous les 4, et tombe juste dans les coins.
        public static float[] Long = { 17f, 25f, 25f, 29f, 29f };
        /// Ce qui barre chaque couloir, rangée par rangée : 1 une voie sur trois, 2 deux voies, 3 Salem, couché sur deux voies.
        public static int[][] Rows = { new[] { 1 }, new[] { 1, 1, 1 }, new[] { 1, 3, 1 }, new[] { 2, 1, 3, 1 }, new[] { 1, 2, 3, 1, 2 } };
        public static int Half = 3, Aimed = 80;
        /// Seconds : la soupe est arrivée à la sortie bien avant. Back : son retard au départ ; Late : quand elle arrive à la sortie ; Far : jamais plus loin derrière.
        public static float Seconds = 62f, Back = 13f, Late = 56f, Far = 16f;
        /// Le temps de comprendre qui tient quoi : dans le premier couloir, la soupe ne nous avale pas avant Mercy secondes ; elle reste à Close derrière.
        public static float Mercy = 22f, Close = 2.5f;
        /// Kick : ce que donne un coup de pédale. Beat : jamais deux coups plus serrés. Early : un clic en avance compte encore. Wait : si l'autre pédale ne vient pas, la même remonte toute seule.
        public static float Top = 3.6f, Kick = 0.4f, Drag = 0.42f, Beat = 0.13f, Early = 0.35f, Wait = 0.3f;
        /// Sans personne aux pédales, il roule quand même un peu ; à trois, beaucoup plus : un seul joueur a les deux pédales, et il ne doit pas pouvoir tout arrêter.
        public static float Idle = 0.6f, IdleThree = 1.7f;
        public static float BendTime = 0.9f, TableTime = 2.8f, WallTime = 1.4f, StuckTime = 0.9f;
        /// Où commence et où finit un couloir ; à quel point il faut être sur le côté pour prendre le virage ; l'écart entre deux voies ; la moitié du tricycle.
        public const float StartS = 1.6f, EndS = 1.3f, Side = 0.28f, Lane = 0.58f, Wide = 0.16f;
        public static float HalfOf(int kind) => kind == Cart ? 0.32f : kind == Tray ? 0.22f : 0.62f;
        /// Un couloir sur deux est en parquet.
        public static bool Wax(int room) => room % 2 == 1;

        private readonly List<TricycleThingV>[] _rooms = Enumerable.Range(0, 5).Select(_ => new List<TricycleThingV>()).ToArray(); private readonly int[] _way = new int[5];
        private int[] _has = new int[0], _faults = new int[0]; private float[] _turnAt = new float[0]; private readonly float[] _early = { -9f, -9f };
        private int _room, _phase, _side, _lane, _was, _last = -1, _lefts, _rights, _pushes, _foot, _rubs, _rub, _swaps, _bumps, _hit = -1, _tables; private bool _out;
        private float _s = StartS, _x, _lean, _speed = 1.8f, _phaseAt, _phaseFor = 1f, _fromX, _soup = -Back, _pushAt = -9f, _lastAt = -9f;

        public override float Length => Seconds;
        public static int Rooms => Long.Length;
        /// Pour les essais et les robots.
        public int Room => _room;
        public int Phase => _phase;
        public float S => _s;
        public float X => _x;
        public int LaneNow => _lane;
        public float Speed => _speed;
        public float Gap => Total(_room, _s) - _soup;
        public bool Escaped => _out;
        public int CommandOf(int seat) => _has[seat];
        public int WayOf(int room) => _way[room];
        public int FaultsOf(int seat) => _faults[seat];
        public int Tables => _tables;
        public int Bumps => _bumps;
        public int Foot => _foot;
        public List<TricycleThingV> Things => _rooms[_room];
        private bool Last => _room == Rooms - 1;
        private static float Total(int room, float s) { for (int k = 0; k < room; k++) s += Long[k]; return s; }

        protected override void Setup()
        {
            _has = Enumerable.Repeat(-1, N).ToArray(); _faults = new int[N]; _turnAt = Enumerable.Repeat(-9f, N).ToArray(); _mind = Enumerable.Range(0, N).Select(_ => new Mind()).ToArray(); int id = 0;
            for (int k = 0; k < Rooms; k++)
            {
                _way[k] = k == Rooms - 1 ? 0 : R.Next(2) * 2 - 1; if (k > 1 && _way[k] != 0 && _way[k] == _way[k - 1] && _way[k] == _way[k - 2]) _way[k] = -_way[k];
                int[] rows = Rows[k]; float from = k == 0 ? 9.5f : 7.5f, to = Long[k] - (k == Rooms - 1 ? 4f : 6.5f), step = rows.Length > 1 ? (to - from) / (rows.Length - 1) : 0f; int lane = 0;   // lane : où l'on serait en bougeant le moins possible
                for (int i = 0; i < rows.Length; i++)
                {
                    float s = from + step * i + F(-0.25f, 0.25f); int at = k == 0 || R.Next(100) < Aimed ? lane : R.Next(3) - 1;   // presque toujours en plein sur la route : il faut bouger
                    void Put(int kind, float x) => _rooms[k].Add(new TricycleThingV { id = ++id, kind = kind, s = s, x = x });
                    if (rows[i] == 3) { int side = at != 0 ? at : R.Next(2) * 2 - 1; Put(Cat, side * Lane * 0.5f); lane = -side; }
                    else if (rows[i] == 2) { int free = at; while (free == at) free = R.Next(3) - 1; int kind = R.Next(2); for (int l = -1; l <= 1; l++) if (l != free) { Put(kind, l * Lane); kind = 1 - kind; } lane = free; }
                    else { Put(R.Next(2), at * Lane); if (at == lane) lane = lane != 0 ? 0 : R.Next(2) * 2 - 1; }
                }
            }
            Deal();
        }

        /// Chacun reçoit une commande. Au virage, qui tenait le guidon passe aux pédales, et qui pédalait tient le guidon ; à trois, personne ne garde la sienne.
        private void Deal()
        {
            int[] before = (int[])_has.Clone(); List<int> jobs = N == 3 ? new List<int> { Left, Right, BothFeet } : new List<int> { Left, Right, LeftFoot, RightFoot }; while (jobs.Count < N) jobs.Add(BothFeet);
            for (int k = 0; k < 200; k++)
            {
                R.Shuffle(jobs); for (int s = 0; s < N; s++) _has[s] = jobs[s];
                if (Enumerable.Range(0, N).All(s => before[s] < 0 || (N == 4 ? _has[s] < LeftFoot != before[s] < LeftFoot : _has[s] != before[s]))) break;
            }
            _swaps++; _early[0] = _early[1] = -9f;
        }

        // ------------------------------------------------------------------ les gestes

        protected override void Act(int seat, LiveInput i)
        {
            int job = _has[seat]; if (i.act != Use || _phase != Roll || job < 0) return;
            if (job == Left || job == Right) Steer(seat, job == Left ? -1 : 1); else { _early[job == BothFeet ? _foot : job - LeftFoot] = T; Feet(); }
        }

        /// Une voie de ce côté. Déjà contre le mur, on frotte, et c'est tout. Un double clic nerveux ne compte qu'une fois.
        private void Steer(int seat, int way)
        {
            if (T - _turnAt[seat] < 0.12f) return; _turnAt[seat] = T; if (way < 0) _lefts++; else _rights++;
            if (Math.Abs(_lane + way) > 1) { _rub = way; _rubs++; return; }
            _was = _lane; _lane += way; _last = seat; _lastAt = T;
        }

        /// La pédale qui attend descend dès qu'on la demande, ou dès que vient son tour si on l'a demandée un peu trop tôt. Si l'autre ne vient pas, la même finit par remonter.
        private void Feet()
        {
            if (T - _pushAt < Beat) return;
            for (int k = 0; k < 2; k++)
            {
                if (T - _early[k] > Early || _foot != k && T - _pushAt < Wait) continue;
                _early[k] = -9f; _foot = 1 - k; _pushAt = T; _pushes++; _speed = Math.Min(Top, _speed + Kick); return;
            }
        }

        // ------------------------------------------------------------------ le temps passe

        private void Enter(int phase, float time) { _phase = phase; _phaseAt = T; _phaseFor = time; }
        private float P => Clamp((T - _phaseAt) / _phaseFor, 0f, 1f);

        protected override void Tick(float dt)
        {
            // la soupe : lente d'abord, puis de plus en plus vite ; jamais trop loin derrière
            float all = Total(Rooms, 0f), pace = (all + Back) / Late; _soup = Math.Max(_soup + pace * (0.72f + 0.56f * Math.Min(1f, T / Late)) * dt, Total(_room, _s) - Far);
            if (_room == 0 && T < Mercy) _soup = Math.Min(_soup, Total(_room, _s) - Close);
            if (Gap <= 0f) { Finish(); return; }
            if (_phase == Wall) { float p = P; _s = p < 0.16f ? Long[_room] - EndS + (EndS + 0.5f) * p / 0.16f : Long[_room] + 0.5f - 4.2f * Smooth((p - 0.16f) / 0.84f); }
            if (_phase != Roll) { if (T - _phaseAt < _phaseFor) return; _speed = _phase == Bend ? 2.4f : 1.4f; _phase = Roll; }
            Feet(); Drive(dt);
        }

        private static float Smooth(float u) { u = Clamp(u, 0f, 1f); return u * u * (3f - 2f * u); }

        private bool Blocks(TricycleThingV t, float x) => Math.Abs(x - t.x) < HalfOf(t.kind) + Wide;

        private void Drive(float dt)
        {
            _speed += ((N == 3 ? IdleThree : Idle) - _speed) * Drag * dt; float off = _lane * Lane - _x; _x += off * Math.Min(1f, dt * 8f); _lean = Clamp(off / Lane, -1f, 1f); _s += _speed * dt;
            foreach (TricycleThingV t in Things)
            {
                if (t.gone || _s + 0.35f < t.s - 0.2f || _s > t.s + 0.25f || !Blocks(t, _x)) continue;
                // à qui la faute : on était sur une voie libre, et quelqu'un a tourné juste devant
                if (_last >= 0 && T - _lastAt < 1.6f && Blocks(t, _lane * Lane) && !Things.Any(o => !o.gone && Math.Abs(o.s - t.s) < 0.6f && Blocks(o, _was * Lane))) _faults[_last]++;
                t.gone = true; Crash(t.kind); _speed = 0f; Enter(Stuck, StuckTime); return;
            }
            if (Last) { if (_s >= Long[_room] - 0.4f) { _out = true; Finish(); } return; }
            if (_s < Long[_room] - EndS) return;
            if (Math.Abs(_x) < Side) { Crash(3); _speed = 0f; _lane = _was = 0; _last = -1; Enter(Wall, WallTime); Deal(); return; }
            Turn(_x < 0f ? -1 : 1);
        }

        private void Crash(int into) { _bumps++; _hit = into; }

        /// Le virage. Du côté de la flèche, on file ; de l'autre, les jumelles ont mis la table, et il faut faire demi-tour. Les commandes changent de pattes dans les deux cas.
        private void Turn(int side)
        {
            bool wrong = side != _way[_room]; _side = side; _fromX = _x; if (wrong) { _tables++; Crash(4); if (_last >= 0 && T - _lastAt < 4f) _faults[_last]++; }
            _room++; _s = StartS; _x = 0.2f * (wrong ? -side : side); _lane = _was = 0; _last = -1; _lean = 0f; Enter(wrong ? Table : Bend, wrong ? TableTime : BendTime); Deal();
        }

        /// N : les couloirs passés. M : les dîners chez les jumelles (trois bits), les autres chocs (quatre bits), puis, par siège, les chocs juste après son coup de guidon (deux bits).
        public override LiveResult Result
        {
            get
            {
                int n = _out ? Rooms : _room, m = Math.Min(7, _tables) | Math.Min(15, _bumps - _tables) << 3; for (int s = 0; s < Math.Min(4, N); s++) m |= Math.Min(3, _faults[s]) << (7 + 2 * s);
                return new LiveResult { Level = _out ? 2 : n >= Half ? 1 : 0, N = n, M = m };
            }
        }

        protected override void Fill(LiveV v, int seat)
        {
            TricycleV m = v.tricycle; m.room = _room; m.rooms = Rooms; m.s = _s; m.len = Long[_room]; m.x = _x; m.lean = _lean; m.speed = _phase == Roll ? _speed : 0f; m.gap = Math.Max(0f, Gap);
            float all = Total(Rooms, 0f); m.done = _out ? 1f : Clamp(Total(_room, _s) / all, 0f, 1f); m.soup = Clamp(_soup / all, -1f, 1f);
            m.phase = _phase; m.side = _side; m.p = _phase == Roll ? 0f : P; m.fromX = _fromX; m.way = _way[_room]; m.lefts = _lefts; m.rights = _rights; m.pushes = _pushes; m.foot = _foot; m.rubs = _rubs; m.rub = _rub;
            m.swaps = _swaps; m.bumps = _bumps; m.hit = _hit; m.things.AddRange(Things); m.mine = _has[seat];
        }

        // ------------------------------------------------------------------ les robots

        public static float BotLag = 1f, BotFind = 1.1f, BotPush = 0.5f; public static int BotAgree = 80, BotAsleep = 8, BadNice = 40;
        private sealed class Mind { public int room = -1, row = -1, side, job = -1; public float wake, next = -9f, click = -1f, push, far; public bool bad, asleep; }
        private Mind[] _mind = new Mind[0]; private readonly Dictionary<int, int> _coin = new Dictionary<int, int>();

        /// Un robot met un moment à trouver sa commande, puis il fait de son mieux : il tourne si la route est barrée et qu'une voie est libre de son côté, et pédale à son rythme.
        /// Deux robots peuvent tourner en même temps, chacun de son côté : on reste au milieu. Le possédé tourne juste devant ce qui barre la route, ou pédale mollement.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Mind m = _mind[seat]; int job = _has[seat]; LiveInput Do(int act = -1) => new LiveInput(960f, 540f, false, act);
            if (m.room != _room || m.job != job) { m.room = _room; m.job = job; m.wake = T + F(0.5f, 1.6f) * BotFind; m.row = -1; m.click = -1f; m.bad = seat == Possessed && R.Next(100) >= BadNice; m.far = F(1.3f, 2.4f); }
            if (_phase == Bend || _phase == Table) { m.wake = Math.Max(m.wake, T + 0.4f); return Do(); }
            if (T < m.wake || _phase != Roll) return Do();
            if (job >= LeftFoot) { if (T < m.push) return Do(); m.push = T + (m.bad ? F(0.9f, 1.7f) : BotPush * F(0.75f, 1.35f) * (job == BothFeet ? 0.6f : 1f)); return Do(Use); }
            if (job < 0 || T < m.next) return Do(); int way = job == Left ? -1 : 1; if (Math.Abs(_lane + way) > 1) return Do();
            TricycleThingV t = Things.Where(o => !o.gone && o.s > _s - 0.2f).OrderBy(o => o.s).FirstOrDefault(); float ahead = t != null ? t.s - _s : 99f, end = Long[_room] - EndS - _s; bool row = t != null && ahead < 7.5f;
            int id = row ? t.id : -2 - _room; if (id != m.row) { m.row = id; m.asleep = R.Next(100) < BotAsleep; if (!_coin.ContainsKey(id)) _coin[id] = R.Next(2) * 2 - 1; m.side = R.Next(100) < BotAgree ? _coin[id] : -_coin[id]; m.click = -1f; }
            bool Free(int lane) => !row || !Things.Any(o => !o.gone && Math.Abs(o.s - t.s) < 0.6f && Blocks(o, lane * Lane));
            bool go;
            if (m.bad) go = row ? ahead < m.far && ahead > 0.5f && Free(_lane) && !Free(_lane + way) : !Last && end < m.far && _lane == _way[_room];   // au dernier moment, là où il ne faut pas
            else if (row) { int aim = Free(_lane) ? _lane : Free(0) ? 0 : Free(m.side) ? m.side : -m.side; go = (aim - _lane) * way > 0 && (!m.asleep || ahead < 2.2f); }
            else go = !Last && end < 9f && _way[_room] == way && _lane != way && (!m.asleep || end < 2.5f);
            if (!go) { m.click = -1f; return Do(); }
            if (m.click < 0f) m.click = T + (m.bad ? 0f : F(0.2f, 0.75f) * BotLag); if (T < m.click) return Do(); m.click = -1f; m.next = T + F(0.3f, 0.45f); if (m.bad) m.far = -1f; return Do(Use);   // une seule bêtise par couloir : deux, et tout le monde le voit
        }
    }
}
