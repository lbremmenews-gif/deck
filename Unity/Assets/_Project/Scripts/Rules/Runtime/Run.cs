using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules
{
    public enum RunPhase { NotStarted, Combat, Reward, Camp, Vote, PathChoice, Event, Victory, Defeat }

    public enum CampChoice { Repos, Forge, Veille, Souiller, Etouffer }

    public sealed class CampPick
    {
        public CampChoice Choice;
        public string ForgeCardId;
    }

    public sealed partial class Run
    {
        public const int RewardChoices = 3;
        public const int RestHealPercent = 30;

        private readonly Catalog _catalog;
        private readonly Rng _rng;
        private readonly List<GameEvent> _pending = new List<GameEvent>();

        public readonly List<HeroState> Heroes = new List<HeroState>();
        public readonly List<GameEvent> Log = new List<GameEvent>();
        public readonly Dictionary<int, List<string>> RewardOffers = new Dictionary<int, List<string>>();
        public readonly Dictionary<int, CampPick> CampPicks = new Dictionary<int, CampPick>();

        public RunPhase Phase { get; private set; } = RunPhase.NotStarted;
        public int ChapterIndex { get; private set; }
        public int NodeIndex { get; private set; }
        public Combat Combat { get; private set; }
        public Catalog Catalog => _catalog;
        public Rng Rng => _rng;

        public ChapterDef Chapter => _catalog.Chapters[ChapterIndex];
        public NodeDef Node => _map[NodeIndex][_position].Def;

        public Run(Catalog catalog, ulong seed, IEnumerable<PlayerSetup> players)
        {
            _catalog = catalog;
            _rng = new Rng(seed);
            foreach (PlayerSetup p in players)
            {
                ClassDef cls = catalog.Classes[p.ClassId];
                var hero = new HeroState { PlayerId = p.PlayerId, ClassId = p.ClassId, Hp = cls.MaxHp, MaxHp = cls.MaxHp };
                hero.Deck.AddRange(cls.StarterDeck);
                Heroes.Add(hero);
            }
        }

        public HeroState HeroOf(int playerId) => Heroes.FirstOrDefault(h => h.PlayerId == playerId);

        public Result Start()
        {
            if (Phase != RunPhase.NotStarted) return Result.Fail("La partie a déjà commencé.");
            if (Heroes.Count == 0) return Result.Fail("Aucun joueur.");
            if (Heroes.Select(h => h.ClassId).Distinct().Count() != Heroes.Count) return Result.Fail("Deux joueurs ont la même classe.");
            OnRunStarting();
            EnterChapter(0);
            return Flush();
        }

        public Result Play(int playerId, int cardInstanceId, int targetId = -1)
        {
            if (Phase != RunPhase.Combat) return Result.Fail("Aucun combat en cours.");
            Result r = Combat.Play(playerId, cardInstanceId, targetId);
            return AfterCombatAction(r);
        }

        public Result EndTurn(int playerId)
        {
            if (Phase != RunPhase.Combat) return Result.Fail("Aucun combat en cours.");
            Result r = Combat.EndTurn(playerId);
            return AfterCombatAction(r);
        }

        public Result ForceEndPlayerTurn()
        {
            if (Phase != RunPhase.Combat) return Result.Fail("Aucun combat en cours.");
            return AfterCombatAction(Combat.ForceEndPlayerTurn());
        }

        public Result ChooseReward(int playerId, string cardId, string replacedCardId = null)
        {
            if (Phase != RunPhase.Reward) return Result.Fail("Pas de récompense à choisir.");
            if (!RewardOffers.TryGetValue(playerId, out List<string> offer)) return Result.Fail("Tu as déjà choisi.");
            if (cardId != null && !offer.Contains(cardId)) return Result.Fail("Cette carte n'est pas proposée.");
            HeroState hero = HeroOf(playerId);
            if (cardId != null && _catalog.FixedHand && !IsReplaceable(hero, replacedCardId)) return Result.Fail("Choisis la carte de ton deck à remplacer.");
            RewardOffers.Remove(playerId);
            if (cardId != null)
            {
                if (_catalog.FixedHand)
                {
                    hero.Deck[hero.Deck.IndexOf(replacedCardId)] = cardId;
                    Emit(EventKind.RewardTaken, playerId, 0, ClassName(hero) + " remplace " + _catalog.Card(replacedCardId).Name + " par " + _catalog.Card(cardId).Name + ".", Visibility.Private, playerId);
                }
                else
                {
                    hero.Deck.Add(cardId);
                    Emit(EventKind.RewardTaken, playerId, 0, ClassName(hero) + " ajoute " + _catalog.Card(cardId).Name + " à son deck.", Visibility.Private, playerId);
                }
            }
            if (RewardOffers.Count == 0) AdvanceNode();
            return Flush();
        }

        public Result ChooseRewardUpgrade(int playerId, string deckCardId)
        {
            if (Phase != RunPhase.Reward) return Result.Fail("Pas de récompense à choisir.");
            if (!RewardOffers.ContainsKey(playerId)) return Result.Fail("Tu as déjà choisi.");
            HeroState hero = HeroOf(playerId);
            if (!IsReplaceable(hero, deckCardId) || Upgrades.IsUpgraded(deckCardId)) return Result.Fail("Choisis une carte non améliorée de ton deck.");
            RewardOffers.Remove(playerId);
            hero.Deck[hero.Deck.IndexOf(deckCardId)] = deckCardId + Upgrades.Suffix;
            Emit(EventKind.RewardTaken, playerId, 0, _catalog.Card(deckCardId).Name + " est améliorée.", Visibility.Private, playerId);
            if (RewardOffers.Count == 0) AdvanceNode();
            return Flush();
        }

        public bool IsReplaceable(HeroState hero, string deckCardId)
        {
            return deckCardId != null && hero.Deck.Contains(deckCardId) && _catalog.Card(deckCardId).Type != CardType.Curse;
        }

        public Result ChooseCamp(int playerId, CampChoice choice, string forgeCardId = null)
        {
            if (Phase != RunPhase.Camp) return Result.Fail("Ce n'est pas le moment du camp.");
            HeroState hero = HeroOf(playerId);
            if (hero == null) return Result.Fail("Joueur inconnu.");
            if (CampPicks.ContainsKey(playerId)) return Result.Fail("Tu as déjà choisi.");
            if (!CanChooseCamp(playerId, choice)) return Result.Fail("Ce choix n'est pas possible pour toi.");
            if (choice == CampChoice.Forge && (forgeCardId == null || !hero.Deck.Contains(forgeCardId) || Upgrades.IsUpgraded(forgeCardId)))
                return Result.Fail("Choisis une carte non améliorée de ton deck, ou une malédiction à retirer.");
            CampPicks[playerId] = new CampPick { Choice = choice, ForgeCardId = forgeCardId };
            Emit(EventKind.CampChosen, playerId, 0, ClassName(hero) + " a fait son choix.");
            if (CampPicks.Count == Heroes.Count) ResolveCamp();
            return Flush();
        }

        public bool CanChooseCamp(int playerId, CampChoice choice)
        {
            if (choice == CampChoice.Souiller || choice == CampChoice.Etouffer) return IsSaboteur(playerId);
            return true;
        }

        public string ClassName(HeroState hero) => _catalog.Classes[hero.ClassId].Name;

        private void EnterChapter(int index)
        {
            ChapterIndex = index;
            NodeIndex = 0;
            BuildMap();
            Emit(EventKind.ChapterStarted, -1, index + 1, "Chapitre " + (index + 1) + " : " + Chapter.Name + ".");
            OnChapterStarting();
            EnterNode();
        }

        private void EnterNode()
        {
            NodeDef node = Node;
            if (node.Kind == NodeKind.Camp)
            {
                Phase = RunPhase.Camp;
                CampPicks.Clear();
                Emit(EventKind.CampStarted, -1, 0, "L'équipe arrive au camp. Chacun choisit en secret.");
                return;
            }
            if (node.Kind == NodeKind.Event)
            {
                StartEvent(_map[NodeIndex][_position].EventId);
                return;
            }
            Phase = RunPhase.Combat;
            Combat = new Combat(_catalog, _rng.NextULong()) { StrengthPercent = Chapter.StrengthPercent };
            foreach (HeroState hero in Heroes) Combat.AddHero(hero);
            ConfigureCombat(Combat);
            Collect(Combat.Start(node.EncounterId));
        }

        private Result AfterCombatAction(Result r)
        {
            if (!r.Ok) return r;
            Collect(r);
            if (Combat.Over) EndCombat();
            return Flush();
        }

        public bool Over => Phase == RunPhase.Victory || Phase == RunPhase.Defeat;

        private void EndCombat()
        {
            if (Over) return;
            foreach (Hero hero in Combat.Heroes)
            {
                HeroState state = HeroOf(hero.PlayerId);
                state.Hp = hero.Hp;
                state.Deck.AddRange(hero.AddedToDeck);
            }
            OnCombatEnded(Combat);
            if (Over) return;
            if (Combat.Phase == Deck.Rules.Phase.Defeat)
            {
                Finish(RunPhase.Defeat, "L'équipe est tombée.");
                return;
            }
            OfferRewards();
        }

        private void OfferRewards()
        {
            Phase = RunPhase.Reward;
            RewardOffers.Clear();
            foreach (HeroState hero in Heroes)
            {
                List<string> pool = RewardPool(hero);
                _rng.Shuffle(pool);
                List<string> offer = pool.Take(RewardChoices).ToList();
                RewardOffers[hero.PlayerId] = offer;
                Emit(EventKind.RewardOffered, hero.PlayerId, offer.Count,
                    "Récompense : " + string.Join(", ", offer.Select(id => _catalog.Card(id).Name)) + ".", Visibility.Private, hero.PlayerId);
            }
        }

        private void ResolveCamp()
        {
            var counts = CampPicks.Values.GroupBy(p => p.Choice).ToDictionary(g => g.Key, g => g.Count());
            var visible = new List<string>();
            foreach (CampChoice choice in new[] { CampChoice.Repos, CampChoice.Forge, CampChoice.Veille })
            {
                int n = counts.TryGetValue(choice, out int c) ? c : 0;
                if (n > 0) visible.Add(n + " " + CampLabel(choice));
            }
            Emit(EventKind.CampRevealed, -1, CampPicks.Count, "Au camp : " + string.Join(", ", visible) + ".");

            bool smothered = CampPicks.Values.Any(p => p.Choice == CampChoice.Etouffer);
            List<int> forgers = CampPicks.Where(p => p.Value.Choice == CampChoice.Forge).Select(p => p.Key).ToList();
            int failedForge = smothered && forgers.Count > 0 ? _rng.Pick(forgers) : -1;

            foreach (var pick in CampPicks.OrderBy(p => p.Key))
            {
                HeroState hero = HeroOf(pick.Key);
                switch (pick.Value.Choice)
                {
                    case CampChoice.Repos:
                        int heal = System.Math.Min(hero.MaxHp * RestHealPercent / 100, hero.MaxHp - hero.Hp);
                        hero.Hp += heal;
                        Emit(EventKind.Rested, hero.PlayerId, heal, "Tu récupères " + heal + " PV.", Visibility.Private, hero.PlayerId);
                        break;
                    case CampChoice.Forge:
                        if (pick.Key == failedForge)
                        {
                            Emit(EventKind.ForgeFailed, hero.PlayerId, 0, "La forge s'est éteinte : ta carte n'a pas été améliorée.", Visibility.Private, hero.PlayerId);
                            break;
                        }
                        int index = hero.Deck.IndexOf(pick.Value.ForgeCardId);
                        if (_catalog.Card(pick.Value.ForgeCardId).Type == CardType.Curse)
                        {
                            hero.Deck.RemoveAt(index);
                            Emit(EventKind.Forged, hero.PlayerId, 0, "La malédiction " + _catalog.Card(pick.Value.ForgeCardId).Name + " est brûlée.", Visibility.Private, hero.PlayerId);
                            break;
                        }
                        hero.Deck[index] = pick.Value.ForgeCardId + Upgrades.Suffix;
                        Emit(EventKind.Forged, hero.PlayerId, 0, _catalog.Card(pick.Value.ForgeCardId).Name + " est améliorée.", Visibility.Private, hero.PlayerId);
                        break;
                    case CampChoice.Veille:
                        OnWatch(hero);
                        break;
                }
            }
            if (smothered && failedForge >= 0) Emit(EventKind.ForgeFailed, -1, 0, "La forge s'est éteinte.");
            if (CampPicks.Values.Any(p => p.Choice == CampChoice.Souiller)) Defile();
            OnCampResolved();
            if (Over) return;
            AdvanceNode();
        }

        public const int DefileMaxHp = 5;

        private void Defile()
        {
            foreach (HeroState hero in Heroes)
            {
                hero.MaxHp = System.Math.Max(1, hero.MaxHp - DefileMaxHp);
                hero.Hp = System.Math.Min(hero.Hp, hero.MaxHp);
            }
            Emit(EventKind.Defiled, -1, DefileMaxHp, "Le feu a été souillé : tout le monde perd " + DefileMaxHp + " PV max.");
        }

        public static string CampLabel(CampChoice choice)
        {
            switch (choice)
            {
                case CampChoice.Repos: return "Repos";
                case CampChoice.Forge: return "Forge";
                case CampChoice.Veille: return "Veille";
                case CampChoice.Souiller: return "Souiller";
                default: return "Étouffer";
            }
        }

        private void AdvanceNode()
        {
            if (Phase == RunPhase.Victory || Phase == RunPhase.Defeat) return;
            bool wasBoss = Node.Kind == NodeKind.Boss;
            if (wasBoss)
            {
                OnChapterCompleted();
                return;
            }
            NodeIndex++;
            if (_map[NodeIndex].Count > 1)
            {
                StartPathChoice();
                return;
            }
            _position = 0;
            EnterNode();
        }

        public void ContinueAfterChapter()
        {
            if (Phase == RunPhase.Victory || Phase == RunPhase.Defeat) return;
            if (ChapterIndex + 1 >= _catalog.Chapters.Count)
            {
                Finish(RunPhase.Victory, "Le dernier boss est vaincu : les alliés gagnent.");
                return;
            }
            EnterChapter(ChapterIndex + 1);
        }

        private void Finish(RunPhase phase, string text)
        {
            if (Over) return;
            Phase = phase;
            Emit(phase == RunPhase.Victory ? EventKind.RunWon : EventKind.RunLost, -1, 0, text);
            OnRunFinished();
        }

        private void Collect(Result r)
        {
            foreach (GameEvent e in r.Events)
            {
                _pending.Add(e);
                Log.Add(e);
            }
        }

        internal void Emit(EventKind kind, int source, int amount, string text, Visibility visibility = Visibility.Public, int forPlayer = -1)
        {
            var e = new GameEvent { Kind = kind, SourceId = source, Amount = amount, Text = text, Visibility = visibility, ForPlayer = forPlayer };
            _pending.Add(e);
            Log.Add(e);
        }

        private Result Flush()
        {
            var result = new Result { Ok = true, Events = new List<GameEvent>(_pending) };
            _pending.Clear();
            return result;
        }

        public System.Func<int, bool> SaboteurCheck;
        public System.Action RunStarting;
        public System.Action ChapterStarting;
        public System.Action<Combat> CombatConfiguring;
        public System.Action<Combat> CombatEnded;
        public System.Action<HeroState> Watching;
        public System.Action CampResolved;
        public System.Action ChapterCompleted;
        public System.Action RunFinished;

        private bool IsSaboteur(int playerId) => SaboteurCheck != null && SaboteurCheck(playerId);
        private void OnRunStarting() => RunStarting?.Invoke();
        private void OnChapterStarting() => ChapterStarting?.Invoke();
        private void ConfigureCombat(Combat combat) => CombatConfiguring?.Invoke(combat);
        private void OnCombatEnded(Combat combat) => CombatEnded?.Invoke(combat);
        private void OnCampResolved() => CampResolved?.Invoke();
        private void OnRunFinished() => RunFinished?.Invoke();

        private void OnWatch(HeroState hero)
        {
            if (Watching != null) Watching(hero);
            else Emit(EventKind.Watched, hero.PlayerId, 0, "Tu veilles, mais la nuit reste muette.", Visibility.Private, hero.PlayerId);
        }

        private void OnChapterCompleted()
        {
            if (ChapterCompleted != null) ChapterCompleted();
            else ContinueAfterChapter();
        }

        public void SetPhase(RunPhase phase) => Phase = phase;

        public Result TakePending() => Flush();

        public string CampLabelOf(CampChoice choice) => CampLabel(choice);

        public void Lose(string text) => Finish(RunPhase.Defeat, text);
    }
}
