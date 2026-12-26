using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Une carte que Melchisédech a posée pour ce tour (son intention).
    public sealed class BossPlay
    {
        public BossCard Card;
        public int Target = -1;
        public bool Hidden;
    }

    /// Avec quoi Melchisédech entre au combat final. Calculé par ArcanaRun.FinalLoadout().
    public sealed class BossLoadout
    {
        /// Le siège (index dans la partie) du joueur qui tient Melchisédech.
        public int Player = -1;
        public int HpPercent = 100;
        /// Les PV de base de Melchisédech (0 : Balance.FinalHp). Les trois yeux : Balance.EyesFinalHp.
        public int BaseHp;
        /// Difficulté du chapitre final (100 pour la partie courte).
        public int TierHpPercent = 100;
        public int TierDamagePercent = 100;
        public int Force;
        public int FirstTurnEnergy;
        public int ExtraDraw;
        public int ArcaneShields;
        /// Le Fez porté par un loyal : ce que la table reçoit, et qui le porte (joueur de la partie, puis héros du combat).
        public int TableEnergy;
        public int TableDraw;
        public int TableHeal;
        public int FezPlayer = -1;
        public int FezHero = -1;
        public List<string> TableNotes = new List<string>();
        public List<string> Escort = new List<string>();
        public List<string> ExtraCards = new List<string>();
        /// Les trois yeux : les yeux qui lui restent, dans sa main dès le premier tour et gardés jusqu'à ce qu'il les joue (BossCard.Retain).
        public List<string> EyeCards = new List<string>();
        /// La classe du héros qui porte Melchisédech : ses cartes d'hôte entrent dans le deck (ArcanaHost.cs). Null : aucune.
        public string HostClass;
        /// D'où viennent les bonus, en clair (pour l'écran du possédé et la révélation finale).
        public List<string> Notes = new List<string>();
        /// Les mêmes, en une ligne chacun : la page secrète du possédé (Loïc, 21 décembre : « plus concis »).
        public List<string> Short = new List<string>();
    }

    /// Le siège de Melchisédech : un deck, une main, de l'énergie, comme un héros,
    /// sauf que ses cartes sont posées avant le tour des héros et s'appliquent après.
    public sealed class BossSeat
    {
        public int Player = -1;
        public FoeUnit Unit;
        public readonly List<BossCard> Draw = new List<BossCard>();
        public readonly List<BossCard> Hand = new List<BossCard>();
        public readonly List<BossCard> Discard = new List<BossCard>();
        public readonly List<BossCard> Exhausted = new List<BossCard>();
        public readonly List<BossPlay> Committed = new List<BossPlay>();
        public int Energy;
        public int EnergyMax;
        public int HandSize;
        public int HiddenLeft;
        public int FirstTurnEnergy;
        public int ArcaneShields;
        public bool Announcing;
        public bool ThroneTurned;
        /// Les Yeux du Hibou : toutes les cartes posées ce tour le sont face cachée.
        public bool VeilAll;
    }

    public sealed partial class ArcanaCombat
    {
        /// Identifiant « joueur » de celui qui tient Melchisédech, pour ViewFor et les événements privés.
        public const int BossPlayerId = 99;

        public BossSeat Boss;

        /// Vrai pendant que Melchisédech pose ses cartes : les héros ne peuvent pas encore jouer.
        public bool Announcing => !Over && ((Boss != null && Boss.Announcing) || (Duel != null && Duel.Waiting(this)));

        /// Les PV de Melchisédech face à ce nombre de héros, avec ce bagage. Sert aussi à mesurer la réserve du possédé qui se révèle.
        public static int FinalBossHp(Balance b, int heroes, BossLoadout bl)
        {
            int n = Math.Max(1, Math.Min(4, heroes));
            return Math.Max(1, (bl.BaseHp > 0 ? bl.BaseHp : b.FinalHp) * b.FinalHpByHeroes[n] / 100 * bl.HpPercent / 100 * bl.TierHpPercent / 100 * b.FinalHpPercent / 100);
        }

        /// Le combat final : les héros (sans le possédé) contre Melchisédech, tenu par le possédé.
        public void StartFinal(BossLoadout bl)
        {
            Encounter = new Encounter { Id = "final", Name = "Melchisedec", Boss = true, Chapter = bl.TierHpPercent > 100 ? 6 : 0, HpPercent = bl.TierHpPercent, DamagePercent = bl.TierDamagePercent };
            int hp = FinalBossHp(B, Heroes.Count, bl);
            FoeUnit unit = AddFoe("diable", hp);
            unit.Force += bl.Force;
            foreach (string id in bl.Escort) AddFoe(id);
            Boss = new BossSeat
            {
                Player = bl.Player, Unit = unit, EnergyMax = B.BossEnergy, HandSize = B.BossHand + bl.ExtraDraw,
                FirstTurnEnergy = bl.FirstTurnEnergy, ArcaneShields = bl.ArcaneShields
            };
            foreach (string id in Catalog.BossDeck.Concat(bl.ExtraCards)) Boss.Draw.Add(Catalog.BossCards[id]);
            if (bl.HostClass != null && Catalog.HostDeck.TryGetValue(bl.HostClass, out List<string> host))
                foreach (string id in host) Boss.Draw.Add(Catalog.BossCards[id]);
            ShuffleBoss(Boss.Draw);
            foreach (string id in bl.EyeCards) if (Catalog.BossCards.TryGetValue(id, out BossCard eye)) Boss.Hand.Add(eye);
            PrepareHeroes();
            Emit(AEvent.CombatStarted, text: Encounter.Name);
            foreach (string note in bl.Notes) Emit(AEvent.Buffed, target: unit.Id, vfx: "sceau", text: note);
            foreach (HeroUnit h in Heroes)
            {
                h.EnergyNext += bl.TableEnergy; h.DrawNext += bl.TableDraw;
                if (bl.TableHeal > 0 && h.Alive) h.Hp = Math.Min(h.MaxHp, h.Hp + bl.TableHeal);
            }
            HeroUnit fez = Hero(bl.FezHero);
            if (fez != null) { fez.Powers.TryGetValue(PassiveKind.RevealIntents, out int seen); fez.Powers[PassiveKind.RevealIntents] = seen + 1; }
            foreach (string note in bl.TableNotes) Emit(AEvent.Buffed, target: bl.FezHero, vfx: "fez", text: note);
            BeginRound();
        }

        private void ShuffleBoss(List<BossCard> l)
        {
            for (int i = l.Count - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                BossCard t = l[i]; l[i] = l[j]; l[j] = t;
            }
        }

        private void BossBeginAnnounce()
        {
            BossSeat s = Boss;
            if (!s.ThroneTurned && s.Unit.Hp * 100 <= s.Unit.MaxHp * B.ThroneBelowPercent)
            {
                s.ThroneTurned = true;
                s.EnergyMax++;
                for (int i = 0; i < B.ThroneCards; i++) s.Draw.Add(Catalog.BossCards[B.ThroneCard]);
                ShuffleBoss(s.Draw);
                Emit(AEvent.Buffed, target: s.Unit.Id, amount: 1, vfx: "trone", text: "Les roues du Trône tournent : Melchisedec gagne 1 énergie par tour.");
            }
            s.Energy = s.EnergyMax + (Round == 1 ? s.FirstTurnEnergy : 0);
            s.HiddenLeft = B.BossHiddenPerTurn;
            s.VeilAll = false;
            s.Committed.Clear();
            // les cartes gardées (les yeux du combat final) restent en main sans compter dans sa main
            for (int i = s.Hand.Count(x => x.Retain); s.Hand.Count < s.HandSize + i; )
            {
                if (s.Draw.Count == 0)
                {
                    if (s.Discard.Count == 0) break;
                    s.Draw.AddRange(s.Discard); s.Discard.Clear(); ShuffleBoss(s.Draw);
                }
                s.Hand.Add(s.Draw[s.Draw.Count - 1]);
                s.Draw.RemoveAt(s.Draw.Count - 1);
            }
            s.Announcing = true;
            Emit(AEvent.IntentSet, actor: s.Unit.Id, text: "Melchisedec choisit ce qu'il va faire.");
        }

        public string BossCardText(BossCard c, bool live = true)
        {
            if (Boss == null || c.Move == null) return c.Text;
            int v = live && (c.Move.IsAttack || c.Move.Op == MoveOp.DarkBubble) ? AsPlayed(null, () => FoeHit(Boss.Unit, c.Move.Amount)) : c.Move.Amount;
            return (c.Text ?? "").Replace("{0}", v.ToString()).Replace("{1}", c.Move.Extra.ToString());
        }

        public bool BossCanPlay(int handIndex, int targetHeroId = -1, bool hidden = false)
        {
            BossSeat s = Boss;
            if (s == null || !Announcing || handIndex < 0 || handIndex >= s.Hand.Count) return false;
            BossCard c = s.Hand[handIndex];
            if (c.Cost > s.Energy) return false;
            if (c.NeedsTarget) { HeroUnit t = Hero(targetHeroId); if (t == null || !t.Alive) return false; }
            return true;
        }

        /// Melchisédech pose une carte : elle devient une intention, visible de tous. Elle s'appliquera après le tour des héros.
        /// Plus aucune carte face cachée (Loïc, 18 décembre : « je veux pas de ça ») : « hidden » est ignoré tant que
        /// Balance.BossHiddenPerTurn vaut 0, et les Yeux du Hibou ne cachent plus rien.
        public bool BossPlayCard(int handIndex, int targetHeroId = -1, bool hidden = false)
        {
            if (!BossCanPlay(handIndex, targetHeroId, hidden)) return false;
            BossSeat s = Boss;
            BossCard c = s.Hand[handIndex];
            s.Hand.RemoveAt(handIndex);
            s.Energy -= c.Cost;
            if (s.HiddenLeft <= 0 || c.Move.Op == MoveOp.Veil || c.Move.Op == MoveOp.Glare) hidden = false;   // l'Œil qui frappe se voit toujours
            else if (hidden) s.HiddenLeft--;
            int target = c.NeedsTarget ? targetHeroId : -1;
            // l'Œil qui frappe : posé sur le héros dès l'annonce, pour que la table le voie et le protège pendant son tour
            if (c.Move.Op == MoveOp.Glare && Hero(target) is HeroUnit eyed) eyed.EvilEyeRound = Round;
            var play = new BossPlay { Card = c, Target = target, Hidden = hidden };
            s.Committed.Add(play);
            string txt = "Melchisedec annonce « " + c.Name + " » : " + PlayText(play) + ".";
            int dmg = BossPlayHit(play);
            if (!hidden) Emit(AEvent.IntentSet, actor: s.Unit.Id, target: target, amount: dmg, card: c.Id, vfx: c.Vfx, text: txt);
            else
            {
                Emit(AEvent.IntentSet, actor: s.Unit.Id, text: "Melchisedec pose une carte face cachée.");
                foreach (HeroUnit h in AliveHeroes.Where(x => x.Has(PassiveKind.RevealIntents)))
                    Emit(AEvent.IntentSet, actor: s.Unit.Id, target: target, amount: dmg, card: c.Id, text: "Toi seul le vois. " + txt, vis: Visibility.Private, forPlayer: h.Id);
                Emit(AEvent.IntentSet, actor: s.Unit.Id, target: target, amount: dmg, card: c.Id, text: "Face cachée : " + txt, vis: Visibility.Private, forPlayer: BossPlayerId);
            }
            return true;
        }

        /// Melchisédech a fini d'annoncer : la table joue.
        public bool BossCommit()
        {
            BossSeat s = Boss;
            if (s == null || !Announcing) return false;
            List<BossCard> kept = s.Hand.Where(x => x.Retain).ToList();   // les yeux restent en main jusqu'à ce qu'il les ouvre
            s.Discard.AddRange(s.Hand.Where(x => !x.Retain));
            s.Hand.Clear();
            s.Hand.AddRange(kept);
            s.Announcing = false;
            Emit(AEvent.TurnEnded, actor: s.Unit.Id, text: "Melchisedec a parlé. À la table de jouer.");
            return true;
        }

        private void BossResolve()
        {
            BossSeat s = Boss;
            _bossLast = null;
            foreach (BossPlay p in s.Committed.ToList())
            {
                if (Over || !s.Unit.Alive) break;
                Emit(AEvent.CardPlayed, actor: s.Unit.Id, target: p.Target, card: p.Card.Id, vfx: p.Card.Vfx, text: "Melchisedec : « " + p.Card.Name + " ».");
                DoMove(s.Unit, p.Card.Move, p.Target);
                if (p.Card.Move.Op != MoveOp.Fetch && p.Card.Move.Op != MoveOp.Glare) _bossLast = p;
                (p.Card.Exhaust ? s.Exhausted : s.Discard).Add(p.Card);
            }
            _bossLast = null;
            s.Committed.Clear();
        }

        /// Ce que ce héros s'attend à prendre ce tour, d'après ce qu'il a le droit de voir.
        public int IncomingFor(HeroUnit h)
        {
            // Ce qui le vise, plus ce qui vise ceux devant qui il s'est mis ; rien s'il est lui-même couvert.
            if (h.CatRound == Round) return 0;   // retombé sur ses pattes (ArcanaCats.cs)
            bool sees = h.Has(PassiveKind.RevealIntents);
            int total = 0;
            bool sheep = h.Sheep;   // « MAnon » : le premier coup est pour son mouton
            foreach (HeroUnit x in AliveHeroes) if (Guardian(x) == h) total += RawIncoming(x, sees, ref sheep);
            if (h.EvilEyeRound == Round) total = total * (100 + B.EvilEyePercent) / 100;   // l'Œil qui frappe
            return total;
        }

        /// Ce qu'un héros qui ne voit pas une carte cachée de Melchisédech doit en craindre : le coup de sa carte la plus courante (Petite Main).
        private int HiddenGuess(FoeUnit f) => Math.Max(4, FoeHit(f, 8));

        /// Le texte d'une carte posée (la Balle du Chien dit ce qu'elle rapporte).
        public string PlayText(BossPlay p)
        {
            if (p.Card.Move.Op != MoveOp.Fetch) return AsPlayed(p, () => MoveText(Boss.Unit, p.Card.Move, p.Target));
            BossPlay prev = FetchedBy(p);
            return prev == null ? "ne rapportera rien (aucune carte avant elle)" : "va rejouer « " + prev.Card.Name + " »";
        }

        /// Le mouton du héros prend un coup, un seul : 1 la première fois, 0 ensuite.
        private static int Spared(ref bool sheep) { if (!sheep) return 0; sheep = false; return 1; }

        private int RawIncoming(HeroUnit h, bool sees, ref bool sheep)
        {
            if (h.Jailed > 0 || h.Cell) return 0;
            int total = 0;
            foreach (FoeUnit f in AliveFoes)
            {
                if (f.Stunned) continue;
                if (Boss != null && Boss.Unit == f)
                {
                    foreach (BossPlay q in Boss.Committed)
                    {
                        // la Balle du Chien : la carte d'avant tombe une seconde fois
                        BossPlay p = q.Card.Move.Op == MoveOp.Fetch ? FetchedBy(q) : q;
                        if (p == null) continue;
                        if (p.Hidden && !sees) { total += HiddenGuess(f) * (1 - Spared(ref sheep)); continue; }
                        Move m = p.Card.Move;
                        if (!m.IsAttack) continue;
                        int hit = BossPlayHit(p);
                        bool onMe = m.Op == MoveOp.AttackAll || BellRinging || p.Target == h.Id;
                        if (onMe) total += (hit + PreyExtra(f, h)) * (m.Hits - (hit > 0 ? Spared(ref sheep) : 0));
                    }
                    // ce qui tombera sur lui à la fin de ce tour, avant les coups : la Brûlure, la bulle soufflée au tour d'avant
                    total += h.Burn + (h.DarkBubble > 0 && h.DarkBubbleRound < Round ? h.DarkBubble + PreyExtra(f, h) : 0);
                    continue;
                }
                if (f.Intent == null || !f.Intent.IsAttack) continue;
                if (f.Def.HiddenIntent && !sees) { total += 3 * (1 - Spared(ref sheep)); continue; }
                int dmg = IntentDamage(f);
                if (dmg > 0 && (f.Intent.Op == MoveOp.AttackAll || BellRinging || f.IntentTarget == h.Id)) total += dmg * (f.Intent.Hits - Spared(ref sheep));
            }
            return total;
        }
    }
}
