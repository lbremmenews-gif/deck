using System.Collections.Generic;

namespace Deck.Rules
{
    public static class Upgrades
    {
        public const string Suffix = "+";

        public static bool IsUpgraded(string cardId) => cardId.EndsWith(Suffix);

        public static CardDef Build(CardDef source)
        {
            var card = new CardDef
            {
                Id = source.Id + Suffix, Name = source.Name + Suffix, Text = source.Text, Cost = source.Cost,
                Type = source.Type, Target = source.Target
            };
            bool improved = false;
            foreach (EffectDef effect in source.Effects) card.Effects.Add(Improve(effect, ref improved));
            if (source.Ability != null) card.Ability = Improve(source.Ability, ref improved);
            if (source.Creature != null)
            {
                CreatureDef c = source.Creature;
                card.Creature = new CreatureDef
                {
                    Id = c.Id, Name = c.Name, Hp = c.Hp + (c.Hp + 1) / 2, Attack = c.Attack > 0 ? c.Attack + 1 : 0, Taunt = c.Taunt,
                    MarkEvery = c.MarkEvery, MarkedMultiplier = c.MarkedMultiplier, Ability = c.Ability == null ? null : Improve(c.Ability, ref improved)
                };
                improved = true;
            }
            if (!improved && card.Cost > 0) card.Cost--;
            card.Text = source.Text + (improved ? " (amélioré)" : " (coûte 1 de moins)");
            return card;
        }

        private static TriggeredDef Improve(TriggeredDef source, ref bool improved)
        {
            var ability = new TriggeredDef { Trigger = source.Trigger, OncePerTurn = source.OncePerTurn, OnlyIfHpBelow = source.OnlyIfHpBelow };
            foreach (EffectDef effect in source.Effects) ability.Effects.Add(Improve(effect, ref improved));
            return ability;
        }

        private static EffectDef Improve(EffectDef source, ref bool improved)
        {
            var effect = new EffectDef
            {
                Kind = source.Kind, Amount = source.Amount, Target = source.Target, MarkedMultiplier = source.MarkedMultiplier,
                ConsumeMark = source.ConsumeMark, RefId = source.RefId
            };
            switch (source.Kind)
            {
                case EffectKind.Damage:
                case EffectKind.Block:
                case EffectKind.Heal:
                case EffectKind.DamagePerMark:
                    effect.Amount = source.Amount + System.Math.Max(2, (source.Amount * 2 + 4) / 5);
                    improved = true;
                    break;
            }
            return effect;
        }
    }
}
