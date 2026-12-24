using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 9 (demande de Loïc du 24 décembre 2026, 13 h 20 : « Trouve-moi des références comme ça […] vas-y, lance tout ça ») :
    // Le Passager en Trop, clin d'œil à Alien. Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== LE PASSAGER EN TROP

    /// Un endroit montré à toute la table. kind : 0 « BLOQUE ICI ! », 1 « ELLE EST LÀ ! » (crié devant l'écran), 2 « SALEM EST LÀ ! ».
    [Serializable]
    public sealed class PassagerMarkV { public int serial, seat, kind; public float x, y, at; }

    [Serializable]
    public sealed class PassagerV
    {
        public List<float> xs = new List<float>(), ys = new List<float>();   // par siège : où il est
        public List<int> state = new List<int>();          // par siège : 0 il court, 1 la chose est sur son visage, 2 il est dans la navette
        public List<float> hug = new List<float>();        // par siège : les secondes pendant lesquelles elle le serre encore
        public int cat, carrier = -1;                      // Salem : 0 il se lave, 1 il file, 2 il est coincé, 3 on le porte, 4 il est dans la navette ; qui le porte
        public float catX, catY, squirm;                   // squirm, 0 à 1 : il se débat dans les bras, à 1 il saute
        public bool screen;                                // je vois la tache : je suis devant l'écran (ou je suis le possédé)
        public int blip; public float blipX, blipY, near;  // le dernier bip, que tout le monde entend : son numéro ; où (0, 0 pour qui n'a pas l'écran) ; à quel point elle est près de quelqu'un, 0 à 1
        public bool foe; public float foeX, foeY;          // la chose elle-même : tout contre moi, ou sur un visage
        public float leave;                                // Salem est à bord : les secondes avant le départ (0 : pas encore)
        public int hugs, caught;                           // combien de câlins ; combien de fois Salem a été attrapé
        public List<PassagerMarkV> marks = new List<PassagerMarkV>();
    }

    /// Le plan du vaisseau : des carrefours reliés par des couloirs, et les conduits que seule la chose emprunte. Il a la forme d'un œil, et l'œuf du
    /// petit déjeuner est dans la pupille. Les mêmes nombres sont en haut de Docs/maquette-vfx/minijeux9.js, qui le dessine.
    public static class Vaisseau
    {
        public const int Navette = 0, Sas = 1, Ecran = 16, Bleue = 17, Jaune = 18, Rouge = 19, Machines = 20;
        public static readonly float[] X = { 150, 345, 480, 625, 960, 1295, 1440, 1295, 960, 625, 700, 835, 960, 1085, 960, 1220, 742, 1178, 1178, 742, 1690 };
        public static readonly float[] Y = { 540, 540, 540, 285, 190, 285, 540, 795, 890, 795, 540, 540, 415, 540, 665, 540, 400, 400, 680, 680, 540 };
        /// Deux par deux : les couloirs, puis les conduits.
        public static readonly int[] Halls = { 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 2, 2, 10, 10, 11, 11, 12, 12, 13, 13, 14, 14, 11, 13, 15, 15, 6, 12, 4, 14, 8, 10, 16, 10, 19, 15, 17, 15, 18, 6, 20 };
        public static readonly int[] Ducts = { 17, 5, 18, 7, 19, 9, 20, 5, 20, 7 };
        public static int Count => X.Length;
        public static readonly List<int>[] Doors = Links(false), Holes = Links(true);
        private static readonly float[,] Walk = Pairs(Doors), Crawl = Pairs(Holes);

        private static List<int>[] Links(bool ducts)
        {
            var near = Enumerable.Range(0, X.Length).Select(_ => new List<int>()).ToArray(); int[] all = ducts ? Halls.Concat(Ducts).ToArray() : Halls;
            for (int i = 0; i < all.Length; i += 2) { if (ducts && (all[i] == Navette || all[i] == Sas)) continue; near[all[i]].Add(all[i + 1]); near[all[i + 1]].Add(all[i]); }   // la navette lui est fermée
            return near;
        }

        public static float Gap(int a, int b) { float dx = X[a] - X[b], dy = Y[a] - Y[b]; return (float)Math.Sqrt(dx * dx + dy * dy); }

        /// Les distances à pied depuis un carrefour. wall : un carrefour muré ; toll : ce que coûte en plus chaque carrefour.
        public static float[] From(int node, List<int>[] net, int wall = -1, float[] toll = null)
        {
            var far = Enumerable.Repeat(1e6f, X.Length).ToArray(); var done = new bool[X.Length]; far[node] = 0f;
            for (; ; )
            {
                int at = -1; for (int i = 0; i < far.Length; i++) if (!done[i] && i != wall && far[i] < 1e6f && (at < 0 || far[i] < far[at])) at = i;
                if (at < 0) return far; done[at] = true;
                foreach (int n in net[at]) { if (n == wall) continue; float d = far[at] + Gap(at, n) + (toll != null ? toll[n] : 0f); if (d < far[n]) far[n] = d; }
            }
        }

        private static float[,] Pairs(List<int>[] net)
        {
            var all = new float[X.Length, X.Length]; for (int a = 0; a < X.Length; a++) { float[] far = From(a, net); for (int b = 0; b < X.Length; b++) all[a, b] = far[b]; }
            return all;
        }

        public static float Far(int a, int b, bool ducts = false) => ducts ? Crawl[a, b] : Walk[a, b];

        /// Un endroit d'un couloir : entre deux carrefours, à s pixels du premier.
        public struct Place
        {
            public int a, b; public float s;
            public Place(int a, int b, float s) { this.a = a; this.b = b; this.s = s; }
            public static Place At(int node) => new Place(node, Holes[node].Count > 0 ? Holes[node][0] : Doors[node][0], 0f);
            public float Whole => Gap(a, b);
            public float Px => X[a] + (X[b] - X[a]) * s / Whole;
            public float Py => Y[a] + (Y[b] - Y[a]) * s / Whole;
            public int Nearest => s * 2f < Whole ? a : b;
            /// La distance jusqu'à un carrefour.
            public float To(int node, bool ducts = false) => Math.Min(s + Far(a, node, ducts), Whole - s + Far(b, node, ducts));
            public float To(Place p, bool ducts = false)
            {
                if (p.a == a && p.b == b) return Math.Abs(p.s - s); if (p.a == b && p.b == a) return Math.Abs(p.Whole - p.s - s);
                return Math.Min(p.s + To(p.a, ducts), p.Whole - p.s + To(p.b, ducts));
            }
            /// Avance vers ce but par le plus court chemin. Vrai : il y est.
            public bool Go(Place goal, float step, bool ducts = false)
            {
                for (int k = 0; k < 12; k++)
                {
                    if (goal.a == b && goal.b == a) goal = new Place(a, b, goal.Whole - goal.s);
                    if (goal.a == a && goal.b == b) { float d = goal.s - s; if (Math.Abs(d) <= step) { s = goal.s; return true; } s += d > 0f ? step : -step; return false; }
                    // le bout du couloir le plus proche du but ; une fois au carrefour, on s'engage sans se retourner
                    bool back = k == 0 && s + Left(a, goal, ducts) < Whole - s + Left(b, goal, ducts); float rest = back ? s : Whole - s; if (rest > step) { s += back ? -step : step; return false; }
                    step -= rest; int at = back ? a : b, next = -1; float best = 1e9f;
                    foreach (int n in (ducts ? Holes : Doors)[at])
                    {
                        float d = goal.a == at && goal.b == n ? goal.s : goal.b == at && goal.a == n ? goal.Whole - goal.s : Gap(at, n) + Left(n, goal, ducts); if (d < best) { best = d; next = n; }
                    }
                    a = at; b = next; s = 0f;
                }
                return false;
            }
            private static float Left(int node, Place goal, bool ducts) => Math.Min(Far(node, goal.a, ducts) + goal.s, Far(node, goal.b, ducts) + goal.Whole - goal.s);
        }

        /// L'endroit d'un couloir le plus proche de ce point de l'écran.
        public static Place Closest(float x, float y)
        {
            Place best = Place.At(Sas); float top = 1e9f;
            for (int i = 0; i < Halls.Length; i += 2)
            {
                int a = Halls[i], b = Halls[i + 1]; float l = Gap(a, b), ux = (X[b] - X[a]) / l, uy = (Y[b] - Y[a]) / l, s = Math.Max(0f, Math.Min(l, (x - X[a]) * ux + (y - Y[a]) * uy)), dx = X[a] + ux * s - x, dy = Y[a] + uy * s - y, d = dx * dx + dy * dy;
                if (d < top) { top = d; best = new Place(a, b, s); }
            }
            return best;
        }
    }

    /// Le Passager en Trop. Au petit déjeuner, l'œuf s'est ouvert tout seul : ce qui en est sorti rampe dans les conduits et adore serrer les visages.
    /// L'équipage doit partir, mais Salem est resté à bord. Le chat file dès qu'on approche : on ne le prend qu'en bouchant toutes ses issues. Un seul
    /// endroit montre la chose, l'écran de la salle verte : celui qui y reste la voit et prévient les autres. Elle saute au visage du plus proche ; un
    /// ami le décolle. Le possédé, elle ne le touche jamais, et elle va où il crie (qui le remarque ?). Salem à bord, il reste dix secondes pour rentrer.
    /// Gestes : clic tenu, ou Go, aller là ; Mark, montrer cet endroit à toute la table.
    public sealed class LivePassager : LiveGame
    {
        public const int Go = 1, Mark = 2;
        public static float Seconds = 55f, Seconds3 = 60f, Speed = 250f, Loaded = 215f, CatSpeed = 350f, CatSpeed3 = 300f, Tired = 0.97f, Worn = 0.6f, FoeSpeed = 130f, FoeMore = 45f, Scare = 510f, Touch = 58f, HugTime = 7f, Nap = 5f, Struggle = 9f, Leave = 10f, Sweep = 1.2f, BotLag = 0.45f, BotMiss = 0.2f, CallTime = 5f, CallMore = 1.8f;
        public static readonly string[] Cries = { "BLOQUE ICI !", "ELLE EST LÀ !", "SALEM EST LÀ !" };

        private sealed class Pawn { public Vaisseau.Place at, goal; public float hug; public bool walks; }
        private Pawn[] _pawn = new Pawn[0];
        private readonly List<PassagerMarkV> _marks = new List<PassagerMarkV>();
        private Vaisseau.Place _foe; private int _prey = -1, _hugger = -1; private float _rest = 3f, _think, _call; private Vaisseau.Place _callAt;
        private int _catAt, _catTo = -1, _cat, _carrier = -1, _runs, _hugs, _caught, _serial, _blip; private float _catS, _carry, _wild, _blipX, _blipY, _near, _cap = 1000f, _sweep;

        public override float Length => Math.Min(N < 4 ? Seconds3 : Seconds, _cap);
        public bool CatAboard => _cat == 4;
        public int Hugs => _hugs;
        public int Caught => _caught;
        public int Carrier => _carrier;
        public float FoeX => _foe.Px;
        public float FoeY => _foe.Py;
        public float CatX => _cat == 3 ? _pawn[_carrier].at.Px : _cat == 4 ? Vaisseau.X[0] : _catTo < 0 ? Vaisseau.X[_catAt] : Lerp(Vaisseau.X[_catAt], Vaisseau.X[_catTo], _catS / Vaisseau.Gap(_catAt, _catTo));
        public float CatY => _cat == 3 ? _pawn[_carrier].at.Py : _cat == 4 ? Vaisseau.Y[0] : _catTo < 0 ? Vaisseau.Y[_catAt] : Lerp(Vaisseau.Y[_catAt], Vaisseau.Y[_catTo], _catS / Vaisseau.Gap(_catAt, _catTo));
        public Vaisseau.Place PlaceOf(int seat) => _pawn[seat].at;
        public bool Aboard(int seat) => _pawn[seat].at.Px < 245f;
        public bool AtScreen(int seat) => _pawn[seat].hug <= 0f && _pawn[seat].at.To(Vaisseau.Ecran) < 60f;
        public int AboardCount => Enumerable.Range(0, N).Count(Aboard);
        private static float Lerp(float a, float b, float u) => a + (b - a) * u;
        private Vaisseau.Place CatPlace => _cat == 3 ? _pawn[_carrier].at : _catTo < 0 ? Vaisseau.Place.At(_catAt) : new Vaisseau.Place(_catAt, _catTo, _catS);

        protected override void Setup()
        {
            // tout le monde est à table, autour de l'œuf ; Salem est de l'autre côté du vaisseau, et la chose dans un conduit, plus loin encore
            _pawn = Enumerable.Range(0, N).Select(s => { Vaisseau.Place p = Vaisseau.Place.At(N < 4 ? new[] { 11, 12, 14 }[s % 3] : 11 + s % 4); return new Pawn { at = p, goal = p }; }).ToArray();
            _catAt = new[] { 5, 7, Vaisseau.Machines }[R.Next(3)]; _foe = Vaisseau.Place.At(new[] { Vaisseau.Bleue, Vaisseau.Jaune }[R.Next(2)]); _hand = Enumerable.Range(0, N).Select(_ => new Hand { next = F(1.2f, 4f) }).ToArray();
            _watch = Possessed >= 0 && R.Next(100) < 35 ? Possessed : R.Next(N);   // le possédé se propose volontiers
        }

        protected override void Act(int seat, LiveInput i)
        {
            Pawn p = _pawn[seat];
            if (i.act == Go) { p.goal = Vaisseau.Closest(i.x, i.y); p.walks = true; return; }
            if (i.act != Mark) return;
            Vaisseau.Place at = Vaisseau.Closest(i.x, i.y); float x = i.x, y = i.y; int kind = AtScreen(seat) ? 1 : _cat < 3 && Len(x - CatX, y - CatY) < 130f ? 2 : 0;
            if (!Bark(seat, Cries[kind])) return;
            if (Len(at.Px - x, at.Py - y) < 120f) { x = at.Px; y = at.Py; }
            if (seat == Possessed) { _call = CallTime; _callAt = at; _rest = Math.Min(_rest, 0.8f); _think = 0f; }   // elle va où il crie, et personne d'autre ne le sait
            _marks.RemoveAll(m => m.seat == seat); _marks.Add(new PassagerMarkV { serial = ++_serial, seat = seat, kind = kind, x = x, y = y, at = T });
        }

        protected override void Tick(float dt)
        {
            _marks.RemoveAll(m => T - m.at > 2.5f); _wild = Math.Max(0f, _wild - dt);
            for (int s = 0; s < N; s++)
            {
                Pawn p = _pawn[s]; if (p.hug > 0f) { p.hug -= dt; if (p.hug <= 0f) LetGo(s); continue; }
                if (In[s].held) { p.goal = Vaisseau.Closest(In[s].x, In[s].y); p.walks = true; }
                if (p.walks && p.at.Go(p.goal, (_carrier == s ? Loaded : Speed) * dt)) p.walks = false;
            }
            MoveCat(dt); MoveFoe(dt);
            // l'écran balaie le vaisseau de gauche à droite : à chaque passage sur la chose, un bip que tout le monde entend
            float line = _sweep; _sweep = (T / Sweep % 1f) * 1920f; float fx = _foe.Px; bool pass = line <= _sweep ? fx > line && fx <= _sweep : fx > line || fx <= _sweep;
            if (pass) { _blip++; _blipX = fx; _blipY = _foe.Py; List<int> free = Enumerable.Range(0, N).Where(s => s != Possessed && !Aboard(s)).ToList(); _near = free.Count == 0 ? 0f : Clamp(1f - (free.Min(s => _foe.To(_pawn[s].at, true)) - 60f) / 800f, 0f, 1f); }
            if (CatAboard && AboardCount >= N) Finish();
        }

        // ------------------------------------------------------------------ Salem

        /// Il passe par les conduits, lui aussi ; et la navette sent le panier, il n'y va jamais tout seul.
        private static List<int>[] CatNet => Vaisseau.Holes;
        /// Il n'est plus tout jeune : à chaque carrefour, il court un peu moins vite.
        private float CatNow => (N < 4 ? CatSpeed3 : CatSpeed) * Math.Max(Worn, (float)Math.Pow(Tired, _runs));
        private bool InDuct => _catTo >= 0 && !Vaisseau.Doors[_catAt].Contains(_catTo);

        private void MoveCat(float dt)
        {
            if (_cat == 4) return;
            if (_cat == 3)
            {
                Pawn p = _pawn[_carrier]; _carry += dt;
                if (Aboard(_carrier)) { _cat = 4; _carrier = -1; _cap = T + Leave; return; }
                if (_carry > Struggle) Jump(); return;
            }
            float cx = CatX, cy = CatY;
            if (_wild <= 0f && !InDuct) for (int s = 0; s < N; s++) if (_pawn[s].hug <= 0f && Len(_pawn[s].at.Px - cx, _pawn[s].at.Py - cy) < Touch) { _cat = 3; _carrier = s; _carry = 0f; _catTo = -1; _caught++; return; }
            if (_catTo >= 0)
            {
                // quelqu'un arrive en face dans ce couloir : demi-tour
                float whole = Vaisseau.Gap(_catAt, _catTo);
                if (_wild <= 0f && Threats().Any(t => (t.a == _catAt && t.b == _catTo && t.s > _catS || t.a == _catTo && t.b == _catAt && t.Whole - t.s > _catS)))
                {
                    int was = _catAt; _catAt = _catTo; _catTo = was; _catS = whole - _catS;
                    if (Threats().Any(t => (t.a == _catAt && t.b == _catTo && t.s > _catS || t.a == _catTo && t.b == _catAt && t.Whole - t.s > _catS))) { _cat = 2; was = _catAt; _catAt = _catTo; _catTo = was; _catS = whole - _catS; return; }   // des deux côtés : il est coincé
                }
                _cat = 1; _catS += CatNow * dt; if (_catS < whole) return;
                _catAt = _catTo; _catTo = -1; _catS = 0f;
            }
            List<Vaisseau.Place> fear = Threats(); float danger = fear.Count == 0 ? 1e6f : fear.Min(t => t.To(_catAt));
            if (danger > Scare && _wild <= 0f) { _cat = 0; return; }
            // il prend l'issue libre d'où il pourra encore aller le plus loin : les carrefours qu'il atteint avant tout le monde
            int best = -1; float top = 0f; float mine = CatNow; float[] theirs = Enumerable.Range(0, Vaisseau.Count).Select(k => fear.Min(t => t.To(k))).ToArray();
            foreach (int n in CatNet[_catAt])
            {
                float[] far = Vaisseau.From(n, CatNet, _catAt); float gap = Vaisseau.Gap(_catAt, n), d = 900f; bool shut = false;
                foreach (Vaisseau.Place t in fear)
                {
                    if (t.a == _catAt && t.b == n && t.s > 1f || t.b == _catAt && t.a == n && t.Whole - t.s > 1f) { shut = true; break; }
                    float reach = Math.Min(t.a == _catAt ? 1e6f : far[t.a] + t.s, t.b == _catAt ? 1e6f : far[t.b] + t.Whole - t.s); d = Math.Min(d, reach);
                }
                if (shut || d * mine < (gap + 60f) * Speed) continue;   // un autre y sera avant lui
                float worth = d * 0.3f + F(0f, 60f) + 1000f; for (int k = 2; k < far.Length; k++) if (k != _catAt && CatNet[k].Count > 1 && (far[k] + gap) * Speed < theirs[k] * mine) worth += 100f;
                if (worth > top) { top = worth; best = n; }
            }
            if (best < 0) { _cat = 2; return; }
            _runs++; _cat = 1; _catTo = best; _catS = 0f;
        }

        /// Ce qui lui fait peur : les joueurs libres, et la chose.
        private List<Vaisseau.Place> Threats()
        {
            List<Vaisseau.Place> all = Enumerable.Range(0, N).Where(s => _pawn[s].hug <= 0f).Select(s => _pawn[s].at).ToList(); if (_rest <= 0f && _hugger < 0) all.Add(_foe); return all;
        }

        private void Jump()
        {
            Vaisseau.Place p = _pawn[_carrier].at; int near = p.Nearest; if (near <= Vaisseau.Sas) near = 2;
            _catAt = near; _catTo = -1; _catS = 0f; _cat = 1; _carrier = -1; _wild = 1.4f;
        }

        // ------------------------------------------------------------------ la chose

        private void MoveFoe(float dt)
        {
            if (_hugger >= 0)
            {
                for (int s = 0; s < N; s++) if (s != _hugger && _pawn[s].hug <= 0f && Len(_pawn[s].at.Px - _pawn[_hugger].at.Px, _pawn[s].at.Py - _pawn[_hugger].at.Py) < 66f) { LetGo(_hugger); break; }   // un ami la décolle
                return;
            }
            _call -= dt; if (_rest > 0f) { _rest -= dt; return; }
            _think -= dt; List<int> free = Enumerable.Range(0, N).Where(s => s != Possessed && !Aboard(s) && _pawn[s].hug <= 0f).ToList(); if (free.Count == 0) return;   // le possédé, elle le reconnaît : elle ne le serre jamais
            if (_think <= 0f || !free.Contains(_prey)) { _think = 1.5f; _prey = _call > 0f ? free.OrderBy(s => _callAt.To(_pawn[s].at, true)).First() : free.OrderBy(s => _foe.To(_pawn[s].at, true) - (s == _carrier ? 420f : 0f) + (AtScreen(s) ? 420f : 0f)).First(); }
            _foe.Go(_pawn[_prey].at, (FoeSpeed + FoeMore * Math.Max(0f, T) / 60f) * (_call > 0f ? CallMore : 1f) * dt, true);
            foreach (int s in free) if (Len(_pawn[s].at.Px - _foe.Px, _pawn[s].at.Py - _foe.Py) < 50f)
            {
                _hugs++; _hugger = s; _pawn[s].hug = HugTime; _pawn[s].walks = false; if (_carrier == s) Jump(); break;
            }
        }

        private void LetGo(int seat)
        {
            _pawn[seat].hug = 0f; if (_hugger != seat) return; _hugger = -1; _rest = Nap; _prey = -1;
            // elle file dans le conduit le plus loin de tout le monde
            int[] holes = Vaisseau.Ducts.Distinct().ToArray(); _foe = Vaisseau.Place.At(holes.OrderByDescending(h => Enumerable.Range(0, N).Where(s => !Aboard(s)).Select(s => _pawn[s].at.To(h)).DefaultIfEmpty(0f).Min()).First());
        }

        /// N : les câlins. M : les sièges restés dehors (un bit par siège), et 256 si Salem n'est pas à bord.
        public override LiveResult Result => new LiveResult { Level = CatAboard && AboardCount >= N - 1 ? 2 : CatAboard || AboardCount >= N - 1 ? 1 : 0, N = _hugs, M = Enumerable.Range(0, N).Where(s => !Aboard(s)).Sum(s => 1 << s) + (CatAboard ? 0 : 256) };

        protected override void Fill(LiveV v, int seat)
        {
            PassagerV m = v.passager; bool screen = seat == Possessed || AtScreen(seat);
            for (int s = 0; s < N; s++) { m.xs.Add(_pawn[s].at.Px); m.ys.Add(_pawn[s].at.Py); m.hug.Add(Math.Max(0f, _pawn[s].hug)); m.state.Add(_pawn[s].hug > 0f ? 1 : Aboard(s) ? 2 : 0); }
            m.cat = _cat; m.carrier = _carrier; m.catX = CatX; m.catY = CatY; m.squirm = _cat == 3 ? Clamp(_carry / Struggle, 0f, 1f) : 0f; m.leave = CatAboard && !Over ? Math.Max(0f, Length - T) : 0f; m.hugs = _hugs; m.caught = _caught;
            m.screen = screen; m.blip = _blip; m.near = _near; if (screen) { m.blipX = _blipX; m.blipY = _blipY; }
            bool close = _hugger >= 0 || _rest <= 0f && Len(_foe.Px - _pawn[seat].at.Px, _foe.Py - _pawn[seat].at.Py) < 115f && !Aboard(seat); m.foe = close; if (close) { m.foeX = _hugger >= 0 ? _pawn[_hugger].at.Px : _foe.Px; m.foeY = _hugger >= 0 ? _pawn[_hugger].at.Py : _foe.Py; }
            foreach (PassagerMarkV k in _marks) m.marks.Add(k);
        }

        // ------------------------------------------------------------------ les robots

        private sealed class Hand { public float next, x = 960f, y = 540f, cry; }
        private Hand[] _hand = new Hand[0];
        private int _watch;   // qui garde l'écran, quand les robots choisissent

        /// Un robot garde l'écran et montre la chose ; les autres arrivent sur Salem chacun par un côté, décollent celui qu'elle serre, et rentrent.
        /// Le possédé arrive par le même côté que les autres, et devant l'écran il montre souvent le mauvais couloir.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Hand h = _hand[seat]; Pawn me = _pawn[seat]; bool bad = seat == Possessed; h.next -= dt; var hand = new LiveInput(h.x, h.y, true); if (me.hug > 0f || h.next > 0f) return hand; h.next = F(0.6f, 1.4f) * BotLag;
            if (seat != _watch && !bad && Dodge(seat, h, me, out LiveInput away)) return away;
            bool home = CatAboard || Length - T < me.at.To(0) / Speed + 1.6f;
            if (home) return To(h, Vaisseau.Place.At(0), me, null, bad && CatAboard && AboardCount < N - 1);
            if (_carrier == seat) return To(h, Vaisseau.Place.At(bad && _hugs % 2 == 0 ? Vaisseau.Rouge : 0), me, Fear(seat), false);
            if (seat == _watch && _carrier != seat)
            {
                if (!AtScreen(seat)) return To(h, Vaisseau.Place.At(Vaisseau.Ecran), me, Fear(seat), false);
                h.cry -= 0.3f; if (_near > 0.55f && h.cry <= 0f && _blip > 0)
                {
                    h.cry = F(1f, 1.5f); bool lie = bad && R.Next(100) < 60; hand.act = Mark; hand.held = false; hand.x = lie ? 1920f - _blipX : _blipX; hand.y = lie ? 1080f - _blipY : _blipY; return hand;
                }
                return To(h, Vaisseau.Place.At(Vaisseau.Ecran), me, null, false);
            }
            // le possédé crie « BLOQUE ICI ! » tout près de celui qui porte Salem, ou de celui qui va le prendre : elle y va
            if (bad && (h.cry -= 0.6f * BotLag) <= 0f && _hugger < 0)
            {
                int goat = _carrier >= 0 ? _carrier : Enumerable.Range(0, N).Where(s => s != seat && s != _watch && !Aboard(s)).OrderBy(s => _pawn[s].at.To(CatPlace)).DefaultIfEmpty(-1).First();
                if (goat >= 0) { h.cry = F(2.6f, 4.6f); hand.act = Mark; hand.held = false; hand.x = _pawn[goat].at.Px + F(-40f, 40f); hand.y = _pawn[goat].at.Py + F(-40f, 40f); return hand; }
            }
            // un ami est serré : le plus proche des coureurs libres le décolle
            if (_hugger >= 0 && !bad)
            {
                int save = Enumerable.Range(0, N).Where(s => s != _hugger && s != _watch && s != _carrier && _pawn[s].hug <= 0f && s != Possessed).OrderBy(s => _pawn[s].at.To(_pawn[_hugger].at)).DefaultIfEmpty(-1).First();
                if (save == seat && me.at.To(_pawn[_hugger].at) < 520f) return To(h, _pawn[_hugger].at, me, null, false);
            }
            if (_carrier >= 0) return To(h, Vaisseau.Place.At(0), me, Fear(seat), bad);   // Salem est dans les bras de quelqu'un : on rentre avec lui
            if (bad && T % 14f < 7f) return To(h, Vaisseau.Place.At(T % 28f < 14f ? Vaisseau.Rouge : Vaisseau.Jaune), me, null, false);   // il « cherche » dans une chambre vide
            Vaisseau.Place cat = CatPlace; var toll = Fear(seat) ?? new float[Vaisseau.Count];
            if (_cat == 0 && !bad)
            {
                // Salem se lave : chacun va attendre à une issue, juste assez loin pour ne pas lui faire peur ; tous en place, ils avancent ensemble
                int[] gates = Plan(); int door = gates[seat]; bool ready = Enumerable.Range(0, N).All(s => gates[s] < 0 || s == Possessed || Through(s, gates[s]) < Scare + 110f);
                if (door >= 0)
                {
                    float way = Through(seat, door); if (!ready && way < Scare + 60f) return To(h, me.at, me, null, way < Scare + 40f && me.at.To(_catAt) > Scare);
                    foreach (int n in CatNet[_catAt]) if (n != door) toll[n] += 1400f;
                    return To(h, Vaisseau.Doors[_catAt].Contains(door) && me.at.To(door) < 20f ? cat : Vaisseau.Place.At(door), me, toll, false);
                }
            }
            // il file : chacun son côté ; celui qui est plus près que moi a déjà pris le sien
            if (!bad && F(0f, 1f) >= BotMiss) foreach (int s in Enumerable.Range(0, N).Where(s => s != seat && s != _watch && _pawn[s].hug <= 0f).Where(s => { float a = _pawn[s].at.To(cat), b = me.at.To(cat); return a < b || a == b && s < seat; }))
            {
                Vaisseau.Place o = _pawn[s].at; int door = _catTo >= 0 ? (o.To(_catAt) + _catS < o.To(_catTo) + cat.Whole - _catS ? _catAt : _catTo) : Vaisseau.Doors[_catAt].OrderBy(n => o.To(n) + Vaisseau.Gap(n, _catAt)).First();
                toll[door] += 1400f;
            }
            return To(h, cat, me, toll, false);
        }

        /// Elle est là, tout près, ou quelqu'un vient de le crier : le robot s'écarte par le carrefour qui l'en éloigne le plus.
        private bool Dodge(int seat, Hand h, Pawn me, out LiveInput away)
        {
            away = null; Vaisseau.Place from; bool seen = _rest <= 0f && _hugger < 0 && Len(_foe.Px - me.at.Px, _foe.Py - me.at.Py) < 115f; PassagerMarkV mark = _marks.LastOrDefault(m => m.kind == 1 && m.seat != seat && T - m.at < 1.6f);
            if (seen) from = _foe; else if (mark != null) from = Vaisseau.Closest(mark.x, mark.y); else return false;
            if (me.at.To(from) > (seen ? 200f : 280f)) return false;
            int best = -1; float top = 0f; foreach (int n in new[] { me.at.a, me.at.b }.Concat(me.at.s < 14f ? Vaisseau.Doors[me.at.a] : me.at.Whole - me.at.s < 14f ? Vaisseau.Doors[me.at.b] : new List<int>())) { float d = from.To(n) - me.at.To(n); if (d > top && me.at.To(n) > 14f) { top = d; best = n; } }
            if (best < 0) return false; away = To(h, Vaisseau.Place.At(best), me, null, false); return true;
        }

        /// Ce qu'il me reste à marcher pour arriver sur Salem par cette issue.
        private float Through(int seat, int door) => _pawn[seat].at.To(door) + Vaisseau.Gap(door, _catAt);

        /// L'issue de Salem que chaque robot coureur va boucher (-1 : aucune), la plus proche de lui qui reste.
        private int[] Plan()
        {
            int[] gates = Enumerable.Repeat(-1, N).ToArray(); List<int> doors = CatNet[_catAt].ToList(), runners = Enumerable.Range(0, N).Where(s => s != _watch && _pawn[s].hug <= 0f && !Aboard(s)).ToList();
            while (doors.Count > 0 && runners.Count > 0)
            {
                var pick = runners.SelectMany(s => doors.Select(d => (s, d))).OrderBy(k => Through(k.s, k.d)).First(); gates[pick.s] = pick.d; runners.Remove(pick.s); doors.Remove(pick.d);
            }
            return gates;
        }

        /// Les carrefours qu'il vaut mieux éviter : près du dernier « ELLE EST LÀ ! ».
        private float[] Fear(int seat)
        {
            PassagerMarkV mark = _marks.LastOrDefault(m => m.kind == 1 && m.seat != seat); if (mark == null) return null;
            var toll = new float[Vaisseau.Count]; for (int n = 0; n < toll.Length; n++) if (Len(Vaisseau.X[n] - mark.x, Vaisseau.Y[n] - mark.y) < 230f) toll[n] = 900f; return toll;
        }

        /// La patte du robot montre le prochain carrefour de sa route, ou le but s'il est dans son couloir.
        private LiveInput To(Hand h, Vaisseau.Place goal, Pawn me, float[] toll, bool idle)
        {
            if (idle) return new LiveInput(h.x = me.at.Px, h.y = me.at.Py, true);
            bool same = goal.a == me.at.a && goal.b == me.at.b || goal.a == me.at.b && goal.b == me.at.a; if (same || toll == null) { h.x = goal.Px; h.y = goal.Py; return new LiveInput(h.x, h.y, true); }
            float[] a = Vaisseau.From(goal.a, Vaisseau.Doors, -1, toll), b = Vaisseau.From(goal.b, Vaisseau.Doors, -1, toll); float Left(int n) => Math.Min(a[n] + goal.s, b[n] + goal.Whole - goal.s);
            int next = me.at.s + Left(me.at.a) <= me.at.Whole - me.at.s + Left(me.at.b) ? me.at.a : me.at.b;
            if (Len(Vaisseau.X[next] - me.at.Px, Vaisseau.Y[next] - me.at.Py) < 14f)
            {
                int at = next; if (at == goal.a || at == goal.b) { h.x = goal.Px; h.y = goal.Py; return new LiveInput(h.x, h.y, true); }
                next = Vaisseau.Doors[at].OrderBy(n => Vaisseau.Gap(at, n) + toll[n] + Left(n)).First();
            }
            h.x = Vaisseau.X[next]; h.y = Vaisseau.Y[next]; return new LiveInput(h.x, h.y, true);
        }
    }
}
