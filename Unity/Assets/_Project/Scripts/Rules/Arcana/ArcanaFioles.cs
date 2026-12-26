using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Une fiole : un objet à usage unique, gardé d'un combat à l'autre. Elle ne coûte pas d'énergie et ne compte pas
    /// comme une carte. On la boit, on la tend à un allié (c'est lui qui la boit) ou on la lance sur un ange.
    /// Tout le monde voit qui porte quoi et qui a fait boire quoi à qui.
    public sealed class Fiole
    {
        public string Id;
        public string Name;
        public string Text;
        /// Ce qu'on dessine : le flacon.
        public string Scene;
        /// Enemy : on la lance sur un ange. Ally : un héros la boit (soi ou un allié). None : pas de cible.
        public Aim Aim;
        /// Sort trois fois moins souvent.
        public bool Rare;
        /// À double tranchant : elle aide et elle abîme. Parfaite pour « aider » un allié.
        public bool Louche;
        /// Note pour les robots.
        public int Note;
        public string Vfx = "fiole";
        public List<Fx> Effects = new List<Fx>();
        /// La carte fantôme qui porte les effets (jamais dans un deck ni dans une main).
        internal ArcanaCard Ghost;
    }

    /// Une fiole trouvée après un combat.
    public sealed class FioleDrop
    {
        /// Le joueur qui la reçoit.
        public int Player;
        public string FioleId;
        /// Le joueur qui l'avait trouvée mais n'avait plus de place (-1 : le même). Public.
        public int PassedBy = -1;
    }

    public static class ArcanaFioles
    {
        private static Fx F(Op op, int n = 0, Sel sel = Sel.Self) => new Fx { Op = op, Amount = n, Sel = sel, NoUp = true };
        private static Fx Mark(Suit s, int n) => new Fx { Op = Op.Mark, Suit = s, Amount = n, Sel = Sel.Target, NoUp = true };

        private static void Add(ArcanaCatalog c, string id, string name, Aim aim, int note, bool rare, bool louche, string text, string scene, params Fx[] fx)
        {
            var f = new Fiole { Id = id, Name = name, Aim = aim, Note = note, Rare = rare, Louche = louche, Text = text, Scene = scene };
            f.Effects.AddRange(fx);
            f.Ghost = new ArcanaCard { Id = "fiole_" + id, ClassId = "", Name = name, Cost = 0, Kind = CardKind.Parade, Rarity = Rarity.Jeton, Aim = aim, Text = text, Vfx = "fiole" };
            f.Ghost.Effects.AddRange(fx);
            c.Fioles[id] = f;
        }

        public static void Build(ArcanaCatalog c)
        {
            const Aim Bu = Aim.Ally, Lance = Aim.Enemy, Rien = Aim.None;
            // --- Ordinaires ---
            Add(c, "eau_benite", "L'Eau Bénite Tiède", Bu, 7, false, false, "Un héros récupère 14 PV.",
                "Un petit flacon en plastique en forme de sainte, le bouchon est sa couronne ; l'eau est un peu trouble.", F(Op.Heal, 14));
            Add(c, "sirop_de_cierge", "Le Sirop de Cierge", Bu, 6, false, false, "Un héros gagne 14 Armure.",
                "Un pot de cire fondue encore tiède, avec une mèche qui flotte dedans comme une paille.", F(Op.Armor, 14));
            Add(c, "vinaigre", "Le Vinaigre des Quatre Voleurs", Lance, 6, false, false, "18 dégâts à un ennemi.",
                "Une burette de vinaigre de cantine, avec quatre petites têtes dessinées sur l'étiquette.", new Fx { Op = Op.Damage, Amount = 18, Sel = Sel.Target, Hits = 1, NoUp = true });
            Add(c, "encens_liquide", "L'Encens Liquide", Rien, 6, false, false, "9 dégâts à tous les ennemis.",
                "Un encensoir bouché avec un bouchon de liège ; de la fumée sort quand même par les trous.", new Fx { Op = Op.Damage, Amount = 9, Sel = Sel.AllEnemies, Hits = 1, NoUp = true });
            Add(c, "cafe_de_sacristie", "Le Café de Sacristie", Bu, 7, false, false, "Un héros gagne 2 énergie.",
                "Une tasse ébréchée posée sur un missel ; le café est si noir qu'on ne voit pas le fond.", F(Op.Energy, 2));
            Add(c, "tisane", "La Tisane de la Taupe", Bu, 6, false, false, "Un héros pioche 3 cartes.",
                "Un thermos à carreaux avec une paire de lunettes rondes embuées posée dessus.", F(Op.Draw, 3));
            Add(c, "huile_de_coude", "L'Huile de Coude", Bu, 7, false, false, "Un héros gagne 2 Force pour ce combat.",
                "Une burette d'huile de mécanicien, avec un coude dessiné sur l'étiquette.", F(Op.Force, 2));
            Add(c, "colle_a_hosties", "La Colle à Hosties", Lance, 5, false, false, "Un ennemi est Affaibli pendant 2 tours.",
                "Un pot de colle blanche d'écolier, avec une hostie collée au bout du pinceau.", new Fx { Op = Op.Weak, Amount = 2, Sel = Sel.Target, NoUp = true });
            Add(c, "larmes_de_crocodile", "Les Larmes de Crocodile", Rien, 6, false, false, "Tous les ennemis perdent 4 Force ce tour.",
                "Un compte-gouttes rempli de grosses larmes vertes ; un mouchoir brodé autour du goulot.", new Fx { Op = Op.Sap, Amount = 4, Sel = Sel.AllEnemies, NoUp = true });
            Add(c, "bouillon", "Le Bouillon d'Onze Heures", Lance, 6, false, false, "Pose 7 Brûlures sur un ennemi.",
                "Une soupière fumante avec une louche ; l'horloge peinte dessus marque onze heures.", Mark(Suit.Baton, 7));

            // --- Rares ---
            Add(c, "eau_de_vie", "L'Eau-de-Vie", Bu, 9, true, false, "Relève un héros tombé à 30 % de ses PV. S'il est debout, il récupère 15 % de ses PV.",
                "Une fiole de pharmacie avec une poire dedans, beaucoup trop grosse pour être passée par le goulot.", new Fx { Op = Op.Revive, Amount = 30, Sel = Sel.Target, NoUp = true });
            Add(c, "fond_de_calice", "Le Fond de Calice", Lance, 8, true, false, "Pose 2 de chacune des quatre Marques sur un ennemi : Entaille, Brûlure, Aveu et Gage.",
                "Un calice presque vide ; au fond, quatre couleurs qui ne se mélangent pas.",
                Mark(Suit.Epee, 2), Mark(Suit.Denier, 2), Mark(Suit.Coupe, 2), Mark(Suit.Baton, 2));
            Add(c, "bis_repetita", "Le Bis Repetita", Bu, 8, true, false, "La prochaine carte d'un héros est jouée deux fois.",
                "Deux fioles identiques collées dos à dos, un seul bouchon pour les deux.", F(Op.EchoNext, 1));
            Add(c, "liqueur_des_peres", "La Liqueur des Pères", Rien, 8, true, false, "Chaque héros gagne 8 Armure et pioche 1 carte.",
                "Une bouteille verte en forme de moine ventru ; quatre dés à coudre en guise de verres.", F(Op.Armor, 8, Sel.AllHeroes), F(Op.Draw, 1, Sel.AllHeroes));

            // --- Louches : elles aident et elles abîment ---
            Add(c, "vin_de_messe", "Le Vin de Messe", Bu, 5, false, true, "Un héros gagne 2 énergie et pioche 1 carte. Un Stigmate arrive dans sa main.",
                "Une bouteille sans étiquette, entamée, rebouchée avec un mouchoir ; une trace de lèvres sur le goulot.",
                F(Op.Energy, 2), F(Op.Draw, 1), new Fx { Op = Op.AddCard, CardId = "stigmate", Amount = 1, Sel = Sel.Self, NoUp = true });
            Add(c, "philtre_du_lundi", "Le Philtre du Lundi", Bu, 5, false, true, "Un héros gagne 3 Force pour ce combat et perd 7 PV.",
                "Un flacon gris avec une étiquette « lundi » ; le liquide ne bouge pas quand on le penche.",
                F(Op.Force, 3), F(Op.LoseHp, 7));
            Add(c, "eau_du_bain", "L'Eau du Bain", Rien, 4, false, true, "Chaque héros gagne 10 Armure. Les ennemis gagnent 1 Force pour ce combat.",
                "Une bassine d'eau savonneuse ; un petit canard à auréole flotte dessus.",
                F(Op.Armor, 10, Sel.AllHeroes), new Fx { Op = Op.FoeForce, Amount = 1, Sel = Sel.AllEnemies, NoUp = true });
        }
    }

    public sealed partial class ArcanaCombat
    {
        private bool _fiole;

        public bool CanUseFiole(int heroId, int slot, int targetId = -1)
        {
            HeroUnit h = Hero(heroId);
            if (Over || Announcing || h == null || !h.Alive || h.Ended || h.Jailed > 0) return false;
            if (slot < 0 || slot >= h.Fioles.Count) return false;
            Fiole f = h.Fioles[slot];
            switch (f.Aim)
            {
                case Aim.Enemy: return Foe(targetId)?.Alive ?? false;
                case Aim.Ally:
                    {
                        HeroUnit t = Hero(targetId);
                        return t != null && !t.Cell && (t.Alive || f.Effects.Any(e => e.Op == Op.Revive)) && !(t.Sealed && t != h);
                    }
                default: return true;
            }
        }

        /// Utiliser une fiole pendant son tour : gratuit, public, la fiole disparaît.
        /// Fiole à boire : c'est la cible qui en reçoit tous les effets (soi-même ou un allié).
        public bool UseFiole(int heroId, int slot, int targetId = -1)
        {
            if (!CanUseFiole(heroId, slot, targetId))
            {
                Emit(AEvent.Error, actor: heroId, text: "Fiole inutilisable.", vis: Visibility.Private, forPlayer: heroId);
                return false;
            }
            HeroUnit h = Hero(heroId);
            Fiole f = h.Fioles[slot];
            h.Fioles.RemoveAt(slot);
            FoeUnit tf = f.Aim == Aim.Enemy ? Foe(targetId) : null;
            HeroUnit drinker = f.Aim == Aim.Ally ? Hero(targetId) : h;
            string how = f.Aim == Aim.Enemy ? h.Name + " lance " + f.Name + " sur " + tf.Name + "."
                : drinker != h ? h.Name + " fait boire " + f.Name + " à " + drinker.Name + "."
                : f.Aim == Aim.Ally ? h.Name + " boit " + f.Name + "." : h.Name + " débouche " + f.Name + ".";
            Emit(AEvent.Buffed, actor: h.Id, target: tf?.Id ?? drinker.Id, vfx: f.Louche ? "fiole_louche" : "fiole", text: how);
            FiolesUsed.Add(new KeyValuePair<int, string>(h.Id, f.Id));
            if (f.Louche) LoucheFioleBy.Add(h.Id);

            var inst = new CardInst { Def = f.Ghost, Token = true };
            int counted = 0;
            _fiole = true;
            try
            {
                foreach (Fx fx in f.Effects)
                {
                    if (Over) break;
                    if (fx.Op == Op.Revive) { ReviveBy(drinker, fx.Amount); continue; }
                    Apply(drinker, inst, fx, tf, drinker, null, 0, ref counted);
                }
            }
            finally { _fiole = false; }
            Duel?.Sync();
            CheckEnd();
            if (!Over && !Announcing && !h.Alive && Heroes.Any(q => q.Alive) && Heroes.All(q => q.Ended || !q.Alive)) EndHeroPhase();
            return true;
        }

        private void ReviveBy(HeroUnit t, int percent)
        {
            if (t == null) return;
            if (!t.Alive)
            {
                t.Hp = Math.Max(1, t.MaxHp * percent / 100);
                t.Ended = true;
                Emit(AEvent.Revived, actor: t.Id, target: t.Id, amount: t.Hp, vfx: "resurrection", text: t.Name + " se relève.");
            }
            else Heal(t, Math.Max(1, t.MaxHp * percent / 200));
        }

        /// Qui a utilisé quelle fiole pendant ce combat (public).
        public readonly List<KeyValuePair<int, string>> FiolesUsed = new List<KeyValuePair<int, string>>();
        /// Qui a servi une fiole louche (public : tout le monde l'a vu faire).
        public readonly List<int> LoucheFioleBy = new List<int>();
    }

    public sealed partial class ArcanaRun
    {
        private readonly Dictionary<int, int> _fioleChance = new Dictionary<int, int>();

        public IEnumerable<Fiole> FiolesOf(int player) =>
            Party[player].Fioles.Where(id => Catalog.Fioles.ContainsKey(id)).Select(id => Catalog.Fioles[id]);

        public bool HasFioleRoom(int player) => Party[player].Fioles.Count < Catalog.Balance.FioleSlots;

        /// Donne une fiole à un joueur s'il a de la place.
        public bool AddFiole(int player, string fioleId)
        {
            if (!Catalog.Fioles.ContainsKey(fioleId) || !HasFioleRoom(player)) return false;
            Party[player].Fioles.Add(fioleId);
            return true;
        }

        /// Hors combat : tendre une de ses fioles à un allié (public). Refusé s'il n'a plus de place.
        public bool PassFiole(int from, int slot, int to)
        {
            if (from == to || from < 0 || to < 0 || from >= Party.Count || to >= Party.Count) return false;
            List<string> mine = Party[from].Fioles;
            if (slot < 0 || slot >= mine.Count || !HasFioleRoom(to)) return false;
            Party[to].Fioles.Add(mine[slot]);
            mine.RemoveAt(slot);
            return true;
        }

        /// Hors combat : jeter une fiole pour faire de la place.
        public bool DropFiole(int player, int slot)
        {
            List<string> mine = Party[player].Fioles;
            if (slot < 0 || slot >= mine.Count) return false;
            mine.RemoveAt(slot);
            return true;
        }

        /// Une fiole au hasard : les rares sortent trois fois moins, les louches un peu moins que les ordinaires.
        public Fiole RandomFiole()
        {
            List<Fiole> pool = Catalog.Fioles.Values.OrderBy(f => f.Id, StringComparer.Ordinal).ToList();
            if (pool.Count == 0) return null;
            int Weight(Fiole f) => f.Rare ? 2 : f.Louche ? Catalog.Balance.LoucheFioleWeight : 6;
            int roll = Rng.Next(pool.Sum(Weight));
            foreach (Fiole f in pool) { roll -= Weight(f); if (roll < 0) return f; }
            return pool[pool.Count - 1];
        }

        /// Le Colporteur : ce qu'il a en fioles aujourd'hui (le prix est Balance.FiolePrice, le double pour une rare).
        public List<Fiole> FioleStock(int count)
        {
            var l = new List<Fiole>();
            for (int guard = 0; l.Count < count && guard < 40; guard++)
            {
                Fiole f = RandomFiole();
                if (f != null && !l.Contains(f)) l.Add(f);
            }
            return l;
        }

        public int FiolePrice(Fiole f) => Catalog.Balance.FiolePrice * (f.Rare ? 2 : 1);

        public bool BuyFiole(int player, string fioleId)
        {
            if (!Catalog.Fioles.TryGetValue(fioleId, out Fiole f) || !HasFioleRoom(player)) return false;
            int price = FiolePrice(f);
            if (Party[player].Gold < price) return false;
            Party[player].Gold -= price;
            Party[player].Fioles.Add(fioleId);
            return true;
        }

        /// Après un combat gagné : chaque joueur a une chance de trouver une fiole. La chance monte de dix points
        /// à chaque combat sans fiole, baisse de dix à chaque fiole trouvée. Plus de place : elle va à l'allié
        /// qui en porte le moins (tout le monde le voit), sinon elle est perdue.
        private void FiolesAfterCombat(ArcanaCombat k, CombatReport rep)
        {
            Balance b = Catalog.Balance;
            for (int i = 0; i < Party.Count; i++)
                if (!k.Heroes[i].Cell) Party[i].Fioles = k.Heroes[i].Fioles.Select(f => f.Id).ToList();
            if (b.FioleSlots <= 0) return;
            for (int i = 0; i < Party.Count; i++)
            {
                if (!_fioleChance.TryGetValue(i, out int chance)) chance = b.FioleDropPercent;
                bool found = Rng.Next(100) < chance;
                _fioleChance[i] = Math.Max(b.FioleDropMin, Math.Min(b.FioleDropMax, chance + (found ? -b.FioleDropStep : b.FioleDropStep)));
                if (!found) continue;
                Fiole f = RandomFiole();
                if (f == null) continue;
                int to = i;
                if (!HasFioleRoom(i))
                {
                    to = -1;
                    for (int j = 0; j < Party.Count; j++)
                        if (j != i && HasFioleRoom(j) && (to < 0 || Party[j].Fioles.Count < Party[to].Fioles.Count)) to = j;
                    if (to < 0) continue;
                }
                Party[to].Fioles.Add(f.Id);
                rep.Fioles.Add(new FioleDrop { Player = to, FioleId = f.Id, PassedBy = to == i ? -1 : i });
            }
        }
    }
}
