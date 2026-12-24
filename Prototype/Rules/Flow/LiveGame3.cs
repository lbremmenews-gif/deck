using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 3 : la Radio des Nombres, le Direct du Pape Reptilien. Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== LA RADIO DES NOMBRES

    [Serializable]
    public sealed class RadioV
    {
        public float needle = 0.5f;              // mon aiguille : 0 tout à gauche du cadran, 1 tout à droite
        public float tune;                       // 0 à 1 : la voix est proche (1 : on l'entend clairement)
        public float hear;                       // 0 à 1 : où en est le chiffre que j'écoute
        public int saying;                       // le chiffre que dit la voix en ce moment, quand je l'entends (0 : rien)
        public List<int> pos = new List<int>();  // ce que j'ai noté : la place dans le code (0 : la première)…
        public List<int> digits = new List<int>();   // … et le chiffre (1 à 9)
        public bool done;                        // j'ai tout noté : ma radio n'a plus rien à me dire
        public string code = "";                 // le code entier, au possédé seulement
        public int length;                       // combien de chiffres dans le code
        public string typed = "";                // ce qui est déjà tapé
        public string keys = "";                 // les neuf touches : « 0 » libre, « 1 » un doigt y attend, « 2 » c'est le mien
        public int strikes;                      // les alarmes
        public float jam;                        // 0 à 1 : après une alarme, le clavier est bloqué
        public int stamp, stampKey; public bool stampOk;   // monte à chaque touche enfoncée à deux
    }

    /// La Radio des Nombres. Une voix d'enfant récite un code ; chacun n'en capte que deux chiffres, sur une station qui se promène et qu'il cherche en
    /// tournant son aiguille (clic tenu sur le cadran). Le code se tape dans l'ordre sur un clavier commun, et une touche ne s'enfonce que si deux
    /// joueurs y mettent un doigt : seul, le possédé ne peut rien casser, il lui faut convaincre. Personne ne voit à qui est le premier doigt.
    /// Gestes : 0 à 8, appuyer sur la touche 1 à 9 ; 9 à 17, crier ce chiffre.
    public sealed class LiveRadio : LiveGame
    {
        public static float Seconds = 60f, NeedleSpeed = 0.62f, Near = 0.11f, Window = 0.026f, HearTime = 1.5f, FingerTime = 5f, JamTime = 2.5f, Gap = 0.35f;
        public const float DialX0 = 170f, DialX1 = 1070f, DialY0 = 390f, DialY1 = 660f;
        public const int Each = 2, MaxStrikes = 3, Keys = 9, Shout = 9;
        public static readonly string[] Words = { "", "UN", "DEUX", "TROIS", "QUATRE", "CINQ", "SIX", "SEPT", "HUIT", "NEUF" };

        public override float Length => Seconds;
        private int[] _code = new int[0];
        private int[][] _mine = new int[0][];          // les places du code que chacun entend, dans l'ordre où il les entend
        private float[] _needle = new float[0], _hear = new float[0], _base = new float[0], _phase = new float[0];
        private int[] _heard = new int[0];
        private readonly int[] _finger = new int[Keys + 1]; private readonly float[] _fingerAt = new float[Keys + 1];   // un siège par touche (-1 : personne)
        private string _typed = "";
        private int _strikes, _stamp, _stampKey; private bool _stampOk;
        private float _jamUntil = -99f, _gapUntil = -99f, _slotAt;
        private float[] _botFind = new float[0], _botAt = new float[0], _botSaid = new float[0]; private int[] _botPlan = new int[0], _botSlot = new int[0];

        protected override void Setup()
        {
            int len = N * Each;
            _code = Enumerable.Range(0, len).Select(_ => 1 + R.Next(Keys)).ToArray();
            // chacun entend d'abord un chiffre de la première moitié du code, puis un de la seconde : on peut commencer à taper tout de suite
            List<int> a = Enumerable.Range(0, N).ToList(), b = Enumerable.Range(N, N).ToList(); R.Shuffle(a); R.Shuffle(b);
            _mine = Enumerable.Range(0, N).Select(p => new[] { a[p], b[p] }).ToArray();
            _needle = Enumerable.Repeat(0.5f, N).ToArray(); _hear = new float[N]; _heard = new int[N]; _base = new float[N]; _phase = new float[N];
            for (int k = 0; k <= Keys; k++) _finger[k] = -1;
            _botFind = new float[N]; _botAt = new float[N]; _botSaid = Enumerable.Repeat(-10f, N).ToArray(); _botPlan = new int[N]; _botSlot = Enumerable.Repeat(-1, N).ToArray();
            for (int p = 0; p < N; p++) Move(p);
        }

        /// La station saute ailleurs, assez loin de l'aiguille pour qu'il faille la chercher.
        private void Move(int p)
        {
            for (int k = 0; k < 40; k++) { _base[p] = F(0.1f, 0.9f); if (Math.Abs(_base[p] - _needle[p]) > 0.24f) break; }
            _phase[p] = F(0f, 6.28f); _hear[p] = 0f; _botFind[p] = Math.Max(0f, T) + F(2f, 5.5f);
        }

        public float Station(int p) => _base[p] + 0.035f * (float)Math.Sin(0.8f * T + _phase[p]);
        public int CodeAt(int i) => _code[i];
        public int CodeLength => _code.Length;
        public string Typed => _typed;
        public int[] Mine(int p) => _mine[p];

        protected override void Act(int seat, LiveInput i)
        {
            if (i.act >= Shout && i.act < Shout + Keys) { Bark(seat, Words[i.act - Shout + 1] + " !"); return; }
            if (i.act >= Keys || T < _jamUntil || T < _gapUntil) return;
            int key = i.act + 1;
            if (N == 1 || _finger[key] >= 0 && _finger[key] != seat) { Press(key); return; }
            for (int k = 1; k <= Keys; k++) if (_finger[k] == seat) _finger[k] = -1;   // un seul doigt par joueur
            _finger[key] = seat; _fingerAt[key] = T;
        }

        private void Press(int key)
        {
            for (int k = 1; k <= Keys; k++) _finger[k] = -1;
            _stamp++; _stampKey = key; _stampOk = key == _code[_typed.Length];
            if (_stampOk) { _typed += (char)('0' + key); _gapUntil = T + Gap; _slotAt = T; if (_typed.Length >= _code.Length) Finish(); return; }
            _strikes++; _jamUntil = T + JamTime; _slotAt = _jamUntil;
            if (_strikes >= MaxStrikes) Finish();
        }

        protected override void Tick(float dt)
        {
            for (int k = 1; k <= Keys; k++) if (_finger[k] >= 0 && T - _fingerAt[k] > FingerTime) _finger[k] = -1;
            for (int p = 0; p < N; p++)
            {
                LiveInput h = In[p];
                if (h.held && h.x <= DialX1 + 60f && h.y >= DialY0 && h.y <= DialY1) { float to = Clamp((h.x - DialX0) / (DialX1 - DialX0), 0f, 1f); _needle[p] += Clamp(to - _needle[p], -NeedleSpeed * dt, NeedleSpeed * dt); }
                if (_heard[p] >= Each) continue;
                if (Math.Abs(_needle[p] - Station(p)) < Window) _hear[p] += dt / HearTime; else _hear[p] = Math.Max(0f, _hear[p] - dt / 4f);
                if (_hear[p] >= 1f) { _heard[p]++; Move(p); }
            }
        }

        public override LiveResult Result => new LiveResult { Level = _typed.Length >= _code.Length ? 2 : _typed.Length * 5 >= _code.Length * 3 ? 1 : 0, N = _typed.Length, M = _strikes };

        protected override void Fill(LiveV v, int seat)
        {
            RadioV r = v.radio; float far = Math.Abs(_needle[seat] - Station(seat));
            r.needle = _needle[seat]; r.done = _heard[seat] >= Each; r.hear = _hear[seat]; r.length = _code.Length; r.typed = _typed; r.strikes = _strikes;
            r.tune = r.done ? 0f : Clamp(1f - (far - Window) / (Near - Window), 0f, 1f); r.saying = !r.done && far < Window * 1.6f ? _code[_mine[seat][_heard[seat]]] : 0;
            for (int k = 0; k < _heard[seat]; k++) { r.pos.Add(_mine[seat][k]); r.digits.Add(_code[_mine[seat][k]]); }
            if (seat == Possessed) r.code = string.Concat(_code.Select(c => (char)('0' + c)));
            for (int k = 1; k <= Keys; k++) r.keys += _finger[k] < 0 ? '0' : _finger[k] == seat ? '2' : '1';
            r.jam = Clamp((_jamUntil - T) / JamTime, 0f, 1f); r.stamp = _stamp; r.stampKey = _stampKey; r.stampOk = _stampOk;
        }

        /// Un robot loyal balaie, trouve, écoute ; quand vient sa place, il crie son chiffre et y met le doigt. Il suit le doigt d'un autre si quelqu'un
        /// a crié ce chiffre, rarement sinon. Le possédé, une fois sur trois, crie et propose un faux chiffre ; le reste du temps, il se fait oublier.
        protected override LiveInput BotHand(int seat, float dt)
        {
            int slot = _typed.Length; bool bad = seat == Possessed, closed = T < _jamUntil || T < _gapUntil;
            if (_botSlot[seat] != slot * 4 + _strikes) { _botSlot[seat] = slot * 4 + _strikes; _botAt[seat] = Math.Max(T, _slotAt) + F(0.5f, 1.5f); _botPlan[seat] = bad ? (R.Next(20) < 7 ? 2 : 0) : R.Next(10) < 8 ? 1 : 0; }
            LiveInput Key(int d, bool shout) => new LiveInput(1555f, 480f, false, shout ? Shout + d - 1 : d - 1);
            int know = -1; for (int k = 0; k < _heard[seat]; k++) if (_mine[seat][k] == slot) know = _code[slot];
            if (!closed && T >= _botAt[seat])
            {
                int say = bad && _botPlan[seat] == 2 ? 1 + (_code[slot] + slot) % Keys : know; if (say == _code[slot] && bad && _botPlan[seat] == 2) say = 1 + say % Keys;
                if (say > 0)
                {
                    if (_finger[say] != seat)
                    {
                        if (T - _botSaid[seat] > 3f) { _botSaid[seat] = T; _botAt[seat] = T + 0.35f; return Key(say, true); }
                        _botAt[seat] = T + 0.6f; return Key(say, false);
                    }
                }
                else if (!bad || _botPlan[seat] == 0)
                {
                    // il ne connaît pas ce chiffre : il suit un doigt, si quelqu'un l'a crié
                    for (int k = 1; k <= Keys; k++)
                    {
                        if (_finger[k] < 0 || _finger[k] == seat || T - _fingerAt[k] < 0.45f) continue;
                        bool said = Barks.Any(b => b.text == Words[k] + " !" && b.seat != seat);
                        if (said ? _botPlan[seat] == 1 || T - _fingerAt[k] > 2.2f : T - _fingerAt[k] > 3.4f && R.Next(3) == 0) { if (bad && R.Next(3) > 0) { _botAt[seat] = T + 3f; break; } _botAt[seat] = T + 0.8f; return Key(k, false); }
                    }
                }
            }
            if (_heard[seat] >= Each) return new LiveInput(1555f, 760f);
            float find = _botFind[seat], at = T < find ? 0.5f + 0.46f * (float)Math.Sin((T - find) * 1.15f + _phase[seat]) : Station(seat) + 0.012f * (float)Math.Sin(T * 3f + seat);
            return new LiveInput(DialX0 + at * (DialX1 - DialX0), (DialY0 + DialY1) / 2f, true);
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
