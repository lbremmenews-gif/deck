using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Tout le contenu du combat à deck : 4 classes, leurs cartes, les cartes d'Accord, les mentions, le bestiaire.
    public static class ArcanaContent
    {
        public const string Crapaud = "crapaud", Rat = "rat", Hibou = "hibou", Serpent = "serpent", Neutre = "accord";
        private const CardKind A = CardKind.Attaque, P = CardKind.Parade, W = CardKind.Pouvoir;
        private const Rarity D = Rarity.Depart, C1 = Rarity.Commune, R = Rarity.Rare, L = Rarity.Legendaire;

        public static ArcanaCatalog Build()
        {
            var c = new ArcanaCatalog();
            Tokens(c);
            CrapaudCards(c); RatCards(c); HibouCards(c); SerpentCards(c); NeutralCards(c);
            Classes(c); Mentions(c); Bestiary(c);
            return c;
        }

        // ---------- Petits outils d'écriture ----------

        private static Fx F(Op op, int amount = 0, Sel sel = Sel.Target) => new Fx { Op = op, Amount = amount, Sel = sel };
        private static Fx Dmg(int n, int hits = 1, Sel sel = Sel.Target) => new Fx { Op = Op.Damage, Amount = n, Hits = hits, Sel = sel };
        private static Fx DmgS(int n, Scale scale, int per, Suit suit = Suit.Epee, Sel sel = Sel.Target) =>
            new Fx { Op = Op.Damage, Amount = n, Scale = scale, Per = per, Suit = suit, Sel = sel };
        private static Fx Arm(int n, Sel sel = Sel.Self) => new Fx { Op = Op.Armor, Amount = n, Sel = sel };
        private static Fx Put(Suit s, int n, Sel sel = Sel.Target, int hits = 1) => new Fx { Op = Op.Mark, Suit = s, Amount = n, Sel = sel, Hits = hits };
        private static Fx Draw(int n, Sel sel = Sel.Self) => new Fx { Op = Op.Draw, Amount = n, Sel = sel };
        private static Fx Give(string card, int n, Sel sel = Sel.Self) => new Fx { Op = Op.AddCard, CardId = card, Amount = n, Sel = sel };

        private static ArcanaCard Card(ArcanaCatalog c, string cls, Rarity r, string arch, string id, string name, int cost, CardKind kind, Aim aim, string text, params Fx[] fx)
        {
            var d = new ArcanaCard { Id = id, ClassId = cls, Rarity = r, Archetype = arch, Name = name, Cost = cost, Kind = kind, Aim = aim, Text = text };
            d.Effects.AddRange(fx);
            if (cost < 0) { d.CostX = true; d.Cost = 0; }
            if (!fx.Any(f => !f.NoUp && f.Amount > 0 && (f.Op == Op.Damage || f.Op == Op.Armor || f.Op == Op.Mark || f.Op == Op.Heal || f.Op == Op.TempForce || f.Op == Op.Sap)) && kind != W && !d.CostX)
                d.UpCost = cost > 0;
            c.Add(d);
            return d;
        }

        private static ArcanaCard Power(ArcanaCatalog c, string cls, Rarity r, string arch, string id, string name, int cost, string text, PassiveKind p, int value, bool upCost = false)
        {
            var d = new ArcanaCard { Id = id, ClassId = cls, Rarity = r, Archetype = arch, Name = name, Cost = cost, Kind = W, Aim = Aim.None, Text = text, Passive = p, PassiveValue = value, UpCost = upCost };
            c.Add(d);
            return d;
        }

        private static List<string> Deck(params string[] spec)
        {
            var l = new List<string>();
            foreach (string s in spec)
            {
                string[] p = s.Split('*');
                int n = p.Length > 1 ? int.Parse(p[1]) : 1;
                for (int i = 0; i < n; i++) l.Add(p[0]);
            }
            return l;
        }

        // ---------- Jetons et malédictions ----------

        private static void Tokens(ArcanaCatalog c)
        {
            ArcanaCard b = Card(c, Rat, Rarity.Jeton, "babioles", "babiole", "Babiole", 0, A, Aim.Enemy, "{0} dégâts. Mue.", Dmg(4));
            b.Exhaust = true;
            c.Add(new ArcanaCard { Id = "stigmate", ClassId = "", Rarity = Rarity.Jeton, Name = "Stigmate", Kind = CardKind.Malediction, Unplayable = true, EndTurnHpLoss = 2,
                Text = "Injouable. Si elle est dans ta main à la fin du tour : perds 2 PV." });
            c.Add(new ArcanaCard { Id = "parasite", ClassId = "", Rarity = Rarity.Jeton, Name = "Membre fantôme", Kind = CardKind.Malediction, Unplayable = true, Exhaust = true,
                Text = "Injouable. Prend une place dans ta main, puis disparaît." });
            c.Add(new ArcanaCard { Id = "opprobre", ClassId = "", Rarity = Rarity.Jeton, Name = "Opprobre", Kind = CardKind.Malediction, Unplayable = true, Retain = true,
                Text = "Injouable. Reste dans ta main. Reçue pour avoir été condamné à tort au tribunal." });
        }

        // ---------- CRAPAUD : Carapace, Entaille, Riposte ----------

        private static void CrapaudCards(ArcanaCatalog c)
        {
            const string K = Crapaud;
            Card(c, K, D, "base", "langue", "Coup de Langue", 1, A, Aim.Enemy, "{0} dégâts.", Dmg(6));
            Card(c, K, D, "base", "dos_rond", "Dos Rond", 1, P, Aim.None, "{0} Armure.", Arm(5));
            Card(c, K, D, "entaille", "coup_de_tete", "Coup de Tête", 2, A, Aim.Enemy, "{0} dégâts. {1} Entailles.", Dmg(8), Put(Suit.Epee, 2));
            Card(c, K, D, "carapace", "ecrasement", "Écrasement", 1, A, Aim.Enemy, "Dégâts égaux à ton Armure.", DmgS(0, Scale.Armor, 1));

            Card(c, K, C1, "carapace", "vague_de_vase", "Vague de Vase", 1, A, Aim.Enemy, "{0} Armure. {1} dégâts.", Arm(5), Dmg(5));
            Card(c, K, C1, "base", "gifle", "Gifle Palmée", 1, A, Aim.Enemy, "{0} dégâts. Pioche 1.", Dmg(9), Draw(1));
            Card(c, K, C1, "carapace", "ventre_dur", "Ventre Dur", 1, P, Aim.None, "{0} Armure. Pioche 1.", Arm(8), Draw(1));
            Card(c, K, C1, "entaille", "morsure_baveuse", "Morsure Baveuse", 1, A, Aim.Enemy, "{0} dégâts. {1} Entaille.", Dmg(7), Put(Suit.Epee, 1));
            Card(c, K, C1, "riposte", "gonflement", "Gonflement", 2, P, Aim.None, "{0} Armure. Ce tour, qui te frappe subit 4.", Arm(12), new Fx { Op = Op.TempThorns, Amount = 4, NoUp = true });
            Card(c, K, C1, "riposte", "provocation", "Provocation", 1, P, Aim.None, "{0} Armure. Ce tour, les attaques visant un seul héros te visent, toi.", Arm(7), F(Op.Taunt)).Accord = true;
            Card(c, K, C1, "entaille", "bond", "Bond", 1, A, Aim.Enemy, "{0} dégâts, 2 fois.", Dmg(4, 2));
            ArcanaCard po = Card(c, K, C1, "carapace", "peau_offerte", "Peau Offerte", 1, P, Aim.Other, "Un allié gagne autant d'Armure que tu en as. Mue.", F(Op.GiveArmorEqual));
            po.Exhaust = true; po.Accord = true;

            Card(c, K, R, "entaille", "demembrement", "Démembrement", 1, A, Aim.Enemy, "{0} dégâts. Le double si la cible porte une Entaille.", new Fx { Op = Op.Damage, Amount = 8, Scale = Scale.DoubleIfMarked, Suit = Suit.Epee });
            Card(c, K, R, "entaille", "rouleau", "Rouleau", 0, A, Aim.Enemy, "{0} dégâts, +2 par Entaille sur la cible.", DmgS(3, Scale.MarkOnTarget, 2, Suit.Epee));
            Power(c, K, R, "riposte", "verrues", "Verrues", 1, "Qui te frappe subit {p}.", PassiveKind.None, 3).Effects.Add(new Fx { Op = Op.Thorns, Amount = 3 });
            Power(c, K, R, "carapace", "maree", "Marée", 2, "Chaque fois qu'une de tes cartes te donne de l'Armure : {p} dégâts à un ennemi au hasard.", PassiveKind.OnArmorGainDamage, 5);
            ArcanaCard lc = Card(c, K, R, "entaille", "langue_collante", "Langue Collante", 2, P, Aim.Enemy, "Ce tour, la cible subit le double des dégâts des AUTRES joueurs. 2 Entailles. Mue.", F(Op.Expose), new Fx { Op = Op.Mark, Suit = Suit.Epee, Amount = 2, NoUp = true });
            lc.Exhaust = true; lc.Accord = true; lc.UpCost = true;
            Card(c, K, R, "carapace", "forteresse", "Forteresse", 2, P, Aim.None, "{0} Armure. Mue.", Arm(24)).Exhaust = true;
            Power(c, K, R, "entaille", "colere_froide", "Colère Froide", 1, "+{p} Force.", PassiveKind.None, 2).Effects.Add(new Fx { Op = Op.Force, Amount = 2, Sel = Sel.Self });
            Card(c, K, R, "carapace", "double_peau", "Double Peau", 2, P, Aim.None, "Double ton Armure.", F(Op.DoubleArmor));
            ArcanaCard t = Card(c, K, R, "louche", "gloutonnerie", "Gloutonnerie", 1, A, Aim.Enemy, "{0} dégâts. Dévore tous les Présages de la cible.", Dmg(16), F(Op.ConsumeMarks));
            t.Louche = true;
            t = Card(c, K, R, "louche", "eclaboussure", "Éclaboussure", 1, A, Aim.None, "{0} dégâts à TOUS les ennemis. Chaque allié perd 4 Armure.", Dmg(11, 1, Sel.AllEnemies), F(Op.LoseArmor, 4, Sel.OtherHeroes));
            t.Louche = true;

            Power(c, K, L, "carapace", "carapace_eternelle", "Carapace Éternelle", 3, "Tu ne perds plus ton Armure d'un tour à l'autre.", PassiveKind.KeepArmor, 1, true);
            Card(c, K, L, "carapace", "seisme", "Séisme", 2, A, Aim.None, "Dégâts égaux à ton Armure, à TOUS les ennemis.", DmgS(0, Scale.Armor, 1, Suit.Epee, Sel.AllEnemies));
            ArcanaCard ch = Card(c, K, L, "entaille", "chariot", "VII · Le Chariot", 3, A, Aim.Enemy, "{0} dégâts. Coûte 1 de moins par allié qui a déjà attaqué ce tour.", Dmg(28));
            ch.CostRule = CostRule.PerAllyAttacker; ch.Accord = true;
            Power(c, K, L, "riposte", "mur_vivant", "Mur Vivant", 2, "Quand une de tes cartes te donne de l'Armure, chaque allié en gagne la moitié.", PassiveKind.ShareArmorHalf, 1, true).Accord = true;
        }

        // ---------- RAT : Babioles, Enchaînement, Gage ----------

        private static void RatCards(ArcanaCatalog c)
        {
            const string K = Rat;
            Card(c, K, D, "base", "pickpocket", "Pickpocket", 1, A, Aim.Enemy, "{0} dégâts.", Dmg(6));
            Card(c, K, D, "base", "esquive", "Esquive", 1, P, Aim.None, "{0} Armure.", Arm(5));
            Card(c, K, D, "enchainement", "croche_patte", "Croche-Patte", 0, A, Aim.Enemy, "{0} dégâts. Affaibli 1.", Dmg(3), F(Op.Weak, 1));
            Card(c, K, D, "gage", "mise_en_gage", "Mise en Gage", 1, P, Aim.Enemy, "{0} Gages.", Put(Suit.Denier, 8));

            ArcanaCard pb = Card(c, K, C1, "babioles", "poignee", "Poignée de Babioles", 1, P, Aim.None, "Ajoute 3 Babioles à ta main. Mue.", Give("babiole", 3));
            pb.Exhaust = true;
            Card(c, K, C1, "babioles", "cape", "Cape et Babiole", 1, P, Aim.None, "{0} Armure. Ajoute 1 Babiole à ta main.", Arm(6), Give("babiole", 1));
            Card(c, K, C1, "enchainement", "coup_fourre", "Coup Fourré", 1, A, Aim.Enemy, "{0} dégâts. Affaibli 1.", Dmg(8), F(Op.Weak, 1));
            Card(c, K, C1, "enchainement", "entourloupe", "Entourloupe", 1, P, Aim.None, "Pioche 3. Défausse 1.", Draw(3), F(Op.DiscardPick, 1));
            Card(c, K, C1, "gage", "chapardage", "Chapardage", 1, A, Aim.Enemy, "{0} dégâts. {1} Gages.", Dmg(7), Put(Suit.Denier, 5));
            Card(c, K, C1, "enchainement", "roulade", "Roulade", 1, P, Aim.None, "{0} Armure. Pioche 2.", Arm(5), Draw(2));
            Card(c, K, C1, "enchainement", "flechette", "Fléchette", 0, A, Aim.Enemy, "{0} dégâts. Pioche 1.", Dmg(4), Draw(1));
            Card(c, K, C1, "enchainement", "petard", "Pétard", 1, A, Aim.None, "Ruse. {0} dégâts à TOUS les ennemis.", Dmg(7, 1, Sel.AllEnemies)).Sly = true;

            Card(c, K, R, "enchainement", "final", "Final", 1, A, Aim.Enemy, "{0} dégâts, +5 par Attaque déjà jouée ce tour.", DmgS(4, Scale.AttacksPlayed, 5));
            Power(c, K, R, "babioles", "aiguisees", "Babioles Aiguisées", 1, "Tes Babioles font {p} dégâts de plus.", PassiveKind.BabioleBonus, 3);
            Power(c, K, R, "enchainement", "mille_tours", "Mille Tours", 1, "Chaque carte que tu joues te donne {p} Armure.", PassiveKind.ArmorPerCardPlayed, 1);
            Card(c, K, R, "babioles", "meute", "Meute", 1, A, Aim.Enemy, "{0} dégâts, +6 par autre joueur qui a déjà frappé la cible ce tour.", DmgS(5, Scale.OthersHitTarget, 6)).Accord = true;
            Card(c, K, R, "babioles", "fanfare", "Fanfare", 2, P, Aim.None, "Chaque joueur reçoit 2 Babioles dans sa main.", Give("babiole", 2, Sel.AllHeroes)).Accord = true;
            Card(c, K, R, "gage", "surenchere", "Surenchère", 1, P, Aim.Enemy, "{0} Gages, +1 pour 2 Gages déjà posés sur la cible.", new Fx { Op = Op.Mark, Suit = Suit.Denier, Amount = 8, Scale = Scale.MarkOnTarget, Per = 1, Div = 2 });
            ArcanaCard tc = Card(c, K, R, "enchainement", "tour_de_cartes", "Tour de Cartes", 0, P, Aim.None, "Défausse ta main, puis pioche autant de cartes. Mue.", F(Op.DiscardHand), new Fx { Op = Op.Draw, Scale = Scale.Counted, Per = 1, Sel = Sel.Self });
            tc.Exhaust = true; tc.UpCost = false;
            Card(c, K, R, "babioles", "tempete", "Tempête de Babioles", 1, P, Aim.None, "Défausse ta main. Ajoute 1 Babiole par carte défaussée, plus 1.", F(Op.DiscardHand), new Fx { Op = Op.AddCard, CardId = "babiole", Amount = 1, Sel = Sel.Self, Scale = Scale.Counted, Per = 1, NoUp = true });
            ArcanaCard t = Card(c, K, R, "louche", "main_basse", "Main Basse", 0, P, Aim.Enemy, "Empoche tout le Gage de la cible : gagne autant d'Armure.", F(Op.CashGage));
            t.Louche = true; t.UpCost = false;
            t = Card(c, K, R, "louche", "tapage", "Tapage", 0, P, Aim.None, "Gagne 2 énergie. Les ennemis gagnent 1 Force.", F(Op.Energy, 2, Sel.Self), F(Op.FoeForce, 1, Sel.AllEnemies));
            t.Louche = true; t.UpCost = false;

            Card(c, K, L, "gage", "pompon", "Le Pompon", 2, A, Aim.Enemy, "Dégâts égaux au Gage de la cible. Le Gage reste.", DmgS(0, Scale.GageOnTarget, 1));
            Power(c, K, L, "babioles", "eventail", "Éventail", 2, "Tes Babioles frappent TOUS les ennemis.", PassiveKind.BabioleAoe, 1, true);
            Power(c, K, L, "enchainement", "le_mat", "0 · Le Mat", 3, "Chaque carte que tu joues inflige {p} à un ennemi au hasard.", PassiveKind.DamagePerCardPlayed, 3);
            Card(c, K, L, "babioles", "grelot", "Le Grelot", 1, A, Aim.Enemy, "{0} dégâts. Gagne +6 dégâts pour ce combat, puis passe dans la main d'un allié au hasard.", new Fx { Op = Op.Damage, Amount = 8, NoUp = false }, F(Op.Pass)).Accord = true;
        }

        // ---------- HIBOU : Veille, Bénédictions, Aveu ----------

        private static void HibouCards(ArcanaCatalog c)
        {
            const string K = Hibou;
            Card(c, K, D, "base", "coup_de_bec", "Coup de Bec", 1, A, Aim.Enemy, "{0} dégâts.", Dmg(6));
            Card(c, K, D, "base", "aile_repliee", "Aile Repliée", 1, P, Aim.None, "{0} Armure.", Arm(5));
            Card(c, K, D, "aveu", "confession", "Confession", 1, A, Aim.Enemy, "{0} dégâts. {1} Aveux.", Dmg(4), Put(Suit.Coupe, 2));
            Card(c, K, D, "benediction", "benediction", "Bénédiction", 1, P, Aim.Ally, "Veille. Un héros gagne {0} Armure.", Arm(8, Sel.Target)).Retain = true;

            Card(c, K, C1, "benediction", "hululement", "Hululement", 1, P, Aim.Other, "Un allié gagne {0} Force pour ce tour.", new Fx { Op = Op.TempForce, Amount = 4 }).Accord = true;
            Card(c, K, C1, "benediction", "plume", "Plume", 1, P, Aim.Other, "Un allié pioche 2 cartes. Pioche 1.", Draw(2, Sel.Target), Draw(1)).Accord = true;
            Card(c, K, C1, "aveu", "sermon", "Sermon", 1, A, Aim.Enemy, "{0} dégâts. {1} Aveux.", Dmg(7), Put(Suit.Coupe, 2));
            Card(c, K, C1, "veille", "patience", "Patience", 1, P, Aim.None, "Veille. {0} Armure, +4 par tour passé dans ta main.", new Fx { Op = Op.Armor, Amount = 6, Sel = Sel.Self, Scale = Scale.Kept, Per = 4 }).Retain = true;
            Card(c, K, C1, "veille", "serres", "Serres", 2, A, Aim.Enemy, "Veille. {0} dégâts, +5 par tour passé dans ta main.", DmgS(12, Scale.Kept, 5)).Retain = true;
            Card(c, K, C1, "benediction", "onction", "Onction", 1, P, Aim.Ally, "Un héros récupère {0} PV. Mue.", new Fx { Op = Op.Heal, Amount = 6 }).Exhaust = true;
            Card(c, K, C1, "veille", "vigile", "Vigile", 1, P, Aim.None, "{0} Armure. Garde ta main à la fin de ce tour.", Arm(7), F(Op.RetainHand, 0, Sel.Self));
            Card(c, K, C1, "aveu", "regard_percant", "Regard Perçant", 1, A, Aim.Enemy, "{0} dégâts. La cible perd {1} Force ce tour.", Dmg(6), F(Op.Sap, 4));

            Card(c, K, R, "aveu", "penitence", "Pénitence", 1, A, Aim.Enemy, "{0} dégâts, +3 par Aveu sur la cible.", DmgS(4, Scale.MarkOnTarget, 3, Suit.Coupe));
            Power(c, K, R, "benediction", "charite", "Charité", 1, "Chaque carte que tu joues sur un allié te donne {p} Armure.", PassiveKind.ArmorOnAllyCard, 3);
            Card(c, K, R, "benediction", "don", "Don", 1, P, Aim.Other, "Un allié gagne 2 énergie.", F(Op.Energy, 2)).Accord = true;
            c.Cards["don"].UpCost = true;
            Card(c, K, R, "veille", "veillee", "Veillée", 1, P, Aim.None, "Au prochain tour, TOUS les joueurs piochent 2 cartes de plus.", F(Op.DrawNext, 2, Sel.AllHeroes)).Accord = true;
            Card(c, K, R, "benediction", "ferveur", "Ferveur", 2, P, Aim.Other, "Un allié gagne 3 Force pour tout le combat. Mue.", F(Op.Force, 3)).Accord = true;
            c.Cards["ferveur"].Exhaust = true;
            Card(c, K, R, "benediction", "extreme_onction", "Extrême-Onction", 2, P, Aim.Ally, "Relève un héros à terre avec 30 % de ses PV (sinon le soigne de 15 %). Mue.", F(Op.Revive, 30)).Exhaust = true;
            ArcanaCard lv = Card(c, K, R, "veille", "longue_veille", "Longue Veille", 3, A, Aim.Enemy, "Veille. {0} dégâts. Coûte 1 de moins par tour passé dans ta main.", Dmg(26));
            lv.Retain = true; lv.CostRule = CostRule.PerKept;
            Power(c, K, R, "veille", "aureole", "Auréole", 1, "À la fin de ton tour : {p} Armure par carte encore dans ta main.", PassiveKind.EndTurnArmorPerHandCard, 2);
            ArcanaCard t = Card(c, K, R, "louche", "charite_aveugle", "Charité Aveugle", 1, P, Aim.None, "Soigne de {0} PV le plus blessé de tous. Les ennemis comptent aussi.", new Fx { Op = Op.HealWoundedAny, Amount = 14 });
            t.Louche = true;
            t = Card(c, K, R, "louche", "grand_pardon", "Grand Pardon", 1, P, Aim.None, "Tous les héros gagnent {0} Armure. Efface tous les Présages de tous les ennemis.", Arm(8, Sel.AllHeroes), F(Op.ClearMarksAll));
            t.Louche = true;

            Power(c, K, L, "veille", "le_pape", "V · Le Pape", 3, "Tu ne défausses plus ta main à la fin du tour.", PassiveKind.NoDiscard, 1, true);
            ArcanaCard mi = Card(c, K, L, "benediction", "miracle", "Miracle", 1, P, Aim.None, "TOUS les joueurs gagnent 2 énergie. Mue.", F(Op.Energy, 2, Sel.AllHeroes));
            mi.Exhaust = true; mi.Accord = true; mi.UpCost = true;
            Power(c, K, L, "benediction", "sanctuaire", "Sanctuaire", 2, "Au début de chaque tour, le héros le plus blessé gagne {p} Armure.", PassiveKind.WoundedArmorTurn, 7).Accord = true;
            Card(c, K, L, "aveu", "dies_irae", "Dies Irae", 3, A, Aim.None, "Veille. {0} dégâts à TOUS les ennemis. Le double sur ceux qui portent un Aveu.", new Fx { Op = Op.Damage, Amount = 14, Sel = Sel.AllEnemies, Scale = Scale.DoubleIfMarked, Suit = Suit.Coupe }).Retain = true;
        }

        // ---------- SERPENT : Mue, Brûlure, Alambic ----------

        private static void SerpentCards(ArcanaCatalog c)
        {
            const string K = Serpent;
            Card(c, K, D, "base", "crachat", "Crachat", 1, A, Aim.Enemy, "{0} dégâts.", Dmg(6));
            Card(c, K, D, "base", "ecailles", "Écailles", 1, P, Aim.None, "{0} Armure.", Arm(5));
            Card(c, K, D, "brulure", "morsure", "Morsure", 1, A, Aim.Enemy, "{0} dégâts. {1} Brûlures.", Dmg(3), Put(Suit.Baton, 4));
            Card(c, K, D, "mue", "mue", "Mue", 1, P, Aim.None, "Mue une carte de ta main. Pioche 2.", F(Op.ExhaustPick, 1), Draw(2));

            Card(c, K, C1, "brulure", "venin", "Venin", 1, P, Aim.Enemy, "{0} Brûlures.", Put(Suit.Baton, 6));
            Card(c, K, C1, "brulure", "fiole", "Fiole", 2, P, Aim.None, "{0} Brûlures sur un ennemi au hasard, 3 fois.", Put(Suit.Baton, 3, Sel.RandomEnemy, 3));
            Card(c, K, C1, "mue", "vieille_peau", "Vieille Peau", 1, P, Aim.None, "{0} Armure. Mue une carte de ta main.", Arm(7), F(Op.ExhaustPick, 1));
            Card(c, K, C1, "alambic", "sifflement", "Sifflement", 1, P, Aim.None, "TOUS les ennemis perdent {0} Force ce tour. Mue.", F(Op.Sap, 6, Sel.AllEnemies)).Exhaust = true;
            c.Cards["sifflement"].Accord = true;
            Card(c, K, C1, "mue", "coup_de_queue", "Coup de Queue", 2, A, Aim.Enemy, "{0} dégâts. Mue une carte de ta main au hasard.", Dmg(16), F(Op.ExhaustRandom));
            Card(c, K, C1, "brulure", "etincelle", "Étincelle", 0, A, Aim.Enemy, "{0} dégâts. {1} Brûlures. Mue.", Dmg(4), Put(Suit.Baton, 2)).Exhaust = true;
            Card(c, K, C1, "mue", "anneaux", "Anneaux", 1, P, Aim.None, "{0} Armure. Encore {1} si tu as Mué une carte ce tour.", Arm(8), new Fx { Op = Op.Armor, Amount = 8, Sel = Sel.Self, IfExhausted = true });
            Card(c, K, C1, "brulure", "braise", "Braise", 1, A, Aim.None, "{0} dégâts et {1} Brûlures à TOUS les ennemis.", Dmg(5, 1, Sel.AllEnemies), Put(Suit.Baton, 2, Sel.AllEnemies));

            Card(c, K, R, "mue", "cendres", "Cendres", 1, A, Aim.Enemy, "{0} dégâts, +2 par carte que tu as Muée ce combat.", DmgS(6, Scale.ExhaustPile, 2));
            ArcanaCard cat = Card(c, K, R, "brulure", "catalyseur", "Catalyseur", 1, P, Aim.Enemy, "Double la Brûlure de la cible. Mue.", new Fx { Op = Op.DoubleMark, Suit = Suit.Baton });
            cat.Exhaust = true;
            Power(c, K, R, "mue", "peau_neuve", "Peau Neuve", 1, "Chaque carte que tu Mues te donne {p} Armure.", PassiveKind.ArmorOnExhaust, 3);
            Power(c, K, R, "mue", "instinct", "Instinct", 2, "Chaque carte que tu Mues te fait piocher 1.", PassiveKind.DrawOnExhaust, 1, true);
            Card(c, K, R, "brulure", "decoction", "Décoction", 0, P, Aim.Other, "Ce tour, chaque coup d'Attaque d'un allié pose 2 Brûlures.", F(Op.Decoction, 2)).Accord = true;
            ArcanaCard al = Card(c, K, R, "alambic", "alambic", "Alambic", 0, P, Aim.None, "Gagne 2 énergie. Mue.", F(Op.Energy, 2, Sel.Self));
            al.Exhaust = true;
            Power(c, K, R, "brulure", "vapeurs", "Vapeurs", 1, "Au début de ton tour : {p} Brûlures à TOUS les ennemis.", PassiveKind.TurnBurnAll, 2);
            ArcanaCard br = Card(c, K, R, "mue", "brasier", "Brasier", 2, A, Aim.Enemy, "Mue toute ta main. 7 dégâts par carte Muée ainsi. Mue.", F(Op.ExhaustHand), DmgS(0, Scale.Counted, 7));
            br.Exhaust = true; br.UpCost = true;
            ArcanaCard t = Card(c, K, R, "louche", "combustion", "Combustion", 1, A, Aim.Enemy, "{0} dégâts. La Brûlure de la cible part d'un coup : 2 dégâts par Brûlure, puis elle disparaît.", Dmg(4), new Fx { Op = Op.BurnExplode, Per = 2 });
            t.Louche = true;
            t = Card(c, K, R, "louche", "fumee_acre", "Fumée Âcre", 1, P, Aim.None, "{0} Brûlures à TOUS les ennemis. Chaque allié pioche 1 carte de moins au prochain tour.", Put(Suit.Baton, 6, Sel.AllEnemies), F(Op.DrawLessNext, 1, Sel.OtherHeroes));
            t.Louche = true;

            Power(c, K, L, "alambic", "le_bateleur", "I · Le Bateleur", 3, "La première carte que tu joues chaque tour est jouée deux fois.", PassiveKind.FirstCardTwice, 1, true);
            ArcanaCard bu = Card(c, K, L, "mue", "bucher", "Bûcher des Vanités", 9, A, Aim.None, "{0} dégâts à TOUS les ennemis. Coûte 1 de moins par carte Muée par N'IMPORTE QUEL joueur pendant ce combat.", Dmg(40, 1, Sel.AllEnemies));
            bu.CostRule = CostRule.PerExhaustAnyone; bu.Accord = true;
            Card(c, K, L, "alambic", "deluge", "Déluge de Feu", -1, A, Aim.None, "Coûte X. X fois : {0} dégâts et 2 Brûlures à TOUS les ennemis.", new Fx { Op = Op.Damage, Amount = 5, Sel = Sel.AllEnemies, X = true }, new Fx { Op = Op.Mark, Suit = Suit.Baton, Amount = 2, Sel = Sel.AllEnemies, X = true, NoUp = true });
            Card(c, K, L, "brulure", "epidemie", "Épidémie", 2, P, Aim.None, "La Brûlure de TOUS les ennemis se déclenche tout de suite, sans baisser.", F(Op.TriggerBurn));
        }

        // ---------- Cartes d'Accord : offertes à toutes les classes ----------

        private static void NeutralCards(ArcanaCatalog c)
        {
            const string K = Neutre;
            Card(c, K, R, "accord", "relais", "Relais", 1, A, Aim.Enemy, "{0} dégâts. La prochaine Attaque d'un AUTRE joueur sur cette cible est jouée deux fois.", Dmg(7), F(Op.Relay)).Accord = true;
            Card(c, K, R, "accord", "ralliement", "Ralliement", 2, P, Aim.None, "TOUS les héros gagnent {0} Armure.", Arm(9, Sel.AllHeroes)).Accord = true;
            Card(c, K, C1, "accord", "renfort", "Renfort", 1, P, Aim.Other, "Un allié gagne {0} Armure.", Arm(10, Sel.Target)).Accord = true;
            ArcanaCard co = Card(c, K, C1, "accord", "confiance", "Confiance", 0, P, Aim.Other, "Un allié gagne 1 énergie et pioche 1 carte. Mue.", F(Op.Energy, 1), Draw(1, Sel.Target));
            co.Accord = true; co.Exhaust = true; co.UpCost = false;
            // ----- Les quatre souvenirs interdits (textes et effets proposés par le lore, LORE_CARTES.md) -----
            // Un par héros, une seule fois par partie, tard. Très forts, et leur prix ressemble à ce qu'ils racontent.
            Card(c, Crapaud, Rarity.Interdit, "interdit", "la_porte", "La Porte", 2, CardKind.Parade, Aim.None,
                "{0} Armure. Jusqu'à ton prochain tour, toutes les attaques te visent, et tes alliés ne peuvent rien jouer sur toi. Mue.",
                Arm(30), F(Op.Taunt), F(Op.Seal)).Exhaust = true;
            Card(c, Rat, Rarity.Interdit, "interdit", "la_moufle", "La Moufle", 0, CardKind.Parade, Aim.Other,
                "Tiens la main d'un allié : ce tour, il ne peut pas tomber, et le coup qui l'aurait fait tomber est pour toi. Mue.",
                F(Op.HoldHand)).Exhaust = true;
            Card(c, Hibou, Rarity.Interdit, "interdit", "la_cloche", "La Cloche", 1, CardKind.Parade, Aim.None,
                "TOUS les joueurs piochent 3 cartes. Jusqu'à ton prochain tour, chaque attaque ennemie frappe tous les héros. Mue.",
                new Fx { Op = Op.Draw, Amount = 3, Sel = Sel.AllHeroes, NoUp = true }, F(Op.Bell)).Exhaust = true;
            Card(c, Serpent, Rarity.Interdit, "interdit", "neuf_heures", "Neuf Heures", 2, CardKind.Attaque, Aim.Enemy,
                "La cible perd la moitié de ses PV restants (un quart pour un boss). Une carte de ton deck, tirée au hasard, est coupée : elle ne revient pas de la partie. Mue.",
                F(Op.HalveHp, 50), F(Op.CutCard)).Exhaust = true;
            foreach (string fid in new[] { "la_porte", "la_moufle", "la_cloche", "neuf_heures" }) c.Cards[fid].UpCost = false;

            foreach (ArcanaCard d in c.Cards.Values.Where(d => d.ClassId == K)) c.Neutral.Add(d.Id);
        }

        private static void Classes(ArcanaCatalog c)
        {
            HeroClass Make(string id, string name, string animal, string arcana, int hp, Suit suit, string mech, string mechText, PassiveKind innate, int innateValue, string innateName, string innateText, List<string> starter)
            {
                var h = new HeroClass { Id = id, Name = name, Animal = animal, Arcana = arcana, MaxHp = hp, Suit = suit, Mechanic = mech, MechanicText = mechText, Innate = innate, InnateValue = innateValue, InnateName = innateName, InnateText = innateText, Starter = starter };
                h.Loot = c.Cards.Values.Where(d => d.ClassId == id && d.Rarity != Rarity.Depart && d.Rarity != Rarity.Jeton && d.Rarity != Rarity.Interdit).Select(d => d.Id).ToList();
                h.Forbidden = c.Cards.Values.Where(d => d.ClassId == id && d.Rarity == Rarity.Interdit).Select(d => d.Id).FirstOrDefault();
                c.Add(h);
                return h;
            }
            Make(Crapaud, "Le Crapaud", "crapaud", "VII · Le Chariot", 80, Suit.Epee, "Carapace",
                "Empile de l'Armure, puis frappe avec. Ses Entailles font mal à chaque coup de toute l'équipe.",
                PassiveKind.KeepArmorHalf, 1, "Cuir Épais", "Garde la moitié de son Armure d'un tour à l'autre.",
                Deck("langue*4", "dos_rond*4", "coup_de_tete", "ecrasement"));
            Make(Rat, "Le Rat", "rat", "0 · Le Mat", 70, Suit.Denier, "Babioles",
                "Joue beaucoup de petites cartes à 0. Ses Gages saisissent l'ennemi quand ils dépassent ses PV.",
                PassiveKind.TurnBabiole, 1, "Mains Lestes", "Au début de chaque tour, reçoit 1 Babiole (0 énergie, 4 dégâts).",
                Deck("pickpocket*4", "esquive*4", "croche_patte", "mise_en_gage"));
            Make(Hibou, "Le Hibou", "hibou", "V · Le Pape", 72, Suit.Coupe, "Veille",
                "Garde des cartes en main pour qu'elles grandissent, et joue sur ses alliés. Ses Aveux protègent ceux qui frappent.",
                PassiveKind.RevealIntents, 1, "Œil de Nuit", "Voit seul les intentions cachées des monstres. À lui de le dire. Ou pas.",
                Deck("coup_de_bec*4", "aile_repliee*4", "confession", "benediction"));
            Make(Serpent, "Le Serpent", "serpent", "I · Le Bateleur", 66, Suit.Baton, "Mue",
                "Brûle ses propres cartes pour s'alléger et déclencher ses pouvoirs. Ses Brûlures rongent à chaque tour.",
                PassiveKind.DrawOnFirstExhaust, 1, "Sang Froid", "La première carte Muée à chaque tour lui fait piocher 1.",
                Deck("crachat*4", "ecailles*4", "morsure", "mue"));
        }

        private static void Mentions(ArcanaCatalog c)
        {
            c.Add(new Mention { Id = "vive", Kind = MentionKind.Vive, Name = "Vive", Text = "Coûte 1 de moins." });
            c.Add(new Mention { Id = "lourde", Kind = MentionKind.Lourde, Name = "Lourde", Text = "+3 dégâts ou Armure." });
            c.Add(new Mention { Id = "veilleuse", Kind = MentionKind.Veilleuse, Name = "Veilleuse", Text = "Reste en main d'un tour à l'autre." });
            c.Add(new Mention { Id = "marquee", Kind = MentionKind.Marquee, Name = "Marquée", Text = "Pose 1 de ton Présage sur la cible." });
            c.Add(new Mention { Id = "vorace", Kind = MentionKind.Vorace, Name = "Vorace", Text = "+6 dégâts. Dévore les Présages de la cible.", Louche = true });
            c.Add(new Mention { Id = "brouillonne", Kind = MentionKind.Brouillonne, Name = "Brouillonne", Text = "Coûte 1 de moins. La cible est tirée au hasard.", Louche = true });
        }

        private static void Boss(ArcanaCatalog c, string id, string name, int cost, bool target, string text, Move move, int copies, bool exhaust = false)
        {
            c.Add(new BossCard { Id = id, Name = name, Cost = cost, NeedsTarget = target, Text = text, Move = move, Exhaust = exhaust, Vfx = id });
            for (int i = 0; i < copies; i++) c.BossDeck.Add(id);
        }

        private static VoteOption Opt(string label, string text, string result, params EvFx[] fx)
        {
            var o = new VoteOption { Label = label, Text = text, Result = result };
            o.Effects.AddRange(fx);
            return o;
        }

        private static EvFx Ev(EvOp op, int amount = 0, string card = null) => new EvFx { Op = op, Amount = amount, CardId = card };

        /// Une rencontre de chapitre : identifiant « ch3_elite », difficulté du chapitre appliquée.
        private static void Ch(ArcanaCatalog c, int chapter, string slot, string name, params string[] foes)
        {
            var e = new Encounter
            {
                Id = "ch" + chapter + "_" + slot, Name = name, Chapter = chapter, Elite = slot == "elite", Boss = slot == "boss",
                HpPercent = c.Balance.ChapterHp[chapter], DamagePercent = c.Balance.ChapterDamage[chapter]
            };
            e.Foes.AddRange(foes);
            c.Add(e);
        }

        private static Move M(MoveOp op, int amount = 0, int hits = 1) => new Move { Op = op, Amount = amount, Hits = hits };

        private static void Bestiary(ArcanaCatalog c)
        {
            c.Add(new Foe { Id = "rongeur", Name = "Chérubin Affamé", Hp = 115, Text = "Un visage d'enfant, trop de dents.",
                Pattern = { M(MoveOp.Attack, 14), M(MoveOp.Attack, 8, 2), M(MoveOp.Armor, 20) } });
            c.Add(new Foe { Id = "hurleur", Name = "Le Clairon", Hp = 155, Text = "Un ange dont la tête est une trompette.",
                Pattern = { M(MoveOp.AttackAll, 8), M(MoveOp.Attack, 21), M(MoveOp.Strengthen, 3) } });
            c.Add(new Foe { Id = "larve", Name = "Choriste", Hp = 85, Text = "Chante, et les plaies des anges se referment.",
                Pattern = { M(MoveOp.Attack, 11), M(MoveOp.HealAllies, 20), M(MoveOp.Attack, 13) } });
            c.Add(new Foe { Id = "gomme", Name = "Le Greffier", Hp = 145, Text = "Raye des noms dans le Livre de Vie.",
                Pattern = { M(MoveOp.Attack, 14), M(MoveOp.Attack, 18), M(MoveOp.Purge) } });
            c.Add(new Foe { Id = "ombre", Name = "Voix sans Bouche", Hp = 110, HiddenIntent = true, Text = "Un écho de Melchisédech. Fait exactement ce que ferait le possédé.",
                Pattern = { M(MoveOp.Shadow), M(MoveOp.Attack, 16), M(MoveOp.Shadow), M(MoveOp.Attack, 11, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "pendu", Name = "L'Ophanim", Hp = 540, Text = "Élite. Des roues dans des roues, couvertes d'yeux.",
                Pattern = { M(MoveOp.Attack, 29), M(MoveOp.JamAll, 1), M(MoveOp.AttackAll, 14), M(MoveOp.Armor, 50), M(MoveOp.Attack, 16, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "lune", Name = "Gabriel aux Mille Yeux", Hp = 900, Text = "Boss. L'annonciateur. Il vous a vus venir.",
                Pattern = { M(MoveOp.AttackAll, 14), M(MoveOp.Attack, 35), M(MoveOp.JamAll, 1), M(MoveOp.Attack, 16, 2), M(MoveOp.Strengthen, 3), M(MoveOp.AttackAll, 18) },
                EnrageBelowPercent = 40, EnragePattern = { M(MoveOp.AttackAll, 22), M(MoveOp.Attack, 45), M(MoveOp.Purge), M(MoveOp.Attack, 21, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "diable", Name = "Melchisédech", Hp = 1200, Text = "Boss final. Roi de Salem, prêtre sans père ni mère, sans commencement ni fin.",
                Pattern = { M(MoveOp.Attack, 38), M(MoveOp.JamAll, 1), M(MoveOp.AttackAll, 19), M(MoveOp.Shadow), M(MoveOp.Attack, 21, 2), M(MoveOp.Strengthen, 4) },
                EnrageBelowPercent = 35, EnragePattern = { M(MoveOp.AttackAll, 25), M(MoveOp.Attack, 50), M(MoveOp.Shadow), M(MoveOp.Attack, 25, 2) } });

            // ----- Melchisédech joué par le possédé : son deck -----
            Boss(c, "petite_main", "Petite Main", 1, true, "{0} dégâts à un héros.", M(MoveOp.Attack, 12), 3);
            Boss(c, "caprice", "Trois Fois Béni", 1, true, "{0} dégâts, trois fois, au même héros.", M(MoveOp.Attack, 4, 3), 2);
            Boss(c, "colere", "La Paix", 2, false, "{0} dégâts à tous les héros.", M(MoveOp.AttackAll, 12), 2);
            Boss(c, "habits", "Grands Habits", 1, false, "{0} Armure.", M(MoveOp.Armor, 18), 2);
            Boss(c, "dent_de_lait", "Dent de Lait", 1, true, "{0} Stigmates sur la pioche d'un héros.", M(MoveOp.Stigma, 2), 1);
            Boss(c, "prenom", "Prénom", 1, true, "Un héros a {0} énergie de moins à son prochain tour.", M(MoveOp.Numb, 1), 1);
            Boss(c, "trou_de_memoire", "Trou de Mémoire", 1, false, "Efface la moitié de ton Présage le plus avancé.", M(MoveOp.Dissonance), 1);
            Boss(c, "berceuse", "Le Vin", 2, false, "+{0} Force pour tout le combat. Mue.", M(MoveOp.Strengthen, 2), 1, true);
            Boss(c, "il_a_faim", "Le Pain", 2, false, "Récupère {0} PV. Mue.", M(MoveOp.HealAllies, 60), 1, true);
            Boss(c, "poignee", "La Poignée de Main", 1, false, "Chaque héros a {0} énergie de moins à son prochain tour. Mue.", M(MoveOp.NumbAll, 1), 0, true);
            c.BossCards["poignee"].Flavor = "Il y avait une réponse à cette poignée de main. Ils la savaient tous. Vous, non.";
            Boss(c, "roues", "Les Roues du Trône", 2, false, "{0} dégâts à tous les héros, deux fois.", M(MoveOp.AttackAll, 8, 2), 0);
            Boss(c, "sans_pere", "Sans Père ni Mère", 2, false, "Efface tous les Présages. Mue.", M(MoveOp.Purge), 0, true);

            // ----- La boutique secrète du possédé -----
            c.Add(new PossessedBuy { Id = "benir", Name = "Bénir les anges", Cost = 2, Kind = BuyKind.Benir, Text = "Au prochain combat, les anges ont 15 % de PV en plus." });
            c.Add(new PossessedBuy { Id = "aiguiser", Name = "Aiguiser les plumes", Cost = 2, Kind = BuyKind.Aiguiser, Text = "Au prochain combat, chaque ange frappe plus fort (+1 Force)." });
            c.Add(new PossessedBuy { Id = "renfort", Name = "Appeler un Choriste", Cost = 3, Kind = BuyKind.Renfort, Text = "Au prochain combat, un Choriste de plus attend la table." });
            c.Add(new PossessedBuy { Id = "sacre", Name = "Sacrer le gardien", Cost = 3, Kind = BuyKind.Sacre, Text = "Le prochain élite ou boss a 20 % de PV en plus et commence avec 25 Armure." });
            c.Add(new PossessedBuy { Id = "voix", Name = "Une Voix de plus", Cost = 1, Kind = BuyKind.Voix, Text = "Au prochain combat, tu as une Voix de plus." });
            c.Add(new PossessedBuy { Id = "sceau_chair", Name = "Sceau de Chair", Cost = 3, Kind = BuyKind.SceauChair, Seal = true, Text = "Au combat final, Melchisédech a 10 % de PV en plus." });
            c.Add(new PossessedBuy { Id = "sceau_colere", Name = "Sceau de Colère", Cost = 3, Kind = BuyKind.SceauColere, Seal = true, Text = "Au combat final, Melchisédech commence avec +1 Force." });
            c.Add(new PossessedBuy { Id = "sceau_hate", Name = "Sceau de Hâte", Cost = 3, Kind = BuyKind.SceauHate, Seal = true, Text = "Au combat final, tu pioches 1 carte de plus par tour et tu as 1 énergie de plus au premier tour." });
            c.Add(new PossessedBuy { Id = "sceau_trone", Name = "Sceau du Trône", Cost = 4, Kind = BuyKind.SceauTrone, Seal = true, Text = "Au combat final, Le Greffier se tient à côté de Melchisédech." });
            c.Add(new PossessedBuy { Id = "sceau_silence", Name = "Sceau du Silence", Cost = 3, Kind = BuyKind.SceauSilence, Seal = true, Text = "Au combat final, le premier Grand Arcane sur Melchisédech est étouffé." });

            // ----- Les objectifs secrets du possédé (un par combat, +1 Dîme) -----
            c.Add(new Objective { Id = "chute", Name = "La Chute", Kind = ObjectiveKind.Chute, Text = "Qu'un autre que toi tombe à terre pendant ce combat." });
            c.Add(new Objective { Id = "lenteur", Name = "La Lenteur", Kind = ObjectiveKind.Lenteur, Text = "Que ce combat dure au moins 7 tours (9 contre un élite ou un boss)." });
            c.Add(new Objective { Id = "silence", Name = "La Sourdine", Kind = ObjectiveKind.Silence, Text = "Qu'aucun Grand Arcane n'éclate pendant ce combat." });
            c.Add(new Objective { Id = "saignee", Name = "La Saignée", Kind = ObjectiveKind.Saignee, Text = "Que la table perde au moins 30 % de ses PV pendant ce combat." });
            c.Add(new Objective { Id = "indemne", Name = "L'Indemne", Kind = ObjectiveKind.Indemne, Text = "Finis ce combat en meilleur état que tous les autres." });

            // ----- Les événements votés -----
            c.Add(new VoteEvent { Id = "balance", Name = "La Balance", Mode = VoteMode.Secret, PossessedBreaksTies = true,
                Text = "Une balance plus grande que vous. Deux plateaux vides. Un écriteau : « Posez un caillou. Un seul. »",
                Why = "À deux contre deux, toute la table apprend de quel côté le possédé a voté.",
                Options = {
                    Opt("Plateau de gauche", "Tout le monde récupère 8 PV.", "Le plateau de gauche descend.", Ev(EvOp.HealAll, 8)),
                    Opt("Plateau de droite", "Tout le monde améliore une carte et perd 4 PV max.", "Le plateau de droite descend.", Ev(EvOp.UpgradeAll, 1), Ev(EvOp.MaxHpAll, -4)) } });
            c.Add(new VoteEvent { Id = "arc", Name = "L'Arc", Mode = VoteMode.Unanimity,
                Text = "Un arc-en-ciel est tombé assez bas pour qu'on le touche. Il est tiède, comme une promesse qu'on tient encore.",
                Why = "Un seul bulletin bloque le meilleur gain. Tout le monde cherche le « contre ».",
                Options = {
                    Opt("En détacher un morceau", "Si tout le monde le veut : chacun améliore deux cartes.", "Il en reste six couleurs.", Ev(EvOp.UpgradeAll, 2)),
                    Opt("Se contenter de le toucher", "Tout le monde récupère 6 PV.", "Il manquait une voix. Personne ne la réclame.", Ev(EvOp.HealAll, 6)) } });
            c.Add(new VoteEvent { Id = "champ", Name = "Le Champ", Mode = VoteMode.Secret, ExtraCountsAs = 0,
                Text = "Du blé mûr à perte de vue. Au milieu, des habits tiennent debout tout seuls, les bras en croix.",
                Why = "Le possédé glisse un bulletin de plus : la table compte un bulletin de trop, sans savoir de qui.",
                Options = {
                    Opt("Fouiller les poches", "Tout le monde gagne 15 pièces.", "Des clefs, un ticket, quelques pièces.", Ev(EvOp.GoldAll, 15)),
                    Opt("Dormir dans les blés", "Tout le monde récupère 10 PV.", "Vous dormez. Personne ne rêve la même chose.", Ev(EvOp.HealAll, 10)) },
                Extra = Opt("Secouer les habits", "Compte comme « Fouiller ». En plus, tout le monde perd 4 PV.", "Quelqu'un a dérangé les habits. Ils ont eu l'air de se retourner.", Ev(EvOp.LoseHpAll, 4)) });
            c.Add(new VoteEvent { Id = "trou", Name = "Le Trou", Mode = VoteMode.Designate,
                Text = "À force de gommer, on a troué la page. Dessous, c'est creux. Quelque chose y sourit et réclame une offrande.",
                Why = "On regarde qui envoie qui. Le possédé pousse le plus fragile.",
                Options = { Opt("Désigner celui qui descend", "Le désigné perd 7 PV. Les autres améliorent une carte.", "Il remonte. Il ne dit pas ce qu'il a vu.", Ev(EvOp.LoseHpOne, 7), Ev(EvOp.UpgradeOthers, 1)) } });
            c.Add(new VoteEvent { Id = "gamelle", Name = "La Gamelle", Mode = VoteMode.Designate,
                Text = "Une gamelle pleine, au milieu de rien. Il y a un nom écrit dessus. Ce n'est le nom d'aucun de vous.",
                Why = "On voit qui nourrit qui.",
                Options = { Opt("Désigner celui qui mange", "Le désigné récupère 14 PV.", "C'est ce qu'il préférait. Il ne sait pas comment il le sait.", Ev(EvOp.HealOne, 14)) } });
            c.Add(new VoteEvent { Id = "guichet", Name = "Le Guichet", Mode = VoteMode.Secret, Naming = true, NamingThreshold = 2, Vocal = true, DiscussSeconds = 30,
                Text = "Un guichet au milieu du chemin. PRENEZ UN NUMÉRO. Sur la tablette, un formulaire : « Y a-t-il un prêtre parmi vous ? Si oui, lequel ? »",
                Why = "Une répétition du tribunal, avec un vrai prix : nommé deux fois, on est maudit, et la Dîme bouge selon qu'on a visé juste." });
            c.Add(new VoteEvent { Id = "marteau", Name = "Le Marteau", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45,
                Text = "Un marteau de juge posé sur une souche, trop lourd pour une seule patte. Celui qui le soulève devra frapper quelqu'un.",
                Why = "La table confie un pouvoir à un joueur, qui punit celui qu'il soupçonne. Si elle le confie au possédé, il frappe un innocent.",
                Options = { Opt("Désigner qui porte le Marteau", "Le désigné choisit un autre joueur et le punit : saisir la moitié de son argent, lui confisquer un souvenir, ou le bâillonner.", "Il soulève le Marteau. Tout le monde recule d'un pas.", Ev(EvOp.Hammer)) } });
            c.Add(new VoteEvent { Id = "onction", Name = "L'Onction", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45,
                Text = "Une fiole d'huile tiède, assez pour un seul front. Celui qui la reçoit ira plus vite que les autres, jusqu'au bout.",
                Why = "Un pouvoir durable pour un seul. Donné au possédé, il est perdu pour le combat final.",
                Options = { Opt("Désigner qui reçoit l'huile", "Le désigné a 1 énergie de plus au premier tour de chaque combat.", "L'huile coule. Ça sent le pain chaud.", Ev(EvOp.Anoint, 1)) } });
            c.Add(new VoteEvent { Id = "garde", Name = "Le Tour de Garde", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45,
                Text = "La nuit tombe d'un coup, comme un rideau. Il faut que l'un de vous veille pendant que les autres dorment. Choisissez bien à qui vous tournez le dos.",
                Why = "La table accorde sa confiance à un joueur. S'il est loyal, tout va bien. Si c'est le possédé, il ouvre la porte : les anges du prochain combat sont plus forts, et la table lit seulement « Quelqu'un a payé la Dîme », exactement comme pour un achat ordinaire du possédé. Le malus ne désigne donc personne.",
                Options = { Opt("Désigner qui monte la garde", "Les autres dorment et récupèrent 10 PV. Celui qui veille ne récupère rien.", "Tout le monde dort, sauf un. Au matin, rien n'a l'air d'avoir bougé.", Ev(EvOp.HealOthers, 10), Ev(EvOp.Trust)) } });
            c.Add(new VoteEvent { Id = "fez", Name = "Le Fez", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 60, Unique = true,
                Text = "Un portemanteau, tout seul, au milieu du chemin. Dessus, un fez rouge à gland noir. Dans la coiffe, une étiquette cousue : « Ne se prête pas. Ne se rend pas. » Il n'y en a qu'un, et il faut bien que quelqu'un le porte. Sur le portemanteau, quelqu'un a écrit : « ILS PORTENT TOUS LE MÊME CHAPEAU. » Dessous, griffé à hauteur de rat : « IL M'ALLAIT BIEN. »",
                WhisperLoyal = "Il ne tombe pas sur tes yeux. C'est la première fois que quelque chose est à ta taille.", WhisperPossessed = "Il te va. Garde-le pour le jour où tu changeras d'habits.",
                Why = "Une seule fois par partie. La table coiffe un joueur, qui garde le fez jusqu'au bout. Rien ne se passe sur le moment, quel que soit son camp. Au combat final, le fez sert le camp de celui qui le porte : s'il est à la table, toute la table est aidée ; s'il tient Melchisédech, c'est Melchisédech qui est aidé. Comme la possession peut changer de tête au tribunal, le porteur devient l'enjeu de toute la fin de partie.",
                Options = { Opt("Désigner qui porte le fez", "Le désigné porte le fez jusqu'au combat final. Ce jour-là, le fez aide le camp de celui qui le porte.", "Il le coiffe. Il lui va très bien. C'est ce qui inquiète.", Ev(EvOp.Fez)) } });
            c.Add(new VoteEvent { Id = "fouille", Name = "La Fouille", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45,
                Text = "Un portique au milieu du chemin, sans mur autour. Il ne laisse passer qu'un seul d'entre vous, et il vide ses poches devant tout le monde.",
                Why = "Le deck du désigné est montré à tous : les cartes louches se voient.",
                Options = { Opt("Désigner qui passe le portique", "Toutes les cartes du désigné sont montrées à la table.", "Le portique sonne. Tout est étalé par terre.", Ev(EvOp.Search)) } });

            // ----- Les anges des chapitres II à VI -----
            c.Add(new Foe { Id = "delta", Name = "Le Delta", Hp = 100, Text = "Un triangle, un œil au milieu. Il vous regarde penser, et ça fatigue.",
                Pattern = { M(MoveOp.Numb, 1), M(MoveOp.Attack, 13), M(MoveOp.Armor, 16), M(MoveOp.Attack, 7, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "le_pendu", Name = "Le Pendu", Hp = 560, Text = "Élite. Pendu par un pied à un clou du ciel. Il a tout vu.",
                Pattern = { M(MoveOp.Stigma, 2), M(MoveOp.Attack, 31), M(MoveOp.Armor, 45), M(MoveOp.AttackAll, 15), M(MoveOp.Attack, 17, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "amoureux", Name = "L'Amoureux", Hp = 580, Text = "Élite. Il ne frappe que ceux qu'il préfère. Il vous préfère tous.",
                Pattern = { M(MoveOp.Attack, 17, 2), M(MoveOp.HealAllies, 45), M(MoveOp.AttackAll, 16), M(MoveOp.Numb, 1), M(MoveOp.Attack, 35) } });
            c.Add(new Foe { Unstoppable = true, Id = "papesse", Name = "La Papesse", Hp = 620, Text = "Élite. Elle tient le Livre de Vie ouvert à votre page.",
                Pattern = { M(MoveOp.Attack, 34), M(MoveOp.JamAll, 1), M(MoveOp.Purge), M(MoveOp.AttackAll, 17), M(MoveOp.Armor, 50), M(MoveOp.Stigma, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "tablee", Name = "La Tablée", Hp = 640, HiddenIntent = true, Text = "Élite. Les anciens possédés, assis, le couvert mis. Personne ne dit ce qu'il va faire.",
                Pattern = { M(MoveOp.Shadow), M(MoveOp.AttackAll, 17), M(MoveOp.Attack, 38), M(MoveOp.Shadow), M(MoveOp.Strengthen, 3), M(MoveOp.Attack, 19, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "la_lune", Name = "La Lune", Hp = 940, HiddenIntent = true, Text = "Boss. Elle ne montre jamais la même face. Seul le Hibou voit ce qu'elle prépare.",
                Pattern = { M(MoveOp.AttackAll, 14), M(MoveOp.Attack, 34), M(MoveOp.Numb, 1), M(MoveOp.Attack, 16, 2), M(MoveOp.Armor, 45), M(MoveOp.AttackAll, 18) },
                EnrageBelowPercent = 40, EnragePattern = { M(MoveOp.AttackAll, 21), M(MoveOp.Attack, 44), M(MoveOp.Dissonance), M(MoveOp.Attack, 21, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "vivant", Name = "Le Vivant", Hp = 900, Text = "Boss. Quatre faces, une épée de feu qui tourne. Il garde le Jardin fermé.",
                Pattern = { M(MoveOp.Attack, 16, 2), M(MoveOp.Strengthen, 2), M(MoveOp.AttackAll, 15), M(MoveOp.Attack, 36), M(MoveOp.Armor, 40), M(MoveOp.AttackAll, 10, 2) },
                EnrageBelowPercent = 35, EnragePattern = { M(MoveOp.AttackAll, 20), M(MoveOp.Attack, 21, 2), M(MoveOp.Armor, 30), M(MoveOp.Attack, 44) } });
            c.Add(new Foe { Unstoppable = true, Id = "seraphin", Name = "Le Séraphin", Hp = 1000, Text = "Boss. Six ailes : deux sur les yeux, deux sur les pieds, deux pour vous.",
                Pattern = { M(MoveOp.AttackAll, 7, 3), M(MoveOp.Armor, 60), M(MoveOp.Stigma, 2), M(MoveOp.Attack, 38), M(MoveOp.HealAllies, 50), M(MoveOp.AttackAll, 19) },
                EnrageBelowPercent = 35, EnragePattern = { M(MoveOp.AttackAll, 9, 3), M(MoveOp.Attack, 46), M(MoveOp.Stigma, 2), M(MoveOp.AttackAll, 24) } });
            c.Add(new Foe { Unstoppable = true, Id = "justice", Name = "La Justice", Hp = 940, Text = "Boss. L'Accusateur, à son pupitre : une balance, une épée, votre dossier.",
                Pattern = { M(MoveOp.Dissonance), M(MoveOp.Attack, 40), M(MoveOp.JamAll, 1), M(MoveOp.AttackAll, 19), M(MoveOp.Purge), M(MoveOp.Attack, 22, 2) },
                EnrageBelowPercent = 35, EnragePattern = { M(MoveOp.AttackAll, 24), M(MoveOp.Attack, 50), M(MoveOp.Dissonance), M(MoveOp.Attack, 25, 2) } });

            c.Add(new Encounter { Id = "marge", Name = "Le Parvis", Foes = { "rongeur", "rongeur", "larve" } });
            c.Add(new Encounter { Id = "choeur", Name = "Le Chœur", Foes = { "hurleur", "larve", "larve" } });
            c.Add(new Encounter { Id = "rature", Name = "Le Greffe", Foes = { "gomme", "rongeur", "hurleur" } });
            c.Add(new Encounter { Id = "soupcon", Name = "L'Écho", Foes = { "ombre", "rongeur", "rongeur" } });
            c.Add(new Encounter { Id = "pendu", Name = "L'Ophanim", Elite = true, Foes = { "pendu", "larve" } });
            c.Add(new Encounter { Id = "lune", Name = "Gabriel", Boss = true, Foes = { "lune", "ombre" } });
            c.Add(new Encounter { Id = "diable", Name = "Melchisédech", Boss = true, Foes = { "diable", "gomme" } });
            // ----- Les six chapitres : trois rencontres normales (a, b, c), un élite, un boss -----
            Ch(c, 1, "a", "Les Premiers Barreaux", "rongeur", "rongeur", "larve");
            Ch(c, 1, "b", "Les Guetteurs", "hurleur", "larve", "larve");
            Ch(c, 1, "c", "Les Blés", "rongeur", "hurleur", "rongeur");
            Ch(c, 1, "elite", "L'Ophanim", "pendu", "larve");
            Ch(c, 1, "boss", "Gabriel", "lune", "ombre");
            Ch(c, 2, "a", "Les Étoiles Tombées", "ombre", "larve", "delta");
            Ch(c, 2, "b", "Les Yeux du Plafond", "delta", "delta", "larve");
            Ch(c, 2, "c", "Le Chant du Dessus", "larve", "ombre", "larve");
            Ch(c, 2, "elite", "Le Pendu", "le_pendu", "delta");
            Ch(c, 2, "boss", "La Lune", "la_lune", "ombre");
            Ch(c, 3, "a", "Les Jardiniers", "rongeur", "rongeur", "rongeur");
            Ch(c, 3, "b", "La Taille", "rongeur", "larve", "larve");
            Ch(c, 3, "c", "Le Verger", "larve", "rongeur", "hurleur");
            Ch(c, 3, "elite", "L'Amoureux", "amoureux", "larve");
            Ch(c, 3, "boss", "Le Vivant", "vivant", "rongeur");
            Ch(c, 4, "a", "Les Sonneurs", "hurleur", "larve", "delta");
            Ch(c, 4, "b", "La Surface", "delta", "larve", "delta");
            Ch(c, 4, "c", "Les Reflets", "hurleur", "delta", "delta");
            Ch(c, 4, "elite", "La Vigie", "delta", "delta", "delta", "delta");
            Ch(c, 4, "boss", "Le Séraphin", "seraphin", "larve");
            Ch(c, 5, "a", "Le Greffe", "gomme", "ombre", "gomme");
            Ch(c, 5, "b", "Les Douze Portes", "gomme", "hurleur", "delta");
            Ch(c, 5, "c", "La Salle d'Attente", "ombre", "ombre", "gomme");
            Ch(c, 5, "elite", "La Papesse", "papesse", "gomme");
            Ch(c, 5, "boss", "La Justice", "justice", "gomme");
            Ch(c, 6, "a", "Les Échos de Salem", "ombre", "ombre", "ombre");
            Ch(c, 6, "b", "L'Antichambre", "ombre", "gomme", "delta");
            Ch(c, 6, "c", "Les Vêtements Vides", "ombre", "rongeur", "ombre");
            Ch(c, 6, "elite", "La Tablée", "tablee", "ombre");
            Ch(c, 6, "boss", "Melchisédech", "diable", "gomme");

        }
    }
}
