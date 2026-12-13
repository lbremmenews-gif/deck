using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;

namespace Deck.Authority
{
    /// <summary>Résultat d'une intention : ce que chaque joueur a le droit d'apprendre.</summary>
    public sealed class AuthorityUpdate
    {
        public bool Ok;
        public string Error;
        /// <summary>Refus sans conséquence : la même intention que la dernière acceptée de ce joueur (double clic, vote déjà compté, carte déjà jouée). On le note au journal, on ne le montre pas.</summary>
        public bool Duplicate;
        public int FromPlayer = -1;
        /// <summary>Événements visibles, par joueur. Les événements réservés à l'hôte n'y figurent jamais.</summary>
        public readonly Dictionary<int, List<EventLine>> EventsFor = new Dictionary<int, List<EventLine>>();
    }

    /// <summary>
    /// L'hôte qui fait autorité : il fait tourner Game, reçoit des intentions, et ne rend à chaque
    /// joueur que ce qu'il a le droit de voir (ses événements et sa vue privée).
    /// Aucune dépendance à Unity ni au réseau : testable seul.
    /// </summary>
    public sealed class GameAuthority
    {
        public static readonly string[] ClassIds = { "bouffon", "guerrier", "pretre", "mage" };

        private readonly Game _game;
        private readonly List<int> _players;

        public Game Game => _game;

        /// <summary>Côté hôte seulement (tests, journal de l hôte) : le résultat brut avant filtrage.</summary>
        public event Action<Result> RawResult;
        public IReadOnlyList<int> Players => _players;

        public GameAuthority(Catalog catalog, ulong seed, IEnumerable<PlayerSetup> players, int forcedTraitor = -1)
        {
            var setups = players.ToList();
            _players = setups.Select(p => p.PlayerId).ToList();
            _game = new Game(catalog, seed, setups) { ForcedTraitor = forcedTraitor };
        }

        public static GameAuthority NewPrototype(ulong seed, IList<string> classIds, int forcedTraitor = -1)
        {
            var setups = classIds.Select((c, i) => new PlayerSetup { PlayerId = i, ClassId = c });
            Catalog catalog = PrototypeContent.Build();
            catalog.FixedHand = false; // mode deck : pioche, main de taille variable, défausse
            return new GameAuthority(catalog, seed, setups, forcedTraitor);
        }

        public AuthorityUpdate Start() => Split(_game.Start(), -1);

        public AuthorityUpdate Submit(PlayerIntent intent)
        {
            if (intent == null || !_players.Contains(intent.playerId))
                return Split(Result.Fail("Joueur inconnu."), intent?.playerId ?? -1);
            Result r;
            try { r = Apply(intent); }
            catch (Exception e) { r = Result.Fail("Action refusée : " + e.Message); }
            return Split(r, intent.playerId);
        }

        private Result Apply(PlayerIntent i)
        {
            int p = i.playerId;
            switch (i.Kind)
            {
                case IntentKind.PlayCard: return _game.Play(p, i.a, i.b);
                case IntentKind.EndTurn: return _game.EndTurn(p);
                case IntentKind.TakeReward: return _game.ChooseReward(p, NullIfEmpty(i.s1), NullIfEmpty(i.s2));
                case IntentKind.SkipReward: return _game.ChooseReward(p, null);
                case IntentKind.UpgradeReward: return _game.ChooseRewardUpgrade(p, NullIfEmpty(i.s1));
                case IntentKind.ChoosePath: return _game.ChoosePath(p, i.a);
                case IntentKind.ChooseEvent: return _game.ChooseEventOption(p, i.a);
                case IntentKind.ChooseCamp:
                    if (!Enum.IsDefined(typeof(CampChoice), i.a)) return Result.Fail("Choix inconnu.");
                    return _game.ChooseCamp(p, (CampChoice)i.a, NullIfEmpty(i.s1));
                case IntentKind.UsePower:
                    if (!Enum.IsDefined(typeof(ShadowKind), i.a)) return Result.Fail("Pouvoir inconnu.");
                    return _game.UsePower(p, (ShadowKind)i.a, i.b, i.c);
                case IntentKind.Vote: return _game.Vote(p, i.a);
                default: return Result.Fail("Action inconnue.");
            }
        }

