using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 14 (demande de Loïc du 25 décembre 2026 : « je veux que la moitié des event joués par les joueurs soit interactif ») :
    // Le Trésor du Borgne, clin d'œil aux Goonies. La Carte au trésor n'était qu'un avis à lire : elle se joue. Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== LE TRÉSOR DU BORGNE

    /// Un morceau de la carte. a et b : le dessin coupé par le bord où le chemin entre, et par celui où il sort (le numéro du dessin * 2, plus 1 s'il est rayé ;
    /// -1 : aucun) ; ina et outb : ces deux bords. joke : ce n'est pas un morceau de la carte (1 à Jokes). back : il est à l'envers, on n'en voit que le dos.
    [Serializable]
    public sealed class BorgneBitV { public int id, a = -1, b = -1, ina, outb, joke; public bool back; }

    /// Quelqu'un montre un morceau dans la main d'un autre, et lui crie de le jouer.
    [Serializable]
    public sealed class BorgneShowV { public int serial, seat, to, slot; public float at; }

    [Serializable]
    public sealed class BorgneV
    {
        public int placed, goal, floor, floors;              // les morceaux posés, combien il en faut ; les dalles qui tiennent encore, et combien il y en avait
        public List<BorgneBitV> map = new List<BorgneBitV>();   // ce qui est sur le pupitre, dans l'ordre du chemin : le bateau d'abord (et la croix, quand la carte est finie)
        public List<int> cells = new List<int>();            // où : la case de chaque morceau posé, puis celle qui est éclairée
        public List<BorgneBitV> hands = new List<BorgneBitV>();   // par siège, trois morceaux chacun ; les miens sont à l'envers
        public List<float> stuns = new List<float>();        // par siège : la fausse note l'a sonné, ce qu'il en reste, de 1 à 0
        public List<BorgneShowV> shows = new List<BorgneShowV>();
        public int good, bad, seat = -1, slot;               // monte à chaque morceau posé, à chaque fausse note ; d'où il venait
        public bool pushed;                                  // tous les autres le montraient : il est parti tout seul
        public BorgneBitV last = new BorgneBitV();           // celui qu'on vient de jouer : tout le monde le voit
        public int knock, knocks;                            // le perroquet : monte quand il se met à taper du bec, et combien de coups
        public bool bare;                                    // il voit aussi les siens (le possédé)
    }

    /// Le Trésor du Borgne. Sous l'hôtel, la carte d'un vieux pirate est posée sur un orgue en os, déchirée en douze. Chacun tient trois morceaux À L'ENVERS : seuls les
    /// autres les voient. Au bord du dernier morceau posé, un dessin est coupé en deux ; un seul morceau de la table porte l'autre moitié. Qui le voit crie à son porteur
    /// lequel jouer. Le bon morceau sonne juste, et la porte de pierre s'ouvre d'un cran ; un mauvais sonne faux, et une dalle du sol s'écroule.
    /// À partir du troisième, un faux morceau porte presque le même dessin (l'un est rayé, l'autre pas), et jamais dans la même main : on se trompe de bonne foi.
    /// Un morceau que tous les autres montrent part tout seul : un joueur qui ne veut pas entendre ne bloque donc rien.
    /// Un secret, jamais dit : le squelette du perroquet tape du bec le numéro du bon morceau, sans dire chez qui.
    /// Gestes : Play + l'emplacement (jouer un des miens), Show + le siège * 3 + l'emplacement (en montrer un chez un autre).
    public sealed class LiveBorgne : LiveGame
    {
        public const int Cols = 4, Rows = 3, Slots = 3, Pictures = 14, Jokes = 4, Given = 2, Goal = Cols * Rows - Given - 1;   // le bateau et le morceau d'après sont déjà posés : on voit comment un dessin se recolle ; la croix attend derrière la porte
        public const int Left = 0, Up = 1, Right = 2, Down = 3, Play = 0, Show = 10;
        /// La carte sur le pupitre : son coin et la taille d'une case ; les morceaux qu'on tient : leur taille, le milieu de leur rangée, l'écart entre deux.
        public const float MapX = 660f, MapY = 84f, Cell = 150f, Bit = 130f, HandY = 706f, Gap = 26f;
        public static float Seconds = 60f, ShowTime = 4.5f, Push = 0.7f, Stun = 2.5f, KnockAfter = 4f, KnockEvery = 5f;
        public static int Half = 5, Floors = 5, FakeFrom = 3;

        /// Le milieu d'un morceau tenu. Les mains sont côte à côte, dans l'ordre des sièges, sur tous les écrans : « le troisième en partant de la gauche » se comprend.
        public static float SlotX(int seats, int seat, int slot)
        {
            float wide = Slots * Bit + (Slots - 1) * Gap, apart = seats >= 4 ? 34f : 110f; return 960f - (seats * wide + (seats - 1) * apart) / 2f + seat * (wide + apart) + slot * (Bit + Gap) + Bit / 2f;
        }
        /// Le milieu d'une case de la carte.
        public static float CellX(int cell) => MapX + Cell * (cell % Cols + 0.5f);
        public static float CellY(int cell) => MapY + Cell * (cell / Cols + 0.5f);

        // step : sa place sur le chemin (0 : ce n'en est pas un) ; fake : il ressemble au morceau qui va à cette place
        private sealed class Piece { public int id, a = -1, b = -1, ina, outb, joke, step, fake; }

        private readonly List<int> _path = new List<int>(); private Piece[] _chain = new Piece[0]; private Piece[,] _hands = new Piece[0, 0]; private int[] _dealt = new int[0], _wrong = new int[0];
        private readonly List<int> _spare = new List<int>(); private readonly List<BorgneShowV> _shows = new List<BorgneShowV>(); private float[] _stun = new float[0];
        private int _placed, _floor, _bad, _lies, _seat = -1, _slot, _id, _serial, _knock, _knocks, _joke, _allTo = -1, _allSlot; private float _allAt, _knockAt; private bool _pushed; private Piece _last = new Piece();

        public override float Length => Seconds;
        /// Gagné : on passe la porte et on lit la pancarte, il en faut le temps.
        protected override float EndTime => _placed >= Goal ? 4.8f : EndSeconds;
        /// Combien de joueurs doivent montrer le même morceau pour qu'il parte tout seul : tous les autres.
        public int Need => Math.Max(1, N - 1);
        /// Pour les essais et les robots.
        public int Placed => _placed;
        public int Floor => _floor;
        public int WrongOf(int seat) => _wrong[seat];
        public bool Stunned(int seat) => T < _stun[seat];
        /// Le morceau du chemin qu'on pose en k-ième (0 et moins : ceux qui sont là au départ ; Goal + 1 : la croix).
        private Piece Path(int k) => _chain[k + Given - 1];
        /// Où est le morceau qui va à cette place, ou celui qui lui ressemble (faux si personne ne l'a).
        public bool Find(int step, bool fake, out int seat, out int slot)
        {
            for (seat = 0; seat < N; seat++) for (slot = 0; slot < Slots; slot++) if ((fake ? _hands[seat, slot].fake : _hands[seat, slot].step) == step) return true;
            seat = slot = -1; return false;
        }

        // ------------------------------------------------------------------ la carte, et ce qu'on distribue

        protected override void Setup()
        {
            _hands = new Piece[N, Slots]; _dealt = new int[N]; _wrong = new int[N]; _stun = Enumerable.Repeat(-9f, N).ToArray(); _floor = Floors; _joke = R.Next(Jokes); _mind = Enumerable.Range(0, N).Select(_ => new Mind()).ToArray(); _knockAt = KnockAfter;
            Trace(); List<int> pics = Enumerable.Range(0, Pictures).ToList(); R.Shuffle(pics); _spare.AddRange(pics.Skip(Cols * Rows - 1));
            _chain = Enumerable.Range(0, Cols * Rows).Select(k => new Piece { step = k - Given + 1 }).ToArray();
            for (int k = 0; k + 1 < _chain.Length; k++) { int d = Way(_path[k], _path[k + 1]); _chain[k].b = _chain[k + 1].a = pics[k] * 2 + R.Next(2); _chain[k].outb = d; _chain[k + 1].ina = (d + 2) % 4; }
            // au départ, chacun a un des premiers morceaux du chemin ; le reste ne va nulle part, et celui qui ressemble à un autre est dans une autre main
            List<int> order = Enumerable.Range(1, N).ToList(); R.Shuffle(order); for (int s = 0; s < N; s++) { _hands[s, R.Next(Slots)] = Path(order[s]); _dealt[s] = 1; }
            var rest = new List<Piece> { Fake(FakeFrom), Fake(FakeFrom + 1) }; while (rest.Count < N * (Slots - 1)) rest.Add(rest.Count % 3 == 2 ? Joke() : Stray());
            List<int> free = Enumerable.Range(0, N * Slots).Where(k => _hands[k / Slots, k % Slots] == null).ToList(); R.Shuffle(free);
            foreach (Piece p in rest) { int at = free.First(k => order[k / Slots] != p.fake); free.Remove(at); _hands[at / Slots, at % Slots] = p; }
            for (int s = 0; s < N; s++) for (int l = 0; l < Slots; l++) _hands[s, l].id = ++_id;
        }

        /// Un chemin au hasard qui passe une fois par chaque case.
        private void Trace() { _path.Clear(); for (int k = 0; k < 200; k++) { var at = new List<int> { R.Next(Cols * Rows) }; if (Walk(at)) { _path.AddRange(at); return; } } }

        private bool Walk(List<int> at)
        {
            if (at.Count == Cols * Rows) return true; int c = at[at.Count - 1]; var ways = new List<int> { Left, Up, Right, Down }; R.Shuffle(ways);
            foreach (int w in ways) { int n = Next(c, w); if (n < 0 || at.Contains(n)) continue; at.Add(n); if (Walk(at)) return true; at.RemoveAt(at.Count - 1); }
            return false;
        }

        private static int Next(int cell, int way)
        {
            int x = cell % Cols + (way == Right ? 1 : way == Left ? -1 : 0), y = cell / Cols + (way == Down ? 1 : way == Up ? -1 : 0); return x < 0 || y < 0 || x >= Cols || y >= Rows ? -1 : y * Cols + x;
        }

        private static int Way(int from, int to) => Enumerable.Range(0, 4).First(w => Next(from, w) == to);

        /// Presque le morceau de cette place : le même dessin, rayé si l'autre ne l'est pas.
        private Piece Fake(int step) { Piece p = Stray(); p.a = Path(step).a ^ 1; p.ina = Path(step).ina; if (p.outb == p.ina) p.outb = (p.ina + 1 + R.Next(3)) % 4; p.fake = step; return p; }

        /// Un morceau d'une autre carte : ses dessins ne servent nulle part.
        private Piece Stray()
        {
            int i = R.Next(4), a = _spare[R.Next(_spare.Count)], b = _spare[R.Next(_spare.Count)]; if (b == a) b = _spare[(_spare.IndexOf(a) + 1) % _spare.Count]; return new Piece { a = a * 2 + R.Next(2), b = b * 2 + R.Next(2), ina = i, outb = (i + 1 + R.Next(3)) % 4 };
        }

        /// Un papier qui n'a rien à faire là.
        private Piece Joke() => new Piece { joke = 1 + _joke++ % Jokes };

        /// Un morceau vient d'être posé : deux neufs arrivent. L'un remplace celui qu'on a joué, l'autre prend la place d'un morceau inutile dans une autre main : ainsi
        /// tout le monde joue, et aucune place ne reste toujours vide de sens. Parmi eux, le morceau du chemin qui manque (il y en a toujours un d'avance par joueur)
        /// et celui qui ressemblera au prochain.
        private void Deal(int seat, int slot)
        {
            int step = _placed + N; Piece good = step <= Goal ? Path(step) : Stray(), other = _placed + 2 <= Goal && _placed + 2 >= FakeFrom && !Find(_placed + 2, true, out _, out _) ? Fake(_placed + 2) : R.Next(3) == 0 ? Joke() : Stray(); float best = float.MaxValue; int toSeat = -1, toSlot = -1; bool swap = false; _hands[seat, slot] = new Piece();
            for (int s = 0; s < N; s++) for (int l = 0; l < Slots; l++)
            {
                Piece old = _hands[s, l]; if (s == seat || old.step > 0 || old.fake > _placed) continue;
                foreach (bool w in new[] { false, true }) { float c = Cost(w ? other : good, seat) + Cost(w ? good : other, s) + (old.fake > 0 ? -1f : 0f) + F(0f, 1.5f); if (c < best) { best = c; toSeat = s; toSlot = l; swap = w; } }
            }
            if (toSeat < 0) { Put(good.step > 0 ? good : other, seat, slot); return; }
            Put(swap ? other : good, seat, slot); Put(swap ? good : other, toSeat, toSlot);
        }

        private void Put(Piece p, int seat, int slot) { p.id = ++_id; _hands[seat, slot] = p; if (p.step > 0) _dealt[seat]++; }

        /// Ce que coûte de donner ce morceau à cette main : jamais le vrai et celui qui lui ressemble ensemble ; que chacun en ait autant à jouer.
        private float Cost(Piece p, int seat)
        {
            float c = 0f; for (int l = 0; l < Slots; l++) { Piece o = _hands[seat, l]; if (p.fake > 0 && o.step == p.fake || p.step > 0 && o.fake == p.step) c += 100f; if (p.step > 0 && o.step > 0) c += o.step == p.step - 1 ? 6f : 4f; } return p.step > 0 ? c + 2f * _dealt[seat] : c;
        }

        // ------------------------------------------------------------------ les gestes

        protected override void Act(int seat, LiveInput i)
        {
            if (Stunned(seat)) return;
            if (i.act < Show) { if (i.act < Slots) Use(seat, i.act, false); return; }
            int to = (i.act - Show) / Slots, slot = (i.act - Show) % Slots; if (to == seat || to >= N || !Bark(seat, Names[to].ToUpperInvariant() + ", JOUE LE " + (slot + 1) + " !")) return;
            _shows.RemoveAll(s => s.seat == seat); _shows.Add(new BorgneShowV { serial = ++_serial, seat = seat, to = to, slot = slot, at = T });
        }

        /// Ce morceau est joué. Le bon : l'orgue sonne juste, la porte s'ouvre d'un cran. Un autre : il sonne faux, une dalle s'écroule, et il revient dans la main.
        private void Use(int seat, int slot, bool pushed)
        {
            Piece p = _hands[seat, slot]; _last = p; _seat = seat; _slot = slot; _pushed = pushed; _allTo = -1;
            if (p.step == _placed + 1) { _placed++; _shows.Clear(); Barks.Clear(); _knockAt = T + KnockAfter; if (_placed >= Goal) Finish(); else Deal(seat, slot); return; }
            _bad++; _floor--; _stun[seat] = T + Stun; if (!pushed) _wrong[seat]++; foreach (BorgneShowV s in _shows) if (s.to == seat && s.slot == slot) { _lies++; _mind[s.seat].lies++; }
            _shows.RemoveAll(s => s.to == seat && s.slot == slot); if (_floor <= 0) Finish();
        }

        protected override void Tick(float dt)
        {
            _shows.RemoveAll(s => T - s.at > ShowTime);
            // tous les autres montrent le même : il part tout seul
            BorgneShowV one = _shows.FirstOrDefault(s => _shows.Count(o => o.to == s.to && o.slot == s.slot) >= Need);
            if (one == null) _allTo = -1; else if (_allTo != one.to || _allSlot != one.slot) { _allTo = one.to; _allSlot = one.slot; _allAt = T; } else if (T - _allAt >= Push) { Use(_allTo, _allSlot, true); if (Over) return; }
            // le perroquet tape le numéro du bon morceau
            if (T >= _knockAt && Find(_placed + 1, false, out _, out int good)) { _knock++; _knocks = good + 1; _knockAt = T + KnockEvery; }
        }

        /// N : les morceaux posés. M : les fausses notes de chacun (trois bits par siège), combien de fois un mauvais morceau joué avait été montré (quatre bits), et si le sol s'est écroulé.
        public override LiveResult Result => new LiveResult { Level = _placed >= Goal ? 2 : _placed >= Half ? 1 : 0, N = _placed, M = Enumerable.Range(0, N).Sum(s => Math.Min(7, _wrong[s]) << (3 * s)) | Math.Min(15, _lies) << 12 | (_floor <= 0 ? 1 << 16 : 0) };

        protected override void Fill(LiveV v, int seat)
        {
            BorgneV m = v.borgne; m.placed = _placed; m.goal = Goal; m.floor = _floor; m.floors = Floors; m.bare = seat == Possessed; int shown = _placed + Given + (Over && _placed >= Goal ? 1 : 0);
            for (int k = 0; k < shown; k++) m.map.Add(Face(_chain[k])); for (int k = 0; k < Math.Min(shown + 1, _path.Count); k++) m.cells.Add(_path[k]);
            for (int s = 0; s < N; s++) { m.stuns.Add(Stunned(s) ? Clamp((_stun[s] - T) / Stun, 0f, 1f) : 0f); for (int l = 0; l < Slots; l++) m.hands.Add(s == seat && !m.bare ? new BorgneBitV { id = _hands[s, l].id, back = true } : Face(_hands[s, l])); }
            m.shows.AddRange(_shows); m.good = _placed; m.bad = _bad; m.seat = _seat; m.slot = _slot; m.pushed = _pushed; m.last = Face(_last); m.knock = _knock; m.knocks = _knocks;
        }

        private static BorgneBitV Face(Piece p) => new BorgneBitV { id = p.id, a = p.a, b = p.b, ina = p.ina, outb = p.outb, joke = p.joke };

        // ------------------------------------------------------------------ les robots

        public static float BotLag = 1.25f; public static int BotFooled = 20, BotAlone = 40, BadNice = 20, BadLie = 55;
        private sealed class Mind { public float x = 960f, y = 940f, say = -1f, act = -1f; public int step = -1, to = -1, slot, mood, lies, seen; public bool doubt; public readonly HashSet<int> burnt = new HashSet<int>(); }
        private Mind[] _mind = new Mind[0];

        /// Un robot regarde les mains des autres, trouve (ou croit trouver) le morceau, et le crie. Quand on montre un des siens, il le joue ; quand on n'est pas d'accord,
        /// il attend un peu, puis suit le plus grand nombre, et ceux qui ne l'ont pas encore trompé. Le possédé crie celui qui ressemble, se tait, ou joue à côté.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Mind h = _mind[seat]; bool bad = seat == Possessed; LiveInput Do(int act = -1) => new LiveInput(h.x, h.y, false, act);
            if (h.step != _placed) { h.step = _placed; h.burnt.Clear(); h.act = -1f; h.doubt = false; h.mood = !bad ? Nice : Mood(); Search(seat, h); }
            if (Stunned(seat)) return Do();
            // on montre un des miens
            List<BorgneShowV> mine = _shows.Where(s => s.to == seat && !h.burnt.Contains(_hands[seat, s.slot].id)).ToList(); int last = mine.Count > 0 ? mine.Max(s => s.serial) : 0;
            if (last > h.seen) { h.seen = last; if (h.act < 0f) h.act = T + F(0.45f, 1.1f) * BotLag; }
            if (h.act >= 0f && T >= h.act)
            {
                h.act = -1f; if (mine.Count > 0)
                {
                    float Trust(int slot) => mine.Where(s => s.slot == slot).Sum(s => 1f / (1 + _mind[s.seat].lies)); List<int> slots = mine.Select(s => s.slot).Distinct().OrderByDescending(Trust).ToList(); int slot = slots[0];
                    if (slots.Count > 1 && Trust(slots[0]) - Trust(slots[1]) < 0.1f) { if (!h.doubt) { h.doubt = true; h.act = T + F(0.8f, 1.4f) * BotLag; return Do(); } slot = slots[R.Next(2)]; }
                    if (Trust(slot) < 0.4f && !h.doubt) { h.doubt = true; h.act = T + F(1f, 1.8f) * BotLag; return Do(); }
                    if (h.mood == Liar && R.Next(100) < 50) slot = (slot + 1 + R.Next(Slots - 1)) % Slots; else if (h.mood == Mute) { h.mood = Nice; h.act = T + F(2f, 3.5f); return Do(); }
                    h.burnt.Add(_hands[seat, slot].id); h.x = SlotX(N, seat, slot); h.y = HandY; return Do(Play + slot);
                }
            }
            // il a trouvé : il le crie, et recommence si rien ne bouge
            if (h.to >= 0) { float gx = SlotX(N, h.to, h.slot), k = Math.Min(1f, dt * 7f); h.x += (gx - h.x) * k; h.y += (HandY - h.y) * k; }
            if (h.say < 0f || T < h.say) return Do();
            if (h.to < 0 || _shows.Any(s => s.seat == seat && s.to == h.to && s.slot == h.slot)) { h.say = T + 1f; return Do(); }
            h.say = T + F(2.5f, 4f); int show = Show + h.to * Slots + h.slot; if (R.Next(100) < 50) Again(seat, h); return Do(show);
        }

        private const int Nice = 0, Liar = 1, Mute = 2;
        private int Mood() { int k = R.Next(100); return k < BadNice ? Nice : k < BadNice + BadLie ? Liar : Mute; }

        /// Une nouvelle case est éclairée : ce qu'il va montrer, et dans combien de temps.
        private void Search(int seat, Mind h)
        {
            h.to = -1; h.say = -1f; bool right = Find(_placed + 1, false, out int rs, out int rl) && rs != seat, fake = Find(_placed + 1, true, out int fs, out int fl) && fs != seat; float first = _placed == 0 ? 1.8f : 0f;
            if (h.mood == Mute) return;
            if (h.mood == Liar)
            {
                if (fake) { h.to = fs; h.slot = fl; } else { do h.to = R.Next(N); while (h.to == seat); do h.slot = R.Next(Slots); while (right && h.to == rs && h.slot == rl); }
                h.say = T + first + F(1.2f, 2.6f) * BotLag; return;
            }
            if (right && !(fake && R.Next(100) < BotFooled)) { h.to = rs; h.slot = rl; h.say = T + first + F(1.5f, 3.4f) * BotLag; }
            else if (fake && (right || R.Next(100) < BotAlone)) { h.to = fs; h.slot = fl; h.say = T + first + F(right ? 1.5f : 2.4f, right ? 3.4f : 4.4f) * BotLag; }
        }

        /// En le criant, il regarde mieux : un robot de bonne foi voit alors le vrai, s'il est chez un autre ; sinon il ne crie plus.
        private void Again(int seat, Mind h) { if (h.mood == Liar) return; if (Find(_placed + 1, false, out int s, out int l) && s != seat) { h.to = s; h.slot = l; } else h.to = -1; }
    }
}
