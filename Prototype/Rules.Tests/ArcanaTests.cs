using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    public class ArcanaTests
    {
        private static ArcanaCombat New(out HeroUnit crapaud, out HeroUnit rat, out HeroUnit hibou, out HeroUnit serpent, params string[] foes)
        {
            var c = new ArcanaCombat(ArcanaContent.Build(), 7);
            crapaud = c.AddHero(0, ArcanaContent.Crapaud);
            rat = c.AddHero(1, ArcanaContent.Rat);
            hibou = c.AddHero(2, ArcanaContent.Hibou);
            serpent = c.AddHero(3, ArcanaContent.Serpent);
            c.Start(foes.Length == 0 ? new[] { "pendu" } : foes);
            return c;
        }

        private static void EndAll(ArcanaCombat c)
        {
            foreach (HeroUnit h in c.Heroes.ToList()) c.EndTurn(h.PlayerId);
        }

        [Fact]
        public void ChaqueClasseAQuatreCartesToujoursDisponibles()
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            Assert.Equal(4, cat.Classes.Count);
            foreach (HeroClass cls in cat.Classes.Values)
            {
                Assert.Equal(4, cls.Cards.Count);
                Assert.Equal(8, cls.Grafts.Count);
                Assert.Equal(2, cls.Grafts.Count(g => cat.Grafts[g].Trap));
                Assert.Single(cls.Cards, id => cat.Cards[id].IsUltimate);
                Assert.All(cls.Cards, id => Assert.NotEqual(PassiveKind.None, cat.Cards[id].Passive));
            }
        }

        [Fact]
        public void UneCarteJoueeEntreEnRechargePuisRevient()
        {
            ArcanaCombat c = New(out HeroUnit crapaud, out _, out _, out _);
            CardSlot peau = crapaud.Slots[1];
            Assert.True(peau.Ready);
            c.Activate(0, 1);
            Assert.Equal(3, peau.Cooldown);
            Assert.NotNull(c.CanActivate(0, 1, -1));
            EndAll(c);
            Assert.Equal(2, peau.Cooldown);
            EndAll(c);
            EndAll(c);
            Assert.True(peau.Ready);
        }

        [Fact]
        public void LesUltimesNeSontPasPretsAuPremierTour()
        {
            ArcanaCombat c = New(out HeroUnit crapaud, out _, out _, out _);
            Assert.False(crapaud.Slots[3].Ready);
        }

        [Fact]
        public void LePassifGobeMoucheAjouteDesDegatsContreUnAttaquant()
        {
            ArcanaCombat c = New(out _, out _, out _, out _);
            FoeUnit pendu = c.Foes[0];
            Assert.True(pendu.Intent.IsAttack);
            int before = pendu.Hp;
            c.Activate(0, 0, pendu.Id);
            Assert.Equal(8, before - pendu.Hp);
            Assert.Equal(1, pendu[Suit.Epee]);
        }

        [Fact]
        public void LesQuatrePresagesAlignesDeclenchentLeGrandArcane()
        {
            ArcanaCombat c = New(out _, out _, out _, out _);
            FoeUnit pendu = c.Foes[0];
            c.Activate(0, 0, pendu.Id);
            c.Activate(1, 0, pendu.Id);
            c.Activate(2, 1, pendu.Id);
            c.Activate(3, 0, pendu.Id);
            EndAll(c);
            Assert.Equal(0, c.GrandArcanes);
            c.Activate(0, 0, pendu.Id);
            EndAll(c);
            Assert.Equal(1, c.GrandArcanes);
            Assert.Equal(0, pendu.SuitTotal);
            Assert.Contains(c.Log, e => e.Kind == AEvent.GrandArcane);
        }

        [Fact]
        public void LaDissonanceDuTraitreCasseLAlignement()
        {
            ArcanaCombat c = New(out _, out _, out _, out _);
            c.TraitorPlayer = 3;
            FoeUnit pendu = c.Foes[0];
            c.Activate(0, 0, pendu.Id);
            c.Activate(1, 0, pendu.Id);
            c.Activate(2, 1, pendu.Id);
            c.Activate(3, 0, pendu.Id);
            EndAll(c);
            c.Activate(0, 0, pendu.Id);
            Assert.Null(c.UseShadow(3, ShadowOp.Dissonance, pendu.Id));
            Assert.NotNull(c.UseShadow(3, ShadowOp.Dissonance, pendu.Id));
            EndAll(c);
            Assert.Equal(0, c.GrandArcanes);
        }

        [Fact]
        public void LeSabotageEstAnonymePourLesAutres()
        {
            ArcanaCombat c = New(out HeroUnit crapaud, out _, out _, out _);
            c.TraitorPlayer = 3;
            int mark = c.Log.Count;
            Assert.Null(c.UseShadow(3, ShadowOp.Grippe, crapaud.Id, 3));
            var seen = c.VisibleTo(c.Since(mark), 0).ToList();
            Assert.Single(seen);
            Assert.StartsWith("Une ombre", seen[0].Text);
            Assert.Equal(-1, seen[0].Actor);
            Assert.Contains(c.Since(mark), e => e.Visibility == Visibility.HostOnly);
        }

        [Fact]
        public void UnNonTraitreNePeutPasUtiliserLOmbre()
        {
            ArcanaCombat c = New(out HeroUnit crapaud, out _, out _, out _);
            c.TraitorPlayer = 3;
            Assert.NotNull(c.UseShadow(0, ShadowOp.Grippe, crapaud.Id, 0));
        }

        [Fact]
        public void LaProvocationAttireLesAttaques()
        {
            ArcanaCombat c = New(out HeroUnit crapaud, out HeroUnit rat, out HeroUnit hibou, out HeroUnit serpent, "rongeur");
            c.Activate(0, 1);
            EndAll(c);
            Assert.Equal(rat.MaxHp, rat.Hp);
            Assert.Equal(hibou.MaxHp, hibou.Hp);
            Assert.Equal(serpent.MaxHp, serpent.Hp);
            Assert.True(crapaud.Hp < crapaud.MaxHp);
        }

        [Fact]
        public void LeMatEncaisseLaDette()
        {
            ArcanaCombat c = New(out _, out HeroUnit rat, out _, out _);
            FoeUnit pendu = c.Foes[0];
            c.Activate(1, 0, pendu.Id);
            EndAll(c);
            c.Activate(1, 0, pendu.Id);
            int debt = pendu[Suit.Denier];
            Assert.True(debt >= 4);
            int before = pendu.Hp;
            c.Activate(1, 3, pendu.Id);
            Assert.Equal(debt * 4, before - pendu.Hp);
            Assert.Equal(0, pendu[Suit.Denier]);
            Assert.True(rat.Armor >= debt);
        }

        [Fact]
        public void LaFaussePieceCopieLeDernierPouvoirAllie()
        {
            ArcanaCombat c = New(out _, out _, out _, out _);
            FoeUnit pendu = c.Foes[0];
            c.Activate(3, 0, pendu.Id);
            int burn = pendu[Suit.Baton];
            c.Activate(1, 2);
            Assert.True(pendu[Suit.Baton] > burn);
        }

        [Fact]
        public void LaBoutiqueOuvreTousLesTroisToursEtGreffeUnPouvoir()
        {
            ArcanaCombat c = New(out HeroUnit crapaud, out _, out _, out _);
            Assert.False(c.ShopOpen);
            EndAll(c);
            EndAll(c);
            Assert.True(c.ShopOpen);
            Assert.Equal(3, crapaud.ShopOffer.Count);
            int slot = Enumerable.Range(0, 4).First(i => c.CanGraft(crapaud.Slots[i], crapaud.ShopOffer[0]));
            Assert.Null(c.ChooseGraft(0, 0, slot));
            Assert.Single(crapaud.Slots[slot].Grafts);
            Assert.NotNull(c.ChooseGraft(0, 0, slot));
            Assert.Contains(c.Log, e => e.Kind == AEvent.GraftTaken && e.Visibility == Visibility.Public);
        }

        [Fact]
        public void LaGreffePiegeDevoreLesPresages()
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            var c = new ArcanaCombat(cat, 3);
            HeroLoadout l = HeroLoadout.Starter(cat, 0, ArcanaContent.Crapaud);
            l.Slots[0].Grafts.Add("g_gloutonnerie");
            c.AddHero(l);
            c.AddHero(1, ArcanaContent.Serpent);
            c.Start(new[] { "pendu" });
            FoeUnit pendu = c.Foes[0];
            c.Activate(1, 0, pendu.Id);
            Assert.True(pendu[Suit.Baton] > 0);
            c.Activate(0, 0, pendu.Id);
            Assert.Equal(0, pendu.SuitTotal);
        }

        [Fact]
        public void LAbsolutionPurifieUneCarteMaudite()
        {
            ArcanaCombat c = New(out HeroUnit crapaud, out _, out HeroUnit hibou, out _);
            c.TraitorPlayer = 1;
            Assert.Null(c.UseShadow(1, ShadowOp.Malefice, crapaud.Id, 0));
            Assert.True(crapaud.Slots[0].Cursed);
            Assert.False(crapaud.Slots[0].PassiveActive);
            EndAll(c);
            Assert.True(hibou.Slots[2].Ready);
            c.Activate(2, 2, crapaud.Id);
            Assert.False(crapaud.Slots[0].Cursed);
        }

        [Fact]
        public void LePapeEmpecheDeMourirCeTour()
        {
            ArcanaCombat c = New(out HeroUnit crapaud, out HeroUnit rat, out HeroUnit hibou, out HeroUnit serpent, "rongeur");
            foreach (HeroUnit h in c.Heroes) h.Hp = 1;
            hibou.Slots[3].Cooldown = 0;
            c.Activate(2, 3);
            EndAll(c);
            Assert.All(c.Heroes, h => Assert.True(h.Alive));
        }

        [Fact]
        public void MemeGraineMemeCombat()
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            string Play()
            {
                var c = new ArcanaCombat(cat, 99);
                for (int i = 0; i < 4; i++) c.AddHero(i, new[] { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent }[i]);
                c.Start("lune");
                ArcanaBot.PlayCombat(c, _ => BotStyle.Coordonne);
                return string.Join("|", c.Log.Select(e => e.Text));
            }
            Assert.Equal(Play(), Play());
        }

        [Fact]
        public void LesBotsCoordonnesBattentLePremierCombat()
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            int wins = 0;
            for (ulong seed = 1; seed <= 50; seed++)
            {
                var c = new ArcanaCombat(cat, seed);
                for (int i = 0; i < 4; i++) c.AddHero(i, new[] { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent }[i]);
                c.Start("marge");
                ArcanaBot.PlayCombat(c, _ => BotStyle.Coordonne);
                if (c.Phase == APhase.Victory) wins++;
            }
            Assert.True(wins >= 48);
        }
    }
}
