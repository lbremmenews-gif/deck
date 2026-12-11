using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// La Gueule du Serpent (Gober, la Bouchée), le Rodage, le Couteau Planté et la Peau de Crapaud.
    public class ArcanaGueuleTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();

        private static ArcanaCombat Fight(params string[] classes)
        {
            var k = new ArcanaCombat(Cat, new Rng(42));
            foreach (string c in classes) k.AddHero(HeroLoadout.Starter(Cat, c));
            k.Start("marge");
            foreach (FoeUnit f in k.Foes) { f.Hp = f.MaxHp = 500; f.Armor = 0; }
            return k;
        }

        private static int Give(ArcanaCombat k, int hero, string cardId, bool up = false)
        {
            HeroUnit h = k.Hero(hero);
            h.Hand.Add(new CardInst { Def = Cat.Cards[cardId], Up = up });
            return h.Hand.Count - 1;
        }

        private static FoeUnit First(ArcanaCombat k) => k.AliveFoes.First();
        private static void Hit(ArcanaCombat k, int amount) { foreach (FoeUnit f in k.Foes) { f.Intent = new Move { Op = MoveOp.AttackAll, Amount = amount }; f.IntentTarget = -1; } }
        private static void EndAll(ArcanaCombat k) { foreach (HeroUnit h in k.Heroes.ToList()) if (h.Alive && !h.Ended) k.EndTurn(h.Id); }

        [Fact]
        public void Gober_avale_tout_rond_un_ange_a_un_tiers_de_sa_vie_et_donne_une_Bouchée()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent, ArcanaContent.Rat);
            FoeUnit f = First(k);
            HeroUnit h = k.Hero(0);
            h.Energy = 5;
            // le croc vert ne se montre qu'avec une carte de la Gueule en jeu (main, pioche, défausse), et jamais au Rat
            Assert.Equal(0, k.ViewFor(0).Foes.First(v => v.Id == f.Id).GobbleAt);
            int salive = Give(k, 0, "salive");
            Assert.Equal(500 * Cat.Balance.GobblePercent / 100, k.ViewFor(0).Foes.First(v => v.Id == f.Id).GobbleAt);
            Assert.Equal(0, k.ViewFor(1).Foes.First(v => v.Id == f.Id).GobbleAt);
            // Trop de vie : Salive ne fait que ses dégâts.
            k.Play(0, salive, f.Id);
            Assert.True(f.Alive);
            Assert.Equal(495, f.Hp);
            Assert.DoesNotContain(h.Hand, c => c.Def.Id == "bouchee");
            // Un tiers de sa vie ou moins une fois les dégâts passés : avalé d'un coup, même avec de l'Armure.
            f.Hp = k.GobbleLimit(h, f) + 5; f.Armor = 0;
            k.Play(0, Give(k, 0, "salive"), f.Id);
            Assert.False(f.Alive);
            Assert.Equal("bouchee", h.Hand.Last().Def.Id);
            // Gueule Béante : tous les anges assez bas d'un coup, une Bouchée chacun.
            foreach (FoeUnit o in k.AliveFoes) { o.Hp = 100; o.Armor = 30; }
            int alive = k.AliveFoes.Count();
            Assert.True(alive > 0);
            int bouchees = h.Hand.Count(c => c.Def.Id == "bouchee");
            k.Play(0, Give(k, 0, "gueule_beante"));
            Assert.False(k.AliveFoes.Any());
            Assert.Equal(bouchees + alive, h.Hand.Count(c => c.Def.Id == "bouchee"));
        }

        [Fact]
        public void La_Bouchée_rend_de_l_energie_fait_grossir_le_Ventre_pour_la_partie_et_ne_soigne_pas()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent, ArcanaContent.Rat);
            HeroUnit h = k.Hero(0);
            h.Energy = 3; h.Hp = 20;
            k.Play(0, Give(k, 0, "oeuf"));
            int bite = h.Familiar.Bite;
            k.Play(0, Give(k, 0, "digestion"));
            int energy = h.Energy;
            int[] hp = k.AliveFoes.Select(f => f.Hp).ToArray();
            k.Play(0, Give(k, 0, "bouchee"));
            Assert.Equal(energy + 1, h.Energy);
            Assert.Equal(bite + 2, h.Familiar.Bite);
            Assert.Equal(20, h.Hp);
            Assert.Equal(1, h.Belly);
            Assert.Equal(1, k.ViewFor(0).Heroes[0].Belly);
            Assert.Contains(k.ViewFor(1).Heroes[0].Statuses, s => s.Id == "ventre" && s.Amount == 1);
            // Digestion : 5 dégâts à tous les anges.
            Assert.Equal(hp.Select(v => v - 5), k.AliveFoes.Select(f => f.Hp));
            // Crochet : 6 dégâts, plus 3 par point de Ventre.
            FoeUnit t = First(k);
            int before = t.Hp;
            k.Play(0, Give(k, 0, "crochet"), t.Id);
            Assert.Equal(before - (6 + 3), t.Hp);
            // Ravaler son familier compte comme une Bouchée avalée : Digestion frappe encore, le Ventre grossit.
            hp = k.AliveFoes.Select(f => f.Hp).ToArray();
            k.Play(0, Give(k, 0, "ravaler"));
            Assert.Null(h.Familiar);
            Assert.Equal(2, h.Belly);
            Assert.Equal(hp.Select(v => v - 5), k.AliveFoes.Select(f => f.Hp));
            // Le Ventre a un plafond.
            h.Belly = Cat.Balance.BellyMax;
            k.Swallow(h);
            Assert.Equal(Cat.Balance.BellyMax, h.Belly);
        }

        [Fact]
        public void Le_Ventre_suit_le_Serpent_d_un_combat_a_l_autre()
        {
            var run = new ArcanaRun(Cat, new Rng(5));
            run.AddPlayer(ArcanaContent.Serpent); run.AddPlayer(ArcanaContent.Crapaud);
            ArcanaCombat k = run.StartCombat("marge");
            k.Swallow(k.Hero(0)); k.Swallow(k.Hero(0));
            foreach (FoeUnit f in k.Foes.ToList()) { f.Hp = 1; f.Armor = 0; }
            int guard = 0;
            while (!k.Over && guard++ < 30) { foreach (FoeUnit f in k.AliveFoes.ToList()) { f.Hp = 1; f.Armor = 0; } ArcanaBot.PlayRound(k, id => BotStyle.Coordonne, new Rng(1)); }
            Assert.True(k.Won);
            run.AfterCombat(k);
            Assert.True(run.Party[0].Belly >= 2);
            Assert.Equal(0, run.Party[1].Belly);
            ArcanaCombat k2 = run.StartCombat("marge");
            Assert.Equal(run.Party[0].Belly, k2.Hero(0).Belly);
        }

        [Fact]
        public void Un_gardien_est_trop_gros_le_Serpent_lui_arrache_une_bouchee_par_tour()
        {
            var k = new ArcanaCombat(Cat, new Rng(42));
            k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Serpent)); k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Rat));
            k.Start("lune");
            FoeUnit g = k.AliveFoes.First(f => f.Def.Unstoppable);
            HeroUnit h = k.Hero(0);
            h.Energy = 6;
            g.Hp = 3 + 5; g.Armor = 0;
            Assert.Equal(0, k.ViewFor(0).Foes.First(v => v.Id == g.Id).GobbleAt);
            k.Play(0, Give(k, 0, "salive"), g.Id);
            // Pas avalé, même presque mort : une bouchée, donc une Bouchée.
            Assert.True(g.Alive);
            Assert.Equal(1, h.Hand.Count(c => c.Def.Id == "bouchee"));
            // Une seule bouchée par tour.
            g.Hp = 400;
            k.Play(0, Give(k, 0, "salive"), g.Id);
            Assert.Equal(1, h.Hand.Count(c => c.Def.Id == "bouchee"));
            Hit(k, 1);
            EndAll(k);
            if (!k.Over && h.Alive)
            {
                h.Energy = 3;
                int n = h.Hand.Count(c => c.Def.Id == "bouchee");
                k.Play(0, Give(k, 0, "salive"), g.Id);
                Assert.Equal(n + 1, h.Hand.Count(c => c.Def.Id == "bouchee"));
            }
        }

        [Fact]
        public void Une_carte_rodee_s_ameliore_toute_seule_apres_quatre_utilisations_dans_la_partie()
        {
            var run = new ArcanaRun(Cat, new Rng(3));
            run.AddPlayer(ArcanaContent.Rat); run.AddPlayer(ArcanaContent.Crapaud);
            var card = new CardInst { Def = Cat.Cards["pas_de_cote"] };
            run.Party[0].Deck.Add(card);
            Assert.Equal(4, card.Def.BreakIn);
            int plays = 0;
            for (int fight = 0; fight < 2; fight++)
            {
                ArcanaCombat k = run.StartCombat("marge");
                HeroUnit h = k.Hero(0);
                for (int n = 0; n < 2; n++)
                {
                    h.Energy = 3;
                    if (!h.Hand.Contains(card)) { h.Draw.Remove(card); h.Discard.Remove(card); h.Hand.Add(card); }
                    Assert.Equal(plays >= 4 ? 0 : 1, k.CostOf(h, card));
                    Assert.True(k.Play(0, h.Hand.IndexOf(card)));
                    plays++;
                }
                Assert.Equal(plays, card.Uses);
            }
            // Quatre utilisations en deux combats : la carte est améliorée, et le reste (elle est dans le deck de la partie).
            Assert.True(card.Up);
            Assert.Contains(card, run.Party[0].Deck);
        }

        [Fact]
        public void La_peau_du_Serpent_repousse_quand_il_n_a_plus_rien_a_piocher()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent, ArcanaContent.Crapaud);
            HeroUnit h = k.Hero(0), toad = k.Hero(1);
            // Tout le jeu du Serpent est Mué, sauf ce qu'il a en main ; une Bouchée (jeton) Muée aussi.
            foreach (CardInst q in h.Draw.Concat(h.Discard).ToList()) { h.Draw.Remove(q); h.Discard.Remove(q); h.Exhausted.Add(q); }
            var token = new CardInst { Def = Cat.Cards["bouchee"], Token = true };
            h.Exhausted.Add(token);
            int muees = h.Exhausted.Count - 1, hand = h.Hand.Count;
            k.DrawCards(h, 2);
            Assert.Equal(hand + 2, h.Hand.Count);
            Assert.Equal(new[] { token }, h.Exhausted);
            Assert.Equal(muees - 2, h.Draw.Count);
            // Le Crapaud n'a pas cette règle.
            foreach (CardInst q in toad.Draw.Concat(toad.Discard).ToList()) { toad.Draw.Remove(q); toad.Discard.Remove(q); toad.Exhausted.Add(q); }
            int th = toad.Hand.Count;
            k.DrawCards(toad, 2);
            Assert.Equal(th, toad.Hand.Count);
        }

        [Fact]
        public void Le_Fouet_de_Peau_frappe_deux_fois_apres_une_Mue()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent, ArcanaContent.Crapaud);
            HeroUnit h = k.Hero(0); FoeUnit f = First(k);
            h.Energy = 5;
            k.Play(0, Give(k, 0, "fouet_de_peau"), f.Id);
            Assert.Equal(492, f.Hp);
            k.Play(0, Give(k, 0, "mue"));
            k.Play(0, Give(k, 0, "fouet_de_peau"), f.Id);
            Assert.Equal(476, f.Hp);
            Assert.Contains("fouet_de_peau", Cat.Styles["mue"].Pack);
        }

        [Fact]
        public void Le_Couteau_Plante_saigne_a_chaque_carte_du_Rat_et_revient_quand_l_ange_tombe()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat, ArcanaContent.Crapaud);
            FoeUnit f = First(k);
            HeroUnit rat = k.Hero(0);
            rat.Energy = 5; k.Hero(1).Energy = 5;
            k.Play(0, Give(k, 0, "couteau_plante"), f.Id);
            Assert.Equal(0, f.KnifeBy);
            Assert.Equal(500, f.Hp);   // la carte elle-même ne fait rien
            Assert.Contains(k.ViewFor(0).Foes.First(v => v.Id == f.Id).Statuses, s => s.Id == "couteau" && s.Amount == 2);
            // Une carte du Rat, même une Parade : 2 dégâts. Une carte du Crapaud : rien.
            k.Play(0, Give(k, 0, "esquive"));
            Assert.Equal(498, f.Hp);
            k.Play(1, Give(k, 1, "dos_rond"));
            Assert.Equal(498, f.Hp);
            // L'ange tombe : le couteau revient dans la main du Rat.
            f.Hp = 2;
            k.Play(0, Give(k, 0, "esquive"));
            Assert.False(f.Alive);
            Assert.Contains(rat.Hand, c => c.Def.Id == "couteau_plante");
            Assert.DoesNotContain(rat.Exhausted, c => c.Def.Id == "couteau_plante");
        }

        [Fact]
        public void La_Peau_de_Crapaud_agit_depuis_la_main()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud, ArcanaContent.Rat);
            HeroUnit h = k.Hero(0);
            int at = Give(k, 0, "peau_de_crapaud");
            Assert.False(k.ViewFor(0).Heroes[0].Hand[at].Playable);
            int foes = k.AliveFoes.Count();
            Hit(k, 1);
            EndAll(k);
            // Chaque ange qui l'a frappé a perdu 3 PV ; plus de Force depuis la refonte du 10 décembre ; la carte est restée en main (Veille).
            Assert.All(k.AliveFoes, f => Assert.Contains(f.Hp, new[] { 497, 500 }));   // un ange endormi ne frappe pas
            Assert.True(foes >= 1 && k.AliveFoes.Count(f => f.Hp == 497) >= 2);
            Assert.Equal(0, h.Force);
            Assert.Contains(h.Hand, c => c.Def.Id == "peau_de_crapaud");
        }

        [Fact]
        public void Les_cartes_neuves_ont_une_scene_et_la_Gueule_a_son_bagage()
        {
            string[] ids = { "bouchee", "salive", "crochet", "gueule_beante", "digestion", "grosse_bouchee", "garde_manger", "appetit", "boa",
                "vieux_reflexe", "pas_de_cote", "psaume_par_coeur", "langue_fourchue", "couteau_plante", "peau_de_crapaud" };
            foreach (string id in ids) Assert.False(string.IsNullOrEmpty(Cat.Cards[id].Scene), id);
            // Refonte du 10 décembre : Gober fait partie de La Bête, et Salive est dans son bagage.
            Assert.Equal("La Bête", Cat.Styles[Cat.Cards["salive"].Archetype].Name);
            Assert.Contains("salive", Cat.Styles["familier"].Pack);
            Assert.DoesNotContain("bouchee", Cat.Classes[ArcanaContent.Serpent].Loot);
            // Aucune de ces cartes ne soigne : la vie reste rare.
            foreach (string id in ids) Assert.DoesNotContain(Cat.Cards[id].Effects, e => e.Op == Op.Heal || e.Op == Op.Drain || e.Op == Op.Revive);
        }
    }
}
