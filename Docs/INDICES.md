# Melchisedec : les indices

Demande de Loïc (7 décembre 2026) : « il n'y a pas assez de moyens de trouver qui est le traître. Il faudrait des mini-jeux qui donnent des indices, un peu comme dans le Loup-Garou de Thiercelieux : chaque joueur peut avoir des indices sur qui est le méchant et en débattre au moment du vote. » Et : « des choses qui font qu'on peut essayer de deviner si quelqu'un a œuvré pour le bien commun ou au contraire essayé de faire couler le groupe. »

Ce document décrit ce qui a été ajouté. Le code est dans `Prototype/Rules/Flow/ArcanaGame.Clues.cs`, les tests dans `Prototype/Rules.Tests/CluesTests.cs`, la démo dans `Docs/demo/indices.js`.

## 1. En une minute

- Tout ce que chacun fait de sale laisse des **miettes** devant sa porte, sans que personne le voie.
- Sur le chemin et à chaque nuit au Carole Hotel, la table joue une **épreuve** (un mini-jeu). On y voit qui donne et qui garde, et on y gagne des **bons**.
- Chaque nuit au Carole Hotel entre deux chapitres, c'est **la Veillée** : chacun pose une question à la Taupe (et une de plus par bon). Elle répond par une **fiche**, glissée sous la porte, que lui seul lit. Le possédé, lui, fait un mauvais tour.
- Au matin, **le registre de la Taupe** est affiché pour tous : ce que chacun a fait, combien de miettes dans l'hôtel, le palier le plus propre.
- **Il n'y a qu'un tribunal par partie, à la moitié du chemin** (après le troisième chapitre sur six ; demande de Loïc du 7 décembre). Avant le vote, chacun pose une fiche sur la table : **les dépositions**. La sienne, ou une qu'il a écrite. On les retourne ensemble, puis on débat et on vote.

- Après le tribunal, les indices continuent : les Veillées se tiennent toujours, les fiches s'ajoutent au carnet, et elles servent aux **votes du chemin** (à qui confier le Tour de Garde, le Marteau, le Fez, qui envoyer au Garde-Manger).

Rien ne désigne le possédé d'un coup. Une fiche ne parle jamais d'un seul joueur, elle peut avoir été retouchée, et celui qui la montre peut l'avoir écrite.

## 2. Les miettes

« Il a mangé » : le possédé laisse des miettes. Les autres aussi, quand ils jouent mal ou pour eux.

| Geste | Miettes | Qui |
|---|---|---|
| Lancer une Voix | 1 (2 au plus par combat) | le possédé |
| Acheter à la Dîme | 1 | le possédé |
| Glisser un bulletin en trop | 1 | le possédé |
| Jouer une carte louche | 1 (une fois par combat) | tout le monde |
| Prendre une carte louche (souvenir ou comptoir) | 1 | tout le monde |
| Finir son tour avec de l'énergie non dépensée | 1 (2 au plus par combat) | tout le monde |
| Tomber au combat | 1 | tout le monde |
| Être celui qui a le moins apporté au combat (dégâts, armure et soins donnés) | 1 | tout le monde |
| Ne rien mettre au Tronc | 1 | tout le monde |
| Lâcher la Corde | 2 | tout le monde |
| Poser une Cendre alors qu'on avait un Pain (les deux envoyés) | 2 | tout le monde |
| Glisser une malédiction à un allié (Passe-Passe) | 1 (une fois par combat) | tout le monde |
| Recevoir les miettes semées par le possédé | 3 | sa victime |

Les miettes ne sont jamais affichées. Elles repartent de zéro après chaque nuit au Carole (les fiches, elles, restent dans le carnet). Plus le possédé sabote, plus il en laisse : c'est le prix de ses coups. S'il ne fait rien, il est propre, mais il n'a rien fait.

Mesuré avec des robots : à la Veillée, le possédé a en moyenne 4 miettes et un loyal 1,5 (partie courte). Le possédé est le plus sale de la table six nuits sur dix. Les quatre autres nuits, c'est un innocent.

## 3. Les épreuves

Une épreuve à chaque nuit au Carole entre deux chapitres, et un « mystère » du chemin sur trois (jamais à la place du Fez tant qu'il n'est pas sorti). Les micros sont ouverts. Elles tournent : on ne rejoue pas la même deux fois de suite.

### Le Tronc

Un tronc d'église vissé au mur. Chacun y glisse en secret de 0 à 3 pains, à 5 pièces le pain.

- S'il y a assez de pains (6 à quatre joueurs), toute la table récupère 12 PV et le plus généreux gagne un bon.
- Sinon, tout est perdu et la Dîme monte d'un cran.
- La table ne lit que le total. Mais **chacun a vu la patte de son voisin de gauche**, et de lui seul. Il reçoit une fiche « Le Témoin » : « Au Tronc, le Hibou a glissé 2 pains. » Il peut la montrer, se taire, ou mentir.

