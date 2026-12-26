using System;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Ce que la table lit en passant la souris sur une intention : le nom du coup et une phrase complète (qui est visé, combien,
    /// et ce que ça fait). Demande de Loïc du 11 décembre : « on ne comprend pas ce que va faire le boss, on ne peut pas passer
    /// la souris dessus pour avoir des explications ».
    /// Et le héros que la règle d'un ange désigne en ce moment (son préféré, son modèle…) : l'écran le dessine sur l'ange et sur ce héros.
    public sealed partial class ArcanaCombat
    {
        private static string Times(int hits) => hits > 1 ? ", " + hits + " fois" : "";
        private static string Dmg(int n) => n + " dégât" + (n > 1 ? "s" : "");

        /// Le nom du coup (title) et sa phrase. amount : le chiffre montré à côté du picto (pour une attaque, les dégâts déjà calculés).
        public string MoveHelp(FoeUnit f, Move m, int target, int amount, out string title)
        {
            title = "";
            if (f == null || m == null) return "";
            string name = f.Name, who = Hero(target)?.Name ?? "un héros";
            int n = Math.Max(1, m.Amount);
            bool hand = Is(f, Trait.CinqDoigts);
            string host = HostMoveHelp(f, m, who, amount, out string hostTitle);
            if (host != null) { title = hostTitle; return host; }
            switch (m.Op)
            {
                case MoveOp.Attack:
                    title = "Attaque";
                    if (hand) break;
                    if (Is(f, Trait.Regard))
                    {
                        int v = FoeHit(f, m.Amount) * f.Def.TraitValue / 100;
                        HeroUnit first = Hero(FirstPlayer);
                        return first != null && first.Alive
                            ? name + " va frapper " + first.Name + ", qui a joué en premier ce tour : " + Dmg(v) + Times(m.Hits) + ". L'Armure encaisse d'abord."
                            : name + " va frapper le premier héros qui joue une carte ce tour : " + Dmg(v) + Times(m.Hits) + ". L'Armure encaisse d'abord.";
                    }
                    return name + " va frapper " + who + " : " + Dmg(amount) + Times(m.Hits) + ". L'Armure encaisse d'abord.";
                case MoveOp.AttackAll:
                    title = "Attaque sur toute la table";
                    if (hand) break;
                    return name + " va frapper tous les héros : " + Dmg(amount) + " chacun" + Times(m.Hits) + ". L'Armure encaisse d'abord.";
                case MoveOp.Armor:
                    title = "Armure";
                    if (hand) break;
                    return name + " va gagner " + m.Amount + " d'Armure : vos coups devront d'abord la casser.";
                case MoveOp.Purge:
                    title = "Gomme";
                    if (Boss != null && f == Boss.Unit) return name + " va effacer toutes les Marques posées sur les anges, et il ne sera plus Affaibli ni Sapé.";
                    return f.Def.Unstoppable || B.PurgePercent >= 100
                        ? name + " va effacer toutes les Marques posées sur les anges."
                        : name + " va effacer " + (B.PurgePercent == 50 ? "la moitié" : "une partie") + " des Marques posées sur les anges.";
                case MoveOp.HealAllies:
                    title = "Soin";
                    return name + " va rendre " + m.Amount + " PV à chaque ange blessé.";
                case MoveOp.Jam:
                    title = "Membre fantôme";
                    return name + " va glisser " + n + " Membre" + (n > 1 ? "s" : "") + " fantôme" + (n > 1 ? "s" : "") + " dans la défausse de " + who + " : une carte injouable qui encombre sa main, puis disparaît.";
                case MoveOp.JamAll:
                    title = "Membres fantômes";
                    return name + " va glisser " + n + " Membre" + (n > 1 ? "s" : "") + " fantôme" + (n > 1 ? "s" : "") + " dans la défausse de chaque héros : une carte injouable qui encombre la main, puis disparaît.";
                case MoveOp.Strengthen:
                    title = "Force";
                    return name + " va gagner " + m.Amount + " de Force : chacun de ses coups fera " + Dmg(m.Amount) + " de plus.";
                case MoveOp.Stigma:
                    title = "Stigmate";
                    return name + " va mettre " + n + " Stigmate" + (n > 1 ? "s" : "") + " dans la pioche de " + who + " : une carte injouable qui fait perdre 2 PV si elle est en main en fin de tour.";
                case MoveOp.Numb:
                    title = "Engourdissement";
                    return name + " va engourdir " + who + " : " + n + " énergie de moins au prochain tour.";
                case MoveOp.NumbAll:
                    title = "Engourdissement";
                    return name + " va engourdir toute la table : " + n + " énergie de moins pour chaque héros au prochain tour.";
                case MoveOp.Dissonance:
                    title = "Dissonance";
                    if (Boss != null && f == Boss.Unit) return name + " va perdre la moitié de sa plus grosse Marque, et il ne sera plus Affaibli ni Sapé.";
                    return name + " va effacer la moitié de la Marque la plus avancée posée sur lui.";
                case MoveOp.Shadow:
                    title = "Voix";
                    return "Une voix sans auteur va se faire entendre : un mauvais tour, sur un héros ou sur un ange. Personne ne sait d'où elle vient.";
                case MoveOp.Wait:
                    if (Is(f, Trait.Sommeil) && !(f.Awake && Surprised)) { title = "Sommeil"; return name + " dort. Il ne fera rien tant que personne ne le touche."; }
                    if (Surprised) { title = "Surprise"; return name + " n'a rien entendu venir : ce tour, il ne fera rien."; }
                    if (hand) { title = "Coup annulé"; return name + " secoue ses doigts : son coup de ce tour est annulé."; }
                    title = "Repos";
                    return name + " ne fera rien ce tour.";
                case MoveOp.Isolate:
                    title = "Écluse";
                    return name + " va fermer l'écluse devant " + who + " : au prochain tour, ses alliés ne pourront rien jouer sur lui.";
                case MoveOp.Spotlight:
                    title = "Projecteur";
                    return name + " va braquer sa lumière sur " + who + " : sa main sera montrée à tous, et au prochain tour les coups visés seront pour lui, moitié plus forts.";
                case MoveOp.Stamp:
                    title = "Tampon";
                    return name + " va tamponner « REFUSÉ » sur une carte de " + who + " : elle coûtera 1 énergie de plus jusqu'à la fin du combat.";
                case MoveOp.Erase:
                    title = "Rature";
                    return name + " va rayer une carte de " + who + " : elle sera perdue pour ce combat.";
                case MoveOp.Ember:
                    title = "Braise";
                    return name + " va tendre " + (m.Amount > 1 ? m.Amount + " braises" : "une braise") + " dans la pioche d'un héros : il faut l'éteindre, sinon toute la table brûle.";
                case MoveOp.Summon:
                    title = "Renfort";
                    return name + " va appeler un autre ange à ses côtés.";
                case MoveOp.Point:
                    title = "L'Index";
                    return name + " va enfermer " + who + " : il ne jouera plus et ne prendra plus de coups tant que la table n'aura pas blessé la Main de " + CageSize(f) + " (" + B.CageTurns + " tours au plus).";
                default:
                    title = "Coup";
                    break;
            }
            // les coups qui ont leur propre phrase (les doigts de la Main de Dieu)
            string own = TraitMoveText(f, m, who) ?? MoveText(f, m, target);
            return name + " : " + own + ".";
        }

        /// Une intention qu'on ne voit pas : pourquoi, et qui la voit quand même. bossCard : un coup que le possédé a posé face cachée.
        public string HiddenHelp(FoeUnit f, bool bossCard, out string title)
        {
            title = bossCard ? "Coup caché" : "Intention cachée";
            if (f == null) return "";
            if (bossCard) return "Le possédé a posé ce coup face cachée. Il tombera à la fin du tour, avec les autres.";
            FoeUnit veil = With(Trait.Blanc).FirstOrDefault();
            string why = veil != null && veil != f && !f.Def.HiddenIntent ? " tant que " + veil.Name + " est debout" : "";
            return "Personne ne sait ce que " + f.Name + " prépare" + why + ". Seul le Hibou le voit (Œil de Nuit).";
        }

        /// La clé du dessin d'un coup qui a le sien (attend, ecluse, projecteur, tampon, rature, braise, appel, index) ; vide pour les coups ordinaires.
        public static string MovePicto(MoveOp op)
        {
            switch (op)
            {
                case MoveOp.Wait: return "attend";
                case MoveOp.Isolate: return "ecluse";
                case MoveOp.Spotlight: return "projecteur";
                case MoveOp.Stamp: return "tampon";
                case MoveOp.Erase: return "rature";
                case MoveOp.Ember: return "braise";
                case MoveOp.Summon: return "appel";
                case MoveOp.Point: return "index";
                // les cartes d'hôte de Melchisédech : des dessins qui existent déjà
                case MoveOp.Steal: return "main";
                case MoveOp.Pawn: return "tampon";
                case MoveOp.Veil: return "oeil";
                case MoveOp.Scorch: return "braise";
                case MoveOp.Bellows: return "flamme";
                case MoveOp.DarkBubble: return "boule";
                case MoveOp.Eel: return "goutte";
                case MoveOp.Hunt: return "croc";
                case MoveOp.Fetch: return "echo";
                default: return "";
            }
        }

        /// Le héros que la règle de cet ange désigne en ce moment, et le dessin qui le dit : « coeur » (le préféré de l'Amoureux),
        /// « miroir » (le modèle d'un Reflet), « regard » (le premier à avoir joué, que le Delta frappe plus fort),
        /// « echo » (l'auteur du plus gros coup du tour, à qui l'Écho en renvoie la moitié). -1 et une clé vide : personne.
        public int TraitLink(FoeUnit f, out string kind)
        {
            kind = "";
            if (f == null || !f.Alive) return -1;
            int h = -1;
            switch (f.Def.Trait)
            {
                case Trait.Preference: kind = "coeur"; h = f.Bound; break;
                case Trait.Reflet: kind = "miroir"; h = f.Bound; break;
                case Trait.Regard: kind = "regard"; h = FirstPlayer; break;
                case Trait.Echo: kind = "echo"; h = f.BigHit > 0 ? f.BigHitBy : -1; break;
            }
            if (h < 0 || !(Hero(h)?.Alive ?? false)) { kind = ""; return -1; }
            return h;
        }

        /// Ce que la table lit en passant la souris sur ce dessin (sur l'ange comme sur le héros désigné) : un titre et une phrase
        /// complète, avec les deux noms. Vide si la règle ne désigne personne en ce moment.
        public string LinkHelp(FoeUnit f, out string title)
        {
            title = "";
            int h = TraitLink(f, out string kind);
            if (h < 0) return "";
            string a = f.Name, who = Hero(h).Name;
            bool alone = AliveHeroes.Count() <= 1;
            switch (kind)
            {
                case "coeur":
                    title = "Le préféré de " + a;
                    return alone
                        ? a + " s'est épris de " + who + ". Seul debout, " + who + " le blesse normalement."
                        : a + " s'est épris de " + who + " : il frappe " + who + " moitié plus fort, et " + who + " ne le blesse plus qu'à moitié. Il change de préféré quand un autre le blesse davantage.";
                case "miroir":
                    title = "Le modèle de " + a;
                    return alone
                        ? a + " est le reflet de " + who + "."
                        : a + " est le reflet de " + who + " : il frappe " + who + " moitié plus fort, et seul " + who + " le blesse pleinement (les autres, à moitié).";
                case "regard":
                    title = "Sous le regard de " + a;
                    return who + " a joué la première carte de ce tour : " + a + " frappera " + who + " moitié plus fort.";
                case "echo":
                    {
                        int back = f.BigHit * f.Def.TraitValue / 100;
                        title = "L'écho de " + a;
                        return who + " a porté le plus gros coup de ce tour à " + a + " (" + f.BigHit + ") : la moitié reviendra sur " + who + " à la fin du tour, soit " + Dmg(back) + ". Un coup plus gros prend sa place.";
                    }
                default: return "";
            }
        }
    }
}
