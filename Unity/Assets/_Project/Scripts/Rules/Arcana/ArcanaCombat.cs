using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Combat à deck : pioche, main, défausse, énergie. Tous les héros jouent pendant la même phase,
    /// dans l'ordre qu'ils veulent, puis les monstres agissent.
    public sealed partial class ArcanaCombat
    {
        public const int FoeIdBase = 100;

        public readonly ArcanaCatalog Catalog;
        public readonly Balance B;
        public readonly Rng Rng;
        public readonly List<HeroUnit> Heroes = new List<HeroUnit>();
        public readonly List<FoeUnit> Foes = new List<FoeUnit>();
        public readonly List<ArcanaEvent> Log = new List<ArcanaEvent>();
        public Encounter Encounter;
        public int Round;
        public bool Over;
        public bool Won;
        public int ExhaustedByAnyone;
        public int GrandArcanes;
        /// PV perdus par les héros pendant ce combat, et qui est tombé au moins une fois (objectifs du possédé).
        public int HeroHpLost;
        public readonly HashSet<int> EverDowned = new HashSet<int>();
        public readonly List<int> LouchePlayedBy = new List<int>();
        /// Achats du possédé pour ce combat : à régler AVANT Start.
        public int FoeHpBonusPercent;
        /// L'Éveil (grande carte) : s'ils sont au-dessus de 0, ces deux chiffres remplacent ceux de la rencontre.
        public int AwakeHpPercent, AwakeDamagePercent;
        /// Le premier combat d'une partie est adouci (Balance.FirstFightHp / FirstFightDamage) : on n'y joue que son jeu de départ.
        public int EaseHpPercent = 100, EaseDamagePercent = 100;
        /// Le Pari tenu par la table : anges plus solides et plus forts pour ce combat. Annoncé à tous.
        public int WagerHpPercent;
        public int WagerDamagePercent;
        public int FoeForceBonus;
        public int GuardianArmor;
        public readonly List<string> ExtraFoes = new List<string>();

        private int _cursor;

        public ArcanaCombat(ArcanaCatalog catalog, Rng rng)
        {
            Catalog = catalog; B = catalog.Balance; Rng = rng;
        }

        // ---------- Mise en place ----------

        public HeroUnit AddHero(HeroLoadout l)
        {
            HeroClass cls = Catalog.Classes[l.ClassId];
            var h = new HeroUnit
            {
                Id = Heroes.Count, Name = l.Name ?? cls.Name, Class = cls, MaxHp = l.MaxHp > 0 ? l.MaxHp : cls.MaxHp,
                Possessed = l.Possessed, RobotLimb = l.RobotLimb, LostArm = l.LostArm, Belly = l.Belly, DejaVu = l.DejaVu, Cell = l.InPrison
            };
            h.Hp = l.Hp > 0 ? Math.Min(l.Hp, h.MaxHp) : h.MaxHp;
            h.StartHp = h.Hp;
            h.Voices = l.Possessed ? Math.Max(0, B.VoiceCharges + l.VoiceDelta) : 0;
            h.EnergyNext = l.FirstTurnEnergy + l.Anointed + (l.AnointFights > 0 ? 1 : 0);
            h.Deck.AddRange(l.Deck);
            foreach (string r in l.Relics) if (Catalog.Relics.TryGetValue(r, out Relic rel)) h.Relics.Add(rel);
            foreach (string f in l.Fioles) if (Catalog.Fioles.TryGetValue(f, out Fiole fio)) h.Fioles.Add(fio);
            Heroes.Add(h);
            return h;
        }

        public void Start(string encounterId)
        {
            Encounter = Catalog.Encounters[encounterId];
            int n = Math.Max(1, Math.Min(4, Heroes.Count));
            foreach (string id in Encounter.Foes.Concat(ExtraFoes)) AddFoe(id);
            PrepareHeroes();
            Emit(AEvent.CombatStarted, text: Encounter.Name);
            AnnounceBuys();
            BeginRound();
        }

        private FoeUnit AddFoe(string id, int hpOverride = 0)
        {
            int n = Math.Max(1, Math.Min(4, Heroes.Count));
            Foe def = Catalog.Foes[id];
            int hp = hpOverride > 0 ? hpOverride : Math.Max(1, def.Hp * B.HpByPlayers[n] / 100 * B.FoeHpPercent / 100 * (AwakeHpPercent > 0 ? AwakeHpPercent : Encounter?.HpPercent ?? 100) / 100 * EaseHpPercent / 100);
            hp = hp * (100 + FoeHpBonusPercent + WagerHpPercent) / 100;
            var f = new FoeUnit { Id = FoeIdBase + Foes.Count, Name = def.Name, Def = def, Hp = hp, MaxHp = hp, Force = FoeForceBonus };
            if (def.Unstoppable) f.Armor = GuardianArmor;
            Foes.Add(f);
            TraitInit(f);
            return f;
        }

        private void PrepareHeroes()
        {
            foreach (HeroUnit h in Heroes)
            {
                foreach (CardInst c in h.Deck) { c.Kept = 0; c.Bonus = 0; }
                h.Draw.AddRange(h.Deck);
                Shuffle(h.Draw);
                RelicsPrepare(h);
            }
        }

        /// Ce que la Dîme a payé se voit, mais pas qui a payé.
        private void AnnounceBuys()
        {
            if (WagerHpPercent > 0 || WagerDamagePercent > 0) Emit(AEvent.Voice, amount: WagerHpPercent, vfx: "pari", text: "Le Pari est tenu : les anges ont " + WagerHpPercent + " % de PV en plus et frappent " + WagerDamagePercent + " % plus fort.");
            // les trois yeux : plus de Dîme à payer ; seul le Tour de Garde confié au possédé renforce encore les anges (il a « ouvert la porte » la nuit)
            string who = EyesMode ? "Cette nuit, quelqu'un a ouvert la porte" : "Quelqu'un a payé la Dîme";
            if (FoeHpBonusPercent > 0) Emit(AEvent.Voice, amount: FoeHpBonusPercent, vfx: "dime_benir", text: who + " : les anges ont " + FoeHpBonusPercent + " % de PV en plus.");
            if (FoeForceBonus > 0) Emit(AEvent.Voice, amount: FoeForceBonus, vfx: "dime_aiguiser", text: who + " : les anges frappent plus fort (+" + FoeForceBonus + " Force).");
            if (ExtraFoes.Count > 0) Emit(AEvent.Voice, amount: ExtraFoes.Count, vfx: "dime_renfort", text: who + " : un ange de plus vous attendait.");
            if (GuardianArmor > 0 && Foes.Any(f => f.Def.Unstoppable)) Emit(AEvent.Voice, amount: GuardianArmor, vfx: "dime_sacre", text: who + " : le gardien est sacré (" + GuardianArmor + " Armure).");
        }

        /// La cloche a sonné ce tour : les attaques ennemies frappent tout le monde.
        public int BellRound = -1;
        public bool BellRinging => BellRound == Round;
        /// Celui qui tient la main de ce héros (La Moufle), s'il est encore debout.
        private HeroUnit Holder(HeroUnit t) { HeroUnit o = t.HeldBy >= 0 && t.HeldBy != t.Id ? Hero(t.HeldBy) : null; return o != null && o.Alive && o.HeldBy < 0 ? o : null; }

        public HeroUnit Hero(int id) => id >= 0 && id < Heroes.Count ? Heroes[id] : null;
        public FoeUnit Foe(int id) => Foes.FirstOrDefault(f => f.Id == id);
        /// Les héros debout, face aux anges. Celui qui est en prison (HeroUnit.Cell) n'en est pas : rien ne le touche, et il ne compte pas pour tenir le combat.
        public IEnumerable<HeroUnit> AliveHeroes => Heroes.Where(h => h.Alive && !h.Cell);
        public IEnumerable<FoeUnit> AliveFoes => Foes.Where(f => f.Alive);

        public List<ArcanaEvent> Drain()
        {
            List<ArcanaEvent> r = Log.GetRange(_cursor, Log.Count - _cursor);
            _cursor = Log.Count;
            return r;
        }

        // ---------- Tour ----------

        /// « Le Ciel s'impatiente » (Balance.ImpatienceRound) : un combat qui traîne finit toujours. Avant les intentions, pour qu'elles montrent les coups renforcés.
        private void Impatience()
        {
            bool first = true;
            foreach (FoeUnit f in AliveFoes.ToList())
            {
                f.Force += B.ImpatienceForce;
                Emit(AEvent.Buffed, target: f.Id, amount: B.ImpatienceForce, vfx: "force",
                    text: first && Round == B.ImpatienceRound
                        ? "Le Ciel s'impatiente : à chaque tour, chaque ange gagne " + B.ImpatienceForce + " Force, jusqu'à la fin du combat."
                        : f.Name + " s'impatiente (+" + B.ImpatienceForce + " Force).");
                first = false;
            }
        }

        private void BeginRound()
        {
            Round++;
            Emit(AEvent.RoundStarted, amount: Round, text: "Tour " + Round);
            foreach (FoeUnit f in AliveFoes) { f.ExposedBy = -1; f.RelayBy = -1; f.HitBy.Clear(); f.Sap = 0; }
            PlayedThisRound.Clear();
            KeepDesignated();
            if (B.ImpatienceRound > 0 && Round >= B.ImpatienceRound) Impatience();
            SetIntents();
            foreach (HeroUnit h in Heroes)
            {
                h.Ended = !h.Alive;
                h.EndedByChoice = false;
                if (!h.Alive) continue;
                // L'Armure tombe au début du tour, sauf si une carte dit le contraire. Pour que ce ne soit jamais un mystère :
                // la table lit ce qui est gardé et grâce à quoi (ArmorKept), et l'écran reçoit ce qui tombe (ArmorLost).
                int armorBefore = h.Armor;
                PassiveKind keeper = h.Has(PassiveKind.KeepArmor) ? PassiveKind.KeepArmor : h.Has(PassiveKind.KeepArmorHalf) ? PassiveKind.KeepArmorHalf : PassiveKind.None;
                if (keeper == PassiveKind.KeepArmorHalf) h.Armor /= 2;
                else if (keeper == PassiveKind.None) h.Armor = 0;
                h.KeptArmor = h.Armor; h.KeptArmorBy = h.Armor > 0 ? PassiveSource(h, keeper) : null;
                if (armorBefore > h.Armor) Emit(AEvent.ArmorLost, target: h.Id, amount: armorBefore - h.Armor, vfx: "armure_tombe");
                if (h.Armor > 0)
                    Emit(AEvent.ArmorKept, target: h.Id, amount: h.Armor, vfx: "armure_gardee",
                        text: h.Name + " garde " + h.Armor + " Armure (" + h.KeptArmorBy + (keeper == PassiveKind.KeepArmorHalf ? " : la moitié reste" : " : tout reste") + ").");
                int kept = h.Has(PassiveKind.KeepEnergy) && Round > 1 ? h.Energy : 0;
                h.Energy = Math.Max(0, B.Energy + h.EnergyNext + kept);
                if (h.Has(PassiveKind.LowHpEnergy) && h.Hp * 2 <= h.MaxHp) h.Energy += h.Power(PassiveKind.LowHpEnergy);
                // Le Bras droit : un bras en moins, pas d'énergie un tour sur deux
                if (h.LostArm && Round % 2 == 0) { h.Energy = 0; Emit(AEvent.Cursed, target: h.Id, vfx: "bras_droit", text: h.Name + " n'a qu'un bras : il n'a aucune énergie ce tour."); }
                h.EnergyNext = 0;
                h.TempForce = 0; h.TempThorns = 0; h.BurnOnHit = 0; h.Taunt = false; h.GuardedBy = -1; h.Sealed = false; h.HeldBy = -1; h.RetainAll = false;
                h.FirstCardDone = false; h.DejaVuHit = false; h.ExhaustedThisTurn = false; h.AttackedThisTurn = false;
                h.CardsPlayed = 0; h.AttacksPlayed = 0; h.Swallowed = 0; h.AveuUsed.Clear(); h.EchoNext = 0; h.CreatedThisTurn = 0; h.FormSwitched = false;
                h.Followed.Clear(); h.Avenged.Clear();
                int fast = h.Power(PassiveKind.KeptFast);
                foreach (CardInst c in h.Hand) c.Kept += 1 + (c.Retains ? fast : 0);
                int keptEnergy = h.Power(PassiveKind.KeptEnergy);
                if (keptEnergy > 0 && h.Hand.Count(c => c.Retains) >= 2)
                {
                    h.Energy += keptEnergy;
                    Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: keptEnergy, vfx: "energie", text: h.Name + " gagne " + keptEnergy + " énergie (Chandelier : 2 cartes Veille gardées).");
                }
                int toDraw = Math.Max(0, B.HandSize + h.DrawNext);
                // « Marquée » (demande de Loïc du 13 décembre : « la carte marquée doit être obligatoirement dans ta main quand un combat commence ») :
                // au premier tour, juste avant la pioche, les cartes Marquées passent sur le dessus de la pioche, et la main de départ en prend au moins
                // autant, même s'il y en a plus que la main n'a de place (MaxHand reste le plafond).
                if (Round == 1) toDraw = Math.Max(toDraw, MarkedOnTop(h));
                _turnDraw = true;
                DrawCards(h, toDraw);
                _turnDraw = false;
                int tf = h.Power(PassiveKind.TurnForge);
                if (tf > 0) DoForge(h, tf);
                h.DrawNext = 0;
                int bab = h.Power(PassiveKind.TurnBabiole) + (Round == 1 ? h.Power(PassiveKind.FightBabiole) : 0);
                if (bab > 0) AddCard(h, "babiole", bab, h.Hand);
                int burn = h.Power(PassiveKind.TurnBurnAll);
                if (burn > 0) foreach (FoeUnit f in AliveFoes.ToList()) AddMark(h, f, Suit.Baton, burn);
                if (h.Has(PassiveKind.TurnSummon) && h.Familiar == null) Summon(h, "couleuvre");
                // Les héros à débloquer : les bulles du Poisson éclatent, le Croc du Chien pousse.
                if (h.Bubbles.Count > 0 || h.Has(PassiveKind.TurnBubble) || h.Has(PassiveKind.TurnSlip)) FishTurn(h);
                int tfang = h.Power(PassiveKind.TurnFang);
                if (tfang > 0) GainFang(h, tfang);
                RelicsOnTurn(h);
            }
            foreach (HeroUnit h in AliveHeroes)
            {
                int sanct = h.Power(PassiveKind.WoundedArmorTurn);
                if (sanct > 0) GainArmor(MostWounded(), sanct, false);
            }
            TraitOnRoundStart();
            if (Round == 1 && Quiet) Emit(AEvent.Voice, vfx: "tricycle", text: "Sur la moquette, un tricycle ne fait aucun bruit : les anges passent leur premier tour.");
            if (Round == 1 && ChairHit > 0) ChairsFall();
            if (Round == 1 && Flock) FlockComes();
            if (!CheckEnd() && Boss != null && Boss.Unit.Alive) BossBeginAnnounce();
        }

        /// Les chaises de la télé (mini-jeu « La Chaîne Fantôme », ArcanaRun.ChairFights) : au premier tour, une par ange. ChairHit : 0, aucune.
        public int ChairHit, ChairsLeft;

        private void ChairsFall()
        {
            Emit(AEvent.Voice, amount: ChairHit, vfx: "chaises", text: "Les chaises vous ont suivis : une par ange." + (ChairsLeft > 1 ? " Elles reviendront " + ChairsLeft + " fois." : ChairsLeft == 1 ? " Elles reviendront une fois." : " C'était la dernière fois."));
            foreach (FoeUnit f in AliveFoes.ToList()) LoseHp(f, ChairHit, "chaise", "Une chaise tombe sur " + f.Name + " : " + ChairHit + ".");
        }

        /// La table est arrivée sans bruit (mini-jeu « Pas Très Brillant », ArcanaRun.QuietFights) : au premier tour, aucun ange ne fait rien.
        public bool Quiet;
        private bool Surprised => Quiet && Round == 1;

        /// Les moutons de M suivent la table (mini-jeu « MAnon », ArcanaRun.SheepFights) : un par héros. FlockLeft : combien de combats encore, après celui-ci.
        public bool Flock; public int FlockLeft;

        private void FlockComes()
        {
            foreach (HeroUnit h in AliveHeroes) h.Sheep = true;
            Emit(AEvent.Voice, amount: FlockLeft, vfx: "moutons", text: "Un mouton protège chaque héros : le premier coup est pour lui." + (FlockLeft > 1 ? " Encore " + FlockLeft + " combats." : FlockLeft == 1 ? " Encore un combat." : " C'est la dernière fois."));
        }

        /// Le premier coup d'ange est pour le mouton. C'était prévu.
        private bool SheepTakes(FoeUnit f, HeroUnit t, int amount)
        {
            if (!t.Sheep || amount <= 0) return false;
            t.Sheep = false;
            Emit(AEvent.Buffed, actor: f.Id, target: t.Id, amount: amount, vfx: "mouton", text: "Un mouton prend le coup à la place de " + t.Name + " (" + amount + "). Il dit que c'était prévu.");
            Emit(AEvent.Damaged, actor: f.Id, target: t.Id, amount: 0, vfx: "coup_ange", text: null);
            return true;
        }

        private static readonly Move Asleep = new Move { Op = MoveOp.Wait };

        private void SetIntents()
        {
            TraitRoundSetup();
            foreach (FoeUnit f in AliveFoes)
            {
                Foe d = f.Def;
                if (Boss != null && Boss.Unit == f) { f.Intent = null; f.IntentTarget = -1; continue; }
                if (Duel != null) { f.Intent = Asleep; f.Shape = Asleep; f.IntentTarget = -1; continue; }   // un corps, une ombre : rien à annoncer
                if (!f.Enraged && d.EnrageBelowPercent > 0 && f.Hp * 100 <= f.MaxHp * d.EnrageBelowPercent)
                {
                    f.Enraged = true; f.PatternIndex = 0;
                }
                List<Move> pat = f.Enraged ? d.EnragePattern : d.Pattern;
                if (Is(f, Trait.Sommeil) && !f.Awake) f.Intent = Asleep;
                else { f.Intent = pat[f.PatternIndex % pat.Count]; f.PatternIndex++; }
                f.Shape = f.Intent;
                List<HeroUnit> alive = AliveHeroes.ToList();
                f.IntentTarget = Targeted(f.Intent.Op) ? (alive.Count > 0 ? alive[Rng.Next(alive.Count)].Id : -1) : -1;
                if (f.Intent.Op == MoveOp.Attack && (Is(f, Trait.Preference) || Is(f, Trait.Reflet)) && TraitTarget(f) >= 0) f.IntentTarget = TraitTarget(f);
                if (f.Intent.Op == MoveOp.Attack && Is(f, Trait.Regard)) f.IntentTarget = -1;
                PlanFinger(f);
                if (Surprised && (!Is(f, Trait.Sommeil) || f.Awake))   // rien ce tour ; au suivant, il commence par son premier coup
                {
                    f.PatternIndex--; f.Intent = Asleep; f.Shape = Asleep; f.IntentTarget = -1; if (Is(f, Trait.CinqDoigts)) { f.Mode--; f.Flinch = true; }
                }
                string txt = f.Name + " : " + IntentText(f);
                if (!IsHidden(f)) Emit(AEvent.IntentSet, actor: f.Id, target: f.IntentTarget, amount: IntentDamage(f), text: txt);
                else
                {
                    Emit(AEvent.IntentSet, actor: f.Id, text: f.Name + " cache ses intentions.");
                    foreach (HeroUnit h in AliveHeroes.Where(x => x.Has(PassiveKind.RevealIntents)))
                        Emit(AEvent.IntentSet, actor: f.Id, target: f.IntentTarget, amount: IntentDamage(f), text: "Toi seul le vois. " + txt,
                            vis: Visibility.Private, forPlayer: h.Id);
                }
            }
        }

        private static bool Targeted(MoveOp op) =>
            op == MoveOp.Attack || op == MoveOp.Jam || op == MoveOp.Stigma || op == MoveOp.Numb || op == MoveOp.Isolate || op == MoveOp.Spotlight || op == MoveOp.Stamp || op == MoveOp.Erase || op == MoveOp.Point;

        public int IntentDamage(FoeUnit f)
        {
            if (f.Intent == null || !f.Intent.IsAttack) return 0;
            return FoeHit(f, f.Intent.Amount);
        }

        private int FoeHit(FoeUnit f, int amount)
        {
            int n = Math.Max(1, Math.Min(4, Heroes.Count));
            int v = (amount * B.DamageByPlayers[n] / 100 * (Encounter?.Id == "final" ? B.FinalDamagePercent : B.FoeDamagePercent) / 100 * (AwakeDamagePercent > 0 ? AwakeDamagePercent : Encounter?.DamagePercent ?? 100) / 100 * EaseDamagePercent / 100) + f.Force - f.Sap + TraitHitBonus(f);
            if (WagerDamagePercent > 0) v = v * (100 + WagerDamagePercent) / 100;
            if (f.Weak > 0) v = v * (100 - B.WeakPercent) / 100;
            return Math.Max(0, v);
        }

        public string IntentText(FoeUnit f) => MoveText(f, f.Intent, f.IntentTarget);

        public string MoveText(FoeUnit f, Move m, int target)
        {
            if (m == null) return "";
            string hits = m.Hits > 1 ? " x" + m.Hits : "";
            string who = Hero(target)?.Name ?? "?";
            string own = TraitMoveText(f, m, who) ?? HostMoveText(f, m, who);
            if (own != null) return own;
            if (m.Op == MoveOp.Attack && Is(f, Trait.Regard))
                return "attaque le premier qui jouera une carte pour " + FoeHit(f, m.Amount) * f.Def.TraitValue / 100 + hits;
            switch (m.Op)
            {
                case MoveOp.Attack: return "attaque " + who + " pour " + FoeHit(f, m.Amount) + hits;
                case MoveOp.AttackAll: return "attaque tout le monde pour " + FoeHit(f, m.Amount) + hits;
                case MoveOp.Armor: return "se protège (" + m.Amount + ")";
                case MoveOp.Purge: return Boss != null && f == Boss.Unit ? "va effacer toutes les Marques et son Affaibli" : "va effacer les Marques";
                case MoveOp.HealAllies: return "va soigner les anges (" + m.Amount + ")";
                case MoveOp.Jam: return "va encombrer la pioche de " + who;
                case MoveOp.JamAll: return "va encombrer toutes les pioches";
                case MoveOp.Strengthen: return "se renforce (+" + m.Amount + ")";
                case MoveOp.Stigma: return "va marquer " + who + " (" + m.Amount + " Stigmate" + (m.Amount > 1 ? "s" : "") + ")";
                case MoveOp.Numb: return "va engourdir " + who + " (" + m.Amount + " énergie de moins)";
                case MoveOp.NumbAll: return "va engourdir toute la table (" + m.Amount + " énergie de moins chacun)";
                case MoveOp.Dissonance: return Boss != null && f == Boss.Unit ? "va couper en deux sa plus grosse Marque et effacer son Affaibli" : "va effacer la Marque la plus avancée";
                default: return "prépare quelque chose";
            }
        }

        /// Dégâts d'un coup de cet ennemi, Force et faiblesse comprises.
        public int HitValue(FoeUnit f, int amount) => FoeHit(f, amount);

        /// Pour les mesures du simulateur (Sim « diagnostic ») : appelé quand un héros finit son tour, sa main encore en main. Le jeu ne s'en sert pas.
        public static Action<ArcanaCombat, HeroUnit> TurnEndedHook;
        /// Pour les mesures du simulateur : une carte jouée (et ce qu'elle a coûté), des cartes piochées pendant le tour d'un héros.
        public static Action<ArcanaCombat, HeroUnit, CardInst, int> PlayedHook;
        public static Action<ArcanaCombat, HeroUnit, int> DrawnHook;

        public bool EndTurn(int heroId)
        {
            HeroUnit h = Hero(heroId);
            if (Over || Announcing || h == null || !h.Alive || h.Ended) return false;
            h.Ended = true; h.EndedByChoice = true;
            TurnEndedHook?.Invoke(this, h);
            Emit(AEvent.TurnEnded, actor: h.Id, amount: h.Energy, text: h.Name + " termine son tour.");
            // Un héros enfermé n'a rien à faire : quand tous les autres ont fini, son tour finit avec le leur.
            if (Heroes.All(x => x.Ended || !x.Alive || x.Jailed > 0))
            {
                foreach (HeroUnit j in Heroes.Where(x => x.Alive && !x.Ended)) j.Ended = true;
                EndHeroPhase();
            }
            Duel?.Sync();
            return true;
        }

        /// Reprendre son tour après l'avoir fini (retour de la bêta 9, 21 décembre : « ajoute une option où on peut s'enlever du ready »).
        /// Possible tant qu'un autre héros joue encore : sa main, son énergie et son Armure n'ont pas bougé. Pas après un tour coupé par une
        /// carte ou une fiole, ni quand un allié a joué « Dernier Mot » en comptant sur lui.
        public bool CanResumeTurn(int heroId)
        {
            HeroUnit h = Hero(heroId);
            return !Over && !Announcing && h != null && h.Alive && h.Ended && h.EndedByChoice && h.Jailed == 0
                && Heroes.Any(x => x != h && x.Alive && !x.Ended && x.Jailed == 0);
        }

        public bool ResumeTurn(int heroId)
        {
            if (!CanResumeTurn(heroId)) return false;
            HeroUnit h = Hero(heroId);
            h.Ended = false; h.EndedByChoice = false;
            Emit(AEvent.TurnResumed, actor: h.Id, text: h.Name + " reprend son tour.");
            Duel?.Sync();
            return true;
        }

        private void EndHeroPhase()
        {
            // Pour l'enquête : qui a fait attendre l'Assaut général ce tour (le seul héros debout à ne pas avoir marqué un ange).
            if (B.Assault && StandingSuits.Count() > 1)
                foreach (int id in AliveFoes.Select(AssaultMissing).Where(m => m.Count == 1).Select(m => m[0]).Distinct().ToList())
                    Hero(id).AssaultHeldUp++;
            foreach (HeroUnit h in Heroes.Where(x => x.Alive).ToList())
            {
                int aur = h.Power(PassiveKind.EndTurnArmorPerHandCard);
                if (aur > 0 && h.Hand.Count > 0) GainArmor(h, aur * h.Hand.Count, false);
                // « La Cuirasse » : Armure égale à sa Forge, à la fin de chacun de ses tours
                if (h.Has(PassiveKind.ForgeArmor) && CuirasseArmor(h) > 0) GainArmor(h, CuirasseArmor(h), false, "cuirasse");
                foreach (CardInst c in h.Hand.Where(c => c.Def.EndTurnHpLoss > 0).ToList())
                    LoseHp(h, c.Def.EndTurnHpLoss, c.Def.Name);
                bool keepAll = h.RetainAll || h.Has(PassiveKind.NoDiscard);
                BreatheOut(h);
                foreach (CardInst c in h.Hand) c.FreeTurn = false;
                foreach (CardInst c in h.Hand.Where(c => c.Ephemeral || c.Def.Ethereal).ToList())
                {
                    h.Hand.Remove(c);
                    if (c.Ephemeral) Emit(AEvent.Exhausted, actor: h.Id, card: c.Def.Id, vfx: "copie_fin", text: null);
                    else ExhaustCard(h, c);
                }
                foreach (CardInst c in h.Hand.ToList())
                {
                    if (c.Def.Kind == CardKind.Malediction && c.Def.Exhaust) { h.Hand.Remove(c); h.Exhausted.Add(c); ExhaustedByAnyone++; continue; }
                    if (keepAll || c.Retains) continue;
                    h.Hand.Remove(c);
                    h.Discard.Add(c);
                }
                if (h.Alive && h.Candles.Count > 0)
                    CandlesAct(h, h.Has(PassiveKind.CandleOnKept) && h.Hand.Count(c => c.Def.Kind != CardKind.Malediction) >= 2 ? 2 : 1);
                if (h.Alive && !Over) KeptEndTurn(h);
                if (!Over && h.Alive && h.Familiar != null) FamiliarBite(h, null, h.Has(PassiveKind.FamiliarTwice) ? 2 : 1);
                if (Over) return;
            }
            if (CheckEnd()) return;
            TraitOnHeroPhaseEnd();
            if (CheckEnd()) return;
            foreach (FoeUnit f in AliveFoes.ToList())
            {
                int burn = f.Marks[(int)Suit.Baton];
                if (burn > 0)
                {
                    LoseHp(f, burn, "burn_tick", "La Brûlure ronge " + f.Name + " : " + burn + ".");
                    if (f.Alive && !Heroes.Any(x => x.Alive && x.Has(PassiveKind.BurnNoDecay))) f.Marks[(int)Suit.Baton] = burn - 1;
                }
            }
            foreach (FoeUnit f in AliveFoes.ToList())
            {
                int gage = f.Marks[(int)Suit.Denier];
                if (gage > 0 && gage >= f.Hp)
                {
                    Emit(AEvent.Seized, target: f.Id, amount: gage, vfx: "saisie", text: "Saisie ! " + f.Name + " tombe : ses PV sont descendus à son Gage.");
                    f.Hp = 0;
                    OnFoeDeath(f);
                }
            }
            if (CheckEnd()) return;
            HostEndOfHeroTurn();
            if (CheckEnd()) return;
            // La Révélation en duel : pas d'anges. C'est à l'autre camp de jouer ; ce combat reprendra (AfterMonsters) quand il aura fini.
            if (Duel != null) { Duel.EndOfTurn(this); return; }
            MonsterTurn();
            if (CheckEnd()) return;
            AfterMonsters();
        }

        /// Après le tour des anges : ce que les héros ont posé sur eux s'use, puis le tour suivant commence.
        private void AfterMonsters()
        {
            foreach (FoeUnit f in AliveFoes)
            {
                if (f.Marks[(int)Suit.Epee] > 0) f.Marks[(int)Suit.Epee]--;
                // L'Aveu baisse aussi (Balance.AveuDecay) : empilé sans limite, il rendait toute la table intouchable.
                if (f.Marks[(int)Suit.Coupe] > 0) f.Marks[(int)Suit.Coupe] = Math.Max(0, f.Marks[(int)Suit.Coupe] - B.AveuDecay);
                if (f.Weak > 0) f.Weak--;
            }
            BeginRound();
        }

        // ---------- Jouer une carte ----------

        /// Ce que la carte coûte en main, ce tour. (La remise de la Maîtrise est retirée depuis le 11 décembre.)
        public int CostOf(HeroUnit h, CardInst c)
        {
            if (c.Def.CostX) return h.Energy;
            if (c.Free || c.FreeTurn || (c.Def.Id == "epee" && h.Has(PassiveKind.SwordFree))) return 0;
            int cost = Reduced(c);
            switch (c.Def.CostRule)
            {
                case CostRule.PerAllyAttacker: cost -= Heroes.Count(x => x != h && x.AttackedThisTurn); break;
                case CostRule.PerExhaustAnyone: cost -= ExhaustedByAnyone; break;
                case CostRule.PerKept: cost -= c.Kept; break;
            }
            return Math.Max(0, cost + TraitCostDelta(h, c));
        }

        /// Le coût écrit sur la carte, hors combat : la carte améliorée ou « Vive » coûte déjà 1 de moins. Le coût en main peut s'en écarter (voir CostNote).
        public static int PrintedCost(CardInst c) => Math.Max(0, Reduced(c));

        /// Le coût après l'amélioration et la mention « Vive » (ou « Brouillonne »). Refonte du 10 décembre : ces deux remises ne font jamais
        /// tomber sous 1 une carte qui coûte 1 ou plus (sauf un Pouvoir, joué une fois par combat) : les cartes à 0 restent rares, sinon on
        /// jouait toute sa main à chaque tour sans rien choisir.
        public static int Reduced(CardInst c)
        {
            int cost = c.Def.Cost;
            if (c.Up && c.Def.UpCost) cost--;
            if (c.Mention != null && (c.Mention.Kind == MentionKind.Vive || c.Mention.Kind == MentionKind.Brouillonne)) cost--;
            if (c.Def.Cost >= 1 && c.Def.Kind != CardKind.Pouvoir) cost = Math.Max(1, cost);
            return cost;
        }

        /// Pourquoi la carte en main ne coûte pas ce qui est écrit dessus, en clair (vide si rien ne change).
        /// Retour des bêta-testeurs du 9 déc. : « des prix en énergie des cartes parfois ne sont pas fixes, ce n'est pas expliqué ».
        public string CostNote(HeroUnit h, CardInst c)
        {
            if (c.Def.CostX) return "";
            var why = new List<string>();
            if (c.Free) why.Add("C'est une copie : elle ne coûte rien.");
            else if (c.FreeTurn) why.Add("Repêchée : elle ne coûte rien ce tour.");
            else if (c.Def.Id == "epee" && h.Has(PassiveKind.SwordFree)) why.Add("L'Épée dans le Nénuphar : l'Épée ne coûte plus rien.");
            else
            {
                switch (c.Def.CostRule)
                {
                    case CostRule.PerAllyAttacker: { int n = Heroes.Count(x => x != h && x.AttackedThisTurn); if (n > 0) why.Add("-" + n + " : " + n + (n > 1 ? " alliés ont" : " allié a") + " déjà attaqué ce tour."); break; }
                    case CostRule.PerExhaustAnyone: if (ExhaustedByAnyone > 0) why.Add("-" + ExhaustedByAnyone + " : cartes Muées par la table dans ce combat."); break;
                    case CostRule.PerKept: if (c.Kept > 0) why.Add("-" + c.Kept + " : tours passés en main."); break;
                }
                if (_tax.TryGetValue(c, out int t) && t > 0) why.Add("+" + t + " : tamponnée « REFUSÉ » par un ange, jusqu'à la fin du combat.");
                foreach (FoeUnit f in With(Trait.Etiquette))
                    if ((f.Mode == 1 && c.Def.Kind == CardKind.Attaque) || (f.Mode == 0 && c.Def.Kind == CardKind.Parade))
                    { why.Add("+1 : " + f.Name + " (" + (f.Mode == 1 ? "les Attaques" : "les Parades") + " coûtent 1 de plus ce tour)."); break; }
            }
            return string.Join(" ", why);
        }

        public bool CanPlay(int heroId, int handIndex, int targetId = -1)
        {
            HeroUnit h = Hero(heroId);
            if (Over || Announcing || h == null || !h.Alive || h.Ended) return false;
            if (handIndex < 0 || handIndex >= h.Hand.Count) return false;
            CardInst c = h.Hand[handIndex];
            if (c.Def.Unplayable || h.Jailed > 0) return false;
            if (c.Def.NeedsEmptyDraw && h.Draw.Count > 0) return false;
            // Glisser une carte à un allié demande une carte à glisser : sans cela, « Passe-Passe » piochait sans fin avec un deck vidé.
            if (NothingToGive(h, c)) return false;
            if (CostOf(h, c) > h.Energy) return false;
            if (AtoutBlocked(h, c)) return false;
            Aim aim = AimOf(h, c);
            if (!TraitAllowsPlay(h, c, aim == Aim.Enemy ? Foe(targetId) : null)) return false;
            switch (aim)
            {
                case Aim.Enemy: return IsBrouillon(c) ? AliveFoes.Any() : (Foe(targetId)?.Alive ?? false);
                case Aim.Ally: case Aim.Other: return Reaches(h, c, Hero(targetId));
                default: return true;
            }
        }

        /// Cette carte peut tomber sur ce héros : debout (tombé, si la carte relève), ni en cellule, ni derrière une porte fermée.
        private bool Reaches(HeroUnit h, CardInst c, HeroUnit t) =>
            t != null && (t != h || AimOf(h, c) == Aim.Ally) && !t.Cell && (Revives(c) ? !t.Alive : t.Alive) && !(t.Sealed && t != h);

        /// Les unités sur qui cette carte de la main peut tomber, sans regarder son prix (vide : rien à viser, ou personne). L'écran n'en propose
        /// pas d'autre : « Extrême-Onction » se posait sur un héros debout, « Aile Repliée » sur un héros tombé, et la table répondait « Action
        /// refusée. », sans un mot d'explication (partie en ligne du 26 décembre).
        public List<int> TargetsOf(HeroUnit h, CardInst c)
        {
            switch (AimOf(h, c))
            {
                case Aim.Enemy: return AliveFoes.Select(f => f.Id).ToList();
                case Aim.Ally: case Aim.Other: return Heroes.Where(t => Reaches(h, c, t)).Select(t => t.Id).ToList();
                default: return new List<int>();
            }
        }

        /// Pourquoi cette carte ne se joue pas maintenant, en une phrase courte. Vide si elle se joue, ou si c'est toute la main qui attend
        /// (tour fini, héros enfermé) : l'écran le dit déjà ailleurs.
        public string WhyNot(HeroUnit h, CardInst c)
        {
            if (Over || !h.Alive || h.Jailed > 0) return "";
            if (Announcing) return "Ce n'est pas encore ton tour.";
            if (h.Ended) return "";
            if (c.Def.Unplayable) return "Cette carte ne se joue pas.";
            if (CardCap > 0 && CardsThisRound >= CardCap) return "La roue a fait son tour : plus personne ne peut jouer de carte ce tour.";
            if (c.Def.NeedsEmptyDraw && h.Draw.Count > 0) return "Ta pioche doit d'abord être vide.";
            if (NothingToGive(h, c)) return "Tu n'as aucune carte à donner.";
            if (AtoutBlocked(h, c)) return "Tu l'as déjà jouée ce tour.";
            if (AimOf(h, c) != Aim.None && TargetsOf(h, c).Count == 0) return Revives(c) ? "Aucun héros n'est tombé." : "Aucun allié ne peut la recevoir.";
            int missing = CostOf(h, c) - h.Energy;
            return missing > 0 ? "Pas assez d'énergie : il t'en manque " + missing + "." : "";
        }

        /// Glisser une carte à un allié demande une carte à glisser. La vue s'en sert aussi (Playable) : sinon un robot rejouait la carte refusée sans fin.
        private static bool NothingToGive(HeroUnit h, CardInst c) =>
            c.Def.Effects.Any(e => e.Op == Op.GiveCard) && !h.Hand.Any(o => o != c && o.Def.Kind != CardKind.Malediction && !o.Ephemeral && o.Def.Id != "epee") && !(h.Possessed && h.Hand.Any(o => o != c && o.Def.Kind == CardKind.Malediction));

        private static bool IsBrouillon(CardInst c) => c.Mention != null && c.Mention.Kind == MentionKind.Brouillonne;
        private static bool Revives(CardInst c) => c.Def.Effects.Any(e => e.Op == Op.Revive);

        public bool Play(int heroId, int handIndex, int targetId = -1, int pick = -1)
        {
            if (!CanPlay(heroId, handIndex, targetId))
            {
                Emit(AEvent.Error, actor: heroId, text: "Carte injouable.", vis: Visibility.Private, forPlayer: heroId);
                return false;
            }
            HeroUnit h = Hero(heroId);
            CardInst c = h.Hand[handIndex];
            CardInst picked = pick >= 0 && pick < h.Hand.Count && pick != handIndex ? h.Hand[pick] : null;
            int cost = CostOf(h, c);
            PlayedHook?.Invoke(this, h, c, cost);
            int x = c.Def.CostX ? h.Energy + (c.Up ? 1 : 0) : 0;
            h.Energy -= cost;
            h.Hand.RemoveAt(handIndex);
            _zeroPlay = cost == 0 && !c.Def.CostX;
            Resolve(h, c, targetId, picked, x, false);
            _zeroPlay = false;
            Duel?.Sync();
            // Un héros peut tomber sur sa propre carte (cartes payées en PV, épines) : si plus personne n'a la main, les anges jouent.
            if (!Over && !Announcing && !h.Alive && Heroes.Any(q => q.Alive) && Heroes.All(q => q.Ended || !q.Alive)) EndHeroPhase();
            return true;
        }

        private void Resolve(HeroUnit h, CardInst c, int targetId, CardInst picked, int x, bool free)
        {
            ArcanaCard d = c.Def;
            Aim aim = AimOf(h, c);
            bool falls = FallsOnDesignated(h, c);   // le Hibou en Ombre : ses coups vont à l'ange désigné
            FoeUnit tf = aim == Aim.Enemy ? Foe(targetId) : falls && aim == Aim.None ? DesignatedNow(h) : null;
            HeroUnit th = aim == Aim.Ally || aim == Aim.Other ? Hero(targetId) : null;
            if (aim == Aim.Enemy && (IsBrouillon(c) || tf == null || !tf.Alive))
            {
                List<FoeUnit> alive = AliveFoes.ToList();
                tf = alive.Count > 0 ? alive[Rng.Next(alive.Count)] : null;
            }
            h.CardsPlayed++;
            if (d.Effects.Any(q => q.Scale == Scale.AlliesEnded)) foreach (HeroUnit o in Heroes) if (o != h) o.EndedByChoice = false;   // comptés : ils ne reprennent plus leur tour
            if (h.Shadow) h.ShadowPlays++;
            string who = tf != null ? " sur " + tf.Name : th != null && th != h ? " sur " + th.Name : "";
            if (d.Louche) LouchePlayedBy.Add(h.Id);
            Emit(AEvent.CardPlayed, actor: h.Id, target: tf?.Id ?? th?.Id ?? -1, amount: h.Energy, card: d.Id, vfx: d.Vfx ?? d.Id,
                text: h.Name + " joue " + c.Label + who + ".");
            TraitOnCardPlayed(h, c, tf);
            // Un Atout piégé au Conseil : il ne fait pas son effet cette fois, et toute la table le paie (ArcanaAtouts.cs).
            if (c.Trapped) { SpringTrap(h, c); CheckEnd(); return; }

            if (tf != null && tf.Marks[(int)Suit.Coupe] > 0 && h.AveuUsed.Add(tf.Id))
                GainArmor(h, tf.Marks[(int)Suit.Coupe], false, "aveu_armure");

            int times = 1;
            if (!h.FirstCardDone && h.Has(PassiveKind.FirstCardTwice) && d.Kind != CardKind.Pouvoir) times++;
            // Déjà-vu (Les Backrooms) : sa première carte du tour revient une seconde fois
            if (!h.FirstCardDone && h.DejaVu > 0 && d.Kind != CardKind.Pouvoir && d.Kind != CardKind.Malediction)
            {
                times++;
                Emit(AEvent.Buffed, actor: h.Id, target: h.Id, vfx: "deja_vu", text: "Déjà-vu : " + c.Label + " est jouée deux fois.");
            }
            h.FirstCardDone = true;
            if (h.EchoNext > 0 && d.Kind != CardKind.Pouvoir)
            {
                times++; h.EchoNext--;
                Emit(AEvent.Buffed, actor: h.Id, vfx: "bis", text: "Bis : " + c.Label + " est jouée deux fois.");
            }
            if (_zeroPlay && h.Has(PassiveKind.ZeroTwice) && d.Kind != CardKind.Pouvoir) times++;
            if (d.Id == "epee" && h.Has(PassiveKind.SwordTwice)) times++;
            _zeroPlay = false;
            if (!c.Ephemeral && d.Kind != CardKind.Malediction) PlayedThisRound.Add(new KeyValuePair<int, CardInst>(h.Id, c));
            if (d.Kind == CardKind.Attaque && tf != null && tf.RelayBy >= 0 && tf.RelayBy != h.Id)
            {
                times++; tf.RelayBy = -1;
                Emit(AEvent.Buffed, actor: h.Id, target: tf.Id, vfx: "relais", text: "Relais : la carte est jouée deux fois.");
            }

            bool pass = false;
            HeroUnit passTo = null;
            for (int t = 0; t < times && !Over; t++)
            {
                int counted = 0;
                foreach (Fx fx in d.Effects)
                {
                    if (fx.Op == Op.Pass) { pass = true; continue; }
                    if (fx.Op == Op.PassTo) { passTo = th; continue; }
                    // Un échange joué deux fois se défait lui-même : avec Déjà-vu, Bis ! ou Le Bateleur, « Les Vases communicants » ne faisait rien
                    // (retour de Loïc du 11 décembre). L'échange n'a lieu qu'une fois par carte jouée.
                    if (fx.Op == Op.SwapHp && t > 0) continue;
                    Apply(h, c, fx, tf, th, picked, x, ref counted);
                    if (Over) break;
                }
                if (c.Mention != null && tf != null && tf.Alive)
                {
                    if (c.Mention.Kind == MentionKind.Vorace) ConsumeMarks(h, tf);
                }
            }

            if (d.Kind == CardKind.Pouvoir && d.Passive != PassiveKind.None)
            {
                h.Powers[d.Passive] = (h.Powers.TryGetValue(d.Passive, out int cur) ? cur : 0) + d.PassiveValue + (c.Up && !d.UpCost ? UpPassive(d) : 0);
                Emit(AEvent.Buffed, actor: h.Id, vfx: "pouvoir", text: h.Name + " gagne un pouvoir : " + d.Name + ".");
            }
            if (!Over)
            {
                int perCard = h.Power(PassiveKind.ArmorPerCardPlayed);
                if (perCard > 0) GainArmor(h, perCard, false);
                int dmgCard = h.Power(PassiveKind.DamagePerCardPlayed);
                if (dmgCard > 0) { FoeUnit r = RandomFoe(); if (r != null) HitFoe(h, r, dmgCard, false, "mat"); }
                if (th != null && th != h) { int ch = h.Power(PassiveKind.ArmorOnAllyCard); if (ch > 0) GainArmor(h, ch, false); }
                int heavy = h.Power(PassiveKind.HeavyArmor);
                if (heavy > 0 && (d.Cost >= 2 || x >= 2)) GainArmor(h, heavy, false);
                // Le Couteau Planté : chaque autre carte du même héros fait saigner l'ange.
                foreach (FoeUnit kf in AliveFoes.Where(o => o.KnifeBy == h.Id && o.KnifeCard != c).ToList()) HitFoe(h, kf, kf.Knife, false, "couteau");
            }
            // Rodage : à force de servir, la carte s'améliore toute seule, pour le reste de la partie.
            if (d.BreakIn > 0 && !c.Up && !c.Ephemeral && !c.Token)
            {
                c.Uses++;
                if (c.Uses >= d.BreakIn) { c.Up = true; Emit(AEvent.Buffed, actor: h.Id, target: h.Id, card: d.Id, vfx: "rodage", text: d.Name + " est rodée : elle est améliorée pour le reste de la partie."); }
            }
            if (falls && !Over) Designate(h);
            if (d.Kind == CardKind.Attaque) { h.AttacksPlayed++; h.AttackedThisTurn = true; if (!Over) PackFollows(h, tf); }
            c.FreeTurn = false;

            if (d.Kind == CardKind.Pouvoir) { }
            else if (c.Ephemeral) Emit(AEvent.Exhausted, actor: h.Id, card: d.Id, vfx: "copie_fin", text: null);
            else if (d.Exhaust && !(c.Up && d.UpKeep)) ExhaustCard(h, c);
            else if (pass || passTo != null)
            {
                List<HeroUnit> others = AliveHeroes.Where(o => o != h).ToList();
                HeroUnit to = passTo != null && passTo.Alive && passTo != h ? passTo : others.Count > 0 ? others[Rng.Next(others.Count)] : h;
                if (pass) c.Bonus += 6;
                if (to.Hand.Count < B.MaxHand) to.Hand.Add(c); else to.Discard.Add(c);
                Emit(AEvent.CardAdded, actor: h.Id, target: to.Id, card: d.Id, vfx: "passe", text: d.Name + " passe dans la main de " + to.Name + ".");
            }
            else h.Discard.Add(c);
            CheckEnd();
        }

        private static int UpPassive(ArcanaCard d) => Math.Max(1, d.PassiveValue / 2);

        // ---------- Effets ----------

        public int Value(CardInst c, Fx fx)
        {
            int a = fx.Amount;
            if (c.Up && !c.Def.UpCost && !fx.NoUp && a > 0 && Upgradable(fx.Op))
                a += Math.Max(1, (a * B.UpgradePercent + 50) / 100);
            if (c.Mention != null && c.Mention.Kind == MentionKind.Lourde && (fx.Op == Op.Damage || fx.Op == Op.Armor) && a > 0) a += 3;
            if (c.Mention != null && c.Mention.Kind == MentionKind.Vorace && fx.Op == Op.Damage) a += 6;
            if (fx.Op == Op.Damage || fx.Op == Op.Drain) a += c.Bonus + c.Perm;
            return a;
        }

        public static bool Upgradable(Op op) =>
            op == Op.Damage || op == Op.Armor || op == Op.Mark || op == Op.Heal || op == Op.TempForce || op == Op.Sap || op == Op.Force || op == Op.Thorns
            || op == Op.Drain || op == Op.Forge || op == Op.Flame || op == Op.Feed || op == Op.Pierce
            || op == Op.Bubble || op == Op.Fang || op == Op.DogBite
            || op == Op.Draw || op == Op.AddCard || op == Op.Energy || op == Op.Decoction || op == Op.Bite || op == Op.AgeKept || op == Op.DrawNext || op == Op.Knife
            || op == Op.Slip || op == Op.Fish
            // 11 décembre : « certaines cartes n'ont pas d'amélioration » (Loïc). Le Signal et Charité Aveugle montent aussi.
            || op == Op.Signal || op == Op.HealWoundedAny;

        private int ScaleOf(HeroUnit h, CardInst c, Fx fx, FoeUnit tf, int counted)
        {
            return RawScale(h, c, fx, tf, counted) / Math.Max(1, fx.Div);
        }

        /// Ce qu'un effet a déjà gagné, là, pendant que la carte est dans la main : ce qui s'écrit sur la carte (Loïc, 19 décembre : « les
        /// cartes qui stackent, du genre "pour chaque tour passé en main gagne de l'attaque", doivent s'afficher directement sur la carte »).
        /// Tout ce qui ne dépend que du héros et de la carte (tours en main, Forge, Armure, cartes jouées, défausse…) ; ce qui dépend de
        /// l'ange visé ou de ce que la carte compte en se jouant reste à 0. Deux compteurs bougent au moment où la carte part : les
        /// cartes jouées avant elle (CardsPlayed la compte déjà quand elle agit) et celles de la table (elle s'y compte elle-même).
        public int ShownScale(HeroUnit h, CardInst c, Fx fx)
        {
            if (h == null || c == null || fx == null) return 0;
            int div = Math.Max(1, fx.Div);
            switch (fx.Scale)
            {
                case Scale.None: case Scale.MarkOnTarget: case Scale.OthersHitTarget: case Scale.GageOnTarget: case Scale.SuitsOnTarget:
                case Scale.Counted: case Scale.DoubleIfMarked: case Scale.DoubleIfPrey:
                    return 0;
                case Scale.CardsPlayed: return h.CardsPlayed * fx.Per / div;
                case Scale.TablePlayed: return (PlayedThisRound.Count + 1) * fx.Per / div;
                default: return ScaleOf(h, c, fx, null, 0);
            }
        }

        /// Le texte normal d'une carte, seulement si un de ses chiffres a monté ou baissé en ce moment (sinon null).
        private static string Grown(string basis, string now) =>
            ArcanaText.GrownNumbers(basis, now).Count + ArcanaText.ShrunkNumbers(basis, now).Count > 0 ? basis : null;

        private int RawScale(HeroUnit h, CardInst c, Fx fx, FoeUnit tf, int counted)
        {
            switch (fx.Scale)
            {
                case Scale.Armor: return h.Armor * Math.Max(1, fx.Per);
                case Scale.MarkOnTarget: return tf != null ? tf.Marks[(int)fx.Suit] * fx.Per : 0;
                case Scale.AttacksPlayed: return h.AttacksPlayed * fx.Per;
                case Scale.Belly: return h.Belly * fx.Per;
                case Scale.ExhaustPile: return h.Exhausted.Count * fx.Per;
                case Scale.OthersHitTarget: return tf != null ? tf.HitBy.Count(i => i != h.Id) * fx.Per : 0;
                case Scale.GageOnTarget: return tf != null ? tf.Marks[(int)Suit.Denier] * Math.Max(1, fx.Per) : 0;
                case Scale.Kept: return c.Kept * fx.Per;
                case Scale.Counted: return counted * fx.Per;
                case Scale.Forge: return h.Forge * Math.Max(1, fx.Per);
                case Scale.CreatedThisTurn: return h.CreatedThisTurn * fx.Per;
                case Scale.MissingHp: return (h.MaxHp - h.Hp) * Math.Max(1, fx.Per);
                case Scale.AlliesEnded: return Heroes.Count(o => o != h && o.Alive && o.Ended) * fx.Per;
                case Scale.SuitsOnTarget: return tf != null ? tf.Marks.Count(m => m > 0) * fx.Per : 0;
                case Scale.Dime: return Math.Min(B.DimeScaleCap, Dime) * fx.Per;
                case Scale.TablePlayed: return PlayedThisRound.Count * fx.Per;
                case Scale.Bubbles: return h.Bubbles.Count * fx.Per;
                case Scale.DiscardPile: return h.Discard.Count * fx.Per;
                case Scale.Fang: return FangOf(h) * Math.Max(1, fx.Per);
                case Scale.Slip: return h.Slip * fx.Per;
                case Scale.CardsPlayed: return Math.Max(0, h.CardsPlayed - 1) * fx.Per;
                default: return 0;
            }
        }

        private void Apply(HeroUnit h, CardInst c, Fx fx, FoeUnit tf, HeroUnit th, CardInst picked, int x, ref int counted)
        {
            if (fx.IfExhausted && !h.ExhaustedThisTurn) return;
            if (fx.IfFirst && !PlaysFirst(h)) return;
            if (fx.IfShadow && !h.Shadow) return;
            int n = Value(c, fx) + ScaleOf(h, c, fx, tf, counted);
            if (h.Shadow && !_fiole && IsHit(fx)) n = ShadowAttack(n);
            int hits = fx.X ? x : fx.Hits;
            bool sword = c.Def.Id == "epee";
            bool aoe = (c.Def.Id == "babiole" && h.Has(PassiveKind.BabioleAoe)) || (sword && h.Has(PassiveKind.SwordAoe));
            switch (fx.Op)
            {
                case Op.Damage:
                case Op.Drain:
                    for (int i = 0; i < hits && !Over; i++)
                        foreach (FoeUnit f in FoesFor(aoe ? Sel.AllEnemies : fx.Sel, tf))
                        {
                            int v = n;
                            if (fx.Scale == Scale.DoubleIfMarked && f.Marks[(int)fx.Suit] > 0) v *= 2;
                            if (fx.Scale == Scale.DoubleIfPrey && f.PreyOf == h.Id) v *= 2;
                            int dealt = HitFoe(h, f, v, !_fiole, c.Def.Vfx ?? c.Def.Id);
                            if (fx.Op == Op.Drain && dealt > 0) Heal(h, dealt, true);
                            if (sword && f.Alive && h.Has(PassiveKind.SwordGash)) AddMark(h, f, Suit.Epee, h.Power(PassiveKind.SwordGash));
                            if (!f.Alive && c.Def.KillGrow > 0 && !c.Token)
                            {
                                c.Perm += c.Def.KillGrow;
                                Emit(AEvent.Buffed, actor: h.Id, card: c.Def.Id, amount: c.Def.KillGrow, vfx: "trophee", text: c.Def.Name + " grandit pour toute la partie : +" + c.Def.KillGrow + " dégâts.");
                            }
                        }
                    break;
                case Op.Mark:
                    for (int i = 0; i < hits; i++)
                        foreach (FoeUnit f in FoesFor(fx.Sel, tf)) AddMark(h, f, fx.Suit, n);
                    break;
                case Op.Armor:
                    if (h.Shadow && !_fiole) { ShadowStrike(h, fx, n); break; }
                    foreach (HeroUnit t in HeroesFor(fx.Sel, h, th)) { GainArmor(t, n, t == h && !_fiole); Cover(h, t, n); }
                    break;
                case Op.Heal:
                    if (h.Shadow && !_fiole) { ShadowStrike(h, fx, n); break; }
                    foreach (HeroUnit t in HeroesFor(fx.Sel, h, th)) { Heal(t, n); Cover(h, t, n); }
                    break;
                case Op.Draw:
                    foreach (HeroUnit t in HeroesFor(fx.Sel, h, th)) DrawCards(t, n);
                    break;
                case Op.Energy:
                    foreach (HeroUnit t in HeroesFor(fx.Sel, h, th))
                    {
                        t.Energy += n;
                        Emit(AEvent.Buffed, actor: h.Id, target: t.Id, amount: n, vfx: "energie", text: t.Name + " gagne " + n + " énergie.");
                    }
                    break;
                case Op.Force:
                    foreach (HeroUnit t in HeroesFor(fx.Sel, h, th))
                    {
                        t.Force += n;
                        Emit(AEvent.Buffed, actor: h.Id, target: t.Id, amount: n, vfx: "force", text: t.Name + " gagne " + n + " Force.");
                    }
                    break;
                case Op.TempForce:
                    foreach (HeroUnit t in HeroesFor(fx.Sel, h, th))
                    {
                        t.TempForce += n;
                        Emit(AEvent.Buffed, actor: h.Id, target: t.Id, amount: n, vfx: "force", text: t.Name + " gagne " + n + " Force pour ce tour.");
                    }
                    break;
                case Op.Sap:
                    foreach (FoeUnit f in FoesFor(fx.Sel, tf))
                    {
                        f.Sap += n;
                        Emit(AEvent.Weakened, actor: h.Id, target: f.Id, amount: n, vfx: "sape", text: f.Name + " perd " + n + " Force ce tour.");
                    }
                    break;
                case Op.FoeForce:
                    foreach (FoeUnit f in FoesFor(fx.Sel, tf)) f.Force += n;
                    Emit(AEvent.Buffed, actor: h.Id, amount: n, vfx: "tapage", text: "Les anges gagnent " + n + " Force.");
                    break;
                case Op.Weak:
                    foreach (FoeUnit f in FoesFor(fx.Sel, tf))
                    {
                        f.Weak += n;
                        Emit(AEvent.Weakened, actor: h.Id, target: f.Id, amount: n, vfx: "affaibli", text: f.Name + " est Affaibli (" + f.Weak + ").");
                    }
                    break;
                case Op.Thorns: h.Thorns += n; break;
                case Op.TempThorns: h.TempThorns += n; break;
                case Op.Taunt:
                    // Les anges frappent tous les héros : provoquer, c'est encaisser à la place d'un allié (cible) ou de tous (sans cible).
                    if (fx.Sel == Sel.Target)
                    {
                        if (th == null || th == h || !th.Alive) break;
                        th.GuardedBy = h.Id; Cover(h, th, 20);
                        Emit(AEvent.Taunting, actor: h.Id, target: th.Id, vfx: "provocation", text: h.Name + " se met devant " + th.Name + " : il encaisse à sa place ce tour.");
                        break;
                    }
                    h.Taunt = true;
                    Emit(AEvent.Taunting, actor: h.Id, vfx: "provocation", text: h.Name + " se met devant tout le monde : il encaisse tous les coups.");
                    break;
                case Op.AddCard:
                    foreach (HeroUnit t in HeroesFor(fx.Sel, h, th)) AddCard(t, fx.CardId, n, t.Hand);
                    break;
                case Op.DiscardPick:
                    for (int i = 0; i < fx.Amount && h.Hand.Count > 0; i++)
                    {
                        CardInst p = i == 0 && picked != null && h.Hand.Contains(picked) ? picked : AutoPick(h, true);
                        DiscardFromHand(h, p, tf);
                        counted++;
                    }
                    break;
                case Op.DiscardHand:
                    foreach (CardInst p in h.Hand.ToList()) { DiscardFromHand(h, p, tf); counted++; }
                    break;
                case Op.ExhaustPick:
                    for (int i = 0; i < fx.Amount && h.Hand.Count > 0; i++)
                    {
                        CardInst p = i == 0 && picked != null && h.Hand.Contains(picked) ? picked : AutoPick(h, false);
                        h.Hand.Remove(p); ExhaustCard(h, p); counted++;
                    }
                    break;
                case Op.ExhaustRandom:
                    if (h.Hand.Count > 0) { CardInst p = h.Hand[Rng.Next(h.Hand.Count)]; h.Hand.Remove(p); ExhaustCard(h, p); counted++; }
                    break;
                case Op.ExhaustHand:
                    foreach (CardInst p in h.Hand.ToList()) { h.Hand.Remove(p); ExhaustCard(h, p); counted++; }
                    break;
                case Op.ExhaustNonAttacks:
                    foreach (CardInst p in h.Hand.Where(q => q.Def.Kind != CardKind.Attaque).ToList()) { h.Hand.Remove(p); ExhaustCard(h, p); counted++; }
                    break;
                case Op.DoubleArmor: GainArmor(h, h.Armor, true); break;
                case Op.GiveArmorEqual: if (th != null) { GainArmor(th, h.Armor, false); Cover(h, th, h.Armor); } break;
                case Op.Expose:
                    if (tf != null)
                    {
                        tf.ExposedBy = h.Id;
                        Emit(AEvent.Weakened, actor: h.Id, target: tf.Id, vfx: "langue", text: tf.Name + " est tenu : il subit le double des dégâts des autres joueurs ce tour.");
                    }
                    break;
                case Op.Relay:
                    if (tf != null) tf.RelayBy = h.Id;
                    break;
                case Op.Decoction:
                    if (th != null)
                    {
                        th.BurnOnHit += n;
                        Emit(AEvent.Buffed, actor: h.Id, target: th.Id, amount: n, vfx: "decoction", text: "Les Attaques de " + th.Name + " posent " + n + " Brûlures ce tour.");
                    }
                    break;
                case Op.DoubleMark:
                    if (tf != null && tf.Marks[(int)fx.Suit] > 0) AddMark(h, tf, fx.Suit, tf.Marks[(int)fx.Suit]);
                    break;
                case Op.TriggerBurn:
                    foreach (FoeUnit f in AliveFoes.ToList())
                        if (f.Marks[(int)Suit.Baton] > 0) LoseHp(f, f.Marks[(int)Suit.Baton], "epidemie", "La Brûlure de " + f.Name + " se déclenche : " + f.Marks[(int)Suit.Baton] + ".");
                    break;
                case Op.BurnExplode:
                    if (tf != null && tf.Marks[(int)Suit.Baton] > 0)
                    {
                        int b = tf.Marks[(int)Suit.Baton];
                        tf.Marks[(int)Suit.Baton] = 0;
                        Emit(AEvent.MarksConsumed, actor: h.Id, target: tf.Id, amount: b, vfx: "combustion", text: "La Brûlure de " + tf.Name + " part en fumée.");
                        HitFoe(h, tf, b * Math.Max(1, fx.Per), false, "combustion");
                    }
                    break;
                case Op.ConsumeMarks: if (tf != null) ConsumeMarks(h, tf); break;
                case Op.ClearMarksAll:
                    foreach (FoeUnit f in AliveFoes) ConsumeMarks(h, f);
                    break;
                case Op.CashGage:
                    if (tf != null && tf.Marks[(int)Suit.Denier] > 0)
                    {
                        int g = tf.Marks[(int)Suit.Denier];
                        tf.Marks[(int)Suit.Denier] = 0;
                        Emit(AEvent.MarksConsumed, actor: h.Id, target: tf.Id, amount: g, vfx: "main_basse", text: h.Name + " empoche le Gage de " + tf.Name + ".");
                        GainArmor(h, g, true);
                    }
                    break;
                case Op.RetainHand:
                    foreach (HeroUnit t in HeroesFor(fx.Sel, h, th)) t.RetainAll = true;
                    break;
                case Op.DrawNext:
                    foreach (HeroUnit t in HeroesFor(fx.Sel, h, th)) t.DrawNext += n;
                    Emit(AEvent.Buffed, actor: h.Id, amount: n, vfx: "veillee", text: "Au prochain tour, on piochera " + n + " carte(s) de plus.");
                    break;
                case Op.DrawLessNext:
                    foreach (HeroUnit t in HeroesFor(fx.Sel, h, th)) t.DrawNext -= fx.Amount;
                    break;
                case Op.EnergyNext:
                    foreach (HeroUnit t in HeroesFor(fx.Sel, h, th)) t.EnergyNext += fx.Amount;
                    break;
                case Op.HealWoundedAny:
                    {
                        Fighter w = MostHealable(true);
                        if (w is HeroUnit wh) Heal(wh, n);
                        else if (w == null) Emit(AEvent.Healed, actor: h.Id, target: h.Id, amount: 0, vfx: "soin", text: "Personne n'a de blessure de ce combat à refermer.");
                        else if (w is FoeUnit wf)
                        {
                            int v = Math.Min(n, wf.MaxHp - wf.Hp); wf.Hp += v;
                            Emit(AEvent.Healed, actor: h.Id, target: wf.Id, amount: v, vfx: "soin", text: wf.Name + " est soigné de " + v + ".");
                        }
                    }
                    break;
                case Op.LoseArmor:
                    foreach (HeroUnit t in HeroesFor(fx.Sel, h, th))
                    {
                        int gone = Math.Min(t.Armor, fx.Amount);
                        if (gone <= 0) continue;
                        t.Armor -= gone;
                        Emit(AEvent.ArmorLost, target: t.Id, amount: gone, vfx: "armure_tombe");
                    }
                    break;
                case Op.Seal:
                    h.Sealed = true;
                    Emit(AEvent.Buffed, actor: h.Id, target: h.Id, vfx: "porte", text: h.Name + " ferme la porte : ce tour, ses alliés ne peuvent rien jouer sur lui.");
                    break;
                case Op.HoldHand:
                    if (th != null && th != h) { th.HeldBy = h.Id; Emit(AEvent.Buffed, actor: h.Id, target: th.Id, vfx: "moufle", text: h.Name + " tient la main de " + th.Name + " : ce tour, il ne peut pas tomber."); }
                    break;
                case Op.Bell:
                    BellRound = Round;
                    Emit(AEvent.Cursed, actor: h.Id, vfx: "cloche", text: "La cloche sonne : jusqu'au prochain tour, chaque attaque ennemie frappe tous les héros.");
                    break;
                case Op.HalveHp:
                    if (tf != null && tf.Alive)
                    {
                        int pct = tf.Def.Unstoppable ? fx.Amount / 2 : fx.Amount;
                        int cut = Math.Max(1, tf.Hp * pct / 100);
                        LoseHp(tf, cut, "neuf_heures", tf.Name + " est coupé : " + cut + " PV.", h.Id);
                    }
                    break;
                case Op.CutCard:
                    {
                        List<CardInst> pool = h.Deck.Where(x => x != c && !h.Cut.Contains(x)).ToList();
                        if (pool.Count == 0) break;
                        CardInst lost = pool[Rng.Next(pool.Count)];
                        h.Cut.Add(lost); h.Draw.Remove(lost); h.Hand.Remove(lost); h.Discard.Remove(lost); h.Exhausted.Remove(lost);
                        Emit(AEvent.Exhausted, actor: h.Id, target: h.Id, card: lost.Def.Id, vfx: "coupe", text: lost.Def.Name + " est coupée du deck de " + h.Name + " : elle ne reviendra pas de la partie.");
                        break;
                    }
                case Op.Pierce:
                    foreach (FoeUnit f in FoesFor(fx.Sel, tf).ToList())
                        LoseHp(f, n, "rayon_laser", f.Name + " perd " + n + " PV : le rayon passe à travers son Armure.", h.Id);
                    break;
                case Op.Lift:
                    if (tf != null && tf.Alive)
                    {
                        if (tf.Def.Unstoppable)
                        {
                            tf.Weak += fx.Amount;
                            Emit(AEvent.Weakened, actor: h.Id, target: tf.Id, amount: fx.Amount, vfx: "rayon_tracteur", text: tf.Name + " est trop lourd pour le rayon : il est Affaibli (" + tf.Weak + ").");
                        }
                        else
                        {
                            tf.Stunned = true;
                            Emit(AEvent.Weakened, actor: h.Id, target: tf.Id, vfx: "rayon_tracteur", text: tf.Name + " est soulevé du sol : il perd son prochain coup.");
                        }
                    }
                    break;
                case Op.Probe:
                    if (th != null)
                    {
                        List<string> seen = th.Hand.Select(q => q.Label).ToList();
                        Emit(AEvent.Probed, actor: h.Id, target: th.Id, amount: seen.Count, vfx: "sonde",
                            text: "La Sonde montre la main de " + th.Name + " : " + (seen.Count == 0 ? "rien" : string.Join(", ", seen)) + ".");
                    }
                    break;
                case Op.Signal:
                    if (tf != null && tf.Alive)
                    {
                        Emit(AEvent.MarkApplied, actor: h.Id, target: tf.Id, vfx: "signal", text: "Le Signal : " + tf.Name + " reçoit les quatre Marques d'un coup.");
                        foreach (Suit s in new[] { Suit.Epee, Suit.Baton, Suit.Coupe, Suit.Denier }) if (tf.Alive) AddMark(h, tf, s, Math.Max(1, n));
                    }
                    break;
                case Op.LoseHp:
                    foreach (HeroUnit t in HeroesFor(fx.Sel, h, th))
                    {
                        int hpBefore = t.Hp;
                        LoseHp(t, fx.Amount, c.Def.Name);
                        if (t == h) h.SelfBled += hpBefore - t.Hp;
                        int bf = t == h && h.Alive ? h.Power(PassiveKind.BleedForce) : 0;
                        if (bf > 0) { h.Force += bf; Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: bf, vfx: "force", text: h.Name + " gagne " + bf + " Force (Sang Chaud)."); }
                    }
                    break;
                default:
                    ApplyNew(h, c, fx, tf, th, picked, fx.X && fx.Op == Op.Bite ? hits : n, ref counted);
                    break;
                case Op.Revive:
                    if (th != null && !th.Alive)
                    {
                        th.Hp = Math.Max(1, th.MaxHp * fx.Amount / 100);
                        if (B.HealOnlyFightWounds && !_fiole) th.Hp = Math.Max(1, Math.Min(th.Hp, th.StartHp));
                        th.Ended = true;
                        Emit(AEvent.Revived, actor: h.Id, target: th.Id, amount: th.Hp, vfx: "resurrection", text: th.Name + " se relève.");
                    }
                    else if (th != null && _fiole) Heal(th, Math.Max(1, th.MaxHp * fx.Amount / 200));
                    break;
            }
        }

        private IEnumerable<FoeUnit> FoesFor(Sel sel, FoeUnit tf)
        {
            switch (sel)
            {
                case Sel.AllEnemies: return AliveFoes.ToList();
                case Sel.RandomEnemy: { FoeUnit r = RandomFoe(); return r != null ? new[] { r } : new FoeUnit[0]; }
                default: return tf != null && tf.Alive ? new[] { tf } : new FoeUnit[0];
            }
        }

        private IEnumerable<HeroUnit> HeroesFor(Sel sel, HeroUnit h, HeroUnit th)
        {
            switch (sel)
            {
                case Sel.Self: return new[] { h };
                case Sel.AllHeroes: return AliveHeroes.ToList();
                case Sel.OtherHeroes: return AliveHeroes.Where(o => o != h).ToList();
                case Sel.MostWounded: { HeroUnit w = MostWounded(); return w != null ? new[] { w } : new HeroUnit[0]; }
                case Sel.RandomHero: { List<HeroUnit> all = AliveHeroes.ToList(); return all.Count > 0 ? new[] { all[Rng.Next(all.Count)] } : new HeroUnit[0]; }
                default: return th != null ? new[] { th } : new[] { h };
            }
        }

        private FoeUnit RandomFoe()
        {
            List<FoeUnit> alive = AliveFoes.ToList();
            return alive.Count > 0 ? alive[Rng.Next(alive.Count)] : null;
        }

        private HeroUnit MostWounded() => AliveHeroes.OrderBy(o => o.Hp * 100 / o.MaxHp).FirstOrDefault();

        public CardInst AutoPick(HeroUnit h, bool forDiscard)
        {
            CardInst p = h.Hand.FirstOrDefault(c => c.Def.Kind == CardKind.Malediction);
            if (p == null && forDiscard) p = h.Hand.FirstOrDefault(c => c.Def.Sly);
            if (p == null) p = h.Hand.OrderBy(c => c.Def.Rarity == Rarity.Depart ? 0 : 1).ThenByDescending(c => CostOf(h, c) > h.Energy ? 1 : 0).First();
            return p;
        }

        private void DiscardFromHand(HeroUnit h, CardInst p, FoeUnit tf)
        {
            h.Hand.Remove(p);
            Emit(AEvent.Discarded, actor: h.Id, card: p.Def.Id, text: h.Name + " défausse " + p.Label + ".", vis: Visibility.Private, forPlayer: h.Id);
            if (p.Def.Sly && !p.Def.Unplayable)
            {
                Emit(AEvent.Buffed, actor: h.Id, card: p.Def.Id, vfx: "ruse", text: "Ruse : " + p.Label + " se joue toute seule.");
                int target = AimOf(h, p) == Aim.Enemy ? (tf != null && tf.Alive ? tf.Id : (RandomFoe()?.Id ?? -1)) : h.Id;
                Resolve(h, p, target, null, 0, true);
            }
            else h.Discard.Add(p);
        }

        public void ExhaustCard(HeroUnit h, CardInst c)
        {
            h.Exhausted.Add(c);
            ExhaustedByAnyone++;
            Emit(AEvent.Exhausted, actor: h.Id, card: c.Def.Id, vfx: "mue", text: null);
            int arm = h.Power(PassiveKind.ArmorOnExhaust);
            if (arm > 0) GainArmor(h, arm, false);
            if (h.Familiar != null && h.Has(PassiveKind.ExhaustFeeds)) Feed(h, 0, h.Power(PassiveKind.ExhaustFeeds));
            int dr = h.Power(PassiveKind.DrawOnExhaust);
            if (dr > 0) DrawCards(h, dr);
            int ou = h.Power(PassiveKind.ExhaustDamageAll);
            if (ou > 0) foreach (FoeUnit f in AliveFoes.ToList()) HitFoe(h, f, ou, false, "ouroboros");
            int eb = h.Power(PassiveKind.ExhaustBurnAll);   // L'Encensoir (page 7) : chaque Mue enfume tous les anges
            if (eb > 0) foreach (FoeUnit f in AliveFoes.ToList()) AddMark(h, f, Suit.Baton, eb);
            if (!h.ExhaustedThisTurn)
            {
                h.ExhaustedThisTurn = true;
                int first = h.Power(PassiveKind.DrawOnFirstExhaust);
                if (first > 0) DrawCards(h, first);
            }
        }

        /// « La peau repousse » : le Serpent n'a plus rien à piocher (pioche et défausse vides) ; ses cartes Muées reviennent dans sa défausse.
        /// Les jetons et les copies d'un tour ne reviennent pas. Vrai si quelque chose est revenu.
        private bool SkinRegrows(HeroUnit h)
        {
            if (!B.SkinRegrows || h.Class.Id != ArcanaContent.Serpent) return false;
            List<CardInst> back = h.Exhausted.Where(q => !q.Token && !q.Ephemeral && q.Def.Kind != CardKind.Pouvoir && q.Def.Kind != CardKind.Malediction && q.Def.Rarity != Rarity.Jeton).ToList();
            if (back.Count == 0) return false;
            foreach (CardInst q in back) h.Exhausted.Remove(q);
            h.Discard.AddRange(back);
            Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: back.Count, vfx: "peau_repousse", text: "La peau repousse : " + back.Count + " carte" + (back.Count > 1 ? "s" : "") + " Muée" + (back.Count > 1 ? "s" : "") + " revien" + (back.Count > 1 ? "nent" : "t") + " dans le jeu de " + h.Name + ".");
            return true;
        }

        public void DrawCards(HeroUnit h, int n)
        {
            if (!h.Alive) return;
            int drawn = 0;
            for (int i = 0; i < n; i++)
            {
                if (h.Hand.Count >= B.MaxHand) break;
                if (h.Draw.Count == 0)
                {
                    if (h.Discard.Count == 0 && !SkinRegrows(h)) break;
                    h.Draw.AddRange(h.Discard); h.Discard.Clear(); Shuffle(h.Draw);
                }
                CardInst c = h.Draw[h.Draw.Count - 1];
                h.Draw.RemoveAt(h.Draw.Count - 1);
                // Une carte Veille compte ses tours en main depuis qu'elle y arrive, pas depuis le début du combat.
                c.Kept = 0;
                h.Hand.Add(c);
                drawn++;
            }
            if (drawn > 0) Emit(AEvent.Drawn, actor: h.Id, amount: drawn, text: null);
            if (drawn > 0 && !_turnDraw) DrawnHook?.Invoke(this, h, drawn);
            int dd = _turnDraw ? 0 : h.Power(PassiveKind.DrawDamage);
            for (int i = 0; i < drawn && dd > 0 && !Over; i++) { FoeUnit r = RandomFoe(); if (r != null) HitFoe(h, r, dd, false, "doigts"); }
        }

        public void AddCard(HeroUnit h, string cardId, int n, List<CardInst> pile, bool top = true)
        {
            if (!h.Alive) return;
            for (int i = 0; i < n; i++)
            {
                var c = new CardInst { Def = Catalog.Cards[cardId], Token = true };
                if (pile == h.Hand && h.Hand.Count >= B.MaxHand) h.Discard.Add(c);
                else if (pile == h.Draw && !top) h.Draw.Insert(0, c);
                else pile.Add(c);
            }
            Emit(AEvent.CardAdded, target: h.Id, amount: n, card: cardId, text: null);
            if (pile == h.Hand) Created(h, n);
        }

        /// Les cartes Marquées de la pioche passent sur le dessus (la fin de la liste : DrawCards pioche par là), dans l'ordre du mélange.
        /// Rend leur nombre.
        private static int MarkedOnTop(HeroUnit h)
        {
            List<CardInst> marked = h.Draw.Where(c => c.Marked).ToList();
            if (marked.Count == 0) return 0;
            foreach (CardInst c in marked) h.Draw.Remove(c);
            h.Draw.AddRange(marked);
            return marked.Count;
        }

        private void Shuffle(List<CardInst> l)
        {
            for (int i = l.Count - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                CardInst t = l[i]; l[i] = l[j]; l[j] = t;
            }
        }

        // ---------- Dégâts, armure, Présages ----------

        public int PreviewHit(HeroUnit h, FoeUnit f, CardInst c, int amount)
        {
            int v = amount + h.Force + h.TempForce + f.Marks[(int)Suit.Epee] + PreyBonusFor(h, f);
            if (c != null && c.Def.Id == "babiole") v += h.Power(PassiveKind.BabioleBonus);
            if (f.ExposedBy >= 0 && f.ExposedBy != h.Id) v *= 2;
            return Math.Max(0, v);
        }

        private int HitFoe(HeroUnit h, FoeUnit f, int amount, bool attack, string vfx)
        {
            if (!f.Alive) return 0;
            if (attack && f.Slip > 0)
            {
                // Melchisédech porté par le Poisson : l'Attaque passe à côté, quelle que soit sa force.
                f.Slip--;
                Emit(AEvent.Buffed, actor: h.Id, target: f.Id, amount: f.Slip, vfx: "esquive", text: f.Name + " glisse : le coup de " + h.Name + " passe à côté." + (f.Slip > 0 ? " Encore " + f.Slip + "." : ""));
                return 0;
            }
            int v = amount;
            if (attack)
            {
                v = AttackAmount(h, f, vfx, amount);   // le même calcul écrit le chiffre sur la carte (ArcanaLive.cs)
                f.HitBy.Add(h.Id);
            }
            v = Math.Max(0, TraitOnFoeHit(h, f, Math.Max(0, v), attack));
            int blocked, dealt, tooMuch = 0;
            if (Duel != null) dealt = Duel.Strike(this, h, f, v, out blocked);   // la Révélation : le coup arrive sur le vrai héros, dans l'autre combat
            else
            {
                blocked = Math.Min(f.Armor, v);
                f.Armor -= blocked;
                dealt = v - blocked;
                tooMuch = Math.Max(0, dealt - f.Hp);
                f.Hp = Math.Max(0, f.Hp - dealt);
            }
            Emit(AEvent.Damaged, actor: h.Id, target: f.Id, amount: dealt, blocked: blocked, vfx: vfx,
                text: f.Name + " subit " + dealt + (blocked > 0 ? " (" + blocked + " parés)" : "") + ".");
            Log[Log.Count - 1].TooMuch = tooMuch;
            if (attack && f.Alive && h.BurnOnHit > 0) AddMark(h, f, Suit.Baton, h.BurnOnHit);
            if (attack && f.Alive && vfx == "babiole" && h.Has(PassiveKind.BabioleGage)) AddMark(h, f, Suit.Denier, h.Power(PassiveKind.BabioleGage));
            if (!f.Alive) OnFoeDeath(f);
            else TrySeizeNow(f);
            TraitAfterFoeHit(h, f, dealt, attack);
            if (attack && f.Thorns > 0) Prick(f, h);   // Melchisédech porté par le Crapaud
            Duel?.Sync();
            return dealt;
        }

        /// by : le héros dont la carte fait perdre ces PV (-1 : personne, une Marque qui ronge). C'est lui qui frappe à l'écran.
        private void LoseHp(FoeUnit f, int n, string vfx, string text, int by = -1)
        {
            if (!f.Alive || n <= 0) return;
            if (Duel != null)
            {
                // la Révélation : ces PV sont perdus par le vrai héros, dans l'autre combat
                Emit(AEvent.Damaged, actor: by, target: f.Id, amount: n, vfx: vfx, text: text);
                Duel.Bleed(this, f, n, vfx == "burn_tick" ? "la Brûlure" : vfx == "verrues" || vfx == "peau_de_crapaud" ? "les Piquants" : "blessure");
                Duel.Sync();
                return;
            }
            f.Hp = Math.Max(0, f.Hp - n);
            Emit(AEvent.Damaged, actor: by, target: f.Id, amount: n, vfx: vfx, text: text);
            if (!f.Alive) OnFoeDeath(f); else { CageDamage(null, f, n); RefreshFingers(f); }
        }

        private void LoseHp(HeroUnit h, int n, string why)
        {
            if (!h.Alive || n <= 0) return;
            if (n >= h.Hp && Holder(h) != null) n = h.Hp - 1;
            if (n <= 0) return;
            HeroHpLost += Math.Min(n, h.Hp);
            h.Hp = Math.Max(0, h.Hp - n);
            Emit(AEvent.Damaged, target: h.Id, amount: n, vfx: "stigmate", text: h.Name + " perd " + n + " PV (" + why + ").");
            if (!h.Alive) Down(h); else HeroSeize(h);
        }

        private void OnFoeDeath(FoeUnit f)
        {
            if (Duel != null && !Duel.FirstDeath(f)) return;   // une ombre ne tombe qu'une fois
            int[] left = (int[])f.Marks.Clone();
            if (!B.BurnJumpsOnDeath) left[(int)Suit.Baton] = 0;
            int carried = left.Sum();
            bool[] tags = (bool[])f.Tagged.Clone();
            for (int i = 0; i < 4; i++) { f.Marks[i] = 0; f.Tagged[i] = false; }
            Emit(AEvent.FoeDied, target: f.Id, vfx: "mort", text: f.Name + " tombe.");
            PreyDown(f);
            foreach (HeroUnit o in Heroes) if (o.ShadowFoe == f.Id) Designate(o);   // l'Ombre du Hibou en désigne un autre
            // Le Couteau Planté revient dans la main de son lanceur.
            if (f.KnifeBy >= 0 && f.KnifeCard != null)
            {
                HeroUnit owner = Hero(f.KnifeBy); CardInst knife = f.KnifeCard; f.KnifeBy = -1; f.KnifeCard = null;
                if (owner != null && owner.Alive && owner.Exhausted.Remove(knife))
                {
                    owner.Hand.Add(knife);
                    Emit(AEvent.Buffed, actor: owner.Id, target: owner.Id, card: knife.Def.Id, vfx: "couteau_revient", text: "Le couteau revient dans la main de " + owner.Name + ".");
                }
            }
            if (!B.Assault && AliveFoes.Any()) RelicsOnArcane();
            TraitOnFoeDeath(f);
            // Les Présages ne meurent pas avec l'ange : ils sautent sur le voisin le plus marqué. Sauf la Brûlure, qui s'éteint avec lui.
            // Rien d'autre de ce que la table a posé n'est perdu, et le Grand Arcane reste à portée dans les combats à plusieurs anges.
            if (!B.MarksJumpOnDeath || (carried == 0 && !tags.Any(x => x)) || Over) return;
            FoeUnit next = AliveFoes.Where(o => o != f).OrderByDescending(o => o.Marks.Sum()).ThenByDescending(o => o.Hp).FirstOrDefault();
            if (next == null) return;
            for (int i = 0; i < 4; i++) { next.Marks[i] += left[i]; next.Tagged[i] |= tags[i]; }
            Emit(AEvent.MarkApplied, target: next.Id, amount: carried, vfx: "saut", text: "Ce qui était écrit sur " + f.Name + " change de ligne : ses Marques sautent sur " + next.Name + ".");
            CheckArcane(next);
        }

        private void Down(HeroUnit h)
        {
            if (LandsOnFeet(h)) return;   // les cartes sont des chats (ArcanaCats.cs)
            h.Armor = 0; h.Ended = true; h.Familiar = null; h.Jailed = 0; h.Bubbles.Clear(); h.Slip = 0;
            h.Gage = 0; h.Burn = 0; h.DarkBubble = 0;
            if (BossPrey == h.Id) BossPrey = -1;
            EverDowned.Add(h.Id);
            Emit(AEvent.Downed, target: h.Id, vfx: "chute", text: h.Name + " tombe à terre.");
            if (AliveHeroes.Any() && !FreeHeroes.Any()) ReleaseAll("Plus personne ne lui tient tête : la Main lâche {0}.");
        }

        /// Le nom de ce qui donne ce pouvoir au héros : sa carte de Pouvoir, sinon sa relique, sinon le don de sa classe.
        private string PassiveSource(HeroUnit h, PassiveKind kind)
        {
            ArcanaCard card = Catalog.Cards.Values.FirstOrDefault(c => c.Passive == kind && h.Deck.Any(d => d.Def == c))
                ?? Catalog.Cards.Values.FirstOrDefault(c => c.Passive == kind);
            Relic rel = h.Relics.FirstOrDefault(r => r.Effects.Any(e => e.Passive == kind));
            if (rel != null && (card == null || !h.Deck.Any(d => d.Def == card))) return rel.Name;
            return card != null ? card.Name : h.Class.InnateName;
        }

        public const int ArmorCap = 999;

        /// « La Cuirasse » (PassiveKind.ForgeArmor) : l'Armure qu'elle donne à la fin de chaque tour du héros (Balance.CuirassePercent % de sa Forge).
        public int CuirasseArmor(HeroUnit h) => h == null || h.Forge <= 0 ? 0 : h.Forge * B.CuirassePercent / 100;

        public void GainArmor(HeroUnit h, int n, bool fromOwnCard, string vfx = "armure")
        {
            if (h == null || !h.Alive || n <= 0) return;
            if (Duel != null && Duel.Solo == this && B.DuelArmorPercent != 100) n = Math.Max(1, n * B.DuelArmorPercent / 100);
            // Plafond (Double Peau sous Carapace Éternelle doublait sans fin) : 999 Armure au plus.
            n = Math.Min(n, Math.Max(0, ArmorCap - h.Armor));
            if (n <= 0) return;
            h.Armor += n;
            Emit(AEvent.ArmorGained, target: h.Id, amount: n, vfx: vfx, text: h.Name + " gagne " + n + " Armure.");
            if (!fromOwnCard) return;
            int jug = h.Power(PassiveKind.OnArmorGainDamage);
            if (jug > 0) { FoeUnit r = RandomFoe(); if (r != null) HitFoe(h, r, jug, false, "maree"); }
            if (h.Has(PassiveKind.ShareArmorHalf) && n / 2 > 0)
                foreach (HeroUnit o in AliveHeroes.Where(o => o != h).ToList()) GainArmor(o, n / 2, false);
        }

        /// Combien de PV un soin de carte peut encore rendre à ce héros : ses blessures de ce combat (Balance.HealOnlyFightWounds).
        public int HealRoom(HeroUnit h) => h == null ? 0 : Math.Max(0, (B.HealOnlyFightWounds ? Math.Max(h.Hp, Math.Min(h.MaxHp, h.StartHp)) : h.MaxHp) - h.Hp);

        /// Le plus blessé de ceux qu'un soin de carte peut vraiment soigner. Avant, un héros entré blessé dans le combat, et donc impossible à
        /// soigner, prenait la place des autres : la carte ne rendait rien à personne (retour de Loïc sur la bêta 10, Charité Aveugle).
        public Fighter MostHealable(bool foes)
        {
            IEnumerable<Fighter> all = AliveHeroes.Where(o => HealRoom(o) > 0);
            if (foes) all = all.Concat(AliveFoes.Where(f => f.Hp < f.MaxHp));
            return all.OrderBy(f => f.Hp * 100 / f.MaxHp).FirstOrDefault();
        }

        private void Heal(HeroUnit h, int n, bool aside = false)
        {
            if (h == null || !h.Alive || n <= 0) return;
            // La vie est rare : un soin de carte ne rend que les blessures de ce combat. Une fiole, elle, soigne pour de bon.
            int top = B.HealOnlyFightWounds && !_fiole ? Math.Max(h.Hp, Math.Min(h.MaxHp, h.StartHp)) : h.MaxHp;
            int v = Math.Max(0, Math.Min(n, top - h.Hp));
            h.Hp += v;
            if (v == 0 && aside) return;   // le soin d'un coup qui vole la vie : rien à rendre, rien à dire
            Emit(AEvent.Healed, target: h.Id, amount: v, vfx: "soin", text: v > 0 || top >= h.MaxHp ? h.Name + " récupère " + v + " PV."
                : h.Name + " n'a pas de blessure de ce combat à refermer.");
        }

        public void AddMark(HeroUnit h, FoeUnit f, Suit s, int n)
        {
            if (!f.Alive || n <= 0) return;
            if (!B.Assault && Boss != null && Boss.Unit == f && Boss.ArcaneShields > 0)
            {
                Boss.ArcaneShields--;
                Emit(AEvent.Purged, actor: f.Id, target: f.Id, vfx: "sceau_silence", text: "Le Sceau du Silence avale la Marque (" + SuitName(s) + "). Encore " + Boss.ArcaneShields + ".");
                return;
            }
            f.Marks[(int)s] += n;
            f.Tagged[(int)s] = true;
            Emit(AEvent.MarkApplied, actor: h?.Id ?? -1, target: f.Id, amount: n, vfx: "marque_" + s.ToString().ToLowerInvariant(),
                text: f.Name + " : +" + n + " " + SuitName(s) + " (" + f.Marks[(int)s] + ").");
            CheckArcane(f);
            if (s == Suit.Denier) TrySeizeNow(f);
        }

        /// La Saisie a lieu tout de suite (idée et mesure du fil de recherche) : dès que le Gage d'un ange atteint ses PV, après un coup ou un Gage posé, il tombe.
        private void TrySeizeNow(FoeUnit f)
        {
            if (!B.SeizeNow || !f.Alive || Over) return;
            int gage = f.Marks[(int)Suit.Denier];
            if (gage <= 0 || gage < f.Hp) return;
            Emit(AEvent.Seized, target: f.Id, amount: gage, vfx: "saisie", text: "Saisie ! " + f.Name + " tombe : ses PV sont descendus à son Gage.");
            f.Hp = 0;
            OnFoeDeath(f);
        }

        private void ConsumeMarks(HeroUnit h, FoeUnit f)
        {
            int total = f.Marks.Sum();
            if (total == 0 && !f.Tagged.Any(x => x)) return;
            for (int i = 0; i < 4; i++) { f.Marks[i] = 0; f.Tagged[i] = false; }
            Emit(AEvent.MarksConsumed, actor: h.Id, target: f.Id, amount: total, vfx: "devore", text: "Les Marques de " + f.Name + " sont effacées.");
        }

        public static string SuitName(Suit s)
        {
            switch (s)
            {
                case Suit.Epee: return "Entaille";
                case Suit.Baton: return "Brûlure";
                case Suit.Coupe: return "Aveu";
                default: return "Gage";
            }
        }

        public IEnumerable<Suit> TeamSuits => Heroes.Where(h => !h.Class.NoSuit).Select(h => h.Class.Suit).Distinct();

        /// Les Marques des héros encore debout : ce sont elles qu'il faut réunir sur un ange.
        public IEnumerable<Suit> StandingSuits => FreeHeroes.Where(h => !h.Class.NoSuit).Select(h => h.Class.Suit).Distinct();

        /// Vrai si tous les héros debout, sauf éventuellement celui de la Marque « except », ont déjà marqué cet ange.
        public bool ArcaneReady(FoeUnit f, Suit except) =>
            StandingSuits.All(s => s == except || f.Tagged[(int)s]);

        /// Les héros debout qui n'ont pas encore marqué cet ange depuis le dernier Assaut général.
        public List<int> AssaultMissing(FoeUnit f) =>
            B.Assault ? FreeHeroes.Where(h => !f.Tagged[(int)h.Class.Suit]).Select(h => h.Id).ToList() : new List<int>();

        /// La règle, en une phrase, telle qu'il faut l'écrire à l'écran.
        public string AssaultRule => !B.Assault ? "" :
            "Assaut général : dès qu'un ange a été marqué par tous les héros debout, il perd " + B.AssaultPercent + " % de ses PV (" + B.AssaultBossPercent
            + " % pour un boss), il est sonné un tour, et chaque héros pioche " + B.AssaultDraw + " carte et gagne " + B.AssaultEnergy + " énergie. Ensuite, il faut le marquer à nouveau.";

        private void CheckArcane(FoeUnit f)
        {
            if (!B.Assault) return;
            List<Suit> suits = StandingSuits.ToList();
            if (suits.Count < 2 || !f.Alive) return;
            if (!suits.All(s => f.Tagged[(int)s])) return;
            for (int i = 0; i < 4; i++) f.Tagged[i] = false;
            if (Boss != null && Boss.Unit == f && Boss.ArcaneShields > 0)
            {
                Boss.ArcaneShields--;
                Emit(AEvent.Purged, actor: f.Id, target: f.Id, vfx: "sceau_silence", text: "Le Sceau du Silence étouffe l'Assaut général. Il ne servira qu'une fois.");
                return;
            }
            GrandArcanes++;
            int dmg = Math.Max(1, f.MaxHp * (f.Def.Unstoppable ? B.AssaultBossPercent : B.AssaultPercent) / 100);
            Emit(AEvent.GrandArcane, target: f.Id, amount: dmg, vfx: "grand_arcane", text: "ASSAUT GÉNÉRAL sur " + f.Name + " : " + dmg + " dégâts. Chaque héros pioche " + B.AssaultDraw + " carte et gagne " + B.AssaultEnergy + " énergie.");
            if (f.Def.Unstoppable) f.Weak += B.ArcaneWeakTurns; else f.Stunned = true;
            LoseHp(f, dmg, "grand_arcane", null);
            foreach (HeroUnit h in AliveHeroes.ToList())
            {
                if (B.ArcaneHeal > 0) Heal(h, B.ArcaneHeal);
                DrawCards(h, B.AssaultDraw);
                if (h.Ended) h.EnergyNext += B.AssaultEnergy; else h.Energy += B.AssaultEnergy;
            }
            RelicsOnArcane();
        }

        private bool CheckEnd()
        {
            if (Over) return true;
            if (!AliveFoes.Any()) { Over = true; Won = true; Emit(AEvent.Victory, vfx: "victoire", text: "Victoire."); }
            else if (!AliveHeroes.Any()) { Over = true; Won = false; Emit(AEvent.Defeat, vfx: "defaite", text: "Défaite."); }
            return Over;
        }

        public void Emit(AEvent kind, int actor = -1, int target = -1, int amount = 0, string card = null, string vfx = null,
            string text = null, Visibility vis = Visibility.Public, int forPlayer = -1, int blocked = 0)
        {
            Log.Add(new ArcanaEvent { Kind = kind, Actor = actor, Target = target, Amount = amount, Blocked = blocked, Card = card, Vfx = vfx, Text = Tidy(text), Visibility = vis, ForPlayer = forPlayer, Seq = Duel != null ? Duel.NextSeq() : 0 });
        }

        /// Les noms portent leur article (« Le Rat », « Les Trônes ») : on contracte « de Le » en « du », « à Le » en « au », etc.
        public static string Tidy(string t) => t == null ? null : t.Replace(" de Le ", " du ").Replace(" de Les ", " des ").Replace(" à Le ", " au ").Replace(" à Les ", " aux ");

        public static bool VisibleTo(ArcanaEvent e, int player) =>
            e.Visibility == Visibility.Public || (e.Visibility == Visibility.Private && e.ForPlayer == player);
    }
}
