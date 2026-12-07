using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules
{
    public sealed class MapNode
    {
        public int Layer;
        public int Index;
        public NodeDef Def;
        public string EventId;

        public string Label(Catalog catalog)
        {
            switch (Def.Kind)
            {
                case NodeKind.Combat: return "Combat";
                case NodeKind.Camp: return "Camp";
                case NodeKind.Boss: return "Boss";
                default: return "Événement : " + catalog.Events[EventId].Title;
            }
        }
    }

    public sealed partial class Run
    {
        private readonly List<List<MapNode>> _map = new List<List<MapNode>>();
        private readonly HashSet<string> _usedEvents = new HashSet<string>();
        private int _position;

        public readonly Dictionary<int, int> PathVotes = new Dictionary<int, int>();
        public readonly Dictionary<int, int> EventPicks = new Dictionary<int, int>();

        public IReadOnlyList<IReadOnlyList<MapNode>> Map => _map.Select(l => (IReadOnlyList<MapNode>)l).ToList();
        public IReadOnlyList<MapNode> PathOptions => Phase == RunPhase.PathChoice ? _map[NodeIndex] : new List<MapNode>();
        public MapNode CurrentNode => _map[NodeIndex][_position];
        public EventDef CurrentEvent => Phase == RunPhase.Event ? _catalog.Events[CurrentNode.EventId] : null;

        private void BuildMap()
        {
            _map.Clear();
            _position = 0;
            List<LayerDef> layers = Chapter.Layers.Count > 0
                ? Chapter.Layers
                : Chapter.Nodes.Select(n => new LayerDef { Width = 1, Options = new List<NodeDef> { n } }).ToList();
            for (int i = 0; i < layers.Count; i++)
            {
                LayerDef layer = layers[i];
                var options = new List<NodeDef>(layer.Options);
                _rng.Shuffle(options);
                var row = new List<MapNode>();
                for (int k = 0; k < layer.Width && options.Count > 0; k++)
                {
                    NodeDef def = options[k % options.Count];
                    var node = new MapNode { Layer = i, Index = k, Def = def };
                    if (def.Kind == NodeKind.Event) node.EventId = def.EncounterId ?? PickEvent();
                    if (def.Kind == NodeKind.Event && node.EventId == null) node.Def = new NodeDef { Kind = NodeKind.Camp };
                    row.Add(node);
                }
                _map.Add(row);
            }
            var lines = _map.Select((row, i) => (i + 1) + ". " + string.Join(" ou ", row.Select(n => n.Label(_catalog))));
            Emit(EventKind.MapRevealed, -1, _map.Count, "Carte du chapitre : " + string.Join(" ; ", lines) + ".");
        }

        private string PickEvent()
        {
            List<string> pool = _catalog.Events.Keys.Where(id => !_usedEvents.Contains(id)).OrderBy(id => id).ToList();
            if (pool.Count == 0) return null;
            string id = _rng.Pick(pool);
            _usedEvents.Add(id);
            return id;
        }

        private void StartPathChoice()
        {
            Phase = RunPhase.PathChoice;
            PathVotes.Clear();
            Emit(EventKind.PathChoiceStarted, -1, _map[NodeIndex].Count,
                "Le chemin se divise : " + string.Join(" ou ", _map[NodeIndex].Select((n, i) => (i + 1) + ") " + n.Label(_catalog))) + ". Votez.");
        }

        public Result ChoosePath(int playerId, int optionIndex)
        {
            if (Phase != RunPhase.PathChoice) return Result.Fail("Pas de chemin à choisir.");
            if (HeroOf(playerId) == null) return Result.Fail("Joueur inconnu.");
            if (optionIndex < 0 || optionIndex >= _map[NodeIndex].Count) return Result.Fail("Ce chemin n'existe pas.");
            if (PathVotes.ContainsKey(playerId)) return Result.Fail("Tu as déjà voté.");
            PathVotes[playerId] = optionIndex;
            Emit(EventKind.PathVoted, playerId, optionIndex, ClassName(HeroOf(playerId)) + " vote pour " + _map[NodeIndex][optionIndex].Label(_catalog) + ".");
            if (PathVotes.Count == Heroes.Count)
            {
                var tally = PathVotes.Values.GroupBy(v => v).Select(g => new { Option = g.Key, Count = g.Count() }).ToList();
                int best = tally.Max(t => t.Count);
                List<int> tied = tally.Where(t => t.Count == best).Select(t => t.Option).OrderBy(o => o).ToList();
                _position = tied.Count == 1 ? tied[0] : _rng.Pick(tied);
                Emit(EventKind.PathChosen, -1, _position, "L'équipe prend le chemin : " + CurrentNode.Label(_catalog) + (tied.Count > 1 ? " (égalité, tiré au sort)" : "") + ".");
                EnterNode();
            }
            return Flush();
        }

        private void StartEvent(string eventId)
        {
            Phase = RunPhase.Event;
            EventPicks.Clear();
            EventDef e = _catalog.Events[eventId];
            Emit(EventKind.EventStarted, -1, e.Options.Count, e.Title + " : " + e.Text);
            foreach (HeroState hero in Heroes)
            {
                var visible = e.Options.Select((o, i) => new { o, i }).Where(x => !x.o.TraitorOnly || IsSaboteur(hero.PlayerId));
                Emit(EventKind.EventOptions, hero.PlayerId, 0,
                    "Choix : " + string.Join(" ; ", visible.Select(x => (x.i + 1) + ") " + x.o.Label + " : " + x.o.Text)) + ".", Visibility.Private, hero.PlayerId);
            }
        }

        public bool CanChooseEventOption(int playerId, int optionIndex)
        {
            EventDef e = CurrentEvent;
            if (e == null || optionIndex < 0 || optionIndex >= e.Options.Count) return false;
            return !e.Options[optionIndex].TraitorOnly || IsSaboteur(playerId);
        }

        public Result ChooseEventOption(int playerId, int optionIndex)
        {
            if (Phase != RunPhase.Event) return Result.Fail("Pas d'événement en cours.");
            if (HeroOf(playerId) == null) return Result.Fail("Joueur inconnu.");
            if (EventPicks.ContainsKey(playerId)) return Result.Fail("Tu as déjà choisi.");
            if (!CanChooseEventOption(playerId, optionIndex)) return Result.Fail("Ce choix n'est pas possible pour toi.");
            EventPicks[playerId] = optionIndex;
            Emit(EventKind.EventChosen, playerId, 0, ClassName(HeroOf(playerId)) + " a fait son choix.");
            if (EventPicks.Count == Heroes.Count) ResolveEvent();
            return Flush();
        }

        private void ResolveEvent()
        {
            EventDef e = CurrentEvent;
            foreach (var pick in EventPicks.OrderBy(p => p.Key))
            {
                HeroState hero = HeroOf(pick.Key);
                EventOption option = e.Options[pick.Value];
                bool success = option.ChancePercent >= 100 || _rng.Next(100) < option.ChancePercent;
                List<RunEffect> effects = success ? option.Success : option.Failure;
                string text = success ? option.SuccessText : option.FailureText;
                var details = new List<string>();
                foreach (RunEffect effect in effects)
                {
                    string d = ApplyRunEffect(hero, effect);
                    if (!string.IsNullOrEmpty(d)) details.Add(d);
                }
                Emit(EventKind.EventResolved, hero.PlayerId, success ? 1 : 0,
                    (text ?? option.Label) + (details.Count > 0 ? " (" + string.Join(", ", details) + ")" : "") + ".", Visibility.Private, hero.PlayerId);
                if (option.TraitorOnly && option.PublicText != null) Emit(EventKind.EventResolved, -1, 0, option.PublicText);
                if (option.TraitorOnly) Emit(EventKind.Sabotage, hero.PlayerId, 0, ClassName(hero) + " choisit « " + option.Label + " » à l'événement " + e.Title + ".", Visibility.HostOnly);
                if (Over) return;
            }
            Emit(EventKind.EventResolved, -1, 0, "L'équipe reprend la route.");
            OnEventResolved(e);
            if (Over) return;
            AdvanceNode();
        }

        private string ApplyRunEffect(HeroState hero, RunEffect effect)
        {
            switch (effect.Kind)
            {
                case RunEffectKind.Heal:
                {
                    int heal = System.Math.Min(effect.Amount, hero.MaxHp - hero.Hp);
                    hero.Hp += heal;
                    return "+" + heal + " PV";
                }
                case RunEffectKind.LoseHp:
                {
                    int lost = System.Math.Min(effect.Amount, hero.Hp - 1);
                    hero.Hp -= lost;
                    return "-" + lost + " PV";
                }
                case RunEffectKind.GainMaxHp:
                    hero.MaxHp += effect.Amount;
                    hero.Hp += effect.Amount;
                    return "+" + effect.Amount + " PV max";
                case RunEffectKind.LoseMaxHp:
                    hero.MaxHp = System.Math.Max(1, hero.MaxHp - effect.Amount);
                    hero.Hp = System.Math.Min(hero.Hp, hero.MaxHp);
                    return "-" + effect.Amount + " PV max";
                case RunEffectKind.UpgradeRandomCard:
                {
                    List<int> slots = hero.Deck.Select((id, i) => new { id, i })
                        .Where(x => !Upgrades.IsUpgraded(x.id) && _catalog.Card(x.id).Type != CardType.Curse).Select(x => x.i).ToList();
                    if (slots.Count == 0) return "aucune carte à améliorer";
                    int slot = _rng.Pick(slots);
                    string old = hero.Deck[slot];
                    hero.Deck[slot] = old + Upgrades.Suffix;
                    return _catalog.Card(old).Name + " est améliorée";
                }
                case RunEffectKind.ReplaceRandomCard:
                case RunEffectKind.AddRewardCard:
                {
                    List<string> pool = RewardPool(hero);
                    if (pool.Count == 0) return null;
                    string gained = _rng.Pick(pool);
                    List<int> slots = hero.Deck.Select((id, i) => new { id, i }).Where(x => _catalog.Card(x.id).Type != CardType.Curse).Select(x => x.i).ToList();
                    if (effect.Kind == RunEffectKind.AddRewardCard && !_catalog.FixedHand || slots.Count == 0)
                    {
                        hero.Deck.Add(gained);
                        return _catalog.Card(gained).Name + " rejoint ton deck";
                    }
                    int slot = _rng.Pick(slots);
                    string lostCard = hero.Deck[slot];
                    hero.Deck[slot] = gained;
                    return _catalog.Card(lostCard).Name + " devient " + _catalog.Card(gained).Name;
                }
                case RunEffectKind.AddCurse:
                {
                    if (_catalog.CurseIds.Count == 0) return null;
                    string curse = _catalog.CurseIds[_rng.Next(_catalog.CurseIds.Count)];
                    hero.Deck.Add(curse);
                    return "la malédiction " + _catalog.Card(curse).Name + " rejoint ton deck";
                }
                case RunEffectKind.Clue:
                    OnWatch(hero);
                    return null;
                case RunEffectKind.EveryoneLosesHp:
                    foreach (HeroState h in Heroes)
                    {
                        int lost = System.Math.Min(effect.Amount, h.Hp - 1);
                        h.Hp -= lost;
                    }
                    return null;
            }
            return null;
        }

        public List<string> RewardPool(HeroState hero)
        {
            List<string> pool = _catalog.RewardPools.TryGetValue(hero.ClassId, out List<string> p) ? new List<string>(p) : new List<string>();
            pool.RemoveAll(id => hero.Deck.Contains(id) || hero.Deck.Contains(id + Upgrades.Suffix));
            return pool;
        }

        public System.Action<EventDef> EventResolved;

        private void OnEventResolved(EventDef e) => EventResolved?.Invoke(e);
    }
}
