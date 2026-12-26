# Melchisedec : le combat à deck

Version du 8 décembre 2026, au soir. Ce document remplace l'ancien système (4 cartes à recharge), abandonné à la demande de Loïc.
Le code est dans `Prototype/Rules/Arcana/`. Tout ce qui est écrit ici est codé, testé (316 tests) et équilibré par simulation.

Ce qui a changé dans la nuit du 21 au 22 décembre, après la bêta n° 10 (Loïc : « le chien est trop fort ») :

- **Ce que les robots mesurent** (4 séries de 200 parties, `CLASSES=1 HEROS=chien,rat,hibou,serpent`) : le Chien faisait 31 dégâts par tour, contre 25 pour le Rat et le Serpent, et 27 contre 17 dans les trois premiers combats. Dans un premier combat long (`FIRST=200,80`, 8 tours ou plus), ses styles Meute et Traque faisaient 360 à 380 dégâts, les autres héros autour de 200. Plus des deux tiers venaient de ses morsures, souvent gratuites (pendant le tour des alliés), et le Croc montait sans fin (24 vu).
- **Une morsure fait 2 dégâts** (3 avant, `Balance.DogBite`), et **sa Proie prend 2 dégâts de plus** (3 avant, `Balance.PreyBonus`).
- **Le Croc a un maximum : +6** (`Balance.FangMax`), donc 8 dégâts par morsure au plus, avant Force, Marques et Proie. La pastille le dit (« son maximum »).
- **Quatre cartes baissent** : Montrer les Crocs et Ronger son Frein donnent 1 Croc (2 avant), À la Gorge fait 6 dégâts (7 avant), Sur la Piste 7 (8 avant).
- **Après** : 23 dégâts par tour, contre 24 pour le Rat et 25 pour le Serpent ; premier combat long : 246 dégâts pour la Meute, 280 pour la Traque (toujours au-dessus des autres, autour de 200 ; à baisser d'abord si le Chien reste trop fort). Il reste un peu devant au début de la partie (20 contre 17 à 18) et passe derrière à la fin (28 contre 34 à 38). Armure, PV, anges : inchangés.

Ce qui a changé le 21 décembre au soir, après la bêta n° 9 (les bêta-testeurs : « le Crapaud trop faible maintenant ») :

- **Ce que les robots mesurent** : depuis que les anges frappent 45 % plus fort, le Crapaud est le héros qui perd le plus de PV par tour (2,63, contre 2,2 à 2,35 pour les autres), et son style Forge fait 19 dégâts par tour, contre 24 à 26 pour le Rat et le Serpent. L'Épée (2 énergie, 8 dégâts) valait moins que deux Coups de Langue tant que la Forge n'avait pas atteint 5.
- **L'Épée part de 12 dégâts** (8 avant, `Balance.SwordDamage`) : 32 à la Forge maximale. **Le maximum reste à 20** : les dégâts ne grossissent toujours pas sans fin.
- **La Forge monte plus vite** : Coup d'Enclume, Ventre-Fourneau et Main sur la Garde forgent 4 (3 avant), Trempe 3 par tour (2 avant). La Forge maximale demande cinq cartes au lieu de sept.
- **Plus d'Armure** : Dos Rond 8 (6 avant, pour tous les styles du Crapaud ; pas 7, ce serait la même carte que « En Boule » du Chien), Ventre-Fourneau 8 (6 avant), La Cuirasse 15 par tour (10 avant, `Balance.CuirassePercent` 75).
- **Après** (4 séries de 200 parties) : la Forge fait 22 dégâts par tour au lieu de 19, de 21 à 25 du premier au dernier tour, avec 8 à 16 Armure (jusqu'à 115 avant le 18 décembre) ; le Crapaud perd 2,49 PV par tour. Les anges n'ont pas bougé, et la table des robots gagne autant qu'avant (5 %).

Ce qui a changé le 18 décembre au soir, après la bêta n° 7 (Loïc : « le Crapaud est trop fort », « il a trop d'armure et de dommage tous les tours », « c'est vraiment la Forge qui forge trop ») :

- **Ce que les robots mesurent** (`CLASSES=1 dotnet run -c Release --project Prototype/Sim -- cartejeu 600`, fichier `Sim/ClassStats.cs`) : la Forge était le seul style dont les dégâts montent pendant le combat. Tours 1 à 3 : 22 dégâts par tour ; tours 10 à 13 : 45. L'Armure du Crapaud forgeron suivait : 9 par tour au début, 50 aux tours 10 à 13, 84 ensuite (la Cuirasse donnait autant d'Armure que la Forge, sans plafond), soit trois à quatre fois l'Armure des autres héros. Les autres styles restent plats ou baissent.
- **La Forge a un maximum : 20** (`Balance.ForgeMax`, la Forge où le Crapaud met sa cuirasse). L'Épée s'arrête à 28 dégâts. Forger au-delà ne fait rien, et la pastille dit « Forge maximale ».
- **La Forge monte moins vite** : Coup d'Enclume, Ventre-Fourneau et Main sur la Garde forgent 3 (4, 4 et 5 avant), Trempe 2 par tour (3 avant). Avec le seul bagage, la Forge maximale arrive vers le 5e tour au lieu du 3e.
- **La Cuirasse donne 10 Armure à la fin de chaque tour** (`Balance.CuirassePercent` 50, la moitié de la Forge maximale), et sa carte le dit en chiffre. Elle arrive dans un tiers des combats d'un Crapaud forgeron (60 % avant).
- **Après** : la Forge fait 21 à 27 dégâts par tour du premier au dernier tour, et 7 à 16 Armure par tour. Son plus gros combat sur cent passe de 888 à 479 dégâts.
- **Les anges ont 93 % de leurs PV** (99 avant, `Balance.FoeHpPercent`) pour que la table reste à 35 % de victoires : 4 séries de 600 parties, 30 % sans retouche, 34 % à 93.

Ce qui a changé le 13 décembre au soir, à la demande de Loïc (« au début, c'est bien de proposer des choix de trois cartes ; pour le reste de la partie, il faut que ce soit seulement une carte par récompense » et « quand le Crapaud est en Forge maximale, je veux qu'il ait une carte spéciale dans sa main qui apparaisse, une sorte de super armure, d'où le fait qu'il ait une armure sur lui sur la carte ») :

- **Des paquets au début, puis une carte** : les trois premiers combats gagnés donnent toujours un paquet de 3 cartes, au choix parmi trois. Ensuite, chaque combat gagné ne rapporte plus qu'une carte, au choix parmi trois (ou rien). Les decks finissent à 24 cartes au lieu de 38, et la table gagne toujours une partie sur deux chez les robots (sections 4 bis et 16).
- **La Cuirasse** : la première fois dans un combat que la Forge du Crapaud atteint 20, la Forge où sa carte de héros le montre en cuirasse, la carte « La Cuirasse » arrive dans sa main. C'est un Pouvoir à 1 énergie : « À la fin de ton tour : Armure égale à ta Forge. » Elle arrive dans un combat du Crapaud sur cinq et lui donne près de 90 Armure jusqu'à la fin du combat (sections 5, 14 et 17). *Revue le 18 décembre : 10 Armure par tour, voir ci-dessus.*
- **Les anges ont 93 % de PV** (89 avant) : avec la Cuirasse, la table des robots passait de 50 à 56 % ; à 93 %, elle revient à 50 % (section 16).

Ce qui a changé le 12 décembre vers minuit, à la demande de Loïc (« dans le shop de Salem, permets de réduire son deck à 20 cartes en échange d'une somme d'argent ») :

- **Le Grand Oubli**, au bazar de Salem : pour 150 pièces, on ne garde que 20 cartes de son deck, celles qu'on choisit ; les autres sont oubliées pour de bon. Une fois par passage, seulement si le deck a plus de 20 cartes. L'écran coche 20 cartes d'avance, le joueur change ce qu'il veut. Chez les robots, la table gagne 49 % des parties (45 à 48 % sans) et les decks finissent à 38 cartes environ au lieu de 52 (sections 13 et 16).

Ce qui a changé le 12 décembre, à la demande de Loïc (« le boss final n'est pas assez fort, il faut que ce soit un vrai challenge », « je veux aussi que le boss final ait en plus des cartes qui lui sont propres en fonction de quel héros le contrôle, que ce soit le rat, le poisson, le serpent etc. », « il faut que le héros qui se révèle et qui va affronter les autres joueurs le fasse avec son deck, pas celui de Melchisédech ») :

- **Les cartes d'hôte** : au combat final, Melchisédech ajoute à son jeu trois cartes du héros qu'il porte (deux cartes différentes par héros, 12 en tout). Elles retournent contre la table ce que ce héros savait faire : la Carapace du Crapaud, les doigts du Rat, les yeux du Hibou, les Brûlures du Serpent, les bulles du Poisson, le flair du Chien (section 11).
- **Melchisédech frappe plus fort** : ses coups passent de 38 à 48 % (+5 par pas, `Balance.AwakeFinalDamage`), et ses PV selon l'hôte sont refaits avec ces cartes (`FinalHostHpPercent`). Chez les robots, la table qui l'atteint le bat environ 6 fois sur 10 avec les quatre héros de départ (8 sur 10 avant), 4 sur 10 avec le Poisson et le Chien (section 16).
- **La Révélation se joue avec son propre deck** : le possédé qui se révèle garde ses cartes, ses reliques et ses fioles, et affronte la table chacun son tour, la table d'abord. Ses coups passent par les défenses des vrais héros. Sa réserve de PV vaut deux fois et demie les PV qu'il reste à la table, corrigée selon son héros : se révéler devant une table à genoux ne rapporte presque rien (section 7).

Ce qui a changé le 11 décembre au soir, à la demande de Loïc (« certaines cartes n'ont pas d'amélioration », « la carte les vases communicants n'a pas fonctionné », « quand le traître qui se dévoile perd, il faut que les gentils aient un gros bonus, une relique très rare, spéciale, qu'on ne peut avoir que de cette manière ») :

- **Toute carte a une vraie amélioration, qui se lit sur la carte** : 19 cartes sur 314 ne gagnaient rien de lisible, elles sont corrigées (section 14).
- **Les Vases communicants** : jouée deux fois d'affilée (Déjà-vu, Bis !, Le Bateleur, L'Auréole Cabossée), la carte défaisait son propre échange. L'échange de PV n'a plus lieu qu'une fois par carte jouée.
- **Le trophée de la Révélation, « Le Diable par la Queue »** : quand le possédé se révèle et perd, chacun de ses vainqueurs gagne +1 énergie à chaque tour jusqu'à la fin de la partie. C'est la seule façon de l'obtenir (sections 7 et 13).
- **Les anges ont 89 % de PV** (82 avant), pour que la partie reste aussi dure avec ce trophée, et **le robot du possédé ne se révèle plus que devant une table à moins de 25 % de ses PV** (45 avant) (section 16).
- **Le Gage, dit comme il est joué** : « Dès que les PV de l'ange descendent à son Gage, il est saisi : il tombe aussitôt. » L'ancien texte parlait de la fin du tour, alors que la saisie est immédiate depuis le 9 décembre (section 4).

Ce qui a changé le 9 décembre vers 17 h 45 (le style le plus fort, mesuré par le fil de recherche) :

- **L'Oursin du Crapaud** gagnait 70 % des parties : avec la vie rare, l'Armure donnée à toute la table vaut plus que tout. Tous Derrière Moi donne 7 Armure (au lieu de 9), Renfort 8 (au lieu de 10), Verrues 2, Gonflement 3 Épines, Peau de Crapaud 3. L'Oursin reste le plus solide, à 64 %, au niveau du Berger.

Ce qui a changé le 9 décembre vers 17 h (les deux styles les plus faibles, d'après les mesures du fil de recherche) :

- **La Saisie tout de suite** (Rat) : un ange tombe dès que son Gage atteint ses PV, après un coup ou un Gage posé, sans attendre la fin du tour. Un trait doré sur sa barre de vie montre le Gage. Les cartes de Gage posent un peu plus (Mise en Gage 11, Chapardage 7, Surenchère 10). La Saisie passe de 44 à 53 %.
- **La Forge** (Crapaud) forge 2 de plus : Coup d'Enclume 5, Ventre-Fourneau 6, Main sur la Garde 4. De 48 à 55 %.

Ce qui a changé le 9 décembre en fin d'après-midi (mesures du fil de recherche, 10 000 parties par essai) :

- **La peau repousse** (Serpent) : quand il n'a plus rien à piocher, ses cartes Muées reviennent. Le style de la Mue passe de 36 à 48 % (section 5).
- **Fouet de Peau**, une attaque de la Mue, et un bagage de la Mue qui frappe (Mue, Fouet de Peau, Cendres). Cendres : +3 par carte Muée.
- **Le Rodage** s'obtient en 4 utilisations au lieu de 8. **La Peau de Crapaud** a d'abord été portée à 4 PV, puis remise à 3 avec le réglage de l'Oursin.

Ce qui a changé le 9 décembre après-midi (idées tirées par le fil de recherche d'un autre jeu de cartes, réécrites pour Melchisedec) :

- **La Gueule**, sixième style du Serpent : il **Gobe** un ange affaibli (un tiers de sa vie ou moins) et l'avale tout rond. Chaque **Bouchée** rend 1 énergie et fait grossir son **Ventre** pour toute la partie (section 5).
- **Le Rodage** : une carte par classe qui s'améliore toute seule après 8 utilisations (section 4 bis).
- **Le Couteau Planté** (Rat) et la **Peau de Crapaud** (Crapaud), deux cartes à part (section 4 bis).

Ce qui a changé le 9 décembre au matin :

- **Le sang versé revient à moitié** (choix de Loïc) : après un combat gagné, chaque héros récupère la moitié des PV que ses propres cartes lui ont coûtés. Jamais les coups des anges (section 13).
- **Dix-sept cartes pont neuves** entre les styles d'une même classe, écrites et mesurées par le fil de recherche (section 4 bis).
- **Le Tri** : un paquet, c'est toujours 3 cartes qui entrent et 2 qui sortent. Quand il n'y a plus de cartes de base en double, le joueur choisit lesquelles. Le deck se construit puis s'affine au lieu de gonfler (section 4 bis).
- **La partie en 4 étages et 16 combats** du fil « grande carte » est mesurée avec ces règles : la table gagne 48 %, avec un deck final de 28 cartes au lieu de 48 (section 16).

Ce qui a changé le 8 décembre dans la nuit, à la demande de Loïc (« très peu de manières de regagner de la vie », pour que les gentils « perdent s'ils mettent trop de temps à trouver la sortie ») :

- **La vie est rare.** Plus aucun soin après un combat. En combat, une carte de soin ne referme que les blessures de ce combat. La vie perdue ne revient qu'au Carole Hotel, par deux fioles et par quelques événements (section 13). Les anges frappent moins fort en échange, et traîner sur la grande carte coûte cher (section 16).

Ce qui a changé le 8 décembre au soir, à la demande de Loïc (« on n'a pas le sentiment de construire un deck », « c'est nul », « il faut que le jeu soit plus lisible ») :

- **L'Assaut général est retiré.** Marquer un ange à quatre ne déclenche plus rien. Les Marques restent, chacune avec son effet (section 4).
- **On part avec un jeu tout simple** : 5 attaques, 5 armures. Tout le reste se gagne (section 4 bis).
- **Les récompenses sont des paquets de 3 cartes** (section 4 bis). **La Maîtrise est retirée** (11 décembre, Loïc : « personne n'aime ça ») : suivre un style ne rapporte plus que ce que ses cartes font ensemble.
- **Les malus se lisent en clair** : chaque état a un nom, un chiffre et une phrase (section 4).
- **Des événements « enquête ou puissance »**, et **L'Enlèvement** avec ses cartes OVNI (section 8).
- **La grande carte ouverte** : la force des anges suit le nombre de pas (section 16).
- **Le premier combat est adouci**, **l'Aveu s'use** d'un point par tour, les styles lents rendent quelque chose tout de suite, et **le Grand Feu** a son bagage (section 4 ter, d'après les 5 000 parties du fil de recherche).

Ce qui a changé le 8 décembre au matin, à la demande de Loïc (« plein de choses pas claires », « pas assez satisfaisant ») :

- Les « Présages » s'appellent des **Marques** (section 4).
- **Le Serpent invoque un familier** qui mord et qui prend les coups à sa place (section 5).
- **Un sous-boss, la Main de Dieu** : la main de l'écran du chemin (section 15).
- **On monte en puissance pendant la partie** : il y a un trésor par chapitre (section 13).

Ce qui a changé le 7 décembre au soir et dans la nuit du 8, à la demande de Loïc :

- **Comme dans Slay the Spire 2** : l'Armure ne dure qu'un tour pour tout le monde (sauf carte qui dit le contraire), et les anges frappent toute la table à chaque tour (section 3).
- **Le Hibou a deux formes**, Lumière et Ombre : en Ombre, il frappe bien plus fort, mais sur un ange tiré au hasard et désigné d'avance (section 5).
- **Les combats sont très durs, et ce sont les événements votés qui paient** : reliques, coffre, souvenirs de boss. Le possédé peut gâcher ces récompenses (sections 8 et 13).
- **Les fioles** : trois en poche, à boire, à tendre à un allié ou à lancer (section 13).
- **Un seul tribunal** dans toute la partie, à l'hôtel du milieu (section 9).
- **Le Guichet** est réécrit en clair, et il ne démasque plus personne (section 8).

Légende des tableaux : 🤝 carte d'équipe (elle sert un allié ou toute la table), 🕳 carte louche (elle a l'air bonne, elle abîme le jeu d'équipe).

## 1. En une minute

- Chaque joueur a son deck. À chaque tour : il pioche 5 cartes, il a 3 énergies, il joue ce qu'il peut, le reste part en défausse. Quand la pioche est vide, la défausse est remélangée.
- Les quatre joueurs jouent pendant la même phase, dans l'ordre qu'ils veulent. L'ordre compte : c'est là que naissent les combos entre joueurs. Ensuite les anges agissent, et ils annoncent toujours leur coup à l'avance. Ils frappent **toute la table** : chacun pare pour soi, et l'Armure ne tient qu'un tour.
- Chaque classe a sa mécanique, ses cartes à elle, et une Marque qu'elle pose sur les ennemis. Les Marques sont des malus : chacune affaiblit l'ange à sa façon, pour toute la table.
- On part avec 5 attaques et 5 armures toutes simples. Après chaque combat, chacun choisit **un paquet de 3 cartes** parmi trois : c'est ainsi qu'on construit son deck. Au Carole Hotel, on se soigne, on améliore une carte, on achète une mention au Colporteur. Il n'y a qu'**un seul tribunal** dans la partie, à l'hôtel du milieu.
- Les combats sont durs. Ce qui fait gagner la table, ce sont les **événements votés** : un coffre de **reliques** (gardées toute la partie), des souvenirs de boss, des soins. Le possédé peut les gâcher sans se dévoiler. Chacun porte aussi jusqu'à trois **fioles**, à boire ou à tendre à un allié.
- Un joueur est possédé par Melchisédech. Il joue les mêmes cartes que les autres, mais il a trois **Voix** anonymes par combat, des cartes louches à glisser dans son deck, et parfois un bulletin en trop dans l'urne.
- Plus le possédé reste caché, plus il amasse de **Dîme**, qu'il dépense en secret pour renforcer les anges. Et au **combat final, c'est lui qui joue Melchisédech**, à un contre trois, avec son propre deck. Le démasquer à temps affaiblit ce dernier combat.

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

**Chaque personnage a plusieurs plans de jeu qui se croisent** (trois dans le jeu d'origine, quatre chez nous depuis la refonte). Un plan a toujours trois sortes de cartes : celles qui l'alimentent, celles qui le paient, et un pouvoir rare qui le fait tourner tout seul. Les meilleures cartes servent deux plans à la fois. C'est ce qui rend les choix de récompense intéressants.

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

1. Les anges annoncent leur intention (pour combien). Presque toutes leurs attaques frappent **tous les héros** : chacun pare pour soi. Certains la cachent : seul le Hibou la voit, et c'est à lui de le dire. Ou de mentir.
2. Chaque héros pioche jusqu'à 5 cartes et reçoit 3 énergies. Son Armure retombe à zéro, pour tout le monde, Crapaud compris. Seules quelques cartes la gardent : Cuir Épais (la moitié), Carapace Éternelle (toute).
3. Tout le monde joue en même temps. Une carte coûte de 0 à 3 énergies. Chaque carte jouée est annoncée à toute la table.
4. Quand chacun a terminé : les mains sont défaussées (sauf les cartes Veille), les Brûlures rongent, les Gages saisissent, puis les anges frappent.

Mots-clés (il n'y en a que quatre) :

- **Mue** : la carte disparaît pour le reste du combat une fois jouée.
- **Veille** : la carte reste en main d'un tour à l'autre.
- **Ruse** : si la carte est défaussée par un effet, elle se joue toute seule, gratuitement.
- **Injouable** : une malédiction qui occupe une place dans la main.

**Couvrir un allié.** Comme les anges frappent tout le monde, « attirer les coups » ne veut plus rien dire. Provocation fait autre chose : ce tour, le Crapaud encaisse les coups des anges **à la place de l'allié choisi**. Tout le monde le voit (« couvert par le Crapaud »). C'est la manière de sauver un allié sans Armure.

**Fioles.** Pendant son tour, un joueur peut utiliser une de ses fioles : gratuite, une seule fois, ce n'est pas une carte (section 13).

## 4. Les Marques et les états

Chaque classe pose sa Marque sur les ennemis. Une Marque est un malus de l'ange, utile à toute la table :

| Marque | Classe | Ce qu'elle fait |
|---|---|---|
| Entaille (Épée) | Crapaud | Chaque coup reçu par l'ennemi fait +1 dégât par Entaille. Baisse de 1 par tour. |
| Brûlure (Bâton) | Serpent | À la fin du tour, l'ennemi perd autant de PV que de Brûlures, puis elles baissent de 1. |
| Aveu (Coupe) | Hibou | La première carte que chaque héros joue sur cet ennemi à chaque tour lui donne autant d'Armure que d'Aveux. Baisse de 1 par tour. |
| Gage (Denier) | Rat | Ne baisse pas. Dès que les PV de l'ennemi descendent à son Gage, il est **saisi** : il tombe aussitôt. |

**Il n'y a plus d'Assaut général.** Jusqu'au 8 décembre, un ange marqué par les quatre héros perdait un cinquième de ses PV. Loïc l'a retiré (« c'est nul ») : l'écran était chargé de cases à cocher et l'effet partait presque tout seul. Les Marques gardent chacune leur effet, rien de plus. Dans le code, `Balance.Assault` vaut `false` ; les anciens champs des vues existent encore mais restent vides.

**Les Marques sautent.** Quand un ange meurt, ses Marques ne meurent pas avec lui : elles passent à l'ange vivant le plus marqué. Exception : la **Brûlure** s'éteint avec l'ange (demande de Loïc du 22 décembre 2026 : « quand on tue un monstre avec la brûlure, elle se propage, c'est pas normal »).

**Effacer.** Un ange ordinaire qui « efface les Marques » (le Greffier) retire la moitié de ce qui est empilé. Les boss effacent tout. La Voix « Parjure » du possédé coupe en deux la Marque la plus haute.

### Des états écrits en clair

Loïc : « on ne voit pas bien les débuffs ». Chaque état porté par un ange ou par un héros a maintenant un nom, un chiffre et une phrase, et l'écran n'a rien à deviner : il affiche la liste que donnent les règles (`FoeView.Statuses`, `HeroView.Statuses`), les malus d'abord. Exemple : « 5 Brûlure », et au survol « À la fin du tour, il perd 5 PV, puis la Brûlure baisse de 1 ».

| Sur un ange | Ce que dit la phrase |
|---|---|
| Sonné | Il perd son prochain coup. |
| Affaibli N | Ses coups font 25 % de dégâts en moins, encore N tours. |
| Entaille, Brûlure, Aveu, Gage | Voir le tableau des Marques. |
| Tenu | Ce tour, il subit le double des dégâts des autres joueurs. |
| Relais | La prochaine Attaque d'un autre joueur sur lui est jouée deux fois. |
| Sapé N | Chacun de ses coups fait N dégâts de moins. |
| Force N | Chacun de ses coups fait +N dégâts (c'est un bonus pour lui). |

| Sur un héros | Ce que dit la phrase |
|---|---|
| Enfermé, Derrière la Porte, Isolé | Ce que la Main de Dieu, la Porte ou l'Éclusier lui ont fait. |
| Engourdi N, Main courte N | Au prochain tour : N énergie ou N cartes de moins. |
| Force N, Piquants N | Ses attaques font +N ; qui le frappe subit N. |
| Provocation, Protégé, Main tenue | Qui encaisse à la place de qui, ce tour. |
| Coups brûlants, Bis, En Ombre | L'effet de la carte qu'il vient de jouer. |
| Armure gardée N | Ce qu'une carte ou une relique lui a fait garder du tour d'avant. |
| Un bras en moins | « Le Bras droit » (grande carte) : aucune énergie aux tours pairs, jusqu'à la Repousse (`HeroLoadout.LostArm`). |

Les héros n'ont ni Brûlure, ni Faible, ni Fragile : les anges les gênent par l'énergie, la pioche, l'enfermement et les Malédictions (des cartes mortes dans le deck).

## 4 bis. Construire son deck

Demandes de Loïc du 8 décembre : « on n'a pas le temps de faire un deck sympa », puis « on a au début que des cartes défense d'armure ou attaque simple et on construit petit à petit son deck », « les récompenses pourraient être un pack de plusieurs cartes », et enfin « la partie deckbuilding est trop absente ».

**Le jeu de départ.** Dix cartes : 5 attaques simples et 5 armures simples. Aucune ne pose de Marque.

| Classe | Attaque (x5) | Armure (x5) |
|---|---|---|
| Crapaud | Coup de Langue : 5 dégâts, 2 Armure | Dos Rond : 8 Armure |
| Rat | Pickpocket : 3 dégâts, 2 fois | Esquive : 4 Armure, pioche 1 |
| Hibou | Coup d'Aile : 6 dégâts | Aile Repliée : un héros gagne 5 Armure |
| Serpent | Coup de Croc : 7 dégâts | Écailles : 5 Armure, 3 de plus s'il a Mué une carte ce tour |

**Le Bagage.** Avant le premier combat, chacun choisit 1 bagage parmi 3 : deux paquets de style de sa classe (3 cartes qui s'ajoutent au deck) et une surprise (un souvenir rare, une relique, trois cartes de base en moins, ou trois cartes améliorées). C'est le premier paquet.

**Les paquets.** Après chacun des **trois premiers combats gagnés**, chacun choisit **un paquet de 3 cartes parmi trois** :

1. un paquet de **son style** (celui de son bagage, sinon celui dont il a le plus de cartes) ;
2. un paquet d'**un autre style** de sa classe ;
3. un **Pêle-Mêle** : pas de plan, mais des cartes un niveau plus rares. C'est le seul où peut se glisser une carte louche.

**Ensuite, une carte à la fois** (demande de Loïc du 13 décembre : « au début, c'est bien de proposer des choix de trois cartes ; pour le reste de la partie, il faut que ce soit seulement une carte par récompense »). À partir du quatrième combat gagné, chacun choisit **une carte parmi trois** de sa classe (la première est de son style), ou n'en prend aucune. Elle s'ajoute toujours au deck. Les autres récompenses en paquets (Sacre, Longue-Vue, Révélation vaincue) suivent la même règle : un paquet tant que les trois premiers combats ne sont pas passés, une carte ensuite. Chez les robots, les decks finissent à 24 cartes au lieu de 38, et la table gagne toujours une partie sur deux (section 16). Code : `Balance.PackEarly` (3 ; -1 : des paquets toute la partie), `ArcanaRun.CombatRewards` (récompenses de combat déjà données), `ArcanaRun.PackSize`, `ArcanaRun.PacksNow`.

**Le deck n'a pas de limite** (décision de Loïc du 11 décembre : « ne mets pas de limite de carte dans le deck, ne remplace pas automatiquement les cartes de base quand on obtient de nouvelles cartes ») : les 3 cartes s'ajoutent et aucune carte ne sort d'office (`Balance.PackRemove` et `PackRemoveMap` à 0). Pour alléger son deck, le joueur garde des choix volontaires : passer un paquet, Voyager Léger, la Nuée, et « Oublier une carte » au Carole Hotel (40 pièces). Avant le 11 décembre, deux cartes sortaient à chaque paquet (les cartes de base en double d'abord). Leçon mesurée : les decks finissent vers 55 cartes, et c'est bien ainsi ; plafonner son deck en passant des paquets fait perdre (decks plafonnés à 22, 28 et 34 cartes : la table gagne 19, 23 et 27 %), donc les textes ne conseillent pas de passer.

**Le Tri (ÉTEINT depuis le 11 décembre : rien ne sort plus d'office ; le code reste).** Après quatre ou cinq paquets, il ne reste plus de cartes de base en double. À partir de là, **le joueur choisit lui-même les 2 cartes qui sortent**, dans tout son deck ou dans le paquet qu'il prend (jamais une Malédiction). Il peut donc ne garder qu'une des trois cartes neuves, ou se débarrasser de deux vieilles cartes qui ne servent plus son style. S'il ne choisit pas, le jeu sort les cartes les moins utiles. Pourquoi : Loïc veut une vingtaine de combats par partie (9 décembre) ; avec 16 combats et 3 cartes par paquet, le deck finissait à 48 cartes et on ne revoyait plus ses meilleures cartes. Avec le Tri il finit à 28 cartes, et chaque paquet devient un vrai choix de construction. La démo du navigateur suit cette règle : le Tri arrive vers le cinquième combat.

Code : `Balance.PackSort`, `CardPack.Sort` (combien de cartes à choisir), `run.SortCount(joueur)`, `run.TakePack(joueur, paquet, places)` où une place vaut 0..n-1 pour le deck d'avant le paquet et n + k pour la k-ième carte du paquet, `ArcanaRun.CanSort(carte)`, `ArcanaBot.PickSort` (le choix des robots, et du jeu quand le joueur ne choisit pas).

**La Maîtrise (RETIRÉE le 11 décembre).** Elle donnait, avec 4 cartes gagnées d'un même style, une carte de ce style en plus dans la main au début de chaque combat, et avec 8, une remise d'1 énergie sur la première carte du style à chaque tour. Loïc : « enlève la Maîtrise dans le jeu, personne n'aime ça ». Plus de palier, plus de ligne sous les paquets, plus d'état « Maîtrise » : suivre son style ne rapporte que ce que ses cartes font ensemble, et l'étiquette « TON STYLE » reste sur le paquet de son style. Elle valait beaucoup : sans elle (et avec le deck sans limite), la table des robots tombait de 54 % à 18 %. Équilibre refait : les anges ont 82 % de PV (94 avant) et frappent à 95 % (115 avant), `Balance.FoeHpPercent` et `FoeDamagePercent` ; puis 89 % de PV le soir même, avec le trophée de la Révélation (section 16). Robots : la table gagne 52 à 54 % (54 % dans la bêta n° 3) ; à 80 % de PV, robot réfléchi 55 %, mêmes cartes dans un ordre au hasard 36 %, tout au hasard 13 %, et les écarts entre styles se resserrent (de 49 à 69 %, contre 42 à 67 % avec la Maîtrise) ; les combats durent comme avant (médiane 3 tours). Ne pas la remettre.

**« Va avec : … »** Sous chaque carte d'un paquet, une ligne cite jusqu'à trois cartes du deck du joueur qui vont avec elle (« Final. Va avec : Fléchette, Pickpocket. »). Rien n'est écrit à la main : chaque carte donne des choses (Armure, une Marque, une Mue, des Babioles, un cierge, un familier, de l'énergie…) et en cherche (« dégâts égaux à ton Armure » cherche de l'Armure) ; deux cartes vont ensemble quand l'une donne ce que l'autre cherche. Une carte gagnée passe avant une carte de départ. Code : `ArcanaLinks.cs` (`Tags`, `Bond`, `GoesWith`, `Line`), `run.GoesWith(joueur, carte)`, `run.GoesWithLine`, et `CardPack.Links` (une ligne par carte du paquet, ou null).

**Les cartes pont.** Trente-six cartes portent **deux styles** : elles comptent pour les deux (« ton style ») et sortent dans les paquets des deux. On peut donc jouer deux styles qui se tiennent. Crapaud : Gonflement (Oursin + Rocher), Ventre-Fourneau (Forge + Rocher), Fil du Rasoir (Forge + Scie). Rat : Tempête de Babioles (Pluie + Bonneteau), Bric-à-Brac (Double + Pluie). Hibou : Office des Ténèbres (Clair-Obscur + Berger), Dies Irae (Confessionnal + Longue Nuit), Veillée aux Chandelles (Cierges + Longue Nuit), Bénédiction (Berger + Longue Nuit). Serpent : Feu Follet (Peau Morte + Four), Les Restes (Bête + Peau Morte), Alambic (Grand Feu + Peau Morte), Déluge de Feu (Grand Feu + Four), Donner de Soi (Bête + Sang). Code : `ArcanaCard.Archetype2`, `ArcanaCard.InStyle(style)`.

Dix-sept cartes pont neuves ont été écrites et mesurées par le fil de recherche (9 décembre, `ArcanaBridges.cs`, détail dans `/mnt/project-files/recherche/RECHERCHE_CARTES_SUITE.md`, section 4 bis) : chaque paire de styles d'une même classe a maintenant au moins une carte qui la relie.
- Crapaud : Carapace Tranchante (Rocher + Scie), Verrues Tranchantes (Oursin + Scie : l'ange qui te frappe reçoit 2 Entailles), Rancune Forgée (Oursin + Forge : chaque blessure fait forger).
- Rat : Menue Monnaie (Pluie + Saisie : chaque Babiole pose 2 Gages), Ardoise (Saisie + Bonneteau), Tour de Main (Double + Bonneteau). Faux Billet (double le Gage) reste une carte de Saisie seule.
- Hibou : Nuit Gardée (Longue Nuit + Clair-Obscur), Ombre de l'Aveu (Confessionnal + Clair-Obscur), Mèche Noire (Cierges + Clair-Obscur), Cire de Confession (Cierges + Confessionnal), Pénitence Partagée (Confessionnal + Berger), Cierge Offert (Cierges + Berger).
- Serpent : Sang Brûlant (Sang + Four), Venin de Nichée (Bête + Four), Mue Sanglante (Peau Morte + Sang), Sang pour Feu (Sang + Grand Feu), Gaver (Bête + Grand Feu : coûte X, le familier mord X fois).

Mesure du fil de recherche sur 10 000 parties : la table gagne 4 à 5 points de plus, surtout l'Aveu, le Bonneteau, le Clair-Obscur, la Pluie et la Scie (+9 à +11). La partie courte a été redurcie en échange (section 16).

**Le Rodage.** Quatre Communes, une par classe, portent la mention « Rodage : s'améliore toute seule après 4 utilisations ». Le compte suit la carte d'un combat à l'autre, et le joueur le lit sur la carte (« 3 sur 4 »). D'abord réglé à 8 : le fil de recherche a mesuré que les robots jouaient ces cartes 3 à 10 fois dans toute une partie, donc presque jamais rodées. Une fois rodée, elle reste améliorée jusqu'à la fin de la partie. C'est une amélioration qui se mérite en jouant la carte, pas en passant par l'hôtel. Vieux Réflexe (Crapaud, 8 Armure), Pas de Côté (Rat, 5 Armure et pioche 1), Psaume par Cœur (Hibou, 5 Armure à un allié qui pioche 1), Langue Fourchue (Serpent, 5 dégâts et 2 Brûlures).

**Deux cartes à part.**
- *Couteau Planté* (Rat, Rare, 1) : le Rat plante son couteau dans un ange. Ensuite, chaque autre carte qu'il joue fait perdre 2 PV à cet ange. Quand l'ange tombe, le couteau revient dans sa main. Toutes ses petites cartes à 0 et à 1 deviennent des coups.
- *Peau de Crapaud* (Crapaud, Peu commune) : elle ne se joue pas et reste en main (Veille). Tant qu'elle y est, l'ange qui frappe le Crapaud perd 3 PV, et le premier coup reçu à chaque tour lui donne 1 Force. Elle prend une place dans la main : c'est son prix.

**Plus de Troc** (décision de Loïc du 22 décembre) : une carte gagnée s'ajoute toujours au deck, elle ne peut plus prendre la place d'une carte de base. Les robots troquaient toujours : sans lui, la table tombait de 12 à 3-4 % (`ANGES_COUPS=100 cartejeu 600`), et les PV des anges passent de 87 à 71 % pour compenser (`Balance.FoeHpPercent`).

**Ce que les robots mesurent.** Un jeu de départ qui ne prend aucun paquet ne gagne jamais. Avec les paquets, une table gagne une partie sur deux, et un deck finit à 23 cartes dont 17 de son style. Leçon gardée : quand l'attaque de base posait une Marque, l'Assaut général partait tout seul et ajouter des cartes affaiblissait le deck.

Dans le code : `ArcanaRun.BagOffers` / `TakeBag`, `PackOffers` / `TakePack` (classe `CardPack`), `ArcanaBag.Progress` (classe `StyleProgress` : le style suivi et son nombre de cartes), `ArcanaBot.PickPack`, `Balance.PackSize` 3, `PackEarly` 3, `PackRemove` 1. En partie à six chapitres, seul un gardien donne un paquet de 3 (`PackSizeLong`).

## 4 ter. Réglages tirés des 5 000 parties du fil de recherche

Le fil de recherche sur les cartes a mesuré 5 000 parties de robots (`/mnt/project-files/recherche/RECHERCHE_CARTES_SUITE.md`). Sa sonde est maintenant dans le simulateur (`Prototype/Sim/Probe.cs` : `PROBE=/tmp/sonde.tsv dotnet run -c Release --project Prototype/Sim -- arcanes carte 3000`). Ce qui a été corrigé le 8 décembre au soir :

| Ce qui était mesuré | Ce qui change | Résultat |
|---|---|---|
| 12 % des parties mouraient au premier combat, avant tout paquet. | **Le premier combat d'une partie est adouci** : anges à 75 % de leurs PV et 80 % de leurs dégâts (`Balance.FirstFightHp`, `FirstFightDamage`, compteur `run.Fights`). | 3 % de morts au premier combat. |
| Le Confessionnal gagnait 73 % : l'Aveu ne baissait jamais, toute la table finissait intouchable. | **L'Aveu baisse de 1 par tour**, comme l'Entaille et la Brûlure (`Balance.AveuDecay`). Sermon : 5 dégâts au lieu de 7. | 62 %. |
| Six styles « de mise en place » perdaient (41 à 48 %) : leurs cartes coûtaient de l'énergie sans rien faire tout de suite. | **Une carte qui prépare rend quelque chose tout de suite.** Faux Jumeau et Bis ! : pioche 1. Mue et Clair-Obscur : 4 Armure. Poignée de Babioles ne se Mue plus ; une Babiole fait 5. Serres coûte 1 (8 dégâts, +5 par tour gardée). Saignée ne coûte que 2 PV. Ventouse 8, Éclipse 7, Vieille Peau 8, Auréole 3. | 44 à 54 % (moyenne 56 %). |
| Le Grand Feu n'avait ni bagage ni assez de cartes. | Deux Communes neuves : **Geyser** (coûte X, X fois 8 dégâts) et **Chaudron** (6 Armure, 1 énergie de plus au prochain tour). Bagage : Alambic, Geyser, Chaudron. | 52 %. |
| Un robot Rat tournait sans fin avec Passe-Passe et un deck vidé. | Passe-Passe ne se joue que s'il reste une carte à glisser ; un robot ne joue pas plus de 40 cartes par tour. | |

L'écart entre le style le plus faible et le plus fort passe de 33 points à 24. Restent à surveiller avec de vrais joueurs : Le Double (44 %) et Clair-Obscur (48 %), que les robots jouent mal.

Fait aussi : la ligne « Va avec : … » sous une carte proposée et quatorze cartes pont (section 4 bis). **Singerie** copie maintenant la carte la plus chère jouée par un allié ce tour, et non la dernière : Le Double passe de 44 % à 58 %, et « joue ton gros coup avant moi » devient un combo qui se dit au micro. Pas encore fait, gardé pour la suite : dix-huit cartes pont neuves, un service (dupliquer, fusionner, transformer) à la place d'un paquet en fin de partie, les combos signés entre joueurs.

## 5. Les quatre classes

Chaque classe a 10 gestes (cartes de départ, toutes propres à la classe : plus aucune carte n'est partagée entre deux classes) et 34 à 42 souvenirs à gagner, rangés en cinq raretés (voir section 13). Chaque carte sert au moins un des quatre plans de jeu de la classe. La liste complète des styles et des synergies, avec ce qui vient de Slay the Spire 2 et ce qui est propre au jeu, est dans le document « Styles de jeu, synergies et raretés des cartes » remis à Loïc le 7 décembre.

### Le Crapaud (VII · Le Chariot) : la Carapace

80 PV. **Sang Épais** : il récupère 4 PV à la fin de chaque combat. Il est le seul héros à qui la vie revient toute seule (section 13). (Il ne garde plus d'Armure d'un tour à l'autre : c'est devenu une carte, Cuir Épais.)

- **Carapace** : empiler de l'Armure, puis frapper avec. Écrasement et Séisme font des dégâts égaux à son Armure. Double Peau la double. Carapace Éternelle la garde entière. Marée fait mal à chaque fois qu'il se protège.
- **Entaille** : ses Entailles ajoutent des dégâts à chaque coup, de n'importe qui. Rouleau et Démembrement les encaissent lui-même.
- **Riposte** : Provocation lui fait encaisser les coups à la place d'un allié, Verrues et Gonflement blessent ceux qui le frappent.
- **Forge** (nouveau) : il n'a qu'une seule épée, le jeton L'Épée (2 énergie, Veille, 12 dégâts). Chaque « Forge N » lui ajoute N dégâts pour tout le combat, et crée l'épée s'il ne l'a pas. Fil du Rasoir lui fait poser des Entailles, Grand Moulinet la fait frapper tout le monde, Lame Jumelle la joue deux fois, L'Épée dans le Nénuphar (Mythique) la rend gratuite. **La Cuirasse** (13 décembre) : la première fois dans un combat que sa Forge atteint 20, la Forge où sa carte de héros le montre en cuirasse, le jeton La Cuirasse arrive dans sa main (Pouvoir, 1 énergie : « À la fin de ton tour : 15 Armure »). **Depuis le 18 décembre, la Forge ne dépasse pas 20** (`Balance.ForgeMax`) : L'Épée s'arrête à 32 dégâts, et forger au-delà ne fait plus rien.
- Autour : Pas Pesant (chaque carte à 2 énergie ou plus donne de l'Armure), Rancune (+1 Force à chaque blessure), Trophée (grandit pour toute la partie quand elle achève un ennemi), Premier Sang (bonus si personne d'autre n'a encore joué ce tour).

Combos dans son deck :
- *Le Rocher* : Forteresse (24) puis Double Peau (48) puis Écrasement amélioré (48 dégâts pour 0). Au tour suivant il lui reste 24 d'Armure.
- *La Scie* : Coup de Tête (2 Entailles), Bond (2 coups, +2 chacun), Rouleau (3, +2 par Entaille, pour 0).
- *L'Oursin* : Provocation + Gonflement + Verrues. Il prend ses coups et ceux de l'allié couvert, et les anges se piquent à chaque fois.

### Le Rat (0 · Le Mat) : les Babioles

70 PV. **Mains Lestes** : au début de chaque tour, il reçoit une Babiole (0 énergie, 4 dégâts, Mue).

- **Babioles** : inonder sa main de cartes à 0. Babioles Aiguisées les fait passer de 4 à 7. Éventail les fait toucher tous les ennemis.
- **Enchaînement** : piocher, défausser, rejouer. Final fait +5 par Attaque déjà jouée ce tour. Mille Tours donne 1 Armure par carte. Le Mat inflige 3 à chaque carte.
- **Gage** : marquer l'ennemi jusqu'à le saisir. Surenchère grossit avec le Gage déjà posé. Le Pompon fait des dégâts égaux au Gage.
- **Double** (nouveau) : il copie. Faux Jumeau copie une carte de sa main, Sosies toute sa main, Singerie la dernière carte jouée par un allié ce tour. Une copie coûte 0 et disparaît à la fin du tour ou une fois jouée. Bis ! joue la carte suivante deux fois. Contrefaçon et Bric-à-Brac paient chaque carte créée (copies et Babioles). Le Roi des Rats (Mythique) joue deux fois toute carte à 0.
- Autour : Doigts Agiles (chaque carte piochée pendant son tour blesse), Bas de Laine (l'énergie non dépensée est gardée), Passe-Passe (glisse une carte de sa main à un allié : la table voit le geste, seul le destinataire sait quelle carte), Brelan (plus fort par Marque différente sur la cible).

Combos dans son deck :
- *La Pluie* : Poignée de Babioles (3) + la Babiole du tour + Babioles Aiguisées = 4 coups à 7 pour 1 énergie, puis Final à 24.
- *Le Bonneteau* : Entourloupe défausse un Pétard, qui se joue tout seul (Ruse). Tempête de Babioles défausse toute la main et la change en Babioles.
- *La Saisie* : Mise en Gage, Surenchère, Surenchère : 8, puis 20, puis 38 de Gage en deux tours. Le Pompon frappe alors à 38, et l'ennemi tombe dès que ses PV passent dessous.

### Le Hibou (V · Le Pape) : la Veille

72 PV. **Œil de Nuit** : il voit seul les intentions cachées.

- **Lumière et Ombre** (demande de Loïc : un prêtre qui passe d'une forme à l'autre) : il commence en Lumière. Certaines cartes le font passer en **Ombre**, et il y reste jusqu'à ce qu'une autre carte le ramène. En Ombre (règle du 24 décembre, demande de Loïc : « beaucoup plus de dommages », avec des coups au hasard mais « marqués sur les monstres »), **ses Attaques font le double, et l'Armure et les soins de ses cartes deviennent trois fois leur chiffre en dégâts** (deux fois, mais sur tous les anges, si la carte servait toute la table). **Il ne vise plus : l'Ombre désigne un ange au hasard**, marqué d'avance d'un sceau à tête de hibou ; dès qu'une carte est tombée sur lui, un autre est désigné (réglages `ShadowAttackPercent`, `ShadowPercent`, `ShadowAllPercent`). Quand il revient en Lumière, **chaque héros gagne 2 Armure par carte qu'il a jouée en Ombre**. Dans sa main, chaque carte dit ce qu'elle fait à la place (« 15 dégâts à l'ange désigné »), avec sa version d'Ombre de l'illustration (`CardArt/<id>_ombre`). Ses deux gestes de départ : Éclipse (dégâts, passe en Ombre) et Aube (revient en Lumière, puis de l'Armure). Souvenirs : Clair-Obscur (change de forme, pioche 2), Ombre Portée (frappe deux fois en Ombre), Pénombre (énergie et pioche au premier changement de forme du tour), Office des Ténèbres (Armure pour tous, ou dégâts à tous), Nuit Blanche (en Ombre, tout frappe tous les anges). Une fiole reste une fiole dans les deux formes.

- **Veille** : garder des cartes en main pour qu'elles grandissent. Serres prend +5 dégâts par tour d'attente, Patience +4 Armure, Longue Veille coûte 1 de moins par tour. Auréole donne de l'Armure pour chaque carte gardée. Le Pape garde toute la main.
- **Bénédictions** : jouer sur ses alliés. Force, pioche, énergie, soin, armure. Charité lui rend de l'Armure à chaque fois.
- **Aveu** : chaque Aveu protège toute la table. Pénitence et Dies Irae frappent plus fort les ennemis qui ont avoué.
- **Cierges** (nouveau) : trois emplacements. Un cierge allumé agit seul à la fin de chaque tour du Hibou : le rouge inflige 4 à l'ennemi le plus faible, le blanc donne 3 Armure au héros le plus blessé, le noir gagne 4 de charge (il part de 6). Souffler un cierge l'éteint et donne tout d'un coup : rouge 8 dégâts sur la cible, blanc 4 PV au plus blessé, noir sa charge en dégâts à TOUS les ennemis. Allumer un quatrième cierge souffle le plus ancien. La Flamme (Mèche Longue) ajoute à tous ces chiffres. Veillée aux Chandelles fait agir les cierges deux fois si le Hibou garde au moins 2 cartes en main. Le Buisson Ardent (Mythique) : souffler n'éteint plus.
- Autour : Dernier Mot (plus fort par allié qui a déjà fini son tour), Prendre sur Soi (retire les Malédictions de la main d'un allié), Silence dans les Rangs (un tour sans Voix du possédé : la Voix tentée est dépensée pour rien), Denier du Culte (Armure pour tous, qui grandit avec la jauge de Dîme).

Combos dans son deck :
- *La Longue Nuit* : Vigile garde la main, Auréole donne 2 Armure par carte gardée, et au troisième tour Longue Veille (26 dégâts pour 0) et Serres (22) partent ensemble.
- *Le Confessionnal* : Confession, Sermon, Sermon = 6 Aveux. Toute la table gagne 6 Armure par tour en frappant, et Pénitence fait 22 pour 1 énergie.
- *Le Berger* : Charité + trois bénédictions dans le tour = 9 Armure pour lui, et ses alliés ont joué un tour et demi.

### Le Serpent (I · Le Bateleur) : la Mue

66 PV. **Sang Froid** : la première carte Muée à chaque tour lui fait piocher 1.

- **Mue** : brûler ses propres cartes. Ça allège le deck (on repioche plus vite ses meilleures cartes) et ça déclenche Peau Neuve (3 Armure par Mue) et Instinct (pioche 1 par Mue). Cendres grossit à chaque carte Muée. Brasier brûle toute la main.
- **Brûlure** : un poison qui ronge à chaque tour. Catalyseur la double, Épidémie la déclenche tout de suite, Vapeurs en pose à chaque tour.
- **Alambic** : de l'énergie en plus et des sorts à coût variable. Déluge de Feu dépense tout.
- **Sang** (nouveau) : il paie en PV. Saignée (perd 3 PV, pioche 2), Morsure Profonde, Transfusion (donne ses PV à un allié). Sang Chaud donne +1 Force à chaque paiement, Dernier Souffle frappe selon les PV qui lui manquent, Fièvre donne 1 énergie de plus sous la moitié des PV, Ventouse le soigne des dégâts faits.
- **Familier** (nouveau, demande de Loïc) : le Serpent invoque une créature qui se tient à côté de lui. À la fin de son tour, elle mord l'ange le plus blessé, et sa morsure pose une Brûlure. Tant qu'elle vit, elle prend à sa place les coups que son Armure n'arrête pas. Un seul familier à la fois : le nouveau prend la place de l'ancien et garde la Morsure qu'il avait apprise, plus 1.

  | Familier | PV | Sa morsure |
  |---|---|---|
  | La Couleuvre | 8 | 3 dégâts et 1 Brûlure à l'ange le plus blessé. |
  | L'Hydre | 12 | 3 dégâts et 1 Brûlure à **tous** les anges. |
  | Le Basilic | 18 | 7 dégâts, 2 Brûlures, et sa proie est Affaiblie. |

  Le Serpent commence avec **L'Œuf** dans son jeu (une Couleuvre). Ensuite : Le Nid, Au Pied ! (le familier mord la cible deux fois), La Becquée (+6 PV et +2 Morsure pour tout le combat), L'Hydre, Les Restes (chaque carte Muée lui donne +1 Morsure), Donner de Soi, Le Basilic, Ravaler (le Serpent l'avale et récupère ses PV), La Nichée (un familier revient tout seul), Le Charmeur (il mord deux fois).
- **La peau repousse** (9 décembre) : quand le Serpent doit piocher et que sa pioche et sa défausse sont vides, ses cartes Muées reviennent dans sa défausse (pas les jetons ni les pouvoirs). Pourquoi : avec le Tri, le deck est déjà fin ; dans un long combat (gardien, Melchisédech), un Serpent qui Muait deux cartes par tour finissait la main vide. La Mue gagnait 36 % des parties chez les robots, 48 % avec cette règle, la nouvelle attaque **Fouet de Peau** (7 dégâts, encore 7 si tu as Mué une carte ce tour) et un bagage qui frappe (Mue, Fouet de Peau, Cendres). Le Sang y gagne aussi (Mue Sanglante).
- **La Gueule** (9 décembre) : le Serpent **Gobe**. S'il reste à l'ange un tiers de sa vie ou moins, il l'avale tout rond : l'ange tombe sur-le-champ, Armure comprise, et une **Bouchée** arrive dans la main du Serpent. La Bouchée coûte 0 : elle rend 1 énergie, donne 2 Morsure au familier, et fait grossir le **Ventre** de 1. Le Ventre est gardé toute la partie (12 au plus) et toute la table le voit. Crochet (0) fait 5 dégâts plus 2 par point de Ventre, Le Boa 12 plus 2 par point à tous les anges. Un gardien ou Melchisédech est trop gros pour être avalé : le Serpent lui arrache une Bouchée, une seule par tour. Cartes : Salive, Crochet, Gueule Béante (Gobe tous les anges), Grosse Bouchée, Digestion (chaque Bouchée avalée : 5 dégâts à tous), L'Appétit Vient (chaque Bouchée : pioche 1), Garde-Manger (une Bouchée contre 3 PV), Le Boa. Ravaler son familier compte comme une Bouchée. La Bouchée ne soigne pas : la vie reste rare.

  À quatre, c'est un jeu d'équipe : les alliés amènent l'ange sous le tiers et le laissent au Serpent (« il est à toi ! »). Le possédé, lui, achève l'ange juste avant, et la Bouchée est perdue : c'est plaidable une fois, pas dix. À l'écran, un trait vert sur la barre de vie de chaque ange montre le seuil.
- Autour : le mot-clé **Éphémère** (Feu Follet, Mirage : la carte non jouée est Muée à la fin du tour, ce qui nourrit le plan Mue), Fond du Sac (jouable seulement pioche vide), Crever l'Abcès (brûle les Malédictions de sa main), Ouroboros (chaque Mue blesse tous les ennemis), La Pierre Philosophale (Mythique : les Brûlures ne baissent plus).

Combos dans son deck :
- *Le Four* : Venin (6), Catalyseur (12), Épidémie (12 tout de suite), puis encore 12 à la fin du tour.
- *La Peau Morte* : Instinct + Peau Neuve, puis Mue, Vieille Peau, Étincelle : chaque carte brûlée pioche et protège. Le deck fond jusqu'à ne garder que le meilleur.
- *Le Grand Feu* : Alambic (+2 énergie) puis Déluge de Feu à 5 : 25 dégâts et 10 Brûlures sur tous les ennemis.
- *La Gueule* : un allié amène l'ange sous le tiers, Salive l'avale, la Bouchée rend l'énergie de la Salive, et Crochet (gratuit) frappe l'ange suivant avec tout le Ventre de la partie.
- *La Bête* : Les Restes, puis tout ce qui Mue (Mue, Vieille Peau, Brasier) : chaque carte brûlée donne +1 Morsure. Avec Le Charmeur, une Hydre nourrie mord tous les anges deux fois par tour, sans coûter d'énergie.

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
| **Le Relais** | Rat + tous | Relais : la prochaine Attaque d'un autre joueur sur cette cible est jouée deux fois. À poser juste avant Le Pompon ou Écrasement. |
| **Le Tour de Passe-Passe** | Rat + tous | Passe-Passe glisse une carte de la main du Rat à un allié. La table voit le geste, seul le destinataire sait quelle carte : un cadeau, ou une Malédiction si le Rat est possédé. |
| **La Singerie** | Rat + tous | Singerie copie gratuitement la dernière carte jouée par un allié ce tour. On joue sa grosse carte avant le Rat, et elle part deux fois. |
| **L'Ordre de jeu** | Crapaud, Hibou + tous | Premier Sang est plus fort si le Crapaud joue avant tout le monde, Dernier Mot grandit avec chaque allié qui a fini son tour. La table doit se parler pour savoir qui ouvre et qui ferme. |
| **Le Brelan** | Rat + tous | Brelan frappe plus fort par Marque différente posée sur la cible : chacun pose le sien, le Rat encaisse. |
| **Le Bouclier contre les Voix** | Hibou + tous | Silence dans les Rangs : ce tour, une Voix du possédé est dépensée pour rien. À poser avant le tour où la table joue son gros coup. |
| **La Saisie** | Rat + tous | Le Rat monte le Gage, les autres descendent les PV. L'ennemi tombe quand les deux se croisent. Les Brûlures comptent : elles rongent juste avant la saisie. |

Le Grelot mérite sa ligne : 8 dégâts, puis il gagne +6 et saute dans la main d'un allié au hasard. Bien joué, il fait le tour de la table et finit à 30 ou 40 dégâts pour 1 énergie. Tout le monde voit dans quelle main il s'arrête.

## 7. Le possédé

Il a le même deck que les autres et il gagne si la table tombe. Ses outils :

**Trois Voix par combat.** Une Voix est annoncée à tout le monde, sans auteur : « Une voix murmure… ». Le monstre « Voix sans Bouche » et Melchisédech lancent exactement les mêmes, donc une Voix n'est jamais une preuve.

| Voix | Effet |
|---|---|
| Murmure | Un ennemi gagne 10 Armure. |
| Faux Pas | Un ennemi gagne 2 Force. |
| Parjure | Une Marque d'un ennemi s'efface : il faudra le marquer à nouveau. |
| Engourdissement | Un héros aura 1 énergie de moins au prochain tour. |
| Stigmate | Un héros reçoit un Stigmate sur sa pioche (injouable, 2 PV perdus s'il reste en main). |

À l'écran, le possédé choisit une Voix puis vise : un ange pour Murmure, Faux Pas et Parjure (Parjure seulement sur un ange qui porte une Marque), un héros pour Engourdissement et Stigmate. Les règles disent à l'écran ce que chaque Voix peut viser (`OptionV.targets`) ; jusqu'au 13 décembre, l'écran faisait viser un héros pour toutes, et Murmure, Faux Pas et Parjure étaient refusées sans un mot (retour de Loïc : « ça marche pas ça »). Test au clic : lot VX (`-deck-click-lots VX`) : le bouton POUVOIRS, la Voix dans la feuille noire, puis sa cible, pour les cinq Voix ; chaque fois l'effet, la charge dépensée et la pastille sous la carte (Force +2 après Faux Pas, Engourdi après Engourdissement), une capture par Voix.

**Les cartes louches.** Deux par classe. Elles apparaissent parfois parmi les souvenirs proposés, à n'importe qui. Elles sont fortes sur le papier et toujours défendables : « elle faisait 16 dégâts pour 1 ! ». Mais elles dévorent les Marques, soignent l'ennemi le plus blessé, renforcent les anges ou font perdre de l'Armure aux alliés. Un allié peut en prendre une par erreur. Le possédé en prend exprès.

**Jouer mal sans le montrer.** La main est cachée : « je ne l'ai pas piochée » est toujours plausible. Il peut donner sa Force à celui qui n'a plus d'attaques, garder sa Marque pour lui, frapper le mauvais ennemi, laisser filer le tour de la Langue Collante.

**La Dîme.** Il gagne une monnaie secrète et s'en sert pour renforcer les anges ou préparer le combat final, où c'est lui qui joue Melchisédech (sections 10 et 11).

**La Révélation.** Une fois par partie, à partir du deuxième étage, en plein combat contre des anges (jamais devant un gardien, jamais au combat final), le possédé peut se révéler. Les anges s'écartent et il prend leur place, **avec son propre deck** (demande de Loïc du 12 décembre : « il faut que le héros qui se révèle et qui va affronter les autres joueurs le fasse avec son deck, pas celui de Melchisédech ») :

- Il garde ses cartes, ses reliques, ses fioles et son énergie. Il pioche, joue et défausse comme un héros ordinaire, avec les vraies règles de ses cartes.
- En face de lui, une « ombre » de chacun des trois autres : ses coups touchent le vrai héros, à travers son Armure, son Glissant, sa Garde. Les coups de la table touchent son « corps », à travers sa propre Armure. Une Marque posée sur son corps se lit sur sa pastille.
- Chacun son tour : la table joue d'abord, puis lui. Pendant que l'un joue, l'autre attend et voit chaque carte jouée.
- À l'écran (retour de Loïc du 13 décembre : « pourquoi je suis à gauche quand je me révèle ? »), chacun voit le duel comme à la table : les héros de la table à gauche, le révélé à droite, à la place des anges, chez le révélé comme chez les autres. Les coups sont des coups de héros dans les deux sens (« pourquoi c'est des attaques de main sur mon personnage ? ») : chez le révélé, l'ombre d'un héros fait son pas et frappe avec le coup de la carte que ce héros vient de jouer ; chez la table, le corps du révélé frappe avec le coup de sa propre carte, la planche retournée puisqu'il frappe depuis la droite (`ArcanaGame.RogueHitName`, `ShadeHitName` ; `CombatScreen.RogueSideView`). Plus de coup de la Main du Paradis pendant le duel. Test au clic : lot TR, quatre captures (`unity_duel_vu_du_revele`, `unity_duel_coup_sur_le_revele`, `unity_duel_vu_de_la_table`, `unity_duel_coup_du_revele`).
- Sa réserve de PV vaut deux fois et demie les PV qu'il reste aux trois autres au moment où il se révèle (60 au moins, `RevealHpByFloor`, `RevealHpMin`), corrigée selon son héros parce qu'ils ne valent pas la même chose seuls contre trois (`RevealHostPercent` : Crapaud 140 %, Rat 80, Hibou 200, Serpent 62, Poisson 135, Chien 120). Il la lit avant de se décider (`GridV.revealPool`). Se révéler devant une table à genoux ne rapporte donc presque rien : ça se joue deck contre decks.
- Le Hibou de la table voit sa prochaine main (« Sa prochaine main : … »), comme il voit les cartes cachées de Melchisédech.
- Les blessures du combat interrompu restent. S'il fait tomber la table, la partie est finie et il a gagné. S'il perd, il est délivré : il revient parmi les siens avec son jeu du premier jour, sa Dîme est coupée en deux, et Melchisédech entre en secret dans l'un des joueurs, lui compris (`ArcanaGame.Map.cs` : `GridReveal`, `RevealPool`, `GridEndRevelation` ; le duel : `ArcanaDuel.cs`).
- Avant le 12 décembre, il jouait Melchisédech en plus faible (40 % de ses PV au deuxième étage, 50 % au troisième ; ses coups à 65 puis 80 %).

**Le trophée de la Révélation : Le Diable par la Queue.** Demande de Loïc du 11 décembre : « quand le traître qui se dévoile perd, il faut que les gentils aient un gros bonus, une relique très rare, spéciale, qu'on ne peut avoir que de cette manière ». Chacun des vainqueurs du possédé révélé reçoit cette relique : **+1 énergie à chaque tour**, jusqu'à la fin de la partie, sans contrepartie. C'est la plus forte du jeu (Le Suaire à Carreaux donne la même énergie contre une carte de moins par tour).

- Une seule relique, la même pour chaque vainqueur : la table a gagné ensemble, elle est payée ensemble, et personne n'a à lire quatre textes au sortir du combat le plus tendu de la partie.
- Le vaincu ne la reçoit pas. Les héros tombés pendant le combat la reçoivent comme les autres.
- Aucun coffre, aucun insigne, aucun Bagage, aucun Jugement, aucun événement ne la donne (`Relic.Trophy`, `Relic.Ordinary`, `run.GiveTrophy`). Comme la Révélation n'a lieu qu'une fois par partie, on n'en gagne jamais deux.
- Elle est donnée avant le nouveau tirage du possédé : le prochain hôte peut en porter une. Elle compte alors comme n'importe quelle relique au combat final (3 % de PV pour Melchisédech).
- Pour le possédé, se révéler devient un vrai pari : gagner tout de suite, ou armer la table pour le reste de la partie. La force du révélé n'a pas été touchée (les premiers bêta-testeurs le trouvaient déjà trop fort en début de partie).
- Pour l'écran : un `FlowEvent` de genre `trophee` (clé et carte = l'identifiant de la relique, acteur = le vaincu, montant = le nombre de vainqueurs), une ligne de plus dans l'avis « La Révélation », et dans les vues `RelicV.trophy` et `RelicV.how` (« Ne se gagne que d'une façon… »). La Collection la range en dernier.

**Ce que la table voit.** Chaque carte jouée est publique, avec sa cible. Qui a posé quelle Marque, qui a frappé la cible de la Meute, dans quelle main le Grelot s'est arrêté, qui a pris une carte louche : tout cela est de la matière pour le tribunal.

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
- **Le Guichet** : chacun écrit en secret un nom ou « personne ». Un joueur dénoncé deux fois reçoit une malédiction (règle complète plus bas).

### Les événements où le micro s'ouvre

Demande de Loïc : des événements où le vocal s'active, pour que la table discute puis vote. Dans ces événements, le micro de tout le monde s'ouvre pendant 30 à 45 secondes, puis chacun vote. Le reste du temps, la discussion est libre ou non selon ce que décidera le jeu en ligne ; ici le temps de parole est compté, et c'est ce qui le rend précieux.

| Événement | Vote | Ce qui se passe | Ce que ça fait au possédé |
|---|---|---|---|
| **Le Marteau** | Désigner | La table confie le Marteau à un joueur. Celui-ci choisit un autre joueur et le punit : **saisir** la moitié de son argent, lui **confisquer** un souvenir au hasard, ou le **bâillonner** (1 énergie de moins au début du prochain combat). | Si la cible est le possédé, il perd en plus 1 Dîme (saisie) ou 1 Voix (bâillon), sans que personne le voie. Si la table confie le Marteau au possédé, il frappe un innocent. |
| **L'Onction** | Désigner | Un seul joueur reçoit l'huile : 1 énergie de plus au premier tour de chaque combat, jusqu'à la fin. | Donnée au possédé, elle est perdue pour le combat final, puisqu'il sera en face. |
| **La Fouille** | Désigner | Le deck entier du désigné est montré à toute la table. | Les cartes louches se voient. Un innocent en a parfois une aussi. |
| **Le Guichet** | Secret | Chacun écrit un nom ou coche « personne ». Dénoncé deux fois : une Malédiction (Stigmate) dans son deck ; la bourse secrète du possédé perd 1 Dîme si c'était lui, en gagne 1 sinon. | Dénoncer a un vrai prix, mais rien de public ne dit si la table a visé juste. |
| **Le Tour de Garde** | Désigner | Le vote de confiance (ci-dessous). | |
| **Le Fez** | Désigner | Une seule fois par partie (ci-dessous). La table coiffe un joueur, qui garde le fez jusqu'au combat final. | S'il le porte encore en tenant Melchisédech, le fez travaille pour lui. |

### Les événements qui paient

Demande de Loïc : les combats sont très durs, et les événements, si les loyaux votent bien, contrebalancent en récompensant fortement ; un possédé qui joue bien fait baisser ces récompenses. Les reliques ne viennent **que** des événements (aucun combat n'en donne).

| Événement | Vote | Si la table vote bien | Ce que le possédé peut faire |
|---|---|---|---|
| **Le Reliquaire** | Désigner celui qui ouvre | Un coffre : une relique par joueur, gardée toute la partie. | Désigné, il peut le trouver « vide » (cela lui coûte 1 Dîme). Un innocent le rate aussi 15 fois sur 100, avec la même phrase à l'écran : la table ne peut pas trancher. |
| **Le Couronnement** | Désigner | Le désigné choisit une relique insigne parmi trois. | Se faire couronner : l'insigne est perdue pour la table, et au combat final chaque relique de l'hôte donne 3 % de PV à Melchisédech. |
| **L'Offrande** | Secret : donner ou garder | Tout le monde donne : chacun choisit un souvenir de boss et récupère 15 PV. | Garder son enveloppe (25 pièces). Une enveloppe gardée : chacun améliore seulement une carte. Deux ou plus : rien, et la Dîme monte de 1. On sait combien d'enveloppes manquent, jamais lesquelles, et un loyal gourmand peut garder aussi. |
| **Le Pari** | À patte levée, juste avant un combat | Tenir : les anges ont 25 % de PV en plus et frappent 15 % plus fort ; gagné, les souvenirs sont tirés un niveau au-dessus et chacun touche 20 pièces. | Pousser au risque quand la table est blessée. À deux contre deux, son côté l'emporte. |
| **L'Arc** | À l'unanimité | Les quatre veulent : un coffre. | Un seul refus suffit, et personne ne sait de qui. |

Les autres événements paient aussi davantage qu'avant : La Balance (18 PV ou 2 améliorations), Le Champ (35 pièces ou 18 PV), Le Trou (2 améliorations aux autres), La Gamelle (30 PV), Le Tour de Garde (20 PV aux autres).

Mesure sur 600 parties de robots : si la table ne gagne rien aux événements, elle gagne 28 parties courtes sur 100 ; avec des votes moyens, 45.

### Le Guichet, en clair

Loïc ne comprenait pas cet événement. La règle est maintenant écrite à l'écran, sous le texte d'ambiance (`VoteEvent.Rules`) :

1. Chacun écrit en secret le nom du joueur qu'il croit possédé, ou coche « personne ».
2. Un joueur dénoncé **2 fois ou plus** reçoit une Malédiction (Stigmate) dans son deck.
3. S'il était vraiment possédé : sa bourse secrète **perd 1 Dîme**. Bon pour la table.
4. S'il était innocent : la bourse du possédé **gagne 1 Dîme**. Bon pour Melchisédech.
5. Le guichet ne dit jamais si la table a visé juste, ni qui a écrit quoi. On voit seulement combien de fois chacun a été dénoncé.

Rien de public ne confirme le soupçon : la jauge publique de la Dîme ne bouge pas, seule la bourse secrète change, et le possédé seul lit ce qui lui est arrivé (`EventOutcome.Whisper`). C'est la règle de Loïc pour tous les votes : une sanction ne doit pas dévoiler le traître. Avec un seul tribunal dans la partie, c'est d'autant plus important.

### Le vote de confiance : Le Tour de Garde

Demande de Loïc : un événement où la table accorde sa confiance à un joueur, avec un malus si c'est le traître, sans que cela le dévoile.

La nuit tombe, il faut que quelqu'un veille. La table désigne le veilleur. Les autres dorment et récupèrent 20 PV ; le veilleur ne récupère rien. Sur le moment, tout le monde lit exactement la même chose, quel que soit le veilleur.

Si le veilleur était le possédé, il a ouvert la porte : au combat suivant, les anges ont 15 % de PV et 1 Force de plus. La table lit alors « Quelqu'un a payé la Dîme », la même phrase que pour un achat ordinaire du possédé (section 10). Le malus est donc réel, mais il ne prouve rien : le possédé aurait pu payer ce renfort de sa poche, veilleur ou pas.

### L'événement unique : Le Fez

Demande de Loïc : un événement aléatoire unique, le chapeau de fez. Les joueurs doivent le donner à l'un d'eux. Si c'est un allié, la table est aidée au combat final ; si c'est le traître, il reçoit des cartes ou des bonus pour le combat final.

Un portemanteau au milieu du chemin, un fez rouge à gland noir, une étiquette : « Ne se prête pas. Ne se rend pas. » Le micro s'ouvre une minute, puis chacun désigne celui qui le portera. En cas d'égalité, la courte paille tranche.

- **Une seule fois par partie.** `VoteEvent.Unique` ; le déroulé demande `run.CanOffer(ev)` avant de le tirer.
- **Rien ne se passe sur le moment.** La table lit la même phrase quel que soit le camp du porteur, et rien ne bouge : ni PV, ni Dîme, ni renfort des anges. Le fez ne dévoile donc personne.
- **Le fez ne change pas de tête, la possession si.** C'est le camp du porteur *au moment du combat final* qui compte. Un possédé coiffé puis démasqué au tribunal redevient loyal, et son fez sert la table. Un loyal coiffé sur qui la possession retombe emporte le fez en face. Le porteur devient l'enjeu des tribunaux qui suivent.

| Au combat final, le porteur est | Effet | Poids mesuré (robots) |
|---|---|---|
| **À la table** (loyal) | Chaque héros commence avec 1 énergie et 1 carte de plus au premier tour. | La table gagne le combat final 8 fois de plus sur 100. |
| **Sur la chaise haute** (possédé) | Melchisédech a 20 % de PV en plus, 1 énergie de plus au premier tour, et 2 cartes « La Poignée de Main » dans son deck (coût 1 : chaque héros a 1 énergie de moins à son prochain tour ; Mue). | La table gagne le combat final 14 fois de moins sur 100. |

Le mauvais côté pèse plus lourd, exprès : trois joueurs sur quatre sont loyaux, donc coiffer au hasard est le plus souvent un bon pari, et il faut que l'erreur coûte assez pour que la discussion vaille la peine. À l'entrée dans la Salle du Trône, le fez est révélé avec les autres bonus : « la table l'a posé sur la tête du possédé », ou « il est resté loyal ».

Ce que seul le porteur lit (textes du fil lore, `EventOutcome.Whisper` et `WhisperTo`) : loyal, « Il ne tombe pas sur tes yeux. C'est la première fois que quelque chose est à ta taille. » ; possédé, « Il te va. Garde-le pour le jour où tu changeras d'habits. » Si un tribunal fait retomber la possession sur le porteur, le nouvel hôte lit seul : « Le chapeau est resté. Ce qu'il y a dessous a changé. » (`TribunalResult.Whisper`). Ces lignes ne doivent jamais passer par un écran commun.

Réglages : `Balance.FezTableEnergy`, `FezTableDraw`, `FezTableHeal`, `FezBossCard`, `FezBossCards`, `FezBossEnergy`, `FezBossHpPercent`. Le porteur est dans `run.Fez` (index du joueur, −1 si personne).

Les onze événements codés sont dans `Catalog.Events` : balance, arc, champ, trou, gamelle, guichet, marteau, onction, garde, fouille, fez. Les textes sont à habiller par le fil lore (`Docs/LORE_TEXTES.md`). Le code est `VoteSession` (`ArcanaVote.cs`) et `ArcanaRun.OpenVote / ResolveEvent / ResolveNaming / UseHammer` (`ArcanaEvents.cs`).

## 9. Le tribunal

Il n'y a qu'**un seul tribunal** dans toute la partie, au Carole Hotel du milieu (demande de Loïc). Celui qui est possédé en sortant de ce tribunal tiendra Melchisédech au combat final. Avant, la table se fait une idée avec les événements, les cartes et les fioles louches, les Voix, et les indices du fil des indices.

- Chacun écrit en secret le nom de celui qu'il croit possédé, ou s'abstient. On ne peut pas voter contre soi.
- On affiche le nombre de voix par joueur, pas qui a voté quoi.
- Il faut **plus de la moitié** de la table sur le même nom pour condamner (3 voix à quatre joueurs). Sinon, personne n'est condamné et rien ne se passe.

**Si le condamné est le possédé** : il est délivré. Il redevient un allié comme les autres et garde son deck. Toute la table se repose (30 % des PV) et la jauge de Dîme recule d'un cran. Mais Melchisédech ne part pas : il entre aussitôt dans une autre âme, tirée au hasard parmi les autres joueurs. Le nouveau possédé l'apprend seul, sur son écran. La table sait seulement que ce n'est plus celui qu'elle vient de délivrer.

**Si le condamné est innocent** : il reçoit l'Opprobre, une malédiction injouable qui reste collée dans sa main. La Dîme monte de 2 (dans la jauge, et dans la bourse du possédé). Le vrai possédé n'a rien eu à faire.

**Ce que le nouveau possédé hérite.** Son ancienneté (le Règne) repart de zéro, et il ne reçoit que la moitié de la bourse de l'ancien. Les Sceaux déjà achetés restent à Melchisédech. Le joueur délivré sait lesquels : il peut le dire à la table, et la table peut le croire ou non.

Ce que ça change dans la partie : démasquer le possédé n'arrête pas le jeu, ça le relance. Celui qui vient d'être délivré est le seul dont on est sûr, et il n'y aura pas d'autre tribunal. Et le nouveau possédé a joué en allié jusque-là : son deck est propre, ses habitudes aussi. Voter trop vite coûte cher, ne jamais voter laisse le possédé tranquille.

En simulation (des bots qui soupçonnent ceux qu'ils ont vus jouer des cartes louches), sur 100 tribunaux : 27 démasquent le possédé, 17 condamnent un innocent, 56 ne condamnent personne.

Le code est `Tribunal` (vote) et `ArcanaRun.ApplyVerdict` (conséquences).

## 10. La Dîme : ce que le possédé gagne à rester caché

Demande de Loïc : le traître a des bonus selon le temps passé caché et les objectifs qu'il réussit, et il peut s'acheter de quoi renforcer les monstres, les boss ou son combat final.

**La Dîme** est sa monnaie. La table en voit le total dans une jauge (la paupière qui s'ouvre), jamais ce qu'il en fait.

| Il gagne | Quand |
|---|---|
| +1 Dîme | À chaque combat gagné par la table sans qu'il ait été démasqué. C'est le temps qui passe. |
| +1 Dîme | S'il réussit son **objectif secret** du combat. |
| +2 Dîme | Quand le tribunal condamne un innocent. |

**Les objectifs secrets.** Au début de chaque combat, il en reçoit un, visible de lui seul. La table voit seulement, à la fin, que la jauge a monté de 2 au lieu de 1 : quelqu'un a réussi quelque chose.

| Objectif | Condition |
|---|---|
| La Chute | Qu'un autre que lui tombe à terre pendant le combat. |
| La Lenteur | Que le combat dure au moins 7 tours (9 contre un élite ou un boss). |
| La Saignée | Que la table perde au moins 30 % de ses PV pendant le combat. |
| L'Indemne | Finir le combat en meilleur état que tous les autres. |

Les robots les réussissent trois fois sur dix. Ils le poussent à des gestes qui se remarquent : traîner, se protéger seul, casser une Marque au mauvais moment.

**Sa boutique secrète.** Entre deux combats, pendant que chacun choisit son souvenir, il peut dépenser sa Dîme :

| Achat | Prix | Effet |
|---|---|---|
| Bénir les anges | 2 | Au prochain combat, les anges ont 15 % de PV en plus. |
| Aiguiser les plumes | 2 | Au prochain combat, chaque ange a +1 Force. |
| Appeler un Choriste | 3 | Au prochain combat, un Choriste de plus. |
| Sacrer le gardien | 3 | Le prochain élite ou boss a 20 % de PV en plus et commence avec 25 Armure. |
| Une Voix de plus | 1 | Au prochain combat, 4 Voix au lieu de 3. |
| Sceau de Chair | 3 | Combat final : Melchisédech a 10 % de PV en plus. |
| Sceau de Colère | 3 | Combat final : +1 Force dès le début. |
| Sceau de Hâte | 3 | Combat final : 1 carte de plus par tour, 1 énergie de plus au premier tour. |
| Sceau du Silence | 3 | Combat final : les 4 premières Marques posées sur Melchisédech ne prennent pas. |
| Sceau du Trône | 4 | Combat final : Le Greffier se tient à côté de lui. |

Quand un achat fait effet, toute la table lit « Quelqu'un a payé la Dîme : … ». Elle sait donc que le possédé est riche et ce qu'il a choisi, pas qui il est. Chaque Sceau ne s'achète qu'une fois.

Le choix est réel. En simulation, tout dépenser en Sceaux donne 40 % de victoires à la table ; tout dépenser pour renforcer les anges, 57 % ; un mélange, 53 %.

## 11. Le combat final : Melchisédech, joué par le possédé

Demande de Loïc : à la fin, le boss Melchisédech est joué par le traître.

**Qui le joue.** Celui qui est possédé au moment d'entrer. Si la possession a changé de joueur au dernier tribunal, c'est le nouveau qui prend le siège, avec peu de bonus. Son héros quitte la table : le combat se joue à trois contre un.

**Comment il joue.** Melchisédech a son propre deck, 4 énergies par tour et une main de 6 cartes (3 et 5 avant le 23 décembre) : seul contre trois, il pose une carte de plus qu'un héros. La différence : il joue **avant** la table.

1. Il pose ses cartes. Chacune devient une intention que les héros lisent : « Petite Main sur le Rat : 12 ».
2. Tout ce qu'il pose se voit. (Jusqu'au 18 décembre, une carte par tour pouvait être posée face cachée ; Loïc l'a retiré en le jouant : « je veux pas de ça ». `Balance.BossHiddenPerTurn = 0`.)
3. La table joue son tour en sachant ce qui arrive : se protéger, provoquer avec le Crapaud, ou tout miser sur l'attaque.
4. Les cartes de Melchisédech s'appliquent.

C'est ce qui garde la lecture d'intentions de Slay the Spire, avec un joueur en face : il choisit qui viser, quand se soigner, quand effacer les Marques, et il peut bluffer avec sa carte cachée.

| Carte de Melchisédech | Coût | Effet | Exemplaires |
|---|---|---|---|
| Petite Main | 1 | 8 dégâts à tous les héros. | 3 |
| Trois Fois Béni | 1 | 4 dégâts, trois fois, au même héros. | 2 |
| La Paix | 2 | 12 dégâts à tous les héros. | 2 |
| Grands Habits | 1 | 18 Armure. | 2 |
| Dent de Lait | 1 | 2 Stigmates sur la pioche d'un héros. | 1 |
| Prénom | 1 | Un héros a 1 énergie de moins à son prochain tour. | 1 |
| Trou de Mémoire | 1 | Coupe en deux sa plus grosse Marque et efface son Affaibli. | 1 |
| Le Vin | 2 | +2 Force pour tout le combat. Mue. | 1 |
| Le Pain | 2 | Récupère 60 PV. Mue. | 1 |
| Les Roues du Trône | 2 | 8 dégâts à tous, deux fois. | ajoutées à mi-combat |
| Sans Père ni Mère | 2 | Efface toutes les Marques et son Affaibli. Mue. | « Pour toujours » seulement |
| La Poignée de Main | 1 | Chaque héros a 1 énergie de moins à son prochain tour. Mue. | 2, seulement s'il porte le Fez |

**Les cartes d'hôte** (demande de Loïc du 12 décembre : « je veux aussi que le boss final ait en plus des cartes qui lui sont propres en fonction de quel héros le contrôle »). Melchisédech ajoute à son jeu trois cartes du héros qu'il porte : deux cartes différentes, l'une en deux exemplaires. Elles retournent contre la table ce que ce héros savait faire. Sur l'illustration, ce qu'il a pris au héros sort de ses habits vides.

| Héros porté | Carte | Coût | Effet | Exemplaires |
|---|---|---|---|---|
| Crapaud | Le Dos du Crapaud | 1 | 14 Armure. Jusqu'à son prochain tour, chaque Attaque qui le touche rend 3 dégâts. | 2 |
| Crapaud | L'Enclume du Crapaud | 2 | 14 dégâts à un héros. +1 Force pour tout le combat. | 1 |
| Rat | Les Doigts du Rat | 1 | Vole toute l'Armure d'un héros. | 2 |
| Rat | La Dette du Rat | 1 | 10 Gage sur un héros : dès que ses PV descendent à son Gage, il tombe. | 1 |
| Hibou | Les Serres du Hibou | 1 | 10 dégâts à un héros. Le double s'il n'a pas d'Armure. | 2 |
| Hibou | Les Yeux du Hibou | 0 | Chaque héros perd 6 Armure (juste avant les coups posés après elle). | 1 |
| Serpent | La Langue du Serpent | 1 | 3 Brûlures sur chaque héros. | 2 |
| Serpent | Le Souffle du Serpent | 1 | Double les Brûlures de chaque héros. | 1 |
| Poisson | La Bulle du Poisson | 1 | Une bulle de 18 sur un héros : elle éclate à la fin de son prochain tour. | 2 |
| Poisson | La Peau du Poisson | 1 | Glissant 2 : les 2 prochaines Attaques contre lui passent à côté. | 1 |
| Chien | Le Flair du Chien | 1 | Un héros devient la Proie : chaque coup lui fait +3 dégâts. | 1 |
| Chien | La Balle du Chien | 1 | Rejoue la carte posée juste avant celle-ci. | 2 |

Les dégâts suivent la force de Melchisédech, comme ses autres cartes. Les états posés sur les héros (Gage, Brûlure, Bulle, Proie) et sur lui (Épines, Glissant) s'affichent en clair sur les pastilles (`ArcanaStatus.cs`). Code : `ArcanaHost.cs` (`HostDeck`, `BossCard.HostClass`) ; illustrations `Resources/CardArt/hote_*.png`, dessinées par `Docs/maquette-vfx/cardart.js`.

**À la moitié de ses PV, les roues du Trône tournent** : il gagne 1 énergie par tour et deux cartes « Les Roues du Trône ». (Le lore : on frappe les vêtements de l'enfant, jamais l'enfant.)

**Ses bonus, selon ce qu'il a fait de la partie :**

| Bonus | D'où il vient | Effet |
|---|---|---|
| **Règne** | Chaque combat terminé par l'hôte actuel sans être démasqué (8 au plus). | +2 % de PV par combat. |
| **Pour toujours** | Le possédé du début l'est encore et n'a jamais été démasqué. | +1 Force, et la carte « Sans Père ni Mère ». |
| **Sceaux** | Achetés avec la Dîme. | Voir section 10. |
| **Dîme restante** | Ce qu'il n'a pas dépensé. | +1 % de PV par Dîme. |
| **Le Fez** | La table l'a posé sur sa tête et il le porte encore (section 8). | +20 % de PV, 1 énergie de plus au premier tour, 2 cartes « La Poignée de Main ». |

La table peut elle aussi entrer avec un bonus : si le porteur du Fez est resté loyal, chaque héros commence avec 1 énergie et 1 carte de plus.

Démasquer le possédé affaiblit donc directement le combat final. Sur 773 combats finaux simulés (partie courte) :

| Melchisédech entre avec | La table gagne |
|---|---|
| Un hôte tout neuf, aucun Sceau | presque toujours |
| Un hôte tout neuf, 2 Sceaux | 74 % |
| 4 combats de Règne, 2 Sceaux | 36 % |
| 6 combats de Règne (jamais démasqué), 2 Sceaux | 23 % |

Si personne ne tient le siège (partie d'entraînement sans possédé, joueur déconnecté), un robot joue Melchisédech.

## 12. Qui gagne

- **Le possédé gagne** si tous les héros tombent pendant un combat, n'importe lequel, ou si Melchisédech gagne le combat final.
- **La table gagne** si elle va au bout et bat Melchisédech. Le joueur qui le tenait est libéré, et le Paradis tombe.
- Un joueur délivré par un tribunal est dans le camp de la table jusqu'à la fin.

## 13. Entre les combats

- **Souvenirs** : après chaque combat gagné, chacun choisit 1 paquet de 3 cartes parmi trois (section 4 bis). Il y a cinq raretés, et plus un souvenir est rare, plus il est dur à obtenir. Les chances de chaque carte proposée dépendent du combat gagné :

| Rareté | Cartes par classe | Combat ordinaire | Élite | Boss |
|---|---|---|---|---|
| Commune | 10 ou 11 | 56 % | 36 % | 0 % |
| Peu commune | 10 ou 11 | 31 % | 37 % | 30 % |
| Rare | 8 ou 9 | 10,5 % | 20 % | 45 % |
| Légendaire | 4 | 2,2 % | 6 % | 20 % |
| Mythique | 2 | 0,3 % | 1 % | 5 % |

  Chaque écran sans Rare ou mieux ajoute 4 points au Rare pour l'écran suivant (pris sur le Commun), jusqu'à ce qu'il en sorte un. Une fois sur cinq, une carte louche remplace la carte la moins rare de l'écran. Il n'y a plus de cartes d'Accord communes à toutes les classes. On peut ne rien prendre. Réglages : `Balance.RarityNormal`, `RarityElite`, `RarityBoss`, `RarityPity`.
- **Trésors** (nouveau) : un par chapitre, pour qu'on se sente grandir. Après la Main de Dieu et les élites des chapitres 2 et 6 : un **coffre**, une relique par joueur. Après les boss des chapitres 1, 3 et 5 (et Gabriel en partie courte) : chacun choisit un **insigne** parmi trois. Les anges ont été durcis en échange. Dans le code : `Encounter.Chest` et `Encounter.Insigne`.
- **PV : la vie est rare.** Demande de Loïc du 8 décembre : très peu de moyens de regagner de la vie, pour que la table perde si elle traîne.
  - **Après un combat, rien ne revient.** On repart avec les PV qu'on avait à la fin (`Balance.HealAfterFightPercent` = 0). Un héros tombé revient à 1 PV. Seul le Crapaud récupère 4 PV (Sang Épais).
  - **En combat, une carte de soin ne referme que les blessures de ce combat.** Elle ne remonte jamais plus haut que les PV qu'on avait en entrant (`Balance.HealOnlyFightWounds`, `HeroView.StartHp`). À l'écran : un trait sur la barre de vie montre ce plafond. Une carte qui relève un héros tombé suit la même règle. Le soin reste utile pour tenir pendant un combat, mais il ne répare plus la partie.
  - **Le sang versé revient à moitié.** Choix de Loïc du 9 décembre (« Rendre la moitié, toujours »). Les PV qu'un héros paie avec ses propres cartes (Saignée, Transfusion, Sang Brûlant…) lui reviennent à moitié à la fin d'un combat gagné, arrondi en dessous. Les coups des anges ne sont jamais rendus. Sans cela, le style du Sang tombait à 34 % de victoires. À l'écran de victoire : « Sang versé : 6, rendu : 3 » (`Balance.SelfBleedReturnPercent` = 50, `HeroView.SelfBled`, `CombatReport.SelfBled` et `BledBack`).
  - **Ce qui rend vraiment de la vie** (sans plafond) : le Carole Hotel (30 % des PV, et 12 de plus avec la Fiole de Larmes), deux fioles (L'Eau Bénite Tiède, L'Eau-de-Vie), quelques événements bien votés (section 8), et les gains de PV max.
  - Conséquence voulue : chaque combat de plus use la table pour de bon. Aller droit à la Porte, c'est arriver frais devant Melchisédech ; se laisser promener par le possédé, c'est arriver à moitié mort.
- **Argent** : chaque combat gagné donne 20 pièces à chacun (35 pour un élite, 50 pour un boss). Une mention chez le Colporteur coûte 45.
- **Carole Hotel** : repos (30 % des PV), une carte améliorée (+40 % ou 1 énergie de moins), une mention au Colporteur, et le tribunal.
- **Le Grand Oubli** (bazar de Salem, demande de Loïc du 12 décembre) : pour 150 pièces, on ne garde que 20 cartes de son deck, celles qu'on choisit ; les autres sont oubliées pour de bon. Une fois par passage, et seulement si le deck a plus de 20 cartes (sinon l'article est grisé). L'écran coche 20 cartes d'avance : jamais une Malédiction, jamais une carte louche chez un loyal (le possédé garde les siennes), puis les plus rares, les améliorées, celles de son style, celles qui ont une mention ; il en garde au moins 6 attaques et 5 parades quand il en a. Le joueur décoche et coche ce qu'il veut, tant qu'il en garde 20. L'ordre du deck ne change pas. « Oublier une carte » (40 pièces, une carte) reste à côté. Réglages : `Balance.TrimKeep` (20), `Balance.TrimPrice` (150) ; les robots l'achètent quand leur deck a au moins 30 cartes (`FlowBot.TrimAt`). Mesures en section 16.
- **Mentions** (au Colporteur, une par carte) :

| Mention | Effet |
|---|---|
| Vive | Coûte 1 de moins. |
| Lourde | +3 dégâts ou Armure. |
| Veilleuse | La carte reste en main d'un tour à l'autre. |
| Marquée | Toujours en main au début d'un combat : au premier tour, la carte passe sur le dessus de la pioche et la main de départ la prend, même s'il y a plus de cartes Marquées que de place (10 cartes au plus). Sur toute attaque ou parade. Demande de Loïc du 13 décembre ; avant, elle posait 1 Marque sur la cible. |
| Vorace 🕳 | +6 dégâts. Dévore les Marques de la cible. |
| Brouillonne 🕳 | Coûte 1 de moins. La cible est tirée au hasard. |

### Les reliques

Un objet qu'un joueur garde toute la partie et qui agit tout seul. Tout le monde voit qui porte quoi. Il y en a 33 : 12 ordinaires et 5 insignes pour tous, 2 ordinaires et 1 insigne par classe, 3 **louches** qui servent mieux le possédé que la table, et 1 **trophée**. Elles viennent des événements votés et, depuis le 8 décembre, d'un trésor par chapitre ; le trophée ne vient que de la Révélation vaincue.

- **Le coffre** (Le Reliquaire, L'Arc) : une relique par joueur. Chacun dit laquelle il veut. Deux joueurs ne prennent pas la même : la courte paille tranche, le perdant prend une de celles qui restent. Une fois sur cinq environ, une relique louche s'y glisse.
- **L'insigne** (Le Couronnement) : plus forte, pour un seul joueur, à choisir parmi trois.
- **Le trophée** (Le Diable par la Queue) : pour chacun des vainqueurs du possédé révélé, et jamais autrement (section 7). Il n'est dans aucun coffre, aucun choix d'insignes, aucun Bagage, aucun Jugement.
- Au combat final, les reliques des héros restent. Celles du joueur qui tient Melchisédech lui donnent 3 % de PV chacune.

| Identifiant | Nom | Pour qui | Genre | Effet | Dessin |
|---|---|---|---|---|---|
| dent_de_lait | La Dent de Lait | tous | ordinaire | Au début de chaque combat : 8 Armure. | Une minuscule dent d'ange dans un écrin beaucoup trop grand. |
| auriculaire | L'Auriculaire Béni | tous | ordinaire | Au premier tour de chaque combat : pioche 2 cartes de plus. | Un petit doigt dressé sous une cloche de verre ; il pointe toujours vers la sortie. |
| plume_tombee | La Plume Tombée | tous | ordinaire | Au premier tour de chaque combat : +1 énergie. | Une plume blanche, longue comme un bras, pliée en quatre dans une poche. |
| fiole_larmes | La Fiole de Larmes | tous | ordinaire | Au Carole Hotel : récupère 12 PV de plus. | Une fiole bouchée à la cire ; dedans, une seule larme, énorme. |
| rotule | La Rotule du Portier | tous | ordinaire | +8 PV max. | Une rotule polie comme une boule d'escalier, avec une étiquette de consigne. |
| ongle_incarne | L'Ongle Incarné | tous | ordinaire | Au début de chaque combat : pose 1 de ta Marque sur chaque ennemi. | Un ongle doré planté dans un coussin de velours, comme une épingle. |
| tronc | Le Tronc des Pauvres | tous | ordinaire | Après chaque combat gagné : 12 pièces de plus. | Un tronc d'église arraché du mur, encore avec ses vis ; il tinte quand on marche. |
| oeil_de_verre | L'Œil de Verre | tous | ordinaire | Tes écrans de souvenirs proposent une carte de plus. | Un œil de verre qui regarde ailleurs que là où on le pose. |
| chapelet | Le Chapelet Sans Fin | tous | ordinaire | Tous les 3 tours : +1 énergie. | Un chapelet dont on ne trouve pas le bout ; il fait trois fois le tour du cou. |
| vertebre | La Vertèbre de Secours | tous | ordinaire | Au début de ton tour, si tu es à la moitié de tes PV ou moins : 6 Armure. | Une vertèbre accrochée derrière une vitre, avec un petit marteau. |
| calice | Le Calice Ébréché | tous | ordinaire | Quand un ange tombe : chaque héros gagne 6 Armure. | Un calice ébréché d'un côté ; quatre pailles dedans. |
| clochette | La Clochette du Bedeau | tous | ordinaire | Au début de chaque combat : le héros le plus blessé gagne 10 Armure. | Une clochette sans battant ; elle sonne quand même quand quelqu'un a mal. |
| suaire | Le Suaire à Carreaux | tous | insigne | +1 énergie à chaque tour. Tu pioches 1 carte de moins à chaque tour. | Un grand drap à carreaux de nappe, avec la marque d'un visage qui sourit. |
| tibia | Le Tibia de Saint Personne | tous | insigne | Au début de chaque combat : +2 Force. | Un tibia dans une châsse dorée ; la plaque du nom a été grattée. |
| aureole_cabossee | L'Auréole Cabossée | tous | insigne | À chaque combat, la première carte que tu joues est jouée deux fois. | Une auréole tordue, redressée à la main, qui ne tient plus qu'avec du fil de fer. |
| coeur_en_bocal | Le Cœur en Bocal | tous | insigne | +20 PV max. | Un bocal à cornichons ; dedans un cœur bat lentement, étiquette « ne pas secouer ». |
| langue_de_feu | La Langue de Feu | tous | insigne | Quand un ange tombe : chaque héros gagne 1 énergie. | Une petite flamme qui flotte au-dessus d'un bougeoir vide et tire la langue. |
| pierre_a_aiguiser | La Pierre à Aiguiser | Le Crapaud | ordinaire | Au début de chaque combat : Forge 3 (L'Épée arrive dans ta main). | Une pierre à aiguiser usée en creux, posée sur un nénuphar. |
| coquille | La Coquille d'Œuf | Le Crapaud | ordinaire | Au début de chaque tour : 3 Armure. | Une demi-coquille d'œuf portée en casque, fendue et recollée. |
| mouche_du_coche | La Mouche du Coche | Le Crapaud | insigne | Chaque fois qu'une de tes cartes te donne de l'Armure : 3 dégâts à un ennemi au hasard. | Une grosse mouche attachée par un fil à une roue de chariot ; c'est elle qui tire. |
| eteignoir | L'Éteignoir | Le Hibou | ordinaire | Au début de chaque combat : le héros le plus blessé gagne 8 Armure. | Un éteignoir de sacristie au bout d'une longue perche, coiffé comme un chapeau pointu. |
| bougeoir | Le Bougeoir de Chevet | Le Hibou | ordinaire | À la fin de ton tour : 1 Armure par carte encore dans ta main. | Un bougeoir à anse avec un livre ouvert posé dessus, page cornée. |
| veilleuse | La Veilleuse | Le Hibou | insigne | Tes cartes Veille grandissent deux fois plus vite. | Une veilleuse d'enfant en forme de lune ; elle éclaire en noir. |
| de_pipe | Le Dé Pipé | Le Rat | ordinaire | Au début de chaque combat : 2 Babioles dans ta main. | Un dé qui n'a que des six, et un sept. |
| patte_de_lapin | La Patte de Lapin | Le Rat | ordinaire | Tes Babioles font 2 dégâts de plus. | Une patte de lapin au bout d'une chaînette ; le lapin, vexé, est encore au bout de la patte. |
| couronne_en_carton | La Couronne en Carton | Le Rat | insigne | Au début de chaque tour : 1 Babiole dans ta main. | Une couronne découpée dans une boîte à gâteaux, tenue par un trombone. |
| allumette_mouillee | L'Allumette Mouillée | Le Serpent | ordinaire | Au début de chaque combat : 2 Brûlures sur chaque ennemi. | Une allumette trempée qui brûle quand même, d'une flamme verte. |
| vieille_peau | La Vieille Peau | Le Serpent | ordinaire | Chaque carte que tu Mues te donne 2 Armure. | Une mue de serpent pliée comme une chemise, avec un cintre. |
| oeuf_de_coq | L'Œuf de Coq | Le Serpent | insigne | La première carte que tu Mues à chaque tour te fait piocher 1 carte de plus. | Un œuf rond comme une bille, couvé par un coq très digne. |
| cloche_felee | La Cloche Fêlée | tous | louche 🕳 | +1 énergie à chaque tour. Au début de chaque combat, un Stigmate est glissé dans la pioche d'un allié au hasard. | Une cloche fendue du haut en bas ; elle sonne faux et quelqu'un d'autre grimace. |
| part_du_lion | La Part du Lion | tous | louche 🕳 | Après chaque combat gagné : 20 pièces de plus pour toi, 6 de moins pour chaque allié. | Une assiette avec une énorme part de gâteau ; trois miettes dans les assiettes voisines. |
| oreille_du_mur | L'Oreille du Mur | tous | louche 🕳 | Au premier tour de chaque combat : pioche 1 carte de plus. On dit qu'elle sert mieux encore celui que Melchisédech habite : 1 Voix de plus par combat. | Une oreille en plâtre arrachée à un mur, avec un morceau de papier peint. |
| diable_par_la_queue | Le Diable par la Queue | chaque vainqueur du possédé révélé | trophée | +1 énergie à chaque tour. | Un bout de queue de diable, fourchue, cloué sur un écusson de bois comme un trophée de chasse ; il frétille encore. |

### Les fioles

Comme les potions de Slay the Spire 2. Chaque joueur en porte jusqu'à trois. Une fiole sert une seule fois, ne coûte pas d'énergie et ne compte pas comme une carte. On l'utilise pendant son tour, et tout est public : qui porte quoi, qui fait boire quoi à qui.

- Trois usages : **à boire ou à tendre** à un allié (celui qui boit reçoit tous les effets), **à lancer** sur un ange, **à déboucher** (pas de cible).
- On en trouve après les combats gagnés : 40 chances sur 100 par joueur, 10 de plus après chaque combat sans fiole, 10 de moins après chaque fiole trouvée. Poches pleines : la fiole va à l'allié qui en porte le moins. Le Colporteur en vend (25 pièces, 50 pour une rare).
- Trois fioles **louches** aident et abîment à la fois (de l'énergie contre un Stigmate, de la Force contre des PV, de l'Armure pour tous contre de la Force aux anges). Un loyal peut s'en servir à bon escient ; le possédé peut « aider » un allié avec. La table voit qui en a servi une.
- La Force ne change pas les dégâts d'une fiole, et le Hibou en Ombre boit sa fiole comme tout le monde.

| Identifiant | Nom | Usage | Genre | Effet | Dessin |
|---|---|---|---|---|---|
| eau_benite | L'Eau Bénite Tiède | à boire ou à tendre | ordinaire | Un héros récupère 14 PV. | Un petit flacon en plastique en forme de sainte, le bouchon est sa couronne ; l'eau est un peu trouble. |
| sirop_de_cierge | Le Sirop de Cierge | à boire ou à tendre | ordinaire | Un héros gagne 14 Armure. | Un pot de cire fondue encore tiède, avec une mèche qui flotte dedans comme une paille. |
| vinaigre | Le Vinaigre des Quatre Voleurs | à lancer sur un ange | ordinaire | 18 dégâts à un ennemi. | Une burette de vinaigre de cantine, avec quatre petites têtes dessinées sur l'étiquette. |
| encens_liquide | L'Encens Liquide | à déboucher | ordinaire | 9 dégâts à tous les ennemis. | Un encensoir bouché avec un bouchon de liège ; de la fumée sort quand même par les trous. |
| cafe_de_sacristie | Le Café de Sacristie | à boire ou à tendre | ordinaire | Un héros gagne 2 énergie. | Une tasse ébréchée posée sur un missel ; le café est si noir qu'on ne voit pas le fond. |
| tisane | La Tisane de la Taupe | à boire ou à tendre | ordinaire | Un héros pioche 3 cartes. | Un thermos à carreaux avec une paire de lunettes rondes embuées posée dessus. |
| huile_de_coude | L'Huile de Coude | à boire ou à tendre | ordinaire | Un héros gagne 2 Force pour ce combat. | Une burette d'huile de mécanicien, avec un coude dessiné sur l'étiquette. |
| colle_a_hosties | La Colle à Hosties | à lancer sur un ange | ordinaire | Un ennemi est Affaibli pendant 2 tours. | Un pot de colle blanche d'écolier, avec une hostie collée au bout du pinceau. |
| larmes_de_crocodile | Les Larmes de Crocodile | à déboucher | ordinaire | Tous les ennemis perdent 4 Force ce tour. | Un compte-gouttes rempli de grosses larmes vertes ; un mouchoir brodé autour du goulot. |
| bouillon | Le Bouillon d'Onze Heures | à lancer sur un ange | ordinaire | Pose 7 Brûlures sur un ennemi. | Une soupière fumante avec une louche ; l'horloge peinte dessus marque onze heures. |
| eau_de_vie | L'Eau-de-Vie | à boire ou à tendre | rare | Relève un héros tombé à 30 % de ses PV. S'il est debout : il récupère 15 % de ses PV. | Une fiole de pharmacie avec une poire dedans, beaucoup trop grosse pour être passée par le goulot. |
| fond_de_calice | Le Fond de Calice | à lancer sur un ange | rare | Pose 2 de chacune des quatre Marques sur un ennemi. | Un calice presque vide ; au fond, quatre couleurs qui ne se mélangent pas. |
| bis_repetita | Le Bis Repetita | à boire ou à tendre | rare | La prochaine carte d'un héros est jouée deux fois. | Deux fioles identiques collées dos à dos, un seul bouchon pour les deux. |
| liqueur_des_peres | La Liqueur des Pères | à déboucher | rare | Chaque héros gagne 8 Armure et pioche 1 carte. | Une bouteille verte en forme de moine ventru ; quatre dés à coudre en guise de verres. |
| vin_de_messe | Le Vin de Messe | à boire ou à tendre | louche 🕳 | Un héros gagne 2 énergie et pioche 1 carte. Un Stigmate arrive dans sa main. | Une bouteille sans étiquette, entamée, rebouchée avec un mouchoir ; une trace de lèvres sur le goulot. |
| philtre_du_lundi | Le Philtre du Lundi | à boire ou à tendre | louche 🕳 | Un héros gagne 3 Force pour ce combat et perd 7 PV. | Un flacon gris avec une étiquette « lundi » ; le liquide ne bouge pas quand on le penche. |
| eau_du_bain | L'Eau du Bain | à déboucher | louche 🕳 | Chaque héros gagne 10 Armure. Les ennemis gagnent 1 Force pour ce combat. | Une bassine d'eau savonneuse ; un petit canard à auréole flotte dessus. |

## 14. Toutes les cartes

Environ 330 cartes : pour chacun des six héros, 10 gestes de départ en deux cartes (une attaque, une armure), ses souvenirs en trois styles, ses cartes louches et son souvenir interdit ; 5 cartes OVNI ; 14 Atouts ; les jetons et les malédictions. 🤝 = carte d'équipe, 🕳 = carte louche. « Geste » = carte de départ. Tableaux produits par `dotnet run --project Prototype/Sim -- arcanes cartes`.

**Toute carte a une vraie amélioration, qui se lit sur la carte** (retour de Loïc du 11 décembre : « certaines cartes n'ont pas d'amélioration », La Cloche et La Cloche+ avaient le même texte et le même coût). Une carte améliorée gagne l'une de ces trois choses : un chiffre qui monte (écrit sur la carte), 1 énergie de moins (jamais sous 1, sauf un Pouvoir), ou elle ne se Mue plus. La colonne « Améliorée » dit laquelle. À l'hôtel, une phrase sous la carte le redit en clair (« 4 au lieu de 3. », « Coûte 1 énergie au lieu de 2. », « Elle ne se Mue plus. »). Garde-fous : `AmeliorationsTests` (toutes les cartes qui peuvent entrer dans un deck) ; revue : `dotnet run --project Prototype/Sim -- ameliorations tout`.

### Le Crapaud : Le Rocher, La Scie, La Forge
| Carte | Coût | Type | Rareté | Effet | Améliorée |
|---|---|---|---|---|---|
| Coup de Langue | 1 | Attaque | Geste | 6 dégâts. | 8 dégâts. |
| Dos Rond | 1 | Parade | Geste | 8 Armure. | 11 Armure. |
| Ventre Dur | 1 | Parade | Commune | 7 Armure. Pioche 1. | 10 Armure. Pioche 1. |
| Vague de Vase | 1 | Attaque | Commune | 5 Armure. 5 dégâts. | 7 Armure. 7 dégâts. |
| Écrasement | 1 | Attaque | Commune | 4 dégâts, plus ton Armure. | 6 dégâts, plus ton Armure. |
| Gonflement | 2 | Parade | Commune | 12 Armure. Ce tour, celui qui te frappe subit 3. | 17 Armure. Ce tour, celui qui te frappe subit 3. |
| Provocation 🤝 | 1 | Parade | Commune | 8 Armure. Ce tour, tu prends les coups à la place de cet allié. | 11 Armure. Ce tour, tu prends les coups à la place de cet allié. |
| Renfort 🤝 | 1 | Parade | Commune | Un allié gagne 8 Armure. | Un allié gagne 11 Armure. |
| Peau Offerte 🤝 | 1 | Parade | Commune | Un allié gagne autant d'Armure que toi. Mue. | Elle ne se Mue plus. |
| Gifle Palmée | 1 | Attaque | Commune | 3 dégâts, 3 fois. | 4 dégâts, 3 fois. |
| Morsure Baveuse | 1 | Attaque | Commune | 7 dégâts. 1 Entaille. | 10 dégâts. 2 Entailles. |
| Bond | 1 | Attaque | Commune | 5 dégâts, 2 fois. | 7 dégâts, 2 fois. |
| Coup de Tête | 2 | Attaque | Commune | 11 dégâts. 3 Entailles. | 15 dégâts. 4 Entailles. |
| Premier Sang 🤝 | 1 | Attaque | Commune | 7 dégâts. Si personne d'autre n'a joué ce tour, 3 Entailles. | 10 dégâts. Si personne d'autre n'a joué ce tour, 4 Entailles. |
| Coup d'Enclume | 1 | Attaque | Commune | 6 dégâts. Forge 4. | 8 dégâts. Forge 6. |
| Vieux Réflexe | 1 | Parade | Commune | 8 Armure. Rodage. | 11 Armure. Rodage. |
| Forteresse | 2 | Parade | Peu commune | 24 Armure. Mue. | 34 Armure. Mue. |
| Cuir Épais | 1 | Pouvoir | Peu commune | Tu gardes la moitié de ton Armure d'un tour à l'autre. | Coûte 0 énergie au lieu de 1. |
| Verrues | 1 | Pouvoir | Peu commune | Pendant tout le combat, celui qui te frappe subit 2. | Pendant tout le combat, celui qui te frappe subit 3. |
| Tous Derrière Moi 🤝 | 2 | Parade | Peu commune | TOUS les héros gagnent 6 Armure. | TOUS les héros gagnent 8 Armure. |
| Démembrement | 1 | Attaque | Peu commune | 7 dégâts. Le double si la cible a une Entaille. | 10 dégâts. Le double si la cible a une Entaille. |
| Rouleau | 1 | Attaque | Peu commune | 4 dégâts, +3 par Entaille sur la cible. | 6 dégâts, +3 par Entaille sur la cible. |
| Colère Froide | 1 | Pouvoir | Peu commune | Gagne 2 Force pour tout le combat. | Gagne 3 Force pour tout le combat. |
| Gloutonnerie 🕳 | 1 | Attaque | Peu commune | 16 dégâts. Dévore toutes les Marques de la cible. | 22 dégâts. Dévore toutes les Marques de la cible. |
| Éclaboussure 🕳 | 1 | Attaque | Peu commune | 11 dégâts à TOUS les anges. Chaque allié perd 4 Armure. | 15 dégâts à TOUS les anges. Chaque allié perd 4 Armure. |
| Ventre-Fourneau | 1 | Parade | Peu commune | 8 Armure. Forge 4. | 11 Armure. Forge 6. |
| Main sur la Garde | 1 | Parade | Peu commune | L'Épée revient dans ta main. Forge 4. | L'Épée revient dans ta main. Forge 6. |
| Pas Pesant | 1 | Pouvoir | Peu commune | Chaque carte à 2 énergie ou plus te donne 5 Armure. | Chaque carte à 2 énergie ou plus te donne 7 Armure. |
| Carapace Tranchante | 1 | Parade | Peu commune | 6 Armure. Puis 1 Entaille sur la cible par 5 Armure que tu as. | 8 Armure. Puis 1 Entaille sur la cible par 5 Armure que tu as. |
| Verrues Tranchantes | 1 | Pouvoir | Peu commune | Chaque ange qui te frappe, même paré, reçoit 2 Entailles. | Coûte 0 énergie au lieu de 1. |
| Peau de Crapaud | 0 | Parade | Peu commune | Injouable. Veille. Tant qu'elle est dans ta main, chaque ange qui te frappe perd 3 PV. | Injouable. Veille. Tant qu'elle est dans ta main, chaque ange qui te frappe perd 4 PV. |
| Double Peau | 2 | Parade | Rare | Double ton Armure. | Coûte 1 énergie au lieu de 2. |
| Marée | 2 | Pouvoir | Rare | Chaque fois qu'une carte te donne de l'Armure, un ange au hasard subit 4 dégâts. | Chaque fois qu'une carte te donne de l'Armure, un ange au hasard subit 6 dégâts. |
| Rancune | 1 | Pouvoir | Rare | Chaque fois qu'un ange te blesse, gagne 1 Force. | Coûte 0 énergie au lieu de 1. |
| Langue Collante 🤝 | 2 | Parade | Rare | Ce tour, tes alliés font le double de dégâts à la cible. Mue. | Coûte 1 énergie au lieu de 2. |
| Trophée | 1 | Attaque | Rare | 9 dégâts. Si elle achève l'ange, elle gagne 4 dégâts pour toute la partie. | 13 dégâts. Si elle achève l'ange, elle gagne 4 dégâts pour toute la partie. |
| Trempe | 1 | Pouvoir | Rare | Au début de ton tour, Forge 3. | Au début de ton tour, Forge 4. |
| Fil du Rasoir | 1 | Pouvoir | Rare | Forge 2. Pendant tout le combat, L'Épée pose 2 Entailles à chaque coup. | Forge 2. Pendant tout le combat, L'Épée pose 3 Entailles à chaque coup. |
| Grand Moulinet | 2 | Pouvoir | Rare | Forge 3. L'Épée frappe TOUS les anges pendant tout le combat. | Coûte 1 énergie au lieu de 2. |
| Rancune Forgée | 1 | Pouvoir | Rare | Chaque fois qu'un ange te blesse, Forge 2. | Chaque fois qu'un ange te blesse, Forge 3. |
| Mur Vivant 🤝 | 2 | Pouvoir | Légendaire | Quand une carte te donne de l'Armure, chaque allié en gagne la moitié. | Coûte 1 énergie au lieu de 2. |
| Carapace Éternelle | 3 | Pouvoir | Légendaire | Ton Armure ne tombe plus à la fin du tour. | Coûte 2 énergie au lieu de 3. |
| Séisme | 2 | Attaque | Légendaire | Dégâts égaux à ton Armure, à TOUS les anges. | Coûte 1 énergie au lieu de 2. |
| Lame Jumelle | 2 | Pouvoir | Légendaire | Forge 4. L'Épée est jouée deux fois pendant tout le combat. | Coûte 1 énergie au lieu de 2. |
| VII · Le Chariot 🤝 | 3 | Attaque | Mythique | 28 dégâts. Coûte 1 de moins par allié qui a déjà attaqué ce tour. | 39 dégâts. Coûte 1 de moins par allié qui a déjà attaqué ce tour. |
| L'Épée dans le Nénuphar | 2 | Pouvoir | Mythique | Forge 10. L'Épée ne coûte plus rien. | Coûte 1 énergie au lieu de 2. |
| La Porte | 2 | Parade | Interdit | 30 Armure. Jusqu'à ton prochain tour, tu encaisses tous les coups à la place de tes alliés, qui ne peuvent rien jouer sur toi. Mue. | 42 Armure. Jusqu'à ton prochain tour, tu encaisses tous les coups à la place de tes alliés, qui ne peuvent rien jouer sur toi. Mue. |
| L'Épée | 2 | Attaque | Jeton | Veille. 12 dégâts. | — |
| La Cuirasse | 1 | Pouvoir | Jeton | À la fin de ton tour, gagne 15 Armure. | — |

### Le Rat : La Pluie, Le Bonneteau, La Saisie
| Carte | Coût | Type | Rareté | Effet | Améliorée |
|---|---|---|---|---|---|
| Pickpocket | 1 | Attaque | Geste | 3 dégâts, 2 fois. | 4 dégâts, 2 fois. |
| Esquive | 1 | Parade | Geste | 4 Armure. Pioche 1. | 6 Armure. Pioche 1. |
| Poignée de Babioles | 1 | Parade | Commune | Ajoute 3 Babioles à ta main. | Ajoute 4 Babioles à ta main. |
| Cape et Babiole | 1 | Parade | Commune | 6 Armure. Ajoute 1 Babiole à ta main. | 8 Armure. Ajoute 1 Babiole à ta main. |
| Faux Jumeau | 1 | Parade | Commune | Fais une Copie d'une carte de ta main. Pioche 1. | Fais une Copie d'une carte de ta main. Pioche 2. |
| Croche-Patte | 0 | Attaque | Commune | 3 dégâts. Affaibli 1. | 4 dégâts. Affaibli 1. |
| Fléchette | 0 | Attaque | Commune | 3 dégâts. Pioche 1. | 4 dégâts. Pioche 1. |
| Coup Fourré | 1 | Attaque | Commune | 7 dégâts. Affaibli 1. | 10 dégâts. Affaibli 1. |
| Entourloupe | 1 | Parade | Commune | Pioche 3. Défausse 1. | Pioche 4. Défausse 1. |
| Roulade | 1 | Parade | Commune | 4 Armure. Pioche 2. | 6 Armure. Pioche 2. |
| Pétard | 1 | Attaque | Commune | Ruse. 7 dégâts à TOUS les anges. | Ruse. 10 dégâts à TOUS les anges. |
| Passe-Passe 🤝 | 1 | Parade | Commune | Donne une carte de ta main à un allié. Pioche 2. | Donne une carte de ta main à un allié. Pioche 3. |
| Chapardage | 1 | Attaque | Commune | 6 dégâts. 7 Gages. | 8 dégâts. 10 Gages. |
| Mise en Gage | 1 | Parade | Commune | 12 Gages. | 17 Gages. |
| Pas de Côté | 1 | Parade | Commune | 5 Armure. Pioche 1. Rodage. | 7 Armure. Pioche 1. Rodage. |
| Babioles Aiguisées | 1 | Pouvoir | Peu commune | Tes Babioles font 3 dégâts de plus pendant tout le combat. | Tes Babioles font 4 dégâts de plus pendant tout le combat. |
| Bis ! | 1 | Parade | Peu commune | La prochaine carte que tu joues ce tour est jouée deux fois. Pioche 1. | La prochaine carte que tu joues ce tour est jouée deux fois. Pioche 2. |
| Singerie 🤝 | 1 | Parade | Peu commune | Reçois une Copie de la meilleure carte jouée par un allié ce tour. Pioche 1. | Reçois une Copie de la meilleure carte jouée par un allié ce tour. Pioche 2. |
| Tempête de Babioles | 1 | Parade | Peu commune | Défausse ta main. Ajoute 1 Babiole par carte défaussée, plus 1. | Défausse ta main. Ajoute 1 Babiole par carte défaussée, plus 2. |
| Final | 1 | Attaque | Peu commune | 4 dégâts, +4 par carte jouée avant elle ce tour. | 6 dégâts, +4 par carte jouée avant elle ce tour. |
| Doigts Agiles | 1 | Pouvoir | Peu commune | Chaque carte que tu pioches pendant ton tour fait 3 dégâts à un ange au hasard. | Chaque carte que tu pioches pendant ton tour fait 4 dégâts à un ange au hasard. |
| Relais 🤝 | 1 | Attaque | Peu commune | 7 dégâts. La prochaine Attaque d'un allié sur cette cible est jouée deux fois. | 10 dégâts. La prochaine Attaque d'un allié sur cette cible est jouée deux fois. |
| Surenchère | 1 | Parade | Peu commune | 8 Gages, plus la moitié du Gage de la cible. | 11 Gages, plus la moitié du Gage de la cible. |
| Main Basse 🕳 | 0 | Parade | Peu commune | Empoche le Gage de la cible : gagne autant d'Armure. Pioche 1. | Empoche le Gage de la cible : gagne autant d'Armure. Pioche 2. |
| Tapage 🕳 | 0 | Parade | Peu commune | Gagne 2 énergie. Les anges gagnent 1 Force. | Gagne 3 énergie. Les anges gagnent 1 Force. |
| Menue Monnaie | 1 | Pouvoir | Peu commune | Chaque Babiole qui touche un ange lui pose aussi 2 Gages. | Chaque Babiole qui touche un ange lui pose aussi 3 Gages. |
| Ardoise | 1 | Attaque | Peu commune | 4 dégâts, puis 3 Gages par carte jouée avant elle ce tour. | 6 dégâts, puis 3 Gages par carte jouée avant elle ce tour. |
| Tour de Main | 1 | Parade | Peu commune | Pioche 2, puis fais une Copie d'une carte de ta main. | Pioche 3, puis fais une Copie d'une carte de ta main. |
| Bric-à-Brac | 1 | Attaque | Rare | 5 dégâts, +5 par Babiole ou Copie reçue ce tour. | 7 dégâts, +5 par Babiole ou Copie reçue ce tour. |
| Contrefaçon | 1 | Pouvoir | Rare | Chaque Babiole ou Copie reçue te donne 2 Armure. | Chaque Babiole ou Copie reçue te donne 3 Armure. |
| Fanfare 🤝 | 2 | Parade | Rare | Chaque joueur reçoit 2 Babioles. | Coûte 1 énergie au lieu de 2. |
| Meute 🤝 | 1 | Attaque | Rare | 5 dégâts, +6 par allié qui a déjà frappé la cible ce tour. | 7 dégâts, +6 par allié qui a déjà frappé la cible ce tour. |
| Mille Tours | 1 | Pouvoir | Rare | Chaque carte que tu joues te donne 1 Armure. | Chaque carte que tu joues te donne 2 Armure. |
| Bas de Laine | 1 | Pouvoir | Rare | L'énergie que tu ne dépenses pas est gardée pour le tour suivant. | Coûte 0 énergie au lieu de 1. |
| Tour de Cartes | 0 | Parade | Rare | Défausse ta main, puis pioche autant de cartes. Mue. | Elle ne se Mue plus. |
| Brelan 🤝 | 1 | Attaque | Rare | 6 dégâts, +7 par Marque différente sur la cible. | 8 dégâts, +7 par Marque différente sur la cible. |
| Faux Billet | 1 | Parade | Rare | Double le Gage de la cible. Mue. | Elle ne se Mue plus. |
| Couteau Planté | 1 | Parade | Rare | Chaque autre carte que tu joues fait 2 dégâts à la cible. Le couteau revient quand la cible tombe. Mue. | Chaque autre carte que tu joues fait 3 dégâts à la cible. Le couteau revient quand la cible tombe. Mue. |
| Éventail | 2 | Pouvoir | Légendaire | Tes Babioles frappent TOUS les anges pendant tout le combat. | Coûte 1 énergie au lieu de 2. |
| Le Grelot 🤝 | 1 | Attaque | Légendaire | 8 dégâts. Elle gagne 6 dégâts pour le combat, puis passe à un allié au hasard. | 11 dégâts. Elle gagne 6 dégâts pour le combat, puis passe à un allié au hasard. |
| Sosies | 2 | Parade | Légendaire | Fais une Copie de chaque carte de ta main. Mue. | Coûte 1 énergie au lieu de 2. |
| Le Pompon | 2 | Attaque | Légendaire | Dégâts égaux au Gage de la cible. | Coûte 1 énergie au lieu de 2. |
| Le Roi des Rats | 3 | Pouvoir | Mythique | Pendant tout le combat, tes cartes à 0 énergie sont jouées deux fois. | Coûte 2 énergie au lieu de 3. |
| 0 · Le Mat | 3 | Pouvoir | Mythique | Chaque carte que tu joues fait 3 dégâts à un ange au hasard. | Chaque carte que tu joues fait 4 dégâts à un ange au hasard. |
| La Moufle | 0 | Parade | Interdit | Ce tour, un allié ne peut pas tomber : le coup qui l'aurait fait tomber est pour toi. Mue. | Elle ne se Mue plus. |
| Babiole | 0 | Attaque | Jeton | 4 dégâts. Mue. | — |

### Le Hibou : Clair-Obscur, La Longue Nuit, Le Berger
| Carte | Coût | Type | Rareté | Effet | Améliorée |
|---|---|---|---|---|---|
| Coup d'Aile | 1 | Attaque | Geste | 5 dégâts. | 7 dégâts. |
| Aile Repliée | 1 | Parade | Geste | Un héros gagne 5 Armure. | Un héros gagne 7 Armure. |
| Éclipse | 1 | Attaque | Commune | 7 dégâts. Passe en Ombre. | 10 dégâts. Passe en Ombre. |
| Aube | 1 | Parade | Commune | Passe en Lumière. Un héros gagne 6 Armure. | Passe en Lumière. Un héros gagne 8 Armure. |
| Ombre Portée | 1 | Attaque | Commune | 7 dégâts. En Ombre, elle frappe deux fois. | 10 dégâts. En Ombre, elle frappe deux fois. |
| Bénédiction | 1 | Parade | Commune | Un héros gagne 8 Armure. | Un héros gagne 11 Armure. |
| Regard Perçant | 1 | Attaque | Commune | 6 dégâts. La cible perd 4 Force ce tour. | 8 dégâts. La cible perd 6 Force ce tour. |
| Coup de Bec | 1 | Attaque | Commune | Veille. 6 dégâts, +3 par tour passé dans ta main. | Veille. 8 dégâts, +3 par tour passé dans ta main. |
| Serres | 2 | Attaque | Commune | Veille. 12 dégâts, +5 par tour passé dans ta main. | Veille. 17 dégâts, +5 par tour passé dans ta main. |
| Patience | 1 | Parade | Commune | Veille. 7 Armure, +3 par tour passé dans ta main. | Veille. 10 Armure, +3 par tour passé dans ta main. |
| Vigile | 1 | Parade | Commune | 8 Armure. Garde toute ta main à la fin du tour. | 11 Armure. Garde toute ta main à la fin du tour. |
| Cierge Rouge | 1 | Attaque | Commune | Veille. 4 dégâts à TOUS les anges, +2 par tour passé dans ta main. | Veille. 6 dégâts à TOUS les anges, +2 par tour passé dans ta main. |
| Cierge Blanc | 1 | Parade | Commune | Veille. Pioche 1, +1 par tour passé dans ta main. | Veille. Pioche 2, +1 par tour passé dans ta main. |
| Confession | 1 | Attaque | Commune | 5 dégâts. 2 Aveux. | 7 dégâts. 3 Aveux. |
| Sermon | 1 | Attaque | Commune | 3 dégâts et 1 Aveu à TOUS les anges. | 4 dégâts et 2 Aveux à TOUS les anges. |
| Hululement 🤝 | 1 | Parade | Commune | Un allié gagne 4 Force pour ce tour. | Un allié gagne 6 Force pour ce tour. |
| Plume 🤝 | 1 | Parade | Commune | Un allié pioche 2 cartes. | Un allié pioche 3 cartes. |
| Confiance 🤝 | 0 | Parade | Commune | Un allié gagne 1 énergie et pioche 1. Mue. | Un allié gagne 1 énergie et pioche 2. Mue. |
| Onction | 1 | Parade | Commune | Un héros récupère 6 PV. Mue. | Un héros récupère 8 PV. Mue. |
| Psaume par Cœur | 1 | Parade | Commune | Un héros gagne 6 Armure. Rodage. | Un héros gagne 8 Armure. Rodage. |
| Clair-Obscur | 1 | Parade | Peu commune | Change de forme, puis 5 Armure. Pioche 1. | Change de forme, puis 7 Armure. Pioche 1. |
| Dernier Mot 🤝 | 1 | Attaque | Peu commune | Veille. 6 dégâts, +6 par allié qui a déjà fini son tour. | Veille. 8 dégâts, +6 par allié qui a déjà fini son tour. |
| Auréole | 1 | Pouvoir | Peu commune | À la fin de ton tour, gagne 3 Armure par carte encore dans ta main. | À la fin de ton tour, gagne 4 Armure par carte encore dans ta main. |
| Cierge Noir | 2 | Attaque | Peu commune | Veille. 12 dégâts à TOUS les anges. Coûte 1 de moins par tour passé dans ta main. | Veille. 17 dégâts à TOUS les anges. Coûte 1 de moins par tour passé dans ta main. |
| Souffle | 1 | Parade | Peu commune | Tes autres cartes Veille en main gagnent 2 tours. | Tes autres cartes Veille en main gagnent 3 tours. |
| Mèche Longue | 1 | Pouvoir | Peu commune | Tes cartes Veille grandissent deux fois plus vite pendant tout le combat. | Coûte 0 énergie au lieu de 1. |
| Pénitence | 1 | Attaque | Peu commune | 4 dégâts, +3 par Aveu sur la cible. | 6 dégâts, +3 par Aveu sur la cible. |
| Charité | 1 | Pouvoir | Peu commune | Chaque carte que tu joues sur un allié te donne 3 Armure. | Chaque carte que tu joues sur un allié te donne 4 Armure. |
| Don 🤝 | 1 | Parade | Peu commune | Un allié gagne 2 énergie. Mue. | Un allié gagne 3 énergie. Mue. |
| Prendre sur Soi 🤝 | 1 | Parade | Peu commune | Retire les Malédictions de la main d'un allié. 6 Armure, +5 par carte retirée. | Retire les Malédictions de la main d'un allié. 8 Armure, +5 par carte retirée. |
| Charité Aveugle 🕳 | 1 | Parade | Peu commune | Le plus blessé de tous, anges compris, récupère 14 PV. | Le plus blessé de tous, anges compris, récupère 20 PV. |
| Grand Pardon 🕳 | 1 | Parade | Peu commune | TOUS les héros gagnent 8 Armure. Efface toutes les Marques des anges. | TOUS les héros gagnent 11 Armure. Efface toutes les Marques des anges. |
| Nuit Gardée | 1 | Parade | Peu commune | Veille. Un héros gagne 5 Armure, +3 par tour passé dans ta main. | Veille. Un héros gagne 7 Armure, +3 par tour passé dans ta main. |
| Ombre de l'Aveu | 1 | Attaque | Peu commune | 2 Aveux. En Ombre : 3 dégâts par Aveu sur la cible. | 3 Aveux. En Ombre : 3 dégâts par Aveu sur la cible. |
| Mèche Noire | 1 | Parade | Peu commune | Passe en Ombre, puis 8 Armure. | Passe en Ombre, puis 11 Armure. |
| Cire de Confession | 1 | Parade | Peu commune | Veille. 2 Aveux, +1 par tour passé dans ta main. | Veille. 3 Aveux, +1 par tour passé dans ta main. |
| Pénitence Partagée | 1 | Parade | Peu commune | 3 Aveux. Le héros le plus blessé pioche 1. | 4 Aveux. Le héros le plus blessé pioche 1. |
| Pénombre | 1 | Pouvoir | Rare | Ton premier changement de forme de chaque tour te donne 1 énergie. | Coûte 0 énergie au lieu de 1. |
| Office des Ténèbres 🤝 | 2 | Parade | Rare | TOUS les héros gagnent 9 Armure. | TOUS les héros gagnent 13 Armure. |
| Longue Veille | 3 | Attaque | Rare | Veille. 26 dégâts. Coûte 1 de moins par tour passé dans ta main. | Veille. 36 dégâts. Coûte 1 de moins par tour passé dans ta main. |
| Veillée 🤝 | 1 | Parade | Rare | Au prochain tour, TOUS les joueurs piochent 2 cartes de plus. | Au prochain tour, TOUS les joueurs piochent 3 cartes de plus. |
| Chandelier | 1 | Pouvoir | Rare | Au début de ton tour, si tu as gardé 2 cartes Veille ou plus, gagne 1 énergie. | Coûte 0 énergie au lieu de 1. |
| Veillée aux Chandelles | 1 | Pouvoir | Rare | À la fin de ton tour, inflige 2 dégâts à TOUS les anges par carte Veille en main. | À la fin de ton tour, inflige 3 dégâts à TOUS les anges par carte Veille en main. |
| Procession 🤝 | 2 | Parade | Rare | Veille. TOUS les héros gagnent 5 Armure, +2 par tour passé dans ta main. | Veille. TOUS les héros gagnent 7 Armure, +2 par tour passé dans ta main. |
| Denier du Culte 🤝 | 1 | Parade | Rare | TOUS les héros gagnent 4 Armure, +1 par carte que toute la table a jouée ce tour. | TOUS les héros gagnent 6 Armure, +1 par carte que toute la table a jouée ce tour. |
| Extrême-Onction 🤝 | 2 | Parade | Rare | Veille. Relève un héros tombé avec 30 % de ses PV. Mue. | Coûte 1 énergie au lieu de 2. |
| Ferveur 🤝 | 2 | Parade | Rare | Un allié gagne 3 Force pour le combat. Mue. | Un allié gagne 4 Force pour le combat. Mue. |
| Silence dans les Rangs 🤝 | 1 | Parade | Rare | Les Voix du possédé se taisent jusqu'au prochain tour. TOUS les héros gagnent 5 Armure. Mue. | Les Voix du possédé se taisent jusqu'au prochain tour. TOUS les héros gagnent 7 Armure. Mue. |
| Cierge Offert 🤝 | 1 | Parade | Rare | Veille. Un allié gagne 3 Force pour ce tour, +2 par tour passé dans ta main. | Veille. Un allié gagne 4 Force pour ce tour, +2 par tour passé dans ta main. |
| Nuit Blanche | 2 | Pouvoir | Légendaire | Pendant tout le combat, en Ombre, ton Armure changée en dégâts frappe TOUS les anges. | Coûte 1 énergie au lieu de 2. |
| Le Grand Soir | 2 | Parade | Légendaire | Tes cartes Veille en main ne coûtent rien ce tour. | Coûte 1 énergie au lieu de 2. |
| Miracle 🤝 | 2 | Parade | Légendaire | TOUS les joueurs gagnent 2 énergie. Mue. | Coûte 1 énergie au lieu de 2. |
| Sanctuaire 🤝 | 2 | Pouvoir | Légendaire | Au début de chaque tour, le héros le plus blessé gagne 7 Armure. | Au début de chaque tour, le héros le plus blessé gagne 10 Armure. |
| Dies Irae | 3 | Attaque | Légendaire | Veille. 14 dégâts à TOUS les anges, le double sur ceux qui ont un Aveu. | Veille. 20 dégâts à TOUS les anges, le double sur ceux qui ont un Aveu. |
| Le Buisson Ardent | 3 | Pouvoir | Mythique | À la fin de ton tour, tes cartes Veille en main agissent sans être jouées. | Coûte 2 énergie au lieu de 3. |
| V · Le Pape | 3 | Pouvoir | Mythique | Tu ne défausses plus ta main à la fin du tour. | Coûte 2 énergie au lieu de 3. |
| La Cloche | 1 | Parade | Interdit | TOUS les joueurs piochent 3 cartes. Jusqu'à ton prochain tour, chaque attaque ennemie frappe tous les héros. Mue. | TOUS les joueurs piochent 4 cartes. Jusqu'à ton prochain tour, chaque attaque ennemie frappe tous les héros. Mue. |

### Le Serpent : Le Four, La Bête, La Peau Morte
| Carte | Coût | Type | Rareté | Effet | Améliorée |
|---|---|---|---|---|---|
| Coup de Croc | 1 | Attaque | Geste | 7 dégâts. | 10 dégâts. |
| Écailles | 1 | Parade | Geste | 5 Armure. Encore 3 si tu as Mué une carte ce tour. | 7 Armure. Encore 4 si tu as Mué une carte ce tour. |
| Crachat | 1 | Attaque | Commune | 6 dégâts. 2 Brûlures. | 8 dégâts. 3 Brûlures. |
| Morsure | 1 | Attaque | Commune | 3 dégâts. 5 Brûlures. | 4 dégâts. 7 Brûlures. |
| Venin | 1 | Parade | Commune | 7 Brûlures. | 10 Brûlures. |
| Fiole | 2 | Parade | Commune | 4 Brûlures sur un ange au hasard, 3 fois. | 6 Brûlures sur un ange au hasard, 3 fois. |
| Étincelle | 0 | Attaque | Commune | 3 dégâts. 2 Brûlures. Mue. | 4 dégâts. 3 Brûlures. Mue. |
| Braise | 1 | Attaque | Commune | 4 dégâts et 2 Brûlures à TOUS les anges. | 6 dégâts et 3 Brûlures à TOUS les anges. |
| Sifflement 🤝 | 1 | Parade | Commune | TOUS les anges perdent 6 Force ce tour. Mue. | TOUS les anges perdent 8 Force ce tour. Mue. |
| Geyser | X | Attaque | Commune | Coûte X. Inflige 8 dégâts X fois. | Coûte X. Inflige 11 dégâts X fois. |
| Chaudron | 1 | Parade | Commune | 6 Armure. Au prochain tour, gagne 1 énergie. | 8 Armure. Au prochain tour, gagne 1 énergie. |
| L'Œuf | 1 | Parade | Commune | Invoque une Couleuvre. Mue. | Elle ne se Mue plus. |
| Au Pied ! | 1 | Attaque | Commune | Ton familier mord la cible 2 fois. Sans familier, invoque une Couleuvre. | Ton familier mord la cible 3 fois. Sans familier, invoque une Couleuvre. |
| La Becquée | 1 | Parade | Commune | Ton familier gagne 6 PV et 2 Morsure. Sans familier, invoque une Couleuvre. | Ton familier gagne 8 PV et 2 Morsure. Sans familier, invoque une Couleuvre. |
| Le Nid | 1 | Parade | Commune | Invoque une Couleuvre. Pioche 1. | Invoque une Couleuvre. Pioche 2. |
| Mue | 1 | Parade | Commune | Mue une carte de ta main. Pioche 2. | Mue une carte de ta main. Pioche 3. |
| Vieille Peau | 1 | Parade | Commune | 10 Armure. Mue une carte de ta main. | 14 Armure. Mue une carte de ta main. |
| Coup de Queue | 2 | Attaque | Commune | 18 dégâts. Mue une carte de ta main au hasard. | 25 dégâts. Mue une carte de ta main au hasard. |
| Anneaux | 1 | Parade | Commune | 8 Armure. Encore 8 si tu as Mué une carte ce tour. | 11 Armure. Encore 11 si tu as Mué une carte ce tour. |
| Saignée | 0 | Parade | Commune | Perds 2 PV. Pioche 2. | Perds 2 PV. Pioche 3. |
| Feu Follet | 1 | Attaque | Commune | Éphémère. 8 dégâts. 3 Brûlures. | Éphémère. 11 dégâts. 4 Brûlures. |
| Salive | 1 | Attaque | Commune | 5 dégâts et 2 Brûlures, puis Gobe la cible. | 7 dégâts et 3 Brûlures, puis Gobe la cible. |
| Crochet | 1 | Attaque | Commune | 6 dégâts, +3 par point de Ventre. | 8 dégâts, +3 par point de Ventre. |
| Fouet de Peau | 1 | Attaque | Commune | 8 dégâts. Encore 8 si tu as Mué une carte ce tour. | 11 dégâts. Encore 11 si tu as Mué une carte ce tour. |
| Langue Fourchue | 1 | Attaque | Commune | 5 dégâts. 2 Brûlures. Rodage. | 7 dégâts. 3 Brûlures. Rodage. |
| Catalyseur | 1 | Parade | Peu commune | Double la Brûlure de la cible. Mue. | Elle ne se Mue plus. |
| Combustion 🕳 | 1 | Attaque | Peu commune | 4 dégâts. La Brûlure de la cible explose : 2 dégâts par Brûlure, puis elle disparaît. | 6 dégâts. La Brûlure de la cible explose : 2 dégâts par Brûlure, puis elle disparaît. |
| Fumée Âcre 🕳 | 1 | Parade | Peu commune | 6 Brûlures à TOUS les anges. Chaque allié pioche 1 carte de moins au prochain tour. | 8 Brûlures à TOUS les anges. Chaque allié pioche 1 carte de moins au prochain tour. |
| L'Hydre | 2 | Parade | Peu commune | Invoque une Hydre, qui mord TOUS les anges. Mue. | Coûte 1 énergie au lieu de 2. |
| Les Restes | 1 | Pouvoir | Peu commune | Chaque carte que tu Mues donne +1 Morsure à ton familier. | Coûte 0 énergie au lieu de 1. |
| Donner de Soi | 0 | Parade | Peu commune | Perds 3 PV. Ton familier gagne 6 PV et mord tout de suite. | Perds 3 PV. Ton familier gagne 8 PV et mord tout de suite. |
| Cendres | 1 | Attaque | Peu commune | 6 dégâts, +4 par carte Muée ce combat. | 8 dégâts, +4 par carte Muée ce combat. |
| Crever l'Abcès | 0 | Parade | Peu commune | Mue les Malédictions de ta main. 3 Armure, +6 et pioche 1 par carte Muée. | Mue les Malédictions de ta main. 4 Armure, +6 et pioche 1 par carte Muée. |
| Mirage | 1 | Parade | Peu commune | Éphémère. 12 Armure. | Éphémère. 17 Armure. |
| Peau Neuve | 1 | Pouvoir | Peu commune | Chaque carte que tu Mues te donne 3 Armure. | Chaque carte que tu Mues te donne 4 Armure. |
| Morsure Profonde | 1 | Attaque | Peu commune | Perds 2 PV. 15 dégâts. | Perds 2 PV. 21 dégâts. |
| Ventouse | 1 | Attaque | Peu commune | 7 dégâts. Récupère autant de PV que de dégâts faits. | 10 dégâts. Récupère autant de PV que de dégâts faits. |
| Transfusion 🤝 | 1 | Parade | Peu commune | Perds 5 PV. Un allié récupère 10 PV. | Perds 5 PV. Un allié récupère 14 PV. |
| Sang Brûlant | 0 | Parade | Peu commune | Perds 2 PV. 5 Brûlures. | Perds 2 PV. 7 Brûlures. |
| Venin de Nichée | 1 | Attaque | Peu commune | Ton familier mord la cible, puis 3 Brûlures. Sans familier, invoque une Couleuvre. | Ton familier mord la cible, puis 4 Brûlures. Sans familier, invoque une Couleuvre. |
| Mue Sanglante | 0 | Parade | Peu commune | Perds 2 PV. Mue une carte de ta main. Pioche 2. | Perds 2 PV. Mue une carte de ta main. Pioche 3. |
| Sang pour Feu | 0 | Parade | Peu commune | Perds 3 PV. Gagne 2 énergie. Mue. | Elle ne se Mue plus. |
| Gueule Béante | 1 | Parade | Peu commune | Gobe TOUS les anges. Pioche 2. Mue. | Gobe TOUS les anges. Pioche 3. Mue. |
| Digestion | 1 | Pouvoir | Peu commune | Chaque fois que tu avales une Bouchée, inflige 5 dégâts à TOUS les anges. | Chaque fois que tu avales une Bouchée, inflige 7 dégâts à TOUS les anges. |
| Grosse Bouchée | 2 | Attaque | Peu commune | 16 dégâts, puis Gobe la cible. | 22 dégâts, puis Gobe la cible. |
| Alambic | 0 | Parade | Rare | Gagne 2 énergie. Mue. | Gagne 3 énergie. Mue. |
| Décoction 🤝 | 1 | Parade | Rare | Ce tour, chaque coup de cet allié pose 2 Brûlures. | Ce tour, chaque coup de cet allié pose 3 Brûlures. |
| Vapeurs | 1 | Pouvoir | Rare | Au début de ton tour, pose 2 Brûlures sur TOUS les anges. | Au début de ton tour, pose 3 Brûlures sur TOUS les anges. |
| Le Basilic | 2 | Parade | Rare | Invoque un Basilic, qui Affaiblit ce qu'il mord. Mue. | Coûte 1 énergie au lieu de 2. |
| Ravaler | 0 | Parade | Rare | Avale ton familier : tu récupères ses PV, et c'est une Bouchée avalée. Mue. | Elle ne se Mue plus. |
| La Nichée | 2 | Pouvoir | Rare | Au début de ton tour, si tu n'as pas de familier, invoque une Couleuvre. | Coûte 1 énergie au lieu de 2. |
| Brasier | 2 | Attaque | Rare | Mue toute ta main : 7 dégâts par carte Muée. Mue. | Coûte 1 énergie au lieu de 2. |
| Fond du Sac | 0 | Attaque | Rare | Jouable seulement si ta pioche est vide. 18 dégâts à TOUS les anges. | Jouable seulement si ta pioche est vide. 25 dégâts à TOUS les anges. |
| Instinct | 2 | Pouvoir | Rare | Chaque carte que tu Mues te fait piocher 1. | Coûte 1 énergie au lieu de 2. |
| Sang Chaud | 1 | Pouvoir | Rare | Chaque fois qu'une de tes cartes te fait perdre des PV, gagne 1 Force. | Coûte 0 énergie au lieu de 1. |
| Dernier Souffle | 1 | Attaque | Rare | 4 dégâts, +1 par 2 PV qui te manquent. | 6 dégâts, +1 par 2 PV qui te manquent. |
| Fièvre | 1 | Pouvoir | Rare | Au début de ton tour, si tu as la moitié de tes PV ou moins, gagne 1 énergie. | Coûte 0 énergie au lieu de 1. |
| Gaver | X | Attaque | Rare | Coûte X. Ton familier gagne 4 PV, puis mord X fois. Sans familier, invoque une Couleuvre, qui mord X fois. | Coûte X. Ton familier gagne 6 PV, puis mord X fois. Sans familier, invoque une Couleuvre, qui mord X fois. |
| Garde-Manger | 1 | Parade | Rare | Perds 3 PV. Ajoute une Bouchée à ta main. Mue. | Elle ne se Mue plus. |
| L'Appétit Vient | 1 | Pouvoir | Rare | Chaque fois que tu avales une Bouchée, pioche 1. | Chaque fois que tu avales une Bouchée, pioche 2. |
| Épidémie | 2 | Parade | Légendaire | La Brûlure de TOUS les anges se déclenche tout de suite. | Coûte 1 énergie au lieu de 2. |
| Déluge de Feu | X | Attaque | Légendaire | Coûte X. Inflige X fois 5 dégâts et 2 Brûlures à TOUS les anges. | Coûte X. Inflige X fois 7 dégâts et 2 Brûlures à TOUS les anges. |
| Le Charmeur | 2 | Pouvoir | Légendaire | Pendant tout le combat, ton familier mord deux fois. | Coûte 1 énergie au lieu de 2. |
| Ouroboros | 2 | Pouvoir | Légendaire | Chaque carte que tu Mues inflige 4 dégâts à TOUS les anges. | Chaque carte que tu Mues inflige 6 dégâts à TOUS les anges. |
| Bûcher des Vanités 🤝 | 9 | Attaque | Légendaire | 40 dégâts à TOUS les anges. Coûte 1 de moins par carte Muée par la table ce combat. | 56 dégâts à TOUS les anges. Coûte 1 de moins par carte Muée par la table ce combat. |
| Le Boa | 3 | Attaque | Légendaire | 12 dégâts, +2 par point de Ventre, à TOUS les anges. Puis Gobe TOUS les anges. | 17 dégâts, +2 par point de Ventre, à TOUS les anges. Puis Gobe TOUS les anges. |
| La Pierre Philosophale | 3 | Pouvoir | Mythique | Les Brûlures ne baissent plus. | Coûte 2 énergie au lieu de 3. |
| I · Le Bateleur | 3 | Pouvoir | Mythique | La première carte que tu joues chaque tour est jouée deux fois. | Coûte 2 énergie au lieu de 3. |
| Neuf Heures | 2 | Attaque | Interdit | La cible perd la moitié de ses PV (un quart pour un boss). Une carte de ton deck, au hasard, est perdue pour la partie. Mue. | Coûte 1 énergie au lieu de 2. |
| Bouchée | 0 | Parade | Jeton | Avale-la : +1 énergie, +1 Ventre, et ton familier gagne 2 Morsure. Mue. | — |

### Le Poisson : Bulles
| Carte | Coût | Type | Rareté | Effet | Améliorée |
|---|---|---|---|---|---|
| Coup de Nageoire | 1 | Attaque | Geste | 5 dégâts. Souffle une bulle de 3 sur la cible. | 7 dégâts. Souffle une bulle de 4 sur la cible. |
| Plongeon | 1 | Parade | Geste | 5 Armure. | 7 Armure. |
| Bulle | 1 | Parade | Commune | Souffle une bulle de 13 sur un ange : elle éclate au début de ton prochain tour. | Souffle une bulle de 18 sur un ange : elle éclate au début de ton prochain tour. |
| Bulle d'Air 🤝 | 1 | Parade | Commune | Un héros gagne 4 Armure tout de suite, et encore 7 au début de ton prochain tour. | Un héros gagne 6 Armure tout de suite, et encore 10 au début de ton prochain tour. |
| Ricochet | 1 | Attaque | Commune | 5 dégâts. Souffle une bulle de 6 sur la cible. | 7 dégâts. Souffle une bulle de 8 sur la cible. |
| Glissade | 1 | Parade | Commune | Glissant 1. Pioche 1. | Glissant 1. Pioche 2. |
| Entre Deux Eaux | 1 | Parade | Commune | 5 Armure, +4 par Glissant. | 7 Armure, +4 par Glissant. |
| Queue de Poisson 🤝 | 1 | Attaque | Commune | 7 dégâts. Si personne d'autre n'a encore joué ce tour, deviens Glissant 1. | 10 dégâts. Si personne d'autre n'a encore joué ce tour, deviens Glissant 1. |
| Frétiller | 1 | Parade | Commune | Glissant 1. Repêche la carte la plus chère de ta défausse. | Glissant 2. Repêche la carte la plus chère de ta défausse. |
| Gerbe d'Eau | 1 | Attaque | Commune | 7 dégâts. Pioche 1, puis défausse 1. | 10 dégâts. Pioche 1, puis défausse 1. |
| Appât | 0 | Parade | Commune | Pioche 2. Défausse 1. | Pioche 3. Défausse 1. |
| Hameçon | 1 | Attaque | Commune | 6 dégâts. Repêche l'Attaque la plus chère de ta défausse. | 8 dégâts. Repêche l'Attaque la plus chère de ta défausse. |
| Filet | 1 | Parade | Commune | 5 Armure. Repêche la carte la plus chère de ta défausse. | 7 Armure. Repêche la carte la plus chère de ta défausse. |
| Tout Éclate | 0 | Parade | Peu commune | Toutes tes bulles éclatent tout de suite. Pioche 1. | Toutes tes bulles éclatent tout de suite. Pioche 2. |
| Écume | 1 | Attaque | Peu commune | 4 dégâts à TOUS les ennemis, +3 par bulle en l'air. | 6 dégâts à TOUS les ennemis, +3 par bulle en l'air. |
| Chapelet de Bulles | 2 | Parade | Peu commune | Souffle 3 bulles de 7, chacune sur un ange au hasard. | Souffle 3 bulles de 10, chacune sur un ange au hasard. |
| Savonnette 🤝 | 1 | Parade | Peu commune | Un allié devient Glissant 1. | Un allié devient Glissant 2. |
| L'Anguille | 2 | Attaque | Peu commune | 12 dégâts. Glissant 1. | 17 dégâts. Glissant 1. |
| Remous | 1 | Parade | Peu commune | Repêche la carte la plus chère de ta défausse. Souffle une bulle de 7 sur un ange au hasard. | Repêche la carte la plus chère de ta défausse. Souffle une bulle de 10 sur un ange au hasard. |
| Bulle de Savon | 0 | Parade | Peu commune | Souffle une bulle de 8 sur un ange. Mue. | Souffle une bulle de 11 sur un ange. Mue. |
| Peau Visqueuse | 1 | Pouvoir | Peu commune | Chaque coup que tu esquives souffle une bulle de 8 sur l'ange qui a frappé. | Chaque coup que tu esquives souffle une bulle de 12 sur l'ange qui a frappé. |
| Le Fond de l'Eau | 1 | Attaque | Peu commune | 5 dégâts, +1 par carte dans ta défausse. | 7 dégâts, +1 par carte dans ta défausse. |
| Poisson Volant | 1 | Attaque | Peu commune | Ruse. 8 dégâts à TOUS les ennemis. | Ruse. 11 dégâts à TOUS les ennemis. |
| Eau Trouble 🕳 | 1 | Parade | Peu commune | 13 Armure. Chaque allié pioche 1 carte de moins au prochain tour. | 18 Armure. Chaque allié pioche 1 carte de moins au prochain tour. |
| Lâcher les Eaux 🕳 | 0 | Parade | Peu commune | Gagne 2 énergie. Chaque allié perd 4 Armure. | Gagne 3 énergie. Chaque allié perd 4 Armure. |
| Gros Poumons | 1 | Pouvoir | Rare | Chacune de tes bulles vaut 3 de plus pendant tout le combat. | Chacune de tes bulles vaut 4 de plus pendant tout le combat. |
| Bulle Géante | 2 | Parade | Rare | Souffle une bulle de 15 : elle éclatera sur TOUS les anges. | Souffle une bulle de 21 : elle éclatera sur TOUS les anges. |
| Le Grand Bain 🤝 | 2 | Parade | Rare | Un allié gagne 9 Armure et devient Glissant 1. | Un allié gagne 13 Armure et devient Glissant 1. |
| Banc de Poissons 🤝 | 2 | Parade | Rare | TOUS les héros deviennent Glissant 1. Mue. | Coûte 1 énergie au lieu de 2. |
| Belle Prise | 1 | Parade | Rare | Repêche les 2 cartes les plus chères de ta défausse : elles coûtent 0 ce tour. Mue. | Repêche les 3 cartes les plus chères de ta défausse : elles coûtent 0 ce tour. Mue. |
| Marée Basse | 1 | Pouvoir | Rare | Chaque carte que tu repêches inflige 5 dégâts à un ange au hasard. | Chaque carte que tu repêches inflige 7 dégâts à un ange au hasard. |
| Marée Montante | 2 | Pouvoir | Légendaire | Au début de ton tour, souffle une bulle de 8 sur un ange au hasard. | Au début de ton tour, souffle une bulle de 12 sur un ange au hasard. |
| Insaisissable | 2 | Pouvoir | Légendaire | Au début de ton tour, si tu n'es pas Glissant, deviens Glissant 1. | Coûte 1 énergie au lieu de 2. |
| Le Grand Bleu | 3 | Attaque | Légendaire | 22 dégâts à TOUS les ennemis. | 31 dégâts à TOUS les ennemis. |
| XVII · L'Étoile | 3 | Pouvoir | Mythique | Pendant tout le combat, tes bulles éclatent deux fois. | Coûte 2 énergie au lieu de 3. |
| La Pêche Miraculeuse | 2 | Parade | Mythique | Reprends en main toute ta défausse : ces cartes coûtent 0 ce tour. Mue. | Coûte 1 énergie au lieu de 2. |
| Le Bocal | 1 | Parade | Interdit | TOUS les héros deviennent Glissant 2. Tu pioches 3 cartes de moins au prochain tour. Mue. | TOUS les héros deviennent Glissant 3. Tu pioches 3 cartes de moins au prochain tour. Mue. |

### Le Chien : Croc
| Carte | Coût | Type | Rareté | Effet | Améliorée |
|---|---|---|---|---|---|
| Coup de Patte | 1 | Attaque | Geste | 4 dégâts. Mords la cible. | 6 dégâts. Mords la cible. |
| En Boule | 1 | Parade | Geste | 7 Armure. | 10 Armure. |
| Montrer les Crocs | 1 | Attaque | Commune | +1 Croc pour ce combat. Mords la cible. | +2 Croc pour ce combat. Mords la cible. |
| Rapporte ! 🤝 | 1 | Parade | Commune | Un allié pioche 2 cartes. Mords un ange au hasard. | Un allié pioche 3 cartes. Mords un ange au hasard. |
| À la Lune 🤝 | 1 | Parade | Commune | Chaque AUTRE héros gagne 2 Force pour ce tour. | Chaque AUTRE héros gagne 3 Force pour ce tour. |
| À l'Affût | 1 | Parade | Commune | La cible devient ta Proie. +1 Croc pour ce combat. | La cible devient ta Proie. +2 Croc pour ce combat. |
| À l'Œil | 1 | Parade | Commune | 6 Armure. La cible devient ta Proie. | 8 Armure. La cible devient ta Proie. |
| Mordiller | 0 | Attaque | Commune | Mords la cible 1 fois. | Mords la cible 2 fois. |
| Flairer | 0 | Parade | Commune | La cible devient ta Proie. Pioche 1. | La cible devient ta Proie. Pioche 2. |
| À la Gorge | 1 | Attaque | Commune | 6 dégâts. Le double sur ta Proie. | 8 dégâts. Le double sur ta Proie. |
| Sur la Piste | 1 | Attaque | Commune | 7 dégâts. La cible devient ta Proie. | 10 dégâts. La cible devient ta Proie. |
| Monter la Garde 🤝 | 1 | Parade | Commune | 7 Armure. Ce tour, tu encaisses les coups des anges à la place de l'allié choisi. | 10 Armure. Ce tour, tu encaisses les coups des anges à la place de l'allié choisi. |
| Collier à Pointes | 1 | Parade | Commune | 7 Armure. Ce tour, celui qui te frappe subit 4. | 10 Armure. Ce tour, celui qui te frappe subit 4. |
| La Niche | 1 | Parade | Commune | 7 Armure. Au prochain tour, pioche 1 carte de plus. | 10 Armure. Au prochain tour, pioche 1 carte de plus. |
| La Curée 🤝 | 1 | Attaque | Peu commune | Mords la cible 1 fois, +1 par allié qui l'a déjà frappée ce tour. | Mords la cible 2 fois, +1 par allié qui l'a déjà frappée ce tour. |
| Les Dents Longues | 1 | Pouvoir | Peu commune | Au début de ton tour, gagne 1 Croc. | Coûte 0 énergie au lieu de 1. |
| Pas Bouger ! 🤝 | 1 | Parade | Peu commune | Un allié gagne 8 Armure. Mords un ange au hasard. | Un allié gagne 11 Armure. Mords un ange au hasard. |
| Déchiqueter | 2 | Attaque | Peu commune | 8 dégâts. Mords la cible 2 fois. | 11 dégâts. Mords la cible 2 fois. |
| Ne Lâche Rien | 1 | Attaque | Peu commune | Mords ta Proie 2 fois. Sans Proie, mords un ange au hasard. | Mords ta Proie 3 fois. Sans Proie, mords un ange au hasard. |
| Aboiement | 1 | Parade | Peu commune | La cible devient ta Proie. Elle perd 5 Force ce tour. | La cible devient ta Proie. Elle perd 7 Force ce tour. |
| Grogner 🤝 | 1 | Parade | Peu commune | TOUS les anges perdent 3 Force ce tour. | TOUS les anges perdent 4 Force ce tour. |
| Chien Méchant 🤝 | 1 | Pouvoir | Peu commune | Quand un ange blesse un allié, tu le mords (une fois par ange et par tour). | Coûte 0 énergie au lieu de 1. |
| La Rage 🕳 | 1 | Attaque | Peu commune | 12 dégâts à TOUS les ennemis. Les anges gagnent 1 Force. | 17 dégâts à TOUS les ennemis. Les anges gagnent 1 Force. |
| Os à Ronger 🕳 | 0 | Parade | Peu commune | Pioche 3. Efface toutes les Marques de tous les ennemis. | Pioche 4. Efface toutes les Marques de tous les ennemis. |
| Chef de Meute 🤝 | 1 | Pouvoir | Rare | Tu mords la cible de TOUTES les Attaques de tes alliés, et plus seulement de la première. | Coûte 0 énergie au lieu de 1. |
| Ronger son Frein | 1 | Parade | Rare | 6 Armure. +1 Croc pour ce combat. | 8 Armure. +2 Croc pour ce combat. |
| Sus ! | 2 | Attaque | Rare | Mords la cible 4 fois. | Mords la cible 6 fois. |
| Chien d'Arrêt 🤝 | 1 | Pouvoir | Rare | Pendant tout le combat, tes alliés aussi font +3 dégâts à ta Proie. | Pendant tout le combat, tes alliés aussi font +4 dégâts à ta Proie. |
| L'Hallali 🤝 | 2 | Attaque | Rare | 12 dégâts. Mords la cible une fois par Marque différente qu'elle porte. | 17 dégâts. Mords la cible une fois par Marque différente qu'elle porte. |
| Vieilles Cicatrices | 1 | Pouvoir | Rare | Chaque fois qu'un ange te blesse, gagne 1 Croc. | Coûte 0 énergie au lieu de 1. |
| Fidèle 🤝 | 2 | Parade | Rare | 16 Armure. Ce tour, tu encaisses TOUS les coups des anges à la place de tes alliés. | 22 Armure. Ce tour, tu encaisses TOUS les coups des anges à la place de tes alliés. |
| Cerbère | 3 | Pouvoir | Légendaire | Tes morsures touchent TOUS les anges pendant tout le combat. | Coûte 2 énergie au lieu de 3. |
| Le Goût du Sang | 2 | Pouvoir | Légendaire | Tu fais 4 dégâts de plus à ta Proie. Quand elle tombe, l'ange le plus blessé la remplace. | Tu fais 6 dégâts de plus à ta Proie. Quand elle tombe, l'ange le plus blessé la remplace. |
| Le Meilleur Ami 🤝 | 2 | Pouvoir | Légendaire | Chaque fois que tu mords, le héros le plus blessé gagne 2 Armure. | Chaque fois que tu mords, le héros le plus blessé gagne 3 Armure. |
| Redevenir Loup | 3 | Pouvoir | Mythique | Au début de ton tour, gagne 3 Croc. | Coûte 2 énergie au lieu de 3. |
| XI · La Force | 3 | Pouvoir | Mythique | Chaque fois que tu mords, tu mords deux fois. | Coûte 2 énergie au lieu de 3. |
| La Laisse | 1 | Attaque | Interdit | Mords la cible une fois par carte jouée par la table ce tour. Au prochain tour, tu as 3 énergie de moins. Mue. | Elle ne se Mue plus. |

### Les cartes OVNI
| Carte | Coût | Type | Rareté | Effet | Améliorée |
|---|---|---|---|---|---|
| Rayon Laser | 1 | Attaque | Rare | TOUS les anges perdent 10 PV. L'Armure n'arrête pas le rayon. | TOUS les anges perdent 14 PV. L'Armure n'arrête pas le rayon. |
| Rayon Tracteur | 2 | Parade | Rare | Un ange perd son prochain coup. Un gardien, trop lourd, est Affaibli 2 tours à la place. Mue. | Coûte 1 énergie au lieu de 2. |
| La Sonde | 1 | Parade | Rare | Montre à toute la table la main d'un autre joueur. Pioche 2 cartes. Mue. | Montre à toute la table la main d'un autre joueur. Pioche 3 cartes. Mue. |
| Le Signal | 1 | Parade | Rare | Pose sur un ange 3 de chacune des quatre Marques : Entaille, Brûlure, Aveu et Gage. Mue. | Pose sur un ange 4 de chacune des quatre Marques : Entaille, Brûlure, Aveu et Gage. Mue. |
| Le Membre Neuf | 0 | Parade | Rare | 5 Armure. Gagne 2 énergie. Un Membre fantôme arrive dans ta main. | 7 Armure. Gagne 2 énergie. Un Membre fantôme arrive dans ta main. |

### Les Atouts
| Carte | Coût | Type | Rareté | Effet | Améliorée |
|---|---|---|---|---|---|
| La Braise 🤝 | 0 | Attaque | Atout | 7 dégâts à TOUS les anges, puis elle passe à l'allié choisi. Chacun peut la jouer une fois par tour. En fin de tour, celui qui la tient perd 7 PV. | 10 dégâts à TOUS les anges, puis elle passe à l'allié choisi. Chacun peut la jouer une fois par tour. En fin de tour, celui qui la tient perd 7 PV. |
| L'Œil de la Taupe | 0 | Parade | Atout | Jusqu'à la fin du combat, toute la table voit la main du héros choisi. Pioche 1. Mue. | Jusqu'à la fin du combat, toute la table voit la main du héros choisi. Pioche 2. Mue. |
| Le Signal 🤝 | 2 | Attaque | Atout | Pose sur un ange 4 de chacune des quatre Marques : Entaille, Brûlure, Aveu et Gage. Mue. | Coûte 1 énergie au lieu de 2. |
| La Transfusion 🤝 | 0 | Parade | Atout | Perds 8 PV. L'allié choisi en récupère 16. | Perds 8 PV. L'allié choisi en récupère 22. |
| Le Bouc émissaire 🤝 | 1 | Parade | Atout | L'allié choisi gagne 14 Armure. Ce tour, il encaisse tous les coups des anges à la place de toute la table. | L'allié choisi gagne 20 Armure. Ce tour, il encaisse tous les coups des anges à la place de toute la table. |
| Le Pot commun 🤝 | 2 | Parade | Atout | Tous les héros montent à l'Armure de celui qui en a le plus. | Coûte 1 énergie au lieu de 2. |
| Les Vases communicants 🤝 | 1 | Parade | Atout | Échange tes PV avec ceux de l'allié choisi. Mue. | Elle ne se Mue plus. |
| Le Banquet 🤝 | 2 | Parade | Atout | Chaque héros pioche 2 cartes et gagne 1 énergie. Mue. | Coûte 1 énergie au lieu de 2. |
| Coup de théâtre 🤝 | 1 | Parade | Atout | Chaque héros défausse toute sa main et pioche autant de cartes. Mue. | Elle ne se Mue plus. |
| Temps mort 🤝 | 3 | Parade | Atout | Ce tour, aucun ange n'agit. Un gardien, lui, est seulement Affaibli. Mue. | Coûte 2 énergie au lieu de 3. |
| Le Tribut | 0 | Parade | Atout | Chaque AUTRE héros perd 4 PV. Gagne 2 énergie et pioche 2 cartes. | Chaque AUTRE héros perd 4 PV. Gagne 2 énergie et pioche 3 cartes. |
| La Courte Paille | 1 | Attaque | Atout | 30 dégâts. Un héros tiré au sort, toi compris, perd 8 PV. | 42 dégâts. Un héros tiré au sort, toi compris, perd 8 PV. |
| L'Unisson 🤝 | 1 | Attaque | Atout | 4 dégâts, +3 par carte que toute la table a jouée ce tour. | 6 dégâts, +3 par carte que toute la table a jouée ce tour. |
| À toi de jouer 🤝 | 0 | Parade | Atout | Donne toute ton énergie à l'allié choisi. Il pioche 1. | Donne toute ton énergie à l'allié choisi. Il pioche 2. |

### Les souvenirs interdits

Un par héros, le dernier, le pire : la seule carte gagnée qui soit une faute (textes et idées du lore, `LORE_CARTES.md`). Elle tombe une seule fois par partie, tard, et n'est jamais proposée dans les récompenses ordinaires. Son texte ne s'affiche qu'à celui qui la reçoit. Elle est très forte, et son prix ressemble à ce qu'elle raconte. Depuis le 11 décembre, chacune a aussi une vraie amélioration (avant, trois sur quatre n'en avaient aucune).

| Héros | Carte | Coût | Effet | Améliorée |
|---|---|---|---|---|
| Crapaud | La Porte | 2 | 30 Armure. Jusqu'à ton prochain tour, tu encaisses tous les coups des anges à la place de tes alliés, et ils ne peuvent rien jouer sur toi. Mue. | 42 Armure. |
| Rat | La Moufle | 0 | Tiens la main d'un allié : ce tour, il ne peut pas tomber, et le coup qui l'aurait fait tomber est pour toi. Mue. | Elle ne se Mue plus. |
| Hibou | La Cloche | 1 | TOUS les joueurs piochent 3 cartes. Jusqu'à ton prochain tour, chaque attaque ennemie frappe tous les héros. Mue. | TOUS les joueurs piochent 4 cartes. |
| Serpent | Neuf Heures | 2 | La cible perd la moitié de ses PV restants (un quart pour un boss). Une carte de ton deck, tirée au hasard, est coupée : elle ne revient pas de la partie. Mue. | Coûte 1 énergie au lieu de 2. |
| Poisson | Le Bocal | 1 | TOUS les héros deviennent Glissant 2. Toi, tu tournes en rond : tu pioches 3 cartes de moins au prochain tour. Mue. | Glissant 3. |
| Chien | La Laisse | 1 | Mords la cible une fois par carte jouée par toute la table ce tour. Au prochain tour, on te retient : tu as 3 énergie de moins. Mue. | Elle ne se Mue plus. |

Côté code : `HeroClass.Forbidden` donne l'identifiant, `ArcanaRun.GiveForbidden(joueur)` la met dans le deck (une seule fois par joueur). Le déroulé décide du moment ; la simulation les donne après Gabriel (partie courte) ou après le boss du chapitre IV.

Jetons et malédictions : Babiole (ci-dessus), Stigmate (injouable, 2 PV perdus s'il est en main à la fin du tour), Membre fantôme (injouable, occupe la main un tour puis disparaît, glissé par certains anges), Opprobre (injouable, reste en main, reçue au tribunal).

## 15. Le bestiaire et les six chapitres

Le bestiaire complet est dans `Docs/BESTIAIRE.md` (fil des monstres) : chaque ange a **une règle écrite sous son nom**, qui change la façon de le combattre, et il y a 31 combats différents sur six chapitres. Toutes leurs attaques frappent toute la table. Quelques règles, pour donner le ton :

| Ange | Sa règle |
|---|---|
| Chérubin Affamé | Faim : chaque fois qu'il blesse quelqu'un, il gagne 2 Force. Ce qui est paré ne le nourrit pas. |
| Choriste | Note tenue : s'il n'a pas été frappé du tour, il soigne l'ange le plus blessé. Un seul coup lui coupe le souffle. |
| L'Ophanim | La roue tourne : la table entière ne peut jouer que 3 cartes par héros debout à chaque tour, tous joueurs confondus. Il faut décider qui joue quoi. |
| Gabriel aux Mille Yeux | Tant qu'un œil est ouvert, aucun coup ne lui fait plus de 10. Chaque coup ferme un œil ; ils se rouvrent à chaque tour. Les petites cartes d'abord, les grosses ensuite. |
| Voix sans Bouche | Écho : elle renvoie à son auteur la moitié du plus gros coup reçu dans le tour. Ses intentions sont cachées. |
| **La Main de Dieu** (sous-boss) | Cinq Doigts : un doigt par tour, et chaque doigt a son coup (le Pouce écrase, l'Index enferme, le Majeur balaie, l'Annulaire protège, l'Auriculaire donne des pichenettes). Chaque cinquième de ses PV perdu lui replie un doigt. Au dernier, elle ferme le poing. |

### Le sous-boss : la Main de Dieu

Demande de Loïc : la main qu'on voit sur l'écran où l'on choisit son chemin devient un sous-boss. C'est elle qui poussait les pions ; un jour, elle s'abat sur le chemin.

- **Sa règle, Cinq Doigts** (demande de Loïc du 8 décembre : « chaque doigt est une attaque différente »). Elle joue un doigt par tour, toujours dans le même ordre, et la table voit lequel arrive :

| Doigt | Son coup | Ce que la table peut faire |
|---|---|---|
| **Le Pouce** | Il écrase un seul héros, celui qui a le plus de PV. Un coup très lourd. | Le couvrir : Armure donnée, Garde, soin. |
| **L'Index** | Il désigne un héros et l'**enferme**. Enfermé, le héros ne joue plus aucune carte et ne reçoit plus aucun coup. | Blesser la Main : dès qu'elle a perdu 10 % de ses PV, elle lâche prise, et le héros peut jouer tout de suite. Sinon elle le garde deux tours. |
| **Le Majeur** | Il balaie toute la table d'un coup moyen. | Chacun se protège. |
| **L'Annulaire** | Il serre son anneau : 40 Armure, et +1 Force pour le reste du combat. | Un tour sans coup : c'est le moment de frapper ou de se soigner. |
| **L'Auriculaire** | Trois pichenettes sur le héros qui a le moins de PV. | Couvrir le plus fragile. |

- **Les doigts se replient.** Chaque cinquième de ses PV perdu replie un doigt, en partant du petit : l'Auriculaire, puis l'Annulaire, le Majeur, l'Index. Un doigt replié ne joue plus. Et si c'est lui qui allait jouer ce tour-ci, **son coup est annulé** : la Main secoue ses doigts et ne fait rien. Replier l'Index libère aussi le héros enfermé. Au dernier cinquième, elle ferme le poing et frappe toute la table à chaque tour.
- **Ce que ça donne à jouer.** À chaque tour une question différente : qui couvrir, faut-il tout miser sur les dégâts pour libérer l'ami enfermé, peut-on replier le doigt avant qu'il tombe ?
- **Ce que l'enquête y gagne.** Qui a blessé la Main pendant qu'un allié était enfermé se sait (`HeroView.JailBreak`), comme ce que chacun a donné au héros visé par le Pouce ou l'Auriculaire (`HeroView.ShownCover`). Un possédé qui traîne des pieds se voit.
- Le Pouce et l'Auriculaire ne visent qu'un héros : c'est une exception voulue à la règle « un ange frappe toute la table ». L'Index n'enferme jamais le dernier héros libre (il le pique à la place).
- **Sa place.** Partie courte : rencontre `main_de_dieu`, à la place de l'Ophanim, juste avant le dernier Carole Hotel. Partie complète : rencontre `ch4_main`, premier combat du quatrième ciel, tout de suite après le tribunal du milieu. Elle est seule en scène.
- **Ce qu'elle laisse.** Un coffre : une relique par joueur.
- Ange `main_dieu`, 760 PV de base ; Pouce 90, Majeur 44, Auriculaire 16 trois fois, poing 70 (avant les réglages du chapitre : en partie courte cela donne 960 PV, 43, 21, 8 trois fois et 33). Prise de l'Index : `Balance.CagePercent` 10, `CageTurns` 2. Mesuré avec les robots : la table la bat 9 fois sur 10 en partie courte, il lui reste 41 % de ses PV ; un ou deux héros enfermés par combat, presque toujours libérés par la table ; un coup annulé par combat environ.

Difficulté par chapitre (partie complète), en pourcentage des PV et des dégâts de base : `Balance.ChapterHp` {92, 124, 158, 194, 228, 262} et `ChapterDamage` {34, 38, 43, 48, 53, 58} pour les chapitres I à VI. Les dégâts de base sont bas parce que chaque attaque touche les quatre héros. Par-dessus, `FoeHpPercent` 117 et `FoeDamagePercent` 115 durcissent tous les anges.

## 16. Équilibrage

**Réglage du 13 décembre au soir : paquets aux trois premiers combats, puis une carte ; La Cuirasse.** Parties entières de robots (`cartejeu 600`, héros de départ). D'abord les paquets, sans la Cuirasse, anges à 89 % (`PAQUETS_DEBUT=k`), graines 0 et 5000 :

| Paquets | La table gagne | Combat final atteint | Decks à la fin | Grand Oubli (achats pour 100 parties) |
|---|---|---|---|---|
| Toute la partie (avant) | 49 et 49 % | 77 et 75 % | 39 et 37,5 cartes | 162 et 179 |
| Au premier combat seulement | 52 et 44 % | 77 et 73 % | 22 cartes | 19 et 18 |
| Aux deux premiers | 51 et 49 % | 78 et 76 % | 23 cartes | 24 et 26 |
| **Retenu : aux trois premiers** | **52 et 48 %** | 77 et 76 % | 24 cartes | 34 et 26 |
| Aux cinq premiers | 44 et 45 % | 74 et 73 % | 26 cartes | 97 et 93 |

Ensuite la Cuirasse, avec les paquets aux trois premiers combats (`CUIRASSE=0` pour la retirer, `CUIRASSE_PCT` pour la part de la Forge, `HP` pour les PV des anges), graines 0, 5000 et 10000 :

| Réglage | La table gagne | Combat final gagné |
|---|---|---|
| Sans la Cuirasse, anges à 89 % | 52, 48 et 49 % | 67, 63 et 65 % |
| Cuirasse = moitié de la Forge, 89 % | 53 et 55 % | 68 et 69 % |
| Cuirasse = trois quarts de la Forge, 89 % | 53 et 56 % | 67 et 70 % |
| Cuirasse = la Forge, 89 % | 54, 57 et 57 % | 69, 71 et 72 % |
| La même, Melchisédech +8 % de PV quand il tient le Rat, le Hibou ou le Serpent | 52 et 56 % | 66 et 70 % |
| La même, +12 % | 52 et 55 % | 66 et 68 % |
| Cuirasse = la Forge, anges à 91 % | 55 et 55 % | 67 et 71 % |
| **Retenu : Cuirasse = la Forge, anges à 93 %** | **49, 52 et 50 %** | 65, 68 et 65 % |
| Sans la Cuirasse, anges à 93 % | 46 % (graine 0) | 60 % |

Ce que ces parties disent : la Cuirasse arrive dans 18 à 20 % des combats du Crapaud (les longs : élites, Portes, gardiens, combat final) et lui donne 85 à 95 Armure jusqu'à la fin du combat. Sa force tient moins au nombre qu'au fait d'avoir une grosse Armure à chaque tour : la moitié de la Forge donne déjà 4 points à la table. Un Melchisédech plus solide ne suffit pas, parce qu'elle aide aussi en chemin. Les anges à 93 % ramènent la table à une partie sur deux et le combat final à deux victoires sur trois. Revers : une tablée sans Crapaud (Poisson et Chien) perd environ 6 points ; elle était déjà faible, à revoir à part.

**Réglage du 12 décembre vers minuit : le Grand Oubli.** Mêmes parties de robots (`cartejeu 600`, graines 0 et 5000, héros de départ, réglages du 12 décembre ci-dessous). Les robots l'achètent dès que leur deck a 30 cartes et qu'ils peuvent payer, et gardent les 20 cartes que l'écran coche d'avance.

| Prix du Grand Oubli | La table gagne | Achats pour 100 parties | Cartes oubliées à chaque fois | Decks à la fin |
|---|---|---|---|---|
| Jamais acheté | 45 et 48 % | 0 | | 52 cartes |
| 60 pièces | 51 et 52 % | 194 et 205 | 23 | 37 à 38 |
| 100 pièces | 52 et 51 % | 186 et 193 | 23 | 37 à 38 |
| **Retenu : 150 pièces** | **49 et 49 %** | 163 et 179 | 24 à 25 | 37 à 39 |

Ce que ces parties disent : un deck ramené à 20 bonnes cartes aide vraiment la table (5 points environ quand le service ne coûte presque rien). À 150 pièces, le prix d'une carte mythique, il coûte à peu près les deux tiers de ce qu'un joueur a en poche en arrivant à l'hôtel (220 pièces en moyenne) : il faut renoncer à des cartes, à une fiole ou à une nuit, et le gain tombe à 2 ou 3 points, ce qui garde le combat final dur. Un joueur passe 0,8 fois par partie au Carole Hotel, et y arrive avec 37 cartes en moyenne. Pour relancer : `GRAND_OUBLI=prix[,gardées]`, `GRAND_OUBLI_DES=n` (seuil des robots, 0 : jamais) ; la ligne « Carole Hotel » du rapport donne les passages, les achats et la taille des decks.

**Réglage du 12 décembre : Melchisédech plus dur, cartes d'hôte, Révélation avec son propre deck.** Parties entières de robots sur la grande carte (`cartejeu 600`), dernier étage de 6 sur 6, trois jeux de graines (`SEEDOFF` 0, 5000, 10000) avec les quatre héros de départ, et trois tablées avec le Poisson et le Chien.

| Réglage | La table gagne | Combat final atteint | La table le gagne | Révélation | La table y survit |
|---|---|---|---|---|---|
| Avant (11 décembre, dernier étage de 6 sur 6) | 61, 56 et 62 % | 72 à 79 % | 77 à 79 % | 35 à 39 % des parties | 75 à 77 % |
| Cartes d'hôte seules, sans Révélation (jeu A) | 48 % | | 58 % | | |
| **Retenu : héros de départ** | **45, 48 et 49 %** | 75 à 77 % | **58, 65 et 64 %** | 35 à 39 % | **73, 74 et 79 %** |
| Retenu, sans Révélation (jeu A) | 46 % | 82 % | 56 % | | |
| Retenu, robot qui se révèle sous 60 % des PV de la table (jeu A) | 37 % | 66 % | 55 % | 84 % | 75 % |
| Retenu : Poisson, Chien, Rat, Hibou | 30 % | 72 % | 41 % | 43 % | 72 % |
| Retenu : Poisson, Chien, Crapaud, Serpent | 27 % | 68 % | 40 % | 42 % | 72 % |
| Retenu : Hibou, Serpent, Poisson, Chien | 39 % | 76 % | 51 % | 43 % | 74 % |

Ce que ces parties disent :

- **C'est l'écart contre l'Armure qu'il fallait combler, pas les PV.** Avant, Melchisédech (environ 1 560 PV) tombait en 10 manches et ne prenait à la table qu'un quart de ses PV : ses coups ne passaient plus l'Armure de fin de partie. Les cartes d'hôte (vol d'Armure, Brûlures, Gage, bulle, Proie) frappent là où l'Armure ne protège pas ; ses coups passent de 38 à 48 %. Le combat ne s'allonge pas : 9,5 à 10 manches quand la table gagne, comme avant.
- **Les PV selon l'hôte sont refaits sur 8 tablées** (`FinalHostHpPercent` : Crapaud 97, Rat 95, Hibou 92, Serpent 82, Poisson 130, Chien 95 ; avant 100, 74, 100, 105, 100, 95). Le Serpent brûle toute la table, il a donc moins de PV ; la table qui joue sans le Poisson est plus forte, Melchisédech en a donc plus. L'écart entre hôtes est d'une dizaine de points (52 à 73 % selon l'hôte et la graine), contre trente avant ce réglage.
- **La Révélation reste aussi dangereuse qu'avant** (la table survit 3 fois sur 4), mais elle se joue deck contre decks : sa réserve de PV suit ce qu'il reste à la table (deux fois et demie, corrigée selon le héros), donc le moment où il se révèle compte peu. Le duel dure 2 à 3 manches devant une table à 19 % de ses PV, 4 manches devant une table à 45 %. Le Rat seul reste le révélé le plus dangereux (la table survit 56 à 68 %), le Serpent et le Crapaud les moins (76 à 91 %).
- **Les tablées avec le Poisson et le Chien gagnent moins**, déjà en chemin (27 à 31 % de tables mortes avant le combat final, contre 22 à 25 %) : c'est la force de ces deux héros chez les robots, pas celle de Melchisédech. À revoir à part.
- Avec un premier essai, la réserve fixe d'avant (40 à 60 % des PV de Melchisédech, avec son propre deck) écrasait une table blessée : la table ne survivait que 17 à 19 fois sur 100. Avec deux fois les PV de la table, 80 % ; trois fois, 61 à 66 %.

Pour relancer : `cartejeu 600`, avec `AFINAL=pv,pvParPas,dégâts,dégâtsParPas` (Melchisédech), `HOST=rat:95,serpent:82` (PV selon l'hôte), `REVELE_PV=250,250,250` (réserve du révélé en % des PV de la table, par étage), `REVELE_HOTE=rat:80,hibou:200` (correction selon le héros), `REVELE_SEUIL`, `REVELE=0`, `DUEL=coups,armure` (en %), `HEROS=poisson,chien,rat,hibou`, `SEEDOFF`. Le rapport donne trois lignes sur le combat final (PV de la table à l'entrée, manches, qui gagne selon l'hôte) et trois sur la Révélation (réserve, manches, qui survit selon le révélé).

**Melchisédech renforcé (23 décembre).** Loïc : « Melchisédech est trop faible, il faut vraiment le buff ». Deux causes trouvées : ses PV suivaient ceux des anges (`FoeHpPercent`, passé de 87 à 71 % le 22 décembre), et une table qui arrive vite au Trône le trouvait bien plus petit (88 % de PV et 73 % de coups au 15e pas, 128 et 98 % au 30e). Ce qui change :

- **4 énergies par tour et 6 cartes en main** (`BossEnergy`, `BossHand`), 5 énergies à la moitié de ses PV.
- **Ses PV ont leur propre réglage**, `FinalHpPercent` = 80 (71 avant) : adoucir ou durcir les anges ne le touche plus.
- **Un plancher** : il compte au moins 8 crans d'Éveil, comme au 24e pas (`AwakeFinalMin`), soit 112 % de PV et 88 % de coups au moins.

Combats finaux de robots (`ANGES_COUPS=45 cartejeu 100`, graines 0, 5000, 10000, 15000 : anges adoucis pour que les tables arrivent au bout) :

| Réglage | La table bat Melchisédech (héros de départ) | Avec Poisson et Chien |
|---|---|---|
| Avant | 44 % | 30 % |
| 4 énergies et 6 cartes seules | 16 % | |
| Avec le plancher, PV à 71 % | 12 % (plancher à 10) | 7 % |
| **Retenu : plancher à 8, PV à 80 %** | **9 %** | **5 %** |
| PV à 87 %, plancher à 10 | 6 % | 2 % |

Le combat ne s'allonge pas (8 à 9 manches). Les robots se coordonnent mal : une vraie table fait nettement mieux, ces chiffres comparent les réglages entre eux et ne prédisent pas ses chances. Si c'est trop, baisser `FinalHpPercent` d'abord ; l'énergie est ce qui pèse le plus.

**Réglage du 11 décembre (23 h 30) : anges à 89 % de PV et 95 % de dégâts** (`Balance.FoeHpPercent`, `FoeDamagePercent`), deck sans limite, sans Maîtrise, avec le trophée de la Révélation. Parties entières de robots sur la grande carte (`cartejeu 600`), trois jeux de graines (`SEEDOFF` 0, 5000, 10000) :

| Réglage | La table gagne | Révélation | La table y survit |
|---|---|---|---|
| Avant le trophée (anges à 82 %, le robot du possédé se révèle sous 45 % des PV de la table) | 53 et 53 % | 65 % des parties | 94 % |
| Avec le trophée, rien d'autre de changé | 66 et 67 % | 65 % | 94 % |
| Avec le trophée, robot qui se révèle sous 25 % (300 parties) | 63 % | 36 % | 77 % |
| Le même, sans le trophée (300 parties, pour mesurer ce qu'il vaut) | 57 % | 36 % | 77 % |
| **Avec le trophée, sous 25 %, anges à 89 % (retenu)** | **53, 53 et 57 %** | 37 à 38 % | 75 à 78 % |
| Anges à 88 % | 54, 60 et 57 % | | |
| Anges à 90 % | 50, 52 et 53 % | | |

Ce que ces parties disent :

- **Le trophée vaut à lui seul 13 points** quand le robot du possédé se révèle comme avant : il se jetait sur une table encore à 35 % de ses PV, perdait 94 fois sur 100 et lui offrait trois reliques. Il attend maintenant qu'elle soit à moins de 25 % (`ArcanaGame.BotsRevealHpPercent`) : il se révèle dans 38 % des parties, gagne une fois sur quatre, et le trophée reste rare (0,9 par partie en moyenne, soit une table sur trois environ).
- **Durcir le révélé ne règle rien** : avec 10 à 20 points de PV et de dégâts en plus, la table ne perd que 2 à 4 points de victoire, et la Révélation devient un pile ou face que les premiers testeurs avaient déjà trouvé trop dur. C'est la vie de tous les anges qui rattrape l'écart (82 puis 89 %).
- **Une Révélation vaincue coûte cher à la table, trophée ou pas** : le délivré repart avec son jeu du premier jour, et le robot ne se révèle que devant une table déjà très abîmée. À réglage égal (anges à 82 %, 300 parties), une table qui a vaincu le révélé gagne ensuite 47 parties sur 100 avec le trophée, 25 sans : il vaut une vingtaine de points à ceux qui le gagnent. Au réglage retenu, la table gagne 65 à 71 % des parties sans Révélation et 42 à 45 % après une Révélation vaincue. Le trophée est donc bien un gros bonus, pas une victoire offerte.
- Les combats durent comme avant : médiane 4 manches, 90 % en 8 au plus (7 avant).

Pour relancer : `cartejeu 600`, avec `REVELE=0` (les robots ne se révèlent jamais), `TROPHEE=0` (pas de trophée), `REVELE_SEUIL` (seuil du robot), `REVELE_PV=40,50,60` et `REVELE_DMG=65,80,95` (force du révélé par étage), `HP`, `DMG`, `SEEDOFF`.

**Chiffres du 9 décembre vers 17 h** (la vie est rare, sans Assaut général, jeux de départ simples, paquets, Maîtrise). Parties de robots à quatre avec un possédé, 1 000 parties par ligne :

| Format | La table gagne | Deck à la fin |
|---|---|---|
| **Partie en 4 étages, 16 combats (le vrai jeu)** | **52 %** | 28 cartes |
| Carte unique, 7 pas | 63 % | 14 cartes, dont 2 de départ |
| Carte unique, 9 pas | 65 % | 15 cartes, dont 1 de départ |
| Carte unique, 11 pas | 57 % | 16 cartes |
| Carte unique, 13 pas | 46 % | 17 cartes |
| Carte unique, 16 pas (avant le bonus de la Nuit) | 36 % | 18 cartes |
| Démo du navigateur (6 combats, puis Melchisédech) | 54 % | 18 cartes |
| Partie courte du simulateur | 54 % | 25 cartes |
| Six chapitres | 64 % | 42 cartes |

**La partie en 4 étages et 16 combats.** Le jeu se joue en 4 étages (fil « grande carte ») : environ 25 pas et 16 combats par partie depuis la demande de Loïc du 9 décembre (« une vingtaine de combats »), avec un Péage qui permet d'éviter certains combats et la Révélation du possédé en plein combat. Le déroulé écrit `run.Steps` = pas × 2 / 5. Mesuré sur 1 000 parties entières de robots (`cartejeu 1000` sur la branche du fil grande carte, avec le Tri) : **la table gagne 48 %**, atteint Melchisédech 72 fois sur 100 et le bat 67 fois sur 100 ; 27 % des tables meurent en chemin. Le deck final fait 28 cartes (48 sans le Tri). À 120 parties, ces chiffres bougent de 9 points d'un tirage à l'autre : mesurer sur 600 au moins.

**La Gueule, mesurée.** La première version (l'ange « Gobé » donnait une Bouchée s'il tombait dans le tour) ne gagnait que 29 % des parties chez les robots, contre 47 % en moyenne : les anges tombent trop rarement au bon moment, et face à un gardien seul le style ne rapportait rien. Trois changements l'ont ramenée dans la moyenne (46 %) : le seuil « un tiers de sa vie », la Bouchée arrachée aux gardiens (une par tour), et le Ventre gardé toute la partie. Avec les nouvelles cartes, la partie en 4 étages était descendue à 41 % : Melchisédech a été adouci d'un cran (48 % de PV et 38 % de dégâts au lieu de 50 et 40). Avec la peau qui repousse, la table gagne 49 % (1 000 parties entières).

**Le sang versé revient à moitié.** Avec la vie rare, le style du Sang (payer ses cartes en PV) tombait à 34 % d'après la sonde du fil de recherche, 10 points sous la moyenne. Loïc a choisi de rendre la moitié de ce sang après chaque combat gagné (section 13) : le Sang remonte à 49 %.

**Traîner coûte cher.** Avant la vie rare, une marche de 16 pas gagnait encore 44 % : presque autant qu'une marche directe. Maintenant la pente est nette : 57 % en 9 pas, 26 % en 16. Avec les mêmes anges qu'avant et la vie rare, la table ne gagnait plus que 14 à 38 % : les anges frappent donc environ un quart moins fort, puisque chaque point de vie perdu compte jusqu'au bout.

Réglages (9 décembre au soir) : partie courte, anges à 110 % de PV et 35 % de dégâts, Melchisédech à 168 % / 124 %. Six chapitres : `ChapterHp` {82, 110, 140, 172, 202, 232}, `ChapterDamage` {24, 28, 33, 38, 44, 50}, Melchisédech à 190 % / 120 %. Le format qui compte désormais est la grande carte ; les deux autres ne sont plus réglés au point près.

**La grande carte ouverte (l'Éveil).** Sur la carte 9x9 il n'y a plus de chapitres : le déroulé écrit `run.Steps` (le nombre de pas faits) et la force suit ce chiffre. Anges : 94 % de PV + 5 par pas, 23 % de dégâts + 1 par pas. Melchisédech : 48 % de PV + 8 par pas, 48 % de dégâts + 5 par pas depuis le 12 décembre (38 avant) (`Balance.Awake...`, réglage du 9 décembre pour la partie à 16 combats : un peu moins de morts en chemin, un combat final un peu plus dur). Pour comparer avec l'ancien réglage dans le simulateur : `SOIN=15,30,0` (soin après combat, soin de l'hôtel, plafond des soins). Les chiffres du tableau sont pris avec les proportions de cases du fil « grande carte » (près d'un pas sur deux est un combat). Pour que le deck change vite, **chaque paquet y fait sortir deux cartes de base au lieu d'une** (`Balance.PackRemoveMap`, `run.PackRemoveNow`, `CardPack.Remove`) : même en 7 pas, plus de la moitié du deck a été choisie. Se presser coûte (deck maigre), traîner aussi (Paradis réveillé). Mesure : `dotnet run --project Prototype/Sim -- arcanes carte 300 pas`.

Ce qui suit date du 8 décembre à midi et n'est gardé que pour l'historique des réglages.

Chiffres mesurés le 8 décembre à midi, après l'Assaut général, les familiers, les trésors et la Main de Dieu aux cinq coups. Le but demandé par Loïc : des combats très durs, que de bons votes aux événements rattrapent.

Parties jouées par des robots, à quatre avec un possédé, un seul tribunal (600 parties par ligne) :

| Situation | Partie courte | Six chapitres |
|---|---|---|
| La table ne gagne rien aux événements | 38 % | 21 % |
| Votes moyens (les loyaux votent bien 2 fois sur 3, le possédé gâche 6 fois sur 10 quand il peut) | 53 % | 50 % |

La cible reste une partie sur deux pour chaque camp. Sans les événements, la table perd nettement plus souvent : ce sont toujours eux qui font la différence.

La montée en puissance se mesure : dans la partie complète, un héros joue 3,3 cartes par tour au premier chapitre et 4,2 au dernier, et fait trois fois plus de dégâts par tour (22 puis 70). Il finit avec 7 reliques environ, contre 2 avant.

Réglages (de cette mesure ; depuis le 11 décembre au soir, `FoeHpPercent` 89 et `FoeDamagePercent` 95, voir le haut de cette section) : `Balance.FoeHpPercent` 117, `FoeDamagePercent` 115 ; partie courte 108 % de PV et 42 % de dégâts ; `ChapterHp` {100, 92, 124, 158, 194, 228, 262}, `ChapterDamage` {100, 34, 38, 43, 48, 53, 58}, `FinalHp` 900, `FinalLongHpPercent` 120.

Ce qui reste à régler :
- Chez les robots, l'écart entre une table qui vote parfaitement et un possédé qui gâche tout reste trop faible (moins de 10 points). Des joueurs feront un écart plus grand ; à mesurer sur de vraies parties.
- Le réglage des dégâts a des marches d'escalier : à ces petits chiffres, un point de `FoeDamagePercent` peut changer l'arrondi de beaucoup d'attaques d'un coup (114 → 115 a déplacé la partie courte de 17 points). Régler la partie courte avec `SHP` et `SDMG`, la partie longue avec `CHHP`, `CHDMG` et `FHP`.
- Les possédés se valent à peu près grâce à `FinalHostHpPercent` (Melchisédech a moins de PV quand c'est le Rat qui le tient, car la table joue alors sans son meilleur frappeur).
- Partie à deux joueurs : trop dure.

Pour relancer : `dotnet run -c Release --project Prototype/Sim -- arcanes vite 600` (une ligne par format), `arcanes tout 1000` (partie courte, détaillée), `arcanes chapitres 500` (partie complète). Variables : `HP`, `DMG`, `CHHP`, `CHDMG`, `FHP`, `FDMG`, `FINHP` pour la difficulté ; `EVENTS=0` retire les événements ; `SKILL` (65) et `SABOT` (60) règlent la qualité des votes des loyaux et du possédé ; `TRIBUNAUX=tous` remet un tribunal à chaque hôtel ; `RELIQUES=elite|boss|tout` remet des reliques après les combats ; `FIOLES` (emplacements) et `FIOLEP` (chance de trouver une fiole) ; `BUY` pour la stratégie d'achat du possédé ; `HOST` pour les PV de Melchisédech selon la classe de son hôte. Tableaux pour ce document : `arcanes cartes`, `arcanes reliques`, `arcanes fioles` ; export pour la démo du navigateur : `arcanes json`.

## 17. Pour brancher le jeu (fil Unity)

- **Ajouts du 13 décembre au soir** (paquets puis une carte ; La Cuirasse) :
  - Récompenses : après les trois premiers combats gagnés (`Balance.PackEarly`), `RewardV.packSize` vaut 1 : c'est l'écran des souvenirs seuls qui existe déjà (`RewardV.offers`, une carte au choix parmi trois, PASSER). Rien de neuf à dessiner ; à vérifier au clic au quatrième combat (la Longue-Vue dit maintenant « une carte pour chacun, au choix » quand ce n'est plus un paquet).
  - La Cuirasse : jeton `cuirasse` du Crapaud (Pouvoir, 1 énergie, illustration `Resources/CardArt/cuirasse.png`). Quand sa Forge atteint `Balance.CuirasseForge` (20) pour la première fois dans le combat, la carte arrive dans sa main avec un événement `Buffed` de clé `cuirasse` (`card` = `cuirasse`, `amount` = sa Forge, texte « … atteint la Forge maximale : « La Cuirasse » arrive dans sa main. ») : le moment à soigner (la carte qui file dans la main, la cuirasse déjà dessinée sur sa carte de héros). Une fois jouée, à la fin de chacun de ses tours : `ArmorGained` de clé `cuirasse` (`amount` = l'Armure, autant que sa Forge). État neuf sur le héros : `cuirasse` (bon, `amount` = l'Armure qu'il gagnera ; pas encore de picto, `picto_bouclier` convient). `CombatScreen.ForgeSteps` doit garder 20 comme dernier palier, le même nombre que `Balance.CuirasseForge`.
- **Correction du 13 décembre** (les Voix du possédé) : chaque Voix de `CombatV.voiceOptions` porte `targets`, les unités qu'elle peut viser (ids de `FoeV.id` ou `HeroV.id`) ; `allowed` est faux s'il n'y en a aucune. Envoi : `UseVoice`, `a` = la Voix, `b` = une de ces cibles (côté Unity : `IntentKind.UsePower`, a, b). Plus de Voix à deux cibles : l'ancien Murmure du premier prototype (un héros puis un monstre) n'existe plus. `OptionView.targets` les porte jusqu'à l'écran ; `CombatScreen.AimTargets` et `GreyboxUI.DrawPowerTargets` les lisent.
- **Ajout du 12 décembre vers minuit** (le Grand Oubli) : un article de plus au bazar de Salem, `ShopItemV.kind` « grand_oubli » (`id` pareil), avec `keep` (20), `keepHint` (les places de `view.deck` que l'écran coche d'avance, dans l'ordre du deck) et `full` (le deck n'a pas plus de `keep` cartes : article grisé, achat refusé). L'achat : `FlowIntent.Keep(siège, index de l'article, places gardées)`, c'est-à-dire `Buy` avec `a` = l'article et `pts` = exactement `keep` places différentes de `view.deck` ; toute autre liste est refusée sans rien toucher. L'écran : la liste du deck avec des cases à cocher (cochées d'après `keepHint`), un compteur « n / 20 », un bouton qui ne s'allume qu'à 20. Ligne du journal « grand_oubli » pour lui seul (`actor` = lui, `amount` = cartes oubliées). En ligne : `ArcanaAuthority.ToFlow` doit lire `s1` en `pts` pour un `Buy` (jusqu'à 120 places ; `ParsePlaces` s'arrête à 8), et `OnlineGame.ToWire` envoie déjà `pts` dans `s1`. **Écrit dans Unity le 13 décembre** (`UI/CombatScreen.GrandOubli.cs`) : l'article est un paquet de cartes ficelé (`Resources/Ui/grand_oubli`, `Docs/maquette-vfx/oublikit.js`) posé dans la vitrine à la place de la quatrième carte ; le choix montre tout le deck à plat (rangé par genre puis par nom), les cartes oubliées sous une bande rouge « OUBLIÉE », la carte survolée en grand à droite, « Gardées : n / 20 », les boutons « REVENIR AU BAZAR », « OUBLIER LES N AUTRES · 150 PIÈCES » (allumé à 20 tout juste) et « REMETTRE LE CHOIX DE SALEM ». Envoi : `PlayerIntent.Keep` ; `ParsePlaces(s1, 120)` pour un `Buy`. Essai au clic : lot BEAU, partie 9 (`-deck-beau-parties 9`).
- **Ajouts du 12 décembre** (Révélation en duel, cartes d'hôte) :
  - Révélation : `ArcanaGame.Duel` (null hors Révélation) ; `combat.final` et `combat.iAmBoss` sont faux pendant une Révélation. `CombatV.duel`, `duelRogue` (siège du révélé), `duelRogueTurn` (c'est à lui de jouer). Le révélé reçoit un écran de héros ordinaire : un seul héros (lui, son vrai deck), trois ennemis d'identifiant `ombre_heros` qui portent `FoeV.heroClass` et `heroPlayer` (le héros qu'ils représentent). La table voit un seul ennemi, `revele`, avec `heroClass`. `announcing` est vrai pour le camp qui attend. Journal : `vis = 2` = tout le monde sauf `forPlayer` ; chaque carte jouée d'un camp est montrée à l'autre (clé `duel`, acteur = une ombre ou le corps). Passage de tour : `MonsterTurn` de clé `duel`. `GridV.revealPool` : la réserve de PV, à écrire sur le bouton SE RÉVÉLER ; ligne privée `revelation_regle`. `encounterId` reste `final`.
  - Cartes d'hôte : 12 cartes de Melchisédech d'identifiant `hote_…` (illustrations dans `Resources/CardArt`), ajoutées à sa pioche selon `BossCard.HostClass`. États neufs sur les héros : `gage`, `brulure`, `bulles`, `proie` ; sur lui : `epines`, `glissant`. Intentions : `IntentV.picto` pour les coups propres ; `bossVeil` quand toutes ses cartes du tour sont face cachée. Clés d'effet : `vol_armure`, `gage_heros`, `saisie_heros`, `brulure_heros`, `burn_tick`, `bulle_noire`, `bulle_noire_eclate`, `piquants`, `glissant`, `proie_heros`, `balle`, `armure`, `force`.
- `ArcanaCombat` : `AddHero`, `Start(rencontre)`, `Play(joueur, carte en main, cible, choix)`, `EndTurn(joueur)`, `UseVoice(joueur, voix, cible)`. Le tour des anges part tout seul quand tous les héros ont terminé.
- `ViewFor(joueur)` donne ce que ce joueur a le droit de voir : sa main, le nombre de cartes des autres, les intentions (cachées ou non). Rien ne suppose une taille de main.
- `Drain()` donne les événements depuis le dernier appel. Chacun a une visibilité (public, privé pour un joueur) et une clé `Vfx` : le nom de la carte jouée, ou un effet de règle (`grand_arcane`, `saisie`, `marque_epee`, `voix_murmure`…). La liste est dans `Docs/VFX.md`.
- `ArcanaRun` : souvenirs proposés, repos, amélioration, mention, verdict du tribunal, argent, Dîme et boutique du possédé (`Shop`, `Buy`), objectif secret (`Objective`), issue de la partie (`Outcome`).
- Combat final : `run.StartFinal()`. `run.FinalSeats[siège]` donne l'identifiant du héros dans le combat, ou `ArcanaCombat.BossPlayerId` pour celui qui tient Melchisédech. Tant que `k.Announcing` est vrai, lui seul joue : `k.BossPlayCard(carte en main, héros visé, face cachée)`, puis `k.BossCommit()`. `k.ViewFor(BossPlayerId).Boss` donne sa main. `ArcanaBot.PlayBoss` tient le siège si personne n'y est.
- Partie complète : mettre `run.Chapter` à jour (1 à 6), il règle le niveau du combat final. Rencontres `ch1_a` … `ch6_boss`.
- Le Fez : événement `fez`, à ne proposer que si `run.CanOffer(ev)` (une fois par partie). Rien à faire ensuite : `run.StartFinal()` applique le bonus du bon camp, et le combat émet un événement `Buffed` de clé `fez` (table aidée) ou `sceau` (Melchisédech aidé). Pour dessiner le fez sur le porteur : `run.Fez`.
- Événements votés : `Catalog.Events`, `run.OpenVote(ev)`, `run.ResolveEvent(ev, vote)`, `run.ResolveNaming` (Guichet), `run.UseHammer` (Marteau). Le champ `Vocal` dit si le micro s'ouvre, `DiscussSeconds` pour combien de temps.
- La Gueule, le Rodage, le Couteau, la Peau (9 décembre) : `FoeView.GobbleAt` (PV sous lesquels un Serpent qui Gobe avale l'ange ; 0 pour un gardien), `HeroView.Belly` et l'état `ventre` (public), `HeroLoadout.Belly` (gardé d'un combat à l'autre), `CardView.BreakIn` et `Uses` (« 3 sur 8 »), états d'ange `couteau`. Événements : `gobe` (ange avalé), `bouchee` (une Bouchée arrive en main), `ventre`, `digestion`, `rodage`, `couteau_plante`, `couteau`, `couteau_revient`, `peau_de_crapaud`. Textes des bulles : `ArcanaContent.GobbleRule` et `BellyRule`. Réglages : `Balance.GobblePercent` 33, `BellyMax` 12, `GobbleBite`, `SkinRegrows` (la peau repousse ; événement `peau_repousse`, bulle `ArcanaContent.SkinRule`). Nouvelle carte `fouet_de_peau`. Saisie tout de suite : `Balance.SeizeNow` (l'événement `Seized` peut maintenant arriver au milieu du tour des héros).
- `FoeView.Intents` : les intentions sous forme lisible par l'écran (genre, valeur, nombre de coups, cible, cachée ou non).
- `VoteSession` et `Tribunal` : votes d'événements et tribunal.
- Raretés : `Rarity.PeuCommune` et `Rarity.Mythique` (ajoutées en fin d'énumération). `run.Offers(joueur)` tire selon le dernier combat gagné (`run.OfferTier` : 0 ordinaire, 1 élite, 2 boss) ; `run.Offers(joueur, genre)` pour choisir soi-même (boutique).
- Cartes qui demandent de choisir une carte de sa main (paramètre `pick` de `Play`) : celles qui ont un effet `DiscardPick`, `ExhaustPick`, `CopyPick` (Faux Jumeau) ou `GiveCard` (Passe-Passe, qui demande aussi un allié en cible).
- À montrer à toute la table : `HeroView.Forge` (ce que L'Épée a gagné), `HeroView.Candles`, `CandleCharges`, `CandleSlots`, `Flame` (les cierges du Hibou). Une copie (`CardInst.Ephemeral`) coûte 0 et disparaît en fin de tour.
- Nouvelles clés d'effet : `forge`, `rappel`, `bis`, `copie`, `copie_fin`, `passe`, `trophee`, `cierge_rouge`, `cierge_blanc`, `cierge_noir`, `souffle_rouge`, `souffle_blanc`, `souffle_noir`, `flamme`, `silence_rangs`, `ouroboros`, `doigts`.
- `ArcanaCard.Scene` : pour chaque nouvelle carte, ce que fait le héros sur l'illustration.
- Partage du code avec le fil des monstres : `ArcanaBestiary.cs`, `ArcanaTraits.cs` et le tour des anges sont à lui ; les cartes, `ArcanaPlans.cs` et les robots sont au fil du combat.
- **Ajouts du 7 au soir et du 8 décembre** (détail, textes et tableaux à dessiner dans `/mnt/project-files/combat/RELIQUES_ET_EVENEMENTS.md`) :
  - Garde : `HeroView.GuardedBy` (qui encaisse à la place de ce héros, −1 sinon).
  - Hibou : `HeroView.Shadow`, `ShadowPlays` ; `CardView.ShadowText` (ce que la carte fait à la place en Ombre, null sinon) ; clés d'effet `forme_ombre`, `forme_lumiere`, `ombre`.
  - Anges : `FoeView.RuleName`, `Rule`, `RuleState` (la règle écrite sous le nom, et son état ce tour).
  - Reliques : `Catalog.Relics`, `HeroLoadout.Relics`, `HeroView.Relics` (publiques) ; `run.OpenChest()`, `run.ResolveChest(souhaits)`, `run.InsigneOffers(joueur)`, `run.GiveRelic(joueur, id)`.
  - Fioles : `Catalog.Fioles`, `HeroLoadout.Fioles`, `HeroView.Fioles` (publiques) ; `k.CanUseFiole` et `k.UseFiole(héros, emplacement, cible)` ; `CombatReport.Fioles` (trouvées après le combat) ; `run.AddFiole`, `PassFiole`, `DropFiole`, `FioleStock`, `BuyFiole` ; clés d'effet `fiole` et `fiole_louche` ; `k.LoucheFioleBy` (qui a servi une fiole louche).
  - Événements : `VoteEvent.Rules` (règle en clair), `BeforeCombat` (Le Pari), `Spoiled` et `vote.SetSpoil` (le possédé désigné gâche), `Tiers` (L'Offrande) ; `EventOutcome.Chest`, `InsigneFor`, `CardTier`, `Wagered`, `Kept`, `Spoiled` (publics), `Whisper` et `WhisperTo` (pour un seul joueur), `SpoiledBy` (privé, pour le fil des indices : ne jamais l'afficher).
  - Journal : `ArcanaCombat.Tidy` contracte « de Le » en « du » et « à Le » en « au » dans toutes les phrases émises.
- **Ajouts du 8 décembre au soir** (détail dans `/mnt/project-files/combat/DECK_RAPIDE.md`) :
  - Assaut général retiré : `Balance.Assault = false`. `FoeView.Tagged` (toujours faux), `FoeView.AssaultMissing` (vide), `HeroView.AssaultHeldUp` (0) et `AEvent.GrandArcane` (jamais émis) existent encore pour ne rien casser ; ne plus rien afficher.
  - États : `FoeView.Statuses`, `HeroView.Statuses` = liste de `StatusView { Id, Name, Amount, Bad, Text }` ; l'écran affiche la liste telle quelle (`ArcanaStatus.cs`).
  - Deck : `run.BagOffers(joueur)` / `TakeBag`, `run.PackOffers(joueur[, niveau])` / `TakePack(joueur, paquet)` (rend les cartes de base retirées), `run.StyleOf(joueur)`, `ArcanaBot.PickBag` / `PickPack`. La Maîtrise est retirée (11 décembre) : plus de `HeroView.Mastery…`, `RewardV.mastery` ni `AEvent.Mastery`.
  - Armure : `AEvent.ArmorLost` et `ArmorKept`, `HeroView.KeptArmor` / `KeptArmorBy`.
  - Événements : `archives`, `casiers` (choix personnel secret), `serrure`, `enlevement` (`run.AbductionDue`, une partie sur cinq ; `HeroLoadout.RobotLimb`) ; `EventOutcome.PublicClues`, `ClueFor`, `CardsFor`, `Abducted`, `RobotLimb`, `Ovni`. Cartes OVNI : `rayon_laser`, `rayon_tracteur`, `sonde`, `signal_ovni`, `implant`.
  - Grande carte : `run.Steps` (voir section 16).
  - La vie rare : `HeroView.StartHp` (PV en entrant dans le combat : le trait à dessiner sur la barre de vie), `k.HealRoom(h)` (ce qu'un soin de carte peut encore rendre), `Balance.HealOnlyFightWounds`, `Balance.HealAfterFightPercent` (0), `RelicKind.HotelHeal` (ajouté par `run.Rest`).
- **Ajouts du 8 décembre au matin** (détail dans `/mnt/project-files/combat/CLARTE_FAMILIERS_MAIN.md`) :
  - Assaut général (RETIRÉ le 8 au soir, voir ci-dessus) : `FoeView.Tagged` (quatre cases : Épée, Bâton, Coupe, Denier), `FoeView.AssaultMissing` (les héros debout qui n'ont pas encore marqué cet ange), `ArcanaCombat.AssaultRule` (la phrase à afficher). L'événement s'appelle toujours `AEvent.GrandArcane`, clé d'effet `grand_arcane`.
  - Familiers : `Catalog.Familiars`, `HeroView.Familiar` (public), `ArcanaFamiliars.Rule` ; clés d'effet `familier_couleuvre`, `familier_hydre`, `familier_basilic`, `familier_mord`, `morsure_familier`, `familier_nourri`, `familier_encaisse`, `familier_tombe`, `familier_avale`.
  - Main de Dieu : ange `main_dieu`, rencontres `main_de_dieu` et `ch4_main`, coup `MoveOp.Point` (l'Index enferme) ; `FoeView.Finger` (le doigt qui joue ce tour : 0 pouce, 1 index, 2 majeur, 3 annulaire, 4 auriculaire, 5 le poing, -1 coup annulé), `FoeView.Cage` (dégâts qu'il reste à lui infliger pour libérer le héros enfermé), `HeroView.Jailed` (tours restants), `ArcanaCombat.Fingers(f)` (doigts encore levés) ; `FoeView.RuleState` (« Doigts levés : 4. Ce tour : le Majeur », « Poing fermé ») ; clés d'effet `doigt_pouce`, `doigt_index`, `doigt_majeur`, `doigt_annulaire`, `doigt_auriculaire` (le doigt qui joue), `enferme`, `libere` (la table l'a libéré), `relache` (délai écoulé), `doigt_replie`, `doigt_secoue` (coup annulé), `poing`.
  - Trésors : `Encounter.Chest` (ouvrir un coffre après ce combat), `Encounter.Insigne` (un insigne au choix par joueur).
  - Enquête : `HeroView.AssaultHeldUp`, `ShownCover` (aide donnée au héros que la Main vise seul), `Shown` (ce héros est visé), `JailBreak` (dégâts infligés à la Main pendant qu'un allié était enfermé).
- Démo du navigateur (`Docs/demo`) : elle joue une partie courte avec toutes ces règles. Pour la reconstruire : `dotnet run -c Release --project Prototype/Sim -- arcanes json > /tmp/arcana.json`, puis `python3 Docs/demo/build.py /tmp/arcana.json`.
