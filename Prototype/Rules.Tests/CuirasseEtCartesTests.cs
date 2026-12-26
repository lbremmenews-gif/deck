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
            // quatre cartes à Forge 4 = 16 : pas encore
            k.Play(0, Give(k, 0, "coup_d_enclume"), f.Id);
            k.Play(0, Give(k, 0, "fourneau"));
            k.Play(0, Give(k, 0, "main_sur_la_garde"));
            k.Play(0, Give(k, 0, "coup_d_enclume"), f.Id);
            Assert.Equal(16, h.Forge);
            Assert.DoesNotContain(h.Hand, c => c.Def.Id == "cuirasse");
            // la cinquième : la Forge s'arrête à 20, la Cuirasse arrive, avec une ligne pour toute la table
            k.Play(0, Give(k, 0, "fourneau"));
            Assert.Equal(max, h.Forge);
            Assert.Single(h.Hand, c => c.Def.Id == "cuirasse");
            ArcanaEvent e = k.Log.Last(x => x.Vfx == "cuirasse");
            Assert.Equal("cuirasse", e.Card);
            Assert.Contains("Forge maximale", e.Text);
            // forger encore n'en donne pas une deuxième, et la Forge ne monte plus (aucune ligne « +0 »)
            int lines = k.Log.Count(x => x.Vfx == "forge");
            k.Play(0, Give(k, 0, "coup_d_enclume"), f.Id);
            Assert.Single(h.Hand.Concat(h.Discard).Concat(h.Draw), c => c.Def.Id == "cuirasse");
            Assert.Equal(max, h.Forge);
            Assert.Equal(lines, k.Log.Count(x => x.Vfx == "forge"));
        }

        [Fact]
        public void La_Cuirasse_donne_15_Armure_a_chaque_fin_de_tour()
        {
            // Loïc, 18 décembre, après la bêta 7 : « le Crapaud est trop fort », « il a trop d'armure et de dommage tous les tours ».
            // La Cuirasse donnait autant d'Armure que la Forge (20, puis 40, 60…) : elle donne une part fixe de la Forge maximale, et le dit en chiffre.
            // La moitié (10) le 18 décembre ; les trois quarts (15) depuis le 21, quand les bêta-testeurs l'ont trouvé « trop faible maintenant ».
            ArcanaCombat k = Fight(ArcanaContent.Crapaud);
            HeroUnit h = k.Hero(0);
            h.Energy = 20;
            h.Forge = 18;
            k.Play(0, Give(k, 0, "fourneau"));          // 8 Armure, Forge 18 + 4 : arrêtée à 20, la Cuirasse arrive
            Assert.Equal(20, h.Forge);
            ArcanaCard card = Cat.Cards["cuirasse"];
            Assert.Equal(CardKind.Pouvoir, card.Kind);
            Assert.Equal(1, card.Cost);
            Assert.Equal("À la fin de ton tour, gagne 15 Armure.", card.Text);
            Assert.True(k.Play(0, Find(k, 0, "cuirasse")));
            Assert.Contains(k.StatusesOf(h), s => s.Id == "cuirasse" && s.Amount == 15);
            k.EndTurn(0);
            // à la fin de son tour : +15 Armure (avant que les anges frappent)
            ArcanaEvent gain = k.Log.Last(x => x.Kind == AEvent.ArmorGained && x.Vfx == "cuirasse");
            Assert.Equal(15, gain.Amount);
        }

        [Fact]
        public void La_Forge_ne_depasse_pas_20_et_L_Epee_32_degats()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud);
            HeroUnit h = k.Hero(0);
            h.Energy = 40;
            FoeUnit f = k.AliveFoes.First();
            f.Hp = f.MaxHp = 500; f.Armor = 0;
            Assert.Equal(20, Cat.Balance.ForgeMax);
            Assert.Equal(Cat.Balance.CuirasseForge, Cat.Balance.ForgeMax);
            // « L'Épée dans le Nénuphar » (Forge 10) trois fois : 10, 20, puis plus rien
            for (int i = 0; i < 3; i++) k.Play(0, Give(k, 0, "epee_nenuphar"));
            Assert.Equal(20, h.Forge);
            Assert.Contains("Forge maximale", k.Log.Last(x => x.Vfx == "forge").Text);
            Assert.Contains(k.StatusesOf(h), s => s.Id == "forge" && s.Amount == 20 && s.Text.Contains("Forge maximale"));
            int hp = f.Hp;
            Assert.True(k.Play(0, Find(k, 0, "epee"), f.Id));
            Assert.Equal(hp - 32, f.Hp);
            // le texte de L'Épée compte la Forge, plafond compris
            Assert.Contains("ne dépasse pas 20", FlowGlossary.All.First(x => x.id == "forge").text);
        }

        [Fact]
        public void La_Forge_du_bagage_monte_de_4_par_carte()
        {
            foreach (string id in new[] { "coup_d_enclume", "fourneau", "main_sur_la_garde" })
                Assert.Equal(4, Cat.Cards[id].Effects.First(e => e.Op == Op.Forge).Amount);
            Assert.Equal(3, Cat.Cards["trempe"].PassiveValue);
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
            ArcanaGame g = GridFlowTests.NewGame(seed, null, 4, true, softBlows: true);   // coups d'avant le 19 décembre : les robots vont assez loin
            g.Cat.Balance.PackEarly = early;
            var seen = new List<(int, int, int)>();
            int before = 0;
            bool duel = false;
            FlowPhase last = g.Phase;
            GridFlowTests.Play(g, seed, null, x =>
            {
                if (x.Phase == FlowPhase.Combat) { before = x.Run.CombatRewards; duel = x.InRevelation; }
                if (x.Phase == FlowPhase.Reward && last == FlowPhase.Combat)
                {
                    RewardV r = x.ViewFor(0).reward;
                    Assert.Equal(!duel, r.fight);   // la feuille de Victoire ouvre la récompense d'un combat, et d'elle seule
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
