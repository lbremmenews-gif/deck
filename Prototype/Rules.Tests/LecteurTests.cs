using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.FlowTests
{
    /// Le Lecteur dit la phrase qui va avec ce qui vient de se passer. Jusqu'au 26 décembre, un héros qui frappait fort s'entendait dire
    /// « Le Rat a pris le coup », et une quarantaine de phrases écrites et traduites n'avaient aucune occasion de sortir.
    public class LecteurTests
    {
        private static readonly string[] Classes = { ArcanaContent.Rat, ArcanaContent.Crapaud, ArcanaContent.Hibou, ArcanaContent.Serpent };
        private const BindingFlags Own = BindingFlags.Instance | BindingFlags.NonPublic;

        private static ArcanaGame InFight(ulong seed = 1)
        {
            var g = new ArcanaGame(ArcanaContent.Build(), seed, FlowOptions.Short()) { ForcedPossessed = 2 };
            for (int i = 0; i < 4; i++) g.AddPlayer(Classes[i], "J" + (i + 1));
            g.Start(); g.AutoBags();
            var rng = new Rng(seed * 7919 + 1);
            for (int step = 0; g.Phase != FlowPhase.Combat && step < 4000; step++)
            {
                int seat = step % 4;
                if (!g.BotStep(seat, rng)) { FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng); if (it != null) g.Apply(it); }
            }
            Assert.Equal(FlowPhase.Combat, g.Phase);
            g.Drain();
            return g;
        }

        private static List<FlowEvent> Said(ArcanaGame g) => g.Drain().Where(e => e.kind == "voix_off").ToList();
        private static List<FlowEvent> Feel(ArcanaGame g, ArcanaEvent e)
        {
            typeof(ArcanaGame).GetMethod("Feel", Own).Invoke(g, new object[] { g.Combat, e });
            return Said(g);
        }

        [Fact]
        public void Celui_qui_frappe_fort_n_a_pas_pris_le_coup()
        {
            ArcanaGame g = InFight();
            HeroUnit rat = g.Combat.Heroes.First(h => h.Class.Id == "rat");
            int foe = g.Combat.Foes[0].Id;
            FlowEvent hit = Assert.Single(Feel(g, new ArcanaEvent { Kind = AEvent.Damaged, Actor = rat.Id, Target = foe, Amount = 40 }));
            Assert.Equal(("gros_coup_porte", "rat"), (hit.key, hit.card));
            FlowEvent hurt = Assert.Single(Feel(g, new ArcanaEvent { Kind = AEvent.Damaged, Actor = foe, Target = rat.Id, Amount = rat.MaxHp * 3 / 10 + 1 }));
            Assert.Equal(("gros_coup", "rat"), (hurt.key, hurt.card));
            Assert.Empty(Feel(g, new ArcanaEvent { Kind = AEvent.Damaged, Actor = foe, Target = rat.Id, Amount = 3 }));
        }

        [Fact]
        public void Un_ange_acheve_trois_fois_et_un_tour_fini_avec_de_l_energie_se_remarquent()
        {
            ArcanaGame g = InFight();
            int rat = g.Combat.Heroes.First(h => h.Class.Id == "rat").Id, owl = g.Combat.Heroes.First(h => h.Class.Id == "hibou").Id, foe = g.Combat.Foes[0].Id;
            Assert.Equal("acharnement", Assert.Single(Feel(g, new ArcanaEvent { Kind = AEvent.Damaged, Actor = rat, Target = foe, Amount = 12, TooMuch = 8 })).key);
            Assert.Empty(Feel(g, new ArcanaEvent { Kind = AEvent.Damaged, Actor = rat, Target = foe, Amount = 12, TooMuch = 5 }));
            Assert.Equal("energie_restante", Assert.Single(Feel(g, new ArcanaEvent { Kind = AEvent.TurnEnded, Actor = rat, Amount = 2 })).key);
            Assert.Empty(Feel(g, new ArcanaEvent { Kind = AEvent.TurnEnded, Actor = rat, Amount = 1 }));
            Assert.Equal("hibou_passif", Assert.Single(Feel(g, new ArcanaEvent { Kind = AEvent.TurnEnded, Actor = owl, Amount = 0 })).key);
        }

        [Theory]
        [InlineData("4,0", true, -1, "vote_unanime")]
        [InlineData("3,1", true, -1, "vote_3_1/public")]
        [InlineData("1,3,0", false, -1, "vote_3_1/secret")]
        [InlineData("2,2", true, -1, "vote_egalite")]
        [InlineData("2,1,1", true, -1, "vote_desaccord")]
        [InlineData("1,1,1,1", true, -1, "vote_eparpille")]
        [InlineData("3,1", false, 3, "vote_bloque")]
        [InlineData("2,2", false, 2, "vote_desaccord")]
        [InlineData("0,4", false, 0, "vote_unanime")]
        public void Un_vote_se_commente_d_apres_son_decompte(string tally, bool open, int yes, string expected)
        {
            ArcanaGame g = InFight();
            typeof(ArcanaGame).GetMethod("NarrateVote", Own).Invoke(g, new object[] { tally.Split(',').Select(int.Parse), open, yes });
            FlowEvent e = Assert.Single(Said(g));
            Assert.Equal(expected, e.key + (e.card.Length > 0 ? "/" + e.card : ""));
        }

        /// Les phrases qui n'ont plus d'occasion, et pourquoi : le secret d'un joueur, un écran sans le Lecteur, une règle retirée ou jamais faite.
        private static readonly string[] Silent =
        {
            "butin_rien", "boutique_rien", "boutique_entree", "vote_designe", "classes_choisies", "dime_haute", "grand_arcane_rate",
            "crapaud_provoque", "rat_gage", "hibou_benit", "hibou_intention", "serpent_brulure"
        };

        [Fact]
        public void Chaque_phrase_a_une_occasion_et_chaque_occasion_a_sa_phrase()
        {
            string root = AppContext.BaseDirectory;
            while (!File.Exists(Path.Combine(root, "Audio/voix_off.json"))) root = Path.GetDirectoryName(root);
            JsonElement list = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "Audio/voix_off.json"))).RootElement.GetProperty("declencheurs");
            var ids = new HashSet<string>(list.EnumerateArray().Select(t => t.GetProperty("id").GetString()));
            string code = string.Join("\n", Directory.GetFiles(Path.Combine(root, "Prototype/Rules"), "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains("obj"))
                .Append(Path.Combine(root, "Unity/Assets/_Project/Scripts/Authority/ArcanaAuthority.cs")).Select(File.ReadAllText));
            var words = new HashSet<string>(Regex.Matches(code, "\"([a-z0-9_]+)\"").Select(m => m.Groups[1].Value));
            // composées dans le code : « chapitre_ » + l'étage, « lieu_ » + le lieu… ou une variante (bête, décompte) d'une occasion
            string[] built = { "chapitre_", "gardien_", "epreuve_", "lieu_", "classe_" };
            bool Heard(string id) => words.Contains(id) || built.Any(id.StartsWith)
                || Enumerable.Range(1, id.Length - 1).Any(i => id[i] == '_' && words.Contains(id.Substring(0, i)) && ids.Contains(id.Substring(0, i)) && words.Contains(id.Substring(i + 1)));
            Assert.Equal(Silent.OrderBy(s => s, StringComparer.Ordinal), ids.Where(i => !Heard(i)).OrderBy(s => s, StringComparer.Ordinal));
            var asked = Regex.Matches(code, "Narrate\\((?:[^\";]*\\? )?\"([a-z0-9_]+)\"(?: : \"([a-z0-9_]+)\")?").SelectMany(m => new[] { m.Groups[1].Value, m.Groups[2].Value })
                .Where(k => k.Length > 0 && !k.EndsWith("_"));
            Assert.Empty(asked.Distinct().Where(k => !ids.Contains(k)));
        }
    }
}
