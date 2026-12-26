# Le Chef de l'étage, le Conclave et la Suite présidentielle

Essai demandé par Loïc le 13 décembre 2026 au soir, pour le prochain build. Ses mots :

- « on va faire un test pour le prochain build, ajoute un event, avec 2 cases par étage qui permettent de changer de chef, et on élit un
  chef par étage, on va voir si ça crée de la discorde entre les joueurs, ça peut être fun, il manque du fun dans le jeu sur ce côté
  traître contre gentils, d'autres idées ? »
- « expliquons bien au début du jeu qu'on va élire un chef, que c'est pour tout l'étage, donc c'est très important de choisir quelqu'un de
  confiance, et ajoutons dans le Carole Hotel la possibilité, en payant cher aussi, comme pour le Diable, de pouvoir devenir le chef ;
  étonne-moi pour le choix de ce personnage, je veux que tu sois créatif et fun »
- « explique bien aussi que seul le chef peut voir les cases alentour et donner le nombre de pas »
- « gardons l'idée du timer : s'il met trop longtemps à cliquer sur la boule ou à donner le nombre de pas, ça élit un nouveau chef pour ne
  pas bloquer la game »

Règles : `Prototype/Rules/Flow/ArcanaGame.Chief.cs` (Chef, Conclave, minuteur), `ArcanaGame.Suite.cs` (Napoléon), `GrandMap.cs` (cases,
recompte). Réglages : `GrandMapRules.ChiefPerFloor` et `Conclaves`, faux et 0 pour la carte seule, vrais dans `FlowOptions.GrandMap()`
(la partie du jeu). Essais : `Prototype/Rules.Tests/ChefTests.cs` (13).

## Un Chef par étage

- On l'élit **en arrivant à l'étage**, il le reste **jusqu'à la Porte**. Le Chef de l'étage d'avant n'est pas rééligible tout de suite
  (chacun son tour : la méfiance tourne aussi).
- Une Porte qui bouge (case faussée, cloche, pacte du Diable, « Déplacer la Porte ») ne fait plus élire personne : **le Chef relit la
  boule**. Les avis le disent (« Le Chef relira la boule. », `ArcanaGame.ChiefAfterDoor`).
- **Avant la toute première élection**, toute la table lit l'avis « Le Chef de l'étage » (`ArcanaGame.ChiefRules`, phase MapInfo, chacun
  dit « vu ») :
  1. « Vous allez élire un Chef. Il le restera pour tout l'étage, jusqu'à la Porte : choisissez quelqu'un de confiance. »
  2. « Lui seul voit les cases autour de la table. Lui seul touche la boule de voyance : elle lui dit à combien de pas est la Porte, et
     c'est lui qui donne ce nombre à la table. »
  3. « Si votre Chef est le possédé, il peut mentir sur ce nombre, et vous perdre. »
  4. « Pour changer de Chef : les deux Conclaves de l'étage, que tout le monde voit sur la carte. Un Chef trop lent à toucher la boule ou à
     donner le nombre de pas est remplacé. Et au Carole Hotel, quelqu'un vend sa place, très cher. »
- Aux étages suivants, l'élection s'ouvre sur « Nouvel étage : on élit son Chef, jusqu'à la Porte. »

## Le Conclave (case 18)

- **Deux par étage**, posés à 2 à 4 pas du départ, jamais collés à la Porte, loin l'un de l'autre, **vus de toute la table** dès le début.
- La table qui y entre **revote pour le Chef** (phase Election, `GridV.conclave` vrai, `outgoing` = -1). Le Chef en place est
  rééligible : voter pour lui, c'est le garder. Personne ne vote pour soi ; on peut voter blanc. **À égalité, il reste.**
- « Fumée blanche » : la table lit qui reste ou qui tombe, et **qui a voté pour qui**, en clair. Puis le Chef (nouveau ou pas) lit la boule
  à cette case.
