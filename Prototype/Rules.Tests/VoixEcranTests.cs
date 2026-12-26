using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les Voix du possédé vues de son écran (retour de Loïc du 13 décembre, capture « FAUX PAS — Un ange gagne de la Force. » :
    /// « ça marche pas ça »). L'écran visait des héros pour toutes les Voix ; les règles refusaient donc Murmure, Parjure et Faux pas.
    /// Chaque Voix dit maintenant ce qu'elle peut viser (OptionV.targets).
    public class VoixEcranTests
    {
        /// Une partie sur la grande carte (le possédé d'avant les trois yeux, qui a des Voix), arrêtée au premier tour du premier combat,
        /// quand le possédé peut parler.
        /// La première partie, à partir de cette graine, où la table arrive intacte à ce combat : personne en cellule (aucune Voix ne l'atteint), et aucune
        /// Marque posée d'avance par une relique.
        private static ArcanaGame InCombat(ulong seed = 5)
        {
            for (ulong s = seed; s < seed + 12; s++)
            {
                ArcanaGame g = GridFlowTests.NewGame(s, GridFlowTests.OldPossessed());
                bool ok = GridFlowTests.Play(g, s, x => x.Phase == FlowPhase.Combat && x.Combat != null && !x.Combat.Over && !x.Combat.Announcing
                    && x.ViewFor(x.Run.Possessed).combat.voices > 0);
                Assert.True(ok, "Pas de combat atteint.");
                if (g.Combat.Heroes.Any(h => h.Cell) || g.Combat.Foes.Any(f => f.Marks.Sum() > 0)) continue;
                g.Drain();
                return g;
            }
            throw new InvalidOperationException("Aucune table intacte en douze parties.");
        }

        private static OptionV Voice(ArcanaGame g, ShadowOp op) => g.ViewFor(g.Run.Possessed).combat.voiceOptions.Single(o => o.index == (int)op);

        [Fact]
        public void Chaque_Voix_ne_propose_que_ce_qu_elle_peut_viser()
        {
            ArcanaGame g = InCombat();
            CombatV c = g.ViewFor(g.Run.Possessed).combat;
            Assert.Equal(FlowContent.VoiceNames.Length, c.voiceOptions.Count);
            var angels = c.foes.Where(f => f.alive).Select(f => f.id).ToList();
            var heroes = c.heroes.Where(h => h.alive).Select(h => h.id).ToList();
            Assert.NotEmpty(angels);
            Assert.Equal(angels, Voice(g, ShadowOp.Murmure).targets);
            Assert.Equal(angels, Voice(g, ShadowOp.FauxPas).targets);
            Assert.Equal(heroes, Voice(g, ShadowOp.Grippe).targets);
            Assert.Equal(heroes, Voice(g, ShadowOp.Malefice).targets);
            // ce que l'écran dit d'une Voix est ce que les règles prennent : un ange pour un ange, un héros pour un héros
            for (int i = 0; i < FlowContent.VoiceNames.Length; i++)
                Assert.Equal(FlowContent.VoiceAims[i] == 1, c.voiceOptions[i].targets.All(id => angels.Contains(id)));
            // les autres joueurs n'ont pas de Voix
            foreach (int seat in Enumerable.Range(0, 4).Where(s => s != g.Run.Possessed)) Assert.Empty(g.ViewFor(seat).combat.voiceOptions);
        }

        [Fact]
        public void Faux_pas_donne_deux_Force_a_l_ange_vise_et_elle_se_voit()
        {
            ArcanaGame g = InCombat();
            int p = g.Run.Possessed;
            OptionV o = Voice(g, ShadowOp.FauxPas);
            Assert.True(o.allowed);
            int angel = o.targets[0];
            int hero = g.ViewFor(p).combat.heroes.First(h => h.alive).id;
            // un héros n'est pas une cible de Faux pas : refusé, et la Voix n'est pas perdue
            int voices = g.ViewFor(p).combat.voices;
            Assert.False(g.Apply(FlowIntent.Of(p, IntentKind.UseVoice, (int)ShadowOp.FauxPas, hero)));
            Assert.Equal(voices, g.ViewFor(p).combat.voices);
            int before = g.ViewFor(p).combat.foes.Single(f => f.id == angel).force;
            Assert.True(g.Apply(FlowIntent.Of(p, IntentKind.UseVoice, (int)ShadowOp.FauxPas, angel)));
            int gain = g.Cat.Balance.FauxPasForce;
            Assert.Equal(2, gain);
            Assert.Equal(voices - 1, g.ViewFor(p).combat.voices);
            // toute la table voit la Force de l'ange, avec sa pastille
            foreach (int seat in Enumerable.Range(0, 4))
            {
                FoeV f = g.ViewFor(seat).combat.foes.Single(x => x.id == angel);
                Assert.Equal(before + gain, f.force);
                StatusV st = f.statuses.Single(s => s.id == "force");
                Assert.Equal(before + gain, st.amount);
            }
            // l'annonce est anonyme
            FlowEvent e = g.Drain().Last(x => x.vfx == "voix_fauxpas");
            Assert.Equal(0, e.vis);
            Assert.Contains("+" + gain + " Force", e.text);
        }

        [Fact]
        public void Les_cinq_Voix_marchent_sur_les_cibles_que_l_ecran_propose()
        {
            foreach (ShadowOp op in new[] { ShadowOp.Murmure, ShadowOp.Grippe, ShadowOp.FauxPas, ShadowOp.Malefice, ShadowOp.Dissonance })
            {
                ArcanaGame g = InCombat();
                int p = g.Run.Possessed;
                if (op == ShadowOp.Dissonance)
                {
                    // Parjure efface une Marque : sans Marque sur aucun ange, rien à viser
                    Assert.All(g.Combat.Foes, f => Assert.Equal(0, f.Marks.Sum()));
                    Assert.Empty(Voice(g, op).targets);
                    Assert.False(Voice(g, op).allowed);
                    g.Combat.Foes.First(f => f.Alive).Marks[0] = 3;
                }
                OptionV o = Voice(g, op);
                Assert.True(o.allowed, op + " devrait être permise");
                Assert.True(g.Apply(FlowIntent.Of(p, IntentKind.UseVoice, (int)op, o.targets.Last())), op + " refusée sur une cible proposée");
            }
        }
    }
}
