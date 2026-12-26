using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    public enum RunOutcome
    {
        None,
        /// La table a battu Melchisédech : le possédé est libéré, le Paradis tombe.
        Table,
        /// Tous les héros sont tombés pendant un combat, ou Melchisédech a gagné le combat final.
        Possessed
    }

    /// Ce que la table apprend à la fin d'un combat.
    public sealed class CombatReport
    {
        public bool Won;
        public int Gold;
        /// De combien la Dîme (jauge publique) a monté. Si c'est plus que le temps qui passe, un objectif a réussi.
        public int DimeGained;
        /// Privé, pour le possédé seulement.
        public bool ObjectiveDone;
        /// Le Pari était tenu et le combat est gagné : souvenirs un niveau au-dessus, or en plus (déjà compté dans Gold).
        public bool WagerWon;
        /// Les fioles trouvées après ce combat (public).
        public readonly List<FioleDrop> Fioles = new List<FioleDrop>();
        /// Par joueur : les PV que ses propres cartes lui ont coûtés pendant ce combat, et ce qui lui en est rendu (Balance.SelfBleedReturnPercent).
        /// À l'écran de victoire : « Sang versé : 6, rendu : 3 ».
        public readonly List<int> SelfBled = new List<int>();
        public readonly List<int> BledBack = new List<int>();
    }

    /// Ce qui se passe entre deux combats : souvenirs (cartes gagnées), Carole Hotel, tribunal,
    /// Dîme du possédé, et la partie entière jusqu'au combat final.
    public sealed partial class ArcanaRun
    {
        public readonly ArcanaCatalog Catalog;
        public readonly Rng Rng;
        public readonly List<HeroLoadout> Party = new List<HeroLoadout>();
        public int Possessed = -1;
        /// « Les Pages du Livre » (demande de Loïc du 20 décembre : de nouvelles cartes, reliques et événements « qui se débloquent à chaque
        /// partie qu'on gagne, comme le fait Slay the Spire 2 ») : combien de pages la table a ouvertes (ArcanaPages.All, de 0 à
        /// ArcanaPages.Count). Ce qui est écrit sur une page plus loin n'existe pas dans cette partie. 0 : le jeu de base.
        public int Pages;
        public bool Open(ArcanaCard d) => d.Page <= Pages;
        public bool Open(Relic r) => r.Page <= Pages;
        public bool Open(VoteEvent ev) => ev.Page <= Pages;
        /// Les souvenirs qu'une classe peut donner dans cette partie : son Loot, puis les cartes de ses pages ouvertes.
        public List<string> LootOf(HeroClass cls) => Pages <= 0 || cls.PageLoot.Count == 0 ? cls.Loot
            : cls.Loot.Concat(cls.PageLoot.Where(id => Open(Catalog.Cards[id]))).ToList();
        /// La Dîme, côté possédé : sa bourse secrète. Il la gagne avec le temps (chaque combat passé sans
        /// être démasqué), ses objectifs secrets et les erreurs du tribunal ; il la dépense pour renforcer
        /// les anges ou acheter des Sceaux pour le combat final.
        public int Dime;
        /// La Dîme, côté table : la jauge publique (la paupière qui s'ouvre). Tout ce que Melchisédech a prélevé.
        public int DimeGauge;
        /// Règne : combats terminés par l'hôte actuel sans être démasqué. Repart de zéro à chaque exorcisme.
        public int Reign;
        public int Exorcisms;
        public int WrongVerdicts;
        /// Les places vendues par le Diable de la chambre 145 (ArcanaGame.Devil.cs) : l'hôte a changé sans exorcisme.
        public int Sales;
        public int FirstPossessed = -1;
        public readonly List<int> FormerPossessed = new List<int>();
        /// Les Sceaux achetés pour le combat final. Ils restent à Melchisédech même s'il change d'hôte.
        public readonly List<string> Seals = new List<string>();
        /// Les achats qui s'appliqueront au prochain combat.
        public readonly List<string> Pending = new List<string>();
        /// L'objectif secret du possédé pour le combat en cours.
        public Objective Objective;
        public RunOutcome Outcome;
        /// Le chapitre en cours (1 à 6) dans la partie complète ; 0 dans la partie courte du prototype.
        /// Sert à mettre Melchisédech au niveau du dernier chapitre.
        public int Chapter;
        /// La grande carte ouverte : le nombre de pas déjà faits (0 au départ). -1 : pas de grande carte (parties à chapitres).
        /// Dès qu'il vaut 0 ou plus, la force des anges et de Melchisédech suit ce chiffre (Balance.Awake...), plus la rencontre.
        public int Steps = -1;
        /// L'Éveil : tous les pas de la partie, un par un (-1 : pas de grande carte ; on prend alors Steps × 3). Steps, lui, reste un pas sur
        /// trois pour Melchisédech (« Melchisédech est bien comme il est », 19 décembre) et les paquets.
        public int Walked = -1;

        /// L'Éveil en « + N % » : de combien la vie et les coups des anges ont grandi depuis le premier pas.
        public static int AwakeGrowthAt(Balance b, int walked) => Math.Max(0, walked) * b.AwakeGrowth / 100;
        /// Vie des anges en % après walked pas.
        public static int AwakeHpAt(Balance b, int walked) => (int)((long)b.AwakeHp * (10000 + Math.Max(0, walked) * b.AwakeGrowth) / 10000);
        /// Coups des anges en % après walked pas.
        public static int AwakeDamageAt(Balance b, int walked) => (int)((long)b.AwakeDamage * (10000 + Math.Max(0, walked) * b.AwakeGrowth) / 10000);
        /// Récompenses de combat déjà données à la table (grande carte) : les Balance.PackEarly premières sont des paquets, les suivantes une carte.
        public int CombatRewards;
        /// Le nombre de combats déjà lancés dans cette partie (le premier est adouci : Balance.FirstFightHp / FirstFightDamage).
        public int Fights;
        /// « La Chaîne Fantôme » (mini-jeu, LiveGame12.cs) : les chaises sorties de la télé suivent la table. Pendant ChairFights combats encore, au premier
        /// tour, une chaise tombe sur chaque ange : ChairHit dégâts. Public.
        public int ChairFights, ChairHit;
        /// « Pas Très Brillant » (mini-jeu, LiveGame13.cs) : la table arrive au prochain combat en tricycle, sur la moquette, et les anges n'entendent rien venir : ils
        /// passent leur premier tour. Combien de combats encore ; ni la Révélation, ni le combat final. Public.
        public int QuietFights;
        /// « MAnon » (mini-jeu, LiveGame16.cs) : des moutons en casquette suivent la table. Pendant SheepFights combats encore, un mouton par héros prend le premier
        /// coup d'ange à sa place ; ni à la Révélation, ni au combat final. Public.
        public int SheepFights;
        /// Au combat final : pour chaque siège, l'identifiant du héros dans le combat, ou
        /// ArcanaCombat.BossPlayerId pour celui qui tient Melchisédech.
        public int[] FinalSeats;

        public ArcanaRun(ArcanaCatalog catalog, Rng rng) { Catalog = catalog; Rng = rng; }

        public void AddPlayer(string classId, string name = null)
        {
            HeroLoadout l = HeroLoadout.Starter(Catalog, classId, name);
            l.Hp = Catalog.Classes[classId].MaxHp;
            Party.Add(l);
        }

        public void PickPossessed()
        {
            SetPossessed(Rng.Next(Party.Count));
        }

        /// Combien de fois Melchisédech est entré dans une âme depuis le début de la partie (le premier tirage compris). Un nouvel hôte
        /// (tribunal, Jugement, Révélation, pacte du Diable, complot), même la même âme reprise, retrouve tous ses sabotages de la carte
        /// (Loïc, 20 décembre : « quand il y a un nouveau traître, il faut reset les sabotages » ; ArcanaGame.SabSync).
        public int Possessions;

        public void SetPossessed(int player)
        {
            Possessions++;
            NewHost();
            Possessed = player;
            if (FirstPossessed < 0) FirstPossessed = player;
            for (int i = 0; i < Party.Count; i++) Party[i].Possessed = i == Possessed;
        }

        public int MaxHpOf(int player) => Party[player].MaxHp > 0 ? Party[player].MaxHp : Catalog.Classes[Party[player].ClassId].MaxHp;

        private void HealPlayer(int player, int n) => Party[player].Hp = Math.Min(MaxHpOf(player), Party[player].Hp + n);

        public ArcanaCombat StartCombat(string encounterId)
        {
            Balance b = Catalog.Balance;
            Encounter enc = Catalog.Encounters[encounterId];
            var k = new ArcanaCombat(Catalog, Rng) { Dime = DimeGauge, Cats = Cats };
            foreach (HeroLoadout l in Party)
            {
                if (l.InPrison) { k.AddHero(CellLoadout(l)); CellFights++; continue; }   // en prison : ses affaires l'attendent au greffe (ArcanaPrison.cs)
                k.AddHero(l); l.FirstTurnEnergy = 0; l.VoiceDelta = 0; if (l.AnointFights > 0) l.AnointFights--;
            }
            foreach (string id in Pending.ToList())
            {
                PossessedBuy buy = Catalog.Buys[id];
                switch (buy.Kind)
                {
                    case BuyKind.Benir: k.FoeHpBonusPercent += b.BlessHpPercent; break;
                    case BuyKind.Aiguiser: k.FoeForceBonus += b.SharpenForce; break;
                    case BuyKind.Renfort: k.ExtraFoes.Add(b.ReinforceFoe); break;
                    case BuyKind.Sacre:
                        if (!enc.Elite && !enc.Boss) continue;
                        k.FoeHpBonusPercent += b.CrownHpPercent; k.GuardianArmor += b.CrownArmor;
                        break;
                    default: continue;
                }
                Pending.Remove(id);
            }
            // Le premier combat de la partie : chacun n'a que son jeu de départ (et son bagage), les anges sont adoucis.
            if (Fights == 0 && !enc.Boss) { k.EaseHpPercent = b.FirstFightHp; k.EaseDamagePercent = b.FirstFightDamage; }
            Fights++;
            if (Steps >= 0) { int w = Walked >= 0 ? Walked : Steps * 3; k.AwakeHpPercent = AwakeHpAt(b, w); k.AwakeDamagePercent = AwakeDamageAt(b, w); }
            if (ChairFights > 0) { ChairFights--; k.ChairHit = ChairHit; k.ChairsLeft = ChairFights; }
            if (QuietFights > 0) { QuietFights--; k.Quiet = true; }
            if (SheepFights > 0) { SheepFights--; k.Flock = true; k.FlockLeft = SheepFights; }
            _wagered = Wager;
            if (Wager) { k.WagerHpPercent = b.WagerHpPercent; k.WagerDamagePercent = b.WagerDamagePercent; Wager = false; }
            Objective = null;
            if (Eyes)
            {
                // les trois yeux : plus d'objectif secret ni de Voix ; le possédé a ici ses yeux de combat encore fermés à cet étage (ArcanaEyes.cs)
                k.EyesMode = true;
                bool shut = Possessed >= 0 && Party[Possessed].InPrison;   // un possédé en prison n'ouvre aucun œil en combat
                if (!shut && EyeReady(EyeFrappe)) k.EyesLeft.Add(ShadowOp.OeilFrappe);
                if (!shut && EyeReady(EyeReveil)) k.EyesLeft.Add(ShadowOp.OeilReveil);
                foreach (HeroUnit h in k.Heroes) h.Voices = h.Possessed ? k.EyesLeft.Count : 0;
            }
            else if (Possessed >= 0 && Catalog.Objectives.Count > 0)
            {
                List<Objective> pool = Catalog.Objectives.Values.Where(o => (o.Kind != ObjectiveKind.Chute || Party.Count > 1) && (o.Kind != ObjectiveKind.Silence || b.Assault)).ToList();
                Objective = pool[Rng.Next(pool.Count)];
            }
            k.Start(encounterId);
            return k;
        }

        /// L'objectif secret du possédé est-il réussi ? (à lire à la fin du combat)
        public bool ObjectiveMet(ArcanaCombat k)
        {
            if (Objective == null || Possessed < 0 || !k.Won) return false;
            Balance b = Catalog.Balance;
            switch (Objective.Kind)
            {
                case ObjectiveKind.Chute: return k.EverDowned.Any(id => id != Possessed);
                case ObjectiveKind.Lenteur: return k.Round >= (k.Encounter.Elite || k.Encounter.Boss ? b.ObjectiveSlowRoundsBoss : b.ObjectiveSlowRounds);
                case ObjectiveKind.Silence: return k.GrandArcanes == 0;
                case ObjectiveKind.Saignee: return k.HeroHpLost * 100 >= k.Heroes.Sum(h => h.MaxHp) * b.ObjectiveBleedPercent;
                case ObjectiveKind.Indemne:
                    {
                        HeroUnit me = k.Hero(Possessed);
                        return me != null && me.Alive && k.Heroes.Where(h => h != me).All(h => h.Hp * me.MaxHp < me.Hp * h.MaxHp);
                    }
                default: return false;
            }
        }

        /// Après un combat. Gagné : les PV restent (plus de soin : Balance.HealAfterFightPercent = 0), un héros tombé revient à 1 PV, un peu d'argent,
        /// et la Dîme du possédé monte (le temps qui passe, plus son objectif s'il l'a réussi).
        /// Perdu : tous les héros sont tombés, le possédé gagne la partie.
        public CombatReport AfterCombat(ArcanaCombat k)
        {
            Balance b = Catalog.Balance;
            var rep = new CombatReport { Won = k.Won };
            if (!k.Won) { Outcome = RunOutcome.Possessed; return rep; }
            if (k.Boss != null) { Outcome = RunOutcome.Table; return rep; }
            rep.Gold = k.Encounter.Boss ? b.GoldBoss : k.Encounter.Elite ? b.GoldElite : b.GoldPerFight;
            OfferTier = k.Encounter.Boss ? 2 : k.Encounter.Elite ? 1 : 0;
            if (_wagered) { OfferTier = Math.Min(2, OfferTier + 1); rep.Gold += b.WagerGold; rep.WagerWon = true; _wagered = false; }
            for (int i = 0; i < Party.Count; i++)
            {
                if (k.Heroes[i].Cell) { rep.SelfBled.Add(0); rep.BledBack.Add(0); Party[i].Gold += rep.Gold; continue; }   // en prison : ni blessure, ni relique
                int max = k.Heroes[i].MaxHp;
                int back = b.SelfBleedFastRounds <= 0 || k.Round <= b.SelfBleedFastRounds ? k.Heroes[i].SelfBled * b.SelfBleedReturnPercent / 100 : 0;
                int before = Math.Max(1, k.Heroes[i].Hp) + max * b.HealAfterFightPercent / 100 + k.Heroes[i].Power(PassiveKind.HealAfterFight);
                Party[i].Hp = Math.Min(max, before + back);
                rep.SelfBled.Add(k.Heroes[i].SelfBled); rep.BledBack.Add(Math.Max(0, Party[i].Hp - Math.Min(max, before)));
                Party[i].Belly = k.Heroes[i].Belly;
                if (Party[i].DejaVu > 0) Party[i].DejaVu--;   // Les Backrooms : un combat de moins à vivre deux fois
                Party[i].Gold += rep.Gold;
                RelicsAfterCombat(i, k.Encounter.Elite || k.Encounter.Boss);
                foreach (CardInst lost in k.Heroes[i].Cut) Party[i].Deck.Remove(lost);
            }
            FiolesAfterCombat(k, rep);
            if (Possessed >= 0 && Eyes) Reign++;   // les trois yeux : plus de Dîme ni d'objectif
            else if (Possessed >= 0)
            {
                rep.ObjectiveDone = ObjectiveMet(k);
                rep.DimeGained = b.DimePerCombat + (rep.ObjectiveDone ? b.DimePerObjective : 0);
                Dime += rep.DimeGained;
                DimeGauge += rep.DimeGained;
                Reign++;
            }
            Objective = null;
            return rep;
        }

        // ---------- La boutique secrète du possédé ----------

        /// Ce que le possédé peut encore acheter (les Sceaux ne s'achètent qu'une fois).
        public List<PossessedBuy> Shop() => Catalog.Buys.Values.Where(x => !(x.Seal && Seals.Contains(x.Id)) && !(x.Kind == BuyKind.Voix && Possessed >= 0 && Party[Possessed].VoiceDelta > 0)).ToList();

        public bool Buy(int player, string buyId)
        {
            if (player != Possessed || Possessed < 0 || !Catalog.Buys.TryGetValue(buyId, out PossessedBuy buy)) return false;
            if (Eyes || Dime < buy.Cost) return false;
            if (buy.Seal && Seals.Contains(buy.Id)) return false;
            if (buy.Kind == BuyKind.Voix && Party[Possessed].VoiceDelta > 0) return false;
            Dime -= buy.Cost;
            if (buy.Seal) Seals.Add(buy.Id);
            else if (buy.Kind == BuyKind.Voix) Party[Possessed].VoiceDelta += 1;
            else Pending.Add(buy.Id);
            return true;
        }

        // ---------- Le combat final ----------

        /// « Pour toujours » : celui qui a été possédé au début l'est encore, sans jamais avoir été démasqué ni vendu par le Diable.
        public bool Covenant => Possessed >= 0 && Exorcisms == 0 && Sales == 0 && Possessed == FirstPossessed;

        /// Ce que Melchisédech emporte au combat final : le Règne de son hôte, ses Sceaux, sa Dîme restante.
        public BossLoadout FinalLoadout()
        {
            Balance b = Catalog.Balance;
            var bl = new BossLoadout { Player = Possessed };
            if (Chapter > 0) { bl.TierHpPercent = b.FinalLongHpPercent; bl.TierDamagePercent = b.FinalLongDamagePercent; }
            else { bl.TierHpPercent = b.FinalShortHpPercent; bl.TierDamagePercent = b.FinalShortDamagePercent; }
            if (Steps >= 0) { int awake = Math.Max(Steps, b.AwakeFinalMin); bl.TierHpPercent = b.AwakeFinalHp + awake * b.AwakeFinalHpStep; bl.TierDamagePercent = b.AwakeFinalDamage + awake * b.AwakeFinalDamageStep; }
            int reign = Eyes ? 0 : Math.Min(Reign, b.ReignMax);
            if (Eyes)
            {
                // les trois yeux : plus de bonus invisibles (Règne, Alliance, Dîme, Sceaux). Les yeux qui lui restent sont dans sa main dès le premier tour.
                bl.BaseHp = b.EyesFinalHp;
                bl.EyeCards.AddRange(FinalEyeCards());
                int n = bl.EyeCards.Count;
                bl.Notes.Add(n == 0 ? "Melchisedec a perdu ses trois yeux. Il se bat à l'aveugle."
                    : n == EyeCount ? "Melchisedec ouvre une dernière fois ses trois yeux : ils sont dans sa main dès le premier tour."
                    : "Melchisedec ouvre une dernière fois " + (n == 1 ? "le seul œil qui lui reste" : "les deux yeux qui lui restent") + " : " + string.Join(" et ", bl.EyeCards.Select(id => Catalog.BossCards[id].Name)) + ", dans sa main dès le premier tour.");
                bl.Short.Add(n == 0 ? "Melchisedec n'a plus aucun œil." : n == 1 ? "Un seul œil dans sa main, dès le premier tour."
                    : (n == EyeCount ? "Ses trois yeux" : "Deux yeux") + " dans sa main, dès le premier tour.");
            }
            if (reign > 0)
            {
                bl.HpPercent += reign * b.ReignHpPercent;
                bl.Notes.Add("Règne de " + reign + " combat" + (reign > 1 ? "s" : "") + " sans être démasqué : +" + reign * b.ReignHpPercent + " % de PV.");
            }
            if (Covenant && !Eyes)
            {
                bl.Force += b.CovenantForce;
                bl.ExtraCards.Add(b.CovenantCard);
                bl.Notes.Add("Pour toujours, jamais démasqué depuis le début : +" + b.CovenantForce + " Force et la carte « " + Catalog.BossCards[b.CovenantCard].Name + " ».");
            }
            if (Dime > 0 && !Eyes)
            {
                bl.HpPercent += Dime * b.UnspentDimeHpPercent;
                bl.Notes.Add("Dîme non dépensée (" + Dime + ") : +" + Dime * b.UnspentDimeHpPercent + " % de PV.");
            }
            foreach (string id in Eyes ? new List<string>() : Seals)
            {
                PossessedBuy s = Catalog.Buys[id];
                switch (s.Kind)
                {
                    case BuyKind.SceauChair: bl.HpPercent += b.SealFleshPercent; break;
                    case BuyKind.SceauColere: bl.Force += b.SealWrathForce; break;
                    case BuyKind.SceauHate: bl.FirstTurnEnergy += 1; bl.ExtraDraw += 1; break;
                    case BuyKind.SceauTrone: bl.Escort.Add(b.SealThroneEscort); break;
                    case BuyKind.SceauSilence: bl.ArcaneShields += Catalog.Balance.Assault ? 1 : Catalog.Balance.SilenceMarks; break;
                }
                bl.Notes.Add(s.Name + " : " + s.Text);
            }
            if (Fez >= 0 && Fez == Possessed)
            {
                for (int i = 0; i < b.FezBossCards; i++) bl.ExtraCards.Add(b.FezBossCard);
                bl.FirstTurnEnergy += b.FezBossEnergy;
                bl.HpPercent += b.FezBossHpPercent;
                bl.Notes.Add("Le Fez : les habits ont un chapeau, maintenant. La table l'a posé sur la tête du possédé : " + b.FezBossCards + " cartes « " + Catalog.BossCards[b.FezBossCard].Name + " », " + b.FezBossEnergy + " énergie de plus au premier tour et +" + b.FezBossHpPercent + " % de PV.");
                bl.Short.Add("Tu portes le Fez : +" + b.FezBossEnergy + " énergie au premier tour et +" + b.FezBossHpPercent + " % de PV.");
            }
            else if (Fez >= 0)
            {
                bl.FezPlayer = Fez; bl.TableEnergy = b.FezTableEnergy; bl.TableDraw = b.FezTableDraw; bl.TableHeal = b.FezTableHeal;
                bl.TableNotes.Add("Le Fez : vous êtes venus coiffés. C'est poli. " + Party[Fez].Name + " le porte, et il est resté loyal : chaque héros a " + b.FezTableEnergy + " énergie et " + b.FezTableDraw + " carte de plus au premier tour.");
            }
            if (Possessed >= 0 && Party[Possessed].Relics.Count > 0)
            {
                int n = Party[Possessed].Relics.Count;
                bl.HpPercent += n * b.FinalRelicHpPercent;
                bl.Notes.Add("Les reliques de l'hôte rentrent au Paradis (" + n + ") : +" + n * b.FinalRelicHpPercent + " % de PV.");
                bl.Short.Add((n > 1 ? "Tes " + n + " reliques" : "Ta relique") + " : +" + n * b.FinalRelicHpPercent + " % de PV.");
            }
            if (Possessed >= 0 && b.FinalHostHpPercent.TryGetValue(Party[Possessed].ClassId, out int host)) bl.HpPercent = bl.HpPercent * host / 100;
            // Les cartes d'hôte (demande de Loïc du 12 décembre) : ce que Melchisédech a pris au héros qui le porte entre dans son jeu.
            if (Possessed >= 0 && Catalog.HostDeck.TryGetValue(Party[Possessed].ClassId, out List<string> hostCards) && hostCards.Count > 0)
            {
                bl.HostClass = Party[Possessed].ClassId;
                bl.Notes.Add("Il porte " + Catalog.Classes[bl.HostClass].Name + " : " + string.Join(" et ", hostCards.Distinct().Select(id => "« " + Catalog.BossCards[id].Name + " »")) + " entrent dans son jeu.");
                bl.Short.Add("En plus : " + string.Join(" et ", hostCards.Distinct().Select(id => Catalog.BossCards[id].Name)) + ".");
            }
            return bl;
        }

        /// Le combat final. Celui qui est possédé à ce moment-là quitte la table et tient Melchisédech ;
        /// les autres l'affrontent. Sans possédé (partie d'entraînement), Melchisédech est joué par le jeu.
        public ArcanaCombat StartFinal()
        {
            if (Possessed < 0) return StartCombat("diable");
            var k = new ArcanaCombat(Catalog, Rng) { Dime = DimeGauge, Cats = Cats };
            FinalSeats = new int[Party.Count];
            for (int i = 0; i < Party.Count; i++)
            {
                if (i == Possessed) { FinalSeats[i] = ArcanaCombat.BossPlayerId; continue; }
                HeroLoadout l = Party[i];
                FinalSeats[i] = k.AddHero(l).Id;
                l.FirstTurnEnergy = 0; l.VoiceDelta = 0; if (l.AnointFights > 0) l.AnointFights--;
            }
            Objective = null;
            BossLoadout bl = FinalLoadout();
            if (bl.FezPlayer >= 0) bl.FezHero = FinalSeats[bl.FezPlayer];
            k.StartFinal(bl);
            return k;
        }

        /// La Révélation (demande de Loïc du 12 décembre : « il faut que le héros qui se révèle et qui va affronter les autres joueurs, le
        /// fasse avec son deck, pas celui de Melchisédech »). Le possédé quitte la table et l'affronte avec SON deck, ses reliques et ses
        /// fioles ; pool : sa réserve de PV pour ce combat (celle d'un adversaire de toute une table, pas celle d'un héros).
        /// FinalSeats dit, comme au combat final, quel héros de la table tient chaque siège (BossPlayerId : le révélé).
        public ArcanaDuel StartDuel(int pool)
        {
            if (Possessed < 0) return null;
            var table = new ArcanaCombat(Catalog, Rng) { Dime = DimeGauge };
            var solo = new ArcanaCombat(Catalog, Rng);
            FinalSeats = new int[Party.Count];
            for (int i = 0; i < Party.Count; i++)
            {
                if (i == Possessed) { FinalSeats[i] = ArcanaCombat.BossPlayerId; continue; }
                HeroLoadout l = Party[i];
                FinalSeats[i] = table.AddHero(l).Id;
                l.FirstTurnEnergy = 0; l.VoiceDelta = 0; if (l.AnointFights > 0) l.AnointFights--;
            }
            Objective = null;
            HeroLoadout me = Party[Possessed];
            HeroUnit rogue = solo.AddHero(me);
            me.FirstTurnEnergy = 0; me.VoiceDelta = 0; if (me.AnointFights > 0) me.AnointFights--;
            // il ne se cache plus : plus de Voix. Sa réserve de PV est celle d'un adversaire de toute une table, pas celle d'un héros.
            rogue.Possessed = false; rogue.Voices = 0;
            pool = Math.Max(1, pool);
            rogue.MaxHp = pool; rogue.Hp = pool; rogue.StartHp = pool;
            var d = new ArcanaDuel(table, solo);
            d.Start(rogue, me.Name + ", révélé");
            return d;
        }

        /// Après une Révélation gagnée par la table : ce que le combat a changé chez chacun reste (PV, fioles bues, Ventre, cartes coupées).
        public void AfterDuel(ArcanaDuel d)
        {
            if (d == null || FinalSeats == null) return;
            for (int i = 0; i < Party.Count; i++)
            {
                HeroUnit h = FinalSeats[i] == ArcanaCombat.BossPlayerId ? d.Rogue : d.Table.Hero(FinalSeats[i]);
                if (h == null) continue;
                HeroLoadout l = Party[i];
                if (h != d.Rogue) l.Hp = Math.Max(1, h.Hp);
                l.Belly = h.Belly;
                l.Fioles = h.Fioles.Select(f => f.Id).ToList();
                foreach (CardInst lost in h.Cut) l.Deck.Remove(lost);
            }
        }

        /// Genre du dernier combat gagné : 0 ordinaire, 1 élite, 2 boss de chapitre. Décide des chances de rareté des souvenirs.
        public int OfferTier;
        /// Par joueur : nombre d'écrans de souvenirs de suite sans Rare ou mieux.
        public readonly Dictionary<int, int> Pity = new Dictionary<int, int>();

        public static readonly Rarity[] Tiers = { Rarity.Commune, Rarity.PeuCommune, Rarity.Rare, Rarity.Legendaire, Rarity.Mythique };

        /// Chances (pour mille) de chaque rareté pour ce joueur à ce moment, malchance comprise.
        public int[] RarityOdds(int player, int tier)
        {
            Balance b = Catalog.Balance;
            int[] odds = (int[])(tier >= 2 ? b.RarityBoss : tier == 1 ? b.RarityElite : b.RarityNormal).Clone();
            int shift = Math.Min(odds[0], (Pity.TryGetValue(player, out int p) ? p : 0) * b.RarityPity);
            odds[0] -= shift; odds[2] += shift;
            return odds;
        }

        /// Trois souvenirs proposés à un joueur, tous de sa classe. Plus un souvenir est rare, plus il est dur à obtenir :
        /// les chances dépendent du combat qu'on vient de gagner (ordinaire, élite, boss). Parfois une carte louche.
        public List<ArcanaCard> Offers(int player) => Offers(player, OfferTier);

        public List<ArcanaCard> Offers(int player, int tier)
        {
            HeroClass cls = Catalog.Classes[Party[player].ClassId];
            Balance b = Catalog.Balance;
            var offers = new List<ArcanaCard>();
            List<string> loot = LootOf(cls);
            List<ArcanaCard> clean = loot.Select(id => Catalog.Cards[id]).Where(d => !d.Louche).ToList();
            List<ArcanaCard> louche = loot.Select(id => Catalog.Cards[id]).Where(d => d.Louche).ToList();
            int[] odds = RarityOdds(player, tier);
            int total = odds.Sum();
            int guard = 0;
            int want = b.RewardOffers + RelicsOf(player).Sum(r => r.Sum(RelicKind.ExtraOffer));
            // Le fil rouge : les premiers souvenirs proposés sont du style du joueur, pour que son plan de jeu se monte vite.
            string style = b.StyleOffers > 0 ? StyleOf(player) : null;
            while (offers.Count < want && guard++ < 200)
            {
                int roll = Rng.Next(total), i = 0;
                while (i < odds.Length - 1 && roll >= odds[i]) { roll -= odds[i]; i++; }
                List<ArcanaCard> pool = clean.Where(d => d.Rarity == Tiers[i] && !offers.Contains(d)).ToList();
                if (style != null && offers.Count < b.StyleOffers)
                {
                    List<ArcanaCard> mine = pool.Where(d => d.InStyle(style)).ToList();
                    // Pas de carte de ce style à cette rareté : la plus proche.
                    if (mine.Count == 0 && guard > 20) mine = clean.Where(d => d.InStyle(style) && !offers.Contains(d) && Math.Abs(ArcanaCombat.RarityRank(d.Rarity) - ArcanaCombat.RarityRank(Tiers[i])) <= 1).ToList();
                    if (mine.Count == 0 && guard <= 60) continue;
                    if (mine.Count > 0) pool = mine;
                }
                if (pool.Count == 0) continue;
                offers.Add(pool[Rng.Next(pool.Count)]);
            }
            bool good = offers.Any(d => ArcanaCombat.RarityRank(d.Rarity) >= 3);
            Pity[player] = good ? 0 : (Pity.TryGetValue(player, out int p) ? p : 0) + 1;
            if (louche.Count > 0 && offers.Count > 0 && Rng.Next(100) < b.LoucheOfferPercent)
            {
                // La carte louche prend la place du souvenir le moins rare : elle ne vole jamais un Légendaire.
                // Elle ne prend pas non plus la place du souvenir du fil rouge.
                int keep = style != null ? Math.Min(b.StyleOffers, offers.Count - 1) : 0;
                int low = Enumerable.Range(keep, offers.Count - keep).OrderBy(q => ArcanaCombat.RarityRank(offers[q].Rarity)).First();
                offers[low] = louche[Rng.Next(louche.Count)];
            }
            return offers;
        }

        /// Donne à ce joueur le souvenir interdit de sa classe (une seule fois par partie et par joueur).
        /// Le déroulé décide quand : tard, sur le boss qui porte l'œil de ce héros.
        public ArcanaCard GiveForbidden(int player)
        {
            string id = Catalog.Classes[Party[player].ClassId].Forbidden;
            if (id == null || Party[player].Deck.Any(x => x.Def.Id == id) || ForbiddenGiven.Contains(player)) return null;
            ForbiddenGiven.Add(player);
            ArcanaCard card = Catalog.Cards[id];
            Party[player].Deck.Add(new CardInst { Def = card });
            return card;
        }
        public readonly HashSet<int> ForbiddenGiven = new HashSet<int>();

        /// Qui porte le Fez (index du joueur), ou -1. Il le garde jusqu'au combat final, même si la possession change de tête.
        public int Fez = -1;

        public void Take(int player, ArcanaCard card) => Party[player].Deck.Add(new CardInst { Def = card });

        public void Rest(int player)
        {
            int max = MaxHpOf(player);
            Party[player].Hp = Math.Min(max, Party[player].Hp + max * Catalog.Balance.HotelHealPercent / 100 + RelicsOf(player).Sum(r => r.Sum(RelicKind.HotelHeal)));
        }

        /// Chez le Colporteur : une mention se paie.
        public bool BuyMention(int player, int deckIndex, string mentionId)
        {
            int price = Catalog.Balance.MentionPrice;
            if (Party[player].Gold < price || !SetMention(player, deckIndex, mentionId)) return false;
            Party[player].Gold -= price;
            return true;
        }

        /// « Le Grand Oubli » (bazar de Salem) : le joueur ne garde que les cartes aux places keep, toutes différentes, exactement
        /// Balance.TrimKeep, son deck en ayant plus. L'ordre du deck est gardé. Faux si la liste ne va pas : rien n'est touché.
        public bool Trim(int player, IList<int> keep)
        {
            HeroLoadout l = Party[player];
            int n = Catalog.Balance.TrimKeep;
            if (keep == null || n <= 0 || l.Deck.Count <= n || keep.Count != n) return false;
            var set = new HashSet<int>();
            foreach (int i in keep) if (i < 0 || i >= l.Deck.Count || !set.Add(i)) return false;
            var kept = new List<CardInst>(n);
            for (int i = 0; i < l.Deck.Count; i++) if (set.Contains(i)) kept.Add(l.Deck[i]);
            l.Deck.Clear(); l.Deck.AddRange(kept);
            return true;
        }

        /// Ce que le Grand Oubli garderait pour ce joueur : la proposition que l'écran coche d'avance, et le choix des robots.
        /// Les Balance.TrimKeep meilleures cartes, en places du deck, dans l'ordre du deck. Une Malédiction part toujours, une carte louche
        /// part chez un loyal (le possédé garde les siennes) ; ensuite la rareté, l'amélioration, son style, une Mention. Il garde au moins
        /// TrimMinAttacks attaques et TrimMinGuards parades quand il en a. Vide si le deck n'a pas plus de TrimKeep cartes.
        public List<int> TrimHint(int player)
        {
            HeroLoadout l = Party[player];
            int n = Catalog.Balance.TrimKeep;
            var r = new List<int>();
            if (n <= 0 || l.Deck.Count <= n) return r;
            string style = StyleOf(player);
            bool poss = player == Possessed;
            int Score(CardInst c)
            {
                ArcanaCard d = c.Def;
                if (d.Kind == CardKind.Malediction) return -1000;
                if (d.Louche && !poss) return -500;
                int s;
                switch (d.Rarity)
                {
                    case Rarity.Depart: s = 0; break;
                    case Rarity.Commune: s = 20; break;
                    case Rarity.PeuCommune: s = 30; break;
                    case Rarity.Rare: case Rarity.Atout: s = 40; break;
                    case Rarity.Legendaire: s = 60; break;
                    case Rarity.Mythique: s = 70; break;
                    default: s = 25; break;
                }
                if (c.Up) s += 15;
                if (style != null && d.InStyle(style)) s += 25;
                if (c.Mention != null) s += 8;
                if (d.Kind == CardKind.Pouvoir) s += 5;
                return s;
            }
            List<int> order = Enumerable.Range(0, l.Deck.Count).OrderByDescending(i => Score(l.Deck[i])).ThenBy(i => i).ToList();
            var keep = new HashSet<int>(order.Take(n));
            // une main jouable : assez d'attaques et de parades, prises dans le reste, à la place des cartes gardées les moins bonnes d'un autre genre
            foreach (var (kind, min) in new[] { (CardKind.Attaque, TrimMinAttacks), (CardKind.Parade, TrimMinGuards) })
            {
                int have = keep.Count(i => l.Deck[i].Def.Kind == kind);
                foreach (int add in order.Where(i => !keep.Contains(i) && l.Deck[i].Def.Kind == kind && Score(l.Deck[i]) > -500).ToList())
                {
                    if (have >= min) break;
                    int drop = -1;
                    for (int q = order.Count - 1; q >= 0 && drop < 0; q--)
                    {
                        int i = order[q];
                        CardKind k = l.Deck[i].Def.Kind;
                        if (!keep.Contains(i) || k == kind) continue;
                        if (k == CardKind.Attaque && keep.Count(j => l.Deck[j].Def.Kind == CardKind.Attaque) <= TrimMinAttacks) continue;
                        if (k == CardKind.Parade && keep.Count(j => l.Deck[j].Def.Kind == CardKind.Parade) <= TrimMinGuards) continue;
                        drop = i;
                    }
                    if (drop < 0) break;
                    keep.Remove(drop); keep.Add(add); have++;
                }
            }
            r.AddRange(keep.OrderBy(i => i));
            return r;
        }
        public const int TrimMinAttacks = 6, TrimMinGuards = 5;

        public bool Upgrade(int player, int deckIndex)
        {
            CardInst c = Party[player].Deck[deckIndex];
            if (c.Up || c.Def.Kind == CardKind.Malediction) return false;
            c.Up = true;
            return true;
        }

        public bool SetMention(int player, int deckIndex, string mentionId)
        {
            CardInst c = Party[player].Deck[deckIndex];
            Mention m = Catalog.Mentions[mentionId];
            if (c.Mention != null || !MentionFits(c.Def, m)) return false;
            c.Mention = m;
            return true;
        }

        public static bool MentionFits(ArcanaCard d, Mention m)
        {
            if (d.Kind == CardKind.Malediction || d.Kind == CardKind.Pouvoir) return false;
            switch (m.Kind)
            {
                // Refonte du 10 décembre : une carte à 1 ne descend plus à 0 (voir ArcanaCombat.Reduced).
                case MentionKind.Vive: return d.Cost >= 2 && !d.CostX;
                case MentionKind.Lourde: return d.Effects.Any(f => (f.Op == Op.Damage || f.Op == Op.Armor) && f.Amount > 0);
                case MentionKind.Veilleuse: return !d.Retain;
                // Toujours en main au début d'un combat (13 décembre) : elle ne vise plus personne, toute attaque ou parade la prend.
                case MentionKind.Marquee: return true;
                case MentionKind.Vorace: return d.Aim == Aim.Enemy && d.Effects.Any(f => f.Op == Op.Damage);
                case MentionKind.Brouillonne: return d.Aim == Aim.Enemy && d.Cost >= 2;
                default: return false;
            }
        }

        /// Applique le verdict du tribunal.
        /// Possédé trouvé : il est délivré, la table souffle, la jauge de Dîme recule d'un cran, et
        /// Melchisédech entre dans une autre âme. Le nouvel hôte repart avec un Règne à zéro et la moitié
        /// de la bourse ; les Sceaux déjà achetés restent (le délivré sait lesquels, et peut le dire).
        /// Innocent condamné : il reçoit l'Opprobre, et la Dîme monte.
        public void ApplyVerdict(TribunalResult r)
        {
            if (!r.Convicted) return;
            Balance b = Catalog.Balance;
            if (r.WasPossessed)
            {
                Exorcisms++;
                FormerPossessed.Add(Possessed);
                if (Eyes) BurstEye();   // démasqué : Melchisédech perd un œil pour le combat final (LastBurst)
                else
                {
                    DimeGauge = Math.Max(0, DimeGauge - 1);
                    Dime /= Math.Max(1, b.DimeInheritDivisor);
                }
                Reign = 0;
                Party[Possessed].VoiceDelta = 0;
                for (int i = 0; i < Party.Count; i++) Rest(i);
                GiveUnmaskRelics(Possessed, r.Relics, r.Gold);   // une relique puissante pour chacun des autres (Loïc, 20 décembre)
                Possessed = r.NewPossessed; Possessions++; NewHost();
                for (int i = 0; i < Party.Count; i++) Party[i].Possessed = i == Possessed;
                if (Fez >= 0 && Fez == Possessed) { r.WhisperTo = Fez; r.Whisper = Catalog.Balance.FezMovedLine; }
            }
            else
            {
                WrongVerdicts++;
                if (Eyes) RegainEye();   // un innocent condamné : Melchisédech retrouve un œil (LastRegain)
                else
                {
                    Dime += b.DimeWrongVerdict;
                    DimeGauge += b.DimeWrongVerdict;
                }
                Party[r.Accused].Deck.Add(new CardInst { Def = Catalog.Cards["opprobre"] });
            }
        }
    }
}
