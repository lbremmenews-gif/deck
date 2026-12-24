using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Loïc, 24 décembre, sur le Hibou en Ombre : « Il faut qu'il fasse beaucoup plus de dommages. […] la contrepartie, c'est que ses coups sont
    /// aléatoires, mais que c'est marqué sur les monstres. »
    public class HibouOmbreTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();

        private static ArcanaCombat Fight(ulong seed, string enc = "marge")
        {
            var k = new ArcanaCombat(Cat, new Rng(seed));
            foreach (string c in new[] { ArcanaContent.Hibou, ArcanaContent.Rat, ArcanaContent.Crapaud }) k.AddHero(HeroLoadout.Starter(Cat, c));
            k.Start(enc);
            foreach (FoeUnit f in k.Foes) f.Hp = f.MaxHp = 5000;
            k.Hero(0).Energy = 50;
            return k;
        }

        private static CardInst Give(ArcanaCombat k, string id)
        {
            var c = new CardInst { Def = Cat.Cards[id] };
            k.Hero(0).Hand.Add(c);
            return c;
        }

        private static int At(ArcanaCombat k, CardInst c) => k.Hero(0).Hand.IndexOf(c);
        private static CardView See(ArcanaCombat k, CardInst c) => k.ViewFor(0).Heroes[0].Hand[At(k, c)];

        [Fact]
        public void Ses_Attaques_font_le_double_et_le_chiffre_s_ecrit_en_vert()
        {
            ArcanaCombat k = Fight(3);
            HeroUnit h = k.Hero(0);
            CardInst c = Give(k, "coup_d_aile");
            Assert.Equal(Aim.Enemy, See(k, c).Aim);
            Assert.Null(See(k, c).ShadowFull);
            k.Play(0, At(k, Give(k, "eclipse")), k.Foes[0].Id);
            CardView v = See(k, c);
            Assert.Equal(Aim.None, v.Aim);
            Assert.Equal("10 dégâts à l'ange désigné.", v.ShadowFull);
            Assert.Equal(new List<int> { 0 }, ArcanaText.GrownNumbers(v.ShadowBase, v.ShadowFull));
            FoeUnit f = k.Foe(v.FallsOn);
            int hp = f.Hp + f.Armor;
            Assert.True(k.Play(0, At(k, c)));
            Assert.Equal(hp - 10, f.Hp + f.Armor);
        }

        [Fact]
        public void Le_chiffre_compte_les_Entailles_de_l_ange_designe_et_passe_en_rouge_sous_sa_valeur()
        {
            ArcanaCombat k = Fight(3);
            HeroUnit h = k.Hero(0);
            h.Shadow = true;
            CardInst c = Give(k, "aile_repliee");
            k.Designated(h).Marks[(int)Suit.Epee] = 4;
            Assert.Equal("19 dégâts à l'ange désigné.", See(k, c).ShadowFull);
            h.Force = 3;
            Assert.Equal("22 dégâts à l'ange désigné.", See(k, c).ShadowFull);
            h.Force = -17;
            CardView low = See(k, c);
            Assert.Equal("2 dégâts à l'ange désigné.", low.ShadowFull);
            Assert.Equal(new List<int> { 0 }, ArcanaText.ShrunkNumbers(low.ShadowBase, low.ShadowFull));
        }

        /// Toute la table voit la marque ; elle bouge après chaque carte qui a frappé, pas après les autres, et finit par toucher tout le monde.
        [Fact]
        public void L_ange_designe_est_marque_d_avance_et_change_au_hasard_apres_chaque_coup()
        {
            ArcanaCombat k = Fight(8);
            HeroUnit h = k.Hero(0);
            Assert.All(k.ViewFor(1).Foes, f => Assert.Equal(-1, f.ShadowBy));   // en Lumière, rien
            k.Play(0, At(k, Give(k, "eclipse")), k.Foes[0].Id);
            var struck = new Dictionary<int, int>();
            for (int n = 0; n < 40; n++)
            {
                FoeView told = k.ViewFor(1).Foes.Single(f => f.ShadowBy == 0);
                Assert.Equal("designe", told.Statuses[0].Id);
                int other = k.Hero(0).ShadowFoe;
                k.Play(0, At(k, Give(k, "confiance")), 1);   // ne frappe personne : la marque ne bouge pas
                Assert.Equal(other, h.ShadowFoe);
                h.Energy = 50;
                Dictionary<int, int> before = k.Foes.ToDictionary(f => f.Id, f => f.Hp + f.Armor);
                Assert.True(k.Play(0, At(k, Give(k, n % 2 == 0 ? "aile_repliee" : "coup_d_aile"))));
                Assert.Equal(new[] { told.Id }, k.Foes.Where(f => f.Hp + f.Armor < before[f.Id]).Select(f => f.Id));
                struck[told.Id] = (struck.TryGetValue(told.Id, out int q) ? q : 0) + 1;
            }
            Assert.True(k.Foes.Count > 1);
            Assert.Equal(k.Foes.Count, struck.Count);
        }

        [Fact]
        public void Si_l_ange_designe_tombe_l_Ombre_en_designe_un_autre()
        {
            ArcanaCombat k = Fight(5);
            HeroUnit h = k.Hero(0);
            h.Shadow = true;
            FoeUnit f = k.Designated(h);
            f.Hp = 1; f.Armor = 0;
            Assert.True(k.Play(0, At(k, Give(k, "aile_repliee"))));
            Assert.False(f.Alive);
            Assert.NotNull(k.Designated(h));
            Assert.NotEqual(f.Id, k.Designated(h).Id);
        }

        /// Mèche Noire passe en Ombre et frappe aussitôt : le Hibou voit déjà qui, les autres non.
        [Fact]
        public void En_Lumiere_la_marque_ne_se_montre_qu_au_Hibou_qui_tient_une_carte_qui_va_frapper()
        {
            ArcanaCombat k = Fight(5);
            HeroUnit h = k.Hero(0);
            h.Hand.Clear();
            Give(k, "aile_repliee");
            Assert.All(k.ViewFor(0).Foes, f => Assert.Equal(-1, f.ShadowBy));
            CardInst c = Give(k, "meche_noire");
            FoeView told = k.ViewFor(0).Foes.Single(f => f.ShadowBy == 0);
            Assert.All(k.ViewFor(1).Foes, f => Assert.Equal(-1, f.ShadowBy));
            Assert.Null(See(k, c).ShadowBase);   // 24 est son chiffre normal : ni vert ni rouge
            FoeUnit t = k.Foe(told.Id);
            int hp = t.Hp + t.Armor;
            Assert.True(k.Play(0, At(k, c)));
            Assert.Equal(hp - 24, t.Hp + t.Armor);
        }

        /// Une Attaque qui pose aussi une Marque, et une carte de Marques seules : la première va à l'ange désigné, la seconde se vise encore.
        [Fact]
        public void Ce_qui_ne_frappe_pas_se_vise_toujours()
        {
            ArcanaCombat k = Fight(5);
            HeroUnit h = k.Hero(0);
            h.Shadow = true;
            Assert.Equal(Aim.Enemy, See(k, Give(k, "cire_de_confession")).Aim);
            Assert.Equal(Aim.Ally, See(k, Give(k, "aube")).Aim);
            CardInst c = Give(k, "confession");
            FoeUnit f = k.Designated(h);
            Assert.True(k.Play(0, At(k, c)));
            Assert.Equal(2, f.Marks[(int)Suit.Coupe]);
        }

        /// Toutes les cartes du Hibou, contre tous les combats : chaque coup d'Ombre fait ce que la carte écrivait, sur l'ange annoncé.
        [Fact]
        public void Le_chiffre_ecrit_en_Ombre_est_celui_qui_tombe()
        {
            var rng = new Random(24);
            string[] fights = Cat.Encounters.Values.Where(e => e.Chapter > 0).Select(e => e.Id).ToArray();
            var wrong = new List<string>();
            int seen = 0;
            foreach (ArcanaCard d in Cat.Cards.Values.Where(c => c.ClassId == ArcanaContent.Hibou && c.Kind != CardKind.Pouvoir && !c.Unplayable))
                for (int round = 0; round < 30; round++)
                {
                    ArcanaCombat k = Fight((ulong)(round + 1), fights[rng.Next(fights.Length)]);
                    HeroUnit h = k.Hero(0);
                    h.Shadow = rng.Next(4) > 0; h.Force = rng.Next(4);
                    if (rng.Next(4) == 0) h.Powers[PassiveKind.ShadowAoe] = 1;
                    foreach (FoeUnit x in k.Foes) { x.Armor = rng.Next(8); for (int i = 0; i < 4; i++) x.Marks[i] = rng.Next(4); }
                    var c = new CardInst { Def = d, Kept = rng.Next(3), Up = rng.Next(2) == 0 };
                    h.Hand.Add(c);
                    CardView v = See(k, c);
                    if (v.ShadowFull == null) continue;
                    Assert.DoesNotContain("{", v.ShadowFull);
                    Assert.DoesNotContain("la cible", v.ShadowFull);
                    // une carte dont le chiffre dépend de ce qu'elle compte en se jouant ne le connaît pas d'avance
                    if (d.Effects.Any(e => e.Scale == Scale.Counted)) continue;
                    // le premier coup : les suivants peuvent changer l'ange (Marques posées, règle qui réagit)
                    int first = d.Effects.FindIndex(e => (e.Op == Op.Damage || e.Op == Op.Armor || e.Op == Op.Heal) && ArcanaCombat.ShadowAt(h, c, d.Effects.IndexOf(e)));
                    if (first < 0 || d.Effects[first].Scale == Scale.DoubleIfMarked || d.Effects[first].IfShadow) continue;
                    Match told = Regex.Match(v.ShadowFull, @"(\d+) dégâts à (l'ange désigné|TOUS les anges)");
                    if (!told.Success) continue;
                    int from = k.Log.Count;
                    if (!k.Play(0, At(k, c), v.Aim == Aim.None ? -1 : 1)) continue;
                    ArcanaEvent hit = k.Log.Skip(from).FirstOrDefault(e => e.Kind == AEvent.Damaged && e.Actor == 0 && e.Target >= ArcanaCombat.FoeIdBase);
                    if (hit == null) { wrong.Add(d.Id + " n'a frappé personne"); continue; }
                    seen++;
                    if (v.FallsOn >= 0)
                    {
                        Match parry = Regex.Match(hit.Text, @"\((\d+) parés\)");
                        int fell = hit.Amount + (parry.Success ? int.Parse(parry.Groups[1].Value) : 0);
                        if (hit.Target != v.FallsOn || fell != int.Parse(told.Groups[1].Value)) wrong.Add(d.Id + " : écrit « " + v.ShadowFull + " » sur " + v.FallsOn + ", tombé " + fell + " sur " + hit.Target);
                    }
                }
            Assert.True(wrong.Count == 0, wrong.Count + " sur " + seen + "\n" + string.Join("\n", wrong.Distinct().Take(30)));
            Assert.True(seen > 400, seen + " coups");
        }

        [Fact]
        public void Chaque_carte_que_l_Ombre_change_a_son_image_d_Ombre()
        {
            string root = AppContext.BaseDirectory;
            while (root != null && !System.IO.Directory.Exists(System.IO.Path.Combine(root, "Unity"))) root = System.IO.Path.GetDirectoryName(root);
            Assert.NotNull(root);
            var missing = new List<string>();
            foreach (ArcanaCard d in Cat.Cards.Values)
            {
                if (d.ClassId != ArcanaContent.Hibou && d.Rarity != Rarity.Atout) continue;
                ArcanaCombat k = Fight(3);
                k.Play(0, At(k, Give(k, "eclipse")), k.Foes[0].Id);
                if (See(k, Give(k, d.Id)).ShadowFull == null) continue;
                if (!System.IO.File.Exists(System.IO.Path.Combine(root, "Unity", "Assets", "_Project", "Resources", "CardArt", d.Id + "_ombre.png"))) missing.Add(d.Id);
            }
            Assert.True(missing.Count == 0, "sans image d'Ombre : " + string.Join(", ", missing));
        }

        /// Son portrait change aussi (CombatScreen.OwlShadow.cs) : une planche d'Ombre par tenue qu'il peut porter en combat.
        [Fact]
        public void Chaque_tenue_du_Hibou_a_son_portrait_d_Ombre()
        {
            string root = AppContext.BaseDirectory;
            while (root != null && !System.IO.Directory.Exists(System.IO.Path.Combine(root, "Unity"))) root = System.IO.Path.GetDirectoryName(root);
            Assert.NotNull(root);
            string res = System.IO.Path.Combine(root, "Unity", "Assets", "_Project", "Resources");
            foreach (string outfit in new[] { "", "_fez", "_bicorne", "_robot0", "_robot2", "_robot3" })
                Assert.True(System.IO.File.Exists(System.IO.Path.Combine(res, "CardFlips", "flip_hibou" + outfit + "_ombre.png")), "sans portrait d'Ombre : flip_hibou" + outfit);
        }

        [Fact]
        public void L_ange_designe_a_sa_bulle_et_sa_pastille()
        {
            Assert.Contains(Deck.Rules.Flow.FlowGlossary.For("10 dégâts à l'ange désigné."), w => w.name == "Ange désigné");
            ArcanaCombat k = Fight(3);
            k.Play(0, At(k, Give(k, "eclipse")), k.Foes[0].Id);
            FoeView f = k.ViewFor(1).Foes.Single(x => x.ShadowBy == 0);
            Assert.Equal("designe", f.Statuses[0].Id);
        }
    }
}
