using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Refonte du gameplay des cartes (demande de Loïc du 10 décembre : « on ne réfléchit pas, on balance les cartes dans n'importe quel ordre
    /// et ça marche », « les explications des cartes semblent trop compliquées », « ça part dans tous les sens »).
    /// Ces tests gardent les règles d'écriture de la refonte : trois styles par héros, des textes courts, une amélioration qui sert toujours,
    /// un chiffre écrit pour chaque chiffre qui monte, et plus de carte à 1 énergie qui tombe à 0.
    public class RefonteCartesTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();
        private static readonly string[] Four = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };
        private static readonly string[] Six = ArcanaContent.AllClasses;

        /// Les cartes qu'un joueur peut gagner, améliorer et jouer : ni jeton, ni louche, ni souvenir interdit, ni injouable.
        private static IEnumerable<ArcanaCard> Playable(IEnumerable<string> classes) =>
            Cat.Cards.Values.Where(d => classes.Contains(d.ClassId) && d.Rarity != Rarity.Jeton && d.Rarity != Rarity.Interdit && !d.Louche && !d.Unplayable && d.Kind != CardKind.Malediction);

        private static bool Grows(ArcanaCard d, Fx f) => !f.NoUp && f.Amount > 0 && ArcanaCombat.Upgradable(f.Op) && !d.UpCost;

        [Fact]
        public void Trois_styles_par_heros_et_chaque_style_a_son_bagage()
        {
            foreach (string cls in Four)
            {
                List<StyleInfo> styles = Cat.Styles.Values.Where(s => s.ClassId == cls).ToList();
                Assert.Equal(3, styles.Count);
                foreach (StyleInfo s in styles)
                {
                    Assert.Equal(3, s.Pack.Count);
                    Assert.All(s.Pack, id => Assert.True(Cat.Cards[id].InStyle(s.Id), s.Id + " : " + id));
                    // Assez de cartes pour remplir des paquets de 3 pendant toute la partie.
                    Assert.True(Cat.Classes[cls].Loot.Count(id => Cat.Cards[id].InStyle(s.Id) && !Cat.Cards[id].Louche) >= 11, s.Id);
                }
                // Toutes les cartes à gagner appartiennent à un de ces trois styles (ou sont louches).
                Assert.All(Cat.Classes[cls].Loot.Select(id => Cat.Cards[id]).Where(d => !d.Louche),
                    d => Assert.Contains(styles, s => s.Id == d.Archetype));
            }
        }

        [Fact]
        public void Chaque_amelioration_change_quelque_chose()
        {
            var k = new ArcanaCombat(Cat, new Rng(1));
            var bad = new List<string>();
            foreach (ArcanaCard d in Playable(Six))
            {
                var plain = new CardInst { Def = d };
                var up = new CardInst { Def = d, Up = true };
                bool cheaper = ArcanaCombat.PrintedCost(up) < ArcanaCombat.PrintedCost(plain);
                bool bigger = d.Kind == CardKind.Pouvoir ? !d.UpCost : d.Effects.Any(f => Grows(d, f));
                bool keeps = d.UpKeep && d.Exhaust;
                if (!(cheaper || bigger || keeps || d.CostX && d.Effects.Any(f => Grows(d, f)))) bad.Add(d.Id);
            }
            Assert.True(bad.Count == 0, "l'amélioration ne change rien : " + string.Join(", ", bad));
        }

        [Fact]
        public void Chaque_chiffre_qui_monte_est_ecrit_sur_la_carte()
        {
            var bad = new List<string>();
            foreach (ArcanaCard d in Playable(Six))
            {
                for (int i = 0; i < d.Effects.Count; i++)
                    // « En Ombre : frappe deux fois » : le second coup reprend le chiffre déjà écrit.
                    if (Grows(d, d.Effects[i]) && d.Kind != CardKind.Pouvoir
                        && !Enumerable.Range(0, i).Any(j => d.Effects[j].Op == d.Effects[i].Op && d.Effects[j].Amount == d.Effects[i].Amount && d.Text.Contains("{" + j + "}") && d.Text.Contains("deux fois")))
                        if (!d.Text.Contains("{" + i + "}")) bad.Add(d.Id + " (effet " + i + ")");
                if (d.Kind == CardKind.Pouvoir && !d.UpCost && !d.Text.Contains("{p}")) bad.Add(d.Id + " ({p})");
            }
            Assert.True(bad.Count == 0, "chiffre qui monte sans être écrit : " + string.Join(", ", bad));
        }

        [Fact]
        public void Les_textes_sont_courts()
        {
            var bad = new List<string>();
            foreach (ArcanaCard d in Playable(Six))
            {
                int words = d.Text.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Count(w => w.Any(char.IsLetterOrDigit));
                if (words > 20) bad.Add(d.Id + " (" + words + ")");
            }
            Assert.True(bad.Count == 0, "textes trop longs : " + string.Join(", ", bad));
            // En moyenne, une douzaine de mots (avant la refonte : jusqu'à 30 mots, 37 mots-clés).
            foreach (string cls in Six)
            {
                double avg = Playable(new[] { cls }).Average(d => d.Text.Split(' ').Length);
                Assert.True(avg <= 12.5, cls + " : moyenne " + avg);
            }
        }

        [Fact]
        public void Une_carte_a_une_energie_ne_tombe_jamais_a_zero()
        {
            var k = new ArcanaCombat(Cat, new Rng(1));
            HeroUnit h = k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Rat));
            foreach (ArcanaCard d in Cat.Cards.Values.Where(d => d.Cost >= 1 && !d.CostX && d.Kind != CardKind.Pouvoir && d.CostRule == CostRule.None))
                foreach (Mention m in Cat.Mentions.Values)
                    Assert.True(k.CostOf(h, new CardInst { Def = d, Up = true, Mention = m }) >= 1, d.Id + " " + m.Id);
            // Vive et Brouillonne ne vont que sur une carte à 2 ou plus.
            Assert.False(ArcanaRun.MentionFits(Cat.Cards["langue"], Cat.Mentions["vive"]));
            Assert.True(ArcanaRun.MentionFits(Cat.Cards["coup_de_tete"], Cat.Mentions["vive"]));
        }

        [Fact]
        public void Le_Rat_recoit_ses_Babioles_au_debut_du_combat_pas_a_chaque_tour()
        {
            var k = new ArcanaCombat(Cat, new Rng(4));
            k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Rat));
            k.Start("marge");
            HeroUnit h = k.Hero(0);
            Assert.Equal(2, h.Hand.Count(c => c.Def.Id == "babiole"));
            foreach (FoeUnit f in k.AliveFoes) { f.Intent = new Move { Op = MoveOp.Wait }; f.IntentTarget = -1; }
            h.Hand.RemoveAll(c => c.Def.Id == "babiole");
            k.EndTurn(0);
            if (!k.Over) Assert.Equal(0, h.Hand.Count(c => c.Def.Id == "babiole"));
        }

        [Fact]
        public void Final_compte_les_cartes_jouees_avant_lui_donc_l_ordre_compte()
        {
            var k = new ArcanaCombat(Cat, new Rng(4));
            k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Rat));
            k.Start("marge");
            HeroUnit h = k.Hero(0);
            h.Energy = 9;
            FoeUnit f = k.AliveFoes.First();
            f.Hp = f.MaxHp = 500; f.Armor = 0;
            h.Hand.Clear();
            h.Hand.Add(new CardInst { Def = Cat.Cards["final"] });
            int hp = f.Hp;
            Assert.True(k.Play(0, 0, f.Id));
            Assert.Equal(hp - 4, f.Hp);
            // Deux petites cartes d'abord, le Final ensuite : 4 + 2 × 4.
            h.Hand.Add(new CardInst { Def = Cat.Cards["croche_patte"] });
            h.Hand.Add(new CardInst { Def = Cat.Cards["flechette"] });
            h.Hand.Add(new CardInst { Def = Cat.Cards["final"] });
            Assert.True(k.Play(0, h.Hand.FindIndex(c => c.Def.Id == "croche_patte"), f.Id));
            Assert.True(k.Play(0, h.Hand.FindIndex(c => c.Def.Id == "flechette"), f.Id));
            hp = f.Hp;
            Assert.True(k.Play(0, h.Hand.FindIndex(c => c.Def.Id == "final"), f.Id));
            // Le premier Final et les deux petites cartes comptent : 3 cartes jouées avant lui.
            Assert.Equal(hp - (4 + 3 * 4), f.Hp);
        }

        [Fact]
        public void Une_carte_Muee_qui_se_garde_amelioree_ne_part_plus()
        {
            var k = new ArcanaCombat(Cat, new Rng(4));
            k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Serpent));
            k.Start("marge");
            HeroUnit h = k.Hero(0);
            h.Energy = 9;
            FoeUnit f = k.AliveFoes.First();
            f.Marks[(int)Suit.Baton] = 3;
            h.Hand.Add(new CardInst { Def = Cat.Cards["catalyseur"], Up = true });
            Assert.True(k.Play(0, h.Hand.Count - 1, f.Id));
            Assert.Equal(6, f.Marks[(int)Suit.Baton]);
            Assert.DoesNotContain(h.Exhausted, c => c.Def.Id == "catalyseur");
            Assert.Contains(h.Discard, c => c.Def.Id == "catalyseur");
            Assert.Equal("Double la Brûlure de la cible.", ArcanaText.Describe(k, h, new CardInst { Def = Cat.Cards["catalyseur"], Up = true }));
        }
    }
}
