using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les textes tels que l'écran les compose : cartes en main, bulles d'état, notes du combat final, légendes de fin de partie. Le 25 décembre, tous les
    /// écrans du jeu ont été visités dans les six langues ; ce qui était resté en français, en entier ou à moitié, est ici.
    public partial class LanguesTests
    {
        /// Traduit pour de bon : trouvé dans la table de la langue (pas en anglais faute de mieux), sans mot français au milieu.
        private static IEnumerable<string> Untold(IEnumerable<string> texts)
            => texts.Where(s => !string.IsNullOrEmpty(s) && s.Any(char.IsLetter)).Distinct().Select(s => (Fr: s, To: Loc.TryT(s)))
                .Where(x => x.To == null || LeftRx.IsMatch(Regex.Replace(x.To, "<[^>]+>", ""))).Select(x => x.Fr + "  →  " + (x.To ?? "(rien)"));

        private static readonly string[] Heroes = { ArcanaContent.Hibou, ArcanaContent.Rat, ArcanaContent.Crapaud, ArcanaContent.Serpent, ArcanaContent.Poisson, ArcanaContent.Chien };

        /// Chaque carte du catalogue vue dans une main, normale et améliorée, avec tout ce que le combat y écrit : coût qui change, chiffres sur la cible
        /// visée, gain de l'amélioration, états posés. Chez le Hibou, en Lumière et en Ombre.
        private static readonly Lazy<List<string>> Hands = new Lazy<List<string>>(() =>
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            var seen = new HashSet<string>();
            void Add(params string[] texts) { foreach (string t in texts) if (!string.IsNullOrEmpty(t)) seen.Add(t); }
            void States(IEnumerable<StatusView> list) { if (list != null) foreach (StatusView s in list) Add(s.Name, s.Text, s.Name + " 3", s.Name.ToUpperInvariant(), s.Name.ToUpperInvariant() + " 2"); }
            foreach (string cls in Heroes)
                foreach (bool dark in cls == ArcanaContent.Hibou ? new[] { false, true } : new[] { false })
                {
                    var k = new ArcanaCombat(cat, new Rng(3));
                    k.AddHero(HeroLoadout.Starter(cat, cls));
                    foreach (string other in Heroes.Where(x => x != cls).Take(2)) k.AddHero(HeroLoadout.Starter(cat, other));
                    k.Start("marge");
                    HeroUnit h = k.Hero(0);
                    h.Shadow = dark; h.Energy = 50; h.Armor = 15; h.Forge = 4; h.Hp = h.MaxHp / 2;
                    foreach (FoeUnit f in k.Foes) { f.Hp = f.MaxHp = 5000; f.Armor = 3; }
                    foreach (ArcanaCard card in cat.Cards.Values)
                    {
                        Add(ArcanaText.UpgradeGain(k, new CardInst { Def = card }));
                        foreach (bool up in new[] { false, true })
                        {
                            h.Hand.Clear();
                            h.Hand.Add(new CardInst { Def = card, Up = up });
                            PlayerView v = k.ViewFor(0);
                            foreach (CardView c in v.Heroes[0].Hand) { Add(c.Name, c.Text, c.ShadowText, c.ShadowFull, c.CostWhy); if (c.Aimed != null) Add(c.Aimed.Select(a => a.Text).ToArray()); }
                            States(v.Heroes[0].Statuses);
                            foreach (FoeView f in v.Foes) States(f.Statuses);
                        }
                    }
                }
            return seen.ToList();
        });

        [Theory, InlineData("en"), MemberData(nameof(All))]
        public void Chaque_carte_en_main_se_traduit(string lang) => In(lang, () => None(lang, Untold(Hands.Value)));

        /// La Collection : héros, cartes, anges et leurs règles, lexique. Les noms des mots-clés servent de titres aux bulles, en capitales et avec leur nombre.
        [Theory, InlineData("en"), MemberData(nameof(All))]
        public void Toute_la_Collection_se_traduit(string lang) => In(lang, () =>
        {
            CodexV c = ArcanaGame.CodexOf();
            var texts = c.classes.SelectMany(x => new[] { x.name, x.name.ToUpperInvariant(), x.mechanic, x.mechanicText, x.innateName, x.innateText })
                .Concat(c.classes.SelectMany(x => x.cards).Concat(c.neutral).Concat(c.boss).SelectMany(x => new[] { x.name, x.text, x.flavor, x.upName, x.upText, x.upGain }))
                .Concat(c.foes.SelectMany(x => new[] { x.name, x.name.ToUpperInvariant(), x.text, x.ruleName, x.rule }))
                .Concat(c.keywords.SelectMany(x => new[] { x.name, x.text, x.name.ToUpperInvariant(), x.name.ToUpperInvariant() + " 2" }));
            None(lang, Untold(texts));
        });

        /// « • Il porte Le Rat : … » : les notes de Melchisédech au combat final, en liste à puces dans une bulle.
        [Theory, InlineData("en"), MemberData(nameof(All))]
        public void Les_bonus_du_combat_final_se_traduisent(string lang) => In(lang, () =>
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            var notes = new List<string>();
            foreach (string host in Heroes)
                for (int lost = 0; lost <= ArcanaRun.EyeCount; lost++)
                {
                    var run = new ArcanaRun(cat, new Rng(5)) { Eyes = true };
                    run.AddPlayer(host);
                    foreach (string other in Heroes.Where(x => x != host).Take(3)) run.AddPlayer(other);
                    run.SetPossessed(0);
                    run.Fez = lost % 2;
                    for (int i = 0; i < lost; i++) run.EyeLost[(i + lost) % ArcanaRun.EyeCount] = true;
                    BossLoadout l = run.FinalLoadout();
                    notes.AddRange(l.Notes.Concat(l.Short).Concat(l.TableNotes));
                    notes.Add(string.Join("\n", l.Notes.Select(n => "• " + n)));
                }
            Assert.Contains(notes, n => n.StartsWith("• ") && n.Contains("\n• "));
            None(lang, Untold(notes));
        });

        /// Les phrases que l'écran compose lui-même, avec ses séparateurs, ses capitales et ses nombres.
        private static readonly string[] Screens =
        {
            // capitales : l'écran met en grand ce que la table n'a qu'en minuscules, parfois avec un autre nombre, un point, ou une ligne de plus
            "LA BOUÉE N° 1", "LE DÉPART (TRAVERSÉE)  ·  LE JARDIN", "OR · 35", "ENCHAÎNEMENT ×5", "AVEU 2", "LE SÉRAPHIN",
            // une question au milieu d'une phrase, une majuscule après « ! », une lettre seule entre guillemets
            "Quelle carte oublier ?", "Tamponner « marquée » sur quelle carte ?", "TAMPONNER « VORACE » SUR QUELLE CARTE ?", "« A »",
            // listes et puces
            "• La bonne âme : Le Hibou.\n• La main lourde : Le Rat.", "La bonne âme : Le Hibou.", "Le tire-au-flanc : Le Serpent.",
            // deux lignes d'un seul texte
            "Tu es prêtre pour toujours,\nselon l'ordre de Melchisedec.",
            // légendes de fin de partie
            "Le Rat : 35 dégâts en tout.", "Le Hibou : 21 dégâts d'un seul geste.", "Le Crapaud : 5 cartes dans le même tour.", "Le Serpent : 1 ange achevé.", "Le Serpent : 4 anges achevés.",
            "Le Poisson : 48 PV laissés aux anges.", "La table : 60 dégâts en un seul tour.", "Le Chien : 1 place achetée au Diable, celle de Le Rat.", "Le Chien : 2 places vendues par le Diable, la dernière à lui.",
        };

        [Theory, InlineData("en"), MemberData(nameof(All))]
        public void Les_textes_composes_par_l_ecran_se_traduisent(string lang) => In(lang, () => None(lang, Untold(Screens)));

        /// Ce qui se dit mal quand on assemble : l'article au milieu, la majuscule après « ¿ », le nom du jeu dans un titre remis en minuscules.
        [Theory]
        [InlineData("es", "Quelle carte oublier ?", "¿Qué carta olvidar?")]
        [InlineData("it", "LE DÉPART (TRAVERSÉE)  ·  LE JARDIN", "LA PARTENZA (ATTRAVERSATA)  ·  IL GIARDINO")]
        [InlineData("de", "LA BOUÉE N° 1", "BOJE NR. 1")]
        [InlineData("en", "AVEU 2", "CONFESSION 2")]
        [InlineData("zh", "« A »", "“A”")]
        public void L_ecran_dit_la_phrase_comme_il_faut(string lang, string fr, string to) => In(lang, () => Assert.Equal(to, Loc.T(fr)));
    }
}
