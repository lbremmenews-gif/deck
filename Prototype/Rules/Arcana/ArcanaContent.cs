using System.Collections.Generic;

namespace Deck.Rules.Arcana
{
    public static class ArcanaContent
    {
        public const string Crapaud = "crapaud";
        public const string Rat = "rat";
        public const string Hibou = "hibou";
        public const string Serpent = "serpent";

        private static Fx F(Op op, int amount = 0, Sel sel = Sel.Target, Suit suit = Suit.Epee, int hits = 1, int per = 0)
        {
            return new Fx { Op = op, Amount = amount, Sel = sel, Suit = suit, Hits = hits, Per = per };
        }

        private static Fx Dmg(int amount, Sel sel = Sel.Target, int hits = 1) => F(Op.Damage, amount, sel, Suit.Epee, hits);
        private static Fx Put(Suit suit, int amount, Sel sel = Sel.Target) => F(Op.ApplySuit, amount, sel, suit);

        private static PowerCard Card(string cls, string id, string name, int cd, int start, PowerTarget target, string text,
            PassiveKind passive, int passiveValue, string passiveName, string passiveText, params Fx[] fx)
        {
            return new PowerCard
            {
                Id = id, ClassId = cls, Name = name, Cooldown = cd, StartCooldown = start, Target = target, Text = text,
                Passive = passive, PassiveValue = passiveValue, PassiveName = passiveName, PassiveText = passiveText,
                Effects = new List<Fx>(fx)
            };
        }

        private static Graft G(string cls, string id, string name, Rarity rarity, string text, Needs needs = Needs.Any)
        {
            return new Graft { Id = id, ClassId = cls, Name = name, Rarity = rarity, Text = text, Needs = needs };
        }

        private static Move M(MoveOp op, int amount = 0, int hits = 1) => new Move { Op = op, Amount = amount, Hits = hits };

        public static ArcanaCatalog Build()
        {
            var c = new ArcanaCatalog();
            Cards(c);
            Loot(c);
            Grafts(c);
            Bestiary(c);
            c.Add(new HeroClass { Id = Crapaud, Name = "Crapaud", Animal = "crapaud", Arcana = "Le Chariot", MaxHp = 58, Suit = Suit.Epee,
                Cards = { "langue", "peau", "ecrasement", "chariot" }, Loot = { "enclume", "gobeur", "rempart" },
                Grafts = { "g_aiguise", "g_enclume", "g_reflexes", "g_carapace", "g_tambour", "g_roue", "g_gloutonnerie", "g_furie" } });
            c.Add(new HeroClass { Id = Rat, Name = "Rat", Animal = "rat", Arcana = "Le Mat", MaxHp = 42, Suit = Suit.Denier,
                Cards = { "pickpocket", "bonneteau", "fausse_piece", "mat" }, Loot = { "usurier", "grelots", "poche_percee" },
                Grafts = { "g_interets", "g_doigts", "g_lame", "g_recel", "g_complice", "g_jackpot", "g_encaissement", "g_singe" } });
            c.Add(new HeroClass { Id = Hibou, Name = "Hibou", Animal = "hibou", Arcana = "Le Pape", MaxHp = 44, Suit = Suit.Coupe,
                Cards = { "hululement", "confession", "absolution", "pape" }, Loot = { "calice_plein", "matines", "encensoir" },
                Grafts = { "g_baume", "g_vepres", "g_calice", "g_plumes", "g_sermon", "g_miracle", "g_charite", "g_purification" } });
            c.Add(new HeroClass { Id = Serpent, Name = "Serpent", Animal = "serpent", Arcana = "Le Bateleur", MaxHp = 40, Suit = Suit.Baton,
                Cards = { "crachat", "mue", "regard", "bateleur" }, Loot = { "brasier", "constriction", "alambic" },
                Grafts = { "g_tison", "g_sangfroid", "g_crocs", "g_ecailles", "g_miroir", "g_ouroboros", "g_combustion", "g_eparpillement" } });
            return c;
        }

