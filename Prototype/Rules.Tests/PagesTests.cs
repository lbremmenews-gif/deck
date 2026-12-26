using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// « Les Pages du Livre » (demande de Loïc du 20 décembre 2026 : de nouvelles cartes, reliques et événements « qui se débloquent à chaque
    /// partie qu'on gagne, comme le fait Slay the Spire 2 »). Une page par victoire de son camp ; une page fermée n'existe pas dans la partie.
    public class PagesTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();
        private static readonly string[] Four = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        private static ArcanaGame Play(ulong seed, int pages, string[] classes = null)
        {
            FlowOptions opt = FlowOptions.GrandMap();
            opt.Live = false;   // sans les mini-jeux (MiniJeuxTests) : ce sont les événements du catalogue qu'on regarde ici
            opt.Pages = pages;
            opt.Prison = false;   // elle prend la place d'un mystère : ici, on compte les événements des pages
            var g = new ArcanaGame(Deck.FlowTests.FlowTests.SoftBlows(), seed, opt);
            foreach (string c in classes ?? Four) g.AddPlayer(c);
            g.Start(); g.AutoBags();
            var rng = new Rng(seed * 7919 + 1);
            int guard = 0;
            while (g.Phase != FlowPhase.Over && guard++ < 60000)
                for (int seat = 0; seat < 4 && g.Phase != FlowPhase.Over; seat++)
                {
                    if (g.BotStep(seat, rng)) continue;
                    FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
                    if (it == null) continue;
                    bool ok = g.Apply(it);
                    if (!ok && g.Phase == FlowPhase.Combat) g.Apply(FlowIntent.Of(seat, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
                    if (!ok && g.Phase == FlowPhase.Hotel) g.Apply(FlowIntent.Of(seat, IntentKind.HotelReady));
                }
            return g;
        }

        private static ArcanaRun Run(int pages, ulong seed = 3, params string[] classes)
        {
            var run = new ArcanaRun(Cat, new Rng(seed)) { Pages = pages };
            foreach (string c in classes.Length > 0 ? classes : Four) run.AddPlayer(c);
            return run;
        }

        [Fact]
        public void Douze_pages_dans_l_ordre_et_chacune_ouvre_ce_qu_elle_dit()
        {
            Assert.Equal(12, ArcanaPages.Count);
            for (int n = 1; n <= ArcanaPages.Count; n++)
            {
                PageDef p = ArcanaPages.Page(n);
                Assert.Equal(n, p.Number);
                Assert.False(string.IsNullOrWhiteSpace(p.Title));
                Assert.InRange(p.Lore.Length, 20, 110);
                foreach (string mot in new[] { "humain", "homme", "femme", "gens", "Dieu" })
                    Assert.DoesNotContain(mot, p.Lore + " " + p.Title, System.StringComparison.OrdinalIgnoreCase);
                switch (p.Kind)
                {
                    case PageKind.Cartes:
                        Assert.Equal(3, p.Items.Count);
                        Assert.All(p.Items, id => { Assert.Equal(n, Cat.Cards[id].Page); Assert.Equal(p.ClassId, Cat.Cards[id].ClassId); });
                        // une Commune, une Peu commune, une Rare : la première se voit vite, la dernière se mérite
                        Assert.Equal(new[] { Rarity.Commune, Rarity.PeuCommune, Rarity.Rare }, p.Items.Select(id => Cat.Cards[id].Rarity).ToArray());
                        // un souvenir par style du héros
                        Assert.Equal(3, p.Items.Select(id => Cat.Cards[id].Archetype).Distinct().Count());
                        break;
                    case PageKind.Reliques:
                        Assert.Equal(3, p.Items.Count);
                        Assert.All(p.Items, id => Assert.Equal(n, Cat.Relics[id].Page));
                        break;
                    case PageKind.Evenements:
                        Assert.Equal(2, p.Items.Count);
                        Assert.All(p.Items, id => Assert.Equal(n, Cat.Events[id].Page));
                        break;
                }
            }
            // les six héros ont leur page, et les trois genres alternent : une victoire ne donne jamais deux fois la même chose de suite
            Assert.Equal(ArcanaContent.AllClasses.OrderBy(c => c), ArcanaPages.All.Where(p => p.Kind == PageKind.Cartes).Select(p => p.ClassId).OrderBy(c => c));
            for (int n = 2; n <= ArcanaPages.Count; n++) Assert.NotEqual(ArcanaPages.Page(n - 1).Kind, ArcanaPages.Page(n).Kind);
            // rien d'autre dans le catalogue ne porte un numéro de page
            Assert.Equal(18, Cat.Cards.Values.Count(d => d.Page > 0));
            Assert.Equal(9, Cat.Relics.Values.Count(r => r.Page > 0));
            Assert.Equal(6, Cat.Events.Values.Count(e => e.Page > 0));
            Assert.Equal("XII", ArcanaPages.Roman(12));
        }

        [Fact]
        public void Les_cartes_des_pages_restent_hors_du_butin_de_base()
        {
            foreach (HeroClass h in Cat.Classes.Values)
            {
                Assert.DoesNotContain(h.Loot, id => Cat.Cards[id].Page > 0);
                Assert.All(h.PageLoot, id => Assert.True(Cat.Cards[id].Page > 0 && Cat.Cards[id].ClassId == h.Id, id));
            }
            ArcanaRun closed = Run(0), open = Run(ArcanaPages.Count);
            foreach (HeroClass h in Cat.Classes.Values)
            {
                Assert.Equal(h.Loot, closed.LootOf(h));
                Assert.Equal(h.Loot.Count + h.PageLoot.Count, open.LootOf(h).Count);
            }
            // à moitié ouvert : les cartes des pages 1 à 6 seulement (Crapaud, Rat, Hibou), pas celles du Serpent (page 7)
            ArcanaRun half = Run(6);
            Assert.Contains("croassement", half.LootOf(Cat.Classes[ArcanaContent.Crapaud]));
            Assert.DoesNotContain("encensoir", half.LootOf(Cat.Classes[ArcanaContent.Serpent]));
        }

        [Fact]
        public void Une_relique_d_une_page_fermee_ne_sort_d_aucun_coffre()
        {
            for (ulong seed = 1; seed < 60; seed++)
            {
                ArcanaRun run = Run(0, seed);
                for (int k = 0; k < 6; k++)
                {
                    List<Relic> chest = run.OpenChest();
                    Assert.DoesNotContain(chest, r => r.Page > 0);
                    run.ResolveChest(new Dictionary<int, string>());
                }
                for (int i = 0; i < 4; i++) Assert.DoesNotContain(run.InsigneOffers(i), r => r.Page > 0);
            }
            ArcanaRun closed = Run(0);
            Assert.False(closed.GiveRelic(0, "alliance"));
            Assert.False(closed.CanUse(0, Cat.Relics["de_a_coudre"]));
            ArcanaRun open = Run(ArcanaPages.Count);
            Assert.True(open.GiveRelic(0, "alliance"));
            // les reliques ouvertes finissent par sortir des coffres
            var seen = new HashSet<string>();
            for (ulong seed = 1; seed < 80; seed++)
            {
                ArcanaRun run = Run(ArcanaPages.Count, seed);
                foreach (Relic r in run.OpenChest()) seen.Add(r.Id);
            }
            Assert.Contains("de_a_coudre", seen);
            Assert.Contains("boite_a_musique", seen);
        }

        [Fact]
        public void Un_evenement_d_une_page_fermee_n_est_jamais_propose()
        {
            ArcanaRun closed = Run(0), open = Run(ArcanaPages.Count);
            foreach (VoteEvent ev in Cat.Events.Values.Where(e => e.Page > 0))
            {
                Assert.False(closed.CanOffer(ev), ev.Id);
                Assert.True(open.CanOffer(ev), ev.Id);
            }
        }

        /// Un lieu (« lieu_boite ») se retient comme un récit, pour ne pas revenir de sitôt, mais il n'est écrit sur aucune page.
        private static bool OnAPage(string id) => Cat.Events.TryGetValue(id, out VoteEvent ev) && ev.Page > 0;

        [Fact]
        public void Pages_fermees_une_partie_entiere_ne_croise_rien_de_ce_qui_est_ecrit_dessus()
        {
            for (ulong seed = 700; seed < 706; seed++)
            {
                ArcanaGame g = Play(seed, 0);
                Assert.Equal(FlowPhase.Over, g.Phase);
                foreach (HeroLoadout l in g.Run.Party)
                {
                    Assert.DoesNotContain(l.Deck, c => c.Def.Page > 0);
                    Assert.DoesNotContain(l.Relics, id => Cat.Relics[id].Page > 0);
                }
                Assert.DoesNotContain(g.EventsShown, OnAPage);
            }
        }

        [Fact]
        public void Pages_ouvertes_on_croise_les_nouvelles_cartes_et_les_nouveaux_evenements()
        {
            var cards = new HashSet<string>(); var events = new HashSet<string>();
            for (ulong seed = 720; seed < 730; seed++)
            {
                ArcanaGame g = Play(seed, ArcanaPages.Count);
                Assert.Equal(FlowPhase.Over, g.Phase);
                Assert.Equal(ArcanaPages.Count, g.Run.Pages);
                foreach (HeroLoadout l in g.Run.Party) foreach (CardInst c in l.Deck) if (c.Def.Page > 0) cards.Add(c.Def.Id);
                events.UnionWith(g.EventsShown.Where(OnAPage));
            }
            Assert.True(cards.Count >= 4, "cartes des pages prises : " + string.Join(", ", cards));
            Assert.True(events.Count >= 3, "événements des pages vus : " + string.Join(", ", events));
        }

        [Fact]
        public void Seul_le_camp_qui_gagne_recoit_une_page()
        {
            // la table gagne : tous sauf le possédé
            Assert.True(ArcanaPages.Won(RunOutcome.Table, 2, 0));
            Assert.False(ArcanaPages.Won(RunOutcome.Table, 2, 2));
            // sans possédé (essais), toute la table
            Assert.True(ArcanaPages.Won(RunOutcome.Table, -1, 3));
            // Melchisédech gagne : le possédé seul
            Assert.True(ArcanaPages.Won(RunOutcome.Possessed, 2, 2));
            Assert.False(ArcanaPages.Won(RunOutcome.Possessed, 2, 1));
            Assert.False(ArcanaPages.Won(RunOutcome.None, 2, 1));
            Assert.False(ArcanaPages.Won(RunOutcome.Table, 2, -1));
            // le profil : un nombre, une page de plus par victoire, jamais au-delà de la dernière
            Assert.Equal(0, ArcanaPages.Parse(null));
            Assert.Equal(0, ArcanaPages.Parse("n'importe quoi"));
            Assert.Equal(4, ArcanaPages.Parse(" 4\n"));
            Assert.Equal(ArcanaPages.Count, ArcanaPages.Parse("99"));
            Assert.Equal("7", ArcanaPages.Format(7));
            Assert.Equal(5, ArcanaPages.After(4, true));
            Assert.Equal(4, ArcanaPages.After(4, false));
            Assert.Equal(ArcanaPages.Count, ArcanaPages.After(ArcanaPages.Count, true));
        }

        [Fact]
        public void L_ecran_de_fin_dit_a_chacun_s_il_a_gagne_une_page_et_un_morceau_de_carte()
        {
            ArcanaGame g = Play(733, 3);
            Assert.Equal(FlowPhase.Over, g.Phase);
            int poss = g.Run.Possessed;
            for (int seat = 0; seat < 4; seat++)
            {
                OverV o = g.ViewFor(seat).over;
                Assert.Equal(3, o.pagesOpen);
                Assert.Equal(ArcanaPages.Won(g.Run.Outcome, poss, seat), o.pageWon);
                Assert.Equal(Unlocks.Earned(g.Run.Outcome, poss, seat) ?? "", o.piece);   // et un morceau de carte (NewHeroesTests)
            }
            Assert.Equal(g.Run.Outcome == RunOutcome.Table ? (poss >= 0 ? 3 : 4) : 1, Enumerable.Range(0, 4).Count(s => g.ViewFor(s).over.pageWon));
        }

        [Fact]
        public void La_page_se_lit_toute_seule_pour_l_ecran()
        {
            for (int n = 1; n <= ArcanaPages.Count; n++)
            {
                PageV v = ArcanaGame.PageOf(n);
                PageDef p = ArcanaPages.Page(n);
                Assert.Equal(n, v.number);
                Assert.Equal(ArcanaPages.Roman(n), v.roman);
                Assert.Equal(p.Title, v.title);
                Assert.Equal(p.Lore, v.lore);
                Assert.Equal(p.Items.Count, v.cards.Count + v.relics.Count + v.events.Count);
                Assert.All(v.cards, c => { Assert.Equal(n, c.page); Assert.False(string.IsNullOrWhiteSpace(c.text)); Assert.False(string.IsNullOrWhiteSpace(c.upText)); });
                Assert.All(v.relics, r => Assert.Equal(n, r.page));
                Assert.All(v.events, e => { Assert.False(string.IsNullOrWhiteSpace(e.name)); Assert.False(string.IsNullOrWhiteSpace(e.text)); });
            }
            Assert.Null(ArcanaGame.PageOf(0));
            Assert.Null(ArcanaGame.PageOf(ArcanaPages.Count + 1));
            // la Collection donne le numéro de page de chaque carte et de chaque relique
            CodexV codex = ArcanaGame.CodexOf(Cat);
            Assert.Equal(18, codex.classes.SelectMany(c => c.cards).Count(c => c.page > 0));
            Assert.Equal(9, codex.relics.Count(r => r.page > 0));
        }

        // ---------- Ce que font les nouveautés ----------

        [Fact]
        public void Les_reliques_des_pages_agissent()
        {
            string[] six = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Poisson, ArcanaContent.Chien };
            ArcanaRun plain = Run(ArcanaPages.Count, 5, six), run = Run(ArcanaPages.Count, 5, six);
            Assert.True(run.GiveRelic(0, "parapluie"));
            Assert.True(run.GiveRelic(3, "medaille"));
            Assert.False(run.GiveRelic(0, "medaille"));   // le Chien seulement
            Assert.True(run.GiveRelic(1, "couteau_a_pain"));
            ArcanaCombat a = plain.StartCombat("marge"), k = run.StartCombat("marge");
            Assert.Equal(a.Hero(0).Slip + 1, k.Hero(0).Slip);
            Assert.Equal(a.Hero(3).Fang + 2, k.Hero(3).Fang);
            Assert.Equal(a.Hero(1).Force + 2, k.Hero(1).Force);
            // le Couteau à Pain coupe dans le mauvais pain : un seul allié perd 4 PV, jamais celui qui le porte
            Assert.Equal(a.Hero(1).Hp, k.Hero(1).Hp);
            int[] lost = Enumerable.Range(0, 4).Where(i => i != 1).Select(i => a.Hero(i).Hp - k.Hero(i).Hp).ToArray();
            Assert.Equal(1, lost.Count(x => x > 0));
            Assert.Equal(4, lost.Sum());
            // ça ne revient pas au deuxième tour
            foreach (FoeUnit f in k.Foes) f.Intent = new Move { Op = MoveOp.Armor, Amount = 0 };
            int[] hp = Enumerable.Range(0, 4).Select(i => k.Hero(i).Hp).ToArray();
            for (int i = 0; i < 4; i++) k.EndTurn(i);
            Assert.Equal(hp, Enumerable.Range(0, 4).Select(i => k.Hero(i).Hp).ToArray());
        }

        [Fact]
        public void Le_couteau_a_pain_ne_tue_jamais()
        {
            ArcanaRun run = Run(ArcanaPages.Count, 9);
            Assert.True(run.GiveRelic(0, "couteau_a_pain"));
            for (int i = 1; i < 4; i++) run.Party[i].Hp = 2;
            ArcanaCombat k = run.StartCombat("marge");
            Assert.All(Enumerable.Range(1, 3), i => Assert.True(k.Hero(i).Alive && k.Hero(i).Hp >= 1));
            Assert.Equal(1, Enumerable.Range(1, 3).Count(i => k.Hero(i).Hp == 1));
        }

        [Fact]
        public void L_alliance_fait_piocher_toute_la_table_quand_un_ange_tombe()
        {
            ArcanaRun run = Run(ArcanaPages.Count, 12);
            Assert.True(run.GiveRelic(2, "alliance"));
            ArcanaCombat k = run.StartCombat(Cat.Encounters.Values.First(e => e.Foes.Count >= 2 && !e.Boss && !e.Elite && e.Chapter == 0).Id);
            // le Crapaud joue une attaque sur un ange qui n'a plus qu'un PV
            HeroUnit toad = k.Hero(0);
            int at = toad.Hand.FindIndex(c => c.Def.Kind == CardKind.Attaque && c.Def.Aim == Aim.Enemy && k.CostOf(toad, c) <= toad.Energy);
            Assert.True(at >= 0);
            FoeUnit f = k.AliveFoes.First();
            f.Hp = 1; f.Armor = 0;
            int[] hand = Enumerable.Range(0, 4).Select(i => k.Hero(i).Hand.Count).ToArray();
            Assert.True(k.Play(0, at, f.Id));
            Assert.False(f.Alive);
            Assert.True(k.AliveFoes.Any());
            Assert.Equal(hand[0], k.Hero(0).Hand.Count);   // la carte jouée est partie, la pioche de l'Alliance la remplace
            for (int i = 1; i < 4; i++) Assert.Equal(System.Math.Min(Cat.Balance.MaxHand, hand[i] + 1), k.Hero(i).Hand.Count);
        }

        [Fact]
        public void L_encensoir_brule_tous_les_anges_a_chaque_mue()
        {
            var k = new ArcanaCombat(Cat, new Rng(4));
            HeroUnit h = k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Serpent));
            k.Start(Cat.Encounters.Values.First(e => e.Foes.Count >= 2 && !e.Boss && !e.Elite && e.Chapter == 0).Id);
            int[] before = k.AliveFoes.Select(f => f.Marks[(int)Suit.Baton]).ToArray();
            h.Powers[PassiveKind.ExhaustBurnAll] = 2;
            k.ExhaustCard(h, new CardInst { Def = Cat.Cards["coup_de_croc"] });
            Assert.Equal(before.Select(x => x + 2), k.AliveFoes.Select(f => f.Marks[(int)Suit.Baton]));
        }

        [Fact]
        public void Le_testament_ameliore_une_carte_apres_chaque_elite_ou_gardien()
        {
            ArcanaRun run = Run(ArcanaPages.Count, 11);
            Assert.True(run.GiveRelic(2, "testament"));
            int Ups(int i) => run.Party[i].Deck.Count(c => c.Up);
            void Win(string enc) { ArcanaCombat k = run.StartCombat(enc); foreach (FoeUnit f in k.Foes) f.Hp = 0; k.Won = true; run.AfterCombat(k); }
            int before = Ups(2), other = Ups(1);
            Win("marge");   // un combat ordinaire : rien
            Assert.Equal(before, Ups(2));
            Win(Cat.Encounters.Values.First(e => e.Elite && !e.Boss).Id);
            Assert.Equal(before + 1, Ups(2));
            Assert.Equal(other, Ups(1));
        }

        [Fact]
        public void Les_cartes_des_pages_ont_toutes_une_vraie_amelioration_et_un_dessin_decrit()
        {
            foreach (ArcanaCard d in Cat.Cards.Values.Where(c => c.Page > 0))
            {
                Assert.False(string.IsNullOrWhiteSpace(d.Scene), d.Id);
                var k = new ArcanaCombat(Cat, new Rng(1));
                string plain = ArcanaText.Describe(k, null, new CardInst { Def = d }), up = ArcanaText.Describe(k, null, new CardInst { Def = d, Up = true });
                Assert.True(plain != up || d.UpCost, d.Id + " : « " + plain + " »");
            }
        }

        [Fact]
        public void Le_cercle_dit_combien_sont_entres()
        {
            VoteEvent ev = Cat.Events["cercle"];
            ArcanaRun run = Run(ArcanaPages.Count, 13);
            VoteSession vote = run.OpenVote(ev);
            vote.Cast(0, 0); vote.Cast(1, 0); vote.Cast(2, 1); vote.Cast(3, 1);
            int hp0 = run.Party[0].Hp, hp2 = run.Party[2].Hp;
            EventOutcome o = run.ResolveEvent(ev, vote);
            Assert.Equal("2 au centre, sur 3 qu'il fallait.", o.Lines[0]);
            Assert.True(o.Chest == null || o.Chest.Count == 0);
            Assert.Equal(hp0 - 5, run.Party[0].Hp);
            Assert.Equal(hp2, run.Party[2].Hp);
            run = Run(ArcanaPages.Count, 14);
            vote = run.OpenVote(ev);
            for (int i = 0; i < 4; i++) vote.Cast(i, i == 3 ? 1 : 0);
            o = run.ResolveEvent(ev, vote);
            Assert.Equal("3 au centre, sur 3 qu'il fallait.", o.Lines[0]);
            Assert.NotNull(o.Chest);
            Assert.NotEmpty(o.Chest);
        }

        [Fact]
        public void La_laverie_essore_un_seul_joueur_quand_elle_tourne_mal()
        {
            VoteEvent ev = Cat.Events["laverie"];
            Assert.NotNull(ev.Spoiled);
            Assert.True(ev.MishapPercent > 0);
            Assert.Equal(VoteMode.Designate, ev.Mode);
        }
    }
}
