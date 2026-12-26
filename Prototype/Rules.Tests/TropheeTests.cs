using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Le trophée de la Révélation (demande de Loïc du 11 décembre 2026 : « quand le traître qui se dévoile perd, il faut que les gentils
    /// aient un gros bonus, une relique très rare spéciale qu'on peut avoir que de cette manière ») : « Le Diable par la Queue ».
    /// La fin de la Révélation elle-même (qui le reçoit, ce que lit la table) est dans GridFlowTests.
    public class TropheeTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();
        private static readonly string[] Four = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        private static ArcanaRun Run(ulong seed = 3, int possessed = -1)
        {
            var run = new ArcanaRun(Cat, new Rng(seed));
            foreach (string c in Four) run.AddPlayer(c);
            if (possessed >= 0) run.SetPossessed(possessed);
            return run;
        }

        [Fact]
        public void Le_trophee_existe_il_est_seul_de_son_espece_et_il_est_le_plus_fort()
        {
            Relic t = Cat.Relics[ArcanaRelics.TrophyId];
            Assert.True(t.Trophy);
            Assert.Equal(1, Cat.Relics.Values.Count(r => r.Trophy));
            Assert.False(t.Insigne); Assert.False(t.Louche); Assert.False(t.Ordinary);
            Assert.Equal("", t.ClassId);                               // pour tous les héros : le même bout de queue pour chacun
            Assert.Equal("Le Diable par la Queue", t.Name);
            Assert.Equal("+1 énergie à chaque tour.", t.Text);
            Assert.False(string.IsNullOrWhiteSpace(t.How));            // la Collection dit comment on le gagne
            Assert.False(string.IsNullOrWhiteSpace(t.Scene));
            // une énergie de plus à chaque tour, sans contrepartie : aucune autre relique ne le fait
            Assert.Equal(1, t.Effects.Count);
            Assert.Equal(RelicKind.TurnEnergy, t.Effects[0].Kind); Assert.Equal(1, t.Effects[0].Amount); Assert.True(t.Effects[0].Every <= 1);
            foreach (Relic r in Cat.Relics.Values.Where(r => !r.Trophy && r.Effects.Any(e => e.Kind == RelicKind.TurnEnergy && e.Every <= 1)))
                Assert.True(r.Effects.Count > 1, r.Id + " donnerait la même chose que le trophée");
            Assert.True(t.Note > Cat.Relics.Values.Where(r => !r.Trophy).Max(r => r.Note));
        }

        [Fact]
        public void Aucun_coffre_ne_donne_le_trophee_meme_quand_tout_le_reste_est_deja_porte()
        {
            for (ulong seed = 1; seed <= 120; seed++)
            {
                ArcanaRun run = Run(seed);
                Assert.DoesNotContain(run.OpenChest(), r => r.Trophy);
                run.ResolveChest(null);
                Assert.All(run.Party, l => Assert.DoesNotContain(ArcanaRelics.TrophyId, l.Relics));
            }
            // tard dans une longue partie : toutes les reliques ordinaires sont portées, le coffre racle les fonds de tiroir
            ArcanaRun late = Run(9);
            foreach (Relic r in Cat.Relics.Values.Where(r => r.Ordinary))
                for (int i = 0; i < 4; i++) if (late.GiveRelic(i, r.Id)) break;
            for (int n = 0; n < 40; n++)
            {
                Assert.DoesNotContain(late.OpenChest(), r => r.Trophy);
                late.ResolveChest(null);
            }
            Assert.All(late.Party, l => Assert.DoesNotContain(ArcanaRelics.TrophyId, l.Relics));
        }

        [Fact]
        public void Aucun_choix_d_insigne_ne_propose_le_trophee()
        {
            for (ulong seed = 1; seed <= 60; seed++)
            {
                ArcanaRun run = Run(seed);
                for (int p = 0; p < 4; p++) Assert.DoesNotContain(run.InsigneOffers(p), r => r.Trophy);
                // plus aucun insigne à prendre : le choix est complété par des reliques ordinaires, jamais par le trophée
                foreach (Relic r in Cat.Relics.Values.Where(r => r.Insigne)) run.GiveRelic(0, r.Id);
                for (int n = 0; n < 10; n++) Assert.DoesNotContain(run.InsigneOffers(0), r => r.Trophy);
            }
        }

        [Fact]
        public void Ni_le_Bagage_ni_le_Jugement_ne_donnent_le_trophee()
        {
            for (ulong seed = 1; seed <= 150; seed++)
            {
                ArcanaRun run = Run(seed, possessed: 2);
                for (int p = 0; p < 4; p++) Assert.DoesNotContain(run.BagOffers(p), o => o.RelicId == ArcanaRelics.TrophyId);
                // le Jugement démasque le possédé : chacun des autres reçoit une relique ordinaire
                VoteEvent ev = Cat.Events["jugement"];
                VoteSession v = run.OpenVote(ev);
                for (int i = 0; i < 4; i++) Assert.True(v.Cast(i, 2));
                EventOutcome o = run.ResolveEvent(ev, v);
                Assert.True(o.Judged);
                Assert.DoesNotContain(ArcanaRelics.TrophyId, o.JudgeRelics.Values);
                Assert.All(run.Party, l => Assert.DoesNotContain(ArcanaRelics.TrophyId, l.Relics));
            }
        }

        [Fact]
        public void Chaque_vainqueur_en_garde_un_bout_le_vaincu_n_a_rien()
        {
            ArcanaRun run = Run();
            List<int> got = run.GiveTrophy(2);
            Assert.Equal(new[] { 0, 1, 3 }, got);
            for (int i = 0; i < 4; i++) Assert.Equal(i != 2, run.Party[i].Relics.Contains(ArcanaRelics.TrophyId));
            // un seul bout par héros : il ne se donne pas deux fois
            Assert.Empty(run.GiveTrophy(2));
            Assert.All(run.Party, l => Assert.True(l.Relics.Count(id => id == ArcanaRelics.TrophyId) <= 1));
            // à trois joueurs : deux vainqueurs
            var three = new ArcanaRun(Cat, new Rng(5));
            for (int i = 0; i < 3; i++) three.AddPlayer(Four[i]);
            Assert.Equal(new[] { 1, 2 }, three.GiveTrophy(0));
        }

        [Fact]
        public void Le_trophee_donne_une_energie_de_plus_a_chaque_tour()
        {
            ArcanaRun run = Run();
            run.GiveTrophy(3);
            ArcanaCombat k = run.StartCombat("marge");
            foreach (FoeUnit f in k.Foes) { f.MaxHp = 9999; f.Hp = 9999; }
            for (int round = 1; round <= 4; round++)
            {
                Assert.Equal(round, k.Round);
                for (int i = 0; i < 3; i++) Assert.Equal(Cat.Balance.Energy + 1, k.Hero(i).Energy);
                // l'écran : « 4/4 » en début de tour, puis « 0/4 » une fois tout dépensé (et pas « 0/3 », retour de Loïc du 18 décembre)
                Assert.Equal(Cat.Balance.Energy + 1, k.ViewFor(0).EnergyMax);
                Assert.Equal(Cat.Balance.Energy, k.ViewFor(3).EnergyMax);
                Assert.Equal(Cat.Balance.Energy, k.Hero(3).Energy);     // le vaincu n'a rien
                foreach (FoeUnit f in k.Foes) f.Intent = new Move { Op = MoveOp.Armor, Amount = 0 };
                for (int i = 0; i < 4; i++) k.EndTurn(i);
            }
            Assert.Contains(ArcanaRelics.TrophyId, k.ViewFor(3).Heroes[0].Relics);   // public, comme toute relique
        }

        [Fact]
        public void Le_trophee_d_un_nouvel_hote_compte_comme_n_importe_quelle_relique()
        {
            // Si Melchisédech entre ensuite dans un vainqueur, son bout de queue rentre au Paradis avec lui, ni plus ni moins qu'une autre relique.
            ArcanaRun a = Run(4, 1), b = Run(4, 1), c = Run(4, 1);
            b.GiveRelic(1, "dent_de_lait");
            c.GiveTrophy(0);
            Assert.Contains(ArcanaRelics.TrophyId, c.Party[1].Relics);
            Assert.Equal(b.FinalLoadout().HpPercent, c.FinalLoadout().HpPercent);
            Assert.True(c.FinalLoadout().HpPercent > a.FinalLoadout().HpPercent);
        }

        [Fact]
        public void La_Collection_le_montre_a_part_avec_la_facon_de_le_gagner()
        {
            CodexV c = ArcanaGame.CodexOf();
            Assert.Equal(Cat.Relics.Count, c.relics.Count);
            RelicV last = c.relics[c.relics.Count - 1];
            Assert.Equal(ArcanaRelics.TrophyId, last.id);              // rangé en dernier, après les insignes
            Assert.True(last.trophy);
            Assert.Contains("possédé", last.how);
            Assert.Equal(1, c.relics.Count(r => r.trophy));
            Assert.All(c.relics.Where(r => !r.trophy), r => Assert.Equal("", r.how));
        }
    }
}
