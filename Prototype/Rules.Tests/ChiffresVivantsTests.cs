using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Loïc, 23 décembre : « quand il y a des améliorations de cartes et que les dommages ou les armures changent, il faut que ça change aussi
    /// sur la carte. Si c'est plus, c'est vert ou si c'est moins, c'est rouge. » Le chiffre écrit doit être celui qui tombe.
    public class ChiffresVivantsTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();

        private static ArcanaCombat Fight(string enc, ulong seed, params string[] classes)
        {
            var k = new ArcanaCombat(Cat, new Rng(seed));
            foreach (string c in classes) k.AddHero(HeroLoadout.Starter(Cat, c));
            k.Start(enc);
            return k;
        }

        private static ArcanaCombat Calm(params string[] classes)
        {
            ArcanaCombat k = Fight("marge", 42, classes);
            foreach (FoeUnit f in k.Foes) f.Hp = f.MaxHp = 500;
            foreach (HeroUnit h in k.Heroes) h.Energy = 20;
            return k;
        }

        private static CardInst Give(ArcanaCombat k, int hero, string id)
        {
            var c = new CardInst { Def = Cat.Cards[id] };
            k.Hero(hero).Hand.Add(c);
            return c;
        }

        private static void Play(ArcanaCombat k, int hero, CardInst c, int target = -1) => Assert.True(k.Play(hero, k.Hero(hero).Hand.IndexOf(c), target));
        private static CardView See(ArcanaCombat k, int hero, CardInst c) => k.ViewFor(hero).Heroes[hero].Hand[k.Hero(hero).Hand.IndexOf(c)];

        [Fact]
        public void Babioles_Aiguisees_dit_qu_elle_dure_et_change_le_chiffre_des_Babioles()
        {
            ArcanaCombat k = Calm(ArcanaContent.Rat);
            CardInst power = Give(k, 0, "aiguisees"), toy = Give(k, 0, "babiole");
            Assert.Equal("Tes Babioles font 3 dégâts de plus pendant tout le combat.", See(k, 0, power).Text);
            Assert.Null(See(k, 0, toy).TextBase);
            Play(k, 0, power);
            CardView v = See(k, 0, toy);
            Assert.Equal("7 dégâts. Mue.", v.Text);
            Assert.Equal("4 dégâts. Mue.", v.TextBase);
            Assert.Equal(new List<int> { 0 }, ArcanaText.GrownNumbers(v.TextBase, v.Text));
            // et le bonus dure vraiment : au tour suivant, une Babiole neuve fait toujours 7
            k.EndTurn(0);
            Assert.Equal("7 dégâts. Mue.", See(k, 0, Give(k, 0, "babiole")).Text);
        }

        [Fact]
        public void La_Force_les_bulles_et_les_morsures_changent_le_chiffre_ecrit()
        {
            ArcanaCombat k = Calm(ArcanaContent.Crapaud, ArcanaContent.Poisson, ArcanaContent.Chien);
            CardInst gifle = Give(k, 0, "gifle"), bulle = Give(k, 1, "bulle"), patte = Give(k, 2, "coup_de_patte");
            Play(k, 0, Give(k, 0, "colere_froide"));
            Assert.Equal("5 dégâts, 3 fois.", See(k, 0, gifle).Text);
            Assert.Equal("3 dégâts, 3 fois.", See(k, 0, gifle).TextBase);
            Play(k, 1, Give(k, 1, "gros_poumons"));
            Assert.StartsWith("Souffle une bulle de 16", See(k, 1, bulle).Text);
            Assert.StartsWith("Souffle une bulle de 13", See(k, 1, bulle).TextBase);
            Assert.Equal("4 dégâts. Mords la cible.", See(k, 2, patte).Text);
            k.Hero(2).Fang += 3;
            Assert.Equal("4 dégâts. Mords la cible. Chaque morsure fait " + (Cat.Balance.DogBite + 3) + " dégâts.", See(k, 2, patte).Text);
            Assert.Single(ArcanaText.GrownNumbers(See(k, 2, patte).TextBase, See(k, 2, patte).Text));
        }

        [Fact]
        public void Le_Grelot_ecrit_en_vert_ce_qu_il_a_gagne_dans_ce_combat()
        {
            ArcanaCombat k = Calm(ArcanaContent.Rat, ArcanaContent.Crapaud);
            CardInst bell = Give(k, 0, "grelot");
            Play(k, 0, bell, k.Foes[0].Id);
            CardView v = See(k, 1, bell);
            Assert.StartsWith("14 dégâts", v.Text);
            Assert.StartsWith("8 dégâts", v.TextBase);
        }

        [Fact]
        public void Degats_egaux_a_l_Armure_le_compte_est_ecrit()
        {
            ArcanaCombat k = Calm(ArcanaContent.Crapaud);
            k.Hero(0).Armor = 15;
            Assert.Equal("Dégâts égaux à ton Armure (15), à TOUS les anges.", See(k, 0, Give(k, 0, "seisme")).Text);
            k.Hero(0).Forge = 4;
            CardInst flat = Give(k, 0, "plat_de_l_epee");
            Assert.Equal("Forge 2, puis dégâts égaux à ta Forge (6). Mue.", See(k, 0, flat).Text);
            int hp = k.Foes[0].Hp + k.Foes[0].Armor;
            Play(k, 0, flat, k.Foes[0].Id);
            Assert.Equal(hp - 6, k.Foes[0].Hp + k.Foes[0].Armor);
            Assert.DoesNotContain("(", ArcanaText.Describe(Cat, Cat.Cards["seisme"]));   // hors combat, rien à compter
        }

        [Fact]
        public void La_carte_qui_vise_un_ange_ecrit_ses_Entailles_et_sa_regle_en_vert_ou_en_rouge()
        {
            ArcanaCombat k = Fight("marge", 42, ArcanaContent.Crapaud, ArcanaContent.Rat);
            HeroUnit h = k.Hero(0);
            FoeUnit f = k.Foes[0];
            CardInst c = Give(k, 0, "gifle");
            f.Marks[(int)Suit.Epee] = 4;
            AimedText a = See(k, 0, c).Aimed.Single(x => x.Target == f.Id);
            Assert.Equal("7 dégâts, 3 fois.", a.Text);
            Assert.Equal(new List<int> { 0 }, ArcanaText.GrownNumbers(a.Basis, a.Text));
            Assert.Empty(ArcanaText.ShrunkNumbers(a.Basis, a.Text));
            Assert.Equal(4, f.Marks[(int)Suit.Epee]);   // regarder ne change rien
            Assert.Equal("3 dégâts, 3 fois.", See(k, 0, c).Text);   // hors visée, le chiffre de la main
        }

        [Fact]
        public void Un_chiffre_qui_baisse_est_dans_la_liste_rouge()
        {
            // Le reflet : l'ange lié à un héros ne prend que la moitié des coups des autres.
            Foe d = Cat.Foes.Values.First(x => x.Trait == Trait.Reflet);
            Encounter e = Cat.Encounters.Values.First(x => x.Foes.Contains(d.Id));
            ArcanaCombat k = Fight(e.Id, 7, ArcanaContent.Crapaud, ArcanaContent.Rat);
            FoeUnit f = k.Foes.First(x => x.Def.Id == d.Id);
            f.Bound = 1;
            AimedText a = See(k, 0, Give(k, 0, "bond")).Aimed.Single(x => x.Target == f.Id);
            Assert.Equal("2 dégâts, 2 fois.", a.Text);
            Assert.Equal("5 dégâts, 2 fois.", a.Basis);
            Assert.Equal(new List<int> { 0 }, ArcanaText.ShrunkNumbers(a.Basis, a.Text));
            Assert.Empty(ArcanaText.GrownNumbers(a.Basis, a.Text));
        }

        /// Toutes les Attaques du jeu, contre tous les combats, avec des bonus au hasard : le premier coup fait ce que la carte annonçait.
        [Fact]
        public void Le_chiffre_ecrit_est_celui_qui_tombe()
        {
            var rng = new Random(23);
            string[] classes = Cat.Classes.Keys.ToArray();
            string[] fights = Cat.Encounters.Values.Where(e => e.Chapter > 0).Select(e => e.Id).ToArray();
            var wrong = new List<string>();
            int seen = 0, moved = 0;
            foreach (ArcanaCard d in Cat.Cards.Values.Where(d => d.Aim == Aim.Enemy && !d.Unplayable && d.Effects.Any(e => e.Op == Op.Damage || e.Op == Op.Drain)))
                for (int round = 0; round < 40; round++)
                {
                    string mine = d.ClassId != null && Cat.Classes.ContainsKey(d.ClassId) ? d.ClassId : classes[rng.Next(classes.Length)];
                    ArcanaCombat k = Fight(fights[rng.Next(fights.Length)], (ulong)(round + 1), mine, classes.First(c => c != mine), classes.Last(c => c != mine));
                    HeroUnit h = k.Hero(0);
                    h.Energy = 9; h.Force = rng.Next(4); h.TempForce = rng.Next(3); h.Armor = rng.Next(20); h.Forge = rng.Next(10); h.Fang = rng.Next(4); h.Shadow = mine == ArcanaContent.Hibou && rng.Next(2) == 0;
                    if (rng.Next(2) == 0) h.Powers[PassiveKind.BabioleBonus] = 3;
                    foreach (FoeUnit x in k.Foes)
                    {
                        x.Hp = x.MaxHp = 5000; x.Armor = rng.Next(8);
                        for (int i = 0; i < 4; i++) x.Marks[i] = rng.Next(4);
                        if (rng.Next(3) == 0) x.HitBy.Add(1);
                    }
                    FoeUnit f = k.Foes[rng.Next(k.Foes.Count)];
                    h.ShadowFoe = f.Id;   // en Ombre, le coup tombe sur l'ange désigné
                    if (rng.Next(4) == 0) f.ExposedBy = 1;
                    if (rng.Next(4) == 0) f.PreyOf = h.Class.Id == ArcanaContent.Chien ? 0 : -1;
                    var c = new CardInst { Def = d, Kept = rng.Next(3), Up = rng.Next(2) == 0 };
                    h.Hand.Add(c);
                    int at = h.Hand.Count - 1;
                    int first = d.Effects.FindIndex(e => e.Op == Op.Damage || e.Op == Op.Drain);
                    // ce que la carte compte en se jouant (cartes Muées, défaussées) ne se connaît pas d'avance ; un effet sous condition peut ne pas partir
                    Fx fx = d.Effects[first];
                    if (fx.Scale == Scale.Counted || fx.IfExhausted || fx.IfShadow || fx.IfFirst || !k.CanPlay(0, at, f.Id)) continue;
                    // une Armure ou un soin changé en dégâts par l'Ombre passe avant : son coup à lui est vérifié par les essais du Hibou
                    if (h.Shadow && d.Effects.Take(first).Any(e => e.Op == Op.Armor || e.Op == Op.Heal || e.Op == Op.Form)) continue;
                    int told = d.Text.Contains("{" + first + "}") ? k.ShownValue(h, c, first, true, f) : k.ShownEqual(h, c, first, f);
                    int from = k.Log.Count;
                    Assert.True(k.Play(0, at, f.Id));
                    ArcanaEvent hit = k.Log.Skip(from).FirstOrDefault(e => e.Kind == AEvent.Damaged && e.Actor == 0 && e.Target == f.Id && e.Vfx == (d.Vfx ?? d.Id));
                    if (hit == null) continue;
                    Match parry = Regex.Match(hit.Text, @"\((\d+) parés\)");
                    int fell = hit.Amount + (parry.Success ? int.Parse(parry.Groups[1].Value) : 0);
                    seen++;
                    if (told != k.Value(c, fx)) moved++;
                    if (fell != told) wrong.Add(d.Id + " contre " + f.Def.Id + " : écrit " + told + ", tombé " + fell);
                }
            Assert.True(wrong.Count == 0, wrong.Count + " sur " + seen + "\n" + string.Join("\n", wrong.Distinct().Take(40)));
            Assert.True(seen > 1000 && moved > 500, seen + " coups, " + moved + " chiffres changés");
        }

        [Fact]
        public void Une_carte_amelioree_n_a_jamais_un_chiffre_en_rouge()
        {
            foreach (ArcanaCard d in Cat.Cards.Values.Where(d => d.Kind != CardKind.Malediction))
                Assert.True(ArcanaText.ShrunkNumbers(ArcanaText.Describe(Cat, d), ArcanaText.Describe(Cat, d, true)).Count == 0, d.Id);
        }
    }
}
