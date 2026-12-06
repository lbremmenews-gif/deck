using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules
{
    public static class RandomBot
    {
        public static void PlayTurn(Combat combat, int playerId, Rng rng)
        {
            Hero hero = combat.HeroOf(playerId);
            while (combat.Phase == Phase.PlayerTurn && hero != null && !hero.Downed && !hero.EndedTurn)
            {
                var options = new List<(CardInstance card, Unit target)>();
                foreach (CardInstance card in hero.Hand.Where(c => c.Def.Playable && c.Def.Cost <= hero.Energy))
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
                    combat.EndTurn(playerId);
                    return;
                }
                var pick = rng.Pick(options);
                combat.Play(playerId, pick.card.Id, pick.target.Id);
            }
        }
    }
}
