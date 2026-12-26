# La Fête foraine du Diable

Demandes de Loïc du 19 décembre. Une case de l'étage 2, dans le coin le plus loin de la Porte. Le Diable (celui de la chambre 145) tient la fête ; la Taupe tient la caisse.

## La règle (Rules/Flow/ArcanaGame.Fair.cs)

- Cinq stands, joués à la première personne, chacun sur son écran : le Tir aux Yeux (carabine), la Queue du Diable (adresse), Tape-Diablotins (rapidité), le Train fantôme (mémoire), le Palais des Glaces (observation).
- L'écran rend un score de 0 à 100. 30 = bronze (1 dent), 60 = argent (2), 85 = or (3). Un essai offert par stand ; rejouer coûte 20 pièces, 2 fois au plus.
- La Bouche : 1 dent = 15 pièces, 3 = une fiole, 5 = une carte rare améliorée, 8 = une relique. Les dents restantes sont rachetées en partant.
- Le Gros Lot : 8 dents par joueur, gagnées ensemble : une carte Légendaire pour chacun.
- Le Champion du festival : le plus haut total des cinq stands. Quand tout le monde est à la sortie, il choisit : 250 pièces, ou l'anneau de commandement du Diable.
- L'anneau : son porteur l'allume sur la grande carte, une fois. Pendant 5 déplacements, il choisit seul la route, sans vote (IntentKind.Ring ; GridV.ringHolder, ringLeft, canRing).

## L'écran (Unity)

- UI/CombatScreen.Fair.cs : l'allée, les fiches, la Bouche, l'ardoise, le Champion, l'anneau sur la carte. UI/CombatScreen.FairGames.cs : les cinq jeux et la vue du héros (pattes, museau, coiffe, paupières).
- Dessins : Docs/maquette-vfx/foire.js, peints avec les outils du Carole Hotel (lieux.js, peinture.js). Export : `node Docs/maquette-vfx/foirekit.js <Resources/Decors> <Resources/Ui>`. Aperçus : `node Docs/maquette-vfx/foireshot.js <dossier>`.
- Bruits et valse : Audio/outils/bruitages_foire.py.
- Test au clic : lot FO (`-deck-click-lots FO`), captures ArtDirection/foire/unity_foire_*.png.
- Aucun éclair blanc plein écran.

## Vingt stands, quatre par fête (demande de Loïc du 20 décembre)

« Je veux qu'il y en ait une vingtaine et qu'à chaque fois, ce soit 4 tirés au sort. »

- Catalogue : `FairRules.Ids` (20). À chaque fête, `FairDraw()` tire `PerFair = 4` stands différents avec son propre tirage
  (graine de la partie + numéro de la visite) : le reste de la partie ne change pas. `Fixed` force les portes (essais, test au clic).
  La vue donne `ids` et `stands` dans l'ordre des portes ; l'écran choisit le jeu d'après l'id. Gros Lot : 7 dents par joueur.
- Les quinze nouveaux (CombatScreen.FairGames2.cs) : La Pêche aux Âmes (baignoire, cliquer quand une âme mord, pas la main d'ange),
  Le Chamboule-Têtes (6 balles, 18 têtes de fer-blanc, ce qui ne tient plus tombe), Le Bonneteau du Diable (5 manches, de plus en plus vite),
  La Roue des Supplices (le frein met 0,9 s : cliquer avant la case d'or), Le Marteau du Bourreau (4 coups, la cloche au rouge),
  L'Ascenseur (retenir 3 à 9 étages), L'Anniversaire du Diable (souffler les bougies avant qu'elles fondent), La Course des Escargots
  (cliquer en rythme), Les Ballons d'Anges (10 fléchettes, viser devant), Le Room-Service (plateau de 5 flûtes à porter jusqu'à la 145),
  Le Grand Huit (changer de voie, éviter les mains), La Diseuse (6 paires), La Chambre 145 (7 erreurs), Le Lancer de Cornes
  (tenir pour la force, lâcher), La Pince (3 essais, les lots glissent).
- Dessins : Docs/maquette-vfx/foire2.js (décors foire_<id>, pièces, et `vitrine(id)` : le stand avec ses pièces, vu derrière sa porte) ;
  les 20 portes foire_porte_<id> sont faites par foirekit.js avec `porteVide`. Bruits : 14 de plus dans bruitages_foire.py.
- Allée : 4 portes (x 210, 590, 1330, 1710), l'enseigne au milieu. Test au clic : lot FO (les 15 jeux lancés au clic, un coup chacun).
