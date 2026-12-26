using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Le mini-jeu du lot 16 (demande de Loïc du 26 décembre 2026 : « un événement qui soit une parodie des conspirationnistes qui adorent Q, et que là, ça soit
    // M ») : MAnon. « Jacques a dit », mais c'est M, et il y a des faux. Il s'ajoute au tirage : il ne remplace aucun événement. Le moteur commun est dans
    // LiveGame.cs, les récompenses dans ArcanaGame.Live.cs, les moutons qui suivent la table au combat dans Arcana/ArcanaCombat.cs (FlockComes, SheepTakes).

    // =================================================================================================== MANON

    [Serializable]
    public sealed class ManonV
    {
        public int no = -1, kind = -1, phase;                // l'ordre en cours (le premier : 0), lequel c'est (LiveManon.Patte…) ; 0 : rien encore, 1 : on a le temps d'obéir, 2 : le cachet est montré à tous
        public float left, window;                           // ce qui reste de cette phase, et sa durée, en secondes
        public int seal; public float turn, spin;            // le cachet : 0 je ne le vois pas, 1 un M, 2 un W ; de combien il est tourné, et à quelle vitesse il tourne (degrés)
        public bool mine;                                    // c'est à moi de le lire, à personne d'autre (le possédé, lui, les voit tous)
        public List<int> does = new List<int>();             // par siège : 1, il est en train d'obéir ; à « faites treize », chacun ne sait que pour lui
        public List<int> count = new List<int>();            // par siège : ses bêlements, ses coups de sabot (les miens seulement), qui il montre (-1 : personne), ou s'il suit bien le lapin (sur cent)
        public int total, last = -1;                         // les coups de sabot de toute la table ; au cachet, qui a donné celui de trop
        public float lx, ly;                                 // le lapin blanc
        public List<int> done = new List<int>();             // les ordres passés : 1 réussi, 0 raté
        public List<int> wool = new List<int>();             // par siège : les touffes de son costume parties à la tondeuse, de 0 à 3
        public List<int> wrong = new List<int>();            // par siège : 1, il vient de se tromper
        public int black;                                    // le mouton noir, au dernier rang, a obéi
        public int marked = -1, shorn;                       // qui porte la pancarte ; combien de fois le troupeau s'est fait tondre
    }

    /// MAnon. Un troupeau en casquette attend les ordres de M, qu'il n'a jamais vu. Ils tombent sur l'écran géant : il faut les suivre avant la fin du temps… s'ils
    /// sont bien de M. Certains sont signés W, et ceux-là, surtout pas. Un seul joueur voit le cachet de cire, jamais le même deux fois de suite, et rien ne dit
    /// aux autres qui c'est. Le cachet arrive de travers, puis à l'envers, puis il tourne : un M à l'envers est un W. L'œil gravé dessus est toujours en haut.
    /// Un ordre est réussi quand toute la table a bien fait, sauf un joueur au plus. Puis le cachet est montré à tous : qui a menti se voit, ou s'est trompé.
    /// Le possédé voit tous les cachets. Seul, il ne fait rater aucun ordre : il lui faut tromper quelqu'un.
    /// Un secret, jamais dit : tout le troupeau obéit à tout, sauf un mouton noir, au dernier rang, qui n'obéit qu'à M.
    /// Gestes : Cry (« c'est un faux ! »), Tap (un clic : un bêlement, un coup de sabot), Point + le siège (le montrer), Drop (ne plus montrer personne).
    /// Lever la patte et fermer les yeux, c'est tenir le clic ; le ciel, le lapin et ne plus bouger, c'est la souris.
    public sealed class LiveManon : LiveGame
    {
        public const int Cry = 0, Tap = 1, Drop = 2, Point = 10;
        public const int Patte = 0, Bele = 1, Fige = 2, Ciel = 3, Lapin = 4, Treize = 5, Traitre = 6, Yeux = 7, Kinds = 8;
        public const int Orders = 10, Letter = 13, Bleats = 4, WoolMax = 3;
        public const string Shout = "C'est un faux !";
        /// Il faut Win ordres réussis pour que le troupeau suive la table, Half pour les pièces ; combien peuvent se tromper sans que l'ordre rate.
        public static int Win = 7, Half = 5, Slack = 1;
        /// Le temps d'obéir au premier ordre et au dernier ; à « faites treize », où il faut compter à voix haute ; le cachet montré à tous ; entre deux ordres ; avant le premier.
        public static float First = 5f, Last = 3.4f, Long = 8f, Show = 1.7f, Gap = 0.3f, Lead = 1.2f;
        /// Un geste fait ou lâché juste avant la fin compte encore ; sans bouger la souris, depuis combien de temps ; en haut de l'écran, jusqu'où ; à côté du lapin, et depuis combien
        /// de temps (il peut passer tout seul sous une souris qui ne le suit pas).
        public static float Grace = 0.2f, Still = 1f, Sky = 235f, Near = 135f, Nudge = 9f, Follow = 0.75f;
        /// Le lapin : sa vitesse, et où il court. Le mouton noir obéit quand cette part du temps est passée.
        public static float Hop = 330f, HopMore = 26f, HopLeft = 260f, HopRight = 1660f, Ground = 742f, BlackAt = 0.45f;

        private int[] _kind = new int[0], _seer = new int[0]; private bool[] _fake = new bool[0]; private float[] _turn = new float[0], _spin = new float[0];
        private int _no = -1, _phase, _good, _total, _last = -1, _marked = -1, _shorn; private float _at, _lx, _ly, _dir = 1f, _turnBack;
        private int[] _taps = new int[0], _point = new int[0], _wool = new int[0], _errors = new int[0], _lies = new int[0]; private bool[] _does = new bool[0], _wrong = new bool[0], _cried = new bool[0];
        private float[] _on = new float[0], _off = new float[0], _moved = new float[0], _ax = new float[0], _ay = new float[0], _with = new float[0]; private readonly List<int> _done = new List<int>();

        public override float Length => Lead + Enumerable.Range(0, Orders).Sum(Time) + (Orders - 1) * Gap + Orders * Show + 0.01f;
        /// « LA TEMPÊTE ARRIVE ! », une goutte tombe, et le M se retourne : il en faut le temps.
        protected override float EndTime => 6f;
        /// Pour les essais et les robots.
        public int No => _no;
        public int Phase => _phase;
        public int Kind => _no < 0 ? -1 : _kind[_no];
        public bool Fake => _no >= 0 && _fake[_no];
        public int Seer => _no < 0 ? -1 : _seer[_no];
        public int Good => _good;
        public int Total => _total;
        public bool Does(int seat) => _does[seat];
        public int WoolLost(int seat) => _wool[seat];
        private float Window => Time(_no);
        private float Time(int no) => no < _kind.Length && _kind[no] == Treize ? Long : First + (Last - First) * no / (Orders - 1);

        protected override void Setup()
        {
            T0(); _wool = new int[N]; _errors = new int[N]; _lies = new int[N]; _mind = Enumerable.Range(0, N).Select(_ => new Mind { trust = Enumerable.Repeat(0.92f, N).ToArray() }).ToArray();
            // d'abord ceux qu'on comprend du premier coup, puis les autres ; chacun passe une fois, et deux reviennent, mais pas tout de suite
            var easy = new List<int> { Patte, Bele, Ciel }; R.Shuffle(easy); var rest = new List<int> { Fige, Lapin, Treize, Traitre, Yeux, easy[2] }; R.Shuffle(rest);
            List<int> all = easy.Take(2).Concat(rest).ToList(); while (all.Count < Orders) { int k = R.Next(Kinds); if (!all.Skip(all.Count - 4).Contains(k)) all.Add(k); } _kind = all.ToArray();
            // le premier est toujours vrai ; un faux arrive vite ; jamais trois de suite ; « ne bougez plus » n'est un faux que quand la table a compris le jeu
            int fakes = 4 + R.Next(2);
            do { _fake = new bool[Orders]; for (int n = 0; n < fakes;) { int k = 1 + R.Next(Orders - 1); if (!_fake[k]) { _fake[k] = true; n++; } } }
            while (!(_fake[1] ^ _fake[2]) || Enumerable.Range(0, Orders - 2).Any(k => _fake[k] && _fake[k + 1] && _fake[k + 2]) || Enumerable.Range(0, 5).Any(k => _fake[k] && _kind[k] == Fige));
            // qui lit le cachet : chacun son tour, dans le désordre, jamais le même deux fois de suite
            var turn = new List<int>(); while (turn.Count < Orders) { List<int> bag = Enumerable.Range(0, N).ToList(); R.Shuffle(bag); if (turn.Count == 0 || bag[0] != turn[turn.Count - 1]) turn.AddRange(bag); } _seer = turn.Take(Orders).ToArray();
            _turn = Enumerable.Range(0, Orders).Select(k => k < 2 ? F(-24f, 24f) : F(0f, 360f)).ToArray(); _spin = Enumerable.Range(0, Orders).Select(k => k < 5 ? 0f : (R.Next(2) * 2 - 1) * F(50f, 95f)).ToArray();
        }

        private void T0()
        {
            float[] Never() => Enumerable.Repeat(-9f, N).ToArray(); _taps = new int[N]; _point = Enumerable.Repeat(-1, N).ToArray(); _does = new bool[N]; _wrong = new bool[N]; _cried = new bool[N]; _on = Never(); _off = Never();
            _moved = Enumerable.Repeat(T, N).ToArray(); _ax = In.Select(i => i.x).ToArray(); _ay = In.Select(i => i.y).ToArray(); _with = new float[N]; _total = 0; _last = -1;
        }

        // ------------------------------------------------------------------ les gestes

        protected override void Act(int seat, LiveInput i)
        {
            if (_phase != 1) return;
            if (i.act == Cry) { if (Bark(seat, Shout) && !_cried[seat]) { _cried[seat] = true; if (!Fake) _lies[seat]++; } return; }
            if (i.act == Tap) { _taps[seat]++; if (Kind == Treize && ++_total == Letter + (Fake ? 0 : 1)) _last = seat; return; }
            if (i.act == Drop) _point[seat] = -1; else if (i.act >= Point && i.act < Point + N && i.act - Point != seat) _point[seat] = i.act - Point;
        }

        /// Ce que fait ce joueur, là, maintenant : est-ce qu'il obéit ?
        private bool Obeys(int s)
        {
            switch (Kind)
            {
                case Patte: case Yeux: return In[s].held;
                case Bele: return _taps[s] >= Bleats;
                case Fige: return T - _moved[s] >= Still;
                case Ciel: return In[s].y < Sky;
                case Lapin: return _with[s] >= 1f;
                case Treize: return _taps[s] > 0;
                default: return _point[s] >= 0;
            }
        }

        // ------------------------------------------------------------------ les ordres

        protected override void Tick(float dt)
        {
            float wait = _phase == 1 ? Window : _phase == 2 ? Show : _no < 0 ? Lead : Gap;
            if (T >= _at + wait)
            {
                _at += wait;
                if (_phase == 0) { _no++; _phase = 1; T0(); _dir = R.Next(2) * 2 - 1; _lx = _dir > 0f ? HopLeft : HopRight; _ly = Ground; _turnBack = T + F(1.2f, 2.2f); }
                else if (_phase == 1) { Judge(); _phase = 2; }
                else if (_no + 1 >= Orders) { Finish(); return; }
                else _phase = 0;
            }
            if (_phase != 1) return;
            // le lapin court devant la scène, et change d'avis
            _lx += _dir * (Hop + HopMore * _no) * dt; if (_lx > HopRight && _dir > 0f || _lx < HopLeft && _dir < 0f || T >= _turnBack) { _dir = _lx > HopRight ? -1f : _lx < HopLeft ? 1f : -_dir; _turnBack = T + F(0.9f, 2.1f); }
            _ly = Ground - Math.Abs((float)Math.Sin((T - _at) * 7.5f)) * 105f;
            for (int s = 0; s < N; s++)
            {
                _with[s] = Clamp(_with[s] + (Len(In[s].x - _lx, In[s].y - _ly) < Near ? dt : -2f * dt) / Follow, 0f, 1.3f);
                if (Len(In[s].x - _ax[s], In[s].y - _ay[s]) > Nudge) { _moved[s] = T; _ax[s] = In[s].x; _ay[s] = In[s].y; }
                _does[s] = Obeys(s); if (_does[s]) _on[s] = T; else _off[s] = T;
            }
        }

        /// Le temps est passé : le cachet est montré à tous, et la tondeuse aussi. Qui a fait le contraire de ce qu'il fallait perd une touffe de laine.
        private void Judge()
        {
            if (Kind == Treize)
            {
                // le compte se fait à toute la table : celui qui a donné le coup de trop, ou, s'il en manque, ceux qui ont le moins tapé
                bool made = _total == Letter; int least = _taps.Min(); if (made != Fake) _last = -1; else for (int s = 0; s < N; s++) _wrong[s] = _last >= 0 ? s == _last : _taps[s] == least;
            }
            else for (int s = 0; s < N; s++) _wrong[s] = Fake ? _does[s] && T - _off[s] > Grace : !_does[s] && T - _on[s] > Grace;
            int bad = _wrong.Count(w => w); bool ok = Kind == Treize ? bad == 0 : bad <= Slack; _done.Add(ok ? 1 : 0); if (ok) _good++; if (Fake) _shorn++;
            for (int s = 0; s < N; s++) if (_wrong[s]) { _errors[s]++; _wool[s] = Math.Min(WoolMax, _wool[s] + 1); }
            // « montrez le traître » : le plus montré garde la pancarte jusqu'à la fin
            if (Kind == Traitre && !Fake) { int Votes(int t) => _point.Count(p => p == t); int most = Enumerable.Range(0, N).Max(Votes); if (most > 0) _marked = Enumerable.Range(0, N).Where(t => Votes(t) == most).OrderBy(_ => R.Next(1000)).First(); }
            for (int s = 0; s < N; s++) for (int by = 0; by < N; by++) if (_cried[by]) _mind[s].trust[by] = Clamp(_mind[s].trust[by] + (Fake ? 0.12f : -0.38f), 0.05f, 0.97f);
        }

        /// N : les ordres réussis. M : les erreurs de chacun (trois bits par siège), puis ses « c'est un faux ! » criés pour rien (trois bits par siège), puis qui porte la pancarte (trois bits ; sept : personne).
        public override LiveResult Result => new LiveResult { Level = _good >= Win ? 2 : _good >= Half ? 1 : 0, N = _good, M = Enumerable.Range(0, Math.Min(4, N)).Sum(s => Math.Min(7, _errors[s]) << (3 * s) | Math.Min(7, _lies[s]) << (12 + 3 * s)) | (_marked < 0 ? 7 : _marked) << 24 };

        protected override void Fill(LiveV v, int seat)
        {
            ManonV m = v.manon; bool shown = _phase == 2, sees = _phase == 1 && (seat == Seer || seat == Possessed); m.no = _no; m.kind = Kind; m.phase = _phase; m.total = _total; m.marked = _marked; m.shorn = _shorn; m.lx = _lx; m.ly = _ly; m.done.AddRange(_done); m.wool.AddRange(_wool);
            m.window = _phase == 1 ? Window : _phase == 2 ? Show : _no < 0 ? Lead : Gap; m.left = Over ? 0f : Clamp(_at + m.window - T, 0f, m.window); m.mine = _phase == 1 && seat == Seer;
            if (shown || sees) m.seal = Fake ? 2 : 1; if (sees) { m.spin = _spin[_no]; m.turn = _turn[_no] + _spin[_no] * (T - _at); } if (shown) m.last = _last; m.black = _phase > 0 && !Fake && (shown || T - _at > Window * BlackAt) ? 1 : 0;
            for (int s = 0; s < N; s++) { bool mute = Kind == Treize && s != seat && !shown; m.does.Add(_phase > 0 && _does[s] && !mute ? 1 : 0); m.count.Add(Kind == Traitre ? _point[s] : Kind == Lapin ? (int)(100f * Math.Min(1f, _with[s])) : mute ? 0 : _taps[s]); m.wrong.Add(shown && _wrong[s] ? 1 : 0); }
        }

        // ------------------------------------------------------------------ les robots

        /// Combien de fois sur cent un robot lit mal le cachet (droit, de travers, qui tourne), se trompe de geste, ou, possédé, ment.
        public static int BotRead = 2, BotTilt = 6, BotSpin = 11, BotSlip = 5, BotLie = 62;
        private sealed class Mind { public int no = -1, to, bark, taps; public float go, cry = -1f, stop = -1f, x = 960f, y = 620f, next; public bool obey, lie; public float[] trust = new float[0]; }
        private Mind[] _mind = new Mind[0];

        /// Un robot obéit après un instant de réflexion, sauf s'il voit un faux, ou s'il croit celui qui le crie : il croit de moins en moins qui s'est trompé. À la table, celui qui
        /// voit un vrai cachet le dit de vive voix : face à lui, un faux cri ne trompe qu'une fois sur deux.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Mind h = _mind[seat]; bool bad = seat == Possessed, reads = seat == Seer; LiveInput Do(bool held = false, int act = -1) => new LiveInput(h.x, h.y, held, act);
            if (_phase != 1) { h.y = 620f; h.x = 960f + 40f * (float)Math.Sin(T * 5f + seat); return Do(); }
            if (h.no != _no)
            {
                h.no = _no; h.cry = h.stop = -1f; h.obey = true; h.taps = 0; h.bark = Barks.Count == 0 ? 0 : Barks.Max(b => b.serial); h.go = T + F(0.8f, 1.9f); h.to = (seat + 1 + R.Next(N - 1)) % N; h.next = 0f;
                bool said = Fake; if (reads && !bad && R.Next(100) < (_spin[_no] != 0f ? BotSpin : _no < 2 ? BotRead : BotTilt)) said = !said;
                h.lie = bad && R.Next(100) < BotLie;
                if (bad) { h.obey = h.lie ? Fake : !Fake; if (h.lie ? !Fake : reads && Fake) h.cry = T + F(0.7f, 1.6f); }
                else if (reads) { h.obey = !said; if (said) h.cry = T + F(0.7f, 1.5f); }
                if (R.Next(100) < BotSlip) h.obey = !h.obey;
            }
            foreach (LiveBarkV b in Barks) if (b.serial > h.bark)
            {
                h.bark = b.serial; if (b.seat == seat || bad || reads) continue;
                float faith = _mind[seat].trust[b.seat] * (b.seat != Seer && Seer != Possessed && !Fake ? 0.5f : 1f); if (F() < faith) h.stop = T + F(0.3f, 0.8f);
            }
            if (h.stop >= 0f && T >= h.stop) { h.obey = false; h.stop = -1f; }
            if (h.cry >= 0f && T >= h.cry) { h.cry = -1f; return Do(false, Cry); }
            bool on = h.obey && T >= h.go; if (Kind != Fige || !on) h.x += 260f * dt * (float)Math.Sin(T * 6f + seat * 1.7f); h.y = 620f;
            switch (Kind)
            {
                case Patte: case Yeux: return Do(on);
                case Bele: if (on && h.taps < Bleats && T >= h.next) { h.taps++; h.next = T + F(0.16f, 0.3f); return Do(true, Tap); } return Do();
                case Ciel: if (on) h.y = 120f; return Do();
                case Lapin: if (on) { h.x = _lx - _dir * 30f; h.y = _ly; } return Do();
                case Treize:
                    // à la fin du compte, un seul continue : la table s'est mise d'accord. Le possédé, lui, en rajoute un
                    if (!on || T < h.next) return Do(); bool one = _total >= Letter - 3 && seat != _no % N; if (h.lie && !Fake ? _total > Letter || _total < Letter && one : _total >= Letter || one) return Do();
                    h.next = T + F(0.28f, 0.6f); return Do(true, Tap);
                case Traitre: if (on != _point[seat] >= 0) return Do(false, on ? Point + h.to : Drop); return Do();
                default: return Do();
            }
        }
    }
}
