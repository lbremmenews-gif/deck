# La prison de Guantanamen (événement de la carte, à l'essai)

Demande de Loïc du 24 décembre : « un nouvel événement, c'est un test, je ne sais pas si je vais le garder, qui soit la prison […] les joueurs
doivent décider qui mettre en prison et que ce joueur est bloqué jusqu'à qu'on change d'étage […] ou jusqu'à qu'on aille chercher la clé qui est
à un autre endroit de la carte. En échange de ça, les joueurs qui ne sont pas dans la prison obtiennent 2 améliorations de cartes et
2 reliques », puis « il est possible de choisir de ne mettre personne en prison ».

**Pour le couper** : enlever `Prison = true` de `FlowOptions.GrandMap()` (`Rules/Flow/FlowDefs.cs`, dans `Prototype` et dans `Unity`). Rien d'autre
ne change dans la partie.

## La règle

- Un mystère de la carte sur deux est la prison, une fois par partie au plus.
- La table vote un nom, ou « Refuser » : personne n'entre, personne ne gagne rien. À égalité, le Chef tranche.
- Chacun des autres reçoit 2 reliques ordinaires et 2 cartes améliorées.
- La clé se pose sur la carte, à 3 à 5 pas, au vu de tous (`CaseKind.Cle`). Y entrer libère le prisonnier. Il sort aussi à l'étage suivant, devant
  Melchisédech, et si le possédé se révèle.

## Choix de Claude (Loïc n'a pas dit comment le joueur est « bloqué »)

- Le prisonnier n'est pas spectateur. Il vote, il parle, il gagne ses cartes d'après combat ; mais en combat il joue depuis sa cellule, avec un petit
  jeu de prison : Assiette Volante (1 énergie, 6 dégâts), Concert de Barreaux (1 énergie, tous les alliés gagnent 3 Armure), Le Parloir
  (0 énergie, un allié gagne 1 énergie).
- Rien ne l'atteint, ni ange ni allié. Il ne compte pas pour tenir le combat : si les autres tombent, c'est perdu.
- Son jeu, ses reliques et ses fioles l'attendent dehors, intacts.
- Un possédé en prison n'ouvre aucun œil en combat et ne peut pas se révéler. Ses sabotages de la carte restent.

Robots, 2 séries de 500 parties : le combat final est atteint dans 23 à 24 % des parties sans la prison, 27 à 32 % avec ; la table gagne
2 à 3 % des parties dans tous les cas. Une partie sur deux environ a un prisonnier ; il se bat en cellule 1 fois si la table va à la clé,
4 à 5 fois si elle attend l'étage suivant.

## Ce qu'on voit en combat

Demande de Loïc du 24 décembre, 11 h 49 : « ça serait bien qu'en combat, on voit que la personne soit emprisonnée, qu'il y a un truc qui le
montre ». Toute la table le voit, sur le même héros :

- sa carte change : pyjama rayé, mur de pierre, lucarne, jours comptés à la craie, boulet au pied (six dessins animés, un par héros, à la place
  de son costume du moment) ;
- une cage de fer autour de la carte, un cadenas et sa chaîne, une pancarte rouge « EN PRISON ». La carte bouge derrière les barreaux ; les
  barreaux évitent toujours les yeux et le nom ;
- au début du combat, la cage lui tombe dessus (choc et bruit de ferraille) ; quand il joue une carte, les barreaux et le cadenas tremblent ;
- en haut à gauche (combat) et dans la rangée des joueurs (carte), son portrait est derrière des barreaux.

La pastille « En prison », sous la carte, et le survol de la pancarte rappellent la règle. Chez le prisonnier, elle est aussi écrite sous sa
pastille au premier tour, jusqu'à sa première carte : « Rien ne t'atteint. Ton jeu t'attend dehors. » (Avant : un bandeau au-dessus de sa main,
qu'une carte levée cachait.)

## Pour le code

- Règles : `Rules/Flow/ArcanaGame.Prison.cs` (le vote, l'entrée, la clé, les robots, `PrisonOdds`), `Rules/Arcana/ArcanaPrison.cs` (le jeu de la
  cellule, les reliques), `HeroUnit.Cell` (`AliveHeroes` ne le compte pas), `GrandMap.PlaceCle` / `DropCle`. Vues : `SeatV.prison`, `HeroV.cell`.
- Écran : `UI/CombatScreen.Prison.cs` (la cage, sa chute, ses secousses, la pancarte, les barreaux des portraits, le mot du premier tour) ;
  la place des barreaux de chaque héros est dans `CageBarsAt` ; le vote, le refus et la clé sont des lieux
  (`CombatScreen.MapScenes.cs`, `scene_lieu_prison`, `scene_lieu_cle`) ; l'entrée est un avis en vignettes, suivi des cartes améliorées.
- Dessins (`Docs/maquette-vfx`) : `scenes/lieu_prison.js`, `scenes/lieu_cle.js`, les trois cartes dans `cardart.js` ; `case_cle`,
  `prison_cage`, `prison_barre`, `prison_cadenas`, `prison_pancarte` et `prison_grille` dans `etats.js` (vers `Resources/Ui`) ; les six héros en
  cellule sont les `<classe>_prison` de `cards.js`, posés dans `Resources/CardFlips/flip_<classe>_prison.png` (`node flipbooks.js <dossier>
  only=rat_prison,…`, puis une palette de 128 couleurs sans tramage ; `outils/boucles.js` vérifie les boucles).
- Essais : `Rules.Tests/PrisonTests.cs`. Test au clic : `-deck-click-lots PRI`, captures `ArtDirection/prison/unity_prison_*.png` ; les autres
  lots n'ont jamais la prison (`PrisonOdds` à 0), leurs graines n'ont pas changé.
- Mesure : `Prototype/Sim`, `cartejeu 500` écrit une ligne sur la prison ; `PRISON=0` la coupe.
