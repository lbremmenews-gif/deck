namespace Deck.Rules.Arcana
{
    /// Les cartes pont neuves (17, plus Faux Billet qui reste une carte de Saisie) (Docs/RECHERCHE_CARTES_SUITE.md, section 4 bis) : chacune porte deux styles de sa classe.
    /// Avec les 14 cartes pont déjà existantes, chaque paire de styles d'une même classe a au moins une carte qui la relie.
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
            // ---------- Crapaud : Rocher (carapace), Scie (entaille), Oursin (riposte), Forge ----------
            Bridge(Card(c, Crapaud, PC, "carapace", "carapace_tranchante", "Carapace Tranchante", 1, P, Aim.Enemy,
                "{0} Armure. Puis 1 Entaille sur la cible par tranche de 5 Armure que tu as.",
                Arm(6), new Fx { Op = Op.Mark, Suit = Suit.Epee, Amount = 0, Scale = Scale.Armor, Per = 1, Div = 5, NoUp = true }),
                "entaille", "Le crapaud se roule en boule ; les arêtes de sa carapace accrochent l'ange au passage.");
            Bridge(Power(c, Crapaud, PC, "riposte", "verrues_tranchantes", "Verrues Tranchantes", 1,
                "Chaque fois qu'un ange te frappe (même paré), il reçoit {p} Entailles.", PassiveKind.HitGash, 2, true),
                "entaille", "Le crapaud tend le dos ; ses verrues sont devenues de petites lames, et le poing de l'ange en revient griffé.");
            Bridge(Power(c, Crapaud, R, "riposte", "rancune_forgee", "Rancune Forgée", 1,
                "Chaque fois qu'un ange te blesse : Forge {p}.", PassiveKind.HurtForge, 2),
                "forge", "Le crapaud, une bosse sur le crâne, tape sur l'enclume à chaque coup qu'il reçoit.");

            // ---------- Rat : Pluie (babioles), Bonneteau (enchainement), Saisie (gage), Double ----------
            Bridge(Power(c, Rat, PC, "babioles", "menue_monnaie", "Menue Monnaie", 1,
                "Chaque Babiole qui touche un ange lui pose aussi {p} Gages.", PassiveKind.BabioleGage, 2),
                "gage", "Le rat jette des piécettes une à une ; chacune reste collée au front de l'ange comme une étiquette.");
            Bridge(Card(c, Rat, PC, "gage", "ardoise", "Ardoise", 1, A, Aim.Enemy,
                "{0} dégâts. 3 Gages par Attaque déjà jouée ce tour.",
                Dmg(4), new Fx { Op = Op.Mark, Suit = Suit.Denier, Amount = 0, Scale = Scale.AttacksPlayed, Per = 3, NoUp = true }),
                "enchainement", "Le rat tient une ardoise couverte de bâtons à la craie ; il en ajoute un à chaque coup.");
            Bridge(Card(c, Rat, PC, "double", "tour_de_main", "Tour de Main", 1, P, Aim.None,
                "Pioche 2. Copie une carte de ta main (ni une copie, ni une carte qui copie) : la copie coûte 0 et disparaît à la fin du tour.",
                Draw(2), F(Op.CopyPick)),
                "enchainement", "Le rat fait passer une carte d'une patte à l'autre ; elle arrive en deux exemplaires.");
            ArcanaCard fb = Bridge(Card(c, Rat, R, "gage", "faux_billet", "Faux Billet", 1, P, Aim.Enemy,
                "Double le Gage de la cible. Mue.",
                new Fx { Op = Op.DoubleMark, Suit = Suit.Denier }),
                // Mesuré : avec un second style « double », Le Double perdait 3,6 points (le billet diluait ses paquets). Carte de Saisie seule.
                null, "Le rat glisse un billet sous la plume d'un ange ; le billet a l'air vrai, sauf qu'il porte le portrait du rat.");
            fb.Exhaust = true;

            // ---------- Hibou : Clair-Obscur (formes), Longue Nuit (veille), Confessionnal (aveu), Cierges, Berger (benediction) ----------
            Bridge(Card(c, Hibou, PC, "veille", "nuit_gardee", "Nuit Gardée", 1, P, Aim.Ally,
                "Veille. Un héros gagne {0} Armure, +3 par tour passé dans ta main.",
                new Fx { Op = Op.Armor, Amount = 5, Sel = Sel.Target, Scale = Scale.Kept, Per = 3 }),
                "formes", "Le hibou, moitié blanc moitié noir, monte la garde toute la nuit devant un allié endormi.").Retain = true;
            Bridge(Card(c, Hibou, PC, "aveu", "ombre_de_l_aveu", "Ombre de l'Aveu", 1, A, Aim.Enemy,
                "{0} Aveux. En Ombre : 3 dégâts par Aveu sur la cible.",
                Put(Suit.Coupe, 2), InShadow(DmgS(0, Scale.MarkOnTarget, 3, Suit.Coupe))),
                "formes", "L'ombre du hibou se penche sur l'ange et lui parle à l'oreille ; l'ange baisse les yeux.");
            Bridge(Card(c, Hibou, PC, "cierges", "meche_noire", "Mèche Noire", 1, P, Aim.None,
                "Allume un cierge blanc. En Ombre : allume aussi un cierge rouge.",
                Light(1), InShadow(Light(0))),
                "formes", "Le hibou noir allume un cierge à une mèche noire ; la flamme est blanche.");
            Bridge(Card(c, Hibou, PC, "cierges", "cire_de_confession", "Cire de Confession", 1, P, Aim.None,
                "Allume un cierge rouge. {1} Aveu sur TOUS les anges.",
                Light(0), Put(Suit.Coupe, 1, Sel.AllEnemies)),
                "aveu", "Le hibou fait couler la cire d'un cierge rouge sur un registre ; chaque goutte tombe sur un nom.");
            Bridge(Card(c, Hibou, PC, "aveu", "penitence_partagee", "Pénitence Partagée", 1, P, Aim.Enemy,
                "{0} Aveux sur la cible. Le héros le plus blessé pioche 1.",
                Put(Suit.Coupe, 2), Draw(1, Sel.MostWounded)),
                "benediction", "Le hibou écoute un ange à genoux, une aile posée sur l'épaule d'un allié blessé.");
            Bridge(Card(c, Hibou, R, "cierges", "cierge_offert", "Cierge Offert", 1, P, Aim.Other,
                "Allume un cierge blanc. Un allié gagne 1 énergie.",
                Light(1), F(Op.Energy, 1)),
                "benediction", "Le hibou tend un cierge allumé à un allié, flamme en avant, comme on passe un relais.").Accord = true;

            // ---------- Serpent : Four (brulure), Peau Morte (mue), Sang, Bête (familier), Grand Feu (alambic) ----------
            Bridge(Card(c, Serpent, PC, "sang", "sang_brulant", "Sang Brûlant", 0, P, Aim.Enemy,
                "Perds 2 PV. {1} Brûlures.",
                F(Op.LoseHp, 2, Sel.Self), Put(Suit.Baton, 5)),
                "brulure", "Le serpent crache une goutte de son sang ; elle prend feu avant de toucher l'ange.");
            Bridge(Card(c, Serpent, PC, "familier", "venin_de_nichee", "Venin de Nichée", 1, A, Aim.Enemy,
                "Ton familier mord la cible, puis elle reçoit {1} Brûlures. Si tu n'en as pas : invoque une Couleuvre.",
                Bite(1, "couleuvre"), Put(Suit.Baton, 3)),
                "brulure", "Une petite couleuvre aux crochets rougis mord la cheville de l'ange ; la morsure fume.");
            Bridge(Card(c, Serpent, PC, "mue", "mue_sanglante", "Mue Sanglante", 0, P, Aim.None,
                "Perds 2 PV. Mue une carte de ta main. Pioche 2.",
                F(Op.LoseHp, 2, Sel.Self), F(Op.ExhaustPick, 1), Draw(2)),
                "sang", "Le serpent arrache sa vieille peau d'un coup ; elle est tachée de rouge par endroits.");
            ArcanaCard spf = Bridge(Card(c, Serpent, PC, "sang", "sang_pour_feu", "Sang pour Feu", 0, P, Aim.None,
                "Perds 3 PV. Gagne 2 énergie. Pioche 1. Mue.",
                F(Op.LoseHp, 3, Sel.Self), F(Op.Energy, 2, Sel.Self), Draw(1)),
                "alambic", "Le serpent laisse couler quelques gouttes de sang dans le foyer de l'alambic ; les flammes doublent.");
            spf.Exhaust = true;
            Bridge(Card(c, Serpent, R, "familier", "gaver", "Gaver", -1, A, Aim.Enemy,
                "Coûte X. Ton familier gagne {0} PV, puis mord X fois. Si tu n'en as pas : invoque une Couleuvre, qui mord X fois.",
                Feed(4, 0, "couleuvre"), new Fx { Op = Op.Bite, Amount = 1, X = true, CardId = "couleuvre", NoUp = true }),
                "alambic", "Le serpent verse une louche fumante dans la gueule de son familier, qui gonfle à vue d'œil.");
        }
    }
}
