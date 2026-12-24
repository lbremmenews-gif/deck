using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Les chiffres du moment, écrits sur les cartes de la main. Demande de Loïc du 23 décembre : « quand il y a des améliorations de cartes
    /// et que les dommages ou les armures changent, il faut que ça change aussi sur la carte. Si c'est plus, c'est vert ou si c'est moins,
    /// c'est rouge. » Le coup joué et le chiffre écrit passent par le même calcul : ils ne peuvent pas se contredire.
    public sealed partial class ArcanaCombat
    {
        /// Les dégâts d'un coup d'Attaque : Force, bonus des Babioles, et, si l'ange est connu, ses Entailles, la Proie et « Tenu ».
        /// f : null tant qu'aucun ange n'est visé. La règle de l'ange (RuledHit) vient après.
        private int AttackAmount(HeroUnit h, FoeUnit f, string vfx, int amount)
        {
            int v = amount + h.Force + h.TempForce;
            if (vfx == "babiole") v += h.Power(PassiveKind.BabioleBonus);
            if (f == null) return v;
            v += f.Marks[(int)Suit.Epee] + PreyBonusFor(h, f);
            return f.ExposedBy >= 0 && f.ExposedBy != h.Id ? v * 2 : v;
        }

        /// Le coup tel qu'il arrivera : AttackAmount, puis la règle de l'ange visé, puis (Révélation en duel) Sapé et Affaibli.
        private int ShownAttack(HeroUnit h, FoeUnit f, string vfx, int amount)
        {
            int v = Math.Max(0, AttackAmount(h, f, vfx, amount));
            if (f != null) v = Math.Max(0, RuledHit(h, f, v));
            return Duel != null ? Duel.StrikeAmount(this, h, v) : v;
        }

        /// Le chiffre d'un effet à écrire sur la carte. live faux : sa valeur normale, sans ce que le combat lui a ajouté ou retiré.
        /// on : l'ange visé (null : aucun). shadowed : le Hibou est en Ombre, cette Armure ou ce soin frappe.
        public int ShownValue(HeroUnit h, CardInst c, int index, bool live, FoeUnit on = null, bool shadowed = false)
        {
            Fx fx = c.Def.Effects[index];
            int v = Value(c, fx);
            if (h == null) return v;
            bool hit = IsHit(fx), dark = hit && ShadowAt(h, c, index), all = shadowed && ShadowHitsAll(h, fx);
            if (!live)
            {
                if (hit) v -= c.Bonus;   // gagné pendant ce combat (Le Grelot)
                // Le Hibou déjà en Ombre : le chiffre normal est celui de la Lumière, et ce que l'Ombre ajoute s'écrit en vert. Une carte qui
                // passe elle-même en Ombre avant de frapper (Mèche Noire) fait toujours ces dégâts-là : c'est son chiffre normal.
                return h.Shadow ? v : shadowed ? ShadowAmount(v, all) : dark ? ShadowAttack(v) : v;
            }
            v += ShownScale(h, c, fx);
            if (fx.Op == Op.Bubble) return v + h.Power(PassiveKind.BubbleGrow);
            if (!hit && !shadowed) return v;
            // En Ombre, on sait déjà qui sera frappé : le chiffre de la main compte les Marques et la règle de l'ange désigné.
            if (HitsDesignated(h, c, index)) on = Designated(h);
            FoeUnit f = shadowed ? (all ? null : on) : fx.Sel == Sel.Target && !HitsAllFoes(h, c) ? on : null;
            if (shadowed) return ShownAttack(h, f, "ombre", ShadowAmount(v, all));
            if (f == null) return ShownAttack(h, null, c.Def.Vfx ?? c.Def.Id, dark ? ShadowAttack(v) : v);
            // Les Marques que la carte pose avant de frapper comptent déjà : « 2 Entailles, puis 2 dégâts ».
            int[] marks = (int[])f.Marks.Clone();
            try
            {
                for (int i = 0; i < index; i++)
                {
                    Fx before = c.Def.Effects[i];
                    if (before.Op == Op.Mark && (before.Sel == Sel.Target || before.Sel == Sel.AllEnemies)) f.Marks[(int)before.Suit] += (Value(c, before) + ShownScale(h, c, before)) * Math.Max(1, before.Hits);
                }
                switch (fx.Scale)
                {
                    case Scale.MarkOnTarget: case Scale.OthersHitTarget: case Scale.GageOnTarget: case Scale.SuitsOnTarget: v += ScaleOf(h, c, fx, f, 0); break;
                    // l'Aveu de l'ange donne son Armure avant le coup (une fois par ange et par tour)
                    case Scale.Armor: if (!h.AveuUsed.Contains(f.Id)) v += f.Marks[(int)Suit.Coupe] * Math.Max(1, fx.Per) / Math.Max(1, fx.Div); break;
                    case Scale.DoubleIfMarked: if (f.Marks[(int)fx.Suit] > 0) v *= 2; break;
                    case Scale.DoubleIfPrey: if (f.PreyOf == h.Id) v *= 2; break;
                }
                return ShownAttack(h, f, c.Def.Vfx ?? c.Def.Id, dark ? ShadowAttack(v) : v);
            }
            finally { Array.Copy(marks, f.Marks, marks.Length); }
        }

        /// L'Éventail et Le Grand Moulinet : la carte vise un ange mais les frappe tous.
        private static bool HitsAllFoes(HeroUnit h, CardInst c) =>
            (c.Def.Id == "babiole" && h.Has(PassiveKind.BabioleAoe)) || (c.Def.Id == "epee" && h.Has(PassiveKind.SwordAoe));

        /// Les dégâts d'une morsure du Chien par cet effet de la carte, Croc, Force et Proie comptés.
        public int ShownBite(HeroUnit h, Fx fx, FoeUnit on)
        {
            FoeUnit f = h.Has(PassiveKind.BiteAll) || fx.Candle == 2 ? null : fx.Candle == 1 ? PreyOf(h) : on;
            return ShownAttack(h, f, "morsure_chien", FangOf(h));
        }

        /// Les dégâts d'une carte qui les écrit sans chiffre (« Dégâts égaux à ton Armure ») ; -1 si elle en dépend et que l'ange n'est pas connu.
        public int ShownEqual(HeroUnit h, CardInst c, int index, FoeUnit on)
        {
            Fx fx = c.Def.Effects[index];
            if (h != null && HitsDesignated(h, c, index)) on = Designated(h);
            if (fx.Scale == Scale.GageOnTarget && on == null) return -1;
            // « Forge 2, puis dégâts égaux à ta Forge » : la Forge que la carte donne compte déjà.
            int forge = h.Forge;
            try
            {
                foreach (Fx before in c.Def.Effects.Take(index).Where(e => e.Op == Op.Forge)) h.Forge += Value(c, before);
                if (B.ForgeMax > 0) h.Forge = Math.Max(forge, Math.Min(h.Forge, B.ForgeMax));
                return ShownValue(h, c, index, true, on);
            }
            finally { h.Forge = forge; }
        }

        /// Le texte de la carte pour chaque ange qu'elle peut viser, seulement là où il diffère de celui qu'elle a en main : l'écran le
        /// montre pendant la visée, puis revient au texte de la main.
        private List<AimedText> AimedTexts(HeroUnit h, CardInst c)
        {
            var l = new List<AimedText>();
            if (Over || c.Def.Unplayable || IsBrouillon(c) || AimOf(h, c) != Aim.Enemy) return l;
            string Now(bool live, FoeUnit on) => ArcanaText.ShadowDescribe(this, h, c, live, on) ?? ArcanaText.Describe(this, h, c, live, on);
            string inHand = Now(true, null);
            foreach (FoeUnit f in AliveFoes)
            {
                string t = Now(true, f);
                if (t != inHand) l.Add(new AimedText { Target = f.Id, Text = t, Basis = Grown(Now(false, f), t) });
            }
            return l;
        }
    }

    /// Le texte d'une carte quand elle vise cet ange, et le même avec ses chiffres normaux (null : aucun n'a bougé).
    public sealed class AimedText { public int Target; public string Text; public string Basis; }
}