        private static string NullIfEmpty(string s) => string.IsNullOrEmpty(s) ? null : s;

        private AuthorityUpdate Split(Result r, int fromPlayer)
        {
            RawResult?.Invoke(r);
            var update = new AuthorityUpdate { Ok = r.Ok, Error = r.Error, FromPlayer = fromPlayer };
            foreach (int id in _players)
            {
                var lines = new List<EventLine>();
                if (r.Ok)
                    foreach (GameEvent e in Combat.VisibleTo(r.Events, id))
                        lines.Add(new EventLine
                        {
                            kind = e.Kind.ToString(), text = e.ToString(), targetId = e.TargetId, amount = e.Amount,
                            sourceId = SourceIsPublic(e) ? e.SourceId : -1
                        });
                update.EventsFor[id] = lines;
            }
            return update;
        }

        /// <summary>La source d'un événement n'est transmise que si son texte la nomme déjà (carte jouée, coup porté).</summary>
        private static bool SourceIsPublic(GameEvent e) =>
            e.Kind == EventKind.CardPlayed || (e.Kind == EventKind.Damaged && e.Text != null && e.Text.Contains(" inflige "));

        // ---------------------------------------------------------------- vues

        public PlayerView ViewFor(int playerId)
        {
            Run run = _game.Run;
            var v = new PlayerView
            {
                playerId = playerId,
                phase = run.Phase.ToString(),
                phaseLabel = PhaseLabel(run.Phase),
                chapter = run.ChapterIndex + 1,
                chapterName = run.Phase == RunPhase.NotStarted ? "" : run.Chapter.Name,
                corruption = _game.Corruption,
                corruptionThreshold = Game.CorruptionThreshold,
                over = run.Over,
                winner = !run.Over ? "" : (_game.Winner == Winner.Allies ? "Les alliés gagnent." : "Le traître gagne."),
                isTraitor = _game.IsTraitor(playerId),
                repenti = _game.Repentis.Contains(playerId)
            };
            HeroState me = run.HeroOf(playerId);
            if (me == null) return v;
            v.className = run.ClassName(me);
            v.hp = me.Hp;
            v.maxHp = me.MaxHp;
            foreach (HeroState h in run.Heroes)
                v.seats.Add(new SeatView { playerId = h.PlayerId, className = run.ClassName(h), repenti = _game.Repentis.Contains(h.PlayerId), ready = HasChosen(run, h.PlayerId) });

            foreach (string id in me.Deck)
            {
                CardDef def = run.Catalog.Card(id);
                bool replaceable = run.IsReplaceable(me, id);
                v.deck.Add(new DeckCardView
                {
                    cardId = id, name = def.Name, text = def.Text ?? "",
                    replaceable = replaceable,
                    upgradable = replaceable && !Upgrades.IsUpgraded(id),
                    forgeable = !Upgrades.IsUpgraded(id)
                });
            }

            switch (run.Phase)
            {
                case RunPhase.Combat: FillCombat(v, run.Combat, playerId); break;
                case RunPhase.Reward: FillReward(v, run, playerId); break;
                case RunPhase.PathChoice: FillPath(v, run, playerId); break;
                case RunPhase.Event: FillEvent(v, run, playerId); break;
                case RunPhase.Camp: FillCamp(v, run, playerId); break;
                case RunPhase.Vote: FillVote(v, run, playerId); break;
            }
            return v;
        }

