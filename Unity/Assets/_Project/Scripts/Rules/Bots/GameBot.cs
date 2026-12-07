using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules
{
    public sealed class GameBot
    {
        public int AllySkillPercent = 50;
        public int TraitorPowerPercent = 60;
        public int TraitorSloppyPercent = 40;
        public int TraitorDefilePercent = 50;

        public void Step(Game game, Rng rng)
        {
            Run run = game.Run;
            switch (run.Phase)
            {
                case RunPhase.Combat:
                    foreach (Hero hero in run.Combat.Heroes.ToList())
                    {
                        if (run.Phase != RunPhase.Combat) return;
                        Combat combat = run.Combat;
                        if (game.IsTraitor(hero.PlayerId)) TryPower(game, combat, hero, rng);
                        if (run.Phase != RunPhase.Combat) return;
                        bool sloppy = game.IsTraitor(hero.PlayerId) && rng.Next(100) < TraitorSloppyPercent;
                        if (sloppy) RandomBot.PlayTurn(combat, hero.PlayerId, rng, (p, c, t) => game.Play(p, c, t), p => game.EndTurn(p));
                        else GreedyBot.PlayTurn(combat, hero.PlayerId, rng, (p, c, t) => game.Play(p, c, t), p => game.EndTurn(p));
                    }
                    break;
                case RunPhase.Reward:
                    foreach (int playerId in run.RewardOffers.Keys.ToList())
                        RunBot.PickReward(run, playerId, rng, (p, c, r) => game.ChooseReward(p, c, r), (p, c) => game.ChooseRewardUpgrade(p, c));
                    break;
                case RunPhase.PathChoice:
                    foreach (HeroState hero in run.Heroes.ToList())
                    {
                        if (run.Phase != RunPhase.PathChoice || run.PathVotes.ContainsKey(hero.PlayerId)) continue;
                        game.ChoosePath(hero.PlayerId, rng.Next(run.PathOptions.Count));
                    }
                    break;
                case RunPhase.Event:
                    foreach (HeroState hero in run.Heroes.ToList())
                    {
                        if (run.Phase != RunPhase.Event || run.EventPicks.ContainsKey(hero.PlayerId)) continue;
                        bool sabotage = game.IsTraitor(hero.PlayerId) && rng.Next(100) < TraitorDefilePercent;
                        game.ChooseEventOption(hero.PlayerId, RunBot.PickEventOption(run, hero, rng, sabotage));
                    }
                    break;
                case RunPhase.Camp:
                    foreach (HeroState hero in run.Heroes.ToList())
                    {
                        if (run.Phase != RunPhase.Camp || run.CampPicks.ContainsKey(hero.PlayerId)) continue;
                        if (game.IsTraitor(hero.PlayerId) && rng.Next(100) < TraitorDefilePercent)
                            game.ChooseCamp(hero.PlayerId, rng.Next(3) == 0 ? CampChoice.Etouffer : CampChoice.Souiller);
                        else RunBot.PickCamp(run, hero, rng);
                    }
                    break;
                case RunPhase.Vote:
                    foreach (HeroState hero in run.Heroes.ToList())
                    {
                        if (run.Phase != RunPhase.Vote || game.Votes.ContainsKey(hero.PlayerId)) continue;
                        List<int> others = run.Heroes.Select(h => h.PlayerId).Where(id => id != hero.PlayerId).ToList();
                        int suspect;
                        if (game.IsTraitor(hero.PlayerId)) suspect = rng.Pick(others);
                        else if (game.TraitorPlayerId >= 0 && rng.Next(100) < AllySkillPercent) suspect = game.TraitorPlayerId;
                        else suspect = rng.Pick(others);
                        game.Vote(hero.PlayerId, suspect);
                    }
                    break;
            }
        }

        private void TryPower(Game game, Combat combat, Hero traitor, Rng rng)
        {
            if (traitor.Downed || combat.TraitorCharges <= 0 || !combat.CanUsePowerThisRound || rng.Next(100) >= TraitorPowerPercent) return;
            List<Hero> allies = combat.Heroes.Where(h => h.Alive && h != traitor).ToList();
            if (allies.Count == 0) return;
            var kinds = new List<ShadowKind> { ShadowKind.Malefice, ShadowKind.Siphon, ShadowKind.FauxPas };
            List<Monster> attackers = combat.Monsters.Where(m => m.Alive && m.Intent != null && m.Intent.Kind == MoveKind.Attack).ToList();
            if (attackers.Count > 0) kinds.Add(ShadowKind.Murmure);
            ShadowKind kind = rng.Pick(kinds);
            Hero target = kind == ShadowKind.Murmure ? allies.OrderBy(h => h.Hp + h.Block).First() : rng.Pick(allies);
            game.UsePower(traitor.PlayerId, kind, target.Id, kind == ShadowKind.Murmure ? rng.Pick(attackers).Id : -1);
        }
    }
}