Ce que ça fait : trois loyaux qui mettent 2 pains suffisent. Un radin fait tout rater, et il n'est pas forcément possédé. Le possédé peut mettre 3 pains pour passer pour un saint et rafler le bon.

### La Corde

Un puits, un sac au fond. La table désigne à patte levée deux joueurs, qui descendent encordés. Au fond, chacun choisit en secret.

- **Les deux tiennent** : 12 pièces pour chacun à la table, un bon pour chacun des deux.
- **Un seul lâche** : il garde le sac (25 pièces). La corde brûle les deux (6 PV chacun, pour que les PV ne désignent personne). La table lit seulement « la corde a lâché d'un côté ».
- **Les deux lâchent** : 6 PV chacun, rien pour personne, la Dîme monte.

Ce que ça fait : celui qui a tenu sait que l'autre a lâché. Il ne peut pas le prouver. Et l'autre a peut-être lâché par simple gourmandise.

### Les deux envoyés : Le Garde-Manger, La Consigne, L'Établi

Idée de Loïc (7 décembre, 20 h 38) : un événement où deux joueurs font un choix qui aide toute l'équipe (or, cartes d'une autre classe…) ou la pénalise (cartes inutiles ou nocives dans les decks), pour donner des idées sur qui est le traître.

La table désigne à patte levée deux envoyés. Chacun tire **deux jetons** d'un sac, sans les montrer : Pain ou Cendre (4 chances sur 10 que ce soit une Cendre). Il en pose un. La table voit les deux jetons posés, pas qui a posé lequel.

| Variante | Chaque Pain posé | Chaque Cendre posée |
|---|---|---|
| **Le Garde-Manger** | 15 pièces pour chacun | un Membre fantôme (carte qui ne sert à rien) dans chaque deck |
| **La Consigne** | une carte d'une autre classe pour chacun | un Stigmate (2 PV perdus s'il reste en main) dans chaque deck |
| **L'Établi** | une carte améliorée pour chacun | un Stigmate dans chaque deck |

Ce que ça fait : un loyal pose un Pain dès qu'il en a un. Mais une fois sur six environ, il ne tire que des Cendres et n'a pas le choix. Une Cendre sur la table ne prouve donc rien : « je n'avais que ça » est toujours possible, et le possédé le dira aussi. Poser une Cendre alors qu'on avait un Pain laisse 2 miettes ; une Cendre forcée n'en laisse pas, ce qui permet à une Pesée, la nuit suivante, de donner raison ou tort à celui qui se défend.

Ces événements sortent deux fois plus souvent que les autres épreuves.

### La Question de la Taupe

La Taupe pose une question sur ce qui s'est passé depuis la dernière nuit au Carole : qui a frappé le plus fort, qui a le plus donné aux autres, qui a laissé le plus d'énergie sur la table, qui a pris le plus de coups. Chacun écrit un nom. Ceux qui ont juste gagnent un bon, et la réponse est lue à tout le monde avec les chiffres.

Ce que ça fait : il faut regarder jouer les autres. Et la réponse met sur la table un fait que tout le monde peut commenter.

## 4. La Veillée

La nuit au Carole Hotel, entre deux chapitres, qu'il y ait tribunal au matin ou non. Chacun, en secret :

- **La Pesée** (une par nuit, gratuite) : choisis deux joueurs. La Taupe te dit lequel des deux a laissé le plus de miettes, ou « autant ».
- **Le Flair** (un par bon) : choisis deux autres joueurs. La Taupe te dit si l'un des deux sent le pain, sans dire lequel. C'est le Renard de Thiercelieux. (À trois joueurs, on peut se compter dans la paire.)

**Le tour du possédé.** Il a le même écran que les autres, plus un tour par nuit (et un de plus par bon, s'il renonce au Flair) :

- **Semer** : 3 miettes devant la porte d'un autre.
- **S'essuyer** : la moitié de ses miettes disparaît.
- **Retoucher** : cette nuit, les fiches d'un joueur diront le contraire de la vérité. Ce joueur ne le sait pas. Mais au matin, toute la table lit « il y a de l'encre fraîche sur une fiche ».

Un bon vaut donc pour tout le monde : une question de plus pour un loyal, un tour de plus pour le possédé. Les bons sont publics. Les questions posées ne le sont pas.

## 5. Le registre de la Taupe

Au matin, affiché pour tous :

- une ligne par joueur : dégâts, armure et soins donnés aux autres, énergie laissée, cartes louches jouées ;
- le nombre total de miettes balayées dans l'hôtel (jamais par joueur) ;
- le palier le plus propre, s'il y en a un seul (un possédé très discret peut l'être) ;
- s'il y a de l'encre fraîche.

