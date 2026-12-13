namespace Deck.Rules.Arcana
{
    /// Les cartes pont : chacune porte deux styles de sa classe (elle compte pour la Maîtrise des deux et sort dans les paquets des deux).
    /// Refonte du 10 décembre : trois styles par héros, et chaque paire de styles d'une même classe a au moins une carte qui la relie.
    public static partial class ArcanaContent
    {
        private static ArcanaCard Bridge(ArcanaCard d, string second, string scene)
        {
            d.Archetype2 = second;
            d.Scene = scene;
            return d;
        }

        private static void BridgeCards(ArcanaCatalog c)
        {
            // ---------- Crapaud : Le Rocher (carapace), La Scie (entaille), La Forge ----------
            Bridge(Card(c, Crapaud, PC, "carapace", "carapace_tranchante", "Carapace Tranchante", 1, P, Aim.Enemy,
                "{0} Armure. Puis 1 Entaille sur la cible par 5 Armure que tu as.",
                Arm(6), new Fx { Op = Op.Mark, Suit = Suit.Epee, Amount = 0, Scale = Scale.Armor, Per = 1, Div = 5, NoUp = true }),
                "entaille", "Le crapaud se roule en boule ; les arêtes de sa carapace accrochent l'ange au passage.");
            Bridge(Power(c, Crapaud, PC, "carapace", "verrues_tranchantes", "Verrues Tranchantes", 1,
                "Chaque ange qui te frappe, même paré, reçoit {p} Entailles.", PassiveKind.HitGash, 2, true),
                "entaille", "Le crapaud tend le dos ; ses verrues sont devenues de petites lames, et le poing de l'ange en revient griffé.");
            Bridge(Power(c, Crapaud, R, "forge", "rancune_forgee", "Rancune Forgée", 1,
                "Chaque fois qu'un ange te blesse : Forge {p}.", PassiveKind.HurtForge, 2),
                "carapace", "Le crapaud, une bosse sur le crâne, tape sur l'enclume à chaque coup qu'il reçoit.");

            // ---------- Rat : La Pluie (babioles), Le Bonneteau (enchainement), La Saisie (gage) ----------
            Bridge(Power(c, Rat, PC, "babioles", "menue_monnaie", "Menue Monnaie", 1,
                "Chaque Babiole qui touche un ange lui pose aussi {p} Gages.", PassiveKind.BabioleGage, 2),
                "gage", "Le rat jette des piécettes une à une ; chacune reste collée au front de l'ange comme une étiquette.");
            Bridge(Card(c, Rat, PC, "gage", "ardoise", "Ardoise", 1, A, Aim.Enemy,
                "{0} dégâts, puis 3 Gages par carte jouée avant elle ce tour.",
                Dmg(4), new Fx { Op = Op.Mark, Suit = Suit.Denier, Amount = 0, Scale = Scale.CardsPlayed, Per = 3, NoUp = true }),
                "enchainement", "Le rat tient une ardoise couverte de bâtons à la craie ; il en ajoute un à chaque coup.");
            Bridge(Card(c, Rat, PC, "enchainement", "tour_de_main", "Tour de Main", 1, P, Aim.None,
                "Pioche {0}, puis fais une Copie d'une carte de ta main.",
                Draw(2), F(Op.CopyPick)),
                "babioles", "Le rat fait passer une carte d'une patte à l'autre ; elle arrive en deux exemplaires.");
            ArcanaCard fb = Bridge(Card(c, Rat, R, "gage", "faux_billet", "Faux Billet", 1, P, Aim.Enemy,
                "Double le Gage de la cible. Mue.",
                new Fx { Op = Op.DoubleMark, Suit = Suit.Denier }),
                null, "Le rat glisse un billet sous la plume d'un ange ; le billet a l'air vrai, sauf qu'il porte le portrait du rat.");
            fb.Exhaust = true; fb.UpCost = false; fb.UpKeep = true;

            // ---------- Hibou : Clair-Obscur (formes), La Longue Nuit (veille), Le Berger (benediction) ----------
            Bridge(Card(c, Hibou, PC, "veille", "nuit_gardee", "Nuit Gardée", 1, P, Aim.Ally,
                "Veille. Un héros gagne {0} Armure, +3 par tour passé dans ta main.",
                new Fx { Op = Op.Armor, Amount = 5, Sel = Sel.Target, Scale = Scale.Kept, Per = 3 }),
                "formes", "Le hibou, moitié blanc moitié noir, monte la garde toute la nuit devant un allié endormi.").Retain = true;
            Bridge(Card(c, Hibou, PC, "benediction", "ombre_de_l_aveu", "Ombre de l'Aveu", 1, A, Aim.Enemy,
                "{0} Aveux. En Ombre : 3 dégâts par Aveu sur la cible.",
                Put(Suit.Coupe, 2), InShadow(DmgS(0, Scale.MarkOnTarget, 3, Suit.Coupe))),
                "formes", "L'ombre du hibou se penche sur l'ange et lui parle à l'oreille ; l'ange baisse les yeux.");
            Bridge(Card(c, Hibou, PC, "formes", "meche_noire", "Mèche Noire", 1, P, Aim.None,
                "Passe en Ombre, puis {1} Armure.",
                Form(1), Arm(8)),
                null, "Le hibou noir allume un cierge à une mèche noire ; la flamme est blanche.");
            ArcanaCard cire = Bridge(Card(c, Hibou, PC, "benediction", "cire_de_confession", "Cire de Confession", 1, P, Aim.Enemy,
                "Veille. {0} Aveux, +1 par tour passé dans ta main.",
                new Fx { Op = Op.Mark, Suit = Suit.Coupe, Amount = 2, Scale = Scale.Kept, Per = 1 }),
                "veille", "Le hibou fait couler la cire d'un cierge rouge sur un registre ; chaque goutte tombe sur un nom.");
            cire.Retain = true;
            Bridge(Card(c, Hibou, PC, "benediction", "penitence_partagee", "Pénitence Partagée", 1, P, Aim.Enemy,
                "{0} Aveux. Le héros le plus blessé pioche 1.",
                Put(Suit.Coupe, 3), Fixed(Draw(1, Sel.MostWounded))),
                null, "Le hibou écoute un ange à genoux, une aile posée sur l'épaule d'un allié blessé.");
            ArcanaCard co = Bridge(Card(c, Hibou, R, "benediction", "cierge_offert", "Cierge Offert", 1, P, Aim.Other,
                "Veille. Un allié gagne {0} Force pour ce tour, +2 par tour passé dans ta main.",
                new Fx { Op = Op.TempForce, Amount = 3, Scale = Scale.Kept, Per = 2 }),
                "veille", "Le hibou tend un cierge allumé à un allié, flamme en avant, comme on passe un relais.");
            co.Accord = true; co.Retain = true;

            // ---------- Serpent : Le Four (brulure), La Bête (familier), La Peau Morte (mue) ----------
            Bridge(Card(c, Serpent, PC, "mue", "sang_brulant", "Sang Brûlant", 0, P, Aim.Enemy,
                "Perds 2 PV. {1} Brûlures.",
                F(Op.LoseHp, 2, Sel.Self), Put(Suit.Baton, 5)),
                "brulure", "Le serpent crache une goutte de son sang ; elle prend feu avant de toucher l'ange.");
            Bridge(Card(c, Serpent, PC, "familier", "venin_de_nichee", "Venin de Nichée", 1, A, Aim.Enemy,
                "Ton familier mord la cible, puis {1} Brûlures. Sans familier : invoque une Couleuvre.",
                Bite(1, "couleuvre"), Put(Suit.Baton, 3)),
                "brulure", "Une petite couleuvre aux crochets rougis mord la cheville de l'ange ; la morsure fume.");
            Bridge(Card(c, Serpent, PC, "mue", "mue_sanglante", "Mue Sanglante", 0, P, Aim.None,
                "Perds 2 PV. Mue une carte de ta main. Pioche {2}.",
                F(Op.LoseHp, 2, Sel.Self), F(Op.ExhaustPick, 1), Draw(2)),
                null, "Le serpent arrache sa vieille peau d'un coup ; elle est tachée de rouge par endroits.");
            ArcanaCard spf = Bridge(Card(c, Serpent, PC, "mue", "sang_pour_feu", "Sang pour Feu", 0, P, Aim.None,
                "Perds 3 PV. Gagne 2 énergie. Mue.",
                F(Op.LoseHp, 3, Sel.Self), Fixed(F(Op.Energy, 2, Sel.Self))),
                "brulure", "Le serpent laisse couler quelques gouttes de sang dans le foyer de l'alambic ; les flammes doublent.");
            spf.Exhaust = true; spf.UpKeep = true;
            Bridge(Card(c, Serpent, R, "familier", "gaver", "Gaver", -1, A, Aim.Enemy,
                "Coûte X. Ton familier gagne {0} PV, puis mord X fois. Sans familier : invoque une Couleuvre, qui mord X fois.",
                Feed(4, 0, "couleuvre"), new Fx { Op = Op.Bite, Amount = 1, X = true, CardId = "couleuvre", NoUp = true }),
                "brulure", "Le serpent verse une louche fumante dans la gueule de son familier, qui gonfle à vue d'œil.");
        }
    }
}
