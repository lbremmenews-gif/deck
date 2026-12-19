using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les cartes d'hôte de Melchisédech (demande de Loïc du 12 décembre : « je veux aussi que le boss final ait en plus des cartes qui
    /// lui sont propres en fonction de quel héros le contrôle, que ce soit le rat, le poisson, le serpent etc. »).
    public class HostCardsTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();
        private static readonly string[] Four = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };
        private static readonly string[] Others = { ArcanaContent.Poisson, ArcanaContent.Chien, ArcanaContent.Rat, ArcanaContent.Hibou };
        private static readonly string[] Classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent, ArcanaContent.Poisson, ArcanaContent.Chien };

        /// Un combat final où ce héros porte Melchisédech.
        private static ArcanaCombat Final(string host, out ArcanaRun run, ulong seed = 5, string[] with = null, ArcanaCatalog cat = null)
        {
            string[] party = with ?? (Four.Contains(host) ? Four : Others);
            run = new ArcanaRun(cat ?? Cat, new Rng(seed));
            foreach (string c in party) run.AddPlayer(c);
            run.SetPossessed(Array.IndexOf(party, host));
            return run.StartFinal();
        }

        private static ArcanaCombat Final(string host) => Final(host, out ArcanaRun _);

        /// Pose une carte précise (elle est ajoutée à sa main), avec de quoi la payer.
        private static BossPlay Pose(ArcanaCombat k, string id, int target = -1, bool hidden = false)
        {
            k.Boss.Hand.Add(Cat.BossCards[id]);
            k.Boss.Energy = Math.Max(k.Boss.Energy, Cat.BossCards[id].Cost);
            Assert.True(k.BossPlayCard(k.Boss.Hand.Count - 1, target, hidden), id);
            return k.Boss.Committed[k.Boss.Committed.Count - 1];
        }

        /// Melchisédech a parlé, les héros passent : ses cartes tombent, et il annonce le tour suivant.
        private static void Resolve(ArcanaCombat k)
        {
            if (k.Announcing) Assert.True(k.BossCommit());
            foreach (HeroUnit h in k.Heroes.Where(x => x.Alive && !x.Ended).ToList()) k.EndTurn(h.Id);
        }

        [Fact]
        public void Chaque_heros_donne_ses_cartes_a_Melchisedech_et_seulement_les_siennes()
        {
            foreach (string cls in Classes)
            {
                Assert.True(Cat.HostDeck.ContainsKey(cls), cls);
                List<string> mine = Cat.HostDeck[cls];
                Assert.Equal(3, mine.Count);
                Assert.Equal(2, mine.Distinct().Count());
                foreach (string id in mine)
                {
                    Assert.StartsWith("hote_", id);
                    Assert.Equal(cls, Cat.BossCards[id].HostClass);
                    Assert.False(Cat.BossDeck.Contains(id));     // jamais dans son jeu de base
                    Assert.False(string.IsNullOrEmpty(Cat.BossCards[id].Flavor));
                }
                ArcanaCombat k = Final(cls, out ArcanaRun run);
                BossLoadout bl = run.FinalLoadout();
                Assert.Equal(cls, bl.HostClass);
                Assert.Contains(bl.Notes, n => n.Contains("Il porte") && mine.All(id => n.Contains(Cat.BossCards[id].Name)));
                List<BossCard> all = k.Boss.Draw.Concat(k.Boss.Hand).ToList();
                Assert.Equal(Cat.BossDeck.Count + bl.ExtraCards.Count + mine.Count, all.Count);
                foreach (string id in mine.Distinct()) Assert.Equal(mine.Count(x => x == id), all.Count(c => c.Id == id));
                Assert.DoesNotContain(all, c => c.HostClass != null && c.HostClass != cls);
            }
            // douze cartes en tout, deux par héros
            Assert.Equal(12, Cat.BossCards.Values.Count(c => c.HostClass != null));
        }

        [Fact]
        public void Le_texte_de_chaque_carte_d_hote_se_lit_sans_accolade()
        {
            foreach (string cls in Classes)
            {
                ArcanaCombat k = Final(cls);
                foreach (string id in Cat.HostDeck[cls].Distinct())
                {
                    string t = k.BossCardText(Cat.BossCards[id]);
                    Assert.DoesNotContain("{", t);
                    Assert.True(t.Split(' ').Length <= 22, id + " : " + t);
                }
            }
        }

        [Fact]
        public void Le_Dos_du_Crapaud_donne_Armure_et_Piquants_jusqu_a_son_prochain_tour()
        {
            ArcanaCombat k = Final(ArcanaContent.Crapaud);
            FoeUnit boss = k.Boss.Unit;
            Pose(k, "hote_dos");
            Resolve(k);
            Assert.Equal(14, boss.Armor);
            Assert.Equal(3, boss.Thorns);
            Assert.Contains(k.ViewFor(0).Foes[0].Statuses, s => s.Id == "epines" && s.Amount == 3);
            // tour suivant : qui l'attaque se pique (l'Armure du héros encaisse d'abord)
            Assert.True(k.BossCommit());
            HeroUnit h = k.Hero(0);
            int hp = h.Hp;
            int i = h.Hand.FindIndex(c => c.Def.Kind == CardKind.Attaque && c.Def.Aim == Aim.Enemy);
            if (i < 0) { h.Hand.Add(new CardInst { Def = Cat.Cards[h.Class.Starter.First(id => Cat.Cards[id].Kind == CardKind.Attaque && Cat.Cards[id].Aim == Aim.Enemy)] }); i = h.Hand.Count - 1; }
            int hits = h.Hand[i].Def.Effects.Where(f => f.Op == Op.Damage).Sum(f => Math.Max(1, f.Hits));
            Assert.True(k.Play(h.Id, i, boss.Id));
            Assert.Equal(hp - 3 * hits, h.Hp);
            // puis ses cartes tombent : l'Armure et les Piquants du tour d'avant sont partis
            Resolve(k);
            Assert.Equal(0, boss.Thorns);
        }

        [Fact]
        public void L_Enclume_frappe_et_le_renforce_pour_tout_le_combat()
        {
            ArcanaCombat k = Final(ArcanaContent.Crapaud);
            FoeUnit boss = k.Boss.Unit;
            HeroUnit t = k.Hero(1);
            int hp = t.Hp, force = boss.Force, hit = k.HitValue(boss, 14);
            Pose(k, "hote_enclume", t.Id);
            Resolve(k);
            Assert.Equal(hp - hit, t.Hp);
            Assert.Equal(force + 1, boss.Force);
        }

        [Fact]
        public void Les_Doigts_du_Rat_volent_toute_l_Armure_d_un_heros()
        {
            ArcanaCombat k = Final(ArcanaContent.Rat);
            FoeUnit boss = k.Boss.Unit;
            HeroUnit t = k.Hero(0);
            Pose(k, "hote_doigts", t.Id);
            Assert.True(k.BossCommit());
            k.GainArmor(t, 12, false);
            int hp = t.Hp;
            Resolve(k);
            Assert.Equal(0, t.Armor);
            Assert.Equal(12, boss.Armor);
            Assert.Equal(hp, t.Hp);
        }

        [Fact]
        public void La_Dette_du_Rat_pose_un_Gage_et_le_heros_tombe_quand_ses_PV_y_descendent()
        {
            ArcanaCombat k = Final(ArcanaContent.Rat);
            FoeUnit boss = k.Boss.Unit;
            HeroUnit t = k.Hero(0);
            Pose(k, "hote_dette", t.Id);
            Resolve(k);
            Assert.Equal(10, t.Gage);
            Assert.True(t.Alive);
            Assert.Contains(k.ViewFor(0).Heroes[0].Statuses, s => s.Id == "gage" && s.Amount == 10 && s.Bad);
            // un coup qui le laisse à 10 PV ou moins le fait tomber
            t.Hp = 10 + k.HitValue(boss, 8);
            Pose(k, "petite_main");
            Resolve(k);
            Assert.False(t.Alive);
            Assert.Contains(k.Log, e => e.Kind == AEvent.Seized && e.Target == t.Id);
            Assert.Equal(0, t.Gage);   // la dette est payée
        }

        [Fact]
        public void Les_Serres_du_Hibou_frappent_deux_fois_plus_fort_un_heros_sans_Armure()
        {
            ArcanaCombat k = Final(ArcanaContent.Hibou);
            FoeUnit boss = k.Boss.Unit;
            HeroUnit a = k.Hero(0), b = k.Hero(1);
            a.Armor = 4; b.Armor = 0;
            int hit = k.HitValue(boss, 10), hpA = a.Hp, hpB = b.Hp;
            BossPlay armored = Pose(k, "hote_serres", a.Id), bare = Pose(k, "hote_serres", b.Id);
            Assert.Equal(hit, k.BossPlayHit(armored));
            Assert.Equal(hit * 2, k.BossPlayHit(bare));
            // le chiffre annoncé suit l'Armure que la table pose pendant son tour
            b.Armor = 1;
            Assert.Equal(hit, k.BossPlayHit(bare));
            b.Armor = 0;
            Resolve(k);
            Assert.Equal(hpA - (hit - 4), a.Hp);
            Assert.Equal(hpB - hit * 2, b.Hp);
        }

        [Fact]
        public void Les_Yeux_du_Hibou_enlevent_de_l_Armure_a_toute_la_table_avant_les_Serres()
        {
            ArcanaCombat k = Final(ArcanaContent.Hibou);
            HeroUnit a = k.Hero(0), b = k.Hero(1);
            a.Armor = 5; b.Armor = 9;
            Pose(k, "hote_yeux");
            BossPlay p = Pose(k, "hote_serres", a.Id);
            int hit = k.HitValue(k.Boss.Unit, 10), hp = a.Hp;
            // les Yeux tomberont avant les Serres : le chiffre annoncé le sait déjà
            Assert.Equal(hit * 2, k.BossPlayHit(p));
            Assert.Contains("6 Armure", k.ViewFor(a.Id).Foes[0].Intents[0].Text);
            Resolve(k);
            Assert.Equal(hp - hit * 2, a.Hp);
            Assert.Contains(k.Log, e => e.Kind == AEvent.ArmorLost && e.Target == a.Id && e.Amount == 5);
            Assert.Contains(k.Log, e => e.Kind == AEvent.ArmorLost && e.Target == b.Id && e.Amount == 6);
        }

        [Fact]
        public void Les_Roues_du_Trone_ont_leur_propre_coup_dessine()
        {
            // Loïc, 18 décembre : « quand j'ai joué les Roues du Trône, je n'ai pas vu l'animation des roues ».
            Assert.Equal("roue", Deck.Rules.Flow.FlowContent.BossStrikeOf("roues"));
            Assert.Contains("roue", Deck.Rules.Flow.FlowContent.StrikeNames);
            Assert.Equal("", Deck.Rules.Flow.FlowContent.BossStrikeOf("petite_main"));
            // l'écran retrouve la carte par la ligne « carte jouée » de Melchisédech, juste avant ses coups
            ArcanaCombat k = Final(ArcanaContent.Rat);
            int from = k.Log.Count;
            Pose(k, "roues");
            Resolve(k);
            List<ArcanaEvent> log = k.Log.Skip(from).ToList();
            int played = log.FindIndex(e => e.Kind == AEvent.CardPlayed && e.Card == "roues" && e.Actor == k.Boss.Unit.Id);
            int hit = log.FindIndex(e => e.Kind == AEvent.Damaged && e.Actor == k.Boss.Unit.Id);
            Assert.True(played >= 0 && hit > played);
            Assert.DoesNotContain(log.Skip(played + 1).Take(hit - played - 1), e => e.Kind == AEvent.CardPlayed);
        }

        [Fact]
        public void Melchisedech_ne_pose_plus_aucune_carte_face_cachee()
        {
            // Loïc, 18 décembre, en jouant Melchisédech : « ça me propose encore de cacher mes cartes, je veux pas de ça ».
            foreach (string cls in new[] { ArcanaContent.Hibou, ArcanaContent.Rat, ArcanaContent.Crapaud })
            {
                ArcanaCombat k = Final(cls);
                Assert.Equal(0, k.Boss.HiddenLeft);
                Assert.False(k.Boss.VeilAll);
                HeroUnit a = k.Hero(0);
                int i = k.Boss.Hand.FindIndex(c => c.Cost <= k.Boss.Energy);
                Assert.True(k.BossPlayCard(i, a.Id, hidden: true));   // un vieux bouton « face cachée » ne cache plus rien
                Assert.False(k.Boss.Committed.Last().Hidden);
                foreach (HeroUnit h in k.Heroes)
                    Assert.DoesNotContain(k.ViewFor(h.Id).Foes[0].Intents, x => x.Hidden);
                PlayerView bv = k.ViewFor(ArcanaCombat.BossPlayerId);
                Assert.Equal(0, bv.Boss.HiddenLeft);
            }
            foreach (BossCard c in Cat.BossCards.Values) Assert.DoesNotContain("cach", c.Text);
        }

        [Fact]
        public void La_Langue_du_Serpent_brule_chaque_heros_a_la_fin_de_son_tour_et_le_Souffle_double()
        {
            ArcanaCombat k = Final(ArcanaContent.Serpent);
            Pose(k, "hote_langue");
            Resolve(k);
            Assert.All(k.Heroes, h => Assert.Equal(3, h.Burn));
            Assert.Contains(k.ViewFor(0).Heroes[0].Statuses, s => s.Id == "brulure" && s.Amount == 3 && s.Bad);
            // tour suivant : il double, puis la Brûlure mord à la fin du tour des héros (l'Armure encaisse d'abord)
            int[] hp = k.Heroes.Select(h => h.Hp).ToArray();
            Assert.True(k.BossCommit());
            k.GainArmor(k.Hero(0), 2, false);
            Resolve(k);
            Assert.Equal(hp[0] - 1, k.Hero(0).Hp);
            Assert.Equal(hp[1] - 3, k.Hero(1).Hp);
            Assert.All(k.Heroes, h => Assert.Equal(2, h.Burn));
            Pose(k, "hote_souffle");
            hp = k.Heroes.Select(h => h.Hp).ToArray();
            Resolve(k);
            // à la fin de ce tour-ci la Brûlure valait encore 2 ; le Souffle tombe ensuite : 1 devient 2
            Assert.Equal(hp[1] - 2, k.Hero(1).Hp);
            Assert.All(k.Heroes, h => Assert.Equal(2, h.Burn));
        }

        [Fact]
        public void La_Bulle_du_Poisson_n_eclate_qu_a_la_fin_du_tour_suivant()
        {
            ArcanaCombat k = Final(ArcanaContent.Poisson);
            FoeUnit boss = k.Boss.Unit;
            HeroUnit t = k.Hero(0);
            int hp = t.Hp, v = k.HitValue(boss, 18);
            Pose(k, "hote_bulle", t.Id);
            Resolve(k);
            Assert.Equal(hp, t.Hp);                 // rien encore : un tour pour se préparer
            Assert.Equal(v, t.DarkBubble);
            Assert.Contains(k.ViewFor(0).Heroes[0].Statuses, s => s.Id == "bulles" && s.Amount == v && s.Bad);
            Assert.True(k.BossCommit());
            k.GainArmor(t, 5, false);
            Resolve(k);
            Assert.Equal(hp - (v - 5), t.Hp);       // elle éclate à la fin de son tour, l'Armure encaisse d'abord
            Assert.Equal(0, t.DarkBubble);
        }

        [Fact]
        public void La_Peau_du_Poisson_fait_glisser_les_deux_prochaines_Attaques()
        {
            // une table sans le Chien : ses morsures ne sont pas des Attaques, elles passent
            ArcanaCombat k = Final(ArcanaContent.Poisson, out ArcanaRun _, 5, new[] { ArcanaContent.Poisson, ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou });
            FoeUnit boss = k.Boss.Unit;
            Pose(k, "hote_peau");
            Resolve(k);
            Assert.Equal(2, boss.Slip);
            Assert.True(k.BossCommit());
            // un héros dont le jeu de départ a une Attaque à un seul coup
            bool Single(string id) => Cat.Cards[id].Kind == CardKind.Attaque && Cat.Cards[id].Aim == Aim.Enemy && Cat.Cards[id].Effects.Count(f => f.Op == Op.Damage) == 1 && Cat.Cards[id].Effects.First(f => f.Op == Op.Damage).Hits <= 1;
            HeroUnit h = k.Heroes.First(x => x.Class.Starter.Any(Single));
            string strike = h.Class.Starter.First(Single);
            int hp = boss.Hp;
            for (int n = 0; n < 3; n++)
            {
                h.Hand.Add(new CardInst { Def = Cat.Cards[strike] }); h.Energy = 3;
                Assert.True(k.Play(h.Id, h.Hand.Count - 1, boss.Id));
                if (n < 2) Assert.Equal(hp, boss.Hp); else Assert.True(boss.Hp < hp);
            }
            Assert.Equal(0, boss.Slip);
        }

        [Fact]
        public void Le_Flair_du_Chien_designe_une_Proie_que_chaque_coup_blesse_davantage()
        {
            ArcanaCombat k = Final(ArcanaContent.Chien);
            FoeUnit boss = k.Boss.Unit;
            HeroUnit prey = k.Hero(0), other = k.Hero(1);
            Pose(k, "hote_flair", prey.Id);
            Resolve(k);
            Assert.Equal(prey.Id, k.BossPrey);
            Assert.Contains(k.ViewFor(0).Heroes[0].Statuses, s => s.Id == "proie" && s.Amount == 3 && s.Bad);
            int hit = k.HitValue(boss, 8), hpP = prey.Hp, hpO = other.Hp;
            Pose(k, "petite_main");
            Resolve(k);
            Assert.Equal(hpP - hit - 3, prey.Hp);
            Assert.Equal(hpO - hit, other.Hp);
        }

        [Fact]
        public void La_Balle_du_Chien_rejoue_la_carte_posee_juste_avant()
        {
            ArcanaCombat k = Final(ArcanaContent.Chien);
            FoeUnit boss = k.Boss.Unit;
            HeroUnit t = k.Hero(0);
            int hit = k.HitValue(boss, 8), hp = t.Hp;
            BossPlay first = Pose(k, "petite_main");
            BossPlay ball = Pose(k, "hote_balle");
            Assert.Same(first, k.FetchedBy(ball));
            Assert.Contains("Petite Main", k.PlayText(ball));
            Resolve(k);
            Assert.Equal(hp - 2 * hit, t.Hp);
            // seule, elle ne rapporte rien
            hp = t.Hp;
            BossPlay alone = Pose(k, "hote_balle");
            Assert.Null(k.FetchedBy(alone));
            Resolve(k);
            Assert.Equal(hp, t.Hp);
        }

        [Fact]
        public void Le_robot_qui_tient_Melchisedech_sait_jouer_les_cartes_de_chaque_hote()
        {
            foreach (string cls in Classes)
                for (ulong seed = 1; seed <= 6; seed++)
                {
                    // coups d'avant le 19 décembre (FlowTests.SoftBlows) : à coups doublés le combat tourne autrement et le robot peut ne poser aucune carte d'hôte
                    ArcanaCombat k = Final(cls, out ArcanaRun _, seed, cat: Deck.FlowTests.FlowTests.SoftBlows());
                    var rng = new Rng(seed + 17);
                    var played = new HashSet<string>();
                    int guard = 0;
                    while (!k.Over && guard++ < 60)
                    {
                        if (k.Announcing)
                        {
                            ArcanaBot.PlayBoss(k, rng);
                            foreach (ArcanaEvent e in k.Log.Where(e => e.Kind == AEvent.CardPlayed && e.Card != null && e.Card.StartsWith("hote_"))) played.Add(e.Card);
                        }
                        ArcanaBot.PlayRound(k, _ => BotStyle.Coordonne, rng);
                    }
                    Assert.True(k.Over, cls + " graine " + seed + " : le combat final ne finit pas");
                    foreach (ArcanaEvent e in k.Log.Where(e => e.Kind == AEvent.CardPlayed && e.Card != null && e.Card.StartsWith("hote_"))) played.Add(e.Card);
                    Assert.All(played, id => Assert.Equal(cls, Cat.BossCards[id].HostClass));
                    if (k.Round >= 6) Assert.NotEmpty(played);
                }
        }
    }
}
