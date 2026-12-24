using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    public class ArcanaTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();

        private static ArcanaCombat Fight(params string[] classes)
        {
            var k = new ArcanaCombat(Cat, new Rng(42));
            foreach (string c in classes) k.AddHero(HeroLoadout.Starter(Cat, c));
            k.Start("marge");
            return k;
        }

        /// Met une carte précise dans la main d'un héros et renvoie sa position.
        private static int Give(ArcanaCombat k, int hero, string cardId, bool up = false)
        {
            HeroUnit h = k.Hero(hero);
            h.Hand.Add(new CardInst { Def = Cat.Cards[cardId], Up = up });
            return h.Hand.Count - 1;
        }

        private static FoeUnit First(ArcanaCombat k) => k.AliveFoes.First();

        [Fact]
        public void Chaque_classe_a_10_gestes_et_22_souvenirs()
        {
            foreach (HeroClass h in Cat.Classes.Values)
            {
                Assert.Equal(10, h.Starter.Count);
                Assert.True(h.Loot.Count >= 34, h.Id);
                Assert.Equal(2, h.Loot.Count(id => Cat.Cards[id].Louche));
                Assert.True(h.Loot.Count(id => Cat.Cards[id].Accord) >= 3, h.Id);
            }
        }

        [Fact]
        public void Debut_de_tour_5_cartes_3_energies()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud, ArcanaContent.Hibou);
            Assert.Equal(5, k.Hero(0).Hand.Count);
            Assert.Equal(3, k.Hero(0).Energy);
            Assert.Equal(5, k.Hero(0).Draw.Count);
        }

        [Fact]
        public void Jouer_une_carte_coute_de_l_energie_et_part_en_defausse()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud);
            int i = Give(k, 0, "langue");
            FoeUnit f = First(k);
            int hp = f.Hp;
            Assert.True(k.Play(0, i, f.Id));
            Assert.Equal(hp - Cat.Cards["langue"].Effects[0].Amount, f.Hp);
            Assert.Equal(2, k.Hero(0).Energy);
            Assert.Contains(k.Hero(0).Discard, c => c.Def.Id == "langue");
        }

        [Fact]
        public void Pas_assez_d_energie_refuse()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud);
            k.Hero(0).Energy = 1;
            int i = Give(k, 0, "coup_de_tete");
            Assert.False(k.Play(0, i, First(k).Id));
        }

        [Fact]
        public void La_main_est_defaussee_et_la_pioche_se_remelange()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud);
            k.EndTurn(0);
            Assert.Equal(2, k.Round);
            Assert.Equal(5, k.Hero(0).Hand.Count);
            Assert.Empty(k.Hero(0).Draw);
            k.EndTurn(0);
            Assert.Equal(5, k.Hero(0).Hand.Count);
            Assert.Equal(5, k.Hero(0).Draw.Count);
        }

        [Fact]
        public void L_armure_ne_dure_qu_un_tour_sauf_effet_d_une_carte()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud);
            HeroUnit h = k.Hero(0);
            foreach (FoeUnit f in k.Foes) f.Intent = new Move { Op = MoveOp.Armor, Amount = 0 };
            h.Armor = 20;
            int i = Give(k, 0, "ecrasement");
            FoeUnit t = First(k);
            t.Hp = t.MaxHp = 60;   // assez de vie pour encaisser le coup entier, quel que soit l'équilibrage (Balance.FoeHpPercent)
            int hp = t.Hp;
            k.Play(0, i, t.Id);
            // Écrasement : 4 dégâts, plus ton Armure.
            Assert.Equal(hp - (4 + 20), t.Hp);
            k.EndTurn(0);
            Assert.Equal(0, h.Armor);
            // Avec la carte Cuir Épais, il en garde la moitié.
            foreach (FoeUnit f in k.Foes) f.Intent = new Move { Op = MoveOp.Armor, Amount = 0 };
            k.Play(0, Give(k, 0, "cuir_epais"));
            h.Armor = 20;
            k.EndTurn(0);
            Assert.Equal(10, h.Armor);
        }

        [Fact]
        public void Provocation_fait_encaisser_a_la_place_de_l_allie_choisi()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud, ArcanaContent.Rat);
            HeroUnit toad = k.Hero(0), rat = k.Hero(1);
            foreach (FoeUnit f in k.Foes) { f.Intent = new Move { Op = MoveOp.AttackAll, Amount = 6 }; f.IntentTarget = -1; }
            int before = k.IncomingFor(rat);
            Assert.True(before > 0);
            k.Play(0, Give(k, 0, "provocation"), rat.Id);
            Assert.Equal(0, k.IncomingFor(rat));
            Assert.Equal(before * 2, k.IncomingFor(toad));
            int ratHp = rat.Hp;
            k.EndTurn(0); k.EndTurn(1);
            Assert.Equal(ratHp, rat.Hp);
            Assert.Equal(-1, rat.GuardedBy);
        }

        [Fact]
        public void Le_Crapaud_recupere_des_PV_apres_chaque_combat()
        {
            var run = new ArcanaRun(Cat, new Rng(5));
            run.AddPlayer(ArcanaContent.Crapaud); run.AddPlayer(ArcanaContent.Rat);
            ArcanaCombat k = run.StartCombat("marge");
            foreach (HeroUnit h in k.Heroes) h.Hp = 20;
            foreach (FoeUnit f in k.Foes.ToList()) { f.Hp = 1; f.Armor = 0; k.Play(1, Give(k, 1, "babiole"), f.Id); }
            Assert.True(k.Won);
            run.AfterCombat(k);
            int heal = Cat.Balance.HealAfterFightPercent;
            // La vie est rare : plus de soin après un combat, sauf le « Sang Épais » du Crapaud (4 PV).
            Assert.Equal(0, heal);
            Assert.Equal(20 + 4, run.Party[0].Hp);
            Assert.Equal(20 + k.Heroes[1].MaxHp * heal / 100, run.Party[1].Hp);
        }

        [Fact]
        public void Le_sang_verse_par_ses_propres_cartes_revient_a_moitie_pas_les_coups_des_anges()
        {
            var run = new ArcanaRun(Cat, new Rng(5));
            run.AddPlayer(ArcanaContent.Serpent); run.AddPlayer(ArcanaContent.Rat);
            ArcanaCombat k = run.StartCombat("marge");
            foreach (HeroUnit h in k.Heroes) h.Hp = 30;
            // Le Serpent paie trois Saignées de sa poche : 6 PV (2 chacune depuis le 11 décembre). Le Rat perd 10 PV sous les coups (posés à la main).
            for (int i = 0; i < 3; i++) k.Play(0, Give(k, 0, "saignee"));
            Assert.Equal(24, k.Heroes[0].Hp);
            Assert.Equal(6, k.ViewFor(0).Heroes[0].SelfBled);
            k.Heroes[1].Hp = 20;
            foreach (FoeUnit f in k.Foes.ToList()) { f.Hp = 1; f.Armor = 0; k.Play(1, Give(k, 1, "babiole"), f.Id); }
            Assert.True(k.Won);
            CombatReport rep = run.AfterCombat(k);
            Assert.Equal(50, Cat.Balance.SelfBleedReturnPercent);
            Assert.Equal(24 + 3, run.Party[0].Hp);
            Assert.Equal(20, run.Party[1].Hp);
            Assert.Equal(new[] { 6, 0 }, rep.SelfBled);
            Assert.Equal(new[] { 3, 0 }, rep.BledBack);
        }

        [Fact]
        public void Entaille_ajoute_des_degats_a_chaque_coup_de_toute_l_equipe()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud, ArcanaContent.Rat);
            FoeUnit f = First(k);
            k.Play(0, Give(k, 0, "coup_de_tete"), f.Id);
            int hp = f.Hp;
            k.Play(1, Give(k, 1, "babiole"), f.Id);
            Assert.Equal(hp - 7, f.Hp);
        }

        [Fact]
        public void Rat_recoit_une_babiole_chaque_tour_et_elle_se_mue()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat);
            HeroUnit h = k.Hero(0);
            int i = h.Hand.FindIndex(c => c.Def.Id == "babiole");
            Assert.True(i >= 0);
            k.Play(0, i, First(k).Id);
            Assert.Contains(h.Exhausted, c => c.Def.Id == "babiole");
            Assert.Equal(3, h.Energy);
        }

        [Fact]
        public void Gage_saisit_l_ennemi_quand_il_depasse_ses_pv()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat);
            FoeUnit f = First(k);
            f.Hp = 20; f.Armor = 0;
            k.Hero(0).Energy = 5;
            k.Play(0, Give(k, 0, "mise_en_gage"), f.Id);
            Assert.True(f.Alive);
            Assert.Equal(12, f.Marks[(int)Suit.Denier]);
            // Saisie tout de suite : Chapardage fait 6 dégâts (14 PV) puis 7 Gages (19) : l'ange tombe sans attendre la fin du tour.
            k.Play(0, Give(k, 0, "chapardage"), f.Id);
            Assert.False(f.Alive);
            Assert.Contains(k.Log, e => e.Kind == AEvent.Seized);
        }

        [Fact]
        public void Brulure_ronge_a_la_fin_du_tour_puis_baisse()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent);
            FoeUnit f = k.AliveFoes.First(x => x.Def.Id == "rongeur");
            k.Play(0, Give(k, 0, "venin"), f.Id);
            int hp = f.Hp;
            // Le Choriste soignerait l'ange blessé s'il n'avait pas été frappé du tour : on lui coupe le souffle.
            foreach (FoeUnit o in k.AliveFoes.Where(x => x.Def.Trait == Trait.NoteTenue)) o.HitThisRound = true;
            k.EndTurn(0);
            Assert.Equal(hp - 7, f.Hp);
            Assert.Equal(6, f.Marks[(int)Suit.Baton]);
        }

        [Fact]
        public void Serpent_pioche_a_sa_premiere_mue_du_tour()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent);
            HeroUnit h = k.Hero(0);
            int before = h.Hand.Count;
            k.Play(0, Give(k, 0, "etincelle"), First(k).Id);
            Assert.Equal(before + 1, h.Hand.Count);
        }

        [Fact]
        public void Hibou_les_cartes_Veille_restent_en_main_et_grandissent()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou);
            HeroUnit h = k.Hero(0);
            Give(k, 0, "serres");
            k.EndTurn(0);
            int i = h.Hand.FindIndex(c => c.Def.Id == "serres");
            Assert.True(i >= 0);
            Assert.Equal(1, h.Hand[i].Kept);
            FoeUnit f = First(k);
            f.Armor = 0;
            int hp = f.Hp;
            k.Play(0, i, f.Id);
            // Serres : 12 dégâts, +5 par tour passé dans ta main.
            Assert.Equal(hp - (12 + 5), f.Hp);
        }

        [Fact]
        public void Aveu_donne_de_l_armure_a_la_premiere_carte_de_chaque_heros()
        {
            ArcanaCombat k = Fight(ArcanaContent.Hibou, ArcanaContent.Crapaud);
            FoeUnit f = First(k);
            k.Play(0, Give(k, 0, "confession"), f.Id);
            k.Play(1, Give(k, 1, "bond"), f.Id);
            Assert.Equal(2, k.Hero(1).Armor);
            k.Play(1, Give(k, 1, "bond"), f.Id);
            Assert.Equal(2, k.Hero(1).Armor);
        }

        [Fact]
        public void Un_combat_qui_traine_finit_toujours_le_Ciel_s_impatiente()
        {
            // 10 déc. : un Hibou seul sous 1 499 Armure d'Aveu et un Séraphin qu'il ne blessait plus, 22 890 tours chez les robots.
            ArcanaCombat k = Fight(ArcanaContent.Hibou);
            HeroUnit h = k.Hero(0);
            foreach (FoeUnit f in k.Foes) f.Hp = f.MaxHp = 100000;
            int start = Cat.Balance.ImpatienceRound;
            Assert.True(start >= 15, "le filet ne doit pas toucher un combat normal");
            while (k.Round < start - 1) { h.Hp = h.MaxHp = 100000; k.EndTurn(0); }
            Assert.DoesNotContain(k.Log, e => e.Text != null && e.Text.Contains("s'impatiente"));
            int[] before = k.AliveFoes.Select(f => f.Force).ToArray();
            h.Hp = h.MaxHp = 100000;
            k.EndTurn(0);
            Assert.Equal(start, k.Round);
            Assert.Single(k.Log, e => e.Text != null && e.Text.StartsWith("Le Ciel s'impatiente"));
            Assert.Equal(k.AliveFoes.Count(), k.Log.Count(e => e.Kind == AEvent.Buffed && e.Amount == Cat.Balance.ImpatienceForce && e.Vfx == "force"));
            int[] after = k.AliveFoes.Select(f => f.Force).ToArray();
            for (int i = 0; i < after.Length; i++) Assert.True(after[i] >= before[i] + Cat.Balance.ImpatienceForce);
            h.Hp = h.MaxHp = 100000;
            k.EndTurn(0);
            Assert.Single(k.Log, e => e.Text != null && e.Text.StartsWith("Le Ciel s'impatiente"));
            Assert.All(k.AliveFoes, f => Assert.True(f.Force >= 2 * Cat.Balance.ImpatienceForce));
        }

        [Fact]
        public void Marquer_un_ange_a_quatre_ne_declenche_plus_rien()
        {
            // L'Assaut général a été retiré le 8 décembre (Loïc : « c'est nul ») : les Marques gardent chacune leur effet, rien de plus.
            Assert.False(Cat.Balance.Assault);
            ArcanaCombat k = Fight(ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent);
            FoeUnit f = k.Foes[0];
            f.Hp = f.MaxHp = 500;
            int[] hands = k.Heroes.Select(h => h.Hand.Count).ToArray();
            k.Play(1, Give(k, 1, "mise_en_gage"), f.Id);
            k.Play(2, Give(k, 2, "confession"), f.Id);
            k.Play(3, Give(k, 3, "morsure"), f.Id);
            k.Play(0, Give(k, 0, "coup_de_tete"), f.Id);
            Assert.Equal(0, k.GrandArcanes);
            Assert.DoesNotContain(k.Log, e => e.Kind == AEvent.GrandArcane);
            Assert.False(f.Stunned);
            Assert.True(f.Hp > 500 - 40);
            Assert.All(f.Marks, n => Assert.True(n > 0));
            for (int i = 0; i < 4; i++) Assert.Equal(hands[i], k.Hero(i).Hand.Count);
            // L'écran n'a plus rien à montrer : ni cases cochées, ni « il manque untel », ni règle.
            FoeView v = k.ViewFor(0).Foes[0];
            Assert.DoesNotContain(true, v.Tagged);
            Assert.Empty(v.AssaultMissing);
            Assert.Equal("", k.AssaultRule);
        }

        [Fact]
        public void Langue_Collante_double_les_degats_des_autres_seulement()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud, ArcanaContent.Serpent);
            FoeUnit f = First(k);
            f.Hp = f.MaxHp = 300;
            k.Play(0, Give(k, 0, "langue_collante"), f.Id);
            f.Marks[(int)Suit.Epee] = 0; f.Tagged[(int)Suit.Epee] = false;
            int hp = f.Hp;
            k.Play(0, Give(k, 0, "langue"), f.Id);
            Assert.Equal(hp - 6, f.Hp);
            f.Marks[(int)Suit.Epee] = 0; f.Tagged[(int)Suit.Epee] = false;
            k.Play(1, Give(k, 1, "crachat"), f.Id);
            Assert.Equal(hp - 6 - 2 * 6, f.Hp);
        }

        [Fact]
        public void Bucher_coute_moins_cher_pour_chaque_carte_muee_par_n_importe_qui()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent, ArcanaContent.Rat);
            int i = Give(k, 0, "bucher");
            Assert.Equal(9, k.CostOf(k.Hero(0), k.Hero(0).Hand[i]));
            k.Play(1, k.Hero(1).Hand.FindIndex(c => c.Def.Id == "babiole"), First(k).Id);
            Assert.Equal(8, k.CostOf(k.Hero(0), k.Hero(0).Hand[i]));
        }

        [Fact]
        public void Decoction_fait_poser_des_brulures_aux_coups_d_un_allie()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent, ArcanaContent.Rat);
            FoeUnit f = First(k);
            k.Play(0, Give(k, 0, "decoction"), 1);
            k.Play(1, Give(k, 1, "babiole"), f.Id);
            k.Play(1, Give(k, 1, "babiole"), f.Id);
            Assert.Equal(4, f.Marks[(int)Suit.Baton]);
        }

        [Fact]
        public void Ruse_une_carte_defaussee_se_joue_toute_seule()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat);
            HeroUnit h = k.Hero(0);
            h.Hand.Clear();
            Give(k, 0, "petard");
            int i = Give(k, 0, "entourloupe");
            int hp = k.AliveFoes.Sum(f => f.Hp);
            k.Play(0, i, -1, 0);
            Assert.Equal(hp - 7 * 3, k.AliveFoes.Sum(f => f.Hp));
        }

        [Fact]
        public void Le_Grelot_grossit_et_passe_chez_un_allie()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat, ArcanaContent.Crapaud);
            k.Play(0, Give(k, 0, "grelot"), First(k).Id);
            CardInst g = k.Hero(1).Hand.FirstOrDefault(c => c.Def.Id == "grelot");
            Assert.NotNull(g);
            Assert.Equal(6, g.Bonus);
        }

        [Fact]
        public void Carte_louche_Gloutonnerie_devore_les_Presages()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud, ArcanaContent.Rat);
            FoeUnit f = First(k);
            f.Hp = f.MaxHp = 300;
            k.Play(1, Give(k, 1, "mise_en_gage"), f.Id);
            k.Play(0, Give(k, 0, "gloutonnerie"), f.Id);
            Assert.Equal(0, f.Marks.Sum());
        }

        [Fact]
        public void Les_Voix_du_possede_sont_anonymes_et_limitees()
        {
            var k = new ArcanaCombat(Cat, new Rng(3));
            k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Crapaud));
            k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Rat, null, true));
            k.Start("marge");
            Assert.False(k.UseVoice(0, ShadowOp.Murmure, First(k).Id));
            Assert.True(k.UseVoice(1, ShadowOp.Malefice, 0));
            ArcanaEvent pub = k.Log.Last(e => e.Kind == AEvent.Voice && e.Visibility == Visibility.Public);
            Assert.Equal(-1, pub.Actor);
            Assert.StartsWith("Une voix", pub.Text);
            Assert.Equal("stigmate", k.Hero(0).Draw.Last().Def.Id);
            k.UseVoice(1, ShadowOp.Grippe, 0);
            k.UseVoice(1, ShadowOp.FauxPas, First(k).Id);
            Assert.False(k.UseVoice(1, ShadowOp.Murmure, First(k).Id));
        }

        [Fact]
        public void La_vue_d_un_joueur_ne_montre_pas_la_main_des_autres()
        {
            var k = new ArcanaCombat(Cat, new Rng(3));
            k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Crapaud));
            k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Rat, null, true));
            k.Start("soupcon");
            PlayerView v = k.ViewFor(0);
            Assert.NotNull(v.Heroes[0].Hand);
            Assert.Null(v.Heroes[1].Hand);
            Assert.False(v.Heroes[1].Possessed);
            Assert.Equal(k.Hero(1).Hand.Count, v.Heroes[1].HandCount);
            Assert.Equal("?", v.Foes[0].Intent);
            Assert.True(k.ViewFor(1).Heroes[1].Possessed);
        }

        [Fact]
        public void Le_Hibou_voit_seul_les_intentions_cachees()
        {
            var k = new ArcanaCombat(Cat, new Rng(3));
            k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Crapaud));
            k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Hibou));
            k.Start("soupcon");
            Assert.Equal("?", k.ViewFor(0).Foes[0].Intent);
            Assert.NotEqual("?", k.ViewFor(1).Foes[0].Intent);
        }

        [Fact]
        public void Amelioration_plus_40_pour_cent_ou_un_de_moins()
        {
            var k = new ArcanaCombat(Cat, new Rng(1));
            Assert.Equal(6 + 2, k.Value(new CardInst { Def = Cat.Cards["langue"], Up = true }, Cat.Cards["langue"].Effects[0]));
            HeroUnit h = k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Crapaud));
            // Une carte sans chiffre qui monte coûte 1 de moins améliorée...
            Assert.Equal(1, k.CostOf(h, new CardInst { Def = Cat.Cards["double_peau"], Up = true }));
            // ... mais une carte à 1 ne descend jamais à 0 (refonte du 10 décembre), même Vive.
            Assert.Equal(1, k.CostOf(h, new CardInst { Def = Cat.Cards["dos_rond"], Mention = Cat.Mentions["vive"] }));
            Assert.Equal(1, k.CostOf(h, new CardInst { Def = Cat.Cards["ecrasement"], Up = true }));
        }

        [Fact]
        public void Vote_secret_avec_bulletin_en_trop_du_possede()
        {
            var v = new VoteSession(VoteMode.Secret, 2, new[] { 0, 1, 2, 3 }, 2) { ExtraBallot = true };
            v.Cast(0, 0); v.Cast(1, 0); v.Cast(2, 1); v.Cast(3, 1);
            Assert.False(v.CastExtra(0, 1));
            Assert.True(v.CastExtra(2, 1));
            VoteResult r = v.Resolve(new Rng(1));
            Assert.Equal(1, r.Winner);
            Assert.Equal(5, r.BallotCount);
            Assert.Null(r.PublicBallots);
        }

        [Fact]
        public void Vote_public_montre_qui_a_vote_quoi_et_unanimite()
        {
            var v = new VoteSession(VoteMode.Public, 3, new[] { 0, 1, 2 }, 1);
            v.Cast(0, 2); v.Cast(1, 2); v.Cast(2, 0);
            VoteResult r = v.Resolve(new Rng(1));
            Assert.Equal(2, r.Winner);
            Assert.Equal(2, r.PublicBallots[1]);

            var u = new VoteSession(VoteMode.Unanimity, 2, new[] { 0, 1, 2, 3 }, 1);
            u.Cast(0, 0); u.Cast(1, 0); u.Cast(2, 0); u.Cast(3, 1);
            Assert.Equal(1, u.Resolve(new Rng(1)).Winner);
        }

        [Fact]
        public void La_Balance_penche_du_cote_du_possede()
        {
            var v = new VoteSession(VoteMode.Secret, 2, new[] { 0, 1, 2, 3 }, 3) { PossessedBreaksTies = true };
            v.Cast(0, 0); v.Cast(1, 0); v.Cast(2, 1); v.Cast(3, 1);
            VoteResult r = v.Resolve(new Rng(1));
            Assert.True(r.Tie);
            Assert.Equal(1, r.Winner);
        }

        [Fact]
        public void Tribunal_possede_trouve_un_autre_joueur_le_devient()
        {
            var run = new ArcanaRun(Cat, new Rng(5));
            foreach (string c in new[] { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent }) run.AddPlayer(c);
            run.Possessed = 1; run.Party[1].Possessed = true;
            var t = new Tribunal(new[] { 0, 1, 2, 3 });
            t.Vote(0, 1); t.Vote(2, 1); t.Vote(3, 1); t.Vote(1, 0);
            TribunalResult r = t.Resolve(run.Rng, run.Possessed);
            Assert.True(r.Convicted && r.WasPossessed);
            Assert.NotEqual(1, r.NewPossessed);
            run.ApplyVerdict(r);
            Assert.Equal(r.NewPossessed, run.Possessed);
            Assert.False(run.Party[1].Possessed);
            Assert.True(run.Party[r.NewPossessed].Possessed);
            Assert.Equal(1, run.Exorcisms);
            // chacun des autres reçoit une relique puissante, une insigne que personne d'autre ne porte (Loïc, 20 décembre) ; le délivré, rien
            Assert.Equal(new[] { 0, 2, 3 }, r.Relics.Keys.OrderBy(k => k));
            Assert.Empty(run.Party[1].Relics);
            foreach (var kv in r.Relics)
            {
                Assert.True(Cat.Relics[kv.Value].Insigne);
                Assert.Contains(kv.Value, run.Party[kv.Key].Relics);
            }
            Assert.Equal(3, r.Relics.Values.Distinct().Count());
        }

        [Fact]
        public void Tribunal_innocent_condamne_recoit_l_Opprobre_et_la_Dime_monte()
        {
            var run = new ArcanaRun(Cat, new Rng(5));
            foreach (string c in new[] { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent }) run.AddPlayer(c);
            run.Possessed = 1; run.Party[1].Possessed = true;
            var t = new Tribunal(new[] { 0, 1, 2, 3 });
            t.Vote(0, 2); t.Vote(1, 2); t.Vote(3, 2); t.Vote(2, -1);
            TribunalResult r = t.Resolve(run.Rng, run.Possessed);
            Assert.True(r.Convicted);
            Assert.False(r.WasPossessed);
            run.ApplyVerdict(r);
            Assert.Equal(1, run.Possessed);
            Assert.Equal(2, run.Dime);
            Assert.Contains(run.Party[2].Deck, c => c.Def.Id == "opprobre");
        }

        [Fact]
        public void Tribunal_sans_majorite_ne_condamne_personne()
        {
            var t = new Tribunal(new[] { 0, 1, 2, 3 });
            t.Vote(0, 1); t.Vote(1, 0); t.Vote(2, 1); t.Vote(3, -1);
            Assert.False(t.Resolve(new Rng(1), 1).Convicted);
        }

        [Fact]
        public void Une_campagne_de_bots_se_termine()
        {
            var rng = new Rng(99);
            var run = new ArcanaRun(Cat, rng);
            foreach (string c in new[] { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent }) run.AddPlayer(c);
            run.PickPossessed();
            ArcanaCombat k = run.StartCombat("marge");
            int guard = 0;
            while (!k.Over && guard++ < 80) ArcanaBot.PlayRound(k, id => id == run.Possessed ? BotStyle.Traitre : BotStyle.Coordonne, rng);
            Assert.True(k.Over);
            List<ArcanaCard> offers = run.Offers(0);
            Assert.Equal(3, offers.Count);
        }
    }
}