        private static void Cards(ArcanaCatalog c)
        {
            c.Add(Card(Crapaud, "langue", "Coup de Langue", 1, 0, PowerTarget.Enemy, "5 dégâts. Pose 1 Entaille.",
                PassiveKind.BonusVsAttackIntent, 3, "Gobe-mouche", "+3 dégâts contre un monstre qui s'apprête à attaquer.",
                Dmg(5), Put(Suit.Epee, 1)));
            c.Add(Card(Crapaud, "peau", "Peau de Pierre", 3, 0, PowerTarget.Self, "Provoque tous les monstres. +8 armure.",
                PassiveKind.RageOnArmorLoss, 3, "Carapace hargneuse", "Chaque coup encaissé par ton armure donne 1 Rage (max 3). Ton prochain coup fait +3 par Rage.",
                F(Op.Taunt), F(Op.Armor, 8, Sel.Self)));
            c.Add(Card(Crapaud, "ecrasement", "Écrasement", 3, 1, PowerTarget.Enemy, "9 dégâts, +4 par type de Présage sur la cible.",
                PassiveKind.StartArmor, 5, "Marécage", "Tu commences chaque combat avec 5 armure.",
                Dmg(9), F(Op.BonusPerSuitType, per: 4)));
            c.Add(Card(Crapaud, "chariot", "VII · Le Chariot", 5, 2, PowerTarget.AllEnemies, "6 dégâts à tous les monstres. Pose 2 Entailles à tous.",
                PassiveKind.ReadyBelowHalf, 1, "Second souffle", "La première fois que tu passes sous la moitié de tes PV, cette carte est prête.",
                Dmg(6, Sel.AllEnemies), Put(Suit.Epee, 2, Sel.AllEnemies)));

            c.Add(Card(Rat, "pickpocket", "Pickpocket", 1, 0, PowerTarget.Enemy, "3 dégâts. Pose 2 Dettes.",
                PassiveKind.DebtSpreadOnDeath, 1, "Héritage", "Quand un monstre endetté meurt, sa Dette passe à un autre monstre.",
                Dmg(3), Put(Suit.Denier, 2)));
            c.Add(Card(Rat, "bonneteau", "Bonneteau", 3, 1, PowerTarget.Enemy, "Échange l'intention de la cible avec celle du monstre le moins dangereux. Pose 2 Dettes.",
                PassiveKind.AnonymousFirst, 1, "Main leste", "Ta première carte de chaque tour est jouée anonymement : les autres voient « Quelqu'un ».",
                F(Op.SwapIntent), Put(Suit.Denier, 2)));
            c.Add(Card(Rat, "fausse_piece", "Fausse Pièce", 2, 0, PowerTarget.None, "Copie le dernier pouvoir joué par un allié ce tour, greffes comprises.",
                PassiveKind.ArmorOnActivate, 1, "Esquive", "+1 armure chaque fois que tu actives une carte.",
                F(Op.CopyLastAllyPower)));
            c.Add(Card(Rat, "mat", "0 · Le Mat", 4, 1, PowerTarget.Enemy, "Encaisse toute la Dette de la cible : 4 dégâts par Dette.",
                PassiveKind.ArmorOnDebtCollected, 1, "Magot", "Tu gagnes 1 armure par Dette encaissée.",
                F(Op.CollectDebt, per: 4)));

            c.Add(Card(Hibou, "hululement", "Hululement", 1, 0, PowerTarget.Ally, "Soigne 3 PV et donne 2 armure à un allié.",
                PassiveKind.HealRotationBonus, 2, "Tournée", "+2 soin si la cible n'est pas celle de ton soin précédent.",
                F(Op.Heal, 3), F(Op.Armor, 2)));
            c.Add(Card(Hibou, "confession", "Confession", 2, 0, PowerTarget.Enemy, "4 dégâts. Pose 2 Aveux.",
                PassiveKind.RevealIntents, 1, "Œil de nuit", "Les intentions cachées des monstres sont révélées à toute l'équipe.",
                Dmg(4), Put(Suit.Coupe, 2)));
            c.Add(Card(Hibou, "absolution", "Absolution", 3, 1, PowerTarget.Ally, "Purifie les cartes maudites d'un allié, réduit de 2 sa plus longue recharge, +3 armure.",
                PassiveKind.EmpowerAllyOnHeal, 2, "Bénédiction", "Un allié que tu soignes fait +2 dégâts à son prochain coup.",
                F(Op.Cleanse), F(Op.ReduceAllyLongestCooldown, 2), F(Op.Armor, 3)));
            c.Add(Card(Hibou, "pape", "V · Le Pape", 5, 2, PowerTarget.AllHeroes, "Soigne 5 PV à toute l'équipe. Personne ne peut mourir ce tour.",
                PassiveKind.ReduceOnAllyLow, 1, "Veille", "Quand un allié passe sous 25 % de ses PV, la recharge de cette carte baisse de 1.",
                F(Op.Heal, 5, Sel.AllHeroes), F(Op.DeathWard, 0, Sel.AllHeroes)));

            c.Add(Card(Serpent, "crachat", "Crachat de Braise", 1, 0, PowerTarget.Enemy, "2 dégâts. Pose 2 Brûlures.",
                PassiveKind.SuitBonus, 1, "Venin ardent", "Chaque fois que tu poses des Brûlures, tu en poses 1 de plus.",
                Dmg(2), Put(Suit.Baton, 2)));
            c.Add(Card(Serpent, "mue", "Mue de Fumée", 3, 0, PowerTarget.AllEnemies, "Pose 1 Brûlure à tous les monstres et les affaiblit de 25 % ce tour.",
                PassiveKind.SmokeBonus, 1, "Nuée", "+1 Brûlure s'il reste au moins 3 monstres.",
                Put(Suit.Baton, 1, Sel.AllEnemies), F(Op.Weaken, 25, Sel.AllEnemies)));
            c.Add(Card(Serpent, "regard", "Regard Hypnotique", 4, 1, PowerTarget.Enemy, "Annule l'action de la cible ce tour. 4 dégâts.",
                PassiveKind.BonusPerSuitTypeOnTarget, 2, "Alchimie", "Tes coups font +2 par type de Présage sur la cible.",
                F(Op.Stun), Dmg(4)));
            c.Add(Card(Serpent, "bateleur", "I · Le Bateleur", 5, 2, PowerTarget.Enemy, "8 dégâts, puis les Présages de la cible se déclenchent tout de suite.",
                PassiveKind.BurnTickBonus, 2, "Braises", "Les Brûlures font 2 dégâts de plus à chaque fin de tour.",
                Dmg(8), F(Op.ResolveNow)));
            foreach (string id in new[] { "chariot", "mat", "pape", "bateleur" }) c.Cards[id].IsUltimate = true;
        }

