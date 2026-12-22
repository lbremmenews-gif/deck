using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Une règle par ange : chacune est vérifiée ici, seule, sur une rencontre faite pour elle.
    public class BestiaryTests
    {
        private static readonly string[] Four = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        private static ArcanaCombat Fight(int heroes, params string[] foes)
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            var e = new Encounter { Id = "essai" };
            e.Foes.AddRange(foes);
            cat.Add(e);
            var k = new ArcanaCombat(cat, new Rng(7));
            for (int i = 0; i < heroes; i++) k.AddHero(HeroLoadout.Starter(cat, Four[i]));
            k.Start("essai");
            return k;
        }

        private static FoeUnit Foe(ArcanaCombat k, string id) => k.Foes.First(f => f.Def.Id == id);

        /// Le héros frappe l'ange d'un coup d'Attaque de exactement « damage » (avant les règles de l'ange).
        private static void Hit(ArcanaCombat k, int hero, FoeUnit f, int damage)
        {
            HeroUnit h = k.Hero(hero);
            h.Hand.Add(new CardInst { Def = k.Catalog.Cards["langue"] });
            int armor = h.Armor;
            h.Force = damage - k.Catalog.Cards["langue"].Effects.First(e => e.Op == Op.Damage).Amount; h.Energy = 9;
            bool tagged = f.Tagged[(int)Suit.Epee]; int gash = f.Marks[(int)Suit.Epee];
            Assert.True(k.Play(hero, h.Hand.Count - 1, f.Id));
            // Un coup nu : l'Entaille que pose le Coup de Langue ne compte pas ici.
            f.Marks[(int)Suit.Epee] = gash; f.Tagged[(int)Suit.Epee] = tagged;
            h.Force = 0;
            if (h.Alive) h.Armor = armor;
        }

        /// Tout le monde finit son tour (un héros enfermé finit tout seul avec les autres).
        private static void EndAll(ArcanaCombat k) { int r = k.Round; foreach (HeroUnit h in k.Heroes.ToList()) if (k.Round == r && !k.Over) k.EndTurn(h.Id); }

        private static void Aim(FoeUnit f, MoveOp op, int amount, int target) { f.Intent = new Move { Op = op, Amount = amount }; f.IntentTarget = target; }

        private static void Quiet(ArcanaCombat k) { foreach (FoeUnit f in k.AliveFoes) Aim(f, MoveOp.Wait, 0, -1); }

        [Fact]
        public void Chaque_ange_a_une_regle_ecrite_et_chaque_combat_son_decor()
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            foreach (Foe f in cat.Foes.Values.Where(f => f.Id != "diable" && f.Id != "scribe"))
            {
                Assert.False(string.IsNullOrEmpty(f.RuleName), f.Id);
                Assert.False(string.IsNullOrEmpty(f.Rule), f.Id);
            }
            // Trente combats de chapitre, plus le sous-boss (la Main de Dieu) à l'entrée du quatrième ciel.
            List<Encounter> chapters = cat.Encounters.Values.Where(e => e.Chapter > 0).ToList();
            Assert.Equal(31, chapters.Count);
            Assert.All(chapters, e => Assert.False(string.IsNullOrEmpty(e.Backdrop), e.Id));
            Assert.Equal(31, chapters.Select(e => e.Backdrop).Distinct().Count());
            // Aucun combat ne ressemble à un autre : jamais deux fois la même troupe.
            Assert.Equal(31, chapters.Select(e => string.Join("+", e.Foes.OrderBy(x => x))).Distinct().Count());
            // Chaque chapitre amène au moins trois règles qu'on n'a jamais vues avant.
            var seen = new HashSet<string>();
            for (int ch = 1; ch <= 5; ch++)
            {
                List<string> here = chapters.Where(e => e.Chapter == ch).SelectMany(e => e.Foes).Select(id => cat.Foes[id].RuleName).Distinct().ToList();
                Assert.True(here.Count(r => !seen.Contains(r)) >= 3, "chapitre " + ch);
                foreach (string r in here) seen.Add(r);
            }
        }

        [Fact]
        public void Les_robots_viennent_a_bout_de_chaque_rencontre_sans_blocage()
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            foreach (Encounter e in cat.Encounters.Values.Where(e => e.Id != "diable" && e.Id != "ch6_boss"))
                for (ulong seed = 1; seed <= 3; seed++)
                {
                    var rng = new Rng(seed);
                    var k = new ArcanaCombat(cat, rng);
                    foreach (string c in Four) k.AddHero(HeroLoadout.Starter(cat, c));
                    k.Start(e.Id);
                    // Des jeux de départ nus contre un combat de fin de partie : c'est long (les anges frappent moins fort
                    // depuis que la vie ne revient plus), mais ça doit finir.
                    int guard = 0;
                    while (!k.Over && guard++ < 400) ArcanaBot.PlayRound(k, _ => BotStyle.Coordonne, rng);
                    Assert.True(k.Over, e.Id + " ne finit pas (graine " + seed + ", tour " + k.Round + ")");
                }
        }

        [Fact]
        public void Faim_le_cherubin_grossit_quand_il_blesse_pas_quand_on_pare()
        {
            ArcanaCombat k = Fight(1, "rongeur");
            FoeUnit f = Foe(k, "rongeur");
            Aim(f, MoveOp.Attack, 10, 0);
            k.Hero(0).Armor = 99; k.Hero(0).Powers[PassiveKind.KeepArmor] = 1;
            EndAll(k);
            Assert.Equal(0, f.Force);
            k.Hero(0).Armor = 0;
            Aim(f, MoveOp.Attack, 10, 0);
            EndAll(k);
            Assert.Equal(2, f.Force);
        }

        [Fact]
        public void Rappel_le_clairon_fait_frapper_les_autres_plus_fort()
        {
            ArcanaCombat k = Fight(1, "hurleur", "rongeur");
            FoeUnit r = Foe(k, "rongeur"), c = Foe(k, "hurleur");
            int with = k.HitValue(r, 10);
            int bonus = c.Def.TraitValue;   // 2 depuis le 11 décembre (3 avant : le Rappel était le combat ordinaire le plus meurtrier)
            Assert.Equal(2, bonus);
            Assert.Equal(k.HitValue(c, 10) + bonus, with);
            c.Hp = 0;
            Assert.Equal(with - bonus, k.HitValue(r, 10));
        }

        [Fact]
        public void Note_tenue_le_choriste_soigne_sauf_si_on_l_a_frappe()
        {
            ArcanaCombat k = Fight(1, "larve", "rongeur");
            FoeUnit r = Foe(k, "rongeur"), ch = Foe(k, "larve");
            r.Hp = r.MaxHp = 80;   // il encaisse deux coups, quel que soit l'équilibrage (Balance.FoeHpPercent)
            Hit(k, 0, r, 20); Quiet(k);
            int hp = r.Hp;
            EndAll(k);
            Assert.True(r.Hp > hp);
            Hit(k, 0, r, 20); Hit(k, 0, ch, 1); Quiet(k);
            hp = r.Hp;
            EndAll(k);
            Assert.Equal(hp, r.Hp);
        }

        [Fact]
        public void Empaille_l_armure_de_l_epouvantail_ne_tombe_pas()
        {
            ArcanaCombat k = Fight(1, "epouvantail");
            FoeUnit f = Foe(k, "epouvantail");
            Assert.Equal(30, f.Armor);
            Hit(k, 0, f, 12); Quiet(k);
            Assert.Equal(18, f.Armor);
            EndAll(k);
            Assert.Equal(28, f.Armor);
        }

        [Fact]
        public void La_fauche_tombe_au_troisieme_tour_sauf_si_on_fait_tres_mal()
        {
            ArcanaCombat k = Fight(1, "moissonneur");
            FoeUnit f = Foe(k, "moissonneur");
            k.Hero(0).MaxHp = 999; k.Hero(0).Hp = 999;
            Assert.Equal(3, f.Counter);
            Hit(k, 0, f, f.MaxHp / 4);
            EndAll(k);
            Assert.Equal(3, f.Counter);
            EndAll(k); EndAll(k);
            Assert.Equal(1, f.Counter);
            int hp = k.Hero(0).Hp;
            k.Hero(0).Armor = 0; Quiet(k);
            EndAll(k);
            Assert.Equal(3, f.Counter);
            Assert.True(k.Hero(0).Hp < hp);
        }

        [Fact]
        public void La_roue_tourne_la_table_n_a_que_trois_cartes_par_heros()
        {
            ArcanaCombat k = Fight(2, "pendu");
            Assert.Equal(6, k.CardCap);
            for (int i = 0; i < 6; i++) Hit(k, i % 2, Foe(k, "pendu"), 6);
            HeroUnit h = k.Hero(0);
            h.Hand.Add(new CardInst { Def = k.Catalog.Cards["langue"] });
            Assert.False(k.CanPlay(0, h.Hand.Count - 1, Foe(k, "pendu").Id));
            Assert.All(k.ViewFor(0).Heroes[0].Hand, c => Assert.False(c.Playable));
            EndAll(k);
            Assert.True(k.CanPlay(0, 0, Foe(k, "pendu").Id) || k.Hero(0).Hand[0].Def.Unplayable);
        }

        [Fact]
        public void Mille_yeux_les_petits_coups_ferment_les_yeux_puis_les_gros_passent()
        {
            ArcanaCombat k = Fight(2, "lune");
            FoeUnit g = Foe(k, "lune");
            Assert.Equal(3, g.Counter);
            int hp = g.Hp;
            Hit(k, 0, g, 40);
            Assert.Equal(hp - 10, g.Hp);
            Hit(k, 1, g, 4); Hit(k, 1, g, 4);
            Assert.Equal(0, g.Counter);
            hp = g.Hp;
            Hit(k, 0, g, 40);
            Assert.Equal(hp - 40, g.Hp);
            Quiet(k); EndAll(k);
            Assert.Equal(3, g.Counter);
        }

        [Fact]
        public void Gabriel_appelle_deux_cherubins_a_la_moitie_de_ses_pv()
        {
            ArcanaCombat k = Fight(2, "lune");
            FoeUnit g = Foe(k, "lune");
            g.Counter = 0;
            Hit(k, 0, g, g.MaxHp / 2 + 5);
            Assert.Equal(2, k.AliveFoes.Count(f => f.Def.Id == "rongeur"));
            g.Counter = 0;
            Hit(k, 0, g, 30);
            Assert.Equal(3, k.AliveFoes.Count());
        }

        [Fact]
        public void Tous_les_anges_frappent_toute_la_table()
        {
            var cat = ArcanaContent.Build();
            // Une exception voulue : la Main de Dieu, dont le Pouce et l'Auriculaire ne visent qu'un héros (un coup différent par doigt, demande de Loïc).
            foreach (Foe f in cat.Foes.Values.Where(f => f.RuleName != null && f.Id != "main_dieu"))
                Assert.DoesNotContain(f.Pattern.Concat(f.EnragePattern), m => m.Op == MoveOp.Attack);
            Assert.Equal(new[] { MoveOp.Attack, MoveOp.Point, MoveOp.AttackAll, MoveOp.Armor, MoveOp.Attack }, cat.Foes["main_dieu"].Pattern.Select(m => m.Op).ToArray());
        }

        [Fact]
        public void Le_delta_frappe_plus_fort_le_premier_qui_joue()
        {
            ArcanaCombat k = Fight(3, "delta");
            FoeUnit d = Foe(k, "delta");
            Aim(d, MoveOp.AttackAll, 10, -1);
            Hit(k, 2, d, 1);
            Assert.Equal(2, k.FirstPlayer);
            int hp = k.Hero(2).Hp, other = k.Hero(0).Hp;
            int plain = k.HitValue(d, 10);
            EndAll(k);
            // Tout le monde est frappé ; celui qui a bougé le premier prend moitié plus.
            Assert.Equal(other - plain, k.Hero(0).Hp);
            Assert.Equal(hp - plain * 150 / 100, k.Hero(2).Hp);
        }

        [Fact]
        public void L_echo_renvoie_la_moitie_du_plus_gros_coup_a_son_auteur()
        {
            ArcanaCombat k = Fight(2, "ombre");
            FoeUnit v = Foe(k, "ombre");
            v.Hp = v.MaxHp = 80;   // elle survit aux deux coups, quel que soit l'équilibrage (Balance.FoeHpPercent)
            Hit(k, 0, v, 8); Hit(k, 1, v, 30); Quiet(k);
            int hp = k.Hero(1).Hp, other = k.Hero(0).Hp;
            EndAll(k);
            Assert.Equal(hp - 15, k.Hero(1).Hp);
            Assert.Equal(other, k.Hero(0).Hp);
        }

        [Fact]
        public void Le_pendu_a_l_envers_rend_la_moitie_du_coup_a_l_endroit_il_prend_plus()
        {
            ArcanaCombat k = Fight(1, "le_pendu");
            FoeUnit p = Foe(k, "le_pendu");
            int hp = p.Hp;
            Hit(k, 0, p, 20);
            Assert.Equal(hp - 30, p.Hp);
            Quiet(k); EndAll(k);
            Assert.Equal(1, p.Mode);
            hp = p.Hp; int mine = k.Hero(0).Hp;
            Hit(k, 0, p, 20);
            Assert.Equal(hp - 10, p.Hp);
            Assert.Equal(mine - 10, k.Hero(0).Hp);
        }

        [Fact]
        public void Lune_noire_un_tour_sur_trois_les_attaques_ne_font_rien_mais_la_brulure_ronge()
        {
            ArcanaCombat k = Fight(1, "la_lune");
            FoeUnit l = Foe(k, "la_lune");
            k.Hero(0).MaxHp = 999; k.Hero(0).Hp = 999;
            Quiet(k); EndAll(k); Quiet(k); EndAll(k);
            Assert.Equal(3, k.Round);
            Assert.Equal(1, l.Mode);
            int hp = l.Hp;
            Hit(k, 0, l, 50);
            Assert.Equal(hp, l.Hp);
            k.AddMark(k.Hero(0), l, Suit.Baton, 7);
            Quiet(k); EndAll(k);
            Assert.Equal(hp - 7, l.Hp);
            Assert.Equal(0, l.Mode);
        }

        [Fact]
        public void La_taille_ramene_toutes_les_armures_a_la_plus_basse()
        {
            ArcanaCombat k = Fight(3, "jardinier");
            Quiet(k);
            k.Hero(0).Armor = 30; k.Hero(1).Armor = 4; k.Hero(2).Armor = 12;
            EndAll(k);
            Assert.Contains(k.Log, e => e.Vfx == "taille" && e.Amount == 4);
        }

        [Fact]
        public void Le_raccrocheur_releve_un_ange_tombe()
        {
            ArcanaCombat k = Fight(1, "raccrocheur", "rongeur");
            FoeUnit r = Foe(k, "rongeur");
            Hit(k, 0, r, 999);
            Assert.False(r.Alive);
            Quiet(k); EndAll(k);
            Assert.True(r.Alive);
            Assert.Equal(r.MaxHp * 40 / 100, r.Hp);
        }

        [Fact]
        public void L_etiquette_fait_payer_les_attaques_puis_les_parades()
        {
            ArcanaCombat k = Fight(1, "piquet");
            HeroUnit h = k.Hero(0);
            var strike = new CardInst { Def = k.Catalog.Cards["langue"] };
            CardInst guard = h.Deck.First(c => c.Def.Kind == CardKind.Parade);
            Assert.Equal(1, Foe(k, "piquet").Mode);
            Assert.Equal(strike.Def.Cost + 1, k.CostOf(h, strike));
            Assert.Equal(guard.Def.Cost, k.CostOf(h, guard));
            Quiet(k); EndAll(k);
            Assert.Equal(strike.Def.Cost, k.CostOf(h, strike));
            Assert.Equal(guard.Def.Cost + 1, k.CostOf(h, guard));
        }

        [Fact]
        public void L_amoureux_s_eprend_de_celui_qui_l_a_le_plus_blesse()
        {
            ArcanaCombat k = Fight(2, "amoureux");
            FoeUnit a = Foe(k, "amoureux");
            a.Bound = -1;
            Hit(k, 1, a, 30); Hit(k, 0, a, 5); Quiet(k);
            EndAll(k);
            Assert.Equal(1, a.Bound);
            int hp = a.Hp;
            Hit(k, 1, a, 20);
            Assert.Equal(hp - 10, a.Hp);
            Hit(k, 0, a, 20);
            Assert.Equal(hp - 30, a.Hp);
            Aim(a, MoveOp.AttackAll, 10, -1);
            int h0 = k.Hero(0).Hp, h1 = k.Hero(1).Hp;
            EndAll(k);
            Assert.True(k.Hero(0).Hp < h0);
            Assert.True(h1 - k.Hero(1).Hp > h0 - k.Hero(0).Hp);
            Assert.Equal(0, a.Bound);
        }

        [Fact]
        public void Le_vivant_change_de_face_la_tache_prend_moitie_plus_l_aigle_ignore_les_petits_coups()
        {
            ArcanaCombat k = Fight(1, "vivant");
            FoeUnit v = Foe(k, "vivant");
            k.Hero(0).MaxHp = 999; k.Hero(0).Hp = 999;
            int mine = k.Hero(0).Hp;
            Hit(k, 0, v, 10);
            Assert.Equal(mine - 2, k.Hero(0).Hp);
            Quiet(k); EndAll(k);
            Assert.Equal(1, v.Mode);
            Assert.True(v.Armor > 0);
            Quiet(k); EndAll(k);
            Assert.Equal(2, v.Mode);
            int hp = v.Hp;
            Hit(k, 0, v, 8);
            Assert.Equal(hp, v.Hp);
            Hit(k, 0, v, 9);
            Assert.Equal(hp - 9, v.Hp);
            Quiet(k); EndAll(k);
            Assert.Equal(3, v.Mode);
            hp = v.Hp;
            Hit(k, 0, v, 20);
            Assert.Equal(hp - 30, v.Hp);
        }

        [Fact]
        public void Chaque_reflet_a_son_heros_et_seul_lui_le_blesse_pleinement()
        {
            ArcanaCombat k = Fight(3, "reflet", "reflet", "reflet");
            Assert.Equal(new[] { 0, 1, 2 }, k.Foes.Select(f => f.Bound).OrderBy(x => x).ToArray());
            FoeUnit r = k.Foes.First(f => f.Bound == 1);
            int hp = r.Hp;
            Hit(k, 0, r, 20);
            Assert.Equal(hp - 10, r.Hp);
            Hit(k, 1, r, 20);
            Assert.Equal(hp - 30, r.Hp);
            Assert.Equal(1, r.IntentTarget < 0 ? 1 : r.IntentTarget);
        }

        [Fact]
        public void La_vigie_fait_payer_la_quatrieme_carte()
        {
            ArcanaCombat k = Fight(1, "guetteur", "guetteur");
            FoeUnit g = k.Foes[0];
            int hp = k.Hero(0).Hp;
            Hit(k, 0, g, 1); Hit(k, 0, g, 1); Hit(k, 0, g, 1);
            Assert.Equal(hp, k.Hero(0).Hp);
            Hit(k, 0, g, 1);
            Assert.Equal(hp - 2, k.Hero(0).Hp);
        }

        [Fact]
        public void La_harpe_retire_une_energie_tant_qu_elle_est_debout()
        {
            ArcanaCombat k = Fight(2, "harpe");
            Assert.All(k.Heroes, h => Assert.Equal(2, h.Energy));
            ArcanaCombat k2 = Fight(2, "harpe", "rongeur");
            Hit(k2, 0, Foe(k2, "harpe"), 999);
            Quiet(k2); EndAll(k2);
            Assert.All(k2.Heroes, h => Assert.Equal(3, h.Energy));
        }

        [Fact]
        public void La_braise_eclate_sur_la_table_et_sur_les_anges()
        {
            ArcanaCombat k = Fight(2, "braise", "rongeur");
            FoeUnit r = Foe(k, "rongeur");
            int h0 = k.Hero(0).Hp, h1 = k.Hero(1).Hp, hp = r.Hp;
            Hit(k, 0, Foe(k, "braise"), 999);
            Assert.True(k.Hero(0).Hp < h0);
            Assert.True(k.Hero(1).Hp < h1);
            Assert.True(r.Hp < hp);
        }

        [Fact]
        public void Le_greffier_raye_la_premiere_carte_du_tour()
        {
            ArcanaCombat k = Fight(2, "gomme");
            HeroUnit h = k.Hero(1);
            int i = h.Hand.FindIndex(c => !c.Def.Unplayable && c.Def.Kind != CardKind.Pouvoir && !c.Def.Exhaust && k.CanPlay(1, h.Hand.IndexOf(c), Foe(k, "gomme").Id));
            CardInst first = h.Hand[i];
            Assert.True(k.Play(1, i, Foe(k, "gomme").Id));
            Hit(k, 0, Foe(k, "gomme"), 3);
            Quiet(k); EndAll(k);
            Assert.Contains(first, h.Exhausted);
            Assert.DoesNotContain(first, h.Discard);
            Assert.Single(k.Heroes.SelectMany(x => x.Exhausted).Where(c => c.Def.Id != "babiole"));
        }

        [Fact]
        public void Le_guichetier_veut_trois_signatures()
        {
            ArcanaCombat k = Fight(4, "guichetier");
            FoeUnit g = Foe(k, "guichetier");
            int hp = g.Hp;
            Hit(k, 0, g, 20); Hit(k, 1, g, 20);
            Assert.Equal(hp - 4, g.Hp);
            Hit(k, 2, g, 20);
            Assert.Equal(hp - 24, g.Hp);
            Hit(k, 0, g, 20);
            Assert.Equal(hp - 44, g.Hp);
            Quiet(k); EndAll(k);
            hp = g.Hp;
            Hit(k, 3, g, 20);
            Assert.Equal(hp - 2, g.Hp);
        }

        [Fact]
        public void L_oeil_ferme_dort_tant_qu_on_ne_le_touche_pas()
        {
            ArcanaCombat k = Fight(1, "oeil", "rongeur");
            FoeUnit o = Foe(k, "oeil");
            Assert.Equal(MoveOp.Wait, o.Intent.Op);
            Aim(Foe(k, "rongeur"), MoveOp.Wait, 0, -1);
            EndAll(k);
            Assert.False(o.Awake);
            Assert.Equal(MoveOp.Wait, o.Intent.Op);
            Hit(k, 0, o, 3);
            Assert.True(o.Awake);
            Aim(Foe(k, "rongeur"), MoveOp.Wait, 0, -1);
            EndAll(k);
            Assert.True(o.Intent.IsAttack);
        }

        [Fact]
        public void La_papesse_frappe_plus_fort_pour_chaque_carte_epuisee_et_raye_les_votres()
        {
            ArcanaCombat k = Fight(1, "papesse");
            FoeUnit p = Foe(k, "papesse");
            int basis = k.HitValue(p, 10);
            HeroUnit h = k.Hero(0);
            int before = h.Exhausted.Count, total = h.Draw.Count + h.Discard.Count;
            Aim(p, MoveOp.Erase, 0, 0);
            h.Armor = 999;
            EndAll(k);
            Assert.Equal(before + 1, h.Exhausted.Count);
            // « épuisée par la table » : sa propre rature ne nourrit pas son Livre (elle le nourrissait avant le 11 décembre)
            Assert.Equal(0, k.ExhaustedByAnyone);
            Assert.Equal(basis, k.HitValue(p, 10));
            k.ExhaustedByAnyone = 3;
            Assert.Equal(basis + 3, k.HitValue(p, 10));
            k.ExhaustedByAnyone = 50;
            Assert.Equal(basis + 8, k.HitValue(p, 10));   // 12 au plus jusqu'au 11 décembre
        }

        [Fact]
        public void La_balance_fait_payer_l_ecart_de_cartes_a_toute_la_table()
        {
            ArcanaCombat k = Fight(2, "justice");
            FoeUnit j = Foe(k, "justice");
            Hit(k, 0, j, 1); Hit(k, 0, j, 1); Hit(k, 0, j, 1);
            Quiet(k);
            int h0 = k.Hero(0).Hp, h1 = k.Hero(1).Hp;
            EndAll(k);
            Assert.Equal(h0 - 6, k.Hero(0).Hp);
            Assert.Equal(h1 - 6, k.Hero(1).Hp);
            Hit(k, 0, j, 1); Hit(k, 1, j, 1); Quiet(k);
            h0 = k.Hero(0).Hp;
            EndAll(k);
            Assert.Equal(h0, k.Hero(0).Hp);
        }

        [Fact]
        public void Le_convive_prend_la_moitie_de_la_meilleure_armure_et_la_garde()
        {
            ArcanaCombat k = Fight(2, "convive");
            FoeUnit c = Foe(k, "convive");
            k.Hero(1).Armor = 20; Quiet(k);
            EndAll(k);
            Assert.Equal(10, c.Armor);
        }

        [Fact]
        public void Le_blanc_efface_les_intentions_sauf_pour_le_hibou()
        {
            ArcanaCombat k = Fight(3, "blanc", "rongeur");
            FoeUnit r = Foe(k, "rongeur");
            Assert.True(k.IsHidden(r));
            Assert.Equal("?", k.ViewFor(0).Foes.First(f => f.Id == r.Id).Intent);
            Assert.NotEqual("?", k.ViewFor(2).Foes.First(f => f.Id == r.Id).Intent);
            Hit(k, 0, Foe(k, "blanc"), 999);
            Assert.False(k.IsHidden(r));
            Assert.NotEqual("?", k.ViewFor(0).Foes.First(f => f.Id == r.Id).Intent);
        }

        [Fact]
        public void La_tablee_grossit_a_chaque_voix_et_fait_lever_des_convives()
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            var e = new Encounter { Id = "essai" }; e.Foes.Add("tablee"); cat.Add(e);
            var k = new ArcanaCombat(cat, new Rng(3));
            k.AddHero(HeroLoadout.Starter(cat, Four[0], possessed: true)); k.AddHero(HeroLoadout.Starter(cat, Four[1]));
            k.Start("essai");
            FoeUnit t = Foe(k, "tablee");
            int force = t.Force;
            Assert.True(k.UseVoice(0, ShadowOp.Murmure, t.Id));
            Assert.Equal(force + 2, t.Force);
            t.Armor = 0;
            Hit(k, 1, t, t.MaxHp * 35 / 100);
            Assert.Equal(1, k.AliveFoes.Count(f => f.Def.Id == "convive"));
            Hit(k, 1, t, t.MaxHp * 35 / 100);
            Assert.Equal(2, k.AliveFoes.Count(f => f.Def.Id == "convive"));
        }

        [Fact]
        public void L_eclusier_separe_un_heros_de_ses_allies_au_tour_suivant()
        {
            ArcanaCombat k = Fight(2, "eclusier");
            Aim(Foe(k, "eclusier"), MoveOp.Isolate, 0, 1);
            EndAll(k);
            Assert.True(k.Hero(1).Sealed);
            Assert.False(k.Hero(0).Sealed);
            Quiet(k); EndAll(k);
            Assert.False(k.Hero(1).Sealed);
        }

        [Fact]
        public void Le_luminaire_montre_une_main_et_fait_frapper_plus_fort_celui_qu_il_eclaire()
        {
            ArcanaCombat k = Fight(3, "luminaire", "rongeur");
            Aim(Foe(k, "luminaire"), MoveOp.Spotlight, 0, 2);
            Aim(Foe(k, "rongeur"), MoveOp.Wait, 0, -1);
            EndAll(k);
            Assert.Contains(k.Log, e => e.Vfx == "projecteur" && e.Target == 2 && e.Text.Contains("à la vue de tous"));
            Aim(Foe(k, "luminaire"), MoveOp.Wait, 0, -1);
            Aim(Foe(k, "rongeur"), MoveOp.AttackAll, 10, -1);
            int h0 = k.Hero(0).Hp, h2 = k.Hero(2).Hp;
            EndAll(k);
            Assert.True(k.Hero(0).Hp < h0);
            Assert.True(h2 - k.Hero(2).Hp > h0 - k.Hero(0).Hp);
        }

        [Fact]
        public void Le_tampon_rend_une_carte_plus_chere_pour_tout_le_combat()
        {
            ArcanaCombat k = Fight(1, "tamponneur");
            HeroUnit h = k.Hero(0);
            int sum() => h.Deck.Sum(c => k.CostOf(h, c));
            int before = sum();
            Aim(Foe(k, "tamponneur"), MoveOp.Stamp, 0, 0);
            EndAll(k);
            Assert.Equal(before + 1, sum());
        }

        [Fact]
        public void La_braise_du_seraphin_brule_toute_la_table_si_on_la_garde()
        {
            ArcanaCombat k = Fight(2, "seraphin");
            FoeUnit s = Foe(k, "seraphin");
            s.Intent = new Move { Op = MoveOp.Ember, Amount = 2 };
            EndAll(k);
            Assert.All(k.Heroes, h => Assert.Contains(h.Hand, c => c.Def.Id == ArcanaCombat.EmberCard));
            // Le premier l'éteint (1 énergie), le second la garde.
            HeroUnit a = k.Hero(0);
            Assert.True(k.Play(0, a.Hand.FindIndex(c => c.Def.Id == ArcanaCombat.EmberCard)));
            Assert.Equal(2, a.Energy);
            Quiet(k);
            int h0 = a.Hp, h1 = k.Hero(1).Hp;
            EndAll(k);
            Assert.Equal(h0 - 6, a.Hp);
            Assert.Equal(h1 - 6, k.Hero(1).Hp);
            Assert.Equal(1, k.Log.Count(e => e.Vfx == "braise_main" && e.Kind == AEvent.Cursed && e.Card == ArcanaCombat.EmberCard));
        }

        [Fact]
        public void Un_heros_qui_tombe_pendant_son_tour_ne_bloque_pas_la_table()
        {
            ArcanaCombat k = Fight(2, "le_pendu");
            FoeUnit p = Foe(k, "le_pendu");
            Quiet(k); EndAll(k);
            k.EndTurn(1);
            k.Hero(0).Hp = 3;
            int round = k.Round;
            Hit(k, 0, p, 20);
            Assert.False(k.Hero(0).Alive);
            Assert.True(k.Round > round || k.Over);
        }

        [Fact]
        public void La_fiche_de_l_ange_donne_sa_regle_et_son_etat()
        {
            ArcanaCombat k = Fight(2, "lune");
            FoeView v = k.ViewFor(0).Foes[0];
            Assert.Equal("Mille Yeux", v.RuleName);
            Assert.Contains("œil", v.Rule);
            Assert.Equal("Yeux ouverts : 3", v.RuleState);
        }

        // ----- Le sous-boss : la Main de Dieu -----

        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();

        private static ArcanaCombat Hand()
        {
            var k = new ArcanaCombat(Cat, new Rng(5));
            foreach (string c in Four) k.AddHero(HeroLoadout.Starter(Cat, c));
            k.Start("main_de_dieu");
            return k;
        }

        [Fact]
        public void La_Main_de_Dieu_est_un_sous_boss_seul_qui_ouvre_un_coffre()
        {
            foreach (string id in new[] { "main_de_dieu", "ch4_main" })
            {
                Encounter e = Cat.Encounters[id];
                Assert.True(e.Elite);
                Assert.True(e.Chest);
                Assert.False(e.Boss);
                Assert.Equal(new[] { "main_dieu" }, e.Foes);
                Assert.False(string.IsNullOrEmpty(e.Backdrop));
            }
            Assert.Equal("Cinq Doigts", Cat.Foes["main_dieu"].RuleName);
        }

        private static ArcanaCombat SturdyHand(out FoeUnit m)
        {
            ArcanaCombat k = Hand();
            m = k.Foes[0];
            foreach (HeroUnit h in k.Heroes) { h.Hp = h.MaxHp = 400; }
            return k;
        }

        [Fact]
        public void Chaque_doigt_de_la_Main_a_son_coup_et_elle_les_joue_dans_l_ordre()
        {
            ArcanaCombat k = SturdyHand(out FoeUnit m);
            k.Hero(2).Hp = 390; k.Hero(1).Hp = 380;
            // Le Pouce : un seul coup, sur le héros le plus solide.
            Assert.Equal(0, k.ViewFor(0).Foes[0].Finger);
            Assert.Equal(MoveOp.Attack, m.Intent.Op);
            Assert.Equal(1, m.Intent.Hits);
            Assert.Equal(0, m.IntentTarget);
            Assert.Contains("le Pouce écrase", k.IntentText(m));
            Assert.Contains("Ce tour : le Pouce", k.ViewFor(0).Foes[0].RuleState);
            int crush = k.IntentDamage(m);
            int[] hp = k.Heroes.Select(h => h.Hp).ToArray();
            EndAll(k);
            Assert.Equal(new[] { hp[0] - crush, hp[1], hp[2], hp[3] }, k.Heroes.Select(h => h.Hp).ToArray());
            Assert.Contains(k.Log, e => e.Vfx == "doigt_pouce");
            // L'Index : il enferme quelqu'un.
            Assert.Equal(1, k.ViewFor(0).Foes[0].Finger);
            Assert.Equal(MoveOp.Point, m.Intent.Op);
            Assert.Contains("l'Index va enfermer", k.IntentText(m));
            int jailed = m.IntentTarget;
            hp = k.Heroes.Select(h => h.Hp).ToArray();
            EndAll(k);
            Assert.Equal(hp, k.Heroes.Select(h => h.Hp).ToArray());
            Assert.Equal(Cat.Balance.CageTurns, k.Hero(jailed).Jailed);
            // Le Majeur : toute la table, sauf celui qui est enfermé.
            Assert.Equal(2, k.ViewFor(0).Foes[0].Finger);
            Assert.Equal(MoveOp.AttackAll, m.Intent.Op);
            Assert.Contains("le Majeur balaie", k.IntentText(m));
            int sweep = k.IntentDamage(m);
            hp = k.Heroes.Select(h => h.Hp).ToArray();
            EndAll(k);
            for (int i = 0; i < 4; i++) Assert.Equal(i == jailed ? hp[i] : hp[i] - sweep, k.Hero(i).Hp);
            // L'Annulaire : elle se protège et se renforce.
            Assert.Equal(3, k.ViewFor(0).Foes[0].Finger);
            Assert.Contains("l'Annulaire", k.IntentText(m));
            hp = k.Heroes.Select(h => h.Hp).ToArray();
            EndAll(k);
            Assert.Equal(hp, k.Heroes.Select(h => h.Hp).ToArray());
            Assert.Equal(40, m.Armor);
            Assert.Equal(1, m.Force);
            // L'Auriculaire : trois pichenettes au plus fragile.
            Assert.Equal(4, k.ViewFor(0).Foes[0].Finger);
            Assert.Equal(3, m.Intent.Hits);
            Assert.Contains("pichenettes", k.IntentText(m));
            int weakest = k.Heroes.OrderBy(h => h.Hp).ThenBy(h => h.Id).First().Id;
            Assert.Equal(weakest, m.IntentTarget);
            int flick = k.IntentDamage(m);
            hp = k.Heroes.Select(h => h.Hp).ToArray();
            EndAll(k);
            for (int i = 0; i < 4; i++) Assert.Equal(i == weakest ? hp[i] - flick * 3 : hp[i], k.Hero(i).Hp);
            // Et on recommence au Pouce.
            Assert.Equal(0, k.ViewFor(0).Foes[0].Finger);
        }

        [Fact]
        public void L_Index_enferme_un_heros_et_la_table_le_libere_en_blessant_la_Main()
        {
            ArcanaCombat k = SturdyHand(out FoeUnit m);
            EndAll(k);
            int j = m.IntentTarget;
            EndAll(k);
            HeroView jv = k.ViewFor(j).Heroes[j];
            Assert.Equal(Cat.Balance.CageTurns, jv.Jailed);
            Assert.Equal(k.CageSize(m), k.ViewFor(0).Foes[0].Cage);
            Assert.Contains("est enfermé", k.ViewFor(0).Foes[0].RuleState);
            Assert.Contains(k.Log, e => e.Vfx == "enferme" && e.Target == j);
            // Enfermé : aucune carte, aucune fiole.
            Assert.All(jv.Hand, c => Assert.False(c.Playable));
            for (int i = 0; i < k.Hero(j).Hand.Count; i++) Assert.False(k.CanPlay(j, i, m.Id));
            // Il ne compte plus pour l'Assaut général tant qu'il est enfermé.
            Assert.DoesNotContain(j, k.ViewFor(0).Foes[0].AssaultMissing);
            // Un allié blesse la Main : la prise se desserre, puis cède. On sait qui l'a fait.
            int ally = (j + 1) % 4;
            int cage = k.CageSize(m);
            k.DebugHit(k.Hero(ally), m, cage - 1);
            Assert.Equal(1, m.Cage);
            Assert.True(k.Hero(j).Jailed > 0);
            k.DebugHit(k.Hero(ally), m, 5);
            Assert.Equal(0, k.Hero(j).Jailed);
            Assert.Equal(0, m.Cage);
            Assert.Equal(cage, k.ViewFor(0).Heroes[ally].JailBreak);
            Assert.Contains(k.Log, e => e.Vfx == "libere" && e.Target == j);
            // Libre dans le même tour : il peut jouer tout de suite.
            Assert.False(k.Hero(j).Ended);
            Assert.Contains(Enumerable.Range(0, k.Hero(j).Hand.Count), i => k.CanPlay(j, i, m.Id));
        }

        [Fact]
        public void Sans_secours_la_Main_relache_son_prisonnier_au_bout_de_deux_tours()
        {
            ArcanaCombat k = SturdyHand(out FoeUnit m);
            EndAll(k);
            int j = m.IntentTarget;
            EndAll(k);
            Assert.Equal(2, k.Hero(j).Jailed);
            // Les trois autres finissent : le tour de l'enfermé finit avec le leur.
            int r = k.Round;
            foreach (HeroUnit h in k.Heroes.Where(x => x.Id != j)) k.EndTurn(h.Id);
            Assert.Equal(r + 1, k.Round);
            Assert.Equal(1, k.Hero(j).Jailed);
            EndAll(k);
            Assert.Equal(0, k.Hero(j).Jailed);
            Assert.Contains(k.Log, e => e.Vfx == "relache" && e.Target == j);
            Assert.Equal(0, m.Cage);
        }

        [Fact]
        public void Replier_le_doigt_qui_allait_jouer_annule_son_coup()
        {
            ArcanaCombat k = SturdyHand(out FoeUnit m);
            Assert.Equal(5, k.Fingers(m));
            // Le Pouce va jouer. On replie l'Auriculaire : le Pouce frappe quand même.
            k.DebugHit(k.Hero(0), m, m.MaxHp / 5 + 1);
            Assert.Equal(4, k.Fingers(m));
            Assert.Contains(k.Log, e => e.Vfx == "doigt_replie" && e.Text.Contains("l'Auriculaire"));
            Assert.Equal(MoveOp.Attack, m.Intent.Op);
            Assert.Equal("Doigts levés : 4. Ce tour : le Pouce", k.ViewFor(0).Foes[0].RuleState);
            EndAll(k);
            // L'Index va enfermer quelqu'un. La table replie tout jusqu'à l'Index : son coup est annulé, personne n'est enfermé.
            Assert.Equal(MoveOp.Point, m.Intent.Op);
            k.DebugHit(k.Hero(0), m, m.Hp - m.MaxHp / 5 + 2);
            Assert.Equal(1, k.Fingers(m));
            Assert.Equal(MoveOp.Wait, m.Intent.Op);
            Assert.Contains("annulé", k.IntentText(m));
            Assert.Equal(-1, k.ViewFor(0).Foes[0].Finger);
            int[] hp = k.Heroes.Select(h => h.Hp).ToArray();
            EndAll(k);
            Assert.Equal(hp, k.Heroes.Select(h => h.Hp).ToArray());
            Assert.All(k.Heroes, h => Assert.Equal(0, h.Jailed));
            Assert.Contains(k.Log, e => e.Vfx == "doigt_secoue");
            // Ensuite, c'est le poing, à chaque tour.
            Assert.Equal(5, k.ViewFor(0).Foes[0].Finger);
            Assert.Equal(MoveOp.AttackAll, m.Intent.Op);
        }

        [Fact]
        public void Au_dernier_cinquieme_la_Main_ferme_le_poing()
        {
            ArcanaCombat k = Hand();
            FoeUnit m = k.Foes[0];
            m.Hp = m.MaxHp / 5 + 2;
            k.DebugHit(k.Hero(0), m, 4);
            Assert.Equal(1, k.Fingers(m));
            Assert.Equal(MoveOp.AttackAll, m.Intent.Op);
            Assert.Contains("poing", k.IntentText(m));
            Assert.Equal("Poing fermé", k.ViewFor(0).Foes[0].RuleState);
            Assert.Contains(k.Log, e => e.Vfx == "poing");
            Assert.True(k.IntentDamage(m) > 15);
        }

        [Fact]
        public void L_Index_n_enferme_pas_le_dernier_heros_libre()
        {
            ArcanaCombat k = SturdyHand(out FoeUnit m);
            EndAll(k);
            Assert.Equal(MoveOp.Point, m.Intent.Op);
            // Il ne reste qu'un héros debout : l'Index le pique au lieu de l'enfermer.
            k.Hero(1).Hp = 0; k.Hero(2).Hp = 0; k.Hero(3).Hp = 0;
            k.DebugHit(k.Hero(0), m, 1);
            Assert.Equal(MoveOp.Attack, m.Intent.Op);
            Assert.Contains("l'Index pique", k.IntentText(m));
            EndAll(k);
            Assert.Equal(0, k.Hero(0).Jailed);
        }

        [Fact]
        public void L_enquete_sait_qui_a_couvert_le_heros_vise()
        {
            ArcanaCombat k = SturdyHand(out FoeUnit m);
            // Le Pouce vise un héros seul : ce qu'un allié lui donne se sait.
            int shown = m.IntentTarget;
            Assert.True(k.ViewFor(0).Heroes[shown].Shown);
            int helper = (shown + 1) % 4;
            k.CoverForTest(k.Hero(helper), k.Hero(shown), 7);
            k.CoverForTest(k.Hero(shown), k.Hero(shown), 9);
            Assert.Equal(7, k.ViewFor(0).Heroes[helper].ShownCover);
            Assert.Equal(0, k.ViewFor(0).Heroes[shown].ShownCover);
            // L'Assaut général est retiré : plus personne ne « fait attendre » quoi que ce soit, le compteur reste à zéro.
            k.AddMark(k.Hero(0), m, Suit.Epee, 1); k.AddMark(k.Hero(1), m, Suit.Denier, 1); k.AddMark(k.Hero(3), m, Suit.Baton, 1);
            EndAll(k);
            Assert.Equal(new[] { 0, 0, 0, 0 }, k.ViewFor(0).Heroes.Select(h => h.AssaultHeldUp).ToArray());
        }

        /// La bulle au survol d'une intention (Loïc, 11 décembre : « on ne comprend pas ce que va faire le boss ») :
        /// chaque coup a un nom et une phrase complète, avec la cible et le chiffre montré à côté du dessin.
        [Fact]
        public void Chaque_coup_d_ange_s_explique_en_une_phrase()
        {
            ArcanaCombat k = Fight(2, "amoureux");
            FoeUnit a = Foe(k, "amoureux");
            foreach (MoveOp op in System.Enum.GetValues(typeof(MoveOp)))
            {
                Aim(a, op, 3, 0);
                IntentView iv = k.ViewFor(0).Foes[0].Intents[0];
                Assert.False(string.IsNullOrEmpty(iv.Title), op.ToString());
                Assert.False(string.IsNullOrEmpty(iv.Help), op.ToString());
                Assert.EndsWith(".", iv.Help);
                Assert.DoesNotContain("prépare quelque chose", iv.Help);
            }
            Aim(a, MoveOp.Attack, 5, 1);
            IntentView hit = k.ViewFor(0).Foes[0].Intents[0];
            Assert.Equal("Attaque", hit.Title);
            Assert.Contains(k.Hero(1).Name, hit.Help);
            Assert.Contains(hit.Amount + " dégât", hit.Help);
            Assert.Equal("", hit.Picto);
            // un coup qui n'avait qu'un « ? » a maintenant son dessin
            Aim(a, MoveOp.Isolate, 0, 1);
            IntentView gate = k.ViewFor(0).Foes[0].Intents[0];
            Assert.Equal("ecluse", gate.Picto);
            Assert.Contains(k.Hero(1).Name, gate.Help);
        }

        [Fact]
        public void Une_intention_cachee_dit_pourquoi_on_ne_la_voit_pas()
        {
            // la Voix sans Bouche cache ses intentions ; le Hibou (siège 2) les voit quand même
            ArcanaCombat k = Fight(3, "ombre");
            FoeUnit o = Foe(k, "ombre");
            Aim(o, MoveOp.Attack, 9, 0);
            IntentView blind = k.ViewFor(0).Foes[0].Intents[0];
            Assert.True(blind.Hidden);
            Assert.Equal("Intention cachée", blind.Title);
            Assert.Contains(o.Name, blind.Help);
            Assert.Contains("Hibou", blind.Help);
            IntentView seen = k.ViewFor(2).Foes[0].Intents[0];
            Assert.Equal("Attaque", seen.Title);
            Assert.Contains(k.Hero(0).Name, seen.Help);
        }

        /// Le repère dessiné sur l'ange et sur le héros (Loïc, 11 décembre : « un portrait cœur de celui qu'il choisit, pour tous
        /// les boss à effet comme lui ») : la règle dit qui est désigné, et par quel dessin.
        [Fact]
        public void L_ange_qui_designe_un_heros_dit_lequel()
        {
            ArcanaCombat k = Fight(2, "amoureux");
            FoeUnit a = Foe(k, "amoureux");
            a.Bound = -1;
            Assert.Equal(-1, k.ViewFor(0).Foes[0].LinkHero);
            Assert.Equal("", k.ViewFor(0).Foes[0].Link);
            Assert.Equal("", k.ViewFor(0).Foes[0].LinkText);
            a.Bound = 1;
            FoeView v = k.ViewFor(0).Foes[0];
            Assert.Equal("coeur", v.Link);
            Assert.Equal(1, v.LinkHero);
            // la bulle : un titre, et une phrase qui nomme l'ange et le héros
            Assert.Contains(a.Name, v.LinkTitle);
            Assert.Contains(k.Heroes[1].Name, v.LinkText);
            Assert.Contains("moitié", v.LinkText);

            ArcanaCombat r = Fight(3, "reflet", "reflet", "reflet");
            foreach (FoeView fv in r.ViewFor(0).Foes) { Assert.Equal("miroir", fv.Link); Assert.Equal(fv.Bound, fv.LinkHero); Assert.True(fv.LinkHero >= 0); Assert.Contains(r.Heroes[fv.LinkHero].Name, fv.LinkText); }

            // le Delta : personne tant que nul n'a joué, puis le premier à jouer une carte
            ArcanaCombat d = Fight(2, "delta");
            Assert.Equal(-1, d.ViewFor(0).Foes[0].LinkHero);
            Hit(d, 1, Foe(d, "delta"), 5);
            Assert.Equal("regard", d.ViewFor(0).Foes[0].Link);
            Assert.Equal(1, d.ViewFor(0).Foes[0].LinkHero);
            Assert.Contains(d.Heroes[1].Name, d.ViewFor(0).Foes[0].LinkText);

            // la Voix sans Bouche : l'auteur du plus gros coup du tour
            ArcanaCombat e = Fight(2, "ombre");
            Assert.Equal(-1, e.ViewFor(0).Foes[0].LinkHero);
            Hit(e, 0, Foe(e, "ombre"), 6);
            Hit(e, 1, Foe(e, "ombre"), 11);
            Assert.Equal("echo", e.ViewFor(0).Foes[0].Link);
            Assert.Equal(1, e.ViewFor(0).Foes[0].LinkHero);
            Assert.Contains(e.Heroes[1].Name, e.ViewFor(0).Foes[0].LinkText);
            Assert.Contains("dégât", e.ViewFor(0).Foes[0].LinkText);
        }
    }
}
