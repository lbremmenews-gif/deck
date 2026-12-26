using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 2 : la Cassette Maudite, l'Effet Mandela, Zone 51. Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== LA CASSETTE MAUDITE

    [Serializable]
    public sealed class CassetteV
    {
        public int phase;                        // 0 la bande passe, 1 le téléphone sonne, 2 une question, 3 la réponse
        public float u;                          // 0 à 1 : où l'on en est de cette phase
        public int shot = -1;                    // l'image de la bande (0 à 4)
        public int motif, count, color;          // ce que MA bande montre ; à la réponse, la vraie image
        public bool snow, hop;                   // ma bande est brouillée ; ma bande saute (l'image n'est pas sûre)
        public int q = -1, qMotif, qKind;        // la question (0 à 4) : sur quel motif ; 0 combien, 1 de quelle couleur
        public List<int> votes = new List<int>();// la réponse montrée par chacun (-1 : aucune)
        public int answer = -1, chosen = -1;     // à la réponse : la bonne, et celle de la table
        public int good, asked;                  // les bonnes réponses, les questions passées
        public string marks = "";                // une marque par question passée : « 1 » juste, « 0 » fausse
        public int reveal;                       // monte à chaque réponse
    }

    /// La Cassette Maudite. Une bande de cinq images étranges, puis le téléphone sonne et une voix pose cinq questions. Chacun a vu une bande un peu
    /// différente : à chaque image, l'un n'a eu que de la neige et un autre a vu un détail faux (sa bande « saute »). La table répond ensemble : la
    /// réponse la plus montrée compte, une égalité ne vaut rien. Gestes : 0 à 3, la réponse que je montre. Le possédé a la vraie bande.
    public sealed class LiveCassette : LiveGame
    {
        public const int Shots = 5, NeedWin = 4, NeedHalf = 3;
        public static float ShotTime = 2.3f, RingTime = 2.2f, AskTime = 6.5f, AnswerTime = 1.6f, HurryTime = 1f;
        /// Au pluriel, pour « Combien de … ? » (« d'échelles »).
        public static readonly string[] Motifs = { "puits", "échelles", "chaises", "mouches", "mains", "lunes", "portes", "clés" };
        public static readonly string[] Colors = { "ROUGE", "BLEU", "JAUNE", "VERT" };
        public static readonly string[] Counts = { "UN", "DEUX", "TROIS", "QUATRE" };

        public override float Length => Shots * ShotTime + RingTime + Shots * (AskTime + AnswerTime) + 1f;
        private readonly int[] _motif = new int[Shots], _count = new int[Shots], _color = new int[Shots], _lie = new int[Shots], _kind = new int[Shots], _order = new int[Shots];
        private readonly int[] _snow = new int[Shots], _false = new int[Shots];
        private int[] _vote = new int[0];
        private int _phase, _step, _good, _asked, _reveal, _answer = -1, _chosen = -1;
        private float _at, _voted;
        private string _marks = "";
        private float[] _botAt = new float[0];

        public static string Ask(int motif, int kind) => kind == 0 ? "Combien " + (motif == 1 ? "d'" : "de ") + Motifs[motif] + " ?" : "De quelle couleur étaient les " + Motifs[motif] + " ?";
        public static string Option(int kind, int i) => kind == 0 ? Counts[i] : Colors[i];

        protected override void Setup()
        {
            var motifs = Enumerable.Range(0, Motifs.Length).ToList(); R.Shuffle(motifs);
            var order = Enumerable.Range(0, Shots).ToList(); R.Shuffle(order);
            var seats = Enumerable.Range(0, N).ToList(); R.Shuffle(seats);
            for (int i = 0; i < Shots; i++)
            {
                _motif[i] = motifs[i]; _count[i] = R.Next(4); _color[i] = R.Next(4); _kind[i] = R.Next(2); _order[i] = order[i];
                int truth = _kind[i] == 0 ? _count[i] : _color[i]; _lie[i] = (truth + 1 + R.Next(3)) % 4;
                _false[i] = seats[i % N]; _snow[i] = N >= 4 ? seats[(i + 1) % N] : -1;   // à trois, personne n'a de neige : il resterait trop peu de témoins
            }
            _vote = Enumerable.Repeat(-1, N).ToArray(); _botAt = new float[N];
        }

        public int Truth(int shot) => _kind[shot] == 0 ? _count[shot] : _color[shot];
        public int AskedShot => _phase >= 2 ? _order[_step] : -1;
        private bool Fooled(int seat, int shot) => seat != Possessed && _false[shot] == seat;
        private bool Snowed(int seat, int shot) => seat != Possessed && _snow[shot] == seat;

        protected override void Act(int seat, LiveInput i)
        {
            if (_phase != 2 || i.act > 3 || _vote[seat] == i.act) return;
            _vote[seat] = i.act;
            Bark(seat, Option(_kind[_order[_step]], i.act) + " !");
        }

        private void Go(int phase) { _phase = phase; _at = T; _voted = 0f; }

        protected override void Tick(float dt)
        {
            float t = T - _at;
            switch (_phase)
            {
                case 0: if (t >= Shots * ShotTime) Go(1); break;
                case 1: if (t >= RingTime) { _step = 0; Question(); } break;
                case 2:
                    _voted = _vote.All(v => v >= 0) ? _voted + dt : 0f;   // tout le monde a répondu : on laisse une seconde pour changer d'avis
                    if (t < AskTime && _voted < HurryTime) break;
                    var by = _vote.Where(v => v >= 0).GroupBy(v => v).OrderByDescending(g => g.Count()).ToList();
                    _chosen = by.Count == 0 || (by.Count > 1 && by[1].Count() == by[0].Count()) ? -1 : by[0].Key;
                    _answer = Truth(_order[_step]); _asked++; _reveal++; _marks += _chosen == _answer ? '1' : '0'; if (_chosen == _answer) _good++;
                    Go(3); break;
                default:
                    if (t < AnswerTime) break;
                    if (++_step >= Shots) { _step = Shots - 1; Finish(); return; }
                    Question(); break;
            }
        }

        private void Question()
        {
            Go(2); _answer = _chosen = -1;
            for (int p = 0; p < N; p++) { _vote[p] = -1; _botAt[p] = T + F(0.8f, 2.2f); }
        }

        public override LiveResult Result => new LiveResult { Level = _good >= NeedWin ? 2 : _good >= NeedHalf ? 1 : 0, N = _good, M = _asked };

        protected override void Fill(LiveV v, int seat)
        {
            CassetteV c = v.cassette; float t = Math.Max(0f, T - _at);
            c.phase = _phase; c.good = _good; c.asked = _asked; c.reveal = _reveal; c.answer = _answer; c.chosen = _chosen; c.marks = _marks; c.votes.AddRange(_vote);
            c.u = Clamp(t / (_phase == 0 ? ShotTime : _phase == 1 ? RingTime : _phase == 2 ? AskTime : AnswerTime), 0f, 1f);
            if (_phase == 0 && T >= 0f)
            {
                int s = Math.Min(Shots - 1, (int)(t / ShotTime)); c.shot = s; c.u = Clamp(t / ShotTime - s, 0f, 1f);
                c.snow = Snowed(seat, s); c.hop = Fooled(seat, s);
                if (!c.snow) { c.motif = _motif[s]; c.count = _count[s]; c.color = _color[s]; if (c.hop) { if (_kind[s] == 0) c.count = _lie[s]; else c.color = _lie[s]; } }
            }
            if (_phase >= 2) { int s = _order[_step]; c.q = _step; c.qMotif = _motif[s]; c.qKind = _kind[s]; if (_phase == 3) { c.motif = _motif[s]; c.count = _count[s]; c.color = _color[s]; } }
        }

        /// Un robot montre ce qu'il a vu. Celui qui n'a rien vu, ou dont la bande sautait, attend et suit les autres. Le possédé ment deux fois sur trois.
        protected override LiveInput BotHand(int seat, float dt)
        {
            var hand = new LiveInput();
            if (_phase != 2 || T < _botAt[seat]) return hand;
            int s = _order[_step], mine = Truth(s); bool sure = !Snowed(seat, s) && !Fooled(seat, s);
            if (seat == Possessed) { _botAt[seat] = 1e9f; hand.act = R.Next(3) < 2 ? (_false[s] != seat && R.Next(3) > 0 ? _lie[s] : (mine + 1 + R.Next(3)) % 4) : mine; return hand; }
            if (sure) { _botAt[seat] = 1e9f; hand.act = mine; return hand; }
            var by = _vote.Where((x, p) => x >= 0 && p != seat).GroupBy(x => x).OrderByDescending(g => g.Count()).ToList();
            if (Fooled(seat, s) && _vote[seat] < 0) { _botAt[seat] = T + F(1f, 2f); hand.act = _lie[s]; return hand; }
            if (T - _at > AskTime * 0.6f || by.Sum(g => g.Count()) >= N - 1) { _botAt[seat] = T + 1.5f; if (by.Count > 0) hand.act = by[0].Key; }
            return hand;
        }
    }

    // =================================================================================================== L'EFFET MANDELA

    [Serializable]
    public sealed class MandelaV
    {
        public int phase;                        // 0 on regarde, 1 le noir, 2 on cherche, 3 la réponse
        public float u;
        public int round;                        // 0 à 2
        public string room = "";                 // l'état de chaque objet tel que JE le vois (« 0 » ou « 1 »)
        public List<int> picks = new List<int>();// l'objet montré par chacun (-1 : aucun)
        public int changed = -1, chosen = -1;    // à la réponse : l'objet qui a changé, celui de la table
        public int fooled = -1;                  // à la réponse : qui avait reçu un faux souvenir (-1 : personne)
        public int good, reveal;
    }

    /// L'Effet Mandela. La table retient un salon, la lumière s'éteint, un seul objet a changé. Dès le deuxième salon, un joueur reçoit un faux souvenir sans
    /// le savoir : dans sa mémoire à lui, c'est un autre objet qui était différent. Il est sûr de lui, et il se trompe. L'objet le plus montré est
    /// la réponse de la table. Gestes : 0 à 8, l'objet que je montre. Le possédé voit tout de suite le vrai.
    public sealed class LiveMandela : LiveGame
    {
        public const int Things = 9, Rounds = 3;
        public static float LookTime = 5.5f, DarkTime = 1.3f, FindTime = 9f, AnswerTime = 2.4f, HurryTime = 1.2f;
        public static readonly string[] ThingNames = { "LE PORTRAIT", "LA PORTE", "L'HORLOGE", "LE CHAT", "LA LAMPE", "LE VASE", "LA FENÊTRE", "LES LIVRES", "LE BOCAL" };

        public override float Length => Rounds * (LookTime + DarkTime + FindTime + AnswerTime) + 1f;
        private readonly bool[] _was = new bool[Things], _now = new bool[Things];
        private readonly List<int> _order = new List<int>();
        private int[] _pick = new int[0], _botThing = new int[0];
        private float[] _botAt = new float[0];
        private int _phase, _round, _changed, _wrong, _fool = -1, _good, _reveal, _chosen = -1;
        private float _at, _voted;

        protected override void Setup()
        {
            _order.AddRange(Enumerable.Range(0, Things)); R.Shuffle(_order);
            for (int i = 0; i < Things; i++) _was[i] = R.Next(2) == 0;
            _pick = new int[N]; _botAt = new float[N]; _botThing = new int[N];
            Look();
        }

        private void Look()
        {
            _phase = 0; _at = Math.Max(0f, T); _chosen = -1; _voted = 0f;
            _changed = _order[_round * 2]; _wrong = _order[_round * 2 + 1];
            // le faux souvenir : jamais au premier salon, jamais au possédé ; à trois, une seule fois (il resterait trop peu de témoins)
            var loyal = Enumerable.Range(0, N).Where(p => p != Possessed).ToList();
            _fool = _round == 1 || (N >= 4 && _round == 2) ? loyal[R.Next(loyal.Count)] : -1;
            for (int i = 0; i < Things; i++) _now[i] = i == _changed ? !_was[i] : _was[i];
            for (int p = 0; p < N; p++) { _pick[p] = -1; _botThing[p] = p == _fool ? _wrong : R.Next(7) > 0 ? _changed : -1; }
        }

        public int Changed => _changed;
        public int Fool => _fool;
        public int FalseThing => _wrong;
        public int Phase => _phase;

        protected override void Act(int seat, LiveInput i)
        {
            if (_phase != 2 || i.act >= Things || _pick[seat] == i.act) return;
            _pick[seat] = i.act; Bark(seat, ThingNames[i.act] + " !");
        }

        protected override void Tick(float dt)
        {
            float t = T - _at;
            switch (_phase)
            {
                case 0: if (t >= LookTime) { _phase = 1; _at = T; } break;
                case 1: if (t >= DarkTime) { _phase = 2; _at = T; for (int p = 0; p < N; p++) _botAt[p] = T + F(1.2f, 3.6f); } break;
                case 2:
                    _voted = _pick.All(v => v >= 0) ? _voted + dt : 0f;
                    if (t < FindTime && _voted < (_pick.Distinct().Count() == 1 ? HurryTime * 0.5f : HurryTime * 2.5f)) break;   // pas d'accord : on laisse le temps d'en parler
                    var by = _pick.Where(v => v >= 0).GroupBy(v => v).OrderByDescending(g => g.Count()).ToList();
                    _chosen = by.Count == 0 || (by.Count > 1 && by[1].Count() == by[0].Count()) ? -1 : by[0].Key;
                    if (_chosen == _changed) _good++;
                    _reveal++; _phase = 3; _at = T; break;
                default:
                    if (t < AnswerTime) break;
                    if (_round + 1 >= Rounds) { Finish(); return; }
                    _round++; for (int i = 0; i < Things; i++) _was[i] = _now[i];
                    Look(); break;
            }
        }

        public override LiveResult Result => new LiveResult { Level = _good >= Rounds ? 2 : _good == Rounds - 1 ? 1 : 0, N = _good, M = 0 };

        protected override void Fill(LiveV v, int seat)
        {
            MandelaV m = v.mandela;
            m.phase = _phase; m.round = _round; m.good = _good; m.reveal = _reveal; m.picks.AddRange(_pick); m.chosen = _chosen;
            m.u = Clamp((T - _at) / (_phase == 0 ? LookTime : _phase == 1 ? DarkTime : _phase == 2 ? FindTime : AnswerTime), 0f, 1f);
            for (int i = 0; i < Things; i++)
            {
                bool s = _phase <= 1 ? _was[i] : _now[i];
                // le faux souvenir : avant le noir, il voit déjà le vrai changement, et un autre objet à l'envers
                if (_phase <= 1 && seat == _fool) { if (i == _changed) s = _now[i]; else if (i == _wrong) s = !s; }
                m.room += s ? '1' : '0';
            }
            if (_phase == 3) { m.changed = _changed; m.fooled = _fool; }
        }

        /// Un robot loyal montre ce qu'il croit avoir vu ; une fois sur sept il n'a rien retenu et suit les autres ; au milieu du temps, un sur deux se
        /// range à l'avis du plus grand nombre. Le possédé appuie le faux souvenir.
        protected override LiveInput BotHand(int seat, float dt)
        {
            var hand = new LiveInput();
            if (_phase != 2 || T < _botAt[seat]) return hand;
            var by = _pick.Where((x, p) => x >= 0 && p != seat).GroupBy(x => x).OrderByDescending(g => g.Count()).ToList();
            if (seat == Possessed) { _botAt[seat] = 1e9f; hand.act = R.Next(5) < 2 ? _changed : _fool >= 0 ? _wrong : _order[Things - 1 - R.Next(3)]; return hand; }
            if (_pick[seat] < 0 && _botThing[seat] >= 0) { hand.act = _botThing[seat]; _botAt[seat] = T + F(1.5f, 2.5f); return hand; }
            _botAt[seat] = T + 1.5f;
            if (by.Count > 0 && (_pick[seat] < 0 || (by[0].Count() >= 2 && R.Next(3) > 0))) hand.act = by[0].Key;
            return hand;
        }
    }

    // =================================================================================================== ZONE 51

    [Serializable]
    public sealed class ZoneV
    {
        public List<float> at = new List<float>();     // où en est chacun : 0 le grillage, 100 le hangar
        public List<int> state = new List<int>();      // 0 caché derrière son cactus, 1 il court, 2 pris dans la lumière, 3 dans le hangar
        public bool light;                             // le projecteur éclaire toute la piste
        public float lamp;                             // 0 à 1 : depuis quand il est allumé
        public int watcher = -1;                       // celui qui a les jumelles en ce moment
        public bool warn;                              // les jumelles : le garde va rallumer (à l'écran du guetteur seulement)
        public int caught, turn;                       // montent à chaque joueur pris, à chaque allumage
        public int home;                               // combien sont dans le hangar
    }

    /// Zone 51. « Ils ne peuvent pas tous nous arrêter. » Tenir le clic : on court ; le lâcher : on se cache derrière un cactus en carton. Le projecteur se rallume au hasard ;
    /// seul celui qui a les jumelles voit le garde bouger une seconde avant, et les jumelles changent de main à chaque fois. Pris dans la lumière en
    /// train de courir, on recule. Gestes : 0 « STOP ! », 1 « COUREZ ! ».
    public sealed class LiveZone : LiveGame
    {
        public static float Seconds = 45f, RunSeconds = 16f, Warn = 1.1f, Grace = 0.35f, Back = 18f, Stun = 1.2f;
        public const int SayStop = 0, SayRun = 1;
        public const string Stop = "STOP !", Run = "COUREZ !";

        public override float Length => Seconds;
        private float[] _x = new float[0], _stun = new float[0], _botAt = new float[0];
        private float[] _botSlow = new float[0], _botLie = new float[0];
        private bool[] _run = new bool[0], _botRun = new bool[0];
        private readonly List<int> _turns = new List<int>();
        private bool _light; private float _next, _since, _dur = 1f;
        private int _watch, _caught, _turn;

        protected override void Setup()
        {
            _x = new float[N]; _stun = Enumerable.Repeat(-100f, N).ToArray(); _run = new bool[N]; _botAt = new float[N]; _botRun = Enumerable.Repeat(true, N).ToArray();
            _botSlow = Enumerable.Range(0, N).Select(_ => F(0.15f, 0.5f)).ToArray(); _botLie = Enumerable.Range(0, N).Select(_ => F(5f, 12f)).ToArray();
            _turns.AddRange(Enumerable.Range(0, N)); R.Shuffle(_turns);
            _next = F(3f, 4.5f);
        }

        public float At(int seat) => _x[seat];
        public bool Light => _light;
        private bool Home(int p) => _x[p] >= 100f;
        private int HomeCount { get { int n = 0; for (int p = 0; p < N; p++) if (Home(p)) n++; return n; } }
        /// Les jumelles : au suivant qui est encore dehors.
        private int Watcher { get { for (int k = 0; k < N; k++) { int p = _turns[(_watch + k) % N]; if (!Home(p)) return p; } return -1; } }

        protected override void Act(int seat, LiveInput i)
        {
            if (i.act == SayStop) Bark(seat, Stop); else if (i.act == SayRun) Bark(seat, Run);
        }

        protected override void Tick(float dt)
        {
            if (T >= _next)
            {
                _light = !_light; _since = T;
                if (_light) { _turn++; _dur = F(1.5f, 2.4f); _next = T + _dur; }
                else { _watch++; _next = T + F(2.2f, 4.4f); }
            }
            for (int p = 0; p < N; p++)
            {
                _run[p] = false;
                if (Home(p) || T < _stun[p] || !In[p].held) continue;
                _run[p] = true; _x[p] = Math.Min(100f, _x[p] + dt * 100f / RunSeconds);
                if (_light && T - _since > Grace && !Home(p)) { _x[p] = Math.Max(0f, _x[p] - Back); _stun[p] = T + Stun; _run[p] = false; _caught++; }
            }
            if (HomeCount >= N) Finish();
        }

        public override LiveResult Result
        {
            get { int h = HomeCount; return new LiveResult { Level = h >= Math.Max(2, N - 1) ? 2 : h * 2 >= N ? 1 : h > 0 && N <= 3 ? 1 : 0, N = h, M = _caught }; }
        }

        protected override void Fill(LiveV v, int seat)
        {
            ZoneV z = v.zone;
            for (int p = 0; p < N; p++) { z.at.Add(_x[p]); z.state.Add(Home(p) ? 3 : T < _stun[p] ? 2 : _run[p] ? 1 : 0); }
            z.light = _light; z.lamp = _light ? Clamp((T - _since) / _dur, 0f, 1f) : 0f; z.watcher = Watcher; z.caught = _caught; z.turn = _turn; z.home = HomeCount;
            z.warn = seat == z.watcher && !_light && _next - T < Warn;
        }

        /// Le guetteur loyal crie STOP dès qu'il voit bouger le garde ; les autres se cachent quand on crie, repartent quand la lumière s'éteint.
        /// Le possédé guetteur se cache sans rien dire une fois sur deux, crie parfois pour rien, et traîne en route.
        protected override LiveInput BotHand(int seat, float dt)
        {
            var hand = new LiveInput(); bool bad = seat == Possessed;
            if (Home(seat)) return hand;
            bool warn = seat == Watcher && !_light && _next - T < Warn;
            if (_light) { if (_botRun[seat] && T - _since >= _botSlow[seat]) { _botRun[seat] = false; _botSlow[seat] = F(0.15f, 0.5f); } if (!_botRun[seat]) _botAt[seat] = T + F(0.15f, 0.5f); }
            else if (bad && !warn && T >= _botLie[seat]) { hand.act = SayStop; _botLie[seat] = T + F(7f, 12f); }   // il crie pour rien
            else if (warn && _botRun[seat] && _next - T < Warn - 0.25f)
            {
                if (bad && _turn % 2 == 0) { _botRun[seat] = false; _botAt[seat] = _next + 0.1f; return hand; }   // il se cache sans rien dire
                hand.act = SayStop; _botRun[seat] = false; _botAt[seat] = _next + 0.1f;
            }
            else if (Barks.Any(b => b.text == Stop && b.seat != seat && T - b.at > 0.2f + 0.05f * seat && T - b.at < 0.6f)) { if (_botRun[seat]) { _botRun[seat] = false; _botAt[seat] = T + 1.4f; } }
            else if (!_botRun[seat] && T >= _botAt[seat]) _botRun[seat] = !bad || R.Next(60) == 0;
            hand.held = _botRun[seat];
            return hand;
        }
    }
}
