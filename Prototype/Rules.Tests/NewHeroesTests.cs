using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Le Poisson et le Chien : les deux héros qu'on débloque d'une partie à l'autre.
    public class NewHeroesTests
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

        private static int Give(ArcanaCombat k, int hero, string cardId)
        {
            HeroUnit h = k.Hero(hero);
            h.Hand.Add(new CardInst { Def = Cat.Cards[cardId] });
            return h.Hand.Count - 1;
        }

        private static FoeUnit First(ArcanaCombat k) => k.AliveFoes.First();
        private static void Quiet(ArcanaCombat k) { foreach (FoeUnit f in k.Foes) { f.Intent = new Move { Op = MoveOp.AttackAll, Amount = 0 }; f.IntentTarget = -1; } }
        private static void Hit(ArcanaCombat k, int amount) { foreach (FoeUnit f in k.Foes) { f.Intent = new Move { Op = MoveOp.AttackAll, Amount = amount }; f.IntentTarget = -1; } }
        private static void EndAll(ArcanaCombat k) { foreach (HeroUnit h in k.Heroes.ToList()) k.EndTurn(h.Id); }

        // ---------- Déblocage ----------

        [Fact]
        public void La_table_victorieuse_ouvre_le_Poisson_le_possede_victorieux_au_final_ouvre_le_Chien()
        {
            Assert.Equal(ArcanaContent.Poisson, Unlocks.Earned(RunOutcome.Table, true));
            Assert.Equal(ArcanaContent.Chien, Unlocks.Earned(RunOutcome.Possessed, true));
            Assert.Null(Unlocks.Earned(RunOutcome.Possessed, false));   // la table morte en route : Melchisédech n'y est pour rien
            Assert.Null(Unlocks.Earned(RunOutcome.None, true));
        }

        [Fact]
        public void La_liste_des_deblocages_se_lit_et_s_ecrit_sans_se_plaindre()
        {
            List<string> l = Unlocks.Parse(" chien ; n'importe quoi\npoisson,chien");
            Assert.Equal(new[] { "chien", "poisson" }, l);
            Assert.Equal("poisson,chien", Unlocks.Format(l));
            Assert.Empty(Unlocks.Parse(null));
            var mine = new List<string>();
            Assert.True(Unlocks.Add(mine, ArcanaContent.Poisson));
            Assert.False(Unlocks.Add(mine, ArcanaContent.Poisson));   // déjà ouvert : pas d'écran de déblocage une seconde fois
            Assert.False(Unlocks.Add(mine, ArcanaContent.Rat));
            Assert.True(Unlocks.Open(Cat, ArcanaContent.Rat, null));
            Assert.False(Unlocks.Open(Cat, ArcanaContent.Chien, mine));
            Assert.True(Unlocks.Open(Cat, ArcanaContent.Poisson, mine));
        }

        // ---------- Le Poisson ----------

        [Fact]
        public void Une_bulle_n_eclate_qu_au_debut_du_prochain_tour_du_Poisson()
        {
            ArcanaCombat k = Fight(ArcanaContent.Poisson);
            Quiet(k);
            FoeUnit f = First(k);
            k.Hero(0).Energy = 1;
            k.Play(0, Give(k, 0, "bulle"), f.Id);
            Assert.Equal(500, f.Hp);
            Assert.Single(k.Hero(0).Bubbles);
            EndAll(k);
            Assert.Equal(487, f.Hp);
            Assert.Empty(k.Hero(0).Bubbles);
        }

        [Fact]
        public void L_energie_non_depensee_devient_des_bulles()
        {
            ArcanaCombat k = Fight(ArcanaContent.Poisson);
            Quiet(k);
            int before = k.Foes.Sum(f => f.Hp);
            k.Hero(0).Energy = 2;
            EndAll(k);
            Assert.Equal(before - 2 * 5, k.Foes.Sum(f => f.Hp));
        }

        [Fact]
        public void Glissant_fait_passer_un_coup_a_cote_puis_s_use()
        {
            int Lost(bool slip)
            {
                ArcanaCombat k = Fight(ArcanaContent.Poisson);
                HeroUnit h = k.Hero(0);
                h.Energy = 3;
                if (slip) { k.Play(0, Give(k, 0, "glissade")); Assert.Equal(1, h.Slip); }
                Hit(k, 9);
                int hp = h.Hp;
                EndAll(k);
                Assert.Equal(0, h.Slip);
                return hp - h.Hp;
            }
            int bare = Lost(false), slippery = Lost(true);
            Assert.True(bare > 0);
            Assert.True(slippery < bare, slippery + " >= " + bare);   // un coup est passé à côté
        }

        [Fact]
        public void Repecher_ramene_la_carte_la_plus_chere_de_la_defausse()
        {
            ArcanaCombat k = Fight(ArcanaContent.Poisson);
            HeroUnit h = k.Hero(0);
            h.Discard.Clear();
            h.Discard.Add(new CardInst { Def = Cat.Cards["plongeon"] });
            h.Discard.Add(new CardInst { Def = Cat.Cards["grand_bleu"] });
            h.Energy = 3;
            k.Play(0, Give(k, 0, "filet"));
            Assert.Contains(h.Hand, c => c.Def.Id == "grand_bleu");
            Assert.DoesNotContain(h.Discard, c => c.Def.Id == "grand_bleu");
        }

        // ---------- Le Chien ----------

        [Fact]
        public void Le_Chien_mord_la_cible_de_la_premiere_Attaque_de_chaque_allie()
        {
            ArcanaCombat k = Fight(ArcanaContent.Chien, ArcanaContent.Hibou);
            FoeUnit f = First(k);
            k.Hero(1).Energy = 3;
            int d = Cat.Cards["coup_d_aile"].Effects[0].Amount;
            k.Play(1, Give(k, 1, "coup_d_aile"), f.Id);
            Assert.Equal(500 - d - Cat.Balance.DogBite, f.Hp);
            k.Play(1, Give(k, 1, "coup_d_aile"), f.Id);
            Assert.Equal(500 - 2 * d - Cat.Balance.DogBite, f.Hp);   // la première Attaque seulement
        }

        [Fact]
        public void Le_Croc_grossit_chaque_morsure()
        {
            ArcanaCombat k = Fight(ArcanaContent.Chien);
            FoeUnit f = First(k);
            k.Hero(0).Energy = 3;
            k.Play(0, Give(k, 0, "montrer_les_crocs"), f.Id);
            Assert.Equal(1, k.Hero(0).Fang);
            Assert.Equal(500 - (Cat.Balance.DogBite + 1), f.Hp);
        }

        /// Loïc, 21 décembre, après la bêta 10 : « le chien est trop fort ». Le Croc montait sans fin dans les combats longs.
        [Fact]
        public void Le_Croc_a_un_maximum_et_l_ecran_le_dit()
        {
            Assert.Equal(2, Cat.Balance.DogBite);
            Assert.Equal(6, Cat.Balance.FangMax);
            ArcanaCombat k = Fight(ArcanaContent.Chien);
            HeroUnit h = k.Heroes[0]; FoeUnit f = k.Foes[0];
            int max = Cat.Balance.DogBite + Cat.Balance.FangMax;
            for (int i = 0; i < 12; i++) { h.Energy = 3; k.Play(0, Give(k, 0, "montrer_les_crocs"), f.Id); }
            Assert.Equal(Cat.Balance.FangMax, h.Fang);
            Assert.Equal(max, k.FangOf(h));
            int before = f.Hp;
            h.Energy = 3;
            k.Play(0, Give(k, 0, "mordiller"), f.Id);
            Assert.Equal(before - max, f.Hp);
            Assert.Contains(k.StatusesOf(h), s => s.Id == "croc" && s.Amount == max && s.Text.Contains("maximum"));
        }

        [Fact]
        public void La_Proie_prend_plus_cher_des_coups_et_des_morsures()
        {
            ArcanaCombat k = Fight(ArcanaContent.Chien);
            FoeUnit f = First(k);
            k.Hero(0).Energy = 3;
            k.Play(0, Give(k, 0, "flairer"), f.Id);
            Assert.Equal(0, f.PreyOf);
            k.Play(0, Give(k, 0, "mordiller"), f.Id);
            Assert.Equal(500 - (Cat.Balance.DogBite + Cat.Balance.PreyBonus), f.Hp);
        }
    }
}