        private static void Loot(ArcanaCatalog c)
        {
            c.Add(Card(Crapaud, "enclume", "L'Enclume", 2, 0, PowerTarget.Enemy, "8 dégâts. Pose 3 Entailles.",
                PassiveKind.SuitBonus, 1, "Fil du rasoir", "Chaque fois que tu poses des Entailles, tu en poses 1 de plus.",
                Dmg(8), Put(Suit.Epee, 3)));
            c.Add(Card(Crapaud, "gobeur", "Gobe-Tout", 3, 0, PowerTarget.Enemy, "12 dégâts. Vole l'armure de la cible.",
                PassiveKind.ArmorOnActivate, 2, "Peau épaisse", "+2 armure chaque fois que tu actives une carte.",
                F(Op.StealArmor), Dmg(12)));
            c.Add(Card(Crapaud, "rempart", "Rempart de Vase", 3, 0, PowerTarget.AllHeroes, "+6 armure à toute l'équipe. Provoque.",
                PassiveKind.StartArmor, 8, "Douves", "Tu commences chaque combat avec 8 armure.",
                F(Op.Armor, 6, Sel.AllHeroes), F(Op.Taunt)));

            c.Add(Card(Rat, "usurier", "L'Usurier", 2, 0, PowerTarget.AllEnemies, "Pose 2 Dettes à tous les monstres.",
                PassiveKind.SuitBonus, 1, "Taux variable", "Chaque fois que tu poses des Dettes, tu en poses 1 de plus.",
                Put(Suit.Denier, 2, Sel.AllEnemies)));
            c.Add(Card(Rat, "grelots", "Grelots", 2, 0, PowerTarget.Enemy, "3 coups de 1 à 5 dégâts. Pose 1 Dette.",
                PassiveKind.ArmorOnActivate, 1, "Pirouette", "+1 armure chaque fois que tu actives une carte.",
                F(Op.RandomDamage, 5, hits: 3), Put(Suit.Denier, 1)));
            c.Add(Card(Rat, "poche_percee", "Poche Percée", 3, 0, PowerTarget.Ally, "Réduit de 1 toutes les recharges d'un allié.",
                PassiveKind.AnonymousFirst, 1, "Main leste", "Ta première carte de chaque tour est jouée anonymement.",
                F(Op.ReduceCooldowns, 1)));

            c.Add(Card(Hibou, "calice_plein", "Calice Plein", 2, 0, PowerTarget.Enemy, "Pose 4 Aveux.",
                PassiveKind.SuitBonus, 1, "Longue confession", "Chaque fois que tu poses des Aveux, tu en poses 1 de plus.",
                Put(Suit.Coupe, 4)));
            c.Add(Card(Hibou, "matines", "Matines", 3, 0, PowerTarget.AllHeroes, "+5 armure à toute l'équipe. Le prochain coup de chacun fait +3.",
                PassiveKind.HealRotationBonus, 3, "Tournée", "+3 soin si la cible n'est pas celle de ton soin précédent.",
                F(Op.Armor, 5, Sel.AllHeroes), F(Op.Empower, 3, Sel.AllHeroes)));
            c.Add(Card(Hibou, "encensoir", "Encensoir", 2, 0, PowerTarget.Enemy, "6 dégâts. Soigne 5 PV à l'allié le plus blessé.",
                PassiveKind.RevealIntents, 1, "Œil de nuit", "Les intentions cachées des monstres sont révélées à toute l'équipe.",
                Dmg(6), F(Op.Heal, 5, Sel.MostWoundedHero)));

            c.Add(Card(Serpent, "brasier", "Brasier", 3, 0, PowerTarget.Enemy, "Pose 7 Brûlures.",
                PassiveKind.SuitBonus, 1, "Venin ardent", "Chaque fois que tu poses des Brûlures, tu en poses 1 de plus.",
                Put(Suit.Baton, 7)));
            c.Add(Card(Serpent, "constriction", "Constriction", 3, 0, PowerTarget.Enemy, "Affaiblit la cible de 50 % ce tour. 6 dégâts.",
                PassiveKind.BonusPerSuitTypeOnTarget, 2, "Alchimie", "Tes coups font +2 par type de Présage sur la cible.",
                F(Op.Weaken, 50), Dmg(6)));
            c.Add(Card(Serpent, "alambic", "Alambic", 2, 0, PowerTarget.Enemy, "4 dégâts, +5 par type de Présage sur la cible.",
                PassiveKind.BurnTickBonus, 1, "Tisons", "Les Brûlures font 1 dégât de plus à chaque fin de tour.",
                Dmg(4), F(Op.BonusPerSuitType, per: 5)));
        }

