using System;
using System.Linq;

namespace Deck.Authority
{
    /// <summary>
    /// Joue un siège en ne regardant QUE sa vue (comme un humain derrière son écran).
    /// Sert aux tests (une partie complète doit être jouable avec ce que la vue contient)
    /// et à remplir les sièges vides en mode test local.
    /// </summary>
    public sealed class ViewBot
    {
        private readonly Random _rng;

        public ViewBot(int seed) { _rng = new Random(seed); }

        /// <summary>L'intention suivante pour ce siège, ou null s'il n'a rien à faire.</summary>
        public PlayerIntent Next(PlayerView v)
        {
            if (v == null || v.over) return null;
            int p = v.playerId;
            switch (v.phase)
            {
                case "Combat":
                    if (v.downed || v.endedTurn) return null;
                    if (v.isTraitor && v.canUsePower && _rng.Next(100) < 35)
                    {
                        var targets = v.heroes.Where(h => h.alive && h.playerId != p).ToList();
                        if (targets.Count > 0)
                        {
                            int kind = 1 + _rng.Next(3); // Maléfice, Siphon ou Faux pas : pas besoin de monstre
                            return PlayerIntent.Of(p, IntentKind.UsePower, kind, targets[_rng.Next(targets.Count)].id);
                        }
                    }
                    var playable = v.hand.Where(c => c.playable).ToList();
                    if (playable.Count == 0) return PlayerIntent.Of(p, IntentKind.EndTurn);
                    CardView card = playable[_rng.Next(playable.Count)];
                    int target = card.validTargets.Count > 0 ? card.validTargets[_rng.Next(card.validTargets.Count)] : -1;
                    return PlayerIntent.Of(p, IntentKind.PlayCard, card.instanceId, target);
                case "Reward":
                    if (!v.rewardPending) return null;
                    var upgradable = v.deck.Where(d => d.upgradable).ToList();
                    var replaceable = v.deck.Where(d => d.replaceable).ToList();
                    int roll = _rng.Next(3);
                    if (roll == 0 && upgradable.Count > 0)
                        return PlayerIntent.Of(p, IntentKind.UpgradeReward, s1: upgradable[_rng.Next(upgradable.Count)].cardId);
                    if (roll == 1 && v.rewardOffers.Count > 0 && replaceable.Count > 0)
                        return PlayerIntent.Of(p, IntentKind.TakeReward, s1: v.rewardOffers[_rng.Next(v.rewardOffers.Count)].cardId,
                            s2: replaceable[_rng.Next(replaceable.Count)].cardId);
                    return PlayerIntent.Of(p, IntentKind.SkipReward);
                case "PathChoice":
                    if (!v.pathPending || v.pathOptions.Count == 0) return null;
                    return PlayerIntent.Of(p, IntentKind.ChoosePath, v.pathOptions[_rng.Next(v.pathOptions.Count)].index);
                case "Event":
                    if (!v.eventPending || v.eventOptions.Count == 0) return null;
                    return PlayerIntent.Of(p, IntentKind.ChooseEvent, v.eventOptions[_rng.Next(v.eventOptions.Count)].index);
                case "Camp":
                    if (!v.campPending || v.campOptions.Count == 0) return null;
                    OptionView camp = v.campOptions[_rng.Next(v.campOptions.Count)];
                    string forge = "";
                    if (camp.label == "Forge")
                    {
                        var forgeable = v.deck.Where(d => d.forgeable).ToList();
                        if (forgeable.Count == 0) camp = v.campOptions.First(o => o.label == "Repos");
                        else forge = forgeable[_rng.Next(forgeable.Count)].cardId;
                    }
                    return PlayerIntent.Of(p, IntentKind.ChooseCamp, camp.index, s1: forge);
                case "Vote":
                    if (!v.votePending || v.voteCandidates.Count == 0) return null;
                    return PlayerIntent.Of(p, IntentKind.Vote, v.voteCandidates[_rng.Next(v.voteCandidates.Count)].index);
                default:
                    return null;
            }
        }
    }
}
