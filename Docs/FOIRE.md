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
