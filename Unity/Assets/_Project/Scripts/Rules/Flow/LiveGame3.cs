using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 3 : la Radio des Nombres, le Direct du Pape Reptilien. Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== LA RADIO DES NOMBRES
    // Refaite le 26 décembre (Loïc : « il faut que les jeu soit amusant et facile à comprendre ») : un nombre, un bouton, une patte chacun.
    // Plus de station à chercher, de chiffres à retenir ni de clavier à deux doigts.

    [Serializable]
    public sealed class RadioV
    {
        public int round, word, need;            // le combientième mot, en partant de 1 ; ce que dit la poupée (LiveRadio.Words) ; combien de pattes cela fait
        public bool twist, rest;                 // « NON ! » : elle vient de changer d'avis ; le BIP a sonné, le mot suivant arrive
        public float u;                          // où en est l'aiguille : 0 à gauche du cadran, 1 au bout, et c'est le BIP
        public int down; public bool mine;       // combien de pattes sont sur le bouton, jamais à qui elles sont ; la mienne y est
        public string typed = ""; public int length;   // les chiffres écrits sur la porte, et combien il en faut
        public int strikes;                      // les alarmes
        public int stamp, was; public bool ok;   // monte à chaque BIP ; combien de pattes étaient posées à cet instant ; c'était le bon compte
    }

    /// La Radio des Nombres. Une poupée, posée sur un vieux poste, dit un nombre. L'aiguille traverse le cadran ; quand elle arrive au bout, « BIP ! » : il faut
    /// que pile ce nombre de pattes soit posé sur le bouton. Juste, un chiffre s'écrit sur la porte ; faux, c'est une alarme, et la troisième arrête tout.
    /// Toute la table voit combien de pattes sont posées, jamais à qui elles sont : une de trop au dernier moment, c'est peut-être une maladresse.
    /// Elle parle de plus en plus vite, dit « tout le monde sauf un », et vers la fin elle change d'avis en route.
    /// Gestes : garder le clic, et la patte reste posée ; Shout, crier « MOI ! », pour qui n'a pas de micro.
    public sealed class LiveRadio : LiveGame
    {
        public static float First = 5.4f, Last = 3.1f, Twist = 0.42f, TwistMore = 1.25f, Rest = 1.3f, RestBad = 2f;
        public const int Code = 8, MaxStrikes = 3, Rounds = Code + MaxStrikes - 1, Everyone = 5, ButOne = 6, Shout = 1;
        public const float DialX0 = 170f, DialX1 = 1070f;
        public static readonly string[] Words = { "ZÉRO", "UN", "DEUX", "TROIS", "QUATRE", "TOUT LE MONDE", "TOUT LE MONDE SAUF UN" };
        public const string Me = "MOI !";

        public static float Window(int round) => First + (Last - First) * Math.Min(1f, round / (Code - 1f));
        public override float Length => Enumerable.Range(0, Rounds).Sum(k => Window(k) * TwistMore + RestBad);

        private string _typed = "";
        private int _round = -1, _word, _next = -1, _strikes, _stamp, _was; private bool _ok, _twisted;
        private float _u, _rest;

        /// Pour les essais et les robots : le tour, ce qu'il faut de pattes, ce qui est posé, où en est l'aiguille, ce que la porte affiche.
        public int Round => _round;
        public int Word => _word;
        public int Need => NeedOf(_word);
        public int Down => In.Count(h => h.held);
        public float Needle => _u;
        public bool Resting => _rest > 0f;
        public string Typed => _typed;
        public int Strikes => _strikes;
        private float Now => Window(_round) * (_next >= 0 || _twisted ? TwistMore : 1f);
        public int NeedOf(int word) => word == Everyone ? N : word == ButOne ? N - 1 : word;

        protected override void Setup() { _hand = Enumerable.Range(0, N).Select(_ => new Hand()).ToArray(); Say(); }

        /// Le mot suivant : jamais deux fois de suite le même nombre de pattes, pour que quelqu'un doive toujours bouger.
        private void Say()
        {
            int last = _round < 0 ? -1 : Need; _round++; _u = 0f; _twisted = false; _next = -1;
            _word = _round == 0 ? Math.Min(2, N) : Pick(last); if (_round >= 5 && R.Next(100) < 40) _next = Pick(Need);
        }

        private int Pick(int not)
        {
            var bag = new List<int>();
            for (int w = _round < 2 ? 1 : 0; w <= Math.Min(4, N); w++) if (w != not) { bag.Add(w); if (w > 0) bag.Add(w); }
            if (_round >= 3) foreach (int w in new[] { Everyone, ButOne }) if (NeedOf(w) != not) { bag.Add(w); bag.Add(w); }
            return bag[R.Next(bag.Count)];
        }

        protected override void Act(int seat, LiveInput i) { if (i.act == Shout) Bark(seat, Me); }

        protected override void Tick(float dt)
        {
            if (Down != _count) { _before = _count; _count = Down; _countAt = T; }
            if (_rest > 0f) { _rest -= dt; if (_rest <= 0f) Say(); return; }
            _u += dt / Now;
            if (_next >= 0 && _u >= Twist) { _word = _next; _next = -1; _twisted = true; }
            if (_u >= 1f) Beep();
        }

        private void Beep()
        {
            _u = 1f; _stamp++; _was = Down; _ok = _was == Need; _rest = _ok ? Rest : RestBad;
            if (_ok) _typed += (char)('0' + Need); else _strikes++;
            if (_typed.Length >= Code || _strikes >= MaxStrikes) Finish();
        }

        /// N : les chiffres écrits sur la porte. M : les alarmes.
        public override LiveResult Result => new LiveResult { Level = _typed.Length >= Code ? 2 : _typed.Length >= 5 ? 1 : 0, N = _typed.Length, M = _strikes };

        protected override void Fill(LiveV v, int seat)
        {
            RadioV r = v.radio; r.round = _round + 1; r.word = _word; r.need = Need; r.twist = _twisted; r.rest = _rest > 0f; r.u = _u;
            r.down = Down; r.mine = In[seat].held; r.typed = _typed; r.length = Code; r.strikes = _strikes; r.stamp = _stamp; r.was = _was; r.ok = _ok;
        }

        // ------------------------------------------------------------------ les robots

        public static float BotLag = 0.3f, BotThink = 0.55f, BotFreeze = 0.4f; public static int BotCry = 45, BotFlip = 26;
        private sealed class Hand { public bool paw; public int round = -1, word = -1; public float at, flip = -1f; }
        private Hand[] _hand = new Hand[0]; private int _count, _before; private float _countAt = -9f;

        /// Un robot regarde combien de pattes sont posées, avec un temps de retard, et pose ou retire la sienne s'il en manque ou s'il y en a trop : à deux à la fois,
        /// ils se trompent comme une vraie table. Le possédé fait pareil et crie « MOI ! » comme les autres ; une fois sur quatre, il bouge au tout dernier moment.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Hand h = _hand[seat]; int act = -1, seen = T - _countAt < BotLag ? _before : _count, need = Need; float left = (1f - _u) * Now;
            if (h.round != _round) { h.round = _round; h.flip = seat == Possessed && R.Next(100) < BotFlip ? F(0.12f, 0.45f) : -1f; h.word = -1; }
            if (h.word != _word) { h.word = _word; h.at = T + BotThink * F(0.8f, 2f); }
            if (Resting) { if (_rest < 0.7f) h.paw = false; }
            else if (h.flip > 0f && left < h.flip) { if (Down == need) h.paw = !h.paw; h.flip = -1f; }
            else if (T >= h.at && left > BotFreeze)
            {
                int up = N - seen; h.at = T + BotThink * F(0.5f, 1.3f);
                if (!h.paw && seen < need && F() * Math.Max(1, up) < need - seen) { h.paw = true; if (need < N && R.Next(100) < BotCry) act = Shout; }
                else if (h.paw && seen > need && F() * seen < seen - need) h.paw = false;
            }
            return new LiveInput(1555f, 480f, h.paw, act);
        }
    }

    // =================================================================================================== LE DIRECT DU PAPE REPTILIEN
    // Refait le 26 décembre (Loïc : « il faut que les jeu soit amusant et facile à comprendre ») : un seul clic, et une seule question, « tu le crois ? ».
    // Plus de cri au clic droit, de scoop, ni de doigts à compter.

    [Serializable]
    public sealed class PapeV
    {
        public int cam, what; public float u;    // mon écran, que moi seul vois : 0 l'œil, 1 la main, 2 la bouche, 3 la mitre ; 0 rien, 1 les écailles, 2 et 3 une fausse alerte ; où en est l'image, de 0 à 1
        public int who = -1, call; public float left;   // qui vient de cliquer (-1 : personne) ; monte à chaque appel ; ce qui reste pour le suivre, de 1 à 0
        public List<int> hit = new List<int>();  // par siège : 1 s'il a cliqué
        public int need, proofs, scandals;       // combien de clics font une photo ; les preuves ; les scandales
        public string reel = "";                 // la pellicule : la caméra de chaque preuve, dans l'ordre
        public int stamp, kind, shotCam, shotWhat, shotSeat = -1;   // monte à chaque image montrée à toute la table : de quelle sorte (LivePape.Scandal…), quelle caméra, ce qu'elle montrait, à qui elle est
        public List<int> with = new List<int>(); // par siège : 1 s'il avait cliqué pour cette image-là
        public int line;                         // la phrase du discours
    }

    /// Le Direct du Pape Reptilien. Il lit son discours, et sa peau glisse. Chacun a une caméra braquée sur un morceau du Pape, et lui seul voit son écran. Qui voit des
    /// écailles clique ; les autres ont deux secondes pour le croire, et cliquer aussi. Presque toute la table a cliqué : la photo passe à l'antenne. Des écailles, c'est
    /// une preuve ; autre chose, c'est un scandale, et le troisième coupe l'antenne. Après chaque appel, chacun voit ce qu'il y avait vraiment sur cet écran, et à qui il est.
    /// La première fois, la peau glisse sur tous les écrans : tout le monde clique, et tout le monde a compris. Un seul geste : cliquer.
    public sealed class LivePape : LiveGame
    {
        public const int NeedWin = 6, NeedHalf = 4, MaxScandals = 3, Press = 0;
        /// Ce que l'antenne montre : une photo pour rien ; une preuve ; des écailles, et personne n'a cru celui qui les voyait ; des écailles, et leur écran n'a rien dit ; un appel pour rien, que personne n'a suivi.
        public const int Scandal = 0, Proof = 1, Unheard = 2, Missed = 3, Nothing = 4;
        public static float Seconds = 52f, FirstLook = 3.2f, Look = 2.2f, LastLook = 1.5f, Follow = 2.4f, Late = 0.4f, Calm = 1.3f, GapMin = 3.4f, GapMax = 5.6f, DecoyTime = 1.5f, LineTime = 5.2f;
        /// Les robots, sur cent : distraits devant leurs écailles, trop pressés devant une fausse alerte, et combien suivent un appel, selon les fois où celui-là s'est trompé ; puis le possédé.
        public static int Sleepy = 6, Jumpy = 8, Trust0 = 94, Trust1 = 66, Trust2 = 30, BadOwn = 35, BadDecoy = 45, BadFollow = 45;

        public override float Length => Seconds;
        /// Gagné : le Pape sort au balcon, et il faut le temps de voir ça.
        protected override float EndTime => Proofs >= NeedWin ? 4.2f : EndSeconds;
        private int[] _cam = new int[0], _what = new int[0], _last = new int[0], _count = new int[0], _wrong = new int[0];
        private float[] _from = new float[0], _until = new float[0], _decoy = new float[0];
        private bool[] _hit = new bool[0], _with = new bool[0];
        private readonly List<int> _turn = new List<int>();
        private float _next = 1.4f, _calm = -1f, _callAt;
        private int _slips, _who = -1, _call, _callWhat, _stamp, _kind, _shotCam, _shotWhat, _shotSeat = -1, _scandals;
        private string _reel = "";
        // les robots
        private float[] _botClick = new float[0], _botLie = new float[0];
        private int[] _botSaw = new int[0], _botCall = new int[0];

        /// Combien de clics font une photo : toute la table, sauf un.
        public int Need => N <= 2 ? N : N - 1;
        // Pour les essais : ce que montre l'écran d'un siège, celui qui voit des écailles (-1 : personne), qui appelle, et le reste.
        public int WhatOf(int seat) => _what[seat] == 1 ? T < _until[seat] ? 1 : 0 : _what[seat];
        public int SlipSeat => Array.IndexOf(_what, 1);
        public int Who => _who;
        public int Slips => _slips;
        public int Proofs => _reel.Length;
        public int Scandals => _scandals;
        public int Kind => _kind;
        public int ShotSeat => _shotSeat;
        public int ShotWhat => _shotWhat;

        protected override void Setup()
        {
            List<int> cams = Enumerable.Range(0, 4).ToList(); R.Shuffle(cams); _cam = Enumerable.Range(0, N).Select(p => cams[p % 4]).ToArray();
            _what = new int[N]; _last = new int[N]; _count = new int[N]; _wrong = new int[N]; _hit = new bool[N]; _with = new bool[N];
            _from = new float[N]; _until = Enumerable.Repeat(-10f, N).ToArray(); _decoy = Enumerable.Repeat(float.MaxValue, N).ToArray();
            _botClick = Enumerable.Repeat(float.MaxValue, N).ToArray(); _botLie = Enumerable.Range(0, N).Select(_ => F(12f, 20f)).ToArray(); _botSaw = new int[N]; _botCall = new int[N];
        }

        private void Show(int p, int what, float time) { _what[p] = _last[p] = what; _from[p] = T; _until[p] = T + time; _count[p]++; }

        protected override void Act(int seat, LiveInput i)
        {
            if (i.act != Press || _hit[seat]) return;
            bool scales = _what[seat] == 1;
            if (_who < 0 && !scales && T < _calm) return;   // un clic en retard, sur l'appel d'avant
            // il appelle ; et si l'appel en cours était pour rien, celui qui a vraiment les écailles le reprend à son nom
            if (_who < 0 || scales && _callWhat != 1) { _who = seat; _call++; _callAt = T; _callWhat = scales ? 1 : _what[seat] > 0 || T - _until[seat] < 0.8f ? _last[seat] : 0; }
            _hit[seat] = true;
            if (_hit.Count(h => h) >= Need) OnAir(_callWhat == 1 ? Proof : Scandal, _who, _callWhat);
        }

        /// Toute la table voit ce qu'il y avait sur cet écran, et à qui il est.
        private void OnAir(int kind, int seat, int what)
        {
            _stamp++; _kind = kind; _shotSeat = seat; _shotWhat = what; _shotCam = _cam[Math.Max(0, seat)];
            if (kind == Proof) _reel += _shotCam; else if (kind == Scandal) _scandals++;
            if (kind == Scandal || kind == Nothing) _wrong[seat]++;
            _who = -1; _calm = T + Calm; _with = _hit; _hit = new bool[N];
            if (what == 1) { for (int p = 0; p < N; p++) if (_what[p] == 1) { _what[p] = 0; _until[p] = T; } _next = T + F(GapMin, GapMax); }
            if (Proofs >= NeedWin || _scandals >= MaxScandals) Finish();
        }

        protected override void Tick(float dt)
        {
            if (_who >= 0)
            {
                if (_callWhat == 1) for (int p = 0; p < N; p++) if (_what[p] == 1) _until[p] = Math.Max(_until[p], T + 0.1f);   // la photo attend les autres : les écailles restent
                if (T - _callAt >= Follow) OnAir(_callWhat == 1 ? Unheard : Nothing, _who, _callWhat);
                if (Over) return;
            }
            // les écailles : d'abord partout à la fois, puis sur un seul écran, chacun son tour, et de moins en moins longtemps
            int slip = SlipSeat;
            if (slip >= 0 && _who < 0 && T >= _until[slip] + Late) OnAir(Missed, _what.Count(w => w == 1) > 1 ? -1 : slip, 1);
            else if (slip < 0 && _who < 0 && T >= _next && T < Length - 2f)
            {
                if (_slips++ == 0) { for (int p = 0; p < N; p++) Show(p, 1, FirstLook); return; }
                if (_turn.Count == 0) { _turn.AddRange(Enumerable.Range(0, N)); R.Shuffle(_turn); }
                int s = _turn[0]; _turn.RemoveAt(0); Show(s, 1, Look + (LastLook - Look) * Clamp(T / Length, 0f, 1f));
                if (_slips == 2) for (int p = 0; p < N; p++) _decoy[p] = T + F(1.5f, 7f);
            }
            // et chacun a ses fausses alertes, une fois que la règle est comprise
            for (int p = 0; p < N; p++)
            {
                if (_what[p] > 1 && T >= _until[p]) { _what[p] = 0; _decoy[p] = T + F(4f, 8f); }
                else if (_what[p] == 0 && T >= _decoy[p] && T - _until[p] > 0.8f) Show(p, 2 + R.Next(2), DecoyTime);
            }
        }

        /// N : les preuves. M : les scandales.
        public override LiveResult Result => new LiveResult { Level = Proofs >= NeedWin ? 2 : Proofs >= NeedHalf ? 1 : 0, N = Proofs, M = _scandals };

        protected override void Fill(LiveV v, int seat)
        {
            PapeV p = v.pape; p.cam = _cam[seat]; p.what = WhatOf(seat); p.u = p.what > 0 ? Clamp((T - _from[seat]) / Math.Max(0.1f, _until[seat] - _from[seat]), 0f, 1f) : 0f;
            p.who = _who; p.call = _call; p.left = _who >= 0 ? Clamp(1f - (T - _callAt) / Follow, 0f, 1f) : 0f; for (int s = 0; s < N; s++) p.hit.Add(_hit[s] ? 1 : 0);
            p.need = Need; p.proofs = Proofs; p.scandals = _scandals; p.reel = _reel;
            p.stamp = _stamp; p.kind = _kind; p.shotCam = _shotCam; p.shotWhat = _shotWhat; p.shotSeat = _shotSeat; for (int s = 0; s < N; s++) p.with.Add(_with[s] ? 1 : 0); p.line = (int)(Math.Max(0f, T) / LineTime);
        }

        /// Un robot loyal clique quand il voit des écailles, parfois devant une mouche, et suit les autres tant qu'ils ne l'ont pas trompé. Le possédé se tait souvent devant
        /// les siennes, clique sur ses mouches, et de temps en temps pour rien ; il suit une fois sur deux.
        protected override LiveInput BotHand(int seat, float dt)
        {
            var hand = new LiveInput(960f, 850f); bool bad = seat == Possessed;
            if (_what[seat] > 0 && _botSaw[seat] != _count[seat])
            {
                _botSaw[seat] = _count[seat]; int odds = _what[seat] == 1 ? bad && _slips > 1 ? BadOwn : 100 - Sleepy : bad ? BadDecoy : Jumpy;
                if (R.Next(100) < odds) _botClick[seat] = T + F(0.5f, 1.2f);
            }
            if (bad && T >= _botLie[seat]) { _botLie[seat] = T + F(14f, 24f); if (_who < 0 && _what[seat] == 0) _botClick[seat] = T; }
            if (_who >= 0 && _who != seat && _botCall[seat] != _call)
            {
                _botCall[seat] = _call; int w = _wrong[_who];
                if (R.Next(100) < (bad ? BadFollow : w == 0 ? Trust0 : w == 1 ? Trust1 : Trust2)) _botClick[seat] = Math.Min(_botClick[seat], T + F(0.5f, 1.4f));
            }
            if (T >= _botClick[seat]) { _botClick[seat] = float.MaxValue; hand.act = Press; }
            return hand;
        }
    }
}
