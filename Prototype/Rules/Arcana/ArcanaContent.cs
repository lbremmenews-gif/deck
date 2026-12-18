using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Tout le contenu du combat à deck : 4 classes, leurs cartes, les cartes d'Accord, les mentions, le bestiaire.
    public static partial class ArcanaContent
    {
        public const string Crapaud = "crapaud", Rat = "rat", Hibou = "hibou", Serpent = "serpent", Neutre = "accord";
        private const CardKind A = CardKind.Attaque, P = CardKind.Parade, W = CardKind.Pouvoir;
        private const Rarity D = Rarity.Depart, C1 = Rarity.Commune, PC = Rarity.PeuCommune, R = Rarity.Rare, L = Rarity.Legendaire, MY = Rarity.Mythique;

        public static ArcanaCatalog Build()
        {
            var c = new ArcanaCatalog();
            Tokens(c);
            CrapaudCards(c); RatCards(c); HibouCards(c); SerpentCards(c); NeutralCards(c); Atouts(c); BridgeCards(c);
            ArcanaFamiliars.Build(c);
            GueuleCards(c);
            Classes(c); NewHeroes(c); Mentions(c); Bestiary(c); Scenes(c);
            ArcanaRelics.Build(c);
            ArcanaFioles.Build(c);
            ArcanaBag.Build(c);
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
        private static Fx Forge(int n, bool noUp = false) => new Fx { Op = Op.Forge, Amount = n, Sel = Sel.Self, NoUp = noUp };
        private static Fx Light(int kind) => new Fx { Op = Op.Light, Amount = 1, Candle = kind, NoUp = true };
        private static Fx First(Fx f) { f.IfFirst = true; return f; }
        /// Les formes du Hibou : 0 = Lumière, 1 = Ombre, 2 = l'autre forme.
        private static Fx Form(int mode) => new Fx { Op = Op.Form, Amount = mode, Sel = Sel.Self, NoUp = true };
        private static Fx InShadow(Fx f) { f.IfShadow = true; return f; }
        /// Les familiers du Serpent.
        private static Fx Summon(string id) => new Fx { Op = Op.Summon, CardId = id, Sel = Sel.Self, NoUp = true };
        private static Fx Bite(int times, string orSummon = null) => new Fx { Op = Op.Bite, Amount = times, CardId = orSummon, NoUp = true };
        private static Fx Feed(int hp, int bite, string orSummon = null) => new Fx { Op = Op.Feed, Amount = hp, Per = bite, CardId = orSummon, Sel = Sel.Self };
        private static Fx Give(string card, int n, Sel sel = Sel.Self) => new Fx { Op = Op.AddCard, CardId = card, Amount = n, Sel = sel };

        private static ArcanaCard Card(ArcanaCatalog c, string cls, Rarity r, string arch, string id, string name, int cost, CardKind kind, Aim aim, string text, params Fx[] fx)
        {
            var d = new ArcanaCard { Id = id, ClassId = cls, Rarity = r, Archetype = arch, Name = name, Cost = cost, Kind = kind, Aim = aim, Text = text };
            d.Effects.AddRange(fx);
            if (cost < 0) { d.CostX = true; d.Cost = 0; }
            // Une carte sans chiffre qui monte à l'amélioration coûte 1 de moins améliorée (jamais moins de 1 : voir ArcanaCombat.Reduced).
            if (!fx.Any(f => !f.NoUp && f.Amount > 0 && ArcanaCombat.Upgradable(f.Op)) && kind != W && !d.CostX)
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

        /// Le texte de « La Cuirasse ». Elle n'arrive qu'à la Forge maximale : quand la Forge est plafonnée là (Balance.ForgeMax égale à
        /// CuirasseForge), son Armure ne change plus et la carte la dit en chiffre (« 10 Armure »).
        public static string CuirasseText(Balance b)
        {
            if (b != null && b.ForgeMax > 0 && b.ForgeMax == b.CuirasseForge) return "À la fin de ton tour : " + b.ForgeMax * b.CuirassePercent / 100 + " Armure.";
            int pct = b != null ? b.CuirassePercent : 100;
            return "À la fin de ton tour : Armure égale à " + (pct == 100 ? "ta Forge." : pct == 50 ? "la moitié de ta Forge." : pct + " % de ta Forge.");
        }

        // ---------- Jetons et malédictions ----------

        private static void Tokens(ArcanaCatalog c)
        {
            ArcanaCard b = Card(c, Rat, Rarity.Jeton, "babioles", "babiole", "Babiole", 0, A, Aim.Enemy, "{0} dégâts. Mue.", Dmg(4));
            b.Exhaust = true;
            ArcanaCard ep = Card(c, Crapaud, Rarity.Jeton, "forge", "epee", "L'Épée", 2, A, Aim.Enemy, "Veille. {0} dégâts.", DmgS(8, Scale.Forge, 1));
            ep.Retain = true;
            // « La Cuirasse » : elle arrive dans la main à la Forge maximale (Balance.CuirasseForge), une fois par combat (demande de Loïc du
            // 13 décembre : « une sorte de super armure, d'où le fait qu'il ait une armure sur lui sur la carte »).
            Power(c, Crapaud, Rarity.Jeton, "forge", "cuirasse", "La Cuirasse", 1, CuirasseText(c.Balance), PassiveKind.ForgeArmor, 1, true);
            c.Add(new ArcanaCard { Id = "stigmate", ClassId = "", Rarity = Rarity.Jeton, Name = "Stigmate", Kind = CardKind.Malediction, Unplayable = true, EndTurnHpLoss = 2,
                Text = "Injouable. Si elle est dans ta main à la fin du tour : perds 2 PV." });
            c.Add(new ArcanaCard { Id = "parasite", ClassId = "", Rarity = Rarity.Jeton, Name = "Membre fantôme", Kind = CardKind.Malediction, Unplayable = true, Exhaust = true,
                Text = "Injouable. Prend une place dans ta main, puis disparaît." });
            c.Add(new ArcanaCard { Id = "opprobre", ClassId = "", Rarity = Rarity.Jeton, Name = "Opprobre", Kind = CardKind.Malediction, Unplayable = true, Retain = true,
                Text = "Injouable. Reste dans ta main. Reçue pour avoir été condamné à tort au tribunal." });
        }

        // ---------- Refonte du 10 décembre (demande de Loïc : « on ne réfléchit pas, on balance les cartes dans n'importe quel ordre et ça marche »,
        // « ça part dans tous les sens ») : trois styles par héros, une idée par carte, des textes courts, presque plus de cartes à 0 énergie,
        // et dans chaque style des cartes qui PRÉPARENT (Armure, Entailles, Forge, Babioles, Gage, Ombre, Veille, Brûlure, familier, Mue)
        // et des cartes qui en PROFITENT : l'ordre dans lequel on les joue compte. Identifiants, noms et illustrations n'ont pas changé.

        /// Un effet dont le chiffre ne monte pas quand la carte est améliorée (une pioche en plus, une Babiole...).
        private static Fx Fixed(Fx f) { f.NoUp = true; return f; }

        // ---------- CRAPAUD : Le Rocher (Armure), La Scie (Entailles), La Forge (L'Épée) ----------

        private static void CrapaudCards(ArcanaCatalog c)
        {
            const string K = Crapaud;
            // Jeu de départ : 5 attaques simples, 5 armures simples.
            Card(c, K, D, "base", "langue", "Coup de Langue", 1, A, Aim.Enemy, "{0} dégâts.", Dmg(6));
            Card(c, K, D, "base", "dos_rond", "Dos Rond", 1, P, Aim.None, "{0} Armure.", Arm(6));

            // --- Le Rocher : empiler de l'Armure (préparer), puis frapper avec ou la donner (profiter) ---
            Card(c, K, C1, "carapace", "ventre_dur", "Ventre Dur", 1, P, Aim.None, "{0} Armure. Pioche 1.", Arm(7), Fixed(Draw(1)));
            Card(c, K, C1, "carapace", "vague_de_vase", "Vague de Vase", 1, A, Aim.Enemy, "{0} Armure. {1} dégâts.", Arm(5), Dmg(5));
            Card(c, K, C1, "carapace", "ecrasement", "Écrasement", 1, A, Aim.Enemy, "{0} dégâts, plus ton Armure.", DmgS(4, Scale.Armor, 1));
            Card(c, K, C1, "carapace", "gonflement", "Gonflement", 2, P, Aim.None, "{0} Armure. Ce tour, qui te frappe subit 3.", Arm(12), new Fx { Op = Op.TempThorns, Amount = 3, NoUp = true });
            Card(c, K, C1, "carapace", "provocation", "Provocation", 1, P, Aim.Other, "{0} Armure. Ce tour, tu prends les coups à la place de cet allié.", Arm(8), F(Op.Taunt)).Accord = true;
            Card(c, K, C1, "carapace", "renfort", "Renfort", 1, P, Aim.Other, "Un allié gagne {0} Armure.", Arm(8, Sel.Target)).Accord = true;
            ArcanaCard po = Card(c, K, C1, "carapace", "peau_offerte", "Peau Offerte", 1, P, Aim.Other, "Un allié gagne autant d'Armure que toi. Mue.", F(Op.GiveArmorEqual));
            po.Exhaust = true; po.Accord = true; po.UpCost = false; po.UpKeep = true;
            Card(c, K, PC, "carapace", "forteresse", "Forteresse", 2, P, Aim.None, "{0} Armure. Mue.", Arm(24)).Exhaust = true;
            Power(c, K, PC, "carapace", "cuir_epais", "Cuir Épais", 1, "Tu gardes la moitié de ton Armure d'un tour à l'autre.", PassiveKind.KeepArmorHalf, 1, true);
            Power(c, K, PC, "carapace", "verrues", "Verrues", 1, "Qui te frappe subit {p}.", PassiveKind.None, 2).Effects.Add(new Fx { Op = Op.Thorns, Amount = 2 });
            Card(c, K, PC, "carapace", "ralliement", "Tous Derrière Moi", 2, P, Aim.None, "TOUS les héros gagnent {0} Armure.", Arm(6, Sel.AllHeroes)).Accord = true;
            Card(c, K, R, "carapace", "double_peau", "Double Peau", 2, P, Aim.None, "Double ton Armure.", F(Op.DoubleArmor));
            Power(c, K, R, "carapace", "maree", "Marée", 2, "Chaque fois qu'une carte te donne de l'Armure : {p} dégâts à un ange au hasard.", PassiveKind.OnArmorGainDamage, 4);
            Power(c, K, R, "carapace", "rancune", "Rancune", 1, "Chaque fois qu'un ange te blesse : +{p} Force.", PassiveKind.HurtForce, 1, true);
            Power(c, K, L, "carapace", "mur_vivant", "Mur Vivant", 2, "Quand une carte te donne de l'Armure, chaque allié en gagne la moitié.", PassiveKind.ShareArmorHalf, 1, true).Accord = true;
            Power(c, K, L, "carapace", "carapace_eternelle", "Carapace Éternelle", 3, "Ton Armure ne tombe plus à la fin du tour.", PassiveKind.KeepArmor, 1, true);
            Card(c, K, L, "carapace", "seisme", "Séisme", 2, A, Aim.None, "Dégâts égaux à ton Armure, à TOUS les anges.", DmgS(0, Scale.Armor, 1, Suit.Epee, Sel.AllEnemies));

            // --- La Scie : poser des Entailles (préparer), puis frapper souvent ou fort (profiter). Toute la table en profite. ---
            Card(c, K, C1, "entaille", "gifle", "Gifle Palmée", 1, A, Aim.Enemy, "{0} dégâts, 3 fois.", Dmg(3, 3));
            Card(c, K, C1, "entaille", "morsure_baveuse", "Morsure Baveuse", 1, A, Aim.Enemy, "{0} dégâts. {1} Entaille.", Dmg(7), Put(Suit.Epee, 1));
            Card(c, K, C1, "entaille", "bond", "Bond", 1, A, Aim.Enemy, "{0} dégâts, 2 fois.", Dmg(5, 2));
            Card(c, K, C1, "entaille", "coup_de_tete", "Coup de Tête", 2, A, Aim.Enemy, "{0} dégâts. {1} Entailles.", Dmg(11), Put(Suit.Epee, 3));
            Card(c, K, C1, "entaille", "premier_sang", "Premier Sang", 1, A, Aim.Enemy, "{0} dégâts. Si personne d'autre n'a joué ce tour : {1} Entailles.", Dmg(7), First(Put(Suit.Epee, 3))).Accord = true;
            Card(c, K, PC, "entaille", "demembrement", "Démembrement", 1, A, Aim.Enemy, "{0} dégâts. Le double si la cible a une Entaille.", new Fx { Op = Op.Damage, Amount = 7, Scale = Scale.DoubleIfMarked, Suit = Suit.Epee });
            Card(c, K, PC, "entaille", "rouleau", "Rouleau", 1, A, Aim.Enemy, "{0} dégâts, +3 par Entaille sur la cible.", DmgS(4, Scale.MarkOnTarget, 3, Suit.Epee));
            Power(c, K, PC, "entaille", "colere_froide", "Colère Froide", 1, "+{p} Force.", PassiveKind.None, 2).Effects.Add(new Fx { Op = Op.Force, Amount = 2, Sel = Sel.Self });
            ArcanaCard lc = Card(c, K, R, "entaille", "langue_collante", "Langue Collante", 2, P, Aim.Enemy, "Ce tour, tes alliés font le double de dégâts à la cible. Mue.", F(Op.Expose));
            lc.Exhaust = true; lc.Accord = true;
            Card(c, K, R, "entaille", "trophee", "Trophée", 1, A, Aim.Enemy, "{0} dégâts. Si elle achève l'ange : +4 dégâts pour toute la partie.", Dmg(9)).KillGrow = 4;
            ArcanaCard ch = Card(c, K, MY, "entaille", "chariot", "VII · Le Chariot", 3, A, Aim.Enemy, "{0} dégâts. Coûte 1 de moins par allié qui a déjà attaqué ce tour.", Dmg(28));
            ch.CostRule = CostRule.PerAllyAttacker; ch.Accord = true;
            ArcanaCard t = Card(c, K, PC, "louche", "gloutonnerie", "Gloutonnerie", 1, A, Aim.Enemy, "{0} dégâts. Dévore toutes les Marques de la cible.", Dmg(16), F(Op.ConsumeMarks));
            t.Louche = true;
            t = Card(c, K, PC, "louche", "eclaboussure", "Éclaboussure", 1, A, Aim.None, "{0} dégâts à TOUS les anges. Chaque allié perd 4 Armure.", Dmg(11, 1, Sel.AllEnemies), F(Op.LoseArmor, 4, Sel.OtherHeroes));
            t.Louche = true;

            // --- La Forge : Forger (préparer), puis frapper avec L'Épée (profiter). Une seule épée, qui grossit tout le combat. ---
            // 18 décembre (Loïc après la bêta 7 : « le Crapaud est trop fort », « il a trop d'armure et de dommage tous les tours ») : la Forge
            // ne dépasse plus Balance.ForgeMax (20), et elle monte moins vite : Coup d'Enclume et Ventre-Fourneau forgeaient 4, Main sur la
            // Garde 5, Trempe 3 par tour. Avec le seul bagage, la Forge maximale arrive vers le 5e tour au lieu du 3e.
            Card(c, K, C1, "forge", "coup_d_enclume", "Coup d'Enclume", 1, A, Aim.Enemy, "{0} dégâts. Forge {1}.", Dmg(6), Forge(3));
            Card(c, K, PC, "forge", "fourneau", "Ventre-Fourneau", 1, P, Aim.None, "{0} Armure. Forge {1}.", Arm(6), Forge(3));
            Card(c, K, PC, "forge", "main_sur_la_garde", "Main sur la Garde", 1, P, Aim.None, "L'Épée revient dans ta main. Forge {1}.", F(Op.Recall), Forge(3));
            Power(c, K, PC, "forge", "pas_pesant", "Pas Pesant", 1, "Chaque carte à 2 énergie ou plus te donne {p} Armure.", PassiveKind.HeavyArmor, 5);
            Power(c, K, R, "forge", "trempe", "Trempe", 1, "Au début de ton tour : Forge {p}.", PassiveKind.TurnForge, 2);
            Power(c, K, R, "forge", "fil_du_rasoir", "Fil du Rasoir", 1, "Forge 2. L'Épée pose {p} Entailles à chaque coup.", PassiveKind.SwordGash, 2).Effects.Add(Forge(2, true));
            Power(c, K, R, "forge", "grand_moulinet", "Grand Moulinet", 2, "Forge 3. L'Épée frappe TOUS les anges.", PassiveKind.SwordAoe, 1, true).Effects.Add(Forge(3, true));
            Power(c, K, L, "forge", "lame_jumelle", "Lame Jumelle", 2, "Forge 4. L'Épée est jouée deux fois.", PassiveKind.SwordTwice, 1, true).Effects.Add(Forge(4, true));
            Power(c, K, MY, "forge", "epee_nenuphar", "L'Épée dans le Nénuphar", 2, "Forge 10. L'Épée ne coûte plus rien.", PassiveKind.SwordFree, 1, true).Effects.Add(Forge(10, true));
        }

        // ---------- RAT : La Pluie (Babioles et Copies), Le Bonneteau (enchaîner), La Saisie (Gage) ----------

        private static void RatCards(ArcanaCatalog c)
        {
            const string K = Rat;
            Card(c, K, D, "base", "pickpocket", "Pickpocket", 1, A, Aim.Enemy, "{0} dégâts, 2 fois.", Dmg(3, 2));
            Card(c, K, D, "base", "esquive", "Esquive", 1, P, Aim.None, "{0} Armure. Pioche 1.", Arm(4), Fixed(Draw(1)));

            // --- La Pluie : recevoir des Babioles et des Copies (préparer), les cartes qui comptent ce qu'on a reçu (profiter) ---
            Card(c, K, C1, "babioles", "poignee", "Poignée de Babioles", 1, P, Aim.None, "Ajoute {0} Babioles à ta main.", Give("babiole", 3));
            Card(c, K, C1, "babioles", "cape", "Cape et Babiole", 1, P, Aim.None, "{0} Armure. Ajoute 1 Babiole à ta main.", Arm(6), Fixed(Give("babiole", 1)));
            Card(c, K, C1, "babioles", "faux_jumeau", "Faux Jumeau", 1, P, Aim.None, "Fais une Copie d'une carte de ta main. Pioche {1}.", F(Op.CopyPick), Draw(1));
            Power(c, K, PC, "babioles", "aiguisees", "Babioles Aiguisées", 1, "Tes Babioles font {p} dégâts de plus.", PassiveKind.BabioleBonus, 3);
            Card(c, K, PC, "babioles", "bis", "Bis !", 1, P, Aim.None, "La prochaine carte que tu joues ce tour est jouée deux fois. Pioche {1}.", F(Op.EchoNext, 1, Sel.Self), Draw(1));
            Card(c, K, PC, "babioles", "singerie", "Singerie", 1, P, Aim.None, "Reçois une Copie de la meilleure carte jouée par un allié ce tour. Pioche {1}.", F(Op.CopyAllyLast), Draw(1)).Accord = true;
            Card(c, K, PC, "babioles", "tempete", "Tempête de Babioles", 1, P, Aim.None, "Défausse ta main. Ajoute 1 Babiole par carte défaussée, plus {1}.", F(Op.DiscardHand), new Fx { Op = Op.AddCard, CardId = "babiole", Amount = 1, Sel = Sel.Self, Scale = Scale.Counted, Per = 1 });
            Card(c, K, R, "babioles", "bric_a_brac", "Bric-à-Brac", 1, A, Aim.Enemy, "{0} dégâts, +5 par Babiole ou Copie reçue ce tour.", DmgS(5, Scale.CreatedThisTurn, 5));
            Power(c, K, R, "babioles", "contrefacon", "Contrefaçon", 1, "Chaque Babiole ou Copie reçue te donne {p} Armure.", PassiveKind.CreateArmor, 2);
            Card(c, K, R, "babioles", "fanfare", "Fanfare", 2, P, Aim.None, "Chaque joueur reçoit 2 Babioles.", Fixed(Give("babiole", 2, Sel.AllHeroes))).Accord = true;
            Card(c, K, R, "gage", "meute", "Meute", 1, A, Aim.Enemy, "{0} dégâts, +6 par allié qui a déjà frappé la cible ce tour.", DmgS(5, Scale.OthersHitTarget, 6)).Accord = true;
            Power(c, K, L, "babioles", "eventail", "Éventail", 2, "Tes Babioles frappent TOUS les anges.", PassiveKind.BabioleAoe, 1, true);
            Card(c, K, L, "babioles", "grelot", "Le Grelot", 1, A, Aim.Enemy, "{0} dégâts. Gagne 6 dégâts pour le combat, puis passe à un allié au hasard.", new Fx { Op = Op.Damage, Amount = 8 }, F(Op.Pass)).Accord = true;
            ArcanaCard so = Card(c, K, L, "babioles", "sosie", "Sosies", 2, P, Aim.None, "Fais une Copie de chaque carte de ta main. Mue.", F(Op.CopyHand));
            so.Exhaust = true;
            Power(c, K, MY, "babioles", "roi_des_rats", "Le Roi des Rats", 3, "Tes cartes à 0 énergie sont jouées deux fois.", PassiveKind.ZeroTwice, 1, true);

            // --- Le Bonneteau : enchaîner les petites cartes (préparer), la dernière frappe pour toutes les autres (profiter) ---
            Card(c, K, C1, "enchainement", "croche_patte", "Croche-Patte", 0, A, Aim.Enemy, "{0} dégâts. Affaibli 1.", Dmg(3), F(Op.Weak, 1));
            Card(c, K, C1, "enchainement", "flechette", "Fléchette", 0, A, Aim.Enemy, "{0} dégâts. Pioche 1.", Dmg(3), Fixed(Draw(1)));
            Card(c, K, C1, "enchainement", "coup_fourre", "Coup Fourré", 1, A, Aim.Enemy, "{0} dégâts. Affaibli 1.", Dmg(7), F(Op.Weak, 1));
            Card(c, K, C1, "enchainement", "entourloupe", "Entourloupe", 1, P, Aim.None, "Pioche {0}. Défausse 1.", Draw(3), F(Op.DiscardPick, 1));
            Card(c, K, C1, "enchainement", "roulade", "Roulade", 1, P, Aim.None, "{0} Armure. Pioche 2.", Arm(4), Fixed(Draw(2)));
            Card(c, K, C1, "enchainement", "petard", "Pétard", 1, A, Aim.None, "Ruse. {0} dégâts à TOUS les anges.", Dmg(7, 1, Sel.AllEnemies)).Sly = true;
            Card(c, K, C1, "enchainement", "passe_passe", "Passe-Passe", 1, P, Aim.Other, "Donne une carte de ta main à un allié. Pioche {1}.", F(Op.GiveCard), Draw(2)).Accord = true;
            Card(c, K, PC, "enchainement", "final", "Final", 1, A, Aim.Enemy, "{0} dégâts, +4 par carte jouée avant elle ce tour.", DmgS(4, Scale.CardsPlayed, 4));
            Power(c, K, PC, "enchainement", "doigts_agiles", "Doigts Agiles", 1, "Chaque carte que tu pioches pendant ton tour : {p} dégâts à un ange au hasard.", PassiveKind.DrawDamage, 3);
            Card(c, K, PC, "enchainement", "relais", "Relais", 1, A, Aim.Enemy, "{0} dégâts. La prochaine Attaque d'un allié sur cette cible est jouée deux fois.", Dmg(7), F(Op.Relay)).Accord = true;
            Power(c, K, R, "enchainement", "mille_tours", "Mille Tours", 1, "Chaque carte que tu joues te donne {p} Armure.", PassiveKind.ArmorPerCardPlayed, 1);
            Power(c, K, R, "gage", "bas_de_laine", "Bas de Laine", 1, "L'énergie que tu ne dépenses pas est gardée pour le tour suivant.", PassiveKind.KeepEnergy, 1, true);
            ArcanaCard tc = Card(c, K, R, "enchainement", "tour_de_cartes", "Tour de Cartes", 0, P, Aim.None, "Défausse ta main, puis pioche autant de cartes. Mue.", F(Op.DiscardHand), new Fx { Op = Op.Draw, Scale = Scale.Counted, Per = 1, Sel = Sel.Self, NoUp = true });
            tc.Exhaust = true; tc.UpCost = false; tc.UpKeep = true;
            Power(c, K, MY, "enchainement", "le_mat", "0 · Le Mat", 3, "Chaque carte que tu joues : {p} dégâts à un ange au hasard.", PassiveKind.DamagePerCardPlayed, 3);

            // --- La Saisie : empiler du Gage (préparer) ; l'ange tombe dès que sa vie passe dessous, et toute la table y aide ---
            Card(c, K, C1, "gage", "chapardage", "Chapardage", 1, A, Aim.Enemy, "{0} dégâts. {1} Gages.", Dmg(6), Put(Suit.Denier, 7));
            Card(c, K, C1, "gage", "mise_en_gage", "Mise en Gage", 1, P, Aim.Enemy, "{0} Gages.", Put(Suit.Denier, 12));
            Card(c, K, PC, "gage", "surenchere", "Surenchère", 1, P, Aim.Enemy, "{0} Gages, plus la moitié du Gage de la cible.", new Fx { Op = Op.Mark, Suit = Suit.Denier, Amount = 8, Scale = Scale.MarkOnTarget, Per = 1, Div = 2 });
            Card(c, K, R, "gage", "brelan", "Brelan", 1, A, Aim.Enemy, "{0} dégâts, +7 par Marque différente sur la cible.", DmgS(6, Scale.SuitsOnTarget, 7)).Accord = true;
            Card(c, K, L, "gage", "pompon", "Le Pompon", 2, A, Aim.Enemy, "Dégâts égaux au Gage de la cible.", DmgS(0, Scale.GageOnTarget, 1));
            ArcanaCard t = Card(c, K, PC, "louche", "main_basse", "Main Basse", 0, P, Aim.Enemy, "Empoche le Gage de la cible : gagne autant d'Armure. Pioche {1}.", F(Op.CashGage), Draw(1));
            t.Louche = true; t.UpCost = false;
            t = Card(c, K, PC, "louche", "tapage", "Tapage", 0, P, Aim.None, "Gagne {0} énergie. Les anges gagnent 1 Force.", F(Op.Energy, 2, Sel.Self), F(Op.FoeForce, 1, Sel.AllEnemies));
            t.Louche = true; t.UpCost = false;
        }

        // ---------- HIBOU : Clair-Obscur (Ombre), La Longue Nuit (Veille), Le Berger (alliés et Aveu) ----------

        private static void HibouCards(ArcanaCatalog c)
        {
            const string K = Hibou;
            Card(c, K, D, "base", "coup_d_aile", "Coup d'Aile", 1, A, Aim.Enemy, "{0} dégâts.", Dmg(5));
            Card(c, K, D, "base", "aile_repliee", "Aile Repliée", 1, P, Aim.Ally, "Un héros gagne {0} Armure.", Arm(5, Sel.Target));

            // --- Clair-Obscur : passer en Ombre (préparer), puis ses cartes d'Armure frappent à +50 % (profiter) ; l'Aube protège toute la table ---
            Card(c, K, C1, "formes", "eclipse", "Éclipse", 1, A, Aim.Enemy, "{0} dégâts. Passe en Ombre.", Dmg(7), Form(1));
            Card(c, K, C1, "formes", "aube", "Aube", 1, P, Aim.Ally, "Passe en Lumière. Un héros gagne {1} Armure.", Form(0), Arm(6, Sel.Target));
            Card(c, K, C1, "formes", "ombre_portee", "Ombre Portée", 1, A, Aim.Enemy, "{0} dégâts. En Ombre : frappe deux fois.", Dmg(7), InShadow(Dmg(7)));
            Card(c, K, C1, "formes", "benediction", "Bénédiction", 1, P, Aim.Ally, "Un héros gagne {0} Armure.", Arm(8, Sel.Target));
            Card(c, K, C1, "formes", "regard_percant", "Regard Perçant", 1, A, Aim.Enemy, "{0} dégâts. La cible perd {1} Force ce tour.", Dmg(6), F(Op.Sap, 4));
            Card(c, K, PC, "formes", "clair_obscur", "Clair-Obscur", 1, P, Aim.None, "Change de forme, puis {1} Armure. Pioche 1.", Form(2), Arm(5), Fixed(Draw(1)));
            Power(c, K, R, "formes", "penombre", "Pénombre", 1, "Ton premier changement de forme de chaque tour : +{p} énergie.", PassiveKind.FormEnergy, 1, true);
            Card(c, K, R, "formes", "office_des_tenebres", "Office des Ténèbres", 2, P, Aim.None, "TOUS les héros gagnent {0} Armure.", Arm(9, Sel.AllHeroes)).Accord = true;
            Power(c, K, L, "formes", "nuit_blanche", "Nuit Blanche", 2, "En Ombre, ton Armure changée en dégâts frappe TOUS les anges.", PassiveKind.ShadowAoe, 1, true);

            // --- La Longue Nuit : garder ses cartes Veille (préparer) ; plus elles restent en main, plus elles frappent (profiter) ---
            Card(c, K, C1, "veille", "coup_de_bec", "Coup de Bec", 1, A, Aim.Enemy, "Veille. {0} dégâts, +3 par tour passé dans ta main.", DmgS(6, Scale.Kept, 3)).Retain = true;
            Card(c, K, C1, "veille", "serres", "Serres", 2, A, Aim.Enemy, "Veille. {0} dégâts, +5 par tour passé dans ta main.", DmgS(12, Scale.Kept, 5)).Retain = true;
            Card(c, K, C1, "veille", "patience", "Patience", 1, P, Aim.None, "Veille. {0} Armure, +3 par tour passé dans ta main.", new Fx { Op = Op.Armor, Amount = 7, Sel = Sel.Self, Scale = Scale.Kept, Per = 3 }).Retain = true;
            Card(c, K, C1, "veille", "vigile", "Vigile", 1, P, Aim.None, "{0} Armure. Garde toute ta main à la fin du tour.", Arm(8), F(Op.RetainHand, 0, Sel.Self));
            Card(c, K, C1, "veille", "cierge_rouge", "Cierge Rouge", 1, A, Aim.None, "Veille. {0} dégâts à TOUS les anges, +2 par tour passé dans ta main.", DmgS(4, Scale.Kept, 2, Suit.Epee, Sel.AllEnemies)).Retain = true;
            Card(c, K, C1, "veille", "cierge_blanc", "Cierge Blanc", 1, P, Aim.None, "Veille. Pioche {0}, +1 par tour passé dans ta main.", new Fx { Op = Op.Draw, Amount = 1, Sel = Sel.Self, Scale = Scale.Kept, Per = 1 }).Retain = true;
            ArcanaCard dm = Card(c, K, PC, "veille", "dernier_mot", "Dernier Mot", 1, A, Aim.Enemy, "Veille. {0} dégâts, +6 par allié qui a déjà fini son tour.", DmgS(6, Scale.AlliesEnded, 6));
            dm.Retain = true; dm.Accord = true;
            Power(c, K, PC, "veille", "aureole", "Auréole", 1, "À la fin de ton tour : {p} Armure par carte encore dans ta main.", PassiveKind.EndTurnArmorPerHandCard, 3);
            ArcanaCard cn = Card(c, K, PC, "veille", "cierge_noir", "Cierge Noir", 2, A, Aim.None, "Veille. {0} dégâts à TOUS les anges. Coûte 1 de moins par tour passé dans ta main.", Dmg(12, 1, Sel.AllEnemies));
            cn.Retain = true; cn.CostRule = CostRule.PerKept;
            Card(c, K, PC, "veille", "souffle", "Souffle", 1, P, Aim.None, "Tes autres cartes Veille en main gagnent {0} tours.", F(Op.AgeKept, 2, Sel.Self));
            Power(c, K, PC, "veille", "meche_longue", "Mèche Longue", 1, "Tes cartes Veille grandissent deux fois plus vite.", PassiveKind.KeptFast, 1, true);
            ArcanaCard lv = Card(c, K, R, "veille", "longue_veille", "Longue Veille", 3, A, Aim.Enemy, "Veille. {0} dégâts. Coûte 1 de moins par tour passé dans ta main.", Dmg(26));
            lv.Retain = true; lv.CostRule = CostRule.PerKept;
            Card(c, K, R, "veille", "veillee", "Veillée", 1, P, Aim.None, "Au prochain tour, TOUS les joueurs piochent {0} cartes de plus.", F(Op.DrawNext, 2, Sel.AllHeroes)).Accord = true;
            Power(c, K, R, "veille", "chandelier", "Chandelier", 1, "Au début de ton tour, si tu as gardé 2 cartes Veille ou plus : +{p} énergie.", PassiveKind.KeptEnergy, 1, true);
            Power(c, K, R, "veille", "veillee_aux_chandelles", "Veillée aux Chandelles", 1, "À la fin de ton tour : {p} dégâts à TOUS les anges par carte Veille en main.", PassiveKind.EndTurnDamagePerKept, 2);
            ArcanaCard pr = Card(c, K, R, "veille", "procession", "Procession", 2, P, Aim.None, "Veille. TOUS les héros gagnent {0} Armure, +2 par tour passé dans ta main.", new Fx { Op = Op.Armor, Amount = 5, Sel = Sel.AllHeroes, Scale = Scale.Kept, Per = 2 });
            pr.Retain = true; pr.Accord = true;
            Card(c, K, L, "veille", "grand_soir", "Le Grand Soir", 2, P, Aim.None, "Tes cartes Veille en main ne coûtent rien ce tour.", F(Op.FreeKept, 0, Sel.Self));
            Power(c, K, MY, "veille", "buisson_ardent", "Le Buisson Ardent", 3, "À la fin de ton tour, tes cartes Veille en main agissent sans être jouées.", PassiveKind.KeptAct, 1, true);
            Power(c, K, MY, "veille", "le_pape", "V · Le Pape", 3, "Tu ne défausses plus ta main à la fin du tour.", PassiveKind.NoDiscard, 1, true);

            // --- Le Berger : faire avouer les anges (préparer : le premier qui frappe un ange qui avoue se protège), soutenir ses alliés avant qu'ils jouent ---
            Card(c, K, C1, "benediction", "confession", "Confession", 1, A, Aim.Enemy, "{0} dégâts. {1} Aveux.", Dmg(5), Put(Suit.Coupe, 2));
            Card(c, K, C1, "benediction", "sermon", "Sermon", 1, A, Aim.None, "{0} dégâts et {1} Aveu à TOUS les anges.", Dmg(3, 1, Sel.AllEnemies), Put(Suit.Coupe, 1, Sel.AllEnemies));
            Card(c, K, C1, "benediction", "hululement", "Hululement", 1, P, Aim.Other, "Un allié gagne {0} Force pour ce tour.", new Fx { Op = Op.TempForce, Amount = 4 }).Accord = true;
            Card(c, K, C1, "benediction", "plume", "Plume", 1, P, Aim.Other, "Un allié pioche {0} cartes.", Draw(2, Sel.Target)).Accord = true;
            ArcanaCard cf = Card(c, K, C1, "benediction", "confiance", "Confiance", 0, P, Aim.Other, "Un allié gagne 1 énergie et pioche {1}. Mue.", Fixed(F(Op.Energy, 1)), Draw(1, Sel.Target));
            cf.Accord = true; cf.Exhaust = true;
            Card(c, K, C1, "benediction", "onction", "Onction", 1, P, Aim.Ally, "Un héros récupère {0} PV. Mue.", new Fx { Op = Op.Heal, Amount = 6 }).Exhaust = true;
            Card(c, K, PC, "benediction", "penitence", "Pénitence", 1, A, Aim.Enemy, "{0} dégâts, +3 par Aveu sur la cible.", DmgS(4, Scale.MarkOnTarget, 3, Suit.Coupe));
            Power(c, K, PC, "benediction", "charite", "Charité", 1, "Chaque carte que tu joues sur un allié te donne {p} Armure.", PassiveKind.ArmorOnAllyCard, 3);
            ArcanaCard don = Card(c, K, PC, "benediction", "don", "Don", 1, P, Aim.Other, "Un allié gagne {0} énergie. Mue.", F(Op.Energy, 2));
            don.Accord = true; don.Exhaust = true;
            Card(c, K, PC, "benediction", "prendre_sur_soi", "Prendre sur Soi", 1, P, Aim.Other, "Retire les Malédictions de la main d'un allié. {1} Armure, +5 par carte retirée.", F(Op.TakeCurses), new Fx { Op = Op.Armor, Amount = 6, Sel = Sel.Self, Scale = Scale.Counted, Per = 5 }).Accord = true;
            Card(c, K, R, "benediction", "denier_du_culte", "Denier du Culte", 1, P, Aim.None, "TOUS les héros gagnent {0} Armure, +2 par point de Dîme.", new Fx { Op = Op.Armor, Amount = 4, Sel = Sel.AllHeroes, Scale = Scale.Dime, Per = 2 }).Accord = true;
            // Demande de Loïc du 10 décembre : la carte rare du Hibou qui relève un héros tombé, une fois par combat, absente du jeu de départ.
            ArcanaCard eo = Card(c, K, R, "benediction", "extreme_onction", "Extrême-Onction", 2, P, Aim.Ally, "Veille. Relève un héros tombé avec 30 % de ses PV. Mue.", Fixed(F(Op.Revive, 30)));
            eo.Exhaust = true; eo.Retain = true; eo.Accord = true;
            ArcanaCard fv = Card(c, K, R, "benediction", "ferveur", "Ferveur", 2, P, Aim.Other, "Un allié gagne {0} Force pour le combat. Mue.", F(Op.Force, 3));
            fv.Accord = true; fv.Exhaust = true;
            ArcanaCard sr = Card(c, K, R, "benediction", "silence_rangs", "Silence dans les Rangs", 1, P, Aim.None, "Les Voix du possédé se taisent jusqu'au prochain tour. TOUS les héros gagnent {1} Armure. Mue.", F(Op.VoiceShield), Arm(5, Sel.AllHeroes));
            sr.Exhaust = true; sr.Accord = true;
            ArcanaCard mi = Card(c, K, L, "benediction", "miracle", "Miracle", 2, P, Aim.None, "TOUS les joueurs gagnent 2 énergie. Mue.", Fixed(F(Op.Energy, 2, Sel.AllHeroes)));
            mi.Exhaust = true; mi.Accord = true;
            Power(c, K, L, "benediction", "sanctuaire", "Sanctuaire", 2, "Au début de chaque tour, le héros le plus blessé gagne {p} Armure.", PassiveKind.WoundedArmorTurn, 7).Accord = true;
            Card(c, K, L, "benediction", "dies_irae", "Dies Irae", 3, A, Aim.None, "Veille. {0} dégâts à TOUS les anges, le double sur ceux qui ont un Aveu.", new Fx { Op = Op.Damage, Amount = 14, Sel = Sel.AllEnemies, Scale = Scale.DoubleIfMarked, Suit = Suit.Coupe }).Retain = true;
            ArcanaCard t = Card(c, K, PC, "louche", "charite_aveugle", "Charité Aveugle", 1, P, Aim.None, "Le plus blessé de tous, anges compris, récupère {0} PV.", new Fx { Op = Op.HealWoundedAny, Amount = 14 });
            t.Louche = true;
            t = Card(c, K, PC, "louche", "grand_pardon", "Grand Pardon", 1, P, Aim.None, "TOUS les héros gagnent {0} Armure. Efface toutes les Marques des anges.", Arm(8, Sel.AllHeroes), F(Op.ClearMarksAll));
            t.Louche = true;
        }

        // ---------- SERPENT : Le Four (Brûlure), La Bête (familier et Gober), La Peau Morte (Mue et sang) ----------

        private static void SerpentCards(ArcanaCatalog c)
        {
            const string K = Serpent;
            Card(c, K, D, "base", "coup_de_croc", "Coup de Croc", 1, A, Aim.Enemy, "{0} dégâts.", Dmg(7));
            Card(c, K, D, "base", "ecailles", "Écailles", 1, P, Aim.None, "{0} Armure. Encore {1} si tu as Mué une carte ce tour.", Arm(5), new Fx { Op = Op.Armor, Amount = 3, Sel = Sel.Self, IfExhausted = true });

            // --- Le Four : poser de la Brûlure (préparer), puis la doubler ou la déclencher (profiter) ---
            Card(c, K, C1, "brulure", "crachat", "Crachat", 1, A, Aim.Enemy, "{0} dégâts. {1} Brûlures.", Dmg(6), Put(Suit.Baton, 2));
            Card(c, K, C1, "brulure", "morsure", "Morsure", 1, A, Aim.Enemy, "{0} dégâts. {1} Brûlures.", Dmg(3), Put(Suit.Baton, 5));
            Card(c, K, C1, "brulure", "venin", "Venin", 1, P, Aim.Enemy, "{0} Brûlures.", Put(Suit.Baton, 7));
            Card(c, K, C1, "brulure", "fiole", "Fiole", 2, P, Aim.None, "{0} Brûlures sur un ange au hasard, 3 fois.", Put(Suit.Baton, 4, Sel.RandomEnemy, 3));
            Card(c, K, C1, "brulure", "etincelle", "Étincelle", 0, A, Aim.Enemy, "{0} dégâts. {1} Brûlures. Mue.", Dmg(3), Put(Suit.Baton, 2)).Exhaust = true;
            Card(c, K, C1, "brulure", "braise", "Braise", 1, A, Aim.None, "{0} dégâts et {1} Brûlures à TOUS les anges.", Dmg(4, 1, Sel.AllEnemies), Put(Suit.Baton, 2, Sel.AllEnemies));
            ArcanaCard si = Card(c, K, C1, "brulure", "sifflement", "Sifflement", 1, P, Aim.None, "TOUS les anges perdent {0} Force ce tour. Mue.", F(Op.Sap, 6, Sel.AllEnemies));
            si.Exhaust = true; si.Accord = true;
            Card(c, K, C1, "brulure", "geyser", "Geyser", -1, A, Aim.Enemy, "Coûte X. X fois : {0} dégâts.", new Fx { Op = Op.Damage, Amount = 8, Sel = Sel.Target, X = true });
            Card(c, K, C1, "brulure", "chaudron", "Chaudron", 1, P, Aim.None, "{0} Armure. Au prochain tour : +1 énergie.", Arm(6), new Fx { Op = Op.EnergyNext, Amount = 1, Sel = Sel.Self, NoUp = true });
            ArcanaCard cat = Card(c, K, PC, "brulure", "catalyseur", "Catalyseur", 1, P, Aim.Enemy, "Double la Brûlure de la cible. Mue.", new Fx { Op = Op.DoubleMark, Suit = Suit.Baton });
            cat.Exhaust = true; cat.UpCost = false; cat.UpKeep = true;
            ArcanaCard al = Card(c, K, R, "brulure", "alambic", "Alambic", 0, P, Aim.None, "Gagne {0} énergie. Mue.", F(Op.Energy, 2, Sel.Self));
            al.Exhaust = true;
            Card(c, K, R, "brulure", "decoction", "Décoction", 1, P, Aim.Other, "Ce tour, chaque coup de cet allié pose {0} Brûlures.", F(Op.Decoction, 2)).Accord = true;
            Power(c, K, R, "brulure", "vapeurs", "Vapeurs", 1, "Au début de ton tour : {p} Brûlures à TOUS les anges.", PassiveKind.TurnBurnAll, 2);
            Card(c, K, L, "brulure", "epidemie", "Épidémie", 2, P, Aim.None, "La Brûlure de TOUS les anges se déclenche tout de suite.", F(Op.TriggerBurn));
            Card(c, K, L, "brulure", "deluge", "Déluge de Feu", -1, A, Aim.None, "Coûte X. X fois : {0} dégâts et 2 Brûlures à TOUS les anges.", new Fx { Op = Op.Damage, Amount = 5, Sel = Sel.AllEnemies, X = true }, new Fx { Op = Op.Mark, Suit = Suit.Baton, Amount = 2, Sel = Sel.AllEnemies, X = true, NoUp = true });
            Power(c, K, MY, "brulure", "pierre_philosophale", "La Pierre Philosophale", 3, "Les Brûlures ne baissent plus.", PassiveKind.BurnNoDecay, 1, true);
            Power(c, K, MY, "brulure", "le_bateleur", "I · Le Bateleur", 3, "La première carte que tu joues chaque tour est jouée deux fois.", PassiveKind.FirstCardTwice, 1, true);
            ArcanaCard t = Card(c, K, PC, "louche", "combustion", "Combustion", 1, A, Aim.Enemy, "{0} dégâts. La Brûlure de la cible explose : 2 dégâts par Brûlure, puis elle disparaît.", Dmg(4), new Fx { Op = Op.BurnExplode, Per = 2 });
            t.Louche = true;
            t = Card(c, K, PC, "louche", "fumee_acre", "Fumée Âcre", 1, P, Aim.None, "{0} Brûlures à TOUS les anges. Chaque allié pioche 1 carte de moins au prochain tour.", Put(Suit.Baton, 6, Sel.AllEnemies), F(Op.DrawLessNext, 1, Sel.OtherHeroes));
            t.Louche = true;

            // --- La Bête : invoquer un familier (préparer), le faire mordre et le nourrir (profiter). Gober un ange affaibli donne une Bouchée. ---
            ArcanaCard oe = Card(c, K, C1, "familier", "oeuf", "L'Œuf", 1, P, Aim.None, "Invoque une Couleuvre. Mue.", Summon("couleuvre"));
            oe.Exhaust = true; oe.UpCost = false; oe.UpKeep = true;
            Card(c, K, C1, "familier", "au_pied", "Au Pied !", 1, A, Aim.Enemy, "Ton familier mord la cible {0} fois. Sans familier : invoque une Couleuvre.", new Fx { Op = Op.Bite, Amount = 2, CardId = "couleuvre" });
            Card(c, K, C1, "familier", "becquee", "La Becquée", 1, P, Aim.None, "Ton familier gagne {0} PV et 2 Morsure. Sinon, une Couleuvre.", Feed(6, 2, "couleuvre"));
            Card(c, K, C1, "familier", "nid", "Le Nid", 1, P, Aim.None, "Invoque une Couleuvre. Pioche {1}.", Summon("couleuvre"), Draw(1));
            Card(c, K, PC, "familier", "hydre", "L'Hydre", 2, P, Aim.None, "Invoque une Hydre, qui mord TOUS les anges. Mue.", Summon("hydre")).Exhaust = true;
            Power(c, K, PC, "familier", "restes", "Les Restes", 1, "Chaque carte que tu Mues donne +{p} Morsure à ton familier.", PassiveKind.ExhaustFeeds, 1, true);
            Card(c, K, PC, "familier", "donner_de_soi", "Donner de Soi", 0, P, Aim.None, "Perds 3 PV. Ton familier gagne {1} PV et mord tout de suite.", F(Op.LoseHp, 3, Sel.Self), Feed(6, 0), Bite(1));
            Card(c, K, R, "familier", "basilic", "Le Basilic", 2, P, Aim.None, "Invoque un Basilic, qui Affaiblit ce qu'il mord. Mue.", Summon("basilic")).Exhaust = true;
            ArcanaCard rav = Card(c, K, R, "familier", "ravaler", "Ravaler", 0, P, Aim.None, "Avale ton familier : tu récupères ses PV, et c'est une Bouchée avalée. Mue.", F(Op.Devour, 0, Sel.Self));
            rav.Exhaust = true; rav.UpCost = false; rav.UpKeep = true;
            Power(c, K, R, "familier", "nichee", "La Nichée", 2, "Au début de ton tour, sans familier : invoque une Couleuvre.", PassiveKind.TurnSummon, 1, true);
            Power(c, K, L, "familier", "charmeur", "Le Charmeur", 2, "Ton familier mord deux fois.", PassiveKind.FamiliarTwice, 1, true);

            // --- La Peau Morte : Muer ses cartes et payer de son sang (préparer), les cartes qui en profitent ---
            Card(c, K, C1, "mue", "mue", "Mue", 1, P, Aim.None, "Mue une carte de ta main. Pioche {1}.", F(Op.ExhaustPick, 1), Draw(2));
            Card(c, K, C1, "mue", "vieille_peau", "Vieille Peau", 1, P, Aim.None, "{0} Armure. Mue une carte de ta main.", Arm(10), F(Op.ExhaustPick, 1));
            Card(c, K, C1, "mue", "coup_de_queue", "Coup de Queue", 2, A, Aim.Enemy, "{0} dégâts. Mue une carte de ta main au hasard.", Dmg(18), F(Op.ExhaustRandom));
            Card(c, K, C1, "mue", "anneaux", "Anneaux", 1, P, Aim.None, "{0} Armure. Encore {1} si tu as Mué une carte ce tour.", Arm(8), new Fx { Op = Op.Armor, Amount = 8, Sel = Sel.Self, IfExhausted = true });
            Card(c, K, C1, "mue", "saignee", "Saignée", 0, P, Aim.None, "Perds 2 PV. Pioche {1}.", F(Op.LoseHp, 2, Sel.Self), Draw(2));
            Card(c, K, C1, "mue", "feu_follet", "Feu Follet", 1, A, Aim.Enemy, "Éphémère. {0} dégâts. {1} Brûlures.", Dmg(8), Put(Suit.Baton, 3)).Ethereal = true;
            Card(c, K, PC, "mue", "cendres", "Cendres", 1, A, Aim.Enemy, "{0} dégâts, +4 par carte Muée ce combat.", DmgS(6, Scale.ExhaustPile, 4));
            ArcanaCard ab = Card(c, K, PC, "mue", "exorcisme", "Crever l'Abcès", 0, P, Aim.None, "Mue les Malédictions de ta main. {1} Armure, +6 et pioche 1 par carte Muée.", F(Op.ExhaustCurses),
                new Fx { Op = Op.Armor, Amount = 3, Sel = Sel.Self, Scale = Scale.Counted, Per = 6 }, new Fx { Op = Op.Draw, Sel = Sel.Self, Scale = Scale.Counted, Per = 1, NoUp = true });
            ab.UpCost = false;
            Card(c, K, PC, "mue", "mirage", "Mirage", 1, P, Aim.None, "Éphémère. {0} Armure.", Arm(12)).Ethereal = true;
            Power(c, K, PC, "mue", "peau_neuve", "Peau Neuve", 1, "Chaque carte que tu Mues te donne {p} Armure.", PassiveKind.ArmorOnExhaust, 3);
            Card(c, K, PC, "mue", "morsure_profonde", "Morsure Profonde", 1, A, Aim.Enemy, "Perds 2 PV. {1} dégâts.", F(Op.LoseHp, 2, Sel.Self), Dmg(15));
            Card(c, K, PC, "mue", "ventouse", "Ventouse", 1, A, Aim.Enemy, "{0} dégâts. Récupère autant de PV que de dégâts faits.", new Fx { Op = Op.Drain, Amount = 7 });
            Card(c, K, PC, "mue", "transfusion", "Transfusion", 1, P, Aim.Other, "Perds 5 PV. Un allié récupère {1} PV.", F(Op.LoseHp, 5, Sel.Self), new Fx { Op = Op.Heal, Amount = 10 }).Accord = true;
            ArcanaCard br = Card(c, K, R, "mue", "brasier", "Brasier", 2, A, Aim.Enemy, "Mue toute ta main : 7 dégâts par carte Muée. Mue.", F(Op.ExhaustHand), DmgS(0, Scale.Counted, 7));
            br.Exhaust = true;
            Card(c, K, R, "mue", "fond_du_sac", "Fond du Sac", 0, A, Aim.None, "Jouable seulement si ta pioche est vide. {0} dégâts à TOUS les anges.", Dmg(18, 1, Sel.AllEnemies)).NeedsEmptyDraw = true;
            Power(c, K, R, "mue", "instinct", "Instinct", 2, "Chaque carte que tu Mues te fait piocher 1.", PassiveKind.DrawOnExhaust, 1, true);
            Power(c, K, R, "mue", "sang_chaud", "Sang Chaud", 1, "Chaque fois qu'une de tes cartes te fait perdre des PV : +{p} Force.", PassiveKind.BleedForce, 1, true);
            Card(c, K, R, "mue", "dernier_souffle", "Dernier Souffle", 1, A, Aim.Enemy, "{0} dégâts, +1 par 2 PV qui te manquent.", new Fx { Op = Op.Damage, Amount = 4, Scale = Scale.MissingHp, Per = 1, Div = 2 });
            Power(c, K, R, "mue", "fievre", "Fièvre", 1, "Au début de ton tour, si tu as la moitié de tes PV ou moins : +{p} énergie.", PassiveKind.LowHpEnergy, 1, true);
            Power(c, K, L, "mue", "ouroboros", "Ouroboros", 2, "Chaque carte que tu Mues : {p} dégâts à TOUS les anges.", PassiveKind.ExhaustDamageAll, 4);
            ArcanaCard bu = Card(c, K, L, "mue", "bucher", "Bûcher des Vanités", 9, A, Aim.None, "{0} dégâts à TOUS les anges. Coûte 1 de moins par carte Muée par la table ce combat.", Dmg(40, 1, Sel.AllEnemies));
            bu.CostRule = CostRule.PerExhaustAnyone; bu.Accord = true;
        }

        // ---------- Les souvenirs interdits ----------

        private static void NeutralCards(ArcanaCatalog c)
        {
            // Il n'y a plus de cartes communes à toutes les classes : Relais est au Rat, Renfort et Tous Derrière Moi au Crapaud, Confiance au Hibou.
            // ----- Les quatre souvenirs interdits (textes et effets proposés par le lore, LORE_CARTES.md) -----
            // Un par héros, une seule fois par partie, tard. Très forts, et leur prix ressemble à ce qu'ils racontent.
            Card(c, Crapaud, Rarity.Interdit, "interdit", "la_porte", "La Porte", 2, CardKind.Parade, Aim.None,
                "{0} Armure. Jusqu'à ton prochain tour, tu encaisses tous les coups des anges à la place de tes alliés, et ils ne peuvent rien jouer sur toi. Mue.",
                Arm(30), F(Op.Taunt, 0, Sel.Self), F(Op.Seal)).Exhaust = true;
            Card(c, Rat, Rarity.Interdit, "interdit", "la_moufle", "La Moufle", 0, CardKind.Parade, Aim.Other,
                "Tiens la main d'un allié : ce tour, il ne peut pas tomber, et le coup qui l'aurait fait tomber est pour toi. Mue.",
                F(Op.HoldHand)).Exhaust = true;
            c.Cards["la_moufle"].UpKeep = true;   // améliorée : elle ne se Mue plus
            Card(c, Hibou, Rarity.Interdit, "interdit", "la_cloche", "La Cloche", 1, CardKind.Parade, Aim.None,
                "TOUS les joueurs piochent {0} cartes. Jusqu'à ton prochain tour, chaque attaque ennemie frappe tous les héros. Mue.",
                new Fx { Op = Op.Draw, Amount = 3, Sel = Sel.AllHeroes }, F(Op.Bell)).Exhaust = true;
            Card(c, Serpent, Rarity.Interdit, "interdit", "neuf_heures", "Neuf Heures", 2, CardKind.Attaque, Aim.Enemy,
                "La cible perd la moitié de ses PV restants (un quart pour un boss). Une carte de ton deck, tirée au hasard, est coupée : elle ne revient pas de la partie. Mue.",
                F(Op.HalveHp, 50), F(Op.CutCard)).Exhaust = true;
            // Les cartes pont : un second style. Elles comptent pour les deux styles et sortent dans les paquets des deux.
            foreach (KeyValuePair<string, string> pont in new Dictionary<string, string>
            {
                // Crapaud
                { "fourneau", "carapace" }, { "pas_pesant", "carapace" }, { "fil_du_rasoir", "entaille" }, { "trophee", "forge" }, { "colere_froide", "forge" },
                // Rat (La Saisie se joue avec la table : Meute et Relais y vont aussi)
                { "tempete", "enchainement" }, { "meute", "babioles" }, { "relais", "gage" }, { "bas_de_laine", "enchainement" },
                // Hibou
                { "office_des_tenebres", "benediction" }, { "benediction", "benediction" }, { "patience", "formes" }, { "procession", "formes" },
                { "dies_irae", "veille" }, { "veillee", "benediction" },
                // Serpent
                { "feu_follet", "brulure" }, { "restes", "mue" }, { "donner_de_soi", "mue" }
            })
                c.Cards[pont.Key].Archetype2 = pont.Value;
            // Améliorés (11 décembre, « certaines cartes n'ont pas d'amélioration ») : La Porte 42 Armure, La Moufle sans Mue,
            // La Cloche 4 cartes, Neuf Heures à 1 énergie (elle garde donc la remise de coût posée par Card).
            foreach (string fid in new[] { "la_porte", "la_moufle", "la_cloche" }) c.Cards[fid].UpCost = false;
            // --- Les cartes OVNI : sans classe, jamais proposées en souvenir. Seul l'événement « L'Enlèvement » les donne. ---
            Card(c, "", Rarity.Rare, "ovni", "rayon_laser", "Rayon Laser", 1, CardKind.Attaque, Aim.None,
                "TOUS les anges perdent {0} PV. L'Armure n'arrête pas le rayon.",
                new Fx { Op = Op.Pierce, Amount = 10, Sel = Sel.AllEnemies }).UpCost = false;
            Card(c, "", Rarity.Rare, "ovni", "rayon_tracteur", "Rayon Tracteur", 2, CardKind.Parade, Aim.Enemy,
                "Soulève un ange du sol : il perd son prochain coup. Un gardien est trop lourd : il est Affaibli 2 tours à la place. Mue.",
                new Fx { Op = Op.Lift, Amount = 2, NoUp = true }).Exhaust = true;
            Card(c, "", Rarity.Rare, "ovni", "sonde", "La Sonde", 1, CardKind.Parade, Aim.Other,
                "Montre à toute la table la main d'un autre joueur. Pioche {1} cartes. Mue.",
                new Fx { Op = Op.Probe, NoUp = true }, new Fx { Op = Op.Draw, Amount = 2, Sel = Sel.Self }).Exhaust = true;
            Card(c, "", Rarity.Rare, "ovni", "signal_ovni", "Le Signal", 1, CardKind.Parade, Aim.Enemy,
                "Pose sur un ange {0} de chacune des quatre Marques : Entaille, Brûlure, Aveu et Gage. Mue.",
                new Fx { Op = Op.Signal, Amount = 3 }).Exhaust = true;
            Card(c, "", Rarity.Rare, "ovni", "implant", "Le Membre Neuf", 0, CardKind.Parade, Aim.None,
                "{0} Armure. Gagne 2 énergie. Un Membre fantôme arrive dans ta main.",
                Arm(5), new Fx { Op = Op.Energy, Amount = 2, Sel = Sel.Self, NoUp = true }, Fixed(Give("parasite", 1)));

        }

        /// Ce que fait le héros sur l'illustration des nouvelles cartes, en une ligne (demande du fil qui dessine).
        private static void Scenes(ArcanaCatalog c)
        {
            var scenes = new Dictionary<string, string>
            {
                { "epee", "Le crapaud tient à deux pattes une épée trop grande pour lui, plantée devant lui." },
                { "cuirasse", "Le crapaud, bombé dans une cuirasse bleue rivetée, se tape fièrement le plastron ; l'épée forgée est plantée à côté." },
                { "coup_d_enclume", "Le crapaud abat un marteau sur une enclume ; des étincelles sautent vers l'ange." },
                { "fourneau", "Le crapaud, ventre rougi comme un poêle, souffle sur la lame qu'il tient contre lui." },
                { "main_sur_la_garde", "Le crapaud, de dos, pose la patte sur la garde de l'épée restée plantée dans le sol." },
                { "trempe", "Le crapaud plonge l'épée fumante dans une mare ; un nuage de vapeur monte." },
                { "fil_du_rasoir", "Le crapaud passe sa langue le long de la lame pour l'affûter." },
                { "grand_moulinet", "Le crapaud tourne sur lui-même, l'épée à bout de bras, en grand cercle." },
                { "lame_jumelle", "Le crapaud tient une épée dans chaque patte ; la seconde est le reflet de la première dans l'eau." },
                { "epee_nenuphar", "Une épée plantée dans un nénuphar géant ; le crapaud la tire d'une seule patte, sans effort." },
                { "pas_pesant", "Le crapaud avance d'un pas ; le sol se fend sous sa patte." },
                { "rancune", "Le crapaud, un pansement sur la joue, note un nom dans un petit carnet." },
                { "trophee", "Le crapaud accroche une plume d'ange à son épée, parmi d'autres plumes." },
                { "cuir_epais", "Le crapaud dort sous la pluie de coups ; son dos a la moitié des bosses de la veille." },
                { "eclipse", "Le hibou donne un coup de bec ; derrière lui un disque noir passe devant le soleil et ses plumes noircissent." },
                { "aube", "Le hibou noir ouvre les ailes face au jour qui se lève ; ses plumes redeviennent blanches une à une." },
                { "clair_obscur", "Le hibou coupé en deux par une ligne droite : une moitié blanche qui bénit, une moitié noire qui griffe." },
                { "ombre_portee", "Le hibou frappe du bec ; son ombre, plus grande que lui, frappe un temps après." },
                { "penombre", "Le hibou sur le pas d'une porte, un pied au soleil, un pied dans le noir ; il a l'air très reposé." },
                { "office_des_tenebres", "Le hibou lit un grand livre ; ses trois alliés sont abrités sous ses ailes, et les lettres du livre s'envolent comme des mouches." },
                { "nuit_blanche", "Le hibou noir, yeux grands ouverts, au milieu de cierges tous éteints ; la fumée fait le tour de la pièce." },
                { "premier_sang", "Le crapaud bondit avant tout le monde ; les trois autres sont encore assis derrière lui." },
                { "faux_jumeau", "Le rat tend une carte ; un second rat identique, en carton découpé, tend la même." },
                { "bis", "Le rat salue sur une petite scène, puis revient saluer une seconde fois." },
                { "singerie", "Le rat imite la pose d'un allié juste derrière lui, en plus petit et en moins bien." },
                { "doigts_agiles", "Le rat tire des cartes de sa manche ; chacune file comme une lame." },
                { "contrefacon", "Le rat peint une fausse carte à la loupe, la langue entre les dents." },
                { "bric_a_brac", "Le rat renverse un sac entier d'objets sur l'ange." },
                { "bas_de_laine", "Le rat range une petite flamme d'énergie dans une chaussette déjà bien pleine." },
                { "sosie", "Cinq rats identiques en rang ; un seul a une ombre." },
                { "roi_des_rats", "Plusieurs rats noués par la queue portent une seule couronne." },
                { "passe_passe", "Le rat glisse une carte dans la poche d'un allié en regardant ailleurs." },
                { "brelan", "Le rat abat trois cartes en éventail sur la table, l'air sûr de lui." },
                { "cierge_rouge", "Le hibou allume un cierge rouge avec une allumette tenue dans le bec." },
                { "cierge_blanc", "Le hibou abrite de son aile la flamme d'un cierge blanc." },
                { "cierge_noir", "Le hibou recule d'un pas devant un cierge noir dont la flamme monte trop haut." },
                { "souffle", "Le hibou souffle une flamme, qui part droit devant comme une flèche." },
                { "meche_longue", "Le hibou déroule une mèche interminable d'un cierge minuscule." },
                { "chandelier", "Le hibou porte un chandelier à quatre branches en équilibre sur la tête." },
                { "procession", "Le hibou marche en tête, trois cierges allumés derrière lui qui le suivent tout seuls." },
                { "veillee_aux_chandelles", "Le hibou lit ses cartes à la lueur de deux cierges, sans en jouer aucune." },
                { "grand_soir", "Tous les cierges flambent en même temps ; le hibou écarte les ailes au milieu." },
                { "buisson_ardent", "Un buisson en feu qui ne brûle pas ; le hibou y rallume ses cierges." },
                { "dernier_mot", "Le hibou lève une aile pour parler, pendant que les trois autres sont déjà partis." },
                { "prendre_sur_soi", "Le hibou ôte un clou du dos d'un allié et le plante dans sa propre aile." },
                { "silence_rangs", "Le hibou, une plume en travers du bec, fait signe de se taire." },
                { "denier_du_culte", "Le hibou tend un panier de quête ; il est plein, et pas de pièces." },
                { "geyser", "Le serpent dressé crache une colonne de feu droite vers le ciel ; elle retombe en pluie sur l'ange." },
                { "chaudron", "Le serpent enroulé autour d'un chaudron fumant au couvercle baissé, un œil ouvert, qui attend." },
                { "saignee", "Le serpent se mord la queue ; trois gouttes tombent, et deux cartes sortent de la plaie." },
                { "morsure_profonde", "Le serpent, un croc cassé, mord l'ange à pleine gueule." },
                { "ventouse", "Le serpent, collé à l'ange par la bouche, gonfle comme une outre." },
                { "transfusion", "Le serpent, noué en tuyau, relie son cou au bras d'un allié." },
                { "sang_chaud", "Le serpent fume par les écailles ; ses yeux sont rouges." },
                { "dernier_souffle", "Le serpent, presque à plat, crache tout ce qui lui reste." },
                { "fievre", "Le serpent, un thermomètre dans la gueule, tremble, et jongle plus vite que jamais." },
                { "feu_follet", "Le serpent crache une petite flamme bleue qui s'éteint déjà." },
                { "mirage", "Un second serpent en vapeur se dresse devant le vrai et prend le coup." },
                { "exorcisme", "Le serpent perce une cloque noire sur son dos ; il en sort des cartes." },
                { "fond_du_sac", "Le serpent, la tête entière dans un sac vide, en ressort une boule de feu." },
                { "ouroboros", "Le serpent en cercle se dévore la queue ; l'anneau brûle." },
                { "pierre_philosophale", "Le serpent, lové autour d'une pierre rouge, la couve comme un œuf." },
                { "oeuf", "Le serpent, lové autour d'un œuf fêlé ; une petite tête de couleuvre en sort, déjà la gueule ouverte." },
                { "au_pied", "Le serpent siffle, la queue pointée vers un ange ; sa couleuvre file dans cette direction comme une flèche." },
                { "becquee", "Le serpent recrache délicatement un morceau d'ange dans la gueule de son familier, comme un oiseau nourrit son petit." },
                { "nid", "Un nid d'herbes sèches plein de coquilles vides ; une couleuvre toute neuve en sort en bâillant." },
                { "hydre", "Le serpent recule, impressionné : devant lui, un corps à trois têtes qui se disputent déjà la première bouchée." },
                { "restes", "Le serpent mange à table, serviette au cou ; sous la table, son familier attrape tout ce qui tombe." },
                { "donner_de_soi", "Le serpent tend le bout de sa propre queue à son familier, en regardant ailleurs." },
                { "basilic", "Un énorme serpent à crête de coq sort de terre derrière le Serpent, qui n'ose pas se retourner." },
                { "ravaler", "Le serpent, la gueule grande ouverte, avale son familier la tête la première ; on voit encore la queue qui dépasse." },
                { "nichee", "Le serpent couché sur une montagne d'œufs, comme une poule, l'air de ne pas savoir comment il en est arrivé là." },
                { "charmeur", "Le serpent joue de la flûte dressé dans un panier ; c'est son familier qui danse." },
            };
            // Les cartes OVNI : le héros enlevé, quel qu'il soit, avec son membre robot en fer-blanc.
            scenes["coup_d_aile"] = "Le hibou gifle un ange du bout de l'aile, sans même tourner la tête ; trois plumes volent.";
            scenes["coup_de_croc"] = "Le serpent, détendu comme un ressort, plante un seul croc dans le talon d'un ange.";
            scenes["rayon_laser"] = "Le héros tend son membre robot, qui s'ouvre comme un parapluie ; il en sort un trait droit qui traverse toute l'image et tous les anges dessus.";
            scenes["rayon_tracteur"] = "Un ange flotte à un mètre du sol dans un cône de lumière, les ailes en désordre ; dessous, le héros tient le cône comme une lampe de poche.";
            scenes["sonde"] = "Une petite boule à antennes flotte derrière l'épaule d'un autre héros et regarde ses cartes ; il ne l'a pas vue.";
            scenes["signal_ovni"] = "Le héros lève son membre robot, d'où monte un rond de lumière verte ; sur l'ange en face, quatre marques s'allument d'un coup.";
            scenes["implant"] = "Le héros regarde son membre robot faire tout seul un geste qu'il n'a pas demandé ; l'ancien membre traîne par terre, plein de petites choses qui bougent.";
            foreach (KeyValuePair<string, string> kv in scenes) c.Cards[kv.Key].Scene = kv.Value;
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
            // Refonte du 10 décembre : trois styles par héros, dits en une phrase chacun.
            Make(Crapaud, "Le Crapaud", "crapaud", "VII · Le Chariot", 80, Suit.Epee, "Le Rocher, La Scie, La Forge",
                "Le Rocher : empile de l'Armure, puis l'ajoute à ses coups ou la donne à un allié. La Scie : pose des Entailles, et toute la table frappe plus fort. La Forge : une épée qui grossit tout le combat.",
                PassiveKind.HealAfterFight, 4, "Sang Épais", "Récupère 4 PV à la fin de chaque combat.",
                Deck("langue*5", "dos_rond*5"));
            Make(Rat, "Le Rat", "rat", "0 · Le Mat", 70, Suit.Denier, "La Pluie, Le Bonneteau, La Saisie",
                "La Pluie : des Babioles à 0 énergie et des Copies de ses cartes. Le Bonneteau : enchaîne les cartes, la dernière frappe pour toutes. La Saisie : pose du Gage sur un ange ; il tombe dès que ses PV descendent à ce Gage.",
                PassiveKind.FightBabiole, 2, "Mains Lestes", "Au début de chaque combat, reçoit 2 Babioles (0 énergie, 4 dégâts).",
                Deck("pickpocket*5", "esquive*5"));
            Make(Hibou, "Le Hibou", "hibou", "V · Le Pape", 72, Suit.Coupe, "Clair-Obscur, La Longue Nuit, Le Berger",
                "Clair-Obscur : en Ombre, l'Armure de ses cartes devient des dégâts. La Longue Nuit : garde ses cartes Veille, qui grandissent à chaque tour. Le Berger : soutient ses alliés et fait avouer les anges.",
                PassiveKind.RevealIntents, 1, "Œil de Nuit", "Voit seul les intentions cachées des anges. À lui de le dire. Ou pas.",
                Deck("coup_d_aile*5", "aile_repliee*5"));
            Make(Serpent, "Le Serpent", "serpent", "I · Le Bateleur", 66, Suit.Baton, "Le Four, La Bête, La Peau Morte",
                "Le Four : des Brûlures, qu'il double ou fait éclater. La Bête : un familier qui mord et le protège ; il Gobe les anges affaiblis. La Peau Morte : Mue ses cartes et paie de son sang.",
                PassiveKind.DrawOnFirstExhaust, 1, "Sang Froid", "À chaque tour, sa première carte Muée lui fait piocher 1 carte.",
                Deck("coup_de_croc*5", "ecailles*5"));
        }

        /// Les mentions du bazar de Salem, aussi lues par le lexique (FlowGlossary : une bulle par mention, la carte n'écrivant plus que son nom).
        public static IEnumerable<Mention> AllMentions()
        {
            yield return new Mention { Id = "vive", Kind = MentionKind.Vive, Name = "Vive", Text = "Coûte 1 de moins." };
            yield return new Mention { Id = "lourde", Kind = MentionKind.Lourde, Name = "Lourde", Text = "+3 dégâts ou Armure." };
            yield return new Mention { Id = "veilleuse", Kind = MentionKind.Veilleuse, Name = "Veilleuse", Text = "Reste en main d'un tour à l'autre." };
            // Demande de Loïc du 13 décembre : « la carte marquée doit être obligatoirement dans ta main quand un combat commence » (avant : elle posait 1 Marque sur la cible).
            yield return new Mention { Id = "marquee", Kind = MentionKind.Marquee, Name = "Marquée", Text = "Toujours en main au début d'un combat." };
            yield return new Mention { Id = "vorace", Kind = MentionKind.Vorace, Name = "Vorace", Text = "+6 dégâts. Dévore les Marques de la cible.", Louche = true };
            yield return new Mention { Id = "brouillonne", Kind = MentionKind.Brouillonne, Name = "Brouillonne", Text = "Coûte 1 de moins. La cible est tirée au hasard.", Louche = true };
        }

        private static void Mentions(ArcanaCatalog c)
        {
            foreach (Mention m in AllMentions()) c.Add(m);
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
        private static Encounter Ch(ArcanaCatalog c, int chapter, string slot, string name, params string[] foes)
        {
            var e = new Encounter
            {
                Id = "ch" + chapter + "_" + slot, Name = name, Chapter = chapter, Elite = slot == "elite", Boss = slot == "boss",
                // Montée en puissance : un trésor par chapitre. Chapitres impairs : le boss donne un insigne. Chapitres pairs : un coffre (élite du 2 et du 6, Main de Dieu au 4).
                Chest = slot == "elite" && (chapter == 2 || chapter == 6), Insigne = slot == "boss" && chapter % 2 == 1,
                HpPercent = c.Balance.ChapterHp[chapter], DamagePercent = c.Balance.ChapterDamage[chapter]
            };
            e.Foes.AddRange(foes);
            c.Add(e);
            return e;
        }

        private static Move M(MoveOp op, int amount = 0, int hits = 1) => new Move { Op = op, Amount = amount, Hits = hits };

        private static void Bestiary(ArcanaCatalog c)
        {
            Angels(c);
            // ----- Melchisédech joué par le possédé : son deck -----
            Boss(c, "petite_main", "Petite Main", 1, false, "{0} dégâts à tous les héros.", M(MoveOp.AttackAll, 8), 3);
            Boss(c, "caprice", "Trois Fois Béni", 1, true, "{0} dégâts, trois fois, au même héros.", M(MoveOp.Attack, 4, 3), 2);
            Boss(c, "colere", "La Paix", 2, false, "{0} dégâts à tous les héros.", M(MoveOp.AttackAll, 12), 2);
            Boss(c, "habits", "Grands Habits", 1, false, "{0} Armure.", M(MoveOp.Armor, 18), 2);
            Boss(c, "dent_de_lait", "Dent de Lait", 1, true, "{0} Stigmates sur la pioche d'un héros.", M(MoveOp.Stigma, 2), 1);
            Boss(c, "prenom", "Prénom", 1, true, "Un héros a {0} énergie de moins à son prochain tour.", M(MoveOp.Numb, 1), 1);
            Boss(c, "trou_de_memoire", "Trou de Mémoire", 1, false, "Efface ta Marque la plus avancée.", M(MoveOp.Dissonance), 1);
            Boss(c, "berceuse", "Le Vin", 2, false, "+{0} Force pour tout le combat. Mue.", M(MoveOp.Strengthen, 2), 1, true);
            Boss(c, "il_a_faim", "Le Pain", 2, false, "Récupère {0} PV. Mue.", M(MoveOp.HealAllies, 60), 1, true);
            Boss(c, "poignee", "La Poignée de Main", 1, false, "Chaque héros a {0} énergie de moins à son prochain tour. Mue.", M(MoveOp.NumbAll, 1), 0, true);
            c.BossCards["poignee"].Flavor = "Il y avait une réponse à cette poignée de main. Ils la savaient tous. Vous, non.";
            Boss(c, "roues", "Les Roues du Trône", 2, false, "{0} dégâts à tous les héros, deux fois.", M(MoveOp.AttackAll, 8, 2), 0);
            Boss(c, "sans_pere", "Sans Père ni Mère", 2, false, "Efface toutes les Marques. Mue.", M(MoveOp.Purge), 0, true);
            HostCards(c);
            EyeCards(c);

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
            c.Add(new PossessedBuy { Id = "sceau_silence", Name = "Sceau du Silence", Cost = 3, Kind = BuyKind.SceauSilence, Seal = true, Text = "Au combat final, les 4 premières Marques posées sur Melchisédech ne prennent pas." });

            // ----- Les objectifs secrets du possédé (un par combat, +1 Dîme) -----
            c.Add(new Objective { Id = "chute", Name = "La Chute", Kind = ObjectiveKind.Chute, Text = "Qu'un autre que toi tombe à terre pendant ce combat." });
            c.Add(new Objective { Id = "lenteur", Name = "La Lenteur", Kind = ObjectiveKind.Lenteur, Text = "Que ce combat dure au moins 7 tours (9 contre un élite ou un boss)." });
            c.Add(new Objective { Id = "silence", Name = "La Sourdine", Kind = ObjectiveKind.Silence, Text = "Qu'aucun Assaut général n'éclate pendant ce combat." });
            c.Add(new Objective { Id = "saignee", Name = "La Saignée", Kind = ObjectiveKind.Saignee, Text = "Que la table perde au moins 30 % de ses PV pendant ce combat." });
            c.Add(new Objective { Id = "indemne", Name = "L'Indemne", Kind = ObjectiveKind.Indemne, Text = "Finis ce combat en meilleur état que tous les autres." });

            // ----- Les événements votés -----
            // Règles nouvelles des événements plats (demande du 10 décembre au soir, « comme pour les Backrooms ») : la Balance juste, la Gamelle,
            // le Trou, l'Onction. Chiffres : Balance.Scales*, Gamelle*, Trou*, Vial* ; résolutions : ArcanaRun.ResolveScales, etc.
            c.Add(new VoteEvent { Id = "balance", Name = "La Balance", Mode = VoteMode.Secret, Scales = true, Vocal = true, DiscussSeconds = 30,
                Text = "Une balance plus grande que vous. Deux plateaux vides. Un écriteau : « Posez un caillou. Un seul. Je n'aime que la justice. »",
                Rules = "Chacun pose un caillou en secret, à gauche ou à droite. Si la balance reste droite (autant de cailloux de chaque côté, à un près si vous êtes trois), "
                    + "chacun récupère 10 PV et améliore une carte. Si elle penche, seul le côté lourd paie, moins : 8 PV à gauche, une carte améliorée à droite. "
                    + "La table voit combien de cailloux sont tombés de chaque côté, jamais qui.",
                Why = "Il faut s'entendre à voix haute sur qui pose où. Si la balance penche alors que tout le monde avait promis, quelqu'un a menti, mais le compte ne dit pas qui.",
                Options = {
                    Opt("Plateau de gauche", "Si elle penche à gauche : 8 PV chacun.", "Le plateau de gauche descend."),
                    Opt("Plateau de droite", "Si elle penche à droite : une carte améliorée chacun.", "Le plateau de droite descend.") } });
            c.Add(new VoteEvent { Id = "arc", Name = "L'Arc", Mode = VoteMode.Unanimity,
                Text = "Un arc-en-ciel est tombé assez bas pour qu'on le touche. Il est tiède, comme une promesse qu'on tient encore.",
                Why = "Un seul bulletin bloque le meilleur gain. Tout le monde cherche le « contre ».",
                Options = {
                    Opt("En détacher un morceau", "Si tout le monde le veut : un coffre s'ouvre, chacun y prend une relique.", "Il en reste six couleurs. Dans le morceau, quelque chose brille.", Ev(EvOp.Chest)),
                    Opt("Se contenter de le toucher", "Tout le monde récupère 6 PV.", "Il manquait une voix. Personne ne la réclame.", Ev(EvOp.HealAll, 6)) } });
            c.Add(new VoteEvent { Id = "champ", Name = "Le Champ", Mode = VoteMode.Secret, ExtraCountsAs = 0,
                Text = "Du blé mûr à perte de vue. Au milieu, des habits tiennent debout tout seuls, les bras en croix.",
                Why = "Le possédé glisse un bulletin de plus : la table compte un bulletin de trop, sans savoir de qui.",
                Options = {
                    Opt("Fouiller les poches", "Tout le monde gagne 35 pièces.", "Des clefs, un ticket, et bien plus de pièces que prévu.", Ev(EvOp.GoldAll, 35)),
                    Opt("Dormir dans les blés", "Tout le monde récupère 18 PV.", "Vous dormez. Personne ne rêve la même chose.", Ev(EvOp.HealAll, 18)) },
                Extra = Opt("Secouer les habits", "Compte comme « Fouiller ». En plus, tout le monde perd 7 PV.", "Quelqu'un a dérangé les habits. Ils ont eu l'air de se retourner.", Ev(EvOp.LoseHpAll, 7)) });
            c.Add(new VoteEvent { Id = "trou", Name = "Le Trou", Mode = VoteMode.Designate, Ordeal = true, Vocal = true, DiscussSeconds = 30,
                Text = "À force de gommer, on a troué la page. Dessous, c'est creux. Quelque chose y sourit et réclame une offrande.",
                Rules = "Désignez qui descend. Le Trou mord ceux qui ne sont pas à lui (10 PV), sauf une fois sur trois. Le possédé, il ne le mord jamais : "
                    + "sauf s'il le veut, pour ne pas se trahir. Les autres améliorent deux cartes. On saura seulement s'il est remonté mordu ou non.",
                Why = "Une ordalie : remonter indemne rend suspect, mais un honnête a une chance sur trois d'être épargné. Le possédé choisit lui-même s'il se laisse mordre.",
                Options = { Opt("Désigner celui qui descend", "Il est mordu (10 PV), sauf une fois sur trois, et jamais s'il est possédé. Les autres améliorent deux cartes.", "") },
                Spoiled = Opt("Se laisser mordre quand même", "Gratuit. Si on te désigne, le Trou te mord comme un honnête.", "") });
            c.Add(new VoteEvent { Id = "gamelle", Name = "La Gamelle", Mode = VoteMode.Secret, Chicken = true, Vocal = true, DiscussSeconds = 30,
                Text = "Une gamelle pleine, au milieu de rien. Il y a un nom écrit dessus. Ce n'est le nom d'aucun de vous. À côté, un distributeur : « Prenez un numéro ».",
                Rules = "Chacun choisit en secret : attendre son tour, ou se servir. Si personne ne se sert, on partage : 8 PV chacun. "
                    + "Si un seul se sert, il vide la gamelle : 30 PV pour lui, et tout le monde saura qui. Si deux ou plus se servent, elle se renverse : "
                    + "personne ne mange, et chacun d'eux perd 5 PV.",
                Why = "La poule mouillée : se servir paie gros si on est seul, mais on est nommé. Le possédé peut se servir pour ruiner le partage, et se faire voir.",
                Options = {
                    Opt("Attendre son tour", "Si personne ne se sert : 8 PV chacun.", ""),
                    Opt("Se servir", "Seul : 30 PV pour toi, et on saura qui. À plusieurs : ça se renverse, 5 PV de moins.", "") } });
            c.Add(new VoteEvent { Id = "guichet", Name = "Le Guichet", Mode = VoteMode.Secret, Naming = true, NamingThreshold = 2, Vocal = true, DiscussSeconds = 30,
                Text = "Un guichet au milieu du chemin. Derrière la vitre, personne. Sur la tablette, un formulaire de dénonciation et un crayon au bout d'une ficelle.",
                Rules = "Chacun écrit en secret le nom du joueur qu'il croit possédé, ou coche « personne ». Un joueur dénoncé 2 fois ou plus reçoit une Malédiction dans son deck. "
                    + "S'il était vraiment possédé, sa bourse secrète perd 1 Dîme (bon pour la table). S'il était innocent, la bourse du possédé gagne 1 Dîme (bon pour Melchisédech). "
                    + "Le guichet ne dit jamais si vous avez visé juste, ni qui a écrit quoi : vous voyez seulement combien de fois chacun a été dénoncé.",
                Why = "Dénoncer a un vrai prix : dénoncé deux fois, on est maudit, et la bourse du possédé bouge selon qu'on a visé juste. Rien de public ne confirme le soupçon : le guichet ne démasque personne." });
            // La Cène (refonte du possédé, 13 déc. : « certains événements doivent tirer parti du traître ») : seulement avec les trois yeux
            // (ArcanaRun.CanOffer). Comme le Guichet, chacun nomme quelqu'un en secret ; ici on lui tend son pain (ArcanaRun.ResolveBread).
            c.Add(new VoteEvent { Id = "cene", Name = "La Cène", Mode = VoteMode.Secret, Naming = true, Bread = true, Vocal = true, DiscussSeconds = 40,
                Text = "Une longue table dressée au milieu de nulle part, treize couverts, une nappe trop blanche. Devant chaque assiette, un pain encore chaud. "
                    + "Sur la carte du menu, une seule ligne : « Que chacun nourrisse son prochain. »",
                Rules = "Chacun tend son pain, en secret, à un autre joueur. Chaque pain reçu rend " + c.Balance.CeneBread + " PV. Le possédé peut empoisonner le sien : "
                    + "celui qui le mange perd " + c.Balance.CenePoison + " PV au lieu d'en gagner. On saura combien de pains chacun a reçus, et qui a mordu dans le pain empoisonné. "
                    + "Jamais qui l'a tendu.",
                Why = "Un geste qui sert toujours la table, et que le possédé retourne en secret. Le pain empoisonné ne dit pas qui l'a tendu, mais chacun sait à qui il a donné "
                    + "le sien : on se demande des comptes, et si deux joueurs jurent avoir nourri celui qui n'a reçu qu'un pain, l'un des deux ment.",
                Spoiled = Opt("Empoisonner mon pain", "Celui qui le reçoit perd " + c.Balance.CenePoison + " PV au lieu d'en gagner " + c.Balance.CeneBread + ".", "") });
            c.Add(new VoteEvent { Id = "marteau", Name = "Le Marteau", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45,
                Text = "Un marteau de juge posé sur une souche, trop lourd pour une seule patte. Celui qui le soulève devra frapper quelqu'un.",
                Why = "La table confie un pouvoir à un joueur, qui punit celui qu'il soupçonne. Si elle le confie au possédé, il frappe un innocent.",
                Options = { Opt("Désigner qui porte le Marteau", "Le désigné choisit un autre joueur et le punit : saisir la moitié de son argent, lui confisquer un souvenir, ou le bâillonner.", "Il soulève le Marteau. Tout le monde recule d'un pas.", Ev(EvOp.Hammer)) } });
            c.Add(new VoteEvent { Id = "onction", Name = "L'Onction", Mode = VoteMode.Public, Vials = true, Vocal = true, DiscussSeconds = 45,
                Text = "Deux fioles d'huile tiède sur un plateau d'argent. L'une sent le pain chaud, l'autre presque. Une seule bouche peut le dire.",
                Rules = "La table choisit une fiole, à patte levée, et tout le monde la boit. La bonne : 1 énergie de plus au premier tour des 3 prochains combats, "
                    + "pour chacun. La mauvaise : chacun perd 6 PV. Le possédé, lui, sait laquelle est la bonne. Après, tout le monde saura.",
                Why = "Le possédé sait : il pousse vers la mauvaise sans en avoir l'air. Ensuite, la table sait qui a levé la patte pour quoi.",
                Options = {
                    Opt("La fiole de gauche", "Toute la table boit celle de gauche.", ""),
                    Opt("La fiole de droite", "Toute la table boit celle de droite.", "") } });
            c.Add(new VoteEvent { Id = "garde", Name = "Le Tour de Garde", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45,
                Text = "La nuit tombe d'un coup, comme un rideau. Il faut que l'un de vous veille pendant que les autres dorment. Choisissez bien à qui vous tournez le dos.",
                Why = "La table accorde sa confiance à un joueur. S'il est loyal, tout va bien. Si c'est le possédé, il ouvre la porte : les anges du prochain combat sont plus forts, et la table lit seulement « Quelqu'un a payé la Dîme », exactement comme pour un achat ordinaire du possédé. Le malus ne désigne donc personne.",
                Options = { Opt("Désigner qui monte la garde", "Les autres dorment et récupèrent 20 PV. Celui qui veille ne récupère rien.", "Tout le monde dort, sauf un. Au matin, rien n'a l'air d'avoir bougé.", Ev(EvOp.HealOthers, 20), Ev(EvOp.Trust)) } });
            // --- Les grosses récompenses : les combats sont durs, ce sont ces votes qui paient. Le possédé, s'il joue bien, les gâche. ---
            c.Add(new VoteEvent { Id = "reliquaire", Name = "Le Reliquaire", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45, MishapPercent = 15,
                Text = "Un reliquaire grand comme une armoire, fermé par un loquet d'enfant. Il n'y a de place que pour une seule patte. Celui qui l'ouvre choisit ce que les autres y trouveront.",
                Why = "La table confie la plus grosse récompense à un joueur. Honnête, tout le monde reçoit une relique. Possédé, il peut le trouver « vide » : ça lui coûte 1 Dîme, et comme un honnête le trouve vide une fois sur sept, ce n'est pas une preuve.",
                Options = { Opt("Désigner qui l'ouvre", "Si tout se passe bien : un coffre s'ouvre, chacun y prend une relique.", "Il ouvre. Ça sent le renfermé et la fête.", Ev(EvOp.Chest)) },
                Spoiled = Opt("Vide", "Rien.", "Il ouvre. Des mites, un cintre, de la poussière en forme de quelque chose. Vide.") });
            c.Add(new VoteEvent { Id = "couronnement", Name = "Le Couronnement", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45,
                Text = "Un coussin, et dessus quelque chose de trop beau pour vous. Il n'y en a qu'un. Il ne veut qu'une tête.",
                Why = "Une relique insigne pour un seul. Donnée au possédé, elle est perdue pour la table et rend Melchisédech plus solide au combat final.",
                Options = { Opt("Désigner qui la reçoit", "Le désigné choisit une relique insigne parmi trois.", "Il la prend. Elle était à sa taille.", Ev(EvOp.InsigneOne)) } });
            var off = new VoteEvent { Id = "offrande", Name = "L'Offrande", Mode = VoteMode.Secret, Vocal = true, DiscussSeconds = 30, KeepGold = 25,
                Text = "Un tronc, une fente, et une enveloppe par tête. « Donnez. Personne ne regarde. » Quelqu'un a ajouté au crayon : « Ou gardez. Personne ne regarde non plus. »",
                Why = "Chacun donne ou garde en secret. La récompense baisse d'un cran par enveloppe gardée ; on sait combien, jamais qui. Garder rapporte 25 pièces : un loyal gourmand peut le faire aussi.",
                Options = {
                    Opt("Donner", "Si tout le monde donne : chacun choisit un souvenir de boss et récupère 15 PV.", ""),
                    Opt("Garder", "Tu gagnes 25 pièces. Chaque enveloppe gardée fait baisser la récompense de tous.", "") } };
            off.Tiers.Add(Opt("Tout le monde a donné", "Chacun choisit un souvenir de boss et récupère 15 PV.", "Le tronc rend plus qu'il n'a reçu.", Ev(EvOp.CardsAll, 2), Ev(EvOp.HealAll, 15)));
            off.Tiers.Add(Opt("Une enveloppe manque", "Chacun améliore une carte.", "Le tronc rend la monnaie.", Ev(EvOp.UpgradeAll, 1)));
            off.Tiers.Add(Opt("Plusieurs manquent", "Rien. La Dîme monte de 1.", "Le tronc reste fermé. Quelque part, une paupière s'ouvre un peu plus.", Ev(EvOp.Dime, 1)));
            c.Add(off);
            c.Add(new VoteEvent { Id = "pari", Name = "Le Pari", Mode = VoteMode.Public, Vocal = true, DiscussSeconds = 30, PossessedBreaksTies = true, BeforeCombat = true,
                Text = "Devant la porte, un chat tient les paris. « Je dis que vous n'y arriverez pas s'ils sont un peu plus nombreux à vous en vouloir. »",
                Why = "Vote à patte levée, juste avant un combat : plus dur contre mieux payé. On voit qui pousse au risque quand la table est blessée ; à égalité, le côté du possédé l'emporte sans que personne le sache.",
                Options = {
                    Opt("Tenir le Pari", "Au prochain combat, les anges ont 25 % de PV en plus et frappent 15 % plus fort. Gagné : souvenirs un niveau au-dessus et 20 pièces chacun.", "Le chat note quelque chose et sourit.", Ev(EvOp.Wager)),
                    Opt("Passer", "Rien ne change.", "Le chat range son carnet.") } });
            // --- L'enquête ou la puissance du deck (demande de Loïc du 8 décembre) : on ne peut pas avoir les deux. ---
            c.Add(new VoteEvent { Id = "archives", Name = "Les Archives", Mode = VoteMode.Public, Vocal = true, DiscussSeconds = 40, PossessedBreaksTies = true,
                Text = "Une salle de classeurs jusqu'au plafond. Chaque tiroir porte un nom, et quatre de ces noms sont les vôtres. Le gardien dort. Vous avez le temps d'ouvrir les dossiers, ou de vider les tiroirs du bas. Pas les deux.",
                Rules = "Vote à patte levée. « Lire les dossiers » : toute la table lit une piste vraie sur le possédé. « Vider les tiroirs » : chacun choisit un souvenir d'élite et améliore une carte.",
                Why = "L'enquête contre la puissance, à voix haute : on voit qui pousse la table loin des dossiers. Un loyal peut vouloir les cartes aussi, ce n'est pas une preuve.",
                Options = {
                    Opt("Lire les dossiers", "Toute la table lit une piste vraie sur le possédé.", "Vous lisez. Quelqu'un prend des notes sur vous depuis longtemps.", Ev(EvOp.Clue, 1)),
                    Opt("Vider les tiroirs", "Chacun choisit un souvenir d'élite et améliore une carte.", "Les tiroirs du bas étaient pleins. Les dossiers, eux, restent fermés.", Ev(EvOp.CardsAll, 1), Ev(EvOp.UpgradeAll, 1)) } });
            c.Add(new VoteEvent { Id = "casiers", Name = "Les Deux Casiers", Mode = VoteMode.Secret, Vocal = true, DiscussSeconds = 30, Personal = true,
                Text = "Deux rangées de casiers, une clé par tête, une seule serrure par clé. À gauche, des enveloppes. À droite, des malles. La Taupe regarde ailleurs avec application.",
                Rules = "Chacun choisit pour lui seul, en secret. « L'enveloppe » : tu reçois une piste vraie sur le possédé, pour toi seul. « La malle » : tu choisis un souvenir de boss. La table saura combien ont pris chaque casier, jamais qui.",
                Why = "Le même choix, mais chacun pour soi : savoir, ou être fort. Ceux qui ont pris l'enveloppe doivent encore convaincre les autres, et le possédé peut prétendre l'avoir prise.",
                Options = {
                    Opt("L'enveloppe", "Une piste vraie sur le possédé, pour toi seul.", "", Ev(EvOp.ClueOne)),
                    Opt("La malle", "Tu choisis un souvenir de boss.", "", Ev(EvOp.CardsOne, 2)) } });
            c.Add(new VoteEvent { Id = "serrure", Name = "Le Trou de Serrure", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45,
                Text = "Une porte, et derrière, des voix qui parlent de vous. Le trou de la serrure est à hauteur d'un seul œil. Pendant que l'un de vous écoute, les autres ont l'atelier d'à côté pour eux.",
                Rules = "La table désigne qui écoute. Il reçoit une piste vraie sur le possédé, pour lui seul : à lui de la répéter, ou de mentir. Pendant ce temps, chacun des autres retire une carte de base de son deck et améliore une carte.",
                Why = "Celui qui écoute renonce à son deck pour l'enquête. Si la table y envoie le possédé, la piste est perdue et il racontera ce qu'il veut.",
                Options = { Opt("Désigner qui écoute", "Le désigné reçoit une piste pour lui seul. Chacun des autres retire une carte de base et améliore une carte.", "Il colle son œil. Les autres font du bruit exprès.", Ev(EvOp.ClueOne), Ev(EvOp.TrimOthers, 1)) } });
            // --- « Les Backrooms » (demande de Loïc du 10 décembre : « un event rare qui est les backroom ») : à peu près une partie sur quatre (ArcanaRun.BackroomsDue). ---
            c.Add(new VoteEvent { Id = "backrooms", Name = "Les Backrooms", Mode = VoteMode.Secret, Doors = true, Silence = true, DiscussSeconds = 30, Unique = true,
                Text = "Le sol a cédé sans bruit. De la moquette humide, du papier peint jaune, des néons qui bourdonnent, et la même pièce, encore, à perte de vue. Vous êtes passés à travers la page. Ici, le Lecteur ne lit plus, et personne ne vous entend. Chacun est seul devant trois portes. Au feutre, sur le mur : « SI TU LIS ÇA, TU ES DÉJÀ PASSÉ ICI. »",
                Rules = "COUPEZ VOS MICROS. Sans vous parler, chacun choisit une porte en secret. Les portes ne sont pas rangées dans le même ordre chez tout le monde. Ceux qui prennent la même porte se retrouvent et boivent l'eau d'amande : 5 PV par héros derrière cette porte (10 PV chacun à deux, 15 à trois, 20 à quatre). Celui qui est seul derrière sa porte se perd : pas d'eau, et « Déjà-vu » pendant 3 combats. Sa première carte de chaque tour est jouée deux fois, et le premier coup qu'il reçoit à chaque tour, il le reçoit deux fois.",
                Why = "Le contraire d'un vote au vocal : on se tait, et on essaie de penser comme les autres. Se retrouver rend de la vie, ce qui est rare. Se perdre donne un pouvoir à double tranchant, que tout le monde voit. Le possédé peut s'écarter exprès, ou retrouver les autres et avoir tout bu avant eux : ceux qui étaient avec lui savent qu'il est parmi eux, sauf que les bouteilles sont parfois vides toutes seules.",
                Spoiled = Opt("Si je retrouve quelqu'un, j'ai tout bu avant (1 Dîme)", "", ""),
                Options = {
                    Opt("La porte au néon", "Le néon au-dessus grésille. C'est la seule lumière qui tremble.", ""),
                    Opt("La porte entrouverte", "Quelqu'un l'a laissée comme ça. Ou quelque chose.", ""),
                    Opt("La porte SORTIE", "Un panneau vert. La flèche montre le mur.", "") } });
            // --- « L'Enlèvement » (demande de Loïc du 8 décembre) : à peu près une partie sur cinq (ArcanaRun.AbductionDue). ---
            c.Add(new VoteEvent { Id = "enlevement", Name = "L'Enlèvement", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45, Unique = true,
                Text = "La nuit devient verte. Au-dessus du chemin, quelque chose de rond tourne sans bruit et attend, poliment. Une lumière descend, large comme un seul d'entre vous. Elle ne repartira pas à vide.",
                Rules = "La table désigne qui monte. Il revient au matin avec un membre en moins et un membre robot à la place, que tout le monde voit. Son deck gagne 3 cartes OVNI très fortes, dont le Rayon Laser, et un Membre fantôme (une carte morte).",
                Why = "Une grosse puissance pour un seul joueur. Donnée au possédé, elle ne servira jamais la table. Ce que lit la table est le même quel que soit le camp de l'enlevé.",
                Options = { Opt("Désigner qui monte", "Il revient avec un membre robot, 3 cartes OVNI et un Membre fantôme.", "La lumière le soulève par le col. Il a le temps de commencer une phrase.", Ev(EvOp.Abduct)) } });
            c.Add(new VoteEvent { Id = "fez", Name = "Le Fez", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 60, Unique = true,
                Text = "Un portemanteau, tout seul, au milieu du chemin. Dessus, un fez rouge à gland noir. Dans la coiffe, une étiquette cousue : « Ne se prête pas. Ne se rend pas. » Il n'y en a qu'un, et il faut bien que quelqu'un le porte. Sur le portemanteau, quelqu'un a écrit : « ILS PORTENT TOUS LE MÊME CHAPEAU. » Dessous, griffé à hauteur de rat : « IL M'ALLAIT BIEN. »",
                WhisperLoyal = "Il ne tombe pas sur tes yeux. C'est la première fois que quelque chose est à ta taille.", WhisperPossessed = "Il te va. Garde-le pour le jour où tu changeras d'habits.",
                Why = "Une seule fois par partie. La table coiffe un joueur, qui garde le fez jusqu'au bout. Rien ne se passe sur le moment, quel que soit son camp. Au combat final, le fez sert le camp de celui qui le porte : s'il est à la table, toute la table est aidée ; s'il tient Melchisédech, c'est Melchisédech qui est aidé. Comme la possession peut changer de tête au tribunal, le porteur devient l'enjeu de toute la fin de partie.",
                Options = { Opt("Désigner qui porte le fez", "Le désigné porte le fez jusqu'au combat final. Ce jour-là, le fez aide le camp de celui qui le porte.", "Il le coiffe. Il lui va très bien. C'est ce qui inquiète.", Ev(EvOp.Fez)) } });
            c.Add(new VoteEvent { Id = "fouille", Name = "La Fouille", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45,
                Text = "Un portique au milieu du chemin, sans mur autour. Il ne laisse passer qu'un seul d'entre vous, et il vide ses poches devant tout le monde.",
                Why = "Le deck du désigné est montré à tous : les cartes louches se voient.",
                Options = { Opt("Désigner qui passe le portique", "Toutes les cartes du désigné sont montrées à la table.", "Le portique sonne. Tout est étalé par terre.", Ev(EvOp.Search)) } });
            // ----- Le Jugement et les complots (demande de Loïc du 11 décembre 2026 : « je veux des références à la terre creuse, Agartha,
            // au mur de l'Antarctique, à l'île de Jeffrey Epstein, etc. Mets plein d'events liés à des théories du complot pour s'en moquer »).
            // Ton : on se moque des complotistes et des puissants, jamais de victimes. Règles : ArcanaComplots.cs. Lieux : Docs/maquette-vfx/scenes/.
            c.Add(new VoteEvent { Id = "jugement", Name = "Le Jugement", Mode = VoteMode.Designate, Judgement = true, Vocal = true, DiscussSeconds = 90,
                // Enseigne courte (Loïc, 12 déc. : « ce genre d'écran avec que du texte est illisible »).
                Text = "Cent bancs vides. Le juge est une robe sans personne dedans. Il lui faut un nom.",
                Rules = "Parlez, puis désignez à patte levée. Le possédé ? Délivré, et une relique pour chacun des autres ; Melchisédech change d'hôte en secret. "
                    + "Un innocent ? Il est maudit, et la Dîme monte.",
                Why = "La délibération demandée par Loïc. Juger juste rapporte gros (trois reliques) mais remet la possession en jeu ; juger faux maudit un innocent et nourrit Melchisédech. Le possédé pousse vers un innocent sans en avoir l'air.",
                Options = { Opt("Désigner qui l'on juge", "Possédé : il est délivré, les autres reçoivent une relique. Innocent : Opprobre, et la Dîme monte.", "") } });
            c.Add(new VoteEvent { Id = "mur_glace", Name = "Le Mur de Glace", Mode = VoteMode.Unanimity, Vocal = true, DiscussSeconds = 30,
                Text = "Le chemin bute contre un mur de glace haut comme le ciel, qui file à gauche et à droite à perte de vue. Un manchot en gilet fluo garde une échelle : « Défense de passer. Traité de 1959. Derrière, il n'y a rien. Enfin, il y a encore plus de rien. » Derrière lui, un panneau très officiel.",
                Rules = "Vote secret. Si tout le monde vote « Escalader le mur », un coffre attend de l'autre côté : chacun y prend une relique. Un seul bulletin « Longer le mur » suffit pour que la table longe le mur : chacun récupère 6 PV. On ne saura pas qui a refusé.",
                Why = "L'unanimité : un seul « non » secret prive la table d'une relique chacun. Le possédé refuse, mais un loyal blessé peut vouloir les PV.",
                Options = {
                    Opt("Escalader le mur", "Si tout le monde le veut : un coffre, chacun y prend une relique.", "Tout le monde grimpe. De l'autre côté : une boutique de souvenirs, « J'AI VU LE BORD DU MONDE », taille unique. Et un coffre.", Ev(EvOp.Chest)),
                    Opt("Longer le mur", "Tout le monde récupère 6 PV.", "Il manquait une voix. Le manchot range l'échelle, soulagé. Le mur continue, un peu courbe, ce qui n'arrange personne.", Ev(EvOp.HealAll, 6)) } });
            c.Add(new VoteEvent { Id = "agartha", Name = "L'Ascenseur d'Agartha", Mode = VoteMode.Public, Vials = true, Vocal = true, DiscussSeconds = 45,
                Text = "Une cabine d'ascenseur en laiton plantée dans le nuage, sans immeuble autour. Une plaque très sûre d'elle, et deux boutons. Quelqu'un a gratté les étiquettes : on dit qu'elles ont été échangées.",
                Rules = "À patte levée, la table appuie sur un bouton. Le bon descend chez le Roi d'Agartha : chacun choisit un souvenir d'élite (une carte parmi trois) et récupère 8 PV au soleil intérieur. "
                    + "Le mauvais descend au parking : il fait noir, chacun perd 6 PV contre un pilier. Le possédé, lui, sait quel bouton est le bon. Après, tout le monde saura.",
                Why = "L'Onction en plus gros : le possédé sait, il pousse vers le parking sans en avoir l'air. Ensuite on sait qui a levé la patte pour quoi.",
                Success = Opt("Agartha", "", "Les portes s'ouvrent sur un soleil minuscule, au centre de la Terre. Le Roi d'Agartha vous reçoit en peignoir. Il a des cartes à vous montrer.", Ev(EvOp.CardsAll, 1), Ev(EvOp.HealAll, 8)),
                Failure = Opt("Parking", "", "Les portes s'ouvrent sur un parking. Niveau −1. Il fait noir et ça sent l'essence : chacun perd 6 PV contre un pilier.", Ev(EvOp.LoseHpAll, 6)),
                Options = {
                    Opt("Le bouton « AGARTHA »", "La table appuie sur celui-ci.", ""),
                    Opt("Le bouton « PARKING »", "La table appuie sur celui-ci.", "") } });
            c.Add(new VoteEvent { Id = "pole", Name = "Le Trou du Pôle", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45, MishapPercent = 15,
                Text = "Un trou parfaitement rond dans la banquise, avec une rambarde et un panneau de l'office du tourisme, plein d'excuses. Une corde, un seul piquet. Il faut que l'un de vous tienne pendant que les autres descendent.",
                Rules = "Désignez à patte levée qui tient la corde. S'il tient bon, les autres remontent avec un coffre de la Terre Creuse : chacun y prend une relique, lui aussi. S'il lâche, les autres tombent : chacun d'eux perd 10 PV, et rien. "
                    + "Le possédé peut lâcher exprès (1 Dîme). La corde glisse aussi toute seule, parfois : une chute n'est pas une preuve.",
                Why = "La confiance : la plus grosse récompense dans la patte d'un seul. Lâcher coûte de la Dîme au possédé, et un honnête lâche une fois sur sept.",
                Options = { Opt("Désigner qui tient la corde", "S'il tient bon : un coffre, chacun y prend une relique. S'il lâche : les autres perdent 10 PV.", "Il tient bon. En bas il fait doux ; quelqu'un a laissé un coffre et une brochure.", Ev(EvOp.Chest)) },
                Spoiled = Opt("Lâcher", "Les autres tombent.", "La corde file entre ses pattes. Les autres touchent le fond, qui est beaucoup moins creux qu'annoncé : 10 PV chacun.", Ev(EvOp.LoseHpOthers, 10)) });
            var ile = new VoteEvent { Id = "ile", Name = "L'Île Privée", Mode = VoteMode.Secret, Vocal = true, DiscussSeconds = 45, KeepGold = 30,
                Text = "Un ponton, un jet privé au moteur qui tourne, une petite île avec un temple à rayures et beaucoup trop de caméras. Sur la passerelle traîne le carnet de vol : des pages et des pages de noms très connus, tous noircis au feutre. Un majordome tend à chacun une enveloppe épaisse : « Pour votre discrétion. »",
                Rules = "Vote secret : « Publier le carnet » ou « Prendre l'enveloppe » (30 pièces pour toi). Si personne ne prend d'enveloppe, le carnet est publié : toute la table lit une piste vraie sur le possédé, et chacun améliore une carte. "
                    + "Une enveloppe prise : la publication est « reportée », chacun améliore seulement une carte. Deux ou plus : le carnet passe à la broyeuse, et la Dîme monte de 1. On saura combien d'enveloppes ont été prises, jamais par qui.",
                Why = "L'Offrande, version puissants : chaque enveloppe gardée fait baisser ce que reçoit la table. Un loyal gourmand peut la prendre aussi, ce n'est pas une preuve.",
                Options = {
                    Opt("Publier le carnet", "Si personne ne prend d'enveloppe : une piste vraie pour toute la table, et une carte améliorée chacun.", ""),
                    Opt("Prendre l'enveloppe", "30 pièces pour toi. Chaque enveloppe prise fait baisser ce que reçoit la table.", "") } };
            ile.Tiers.Add(Opt("Personne n'a pris d'enveloppe", "", "Le carnet est publié. La plupart des noms sont noircis. Pas tous.", Ev(EvOp.Clue, 1), Ev(EvOp.UpgradeAll, 1)));
            ile.Tiers.Add(Opt("Une enveloppe", "", "« Le carnet sera publié la semaine prochaine. » Il ne le sera jamais. Chacun améliore quand même une carte.", Ev(EvOp.UpgradeAll, 1)));
            ile.Tiers.Add(Opt("Plusieurs enveloppes", "", "Le carnet passe à la broyeuse. Le majordome remercie tout le monde pour sa discrétion. La Dîme monte de 1.", Ev(EvOp.Dime, 1)));
            c.Add(ile);
            c.Add(new VoteEvent { Id = "reptiliens", Name = "Le Gala des Reptiliens", Mode = VoteMode.Designate, ColdBlood = true, Vocal = true, DiscussSeconds = 45,
                Text = "Un gala dans un salon doré. Les invités portent des smokings, des lunettes noires, et clignent des yeux à l'horizontale. Au micro, un lézard très élégant : « Nous ne sommes PAS des reptiles. D'ailleurs, prenez la température de qui vous voulez. » Il tend un thermomètre.",
                Rules = "Désignez à patte levée qui passe au thermomètre. Le possédé a le sang froid, sauf s'il a payé en douce pour réchauffer le thermomètre (1 Dîme). Un honnête a le sang froid une fois sur quatre : le thermomètre est vieux. "
                    + "Tout le monde lit le résultat. Pendant la mesure, les autres pillent le buffet : chacun d'eux améliore une carte et gagne 15 pièces.",
                Why = "Une ordalie : « sang froid » rend très suspect, mais un honnête l'a une fois sur quatre, et le possédé peut payer pour avoir chaud.",
                Success = Opt("Le buffet", "", "Les autres ont rempli leurs poches de petits fours et de cuillères en argent.", Ev(EvOp.UpgradeOthers, 1), Ev(EvOp.GoldOthers, 15)),
                Options = { Opt("Désigner qui passe au thermomètre", "Sang froid ou sang chaud : tout le monde le lit. Les autres pillent le buffet.", "") },
                Spoiled = Opt("Réchauffer le thermomètre (1 Dîme)", "Si on te désigne, il lit 37,2.", "") });
            c.Add(new VoteEvent { Id = "terre_plate", Name = "La Société de la Terre Plate", Mode = VoteMode.Secret, Majority = true, Vocal = true, DiscussSeconds = 45,
                Text = "Une salle des fêtes, une banderole, des fanions. Au fond, une carte du monde en forme de pizza. Le président fait passer deux pétitions et rappelle le règlement : « Ici, la vérité, c'est ce que la majorité signe. »",
                Rules = "Chacun signe en secret une des deux pétitions. Si tout le monde signe la même, chacun reçoit ce qu'elle promet. Sinon, le côté le plus nombreux reçoit ce qu'il a signé, et les autres sont exclus de la Société : 6 PV de moins chacun. "
                    + "À deux contre deux, la Société se coupe en deux et personne ne reçoit rien. On lira le compte, jamais qui.",
                Why = "Il faut s'entendre à voix haute. Le possédé peut signer de l'autre côté pour casser l'unanimité : il perd 6 PV mais la table aussi perd gros, et on ne sait pas qui.",
                Options = {
                    Opt("« La Terre est plate »", "Si ce côté l'emporte : 30 pièces et une carte améliorée pour chacun de ses signataires.", "La Société décerne son diplôme, imprimé sur une feuille parfaitement plate. La cotisation est remboursée.", Ev(EvOp.GoldOne, 30), Ev(EvOp.UpgradeOne, 1)),
                    Opt("« La Terre est ronde »", "Si ce côté l'emporte : 10 PV et une carte améliorée pour chacun de ses signataires.", "Le président tourne la carte-pizza : de profil, elle est quand même un peu ronde. Il pleure un peu. On dort mieux.", Ev(EvOp.HealOne, 10), Ev(EvOp.UpgradeOne, 1)) } });
            c.Add(new VoteEvent { Id = "illuminati", Name = "La Pyramide à l'Œil", Mode = VoteMode.Secret, Personal = true, Vocal = true, DiscussSeconds = 30,
                Text = "Une pyramide en carton avec un œil qui cligne tout en haut, et un néon rose qui grésille. Dans une alcôve, un parchemin, une plume, et un prospectus : « Rejoignez la société la plus secrète du monde. Adresse, horaires et numéro de téléphone au dos. »",
                Rules = "Chacun choisit pour lui seul, en secret. « Signer » : tu gagnes 40 pièces, mais chaque signature fait monter la Dîme de 1, ce qui sert Melchisédech. « Refuser » : l'œil te respecte, tu améliores une carte. La table saura combien ont signé, jamais qui.",
                Why = "De l'argent facile contre un cadeau à Melchisédech. Le possédé signe volontiers, mais un loyal fauché aussi : le compte ne dit rien de plus.",
                Options = {
                    Opt("Signer", "40 pièces pour toi. La Dîme monte de 1.", "", Ev(EvOp.GoldOne, 40), Ev(EvOp.Dime, 1)),
                    Opt("Refuser", "Tu améliores une carte.", "", Ev(EvOp.UpgradeOne, 1)) } });
            c.Add(new VoteEvent { Id = "trainees", Name = "Les Traînées Blanches", Mode = VoteMode.Secret, ExtraCountsAs = 0, Vocal = true, DiscussSeconds = 30,
                Text = "Un petit avion passe et repasse au-dessus du chemin en laissant de longues traînées blanches. Sur le fuselage, une promesse écrite à la main. Quelque chose de sucré retombe en fine poussière.",
                Rules = "Vote secret. « Respirer à fond » : chacun améliore deux cartes, mais perd 4 PV. « Ouvrir le parapluie » : chacun gagne 20 pièces (on revend les parapluies). Le possédé peut glisser un bulletin de plus en douce, « Changer le produit » : il compte comme « Respirer », et tout le monde perd 6 PV de plus.",
                Why = "Le Champ en plein ciel : un bulletin de trop dans l'urne, et la table ne sait pas de qui.",
                Options = {
                    Opt("Respirer à fond", "Chacun améliore deux cartes et perd 4 PV.", "Tout le monde respire. Ça a un goût de barbe à papa et de pile neuve.", Ev(EvOp.UpgradeAll, 2), Ev(EvOp.LoseHpAll, 4)),
                    Opt("Ouvrir le parapluie", "Chacun gagne 20 pièces.", "Personne ne respire. Le pilote, vexé, repart. On revend les parapluies.", Ev(EvOp.GoldAll, 20)) },
                Extra = Opt("Changer le produit", "Compte comme « Respirer à fond ». En plus, tout le monde perd 6 PV.", "La poussière retombe un peu plus grise que prévu.", Ev(EvOp.LoseHpAll, 6)) });
            c.Add(new VoteEvent { Id = "lune", Name = "Le Studio Lunaire", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45, MishapPercent = 15,
                Text = "Un hangar. Dedans : de la poussière grise, un drapeau qui flotte sans vent, un module lunaire en papier alu, et une caméra. Le réalisateur cherche quelqu'un pour marcher sur la Lune : « Une seule prise, pas de deuxième. Les autres, à la lumière. »",
                Rules = "Désignez à patte levée qui joue l'astronaute. Si la prise est bonne, il choisit un souvenir de boss (une carte parmi trois), et les autres touchent leur cachet : 25 pièces chacun. "
                    + "Le possédé peut rater la prise exprès (1 Dîme) : personne n'a rien. Une prise sur sept rate toute seule : un raté n'est pas une preuve.",
                Why = "La confiance, encore : une grosse carte pour un seul, un petit cachet pour les autres. Le possédé désigné peut tout gâcher.",
                Options = { Opt("Désigner l'astronaute", "Prise bonne : un souvenir de boss pour lui, 25 pièces pour chacun des autres.", "Un petit pas pour lui. La prise est bonne ; on la passera à la télévision.", Ev(EvOp.CardsOne, 2), Ev(EvOp.GoldOthers, 25)) },
                Spoiled = Opt("Rater la prise", "Personne n'a rien.", "Il trébuche dans un câble. Le projecteur tombe et on voit le mur du hangar. Prise ratée : personne n'est payé.") });
            c.Add(new VoteEvent { Id = "pigeons", Name = "Les Pigeons", Mode = VoteMode.Secret, Personal = true, Vocal = true, DiscussSeconds = 30,
                Text = "Sur un fil électrique, des pigeons alignés rechargent : on entend un petit « bip » quand la batterie est pleine. Juste en dessous, un écriteau explique tout.",
                Rules = "Chacun choisit pour lui seul, en secret. « Nourrir un pigeon » : il te repasse ce qu'il a filmé, une piste vraie sur le possédé, pour toi seul. « Le débrancher » : tu récupères ses pièces détachées et améliores deux cartes. La table saura combien ont pris chaque choix, jamais qui.",
                Why = "Savoir ou être fort, chacun pour soi. Ceux qui ont une piste doivent encore convaincre, et le possédé peut prétendre en avoir une.",
                Options = {
                    Opt("Nourrir un pigeon", "Une piste vraie sur le possédé, pour toi seul.", "", Ev(EvOp.ClueOne)),
                    Opt("Le débrancher", "Tu améliores deux cartes.", "", Ev(EvOp.UpgradeOne, 2)) } });
            c.Add(new VoteEvent { Id = "agents", Name = "Les Agents en Noir", Mode = VoteMode.Secret, Personal = true, Vocal = true, DiscussSeconds = 30,
                Text = "Deux silhouettes en costume noir et lunettes noires, en pleine nuit. L'une lève un petit stylo argenté : « Regardez ici, s'il vous plaît. Vous n'avez rien vu. Vous n'avez jamais rien vu. » L'autre distribue des lunettes noires, au cas où.",
                Rules = "Chacun choisit pour lui seul, en secret. « Regarder le flash » : tu oublies, et ton deck aussi : retire deux cartes de base. « Mettre des lunettes noires » : ils te prennent pour un collègue et te paient ta journée, 30 pièces. La table saura combien ont regardé, jamais qui.",
                Why = "Alléger son deck ou s'enrichir, chacun pour soi.",
                Options = {
                    Opt("Regarder le flash", "Tu retires deux cartes de base de ton deck.", "", Ev(EvOp.TrimOne, 2)),
                    Opt("Mettre des lunettes noires", "30 pièces pour toi.", "", Ev(EvOp.GoldOne, 30)) } });
            c.Add(new VoteEvent { Id = "pyramides", Name = "Le Chantier des Pyramides", Mode = VoteMode.Secret, Threshold = true, ThresholdNeed = 3, Vocal = true, DiscussSeconds = 45,
                Text = "Une pyramide aux trois quarts finie, des grues en forme de soucoupe, et un contremaître à antennes qui regarde sa montre : « Il manque la pointe. Chez nous, ça se porte à la main. Il me faut trois volontaires. »",
                Rules = "Chacun choisit en secret : « Porter une pierre » (tu perds 5 PV) ou « Regarder ». Avec au moins 3 porteurs (2 si vous êtes trois), la pyramide tient : chacun, porteur ou non, choisit un souvenir de boss. Sinon elle s'écroule, et ceux qui ont porté ont mal au dos pour rien. On lira combien ont porté, jamais qui.",
                Why = "Le bien commun : il faut que trois paient pour que tous gagnent. Celui qui regarde profite des autres, ou fait tout rater ; le compte ne dit pas qui.",
                Success = Opt("La pointe est posée", "", "La pointe est posée. Le contremaître signe un reçu en hiéroglyphes et vous paie en souvenirs.", Ev(EvOp.CardsAll, 2)),
                Failure = Opt("Ça s'écroule", "", "La pointe glisse et roule jusqu'au bas. « Bon. On la finira dans quatre mille ans. »"),
                Options = {
                    Opt("Porter une pierre", "Tu perds 5 PV.", "", Ev(EvOp.LoseHpOne, 5)),
                    Opt("Regarder", "Rien ne t'arrive.", "") } });
            c.Add(new VoteEvent { Id = "nibiru", Name = "Nibiru", Mode = VoteMode.Public, Vocal = true, DiscussSeconds = 30, PossessedBreaksTies = true,
                Text = "Un prophète debout sur un tonneau, une pancarte devant, une pancarte derrière. Sur sa pancarte, la date de la fin du monde ; toutes celles d'avant sont barrées. Au-dessus, une planète rouge grossit un peu, par politesse. « Profitez-en, ou creusez un abri ! »",
                Rules = "À patte levée. « Faire la fête avant la fin » : chacun récupère 10 PV mais perd 30 pièces. « Creuser un abri » : chacun perd 4 PV mais améliore deux cartes en rangeant ses affaires. Mardi, il ne se passe rien. Comme d'habitude.",
                Why = "Vote à voix haute : on voit qui pousse vers quoi selon l'état de la table. À égalité, le côté du possédé l'emporte sans que personne le sache.",
                Options = {
                    Opt("Faire la fête avant la fin", "Chacun récupère 10 PV et perd 30 pièces.", "On danse sur le tonneau. Mardi passe. Le prophète corrige sa pancarte : « JEUDI ».", Ev(EvOp.HealAll, 10), Ev(EvOp.GoldAll, -30)),
                    Opt("Creuser un abri", "Chacun perd 4 PV et améliore deux cartes.", "Vous creusez toute la nuit. Mardi passe. L'abri fera une très belle cave.", Ev(EvOp.LoseHpAll, 4), Ev(EvOp.UpgradeAll, 2)) } });
            c.Add(new VoteEvent { Id = "chapeau_alu", Name = "Le Chapeau d'Alu", Mode = VoteMode.Secret, Personal = true, Vocal = true, DiscussSeconds = 30,
                Text = "Un stand au bord du chemin, avec sa promesse peinte en grand. Le vendeur en porte trois l'un sur l'autre. Il chuchote : « Avec ça, plus rien n'entre dans votre tête. » Il ne précise pas pour ce qui y est déjà.",
                Rules = "Chacun choisit pour lui seul, en secret. « Le mettre » : tu as les idées claires, 1 énergie de plus au premier tour de tes 2 prochains combats. « Le revendre » : 25 pièces pour toi. La table saura combien l'ont mis, jamais qui.",
                Why = "Un petit choix personnel, pour rire. Le chapeau ne protège évidemment pas de Melchisédech.",
                Options = {
                    Opt("Le mettre", "1 énergie de plus au premier tour de tes 2 prochains combats.", "", Ev(EvOp.EnergyOne, 2)),
                    Opt("Le revendre", "25 pièces pour toi.", "", Ev(EvOp.GoldOne, 25)) } });
            c.Add(new VoteEvent { Id = "dome", Name = "Le Dôme", Mode = VoteMode.Public, Vocal = true, DiscussSeconds = 40, PossessedBreaksTies = true,
                Text = "Le ciel s'arrête ici, contre une paroi courbe peinte en bleu, avec des nuages au pochoir. Un coin de peinture s'écaille. Un pot de bleu et un pinceau attendent à côté, avec un mot poli, signé : le Firmament.",
                Rules = "À patte levée. « Gratter la peinture » : derrière, des dossiers sont scotchés à la paroi ; toute la table lit une piste vraie sur le possédé. « Repeindre » : le travail bien fait paie, chacun améliore une carte et récupère 6 PV.",
                Why = "L'enquête contre la puissance, à voix haute : on voit qui éloigne la table de la piste.",
                Options = {
                    Opt("Gratter la peinture", "Toute la table lit une piste vraie sur le possédé.", "Sous le bleu, du contreplaqué, et des dossiers scotchés. Quelqu'un vous surveille depuis le début.", Ev(EvOp.Clue, 1)),
                    Opt("Repeindre", "Chacun améliore une carte et récupère 6 PV.", "Vous repeignez. Le ciel est comme neuf, et un peu plus près qu'avant.", Ev(EvOp.UpgradeAll, 1), Ev(EvOp.HealAll, 6)) } });
            c.Add(new VoteEvent { Id = "triangle", Name = "Le Triangle des Bermudes", Mode = VoteMode.Public, Vials = true, Vocal = true, DiscussSeconds = 45,
                Text = "Une mer de verre, un canot, trois bouées numérotées. Au milieu, un triangle tracé sur l'eau au feutre, avec une légende qui ne rassure personne. Une seule bouée mène de l'autre côté.",
                Rules = "À patte levée, la table choisit une bouée. La bonne : vous traversez, chacun améliore deux cartes et gagne 20 pièces. Une des deux autres : le Triangle vous garde un moment, chacun perd 5 PV et 20 pièces. Le possédé, lui, sait quelle bouée est la bonne. Après, tout le monde saura.",
                Why = "Le possédé sait, la table devine à trois réponses : il pousse vers une mauvaise bouée sans en avoir l'air.",
                Success = Opt("La traversée", "", "Le canot sort du triangle de l'autre côté. Au fond, il y a des chaussettes, des pièces et des cartes.", Ev(EvOp.UpgradeAll, 2), Ev(EvOp.GoldAll, 20)),
                Failure = Opt("Le Triangle", "", "Le canot tourne en rond une nuit entière. Au matin il vous manque 5 PV, 20 pièces et une chaussette chacun.", Ev(EvOp.LoseHpAll, 5), Ev(EvOp.GoldAll, -20)),
                Options = {
                    Opt("La bouée n° 1", "Le canot part par là.", ""),
                    Opt("La bouée n° 2", "Le canot part par là.", ""),
                    Opt("La bouée n° 3", "Le canot part par là.", "") } });
            c.Add(new VoteEvent { Id = "templiers", Name = "Le Trésor des Templiers", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45, MishapPercent = 15,
                Text = "Une crypte sous une chapelle de village. Sur le mur, un code peint en lettres rouges, une flèche, et un parchemin plein de promesses. Une seule pelle. Le guide de la crypte vend des tee-shirts.",
                Rules = "Désignez à patte levée qui creuse. S'il trouve le trésor, chacun choisit un souvenir de boss (une carte parmi trois). Le possédé peut ne rien trouver exprès (1 Dîme). Un honnête ne trouve rien une fois sur sept : une boîte vide n'est pas une preuve.",
                Why = "La confiance : un trésor pour toute la table dans la patte d'un seul.",
                Options = { Opt("Désigner qui creuse", "S'il trouve : chacun choisit un souvenir de boss.", "La pelle sonne sur un coffre. Dedans, pas d'or : des cartes, et une carte postale « Bons baisers de la crypte ».", Ev(EvOp.CardsAll, 2)) },
                Spoiled = Opt("Rien", "Rien.", "Il creuse jusqu'au soir. Il ne trouve qu'une boîte de pâté, et un code secret qui ouvre la boîte de pâté.") });
        }
    }
}
