using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Un familier : la créature que le Serpent invoque avec ses cartes (demande de Loïc).
    /// Il n'y en a qu'un à la fois. À la fin du tour du Serpent il mord, et tant qu'il vit il prend les coups à sa place.
    public sealed class Familiar
    {
        public string Id;
        public string Name;
        public int Hp;
        /// Dégâts de sa morsure, et Brûlures qu'elle pose.
        public int Bite;
        public int Burn;
        /// Il mord tous les anges au lieu du plus blessé.
        public bool All;
        /// Sa proie est Affaiblie ce nombre de tours.
        public int Weak;
        /// Ce qu'on lit à l'écran, et ce qu'il faut dessiner.
        public string Text;
        public string Scene;
    }

    public sealed class FamiliarUnit
    {
        public Familiar Def;
        public int Hp;
        public int MaxHp;
        /// Ce qu'il a appris pendant ce combat (cartes « nourrir », remplacements).
        public int Bonus;
        public int Bite => Def.Bite + Bonus;
    }

    public sealed class FamiliarView
    {
        public string Id; public string Name; public int Hp; public int MaxHp; public int Bite; public int Burn; public bool All; public string Text;
    }

    public static class ArcanaFamiliars
    {
        /// La règle, en une phrase, telle qu'il faut l'écrire à l'écran (bulle du mot « familier »).
        public const string Rule = "Familier : une créature qui se tient à côté du Serpent. À la fin de son tour, elle mord l'ange le plus blessé. Tant qu'elle vit, elle prend à sa place les coups que son Armure n'arrête pas. Un seul familier à la fois : le nouveau prend la place de l'ancien et garde la Morsure qu'il avait apprise.";

        public static void Build(ArcanaCatalog c)
        {
            Add(c, "couleuvre", "La Couleuvre", 8, 3, 1, false, 0, "8 PV. Elle mord l'ange le plus blessé : 3 dégâts et 1 Brûlure.",
                "Une petite couleuvre dressée comme un point d'interrogation, la gueule ouverte, très fière d'elle.");
            Add(c, "hydre", "L'Hydre", 12, 3, 1, true, 0, "12 PV. Elle mord TOUS les anges : 3 dégâts et 1 Brûlure chacun.",
                "Trois têtes sur un seul corps emmêlé, chacune tournée vers un ange différent ; elles se disputent.");
            Add(c, "basilic", "Le Basilic", 18, 7, 2, false, 1, "18 PV. Il mord l'ange le plus blessé : 7 dégâts et 2 Brûlures, et sa proie est Affaiblie.",
                "Un gros serpent couronné d'une crête de coq, un œil fermé ; l'autre, ouvert, fait peur même au Serpent.");
        }

        private static void Add(ArcanaCatalog c, string id, string name, int hp, int bite, int burn, bool all, int weak, string text, string scene) =>
            c.Familiars[id] = new Familiar { Id = id, Name = name, Hp = hp, Bite = bite, Burn = burn, All = all, Weak = weak, Text = text, Scene = scene };
    }

    public sealed partial class ArcanaCombat
    {
        /// Invoque un familier. S'il y en avait déjà un, le nouveau prend sa place, garde ce que l'ancien avait appris, et apprend 1 Morsure de plus.
        public void Summon(HeroUnit h, string id)
        {
            if (h == null || !h.Alive || !Catalog.Familiars.TryGetValue(id ?? "couleuvre", out Familiar def)) return;
            int bonus = h.Familiar != null ? h.Familiar.Bonus + 1 : 0;
            h.Familiar = new FamiliarUnit { Def = def, Hp = def.Hp, MaxHp = def.Hp, Bonus = bonus };
            Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: def.Hp, card: def.Id, vfx: "familier_" + def.Id,
                text: h.Name + " invoque " + def.Name + " (" + def.Hp + " PV, Morsure " + h.Familiar.Bite + ").");
        }

        /// Nourrit le familier : des PV (au-delà de son maximum, qui monte d'autant) et de la Morsure pour tout le combat.
        public void Feed(HeroUnit h, int hp, int bite)
        {
            FamiliarUnit q = h?.Familiar;
            if (q == null || (hp <= 0 && bite <= 0)) return;
            q.MaxHp += Math.Max(0, hp); q.Hp += Math.Max(0, hp); q.Bonus += Math.Max(0, bite);
            Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: hp, card: q.Def.Id, vfx: "familier_nourri",
                text: q.Def.Name + " est nourri" + (hp > 0 ? " : +" + hp + " PV" : "") + (bite > 0 ? (hp > 0 ? ", +" : " : +") + bite + " Morsure" : "") + " (" + q.Hp + " PV, Morsure " + q.Bite + ").");
        }

        /// Le familier mord : l'ange visé, sinon le plus blessé ; tous les anges pour une Hydre. Sa morsure pose la Marque du Serpent.
        public void FamiliarBite(HeroUnit h, FoeUnit tf, int times)
        {
            FamiliarUnit q = h?.Familiar;
            if (q == null) return;
            for (int i = 0; i < Math.Max(1, times) && !Over && h.Familiar == q; i++)
            {
                List<FoeUnit> prey = q.Def.All ? AliveFoes.ToList() : new List<FoeUnit>();
                if (!q.Def.All) { FoeUnit f = tf != null && tf.Alive ? tf : WeakestFoe(); if (f != null) prey.Add(f); }
                if (prey.Count == 0) return;
                Emit(AEvent.Buffed, actor: h.Id, target: prey[0].Id, amount: q.Bite, card: q.Def.Id, vfx: "familier_mord", text: q.Def.Name + " mord" + (q.Def.All ? " tous les anges." : " " + prey[0].Name + "."));
                foreach (FoeUnit f in prey)
                {
                    if (Over) break;
                    HitFoe(h, f, q.Bite, false, "morsure_familier");
                    if (f.Alive && q.Def.Burn > 0) AddMark(h, f, Suit.Baton, q.Def.Burn);
                    if (f.Alive && q.Def.Weak > 0) { f.Weak += q.Def.Weak; Emit(AEvent.Weakened, actor: h.Id, target: f.Id, amount: q.Def.Weak, vfx: "faible", text: f.Name + " est Affaibli."); }
                }
            }
        }

        /// Le Serpent avale son familier et récupère les PV qui lui restaient.
        public void Devour(HeroUnit h)
        {
            FamiliarUnit q = h?.Familiar;
            if (q == null) return;
            h.Familiar = null;
            Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: q.Hp, card: q.Def.Id, vfx: "familier_avale", text: h.Name + " ravale " + q.Def.Name + ".");
            Heal(h, q.Hp);
            // Ravaler son familier compte comme une Bouchée avalée (La Gueule).
            Swallow(h);
        }

        /// Le héros vient d'avaler une Bouchée : ses pouvoirs de la Gueule se déclenchent.
        /// « Gober » : le héros avale tout rond un ange qui a GobbleLimit PV ou moins.
        /// Le croc vert « Gober » ne se montre qu'à un héros qui a encore une carte de la Gueule à jouer ce combat (main, pioche ou défausse).
        public static bool CanGobble(HeroUnit h) =>
            h != null && (h.Hand.Any(IsGobbler) || h.Draw.Any(IsGobbler) || h.Discard.Any(IsGobbler));
        private static bool IsGobbler(CardInst c) => c != null && c.Def != null && c.Def.Effects.Any(e => e.Op == Op.Gobble);

        public int GobbleLimit(HeroUnit h, FoeUnit f) => f == null || f.Def.Unstoppable ? 0 : f.MaxHp * B.GobblePercent / 100 + (h != null ? h.Belly * B.GobbleBellyPer : 0);

        /// Avale l'ange s'il est assez bas : il tombe sur-le-champ (son Armure ne compte pas) et une Bouchée arrive dans la main. Faux : trop gros.
        public bool Gobble(HeroUnit h, FoeUnit f)
        {
            if (f == null || !f.Alive || Over) return false;
            if (f.Def.Unstoppable)
            {
                // Trop gros pour être avalé : le Serpent lui arrache une bouchée, une seule par tour.
                if (!B.GobbleBite || h.BitRound == Round || !h.Alive || !Catalog.Cards.ContainsKey("bouchee")) return false;
                h.BitRound = Round;
                AddCard(h, "bouchee", 1, h.Hand);
                Emit(AEvent.Buffed, actor: h.Id, target: f.Id, card: "bouchee", vfx: "bouchee", text: f.Name + " est trop gros pour être avalé : " + h.Name + " lui arrache une Bouchée.");
                return true;
            }
            if (f.Hp > GobbleLimit(h, f)) return false;
            Emit(AEvent.Damaged, actor: h.Id, target: f.Id, amount: f.Hp, vfx: "gobe", text: h.Name + " avale " + f.Name + " tout rond.");
            f.Armor = 0; f.Hp = 0;
            f.DamageBy[h.Id] = (f.DamageBy.TryGetValue(h.Id, out int dv) ? dv : 0) + 1;
            OnFoeDeath(f);
            if (h.Alive && Catalog.Cards.ContainsKey("bouchee"))
            {
                AddCard(h, "bouchee", 1, h.Hand);
                Emit(AEvent.Buffed, actor: h.Id, target: h.Id, card: "bouchee", vfx: "bouchee", text: "Une Bouchée arrive dans la main de " + h.Name + ".");
            }
            return true;
        }

        public void Swallow(HeroUnit h)
        {
            h.Swallowed++; h.Belly = Math.Min(B.BellyMax, h.Belly + 1);
            Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: h.Belly, vfx: "ventre", text: h.Name + " avale une Bouchée : Ventre " + h.Belly + ".");
            int aoe = h.Power(PassiveKind.SwallowAoe);
            if (aoe > 0) foreach (FoeUnit sf in AliveFoes.ToList()) HitFoe(h, sf, aoe, false, "digestion");
            int dr = h.Power(PassiveKind.SwallowDraw);
            if (dr > 0 && !Over) DrawCards(h, dr);
        }

        /// Un héros donne de l'Armure à un autre, comme une carte : pour les essais.
        public void CoverForTest(HeroUnit by, HeroUnit t, int n) { GainArmor(t, n, by == t); Cover(by, t, n); }

        /// Un héros blesse un ange d'un montant donné, comme une Attaque : pour les essais.
        public void DebugHit(HeroUnit h, FoeUnit f, int amount) => HitFoe(h, f, amount, true, "essai");

        /// Un ange frappe un héros (Armure, familier, puis PV) : pour les essais et les aperçus.
        public void FoeStrikes(FoeUnit f, HeroUnit t, int amount) => HitHero(f, t, amount);

        /// Un coup que l'Armure n'a pas arrêté : le familier le prend d'abord. Renvoie ce qui passe quand même.
        private int FamiliarAbsorb(FoeUnit f, HeroUnit t, int dealt)
        {
            FamiliarUnit q = t.Familiar;
            if (q == null || dealt <= 0) return dealt;
            int took = Math.Min(q.Hp, dealt);
            q.Hp -= took;
            Emit(AEvent.Buffed, actor: f.Id, target: t.Id, amount: took, card: q.Def.Id, vfx: "familier_encaisse",
                text: q.Def.Name + " prend le coup à la place de " + t.Name + " : " + took + (q.Hp > 0 ? " (" + q.Hp + " PV restants)." : "."));
            if (q.Hp <= 0)
            {
                t.Familiar = null;
                Emit(AEvent.Buffed, actor: f.Id, target: t.Id, card: q.Def.Id, vfx: "familier_tombe", text: q.Def.Name + " tombe.");
            }
            return dealt - took;
        }

        private FamiliarView FamiliarOf(HeroUnit h) => h.Familiar == null ? null : new FamiliarView
        {
            Id = h.Familiar.Def.Id, Name = h.Familiar.Def.Name, Hp = h.Familiar.Hp, MaxHp = h.Familiar.MaxHp, Bite = h.Familiar.Bite,
            Burn = h.Familiar.Def.Burn, All = h.Familiar.Def.All, Text = h.Familiar.Def.Text
        };
    }
}
