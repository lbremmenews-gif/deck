using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules
{
    public enum Winner { None, Allies, Traitor }

    public sealed class TraitorTerm
    {
        public int PlayerId;
        public int FromChapter;
        public int ToChapter;
        public bool Unmasked;
    }

    public sealed class Game
    {
        public const int CorruptionThreshold = 10;
        public const int CorruptionWhenNotUnmasked = 2;
        public const int CorruptionPerInnocentVote = 1;
        public const int ObjectivesPerChapter = 2;
        public const int BossLongFightRounds = 6;

        private readonly Catalog _catalog;
        private readonly Rng _rng;
        private readonly HashSet<int> _formerTraitors = new HashSet<int>();
        private readonly HashSet<string> _completed = new HashSet<string>();
        private readonly List<int> _powersPerCombat = new List<int>();
        private readonly Dictionary<int, int> _healing = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _curses = new Dictionary<int, int>();
        private readonly Dictionary<int, CampPick> _lastCamp = new Dictionary<int, CampPick>();
        private bool _watchedThisChapter;

        public readonly Run Run;
        public readonly HashSet<int> Repentis = new HashSet<int>();
        public readonly List<ObjectiveDef> ActiveObjectives = new List<ObjectiveDef>();
        public readonly Dictionary<int, int> Votes = new Dictionary<int, int>();
        public readonly List<TraitorTerm> Terms = new List<TraitorTerm>();
        public readonly List<string> Report = new List<string>();

        public int TraitorPlayerId { get; private set; } = -1;
        public int Corruption { get; private set; }
        public Winner Winner { get; private set; } = Winner.None;
        public int ForcedTraitor = -1;

        public Game(Catalog catalog, ulong seed, IEnumerable<PlayerSetup> players)
        {
            _catalog = catalog;
            _rng = new Rng(seed ^ 0x5DEECE66DUL);
            Run = new Run(catalog, seed, players)
            {
                SaboteurCheck = p => p == TraitorPlayerId,
                RunStarting = DrawFirstTraitor,
                ChapterStarting = StartChapter,
                CombatConfiguring = ConfigureCombat,
                CombatEnded = EndCombat,
                Watching = GiveClue,
                CampResolved = RecordCamp,
                ChapterCompleted = EndChapter,
                RunFinished = FinishGame
            };
        }

        public bool IsTraitor(int playerId) => playerId == TraitorPlayerId;
        public IEnumerable<int> PlayerIds => Run.Heroes.Select(h => h.PlayerId);
        public string NameOf(int playerId) => Run.ClassName(Run.HeroOf(playerId));

        public Result Start() => Run.Start();

        public Result Play(int playerId, int cardInstanceId, int targetId = -1) => AfterAction(Run.Play(playerId, cardInstanceId, targetId));

        public Result EndTurn(int playerId) => AfterAction(Run.EndTurn(playerId));

        public Result ForceEndPlayerTurn() => AfterAction(Run.ForceEndPlayerTurn());

        public Result ChooseReward(int playerId, string cardId, string replacedCardId = null) => Run.ChooseReward(playerId, cardId, replacedCardId);

        public Result ChooseRewardUpgrade(int playerId, string deckCardId) => Run.ChooseRewardUpgrade(playerId, deckCardId);

        public Result ChoosePath(int playerId, int optionIndex) => Run.ChoosePath(playerId, optionIndex);

        public Result ChooseEventOption(int playerId, int optionIndex) => Run.ChooseEventOption(playerId, optionIndex);

        public Result ChooseCamp(int playerId, CampChoice choice, string forgeCardId = null) => Run.ChooseCamp(playerId, choice, forgeCardId);

        public Result UsePower(int playerId, ShadowKind kind, int targetId, int monsterId = -1)
        {
            if (Run.Phase != RunPhase.Combat) return Result.Fail("Aucun combat en cours.");
            return Run.Combat.UsePower(playerId, kind, targetId, monsterId);
        }

        public Result Vote(int playerId, int suspectId)
        {
            if (Run.Phase != RunPhase.Vote) return Result.Fail("Ce n'est pas le moment de voter.");
            if (Run.HeroOf(playerId) == null || Run.HeroOf(suspectId) == null) return Result.Fail("Joueur inconnu.");
            if (playerId == suspectId) return Result.Fail("Tu ne peux pas voter pour toi.");
            if (Votes.ContainsKey(playerId)) return Result.Fail("Tu as déjà voté.");
            Votes[playerId] = suspectId;
            Run.Emit(EventKind.VoteCast, playerId, 0, NameOf(playerId) + " a voté.");
            if (Votes.Count == Run.Heroes.Count) ResolveVote();
            return Run.TakePending();
        }

        private Result AfterAction(Result r)
        {
            if (!r.Ok) return r;
            if (Run.Phase == RunPhase.Combat) CheckLiveObjectives(Run.Combat);
            return MergePending(r);
        }

        private Result MergePending(Result r)
        {
            Result extra = Run.TakePending();
            r.Events.AddRange(extra.Events);
            return r;
        }

        private void DrawFirstTraitor()
        {
            List<int> ids = PlayerIds.ToList();
            int traitor = ForcedTraitor >= 0 && ids.Contains(ForcedTraitor) ? ForcedTraitor : _rng.Pick(ids);
            SetTraitor(traitor, 0, true);
        }

        private void SetTraitor(int playerId, int chapter, bool first)
        {
            TraitorPlayerId = playerId;
            if (playerId < 0) return;
            _formerTraitors.Add(playerId);
            Terms.Add(new TraitorTerm { PlayerId = playerId, FromChapter = chapter + 1, ToChapter = chapter + 1 });
            foreach (int id in PlayerIds)
            {
                if (Repentis.Contains(id)) continue;
                string text = id == playerId
                    ? (first ? "Tu es le traître. Fais perdre ton équipe sans te faire démasquer." : "Tu es le nouveau traître. Personne ne le sait.")
                    : (first ? "Tu es loyal. Un traître se cache parmi vous." : "Tu restes loyal. Un nouveau traître a été tiré.");
                Run.Emit(EventKind.RoleRevealed, id, id == playerId ? 1 : 0, text, Visibility.Private, id);
            }
            Run.Emit(EventKind.RoleRevealed, playerId, 1, "Le traître est " + NameOf(playerId) + ".", Visibility.HostOnly);
        }

        private void StartChapter()
        {
            _completed.Clear();
            _powersPerCombat.Clear();
            _healing.Clear();
            _curses.Clear();
            _watchedThisChapter = false;
            Votes.Clear();
            DrawObjectives();
        }

        private void DrawObjectives()
        {
            ActiveObjectives.Clear();
            if (TraitorPlayerId < 0) return;
            List<ObjectiveDef> pool = new List<ObjectiveDef>(_catalog.Objectives);
            _rng.Shuffle(pool);
            ActiveObjectives.AddRange(pool.Take(ObjectivesPerChapter));
            foreach (ObjectiveDef o in ActiveObjectives)
                Run.Emit(EventKind.ObjectiveAssigned, TraitorPlayerId, o.Points, "Objectif secret : " + o.Text + " (" + o.Points + " corruption).", Visibility.Private, TraitorPlayerId);
        }

        private void ConfigureCombat(Combat combat)
        {
            combat.TraitorPlayerId = TraitorPlayerId;
            combat.TraitorCharges = TraitorPlayerId >= 0 ? Combat.TraitorChargesPerCombat : 0;
        }

        private void EndCombat(Combat combat)
        {
            _powersPerCombat.Add(combat.ShadowHistory.Count(a => a.FromTraitor));
            foreach (Hero hero in combat.Heroes)
            {
                _healing[hero.PlayerId] = (_healing.TryGetValue(hero.PlayerId, out int h) ? h : 0) + hero.HealingReceived;
                _curses[hero.PlayerId] = (_curses.TryGetValue(hero.PlayerId, out int c) ? c : 0) + hero.CursesReceived;
            }
            foreach (ShadowAction a in combat.ShadowHistory.Where(a => a.FromTraitor))
                Report.Add("Chapitre " + (Run.ChapterIndex + 1) + ", combat " + _powersPerCombat.Count + ", tour " + a.Round + " : "
                           + NameOf(a.TraitorPlayerId) + " utilise " + Combat.PowerName(a.Kind) + " (" + a.Outcome + ").");
            CheckLiveObjectives(combat);
            if (Run.Node.Kind == NodeKind.Boss && combat.Phase == Phase.Victory && combat.Round > BossLongFightRounds)
                Complete(ObjectiveKind.BossLongFight);
            if (combat.Creatures.Any(c => c.DiedRound >= 0 && c.DiedRound == c.SummonedRound))
                Complete(ObjectiveKind.CreatureDiesSameTurn);
        }

        private void CheckLiveObjectives(Combat combat)
        {
            if (combat == null || TraitorPlayerId < 0) return;
            if (combat.Heroes.Any(h => h.Downed && h.PlayerId != TraitorPlayerId)) Complete(ObjectiveKind.AllyDowned);
        }

        private void RecordCamp()
        {
            _lastCamp.Clear();
            foreach (var pick in Run.CampPicks) _lastCamp[pick.Key] = pick.Value;
            if (Run.CampPicks.Values.Any(p => p.Choice == CampChoice.Veille)) _watchedThisChapter = true;
            foreach (var pick in Run.CampPicks.Where(p => p.Value.Choice == CampChoice.Souiller || p.Value.Choice == CampChoice.Etouffer))
                Report.Add("Chapitre " + (Run.ChapterIndex + 1) + ", camp : " + NameOf(pick.Key) + " choisit " + Run.CampLabelOf(pick.Value.Choice) + ".");
        }

        private void GiveClue(HeroState watcher)
        {
            var clues = new List<string>();
            if (TraitorPlayerId >= 0)
            {
                List<int> innocents = PlayerIds.Where(id => id != TraitorPlayerId && id != watcher.PlayerId).ToList();
                if (innocents.Count > 0) clues.Add("Le traître n'est pas le " + NameOf(_rng.Pick(innocents)) + ".");
            }
            if (_powersPerCombat.Count > 0)
            {
                int k = _rng.Next(_powersPerCombat.Count);
                int n = _powersPerCombat[k];
                clues.Add(n == 0
                    ? "Aucun pouvoir maudit n'a été utilisé au combat " + (k + 1) + " de ce chapitre."
                    : n + (n > 1 ? " pouvoirs maudits ont été utilisés" : " pouvoir maudit a été utilisé") + " au combat " + (k + 1) + " de ce chapitre.");
            }
            List<int> others = Run.CampPicks.Keys.Where(id => id != watcher.PlayerId).ToList();
            if (others.Count > 0)
            {
                int id = _rng.Pick(others);
                clues.Add("Le " + NameOf(id) + " a choisi " + Run.CampLabelOf(Run.CampPicks[id].Choice) + " à ce camp.");
            }
            string clue = clues.Count == 0 ? "La nuit reste muette." : _rng.Pick(clues);
            Run.Emit(EventKind.Clue, watcher.PlayerId, 0, "Indice : " + clue, Visibility.Private, watcher.PlayerId);
            Run.Emit(EventKind.Clue, watcher.PlayerId, 0, NameOf(watcher.PlayerId) + " reçoit l'indice : " + clue, Visibility.HostOnly);
        }

        private void EndChapter()
        {
            if (TraitorPlayerId >= 0)
            {
                int total = Run.Heroes.Sum(h => h.Hp);
                int max = Run.Heroes.Sum(h => h.MaxHp);
                if (total * 2 < max) Complete(ObjectiveKind.TeamUnderHalf);
                if (_curses.Any(kv => kv.Key != TraitorPlayerId && kv.Value >= 2)) Complete(ObjectiveKind.AllyTwoCurses);
                if (!_watchedThisChapter) Complete(ObjectiveKind.NobodyWatches);
                int traitorHealing = _healing.TryGetValue(TraitorPlayerId, out int th) ? th : 0;
                if (traitorHealing > 0 && _healing.Where(kv => kv.Key != TraitorPlayerId).All(kv => kv.Value < traitorHealing)) Complete(ObjectiveKind.TraitorMostHealed);
            }
            if (Over) return;
            if (TraitorPlayerId < 0)
            {
                Run.ContinueAfterChapter();
                return;
            }
            Votes.Clear();
            Run.SetPhase(RunPhase.Vote);
            Run.Emit(EventKind.VoteStarted, -1, 0, "Fin du chapitre " + (Run.ChapterIndex + 1) + " : discutez, puis votez pour désigner le traître.");
        }

        private void ResolveVote()
        {
            var lines = Votes.OrderBy(v => v.Key).Select(v => NameOf(v.Key) + " → " + NameOf(v.Value));
            Run.Emit(EventKind.VoteRevealed, -1, 0, "Votes : " + string.Join(", ", lines) + ".");
            Report.Add("Vote du chapitre " + (Run.ChapterIndex + 1) + " : " + string.Join(", ", lines) + ".");

            int traitor = TraitorPlayerId;
            var accusers = PlayerIds.Where(id => id != traitor).ToList();
            bool unmasked = accusers.All(id => Votes.TryGetValue(id, out int v) && v == traitor);
            int innocentVotes = Votes.Count(v => v.Value != traitor);
            bool innocentTwice = Votes.GroupBy(v => v.Value).Any(g => g.Key != traitor && g.Count() >= 2);

            int gain = innocentVotes * CorruptionPerInnocentVote + (unmasked ? 0 : CorruptionWhenNotUnmasked);
            if (innocentTwice) Complete(ObjectiveKind.InnocentTwoVotes);
            if (Over) return;
            if (gain > 0) AddCorruption(gain, innocentVotes + " voix sur des innocents" + (unmasked ? "" : ", traître non démasqué"));
            if (Over) return;

            Terms.Last().ToChapter = Run.ChapterIndex + 1;
            if (unmasked)
            {
                Terms.Last().Unmasked = true;
                Repentis.Add(traitor);
                Run.Emit(EventKind.Unmasked, traitor, 0, "Démasqué ! Le " + NameOf(traitor) + " était le traître. Il devient repenti et rejoint les alliés.");
                List<int> candidates = PlayerIds.Where(id => !_formerTraitors.Contains(id)).ToList();
                if (candidates.Count == 0)
                {
                    TraitorPlayerId = -1;
                    Run.Emit(EventKind.RoleRevealed, -1, 0, "Plus aucun traître ne peut être tiré.");
                }
                else SetTraitor(_rng.Pick(candidates), Run.ChapterIndex + 1, false);
            }
            else
            {
                Run.Emit(EventKind.VoteRevealed, -1, 0, "Le traître n'a pas été démasqué.");
            }
            Run.ContinueAfterChapter();
        }

        private void Complete(ObjectiveKind kind)
        {
            if (Over || TraitorPlayerId < 0) return;
            ObjectiveDef o = ActiveObjectives.FirstOrDefault(x => x.Kind == kind);
            if (o == null || _completed.Contains(o.Id)) return;
            _completed.Add(o.Id);
            Run.Emit(EventKind.ObjectiveCompleted, TraitorPlayerId, o.Points, "Objectif réussi : " + o.Text + ".", Visibility.Private, TraitorPlayerId);
            Report.Add("Chapitre " + (Run.ChapterIndex + 1) + " : " + NameOf(TraitorPlayerId) + " réussit l'objectif « " + o.Text + " » (+" + o.Points + ").");
            AddCorruption(o.Points, "objectif " + o.Id);
        }

        private void AddCorruption(int amount, string reason)
        {
            Corruption += amount;
            Run.Emit(EventKind.CorruptionChanged, -1, Corruption, "La corruption monte : " + Corruption + " / " + CorruptionThreshold + ".");
            Run.Emit(EventKind.CorruptionChanged, -1, amount, "+" + amount + " corruption (" + reason + ").", Visibility.HostOnly);
            if (Corruption >= CorruptionThreshold) Run.Lose("La corruption atteint " + CorruptionThreshold + " : le traître gagne.");
        }

        private bool Over => Run.Over;

        private void FinishGame()
        {
            Winner = Run.Phase == RunPhase.Victory ? Winner.Allies : Winner.Traitor;
            if (Terms.Count > 0) Terms.Last().ToChapter = System.Math.Max(Terms.Last().ToChapter, Run.ChapterIndex + 1);
            Run.Emit(EventKind.RunWon, -1, 0, Winner == Winner.Allies ? "Les alliés gagnent." : "Le traître gagne.");
            foreach (TraitorTerm t in Terms)
                Run.Emit(EventKind.RoleRevealed, t.PlayerId, 1, "Révélation : le " + NameOf(t.PlayerId) + " était le traître du chapitre " + t.FromChapter
                    + (t.ToChapter > t.FromChapter ? " au chapitre " + t.ToChapter : "") + (t.Unmasked ? ", démasqué" : ", jamais démasqué") + ".");
            foreach (string line in Report) Run.Emit(EventKind.Sabotage, -1, 0, "Révélation : " + line);
            Run.Emit(EventKind.CorruptionChanged, -1, Corruption, "Corruption finale : " + Corruption + " / " + CorruptionThreshold + ".");
        }
    }
}
