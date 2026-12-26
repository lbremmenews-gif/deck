using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Demande de Loïc du 13 décembre : « Change la mention "marquée" dans la boutique de Salem, je veux que ça fasse en sorte que la carte
    /// marquée soit obligatoirement dans ta main quand un combat commence ». Avant, la mention posait 1 Marque sur la cible.
    public class MarqueeTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();
        private static readonly string[] Classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };
        private static Mention Marquee => Cat.Mentions["marquee"];

        /// Une table de quatre héros de départ ; le deck du héros 0 passe par prep avant le combat.
        private static ArcanaCombat Fight(int seed, Action<List<CardInst>> prep)
        {
            var k = new ArcanaCombat(Cat, new Rng((ulong)seed));
            for (int i = 0; i < 4; i++)
            {
                HeroLoadout l = HeroLoadout.Starter(Cat, Classes[i]);
                if (i == 0) prep(l.Deck);
                k.AddHero(l);
            }
            k.Start("marge");
            return k;
        }

        /// Une attaque qui n'est pas dans les jeux de départ, pour la reconnaître dans la main.
        private static ArcanaCard Stranger => Cat.Cards.Values.First(d => d.Kind == CardKind.Attaque && d.Rarity == Rarity.Rare && d.Aim == Aim.Enemy);

        [Fact]
        public void La_carte_marquee_est_toujours_dans_la_main_de_depart()
        {
            for (int seed = 1; seed <= 60; seed++)
            {
                CardInst marked = null;
                // en dernier dans le deck : sans la mention, elle n'est presque jamais dans les 5 premières cartes
                ArcanaCombat k = Fight(seed, deck => { marked = new CardInst { Def = Stranger, Mention = Marquee }; deck.Add(marked); });
                Assert.Contains(marked, k.Hero(0).Hand);
                // une seule carte Marquée : la main de départ garde sa taille
                ArcanaCombat plain = Fight(seed, deck => deck.Add(new CardInst { Def = Stranger }));
                Assert.Equal(plain.Hero(0).Hand.Count, k.Hero(0).Hand.Count);
            }
        }

        [Fact]
        public void Sans_la_mention_la_carte_n_est_pas_toujours_dans_la_main()
        {
            int inHand = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                CardInst c = null;
                ArcanaCombat k = Fight(seed, deck => { c = new CardInst { Def = Stranger }; deck.Add(c); });
                if (k.Hero(0).Hand.Contains(c)) inHand++;
            }
            Assert.InRange(inHand, 1, 59);
        }

        [Fact]
        public void Plus_de_cartes_marquees_que_de_place_la_main_les_prend_toutes()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var marked = new List<CardInst>();
                ArcanaCombat k = Fight(seed, deck => { foreach (CardInst c in deck.Take(7)) { c.Mention = Marquee; marked.Add(c); } });
                HeroUnit h = k.Hero(0);
                Assert.True(h.Hand.Count >= 7, "main de départ : " + h.Hand.Count + " cartes");
                foreach (CardInst c in marked) Assert.Contains(c, h.Hand);
            }
        }

        [Fact]
        public void La_main_de_depart_ne_depasse_jamais_10_cartes()
        {
            ArcanaCombat k = Fight(3, deck =>
            {
                deck.Add(new CardInst { Def = Stranger }); deck.Add(new CardInst { Def = Stranger });
                foreach (CardInst c in deck) c.Mention = Marquee;
            });
            HeroUnit h = k.Hero(0);
            Assert.Equal(Cat.Balance.MaxHand, h.Hand.Count);
            Assert.All(h.Hand, c => Assert.True(c.Marked));
        }

        [Fact]
        public void Au_deuxieme_tour_la_pioche_redevient_normale()
        {
            ArcanaCombat k = Fight(5, deck => { foreach (CardInst c in deck.Take(7)) c.Mention = Marquee; });
            HeroUnit h = k.Hero(0);
            foreach (FoeUnit f in k.Foes) f.Intent = new Move { Op = MoveOp.AttackAll, Amount = 0 };
            for (int i = 0; i < 4; i++) k.EndTurn(i);
            Assert.True(k.Round >= 2);
            Assert.Equal(Cat.Balance.HandSize, h.Hand.Count(c => !c.Retains));
        }

        [Fact]
        public void La_carte_marquee_ne_pose_plus_de_Marque()
        {
            ArcanaCombat k = Fight(7, deck => { });
            HeroUnit h = k.Hero(0);
            ArcanaCard basic = Cat.Cards[Cat.Classes[ArcanaContent.Crapaud].Starter.First(id => Cat.Cards[id].Kind == CardKind.Attaque)];
            Assert.DoesNotContain(basic.Effects, fx => fx.Op == Op.Mark);
            FoeUnit f = k.AliveFoes.First();
            int before = f.Marks.Sum();
            h.Hand.Add(new CardInst { Def = basic, Mention = Marquee });
            h.Energy = 9;
            Assert.True(k.Play(0, h.Hand.Count - 1, f.Id));
            Assert.Equal(before, f.Marks.Sum());
        }

        /// Sur le PC (13 décembre), « [Marquée : Toujours en main au début d'un combat.] » remplissait la case du texte d'Aile Repliée jusqu'à
        /// l'œil du bas de la carte. La carte n'écrit plus que le nom de la mention ; sa bulle l'explique, comme pour les autres mots du jeu.
        [Fact]
        public void Sur_la_carte_la_mention_tient_en_un_mot_et_sa_bulle_l_explique()
        {
            var c = new CardInst { Def = Cat.Cards["dos_rond"], Mention = Marquee };
            string text = ArcanaText.Describe(null, null, c);
            Assert.EndsWith(" [Marquée]", text);
            Assert.Contains(FlowGlossary.For(text), k => k.name == "Marquée" && k.text.StartsWith("Toujours en main au début d'un combat."));
            foreach (Mention m in Cat.Mentions.Values)
            {
                string t = ArcanaText.Describe(null, null, new CardInst { Def = Cat.Cards["dos_rond"], Mention = m });
                Assert.Contains(FlowGlossary.For(t), k => k.name == m.Name && k.text.StartsWith(m.Text));
            }
            // sans mention, aucune de ces bulles
            Assert.DoesNotContain(FlowGlossary.For(ArcanaText.Describe(null, null, new CardInst { Def = Cat.Cards["dos_rond"] })), k => k.id.StartsWith("mention_"));
        }

        [Fact]
        public void Elle_se_pose_sur_toute_attaque_ou_parade_jamais_sur_un_Pouvoir_ni_une_Malediction()
        {
            Assert.True(ArcanaRun.MentionFits(Cat.Cards["dos_rond"], Marquee));          // une parade, sans cible
            Assert.True(ArcanaRun.MentionFits(Stranger, Marquee));                       // une attaque qui vise un ange
            ArcanaCard all = Cat.Cards.Values.FirstOrDefault(d => d.Kind == CardKind.Attaque && d.Aim != Aim.Enemy);
            if (all != null) Assert.True(ArcanaRun.MentionFits(all, Marquee));           // une attaque sans cible (tous les anges)
            Assert.False(ArcanaRun.MentionFits(Cat.Cards.Values.First(d => d.Kind == CardKind.Pouvoir), Marquee));
            Assert.False(ArcanaRun.MentionFits(Cat.Cards.Values.First(d => d.Kind == CardKind.Malediction), Marquee));
            Assert.Equal("Toujours en main au début d'un combat.", Marquee.Text);
        }
    }
}
