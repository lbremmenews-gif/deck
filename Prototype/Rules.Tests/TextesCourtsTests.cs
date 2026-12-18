using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Retour des bêta-testeurs transmis par Loïc le 18 décembre : « il y a trop de texte dans le jeu, surtout sur les events,
    /// il faut que ce soit plus concis ». Les événements ont été raccourcis ; ces plafonds les empêchent de regrossir.
    /// Pour tout relire d'un coup : `dotnet run --project Sim -- textes`.
    public class TextesCourtsTests
    {
        /// Le récit d'ambiance : deux lignes à l'écran, pas plus.
        public const int MaxStory = 160;
        /// La règle : trois lignes. Les Backrooms, seuls, ont droit à une quatrième (trois portes, l'eau d'amande et « Déjà-vu »).
        public const int MaxRules = 240, MaxRulesBackrooms = 300;
        /// Ce que promet un choix (l'étiquette sous l'objet à cliquer), et la phrase du résultat.
        public const int MaxChoice = 120, MaxResult = 115;

        /// Les événements tels que le jeu les affiche sur la grande carte (les trois yeux : la table de remplacement est passée).
        private static IEnumerable<VoteEvent> Shown()
        {
            ArcanaGame g = GridFlowTests.NewGame(1);
            var all = g.Cat.Events.Values.ToList();
            foreach (Deck.Rules.Flow.ChapterDef ch in FlowContent.Chapters) all.Add(FlowContent.SecretEvent(ch));
            return all;
        }

        private static IEnumerable<VoteOption> Choices(VoteEvent e) =>
            e.Options.Concat(e.Tiers).Concat(new[] { e.Extra, e.Spoiled, e.Success, e.Failure }).Where(o => o != null);

        [Fact]
        public void Le_recit_et_la_regle_de_chaque_evenement_restent_courts()
        {
            var bad = new List<string>();
            foreach (VoteEvent e in Shown())
            {
                int story = (e.Text ?? "").Length, rules = (e.Rules ?? "").Length;
                // la zone secrète porte en plus sa phrase punaisée (« ILS NOUS VAPORISENT. »)
                int maxStory = e.Id.StartsWith("secret_") ? MaxStory + 90 : MaxStory;
                int maxRules = e.Id == ArcanaGame.BackroomsId ? MaxRulesBackrooms : MaxRules;
                if (story > maxStory) bad.Add(e.Id + " : récit de " + story + " caractères (plafond " + maxStory + ")");
                if (rules > maxRules) bad.Add(e.Id + " : règle de " + rules + " caractères (plafond " + maxRules + ")");
            }
            Assert.True(bad.Count == 0, string.Join("\n", bad));
        }

        [Fact]
        public void Les_choix_et_leurs_resultats_restent_courts()
        {
            var bad = new List<string>();
            foreach (VoteEvent e in Shown())
                foreach (VoteOption o in Choices(e))
                {
                    if ((o.Text ?? "").Length > MaxChoice) bad.Add(e.Id + " / " + o.Label + " : choix de " + o.Text.Length + " caractères (plafond " + MaxChoice + ")");
                    if ((o.Result ?? "").Length > MaxResult) bad.Add(e.Id + " / " + o.Label + " : résultat de " + o.Result.Length + " caractères (plafond " + MaxResult + ")");
                }
            Assert.True(bad.Count == 0, string.Join("\n", bad));
        }

        /// Raccourcir ne doit pas faire disparaître un chiffre : chaque choix à effet garde sa phrase.
        [Fact]
        public void Un_choix_qui_a_un_effet_dit_toujours_lequel()
        {
            var bad = new List<string>();
            foreach (VoteEvent e in Shown())
            {
                // les votes « désigner » et les règles à part disent l'effet dans la règle ou dans l'unique option
                foreach (VoteOption o in e.Options.Concat(e.Tiers))
                    if (o.Effects.Count > 0 && o.Effects.Any(f => f.Op != EvOp.Nothing) && string.IsNullOrEmpty(o.Text) && string.IsNullOrEmpty(o.Result) && string.IsNullOrEmpty(e.Rules))
                        bad.Add(e.Id + " / " + o.Label + " : un effet, et pas une phrase pour le dire");
            }
            Assert.True(bad.Count == 0, string.Join("\n", bad));
        }
    }
}
