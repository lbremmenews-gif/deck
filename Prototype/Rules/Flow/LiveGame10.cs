using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 10 (demande de Loïc du 24 décembre 2026, 13 h 20 : « Trouve-moi des références comme ça […] vas-y, lance tout ça ») :
    // Le Casse-Tête, clin d'œil à Cube. Refait le 26 décembre 2026 (Loïc, 14 h 35 : « il faut que les jeu soit amusant et facile à comprendre ») :
    // un clic sur la porte qui me regarde, un clic sur la sortie, et c'est tout. Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== LE CASSE-TÊTE

    [Serializable]
    public sealed class CubeV
    {
        public int room, passed, goal;                     // la salle en cours (elles se suivent depuis 0), combien sont passées, combien il en faut
        public int phase; public float u;                  // 0 on arrive, 1 on cherche les pièges, 2 on choisit la sortie, 3 les portes s'ouvrent ; 0 à 1 : où en est la phase 0 ou 3
        public float wait;                                 // les secondes avant la suite (phases 1 et 2)
        public int seal = -1;                              // la porte clouée (à trois joueurs), -1 : aucune
        public List<int> plates = new List<int>();         // le numéro gravé sous chaque porte
        public List<int> looks = new List<int>();          // par porte, ce que fait son œil pour moi : 0 fermé, 1 il me regarde, 2 il regarde à droite, 3 à gauche
        public List<int> crosses = new List<int>();        // par siège : la porte où il a mis sa croix (-1 : aucune)
        public List<int> picks = new List<int>();          // par siège : la porte par où il veut sortir (-1 : aucune)
        public int safe = -1;                              // la bonne porte : le possédé la connaît tout de suite, les autres quand tout s'ouvre
        public int exit = -1; public bool good;            // la porte la plus choisie, par où toute la table est sortie ; c'était la bonne
        public List<int> traps = new List<int>();          // les portes sont ouvertes : le piège de chacune (0 le froid, 1 la presse, 2 la grille), -1 : la bonne
        public int form = -1;                              // ce que le dernier piège a fait de la table : 0 des glaçons, 1 des dés, 2 des morceaux, -1 : rien
    }

    /// Le Casse-Tête. Une salle carrée, une porte au milieu de chaque mur. Une seule mène à la salle suivante ; chaque autre porte est un piège, et
    /// elle regarde un joueur, lui seul. Les autres yeux s'ouvrent aussi, mais ils regardent ailleurs.
    /// Un seul geste, cliquer une porte (Click, plus la porte). D'abord chacun met sa croix sur celle qui le regarde ; puis toute la table choisit la
    /// sortie, et la porte la plus choisie s'ouvre. La bonne : salle suivante. Un piège rend tout le monde en cube, et l'on recommence dans une autre
    /// salle. Les yeux s'ouvrent de moins en moins longtemps : on peut se tromper sans mentir. Les croix restent quand tout s'ouvre.
    /// Un secret, jamais dit : le numéro gravé sous une porte piégée est un nombre premier ; celui de la bonne porte ne l'est pas.
    /// Portes : 0 en face, 1 plafond, 2 droite, 3 sol, 4 gauche.
    public sealed class LiveCube : LiveGame
    {
        public const int Doors = 5, Click = 10, Kinds = 3;
        public static float Seconds = 58f, Enter = 0.8f, Look = 7f, Choose = 6f, Show = 2.4f, Fail = 3.4f, Grace = 0.7f, Late = 2.2f, Every = 1.9f;
        public static int Goal = 3, HalfGoal = 2;
        /// Combien de temps un œil reste ouvert, salle après salle.
        public static readonly float[] Open = { 1.5f, 1.1f, 0.85f, 0.7f };
        /// Des nombres premiers sur les pièges, et des nombres qui en ont l'air sur la bonne porte.
        public static readonly int[] Primes = { 127, 131, 137, 139, 151, 157, 163, 167, 173, 179, 181, 191, 193, 197, 199, 211, 223, 227, 229, 233, 239, 241, 251, 257, 263, 269, 271, 277, 281, 283, 293, 307, 311, 313, 317, 331, 337, 347, 349, 353, 359, 367, 373, 379, 383, 389, 397 };
        public static readonly int[] Others = { 119, 121, 133, 143, 161, 169, 187, 203, 209, 217, 221, 247, 253, 259, 287, 289, 299, 301, 319, 323, 329, 341, 343, 361, 371, 377, 391 };

        private int _room = -1, _passed, _failed, _phase, _safe, _seal = -1, _exit = -1, _form = -1; private float _from, _almost, _last; private bool _good;
        private int[] _trap = new int[0], _cross = new int[0], _pick = new int[0], _kind = new int[0], _plate = new int[0]; private float[] _pickAt = new float[0], _shift = new float[0];

        public override float Length => Seconds;
        public int Passed => _passed;
        public int Room => _room;
        public int Phase => _phase;
        /// Pour les essais : la bonne porte, la porte clouée, celle qui regarde ce siège.
        public int Safe => _safe;
        public int Seal => _seal;
        public int TrapOf(int seat) => _trap[seat];
        public int KindOf(int door) => _kind[door];
        public int Plate(int door) => _plate[door];

        protected override void Setup() { _hand = Enumerable.Range(0, N).Select(_ => new Hand()).ToArray(); NewRoom(); }

        private void NewRoom()
        {
            _room++; _phase = 0; _from = Math.Max(0f, T); _good = false; _exit = -1; _cross = Enumerable.Repeat(-1, N).ToArray(); _pick = Enumerable.Repeat(-1, N).ToArray(); _pickAt = new float[N];
            List<int> doors = Enumerable.Range(0, Doors).ToList(); R.Shuffle(doors); _seal = N < 4 ? doors[doors.Count - 1] : -1; _safe = doors[0]; _trap = Enumerable.Range(0, N).Select(s => doors[1 + s]).ToArray();
            _kind = Enumerable.Range(0, Doors).Select(d => (d + _room) % Kinds).ToArray(); List<int> prime = Primes.ToList(); R.Shuffle(prime); _plate = Enumerable.Range(0, Doors).Select(d => d == _safe ? Others[R.Next(Others.Length)] : prime[d]).ToArray();
            _shift = Enumerable.Range(0, Doors).Select(_ => F(0f, Every)).ToArray();
        }

        private bool Shut(int door) => door < 0 || door >= Doors || door == _seal;

        /// Ce que fait l'œil d'une porte pour ce joueur. Dans la première salle, seul celui qui le regarde s'ouvre.
        private int LookOf(int door, int seat)
        {
            if (_phase != 1 || Shut(door)) return 0; float t = T - _from + _shift[door]; if (t % Every >= Open[Math.Min(_room, Open.Length - 1)]) return 0;
            return door == _trap[seat] ? 1 : _room == 0 ? 0 : 2 + (door + (int)(t / Every) + seat) % 2;
        }

        protected override void Act(int seat, LiveInput i)
        {
            int door = i.act - Click; if (_phase != 1 && _phase != 2 || Shut(door)) return; int[] mine = _phase == 1 ? _cross : _pick; if (mine[seat] == door) return;
            mine[seat] = door; _last = T; if (_phase == 2) _pickAt[seat] = T;
        }

        protected override void Tick(float dt)
        {
            float t = T - _from;
            if (_phase == 0) { if (t >= Enter) Next(1); return; }
            if (_phase == 3) { if (t < Out) return; if (_passed >= Goal) Finish(); else NewRoom(); return; }
            if (_phase == 2) { int chosen = _pick.Count(p => p >= 0); if (chosen < N - 1) _almost = 1e6f; else if (_almost > 1e5f) _almost = T; }
            if (Wait > 0f) return; if (_phase == 1) Next(2); else Unlock();
        }

        /// Les secondes portes ouvertes : une salle ratée reste plus longtemps, le temps de voir qui avait mis sa croix sur la bonne porte.
        private float Out => _good ? Show : Fail;
        private void Next(int phase) { _phase = phase; _from = T; _almost = 1e6f; _last = T; }

        /// Les secondes avant la suite : tout le monde a cliqué, ou, pour la sortie, tous sauf un, ou il est trop tard.
        private float Wait
        {
            get
            {
                if (_phase != 1 && _phase != 2) return 0f; float at = _from + (_phase == 1 ? Look : Choose); if ((_phase == 1 ? _cross : _pick).All(d => d >= 0)) at = Math.Min(at, _last + Grace); if (_phase == 2) at = Math.Min(at, _almost + Late); return Math.Max(0f, at - T);
            }
        }

        /// La porte la plus choisie s'ouvre ; à égalité, celle qu'on a choisie d'abord. Personne n'a rien dit : les murs se referment.
        private void Unlock()
        {
            Next(3); _exit = Enumerable.Range(0, N).Where(s => _pick[s] >= 0).GroupBy(s => _pick[s]).OrderByDescending(g => g.Count()).ThenBy(g => g.Min(s => _pickAt[s])).Select(g => g.Key).DefaultIfEmpty(-1).First();
            _good = _exit == _safe; if (_good) _passed++; else _failed++; _form = _good ? -1 : _exit < 0 ? 1 : _kind[_exit];
            for (int s = 0; s < N; s++) if (_cross[s] == _safe) _hand[s].faults++;   // ce que chacun peut retenir : qui a mis sa croix sur la bonne porte
        }

        /// N : les salles passées. M : combien de fois un piège a eu la table.
        public override LiveResult Result => new LiveResult { Level = _passed >= Goal ? 2 : _passed >= HalfGoal ? 1 : 0, N = _passed, M = _failed };

        protected override void Fill(LiveV v, int seat)
        {
            CubeV m = v.cube; bool open = _phase == 3; float t = Math.Max(0f, T) - _from;
            m.room = _room; m.passed = _passed; m.goal = Goal; m.phase = _phase; m.u = _phase == 1 || _phase == 2 ? 1f : Clamp(t / (_phase == 0 ? Enter : Out), 0f, 1f); m.wait = Wait; m.seal = _seal; m.plates.AddRange(_plate);
            for (int d = 0; d < Doors; d++) { m.looks.Add(LookOf(d, seat)); m.traps.Add(open && d != _safe && d != _seal ? _kind[d] : -1); }
            m.crosses.AddRange(_cross); m.picks.AddRange(_pick); m.safe = open || seat == Possessed && _phase > 0 ? _safe : -1; m.exit = _exit; m.good = _good; m.form = _form;
        }

        // ------------------------------------------------------------------ les robots

        public static float BotLag = 1f; public static int BotMiss = 14, BotLie = 40, BotGrudge = 60;
        private sealed class Hand { public float next; public int room = -1, phase = -1, faults; public bool lies, blind, grudge; }
        private Hand[] _hand = new Hand[0];

        /// Un robot met sa croix sur la porte qui le regarde (il la rate parfois, quand les yeux vont vite), puis sort par celle qui n'a pas de croix. Le
        /// possédé met souvent la sienne sur la bonne porte ou sur celle d'un autre ; qui l'a déjà fait n'est plus cru.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Hand h = _hand[seat]; var hand = new LiveInput(960f, 540f); if (_phase != 1 && _phase != 2) return hand; bool bad = seat == Possessed; LiveInput Do(int door) { hand.act = Click + door; return hand; }
            if (h.room != _room || h.phase != _phase) { if (h.room != _room) { h.lies = R.Next(100) < BotLie; h.blind = _room > 0 && R.Next(100) < BotMiss; h.grudge = R.Next(100) < BotGrudge; } h.room = _room; h.phase = _phase; h.next = (_phase == 1 ? F(1f, 3f) : F(0.8f, 2f)) * BotLag; }
            h.next -= dt; if (h.next > 0f) return hand; h.next = F(0.5f, 1.2f) * BotLag; List<int> free = Enumerable.Range(0, Doors).Where(d => d != _seal).ToList();
            if (_phase == 1)
            {
                if (_cross[seat] >= 0) return hand; if (bad && h.lies) { List<int> taken = free.Where(d => _cross.Contains(d)).ToList(); return Do(taken.Count > 0 && R.Next(2) == 0 ? taken[R.Next(taken.Count)] : _safe); }
                if (h.blind) return R.Next(3) == 0 ? Do(free[R.Next(free.Count)]) : hand; return LookOf(_trap[seat], seat) == 1 ? Do(_trap[seat]) : hand;
            }
            if (_pick[seat] >= 0) return hand;
            // la croix de qui s'est déjà trompé ne compte plus toujours ; sinon, une porte sans croix, celle où l'on est déjà si l'on hésite
            List<int> quiet = free.Where(d => Enumerable.Range(0, N).All(s => _cross[s] != d || s != seat && (_hand[s].faults > 1 || _hand[s].faults > 0 && h.grudge))).Where(d => d != _cross[seat] || bad).ToList(); if (bad) { quiet.Remove(_safe); if (quiet.Count == 0) return Do(_safe); }
            if (quiet.Count == 0) quiet = free.Where(d => d != _cross[seat]).ToList(); List<int> crowd = quiet.Where(d => _pick.Contains(d)).ToList(); return Do(crowd.Count > 0 && !bad ? crowd[0] : quiet[R.Next(quiet.Count)]);
        }
    }
}
