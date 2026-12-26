using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Le mini-jeu du lot 16 (demande de Loïc du 26 décembre 2026 : « un événement qui soit une parodie des conspirationnistes qui adorent Q, et que là, ça soit
    // M ») : MAnon. Refait le jour même, après son retour : « le jeu de M semble trop compliqué, et il faut que les jeux soient amusants et faciles à
    // comprendre ». C'est « Jacques a dit », avec M : une règle, un geste. Il s'ajoute au tirage : il ne remplace aucun événement. Le moteur commun est dans
    // LiveGame.cs, les récompenses dans ArcanaGame.Live.cs, les moutons qui suivent la table au combat dans Arcana/ArcanaCombat.cs (FlockComes, SheepTakes).

    // =================================================================================================== MANON

    [Serializable]
    public sealed class ManonV
    {
        public int no = -1, kind = -1, phase;                // l'ordre en cours (le premier : 0), lequel c'est (LiveManon.Bele…) ; 0 : la lettre tourne, 1 : elle s'est arrêtée, on clique ou pas, 2 : la tondeuse passe
        public float left, window;                           // ce qui reste de cette phase, et sa durée, en secondes
        public int letter;                                   // l'enseigne : 1 un M, 2 un W, 0 tant qu'elle tourne
        public int turns;                                    // combien de fois elle s'est retournée depuis qu'elle s'est arrêtée
        public bool creaks;                                  // elle grince : elle va se retourner, ou pas
        public int pulls;                                    // combien de fois la corde a été tirée ; toute la table la voit bouger
        public int rope = -1; public bool ready;             // au possédé seulement : combien de fois il peut encore la tirer, et s'il le peut maintenant ; -1 : ce n'est pas moi
        public List<int> did = new List<int>();              // par siège : 0 rien encore, 1 il a obéi à M, 2 il a obéi à W, 3 il n'a pas obéi à temps ; à partir de 2, la tondeuse est passée
        public List<int> done = new List<int>();             // les ordres passés : 1 réussi, 0 raté
        public List<int> wool = new List<int>();             // par siège : les touffes de son costume parties à la tondeuse, de 0 à 3
        public int black, shorn;                             // le mouton noir, au dernier rang, a obéi ; combien de fois le troupeau s'est fait tondre
    }

    /// MAnon. « Jacques a dit », mais c'est M. Un ordre idiot s'affiche, l'enseigne géante tourne au-dessus, et s'arrête d'un coup : sur un M, on clique avant la fin
    /// du temps ; sur un W, on ne touche à rien. Toute la table voit la même chose. Qui clique sur un W, ou dort sur un M, passe à la tondeuse. Un ordre est réussi
    /// quand un joueur au plus s'est trompé. Les deux premiers apprennent le jeu : un M, puis un W. Plus tard, l'enseigne grince et se retourne en plein ordre.
    /// Ce qui compte, c'est la lettre que le joueur voyait en cliquant et, à la fin du temps, celle qui reste.
    /// Le possédé a la corde : trois fois dans la partie, une fois par ordre au plus, il retourne l'enseigne. Tout le monde voit la corde bouger, personne ne voit qui l'a tirée.
    /// Un secret, jamais dit : tout le troupeau obéit à tout, sauf un mouton noir, au dernier rang, qui n'obéit qu'à M.
    /// Gestes : SawM et SawW (un clic, et la lettre que je voyais), Pull (la corde), Cry (« C'est un W ! », vrai ou faux).
    public sealed class LiveManon : LiveGame
    {
        public const int Cry = 0, SawM = 1, SawW = 2, Pull = 3;
        public const int Bele = 0, Patte = 1, Ciel = 2, Yeux = 3, Reveil = 4, Traitre = 5, Lapin = 6, Casquette = 7, Rond = 8, Saute = 9, Orders = 10;
        public const int LetterM = 1, LetterW = 2, WoolMax = 3, Pulls = 3;
        public const string Shout = "C'est un W !";
        /// Il faut Win ordres réussis pour que le troupeau suive la table, Half pour les pièces ; combien peuvent se tromper sans que l'ordre rate (à deux, personne).
        public static int Win = 7, Half = 5, Slack = 1;
        /// L'enseigne tourne tant de secondes avant de s'arrêter, et l'on a tant de temps pour cliquer : aux deux premiers ordres, puis du troisième au dernier. Ensuite, la tondeuse passe.
        public static float SpinSlow = 1.9f, SpinFirst = 1.2f, SpinLast = 0.7f, Slow = 3.2f, First = 2.3f, Last = 1.4f, Show = 1.2f;
        /// Un clic parti à temps compte encore, la lettre qu'il a vue aussi : il a voyagé jusqu'à l'hôte. Se retourner prend un instant, et tant qu'elle tourne, c'est un M.
        public static float Late = 0.25f, Memory = 0.5f, Turning = 0.22f;
        /// L'enseigne grince avant de se retourner ; après, on a au moins ce temps-là pour s'en apercevoir. Tout le monde a cliqué : on n'attend plus que cela. Le mouton noir réfléchit.
        public static float Creak = 0.4f, Again = 1.2f, Settled = 0.35f, BlackAt = 0.5f;

        private int[] _kind = new int[0], _lands = new int[0]; private List<float>[] _turns = new List<float>[0]; private float[] _bluff = new float[0];
        private int _no = -1, _phase, _letter, _was, _next, _count, _good, _shorn, _rope = Pulls, _pulledIn = -1; private float _from, _ends, _since, _lastAct;
        private int[] _did = new int[0], _wool = new int[0], _errors = new int[0]; private readonly List<int> _done = new List<int>();

        /// Au plus : un ordre s'arrête dès que tout le monde a cliqué, et chaque retournement laisse le temps de se reprendre.
        public override float Length => Enumerable.Range(0, Orders).Sum(k => Spin(k) + Time(k) + Late + Show + (k < _turns.Length ? _turns[k].Count : 0) * Again) + Pulls * Again + 0.1f;
        /// « LA TEMPÊTE ARRIVE ! », une goutte tombe, et l'enseigne s'arrête pour de bon : il en faut le temps.
        protected override float EndTime => 6.6f;
        /// Pour les essais et les robots.
        public int No => _no;
        public int Phase => _phase;
        public int Kind => _no < 0 ? -1 : _kind[_no];
        public int Letter => _phase == 0 ? 0 : _letter;
        public int Good => _good;
        public int Rope => _rope;
        public int Did(int seat) => _did[seat];
        public int WoolLost(int seat) => _wool[seat];
        public IReadOnlyList<float> Turns(int no) => _turns[no];
        private static float Ease(float slow, float a, float b, int no) => no < 2 ? slow : a + (b - a) * (no - 2) / (Orders - 3);
        private static float Spin(int no) => Ease(SpinSlow, SpinFirst, SpinLast, no);
        private static float Time(int no) => Ease(Slow, First, Last, no);
        private int Allowed => N > 2 ? Slack : 0;

        protected override void Setup()
        {
            _did = new int[N]; _wool = new int[N]; _errors = new int[N]; _mind = Enumerable.Range(0, N).Select(_ => new Mind()).ToArray();
            // « Bêlez ! » d'abord : on entend tout de suite que cela marche. « Réveillez-vous ! » vient juste après « Fermez les yeux ! »
            var rest = new List<int> { Patte, Ciel, Yeux, Traitre, Lapin, Casquette, Rond, Saute }; R.Shuffle(rest); rest.Insert(rest.IndexOf(Yeux) + 1, Reveil); _kind = new[] { Bele }.Concat(rest).ToArray();
            // la lettre qui reste à la fin : un M, un W, puis trois ou quatre W en tout (on clique plus souvent qu'on n'attend), jamais trois W de suite, ni quatre M
            int[] ends = new int[0]; int fakes = 3 + R.Next(2); bool Row(int letter, int n) => Enumerable.Range(0, Orders - n + 1).Any(k => ends.Skip(k).Take(n).All(e => e == letter));
            do { ends = Enumerable.Repeat(LetterM, Orders).ToArray(); ends[1] = LetterW; for (int n = 1; n < fakes;) { int k = 2 + R.Next(Orders - 2); if (ends[k] == LetterM) { ends[k] = LetterW; n++; } } }
            while (Row(LetterW, 3) || Row(LetterM, 4) || ends.Skip(3).Take(6).All(e => e == LetterM));
            // à partir du quatrième, elle se retourne parfois en plein ordre : au moins une fois dans chaque sens, et deux fois au dernier
            List<int> Some(int letter, int n) { List<int> all = Enumerable.Range(3, Orders - 4).Where(k => ends[k] == letter).ToList(); R.Shuffle(all); return all.Take(n).ToList(); }
            List<int> traps = Some(LetterW, 1 + R.Next(2)), wakes = Some(LetterM, 1 + R.Next(2)); _turns = Enumerable.Range(0, Orders).Select(_ => new List<float>()).ToArray(); _bluff = Enumerable.Repeat(-1f, Orders).ToArray();
            foreach (int k in traps) _turns[k].Add(F(0.5f, 0.85f)); foreach (int k in wakes) _turns[k].Add(F(0.8f, 1.2f)); float one = F(0.65f, 0.85f); _turns[Orders - 1].AddRange(new[] { one, one + F(0.75f, 0.95f) });
            _lands = Enumerable.Range(0, Orders).Select(k => _turns[k].Count % 2 == 0 ? ends[k] : LetterM + LetterW - ends[k]).ToArray();
            // et parfois elle grince pour rien
            List<int> calm = Enumerable.Range(3, Orders - 4).Where(k => _turns[k].Count == 0).ToList(); if (calm.Count > 0) _bluff[calm[R.Next(calm.Count)]] = F(0.3f, 0.7f);
        }

        // ------------------------------------------------------------------ les gestes

        protected override void Act(int seat, LiveInput i)
        {
            if (i.act == Cry) { Bark(seat, Shout); return; }
            if (_phase != 1) return;
            if (i.act == Pull) { if (seat == Possessed && _rope > 0 && _pulledIn != _no) { _rope--; _pulledIn = _no; Turn(); } return; }
            if (i.act != SawM && i.act != SawW || _did[seat] > 1) return;
            // la lettre d'il y a un instant compte encore : c'est celle que ce joueur avait sous les yeux
            int saw = i.act == SawW ? LetterW : LetterM; if (saw != _letter && (saw != _was || T - _since > Memory)) saw = _letter;
            if (saw == LetterW) Shear(seat, 2); else _did[seat] = 1;
            _lastAct = T;
        }

        private void Shear(int seat, int why) { _did[seat] = why; _errors[seat]++; _wool[seat] = Math.Min(WoolMax, _wool[seat] + 1); }

        // ------------------------------------------------------------------ l'enseigne

        /// Elle se retourne : ceux qui n'ont rien fait ont le temps de s'en apercevoir.
        private void Turn() { _was = _letter; _letter = LetterM + LetterW - _letter; _since = T; _count++; _ends = Math.Max(_ends, T + Again); }

        private void Begin(int no) { _no = no; _phase = 0; _count = 0; _from = T; _ends = T + Spin(no); _did = new int[N]; }

        protected override void Tick(float dt)
        {
            if (_no < 0) Begin(0);
            if (_phase == 0) { if (T < _ends) return; _phase = 1; _letter = _lands[_no]; _was = 0; _next = 0; _since = _from = T; _ends = T + Time(_no); return; }
            if (_phase == 2) { if (T < _ends) return; if (_no + 1 < Orders) Begin(_no + 1); else Finish(); return; }
            if (_next < _turns[_no].Count && T >= _from + _turns[_no][_next]) { _next++; Turn(); }
            if (T >= _ends + Late || _did.All(d => d > 0) && T >= _lastAct + Settled) Judge();
        }

        /// Le temps est passé : qui n'a pas obéi à M est tondu, lui aussi. Le troupeau, lui, a obéi à W.
        private void Judge()
        {
            if (_letter == LetterM) { for (int s = 0; s < N; s++) if (_did[s] == 0) Shear(s, 3); } else _shorn++;
            bool ok = _did.Count(d => d > 1) <= Allowed; _done.Add(ok ? 1 : 0); if (ok) _good++;
            _phase = 2; _from = T; _ends = T + Show;
        }

        /// N : les ordres réussis. M : les erreurs de chacun (trois bits par siège), puis combien de fois la corde a été tirée.
        public override LiveResult Result => new LiveResult { Level = _good >= Win ? 2 : _good >= Half ? 1 : 0, N = _good, M = Enumerable.Range(0, Math.Min(4, N)).Sum(s => Math.Min(7, _errors[s]) << (3 * s)) | (Pulls - _rope) << 12 };

        protected override void Fill(LiveV v, int seat)
        {
            ManonV m = v.manon; m.no = _no; m.kind = Kind; m.phase = _phase; m.letter = Letter; m.turns = _count; m.window = Math.Max(0f, _ends - _from); m.left = Over || _no < 0 ? 0f : Clamp(_ends - T, 0f, m.window);
            m.creaks = _phase == 1 && (_next < _turns[_no].Count && T >= _from + _turns[_no][_next] - Creak || _bluff[_no] >= 0f && T >= _from + _bluff[_no] && T < _from + _bluff[_no] + Creak);
            m.pulls = Pulls - _rope; if (seat == Possessed) { m.rope = _rope; m.ready = _phase == 1 && _rope > 0 && _pulledIn != _no; }
            m.did.AddRange(_did); m.done.AddRange(_done); m.wool.AddRange(_wool); m.shorn = _shorn; m.black = _phase > 0 && _letter == LetterM && T - _since > BlackAt ? 1 : 0;
        }

        // ------------------------------------------------------------------ les robots

        /// Sur cent : un robot clique sur un W, s'endort sur un M, ou croit celui qui crie. Possédé, il ment, tire la corde, ou se trompe exprès.
        public static int BotItch = 19, BotDoze = 16, BotFaith = 50, BotWarn = 14, BotLie = 50, BotTug = 45, BotFoul = 72;
        /// Le temps qu'il met à réagir, au plus vite et au plus lent ; et l'instant où sa patte est déjà partie : il ne peut plus la retenir.
        public static float BotFast = 0.45f, BotSlow = 1.1f, BotSet = 0.36f;
        private sealed class Mind { public int no = -1, turns, bark; public float go, tug = -1f, cry = -1f; public bool wants, set, foul; }
        private Mind[] _mind = new Mind[0];

        private void Read(Mind h)
        {
            bool w = _letter == LetterW, wrong = _no > 1 && R.Next(100) < (w ? BotItch : BotDoze) || h.foul;
            h.turns = _count; h.wants = w == wrong; h.go = T + F(BotFast, BotSlow) * (_no < 2 ? 1.3f : 1f);
        }

        /// Un robot lit la lettre, puis clique un instant plus tard : si elle se retourne juste avant, c'est trop tard. Les deux premiers ordres, il les réussit : on apprend en le regardant.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Mind h = _mind[seat]; bool bad = seat == Possessed; LiveInput Do(int act = -1) => new LiveInput(960f + 40f * (float)Math.Sin(T * 5f + seat), 620f, false, act);
            if (_phase != 1) return Do(); int last = Barks.Count == 0 ? 0 : Barks.Max(b => b.serial);
            if (h.no != _no)
            {
                h.no = _no; h.set = false; h.bark = last; h.foul = bad && _no > 1 && R.Next(100) < BotFoul; h.tug = h.cry = -1f; bool m = _letter == LetterM;
                if (bad && _no > 1 && _rope > 0 && R.Next(100) < BotTug) h.tug = T + (m ? F(0.35f, 0.75f) : Time(_no) * F(0.5f, 0.8f));
                if (_no > 0 && (bad ? m && R.Next(100) < BotLie : !m && R.Next(100) < BotWarn)) h.cry = T + F(0.15f, 0.5f);
                Read(h);
            }
            else if (h.turns != _count && !h.set) Read(h);
            if (h.wants && T >= h.go - BotSet) h.set = true;
            if (last > h.bark) { if (!bad && !h.set && _letter == LetterM && _no > 1 && Barks.Any(b => b.serial > h.bark && b.seat != seat) && R.Next(100) < BotFaith) h.wants = false; h.bark = last; }
            if (h.tug >= 0f && T >= h.tug) { h.tug = -1f; return Do(Pull); }
            if (h.cry >= 0f && T >= h.cry) { h.cry = -1f; return Do(Cry); }
            if (!h.wants || T < h.go || _did[seat] != 0) return Do();
            h.wants = h.set = false; return Do(_letter == LetterW && T - _since > Turning ? SawW : SawM);
        }
    }
}
