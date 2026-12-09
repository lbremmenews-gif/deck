namespace Deck.Rules.Arcana
{
    /// Idées tirées de la recherche du 9 décembre (/mnt/project-files/recherche/RECHERCHE_SHROOM_AND_GLOOM.md), refaites pour Melchisedec :
    /// - « La Gueule », un style du Serpent : on Gobe un ange ; s'il tombe avant le prochain tour, une Bouchée arrive dans la main du Serpent
    ///   (1 énergie, +2 Morsure pour le familier). Jamais de soin : la vie reste rare.
    /// - Le « Rodage » : une carte qui s'améliore toute seule après 4 utilisations dans la partie (une par classe).
    /// - Le Couteau Planté du Rat et la Peau de Crapaud, deux cartes isolées.
    public static partial class ArcanaContent
    {
        public const int BreakInUses = 4;
        /// Le mot « Gober », pour les bulles d'explication.
        public const string GobbleRule = "Gober : s'il reste à l'ange un tiers de sa vie ou moins, le Serpent l'avale tout rond et reçoit une Bouchée. Un gardien ou Melchisédech est trop gros : le Serpent lui arrache une Bouchée, une seule par tour.";
        public const string SkinRule = "La peau repousse : quand le Serpent n'a plus rien à piocher (pioche et défausse vides), ses cartes Muées reviennent dans sa défausse. Les jetons et les pouvoirs ne reviennent pas.";
        public const string BellyRule = "Ventre : 1 point par Bouchée avalée, gardé toute la partie (12 au plus). Crochet et Le Boa frappent plus fort avec lui.";

        private static void GueuleCards(ArcanaCatalog c)
        {
            // ---------- Serpent : La Gueule ----------
            ArcanaCard bouchee = Card(c, Serpent, Rarity.Jeton, "gober", "bouchee", "Bouchée", 0, P, Aim.None,
                "Avale-la : gagne 1 énergie, ton Ventre grossit de 1 pour toute la partie, et ton familier gagne 2 Morsure. Mue.",
                F(Op.Energy, 1, Sel.Self), Feed(0, 2), F(Op.Swallow));
            bouchee.Exhaust = true;
            bouchee.Scene = "Le serpent, la gueule décrochée, avale d'un trait un petit ange qui gigote encore.";
            Bridge(Card(c, Serpent, C1, "gober", "salive", "Salive", 1, A, Aim.Enemy,
                "{0} dégâts et {1} Brûlures. Puis Gobe la cible : s'il lui reste un tiers de sa vie ou moins, tu l'avales tout rond et tu reçois une Bouchée.",
                Dmg(5), Put(Suit.Baton, 2), F(Op.Gobble)),
                "brulure", "Le serpent bave sur un ange, qui regarde le filet de salive descendre le long de son aile.");
            Bridge(Card(c, Serpent, C1, "gober", "crochet", "Crochet", 0, A, Aim.Enemy,
                "{0} dégâts, plus 2 par point de Ventre (1 point par Bouchée avalée depuis le début de la partie).",
                DmgS(5, Scale.Belly, 2)),
                null, "Le serpent, le ventre encore rond, plante un seul crochet dans l'ange suivant.");
            Bridge(Card(c, Serpent, PC, "gober", "gueule_beante", "Gueule Béante", 1, P, Aim.None,
                "Gobe TOUS les anges : ceux à qui il reste un tiers de leur vie ou moins sont avalés tout rond (une Bouchée chacun). Pioche 2. Mue.",
                F(Op.Gobble, 0, Sel.AllEnemies), Draw(2)),
                "mue", "Le serpent ouvre une gueule plus large que le cadre ; trois anges se penchent pour voir le fond.");
            c.Cards["gueule_beante"].Exhaust = true;
            Bridge(Power(c, Serpent, PC, "gober", "digestion", "Digestion", 1,
                "Chaque fois que tu avales une Bouchée : {p} dégâts à TOUS les anges.", PassiveKind.SwallowAoe, 5),
                null, "Le serpent dort, une bosse au milieu du corps ; autour de lui, les anges se tiennent le ventre.");
            Bridge(Card(c, Serpent, PC, "gober", "grosse_bouchee", "Grosse Bouchée", 2, A, Aim.Enemy,
                "{0} dégâts. Puis Gobe la cible : à un tiers de sa vie ou moins, tu l'avales tout rond (une Bouchée).",
                Dmg(16), F(Op.Gobble)),
                "alambic", "Le serpent referme la gueule sur l'ange jusqu'aux épaules ; on ne voit plus que deux pieds et une auréole de travers.");
            ArcanaCard festin = Bridge(Card(c, Serpent, R, "gober", "garde_manger", "Garde-Manger", 1, P, Aim.None,
                "Perds 3 PV. Ajoute 1 Bouchée à ta main. Pioche 1. Mue.",
                F(Op.LoseHp, 3, Sel.Self), Give("bouchee", 1), Draw(1)),
                "sang", "Le serpent sort de sous une pierre une proie qu'il gardait pour plus tard, et la tend à son familier.");
            festin.Exhaust = true;
            Bridge(Power(c, Serpent, R, "gober", "appetit", "L'Appétit Vient", 1,
                "Chaque fois que tu avales une Bouchée : pioche {p}.", PassiveKind.SwallowDraw, 1),
                null, "Le serpent, une serviette nouée autour du cou, regarde le prochain ange en se léchant les babines.");
            Bridge(Card(c, Serpent, L, "gober", "boa", "Le Boa", 3, A, Aim.None,
                "{0} dégâts, plus 2 par point de Ventre, à TOUS les anges. Puis Gobe TOUS les anges (avalés à un tiers de leur vie ou moins).",
                DmgS(12, Scale.Belly, 2, Suit.Epee, Sel.AllEnemies), F(Op.Gobble, 0, Sel.AllEnemies)),
                null, "Le serpent, devenu énorme, s'enroule autour de tous les anges à la fois et serre.");

            // Ravaler son familier (carte de la Bête) compte comme une Bouchée avalée : elle relie la Bête et la Gueule.
            ArcanaCard rav = c.Cards["ravaler"];
            rav.Archetype2 = "gober";
            rav.Text = "Avale ton familier : tu récupères les PV qui lui restaient, et c'est une Bouchée avalée. Pioche 2. Mue.";

            // ---------- La Peau Morte (Mue) : une attaque qui suit la Mue ----------
            // Les robots mesuraient la Peau Morte à 36 % : son bagage ne faisait aucun dégât, et le Tri allège déjà le deck entre les combats.
            Bridge(Card(c, Serpent, C1, "mue", "fouet_de_peau", "Fouet de Peau", 1, A, Aim.Enemy,
                "{0} dégâts. Encore {1} si tu as Mué une carte ce tour.",
                Dmg(7), new Fx { Op = Op.Damage, Amount = 7, Sel = Sel.Target, IfExhausted = true }),
                null, "Le serpent fait claquer sa vieille peau comme une lanière ; l'ange reçoit le coup avec la forme exacte du serpent.");

            // ---------- Le Rodage : une carte par classe ----------
            ArcanaCard r1 = Bridge(Card(c, Crapaud, C1, "carapace", "vieux_reflexe", "Vieux Réflexe", 1, P, Aim.None,
                "{0} Armure. Rodage : s'améliore toute seule après 4 utilisations.",
                Arm(8)),
                null, "Le crapaud rentre la tête dans les épaules sans même regarder le coup venir : il l'a fait mille fois.");
            ArcanaCard r2 = Bridge(Card(c, Rat, C1, "enchainement", "pas_de_cote", "Pas de Côté", 1, P, Aim.None,
                "{0} Armure. Pioche 1. Rodage : coûte 0 après 4 utilisations.",
                Arm(5), Draw(1)),
                null, "Le rat fait un pas de côté, les mains dans les poches ; le poing de l'ange passe à un cheveu.");
            r2.UpCost = true;
            ArcanaCard r3 = Bridge(Card(c, Hibou, C1, "benediction", "psaume_par_coeur", "Psaume par Cœur", 1, P, Aim.Ally,
                "Un héros gagne {0} Armure et pioche 1. Rodage : s'améliore toute seule après 4 utilisations.",
                Arm(5, Sel.Target), Draw(1, Sel.Target)),
                null, "Le hibou récite les yeux fermés, une aile sur le cœur ; le livre est resté fermé sur le pupitre.");
            ArcanaCard r4 = Bridge(Card(c, Serpent, C1, "brulure", "langue_fourchue", "Langue Fourchue", 1, A, Aim.Enemy,
                "{0} dégâts. {1} Brûlures. Rodage : s'améliore toute seule après 4 utilisations.",
                Dmg(5), Put(Suit.Baton, 2)),
                null, "Le serpent darde une langue à deux pointes ; chacune laisse une petite marque rouge sur l'ange.");
            r1.BreakIn = r2.BreakIn = r3.BreakIn = r4.BreakIn = BreakInUses;

            // ---------- Deux cartes isolées ----------
            ArcanaCard knife = Bridge(Card(c, Rat, R, "enchainement", "couteau_plante", "Couteau Planté", 1, P, Aim.Enemy,
                "Plante ton couteau dans un ange : chaque autre carte que TU joues lui inflige {0} dégâts. S'il tombe, le couteau revient dans ta main. Mue.",
                new Fx { Op = Op.Knife, Amount = 2 }),
                null, "Le rat laisse son couteau planté dans le dos d'un ange et s'en va en sifflotant ; le manche tremble encore.");
            knife.Exhaust = true;
            ArcanaCard skin = Bridge(Card(c, Crapaud, PC, "riposte", "peau_de_crapaud", "Peau de Crapaud", 0, P, Aim.None,
                "Injouable. Veille. Tant qu'elle est dans ta main : chaque ange qui te frappe perd 4 PV, et le premier coup de chaque tour te donne 1 Force.",
                new Fx[0]),
                null, "Le crapaud ne bouge pas ; l'ange qui vient de le frapper regarde sa main couverte de cloques.");
            skin.Unplayable = true; skin.Retain = true; skin.HandThorns = 4;
        }
    }
}
