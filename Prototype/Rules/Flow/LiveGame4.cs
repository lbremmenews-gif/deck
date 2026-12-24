using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 4 (demande de Loïc du 24 décembre 2026, 13 h 20 : « une référence à, tu sais, la Red Room de Twin Peaks ») : la Chambre Rouge.
    // Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== LA CHAMBRE ROUGE

    [Serializable]
    public sealed class ChambreV
    {
        public List<int> slots = new List<int>();   // la chose posée sur chacun des huit socles
        public bool dark;                           // la lumière vacille : les choses changent de place
        public int word = -1, to = -1;              // le mot que j'entends (une des huit choses) et le siège à qui il est destiné ; -1 : rien
        public float left;                          // 0 à 1 : ce qui reste à mon mot
        public float mine;                          // 0 à 1 : quelqu'un entend un mot pour moi, et ce qui lui reste ; 0 : personne
        public float cramp;                         // 0 à 1 : j'ai touché sans qu'on me parle, ma main attend
        public int done, need;                      // les mots justes, et combien il en faut
        public List<int> doubles = new List<int>(); // les sièges dont le double s'est assis, dans l'ordre
        public int stamp, stampKind, stampWord, stampTouch = -1, stampFrom = -1, stampTo = -1;   // monte à chaque mot joué : 1 juste, 0 faux, 2 trop tard ; le mot, ce qui a été touché, qui l'entendait, à qui il était
    }

    /// La Chambre Rouge. Ici, on parle à l'envers. Chacun entend des mots retournés qui sont pour un autre : il les remet à l'endroit et les lui dit, et
    /// c'est l'autre qui touche la chose. Une chose fausse, ou trop de silence, et le double de celui qui devait toucher s'assoit dans un des quatre
    /// fauteuils ; la pièce dit alors ce qu'était le mot, qui l'entendait et à qui il était : deux suspects, jamais un seul. De temps en temps la lumière
    /// vacille, et les choses ont changé de place. Gestes : 0 à 7, toucher une chose ; 8 à 15, dire cette chose à celui qui l'attend.
    public sealed class LiveChambre : LiveGame
    {
        public static float Seconds = 50f, FirstTime = 10f, LastTime = 7.5f, CrampTime = 1.5f, SwapEvery = 12f, DarkTime = 0.9f;
        public const int Things = 8, Chairs = 4, Say = 8;
        public static readonly string[] Words = { "LA LAMPE", "LE CAFÉ", "LA TARTE", "LA BÛCHE", "LE DISQUE", "LA CHOUETTE", "LA BAGUE", "LE MIROIR" };

        /// Un mot : qui l'entend, à qui il est, la chose ; ce que celui qui l'entend en a dit (-1 : rien encore).
        public sealed class Order { public int From, To, Thing, Said = -1; public float At, For; internal float BotSay, BotTouch = 1e9f; internal int BotWord, BotHand; }

        public override float Length => Seconds;
        public readonly List<Order> Orders = new List<Order>();
        private readonly List<int> _doubles = new List<int>();
        private int[] _slots = new int[0], _read = new int[0], _told = new int[0], _last = new int[0];
        private float[] _cramp = new float[0];
        private float _nextAt = 0.4f, _swapAt = SwapEvery, _darkUntil = -100f;
        private int _done, _stamp, _stampKind, _stampWord, _stampTouch = -1, _stampFrom = -1, _stampTo = -1;

        /// Douze mots justes ouvrent le rideau (neuf à trois, où l'on écoute moins de mots à la fois) ; un peu plus de la moitié compte à moitié.
        public int Need => N >= 4 ? 12 : 9;
        public int NeedHalf => Need / 2 + 1;
        public int Done => _done;
        public int Doubles => _doubles.Count;
        public bool Dark => T < _darkUntil;

        protected override void Setup()
        {
            List<int> all = Enumerable.Range(0, Things).ToList(); R.Shuffle(all); _slots = all.ToArray();
            _read = new int[N]; _told = new int[N]; _last = Enumerable.Repeat(-1, N).ToArray(); _cramp = Enumerable.Repeat(-10f, N).ToArray();
        }

        /// Un mot de plus : pour qui n'en a pas, dans l'oreille de qui n'en a pas ; ceux qui en ont eu le moins d'abord.
        private void Speak()
        {
            List<int> to = Enumerable.Range(0, N).Where(p => Orders.All(o => o.To != p)).ToList(), from = Enumerable.Range(0, N).Where(p => Orders.All(o => o.From != p)).ToList();
            R.Shuffle(to); R.Shuffle(from);
            int target = to.OrderBy(p => _told[p]).First();
            from = from.Where(p => p != target || N == 1).ToList(); if (from.Count == 0) return;
            int reader = from.OrderBy(p => _read[p]).First();
            List<int> free = Enumerable.Range(0, Things).Where(k => k != _last[target] && Orders.All(o => o.Thing != k)).ToList();
            float u = Clamp(T / Length, 0f, 1f);
            var o2 = new Order { From = reader, To = target, Thing = free[R.Next(free.Count)], At = T, For = FirstTime + (LastTime - FirstTime) * u };
            // ce qu'en fera un robot : le loyal le lit bien, le possédé le lit mal deux fois sur cinq, ou traîne
            bool bad = reader == Possessed;
            o2.BotSay = T + (bad ? F(2.6f, 5.6f) : F(2f, 4.2f)); o2.BotWord = bad && R.Next(5) < 2 ? (o2.Thing + 1 + R.Next(Things - 1)) % Things : o2.Thing;
            Orders.Add(o2); _read[reader]++; _told[target]++; _last[target] = o2.Thing;
        }

        /// Combien de mots à la fois : un pour commencer, puis deux, puis trois, et toujours un joueur qui n'écoute rien.
        private int Most => Math.Max(1, Math.Min(T < 5f ? 1 : T < 17f ? 2 : 3, N - 1));

        protected override void Tick(float dt)
        {
            if (T >= _swapAt)
            {
                // la lumière vacille ; quand elle revient, chaque chose est ailleurs
                _swapAt = T + SwapEvery; _darkUntil = T + DarkTime; int[] old = (int[])_slots.Clone(); List<int> all = old.ToList();
                for (int k = 0; k < 30; k++) { R.Shuffle(all); if (Enumerable.Range(0, Things).All(i => all[i] != old[i])) break; }
                _slots = all.ToArray();
            }
            foreach (Order o in Orders.Where(o => T >= o.At + o.For).ToList()) { Play(o, -1); if (Over) return; }
            if (Orders.Count < Most && T >= _nextAt && T < Length - 4f) { Speak(); _nextAt = T + F(1.2f, 2.2f); }
        }

        /// Un mot est joué : la chose touchée (-1 : personne n'a touché à temps).
        private void Play(Order o, int touched)
        {
            Orders.Remove(o); bool good = touched == o.Thing;
            _stamp++; _stampKind = good ? 1 : touched < 0 ? 2 : 0; _stampWord = o.Thing; _stampTouch = touched; _stampFrom = o.From; _stampTo = o.To;
            _nextAt = Math.Max(_nextAt, T + (good ? F(0.4f, 1f) : F(1f, 1.6f)));
            if (good) { if (++_done >= Need) Finish(); return; }
            _doubles.Add(o.To); if (_doubles.Count >= Chairs) Finish();
        }

        protected override void Act(int seat, LiveInput i)
        {
            if (Dark || i.act >= Say + Things) return;
            if (i.act >= Say)
            {
                Order mine = Orders.FirstOrDefault(o => o.From == seat); int thing = i.act - Say;
                if (mine == null || !Bark(seat, Names[mine.To].ToUpperInvariant() + ", " + Words[thing] + " !")) return;
                mine.Said = thing; bool bad = mine.To == Possessed;
                mine.BotTouch = T + F(0.9f, 2.1f) + (bad && R.Next(4) == 0 ? 4f : 0f); mine.BotHand = R.Next(100) < (bad ? 25 : 3) ? (thing + 1 + R.Next(Things - 1)) % Things : thing;
                return;
            }
            if (T - _cramp[seat] < CrampTime) return;
            Order told = Orders.FirstOrDefault(o => o.To == seat);
            if (told == null) { _cramp[seat] = T; return; }   // personne ne lui parlait : la pièce lui engourdit la main
            Play(told, i.act);
        }

        /// N : les mots justes. M : les doubles assis.
        public override LiveResult Result => new LiveResult { Level = _done >= Need ? 2 : _doubles.Count < Chairs && _done >= NeedHalf ? 1 : 0, N = _done, M = _doubles.Count };

        protected override void Fill(LiveV v, int seat)
        {
            ChambreV c = v.chambre; Order read = Orders.FirstOrDefault(o => o.From == seat), told = Orders.FirstOrDefault(o => o.To == seat);
            c.slots.AddRange(_slots); c.dark = Dark; c.done = _done; c.need = Need; c.doubles.AddRange(_doubles); c.cramp = Clamp(1f - (T - _cramp[seat]) / CrampTime, 0f, 1f);
            if (read != null) { c.word = read.Thing; c.to = read.To; c.left = Clamp(1f - (T - read.At) / read.For, 0f, 1f); }
            if (told != null) c.mine = Clamp(1f - (T - told.At) / told.For, 0.01f, 1f);
            c.stamp = _stamp; c.stampKind = _stampKind; c.stampWord = _stampWord; c.stampTouch = _stampTouch; c.stampFrom = _stampFrom; c.stampTo = _stampTo;
        }

        /// Un robot lit son mot et le crie, puis touche ce qu'on lui a crié. Ce qu'en fait le possédé est tiré au sort quand le mot arrive (Speak, Act).
        protected override LiveInput BotHand(int seat, float dt)
        {
            var hand = new LiveInput(960f, 760f); if (Dark) return hand;
            Order read = Orders.FirstOrDefault(o => o.From == seat && o.Said < 0 && T >= o.BotSay); if (read != null) { hand.act = Say + read.BotWord; return hand; }
            Order told = Orders.FirstOrDefault(o => o.To == seat && o.Said >= 0 && T >= o.BotTouch); if (told != null) hand.act = told.BotHand;
            return hand;
        }
    }
}
