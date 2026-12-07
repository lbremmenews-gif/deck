# Melchisedec : le combat à deck

Version du 7 décembre 2026. Ce document remplace l'ancien système (4 cartes à recharge), abandonné à la demande de Loïc.
Le code est dans `Prototype/Rules/Arcana/`. Tout ce qui est écrit ici est codé, testé (31 tests) et équilibré par simulation.

Légende des tableaux : 🤝 carte d'Accord (elle sert un allié ou toute la table), 🕳 carte louche (elle a l'air bonne, elle abîme le jeu d'équipe).

## 1. En une minute

- Chaque joueur a son deck. À chaque tour : il pioche 5 cartes, il a 3 énergies, il joue ce qu'il peut, le reste part en défausse. Quand la pioche est vide, la défausse est remélangée.
- Les quatre joueurs jouent pendant la même phase, dans l'ordre qu'ils veulent. L'ordre compte : c'est là que naissent les combos entre joueurs. Ensuite les anges agissent, et ils annoncent toujours leur coup à l'avance.
- Chaque classe a sa mécanique, ses cartes à elle, et un Présage qu'elle pose sur les ennemis. Quand un ennemi porte les Présages de toute la table, le **Grand Arcane** éclate.
- Après chaque combat, chacun choisit un « souvenir » (une nouvelle carte) parmi trois. Au Carole Hotel, on se soigne, on améliore une carte, on achète une mention au Colporteur, et on tient **tribunal**.
- Un joueur est possédé par Melchisédech. Il joue les mêmes cartes que les autres, mais il a trois **Voix** anonymes par combat, des cartes louches à glisser dans son deck, et parfois un bulletin en trop dans l'urne.

## 2. Ce que j'ai tiré de Slay the Spire 2

J'ai lu les 721 cartes du jeu (les cinq personnages, les cartes neutres, les cartes réservées au multijoueur). Voici ce que j'en ai gardé, sans reprendre aucune carte telle quelle.

**Les repères chiffrés.** Tout le jeu tient sur une petite grille, et c'est elle qui rend les cartes lisibles :

| Pour 1 énergie | Valeur |
|---|---|
| Attaque de base | 6 dégâts |
| Défense de base | 5 Armure |
| Carte commune | 8 à 10 dégâts ou 7 à 9 Armure, avec un petit plus (piocher 1, poser un malus) |
| Piocher | 3 cartes |
| Pouvoir permanent | +2 Force, ou un déclencheur à 3 à 6 points |
| Amélioration | environ +40 %, ou 1 énergie de moins |

Une carte à 0 fait la moitié d'une carte à 1. Une carte à 2 fait 13 à 18, une carte à 3 fait 27 à 32. J'ai repris cette grille : nos cartes de départ font 6 dégâts et 5 Armure, et tout le reste se mesure par rapport à ça.

**Les raretés ont des rôles.** Les communes sont des cartes efficaces et simples. Les rares sont des cartes « si… alors » qui récompensent un plan (« le double si la cible porte une Entaille »). Les légendaires sont des moteurs autour desquels on construit un deck entier.

**Chaque personnage a trois plans de jeu qui se croisent.** Un plan a toujours trois sortes de cartes : celles qui l'alimentent, celles qui le paient, et un pouvoir rare qui le fait tourner tout seul. Les meilleures cartes servent deux plans à la fois. C'est ce qui rend les choix de récompense intéressants.

**Ce qui rend un combo satisfaisant.** Un compteur qu'on voit monter (cartes jouées ce tour, cartes brûlées, armure), puis une carte qui encaisse ce compteur d'un coup. Des cartes dont le coût baisse quand on joue bien. Des cartes à 0 qui s'enchaînent. Et surtout : le joueur doit voir venir son gros tour deux tours avant.

**Les cartes multijoueur.** Il y en a une cinquantaine. Elles se rangent en six familles, que j'ai toutes reprises à ma façon :

| Famille | Principe | Chez nous |
|---|---|---|
| La passe | « Ce tour, la cible subit le double des dégâts des AUTRES joueurs » | Langue Collante, Relais |
| Le don | Donner de l'énergie, de la pioche, de la Force, de l'Armure à un allié | Don, Plume, Hululement, Ferveur, Renfort |
| Le partage | Donner à tout le monde son propre jeton | Fanfare (des Babioles pour tous), Décoction |
| La garde | Prendre les coups à la place d'un autre, partager son armure | Provocation, Peau Offerte, Mur Vivant |
| Le compteur commun | Une carte qui compte ce que font TOUS les joueurs | Bûcher des Vanités, Le Chariot, Meute |
| La patate chaude | Une carte qui grossit et change de main | Le Grelot |

## 3. Le tour

1. Les anges annoncent leur intention (qui ils visent, pour combien). Certains la cachent : seul le Hibou la voit, et c'est à lui de le dire. Ou de mentir.
2. Chaque héros pioche jusqu'à 5 cartes et reçoit 3 énergies. Son Armure retombe à zéro (le Crapaud en garde la moitié).
3. Tout le monde joue en même temps. Une carte coûte de 0 à 3 énergies. Chaque carte jouée est annoncée à toute la table.
4. Quand chacun a terminé : les mains sont défaussées (sauf les cartes Veille), les Brûlures rongent, les Gages saisissent, puis les anges frappent.