- Le possédé ne peut pas le piéger (ce n'est ni un mystère ni un combat), et la Porte ne s'y pose jamais.

## Le Chef trop lent (le minuteur)

- 15 s pour toucher la boule (`BallSeconds`), puis **30 s pour donner le nombre de pas** (`AnnounceSeconds`). `BallWaitKey` change quand la
  boule est lue ; `BallWaitSeconds` dit la durée de l'attente en cours ; la vue a `ballWaiting`, `announceWaiting` et `waitSeconds`.
- Passé ce temps, l'hôte appelle `BallTimeout()` : **la table élit un autre Chef pour l'étage**, sans lui (il ne vote pas, il n'est pas
  éligible). À deux joueurs, l'autre devient Chef tout de suite. (Avant : un autre joueur tiré au sort, et seulement pour la boule.)
- Côté Unity, l'hôte prend déjà `BallWaitSeconds` (`ArcanaAuthority.BallClock.Due`, `NetTable`, `LocalGameController`).

## Napoléon et la Suite présidentielle (Carole Hotel)

Tout au bout du couloir, après la 145 du Diable : une double porte dorée qui s'écaille, un tapis rouge mangé aux mites, une fanfare de
mirliton qui crachote quand on passe. Dedans, **Napoléon**, un cochon rose en peignoir de soie, dans une baignoire à pattes de lion
pleine de bulletins de vote, cigare au groin, une couronne en carton doré sur un coussin. Aux murs, ses portraits officiels (tous de lui)
et des affiches « VOTEZ POUR VOUS » ; une urne transparente pleine de bulletins tous pareils ; au revers du peignoir, un pin's en pyramide
avec un œil. « Président à vie » de l'hôtel : personne ne se souvient de l'avoir élu. Sa devise, brodée : « Tous les animaux sont égaux.
Certains sont Chefs. » (clin d'œil à la ferme des animaux et au sacre où l'on se couronne soi-même).

- Il vend **la place de Chef de l'étage : 250 pièces** (le prix du Diable). Tout joueur qui n'est pas le Chef peut l'acheter, **le possédé
  compris**. Une couronne par passage à l'hôtel.
- L'acheteur devient Chef tout de suite, pour le reste de l'étage (un Conclave peut encore le faire tomber). « Vous vous la poserez
  vous-même : ça se fait, chez moi. »
- Le Chef déchu touche un **parachute doré de 50 pièces**, et l'apprend tout de suite, à l'oreille.
- En revenant sur la carte, toute la table lit l'avis **« Coup d'État »**, avec le nom de l'acheteur (le Chef se voit toujours) : « Pourquoi
  payer si cher pour lire une boule ? À vous de voir. »
- Seulement sur la grande carte avec un Chef par étage, à trois joueurs au moins, quand un Chef est en place.
- Ses répliques (`SuiteV.line`) : à qui peut payer, à qui manque d'argent (il montre le Manchot), au Chef (« Fermez la porte en sortant,
  vous laissez entrer le peuple. »), quand c'est vendu (« Complet. »), à l'acheteur (« Couronnez-vous. Là. Magnifique. »), au déchu.
- Intention `IntentKind.SuiteBuy = 63`. Vue : `HotelV.suite` (`SuiteV` : open, price, share, chief, isChief, canBuy, missing, sold,
  boughtHere, deposedMe, line). Murmures `suite_achat` (acheteur) et `suite_dechu` (déchu).
- Robots : jamais en partie (`FlowBot.SuiteBuyers`). Dans le Sim (SUITE=1) : un loyal chasse un Chef pris à mentir, le possédé prend la
  couronne une fois sur deux quand il a de quoi.

## Le Lecteur (sous-titres seuls)

Déclencheurs ajoutés dans `Audio/voix_off.json` : `chef_explique`, `conclave`, `conclave_reste`, `conclave_tombe`, `chef_trop_lent`,
`coup_d_etat`. `election_3` dit maintenant « Un Chef, pour tout l'étage. »

## Mesures (robots, 600 parties par graine, graines 0, 600, 1200)

| Réglage | La table gagne | Pas par partie |
|---|---|---|
| Ancien Chef (élu tous les 2 ou 3 pas), avec « Déplacer la Porte » | 44 / 50 / 49 % (47,7 %) | 31 |
| Chef par étage + 2 Conclaves | 45 / 47 / 45 % (45,7 %) | 33,5 |
| Idem, robots qui achètent la couronne à 250 | 45 / 46 / 45 % (45,3 %) | 34 |

- 2,9 élections par partie (une par étage), 1,1 Conclave traversé par partie, le Chef y tombe 17 à 20 % des fois.
- Le possédé est Chef au moins une fois dans 60 % des parties ; la table gagne alors 40 à 43 %, contre 48 à 54 % sinon. C'est le prix
  de l'essai : un possédé élu ment tout un étage, si la table ne passe pas par un Conclave. Les robots ne flairent le mensonge que par une
  distance sûre ; de vrais joueurs se méfieront plus tôt.
