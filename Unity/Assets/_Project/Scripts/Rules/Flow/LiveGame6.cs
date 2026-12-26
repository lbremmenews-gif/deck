using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 6 (demande de Loïc du 24 décembre 2026, 13 h 20 : « une référence à Stargate, SG1 ») : La Porte des Étables.
    // Refaite le 26 décembre 2026 (« il faut que les jeu soit amusant et facile à comprendre ») : l'un dessine, les autres cliquent, et l'anneau tourne tout seul.
    // Le moteur commun est dans LiveGame.cs, les signes dans LiveSigns.cs.

    // =================================================================================================== LA PORTE DES ÉTABLES

    [Serializable]
    public sealed class EtablesV
    {
        public int teller = -1;                                // qui a la tablette
        public int sign = -1;                                  // le signe à trouver : chez celui qui a la tablette et chez le possédé, -1 ailleurs ; après une erreur, chez tous
        public List<int> ring = new List<int>();               // les douze signes de l'anneau, dans le sens de la montre
        public float angle, speed;                             // l'anneau, en degrés dans le sens de la montre, et sa vitesse par seconde
        public List<int> hands = new List<int>();              // pour chaque siège, la case qu'il a cliquée (-1 : aucune)
        public int want = -1;                                  // la case la plus cliquée : l'anneau y va (-1 : aucune, ou égalité)
        public float jaw;                                      // 0 à 1 : la mâchoire du haut se ferme
        public int good, need;
        public List<int> address = new List<int>();            // les signes déjà engagés, dans l'ordre
        public int turn;                                       // monte à chaque fois que la tablette change de main
        public float turnLeft;                                 // 1 à 0 : le temps de cette tablette
        public int stamp, stampKind, stampSign = -1, stampTrue = -1;   // la dernière tablette : 1 juste, 0 faux, 2 trop tard ; le signe engagé, et le vrai
        public float rest;                                     // 1 à 0 : on souffle avant la tablette suivante
        public List<int> ink = new List<int>();                // le dessin dans l'eau, trois nombres par point : x (négatif : un trait commence), y, âge en dixièmes de seconde
    }

    /// La Porte des Étables. Un grand anneau de pierre porte douze signes, trois par famille, et ceux d'une famille se ressemblent. Chacun son tour, un joueur a la
    /// tablette : lui seul voit le signe, et il le dessine dans l'eau, au milieu de l'anneau. Les autres cliquent le même signe : l'anneau tourne tout seul vers le
    /// plus cliqué, puis la mâchoire se ferme dessus, d'autant plus vite qu'ils sont d'accord ; à égalité, plus rien ne bouge. Cinq bons signes, et la porte s'ouvre.
    /// Un signe faux coûte du temps, et toute la table voit alors la tablette, à côté du dessin.
    /// Gestes : pour qui a la tablette, clic tenu dans l'eau ; pour les autres, 0 à 11, cliquer cette case.
    public sealed class LiveEtables : LiveGame
    {
        public const int Slots = 12;
        public const float Cx = 960f, Cy = 532f, Water = 252f, Drawing = 340f, Step30 = 360f / Slots;
        public static float Seconds = 62f, TurnTime = 14f, Spin = 120f, Heavy = 0.16f, JawAll = 0.5f, JawMost = 1.1f, JawAlone = 2.6f, RestGood = 0.9f, RestBad = 2.6f, InkLife = 9f, InkGap = 13f, PenSpeed = 650f, Sure = 0.042f, Clear = 0.02f;

        private struct Drop { public float X, Y, At; public bool Start; }
        public override float Length => Seconds;
        private int[] _ring = new int[0], _next = new int[0], _order = new int[0], _hand = new int[0];
        private readonly List<int> _address = new List<int>();
        private readonly List<Drop> _ink = new List<Drop>();
        private int[] _bad = new int[0], _off = new int[0];   // pour chaque siège : ses tablettes ratées, et les fois où il cliquait un autre signe
        private float _angle, _speed, _jaw, _turnAt, _restAt = -100f, _restFor = 0.4f;
        private int _turn = -1, _sign = -1, _misses, _stamp, _stampKind, _stampSign = -1, _stampTrue = -1;
        private bool _on, _pen;

        public int Need => N >= 4 ? 5 : 4;
        public int NeedHalf => (Need + 2) / 2;
        public int Good => _address.Count;
        public int Misses => _misses;
        /// Pour les essais : qui a la tablette (-1 : personne en ce moment), le signe à trouver, sa case, et celle qui est en haut.
        public int Teller => _on ? _order[_turn % N] : -1;
        public int Sign => _on ? _sign : -1;
        public int SignSlot => _on ? Array.IndexOf(_ring, _sign) : -1;
        public int Top => (((int)Math.Round(-_angle / Step30)) % Slots + Slots) % Slots;
        public int BadOf(int seat) => _bad[seat];
        public int OffOf(int seat) => _off[seat];
        public static int Family(int sign) => sign / LiveSigns.PerFamily;
        /// La case la plus cliquée ; à égalité, aucune.
        public int Want { get { var on = new int[Slots]; foreach (int h in _hand) if (h >= 0) on[h]++; int most = on.Max(); return most > 0 && on.Count(k => k == most) == 1 ? Array.IndexOf(on, most) : -1; } }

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
            _hand = Enumerable.Repeat(-1, N).ToArray(); _bad = new int[N]; _off = new int[N]; _angle = Wrap(Step30 * R.Next(Slots) + 11f);
            _botTurn = Enumerable.Repeat(-1, N).ToArray(); _botSlot = Enumerable.Repeat(-1, N).ToArray(); _botPlan = new int[N]; _botAt = new float[N]; _botRead = new float[N]; _botSeen = new float[N]; _botAlone = new float[N];
        }

        private bool Free(int slot) => !_address.Contains(_ring[slot]);

        private void Open()
        {
            _turn++; _on = true; _turnAt = T; _ink.Clear(); _pen = false; _jaw = 0f; for (int s = 0; s < N; s++) _hand[s] = -1;
            for (int k = 0; k < Slots; k++) { _sign = _next[(_turn + k) % Slots]; if (!_address.Contains(_sign)) break; }
        }

        private void Close(int kind, int chosen)
        {
            _stamp++; _stampKind = kind; _stampSign = chosen; _stampTrue = _sign; if (kind == 1) _address.Add(_sign); else { _misses++; _bad[Teller]++; }
            for (int s = 0; s < N; s++) if (_hand[s] >= 0 && _ring[_hand[s]] != _sign) _off[s]++;
            _on = false; _restAt = T; _restFor = kind == 1 ? RestGood : RestBad; if (kind == 1) _ink.Clear(); _jaw = 0f;   // après une erreur, le dessin reste : on le compare au vrai signe
            if (Good >= Need) Finish();
        }

        protected override void Act(int seat, LiveInput i) { if (_on && seat != Teller && i.act < Slots && Free(i.act)) _hand[seat] = i.act; }   // un signe déjà engagé ne se clique plus

        protected override void Tick(float dt)
        {
            if (!_on) { if (T >= _restAt + _restFor) Open(); }
            else if (T - _turnAt >= TurnTime) Close(2, -1);
            // l'anneau va tout seul, par le plus court, vers le signe le plus cliqué ; il est lourd
            int want = _on ? Want : -1; float aim = want < 0 ? 0f : Clamp(Gap(want) / 14f, -1f, 1f) * Spin;
            _speed += (aim - _speed) * Math.Min(1f, dt / Heavy); _angle = Wrap(_angle + _speed * dt);
            if (!_on) return;
            Draw(); int on = want < 0 ? 0 : _hand.Count(h => h == want);
            _jaw = want >= 0 && Math.Abs(Gap(want)) < 5f ? _jaw + dt / (on >= N - 1 ? JawAll : on > 1 ? JawMost : JawAlone) : Math.Max(0f, _jaw - 3f * dt);
            if (_jaw >= 1f) { _angle = Wrap(-Step30 * want); _speed = 0f; Close(_ring[want] == _sign ? 1 : 0, _ring[want]); }
        }

        /// Le doigt de celui qui a la tablette, dans l'eau : elle garde le trait neuf secondes, et pas plus de cent cinquante points.
        private void Draw()
        {
            _ink.RemoveAll(d => T - d.At > InkLife); LiveInput i = In[Teller];
            if (!i.held || Len(i.x - Cx, i.y - Cy) > Water) { _pen = false; return; }
            if (_pen && _ink.Count > 0) { Drop last = _ink[_ink.Count - 1]; if (Len(i.x - last.X, i.y - last.Y) < InkGap) return; }
            if (_ink.Count >= 150) { bool head = _ink[0].Start; _ink.RemoveAt(0); if (head && !_ink[0].Start) { Drop d = _ink[0]; d.Start = true; _ink[0] = d; } }
            _ink.Add(new Drop { X = i.x, Y = i.y, At = T, Start = !_pen });
            _pen = true;
        }

        /// N : les signes engagés. M, deux bits par siège : ses tablettes ratées ; puis trois bits par siège : les fois où il cliquait un autre signe.
        public override LiveResult Result => new LiveResult { Level = Good >= Need ? 2 : Good >= NeedHalf ? 1 : 0, N = Good, M = Enumerable.Range(0, N).Sum(s => Math.Min(3, _bad[s]) << (2 * s) | Math.Min(7, _off[s]) << (8 + 3 * s)) };

        protected override void Fill(LiveV v, int seat)
        {
            EtablesV e = v.etables; e.teller = Teller; e.sign = !_on && _stamp > 0 && _stampKind != 1 ? _stampTrue : seat == Teller || seat == Possessed ? Sign : -1; e.ring.AddRange(_ring); e.angle = _angle; e.speed = _speed; e.hands.AddRange(_hand); e.want = _on ? Want : -1; e.jaw = Clamp(_jaw, 0f, 1f);
            e.good = Good; e.need = Need; e.address.AddRange(_address); e.turn = _turn; e.turnLeft = _on ? Clamp(1f - (T - _turnAt) / TurnTime, 0f, 1f) : 0f;
            e.stamp = _stamp; e.stampKind = _stampKind; e.stampSign = _stampSign; e.stampTrue = _stampTrue; e.rest = _on ? 0f : Clamp(1f - (T - _restAt) / _restFor, 0f, 1f);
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

        /// Les cases encore libres, de celle qui ressemble le plus à ce dessin à celle qui lui ressemble le moins ; miss : de combien il s'écarte de la première,
        /// clear : de combien la première l'emporte sur la suivante.
        public List<int> Read(List<float[]> strokes, out float miss, out float clear)
        {
            float[] me = Sample(strokes);
            float Far(int slot) { int s = _ring[slot]; if (!Shapes.TryGetValue(s, out float[] it)) Shapes[s] = it = Sample(LiveSigns.Strokes(s)); return 0.55f * Apart(me, it) + 0.45f * Apart(it, me); }
            List<int> all = Enumerable.Range(0, Slots).Where(Free).OrderBy(Far).ToList(); miss = Far(all[0]); clear = all.Count > 1 ? Far(all[1]) - miss : 1f; return all;
        }

        private List<float[]> InkStrokes()
        {
            var o = new List<float[]>(); var one = new List<float>();
            foreach (Drop d in _ink) { if (d.Start && one.Count > 0) { o.Add(one.ToArray()); one.Clear(); } one.Add(d.X); one.Add(d.Y); }
            if (one.Count > 0) o.Add(one.ToArray());
            return o;
        }

        // ------------------------------------------------------------------ les robots

        private int[] _botTurn = new int[0], _botSlot = new int[0], _botPlan = new int[0];
        private float[] _botAt = new float[0], _botRead = new float[0], _botSeen = new float[0], _botAlone = new float[0];
        private readonly List<float[]> _path = new List<float[]>();   // ce que le robot dessine : x, y, plume posée (1) ou levée (0)
        private int _pathAt; private float _pathEnd;

        /// Un robot dessine le signe de la tablette (le possédé, souvent, celui d'à côté). Les autres attendent que la plume se repose, puis lisent vraiment le
        /// dessin, y compris celui d'un joueur ; sans dessin, ils finissent par essayer un signe de la bonne famille.
        protected override LiveInput BotHand(int seat, float dt)
        {
            var hand = new LiveInput(In[seat].x, In[seat].y); if (!_on) return hand;
            bool fresh = _botTurn[seat] != _turn;
            if (fresh) { _botTurn[seat] = _turn; _botSlot[seat] = -1; _botAt[seat] = 1e9f; _botRead[seat] = _botSeen[seat] = -1f; _botAlone[seat] = 0f; _botPlan[seat] = seat == Possessed && R.Next(100) < 80 ? 1 : 0; }
            return seat == Teller ? BotTells(seat, hand, dt, fresh) : BotSeeks(seat, hand, dt);
        }

        /// Un signe qui lui ressemble, encore libre ; s'il n'y en a plus, n'importe quel autre.
        private int Alike(int sign) { List<int> o = _ring.Where(s => s != sign && !_address.Contains(s)).ToList(), f = o.Where(s => Family(s) == Family(sign)).ToList(); if (f.Count > 0) o = f; return o.Count == 0 ? sign : o[R.Next(o.Count)]; }

        private LiveInput BotTells(int seat, LiveInput hand, float dt, bool fresh)
        {
            if (fresh)
            {
                // un dessin de travers, comme à la souris : la taille, la pente et la place changent un peu à chaque fois
                _path.Clear(); _pathAt = 0; _pathEnd = T + F(0.6f, 1.2f);
                float k = Drawing / 100f * F(0.82f, 1f), a = F(-0.1f, 0.1f), ox = F(-18f, 18f), oy = F(-18f, 18f), c = (float)Math.Cos(a), q = (float)Math.Sin(a);
                foreach (float[] s in LiveSigns.Strokes(_botPlan[seat] == 1 ? Alike(_sign) : _sign))
                    for (int i = 0; i < s.Length; i += 2) { float x = (s[i] - 50f) * k * F(0.96f, 1.04f), y = (s[i + 1] - 50f) * k * F(0.96f, 1.04f); _path.Add(new[] { Cx + ox + x * c - y * q, Cy + oy + x * q + y * c, i == 0 ? 0f : 1f }); }
            }
            if (_pathAt >= _path.Count) { if (T - _pathEnd > 4f) { _pathAt = 0; _pathEnd = T; } return hand; }   // l'eau oublie : il recommence
            if (T < _pathEnd && _pathAt == 0) return hand;
            // le doigt avance le long du trait ; plume levée, il va plus vite
            float[] to = _path[_pathAt]; float left = PenSpeed * dt * (to[2] > 0f ? 1f : 2.4f), d = Len(to[0] - hand.x, to[1] - hand.y);
            if (d <= left) { hand.x = to[0]; hand.y = to[1]; _pathAt++; _pathEnd = T; hand.held = to[2] > 0f || (_pathAt < _path.Count && _path[_pathAt][2] > 0f) || _pathAt >= 1; if (to[2] <= 0f) _pen = false; }
            else { hand.x += (to[0] - hand.x) * left / d; hand.y += (to[1] - hand.y) * left / d; hand.held = to[2] > 0f; }
            return hand;
        }

        private LiveInput BotSeeks(int seat, LiveInput hand, float dt)
        {
            bool bad = seat == Possessed, drawn = _ink.Count >= 4; int mine = _botSlot[seat], pick = mine; float last = drawn ? _ink[_ink.Count - 1].At : -1f, miss = 0f, clear = 0f;
            // du nouveau dans l'eau, et la plume se repose : il regarde l'anneau un instant, puis il clique ; un dessin qui ne ressemble à rien, ou à deux signes à la fois, n'est peut-être pas fini
            if (_botAt[seat] > 1e8f)
            {
                bool ready = !drawn && mine < 0 && T - _turnAt > 6f; if (drawn && last > _botRead[seat] && T - last > 0.35f) { ready = T - last > 1.6f; if (!ready && last > _botSeen[seat]) { _botSeen[seat] = last; Read(InkStrokes(), out miss, out clear); ready = miss < Sure && clear > Clear; } }
                if (ready) _botAt[seat] = T + F(0.5f, 1.3f);
            }
            if (T >= _botAt[seat])
            {
                _botAt[seat] = 1e9f; _botRead[seat] = T;
                if (_botPlan[seat] == 1) { if (mine < 0) pick = Array.IndexOf(_ring, Alike(_sign)); }
                else if (drawn) { List<int> like = Read(InkStrokes(), out miss, out clear); if (mine < 0 || like[0] != mine) pick = mine < 0 && like.Count > 1 && R.Next(100) < 12 ? like[1] : like[0]; }
                else { List<int> fam = Enumerable.Range(0, Slots).Where(k => Free(k) && Family(_ring[k]) == Family(_sign)).ToList(); if (fam.Count > 0) pick = fam[R.Next(fam.Count)]; }
            }
            // les autres veulent autre chose : il finit souvent par les suivre (le possédé aussi : s'accrocher, ce serait avouer)
            int want = Want, other = want >= 0 ? want : _hand.Where(h => h >= 0 && h != mine).DefaultIfEmpty(-1).First();
            _botAlone[seat] = mine >= 0 && other >= 0 && other != mine ? _botAlone[seat] + dt : 0f; if (_botAlone[seat] > 1.8f) { _botAlone[seat] = 0f; if (R.Next(100) < (bad ? 60 : 40)) pick = other; }
            if (pick != mine) { _botSlot[seat] = pick; hand.act = pick; }
            return hand;
        }
    }
}
