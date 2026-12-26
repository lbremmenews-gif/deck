using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Une carte ne propose que les cibles que les règles acceptent, et dit pourquoi elle ne se joue pas (partie en ligne du 26 décembre :
    /// « Extrême-Onction » posée sur un héros debout répondait « Action refusée. », sans un mot d'explication).
    public class CiblesTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();

        private static ArcanaCombat Fight(params string[] classes)
        {
            var k = new ArcanaCombat(Cat, new Rng(42));
            foreach (string c in classes) k.AddHero(HeroLoadout.Starter(Cat, c));
            k.Start("marge");
            return k;
        }

        private static int Give(ArcanaCombat k, int hero, string cardId)
        {
            HeroUnit h = k.Hero(hero);
            h.Hand.Add(new CardInst { Def = Cat.Cards[cardId] });
            return h.Hand.Count - 1;
        }

        private static CardView Seen(ArcanaCombat k, int hero, int index) => k.ViewFor(hero).Heroes.First(x => x.Id == hero).Hand[index];

        private static ArcanaCombat Four() => Fight(ArcanaContent.Hibou, ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Serpent);

        [Fact]
        public void Extreme_Onction_ne_vise_que_les_heros_tombes()
        {
            ArcanaCombat k = Four();
            int i = Give(k, 0, "extreme_onction");
            CardView c = Seen(k, 0, i);
            Assert.False(c.Playable);
            Assert.Empty(c.Targets);
            Assert.Equal("Aucun héros n'est tombé.", c.WhyNot);

            k.Hero(2).Hp = 0;
            c = Seen(k, 0, i);
            Assert.True(c.Playable);
            Assert.Equal(new[] { 2 }, c.Targets);
            Assert.Equal("", c.WhyNot);
            Assert.True(k.Play(0, i, 2));
            Assert.True(k.Hero(2).Alive);
        }

        [Fact]
        public void Une_carte_pour_un_heros_ne_propose_ni_un_heros_tombe_ni_une_porte_fermee()
        {
            ArcanaCombat k = Four();
            int one = Give(k, 0, "aile_repliee"), other = Give(k, 0, "don");
            Assert.Equal(new[] { 0, 1, 2, 3 }, Seen(k, 0, one).Targets);
            Assert.Equal(new[] { 1, 2, 3 }, Seen(k, 0, other).Targets);
            k.Hero(1).Hp = 0; k.Hero(3).Sealed = true; k.Hero(0).Sealed = true;
            Assert.Equal(new[] { 0, 2 }, Seen(k, 0, one).Targets);   // sa propre porte ne l'empêche pas de se soigner
            Assert.Equal(new[] { 2 }, Seen(k, 0, other).Targets);
            k.Hero(2).Cell = true;
            CardView c = Seen(k, 0, other);
            Assert.False(c.Playable);
            Assert.Equal("Aucun allié ne peut la recevoir.", c.WhyNot);
        }

        [Fact]
        public void Les_cibles_montrees_sont_exactement_celles_que_les_regles_acceptent()
        {
            foreach (string cls in Cat.Classes.Keys)
            {
                ArcanaCombat k = Fight(cls, ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Serpent);
                k.Hero(1).Hp = 0; k.Hero(3).Sealed = true;
                HeroUnit h = k.Hero(0);
                foreach (ArcanaCard d in Cat.Cards.Values)
                {
                    h.Hand.Clear(); h.Energy = 20;
                    var c = new CardInst { Def = d };
                    h.Hand.Add(c); h.Hand.Add(new CardInst { Def = Cat.Cards["epee"] }); h.Hand.Add(new CardInst { Def = Cat.Cards["langue"] });
                    CardView v = Seen(k, 0, 0);
                    List<int> units = k.Heroes.Select(x => x.Id).Concat(k.Foes.Select(x => x.Id)).ToList();
                    if (k.AimOf(h, c) == Aim.None) { Assert.Empty(v.Targets); Assert.Equal(k.CanPlay(0, 0), v.Playable); }
                    else
                    {
                        List<int> ok = units.Where(t => k.CanPlay(0, 0, t)).ToList();
                        if (v.Playable) Assert.Equal(ok.OrderBy(x => x), v.Targets.OrderBy(x => x)); else Assert.True(ok.Count == 0, d.Id);
                    }
                    Assert.True(v.Playable == (v.WhyNot == ""), d.Id + " : « " + v.WhyNot + " »");
                }
            }
        }

        [Fact]
        public void Une_carte_trop_chere_dit_combien_il_manque_et_celle_qui_attend_son_tour_aussi()
        {
            ArcanaCombat k = Four();
            int i = Give(k, 0, "extreme_onction");
            k.Hero(2).Hp = 0; k.Hero(0).Energy = 1;
            Assert.Equal("Pas assez d'énergie : il t'en manque 1.", Seen(k, 0, i).WhyNot);
            k.Hero(0).Energy = 0;
            Assert.Equal("Pas assez d'énergie : il t'en manque 2.", Seen(k, 0, i).WhyNot);
            int curse = Give(k, 0, "stigmate");
            Assert.Equal("Cette carte ne se joue pas.", Seen(k, 0, curse).WhyNot);
            Assert.True(k.EndTurn(0));
            Assert.All(k.ViewFor(0).Heroes.First(x => x.Id == 0).Hand, c => Assert.Equal("", c.WhyNot));   // tour fini : le bouton le dit déjà
        }

        /// La vue du jeu les transmet, et aucune raison n'est vide quand une carte est grise pendant mon tour.
        [Fact]
        public void La_vue_du_jeu_porte_les_cibles_et_la_raison()
        {
            int grey = 0, aimed = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                ArcanaGame g = GridFlowTests.NewGame(seed, FlowOptions.GrandMap());
                GridFlowTests.Play(g, seed, x =>
                {
                    if (x.Phase != FlowPhase.Combat || x.Combat == null || x.Combat.Over) return false;
                    for (int s = 0; s < 4; s++)
                    {
                        CombatV c = x.ViewFor(s).combat;
                        HeroV h = c.heroes.FirstOrDefault(q => q.id == c.myHero);
                        if (c.iAmBoss || h == null || !h.alive || h.ended || h.jailed > 0) continue;
                        foreach (CardV card in c.hand)
                        {
                            Assert.True(card.playable == (card.whyNot == ""), "graine " + seed + ", siège " + s + ", « " + card.name + " » jouable " + card.playable + ", raison « " + card.whyNot + " », duel " + c.duel + ", attente " + c.announcing);
                            if (!card.playable) grey++;
                            else if (card.aim != 0) { aimed++; Assert.NotEmpty(card.targets); }
                        }
                    }
                    return false;
                });
            }
            Assert.True(grey > 20 && aimed > 20, grey + " cartes grises, " + aimed + " cartes qui visent");
        }
    }
}
