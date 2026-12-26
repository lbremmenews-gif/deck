using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Deck.Authority
{
    /// <summary>
    /// Le Lecteur : la voix off. C'est l'hôte qui décide s'il parle et quelle réplique il dit,
    /// pour que les quatre joueurs entendent la même au même moment (règles : Docs/VOIX_OFF.md, section 3).
    /// Il ne reçoit que des occasions publiques (lignes « voix_off » du déroulé) : il ne peut donc rien trahir.
    /// </summary>
    public sealed class Lecteur
    {
        public sealed class Spoken { public string id; public string text; public double seconds; public int priority; }

        /// <summary>2 = souvent, 1 = parfois (chances divisées par deux), 0 = jamais.</summary>
        public int Frequency = 2;
        /// <summary>Temps de repos entre deux piques de priorité 1, en secondes.</summary>
        public double Rest = 40.0;

        private readonly Dictionary<string, LecteurTable.Trigger> _byId = new Dictionary<string, LecteurTable.Trigger>();
        private readonly Dictionary<string, List<int>> _left = new Dictionary<string, List<int>>();
        private readonly Random _rng;
        private readonly int _players;
        /// <summary>L'heure, en secondes ; les essais donnent la leur.</summary>
        public Func<double> Clock;
        private double _busyUntil = -1, _lastEnd = -1000;
        private int _lastRoundMark = int.MinValue;

        public Lecteur(int seed, int playerCount, Func<double> clock = null)
        {
            _rng = new Random(seed);
            _players = playerCount;
            if (clock == null) { Stopwatch sw = Stopwatch.StartNew(); clock = () => sw.Elapsed.TotalSeconds; }
            Clock = clock;
            foreach (LecteurTable.Trigger t in LecteurTable.All) _byId[t.id] = t;
        }

        /// <summary>
        /// Une occasion de parler. key = déclencheur (par exemple « victoire »), variant = bête concernée, ou précision (« public », « deux »),
        /// ou vide, roundMark = repère du tour de combat (une réplique au plus par tour), -1 hors combat.
        /// Rend la réplique à dire, ou null s'il se tait.
        /// </summary>
        public Spoken Trigger(string key, string variant, int roundMark)
        {
            if (Frequency <= 0 || string.IsNullOrEmpty(key)) return null;
            // les phrases propres à cette variante, une fois sur deux quand il y en a
            LecteurTable.Trigger t = null;
            if (!string.IsNullOrEmpty(variant) && _byId.TryGetValue(key + "_" + variant, out LecteurTable.Trigger own) && _rng.Next(2) == 0) t = own;
            if (t == null && !_byId.TryGetValue(key, out t)) return null;

            double now = Clock();
            if (t.priority < 3)
            {
                if (now < _busyUntil) return null;                                   // il parle déjà
                if (roundMark >= 0 && roundMark == _lastRoundMark) return null;      // une réplique par tour de combat
                if (t.priority == 1 && now < _lastEnd + Rest) return null;           // temps de repos
                int chance = Frequency == 1 ? t.chance / 2 : t.chance;
                if (_rng.Next(100) >= chance) return null;
            }

            LecteurTable.Line line = Draw(t);
            if (line == null) return null;
            double seconds = 0.8 + line.text.Length / 14.0;
            _busyUntil = now + seconds;
            _lastEnd = _busyUntil;
            if (roundMark >= 0) _lastRoundMark = roundMark;
            return new Spoken { id = line.id, text = line.text, seconds = seconds, priority = t.priority };
        }

        /// <summary>Tirage sans remise par déclencheur, remis à zéro quand tout est passé.</summary>
        private LecteurTable.Line Draw(LecteurTable.Trigger t)
        {
            if (!_left.TryGetValue(t.id, out List<int> left)) { left = new List<int>(); _left[t.id] = left; }
            if (left.Count == 0)
                for (int i = 0; i < t.lines.Length; i++)
                    if (_players >= 4 || !t.lines[i].four) left.Add(i);
            if (left.Count == 0) return null;
            int k = _rng.Next(left.Count);
            LecteurTable.Line line = t.lines[left[k]];
            left.RemoveAt(k);
            return line;
        }
    }
}
