using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    // La Révélation en duel.
    // Demande de Loïc du 12 décembre : « il faut que le héros qui se révèle et qui va affronter les autres joueurs, le fasse avec son
    // deck, pas celui de Melchisédech ».
    //
    // Le révélé joue donc SES cartes, avec le vrai moteur : rien n'est traduit, tout ce qui est écrit sur une carte arrive.
    // Pour ça, deux combats tournent ensemble :
    //   - Table : les héros loyaux, avec leurs decks, contre le « corps » du révélé (un seul ennemi, Body) ;
    //   - Solo  : le révélé, seul héros, avec son deck, contre une « ombre » de chaque héros loyal (Shades, même ordre que Table.Heroes).
    // Corps et ombres ne font rien d'eux-mêmes : ils portent les PV, l'Armure et les Marques qu'on leur pose. Chaque coup porté à
    // une ombre arrive sur le vrai héros dans l'autre combat, en passant par ses défenses à lui (Armure, Glissant, familier,
    // Piquants, allié qui s'interpose). Les Marques (Entaille, Brûlure, Gage, Aveu) restent sur l'ombre : elles jouent comme sur un ange.
    // La table joue d'abord, puis le révélé, chacun son tour. L'Armure tient jusqu'au début de son propre tour, comme toujours :
    // celle qu'on garde en fin de tour est celle qui encaisse le tour d'en face.
    public sealed class ArcanaDuel
    {
        public const string BodyFoe = "revele", ShadeFoe = "ombre_heros";

        public readonly ArcanaCombat Table, Solo;
        /// Dans Table : le corps du révélé, que la table frappe.
        public FoeUnit Body;
        /// Dans Solo : le révélé, avec son deck.
        public HeroUnit Rogue;
        /// Dans Solo : l'ombre de chaque héros loyal (index = identifiant du héros dans Table).
        public readonly List<FoeUnit> Shades = new List<FoeUnit>();
        /// Vrai : c'est au révélé de jouer ; faux : à la table.
        public bool RogueTurn;
        /// Tours joués par le révélé.
        public int RogueTurns;

        private readonly Dictionary<FoeUnit, int> _seen = new Dictionary<FoeUnit, int>();
        private readonly HashSet<FoeUnit> _dead = new HashSet<FoeUnit>();
        private bool _syncing;
        private long _seq;
        /// Le rang de la prochaine ligne de journal : les deux combats écrivent chacun le leur, ce rang dit dans quel ordre les lire.
        internal long NextSeq() => ++_seq;
        // Ce que chaque camp a envoyé à chaque héros d'en face pendant son tour (avant Armure) : le tour en cours, et le précédent.
        // Les robots s'en servent pour deviner ce qui les attend (ils ne voient pas d'intention).
        private readonly Dictionary<int, int> _toTableNow = new Dictionary<int, int>(), _toTableLast = new Dictionary<int, int>();
        private int _toRogueNow, _toRogueLast;

        public ArcanaDuel(ArcanaCombat table, ArcanaCombat solo) { Table = table; Solo = solo; }

        /// Met le duel en place : le corps (hp PV), les ombres, puis la table commence.
        public void Start(HeroUnit rogue, string bodyName)
        {
            Rogue = rogue;
            Table.Duel = this; Solo.Duel = this;
            // « final » : l'écran garde le décor et la musique qu'il donnait déjà à la Révélation
            Table.Encounter = new Encounter { Id = "final", Name = "La Révélation", Boss = true };
            Solo.Encounter = new Encounter { Id = "final", Name = "La Révélation", Boss = true };
            Body = Table.DuelAddFoe(BodyFoe, bodyName, rogue.Hp, rogue.MaxHp);
            foreach (HeroUnit h in Table.Heroes) Shades.Add(Solo.DuelAddFoe(ShadeFoe, h.Name, h.Hp, h.MaxHp));
            Pull(false);
            Table.DuelPrepare(); Solo.DuelPrepare();
            RogueTurn = false;
            Table.DuelRound();
            Sync();
        }

        public ArcanaCombat Other(ArcanaCombat k) => k == Table ? Solo : Table;
        /// Ce combat attend que l'autre camp ait fini son tour.
        public bool Waiting(ArcanaCombat k) => k == Solo ? !RogueTurn : RogueTurn;
        public bool Over => Table.Over || Solo.Over;

        /// Le vrai héros derrière une ombre (ou derrière le corps).
        public HeroUnit RealOf(ArcanaCombat k, FoeUnit proxy)
        {
            if (k == Table) return proxy == Body ? Rogue : null;
            int i = Shades.IndexOf(proxy);
            return i >= 0 ? Table.Hero(i) : null;
        }

        /// L'ombre d'un héros dans le combat d'en face (celle qui « frappe » quand il joue une Attaque).
        public FoeUnit ShadowOf(ArcanaCombat k, HeroUnit h) => k == Solo ? Body : h.Id >= 0 && h.Id < Shades.Count ? Shades[h.Id] : null;

        /// Un coup part d'un combat (from) et arrive sur le vrai héros dans l'autre. v : les dégâts déjà calculés du côté de celui
        /// qui frappe (Force, Entaille, Proie…). Rend les PV réellement perdus ; blocked : ce que l'Armure a paré.
        internal int Strike(ArcanaCombat from, HeroUnit attacker, FoeUnit proxy, int v, out int blocked)
        {
            blocked = 0;
            ArcanaCombat to = Other(from);
            HeroUnit victim = RealOf(from, proxy);
            FoeUnit me = ShadowOf(from, attacker);
            if (victim == null || me == null || !victim.Alive) return 0;
            v = StrikeAmount(from, attacker, v);
            HeroUnit g = to.Guardian(victim);
            if (g == null || !g.Alive) g = victim;
            if (from == Solo) { _toTableNow.TryGetValue(g.Id, out int s); _toTableNow[g.Id] = s + v; } else _toRogueNow += v;
            int hp = g.Hp, armor = g.Armor;
            to.DuelTakeHit(me, g, v);
            blocked = Math.Max(0, armor - g.Armor);
            Pull(false);
            return Math.Max(0, hp - g.Hp);
        }

        /// Les dégâts d'un coup après ce que l'adversaire a posé sur l'ombre de celui qui frappe : Sapé, Affaibli (et la Force que
        /// « Le Ciel s'impatiente » lui donne). Le même calcul écrit le chiffre sur ses cartes (ArcanaLive.cs).
        internal int StrikeAmount(ArcanaCombat from, HeroUnit attacker, int v)
        {
            FoeUnit me = ShadowOf(from, attacker);
            if (me == null) return v;
            v = Math.Max(0, v + me.Force - me.Sap);
            if (me.Weak > 0) v = v * (100 - from.B.WeakPercent) / 100;
            return from == Solo ? v * from.B.DuelDamagePercent / 100 : v;
        }

        /// Des PV perdus sans coup (Brûlure, Piquants, saignée) : ils passent tels quels sur le vrai héros, l'Armure n'arrête rien.
        internal void Bleed(ArcanaCombat from, FoeUnit proxy, int n, string why)
        {
            HeroUnit victim = RealOf(from, proxy);
            if (victim == null || !victim.Alive || n <= 0) return;
            if (from == Solo) n = Math.Max(1, n * from.B.DuelDamagePercent / 100);
            Other(from).DuelLose(victim, n, why);
            Pull(false);
        }

        /// Remet les deux combats d'accord : ce qui est arrivé à une ombre sans passer par un coup (saisie, gobée) retombe sur le vrai
        /// héros, puis chaque ombre reprend les PV et l'Armure du vrai. Annonce les chutes, et la fin du duel.
        public void Sync()
        {
            if (_syncing) return;
            _syncing = true;
            try
            {
                Push(Table, Body);
                foreach (FoeUnit s in Shades) Push(Solo, s);
                Pull(true);
                Table.DuelCheckEnd(); Solo.DuelCheckEnd();
                if (Table.Over && !Solo.Over) Solo.DuelClose(!Table.Won);
                else if (Solo.Over && !Table.Over) Table.DuelClose(!Solo.Won);
            }
            finally { _syncing = false; }
        }

        private void Push(ArcanaCombat k, FoeUnit proxy)
        {
            HeroUnit real = RealOf(k, proxy);
            if (real == null || !_seen.TryGetValue(proxy, out int last) || proxy.Hp == last) return;
            ArcanaCombat to = Other(k);
            if (proxy.Hp < last) { if (real.Alive) to.DuelLose(real, proxy.Hp <= 0 ? real.Hp : Math.Min(real.Hp, last - proxy.Hp), proxy.Hp <= 0 ? "saisi" : "blessure", proxy.Hp <= 0); }
            else if (real.Alive) real.Hp = Math.Min(real.MaxHp, real.Hp + (proxy.Hp - last));
        }

        private void Pull(bool announce)
        {
            PullOne(Table, Body, Rogue, announce);
            for (int i = 0; i < Shades.Count; i++) PullOne(Solo, Shades[i], Table.Hero(i), announce);
        }

        private void PullOne(ArcanaCombat k, FoeUnit proxy, HeroUnit real, bool announce)
        {
            if (proxy == null || real == null) return;
            proxy.Hp = Math.Max(0, real.Hp); proxy.MaxHp = real.MaxHp; proxy.Armor = real.Armor;
            _seen[proxy] = proxy.Hp;
            if (proxy.Alive) _dead.Remove(proxy);
            else if (announce) k.DuelFoeDied(proxy);
        }

        /// Une ombre tombe : vrai la première fois seulement (ce que sa chute déclenche n'arrive qu'une fois).
        internal bool FirstDeath(FoeUnit proxy) => _dead.Add(proxy);

        /// Un camp a fini son tour : l'autre joue.
        internal void EndOfTurn(ArcanaCombat from)
        {
            Sync();
            if (Over) return;
            if (from == Solo)
            {
                RogueTurns++;
                _toTableLast.Clear();
                foreach (KeyValuePair<int, int> kv in _toTableNow) _toTableLast[kv.Key] = kv.Value;
                _toTableNow.Clear();
            }
            else { _toRogueLast = _toRogueNow; _toRogueNow = 0; }
            ArcanaCombat next = Other(from);
            RogueTurn = next == Solo;
            from.Emit(AEvent.MonsterTurn, vfx: "duel", text: from == Table ? Body.Name + " joue son tour." : "La table joue son tour.");
            next.DuelRound();
            Sync();
        }

        /// Ce qu'un robot doit attendre du tour d'en face (il ne voit aucune intention) : ce que ce héros a reçu au dernier tour,
        /// ou sa part de ce que l'autre camp a envoyé en tout, le plus grand des deux. Avant le premier tour du révélé : DuelGuess.
        public int Expected(ArcanaCombat k, HeroUnit h)
        {
            if (k == Solo) return _toRogueLast;
            if (RogueTurns == 0) return k.B.DuelGuess;
            int alive = Math.Max(1, k.AliveHeroes.Count());
            _toTableLast.TryGetValue(h.Id, out int mine);
            return Math.Max(mine, _toTableLast.Values.Sum() / alive);
        }

        /// Ce que l'écran montre au-dessus du corps (vu par la table) ou d'une ombre (vue par le révélé). En face, c'est un joueur :
        /// aucun coup n'est annoncé. Celui qui lit les intentions cachées (Œil de Nuit, le Fez) voit la prochaine main du révélé.
        public IntentView IntentFor(ArcanaCombat k, FoeUnit proxy, bool sees)
        {
            bool theirs = Waiting(k);
            if (k == Table && sees)
            {
                List<string> next = NextHandNames();
                string list = next.Count > 0 ? string.Join(", ", next) : "rien encore";
                return new IntentView
                {
                    Kind = "Wait", Target = -1, Text = "Sa prochaine main : " + list, Title = "Sa prochaine main",
                    Help = ArcanaCombat.Tidy("Toi seul le vois : les cartes que " + Rogue.Name + " aura en main à son prochain tour. " + list + "."), Picto = "oeil"
                };
            }
            string who = k == Table ? Rogue.Name : proxy.Name;
            string help = k == Table
                ? who + " joue son propre deck, après vous : rien n'annonce ses coups. Gardez donc de l'Armure en fin de tour."
                : who + " joue son propre deck, après toi : rien n'annonce ses coups. Garde de l'Armure en fin de tour.";
            return new IntentView { Hidden = true, Kind = "Inconnue", Target = -1, Text = "?", Title = theirs ? "Il joue son tour" : "Il jouera après", Help = ArcanaCombat.Tidy(help) };
        }

        /// La prochaine main du révélé, telle que le Hibou la voit (Œil de Nuit) : ses cartes gardées, puis le dessus de sa pioche.
        public List<string> NextHandNames() => Solo.DuelNextHand(Rogue).Select(c => c.Label).ToList();
    }

    public sealed partial class ArcanaCombat
    {
        /// Non nul pendant une Révélation : ce combat est l'une des deux moitiés d'un duel (ArcanaDuel).
        public ArcanaDuel Duel;

        internal FoeUnit DuelAddFoe(string defId, string name, int hp, int maxHp)
        {
            var f = new FoeUnit { Id = FoeIdBase + Foes.Count, Name = name, Def = Catalog.Foes[defId], Hp = Math.Max(1, hp), MaxHp = Math.Max(1, maxHp) };
            Foes.Add(f);
            return f;
        }

        internal void DuelPrepare()
        {
            PrepareHeroes();
            Emit(AEvent.CombatStarted, text: Encounter.Name);
        }

        /// Le tour de ce camp commence (le premier, ou le suivant : les Marques qu'il a posées s'usent d'abord, comme après le tour des anges).
        internal void DuelRound()
        {
            if (Over) return;
            if (Round > 0) AfterMonsters(); else BeginRound();
        }

        internal void DuelTakeHit(FoeUnit by, HeroUnit t, int amount) => HitHero(by, t, amount);

        internal void DuelLose(HeroUnit h, int n, string why, bool kill = false)
        {
            if (kill && h.Alive) { HeroHpLost += h.Hp; h.Hp = 0; Emit(AEvent.Damaged, target: h.Id, amount: n, vfx: "stigmate", text: h.Name + " est " + why + "."); Down(h); return; }
            LoseHp(h, n, why);
        }

        internal void DuelFoeDied(FoeUnit f) { if (!f.Alive) OnFoeDeath(f); }
        internal void DuelCheckEnd() => CheckEnd();
        internal void DuelClose(bool won)
        {
            if (Over) return;
            Over = true; Won = won;
            Emit(won ? AEvent.Victory : AEvent.Defeat, vfx: won ? "victoire" : "defaite", text: won ? "Victoire." : "Défaite.");
        }

        internal IEnumerable<CardInst> DuelNextHand(HeroUnit h) => NextHand(h);

        /// La Révélation en duel : ce que l'adversaire a posé sur l'ombre (ou le corps) de ce héros, dans le combat d'en face, se lit
        /// sur lui : Entaille, Brûlure, Gage, Aveu, Affaibli, Sapé, Tenu… La Force que « Le Ciel s'impatiente » donne est comptée à part
        /// (DuelForce), avec la sienne.
        private void DuelStatuses(HeroUnit h, List<StatusView> l)
        {
            FoeUnit me = Duel?.ShadowOf(this, h);
            if (me == null || !me.Alive) return;
            foreach (StatusView s in Duel.Other(this).StatusesOf(me))
                if (s.Id != "force") l.Add(s);
        }

        /// La Force de son ombre (« Le Ciel s'impatiente » vaut aussi pour un duel) : elle s'ajoute à chacun de ses coups.
        private int DuelForce(HeroUnit h) => Duel?.ShadowOf(this, h)?.Force ?? 0;
    }
}
