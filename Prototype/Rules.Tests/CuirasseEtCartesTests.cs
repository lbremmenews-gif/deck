using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Deux demandes de Loïc du 13 décembre :
    /// « au début, c'est bien de proposer des choix de trois cartes, pour le reste de la partie, il faut que ce soit seulement une carte » ;
    /// « quand le crapaud est en max forge, je veux qu'il ait une carte spéciale dans sa main, une sorte de super armure ».
    public class CuirasseEtCartesTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();

        private static ArcanaCombat Fight(params string[] classes)
        {
            var k = new ArcanaCombat(Cat, new Rng(42));
            foreach (string c in classes) k.AddHero(HeroLoadout.Starter(Cat, c));
            k.Start("marge");
            foreach (FoeUnit f in k.Foes) f.Hp = f.MaxHp = 500;
            return k;
        }

        private static int Give(ArcanaCombat k, int hero, string cardId)
        {
            HeroUnit h = k.Hero(hero);
            h.Hand.Add(new CardInst { Def = Cat.Cards[cardId] });
            return h.Hand.Count - 1;
        }

        private static int Find(ArcanaCombat k, int hero, string cardId) => k.Hero(hero).Hand.FindIndex(c => c.Def.Id == cardId);

        // ---------- La Cuirasse ----------

        [Fact]
        public void La_Cuirasse_arrive_en_main_a_la_Forge_maximale_une_seule_fois()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud);
            HeroUnit h = k.Hero(0);
            h.Energy = 20;
            FoeUnit f = k.AliveFoes.First();
            int max = Cat.Balance.CuirasseForge;
            Assert.Equal(20, max);
            // 4 + 4 + 5 + 4 = 17 : pas encore
            k.Play(0, Give(k, 0, "coup_d_enclume"), f.Id);
            k.Play(0, Give(k, 0, "fourneau"));
            k.Play(0, Give(k, 0, "main_sur_la_garde"));
            k.Play(0, Give(k, 0, "coup_d_enclume"), f.Id);
            Assert.True(h.Forge < max);
            Assert.DoesNotContain(h.Hand, c => c.Def.Id == "cuirasse");
            // 21 : elle arrive, avec une ligne pour toute la table
            k.Play(0, Give(k, 0, "fourneau"));
            Assert.True(h.Forge >= max);
            Assert.Single(h.Hand, c => c.Def.Id == "cuirasse");
            ArcanaEvent e = k.Log.Last(x => x.Vfx == "cuirasse");
            Assert.Equal("cuirasse", e.Card);
            Assert.Contains("Forge maximale", e.Text);
            // forger encore n'en donne pas une deuxième
            k.Play(0, Give(k, 0, "coup_d_enclume"), f.Id);
            Assert.Single(h.Hand.Concat(h.Discard).Concat(h.Draw), c => c.Def.Id == "cuirasse");
        }

        [Fact]
        public void La_Cuirasse_donne_autant_d_Armure_que_la_Forge_a_chaque_fin_de_tour()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud);
            HeroUnit h = k.Hero(0);
            h.Energy = 20;
            h.Forge = 18;
            k.Play(0, Give(k, 0, "fourneau"));          // 6 Armure, Forge 22 : la Cuirasse arrive
            Assert.Equal(22, h.Forge);
            ArcanaCard card = Cat.Cards["cuirasse"];
            Assert.Equal(CardKind.Pouvoir, card.Kind);
            Assert.Equal(1, card.Cost);
            Assert.True(card.Text.Split(' ').Length <= 20);
            Assert.True(k.Play(0, Find(k, 0, "cuirasse")));
            Assert.Contains(k.StatusesOf(h), s => s.Id == "cuirasse" && s.Amount == 22);
            int armor = h.Armor;
            k.EndTurn(0);
            // à la fin de son tour : +22 Armure (avant que les anges frappent)
            ArcanaEvent gain = k.Log.Last(x => x.Kind == AEvent.ArmorGained && x.Vfx == "cuirasse");
            Assert.Equal(22, gain.Amount);
            Assert.True(armor + 22 >= 22);
        }

        [Fact]
        public void Sans_Forge_pas_de_Cuirasse()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat);
            HeroUnit h = k.Hero(0);
            h.Energy = 20;
            Assert.DoesNotContain(h.Hand.Concat(h.Draw).Concat(h.Discard), c => c.Def.Id == "cuirasse");
            k.EndTurn(0);
            Assert.DoesNotContain(k.Log, x => x.Vfx == "cuirasse");
        }

        // ---------- Paquets au début, puis une carte ----------

        /// Une partie entière de robots : à chaque récompense de combat, le nombre de cartes par proposition que chacun voit.
        private static List<(int before, int size, int offers)> CombatRewards(ulong seed, int early)
        {
            ArcanaGame g = GridFlowTests.NewGame(seed);
            g.Cat.Balance.PackEarly = early;
            var seen = new List<(int, int, int)>();
            int before = 0;
            FlowPhase last = g.Phase;
            GridFlowTests.Play(g, seed, null, x =>
            {
                if (x.Phase == FlowPhase.Combat) before = x.Run.CombatRewards;
                if (x.Phase == FlowPhase.Reward && last == FlowPhase.Combat)
                {
                    RewardV r = x.ViewFor(0).reward;
                    seen.Add((before, r.packSize, r.packs.Count));
                }
                last = x.Phase;
            });
            return seen;
        }

        [Fact]
        public void Des_le_premier_combat_la_recompense_est_une_carte_au_choix()
        {
            // Loïc, 18 décembre : plus de paquets après les combats, seulement les valises du début
            Assert.Equal(0, Cat.Balance.PackEarly);
            var seen = CombatRewards(5, 0);
            Assert.True(seen.Count >= 4, "Trop peu de combats gagnés : " + seen.Count);
            Assert.All(seen, s => Assert.Equal(1, s.size));
            Assert.All(seen, s => Assert.True(s.offers >= Cat.Balance.RewardOffers, "Propositions : " + s.offers));
        }

        [Fact]
        public void Avec_PackEarly_a_trois_les_trois_premieres_recompenses_sont_des_paquets_ensuite_une_carte_au_choix()
        {
            int singles = 0;
            foreach (ulong seed in new ulong[] { 5, 6 })
            {
                var seen = CombatRewards(seed, 3);
                Assert.True(seen.Count >= 4, "Trop peu de combats gagnés : " + seen.Count);
                foreach (var (before, size, offers) in seen)
                {
                    Assert.Equal(before < 3 ? 3 : 1, size);
                    Assert.True(offers >= Cat.Balance.RewardOffers, "Propositions : " + offers);
                    if (size == 1) singles++;
                }
            }
            Assert.True(singles > 0);
        }

        [Fact]
        public void Avec_PackEarly_a_moins_un_des_paquets_toute_la_partie()
        {
            var seen = CombatRewards(5, -1);
            Assert.NotEmpty(seen);
            Assert.All(seen, s => Assert.Equal(3, s.size));
        }
    }
}