        private void FillCombat(PlayerView v, Combat combat, int playerId)
        {
            v.round = combat.Round;
            foreach (Hero h in combat.Heroes)
                v.heroes.Add(new UnitView
                {
                    id = h.Id, playerId = h.PlayerId, name = h.Name, hp = h.Hp, maxHp = h.MaxHp, block = h.Block,
                    marks = h.Marks, alive = h.Alive, taunting = h.Taunting, endedTurn = h.EndedTurn
                });
            foreach (Creature c in combat.Creatures.Where(c => c.Alive))
                v.creatures.Add(new UnitView
                {
                    id = c.Id, name = c.Name, hp = c.Hp, maxHp = c.MaxHp, block = c.Block, marks = c.Marks,
                    alive = true, taunting = c.Taunting || c.PermanentTaunt, owner = c.Owner?.Name ?? ""
                });
            foreach (Monster m in combat.Monsters.Where(m => m.Alive))
                v.monsters.Add(new UnitView
                {
                    id = m.Id, name = m.Name, hp = m.Hp, maxHp = m.MaxHp, block = m.Block, marks = m.Marks,
                    alive = true, taunting = m.Taunting, intent = m.Intent != null && combat.Phase == Phase.PlayerTurn ? combat.DescribeIntent(m) : "",
                    defId = m.Def.Id
                });
            foreach (UnitView mv in v.monsters) FillIntent(mv, combat);

            Hero me = combat.HeroOf(playerId);
            if (me == null) return;
            v.myUnitId = me.Id;
            v.energy = me.Energy;
            v.maxEnergy = Combat.EnergyPerTurn;
            v.drawCount = me.DrawPile.Count;
            v.discardCount = me.DiscardPile.Count;
            v.endedTurn = me.EndedTurn;
            v.downed = me.Downed;
            bool canAct = combat.Phase == Phase.PlayerTurn && !me.Downed && !me.EndedTurn;
            foreach (CardInstance card in me.Hand)
            {
                int cost = combat.CostOf(me, card.Def);
                var cv = new CardView
                {
                    instanceId = card.Id, cardId = card.Def.Id, name = card.Def.Name, text = card.Def.Text ?? "",
                    cost = cost, targetKind = (int)card.Def.Target,
                    playable = canAct && card.Def.Playable && cost <= me.Energy,
                    cardClass = CardLook.ClassOf(_game.Run.Catalog, card.Def), cardType = CardLook.TypeOf(card.Def), picto = CardLook.PictoOf(card.Def)
                };
                if (card.Def.Target == TargetKind.Enemy || card.Def.Target == TargetKind.Ally)
                    foreach (Unit u in combat.AllUnits)
                        if (combat.IsValidTarget(me, card.Def, u)) cv.validTargets.Add(u.Id);
                if (cv.playable && (card.Def.Target == TargetKind.Enemy || card.Def.Target == TargetKind.Ally) && cv.validTargets.Count == 0)
                    cv.playable = false;
                v.hand.Add(cv);
            }

            if (_game.IsTraitor(playerId))
            {
                v.traitorCharges = combat.TraitorCharges;
                v.canUsePower = canAct && combat.TraitorCharges > 0 && combat.CanUsePowerThisRound;
                foreach (ShadowKind k in Enum.GetValues(typeof(ShadowKind)))
                    v.powers.Add(new OptionView { index = (int)k, label = Combat.PowerName(k), text = PowerText(k), allowed = v.canUsePower });
            }
        }

        /// <summary>L'intention d'un ennemi, telle qu'elle est déjà annoncée en texte : cachée (« inconnue ») si le monstre la cache.</summary>
        private static void FillIntent(UnitView mv, Combat combat)
        {
            Monster m = combat.Monsters.FirstOrDefault(x => x.Id == mv.id);
            if (m == null || m.Intent == null || combat.Phase != Phase.PlayerTurn) return;
            MonsterMove move = m.Intent;
            if (m.Def.HiddenIntent || move.Kind == MoveKind.Shadow) { mv.intentKind = "inconnue"; return; }
            switch (move.Kind)
            {
                case MoveKind.Attack:
                    mv.intentKind = "attaque"; mv.intentValue = combat.ScaleDamage(move.Amount); mv.intentHits = move.Hits;
                    mv.intentTarget = m.IntentTarget?.Id ?? -1;
                    break;
                case MoveKind.AttackAll:
                    mv.intentKind = "attaque"; mv.intentValue = combat.ScaleDamage(move.Amount); mv.intentHits = move.Hits; mv.intentAll = true;
                    break;
                default:
                    mv.intentKind = "defense"; mv.intentValue = combat.ScaleDamage(move.Amount);
                    break;
            }
        }

