using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// La refonte des cartes : cinq raretés, cartes propres à chaque classe, Forge, Double, Cierges, Sang, cartes d'équipe.
    public class ArcanaPlansTests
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

        private static int Give(ArcanaCombat k, int hero, string cardId, bool up = false)
        {
            HeroUnit h = k.Hero(hero);
            h.Hand.Add(new CardInst { Def = Cat.Cards[cardId], Up = up });
            return h.Hand.Count - 1;
        }

        private static int Find(ArcanaCombat k, int hero, string cardId) => k.Hero(hero).Hand.FindIndex(c => c.Def.Id == cardId);
        private static FoeUnit First(ArcanaCombat k) => k.AliveFoes.First();
        private static void EndAll(ArcanaCombat k) { foreach (HeroUnit h in k.Heroes.ToList()) k.EndTurn(h.Id); }

        // ---------- Raretés et identité des classes ----------

        [Fact]
        public void Cinq_raretes_dans_chaque_classe_et_aucune_carte_commune_a_deux_classes()
        {
            Assert.Empty(Cat.Neutral);
            foreach (HeroClass h in Cat.Classes.Values)
            {
                foreach (Rarity r in ArcanaRun.Tiers)
                    Assert.True(h.Loot.Count(id => Cat.Cards[id].Rarity == r && !Cat.Cards[id].Louche) >= 2, h.Id + " " + r);
                Assert.Equal(2, h.Loot.Count(id => Cat.Cards[id].Rarity == Rarity.Mythique));
                Assert.All(h.Loot.Concat(h.Starter), id => Assert.Equal(h.Id, Cat.Cards[id].ClassId));
            }
            // Les cartes de départ ne sont plus les mêmes d'une classe à l'autre, même sous un autre nom.
            List<string> sigs = Cat.Classes.Values.SelectMany(h => h.Starter.Distinct().Select(id => Cat.Cards[id]))
                .Select(d => d.Cost + "|" + d.Kind + "|" + string.Join(";", d.Effects.Select(f => f.Op + ":" + f.Amount + ":" + f.Hits + ":" + f.Sel + ":" + f.Scale + ":" + f.Suit))).ToList();
            Assert.Equal(sigs.Count, sigs.Distinct().Count());
        }

        [Fact]
        public void Plus_c_est_rare_plus_c_est_dur_a_obtenir()
        {
            var run = new ArcanaRun(Cat, new Rng(7));
            foreach (string c in new[] { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent }) run.AddPlayer(c);
            var seen = new Dictionary<Rarity, int>();
            for (int i = 0; i < 4000; i++)
                foreach (ArcanaCard d in run.Offers(i % 4, 0)) seen[d.Rarity] = (seen.TryGetValue(d.Rarity, out int n) ? n : 0) + 1;
            Assert.True(seen[Rarity.Commune] > seen[Rarity.PeuCommune]);
            Assert.True(seen[Rarity.PeuCommune] > seen[Rarity.Rare]);
            Assert.True(seen[Rarity.Rare] > seen[Rarity.Legendaire] * 3);
            Assert.True(seen[Rarity.Legendaire] > seen.GetValueOrDefault(Rarity.Mythique) * 3);
            Assert.True(seen.GetValueOrDefault(Rarity.Mythique) > 0);
        }

        [Fact]
        public void Un_boss_ne_donne_jamais_de_souvenir_commun_et_la_malchance_s_use()
        {
            var run = new ArcanaRun(Cat, new Rng(3));
            run.AddPlayer(ArcanaContent.Serpent); run.AddPlayer(ArcanaContent.Rat);
            for (int i = 0; i < 200; i++)
                Assert.DoesNotContain(run.Offers(0, 2), d => d.Rarity == Rarity.Commune && !d.Louche);
            run.Pity[1] = 5;
            Assert.True(run.RarityOdds(1, 0)[2] > run.RarityOdds(0, 0)[2] || run.Pity[0] > 0);
            Assert.Equal(Cat.Balance.RarityNormal[2] + 5 * Cat.Balance.RarityPity, run.RarityOdds(1, 0)[2]);
        }

        // ---------- Crapaud : la Forge ----------

        [Fact]
        public void Forger_cree_une_seule_epee_qui_grossit()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud);
            HeroUnit h = k.Hero(0);
            h.Energy = 10;
            FoeUnit f = First(k);
            k.Play(0, Give(k, 0, "coup_d_enclume"), f.Id);
            k.Play(0, Give(k, 0, "fourneau"));
            Assert.Equal(4 + 4, h.Forge);
            Assert.Equal(1, h.Hand.Count(c => c.Def.Id == "epee"));
            int hp = f.Hp;
            k.Play(0, Find(k, 0, "epee"), f.Id);
            Assert.Equal(hp - (12 + 8), f.Hp);
            Assert.Contains(h.Discard, c => c.Def.Id == "epee");
            k.Play(0, Give(k, 0, "main_sur_la_garde"));
            Assert.Equal(1, h.Hand.Count(c => c.Def.Id == "epee"));
            Assert.Equal(8 + 4, h.Forge);
        }

        [Fact]
        public void L_epee_peut_frapper_tout_le_monde_deux_fois_et_poser_des_Entailles()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud);
            HeroUnit h = k.Hero(0);
            h.Energy = 20;
            k.Play(0, Give(k, 0, "fil_du_rasoir"));
            k.Play(0, Give(k, 0, "lame_jumelle"));
            FoeUnit f = First(k);
            int hp = f.Hp;
            k.Play(0, Find(k, 0, "epee"), f.Id);
            // 12 + 6 forgés = 18, puis 18 + 2 Entailles posées par le premier coup.
            Assert.Equal(hp - 18 - 20, f.Hp);
            Assert.Equal(4, f.Marks[(int)Suit.Epee]);
        }

        [Fact]
        public void Trophee_grandit_pour_toute_la_partie_quand_elle_acheve()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud);
            FoeUnit f = First(k);
            f.Hp = 5;
            int i = Give(k, 0, "trophee");
            CardInst card = k.Hero(0).Hand[i];
            k.Play(0, i, f.Id);
            Assert.Equal(4, card.Perm);
            Assert.Equal(13, k.Value(card, card.Def.Effects[0]));
        }

        [Fact]
        public void Premier_Sang_ne_donne_son_bonus_que_si_personne_d_autre_n_a_joue()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud, ArcanaContent.Rat);
            FoeUnit f = First(k);
            k.Play(0, Give(k, 0, "premier_sang"), f.Id);
            Assert.Equal(3, f.Marks[(int)Suit.Epee]);
            f.Marks[(int)Suit.Epee] = 0;
            k.Play(1, Give(k, 1, "esquive"));
            k.Play(0, Give(k, 0, "premier_sang"), f.Id);
            Assert.Equal(0, f.Marks[(int)Suit.Epee]);
        }

        // ---------- Rat : le Double ----------

        [Fact]
        public void Bis_joue_la_carte_suivante_deux_fois()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat);
            FoeUnit f = First(k);
            k.Play(0, Give(k, 0, "bis"));
            int hp = f.Hp;
            k.Play(0, Give(k, 0, "coup_fourre"), f.Id);
            Assert.Equal(hp - 2 * 7, f.Hp);
            hp = f.Hp;
            k.Play(0, Give(k, 0, "croche_patte"), f.Id);
            Assert.Equal(hp - 3, f.Hp);
        }

        [Fact]
        public void Faux_Jumeau_copie_une_carte_gratuite_qui_disparait()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat);
            HeroUnit h = k.Hero(0);
            h.Hand.Clear();
            int big = Give(k, 0, "pompon");
            int fj = Give(k, 0, "faux_jumeau");
            k.Play(0, fj, -1, big);
            Assert.Equal(2, h.Hand.Count(c => c.Def.Id == "pompon"));
            CardInst copy = h.Hand.First(c => c.Ephemeral);
            Assert.Equal(0, k.CostOf(h, copy));
            EndAll(k);
            Assert.DoesNotContain(h.Hand.Concat(h.Draw).Concat(h.Discard), c => c.Ephemeral);
        }

        [Fact]
        public void Deux_Faux_Jumeaux_ne_se_recopient_pas_sans_fin()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat);
            HeroUnit h = k.Hero(0);
            h.Hand.Clear();
            int a = Give(k, 0, "faux_jumeau");
            int b = Give(k, 0, "faux_jumeau");
            // Le joueur désigne l'autre Faux Jumeau : refusé, rien d'autre à copier, donc aucune copie.
            k.Play(0, a, -1, b);
            Assert.DoesNotContain(h.Hand, c => c.Ephemeral);
            // Une copie ne se copie pas non plus.
            int big = Give(k, 0, "pompon");
            k.Play(0, h.Hand.FindIndex(c => c.Def.Id == "faux_jumeau"), -1, big);
            CardInst copy = h.Hand.First(c => c.Ephemeral);
            Assert.False(ArcanaCombat.CanCopy(copy));
            Assert.False(ArcanaCombat.CanCopy(new CardInst { Def = k.Catalog.Cards["sosie"] }));
        }

        // ---------- Les deux formes du Hibou ----------

        [Fact]
        public void En_Ombre_l_armure_des_cartes_du_Hibou_devient_des_degats()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou, ArcanaContent.Rat);
            HeroUnit h = k.Hero(0), rat = k.Hero(1);
            FoeUnit f = First(k);
            Assert.False(h.Shadow);
            k.Play(0, Give(k, 0, "aile_repliee"), rat.Id);
            Assert.Equal(5, rat.Armor);
            h.Energy = 5;
            k.Play(0, Give(k, 0, "eclipse"), f.Id);
            Assert.True(h.Shadow);
            // Aile Repliée en Ombre : 5 Armure deviennent 15 dégâts (le triple) sur l'ange désigné, et l'allié ne gagne rien.
            FoeUnit marked = k.Designated(h);
            marked.Hp = marked.MaxHp = 200;
            int armor = rat.Armor;
            Assert.True(k.Play(0, Give(k, 0, "aile_repliee")));
            Assert.Equal(200 - 15, marked.Hp);
            Assert.Equal(armor, rat.Armor);
            Assert.True(k.ViewFor(1).Heroes[0].Shadow);
        }

        [Fact]
        public void En_Ombre_la_main_du_Hibou_dit_ce_que_chaque_carte_fait_a_la_place()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou, ArcanaContent.Rat);
            HeroUnit h = k.Hero(0);
            int aile = Give(k, 0, "aile_repliee");
            int aube = Give(k, 0, "aube");
            // En Lumière, rien à signaler.
            Assert.Null(k.ViewFor(0).Heroes[0].Hand[aile].ShadowText);
            h.Shadow = true;
            var hand = k.ViewFor(0).Heroes[0].Hand;
            Assert.Equal("En Ombre : 15 dégâts à l'ange désigné.", hand[aile].ShadowText);
            // Aube ramène d'abord en Lumière : son Armure reste de l'Armure.
            Assert.Null(hand[aube].ShadowText);
            // Les phrases du journal contractent « de Le » et « à Le ».
            Assert.Equal("La cloche du Hibou sonne pour le bien des Trônes, au Rat.", ArcanaCombat.Tidy("La cloche de Le Hibou sonne pour le bien de Les Trônes, à Le Rat."));
        }

        [Fact]
        public void En_Ombre_le_texte_entier_des_cartes_du_Hibou_est_reecrit_a_la_place_de_l_Armure()
        {
            // Loïc, 14 décembre : « que le texte sur les cartes change quand il passe en ombre, pas juste un texte écrit dessous »
            ArcanaCombat k = Fight(ArcanaContent.Hibou, ArcanaContent.Rat);
            HeroUnit h = k.Hero(0);
            int aile = Give(k, 0, "aile_repliee"), pardon = Give(k, 0, "grand_pardon"), meche = Give(k, 0, "meche_noire"), aube = Give(k, 0, "aube"), onction = Give(k, 0, "onction");
            var light = k.ViewFor(0).Heroes[0].Hand;
            Assert.Null(light[aile].ShadowFull);
            // Mèche Noire passe en Ombre avant son Armure : même en Lumière, son Armure part en dégâts
            Assert.Equal("Passe en Ombre, puis 24 dégâts à l'ange désigné.", light[meche].ShadowFull);
            h.Shadow = true;
            var hand = k.ViewFor(0).Heroes[0].Hand;
            Assert.Equal("15 dégâts à l'ange désigné.", hand[aile].ShadowFull);
            Assert.Equal("16 dégâts à TOUS les anges. Efface toutes les Marques des anges.", hand[pardon].ShadowFull);
            Assert.Null(hand[aube].ShadowFull);
            Assert.StartsWith("18 dégâts à l'ange désigné.", hand[onction].ShadowFull);
            // toutes les cartes du jeu qui changent en Ombre ont leur texte réécrit (sinon l'écran retombe sur la ligne violette)
            var missed = new List<string>();
            foreach (ArcanaCard d in Cat.Cards.Values.Where(c => c.Effects.Any(f => f.Op == Op.Armor || f.Op == Op.Heal)))
            {
                int i = Give(k, 0, d.Id);
                CardView cv = k.ViewFor(0).Heroes[0].Hand[i];
                if (cv.ShadowText == null) continue;
                if (cv.ShadowFull == null || cv.ShadowFull.Contains("{") || !cv.ShadowFull.Contains("dégâts à")) missed.Add(d.Id + " : " + d.Text);
            }
            Assert.True(missed.Count == 0, "textes non réécrits en Ombre : " + string.Join(" ; ", missed));
        }

        [Fact]
        public void Le_Hibou_reste_en_Ombre_jusqu_a_ce_qu_une_carte_le_ramene_et_le_retour_protege_la_table()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou, ArcanaContent.Rat);
            HeroUnit h = k.Hero(0), rat = k.Hero(1);
            foreach (FoeUnit f in k.Foes) f.Intent = new Move { Op = MoveOp.Armor, Amount = 0 };
            k.Play(0, Give(k, 0, "eclipse"), First(k).Id);
            EndAll(k);
            Assert.True(h.Shadow);
            h.Energy = 5;
            k.Play(0, Give(k, 0, "aile_repliee"), First(k).Id);
            k.Play(0, Give(k, 0, "aile_repliee"), First(k).Id);
            Assert.Equal(2, h.ShadowPlays);
            // sa pastille les compte, et dit ce que toute la table y gagnera
            StatusView told = k.StatusesOf(h).Single(s => s.Id == "ombre");
            Assert.Equal(2, told.Amount);
            Assert.EndsWith("chaque héros gagnera 2 Armure par carte jouée en Ombre (2 pour l'instant).", told.Text);
            int before = rat.Armor;
            // Aube est la troisième carte jouée en Ombre : 3 cartes, 2 Armure chacune pour chaque héros, puis 6 Armure sur l'allié visé.
            k.Play(0, Give(k, 0, "aube"), rat.Id);
            Assert.False(h.Shadow);
            Assert.Equal(before + 6 + 6, rat.Armor);
            Assert.Equal(6, h.Armor);
            Assert.Equal(0, h.ShadowPlays);
        }

        [Fact]
        public void Ombre_Portee_frappe_deux_fois_en_Ombre_et_Office_des_Tenebres_frappe_tout_le_monde()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou, ArcanaContent.Rat);
            HeroUnit h = k.Hero(0);
            FoeUnit f = First(k);
            f.Hp = f.MaxHp = 200;
            h.Energy = 9;
            int hp = f.Hp;
            k.Play(0, Give(k, 0, "ombre_portee"), f.Id);
            Assert.Equal(hp - 7, f.Hp);
            k.Play(0, Give(k, 0, "eclipse"), f.Id);
            Assert.True(h.Shadow);
            foreach (FoeUnit x in k.Foes) x.Hp = x.MaxHp = 200;
            f = k.Designated(h);
            hp = f.Hp;
            k.Play(0, Give(k, 0, "ombre_portee"));
            Assert.Equal(hp - 28, f.Hp);   // deux coups de 14 : ses Attaques font le double en Ombre
            int[] hps = k.AliveFoes.Select(x => x.Hp).ToArray();
            k.Play(0, Give(k, 0, "office_des_tenebres"));
            Assert.All(k.Foes.Where(x => x.Alive).Zip(hps, (x, old) => old - x.Hp), d => Assert.Equal(18, d));
            Assert.Equal(0, k.Hero(1).Armor);
        }

        [Fact]
        public void Penombre_paie_le_premier_changement_de_forme_du_tour()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou);
            HeroUnit h = k.Hero(0);
            h.Energy = 6;
            k.Play(0, Give(k, 0, "penombre"));
            int e = h.Energy;
            k.Play(0, Give(k, 0, "clair_obscur"), First(k).Id);
            Assert.Equal(e - 1 + 1, h.Energy);
            e = h.Energy;
            k.Play(0, Give(k, 0, "clair_obscur"));
            Assert.Equal(e - 1, h.Energy);
        }

        [Fact]
        public void Singerie_copie_la_carte_la_plus_chere_jouee_par_un_allie()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat, ArcanaContent.Crapaud);
            k.Hero(1).Energy = 5;
            k.Play(1, Give(k, 1, "forteresse"));
            // Une petite carte jouée ensuite ne change rien : c'est la plus chère qui est copiée, pas la dernière.
            k.Play(1, Give(k, 1, "dos_rond"));
            k.Play(0, Give(k, 0, "singerie"));
            CardInst copy = k.Hero(0).Hand.FirstOrDefault(c => c.Def.Id == "forteresse");
            Assert.NotNull(copy);
            k.Play(0, k.Hero(0).Hand.IndexOf(copy));
            Assert.Equal(24, k.Hero(0).Armor);
            Assert.DoesNotContain(k.Hero(0).Discard.Concat(k.Hero(0).Exhausted), c => c.Def.Id == "forteresse");
        }

        [Fact]
        public void Passe_Passe_glisse_une_carte_a_un_allie()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat, ArcanaContent.Hibou);
            HeroUnit h = k.Hero(0);
            h.Hand.Clear();
            int gift = Give(k, 0, "pompon");
            int pp = Give(k, 0, "passe_passe");
            k.Play(0, pp, 1, gift);
            Assert.Contains(k.Hero(1).Hand, c => c.Def.Id == "pompon");
            Assert.DoesNotContain(h.Hand, c => c.Def.Id == "pompon");
            // La table sait qu'une carte a changé de main, mais seul celui qui la reçoit sait laquelle.
            Assert.DoesNotContain(k.Log, e => e.Visibility == Visibility.Public && e.Card == "pompon");
        }

        [Fact]
        public void Le_Roi_des_Rats_double_les_cartes_a_zero()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat);
            HeroUnit h = k.Hero(0);
            h.Energy = 5;
            k.Play(0, Give(k, 0, "roi_des_rats"));
            FoeUnit f = First(k);
            int hp = f.Hp;
            // Mains Lestes : le Rat commence chaque combat avec 2 Babioles (4 dégâts), ici jouée deux fois.
            k.Play(0, Find(k, 0, "babiole"), f.Id);
            Assert.Equal(hp - 2 * 4, f.Hp);
        }

        [Fact]
        public void Bas_de_Laine_garde_l_energie_non_depensee()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat);
            k.Play(0, Give(k, 0, "bas_de_laine"));
            EndAll(k);
            Assert.Equal(3 + 2, k.Hero(0).Energy);
        }

        // ---------- Hibou : La Longue Nuit (refonte du 10 décembre : les cartes Veille gardées en main remplacent les cierges) ----------

        [Fact]
        public void Une_carte_Veille_grandit_a_chaque_tour_passe_en_main_et_repart_de_zero_quand_on_la_repioche()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou);
            HeroUnit h = k.Hero(0);
            FoeUnit f = First(k);
            foreach (FoeUnit o in k.AliveFoes.Where(x => x.Def.Trait == Trait.NoteTenue)) o.HitThisRound = true;
            int i = Give(k, 0, "cierge_rouge");
            CardInst red = h.Hand[i];
            EndAll(k);
            Assert.Contains(red, h.Hand);
            Assert.Equal(1, red.Kept);
            int[] hps = k.AliveFoes.Select(x => x.Hp).ToArray();
            h.Energy = 5;
            k.Play(0, h.Hand.IndexOf(red));
            Assert.All(k.AliveFoes.Zip(hps, (x, old) => old - x.Hp), d => Assert.Equal(4 + 2, d));   // Cierge Rouge : 4, +2 par tour gardé (3 jusqu'au 11 décembre)
            // Repiochée, elle recompte depuis zéro.
            red.Kept = 4;
            h.Hand.Remove(red); h.Discard.Remove(red); h.Draw.Add(red);
            k.DrawCards(h, 1);
            Assert.Contains(red, h.Hand);
            Assert.Equal(0, red.Kept);
        }

        [Fact]
        public void Souffle_vieillit_les_cartes_Veille_et_le_Grand_Soir_les_rend_gratuites()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou);
            HeroUnit h = k.Hero(0);
            h.Energy = 9;
            FoeUnit f = First(k);
            int bec = Give(k, 0, "coup_de_bec");
            CardInst card = h.Hand[bec];
            k.Play(0, Give(k, 0, "souffle"));
            Assert.Equal(2, card.Kept);
            int hp = f.Hp;
            k.Play(0, h.Hand.IndexOf(card), f.Id);
            Assert.Equal(hp - (6 + 3 * 2), f.Hp);
            int serres = Give(k, 0, "serres");
            CardInst big = h.Hand[serres];
            Assert.Equal(2, k.CostOf(h, big));
            k.Play(0, Give(k, 0, "grand_soir"));
            Assert.Equal(0, k.CostOf(h, big));
        }

        // Loïc, 19 décembre : « les cartes qui stackent, du genre "pour chaque tour passé en main gagne de l'attaque", doivent s'afficher
        // directement sur la carte » : le chiffre écrit est celui que la carte fera, et l'écran sait lequel a grossi
        [Fact]
        public void Une_carte_Veille_ecrit_sur_elle_ce_qu_elle_a_gagne_en_main()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou);
            HeroUnit h = k.Hero(0);
            h.Energy = 9;
            FoeUnit f = First(k);
            int bec = Give(k, 0, "coup_de_bec");
            CardInst card = h.Hand[bec];
            CardView fresh = k.ViewFor(0).Heroes[0].Hand[bec];
            Assert.Equal("Veille. 6 dégâts, +3 par tour passé dans ta main.", fresh.Text);
            Assert.Null(fresh.TextBase);   // rien n'a grossi : rien à mettre en vert
            k.Play(0, Give(k, 0, "souffle"));
            CardView grown = k.ViewFor(0).Heroes[0].Hand[h.Hand.IndexOf(card)];
            Assert.Equal("Veille. 12 dégâts, +3 par tour passé dans ta main.", grown.Text);
            Assert.Equal("Veille. 6 dégâts, +3 par tour passé dans ta main.", grown.TextBase);
            Assert.Equal(new List<int> { 0 }, ArcanaText.GrownNumbers(grown.TextBase, grown.Text));   // le premier nombre du texte, pas le « +3 »
            int hp = f.Hp;
            k.Play(0, h.Hand.IndexOf(card), f.Id);
            Assert.Equal(hp - 12, f.Hp);   // ce qui était écrit est ce qui tombe
        }

        [Fact]
        public void Une_carte_qui_grossit_avec_le_tour_ecrit_le_chiffre_qu_elle_fera()
        {
            // Final du Rat : « +4 par carte jouée avant elle ce tour »
            ArcanaCombat k = Fight(ArcanaContent.Rat);
            HeroUnit h = k.Hero(0);
            h.Energy = 9;
            FoeUnit f = First(k);
            int fin = Give(k, 0, "final");
            CardInst card = h.Hand[fin];
            Assert.Equal("4 dégâts, +4 par carte jouée avant elle ce tour.", k.ViewFor(0).Heroes[0].Hand[fin].Text);
            k.Play(0, h.Hand.FindIndex(c => c.Def.Kind == CardKind.Pouvoir || c.Def.Aim == Aim.None));
            CardView v = k.ViewFor(0).Heroes[0].Hand[h.Hand.IndexOf(card)];
            Assert.Equal("8 dégâts, +4 par carte jouée avant elle ce tour.", v.Text);
            int hp = f.Hp, armor = f.Armor;
            k.Play(0, h.Hand.IndexOf(card), f.Id);
            Assert.Equal(hp + armor - 8, f.Hp + f.Armor);
            // Denier du Culte du Hibou : « +1 par carte que toute la table a jouée ce tour », elle-même comprise
            ArcanaCombat k2 = Fight(ArcanaContent.Hibou);
            HeroUnit o = k2.Hero(0);
            o.Energy = 9;
            int den = Give(k2, 0, "denier_du_culte");
            CardInst dc = o.Hand[den];
            int shown = int.Parse(System.Text.RegularExpressions.Regex.Match(k2.ViewFor(0).Heroes[0].Hand[den].Text, @"\d+").Value);
            Assert.Equal(5, shown);
            int before = o.Armor;
            k2.Play(0, o.Hand.IndexOf(dc));
            Assert.Equal(before + shown, o.Armor);
        }

        [Fact]
        public void En_Ombre_la_carte_Veille_ecrit_aussi_ce_qu_elle_a_gagne()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou);
            HeroUnit h = k.Hero(0);
            h.Energy = 9;
            int pat = Give(k, 0, "patience");
            CardInst card = h.Hand[pat];
            card.Kept = 2;
            h.Shadow = true;
            CardView v = k.ViewFor(0).Heroes[0].Hand[pat];
            Assert.Equal("Veille. 13 Armure, +3 par tour passé dans ta main.", v.Text);
            Assert.NotNull(v.ShadowFull);
            Assert.Equal("Veille. 39 dégâts à l'ange désigné, +9 par tour passé dans ta main.", v.ShadowFull);
            // le texte normal garde les chiffres de la Lumière : tout ce que l'Ombre et l'attente ont ajouté s'écrit en vert
            Assert.Equal("Veille. 7 dégâts à l'ange désigné, +3 par tour passé dans ta main.", v.ShadowBase);
            Assert.Equal(new List<int> { 0, 1 }, ArcanaText.GrownNumbers(v.ShadowBase, v.ShadowFull));
        }

        [Fact]
        public void Le_Buisson_Ardent_fait_agir_les_cartes_Veille_et_la_Veillee_aux_Chandelles_frappe_par_carte_gardee()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou);
            HeroUnit h = k.Hero(0);
            h.Energy = 9;
            foreach (FoeUnit o in k.AliveFoes) { o.Intent = new Move { Op = MoveOp.Wait }; o.IntentTarget = -1; }
            foreach (FoeUnit o in k.AliveFoes.Where(x => x.Def.Trait == Trait.NoteTenue)) o.HitThisRound = true;
            k.Play(0, Give(k, 0, "buisson_ardent"));
            k.Play(0, Give(k, 0, "veillee_aux_chandelles"));
            h.Hand.RemoveAll(c => c.Retains);
            Give(k, 0, "patience");
            Give(k, 0, "cierge_rouge");
            int[] hps = k.AliveFoes.Select(x => x.Hp).ToArray();
            int log = k.Log.Count;
            k.EndTurn(0);
            // Veillée aux Chandelles : 2 dégâts par carte Veille gardée (2 cartes) ; Cierge Rouge agit : 4 à tous ; Patience agit : 7 Armure
            // (avant les coups des anges ; elle retombe ensuite au début du tour suivant, comme toute Armure).
            Assert.All(k.AliveFoes.Zip(hps, (x, old) => old - x.Hp), d => Assert.Equal(2 * 2 + 4, d));
            Assert.Contains(k.Log.Skip(log), e => e.Kind == AEvent.ArmorGained && e.Target == h.Id && e.Amount == 7);
            Assert.Equal(2, h.Hand.Count(c => c.Def.Id == "patience" || c.Def.Id == "cierge_rouge"));
        }

        [Fact]
        public void Extreme_Onction_ne_se_joue_que_sur_un_heros_tombe()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou, ArcanaContent.Rat);
            HeroUnit owl = k.Hero(0), rat = k.Hero(1);
            owl.Energy = 5;
            int i = Give(k, 0, "extreme_onction");
            Assert.False(k.CanPlay(0, i, rat.Id));
            Assert.False(k.CanPlay(0, i, owl.Id));
            rat.Hp = 0;
            Assert.True(k.CanPlay(0, i, rat.Id));
            Assert.True(k.Play(0, i, rat.Id));
            Assert.True(rat.Alive);
            Assert.Equal(rat.MaxHp * 30 / 100, rat.Hp);
            Assert.Contains(owl.Exhausted, c => c.Def.Id == "extreme_onction");
        }

        [Fact]
        public void Silence_dans_les_Rangs_etouffe_la_Voix_du_possede()
        {
            var k = new ArcanaCombat(Cat, new Rng(5));
            k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Hibou));
            k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Rat, null, true));
            k.Start("marge");
            int voices = k.Hero(1).Voices;
            int force = First(k).Force;
            k.Play(0, Give(k, 0, "silence_rangs"));
            Assert.True(k.UseVoice(1, ShadowOp.Murmure, First(k).Id));
            Assert.Equal(voices - 1, k.Hero(1).Voices);
            Assert.Equal(force, First(k).Force);
        }

        [Fact]
        public void Denier_du_Culte_grandit_avec_les_cartes_que_la_table_a_jouees_ce_tour()
        {
            // Loïc, 18 décembre : plus aucune mention de la Dîme. La carte compte maintenant les cartes jouées par toute la table ce tour.
            ArcanaCombat k = Fight(ArcanaContent.Hibou, ArcanaContent.Rat);
            k.Play(1, Give(k, 1, "esquive"));
            int armor = k.Hero(0).Armor;
            int played = k.PlayedThisRound.Count;
            k.Play(0, Give(k, 0, "denier_du_culte"));
            Assert.Equal(played + 1, k.PlayedThisRound.Count);
            Assert.Equal(armor + 4 + played + 1, k.Hero(0).Armor);
            Assert.DoesNotContain("Dîme", Cat.Cards["denier_du_culte"].Text);
        }

        // ---------- Serpent : le Sang, l'Éphémère ----------

        [Fact]
        public void Le_Sang_paie_en_PV_et_rend_plus_fort()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent);
            HeroUnit h = k.Hero(0);
            h.Energy = 10;
            k.Play(0, Give(k, 0, "sang_chaud"));
            int hp = h.Hp;
            k.Play(0, Give(k, 0, "saignee"));
            Assert.Equal(hp - 2, h.Hp);
            Assert.Equal(1, h.Force);
            FoeUnit f = First(k);
            int fhp = f.Hp;
            k.Play(0, Give(k, 0, "ventouse"), f.Id);
            Assert.Equal(fhp - (7 + 1), f.Hp);
            Assert.Equal(hp, h.Hp);
            h.Hp = h.MaxHp - 20;
            fhp = f.Hp;
            k.Play(0, Give(k, 0, "dernier_souffle"), f.Id);
            Assert.Equal(fhp - (4 + 10 + 1), f.Hp);
        }

        [Fact]
        public void Une_carte_ephemere_non_jouee_est_muee_a_la_fin_du_tour()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent);
            HeroUnit h = k.Hero(0);
            Give(k, 0, "feu_follet");
            EndAll(k);
            Assert.Contains(h.Exhausted, c => c.Def.Id == "feu_follet");
            Assert.True(k.ExhaustedByAnyone >= 1);
        }

        [Fact]
        public void Fond_du_Sac_ne_se_joue_que_pioche_vide()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent);
            HeroUnit h = k.Hero(0);
            int i = Give(k, 0, "fond_du_sac");
            Assert.False(k.CanPlay(0, i));
            h.Discard.AddRange(h.Draw); h.Draw.Clear();
            Assert.True(k.CanPlay(0, i));
        }

        [Fact]
        public void La_Pierre_Philosophale_empeche_les_Brulures_de_baisser()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent);
            k.Hero(0).Energy = 5;
            FoeUnit f = First(k);
            k.Play(0, Give(k, 0, "pierre_philosophale"));
            k.Play(0, Give(k, 0, "venin"), f.Id);
            EndAll(k);
            Assert.Equal(Cat.Cards["venin"].Effects[0].Amount, f.Marks[(int)Suit.Baton]);
        }

        [Fact]
        public void Les_robots_savent_jouer_une_partie_entiere_avec_les_nouvelles_cartes()
        {
            var rng = new Rng(11);
            for (int g = 0; g < 30; g++)
            {
                var k = new ArcanaCombat(Cat, rng);
                foreach (HeroClass cls in Cat.Classes.Values)
                {
                    HeroLoadout l = HeroLoadout.Starter(Cat, cls.Id);
                    foreach (string id in cls.Loot.OrderBy(_ => rng.Next(1000)).Take(14)) l.Deck.Add(new CardInst { Def = Cat.Cards[id], Up = rng.Next(2) == 0 });
                    k.AddHero(l);
                }
                k.Start("choeur");
                int guard = 0;
                while (!k.Over && guard++ < 60) ArcanaBot.PlayRound(k, _ => BotStyle.Coordonne, rng);
                Assert.True(k.Over);
                Assert.All(k.Heroes, h => Assert.True(h.Hand.Count <= Cat.Balance.MaxHand));
            }
        }
    }
}
