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
                        PickReward(run, playerId, rng, (p, c, r) => run.ChooseReward(p, c, r), (p, c) => run.ChooseRewardUpgrade(p, c));
                    break;
                case RunPhase.Camp:
                    foreach (HeroState hero in run.Heroes.ToList())
                    {
                        if (run.Phase != RunPhase.Camp || run.CampPicks.ContainsKey(hero.PlayerId)) continue;
                        PickCamp(run, hero, rng);
                    }
                    break;
                case RunPhase.PathChoice:
                    foreach (HeroState hero in run.Heroes.ToList())
                    {
                        if (run.Phase != RunPhase.PathChoice || run.PathVotes.ContainsKey(hero.PlayerId)) continue;
                        run.ChoosePath(hero.PlayerId, rng.Next(run.PathOptions.Count));
                    }
                    break;
                case RunPhase.Event:
                    foreach (HeroState hero in run.Heroes.ToList())
                    {
                        if (run.Phase != RunPhase.Event || run.EventPicks.ContainsKey(hero.PlayerId)) continue;
                        run.ChooseEventOption(hero.PlayerId, PickEventOption(run, hero, rng, false));
                    }
                    break;
            }
        }

        public static void PickReward(Run run, int playerId, Rng rng, System.Func<int, string, string, Result> choose, System.Func<int, string, Result> upgrade)
        {
            List<string> offer = run.RewardOffers[playerId];
            HeroState hero = run.HeroOf(playerId);
            if (!run.Catalog.FixedHand)
            {
                choose(playerId, offer.Count == 0 ? null : rng.Pick(offer), null);
                return;
            }
            List<string> replaceable = hero.Deck.Where(id => run.IsReplaceable(hero, id)).Distinct().ToList();
            List<string> upgradable = replaceable.Where(id => !Upgrades.IsUpgraded(id)).ToList();
            if (upgradable.Count > 0 && (offer.Count == 0 || rng.Next(100) < 50))
            {
                upgrade(playerId, rng.Pick(upgradable));
                return;
            }
            if (offer.Count == 0 || replaceable.Count == 0)
            {
                choose(playerId, null, null);
                return;
            }
            List<string> plain = replaceable.Where(id => !Upgrades.IsUpgraded(id)).ToList();
            choose(playerId, rng.Pick(offer), rng.Pick(plain.Count > 0 ? plain : replaceable));
        }

        public static int PickEventOption(Run run, HeroState hero, Rng rng, bool sabotage)
        {
            EventDef e = run.CurrentEvent;
            List<int> allowed = Enumerable.Range(0, e.Options.Count).Where(i => run.CanChooseEventOption(hero.PlayerId, i)).ToList();
            if (sabotage)
            {
                List<int> traitorOnly = allowed.Where(i => e.Options[i].TraitorOnly).ToList();
                if (traitorOnly.Count > 0) return traitorOnly[0];
            }
            List<int> safe = allowed.Where(i => !e.Options[i].TraitorOnly).ToList();
            bool wounded = hero.Hp * 100 < hero.MaxHp * 50;
            if (wounded)
            {
                int heal = safe.FirstOrDefault(i => e.Options[i].Success.Any(r => r.Kind == RunEffectKind.Heal));
                if (e.Options[heal].Success.Any(r => r.Kind == RunEffectKind.Heal)) return heal;
                List<int> painless = safe.Where(i => !e.Options[i].Success.Any(r => r.Kind == RunEffectKind.LoseHp)).ToList();
                if (painless.Count > 0) return rng.Pick(painless);
            }
            return rng.Pick(safe);
        }

        public static void PickCamp(Run run, HeroState hero, Rng rng)
        {
            List<string> forgeable = hero.Deck.Where(id => !Upgrades.IsUpgraded(id) || run.Catalog.Card(id).Type == CardType.Curse).Distinct().ToList();
            List<string> curses = forgeable.Where(id => run.Catalog.Card(id).Type == CardType.Curse).ToList();
            if (curses.Count > 0 && hero.Hp * 100 >= hero.MaxHp * 50) run.ChooseCamp(hero.PlayerId, CampChoice.Forge, curses[0]);
            else if (hero.Hp * 100 < hero.MaxHp * 65 || forgeable.Count == 0) run.ChooseCamp(hero.PlayerId, CampChoice.Repos);
            else run.ChooseCamp(hero.PlayerId, CampChoice.Forge, rng.Pick(forgeable));
        }
    }
}
