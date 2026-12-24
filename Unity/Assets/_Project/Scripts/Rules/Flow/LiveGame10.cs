using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 10 (demande de Loïc du 24 décembre 2026, 13 h 20 : « Trouve-moi des références comme ça […] vas-y, lance tout ça ») :
    // Le Casse-Tête, clin d'œil à Cube. Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== LE CASSE-TÊTE

    /// La croix d'un joueur sur une porte : « elle est piégée ».
    [Serializable]
    public sealed class CubeMarkV { public int serial, seat, door; public float at; }

    /// Une botte en l'air, vers une porte.
    [Serializable]
    public sealed class CubeBootV { public int serial, seat, door; public float u; }

    [Serializable]
    public sealed class CubeV
    {
        public int room, passed, goal;                     // la salle en cours (elles se suivent depuis 0), combien sont passées, combien il en faut
        public int phase; public float u;                  // 0 on arrive, 1 on cherche, 2 les portes s'ouvrent ; 0 à 1 : où en est la phase 0 ou 2
        public float wait; public bool rush;               // les secondes avant que les portes s'ouvrent ; presque tout le monde a choisi
        public int turn; public bool soon;                 // la salle a roulé d'autant de quarts de tour, dans le sens de la montre ; elle tremble, elle va rouler
        public int seal = -1;                              // la porte clouée (à trois joueurs), -1 : aucune
        public List<int> plates = new List<int>();         // le numéro gravé sous chaque porte
        public int wink = -1; public bool shifty;          // la porte qui me fait de l'œil ; elle ne me regarde pas en face
        public int safe = -1;                              // la bonne porte : le possédé la connaît tout de suite, les autres quand on l'a essayée ou quand tout s'ouvre
        public List<int> picks = new List<int>();          // par siège : la porte qu'il a choisie (-1 : aucune)
        public List<int> boots = new List<int>();          // par siège : a-t-il encore sa botte
        public List<int> forms = new List<int>();          // par siège : -1 entier, 0 glaçon, 1 dé, 2 en morceaux
        public List<int> hits = new List<int>();           // par siège : combien de fois un piège l'a eu
        public List<int> sprung = new List<int>();         // par porte : le piège qu'on a vu (0 le froid, 1 la presse, 2 la grille), -1 : rien vu
        public bool proved;                                // une botte a passé la bonne porte : rien n'a bougé
        public int right = -1; public bool good;           // les portes sont ouvertes : combien ont pris la bonne ; la salle est passée
        public List<CubeMarkV> marks = new List<CubeMarkV>();
        public List<CubeBootV> flights = new List<CubeBootV>();
    }

    /// Le Casse-Tête. Une salle carrée, une porte au milieu de chaque mur. Une seule mène à la salle suivante ; chaque autre porte fait de l'œil à un
    /// joueur, et à lui seul : c'est un piège. Chacun dit la sienne, et la porte dont personne ne parle est la bonne. Mais une porte ment de temps en
    /// temps, et elle ne regarde pas en face ; et la salle roule pendant qu'on parle : ce qui était à gauche passe au plafond. Dans le doute, on jette
    /// sa botte dans une porte, une seule fois dans la partie. Un piège vous rend en cube (glaçon, dé ou morceaux), et on recommence.
    /// Un secret, jamais dit : le numéro gravé sous une porte piégée est un nombre premier ; celui de la bonne porte ne l'est pas.
    /// Portes : 0 en face, 1 plafond, 2 droite, 3 sol, 4 gauche, quand la salle n'a pas roulé. Gestes : Go, Cry ou Boot, plus la porte.
    public sealed class LiveCube : LiveGame
    {
        public const int Doors = 5, Go = 10, Cry = 20, Boot = 30, Kinds = 3;
        public static float Seconds = 58f, Seconds3 = 58f, Talk = 13f, Enter = 0.8f, Show = 2.3f, Grace = 0.7f, Late = 2.6f, Fly = 0.55f, After = 1.4f, Tremble = 0.7f;
        public static int Goal = 4, Goal3 = 4, HalfGoal = 2;
        /// D'où vient le cri : la porte telle qu'on la voit, après les quarts de tour.
        public static readonly string[] Cries = { "PIÈGE EN FACE !", "PIÈGE AU PLAFOND !", "PIÈGE À DROITE !", "PIÈGE AU SOL !", "PIÈGE À GAUCHE !" };
        /// Des nombres premiers sur les pièges, et des nombres qui en ont l'air sur la bonne porte.
        public static readonly int[] Primes = { 127, 131, 137, 139, 151, 157, 163, 167, 173, 179, 181, 191, 193, 197, 199, 211, 223, 227, 229, 233, 239, 241, 251, 257, 263, 269, 271, 277, 281, 283, 293, 307, 311, 313, 317, 331, 337, 347, 349, 353, 359, 367, 373, 379, 383, 389, 397 };
        public static readonly int[] Others = { 119, 121, 133, 143, 161, 169, 187, 203, 209, 217, 221, 247, 253, 259, 287, 289, 299, 301, 319, 323, 329, 341, 343, 361, 371, 377, 391 };
        /// Où est cette porte sur l'écran, après tant de quarts de tour : 0 en face, 1 plafond, 2 droite, 3 sol, 4 gauche.
        public static int Spot(int door, int turn) => door <= 0 ? 0 : ((door - 1 + turn) % 4 + 4) % 4 + 1;

        private sealed class Flight { public int serial, seat, door; public float u; }
        private int _room = -1, _passed, _phase, _safe, _seal = -1, _turn, _turnBy, _shifty = -1, _serial, _right = -1; private float _from, _turnAt, _almost, _picked, _hold; private bool _good, _proved;
        private int[] _wink = new int[0], _pick = new int[0], _boots = new int[0], _form = new int[0], _hits = new int[0], _kind = new int[0], _sprung = new int[0], _plate = new int[0]; private bool[] _fooled = new bool[0], _back = new bool[0]; public static bool Back = true;
        private readonly List<CubeMarkV> _marks = new List<CubeMarkV>(); private readonly List<Flight> _flights = new List<Flight>();

        public override float Length => N < 4 ? Seconds3 : Seconds;
        public int NeedRooms => N < 4 ? Goal3 : Goal;
        public int Passed => _passed;
        public int Room => _room;
        public int Phase => _phase;
        /// Pour les essais : la bonne porte, la porte clouée, celle qui fait de l'œil à ce siège, et qui est trompé dans cette salle (-1 : personne).
        public int Safe => _safe;
        public int Seal => _seal;
        public int WinkOf(int seat) => _wink[seat];
        public int Fooled => _shifty;
        public int Turned => _turn;
        public int KindOf(int door) => _kind[door];
        public int Plate(int door) => _plate[door];

        protected override void Setup()
        {
            _boots = Enumerable.Repeat(1, N).ToArray(); _form = Enumerable.Repeat(-1, N).ToArray(); _hits = new int[N]; _back = new bool[N]; _hand = Enumerable.Range(0, N).Select(_ => new Hand()).ToArray();
            // une porte ment dans deux salles, jamais la première : une vers le début, une vers la fin
            _fooled = new bool[40]; _fooled[1 + R.Next(2)] = true; if (N >= 4) _fooled[3 + R.Next(3)] = true;
            NewRoom();
        }

        private void NewRoom()
        {
            _room++; _phase = 0; _from = Math.Max(0f, T); _turn = 0; _right = -1; _good = _proved = false; _marks.Clear(); _flights.Clear(); _almost = _picked = 1e6f; _hold = 0f;
            for (int s = 0; s < N; s++) if (_back[s]) { _back[s] = false; _boots[s] = 1; }
            _pick = Enumerable.Repeat(-1, N).ToArray(); _sprung = Enumerable.Repeat(-1, Doors).ToArray();
            List<int> doors = Enumerable.Range(0, Doors).ToList(); R.Shuffle(doors); _seal = N < 4 ? doors[doors.Count - 1] : -1; _safe = doors[0]; _wink = Enumerable.Range(0, N).Select(s => doors[1 + s]).ToArray();
            _kind = Enumerable.Range(0, Doors).Select(d => (d + _room) % Kinds).ToArray(); List<int> prime = Primes.ToList(); R.Shuffle(prime); _plate = Enumerable.Range(0, Doors).Select(d => d == _safe ? Others[R.Next(Others.Length)] : prime[d]).ToArray();
            // le possédé voit toutes les portes piégées : c'est toujours un autre que la porte trompe
            List<int> loyal = Enumerable.Range(0, N).Where(s => s != Possessed).ToList(); _shifty = _room < _fooled.Length && _fooled[_room] ? loyal[R.Next(loyal.Count)] : -1;
            // à partir de la troisième salle, elle roule pendant qu'on parle
            _turnBy = _room < 2 ? 0 : new[] { 1, -1, 2 }[R.Next(3)]; _turnAt = F(2.4f, 4.4f); _mood = R.Next(100);
        }

        private bool Closed_(int door) => door < 0 || door >= Doors || door == _seal;

        protected override void Act(int seat, LiveInput i)
        {
            if (_phase != 1) return; int door = i.act % 10, what = i.act - door; if (Closed_(door)) return;
            if (what == Go) { if (_pick[seat] != door) { _pick[seat] = door; _picked = T; } return; }
            if (what == Cry)
            {
                if (!Bark(seat, Cries[Spot(door, _turn)])) return; _marks.RemoveAll(m => m.seat == seat); _marks.Add(new CubeMarkV { serial = ++_serial, seat = seat, door = door, at = T }); return;
            }
            if (what == Boot && _boots[seat] > 0) { _boots[seat]--; _flights.Add(new Flight { serial = ++_serial, seat = seat, door = door }); }
        }

        protected override void Tick(float dt)
        {
            float t = T - _from;
            if (_phase == 0) { if (t >= Enter) { _phase = 1; _from = T; } return; }
            if (_phase == 2) { if (t < Show) return; if (_passed >= NeedRooms) { Finish(); return; } NewRoom(); return; }
            // la salle roule : les portes, les croix et les joueurs roulent avec elle
            if (_turnBy != 0 && t >= _turnAt) { _turn += _turnBy; _turnBy = 0; _hold = Math.Max(_hold, T + 0.9f); }
            for (int k = _flights.Count - 1; k >= 0; k--)
            {
                Flight f = _flights[k]; f.u += dt / Fly; if (f.u < 1f) continue; _flights.RemoveAt(k); _hold = Math.Max(_hold, T + After);
                if (f.door == _safe) { _proved = true; _back[f.seat] = Back; }   // elle l'attend dans la salle d'après
                else { _sprung[f.door] = _kind[f.door]; for (int s = 0; s < N; s++) if (_pick[s] == f.door) _pick[s] = -1; }   // le piège se montre : on s'écarte
            }
            int chosen = _pick.Count(p => p >= 0); if (chosen < N - 1) _almost = 1e6f; else if (_almost > 1e5f) _almost = T;
            if (Wait <= 0f && _flights.Count == 0) Open();
        }

        /// Les secondes avant que les portes s'ouvrent : tout le monde a choisi, ou tous sauf un, ou il est trop tard.
        private float Wait
        {
            get
            {
                if (_phase != 1) return 0f; int chosen = _pick.Count(p => p >= 0); float at = _from + Talk; if (chosen >= N) at = Math.Min(at, _picked + Grace); if (chosen >= N - 1) at = Math.Min(at, _almost + Late); return Math.Max(0f, Math.Max(at, _hold) - T);
            }
        }

        private void Open()
        {
            _phase = 2; _from = T; _right = _pick.Count(p => p == _safe); _good = _right >= N - 1; if (_good) _passed++;
            for (int s = 0; s < N; s++) { bool caught = _pick[s] != _safe; _form[s] = !caught ? -1 : _pick[s] < 0 ? 1 : _kind[_pick[s]]; if (caught) _hits[s]++; }   // qui n'a rien choisi : les murs se referment sur lui
            for (int d = 0; d < Doors; d++) if (d != _safe && d != _seal) _sprung[d] = _kind[d];
            // ce que chacun peut retenir : qui a mis sa croix sur la bonne porte
            foreach (CubeMarkV m in _marks) if (m.door == _safe) _hand[m.seat].faults++;
        }

        /// N : les salles passées. M : combien de fois un piège a eu quelqu'un.
        public override LiveResult Result => new LiveResult { Level = _passed >= NeedRooms ? 2 : _passed >= HalfGoal ? 1 : 0, N = _passed, M = _hits.Sum() };

        protected override void Fill(LiveV v, int seat)
        {
            CubeV m = v.cube; bool all = seat == Possessed, open = _phase == 2; float t = Math.Max(0f, T) - _from;
            m.room = _room; m.passed = _passed; m.goal = NeedRooms; m.phase = _phase; m.u = _phase == 1 ? 1f : Clamp(t / (_phase == 0 ? Enter : Show), 0f, 1f); m.wait = Wait; m.rush = _phase == 1 && _pick.Count(p => p >= 0) >= N - 1;
            m.turn = _turn; m.soon = _phase == 1 && _turnBy != 0 && t > _turnAt - Tremble; m.seal = _seal; m.plates.AddRange(_plate);
            m.wink = _phase == 1 ? _shifty == seat ? _safe : _wink[seat] : -1; m.shifty = _phase == 1 && _shifty == seat; m.safe = open || _proved || all && _phase == 1 ? _safe : -1; m.proved = _proved;
            m.picks.AddRange(_pick); m.boots.AddRange(_boots); m.forms.AddRange(_form); m.hits.AddRange(_hits); m.sprung.AddRange(_sprung); if (open) { m.right = _right; m.good = _good; }
            m.marks.AddRange(_marks); foreach (Flight f in _flights) m.flights.Add(new CubeBootV { serial = f.serial, seat = f.seat, door = f.door, u = Clamp(f.u, 0f, 1f) });
        }

        // ------------------------------------------------------------------ les robots

        public static float BotLag = 1.5f; public static int BotSharp = 50, BotLie = 45, BotCareful = 20, BotGrudge = 60, BotWary = 45;
        private sealed class Hand { public float next = 1f, x = 960f, y = 540f; public int room = -1, faults; public bool said, sharp, lies, careful; }
        private Hand[] _hand = new Hand[0]; private int _mood;

        /// Un robot dit la porte qui lui fait de l'œil, attend celles des autres, et va à celle dont personne n'a parlé. S'il a déjà vu quelqu'un se tromper,
        /// il y jette d'abord sa botte. Le possédé met souvent sa croix sur la bonne porte.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Hand h = _hand[seat]; var hand = new LiveInput(h.x, h.y); if (_phase != 1) return hand; bool bad = seat == Possessed;
            if (h.room != _room) { h.room = _room; h.said = false; h.next = F(0.9f, 2.4f) * BotLag; h.sharp = R.Next(100) < BotSharp; h.lies = R.Next(100) < BotLie; h.careful = R.Next(100) < BotCareful; }
            h.next -= dt; if (h.next > 0f) return hand; h.next = F(0.4f, 1.1f) * BotLag;
            LiveInput Do(int what, int door) { hand.act = what + door; return hand; }
            bool fooled = _shifty == seat; if (_proved) return _pick[seat] == _safe ? hand : Do(Go, bad && h.lies && _pick[seat] >= 0 ? _pick[seat] : _safe);
            if (!h.said)
            {
                h.said = true; if (fooled && h.sharp) { if (_boots[seat] > 0) return Do(Boot, _safe); return Do(Go, _safe); }   // elle ne le regarde pas en face : il a compris
                return Do(Cry, bad && h.lies || fooled ? _safe : _wink[seat]);
            }
            List<int> free = Enumerable.Range(0, Doors).Where(d => d != _seal && _sprung[d] < 0).ToList(), quiet = free.Where(d => _marks.All(m => m.door != d)).ToList(); float left = _from + Talk - T; int said = _marks.Select(m => m.seat).Distinct().Count();
            if (_flights.Count > 0 || said < N - 1 && left > 4f || quiet.Count > 1 && said < N && left > 4f) return hand;
            if (quiet.Count > 0)
            {
                int door = quiet[quiet.Count > 1 ? R.Next(quiet.Count) : 0]; if (_pick[seat] >= 0) return hand;
                // celui qui s'est déjà trompé deux fois : quand il montre une porte, les autres y vont plutôt
                CubeMarkV odd = _marks.Where(m => m.seat != seat && _hand[m.seat].faults >= 2 && free.Contains(m.door)).OrderByDescending(m => _hand[m.seat].faults).FirstOrDefault(); if (odd != null && _mood < BotGrudge) door = odd.door;
                bool doubt = !bad && _boots[seat] > 0 && _pick.All(p => p < 0) && (h.careful || _hand.Any(o => o.faults > 0) && R.Next(100) < BotWary); if (doubt || quiet.Count > 1 && _boots[seat] > 0 && !bad) return Do(Boot, door);
                return Do(Go, bad ? _safe : door);
            }
            // toutes ont une croix : quelqu'un se trompe. Pas moi ; plutôt celui qui s'est déjà trompé
            if (_pick[seat] >= 0) return hand; int mine = _marks.Where(m => m.seat == seat).Select(m => m.door).DefaultIfEmpty(-1).First();
            List<int> others = free.Where(d => d != mine).ToList(); if (others.Count == 0) return hand; int guess = others.OrderByDescending(d => _marks.Where(m => m.door == d).Sum(m => _hand[m.seat].faults) + F(0f, 0.9f)).First();
            if (bad) return Do(Go, _safe); return _boots[seat] > 0 ? Do(Boot, guess) : Do(Go, guess);
        }
    }
}
