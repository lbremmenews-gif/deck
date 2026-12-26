using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Les quatre façons de voter pendant un événement.
    /// Public : à patte levée, chaque vote est affiché avec son auteur.
    /// Secret : à bulletin secret, seul le décompte s'affiche.
    /// Designate : chacun pointe un joueur, en public ; le plus désigné paie ou reçoit.
    /// Unanimity : secret ; l'option 0 ne passe que si tout le monde la choisit.
    public enum VoteMode { Public, Secret, Designate, Unanimity }

    public sealed class VoteResult
    {
        public int Winner = -1;
        public int[] Tally;
        public bool Tie;
        public bool BrokenByPossessed;
        /// Égalité tranchée par le Chef élu au Conseil (votes à patte levée seulement) : son vote l'emporte.
        public bool BrokenByChief;
        public int BallotCount;
        public Dictionary<int, int> PublicBallots;
        public List<ArcanaEvent> Events = new List<ArcanaEvent>();
    }

    public sealed class VoteSession
    {
        public readonly VoteMode Mode;
        public readonly int Options;
        public readonly List<int> Voters;
        public readonly int Possessed;
        /// Le possédé glisse un bulletin de plus dans l'urne (votes secrets seulement). La table voit
        /// un bulletin de trop, sans savoir de qui.
        public bool ExtraBallot;
        /// En cas d'égalité, le côté du possédé l'emporte, et la table lit « Le sort décide » : personne ne doit le savoir. Le Chef passe avant.
        public bool PossessedBreaksTies;
        /// Le Chef élu au Conseil (-1 : personne). À un vote à patte levée, en cas d'égalité, c'est son vote qui l'emporte.
        public int TieBreaker = -1;

        private readonly Dictionary<int, int> _ballots = new Dictionary<int, int>();
        private int _extra = -1;
        /// Événements de confiance (VoteEvent.Spoiled) : le possédé décide en secret, pendant le vote, de gâcher la récompense
        /// si c'est lui que la table désigne. Personne d'autre ne peut poser ce choix.
        public bool Spoil { get; private set; }
        public bool SetSpoil(int player, bool spoil) { if (player != Possessed) return false; Spoil = spoil; return true; }
        /// Le bulletin d'un joueur (-1 s'il n'a pas voté). Pour le serveur seulement : un vote secret ne se montre pas.
        public int BallotOf(int player) => _ballots.TryGetValue(player, out int b) ? b : -1;

        public VoteSession(VoteMode mode, int options, IEnumerable<int> voters, int possessed)
        {
            Mode = mode; Voters = voters.ToList(); Possessed = possessed;
            Options = mode == VoteMode.Unanimity ? 2 : options;
        }

        public bool IsSecret => Mode == VoteMode.Secret || Mode == VoteMode.Unanimity;
        public bool Complete => Voters.All(v => _ballots.ContainsKey(v));
        public bool ExtraUsed => _extra >= 0;

        public bool Cast(int player, int option)
        {
            if (!Voters.Contains(player) || option < 0 || option >= Options) return false;
            if (Mode == VoteMode.Designate && !Voters.Contains(option)) return false;
            _ballots[player] = option;
            return true;
        }

        public bool CastExtra(int player, int option)
        {
            if (!ExtraBallot || !IsSecret || player != Possessed || option < 0 || option >= Options) return false;
            _extra = option;
            return true;
        }

        public VoteResult Resolve(Rng rng)
        {
            var r = new VoteResult { Tally = new int[Options] };
            foreach (KeyValuePair<int, int> b in _ballots) r.Tally[b.Value]++;
            if (_extra >= 0) r.Tally[_extra]++;
            r.BallotCount = r.Tally.Sum();
            if (!IsSecret) r.PublicBallots = new Dictionary<int, int>(_ballots);

            if (Mode == VoteMode.Unanimity)
                r.Winner = _ballots.Count == Voters.Count && _ballots.Values.All(v => v == 0) && _extra <= 0 ? 0 : 1;
            else
            {
                int max = r.Tally.Max();
                List<int> best = Enumerable.Range(0, Options).Where(i => r.Tally[i] == max).ToList();
                r.Tie = best.Count > 1;
                if (!r.Tie) r.Winner = best[0];
                // le Chef d'abord : la règle est dite à toute la table, un vote à patte levée qui la contredit dénoncerait le possédé
                else if (!IsSecret && TieBreaker >= 0 && _ballots.TryGetValue(TieBreaker, out int chief) && best.Contains(chief))
                {
                    r.Winner = chief; r.BrokenByChief = true;
                }
                else if (PossessedBreaksTies && _ballots.TryGetValue(Possessed, out int side) && best.Contains(side))
                {
                    r.Winner = side; r.BrokenByPossessed = true;
                }
                else r.Winner = best[rng.Next(best.Count)];
            }

            string tally = string.Join(" / ", r.Tally);
            if (!IsSecret)
                foreach (KeyValuePair<int, int> b in _ballots)
                    r.Events.Add(new ArcanaEvent { Kind = AEvent.Voice, Actor = b.Key, Amount = b.Value, Text = "Vote à patte levée : joueur " + b.Key + " choisit " + b.Value + "." });
            r.Events.Add(new ArcanaEvent { Kind = AEvent.Voice, Amount = r.Winner, Text = "Décompte : " + tally + ". Choix retenu : " + r.Winner + "." });
            if (IsSecret && r.BallotCount > Voters.Count)
                r.Events.Add(new ArcanaEvent { Kind = AEvent.Voice, Text = "Il y a " + r.BallotCount + " bulletins pour " + Voters.Count + " votants." });
            if (r.Tie)
                r.Events.Add(new ArcanaEvent { Kind = AEvent.Voice, Text = r.BrokenByChief ? "Égalité. Le Chef tranche." : "Égalité. Le sort décide." });   // jamais « du côté du possédé » : les votes sont publics, on lirait son camp
            return r;
        }
    }

    public sealed class TribunalResult
    {
        public int Accused = -1;
        public bool Convicted;
        public bool WasPossessed;
        public int NewPossessed = -1;
        /// Rempli par ArcanaRun.ApplyVerdict : une ligne pour un seul joueur (le nouvel hôte, s'il porte le Fez).
        public string Whisper;
        public int WhisperTo = -1;
        public int[] Tally;
        public int Abstentions;
        /// Le possédé démasqué : la relique puissante de chacun des autres (ArcanaRun.GiveUnmaskRelics), ou ses pièces s'il n'y avait plus rien.
        public readonly Dictionary<int, string> Relics = new Dictionary<int, string>();
        public readonly Dictionary<int, int> Gold = new Dictionary<int, int>();
    }

    /// Le tribunal : chacun écrit en secret un nom, ou s'abstient. Il faut plus de la moitié des
    /// votants sur le même nom pour condamner. Si le condamné est le possédé, il est délivré et
    /// Melchisédech prend une autre âme. Si c'est un innocent, la table le paie.
    public sealed class Tribunal
    {
        public readonly List<int> Voters;
        private readonly Dictionary<int, int> _ballots = new Dictionary<int, int>();

        public Tribunal(IEnumerable<int> voters) { Voters = voters.ToList(); }

        public bool Complete => Voters.All(v => _ballots.ContainsKey(v));

        /// accused = -1 pour s'abstenir. On ne peut pas voter contre soi-même.
        public bool Vote(int player, int accused)
        {
            if (!Voters.Contains(player) || accused == player) return false;
            if (accused != -1 && !Voters.Contains(accused)) return false;
            _ballots[player] = accused;
            return true;
        }

        public TribunalResult Resolve(Rng rng, int possessed)
        {
            int size = Voters.Max() + 1;
            var r = new TribunalResult { Tally = new int[size] };
            foreach (int a in _ballots.Values) { if (a >= 0) r.Tally[a]++; else r.Abstentions++; }
            r.Abstentions += Voters.Count - _ballots.Count;
            int max = r.Tally.Max();
            if (max * 2 > Voters.Count && r.Tally.Count(t => t == max) == 1)
            {
                r.Accused = Array.IndexOf(r.Tally, max);
                r.Convicted = true;
                r.WasPossessed = r.Accused == possessed;
                if (r.WasPossessed)
                {
                    List<int> others = Voters.Where(v => v != possessed).ToList();
                    r.NewPossessed = others.Count > 0 ? others[rng.Next(others.Count)] : -1;
                }
            }
            return r;
        }
    }
}
