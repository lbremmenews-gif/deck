# Les Backrooms (événement rare)

Demande de Loïc du 10 décembre : « je veux un event rare qui est les backroom, trouve une idée originale de malus ou bonus de cet event ».

## La règle, en clair

- **Rare** : à peu près une partie sur quatre, une seule fois par partie. Il prend la place d'un événement de la grande carte, jamais au premier pas.
- **Micros coupés** : c'est le contraire des votes au vocal. Pendant 30 secondes, personne ne parle. Chacun choisit en secret une des trois portes (la porte au néon, la porte entrouverte, la porte SORTIE). Les portes ne sont pas rangées dans le même ordre chez tout le monde : « on prend celle de gauche » ne marche pas.
- **Se retrouver** : ceux qui ont pris la même porte boivent l'eau d'amande. 5 PV par héros derrière cette porte : 10 PV chacun à deux, 15 à trois, 20 à quatre. La vie est rare dans ce jeu, c'est une grosse récompense.
- **Se perdre** : celui qui est seul derrière sa porte ne boit pas, et quelque chose ressort avec lui. Il a **Déjà-vu** pendant 3 combats : tout lui arrive deux fois.
  - La première carte qu'il joue à chaque tour est jouée deux fois.
  - Le premier coup d'ange qu'il reçoit à chaque tour, il le reçoit deux fois.
  - C'est donc un bonus ou un malus selon ce qu'il joue en premier : une Armure en premier pare les deux coups, une grosse attaque en premier frappe double mais il encaisse double.
- **Le possédé** : il peut s'écarter exprès (la table boit moins). Ou retrouver les autres en ayant tout bu avant eux, pour 1 Dîme : les bouteilles de son groupe sont vides. Ceux qui étaient avec lui savent alors qu'il est parmi eux, sauf que les bouteilles sont parfois vides toutes seules (12 % du temps) : ce n'est pas une preuve.
- Tout le monde lit le même compte rendu : qui a retrouvé qui, qui s'est perdu. Seul « qui a bu » reste caché.

## Pour le code

- Règles : `Catalog.Events["backrooms"]` (`VoteEvent.Doors`, `Silence`), `ArcanaRun.ResolveDoors`, `ArcanaRun.BackroomsDue`, `HeroLoadout.DejaVu`, `HeroUnit.DejaVu`. Réglages dans `Balance` : `BackroomsPercent` 25, `BackroomsWaterPerHero` 5, `BackroomsDejaVuFights` 3, `BackroomsMishapPercent` 12.
- Vue : `EventV.doors`, `silence`, `spoilLabel` ; les options arrivent dans l'ordre propre à chaque siège (se fier à `OptionV.index`) ; `SeatV.dejaVu` ; état `deja_vu` sur le héros en combat ; un événement `backrooms` par siège à la sortie (`card` = porte, `amount` = PV rendus, -1 s'il s'est perdu), pas encore animé à l'écran.
- Écran Unity, depuis le retour de Loïc du 10 décembre (« tout l'espace sur l'écran doit faire penser aux backrooms ») : `CombatScreen.Screens.cs`, `DrawBackrooms`. Tout l'écran est la pièce jaune (`Resources/Decors/backrooms_piece.png`), le texte et la règle sont sur une feuille scotchée au mur, et les réponses sont les trois portes à cliquer (`Resources/Ui/porte_neon.png`, `porte_entrouverte.png`, `porte_sortie.png`), dans l'ordre propre à chaque joueur. Un voile passe par à-coups (le néon grésille) ; ni bougie, ni poussière, ni page qui tourne. Images : `node Docs/maquette-vfx/backrooms.js <Ui> <Decors> [maquette.png]`. Maquette : `ArtDirection/backrooms/ecran-backrooms-maquette.png`. Si le décor manque, l'écran ordinaire (le livre) reprend.
- Avant ce retour : écran d'événement ordinaire, ruban « MICROS COUPÉS » avec compte à rebours, bouton discret du possédé, carte `Resources/CardArt/evt_backrooms.png`, pastille `Resources/Ui/etat_deja_vu.png`. Essai au clic : `-lots B` (captures `ArtDirection/backrooms/unity_backrooms_*.png`). Pas encore vu sur le PC.
- Pour le voir tout de suite : `Game.ForceEvent("backrooms")`.
- Tests : `Rules.Tests/BackroomsTests.cs`. Mesure : `BACKROOMS=1` ou `0` devant `cartejeu 600` (robots qui choisissent au hasard : la table gagne 55 à 59 % avec, 57 à 58 % sans).
- Pas de voix du Lecteur, exprès : on est tombé hors du Livre.

## Le néon cassé et l'œil (retours de Loïc, 10 décembre après-midi)

- Le tube au-dessus de « La porte au néon » est cassé : un fil a lâché, il pend de travers. Il tient 2 s, clignote, reste mort près de 2 s
  (la pièce s'assombrit un peu), puis repart en deux étincelles. Bruit `neon` : un claquement sec quand il lâche, plus grave quand il repart.
  Horloge : `CombatScreen.BackroomNeon` (boucle de 7 s). Images `Resources/Ui/neon_casse_allume`, `neon_casse_eteint`, `neon_etincelle`.
- L'œil dans le noir de « La porte entrouverte » cligne, puis se ferme lentement, s'éteint près de 3 s et revient. Bruit `paupiere`, tout bas.
  Horloge : `CombatScreen.BackroomEye` (boucle de 11 s). Images `Resources/Ui/oeil_porte_ouvert`, `oeil_porte_mi`, `oeil_porte_ferme`.
- Les mêmes horloges sont dans `Docs/maquette-vfx/backrooms.js`, qui sait aussi rendre un film de la maquette (5e argument : un dossier d'images).
- Retours du PC corrigés dans le même lot : bouton du possédé au bas de la feuille (1310, 946), phrase du bas raccourcie, plus de rayons sous
  le premier néon du plafond (colonne des PV), textes des portes plus gros et plus foncés, le lot B vote siège par siège
  (`Submit` parle toujours pour le siège affiché).
- 11 décembre au soir : la pièce et les portes repeintes avec `peinture.js` (nappes de lumière sous les néons, humidité, chambranles, une ouverture à droite sur la même pièce à perte de vue). Mêmes tailles, mêmes places ; le décor est maintenant `backrooms_piece.jpg`.
- 22 décembre : la feuille du texte passe en haut et les trois portes au centre de l'écran, plus grandes (voir SCENES.md, « Les choix au centre »).
