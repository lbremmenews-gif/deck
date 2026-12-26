# Le Diable de la chambre 145 (au Carole Hotel)

Demande de Loïc du 12 décembre (23 h 12, ses mots) : « je veux rajouter dans le Carole Hotel un personnage qui, en échange d'une grosse
somme d'argent, permet de devenir traître à la place du traître ; il faut aussi que l'argent que chaque joueur a soit caché des autres.
Je vois bien le diable, qui sort d'une des portes en faisant un genre de "pssst…", et qui demande une grosse somme pour devenir traître.
Un moyen d'avoir cet argent, c'est de jouer à la machine à sous. »
Puis (23 h 49) : « il faut une animation pour la vente du diable pour celui qui devient traître, et une animation qui explique à tous que
quelqu'un a pactisé avec le diable pour devenir traître à la place du traître ».

## La règle, en clair

- **Où** : dans le hall de chaque Carole Hotel, sur le mur à gauche du couloir « CHAMBRES 101 À 144 », une porte de trop : la **145**.
  Elle est entrouverte, une lueur rouge en sort ; un bouc noir passe la tête, une main fait « viens », une bulle dit « Pssst… ».
  Elle n'est là que s'il y a un possédé, au moins trois joueurs, à **tous les étages, le dernier compris** (demande de Loïc du 18 décembre ; avant : pas au dernier étage).
  Toute la table voit la même porte : sa présence ne dit rien. Qui l'ouvre le fait pour lui seul.
- **Ce qu'il vend** : la place du possédé, **250 pièces** (une grosse somme : il faut économiser, ou toucher la cagnotte du Manchot,
  qui vaut exactement 250 pièces depuis le 13 décembre ; voir `Docs/MANCHOT.md`).
- **Qui peut signer** : tout joueur qui n'est pas le possédé et qui a les pièces. **Un seul contrat par passage à l'hôtel.**
  Signer demande deux clics (le premier dit « VRAIMENT ? CLIQUE ENCORE »).
- **Celui qui signe** devient le possédé : Melchisédech entre en lui avec tout ce qu'il portait (la Dîme, les sabotages et la boule
  qui restent, le lézard du Manchot, le Règne, les Sceaux). Il voit toute la carte. Une odeur de soufre lui reste : deux miettes pour
  la Pesée de la Taupe. Il voit son pacte en film, puis la cinématique de la possession et son rôle.
- **L'ancien possédé** est délivré : il garde son deck, ses reliques, ses fioles, et trouve sous sa porte sa part du marché,
  **50 pièces**. Il l'apprend tout de suite, à l'oreille. Il se souvient de tout (la carte comprise) : à lui de le dire, si on le croit.
- **La Porte de l'étage change de place** (demande de Loïc du 13 décembre, 9 h 59 : « quand quelqu'un achète la place du traître, la place
  de la porte change d'emplacement ») : en quittant l'hôtel, avec l'avis, elle part à 3 cases au moins de sa place, sur une case que la table
  n'a pas encore vue, à un pas près à la même distance de la table qu'avant (la table ne perd ni ne gagne de chemin). Ce que l'ancien
  possédé savait d'elle ne vaut plus rien ; les annonces d'avant non plus : on élit aussitôt un nouveau Chef. Le nouveau possédé voit
  sa nouvelle place.
- **La table** l'apprend en quittant l'hôtel : le film du pacte pour tous (une ombre qui passe d'un animal à l'autre signe ; le fil
  de Melchisédech quitte une autre ombre, qui reçoit une bourse), puis l'avis « Le pacte », le même pour tous, dans la chambre du Diable
  (le contrat signé au mur), avec la ligne de la Porte. **Jamais qui a signé, ni qui a été délivré** : chacun des deux le lit en plus,
  pour lui seul. La jauge de Dîme et le compte des sabotages ne bougent pas.
- **Le possédé** qui ouvre la porte ne peut rien signer : le Diable le reconnaît, et lui dit que sa place est à vendre.
- **Un loyal** qui veut signer après un contrat déjà signé à ce passage est éconduit (« Pas ce soir. Ma plume fume encore. ») ; lui
  seul l'apprend, et seulement s'il a essayé.
- **La bourse est secrète** : chacun ne voit que ses pièces (`FlowView.gold`, jamais dans `SeatV`) ; le Manchot ne dit plus qui gagne
  des pièces (voir `Docs/MANCHOT.md`).
- **Fin de partie** : une distinction « LA CHAMBRE 145 » dit qui a acheté sa place, et celle de qui (la partie est finie, tout se dit).
- **Robots** : ils ne signent jamais en vraie partie (seulement dans le Sim, pour mesurer).

## Équilibre (robots, cartejeu 600)

Avec les robots acheteurs du Sim : 0,12 à 0,14 contrat par partie, table à 45 / 47 % (45 / 48 % sans le Diable) : l'effet sur l'issue est
négligeable. C'est un outil de bluff, pas un raccourci. Sim : `DIABLE=0` coupe le Diable.

La Porte qui bouge (13 décembre, `DIABLE=1`, 600 parties) : la table gagne 62 % des parties avec un pacte contre 70 % quand la Porte reste
en place (75 parties chacune : à prendre avec prudence), 48 % contre 49 % sur l'ensemble. Sim : `DIABLE_PORTE=0` la laisse en place.

