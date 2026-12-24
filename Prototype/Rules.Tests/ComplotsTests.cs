using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Le Jugement (une fois par étage) et les événements complotistes (demande de Loïc du 11 décembre 2026).
    public class ComplotsTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();
        private static readonly string[] Four = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };
        private static readonly string[] Ids = { "jugement", "mur_glace", "agartha", "pole", "ile", "reptiliens", "terre_plate", "illuminati", "trainees",
            "lune", "pigeons", "agents", "pyramides", "nibiru", "chapeau_alu", "dome", "triangle", "templiers" };

        private static ArcanaRun Run(int possessed = 1, ulong seed = 5)
        {
            var run = new ArcanaRun(Cat, new Rng(seed));
            foreach (string c in Four) run.AddPlayer(c);
            if (possessed >= 0) run.SetPossessed(possessed);
            foreach (HeroLoadout l in run.Party) l.Hp = 30;
            return run;
        }

        private static EventOutcome Play(ArcanaRun run, string id, int[] ballots, bool spoil = false)
        {
            VoteEvent ev = Cat.Events[id];
            VoteSession v = run.OpenVote(ev);
            if (spoil) v.SetSpoil(run.Possessed, true);
            for (int i = 0; i < ballots.Length; i++) Assert.True(v.Cast(i, ballots[i]));
            return run.ResolveEvent(ev, v);
        }

        private static int Ups(HeroLoadout l) => l.Deck.Count(c => c.Up);

        [Fact]
        public void Les_dix_huit_evenements_existent_avec_une_regle_en_clair()
        {
            foreach (string id in Ids)
            {
                Assert.True(Cat.Events.ContainsKey(id), id);
                VoteEvent ev = Cat.Events[id];
                Assert.False(string.IsNullOrEmpty(ev.Rules), id + " n'a pas de règle en clair");
                Assert.NotEmpty(ev.Options);
                // les règles d'écriture du lore : jamais ces mots-là en jeu
                foreach (string w in new[] { "humain", "homme", "femme", " gens" })
                    Assert.DoesNotContain(w, (ev.Text + " " + ev.Rules).ToLowerInvariant());
            }
        }

        [Fact]
        public void Tous_les_evenements_se_resolvent_avec_tous_les_bulletins_possibles()
        {
            foreach (string id in Ids)
            {
                VoteEvent ev = Cat.Events[id];
                int n = ev.Mode == VoteMode.Designate ? 4 : ev.Options.Count;
                for (int a = 0; a < n; a++)
                    foreach (bool spoil in new[] { false, true })
                    {
                        ArcanaRun run = Run();
                        run.Dime = 5;
                        EventOutcome o = Play(run, id, new[] { a, (a + 1) % n, a, a }, spoil);
                        Assert.NotEmpty(o.Lines);
                        Assert.All(run.Party, l => Assert.True(l.Hp >= 1 && l.Hp <= run.MaxHpOf(run.Party.IndexOf(l))));
                    }
            }
        }

        [Fact]
        public void Le_Jugement_delivre_le_possede_donne_des_reliques_et_tire_un_nouvel_hote()
        {
            ArcanaRun run = Run(possessed: 2);
            run.Party[2].Deck.Add(new CardInst { Def = Cat.Cards["stigmate"] });
            EventOutcome o = Play(run, "jugement", new[] { 2, 2, 0, 2 });
            Assert.True(o.Judged);
            Assert.Equal(2, o.Designated);
            Assert.Equal(1, run.Exorcisms);
            Assert.Equal(Cat.Classes[run.Party[2].ClassId].Starter.Count, run.Party[2].Deck.Count);
            Assert.Equal(3, o.JudgeRelics.Count);
            Assert.False(o.JudgeRelics.ContainsKey(2));
            foreach (KeyValuePair<int, string> kv in o.JudgeRelics) Assert.Contains(kv.Value, run.Party[kv.Key].Relics);
            Assert.InRange(o.NewPossessed, 0, 3);
            Assert.Equal(o.NewPossessed, run.Possessed);
            // la table ne lit jamais qui est le nouvel hôte
            Assert.Contains(o.Lines, s => s.Contains("Personne ne sait qui"));
        }

        [Fact]
        public void Le_Jugement_d_un_innocent_le_maudit_et_nourrit_la_Dime()
        {
            ArcanaRun run = Run(possessed: 2);
            int dime = run.Dime;
            EventOutcome o = Play(run, "jugement", new[] { 0, 0, 0, 3 });
            Assert.False(o.Judged);
            Assert.Equal(2, run.Possessed);
            Assert.Contains(run.Party[0].Deck, c => c.Def.Id == "opprobre");
            Assert.Equal(dime + Cat.Balance.JudgeWrongDime, run.Dime);
        }

        [Fact]
        public void Le_Jugement_revient_une_fois_par_etage_sauf_a_l_etage_du_tribunal()
        {
            int total = 0, games = 0;
            // 16 parties et un seuil à 0,7 par partie (avant : 10 parties, au moins 1 par partie, tombé à 0,9 quand le Chef d'étage a décalé
            // les tirages au hasard) : une partie perdue tôt n'en voit qu'un.
            // 24 décembre : étage 2 plus petit, une case libre sur deux est un mystère ; 24 parties et 0,5 par partie.
            for (ulong seed = 1; seed <= 24; seed++)
            {
                // le Jugement vit sans le tribunal de fin d'étage (qui le remplace depuis le 14 décembre)
                FlowOptions o = FlowOptions.GrandMap(); o.Map.TribunalEveryFloor = false;
                ArcanaGame g = GridFlowTests.NewGame(seed, o, softBlows: true);
                g.Run.BackroomsDue = false;
                var floors = new List<int>(); bool was = false;
                GridFlowTests.Play(g, seed, null, x =>
                {
                    bool now = x.Phase == FlowPhase.Event && x.ViewFor(0).evt.id == ArcanaGame.JudgementId;
                    if (now && !was) floors.Add(x.Grid.Floor);
                    was = now;
                });
                Assert.Equal(floors.Count, floors.Distinct().Count());
                Assert.DoesNotContain(g.Grid.K.TribunalFloor, floors);
                total += floors.Count; games++;
            }
            Assert.True(total * 10 >= games * 5, "Le Jugement n'est sorti que " + total + " fois en " + games + " parties.");
        }

        [Fact]
        public void Le_thermometre_lit_le_sang_froid_du_possede_sauf_s_il_paie()
        {
            ArcanaRun run = Run(possessed: 1);
            EventOutcome o = Play(run, "reptiliens", new[] { 1, 0, 1, 1 });
            Assert.True(o.ColdRead);
            Assert.Equal(0, Ups(run.Party[1]));
            Assert.Equal(1, Ups(run.Party[0]));

            ArcanaRun paid = Run(possessed: 1);
            paid.Dime = 3;
            EventOutcome o2 = Play(paid, "reptiliens", new[] { 1, 1, 1, 1 }, spoil: true);
            Assert.False(o2.ColdRead);
            Assert.Equal(3 - Cat.Balance.SpoilCost, paid.Dime);
            Assert.Equal(1, o2.SpoiledBy);

            // un honnête a le sang froid une fois sur quatre environ
            int cold = 0;
            for (ulong s = 1; s <= 400; s++) if (Play(Run(1, s), "reptiliens", new[] { 0, 0, 0, 0 }).ColdRead) cold++;
            Assert.InRange(cold, 60, 140);
        }

        [Fact]
        public void La_Terre_Plate_paie_la_majorite_exclut_la_minorite_et_le_schisme_ne_paie_rien()
        {
            ArcanaRun all = Run();
            EventOutcome o = Play(all, "terre_plate", new[] { 0, 0, 0, 0 });
            Assert.False(o.Spoiled);
            Assert.All(all.Party, l => Assert.Equal(1, Ups(l)));

            ArcanaRun three = Run();
            EventOutcome o2 = Play(three, "terre_plate", new[] { 1, 0, 1, 1 });
            Assert.True(o2.Spoiled);
            Assert.Equal(1, o2.SpoiledBy);
            Assert.Equal(30 - Cat.Balance.FlatExiled, three.Party[1].Hp);
            Assert.Equal(40, three.Party[0].Hp);
            Assert.DoesNotContain(o2.Lines, s => s.Contains(three.Party[1].Name));

            ArcanaRun split = Run();
            Play(split, "terre_plate", new[] { 0, 0, 1, 1 });
            Assert.All(split.Party, l => { Assert.Equal(30, l.Hp); Assert.Equal(0, Ups(l)); });
        }

        [Fact]
        public void Les_Pyramides_tiennent_avec_trois_porteurs()
        {
            ArcanaRun ok = Run();
            EventOutcome o = Play(ok, "pyramides", new[] { 0, 1, 0, 0 });
            Assert.False(o.Spoiled);
            Assert.Equal(2, o.CardTier);
            Assert.Equal(25, ok.Party[0].Hp);
            Assert.Equal(30, ok.Party[1].Hp);

            ArcanaRun ko = Run();
            EventOutcome o2 = Play(ko, "pyramides", new[] { 0, 1, 1, 0 });
            Assert.True(o2.Spoiled);
            Assert.Equal(-1, o2.CardTier);
            Assert.Equal(1, o2.SpoiledBy);
        }

        [Fact]
        public void Agartha_et_le_Triangle_le_possede_sait_quelle_reponse_est_la_bonne()
        {
            foreach (string id in new[] { "agartha", "triangle" })
                for (ulong s = 1; s <= 20; s++)
                {
                    ArcanaRun run = Run(1, s);
                    VoteEvent ev = Cat.Events[id];
                    VoteSession v = run.OpenVote(ev);
                    int good = run.VialGood;
                    Assert.InRange(good, 0, ev.Options.Count - 1);
                    for (int i = 0; i < 4; i++) v.Cast(i, good);
                    EventOutcome o = run.ResolveEvent(ev, v);
                    Assert.False(o.Spoiled);
                    Assert.True(run.Party.All(l => l.Hp >= 30));
                }
        }

        [Fact]
        public void L_Ile_Privee_reporte_puis_broie_le_carnet_selon_les_enveloppes()
        {
            ArcanaRun clean = Run();
            EventOutcome o = Play(clean, "ile", new[] { 0, 0, 0, 0 });
            Assert.Equal(1, o.PublicClues);
            ArcanaRun two = Run();
            int dime = two.Dime;
            EventOutcome o2 = Play(two, "ile", new[] { 1, 1, 0, 0 });
            Assert.Equal(2, o2.Kept);
            Assert.Equal(dime + 1, two.Dime);
            Assert.Equal(two.Party[2].Gold + 30, two.Party[0].Gold);
        }

        [Fact]
        public void Le_Chapeau_d_Alu_et_les_Agents_agissent_sur_celui_qui_choisit()
        {
            ArcanaRun run = Run();
            Play(run, "chapeau_alu", new[] { 0, 1, 1, 1 });
            Assert.Equal(2, run.Party[0].AnointFights);
            Assert.Equal(0, run.Party[1].AnointFights);

            ArcanaRun ag = Run();
            int before = ag.Party[2].Deck.Count;
            Play(ag, "agents", new[] { 1, 1, 0, 1 });
            Assert.Equal(before - 2, ag.Party[2].Deck.Count);
        }
    }
}
