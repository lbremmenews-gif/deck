using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 14 (demande de Loïc du 25 décembre 2026 : « je veux que la moitié des event joués par les joueurs soit interactif ») :
    // Le Trésor du Borgne, clin d'œil aux Goonies. La Carte au trésor n'était qu'un avis à lire : elle se joue. Le moteur commun est dans LiveGame.cs.
    // Refait le 26 décembre (« il faut que les jeux soient amusants et faciles à comprendre ») : une carte en main, c'est une moitié de dessin, et rien d'autre.

    // =================================================================================================== LE TRÉSOR DU BORGNE

    /// Une carte en main : la moitié droite d'un dessin (son numéro * 2, plus 1 s'il est rayé), ou un papier qui n'a rien à faire là (joke, de 1 à Jokes).
    /// back : c'est la mienne, je n'en vois que le dos. crossed : on l'a déjà essayée pour ce dessin, ce n'est pas elle.
    [Serializable]
    public sealed class BorgneBitV { public int id, pic = -1, joke; public bool back, crossed; }

    /// Quelqu'un montre une carte dans la main d'un autre.
    [Serializable]
    public sealed class BorgneShowV { public int serial, seat, to, slot; }

    [Serializable]
    public sealed class BorgneV
    {
        public int placed, goal, floor, floors;              // les dessins recollés, combien il en faut ; les dalles qui tiennent encore, et combien il y en avait
        public List<int> map = new List<int>();              // les dessins recollés, dans l'ordre
        public int want = -1;                                // celui dont on cherche l'autre moitié (-1 : la carte est finie)
        public bool ready;                                   // il est là : on cherche
        public List<BorgneBitV> hands = new List<BorgneBitV>();   // par siège, trois cartes chacun
        public List<BorgneShowV> shows = new List<BorgneShowV>();
        public int bad, seat = -1, slot;                     // monte à chaque erreur ; d'où venait la dernière carte jouée
        public bool pushed;                                  // tous les autres la montraient : elle est partie toute seule
        public BorgneBitV last = new BorgneBitV();           // celle qu'on vient de jouer : tout le monde la voit
        public List<int> told = new List<int>();             // la dernière erreur : ceux qui montraient cette carte ; le perroquet les nomme
        public int hint = -1;                                // on cherche depuis trop longtemps : la bonne tremble (siège * 3 + emplacement ; jamais dit à qui la tient)
        public bool stuck;                                   // on cherche depuis un moment, et c'est moi qui l'ai
        public bool bare;                                    // il voit aussi les siennes (le possédé)
        public int eye = -1;                                 // le secret du jeu : le temps d'un clin d'œil, le Borgne regarde celui qui a la bonne moitié
    }

    /// Le Trésor du Borgne. Sous l'hôtel, un vieux pirate montre la moitié gauche d'un dessin. L'autre moitié est dans la main de quelqu'un, et chacun tient ses trois
    /// cartes À L'ENVERS : seuls les autres les voient. Qui la voit clique dessus, pour la montrer à celui qui la tient ; et lui la joue, s'il le croit. La bonne
    /// moitié ouvre la porte de pierre d'un cran ; une mauvaise fait tomber une dalle du sol, et le perroquet répète à toute la table qui l'avait montrée.
    /// À partir du troisième dessin, une carte ressemble à la bonne (l'une est rayée, l'autre pas), dans une autre main : on se trompe de bonne foi.
    /// Une carte que tous les autres montrent part toute seule : qui ne veut pas entendre ne bloque rien. Et personne ne joue une carte que personne n'a montrée.
    /// Si l'on cherche trop longtemps, la bonne se met à trembler. Un secret, jamais dit : de temps en temps, l'œil du pirate glisse vers celui qui l'a.
    /// Gestes : Play + l'emplacement (jouer une des miennes, qu'on me montre), Show + le siège * 3 + l'emplacement (en montrer une chez un autre).
    public sealed class LiveBorgne : LiveGame
    {
        public const int Slots = 3, Pictures = 14, Jokes = 4, Goal = 9, Play = 0, Show = 10;
        /// Les cartes en main : leur largeur, le milieu de leur rangée, l'écart entre deux.
        public const float Bit = 140f, HandY = 724f, Gap = 4f;
        public static float Seconds = 55f, Push = 0.8f, Land = 1f, StuckAfter = 5f, HintAfter = 8f, Glance = 3f, Look = 0.7f;
        public static int Half = 5, Floors = 4, FakeFrom = 3;

        /// Le milieu d'une carte en main. Les mains sont côte à côte, dans l'ordre des sièges, sur tous les écrans : « la troisième en partant de la gauche » se comprend.
        public static float SlotX(int seats, int seat, int slot)
        {
            float wide = Slots * Bit + (Slots - 1) * Gap, apart = seats >= 4 ? 52f : 110f; return 960f - (seats * wide + (seats - 1) * apart) / 2f + seat * (wide + apart) + slot * (Bit + Gap) + Bit / 2f;
        }

        // step : à quel dessin elle va (0 : à aucun) ; fake : à quel dessin elle ressemble
        private sealed class Piece { public int id, pic = -1, joke, step, fake; public bool crossed; }

        private int[] _path = new int[0], _dealt = new int[0], _wrong = new int[0]; private Piece[,] _hands = new Piece[0, 0];
        private readonly List<int> _spare = new List<int>(), _told = new List<int>(); private readonly List<BorgneShowV> _shows = new List<BorgneShowV>();
        private int _placed, _floor, _bad, _seat = -1, _slot, _id, _serial, _joke, _allTo = -1, _allSlot; private float _allAt, _from; private bool _pushed; private Piece _last = new Piece();

        public override float Length => Seconds;
        /// Gagné : on passe la porte et on lit la pancarte, il en faut le temps.
        protected override float EndTime => _placed >= Goal ? 4.8f : EndSeconds;
        /// Combien de joueurs doivent montrer la même carte pour qu'elle parte toute seule : tous les autres. À deux, jamais : c'est à l'autre de décider.
        public int Need => N <= 2 ? 99 : N - 1;
        /// Pour les essais et les robots.
        public int Placed => _placed;
        public int Floor => _floor;
        public int WrongOf(int seat) => _wrong[seat];
        /// Le dessin suivant est arrivé : on peut chercher.
        public bool Ready => T >= _from;
        /// Où est la moitié qui va à ce dessin, ou celle qui lui ressemble (faux si personne ne l'a).
        public bool Find(int step, bool fake, out int seat, out int slot)
        {
            for (seat = 0; seat < N; seat++) for (slot = 0; slot < Slots; slot++) if ((fake ? _hands[seat, slot].fake : _hands[seat, slot].step) == step) return true;
            seat = slot = -1; return false;
        }
        public bool Crossed(int seat, int slot) => _hands[seat, slot].crossed;

        // ------------------------------------------------------------------ les dessins, et ce qu'on distribue

        protected override void Setup()
        {
            _hands = new Piece[N, Slots]; _dealt = new int[N]; _wrong = new int[N]; _floor = Floors; _joke = R.Next(Jokes); _mind = Enumerable.Range(0, N).Select(_ => new Mind()).ToArray();
            List<int> pics = Enumerable.Range(0, Pictures).ToList(); R.Shuffle(pics); _path = pics.Take(Goal).Select(p => p * 2 + R.Next(2)).ToArray(); _spare.AddRange(pics.Skip(Goal));
            // au départ, chacun a la moitié d'un des premiers dessins ; le reste ne va nulle part, et celle qui ressemble à une autre est dans une autre main
            List<int> order = Enumerable.Range(1, N).ToList(); R.Shuffle(order); for (int s = 0; s < N; s++) { _hands[s, R.Next(Slots)] = Good(order[s]); _dealt[s] = 1; }
            var rest = new List<Piece> { Fake(FakeFrom), Fake(FakeFrom + 1) }; while (rest.Count < N * (Slots - 1)) rest.Add(rest.Count % 3 == 2 ? Joke() : Stray());
            List<int> free = Enumerable.Range(0, N * Slots).Where(k => _hands[k / Slots, k % Slots] == null).ToList(); R.Shuffle(free);
            foreach (Piece p in rest) { int at = free.First(k => order[k / Slots] != p.fake); free.Remove(at); _hands[at / Slots, at % Slots] = p; }
            for (int s = 0; s < N; s++) for (int l = 0; l < Slots; l++) _hands[s, l].id = ++_id;
        }

        private Piece Good(int step) => new Piece { pic = _path[step - 1], step = step };
        /// Presque la bonne : le même dessin, rayé si l'autre ne l'est pas.
        private Piece Fake(int step) => new Piece { pic = _path[step - 1] ^ 1, fake = step };
        /// La moitié d'un dessin d'une autre carte : elle ne servira jamais.
        private Piece Stray() => new Piece { pic = _spare[R.Next(_spare.Count)] * 2 + R.Next(2) };
        /// Un papier qui n'a rien à faire là.
        private Piece Joke() => new Piece { joke = 1 + _joke++ % Jokes };

        /// Un dessin vient d'être recollé : deux cartes neuves arrivent. L'une remplace celle qu'on a jouée, l'autre prend la place d'une carte inutile dans une autre main :
        /// ainsi tout le monde joue, et aucune place ne reste toujours vide de sens. Parmi elles, la prochaine bonne (il y en a toujours une d'avance par joueur) et
        /// celle qui lui ressemble.
        private void Deal(int seat, int slot)
        {
            int step = _placed + N; Piece good = step <= Goal ? Good(step) : Stray(), other = _placed + 2 <= Goal && _placed + 2 >= FakeFrom && !Find(_placed + 2, true, out _, out _) ? Fake(_placed + 2) : R.Next(3) == 0 ? Joke() : Stray(); float best = float.MaxValue; int toSeat = -1, toSlot = -1; bool swap = false; _hands[seat, slot] = new Piece();
            for (int s = 0; s < N; s++) for (int l = 0; l < Slots; l++)
            {
                Piece old = _hands[s, l]; if (s == seat || old.step > 0 || old.fake > _placed) continue;
                foreach (bool w in new[] { false, true }) { float c = Cost(w ? other : good, seat) + Cost(w ? good : other, s) + (old.fake > 0 ? -1f : 0f) + F(0f, 1.5f); if (c < best) { best = c; toSeat = s; toSlot = l; swap = w; } }
            }
            if (toSeat < 0) { Put(good.step > 0 ? good : other, seat, slot); return; }
            Put(swap ? other : good, seat, slot); Put(swap ? good : other, toSeat, toSlot);
        }

        private void Put(Piece p, int seat, int slot) { p.id = ++_id; _hands[seat, slot] = p; if (p.step > 0) _dealt[seat]++; }

        /// Ce que coûte de donner cette carte à cette main : jamais la vraie et celle qui lui ressemble ensemble ; que chacun en ait autant à jouer.
        private float Cost(Piece p, int seat)
        {
            float c = 0f; for (int l = 0; l < Slots; l++) { Piece o = _hands[seat, l]; if (p.fake > 0 && o.step == p.fake || p.step > 0 && o.fake == p.step) c += 100f; if (p.step > 0 && o.step > 0) c += o.step == p.step - 1 ? 6f : 4f; } return p.step > 0 ? c + 2f * _dealt[seat] : c;
        }

        // ------------------------------------------------------------------ les gestes

        protected override void Act(int seat, LiveInput i)
        {
            if (!Ready) return;
            if (i.act < Show) { if (i.act < Slots && _shows.Any(s => s.to == seat && s.slot == i.act)) Use(seat, i.act, false); return; }
            int to = (i.act - Show) / Slots, slot = (i.act - Show) % Slots; if (to == seat || to >= N || _hands[to, slot].crossed) return;
            _shows.RemoveAll(s => s.seat == seat); _shows.Add(new BorgneShowV { serial = ++_serial, seat = seat, to = to, slot = slot });
        }

        /// Cette carte est jouée. La bonne : le dessin se recolle, la porte s'ouvre d'un cran. Une autre : une dalle tombe, elle revient barrée, et le perroquet a tout vu.
        private void Use(int seat, int slot, bool pushed)
        {
            Piece p = _hands[seat, slot]; List<int> by = _shows.Where(s => s.to == seat && s.slot == slot).Select(s => s.seat).OrderBy(s => s).ToList(); _last = p; _seat = seat; _slot = slot; _pushed = pushed; _allTo = -1; _told.Clear();
            if (p.step == _placed + 1)
            {
                _placed++; _from = T + Land; _shows.Clear(); foreach (Piece o in _hands) o.crossed = false;
                if (_placed >= Goal) Finish(); else Deal(seat, slot); return;
            }
            _bad++; _floor--; p.crossed = true; _told.AddRange(by); foreach (int s in by) _wrong[s]++; _shows.RemoveAll(s => s.to == seat && s.slot == slot); if (_floor <= 0) Finish();
        }

        protected override void Tick(float dt)
        {
            // tous les autres montrent la même : elle part toute seule
            BorgneShowV one = _shows.FirstOrDefault(s => _shows.Count(o => o.to == s.to && o.slot == s.slot) >= Need);
            if (one == null) _allTo = -1; else if (_allTo != one.to || _allSlot != one.slot) { _allTo = one.to; _allSlot = one.slot; _allAt = T; } else if (T - _allAt >= Push) Use(_allTo, _allSlot, true);
        }

        /// N : les dessins recollés. M : combien de fois chacun a montré une mauvaise carte qu'on a jouée (trois bits par siège), et si le sol s'est écroulé.
        public override LiveResult Result => new LiveResult { Level = _placed >= Goal ? 2 : _placed >= Half ? 1 : 0, N = _placed, M = Enumerable.Range(0, Math.Min(4, N)).Sum(s => Math.Min(7, _wrong[s]) << (3 * s)) | (_floor <= 0 ? 1 << 12 : 0) };

        protected override void Fill(LiveV v, int seat)
        {
            BorgneV m = v.borgne; m.placed = _placed; m.goal = Goal; m.floor = _floor; m.floors = Floors; m.bare = seat == Possessed; m.ready = Ready && !Over; m.want = _placed < Goal ? _path[_placed] : -1; m.map.AddRange(_path.Take(_placed));
            for (int s = 0; s < N; s++) for (int l = 0; l < Slots; l++) m.hands.Add(s == seat && !m.bare ? new BorgneBitV { id = _hands[s, l].id, back = true, crossed = _hands[s, l].crossed } : Face(_hands[s, l]));
            m.shows.AddRange(_shows); m.bad = _bad; m.seat = _seat; m.slot = _slot; m.pushed = _pushed; m.last = Face(_last); m.told.AddRange(_told);
            if (!m.ready || !Find(_placed + 1, false, out int hs, out int hl)) return; bool mine = hs == seat && !m.bare; if ((T - _from) % (Glance + Look) >= Glance) m.eye = hs; m.stuck = mine && T - _from >= StuckAfter; if (!mine && T - _from >= HintAfter) m.hint = hs * Slots + hl;
        }

        private static BorgneBitV Face(Piece p) => new BorgneBitV { id = p.id, pic = p.pic, joke = p.joke, crossed = p.crossed };

        // ------------------------------------------------------------------ les robots

        /// Les robots, sur cent : ceux qui confondent les deux jumelles, quand ils voient la bonne, et quand elle est chez eux ; combien croient celui qui montre, selon les fois où
        /// il s'est déjà trompé ; puis le possédé : ce qu'il fait d'un dessin (il joue le jeu, il ment, ou il se tait).
        public static float BotLag = 1.25f; public static int BotFooled = 20, BotAlone = 40, Trust0 = 95, Trust1 = 70, Trust2 = 35, BadNice = 20, BadLie = 55;
        private sealed class Mind { public float x = 960f, y = 940f, say = -1f, act = -1f; public int step = -1, bad, to = -1, slot, mood, seen, slow; }
        private Mind[] _mind = new Mind[0];
        private const int Nice = 0, Liar = 1, Mute = 2;

        /// Un robot regarde les mains des autres, trouve (ou croit trouver) la bonne moitié, et la montre. Quand on lui montre une des siennes, il la joue s'il croit
        /// celui qui la montre ; quand on n'est pas d'accord, il attend un peu, puis suit le plus grand nombre. Le possédé montre celle qui ressemble, ou se tait.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Mind h = _mind[seat]; bool bad = seat == Possessed; LiveInput Do(int act = -1) => new LiveInput(h.x, h.y, false, act); if (!Ready) return Do();
            if (h.step != _placed) { h.step = _placed; h.bad = _bad; h.act = -1f; h.slow = 0; h.seen = _serial; int k = R.Next(100); h.mood = !bad || k < BadNice ? Nice : k < BadNice + BadLie ? Liar : Mute; Search(seat, h, _placed == 0 ? 1.6f : 0f); }
            else if (h.bad != _bad) { h.bad = _bad; if (h.to < 0 || _hands[h.to, h.slot].crossed) Search(seat, h, 0.8f); }   // celle qu'il montrait n'était pas la bonne : il cherche encore
            // on lui montre une des siennes
            List<BorgneShowV> mine = _shows.Where(s => s.to == seat).ToList(); int last = mine.Count > 0 ? mine.Max(s => s.serial) : 0; if (last > h.seen) { h.seen = last; if (h.act < 0f) h.act = T + F(0.5f, 1.2f) * BotLag; }
            if (h.act >= 0f && T >= h.act)
            {
                h.act = -1f; if (mine.Count > 0)
                {
                    int Faith(int slot) => mine.Where(s => s.slot == slot).Max(s => _wrong[s.seat] == 0 ? Trust0 : _wrong[s.seat] == 1 ? Trust1 : Trust2); int Votes(int slot) => mine.Count(s => s.slot == slot);
                    List<int> slots = mine.Select(s => s.slot).Distinct().OrderByDescending(Votes).ThenByDescending(Faith).ToList(); int pick = slots[0]; bool split = slots.Count > 1 && Votes(slots[0]) == Votes(slots[1]) && Faith(slots[0]) == Faith(slots[1]);
                    if (h.mood != Nice) { pick = slots.Any(l => _hands[seat, l].step != _placed + 1) ? slots.First(l => _hands[seat, l].step != _placed + 1) : -1; if (pick < 0) { h.act = T + 1f; if (h.mood == Liar || ++h.slow < 3) return Do(); pick = slots[0]; } }   // il attend qu'on lui en montre une fausse
                    else if (split && h.slow++ == 0) { h.act = T + F(0.9f, 1.6f) * BotLag; return Do(); }
                    else if (split) pick = slots[R.Next(2)];
                    else if (R.Next(100) >= Faith(pick) && Votes(pick) < 2) { h.act = T + F(1.8f, 3f) * BotLag; return Do(); }   // il n'y croit pas : il attend un autre avis
                    h.x = SlotX(N, seat, pick); h.y = HandY; return Do(Play + pick);
                }
            }
            // il a trouvé : il la montre ; s'il s'est trompé, il regarde mieux et change d'avis
            if (h.to >= 0) { float gx = SlotX(N, h.to, h.slot), k = Math.Min(1f, dt * 7f); h.x += (gx - h.x) * k; h.y += (HandY - h.y) * k; }
            if (h.say < 0f || T < h.say || h.to < 0) return Do(); int show = Show + h.to * Slots + h.slot; bool shown = _shows.Any(s => s.seat == seat && s.to == h.to && s.slot == h.slot);
            if (h.mood == Nice && Find(_placed + 1, false, out int rs, out int rl) && (rs != h.to || rl != h.slot)) { h.say = T + F(2.2f, 4f) * BotLag; if (rs != seat) { h.to = rs; h.slot = rl; } else if (shown) h.say = -1f; } else h.say = -1f;
            return shown ? Do() : Do(show);
        }

        /// Un nouveau dessin : ce qu'il va montrer, et dans combien de temps.
        private void Search(int seat, Mind h, float more)
        {
            h.to = -1; h.say = -1f; if (h.mood == Mute) return; bool right = Find(_placed + 1, false, out int rs, out int rl) && rs != seat, fake = Find(_placed + 1, true, out int fs, out int fl) && fs != seat && !_hands[fs, fl].crossed;
            if (h.mood == Liar)
            {
                if (fake) { h.to = fs; h.slot = fl; } else { List<int> all = Enumerable.Range(0, N * Slots).Where(k => k / Slots != seat && k != rs * Slots + rl && !_hands[k / Slots, k % Slots].crossed && _hands[k / Slots, k % Slots].joke == 0).ToList(); if (all.Count == 0) return; int k0 = all[R.Next(all.Count)]; h.to = k0 / Slots; h.slot = k0 % Slots; }
                h.say = T + more + F(1.2f, 2.6f) * BotLag; return;
            }
            if (right && !(fake && R.Next(100) < BotFooled)) { h.to = rs; h.slot = rl; h.say = T + more + F(1.3f, 3.2f) * BotLag; }
            else if (fake && (right || R.Next(100) < BotAlone)) { h.to = fs; h.slot = fl; h.say = T + more + F(right ? 1.3f : 2.4f, right ? 3.2f : 4.4f) * BotLag; }
        }
    }
}
