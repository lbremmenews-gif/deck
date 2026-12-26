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
        public void Chaque_victoire_donne_un_morceau_du_heros_de_son_camp()
        {
            for (int seat = 0; seat < 4; seat++)
            {
                Assert.Equal(seat == 2 ? null : ArcanaContent.Poisson, Unlocks.Earned(RunOutcome.Table, 2, seat));      // la table gagne : le possédé n'a rien
                Assert.Equal(seat == 2 ? ArcanaContent.Chien : null, Unlocks.Earned(RunOutcome.Possessed, 2, seat));    // il gagne : lui seul en a un
                Assert.Equal(ArcanaContent.Poisson, Unlocks.Earned(RunOutcome.Table, -1, seat));                        // plus de possédé : toute la table
                Assert.Null(Unlocks.Earned(RunOutcome.None, 2, seat));
            }
            Assert.Null(Unlocks.Earned(RunOutcome.Table, 2, -1));   // qui regarde sans jouer ne gagne rien
            Assert.Equal(Unlocks.ByTable, Cat.Classes[ArcanaContent.Poisson].UnlockBy);
            Assert.Equal(Unlocks.ByPossessed, Cat.Classes[ArcanaContent.Chien].UnlockBy);
        }

        [Fact]
        public void Tous_les_morceaux_ouvrent_le_heros_et_un_de_plus_ne_compte_pas()
        {
            var mine = new Unlocks();
            for (int n = 1; n <= Unlocks.Pieces; n++)
            {
                Assert.False(mine.Whole(ArcanaContent.Poisson));
                Assert.Equal(n, mine.Add(ArcanaContent.Poisson));   // le numéro du morceau : c'est lui que l'écran montre
            }
            Assert.True(mine.Whole(ArcanaContent.Poisson));
            Assert.Equal(0, mine.Add(ArcanaContent.Poisson));       // carte entière : plus d'écran
            Assert.Equal(Unlocks.Pieces, mine.Count(ArcanaContent.Poisson));
            Assert.Equal(0, mine.Count(ArcanaContent.Chien));       // chacun ses morceaux
            Assert.Equal(0, mine.Add(ArcanaContent.Rat));           // un héros d'entrée n'a pas de morceaux
            Assert.Equal(0, mine.Add(null));
        }

        [Fact]
        public void Le_fichier_des_morceaux_se_relit_meme_ancien_ou_abime()
        {
            Assert.Equal("poisson,chien:2", Unlocks.Parse("poisson,chien:2").Format());
            Assert.Equal("", new Unlocks().Format());
            Assert.Equal("", Unlocks.Parse(null).Format());
            // les fichiers d'avant les morceaux : un héros ouvert d'une seule victoire le reste
            Unlocks old = Unlocks.Parse(" chien ; n'importe quoi\npoisson,chien");
            Assert.True(old.Whole(ArcanaContent.Poisson) && old.Whole(ArcanaContent.Chien));
            // un nombre impossible, un héros inconnu, un mot de travers : rien ne casse, et rien ne s'ouvre tout seul
            Assert.Equal("poisson", Unlocks.Parse("POISSON:99").Format());
            Assert.Equal("", Unlocks.Parse("poisson:-3,chien:beaucoup,rat:4,:5,poisson:").Format());
            Assert.Equal("chien:3", Unlocks.Parse("chien:1,chien:3,chien:2").Format());
            // partie après partie, chaque compte se retrouve
            var mine = new Unlocks();
            for (int n = 1; n < Unlocks.Pieces; n++) { mine.Add(ArcanaContent.Chien); Assert.Equal(n, Unlocks.Parse(mine.Format()).Count(ArcanaContent.Chien)); }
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
