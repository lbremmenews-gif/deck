using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 5 (demande de Loïc du 24 décembre 2026, 13 h 20 : « une référence à Scully et Mulder », « à Stargate ») : Aux Frontières du Champ.
    // Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== AUX FRONTIÈRES DU CHAMP

    /// Une forme qui dépasse d'une cachette, telle que MOI je la vois.
    [Serializable] public sealed class ShapeV { public int place, kind; public float u; }
    /// Une photo tirée : qui, quelle cachette, et ce qu'il y a dessus (0 rien, 1 elle, 2 un cerf, 3 un ours, 4 un lapin).
    [Serializable] public sealed class PhotoV { public int seat, place, kind; }

    [Serializable]
    public sealed class ChampV
    {
        public string roles = "";                              // pour chaque siège : « 1 » il tient l'appareil, « 0 » il voit
        public List<ShapeV> shapes = new List<ShapeV>();       // ce que je vois dépasser ; toujours vide quand j'ai l'appareil
        public List<PhotoV> photos = new List<PhotoV>();
        public int film, good, need;
        public float flash;                                    // 0 à 1 : mon flash se recharge
        public int prints = -1; public float printsU;          // ses traces : là où elle était, pour tout le monde, une fois qu'elle est partie
        public float swap;                                     // 0 à 1 : on échange les rôles, la nuit attend
        public int stamp;                                      // monte à chaque photo
    }

    /// Aux Frontières du Champ. Une chose se cache dans un champ, la nuit : ni cornes, ni oreilles, elle marche debout. À chaque fois, trois formes
    /// dépassent de trois cachettes, et une seule est elle. La moitié de la table les voit mais n'a pas d'appareil ; l'autre moitié tient l'appareil et
    /// ne voit rien. Les témoins crient une cachette, les photographes la prennent. Deux témoins de bonne foi ne voient pas toujours la même chose.
    /// Quand elle est partie, ses traces disent à tous où elle était. La pellicule est comptée. À mi-temps, on échange. Geste : 0 à 9, la cachette
    /// (la crier quand on voit, la photographier quand on a l'appareil).
    public sealed class LiveChamp : LiveGame
    {
        public static float Seconds = 56f, FirstStay = 4.3f, LastStay = 3.3f, Recharge = 2.6f, SwapPause = 2.6f, PrintsTime = 1.7f, Grace = 0.35f;
        public const int Places = 10, Film = 14, She = 1;
        public static readonly string[] Spots = { "LA GRANGE", "LE SILO", "LA CABANE", "LA MEULE", "LA VACHE DE GAUCHE", "LE PUITS", "LES ÉPOUVANTAILS", "LA VACHE DU MILIEU", "LE CAMION", "LA VACHE DE DROITE" };
        public static readonly string[] Shouts = { "LA GRANGE !", "LE SILO !", "LA CABANE !", "LA MEULE !", "LA VACHE DE GAUCHE !", "LE PUITS !", "LES ÉPOUVANTAILS !", "LA VACHE DU MILIEU !", "LE CAMION !", "LA VACHE DE DROITE !" };

        private sealed class Wave { public float At, Stay; public int[] Place, Kind; public float[] Late; public bool[] Gone = new bool[3]; public int Fooled = -1; public float End => At + Late.Max() + Stay; }

        public override float Length => Seconds;
        private int[] _order = new int[0], _wrong = new int[0], _said = new int[0];
        private float[] _saidAt = new float[0], _flash = new float[0];
        private readonly List<PhotoV> _photos = new List<PhotoV>();
        private Wave _wave;
        private int _phase, _waves, _last = -1, _prints = -1;
        private float _nextAt = 1.2f, _swapAt = -100f, _printsAt = -100f;
        private float[] _botAt = new float[0]; private int[] _botPlace = new int[0], _botWave = new int[0];

        public int Need => N >= 4 ? 7 : 5;
        public int NeedHalf => (Need + 1) / 2;
        public int Good => _photos.Count(p => p.kind == She);
        public int FilmLeft => Film - _photos.Count;
        /// À quatre, deux moitiés qui échangent une fois ; à trois, chacun a l'appareil à son tour.
        public int Phases => N == 3 ? 3 : 2;
        /// Pour les essais : où elle est (-1 : nulle part), et qui la voit au mauvais endroit (-1 : personne).
        public int SheIsAt => _wave != null && !_wave.Gone[0] && T >= _wave.At + _wave.Late[0] ? _wave.Place[0] : -1;
        public int Fooled => _wave != null ? _wave.Fooled : -1;

        /// Ce siège tient-il l'appareil en ce moment ?
        public bool Shooter(int seat)
        {
            int k = Array.IndexOf(_order, seat);
            return N == 1 || (N == 3 ? k == _phase : (k < N / 2) == (_phase == 1));
        }

        protected override void Setup()
        {
            List<int> o = Enumerable.Range(0, N).ToList(); R.Shuffle(o); _order = o.ToArray();
            _wrong = new int[N]; _said = Enumerable.Repeat(-1, N).ToArray(); _saidAt = Enumerable.Repeat(-100f, N).ToArray(); _flash = Enumerable.Repeat(-100f, N).ToArray();
            _botAt = Enumerable.Repeat(1e9f, N).ToArray(); _botPlace = new int[N]; _botWave = new int[N];
        }

        private void Rise()
        {
            List<int> p = Enumerable.Range(0, Places).Where(k => k != _last).ToList(), decoys = new List<int> { 2, 3, 4 }; R.Shuffle(p); R.Shuffle(decoys);
            float u = Clamp(T / Length, 0f, 1f);
            _wave = new Wave { At = T, Stay = FirstStay + (LastStay - FirstStay) * u, Place = p.Take(3).ToArray(), Kind = new[] { She, decoys[0], decoys[1] }, Late = new[] { F(0f, 0.6f), F(0f, 0.6f), F(0f, 0.6f) } };
            _last = _wave.Place[0]; _waves++;
            // une fois sur trois, un témoin de bonne foi la voit ailleurs ; jamais la première fois, et jamais le possédé
            List<int> see = Enumerable.Range(0, N).Where(s => !Shooter(s)).ToList(), can = see.Where(s => s != Possessed).ToList();
            if (_waves > 1 && see.Count > 1 && can.Count > 0 && R.Next(3) == 0) _wave.Fooled = can[R.Next(can.Count)];
        }

        private void Leave()
        {
            _prints = _wave.Place[0]; _printsAt = T;
            foreach (int s in Enumerable.Range(0, N)) if (!Shooter(s) && _saidAt[s] >= _wave.At && _said[s] != _wave.Place[0]) _wrong[s]++;
            _wave = null; _nextAt = T + F(1.1f, 1.7f);
        }

        protected override void Tick(float dt)
        {
            float part = Length / Phases; int ph = Math.Min(Phases - 1, (int)(T / part));
            if (ph != _phase) { _phase = ph; _wave = null; _swapAt = T; _nextAt = T + SwapPause; for (int s = 0; s < N; s++) { _flash[s] = _saidAt[s] = -100f; _botAt[s] = 1e9f; } return; }
            if (_wave != null && (_wave.Gone[0] || T >= _wave.End)) Leave();
            else if (_wave == null && T >= _nextAt && T < (ph + 1) * part - 2.4f) Rise();
        }

        protected override void Act(int seat, LiveInput i)
        {
            if (i.act >= Places || T < _swapAt + 0.9f) return;
            if (!Shooter(seat)) { if (Bark(seat, Shouts[i.act])) { _said[seat] = i.act; _saidAt[seat] = T; } return; }
            if (FilmLeft <= 0 || T - _flash[seat] < Recharge) return;
            _flash[seat] = T; int kind = 0;
            if (_wave != null) for (int k = 0; k < 3; k++) if (!_wave.Gone[k] && _wave.Place[k] == i.act && T >= _wave.At + _wave.Late[k] && T <= _wave.At + _wave.Late[k] + _wave.Stay + Grace) { kind = _wave.Kind[k]; _wave.Gone[k] = true; }
            _photos.Add(new PhotoV { seat = seat, place = i.act, kind = kind });
            if (kind == She) Leave();
            if (Good >= Need || FilmLeft <= 0) Finish();
        }

        /// N : les bonnes photos. M : les autres.
        public override LiveResult Result => new LiveResult { Level = Good >= Need ? 2 : Good >= NeedHalf ? 1 : 0, N = Good, M = _photos.Count - Good };

        protected override void Fill(LiveV v, int seat)
        {
            ChampV c = v.champ; bool shoot = Shooter(seat);
            for (int s = 0; s < N; s++) c.roles += Shooter(s) ? '1' : '0';
            if (!shoot && _wave != null)
                for (int k = 0; k < 3; k++)
                {
                    float u = (T - _wave.At - _wave.Late[k]) / _wave.Stay; if (_wave.Gone[k] || u < 0f || u > 1f) continue;
                    int kind = _wave.Fooled == seat && k < 2 ? _wave.Kind[1 - k] : _wave.Kind[k];
                    c.shapes.Add(new ShapeV { place = _wave.Place[k], kind = kind, u = u });
                }
            c.photos.AddRange(_photos); c.film = FilmLeft; c.good = Good; c.need = Need; c.stamp = _photos.Count;
            c.flash = shoot ? Clamp(1f - (T - _flash[seat]) / Recharge, 0f, 1f) : 0f;
            if (T - _printsAt < PrintsTime) { c.prints = _prints; c.printsU = Clamp((T - _printsAt) / PrintsTime, 0f, 1f); }
            c.swap = Clamp(1f - (T - _swapAt) / SwapPause, 0f, 1f);
        }

        /// Un témoin loyal crie ce qu'il voit et se trompe de forme une fois sur douze ; le possédé montre un leurre une fois sur deux. Les photographes
        /// se partagent les cachettes criées, en croyant d'abord le témoin qui s'est le moins trompé ; le possédé vise à côté, ou trop tard.
        protected override LiveInput BotHand(int seat, float dt)
        {
            var hand = new LiveInput(960f, 700f); if (T < _swapAt + 1f || _wave == null) return hand;
            bool bad = seat == Possessed;
            if (!Shooter(seat))
            {
                if (_botWave[seat] != _waves)
                {
                    _botWave[seat] = _waves; int real = _wave.Fooled == seat ? 1 : 0, pick = bad ? (R.Next(2) == 0 ? 1 + R.Next(2) : 0) : R.Next(12) == 0 ? 2 : real;
                    _botAt[seat] = _wave.At + _wave.Late[pick] + F(1.1f, 2.2f); _botPlace[seat] = _wave.Place[pick];
                }
                if (T >= _botAt[seat]) { _botAt[seat] = 1e9f; hand.act = _botPlace[seat]; }
                return hand;
            }
            if (T >= _botAt[seat]) { _botAt[seat] = 1e9f; if (FilmLeft > 0) hand.act = _botPlace[seat]; return hand; }
            if (_botWave[seat] == _waves) return hand;
            // les cachettes criées depuis qu'elles dépassent, la parole la plus sûre d'abord
            List<int> told = Enumerable.Range(0, N).Where(s => !Shooter(s) && _saidAt[s] >= _wave.At).OrderBy(s => _wrong[s]).ThenBy(s => _saidAt[s]).Select(s => _said[s]).Distinct().ToList();
            List<int> crew = Enumerable.Range(0, N).Where(Shooter).ToList(); int me = crew.IndexOf(seat), turn = (_waves + me) % crew.Count;
            if (turn >= told.Count || T - _flash[seat] < Recharge) return hand;
            _botWave[seat] = _waves; int aim = told[turn], roll = R.Next(100); float wait = F(0.8f, 1.5f);
            if (bad) { if (roll < 35) wait += 3f; else if (roll < 60) aim = (aim + 1 + R.Next(Places - 1)) % Places; }
            _botAt[seat] = T + wait; _botPlace[seat] = aim;
            return hand;
        }
    }
}