        /// <summary>Ce joueur a-t-il déjà choisi dans la phase en cours ? (jamais ce qu'il a choisi)</summary>
        private bool HasChosen(Run run, int playerId)
        {
            switch (run.Phase)
            {
                case RunPhase.Reward: return !run.RewardOffers.ContainsKey(playerId);
                case RunPhase.PathChoice: return run.PathVotes.ContainsKey(playerId);
                case RunPhase.Event: return run.EventPicks.ContainsKey(playerId);
                case RunPhase.Camp: return run.CampPicks.ContainsKey(playerId);
                case RunPhase.Vote: return _game.Votes.ContainsKey(playerId);
                default: return false;
            }
        }

        private static void FillReward(PlayerView v, Run run, int playerId)
        {
            if (!run.RewardOffers.TryGetValue(playerId, out List<string> offer)) return;
            v.rewardPending = true;
            foreach (string id in offer)
            {
                CardDef def = run.Catalog.Card(id);
                v.rewardOffers.Add(new OfferView
                {
                    cardId = id, name = def.Name, text = def.Text ?? "", cost = def.Cost,
                    cardClass = CardLook.ClassOf(run.Catalog, def), cardType = CardLook.TypeOf(def), picto = CardLook.PictoOf(def)
                });
            }
        }

        private static void FillPath(PlayerView v, Run run, int playerId)
        {
            v.pathPending = !run.PathVotes.ContainsKey(playerId);
            var options = run.PathOptions;
            for (int i = 0; i < options.Count; i++)
                v.pathOptions.Add(new OptionView { index = i, label = options[i].Label(run.Catalog) });
        }

        private static void FillEvent(PlayerView v, Run run, int playerId)
        {
            EventDef e = run.CurrentEvent;
            if (e == null) return;
            v.eventPending = !run.EventPicks.ContainsKey(playerId);
            v.eventTitle = e.Title;
            v.eventText = e.Text;
            for (int i = 0; i < e.Options.Count; i++)
            {
                if (!run.CanChooseEventOption(playerId, i)) continue; // les options du traître restent invisibles aux autres
                v.eventOptions.Add(new OptionView { index = i, label = e.Options[i].Label, text = e.Options[i].Text ?? "" });
            }
        }

        private static void FillCamp(PlayerView v, Run run, int playerId)
        {
            v.campPending = !run.CampPicks.ContainsKey(playerId);
            foreach (CampChoice c in Enum.GetValues(typeof(CampChoice)))
            {
                if (!run.CanChooseCamp(playerId, c)) continue; // Souiller et Étouffer : traître seulement
                v.campOptions.Add(new OptionView { index = (int)c, label = run.CampLabelOf(c), text = CampText(c) });
            }
        }

        private void FillVote(PlayerView v, Run run, int playerId)
        {
            v.votePending = !_game.Votes.ContainsKey(playerId);
            foreach (HeroState h in run.Heroes)
                if (h.PlayerId != playerId)
                    v.voteCandidates.Add(new OptionView { index = h.PlayerId, label = run.ClassName(h) });
        }

        public static string PhaseLabel(RunPhase phase)
        {
            switch (phase)
            {
                case RunPhase.NotStarted: return "Avant la partie";
                case RunPhase.Combat: return "Combat";
                case RunPhase.Reward: return "Butin";
                case RunPhase.Camp: return "Camp";
                case RunPhase.Vote: return "Vote";
                case RunPhase.PathChoice: return "Chemin";
                case RunPhase.Event: return "Événement";
                case RunPhase.Victory: return "Victoire";
                default: return "Défaite";
            }
        }

        private static string PowerText(ShadowKind k)
        {
            switch (k)
            {
                case ShadowKind.Murmure: return "Détourne l'attaque d'un monstre vers le héros choisi.";
                case ShadowKind.Malefice: return "Glisse une malédiction dans le deck du héros choisi.";
                case ShadowKind.Siphon: return "Le héros choisi aura 1 énergie de moins au prochain tour.";
                default: return "Le prochain soin ou bouclier du héros choisi tombera sur un autre.";
            }
        }

        private static string CampText(CampChoice c)
        {
            switch (c)
            {
                case CampChoice.Repos: return "Récupère des PV.";
                case CampChoice.Forge: return "Améliore une carte (ou brûle une malédiction).";
                case CampChoice.Veille: return "Monte la garde et reçois un indice.";
                case CampChoice.Souiller: return "Traître : tout le monde perd 5 PV max.";
                default: return "Traître : fait échouer une forge de ce camp.";
            }
        }
    }
}
