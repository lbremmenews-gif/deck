using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Construire un deck à synergies plus vite (demande de Loïc du 8 décembre) :
    /// le Bagage, le fil rouge, le Troc, les événements « enquête ou puissance », « L'Enlèvement » et ses cartes OVNI.
    public class DeckBuildingTests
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

        private static ArcanaCombat Fight(params string[] foes)
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            var e = new Encounter { Id = "essai" };
            e.Foes.AddRange(foes);
            cat.Add(e);
            var k = new ArcanaCombat(cat, new Rng(7));
            for (int i = 0; i < 4; i++) k.AddHero(HeroLoadout.Starter(cat, Four[i]));
            k.Start("essai");
            return k;
        }

        /// Met la carte dans la main du héros 0, lui donne de l'énergie, et la joue.
        private static bool PlayCard(ArcanaCombat k, string cardId, int target = -1)
        {
            HeroUnit h = k.Hero(0);
            h.Hand.Add(new CardInst { Def = k.Catalog.Cards[cardId] });
            h.Energy = 5;
            return k.Play(0, h.Hand.Count - 1, target);
        }

        private static int Basics(HeroLoadout l) => l.Deck.Count(c => c.Def.Rarity == Rarity.Depart);

        // ---------- Le Bagage ----------

        [Fact]
        public void Le_Bagage_propose_deux_styles_de_sa_classe_et_une_surprise()
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                ArcanaRun run = Run(seed);
                for (int p = 0; p < 4; p++)
                {
                    List<StartBonus> offers = run.BagOffers(p);
                    Assert.Equal(3, offers.Count);
                    Assert.Equal(2, offers.Count(o => o.Kind == BagKind.Style));
                    Assert.Equal(3, offers.Select(o => o.Id).Distinct().Count());
                    foreach (StartBonus o in offers.Where(o => o.Kind == BagKind.Style))
                    {
                        Assert.Equal(Four[p], Cat.Styles[o.Style].ClassId);
                        Assert.All(o.Cards, id => Assert.Equal(o.Style, Cat.Cards[id].Archetype));
                        Assert.False(string.IsNullOrWhiteSpace(o.Text));
                    }
                    // Le tirage ne change pas quand on le relit.
                    Assert.Same(offers, run.BagOffers(p));
                }
            }
        }

        [Fact]
        public void Un_bagage_de_style_s_ajoute_au_deck_et_ne_se_prend_qu_une_fois()
        {
            // Décision de Loïc du 11 décembre : une carte gagnée s'ajoute au deck, aucune carte de base ne sort d'office.
            ArcanaRun run = Run(5);
            HeroLoadout l = run.Party[0];
            int size = l.Deck.Count, basics = Basics(l);
            StartBonus bag = run.BagOffers(0).First(o => o.Kind == BagKind.Style);
            Assert.True(run.TakeBag(0, bag.Id));
            Assert.Equal(0, bag.Remove);
            Assert.Equal(size + bag.Cards.Count, l.Deck.Count);
            Assert.Equal(basics, Basics(l));
            Assert.DoesNotContain("à la place", bag.Text);
            foreach (string id in bag.Cards.Distinct()) Assert.Contains(l.Deck, c => c.Def.Id == id);
            Assert.Equal(bag.Style, run.StyleOf(0));
            Assert.Equal(bag.Id, l.Bag);
            Assert.False(run.TakeBag(0, run.BagOffers(0)[1].Id));
            Assert.False(Run(5).TakeBag(0, "pas_un_bagage"));
        }

        [Fact]
        public void Les_bagages_surprise_font_ce_qu_ils_disent()
        {
            var seen = new HashSet<BagKind>();
            for (ulong seed = 1; seed <= 60 && seen.Count < 4; seed++)
            {
                ArcanaRun run = Run(seed);
                StartBonus bag = run.BagOffers(1).First(o => o.Kind != BagKind.Style);
                if (!seen.Add(bag.Kind)) continue;
                HeroLoadout l = run.Party[1];
                int size = l.Deck.Count, basics = Basics(l), ups = l.Deck.Count(c => c.Up), relics = l.Relics.Count;
                Assert.True(run.TakeBag(1, bag.Id));
                switch (bag.Kind)
                {
                    case BagKind.Leger: Assert.Equal(size - Cat.Balance.BagRemove, l.Deck.Count); Assert.Equal(basics - Cat.Balance.BagRemove, Basics(l)); break;
                    case BagKind.Rode: Assert.Equal(ups + Cat.Balance.BagUpgrades, l.Deck.Count(c => c.Up)); Assert.Equal(size, l.Deck.Count); break;
                    case BagKind.Relique: Assert.Equal(relics + 1, l.Relics.Count); Assert.Contains(bag.RelicId, l.Relics); break;
                    case BagKind.Rare:
                        Assert.Equal(size + 1, l.Deck.Count);
                        Assert.Contains(l.Deck, c => c.Def.Id == bag.Cards[0] && c.Def.Rarity == Rarity.Rare);
                        break;
                }
            }
            Assert.Equal(4, seen.Count);
        }

        // ---------- Le fil rouge et le Troc ----------

        [Fact]
        public void Le_premier_souvenir_propose_est_toujours_du_style_du_joueur()
        {
            ArcanaRun run = Run(9);
            StartBonus bag = run.BagOffers(2).First(o => o.Kind == BagKind.Style);
            run.TakeBag(2, bag.Id);
            for (int n = 0; n < 40; n++)
            {
                List<ArcanaCard> offers = run.Offers(2, n % 3);
                Assert.True(offers[0].InStyle(bag.Style));
                Assert.Equal(offers.Count, offers.Select(o => o.Id).Distinct().Count());
            }
        }

        [Fact]
        public void Le_Troc_remplace_une_carte_de_depart_par_le_souvenir()
        {
            ArcanaRun run = Run(4);
            HeroLoadout l = run.Party[0];
            int size = l.Deck.Count, basics = Basics(l);
            ArcanaCard card = run.Offers(0)[0];
            int at = run.BasicIndex(0);
            Assert.True(at >= 0);
            Assert.True(run.CanSwap(0, at));
            Assert.True(run.Swap(0, card, at));
            Assert.Equal(size, l.Deck.Count);
            Assert.Equal(basics - 1, Basics(l));
            Assert.Contains(l.Deck, c => c.Def.Id == card.Id);
            // On ne troque qu'une carte de départ.
            int notBasic = l.Deck.FindIndex(c => c.Def.Id == card.Id);
            Assert.False(run.CanSwap(0, notBasic));
            Assert.False(run.Swap(0, card, notBasic));
            Assert.Equal(size, l.Deck.Count);
        }

        // ---------- L'enquête ou la puissance ----------

        [Fact]
        public void Aux_Archives_la_table_choisit_la_piste_ou_les_cartes()
        {
            VoteEvent ev = Cat.Events["archives"];
            ArcanaRun run = Run(3, 1);
            VoteSession v = run.OpenVote(ev);
            for (int i = 0; i < 4; i++) v.Cast(i, i == 1 ? 1 : 0);
            EventOutcome o = run.ResolveEvent(ev, v);
            Assert.Equal(1, o.PublicClues);
            Assert.Equal(-1, o.CardTier);
            run = Run(3, 1);
            int ups = run.Party.Sum(p => p.Deck.Count(c => c.Up));
            v = run.OpenVote(ev);
            for (int i = 0; i < 4; i++) v.Cast(i, i == 0 ? 0 : 1);
            o = run.ResolveEvent(ev, v);
            Assert.Equal(0, o.PublicClues);
            Assert.Equal(1, o.CardTier);
            Assert.Empty(o.CardsFor);
            Assert.Equal(ups + 4, run.Party.Sum(p => p.Deck.Count(c => c.Up)));
        }

        [Fact]
        public void Aux_Deux_Casiers_chacun_choisit_pour_lui_et_la_table_ne_lit_que_le_compte()
        {
            VoteEvent ev = Cat.Events["casiers"];
            Assert.True(ev.Personal);
            ArcanaRun run = Run(3, 2);
            VoteSession v = run.OpenVote(ev);
            int[] ballots = { 0, 1, 1, 0 };
            for (int i = 0; i < 4; i++) v.Cast(i, ballots[i]);
            EventOutcome o = run.ResolveEvent(ev, v);
            Assert.Equal(new[] { 0, 3 }, o.ClueFor);
            Assert.Equal(new[] { 1, 2 }, o.CardsFor);
            Assert.Equal(2, o.CardTier);
            Assert.Equal(new[] { 2, 2 }, o.Counts);
            Assert.Equal(0, o.PublicClues);
            // Rien de ce que lit la table ne nomme quelqu'un.
            foreach (string line in o.Lines)
                foreach (HeroLoadout p in run.Party) Assert.DoesNotContain(p.Name, line);
            Assert.Contains(o.Lines, l => l.Contains("« L'enveloppe » : 2") && l.Contains("« La malle » : 2"));
        }

        [Fact]
        public void Au_Trou_de_Serrure_un_seul_ecoute_et_les_autres_affinent_leur_deck()
        {
            VoteEvent ev = Cat.Events["serrure"];
            ArcanaRun run = Run(3, 0);
            int[] size = run.Party.Select(p => p.Deck.Count).ToArray();
            int[] basics = run.Party.Select(Basics).ToArray();
            VoteSession v = run.OpenVote(ev);
            for (int i = 0; i < 4; i++) v.Cast(i, 3);
            EventOutcome o = run.ResolveEvent(ev, v);
            Assert.Equal(3, o.Designated);
            Assert.Equal(new[] { 3 }, o.ClueFor);
            for (int i = 0; i < 4; i++)
            {
                HeroLoadout p = run.Party[i];
                if (i == 3) { Assert.Equal(size[i], p.Deck.Count); Assert.Equal(0, p.Deck.Count(c => c.Up)); continue; }
                Assert.Equal(size[i] - 1, p.Deck.Count);
                Assert.Equal(basics[i] - 1, Basics(p));
                Assert.Equal(1, p.Deck.Count(c => c.Up));
            }
        }

        // ---------- L'Enlèvement ----------

        [Fact]
        public void L_enleve_revient_avec_un_membre_robot_des_cartes_OVNI_et_un_Membre_fantome()
        {
            VoteEvent ev = Cat.Events["enlevement"];
            Assert.True(ev.Unique);
            ArcanaRun run = Run(11, 0);
            Assert.True(run.CanOffer(ev));
            HeroLoadout l = run.Party[2];
            int size = l.Deck.Count;
            VoteSession v = run.OpenVote(ev);
            for (int i = 0; i < 4; i++) v.Cast(i, 2);
            EventOutcome o = run.ResolveEvent(ev, v);
            Assert.Equal(2, o.Abducted);
            Assert.InRange(l.RobotLimb, 0, 3);
            Assert.Equal(l.RobotLimb, o.RobotLimb);
            Assert.Equal(Cat.Balance.OvniCards, o.Ovni.Count);
            Assert.Contains("rayon_laser", o.Ovni);
            Assert.Equal(o.Ovni.Count, o.Ovni.Distinct().Count());
            Assert.All(o.Ovni, id => Assert.Equal("ovni", Cat.Cards[id].Archetype));
            Assert.Equal(size + Cat.Balance.OvniCards + 1, l.Deck.Count);
            Assert.Equal(1, l.Deck.Count(c => c.Def.Id == "parasite"));
            Assert.All(run.Party.Where(p => p != l), p => Assert.Equal(-1, p.RobotLimb));
            Assert.False(run.CanOffer(ev));
            // Le membre robot se voit au combat, par tout le monde.
            ArcanaCombat k = run.StartCombat("marge");
            Assert.Equal(l.RobotLimb, k.ViewFor(0).Heroes[2].RobotLimb);
            Assert.Equal(-1, k.ViewFor(0).Heroes[1].RobotLimb);
        }

        [Fact]
        public void Ce_que_lit_la_table_ne_depend_pas_du_camp_de_l_enleve()
        {
            VoteEvent ev = Cat.Events["enlevement"];
            var texts = new List<string>();
            foreach (int possessed in new[] { 2, 0 })
            {
                ArcanaRun run = Run(11, possessed);
                VoteSession v = run.OpenVote(ev);
                for (int i = 0; i < 4; i++) v.Cast(i, 2);
                EventOutcome o = run.ResolveEvent(ev, v);
                Assert.Null(o.Whisper);
                texts.Add(string.Join("|", o.Lines) + "|" + string.Join(",", o.Ovni) + "|" + o.RobotLimb);
            }
            Assert.Equal(texts[0], texts[1]);
        }

        [Fact]
        public void L_Enlevement_arrive_a_peu_pres_une_partie_sur_cinq()
        {
            int due = 0;
            for (ulong seed = 1; seed <= 2000; seed++)
            {
                ArcanaRun run = Run(seed);
                bool d = run.AbductionDue;
                Assert.Equal(d, run.AbductionDue);
                if (d) due++;
            }
            Assert.InRange(due, 320, 480);
        }

        [Fact]
        public void Les_cartes_OVNI_ne_sont_jamais_proposees_en_souvenir()
        {
            List<ArcanaCard> ovni = Cat.Cards.Values.Where(c => c.Archetype == "ovni").ToList();
            Assert.Equal(5, ovni.Count);
            foreach (ArcanaCard c in ovni)
            {
                Assert.False(string.IsNullOrWhiteSpace(c.Scene), c.Id);
                Assert.False(string.IsNullOrWhiteSpace(c.Text), c.Id);
                Assert.All(Cat.Classes.Values, cls => Assert.DoesNotContain(c.Id, cls.Loot));
            }
        }

        // ---------- Les cartes OVNI au combat ----------

        [Fact]
        public void Le_Rayon_Laser_traverse_l_Armure_de_tous_les_anges()
        {
            ArcanaCombat k = Fight("rongeur", "larve", "rongeur");
            foreach (FoeUnit f in k.Foes) { f.Hp = f.MaxHp = 100; f.Armor = 50; }
            Assert.True(PlayCard(k, "rayon_laser"));
            Assert.All(k.Foes, f => { Assert.Equal(90, f.Hp); Assert.Equal(50, f.Armor); });
            Assert.Contains(k.Log, e => e.Vfx == "rayon_laser");
        }

        [Fact]
        public void Le_Rayon_Tracteur_fait_perdre_son_coup_a_un_ange_et_affaiblit_un_gardien()
        {
            ArcanaCombat k = Fight("rongeur", "lune");
            FoeUnit small = k.Foes[0], boss = k.Foes[1];
            Assert.True(PlayCard(k, "rayon_tracteur", small.Id));
            Assert.True(small.Stunned);
            int weak = boss.Weak;
            Assert.True(PlayCard(k, "rayon_tracteur", boss.Id));
            Assert.False(boss.Stunned);
            Assert.Equal(weak + 2, boss.Weak);
            Assert.Equal(2, k.Hero(0).Exhausted.Count(c => c.Def.Id == "rayon_tracteur"));
        }

        [Fact]
        public void Le_Signal_pose_les_quatre_Marques_d_un_coup()
        {
            ArcanaCombat k = Fight("rongeur", "larve");
            FoeUnit f = k.Foes[0];
            f.Hp = f.MaxHp = 200;
            Assert.True(PlayCard(k, "signal_ovni", f.Id));
            Assert.All(f.Marks, n => Assert.True(n >= 3));
            Assert.False(f.Stunned);
            Assert.Equal(0, k.GrandArcanes);
            Assert.DoesNotContain("Assaut", k.Catalog.Cards["signal_ovni"].Text);
        }

        [Fact]
        public void La_Sonde_montre_une_main_a_toute_la_table()
        {
            ArcanaCombat k = Fight("rongeur");
            List<string> hand = k.Hero(2).Hand.Select(c => c.Label).ToList();
            int mine = k.Hero(0).Hand.Count;
            Assert.True(PlayCard(k, "sonde", 2));
            ArcanaEvent e = k.Log.Last(x => x.Kind == AEvent.Probed);
            Assert.Equal(Visibility.Public, e.Visibility);
            Assert.Equal(2, e.Target);
            foreach (string name in hand) Assert.Contains(name, e.Text);
            Assert.Equal(mine + 2, k.Hero(0).Hand.Count);
        }

        // ---------- L'Armure tombe à chaque tour, et ce qui reste est expliqué ----------

        [Fact]
        public void L_Armure_tombe_a_zero_au_debut_du_tour_et_une_Armure_gardee_dit_pourquoi()
        {
            ArcanaCombat k = Fight("rongeur");
            foreach (HeroUnit h in k.Heroes) { h.Hp = h.MaxHp = 400; }
            k.Foes[0].Hp = k.Foes[0].MaxHp = 5000;
            HeroUnit toad = k.Hero(0);
            toad.Powers[PassiveKind.KeepArmorHalf] = 1;
            foreach (HeroUnit h in k.Heroes) k.GainArmor(h, 100, false);
            int round = k.Round;
            for (int i = 0; i < 4; i++) k.EndTurn(i);
            Assert.Equal(round + 1, k.Round);
            // Sans carte qui la garde : plus rien. Avec Cuir Épais : la moitié de ce qu'il restait, et la table lit pourquoi.
            for (int i = 1; i < 4; i++) { Assert.Equal(0, k.Hero(i).Armor); Assert.Equal(0, k.ViewFor(0).Heroes[i].KeptArmor); }
            Assert.True(toad.Armor > 0);
            HeroView v = k.ViewFor(1).Heroes[0];
            Assert.Equal(toad.Armor, v.KeptArmor);
            Assert.Equal("Cuir Épais", v.KeptArmorBy);
            ArcanaEvent kept = k.Log.Last(e => e.Kind == AEvent.ArmorKept);
            Assert.Equal(0, kept.Target);
            Assert.Contains("Cuir Épais", kept.Text);
            Assert.Equal(4, k.Log.Count(e => e.Kind == AEvent.ArmorLost && e.Amount > 0));
            // Au tour suivant, sans rien regagner : encore la moitié, jamais plus.
            int before = toad.Armor;
            for (int i = 0; i < 4; i++) k.EndTurn(i);
            Assert.True(toad.Armor <= before / 2);
        }

        [Fact]
        public void Le_Membre_Neuf_donne_de_l_energie_et_un_Membre_fantome()
        {
            ArcanaCombat k = Fight("rongeur");
            HeroUnit h = k.Hero(0);
            int armor = h.Armor;
            Assert.True(PlayCard(k, "implant"));
            Assert.Equal(7, h.Energy);
            Assert.True(h.Armor > armor);
            Assert.Contains(h.Hand, c => c.Def.Id == "parasite");
        }
        // ---------- Jeux de départ nus et paquets (demande de Loïc du 8 décembre, 16 h 12) ----------

        [Fact]
        public void Chaque_classe_part_avec_cinq_attaques_simples_et_cinq_armures_simples()
        {
            foreach (string cls in Four)
            {
                List<ArcanaCard> deck = Cat.Classes[cls].Starter.Select(id => Cat.Cards[id]).ToList();
                Assert.Equal(10, deck.Count);
                Assert.All(deck, c => Assert.Equal(Rarity.Depart, c.Rarity));
                List<IGrouping<string, ArcanaCard>> kinds = deck.GroupBy(c => c.Id).OrderBy(g => g.First().Kind).ToList();
                Assert.Equal(new[] { 5, 5 }, kinds.Select(g => g.Count()).ToArray());
                Assert.Equal(CardKind.Attaque, kinds[0].First().Kind);
                Assert.Equal(CardKind.Parade, kinds[1].First().Kind);
                Assert.Contains(kinds[0].First().Effects, e => e.Op == Op.Damage);
                Assert.Contains(kinds[1].First().Effects, e => e.Op == Op.Armor);
                // Aucune carte de départ ne pose de Marque, et aucune ne se gagne ensuite.
                Assert.All(deck, c => Assert.DoesNotContain(c.Effects, e => e.Op == Op.Mark));
                Assert.DoesNotContain(Cat.Classes[cls].Loot, id => Cat.Cards[id].Rarity == Rarity.Depart);
            }
        }

        [Fact]
        public void Apres_un_combat_on_propose_trois_paquets_de_trois_cartes()
        {
            for (ulong seed = 1; seed <= 40; seed++)
            {
                ArcanaRun run = Run(seed);
                for (int p = 0; p < 4; p++)
                {
                    run.TakeBag(p, run.BagOffers(p).First(o => o.Kind == BagKind.Style).Id);
                    List<CardPack> packs = run.PackOffers(p, 0);
                    Assert.Equal(3, packs.Count);
                    Assert.All(packs, k => Assert.Equal(3, k.Cards.Count));
                    // Le premier est du style du joueur, le deuxième d'un autre style de sa classe, le dernier est le pêle-mêle.
                    Assert.True(packs[0].Mine);
                    Assert.Equal(run.StyleOf(p), packs[0].Style);
                    Assert.All(packs[0].Cards, c => Assert.True(c.InStyle(packs[0].Style)));
                    Assert.NotNull(packs[1].Style);
                    Assert.NotEqual(packs[0].Style, packs[1].Style);
                    Assert.All(packs[1].Cards, c => Assert.True(c.InStyle(packs[1].Style)));
                    Assert.Equal("pele_mele", packs[2].Id);
                    // Jamais deux fois la même carte sur l'écran, jamais de carte de départ, de jeton ou de carte OVNI.
                    List<ArcanaCard> all = packs.SelectMany(k => k.Cards).ToList();
                    Assert.Equal(all.Count, all.Distinct().Count());
                    Assert.All(all, c => Assert.Equal(Four[p], c.ClassId));
                    Assert.All(all, c => Assert.True(c.Rarity != Rarity.Depart && c.Rarity != Rarity.Jeton && c.Rarity != Rarity.Interdit));
                    // La carte louche ne se glisse que dans le pêle-mêle.
                    Assert.DoesNotContain(packs.Take(2).SelectMany(k => k.Cards), c => c.Louche);
                }
            }
        }

        [Fact]
        public void Un_bras_en_moins_prive_d_energie_un_tour_sur_deux_et_se_lit_dans_les_etats()
        {
            ArcanaRun run = Run(4);
            run.Party[0].LostArm = true;
            ArcanaCombat k = run.StartCombat("marge");
            Assert.True(k.Heroes[0].Energy > 0);
            Assert.Contains(k.ViewFor(0).Heroes[0].Statuses, x => x.Id == "bras_droit" && x.Bad);
            for (int i = 0; i < k.Heroes.Count; i++) k.EndTurn(i);
            if (!k.Over)
            {
                Assert.Equal(2, k.Round);
                Assert.Equal(0, k.Heroes[0].Energy);
                Assert.True(k.Heroes[1].Energy > 0);
            }
        }

        [Fact]
        public void Va_avec_cite_les_cartes_du_deck_qui_nourrissent_la_carte_proposee()
        {
            ArcanaRun run = Run(4);
            ArcanaCatalog cat = run.Catalog;
            int crapaud = run.Party.FindIndex(l => l.ClassId == ArcanaContent.Crapaud);
            // Écrasement (« dégâts égaux à ton Armure ») cherche de l'Armure : Dos Rond en donne.
            List<ArcanaCard> with = run.GoesWith(crapaud, cat.Cards["ecrasement"]);
            Assert.Contains(with, d => d.Id == "dos_rond");
            Assert.StartsWith("Va avec : ", run.GoesWithLine(crapaud, cat.Cards["ecrasement"]));
            // Une carte gagnée qui va avec passe avant les cartes de départ.
            run.Party[crapaud].Deck.Add(new CardInst { Def = cat.Cards["forteresse"] });
            Assert.Equal("forteresse", run.GoesWith(crapaud, cat.Cards["ecrasement"])[0].Id);
            // Une Marque et la carte qui la paie : Sermon pose des Aveux, Pénitence frappe par Aveu.
            Assert.True(ArcanaLinks.Bond(cat.Cards["sermon"], cat.Cards["penitence"]) > 0);
            Assert.True(ArcanaLinks.Bond(cat.Cards["mue"], cat.Cards["cendres"]) > 0);
            Assert.True(ArcanaLinks.Bond(cat.Cards["poignee"], cat.Cards["aiguisees"]) > 0);
            Assert.Equal(0, ArcanaLinks.Bond(cat.Cards["sermon"], cat.Cards["cendres"]));
            // Les paquets portent la ligne de chaque carte, dans le même ordre.
            foreach (CardPack p in run.PackOffers(crapaud, 0)) Assert.Equal(p.Cards.Count, p.Links.Count);
        }

        [Fact]
        public void Une_carte_pont_compte_pour_la_Maitrise_de_ses_deux_styles()
        {
            ArcanaRun run = Run(4);
            ArcanaCatalog cat = run.Catalog;
            int crapaud = run.Party.FindIndex(l => l.ClassId == ArcanaContent.Crapaud);
            HeroLoadout l = run.Party[crapaud];
            ArcanaCard pont = cat.Cards["fourneau"];
            Assert.Equal("forge", pont.Archetype);
            Assert.Equal("carapace", pont.Archetype2);
            Assert.True(pont.InStyle("forge") && pont.InStyle("carapace") && !pont.InStyle("riposte"));
            l.Style = "carapace";
            int before = run.MasteryOf(crapaud).Count;
            l.Deck.Add(new CardInst { Def = pont });
            Assert.Equal(before + 1, run.MasteryOf(crapaud).Count);
            l.Style = "forge";
            Assert.Equal(1, run.MasteryOf(crapaud).Count);
            Assert.Contains("·", ArcanaBag.StyleName(cat, pont));
        }

        [Fact]
        public void Un_soin_de_carte_ne_referme_que_les_blessures_de_ce_combat()
        {
            ArcanaRun run = Run(4);
            int hibou = run.Party.FindIndex(l => l.ClassId == ArcanaContent.Hibou);
            int ally = (hibou + 1) % 4;
            run.Party[ally].Hp = 30;
            ArcanaCombat k = run.StartCombat("marge");
            HeroUnit h = k.Heroes[hibou], t = k.Heroes[ally];
            Assert.Equal(30, t.StartHp);
            Assert.Equal(30, k.ViewFor(0).Heroes[ally].StartHp);
            h.Energy = 9;
            // Entré à 30 PV : l'Onction (6 PV) ne lui rend rien.
            h.Hand.Add(new CardInst { Def = run.Catalog.Cards["onction"] });
            k.Play(h.Id, h.Hand.Count - 1, t.Id);
            Assert.Equal(30, t.Hp);
            // Blessé de 10 pendant le combat : l'Onction lui rend 6, une seconde seulement les 4 qui manquent.
            t.Hp = 20;
            h.Hand.Add(new CardInst { Def = run.Catalog.Cards["onction"] });
            k.Play(h.Id, h.Hand.Count - 1, t.Id);
            Assert.Equal(26, t.Hp);
            h.Hand.Add(new CardInst { Def = run.Catalog.Cards["onction"] });
            k.Play(h.Id, h.Hand.Count - 1, t.Id);
            Assert.Equal(30, t.Hp);
        }

        [Fact]
        public void Une_fiole_et_le_Carole_Hotel_soignent_pour_de_bon()
        {
            ArcanaRun run = Run(4);
            run.Party[1].Hp = 30;
            run.AddFiole(1, "eau_benite");
            ArcanaCombat k = run.StartCombat("marge");
            Assert.True(k.UseFiole(1, 0, 1));
            Assert.Equal(44, k.Heroes[1].Hp);
            // Hors combat : le Carole Hotel rend 30 % des PV max, et la Fiole de Larmes 12 de plus.
            run.Party[2].Hp = 10;
            int max = run.MaxHpOf(2);
            run.Rest(2);
            Assert.Equal(10 + max * 30 / 100, run.Party[2].Hp);
            run.Party[3].Hp = 10;
            run.GiveRelic(3, "fiole_larmes");
            int max3 = run.MaxHpOf(3);
            run.Rest(3);
            Assert.Equal(10 + max3 * 30 / 100 + 12, run.Party[3].Hp);
        }

        [Fact]
        public void Passe_Passe_ne_se_joue_pas_sans_carte_a_glisser()
        {
            ArcanaRun run = Run(4);
            int rat = run.Party.FindIndex(l => l.ClassId == ArcanaContent.Rat);
            ArcanaCombat k = run.StartCombat("marge");
            HeroUnit h = k.Heroes[rat];
            int ally = k.Heroes.First(o => o != h).Id;
            h.Hand.Clear();
            h.Hand.Add(new CardInst { Def = run.Catalog.Cards["passe_passe"] });
            Assert.False(k.CanPlay(h.Id, 0, ally));
            h.Hand.Add(new CardInst { Def = run.Catalog.Cards["esquive"] });
            Assert.True(k.CanPlay(h.Id, 0, ally));
        }

        [Fact]
        public void Le_premier_combat_d_une_partie_est_adouci()
        {
            ArcanaRun a = Run(4);
            Balance b = a.Catalog.Balance;
            ArcanaCombat first = a.StartCombat("marge");
            Assert.Equal(b.FirstFightHp, first.EaseHpPercent);
            Assert.Equal(b.FirstFightDamage, first.EaseDamagePercent);
            ArcanaCombat second = a.StartCombat("marge");
            Assert.Equal(100, second.EaseHpPercent);
            Assert.True(first.Foes.Sum(f => f.MaxHp) < second.Foes.Sum(f => f.MaxHp));
        }

        [Fact]
        public void Sur_la_grande_carte_un_paquet_ajoute_ses_trois_cartes_et_rien_ne_sort()
        {
            // Décision de Loïc du 11 décembre : pas de limite au deck, aucune carte de base ne sort d'office.
            ArcanaRun run = Run(9);
            run.Steps = 3;
            HeroLoadout l = run.Party[1];
            int size = l.Deck.Count, basics = Basics(l);
            CardPack pack = run.PackOffers(1, 0)[0];
            Assert.Equal(0, pack.Remove);
            Assert.Equal(0, pack.Sort);
            List<ArcanaCard> gone = run.TakePack(1, pack);
            Assert.Empty(gone);
            Assert.Equal(size + 3, l.Deck.Count);
            Assert.Equal(basics, Basics(l));
        }

        [Fact]
        public void Prendre_un_paquet_ajoute_ses_trois_cartes_sans_limite()
        {
            ArcanaRun run = Run(9);
            HeroLoadout l = run.Party[1];
            int size = l.Deck.Count, basics = Basics(l);
            CardPack pack = run.PackOffers(1, 0)[0];
            List<ArcanaCard> gone = run.TakePack(1, pack);
            Assert.Empty(gone);
            Assert.Equal(size + 3, l.Deck.Count);
            Assert.Equal(basics, Basics(l));
            foreach (ArcanaCard c in pack.Cards) Assert.Contains(l.Deck, q => q.Def == c);
            // Sans bagage de style, le premier paquet de style lance le fil rouge.
            Assert.Equal(pack.Style, run.StyleOf(1));
            // Pas de limite : douze paquets de plus, trente-six cartes de plus, et toutes les cartes de base restent.
            for (int n = 0; n < 12; n++) run.TakePack(1, run.PackOffers(1, 0)[2]);
            Assert.Equal(size + 39, l.Deck.Count);
            Assert.Equal(basics, Basics(l));
        }

        [Fact]
        public void Le_Tri_quand_les_cartes_de_base_sont_parties_le_joueur_choisit_ce_qui_sort()
        {
            // Le Tri n'est plus utilisé depuis le 11 décembre (rien ne sort d'un deck quand on prend un paquet) ; son code reste,
            // vérifié ici avec l'ancien réglage (2 cartes sortent sur la grande carte).
            ArcanaCatalog cat = ArcanaContent.Build();
            cat.Balance.PackRemoveMap = 2;
            var run = new ArcanaRun(cat, new Rng(4));
            foreach (string c in Four) run.AddPlayer(c);
            run.Steps = 3;   // la grande carte : un paquet fait sortir 2 cartes
            HeroLoadout l = run.Party[1];
            // Tant qu'il reste des cartes de base en double, rien à choisir.
            Assert.Equal(0, run.SortCount(1));
            Assert.All(run.PackOffers(1, 0), p => Assert.Equal(0, p.Sort));
            for (int n = 0; n < 4; n++) run.TakePack(1, run.PackOffers(1, 0)[0]);
            Assert.Equal(2, Basics(l));
            Assert.Equal(2, run.SortCount(1));
            // Maintenant un paquet demande de choisir 2 cartes : 3 entrent, 2 sortent, le deck ne gagne qu'une carte.
            CardPack pack = run.PackOffers(1, 0)[0];
            Assert.Equal(2, pack.Sort);
            int size = l.Deck.Count;
            CardInst keep = l.Deck[0], cutA = l.Deck[1];
            // Le joueur sort la carte n° 1 de son deck et la première carte du paquet.
            List<ArcanaCard> gone = run.TakePack(1, pack, new[] { 1, size });
            Assert.Equal(size + 1, l.Deck.Count);
            Assert.Equal(new[] { cutA.Def, pack.Cards[0] }, gone);
            Assert.DoesNotContain(cutA, l.Deck);
            Assert.Contains(keep, l.Deck);
            Assert.Contains(l.Deck, c => c.Def == pack.Cards[1]);
            // Sans choix, le jeu sort les cartes les moins utiles : ce qui reste de cartes de base d'abord.
            size = l.Deck.Count;
            gone = run.TakePack(1, run.PackOffers(1, 0)[0]);
            Assert.Equal(size + 1, l.Deck.Count);
            Assert.Equal(2, gone.Count);
            Assert.Equal(0, Basics(l));
            // Une Malédiction ne sort jamais au Tri.
            l.Deck.Insert(0, new CardInst { Def = cat.Cards["stigmate"] });
            size = l.Deck.Count;
            run.TakePack(1, run.PackOffers(1, 0)[0], new[] { 0, 0 });
            Assert.Equal("stigmate", l.Deck[0].Def.Id);
            Assert.Equal(size + 1, l.Deck.Count);
        }

        [Fact]
        public void En_partie_complete_seul_un_gardien_donne_un_paquet()
        {
            ArcanaRun run = Run(4);
            run.Chapter = 2;
            Assert.All(run.PackOffers(0, 0), k => Assert.Single(k.Cards));
            Assert.All(run.PackOffers(0, 1), k => Assert.Single(k.Cards));
            Assert.All(run.PackOffers(0, 2), k => Assert.Equal(3, k.Cards.Count));
            // Un paquet d'une seule carte ne retire rien : c'est le Troc qui s'en charge.
            int size = run.Party[0].Deck.Count;
            Assert.Empty(run.TakePack(0, run.PackOffers(0, 0)[0]));
            Assert.Equal(size + 1, run.Party[0].Deck.Count);
        }

        [Fact]
        public void Le_robot_prend_le_paquet_de_son_style_et_le_possede_celui_ou_traine_une_carte_louche()
        {
            int mine = 0, louche = 0, seen = 0;
            for (ulong seed = 1; seed <= 60; seed++)
            {
                ArcanaRun run = Run(seed);
                run.TakeBag(0, run.BagOffers(0).First(o => o.Kind == BagKind.Style).Id);
                List<CardPack> packs = run.PackOffers(0, 0);
                if (ArcanaBot.PickPack(packs, run.Party[0], BotStyle.Coordonne, new Rng(seed)).Mine) mine++;
                if (packs.Any(k => k.Cards.Any(c => c.Louche)))
                {
                    seen++;
                    if (ArcanaBot.PickPack(packs, run.Party[0], BotStyle.Traitre, new Rng(seed)).Cards.Any(c => c.Louche)) louche++;
                    Assert.DoesNotContain(ArcanaBot.PickPack(packs, run.Party[0], BotStyle.Coordonne, new Rng(seed)).Cards, c => c.Louche);
                }
            }
            Assert.True(mine >= 30, "paquets de son style pris : " + mine);
            Assert.True(seen > 0 && louche == seen, louche + " / " + seen);
        }
        // ---------- La Maîtrise : un but visible pour chaque style ----------

        private static HeroLoadout Styled(string cls, string style, int n)
        {
            HeroLoadout l = HeroLoadout.Starter(Cat, cls);
            List<ArcanaCard> pool = Cat.Classes[cls].Loot.Select(id => Cat.Cards[id]).Where(c => c.Archetype == style && c.Cost >= 1 && !c.CostX && c.Kind != CardKind.Pouvoir).ToList();
            for (int i = 0; i < n; i++) l.Deck.Add(new CardInst { Def = pool[i % pool.Count] });
            return l;
        }

        private static ArcanaCombat FightWith(HeroLoadout first)
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            var e = new Encounter { Id = "essai" };
            e.Foes.Add("rongeur");
            cat.Add(e);
            var k = new ArcanaCombat(cat, new Rng(11));
            k.AddHero(first);
            for (int i = 1; i < 4; i++) k.AddHero(HeroLoadout.Starter(cat, Four[i]));
            k.Start("essai");
            return k;
        }

        [Fact]
        public void La_Maitrise_compte_les_cartes_gagnees_du_style()
        {
            Balance b = Cat.Balance;
            StyleProgress p0 = ArcanaBag.Progress(Cat, HeroLoadout.Starter(Cat, ArcanaContent.Crapaud));
            Assert.Null(p0.Style); Assert.Equal(0, p0.Level); Assert.Equal(b.MasteryFirst, p0.Next);
            StyleProgress p1 = ArcanaBag.Progress(Cat, Styled(ArcanaContent.Crapaud, "entaille", b.MasteryFirst));
            Assert.Equal("entaille", p1.Style); Assert.Equal("La Scie", p1.Name);
            Assert.Equal(b.MasteryFirst, p1.Count); Assert.Equal(1, p1.Level); Assert.Equal(b.MasterySecond, p1.Next);
            StyleProgress p2 = ArcanaBag.Progress(Cat, Styled(ArcanaContent.Crapaud, "entaille", b.MasterySecond));
            Assert.Equal(2, p2.Level); Assert.Equal(0, p2.Next);
            // Trois cartes seulement : pas encore de palier.
            Assert.Equal(0, ArcanaBag.Progress(Cat, Styled(ArcanaContent.Crapaud, "entaille", b.MasteryFirst - 1)).Level);
        }

        [Fact]
        public void Premier_palier_une_carte_du_style_vient_en_plus_dans_la_main()
        {
            ArcanaCombat plain = FightWith(HeroLoadout.Starter(Cat, ArcanaContent.Crapaud));
            ArcanaCombat k = FightWith(Styled(ArcanaContent.Crapaud, "entaille", Cat.Balance.MasteryFirst));
            HeroUnit h = k.Hero(0);
            Assert.Equal(plain.Hero(0).Hand.Count + 1, h.Hand.Count);
            Assert.Contains(h.Hand, c => c.Def.Archetype == "entaille");
            ArcanaEvent e = k.Log.Single(x => x.Kind == AEvent.Mastery);
            Assert.Equal(0, e.Target); Assert.Equal(1, e.Amount);
            Assert.Contains("La Scie", e.Text);
            HeroView v = k.ViewFor(1).Heroes[0];
            Assert.Equal(1, v.Mastery); Assert.Equal("La Scie", v.MasteryName); Assert.Equal(Cat.Balance.MasteryFirst, v.StyleCards);
            Assert.False(v.MasteryReady);
            // Au premier palier, rien ne coûte moins cher.
            CardInst c = h.Hand.First(x => x.Def.Archetype == "entaille");
            Assert.Equal(c.Def.Cost, k.CostOf(h, c));
        }

        [Fact]
        public void Second_palier_la_premiere_carte_du_style_coute_un_de_moins_a_chaque_tour()
        {
            ArcanaCombat k = FightWith(Styled(ArcanaContent.Crapaud, "entaille", Cat.Balance.MasterySecond));
            HeroUnit h = k.Hero(0);
            FoeUnit f = k.Foes[0]; f.Hp = f.MaxHp = 900;
            Assert.True(k.ViewFor(0).Heroes[0].MasteryReady);
            h.Hand.Clear();
            ArcanaCard def = Cat.Classes[ArcanaContent.Crapaud].Loot.Select(id => Cat.Cards[id]).First(c => c.Archetype == "entaille" && c.Cost == 1 && c.Kind == CardKind.Attaque);
            for (int i = 0; i < 3; i++) h.Hand.Add(new CardInst { Def = def });
            h.Hand.Add(new CardInst { Def = Cat.Cards["langue"] });
            h.Energy = 3;
            // Une carte de base ne profite pas de la remise ; la première carte du style, oui ; la suivante, non.
            Assert.Equal(1, k.CostOf(h, h.Hand[3]));
            Assert.Equal(0, k.CostOf(h, h.Hand[0]));
            Assert.True(k.Play(0, 0, f.Id));
            Assert.Equal(3, h.Energy);
            Assert.False(k.ViewFor(0).Heroes[0].MasteryReady);
            Assert.Equal(1, k.CostOf(h, h.Hand[0]));
            Assert.True(k.Play(0, 0, f.Id));
            Assert.Equal(2, h.Energy);
            // Au tour suivant, la remise revient.
            for (int i = 0; i < 4; i++) k.EndTurn(i);
            Assert.True(k.ViewFor(0).Heroes[0].MasteryReady);
        }

        // ---------- L'Éveil : sur la grande carte, la force des anges suit le nombre de pas ----------

        [Fact]
        public void Sur_la_grande_carte_les_anges_grandissent_avec_les_pas()
        {
            Balance b = Cat.Balance;
            ArcanaRun run = Run(2);
            run.Steps = 0;
            ArcanaCombat k0 = run.StartCombat("marge");
            run.Steps = 10;
            ArcanaCombat k10 = run.StartCombat("marge");
            Assert.Equal(b.AwakeHp, k0.AwakeHpPercent);
            Assert.Equal(b.AwakeHp + 10 * b.AwakeHpStep, k10.AwakeHpPercent);
            Assert.Equal(b.AwakeDamage + 10 * b.AwakeDamageStep, k10.AwakeDamagePercent);
            Assert.True(k10.Foes[0].MaxHp > k0.Foes[0].MaxHp);
            // Melchisédech aussi, et les paquets restent de trois cartes même si un chapitre est noté.
            run.Steps = 0; int tier0 = run.FinalLoadout().TierHpPercent;
            run.Steps = 10; Assert.Equal(tier0 + 10 * b.AwakeFinalHpStep, run.FinalLoadout().TierHpPercent);
            run.Chapter = 3;
            Assert.Equal(b.PackSize, run.PackSize(0));
            // Sans grande carte (Steps = -1), rien ne change.
            Assert.Equal(0, Run(2).StartCombat("marge").AwakeHpPercent);
        }
        // ---------- États lisibles : un nom, un chiffre, une phrase (demande de Loïc du 8 décembre) ----------

        [Fact]
        public void Chaque_etat_d_un_ange_ou_d_un_heros_a_son_nom_son_chiffre_et_sa_phrase()
        {
            ArcanaCombat k = Fight("rongeur", "larve");
            FoeUnit f = k.Foes[0]; f.Hp = f.MaxHp = 300;
            Assert.Empty(k.ViewFor(0).Foes[0].Statuses);
            k.AddMark(k.Hero(0), f, Suit.Epee, 2); k.AddMark(k.Hero(3), f, Suit.Baton, 5); k.AddMark(k.Hero(2), f, Suit.Coupe, 1); k.AddMark(k.Hero(1), f, Suit.Denier, 9);
            f.Weak = 2; f.Stunned = true; f.Force = 3;
            List<StatusView> st = k.ViewFor(0).Foes[0].Statuses;
            Assert.Equal(new[] { "sonne", "affaibli", "entaille", "brulure", "aveu", "gage", "force" }, st.Select(x => x.Id).ToArray());
            Assert.Equal(new[] { 0, 2, 2, 5, 1, 9, 3 }, st.Select(x => x.Amount).ToArray());
            // Les malus de l'ange d'abord ; sa Force est un bonus pour lui.
            Assert.All(st.Take(6), x => Assert.True(x.Bad));
            Assert.False(st[6].Bad);
            Assert.All(st, x => Assert.False(string.IsNullOrWhiteSpace(x.Name) || string.IsNullOrWhiteSpace(x.Text)));
            Assert.Contains("perd 5 PV", st[3].Text);
            Assert.Contains("9 PV ou moins", st[5].Text);
            // Un héros : sa Force, ses Piquants, et ce qui l'attend au prochain tour.
            HeroUnit h = k.Hero(0);
            h.Force = 2; h.Thorns = 3; h.EnergyNext = -1;
            List<StatusView> hs = k.ViewFor(1).Heroes[0].Statuses;
            Assert.Equal(new[] { "energie", "force", "epines" }, hs.Select(x => x.Id).ToArray());
            Assert.True(hs[0].Bad); Assert.Equal("Engourdi", hs[0].Name);
            Assert.False(hs[1].Bad); Assert.Equal(2, hs[1].Amount);
        }
    }
}
