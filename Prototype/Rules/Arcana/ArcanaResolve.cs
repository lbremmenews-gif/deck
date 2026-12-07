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
            foreach (FoeUnit f in AliveFoes.ToList())
            {
                if (Over) return;
                if (!f.Alive) continue;
                f.Armor = 0;
                if (f.Stunned)
                {
                    f.Stunned = false;
                    Emit(AEvent.Stunned, target: f.Id, vfx: "etourdi", text: f.Name + " est sonné et perd son tour.");
                    continue;
                }
                Move m = f.Intent;
                switch (m.Op)
                {
                    case MoveOp.Attack:
                        {
                            HeroUnit t = Hero(f.IntentTarget);
                            HeroUnit taunt = AliveHeroes.FirstOrDefault(h => h.Taunt);
                            if (taunt != null) t = taunt;
                            if (t == null || !t.Alive) t = AliveHeroes.OrderBy(_ => Rng.Next(1000)).FirstOrDefault();
                            for (int i = 0; i < m.Hits && t != null && t.Alive && f.Alive; i++) HitHero(f, t, FoeHit(f, m.Amount));
                            break;
                        }
                    case MoveOp.AttackAll:
                        for (int i = 0; i < m.Hits; i++)
                            foreach (HeroUnit t in AliveHeroes.ToList()) if (f.Alive) HitHero(f, t, FoeHit(f, m.Amount));
                        break;
                    case MoveOp.Armor:
                        f.Armor += m.Amount;
                        Emit(AEvent.ArmorGained, target: f.Id, amount: m.Amount, vfx: "armure", text: f.Name + " se protège (" + m.Amount + ").");
                        break;
                    case MoveOp.Purge:
                        foreach (FoeUnit o in AliveFoes) for (int i = 0; i < 4; i++) o.Marks[i] = 0;
                        Emit(AEvent.Purged, actor: f.Id, vfx: "purge", text: f.Name + " efface tous les Présages.");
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
                            HeroUnit t = Hero(f.IntentTarget);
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
                }
            }
        }

        private void Jam(HeroUnit t, int n, string by)
        {
            AddCard(t, "parasite", n, t.Discard);
            Emit(AEvent.Cursed, target: t.Id, amount: n, vfx: "parasite", text: by + " glisse " + n + " Membre(s) fantôme(s) dans la défausse de " + t.Name + ".");
        }

        private void HitHero(FoeUnit f, HeroUnit t, int amount)
        {
            int blocked = Math.Min(t.Armor, amount);
            t.Armor -= blocked;
            int dealt = amount - blocked;
            t.Hp = Math.Max(0, t.Hp - dealt);
            Emit(AEvent.Damaged, actor: f.Id, target: t.Id, amount: dealt, vfx: "coup_ange",
                text: f.Name + " frappe " + t.Name + " : " + dealt + (blocked > 0 ? " (" + blocked + " parés)" : "") + ".");
            int thorns = t.Thorns + t.TempThorns;
            if (thorns > 0) LoseHp(f, thorns, "verrues", f.Name + " se pique : " + thorns + ".");
            if (!t.Alive) Down(t);
        }

        // ---------- Voix du possédé ----------

        public bool UseVoice(int heroId, ShadowOp op, int targetId)
        {
            HeroUnit h = Hero(heroId);
            if (Over || h == null || !h.Possessed || h.Voices <= 0 || !h.Alive) return false;
            if (!DoVoice(op, targetId)) return false;
            h.Voices--;
            Emit(AEvent.Voice, actor: h.Id, amount: h.Voices, text: "Ta voix a porté. Il t'en reste " + h.Voices + ".", vis: Visibility.Private, forPlayer: h.Id);
            return true;
        }

        private void ShadowMove()
        {
            var ops = (ShadowOp[])Enum.GetValues(typeof(ShadowOp));
            for (int tries = 0; tries < 6; tries++)
            {
                ShadowOp op = ops[Rng.Next(ops.Length)];
                bool onFoe = op == ShadowOp.Murmure || op == ShadowOp.Dissonance || op == ShadowOp.FauxPas;
                int target = onFoe ? (RandomFoe()?.Id ?? -1) : AliveHeroes.OrderBy(_ => Rng.Next(1000)).Select(x => x.Id).FirstOrDefault();
                if (DoVoice(op, target)) return;
            }
        }

        /// Toutes les voix s'annoncent de la même façon, sans auteur : la table ne sait pas si c'est
        /// le possédé ou un monstre.
        private bool DoVoice(ShadowOp op, int targetId)
        {
            FoeUnit f = Foe(targetId);
            HeroUnit t = targetId < FoeIdBase ? Hero(targetId) : null;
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
                        if (f == null || !f.Alive || f.Marks.Sum() == 0) return false;
                        int best = 0;
                        for (int i = 1; i < 4; i++)
                            if (f.Marks[i] * B.ArcaneThreshold[best] > f.Marks[best] * B.ArcaneThreshold[i]) best = i;
                        int cut = (f.Marks[best] + 1) / 2;
                        f.Marks[best] -= cut;
                        Emit(AEvent.Voice, target: f.Id, amount: cut, vfx: "voix_parjure", text: "Une voix se parjure : " + f.Name + " perd " + cut + " " + SuitName((Suit)best) + ".");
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
                    Emit(AEvent.Voice, target: t.Id, amount: 1, vfx: "voix_stigmate", text: "Une voix marque " + t.Name + " : un Stigmate sur sa pioche.");
                    return true;
            }
            return false;
        }

        // ---------- Vue par joueur ----------

        /// Ce qu'un joueur a le droit de voir : sa main, et seulement le nombre de cartes des autres.
        public PlayerView ViewFor(int player)
        {
            var v = new PlayerView { Player = player, Round = Round, Over = Over, Won = Won };
            foreach (HeroUnit h in Heroes)
            {
                var hv = new HeroView
                {
                    Id = h.Id, Name = h.Name, ClassId = h.Class.Id, Hp = h.Hp, MaxHp = h.MaxHp, Armor = h.Armor, Energy = h.Energy,
                    Force = h.Force + h.TempForce, Ended = h.Ended, HandCount = h.Hand.Count, DrawCount = h.Draw.Count,
                    DiscardCount = h.Discard.Count, ExhaustCount = h.Exhausted.Count
                };
                if (h.Id == player)
                {
                    hv.Hand = h.Hand.Select(c => new CardView { Id = c.Def.Id, Name = c.Label, Cost = CostOf(h, c), Text = ArcanaText.Describe(this, h, c), Playable = !c.Def.Unplayable && CostOf(h, c) <= h.Energy && !h.Ended, Aim = c.Def.Aim }).ToList();
                    hv.Possessed = h.Possessed; hv.Voices = h.Voices;
                }
                v.Heroes.Add(hv);
            }
            bool sees = Hero(player) != null && Hero(player).Alive && Hero(player).Has(PassiveKind.RevealIntents);
            foreach (FoeUnit f in Foes)
                v.Foes.Add(new FoeView
                {
                    Id = f.Id, Name = f.Name, Hp = f.Hp, MaxHp = f.MaxHp, Armor = f.Armor, Marks = (int[])f.Marks.Clone(), Weak = f.Weak, Force = f.Force,
                    Intent = f.Alive && (!f.Def.HiddenIntent || sees) ? IntentText(f) : (f.Alive ? "?" : ""),
                    IntentTarget = !f.Def.HiddenIntent || sees ? f.IntentTarget : -1
                });
            return v;
        }
    }

    public sealed class PlayerView
    {
        public int Player; public int Round; public bool Over; public bool Won;
        public List<HeroView> Heroes = new List<HeroView>();
        public List<FoeView> Foes = new List<FoeView>();
    }

    public sealed class HeroView
    {
        public int Id; public string Name; public string ClassId; public int Hp; public int MaxHp; public int Armor; public int Energy; public int Force;
        public bool Ended; public int HandCount; public int DrawCount; public int DiscardCount; public int ExhaustCount;
        public bool Possessed; public int Voices;
        public List<CardView> Hand;
    }

    public sealed class CardView
    {
        public string Id; public string Name; public int Cost; public string Text; public bool Playable; public Aim Aim;
    }

    public sealed class FoeView
    {
        public int Id; public string Name; public int Hp; public int MaxHp; public int Armor; public int[] Marks; public int Weak; public int Force;
        public string Intent; public int IntentTarget;
    }

    public static class ArcanaText
    {
        /// Le texte d'une carte, avec ses chiffres à jour : {0}, {1}... renvoient aux effets de la carte.
        public static string Describe(ArcanaCombat k, HeroUnit h, CardInst c)
        {
            string s = c.Def.Text ?? "";
            for (int i = 0; i < c.Def.Effects.Count; i++)
            {
                Fx fx = c.Def.Effects[i];
                int v = k != null ? k.Value(c, fx) : fx.Amount;
                s = s.Replace("{" + i + "}", v.ToString());
            }
            if (c.Def.Kind == CardKind.Pouvoir)
                s = s.Replace("{p}", (c.Def.PassiveValue + (c.Up && !c.Def.UpCost ? Math.Max(1, c.Def.PassiveValue / 2) : 0)).ToString());
            if (c.Mention != null) s += " [" + c.Mention.Name + " : " + c.Mention.Text + "]";
            return s;
        }

        public static string Describe(ArcanaCatalog cat, ArcanaCard d, bool up = false)
        {
            var k = new ArcanaCombat(cat, new Rng(1));
            return Describe(k, null, new CardInst { Def = d, Up = up });
        }
    }
}
