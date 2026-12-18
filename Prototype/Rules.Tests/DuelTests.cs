using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// La Révélation en duel (demande de Loïc du 12 décembre : « il faut que le héros qui se révèle et qui va affronter les autres
    /// joueurs, le fasse avec son deck, pas celui de Melchisédech »). Le moteur seul ; le déroulé de la partie est dans GridFlowTests.
    public class DuelTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();
        private static readonly string[] Four = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        private static ArcanaRun Run(int possessed = 1, ulong seed = 5, string[] party = null)
        {
            var run = new ArcanaRun(Cat, new Rng(seed));
            foreach (string c in party ?? Four) run.AddPlayer(c);
            run.SetPossessed(possessed);
            return run;
        }

        /// Met une carte précise dans la main d'un héros et renvoie sa position.
        private static int Give(HeroUnit h, string id)
        {
            h.Hand.Add(new CardInst { Def = Cat.Cards[id] });
            return h.Hand.Count - 1;
        }

        /// Les deux combats disent la même chose : le corps a les PV et l'Armure du révélé, chaque ombre ceux de son héros.
        private static void Mirrors(ArcanaDuel d)
        {
            Assert.Equal(Math.Max(0, d.Rogue.Hp), d.Body.Hp);
            Assert.Equal(d.Rogue.Armor, d.Body.Armor);
            for (int i = 0; i < d.Shades.Count; i++)
            {
                Assert.Equal(Math.Max(0, d.Table.Hero(i).Hp), d.Shades[i].Hp);
                Assert.Equal(d.Table.Hero(i).Armor, d.Shades[i].Armor);
            }
        }

        [Fact]
        public void Le_revele_quitte_la_table_et_garde_son_deck()
        {
            ArcanaRun run = Run(1);
            run.Party[1].Deck.Add(new CardInst { Def = Cat.Cards.Values.First(c => c.ClassId == ArcanaContent.Rat && c.Rarity == Rarity.Rare) });
            int cards = run.Party[1].Deck.Count;
            ArcanaDuel d = run.StartDuel(400);
            Assert.Equal(3, d.Table.Heroes.Count);
            Assert.DoesNotContain(d.Table.Heroes, h => h.Class.Id == ArcanaContent.Rat);
            Assert.Single(d.Solo.Heroes);
            Assert.Equal(ArcanaContent.Rat, d.Rogue.Class.Id);
            Assert.Equal(cards, d.Rogue.Deck.Count);
            Assert.Null(d.Table.Boss);
            Assert.Null(d.Solo.Boss);
            Assert.Equal(ArcanaCombat.BossPlayerId, run.FinalSeats[1]);
            Assert.Equal(0, run.FinalSeats[0]);
            Assert.Equal(1, run.FinalSeats[2]);
            Assert.Equal(2, run.FinalSeats[3]);
            // un seul ennemi pour la table : lui ; trois pour lui : eux
            Assert.Single(d.Table.Foes);
            Assert.Equal(3, d.Solo.Foes.Count);
            Assert.False(d.Rogue.Possessed);
            Assert.Equal(0, d.Rogue.Voices);
            Mirrors(d);
        }

        [Fact]
        public void Sa_reserve_de_PV_est_celle_qu_on_lui_donne_pas_celle_d_un_heros()
        {
            ArcanaDuel d = Run(1).StartDuel(400);
            Assert.Equal(400, d.Rogue.MaxHp);
            Assert.Equal(400, d.Rogue.Hp);
            Assert.Equal(400, d.Body.MaxHp);
            Assert.True(d.Rogue.MaxHp > Cat.Classes[ArcanaContent.Rat].MaxHp);
        }

        [Fact]
        public void La_table_joue_d_abord_puis_le_revele_chacun_son_tour()
        {
            ArcanaDuel d = Run(1).StartDuel(400);
            Assert.False(d.Table.Announcing);
            Assert.True(d.Solo.Announcing);
            Assert.Equal(Cat.Balance.HandSize, d.Table.Hero(0).Hand.Count);
            Assert.Empty(d.Rogue.Hand);
            // il ne peut rien faire tant que la table n'a pas fini
            Assert.False(d.Solo.EndTurn(0));
            foreach (HeroUnit h in d.Table.Heroes) Assert.True(d.Table.EndTurn(h.Id));
            Assert.True(d.Table.Announcing);
            Assert.False(d.Solo.Announcing);
            Assert.True(d.Rogue.Hand.Count >= Cat.Balance.HandSize);   // le Rat y ajoute ses Babioles
            Assert.False(d.Table.Play(0, 0, d.Body.Id));
            Assert.True(d.Solo.EndTurn(0));
            Assert.False(d.Table.Announcing);
            Assert.True(d.Solo.Announcing);
            Assert.Equal(2, d.Table.Round);
            Assert.Equal(Cat.Balance.HandSize, d.Table.Hero(0).Hand.Count);
        }

        [Fact]
        public void Un_coup_de_la_table_arrive_sur_le_revele()
        {
            ArcanaDuel d = Run(1).StartDuel(400);
            HeroUnit toad = d.Table.Hero(0);
            int hp = d.Rogue.Hp;
            int i = toad.Hand.FindIndex(c => c.Def.Aim == Aim.Enemy && c.Def.Kind == CardKind.Attaque);
            if (i < 0) i = Give(toad, Cat.Classes[ArcanaContent.Crapaud].Starter.First(id => Cat.Cards[id].Kind == CardKind.Attaque));
            Assert.True(d.Table.Play(0, i, d.Body.Id));
            Assert.True(d.Rogue.Hp < hp);
            Mirrors(d);
            // de son côté, c'est l'ombre du Crapaud qui l'a frappé
            Assert.Contains(d.Solo.Log, e => e.Kind == AEvent.Damaged && e.Actor == d.Shades[0].Id && e.Target == d.Rogue.Id && e.Amount == hp - d.Rogue.Hp);
        }

        /// Le même coup du révélé sur le Crapaud, avec ou sans Armure gardée : ce que le Crapaud perd.
        private static int StruckWith(int armor)
        {
            ArcanaDuel d = Run(1).StartDuel(400);
            HeroUnit toad = d.Table.Hero(0);
            if (armor > 0) d.Table.GainArmor(toad, armor, false);
            foreach (HeroUnit h in d.Table.Heroes) d.Table.EndTurn(h.Id);
            Mirrors(d);
            Assert.Equal(armor, d.Shades[0].Armor);
            int hp = toad.Hp;
            string strike = Cat.Classes[ArcanaContent.Rat].Starter.First(id => Cat.Cards[id].Kind == CardKind.Attaque && Cat.Cards[id].Aim == Aim.Enemy);
            Assert.True(d.Solo.Play(0, Give(d.Rogue, strike), d.Shades[0].Id));
            Mirrors(d);
            // à la table, c'est le corps du révélé qui a frappé le Crapaud
            Assert.Contains(d.Table.Log, e => e.Kind == AEvent.Damaged && e.Actor == d.Body.Id && e.Target == toad.Id);
            if (armor > 0) Assert.True(toad.Armor < armor);
            return hp - toad.Hp;
        }

        [Fact]
        public void Un_coup_du_revele_passe_par_l_Armure_du_vrai_heros()
        {
            int bare = StruckWith(0);
            Assert.True(bare > 3);
            Assert.Equal(bare - 3, StruckWith(3));
            Assert.Equal(0, StruckWith(40));
        }

        [Fact]
        public void L_Armure_du_revele_tient_pendant_le_tour_de_la_table()
        {
            ArcanaDuel d = Run(1).StartDuel(400);
            foreach (HeroUnit h in d.Table.Heroes) d.Table.EndTurn(h.Id);
            d.Solo.GainArmor(d.Rogue, 50, false);
            Assert.True(d.Solo.EndTurn(0));
            Assert.Equal(50, d.Rogue.Armor);
            Assert.Equal(50, d.Body.Armor);
            int hp = d.Rogue.Hp;
            HeroUnit toad = d.Table.Hero(0);
            int i = toad.Hand.FindIndex(c => c.Def.Aim == Aim.Enemy && c.Def.Kind == CardKind.Attaque);
            if (i < 0) i = Give(toad, Cat.Classes[ArcanaContent.Crapaud].Starter.First(id => Cat.Cards[id].Kind == CardKind.Attaque));
            Assert.True(d.Table.Play(0, i, d.Body.Id));
            Assert.Equal(hp, d.Rogue.Hp);
            Assert.True(d.Rogue.Armor < 50);
            // elle tombe au début de son tour à lui
            foreach (HeroUnit h in d.Table.Heroes.Where(x => !x.Ended)) d.Table.EndTurn(h.Id);
            Assert.Equal(0, d.Rogue.Armor);
            Mirrors(d);
        }

        [Fact]
        public void Le_dernier_heros_tombe_et_le_revele_gagne()
        {
            ArcanaDuel d = Run(1).StartDuel(400);
            foreach (HeroUnit h in d.Table.Heroes) { h.Hp = 1; }
            d.Sync();
            foreach (HeroUnit h in d.Table.Heroes) d.Table.EndTurn(h.Id);
            d.Rogue.Force = 50;
            string strike = Cat.Classes[ArcanaContent.Rat].Starter.First(id => Cat.Cards[id].Kind == CardKind.Attaque && Cat.Cards[id].Aim == Aim.Enemy);
            for (int s = 0; s < d.Shades.Count; s++)
            {
                d.Rogue.Energy = 3;
                Assert.True(d.Solo.Play(0, Give(d.Rogue, strike), d.Shades[s].Id));
            }
            Assert.True(d.Over);
            Assert.True(d.Table.Over && !d.Table.Won);
            Assert.True(d.Solo.Over && d.Solo.Won);
            Assert.Equal(3, d.Table.Log.Count(e => e.Kind == AEvent.Downed));
            Assert.Equal(3, d.Solo.Log.Count(e => e.Kind == AEvent.FoeDied));
        }

        [Fact]
        public void Le_revele_tombe_et_la_table_gagne()
        {
            ArcanaDuel d = Run(1).StartDuel(400);
            d.Rogue.Hp = 1;
            d.Sync();
            HeroUnit toad = d.Table.Hero(0);
            int i = toad.Hand.FindIndex(c => c.Def.Aim == Aim.Enemy && c.Def.Kind == CardKind.Attaque);
            if (i < 0) i = Give(toad, Cat.Classes[ArcanaContent.Crapaud].Starter.First(id => Cat.Cards[id].Kind == CardKind.Attaque));
            Assert.True(d.Table.Play(0, i, d.Body.Id));
            Assert.True(d.Table.Over && d.Table.Won);
            Assert.True(d.Solo.Over && !d.Solo.Won);
            Assert.Single(d.Table.Log.Where(e => e.Kind == AEvent.FoeDied));
        }

        [Fact]
        public void La_Brulure_posee_sur_son_corps_lui_coute_des_PV_a_la_fin_du_tour_de_la_table()
        {
            ArcanaDuel d = Run(1).StartDuel(400);
            HeroUnit snake = d.Table.Hero(2);
            d.Table.AddMark(snake, d.Body, Suit.Baton, 6);
            int hp = d.Rogue.Hp;
            foreach (HeroUnit h in d.Table.Heroes) d.Table.EndTurn(h.Id);
            Assert.Equal(hp - 6, d.Rogue.Hp);
            Assert.Equal(5, d.Body.Marks[(int)Suit.Baton]);
            Mirrors(d);
        }

        [Fact]
        public void Le_Hibou_voit_la_prochaine_main_du_revele_les_autres_un_point_d_interrogation()
        {
            ArcanaDuel d = Run(1).StartDuel(400);
            HeroUnit owl = d.Table.Heroes.First(h => h.Class.Id == ArcanaContent.Hibou);
            HeroUnit toad = d.Table.Heroes.First(h => h.Class.Id == ArcanaContent.Crapaud);
            FoeView seen = d.Table.ViewFor(owl.Id).Foes[0], blind = d.Table.ViewFor(toad.Id).Foes[0];
            Assert.Equal(ArcanaContent.Rat, seen.HeroClass);
            Assert.Equal("?", blind.Intents.Single().Text);
            Assert.True(blind.Intents.Single().Hidden);
            if (!owl.Has(PassiveKind.RevealIntents)) return;   // l'Œil de Nuit n'est plus d'office chez le Hibou : rien de plus à vérifier
            List<string> next = d.NextHandNames();
            Assert.Equal(Cat.Balance.HandSize, next.Count);
            Assert.False(seen.Intents.Single().Hidden);
            foreach (string name in next) Assert.Contains(name, seen.Intents.Single().Text);
            // et c'est bien la main qu'il pioche
            foreach (HeroUnit h in d.Table.Heroes) d.Table.EndTurn(h.Id);
            List<string> hand = d.Rogue.Hand.Select(c => c.Label).ToList();
            foreach (string name in next) Assert.True(hand.Remove(name), name + " n'est pas dans sa main");
        }

        [Fact]
        public void Une_ombre_dit_de_quel_heros_il_s_agit()
        {
            ArcanaDuel d = Run(1).StartDuel(400);
            PlayerView v = d.Solo.ViewFor(0);
            Assert.Equal(new[] { ArcanaContent.Crapaud, ArcanaContent.Hibou, ArcanaContent.Serpent }, v.Foes.Select(f => f.HeroClass).ToArray());
            Assert.Equal(new[] { 0, 1, 2 }, v.Foes.Select(f => f.HeroId).ToArray());
            Assert.All(v.Foes, f => Assert.Equal(ArcanaDuel.ShadeFoe, f.FoeId));
            Assert.All(v.Foes, f => Assert.Equal("?", f.Intents.Single().Text));
            Assert.NotNull(v.Heroes.Single().Hand);
        }

        /// Des decks de milieu de partie : quelques cartes de classe tirées au hasard en plus du jeu de départ.
        private static ArcanaRun Seasoned(string[] party, int possessed, ulong seed, int extra)
        {
            ArcanaRun run = Run(possessed, seed, party);
            var rng = new Rng(seed * 31 + 7);
            for (int p = 0; p < run.Party.Count; p++)
            {
                List<ArcanaCard> pool = Cat.Cards.Values.Where(c => c.ClassId == run.Party[p].ClassId && (c.Rarity == Rarity.Commune || c.Rarity == Rarity.PeuCommune || c.Rarity == Rarity.Rare || c.Rarity == Rarity.Legendaire) && c.Kind != CardKind.Malediction).ToList();
                for (int i = 0; i < extra && pool.Count > 0; i++) run.Party[p].Deck.Add(new CardInst { Def = pool[rng.Next(pool.Count)], Up = rng.Next(4) == 0 });
            }
            return run;
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void Un_duel_joue_par_les_robots_finit_toujours_et_les_deux_combats_restent_d_accord(int possessed)
        {
            string[][] parties =
            {
                Four,
                new[] { ArcanaContent.Poisson, ArcanaContent.Chien, ArcanaContent.Rat, ArcanaContent.Hibou },
                new[] { ArcanaContent.Serpent, ArcanaContent.Chien, ArcanaContent.Poisson, ArcanaContent.Crapaud }
            };
            for (ulong seed = 1; seed <= 40; seed++)
            {
                ArcanaRun run = Seasoned(parties[seed % 3], possessed, seed, 4 + (int)(seed % 12));
                ArcanaDuel d = run.StartDuel(150 + (int)(seed % 3) * 150);
                var rng = new Rng(seed + 99);
                int guard = 0;
                while (!d.Over && guard++ < 400)
                {
                    ArcanaCombat k = d.RogueTurn ? d.Solo : d.Table;
                    Assert.False(k.Announcing);
                    Assert.True(d.Other(k).Announcing);
                    ArcanaBot.PlayRound(k, _ => BotStyle.Coordonne, rng);
                    Mirrors(d);
                }
                Assert.True(d.Over, "graine " + seed + " : le duel ne finit pas (tour " + d.Table.Round + ")");
                Assert.True(d.Table.Over && d.Solo.Over);
                Assert.NotEqual(d.Table.Won, d.Solo.Won);
                if (d.Table.Won) Assert.False(d.Rogue.Alive); else Assert.DoesNotContain(d.Table.Heroes, h => h.Alive);
                // personne ne tombe deux fois, aucune ombre ne meurt deux fois
                // (un héros relevé par une carte peut retomber : son ombre revient avec lui)
                int raised = d.Table.Log.Count(e => e.Kind == AEvent.Revived);
                Assert.True(d.Table.Log.Count(e => e.Kind == AEvent.Downed) <= 3 + raised, "graine " + seed);
                Assert.True(d.Solo.Log.Count(e => e.Kind == AEvent.FoeDied) <= 3 + raised, "graine " + seed);
                Assert.True(d.Table.Log.Count(e => e.Kind == AEvent.FoeDied) <= 1);
                run.AfterDuel(d);
                for (int i = 0; i < 4; i++) Assert.True(run.Party[i].Hp >= 1);
            }
        }

        /// Loïc, 18 décembre, en jouant la bêta 7 : « on n'arrive pas à jouer certains items contre les joueurs révélés ».
        /// Chaque fiole part, chez la table (sur le corps du révélé) comme chez le révélé (sur l'ombre d'un héros).
        [Fact]
        public void Chaque_fiole_se_joue_dans_le_duel_des_deux_cotes()
        {
            var bad = new List<string>();
            foreach (Fiole f in Cat.Fioles.Values)
            {
                ArcanaRun run = Run(1);
                run.Party[0].Fioles.Add(f.Id);
                run.Party[1].Fioles.Add(f.Id);
                ArcanaDuel d = run.StartDuel(400);
                HeroUnit h = d.Table.Hero(0);
                if (h.Fioles.Count != 1) { bad.Add(f.Id + " : absente chez la table"); continue; }
                int target = f.Aim == Aim.Enemy ? d.Body.Id : f.Aim == Aim.Ally ? h.Id : -1;
                int hp = d.Body.Hp;
                if (!d.Table.UseFiole(h.Id, 0, target)) bad.Add(f.Id + " : refusée à la table");
                if (f.Id == "vinaigre" && d.Rogue.Hp >= 400) bad.Add(f.Id + " : le révélé n'a rien perdu (" + d.Rogue.Hp + ", corps " + hp + " -> " + d.Body.Hp + ")");
                Mirrors(d);
                foreach (HeroUnit q in d.Table.Heroes) if (!q.Ended) d.Table.EndTurn(q.Id);
                if (!d.RogueTurn) { bad.Add(f.Id + " : pas le tour du révélé"); continue; }
                if (d.Rogue.Fioles.Count != 1) { bad.Add(f.Id + " : absente chez le révélé"); continue; }
                int t2 = f.Aim == Aim.Enemy ? d.Shades[0].Id : f.Aim == Aim.Ally ? d.Rogue.Id : -1;
                int before = d.Table.Hero(0).Hp + d.Table.Hero(0).Armor;
                if (!d.Solo.UseFiole(d.Rogue.Id, 0, t2)) bad.Add(f.Id + " : refusée au révélé");
                if (f.Id == "vinaigre" && d.Table.Hero(0).Hp + d.Table.Hero(0).Armor >= before) bad.Add(f.Id + " : le héros visé n'a rien perdu");
                Mirrors(d);
            }
            Assert.True(bad.Count == 0, string.Join(" ; ", bad));
        }
    }
}
