// Fichier écrit par Audio/outils/table_lecteur.py à partir de Audio/voix_off.json. Ne pas modifier à la main.
namespace Deck.Authority
{
    public static class LecteurTable
    {
        /// Un déclencheur : id, priorité (3 passe toujours, 2 si le Lecteur se tait, 1 respecte le temps de repos), chance sur 100.
        public sealed class Trigger { public string id; public int priority; public int chance; public Line[] lines; }
        /// Une réplique : id = nom du fichier son (Resources/Audio/VoixOff/<id>), text = sous-titre, four = seulement à quatre joueurs.
        public sealed class Line { public string id; public string text; public bool four; }

        public static readonly Trigger[] All =
        {
            new Trigger { id = "partie_debut", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "partie_debut_1", four = true, text = "Quatre bêtes, un chemin, et une odeur de pain. J'ai déjà lu cette page. Elle ne s'arrange pas." },
                new Line { id = "partie_debut_2", four = false, text = "On m'a demandé de lire tout ceci à voix haute. Personne n'a précisé pour qui. Allez-y. Je vous regarde." },
                new Line { id = "partie_debut_3", four = true, text = "Vous êtes quatre. L'un de vous a déjà mangé. Les trois autres vont passer la soirée à le chercher au mauvais endroit." },
                new Line { id = "partie_debut_4", four = false, text = "Bienvenue. Rangez vos espoirs dans le casier prévu à cet effet. Il n'y a pas de casier." },
                new Line { id = "partie_debut_5", four = false, text = "Nouvelle lecture. Mêmes bêtes, mêmes erreurs, je suppose. Surprenez-moi. Non, vraiment. Ça me changerait." },
                new Line { id = "partie_debut_6", four = false, text = "Je précise que je ne suis pas de votre côté. Je ne suis du côté de personne. Je suis au pupitre." },
            } },
            new Trigger { id = "partie_reprise", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "partie_reprise_1", four = false, text = "Vous revoilà. La page était à peine sèche." },
                new Line { id = "partie_reprise_2", four = false, text = "Encore vous. J'admire la persévérance. C'est le nom poli de ce que vous faites." },
                new Line { id = "partie_reprise_3", four = false, text = "On reprend au début. Je connais le texte par cœur. Vous, visiblement, toujours pas." },
                new Line { id = "partie_reprise_4", four = false, text = "La dernière fois s'est mal terminée. Je le dis pour ceux qui n'écoutaient pas. C'est-à-dire tout le monde." },
            } },
            new Trigger { id = "classe_rat", priority = 1, chance = 50, lines = new[]
            {
                new Line { id = "classe_rat_1", four = false, text = "Le Rat. Un choix qui en dit long. Je ne dirai pas sur quoi." },
                new Line { id = "classe_rat_2", four = false, text = "Quelqu'un a pris le Rat. Surveillez vos babioles. Et vos attentes." },
            } },
            new Trigger { id = "classe_crapaud", priority = 1, chance = 50, lines = new[]
            {
                new Line { id = "classe_crapaud_1", four = false, text = "Le Crapaud. Gros, lent, couvert d'armure. Enfin quelqu'un qui assume." },
                new Line { id = "classe_crapaud_2", four = false, text = "Quelqu'un a pris le Crapaud. Il encaissera pour vous. Il vous le rappellera." },
            } },
            new Trigger { id = "classe_hibou", priority = 1, chance = 50, lines = new[]
            {
                new Line { id = "classe_hibou_1", four = false, text = "Le Hibou. Celui qui sait tout, et qui le dit trop tard." },
                new Line { id = "classe_hibou_2", four = false, text = "Quelqu'un a pris le Hibou. Il veille. C'est ce qu'on dit quand on ne fait rien." },
            } },
            new Trigger { id = "classe_serpent", priority = 1, chance = 50, lines = new[]
            {
                new Line { id = "classe_serpent_1", four = false, text = "Le Serpent. Personne ne lui fait confiance. Pour une fois, ce ne sera pas à cause du possédé." },
                new Line { id = "classe_serpent_2", four = false, text = "Quelqu'un a pris le Serpent. Il change de peau à chaque combat. D'avis aussi." },
            } },
            new Trigger { id = "classes_choisies", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "classes_choisies_1", four = false, text = "Tout le monde a choisi. Le sort va tomber sur l'un de vous. Faites comme si de rien n'était. Vous ferez ça toute la partie." },
                new Line { id = "classes_choisies_2", four = false, text = "Les rôles sont distribués. Regardez-vous bien. C'est la dernière fois que vous vous faites confiance." },
            } },
            new Trigger { id = "chapitre_echelle", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "chapitre_echelle_1", four = false, text = "L'Échelle. Montée seulement. Ça tombe bien, vous n'aviez nulle part où redescendre." },
                new Line { id = "chapitre_echelle_2", four = false, text = "Des blés, des chaussures, une échelle. On commence doucement. Ça ne durera pas." },
            } },
            new Trigger { id = "chapitre_firmament", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "chapitre_firmament_1", four = false, text = "Le Firmament. Ne touchez pas aux robinets. Je le dis parce que l'un de vous allait le faire." },
                new Line { id = "chapitre_firmament_2", four = false, text = "C'est humide et ça résonne. Parlez moins fort. On vous entend réfléchir." },
            } },
            new Trigger { id = "chapitre_jardin", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "chapitre_jardin_1", four = false, text = "Le Jardin. Ne touchez à rien. On n'a touché à rien. Vous serez les premiers à tout abîmer." },
                new Line { id = "chapitre_jardin_2", four = false, text = "Tout y est parfait depuis toujours. Et puis vous êtes arrivés." },
            } },
            new Trigger { id = "chapitre_mer", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "chapitre_mer_1", four = false, text = "La Mer de Verre. Silence. On vous voit. Moi aussi, d'ailleurs. Ce n'est pas un spectacle." },
                new Line { id = "chapitre_mer_2", four = false, text = "Le sol est une vitre. Ne regardez pas en bas. Vous y êtes déjà passés, et c'était médiocre." },
            } },
            new Trigger { id = "chapitre_cite", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "chapitre_cite_1", four = false, text = "La Douane du Paradis. Rien de souillé n'entrera. Essuyez vos pattes. Toutes." },
                new Line { id = "chapitre_cite_2", four = false, text = "Prenez un numéro. Des millions de guichets, un seul ouvert. Vous n'avez rien à déclarer. Ça va quand même poser un problème." },
            } },
            new Trigger { id = "chapitre_salem", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "chapitre_salem_1", four = false, text = "Salem. C'est prêt. On n'attendait plus que vous. C'est dire où nous en sommes." },
                new Line { id = "chapitre_salem_2", four = false, text = "Dernier étage. Il n'y a presque plus rien sur la page. Essayez de ne pas la salir." },
            } },
            new Trigger { id = "carte_lente", priority = 1, chance = 60, lines = new[]
            {
                new Line { id = "carte_lente_1", four = true, text = "Une seule carte, quatre avis. Prenez votre temps. La page ne va pas se tourner toute seule. Enfin, si. Mais plus tard." },
                new Line { id = "carte_lente_2", four = false, text = "Vous hésitez. C'est touchant. Tous les chemins mènent au même endroit, vous savez. Vers le haut." },
                new Line { id = "carte_lente_3", four = false, text = "Je pourrais lire autre chose en attendant. Non. Je n'ai que vous. Ça donne une idée de ma journée." },
                new Line { id = "carte_lente_4", four = false, text = "Choisissez. N'importe lequel. Vous le regretterez de la même façon." },
            } },
            new Trigger { id = "zone_secrete", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "zone_secrete_1", four = false, text = "Tiens. Cette page n'est pas dans mon exemplaire. Continuez. Faites comme si je n'étais pas là. Je vais faire pareil." },
                new Line { id = "zone_secrete_2", four = false, text = "Vous n'êtes pas censés être ici. Moi non plus. Nous allons tous nous taire. C'est encore ce que vous faites de mieux." },
                new Line { id = "zone_secrete_3", four = false, text = "Un endroit qui n'existe pas. Je le lis quand même. On ne me paie pas pour avoir des doutes." },
            } },
            new Trigger { id = "combat_debut", priority = 1, chance = 35, lines = new[]
            {
                new Line { id = "combat_debut_1", four = false, text = "Des anges. Ils sont polis, ils sont nombreux, et ils ont plus d'yeux que vous d'idées." },
                new Line { id = "combat_debut_2", four = false, text = "Un combat. Rappel : vous avez trois énergies par tour. Certains d'entre vous en gaspillent quatre." },
                new Line { id = "combat_debut_3", four = false, text = "Les revoilà. Tâchez de vous coordonner. Je plaisante. Faites comme d'habitude." },
                new Line { id = "combat_debut_4", four = false, text = "On vous regarde. De partout. Ça ne vous a jamais rendus meilleurs, mais on continue d'essayer." },
                new Line { id = "combat_debut_5", four = false, text = "Piochez. Avec un peu de chance, vous aurez de bonnes cartes. Avec beaucoup de chance, vous saurez quoi en faire." },
                new Line { id = "combat_debut_6", four = false, text = "Un ange annonce ce qu'il va faire avant de le faire. Vous devriez essayer entre vous." },
                new Line { id = "combat_debut_7", four = false, text = "Combat. Je résume la stratégie de la table : chacun pour soi, et on s'étonnera après." },
                new Line { id = "combat_debut_8", four = false, text = "Ils ne vous veulent aucun mal. Ils veulent vous ranger. C'est différent. C'est pire." },
            } },
            new Trigger { id = "combat_elite", priority = 2, chance = 70, lines = new[]
            {
                new Line { id = "combat_elite_1", four = false, text = "Celui-ci est plus gros que les autres. Je le précise au cas où votre plan serait le même." },
                new Line { id = "combat_elite_2", four = false, text = "Une élite. Le mot veut dire qu'elle est meilleure que vous. Ce n'est pas un grand compliment." },
                new Line { id = "combat_elite_3", four = false, text = "Je vous conseille de vous parler, cette fois. Je sais. Je demande beaucoup." },
                new Line { id = "combat_elite_4", four = false, text = "Ah. Ce passage-là. J'aime bien ce passage. Il est court." },
            } },
            new Trigger { id = "gardien", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "gardien_1", four = false, text = "Un boss. C'est le moment où l'on découvre qui a construit son deck, et qui a ramassé des cartes parce qu'elles étaient jolies." },
                new Line { id = "gardien_2", four = true, text = "Respirez. Comptez vos cartes. Comptez-vous. Vous êtes toujours quatre. Profitez-en." },
                new Line { id = "gardien_3", four = false, text = "Voici quelqu'un d'important. Tenez-vous droits. Enfin, comme vous pouvez." },
                new Line { id = "gardien_4", four = false, text = "Je vais lire lentement. Ce passage est généralement le dernier." },
            } },
            new Trigger { id = "gardien_echelle", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "gardien_echelle_1", four = false, text = "Gabriel. Mille yeux, et pas un seul pour vous trouver intéressants." },
                new Line { id = "gardien_echelle_2", four = false, text = "Il a dit : ne crains point. Il le dit à chaque fois. Ça n'a jamais rassuré personne." },
                new Line { id = "gardien_echelle_3", four = true, text = "Gabriel aux Mille Yeux. Vous en avez huit, à vous quatre. Faites le calcul." },
            } },
            new Trigger { id = "gardien_firmament", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "gardien_firmament_1", four = false, text = "La Lune. Elle confirme tout ce qu'on veut. Demandez-lui si vous allez gagner. Vous verrez, elle est charmante." },
                new Line { id = "gardien_firmament_2", four = false, text = "Voici la Lune. Elle est au bout d'une perche. Ne le lui faites pas remarquer." },
            } },
            new Trigger { id = "gardien_jardin", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "gardien_jardin_1", four = false, text = "Le Vivant. Quatre faces, une épée de feu, et un jardin à garder. Vous avez marché sur la pelouse." },
                new Line { id = "gardien_jardin_2", four = false, text = "Il a trois visages. Aucun n'a l'air content de vous voir. J'ai vérifié les trois." },
            } },
            new Trigger { id = "gardien_mer", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "gardien_mer_1", four = false, text = "Le Séraphin. Il se couvre le visage de deux ailes. Ne le prenez pas pour vous. Enfin, si. Un peu." },
                new Line { id = "gardien_mer_2", four = false, text = "Il tient une braise. Il veut vous la poser sur les lèvres. C'est une politesse, chez eux. Déclinez." },
            } },
            new Trigger { id = "gardien_cite", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "gardien_cite_1", four = false, text = "La Justice. Une balance, une épée, un pupitre. Il n'est pas contre vous. Il est au dossier. Le dossier, lui, est contre vous." },
                new Line { id = "gardien_cite_2", four = false, text = "Un collègue. Lui aussi a un pupitre. Le sien sert à quelque chose." },
            } },
            new Trigger { id = "gardien_vaincu", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "gardien_vaincu_1", four = false, text = "Il est à terre. Tous ses yeux sont fermés. Je ne pensais pas lire ça aujourd'hui." },
                new Line { id = "gardien_vaincu_2", four = false, text = "Vous avez battu quelqu'un d'important. Il y aura des papiers à remplir. Pas par vous. Vous ne savez pas remplir." },
                new Line { id = "gardien_vaincu_3", four = false, text = "Le gardien est vaincu. L'étage suivant est ouvert. Je ne vous félicite pas. Ça vous ralentirait." },
                new Line { id = "gardien_vaincu_4", four = false, text = "Bien. Un étage de moins. Ne comptez pas ceux qui restent. Ça gâche." },
            } },
            new Trigger { id = "combat_final", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "combat_final_1", four = true, text = "Nous y voilà. Trois contre un. Vous savez enfin qui c'était. Certains diront qu'ils s'en doutaient. Ils mentent." },
                new Line { id = "combat_final_2", four = false, text = "Melchisedec. Il a fait apporter du pain. C'est la moindre des choses, vu le temps que vous avez mis à monter." },
                new Line { id = "combat_final_3", four = false, text = "Dernière page. L'un de vous est assis de l'autre côté de la table. Il a l'air mieux installé." },
                new Line { id = "combat_final_4", four = false, text = "Je ne vous souhaite pas bonne chance. Ce n'est pas écrit." },
            } },
            new Trigger { id = "gardien_emballe", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "gardien_emballe_1", four = false, text = "Il s'emballe. C'est le signe que vous faisiez quelque chose de bien. Ça ne va pas durer." },
                new Line { id = "gardien_emballe_2", four = false, text = "Ah. Vous l'avez contrarié. Je n'aurais pas fait ça. Mais je ne fais jamais rien." },
                new Line { id = "gardien_emballe_3", four = false, text = "Seconde moitié du combat. La première était la moitié facile. Je vous le dis maintenant." },
            } },
            new Trigger { id = "tour_dernier", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "tour_dernier_1", four = false, text = "Tous ont fini, sauf un. Je ne dirai pas lequel. Tout le monde le regarde déjà." },
                new Line { id = "tour_dernier_2", four = false, text = "Prenez votre temps. Vous avez cinq cartes. C'est vrai que c'est beaucoup, cinq." },
                new Line { id = "tour_dernier_3", four = false, text = "On attend. Les anges attendent. Même eux commencent à trouver ça long, et ils sont éternels." },
                new Line { id = "tour_dernier_4", four = false, text = "Quelqu'un hésite entre deux cartes. Les deux sont mauvaises. Je vous fais gagner du temps." },
                new Line { id = "tour_dernier_5", four = false, text = "Si c'est une stratégie, elle est très lente. Si ce n'en est pas une, elle est très lente aussi." },
                new Line { id = "tour_dernier_6", four = false, text = "Je peux relire le tour d'avant, si vous voulez. Il était aussi long." },
            } },
            new Trigger { id = "tour_dernier_rat", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "tour_dernier_rat_1", four = false, text = "Le Rat réfléchit. C'est nouveau. Laissons-lui le temps de s'habituer." },
            } },
            new Trigger { id = "tour_dernier_crapaud", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "tour_dernier_crapaud_1", four = false, text = "Le Crapaud hésite. Entre une défense et une défense, j'imagine." },
            } },
            new Trigger { id = "tour_dernier_hibou", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "tour_dernier_hibou_1", four = false, text = "Le Hibou médite. Il garde ses cartes pour plus tard. À ce rythme, il n'y aura pas de plus tard." },
            } },
            new Trigger { id = "tour_dernier_serpent", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "tour_dernier_serpent_1", four = false, text = "Le Serpent calcule. Il lui reste de l'énergie, des cartes, et aucune décision." },
            } },
            new Trigger { id = "tour_dernier_poisson", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "tour_dernier_poisson_1", four = false, text = "Le Poisson tourne en rond. Il a déjà oublié que c'était à lui." },
            } },
            new Trigger { id = "tour_dernier_chien", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "tour_dernier_chien_1", four = false, text = "Le Chien attend un ordre. Dites-lui que c'est à lui. Il sera si content." },
            } },
            new Trigger { id = "energie_restante", priority = 1, chance = 25, lines = new[]
            {
                new Line { id = "energie_restante_1", four = false, text = "Il restait de l'énergie sur la table. Je le signale. Je ne juge pas. Si. Je juge." },
                new Line { id = "energie_restante_2", four = false, text = "Fin du tour, et de l'énergie non dépensée. Vous la gardez pour quoi, au juste. Elle ne se garde pas." },
                new Line { id = "energie_restante_3", four = false, text = "Quelqu'un a fini son tour avec de quoi jouer. Je ne dis pas que c'est louche. Je dis que c'est noté." },
            } },
            new Trigger { id = "gros_coup", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "gros_coup_1", four = false, text = "Ça, c'était annoncé. C'était écrit au-dessus de sa tête. En gros." },
                new Line { id = "gros_coup_2", four = false, text = "Aïe. Enfin, aïe pour vous. Moi, je trouve que la page gagne en rythme." },
                new Line { id = "gros_coup_3", four = false, text = "L'ange avait prévenu. Quelqu'un pouvait bloquer. Personne ne l'a fait. C'est beau, une équipe." },
                new Line { id = "gros_coup_4", four = false, text = "Un coup pareil, ça se voyait venir de trois étages plus bas." },
                new Line { id = "gros_coup_5", four = false, text = "Je note : encaisser avec le visage. Technique audacieuse. Peu reprise depuis." },
            } },
            new Trigger { id = "gros_coup_crapaud", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "gros_coup_crapaud_1", four = false, text = "Le Crapaud a tout pris. C'est son travail. Il le fait mal, mais il le fait." },
            } },
            new Trigger { id = "gros_coup_rat", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "gros_coup_rat_1", four = false, text = "Le Rat a pris le coup. Il est petit, pourtant. Il fallait viser." },
            } },
            new Trigger { id = "gros_coup_hibou", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "gros_coup_hibou_1", four = false, text = "Le Hibou l'avait vu venir. Il voit tout venir. Ça ne l'a pas aidé." },
            } },
            new Trigger { id = "gros_coup_serpent", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "gros_coup_serpent_1", four = false, text = "Le Serpent a pris cher. Il muera. C'est ce qu'il fait quand ça va mal. Il mue souvent." },
            } },
            new Trigger { id = "gros_coup_poisson", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "gros_coup_poisson_1", four = false, text = "Le Poisson a pris le coup. Le bocal aussi. C'est surtout le bocal qui m'inquiète." },
            } },
            new Trigger { id = "gros_coup_chien", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "gros_coup_chien_1", four = false, text = "Le Chien a pris le coup. Il remue encore la queue. Il n'a pas compris." },
            } },
            new Trigger { id = "gros_coup_porte", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "gros_coup_porte_1", four = false, text = "Ça, c'était un coup. J'ai entendu des yeux se fermer. Beaucoup d'yeux." },
                new Line { id = "gros_coup_porte_2", four = false, text = "Joli. Je retire une partie de ce que j'ai dit. Une petite partie." },
                new Line { id = "gros_coup_porte_3", four = false, text = "Ça s'est senti jusqu'ici. Et je ne suis qu'une voix." },
                new Line { id = "gros_coup_porte_4", four = false, text = "Quel coup. Recommencez. Non, vraiment. C'est la première fois que je suis content de lire." },
                new Line { id = "gros_coup_porte_5", four = false, text = "Là-haut, quelqu'un vient de poser sa tasse. C'est bon signe. Enfin, pour vous." },
            } },
            new Trigger { id = "gros_coup_porte_rat", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "gros_coup_porte_rat_1", four = false, text = "Le Rat a frappé fort. Il regarde ses pattes. Il n'y croit pas non plus." },
            } },
            new Trigger { id = "gros_coup_porte_crapaud", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "gros_coup_porte_crapaud_1", four = false, text = "Le Crapaud a attaqué. Lui. Je vérifie que c'est bien le même livre." },
            } },
            new Trigger { id = "gros_coup_porte_hibou", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "gros_coup_porte_hibou_1", four = false, text = "Le Hibou gardait ça pour plus tard. Nous sommes plus tard." },
            } },
            new Trigger { id = "gros_coup_porte_serpent", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "gros_coup_porte_serpent_1", four = false, text = "Le Serpent avait un plan. C'était donc ça. Je m'excuse à moitié." },
            } },
            new Trigger { id = "gros_coup_porte_poisson", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "gros_coup_porte_poisson_1", four = false, text = "C'est le Poisson qui a fait ça. Un poisson rouge. Relisez avec moi." },
            } },
            new Trigger { id = "gros_coup_porte_chien", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "gros_coup_porte_chien_1", four = false, text = "Bon chien. Voilà. Je l'ai dit. Ne me le faites pas répéter." },
            } },
            new Trigger { id = "pv_bas", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "pv_bas_1", four = false, text = "Quelqu'un, ici, tient debout par habitude." },
                new Line { id = "pv_bas_2", four = false, text = "Je ne veux inquiéter personne, mais l'un de vous est surtout composé de regrets, à ce stade." },
                new Line { id = "pv_bas_3", four = false, text = "Il serait temps de soigner quelqu'un. Ou de lui dire au revoir. Les deux se défendent." },
                new Line { id = "pv_bas_4", four = true, text = "Il lui reste très peu de vie. Et trois camarades. C'est-à-dire très peu de vie." },
            } },
            new Trigger { id = "heros_tombe", priority = 2, chance = 80, lines = new[]
            {
                new Line { id = "heros_tombe_1", four = true, text = "Un de moins. Vous étiez quatre. C'était écrit page un. Il faut suivre." },
                new Line { id = "heros_tombe_2", four = false, text = "Il est tombé. Il reviendra avec un point de vie et beaucoup de rancune." },
                new Line { id = "heros_tombe_3", four = false, text = "Et voilà. Je l'avais dit. Je ne l'avais pas dit, mais je l'avais pensé très fort." },
                new Line { id = "heros_tombe_4", four = false, text = "Quelqu'un vient de tomber. Regardez bien qui n'a pas l'air surpris." },
                new Line { id = "heros_tombe_5", four = true, text = "Une bête à terre. Les trois autres font semblant d'avoir tout tenté." },
            } },
            new Trigger { id = "heros_tombe_crapaud", priority = 2, chance = 80, lines = new[]
            {
                new Line { id = "heros_tombe_crapaud_1", four = false, text = "Le Crapaud est tombé. Celui qui devait encaisser pour tout le monde. Vous voilà bien." },
            } },
            new Trigger { id = "heros_tombe_rat", priority = 2, chance = 80, lines = new[]
            {
                new Line { id = "heros_tombe_rat_1", four = false, text = "Le Rat est tombé. Ses babioles sont à qui veut. Personne ne veut." },
            } },
            new Trigger { id = "heros_tombe_hibou", priority = 2, chance = 80, lines = new[]
            {
                new Line { id = "heros_tombe_hibou_1", four = false, text = "Le Hibou est tombé. Il veillait sur vous. Personne ne veillait sur lui. C'est d'une logique." },
            } },
            new Trigger { id = "heros_tombe_serpent", priority = 2, chance = 80, lines = new[]
            {
                new Line { id = "heros_tombe_serpent_1", four = false, text = "Le Serpent est tombé. Cette fois, ce n'est pas une mue. J'ai vérifié." },
            } },
            new Trigger { id = "heros_tombe_poisson", priority = 2, chance = 80, lines = new[]
            {
                new Line { id = "heros_tombe_poisson_1", four = false, text = "Le Poisson est tombé. Il flotte sur le dos. Ça ne veut rien dire. Enfin, si." },
            } },
            new Trigger { id = "heros_tombe_chien", priority = 2, chance = 80, lines = new[]
            {
                new Line { id = "heros_tombe_chien_1", four = false, text = "Le Chien est tombé. Il faisait déjà le mort très bien. Là, c'est mieux." },
            } },
            new Trigger { id = "armure_perdue", priority = 1, chance = 30, lines = new[]
            {
                new Line { id = "armure_perdue_1", four = false, text = "Beaucoup d'armure. Contre rien du tout. La prudence est une vertu. Ici, elles finissent toutes mal." },
                new Line { id = "armure_perdue_2", four = false, text = "Personne ne vous attaquait. Vous vous êtes protégé quand même. On n'est jamais trop seul." },
                new Line { id = "armure_perdue_3", four = false, text = "Toute cette armure pour un ange qui regardait ailleurs." },
            } },
            new Trigger { id = "acharnement", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "acharnement_1", four = false, text = "Il ne lui restait presque rien. Vous avez tout mis. Le message est passé." },
                new Line { id = "acharnement_2", four = false, text = "C'était beaucoup. Il était déjà en train de partir." },
                new Line { id = "acharnement_3", four = false, text = "La prochaine fois, gardez-en pour le suivant. Il y a toujours un suivant." },
            } },
            new Trigger { id = "grand_arcane", priority = 2, chance = 40, lines = new[]
            {
                new Line { id = "assaut_1", four = false, text = "L'Assaut général. Tout le monde a marqué le même ange, au bon moment. Je relis. Oui. C'est bien vous. C'est écrit." },
                new Line { id = "grand_arcane_2", four = false, text = "Vous vous êtes coordonnés. Je ne sais pas quoi dire. Ça ne m'arrive jamais." },
                new Line { id = "grand_arcane_3", four = false, text = "Bien. Voilà. Ne me regardez pas comme ça. J'ai dit bien. Une fois." },
                new Line { id = "grand_arcane_5", four = false, text = "C'était presque beau. Je retire presque. Non. Je le laisse." },
                new Line { id = "assaut_2", four = false, text = "Un Assaut général. Si l'un de vous sabote cette table, il s'y prend très mal." },
            } },
            new Trigger { id = "grand_arcane_rate", priority = 2, chance = 60, lines = new[]
            {
                new Line { id = "grand_arcane_rate_1", four = false, text = "Il manquait un Présage. Un seul. Quelqu'un ne l'avait pas pioché, sans doute. C'est toujours la faute de la pioche." },
                new Line { id = "grand_arcane_rate_2", four = false, text = "On y était presque. Presque, c'est le mot préféré de cette table." },
                new Line { id = "grand_arcane_rate_3", four = false, text = "Le Grand Arcane n'aura pas lieu. Ne cherchez pas le coupable. Si. Cherchez. C'est le jeu." },
            } },
            new Trigger { id = "entraide", priority = 1, chance = 15, lines = new[]
            {
                new Line { id = "entraide_1", four = false, text = "Il a aidé un camarade. Par bonté. Ou pour qu'on s'en souvienne au tribunal." },
                new Line { id = "entraide_2", four = false, text = "Un geste généreux. Notez-le. Ce genre de chose sert d'alibi, plus tard." },
                new Line { id = "entraide_3", four = false, text = "De l'entraide. Comme c'est suspect." },
            } },
            new Trigger { id = "voix_murmure", priority = 1, chance = 30, lines = new[]
            {
                new Line { id = "voix_murmure_1", four = false, text = "Une voix a murmuré. Ce n'était pas moi. Moi, je parle distinctement." },
                new Line { id = "voix_murmure_2", four = false, text = "Une voix murmure. Peut-être l'un de vous. Peut-être pas. Je sais lequel des deux. Je garde ça pour moi." },
                new Line { id = "voix_murmure_3", four = false, text = "Encore un murmure. Vous vous regardez tous. C'est exactement ce qu'il voulait. S'il existe." },
            } },
            new Trigger { id = "combat_long", priority = 1, chance = 100, lines = new[]
            {
                new Line { id = "combat_long_1", four = false, text = "Ce combat s'éternise. Je précise que les anges ne se fatiguent pas. Vous, si. Ça s'entend." },
                new Line { id = "combat_long_2", four = false, text = "Ce combat dure. J'ai lu des chapitres entiers plus courts que ce tour." },
                new Line { id = "combat_long_3", four = false, text = "Vous y êtes encore. Eux aussi. À ce stade, c'est une colocation." },
                new Line { id = "combat_long_4", four = false, text = "On m'avait promis une demi-heure. Environ." },
            } },
            new Trigger { id = "crapaud_armure", priority = 1, chance = 30, lines = new[]
            {
                new Line { id = "crapaud_armure_1", four = false, text = "Le Crapaud se protège. Encore. Un jour il attaquera, et ce sera un événement." },
                new Line { id = "crapaud_armure_2", four = false, text = "Le Crapaud garde son armure. Il la garde très bien. Les autres, moins." },
            } },
            new Trigger { id = "crapaud_provoque", priority = 1, chance = 30, lines = new[]
            {
                new Line { id = "crapaud_provoque_1", four = false, text = "Le Crapaud provoque un ange. C'est courageux. C'est le mot qu'on emploie juste avant regrettable." },
            } },
            new Trigger { id = "rat_babioles", priority = 1, chance = 30, lines = new[]
            {
                new Line { id = "rat_babioles_1", four = false, text = "Le Rat a joué beaucoup de cartes. Aucune ne faisait grand-chose. C'était très animé." },
                new Line { id = "rat_babioles_2", four = false, text = "Encore une babiole. Le Rat joue comme on vide ses poches." },
            } },
            new Trigger { id = "rat_gage", priority = 1, chance = 20, lines = new[]
            {
                new Line { id = "rat_gage_1", four = false, text = "Le Rat pose un Gage. Il parie sur la fin de quelqu'un d'autre. Enfin un qui a compris le jeu." },
            } },
            new Trigger { id = "hibou_passif", priority = 1, chance = 30, lines = new[]
            {
                new Line { id = "hibou_passif_1", four = false, text = "Le Hibou garde ses cartes pour plus tard. Ce n'est plus une main, c'est une collection." },
                new Line { id = "hibou_passif_2", four = false, text = "Le Hibou n'a presque rien joué. Il attend le bon moment. Il l'attend depuis le début." },
            } },
            new Trigger { id = "hibou_benit", priority = 1, chance = 20, lines = new[]
            {
                new Line { id = "hibou_benit_1", four = false, text = "Le Hibou bénit un camarade. Au hasard, je crois. La bénédiction aussi a l'air surprise." },
            } },
            new Trigger { id = "hibou_intention", priority = 1, chance = 30, lines = new[]
            {
                new Line { id = "hibou_intention_1", four = false, text = "Le Hibou voit ce que l'ange prépare. Il va vous le dire. Ou pas. Fiez-vous à lui. Vous n'avez que ça." },
            } },
            new Trigger { id = "serpent_mue", priority = 1, chance = 20, lines = new[]
            {
                new Line { id = "serpent_mue_1", four = false, text = "Le Serpent brûle une carte. Elle ne reviendra pas. Il a l'air sûr de lui. Il a toujours l'air sûr de lui." },
            } },
            new Trigger { id = "serpent_brulure", priority = 1, chance = 20, lines = new[]
            {
                new Line { id = "serpent_brulure_1", four = false, text = "Du poison. Le Serpent ne tue personne, il attend que ça se fasse. C'est une forme de politesse." },
            } },
            new Trigger { id = "serpent_x", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "serpent_x_1", four = false, text = "Le Serpent a tout dépensé dans un seul sort. On appelle ça un plan, quand ça marche." },
            } },
            new Trigger { id = "poisson_bulle", priority = 1, chance = 20, lines = new[]
            {
                new Line { id = "poisson_bulle_1", four = false, text = "Le Poisson souffle une bulle. Contre un ange. J'ai relu la phrase deux fois." },
            } },
            new Trigger { id = "chien_mord", priority = 1, chance = 20, lines = new[]
            {
                new Line { id = "chien_mord_1", four = false, text = "Le Chien a mordu un ange. On lui avait dit non. Il a entendu oui." },
            } },
            new Trigger { id = "victoire", priority = 1, chance = 50, lines = new[]
            {
                new Line { id = "victoire_1", four = false, text = "Vous avez gagné. Je relis la phrase. Elle est correcte." },
                new Line { id = "victoire_2", four = false, text = "Victoire. Ne vous habituez pas." },
                new Line { id = "victoire_3", four = false, text = "Les anges sont à terre, les yeux fermés. Vous êtes debout, les yeux ouverts. Ça ne prouve rien." },
                new Line { id = "victoire_4", four = true, text = "C'est gagné. Chacun de vous pense que c'est grâce à lui. Trois d'entre vous se trompent. Peut-être quatre." },
                new Line { id = "victoire_5", four = false, text = "Bien joué. Je dis ça à la table. Individuellement, ce serait malhonnête." },
                new Line { id = "victoire_6", four = false, text = "Fin du combat. Choisissez un souvenir. Prenez le plus beau, comme d'habitude. Ne lisez surtout pas ce qu'il fait." },
                new Line { id = "victoire_7", four = false, text = "Vous avez gagné. C'est une mauvaise nouvelle pour l'un d'entre vous. Il sourit quand même. Regardez." },
                new Line { id = "victoire_8", four = false, text = "Suivant." },
            } },
            new Trigger { id = "victoire_juste", priority = 2, chance = 80, lines = new[]
            {
                new Line { id = "victoire_juste_1", four = false, text = "Vous appelez ça une victoire. Soit. Moi, j'appelle ça un sursis. Mais c'est vous qui tenez les cartes." },
                new Line { id = "victoire_juste_2", four = false, text = "Gagné. De justesse. À la prochaine page, il n'y aura plus de justesse." },
                new Line { id = "victoire_juste_3", four = false, text = "Vous avez survécu. Le verbe est exact. Je n'en choisirais pas un plus flatteur." },
                new Line { id = "victoire_juste_4", four = false, text = "C'était laid. Ça compte quand même. C'est tout le charme de ce livre." },
            } },
            new Trigger { id = "victoire_propre", priority = 2, chance = 80, lines = new[]
            {
                new Line { id = "victoire_propre_1", four = false, text = "Rapide. Propre. Je cherche une remarque. Laissez-moi un instant. Non. Rien. C'est agaçant." },
                new Line { id = "victoire_propre_2", four = true, text = "Pas une égratignure. Qui êtes-vous, et qu'avez-vous fait des quatre autres." },
                new Line { id = "victoire_propre_3", four = false, text = "Déjà fini. Les anges n'ont pas eu le temps d'être polis." },
            } },
            new Trigger { id = "butin_rien", priority = 1, chance = 50, lines = new[]
            {
                new Line { id = "butin_rien_1", four = false, text = "Il n'a rien pris. Trois souvenirs offerts, et rien. Il préfère ne pas se souvenir. Je le comprends." },
                new Line { id = "butin_rien_2", four = false, text = "Aucune carte. C'est de la discipline, ou de la bouderie. D'ici, on ne distingue pas." },
            } },
            new Trigger { id = "butin_lent", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "butin_lent_1", four = false, text = "Trois cartes. Vous n'en prenez qu'une. Ce n'est pas un mariage. Choisissez." },
                new Line { id = "butin_lent_2", four = false, text = "Quelqu'un lit les cartes. Toutes. En entier. C'est bien la première fois." },
            } },
            new Trigger { id = "defaite", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "defaite_1", four = false, text = "Voilà. Tout le monde est tombé. Retour à la marge. Je referme." },
                new Line { id = "defaite_2", four = false, text = "C'est fini. Je le savais dès la page un, mais on m'a demandé de tout lire." },
                new Line { id = "defaite_3", four = true, text = "Quatre bêtes, aucune debout. L'un de vous a gagné, d'ailleurs. Félicitez-le. Vous saurez enfin qui c'est." },
                new Line { id = "defaite_4", four = false, text = "Défaite. Ne soyez pas tristes. Il reste toujours un reste. C'est écrit en tout petit." },
                new Line { id = "defaite_5", four = false, text = "Vous êtes tombés. Ensemble. C'est la seule chose que vous aurez réussie en équipe." },
                new Line { id = "defaite_6", four = false, text = "Fin. On passe la gomme. Soufflez sur les pelures en sortant." },
            } },
            new Trigger { id = "vote_ouvert", priority = 1, chance = 50, lines = new[]
            {
                new Line { id = "vote_ouvert_1", four = true, text = "Un vote. Mon moment préféré. Quatre bêtes qui découvrent qu'elles ne sont d'accord sur rien." },
                new Line { id = "vote_ouvert_2", four = false, text = "Vous allez voter. Parlez-vous d'abord. Mentez-vous, plutôt. C'est plus honnête." },
                new Line { id = "vote_ouvert_3", four = false, text = "Ne jugez point. Votez quand même. Ce n'est pas de moi. C'est affiché partout." },
                new Line { id = "vote_ouvert_4", four = false, text = "Une décision collective. Qu'est-ce qui pourrait mal tourner. À part l'un de vous." },
                new Line { id = "vote_ouvert_5", four = false, text = "Écoutez bien qui plaide pour quoi. Vous ne retiendrez rien, mais ça vous occupera." },
            } },
            new Trigger { id = "vote_lent", priority = 1, chance = 50, lines = new[]
            {
                new Line { id = "vote_lent_1", four = false, text = "On attend un bulletin. Un seul. Quelqu'un pèse le pour, le contre, et sa couverture." },
                new Line { id = "vote_lent_2", four = false, text = "Vous débattez. C'est bien. Aucun de vous n'écoute, mais le volume est là." },
                new Line { id = "vote_lent_3", four = false, text = "Ce n'est qu'un vote. Vous en raterez d'autres." },
                new Line { id = "vote_lent_4", four = false, text = "Je peux voter à votre place. Non. Je ne peux pas. J'aurais mieux voté, c'est tout." },
                new Line { id = "vote_lent_5", four = false, text = "Le temps passe. Celui qui hésite a l'air coupable. Celui qui n'hésite pas aussi. Bon courage." },
            } },
            new Trigger { id = "vote_egalite", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "vote_egalite_1", four = true, text = "Deux contre deux. Une table coupée en deux. Ici, c'est presque une tradition." },
                new Line { id = "vote_egalite_2", four = false, text = "Égalité. Il va falloir trancher. J'aime bien ce mot." },
                new Line { id = "vote_egalite_3", four = true, text = "Deux pour, deux contre. Et dans l'un des deux camps, quelqu'un sourit. Je ne dis pas lequel. Je ne sais pas sourire." },
                new Line { id = "vote_egalite_4", four = false, text = "Vous n'êtes d'accord sur rien. C'est la première chose que vous faites ensemble." },
                new Line { id = "vote_egalite_5", four = false, text = "Moitié, moitié. Vous aviez une chance sur deux de vous entendre, et vous l'avez prise à l'envers." },
                new Line { id = "vote_egalite_6", four = false, text = "Égalité parfaite. Vous êtes aussi nombreux à avoir tort qu'à avoir raison." },
            } },
            new Trigger { id = "vote_eparpille", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "vote_eparpille_1", four = false, text = "Autant d'avis que de bêtes. Ce n'est plus un vote, c'est une liste." },
                new Line { id = "vote_eparpille_2", four = false, text = "Personne n'est d'accord avec personne. Le possédé n'a même pas eu à travailler." },
            } },
            new Trigger { id = "vote_desaccord", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "vote_desaccord_1", four = false, text = "Vous n'êtes pas d'accord. Je note. Je note toujours. Ça fera un joli dossier pour le tribunal." },
                new Line { id = "vote_desaccord_2", four = false, text = "Des avis différents. Chez vous, ça s'appelle un débat. Chez nous, ça s'appelle un indice." },
                new Line { id = "vote_desaccord_3", four = false, text = "Le vote est passé. Pas à l'unanimité. Quelqu'un, ici, voulait autre chose. Il s'en souviendra. Vous aussi, j'espère." },
                new Line { id = "vote_desaccord_4", four = false, text = "La majorité a parlé. Elle a souvent tort, mais elle a parlé plus fort." },
            } },
            new Trigger { id = "vote_3_1", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "vote_3_1_1", four = false, text = "Trois d'accord, un contre. Soit il sait quelque chose, soit il ne sait rien. Dans les deux cas, méfiance." },
                new Line { id = "vote_3_1_2", four = false, text = "Un seul a voté autrement. Du courage, de la bêtise, ou une mission. Je vous laisse trier." },
                new Line { id = "vote_3_1_3", four = false, text = "Trois contre un. Le un boude. Les trois se félicitent. Personne n'a relu la question." },
            } },
            new Trigger { id = "vote_3_1_public", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "vote_3_1_public_1", four = false, text = "Trois contre un. Il y en a toujours un. Regardez-le bien. Ou ne le regardez pas. C'est peut-être juste le seul à avoir lu." },
                new Line { id = "vote_3_1_public_2", four = false, text = "Quelqu'un n'est pas d'accord. Retenez son nom. Vous voterez contre lui plus tard, par principe." },
                new Line { id = "vote_3_1_public_3", four = false, text = "Il a voté seul, devant tout le monde. C'est soit très honnête, soit très bien joué. Je vous laisse dans le doute, il vous va bien." },
            } },
            new Trigger { id = "vote_3_1_secret", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "vote_3_1_secret_1", four = false, text = "Trois contre un, à bulletin secret. L'un de vous sait qu'il est le un. Il fait très bien semblant." },
                new Line { id = "vote_3_1_secret_2", four = false, text = "Un bulletin contre. Pas de nom dessus. Vous allez quand même en trouver un. Vous trouvez toujours." },
            } },
            new Trigger { id = "vote_unanime", priority = 2, chance = 70, lines = new[]
            {
                new Line { id = "vote_unanime_1", four = true, text = "Unanimité. Quatre bulletins identiques. Ça ne veut pas dire que vous êtes d'accord. Ça veut dire que l'un de vous est patient." },
                new Line { id = "vote_unanime_2", four = false, text = "Tous d'accord. C'est louche. C'est même la chose la plus louche que vous ayez faite." },
                new Line { id = "vote_unanime_3", four = true, text = "Quatre voix, un seul avis. Je ne pensais pas lire ça un jour. Je le relirai ce soir, pour être sûr." },
                new Line { id = "vote_unanime_4", four = false, text = "Vous avez tous voté pareil. Y compris celui qui voulait le contraire. Bravo à lui." },
            } },
            new Trigger { id = "vote_bloque", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "vote_bloque_1", four = true, text = "Trois oui. Un non. Un seul bulletin, et tout s'arrête. Quelqu'un, ici, a beaucoup de pouvoir et très peu de visage." },
                new Line { id = "vote_bloque_2", four = false, text = "Il suffisait d'être tous d'accord. C'était trop demander. Ça l'a toujours été." },
                new Line { id = "vote_bloque_3", four = false, text = "Quelqu'un a dit non. Peut-être par prudence. Dites-vous ça. Vous dormirez mieux." },
                new Line { id = "vote_bloque_4", four = false, text = "Un refus anonyme. Chacun jure que ce n'est pas lui. Il y a donc un menteur, ou un bulletin très indépendant." },
            } },
            new Trigger { id = "vote_bulletin_en_trop", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "vote_bulletin_en_trop_1", four = true, text = "Cinq bulletins. Quatre votants. Je ne suis pas fort en calcul. Vous non plus, apparemment." },
                new Line { id = "vote_bulletin_en_trop_2", four = false, text = "Il y a un bulletin de trop. Quelqu'un a triché. Rassurez-vous, vous ne saurez jamais qui." },
            } },
            new Trigger { id = "vote_designe", priority = 2, chance = 80, lines = new[]
            {
                new Line { id = "vote_designe_1", four = false, text = "Vous avez pointé quelqu'un du doigt. Ou de la patte. Ça vous vient naturellement, je trouve." },
                new Line { id = "vote_designe_2", four = false, text = "Il a été désigné. À la majorité. C'est le mot qu'on emploie pour ne pas dire : par les autres." },
                new Line { id = "vote_designe_3", four = false, text = "Un petit bouc émissaire, en attendant le grand. Vous vous échauffez." },
            } },
            new Trigger { id = "vote_girouette", priority = 1, chance = 60, lines = new[]
            {
                new Line { id = "vote_girouette_1", four = false, text = "Il a changé d'avis. Deux fois. Les convictions, ici, tiennent moins longtemps que l'armure." },
                new Line { id = "vote_girouette_2", four = false, text = "Par ici, puis par là, puis par ici. Une girouette. Les girouettes, au moins, on sait d'où vient le vent." },
            } },
            new Trigger { id = "tribunal_ouvert", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "tribunal_ouvert_1", four = false, text = "Le tribunal. Salle du petit-déjeuner. Vous allez accuser un ami entre le thé et le café." },
                new Line { id = "tribunal_ouvert_2", four = false, text = "Écrivez un nom. Ou rien. Personne ne voit qui écrit. C'est ce qui rend la chose si agréable." },
                new Line { id = "tribunal_ouvert_3", four = false, text = "C'est l'heure de juger. Vous n'avez aucune preuve. Ça ne vous a jamais arrêtés." },
                new Line { id = "tribunal_ouvert_4", four = true, text = "Rappel : l'un de vous est possédé. Les trois autres jouent seulement mal. La nuance est mince. Bon courage." },
                new Line { id = "tribunal_ouvert_5", four = false, text = "Regardez-vous. Souvenez-vous de qui a mal joué. Tout le monde a mal joué. Voilà qui n'aide pas." },
                new Line { id = "tribunal_ouvert_6", four = false, text = "De la mesure dont vous mesurez. C'est écrit en haut. Vous ne lisez jamais ce qui est écrit en haut." },
            } },
            new Trigger { id = "tribunal_long", priority = 1, chance = 60, lines = new[]
            {
                new Line { id = "tribunal_long_1", four = false, text = "Vous parlez depuis longtemps. Celui qui parle le plus n'a pas forcément quelque chose à cacher. Il a forcément quelque chose à dire, hélas." },
                new Line { id = "tribunal_long_2", four = false, text = "J'entends beaucoup de : je le sens. C'est une preuve, chez vous." },
                new Line { id = "tribunal_long_3", four = false, text = "Quelqu'un se défend très bien. Trop bien. Ou alors juste bien. Vous ne saurez pas. C'est le sel de la chose." },
            } },
            new Trigger { id = "tribunal_rien", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "tribunal_rien_2", four = false, text = "Pas de majorité. Vous n'arrivez même pas à vous mettre d'accord sur qui détester." },
                new Line { id = "tribunal_rien_3", four = false, text = "Personne n'est condamné. Le possédé vous remercie. Il ne le dira pas. Il est occupé à avoir l'air soulagé, comme vous." },
                new Line { id = "tribunal_rien_4", four = false, text = "Des noms partout, une décision nulle part. C'est un tribunal, ou un tirage au sort." },
            } },
            new Trigger { id = "tribunal_rien_deux", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "tribunal_rien_1", four = false, text = "Deux voix ne font pas un jugement. Elles font un soupçon. Vous repartez avec. Il tiendra chaud." },
            } },
            new Trigger { id = "tribunal_rien_chacun", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "tribunal_rien_5", four = false, text = "Vous avez chacun votre coupable. C'est commode. Ça évite de discuter." },
            } },
            new Trigger { id = "tribunal_personne", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "tribunal_personne_1", four = false, text = "Personne n'a écrit de nom. Quelle confiance. Quelle naïveté. Je confonds toujours les deux." },
                new Line { id = "tribunal_personne_2", four = false, text = "Aucun bulletin. Vous vous aimez trop. Ou vous vous craignez trop. Le résultat est le même sur la fiche." },
                new Line { id = "tribunal_personne_3", four = false, text = "Vous n'avez jugé personne. C'est noté. Dans les deux colonnes." },
            } },
            new Trigger { id = "tribunal_erreur", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "tribunal_erreur_1", four = false, text = "Un innocent. Vous avez condamné un innocent. À la majorité. Avec conviction. Je suis presque ému." },
                new Line { id = "tribunal_erreur_2", four = false, text = "Ce n'était pas lui. Il vous l'avait dit. Vous avez trouvé qu'il le disait mal." },
                new Line { id = "tribunal_erreur_3", four = false, text = "Raté. Le possédé a dû trouver ça délicieux. Il n'a rien eu à faire. Vous jugez très bien tout seuls." },
                new Line { id = "tribunal_erreur_4", four = false, text = "Vous avez chassé le mauvais. Il reste parmi vous, avec une malédiction et de très bonnes raisons de vous en vouloir." },
                new Line { id = "tribunal_erreur_5", four = false, text = "Erreur judiciaire. La première. Je ne compte pas les suivantes, je n'ai que deux mains." },
                new Line { id = "tribunal_erreur_6", four = false, text = "Ce n'était pas lui. Présentez vos excuses. Non. Laissez. Vous les feriez mal." },
            } },
            new Trigger { id = "tribunal_juste", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "tribunal_juste_1", four = false, text = "C'était lui. Vous avez trouvé. Je relis. Oui. Ne me demandez pas comment vous avez fait. Vous ne le savez pas non plus." },
                new Line { id = "tribunal_juste_2", four = false, text = "Démasqué. Félicitations. Il tousse, il est délivré, et le sort retombe déjà sur un autre. Vous avez gagné une page." },
                new Line { id = "tribunal_juste_3", four = false, text = "Bravo. Vous aviez raison. Ça vous arrive. Ne changez rien, surtout. Vous ne saviez pas ce que vous faisiez." },
                new Line { id = "tribunal_juste_4", four = true, text = "Il est délivré. C'est donc le seul d'entre vous dont on soit sûr. Les trois autres, en revanche." },
                new Line { id = "tribunal_juste_5", four = false, text = "Trouvé. Et aussitôt remplacé. C'est un poste, voyez-vous. Il est toujours pourvu." },
            } },
            new Trigger { id = "hotel", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "hotel_1", four = false, text = "Le Carole Hotel. Les draps sont propres. Je n'ai pas dit qu'ils étaient à vous." },
                new Line { id = "hotel_2", four = false, text = "Un hôtel. Enfin un endroit où personne ne veut vous ranger. On veut seulement vous faire payer." },
                new Line { id = "hotel_3", four = false, text = "Vous avez une chambre. Ne lisez pas le numéro. Ne demandez pas pourquoi. Dormez." },
                new Line { id = "hotel_4", four = false, text = "Le Carole. Trois étoiles. Deux sont tombées. La troisième hésite." },
                new Line { id = "hotel_5", four = false, text = "Reposez-vous. La tenancière ne vous regardera pas. Elle a ses raisons. Elles sont cousues." },
            } },
            new Trigger { id = "boutique_entree", priority = 1, chance = 60, lines = new[]
            {
                new Line { id = "boutique_entree_1", four = false, text = "Le Colporteur. Un chat. Il vend des mentions. Il ne dit pas d'où elles viennent. Ne demandez pas ce qu'il y a dans les bocaux." },
                new Line { id = "boutique_entree_2", four = false, text = "Achetez quelque chose. Ou regardez les bocaux en faisant semblant de comprendre. Tout le monde fait ça." },
                new Line { id = "boutique_entree_3", four = false, text = "Il propose d'améliorer une carte. Il ne propose pas de vous améliorer, vous. Il connaît ses limites." },
            } },
            new Trigger { id = "boutique_rien", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "boutique_rien_1", four = false, text = "Il n'a rien acheté. Il économise. Pour quoi, on se le demande. Il n'y a pas de chapitre où l'on rembourse." },
                new Line { id = "boutique_rien_2", four = false, text = "Rien. Le chat vous regarde partir. Il ne dit rien. C'est pire." },
            } },
            new Trigger { id = "dime_monte", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "dime_monte_1", four = false, text = "La Dîme monte. Une paupière s'ouvre un peu plus. Ce n'est rien. Il en reste." },
                new Line { id = "dime_monte_2", four = false, text = "Un cran de plus. Je ne vous dis pas ce qui se passe à dix. Continuez comme ça, vous verrez bien." },
                new Line { id = "dime_monte_3", four = false, text = "La Dîme a encore monté. Quelqu'un s'en réjouit. Il a la même tête que vous." },
            } },
            new Trigger { id = "dime_haute", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "dime_haute_1", four = false, text = "Huit crans sur dix. À ce rythme, je range mon pupitre avant la fin du chapitre." },
                new Line { id = "dime_haute_2", four = false, text = "La paupière est presque ouverte. Je vous conseillerais bien de vous dépêcher, mais vous êtes déjà en retard." },
            } },
            new Trigger { id = "fin_restes", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "fin_restes_1", four = false, text = "Vous avez gagné. C'est écrit. Je l'ai relu trois fois. Je ne comprends pas, mais c'est écrit." },
                new Line { id = "fin_restes_2", four = false, text = "Fin. Vous êtes arrivés en haut. Je n'ai plus de page. Je ne sais pas quoi faire de mes mains." },
                new Line { id = "fin_restes_3", four = false, text = "Bravo. Sincèrement. Ne le répétez pas." },
            } },
            new Trigger { id = "fin_melchisedech", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "fin_melchisedech_1", four = true, text = "Le possédé a gagné. Seul contre trois. On lui avait pourtant laissé toutes ses chances de perdre." },
                new Line { id = "fin_melchisedech_2", four = true, text = "Trois contre un, et c'est le un qui reste. Vous aviez l'avantage du nombre. Seulement du nombre." },
                new Line { id = "fin_melchisedech_3", four = false, text = "C'est fini. L'un de vous a très bien joué. Depuis le début. Contre vous." },
            } },
            new Trigger { id = "inactivite", priority = 1, chance = 100, lines = new[]
            {
                new Line { id = "inactivite_1", four = false, text = "Je suis toujours là. Je le précise parce que, pour vous, on se pose la question." },
                new Line { id = "inactivite_2", four = false, text = "Personne ne joue. C'est encore ce que vous faites avec le moins de dégâts." },
                new Line { id = "inactivite_3", four = false, text = "J'attends. J'ai l'éternité. C'est le seul avantage du poste." },
            } },
            new Trigger { id = "depart", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "depart_1", four = false, text = "Vous partez. Bien. Je marque la page. Elle n'en avait pas besoin, vous n'êtes pas allés loin." },
                new Line { id = "depart_2", four = false, text = "À bientôt. Vous reviendrez. Ils reviennent tous. C'est la seule chose qui me fasse peur." },
            } },
            new Trigger { id = "epreuve_tronc", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "epreuve_tronc_1", four = false, text = "Le Tronc. Glissez-y ce que vous voulez. Quelqu'un regarde votre patte. Pas votre cœur. C'est dommage." },
                new Line { id = "epreuve_tronc_2", four = false, text = "Une offrande secrète. Les plus belles générosités sont celles qu'on peut nier ensuite." },
                new Line { id = "epreuve_tronc_3", four = false, text = "Donnez du pain. Ou faites semblant. Le bois ne compte pas. Votre voisin, si." },
            } },
            new Trigger { id = "epreuve_corde", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "epreuve_corde_1", four = false, text = "La Corde. Deux d'entre vous au fond du puits. Tenir, c'est partager. Lâcher, c'est s'enrichir. Je ne juge pas. Je note." },
                new Line { id = "epreuve_corde_2", four = false, text = "Si la corde lâche, personne ne saura qui a ouvert la patte. C'est fait exprès. Je trouve ça élégant." },
                new Line { id = "epreuve_corde_3", four = false, text = "Tenez bon. Ou pas. Dans les deux cas, vous remonterez avec quelque chose à raconter." },
            } },
            new Trigger { id = "epreuve_question", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "epreuve_question_1", four = false, text = "La Taupe pose une question. Elle connaît la réponse. Elle veut seulement voir qui a regardé les autres jouer." },
                new Line { id = "epreuve_question_2", four = false, text = "Qui a fait quoi ? Vous étiez tous là. C'est fou comme on regarde peu ses amis." },
                new Line { id = "epreuve_question_3", four = false, text = "Répondez juste, et vous gagnez un bon. Répondez faux, et vous gagnez ma sympathie. Elle ne vaut rien." },
            } },
            new Trigger { id = "epreuve_garde_manger", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "epreuve_garde_manger_1", four = false, text = "Le garde-manger. Deux descendent, deux attendent. Ce qui remonte, tout le monde le voit. Ce qui reste en bas, personne." },
                new Line { id = "epreuve_garde_manger_2", four = false, text = "Du pain ou de la cendre. Si vous remontez de la cendre, dites que vous n'aviez pas le choix. Ça marche une fois." },
                new Line { id = "epreuve_garde_manger_3", four = false, text = "Envoyez ceux en qui vous avez confiance. Ou ceux que vous voulez voir mentir. Ce sont souvent les mêmes." },
            } },
            new Trigger { id = "epreuve_consigne", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "epreuve_consigne_1", four = false, text = "La consigne. Des valises que personne n'est venu reprendre. Ne demandez pas pourquoi. Servez-vous." },
                new Line { id = "epreuve_consigne_2", four = false, text = "Deux d'entre vous fouillent. Les autres font confiance. Quel joli mot. On ne le lit plus beaucoup." },
                new Line { id = "epreuve_consigne_3", four = false, text = "Chaque valise sent un autre animal. Prenez ce qui sert. Refermez bien. Certaines attendent encore." },
            } },
            new Trigger { id = "epreuve_etabli", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "epreuve_etabli_1", four = false, text = "Un établi, des outils. Deux d'entre vous vont réparer quelque chose. Ou le casser proprement." },
                new Line { id = "epreuve_etabli_2", four = false, text = "Les outils ne sont à personne. Comme les fautes, tout à l'heure, quand il faudra dire qui a mal travaillé." },
                new Line { id = "epreuve_etabli_3", four = false, text = "Du pain, et vos cartes en sortent meilleures. De la cendre, et vous saurez enfin de quoi parler ce soir." },
            } },
            new Trigger { id = "veillee", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "veillee_1", four = false, text = "La nuit. Micros coupés. La Taupe répond à une question par tête. Choisissez-la bien : elle ne répète pas." },
                new Line { id = "veillee_2", four = false, text = "Tout le monde dort. Enfin, tout le monde est couché. Ce n'est pas la même chose, et la Taupe le sait." },
                new Line { id = "veillee_3", four = false, text = "Une question gratuite. Les suivantes se paient. La vérité a toujours eu un tarif, ici." },
            } },
            new Trigger { id = "conseil", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "conseil_1", four = false, text = "Le gardien est tombé. Asseyez-vous dessus : il ne dira plus rien. Vous, si. C'est le Conseil." },
                new Line { id = "conseil_2", four = false, text = "Un Conseil. On y compte les coups, puis on se compte entre soi. La seconde partie est la plus longue." },
                new Line { id = "conseil_3", four = false, text = "Élisez un Chef. Il en faut un, pour savoir à qui en vouloir." },
                new Line { id = "conseil_4", four = false, text = "Des chiffres, des cartes à donner, une épingle à poser. Parlez franchement. Je note tout." },
            } },
            new Trigger { id = "grande_carte", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "grande_carte_1", four = false, text = "Le Paradis, face cachée. Quelque part, une Porte, et celui qui la garde. Marchez. Je compte vos pas." },
                new Line { id = "grande_carte_2", four = false, text = "Plus de chemin tracé. Des cases, retournées une à une. Derrière l'une d'elles, la Terre." },
                new Line { id = "grande_carte_3", four = false, text = "Vous partez du milieu. C'est l'endroit le plus loin de tout. Choisissez une direction, et disputez-vous en route." },
            } },
            new Trigger { id = "premier_combat", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "premier_combat_1", four = false, text = "Premier combat. Les anges sont encore engourdis. Profitez-en : ça ne durera pas." },
                new Line { id = "premier_combat_2", four = false, text = "Ils se réveillent à peine. C'est le moment d'apprendre vos cartes. Le prochain ne bâillera pas." },
                new Line { id = "premier_combat_3", four = false, text = "Le premier ange dort debout. Ne vous habituez pas : chaque pas que vous faites les réveille un peu plus." },
            } },
            new Trigger { id = "bagage", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "bagage_1", four = false, text = "Avant de partir, un bagage chacun. On ne choisit pas ce qu'on emporte au Paradis. Ici, si." },
                new Line { id = "bagage_2", four = false, text = "Trois bagages, un seul à prendre. Les deux autres resteront là. Ils ont l'habitude." },
                new Line { id = "bagage_3", four = false, text = "Prenez ce qui vous ressemble. Vous aurez tout le chemin pour le regretter." },
            } },
            new Trigger { id = "election", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "election_1", four = false, text = "Il vous faut un Chef. Lui seul lira la boule. Vous, vous lirez son visage." },
                new Line { id = "election_2", four = false, text = "On vote. Pas pour soi : ce serait trop simple, et l'un de vous n'attend que cela." },
                new Line { id = "election_3", four = false, text = "Un Chef, pour tout l'étage. Vous aurez le temps de vous demander pourquoi lui." },
            } },
            new Trigger { id = "lanterne", priority = 2, chance = 70, lines = new[]
            {
                new Line { id = "lanterne_1", four = false, text = "La boule dit vrai, sauf quand on l'a troublée. Le Chef, lui, dit ce qu'il veut." },
                new Line { id = "lanterne_2", four = false, text = "Un seul regarde. Les autres attendent un nombre. C'est peu, un nombre, pour faire confiance." },
                new Line { id = "lanterne_3", four = false, text = "La boule s'allume pour une seule paire d'yeux. Ce qu'elle dit ensuite passe par une bouche." },
            } },
            new Trigger { id = "annonce", priority = 1, chance = 45, lines = new[]
            {
                new Line { id = "annonce_1", four = false, text = "C'est noté sur la carte. Le chiffre est dit. Qu'il soit vrai est une autre affaire." },
                new Line { id = "annonce_2", four = false, text = "Un chiffre de plus. Comparez-le aux autres. Les menteurs comptent mal, à la longue." },
                new Line { id = "annonce_3", four = false, text = "Retenez qui a dit quoi. Les chiffres ne se contredisent pas tout seuls." },
            } },
            new Trigger { id = "nuee_vide", priority = 1, chance = 50, lines = new[]
            {
                new Line { id = "nuee_vide_1", four = false, text = "Une nuée vide. Personne. Profitez-en pour trier vos cartes : c'est rare, ici, le calme." },
                new Line { id = "nuee_vide_2", four = false, text = "Rien à frapper. Vous avez l'air déçus. Rangez vos jeux, cela passera." },
            } },
            new Trigger { id = "lieu_sacre", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "lieu_sacre_1", four = false, text = "Une couronne, et quatre têtes. Le compte n'y est pas. Il n'y est jamais." },
                new Line { id = "lieu_sacre_2", four = false, text = "Couronnez l'un des vôtres. Choisissez bien : on confie rarement une couronne au bon." },
            } },
            new Trigger { id = "lieu_longue_vue", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "lieu_longue_vue_1", four = false, text = "Une longue-vue. Regarder au loin, ou fouiller à ses pieds. Savoir, ou avoir. Vieux débat." },
                new Line { id = "lieu_longue_vue_2", four = false, text = "On peut y voir la Porte, un peu. Ou se servir dans la malle. Les deux ne tiennent pas dans le même vote." },
            } },
            new Trigger { id = "lieu_bras", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "lieu_bras_1", four = false, text = "Un billot, un linge propre. On vous propose un marché. Il manque juste un volontaire." },
                new Line { id = "lieu_bras_2", four = false, text = "Un bras contre des cadeaux. Votez. Remarquez bien qui lève la patte pour le bras d'un autre." },
            } },
            new Trigger { id = "bras_droit", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "bras_droit_1", four = false, text = "C'est fait. Il jouera d'une seule patte, un tour sur deux. Dites-lui merci. Maintenant." },
                new Line { id = "bras_droit_2", four = false, text = "Un bras de moins à la table. Les cadeaux sont là. Personne n'ose les ouvrir le premier." },
            } },
            new Trigger { id = "bras_refuse", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "bras_refuse_1", four = false, text = "Vous refusez. Le billot reste propre. C'est bien. C'est peut-être dommage." },
            } },
            new Trigger { id = "repousse", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "repousse_1", four = false, text = "Une source tiède. On y plonge l'épaule, et le bras revient. Ici, tout repousse. Presque tout." },
            } },
            new Trigger { id = "cloche", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "cloche_1", four = false, text = "Une cloche. Quand elle sonne, la Porte change de place. Vos chiffres d'avant ne valent plus rien." },
                new Line { id = "cloche_2", four = false, text = "Elle a sonné. Tout ce qu'on vous a annoncé est à jeter. Les mensonges aussi : c'est toujours cela." },
            } },
            new Trigger { id = "autel_pretre", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "autel_pretre_1", four = false, text = "Ce n'était pas ce que vous pensiez. Un autel, du pain encore tiède. Quelqu'un, ici, le savait." },
                new Line { id = "autel_pretre_2", four = false, text = "Un autel. Vous y laissez des forces, et lui en prend. Demandez-vous qui a montré cette direction." },
            } },
            new Trigger { id = "christ_cosmique", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "christ_cosmique_1", four = false, text = "Il vous bénit de très loin, très sûr de lui. Il jure un chiffre. Il a raison une fois sur deux, comme tout le monde." },
                new Line { id = "christ_cosmique_2", four = false, text = "Le voilà. Cheveux longs, regard cosmique. Il sait où est la Porte. Il sait aussi beaucoup d'autres choses fausses." },
            } },
            new Trigger { id = "christ_vexe", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "christ_vexe_1", four = false, text = "Personne n'a cru en lui. Même lui commence à douter." },
                new Line { id = "christ_vexe_2", four = false, text = "Vous avez tous regardé derrière lui, par la lucarne. Il l'a mal pris." },
            } },
            new Trigger { id = "menace", priority = 3, chance = 70, lines = new[]
            {
                new Line { id = "menace_1", four = false, text = "Quelqu'un vient de toucher à quelque chose. Je ne dirai pas qui. Je ne dirai pas quoi." },
                new Line { id = "menace_2", four = false, text = "Tiens. Ça sent le brûlé. Ce n'est pas moi, je n'ai pas de mains." },
                new Line { id = "menace_3", four = false, text = "Il vient de se passer quelque chose dans votre dos. Ne vous retournez pas tous en même temps." },
                new Line { id = "menace_4", four = false, text = "Un piège est posé. Je l'ai vu faire. J'ai trouvé ça soigné." },
            } },
            new Trigger { id = "pain_rompu", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "pain_rompu_1", four = false, text = "Du pain rompu, encore tiède. Quelqu'un a mangé ici avant vous. Quelqu'un d'entre vous." },
                new Line { id = "pain_rompu_2", four = false, text = "Une table mise pour cinq. Vous êtes quatre. Ne recomptez pas, je l'ai déjà fait." },
            } },
            new Trigger { id = "gardien_parle", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "gardien_parle_1", four = false, text = "Un Gardien tombé ne ment plus. Ce chiffre-là est sûr. Posez-le à côté des autres, et regardez qui pâlit." },
                new Line { id = "gardien_parle_2", four = false, text = "Enfin un chiffre vrai. Comparez. Je vous laisse faire les soustractions." },
            } },
            new Trigger { id = "porte_deplacee", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "porte_deplacee_1", four = false, text = "Un grondement. La Porte a bougé. Ce n'est pas la cloche. C'est l'un de vous." },
                new Line { id = "porte_deplacee_2", four = false, text = "La Porte change de place, et personne n'a rien sonné. Regardez-vous. Lentement." },
                new Line { id = "porte_deplacee_3", four = false, text = "En un clin d'œil, la Porte n'est plus là où vous la cherchiez. Quelqu'un, ici, sait où elle est." },
            } },
            new Trigger { id = "table_detournee", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "table_detournee_1", four = false, text = "Vous avez voté. La table est partie ailleurs. Quelqu'un tient la carte à votre place." },
                new Line { id = "table_detournee_2", four = false, text = "Ce n'est pas le chemin que vous aviez choisi. L'un de vous le savait déjà." },
                new Line { id = "table_detournee_3", four = false, text = "Vos pieds ont obéi à quelqu'un. Pas à vous. Cherchez qui n'est pas surpris." },
            } },
            new Trigger { id = "porte_trouvee", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "porte_trouvee_1", four = false, text = "Elle est là. Derrière, la Terre. Devant, lui. Vous saviez bien que ce ne serait pas gratuit." },
                new Line { id = "porte_trouvee_2", four = false, text = "La Porte. Vous l'avez trouvée. Il vous attendait : il a tout son temps, lui." },
            } },
            new Trigger { id = "nuit_tombe", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "nuit_tombe_1", four = false, text = "Vous avez trop marché. La Nuit tombe. La Porte ne vous attend plus : c'est lui qui vient." },
                new Line { id = "nuit_tombe_2", four = false, text = "La Nuit. Il n'y en avait jamais eu, ici. Elle est pour vous. Lui aussi." },
            } },
            new Trigger { id = "enlevement", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "enlevement_1", four = false, text = "Une lumière. Ce n'est pas le Paradis : le Paradis éclaire moins fort. On vous regarde d'encore plus haut." },
                new Line { id = "enlevement_2", four = false, text = "Une soucoupe. Je n'ai pas ce chapitre. Je lis quand même. Ne levez pas les yeux, ça les encourage." },
                new Line { id = "enlevement_3", four = false, text = "Ils viennent choisir l'un de vous. Rassurez-vous : ils rendent toujours ce qu'ils prennent. Presque entier." },
            } },
            new Trigger { id = "enlevement_retour", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "enlevement_retour_1", four = false, text = "Le revoilà. Il lui manquait un morceau, on lui en a vissé un autre. Il dit qu'il ne se souvient de rien. Le morceau, si." },
                new Line { id = "enlevement_retour_2", four = false, text = "Il revient avec un membre neuf et des cartes que je n'ai jamais lues. Ne lui demandez pas d'où elles viennent. Il ne le sait pas." },
                new Line { id = "enlevement_retour_3", four = false, text = "Rendu à la table. Un peu plus lourd, un peu plus froid au toucher. Les cartes qu'il rapporte ne sont pas de ce livre." },
            } },
            new Trigger { id = "main_s_abat", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "main_s_abat_1", four = false, text = "La main qui poussait vos pions s'arrête. Elle ne montre plus la route. Elle la ferme." },
                new Line { id = "main_s_abat_2", four = false, text = "Cinq doigts. Comptez-les souvent. Il y en aura moins. C'est bon signe, et mauvais signe." },
                new Line { id = "main_s_abat_3", four = false, text = "Vous vous demandiez à qui était cette main. Ne demandez pas. Frappez." },
            } },
            new Trigger { id = "main_doigt", priority = 2, chance = 60, lines = new[]
            {
                new Line { id = "main_doigt_1", four = false, text = "Un doigt de moins. Elle compte sur vous. C'est une façon de parler." },
                new Line { id = "main_doigt_2", four = false, text = "Elle replie un doigt. On dirait qu'elle compte à rebours. Je ne sais pas vers quoi." },
                new Line { id = "main_doigt_3", four = false, text = "Encore un doigt plié. À ce rythme, il lui restera de quoi faire un poing. Réfléchissez-y." },
                new Line { id = "main_doigt_4", four = false, text = "Un doigt rentre. Elle frappe moins souvent. Je n'ai pas dit moins fort." },
            } },
            new Trigger { id = "main_montre", priority = 2, chance = 60, lines = new[]
            {
                new Line { id = "main_montre_1", four = false, text = "Elle montre quelqu'un du doigt. C'est mal élevé. C'est surtout mauvais signe." },
                new Line { id = "main_montre_2", four = false, text = "Désigné. Je ne voudrais pas être à sa place. Je ne voudrais être à la place d'aucun de vous, notez." },
                new Line { id = "main_montre_3", four = false, text = "Le doigt s'arrête sur l'un de vous. Les autres peuvent se mettre devant. Ou regarder ailleurs." },
                new Line { id = "main_montre_4", four = false, text = "Elle a choisi. Le prochain coup a un nom dessus. Couvrez-le, si vous y tenez." },
            } },
            new Trigger { id = "main_enferme", priority = 2, chance = 70, lines = new[]
            {
                new Line { id = "main_enferme_1", four = false, text = "L'Index s'arrête sur l'un de vous. Les doigts se referment. Il ne jouera plus. Frappez la Main : elle lâchera." },
                new Line { id = "main_enferme_2", four = false, text = "Enfermé. Il vous regarde entre deux phalanges. Blessez-la assez, elle ouvrira. Sinon elle s'en lassera. Plus tard." },
                new Line { id = "main_enferme_3", four = false, text = "Elle a pris l'un de vous dans son poing. Il n'est pas le plus à plaindre : là-dedans, rien ne le touche. Vous, si." },
                new Line { id = "main_enferme_4", four = false, text = "Un de moins à la table. Pas tombé. Rangé. À vous de décider pour combien de temps." },
            } },
            new Trigger { id = "main_libere", priority = 2, chance = 60, lines = new[]
            {
                new Line { id = "main_libere_1", four = false, text = "La prise cède. Il retombe sur la table. Il a des cartes à jouer, et sans doute un mot à dire." },
                new Line { id = "main_libere_2", four = false, text = "Elle lâche. Libre. On saura bientôt s'il valait la peine qu'on s'est donnée." },
                new Line { id = "main_libere_3", four = false, text = "Les doigts s'ouvrent. Quelqu'un a frappé assez fort. Retenez qui." },
            } },
            new Trigger { id = "main_relache", priority = 2, chance = 60, lines = new[]
            {
                new Line { id = "main_relache_1", four = false, text = "Elle rouvre les doigts d'elle-même. Personne n'a frappé assez fort. Je le note." },
                new Line { id = "main_relache_2", four = false, text = "Deux tours. Elle s'est lassée avant vous. Il retombe, et il a compté." },
            } },
            new Trigger { id = "main_poing", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "main_poing_1", four = false, text = "Plus de doigts. Un poing. Elle a fini de compter." },
                new Line { id = "main_poing_2", four = false, text = "Le poing est fermé. On ne lit plus rien dans cette main. On la reçoit." },
                new Line { id = "main_poing_3", four = false, text = "Voilà le poing. C'est la dernière ligne de sa page. Elle est écrite en gros." },
            } },
            new Trigger { id = "familier_nait", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "familier_nait_1", four = false, text = "Le Serpent a pondu quelque chose. Ça siffle. Ça a faim. Ça lui ressemble." },
                new Line { id = "familier_nait_2", four = false, text = "Un familier. Enfin quelqu'un, à cette table, qui mord sans poser de questions." },
                new Line { id = "familier_nait_3", four = false, text = "Une petite bête de plus sur la page. Elle prendra les coups à la place de son maître. Brave petite." },
                new Line { id = "familier_nait_4", four = false, text = "Ça vient d'éclore. Ne vous attachez pas." },
            } },
            new Trigger { id = "familier_tombe", priority = 1, chance = 50, lines = new[]
            {
                new Line { id = "familier_tombe_1", four = false, text = "Le familier est tombé. Il a pris le coup à la place d'un autre. Personne ne lui avait demandé son avis." },
                new Line { id = "familier_tombe_2", four = false, text = "Une petite bête en moins. Le Serpent en refera une. Elles sont toutes pareilles, paraît-il." },
                new Line { id = "familier_tombe_3", four = false, text = "Il est mort pour vous. Un instant de silence. Voilà. C'est fait." },
            } },
            new Trigger { id = "coffre", priority = 2, chance = 70, lines = new[]
            {
                new Line { id = "coffre_1", four = false, text = "Un coffre. Ouvert. Personne ne se demande qui l'a rempli. Servez-vous." },
                new Line { id = "coffre_2", four = false, text = "Des reliques. Chacun veut la même, j'imagine. Réglez ça entre vous, je regarde." },
                new Line { id = "coffre_3", four = false, text = "Prenez, prenez. Là-haut, on ne compte plus ce qui manque. On compte ceux qui prennent." },
            } },
            new Trigger { id = "piste", priority = 1, chance = 35, lines = new[]
            {
                new Line { id = "piste_1", four = false, text = "La Taupe a glissé un billet à l'un de vous. Il va vous le lire. Ou vous lire autre chose." },
                new Line { id = "piste_2", four = false, text = "Une piste. Une seule, pour un seul. Les autres devront le croire sur parole. Bonne chance." },
                new Line { id = "piste_3", four = false, text = "Quelqu'un vient d'apprendre quelque chose. Regardez bien sa tête quand il le répète." },
                new Line { id = "piste_4", four = false, text = "Un billet plié change de patte. Ce qui est écrit dessus est vrai, en général. Ce qu'on vous en dira, c'est autre chose." },
            } },
            new Trigger { id = "piste_rien", priority = 1, chance = 40, lines = new[]
            {
                new Line { id = "piste_rien_1", four = false, text = "La Taupe a balayé. Rien. Soit vous êtes propres, soit vous êtes soigneux." },
                new Line { id = "piste_rien_2", four = false, text = "Pas de piste cette fois. Vous allez devoir vous soupçonner sans preuve. Vous savez faire." },
            } },
            new Trigger { id = "soupcon", priority = 1, chance = 30, lines = new[]
            {
                new Line { id = "soupcon_1", four = false, text = "Une épingle. Voilà. Maintenant c'est dit, et tout le monde l'a vu." },
                new Line { id = "soupcon_2", four = false, text = "On épingle. C'est plus propre que d'accuser. Ça fait le même trou." },
                new Line { id = "soupcon_3", four = false, text = "Un soupçon de plus au mur. Continuez, il reste de la place." },
                new Line { id = "soupcon_4", four = false, text = "Épinglé. Notez qu'on n'épingle que ce qui ne bouge plus. Ou ce qu'on veut empêcher de bouger." },
            } },
            new Trigger { id = "lieu_peage", priority = 2, chance = 80, lines = new[]
            {
                new Line { id = "lieu_peage_1", four = false, text = "Un péage. Au Paradis, même le passage se monnaie. Sortez la bourse, ou les poings." },
                new Line { id = "lieu_peage_2", four = false, text = "Ils ne sont pas pressés. Ils veulent des pièces, ou quelqu'un pour porter leurs ordures." },
                new Line { id = "lieu_peage_3", four = false, text = "Trois façons de passer : payer, porter, cogner. La troisième est la seule gratuite." },
            } },
            new Trigger { id = "peage_paye", priority = 2, chance = 70, lines = new[]
            {
                new Line { id = "peage_paye_1", four = false, text = "Payé. Ils recomptent quand même. On ne sait jamais, avec vous." },
                new Line { id = "peage_paye_2", four = false, text = "Vingt-cinq pièces par tête. La paix n'a jamais été aussi bon marché." },
            } },
            new Trigger { id = "peage_fardeau", priority = 2, chance = 70, lines = new[]
            {
                new Line { id = "peage_fardeau_1", four = false, text = "Quelqu'un s'est dévoué. Notez bien qui. Ça ressemble à de la bonté. Ça peut être autre chose." },
                new Line { id = "peage_fardeau_2", four = false, text = "Deux cartes mortes dans un jeu. Vu d'ici, on dirait presque un cadeau." },
            } },
            new Trigger { id = "revelation", priority = 4, chance = 100, lines = new[]
            {
                new Line { id = "revelation_1", four = false, text = "Ah. Enfin. Je commençais à trouver le temps long." },
                new Line { id = "revelation_2", four = false, text = "Regardez bien cette bête. Vous l'avez nourrie, soignée, suivie. Elle mangeait à l'autre table." },
                new Line { id = "revelation_3", four = false, text = "Le masque tombe. Dessous, il y a des cornes. Il y en a toujours." },
            } },
            new Trigger { id = "revelation_vaincue", priority = 4, chance = 100, lines = new[]
            {
                new Line { id = "revelation_vaincue_1", four = false, text = "Vaincu. Délivré. Ne vous embrassez pas trop vite : Melchisedec n'est pas parti. Il a changé de chaise." },
                new Line { id = "revelation_vaincue_2", four = false, text = "Une bête de sauvée, une autre de prise. Je ne dirai pas laquelle. Ce serait moins drôle." },
            } },
            new Trigger { id = "oeil_frappe", priority = 2, chance = 60, lines = new[]
            {
                new Line { id = "oeil_frappe_1", four = false, text = "Un œil s'ouvre au plafond. Il a choisi quelqu'un. Il ne dira pas qui le lui a demandé." },
                new Line { id = "oeil_frappe_2", four = false, text = "Quelqu'un a souhaité que ça fasse mal à l'un de vous. Le souhait a été entendu." },
                new Line { id = "oeil_frappe_3", four = false, text = "Regardez où il regarde. Puis regardez qui, parmi vous, ne lève pas la tête." },
            } },
            new Trigger { id = "oeil_reveil", priority = 2, chance = 60, lines = new[]
            {
                new Line { id = "oeil_reveil_1", four = false, text = "L'ange se relève. Ses plaies se referment comme une page qu'on tourne à l'envers." },
                new Line { id = "oeil_reveil_2", four = false, text = "Quelqu'un, ici, préfère les anges en bonne santé. Je ne juge pas. Je note." },
                new Line { id = "oeil_reveil_3", four = false, text = "Il était presque à terre. On lui a rendu de quoi tenir. Ce n'est pas le ciel qui a fait ça." },
            } },
            new Trigger { id = "oeil_piege", priority = 2, chance = 70, lines = new[]
            {
                new Line { id = "oeil_piege_1", four = false, text = "Une case, tout près, a changé d'avis sur vous. Laquelle, je ne le dirai pas." },
                new Line { id = "oeil_piege_2", four = false, text = "Quelque part à côté, le chemin s'est mis à attendre quelqu'un." },
                new Line { id = "oeil_piege_3", four = false, text = "Un œil s'est ouvert sur la carte. Marchez doucement." },
            } },
            new Trigger { id = "cene_poison", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "cene_poison_1", four = false, text = "Un pain avait un goût de cuivre. Celui qui l'a tendu souriait. Tout le monde souriait, d'ailleurs." },
                new Line { id = "cene_poison_2", four = false, text = "Treize couverts, et un pain trop amer. Comptez les pains, puis comptez les menteurs." },
                new Line { id = "cene_poison_3", four = false, text = "On mange ensemble, on se regarde, et l'un de vous a glissé quelque chose dans la mie." },
            } },
            new Trigger { id = "cene_bonne", priority = 2, chance = 70, lines = new[]
            {
                new Line { id = "cene_bonne_1", four = false, text = "Tous les pains étaient bons. C'est presque décevant." },
                new Line { id = "cene_bonne_2", four = false, text = "Personne n'a rien glissé dans la mie. Cette fois. Notez la date." },
            } },
            new Trigger { id = "taupe_explique", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "taupe_explique_1", four = false, text = "La Taupe creuse, la Taupe trouve. Mais quelqu'un passe parfois derrière elle." },
                new Line { id = "taupe_explique_2", four = false, text = "Une piste, c'est un bout de papier. N'importe qui sait écrire sur un bout de papier." },
            } },
            new Trigger { id = "chef_explique", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "chef_explique_1", four = false, text = "Un Chef pour tout l'étage. Ses yeux seront les vôtres. Choisissez des yeux qui ne mentent pas." },
                new Line { id = "chef_explique_2", four = false, text = "Il verra pour vous, il comptera pour vous. Vous, vous n'aurez que sa parole. Choisissez bien." },
                new Line { id = "chef_explique_3", four = false, text = "Celui que vous élirez marchera devant jusqu'à la Porte. Si c'est le mauvais, il marchera ailleurs." },
            } },
            new Trigger { id = "conclave", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "conclave_1", four = false, text = "Une chapelle, une urne, une porte fermée à clé. On ne sort pas d'ici sans fumée blanche." },
                new Line { id = "conclave_2", four = false, text = "Le Conclave. Le Chef se demande qui l'aime encore. Il a raison de se le demander." },
                new Line { id = "conclave_3", four = false, text = "On revote. Le Chef sourit. Les autres comptent sur leurs doigts." },
            } },
            new Trigger { id = "conclave_reste", priority = 1, chance = 60, lines = new[]
            {
                new Line { id = "conclave_reste_1", four = false, text = "Fumée blanche. Rien ne change. C'est parfois le pire des choix, parfois le meilleur." },
                new Line { id = "conclave_reste_2", four = false, text = "Il reste. Ceux qui ont voté contre lui, il s'en souviendra." },
            } },
            new Trigger { id = "conclave_tombe", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "conclave_tombe_1", four = false, text = "Fumée blanche. Une couronne tombe, une autre se pose. Personne ne la ramasse avec plaisir." },
                new Line { id = "conclave_tombe_2", four = false, text = "Le Chef est tombé. Demandez-vous qui l'a poussé, et pourquoi si vite." },
            } },
            new Trigger { id = "chef_trop_lent", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "chef_trop_lent_1", four = false, text = "La boule attendait. Le Chef aussi, semble-t-il. On en prend un autre." },
                new Line { id = "chef_trop_lent_2", four = false, text = "Trop lent. Ici, celui qui hésite ne reste pas Chef bien longtemps." },
            } },
            new Trigger { id = "coup_d_etat", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "coup_d_etat_1", four = false, text = "Un bicorne s'achète, au Carole Hotel. Celui qui le porte a payé cher. Demandez-lui pourquoi." },
                new Line { id = "coup_d_etat_2", four = false, text = "Coup d'État. Le cochon a encaissé. Vous, vous avez un Chef à vie, et une question." },
                new Line { id = "coup_d_etat_3", four = false, text = "On ne paie pas si cher pour lire une boule. Sauf si l'on tient beaucoup à ce qu'elle dit." },
            } },
            new Trigger { id = "boule_parle", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "boule_parle_1", four = false, text = "Le Chef à vie se tait. La boule, elle, n'a pas appris à mentir." },
                new Line { id = "boule_parle_2", four = false, text = "Un bicorne ne tombe pas. Mais la boule parle, quand on la fait attendre." },
            } },
            new Trigger { id = "conteste_menteur", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "conteste_menteur_1", four = false, text = "La boule ne ment pas. Lui, si. On reprend l'élection." },
                new Line { id = "conteste_menteur_2", four = false, text = "Pris la main dans la boule. Un Chef de moins, une question de plus : pourquoi mentait-il ?" },
            } },
            new Trigger { id = "conteste_vrai", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "conteste_vrai_1", four = false, text = "Il disait vrai. Douter a un prix, et vous venez de le payer." },
                new Line { id = "conteste_vrai_2", four = false, text = "La boule confirme. Celui qui a crié au mensonge saigne un peu, et se tait." },
            } },
            new Trigger { id = "enveloppes", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "enveloppes_1", four = false, text = "Des enveloppes, la nuit, sous les portes. Un cadeau ne dit jamais son nom." },
                new Line { id = "enveloppes_2", four = false, text = "Quelqu'un est plus riche ce matin. Quelqu'un d'autre sait pourquoi." },
            } },
            new Trigger { id = "foire", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "foire_1", four = false, text = "Une fête foraine. Ici, on paie en dents. Comptez les vôtres avant d'entrer." },
                new Line { id = "foire_2", four = false, text = "Quatre stands, un comptoir, un Diable. Au moins, lui, il ne se cache pas." },
                new Line { id = "foire_3", four = false, text = "Amusez-vous. C'est permis jusqu'à la sortie. Après, on reprend le livre." },
            } },
            new Trigger { id = "foire_gros_lot", priority = 3, chance = 100, lines = new[]
            {
                new Line { id = "foire_gros_lot_1", four = false, text = "Le gros lot. Personne ne gagne jamais le gros lot. Je relis. Si." },
                new Line { id = "foire_gros_lot_2", four = false, text = "Le Diable paie. Il compte deux fois. Il n'a pas l'habitude." },
            } },
            new Trigger { id = "tresor_trouve", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "tresor_trouve_1", four = false, text = "La croix disait vrai. C'est bien la première fois qu'une carte ne vous ment pas." },
                new Line { id = "tresor_trouve_2", four = false, text = "Un trésor. Quelqu'un comptait revenir le chercher. Il n'est pas revenu. Ne demandez pas." },
            } },
            new Trigger { id = "sacre", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "sacre_1", four = false, text = "Un sacre, à la majorité. Les rois, autrefois, trouvaient ça vulgaire." },
                new Line { id = "sacre_2", four = false, text = "Une couronne de plus sur une tête de bête. Tenez-vous droits. Enfin, essayez." },
            } },
            new Trigger { id = "prison_ferme", priority = 2, chance = 100, lines = new[]
            {
                new Line { id = "prison_ferme_1", four = false, text = "La cage se referme. Bel ouvrage. Reste à savoir si c'est le bon oiseau." },
                new Line { id = "prison_ferme_2", four = true, text = "Une bête en prison, trois qui se félicitent. Notez qu'une clé traîne quelque part." },
                new Line { id = "prison_ferme_3", four = false, text = "Vous avez enfermé quelqu'un, et ça va mieux. C'est toujours comme ça, les premières minutes." },
            } },
        };
    }
}
