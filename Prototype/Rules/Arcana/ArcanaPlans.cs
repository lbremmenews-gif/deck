using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Les mécaniques de la refonte des cartes : la Forge (Crapaud), le Double (Rat), les Cierges (Hibou),
    /// le Sang et l'Éphémère (Serpent), et les cartes d'équipe (passer une carte, ordre de jeu, Dîme).
    public sealed partial class ArcanaCombat
    {
        /// Jauge publique de Dîme au début du combat (lue par certaines cartes).
        public int Dime;
        /// Tour pendant lequel les Voix du possédé sont étouffées (Silence dans les Rangs).
        public int VoiceShieldRound = -1;
        /// Les cartes jouées ce tour, dans l'ordre, avec leur joueur (Singerie rejoue la dernière d'un allié).
        public readonly List<KeyValuePair<int, CardInst>> PlayedThisRound = new List<KeyValuePair<int, CardInst>>();
        private bool _turnDraw;
        private bool _zeroPlay;

        /// Vrai si aucun AUTRE joueur n'a encore joué de carte ce tour.
        public bool PlaysFirst(HeroUnit h) => !Heroes.Any(o => o != h && o.CardsPlayed > 0);

        public int CandleSlots(HeroUnit h) => B.CandleSlots + h.Power(PassiveKind.CandleSlot);

        /// La carte que copie « Singerie » : la plus chère jouée ce tour par un autre joueur (à coût égal, la plus rare, puis la dernière).
        /// Null si personne n'a joué. Avant le 8 décembre au soir c'était la dernière carte jouée, souvent une petite : le Double ne valait rien.
        public CardInst LastAllyCard(HeroUnit h)
        {
            CardInst best = null;
            foreach (KeyValuePair<int, CardInst> p in PlayedThisRound)
            {
                if (p.Key == h.Id || !CanCopy(p.Value) || p.Value.Def.CostX) continue;
                if (best == null || Worth(p.Value) >= Worth(best)) best = p.Value;
            }
            return best;
        }
        private static int Worth(CardInst c) => c.Def.Cost * 10 + RarityRank(c.Def.Rarity);

        /// Qui encaisse le coup destiné à ce héros : celui qui s'est mis devant lui (Provocation),
        /// celui qui s'est mis devant tout le monde (La Porte), sinon lui-même.
        public HeroUnit Guardian(HeroUnit h)
        {
            if (h == null) return null;
            HeroUnit g = h.GuardedBy >= 0 ? Hero(h.GuardedBy) : null;
            if (g != null && g.Alive && g != h) return g;
            g = AliveHeroes.FirstOrDefault(x => x.Taunt);
            return g ?? h;
        }

        // ---------- Les deux formes du Hibou ----------

        // Demande de Loïc du 24 décembre : « je trouve qu'il est trop faible quand il passe en forme d'ombre. Il faut qu'il fasse beaucoup plus de
        // dommages, pas uniquement que ce soit les mêmes chiffres qui passent de armure à dommage. […] la contrepartie, c'est que ses coups sont
        // aléatoires, mais que c'est marqué sur les monstres. » En Ombre : ses Attaques font le double, l'Armure et les soins de ses cartes
        // deviennent le triple en dégâts (le double si toute la table était servie), et tout ce qui frappe UN ange tombe sur l'ange désigné,
        // tiré au hasard d'avance et montré sur lui. Après chaque carte qui l'a frappé, l'Ombre en désigne un autre.

        /// La forme du Hibou au moment où cet effet agira : la carte peut en changer elle-même avant (Mèche Noire, Clair-Obscur, Aube).
        public static bool ShadowAt(HeroUnit h, CardInst c, int index)
        {
            bool shadow = h.Shadow;
            for (int i = 0; i < index; i++) { Fx fx = c.Def.Effects[i]; if (fx.Op == Op.Form) shadow = fx.Amount == 2 ? !shadow : fx.Amount == 1; }
            return shadow;
        }

        /// Cet effet frappe-t-il l'ange désigné ? Une Armure ou un soin changé en dégâts, ou les dégâts d'une carte qui vise un ange.
        private static bool HitsDesignated(HeroUnit h, CardInst c, int index)
        {
            Fx fx = c.Def.Effects[index];
            if (!ShadowAt(h, c, index)) return false;
            if (fx.Op == Op.Armor || fx.Op == Op.Heal) return !ShadowHitsAll(h, fx);
            return IsHit(fx) && fx.Sel == Sel.Target && c.Def.Aim == Aim.Enemy && !HitsAllFoes(h, c);
        }

        private static bool IsHit(Fx fx) => fx.Op == Op.Damage || fx.Op == Op.Drain;

        /// La carte, jouée maintenant, frappera l'ange désigné par l'Ombre.
        public static bool FallsOnDesignated(HeroUnit h, CardInst c)
        {
            for (int i = 0; i < c.Def.Effects.Count; i++) if (HitsDesignated(h, c, i)) return true;
            return false;
        }

        /// L'ange que l'Ombre de ce héros a désigné ; null s'il n'y en a pas encore. Ne tire rien au sort : la vue s'en sert.
        public FoeUnit Designated(HeroUnit h)
        {
            FoeUnit f = h.ShadowFoe >= 0 ? Foe(h.ShadowFoe) : null;
            return f != null && f.Alive ? f : null;
        }

        /// L'Ombre désigne un ange au hasard (le même peut ressortir).
        private void Designate(HeroUnit h)
        {
            List<FoeUnit> alive = AliveFoes.ToList();
            h.ShadowFoe = alive.Count == 0 ? -1 : alive[alive.Count == 1 ? 0 : Rng.Next(alive.Count)].Id;
        }

        private FoeUnit DesignatedNow(HeroUnit h)
        {
            if (Designated(h) == null) Designate(h);
            return Designated(h);
        }

        /// Début de tour : le Hibou a toujours un ange désigné, même en Lumière. Une carte qui passe en Ombre et frappe aussitôt
        /// (Mèche Noire) peut ainsi montrer d'avance qui elle va toucher.
        private void KeepDesignated()
        {
            foreach (HeroUnit h in Heroes)
                if (h.Alive && (h.Shadow || h.Class?.Id == ArcanaContent.Hibou) && Designated(h) == null) Designate(h);
        }

        /// Ce que la carte demande de viser EN CE MOMENT. En Ombre, ses coups vont à l'ange désigné : il n'y a plus rien à viser, sauf si la
        /// carte a encore besoin d'un allié pour autre chose (Prendre sur soi). Suit les changements de forme de la carte elle-même : Aube,
        /// qui ramène en Lumière avant de protéger, vise toujours un héros.
        public Aim AimOf(HeroUnit h, CardInst c)
        {
            Aim aim = c.Def.Aim;
            if (h == null) return aim;
            bool falls = false, turned = false, ally = false;
            for (int i = 0; i < c.Def.Effects.Count; i++)
            {
                Fx fx = c.Def.Effects[i];
                if (HitsDesignated(h, c, i) && IsHit(fx)) { falls = true; continue; }
                if ((fx.Op == Op.Armor || fx.Op == Op.Heal) && ShadowAt(h, c, i)) { turned = true; continue; }
                // Une pioche destinée à l'allié revient au Hibou, une morsure va à l'ange : elles n'ont pas besoin d'un héros
                ally |= fx.Sel == Sel.Target && fx.Op != Op.Draw && fx.Op != Op.DogBite && fx.Op != Op.Form;
            }
            if (aim == Aim.Enemy) return falls ? Aim.None : aim;
            return !turned || (aim != Aim.None && ally) ? aim : Aim.None;
        }

        public static bool ShadowHitsAll(HeroUnit h, Fx fx) => fx.Sel == Sel.AllHeroes || fx.Sel == Sel.OtherHeroes || h.Has(PassiveKind.ShadowAoe);

        /// Qui reçoit l'Armure ou le soin changé en dégâts : l'ange désigné, ou tous les anges si la carte servait toute la table.
        public IEnumerable<FoeUnit> ShadowTargets(HeroUnit h, Fx fx)
        {
            if (ShadowHitsAll(h, fx)) return AliveFoes.ToList();
            FoeUnit f = Designated(h);
            return f == null ? new FoeUnit[0] : new[] { f };
        }

        /// Les dégâts d'une Armure ou d'un soin en Ombre. all : la carte frappe tous les anges.
        public int ShadowAmount(int n, bool all = false) => n * (all ? B.ShadowAllPercent : B.ShadowPercent) / 100;

        /// Les dégâts d'une Attaque en Ombre.
        public int ShadowAttack(int n) => n * B.ShadowAttackPercent / 100;

        private void ShadowStrike(HeroUnit h, Fx fx, int n)
        {
            DesignatedNow(h);
            foreach (FoeUnit f in ShadowTargets(h, fx)) if (!Over) HitFoe(h, f, ShadowAmount(n, ShadowHitsAll(h, fx)), true, "ombre");
        }

        private void SetForm(HeroUnit h, int mode)
        {
            bool shadow = mode == 2 ? !h.Shadow : mode == 1;
            if (shadow == h.Shadow) return;
            h.Shadow = shadow;
            if (shadow)
            {
                h.ShadowPlays = 0;
                DesignatedNow(h);
                Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: 1, vfx: "forme_ombre",
                    text: h.Name + " passe en Ombre : il frappe bien plus fort, mais c'est l'Ombre qui désigne l'ange.");
            }
            else
            {
                int dawn = h.ShadowPlays * B.DawnArmorPerCard;
                h.ShadowPlays = 0;
                Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: dawn, vfx: "forme_lumiere",
                    text: h.Name + " revient en Lumière" + (dawn > 0 ? " : " + dawn + " Armure pour chaque héros." : "."));
                if (dawn > 0) foreach (HeroUnit t in AliveHeroes.ToList()) GainArmor(t, dawn, false);
            }
            int fe = h.Power(PassiveKind.FormEnergy);
            if (fe > 0 && !h.FormSwitched)
            {
                h.Energy += fe;
                Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: fe, vfx: "energie", text: h.Name + " gagne " + fe + " énergie (Pénombre).");
            }
            h.FormSwitched = true;
        }

        // ---------- La Longue Nuit (refonte du 10 décembre) ----------

        /// À la fin du tour d'un héros, après la défausse : ses cartes Veille restées en main frappent (Veillée aux Chandelles)
        /// ou agissent sans être jouées (Le Buisson Ardent : la carte reste en main et continue de grandir).
        private void KeptEndTurn(HeroUnit h)
        {
            List<CardInst> kept = h.Hand.Where(q => q.Retains && q.Def.Kind != CardKind.Malediction && !q.Def.Unplayable).ToList();
            if (kept.Count == 0) return;
            int per = h.Power(PassiveKind.EndTurnDamagePerKept);
            if (per > 0)
                foreach (FoeUnit f in AliveFoes.ToList()) if (!Over) HitFoe(h, f, per * kept.Count, false, "veillee_aux_chandelles");
            if (h.Has(PassiveKind.KeptAct))
                foreach (CardInst q in kept)
                {
                    if (Over || !h.Alive) break;
                    if (q.Def.Kind == CardKind.Pouvoir || q.Def.Effects.Any(e => e.Op == Op.Revive || e.Op == Op.FreeKept || e.Op == Op.AgeKept)) continue;
                    Aim aim = AimOf(h, q);
                    bool falls = FallsOnDesignated(h, q);
                    FoeUnit tf = aim == Aim.Enemy ? WeakestFoe() : falls && aim == Aim.None ? DesignatedNow(h) : null;
                    HeroUnit th = aim == Aim.Ally ? MostWounded()
                        : aim == Aim.Other ? AliveHeroes.Where(o => o != h).OrderBy(o => o.Hp * 100 / o.MaxHp).FirstOrDefault() : null;
                    if (aim == Aim.Other && th == null) continue;
                    if (aim == Aim.Enemy && tf == null) continue;
                    Emit(AEvent.Buffed, actor: h.Id, target: h.Id, card: q.Def.Id, vfx: "buisson_ardent", text: "Le Buisson Ardent : " + q.Label + " agit depuis la main de " + h.Name + ".");
                    int counted = 0;
                    foreach (Fx fx in q.Def.Effects) { if (Over) break; Apply(h, q, fx, tf, th, null, 0, ref counted); }
                    if (falls && !Over) Designate(h);
                }
        }

        // ---------- La Forge ----------

        private void DoForge(HeroUnit h, int n)
        {
            if (!h.Alive || n <= 0) return;
            // La Forge maximale (Balance.ForgeMax) : ce qui dépasse est perdu ; à la Forge maximale, forger ne fait plus rien à L'Épée
            if (B.ForgeMax > 0) n = Math.Min(n, Math.Max(0, B.ForgeMax - h.Forge));
            h.Forge += n;
            bool has = h.Hand.Concat(h.Draw).Concat(h.Discard).Any(c => c.Def.Id == "epee");
            bool max = B.ForgeMax > 0 && h.Forge >= B.ForgeMax;
            if (n > 0) Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: n, vfx: "forge", text: h.Name + " forge : L'Épée gagne " + n + " dégâts (" + (B.SwordDamage + h.Forge) + ")" + (max ? " : Forge maximale." : "."));
            if (!has) AddCard(h, "epee", 1, h.Hand);
            // La Forge maximale : « La Cuirasse » arrive dans sa main, une fois par combat (demande de Loïc du 13 décembre)
            if (B.CuirasseForge > 0 && h.Forge >= B.CuirasseForge && !h.CuirasseGiven)
            {
                h.CuirasseGiven = true;
                AddCard(h, "cuirasse", 1, h.Hand);
                Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: h.Forge, card: "cuirasse", vfx: "cuirasse",
                    text: h.Name + " atteint la Forge maximale : « La Cuirasse » arrive dans sa main.");
            }
        }

        private void RecallSword(HeroUnit h)
        {
            CardInst s = h.Draw.Concat(h.Discard).FirstOrDefault(c => c.Def.Id == "epee");
            if (s == null) { if (!h.Hand.Any(c => c.Def.Id == "epee")) AddCard(h, "epee", 1, h.Hand); return; }
            if (h.Hand.Count >= B.MaxHand) return;
            h.Draw.Remove(s); h.Discard.Remove(s); h.Hand.Add(s);
            Emit(AEvent.CardAdded, target: h.Id, amount: 1, card: "epee", vfx: "rappel", text: "L'Épée revient dans la main de " + h.Name + ".");
        }

        // ---------- Le Double ----------

        private void Created(HeroUnit h, int n)
        {
            h.CreatedThisTurn += n;
            int arm = h.Power(PassiveKind.CreateArmor);
            if (arm > 0) GainArmor(h, arm * n, false);
        }

        private void CopyToHand(HeroUnit h, CardInst src, HeroUnit from)
        {
            var copy = new CardInst { Def = src.Def, Up = src.Up, Mention = src.Mention, Token = true, Free = true, Ephemeral = true };
            if (h.Hand.Count >= B.MaxHand) return;
            h.Hand.Add(copy);
            Emit(AEvent.CardAdded, actor: from?.Id ?? h.Id, target: h.Id, amount: 1, card: src.Def.Id, vfx: "copie",
                text: h.Name + " reçoit une copie de " + src.Label + " : elle coûte 0 et disparaît à la fin du tour.");
            Created(h, 1);
        }

        /// Ce qu'on a le droit de copier : ni une Malédiction, ni une copie, ni une carte qui copie
        /// (sinon deux Faux Jumeaux se recopient sans fin, chaque copie gratuite en créant une autre).
        public static bool CanCopy(CardInst c) =>
            c != null && c.Def.Kind != CardKind.Malediction && !c.Ephemeral
            && !c.Def.Effects.Any(f => f.Op == Op.CopyPick || f.Op == Op.CopyHand || f.Op == Op.CopyAllyLast);

        /// La meilleure carte de la main à copier quand le joueur n'a rien choisi.
        public CardInst AutoPickBest(HeroUnit h) =>
            h.Hand.Where(c => CanCopy(c) && !c.Def.CostX)
                .OrderByDescending(c => c.Def.Cost * 10 + (int)RarityRank(c.Def.Rarity)).FirstOrDefault();

        public static int RarityRank(Rarity r)
        {
            switch (r)
            {
                case Rarity.Commune: return 1;
                case Rarity.PeuCommune: return 2;
                case Rarity.Rare: return 3;
                case Rarity.Legendaire: return 4;
                case Rarity.Mythique: return 5;
                case Rarity.Interdit: return 5;
                case Rarity.Atout: return 4;
                default: return 0;
            }
        }

        // ---------- Les Cierges ----------

        private void Light(HeroUnit h, int kind)
        {
            if (h.Candles.Count >= CandleSlots(h)) Blow(h, null, true);
            h.Candles.Add(new Candle { Kind = kind, Charge = kind == 2 ? B.BlackCandleStart : 0 });
            Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: kind, vfx: "cierge_" + CandleName(kind), text: h.Name + " allume un cierge " + CandleName(kind) + ".");
        }

        public static string CandleName(int kind) => kind == 0 ? "rouge" : kind == 1 ? "blanc" : "noir";

        public FoeUnit WeakestFoe() => AliveFoes.OrderBy(f => f.Hp).FirstOrDefault();

        /// Tous les cierges d'un héros agissent (à la fin de son tour, ou par une carte).
        private void CandlesAct(HeroUnit h, int times)
        {
            for (int t = 0; t < times && !Over; t++)
                foreach (Candle q in h.Candles.ToList())
                {
                    if (Over) break;
                    switch (q.Kind)
                    {
                        case 0: { FoeUnit f = WeakestFoe(); if (f != null) HitFoe(h, f, B.RedCandle + h.Flame, false, "cierge_rouge"); break; }
                        case 1: GainArmor(MostWounded(), B.WhiteCandle + h.Flame, false, "cierge_blanc"); break;
                        default: q.Charge += B.BlackCandleGrow + h.Flame; break;
                    }
                }
        }

        /// Souffle le plus vieux cierge : un gros effet d'un coup, puis il s'éteint.
        private void Blow(HeroUnit h, FoeUnit tf, bool forced = false)
        {
            if (h.Candles.Count == 0) return;
            Candle q = h.Candles[0];
            if (forced || !h.Has(PassiveKind.EternalCandles)) h.Candles.RemoveAt(0);
            else { h.Candles.RemoveAt(0); h.Candles.Add(q); }
            Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: q.Kind, vfx: "souffle_" + CandleName(q.Kind), text: h.Name + " souffle un cierge " + CandleName(q.Kind) + ".");
            switch (q.Kind)
            {
                case 0: { FoeUnit f = tf != null && tf.Alive ? tf : WeakestFoe(); if (f != null) HitFoe(h, f, (B.RedCandle + h.Flame) * B.BlowFactor, false, "souffle_rouge"); break; }
                case 1: Heal(MostHealable(false) as HeroUnit ?? MostWounded(), B.WhiteCandleHeal + h.Flame); break;
                default:
                    foreach (FoeUnit f in AliveFoes.ToList()) HitFoe(h, f, q.Charge, false, "souffle_noir");
                    q.Charge = B.BlackCandleStart;
                    break;
            }
        }

        // ---------- Effets ----------

        private void ApplyNew(HeroUnit h, CardInst c, Fx fx, FoeUnit tf, HeroUnit th, CardInst picked, int n, ref int counted)
        {
            switch (fx.Op)
            {
                case Op.Form: SetForm(h, fx.Amount); break;
                case Op.Summon: Summon(h, fx.CardId); break;
                case Op.Gobble:
                    foreach (FoeUnit gf in fx.Sel == Sel.AllEnemies ? AliveFoes.ToList() : tf != null && tf.Alive ? new List<FoeUnit> { tf } : new List<FoeUnit>())
                        Gobble(h, gf);
                    break;
                case Op.Swallow: Swallow(h); break;
                case Op.Knife:
                    if (tf != null && tf.Alive)
                    {
                        foreach (FoeUnit o in Foes) if (o.KnifeCard == c) { o.KnifeBy = -1; o.KnifeCard = null; }
                        tf.KnifeBy = h.Id; tf.Knife = n; tf.KnifeCard = c;
                        Emit(AEvent.Buffed, actor: h.Id, target: tf.Id, card: c.Def.Id, amount: n, vfx: "couteau_plante", text: h.Name + " plante son couteau dans " + tf.Name + " : " + n + " dégâts à chaque carte qu'il joue.");
                    }
                    break;
                case Op.Bite:
                    if (h.Familiar == null) { if (fx.CardId != null) Summon(h, fx.CardId); }
                    else if (fx.X) { if (n > 0) FamiliarBite(h, tf, n); }
                    else FamiliarBite(h, tf, Math.Max(1, n));
                    break;
                case Op.Feed:
                    if (h.Familiar == null) { if (fx.CardId != null) Summon(h, fx.CardId); }
                    else Feed(h, n, fx.Per);
                    break;
                case Op.Devour: Devour(h); break;
                case Op.Forge: DoForge(h, n); break;
                case Op.Recall: RecallSword(h); break;
                case Op.EchoNext:
                    h.EchoNext += Math.Max(1, fx.Amount);
                    Emit(AEvent.Buffed, actor: h.Id, target: h.Id, vfx: "bis", text: "La prochaine carte de " + h.Name + " sera jouée deux fois.");
                    break;
                case Op.CopyPick:
                    {
                        CardInst p = picked != null && h.Hand.Contains(picked) && CanCopy(picked) ? picked : AutoPickBest(h);
                        if (p != null) CopyToHand(h, p, null);
                        break;
                    }
                case Op.CopyHand:
                    foreach (CardInst p in h.Hand.Where(CanCopy).ToList()) CopyToHand(h, p, null);
                    break;
                case Op.CopyAllyLast:
                    {
                        CardInst last = LastAllyCard(h);
                        if (last != null && CanCopy(last)) CopyToHand(h, last, Hero(PlayedThisRound.Last(p => p.Value == last).Key));
                        break;
                    }
                case Op.GiveCard:
                    {
                        if (th == null || th == h || !th.Alive) break;
                        CardInst p = picked != null && h.Hand.Contains(picked) ? picked : AutoPickGive(h);
                        if (p == null) break;
                        h.Hand.Remove(p);
                        if (th.Hand.Count < B.MaxHand) th.Hand.Add(p); else th.Discard.Add(p);
                        Emit(AEvent.CardAdded, actor: h.Id, target: th.Id, amount: 1, vfx: "passe", text: h.Name + " glisse une carte à " + th.Name + ".");
                        Emit(AEvent.CardAdded, actor: h.Id, target: th.Id, card: p.Def.Id, text: h.Name + " t'a glissé " + p.Label + ".", vis: Visibility.Private, forPlayer: th.Id);
                        break;
                    }
                case Op.Light:
                    for (int i = 0; i < Math.Max(1, fx.Amount); i++) Light(h, fx.Candle);
                    break;
                case Op.Blow:
                    for (int i = 0; i < Math.Max(1, fx.Amount) && !Over; i++) Blow(h, tf);
                    break;
                case Op.CandlesAct: CandlesAct(h, Math.Max(1, fx.Amount)); break;
                case Op.FreeKept:
                    {
                        int freed = 0;
                        foreach (CardInst p in h.Hand.Where(q => q != c && q.Retains && q.Def.Kind != CardKind.Malediction)) { p.FreeTurn = true; freed++; }
                        Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: freed, vfx: "grand_soir", text: "Le Grand Soir : les cartes Veille de " + h.Name + " ne coûtent rien ce tour.");
                        break;
                    }
                case Op.AgeKept:
                    {
                        int aged = 0;
                        foreach (CardInst p in h.Hand.Where(q => q != c && q.Retains && q.Def.Kind != CardKind.Malediction)) { p.Kept += Math.Max(1, n); aged++; }
                        Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: n, vfx: "veille", text: "Les cartes Veille de " + h.Name + " gagnent " + n + " tour" + (n > 1 ? "s" : "") + " (" + aged + " carte" + (aged > 1 ? "s" : "") + ").");
                        break;
                    }
                case Op.Flame:
                    h.Flame += n;
                    Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: n, vfx: "flamme", text: "Les cierges de " + h.Name + " brûlent plus fort (+" + n + " Flamme).");
                    break;
                case Op.ExhaustCurses:
                    foreach (CardInst p in h.Hand.Where(q => q.Def.Kind == CardKind.Malediction).ToList()) { h.Hand.Remove(p); ExhaustCard(h, p); counted++; }
                    break;
                case Op.TakeCurses:
                    if (th == null) break;
                    foreach (CardInst p in th.Hand.Where(q => q.Def.Kind == CardKind.Malediction).ToList())
                    {
                        th.Hand.Remove(p); th.Exhausted.Add(p); ExhaustedByAnyone++; counted++;
                        Emit(AEvent.Exhausted, actor: h.Id, target: th.Id, card: p.Def.Id, vfx: "mue", text: h.Name + " prend sur lui : " + p.Def.Name + " quitte la main de " + th.Name + ".");
                    }
                    break;
                case Op.VoiceShield:
                    VoiceShieldRound = Round;
                    Emit(AEvent.Buffed, actor: h.Id, vfx: "silence_rangs", text: "Silence dans les rangs : jusqu'au prochain tour, aucune Voix ne porte.");
                    break;
                default:
                    if (!ApplyUnlock(h, c, fx, tf, th, n, ref counted)) ApplyAtout(h, c, fx, tf, th, n, ref counted);
                    break;
            }
        }

        /// La carte que l'on glisse à un allié quand le joueur n'a rien choisi : la plus chère qu'on ne peut pas payer, sinon la plus chère.
        public CardInst AutoPickGive(HeroUnit h)
        {
            List<CardInst> pool = h.Hand.Where(c => c.Def.Kind != CardKind.Malediction && !c.Ephemeral && c.Def.Id != "epee").ToList();
            if (h.Possessed)
            {
                CardInst curse = h.Hand.FirstOrDefault(c => c.Def.Kind == CardKind.Malediction);
                if (curse != null) return curse;
            }
            return pool.OrderByDescending(c => CostOf(h, c) > h.Energy ? 1 : 0).ThenByDescending(c => c.Def.Cost).FirstOrDefault();
        }
    }
}
