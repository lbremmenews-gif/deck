using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// La version anglaise (Loïc, 21 décembre) : le jeu reste écrit en français, Loc traduit à l'affichage avec Resources/Loc/en.txt.
    /// Pour les phrases nées en cours de partie : `dotnet run --project Prototype/AuthorityCheck -- anglais 6`.
    [Collection("Langue")]   // Loc ne porte qu'une table à la fois : pas en même temps que LanguesTests
    public class AnglaisTests
    {
        private static readonly string Table = Find();
        private static readonly List<(string Fr, string En)> Rows = Read();

        public AnglaisTests() { Assert.NotEmpty(Rows); Loc.Load(File.ReadAllText(Table)); }

        private static string Find()
        {
            for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            {
                string p = Path.Combine(d.FullName, "Unity/Assets/_Project/Resources/Loc/en.txt");
                if (File.Exists(p)) return p;
            }
            throw new FileNotFoundException("Resources/Loc/en.txt");
        }

        private static List<(string, string)> Read()
        {
            string all = File.ReadAllText(Table);
            Loc.Load(all);
            return all.Split('\n').Where(l => l.Length > 0 && l[0] != '#').Select(l => { int t = l.IndexOf('\t'); return t < 0 ? (l, "") : (l.Substring(0, t), l.Substring(t + 1)); }).ToList();
        }

        private static string En(string s) => Loc.TryT(s);

        private static void None(IEnumerable<string> bad)
        {
            var l = bad.Distinct().ToList();
            Assert.True(l.Count == 0, l.Count + " à corriger dans Resources/Loc/en.txt (mode d'emploi : Docs/anglais/README.md) :\n" + string.Join("\n", l.Take(40)));
        }

        [Fact]
        public void La_table_est_bien_formee()
        {
            Assert.True(Rows.Count > 6000);
            None(Rows.Where(r => r.En.Trim().Length == 0 || r.En.Contains('\t')).Select(r => "vide : " + r.Fr));
            None(Rows.GroupBy(r => r.Fr).Where(g => g.Count() > 1).Select(g => "en double : " + g.Key));
            None(Rows.Where(r => r.En.Contains('«') || r.En.Contains('»')).Select(r => "guillemets français : " + r.En));
        }

        [Fact]
        public void Chaque_trou_du_francais_se_retrouve_en_anglais()
        {
            string Holes(string s) => string.Join(",", Regex.Matches(s, @"\{\w+\}").Select(m => m.Value).Distinct().OrderBy(x => x, StringComparer.Ordinal));
            None(Rows.Where(r => Holes(r.Fr) != Holes(r.En)).Select(r => r.Fr + "  →  " + r.En));
        }

        [Fact]
        public void Cartes_reliques_et_fioles_ont_toutes_leur_anglais()
        {
            ArcanaCatalog c = ArcanaContent.Build();
            var all = c.Cards.Values.SelectMany(x => new[] { x.Name, x.Text }).Concat(c.BossCards.Values.SelectMany(x => new[] { x.Name, x.Text }))
                .Concat(c.Relics.Values.SelectMany(x => new[] { x.Name, x.Text })).Concat(c.Fioles.Values.SelectMany(x => new[] { x.Name, x.Text }));
            None(all.Where(s => !string.IsNullOrEmpty(s) && En(s) == null));
        }

        [Fact]
        public void Evenements_et_comment_jouer_ont_leur_anglais()
        {
            var texts = new List<string>();
            foreach (VoteEvent e in GridFlowTests.NewGame(1).Cat.Events.Values)
            {
                texts.AddRange(new[] { e.Name, e.Text, e.Rules, e.WhisperLoyal, e.WhisperPossessed });
                foreach (VoteOption o in e.Options.Concat(e.Tiers).Concat(new[] { e.Extra, e.Spoiled, e.Success, e.Failure }).Where(o => o != null))
                    texts.AddRange(new[] { o.Label, o.Text, o.Result });
            }
            foreach (var p in ArcanaGame.CodexOf().howTo) { texts.Add(p.title); texts.Add(p.text); }
            None(texts.Where(s => !string.IsNullOrEmpty(s) && En(s) == null));
        }

        [Theory]
        // le nombre du moment, même si la table en connaît un autre
        [InlineData("Le Rat joue Dard.", null)]
        [InlineData("13 dégâts à TOUS les anges.", "13 damage to ALL angels.")]
        // l'article contracté, et sa majuscule au milieu de la phrase
        [InlineData("Le couteau revient dans la main du Rat.", "The knife returns to the hand of the Rat.")]
        // un nom de joueur reste tel quel
        [InlineData("Loïc t'attend à la table.", "Loïc is waiting for you at the table.")]
        // un titre mis en majuscules après coup
        [InlineData("LE TRIBUNAL", "THE TRIAL")]
        // un mot en gras, un nombre en couleur, une lettrine
        [InlineData("<b><size=125%><color=#2f7d32>13</color></size></b> dégâts à TOUS les anges.", "<b><size=125%><color=#2f7d32>13</color></size></b> damage to ALL angels.")]
        [InlineData("12 <b>Armure</b>.", "12 <b>Block</b>.")]
        [InlineData("<font=\"Lettrine SDF\"><size=165%><color=#a00>P</color></size></font>erds 3 PV.", "<font=\"Lettrine SDF\"><size=165%><color=#a00>L</color></size></font>ose 3 HP.")]
        [InlineData("Aube+", "Dawn+")]
        public void Les_phrases_de_l_ecran_se_traduisent(string fr, string en)
        {
            if (en == null) Assert.NotNull(En(fr)); else Assert.Equal(en, En(fr));
        }

        [Fact]
        public void En_francais_rien_ne_change_et_un_inconnu_reste_lisible()
        {
            Assert.True(Loc.IsFrench);
            Assert.Equal("Le Rat joue Dard.", Loc.T("Le Rat joue Dard."));
            Assert.Null(En("Zorglub mange des frites au beurre."));
        }

        /// L'anglais tient dans les mêmes cadres : les règles des cartes ne s'allongent pas de plus d'un tiers.
        [Fact]
        public void Les_cartes_anglaises_restent_courtes()
        {
            ArcanaCatalog c = ArcanaContent.Build();
            None(c.Cards.Values.Where(x => !string.IsNullOrEmpty(x.Text) && x.Text.Length > 40).Select(x => (x.Text, En: En(x.Text) ?? ""))
                .Where(x => x.En.Length > x.Text.Length * 1.34).Select(x => x.Text + "  →  " + x.En));
        }
    }
}
