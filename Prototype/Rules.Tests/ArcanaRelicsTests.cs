using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Reliques (coffre, insignes), événements aux fortes récompenses (Reliquaire, Offrande, Pari).
    public class ArcanaRelicsTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();

        private static ArcanaRun Run(ulong seed = 3, int possessed = -1)
        {
            var run = new ArcanaRun(Cat, new Rng(seed));
            run.AddPlayer(ArcanaContent.Crapaud); run.AddPlayer(ArcanaContent.Rat); run.AddPlayer(ArcanaContent.Hibou); run.AddPlayer(ArcanaContent.Serpent);
            if (possessed >= 0) run.SetPossessed(possessed);
            return run;
        }

        [Fact]
        public void Chaque_relique_a_un_texte_une_scene_et_un_effet()
        {
            Assert.True(Cat.Relics.Count >= 30);
            foreach (Relic r in Cat.Relics.Values)
            {
                Assert.False(string.IsNullOrWhiteSpace(r.Text), r.Id);
                Assert.False(string.IsNullOrWhiteSpace(r.Scene), r.Id);
                Assert.NotEmpty(r.Effects);
            }
            foreach (string cls in new[] { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent })
            {
                Assert.Equal(2, Cat.Relics.Values.Count(r => r.ClassId == cls && !r.Insigne));
                Assert.Equal(1, Cat.Relics.Values.Count(r => r.ClassId == cls && r.Insigne));
            }
        }

        [Fact]
        public void Le_coffre_donne_une_relique_par_joueur_et_jamais_deux_fois_la_meme()
        {
            for (ulong seed = 1; seed < 30; seed++)
            {
                ArcanaRun run = Run(seed);
                List<Relic> chest = run.OpenChest();
                Assert.Equal(4, chest.Count);
                Assert.Equal(4, chest.Select(r => r.Id).Distinct().Count());
                Assert.DoesNotContain(chest, r => r.Insigne);
                // Tout le monde demande la même : un seul l'obtient, les autres reçoivent autre chose (ou de l'or).
                string wanted = chest.First(r => r.ClassId == "").Id;
                var wishes = Enumerable.Range(0, 4).ToDictionary(i => i, i => wanted);
                List<ChestResult> res = run.ResolveChest(wishes);
                Assert.Equal(4, res.Count);
                Assert.Equal(1, res.Count(r => r.RelicId == wanted));
                Assert.Equal(3, res.Count(r => r.Lost));
                foreach (ChestResult r in res)
                {
                    if (r.RelicId == null) { Assert.True(r.Gold > 0); continue; }
                    Assert.Contains(r.RelicId, run.Party[r.Player].Relics);
                    Assert.True(Cat.Relics[r.RelicId].ClassId == "" || Cat.Relics[r.RelicId].ClassId == run.Party[r.Player].ClassId);
                }
                Assert.Equal(res.Count(r => r.RelicId != null), run.Party.SelectMany(p => p.Relics).Distinct().Count());
            }
        }

        [Fact]
        public void Les_reliques_agissent_en_combat_et_hors_combat()
        {
            ArcanaRun run = Run();
            Assert.True(run.GiveRelic(0, "dent_de_lait"));
            Assert.True(run.GiveRelic(0, "pierre_a_aiguiser"));
            Assert.False(run.GiveRelic(1, "pierre_a_aiguiser"));
            Assert.True(run.GiveRelic(1, "plume_tombee"));
            Assert.True(run.GiveRelic(1, "auriculaire"));
            int max = run.MaxHpOf(2);
            Assert.True(run.GiveRelic(2, "rotule"));
            Assert.Equal(max + 8, run.MaxHpOf(2));
            Assert.True(run.GiveRelic(3, "allumette_mouillee"));
            ArcanaCombat k = run.StartCombat("marge");
            Assert.Equal(8, k.Hero(0).Armor);
            Assert.Equal(3, k.Hero(0).Forge);
            Assert.Contains(k.Hero(0).Hand, c => c.Def.Id == "epee");
            Assert.Equal(Cat.Balance.Energy + 1, k.Hero(1).Energy);
            Assert.True(k.Hero(1).Hand.Count >= Cat.Balance.HandSize + 2);
            Assert.All(k.AliveFoes, f => Assert.True(f.Marks[(int)Suit.Baton] >= 2));
            Assert.Contains("dent_de_lait", k.ViewFor(3).Heroes[0].Relics);
            // Tour 2 : les effets de début de combat ne reviennent pas.
            foreach (FoeUnit f in k.Foes) f.Intent = new Move { Op = MoveOp.Armor, Amount = 0 };
            for (int i = 0; i < 4; i++) k.EndTurn(i);
            Assert.Equal(0, k.Hero(0).Armor);
            Assert.Equal(Cat.Balance.Energy, k.Hero(1).Energy);
        }

        [Fact]
        public void Les_reliques_de_l_hote_renforcent_Melchisedech_au_combat_final()
        {
            ArcanaRun a = Run(4, 1), b = Run(4, 1);
            b.GiveRelic(1, "dent_de_lait"); b.GiveRelic(1, "tibia");
            Assert.Equal(a.FinalLoadout().HpPercent + 2 * Cat.Balance.FinalRelicHpPercent * (Cat.Balance.FinalHostHpPercent.TryGetValue(ArcanaContent.Rat, out int h) ? h : 100) / 100,
                b.FinalLoadout().HpPercent, 1.0);
        }

        [Fact]
        public void Le_Reliquaire_ouvre_un_coffre_sauf_si_le_possede_designe_le_gache()
        {
            VoteEvent ev = Cat.Events["reliquaire"];
            // Un loyal est désigné : le coffre s'ouvre (sauf accident, écarté ici en cherchant une graine sans accident).
            ArcanaRun run = Run(7, 2);
            VoteSession v = run.OpenVote(ev);
            for (int i = 0; i < 4; i++) v.Cast(i, 0);
            Assert.False(v.SetSpoil(0, true));
            EventOutcome o = run.ResolveEvent(ev, v);
            if (!o.Spoiled) { Assert.NotNull(o.Chest); Assert.Equal(4, o.Chest.Count); Assert.Equal(-1, o.SpoiledBy); }
            // Le possédé est désigné et gâche : rien pour la table, 1 Dîme en moins pour lui, et personne ne le lit.
            run = Run(7, 2);
            run.Dime = 2;
            v = run.OpenVote(ev);
            for (int i = 0; i < 4; i++) v.Cast(i, 2);
            Assert.True(v.SetSpoil(2, true));
            o = run.ResolveEvent(ev, v);
            Assert.True(o.Spoiled);
            Assert.Null(o.Chest);
            Assert.Equal(2, o.SpoiledBy);
            Assert.Equal(1, run.Dime);
            Assert.DoesNotContain(o.Lines, l => l.Contains("possédé") || l.Contains("Dîme"));
            // Sans Dîme, il ne peut pas gâcher.
            run = Run(8, 2);
            run.Dime = 0;
            v = run.OpenVote(ev);
            for (int i = 0; i < 4; i++) v.Cast(i, 2);
            v.SetSpoil(2, true);
            o = run.ResolveEvent(ev, v);
            Assert.Equal(-1, o.SpoiledBy);
        }

        [Fact]
        public void L_Offrande_paie_selon_le_nombre_d_enveloppes_gardees()
        {
            VoteEvent ev = Cat.Events["offrande"];
            ArcanaRun run = Run(5, 3);
            foreach (HeroLoadout p in run.Party) p.Hp = 30;
            VoteSession v = run.OpenVote(ev);
            for (int i = 0; i < 4; i++) v.Cast(i, 0);
            EventOutcome o = run.ResolveEvent(ev, v);
            Assert.Equal(0, o.Kept);
            Assert.Equal(2, o.CardTier);
            Assert.All(run.Party, p => Assert.Equal(45, p.Hp));

            run = Run(5, 3);
            v = run.OpenVote(ev);
            for (int i = 0; i < 4; i++) v.Cast(i, i == 3 ? 1 : 0);
            int gold = run.Party[3].Gold;
            o = run.ResolveEvent(ev, v);
            Assert.Equal(1, o.Kept);
            Assert.Equal(-1, o.CardTier);
            Assert.Equal(3, o.SpoiledBy);
            Assert.Equal(gold + ev.KeepGold, run.Party[3].Gold);
            Assert.All(run.Party, p => Assert.Contains(p.Deck, c => c.Up));

            run = Run(5, 3);
            int gauge = run.DimeGauge;
            v = run.OpenVote(ev);
            for (int i = 0; i < 4; i++) v.Cast(i, i >= 2 ? 1 : 0);
            o = run.ResolveEvent(ev, v);
            Assert.Equal(2, o.Kept);
            Assert.Equal(gauge + 1, run.DimeGauge);
        }

        [Fact]
        public void Le_Pari_durcit_le_prochain_combat_et_paie_mieux()
        {
            VoteEvent ev = Cat.Events["pari"];
            ArcanaRun plain = Run(9), bet = Run(9);
            VoteSession v = bet.OpenVote(ev);
            for (int i = 0; i < 4; i++) v.Cast(i, i < 3 ? 0 : 1);
            EventOutcome o = bet.ResolveEvent(ev, v);
            Assert.True(o.Wagered && bet.Wager);
            ArcanaCombat a = plain.StartCombat("marge"), b = bet.StartCombat("marge");
            Assert.False(bet.Wager);
            Assert.True(b.Foes[0].MaxHp > a.Foes[0].MaxHp);
            foreach (FoeUnit f in b.Foes.ToList()) { f.Hp = 1; f.Armor = 0; }
            int guard = 0;
            while (!b.Over && guard++ < 40)
            {
                HeroUnit h = b.Hero(1);
                int i = h.Hand.FindIndex(c => c.Def.Kind == CardKind.Attaque && b.CanPlay(1, h.Hand.IndexOf(c), b.AliveFoes.First().Id));
                if (i >= 0) b.Play(1, i, b.AliveFoes.First().Id); else for (int p = 0; p < 4; p++) b.EndTurn(p);
            }
            Assert.True(b.Won);
            CombatReport rep = bet.AfterCombat(b);
            Assert.True(rep.WagerWon);
            Assert.Equal(1, bet.OfferTier);
            Assert.Equal(Cat.Balance.GoldPerFight + Cat.Balance.WagerGold, rep.Gold);
        }

        [Fact]
        public void Le_Guichet_explique_sa_regle_et_son_resultat()
        {
            VoteEvent ev = Cat.Events["guichet"];
            Assert.Contains("en secret", ev.Rules);
            Assert.Contains("2 fois", ev.Rules);
            ArcanaRun run = Run(2, 1);
            EventOutcome o = run.ResolveNaming(ev, new Dictionary<int, int> { { 0, 1 }, { 2, 1 }, { 3, -1 }, { 1, 0 } });
            Assert.Contains(o.Lines, l => l.Contains("dénoncé 2 fois"));
            // Rien de public ne dit si on a visé juste : seule la bourse secrète bouge, et le possédé seul le lit.
            Assert.DoesNotContain(o.Lines, l => l.Contains("C'était"));
            Assert.Equal(1, o.WhisperTo);
            Assert.Contains("perd 1 Dîme", o.Whisper);
        }
    }
}
