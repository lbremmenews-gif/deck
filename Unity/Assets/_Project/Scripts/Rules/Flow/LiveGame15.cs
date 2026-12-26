using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Le mini-jeu du lot 15 (demande de Loïc du 25 décembre 2026 : « je veux que la moitié des event joués par les joueurs soit interactif ») :
    // Midsommeil, clin d'œil à Midsommar. La case Le Sacre était un vote (à qui la couronne ?) : elle se danse. Le premier jeu où l'on est les uns contre les
    // autres. Le moteur commun est dans LiveGame.cs, la couronne dans ArcanaGame.Live.cs.

    // =================================================================================================== MIDSOMMEIL

    /// Quelqu'un tire le ruban d'un autre, qui saute malgré lui. end : 0 on ne sait pas encore, 1 ça l'a sauvé, 2 il est retombé juste devant la guirlande.
    [Serializable]
    public sealed class SacrePullV { public int serial, seat, to, end; public float at; }

    [Serializable]
    public sealed class SacreV
    {
        public float a, w;                                   // où est la guirlande (0 : sur le premier danseur ; un tour : 2π), et sa vitesse
        public float grow;                                   // 0 à 1 : la seconde guirlande, en face de la première, se déroule
        public int turns, hint;                              // monte à chaque demi-tour ; de quel côté regarde l'ours (0 : devant lui)
        public List<int> lives = new List<int>();            // par siège : les fleurs de sa couronne ; à zéro, il dort
        public List<float> air = new List<float>();          // depuis combien de temps il a sauté (moins d'un : il est par terre)
        public List<float> down = new List<float>();         // la guirlande l'a fauché : ce qui reste avant qu'il se relève, de 1 à 0
        public List<int> by = new List<int>();               // qui l'a fait sauter (moins d'un : lui-même)
        public List<float> slack = new List<float>();        // son ruban est détendu, on ne peut pas encore le tirer : ce qu'il en reste, de 1 à 0
        public float wait;                                   // avant que je puisse tirer de nouveau un ruban, de 1 à 0
        public List<SacrePullV> pulls = new List<SacrePullV>();
        public int draws;                                    // monte quand les derniers debout tombent ensemble : personne ne perd sa dernière fleur
        public int winner = -1, bear = -1;                   // qui porte la couronne ; qui s'est endormi le premier (il finira dans l'ours)
    }

    /// Midsommeil. Le soleil ne se couche plus, et des anges en blanc font danser la table autour d'un mât fleuri. Une guirlande tourne au ras de l'herbe : il faut
    /// sauter quand elle passe. Trois chutes, trois fleurs perdues, et on s'endort. Le dernier debout porte la couronne : c'est la récompense de la case Le Sacre.
    /// Chacun peut tirer le ruban d'un autre : il saute malgré lui. Juste avant la guirlande, ça le sauve ; un peu trop tôt, il retombe devant. La table peut
    /// donc choisir à qui va la couronne, et quelqu'un peut la voler. Même endormi, on tire encore les rubans.
    /// Rien n'est caché : ce qui se joue, c'est qui aide qui. Le possédé tire deux fois plus souvent que les autres : qui compte les rubans finit par le voir.
    /// Un secret, jamais dit : l'ours qui danse derrière regarde du côté où la guirlande va repartir, avant la flûte.
    /// Gestes : Jump (sauter), Pull + le siège (tirer son ruban).
    public sealed class LiveSacre : LiveGame
    {
        public const int Jump = 0, Pull = 10, Lives = 3;
        /// Le saut ; ce qu'il faut pour sauter encore, de soi-même ou quand on vous a tiré ; combien de temps après la guirlande un saut compte encore, et combien
        /// de temps un clic fait trop tôt attend qu'on retombe.
        public static float Air = 0.62f, Rest = 0.08f, Stuck = 0.36f, Late = 0.14f, Early = 0.15f;
        /// Par terre, puis tranquille le temps de se relever ; avant de tirer encore un ruban ; avant qu'un ruban se retende ; les pattes prises par le ruban d'un autre.
        public static float DownTime = 1f, Safe = 0.6f, PullEvery = 4f, SlackTime = 1.6f, Busy = 0.28f;
        /// Un passage de la guirlande toutes les Slow secondes au départ, toutes les Fast à FastAt ; la seconde guirlande ; la durée d'un demi-tour ; l'ours, avant.
        public static float Seconds = 60f, Slow = 2.9f, Fast = 1.15f, FastAt = 46f, SecondAt = 24f, GrowTime = 1.4f, TurnTime = 0.8f, HintTime = 1.6f, First = 2.2f;
        private const float Round = (float)(Math.PI * 2);

        private int[] _lives = new int[0], _by = new int[0], _pulled = new int[0], _tripped = new int[0], _saved = new int[0]; private float[] _jump = new float[0], _down = new float[0], _hit = new float[0], _slack = new float[0], _ready = new float[0], _busy = new float[0], _want = new float[0], _fell = new float[0];
        private readonly List<SacrePullV> _pulls = new List<SacrePullV>(); private readonly List<int> _slept = new List<int>(); private int _serial, _turns, _dir = 1, _draws, _winner = -1; private float _a, _turnAt = -9f, _next;

        public override float Length => Seconds;
        /// La couronne, la robe de fleurs, et qui finit dans l'ours : il en faut le temps.
        protected override float EndTime => 5f;
        /// Pour les essais et les robots.
        public int Winner => _winner;
        public int LivesOf(int seat) => _lives[seat];
        public bool Asleep(int seat) => _lives[seat] <= 0;
        public bool InAir(int seat) => T - _jump[seat] < Air;
        public bool IsDown(int seat) => T - _down[seat] < DownTime;
        public int PulledBy(int seat) => _pulled[seat];
        public static float Spot(int seat, int seats) => Round * seat / seats;
        private float Grown => Clamp((T - SecondAt) / GrowTime, 0f, 1f);
        private int Arms => Grown >= 1f ? 2 : 1;
        /// Tous les combien elle passe sous les pattes de chacun.
        private float Every { get { float u = Clamp(T / FastAt, 0f, 1f); return Slow + (Fast - Slow) * (float)Math.Pow(u, 0.9); } }
        private float Speed => Round / (Every * (1f + Grown));
        /// De un à moins un pendant un demi-tour.
        private float Way { get { float u = (T - _turnAt) / TurnTime; return u >= 1f ? _dir : u < 0f ? _dir : -_dir * (1f - 2f * u); } }
        private static float Wrap(float a) { a %= Round; if (a > Math.PI) a -= Round; if (a < -Math.PI) a += Round; return a; }

        protected override void Setup()
        {
            float[] Never() => Enumerable.Repeat(-9f, N).ToArray(); _lives = Enumerable.Repeat(Lives, N).ToArray(); _by = Enumerable.Repeat(-1, N).ToArray(); _pulled = new int[N]; _tripped = new int[N]; _saved = new int[N];
            _jump = Never(); _down = Never(); _hit = Never(); _slack = Never(); _ready = Enumerable.Repeat(First, N).ToArray(); _busy = Never(); _want = Never(); _fell = Never(); _mind = Enumerable.Range(0, N).Select(_ => new Mind { pull = F(6f, 12f) }).ToArray();
            // elle part derrière un danseur tiré au sort, dans un sens tiré au sort : le premier à sauter en a le temps
            _dir = R.Next(2) * 2 - 1; _a = Spot(R.Next(N), N) + _dir * 0.3f; _next = F(8f, 11f);
        }

        // ------------------------------------------------------------------ les gestes

        protected override void Act(int seat, LiveInput i)
        {
            if (i.act == Jump) { _want[seat] = T; Hop(seat); return; }
            int to = i.act - Pull; if (to < 0 || to >= N || to == seat || T < _ready[seat] || !Asleep(seat) && IsDown(seat) || Asleep(to) || IsDown(to) || T < _slack[to]) return;
            _ready[seat] = T + (seat == Possessed ? PullEvery / 2f : PullEvery); _slack[to] = T + SlackTime; _busy[seat] = T + Busy; _pulled[seat]++; _jump[to] = T; _by[to] = seat; _pulls.Add(new SacrePullV { serial = ++_serial, seat = seat, to = to, at = T });
            if (_hit[to] >= 0f) { _hit[to] = -9f; Mark(to, 1); }
        }

        /// Il saute, s'il le peut ; sinon le clic attend un instant qu'il retombe.
        private void Hop(int seat)
        {
            if (Asleep(seat) || IsDown(seat) || T < _busy[seat] || T - _jump[seat] < Air + (_by[seat] >= 0 ? Stuck : Rest)) return;
            _want[seat] = -9f; _jump[seat] = T; _by[seat] = -1; _hit[seat] = -9f;
        }

        /// Ce qu'a donné le dernier ruban tiré à celui-là.
        private void Mark(int to, int end) { SacrePullV p = _pulls.LastOrDefault(q => q.to == to); if (p == null || p.end != 0) return; p.end = end; if (end == 1) _saved[p.seat]++; else _tripped[p.seat]++; }

        // ------------------------------------------------------------------ la danse

        protected override void Tick(float dt)
        {
            if (T >= _next && T - _turnAt > TurnTime && Room()) { _turnAt = T; _dir = -_dir; _turns++; _next = T + (T > 26f ? F(3.4f, 6.4f) : F(5f, 8.5f)); }
            float was = _a; _a += Speed * Way * dt; _pulls.RemoveAll(p => T - p.at > 2.5f);
            for (int s = 0; s < N; s++)
            {
                if (_want[s] >= 0f) { Hop(s); if (T - _want[s] > Early) _want[s] = -9f; }
                for (int k = 0; k < Arms; k++) { float d0 = Wrap(was + k * Round / 2f - Spot(s, N)), d1 = Wrap(_a + k * Round / 2f - Spot(s, N)); if (Math.Abs(d0) < 1f && Math.Abs(d1) < 1f && d0 < 0f != d1 < 0f) Cross(s); }
            }
            List<int> fall = Enumerable.Range(0, N).Where(s => _hit[s] >= 0f && T - _hit[s] >= Late).ToList(), up = Enumerable.Range(0, N).Where(s => !Asleep(s)).ToList();
            // les derniers debout tombent en même temps : personne ne perd sa dernière fleur, on continue
            bool draw = fall.Count > 0 && up.All(s => fall.Contains(s) && _lives[s] == 1); if (draw) _draws++; foreach (int s in fall) Fall(s, draw);
            up.RemoveAll(Asleep); if (up.Count <= 1 || T >= Length) { _winner = up.OrderByDescending(s => _lives[s]).ThenBy(s => _fell[s]).ThenBy(_ => R.Next(1000)).First(); Finish(); }
        }

        /// Un demi-tour ne s'arrête jamais sous les pattes de quelqu'un : la guirlande s'immobilise entre deux danseurs.
        private bool Room()
        {
            float stop = _a + _dir * Speed * TurnTime / 4f; for (int s = 0; s < N; s++) for (int k = 0; k < Arms; k++) if (Math.Abs(Wrap(stop + k * Round / 2f - Spot(s, N))) < 0.4f) return false; return true;
        }

        /// La guirlande est sous ses pattes. En l'air, elle passe ; sinon il a encore un instant pour sauter.
        private void Cross(int s)
        {
            if (Asleep(s) || T - _down[s] < DownTime + Safe || _hit[s] >= 0f) return;
            if (InAir(s)) { if (_by[s] >= 0) Mark(s, 1); return; }
            _hit[s] = T;
        }

        private void Fall(int s, bool draw)
        {
            _hit[s] = -9f; _down[s] = _fell[s] = T; if (_by[s] >= 0 && T - _jump[s] < Air + Stuck + Late) Mark(s, 2); if (draw) return; _lives[s]--; if (_lives[s] <= 0) _slept.Add(s);
        }

        /// Quelqu'un gagne toujours. N : qui porte la couronne, puis qui s'est endormi le premier (trois bits chacun). M : les rubans tirés par chacun (quatre bits par siège), puis ceux qui ont fait tomber (trois bits par siège).
        public override LiveResult Result => new LiveResult { Level = 2, N = Math.Max(0, _winner) | (_slept.Count > 0 ? _slept[0] : 7) << 3, M = Enumerable.Range(0, Math.Min(4, N)).Sum(s => Math.Min(15, _pulled[s]) << (4 * s) | Math.Min(7, _tripped[s]) << (16 + 3 * s)) };

        protected override void Fill(LiveV v, int seat)
        {
            SacreV m = v.sacre; m.a = _a; m.w = Over ? 0f : Speed * Way; m.grow = Grown; m.turns = _turns; m.draws = _draws; m.winner = _winner; m.bear = _slept.Count > 0 ? _slept[0] : -1; m.wait = Clamp((_ready[seat] - T) / (seat == Possessed ? PullEvery / 2f : PullEvery), 0f, 1f); m.pulls.AddRange(_pulls);
            m.hint = T - _turnAt < TurnTime ? _dir : T > _next - HintTime ? -_dir : 0;
            for (int s = 0; s < N; s++) { m.lives.Add(_lives[s]); m.air.Add(InAir(s) ? T - _jump[s] : -1f); m.down.Add(Clamp(1f - (T - _down[s]) / DownTime, 0f, 1f)); m.by.Add(_by[s]); m.slack.Add(Clamp((_slack[s] - T) / SlackTime, 0f, 1f)); }
        }

        // ------------------------------------------------------------------ les robots

        /// L'erreur d'un robot sur l'instant du saut ; combien de fois sur cent il rate un passage, au départ et à la fin ; ce qu'il met à voir un demi-tour.
        public static float BotOff = 0.08f, BotLag = 0.3f; public static int BotMiss = 5, BotTired = 20;
        private sealed class Mind { public float lead = 0.3f, pull, aim, seen = 9f; public bool miss; public int to = -1; }
        private Mind[] _mind = new Mind[0];

        /// Dans combien de temps la guirlande passe sous ce danseur, si elle continue comme elle va.
        private float Eta(int s, int way) { float best = 99f; for (int k = 0; k < Arms; k++) { float d = Wrap(Spot(s, N) - _a - k * Round / 2f) * way; if (d < 0f) d += Round; best = Math.Min(best, d / Speed); } return best; }

        /// Un robot saute un peu avant la guirlande, quelquefois à côté ; de temps en temps, il tire le ruban de celui à qui il reste le plus de fleurs.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Mind h = _mind[seat]; LiveInput Do(int act = -1) => new LiveInput(960f, 540f, false, act); int way = T - _turnAt < BotLag ? -_dir : _dir; float eta = Eta(seat, way);
            if (eta > h.seen + 0.3f) { h.lead = 0.3f + (F() + F() + F() - 1.5f) * 2f * BotOff; h.miss = R.Next(100) < BotMiss + (BotTired - BotMiss) * T / Length; }   // elle vient de passer : il se prépare pour la prochaine fois
            h.seen = eta; if (!Asleep(seat) && !IsDown(seat) && !h.miss && !InAir(seat) && eta <= h.lead && _want[seat] < 0f) return Do(Jump);
            if (T < h.pull || T < _ready[seat]) return Do();
            if (h.to < 0 || Asleep(h.to)) { List<int> who = Enumerable.Range(0, N).Where(s => s != seat && !Asleep(s)).ToList(); if (who.Count == 0) return Do(); int most = who.Max(s => _lives[s]); if (R.Next(100) < 60) who.RemoveAll(s => _lives[s] < most); h.to = who[R.Next(who.Count)]; h.aim = Air + Stuck / 2f + F(-0.3f, 0.3f); }
            if (IsDown(h.to) || T < _slack[h.to] || Math.Abs(Eta(h.to, way) - h.aim) > 0.05f || !Asleep(seat) && eta < Busy + 0.1f) return Do();
            int act = Pull + h.to; h.to = -1; h.pull = T + (seat == Possessed ? F(2.2f, 5f) : F(5f, 10f)); return Do(act);
        }
    }
}
