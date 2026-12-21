# Le Manchot (la machine à sous du Carole Hotel)

Demande de Loïc du 10 décembre : « j'aimerais qu'il y ait une machine à sous au Carole Hotel pour parier son argent ».

## La règle, en clair

- **Où** : dans le hall de chaque Carole Hotel, debout contre le mur, à droite de Salem (derrière le bout du comptoir). Un clic dessus, on s'en approche. Échap ou la languette rouge : retour au hall.
- **Qui c'est** : un ange à qui il ne reste qu'un bras ; la Taupe l'a branché dans le hall. On glisse une pièce, on lui serre la main (c'est le levier), ses trois roues tournent. Une auréole flotte au-dessus, ses yeux dorment fermés, une bouche à dents rend les gains, et une étiquette dit « NE PAS NOURRIR ».
- **Mise** : 10 pièces le tirage, 5 tirages par joueur et par passage à l'hôtel.
- **Ce que rend la machine** (peint à gauche de l'écran) :
  - trois Yeux : **la cagnotte, 250 pièces, toujours** : juste le prix de la place du possédé chez le Diable de la chambre 145 (demande de Loïc du 13 décembre : « je veux que la cagnotte du manchot soit de 250 exactement, ce qui permettrait d'acheter la place du possédé auprès du Diable »). Une fois sur cent. Elle ne grossit plus avec les mises perdues (avant : 50 au départ, +5 par mise perdue). Le gagnant loyal lit « Pile le prix d'une signature, chambre 145 » quand le Diable est dans le couloir ;
  - trois Fez : 50 pièces ;
  - trois Terres (plates) : 30 pièces ;
  - trois Fioles : une fiole au hasard (poches pleines : la Taupe la rachète 25 pièces) ;
  - trois Pains : +5 PV, et des miettes sur la chemise (une miette pour la Pesée de la Taupe, au vu de tous) ;
  - trois Lézards : il mord, −5 PV (jamais en dessous de 1) ;
  - deux pareils : la pièce revient ;
  - sinon rien : il avale la pièce.
- En moyenne il rend un peu moins qu'il ne prend (environ 94 pièces sur 100, cagnotte, fioles et PV comptés ; à 18 pour mille comme avant, une cagnotte de 250 en aurait rendu 114) : c'est un jeu, pas une rente. Les PV du pain et du lézard s'annulent en moyenne : la vie reste rare (décision du 8 décembre).
- **Le possédé** y joue comme tout le monde. Une fois par partie, en secret et gratuitement, il peut **glisser un lézard** dans la machine : le prochain qui tire le bras (n'importe qui, lui compris) est mordu, et toute la table l'apprend (« Quelqu'un avait glissé un lézard dans le Manchot »), sans savoir qui. Ça laisse deux miettes sur le possédé. Tant que le lézard attend, le bout de sa queue dépasse du bac à pièces : qui regarde bien le voit.
- **La table l'entend** : quand un autre joueur tire, les ampoules de la machine du hall courent et son bras descend ; une cagnotte, un gros gain ou une morsure s'entend dans le hall et s'écrit en bas de l'écran (et dans le journal).
- **Mais la bourse est secrète** (demande de Loïc du 12 décembre, avec le Diable de la chambre 145 : voir `Docs/DIABLE.md`) : un gain de pièces (cagnotte, fez, terre plate, fiole revendue) s'annonce sans nom (« quelqu'un empoche 50 pièces »), et `SlotV.newsPlayer` vaut -1 chez les autres. Ce qui se voit reste nommé : une morsure ou un pain (les PV de chacun sont publics), une fiole gagnée (les poches sont publiques).

## Pour le code

- Règles : `Prototype/Rules/Flow/ArcanaGame.Slot.cs` (`SlotRules` : tous les réglages, les poids du tirage en ‰ ; `SlotV` : la vue ; `ForceHotel()` pour les essais). Intentions `SlotPull = 60`, `SlotRig = 61` (`FlowDefs.cs`), vue `HotelV.slot`. Le tirage se fait chez l'hôte : l'écran déroule les roues sur le résultat.
- Robots (`FlowBot.cs`) : après leurs achats, un robot qui a des pièces de côté tire le bras une à trois fois ; le possédé glisse parfois son lézard. Correctif du même jour : sur la grande carte, la vue disait la boutique de l'ombre ouverte (`SecretV.canBuy`) alors que l'hôte refuse tout achat ; le possédé robot tentait un achat refusé et repartait de l'hôtel sans rien faire (ni carte, ni Manchot).
- Écran Unity : `Unity/Assets/_Project/Scripts/UI/CombatScreen.Slot.cs`. `_hotelView` 3 = devant la machine (`CombatScreen.HotelV2.cs`). La signature de l'écran (`FlowSignature`) suit les tirages, la cagnotte, la queue, les nouvelles et les tirages des autres.
  - Hall : les pièces découpées (234 × 262, découpe faite à (1686, 636) par manchotkit.js) sont posées à 90 % : coin haut gauche (1704,4 ; 417,6), 210,6 × 235,8 ; le dessin va de x 1715 à 1914 et de y 424 à 647 (base sur la ligne du sol). Zone à cliquer : x 1740 à 1911, y 434 à 641 (pas l'aile). Marges : 25 px à la carte de Salem, 17 au carton « Tout a un prix », 10 au comptoir, 72 au tableau des clés, 76 à l'applique, 86 à la plaque du bazar, 240 à la languette « repartir ». Avant le 10 déc. au soir, elle était devant le bout du comptoir et mordait la plaque (vu au PC).
  - Devant la machine : décor `Resources/Decors/manchot_coin.png` ; la machine posée à (480, 180) ; fenêtres des roues x 687, 855, 1023, y 562, 150 × 204 ; bras (pivot à l'épaule, 1262, 736) ; tableau des gains à gauche, feuille du tirage à droite, bouton TIRER LE BRAS (1635, 690), bouton du possédé GLISSER UN LÉZARD (1635, 820).
  - Déroulé d'un tirage (secondes depuis le clic) : la pièce vole du bouton à la fente, le bras descend à 0,12, les roues partent à 0,42, s'arrêtent à 1,05 puis toutes les 0,45 (0,7 de suspense quand les deux premières sont pareilles) ; le résultat sort 0,18 après le dernier arrêt. Cagnotte : l'œil s'ouvre, toutes les ampoules clignotent, 16 pièces sortent de la bouche. Lézard : la bête jaillit de la bouche, l'œil devient reptile, la machine tremble.
  - Bulles de Salem : `manchot_hall` (dans le hall, après la bulle d'accueil) et `manchot` (devant la machine, sur le ruban du titre).
- Dessins : `Docs/maquette-vfx/manchot.js` (le trait du jeu), `manchotkit.js` (exporte les 38 images à leur place d'écran : `node manchotkit.js <Resources/Decors> <Resources/Ui>`), `manchotshot.js` (maquettes).
- Bruits : `Audio/outils/bruitages_manchot.py` (son propre tirage au hasard, à part de `bruitages.py`) : `manchot_piece`, `_levier`, `_roues`, `_arret`, `_rien`, `_paire`, `_gain`, `_cagnotte`, `_lezard`.
- Film d'aperçu avec le son : `python3 Docs/maquette-vfx/film_manchot.py <Unity/Assets/_Project> <maquettes> <film.mp4>` (après `node manchotshot.js <maquettes>`), avec les vraies pièces du jeu posées et animées comme dans `CombatScreen.Slot.cs`.
- Tests : `Prototype/Rules.Tests/SlotTests.cs`. Test au clic : `-deck-click-lots J` (captures `ArtDirection/manchot/unity_manchot_*.png`).
- Mesure : `cartejeu 600` affiche une ligne « le Manchot ». `MANCHOT=0` : pas de machine ; `MANCHOT=2` : les robots jouent toute leur monnaie. Le 10 décembre : la table gagne 55-57 % avec ou sans la machine, 53-54 % quand les robots y jouent tout (choix des joueurs).

## La cagnotte à 250 (13 décembre)

- Réglages : `SlotRules.PotStart` = 250 (= `DevilRules.Price`, un essai vérifie qu'ils vont ensemble), `PotFeed` = 0, `WJackpot` = 10 pour mille.
  Le Sim : `MANCHOT_CAGNOTTE`, `MANCHOT_NOURRIT`, `MANCHOT_YEUX`.
- Robots, 600 parties (avec le Diable, `DIABLE=1`) : la table gagne 48 % avant comme après. Les robots jouent peu (0,3 tirage par partie).
  Quand ils jouent tout (`MANCHOT=2`, 6,4 tirages par partie) : cagnotte tombée 5 fois sur 100 parties (11 avant, à 76 pièces en moyenne),
  la table gagne 47 % (47 avant), places vendues au Diable 0,13 par partie (0,12 avant).
