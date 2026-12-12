using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Le Conseil de fin de chapitre et les Atouts (cartes sans classe données par vote).
    public class CouncilTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();
        private static readonly string[] Classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        // ---------------------------------------------------------------- les Atouts, en combat

        private static ArcanaCombat Fight(int heroes = 4, string encounter = "marge")
        {
            var k = new ArcanaCombat(Cat, new Rng(42));
            for (int i = 0; i < heroes; i++) k.AddHero(HeroLoadout.Starter(Cat, Classes[i]));
            k.Start(encounter);
            return k;
        }

        private static int Give(ArcanaCombat k, int hero, string cardId, bool trapped = false)
        {
            HeroUnit h = k.Hero(hero);
            h.Hand.Add(new CardInst { Def = Cat.Cards[cardId], Trapped = trapped });
            return h.Hand.Count - 1;
        }

        [Fact]
        public void Les_Atouts_sont_sans_classe_et_jamais_proposes_en_souvenir()
        {
            Assert.True(Cat.Atouts.Count >= 12);
            foreach (string id in Cat.Atouts)
            {
                ArcanaCard d = Cat.Cards[id];
                Assert.Equal(Rarity.Atout, d.Rarity);
                Assert.Equal(ArcanaContent.AtoutClass, d.ClassId);
                Assert.False(string.IsNullOrEmpty(d.Scene), id + " : pas de scène pour l'illustration");
                Assert.DoesNotContain("{", ArcanaText.Describe(Cat, d));
                foreach (HeroClass h in Cat.Classes.Values) Assert.DoesNotContain(id, h.Loot);
            }
        }

        [Fact]
        public void La_Braise_passe_a_l_allie_choisi_et_brule_celui_qui_la_garde()
        {
            ArcanaCombat k = Fight();
            int i = Give(k, 0, "atout_braise");
            CardInst braise = k.Hero(0).Hand[i];
            int[] foes = k.AliveFoes.Select(f => f.Hp).ToArray();
            Assert.True(k.Play(0, i, 1));
            Assert.All(k.AliveFoes.Select((f, n) => foes[n] - f.Hp), d => Assert.Equal(7, d));
            Assert.Contains(braise, k.Hero(1).Hand);
            // le deuxième la joue et la renvoie au premier, qui ne peut plus la jouer ce tour
            Assert.True(k.Play(1, k.Hero(1).Hand.IndexOf(braise), 0));
            Assert.Contains(braise, k.Hero(0).Hand);
            Assert.False(k.CanPlay(0, k.Hero(0).Hand.IndexOf(braise), 2));
            int hp = k.Hero(0).Hp;
            int armor = k.Hero(0).Armor;
            for (int h = 0; h < 4; h++) k.EndTurn(h);
            Assert.True(k.Hero(0).Hp <= hp - 7, "celui qui tient la Braise à la fin du tour perd 7 PV");
        }

        [Fact]
        public void Le_Signal_pose_les_quatre_Marques_d_un_coup()
        {
            // L'Assaut général est retiré (8 décembre) : Le Signal pose les quatre Marques sur un ange, rien d'autre ne se déclenche.
            ArcanaCombat k = Fight();
            FoeUnit f = k.AliveFoes.First();
            int[] marks = (int[])f.Marks.Clone();
            int before = k.GrandArcanes;
            Assert.True(k.Play(0, Give(k, 0, "signal"), f.Id));
            Assert.Equal(before, k.GrandArcanes);
            if (f.Alive) for (int s = 0; s < 4; s++) Assert.True(f.Marks[s] > marks[s], "Marque " + s + " pas posée");
            Assert.Equal(4, k.StatusesOf(f).Count(x => x.Id == "entaille" || x.Id == "brulure" || x.Id == "aveu" || x.Id == "gage"));
        }

        [Fact]
        public void Les_Vases_communicants_echangent_les_PV()
        {
            ArcanaCombat k = Fight();
            k.Hero(0).Hp = 50; k.Hero(1).Hp = 9;
            Assert.True(k.Play(0, Give(k, 0, "vases"), 1));
            Assert.Equal(9, k.Hero(0).Hp);
            Assert.Equal(Math.Min(50, k.Hero(1).MaxHp), k.Hero(1).Hp);
        }

        /// Retour de Loïc du 11 décembre : « la carte Les Vases communicants n'a pas fonctionné quand je l'ai lancée ».
        /// Une carte jouée deux fois (Déjà-vu des Backrooms, Bis !, Le Bateleur, la relique du premier coup) échangeait les PV, puis les rééchangeait : rien.
        [Theory]
        [InlineData("deja_vu")]
        [InlineData("bis")]
        [InlineData("bateleur")]
        public void Les_Vases_communicants_jouee_deux_fois_echangent_quand_meme(string why)
        {
            ArcanaCombat k = Fight();
            HeroUnit h = k.Hero(0);
            h.Hp = 50; k.Hero(1).Hp = 9;
            if (why == "deja_vu") h.DejaVu = 1;
            else if (why == "bis") h.EchoNext = 1;
            else h.Powers[PassiveKind.FirstCardTwice] = 1;
            Assert.True(k.Play(0, Give(k, 0, "vases"), 1));
            Assert.Equal(9, h.Hp);
            Assert.Equal(Math.Min(50, k.Hero(1).MaxHp), k.Hero(1).Hp);
        }

        [Fact]
        public void Le_Bouc_emissaire_encaisse_pour_toute_la_table()
        {
            ArcanaCombat k = Fight();
            Assert.True(k.Play(0, Give(k, 0, "bouc"), 2));
            Assert.Equal(14, k.Hero(2).Armor);
            Assert.True(k.Hero(2).Taunt);
            foreach (HeroUnit h in k.Heroes) Assert.Same(k.Hero(2), k.Guardian(h));
        }

        [Fact]
        public void Le_Pot_commun_monte_tout_le_monde_a_la_meilleure_Armure()
        {
            ArcanaCombat k = Fight();
            k.Hero(0).Armor = 17; k.Hero(1).Armor = 3;
            Assert.True(k.Play(2, Give(k, 2, "pot_commun")));
            Assert.All(k.Heroes, h => Assert.Equal(17, h.Armor));
        }

        [Fact]
        public void Temps_mort_les_anges_ne_jouent_pas()
        {
            ArcanaCombat k = Fight();
            Assert.True(k.Play(0, Give(k, 0, "temps_mort")));
            int[] hp = k.Heroes.Select(h => h.Hp).ToArray();
            for (int h = 0; h < 4; h++) k.EndTurn(h);
            Assert.Equal(hp, k.Heroes.Select(h => h.Hp).ToArray());
        }

        [Fact]
        public void A_toi_de_jouer_donne_toute_son_energie()
        {
            ArcanaCombat k = Fight();
            int mine = k.Hero(0).Energy, his = k.Hero(3).Energy, hand = k.Hero(3).Hand.Count;
            Assert.True(k.Play(0, Give(k, 0, "a_toi"), 3));
            Assert.Equal(0, k.Hero(0).Energy);
            Assert.Equal(his + mine, k.Hero(3).Energy);
            Assert.Equal(hand + 1, k.Hero(3).Hand.Count);
        }

        [Fact]
        public void Coup_de_theatre_chacun_refait_sa_main()
        {
            ArcanaCombat k = Fight();
            List<CardInst> before = k.Hero(1).Hand.ToList();
            int n = before.Count;
            Assert.True(k.Play(0, Give(k, 0, "coup_de_theatre")));
            Assert.Equal(n, k.Hero(1).Hand.Count);
            Assert.True(before.Any(c => !k.Hero(1).Hand.Contains(c)) || k.Hero(1).Draw.Count == 0);
        }

        [Fact]
        public void L_Unisson_grossit_avec_les_cartes_de_toute_la_table()
        {
            ArcanaCombat k = Fight();
            FoeUnit f = k.AliveFoes.OrderByDescending(x => x.Hp).First();
            k.Play(1, 0, f.Id); k.Play(2, 0, f.Id);
            int played = k.PlayedThisRound.Count;
            int hp = f.Hp;
            Assert.True(k.Play(0, Give(k, 0, "unisson"), f.Id));
            // la carte elle-même compte : elle est déjà sur la table quand ses dégâts tombent
            Assert.Equal(4 + 3 * (played + 1), hp - f.Hp - 0 + f.Armor * 0);
        }

        [Fact]
        public void L_Oeil_de_la_Taupe_ouvre_une_main_a_toute_la_table()
        {
            ArcanaCombat k = Fight();
            Assert.Null(k.ViewFor(0).Heroes[2].Hand);
            Assert.True(k.Play(0, Give(k, 0, "oeil_taupe"), 2));
            Assert.True(k.Hero(2).Open);
            Assert.NotNull(k.ViewFor(0).Heroes[2].Hand);
            Assert.Equal(k.Hero(2).Hand.Count, k.ViewFor(3).Heroes[2].Hand.Count);
            Assert.Null(k.ViewFor(0).Heroes[1].Hand);
        }

        [Fact]
        public void Un_Atout_piege_ne_fait_rien_la_premiere_fois_et_blesse_la_table()
        {
            ArcanaCombat k = Fight();
            int i = Give(k, 0, "banquet", trapped: true);
            CardInst card = k.Hero(0).Hand[i];
            int[] hp = k.Heroes.Select(h => h.Hp).ToArray();
            int[] hands = k.Heroes.Select(h => h.Hand.Count).ToArray();
            Assert.True(k.Play(0, i));
            for (int h = 0; h < 4; h++) Assert.Equal(hp[h] - Cat.Balance.TrapHpLoss, k.Hero(h).Hp);
            Assert.Equal(hands[1], k.Hero(1).Hand.Count);          // pas de pioche : l'effet n'a pas eu lieu
            Assert.False(card.Trapped);
            Assert.Contains(card, k.Hero(0).Discard);               // elle revient, saine
            Assert.Equal(1, k.TrapsSprung);
        }

        [Fact]
        public void Le_piege_ne_fait_tomber_personne()
        {
            ArcanaCombat k = Fight();
            k.Hero(2).Hp = 3;
            Assert.True(k.Play(0, Give(k, 0, "tribut", trapped: true)));
            Assert.Equal(1, k.Hero(2).Hp);
            Assert.True(k.Hero(2).Alive);
        }

        // ---------------------------------------------------------------- le Conseil, dans le déroulé

        private static ArcanaGame NewGame(ulong seed, FlowOptions opt = null, int players = 4, int possessed = 1)
        {
            var g = new ArcanaGame(ArcanaContent.Build(), seed, opt ?? FlowOptions.Short()) { ForcedPossessed = possessed };
            for (int i = 0; i < players; i++) g.AddPlayer(Classes[i], "J" + (i + 1));
            g.Start();
            g.AutoBags();
            return g;
        }

        private static bool Do(ArcanaGame g, int seat, int a = -1, int b = -1, int c = -1) => g.Apply(FlowIntent.Of(seat, IntentKind.Council, a, b, c));

        private static void Bilan(ArcanaGame g) { for (int i = 0; i < g.Run.Party.Count; i++) Assert.True(Do(g, i, 0)); }

        /// Tout le monde vote pour « who » (et « who » vote pour « other »).
        private static void VoteAll(ArcanaGame g, int who, int other)
        {
            for (int i = 0; i < g.Run.Party.Count; i++) Assert.True(Do(g, i, i == who ? other : who), "vote de J" + (i + 1));
        }

        [Fact]
        public void Le_Conseil_enchaine_ses_cinq_temps_puis_ouvre_l_hotel()
        {
            ArcanaGame g = NewGame(5);
            g.ForceCouncil();
            Assert.Equal(FlowPhase.Council, g.Phase);
            FlowView v = g.ViewFor(0);
            Assert.Equal(0, v.council.stage);
            Assert.Equal(3, v.council.titles.Count);
            Assert.Equal(4, v.council.rows.Count);
            Assert.Equal(2, v.council.atouts.Count);
            Assert.True(v.voiceChat);
            Assert.False(string.IsNullOrEmpty(v.council.rules));

            Bilan(g);
            Assert.Equal(1, g.ViewFor(0).council.stage);
            Assert.False(Do(g, 0, 0), "on ne vote pas pour soi");
            VoteAll(g, 2, 0);
            Assert.Equal(2, g.Chief);
            Assert.Equal(2, g.ViewFor(3).council.stage);

            string first = g.CouncilAtouts[0].Def.Id, second = g.CouncilAtouts[1].Def.Id;
            VoteAll(g, 0, 3);
            Assert.Contains(g.Run.Party[0].Deck, c => c.Def.Id == first);
            Assert.False(Do(g, 1, 0), "personne ne reçoit deux Atouts au même Conseil");
            VoteAll(g, 3, 1);
            Assert.Contains(g.Run.Party[3].Deck, c => c.Def.Id == second);

            v = g.ViewFor(1);
            Assert.Equal(3, v.council.stage);
            Assert.Equal(4, v.council.decks.Count);
            Assert.False(v.council.iAct);
            Assert.True(g.ViewFor(2).council.iAct);
            Assert.False(Do(g, 1, -1), "seul le Chef réquisitionne");
            // le Chef prend l'Atout qui vient d'être donné à J1 et le passe à J2
            int idx = g.Run.Party[0].Deck.FindIndex(c => c.Def.Id == first);
            Assert.False(Do(g, 2, 0, idx, 2), "jamais pour lui");
            Assert.False(Do(g, 2, 2, 0, 1), "jamais dans son propre deck");
            Assert.True(Do(g, 2, 0, idx, 1));
            Assert.DoesNotContain(g.Run.Party[0].Deck, c => c.Def.Id == first);
            Assert.Contains(g.Run.Party[1].Deck, c => c.Def.Id == first);

            Assert.Equal(4, g.ViewFor(0).council.stage);
            int dime = g.Run.Dime;
            Assert.True(Do(g, 0, 1)); Assert.True(Do(g, 2, 1)); Assert.True(Do(g, 1, -1)); Assert.True(Do(g, 3, -1));
            Assert.Equal(1, g.Watched);
            Assert.Equal(dime, g.Run.Dime);          // J2 est le possédé : la table le surveille, il ne touche rien
            Assert.Equal(FlowPhase.Hotel, g.Phase);
            v = g.ViewFor(3);
            Assert.Equal(2, v.chief); Assert.Equal(1, v.watched);
            Assert.True(v.seats[2].chief); Assert.True(v.seats[1].watched);
            Assert.Equal("Le Conseil", v.notice.title);
            Assert.Contains(v.notice.lines, l => l.Contains("Réquisition"));
        }

        [Fact]
        public void Le_Tire_au_flanc_ne_peut_pas_etre_elu_Chef()
        {
            ArcanaGame g = NewGame(8);
            // un combat où J4 laisse toute son énergie sur la table à chaque tour
            var rng = new Rng(3);
            int guard = 0;
            while (g.Phase != FlowPhase.Combat && guard++ < 200)
                for (int s = 0; s < 4; s++) { FlowIntent it = FlowBot.Act(g.ViewFor(s), rng); if (it != null) g.Apply(it); }
            Assert.Equal(FlowPhase.Combat, g.Phase);
            guard = 0;
            while (g.Phase == FlowPhase.Combat && guard++ < 3000)
                for (int s = 0; s < 4 && g.Phase == FlowPhase.Combat; s++)
                {
                    if (s == 3) { g.Apply(FlowIntent.Of(3, IntentKind.EndTurn)); continue; }
                    if (!g.BotStep(s, rng)) { FlowIntent it = FlowBot.Act(g.ViewFor(s), rng); if (it != null) g.Apply(it); }
                }
            Assert.NotEqual(FlowPhase.Over, g.Phase);
            g.ForceCouncil();
            CouncilV c = g.ViewFor(0).council;
            AwardV lazy = c.titles.First(t => t.key == "tire_au_flanc");
            Assert.Equal(3, lazy.player);
            Assert.True(c.rows[3].energyLeft >= ArcanaGame.SlackerEnergy);
            AwardV heavy = c.titles.First(t => t.key == "main_lourde");
            Assert.True(heavy.player >= 0 && heavy.player != 3);
            Bilan(g);
            Assert.False(g.ViewFor(0).council.candidates[3].allowed);
            Assert.False(Do(g, 0, 3));
            Assert.True(Do(g, 0, 1));
        }

        [Fact]
        public void Egalite_au_Conseil_le_Chef_tranche()
        {
            ArcanaGame g = NewGame(13);
            g.ForceCouncil();
            Bilan(g);
            VoteAll(g, 3, 0);                       // J4 est Chef
            // premier Atout : deux voix pour J1, deux voix pour J2 ; le Chef (J4) a voté J2
            Assert.True(Do(g, 1, 0)); Assert.True(Do(g, 2, 0)); Assert.True(Do(g, 0, 1)); Assert.True(Do(g, 3, 1));
            Assert.Equal(1, g.ViewFor(0).council.atoutTo[0]);
            Assert.Contains(g.ViewFor(0).council.lines, l => l.Contains("Le Chef tranche"));
        }

        [Fact]
        public void Le_possede_piege_un_Atout_et_lui_seul_le_sait()
        {
            ArcanaGame g = NewGame(21, possessed: 1);
            g.Run.Dime = 2;
            g.ForceCouncil();
            Bilan(g);
            VoteAll(g, 0, 2);
            Assert.False(g.Apply(FlowIntent.Of(0, IntentKind.CouncilTrap, 0)), "un loyal ne piège rien");
            Assert.True(g.ViewFor(1).council.canTrap);
            Assert.False(g.ViewFor(0).council.canTrap);
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.CouncilTrap, 0)));
            Assert.Equal(1, g.Run.Dime);
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.CouncilTrap, 1)), "il peut déplacer son piège");
            Assert.Equal(1, g.Run.Dime);
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.CouncilTrap, 0)));
            for (int seat = 0; seat < 4; seat++)
            {
                CouncilV c = g.ViewFor(seat).council;
                Assert.Equal(seat == 1 ? 0 : -1, c.trapped);
                Assert.Equal(seat == 1, c.atouts[0].trapped);
                Assert.False(c.atouts[1].trapped);
            }
            g.Drain();
            VoteAll(g, 3, 0);                        // le premier Atout (piégé) va à J4
            CardInst got = g.Run.Party[3].Deck.Last();
            Assert.True(got.Trapped);
            Assert.False(g.Apply(FlowIntent.Of(1, IntentKind.CouncilTrap, 1)), "le piège est parti avec sa carte");
            // rien de public ne parle du piège
            foreach (FlowEvent e in g.Drain()) if (e.vis == 0) Assert.DoesNotContain("pièg", e.text);
            foreach (string l in g.ViewFor(0).council.lines) Assert.DoesNotContain("pièg", l);
            // le deck ouvert pendant la Réquisition ne le montre pas non plus
            VoteAll(g, 2, 0);
            foreach (DeckV d in g.ViewFor(0).council.decks) Assert.DoesNotContain(d.cards, c => c.trapped);
        }

        [Fact]
        public void Sous_surveillance_toute_la_table_voit_sa_main_au_combat_suivant()
        {
            ArcanaGame g = NewGame(34);
            g.ForceCouncil();
            Bilan(g);
            VoteAll(g, 0, 1);
            VoteAll(g, 1, 2);
            VoteAll(g, 2, 3);
            Assert.True(Do(g, 0, -1));               // pas de réquisition
            for (int i = 0; i < 4; i++) Assert.True(Do(g, i, i == 3 ? -1 : 3));
            Assert.Equal(3, g.Watched);
            // on joue jusqu'au prochain combat
            var rng = new Rng(9);
            int guard = 0;
            while (g.Phase != FlowPhase.Combat && g.Phase != FlowPhase.Over && guard++ < 2000)
                for (int s = 0; s < 4; s++)
                {
                    FlowIntent it = FlowBot.Act(g.ViewFor(s), rng);
                    if (it != null && !g.Apply(it) && g.Phase == FlowPhase.Hotel) g.Apply(FlowIntent.Of(s, IntentKind.HotelReady));
                }
            Assert.Equal(FlowPhase.Combat, g.Phase);
            FlowView v = g.ViewFor(0);
            HeroV seen = v.combat.heroes.First(h => h.player == 3);
            Assert.True(seen.open);
            Assert.Equal(seen.handCount, seen.openHand.Count);
            Assert.All(v.combat.heroes.Where(h => h.player != 3), h => { Assert.False(h.open); Assert.Empty(h.openHand); });
        }

        [Fact]
        public void Une_seule_epingle_ne_suffit_pas_et_le_possede_touche_sa_Dime()
        {
            ArcanaGame g = NewGame(55, possessed: 1);
            g.ForceCouncil();
            Bilan(g);
            VoteAll(g, 0, 1); VoteAll(g, 1, 2); VoteAll(g, 2, 3);
            Assert.True(Do(g, 0, -1));
            int dime = g.Run.Dime, gauge = g.Run.DimeGauge;
            g.Drain();
            Assert.True(Do(g, 0, 3)); Assert.True(Do(g, 1, -1)); Assert.True(Do(g, 2, -1)); Assert.True(Do(g, 3, -1));
            Assert.Equal(-1, g.Watched);
            Assert.Equal(dime + Cat.Balance.CouncilDime, g.Run.Dime);
            Assert.Equal(gauge, g.Run.DimeGauge);    // la jauge publique ne bouge pas : rien ne trahit le possédé
            foreach (FlowEvent e in g.Drain()) if (e.key == "conseil_dime") { Assert.Equal(1, e.vis); Assert.Equal(1, e.forPlayer); }
        }

        [Fact]
        public void Le_Chef_tranche_une_egalite_sur_le_chemin()
        {
            for (ulong seed = 1; seed < 40; seed++)
            {
                ArcanaGame g = NewGame(seed);
                if (g.ViewFor(0).map.options.Count < 2) continue;
                g.ForceCouncil();
                Bilan(g);
                VoteAll(g, 2, 0);
                VoteAll(g, 0, 1); VoteAll(g, 1, 3);
                Do(g, 2, -1);
                for (int i = 0; i < 4; i++) Do(g, i, -1);
                // l'hôtel, l'épreuve, la veillée, le tribunal : les robots s'en chargent, jusqu'à la carte du chapitre suivant
                var rng = new Rng(seed);
                int guard = 0;
                while (g.Phase != FlowPhase.Map && g.Phase != FlowPhase.Over && guard++ < 3000)
                    for (int s = 0; s < 4; s++)
                    {
                        FlowIntent it = FlowBot.Act(g.ViewFor(s), rng);
                        if (it != null && !g.Apply(it) && g.Phase == FlowPhase.Hotel) g.Apply(FlowIntent.Of(s, IntentKind.HotelReady));
                    }
                if (g.Phase != FlowPhase.Map || g.ViewFor(0).map.options.Count < 2) continue;
                Assert.Equal(2, g.Chief);
                List<int> opts = g.ViewFor(0).map.options;
                g.Drain();
                // deux voix contre deux : le Chef (J3) a voté la seconde étape
                g.Apply(FlowIntent.Of(0, IntentKind.VotePath, 0)); g.Apply(FlowIntent.Of(1, IntentKind.VotePath, 0));
                g.Apply(FlowIntent.Of(2, IntentKind.VotePath, 1)); g.Apply(FlowIntent.Of(3, IntentKind.VotePath, 1));
                Assert.Equal(opts[1], g.Current);
                Assert.Contains(g.Drain(), e => e.text.Contains("Le Chef tranche"));
                return;
            }
            Assert.Fail("aucune graine ne donne un vote de chemin à deux options");
        }

        [Fact]
        public void A_trois_joueurs_le_Conseil_se_tient_aussi()
        {
            ArcanaGame g = NewGame(4, players: 3, possessed: 0);
            g.ForceCouncil();
            Assert.Equal(FlowPhase.Council, g.Phase);
            var rng = new Rng(4);
            int guard = 0;
            while (g.Phase == FlowPhase.Council && guard++ < 200)
                for (int s = 0; s < 3; s++) { FlowIntent it = FlowBot.Act(g.ViewFor(s), rng); if (it != null) g.Apply(it); }
            Assert.Equal(FlowPhase.Hotel, g.Phase);
            Assert.True(g.Chief >= 0);
        }

        /// Demande de Loïc du 9 déc. : « pouvoir payer le Carole Hotel pour se soigner ». Une nuit de plus : 20 % des PV max, 50 pièces, une fois par passage.
        [Fact]
        public void Au_Carole_Hotel_une_nuit_de_plus_se_paie_et_soigne_une_fois()
        {
            ArcanaGame g = NewGame(4, players: 3, possessed: 0);
            g.ForceCouncil();
            var rng = new Rng(4);
            int guard = 0;
            while (g.Phase == FlowPhase.Council && guard++ < 200)
                for (int s = 0; s < 3; s++) { FlowIntent it = FlowBot.Act(g.ViewFor(s), rng); if (it != null) g.Apply(it); }
            Assert.Equal(FlowPhase.Hotel, g.Phase);
            HeroLoadout h = g.Run.Party[1];
            int max = g.Run.MaxHpOf(1);
            ShopItemV night = g.ViewFor(1).hotel.shop.Single(x => x.kind == "soin");
            Assert.Equal(max * 20 / 100, night.heal);
            Assert.Equal(50, night.price);
            // tous ses PV : rien à soigner, rien à payer
            h.Hp = max; h.Gold = 200;
            night = g.ViewFor(1).hotel.shop.Single(x => x.kind == "soin");
            Assert.True(night.full);
            Assert.False(g.Apply(FlowIntent.Of(1, IntentKind.Buy, night.index)));
            Assert.Equal(200, h.Gold);
            // blessé : la nuit se paie et soigne
            h.Hp = 10;
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.Buy, night.index)));
            Assert.Equal(150, h.Gold);
            Assert.Equal(10 + night.heal, h.Hp);
            // une seule fois par passage
            Assert.True(g.ViewFor(1).hotel.shop.Single(x => x.kind == "soin").sold);
            Assert.False(g.Apply(FlowIntent.Of(1, IntentKind.Buy, night.index)));
            Assert.Equal(150, h.Gold);
            // trop pauvre : refusé
            HeroLoadout poor = g.Run.Party[2];
            poor.Hp = 5; poor.Gold = 49;
            Assert.False(g.Apply(FlowIntent.Of(2, IntentKind.Buy, g.ViewFor(2).hotel.shop.Single(x => x.kind == "soin").index)));
            Assert.Equal(5, poor.Hp);
        }

        [Fact]
        public void Sans_l_option_le_gardien_mene_droit_a_l_hotel()
        {
            var opt = FlowOptions.Short(); opt.Council = false;
            ArcanaGame g = NewGame(2, opt);
            var rng = new Rng(77);
            int guard = 0;
            while (g.Phase != FlowPhase.Over && guard++ < 400000)
            {
                Assert.NotEqual(FlowPhase.Council, g.Phase);
                for (int s = 0; s < 4 && g.Phase != FlowPhase.Over; s++)
                {
                    FlowIntent it = FlowBot.Act(g.ViewFor(s), rng);
                    if (it == null) continue;
                    if (!g.Apply(it))
                    {
                        if (g.Phase == FlowPhase.Combat) g.Apply(FlowIntent.Of(s, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
                        else if (g.Phase == FlowPhase.Hotel) g.Apply(FlowIntent.Of(s, IntentKind.HotelReady));
                    }
                }
            }
            Assert.Equal(0, g.Councils);
        }

        [Fact]
        public void Une_partie_de_robots_tient_ses_Conseils_sans_fuite()
        {
            int councils = 0, traps = 0, taken = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                ArcanaGame g = NewGame(seed, seed % 2 == 0 ? FlowOptions.Full() : FlowOptions.Short(), possessed: -1);
                var rng = new Rng(seed * 31);
                int guard = 0;
                while (g.Phase != FlowPhase.Over && guard++ < 400000)
                {
                    for (int s = 0; s < 4 && g.Phase != FlowPhase.Over; s++)
                    {
                        FlowView v = g.ViewFor(s);
                        if (g.Phase == FlowPhase.Council && !v.possessed)
                        {
                            Assert.Equal(-1, v.council.trapped);
                            Assert.False(v.council.canTrap);
                            Assert.DoesNotContain(v.council.atouts, a => a.trapped);
                        }
                        if (g.Phase == FlowPhase.Combat && g.BotStep(s, rng)) continue;
                        FlowIntent it = FlowBot.Act(v, rng);
                        if (it == null) continue;
                        if (!g.Apply(it))
                        {
                            if (g.Phase == FlowPhase.Combat) g.Apply(FlowIntent.Of(s, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
                            else if (g.Phase == FlowPhase.Hotel) g.Apply(FlowIntent.Of(s, IntentKind.HotelReady));
                        }
                    }
                    foreach (FlowEvent e in g.Drain())
                    {
                        if (e.vfx == "atout_piege") traps++;
                        if (e.key == "conseil_requisition") taken++;
                    }
                }
                councils += g.Councils;
                Assert.Equal(FlowPhase.Over, g.Phase);
            }
            Assert.True(councils >= 3, "les robots n'ont presque jamais atteint un Conseil (" + councils + ")");
            Console.WriteLine("Conseils tenus : " + councils + ", pièges qui ont sauté : " + traps + ", réquisitions : " + taken);
        }
    }
}