        private static void Grafts(ArcanaCatalog c)
        {
            Graft g;
            g = G(Crapaud, "g_aiguise", "Aiguisé", Rarity.Commune, "+3 dégâts.", Needs.Damage); g.DamageBonus = 3; c.Add(g);
            g = G(Crapaud, "g_enclume", "Marteau", Rarity.Commune, "Pose 1 Entaille de plus sur la cible.", Needs.Enemy); g.Extra.Add(Put(Suit.Epee, 1)); c.Add(g);
            g = G(Crapaud, "g_reflexes", "Réflexes", Rarity.Commune, "Recharge -1.", Needs.LongCooldown); g.CooldownDelta = -1; c.Add(g);
            g = G(Crapaud, "g_carapace", "Carapace", Rarity.Commune, "+2 armure chaque fois que tu actives une carte."); g.Passive = PassiveKind.ArmorOnActivate; g.PassiveValue = 2; c.Add(g);
            g = G(Crapaud, "g_tambour", "Tambour de guerre", Rarity.Rare, "Le prochain coup de chaque allié fait +2."); g.Extra.Add(F(Op.Empower, 2, Sel.AllHeroes)); c.Add(g);
            g = G(Crapaud, "g_roue", "Roue du Chariot", Rarity.Legendaire, "4 dégâts aux autres monstres.", Needs.Enemy); g.Extra.Add(Dmg(4, Sel.OtherEnemies)); c.Add(g);
            g = G(Crapaud, "g_gloutonnerie", "Gloutonnerie", Rarity.Rare, "+6 dégâts. Dévore ensuite tous les Présages de la cible (1 dégât chacun).", Needs.Damage); g.DamageBonus = 6; g.Flags = GraftFlag.ConsumeSuitsAfter; g.Trap = true; c.Add(g);
            g = G(Crapaud, "g_furie", "Furie aveugle", Rarity.Commune, "+5 dégâts, mais la cible est tirée au hasard.", Needs.Damage); g.DamageBonus = 5; g.Flags = GraftFlag.RandomTarget; g.Trap = true; c.Add(g);

            g = G(Rat, "g_interets", "Intérêts", Rarity.Commune, "Pose 1 Dette de plus sur la cible.", Needs.Enemy); g.Extra.Add(Put(Suit.Denier, 1)); c.Add(g);
            g = G(Rat, "g_doigts", "Doigts agiles", Rarity.Commune, "Recharge -1.", Needs.LongCooldown); g.CooldownDelta = -1; c.Add(g);
            g = G(Rat, "g_lame", "Lame cachée", Rarity.Commune, "+3 dégâts.", Needs.Damage); g.DamageBonus = 3; c.Add(g);
            g = G(Rat, "g_recel", "Recel", Rarity.Rare, "Vole l'armure de la cible.", Needs.Enemy); g.Extra.Add(F(Op.StealArmor)); c.Add(g);
            g = G(Rat, "g_complice", "Complice", Rarity.Rare, "+3 armure à l'allié le plus blessé."); g.Extra.Add(F(Op.Armor, 3, Sel.MostWoundedHero)); c.Add(g);
            g = G(Rat, "g_jackpot", "Jackpot", Rarity.Legendaire, "Un coup de plus : 1 à 12 dégâts.", Needs.Enemy); g.Extra.Add(F(Op.RandomDamage, 12)); c.Add(g);
            g = G(Rat, "g_encaissement", "Encaissement immédiat", Rarity.Rare, "Encaisse tout de suite la Dette de la cible : 2 dégâts par Dette.", Needs.Enemy); g.Flags = GraftFlag.CollectDebtNow; g.Trap = true; c.Add(g);
            g = G(Rat, "g_singe", "Monnaie de singe", Rarity.Commune, "+3 dégâts. Les Présages de cette carte tombent sur des monstres au hasard.", Needs.Enemy); g.DamageBonus = 3; g.Flags = GraftFlag.SplitSuits; g.Trap = true; c.Add(g);

            g = G(Hibou, "g_baume", "Baume", Rarity.Commune, "+3 soin.", Needs.Support); g.HealBonus = 3; c.Add(g);
            g = G(Hibou, "g_vepres", "Vêpres", Rarity.Commune, "Recharge -1.", Needs.LongCooldown); g.CooldownDelta = -1; c.Add(g);
            g = G(Hibou, "g_calice", "Calice", Rarity.Commune, "Pose 1 Aveu de plus sur la cible.", Needs.Enemy); g.Extra.Add(Put(Suit.Coupe, 1)); c.Add(g);
            g = G(Hibou, "g_plumes", "Plumes d'acier", Rarity.Commune, "+3 armure à l'allié le plus blessé."); g.Extra.Add(F(Op.Armor, 3, Sel.MostWoundedHero)); c.Add(g);
            g = G(Hibou, "g_sermon", "Sermon", Rarity.Rare, "Le prochain coup de chaque allié fait +2."); g.Extra.Add(F(Op.Empower, 2, Sel.AllHeroes)); c.Add(g);
            g = G(Hibou, "g_miracle", "Miracle", Rarity.Legendaire, "Réduit de 1 la plus longue recharge de chaque allié.", Needs.LongCooldown); g.Extra.Add(F(Op.ReduceAllyLongestCooldown, 1, Sel.AllHeroes)); c.Add(g);
            g = G(Hibou, "g_charite", "Charité aveugle", Rarity.Commune, "+5 soin, mais l'allié soigné est tiré au hasard.", Needs.Support); g.HealBonus = 5; g.Flags = GraftFlag.RandomHealTarget; g.Trap = true; c.Add(g);
            g = G(Hibou, "g_purification", "Purification", Rarity.Rare, "+4 dégâts. Efface les autres Présages de la cible (sauf les Aveux).", Needs.Damage); g.DamageBonus = 4; g.Flags = GraftFlag.PurifyOthers; g.Trap = true; c.Add(g);

            g = G(Serpent, "g_tison", "Tison", Rarity.Commune, "Pose 1 Brûlure de plus sur la cible.", Needs.Enemy); g.Extra.Add(Put(Suit.Baton, 1)); c.Add(g);
            g = G(Serpent, "g_sangfroid", "Sang froid", Rarity.Commune, "Recharge -1.", Needs.LongCooldown); g.CooldownDelta = -1; c.Add(g);
            g = G(Serpent, "g_crocs", "Crocs", Rarity.Commune, "+3 dégâts.", Needs.Damage); g.DamageBonus = 3; c.Add(g);
            g = G(Serpent, "g_ecailles", "Écailles", Rarity.Commune, "+2 armure chaque fois que tu actives une carte."); g.Passive = PassiveKind.ArmorOnActivate; g.PassiveValue = 2; c.Add(g);
            g = G(Serpent, "g_miroir", "Miroir de fumée", Rarity.Rare, "Affaiblit la cible de 25 % ce tour.", Needs.Enemy); g.Extra.Add(F(Op.Weaken, 25)); c.Add(g);
            g = G(Serpent, "g_ouroboros", "Ouroboros", Rarity.Legendaire, "Pose 1 Brûlure à tous les monstres."); g.Extra.Add(Put(Suit.Baton, 1, Sel.AllEnemies)); c.Add(g);
            g = G(Serpent, "g_combustion", "Combustion", Rarity.Rare, "Les Brûlures de la cible explosent tout de suite : 2 dégâts chacune.", Needs.Enemy); g.Flags = GraftFlag.BurnNow; g.Trap = true; c.Add(g);
            g = G(Serpent, "g_eparpillement", "Éparpillement", Rarity.Commune, "+3 dégâts. Les Présages de cette carte tombent sur des monstres au hasard.", Needs.Enemy); g.DamageBonus = 3; g.Flags = GraftFlag.SplitSuits; g.Trap = true; c.Add(g);
        }

