using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// La fausse piste (demande de Loïc du 21 décembre) : une fois par étage, le possédé choisit un joueur, et à la fin du combat la Taupe lui remet
    /// une piste qui ment, à la place de la vraie (ArcanaGame.Plant, PlantedLie, HandPiste).
    [Collection("Robots de la carte")]
    public class FaussePisteTests
    {
        /// Loïc, 22 décembre : « je t'avais dit d'enlever le truc de montrer des fiches ». L'ancienne intention (34) est refusée partout, aux loyaux
        /// comme au possédé, et un carnet ne reçoit que ce que la Taupe y met.
        [Fact]
        public void Personne_ne_peut_montrer_une_fiche_a_un_autre()
        {
            // plusieurs parties : selon les cartes, une table de robots tombe parfois avant son premier tribunal
            var phases = new HashSet<FlowPhase>();
            for (ulong seed = 5; seed < 25 && !phases.Contains(FlowPhase.Tribunal); seed++)
            GridFlowTests.Play(GridFlowTests.NewGame(seed, softBlows: true), seed, x => phases.Count >= 6 && phases.Contains(FlowPhase.Tribunal), x =>
            {
                for (int p = 0; p < 4; p++)
                {
                    if (x.ViewFor(p).fiches.Count == 0) continue;
                    int to = (p + 1) % 4, before = x.ViewFor(to).fiches.Count;
                    foreach (int trapped in new[] { -1, 1 })
                        Assert.False(x.Apply(FlowIntent.Of(p, (IntentKind)34, 0, to, trapped)), "fiche montrée pendant " + x.Phase);
                    Assert.Equal(before, x.ViewFor(to).fiches.Count);
                    phases.Add(x.Phase);
                }
            });
            Assert.Contains(FlowPhase.Tribunal, phases);
            Assert.Null(FlowGlossary.Get("fiche_montree"));
        }

        [Fact]
        public void Une_fois_par_etage_la_Taupe_remet_la_fausse_piste_a_la_place_de_la_vraie()
        {
            int lies = 0, truths = 0;
            var gaps = new HashSet<int>();
            for (ulong seed = 1; seed <= 8; seed++)
            {
                ArcanaGame g = GridFlowTests.NewGame(seed, softBlows: true);
                var rng = new Rng(seed * 57);
                var used = new HashSet<(int host, int floor)>();
                int lastHolder = -1;
                for (int step = 0; step < 30000 && g.Phase != FlowPhase.Over; step++)
                {
                    int poss = g.Run.Possessed, host = g.Run.Possessions, floor = g.Grid.Floor;
                    int want = poss >= 0 ? g.ViewFor(poss).plantTarget : -1;
                    int reports = g.ViewFor(0).reports.Count == 0 ? 0 : g.ViewFor(0).reports.Max(r => r.number);
                    bool any = false;
                    List<FlowEvent> said = null;
                    for (int p = 0; p < 4 && said == null; p++)
                    {
                        FlowIntent it = FlowBot.Act(g.ViewFor(p), rng);
                        if (it == null) continue;
                        if (g.Apply(it)) any = true;
                        if ((IntentKind)it.kind == IntentKind.Plant) { want = it.a; Assert.DoesNotContain(g.Drain(), e => e.vis == 0 && e.kind == "piste"); continue; }
                        said = g.Drain();
                        if (!said.Any(e => e.kind == "piste" && e.key == "piste")) said = null;
                    }
                    if (!any) g.AutoBoss();
                    if (said == null) continue;

                    FlowEvent pub = Assert.Single(said, e => e.kind == "piste" && e.key == "piste");
                    var last = g.LastPiste();
                    Assert.NotNull(last);
                    Assert.Equal(0, pub.vis);
                    Assert.Contains("la Taupe a trouvé quelque chose", pub.text);          // la table lit la même phrase, vraie ou fausse
                    if (lastHolder >= 0) gaps.Add((last.Value.holder - lastHolder + 4) % 4);
                    lastHolder = last.Value.holder;
                    FlowEvent told = said.FirstOrDefault(e => e.key == "piste_echangee");
                    if (told == null) { truths++; Assert.DoesNotContain(poss, last.Value.cleared); continue; }
                    lies++;
                    Assert.True(told.vis == 1 && told.forPlayer == poss);                  // lui seul sait qu'elle est fausse
                    Assert.True(used.Add((host, floor)), "deux fausses pistes au même étage");
                    Assert.Equal(want, last.Value.holder);
                    Assert.Contains(poss, last.Value.cleared);
                    Assert.True(last.Value.cleared.Count <= 2);
                    if (g.Run.Possessions == host && g.Grid.Floor == floor)
                    {
                        Assert.Equal(0, g.ViewFor(poss).plantsLeft);
                        Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Plant, (poss + 1) % 4)));
                    }
                }
            }
            Assert.True(lies >= 6 && truths > lies, lies + " fausses pistes, " + truths + " vraies");
            Assert.True(gaps.Count >= 3, "la Taupe suit un ordre fixe : une fausse piste se verrait");
        }
    }
}
