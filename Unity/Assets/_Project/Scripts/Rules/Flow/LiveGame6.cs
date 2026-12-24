using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 6 (demande de Loïc du 24 décembre 2026, 13 h 20 : « une référence à Stargate, SG1 ») : La Porte des Étables.
    // Le moteur commun est dans LiveGame.cs, les signes dans LiveSigns.cs.

    // =================================================================================================== LA PORTE DES ÉTABLES

    [Serializable]
    public sealed class EtablesV
    {
        public int teller = -1;                                // qui a la tablette
        public int sign = -1;                                  // le signe à trouver : chez celui qui a la tablette et chez le possédé, -1 ailleurs
        public List<int> ring = new List<int>();               // les douze signes de l'anneau, dans le sens de la montre
        public float angle, speed;                             // l'anneau, en degrés dans le sens de la montre, et sa vitesse par seconde
        public List<int> hands = new List<int>();              // pour chaque siège, la case qu'il pousse (-1 : aucune)
        public float jaw;                                      // 0 à 1 : la mâchoire du haut se ferme
        public int good, need;
        public List<int> address = new List<int>();            // les signes déjà engagés, dans l'ordre
        public int turn;                                       // monte à chaque fois que la tablette change de main
        public float turnLeft;                                 // 1 à 0 : le temps de cette tablette
        public int stamp, stampKind, stampSign = -1, stampTrue = -1;   // la dernière tablette : 1 juste, 0 faux, 2 trop tard ; le signe engagé, et le vrai
        public float rest;                                     // 1 à 0 : on souffle avant la tablette suivante
        public int cross = -1; public float crossU;            // « NON ! » : la case barrée par celui qui a la tablette, et depuis quand (0 à 1)
        public List<int> ink = new List<int>();                // le dessin dans l'eau, trois nombres par point : x (négatif : un trait commence), y, âge en dixièmes de seconde
    }

    /// La Porte des Étables. Un grand anneau de pierre porte douze signes, trois par famille, et ceux d'une famille se ressemblent. Chacun son tour, un
    /// joueur a la tablette : lui seul voit le signe à trouver. Il le décrit à voix haute, ou le dessine du doigt dans l'eau au milieu de l'anneau, et l'eau
    /// oublie vite. Les autres poussent l'anneau, clic tenu sur le signe qu'ils croient reconnaître : il va vers le haut, d'autant plus vite qu'ils sont
    /// d'accord. Assez longtemps en haut, il est engagé. Six bons signes, et la porte s'ouvre. Un signe faux coûte du temps, et on voit alors le vrai.
    /// Gestes : 0 à 11, pousser cette case tant que le clic est tenu ; Shout, « RÉPÈTE ! » ; Shout + 1 + la case, pour qui a la tablette : « NON ! », pas celle-là.
    public sealed class LiveEtables : LiveGame
    {
        public const int Slots = 12, Shout = 20;
        public const float Cx = 960f, Cy = 532f, Water = 252f, Drawing = 340f, Step30 = 360f / Slots;
        public static float Seconds = 59f, TurnTime = 11f, Push = 44f, Heavy = 0.22f, JawTime = 1f, RestGood = 0.9f, RestBad = 2.1f, CrossTime = 1.8f, InkLife = 3.6f, PenSpeed = 900f;
        public const string No = "NON !", Again = "RÉPÈTE !";

        private struct Drop { public float X, Y, At; public bool Start; }
        public override float Length => Seconds;
        private int[] _ring = new int[0], _next = new int[0], _order = new int[0], _hand = new int[0];
        private readonly List<int> _address = new List<int>();
        private readonly List<Drop> _ink = new List<Drop>();
        private float _angle, _speed, _jaw, _turnAt, _restAt = -100f, _restFor = 0.4f, _crossAt = -100f;
        private int _turn = -1, _sign = -1, _cross = -1, _misses, _stamp, _stampKind, _stampSign = -1, _stampTrue = -1;
        private bool _on, _pen;

        public int Need => N >= 4 ? 6 : 4;
        public int NeedHalf => (Need + 2) / 2;
        public int Good => _address.Count;
        public int Misses => _misses;
        /// Pour les essais : qui a la tablette (-1 : personne en ce moment), le signe à trouver, sa case, et celle qui est en haut.
        public int Teller => _on ? _order[_turn % N] : -1;
        public int Sign => _on ? _sign : -1;
        public int SignSlot => _on ? Array.IndexOf(_ring, _sign) : -1;
        public int Top => (((int)Math.Round(-_angle / Step30)) % Slots + Slots) % Slots;
        public static int Family(int sign) => sign / LiveSigns.PerFamily;

        private static float Wrap(float a) { a %= 360f; return a > 180f ? a - 360f : a <= -180f ? a + 360f : a; }
        /// De combien l'anneau doit tourner, par le plus court, pour amener cette case en haut.
        private float Gap(int slot) => Wrap(-Step30 * slot - _angle);

        protected override void Setup()
        {
            // quatre familles, trois signes de chacune ; jamais deux voisins de la même famille
            List<int> fam = Enumerable.Range(0, LiveSigns.Count / LiveSigns.PerFamily).ToList(), ring = new List<int>(); R.Shuffle(fam);
            foreach (int f in fam.Take(Slots / 3)) { List<int> four = Enumerable.Range(0, LiveSigns.PerFamily).ToList(); R.Shuffle(four); ring.AddRange(four.Take(3).Select(k => f * LiveSigns.PerFamily + k)); }
            for (int k = 0; k < 60; k++) { R.Shuffle(ring); if (Enumerable.Range(0, Slots).All(i => Family(ring[i]) != Family(ring[(i + 1) % Slots]))) break; }
            _ring = ring.ToArray(); List<int> next = ring.ToList(); R.Shuffle(next); _next = next.ToArray();
            List<int> o = Enumerable.Range(0, N).ToList(); R.Shuffle(o); _order = o.ToArray();
            _hand = Enumerable.Repeat(-1, N).ToArray(); _angle = Wrap(Step30 * R.Next(Slots) + 11f);
            _botTurn = Enumerable.Repeat(-1, N).ToArray(); _botSlot = Enumerable.Repeat(-1, N).ToArray(); _botNot = Enumerable.Repeat(-1, N).ToArray(); _botPlan = new int[N]; _botAt = new float[N]; _botHeard = new int[N]; _botAlone = new float[N];
        }

        private bool Free(int slot) => !_address.Contains(_ring[slot]);

        private void Open()
        {
            _turn++; _on = true; _turnAt = T; _cross = -1; _ink.Clear(); _pen = false; _jaw = 0f;
            for (int k = 0; k < Slots; k++) { _sign = _next[(_turn + k) % Slots]; if (!_address.Contains(_sign)) break; }
        }

        private void Close(int kind, int chosen)
        {
            _stamp++; _stampKind = kind; _stampSign = chosen; _stampTrue = _sign; if (kind == 1) _address.Add(_sign); else _misses++;
            _on = false; _restAt = T; _restFor = kind == 1 ? RestGood : RestBad; _ink.Clear(); _jaw = 0f; for (int s = 0; s < N; s++) _hand[s] = -1;
            if (Good >= Need) Finish();
        }

        protected override void Act(int seat, LiveInput i)
        {
            if (!_on) return;
            if (seat != Teller) { if (i.act < Slots) { if (Free(i.act)) _hand[seat] = i.act; } else if (i.act == Shout) Bark(seat, Again); return; }   // un signe déjà engagé ne se pousse plus
            int no = i.act - Shout - 1; if (no >= 0 && no < Slots && Bark(seat, No)) { _cross = no; _crossAt = T; }
        }

        protected override void Tick(float dt)
        {
            if (!_on) { if (T >= _restAt + _restFor) Open(); }
            else if (T - _turnAt >= TurnTime) Close(2, -1);
            // chaque main tire son signe vers le haut, par le plus court ; l'anneau est lourd
            var on = new int[Slots]; float pull = 0f;
            for (int s = 0; s < N; s++) { if (!In[s].held) _hand[s] = -1; if (_hand[s] < 0) continue; on[_hand[s]]++; pull += Clamp(Gap(_hand[s]) / 16f, -1f, 1f); }
            _speed += (pull * Push - _speed) * Math.Min(1f, dt / Heavy); _angle = Wrap(_angle + _speed * dt);
            if (!_on) return;
            Draw();
            int top = Top; bool most = on[top] > 0 && Enumerable.Range(0, Slots).All(k => k == top || on[k] < on[top]);
            _jaw = most && Math.Abs(Gap(top)) < 12f && Math.Abs(_speed) < 26f ? _jaw + dt / JawTime * (0.4f + 0.6f * on[top]) : Math.Max(0f, _jaw - 3f * dt);
            if (_jaw >= 1f) { _angle = Wrap(-Step30 * top); _speed = 0f; Close(_ring[top] == _sign ? 1 : 0, _ring[top]); }
        }

        /// Le doigt de celui qui a la tablette, dans l'eau : elle garde le trait trois secondes et demie.
        private void Draw()
        {
            _ink.RemoveAll(d => T - d.At > InkLife); LiveInput i = In[Teller];
            if (!i.held || Len(i.x - Cx, i.y - Cy) > Water) { _pen = false; return; }
            if (_pen && _ink.Count > 0) { Drop last = _ink[_ink.Count - 1]; if (Len(i.x - last.X, i.y - last.Y) < 11f) return; }
            if (_ink.Count < 150) _ink.Add(new Drop { X = i.x, Y = i.y, At = T, Start = !_pen });
            _pen = true;
        }

        /// N : les signes engagés. M : les tablettes ratées.
        public override LiveResult Result => new LiveResult { Level = Good >= Need ? 2 : Good >= NeedHalf ? 1 : 0, N = Good, M = _misses };

        protected override void Fill(LiveV v, int seat)
        {
            EtablesV e = v.etables; e.teller = Teller; e.sign = seat == Teller || seat == Possessed ? Sign : -1; e.ring.AddRange(_ring); e.angle = _angle; e.speed = _speed; e.hands.AddRange(_hand); e.jaw = Clamp(_jaw, 0f, 1f);
            e.good = Good; e.need = Need; e.address.AddRange(_address); e.turn = _turn; e.turnLeft = _on ? Clamp(1f - (T - _turnAt) / TurnTime, 0f, 1f) : 0f;
            e.stamp = _stamp; e.stampKind = _stampKind; e.stampSign = _stampSign; e.stampTrue = _stampTrue; e.rest = _on ? 0f : Clamp(1f - (T - _restAt) / _restFor, 0f, 1f);
            if (T - _crossAt < CrossTime) { e.cross = _cross; e.crossU = Clamp((T - _crossAt) / CrossTime, 0f, 1f); }
            foreach (Drop d in _ink) { int x = (int)Math.Round(d.X); e.ink.Add(d.Start ? -x : x); e.ink.Add((int)Math.Round(d.Y)); e.ink.Add((int)((T - d.At) * 10f)); }
        }

        // ------------------------------------------------------------------ lire un dessin

        private const int Marks = 48;
        private static readonly Dictionary<int, float[]> Shapes = new Dictionary<int, float[]>();

        /// Des points régulièrement espacés le long des traits, ramenés dans un carré : deux dessins de tailles différentes se comparent.
        private static float[] Sample(List<float[]> strokes)
        {
            float all = 0f; foreach (float[] s in strokes) { all += 3f; for (int i = 2; i < s.Length; i += 2) all += Len(s[i] - s[i - 2], s[i + 1] - s[i - 1]); }
            var o = new float[Marks * 2]; int n = 0; float step = all / Marks, due = step * 0.5f, at = 0f;
            foreach (float[] s in strokes)
            {
                while (n < Marks && due <= at + 3f) { o[2 * n] = s[0]; o[2 * n + 1] = s[1]; n++; due += step; }
                at += 3f;
                for (int i = 2; i < s.Length; i += 2)
                {
                    float d = Len(s[i] - s[i - 2], s[i + 1] - s[i - 1]);
                    while (n < Marks && due <= at + d) { float u = d <= 0f ? 0f : (due - at) / d; o[2 * n] = s[i - 2] + (s[i] - s[i - 2]) * u; o[2 * n + 1] = s[i - 1] + (s[i + 1] - s[i - 1]) * u; n++; due += step; }
                    at += d;
                }
            }
            for (; n < Marks; n++) { float[] s = strokes[strokes.Count - 1]; o[2 * n] = s[s.Length - 2]; o[2 * n + 1] = s[s.Length - 1]; }
            float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; for (int i = 0; i < Marks; i++) { x0 = Math.Min(x0, o[2 * i]); x1 = Math.Max(x1, o[2 * i]); y0 = Math.Min(y0, o[2 * i + 1]); y1 = Math.Max(y1, o[2 * i + 1]); }
            float k = 1f / Math.Max(1f, Math.Max(x1 - x0, y1 - y0)); for (int i = 0; i < Marks; i++) { o[2 * i] = (o[2 * i] - (x0 + x1) * 0.5f) * k; o[2 * i + 1] = (o[2 * i + 1] - (y0 + y1) * 0.5f) * k; }
            return o;
        }

        private static float Apart(float[] a, float[] b)
        {
            float all = 0f;
            for (int i = 0; i < Marks; i++) { float best = 1e9f; for (int j = 0; j < Marks; j++) { float dx = a[2 * i] - b[2 * j], dy = a[2 * i + 1] - b[2 * j + 1], d = dx * dx + dy * dy; if (d < best) best = d; } all += (float)Math.Sqrt(best); }
            return all / Marks;
        }

        /// Les cases encore libres, de celle qui ressemble le plus à ce dessin à celle qui lui ressemble le moins.
        public List<int> Read(List<float[]> strokes)
        {
            float[] me = Sample(strokes);
            float Far(int slot) { int s = _ring[slot]; if (!Shapes.TryGetValue(s, out float[] it)) Shapes[s] = it = Sample(LiveSigns.Strokes(s)); return 0.55f * Apart(me, it) + 0.45f * Apart(it, me); }
            return Enumerable.Range(0, Slots).Where(Free).OrderBy(Far).ToList();
        }

        private List<float[]> InkStrokes()
        {
            var o = new List<float[]>(); var one = new List<float>();
            foreach (Drop d in _ink) { if (d.Start && one.Count > 0) { o.Add(one.ToArray()); one.Clear(); } one.Add(d.X); one.Add(d.Y); }
            if (one.Count > 0) o.Add(one.ToArray());
            return o;
        }

        // ------------------------------------------------------------------ les robots

        private int[] _botTurn = new int[0], _botSlot = new int[0], _botNot = new int[0], _botPlan = new int[0], _botHeard = new int[0];
        private float[] _botAt = new float[0], _botAlone = new float[0];
        private readonly List<float[]> _path = new List<float[]>();   // ce que le robot dessine : x, y, plume posée (1) ou levée (0)
        private int _pathAt; private float _pathEnd;

        /// Un robot dessine le signe de la tablette (le possédé, une fois sur deux, celui d'à côté), et crie « NON ! » quand l'anneau amène autre chose. Les
        /// autres lisent vraiment le dessin, y compris celui d'un joueur ; sans dessin, ils finissent par essayer un signe de la bonne famille.
        protected override LiveInput BotHand(int seat, float dt)
        {
            var hand = new LiveInput(In[seat].x, In[seat].y); if (!_on) return hand;
            bool fresh = _botTurn[seat] != _turn, bad = seat == Possessed;
            if (fresh) { _botTurn[seat] = _turn; _botSlot[seat] = _botNot[seat] = -1; _botAt[seat] = 1e9f; _botAlone[seat] = 0f; _botHeard[seat] = Barks.Count == 0 ? _botHeard[seat] : Barks.Max(b => b.serial); _botPlan[seat] = bad ? R.Next(100) < 82 ? 1 : R.Next(100) < 60 ? 2 : 0 : 0; }
            LiveBarkV heard = Barks.LastOrDefault(b => b.seat != seat && b.serial > _botHeard[seat]); if (heard != null) _botHeard[seat] = heard.serial;
            return seat == Teller ? BotTells(seat, hand, dt, fresh, heard) : BotSeeks(seat, hand, heard);
        }

        /// Un signe qui lui ressemble, encore libre ; s'il n'y en a plus, n'importe quel autre.
        private int Alike(int sign) { List<int> o = _ring.Where(s => s != sign && !_address.Contains(s)).ToList(), f = o.Where(s => Family(s) == Family(sign)).ToList(); if (f.Count > 0) o = f; return o.Count == 0 ? sign : o[R.Next(o.Count)]; }

        private LiveInput BotTells(int seat, LiveInput hand, float dt, bool fresh, LiveBarkV heard)
        {
            if (fresh)
            {
                // un dessin de travers, comme à la souris : la taille, la pente et la place changent un peu à chaque fois
                _path.Clear(); _pathAt = 0; _pathEnd = T + F(0.6f, 1.2f) + (_botPlan[seat] == 2 ? 2.6f : 0f); _botAlone[seat] = 0f;
                float k = Drawing / 100f * F(0.82f, 1f), a = F(-0.1f, 0.1f), ox = F(-18f, 18f), oy = F(-18f, 18f), c = (float)Math.Cos(a), q = (float)Math.Sin(a);
                foreach (float[] s in LiveSigns.Strokes(_botPlan[seat] == 1 ? Alike(_sign) : _sign))
                    for (int i = 0; i < s.Length; i += 2) { float x = (s[i] - 50f) * k * F(0.96f, 1.04f), y = (s[i + 1] - 50f) * k * F(0.96f, 1.04f); _path.Add(new[] { Cx + ox + x * c - y * q, Cy + oy + x * q + y * c, i == 0 ? 0f : 1f }); }
            }
            // une main pousse autre chose que son signe : « NON ! » (le possédé le crie aussi quand c'est le bon)
            int push = Enumerable.Range(0, N).Where(s => _hand[s] >= 0 && _hand[s] != _botNot[seat] && _ring[_hand[s]] != _sign == (seat != Possessed)).Select(s => _hand[s]).DefaultIfEmpty(-1).First();
            _botAlone[seat] = push >= 0 ? _botAlone[seat] + dt : 0f;
            if (_botAlone[seat] > 0.7f) { _botNot[seat] = push; _botAlone[seat] = 0f; if (R.Next(100) < (seat == Possessed ? 35 : 80)) { hand.act = Shout + 1 + _botNot[seat]; return hand; } }
            if (_pathAt >= _path.Count) { if (T - _pathEnd > 2.4f || (heard != null && heard.text == Again)) { _pathAt = 0; _pathEnd = T; } return hand; }
            if (T < _pathEnd && _pathAt == 0) return hand;
            // le doigt avance le long du trait ; plume levée, il va plus vite
            float[] to = _path[_pathAt]; float left = PenSpeed * dt * (to[2] > 0f ? 1f : 2.4f), d = Len(to[0] - hand.x, to[1] - hand.y);
            if (d <= left) { hand.x = to[0]; hand.y = to[1]; _pathAt++; _pathEnd = T; hand.held = to[2] > 0f || (_pathAt < _path.Count && _path[_pathAt][2] > 0f) || _pathAt >= 1; if (to[2] <= 0f) _pen = false; }
            else { hand.x += (to[0] - hand.x) * left / d; hand.y += (to[1] - hand.y) * left / d; hand.held = to[2] > 0f; }
            return hand;
        }

        private LiveInput BotSeeks(int seat, LiveInput hand, LiveBarkV heard)
        {
            bool bad = seat == Possessed; int plan = _botPlan[seat];
            if (plan == 2) return hand;
            if (_botAt[seat] > 1e8f && _ink.Count >= 4) _botAt[seat] = T + F(1.8f, 2.8f);
            bool blind = _ink.Count < 4; if (_botSlot[seat] < 0 && blind && T - _turnAt > 5.5f && _botAt[seat] > 1e8f) _botAt[seat] = T + F(0f, 1.2f);
            if (heard != null && heard.text == No && _botSlot[seat] >= 0 && _botSlot[seat] == _cross)
            {
                // le possédé qu'on montre du doigt lâche presque toujours : s'accrocher, ce serait avouer
                if (bad && plan == 1) { if (R.Next(100) < 75) { _botSlot[seat] = -1; _botPlan[seat] = 2; } return hand; }
                // un robot loyal le croit, sauf quand le dessin crie le contraire
                if (blind || Read(InkStrokes())[0] != _cross || R.Next(100) < 60) { _botNot[seat] = _botSlot[seat]; _botSlot[seat] = -1; _botAt[seat] = T + F(0.35f, 0.8f); }
            }
            // tout seul contre deux trop longtemps : il se range à leur avis, une fois sur deux
            int mine = _botSlot[seat], most = _hand.Where(k => k >= 0).GroupBy(k => k).OrderByDescending(g => g.Count()).Select(g => g.Key).DefaultIfEmpty(-1).First();
            _botAlone[seat] = mine >= 0 && most >= 0 && most != mine ? _botAlone[seat] + StepMax : 0f; if (_botAlone[seat] > 1.8f && !bad) { _botAlone[seat] = 0f; if (R.Next(2) == 0) { _botSlot[seat] = most; hand.act = most; } }
            if (T >= _botAt[seat])
            {
                _botAt[seat] = T + 1.1f; int pick = _botSlot[seat];
                if (bad && plan == 1) { int s = Alike(_sign); pick = Array.IndexOf(_ring, s); _botAt[seat] = 1e7f; }
                else if (!blind) { List<int> like = Read(InkStrokes()).Where(k => k != _botNot[seat]).ToList(); pick = _botSlot[seat] < 0 && R.Next(100) < 12 && like.Count > 1 ? like[1] : like[0]; }
                else if (pick < 0) { List<int> fam = Enumerable.Range(0, Slots).Where(k => k != _botNot[seat] && Free(k) && Family(_ring[k]) == Family(_sign)).ToList(); if (fam.Count > 0) pick = fam[R.Next(fam.Count)]; }
                if (pick != _botSlot[seat]) { _botSlot[seat] = pick; hand.act = pick; }
            }
            hand.held = _botSlot[seat] >= 0;
            return hand;
        }
    }
}
