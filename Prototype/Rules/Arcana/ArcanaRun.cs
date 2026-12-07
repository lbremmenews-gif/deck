using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Ce qui se passe entre deux combats : souvenirs (cartes gagnées), Carole Hotel, tribunal.
    public sealed class ArcanaRun
    {
        public readonly ArcanaCatalog Catalog;
        public readonly Rng Rng;
        public readonly List<HeroLoadout> Party = new List<HeroLoadout>();
        public int Possessed = -1;
        /// La Dîme : ce que Melchisédech a déjà prélevé sur la table. Monte quand on condamne un innocent.
        public int Dime;
        public int Exorcisms;
        public int WrongVerdicts;

        public ArcanaRun(ArcanaCatalog catalog, Rng rng) { Catalog = catalog; Rng = rng; }

        public void AddPlayer(string classId, string name = null)
        {
            HeroLoadout l = HeroLoadout.Starter(Catalog, classId, name);
            l.Hp = Catalog.Classes[classId].MaxHp;
            Party.Add(l);
        }

        public void PickPossessed()
        {
            Possessed = Rng.Next(Party.Count);
            for (int i = 0; i < Party.Count; i++) Party[i].Possessed = i == Possessed;
        }

        public ArcanaCombat StartCombat(string encounterId)
        {
            var k = new ArcanaCombat(Catalog, Rng);
            foreach (HeroLoadout l in Party) k.AddHero(l);
            k.Start(encounterId);
            return k;
        }

        /// Après un combat gagné : les PV restent, un héros tombé revient à 1 PV, petit soin.
        public void AfterCombat(ArcanaCombat k)
        {
            for (int i = 0; i < Party.Count; i++)
            {
                int max = k.Heroes[i].MaxHp;
                Party[i].Hp = Math.Min(max, Math.Max(1, k.Heroes[i].Hp) + max * Catalog.Balance.HealAfterFightPercent / 100);
            }
        }

        /// Trois souvenirs proposés à un joueur. Parfois une carte d'Accord, parfois une carte louche.
        public List<ArcanaCard> Offers(int player)
        {
            HeroClass cls = Catalog.Classes[Party[player].ClassId];
            Balance b = Catalog.Balance;
            var offers = new List<ArcanaCard>();
            List<ArcanaCard> clean = cls.Loot.Select(id => Catalog.Cards[id]).Where(d => !d.Louche).ToList();
            List<ArcanaCard> louche = cls.Loot.Select(id => Catalog.Cards[id]).Where(d => d.Louche).ToList();
            int guard = 0;
            while (offers.Count < b.RewardOffers && guard++ < 100)
            {
                int roll = Rng.Next(100);
                Rarity r = roll < 60 ? Rarity.Commune : roll < 93 ? Rarity.Rare : Rarity.Legendaire;
                List<ArcanaCard> pool = clean.Where(d => d.Rarity == r && !offers.Contains(d)).ToList();
                if (pool.Count == 0) continue;
                offers.Add(pool[Rng.Next(pool.Count)]);
            }
            if (louche.Count > 0 && Rng.Next(100) < b.LoucheOfferPercent) offers[Rng.Next(offers.Count)] = louche[Rng.Next(louche.Count)];
            else if (Catalog.Neutral.Count > 0 && Rng.Next(100) < b.AccordOfferPercent) offers[Rng.Next(offers.Count)] = Catalog.Cards[Catalog.Neutral[Rng.Next(Catalog.Neutral.Count)]];
            return offers;
        }

        public void Take(int player, ArcanaCard card) => Party[player].Deck.Add(new CardInst { Def = card });

        public void Rest(int player)
        {
            int max = Catalog.Classes[Party[player].ClassId].MaxHp;
            Party[player].Hp = Math.Min(max, Party[player].Hp + max * Catalog.Balance.HotelHealPercent / 100);
        }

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
                case MentionKind.Vive: return d.Cost > 0 && !d.CostX;
                case MentionKind.Lourde: return d.Effects.Any(f => (f.Op == Op.Damage || f.Op == Op.Armor) && f.Amount > 0);
                case MentionKind.Veilleuse: return !d.Retain;
                case MentionKind.Marquee: return d.Aim == Aim.Enemy;
                case MentionKind.Vorace: return d.Aim == Aim.Enemy && d.Effects.Any(f => f.Op == Op.Damage);
                case MentionKind.Brouillonne: return d.Aim == Aim.Enemy && d.Cost > 0;
                default: return false;
            }
        }

        /// Applique le verdict du tribunal. Possédé trouvé : il est délivré, la table souffle, et
        /// Melchisédech entre dans une autre âme. Innocent condamné : il reçoit l'Opprobre et la Dîme monte.
        public void ApplyVerdict(TribunalResult r)
        {
            if (!r.Convicted) return;
            if (r.WasPossessed)
            {
                Exorcisms++;
                Dime = Math.Max(0, Dime - 1);
                for (int i = 0; i < Party.Count; i++) Rest(i);
                Possessed = r.NewPossessed;
                for (int i = 0; i < Party.Count; i++) Party[i].Possessed = i == Possessed;
            }
            else
            {
                WrongVerdicts++;
                Dime += 2;
                Party[r.Accused].Deck.Add(new CardInst { Def = Catalog.Cards["opprobre"] });
            }
        }
    }
}
