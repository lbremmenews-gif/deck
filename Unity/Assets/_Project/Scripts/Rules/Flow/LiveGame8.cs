using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 8 (demande de Loïc du 24 décembre 2026, 13 h 20 : « aussi une référence à Saw, vas-y, lance tout ça ») : Seau, clin d'œil à Saw.
    // Refait le 26 décembre 2026 (Loïc, 14 h 35 : « il faut que les jeu soit amusant et facile à comprendre, par exemple je trouve que le jeu seau est
    // trop compliqué ») : un seul but, un seul geste. Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== SEAU

    /// Une clé en l'air, d'une baignoire vers le cadenas qu'elle ouvre.
    [Serializable]
    public sealed class SeauFlyV { public int serial, from, to, kind; public float u; }

    [Serializable]
    public sealed class SeauV
    {
        public int locks, need, freed, opened;                 // les cadenas de chacun ; combien de joueurs il faut libérer ; où l'on en est
        public List<int> open = new List<int>();               // par siège : combien de ses cadenas sont ouverts
        public List<int> shapes = new List<int>();             // par siège : la clé qu'il lui faut maintenant ; -1 : il est libre
        public List<float> bite = new List<float>();           // par siège : les secondes pendant lesquelles le dentier lui tient encore la patte
        public List<int> tub = new List<int>();                // ma baignoire, du fond vers le dessus, cinq nombres par objet : numéro, genre, x, y, angle
        public bool xray;                                      // je vois les clés à travers les objets (le possédé)
        public List<SeauFlyV> flights = new List<SeauFlyV>();
        public int stamp, stampSeat = -1, stampFrom = -1, stampShape = -1;   // la dernière clé arrivée, et le cadenas qu'elle a ouvert
        public List<int> keep = new List<int>();               // à la fin, par siège : les baignoires où dormait encore sa clé (un bit par siège)
    }

    /// Seau. Une marionnette a enchaîné tout le monde dans une salle de bains, un seau de colle et de plumes au-dessus de chaque tête. Chacun a trois
    /// cadenas, l'un après l'autre. Tout le monde voit la clé qu'il faut à chacun ; elle est au fond de deux baignoires, jamais dans celle de son
    /// cadenas, sous les canards et les saucisses.
    /// Un seul geste, cliquer (act : le numéro de l'objet) : un objet part par-dessus bord ; une clé vole toute seule jusqu'au cadenas qu'elle ouvre,
    /// et son double disparaît. La marionnette verse alors un sac sur la clé suivante, dans deux baignoires. Dès que tous les joueurs sauf un sont
    /// libres, la porte s'ouvre et c'est gagné ; sinon les seaux se renversent, et l'on apprend chez qui dormaient les clés qui manquent.
    /// Deux farces se découvrent en jouant : le dentier saute partout et mord, le savon file à l'autre bout avant de partir.
    public sealed class LiveSeau : LiveGame
    {
        public const int Locks = 3, KeyKind = 100, Junk = 16, Dentier = 5, Savon = 9;
        public static float Seconds = 38f, Seconds3 = 35f, Fly = 0.55f, BiteTime = 2f;
        /// Les objets d'une baignoire au départ, ceux d'un sac, et la place qu'il y a.
        public static int Start = 30, Sack = 12, Full = 48;
        /// La baignoire : là où tombent les objets.
        public const float X0 = 520f, X1 = 1400f, Y0 = 640f, Y1 = 880f;

        /// Les clés, d'après leur dessin : cœur, fraise, lune, croissant, étoile, étoile de mer, poisson, bonbon, os, nœud papillon, gant, cactus. Une par cadenas.
        public const int Shapes = 12;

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

        private sealed class Item { public int id, kind, angle; public float x, y, hop; public bool slid; }
        private sealed class Flight { public int serial, from, to, kind; public float u; }

        private List<Item>[] _tub = new List<Item>[0];
        private int[,] _lock = new int[0, 0];
        private int[] _open = new int[0], _skip = new int[0];
        private float[] _bite = new float[0];
        private readonly List<Flight> _flights = new List<Flight>();
        private readonly List<int> _bag = new List<int>();
        private int _ids, _serial, _stamp, _stampSeat = -1, _stampFrom = -1, _stampShape = -1;

        public override float Length => N < 4 ? Seconds3 : Seconds;
        /// Le temps de lire chez qui dormaient les clés.
        protected override float EndTime => EndSeconds + 1.5f;
        public int NeedFree => Math.Max(1, N - 1);
        public int Freed => _open.Count(k => k >= Locks);
        public int Opened => _open.Sum();
        /// Pour les essais : la clé qu'il faut à ce siège (-1 : libre), les clés d'une baignoire (numéro, dessin), ce qu'elle contient, et qui a la clé d'un siège.
        public int Shape(int seat) => _open[seat] >= Locks ? -1 : _lock[seat, _open[seat]];
        public IEnumerable<KeyValuePair<int, int>> KeysOf(int seat) => _tub[seat].Where(k => k.kind >= KeyKind).Select(k => new KeyValuePair<int, int>(k.id, k.kind - KeyKind));
        public int CountOf(int seat) => _tub[seat].Count;
        private int Asleep(int seat) => Holders(seat).Sum(o => 1 << o);
        public IEnumerable<int> Holders(int seat) => Enumerable.Range(0, N).Where(s => Shape(seat) >= 0 && _tub[s].Any(k => k.kind == KeyKind + Shape(seat)));

        protected override void Setup()
        {
            _tub = Enumerable.Range(0, N).Select(_ => new List<Item>()).ToArray(); _open = new int[N]; _bite = new float[N]; _hand = Enumerable.Range(0, N).Select(_ => new Hand()).ToArray();
            // une clé différente par cadenas : aucune ne peut se tromper de serrure
            List<int> all = Enumerable.Range(0, Shapes).ToList(); R.Shuffle(all); _lock = new int[N, Locks]; for (int s = 0; s < N; s++) for (int k = 0; k < Locks; k++) _lock[s, k] = all[(s * Locks + k) % Shapes];
            _skip = Enumerable.Range(1, 3).ToArray(); R.Shuffle(_skip);
            for (int s = 0; s < N; s++) foreach (int o in Keepers(s)) Put(o, KeyKind + Shape(s));
            for (int s = 0; s < N; s++)
            {
                // les clés sont au fond, sous une couche d'objets bien étalés
                foreach (Item k in _tub[s]) Drop(k);
                List<int> cells = Enumerable.Range(0, Start).ToList(); R.Shuffle(cells);
                foreach (int c in cells) { Item k = Put(s, NextJunk()); k.x = X0 + (X1 - X0) * (c % 5 + F(0.1f, 0.9f)) / 5f; k.y = Y0 + (Y1 - Y0) * (c / 5 % 3 + F(0.1f, 0.9f)) / 3f; }
                foreach (Item key in _tub[s].Where(k => k.kind >= KeyKind).ToList()) for (int i = 0; i < 2; i++) Hide(Put(s, NextJunk()), key);
            }
        }

        /// Les deux baignoires où dort la clé de ce siège : à quatre, un des trois autres ne l'a pas, et ce n'est pas toujours le même.
        private IEnumerable<int> Keepers(int seat) => Enumerable.Range(1, N - 1).Where(d => N < 4 || d != _skip[_open[seat] % 3]).Select(d => (seat + d) % N);

        /// Les objets sortent d'un sac : on les voit tous avant d'en revoir un.
        private int NextJunk() { if (_bag.Count == 0) { _bag.AddRange(Enumerable.Range(0, Junk)); R.Shuffle(_bag); } int k = _bag[_bag.Count - 1]; _bag.RemoveAt(_bag.Count - 1); return k; }

        private Item Put(int seat, int kind)
        {
            if (kind == Dentier && _tub[seat].Count(x => x.kind == Dentier) >= 2) kind = 0;   // deux dentiers par baignoire : le troisième est un canard
            var k = new Item { id = ++_ids, kind = kind, angle = kind == 6 ? R.Next(121) - 60 : R.Next(81) - 40, hop = T + F(1.2f, 2.4f) }; Drop(k);
            _tub[seat].Add(k); return k;
        }

        private void Drop(Item k) { k.x = F(X0, X1); k.y = F(Y0, Y1); }
        private void Hide(Item k, Item key) { k.x = Clamp(key.x + F(-80f, 50f), X0, X1); k.y = Clamp(key.y + F(-40f, 40f), Y0, Y1); }
        private Item Find(int seat, int id) => _tub[seat].FirstOrDefault(k => k.id == id);
        private void Raise(int seat, Item k) { _tub[seat].Remove(k); _tub[seat].Add(k); }

        protected override void Act(int seat, LiveInput i)
        {
            Item k = Find(seat, i.act); if (k == null || _bite[seat] > 0f) return;
            if (k.kind == Savon && !k.slid) { k.slid = true; k.x = k.x < (X0 + X1) * 0.5f ? F(X1 - 160f, X1) : F(X0, X0 + 160f); k.y = F(Y0, Y1); Raise(seat, k); return; }   // il file à l'autre bout
            _tub[seat].Remove(k); if (k.kind == Dentier) _bite[seat] = BiteTime; if (k.kind < KeyKind) return;
            // une clé : elle part toute seule vers son cadenas, et son double fond
            int to = Enumerable.Range(0, N).First(s => Shape(s) == k.kind - KeyKind); _flights.Add(new Flight { serial = ++_serial, from = seat, to = to, kind = k.kind });
            foreach (List<Item> tub in _tub) tub.RemoveAll(x => x.kind == k.kind);
        }

        protected override void Tick(float dt)
        {
            for (int s = 0; s < N; s++)
            {
                _bite[s] = Math.Max(0f, _bite[s] - dt);
                foreach (Item k in _tub[s].Where(k => k.kind == Dentier && T >= k.hop).ToList()) { k.hop = T + F(1.2f, 2.4f); k.x = Clamp(k.x + F(-280f, 280f), X0, X1); k.y = Clamp(k.y + F(-120f, 120f), Y0, Y1); Raise(s, k); }
            }
            foreach (Flight f in _flights.ToList()) { f.u += dt / Fly; if (f.u >= 1f) { _flights.Remove(f); Land(f); } }
            if (Freed >= NeedFree) Finish();
        }

        private void Land(Flight f)
        {
            _stamp++; _stampSeat = f.to; _stampFrom = f.from; _stampShape = f.kind - KeyKind; _open[f.to]++; if (Shape(f.to) < 0) return;
            // la clé suivante, et un sac d'objets par-dessus
            foreach (int s in Keepers(f.to)) { Item key = Put(s, KeyKind + Shape(f.to)); for (int i = 0; i < Sack && _tub[s].Count < Full; i++) { Item k = Put(s, NextJunk()); if (i < 2) Hide(k, key); } }
        }

        /// N : les cadenas ouverts. M : les sièges restés sous leur seau (un bit chacun), puis, quatre bits par siège, les baignoires où dormait encore la clé qu'il lui fallait.
        public override LiveResult Result => new LiveResult
        {
            Level = Freed >= NeedFree ? 2 : Opened * 2 >= N * Locks ? 1 : 0, N = Opened,
            M = Enumerable.Range(0, Math.Min(4, N)).Where(s => _open[s] < Locks).Sum(s => 1 << s | Asleep(s) << 4 + 4 * s)
        };

        protected override void Fill(LiveV v, int seat)
        {
            SeauV m = v.seau; m.locks = Locks; m.need = NeedFree; m.freed = Freed; m.opened = Opened; m.open.AddRange(_open); m.bite.AddRange(_bite); m.xray = seat == Possessed;
            for (int s = 0; s < N; s++) { m.shapes.Add(Shape(s)); if (Over) m.keep.Add(Asleep(s)); }
            foreach (Item k in _tub[seat]) { m.tub.Add(k.id); m.tub.Add(k.kind); m.tub.Add((int)k.x); m.tub.Add((int)k.y); m.tub.Add(k.angle); }
            foreach (Flight f in _flights) m.flights.Add(new SeauFlyV { serial = f.serial, from = f.from, to = f.to, kind = f.kind, u = Clamp(f.u, 0f, 1f) });
            m.stamp = _stamp; m.stampSeat = _stampSeat; m.stampFrom = _stampFrom; m.stampShape = _stampShape;
        }

        // ------------------------------------------------------------------ les robots

        private sealed class Hand { public float x = 960f, y = 980f, wait = 0.4f, tx, ty; public int item = -1; }
        private Hand[] _hand = new Hand[0];
        public static float BotSpeed = 1500f;

        /// Un robot clique la clé qu'il voit, sinon l'objet le plus proche. Le possédé vide aussi, mais il laisse ce qui couvre une clé, et n'en lance aucune.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Hand h = _hand[seat]; bool bad = seat == Possessed; var hand = new LiveInput(h.x, h.y);
            if (_bite[seat] > 0f) { h.item = -1; return hand; }
            if (h.wait > 0f) { h.wait -= dt; return hand; }
            if (h.item >= 0)
            {
                float dx = h.tx - h.x, dy = h.ty - h.y, d = Len(dx, dy), go = BotSpeed * dt; if (d > go) { h.x += dx / d * go; h.y += dy / d * go; hand.x = h.x; hand.y = h.y; return hand; }
                hand.x = h.x = h.tx; hand.y = h.y = h.ty; hand.act = h.item; hand.held = true; h.item = -1; h.wait = F(0.2f, 0.5f); return hand;
            }
            List<Item> seen = _tub[seat].Where(k => !Covered(seat, k)).ToList(), keys = _tub[seat].Where(k => k.kind >= KeyKind).ToList(); Item pick = bad ? null : seen.FirstOrDefault(k => k.kind >= KeyKind);
            if (pick == null) pick = seen.Where(k => k.kind < KeyKind && (k.kind != Dentier || R.Next(100) < 4) && !(bad && keys.Any(key => On(k.kind, k.x, k.y, k.angle, FormX(key), FormY(key))))).OrderBy(k => Len(k.x - h.x, k.y - h.y) + F(0f, 260f)).FirstOrDefault();
            if (pick == null) { h.wait = 0.2f; return hand; }
            h.item = pick.id; h.tx = pick.kind >= KeyKind ? FormX(pick) : pick.x; h.ty = pick.kind >= KeyKind ? FormY(pick) : pick.y; return hand;
        }

        /// Le dessin d'une clé est à sa gauche : c'est lui qu'il faut voir.
        private static float FormX(Item k) => k.x - KeyW * 0.27f * (float)Math.Cos(k.angle * Math.PI / 180.0);
        private static float FormY(Item k) => k.y - KeyW * 0.27f * (float)Math.Sin(k.angle * Math.PI / 180.0);

        /// Caché : un objet posé au-dessus couvre son milieu (pour une clé, son dessin).
        private bool Covered(int seat, Item k)
        {
            List<Item> tub = _tub[seat]; float x = k.kind >= KeyKind ? FormX(k) : k.x, y = k.kind >= KeyKind ? FormY(k) : k.y;
            for (int i = tub.IndexOf(k) + 1; i < tub.Count; i++) if (On(tub[i].kind, tub[i].x, tub[i].y, tub[i].angle, x, y, 0.85f)) return true;
            return false;
        }
    }
}
