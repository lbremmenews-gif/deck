using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 4 (demande de Loïc du 24 décembre 2026, 13 h 20 : « une référence à, tu sais, la Red Room de Twin Peaks ») : la Chambre Rouge.
    // Refaite le 26 décembre, après son retour (« il faut que les jeux soient amusants et faciles à comprendre ») : avant, chacun lisait le mot d'un autre et devait le
    // lui dire. Maintenant toute la table voit le même mot et touche le même objet. Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== LA CHAMBRE ROUGE

    [Serializable]
    public sealed class ChambreV
    {
        public List<int> slots = new List<int>();            // la chose posée sur chacune des huit colonnes
        public int no = -1, word = -1, way;                  // le mot en cours (le premier : 0), quelle chose c'est, et comment il est écrit (LiveChambre.Letters…)
        public int phase;                                    // 0 : rien encore ; 1 : on cherche, on touche ; 2 : le mot se remet à l'endroit, on voit qui s'est trompé
        public float left, window;                           // ce qui reste pour toucher, et ce qu'il y avait en tout, en secondes
        public bool dark; public int swaps;                  // la lumière vacille, les choses changent de place ; combien de fois elle l'a fait
        public bool straight;                                // ma patte va droit : je suis le possédé
        public List<float> px = new List<float>(), py = new List<float>();   // par siège : où est sa patte dans la pièce (déjà retournée)
        public List<int> pick = new List<int>();             // par siège : la chose qu'il touche ; -1 : aucune encore
        public List<int> wrong = new List<int>();            // au dernier mot jugé : les sièges qui se sont trompés, ou qui n'ont rien touché
        public int stamp; public bool good;                  // monte à chaque mot jugé ; s'il était juste
        public int done, need;                               // les mots justes, et combien il en faut
        public List<int> doubles = new List<int>();          // les sièges dont le double s'est assis, dans l'ordre
    }

    /// La Chambre Rouge. Ici, tout va à l'envers. Un mot arrive, écrit à l'envers, le même pour toute la table : c'est une des huit choses de la pièce, et chacun doit
    /// la toucher. Les pattes aussi vont à l'envers : la souris part à droite, la patte part à gauche. Un mot est juste quand un joueur au plus s'est trompé (à deux,
    /// personne) : le rideau s'ouvre d'un cran. Sinon, le double d'un de ceux qui se sont trompés s'assoit ; au quatrième fauteuil, c'est fini.
    /// Les deux premiers mots apprennent le jeu. Les suivants vont plus vite, la tête en bas, dans un miroir, sur un carton qui tourne ; et la lumière vacille en plein
    /// mot : les choses ont changé de place, il faut toucher de nouveau.
    /// Le possédé est ici chez lui : sa patte va droit. Seul, il ne peut rien casser ; il attend qu'un autre se trompe.
    /// Un secret, jamais dit : dans le noir, les yeux de la chouette restent ouverts.
    /// Gestes : 0 à 7, toucher cette chose. On change d'avis tant qu'on veut, jusqu'à ce que le mot soit jugé.
    public sealed class LiveChambre : LiveGame
    {
        public const int Things = 8, Chairs = 4;
        public const float Wide = 1920f, Tip = 62f;          // la pièce ; une patte touche une chose un peu au-dessus de son pied
        public const int Letters = 0, Down = 1, Mirror = 2, Turns = 3;   // les lettres de droite à gauche ; la tête en bas ; dans un miroir ; sur un carton qui tourne
        public static readonly string[] Words = { "LA LAMPE", "LE CAFÉ", "LA TARTE", "LA BÛCHE", "LE DISQUE", "LA CHOUETTE", "LA BAGUE", "LE MIROIR" };
        /// Le dessus des huit colonnes, à l'écran ; la pièce est la même des deux côtés de son milieu.
        public static readonly float[] StandX = { 185f, 455f, 1465f, 1735f, 320f, 590f, 1330f, 1600f }, StandY = { 690f, 690f, 690f, 690f, 850f, 850f, 850f, 850f };
        /// Les mots justes qui ouvrent le rideau (un de plus à trois, où l'on est moins à pouvoir se tromper), ceux qui l'ouvrent à moitié ; combien peuvent se tromper
        /// sans que le mot soit perdu (à deux, personne).
        public static int Win = 7, Half = 4, Slack = 1;
        /// Pour toucher : au premier mot, puis au dernier. Tout le monde a touché : on n'attend plus que cela. Et le temps de voir la réponse, bonne ou mauvaise.
        public static float First = 8f, Last = 4.4f, Settled = 0.45f, Right = 1.5f, Wrong = 2.3f;
        /// Un clic parti à temps compte encore. La lumière vacille ce temps-là, un peu après l'arrivée du mot ; ensuite, on a de nouveau cette part de son temps.
        public static float Late = 0.2f, DarkTime = 0.9f, DarkAt = 1.4f, Again = 0.8f;

        private int[] _slots = new int[0], _words = new int[0], _ways = new int[0], _pick = new int[0], _errors = new int[0]; private float[] _flick = new float[0];
        private readonly List<int> _doubles = new List<int>(), _wrong = new List<int>();
        private int _no = -1, _phase, _done, _stamp, _swaps; private bool _good; private float _from, _ends, _since, _darkUntil = -100f;

        public int Need => N == 3 ? Win + 1 : Win;
        /// Au plus, tant de mots : le dernier ouvre le rideau, ou remplit le dernier fauteuil.
        public int Most => Need + Chairs - 1;
        public override float Length => Enumerable.Range(0, Most).Sum(k => Time(k) * (1f + Again) + DarkTime + Late + Wrong) + 0.1f;
        /// Le rideau s'ouvre en grand et les doubles s'en vont, ou ils se lèvent.
        protected override float EndTime => 3.6f;
        /// Pour les essais et les robots.
        public int No => _no;
        public int Word => _no < 0 ? -1 : _words[_no];
        public int Way => _no < 0 ? 0 : _ways[_no];
        public bool Asks => _phase == 1 && !Dark;
        public bool Dark => T < _darkUntil;
        public int Done => _done;
        public int Doubles => _doubles.Count;
        public int Swaps => _swaps;
        public int Pick(int seat) => _pick[seat];
        public IReadOnlyList<int> Slots => _slots;
        /// Où est la patte de ce siège, de gauche à droite : à l'envers de sa souris, sauf celle du possédé.
        public float PawX(int seat) => seat == Possessed ? In[seat].x : Wide - In[seat].x;
        private static float Time(int no) => First + (Last - First) * Math.Min(1f, no / 8f);
        private int Allowed => N > 2 ? Slack : 0;

        protected override void Setup()
        {
            _pick = Enumerable.Repeat(-1, N).ToArray(); _errors = new int[N]; _mind = Enumerable.Range(0, N).Select(s => new Mind { x = Rest(s) }).ToArray();
            for (int s = 0; s < N; s++) In[s] = new LiveInput(s == Possessed ? Rest(s) : Wide - Rest(s), 930f);   // les pattes attendent en bas, au milieu, chacune à sa place
            List<int> Mixed() { List<int> all = Enumerable.Range(0, Things).ToList(); R.Shuffle(all); return all; }
            _slots = Mixed().ToArray();
            // chaque chose une fois, puis on recommence, jamais deux fois la même de suite
            List<int> words = Mixed(), more = Mixed(); while (more[0] == words[Things - 1]) more = Mixed(); _words = words.Concat(more).ToArray();
            // deux mots pour apprendre, puis chaque façon d'écrire à son tour ; ensuite au hasard, jamais deux fois la même de suite
            _ways = new int[_words.Length]; int[] learn = { Letters, Letters, Down, Letters, Mirror, Letters, Turns };
            for (int k = 0; k < _ways.Length; k++) if (k < learn.Length) _ways[k] = learn[k]; else do _ways[k] = R.Next(4); while (_ways[k] == _ways[k - 1]);
            _flick = Enumerable.Repeat(-1f, _words.Length).ToArray(); foreach (int k in new[] { 3 + R.Next(2), 6 + R.Next(2), 9 }) _flick[k] = DarkAt + F(-0.3f, 0.3f);
        }

        // ------------------------------------------------------------------ un mot

        private void Begin(int no) { _no = no; _phase = 1; _from = T; _ends = T + Time(no); for (int s = 0; s < N; s++) _pick[s] = -1; }

        protected override void Tick(float dt)
        {
            if (_no < 0) { Begin(0); return; }
            if (_phase == 2) { if (T < _ends) return; if (_done >= Need || _doubles.Count >= Chairs) Finish(); else Begin(_no + 1); return; }
            if (_flick[_no] >= 0f && T >= _from + _flick[_no]) { Flicker(); return; }
            if (!Dark && (T >= _ends + Late || _pick.All(p => p >= 0) && T >= _since + Settled)) Judge();
        }

        protected override void Act(int seat, LiveInput i)
        {
            if (!Asks || i.act < 0 || i.act >= Things || i.act == _pick[seat]) return;
            _pick[seat] = i.act; _since = T;
        }

        /// La lumière vacille ; quand elle revient, chaque chose est ailleurs, et plus personne ne touche rien.
        private void Flicker()
        {
            _flick[_no] = -1f; _swaps++; _darkUntil = T + DarkTime; List<int> all = _slots.ToList();
            do R.Shuffle(all); while (Enumerable.Range(0, Things).Any(k => all[k] == _slots[k]));
            _slots = all.ToArray(); for (int s = 0; s < N; s++) _pick[s] = -1; _ends = Math.Max(_ends, _darkUntil + Again * Time(_no));
        }

        /// Le mot se remet à l'endroit : qui a touché autre chose, ou rien, s'est trompé. S'ils sont trop, le double de l'un d'eux s'assoit : celui qui en a le moins.
        private void Judge()
        {
            _wrong.Clear(); for (int s = 0; s < N; s++) if (_pick[s] != Word) { _wrong.Add(s); _errors[s]++; }
            _good = _wrong.Count <= Allowed; _stamp++; if (_good) _done++; else { List<int> who = _wrong.ToList(); R.Shuffle(who); _doubles.Add(who.OrderBy(s => _doubles.Count(d => d == s)).First()); }
            _phase = 2; _from = T; _ends = T + (_good ? Right : Wrong);
        }

        /// N : les mots justes. M : les erreurs de chacun (trois bits par siège), puis les doubles assis.
        public override LiveResult Result => new LiveResult { Level = _done >= Need ? 2 : _done >= Half ? 1 : 0, N = _done, M = Enumerable.Range(0, Math.Min(4, N)).Sum(s => Math.Min(7, _errors[s]) << (3 * s)) | _doubles.Count << 12 };

        protected override void Fill(LiveV v, int seat)
        {
            ChambreV c = v.chambre; c.slots.AddRange(_slots); c.no = _no; c.word = Word; c.way = Way; c.phase = _phase; c.window = _no < 0 ? 0f : Math.Max(0f, _ends - _from); c.left = Over || _phase != 1 ? 0f : Clamp(_ends - Math.Max(T, _darkUntil), 0f, c.window);
            c.dark = Dark; c.swaps = _swaps; c.straight = seat == Possessed; c.pick.AddRange(_pick); c.wrong.AddRange(_wrong); c.stamp = _stamp; c.good = _good; c.done = _done; c.need = Need; c.doubles.AddRange(_doubles);
            for (int s = 0; s < N; s++) { c.px.Add(PawX(s)); c.py.Add(In[s].y); }
        }

        // ------------------------------------------------------------------ les robots

        /// Sur cent : un robot lit de travers, ou touche à côté ; sa patte part du mauvais côté, puis revient ; possédé, il touche à côté quand un autre s'est déjà trompé, ou pour rien, et il guette.
        public static int BotMiss = 20, BotStray = 45, BotFoul = 85, BotAlone = 16, BotWait = 75;
        /// Le temps qu'il met à toucher, au plus vite et au plus lent.
        public static float BotFast = 1.7f, BotSlow = 3.4f;
        private sealed class Mind { public int no = -1, swaps, aim = -1; public bool lost, touched, waits; public float go, x, y = 930f; }
        private Mind[] _mind = new Mind[0];
        private static float Rest(int seat) => 960f + 130f * (seat - 1.5f);

        private int Other(int thing) => (thing + 1 + R.Next(Things - 1)) % Things;

        /// Un robot lit le mot, puis sa patte part, parfois du mauvais côté. Les deux premiers mots, il les réussit : on apprend en le regardant.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Mind h = _mind[seat]; bool bad = seat == Possessed; int act = -1;
            if (Asks && (h.no != _no || h.swaps != _swaps))
            {
                bool again = h.no == _no; h.no = _no; h.swaps = _swaps; h.touched = false; h.go = T + F(BotFast, BotSlow) * (again ? 0.8f : 1f) + (bad && _no > 1 ? F(0.2f, 0.7f) : 0f);
                h.waits = bad && _no > 1 && R.Next(100) < BotWait; h.lost = !bad && R.Next(100) < BotStray; h.aim = !bad && _no > 1 && R.Next(100) < BotMiss ? Other(Word) : Word;
            }
            // possédé, il guette parfois les autres : si l'un d'eux s'est trompé, il n'a plus qu'à se tromper aussi
            if (Asks && !h.touched && T >= h.go && !(h.waits && T < _ends - 1f && Enumerable.Range(0, N).Any(s => s != seat && _pick[s] < 0)))
            {
                if (bad && _no > 1) { bool already = Enumerable.Range(0, N).Any(s => s != seat && _pick[s] >= 0 && _pick[s] != Word); if (R.Next(100) < (already ? BotFoul : BotAlone)) h.aim = Other(Word); }
                h.touched = true; act = h.aim;
            }
            float tx = Rest(seat), ty = 930f; int at = h.aim < 0 ? -1 : Array.IndexOf(_slots, h.aim);
            if (at >= 0 && (h.touched || Asks && T >= h.go - 1.1f)) { tx = h.lost && T < h.go - 0.6f ? Wide - StandX[at] : StandX[at]; ty = StandY[at] - Tip; }
            float k = 1f - (float)Math.Exp(-6.5f * dt); h.x += (tx - h.x) * k; h.y += (ty - h.y) * k;
            return new LiveInput(bad ? h.x : Wide - h.x, h.y, false, act);
        }
    }
}
