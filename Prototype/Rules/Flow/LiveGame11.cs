using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 11 (demande de Loïc du 24 décembre 2026, 13 h 20 : « Trouve-moi des références comme ça […] vas-y, lance tout ça ») :
    // Au Coin du Bois, clin d'œil au Projet Blair Witch. Le moteur commun est dans LiveGame.cs.
    // Refait le 26 décembre (Loïc : « il faut que les jeu soit amusant et facile à comprendre ») : la caméra passe toute seule d'un joueur à l'autre, un clic
    // suffit à se retourner. Plus de caméra à lancer, de nez filmé, ni de punition à recopier.

    // =================================================================================================== AU COIN DU BOIS

    /// Quelqu'un a crié un nom : « derrière toi ! ».
    [Serializable]
    public sealed class BoisCallV { public int serial, seat, to; public float at; }

    [Serializable]
    public sealed class BoisV
    {
        public float film, goal; public bool rolling;        // les secondes filmées, ce qu'il en faut ; la Maîtresse est dans le cadre, la bande tourne
        public int holder = -1, from = -1, to = -1; public float fly;   // qui tient la caméra (-1 : elle vole) ; de qui, vers qui elle vole, de 0 à 1
        public float fx = 960f, fy = 430f;                   // le milieu du cadre : toute la table voit où la lampe éclaire
        public int crack;                                    // monte à chaque « crac » : elle vient de s'arrêter derrière quelqu'un
        public float smoke;                                  // la fumée du feu penche : -1 à gauche, 1 à droite
        public List<int> poses = new List<int>();            // par siège : 0 assis, 1 retourné, 2 il a le tournis, 3 au coin
        public List<float> lefts = new List<float>();        // par siège : ce qu'il reste de cette pose, de 1 à 0
        public List<int> caught = new List<int>();           // par siège : combien de fois au coin
        public int scared, scaredBy = -1;                    // monte quand quelqu'un s'est retourné juste à temps ; qui
        public int punished, victim = -1;                    // monte quand elle envoie quelqu'un au coin ; qui
        public List<BoisCallV> calls = new List<BoisCallV>();
        // ce que ce joueur est seul à voir
        public bool she, bare; public float sx, sy, su; public int pose, dir = 1;   // la Maîtresse, si ma caméra peut la voir : où elle est, ce qu'elle fait, où elle en est ; bare : je la vois même sans caméra (le possédé)
        public int behind = -1;                              // je filme, et elle s'est arrêtée derrière cet ami-là
        public bool there;                                   // je me suis retourné, et elle est là
        public float claws;                                  // ses doigts entrent par les bords de mon écran, 0 à 1 : c'est la dernière chance de se retourner
    }

    /// Au Coin du Bois. La Maîtresse, une grande dame en brindilles, rôde derrière la table assise autour du feu. Il n'y a qu'une caméra, qui passe d'elle-même au
    /// suivant toutes les sept secondes, et seul celui qui la tient voit la Maîtresse. La bande n'avance que quand elle est dans le cadre ; toute la table voit le
    /// compteur. « Crac » : elle s'est arrêtée derrière quelqu'un. Celui qui filme dit son nom, l'autre clique, se retourne, et elle s'enfuit. Trop tard, et c'est
    /// le coin, avec un bonnet d'âne ; elle confisque aussi un bout du film. Se retourner pour rien donne le tournis quelques secondes.
    /// Celui qui filme ne voit jamais ce qu'il a dans le dos : si elle n'est nulle part, elle est derrière lui.
    /// Un secret, jamais dit : la fumée du feu penche du côté où elle n'est pas.
    /// Gestes : Turn (se retourner), Shout + siège (crier « derrière toi ! », pour qui n'a pas de micro).
    public sealed class LiveBois : LiveGame
    {
        public const int Turn = 1, Shout = 20;
        public const int Walk = 0, Peek = 1, Come = 2, Loom = 3, Point = 4, Flee = 5;   // ce qu'elle fait : elle court, guette derrière un arbre, arrive, se penche, montre le coin, s'enfuit
        public const int Sits = 0, Turned = 1, Dizzy = 2, Corner = 3;                    // ce que fait un joueur
        public const float FrameW = 560f, FrameH = 420f, EdgeX = 320f, WalkY = 392f, LoomY = 462f, LowY = 560f, Blind = 125f;   // LowY : le cadre ne descend pas plus bas, elle y est donc toujours en entier
        public static float Seconds = 50f, Film4 = 26f, Film3 = 23f, Fine = 5f, Keep = 7f, FlyTime = 0.7f, FrameSpeed = 1700f;
        public static float Patience = 4.2f, Haste = 0.7f, Breath = 0.9f, TurnTime = 1.4f, DizzyTime = 4f, CornerTime = 5f, Shy = 6f;
        public static float Dash = 560f, Rush = 620f, Run = 900f, PeekMin = 0.5f, PeekMax = 1f;

        /// Où est assis ce joueur ; les arbres sont entre les places.
        public static float PlaceX(int seats, int seat) => seats < 4 ? 420f + 540f * seat : 330f + 420f * seat;
        public static float TreeX(int seats, int tree) => seats < 4 ? 150f + 540f * tree : 120f + 420f * tree;

        private float _film, _fx = 960f, _fy = 430f, _since, _fly, _x, _y, _gx, _next, _began, _smoke, _seen; private bool _rolling;
        private int _holder, _from = -1, _to = -1, _she, _target = -1, _tree, _steps, _dir = 1, _crack, _scared, _scaredBy = -1, _punished, _victim = -1, _serial;
        private int[] _pose = new int[0], _caught = new int[0]; private float[] _until = new float[0], _shy = new float[0]; private bool[] _there = new bool[0];
        private readonly List<BoisCallV> _calls = new List<BoisCallV>();

        public override float Length => Seconds;
        public float NeedFilm => N < 4 ? Film3 : Film4;
        /// Pour les essais et les robots : la bande, qui tient la caméra, ce qu'elle fait, derrière qui, et ce que fait chaque joueur.
        public float Film => _film;
        public int Holder => _holder;
        public int She => _she;
        public int Target => _target;
        public float X => _x;
        public float Y => _y;
        public bool Rolling => _rolling;
        public int PoseOf(int seat) => _pose[seat];
        public int CaughtOf(int seat) => _caught[seat];
        private int Trees => N < 4 ? 4 : 5;
        private float PatienceNow => Patience - Haste * Clamp(T / Length, 0f, 1f);

        protected override void Setup()
        {
            _pose = new int[N]; _caught = new int[N]; _until = new float[N]; _shy = new float[N]; _there = new bool[N]; _hand = Enumerable.Range(0, N).Select(_ => new Hand()).ToArray(); _fault = new int[N];
            _holder = R.Next(N); _tree = R.Next(Trees); _x = TreeX(N, _tree); _y = WalkY; _she = Peek; _next = F(0.4f, 0.9f); _steps = 2;
        }

        // ------------------------------------------------------------------ les gestes

        protected override void Act(int seat, LiveInput i)
        {
            if (i.act == Turn)
            {
                // il filme et elle est dans son cadre : ce clic ne compte pas, elle n'est pas dans son dos
                if (_pose[seat] != Sits || seat == _holder && Sees()) return;
                bool there = _target == seat && (_she == Loom || _she == Come && Math.Abs(_x - PlaceX(N, seat)) < Blind);
                _pose[seat] = Turned; _until[seat] = T + TurnTime; _there[seat] = there; if (!there) { Blame(seat); return; }
                _scared++; _scaredBy = seat; _shy[seat] = T + Shy; RunAway(); return;
            }
            int to = i.act - Shout; if (to < 0 || to >= N || to == seat || _pose[seat] == Corner || !Bark(seat, Names[to].ToUpperInvariant() + ", DERRIÈRE TOI !")) return;
            _calls.Add(new BoisCallV { serial = ++_serial, seat = seat, to = to, at = T });
        }

        // ------------------------------------------------------------------ le temps passe

        protected override void Tick(float dt)
        {
            _calls.RemoveAll(c => T - c.at > BarkSeconds);
            MoveCamera(dt); MovePupils(); MoveShe(dt);
            _rolling = Sees(); if (_rolling) { _film += dt; _seen += dt; if (_film >= NeedFilm) { _film = NeedFilm; Finish(); } }
            _smoke += (Clamp((960f - _x) / 640f, -1f, 1f) - _smoke) * Math.Min(1f, dt * 3f);
        }

        /// La caméra suit la souris de celui qui la tient ; toutes les sept secondes, elle passe au suivant.
        private void MoveCamera(float dt)
        {
            if (_holder < 0) { _fly += dt / FlyTime; if (_fly < 1f) return; _holder = _to; _to = -1; _since = T; if (_pose[_holder] == Corner) Pass(); return; }
            float dx = In[_holder].x - _fx, dy = In[_holder].y - _fy, d = Len(dx, dy), k = d < 0.01f ? 0f : Math.Min(1f, FrameSpeed * dt / d);
            _fx = Clamp(_fx + dx * k, EdgeX, 1920f - EdgeX); _fy = Clamp(_fy + dy * k, 64f + FrameH / 2f, LowY);
            if (T - _since >= Keep) Pass();
        }

        /// Chacun son tour, autour du feu. Celui qui est au coin passe le sien.
        private void Pass()
        {
            for (int k = 1; k < N; k++) { int s = (_holder + k) % N; if (_pose[s] == Corner) continue; _from = _holder; _to = s; _holder = -1; _fly = 0f; return; }
        }

        private void MovePupils()
        {
            for (int s = 0; s < N; s++)
            {
                if (_pose[s] == Sits || T < _until[s]) continue;
                if (_pose[s] == Corner) _shy[s] = T + 2.5f;
                if (_pose[s] == Turned && !_there[s]) { _pose[s] = Dizzy; _until[s] = T + DizzyTime; } else _pose[s] = Sits;
            }
        }

        /// Elle est dans le dos de celui qui filme : sa caméra ne la voit pas.
        private bool AtBack => _holder >= 0 && Math.Abs(_x - PlaceX(N, _holder)) < Blind;
        private bool Sees() => _holder >= 0 && (_pose[_holder] == Sits || _pose[_holder] == Dizzy) && !AtBack && Math.Abs(_x - _fx) <= FrameW / 2f - 30f && Math.Abs(_y - _fy) <= FrameH / 2f - 20f;

        // ------------------------------------------------------------------ la Maîtresse

        private bool Go(float x, float y, float step)
        {
            float dx = x - _x, dy = y - _y, d = Len(dx, dy); if (Math.Abs(dx) > 1f) _dir = dx < 0f ? -1 : 1;
            if (d <= step) { _x = x; _y = y; return true; }
            _x += dx / d * step; _y += dy / d * step; return false;
        }

        private void MoveShe(float dt)
        {
            switch (_she)
            {
                case Walk: if (Go(_gx, WalkY, Dash * dt)) { _she = Peek; _next = T + F(PeekMin, PeekMax); } return;
                case Flee: if (Go(_gx, WalkY, Run * dt)) { _she = Peek; _next = T + F(PeekMin, PeekMax); _steps = 1 + R.Next(2); } return;
                case Peek: if (T < _next) return; if (--_steps > 0) Step_(); else Hunt(); return;
                case Come:
                    if (_pose[_target] == Turned || _pose[_target] == Corner) { Hunt(); return; }
                    if (Go(PlaceX(N, _target), LoomY, Rush * dt)) { _she = Loom; _began = T; _crack++; _seen = 0f; }
                    return;
                case Loom: if (T - _began >= PatienceNow) Punish(); return;
                default: if (T >= _next) RunAway(); return;
            }
        }

        /// Elle court jusqu'à l'arbre d'à côté.
        private void Step_()
        {
            int side = R.Next(2) == 0 ? -1 : 1; if (_tree + side < 0 || _tree + side >= Trees) side = -side;
            _tree += side; _gx = TreeX(N, _tree); _she = Walk; _target = -1;
        }

        /// Elle s'enfuit de l'autre côté du bois.
        private void RunAway()
        {
            _tree = _x > 960f ? R.Next(2) : Trees - 1 - R.Next(2); _gx = TreeX(N, _tree); _she = Flee; _target = -1;
        }

        /// Derrière qui ? N'importe qui, même le possédé : sinon la table le trouverait en comptant.
        private void Hunt()
        {
            List<int> free = Enumerable.Range(0, N).Where(s => T >= _shy[s] && _pose[s] != Corner && _pose[s] != Turned).ToList(); if (free.Count == 0) { _steps = 1; Step_(); return; }
            _target = free[R.Next(free.Count)]; _she = Come; _tree = Math.Min(Trees - 1, _target + R.Next(2));
        }

        private void Punish()
        {
            int s = _target; _pose[s] = Corner; _until[s] = T + CornerTime; _caught[s]++; _punished++; _victim = s; _film = Math.Max(0f, _film - Fine); _she = Point; _next = T + 1.3f;
            // elle était dans le cadre, et celui qui filme n'a rien dit
            if (_holder >= 0 && _holder != s && _seen > 1.2f && _calls.All(c => c.seat != _holder || c.to != s)) _fault[_holder]++;
            if (_holder == s) Pass();
        }

        /// N : les secondes filmées. M : combien de fois chacun est allé au coin (trois bits par siège).
        public override LiveResult Result => new LiveResult { Level = _film >= NeedFilm ? 2 : _film >= NeedFilm / 2f ? 1 : 0, N = (int)_film, M = Enumerable.Range(0, N).Sum(s => Math.Min(7, _caught[s]) << (3 * s)) };

        protected override void Fill(LiveV v, int seat)
        {
            BoisV m = v.bois; bool mine = _holder == seat, bad = seat == Possessed;
            m.film = _film; m.goal = NeedFilm; m.rolling = _rolling; m.holder = _holder; m.fx = _fx; m.fy = _fy; m.from = _from; m.to = _to; m.fly = _holder >= 0 ? 1f : Clamp(_fly, 0f, 1f);
            m.crack = _crack; m.smoke = _smoke; m.poses.AddRange(_pose); m.caught.AddRange(_caught); m.calls.AddRange(_calls); m.scared = _scared; m.scaredBy = _scaredBy; m.punished = _punished; m.victim = _victim;
            for (int s = 0; s < N; s++) m.lefts.Add(_pose[s] == Sits ? 0f : Clamp((_until[s] - T) / (_pose[s] == Turned ? TurnTime : _pose[s] == Dizzy ? DizzyTime : CornerTime), 0f, 1f));
            m.she = bad || mine && !AtBack; m.bare = bad;
            if (m.she) { m.sx = _x; m.sy = _y; m.pose = _she; m.dir = _dir; m.su = _she == Loom ? Clamp((T - _began) / PatienceNow, 0f, 1f) : 0f; if (mine && _she == Loom && _target != seat && Sees()) m.behind = _target; }
            m.there = _pose[seat] == Turned && _there[seat];
            if (_target == seat && _she == Loom) m.claws = Clamp(1f - (PatienceNow - (T - _began)) / Breath, 0f, 1f);
        }

        // ------------------------------------------------------------------ les robots

        public static float BotLag = 1f, BotSpeed = 760f, BotLost = 1.2f; public static int BotObey = 92, BotDoubt = 15, BotReflex = 40, BotJump = 5, BotNice = 35, BotMeddle = 25, BotSave = 55, BotGrudge = 2;
        private sealed class Hand { public float x = 960f, y = 430f, lost, react = 99f, turnAt = -1f, since = -1f; public int crack = -1, claws = -1, heard, mode, jump = -1; }
        private Hand[] _hand = new Hand[0]; private int[] _fault = new int[0];

        /// Quelqu'un s'est retourné pour rien : la faute de celui qui l'a crié.
        private void Blame(int seat) { BoisCallV c = _calls.LastOrDefault(k => k.to == seat && T - k.at < 2.4f); if (c != null) _fault[c.seat]++; }

        /// Un robot suit la Maîtresse dans son cadre et crie le nom de celui derrière qui elle s'arrête ; s'il ne la voit plus nulle part, il se retourne.
        /// Sans caméra, il se retourne quand celui qui filme crie son nom, et parfois quand il voit les doigts. Le possédé filme à côté, se tait, ou crie un autre nom.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Hand h = _hand[seat]; bool bad = seat == Possessed, films = _holder == seat; var hand = new LiveInput(h.x, h.y); LiveInput Do(int act) { hand.act = act; return hand; }
            if (_pose[seat] == Corner) { h.turnAt = -1f; return hand; }
            Listen(seat, h, bad); if (h.turnAt >= 0f && T >= h.turnAt) { h.turnAt = -1f; return Do(Turn); }
            if (films && h.since != _since) { h.since = _since; h.lost = 0f; h.x = _fx; h.y = _fy; h.mode = !bad || R.Next(100) < BotNice ? 0 : 1 + R.Next(3); if (_she == Loom) h.react = F(0.5f, 1.1f) * BotLag; }   // 1 : il se tait ; 2 : il crie un autre nom ; 3 : il filme à côté
            // « crac » : elle s'est arrêtée derrière quelqu'un
            if (_she == Loom && h.crack != _crack)
            {
                h.crack = _crack; bool me = _target == seat; h.react = films ? F(0.45f, 1.1f) * BotLag : bad && !me && R.Next(100) < BotMeddle ? F(0.8f, 1.6f) * BotLag : 99f;
                if (bad && me && R.Next(100) < BotSave) h.turnAt = T + F(0.8f, 2f) * BotLag;   // le possédé sait qu'elle est dans son dos : une fois sur deux, il se laisse prendre
            }
            if (!films) { if (bad && _she == Loom && h.react < 90f && (h.react -= dt) <= 0f) { h.react = 99f; int who = Other(seat, _target); if (who >= 0) return Do(Shout + who); } return hand; }

            bool sees = Sees(); float wantX = h.mode == 3 ? _x < 960f ? _x + 620f : _x - 620f : _x, dx = wantX - h.x, dy = _y + 10f - h.y, d = Len(dx, dy), step = BotSpeed * dt; if (d > step) { dx *= step / d; dy *= step / d; }
            hand.x = h.x = Clamp(h.x + dx, EdgeX, 1920f - EdgeX); hand.y = h.y = Clamp(h.y + dy, 274f, LowY);
            if (sees && _she == Loom && h.mode != 3 && h.react < 90f && (h.react -= dt) <= 0f)
            {
                h.react = 99f; if (h.mode == 1) return hand;                                      // il l'a vue, et il se tait
                int who = h.mode == 2 ? Other(seat, _target) : _target; if (who >= 0) return Do(Shout + who);
            }
            // il croit la voir s'arrêter, et il crie trop vite
            if (sees && !bad && _she == Peek && h.jump != _crack && F() < BotJump / 100f * dt) { h.jump = _crack; int near = Enumerable.Range(0, N).OrderBy(s => Math.Abs(PlaceX(N, s) - _x)).First(); if (near != seat) return Do(Shout + near); }
            // nulle part : elle est derrière lui
            h.lost = AtBack ? h.lost + dt : 0f; if (!bad && h.lost > BotLost * BotLag) { h.lost = 0f; return Do(Turn); }
            return hand;
        }

        /// Ce qu'il entend et ce qu'il voit au bord de son écran.
        private void Listen(int seat, Hand h, bool bad)
        {
            foreach (BoisCallV c in _calls)
            {
                if (c.serial <= h.heard) continue; h.heard = c.serial; if (c.to != seat || bad || h.turnAt >= 0f) continue;
                bool films = c.seat == _holder || _holder < 0 && c.seat == _from; int trust = !films ? BotDoubt : _fault[c.seat] >= BotGrudge ? 35 : BotObey;
                if (R.Next(100) < trust) h.turnAt = T + F(0.35f, 0.9f) * BotLag;
            }
            if (bad || _target != seat || _she != Loom || h.claws == _crack || PatienceNow - (T - _began) > Breath) return;
            h.claws = _crack; if (R.Next(100) < BotReflex) h.turnAt = Math.Min(h.turnAt < 0f ? 1e6f : h.turnAt, T + F(0.35f, 0.7f));
        }

        /// Quelqu'un d'autre que lui et que celui-là, assis tranquille.
        private int Other(int seat, int but)
        {
            List<int> free = Enumerable.Range(0, N).Where(s => s != seat && s != but && _pose[s] == Sits).ToList(); return free.Count == 0 ? -1 : free[R.Next(free.Count)];
        }
    }
}