- Couronnes vendues (robots acheteurs) : 0,13 par partie, surtout aux étages 2 et 3, dont 0,1 au possédé.
- Variables du Sim : CHEF_ETAGE=0 (l'ancien Chef), CONCLAVES=n, SUITE=0/1, SUITE_PRIX, SUITE_PART, SUITE_HUMEUR.

## Écrans à faire (fil prototype)

- Case 18 « Le Conclave » sur la carte (nom, étiquette, dessin d'une petite chapelle avec sa fumée, bulle) ; elle se voit de loin.
- L'élection du Conclave : titre « Le Conclave », `ConclaveRules` en sous-titre, le Chef en place cliquable, bouton « blanc ».
- L'avis « Le Chef de l'étage » au tout début (et une bulle de Salem qui le reprend, au besoin).
- Le minuteur pendant l'annonce (`announceWaiting`, `waitSeconds` = 30), et le lot V de ClickTest : après le temps écoulé, c'est
  maintenant une élection (phase Election, `outgoing` = l'ancien Chef), plus un Chef tiré au sort.
- La porte de la Suite présidentielle au bout du couloir de l'hôtel, la chambre de Napoléon et le bouton « SE COURONNER · 250 », l'avis
  « Coup d'État ».

## « Le Chef tranche », « Je conteste ! », « L'enveloppe » (13 décembre, 23 h, Paris)

Trois idées proposées à Loïc pour mettre plus de « traître contre gentils » sur la carte ; sa réponse : « aller met ça ».
Règles : `Flow/ArcanaGame.Tranche.cs` et `Flow/ArcanaGame.Envelope.cs` ; essais : `TrancheTests`.

- **Le Chef tranche** (`GrandMapRules.ChiefDecides`) : plus de vote de direction. Le Chef de l'étage choisit seul (`MapMove` de lui
  seul ; ceux des autres sont refusés). Les autres parlent, tracent au feutre, et le possédé garde ses coups. Un minuteur de
  `RouteSeconds` = 30 s suit l'annonce (`BallWaitKey` finit par `:route`, `routeWaiting`, `waitSeconds`) ; passé ce temps,
  `BallTimeout` fait élire un autre Chef, sans lui (« n'a pas choisi la direction à temps »).
- **Je conteste !** (`GrandMapRules.Contest`, `IntentKind.Contest` = 64) : une fois par étage pour toute la table, pendant le choix
  de la direction, un joueur qui n'est pas le Chef conteste le nombre qu'il vient de donner. La boule s'affiche pour tous : on lit ce
  qu'elle lui avait montré (une boule troublée par le possédé ne fait donc jamais punir un Chef de bonne foi).
  Menteur : il tombe, élection sans lui (il ne peut pas être réélu tout de suite). Vrai : celui qui a contesté perd `ContestHurt` = 10 PV.
  Vue : `GridV.canContest`, `contestUsed`, `contestHurt`, `contest` (`ContestV` : by, chief, said, ball, lied) ; avis non bloquant
  « Je conteste ! » ; Lecteur `conteste_menteur`, `conteste_vrai`.
- **L'enveloppe** (`GrandMapRules.Envelope`, `IntentKind.Envelope` = 65, a = siège, b = index de 25 / 50 / 100) : au Carole Hotel,
  une enveloppe par joueur et par passage, à trois au moins. Les pièces arrivent tout de suite ; celui qui reçoit l'apprend à
  l'oreille, sans nom. En revenant sur la carte, l'avis « Les enveloppes » dit qui a reçu combien, jamais qui l'a glissée (Lecteur
  `enveloppes`). Vue : `HotelV.envelope` (`EnvelopeV` : open, amounts, canSend, sent, sentTo, sentAmount, received). Les robots
  n'en glissent jamais.
- **Les quatre sabotages remis** (question de Loïc : « il y a toujours les 4 sabotages du traître hein ? ») : avec les trois yeux,
  `FlowOptions.EyesSabotages` garde aussi Gâter, Lâcher un ange majeur, Fausser la Porte et Troubler la boule, chacun pour toute la
  partie (la boule deux fois), en plus de l'Œil qui piège et de « Déplacer la Porte ». Leurs ids dans `GridV.coups` : 10 à 13
  (`ArcanaGame.SabEyesBase`) ; `GridV.sabotagesLeft` (vu de tous) à côté de `sabLeft` (les yeux). La table lit « pour toute la
  partie » après un sabotage, « à cet étage » après un œil (`MapCase.ByEye`).

Mesures (robots, 3 × 600 parties) : avec tout ça, la table gagne 42 à 45 % (avant ce soir : 45,7 %). Les sabotages en plus seuls
la faisaient tomber à 34-38 % ; le Chef qui tranche et « Je conteste ! » la remontent. « Je conteste ! » : environ 2 par partie chez
les robots (une par étage), le Chef y tombe une fois sur trois. ATTENTION : le Chef qui tranche SANS « Je conteste ! » fait tomber la
table à 19-22 % (un possédé Chef emmène la table où il veut) : les deux vont ensemble. Variables du Sim : SABOTAGES=0, TRANCHE=0, CONTESTE=0, FLAIR=n,
ANGES_PV=n.

### Écrans à faire (fil prototype)

- Barre du bas de la carte : quand `chiefDecides`, seul le Chef a les flèches (« Tu choisis la direction »), les autres lisent
  « Le Chef choisit » avec le décompte (`routeWaiting`, `waitSeconds`).
- Bouton « JE CONTESTE ! » quand `canContest` (grisé et barré quand `contestUsed`), puis l'animation : la boule grossit au milieu de
  l'écran et montre `contest.ball` à tous, à côté de `contest.said` ; tampon « MENTEUR » (il tombe) ou « VRAI » (−10 PV à `by`).
- Depuis le 24 décembre : Œil qui piège, 3 sabotages (« Fausser la Porte » est parti), Détourner la table, Déplacer la Porte (Docs/POSSEDE.md).
- Les coups du possédé en mode yeux sont maintenant 6 (Œil qui piège, 4 sabotages, Déplacer la Porte) : la barre en montrait 4.
- Au Carole Hotel : l'enveloppe (choisir un joueur et une somme, un clic pour glisser), le murmure à celui qui reçoit, l'avis
  « Les enveloppes » en revenant sur la carte.

## Film « Coup d'État » (demande de Loïc, 13 décembre, 23 h 16 : « une animation qui annonce qu'il y a un nouveau chef si quelqu'un paye Napoléon »)

- Atelier : `Docs/maquette-vfx/cinematiques/coup.js` (film `coup_d_etat`, option `buyer`), son `son_coup.py` (bruits du jeu).
- Six films de 6,6 s, un par héros acheteur : `StreamingAssets/Cinematiques/coup_d_etat_<rat|crapaud|hibou|serpent|poisson|chien>.mp4`
  (CRF 34 slow, -g 240, AAC 128k ; 1,2 Mo chacun).
- À brancher (fil prototype) : pour toute la table, en revenant sur la carte après une vente de la Suite, juste avant l'avis
  « Coup d'État » (SuiteNews) ; la classe de l'acheteur choisit le film.
- Déroulé : la carte de l'acheteur se pose, paie (pluie d'or, « 250 »), tampon « VENDU », Napoléon joue son geste, la couronne
  quitte l'affiche et se pose sur la carte de l'acheteur (éclat, fanfare, bulletins), un parachute doré « 50 » descend pour le Chef déchu.

## Retours de la bêta 7 (18 décembre, Loïc en jouant)

- « enlève le truc pour contester » : « Je conteste ! » n'est plus dans le jeu (`GrandMapRules.Contest` faux dans `FlowOptions.GrandMap()`).
- « le chef est le seul qui peut voir la boule mais pour se déplacer ça doit rester au vote » : « Le Chef tranche » n'est plus dans le
  jeu (`ChiefDecides` faux) ; le Chef lit la boule et annonce, puis toute la table vote la direction.
- « les conclaves doivent être cachés aux joueurs gentils », puis le 19 décembre « finalement je veux que les conclaves soient
  visibles par tous » : `SeeConclaves` vrai de nouveau, toute la table les voit de loin.
- Les deux règles retirées gardent leurs essais (TrancheTests avec `Tranche()`, lot TC du test au clic avec
  `ArcanaAuthority.OldChiefRules`), pour pouvoir revenir en arrière.

## 19 décembre : Chef à vie, bicorne, Curiosités

Demande de Loïc : la place de Chef vendue par Napoléon vaut pour toute la partie, les cases Conclave deviennent d'autres événements, et l'acheteur porte le bicorne (comme le Fez).

- `SuiteRules.ForLife` (vrai) : l'achat pose `ArcanaGame.ChiefForLife`. Une seule vente de toute la partie, plus d'élection aux étages suivants. Trop lent à la boule, le Chef à vie ne tombe pas : « la boule parle à sa place » (`BallTimeout`, clé `boule_parle`).
- `FlowOptions.GrandMap()` : `Conclaves = 0`, `Curios = 2` par étage. Le code du Conclave reste réglable (essais `ChefTests`).
- Les six Curiosités (`ArcanaGame.Curios.cs`, textes dans `ArcanaContent.cs`) : karaoke, loch, finlande, bug2000, dahu, pilule. Une fois par partie chacune, jamais au tirage ordinaire. La Finlande et la Pilule paient en vérité sur la Porte (`EvOp.DoorTruth`, `DoorTruthOne`) : c'est le seul moyen de confondre un Chef à vie qui ment.
- Vue : `SeatV.bicorne`, `FlowView.bicorne`, `GridV.chiefForLife`, `SuiteV.forLife`, `SuiteV.lifeChief`.
- Dessins : `cards.js` (`bicorne()`, planches `flip_<classe>_bicorne`), `Ui/bicorne.png`, lieux `scenes/<id>.js` (lot R du test au clic).
- Reste : le film « Coup d'État » pose encore une couronne (`coup.js`) ; il faudrait un bicorne.