Mots-clés (il n'y en a que quatre) :

- **Mue** : la carte disparaît pour le reste du combat une fois jouée.
- **Veille** : la carte reste en main d'un tour à l'autre.
- **Ruse** : si la carte est défaussée par un effet, elle se joue toute seule, gratuitement.
- **Injouable** : une malédiction qui occupe une place dans la main.

## 4. Les Présages et le Grand Arcane

Chaque classe pose son Présage sur les ennemis. Chacun a une règle simple, utile à toute la table :

| Présage | Classe | Ce qu'il fait | Seuil |
|---|---|---|---|
| Entaille (Épée) | Crapaud | Chaque coup reçu par l'ennemi fait +1 dégât par Entaille. Baisse de 1 par tour. | 2 |
| Brûlure (Bâton) | Serpent | À la fin du tour, l'ennemi perd autant de PV que de Brûlures, puis elles baissent de 1. | 4 |
| Aveu (Coupe) | Hibou | La première carte que chaque héros joue sur cet ennemi à chaque tour lui donne autant d'Armure que d'Aveux. | 2 |
| Gage (Denier) | Rat | Ne baisse pas. À la fin du tour, si le Gage dépasse les PV de l'ennemi, il est **saisi** : il tombe. | 8 |

**Grand Arcane.** Quand un ennemi porte en même temps le Présage de chaque classe présente, chacun à son seuil, tout éclate : les Présages sont consommés, l'ennemi prend de gros dégâts (64 à quatre joueurs avec les seuils tout juste atteints, plus si on a empilé), les autres ennemis en prennent la moitié, il est sonné pour un tour (un boss est affaibli deux tours à la place), et toute la table récupère 4 PV et pioche 1 carte.

Deux Présages restent (Aveu, Gage), deux s'effacent (Entaille, Brûlure). La bonne manœuvre est donc de poser d'abord ceux qui restent, puis les deux autres dans le même tour. Ça demande de se parler, et c'est exactement ce que le possédé peut faire dérailler sans se montrer : il suffit qu'il « n'ait pas pioché » sa carte.

En simulation, des joueurs qui se coordonnent déclenchent un Grand Arcane dans deux combats sur trois, et un à deux fois par boss. Avec un possédé à la table, ce chiffre tombe d'un tiers.

## 5. Les quatre classes

Chaque classe a 10 gestes (cartes de départ, dont 2 qui lui sont propres) et 22 souvenirs à gagner (8 communes, 8 rares, 4 légendaires, 2 louches). Chaque carte de la liste sert au moins un des trois plans de jeu de la classe.

### Le Crapaud (VII · Le Chariot) : la Carapace

80 PV. **Cuir Épais** : il garde la moitié de son Armure d'un tour à l'autre.

- **Carapace** : empiler de l'Armure, puis frapper avec. Écrasement et Séisme font des dégâts égaux à son Armure. Double Peau la double. Carapace Éternelle la garde entière. Marée fait mal à chaque fois qu'il se protège.
- **Entaille** : ses Entailles ajoutent des dégâts à chaque coup, de n'importe qui. Rouleau et Démembrement les encaissent lui-même.
- **Riposte** : Provocation attire les coups sur lui, Verrues et Gonflement blessent ceux qui le frappent.

Combos dans son deck :
- *Le Rocher* : Forteresse (24) puis Double Peau (48) puis Écrasement amélioré (48 dégâts pour 0). Au tour suivant il lui reste 24 d'Armure.
- *La Scie* : Coup de Tête (2 Entailles), Bond (2 coups, +2 chacun), Rouleau (3, +2 par Entaille, pour 0).
- *L'Oursin* : Provocation + Gonflement + Verrues. Tous les anges le frappent et se piquent à chaque coup.

### Le Rat (0 · Le Mat) : les Babioles

70 PV. **Mains Lestes** : au début de chaque tour, il reçoit une Babiole (0 énergie, 4 dégâts, Mue).

- **Babioles** : inonder sa main de cartes à 0. Babioles Aiguisées les fait passer de 4 à 7. Éventail les fait toucher tous les ennemis.
- **Enchaînement** : piocher, défausser, rejouer. Final fait +5 par Attaque déjà jouée ce tour. Mille Tours donne 1 Armure par carte. Le Mat inflige 3 à chaque carte.
- **Gage** : marquer l'ennemi jusqu'à le saisir. Surenchère grossit avec le Gage déjà posé. Le Pompon fait des dégâts égaux au Gage.

Combos dans son deck :
- *La Pluie* : Poignée de Babioles (3) + la Babiole du tour + Babioles Aiguisées = 4 coups à 7 pour 1 énergie, puis Final à 24.
- *Le Bonneteau* : Entourloupe défausse un Pétard, qui se joue tout seul (Ruse). Tempête de Babioles défausse toute la main et la change en Babioles.
- *La Saisie* : Mise en Gage, Surenchère, Surenchère : 8, puis 20, puis 38 de Gage en deux tours. Le Pompon frappe alors à 38, et l'ennemi tombe dès que ses PV passent dessous.

### Le Hibou (V · Le Pape) : la Veille

72 PV. **Œil de Nuit** : il voit seul les intentions cachées.

- **Veille** : garder des cartes en main pour qu'elles grandissent. Serres prend +5 dégâts par tour d'attente, Patience +4 Armure, Longue Veille coûte 1 de moins par tour. Auréole donne de l'Armure pour chaque carte gardée. Le Pape garde toute la main.
- **Bénédictions** : jouer sur ses alliés. Force, pioche, énergie, soin, armure. Charité lui rend de l'Armure à chaque fois.
- **Aveu** : chaque Aveu protège toute la table. Pénitence et Dies Irae frappent plus fort les ennemis qui ont avoué.

Combos dans son deck :
- *La Longue Nuit* : Vigile garde la main, Auréole donne 2 Armure par carte gardée, et au troisième tour Longue Veille (26 dégâts pour 0) et Serres (22) partent ensemble.
- *Le Confessionnal* : Confession, Sermon, Sermon = 6 Aveux. Toute la table gagne 6 Armure par tour en frappant, et Pénitence fait 22 pour 1 énergie.
- *Le Berger* : Charité + trois bénédictions dans le tour = 9 Armure pour lui, et ses alliés ont joué un tour et demi.

### Le Serpent (I · Le Bateleur) : la Mue

66 PV. **Sang Froid** : la première carte Muée à chaque tour lui fait piocher 1.

- **Mue** : brûler ses propres cartes. Ça allège le deck (on repioche plus vite ses meilleures cartes) et ça déclenche Peau Neuve (3 Armure par Mue) et Instinct (pioche 1 par Mue). Cendres grossit à chaque carte Muée. Brasier brûle toute la main.
- **Brûlure** : un poison qui ronge à chaque tour. Catalyseur la double, Épidémie la déclenche tout de suite, Vapeurs en pose à chaque tour.
- **Alambic** : de l'énergie en plus et des sorts à coût variable. Déluge de Feu dépense tout.

Combos dans son deck :
- *Le Four* : Venin (6), Catalyseur (12), Épidémie (12 tout de suite), puis encore 12 à la fin du tour.
- *La Peau Morte* : Instinct + Peau Neuve, puis Mue, Vieille Peau, Étincelle : chaque carte brûlée pioche et protège. Le deck fond jusqu'à ne garder que le meilleur.
- *Le Grand Feu* : Alambic (+2 énergie) puis Déluge de Feu à 5 : 25 dégâts et 10 Brûlures sur tous les ennemis.

## 6. Les combos entre joueurs

C'est le cœur du jeu. Chaque combo demande de se parler et de jouer dans le bon ordre, et chacun laisse une trace visible de qui a fait sa part.

| Nom | Qui | Comment |
|---|---|---|
| **La Scie à Babioles** | Crapaud + Rat | Le Crapaud pose 4 Entailles. Chaque Babiole du Rat passe de 4 à 8. Avec six Babioles, c'est 48 dégâts pour 0 énergie. |
| **La Poudrière** | Serpent + Rat | Décoction sur le Rat : chacun de ses coups pose 2 Brûlures. Six Babioles = 12 Brûlures, soit plus de 70 dégâts étalés. |
| **La Langue et le Marteau** | Crapaud + n'importe qui | Langue Collante : la cible subit le double des dégâts des autres ce tour. On garde ses plus grosses cartes pour ce tour-là. Serres gardée trois tours : 27, doublés. |
| **Le Bûcher** | Serpent + Rat | Bûcher des Vanités coûte 9, moins 1 par carte Muée par n'importe qui. Les Babioles du Rat sont des cartes Muées : en trois tours, 40 dégâts à tous les ennemis pour presque rien. |
| **La Meute** | Tous + Rat ou Crapaud | Meute fait +6 par autre joueur qui a déjà frappé la cible. Le Chariot coûte 1 de moins par allié qui a déjà attaqué. Les trois autres frappent d'abord, le dernier ramasse. |
| **Le Sermon armé** | Hibou + Rat | Hululement (+4 Force pour ce tour) sur le Rat avant sa pluie de Babioles : chaque coup à 0 passe de 4 à 8. Ferveur le rend permanent. |
| **Le Rempart commun** | Crapaud + Hibou | Peau Offerte donne à un allié toute l'Armure du Crapaud. Mur Vivant partage la moitié de tout ce qu'il gagne. Les Aveux du Hibou font le reste. |
| **Le Grand Tour** | Hibou + tous | Veillée : tout le monde pioche 2 de plus au tour suivant. Miracle : tout le monde gagne 2 énergies. On annonce, on prépare, et la table joue un tour double. |
| **Le Relais** | Carte d'Accord | Relais : la prochaine Attaque d'un autre joueur sur cette cible est jouée deux fois. À poser juste avant Le Pompon ou Écrasement. |
| **La Saisie** | Rat + tous | Le Rat monte le Gage, les autres descendent les PV. L'ennemi tombe quand les deux se croisent. Les Brûlures comptent : elles rongent juste avant la saisie. |
| **Le Grand Arcane** | Toute la table | Les quatre Présages au seuil sur le même ennemi. |

Le Grelot mérite sa ligne : 8 dégâts, puis il gagne +6 et saute dans la main d'un allié au hasard. Bien joué, il fait le tour de la table et finit à 30 ou 40 dégâts pour 1 énergie. Tout le monde voit dans quelle main il s'arrête.

## 7. Le possédé

Il a le même deck que les autres et il gagne si la table tombe. Ses outils :

**Trois Voix par combat.** Une Voix est annoncée à tout le monde, sans auteur : « Une voix murmure… ». Le monstre « Voix sans Bouche » et Melchisédech lancent exactement les mêmes, donc une Voix n'est jamais une preuve.

| Voix | Effet |
|---|---|
| Murmure | Un ennemi gagne 10 Armure. |
| Faux Pas | Un ennemi gagne 2 Force. |
| Parjure | Un ennemi perd la moitié de son Présage le plus avancé. |
| Engourdissement | Un héros aura 1 énergie de moins au prochain tour. |
| Stigmate | Un héros reçoit un Stigmate sur sa pioche (injouable, 2 PV perdus s'il reste en main). |

**Les cartes louches.** Deux par classe. Elles apparaissent parfois parmi les souvenirs proposés, à n'importe qui. Elles sont fortes sur le papier et toujours défendables : « elle faisait 16 dégâts pour 1 ! ». Mais elles dévorent les Présages, soignent l'ennemi le plus blessé, renforcent les anges ou font perdre de l'Armure aux alliés. Un allié peut en prendre une par erreur. Le possédé en prend exprès.

**Jouer mal sans le montrer.** La main est cachée : « je ne l'ai pas piochée » est toujours plausible. Il peut donner sa Force à celui qui n'a plus d'attaques, garder son Présage pour lui, frapper le mauvais ennemi, laisser filer le tour de la Langue Collante.

**Ce que la table voit.** Chaque carte jouée est publique, avec sa cible. Qui a posé quel Présage, qui a frappé la cible de la Meute, dans quelle main le Grelot s'est arrêté, qui a pris une carte louche : tout cela est de la matière pour le tribunal.

## 8. Les votes pendant les événements

Sur le chemin, les événements proposent un choix, et c'est la table qui vote. Il y a quatre façons de voter, et chaque événement en utilise une, choisie pour ce qu'elle fait au possédé :

| Vote | Ce que la table voit | Pourquoi |
|---|---|---|
| **À patte levée** | Qui a voté quoi. | Le possédé doit plaider tout haut. Ça laisse une trace pour le tribunal. |
| **À bulletin secret** | Seulement le décompte. | Il peut faire basculer un vote serré. Mais un allié blessé vote parfois comme lui. |
| **Désigner** | Chacun pointe un joueur, en public. Le plus désigné paie ou reçoit. | On voit les alliances se faire. |
| **À l'unanimité** | Le décompte. L'option forte ne passe que si tout le monde la veut. | Un seul refus suffit, et personne ne sait de qui. |

En cas d'égalité, le sort décide. Trois variantes, à utiliser dans quelques événements seulement :

- **Le bulletin en trop** : dans certains votes secrets, le possédé glisse un second bulletin. Le décompte affiche alors « 5 bulletins pour 4 votants ». La table sait qu'il a triché, pas qui il est.
- **La Balance** : en cas d'égalité, c'est le côté du possédé qui gagne. Un 2 contre 2 apprend donc à la table qu'il est l'un des deux gagnants.
- **Le Guichet** : chacun écrit en secret un nom ou « rien à déclarer ». Un joueur nommé deux fois reçoit une malédiction.

Les textes des événements sont dans `Docs/LORE_TEXTES.md` (fil lore). Le code du vote est `VoteSession` dans `ArcanaVote.cs`.

## 9. Le tribunal

À chaque passage au Carole Hotel (trois fois par partie), la table tient tribunal.

- Chacun écrit en secret le nom de celui qu'il croit possédé, ou s'abstient. On ne peut pas voter contre soi.
- On affiche le nombre de voix par joueur, pas qui a voté quoi.
- Il faut **plus de la moitié** de la table sur le même nom pour condamner (3 voix à quatre joueurs). Sinon, personne n'est condamné et rien ne se passe.

**Si le condamné est le possédé** : il est délivré. Il redevient un allié comme les autres et garde son deck. Toute la table se repose (30 % des PV) et la Dîme baisse de 1. Mais Melchisédech ne part pas : il entre aussitôt dans une autre âme, tirée au hasard parmi les autres joueurs. Le nouveau possédé l'apprend seul, sur son écran. La table sait seulement que ce n'est plus celui qu'elle vient de délivrer.

**Si le condamné est innocent** : il reçoit l'Opprobre, une malédiction injouable qui reste collée dans sa main. La Dîme monte de 2. Le vrai possédé n'a rien eu à faire.

Ce que ça change dans la partie : démasquer le possédé n'arrête pas le jeu, ça le relance. Celui qui vient d'être délivré est le seul dont on est sûr, jusqu'au prochain tribunal. Et le nouveau possédé a joué en allié jusque-là : son deck est propre, ses habitudes aussi. Voter trop vite coûte cher, ne jamais voter laisse le possédé tranquille.

En simulation (des bots qui soupçonnent ceux qu'ils ont vus jouer des cartes louches), sur 100 tribunaux : 27 démasquent le possédé, 17 condamnent un innocent, 56 ne condamnent personne.

Le code est `Tribunal` (vote) et `ArcanaRun.ApplyVerdict` (conséquences).

## 10. Entre les combats

- **Souvenirs** : après chaque combat gagné, chacun choisit 1 carte parmi 3 de sa classe (60 % commune, 33 % rare, 7 % légendaire). Une fois sur cinq, une carte louche prend une des trois places. Une fois sur six, c'est une carte d'Accord commune à toutes les classes. On peut ne rien prendre.
- **PV** : ils ne remontent presque pas entre deux combats (15 %). Un héros tombé revient à 1 PV.
- **Carole Hotel** : repos (30 % des PV), une carte améliorée (+40 % ou 1 énergie de moins), une mention au Colporteur, et le tribunal.
- **Mentions** (au Colporteur, une par carte) :

| Mention | Effet |
|---|---|
| Vive | Coûte 1 de moins. |
| Lourde | +3 dégâts ou Armure. |
| Veilleuse | La carte reste en main d'un tour à l'autre. |
| Marquée | Pose 1 de ton Présage sur la cible. |
| Vorace 🕳 | +6 dégâts. Dévore les Présages de la cible. |
| Brouillonne 🕳 | Coûte 1 de moins. La cible est tirée au hasard. |

## 11. Toutes les cartes

112 cartes : 26 par classe, 4 cartes d'Accord, 4 jetons et malédictions.

### Le Crapaud : Carapace
| Carte | Coût | Type | Rareté | Effet | Améliorée |
|---|---|---|---|---|---|
| Coup de Langue | 1 | Attaque | Geste | 6 dégâts. | 8 dégâts. |
| Dos Rond | 1 | Parade | Geste | 5 Armure. | 7 Armure. |
| Coup de Tête | 2 | Attaque | Geste | 8 dégâts. 2 Entailles. | 11 dégâts. 3 Entailles. |
| Écrasement | 1 | Attaque | Geste | Dégâts égaux à ton Armure. | Coûte 1 de moins. |
| Vague de Vase | 1 | Attaque | Commune | 5 Armure. 5 dégâts. | 7 Armure. 7 dégâts. |
| Gifle Palmée | 1 | Attaque | Commune | 9 dégâts. Pioche 1. | 13 dégâts. Pioche 1. |
| Ventre Dur | 1 | Parade | Commune | 8 Armure. Pioche 1. | 11 Armure. Pioche 1. |
| Morsure Baveuse | 1 | Attaque | Commune | 7 dégâts. 1 Entaille. | 10 dégâts. 2 Entaille. |
| Gonflement | 2 | Parade | Commune | 12 Armure. Ce tour, qui te frappe subit 4. | 17 Armure. Ce tour, qui te frappe subit 4. |
| Provocation 🤝 | 1 | Parade | Commune | 7 Armure. Ce tour, les attaques visant un seul héros te visent, toi. | 10 Armure. Ce tour, les attaques visant un seul héros te visent, toi. |
| Bond | 1 | Attaque | Commune | 4 dégâts, 2 fois. | 6 dégâts, 2 fois. |
| Peau Offerte 🤝 | 1 | Parade | Commune | Un allié gagne autant d'Armure que tu en as. Mue. | Coûte 1 de moins. |
| Démembrement | 1 | Attaque | Rare | 8 dégâts. Le double si la cible porte une Entaille. | 11 dégâts. Le double si la cible porte une Entaille. |
| Rouleau | 0 | Attaque | Rare | 3 dégâts, +2 par Entaille sur la cible. | 4 dégâts, +2 par Entaille sur la cible. |
| Verrues | 1 | Pouvoir | Rare | Qui te frappe subit 3. | Qui te frappe subit 4. |
| Marée | 2 | Pouvoir | Rare | Chaque fois qu'une de tes cartes te donne de l'Armure : 5 dégâts à un ennemi au hasard. | Chaque fois qu'une de tes cartes te donne de l'Armure : 7 dégâts à un ennemi au hasard. |
| Langue Collante 🤝 | 2 | Parade | Rare | Ce tour, la cible subit le double des dégâts des AUTRES joueurs. 2 Entailles. Mue. | Coûte 1 de moins. |
| Forteresse | 2 | Parade | Rare | 24 Armure. Mue. | 34 Armure. Mue. |
| Colère Froide | 1 | Pouvoir | Rare | +2 Force. | +3 Force. |
| Double Peau | 2 | Parade | Rare | Double ton Armure. | Coûte 1 de moins. |
| Gloutonnerie 🕳 | 1 | Attaque | Rare | 16 dégâts. Dévore tous les Présages de la cible. | 22 dégâts. Dévore tous les Présages de la cible. |
| Éclaboussure 🕳 | 1 | Attaque | Rare | 11 dégâts à TOUS les ennemis. Chaque allié perd 4 Armure. | 15 dégâts à TOUS les ennemis. Chaque allié perd 4 Armure. |
| Carapace Éternelle | 3 | Pouvoir | Légendaire | Tu ne perds plus ton Armure d'un tour à l'autre. | Coûte 1 de moins. |
| Séisme | 2 | Attaque | Légendaire | Dégâts égaux à ton Armure, à TOUS les ennemis. | Coûte 1 de moins. |
| VII · Le Chariot 🤝 | 3 | Attaque | Légendaire | 28 dégâts. Coûte 1 de moins par allié qui a déjà attaqué ce tour. | 39 dégâts. Coûte 1 de moins par allié qui a déjà attaqué ce tour. |
| Mur Vivant 🤝 | 2 | Pouvoir | Légendaire | Quand une de tes cartes te donne de l'Armure, chaque allié en gagne la moitié. | Coûte 1 de moins. |

### Le Rat : Babioles
| Carte | Coût | Type | Rareté | Effet | Améliorée |
|---|---|---|---|---|---|
| Pickpocket | 1 | Attaque | Geste | 6 dégâts. | 8 dégâts. |
| Esquive | 1 | Parade | Geste | 5 Armure. | 7 Armure. |
| Croche-Patte | 0 | Attaque | Geste | 3 dégâts. Affaibli 1. | 4 dégâts. Affaibli 1. |
| Mise en Gage | 1 | Parade | Geste | 8 Gages. | 11 Gages. |
| Poignée de Babioles | 1 | Parade | Commune | Ajoute 3 Babioles à ta main. Mue. | Coûte 1 de moins. |
| Cape et Babiole | 1 | Parade | Commune | 6 Armure. Ajoute 1 Babiole à ta main. | 8 Armure. Ajoute 1 Babiole à ta main. |
| Coup Fourré | 1 | Attaque | Commune | 8 dégâts. Affaibli 1. | 11 dégâts. Affaibli 1. |
| Entourloupe | 1 | Parade | Commune | Pioche 3. Défausse 1. | Coûte 1 de moins. |
| Chapardage | 1 | Attaque | Commune | 7 dégâts. 5 Gages. | 10 dégâts. 7 Gages. |
| Roulade | 1 | Parade | Commune | 5 Armure. Pioche 2. | 7 Armure. Pioche 2. |
| Fléchette | 0 | Attaque | Commune | 4 dégâts. Pioche 1. | 6 dégâts. Pioche 1. |
| Pétard | 1 | Attaque | Commune | Ruse. 7 dégâts à TOUS les ennemis. | Ruse. 10 dégâts à TOUS les ennemis. |
| Final | 1 | Attaque | Rare | 4 dégâts, +5 par Attaque déjà jouée ce tour. | 6 dégâts, +5 par Attaque déjà jouée ce tour. |
| Babioles Aiguisées | 1 | Pouvoir | Rare | Tes Babioles font 3 dégâts de plus. | Tes Babioles font 4 dégâts de plus. |
| Mille Tours | 1 | Pouvoir | Rare | Chaque carte que tu joues te donne 1 Armure. | Chaque carte que tu joues te donne 2 Armure. |
| Meute 🤝 | 1 | Attaque | Rare | 5 dégâts, +6 par autre joueur qui a déjà frappé la cible ce tour. | 7 dégâts, +6 par autre joueur qui a déjà frappé la cible ce tour. |
| Fanfare 🤝 | 2 | Parade | Rare | Chaque joueur reçoit 2 Babioles dans sa main. | Coûte 1 de moins. |
| Surenchère | 1 | Parade | Rare | 8 Gages, +1 pour 2 Gages déjà posés sur la cible. | 11 Gages, +1 pour 2 Gages déjà posés sur la cible. |
| Tour de Cartes | 0 | Parade | Rare | Défausse ta main, puis pioche autant de cartes. Mue. | — |
| Tempête de Babioles | 1 | Parade | Rare | Défausse ta main. Ajoute 1 Babiole par carte défaussée, plus 1. | Coûte 1 de moins. |
| Main Basse 🕳 | 0 | Parade | Rare | Empoche tout le Gage de la cible : gagne autant d'Armure. | — |
| Tapage 🕳 | 0 | Parade | Rare | Gagne 2 énergie. Les ennemis gagnent 1 Force. | — |
| Le Pompon | 2 | Attaque | Légendaire | Dégâts égaux au Gage de la cible. Le Gage reste. | Coûte 1 de moins. |
| Éventail | 2 | Pouvoir | Légendaire | Tes Babioles frappent TOUS les ennemis. | Coûte 1 de moins. |
| 0 · Le Mat | 3 | Pouvoir | Légendaire | Chaque carte que tu joues inflige 3 à un ennemi au hasard. | Chaque carte que tu joues inflige 4 à un ennemi au hasard. |
| Le Grelot 🤝 | 1 | Attaque | Légendaire | 8 dégâts. Gagne +6 dégâts pour ce combat, puis passe dans la main d'un allié au hasard. | 11 dégâts. Gagne +6 dégâts pour ce combat, puis passe dans la main d'un allié au hasard. |
| Babiole | 0 | Attaque | Jeton | 4 dégâts. Mue. | 6 dégâts. Mue. |

### Le Hibou : Veille
| Carte | Coût | Type | Rareté | Effet | Améliorée |
|---|---|---|---|---|---|
| Coup de Bec | 1 | Attaque | Geste | 6 dégâts. | 8 dégâts. |
| Aile Repliée | 1 | Parade | Geste | 5 Armure. | 7 Armure. |
| Confession | 1 | Attaque | Geste | 4 dégâts. 2 Aveux. | 6 dégâts. 3 Aveux. |
| Bénédiction | 1 | Parade | Geste | Veille. Un héros gagne 8 Armure. | Veille. Un héros gagne 11 Armure. |
| Hululement 🤝 | 1 | Parade | Commune | Un allié gagne 4 Force pour ce tour. | Un allié gagne 6 Force pour ce tour. |
| Plume 🤝 | 1 | Parade | Commune | Un allié pioche 2 cartes. Pioche 1. | Coûte 1 de moins. |
| Sermon | 1 | Attaque | Commune | 7 dégâts. 2 Aveux. | 10 dégâts. 3 Aveux. |
| Patience | 1 | Parade | Commune | Veille. 6 Armure, +4 par tour passé dans ta main. | Veille. 8 Armure, +4 par tour passé dans ta main. |
| Serres | 2 | Attaque | Commune | Veille. 12 dégâts, +5 par tour passé dans ta main. | Veille. 17 dégâts, +5 par tour passé dans ta main. |
| Onction | 1 | Parade | Commune | Un héros récupère 6 PV. Mue. | Un héros récupère 8 PV. Mue. |
| Vigile | 1 | Parade | Commune | 7 Armure. Garde ta main à la fin de ce tour. | 10 Armure. Garde ta main à la fin de ce tour. |
| Regard Perçant | 1 | Attaque | Commune | 6 dégâts. La cible perd 4 Force ce tour. | 8 dégâts. La cible perd 6 Force ce tour. |
| Pénitence | 1 | Attaque | Rare | 4 dégâts, +3 par Aveu sur la cible. | 6 dégâts, +3 par Aveu sur la cible. |
| Charité | 1 | Pouvoir | Rare | Chaque carte que tu joues sur un allié te donne 3 Armure. | Chaque carte que tu joues sur un allié te donne 4 Armure. |
| Don 🤝 | 1 | Parade | Rare | Un allié gagne 2 énergie. | Coûte 1 de moins. |
| Veillée 🤝 | 1 | Parade | Rare | Au prochain tour, TOUS les joueurs piochent 2 cartes de plus. | Coûte 1 de moins. |
| Ferveur 🤝 | 2 | Parade | Rare | Un allié gagne 3 Force pour tout le combat. Mue. | Coûte 1 de moins. |
| Extrême-Onction | 2 | Parade | Rare | Relève un héros à terre avec 30 % de ses PV (sinon le soigne de 15 %). Mue. | Coûte 1 de moins. |
| Longue Veille | 3 | Attaque | Rare | Veille. 26 dégâts. Coûte 1 de moins par tour passé dans ta main. | Veille. 36 dégâts. Coûte 1 de moins par tour passé dans ta main. |
| Auréole | 1 | Pouvoir | Rare | À la fin de ton tour : 2 Armure par carte encore dans ta main. | À la fin de ton tour : 3 Armure par carte encore dans ta main. |
| Charité Aveugle 🕳 | 1 | Parade | Rare | Soigne de 14 PV le plus blessé de tous. Les ennemis comptent aussi. | Coûte 1 de moins. |
| Grand Pardon 🕳 | 1 | Parade | Rare | Tous les héros gagnent 8 Armure. Efface tous les Présages de tous les ennemis. | Tous les héros gagnent 11 Armure. Efface tous les Présages de tous les ennemis. |
| V · Le Pape | 3 | Pouvoir | Légendaire | Tu ne défausses plus ta main à la fin du tour. | Coûte 1 de moins. |
| Miracle 🤝 | 1 | Parade | Légendaire | TOUS les joueurs gagnent 2 énergie. Mue. | Coûte 1 de moins. |
| Sanctuaire 🤝 | 2 | Pouvoir | Légendaire | Au début de chaque tour, le héros le plus blessé gagne 7 Armure. | Au début de chaque tour, le héros le plus blessé gagne 10 Armure. |
| Dies Irae | 3 | Attaque | Légendaire | Veille. 14 dégâts à TOUS les ennemis. Le double sur ceux qui portent un Aveu. | Veille. 20 dégâts à TOUS les ennemis. Le double sur ceux qui portent un Aveu. |

### Le Serpent : Mue
| Carte | Coût | Type | Rareté | Effet | Améliorée |
|---|---|---|---|---|---|
| Crachat | 1 | Attaque | Geste | 6 dégâts. | 8 dégâts. |
| Écailles | 1 | Parade | Geste | 5 Armure. | 7 Armure. |
| Morsure | 1 | Attaque | Geste | 3 dégâts. 4 Brûlures. | 4 dégâts. 6 Brûlures. |
| Mue | 1 | Parade | Geste | Mue une carte de ta main. Pioche 2. | Coûte 1 de moins. |
| Venin | 1 | Parade | Commune | 6 Brûlures. | 8 Brûlures. |
| Fiole | 2 | Parade | Commune | 3 Brûlures sur un ennemi au hasard, 3 fois. | 4 Brûlures sur un ennemi au hasard, 3 fois. |
| Vieille Peau | 1 | Parade | Commune | 7 Armure. Mue une carte de ta main. | 10 Armure. Mue une carte de ta main. |
| Sifflement 🤝 | 1 | Parade | Commune | TOUS les ennemis perdent 6 Force ce tour. Mue. | TOUS les ennemis perdent 8 Force ce tour. Mue. |
| Coup de Queue | 2 | Attaque | Commune | 16 dégâts. Mue une carte de ta main au hasard. | 22 dégâts. Mue une carte de ta main au hasard. |
| Étincelle | 0 | Attaque | Commune | 4 dégâts. 2 Brûlures. Mue. | 6 dégâts. 3 Brûlures. Mue. |
| Anneaux | 1 | Parade | Commune | 8 Armure. Encore 8 si tu as Mué une carte ce tour. | 11 Armure. Encore 11 si tu as Mué une carte ce tour. |
| Braise | 1 | Attaque | Commune | 5 dégâts et 2 Brûlures à TOUS les ennemis. | 7 dégâts et 3 Brûlures à TOUS les ennemis. |
| Cendres | 1 | Attaque | Rare | 6 dégâts, +2 par carte que tu as Muée ce combat. | 8 dégâts, +2 par carte que tu as Muée ce combat. |
| Catalyseur | 1 | Parade | Rare | Double la Brûlure de la cible. Mue. | Coûte 1 de moins. |
| Peau Neuve | 1 | Pouvoir | Rare | Chaque carte que tu Mues te donne 3 Armure. | Chaque carte que tu Mues te donne 4 Armure. |
| Instinct | 2 | Pouvoir | Rare | Chaque carte que tu Mues te fait piocher 1. | Coûte 1 de moins. |
| Décoction 🤝 | 0 | Parade | Rare | Ce tour, chaque coup d'Attaque d'un allié pose 2 Brûlures. | — |
| Alambic | 0 | Parade | Rare | Gagne 2 énergie. Mue. | — |
| Vapeurs | 1 | Pouvoir | Rare | Au début de ton tour : 2 Brûlures à TOUS les ennemis. | Au début de ton tour : 3 Brûlures à TOUS les ennemis. |
| Brasier | 2 | Attaque | Rare | Mue toute ta main. 7 dégâts par carte Muée ainsi. Mue. | Coûte 1 de moins. |
| Combustion 🕳 | 1 | Attaque | Rare | 4 dégâts. La Brûlure de la cible part d'un coup : 2 dégâts par Brûlure, puis elle disparaît. | 6 dégâts. La Brûlure de la cible part d'un coup : 2 dégâts par Brûlure, puis elle disparaît. |
| Fumée Âcre 🕳 | 1 | Parade | Rare | 6 Brûlures à TOUS les ennemis. Chaque allié pioche 1 carte de moins au prochain tour. | 8 Brûlures à TOUS les ennemis. Chaque allié pioche 1 carte de moins au prochain tour. |
| I · Le Bateleur | 3 | Pouvoir | Légendaire | La première carte que tu joues chaque tour est jouée deux fois. | Coûte 1 de moins. |
| Bûcher des Vanités 🤝 | 9 | Attaque | Légendaire | 40 dégâts à TOUS les ennemis. Coûte 1 de moins par carte Muée par N'IMPORTE QUEL joueur pendant ce combat. | 56 dégâts à TOUS les ennemis. Coûte 1 de moins par carte Muée par N'IMPORTE QUEL joueur pendant ce combat. |
| Déluge de Feu | X | Attaque | Légendaire | Coûte X. X fois : 5 dégâts et 2 Brûlures à TOUS les ennemis. | Coûte X. X fois : 7 dégâts et 2 Brûlures à TOUS les ennemis. |
| Épidémie | 2 | Parade | Légendaire | La Brûlure de TOUS les ennemis se déclenche tout de suite, sans baisser. | Coûte 1 de moins. |

### Accord
| Carte | Coût | Type | Rareté | Effet | Améliorée |
|---|---|---|---|---|---|
| Renfort 🤝 | 1 | Parade | Commune | Un allié gagne 10 Armure. | Un allié gagne 14 Armure. |
| Confiance 🤝 | 0 | Parade | Commune | Un allié gagne 1 énergie et pioche 1 carte. Mue. | — |
| Relais 🤝 | 1 | Attaque | Rare | 7 dégâts. La prochaine Attaque d'un AUTRE joueur sur cette cible est jouée deux fois. | 10 dégâts. La prochaine Attaque d'un AUTRE joueur sur cette cible est jouée deux fois. |
| Ralliement 🤝 | 2 | Parade | Rare | TOUS les héros gagnent 9 Armure. | TOUS les héros gagnent 13 Armure. |


Jetons et malédictions : Babiole (ci-dessus), Stigmate (injouable, 2 PV perdus s'il est en main à la fin du tour), Membre fantôme (injouable, occupe la main un tour puis disparaît, glissé par certains anges), Opprobre (injouable, reste en main, reçue au tribunal).

## 12. Le bestiaire

| Ange | PV (à 4) | Ce qu'il fait |
|---|---|---|
| Chérubin Affamé | 115 | Frappe, frappe deux fois, se protège. |
| Le Clairon | 155 | Frappe tout le monde, frappe fort, se renforce. |
| Choriste | 85 | Soigne les autres anges un tour sur trois. À tuer d'abord. |
| Le Greffier | 145 | Un tour sur trois, efface tous les Présages. |
| Voix sans Bouche | 110 | Intentions cachées. Lance les mêmes Voix que le possédé. |
| L'Ophanim (élite) | 540 | Encombre les pioches de Membres fantômes, se barricade, frappe tout le monde. |
| Gabriel aux Mille Yeux (boss) | 900 | Six coups différents. Sous 40 % de PV, il s'emballe et efface les Présages. |
| Melchisédech (boss final) | 1200 | Lance des Voix lui-même. Sous 35 % de PV, il s'emballe. |

Les PV et les dégâts baissent quand on est moins de quatre (72 % des PV à trois, 46 % à deux).

## 13. Équilibrage

1000 campagnes complètes jouées par des bots (7 combats, 3 passages à l'hôtel) :

| Table | Campagnes gagnées |
|---|---|
| 4 joueurs, pas de possédé | 76 % |
| 4 joueurs, un possédé, tribunal à chaque hôtel | 51 % |
| 3 joueurs, pas de possédé | 76 % |
| 2 joueurs, pas de possédé | 39 % (à adoucir) |

Un combat normal dure 5 tours, l'élite 7, Gabriel 9, Melchisédech 11. Le possédé fait perdre une partie sur trois que la table aurait gagnée sans lui.

Tous les possédés ne se valent pas encore : un Crapaud ou un Rat possédé fait tomber la table à 23 % et 32 % de victoires, un Hibou ou un Serpent seulement à 52 % et 46 %. C'est le prochain réglage à faire.

Pour relancer la simulation : `dotnet run --project Prototype/Sim -- arcanes tout 1000`.

## 14. Pour brancher le jeu (fil Unity)

- `ArcanaCombat` : `AddHero`, `Start(rencontre)`, `Play(joueur, carte en main, cible, choix)`, `EndTurn(joueur)`, `UseVoice(joueur, voix, cible)`. Le tour des anges part tout seul quand tous les héros ont terminé.
- `ViewFor(joueur)` donne ce que ce joueur a le droit de voir : sa main, le nombre de cartes des autres, les intentions (cachées ou non). Rien ne suppose une taille de main.
- `Drain()` donne les événements depuis le dernier appel. Chacun a une visibilité (public, privé pour un joueur) et une clé `Vfx` : le nom de la carte jouée, ou un effet de règle (`grand_arcane`, `saisie`, `marque_epee`, `voix_murmure`…). La liste est dans `Docs/VFX.md`.
- `ArcanaRun` : souvenirs proposés, repos, amélioration, mention, verdict du tribunal.
- `VoteSession` et `Tribunal` : votes d'événements et tribunal.
