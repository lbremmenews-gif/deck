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

    [Serializable]
    public sealed class PapeV
    {
        public int cam;                          // ma caméra : 0 l'œil, 1 la main, 2 la bouche, 3 la mitre
        public int what;                         // ce qu'elle montre : 0 rien, 1 la peau glisse, 2 et 3 une fausse alerte
        public float u;                          // 0 à 1 : où en est cette image
        public List<float> lit = new List<float>();   // par siège : depuis combien de secondes il a appuyé (-1 : sa lampe est éteinte)
        public float cool;                       // 0 à 1 : mon bouton se recharge
        public int need, proofs, scandals;       // combien il faut de doigts ; les preuves ; les scandales
        public string reel = "";                 // la pellicule : pour chaque occasion passée, la caméra qui l'a prouvée (0 à 3), « - » si elle est manquée
        public int stamp, stampKind, stampCam, stampSeat = -1;   // monte à chaque image à l'antenne : 1 une preuve, 0 un scandale ; quelle caméra ; le premier doigt
        public int line;                         // la phrase du discours
    }

    /// Le Direct du Pape Reptilien. Il lit son discours, et sa peau glisse. Chacun a une caméra braquée sur un morceau du Pape ; quand la peau glisse, une
    /// seule la voit. Elle crie, et presque toute la table doit cliquer avant que l'écaille disparaisse : c'est une preuve. Deux doigts qui cliquent
    /// pour rien, et c'est le scandale ; au troisième, on coupe l'antenne. Le plus rapide emporte le scoop. Gestes : 0 passer à l'antenne, 1 crier « MAINTENANT ! ».
    public sealed class LivePape : LiveGame
    {
        public const int Shots = 6, MaxScandals = 3, NeedWin = 4, NeedHalf = 2, Press = 0, SayNow = 1;
        public static float FirstWindow = 2.7f, LastWindow = 2.1f, DecoyTime = 1.2f, Together = 0.9f, Cool = 1.6f, Rest = 1.3f, Quarrel = 4f, LineTime = 5.2f;
        public const string Now = "MAINTENANT !";

        private sealed class Moment { public float At, For; public int Seat, What; public bool Shown; }
        private readonly List<Moment> _all = new List<Moment>();
        private float _length = 50f;
        public override float Length => _length;
        private float[] _press = new float[0], _react = new float[0];
        private int[] _first = new int[0], _cam = new int[0];
        private Moment _now;
        private float _calmUntil = -1f;          // après une preuve ou une occasion manquée, les clics en retard ne comptent pas
        private string _reel = "";
        private int _proofs, _scandals, _stamp, _stampKind, _stampCam, _stampSeat = -1;
        private float[] _botPress = new float[0], _botCry = new float[0], _botLie = new float[0]; private int[] _botHeard = new int[0], _botSeen = new int[0], _lies = new int[0]; private int _lastCry = -1;

        public int Need => N <= 2 ? N : N - 1;

        protected override void Setup()
        {
            var cams = Enumerable.Range(0, 4).ToList(); R.Shuffle(cams); _cam = Enumerable.Range(0, N).Select(p => cams[p % 4]).ToArray();
            // six vraies occasions : chacun en a une ou deux ; entre elles, zéro, une ou deux fausses alertes
            var who = new List<int>(); while (who.Count < Shots) { List<int> turn = Enumerable.Range(0, N).ToList(); R.Shuffle(turn); who.AddRange(turn); }
            float t = 2.4f;
            for (int i = 0; i < Shots; i++)
            {
                for (int d = i == 0 ? 1 : R.Next(3); d > 0; d--) { t += F(0.5f, 1.3f); _all.Add(new Moment { At = t, For = DecoyTime, Seat = R.Next(N), What = 2 + R.Next(2) }); t += DecoyTime + 0.35f; }
                t += F(0.6f, 1.8f); float w = FirstWindow + (LastWindow - FirstWindow) * i / (Shots - 1f);
                _all.Add(new Moment { At = t, For = w, Seat = who[i], What = 1 }); t += w + 0.7f;
            }
            _length = t + 0.8f;
            _press = Enumerable.Repeat(-10f, N).ToArray(); _first = new int[N]; _react = new float[N];
            _botPress = Enumerable.Repeat(1e9f, N).ToArray(); _botCry = Enumerable.Repeat(1e9f, N).ToArray(); _botLie = Enumerable.Range(0, N).Select(_ => F(6f, 12f)).ToArray();
            _botHeard = new int[N]; _botSeen = Enumerable.Repeat(-1, N).ToArray(); _lies = new int[N];
        }

        /// Pour les essais : la vraie occasion en cours (le siège dont la caméra la montre), -1 sinon.
        public int SlipSeat => _now != null && _now.What == 1 ? _now.Seat : -1;
        public int Proofs => _proofs;
        public int Scandals => _scandals;

        protected override void Act(int seat, LiveInput i)
        {
            if (i.act == SayNow) { if (Bark(seat, Now)) _lastCry = seat; return; }
            if (i.act != Press || T - _press[seat] < Cool) return;
            _press[seat] = T;
        }

        private void OnAir(int kind, int cam, int seat) { _stamp++; _stampKind = kind; _stampCam = cam; _stampSeat = seat; _calmUntil = T + Rest; }

        protected override void Tick(float dt)
        {
            if (_now != null && T >= _now.At + _now.For) { if (_now.What == 1) { _reel += '-'; _calmUntil = T + 0.6f; } _now = null; }
            if (_now == null) { _now = _all.FirstOrDefault(m => !m.Shown && T >= m.At); if (_now != null) _now.Shown = true; }
            if (_now != null && _now.What == 1)
            {
                List<int> on = Enumerable.Range(0, N).Where(p => _press[p] >= _now.At).OrderBy(p => _press[p]).ToList();
                if (on.Count < Need) return;
                _proofs++; _reel += _cam[_now.Seat]; _first[on[0]]++; _react[on[0]] += _press[on[0]] - _now.At;
                OnAir(1, _cam[_now.Seat], on[0]); _now = null;
                return;
            }
            // rien à voir : deux doigts presque ensemble, et le monde entier regarde un vieux monsieur lire
            if (T < _calmUntil) return;
            List<int> wrong = Enumerable.Range(0, N).Where(p => T - _press[p] < Together && _press[p] > _calmUntil).ToList();
            if (wrong.Count < Math.Min(2, N)) return;
            _scandals++; if (_lastCry >= 0) _lies[_lastCry]++;
            // et le temps de se disputer : un menteur ne peut pas enchaîner trois scandales avant que la table ait compris qui crie pour rien
            OnAir(0, _cam[wrong[0]], -1); _calmUntil = T + Quarrel;
            if (_scandals >= MaxScandals) Finish();
        }

        /// Le plus rapide : qui a cliqué le premier le plus souvent (à égalité, le plus vite). -1 : personne.
        public int Best => _proofs == 0 ? -1 : Enumerable.Range(0, N).Where(p => _first[p] > 0).OrderByDescending(p => _first[p]).ThenBy(p => _react[p] / _first[p]).First();

        /// N : les preuves. M : dix fois les scandales, plus le siège du plus rapide compté à partir de 1 (0 : personne).
        public override LiveResult Result => new LiveResult { Level = _proofs >= NeedWin ? 2 : _proofs >= NeedHalf ? 1 : 0, N = _proofs, M = _scandals * 10 + Best + 1 };

        protected override void Fill(LiveV v, int seat)
        {
            PapeV p = v.pape; bool mine = _now != null && _now.Seat == seat;
            p.cam = _cam[seat]; p.what = mine ? _now.What : 0; p.u = mine ? Clamp((T - _now.At) / _now.For, 0f, 1f) : 0f;
            for (int s = 0; s < N; s++) p.lit.Add(T - _press[s] < Cool ? T - _press[s] : -1f);
            p.cool = Clamp(1f - (T - _press[seat]) / Cool, 0f, 1f); p.need = Need; p.proofs = _proofs; p.scandals = _scandals; p.reel = _reel;
            p.stamp = _stamp; p.stampKind = _stampKind; p.stampCam = _stampCam; p.stampSeat = _stampSeat; p.line = (int)(Math.Max(0f, T) / LineTime);
        }

        /// Un robot loyal crie quand sa caméra montre l'écaille, se trompe une fois sur dix devant une fausse alerte, et clique quand un autre crie, tant que
        /// celui-là ne l'a pas déjà trompé. Le possédé se tait devant la sienne, crie pour rien, et clique une fois sur deux.
        protected override LiveInput BotHand(int seat, float dt)
        {
            var hand = new LiveInput(960f, 850f); bool bad = seat == Possessed;
            int k = _now == null ? -1 : _all.IndexOf(_now);
            if (k >= 0 && _now.Seat == seat && _botSeen[seat] != k)
            {
                _botSeen[seat] = k; bool cry = bad ? _now.What == 1 ? R.Next(4) == 0 : R.Next(3) == 0 : _now.What == 1 || R.Next(10) == 0;
                if (cry) _botCry[seat] = T + F(0.3f, 0.75f);
            }
            if (bad && T >= _botLie[seat]) { _botLie[seat] = T + F(9f, 16f); if (_now == null || _now.What != 1) _botCry[seat] = T; }
            foreach (LiveBarkV b in Barks)
                if (b.text == Now && b.seat != seat && b.serial > _botHeard[seat])
                {
                    _botHeard[seat] = b.serial; int trust = bad ? 45 : _lies[b.seat] == 0 ? 94 : _lies[b.seat] == 1 ? 60 : 30;
                    if (R.Next(100) < trust) _botPress[seat] = T + F(0.25f, 0.8f);
                }
            if (T >= _botCry[seat]) { _botCry[seat] = 1e9f; _botPress[seat] = T + 0.12f; hand.act = SayNow; return hand; }
            if (T >= _botPress[seat]) { _botPress[seat] = 1e9f; hand.act = Press; }
            return hand;
        }
    }
}
