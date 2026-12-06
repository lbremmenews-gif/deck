using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules
{
    public static class RandomBot
    {
        public static void PlayTurn(Combat combat, int playerId, Rng rng)
        {
            PlayTurn(combat, playerId, rng, (p, c, t) => combat.Play(p, c, t), p => combat.EndTurn(p));
        }

        public static void PlayTurn(Run run, int playerId, Rng rng)
        {
            PlayTurn(run.Combat, playerId, rng, (p, c, t) => run.Play(p, c, t), p => run.EndTurn(p));
        }

        public static void PlayTurn(Combat combat, int playerId, Rng rng, System.Func<int, int, int, Result> play, System.Func<int, Result> endTurn)
        {
            Hero hero = combat.HeroOf(playerId);
            while (combat.Phase == Phase.PlayerTurn && hero != null && !hero.Downed && !hero.EndedTurn)
            {
                var options = new List<(CardInstance card, Unit target)>();
                foreach (CardInstance card in hero.Hand.Where(c => c.Def.Playable && combat.CostOf(hero, c.Def) <= hero.Energy))
                {
                    if (card.Def.Target == TargetKind.None || card.Def.Target == TargetKind.Self)
                    {
                        options.Add((card, hero));
                        continue;
                    }
                    foreach (Unit unit in combat.AllUnits.Where(u => combat.IsValidTarget(hero, card.Def, u)))
                        options.Add((card, unit));
                }
                if (options.Count == 0)
                {
                    endTurn(playerId);
                    return;
                }
                var pick = rng.Pick(options);
                play(playerId, pick.card.Id, pick.target.Id);
            }
        }
    }
}
