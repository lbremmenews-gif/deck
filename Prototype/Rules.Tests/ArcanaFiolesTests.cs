using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Fioles : trois en poche, gratuites, à boire, à tendre à un allié ou à lancer sur un ange.
    public class ArcanaFiolesTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();

        private static ArcanaRun Run(ulong seed = 3, int possessed = -1)
        {
            var run = new ArcanaRun(Cat, new Rng(seed));
            run.AddPlayer(ArcanaContent.Crapaud); run.AddPlayer(ArcanaContent.Rat); run.AddPlayer(ArcanaContent.Hibou); run.AddPlayer(ArcanaContent.Serpent);
            if (possessed >= 0) run.SetPossessed(possessed);
            return run;
        }

        [Fact]
        public void Chaque_fiole_a_un_texte_une_scene_et_un_effet()
        {
            Assert.True(Cat.Fioles.Count >= 15);
            foreach (Fiole f in Cat.Fioles.Values)
            {
                Assert.False(string.IsNullOrWhiteSpace(f.Name), f.Id);
                Assert.False(string.IsNullOrWhiteSpace(f.Text), f.Id);
                Assert.False(string.IsNullOrWhiteSpace(f.Scene), f.Id);
                Assert.NotEmpty(f.Effects);
                Assert.False(Cat.Cards.ContainsKey("fiole_" + f.Id), "une fiole n'est pas une carte");
            }
            Assert.Equal(3, Cat.Fioles.Values.Count(f => f.Louche));
        }

        [Fact]
        public void Trois_fioles_au_plus_et_on_peut_en_tendre_une_a_un_allie()
        {
            ArcanaRun run = Run();
            Assert.True(run.AddFiole(0, "eau_benite"));
            Assert.True(run.AddFiole(0, "vinaigre"));
            Assert.True(run.AddFiole(0, "tisane"));
            Assert.False(run.AddFiole(0, "cafe_de_sacristie"));
            Assert.False(run.AddFiole(1, "n_existe_pas"));
            Assert.True(run.PassFiole(0, 1, 2));
            Assert.Equal(new[] { "eau_benite", "tisane" }, run.Party[0].Fioles);
            Assert.Equal(new[] { "vinaigre" }, run.Party[2].Fioles);
            Assert.False(run.PassFiole(0, 0, 0));
            run.Party[1].Gold = 30;
            Assert.True(run.BuyFiole(1, "sirop_de_cierge"));
            Assert.Equal(5, run.Party[1].Gold);
            Assert.False(run.BuyFiole(1, "eau_de_vie"));
        }

        [Fact]
        public void Une_fiole_est_gratuite_ne_compte_pas_comme_une_carte_et_disparait()
        {
            ArcanaRun run = Run();
            run.AddFiole(1, "vinaigre"); run.AddFiole(1, "eau_benite"); run.AddFiole(1, "cafe_de_sacristie");
            run.Party[0].Hp = 20;
            ArcanaCombat k = run.StartCombat("marge");
            HeroUnit rat = k.Hero(1), crapaud = k.Hero(0);
            Assert.Equal(3, k.ViewFor(2).Heroes[1].Fioles.Count);
            FoeUnit f = k.AliveFoes.OrderByDescending(x => x.Hp).First();
            int hp = f.Hp + f.Armor, energy = rat.Energy, played = rat.CardsPlayed;

            // Lancée sur un ange : 18 dégâts tout ronds, la Force n'y change rien.
            rat.Force = 5;
            Assert.False(k.CanUseFiole(1, 0, -1));
            Assert.True(k.UseFiole(1, 0, f.Id));
            Assert.Equal(hp - 18, f.Hp + f.Armor);
            Assert.Equal(energy, rat.Energy);
            Assert.Equal(played, rat.CardsPlayed);
            Assert.Equal(2, rat.Fioles.Count);

            // Tendue à un allié : c'est lui qui est soigné.
            Assert.True(k.UseFiole(1, 0, 0));
            Assert.Equal(34, crapaud.Hp);

            // Le café donné à un allié : c'est lui qui gagne l'énergie.
            int e0 = crapaud.Energy;
            Assert.True(k.UseFiole(1, 0, 0));
            Assert.Equal(e0 + 2, crapaud.Energy);
            Assert.Empty(rat.Fioles);
            Assert.False(k.UseFiole(1, 0, 0));
            Assert.Equal(3, k.FiolesUsed.Count);
        }

        [Fact]
        public void L_eau_de_vie_releve_un_heros_tombe()
        {
            ArcanaRun run = Run();
            run.AddFiole(2, "eau_de_vie");
            ArcanaCombat k = run.StartCombat("marge");
            HeroUnit rat = k.Hero(1);
            rat.Hp = 0;
            Assert.True(k.CanUseFiole(2, 0, 1));
            Assert.True(k.UseFiole(2, 0, 1));
            Assert.True(rat.Alive);
            Assert.Equal(rat.MaxHp * 30 / 100, rat.Hp);
        }

        [Fact]
        public void En_Ombre_une_fiole_reste_une_fiole()
        {
            ArcanaRun run = Run();
            run.AddFiole(2, "sirop_de_cierge");
            ArcanaCombat k = run.StartCombat("marge");
            HeroUnit hibou = k.Hero(2);
            hibou.Shadow = true;
            int foes = k.AliveFoes.Sum(x => x.Hp + x.Armor);
            Assert.True(k.UseFiole(2, 0, 2));
            Assert.Equal(14, hibou.Armor);
            Assert.Equal(foes, k.AliveFoes.Sum(x => x.Hp + x.Armor));
        }

        [Fact]
        public void Les_fioles_louches_aident_et_abiment()
        {
            ArcanaRun run = Run(possessed: 3);
            run.AddFiole(3, "philtre_du_lundi"); run.AddFiole(3, "vin_de_messe"); run.AddFiole(3, "eau_du_bain");
            ArcanaCombat k = run.StartCombat("marge");
            HeroUnit rat = k.Hero(1);
            int hp = rat.Hp, force = rat.Force, hand = rat.Hand.Count, energy = rat.Energy;
            Assert.True(k.UseFiole(3, 0, 1));
            Assert.Equal(hp - 7, rat.Hp);
            Assert.Equal(force + 3, rat.Force);
            Assert.True(k.UseFiole(3, 0, 1));
            Assert.Equal(energy + 2, rat.Energy);
            Assert.Equal(hand + 2, rat.Hand.Count);
            Assert.Contains(rat.Hand, c => c.Def.Id == "stigmate");
            int foeForce = k.AliveFoes.First().Force;
            Assert.True(k.UseFiole(3, 0));
            Assert.All(k.AliveHeroes, h => Assert.True(h.Armor >= 10));
            Assert.Equal(foeForce + 1, k.AliveFoes.First().Force);
            // Tout le monde a vu qui a servi quoi : c'est public, à la table d'en juger.
            Assert.Equal(new[] { 3, 3, 3 }, k.LoucheFioleBy);
        }

        [Fact]
        public void On_trouve_des_fioles_apres_les_combats_et_les_poches_pleines_les_passent_au_voisin()
        {
            int found = 0, passed = 0;
            for (ulong seed = 1; seed <= 40; seed++)
            {
                ArcanaRun run = Run(seed);
                run.AddFiole(0, "tisane"); run.AddFiole(0, "tisane"); run.AddFiole(0, "tisane");
                ArcanaCombat k = run.StartCombat("marge");
                foreach (FoeUnit f in k.Foes) f.Hp = 1;
                for (int guard = 0; guard < 30 && !k.Over; guard++)
                    ArcanaBot.PlayRound(k, _ => BotStyle.Coordonne, run.Rng);
                Assert.True(k.Won);
                CombatReport rep = run.AfterCombat(k);
                found += rep.Fioles.Count;
                passed += rep.Fioles.Count(d => d.PassedBy == 0);
                foreach (FioleDrop d in rep.Fioles)
                {
                    Assert.Contains(d.FioleId, run.Party[d.Player].Fioles);
                    Assert.True(run.Party[d.Player].Fioles.Count <= Cat.Balance.FioleSlots);
                }
                Assert.True(run.Party[0].Fioles.Count <= Cat.Balance.FioleSlots);
            }
            Assert.InRange(found, 40, 90);
            Assert.True(passed > 0);
        }
    }
}
