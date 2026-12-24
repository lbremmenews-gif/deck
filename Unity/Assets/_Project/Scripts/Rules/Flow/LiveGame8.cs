using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 8 (demande de Loïc du 24 décembre 2026, 13 h 20 : « aussi une référence à Saw, vas-y, lance tout ça ») : Seau, clin d'œil à Saw.
    // Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== SEAU

    /// Un objet en l'air, d'un joueur vers un autre.
    [Serializable]
    public sealed class SeauFlyV { public int serial, from, to, kind; public float u; public bool back; }

    [Serializable]
    public sealed class SeauV
    {
        public int locks, need, freed, opened;                 // les cadenas de chacun ; combien de joueurs il faut libérer ; où l'on en est
        public List<int> open = new List<int>();               // par siège : combien de ses cadenas sont ouverts
        public List<int> shapes = new List<int>();             // par siège : la forme du cadenas du moment ; -1 : je n'ai pas le droit de la voir, ou il est libre
        public List<float> glue = new List<float>();           // par siège : les secondes pendant lesquelles sa patte colle encore
        public List<int> tub = new List<int>();                // ma baignoire, du fond vers le dessus, cinq nombres par objet : numéro, genre, x, y, angle
        public int hold = -1;                                  // le numéro de l'objet que je tiens
        public List<SeauFlyV> flights = new List<SeauFlyV>();
        public int stamp, stampKind, stampSeat = -1, stampFrom = -1, stampShape = -1;   // la dernière clé arrivée : 1 le cadenas s'ouvre, 0 mauvaise clé
        public float lost;                                     // les secondes perdues à cause des mauvaises clés
    }

    /// Seau. Une marionnette a enchaîné tout le monde dans une salle de bains, un seau de colle et de plumes au-dessus de chaque tête. Chacun a trois
    /// cadenas, l'un après l'autre, et voit seul la forme de sa serrure ; ses clés sont au fond des baignoires des autres, sous les canards et les
    /// saucisses. On crie la forme qu'il faut, on fouille, on lance la clé. Une mauvaise clé : trois secondes de moins pour tout le monde, la patte
    /// qui l'a lancée colle un moment, et la vraie forme s'affiche pour tous (un mensonge se voit). À la fin, les seaux se renversent sur ceux qui restent.
    /// Gestes : Grab + un numéro, prendre cet objet ; Drop, le lâcher là ; Throw + un siège, le lui lancer ; Need, crier la forme de mon cadenas ;
    /// Have + un numéro, crier que j'ai cette clé.
    public sealed class LiveSeau : LiveGame
    {
        public const int Locks = 3, Need = 1, Drop = 2, Throw = 10, Grab = 1000, Have = 5000, KeyKind = 100, Junk = 16;
        public static float Seconds = 60f, Seconds3 = 48f, Fly = 0.55f, Penalty = 3f, GlueTime = 3f, Slack = 0.25f, ShowTime = 4f, LastChance = 8f;
        /// La baignoire : là où tombent les objets, et la limite au-delà de laquelle un objet lâché s'en va. Au-dessus de Line, on vise un joueur.
        public const float X0 = 520f, X1 = 1400f, Y0 = 640f, Y1 = 880f, EdgeX0 = 452f, EdgeX1 = 1468f, EdgeY0 = 580f, EdgeY1 = 936f, Line = 545f;

        /// Deux par deux, elles se ressemblent : on se trompe quand on va trop vite.
        public static readonly string[] Shapes = { "LE CŒUR", "LA FRAISE", "LA LUNE", "LE CROISSANT", "L'ÉTOILE", "L'ÉTOILE DE MER", "LE POISSON", "LE BONBON", "L'OS", "LE NŒUD PAPILLON", "LA MAIN", "LE CACTUS" };
        public static string Wants(int shape) => "IL ME FAUT " + Shapes[shape] + " !";
        public static string Has(int shape) => "J'AI " + Shapes[shape] + " !";

        /// La taille de chaque objet : canard, saucisses, chaussette, poisson, éponge, dentier, ventouse, banane, ours, savon, théière, culotte, masque de plongée, bras de bois, sardines, œil de verre.
        public static readonly int[] W = { 176, 236, 150, 216, 160, 156, 112, 196, 176, 156, 210, 206, 206, 240, 180, 120 }, H = { 156, 120, 180, 116, 112, 116, 226, 126, 196, 106, 160, 140, 150, 106, 124, 120 };
        public const int KeyW = 178, KeyH = 88;
        public static float WidthOf(int kind) => kind >= KeyKind ? KeyW : W[kind];
        public static float HeightOf(int kind) => kind >= KeyKind ? KeyH : H[kind];

        /// Le point est-il sur cet objet ? (l'angle est en degrés, dans le sens de la montre)
        public static bool On(int kind, float ix, float iy, int angle, float x, float y, float size = 1f)
        {
            double a = -angle * Math.PI / 180.0; float dx = x - ix, dy = y - iy, c = (float)Math.Cos(a), s = (float)Math.Sin(a), u = (dx * c - dy * s) / (WidthOf(kind) * 0.5f * size), v = (dx * s + dy * c) / (HeightOf(kind) * 0.5f * size);
            return kind >= KeyKind ? Math.Abs(u) < 1f && Math.Abs(v) < 1f : u * u + v * v < 1f;
        }

        /// Le numéro de l'objet du dessus, à cet endroit d'une baignoire (cinq nombres par objet) ; -1 : rien.
        public static int Top(List<int> tub, float x, float y)
        {
            for (int k = tub.Count - 5; k >= 0; k -= 5) if (On(tub[k + 1], tub[k + 2], tub[k + 3], tub[k + 4], x, y)) return tub[k];
            return -1;
        }

        private sealed class Item { public int id, kind, angle; public float x, y; }
        private sealed class Flight { public int serial, from, to; public Item item; public float u; public bool back; }

        private List<Item>[] _tub = new List<Item>[0];
        private int[,] _lock = new int[0, 0];
        private int[] _open = new int[0], _hold = new int[0], _said = new int[0];
        private float[] _glue = new float[0], _show = new float[0], _slip = new float[0];
        private readonly List<Flight> _flights = new List<Flight>();
        private int _ids, _serial, _stamp, _stampKind, _stampSeat = -1, _stampFrom = -1, _stampShape = -1;
        private float _lost, _cap = 1000f;

        private float Whole => N < 4 ? Seconds3 : Seconds;
        public override float Length => Math.Min(Whole - _lost, _cap);
        public int NeedFree => Math.Max(1, N - 1);
        public int Freed => _open.Count(k => k >= Locks);
        public int Opened => _open.Sum();
        public float Lost => _lost;
        /// Pour les essais : la forme du cadenas du moment (-1 : libre), et les clés qui sont dans une baignoire.
        public int Shape(int seat) => _open[seat] >= Locks ? -1 : _lock[seat, _open[seat]];
        public IEnumerable<KeyValuePair<int, int>> KeysOf(int seat) => _tub[seat].Where(k => k.kind >= KeyKind).Select(k => new KeyValuePair<int, int>(k.id, k.kind - KeyKind));
        public int CountOf(int seat) => _tub[seat].Count;

        protected override void Setup()
        {
            _tub = Enumerable.Range(0, N).Select(_ => new List<Item>()).ToArray(); _open = new int[N]; _hold = Enumerable.Repeat(-1, N).ToArray(); _said = Enumerable.Repeat(-1, N).ToArray(); _glue = new float[N]; _show = new float[N]; _slip = new float[N];
            _hand = Enumerable.Range(0, N).Select(_ => new Hand()).ToArray(); _lock = new int[N, Locks];
            // à chaque tour de cadenas, deux paires de formes qui se ressemblent : la bonne clé de l'un a l'air d'être celle de l'autre
            List<int> pairs = Enumerable.Range(0, Shapes.Length / 2).ToList(); R.Shuffle(pairs);
            for (int k = 0; k < Locks; k++)
            {
                var four = new List<int> { pairs[2 * k] * 2, pairs[2 * k] * 2 + 1, pairs[2 * k + 1] * 2, pairs[2 * k + 1] * 2 + 1 }; List<int> seats = Enumerable.Range(0, N).ToList(); R.Shuffle(seats);
                for (int i = 0; i < N; i++) _lock[seats[i], k] = four[i % 4];
                // chaque clé est en double, dans deux baignoires, jamais dans celle de son cadenas : le possédé peut en cacher une, pas les deux
                for (int s = 0; s < N; s++) for (int d = 1; d < N; d++) if (N < 4 || d != 1 + k % 3) Put((s + d) % N, KeyKind + _lock[s, k]);
            }
            for (int s = 0; s < N; s++)
            {
                List<int> cells = Enumerable.Range(0, 24).ToList(); R.Shuffle(cells);
                foreach (int c in cells) { Item k = Put(s, NextJunk()); k.x = X0 + (X1 - X0) * (c % 6 + F(0.1f, 0.9f)) / 6f; k.y = Y0 + (Y1 - Y0) * (c / 6 + F(0.1f, 0.9f)) / 4f; }
                // les clés sont au fond ; une ou deux dépassent
                List<Item> keys = _tub[s].Where(k => k.kind >= KeyKind).ToList(), rest = _tub[s].Where(k => k.kind < KeyKind).ToList(); R.Shuffle(keys);
                for (int i = 0; i < keys.Count; i++) { keys[i].x = X0 + (X1 - X0) * (i % 3 + F(0.15f, 0.85f)) / 3f; keys[i].y = Y0 + (Y1 - Y0) * (i / 3 % 2 + F(0.15f, 0.85f)) / 2f; }
                for (int i = 0; i < keys.Count; i++) rest.Insert(i == 0 ? rest.Count / 2 : R.Next(4), keys[i]);
                _tub[s] = rest;
            }
        }

        private readonly List<int> _bag = new List<int>();
        /// Les objets sortent d'un sac : on les voit tous avant d'en revoir un.
        private int NextJunk() { if (_bag.Count == 0) { _bag.AddRange(Enumerable.Range(0, Junk)); R.Shuffle(_bag); } int k = _bag[_bag.Count - 1]; _bag.RemoveAt(_bag.Count - 1); return k; }

        private Item Put(int seat, int kind)
        {
            var k = new Item { id = ++_ids, kind = kind, angle = kind == 6 ? R.Next(121) - 60 : R.Next(81) - 40, x = F(X0, X1), y = F(Y0, Y1) };
            _tub[seat].Add(k); return k;
        }

        private Item Find(int seat, int id) => id < 0 ? null : _tub[seat].FirstOrDefault(k => k.id == id);

        protected override void Act(int seat, LiveInput i)
        {
            if (i.act == Need) { int want = Shape(seat); if (want >= 0 && Bark(seat, Wants(_lie[seat] >= 0 ? _lie[seat] : want))) _said[seat] = _lie[seat] >= 0 ? _lie[seat] : want; return; }
            if (i.act >= Have) { Item k = Find(seat, i.act - Have); if (k != null && k.kind >= KeyKind) Bark(seat, Has(k.kind - KeyKind)); return; }
            if (i.act >= Grab)
            {
                Item k = Find(seat, i.act - Grab); if (k == null || _glue[seat] > 0f) return;
                Let(seat); _hold[seat] = k.id; _slip[seat] = 0f; _tub[seat].Remove(k); _tub[seat].Add(k); return;   // ce qu'on prend passe sur le dessus
            }
            Item held = Find(seat, _hold[seat]); if (held == null) return;
            held.x = i.x; held.y = i.y; int to = i.act - Throw;
            if (i.act >= Throw && to < N && to != seat) { _hold[seat] = -1; _tub[seat].Remove(held); _flights.Add(new Flight { serial = ++_serial, from = seat, to = to, item = held }); }
            else Let(seat);
        }

        /// Lâcher ce qu'on tient : dans la baignoire, il y reste ; dehors, un objet s'en va, une clé reste où on l'a posée.
        private void Let(int seat)
        {
            Item k = Find(seat, _hold[seat]); _hold[seat] = -1; if (k == null) return;
            bool inside = k.x > EdgeX0 && k.x < EdgeX1 && k.y > EdgeY0 && k.y < EdgeY1;
            if (k.kind < KeyKind) { if (!inside) _tub[seat].Remove(k); return; }
            k.x = Clamp(k.x, 120f, 1800f); k.y = Clamp(k.y, Line + 60f, 940f);
        }

        protected override void Tick(float dt)
        {
            for (int s = 0; s < N; s++)
            {
                _glue[s] = Math.Max(0f, _glue[s] - dt); _show[s] = Math.Max(0f, _show[s] - dt);
                Item k = Find(s, _hold[s]); if (k == null) continue;
                if (In[s].held && _glue[s] <= 0f) { k.x = In[s].x; k.y = In[s].y; _slip[s] = 0f; }
                else if (_glue[s] > 0f || (_slip[s] += dt) > Slack) Let(s);   // la patte s'ouvre : l'ordre de lancer arrive juste après, souvent dans un autre message
            }
            foreach (Flight f in _flights.ToList())
            {
                f.u += dt / Fly; if (f.u < 1f) continue;
                if (f.back) { _flights.Remove(f); f.item.x = F(X0 + 200f, X1 - 200f); f.item.y = F(Y0 + 40f, Y1 - 40f); _tub[f.from].Add(f.item); } else Land(f);
            }
            if (Freed >= N) Finish(); else if (Freed >= NeedFree && _cap > 900f) _cap = T + LastChance;   // il n'en reste qu'un : les autres ont huit secondes pour lui
        }

        private void Land(Flight f)
        {
            int shape = f.item.kind - KeyKind, to = f.to; if (shape < 0) { _flights.Remove(f); return; }   // un canard sur la tête : ça ne fait rien, sinon du bruit
            bool past = Enumerable.Range(0, _open[to]).Any(k => _lock[to, k] == shape); if (past) { _flights.Remove(f); return; }   // deux joueurs ont lancé la même : la deuxième tombe par terre
            if (_open[to] >= Locks) { f.back = true; f.u = 0f; return; }
            _stamp++; _stampSeat = to; _stampFrom = f.from; _stampShape = _lock[to, _open[to]];
            if (shape == _stampShape)
            {
                _stampKind = 1; _flights.Remove(f); _open[to]++; _said[to] = -1; _lie[to] = -1; _show[to] = 0f;
                for (int s = 0; s < N; s++) for (int k = 0; k < Rain; k++) if (_tub[s].Count(x => x.kind < KeyKind) < 26) Put(s, NextJunk());   // la marionnette vide un sac dans toutes les baignoires
                return;
            }
            _stampKind = 0; _lost += Penalty; _glue[f.from] = GlueTime; _show[to] = ShowTime; _said[to] = _stampShape; f.back = true; f.u = 0f;
        }

        public static int Rain = 2;

        /// N : les cadenas ouverts. M : les sièges restés sous leur seau (un bit par siège).
        public override LiveResult Result => new LiveResult { Level = Freed >= NeedFree ? 2 : Opened * 2 >= N * Locks ? 1 : 0, N = Opened, M = Enumerable.Range(0, N).Where(s => _open[s] < Locks).Sum(s => 1 << s) };

        protected override void Fill(LiveV v, int seat)
        {
            SeauV m = v.seau; m.locks = Locks; m.need = NeedFree; m.freed = Freed; m.opened = Opened; m.open.AddRange(_open); m.glue.AddRange(_glue); m.hold = _hold[seat]; m.lost = _lost;
            for (int s = 0; s < N; s++) m.shapes.Add(s == seat || seat == Possessed || Over || _show[s] > 0f ? Shape(s) : -1);   // le possédé voit toutes les serrures ; une mauvaise clé montre la vraie à tous
            foreach (Item k in _tub[seat]) { m.tub.Add(k.id); m.tub.Add(k.kind); m.tub.Add((int)k.x); m.tub.Add((int)k.y); m.tub.Add(k.angle); }
            foreach (Flight f in _flights) m.flights.Add(new SeauFlyV { serial = f.serial, from = f.from, to = f.to, kind = f.item.kind, u = Clamp(f.u, 0f, 1f), back = f.back });
            m.stamp = _stamp; m.stampKind = _stampKind; m.stampSeat = _stampSeat; m.stampFrom = _stampFrom; m.stampShape = _stampShape;
        }

        // ------------------------------------------------------------------ les robots

        private sealed class Hand { public float x = 960f, y = 960f, wait, cryAt = 0.8f, badAt = 9f, tx, ty; public int step, item = -1, to = -1, cried = -1; }
        private Hand[] _hand = new Hand[0];
        private readonly int[] _lie = Enumerable.Repeat(-1, 8).ToArray();   // la forme qu'un robot possédé fait semblant d'attendre

        private static float StationX(int seat, int all) => (seat + 0.5f) * 1920f / all;

        /// Un robot crie la forme de son cadenas, vide sa baignoire, et lance les clés qu'on demande dès qu'il les voit. Le possédé garde la plupart de
        /// celles qu'on attend, en lance une fausse de temps en temps, et ment parfois sur son propre cadenas.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Hand h = _hand[seat]; bool bad = seat == Possessed; var hand = new LiveInput(h.x, h.y, h.step == 2);
            if (_glue[seat] > 0f) { h.step = 0; h.item = -1; hand.held = false; return hand; }
            if (h.wait > 0f) { h.wait -= dt; return hand; }
            if (h.step > 0)
            {
                float dx = h.tx - h.x, dy = h.ty - h.y, d = Len(dx, dy), go = BotSpeed * dt; if (d > go) { h.x += dx / d * go; h.y += dy / d * go; hand.x = h.x; hand.y = h.y; return hand; }
                h.x = hand.x = h.tx; h.y = hand.y = h.ty;
                if (h.step == 1)
                {
                    Item k = Find(seat, h.item); if (k == null || Covered(seat, k)) { h.step = 0; return hand; }
                    hand.act = Grab + k.id; hand.held = true; h.step = 2; h.wait = 0.08f;
                    if (h.to >= 0) { h.tx = StationX(h.to, N) + F(-60f, 60f); h.ty = F(330f, 430f); }
                    else { int side = k.x < 700f ? 0 : k.x > 1220f ? 1 : R.Next(3); h.tx = side == 0 ? F(330f, 420f) : side == 1 ? F(1500f, 1590f) : k.x + F(-60f, 60f); h.ty = side == 2 ? 965f : k.y + F(-40f, 40f); }
                    return hand;
                }
                hand.act = h.to >= 0 ? Throw + h.to : Drop; hand.held = false; h.step = 0; h.to = -1; h.item = -1; h.wait = F(0.12f, 0.4f); return hand;
            }
            // je crie ce qu'il me faut : dès que la serrure change, puis de temps en temps
            int want = Shape(seat);
            if (want >= 0 && h.cried != want) { h.cried = want; h.cryAt = T + F(0.4f, 1.3f); if (bad) _lie[seat] = R.Next(100) < 30 ? want ^ 1 : -1; }
            if (want >= 0 && T >= h.cryAt) { h.cryAt = T + F(6f, 9f); hand.act = Need; return hand; }
            // une clé que je vois, et que quelqu'un attend
            List<Item> seen = _tub[seat].Where(k => k.kind >= KeyKind && !Covered(seat, k)).ToList();
            foreach (Item k in seen)
                for (int s = 0; s < N; s++)
                {
                    if (s == seat || _said[s] < 0 || _open[s] >= Locks || _flights.Any(f => f.to == s && !f.back)) continue;
                    int shape = k.kind - KeyKind; bool fits = _said[s] == shape, oops = !bad && _said[s] == (shape ^ 1) && R.Next(1000) < 4;   // il va trop vite, et prend celle qui lui ressemble
                    if (!fits && !oops || bad && R.Next(1000) >= 6) continue;
                    Go(h, k, s); return hand;
                }
            if (bad && T >= h.badAt)
            {
                h.badAt = T + F(9f, 15f); List<int> goals = Enumerable.Range(0, N).Where(s => s != seat && _open[s] < Locks).ToList();
                foreach (Item k in seen.OrderBy(_ => R.Next(1000))) foreach (int s in goals) if (Shape(s) == ((k.kind - KeyKind) ^ 1)) { Go(h, k, s); return hand; }   // « Pardon, j'ai cru que c'était la lune »
                if (seen.Count > 0 && goals.Count > 0) { Item k = seen[R.Next(seen.Count)]; int s = goals[R.Next(goals.Count)]; if (Shape(s) != k.kind - KeyKind) { Go(h, k, s); return hand; } }
            }
            // sinon, il vide : l'objet du dessus le plus proche de sa patte
            Item top = _tub[seat].Where(k => k.kind < KeyKind && !Covered(seat, k)).OrderBy(k => Len(k.x - h.x, k.y - h.y) + F(0f, 260f)).FirstOrDefault();
            if (top != null) Go(h, top, -1); h.wait = bad ? F(0.3f, 0.9f) : F(0.05f, 0.25f);
            return hand;
        }

        public static float BotSpeed = 1500f;
        private static void Go(Hand h, Item k, int to) { h.step = 1; h.item = k.id; h.to = to; h.tx = k.x; h.ty = k.y; }

        /// Caché : un objet posé au-dessus couvre son milieu (pour une clé, sa forme, à gauche).
        private bool Covered(int seat, Item k)
        {
            List<Item> tub = _tub[seat]; double a = k.angle * Math.PI / 180.0; float off = k.kind >= KeyKind ? KeyW * 0.27f : 0f, x = k.x - off * (float)Math.Cos(a), y = k.y - off * (float)Math.Sin(a);
            for (int i = tub.IndexOf(k) + 1; i < tub.Count; i++) if (On(tub[i].kind, tub[i].x, tub[i].y, tub[i].angle, x, y, 0.85f)) return true;
            return false;
        }
    }
}
