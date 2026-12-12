using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Le bestiaire : tous les anges et toutes les rencontres. (Le fil des monstres travaille ici ; les cartes sont dans ArcanaContent.cs.)
    /// Principe (Docs/BESTIAIRE.md) : chaque ange a UNE règle, écrite sur sa fiche, qui oblige la table à jouer autrement.
    /// Aucun combat ne ressemble au précédent, et chaque chapitre demande au deck quelque chose de plus.
    public static partial class ArcanaContent
    {
        private static Foe Angel(ArcanaCatalog c, string id, string name, int hp, string text, Trait trait, int value, string ruleName, string rule, params Move[] pattern)
        {
            var f = new Foe { Id = id, Name = name, Hp = hp, Text = text, Trait = trait, TraitValue = value, RuleName = ruleName, Rule = rule };
            f.Pattern.AddRange(pattern.Select(All));
            c.Add(f);
            return f;
        }

        /// Règle de Loïc (comme dans le jeu de référence à plusieurs) : un ange qui attaque frappe TOUS les héros, chacun pare de son côté.
        private static Move All(Move m) { if (m.Op == MoveOp.Attack) m.Op = MoveOp.AttackAll; return m; }

        private static Foe Guardian(ArcanaCatalog c, string id, string name, int hp, string text, Trait trait, int value, string ruleName, string rule, params Move[] pattern)
        {
            Foe f = Angel(c, id, name, hp, text, trait, value, ruleName, rule, pattern);
            f.Unstoppable = true;
            return f;
        }

        private static Foe Enrage(this Foe f, int below, params Move[] pattern)
        {
            f.EnrageBelowPercent = below; f.EnragePattern.AddRange(pattern.Select(All));
            return f;
        }

        private static Move Call(string foeId, int n = 1) => new Move { Op = MoveOp.Summon, FoeId = foeId, Amount = n };

        private static void Angels(ArcanaCatalog c)
        {
            c.Add(new ArcanaCard { Id = ArcanaCombat.EmberCard, ClassId = "", Rarity = Rarity.Jeton, Name = "Braise", Kind = CardKind.Malediction, Cost = 1, Exhaust = true, Vfx = "braise_main",
                Text = "L'éteindre coûte 1 énergie. Si elle est encore dans ta main à la fin du tour : toute la table perd 6 PV." });

            // ===== I · L'Échelle : apprendre à parer, à choisir sa cible, à compter =====
            Angel(c, "rongeur", "Chérubin Affamé", 105, "Un visage d'enfant, trop de dents. Il glane.",
                Trait.Faim, 2, "Faim", "Chaque fois qu'il vous blesse, il gagne 2 Force. Ce qui est paré ne le nourrit pas.",
                M(MoveOp.Attack, 13), M(MoveOp.Attack, 7, 2), M(MoveOp.Armor, 16));
            Angel(c, "hurleur", "Le Clairon", 140, "Un ange dont la tête est une trompette. Il sonne le rappel.",
                Trait.Rappel, 2, "Rappel", "Tant qu'il sonne, tous les autres anges frappent de 2 plus fort.",
                M(MoveOp.AttackAll, 6), M(MoveOp.Attack, 17), M(MoveOp.Armor, 20));
            Angel(c, "larve", "Choriste", 80, "Tient la note pour que rien ne bouge.",
                Trait.NoteTenue, 16, "Note tenue", "S'il n'a pas été frappé du tour, il soigne l'ange le plus blessé. Un seul coup suffit à lui couper le souffle.",
                M(MoveOp.Attack, 9), M(MoveOp.Attack, 11), M(MoveOp.Armor, 10));
            Angel(c, "epouvantail", "L'Épouvantail", 95, "Une robe vide sur un piquet, bourrée de paille. Elle tient debout par habitude.",
                Trait.Empaille, 30, "Empaillé", "Son Armure ne tombe jamais d'elle-même et se regarnit à chaque tour. Les Brûlures passent au travers.",
                M(MoveOp.Attack, 12), M(MoveOp.Attack, 15), M(MoveOp.Strengthen, 2));
            Angel(c, "moissonneur", "Le Moissonneur", 175, "Les moissonneurs, ce sont les anges. Celui-ci n'a pas posé sa faux.",
                Trait.Fauchage, 18, "La Fauche", "Compte à rebours de 3 tours : à zéro, il fauche toute la table. Lui retirer près d'un cinquième de ses PV dans un tour arrête son compte pour ce tour.",
                M(MoveOp.Attack, 9), M(MoveOp.Attack, 11), M(MoveOp.Armor, 14));
            Guardian(c, "pendu", "L'Ophanim", 520, "Élite. Des roues dans des roues, couvertes d'yeux, posées dans un champ.",
                Trait.DouzeYeux, 3, "La Roue tourne", "La table entière ne peut jouer que 3 cartes par héros debout à chaque tour, tous joueurs confondus. Décidez qui joue quoi.",
                M(MoveOp.Attack, 27), M(MoveOp.JamAll, 1), M(MoveOp.AttackAll, 13), M(MoveOp.Armor, 45), M(MoveOp.Attack, 15, 2));
            {
                Foe g = Guardian(c, "lune", "Gabriel aux Mille Yeux", 820, "Boss. L'annonciateur. Il vous a vus venir.",
                    Trait.MilleYeux, 10, "Mille Yeux", "Tant qu'un œil est ouvert, aucun coup ne lui fait plus de 10. Chaque coup ferme un œil ; ils se rouvrent tous à chaque tour. Les petites cartes d'abord, les grosses ensuite.",
                    M(MoveOp.AttackAll, 13), M(MoveOp.Attack, 32), M(MoveOp.JamAll, 1), M(MoveOp.Attack, 15, 2), M(MoveOp.Strengthen, 3), M(MoveOp.AttackAll, 17))
                    .Enrage(40, M(MoveOp.AttackAll, 20), M(MoveOp.Attack, 42), M(MoveOp.Purge), M(MoveOp.Attack, 20, 2));
                g.SummonEveryPercent = 50; g.SummonOnce = true; g.SummonId = "rongeur"; g.SummonCount = 2;
            }

            // ===== II · Le Firmament : l'ordre dans lequel on joue, ce qu'on montre, ce qu'on cache =====
            Angel(c, "delta", "Le Delta", 95, "Un triangle, un œil au milieu. Il ne fait que regarder.",
                Trait.Regard, 150, "Il vous regarde", "Le premier héros qui joue une carte ce tour prend ses coups moitié plus fort. Choisissez qui bouge en premier.",
                M(MoveOp.Attack, 12), M(MoveOp.Numb, 1), M(MoveOp.Attack, 7, 2), M(MoveOp.Armor, 16));
            {
                Foe v = Angel(c, "ombre", "Voix sans Bouche", 110, "Une étoile tombée. Elle redit ce qu'elle entend.",
                    Trait.Echo, 50, "Écho", "Elle renvoie à son auteur la moitié du plus gros coup qu'elle a reçu dans le tour. Ses intentions sont cachées.",
                    M(MoveOp.Shadow), M(MoveOp.Attack, 14), M(MoveOp.Shadow), M(MoveOp.Attack, 9, 2));
                v.HiddenIntent = true;
            }
            Angel(c, "eclusier", "L'Éclusier", 150, "Il a séparé les eaux d'avec les eaux. Il a retenu le geste.",
                Trait.None, 0, "Séparation", "Il met un héros de l'autre côté : au tour suivant, ses alliés ne peuvent rien jouer sur lui.",
                M(MoveOp.Isolate), M(MoveOp.Attack, 16), M(MoveOp.Attack, 9, 2));
            Angel(c, "luminaire", "Le Luminaire", 130, "Un projecteur avec des ailes. Les étoiles, c'est lui qui les allume.",
                Trait.None, 0, "Plein feu", "Il éclaire un héros : sa prochaine main est montrée à toute la table, et au tour suivant il prend tous les coups moitié plus fort.",
                M(MoveOp.Spotlight), M(MoveOp.Attack, 17), M(MoveOp.AttackAll, 7));
            Guardian(c, "le_pendu", "Le Pendu", 440, "Élite. Pendu par un pied à un clou du ciel, à la place d'une étoile. Il a dit ce qu'il a vu.",
                Trait.TeteEnBas, 0, "Tête en bas", "Les tours pairs, il est à l'envers : la moitié de chaque coup revient à celui qui frappe. Les tours impairs, il prend moitié plus.",
                M(MoveOp.Stigma, 1), M(MoveOp.Attack, 25), M(MoveOp.AttackAll, 11), M(MoveOp.Attack, 13, 2), M(MoveOp.Armor, 40));
            {
                Foe l = Guardian(c, "la_lune", "La Lune", 900, "Boss. Elle ne montre jamais la même face. Seul le Hibou voit ce qu'elle prépare.",
                    Trait.Phases, 0, "Lune noire", "Un tour sur trois, les Attaques ne lui font rien : seules les Marques la rongent. Ses intentions sont cachées.",
                    M(MoveOp.AttackAll, 13), M(MoveOp.Attack, 32), M(MoveOp.Numb, 1), M(MoveOp.Attack, 15, 2), M(MoveOp.Armor, 45), M(MoveOp.AttackAll, 17))
                    .Enrage(40, M(MoveOp.AttackAll, 20), M(MoveOp.Attack, 42), M(MoveOp.Dissonance), M(MoveOp.Attack, 20, 2));
                l.HiddenIntent = true;
            }

            // ===== III · Le Jardin : rien ne doit dépasser, rien ne doit changer =====
            Angel(c, "jardinier", "Chérubin Jardinier", 95, "Il taille tout à la même hauteur. Vous compris.",
                Trait.Taille, 0, "La Taille", "Avant de frapper, il ramène l'Armure de tous les héros à celle du moins protégé. Protégez-vous ensemble, ou pas du tout.",
                M(MoveOp.Attack, 11), M(MoveOp.Attack, 6, 2), M(MoveOp.Armor, 14));
            Angel(c, "raccrocheur", "Le Raccrocheur", 150, "Les fruits tombent. Il les raccroche. Les anges aussi.",
                Trait.Raccroche, 40, "Rien n'est arrivé", "À chaque tour, il relève un ange tombé avec 40 % de ses PV. Tuez-le d'abord, ou tout le monde le même tour.",
                M(MoveOp.Attack, 10), M(MoveOp.Armor, 15), M(MoveOp.Attack, 12));
            Angel(c, "piquet", "Le Piquet", 105, "Un écriteau planté dans l'allée. Sous le nom, un autre, gratté.",
                Trait.Etiquette, 0, "L'Étiquette", "Un tour les Attaques coûtent 1 de plus, le tour suivant les Parades. C'est écrit dessus.",
                M(MoveOp.Attack, 12), M(MoveOp.Stigma, 1), M(MoveOp.Attack, 15));
            Guardian(c, "amoureux", "L'Amoureux", 560, "Élite. L'archer vise encore l'endroit où se tenaient trois personnages.",
                Trait.Preference, 0, "Le Préféré", "Il s'éprend du héros qui l'a le plus blessé au tour d'avant : il le frappe moitié plus fort, et celui-là ne le blesse plus qu'à moitié. Relayez-vous.",
                M(MoveOp.Attack, 28), M(MoveOp.Attack, 15, 2), M(MoveOp.HealAllies, 40), M(MoveOp.Attack, 32), M(MoveOp.Numb, 1));
            Guardian(c, "vivant", "Le Vivant", 760, "Boss. Quatre faces, une épée de feu qui tourne. Il garde le Jardin fermé.",
                Trait.QuatreFaces, 36, "Quatre Faces", "Une face par tour. Le Lion blesse qui le frappe. Le Bœuf se cuirasse. L'Aigle ne sent pas les coups de moins de 9. La Tache prend moitié plus : c'est là qu'il faut tout lâcher.",
                M(MoveOp.Attack, 15, 2), M(MoveOp.Strengthen, 2), M(MoveOp.AttackAll, 14), M(MoveOp.Attack, 34), M(MoveOp.AttackAll, 9, 2), M(MoveOp.Attack, 20))
                .Enrage(35, M(MoveOp.AttackAll, 19), M(MoveOp.Attack, 20, 2), M(MoveOp.AttackAll, 12, 2), M(MoveOp.Attack, 42));

            // ===== IV · La Mer de Verre : on vous voit, on vous compte, on vous renvoie votre image =====
            Angel(c, "reflet", "Le Reflet", 125, "Plus grand que vous, et debout. Il suit avec un léger retard.",
                Trait.Reflet, 0, "Votre image", "Chaque Reflet est celui d'un héros : il le frappe moitié plus fort, et seul ce héros le blesse pleinement (les autres, moitié).",
                M(MoveOp.Attack, 12), M(MoveOp.Attack, 15), M(MoveOp.Armor, 12));
            Angel(c, "harpe", "La Harpe sans Cordes", 150, "On a retiré les cordes, proprement. Elle joue quand même.",
                Trait.Corde, 1, "Corde manquante", "Tant qu'elle est debout, chaque héros a 1 énergie de moins. Elle ne frappe presque jamais.",
                M(MoveOp.Wait), M(MoveOp.Wait), M(MoveOp.AttackAll, 6));
            Angel(c, "braise", "La Braise", 85, "Prise dans le verre depuis toujours. Elle n'attend qu'un choc.",
                Trait.Braise, 10, "Éclat", "En mourant, elle éclate : sur toute la table, et sur les autres anges. Choisissez le moment.",
                M(MoveOp.Attack, 10), M(MoveOp.Strengthen, 3), M(MoveOp.Attack, 12));
            Angel(c, "guetteur", "Le Guetteur", 85, "Un Delta de la Vigie, posé sur le verre comme une mouette, tourné vers le bas.",
                Trait.Compte, 3, "Silence. On vous voit.", "Au-delà de 3 cartes dans le tour, chaque carte coûte 1 PV à celui qui la joue, pour chaque Guetteur debout.",
                M(MoveOp.Attack, 11), M(MoveOp.Armor, 14), M(MoveOp.Attack, 6, 2), M(MoveOp.Numb, 1));
            Guardian(c, "seraphin", "Le Séraphin", 860, "Boss. Six ailes : deux sur les yeux, deux sur les pieds, deux pour vous. Une braise à la main.",
                Trait.None, 0, "Ton péché est expié", "Il tend des Braises : une carte qui coûte 1 à éteindre. Gardée en main à la fin du tour, elle brûle toute la table. Tout le monde voit qui l'a gardée.",
                M(MoveOp.AttackAll, 6, 3), new Move { Op = MoveOp.Ember, Amount = 1 }, M(MoveOp.Attack, 34), M(MoveOp.Armor, 55), new Move { Op = MoveOp.Ember, Amount = 2 }, M(MoveOp.AttackAll, 17))
                .Enrage(35, new Move { Op = MoveOp.Ember, Amount = 2 }, M(MoveOp.AttackAll, 8, 3), M(MoveOp.Attack, 42), new Move { Op = MoveOp.Ember, Amount = 3 }, M(MoveOp.AttackAll, 21));

            // ===== V · La Cité aux Douze Portes : guichets, registres, tampons =====
            Angel(c, "gomme", "Le Greffier", 140, "Raye des noms dans le Livre de Vie. Dessous, on lit encore.",
                Trait.Rature, 0, "Rature", "La première carte que la table joue à chaque tour est rayée : elle est épuisée pour ce combat. Choisissez laquelle sacrifier.",
                M(MoveOp.Attack, 14), M(MoveOp.Attack, 17), M(MoveOp.Purge));
            Angel(c, "guichetier", "Le Guichetier", 200, "Derrière sa vitre. Il n'est pas contre vous. Il lui manque une pièce.",
                Trait.Formulaire, 3, "En trois exemplaires", "Tant que trois héros différents ne l'ont pas frappé dans le tour, les coups ne lui font que 2. Ensuite, le dossier est complet jusqu'à la fin du tour.",
                M(MoveOp.Attack, 15), M(MoveOp.Stamp), M(MoveOp.Attack, 18));
            Angel(c, "tamponneur", "Le Tamponneur", 120, "Un tampon, une main, et rien d'autre.",
                Trait.None, 0, "REFUSÉ", "Il tamponne vos meilleures cartes : elles coûtent 1 de plus jusqu'à la fin du combat.",
                M(MoveOp.Stamp), M(MoveOp.Attack, 13), M(MoveOp.Stamp), M(MoveOp.Attack, 16));
            Angel(c, "oeil", "L'Œil Fermé", 165, "Un habitant de la Cité. On lui a essuyé toute larme.",
                Trait.Sommeil, 0, "Ne pas réveiller", "Il dort et ne fait rien tant qu'on ne le touche pas. Le moindre dégât le réveille, et il frappe très fort. Gare aux cartes qui touchent tout le monde.",
                M(MoveOp.Attack, 24), M(MoveOp.Attack, 13, 2), M(MoveOp.AttackAll, 14));
            Guardian(c, "papesse", "La Papesse", 600, "Élite. Une robe vide assise, le Livre de Vie ouvert à votre page.",
                Trait.Registre, 8, "Le Livre de Vie", "Elle frappe de 1 plus fort pour chaque carte épuisée par la table dans ce combat (8 au plus), et elle raye elle-même vos cartes.",
                M(MoveOp.Attack, 28), M(MoveOp.Erase), M(MoveOp.AttackAll, 14), M(MoveOp.Erase), M(MoveOp.Attack, 16, 2), M(MoveOp.Armor, 45));
            Guardian(c, "justice", "La Justice", 740, "Boss. L'Accusateur, à son pupitre : une balance, une épée, votre dossier.",
                Trait.Balance, 2, "La Balance", "À la fin de chaque tour, elle compare le héros qui a joué le plus de cartes à celui qui en a joué le moins : 2 dégâts à chacun par carte d'écart. Jouez à parts égales.",
                M(MoveOp.Dissonance), M(MoveOp.Attack, 32), M(MoveOp.Stamp), M(MoveOp.AttackAll, 15), M(MoveOp.Purge), M(MoveOp.Attack, 18, 2))
                .Enrage(35, M(MoveOp.AttackAll, 18), M(MoveOp.Attack, 38), M(MoveOp.Dissonance), M(MoveOp.Attack, 19, 2));

            // ===== VI · Salem : presque plus rien sur la page, et tout ce qu'on a appris =====
            Angel(c, "convive", "Le Convive", 95, "Un possédé d'avant, assis, sans bouche. Il se pousse pour vous faire de la place.",
                Trait.Politesse, 0, "Après vous", "À la fin du tour, il prend la moitié de l'Armure du héros le mieux protégé, et il la garde.",
                M(MoveOp.Attack, 13), M(MoveOp.Attack, 16), M(MoveOp.Stigma, 1));
            Angel(c, "blanc", "Le Blanc", 115, "Un coup de gomme qui marche. Derrière lui, la page est propre.",
                Trait.Blanc, 0, "Page blanche", "Tant qu'il est debout, les intentions de tous les anges sont effacées. Seul le Hibou les lit encore.",
                M(MoveOp.Attack, 12), M(MoveOp.JamAll, 1), M(MoveOp.Attack, 16));
            {
                Foe t = Guardian(c, "tablee", "La Tablée", 500, "Élite. Les anciens possédés, assis, le couvert mis. Personne ne dit ce qu'il va faire.",
                    Trait.Tablee, 2, "On se pousse", "Chaque Voix sans auteur lui donne 2 Force. À chaque tiers de ses PV perdu, un Convive se lève de table.",
                    M(MoveOp.Shadow), M(MoveOp.AttackAll, 15), M(MoveOp.Attack, 34), M(MoveOp.Shadow), M(MoveOp.Strengthen, 3), M(MoveOp.Attack, 17, 2));
                t.HiddenIntent = true; t.SummonEveryPercent = 34; t.SummonId = "convive";
            }
            // ===== Le sous-boss : la main qu'on voit sur l'écran du chemin (demande de Loïc) =====
            Foe main = Guardian(c, "main_dieu", "La Main de Dieu", 760, "Sous-boss. La main qui poussait vos pions sur le chemin. Elle a fini de montrer la route.",
                Trait.CinqDoigts, 70, "Cinq Doigts", "Un doigt par tour, dans l'ordre, et chaque doigt a son coup : le Pouce écrase le héros le plus solide, l'Index enferme un héros, le Majeur balaie toute la table, l'Annulaire la protège et la renforce, l'Auriculaire donne trois pichenettes au plus fragile. Chaque cinquième de ses PV perdu lui replie un doigt, en partant du petit : son coup ne revient plus, et s'il allait tomber ce tour, il est annulé. Au dernier doigt, elle ferme le poing et frappe toute la table à chaque tour. Enfermé : le héros ne joue plus et ne reçoit plus de coups, jusqu'à ce que la table ait assez blessé la Main (deux tours au plus).",
                // Dans l'ordre des doigts : Pouce, Index, Majeur, Annulaire, Auriculaire. Le poing frappe pour TraitValue.
                M(MoveOp.Attack, 90), M(MoveOp.Point), M(MoveOp.AttackAll, 44), M(MoveOp.Armor, 40), M(MoveOp.Attack, 16, 3));
            // Exception voulue à « un ange frappe toute la table » : le Pouce et l'Auriculaire ne visent qu'un héros (demande de Loïc : un coup différent par doigt).
            main.Pattern[0].Op = MoveOp.Attack; main.Pattern[4].Op = MoveOp.Attack;
            // La Révélation en duel (ArcanaDuel.cs) : le corps du révélé et l'ombre d'un héros. Ils ne font rien d'eux-mêmes.
            c.Add(new Foe { Unstoppable = true, Id = ArcanaDuel.BodyFoe, Name = "Le possédé révélé", Hp = 1, Text = "Un héros, et quelque chose dedans. Il joue son propre deck.", Pattern = { M(MoveOp.Wait) },
                RuleName = "Son propre deck", Rule = "Il joue ses cartes à lui, après votre tour. Vos coups passent par son Armure." });
            c.Add(new Foe { Unstoppable = true, Id = ArcanaDuel.ShadeFoe, Name = "Un héros", Hp = 1, Text = "Celui que tu as trahi.", Pattern = { M(MoveOp.Wait) },
                RuleName = "Une ombre", Rule = "Ce que tu lui fais, le vrai héros le prend, à travers ses défenses." });
            c.Add(new Foe { Unstoppable = true, Id = "diable", Name = "Melchisédech", Hp = 1200, Text = "Boss final. Roi de Salem, prêtre sans père ni mère, sans commencement ni fin.",
                Pattern = { M(MoveOp.Attack, 38), M(MoveOp.JamAll, 1), M(MoveOp.AttackAll, 19), M(MoveOp.Shadow), M(MoveOp.Attack, 21, 2), M(MoveOp.Strengthen, 4) },
                EnrageBelowPercent = 35, EnragePattern = { M(MoveOp.AttackAll, 25), M(MoveOp.Attack, 50), M(MoveOp.Shadow), M(MoveOp.Attack, 25, 2) } });
            // L'escorte de Melchisédech au combat final : un Greffier d'avant, qui gomme sans rayer (le combat final a ses propres règles).
            c.Add(new Foe { Id = "scribe", Name = "Le Greffier", Hp = 145, Text = "Raye des noms dans le Livre de Vie.",
                Pattern = { M(MoveOp.Attack, 14), M(MoveOp.Attack, 18), M(MoveOp.Purge) } });

            // ----- Partie courte (prototype) -----
            Meet(c, "marge", "Le Parvis", "Un champ de blé sur une page lignée, des chaussures par paires.", "rongeur", "rongeur", "larve");
            Meet(c, "choeur", "Le Chœur", "Trois pupitres dans les épis, une partition qui s'envole.", "hurleur", "larve", "larve");
            Meet(c, "rature", "Le Greffe", "Un bureau dehors, des registres empilés plus haut que les blés.", "gomme", "rongeur", "hurleur");
            Meet(c, "soupcon", "L'Écho", "Un puits au milieu du champ. On y a crié, ça répond encore.", "ombre", "rongeur", "rongeur");
            { Encounter o = Meet(c, "pendu", "L'Ophanim", "Un cercle parfait dans les blés, vu du dessus.", "pendu", "larve"); o.Elite = true; o.Chest = true; }
            Meet(c, "lune", "Gabriel", "Le haut de l'échelle : la tour foudroyée, deux robes vides qui tombent.", "lune", "ombre"); c.Encounters["lune"].Boss = true; c.Encounters["lune"].Insigne = true;
            Meet(c, "diable", "Melchisédech", "La salle du Trône, vu de dos. Une table mise.", "diable", "scribe").Boss = true;
            {
                Encounter m = Meet(c, "main_de_dieu", "La Main de Dieu", "La carte du chemin, vue de tout près : vos pions renversés, les traits de crayon, et la main qui descend du haut de la page.", "main_dieu");
                m.Elite = true; m.Chest = true;
            }

            // ----- Les six chapitres : trois rencontres normales (a, b, c), un élite, un boss. Trente combats, trente décors. -----
            Ch(c, 1, "a", "Les Glaneurs", "rongeur", "rongeur", "larve").Backdrop = "Les premiers barreaux : des blés mûrs, des vêtements à plat, des chaussures par paires, pointes vers l'échelle.";
            Ch(c, 1, "b", "Le Rappel", "hurleur", "rongeur", "rongeur").Backdrop = "Un mirador en bois au-dessus des épis, un pavillon de trompette à la place de la cloche. Personne ne vient.";
            Ch(c, 1, "c", "La Moisson", "moissonneur", "epouvantail").Backdrop = "Un champ à moitié fauché, des gerbes liées, des épouvantails en robe vide jusqu'à l'horizon.";
            Ch(c, 1, "elite", "L'Ophanim", "pendu", "larve").Backdrop = "Un cercle parfait couché dans les blés, vu de biais. Au-dessus, une traînée blanche : un coup de gomme.";
            Ch(c, 1, "boss", "Gabriel", "lune").Backdrop = "Le haut de l'échelle : la tour foudroyée de Béthel, deux robes vides en train de tomber, le ciel plein d'yeux.";
            Ch(c, 2, "a", "Les Veilleurs", "delta", "delta", "larve").Backdrop = "L'intérieur de la coupole : des étoiles clouées, trois triangles accrochés comme des cadres.";
            Ch(c, 2, "b", "L'Écluse", "eclusier", "ombre", "delta").Backdrop = "Une vanne scellée à la cire, « PROMESSE TENUE », et derrière la vitre l'eau du premier Déluge, immobile.";
            Ch(c, 2, "c", "Les Luminaires", "luminaire", "ombre", "ombre").Backdrop = "Des projecteurs sur des perches, la lune au bout d'un bâton, des trous de clou là où manquent des étoiles.";
            Ch(c, 2, "elite", "Le Pendu", "le_pendu", "delta").Backdrop = "Une corde qui descend du plafond du ciel, et tout le décor à l'envers autour d'elle.";
            Ch(c, 2, "boss", "La Lune", "la_lune", "ombre").Backdrop = "Une lune énorme sur sa perche, un seau sous une fuite, deux chiens de papier qui hurlent.";
            Ch(c, 3, "a", "Les Jardiniers", "jardinier", "jardinier", "jardinier").Backdrop = "Une haie taillée au cordeau, des cisailles plantées dans la pelouse, tout à la même hauteur.";
            Ch(c, 3, "b", "Le Verger", "raccrocheur", "rongeur", "rongeur").Backdrop = "Des arbres en rangs, des fruits rattachés avec de la ficelle, une échelle double.";
            Ch(c, 3, "c", "L'Allée des Noms", "piquet", "jardinier", "larve").Backdrop = "Une allée bordée de petits écriteaux : rat, crapaud, hibou, serpent. Sous chaque nom, un autre, gratté.";
            Ch(c, 3, "elite", "L'Amoureux", "amoureux", "larve").Backdrop = "Une clairière, trois feuilles de figuier par terre, une flèche plantée dans un tronc.";
            Ch(c, 3, "boss", "Le Vivant", "vivant", "jardinier").Backdrop = "La porte de l'orient : la souche sous sa cloche de verre, et l'épée de feu qui tourne toute seule.";
            {
                // Le sous-boss de la partie complète : il barre l'entrée du quatrième ciel, juste après le tribunal.
                Encounter m = Ch(c, 4, "main", "La Main de Dieu", "main_dieu");
                m.Elite = true; m.Chest = true;
                m.Backdrop = "La carte du chemin, vue de tout près : vos pions renversés, les traits de crayon, et la main qui descend du haut de la page.";
            }
            Ch(c, 4, "a", "Les Reflets", "reflet", "reflet", "reflet").Backdrop = "Le verre à perte de vue. Dessous, vos reflets, plus grands, debout, en retard d'un geste.";
            Ch(c, 4, "b", "Les Harpes", "harpe", "hurleur", "braise").Backdrop = "Une forêt de harpes sans cordes plantées dans la glace. Les cordes sont rangées, en pelotes.";
            Ch(c, 4, "c", "Les Braises", "braise", "braise", "delta").Backdrop = "Des braises prises sous le verre, rouges, et des fissures qui partent en étoile.";
            Ch(c, 4, "elite", "La Vigie", "guetteur", "guetteur", "guetteur", "guetteur").Backdrop = "Un poste de garde : des bâtons gravés par paquets de cinq, des jumelles tournées vers le bas.";
            Ch(c, 4, "boss", "Le Séraphin", "seraphin", "braise").Backdrop = "Devant le trône : six ailes en éventail, un brasero, et sous la glace une main à plat contre le verre.";
            Ch(c, 5, "a", "Le Guichet", "guichetier", "gomme").Backdrop = "Une file de poteaux à cordon, un guichet vitré, un distributeur de numéros. Vous avez le 4 000 000 000.";
            Ch(c, 5, "b", "Les Silos", "oeil", "oeil", "tamponneur").Backdrop = "Des silos d'or pâle, pleins d'yeux fermés. Un mouchoir sèche sur un fil.";
            Ch(c, 5, "c", "Le Greffe", "gomme", "gomme", "ombre").Backdrop = "Des rayonnages de registres jusqu'au plafond, une échelle à roulettes, des lignes rayées par pages entières.";
            Ch(c, 5, "elite", "La Papesse", "papesse", "gomme").Backdrop = "Une salle de lecture, un seul pupitre, le Livre ouvert, une lampe qui ne s'éteint pas.";
            Ch(c, 5, "boss", "La Justice", "justice", "tamponneur").Backdrop = "Le prétoire : une balance plus grande que la salle, un pupitre, douze sièges vides.";
            Ch(c, 6, "a", "La Table Mise", "convive", "convive", "convive").Backdrop = "Une table immense, mise. Un coussin sur chaque chaise, à votre taille.";
            Ch(c, 6, "b", "La Page Blanche", "blanc", "braise", "reflet").Backdrop = "Presque plus rien : des traits de construction au crayon, une gomme, des pelures.";
            Ch(c, 6, "c", "Les Vêtements Vides", "blanc", "convive", "oeil").Backdrop = "Un vestiaire sans murs : des habits de prêtre trop grands sur des cintres, des chaussures d'enfant.";
            Ch(c, 6, "elite", "La Tablée", "tablee", "convive").Backdrop = "Le bout de la table : du pain, du vin, des dessins au crayon de couleur sur le pied de la table.";
            Ch(c, 6, "boss", "Melchisédech", "diable", "scribe").Backdrop = "La salle du Trône. On ne le voit que de dos. À sa droite, un siège vide.";
        }

        private const int ShortHp = 110, ShortDamage = 35;

        private static Encounter Meet(ArcanaCatalog c, string id, string name, string backdrop, params string[] foes)
        {
            // Partie courte : decks de départ à peine étoffés, donc des anges un peu moins durs que ceux des chapitres.
            var e = new Encounter { Id = id, Name = name, Backdrop = backdrop, HpPercent = ShortHp, DamagePercent = ShortDamage };
            e.Foes.AddRange(foes);
            c.Add(e);
            return e;
        }
    }
}