## Pour le code

- Règles : `Prototype/Rules/Flow/ArcanaGame.Devil.cs` (`DevilRules` : prix, part, miettes, dernier étage, `MovesDoor` ; `DevilV` : la vue ;
  `PactFilm` / `PactSignFilm` : les lignes des films ; `PactLines` et `PactDoorLine` : l'avis). La Porte qui part : `GrandMap.PactDoor`
  (`GrandMapRules.PactAway` = 3). Intention `DevilSign = 62` (`FlowDefs.cs`), vue `HotelV.devil`.
  Branché dans `ArcanaGame.cs` (`StartHotel` → `DevilVisit`, intention, `FillDevil`, `AfterHotel` → `DevilAnnounce`, distinctions).
  `ArcanaRun.Sales` compte les ventes. Essais : `Prototype/Rules.Tests/DevilTests.cs` (et `SlotTests.cs` pour la bourse secrète).
  Copie à l'identique dans `Unity/Assets/_Project/Scripts/Rules`.
- Écran Unity : `Unity/Assets/_Project/Scripts/UI/CombatScreen.Devil.cs`. `_hotelView` 4 = la chambre (`CombatScreen.HotelV2.cs`).
  - Hall (`DevilHall`, appelé avant les cartes des héros, qui passent devant) : pièces découpées à leur place d'écran :
    porte (126, 300, 220 × 345), lueur (110, 270, 400 × 400), tête (236, 300, 200 × 250, pivot au cou), paupières (même boîte),
    main (290, 410, 150 × 130, deux images : index dressé / replié), bulle (396, 268, 228 × 170, « Pssst… » écrit par l'écran).
    La zone à cliquer couvre la porte et la tête. Libres : la colonne des PV (y < 270), l'applique (x < 112), la plaque du couloir.
  - Chambre (`DrawDevil`) : décor `Resources/Decors/diable_chambre.png`, l'ampoule qui se balance, la carte du Diable (`flip_diable`,
    `Resources/CardFlips`), sa réplique (`DevilV.line`), le contrat au mur (tringle en (1300, 250), le prix écrit par l'écran à côté de
    la pile de pièces), ce que ça fait en clair, le bouton, le ruban « CHAMBRE 145 » et la languette du retour. Échap : retour au hall.
  - Lignes privées « diable » (`diable_vendu`, `diable_econduit`) : à l'oreille (`DevilLines`). Bulle de Salem `diable_hall`.
  - L'avis « Le pacte » se lit dans la chambre du Diable : lieu `lieu_pacte` (`CombatScreen.MapScenes.cs`), écrit à la main dans
    `Resources/Scenes/scene_lieu_pacte.json` (décor `diable_chambre_avis` : la chambre, un parchemin pendu au mur au-dessus du lutrin où
    s'écrit le compte rendu ; le contrat signé au mur à gauche, l'ampoule qui se balance). Le Conseil relit le même avis dans ce lieu.
    Quatre phrases courtes pour tous ; ce que seul l'acheteur ou l'ancien possédé doit lire tient sur sa feuille à lui, « POUR TOI SEUL ».
  - Films : `GreyboxUI.Films.cs` (`PactFilm`) : `film_pacte_signe` (privée, cible = l'acheteur) → `pacte_signe_<classe>` ; `film_pacte`
    (publique) → `pacte_<tablée>` ; la cinématique de la possession de l'acheteur attend la fin de son film. Noms : `FilmNames.Pacte`,
    `FilmNames.PacteSigne` (`FilmPlayer.cs`).
- Dessins : la carte « LE DIABLE » (arcane CXLV, un bouc noir en veste d'intérieur verte, contrat et plume) dans
  `Docs/maquette-vfx/cards.js` ; planche `node flipbooks.js <dossier> only=diable`. Les pièces de l'écran sont tirées des dessins des
  films : `Docs/maquette-vfx/cinematiques/pacte_pieces.js`, exportées par `node rendu.js pieces diable <Resources/Decors> <Resources/Ui>`
  (un `.meta` déjà là est gardé ; sans dossiers : un aperçu dans `out/pieces_diable/`).
- Films : `Docs/maquette-vfx/cinematiques/pacte.js` (`pacte_signe` 8,8 s, `pacte` 10,9 s), son `son_pacte.py`, lot :
  `python3 lot.py pacte` (15 tablées) et `python3 lot.py pacte_signe` (6 héros), puis `python3 vers_jeu.py`. Encodés comme les autres
  films allégés : `CRF=37 PRESET=slower` (x264, tune animation, -g 240, high 4.1).
- Bruits : `Audio/outils/bruitages_diable.py` (diable_pssst, diable_porte, diable_rire, diable_plume), tirés des sons des films.
- Test au clic : lot DI (`-deck-click-lots DI`) : la porte dans le hall, la bulle de Salem, la chambre, « vraiment ? », la signature,
  l'argent qui change de main, l'ancien possédé délivré, l'avis « Le pacte » qui ne nomme personne, dans la chambre 145, la Porte
  déplacée (vue du seul nouveau possédé). Captures `ArtDirection/diable/`.
