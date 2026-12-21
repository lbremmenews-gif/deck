using System.Collections.Generic;
using System.Linq;
using Deck.Rules;

namespace Deck.Authority
{
    /// <summary>
    /// L'habillage d'une carte pour l'interface (classe du cadre, type, picto), déduit de sa définition publique.
    /// Rien de secret : tout se lit sur la carte elle-même.
    /// </summary>
    public static class CardLook
    {
        private static readonly Dictionary<string, string> ClassFrames = new Dictionary<string, string>
        {
            { "bouffon", "rat" }, { "guerrier", "crapaud" }, { "pretre", "hibou" }, { "mage", "serpent" }
        };

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Catalog, Dictionary<string, string>> Owners = new System.Runtime.CompilerServices.ConditionalWeakTable<Catalog, Dictionary<string, string>>();

        public static string ClassOf(Catalog catalog, CardDef def)
        {
            if (def.Type == CardType.Curse) return "malediction";
            if (!Owners.TryGetValue(catalog, out Dictionary<string, string> owners))
            {
                owners = new Dictionary<string, string>();
                foreach (ClassDef cls in catalog.Classes.Values)
                {
                    if (!ClassFrames.TryGetValue(cls.Id, out string frame)) continue;
                    foreach (string id in cls.StarterDeck) owners[id] = frame;
                    if (catalog.RewardPools.TryGetValue(cls.Id, out List<string> pool))
                        foreach (string id in pool) owners[id] = frame;
                }
                Owners.Add(catalog, owners);
            }
            string baseId = Upgrades.IsUpgraded(def.Id) ? def.Id.Substring(0, def.Id.Length - Upgrades.Suffix.Length) : def.Id;
            return owners.TryGetValue(baseId, out string f) ? f : "neutre";
        }

        public static string TypeOf(CardDef def)
        {
            if (def.Type == CardType.Curse) return "Malédiction";
            if (def.Type == CardType.Creature || def.Type == CardType.Equipment || def.Type == CardType.Reaction) return "Pouvoir";
            return def.Effects.Any(e => e.Kind == EffectKind.Damage || e.Kind == EffectKind.DamagePerMark) ? "Attaque" : "Compétence";
        }

        public static string PictoOf(CardDef def)
        {
            if (def.Type == CardType.Curse) return "crane";
            if (def.Type == CardType.Creature) return "etoile";
            if (def.Type == CardType.Equipment) return "fleche";
            EffectDef main = def.Effects.FirstOrDefault();
            if (main == null) return def.Type == CardType.Reaction ? "bouclier" : "etoile";
            switch (main.Kind)
            {
                case EffectKind.Damage: return main.Target == Selector.AllEnemies ? "flamme" : "epee";
                case EffectKind.DamagePerMark: return "croc";
                case EffectKind.Block:
                case EffectKind.Ward: return "bouclier";
                case EffectKind.Heal: return "coeur";
                case EffectKind.Mark: return "oeil";
                case EffectKind.Taunt: return "couronne";
                case EffectKind.Draw: return "main";
                case EffectKind.GainEnergy:
                case EffectKind.SpellDiscount: return "eclair";
                case EffectKind.LoseEnergy: return "goutte";
                case EffectKind.AddCurse:
                case EffectKind.LoseHp: return "crane";
                default: return "etoile";
            }
        }
    }
}
