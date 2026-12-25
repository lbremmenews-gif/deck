using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    // Les cartes d'hôte de Melchisédech.
    // Demande de Loïc du 12 décembre : « je veux aussi que le boss final ait en plus des cartes qui lui sont propres en fonction de
    // quel héros le contrôle, que ce soit le rat, le poisson, le serpent etc. »
    // Au combat final, Melchisédech garde son deck et y ajoute les cartes du héros qui le porte : ce qu'il lui a pris (son dos, ses
    // doigts, ses yeux…), c'est-à-dire les tours que ce héros a joués toute la partie, retournés contre la table.
    // Les règles sont celles que la table connaît déjà (Piquants, Gage, Brûlure, bulle, Glissant, Proie) : rien de neuf à apprendre.
    public static partial class ArcanaContent
    {
        private static void HostCards(ArcanaCatalog c)
        {
            void Host(string cls, string id, string name, int cost, bool target, string text, MoveOp op, int amount, int extra, int copies, string flavor)
            {
                c.Add(new BossCard { Id = id, Name = name, Cost = cost, NeedsTarget = target, Text = text, Move = new Move { Op = op, Amount = amount, Extra = extra }, Vfx = id, HostClass = cls, Flavor = flavor });
                if (!c.HostDeck.TryGetValue(cls, out List<string> l)) c.HostDeck[cls] = l = new List<string>();
                for (int i = 0; i < copies; i++) l.Add(id);
            }
            // Le Crapaud : le Rocher qui pique, la Forge qui grossit.
            Host(Crapaud, "hote_dos", "Le Dos du Crapaud", 1, false, "{0} Armure. Jusqu'à son prochain tour, chaque Attaque qui le touche rend {1} dégâts.", MoveOp.Shell, 14, 3, 2,
                "Il l'a mis à l'envers. Les verrues sont dehors.");
            Host(Crapaud, "hote_enclume", "L'Enclume du Crapaud", 2, true, "{0} dégâts à un héros. +{1} Force pour tout le combat.", MoveOp.Anvil, 14, 1, 1,
                "Elle sonne encore. Ce n'est plus lui qui frappe.");
            // Le Rat : le voleur, et l'huissier.
            Host(Rat, "hote_doigts", "Les Doigts du Rat", 1, true, "Vole toute l'Armure d'un héros.", MoveOp.Steal, 0, 0, 2,
                "Dix doigts dans une manche vide. On ne les sent pas passer.");
            Host(Rat, "hote_dette", "La Dette du Rat", 1, true, "{0} Gage sur un héros : dès que ses PV descendent à son Gage, il tombe.", MoveOp.Pawn, 10, 0, 1,
                "Il a tout noté. Vous lui devez quelque chose, vous aussi.");
            // Le Hibou : celui qui voyait dans le noir est en face. (Loïc, 18 décembre : « sous Melchisédech ça me propose encore de
            // cacher mes cartes, je veux pas de ça » : plus aucune carte face cachée. Les Serres frappent double un héros sans Armure,
            // les Yeux enlèvent de l'Armure à toute la table juste avant.)
            Host(Hibou, "hote_serres", "Les Serres du Hibou", 1, true, "{0} dégâts à un héros. Le double s'il n'a pas d'Armure.", MoveOp.Swoop, 10, 0, 2,
                "On n'entend rien. C'est comme ça qu'on sait.");
            Host(Hibou, "hote_yeux", "Les Yeux du Hibou", 0, false, "Chaque héros perd {0} Armure.", MoveOp.Veil, 6, 0, 1,
                "Il les a gardés. Vous, il vous reste le noir.");
            // Le Serpent : le Four.
            Host(Serpent, "hote_langue", "La Langue du Serpent", 1, false, "{0} Brûlures sur chaque héros.", MoveOp.Scorch, 3, 0, 2,
                "Elle goûte l'air. Il est déjà cuit.");
            Host(Serpent, "hote_souffle", "Le Souffle du Serpent", 1, false, "Double les Brûlures de chaque héros.", MoveOp.Bellows, 0, 0, 1,
                "Un four, ça se nourrit.");
            // Le Poisson : un tour d'avance, et rien à quoi se raccrocher.
            Host(Poisson, "hote_bulle", "La Bulle du Poisson", 1, true, "Une bulle de {0} sur un héros : elle éclate à la fin de son prochain tour.", MoveOp.DarkBubble, 18, 0, 2,
                "Elle monte. Elle a tout son temps.");
            Host(Poisson, "hote_peau", "La Peau du Poisson", 1, false, "Glissant {0} : les {0} prochaines Attaques contre lui passent à côté.", MoveOp.Eel, 2, 0, 1,
                "Les habits sont mouillés. On n'attrape rien.");
            // Le Chien : il ne lâche pas, et il rapporte.
            Host(Chien, "hote_flair", "Le Flair du Chien", 1, true, "Un héros devient la Proie : chaque coup lui fait +{0} dégâts.", MoveOp.Hunt, 3, 0, 1,
                "Il vous a senti une fois. Ça suffit.");
            Host(Chien, "hote_balle", "La Balle du Chien", 1, false, "Rejoue la carte posée juste avant celle-ci.", MoveOp.Fetch, 0, 0, 2,
                "Il la rapporte toujours. Personne ne la lui lance.");
        }
    }

    public sealed partial class ArcanaCombat
    {
        /// La Proie de Melchisédech (carte du Chien) : le héros désigné, et ce que chaque coup lui fait en plus. -1 : personne.
        public int BossPrey = -1;
        public int BossPreyBonus;
        /// La dernière vraie carte tombée ce tour (ce que la Balle du Chien rapporte).
        private BossPlay _bossLast;

        private static bool HostOp(MoveOp op) => op >= MoveOp.Shell;

        /// Ce qu'un coup de Melchisédech fait de plus à ce héros (la Proie).
        private int PreyExtra(FoeUnit f, HeroUnit t) => Boss != null && f == Boss.Unit && t != null && BossPrey == t.Id && BossPreyBonus > 0 ? BossPreyBonus : 0;

        /// Les dégâts d'une carte posée, par coup, pour l'écran et pour les robots (Serres sur un héros sans Armure : le double).
        public int BossPlayHit(BossPlay p)
        {
            if (Boss == null || p == null || !p.Card.Move.IsAttack) return 0;
            int v = AsPlayed(p, () => FoeHit(Boss.Unit, p.Card.Move.Amount));
            return p.Card.Move.Op == MoveOp.Swoop && SwoopBare(p) ? v * 2 : v;
        }

        /// Calcule quelque chose sur Melchisédech tel qu'il sera quand cette carte tombera : les cartes posées AVANT elle ont déjà joué
        /// (il a pris de la Force, il n'est plus Affaibli). null : une carte encore en main, posée après toutes les autres. Rien ne change pour de vrai.
        private T AsPlayed<T>(BossPlay p, Func<T> what)
        {
            FoeUnit u = Boss.Unit;
            int force = u.Force, sap = u.Sap, weak = u.Weak;
            foreach (BossPlay q in Boss.Committed)
            {
                if (q == p) break;
                Move m = (q.Card.Move.Op == MoveOp.Fetch ? FetchedBy(q) : q)?.Card.Move;
                if (m == null) continue;
                if (m.Op == MoveOp.Strengthen) u.Force += m.Amount;
                else if (m.Op == MoveOp.Anvil) u.Force += m.Extra;
                else if (m.Op == MoveOp.Purge || m.Op == MoveOp.Dissonance) { u.Sap = 0; u.Weak = 0; }
            }
            try { return what(); }
            finally { u.Force = force; u.Sap = sap; u.Weak = weak; }
        }

        /// « Trou de Mémoire » et « Sans Père ni Mère » : Melchisédech se nettoie. Retour de la bêta 9 (21 décembre) : « la carte qui est
        /// censée enlever la marque ne marche pas sur l'Affaibli, que sur la Brûlure ». Pour un joueur, l'Affaibli est une marque comme les
        /// autres : elle part donc aussi. Trou de Mémoire n'ôte que la moitié de sa plus grosse Marque, comme avant, mais la carte le dit maintenant.
        private void BossShakeOff(FoeUnit f, bool all)
        {
            bool weak = f.Weak > 0 || f.Sap > 0;
            f.Weak = 0; f.Sap = 0;
            if (all)
            {
                foreach (FoeUnit o in AliveFoes) for (int i = 0; i < 4; i++) { o.Marks[i] = 0; o.Tagged[i] = false; }
                Emit(AEvent.Purged, actor: f.Id, target: f.Id, vfx: "purge", text: f.Name + " efface toutes les Marques" + (weak ? ", et il n'est plus Affaibli." : "."));
                return;
            }
            bool any = f.Marks.Sum() > 0 || f.Tagged.Any(x => x);
            int cut = HalveBestMark(f, out Suit suit);
            string mark = any ? "coupe en deux sa Marque « " + SuitName(suit) + " »" + (cut > 0 ? " (" + cut + " en moins)" : "") : "";
            Emit(AEvent.MarksConsumed, actor: f.Id, target: f.Id, amount: cut, vfx: "voix_parjure",
                text: f.Name + " " + (!any && !weak ? "n'avait rien à oublier." : mark + (any && weak ? ", et " : "") + (weak ? "n'est plus Affaibli" : "") + "."));
        }

        /// Les Serres du Hibou : celui qui prendra le coup n'aura-t-il plus d'Armure quand elles tomberont ? On compte l'Armure qu'il a
        /// maintenant, moins ce que les cartes posées AVANT les Serres lui enlèveront (les Yeux du Hibou). Le chiffre affiché suit donc
        /// l'Armure que la table pose pendant son tour.
        private bool SwoopBare(BossPlay p)
        {
            HeroUnit t = Hero(p.Target);
            if (t == null || !t.Alive) return false;
            HeroUnit g = Guardian(t);
            int armor = g.Armor;
            foreach (BossPlay q in Boss.Committed)
            {
                if (q == p) break;
                if (q.Card.Move.Op == MoveOp.Veil) armor -= q.Card.Move.Amount;
            }
            return armor <= 0;
        }

        /// La carte que la Balle du Chien rejouera : la dernière vraie carte posée avant elle (null : aucune).
        public BossPlay FetchedBy(BossPlay ball)
        {
            if (Boss == null) return null;
            int i = ball == null ? -1 : Boss.Committed.IndexOf(ball);
            if (i < 0) i = Boss.Committed.Count;   // null ou pas encore posée : ce qu'elle rapporterait si on la posait maintenant
            for (int k = i - 1; k >= 0; k--)
                if (Boss.Committed[k].Card.Move.Op != MoveOp.Fetch && Boss.Committed[k].Card.Move.Op != MoveOp.Glare) return Boss.Committed[k];
            return null;
        }

        /// Les coups des cartes d'hôte. Vrai : le coup était à nous.
        private bool HostMove(FoeUnit f, Move m, int targetId)
        {
            if (!HostOp(m.Op)) return false;
            HeroUnit t = Hero(targetId);
            if (t == null || !t.Alive || t.Jailed > 0) t = FreeHeroes.OrderBy(_ => Rng.Next(1000)).FirstOrDefault();
            switch (m.Op)
            {
                case MoveOp.Shell:
                    f.Armor += m.Amount; f.Thorns = Math.Max(f.Thorns, m.Extra);
                    Emit(AEvent.ArmorGained, target: f.Id, amount: m.Amount, vfx: "armure", text: f.Name + " rentre sous le dos du Crapaud : " + m.Amount + " Armure, et " + m.Extra + " Piquants jusqu'à son prochain tour.");
                    break;
                case MoveOp.Anvil:
                    if (t != null) { HeroUnit g = Guardian(t); if (g.Alive) HitHero(f, g, FoeHit(f, m.Amount)); }
                    if (f.Alive && !Over)
                    {
                        f.Force += m.Extra;
                        Emit(AEvent.Buffed, target: f.Id, amount: m.Extra, vfx: "force", text: f.Name + " bat le fer : +" + m.Extra + " Force pour tout le combat.");
                    }
                    break;
                case MoveOp.Swoop:
                    if (t != null) { HeroUnit g = Guardian(t); if (g.Alive) HitHero(f, g, FoeHit(f, m.Amount) * (g.Armor <= 0 ? 2 : 1)); }
                    break;
                case MoveOp.Steal:
                    {
                        if (t == null) break;
                        int a = t.Armor;
                        t.Armor = 0; f.Armor += a;
                        if (a > 0) Emit(AEvent.ArmorLost, target: t.Id, amount: a, vfx: "vol_armure");
                        Emit(AEvent.Cursed, actor: f.Id, target: t.Id, amount: a, vfx: "vol_armure",
                            text: a > 0 ? f.Name + " fait les poches de " + t.Name + " : " + a + " Armure changent de côté." : f.Name + " fait les poches de " + t.Name + " : elles étaient vides.");
                        break;
                    }
                case MoveOp.Pawn:
                    if (t == null) break;
                    t.Gage += m.Amount;
                    Emit(AEvent.Cursed, actor: f.Id, target: t.Id, amount: t.Gage, vfx: "gage_heros", text: f.Name + " prend un Gage sur " + t.Name + " : dès que ses PV descendent à " + t.Gage + ", il tombe.");
                    HeroSeize(t);
                    break;
                case MoveOp.Veil:
                    {
                        // Les Yeux du Hibou : toute la table perd de l'Armure, juste avant les coups posés après eux.
                        int lost = 0;
                        foreach (HeroUnit h in AliveHeroes.ToList())
                        {
                            int a = Math.Min(h.Armor, m.Amount);
                            if (a <= 0) continue;
                            h.Armor -= a; lost += a;
                            Emit(AEvent.ArmorLost, target: h.Id, amount: a, vfx: "vol_armure");
                        }
                        Emit(AEvent.Cursed, actor: f.Id, amount: lost, vfx: "hote_yeux",
                            text: lost > 0 ? f.Name + " ouvre les yeux du Hibou : chaque héros perd " + m.Amount + " Armure." : f.Name + " ouvre les yeux du Hibou : personne n'avait d'Armure.");
                        break;
                    }
                case MoveOp.Glare:
                    break;   // l'Œil qui frappe : déjà posé sur le héros au moment de l'annonce (ArcanaFinal.BossPlayCard)
                case MoveOp.Mend:
                    MendMove(f, m);
                    break;
                case MoveOp.Scorch:
                    foreach (HeroUnit h in AliveHeroes.ToList()) h.Burn += m.Amount;
                    Emit(AEvent.Cursed, actor: f.Id, amount: m.Amount, vfx: "brulure_heros", text: f.Name + " passe la langue sur la table : " + m.Amount + " Brûlures sur chaque héros.");
                    break;
                case MoveOp.Bellows:
                    {
                        bool any = false;
                        foreach (HeroUnit h in AliveHeroes.ToList()) if (h.Burn > 0) { h.Burn *= 2; any = true; }
                        Emit(AEvent.Cursed, actor: f.Id, vfx: "brulure_heros", text: any ? f.Name + " souffle sur les braises : les Brûlures de chaque héros doublent." : f.Name + " souffle, mais rien ne brûle encore.");
                        break;
                    }
                case MoveOp.DarkBubble:
                    {
                        if (t == null) break;
                        int v = FoeHit(f, m.Amount);
                        t.DarkBubble += v; t.DarkBubbleRound = Round;
                        Emit(AEvent.Cursed, actor: f.Id, target: t.Id, amount: t.DarkBubble, vfx: "bulle_noire", text: f.Name + " souffle une bulle de " + v + " au-dessus de " + t.Name + " : elle éclatera à la fin de son prochain tour.");
                        break;
                    }
                case MoveOp.Eel:
                    f.Slip += m.Amount;
                    Emit(AEvent.Buffed, target: f.Id, amount: f.Slip, vfx: "glissant", text: f.Name + " devient Glissant : les " + f.Slip + " prochaines Attaques contre lui passeront à côté.");
                    break;
                case MoveOp.Hunt:
                    if (t == null) break;
                    BossPrey = t.Id; BossPreyBonus = m.Amount;
                    Emit(AEvent.Cursed, actor: f.Id, target: t.Id, amount: m.Amount, vfx: "proie_heros", text: f.Name + " a flairé " + t.Name + " : c'est sa Proie. Chacun de ses coups lui fait +" + m.Amount + " dégâts.");
                    break;
                case MoveOp.Fetch:
                    {
                        BossPlay last = _bossLast;
                        if (last == null) { Emit(AEvent.Buffed, target: f.Id, vfx: "balle", text: f.Name + " lance la balle. Personne ne la rapporte : il n'y avait pas de carte avant elle."); break; }
                        Emit(AEvent.Buffed, target: f.Id, card: last.Card.Id, vfx: "balle", text: f.Name + " lance la balle : « " + last.Card.Name + " » revient.");
                        DoMove(f, last.Card.Move, last.Target);
                        break;
                    }
            }
            return true;
        }

        /// Un héros se pique sur les Piquants de Melchisédech : l'Armure encaisse d'abord.
        private void Prick(FoeUnit f, HeroUnit h)
        {
            if (f.Thorns <= 0 || h == null || !h.Alive) return;
            int blocked = Math.Min(h.Armor, f.Thorns);
            h.Armor -= blocked;
            int dealt = f.Thorns - blocked;
            if (dealt >= h.Hp && Holder(h) != null) dealt = h.Hp - 1;
            HeroHpLost += Math.Min(dealt, h.Hp);
            h.Hp = Math.Max(0, h.Hp - dealt);
            Emit(AEvent.Damaged, actor: f.Id, target: h.Id, amount: dealt, blocked: blocked, vfx: "piquants",
                text: h.Name + " se pique sur " + f.Name + " : " + dealt + (blocked > 0 ? " (" + blocked + " parés)" : "") + ".");
            if (!h.Alive) Down(h); else HeroSeize(h);
        }

        /// Le Gage posé sur un héros : dès que ses PV descendent à ce chiffre, il tombe.
        private void HeroSeize(HeroUnit h)
        {
            if (h == null || !h.Alive || h.Gage <= 0 || h.Hp > h.Gage) return;
            Emit(AEvent.Seized, target: h.Id, amount: h.Gage, vfx: "saisie_heros", text: "Saisie ! " + h.Name + " tombe : ses PV sont descendus à son Gage.");
            h.Hp = 0;
            Down(h);
        }

        /// Fin du tour des héros, avant les coups des anges : les Brûlures mordent (l'Armure encaisse d'abord), puis les bulles
        /// soufflées au tour d'avant éclatent.
        private void HostEndOfHeroTurn()
        {
            if (Boss == null) return;
            FoeUnit f = Boss.Unit;
            foreach (HeroUnit h in AliveHeroes.ToList())
            {
                if (Over) return;
                if (h.Burn > 0)
                {
                    int blocked = Math.Min(h.Armor, h.Burn);
                    h.Armor -= blocked;
                    int dealt = h.Burn - blocked;
                    if (dealt >= h.Hp && Holder(h) != null) dealt = h.Hp - 1;
                    HeroHpLost += Math.Min(dealt, h.Hp);
                    h.Hp = Math.Max(0, h.Hp - dealt);
                    Emit(AEvent.Damaged, target: h.Id, amount: dealt, blocked: blocked, vfx: "burn_tick", text: "La Brûlure ronge " + h.Name + " : " + dealt + (blocked > 0 ? " (" + blocked + " parés)" : "") + ".");
                    h.Burn--;
                    if (!h.Alive) { Down(h); continue; }
                    HeroSeize(h);
                    if (!h.Alive) continue;
                }
                if (h.DarkBubble > 0 && h.DarkBubbleRound < Round && f.Alive)
                {
                    int v = h.DarkBubble;
                    h.DarkBubble = 0;
                    Emit(AEvent.Cursed, actor: f.Id, target: h.Id, amount: v, vfx: "bulle_noire_eclate", text: "La bulle au-dessus de " + h.Name + " éclate : " + v + ".");
                    HitHero(f, h, v);
                }
            }
        }

        /// Le texte d'intention des cartes d'hôte. Null : ce coup n'est pas à nous.
        private string HostMoveText(FoeUnit f, Move m, string who)
        {
            switch (m.Op)
            {
                case MoveOp.Shell: return "se protège (" + m.Amount + ") et se couvre de Piquants (" + m.Extra + ")";
                case MoveOp.Anvil: return "attaque " + who + " pour " + FoeHit(f, m.Amount) + " et gagne " + m.Extra + " Force";
                case MoveOp.Swoop: return "attaque " + who + " pour " + FoeHit(f, m.Amount) + ", le double s'il n'a pas d'Armure";
                case MoveOp.Steal: return "va voler toute l'Armure de " + who;
                case MoveOp.Pawn: return "va prendre un Gage de " + m.Amount + " sur " + who;
                case MoveOp.Veil: return "va retirer " + m.Amount + " Armure à chaque héros";
                case MoveOp.Scorch: return "va poser " + m.Amount + " Brûlures sur chaque héros";
                case MoveOp.Bellows: return "va doubler les Brûlures de chaque héros";
                case MoveOp.DarkBubble: return "va souffler une bulle de " + FoeHit(f, m.Amount) + " sur " + who;
                case MoveOp.Eel: return "va devenir Glissant (" + m.Amount + ")";
                case MoveOp.Hunt: return "va faire de " + who + " sa Proie (+" + m.Amount + " par coup)";
                case MoveOp.Fetch: return "va rejouer la carte posée juste avant";
                case MoveOp.Glare: return "ouvre l'Œil qui frappe sur " + who + " : ses coups lui font double dégâts ce tour";
                case MoveOp.Mend: return "va ouvrir l'Œil qui réveille : lui, ou l'ange le plus blessé à ses côtés, regagnera " + m.Amount + " % de la vie perdue";
                default: return null;
            }
        }

        /// La phrase complète d'une carte d'hôte, pour la bulle au survol de l'intention. Null : ce coup n'est pas à nous.
        private string HostMoveHelp(FoeUnit f, Move m, string who, int amount, out string title)
        {
            title = "";
            string name = f.Name;
            switch (m.Op)
            {
                case MoveOp.Shell:
                    title = "Armure et Piquants";
                    return name + " va gagner " + m.Amount + " d'Armure et " + m.Extra + " Piquants. Jusqu'à son prochain tour, chaque Attaque qui le touche rend " + Dmg(m.Extra) + " à son auteur.";
                case MoveOp.Anvil:
                    title = "Attaque et Force";
                    return name + " va frapper " + who + " : " + Dmg(amount) + ". L'Armure encaisse d'abord. Puis il gagne " + m.Extra + " de Force pour tout le combat.";
                case MoveOp.Swoop:
                    title = "Attaque";
                    return name + " va frapper " + who + " : " + Dmg(amount) + ". Le coup est doublé si " + who + " n'a aucune Armure quand il tombe : même un peu d'Armure le ramène à " + FoeHit(f, m.Amount) + ".";
                case MoveOp.Steal:
                    title = "Vol d'Armure";
                    return name + " va prendre toute l'Armure de " + who + " avant ses autres coups, et la garder.";
                case MoveOp.Pawn:
                    title = "Gage";
                    return name + " va prendre un Gage de " + m.Amount + " sur " + who + " : dès que ses PV descendent à son Gage, il tombe. Les Gages s'ajoutent.";
                case MoveOp.Veil:
                    title = "Armure retirée";
                    return name + " va retirer " + m.Amount + " d'Armure à chaque héros, juste avant les coups posés après cette carte.";
                case MoveOp.Scorch:
                    title = "Brûlures";
                    return name + " va poser " + m.Amount + " Brûlures sur chaque héros : en fin de tour, chaque Brûlure fait 1 dégât, puis elles baissent de 1.";
                case MoveOp.Bellows:
                    title = "Soufflet";
                    return name + " va doubler les Brûlures de chaque héros.";
                case MoveOp.DarkBubble:
                    title = "Bulle";
                    return name + " va souffler une bulle de " + amount + " au-dessus de " + who + " : elle éclatera sur lui à la fin de son prochain tour.";
                case MoveOp.Eel:
                    title = "Glissant";
                    return name + " va devenir Glissant : les " + m.Amount + " prochaines Attaques contre lui passeront à côté.";
                case MoveOp.Hunt:
                    title = "Proie";
                    return name + " va faire de " + who + " sa Proie : chacun de ses coups lui fera +" + m.Amount + " dégâts, jusqu'à ce qu'il en choisisse une autre.";
                case MoveOp.Fetch:
                    title = "Rapporte";
                    return name + " va rejouer la carte qu'il a posée juste avant celle-ci, sur la même cible.";
                case MoveOp.Glare:
                    title = "L'Œil qui frappe";
                    return name + " a ouvert l'Œil qui frappe sur " + who + " : ce tour-ci, ses coups et ceux de ses anges lui font " + (B.EvilEyePercent == 100 ? "double dégâts" : B.EvilEyePercent + " % de dégâts en plus") + ".";
                case MoveOp.Mend:
                    title = "L'Œil qui réveille";
                    return name + " va ouvrir l'Œil qui réveille après votre tour : lui, ou son ange le plus blessé, regagnera " + m.Amount + " % de la vie perdue.";
                default: return null;
            }
        }

        /// Les états que les cartes d'hôte posent sur un héros (les malus, en tête de sa liste).
        private void HostStatuses(HeroUnit h, List<StatusView> l)
        {
            if (h.Gage > 0) Put(l, "gage", "Gage", h.Gage, true, "Dès qu'il lui reste " + h.Gage + " PV ou moins, il est saisi : il tombe.");
            if (h.Burn > 0) Put(l, "brulure", "Brûlure", h.Burn, true, "À la fin de son tour, il prend " + h.Burn + " dégât" + (h.Burn > 1 ? "s" : "") + " (l'Armure encaisse d'abord), puis la Brûlure baisse de 1.");
            if (h.DarkBubble > 0) Put(l, "bulles", "Bulle", h.DarkBubble, true, "Une bulle de " + h.DarkBubble + " flotte au-dessus de lui : elle éclatera sur lui à la fin de son " + (h.DarkBubbleRound < Round ? "tour" : "prochain tour") + ". L'Armure encaisse d'abord.");
            if (Boss != null && BossPrey == h.Id && BossPreyBonus > 0 && h.Alive) Put(l, "proie", "Proie", BossPreyBonus, true, "La Proie de " + Boss.Unit.Name + " : chacun de ses coups lui fait +" + BossPreyBonus + " dégâts.");
        }

        /// Les états que les cartes d'hôte donnent à Melchisédech.
        private void HostStatuses(FoeUnit f, List<StatusView> l)
        {
            if (f.Thorns > 0) Put(l, "epines", "Piquants", f.Thorns, false, "Jusqu'à son prochain tour, chaque Attaque qui le touche rend " + f.Thorns + " dégâts à son auteur. L'Armure encaisse d'abord.");
            if (f.Slip > 0) Put(l, "glissant", "Glissant", f.Slip, false, f.Slip > 1 ? "Les " + f.Slip + " prochaines Attaques contre lui passent à côté." : "La prochaine Attaque contre lui passe à côté.");
        }
    }
}