## 6. Les dépositions et le tribunal

Un seul tribunal par partie : au Carole Hotel du milieu du chemin (après le troisième chapitre sur six ; en partie courte, à l'unique halte). Tout ce qui précède y mène : trois nuits de fiches en partie longue. Celui qui est possédé en sortant de ce tribunal le reste jusqu'au combat final. Si le possédé est délivré, les carnets sont brûlés (ils parlaient de l'ancien) et les Veillées suivantes renseignent sur le nouveau, pour les votes du chemin.

Le tribunal se joue en deux temps.

1. **Les dépositions.** Chacun pose une fiche face cachée : une des siennes, telle quelle, ou une fiche qu'il écrit (genre, joueurs, réponse), ou rien. Quand tout le monde a posé, on les retourne ensemble. Une fausse fiche a exactement la même tête qu'une vraie.
2. **Le vote**, comme avant : un nom en secret, 3 voix pour condamner.

Si le possédé est délivré, les fiches parlaient de lui : elles sont brûlées. Le nouveau possédé repart sans rien contre lui.

## 7. Ce que les robots en disent

`dotnet run -c Release --project Prototype/Sim -- indices 400` (mesure du 8 décembre, un seul tribunal, cartes refondues et deux envoyés compris)

| | Sans indices | Avec |
|---|---|---|
| Le tribunal démasque le possédé (partie courte) | 2 % | 18 % |
| Le tribunal démasque le possédé (six chapitres) | 0 % | 29 % |
| Le tribunal condamne un innocent | 3 à 7 % | 9 à 19 % |
| La table gagne (partie courte) | 58 % | 58 % |
| La table gagne (six chapitres) | 66 % | 71 % |

Les robots ne se parlent pas : ils ne s'accordent que par les dépositions, et le robot possédé dépose une fausse fiche trois fois sur quatre. En partie longue, trois nuits de fiches avant l'unique tribunal : il trouve le possédé près d'une fois sur trois, et se trompe trois fois moins. Avec un seul tribunal, le possédé touche moins de Dîme sur les innocents condamnés : la partie longue penche maintenant vers la table (71 %), à rééquilibrer côté combat final (fil combat prévenu).

## 8. Pour brancher le jeu (fil Unity)

Tout passe par `FlowView` et `FlowIntent`, comme le reste. `FlowOptions.Clues` (vrai par défaut) allume le tout ; faux, la partie se joue comme avant.

- **Phases nouvelles** : `FlowPhase.Trial` (7) et `FlowPhase.Vigil` (8). Ordre au Carole entre deux chapitres : Hôtel, Épreuve, Veillée, Tribunal (dépositions puis vote). Un « mystère » du chemin peut aussi ouvrir une épreuve (`FlowOptions.TrialOdds`).
- **Épreuve** : `view.trial` (`id` = tronc, corde, question, garde_manger, consigne, etabli ; `tiles` = les deux jetons d'un envoyé ; `title`, `text`, `stage`, `options`, `iAct`, `myPick`, `maxPick`, `witnessOf`, `roped`). Geste : `IntentKind.TrialAct` avec `a`. Le compte rendu arrive dans `view.notice`. `view.voiceChat` est vrai.
- **Veillée** : `view.vigil` (`peseesLeft`, `flairsLeft`, `flairSelf`, `asks`, `ready` ; pour le possédé seulement `tricks`, `tricksLeft`, `myTricks`). Gestes : `VigilAsk` (a = 0 Pesée ou 1 Flair, b et c = les deux joueurs), `VigilTrick` (a = 0 semer, 1 s'essuyer, 2 retoucher ; b = joueur), `VigilReady`.
- **Carnet** : `view.fiches` (les miennes, privées), aussi annoncées par une ligne de journal privée de kind « fiche » (key fiche_pesee, fiche_flair, fiche_temoin).
- **Registre** : `view.register` (`rows`, `crumbs`, `cleanest`, `retouched`, `lines`).
- **Bons** : `view.seats[i].bons`, publics.
- **Tribunal** : `view.tribunal.stage` (0 dépositions, 1 vote), `deposed`, `depositions`. Geste : `IntentKind.Depose` (a = -1 rien ; a ≥ 0 la fiche n° a de mon carnet ; a = -2 une fiche écrite, `pts` = genre, joueur, joueur, réponse).
- **Voix off et sons** (clés nouvelles) : epreuve_tronc, epreuve_corde, epreuve_question, veillee, depositions.
- **Robots** : `FlowBot` sait jouer toutes ces phases.
- **Pour les captures** : `game.ForceTrial("tronc", true)` lance une épreuve, suivie de la Veillée et du tribunal. Réglage : `FlowOptions.SingleTribunal` (vrai par défaut ; faux = l'ancien rythme, un tribunal à chaque halte entre deux chapitres).
