using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Les deux héros à débloquer (demande de Loïc du 9 décembre 2026) :
    /// le Poisson, ouvert quand les héros battent Melchisédech ; le Chien, ouvert quand le possédé gagne avec Melchisédech.
    /// Le Poisson joue un tour en avance (ses Bulles éclatent au début de son prochain tour), glisse entre les coups (Glissant)
    /// et repêche ses cartes dans sa défausse. Le Chien mord pendant le tour des autres (son Croc), traque une Proie et garde ses alliés.
    public static partial class ArcanaContent
    {
        public const string Poisson = "poisson", Chien = "chien";
        /// Les héros d'entrée, puis ceux qu'on débloque : l'ordre des écrans.
        public static readonly string[] BaseClasses = { Rat, Crapaud, Hibou, Serpent };
        public static readonly string[] UnlockClasses = { Poisson, Chien };
        public static readonly string[] AllClasses = { Rat, Crapaud, Hibou, Serpent, Poisson, Chien };

        /// Une bulle : kind 0 dégâts sur la cible, 1 Armure pour le héros visé, 2 dégâts à tous les anges.
        private static Fx Bub(int n, int kind = 0, int hits = 1, Sel sel = Sel.Target) => new Fx { Op = Op.Bubble, Amount = n, Candle = kind, Hits = hits, Sel = sel };
        /// up : le chiffre monte quand la carte est améliorée (Glissant 1 devient Glissant 2).
        private static Fx Slip(int n, Sel sel = Sel.Self, bool up = false) => new Fx { Op = Op.Slip, Amount = n, Sel = sel, NoUp = !up };
        /// Repêcher : kind 1 = une Attaque seulement ; free = la carte coûte 0 jusqu'à la fin du tour.
        private static Fx Fish(int n, int kind = 0, bool free = false, bool up = false) => new Fx { Op = Op.Fish, Amount = n, Candle = kind, Per = free ? 1 : 0, Sel = Sel.Self, NoUp = !up };
        private static Fx Fang(int n) => new Fx { Op = Op.Fang, Amount = n, Sel = Sel.Self };
        /// Mordre : where 0 la cible, 1 sa Proie (sinon au hasard), 2 un ange au hasard.
        private static Fx Chomp(int times, int where = 0) => new Fx { Op = Op.DogBite, Amount = times, Candle = where };
        private static Fx Prey() => new Fx { Op = Op.Prey, NoUp = true };

        private static void PoissonCards(ArcanaCatalog c)
        {
            const string K = Poisson;
            Card(c, K, D, "base", "nageoire", "Coup de Nageoire", 1, A, Aim.Enemy, "{0} dégâts. Souffle une bulle de {1} sur la cible.", Dmg(5), Bub(3));
            Card(c, K, D, "base", "plongeon", "Plongeon", 1, P, Aim.None, "{0} Armure.", Arm(5));

            // --- Les Bulles : ce qu'il joue maintenant éclate au début de son prochain tour, en plus gros ---
            Card(c, K, C1, "bulles", "bulle", "Bulle", 1, P, Aim.Enemy, "Souffle une bulle de {0} sur un ange : elle éclate au début de ton prochain tour.", Bub(13));
            Card(c, K, C1, "bulles", "bulle_d_air", "Bulle d'Air", 1, P, Aim.Ally, "Un héros gagne {0} Armure tout de suite, et encore {1} au début de ton prochain tour.", Arm(4, Sel.Target), Bub(7, 1)).Accord = true;
            Card(c, K, C1, "bulles", "ricochet", "Ricochet", 1, A, Aim.Enemy, "{0} dégâts. Souffle une bulle de {1} sur la cible.", Dmg(5), Bub(6));
            ArcanaCard ec = Card(c, K, PC, "bulles", "eclater", "Tout Éclate", 0, P, Aim.None, "Toutes tes bulles éclatent tout de suite. Pioche {1}.", F(Op.Pop, 0, Sel.Self), Draw(1));
            ec.UpCost = false;
            Card(c, K, PC, "bulles", "ecume", "Écume", 1, A, Aim.None, "{0} dégâts à TOUS les ennemis, +3 par bulle en l'air.", DmgS(4, Scale.Bubbles, 3, Suit.Epee, Sel.AllEnemies));
            Card(c, K, PC, "bulles", "chapelet", "Chapelet de Bulles", 2, P, Aim.None, "Souffle 3 bulles de {0}, chacune sur un ange au hasard.", Bub(7, 0, 3, Sel.RandomEnemy));
            Power(c, K, R, "bulles", "gros_poumons", "Gros Poumons", 1, "Chacune de tes bulles vaut {p} de plus pendant tout le combat.", PassiveKind.BubbleGrow, 3);
            Card(c, K, R, "bulles", "bulle_geante", "Bulle Géante", 2, P, Aim.None, "Souffle une bulle de {0} : elle éclatera sur TOUS les anges.", Bub(15, 2));
            Power(c, K, L, "bulles", "maree_montante", "Marée Montante", 2, "Au début de ton tour, souffle une bulle de {p} sur un ange au hasard.", PassiveKind.TurnBubble, 8);
            Power(c, K, MY, "bulles", "l_etoile", "XVII · L'Étoile", 3, "Pendant tout le combat, tes bulles éclatent deux fois.", PassiveKind.BubbleTwice, 1, true);

            // --- Glissant : le prochain coup d'ange est esquivé, quel que soit sa force. Il ne tombe pas à la fin du tour ---
            Card(c, K, C1, "glisse", "glissade", "Glissade", 1, P, Aim.None, "Glissant 1. Pioche {1}.", Slip(1), Draw(1));
            Card(c, K, C1, "glisse", "entre_deux_eaux", "Entre Deux Eaux", 1, P, Aim.None, "{0} Armure, +4 par Glissant.", new Fx { Op = Op.Armor, Amount = 5, Sel = Sel.Self, Scale = Scale.Slip, Per = 4 });
            Card(c, K, C1, "glisse", "queue_de_poisson", "Queue de Poisson", 1, A, Aim.Enemy, "{0} dégâts. Si personne d'autre n'a encore joué ce tour, deviens Glissant 1.", Dmg(7), First(Slip(1))).Accord = true;
            Card(c, K, PC, "glisse", "savonnette", "Savonnette", 1, P, Aim.Other, "Un allié devient Glissant {0}.", Slip(1, Sel.Target, true)).Accord = true;
            Card(c, K, PC, "glisse", "anguille", "L'Anguille", 2, A, Aim.Enemy, "{0} dégâts. Glissant 1.", Dmg(12), Slip(1));
            // Complément : cartes pont entre les trois styles, et de quoi garnir les paquets.
            Card(c, K, PC, "peche", "remous", "Remous", 1, P, Aim.None, "Repêche la carte la plus chère de ta défausse. Souffle une bulle de {1} sur un ange au hasard.", Fish(1), Bub(7, 0, 1, Sel.RandomEnemy)).Archetype2 = "bulles";
            Card(c, K, C1, "glisse", "fretiller", "Frétiller", 1, P, Aim.None, "Glissant {0}. Repêche la carte la plus chère de ta défausse.", Slip(1, Sel.Self, true), Fish(1)).Archetype2 = "peche";
            Card(c, K, C1, "peche", "gerbe_d_eau", "Gerbe d'Eau", 1, A, Aim.Enemy, "{0} dégâts. Pioche 1, puis défausse 1.", Dmg(7), Fixed(Draw(1)), F(Op.DiscardPick, 1));
            Card(c, K, R, "glisse", "grand_bain", "Le Grand Bain", 2, P, Aim.Other, "Un allié gagne {0} Armure et devient Glissant 1.", Arm(9, Sel.Target), Slip(1, Sel.Target)).Accord = true;
            Card(c, K, PC, "bulles", "bulle_de_savon", "Bulle de Savon", 0, P, Aim.Enemy, "Souffle une bulle de {0} sur un ange. Mue.", Bub(8)).Exhaust = true;
            Power(c, K, PC, "glisse", "peau_visqueuse", "Peau Visqueuse", 1, "Chaque coup que tu esquives souffle une bulle de {p} sur l'ange qui a frappé.", PassiveKind.SlipBubble, 8).Archetype2 = "bulles";
            ArcanaCard bp = Card(c, K, R, "glisse", "banc_de_poissons", "Banc de Poissons", 2, P, Aim.None, "TOUS les héros deviennent Glissant 1. Mue.", Slip(1, Sel.AllHeroes));
            bp.Exhaust = true; bp.Accord = true; bp.UpCost = true;
            Power(c, K, L, "glisse", "insaisissable", "Insaisissable", 2, "Au début de ton tour, si tu n'es pas Glissant, deviens Glissant 1.", PassiveKind.TurnSlip, 1, true);

            // --- La Pêche : sa défausse est un vivier, il y reprend ses meilleures cartes ---
            Card(c, K, C1, "peche", "appat", "Appât", 0, P, Aim.None, "Pioche {0}. Défausse 1.", Draw(2), F(Op.DiscardPick, 1)).UpCost = false;
            Card(c, K, C1, "peche", "hamecon", "Hameçon", 1, A, Aim.Enemy, "{0} dégâts. Repêche l'Attaque la plus chère de ta défausse.", Dmg(6), Fish(1, 1));
            Card(c, K, C1, "peche", "filet", "Filet", 1, P, Aim.None, "{0} Armure. Repêche la carte la plus chère de ta défausse.", Arm(5), Fish(1));
            Card(c, K, PC, "peche", "fond_de_l_eau", "Le Fond de l'Eau", 1, A, Aim.Enemy, "{0} dégâts, +1 par carte dans ta défausse.", DmgS(5, Scale.DiscardPile, 1));
            Card(c, K, PC, "peche", "poisson_volant", "Poisson Volant", 1, A, Aim.None, "Ruse. {0} dégâts à TOUS les ennemis.", Dmg(8, 1, Sel.AllEnemies)).Sly = true;
            Card(c, K, R, "peche", "belle_prise", "Belle Prise", 1, P, Aim.None, "Repêche les {0} cartes les plus chères de ta défausse : elles coûtent 0 ce tour. Mue.", Fish(2, 0, true, true)).Exhaust = true;
            Power(c, K, R, "peche", "maree_basse", "Marée Basse", 1, "Chaque carte que tu repêches inflige {p} dégâts à un ange au hasard.", PassiveKind.FishDamage, 5);
            Card(c, K, L, "peche", "grand_bleu", "Le Grand Bleu", 3, A, Aim.None, "{0} dégâts à TOUS les ennemis.", Dmg(22, 1, Sel.AllEnemies));
            ArcanaCard pm = Card(c, K, MY, "peche", "peche_miraculeuse", "La Pêche Miraculeuse", 2, P, Aim.None, "Reprends en main toute ta défausse : ces cartes coûtent 0 ce tour. Mue.", Fish(99, 0, true));
            pm.Exhaust = true; pm.UpCost = true;

            // --- Louches ---
            ArcanaCard t = Card(c, K, PC, "louche", "eau_trouble", "Eau Trouble", 1, P, Aim.None, "{0} Armure. Chaque allié pioche 1 carte de moins au prochain tour.", Arm(13), F(Op.DrawLessNext, 1, Sel.OtherHeroes));
            t.Louche = true;
            t = Card(c, K, PC, "louche", "lacher_les_eaux", "Lâcher les Eaux", 0, P, Aim.None, "Gagne {0} énergie. Chaque allié perd 4 Armure.", F(Op.Energy, 2, Sel.Self), F(Op.LoseArmor, 4, Sel.OtherHeroes));
            t.Louche = true; t.UpCost = false;

            // --- Le souvenir interdit ---
            ArcanaCard bo = Card(c, K, Rarity.Interdit, "interdit", "le_bocal", "Le Bocal", 1, P, Aim.None,
                "TOUS les héros deviennent Glissant {0}. Tu pioches 3 cartes de moins au prochain tour. Mue.",
                new Fx { Op = Op.Slip, Amount = 2, Sel = Sel.AllHeroes }, F(Op.DrawLessNext, 3, Sel.Self));
            bo.Exhaust = true; bo.UpCost = false;
        }

        private static void ChienCards(ArcanaCatalog c)
        {
            const string K = Chien;
            Card(c, K, D, "base", "coup_de_patte", "Coup de Patte", 1, A, Aim.Enemy, "{0} dégâts. Mords la cible.", Dmg(4), Chomp(1).NoUpped());
            Card(c, K, D, "base", "en_boule", "En Boule", 1, P, Aim.None, "{0} Armure.", Arm(7));

            // --- La Meute : il mord pendant le tour des autres, et son Croc grossit ---
            Card(c, K, C1, "meute", "montrer_les_crocs", "Montrer les Crocs", 1, A, Aim.Enemy, "+{0} Croc pour ce combat. Mords la cible.", Fang(1), Chomp(1).NoUpped());
            Card(c, K, C1, "meute", "rapporte", "Rapporte !", 1, P, Aim.Other, "Un allié pioche {0} cartes. Mords un ange au hasard.", Draw(2, Sel.Target), Chomp(1, 2).NoUpped()).Accord = true;
            Card(c, K, C1, "meute", "a_la_lune", "À la Lune", 1, P, Aim.None, "Chaque AUTRE héros gagne {0} Force pour ce tour.", new Fx { Op = Op.TempForce, Amount = 2, Sel = Sel.OtherHeroes }).Accord = true;
            Card(c, K, PC, "meute", "curee", "La Curée", 1, A, Aim.Enemy, "Mords la cible {0} fois, +1 par allié qui l'a déjà frappée ce tour.", new Fx { Op = Op.DogBite, Amount = 1, Scale = Scale.OthersHitTarget, Per = 1 }).Accord = true;
            Power(c, K, R, "meute", "chef_de_meute", "Chef de Meute", 1, "Tu mords la cible de TOUTES les Attaques de tes alliés, et plus seulement de la première.", PassiveKind.BiteEvery, 1, true).Accord = true;
            Power(c, K, PC, "meute", "dents_longues", "Les Dents Longues", 1, "Au début de ton tour, gagne {p} Croc.", PassiveKind.TurnFang, 1, true);
            // Complément : second mythique, cartes pont entre les trois styles, et de quoi garnir les paquets.
            Power(c, K, MY, "meute", "redevenir_loup", "Redevenir Loup", 3, "Au début de ton tour, gagne {p} Croc.", PassiveKind.TurnFang, 3, true);
            Card(c, K, C1, "proie", "a_l_affut", "À l'Affût", 1, P, Aim.Enemy, "La cible devient ta Proie. +{1} Croc pour ce combat.", Prey(), Fang(1)).Archetype2 = "meute";
            Card(c, K, C1, "garde", "a_l_oeil", "À l'Œil", 1, P, Aim.Enemy, "{0} Armure. La cible devient ta Proie.", Arm(6), Prey()).Archetype2 = "proie";
            Card(c, K, C1, "meute", "mordiller", "Mordiller", 0, A, Aim.Enemy, "Mords la cible {0} fois.", Chomp(1)).UpCost = false;
            Card(c, K, PC, "garde", "pas_bouger", "Pas Bouger !", 1, P, Aim.Other, "Un allié gagne {0} Armure. Mords un ange au hasard.", Arm(8, Sel.Target), Chomp(1, 2).NoUpped()).Accord = true;
            Card(c, K, PC, "proie", "dechiqueter", "Déchiqueter", 2, A, Aim.Enemy, "{0} dégâts. Mords la cible 2 fois.", Dmg(8), Chomp(2).NoUpped());
            Card(c, K, R, "meute", "ronger_son_frein", "Ronger son Frein", 1, P, Aim.None, "{0} Armure. +{1} Croc pour ce combat.", Arm(6), Fang(1));
            Card(c, K, R, "meute", "sus", "Sus !", 2, A, Aim.Enemy, "Mords la cible {0} fois.", Chomp(4));
            Power(c, K, L, "meute", "cerbere", "Cerbère", 3, "Tes morsures touchent TOUS les anges pendant tout le combat.", PassiveKind.BiteAll, 1, true);
            Power(c, K, MY, "meute", "la_force", "XI · La Force", 3, "Chaque fois que tu mords, tu mords deux fois.", PassiveKind.BiteTwice, 1, true);

            // --- La Traque : une Proie à la fois, sur laquelle tout fait plus mal ---
            Card(c, K, C1, "proie", "flairer", "Flairer", 0, P, Aim.Enemy, "La cible devient ta Proie. Pioche {1}.", Prey(), Draw(1)).UpCost = false;
            Card(c, K, C1, "proie", "a_la_gorge", "À la Gorge", 1, A, Aim.Enemy, "{0} dégâts. Le double sur ta Proie.", new Fx { Op = Op.Damage, Amount = 6, Scale = Scale.DoubleIfPrey });
            Card(c, K, C1, "proie", "sur_la_piste", "Sur la Piste", 1, A, Aim.Enemy, "{0} dégâts. La cible devient ta Proie.", Dmg(7), Prey());
            Card(c, K, PC, "proie", "ne_lache_rien", "Ne Lâche Rien", 1, A, Aim.None, "Mords ta Proie {0} fois. Sans Proie, mords un ange au hasard.", Chomp(2, 1));
            Card(c, K, PC, "proie", "aboiement", "Aboiement", 1, P, Aim.Enemy, "La cible devient ta Proie. Elle perd {1} Force ce tour.", Prey(), F(Op.Sap, 5));
            Power(c, K, R, "proie", "chien_d_arret", "Chien d'Arrêt", 1, "Pendant tout le combat, tes alliés aussi font +{p} dégâts à ta Proie.", PassiveKind.PreyShare, 3).Accord = true;
            Card(c, K, R, "proie", "hallali", "L'Hallali", 2, A, Aim.Enemy, "{0} dégâts. Mords la cible une fois par Marque différente qu'elle porte.", Dmg(12), new Fx { Op = Op.DogBite, Amount = 0, Scale = Scale.SuitsOnTarget, Per = 1, NoUp = true }).Accord = true;
            Power(c, K, L, "proie", "gout_du_sang", "Le Goût du Sang", 2, "Tu fais {p} dégâts de plus à ta Proie. Quand elle tombe, l'ange le plus blessé la remplace.", PassiveKind.PreyMore, 4);

            // --- Le Chien de Garde : il se met devant, et celui qui touche à ses alliés est mordu ---
            Card(c, K, C1, "garde", "monter_la_garde", "Monter la Garde", 1, P, Aim.Other, "{0} Armure. Ce tour, tu encaisses les coups des anges à la place de l'allié choisi.", Arm(7), F(Op.Taunt)).Accord = true;
            Card(c, K, C1, "garde", "collier", "Collier à Pointes", 1, P, Aim.None, "{0} Armure. Ce tour, celui qui te frappe subit 4.", Arm(7), new Fx { Op = Op.TempThorns, Amount = 4, NoUp = true });
            Card(c, K, C1, "garde", "niche", "La Niche", 1, P, Aim.None, "{0} Armure. Au prochain tour, pioche 1 carte de plus.", Arm(7), new Fx { Op = Op.DrawNext, Amount = 1, Sel = Sel.Self, NoUp = true });
            Card(c, K, PC, "garde", "grogner", "Grogner", 1, P, Aim.None, "TOUS les anges perdent {0} Force ce tour.", F(Op.Sap, 3, Sel.AllEnemies)).Accord = true;
            Power(c, K, PC, "garde", "chien_mechant", "Chien Méchant", 1, "Quand un ange blesse un allié, tu le mords (une fois par ange et par tour).", PassiveKind.GuardBite, 1, true).Accord = true;
            Power(c, K, R, "garde", "cicatrices", "Vieilles Cicatrices", 1, "Chaque fois qu'un ange te blesse, gagne {p} Croc.", PassiveKind.HurtFang, 1, true).Archetype2 = "meute";
            Card(c, K, R, "garde", "fidele", "Fidèle", 2, P, Aim.None, "{0} Armure. Ce tour, tu encaisses TOUS les coups des anges à la place de tes alliés.", Arm(16), F(Op.Taunt, 0, Sel.Self)).Accord = true;
            Power(c, K, L, "garde", "meilleur_ami", "Le Meilleur Ami", 2, "Chaque fois que tu mords, le héros le plus blessé gagne {p} Armure.", PassiveKind.BiteArmor, 2).Accord = true;

            // --- Louches ---
            ArcanaCard t = Card(c, K, PC, "louche", "la_rage", "La Rage", 1, A, Aim.None, "{0} dégâts à TOUS les ennemis. Les anges gagnent 1 Force.", Dmg(12, 1, Sel.AllEnemies), F(Op.FoeForce, 1, Sel.AllEnemies));
            t.Louche = true;
            t = Card(c, K, PC, "louche", "os_a_ronger", "Os à Ronger", 0, P, Aim.None, "Pioche {0}. Efface toutes les Marques de tous les ennemis.", Draw(3), F(Op.ClearMarksAll));
            t.Louche = true; t.UpCost = false;

            // --- Le souvenir interdit ---
            ArcanaCard la = Card(c, K, Rarity.Interdit, "interdit", "la_laisse", "La Laisse", 1, A, Aim.Enemy,
                "Mords la cible une fois par carte jouée par la table ce tour. Au prochain tour, tu as 3 énergie de moins. Mue.",
                new Fx { Op = Op.DogBite, Amount = 0, Scale = Scale.TablePlayed, Per = 1, NoUp = true }, new Fx { Op = Op.EnergyNext, Amount = -3, Sel = Sel.Self, NoUp = true });
            la.Exhaust = true; la.UpCost = false; la.UpKeep = true;   // améliorée : elle ne se Mue plus
        }

        private static Fx NoUpped(this Fx f) { f.NoUp = true; return f; }

        private static void NewHeroScenes(ArcanaCatalog c)
        {
            var s = new Dictionary<string, string>
            {
                { "nageoire", "Le poisson, debout sur sa queue dans son bocal à pattes, gifle un ange du plat de la nageoire ; trois gouttes volent." },
                { "plongeon", "On ne voit plus que la queue du poisson qui dépasse de l'eau du bocal ; le coup de l'ange passe au-dessus." },
                { "bulle", "Le poisson souffle une grosse bulle qui flotte vers un ange ; dans la bulle, on devine un poing fermé." },
                { "bulle_d_air", "Le poisson souffle une bulle autour d'un allié, qui flotte dedans, les pieds décollés du sol." },
                { "ricochet", "Un galet plat rebondit trois fois sur l'eau et finit sur le front d'un ange ; derrière lui, une bulle le suit." },
                { "eclater", "Le poisson, une épingle dans la nageoire, crève d'un coup toutes les bulles autour de lui." },
                { "ecume", "Une vague de mousse monte jusqu'aux genoux des anges ; le poisson surfe dessus." },
                { "chapelet", "Le poisson souffle trois bulles en file, de la plus petite à la plus grosse." },
                { "gros_poumons", "Le poisson gonflé comme un ballon, les joues prêtes à craquer." },
                { "bulle_geante", "Une bulle plus grande que l'image, où tiennent trois anges ; le poisson, tout petit, souffle encore dedans." },
                { "maree_montante", "L'eau monte toute seule dans l'image ; le poisson y fait la planche, des bulles lui sortent de la bouche sans qu'il y pense." },
                { "l_etoile", "Le poisson verse deux cruches d'eau sous une grande étoile à huit branches ; chaque bulle qui en sort a un reflet jumeau." },
                { "glissade", "Le poisson glisse sur le ventre entre les jambes d'un ange, qui frappe à côté." },
                { "entre_deux_eaux", "Le poisson immobile à mi-hauteur de son bocal, ni en haut ni en bas ; un coup passe dessus, un autre dessous." },
                { "queue_de_poisson", "Le poisson coupe la route à un ange d'un coup de queue, avant tout le monde." },
                { "remous", "Le poisson tourne en rond dans son bocal ; une carte remonte dans le tourbillon, une bulle s'en échappe." },
                { "fretiller", "Le poisson frétille entre deux doigts d'ange qui se referment sur rien, une carte serrée dans la bouche." },
                { "gerbe_d_eau", "Le poisson retombe à plat dans son bocal ; la gerbe d'eau gifle un ange." },
                { "grand_bain", "Un allié debout dans un grand aquarium carré, de l'eau jusqu'au cou, l'air rassuré ; le poisson nage autour de lui." },
                { "bulle_de_savon", "Une seule bulle irisée, toute ronde, qui flotte vers l'œil d'un ange." },
                { "redevenir_loup", "L'ombre du chien sur le mur est celle d'un grand loup aux crocs immenses." },
                { "a_l_affut", "Le chien aplati derrière un buisson, seuls ses yeux et sa casquette dépassent ; un ange passe sans le voir." },
                { "a_l_oeil", "Le chien assis fixe un ange sans cligner ; l'ange, gêné, regarde ailleurs." },
                { "mordiller", "Le chien mordille le bas de la robe d'un ange, sans méchanceté apparente." },
                { "pas_bouger", "Le chien vient se coller contre la jambe d'un allié, les crocs tournés vers l'extérieur." },
                { "dechiqueter", "Le chien secoue la tête, un lambeau d'aile dans la gueule ; des plumes volent partout." },
                { "ronger_son_frein", "Le chien couché ronge un gros os, l'œil mauvais, la queue immobile." },
                { "savonnette", "Le poisson frotte un allié avec un savon ; l'allié brille, et la main d'un ange dérape sur lui." },
                { "anguille", "Le poisson s'étire long comme une anguille, passe sous le bras d'un ange et le mord par derrière." },
                { "peau_visqueuse", "Une main d'ange se referme sur le poisson, qui en jaillit comme un savon ; une bulle reste dans la main." },
                { "banc_de_poissons", "Les quatre héros nagent en banc serré, tous tournés du même côté ; les coups passent au travers." },
                { "insaisissable", "Dix mains d'ange essaient d'attraper le poisson ; il n'est dans aucune." },
                { "appat", "Le poisson accroche lui-même un ver à un hameçon, l'air de savoir ce qu'il fait." },
                { "hamecon", "Le poisson lance une ligne ; l'hameçon revient avec une carte accrochée et une plume d'ange." },
                { "filet", "Le poisson remonte un filet plein de cartes mouillées, caché derrière." },
                { "fond_de_l_eau", "Le poisson, tout en bas d'une eau noire, assis sur un tas de cartes englouties, frappe vers le haut." },
                { "poisson_volant", "Le poisson, des ailes à la place des nageoires, tombe du ciel sur les anges." },
                { "belle_prise", "Le poisson, très fier, tient au bout de sa ligne deux cartes plus grandes que lui." },
                { "maree_basse", "La mer s'est retirée ; le poisson marche sur le sable entre des cartes échouées, et en ramasse une." },
                { "grand_bleu", "Une vague plus haute que tout, qui tient debout ; le poisson, minuscule, est dans la crête." },
                { "peche_miraculeuse", "Un filet déborde de cartes jusqu'au ciel ; la barque du poisson penche et s'enfonce sous le poids." },
                { "eau_trouble", "Le poisson remue la vase autour de lui ; on ne le voit plus, et ses alliés non plus ne voient plus rien." },
                { "lacher_les_eaux", "Le poisson ouvre une vanne ; l'eau emporte les boucliers de ses alliés." },
                { "le_bocal", "Un bocal rond sur une commode ; dedans, les quatre héros tournent en rond, et dehors rien ne peut les toucher." },
                { "coup_de_patte", "Le chien donne un coup de patte à un ange, comme on demande à sortir." },
                { "en_boule", "Le chien roulé en boule, le museau sous la queue ; un œil reste ouvert." },
                { "montrer_les_crocs", "Le chien retrousse les babines : ses dents sont plus longues que sur la carte d'avant." },
                { "rapporte", "Le chien rapporte à un allié deux cartes dans la gueule, un peu mouillées." },
                { "a_la_lune", "Le chien hurle, le museau au ciel ; derrière lui, les trois autres se redressent." },
                { "curee", "Trois héros ont déjà frappé l'ange ; le chien arrive en dernier et se sert." },
                { "chef_de_meute", "Le chien marche devant, la queue haute ; les trois autres le suivent en file, et il mord pour chacun." },
                { "dents_longues", "Le chien se lime les crocs avec application, une patte croisée sur l'autre." },
                { "sus", "Le chien accroché à la robe d'un ange par les dents, les quatre pattes en l'air." },
                { "cerbere", "Un chien à trois têtes ; chacune mord un ange différent." },
                { "la_force", "Le chien, coiffé d'un grand chapeau en forme de huit couché, tient ouverte à deux pattes la gueule d'un lion ; c'est lui qui a les plus grandes dents." },
                { "flairer", "Le chien, la truffe au sol, suit une ligne de plumes jusqu'à un ange." },
                { "a_la_gorge", "Le chien saute droit à la gorge d'un ange, qui n'a pas de gorge." },
                { "sur_la_piste", "Le chien court, la truffe en avant ; devant lui, des traces de pas qui ne touchent pas le sol." },
                { "ne_lache_rien", "Le chien tient un bout d'aile entre les dents ; l'ange s'envole, le chien avec." },
                { "aboiement", "Le chien aboie si fort que l'ange recule d'un pas et perd une plume." },
                { "chien_d_arret", "Le chien à l'arrêt, une patte levée, la queue droite, pointe un ange du museau ; les autres regardent où il regarde." },
                { "hallali", "Le chien sonne d'une trompe de chasse ; l'ange est couvert de marques." },
                { "gout_du_sang", "Le chien se lèche la truffe et regarde déjà l'ange d'à côté." },
                { "monter_la_garde", "Le chien assis bien droit devant un allié, entre lui et l'ange." },
                { "collier", "Le chien tend le cou ; son collier a des pointes, et la main de l'ange s'y pique." },
                { "niche", "Le chien dans sa niche ; on ne voit que la truffe, et une carte glissée sous la porte." },
                { "grogner", "Le chien grogne sans bouger ; les anges, eux, ont bougé." },
                { "chien_mechant", "Une pancarte « CHIEN MÉCHANT » ; le chien dort dessous, d'un seul œil." },
                { "cicatrices", "Le chien, une oreille en moins et le museau barré de traits, a l'air de mieux mordre qu'avant." },
                { "fidele", "Le chien debout devant ses trois alliés, plus large qu'eux tous ; tous les coups sont pour lui." },
                { "meilleur_ami", "Le chien pose la tête sur les genoux de l'allié le plus mal en point." },
                { "la_rage", "Le chien, l'écume aux babines, mord tout ce qui passe ; les anges ont l'air d'aimer ça." },
                { "os_a_ronger", "Le chien ronge un os couvert de marques ; il n'en reste bientôt plus aucune." },
                { "la_laisse", "Une laisse tendue qui sort de l'image ; au bout, le chien tire de toutes ses forces. On ne voit pas qui tient l'autre bout." },
            };
            foreach (KeyValuePair<string, string> kv in s) c.Cards[kv.Key].Scene = kv.Value;
        }

        private static void NewHeroClasses(ArcanaCatalog c)
        {
            HeroClass Make(string id, string name, string animal, string arcana, int hp, string mech, string mechText, PassiveKind innate, int innateValue, string innateName, string innateText, List<string> starter, string by, string byText)
            {
                var h = new HeroClass { Id = id, Name = name, Animal = animal, Arcana = arcana, MaxHp = hp, Suit = Suit.Epee, NoSuit = true, Mechanic = mech, MechanicText = mechText, Innate = innate, InnateValue = innateValue, InnateName = innateName, InnateText = innateText, Starter = starter, UnlockBy = by, UnlockText = byText };
                h.Loot = c.Cards.Values.Where(d => d.ClassId == id && d.Rarity != Rarity.Depart && d.Rarity != Rarity.Jeton && d.Rarity != Rarity.Interdit).Select(d => d.Id).ToList();
                h.Forbidden = c.Cards.Values.Where(d => d.ClassId == id && d.Rarity == Rarity.Interdit).Select(d => d.Id).FirstOrDefault();
                c.Add(h);
                return h;
            }
            Make(Poisson, "Le Poisson", "poisson", "XVII · L'Étoile", 66, "Les Bulles, L'Anguille, La Pêche",
                "Les Bulles : elles éclatent au début de son prochain tour, plus fort qu'un coup. L'Anguille : il devient Glissant, le prochain coup d'ange passe à côté. La Pêche : il rejoue les meilleures cartes de sa défausse.",
                PassiveKind.EnergyBubble, 5, "Respiration", "À la fin de son tour, chaque énergie non dépensée devient une bulle de 5 sur un ange au hasard.",
                Deck("nageoire*5", "plongeon*5"), Unlocks.ByTable, "Chaque victoire contre Melchisedec\nt'en rend un morceau.");
            Make(Chien, "Le Chien", "chien", "XI · La Force", 76, "La Meute, La Traque, Le Chien de Garde",
                "La Meute : il mord quand un allié attaque, et son Croc grossit. La Traque : il choisit une Proie ; chaque coup lui fait plus mal. Le Chien de Garde : il se met devant ses alliés et mord celui qui les touche.",
                PassiveKind.AllyBite, 1, "Bon Chien", "À chaque tour, à la première Attaque de chaque allié, il mord la cible (" + c.Balance.DogBite + " dégâts, plus son Croc).",
                Deck("coup_de_patte*5", "en_boule*5"), Unlocks.ByPossessed, "Chaque victoire du côté de Melchisedec\nt'en rend un morceau.");
        }

        private static void NewHeroStyles(ArcanaCatalog c)
        {
            void S(string cls, string id, string name, string text, params string[] pack)
            {
                var s = new StyleInfo { Id = id, ClassId = cls, Name = name, Text = text };
                s.Pack.AddRange(pack);
                c.Styles[id] = s;
            }
            S(Poisson, "bulles", "Les Bulles", "Souffle des bulles : elles éclatent au début de ton prochain tour, en plus gros.", "bulle", "ricochet", "eclater");
            S(Poisson, "glisse", "L'Anguille", "Deviens Glissant : le prochain coup d'ange passe à côté.", "glissade", "entre_deux_eaux", "anguille");
            S(Poisson, "peche", "La Pêche", "Repêche tes meilleures cartes dans ta défausse et rejoue-les.", "appat", "hamecon", "fond_de_l_eau");
            S(Chien, "meute", "La Meute", "Mords pendant le tour des autres, et fais grossir ton Croc.", "montrer_les_crocs", "rapporte", "curee");
            S(Chien, "proie", "La Traque", "Choisis une Proie : tout ce que tu lui fais fait plus mal.", "flairer", "a_la_gorge", "ne_lache_rien");
            S(Chien, "garde", "Le Chien de Garde", "Mets-toi devant tes alliés : celui qui les touche est mordu.", "monter_la_garde", "collier", "chien_mechant");
        }

        /// À appeler à la fin de Build : cartes, classes, styles et scènes des deux héros à débloquer.
        private static void NewHeroes(ArcanaCatalog c)
        {
            PoissonCards(c); ChienCards(c);
            NewHeroClasses(c); NewHeroStyles(c); NewHeroScenes(c);
        }
    }

    /// <summary>
    /// Ce qu'un joueur a débloqué, d'une partie à l'autre : les morceaux de la carte de chaque héros caché (demande de Loïc du 26 décembre 2026 :
    /// « quand on gagne des runs… côté gentil pour le poisson, côté méchant pour le chien… on gagne à l'écran un morceau déchiré de la carte du
    /// héros. Et quand on a, par exemple, fait 5 victoires… les 5 morceaux déchirés… sont reconstitués, et ça le débloque »).
    /// Un morceau par victoire de son côté ; la carte entière ouvre le héros. Chacun a les siens : la table peut gagner sans que le possédé
    /// en ait un. Les règles ne lisent ni n'écrivent de fichier : l'écran garde cette liste (deblocages.txt, UI/Profile.cs).
    /// </summary>
    public sealed class Unlocks
    {
        public const string ByTable = "table", ByPossessed = "possede";

        /// Le nombre de morceaux d'une carte, donc de victoires pour ouvrir un héros. Le changer ici change la règle, les textes et le fichier ;
        /// il faut autant de morceaux dessinés, et une petite phrase pour chacun : UI/TornCard.cs.
        public const int Pieces = 5;

        private readonly Dictionary<string, int> _won = new Dictionary<string, int>();

        /// Le héros dont ce joueur gagne un morceau avec cette fin de partie (null : aucun). Vainqueur avec la table : le Poisson. Vainqueur en
        /// possédé, au combat final ou parce que la table est tombée en route : le Chien.
        public static string Earned(RunOutcome outcome, int possessed, int seat) =>
            !ArcanaPages.Won(outcome, possessed, seat) ? null : outcome == RunOutcome.Table ? ArcanaContent.Poisson : ArcanaContent.Chien;

        /// Les morceaux gagnés de la carte de ce héros (0 à Pieces).
        public int Count(string classId) => classId != null && _won.TryGetValue(classId, out int n) ? n : 0;

        /// Ce héros caché est-il ouvert ? Tous ses morceaux sont là.
        public bool Whole(string classId) => Count(classId) >= Pieces;

        /// Un morceau de plus. Rend son numéro (1 à Pieces), ou 0 si la carte était déjà entière ou si ce héros n'est pas à débloquer.
        public int Add(string classId)
        {
            if (classId == null || !ArcanaContent.UnlockClasses.Contains(classId) || Whole(classId)) return 0;
            return _won[classId] = Count(classId) + 1;
        }

        /// Lit le fichier du joueur : « poisson,chien:2 », le Poisson ouvert et deux morceaux du Chien. Un héros sans nombre est entier, comme dans les
        /// fichiers d'avant les morceaux : celui qui l'avait ouvert d'une seule victoire le garde. Ce qui ne se reconnaît pas est laissé de côté.
        public static Unlocks Parse(string saved)
        {
            var u = new Unlocks();
            foreach (string s in (saved ?? "").Split(new[] { ',', ';', ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] p = s.Trim().ToLowerInvariant().Split(':');
                int n = p.Length == 1 ? Pieces : int.TryParse(p[1], out int k) ? Math.Max(0, Math.Min(Pieces, k)) : 0;
                if (ArcanaContent.UnlockClasses.Contains(p[0]) && n > u.Count(p[0])) u._won[p[0]] = n;
            }
            return u;
        }

        public string Format() =>
            string.Join(",", ArcanaContent.UnlockClasses.Where(id => Count(id) > 0).Select(id => Whole(id) ? id : id + ":" + Count(id)));
    }

    public sealed partial class ArcanaCombat
    {
        // ---------- Le Poisson : bulles, Glissant, pêche ----------

        private void BlowBubble(HeroUnit h, int kind, int amount, int target)
        {
            if (!h.Alive || amount <= 0) return;
            amount += h.Power(PassiveKind.BubbleGrow);
            h.Bubbles.Add(new Bubble { Kind = kind, Amount = amount, Target = target });
            string on = kind == 1 ? (Hero(target) != null && target != h.Id ? " pour " + Hero(target).Name : " d'air")
                : kind == 2 ? " sur tous les anges" : Foe(target) != null ? " sur " + Foe(target).Name : "";
            Emit(AEvent.Buffed, actor: h.Id, target: target, amount: amount, vfx: kind == 1 ? "bulle_air" : "bulle",
                text: h.Name + " souffle une bulle de " + amount + on + " : elle éclatera au début de son prochain tour.");
        }

        /// Toutes les bulles du Poisson éclatent (au début de son tour, ou tout de suite avec « Tout Éclate »). Renvoie leur nombre.
        private int PopBubbles(HeroUnit h)
        {
            if (h.Bubbles.Count == 0) return 0;
            List<Bubble> all = h.Bubbles.ToList();
            h.Bubbles.Clear();
            int times = h.Has(PassiveKind.BubbleTwice) ? 2 : 1;
            foreach (Bubble b in all)
                for (int t = 0; t < times && !Over; t++)
                {
                    if (b.Kind == 1) { HeroUnit to = Hero(b.Target); if (to == null || !to.Alive) to = h; GainArmor(to, b.Amount, false, "bulle_air"); continue; }
                    if (b.Kind == 2) { foreach (FoeUnit f in AliveFoes.ToList()) HitFoe(h, f, b.Amount, false, "bulle"); continue; }
                    FoeUnit tf = Foe(b.Target);
                    if (tf == null || !tf.Alive) tf = RandomFoe();
                    if (tf != null) HitFoe(h, tf, b.Amount, false, "bulle");
                }
            return all.Count;
        }

        private void GainSlip(HeroUnit t, int n)
        {
            if (t == null || !t.Alive || n <= 0) return;
            int before = t.Slip;
            t.Slip = Math.Min(B.SlipMax, t.Slip + n);
            if (t.Slip > before) Emit(AEvent.Buffed, target: t.Id, amount: t.Slip, vfx: "glissant", text: t.Name + " devient Glissant (" + t.Slip + ") : le prochain coup d'ange passe à côté.");
        }

        /// Un coup d'ange arrive sur un héros Glissant : il passe à côté. Vrai si le coup est esquivé.
        private bool SlipAway(FoeUnit f, HeroUnit t, int amount)
        {
            if (t.Slip <= 0 || amount <= 0) return false;
            t.Slip--;
            Emit(AEvent.Buffed, actor: f.Id, target: t.Id, amount: amount, vfx: "esquive", text: t.Name + " glisse : le coup de " + f.Name + " (" + amount + ") passe à côté.");
            int bub = t.Power(PassiveKind.SlipBubble);
            if (bub > 0 && f.Alive) BlowBubble(t, 0, bub, f.Id);
            return true;
        }

        /// Repêche dans la défausse les n cartes les plus chères (une Attaque seulement si attackOnly). Renvoie combien.
        private int FishCards(HeroUnit h, int n, bool attackOnly, bool free)
        {
            int got = 0;
            for (int i = 0; i < n && h.Hand.Count < B.MaxHand; i++)
            {
                CardInst p = h.Discard.Where(q => q.Def.Kind != CardKind.Malediction && !q.Def.Unplayable && (!attackOnly || q.Def.Kind == CardKind.Attaque)
                        && !q.Def.Effects.Any(e => e.Op == Op.Fish))
                    .OrderByDescending(q => q.Def.CostX ? 2 : q.Def.Cost).ThenByDescending(q => (int)q.Def.Rarity >= (int)Rarity.PeuCommune ? 1 : 0).ThenBy(q => q.Def.Rarity == Rarity.Depart ? 1 : 0).FirstOrDefault();
                if (p == null) break;
                h.Discard.Remove(p); h.Hand.Add(p);
                if (free) p.FreeTurn = true;
                got++;
                Emit(AEvent.CardAdded, actor: h.Id, target: h.Id, card: p.Def.Id, vfx: "peche", text: h.Name + " repêche " + p.Label + (free ? " (0 énergie ce tour)." : "."));
                int dmg = h.Power(PassiveKind.FishDamage);
                if (dmg > 0) { FoeUnit r = RandomFoe(); if (r != null) HitFoe(h, r, dmg, false, "peche"); }
                if (Over) break;
            }
            return got;
        }

        /// Début du tour du Poisson : ses bulles éclatent, puis ses pouvoirs de tour.
        private void FishTurn(HeroUnit h)
        {
            PopBubbles(h);
            if (Over || !h.Alive) return;
            int tb = h.Power(PassiveKind.TurnBubble);
            if (tb > 0) { FoeUnit r = RandomFoe(); if (r != null) BlowBubble(h, 0, tb, r.Id); }
            if (h.Has(PassiveKind.TurnSlip) && h.Slip == 0) GainSlip(h, 1);
        }

        /// Fin du tour des héros : la Respiration du Poisson (chaque énergie non dépensée devient une bulle).
        private void BreatheOut(HeroUnit h)
        {
            int per = h.Power(PassiveKind.EnergyBubble);
            if (per <= 0 || h.Energy <= 0 || h.Jailed > 0 || h.Has(PassiveKind.KeepEnergy)) return;
            for (int i = 0; i < h.Energy; i++) { FoeUnit r = RandomFoe(); if (r != null) BlowBubble(h, 0, per, r.Id); }
        }

        // ---------- Le Chien : morsures, Proie, garde ----------

        public int FangOf(HeroUnit h) => B.DogBite + h.Fang;

        /// Ce que les coups de ce héros font en plus à cet ange parce qu'il est la Proie d'un Chien.
        public int PreyBonusFor(HeroUnit h, FoeUnit f)
        {
            if (f == null || f.PreyOf < 0) return 0;
            HeroUnit dog = Hero(f.PreyOf);
            if (dog == null || !dog.Alive) return 0;
            if (dog == h) return B.PreyBonus + dog.Power(PassiveKind.PreyMore);
            return dog.Power(PassiveKind.PreyShare);
        }

        private void GainFang(HeroUnit h, int n)
        {
            // Le Croc maximal (Balance.FangMax) : ce qui dépasse est perdu.
            if (B.FangMax > 0) n = Math.Min(n, B.FangMax - h.Fang);
            if (!h.Alive || n <= 0) return;
            h.Fang += n;
            Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: n, vfx: "croc", text: h.Name + " : +" + n + " Croc (il mord pour " + FangOf(h) + (B.FangMax > 0 && h.Fang >= B.FangMax ? ", son maximum" : "") + ").");
        }

        /// Le Chien mord. f : l'ange visé (null ou tombé : un ange au hasard). Chaque morsure est un coup : Force, Entailles et Proie comptent.
        private void DogBite(HeroUnit h, FoeUnit f, int times)
        {
            if (h == null || !h.Alive || times <= 0 || _biting) return;
            _biting = true;
            try
            {
                if (h.Has(PassiveKind.BiteTwice)) times *= 2;
                for (int i = 0; i < times && !Over; i++)
                {
                    if (h.Has(PassiveKind.BiteAll)) foreach (FoeUnit o in AliveFoes.ToList()) HitFoe(h, o, FangOf(h), true, "morsure_chien");
                    else
                    {
                        FoeUnit tf = f != null && f.Alive ? f : RandomFoe();
                        if (tf == null) break;
                        HitFoe(h, tf, FangOf(h), true, "morsure_chien");
                    }
                    int arm = h.Power(PassiveKind.BiteArmor);
                    if (arm > 0) GainArmor(MostWounded(), arm, false);
                }
            }
            finally { _biting = false; }
        }

        private bool _biting;

        private FoeUnit PreyOf(HeroUnit h) => AliveFoes.FirstOrDefault(f => f.PreyOf == h.Id);

        private void SetPrey(HeroUnit h, FoeUnit f)
        {
            if (f == null || !f.Alive || f.PreyOf == h.Id) return;
            foreach (FoeUnit o in Foes) if (o.PreyOf == h.Id) o.PreyOf = -1;
            f.PreyOf = h.Id;
            Emit(AEvent.MarkApplied, actor: h.Id, target: f.Id, amount: PreyBonusFor(h, f), vfx: "proie", text: f.Name + " devient la Proie de " + h.Name + " : ses coups et ses morsures lui font +" + PreyBonusFor(h, f) + ".");
        }

        /// Un allié vient de jouer une Attaque : les Chiens de la table mordent sa cible (la première Attaque de chaque allié à chaque tour,
        /// toutes avec « Chef de Meute »).
        private void PackFollows(HeroUnit attacker, FoeUnit tf)
        {
            foreach (HeroUnit dog in AliveHeroes.Where(o => o != attacker && o.Has(PassiveKind.AllyBite) && o.Jailed == 0).ToList())
            {
                if (Over) return;
                bool first = dog.Followed.Add(attacker.Id);
                if (!first && !dog.Has(PassiveKind.BiteEvery)) continue;
                DogBite(dog, tf, dog.Power(PassiveKind.AllyBite));
            }
        }

        /// Un ange vient de blesser un héros : les Chiens de garde le mordent (une fois par ange et par tour), et le Chien blessé gagne du Croc.
        private void DogsOnHurt(FoeUnit f, HeroUnit t, int dealt)
        {
            if (dealt <= 0) return;
            int scar = t.Alive ? t.Power(PassiveKind.HurtFang) : 0;
            if (scar > 0) GainFang(t, scar);
            foreach (HeroUnit dog in AliveHeroes.Where(o => o != t && o.Has(PassiveKind.GuardBite) && o.Jailed == 0).ToList())
            {
                if (Over || !f.Alive) return;
                if (dog.Avenged.Add(f.Id)) DogBite(dog, f, dog.Power(PassiveKind.GuardBite));
            }
        }

        /// La Proie d'un Chien vient de tomber : il pioche et reprend de l'énergie ; avec « Le Goût du Sang », l'ange le plus blessé la remplace.
        private void PreyDown(FoeUnit f)
        {
            if (f.PreyOf < 0) return;
            HeroUnit dog = Hero(f.PreyOf);
            f.PreyOf = -1;
            if (dog == null || !dog.Alive) return;
            Emit(AEvent.Buffed, actor: dog.Id, target: dog.Id, vfx: "curee", text: "La Proie de " + dog.Name + " est tombée : il pioche " + B.PreyKillDraw + " et gagne " + B.PreyKillEnergy + " énergie.");
            dog.Energy += B.PreyKillEnergy;
            DrawCards(dog, B.PreyKillDraw);
            if (dog.Has(PassiveKind.PreyMore))
            {
                FoeUnit next = AliveFoes.OrderBy(o => o.Hp * 100 / Math.Max(1, o.MaxHp)).FirstOrDefault();
                if (next != null) SetPrey(dog, next);
            }
        }

        /// Les effets des cartes des deux héros à débloquer. Vrai si l'effet était pour eux.
        private bool ApplyUnlock(HeroUnit h, CardInst c, Fx fx, FoeUnit tf, HeroUnit th, int n, ref int counted)
        {
            switch (fx.Op)
            {
                case Op.Bubble:
                    for (int i = 0; i < Math.Max(1, fx.Hits); i++)
                    {
                        if (fx.Candle == 1) { foreach (HeroUnit t in HeroesFor(fx.Sel, h, th)) BlowBubble(h, 1, n, t.Id); }
                        else if (fx.Candle == 2) BlowBubble(h, 2, n, -1);
                        else { FoeUnit f = fx.Sel == Sel.RandomEnemy || tf == null || !tf.Alive ? RandomFoe() : tf; if (f != null) BlowBubble(h, 0, n, f.Id); }
                    }
                    return true;
                case Op.Pop: counted = PopBubbles(h); return true;
                case Op.Slip: foreach (HeroUnit t in HeroesFor(fx.Sel, h, th)) GainSlip(t, n); return true;
                case Op.Fish: counted = FishCards(h, n, fx.Candle == 1, fx.Per == 1); return true;
                case Op.Fang: GainFang(h, n); return true;
                case Op.DogBite:
                    {
                        FoeUnit f = fx.Candle == 1 ? PreyOf(h) : fx.Candle == 2 ? null : tf;
                        if (n > 0) DogBite(h, f, n);
                        return true;
                    }
                case Op.Prey: SetPrey(h, tf); return true;
                default: return false;
            }
        }
    }
}
