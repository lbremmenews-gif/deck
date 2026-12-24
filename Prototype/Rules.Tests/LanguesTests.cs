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
    /// Espagnol, italien, allemand, russe et chinois (Loïc, 24 décembre). Une phrase absente d'une table s'affiche en anglais : ce n'est pas une erreur,
    /// sauf pour les cartes, les reliques, les fioles, les événements et « Comment jouer ». Voir Docs/anglais/README.md.
    [Collection("Langue")]
    public class LanguesTests
    {
        private static readonly string Root = Find();
        private static readonly Dictionary<string, List<(string Fr, string To)>> Tables = new[] { "es", "it", "de", "ru", "zh" }.ToDictionary(l => l, Read);

        public static IEnumerable<object[]> All => Tables.Keys.Select(l => new object[] { l });

        private static string Find()
        {
            for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
                if (File.Exists(Path.Combine(d.FullName, "Unity/Assets/_Project/Resources/Loc/en.txt"))) return d.FullName;
            throw new FileNotFoundException("Resources/Loc/en.txt");
        }

        private static string FileOf(string lang) => Path.Combine(Root, "Unity/Assets/_Project/Resources/Loc/" + lang + ".txt");

        private static List<(string, string)> Read(string lang)
            => File.ReadAllLines(FileOf(lang)).Where(l => l.Length > 0 && l[0] != '#').Select(l => { int t = l.IndexOf('\t'); return t < 0 ? (l, "") : (l.Substring(0, t), l.Substring(t + 1)); }).ToList();

        private static void None(string lang, IEnumerable<string> bad)
        {
            var l = bad.Distinct().ToList();
            Assert.True(l.Count == 0, l.Count + " à corriger dans Resources/Loc/" + lang + ".txt (mode d'emploi : Docs/anglais/README.md) :\n" + string.Join("\n", l.Take(40)));
        }

        [Fact]
        public void Chaque_langue_du_jeu_a_sa_table()
        {
            Assert.Equal(Loc.Codes.Length, Loc.Names.Length);
            foreach (string code in Loc.Codes.Where(c => c != Loc.French)) Assert.True(File.Exists(FileOf(code)), FileOf(code));
        }

        [Theory, MemberData(nameof(All))]
        public void La_table_est_bien_formee(string lang)
        {
            var rows = Tables[lang];
            Assert.True(rows.Count > 5000);
            None(lang, rows.Where(r => r.To.Trim().Length == 0 && r.Fr != "Le " || r.To.Contains('\t')).Select(r => "vide : " + r.Fr));
            None(lang, rows.GroupBy(r => r.Fr).Where(g => g.Count() > 1).Select(g => "en double : " + g.Key));
            string Marks(string s) => string.Join(",", Regex.Matches(s, @"\{\w+\}|</?(?:b|i|size|color|font)\b").Select(m => m.Value).Distinct().OrderBy(x => x, StringComparer.Ordinal));
            None(lang, rows.Where(r => Marks(r.Fr) != Marks(r.To)).Select(r => "trous ou balises : " + r.Fr + "  →  " + r.To));
        }

        /// Un « а » russe et un « a » latin se ressemblent, mais viennent de deux polices ; un caractère chinois absent de la police fait un carré vide.
        [Theory, MemberData(nameof(All))]
        public void Chaque_langue_a_son_alphabet(string lang)
        {
            bool Cyr(char c) => c >= '\u0400' && c < '\u0530';
            bool Han(char c) => c >= '\u3400' && c < '\ua000';
            var rows = Tables[lang];
            if (lang != "ru") None(lang, rows.Where(r => r.To.Any(Cyr)).Select(r => r.To));
            if (lang != "zh") None(lang, rows.Where(r => r.To.Any(Han)).Select(r => r.To));
            if (lang == "ru") None(lang, rows.SelectMany(r => Regex.Matches(r.To.Replace("\\n", " "), @"\w+").Select(m => m.Value)).Where(w => w.Any(Cyr) && w.Any(c => char.IsLetter(c) && !Cyr(c))));
            if (lang != "zh") return;
            var font = new HashSet<char>(File.ReadAllText(Path.Combine(Root, "Tools/polices/chinois.txt")));
            None(lang, rows.SelectMany(r => r.To.Where(c => c >= '\u3000' && !font.Contains(c))).Select(c => c + " : absent de la police, relancer Tools/polices/make_loc_fonts.py"));
        }

        /// Un nom de joueur que la table ne connaît pas ne doit pas laisser en français la phrase écrite avec lui.
        [Theory, MemberData(nameof(All))]
        public void Un_nom_de_joueur_n_empeche_pas_de_traduire(string lang)
        {
            Loc.Load(File.ReadAllText(FileOf(lang)), lang);
            Loc.SetLanguage(lang);
            try
            {
                foreach (string s in new[] { "ANNA (TOI)\n<size=70%>EST PRÊT</size>", "ANNA\n<size=70%>LIT LA CONSIGNE</size>" })
                {
                    string t = Loc.T(s);
                    Assert.StartsWith("ANNA", t);
                    Assert.False(t.Contains("TOI") || t.Contains("PRÊT") || t.Contains("CONSIGNE"), t);
                }
            }
            finally { Loc.SetLanguage(Loc.French); Loc.Clear(); }
        }

        /// Un « et » dans le nom d'une carte, une liste après les deux-points, un héros révélé : la phrase ne doit pas se couper au milieu d'un nom.
        [Theory, MemberData(nameof(All))]
        public void Un_nom_compose_ne_se_coupe_pas(string lang)
        {
            Loc.Load(File.ReadAllText(FileOf(lang)), lang);
            Loc.SetLanguage(lang);
            try
            {
                Assert.Contains(Loc.T("Cape et Babiole"), Loc.T("Va avec : Cape et Babiole, Le Boa."));
                Assert.Contains(Loc.T("Ventre Dur"), Loc.T("Tu reçois Ventre Dur, Vague de Vase, Écrasement."));
                Assert.DoesNotContain("Crapaud", Loc.T("Le Crapaud, révélé"));
                Assert.DoesNotContain("nourri", Loc.T("La Couleuvre est nourri : +4 PV (14 PV, Morsure 9)."));
            }
            finally { Loc.SetLanguage(Loc.French); Loc.Clear(); }
        }

        [Theory, MemberData(nameof(All))]
        public void Cartes_et_evenements_sont_traduits(string lang)
        {
            var texts = new List<string>();
            ArcanaCatalog c = ArcanaContent.Build();
            texts.AddRange(c.Cards.Values.SelectMany(x => new[] { x.Name, x.Text }).Concat(c.BossCards.Values.SelectMany(x => new[] { x.Name, x.Text })));
            texts.AddRange(c.Relics.Values.SelectMany(x => new[] { x.Name, x.Text }).Concat(c.Fioles.Values.SelectMany(x => new[] { x.Name, x.Text })));
            foreach (VoteEvent e in GridFlowTests.NewGame(1).Cat.Events.Values)
            {
                texts.AddRange(new[] { e.Name, e.Text, e.Rules, e.WhisperLoyal, e.WhisperPossessed });
                foreach (VoteOption o in e.Options.Concat(e.Tiers).Concat(new[] { e.Extra, e.Spoiled, e.Success, e.Failure }).Where(o => o != null))
                    texts.AddRange(new[] { o.Label, o.Text, o.Result });
            }
            foreach (var p in ArcanaGame.CodexOf().howTo) { texts.Add(p.title); texts.Add(p.text); }
            Loc.Load(File.ReadAllText(FileOf(lang)), lang);
            var said = texts.Where(s => !string.IsNullOrEmpty(s)).Distinct().Select(s => (Fr: s, To: Loc.TryT(s))).ToList();
            None(lang, said.Where(x => x.To == null).Select(x => x.Fr));
            // les mêmes cadres pour tous : au plus une fois et demie le français, sinon l'écriture rapetisse trop
            None(lang, said.Where(x => x.Fr.Length > 40 && x.To.Length > x.Fr.Length * 1.5).Select(x => x.Fr + "  →  " + x.To));
        }

        [Theory]
        [InlineData("es", "Le Rat joue Dard sur le Crapaud.", "La Rata juega")]
        [InlineData("it", "Le couteau revient dans la main du Rat.", "del Ratto")]
        [InlineData("de", "LE TRIBUNAL", "DAS TRIBUNAL")]
        [InlineData("ru", "La table est à 2 pas de la Porte. Détourne-la vers l'est : elle ira, quel que soit le vote.", "2 шага.")]
        [InlineData("zh", "12 <b>Armure</b>.", "<b>")]
        public void Les_phrases_composees_se_traduisent(string lang, string fr, string part)
        {
            Loc.Load(File.ReadAllText(FileOf(lang)), lang);
            Assert.Contains(part, Loc.TryT(fr) ?? "(rien)");
        }

        [Fact]
        public void Sans_traduction_la_phrase_s_affiche_en_anglais()
        {
            const string only = "Zorglub mange {0} frites.\tZorglub eats {0} fries.";
            Loc.Load(File.ReadAllText(FileOf("de")), "de", only);
            Assert.Equal("Zorglub eats 12 fries.", Loc.TryT("Zorglub mange 12 frites."));
            Assert.Equal("Kröte", Loc.TryT("Le Crapaud"));
        }

        /// Des mots tenus ensemble pour l'écran (espace insécable, nobr) se traduisent comme les autres.
        [Fact]
        public void Les_espaces_insecables_ne_genent_pas()
        {
            Loc.Load(File.ReadAllText(FileOf("es")), "es");
            Assert.Equal(Loc.TryT("La table a été détournée"), Loc.TryT("La table a\u00A0été <nobr>détournée</nobr>"));
        }

        /// La grande lettre rouge se pose dans le premier mot en gras : 43 cartes de la main restaient à moitié en français (24 décembre).
        [Theory, InlineData("en"), MemberData(nameof(All))]
        public void Une_carte_garde_sa_traduction_sous_la_lettrine(string lang)
        {
            Loc.Load(File.ReadAllText(FileOf(lang)), lang, lang == Loc.English ? null : File.ReadAllText(FileOf(Loc.English)));
            var bad = new List<string>();
            foreach (string t in ArcanaContent.Build().Cards.Values.Select(c => c.Text))
            {
                Match first = Regex.Match(t ?? "", @"^(\p{Lu})(\p{L}+)(\.| \d)");   // « Veille. », « Forge 3 »
                if (!first.Success) continue;
                string word = first.Groups[1].Value + first.Groups[2].Value;
                string shown = Loc.TryT("<b><font=\"Lettrine SDF\"><size=165%><color=#a00>" + t[0] + "</color></size></font>" + first.Groups[2].Value + "</b>" + t.Substring(word.Length));
                if (shown == null || !shown.Contains("Lettrine") || Regex.Replace(shown, "<[^>]+>", "") != Loc.TryT(t)) bad.Add(t + "  →  " + shown);
            }
            None(lang, bad);
        }

        [Theory]
        [InlineData("+3 BRÛLURE", "+3 BURN")]
        [InlineData("+1 AVEU", "+1 CONFESSION")]
        [InlineData("touche 3", "key 3")]
        [InlineData("I · L'ÉCHELLE", "I · THE LADDER")]
        [InlineData("I  ·  L'ÉCHELLE", "I  ·  THE LADDER")]
        [InlineData("24 décembre", "December 24")]
        [InlineData("QUELQUE CHOSE D'HORRIBLE VA SE PASSER", "SOMETHING HORRIBLE IS ABOUT TO HAPPEN")]
        [InlineData("3 cartes de base retirées", "3 basic cards removed")]
        public void Les_petits_mots_de_l_ecran_se_traduisent(string fr, string en)
        {
            Loc.Load(File.ReadAllText(FileOf(Loc.English)));
            Assert.Equal(en, Loc.TryT(fr));
        }
    }
}
