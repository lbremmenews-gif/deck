# L'essai au clic, l'essai des menus et l'essai en ligne, sans le PC

Fait passer les vrais essais du jeu sur une machine Linux, sans Unity ni carte graphique : l'essai au clic (`UI/ClickTest.cs`, celui de
`-deck-click-test`), les menus (`UI/TitleMenu.cs`, celui de `-deck-title-shots`) et la partie en ligne à deux machines (`Net/`, celle de
`-deck-autotest`). La souris de l'essai clique, les robots jouent, chaque contrôle s'écrit dans le journal et chaque photo est peinte. Le PC de Loïc
chauffe : tout ce qui passe ici n'est plus à lancer chez lui.

## L'essai au clic

- `clic.sh <nom> [lots] [options]` compile le jeu de ce dépôt puis lance l'essai. Exemples : `./clic.sh mj MJ`, `./clic.sh deux MJ -deck-mj sacre,borgne`,
  `./clic.sh mj5 MJ -deck-seed 5` (un autre possédé, un autre tirage), `./clic.sh tout` (l'essai complet).
- Il affiche le compte, puis les échecs à regarder. Journal : `/tmp/clic-du-nuage/<nom>.log`. Photos : `/tmp/clic-du-nuage/<nom>/photos` (du JPEG sous un nom en `.png`).
- Une autre version du jeu : `DEPOT=/autre/depot ./clic.sh …`, utile pour savoir si un échec existait déjà avant un changement.
- Il faut .NET 8 et la **caméra du nuage** (`Docs/outils/camera-du-nuage`, le petit moteur qui remplace Unity). Si elle n'est pas dans ce dépôt, le script en
  prend une version précise de la branche `claude/project-thread-wz5vjs` (écrite dans `compile.sh`), et dit quoi taper si elle manque. Il travaille sur une
  copie : la caméra elle-même n'est pas touchée.
- Une autre langue : `./clic.sh mots_en MP -deck-en` (les mots peints dans les images ; aussi `-deck-es`, `-deck-it`, `-deck-de`, `-deck-ru`, `-deck-zh`).
  La planche à regarder : `/tmp/clic-du-nuage/mots_en/photos/langues/unity_mots_en.png`.
- Tous les lots se jouent dans une autre langue avec la même option. À la fin, `/tmp/clic-du-nuage/<nom>/reglages/langue_manquants.txt` donne les textes
  restés en français, et `langue_serres_de.txt` ceux qu'il a fallu rapetisser. À ne pas compter : les lignes de l'essai lui-même (« Partie courte (graine 3) »,
  « +5 EPINES » sans accent) et ce que seul l'ancien jeu à chapitres affiche (le Conseil, la Dîme).
- `compile.sh` fait cette copie et la compile avec le jeu ; `adapte.py` y ajoute ce que les essais demandent en plus (souris et clavier virtuels, photos,
  volume qui sort, réseau) ; `Plans.Clic.cs` lance le jeu comme le fait le jeu exporté.

Vitesse : un mini-jeu prend une vingtaine de secondes, un lot de une à trois minutes, l'essai complet une dizaine. Mémoire : autour de 1 Go, même pour les vingt
et un mini-jeux à la suite. L'essai complet montait à 8 Go avant que l'outil relâche les images qui ne servent plus ; il n'a pas été repesé depuis : avec 16 Go, pas
plus de deux à la fois. Quand la mémoire manque, Linux arrête un programme sans rien dire : le journal s'interrompt sans sa ligne « fin », et le script ne rend
pas 0. Le lot ENL n'est pas un essai : il enregistre un film, image par image. Le laisser de côté.

## Une partie entière, seul

`seul.sh <nom> [options]` joue une partie du début à la fin, seul avec trois robots, sur la grande carte (`UI/SoloTest.cs`, celui de `-deck-solo-test`). Une
minute, un seul cœur : `./seul.sh partie`, ou `./seul.sh partie_ru -deck-class serpent -deck-ru -deck-seed 12`. Changer de héros, de langue et de graine à chaque
fois : c'est ce qui trouve les défauts.

- Il rend 0 si la partie va au bout sans erreur et si rien ne traîne d'un combat à l'autre : un ange mort sous un vivant, un bandeau ou un mot resté sur la
  carte. Chaque reste donne une ligne « [SOLO] DÉFAUT » et une photo `solo_defaut_n.png`.
- Les robots jouent sans s'arrêter : les coups s'empilent bien plus que dans une vraie partie. Une photo chargée au milieu d'un tour n'est pas un défaut.

## Une partie entière, comme chez un joueur

Tous les autres essais passent au jeu un argument « -deck-… », et le jeu coupe alors ce qui les gênerait : l'aide de Salem, l'entracte, les avis de cartes
améliorées, l'arrivée des anges, les bandeaux de tour, l'attente des robots. `joueur.sh <nom> [options]` n'en passe **aucun** : le jeu ne sait pas qu'on
l'essaie. Mon siège est tenu par un joueur qui prend son temps (`Plans.Joueur.cs`) : il lit une page deux secondes, clique son bouton à la souris, et pose une
carte par seconde. Une partie entière prend de 5 à 15 minutes, un cœur et 1 Go ; trois à la fois tiennent.

`./joueur.sh vraie_de --graine 12 --heros serpent --langue de --croise 1`, puis **regarder toutes les photos** : `/tmp/clic-du-nuage/vraie_de/p_*.jpg`
(deux par écran neuf, puis une toutes les six secondes). C'est là que se voient les choses que personne n'a pensé à vérifier.

- `--max 130` : s'arrêter après 130 secondes de jeu. `--photos 3` : une photo toutes les trois secondes.
- `--finales 2` : les deux premières fins de combat image par image (cinq par seconde, `f1_…`, `f2_…`). `--pages 3` : pareil pour les trois premières pages à
  lire (`g1_…`).
- `--coups 10` : les coups des héros et des anges image par image (`c_…`, quinze par seconde), pendant les dix premières secondes où il y en a ;
  `--coupsde corde,main` : ces planches-là seulement (noms de `Resources/Strikes` et `Hits`).
- Pour voir vite ce qui ne vient que tard ou rarement : `--evenements fez,cene` (ces événements d'abord ; un mini-jeu comme `manon`, la `boite` des chats,
  `longue_vue`, `sacre` et `peage` aussi, et toute case de la carte : `case:nuee`, `case:bras`, `case:christ`, `case:coffre`… les noms de CaseKind,
  et `case:nuee+boule` pour que le Chef relise la boule juste après (`+chef1` : le Chef est le siège 1, l’invité en ligne) ;
  les pages à lire : `avis:porte`, `avis:enveloppes`, `avis:coup`, `avis:pacte`, `avis:pain`, `avis:carte`, `avis:gardien`, `avis:nuit` ;
  les feuilles de consigne des mini-jeux, l’une après l’autre, sans y jouer : `consigne:radio` ou `consigne:toutes` ; et `visite`, le Carole
  Hotel pièce par pièce, 400 pièces en poche : hall, bazar, mention, corbeille, Grand Oubli, amélioration, Manchot, Diable, Suite, enveloppes), `--souvenir 1` (un
  souvenir interdit et une fiole à la première fin de combat), `--prison 1` (la table m'enferme au premier mystère), `--revelation 1` (le possédé se révèle au premier combat et la table gagne ; `2` : il garde ses PV).
- Le haut du jeu : `--fort 1` (la table se soigne à chaque tour, les anges arrivent blessés, et Melchisedec n'a presque plus rien à son quatrième tour : la
  partie va jusqu'à la page de fin, en un quart d'heure) ; `2` : pareil, mais la table joue seule le combat final. `--evenements finale --fort 1` : le combat
  final tout de suite, puis la page de fin, en trois minutes. Avec `--graine 212 --heros crapaud`, je suis le possédé.
- `--tribunal 1` : au premier tribunal, vers 300 secondes, la table désigne le possédé, et la suite est prise image par image ; `2` : elle me désigne, ou un innocent
  si c'est moi le possédé.
- « ÉCHEC » : un écran où plus rien ne bouge, une page qui ne se ferme pas, un reste d'un combat à l'autre. À la fin, le temps passé dans chaque genre d'écran.
- Les films sont des écrans noirs de quatre secondes, et la page de l'entracte porte un carré blanc à la place de sa peinture : c'est l'outil, pas le jeu.

## Les textes qui se touchent

`--croise 1` fait chercher, six fois par seconde, les textes qui se touchent à l'écran, ceux que le bord de l'écran coupe, et les mots plus longs que le bouton,
le papier ou le tampon qui les porte (`Croise.cs`) ; `--croise tout` signale aussi ceux qu'une image couvre en partie. Avec `joueur.sh`, `clic.sh`, `menu.sh` et
`enligne.sh`. Chaque endroit n'est dit qu'une fois : une ligne « [CROISE] » avec les textes, et une photo `croise_n.jpg` où ils sont encadrés. Ce n'est pas un
échec, c'est une liste à regarder : un mot qui claque sur un chiffre pendant une demi-seconde est voulu. À passer dans chaque langue avant une bêta.

## L'essai des menus

`menu.sh <nom> [langue]` lance ensemble les deux essais, en moins de deux minutes. `./menu.sh menus`, ou `./menu.sh menus_de de` en allemand. La Collection
montre des centaines de cartes d'affilée : 3,5 Go de mémoire en français, 5 dans une autre langue. Avec 16 Go, deux langues à la fois au plus.

- **jeu** : l'essai des menus écrit dans le jeu (`-deck-title-shots`). Il ouvre et referme le Livre, passe par l'accueil, les réglages, toute la Collection, le
  choix du héros, les notes de chaque bêta et les codes de triche : 95 lignes « [TITRE] », « (ÉCHEC) » sur celle qui rate (image absente, texte qui déborde),
  et 90 photos.
- **souris** : un vrai lancement, comme chez un joueur, sans aucun argument d'essai. Le message du vocal, les notes, la couverture, l'accueil, « Jouer à
  plusieurs », puis une vraie table créée, tout à la souris. À chaque arrêt il clique « Rejoindre le Discord » : l'adresse demandée au navigateur doit être
  l'invitation publique, demandée une seule fois, et la page ne doit pas bouger.

La case du nom à la table (`-deck-nom-test`) reste pour le PC : ici, un champ de texte ne s'écrit pas lettre à lettre.

## L'essai en ligne, à deux ou à quatre

`enligne.sh <nom> [mini-jeux] [options]` lance deux programmes, l'hôte et l'invité, qui passent par le vrai salon du jeu (créer, taper le code, choisir son
héros, prêt) et jouent la même partie, au même pas. Les deux autres sièges sont tenus par les robots de l'hôte ; `JOUEURS=4 ./enligne.sh …` : quatre
joueurs, chacun dans son programme (toute la machine y passe : rien d'autre en même temps).

- `./enligne.sh deux ouija,garde` : ces mini-jeux **en temps réel** chez les deux (`tous` : les vingt et un). Avant le premier, chacun ouvre le menu Échap et y
  clique DISCORD. Puis il vérifie la consigne, le bouton PRÊT, que la scène de l'hôte arrive chez l'invité, qu'elle glisse sans s'arrêter, que la main de
  l'invité est au bon endroit chez l'hôte, la fin, et le retour à la partie.
  Une photo pendant et une à la fin, chez chacun : `/tmp/clic-du-nuage/<nom>/hote` et `invite`.
- `--rejoue 1` : la partie finie, REJOUER dans le même salon, puis encore un mini-jeu. C'est là que tout restait figé jusqu'à la bêta 14.
- `--retard 8 --accroc 7` : une mauvaise connexion. Les messages arrivent huit images plus tard (130 ms), et toutes les sept secondes plus rien n'arrive
  pendant une demi-seconde.
- `LANGUES=fr,en ./enligne.sh …` : chacun joue dans sa langue.
- `--coupure 1` : l'invité perd Internet en plein mini-jeu, un robot prend sa place, il revient avec le même code et retrouve la scène en cours.
- `--chats 1`, sans mini-jeux et avec `-deck-full 1` : la Boîte de Schrödinger sort dans la partie, et chacun doit voir sa main devenir des chats
  (photo `chats_*.png`). Si la table meurt avant la boîte, le dire et relancer.
- Sans mini-jeux (`""`) : la partie entière, jouée par l'essai automatique du jeu. `-deck-clickguest /tmp/clics` : l'invité joue à la souris ;
  `-deck-full 1` : une longue partie ; `-deck-rejouer 1` : REJOUER, puis une deuxième partie. Les mini-jeux y sont joués d'un coup par des robots.
- Le journal finit par le poids des messages. Un message de plus de 1 200 octets part en plusieurs paquets : la scène d'un mini-jeu, douze fois par
  seconde et par invité, doit rester en dessous (`Prototype/Rules.Tests/EnLigneTests.cs` le vérifie aussi).

## Une partie en ligne, comme chez de vrais joueurs

`joueurs.sh <nom> [options]` est la partie de `joueur.sh`, mais en ligne : un programme par joueur, chacun avec son écran, sa souris, sa langue, son nom et
son rythme, et aucun argument d'essai. L'hôte crée la table, les autres tapent le code, chacun choisit son héros et met PRÊT ; les sièges vides vont aux
robots. C'est là que se voient les attentes (« On attend Zoé… »), les pages que l'un a déjà lues et l'autre pas, et ce qu'un écran montre à celui qui ne
devrait pas le voir.

- `HEROS=rat,hibou LANGUES=fr,de ./joueurs.sh deux --max 400 --croise 1` : l'hôte est le Rat en français, l'invité est le Hibou en allemand.
  `RYTHMES=1,3` : l'invité lit et joue trois fois plus lentement (sinon 1 ; 1,7 ; 1,3 ; 2). `JOUEURS=4` : quatre joueurs, donc rien d'autre en même temps.
- Toutes les options de `joueur.sh` marchent (`--evenements`, `--tribunal 1`, `--revelation 1`, `--graine`, `--photos`…) ; celles qui forcent la partie
  passent par l'hôte. `--possede 1` : l'invité est le possédé (`0` : l'hôte). `--retard 8 --accroc 7` : une mauvaise connexion, comme pour `enligne.sh`.
- Les photos sont dans `/tmp/clic-du-nuage/<nom>/hote` et `invite` ; le nombre du début est l'heure (en dixièmes de seconde), la même chez les deux :
  regarder les deux images d'un même moment côte à côte.
- « ÉCHEC » : ceux de `joueur.sh`, plus un secret arrivé chez qui ne doit pas le savoir (l'onglet, les voix ou une ligne privée du possédé, la main de
  Melchisedec). Les messages de la table (« Action refusée », un départ, un retour) sont écrits dans le journal : il ne doit pas y avoir de refus.

Comment ça marche : `Reseau.cs` refait Netcode, les sessions et le relais, juste assez pour ce jeu ; une prise locale relie les deux programmes, qui
s'attendent à chaque image. `adapte.py` prend une copie de `Scripts/Net` et ajoute au début de chaque `[Rpc]` l'appel qui l'envoie à l'autre machine, ce que
Netcode fait en compilant. `Json.cs` écrit et lit comme le `JsonUtility` d'Unity : ce qu'Unity laisserait tomber se perd ici aussi. `Plans.EnLigne.cs` monte
la scène du menu et joue les mini-jeux.

## Ce qu'il ne dit pas

Ce n'est pas Unity. Une bêta se vérifie encore une fois sur le PC, mais en court : le démarrage, un combat, un mini-jeu, une partie en ligne à deux.

- Le vrai relais de Unity, les vrais comptes et le salon Steam ne passent pas : `Reseau.cs` les remplace.
- Les effets sur l'image entière (`ImageFx`) ne passent pas : deux échecs attendus au lot PO, que le script met à part.
- Les films ne se jouent pas : les lots A et G (`-deck-films`) restent pour le PC.
- Pas de vrai son : « on l'entend vraiment » veut dire ici qu'une musique joue avec un volume au-dessus de zéro.
- L'heure avance d'un soixantième de seconde par image, quel que soit le temps de calcul : un essai donne toujours le même résultat, mais deux gestes que
  sépare un long calcul sur le PC se suivent ici sans attendre.
- `Deck/Possession` et `Deck/AngelEyes` sont peints en blanc, et la vitesse d'affichage ne se mesure pas.
