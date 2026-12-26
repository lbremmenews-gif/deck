using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 5 (demande de Loïc du 24 décembre 2026, 13 h 20 : « une référence à Scully et Mulder ») : Aux Frontières du Champ.
    // Refait le 26 décembre, après son retour (« il faut que les jeux soient amusants et faciles à comprendre ») : avant, la moitié de la table voyait la chose et criait
    // sa cachette, l'autre tenait l'appareil et ne voyait rien, puis on échangeait. Maintenant tout le monde voit le même pré, et chacun a son appareil : une des vaches
    // est un costume, avec la chose dedans. Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== AUX FRONTIÈRES DU CHAMP

    /// Une vache du pré : où sont ses pattes, de quel côté elle regarde (1 : à droite, -1 : à gauche), sa robe (0 noire, 1 brune), ce qu'elle fait, et depuis quand (de 0 à 1).
    [Serializable] public sealed class CowV { public float x, y, u; public int face = 1, coat, act; }

    [Serializable]
    public sealed class ChampV
    {
        public List<CowV> cows = new List<CowV>();
        public int no = -1, phase;                           // le troupeau en cours (le premier : 0) ; 0 : il se place ; 1 : on cherche la fausse ; 2 : la photo est prise
        public List<int> pick = new List<int>();             // par siège : la vache qu'il montre ; -1 : aucune
        public List<int> order = new List<int>();            // les sièges qui montrent, le premier qui l'a fait en tête
        public int shot = -1, fake = -1;                     // une fois la photo prise : la vache photographiée, et laquelle était fausse
        public bool good; public int stamp;                  // si c'était elle ; monte à chaque photo
        public int done, need, crew;                         // les bonnes photos, combien il en faut, et combien d'entre nous doivent montrer la même vache
        public int known = -1;                               // pour le possédé seul : laquelle est fausse, tout le temps
        public float lean;                                   // de quel côté elle est (les épouvantails se penchent vers elle)
    }

    /// Aux Frontières du Champ. Un troupeau broute sous la lune, et une des vaches est un costume : la chose est dedans. Elle se tient mal. De temps en temps, elle se
    /// lève sur ses pattes de derrière, soulève sa tête pour respirer, regarde l'heure, boit son thé ; puis elle broute, l'air de rien. Qui l'a vue la montre, d'un clic.
    /// Quand toute la table sauf un montre la même vache, la photo part : la chose laisse son costume et se sauve. Si c'était une vraie vache, on a perdu du temps, et
    /// tout le monde voit qui l'avait montrée le premier. Les vraies ont le droit de se coucher et de faire un petit saut : ce n'est pas un crime.
    /// Le possédé voit toujours laquelle est fausse. Il n'a qu'à en montrer une autre, et jurer qu'il l'a vue boire du thé.
    /// Un secret, jamais dit : les deux épouvantails se penchent toujours un peu vers elle.
    /// Geste : montrer cette vache (son numéro). On change d'avis tant qu'on veut, jusqu'à la photo.
    public sealed class LiveChamp : LiveGame
    {
        public const int Slots = 8, Herd = 7;                // les places du pré, et le plus de vaches à la fois
        /// Ce que fait une vache : brouter ; de 1 à 4, la fausse se trahit (debout, sans sa tête, l'heure, le thé) ; ensuite, ce que font les vraies.
        public const int Grazes = 0, Stands = 1, Breathes = 2, Watch = 3, Tea = 4, Lies = 5, Hops = 6;
        /// Où se posent les pattes, à l'écran : quatre places devant, quatre au fond.
        public static readonly float[] SlotX = { 235f, 690f, 1150f, 1610f, 460f, 920f, 1380f, 1780f }, SlotY = { 945f, 945f, 945f, 945f, 755f, 755f, 755f, 755f };
        /// Les bonnes photos qui font un dossier (moins à trois, où deux suffisent pour une photo, bonne ou mauvaise), et combien peuvent manquer sans que tout soit perdu.
        public static int Win = 6, Fewer = 1, Half = 2;
        /// La nuit entière ; le temps que le troupeau se place ; assez de monde montre la même vache : on attend encore cela ; puis on regarde la photo, bonne ou mauvaise.
        public static float Seconds = 60f, Gather = 1.1f, Settled = 0.4f, Right = 2.1f, Wrong = 3.2f, Truth = 0.9f;
        /// Combien de temps elle se trahit, la première fois et la dernière ; puis elle se tient, un moment.
        public static float LongShow = 1.7f, ShortShow = 0.8f, RestLow = 1.2f, RestHigh = 2.3f;
        /// Un troupeau qui traîne : passé ce temps, elle se croit tranquille et se tient de plus en plus mal, comme au premier.
        public static float Bored = 9f;
        /// Les vraies vaches : une petite bêtise tous les tant de secondes, et une promenade.
        public static float Fuss = 1.3f, Stroll = 2.6f, Pace = 260f;

        private sealed class Cow { public int Slot, Coat, Face = 1, Act; public float X, Y, FromX, FromY, WalkAt = -100f, WalkFor = 1f, ActAt, ActFor; }
        private readonly List<Cow> _cows = new List<Cow>(); private readonly List<int> _order = new List<int>(); private int[] _pick = new int[0], _errors = new int[0];
        private int _no = -1, _phase, _fake, _done, _bad, _stamp, _shot = -1, _slips, _fusses, _fussy; private bool _good; private float _from, _ends, _since, _slipAt, _fussAt, _strollAt;

        public override float Length => Seconds;
        /// Elle s'en va dans la lumière, ou tout le troupeau se lève.
        protected override float EndTime => 3.6f;
        public int Need => NeedAt(N);
        public int Crew => CrewAt(N);
        /// Les photos qu'il faut, et combien d'entre nous doivent montrer la même vache : tout le monde sauf un ; à deux, tout le monde.
        public static int NeedAt(int seats) => seats == 3 ? Win - Fewer : Win;
        public static int CrewAt(int seats) => seats < 3 ? seats : seats - 1;
        /// Pour les essais et les robots.
        public int No => _no;
        public int Fake => _fake;
        public int Count => _cows.Count;
        public bool Asks => _phase == 1;
        public bool Slips => _no >= 0 && _cows[_fake].Act >= Stands && _cows[_fake].Act <= Tea;
        public int Done => _done;
        public int Bad => _bad;
        public int Pick(int seat) => _pick[seat];
        public int ActOf(int cow) => _cows[cow].Act;
        public int SlotOf(int cow) => _cows[cow].Slot;
        private float Hard => Math.Min(1f, _done / 5f);

        protected override void Setup()
        {
            _pick = Enumerable.Repeat(-1, N).ToArray(); _errors = new int[N]; _mind = Enumerable.Range(0, N).Select(_ => new Mind()).ToArray();
        }

        // ------------------------------------------------------------------ le troupeau

        private bool Walks(Cow c) => T < c.WalkAt + c.WalkFor;

        private void Send(Cow c, int slot, float time)
        {
            c.Slot = slot; c.FromX = c.X; c.FromY = c.Y; c.WalkAt = T; c.WalkFor = time; if (Math.Abs(SlotX[slot] - c.X) > 4f) c.Face = SlotX[slot] > c.X ? 1 : -1;
        }

        private void Move(Cow c)
        {
            float u = Clamp((T - c.WalkAt) / c.WalkFor, 0f, 1f); u = u * u * (3f - 2f * u); c.X = c.FromX + (SlotX[c.Slot] - c.FromX) * u; c.Y = c.FromY + (SlotY[c.Slot] - c.FromY) * u;
        }

        private void Do(Cow c, int act, float time) { c.Act = act; c.ActAt = T; c.ActFor = time; }

        /// Le troupeau se mélange et se replace. Celle qu'on a démasquée est partie : une autre vient du bord. Plus on a de photos, plus elles sont nombreuses.
        private void Begin()
        {
            _no++; _phase = 0; _from = T; _ends = T + Gather; _shot = -1; _order.Clear(); for (int s = 0; s < N; s++) _pick[s] = -1;
            int count = Math.Min(Herd, 4 + (_done + 1) / 2); if (_good && _no > 0) _cows.RemoveAt(_fake); foreach (Cow c in _cows) { c.Act = Grazes; c.Face = R.Next(2) == 0 ? 1 : -1; }
            while (_cows.Count < count) { bool left = R.Next(2) == 0; var c = new Cow { Coat = _cows.Count(k => k.Coat == 0) > _cows.Count / 2 ? 1 : 0, X = left ? -220f : 2140f, Y = F(760f, 940f) }; _cows.Insert(R.Next(_cows.Count + 1), c); }
            List<int> where = Enumerable.Range(0, Slots).ToList(); R.Shuffle(where); for (int k = 0; k < _cows.Count; k++) Send(_cows[k], where[k], Gather); _fake = R.Next(_cows.Count); _good = false;
        }

        protected override void Tick(float dt)
        {
            foreach (Cow c in _cows) Move(c);
            if (_no < 0) { Begin(); return; }
            if (_phase == 0) { if (T < _ends) return; _phase = 1; _from = T; _slipAt = T + (_done == 0 ? 0.6f : F(0.5f, 1.7f)); _fussAt = T + F(0.3f, Fuss); _strollAt = T + F(0.8f, Stroll); return; }
            Cow she = _cows[_fake];
            // la photo est prise ; si c'était une vraie vache, la fausse se lève et fait coucou : tout le monde sait où elle était
            if (_phase == 2) { if (!_good && she.Act == Grazes && T >= _from + Truth) Do(she, Stands, 100f); if (T < _ends) return; if (_done >= Need) Finish(); else Begin(); return; }
            foreach (Cow c in _cows) if (c.Act != Grazes && T >= c.ActAt + c.ActFor) c.Act = Grazes;
            if (T >= _slipAt && she.Act == Grazes && !Walks(she)) { float show = LongShow + (ShortShow - LongShow) * Hard * (1f - Clamp((T - _from - Bored) / Bored, 0f, 1f)); Do(she, _done == 0 ? Stands : _done == 1 ? Breathes : 1 + R.Next(4), show); _slips++; _slipAt = T + show + F(RestLow, RestHigh); }
            // les vraies vaches font des bêtises de vache, dès le deuxième troupeau ; à partir du troisième, l'une ou l'autre va brouter plus loin
            if (_done > 0 && T >= _fussAt) { _fussAt = T + F(0.6f, 1.4f) * Fuss; Cow c = Idle(false); if (c != null) { bool lies = R.Next(2) == 0; Do(c, lies ? Lies : Hops, lies ? 1.5f : 0.55f); _fusses++; _fussy = _cows.IndexOf(c); } }
            if (_done > 1 && T >= _strollAt)
            {
                _strollAt = T + F(0.6f, 1.4f) * Stroll; Cow c = Idle(true); List<int> free = Enumerable.Range(0, Slots).Where(k => _cows.All(o => o.Slot != k)).ToList();
                if (c != null && free.Count > 0) { int to = free.OrderBy(k => Len(SlotX[k] - c.X, SlotY[k] - c.Y)).First(); Send(c, to, Clamp(Len(SlotX[to] - c.X, SlotY[to] - c.Y) / Pace, 1.2f, 3f)); }
            }
            for (int k = 0; k < _cows.Count; k++) if (T >= _since + Settled && _pick.Count(p => p == k) >= Crew) { Shoot(k); break; }
        }

        /// Une vache qui ne fait rien ; she : la fausse compte aussi.
        private Cow Idle(bool she) { List<Cow> all = _cows.Where((c, k) => c.Act == Grazes && !Walks(c) && (she || k != _fake)).ToList(); return all.Count == 0 ? null : all[R.Next(all.Count)]; }

        protected override void Act(int seat, LiveInput i)
        {
            if (_phase != 1 || i.act < 0 || i.act >= _cows.Count || i.act == _pick[seat]) return;
            _pick[seat] = i.act; _order.Remove(seat); _order.Add(seat); _since = T;
        }

        private void Shoot(int cow)
        {
            _shot = cow; _good = cow == _fake; _stamp++; _phase = 2; _from = T; _ends = T + (_good ? Right : Wrong); foreach (Cow c in _cows) c.Act = Grazes;
            if (_good) { _done++; return; }
            _bad++; for (int s = 0; s < N; s++) if (_pick[s] == cow) _errors[s]++;
        }

        /// N : les bonnes photos. M : combien de fois chacun a montré une vraie vache (trois bits par siège), puis les photos de vaches.
        public override LiveResult Result => new LiveResult { Level = _done >= Need ? 2 : _done >= Need - Half ? 1 : 0, N = _done, M = Enumerable.Range(0, Math.Min(4, N)).Sum(s => Math.Min(7, _errors[s]) << (3 * s)) | _bad << 12 };

        protected override void Fill(LiveV v, int seat)
        {
            ChampV c = v.champ; c.no = _no; c.phase = _phase; c.pick.AddRange(_pick); c.order.AddRange(_order); c.shot = _shot; c.fake = _phase == 2 ? _fake : -1; c.good = _good; c.stamp = _stamp; c.done = _done; c.need = Need; c.crew = Crew;
            foreach (Cow k in _cows) c.cows.Add(new CowV { x = k.X, y = k.Y, face = k.Face, coat = k.Coat, act = k.Act, u = k.Act == Grazes ? 0f : Clamp((T - k.ActAt) / k.ActFor, 0f, 1f) });
            if (seat == Possessed && _no >= 0) c.known = _fake; if (_phase == 1) c.lean = Clamp((_cows[_fake].X - 1150f) / 700f, -1f, 1f);
        }

        // ------------------------------------------------------------------ les robots

        /// Sur cent : un robot la voit se trahir (au premier troupeau, puis au dernier), prend une vraie vache pour elle, croit celui qui montre ; possédé, il en montre une autre dès qu'il peut, ou joue franc jeu.
        public static int BotSees = 62, BotSeesLast = 42, BotFooled = 12, BotTrusts = 34, BotLure = 60, BotHonest = 18;
        public static float BotFast = 0.6f, BotSlow = 1.9f;
        private sealed class Mind { public int no = -1, slips, fusses, goes = -1, plan; public bool sure; public float at, x = 960f, y = 600f; public readonly HashSet<int> heard = new HashSet<int>(); }
        private Mind[] _mind = new Mind[0];

        private int Real() { int k = R.Next(_cows.Count - 1); return k >= _fake ? k + 1 : k; }

        /// Un robot loyal montre celle qu'il a vue se trahir, parfois une vraie vache qui a bougé, ou celle qu'un autre montre s'il le croit : moins s'il s'est déjà trompé.
        protected override LiveInput BotHand(int seat, float dt)
        {
            Mind h = _mind[seat]; bool bad = seat == Possessed; int act = -1;
            if (_phase == 1)
            {
                if (h.no != _no) { h.no = _no; h.goes = -1; h.sure = false; h.slips = _slips; h.fusses = _fusses; h.heard.Clear(); int roll = R.Next(100); h.plan = !bad || roll < BotHonest || _done == 0 && roll < 60 ? 0 : roll < BotHonest + BotLure ? 1 : 2; if (h.plan == 1) { h.goes = Real(); h.at = T + F(1f, 3f); } }
                if (h.plan == 0)
                {
                    if (h.slips != _slips) { h.slips = _slips; if (!h.sure && R.Next(100) < BotSees + (BotSeesLast - BotSees) * Hard) { h.sure = true; h.goes = _fake; h.at = T + F(BotFast, BotSlow); } }
                    if (h.fusses != _fusses) { h.fusses = _fusses; if (!h.sure && h.goes < 0 && _pick[seat] < 0 && R.Next(100) < BotFooled) { h.goes = _fussy; h.at = T + F(BotFast, BotSlow); } }
                }
                // ce que montrent les autres : le possédé suit ceux qui se trompent ; un loyal qui n'a rien vu les croit, ou pas
                if (!h.sure) foreach (int s in _order.ToArray())
                {
                    int cow = _pick[s], crowd = _pick.Where((p, k) => k != seat && p == cow).Count(); if (s == seat || cow == _pick[seat] || !h.heard.Add(cow * 8 + crowd)) continue;
                    if (h.plan > 0) { if (cow != _fake) { h.goes = cow; h.at = T + F(0.4f, 1.2f); } }
                    else if (R.Next(100) < BotTrusts + 25 * (crowd - 1) - 18 * _errors[s] - (_pick[seat] >= 0 ? 20 : 0)) { h.goes = cow; h.at = T + F(0.5f, 1.4f); }
                }
                if (h.goes >= 0 && h.goes < _cows.Count && T >= h.at) { act = h.goes; h.goes = -1; }
            }
            int look = _phase == 1 && h.goes >= 0 && h.goes < _cows.Count ? h.goes : _pick[seat]; float tx = look >= 0 && look < _cows.Count ? _cows[look].X : 960f, ty = look >= 0 && look < _cows.Count ? _cows[look].Y - 90f : 600f, k2 = 1f - (float)Math.Exp(-5f * dt);
            h.x += (tx - h.x) * k2; h.y += (ty - h.y) * k2; return new LiveInput(h.x, h.y, false, act);
        }
    }
}
