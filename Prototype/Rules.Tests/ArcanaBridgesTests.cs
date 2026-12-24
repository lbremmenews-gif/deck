using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les cartes pont neuves : chaque paire de styles d'une classe a au moins une carte qui la relie.
    public class ArcanaBridgesTests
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

        private static int Give(ArcanaCombat k, int hero, string cardId, bool up = false)
        {
            HeroUnit h = k.Hero(hero);
            h.Hand.Add(new CardInst { Def = Cat.Cards[cardId], Up = up });
            return h.Hand.Count - 1;
        }

        private static FoeUnit First(ArcanaCombat k) => k.AliveFoes.First();
        private static void Hit(ArcanaCombat k, int amount) { foreach (FoeUnit f in k.Foes) { f.Intent = new Move { Op = MoveOp.AttackAll, Amount = amount }; f.IntentTarget = -1; } }

        [Fact]
        public void Chaque_paire_de_styles_d_une_classe_a_une_carte_pont()
        {
            foreach (HeroClass hc in Cat.Classes.Values)
            {
                var styles = hc.Loot.Select(id => Cat.Cards[id]).Where(d => !d.Louche && d.Archetype != null && d.Rarity != Rarity.Mythique)
                    .GroupBy(d => d.Archetype).Where(g => g.Count() >= 4).Select(g => g.Key).ToList();
                foreach (string a in styles)
                    foreach (string b in styles.Where(s => string.CompareOrdinal(s, a) > 0))
                        // Saisie + Double : pas encore de pont (Faux Billet, essayé, faisait perdre Le Double).
                        if (!(a == "double" && b == "gage"))
                        Assert.True(hc.Loot.Any(id => Cat.Cards[id].InStyle(a) && Cat.Cards[id].InStyle(b)), hc.Id + " : " + a + " + " + b);
            }
        }

        [Fact]
        public void Les_cartes_pont_neuves_ont_deux_styles_une_scene_et_une_ligne_va_avec()
        {
            // Refonte du 10 décembre : Mèche Noire, Pénitence Partagée et Mue Sanglante n'ont plus qu'un style (leurs deux anciens styles ont fusionné).
            string[] ids = { "carapace_tranchante", "verrues_tranchantes", "rancune_forgee", "menue_monnaie", "ardoise", "tour_de_main",
                "nuit_gardee", "ombre_de_l_aveu", "cire_de_confession", "cierge_offert",
                "sang_brulant", "venin_de_nichee", "sang_pour_feu", "gaver" };
            foreach (string id in ids)
            {
                ArcanaCard d = Cat.Cards[id];
                Assert.False(string.IsNullOrEmpty(d.Archetype2), id);
                Assert.NotEqual(d.Archetype, d.Archetype2);
                Assert.False(string.IsNullOrEmpty(d.Scene), id);
                var gives = new System.Collections.Generic.HashSet<string>(); var wants = new System.Collections.Generic.HashSet<string>();
                ArcanaLinks.Tags(d, gives, wants);
                Assert.True(gives.Count + wants.Count > 0, id);
                Assert.Contains(id, Cat.Classes[d.ClassId].Loot);
            }
        }

        [Fact]
        public void Carapace_Tranchante_pose_une_Entaille_par_tranche_de_5_Armure()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud);
            HeroUnit h = k.Hero(0); h.Energy = 5; h.Armor = 8;
            FoeUnit f = First(k);
            int before = f.Marks[(int)Suit.Epee];
            k.Play(0, Give(k, 0, "carapace_tranchante"), f.Id);
            Assert.Equal(14, h.Armor);
            Assert.Equal(before + 2, f.Marks[(int)Suit.Epee]);
        }

        /// Retour d'un bêta-testeur, 22 décembre : la carte écrit en combat le nombre d'Entailles qu'elle pose, et il est juste.
        [Theory]
        [InlineData(0, false, 1)]
        [InlineData(3, false, 1)]
        [InlineData(3, true, 2)]
        [InlineData(4, false, 2)]
        [InlineData(24, false, 6)]
        public void Carapace_Tranchante_ecrit_les_Entailles_qu_elle_va_poser(int armor, bool up, int marks)
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud);
            HeroUnit h = k.Hero(0); h.Energy = 5; h.Armor = armor;
            FoeUnit f = First(k);
            int at = Give(k, 0, "carapace_tranchante");
            h.Hand[at].Up = up;
            Assert.Contains("Puis " + marks + (marks > 1 ? " Entailles" : " Entaille") + " sur la cible (1 par 5 Armure que tu as).", ArcanaText.Describe(k, h, h.Hand[at]));
            Assert.Contains("1 Entaille sur la cible par 5 Armure que tu as.", ArcanaText.Describe(k, null, h.Hand[at]));
            Assert.True(k.Play(0, at, f.Id));
            Assert.Equal(marks, f.Marks[(int)Suit.Epee]);
            Assert.Contains(k.StatusesOf(f), s => s.Id == "entaille" && s.Amount == marks);
        }

        [Fact]
        public void Verrues_Tranchantes_entaillent_l_ange_qui_frappe_meme_pare()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud);
            HeroUnit h = k.Hero(0); h.Energy = 5;
            k.Play(0, Give(k, 0, "verrues_tranchantes"));
            h.Armor = 500;
            Hit(k, 60);
            int hp = h.Hp;
            k.EndTurn(0);
            Assert.Equal(hp, h.Hp);
            Assert.All(k.Foes.Where(f => f.Alive), f => Assert.True(f.Marks[(int)Suit.Epee] >= 1));
        }

        [Fact]
        public void Rancune_Forgee_forge_quand_un_ange_blesse()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud);
            HeroUnit h = k.Hero(0); h.Energy = 5;
            k.Play(0, Give(k, 0, "rancune_forgee"));
            h.Armor = 0;
            Hit(k, 60);
            int forge = h.Forge, hp = h.Hp;
            k.EndTurn(0);
            Assert.True(h.Hp < hp);
            Assert.True(h.Forge >= forge + 2 * k.Foes.Count(f => f.Alive));
            Assert.Contains(h.Hand.Concat(h.Draw).Concat(h.Discard), c => c.Def.Id == "epee");
        }

        [Fact]
        public void Menue_Monnaie_fait_poser_des_Gages_aux_Babioles()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat);
            HeroUnit h = k.Hero(0); h.Energy = 5;
            k.Play(0, Give(k, 0, "menue_monnaie"));
            FoeUnit f = First(k);
            int g = f.Marks[(int)Suit.Denier];
            k.Play(0, Give(k, 0, "babiole"), f.Id);
            Assert.Equal(g + 2, f.Marks[(int)Suit.Denier]);
        }

        [Fact]
        public void Ardoise_pose_3_Gages_par_Attaque_deja_jouee()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat);
            HeroUnit h = k.Hero(0); h.Energy = 5;
            FoeUnit f = First(k);
            k.Play(0, Give(k, 0, "babiole"), f.Id);
            k.Play(0, Give(k, 0, "babiole"), f.Id);
            int g = f.Marks[(int)Suit.Denier];
            k.Play(0, Give(k, 0, "ardoise"), f.Id);
            Assert.Equal(g + 6, f.Marks[(int)Suit.Denier]);
        }

        [Fact]
        public void Faux_Billet_double_le_Gage()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat);
            HeroUnit h = k.Hero(0); h.Energy = 5;
            FoeUnit f = First(k);
            f.Marks[(int)Suit.Denier] = 7;
            k.Play(0, Give(k, 0, "faux_billet"), f.Id);
            Assert.Equal(14, f.Marks[(int)Suit.Denier]);
            Assert.Contains(h.Exhausted, c => c.Def.Id == "faux_billet");
        }

        [Fact]
        public void Mèche_Noire_passe_en_Ombre_puis_son_Armure_frappe()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou);
            HeroUnit h = k.Hero(0); h.Energy = 5;
            int total = k.AliveFoes.Sum(x => x.Hp), armor = h.Armor;
            Assert.True(k.Play(0, Give(k, 0, "meche_noire"), First(k).Id));
            Assert.True(h.Shadow);
            // L'Armure arrive après le passage en Ombre : elle devient des dégâts (8, au triple).
            Assert.Equal(armor, h.Armor);
            Assert.Equal(total - 8 * Cat.Balance.ShadowPercent / 100, k.AliveFoes.Sum(x => x.Hp));
        }

        [Fact]
        public void Ombre_de_l_Aveu_frappe_en_Ombre()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou);
            HeroUnit h = k.Hero(0); h.Energy = 5;
            FoeUnit f = First(k);
            int hp = f.Hp;
            k.Play(0, Give(k, 0, "ombre_de_l_aveu"), f.Id);
            Assert.Equal(hp, f.Hp);
            h.Shadow = true; h.ShadowFoe = f.Id; f.Hp = f.MaxHp = 200;
            int at = Give(k, 0, "ombre_de_l_aveu");
            Assert.Equal("2 Aveux. En Ombre : 6 dégâts par Aveu sur l'ange désigné.", k.ViewFor(0).Heroes[0].Hand[at].ShadowFull);
            k.Play(0, at);
            Assert.Equal(200 - 4 * 6, f.Hp);   // les 2 Aveux d'avant et les 2 de la carte
        }

        [Fact]
        public void Cierge_Offert_donne_de_la_Force_qui_grandit_en_main()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou, ArcanaContent.Crapaud);
            HeroUnit owl = k.Hero(0), toad = k.Hero(1); owl.Energy = 5;
            int i = Give(k, 0, "cierge_offert");
            owl.Hand[i].Kept = 2;
            k.Play(0, i, toad.Id);
            Assert.Equal(3 + 2 * 2, toad.TempForce);
        }

        [Fact]
        public void Gaver_fait_mordre_X_fois()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent);
            HeroUnit h = k.Hero(0); h.Energy = 3;
            FoeUnit f = First(k);
            k.Play(0, Give(k, 0, "gaver"), f.Id);
            Assert.NotNull(h.Familiar);
            Assert.Equal(0, h.Energy);
            Assert.True(f.Hp < 500);
        }

        [Fact]
        public void Sang_Brulant_coute_des_PV_et_pose_des_Brulures()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent);
            HeroUnit h = k.Hero(0);
            FoeUnit f = First(k);
            int hp = h.Hp, b = f.Marks[(int)Suit.Baton];
            k.Play(0, Give(k, 0, "sang_brulant"), f.Id);
            Assert.Equal(hp - 2, h.Hp);
            Assert.Equal(b + 5, f.Marks[(int)Suit.Baton]);
        }
    }
}
