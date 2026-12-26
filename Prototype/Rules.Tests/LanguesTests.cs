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
    public partial class LanguesTests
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

        /// Met le jeu dans une langue, le temps d'un essai : l'anglais en secours, comme en vrai.
        private static void In(string lang, Action what)
        {
            Loc.Load(File.ReadAllText(FileOf(lang)), lang, lang == Loc.English ? null : File.ReadAllText(FileOf(Loc.English)));
            Loc.SetLanguage(lang);
            try { what(); }
            finally { Loc.SetLanguage(Loc.French); Loc.Clear(); }
        }

        private static List<string> CardsAndEvents()
        {
            ArcanaCatalog c = ArcanaContent.Build();
            var texts = c.Cards.Values.SelectMany(x => new[] { x.Name, x.Text }).Concat(c.BossCards.Values.SelectMany(x => new[] { x.Name, x.Text }))
                .Concat(c.Relics.Values.SelectMany(x => new[] { x.Name, x.Text })).Concat(c.Fioles.Values.SelectMany(x => new[] { x.Name, x.Text })).ToList();
            foreach (VoteEvent e in GridFlowTests.NewGame(1).Cat.Events.Values)
            {
                texts.AddRange(new[] { e.Name, e.Text, e.Rules, e.WhisperLoyal, e.WhisperPossessed });
                foreach (VoteOption o in e.Options.Concat(e.Tiers).Concat(new[] { e.Extra, e.Spoiled, e.Success, e.Failure }).Where(o => o != null))
                    texts.AddRange(new[] { o.Label, o.Text, o.Result });
            }
            foreach (var p in ArcanaGame.CodexOf().howTo) { texts.Add(p.title); texts.Add(p.text); }
            return texts.Where(t => !string.IsNullOrEmpty(t)).Distinct().ToList();
        }

        /// Des lignes du Journal, telles que les règles les écrivent (« de Le Blanc » compris).
        private static readonly string[] Journal =
        {
            "Le Rat joue Dard sur Chérubin Jardinier.", "Loïc joue Pénitence Partagée+ sur Le Crapaud.", "La Brûlure ronge Le Blanc : 7 (3 parés).", "Le Hibou se renforce (+7).",
            "Un héros t'a glissé Braise+.", "La Couleuvre prend le coup à la place de Loïc : 7 (12 PV restants).", "Le Reflet de Loïc est soulevé du sol : il perd son prochain coup.",
            "Déjà-vu : Pénitence Partagée+ est jouée deux fois.", "Melchisedec : « La Peau du Poisson ».", "Le Guichetier défausse La Colle à Hosties+.",
            "Loïc et Le Hibou échangent leurs PV : Loïc en a 7, Le Hibou en a 9.", "Un héros est Affaibli (2).", "Loïc empoche le Gage de Le Blanc.",
            "Un héros ferme la porte : ce tour, ses alliés ne peuvent rien jouer sur lui.", "La Sonde montre la main de Loïc : Le Rat, Le Crapaud.",
            "La Taupe regarde par-dessus l'épaule de Le Blanc : sa main se joue à découvert jusqu'à la fin du combat.",
        };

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
                Assert.DoesNotContain("mangé", Loc.T("La Couleuvre a mangé : +4 PV (14 PV, Morsure 9)."));
            }
            finally { Loc.SetLanguage(Loc.French); Loc.Clear(); }
        }

        /// Une phrase qui en attend une autre finit par une espace : sans elle, les deux se touchent. Le chinois, lui, n'en met pas.
        [Theory, MemberData(nameof(All))]
        public void Une_phrase_qui_en_attend_une_autre_garde_son_espace(string lang)
        {
            if (lang == Loc.Chinese) return;
            None(lang, Tables[lang].Where(r => r.Fr.Length > 20 && r.Fr.EndsWith(". ") && !r.To.EndsWith(" ")).Select(r => r.Fr + " : l'espace de la fin manque"));
        }

        /// « The Toad, the Rat and the Dog » : dans une liste, l'article ne garde sa majuscule que devant le premier nom ; et « le Rat » reste un nom.
        [Theory]
        [InlineData("en", "The Toad, the Rat and the Dog", "the Rat")]
        [InlineData("es", "El Sapo, la Rata y el Perro", "la Rata")]
        [InlineData("it", "Il Rospo, il Ratto e il Cane", "il Ratto")]
        [InlineData("de", "Kröte, Ratte und Hund", "Ratte")]
        [InlineData("ru", "Жаба, Крыса и Пёс", "Крыса")]
        [InlineData("zh", "蟾蜍、老鼠和狗", "老鼠")]
        public void Les_noms_au_milieu_d_une_phrase(string lang, string list, string rat)
            => In(lang, () =>
            {
                Assert.Equal(list, Loc.T("Le Crapaud, Le Rat et Le Chien"));
                Assert.Contains(rat, Loc.T("Fumée blanche : le Rat reste Chef."));
            });

        /// Les règles collent un nom derrière « à » ou « de » ; à l'écran, le français contracte. Rien d'autre ne change.
        [Fact]
        public void Le_francais_se_lit_sans_faute_d_article()
        {
            Assert.Equal("Elle va au Rat.", Loc.T("Elle va à Le Rat."));
            Assert.Equal("Réquisition : du Chien aux Restes.", Loc.T("Réquisition : de Le Chien à Les Restes."));
            Assert.Equal("Au Rat, une carte <b><color=#fff>du</color></b> <i>du <b>Crapaud</b></i> !", Loc.T("À Le Rat, une carte <b><color=#fff>du</color></b> <i>de <b>Le Crapaud</b></i> !"));
            Assert.Equal("Seul le Rat le blesse, et l'Épouvantail s'en va. La Lune regarde la <b>Main de Dieu</b>, Le Boa aussi.",
                Loc.T("Seul Le Rat le blesse, et L'Épouvantail s'en va. La Lune regarde la <b>Main de Dieu</b>, Le Boa aussi."));   // « Le Boa » est une carte
            Assert.Equal("Loïc, <b>le Crapaud</b> et le Serpent : le Hibou vient sur le possédé révélé.", Loc.T("Loïc, <b>Le Crapaud</b> et Le Serpent : Le Hibou vient sur Le possédé révélé."));
            Assert.Equal("Dans l'ordre : le Rat 0, le <nobr>Serpent 0.</nobr>", Loc.T("Dans l'ordre : Le Rat 0, Le <nobr>Serpent 0.</nobr>"));   // les deux derniers mots collés par l'écran
            Assert.Equal("Le Pendu marque le Rat : 1 Stigmate dans sa pioche.", Loc.T("Le Pendu marque le Rat : 1 Stigmate(s) dans sa pioche."));
            Assert.Equal("2 Membres fantômes, 3 (1 paré), 4 (2 parés), 7 (1 PV restant)", Loc.T("2 Membre(s) fantôme(s), 3 (1 parés), 4 (2 parés), 7 (1 PV restants)"));
            foreach (string s in new[] { "Voilà le Rat.", "Essaie de le soigner.", "Voilà. Le Rat", "LOÏC Le Rat", "joue Le Boa", "sur Le Ratisseur", "À LE RAT", "", " ", "Hum...", "Bis !", "On attend le Chien.<alpha=#00>..", "On attend le Chien..<alpha=#00>." }) Assert.Same(s, Loc.T(s));
        }

        /// Un nom qui finit déjà par un signe, puis le point de la phrase : « Le Rat joue Bis !. », « +20 PV max.. ».
        [Theory, InlineData("fr"), InlineData("en"), MemberData(nameof(All))]
        public void Jamais_deux_ponctuations_collees(string lang)
        {
            void Check()
            {
                foreach (string s in new[] { "Le Rat joue Bis !.", "Le Chien joue Sus ! sur La Lune.", "Le Chien améliore une carte : <b>Pas Bouger !</b>.", "Le Chien prend « La Rotule du Portier ». +8 PV max.", "Le Rat a tout mangé : +20 PV max." })
                    Assert.DoesNotMatch(@"[!?…！？.。](?:<[^<>]+>)*[.。]", Loc.T(s));
            }
            if (lang == Loc.French) Check(); else In(lang, Check);
        }

        [Theory, MemberData(nameof(All))]
        public void Cartes_et_evenements_sont_traduits(string lang)
        {
            Loc.Load(File.ReadAllText(FileOf(lang)), lang);
            var said = CardsAndEvents().Select(s => (Fr: s, To: Loc.TryT(s))).ToList();
            None(lang, said.Where(x => x.To == null).Select(x => x.Fr));
            // les mêmes cadres pour tous : au plus une fois et demie le français, sinon l'écriture rapetisse trop
            None(lang, said.Where(x => x.Fr.Length > 40 && x.To.Length > x.Fr.Length * 1.5).Select(x => x.Fr + "  →  " + x.To));
        }

        /// Des mots qui n'existent qu'en français : s'il en reste un, la phrase est à moitié traduite.
        private static readonly Regex LeftRx = new Regex(@"\b(?:avec|dans|chaque|vous|leurs?|deux|tous|toutes|quand|sinon|cette|être|fois|pas|visé|dieu|toi|révélé|joue|gagne|héros|cartes)\b", RegexOptions.IgnoreCase);

        /// « Sinon, No one gets anything », « à 1 steps », « VISÉ ×2 » : vus en filmant le jeu en anglais (25 décembre).
        [Theory, InlineData("en"), MemberData(nameof(All))]
        public void Aucune_phrase_ne_reste_a_moitie_en_francais(string lang) => In(lang, () =>
        {
            var screen = new[]
            {
                "VISÉ ×2", "DIEU !", "ENCORE 1 FOIS", "ENCORE 7 FOIS", "Le Crapaud, révélé", "LOÏC (TOI)", "Tu votes blanc. On attend Loïc.", "Il y a 5 bulletins pour 4 votants.",
                "<b>à 1 pas</b><size=85%><color=#888><i>   Le Rat, au pas 1</i></color></size>", "<b>à 5 pas</b><size=85%><color=#888><i>   Loïc, au pas 12  (sûre)</i></color></size>",
                "Loïc : Le Crapaud, Marie : blanc", "Le Rat 2 · Loïc 1",
            };
            None(lang, screen.Concat(Journal).Concat(CardsAndEvents()).Select(s => (Fr: s, To: Loc.T(s))).Where(x => LeftRx.IsMatch(Regex.Replace(x.To, "<[^>]+>", ""))).Select(x => x.Fr + "  →  " + x.To));
        });

        /// Le Journal aligne seize lignes dans un seul texte : chacune se traduit comme si elle était seule, sans rien prendre à sa voisine.
        [Theory, InlineData("en"), MemberData(nameof(All))]
        public void Le_Journal_se_traduit_ligne_par_ligne(string lang) => In(lang, () =>
        {
            Assert.Equal(string.Join("\n", Journal.Select(Loc.T)), Loc.T(string.Join("\n", Journal)));
            None(lang, from a in Journal from b in Journal where Loc.T(a + "\n" + b) != Loc.T(a) + "\n" + Loc.T(b) select a + " / " + b + "  →  " + Loc.T(a + "\n" + b));
        });

        /// Une traduction ne dépend pas des textes affichés avant elle.
        [Theory, InlineData("en"), MemberData(nameof(All))]
        public void L_ordre_d_affichage_ne_change_rien(string lang)
        {
            List<string> texts = CardsAndEvents().Concat(Journal).ToList();
            var first = new Dictionary<string, string>();
            In(lang, () => { foreach (string s in texts) first[s] = Loc.T(s); });
            texts.Reverse();
            In(lang, () => None(lang, texts.Where(s => Loc.T(s) != first[s]).Select(s => s + "  →  " + first[s] + "  ou  " + Loc.T(s))));
        }

        /// Les votes et les listes mêlent les noms des héros et ceux des joueurs, que la table ne connaît pas ; le chinois a sa virgule à lui pour les listes.
        [Theory]
        [InlineData("en", "Loïc : Le Crapaud, Marie : blanc", "Loïc: The Toad, Marie: blank")]
        [InlineData("es", "On attend Le Rat, Loïc et Le Hibou.", "Esperando a la Rata, Loïc y el Búho.")]
        [InlineData("it", "On attend Le Rat, Loïc et Le Hibou.", "Si aspetta il Ratto, Loïc e il Gufo.")]
        [InlineData("de", "Loïc : Marie, Marie : personne", "Loïc: Marie, Marie: Niemand")]
        [InlineData("ru", "Loïc : Le Crapaud, Marie : blanc", "Loïc: Жаба, Marie: воздержание")]
        [InlineData("zh", "Loïc : Le Crapaud, Marie : blanc", "Loïc：蟾蜍，Marie：空白票")]
        [InlineData("zh", "On attend Le Rat, Loïc et Le Hibou.", "等待老鼠、Loïc和猫头鹰。")]
        [InlineData("zh", "Le Crapaud, révélé", "蟾蜍，已现身")]
        public void Les_votes_et_les_listes_gardent_les_noms(string lang, string fr, string to) => In(lang, () => Assert.Equal(to, Loc.T(fr)));

        [Theory]
        [InlineData("es", "Le Rat joue Dard sur le Crapaud.", "La Rata juega")]
        [InlineData("it", "Le couteau revient dans la main du Rat.", "del Ratto")]
        [InlineData("de", "LE TRIBUNAL", "DAS TRIBUNAL")]
        [InlineData("ru", "La table est à 2 pas de la Porte. Détourne-la vers l'est : elle ira, quel que soit le vote.", "2 шага.")]
        [InlineData("zh", "12 <b>Armure</b>.", "<b>")]
        [InlineData("de", "Personne ne sait ce que La Lune prépare. Seul le Hibou le voit (Œil de Nuit).", "was der Mond vorhat")]
        [InlineData("de", "Le Rat joue La Braise sur La Lune.", "„Die Glut“. Ziel: Der Mond.")]
        [InlineData("de", "La Main de Dieu replie l'Index. Son coup est annulé.", "krümmt den Zeigefinger.")]
        [InlineData("ru", "Le Crapaud : 1258 dégâts en tout.", "Жаба: всего урона 1258.")]
        [InlineData("zh", "Le Serpent : 112 PV laissés aux anges.", "蛇：被天使夺走112点生命。")]
        [InlineData("zh", "La Sonde montre la main du Poisson : Plongeon, Frétiller+.", "鱼的手牌：")]
        [InlineData("zh", "Le Reflet du Poisson frappe Le Crapaud : 1 (2 parés).", "鱼的倒影攻击蟾蜍：1（格挡2）。")]
        [InlineData("de", "Le Rat allume un cierge rouge.", "Ratte zündet eine rote Kerze an.")]
        [InlineData("ru", "Le Crapaud souffle un cierge noir.", "Жаба задувает чёрную свечу.")]
        [InlineData("it", "Tu montres l'est. Tu peux encore changer.", "Indichi est.")]
        [InlineData("ru", "Tu montres l'ouest. Tu peux encore changer.", "Ты указываешь на запад.")]
        [InlineData("es", "Il te manque 1 pièce", "Te falta 1 moneda")]
        [InlineData("en", "Melchisedec coupe en deux sa Marque « Dard » (3 en moins).", "halves his Mark")]
        [InlineData("ru", "Un allié gagne 1 énergie. Mue.", "получает 1 энергию.")]
        [InlineData("ru", "Un allié gagne 2 énergie. Mue.", "получает 2 энергии.")]
        [InlineData("ru", "Les autres améliorent une carte.", "Остальные улучшают карту.")]
        [InlineData("de", "La Proie de Le Chien est tombée : il pioche 1 et gagne 1 énergie.", "Er zieht 1 Karte und erhält 1 Energie.")]
        [InlineData("en", "Ton Armure tient ?", "Your Block holds?")]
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

        /// La table n'a ces mots qu'en capitales, l'écran ne les crie pas : l'allemand garde la majuscule des noms, pas celle de tout le mot.
        [Theory]
        [InlineData("de", "Français", "Français")]
        [InlineData("zh", "English", "English")]
        [InlineData("de", "Le Disque", "Die Platte")]
        [InlineData("de", "quelle carte ?", "welche Karte?")]
        [InlineData("de", "LE DISQUE", "DIE PLATTE")]
        public void Un_mot_qui_n_est_pas_crie_ne_se_crie_pas(string lang, string fr, string to) => In(lang, () => Assert.Equal(to, Loc.T(fr)));

        /// Loïc, 25 décembre : « On garde le nom du jeu partout ». Le boss s'écrit comme le titre, en français et dans les six langues.
        /// Les commentaires, les noms de fichiers et la diction de la voix (« Melkisédek ») ne comptent pas : le joueur ne les lit pas.
        [Fact]
        public void Le_boss_porte_le_nom_du_jeu_partout()
        {
            var old = new Regex("Melchis[ée]de(?:ch|k)|Melqu?isedec|Мелхиседек|麦基洗德", RegexOptions.IgnoreCase);
            var bad = new List<string>();
            void Look(string file, IEnumerable<string> lines) => bad.AddRange(lines.Where(l => old.IsMatch(l)).Select(l => file + " : " + l.Trim()));
            foreach (string f in Loc.Codes.Where(c => c != Loc.French).Select(c => "Unity/Assets/_Project/Resources/Loc/" + c + ".txt")
                .Concat(Loc.Codes.Select(c => "Docs/notices/" + c + ".txt"))
                .Concat(new[] { "Docs/anglais/pas-affiches.txt", "Docs/outils/langue/peints/mots.txt" }))
                Look(f, File.ReadAllLines(Path.Combine(Root, f)));
            foreach (string f in new[] { "Audio/voix_off.json", "Unity/Assets/_Project/Resources/Audio/voix_off.json" })
                Look(f, File.ReadAllLines(Path.Combine(Root, f)).Where(l => l.Contains("\"texte\"")));
            var said = new Regex("Melchisédech", RegexOptions.IgnoreCase);
            var code = new Regex(@"(\$?@""(?:[^""]|"""")*""|\$?""(?:\\.|[^""\\\n])*""|'(?:\\.|[^'\\\n])')|//[^\n]*|/\*[\s\S]*?\*/");
            foreach (string f in new[] { "Unity/Assets/_Project/Scripts", "Prototype/Rules" }.SelectMany(d => Directory.GetFiles(Path.Combine(Root, d), "*.cs", SearchOption.AllDirectories)))
            {
                string all = File.ReadAllText(f);
                if (said.IsMatch(all)) bad.AddRange(code.Replace(all, "$1").Split('\n').Where(l => said.IsMatch(l)).Select(l => Path.GetFileName(f) + " : " + l.Trim()));
            }
            Assert.True(bad.Count == 0, bad.Count + " fois l'ancien nom du boss : il s'écrit « Melchisedec », comme le titre du jeu, dans toutes les langues.\n" + string.Join("\n", bad.Take(40)));
        }

        /// Les notices du zip des amis (Prototype/Sim/Notices.cs) : une par langue, qui nomme les mêmes boutons que la française, et des boutons
        /// qui existent. Celle de la bêta 14 envoyait encore sur « CRÉER UNE TABLE », devenu « CRÉER ».
        [Fact]
        public void Les_notices_du_zip_nomment_les_boutons_du_jeu()
        {
            string[] Buttons(string lang) => Regex.Matches(File.ReadAllText(Path.Combine(Root, "Docs/notices/" + lang + ".txt")), @"\[\[(.+?)\]\]").Select(m => m.Groups[1].Value).ToArray();
            string[] french = Buttons(Loc.French), named = french.Where(b => b != "version" && b != "bêta").Distinct().ToArray();
            Assert.Contains("version", french);
            Assert.Contains("bêta", french);
            string code = string.Join("\n", Directory.GetFiles(Path.Combine(Root, "Unity/Assets/_Project/Scripts"), "*.cs", SearchOption.AllDirectories).Where(f => !f.EndsWith("Test.cs")).Select(File.ReadAllText));
            Assert.Empty(named.Where(b => !code.Contains("\"" + b + "\"")));
            foreach (string lang in Loc.Codes.Where(c => c != Loc.French))
            {
                Assert.Equal(french, Buttons(lang));
                In(lang, () => Assert.Empty(named.Where(b => Loc.TryT(b) == null)));
            }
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
                Match first = Regex.Match(t ?? "", @"^(\p{Lu})(['’]?\p{L}+)(\.| \d| revient)");   // « Veille. », « Forge 3 », « L'Épée revient »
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
        [InlineData("VISÉ ×2", "TARGETED ×2")]
        [InlineData("DIEU !", "GOD!")]
        [InlineData("ENCORE 1 FOIS", "1 TIME LEFT")]
        [InlineData("ENCORE 7 FOIS", "7 TIMES LEFT")]
        [InlineData("<b>à 1 pas</b><size=85%><color=#888><i>   Le Rat, au pas 1</i></color></size>", "<b>1 step away</b><size=85%><color=#888><i>   The Rat, at step 1</i></color></size>")]
        public void Les_petits_mots_de_l_ecran_se_traduisent(string fr, string en)
        {
            Loc.Load(File.ReadAllText(FileOf(Loc.English)));
            Assert.Equal(en, Loc.TryT(fr));
        }
    }
}
