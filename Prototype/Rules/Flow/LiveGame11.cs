using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 11 (demande de Loïc du 24 décembre 2026, 13 h 20 : « Trouve-moi des références comme ça […] vas-y, lance tout ça ») :
    // Au Coin du Bois, clin d'œil au Projet Blair Witch. Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== AU COIN DU BOIS

    /// Quelqu'un a crié un nom : « derrière toi ! ».
    [Serializable]
    public sealed class BoisCallV { public int serial, seat, to; public float at; }

    [Serializable]
    public sealed class BoisV
    {
        public float film, goal; public bool rolling;        // les secondes filmées, ce qu'il en faut ; la Maîtresse est dans le cadre, la bande tourne
        public int holder = -1; public float paws;           // qui tient la caméra (-1 : elle vole) ; 0 à 1 : depuis combien de temps, avant qu'elle se retourne vers son nez
        public bool selfie;                                  // la caméra ne filme plus que le nez de celui qui la tient : la bande ne tourne plus
        public float fx = 960f, fy = 430f;                   // le milieu du cadre : toute la table voit où la lampe éclaire
        public int from = -1, to = -1; public float fly;     // la caméra vole : de qui, vers qui (-1 : elle est par terre), 0 à 1
        public int crack;                                    // monte à chaque « crac » : elle vient de s'arrêter derrière quelqu'un
        public float smoke;                                  // la fumée du feu penche : -1 à gauche, 1 à droite
        public List<int> poses = new List<int>();            // par siège : 0 assis, 1 retourné, 2 il a le tournis, 3 au coin
        public List<float> lefts = new List<float>();        // par siège : ce qu'il reste de cette pose, de 1 à 0 ; au coin, ce qu'il reste à copier
        public List<int> caught = new List<int>();           // par siège : combien de fois au coin
        public int scared, scaredBy = -1;                    // monte quand quelqu'un s'est retourné juste à temps ; qui
        public int punished, victim = -1;                    // monte quand elle envoie quelqu'un au coin ; qui
        public List<BoisCallV> calls = new List<BoisCallV>();
        // ce que ce joueur est seul à voir
        public bool she, bare; public float sx, sy, su; public int pose, dir = 1;   // la Maîtresse, si ma caméra peut la voir : où elle est, ce qu'elle fait, où elle en est ; bare : je la vois même sans caméra (le possédé)
        public bool behind;                                  // je me suis retourné, ou la caméra me montre mon nez : elle est là
        public float claws;                                  // ses doigts entrent par les bords de mon écran, 0 à 1 : c'est la dernière chance de se retourner
    }

    /// Au Coin du Bois. La Maîtresse, une grande dame en brindilles, rôde derrière la table assise autour du feu. Il n'y a qu'une caméra, et seul celui qui la
    /// tient voit la Maîtresse, dans son cadre. La bande n'avance que quand elle est dedans, et toute la table voit le compteur. « Crac » : elle s'est arrêtée
    /// derrière quelqu'un. Celui qui filme crie son nom, l'autre se retourne, elle s'enfuit. Trop tard, et c'est le coin, avec un bonnet d'âne ; elle confisque
    /// aussi un bout du film. Se retourner pour rien donne le tournis, et elle aime ça.
    /// Celui qui filme ne voit jamais ce qu'il a dans le dos : si elle n'est nulle part, elle est derrière lui. Qu'il lance la caméra, et se retourne.
    /// Un secret, jamais dit : la fumée du feu penche du côté où elle n'est pas.
    /// Gestes : Turn (se retourner ; au coin, copier une lettre de sa punition), Throw + siège (lancer la caméra), Shout + siège (crier « derrière toi ! »).
    public sealed class LiveBois : LiveGame
    {
        public const int Turn = 1, Throw = 10, Shout = 20;
        public const int Walk = 0, Peek = 1, Come = 2, Loom = 3, Point = 4, Flee = 5;   // ce qu'elle fait : elle court, guette derrière un arbre, arrive, se penche, montre le coin, s'enfuit
        public const int Sits = 0, Turned = 1, Dizzy = 2, Corner = 3;                    // ce que fait un joueur
        public const float FrameW = 560f, FrameH = 420f, EdgeX = 320f, WalkY = 392f, LoomY = 462f, PlaceY = 700f, Blind = 125f;
        public static float Seconds = 60f, Film4 = 26f, Film3 = 23f, Fine = 3f, Paws = 9f, Drop = 4f, FlyTime = 0.55f, FrameSpeed = 1700f;
        public static float Patience = 3.7f, Haste = 0.7f, Breath = 0.9f, TurnTime = 1.4f, DizzyTime = 5f, CornerTime = 7f, Letters = 36f, Shy = 8f, Again = 0.35f;
        public static float Dash = 560f, Rush = 620f, Run = 900f, PeekMin = 0.5f, PeekMax = 1f; public static int HolderTaste = 60, DizzyTaste = 250;

        /// Où est assis ce joueur ; les arbres sont entre les places.
        public static float PlaceX(int seats, int seat) => seats < 4 ? 420f + 540f * seat : 330f + 420f * seat;
        public static float TreeX(int seats, int tree) => seats < 4 ? 150f + 540f * tree : 120f + 420f * tree;

        private float _film, _fx = 960f, _fy = 430f, _since, _fly, _x, _y, _gx, _next, _began, _smoke; private bool _selfie, _rolling;
        private int _holder, _from = -1, _to = -1, _she, _target = -1, _tree, _steps, _dir = 1, _crack, _scared, _scaredBy = -1, _punished, _victim = -1, _serial;
        private int[] _pose = new int[0], _caught = new int[0]; private float[] _until = new float[0], _ink = new float[0], _shy = new float[0], _wrote = new float[0], _threw = new float[0]; private bool[] _behind = new bool[0];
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
        public bool Selfie => _selfie;
        public bool Rolling => _rolling;
        public int PoseOf(int seat) => _pose[seat];
        public int CaughtOf(int seat) => _caught[seat];
        private int Trees => N < 4 ? 4 : 5;
        private float PatienceNow => Patience - Haste * Clamp(T / Length, 0f, 1f);

        protected override void Setup()
        {
            _pose = new int[N]; _caught = new int[N]; _until = new float[N]; _ink = new float[N]; _shy = new float[N]; _wrote = new float[N]; _threw = Enumerable.Repeat(-9f, N).ToArray(); _behind = new bool[N]; _hand = Enumerable.Range(0, N).Select(_ => new Hand()).ToArray(); _fault = new int[N];
            _holder = R.Next(N); _tree = R.Next(Trees); _x = TreeX(N, _tree); _y = WalkY; _she = Peek; _next = F(0.4f, 0.9f); _steps = 2;
        }

        // ------------------------------------------------------------------ les gestes

        protected override void Act(int seat, LiveInput i)
        {
            if (i.act == Turn)
            {
                // au coin, chaque clic copie une lettre de plus
                if (_pose[seat] == Corner) { if (T - _wrote[seat] >= 0.12f) { _wrote[seat] = T; _ink[seat] += 1f / Letters; } return; }
                if (_pose[seat] != Sits || seat == _holder || T - _threw[seat] < Again) return;   // un double clic au moment du lancer ne compte pas
                bool there = _target == seat && (_she == Loom || _she == Come && Math.Abs(_x - PlaceX(N, seat)) < Blind);
                _pose[seat] = Turned; _until[seat] = T + TurnTime; _behind[seat] = there; if (!there) { Blame(seat); return; }
                _scared++; _scaredBy = seat; _shy[seat] = T + Shy; RunAway(); return;
            }
            int to = i.act % 10; if (to < 0 || to >= N || to == seat || _pose[seat] == Corner) return;
            if (i.act - to == Throw) { if (_holder == seat && CanCatch(to)) { _threw[seat] = T; Launch(to); } return; }
            if (i.act - to != Shout || !Bark(seat, Names[to].ToUpperInvariant() + ", DERRIÈRE TOI !")) return;
            _calls.Add(new BoisCallV { serial = ++_serial, seat = seat, to = to, at = T });
        }

        private bool CanCatch(int seat) => _pose[seat] == Sits || _pose[seat] == Dizzy;
        private void Launch(int to) { _from = _holder >= 0 ? _holder : _from; _to = to; _holder = -1; _fly = 0f; _selfie = false; }

        // ------------------------------------------------------------------ le temps passe

        protected override void Tick(float dt)
        {
            _calls.RemoveAll(c => T - c.at > BarkSeconds);
            MoveCamera(dt); MovePupils(dt); MoveShe(dt);
            _rolling = Sees(0f); if (_rolling) { _film += dt; _seen += dt; if (_film >= NeedFilm) { _film = NeedFilm; Finish(); } }
            _smoke += (Clamp((960f - _x) / 640f, -1f, 1f) - _smoke) * Math.Min(1f, dt * 3f);
        }

        private void MoveCamera(float dt)
        {
            if (_holder < 0)
            {
                // par terre : elle attend que quelqu'un soit libre
                if (_to < 0) { List<int> free = Enumerable.Range(0, N).Where(s => s != _from && CanCatch(s)).ToList(); if (free.Count > 0) Launch(free[R.Next(free.Count)]); return; }
                _fly += dt / FlyTime; if (_fly < 1f) return;
                if (_pose[_to] == Corner) { _from = _to; _to = -1; return; }
                _holder = _to; _to = -1; _since = T; return;
            }
            float dx = In[_holder].x - _fx, dy = In[_holder].y - _fy, d = Len(dx, dy), k = d < 0.01f ? 0f : Math.Min(1f, FrameSpeed * dt / d);
            _fx = Clamp(_fx + dx * k, EdgeX, 1920f - EdgeX); _fy = Clamp(_fy + dy * k, 64f + FrameH / 2f, 1080f - FrameH / 2f);
            // trop longtemps dans les mêmes pattes : elle ne filme plus que son nez, puis elle lui échappe
            if (T - _since >= Paws) _selfie = true;
            if (T - _since >= Paws + Drop && Enumerable.Range(0, N).Any(s => s != _holder && CanCatch(s))) { _from = _holder; _holder = -1; _to = -1; _selfie = false; }
        }

        private void MovePupils(float dt)
        {
            for (int s = 0; s < N; s++)
            {
                if (_pose[s] == Corner) { _ink[s] += dt / CornerTime; if (_ink[s] >= 1f) { _pose[s] = Sits; _shy[s] = T + 2.5f; } continue; }
                if (_pose[s] == Sits || T < _until[s]) continue;
                if (_pose[s] == Turned && !_behind[s]) { _pose[s] = Dizzy; _until[s] = T + DizzyTime; } else _pose[s] = Sits;
            }
        }

        /// Celui qui filme la voit-il dans son cadre ? Jamais dans son propre dos.
        private bool Sees(float more) => _holder >= 0 && !_selfie && CanCatch(_holder) && Math.Abs(_x - PlaceX(N, _holder)) >= Blind && Math.Abs(_x - _fx) <= FrameW / 2f - 30f + more && Math.Abs(_y - _fy) <= FrameH / 2f - 20f + more;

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

        /// Derrière qui ? N'importe qui, même le possédé : sinon la table le trouverait en comptant. Un peu plus souvent celui qui filme, et surtout celui qui a le tournis.
        private void Hunt()
        {
            int Taste(int s) => T < _shy[s] || _pose[s] == Corner || _pose[s] == Turned ? 0 : 100 + (s == _holder ? HolderTaste : 0) + (_pose[s] == Dizzy ? DizzyTaste : 0);
            int all = Enumerable.Range(0, N).Sum(Taste); if (all == 0) { _steps = 1; Step_(); return; }
            int k = R.Next(all); _target = 0; while (k >= Taste(_target)) k -= Taste(_target++);
            _she = Come; _tree = Math.Min(Trees - 1, _target + R.Next(2));
        }

        private void Punish()
        {
            int s = _target; _pose[s] = Corner; _ink[s] = 0f; _caught[s]++; _punished++; _victim = s; _film = Math.Max(0f, _film - Fine); _she = Point; _next = T + 1.3f;
            // elle était dans le cadre, et celui qui filme n'a rien dit
            if (_holder >= 0 && _holder != s && _seen > 1.2f && _calls.All(c => c.seat != _holder || c.to != s)) _fault[_holder]++;
            if (_holder == s) { _from = s; _holder = -1; _to = -1; _selfie = false; }
        }

        /// N : les secondes filmées. M : combien de fois chacun est allé au coin (trois bits par siège).
        public override LiveResult Result => new LiveResult { Level = _film >= NeedFilm ? 2 : _film >= NeedFilm / 2f ? 1 : 0, N = (int)_film, M = Enumerable.Range(0, N).Sum(s => Math.Min(7, _caught[s]) << (3 * s)) };

        protected override void Fill(LiveV v, int seat)
        {
            BoisV m = v.bois; bool mine = _holder == seat;
            m.film = _film; m.goal = NeedFilm; m.rolling = _rolling; m.holder = _holder; m.paws = _holder < 0 ? 0f : Clamp((T - _since) / Paws, 0f, 1f); m.selfie = _selfie; m.fx = _fx; m.fy = _fy;
            m.from = _from; m.to = _to; m.fly = _holder >= 0 ? 1f : Clamp(_fly, 0f, 1f); m.crack = _crack; m.smoke = _smoke; m.poses.AddRange(_pose); m.caught.AddRange(_caught); m.calls.AddRange(_calls);
            for (int s = 0; s < N; s++) m.lefts.Add(_pose[s] == Sits ? 0f : _pose[s] == Corner ? 1f - Clamp(_ink[s], 0f, 1f) : Clamp((_until[s] - T) / (_pose[s] == Turned ? TurnTime : DizzyTime), 0f, 1f));
            m.scared = _scared; m.scaredBy = _scaredBy; m.punished = _punished; m.victim = _victim;
            bool sees = seat == Possessed || mine && Sees(170f); m.she = sees; m.bare = seat == Possessed;
            if (sees) { m.sx = _x; m.sy = _y; m.pose = _she; m.dir = _dir; m.su = _she == Loom ? Clamp((T - _began) / PatienceNow, 0f, 1f) : 0f; }
            m.behind = _pose[seat] == Turned ? _behind[seat] : mine && _selfie && _target == seat && _she == Loom;
            if (_target == seat && _she == Loom) m.claws = Clamp(1f - (PatienceNow - (T - _began)) / Breath, 0f, 1f);
        }

        // ------------------------------------------------------------------ les robots

        public static float BotLag = 1f, BotSpeed = 760f, BotSweep = 1150f, BotLost = 1.5f; public static int BotObey = 92, BotDoubt = 15, BotReflex = 40, BotJump = 5, BotNice = 35, BotMeddle = 25, BotSave = 55, BotGrudge = 2;
        private sealed class Hand { public float x = 960f, y = 430f, lost, react, turnAt = -1f, throwAt = -1f, press, since = -1f; public int side = 1, crack = -1, claws = -1, heard, mode, jump = -1; }
        private Hand[] _hand = new Hand[0]; private int[] _fault = new int[0]; private float _seen;

        /// Quelqu'un s'est retourné pour rien : la faute de celui qui l'a crié.
        private void Blame(int seat) { BoisCallV c = _calls.LastOrDefault(k => k.to == seat && T - k.at < 2.4f); if (c != null) _fault[c.seat]++; }

        /// Un robot suit la Maîtresse dans son cadre et crie le nom de celui derrière qui elle s'arrête. S'il ne la trouve plus, il lance la caméra et se retourne.
        /// Sans caméra, il se retourne quand celui qui filme crie son nom, et parfois quand il voit les doigts. Le possédé filme à côté, se tait, ou crie un autre nom.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Hand h = _hand[seat]; bool bad = seat == Possessed; var hand = new LiveInput(h.x, h.y); LiveInput Do(int act) { hand.act = act; return hand; }
            if (_pose[seat] == Corner) { h.turnAt = -1f; h.press -= dt; if (h.press > 0f) return hand; h.press = F(0.25f, 0.5f); return Do(Turn); }
            Listen(seat, h, bad);
            if (_holder != seat)
            {
                if (h.turnAt >= 0f && T >= h.turnAt) { h.turnAt = -1f; return Do(Turn); }
                // il voit la Maîtresse : derrière lui, il se retourne ou se laisse prendre ; derrière un autre, il le crie parfois de travers
                if (bad && _she == Loom && h.crack != _crack) { h.crack = _crack; bool me = _target == seat; h.react = !me && R.Next(100) < BotMeddle ? F(0.8f, 1.6f) * BotLag : 99f; if (me && R.Next(100) < BotSave) h.turnAt = T + F(0.8f, 2f) * BotLag; }
                if (bad && _she == Loom && h.react < 90f && (h.react -= dt) <= 0f) { h.react = 99f; int who = Other(seat, _target); if (who >= 0) return Do(Shout + who); }
                return hand;
            }
            if (h.since != _since) { h.since = _since; h.lost = 0f; h.throwAt = -1f; h.crack = -1; h.react = F(0.5f, 1.1f) * BotLag; h.x = _fx; h.y = _fy; h.mode = !bad || R.Next(100) < BotNice ? 0 : 1 + R.Next(3); h.side = R.Next(2) == 0 ? -1 : 1; }
            if (_selfie)
            {
                if (h.throwAt < 0f) h.throwAt = T + F(0.5f, 1.3f) * BotLag + (h.mode > 0 ? 2f : 0f); if (T < h.throwAt) return hand;
                int to = Friend(seat); if (to < 0) return hand; if (_target == seat && _she == Loom) h.turnAt = T + F(0.2f, 0.5f); return Do(Throw + to);
            }
            bool sees = Sees(0f); float wantX = _x, wantY = _y + 10f;
            // le possédé sait qu'elle est dans son dos : une fois sur deux, il se laisse prendre
            if (bad && _target == seat && _she == Loom)
            {
                if (h.crack != _crack) { h.crack = _crack; h.react = R.Next(100) < BotSave ? F(1f, 2f) * BotLag : 99f; }
                if (h.react < 90f && (h.react -= dt) <= 0f) { h.react = 99f; int to = Friend(seat); if (to >= 0) { h.turnAt = T + F(0.2f, 0.5f) * BotLag; return Do(Throw + to); } }
            }
            if (h.mode == 3) { wantX = _x < 960f ? _x + 620f : _x - 620f; }                       // il filme à côté
            else if (!sees) { h.lost += dt; if (h.x <= EdgeX + 40f) h.side = 1; if (h.x >= 1880f - EdgeX) h.side = -1; wantX = h.x + h.side * 400f; wantY = 425f; } else h.lost = 0f;
            float dx = wantX - h.x, dy = wantY - h.y, d = Len(dx, dy), step = (sees || h.mode == 3 ? BotSpeed : BotSweep) * dt; if (d > step) { dx *= step / d; dy *= step / d; }
            hand.x = h.x = Clamp(h.x + dx, EdgeX, 1920f - EdgeX); hand.y = h.y = Clamp(h.y + dy, 274f, 870f);
            // elle s'est arrêtée derrière quelqu'un
            if (sees && _she == Loom && h.mode != 3)
            {
                if (h.crack != _crack) { h.crack = _crack; h.react = F(0.45f, 1.1f) * BotLag; }
                if (h.react < 90f && (h.react -= dt) <= 0f)
                {
                    h.react = 99f; if (h.mode == 1) return hand;                                      // il l'a vue, et il se tait
                    int who = h.mode == 2 ? Other(seat, _target) : _target; if (who >= 0) return Do(Shout + who);
                }
            }
            // il croit la voir s'arrêter, et il crie trop vite
            if (sees && !bad && _she == Peek && h.jump != _crack && F() < BotJump / 100f * dt) { h.jump = _crack; int near = Enumerable.Range(0, N).OrderBy(s => Math.Abs(PlaceX(N, s) - _x)).First(); if (near != seat) return Do(Shout + near); }
            // nulle part : elle est derrière lui
            if (!bad && h.lost > BotLost * BotLag)
            {
                int to = Friend(seat); if (to >= 0) { h.lost = 0f; h.turnAt = T + F(0.15f, 0.5f) * BotLag; return Do(Throw + to); }
            }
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

        /// À qui lancer la caméra : quelqu'un de libre, plutôt pas celui qui a déjà trompé tout le monde.
        private int Friend(int seat)
        {
            List<int> free = Enumerable.Range(0, N).Where(s => s != seat && CanCatch(s)).ToList(); if (free.Count == 0) return -1;
            List<int> sure = free.Where(s => _fault[s] < BotGrudge).ToList(); if (sure.Count > 0) free = sure; return free[R.Next(free.Count)];
        }

        /// Quelqu'un d'autre que lui et que celui-là, assis tranquille.
        private int Other(int seat, int but)
        {
            List<int> free = Enumerable.Range(0, N).Where(s => s != seat && s != but && _pose[s] == Sits).ToList(); return free.Count == 0 ? -1 : free[R.Next(free.Count)];
        }
    }
}
