using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules
{
    public static class RunBot
    {
        public static bool UseRandomPlay;

        public static void Step(Run run, Rng rng)
        {
            switch (run.Phase)
            {
                case RunPhase.Combat:
                    foreach (Hero hero in run.Combat.Heroes.ToList())
                    {
                        if (run.Phase != RunPhase.Combat) return;
                        if (UseRandomPlay) RandomBot.PlayTurn(run, hero.PlayerId, rng);
                        else GreedyBot.PlayTurn(run, hero.PlayerId, rng);
                    }
                    break;
                case RunPhase.Reward:
                    foreach (int playerId in run.RewardOffers.Keys.ToList())
                    {
                        List<string> offer = run.RewardOffers[playerId];
                        run.ChooseReward(playerId, offer.Count == 0 ? null : rng.Pick(offer));
                    }
                    break;
                case RunPhase.Camp:
                    foreach (HeroState hero in run.Heroes.ToList())
                    {
                        if (run.Phase != RunPhase.Camp || run.CampPicks.ContainsKey(hero.PlayerId)) continue;
                        PickCamp(run, hero, rng);
                    }
                    break;
            }
        }

        public static void PickCamp(Run run, HeroState hero, Rng rng)
        {
            List<string> forgeable = hero.Deck.Where(id => !Upgrades.IsUpgraded(id) && run.Catalog.Card(id).Type != CardType.Curse).Distinct().ToList();
            if (hero.Hp * 100 < hero.MaxHp * 65 || forgeable.Count == 0) run.ChooseCamp(hero.PlayerId, CampChoice.Repos);
            else run.ChooseCamp(hero.PlayerId, CampChoice.Forge, rng.Pick(forgeable));
        }
    }
}
