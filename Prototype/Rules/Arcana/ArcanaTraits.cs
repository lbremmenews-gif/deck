using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// La règle propre à un ange. Une seule par ange, toujours écrite sur sa fiche (Foe.RuleName, Foe.Rule) :
    /// la table doit pouvoir la lire, en parler, et changer sa façon de jouer. Détail et intentions : Docs/BESTIAIRE.md.
    public enum Trait
    {
        None,
        /// Chaque blessure qu'il inflige (PV, pas Armure) lui donne de la Force.
        Faim,
        /// Tant qu'il vit, les autres anges frappent plus fort.
        Rappel,
        /// S'il n'a pas été frappé du tour, il soigne l'ange le plus blessé.
        NoteTenue,
        /// Son Armure ne tombe jamais d'elle-même et se regarnit à chaque tour.
        Empaille,
        /// Compte à rebours : à zéro, il fauche toute la table. Lui faire très mal dans un tour arrête le compte.
        Fauchage,
        /// La table entière ne peut jouer qu'un nombre limité de cartes par tour.
        DouzeYeux,
        /// Tant qu'un œil est ouvert, aucun coup ne dépasse un plafond ; chaque coup ferme un œil.
        MilleYeux,
        /// Frappe le premier héros qui a joué une carte ce tour, plus fort.
        Regard,
        /// Renvoie à son auteur une part du plus gros coup reçu dans le tour.
        Echo,
        /// Un tour sur deux à l'envers : la moitié de chaque coup revient à celui qui frappe. L'autre tour, il prend plus.
        TeteEnBas,
        /// Un tour sur trois, les Attaques ne lui font rien (les Présages, si).
        Phases,
        /// Avant de frapper, ramène l'Armure de tous les héros à celle du moins protégé.
        Taille,
        /// À chaque tour, relève un ange tombé.
        Raccroche,
        /// Un tour les Attaques coûtent 1 de plus, le tour suivant les Parades.
        Etiquette,
        /// S'éprend de celui qui l'a le plus blessé : ne frappe que lui, et lui ne le blesse qu'à moitié.
        Preference,
        /// Quatre faces, une par tour : Lion (pique qui le frappe), Bœuf (grosse Armure), Aigle (les petits coups ratent), Tache (prend plus).
        QuatreFaces,
        /// Le reflet d'un héros : il ne frappe que lui, et seul ce héros le blesse pleinement.
        Reflet,
        /// Au-delà d'un nombre de cartes dans le tour, chaque carte coûte des PV à celui qui la joue.
        Compte,
        /// Tant qu'elle vit, chaque héros a 1 énergie de moins.
        Corde,
        /// Explose en mourant : sur toute la table et sur les autres anges.
        Braise,
        /// La première carte que la table joue à chaque tour est rayée (épuisée).
        Rature,
        /// Tant que trois héros différents ne l'ont pas frappé ce tour, les coups ne lui font presque rien.
        Formulaire,
        /// Dort tant qu'on ne le touche pas. Réveillé, il frappe très fort.
        Sommeil,
        /// Frappe plus fort pour chaque carte épuisée par la table.
        Registre,
        /// En fin de tour : écart entre le héros qui a joué le plus de cartes et celui qui en a joué le moins, payé par tous.
        Balance,
        /// En fin de tour, gagne la moitié de l'Armure du héros le mieux protégé. Son Armure ne tombe pas.
        Politesse,
        /// Tant qu'il vit, toutes les intentions des anges sont cachées (sauf au Hibou).
        Blanc,
        /// Grossit à chaque Voix sans auteur.
        Tablee,
        /// La Main de Dieu : elle frappe une fois par doigt levé ; chaque cinquième de ses PV perdu replie un doigt ; au dernier, le poing.
        CinqDoigts
    }

    /// Points d'accroche pour les comportements propres à chaque ange (fil des monstres).
    /// Le moteur des cartes appelle ces méthodes aux bons moments.
    /// Règle de partage : ce fichier, ArcanaBestiary.cs, et dans les autres fichiers MonsterTurn / DoMove / HitHero /
    /// SetIntents / MoveText / AddFoe sont au fil des monstres. Resolve / Apply / HitFoe et les cartes sont au fil du combat.
    public sealed partial class ArcanaCombat
    {
        /// Cartes jouées par toute la table depuis le début du tour.
        public int CardsThisRound;
        /// Le premier héros à avoir joué une carte ce tour (-1 : personne encore).
        public int FirstPlayer = -1;
        /// Le héros sous le projecteur : ce tour, il prend tous les coups moitié plus fort.
        public int SpotHero = -1;
        private int _spotNext = -1;
        private readonly List<KeyValuePair<HeroUnit, CardInst>> _struck = new List<KeyValuePair<HeroUnit, CardInst>>();
        private readonly HashSet<CardInst> _emberDone = new HashSet<CardInst>();
        private readonly Dictionary<CardInst, int> _tax = new Dictionary<CardInst, int>();

        public const string EmberCard = "braise_ardente";

        private static bool Is(FoeUnit f, Trait t) => f.Def.Trait == t;
        private IEnumerable<FoeUnit> With(Trait t) => Foes.Where(f => f.Alive && f.Def.Trait == t);
        private bool Any(Trait t) => Foes.Any(f => f.Alive && f.Def.Trait == t);
        private int HeroCount => Math.Max(1, AliveHeroes.Count());

        /// Les intentions de cet ange sont-elles cachées à la table ?
        public bool IsHidden(FoeUnit f) => f.Def.HiddenIntent || Any(Trait.Blanc);

        /// Plafond de cartes de la table pour ce tour (0 : pas de plafond).
        public int CardCap
        {
            get { FoeUnit o = With(Trait.DouzeYeux).FirstOrDefault(); return o == null ? 0 : o.Def.TraitValue * HeroCount; }
        }

        // ---------- Mise en place ----------

        /// Appelé par AddFoe : l'ange arrive avec sa règle.
        private void TraitInit(FoeUnit f)
        {
            Foe d = f.Def;
            f.HpAtRoundStart = f.Hp;
            switch (d.Trait)
            {
                case Trait.Empaille: f.Armor += d.TraitValue; break;
                case Trait.MilleYeux: f.Counter = EyeCount; break;
                case Trait.Fauchage: f.Counter = 3; break;
                case Trait.CinqDoigts: f.Counter = 5; f.Mode = -1; break;
                case Trait.Reflet:
                    {
                        HeroUnit free = AliveHeroes.OrderBy(h => Foes.Count(o => o != f && o.Alive && Is(o, Trait.Reflet) && o.Bound == h.Id)).ThenBy(h => h.Id).FirstOrDefault();
                        f.Bound = free?.Id ?? -1;
                        if (free != null) f.Name = free.Name.StartsWith("Le ") ? "Le Reflet du " + free.Name.Substring(3) : "Le Reflet de " + free.Name;
                        break;
                    }
            }
        }

        private int EyeCount => 1 + HeroCount;

        // ---------- La Main de Dieu ----------

        /// Ses cinq doigts, dans l'ordre où elle les joue. Chacun a son coup : c'est le schéma de l'ange, dans le même ordre.
        public static readonly string[] FingerNames = { "le Pouce", "l'Index", "le Majeur", "l'Annulaire", "l'Auriculaire" };
        private static readonly string[] FingerKeys = { "pouce", "index", "majeur", "annulaire", "auriculaire" };

        /// Doigts encore levés : cinq au départ, un de moins à chaque cinquième de ses PV perdu, en partant du petit. À 1, c'est le poing.
        /// Un doigt replié ne se relève pas, même si la Main est soignée : on ne dépasse jamais le compte déjà atteint.
        public int Fingers(FoeUnit f) => Math.Max(1, Math.Min(f.Counter > 0 ? f.Counter : 5, 5 - (f.MaxHp - f.Hp) * 5 / Math.Max(1, f.MaxHp)));

        /// Le doigt qui joue ce tour : 0 pouce, 1 index, 2 majeur, 3 annulaire, 4 auriculaire, 5 le poing.
        /// -1 : ce n'est pas la Main, ou son coup vient d'être annulé.
        public int Finger(FoeUnit f) => !Is(f, Trait.CinqDoigts) || !f.Alive || f.Flinch ? -1 : Fingers(f) <= 1 ? 5 : Math.Max(0, f.Mode);

        /// Les héros debout et libres (pas enfermés par l'Index).
        public IEnumerable<HeroUnit> FreeHeroes => AliveHeroes.Where(h => h.Jailed == 0);

        /// Ce qu'il faut infliger à la Main pour qu'elle lâche celui qu'elle enferme.
        public int CageSize(FoeUnit f) => Math.Max(1, f.MaxHp * B.CagePercent / 100);

        /// Qui ce doigt vise : le Pouce le héros le plus solide, l'Auriculaire le plus fragile, l'Index un autre que la dernière fois.
        private HeroUnit FingerTarget(FoeUnit f, int finger)
        {
            List<HeroUnit> free = FreeHeroes.ToList();
            switch (finger)
            {
                case 0: return free.OrderByDescending(h => h.Hp).ThenBy(h => h.Id).FirstOrDefault();
                case 1: return free.Where(h => h.Id != f.Bound).OrderBy(_ => Rng.Next(1000)).FirstOrDefault() ?? free.FirstOrDefault();
                case 4: return free.OrderBy(h => h.Hp).ThenBy(h => h.Id).FirstOrDefault();
                default: return null;
            }
        }

        /// Début de tour : la Main passe au doigt levé suivant et choisit qui il vise.
        private void PlanFinger(FoeUnit f)
        {
            if (!Is(f, Trait.CinqDoigts) || !f.Alive) return;
            f.Flinch = false;
            int n = Fingers(f);
            f.Mode = f.Mode + 1 < n ? f.Mode + 1 : 0;
            f.IntentTarget = n > 1 ? (FingerTarget(f, f.Mode)?.Id ?? -1) : -1;
            RefreshFingers(f);
        }

        /// Refait l'intention de la Main d'après ses doigts : on la voit changer dès qu'un doigt se replie.
        /// Replier le doigt qui allait jouer annule son coup.
        private void RefreshFingers(FoeUnit f)
        {
            if (!Is(f, Trait.CinqDoigts) || !f.Alive) return;
            int n = Fingers(f);
            while (f.Counter > n)
            {
                f.Counter--;
                int folded = f.Counter;
                bool cancel = f.Shape != null && !_foesActing && !f.Flinch && f.Mode == folded;
                if (cancel) f.Flinch = true;
                Emit(AEvent.Weakened, target: f.Id, amount: f.Counter, vfx: f.Counter > 1 ? "doigt_replie" : "poing",
                    text: f.Name + " replie " + FingerNames[folded] + (f.Counter > 1 ? "" : " et ferme le poing") + "." + (cancel ? " Son coup est annulé." : ""));
                if (folded == 1) ReleaseAll("L'Index se replie : {0} est libre.");
            }
            if (f.Shape == null) return;
            if (f.Flinch) { f.Intent = Asleep; f.IntentTarget = -1; return; }
            if (n <= 1) { f.Intent = new Move { Op = MoveOp.AttackAll, Amount = f.Def.TraitValue, Hits = 1 }; f.IntentTarget = -1; return; }
            int k = Math.Max(0, Math.Min(f.Mode, n - 1));
            Move m = f.Def.Pattern[k];
            bool aimed = m.Op == MoveOp.Attack || m.Op == MoveOp.Point;
            if (aimed)
            {
                HeroUnit t = Hero(f.IntentTarget);
                if (t == null || !t.Alive || t.Jailed > 0) t = FingerTarget(f, k);
                f.IntentTarget = t?.Id ?? -1;
                // L'Index n'enferme pas le dernier héros libre : il le pique.
                if (m.Op == MoveOp.Point && FreeHeroes.Count() < 2) m = new Move { Op = MoveOp.Attack, Amount = f.Def.Pattern[4].Amount, Hits = 1 };
            }
            else f.IntentTarget = -1;
            f.Intent = m;
        }

        /// La Main s'apprête-t-elle à frapper ce héros seul (Pouce, Auriculaire) ? Ses alliés peuvent le couvrir.
        public bool IsShown(HeroUnit t) => t != null && FreeHeroes.Count() > 1
            && Foes.Any(f => f.Alive && Is(f, Trait.CinqDoigts) && !f.Flinch && f.Intent != null && f.Intent.Op == MoveOp.Attack && f.IntentTarget == t.Id);

        /// Pour l'enquête : ce qu'un héros donne (Armure, soin, Garde) à l'allié que la Main va frapper seul.
        private void Cover(HeroUnit by, HeroUnit t, int n)
        {
            if (by != null && t != null && by != t && n > 0 && IsShown(t)) by.ShownCover += n;
        }

        /// Chaque dégât infligé à la Main desserre sa prise sur le héros enfermé.
        private void CageDamage(HeroUnit by, FoeUnit f, int dealt)
        {
            if (!Is(f, Trait.CinqDoigts) || f.Cage <= 0 || dealt <= 0) return;
            if (!Heroes.Any(h => h.Alive && h.Jailed > 0)) { f.Cage = 0; return; }
            if (by != null && by.Jailed == 0) by.JailBreak += Math.Min(dealt, f.Cage);
            f.Cage -= dealt;
            if (f.Cage <= 0) ReleaseAll("La prise cède : {0} est libre, et il peut jouer.");
        }

        private void ReleaseAll(string text)
        {
            foreach (FoeUnit f in Foes) f.Cage = 0;
            foreach (HeroUnit h in Heroes.Where(x => x.Jailed > 0).ToList())
            {
                h.Jailed = 0;
                if (h.Alive) Emit(AEvent.Buffed, target: h.Id, vfx: "libere", text: string.Format(text, h.Name));
            }
        }

        /// Après le coup d'un ange.
        private void TraitAfterMove(FoeUnit f, Move m)
        {
            // L'Annulaire : l'anneau la protège et la renforce.
            if (Is(f, Trait.CinqDoigts) && m != null && m.Op == MoveOp.Armor && f.Alive)
            {
                f.Force += 1;
                Emit(AEvent.Buffed, target: f.Id, amount: 1, vfx: "force", text: f.Name + " se renforce (+1).");
            }
        }

        // ---------- Début de tour ----------

        /// L'Armure que sa règle rend à un ange au début d'un tour : sans phrase (sa règle le dit déjà), mais l'écran la voit arriver.
        private void QuietArmor(FoeUnit f, int n)
        {
            if (n <= 0) return;
            f.Armor += n;
            Emit(AEvent.ArmorGained, target: f.Id, amount: n, vfx: "armure");
        }

        /// Appelé au début de SetIntents : postures du tour, compteurs remis à zéro.
        private void TraitRoundSetup()
        {
            CardsThisRound = 0; FirstPlayer = -1;
            foreach (FoeUnit f in AliveFoes)
            {
                switch (f.Def.Trait)
                {
                    case Trait.MilleYeux: f.Counter = EyeCount; break;
                    case Trait.Empaille: QuietArmor(f, Math.Min(f.Def.TraitValue, f.Armor + f.Def.TraitValue / 3) - f.Armor); break;
                    case Trait.TeteEnBas: f.Mode = Round % 2 == 0 ? 1 : 0; break;
                    case Trait.Phases: f.Mode = Round % 3 == 0 ? 1 : 0; break;
                    case Trait.Etiquette: f.Mode = Round % 2; break;
                    case Trait.QuatreFaces:
                        f.Mode = (Round - 1) % 4;
                        if (f.Mode == 1) QuietArmor(f, f.Def.TraitValue * (Encounter?.HpPercent ?? 100) / 100 * B.HpByPlayers[Math.Max(1, Math.Min(4, Heroes.Count))] / 100);
                        break;
                    case Trait.Preference:
                        {
                            HeroUnit top = AliveHeroes.OrderByDescending(h => f.DamageBy.TryGetValue(h.Id, out int v) ? v : 0).ThenBy(_ => Rng.Next(1000)).FirstOrDefault();
                            HeroUnit cur = Hero(f.Bound);
                            if (cur == null || !cur.Alive || (top != null && f.DamageBy.Count > 0)) f.Bound = top?.Id ?? -1;
                            break;
                        }
                    case Trait.Reflet:
                        if (f.Bound >= 0 && !(Hero(f.Bound)?.Alive ?? false)) f.Bound = -1;
                        break;
                }
                f.HitThisRound = false; f.BigHit = 0; f.BigHitBy = -1; f.DamageBy.Clear(); f.HpAtRoundStart = f.Hp;
            }
        }

        /// Début de tour, après le choix des intentions et la pioche des héros.
        private void TraitOnRoundStart()
        {
            if (Any(Trait.Corde))
            {
                foreach (HeroUnit h in AliveHeroes) h.Energy = Math.Max(0, h.Energy - 1);
                Emit(AEvent.Cursed, actor: With(Trait.Corde).First().Id, amount: 1, vfx: "corde", text: "Une corde manque : chaque héros a 1 énergie de moins.");
            }
            foreach (HeroUnit h in AliveHeroes)
            {
                if (!h.Isolated) continue;
                h.Isolated = false; h.Sealed = true;
                Emit(AEvent.Cursed, target: h.Id, vfx: "ecluse", text: h.Name + " est de l'autre côté de l'écluse : ce tour, ses alliés ne peuvent rien jouer sur lui.");
            }
            foreach (FoeUnit f in AliveFoes)
            {
                string s = TraitState(f);
                if (s != null && (Is(f, Trait.TeteEnBas) || Is(f, Trait.Phases) || Is(f, Trait.QuatreFaces) || Is(f, Trait.Etiquette) || Is(f, Trait.Preference)))
                    Emit(AEvent.Buffed, actor: f.Id, target: f.Bound, amount: f.Mode, vfx: "posture_" + f.Def.Trait.ToString().ToLowerInvariant(), text: f.Name + " : " + s);
            }
            if (SpotHero >= 0 && (Hero(SpotHero)?.Alive ?? false))
                Emit(AEvent.Cursed, target: SpotHero, vfx: "projecteur", text: Hero(SpotHero).Name + " est sous le projecteur : ce tour, il prend tous les coups moitié plus fort.");
        }

        /// Ce que la table lit sous le nom de l'ange : l'état de sa règle ce tour. Null : rien à dire.
        public string TraitState(FoeUnit f)
        {
            if (!f.Alive) return null;
            switch (f.Def.Trait)
            {
                case Trait.MilleYeux: return f.Counter > 0 ? "Yeux ouverts : " + f.Counter : "Tous ses yeux sont fermés";
                case Trait.Fauchage: return "Fauche dans " + f.Counter + " tour" + (f.Counter > 1 ? "s" : "");
                case Trait.DouzeYeux: return "Cartes de la table : " + CardsThisRound + " / " + CardCap;
                case Trait.TeteEnBas: return f.Mode == 1 ? "À l'envers : la moitié de chaque coup vous revient" : "À l'endroit : il prend moitié plus";
                case Trait.Phases: return f.Mode == 1 ? "Lune noire : les Attaques ne lui font rien" : (Round % 3 == 2 ? "Pleine lune (lune noire au prochain tour)" : "Pleine lune");
                case Trait.Etiquette: return f.Mode == 1 ? "Les Attaques coûtent 1 de plus" : "Les Parades coûtent 1 de plus";
                case Trait.QuatreFaces:
                    switch (f.Mode)
                    {
                        case 0: return "Face du Lion : il blesse celui qui le frappe";
                        case 1: return "Face du Bœuf : il s'est cuirassé";
                        case 2: return "Face de l'Aigle : les coups de moins de " + f.Def.TraitValue / 4 + " ne l'atteignent pas";
                        default: return "La Tache : il prend moitié plus";
                    }
                case Trait.Preference: return f.Bound >= 0 ? "Son préféré : " + Hero(f.Bound).Name : null;
                case Trait.Reflet: return f.Bound >= 0 ? "Seul " + Hero(f.Bound).Name + " le blesse pleinement" : "Il n'a plus de modèle";
                case Trait.Sommeil: return f.Awake ? "Réveillé" : "Dort";
                case Trait.Formulaire: { int need = Math.Min(f.Def.TraitValue, HeroCount); return f.HitBy.Count >= need ? "Dossier complet" : "Signatures : " + f.HitBy.Count + " / " + need; }
                case Trait.Registre: return "Cartes épuisées par la table : " + ExhaustedByAnyone;
                case Trait.CinqDoigts:
                    {
                        int n = Fingers(f), k = Finger(f);
                        HeroUnit j = Heroes.FirstOrDefault(h => h.Alive && h.Jailed > 0);
                        return (n > 1 ? "Doigts levés : " + n : "Poing fermé") + (k >= 0 && k < 5 ? ". Ce tour : " + FingerNames[k] : "")
                            + (j != null ? ". " + j.Name + " est enfermé : encore " + f.Cage + " dégâts pour le libérer (" + j.Jailed + " tour" + (j.Jailed > 1 ? "s" : "") + " au plus)" : "");
                    }
                default: return null;
            }
        }

        // ---------- Cartes des héros ----------

        /// Faux : cette carte ne peut pas être jouée maintenant.
        private bool TraitAllowsPlay(HeroUnit h, CardInst c, FoeUnit target)
        {
            int cap = CardCap;
            return cap == 0 || CardsThisRound < cap;
        }

        /// Ce qu'un ange ajoute au coût d'une carte (étiquette du Piquet, tampon « REFUSÉ »).
        private int TraitCostDelta(HeroUnit h, CardInst c)
        {
            int d = _tax.TryGetValue(c, out int t) ? t : 0;
            foreach (FoeUnit f in With(Trait.Etiquette))
                if ((f.Mode == 1 && c.Def.Kind == CardKind.Attaque) || (f.Mode == 0 && c.Def.Kind == CardKind.Parade)) { d++; break; }
            return d;
        }

        /// Un héros vient de jouer une carte (avant ses effets).
        private void TraitOnCardPlayed(HeroUnit h, CardInst c, FoeUnit target)
        {
            CardsThisRound++;
            if (c.Def.Id == EmberCard) _emberDone.Add(c);
            if (FirstPlayer < 0)
            {
                FirstPlayer = h.Id;
                FoeUnit d = With(Trait.Regard).FirstOrDefault();
                if (d != null) Emit(AEvent.Cursed, actor: d.Id, target: h.Id, vfx: "regard", text: h.Name + " a bougé le premier : les Deltas le regardent.");
            }
            int scribes = With(Trait.Rature).Count();
            if (scribes > 0 && CardsThisRound <= scribes && c.Def.Kind != CardKind.Pouvoir && !c.Def.Exhaust && !c.Token)
            {
                _struck.Add(new KeyValuePair<HeroUnit, CardInst>(h, c));
                Emit(AEvent.Cursed, actor: With(Trait.Rature).First().Id, target: h.Id, card: c.Def.Id, vfx: "rature", text: "Le Greffier raye " + c.Label + " : elle ne reviendra pas de ce combat.");
            }
            foreach (FoeUnit g in With(Trait.Compte).ToList())
            {
                if (h.CardsPlayed <= g.Def.TraitValue || !h.Alive) break;
                LoseHp(h, 1, "la Vigie compte");
            }
            int cap = CardCap;
            if (cap > 0 && CardsThisRound == cap)
                Emit(AEvent.Cursed, actor: With(Trait.DouzeYeux).First().Id, amount: cap, vfx: "douze_yeux", text: "La roue a fait son tour : plus personne ne peut jouer de carte ce tour.");
        }

        // ---------- Coups reçus par les anges ----------

        /// Les dégâts qu'un ange va subir d'un héros, avant son Armure. Renvoie les dégâts modifiés.
        private int TraitOnFoeHit(HeroUnit h, FoeUnit f, int damage, bool attack)
        {
            if (!attack || damage <= 0) return damage;
            Foe d = f.Def;
            switch (d.Trait)
            {
                case Trait.MilleYeux:
                    if (f.Counter <= 0) return damage;
                    f.Counter--;
                    Emit(AEvent.Weakened, actor: h.Id, target: f.Id, amount: f.Counter, vfx: "oeil_ferme", text: f.Counter > 0 ? "Un œil de " + f.Name + " se ferme. Il en reste " + f.Counter + "." : "Le dernier œil de " + f.Name + " se ferme : frappez.");
                    return Math.Min(damage, d.TraitValue);
                case Trait.TeteEnBas:
                    {
                        int back = f.Mode == 1 ? damage / 2 : 0, left = RuledHit(h, f, damage);
                        if (back > 0) LoseHp(h, back, "Le Pendu, à l'envers");
                        return left;
                    }
                case Trait.QuatreFaces:
                    if (f.Mode == 0) LoseHp(h, 2, "la face du Lion");
                    return RuledHit(h, f, damage);
                default: return RuledHit(h, f, damage);
            }
        }

        /// Ce qu'il reste d'une Attaque de ce héros après la règle de l'ange, sans rien déclencher : la carte qui vise l'ange l'écrit d'avance.
        private int RuledHit(HeroUnit h, FoeUnit f, int damage)
        {
            if (damage <= 0) return damage;
            Foe d = f.Def;
            switch (d.Trait)
            {
                case Trait.MilleYeux: return f.Counter > 0 ? Math.Min(damage, d.TraitValue) : damage;
                case Trait.TeteEnBas: return f.Mode == 1 ? damage - damage / 2 : damage * 3 / 2;
                case Trait.Phases: return f.Mode == 1 ? 0 : damage;
                case Trait.QuatreFaces: return f.Mode == 2 && damage < d.TraitValue / 4 ? 0 : f.Mode == 3 ? damage * 3 / 2 : damage;
                case Trait.Reflet: return f.Bound >= 0 && h.Id != f.Bound ? damage / 2 : damage;
                case Trait.Preference: return h.Id == f.Bound && AliveHeroes.Count() > 1 ? damage / 2 : damage;
                // celui qui frappe compte parmi ceux qui ont signé
                case Trait.Formulaire: return f.HitBy.Count + (f.HitBy.Contains(h.Id) ? 0 : 1) >= Math.Min(d.TraitValue, HeroCount) ? damage : Math.Min(damage, 2);
                default: return damage;
            }
        }

        /// Après le coup : dégâts réellement perdus.
        private void TraitAfterFoeHit(HeroUnit h, FoeUnit f, int dealt, bool attack)
        {
            if (attack)
            {
                f.HitThisRound = true;
                if (dealt > f.BigHit) { f.BigHit = dealt; f.BigHitBy = h.Id; }
            }
            if (dealt > 0) f.DamageBy[h.Id] = (f.DamageBy.TryGetValue(h.Id, out int v) ? v : 0) + dealt;
            if (!f.Alive || Over) return;
            if (Is(f, Trait.Sommeil) && dealt > 0) Wake(f);
            CageDamage(h, f, dealt);
            RefreshFingers(f);
            CheckSummons(f);
        }

        private void Wake(FoeUnit f)
        {
            if (f.Awake || !f.Alive) return;
            f.Awake = true;
            Emit(AEvent.Cursed, actor: f.Id, vfx: "reveil", text: f.Name + " ouvre l'œil. Il ne fallait pas.");
        }

        private void CheckSummons(FoeUnit f)
        {
            Foe d = f.Def;
            if (d.SummonEveryPercent <= 0 || d.SummonId == null || !f.Alive || Over) return;
            int lost = (f.MaxHp - f.Hp) * 100 / Math.Max(1, f.MaxHp);
            while (f.SummonsDone < (d.SummonOnce ? 1 : 99 / d.SummonEveryPercent) && lost >= d.SummonEveryPercent * (f.SummonsDone + 1))
            {
                f.SummonsDone++;
                Summon(f, d.SummonId, d.SummonCount);
            }
        }

        private void Summon(FoeUnit by, string id, int count)
        {
            for (int i = 0; i < Math.Max(1, count); i++)
            {
                if (AliveFoes.Count() >= 5) break;
                FoeUnit n = AddFoe(id);
                Emit(AEvent.Buffed, actor: by.Id, target: n.Id, vfx: "renfort", text: by.Name + " appelle : " + n.Name + " arrive.");
            }
        }

        /// Un ange vient de frapper un héros : dégâts réellement perdus.
        private void TraitOnHeroHurt(FoeUnit f, HeroUnit t, int dealt)
        {
            if (dealt > 0 && f.Alive && Is(f, Trait.Faim) && !(_fedFoe == f.Id && _fedRound == Round))
            {
                _fedFoe = f.Id; _fedRound = Round;
                f.Force += f.Def.TraitValue;
                Emit(AEvent.Buffed, target: f.Id, amount: f.Def.TraitValue, vfx: "faim", text: f.Name + " a goûté : +" + f.Def.TraitValue + " Force.");
            }
        }

        /// Un ange vient de tomber (après le saut de ses Présages).
        private void TraitOnFoeDeath(FoeUnit f)
        {
            if (Over || !Is(f, Trait.Braise)) return;
            int dmg = FoeHit(f, f.Def.TraitValue);
            Emit(AEvent.Cursed, actor: f.Id, amount: dmg, vfx: "braise", text: f.Name + " éclate : " + dmg + " sur toute la table, et les anges brûlent aussi.");
            foreach (HeroUnit h in AliveHeroes.ToList()) HitHero(f, h, dmg);
            int other = Math.Max(1, f.MaxHp * 2 / 5);
            foreach (FoeUnit o in AliveFoes.Where(o => o != f).ToList()) LoseHp(o, other, "braise", o.Name + " est pris dans la braise : " + other + ".");
        }

        // ---------- Fin du tour des héros ----------

        /// Tous les héros ont fini, avant les Brûlures et le tour des anges.
        private void TraitOnHeroPhaseEnd()
        {
            // L'Index : la Main ne garde pas son prisonnier plus de CageTurns tours.
            foreach (HeroUnit j in Heroes.Where(x => x.Jailed > 0).ToList())
            {
                if (--j.Jailed > 0 && j.Alive) continue;
                j.Jailed = 0;
                foreach (FoeUnit f in Foes) f.Cage = 0;
                if (j.Alive) Emit(AEvent.Buffed, target: j.Id, vfx: "relache", text: "La Main rouvre les doigts : " + j.Name + " retombe sur la table.");
            }
            foreach (KeyValuePair<HeroUnit, CardInst> s in _struck)
            {
                HeroUnit h = s.Key; CardInst c = s.Value;
                if (h.Discard.Remove(c) || h.Draw.Remove(c) || h.Hand.Remove(c)) ExhaustCard(h, c);
            }
            _struck.Clear();

            foreach (HeroUnit h in Heroes)
                foreach (CardInst c in h.Exhausted.Where(c => c.Def.Id == EmberCard && _emberDone.Add(c)).ToList())
                {
                    int burn = c.Def.EndTurnHpLoss > 0 ? c.Def.EndTurnHpLoss : 6;
                    Emit(AEvent.Cursed, target: h.Id, card: EmberCard, amount: burn, vfx: "braise_main", text: h.Name + " a gardé la Braise en main : toute la table perd " + burn + " PV.");
                    foreach (HeroUnit o in AliveHeroes.ToList()) LoseHp(o, burn, "la Braise");
                    if (Over || !AliveHeroes.Any()) return;
                }

            foreach (FoeUnit j in With(Trait.Balance).ToList())
            {
                List<HeroUnit> alive = AliveHeroes.ToList();
                if (alive.Count < 2) break;
                int gap = alive.Max(h => h.CardsPlayed) - alive.Min(h => h.CardsPlayed);
                if (gap <= 0) { Emit(AEvent.Buffed, actor: j.Id, vfx: "balance", text: "La balance est droite. " + j.Name + " n'a rien à redire."); continue; }
                int dmg = gap * j.Def.TraitValue;
                Emit(AEvent.Cursed, actor: j.Id, amount: dmg, vfx: "balance", text: "La balance penche de " + gap + " carte" + (gap > 1 ? "s" : "") + " : " + dmg + " sur chacun.");
                foreach (HeroUnit h in alive) HitHero(j, h, dmg);
            }

            foreach (FoeUnit p in With(Trait.Politesse).ToList())
            {
                int best = AliveHeroes.Select(h => h.Armor).DefaultIfEmpty(0).Max() / 2;
                if (best <= 0) continue;
                p.Armor += best;
                Emit(AEvent.ArmorGained, target: p.Id, amount: best, vfx: "politesse", text: p.Name + " se sert poliment : " + best + " Armure.");
            }
        }

        /// Une Voix sans auteur vient de porter (du possédé ou d'un ange).
        private void TraitOnVoice(ShadowOp op, int targetId)
        {
            foreach (FoeUnit t in With(Trait.Tablee))
            {
                t.Force += t.Def.TraitValue;
                Emit(AEvent.Buffed, target: t.Id, amount: t.Def.TraitValue, vfx: "tablee", text: "Une voix a parlé : " + t.Name + " reprend du pain (+" + t.Def.TraitValue + " Force).");
            }
        }

        // ---------- Tour des anges ----------

        /// Ce que les autres anges ajoutent aux coups de celui-ci (le Clairon, le Livre de la Papesse).
        private int TraitHitBonus(FoeUnit f)
        {
            int b = 0;
            foreach (FoeUnit o in With(Trait.Rappel)) if (o != f) b += o.Def.TraitValue;
            if (Is(f, Trait.Registre)) b += Math.Min(f.Def.TraitValue, ExhaustedByAnyone);
            return b;
        }

        /// Avant que les anges agissent.
        private void TraitBeforeMonsters()
        {
            SpotHero = _spotNext; _spotNext = -1;
            foreach (FoeUnit f in With(Trait.Sommeil)) if (f.Hp < f.MaxHp) Wake(f);
            foreach (FoeUnit f in AliveFoes.ToList()) CheckSummons(f);
            FoeUnit cutter = With(Trait.Taille).FirstOrDefault(f => !f.Stunned);
            if (cutter != null)
            {
                List<HeroUnit> alive = AliveHeroes.ToList();
                int low = alive.Count > 0 ? alive.Min(h => h.Armor) : 0;
                if (alive.Any(h => h.Armor > low))
                {
                    foreach (HeroUnit h in alive.Where(h => h.Armor > low))
                    {
                        Emit(AEvent.ArmorLost, target: h.Id, amount: h.Armor - low, vfx: "vol_armure");
                        h.Armor = low;
                    }
                    Emit(AEvent.Cursed, actor: cutter.Id, amount: low, vfx: "taille", text: cutter.Name + " taille tout à la même hauteur : chacun garde " + low + " Armure.");
                }
            }
        }

        /// Avant le coup d'un ange. Faux : sa règle a pris la place de son coup.
        private bool TraitBeforeMove(FoeUnit f)
        {
            Foe d = f.Def;
            switch (d.Trait)
            {
                case Trait.Sommeil:
                    return f.Awake;
                case Trait.CinqDoigts:
                    {
                        RefreshFingers(f);
                        if (f.Flinch)
                        {
                            Emit(AEvent.Stunned, target: f.Id, vfx: "doigt_secoue", text: f.Name + " secoue ses doigts : elle ne fait rien ce tour.");
                            return false;
                        }
                        int k = Finger(f);
                        if (k >= 0 && k < 5) Emit(AEvent.Buffed, actor: f.Id, target: f.IntentTarget, amount: k, vfx: "doigt_" + FingerKeys[k], text: f.Name + " joue " + FingerNames[k] + ".");
                        return true;
                    }
                case Trait.Echo:
                    {
                        HeroUnit t = Hero(f.BigHitBy);
                        int back = f.BigHit * d.TraitValue / 100;
                        if (t != null && t.Alive && back > 0)
                        {
                            Emit(AEvent.Cursed, actor: f.Id, target: t.Id, amount: back, vfx: "echo", text: f.Name + " répète le plus gros coup du tour : " + back + " pour " + t.Name + ".");
                            HitHero(f, t, back);
                        }
                        return f.Alive;
                    }
                case Trait.NoteTenue:
                    if (!f.HitThisRound)
                    {
                        FoeUnit w = AliveFoes.Where(o => o.Hp < o.MaxHp).OrderBy(o => o.Hp * 100 / o.MaxHp).FirstOrDefault();
                        if (w != null)
                        {
                            int v = Math.Min(d.TraitValue * (Encounter?.HpPercent ?? 100) / 100, w.MaxHp - w.Hp);
                            w.Hp += v;
                            Emit(AEvent.Healed, actor: f.Id, target: w.Id, amount: v, vfx: "note_tenue", text: f.Name + " a tenu sa note : " + w.Name + " récupère " + v + ".");
                        }
                    }
                    return true;
                case Trait.Raccroche:
                    {
                        FoeUnit dead = Foes.LastOrDefault(o => !o.Alive && o != f && !o.Def.Unstoppable && !Is(o, Trait.Raccroche) && !Is(o, Trait.Braise));
                        if (dead != null && AliveFoes.Count() < 5)
                        {
                            dead.Hp = Math.Max(1, dead.MaxHp * d.TraitValue / 100);
                            dead.Force = 0; dead.Stunned = false; dead.Armor = 0;
                            Emit(AEvent.Revived, actor: f.Id, target: dead.Id, amount: dead.Hp, vfx: "raccroche", text: f.Name + " raccroche " + dead.Name + " à sa branche : il revient avec " + dead.Hp + " PV.");
                        }
                        return true;
                    }
                case Trait.Fauchage:
                    {
                        int lost = f.HpAtRoundStart - f.Hp;
                        if (lost * 100 >= f.MaxHp * d.TraitValue)
                        {
                            Emit(AEvent.Weakened, target: f.Id, amount: f.Counter, vfx: "fauche_arret", text: f.Name + " a perdu le fil : son compte ne bouge pas.");
                            return true;
                        }
                        f.Counter--;
                        if (f.Counter > 0) return true;
                        f.Counter = 3;
                        int dmg = FoeHit(f, 24);
                        Emit(AEvent.Cursed, actor: f.Id, amount: dmg, vfx: "fauche", text: f.Name + " fauche : " + dmg + " sur toute la table.");
                        foreach (HeroUnit t in AliveHeroes.ToList()) if (f.Alive) HitHero(f, t, dmg);
                        return false;
                    }
                default: return true;
            }
        }

        /// La cible réelle d'un coup visé, quand une règle la choisit (-1 : pas de règle).
        private int TraitTarget(FoeUnit f)
        {
            if (SpotHero >= 0 && (Hero(SpotHero)?.Alive ?? false)) return SpotHero;
            switch (f.Def.Trait)
            {
                case Trait.Regard: return FirstPlayer >= 0 && (Hero(FirstPlayer)?.Alive ?? false) ? FirstPlayer : -1;
                case Trait.Preference:
                case Trait.Reflet: return f.Bound >= 0 && (Hero(f.Bound)?.Alive ?? false) ? f.Bound : -1;
                default: return -1;
            }
        }

        /// Multiplicateur (en %) d'un coup visé : le Delta frappe plus fort celui qu'il a vu bouger.
        private int TraitAttackPercent(FoeUnit f, HeroUnit t)
        {
            if (t == null) return 100;
            int pct = 100;
            if (Is(f, Trait.Regard) && t.Id == FirstPlayer) pct = pct * f.Def.TraitValue / 100;
            if ((Is(f, Trait.Preference) || Is(f, Trait.Reflet)) && t.Id == f.Bound && AliveHeroes.Count() > 1) pct = pct * 150 / 100;
            if (t.Id == SpotHero) pct = pct * 150 / 100;
            return pct;
        }

        private int _fedFoe = -1, _fedRound = -1;

        /// Les coups propres aux anges. Faux : ce coup n'est pas à nous.
        private bool TraitMove(FoeUnit f, Move m, int targetId)
        {
            HeroUnit t = Hero(targetId);
            if (t == null || !t.Alive) t = AliveHeroes.OrderBy(_ => Rng.Next(1000)).FirstOrDefault();
            switch (m.Op)
            {
                case MoveOp.Wait: return true;
                case MoveOp.Isolate:
                    if (t == null) return true;
                    t.Isolated = true;
                    Emit(AEvent.Cursed, actor: f.Id, target: t.Id, vfx: "ecluse", text: f.Name + " ferme l'écluse devant " + t.Name + " : au prochain tour, il sera seul de son côté.");
                    return true;
                case MoveOp.Spotlight:
                    if (t == null) return true;
                    _spotNext = t.Id;
                    Emit(AEvent.Cursed, actor: f.Id, target: t.Id, vfx: "projecteur", text: f.Name + " braque sa lumière sur " + t.Name + ". Sa main, à la vue de tous : "
                        + (t.Hand.Count + t.Draw.Count == 0 ? "rien" : string.Join(", ", NextHand(t).Select(c => c.Label))) + ".");
                    return true;
                case MoveOp.Stamp:
                    {
                        if (t == null) return true;
                        List<CardInst> pool = t.Draw.Concat(t.Discard).Concat(t.Hand).Where(c => !c.Def.Unplayable && !_tax.ContainsKey(c)).ToList();
                        if (pool.Count == 0) return true;
                        CardInst c = pool.OrderByDescending(x => x.Def.Rarity == Rarity.Depart ? 0 : 1).ThenBy(_ => Rng.Next(1000)).First();
                        _tax[c] = 1;
                        Emit(AEvent.Cursed, actor: f.Id, target: t.Id, card: c.Def.Id, vfx: "tampon", text: f.Name + " tamponne « REFUSÉ » sur " + c.Label + " de " + t.Name + " : elle coûte 1 de plus jusqu'à la fin du combat.");
                        return true;
                    }
                case MoveOp.Erase:
                    {
                        if (t == null) return true;
                        List<CardInst> pool = t.Draw.Concat(t.Discard).Where(c => !c.Def.Unplayable).ToList();
                        if (pool.Count == 0) return true;
                        CardInst c = pool.OrderByDescending(x => x.Def.Cost).ThenBy(_ => Rng.Next(1000)).First();
                        t.Draw.Remove(c); t.Discard.Remove(c);
                        ExhaustCard(t, c);
                        // « épuisée par la table » (texte de la Papesse) : sa propre rature ne compte pas. Avant le 11 décembre elle comptait,
                        // et la Papesse nourrissait seule son Livre (+1 par carte rayée) : l'élite la plus meurtrière de la grande carte.
                        ExhaustedByAnyone--;
                        Emit(AEvent.Cursed, actor: f.Id, target: t.Id, card: c.Def.Id, vfx: "rature", text: f.Name + " raye une ligne à la page de " + t.Name + " : " + c.Label + " est perdue pour ce combat.");
                        return true;
                    }
                case MoveOp.Ember:
                    {
                        List<HeroUnit> alive = AliveHeroes.OrderBy(_ => Rng.Next(1000)).Take(Math.Max(1, m.Amount)).ToList();
                        foreach (HeroUnit h in alive) AddCard(h, EmberCard, 1, h.Draw);
                        Emit(AEvent.Cursed, actor: f.Id, amount: alive.Count, vfx: "braise_main", text: f.Name + " tend une braise à " + string.Join(" et à ", alive.Select(h => h.Name)) + ". Il faudra l'éteindre, ou toute la table brûlera.");
                        return true;
                    }
                case MoveOp.Summon:
                    Summon(f, m.FoeId, Math.Max(1, m.Amount));
                    return true;
                case MoveOp.Point:
                    {
                        HeroUnit j = Hero(targetId);
                        if (j == null || !j.Alive || j.Jailed > 0) j = FingerTarget(f, 1);
                        if (j == null || FreeHeroes.Count() < 2)
                        {
                            Emit(AEvent.Cursed, actor: f.Id, vfx: "montre_du_doigt", text: f.Name + " cherche qui désigner, et ne trouve personne.");
                            return true;
                        }
                        j.Jailed = B.CageTurns; f.Bound = j.Id; f.Cage = CageSize(f);
                        Emit(AEvent.Cursed, actor: f.Id, target: j.Id, amount: f.Cage, vfx: "enferme", text: f.Name + " désigne " + j.Name + " de l'Index et referme les doigts sur lui : enfermé, il ne joue plus aucune carte et ne reçoit plus aucun coup. Blessez la Main de "
                            + f.Cage + " pour le libérer ; sinon elle le garde " + B.CageTurns + " tours.");
                        return true;
                    }
                default: return false;
            }
        }

        /// Les cartes que ce héros aura en main au prochain tour (ce que le projecteur montre).
        private IEnumerable<CardInst> NextHand(HeroUnit t)
        {
            var seen = t.Hand.Where(c => c.Retains).ToList();
            for (int i = t.Draw.Count - 1; i >= 0 && seen.Count < B.HandSize; i--) seen.Add(t.Draw[i]);
            return seen;
        }

        /// Le texte d'intention des coups propres aux anges. Null : ce coup n'est pas à nous.
        private string TraitMoveText(FoeUnit f, Move m, string who)
        {
            switch (m.Op)
            {
                case MoveOp.Wait: return Is(f, Trait.Sommeil) && !f.Awake ? "dort" : Surprised ? "n'a rien entendu venir : il ne fait rien ce tour" : Is(f, Trait.Sommeil) ? "dort" : Is(f, Trait.CinqDoigts) ? "secoue ses doigts : son coup est annulé" : "ne fait rien";
                case MoveOp.Isolate: return "va fermer l'écluse devant " + who;
                case MoveOp.Spotlight: return "va braquer sa lumière sur " + who + " (main montrée à tous, tous les coups pour lui)";
                case MoveOp.Stamp: return "va tamponner une carte de " + who + " (+1 coût)";
                case MoveOp.Erase: return "va rayer une carte de " + who;
                case MoveOp.Ember: return "va tendre " + (m.Amount > 1 ? m.Amount + " braises" : "une braise");
                case MoveOp.Summon: return "appelle du renfort";
                case MoveOp.Point: return "l'Index va enfermer " + who + " (il ne jouera plus tant que la table n'aura pas blessé la Main de " + CageSize(f) + " ; " + B.CageTurns + " tours au plus)";
                case MoveOp.Armor:
                    return Is(f, Trait.CinqDoigts) ? "l'Annulaire serre son anneau : " + m.Amount + " Armure et +1 Force" : null;
                case MoveOp.Attack:
                case MoveOp.AttackAll:
                    if (!Is(f, Trait.CinqDoigts)) return null;
                    {
                        int v = FoeHit(f, m.Amount), k = f.Def.Pattern.IndexOf(m);
                        if (k == 0) return "le Pouce écrase " + who + " : " + v;
                        if (k == 2) return "le Majeur balaie toute la table : " + v;
                        if (k == 4) return "l'Auriculaire donne " + m.Hits + " pichenettes à " + who + " : " + v + " x" + m.Hits;
                        return m.Op == MoveOp.AttackAll ? "abat le poing sur toute la table : " + v : "l'Index pique " + who + " : " + v;
                    }
                default: return null;
            }
        }

        // ---------- Conseils aux robots ----------

        /// Ce qu'un joueur attentif changerait à son choix en lisant les règles des anges : un bonus ou un malus,
        /// dans la même unité que la note du robot (à peu près des points de dégâts). Sert aux simulations d'équilibre.
        public double TraitAdvice(HeroUnit h, CardInst c, int targetId)
        {
            ArcanaCard d = c.Def;
            if (d.Id == EmberCard) return 9;
            double s = 0;
            bool attack = d.Kind == CardKind.Attaque;
            bool sweeps = attack && d.Effects.Any(e => e.Op == Op.Damage && e.Sel == Sel.AllEnemies);
            FoeUnit tf = AimOf(h, c) == Aim.Enemy ? Foe(targetId) : FallsOnDesignated(h, c) ? Designated(h) : null;
            // Melchisédech porté par le Poisson (Glissant : les premières Attaques passent à côté, on les use avec ses plus petits coups)
            // ou par le Crapaud (Piquants : chaque Attaque qui le touche pique son auteur).
            if (Boss != null && attack && (tf == Boss.Unit || sweeps) && (Boss.Unit.Slip > 0 || Boss.Unit.Thorns > 0))
            {
                Fx dfx = d.Effects.FirstOrDefault(e => e.Op == Op.Damage);
                int hits = d.Effects.Where(e => e.Op == Op.Damage).Sum(e => Math.Max(1, e.Hits));
                if (dfx != null && hits > 0)
                {
                    int lost = Math.Min(hits, Boss.Unit.Slip);
                    if (lost > 0) s += lost * (5.0 - PreviewHit(h, Boss.Unit, c, Value(c, dfx)));
                    if (Boss.Unit.Thorns > 0) s -= (hits - lost) * Boss.Unit.Thorns * 0.9;
                }
            }
            int cap = CardCap;
            if (cap > 0) s += 1.6 * CostOf(h, c) - 1.5;
            int watchers = With(Trait.Compte).Count();
            if (watchers > 0 && h.CardsPlayed >= With(Trait.Compte).First().Def.TraitValue) s -= 2.0 * watchers;
            foreach (FoeUnit j in With(Trait.Balance))
            {
                int others = AliveHeroes.Where(o => o != h).Select(o => o.Ended ? o.CardsPlayed : Math.Max(o.CardsPlayed, 3)).DefaultIfEmpty(0).Min();
                if (h.CardsPlayed >= others + 1) s -= j.Def.TraitValue * HeroCount * 0.8;
            }
            int scribes = With(Trait.Rature).Count();
            if (scribes > 0 && CardsThisRound < scribes && d.Kind != CardKind.Pouvoir && !d.Exhaust && !c.Token)
                s -= d.Rarity == Rarity.Depart ? 1 : 7;
            if (sweeps && Foes.Any(f => f.Alive && Is(f, Trait.Sommeil) && !f.Awake) && Foes.Any(f => f.Alive && !(Is(f, Trait.Sommeil) && !f.Awake))) s -= 14;
            if (tf == null || !tf.Alive) return s;
            switch (tf.Def.Trait)
            {
                case Trait.TeteEnBas: if (attack) s += tf.Mode == 1 ? -9 : 4; break;
                case Trait.Phases: if (attack && tf.Mode == 1) s -= 30; break;
                case Trait.QuatreFaces: if (attack) s += tf.Mode == 3 ? 5 : tf.Mode == 0 ? -3 : tf.Mode == 2 ? -3 : 0; break;
                case Trait.Sommeil: if (!tf.Awake && Foes.Any(f => f.Alive && f != tf && !(Is(f, Trait.Sommeil) && !f.Awake))) s -= 18; break;
                case Trait.Reflet: if (attack && tf.Bound >= 0) s += tf.Bound == h.Id ? 3 : -5; break;
                case Trait.Preference: if (attack && tf.Bound == h.Id) s -= 4; break;
                case Trait.Formulaire: if (attack && !tf.HitBy.Contains(h.Id)) s += 5; break;
                case Trait.Raccroche: s += 5; break;
                case Trait.Corde: s += 3; break;
                case Trait.Rappel: case Trait.Rature: case Trait.Blanc: s += 2; break;
                case Trait.CinqDoigts: if (attack) s += (tf.Counter > 1 ? 2 : 0) + (tf.Cage > 0 ? 4 : 0); break;
                case Trait.NoteTenue: if (attack && !tf.HitThisRound) s += 3; break;
                case Trait.Braise: if (attack && AliveHeroes.Any(o => o.Hp <= FoeHit(tf, tf.Def.TraitValue))) s -= 6; break;
            }
            return s;
        }
    }
}
