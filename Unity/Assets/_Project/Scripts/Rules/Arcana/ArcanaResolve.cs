using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Tour des monstres et Voix du possédé.
    public sealed partial class ArcanaCombat
    {
        private void MonsterTurn()
        {
            Emit(AEvent.MonsterTurn, text: "Les anges agissent.");
            _foesActing = true;
            try { MonsterMoves(); } finally { _foesActing = false; }
        }

        /// Vrai pendant le tour des anges (un doigt replié à ce moment-là n'annule plus rien : le coup est parti).
        private bool _foesActing;

        private void MonsterMoves()
        {
            TraitBeforeMonsters();
            foreach (FoeUnit f in AliveFoes.ToList())
            {
                if (Over) { SpotHero = -1; return; }
                if (!f.Alive) continue;
                if (!Is(f, Trait.Empaille) && !Is(f, Trait.Politesse))
                {
                    // dit à l'écran : son Armure tombe quand vient son moment, pas celle de tous les anges au début de leur tour
                    if (f.Armor > 0) Emit(AEvent.ArmorLost, target: f.Id, amount: f.Armor, vfx: "armure_tombe");
                    f.Armor = 0;
                }
                f.Thorns = 0;   // les Piquants du Dos du Crapaud tombent avec son Armure
                if (f.Stunned)
                {
                    f.Stunned = false;
                    Emit(AEvent.Stunned, target: f.Id, vfx: "etourdi", text: f.Name + " est sonné et perd son tour.");
                    continue;
                }
                if (Boss != null && Boss.Unit == f) { BossResolve(); continue; }
                if (!TraitBeforeMove(f) || !f.Alive || Over) continue;
                Move done = f.Intent;
                DoMove(f, done, f.IntentTarget);
                TraitAfterMove(f, done);
            }
            SpotHero = -1;
        }

        private void DoMove(FoeUnit f, Move m, int targetId)
        {
            if (m == null) return;
            if (TraitMove(f, m, targetId)) return;
            if (HostMove(f, m, targetId)) return;
            switch (m.Op)
            {
                case MoveOp.Attack:
                    {
                        if (BellRinging)
                        {
                            for (int i = 0; i < m.Hits; i++)
                                foreach (HeroUnit all in AliveHeroes.ToList()) if (f.Alive) HitHero(f, all, FoeHit(f, m.Amount));
                            break;
                        }
                        HeroUnit t = Hero(targetId);
                        if (t == null || !t.Alive || t.Jailed > 0) t = FreeHeroes.OrderBy(_ => Rng.Next(1000)).FirstOrDefault();
                        for (int i = 0; i < m.Hits && t != null && t.Alive && f.Alive; i++) { HeroUnit g = Guardian(t); if (g.Alive) HitHero(f, g, FoeHit(f, m.Amount)); }
                        break;
                    }
                case MoveOp.AttackAll:
                    for (int i = 0; i < m.Hits; i++)
                        foreach (HeroUnit t in FreeHeroes.ToList()) { HeroUnit g = Guardian(t); if (f.Alive && g.Alive) HitHero(f, g, FoeHit(f, m.Amount) * TraitAttackPercent(f, t) / 100); }
                    break;
                case MoveOp.Armor:
                    f.Armor += m.Amount;
                    Emit(AEvent.ArmorGained, target: f.Id, amount: m.Amount, vfx: "armure", text: f.Name + " se protège (" + m.Amount + ").");
                    break;
                case MoveOp.Purge:
                    if (Boss != null && f == Boss.Unit) { BossShakeOff(f, true); break; }
                    {
                        // Un boss efface tout. Un ange ordinaire n'en efface qu'une part : la table garde de quoi reconstruire.
                        bool all = f.Def.Unstoppable || B.PurgePercent >= 100;
                        foreach (FoeUnit o in AliveFoes) for (int i = 0; i < 4; i++) { o.Marks[i] = all ? 0 : o.Marks[i] - (o.Marks[i] * B.PurgePercent + 99) / 100; o.Tagged[i] = false; }
                        Emit(AEvent.Purged, actor: f.Id, vfx: "purge", text: f.Name + (all ? " efface toutes les Marques." : " gomme. Dessous, on lit encore la moitié des Marques, mais il faut marquer à nouveau."));
                    }
                    break;
                case MoveOp.HealAllies:
                    foreach (FoeUnit o in AliveFoes)
                    {
                        int v = Math.Min(m.Amount, o.MaxHp - o.Hp);
                        if (v > 0) { o.Hp += v; Emit(AEvent.Healed, target: o.Id, amount: v, vfx: "soin", text: o.Name + " est soigné de " + v + "."); }
                    }
                    break;
                case MoveOp.Jam:
                    {
                        HeroUnit t = Hero(targetId);
                        if (t != null && t.Alive) Jam(t, Math.Max(1, m.Amount), f.Name);
                        break;
                    }
                case MoveOp.JamAll:
                    foreach (HeroUnit t in AliveHeroes.ToList()) Jam(t, Math.Max(1, m.Amount), f.Name);
                    break;
                case MoveOp.Strengthen:
                    f.Force += m.Amount;
                    Emit(AEvent.Buffed, target: f.Id, amount: m.Amount, vfx: "force", text: f.Name + " se renforce (+" + m.Amount + ").");
                    break;
                case MoveOp.Shadow:
                    ShadowMove();
                    break;
                case MoveOp.Stigma:
                    {
                        HeroUnit t = Hero(targetId);
                        if (t == null || !t.Alive) break;
                        AddCard(t, "stigmate", Math.Max(1, m.Amount), t.Draw);
                        Emit(AEvent.Cursed, actor: f.Id, target: t.Id, amount: m.Amount, vfx: "stigmate", text: f.Name + " marque " + t.Name + " : " + Math.Max(1, m.Amount) + " Stigmate(s) dans sa pioche.");
                        break;
                    }
                case MoveOp.Numb:
                    {
                        HeroUnit t = Hero(targetId);
                        if (t == null || !t.Alive) break;
                        t.EnergyNext -= Math.Max(1, m.Amount);
                        Emit(AEvent.Cursed, actor: f.Id, target: t.Id, amount: m.Amount, vfx: "voix_grippe", text: f.Name + " engourdit " + t.Name + " : " + Math.Max(1, m.Amount) + " énergie de moins au prochain tour.");
                        break;
                    }
                case MoveOp.NumbAll:
                    foreach (HeroUnit t in AliveHeroes.ToList()) t.EnergyNext -= Math.Max(1, m.Amount);
                    Emit(AEvent.Cursed, actor: f.Id, amount: m.Amount, vfx: "voix_grippe", text: f.Name + " engourdit toute la table : " + Math.Max(1, m.Amount) + " énergie de moins au prochain tour.");
                    break;
                case MoveOp.Dissonance:
                    if (Boss != null && f == Boss.Unit) { BossShakeOff(f, false); break; }
                    {
                        bool any = f.Marks.Sum() > 0 || f.Tagged.Any(x => x);
                        int cut = HalveBestMark(f, out Suit suit);
                        if (any) Emit(AEvent.MarksConsumed, actor: f.Id, target: f.Id, amount: cut, vfx: "voix_parjure", text: f.Name + " efface sa Marque « " + SuitName(suit) + " »" + (cut > 0 ? " (" + cut + " en moins)." : "."));
                        break;
                    }
            }
        }

        /// Efface la Marque la plus avancée d'un ange : la moitié de ce qui est empilé, et il n'est plus « marqué » par ce héros.
        private int HalveBestMark(FoeUnit f, out Suit suit)
        {
            suit = Suit.Epee;
            int best = -1;
            for (int i = 0; i < 4; i++)
            {
                if (f.Marks[i] == 0 && !f.Tagged[i]) continue;
                if (best < 0 || (f.Tagged[i] && !f.Tagged[best]) || (f.Tagged[i] == f.Tagged[best] && f.Marks[i] > f.Marks[best])) best = i;
            }
            if (best < 0) return 0;
            int cut = (f.Marks[best] + 1) / 2;
            f.Marks[best] -= cut;
            f.Tagged[best] = false;
            suit = (Suit)best;
            return cut;
        }

        private void Jam(HeroUnit t, int n, string by)
        {
            AddCard(t, "parasite", n, t.Discard);
            Emit(AEvent.Cursed, target: t.Id, amount: n, vfx: "parasite", text: by + " glisse " + n + " Membre(s) fantôme(s) dans la défausse de " + t.Name + ".");
        }

        private void HitHero(FoeUnit f, HeroUnit t, int amount)
        {
            if (t.Jailed > 0 || t.Cell || t.CatRound == Round) return;   // CatRound : il vient de retomber sur ses pattes (ArcanaCats.cs)
            if (SlipAway(f, t, amount)) return;
            if (SheepTakes(f, t, amount)) return;
            if (amount > 0) amount += PreyExtra(f, t);   // la Proie de Melchisédech (carte du Chien)
            if (amount > 0 && t.EvilEyeRound == Round) amount = amount * (100 + B.EvilEyePercent) / 100;   // l'Œil qui frappe
            HeroUnit holder = Holder(t);
            if (holder != null && amount - Math.Min(t.Armor, amount) - (t.Familiar?.Hp ?? 0) >= t.Hp)
            {
                Emit(AEvent.Buffed, actor: holder.Id, target: t.Id, vfx: "moufle", text: holder.Name + " tient la main de " + t.Name + " : le coup est pour lui.");
                HitHero(f, holder, amount);
                return;
            }
            // Déjà-vu (Les Backrooms) : le premier coup du tour reviendra une seconde fois, tel quel
            bool again = t.DejaVu > 0 && !t.DejaVuHit && amount > 0;
            if (again) t.DejaVuHit = true;
            int blocked = Math.Min(t.Armor, amount);
            t.Armor -= blocked;
            int dealt = FamiliarAbsorb(f, t, amount - blocked);
            HeroHpLost += Math.Min(dealt, t.Hp);
            t.Hp = Math.Max(0, t.Hp - dealt);
            Emit(AEvent.Damaged, actor: f.Id, target: t.Id, amount: dealt, blocked: blocked, vfx: "coup_ange",
                text: f.Name + " frappe " + t.Name + " : " + dealt + (blocked > 0 ? " (" + blocked + " parés)" : "") + ".");
            int thorns = t.Thorns + t.TempThorns;
            if (thorns > 0) LoseHp(f, thorns, "verrues", f.Name + " se pique : " + thorns + ".");
            int gash = t.Power(PassiveKind.HitGash);
            if (gash > 0 && f.Alive) AddMark(t, f, Suit.Epee, gash);
            // Peau de Crapaud : elle agit depuis la main, sans être jouée.
            int skin = t.Alive ? t.Hand.Where(q => q.Def.HandThorns > 0).Sum(q => q.Def.HandThorns + (q.Up ? Math.Max(1, (q.Def.HandThorns * B.UpgradePercent + 50) / 100) : 0)) : 0;
            if (skin > 0 && f.Alive) LoseHp(f, skin, "peau_de_crapaud", f.Name + " se brûle les doigts sur la Peau de Crapaud : " + skin + ".");
            TraitOnHeroHurt(f, t, dealt);
            DogsOnHurt(f, t, dealt);
            int grudge = dealt > 0 && t.Alive ? t.Power(PassiveKind.HurtForge) : 0;
            if (grudge > 0) DoForge(t, grudge);
            int ranc = dealt > 0 && t.Alive ? t.Power(PassiveKind.HurtForce) : 0;
            if (ranc > 0) { t.Force += ranc; Emit(AEvent.Buffed, actor: t.Id, target: t.Id, amount: ranc, vfx: "force", text: t.Name + " gagne " + ranc + " Force (Rancune)."); }
            if (!t.Alive) { Down(t); return; }
            HeroSeize(t);   // le Gage de Melchisédech (carte du Rat) : il tombe si ses PV sont descendus à son Gage
            if (t.Alive && again && f.Alive && !Over)
            {
                Emit(AEvent.Cursed, actor: f.Id, target: t.Id, vfx: "deja_vu", text: "Déjà-vu : " + t.Name + " reçoit ce coup une seconde fois.");
                HitHero(f, t, amount);
            }
        }

        // ---------- Voix du possédé ----------

        public bool UseVoice(int heroId, ShadowOp op, int targetId)
        {
            HeroUnit h = Hero(heroId);
            if (Over || Announcing || h == null || !h.Possessed || h.Voices <= 0 || !h.Alive) return false;
            if (EyesMode) return EyeVoice(h, op, targetId);
            if (op > ShadowOp.Malefice) return false;
            if (VoiceShieldRound == Round)
            {
                h.Voices--;
                Emit(AEvent.Voice, vfx: "silence_rangs", text: "Une Voix s'est levée. Le silence l'a couverte.");
                Emit(AEvent.Voice, actor: h.Id, amount: h.Voices, text: "Ta voix n'a pas porté. Il t'en reste " + h.Voices + ".", vis: Visibility.Private, forPlayer: h.Id);
                return true;
            }
            if (!DoVoice(op, targetId)) return false;
            TraitOnVoice(op, targetId);
            h.Voices--;
            Emit(AEvent.Voice, actor: h.Id, amount: h.Voices, text: "Ta voix a porté. Il t'en reste " + h.Voices + ".", vis: Visibility.Private, forPlayer: h.Id);
            return true;
        }

        private void ShadowMove()
        {
            var ops = ((ShadowOp[])Enum.GetValues(typeof(ShadowOp))).Where(o => o <= ShadowOp.Malefice).ToArray();   // les anges n'ont que les cinq Voix
            for (int tries = 0; tries < 6; tries++)
            {
                ShadowOp op = ops[Rng.Next(ops.Length)];
                bool onFoe = op == ShadowOp.Murmure || op == ShadowOp.Dissonance || op == ShadowOp.FauxPas;
                int target = onFoe ? (RandomFoe()?.Id ?? -1) : AliveHeroes.OrderBy(_ => Rng.Next(1000)).Select(x => x.Id).FirstOrDefault();
                if (DoVoice(op, target)) { TraitOnVoice(op, target); return; }
            }
        }

        /// Les unités qu'une Voix peut viser en ce moment (ids, comme FoeView.Id et HeroView.Id), pour l'écran du possédé :
        /// un ange vivant pour Murmure et Faux pas, un ange vivant qui porte une Marque pour Parjure, un héros vivant pour Grippe
        /// et Maléfice. Mêmes conditions que DoVoice (retour de Loïc du 13 décembre : « Faux pas » ne marchait pas, l'écran
        /// proposait des héros).
        public List<int> VoiceTargets(ShadowOp op)
        {
            switch (op)
            {
                case ShadowOp.Murmure:
                case ShadowOp.FauxPas:
                    return Foes.Where(f => f.Alive).Select(f => f.Id).ToList();
                case ShadowOp.Dissonance:
                    return Foes.Where(f => f.Alive && (f.Marks.Sum() > 0 || f.Tagged.Any(x => x))).Select(f => f.Id).ToList();
                case ShadowOp.Grippe:
                case ShadowOp.Malefice:
                    return AliveHeroes.Select(h => h.Id).ToList();
                case ShadowOp.OeilFrappe:
                    // l'Œil qui frappe : n'importe quel héros debout, le possédé compris (pour brouiller les pistes)
                    return EyesMode && EyesLeft.Contains(op) ? AliveHeroes.Select(h => h.Id).ToList() : new List<int>();
                case ShadowOp.OeilReveil:
                    // l'Œil qui réveille : un ange debout qui a perdu de la vie
                    return EyesMode && EyesLeft.Contains(op) ? AliveFoes.Where(f => f.Hp < f.MaxHp).Select(f => f.Id).ToList() : new List<int>();
            }
            return new List<int>();
        }

        /// Toutes les voix s'annoncent de la même façon, sans auteur : la table ne sait pas si c'est
        /// le possédé ou un monstre.
        private bool DoVoice(ShadowOp op, int targetId)
        {
            FoeUnit f = Foe(targetId);
            HeroUnit t = targetId < FoeIdBase ? Hero(targetId) : null;
            if (t != null && t.Cell) t = null;   // en prison : aucun œil ne l'atteint
            switch (op)
            {
                case ShadowOp.Murmure:
                    if (f == null || !f.Alive) return false;
                    f.Armor += B.MurmureArmor;
                    Emit(AEvent.Voice, target: f.Id, amount: B.MurmureArmor, vfx: "voix_murmure", text: "Une voix murmure : " + f.Name + " gagne " + B.MurmureArmor + " Armure.");
                    return true;
                case ShadowOp.FauxPas:
                    if (f == null || !f.Alive) return false;
                    f.Force += B.FauxPasForce;
                    Emit(AEvent.Voice, target: f.Id, amount: B.FauxPasForce, vfx: "voix_fauxpas", text: "Une voix encourage " + f.Name + " : +" + B.FauxPasForce + " Force.");
                    return true;
                case ShadowOp.Dissonance:
                    {
                        if (f == null || !f.Alive || (f.Marks.Sum() == 0 && !f.Tagged.Any(x => x))) return false;
                        int cut = HalveBestMark(f, out Suit best);
                        Emit(AEvent.Voice, target: f.Id, amount: cut, vfx: "voix_parjure", text: "Une voix se parjure : la Marque « " + SuitName(best) + " » de " + f.Name + " s'efface" + (cut > 0 ? " (" + cut + " en moins)." : "."));
                        return true;
                    }
                case ShadowOp.Grippe:
                    if (t == null || !t.Alive) return false;
                    t.EnergyNext -= 1;
                    Emit(AEvent.Voice, target: t.Id, amount: 1, vfx: "voix_grippe", text: "Une voix engourdit " + t.Name + " : 1 énergie de moins au prochain tour.");
                    return true;
                case ShadowOp.Malefice:
                    if (t == null || !t.Alive) return false;
                    AddCard(t, "stigmate", 1, t.Draw);
                    Emit(AEvent.Voice, target: t.Id, amount: 1, vfx: "voix_stigmate", text: "Une voix marque " + t.Name + " : un Stigmate dans sa pioche.");
                    return true;
            }
            return false;
        }

        // ---------- Vue par joueur ----------

        /// Ce qu'un joueur a le droit de voir : sa main, et seulement le nombre de cartes des autres.
        /// L'énergie que ses reliques donnent à ce héros à chaque tour, sans condition (pas celles d'un tour sur trois).
        public static int TurnEnergyOf(HeroUnit h) =>
            h == null ? 0 : h.Relics.Sum(r => r.Effects.Where(e => e.Kind == RelicKind.TurnEnergy && e.Every <= 1).Sum(e => e.Amount));

        public PlayerView ViewFor(int player)
        {
            var v = new PlayerView { Player = player, Round = Round, Over = Over, Won = Won };
            foreach (HeroUnit h in Heroes)
            {
                var hv = new HeroView
                {
                    Id = h.Id, Name = h.Name, ClassId = h.Class.Id, Hp = h.Hp, MaxHp = h.MaxHp, Armor = h.Armor, Energy = h.Energy,
                    Force = h.Force + h.TempForce, Ended = h.Ended, HandCount = h.Hand.Count, DrawCount = h.Draw.Count,
                    DiscardCount = h.Discard.Count, ExhaustCount = h.Exhausted.Count,
                    Shadow = h.Shadow, ShadowPlays = h.ShadowPlays, Relics = h.Relics.Select(r => r.Id).ToList(), Fioles = h.Fioles.Select(f => f.Id).ToList(), GuardedBy = h.GuardedBy,
                    Forge = h.Forge, Flame = h.Flame, CandleSlots = CandleSlots(h), Familiar = FamiliarOf(h), AssaultHeldUp = h.AssaultHeldUp, SelfBled = h.SelfBled, Belly = h.Belly, StartHp = h.StartHp, Statuses = StatusesOf(h), ShownCover = h.ShownCover, Shown = IsShown(h), Jailed = h.Jailed, JailBreak = h.JailBreak, RobotLimb = h.RobotLimb, KeptArmor = h.KeptArmor, KeptArmorBy = h.KeptArmorBy,
                    Candles = h.Candles.Select(q => q.Kind).ToList(), CandleCharges = h.Candles.Select(q => q.Charge).ToList()
                };
                hv.Open = h.Open;
                if (h.Id == player || h.Open)
                {
                    hv.Hand = h.Hand.Select(c => new CardView
                    {
                        Id = c.Def.Id, Name = c.Label, Cost = CostOf(h, c), PrintedCost = c.Def.CostX ? CostOf(h, c) : PrintedCost(c), CostWhy = CostNote(h, c), Text = ArcanaText.Describe(this, h, c), ShadowText = ArcanaText.ShadowNote(this, h, c), ShadowFull = ArcanaText.ShadowDescribe(this, h, c),
                        TextBase = Grown(ArcanaText.Describe(this, h, c, false), ArcanaText.Describe(this, h, c)), ShadowBase = Grown(ArcanaText.ShadowDescribe(this, h, c, false), ArcanaText.ShadowDescribe(this, h, c)),
                        Aimed = h.Id == player ? AimedTexts(h, c) : new List<AimedText>(),
                        Playable = !Announcing && !c.Def.Unplayable && CostOf(h, c) <= h.Energy && !h.Ended && h.Jailed == 0 && !(c.Def.NeedsEmptyDraw && h.Draw.Count > 0) && (CardCap == 0 || CardsThisRound < CardCap) && !AtoutBlocked(h, c) && !NothingToGive(h, c) && (AimOf(h, c) == Aim.None || TargetsOf(h, c).Count > 0), WhyNot = WhyNot(h, c), Targets = TargetsOf(h, c), Aim = AimOf(h, c), FallsOn = FallsOnDesignated(h, c) ? Designated(h)?.Id ?? -1 : -1,
                        ClassId = c.Def.ClassId, Kind = c.Def.Kind, Rarity = c.Def.Rarity, Vfx = c.Def.Vfx, Up = c.Up, BreakIn = c.Def.BreakIn, Uses = c.Uses, Style = ArcanaBag.StyleName(Catalog, c.Def),
                        MainOp = c.Def.Effects.Count > 0 ? c.Def.Effects[0].Op.ToString() : c.Def.Kind.ToString()
                    }).ToList();
                    if (h.Id == player) { hv.Possessed = h.Possessed; hv.Voices = h.Voices; }
                }
                v.Heroes.Add(hv);
            }
            bool sees = player == BossPlayerId || (Hero(player) != null && Hero(player).Alive && Hero(player).Has(PassiveKind.RevealIntents));
            // Le maximum affiché compte l'énergie qu'une relique donne à CHAQUE tour (Le Diable par la Queue, le Suaire…). Loïc, 18 décembre :
            // « quand tu as tout dépensé ça met 0/3 au lieu de 0/4 ».
            v.EnergyMax = B.Energy + TurnEnergyOf(Hero(player)); v.Announcing = Announcing;
            foreach (FoeUnit f in Foes)
            {
                int linkHero = TraitLink(f, out string link);
                string linkText = LinkHelp(f, out string linkTitle);
                var fv = new FoeView
                {
                    Link = link, LinkHero = linkHero, LinkTitle = linkTitle, LinkText = linkText,
                    Id = f.Id, Name = f.Name, FoeId = f.Def.Id, Hp = f.Hp, MaxHp = f.MaxHp, GobbleAt = player >= 0 && player < Heroes.Count && CanGobble(Heroes[player]) ? GobbleLimit(Heroes[player], f) : 0, Armor = f.Armor, Marks = (int[])f.Marks.Clone(), Tagged = B.Assault ? (bool[])f.Tagged.Clone() : new bool[4], Statuses = StatusesOf(f), AssaultMissing = f.Alive ? AssaultMissing(f) : new List<int>(), Weak = f.Weak, Force = f.Force,
                    Stunned = f.Stunned, PlayedBySomeone = Boss != null && Boss.Unit == f,
                    RuleName = f.Def.RuleName, Rule = f.Def.Rule, RuleState = TraitState(f), Bound = f.Bound, Finger = Finger(f), Cage = f.Cage,
                    Intent = f.Alive && (!IsHidden(f) || sees) ? IntentText(f) : (f.Alive ? "?" : ""),
                    IntentTarget = !IsHidden(f) || sees ? f.IntentTarget : -1
                };
                // L'ange désigné par l'Ombre du Hibou : vu de toute la table tant qu'il est en Ombre ; en Lumière, de lui seul, s'il a en main une
                // carte qui passe en Ombre et frappe aussitôt.
                HeroUnit owl = Heroes.FirstOrDefault(h => h.Alive && Designated(h) == f && (h.Shadow || (h.Id == player && h.Hand.Any(q => FallsOnDesignated(h, q)))));
                if (owl != null && f.Alive)
                {
                    fv.ShadowBy = owl.Id;
                    fv.Statuses.Insert(0, new StatusView { Id = "designe", Name = "Désigné", Bad = true, Text = "L'Ombre l'a tiré au hasard : la prochaine carte de " + owl.Name + " qui frappe un ange tombe sur lui. Puis elle en désigne un autre." });
                }
                if (Duel != null)
                {
                    HeroUnit real = Duel.RealOf(this, f);
                    fv.HeroClass = real?.Class.Id ?? ""; fv.HeroId = real?.Id ?? -1;
                    fv.Intent = ""; fv.IntentTarget = -1;
                    if (f.Alive) { fv.Intents.Add(Duel.IntentFor(this, f, sees)); fv.Intent = fv.Intents[0].Text; }
                }
                else if (f.Alive && Boss != null && Boss.Unit == f)
                {
                    foreach (BossPlay bp in Boss.Committed)
                    {
                        if (bp.Hidden && !sees)
                        {
                            string hh = HiddenHelp(f, true, out string ht);
                            fv.Intents.Add(new IntentView { Hidden = true, Kind = "Inconnue", Target = -1, Text = "?", Title = ht, Help = hh });
                            continue;
                        }
                        Move bm = bp.Card.Move;
                        int shown = bm.IsAttack ? BossPlayHit(bp) : bm.Op == MoveOp.DarkBubble ? AsPlayed(bp, () => FoeHit(f, bm.Amount)) : bm.Amount;
                        string help = AsPlayed(bp, () => MoveHelp(f, bm, bp.Target, shown, out string _));
                        // la Balle du Chien : dire ce qu'elle rapporte, si celui qui regarde a le droit de le voir
                        BossPlay fetched = bm.Op == MoveOp.Fetch ? FetchedBy(bp) : null;
                        if (fetched != null && (!fetched.Hidden || sees)) help = f.Name + " va rejouer « " + fetched.Card.Name + " », la carte posée juste avant : " + MoveText(f, fetched.Card.Move, fetched.Target) + ".";
                        string line = bm.Op == MoveOp.Fetch && fetched != null && fetched.Hidden && !sees ? "va rejouer la carte cachée posée juste avant" : PlayText(bp);
                        fv.Intents.Add(new IntentView { Kind = bm.Op.ToString(), Amount = shown, Hits = bm.Op == MoveOp.Bellows ? 2 : bm.Hits /* les Brûlures doublent : « ×2 » */, Target = bp.Target, Text = bp.Card.Name + " : " + line, CardId = bp.Card.Id, Hidden = bp.Hidden,
                            Title = bp.Card.Name, Help = help + (bp.Hidden ? " Les héros ne voient pas ce coup." : ""), Picto = MovePicto(bm.Op) });
                    }
                    fv.Intent = string.Join(" ; ", fv.Intents.Select(i => i.Text));
                }
                else if (f.Alive && f.Intent != null)
                {
                    if (IsHidden(f) && !sees)
                    {
                        string hh = HiddenHelp(f, false, out string ht);
                        fv.Intents.Add(new IntentView { Hidden = true, Kind = "Inconnue", Target = -1, Text = "?", Title = ht, Help = hh });
                    }
                    else
                    {
                        int shown = f.Intent.IsAttack ? IntentDamage(f) : f.Intent.Amount;
                        string help = MoveHelp(f, f.Intent, f.IntentTarget, shown, out string title);
                        fv.Intents.Add(new IntentView { Kind = f.Intent.Op.ToString(), Amount = shown, Hits = f.Intent.Hits, Target = f.IntentTarget, Text = IntentText(f), Hidden = IsHidden(f),
                            Title = title, Help = help + (IsHidden(f) ? " Les héros sans l'Œil de Nuit ne le voient pas." : ""), Picto = MovePicto(f.Intent.Op) });
                    }
                }
                v.Foes.Add(fv);
            }
            if (Boss != null && player == BossPlayerId)
                v.Boss = new BossView
                {
                    Energy = Boss.Energy, EnergyMax = Boss.EnergyMax, DrawCount = Boss.Draw.Count, DiscardCount = Boss.Discard.Count, HiddenLeft = Boss.HiddenLeft, VeilAll = Boss.VeilAll,
                    Hand = Boss.Hand.Select(c => new BossCardView { Id = c.Id, Name = c.Name, Cost = c.Cost, Text = BossCardText(c), NeedsTarget = c.NeedsTarget, Playable = Announcing && c.Cost <= Boss.Energy, TextBase = Grown(BossCardText(c, false), BossCardText(c)), MainOp = c.Move.Op.ToString() }).ToList()
                };
            return v;
        }
    }

    public sealed class PlayerView
    {
        public int Player; public int Round; public bool Over; public bool Won;
        public int EnergyMax;
        /// Vrai pendant que Melchisédech (joué par le possédé) pose ses cartes : les héros attendent.
        public bool Announcing;
        public List<HeroView> Heroes = new List<HeroView>();
        public List<FoeView> Foes = new List<FoeView>();
        /// Rempli seulement pour celui qui joue Melchisédech.
        public BossView Boss;
    }

    public sealed class BossView
    {
        public int Energy; public int EnergyMax; public int DrawCount; public int DiscardCount; public int HiddenLeft;
        /// Les Yeux du Hibou : toutes les cartes qu'il pose ce tour sont cachées d'office.
        public bool VeilAll;
        public List<BossCardView> Hand;
    }

    public sealed class BossCardView
    {
        public string Id; public string Name; public int Cost; public string Text; public bool NeedsTarget; public bool Playable; public string MainOp;
        /// Le texte avec ses chiffres normaux, sans la Force ni l'Affaibli de Melchisédech ; null si rien n'a changé.
        public string TextBase;
    }

    /// Une intention lisible par l'écran : genre (Attack, AttackAll, Armor...), valeur, nombre de coups, cible.
    /// Cachée : Kind = « Inconnue ».
    public sealed class IntentView
    {
        public string Kind; public int Amount; public int Hits = 1; public int Target = -1; public bool Hidden; public string Text; public string CardId;
        /// Pour la bulle au survol : le nom du coup et une phrase complète (ArcanaHelp.cs). Picto : la clé du dessin d'un coup qui a le sien.
        public string Title; public string Help; public string Picto;
    }

    public sealed class HeroView
    {
        public int Id; public string Name; public string ClassId; public int Hp; public int MaxHp; public int Armor; public int Energy; public int Force;
        public bool Ended; public int HandCount; public int DrawCount; public int DiscardCount; public int ExhaustCount;
        public bool Possessed; public int Voices;
        /// La Forge (bonus de L'Épée), la Flamme et les cierges allumés (0 rouge, 1 blanc, 2 noir ; charge du noir). Publics.
        /// Le Hibou : en Ombre ou en Lumière, et le nombre de cartes jouées en Ombre (payées au retour). Publics.
        public bool Shadow; public int ShadowPlays;
        /// Les reliques du héros (identifiants de Catalog.Relics). Publiques : tout le monde voit qui porte quoi.
        public List<string> Relics = new List<string>();
        /// Les fioles du héros (identifiants de Catalog.Fioles). Publiques.
        public List<string> Fioles = new List<string>();
        /// Le héros qui encaisse à sa place ce tour (Provocation), ou -1.
        public int GuardedBy = -1;
        /// Le familier du Serpent (public : toute la table le voit), null s'il n'en a pas.
        public FamiliarView Familiar;
        /// Pour l'enquête (publics, depuis le début du combat) : tours finis où ce héros était le seul à ne pas avoir marqué un ange pour l'Assaut général ;
        /// Armure, soins et Gardes donnés à un allié montré du doigt par la Main de Dieu. Shown : la Main le montre du doigt en ce moment.
        public int AssaultHeldUp; public int ShownCover; public bool Shown;
        /// Vrai : sa main se joue à découvert (sous surveillance, ou L'Œil de la Taupe) ; Hand est alors remplie pour toute la table.
        public bool Open;
        /// Enfermé par l'Index de la Main de Dieu : tours restants (0 = libre). JailBreak, pour l'enquête : dégâts infligés à la Main pendant qu'un allié était enfermé.
        public int Jailed; public int JailBreak;
        /// « L'Enlèvement » : le membre robot du héros (-1 aucun ; 0 bras gauche, 1 bras droit, 2 jambe gauche, 3 jambe droite). Public.
        public int RobotLimb = -1;
        /// L'Armure tombe à zéro au début de chaque tour. Si une carte en fait garder (Cuir Épais, Carapace Éternelle) : combien a été gardé ce tour, et grâce à quoi.
        /// À écrire à côté de l'Armure, pour que la table ne croie pas à une erreur.
        public int KeptArmor; public string KeptArmorBy;
        /// Ses PV en entrant dans ce combat : un soin de carte ne le remonte pas plus haut. À marquer d'un cran sur la barre de vie.
        public int StartHp;
        /// PV que ses propres cartes lui ont coûtés pendant ce combat : la moitié lui revient si le combat est gagné.
        public int SelfBled;
        /// « Le Ventre » : Bouchées avalées depuis le début de la partie (0 pour qui ne joue pas la Gueule).
        public int Belly;
        /// Tous ses états du moment (malus d'abord), prêts à écrire : nom, chiffre, phrase. Voir StatusView.
        public List<StatusView> Statuses = new List<StatusView>();
        public int Forge; public int Flame; public int CandleSlots; public List<int> Candles = new List<int>(); public List<int> CandleCharges = new List<int>();
        public List<CardView> Hand;
    }

    public sealed class CardView
    {
        public string Id; public string Name; public int Cost; public string Text; public bool Playable; public Aim Aim;
        /// PrintedCost : le coût écrit sur la carte ; Cost peut s'en écarter en combat, CostWhy dit pourquoi (vide sinon).
        public int PrintedCost; public string CostWhy;
        /// Les unités que la carte peut viser maintenant, et pourquoi elle ne se joue pas (vide sinon).
        public List<int> Targets = new List<int>(); public string WhyNot;
        public string ClassId; public CardKind Kind; public Rarity Rarity; public string MainOp; public string Vfx; public bool Up;
        /// « Rodage » : la carte s'améliore toute seule après BreakIn utilisations dans la partie ; Uses = déjà faites. BreakIn 0 : pas de Rodage.
        public int BreakIn; public int Uses;
        /// Le nom du style de la carte, à écrire dessus (« La Forge », « Clair-Obscur »…). Null : carte de base, louche, jeton, OVNI.
        public string Style;
        /// Hibou en Ombre : ce que la carte fait à la place de son Armure ou de ses soins. Null sinon.
        public string ShadowText;
        /// Hibou en Ombre : le texte entier de la carte tel qu'elle agit (Armure et soins réécrits en dégâts). Null si rien ne change.
        public string ShadowFull;
        /// Le texte (et son texte d'Ombre) sans ce que la carte a gagné depuis qu'elle est en main : tours passés en main, Forge, Armure…
        /// Null quand rien n'a changé. L'écran compare avec Text : vert pour un chiffre qui a monté, rouge pour un chiffre qui a baissé.
        public string TextBase; public string ShadowBase;
        /// Hibou en Ombre : l'ange désigné que cette carte frappera (il n'y a rien à viser). -1 sinon.
        public int FallsOn = -1;
        /// Le texte de la carte pour chaque ange qui change ses chiffres (Entailles, Proie, règle de l'ange), à montrer pendant la visée.
        public List<AimedText> Aimed = new List<AimedText>();
    }

    public sealed class FoeView
    {
        public int Id; public string Name; public string FoeId; public int Hp; public int MaxHp; public int Armor; public int[] Marks; public int Weak; public int Force;
        public bool Stunned; public bool PlayedBySomeone;
        /// « Gober » : à ce nombre de PV ou moins, un Serpent qui Gobe cet ange l'avale tout rond. 0 : trop gros (gardien, Melchisédech).
        public int GobbleAt;
        /// L'Assaut général : quelles Marques ont été posées depuis le dernier Assaut (une case par Marque : Épée, Bâton, Coupe, Denier),
        /// et quels héros debout n'ont pas encore marqué cet ange. Quand cette liste est vide, l'Assaut éclate.
        public bool[] Tagged; public List<int> AssaultMissing = new List<int>();
        /// Tous ses états du moment (malus d'abord), prêts à écrire : nom, chiffre, phrase. Voir StatusView.
        public List<StatusView> Statuses = new List<StatusView>();
        public string Intent; public int IntentTarget;
        public List<IntentView> Intents = new List<IntentView>();
        /// La règle propre à cet ange : son nom, sa phrase, et son état ce tour (« Yeux ouverts : 3 »). Vide s'il n'en a pas.
        public string RuleName; public string Rule; public string RuleState;
        /// Le héros lié à cet ange (son reflet, son préféré), -1 sinon.
        public int Bound = -1;
        /// Le Hibou dont l'Ombre a désigné cet ange (ses coups tomberont sur lui) ; -1 : aucun.
        public int ShadowBy = -1;
        /// Le héros que sa règle désigne en ce moment et le dessin qui le dit (coeur, miroir, regard, echo) : ArcanaCombat.TraitLink. -1 et vide : personne.
        public string Link = ""; public int LinkHero = -1; public string LinkTitle = ""; public string LinkText = "";
        /// La Main de Dieu : le doigt qui joue ce tour (0 pouce, 1 index, 2 majeur, 3 annulaire, 4 auriculaire, 5 le poing ; -1 : aucun, ou ce n'est pas elle),
        /// et les dégâts qu'il reste à lui infliger pour libérer le héros enfermé (0 : personne n'est enfermé).
        public int Finger = -1; public int Cage;
        /// La Révélation en duel : cet ennemi est un héros (le corps du révélé, ou l'ombre d'un loyal). Sa classe, et son identifiant
        /// de héros dans le combat d'en face. Vide et -1 partout ailleurs.
        public string HeroClass = ""; public int HeroId = -1;
    }

    public static class ArcanaText
    {
        /// Les chiffres qui ont grossi entre le texte de base et le texte du moment : leur rang parmi les nombres du texte (0 = le premier
        /// nombre écrit). Vide si rien n'a grossi, ou si les deux textes n'ont pas le même nombre de nombres. Sert à l'écran et aux essais.
        public static List<int> GrownNumbers(string basis, string now) => Moved(basis, now, 1);

        /// Pareil pour les chiffres qui ont baissé (écrits en rouge).
        public static List<int> ShrunkNumbers(string basis, string now) => Moved(basis, now, -1);

        private static readonly System.Text.RegularExpressions.Regex Number = new System.Text.RegularExpressions.Regex(@"\d+");

        private static List<int> Moved(string basis, string now, int way)
        {
            var moved = new List<int>();
            if (string.IsNullOrEmpty(basis) || string.IsNullOrEmpty(now) || basis == now) return moved;
            var a = Number.Matches(basis); var b = Number.Matches(now);
            if (a.Count != b.Count) return moved;
            for (int i = 0; i < a.Count; i++) if (int.Parse(b[i].Value).CompareTo(int.Parse(a[i].Value)) == way) moved.Add(i);
            return moved;
        }

        /// Le texte d'une carte, avec ses chiffres à jour : {0}, {1}... renvoient aux effets de la carte.
        /// « live » faux : les chiffres normaux de la carte, sans ce que le combat change (l'écran compare les deux : vert si le chiffre a monté,
        /// rouge s'il a baissé). « on » : l'ange visé, s'il y en a un.
        public static string Describe(ArcanaCombat k, HeroUnit h, CardInst c, bool live = true, FoeUnit on = null)
        {
            string s = c.Def.Text ?? "";
            for (int i = 0; i < c.Def.Effects.Count; i++)
            {
                Fx fx = c.Def.Effects[i];
                // Le chiffre écrit compte déjà ce que la carte a gagné : la Forge du combat (« 8 dégâts » devient « 12 » après Forge 4),
                // les tours passés en main d'une carte Veille (« 6 dégâts, +3 par tour » devient « 12 dégâts, +3 par tour » après 2 tours),
                // la Force, les bonus de Pouvoir (Babioles Aiguisées)… (ArcanaLive.cs)
                int v = k != null ? k.ShownValue(h, c, i, live, on) : fx.Amount;
                if (k != null && h != null && live && fx.Op == Op.Damage && fx.Amount == 0 && !s.Contains("{" + i + "}")) s = Equal(s, k.ShownEqual(h, c, i, on));
                s = Agree(s, i, v).Replace("{" + i + "}", v.ToString());
            }
            if (c.Def.Kind == CardKind.Pouvoir)
                s = s.Replace("{p}", (c.Def.PassiveValue + (c.Up && !c.Def.UpCost ? Math.Max(1, c.Def.PassiveValue / 2) : 0)).ToString());
            if (c.Up && c.Def.UpKeep) s = s.Replace(" Mue.", "").Replace("Mue. ", "").Replace("Mue.", "").Trim();
            // La mention ne s'écrit plus qu'en un mot, expliqué dans sa bulle (FlowGlossary) : le texte des cartes se met à la taille de sa
            // case, et une mention entière la remplissait jusqu'à l'œil du bas (vu sur le PC le 13 décembre avec « Marquée » sur Aile Repliée).
            // Bûcher des Vanités, en combat : son coût de départ et le compte de la table (Loïc, 23 décembre : « semble bugué »). La pastille montre
            // déjà le coût du moment : « 1 de moins » à côté de ce chiffre laissait croire à une remise de plus.
            if (k != null && h != null && c.Def.CostRule == CostRule.PerExhaustAnyone)
                s = s.Replace("Coûte 1 de moins par carte Muée par la table ce combat.",
                    "Coûte " + ArcanaCombat.PrintedCost(c) + ", moins 1 par carte Muée par la table ce combat (" + k.ExhaustedByAnyone + " pour l'instant).");
            // Carapace Tranchante, en combat : le nombre d'Entailles qu'elle va poser tout de suite, l'Armure de la carte comprise (22 décembre,
            // bêta-testeur : « il est censé mettre une Entaille chaque 5 Armure mais il ne met pas » ; on la lisait comme un effet qui dure).
            if (k != null && h != null)
                for (int i = 0; i < c.Def.Effects.Count; i++)
                {
                    Fx fx = c.Def.Effects[i];
                    if (fx.Op != Op.Mark || fx.Scale != Scale.Armor) continue;
                    int own = c.Def.Effects.Take(i).Where(e => e.Op == Op.Armor && e.Sel == Sel.Self).Sum(e => k.Value(c, e)), div = Math.Max(1, fx.Div);
                    int marks = k.Value(c, fx) + ((live ? h.Armor : 0) + own) * Math.Max(1, fx.Per) / div;
                    s = s.Replace("1 Entaille sur la cible par " + div + " Armure que tu as", marks + (marks > 1 ? " Entailles" : " Entaille") + " sur la cible (1 par " + div + " Armure que tu as)");
                }
            // En combat, la carte dit d'avance qui elle va soigner : « Ce sera Le Rat (+9). »
            if (k != null && h != null)
                foreach (Fx fx in c.Def.Effects.Where(e => e.Op == Op.HealWoundedAny))
                {
                    Fighter w = k.MostHealable(true);
                    s += w == null ? " Personne n'est à soigner." : " Ce sera " + w.Name + " (+" + Math.Min(k.Value(c, fx), w is HeroUnit wh ? k.HealRoom(wh) : w.MaxHp - w.Hp) + ").";
                }
            s = Bites(k, h, c, s, live, on);
            if (c.Mention != null) s += " [" + c.Mention.Name + "]";
            return s;
        }

        /// « Dégâts égaux à ton Armure » : en combat, le compte est fait (« Dégâts égaux à ton Armure (15) »).
        private static string Equal(string s, int v) => v < 0 ? s
            : System.Text.RegularExpressions.Regex.Replace(s, "égaux (?:à ton Armure|à ta Forge|au Gage de la cible)", "$0 (" + v + ")");

        /// Le Chien : dès que ses morsures ne font plus leurs dégâts normaux (Croc, Force, Proie…), la carte dit combien elles font.
        private static string Bites(ArcanaCombat k, HeroUnit h, CardInst c, string s, bool live, FoeUnit on)
        {
            Fx bite = k == null || h == null ? null : c.Def.Effects.FirstOrDefault(e => e.Op == Op.DogBite);
            if (bite == null) return s;
            int now = k.ShownBite(h, bite, on);
            if (now == k.B.DogBite) return s;
            int v = live ? now : k.B.DogBite;
            string line = " Chaque morsure fait " + v + (v > 1 ? " dégâts." : " dégât.");
            return s.EndsWith(" Mue.") ? s.Substring(0, s.Length - 5) + line + " Mue." : s + line;
        }

        /// Une Marque écrite au singulier prend son pluriel quand la carte améliorée en pose plusieurs (« 2 Entailles. », « 2 Aveux à TOUS les anges. »).
        private static string Agree(string s, int i, int v)
            => v < 2 ? s : s.Replace("{" + i + "} Entaille.", "{" + i + "} Entailles.").Replace("{" + i + "} Aveu ", "{" + i + "} Aveux ");

        /// Le texte entier de la carte tel qu'elle agit quand le Hibou est en Ombre (demande de Loïc du 14 décembre : « que le texte sur
        /// les cartes change quand il passe en ombre, pas juste un texte écrit dessous ») : chaque Armure ou soin qui devient des dégâts est
        /// réécrit à sa place (« Un héros gagne 5 Armure. » devient « 15 dégâts à l'ange désigné. »), le reste ne bouge pas. Suit les changements de
        /// forme de la carte elle-même, comme ShadowNote. Null si rien ne change, ou si une phrase n'a pas pu être réécrite (l'écran garde
        /// alors la ligne de ShadowNote sous le texte normal).
        public static string ShadowDescribe(ArcanaCombat k, HeroUnit h, CardInst c, bool live = true, FoeUnit on = null)
        {
            if (k == null || h == null || c == null || c.Def == null) return null;
            string s = c.Def.Text ?? "";
            var turned = new HashSet<int>();
            bool struck = false;
            // Les chiffres normaux (live faux) d'un Hibou déjà en Ombre sont ceux de la Lumière : ArcanaCombat.ShownValue.
            int Grow(int per, Func<int, int> dark) => !live && h.Shadow ? per : dark(per);
            for (int i = 0; i < c.Def.Effects.Count; i++)
            {
                Fx fx = c.Def.Effects[i];
                bool hit = fx.Op == Op.Damage || fx.Op == Op.Drain;
                if ((!hit && fx.Op != Op.Armor && fx.Op != Op.Heal) || !ArcanaCombat.ShadowAt(h, c, i)) continue;
                if (hit)
                {
                    // Une Attaque : « 7 dégâts. » devient « 14 dégâts à l'ange désigné. » ; à TOUS les anges, seul le chiffre change
                    struck = true;
                    if (fx.Per > 1 || (fx.Per == 1 && fx.Div <= 1)) s = PerEach(s, fx.Per, Grow(fx.Per, k.ShadowAttack));
                    if (k.AimOf(h, c) != Aim.None || c.Def.Aim != Aim.Enemy) continue;
                    string own = "{" + i + "} dégâts";
                    if (s.Contains(own)) s = s.Replace(own, own + " à l'ange désigné").Replace("sur la cible", "sur lui").Replace(". La cible", ". Il"); else s = s.Replace("sur la cible", "sur l'ange désigné");
                    continue;
                }
                bool all = ArcanaCombat.ShadowHitsAll(h, fx);
                string ph = System.Text.RegularExpressions.Regex.Escape("{" + i + "}");
                string dmg = "{" + i + "} dégâts à " + (all ? "TOUS les anges" : "l'ange désigné");
                // « Un héros gagne {0} Armure », « TOUS les héros gagnent {0} Armure », « Un héros récupère {0} PV » : le sujet part avec
                string before = s;
                s = System.Text.RegularExpressions.Regex.Replace(s,
                    @"(?:Un|un|TOUS les|Tous les|tous les|TOUS tes|Tous tes|tous tes|Chaque|chaque) (?:héros|allié|alliés) (?:gagne|gagnent|récupère|récupèrent) " + ph + @" (?:Armure|PV)", dmg);
                // « {1} Armure », « Gagne {0} Armure », « récupère {0} PV » : sans sujet, c'est pour le Hibou lui-même
                // « L'allié choisi en récupère {1} »
                if (s == before)
                    s = System.Text.RegularExpressions.Regex.Replace(s, @"(?:L'allié choisi|Le héros choisi|l'allié choisi|le héros choisi) (?:en )?(?:récupère|gagne) " + ph + @"(?: (?:Armure|PV))?", dmg);
                if (s == before)
                    s = System.Text.RegularExpressions.Regex.Replace(s, @"(?:(?:Gagne|gagne|Récupère|récupère) )?" + ph + @" (?:Armure|PV)", dmg);
                // « Encore {1} si… » juste après une Armure déjà réécrite : le chiffre suit, la phrase garde son sens
                if (s == before && !(turned.Count > 0 && s.Contains("{" + i + "}"))) return null;
                if (fx.Per > 0 && fx.Div <= 1) s = PerEach(s, fx.Per, Grow(fx.Per, n => k.ShadowAmount(n, all)));
                turned.Add(i);
            }
            if (turned.Count == 0 && !struck) return null;
            // Le héros choisi n'est plus nommé par la phrase réécrite : la suite le nomme, sinon « il » désignerait l'ange
            if (c.Def.Aim == Aim.Other && k.AimOf(h, c) == Aim.Other)
                s = s.Replace(". Ce tour, il encaisse", ". Ce tour, l'allié choisi encaisse").Replace("l'ange désigné et devient", "l'ange désigné. L'allié choisi devient")
                    .Replace("à la place de cet allié", "à la place de l'allié choisi");
            for (int i = 0; i < c.Def.Effects.Count; i++)
            {
                int v = k.ShownValue(h, c, i, live, on, turned.Contains(i));
                s = Agree(s, i, v).Replace("{" + i + "}", v.ToString());
            }
            if (c.Def.Kind == CardKind.Pouvoir)
                s = s.Replace("{p}", (c.Def.PassiveValue + (c.Up && !c.Def.UpCost ? Math.Max(1, c.Def.PassiveValue / 2) : 0)).ToString());
            if (c.Up && c.Def.UpKeep) s = s.Replace(" Mue.", "").Replace("Mue. ", "").Replace("Mue.", "").Trim();
            s = Bites(k, h, c, s, live, on);
            if (c.Mention != null) s += " [" + c.Mention.Name + "]";
            return s;
        }

        /// Ce que l'effet gagne par tour, par Aveu… suit l'Ombre aussi : « +3 par tour passé dans ta main » devient « +9 par tour… ».
        private static string PerEach(string s, int per, int now) =>
            System.Text.RegularExpressions.Regex.Replace(s, @"(?<!\d)" + per + @"(?= (?:dégâts )?par )", now.ToString());

        /// Ce que la carte fait à la place de son Armure ou de ses soins parce que le Hibou est en Ombre au moment de l'effet
        /// (« En Ombre : 15 dégâts à l'ange désigné »). Suit les changements de forme de la carte elle-même. Null si rien ne change.
        public static string ShadowNote(ArcanaCombat k, HeroUnit h, CardInst c)
        {
            if (k == null || h == null) return null;
            bool shadow = h.Shadow;
            var parts = new List<string>();
            for (int i = 0; i < c.Def.Effects.Count; i++)
            {
                Fx fx = c.Def.Effects[i];
                if (fx.Op == Op.Form) { shadow = fx.Amount == 2 ? !shadow : fx.Amount == 1; continue; }
                if (!shadow || (fx.Op != Op.Armor && fx.Op != Op.Heal)) continue;
                bool all = ArcanaCombat.ShadowHitsAll(h, fx);
                parts.Add(k.ShownValue(h, c, i, true, null, true) + " dégâts " + (all ? "à tous les anges" : "à l'ange désigné"));
            }
            return parts.Count == 0 ? null : "En Ombre : " + string.Join(", puis ", parts) + ".";
        }

        /// Ce que l'amélioration apporte, en une phrase, pour l'écran d'amélioration : « 4 au lieu de 3. », « Coûte 1 énergie au lieu de 2. »,
        /// « Elle ne se Mue plus. ». Retour de Loïc du 11 décembre (« certaines cartes n'ont pas d'amélioration ») : le gain doit sauter aux yeux,
        /// même quand il tient en un mot qui disparaît ou en un chiffre dans le coin de la carte. Vide pour une carte déjà améliorée.
        public static string UpgradeGain(ArcanaCombat k, CardInst c)
        {
            if (k == null || c == null || c.Up || c.Def.Kind == CardKind.Malediction) return "";
            ArcanaCard d = c.Def;
            var up = new CardInst { Def = d, Up = true, Mention = c.Mention, Perm = c.Perm };
            var parts = new List<string>();
            int cost = ArcanaCombat.PrintedCost(c), upCost = ArcanaCombat.PrintedCost(up);
            if (!d.CostX && upCost < cost) parts.Add("coûte " + upCost + " énergie au lieu de " + cost);
            foreach (Fx fx in d.Effects)
            {
                int a = k.Value(c, fx), b = k.Value(up, fx);
                string s = b + " au lieu de " + a;
                if (a != b && !parts.Contains(s)) parts.Add(s);
            }
            if (d.Kind == CardKind.Pouvoir && d.Passive != PassiveKind.None && !d.UpCost)
                parts.Add(d.PassiveValue + Math.Max(1, d.PassiveValue / 2) + " au lieu de " + d.PassiveValue);
            if (d.CostX) parts.Add("X compte 1 de plus");
            if (d.Exhaust && d.UpKeep) parts.Add("elle ne se Mue plus");
            if (parts.Count == 0) return "";
            string all = string.Join(", ", parts);
            return char.ToUpper(all[0]) + all.Substring(1) + ".";
        }

        public static string Describe(ArcanaCatalog cat, ArcanaCard d, bool up = false)
        {
            var k = new ArcanaCombat(cat, new Rng(1));
            return Describe(k, null, new CardInst { Def = d, Up = up });
        }
    }
}
