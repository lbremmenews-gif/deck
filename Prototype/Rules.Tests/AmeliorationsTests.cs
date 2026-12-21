using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Retour de Loïc du 11 décembre : « certaines cartes n'ont pas d'amélioration » (à l'hôtel, La Cloche et La Cloche+ : même texte, même coût).
    /// Les garde-fous de la refonte ne regardaient que les cartes de classe : les souvenirs interdits, les cartes louches, les cartes OVNI
    /// et les Atouts passaient à côté. Ici, TOUTE carte qui peut entrer dans un deck a une amélioration qui change vraiment quelque chose,
    /// et ce changement se lit sur la carte : son texte ou son coût.
    public class AmeliorationsTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();
        private static readonly string[] Classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        /// Tout ce qu'on peut améliorer : ni jeton (créé en combat, jamais dans un deck), ni malédiction (l'hôtel la refuse).
        private static IEnumerable<ArcanaCard> Deckable() =>
            Cat.Cards.Values.Where(d => d.Rarity != Rarity.Jeton && d.Kind != CardKind.Malediction);

        private static ArcanaCombat Fight()
        {
            var k = new ArcanaCombat(Cat, new Rng(42));
            for (int i = 0; i < 4; i++) k.AddHero(HeroLoadout.Starter(Cat, Classes[i]));
            k.Start("marge");
            return k;
        }

        /// Met la carte dans la main du héros 0, avec de quoi la payer, et rend sa place dans la main.
        private static int Give(ArcanaCombat k, string cardId, bool up)
        {
            HeroUnit h = k.Hero(0);
            h.Hand.Add(new CardInst { Def = Cat.Cards[cardId], Up = up });
            h.Energy = 9;
            return h.Hand.Count - 1;
        }

        [Fact]
        public void Toute_carte_de_deck_a_une_amelioration_qui_se_lit_sur_la_carte()
        {
            var k = new ArcanaCombat(Cat, new Rng(1));
            var bad = new List<string>();
            int n = 0;
            foreach (ArcanaCard d in Deckable())
            {
                n++;
                var plain = new CardInst { Def = d };
                var up = new CardInst { Def = d, Up = true };
                bool cheaper = ArcanaCombat.PrintedCost(up) < ArcanaCombat.PrintedCost(plain);
                bool seen = cheaper || ArcanaText.Describe(k, null, plain) != ArcanaText.Describe(k, null, up);
                bool real = cheaper
                    || d.Effects.Any(f => k.Value(up, f) != k.Value(plain, f))
                    || (d.Kind == CardKind.Pouvoir && d.Passive != PassiveKind.None && !d.UpCost)
                    || (d.Exhaust && d.UpKeep);
                if (!real) bad.Add(d.Id + " (l'amélioration ne change rien)");
                else if (!seen) bad.Add(d.Id + " (l'amélioration ne se lit pas sur la carte)");
                // Jamais plus chère, jamais sous 1 énergie pour une carte qui en coûtait 1 ou plus (sauf un Pouvoir).
                Assert.True(ArcanaCombat.PrintedCost(up) <= ArcanaCombat.PrintedCost(plain), d.Id);
                if (d.Cost >= 1 && d.Kind != CardKind.Pouvoir) Assert.True(ArcanaCombat.PrintedCost(up) >= 1, d.Id);
            }
            Assert.True(n > 300, "cartes vues : " + n);
            Assert.True(bad.Count == 0, string.Join(", ", bad));
        }

        [Fact]
        public void Aucun_chiffre_ne_monte_sans_etre_ecrit_sur_la_carte()
        {
            var k = new ArcanaCombat(Cat, new Rng(1));
            var bad = new List<string>();
            foreach (ArcanaCard d in Deckable())
            {
                var plain = new CardInst { Def = d };
                var up = new CardInst { Def = d, Up = true };
                for (int i = 0; i < d.Effects.Count; i++)
                {
                    Fx f = d.Effects[i];
                    if (k.Value(up, f) == k.Value(plain, f) || d.Text.Contains("{" + i + "}")) continue;
                    // Un Pouvoir joué une fois (Verrues, Colère Froide) écrit son chiffre avec {p} : il doit dire le même chiffre que l'effet.
                    if (d.Kind == CardKind.Pouvoir && d.Passive == PassiveKind.None && d.Text.Contains("{p}")
                        && d.PassiveValue == k.Value(plain, f) && d.PassiveValue + Math.Max(1, d.PassiveValue / 2) == k.Value(up, f)) continue;
                    // « En Ombre : frappe deux fois » : le second coup reprend le chiffre déjà écrit.
                    if (Enumerable.Range(0, i).Any(j => d.Effects[j].Op == f.Op && d.Effects[j].Amount == f.Amount && d.Text.Contains("{" + j + "}") && d.Text.Contains("deux fois"))) continue;
                    bad.Add(d.Id + " (effet " + i + ")");
                }
                if (d.Kind == CardKind.Pouvoir && d.Passive != PassiveKind.None && !d.UpCost && !d.Text.Contains("{p}")) bad.Add(d.Id + " ({p})");
                // Et l'inverse : un chiffre écrit avec une accolade doit exister (pas de « {3} » resté tel quel sur une carte).
                string shown = ArcanaText.Describe(k, null, up);
                if (shown.Contains("{") || shown.Contains("}")) bad.Add(d.Id + " (accolade : " + shown + ")");
            }
            Assert.True(bad.Count == 0, "chiffre qui monte sans être écrit : " + string.Join(", ", bad));
        }

        /// Une carte « Mue » qui se garde une fois améliorée perd bien le mot sur la carte.
        [Fact]
        public void Une_carte_qui_ne_se_Mue_plus_ne_le_dit_plus()
        {
            var k = new ArcanaCombat(Cat, new Rng(1));
            foreach (ArcanaCard d in Deckable().Where(d => d.UpKeep))
            {
                Assert.True(d.Exhaust, d.Id + " : se garder n'a de sens que pour une carte qui se Mue");
                Assert.Contains("Mue.", ArcanaText.Describe(k, null, new CardInst { Def = d }));
                Assert.DoesNotContain("Mue.", ArcanaText.Describe(k, null, new CardInst { Def = d, Up = true }));
            }
        }

        /// L'hôtel écrit sous la carte améliorée ce qu'elle gagne, en clair : toute carte a sa phrase, et elle dit vrai.
        [Fact]
        public void Chaque_amelioration_se_dit_en_une_phrase()
        {
            var k = new ArcanaCombat(Cat, new Rng(1));
            foreach (ArcanaCard d in Deckable())
            {
                string gain = ArcanaText.UpgradeGain(k, new CardInst { Def = d });
                Assert.False(string.IsNullOrWhiteSpace(gain), d.Id);
                Assert.True(char.IsUpper(gain[0]) || char.IsDigit(gain[0]), d.Id + " : " + gain);
                Assert.EndsWith(".", gain);
                Assert.Equal("", ArcanaText.UpgradeGain(k, new CardInst { Def = d, Up = true }));
            }
            string Gain(string id) => ArcanaText.UpgradeGain(k, new CardInst { Def = Cat.Cards[id] });
            Assert.Equal("4 au lieu de 3.", Gain("la_cloche"));
            Assert.Equal("Coûte 1 énergie au lieu de 2.", Gain("neuf_heures"));
            Assert.Equal("Elle ne se Mue plus.", Gain("vases"));
            Assert.Equal("8 au lieu de 6, 6 au lieu de 4.", Gain("coup_d_enclume"));
            Assert.Equal("11 au lieu de 8, X compte 1 de plus.", Gain("geyser"));
            Assert.Equal("7 au lieu de 5.", Gain("pas_pesant"));
            Assert.Equal("Coûte 0 énergie au lieu de 1.", Gain("cuir_epais"));
            // Une malédiction ne s'améliore pas : pas de phrase.
            Assert.Equal("", ArcanaText.UpgradeGain(k, new CardInst { Def = Cat.Cards["stigmate"] }));
            // le Trophée a déjà grandi (+4) : le gain se compte sur ce qu'il fait vraiment (il disparaissait, ou annonçait une baisse)
            Assert.Equal("17 au lieu de 13.", ArcanaText.UpgradeGain(k, new CardInst { Def = Cat.Cards["trophee"], Perm = 4 }));
        }

        // ---------------------------------------------------------------- les cartes corrigées le 11 décembre, jouées pour de vrai

        [Theory]
        [InlineData(false, 3)]
        [InlineData(true, 4)]
        public void La_Cloche_fait_piocher_tout_le_monde(bool up, int cards)
        {
            ArcanaCombat k = Fight();
            int[] before = k.Heroes.Select(h => h.Hand.Count).ToArray();
            Assert.True(k.Play(0, Give(k, "la_cloche", up)));
            // (la main ne dépasse jamais 10 cartes : le Rat, avec ses Babioles, s'y arrête)
            for (int i = 0; i < 4; i++) Assert.Equal(Math.Min(Cat.Balance.MaxHand, before[i] + cards), k.Hero(i).Hand.Count);
            Assert.Equal(before[0] + cards, k.Hero(0).Hand.Count);
        }

        [Theory]
        [InlineData(false, 3)]
        [InlineData(true, 4)]
        public void Le_Signal_des_soucoupes_pose_ses_quatre_Marques(bool up, int marks)
        {
            ArcanaCombat k = Fight();
            FoeUnit f = k.AliveFoes.First();
            int[] before = (int[])f.Marks.Clone();
            Assert.True(k.Play(0, Give(k, "signal_ovni", up), f.Id));
            for (int s = 0; s < 4; s++) Assert.True(f.Marks[s] - before[s] >= marks, "Marque " + s + " : " + (f.Marks[s] - before[s]));
            Assert.Contains(marks + " de chacune", ArcanaText.Describe(k, null, new CardInst { Def = Cat.Cards["signal_ovni"], Up = up }));
        }

        [Theory]
        [InlineData(false, 14)]
        [InlineData(true, 20)]
        public void Charite_Aveugle_soigne_le_plus_blesse(bool up, int heal)
        {
            ArcanaCombat k = Fight();
            HeroUnit w = k.Hero(2);
            w.Hp -= 30;   // une blessure de ce combat : la seule qu'une carte sait soigner
            int before = w.Hp;
            Assert.True(k.Play(0, Give(k, "charite_aveugle", up)));
            Assert.Equal(before + heal, w.Hp);
        }

        [Theory]
        [InlineData(false, 2)]
        [InlineData(true, 3)]
        public void Le_Bocal_rend_toute_la_table_Glissante(bool up, int slip)
        {
            ArcanaCombat k = Fight();
            Assert.True(k.Play(0, Give(k, "le_bocal", up)));
            Assert.All(k.Heroes, h => Assert.Equal(slip, h.Slip));
        }

        [Theory]
        [InlineData("tapage", false, 2)]
        [InlineData("tapage", true, 3)]
        [InlineData("lacher_les_eaux", false, 2)]
        [InlineData("lacher_les_eaux", true, 3)]
        public void Les_cartes_louches_a_energie_en_donnent_plus_ameliorees(string id, bool up, int energy)
        {
            ArcanaCombat k = Fight();
            int at = Give(k, id, up);
            Assert.True(k.Play(0, at));
            Assert.Equal(9 + energy, k.Hero(0).Energy);
        }

        [Theory]
        [InlineData("sonde", false, 2, 1)]
        [InlineData("sonde", true, 3, 1)]
        [InlineData("tribut", false, 2, -1)]
        [InlineData("tribut", true, 3, -1)]
        [InlineData("os_a_ronger", false, 3, -1)]
        [InlineData("os_a_ronger", true, 4, -1)]
        [InlineData("oeil_taupe", false, 1, 0)]
        [InlineData("oeil_taupe", true, 2, 0)]
        public void Les_cartes_qui_piochent_piochent_plus_ameliorees(string id, bool up, int cards, int target)
        {
            ArcanaCombat k = Fight();
            int at = Give(k, id, up);
            int before = k.Hero(0).Hand.Count - 1;   // la carte jouée quitte la main
            Assert.True(k.Play(0, at, target));
            Assert.Equal(before + cards, k.Hero(0).Hand.Count);
        }

        [Theory]
        [InlineData(false, 1)]
        [InlineData(true, 2)]
        public void Main_Basse_empoche_le_Gage_et_pioche(bool up, int cards)
        {
            ArcanaCombat k = Fight();
            FoeUnit f = k.AliveFoes.First();
            f.Marks[(int)Suit.Denier] = 9;
            int at = Give(k, "main_basse", up);
            int before = k.Hero(0).Hand.Count - 1;
            int armor = k.Hero(0).Armor;
            Assert.True(k.Play(0, at, f.Id));
            Assert.Equal(0, f.Marks[(int)Suit.Denier]);
            Assert.Equal(armor + 9, k.Hero(0).Armor);
            Assert.Equal(before + cards, k.Hero(0).Hand.Count);
        }

        [Theory]
        [InlineData(false, 1)]
        [InlineData(true, 2)]
        public void A_toi_de_jouer_fait_piocher_l_allie(bool up, int cards)
        {
            ArcanaCombat k = Fight();
            int at = Give(k, "a_toi", up);
            int before = k.Hero(1).Hand.Count, energy = k.Hero(1).Energy;
            Assert.True(k.Play(0, at, 1));
            Assert.Equal(before + cards, k.Hero(1).Hand.Count);
            Assert.Equal(energy + 9, k.Hero(1).Energy);
            Assert.Equal(0, k.Hero(0).Energy);
        }

        /// Améliorées, ces quatre cartes ne se Muent plus : elles vont à la défausse et reviendront dans le même combat.
        [Theory]
        [InlineData("vases", 1)]
        [InlineData("coup_de_theatre", -1)]
        [InlineData("la_moufle", 1)]
        [InlineData("la_laisse", -2)]
        public void Amelioree_la_carte_ne_se_Mue_plus(string id, int target)
        {
            foreach (bool up in new[] { false, true })
            {
                ArcanaCombat k = Fight();
                HeroUnit h = k.Hero(0);
                int at = Give(k, id, up);
                CardInst c = h.Hand[at];
                Assert.True(k.Play(0, at, target == -2 ? k.AliveFoes.First().Id : target), id);
                Assert.Equal(!up, h.Exhausted.Contains(c));
                Assert.Equal(up, h.Discard.Contains(c) || h.Draw.Contains(c) || h.Hand.Contains(c));
            }
        }

        [Fact]
        public void Neuf_Heures_amelioree_coute_une_energie()
        {
            ArcanaCombat k = Fight();
            ArcanaCard d = Cat.Cards["neuf_heures"];
            Assert.Equal(2, ArcanaCombat.PrintedCost(new CardInst { Def = d }));
            Assert.Equal(1, ArcanaCombat.PrintedCost(new CardInst { Def = d, Up = true }));
            Assert.Equal(1, k.CostOf(k.Hero(0), new CardInst { Def = d, Up = true }));
        }

        /// Le souvenir interdit s'annonce avec ses vrais chiffres : avant, le texte brut montrait « {0} Armure ».
        [Fact]
        public void Aucun_texte_de_carte_ne_montre_d_accolade()
        {
            var k = new ArcanaCombat(Cat, new Rng(1));
            foreach (ArcanaCard d in Cat.Cards.Values)
            {
                string s = ArcanaText.Describe(k, null, new CardInst { Def = d });
                Assert.False(s.Contains("{") || s.Contains("}"), d.Id + " : " + s);
            }
        }
    }
}