        private static void Bestiary(ArcanaCatalog c)
        {
            c.Add(new Foe { Id = "rongeur", Name = "Chérubin Affamé", Hp = 150, Text = "Un visage d'enfant, trop de dents.",
                Pattern = { M(MoveOp.Attack, 18), M(MoveOp.Attack, 11, 2), M(MoveOp.Armor, 20) } });
            c.Add(new Foe { Id = "hurleur", Name = "Le Clairon", Hp = 190, Text = "Un ange dont la tête est une trompette.",
                Pattern = { M(MoveOp.AttackAll, 13), M(MoveOp.Attack, 29), M(MoveOp.Strengthen, 3) } });
            c.Add(new Foe { Id = "larve", Name = "Choriste", Hp = 95, Text = "Chante, et les plaies des anges se referment.",
                Pattern = { M(MoveOp.Attack, 16), M(MoveOp.HealAllies, 18), M(MoveOp.Attack, 18) } });
            c.Add(new Foe { Id = "gomme", Name = "Le Greffier", Hp = 170, Text = "Raye des noms dans le Livre de Vie.",
                Pattern = { M(MoveOp.Attack, 18), M(MoveOp.Attack, 23), M(MoveOp.Purge) } });
            c.Add(new Foe { Id = "ombre", Name = "Voix sans Bouche", Hp = 120, HiddenIntent = true, Text = "Un écho de Melchisédech. Fait exactement ce que ferait le possédé.",
                Pattern = { M(MoveOp.Shadow), M(MoveOp.Attack, 21), M(MoveOp.Shadow), M(MoveOp.Attack, 16, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "pendu", Name = "L'Ophanim", Hp = 645, Text = "Élite. Des roues dans des roues, couvertes d'yeux.",
                Pattern = { M(MoveOp.Attack, 36), M(MoveOp.JamAll), M(MoveOp.AttackAll, 21), M(MoveOp.Armor, 35), M(MoveOp.Attack, 23, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "lune", Name = "Gabriel aux Mille Yeux", Hp = 1120, Text = "Boss. L'annonciateur. Il vous a vus venir.",
                Pattern = { M(MoveOp.AttackAll, 18), M(MoveOp.Attack, 42), M(MoveOp.Dissonance), M(MoveOp.Attack, 21, 2), M(MoveOp.Strengthen, 3), M(MoveOp.AttackAll, 23) },
                EnrageBelowPercent = 40, EnragePattern = { M(MoveOp.AttackAll, 29), M(MoveOp.Attack, 52), M(MoveOp.Purge), M(MoveOp.Attack, 26, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "diable", Name = "Melchisédech", Hp = 1430, Text = "Boss final. Roi de Salem, prêtre sans père ni mère, sans commencement ni fin.",
                Pattern = { M(MoveOp.Attack, 47), M(MoveOp.JamAll), M(MoveOp.AttackAll, 26), M(MoveOp.Shadow), M(MoveOp.Attack, 29, 2), M(MoveOp.Strengthen, 4) },
                EnrageBelowPercent = 35, EnragePattern = { M(MoveOp.AttackAll, 34), M(MoveOp.Attack, 62), M(MoveOp.Dissonance), M(MoveOp.Attack, 34, 2) } });

            c.Add(new Encounter { Id = "marge", Name = "Le Parvis", Foes = { "rongeur", "rongeur", "larve" } });
            c.Add(new Encounter { Id = "choeur", Name = "Le Chœur", Foes = { "hurleur", "larve", "larve" } });
            c.Add(new Encounter { Id = "rature", Name = "Le Greffe", Foes = { "gomme", "rongeur", "hurleur" } });
            c.Add(new Encounter { Id = "soupcon", Name = "L'Écho", Foes = { "ombre", "rongeur", "rongeur" } });
            c.Add(new Encounter { Id = "pendu", Name = "L'Ophanim", Elite = true, Foes = { "pendu", "larve" } });
            c.Add(new Encounter { Id = "lune", Name = "Gabriel", Boss = true, Foes = { "lune", "ombre" } });
            c.Add(new Encounter { Id = "diable", Name = "Melchisédech", Boss = true, Foes = { "diable", "gomme" } });
        }
    }
}
