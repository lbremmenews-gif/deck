using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// « Va avec : … » : sous une carte proposée, les cartes du deck du joueur qui la nourrissent ou qu'elle nourrit.
    /// Chaque carte DONNE des choses (de l'Armure, une Marque, une Mue, des Babioles…) et en CHERCHE (« dégâts égaux à ton Armure »
    /// cherche de l'Armure). Deux cartes vont ensemble quand l'une donne ce que l'autre cherche. Tout se lit dans les effets de la carte :
    /// rien n'est écrit à la main, une carte neuve est rangée toute seule.
    public static class ArcanaLinks
    {
        private static readonly string[] MarkTag = { "entaille", "brulure", "aveu", "gage" };

        /// Ce que la carte donne (Gives) et ce qu'elle cherche (Wants). Les mots sont des clés, pas des textes à afficher.
        public static void Tags(ArcanaCard d, HashSet<string> gives, HashSet<string> wants)
        {
            if (d.Exhaust) gives.Add("mue");
            if (d.Retain) { gives.Add("garde"); wants.Add("garde"); }
            if (d.CostX) wants.Add("energie");
            if (d.EndTurnHpLoss > 0) gives.Add("pv");
            if (d.Kind == CardKind.Attaque && d.Cost == 0 && !d.CostX) { gives.Add("attaques"); gives.Add("zero"); }
            // Une carte chère est celle qu'on veut copier ou jouer deux fois.
            if (d.Cost >= 2 && !d.CostX && d.Kind != CardKind.Pouvoir && d.Kind != CardKind.Malediction) gives.Add("gros");
            if (d.CostRule == CostRule.PerExhaustAnyone) wants.Add("mue");
            if (d.CostRule == CostRule.PerKept) wants.Add("garde");
            foreach (Fx f in d.Effects)
            {
                switch (f.Op)
                {
                    case Op.Armor: gives.Add("armure"); break;
                    case Op.DoubleArmor: case Op.GiveArmorEqual: wants.Add("armure"); break;
                    case Op.Mark: gives.Add(MarkTag[(int)f.Suit]); break;
                    case Op.Decoction: gives.Add("brulure"); break;
                    case Op.DoubleMark: wants.Add(MarkTag[(int)f.Suit]); break;
                    case Op.TriggerBurn: case Op.BurnExplode: wants.Add("brulure"); break;
                    case Op.CashGage: wants.Add("gage"); break;
                    case Op.ConsumeMarks: foreach (string m in MarkTag) wants.Add(m); break;
                    case Op.ExhaustPick: case Op.ExhaustRandom: case Op.ExhaustHand: case Op.ExhaustNonAttacks: case Op.ExhaustCurses: gives.Add("mue"); break;
                    case Op.AddCard:
                        if (f.CardId == "babiole") { gives.Add("babiole"); gives.Add("attaques"); gives.Add("zero"); }
                        if (f.CardId == "bouchee") gives.Add("bouchee");
                        break;
                    // Refonte du 10 décembre
                    case Op.FreeKept: case Op.AgeKept: wants.Add("garde"); break;
                    case Op.CopyAllyLast: gives.Add("copie"); break;
                    case Op.Gobble: gives.Add("bouchee"); break;
                    case Op.Devour: gives.Add("bouchee"); wants.Add("familier"); break;
                    case Op.Knife: wants.Add("zero"); break;
                    case Op.Light: gives.Add("cierge"); break;
                    case Op.Blow: case Op.CandlesAct: wants.Add("cierge"); break;
                    case Op.Summon: gives.Add("familier"); break;
                    case Op.Bite: case Op.Feed: wants.Add("familier"); if (f.CardId != null) gives.Add("familier"); break;
                    case Op.Forge: gives.Add("forge"); break;
                    case Op.Recall: wants.Add("forge"); break;
                    case Op.RetainHand: gives.Add("garde"); break;
                    case Op.Form: gives.Add("forme"); wants.Add("forme"); break;
                    case Op.LoseHp: gives.Add("pv"); wants.Add("soin"); break;
                    case Op.Heal: case Op.Drain: case Op.HealWoundedAny: gives.Add("soin"); break;
                    case Op.Energy: case Op.EnergyNext: gives.Add("energie"); break;
                    case Op.Damage: if (f.Hits >= 2) { gives.Add("attaques"); wants.Add("force"); } break;
                    case Op.Force: gives.Add("force"); break;
                    case Op.TempForce: if (f.Sel == Sel.Self) gives.Add("force"); break;
                    case Op.Thorns: case Op.TempThorns: wants.Add("cible"); break;
                    case Op.Taunt: gives.Add("cible"); break;
                    case Op.Draw: if (f.Amount >= 2 && f.Sel == Sel.Self) gives.Add("pioche"); break;
                    case Op.EchoNext: wants.Add("gros"); break;
                    case Op.CopyPick: case Op.CopyHand: wants.Add("gros"); gives.Add("copie"); break;
                    case Op.Bubble: gives.Add("bulle"); break;
                    case Op.Pop: wants.Add("bulle"); break;
                    case Op.Slip: gives.Add("glissant"); break;
                    case Op.Fish: wants.Add("gros"); gives.Add("peche"); break;
                    case Op.DiscardPick: case Op.DiscardHand: gives.Add("defausse"); break;
                    case Op.Fang: gives.Add("croc"); break;
                    case Op.DogBite: wants.Add("croc"); gives.Add("morsure"); if (f.Candle == 1) wants.Add("proie"); break;
                    case Op.Prey: gives.Add("proie"); break;
                }
                switch (f.Scale)
                {
                    case Scale.Armor: wants.Add("armure"); break;
                    case Scale.MarkOnTarget: case Scale.DoubleIfMarked: wants.Add(MarkTag[(int)f.Suit]); break;
                    case Scale.GageOnTarget: wants.Add("gage"); break;
                    case Scale.SuitsOnTarget: foreach (string m in MarkTag) wants.Add(m); break;
                    case Scale.AttacksPlayed: wants.Add("attaques"); break;
                    case Scale.CardsPlayed: wants.Add("zero"); wants.Add("pioche"); break;
                    case Scale.CreatedThisTurn: wants.Add("babiole"); wants.Add("copie"); break;
                    case Scale.Belly: wants.Add("bouchee"); break;
                    case Scale.ExhaustPile: wants.Add("mue"); break;
                    case Scale.Kept: wants.Add("garde"); break;
                    case Scale.Forge: wants.Add("forge"); break;
                    case Scale.MissingHp: wants.Add("pv"); break;
                    case Scale.Bubbles: wants.Add("bulle"); break;
                    case Scale.DiscardPile: wants.Add("defausse"); break;
                    case Scale.Slip: wants.Add("glissant"); break;
                    case Scale.DoubleIfPrey: wants.Add("proie"); break;
                }
                if (f.IfExhausted) wants.Add("mue");
            }
            switch (d.Passive)
            {
                case PassiveKind.KeepArmor: case PassiveKind.KeepArmorHalf: case PassiveKind.OnArmorGainDamage: case PassiveKind.ShareArmorHalf: wants.Add("armure"); break;
                case PassiveKind.TurnBabiole: case PassiveKind.FightBabiole: gives.Add("babiole"); gives.Add("attaques"); gives.Add("zero"); break;
                case PassiveKind.KeptFast: case PassiveKind.KeptEnergy: case PassiveKind.EndTurnDamagePerKept: case PassiveKind.KeptAct: wants.Add("garde"); break;
                case PassiveKind.CreateArmor: wants.Add("babiole"); wants.Add("copie"); break;
                case PassiveKind.FirstCardTwice: wants.Add("gros"); break;
                case PassiveKind.DrawDamage: wants.Add("pioche"); break;
                case PassiveKind.BabioleBonus: case PassiveKind.BabioleAoe: wants.Add("babiole"); break;
                case PassiveKind.ArmorPerCardPlayed: case PassiveKind.DamagePerCardPlayed: case PassiveKind.ZeroTwice: wants.Add("zero"); break;
                case PassiveKind.ArmorOnExhaust: case PassiveKind.DrawOnExhaust: case PassiveKind.DrawOnFirstExhaust: case PassiveKind.ExhaustDamageAll: wants.Add("mue"); break;
                case PassiveKind.ExhaustFeeds: wants.Add("mue"); wants.Add("familier"); break;
                case PassiveKind.ExhaustBurnAll: wants.Add("mue"); gives.Add("brulure"); break;
                case PassiveKind.TurnSummon: gives.Add("familier"); break;
                case PassiveKind.FamiliarTwice: wants.Add("familier"); break;
                case PassiveKind.TurnBurnAll: gives.Add("brulure"); break;
                case PassiveKind.BurnNoDecay: wants.Add("brulure"); break;
                case PassiveKind.SwordGash: case PassiveKind.SwordAoe: case PassiveKind.SwordTwice: case PassiveKind.SwordFree: wants.Add("forge"); break;
                case PassiveKind.TurnForge: gives.Add("forge"); break;
                case PassiveKind.EndTurnArmorPerHandCard: case PassiveKind.NoDiscard: wants.Add("garde"); break;
                case PassiveKind.CandleSlot: case PassiveKind.EternalCandles: wants.Add("cierge"); break;
                case PassiveKind.CandleOnKept: wants.Add("cierge"); wants.Add("garde"); break;
                case PassiveKind.BleedForce: case PassiveKind.HurtForce: wants.Add("pv"); gives.Add("force"); break;
                case PassiveKind.LowHpEnergy: wants.Add("pv"); gives.Add("energie"); break;
                case PassiveKind.KeepEnergy: gives.Add("energie"); break;
                case PassiveKind.FormEnergy: case PassiveKind.ShadowAoe: wants.Add("forme"); break;
                case PassiveKind.HitGash: gives.Add("entaille"); break;
                case PassiveKind.SwallowAoe: case PassiveKind.SwallowDraw: wants.Add("bouchee"); break;
                case PassiveKind.HurtForge: wants.Add("pv"); gives.Add("forge"); break;
                case PassiveKind.BabioleGage: wants.Add("babiole"); gives.Add("gage"); break;
                case PassiveKind.BubbleGrow: case PassiveKind.BubbleTwice: wants.Add("bulle"); break;
                case PassiveKind.TurnBubble: gives.Add("bulle"); break;
                case PassiveKind.SlipBubble: wants.Add("glissant"); gives.Add("bulle"); break;
                case PassiveKind.TurnSlip: gives.Add("glissant"); break;
                case PassiveKind.FishDamage: wants.Add("peche"); break;
                case PassiveKind.BiteEvery: case PassiveKind.BiteTwice: case PassiveKind.BiteAll: case PassiveKind.BiteArmor: wants.Add("morsure"); wants.Add("croc"); break;
                case PassiveKind.TurnFang: case PassiveKind.HurtFang: gives.Add("croc"); break;
                case PassiveKind.GuardBite: gives.Add("morsure"); wants.Add("croc"); break;
                case PassiveKind.PreyShare: case PassiveKind.PreyMore: wants.Add("proie"); break;
            }
        }

        /// Combien de liens entre deux cartes : ce que l'une donne et que l'autre cherche, dans les deux sens.
        public static int Bond(ArcanaCard a, ArcanaCard b)
        {
            if (a == null || b == null || a.Id == b.Id) return 0;
            HashSet<string> ga = new HashSet<string>(), wa = new HashSet<string>(), gb = new HashSet<string>(), wb = new HashSet<string>();
            Tags(a, ga, wa); Tags(b, gb, wb);
            return ga.Count(wb.Contains) + gb.Count(wa.Contains);
        }

        /// Les cartes du deck qui vont avec cette carte, les plus liées d'abord (au plus max, sans doublon).
        /// Une carte gagnée passe avant une carte de départ : c'est elle que le joueur a choisie.
        public static List<ArcanaCard> GoesWith(ArcanaCard card, IEnumerable<CardInst> deck, int max = 3)
        {
            if (card == null || deck == null) return new List<ArcanaCard>();
            return deck.Select(c => c.Def).Where(d => d.Kind != CardKind.Malediction).GroupBy(d => d.Id).Select(g => g.First())
                .Select(d => new { d, n = Bond(card, d) }).Where(x => x.n > 0)
                .OrderByDescending(x => x.d.Rarity == Rarity.Depart ? 0 : 1).ThenByDescending(x => x.n).ThenBy(x => x.d.Name)
                .Take(max).Select(x => x.d).ToList();
        }

        /// La ligne à écrire sous la carte (« Va avec : Écrasement, Forteresse. »). Null : rien dans le deck ne va avec elle.
        public static string Line(ArcanaCard card, IEnumerable<CardInst> deck, int max = 3)
        {
            List<ArcanaCard> with = GoesWith(card, deck, max);
            return with.Count == 0 ? null : "Va avec : " + string.Join(", ", with.Select(d => d.Name)) + ".";
        }
    }
}
