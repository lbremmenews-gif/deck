# Maquette des effets de pouvoirs

Maquette web (WebGL) des effets joués quand une carte active un pouvoir, dans la direction artistique du jeu : encre noire, fusain, gravure, aplats de tarot ancien, papier vieilli, trait qui tremble à 12 images par seconde.

Ouvrir `index.html` dans un navigateur. `?solo=0` à `?solo=3` affiche un seul effet en grand.

| Effet | Héros | Ce qu'on voit |
| --- | --- | --- |
| Griffes | Rat | Trois coups de griffe au fusain, cœur vermillon, la carte sursaute, poussière de charbon |
| Encre | Crapaud | Une flaque d'encre s'étale derrière la carte, puis un dôme doré hachuré se referme devant |
| Rayons | Hibou | Rayons gravés or et vermillon, auréole de points, la carte s'élève |
| Venin | Serpent | Volutes d'encre bleue, coulures, la carte est rongée puis se reforme |
| Ange aux yeux (`?solo=4`) | Monstre | Roues dans des roues bordées d'yeux qui s'ouvrent, ailes au fusain, œil central qui fixe le joueur |

Les cartes dessinées dans `cards.js` sont provisoires : elles servent seulement de support aux effets.

Le portage Unity (URP) est dans `Unity/Assets/_Project/Shaders` (`InkCommon.hlsl`, `PowerVfx.shader`, `CardInk.shader`, `PaperBackground.shader`) et `Unity/Assets/_Project/Scripts/Vfx`. Dans Unity, le menu **Deck > Créer la scène de démo des effets** construit une scène qui joue les 4 effets en boucle.


## Ajouts du 7 décembre

- `cards.js` dessine aussi les cartes du Paradis (`buildMonsterAtlas`) et sait **animer les quatre héros** : `buildCardAtlas(temps)` redessine chaque carte dans la pose de son action (élan, coup, effet tenu, sursaut), à 12 images par seconde, avec un trait qui « bout » sur trois variantes. La grille des effets (`index.html` sans paramètre) montre donc la carte qui prend vie en même temps que l'effet d'encre.
- `?solo=5` : cinématique « la possession » (désignation du traître), dans le style encre et fusain de l'ange (`?solo=4`).
- `outils/cardshot.js` : exporte les cartes en PNG.
- `?solo=6` : le bestiaire vivant (les six cartes du Paradis clignent, battent des ailes et attaquent chacune à leur tour).
- `?solo=7` : cinématique « l'apparition de Melchisédech » (avant le combat final) : ailes gravées, roues d'or aux yeux rouges, la carte grandit quand il ouvre les paupières, phrase à l'encre.
- `outils/flipbooks.js` : exporte les planches d'animation des dix cartes pour Unity (`Unity/Assets/_Project/Art/Cards`).

## Écran de combat (7 décembre)

Loïc veut un écran de combat disposé comme les jeux de deck du genre, dans notre DA. La maquette est `ArtDirection/ecran-combat/maquette.png`, dessinée par `ui.js` (`drawCombatMock`) ; `outils/mockshot.js` la redessine, `outils/kitshot.js` exporte les pièces dans `Unity/Assets/_Project/Art/UI` (aperçu : `ArtDirection/ecran-combat/pieces.png`).

Repères, sur une toile de référence de 1920 × 1080 (origine en haut à gauche) :

| Zone | Place | Pièces |
|---|---|---|
| Fond | plein écran | `decor_combat` (papier, soleil gravé, table sombre sous la main à partir de y = 722 ; les libellés posés dessus sont en crème). Variante `decor_combat_fusain` : papier partout, ligne d'horizon à l'encre et lavis de fusain en bas. Loïc a refusé l'aplat ocre et les nuages de la première maquette. |
| Bandeau | y 0 à 74 | `bandeau_haut` ; chapitre à gauche, « Combat n / n · Tour n », jauge de corruption (`picto_oeil` + barre), onglets `onglet_jaune` / `onglet_creme` (Carte, Deck, Menu) à droite |
| Journal | x 40 à 430, y 94 à 140 | `journal_fond`, une seule ligne : le dernier événement ; un clic déplie l'historique |
| Héros | 4 cartes de 178 de large, x = 64 + 208 × i, y = 196 (+30 une carte sur deux) | carte animée, nom au-dessus, barre de vie dessous (`barre_fond`, `barre_plein`, `barre_contour`), bouclier (`picto_bouclier` + nombre) à gauche de la barre, états en petits pictos sous la barre, `pastille_pret` / `pastille_attente` en haut à droite ; `carte_surbrillance` derrière la carte du joueur |
| Anges | 1 à 4 cartes de 230 à 256 de large, à partir de x = 1120, y ≈ 190 | carte animée, bulle d'intention au-dessus (`bulle_intention` ou `bulle_intention_large`, picto + nombre rouge ; `picto_inconnu` si l'intention est cachée), nom puis barre de vie dessous, états en pictos |
| Main | éventail centré sur x = 960, cartes de 190 × 297, écart 164 (resserré au-delà de 7 cartes), rotation 0,07 rad par rang, bas de la carte hors écran | carte à jouer : `carte_cadre_<classe>` (384 × 600) + coût dans le disque (48, 46), titre (222, 46), picto dans la case (192, 190), type (192, 307), texte (case 26 à 358 × 336 à 572) |
| Carte survolée | grandit à 262 de large, se redresse, remonte à y = 636, passe devant | `carte_surbrillance` si elle est jouable |
| Visée | de la carte tenue vers la cible | `visee_point` (de plus en plus gros) puis `visee_pointe` |
| Énergie | centre (150, 880) | `orbe_energie` + « 2/3 » |
| Pioche | (110, 1010) | `pile_pioche` + `pastille_nombre` |
| Défausse | (1800, 1000) | `pile_defausse` + `pastille_nombre` |
| Fin du tour | x 1560 à 1860, y 846 à 930 | `bouton_jaune` (`bouton_creme` quand le tour est déjà fini) |
| Pouvoirs maudits | x 1560 à 1860, y 762 à 824, **traître seulement** | `bouton_sombre` + `picto_oeil` + charges |

Couleurs : encre `#15131a`, crème `#efe4c8`, rouge `#c2412b`, vert `#4f7d55`, bleu `#2b4f8f`, ocre `#e0ac35`. Police : DejaVu Serif (gras pour les titres), dans `Unity/Assets/_Project/Art/Fonts`.

- Bestiaire du combat à deck, dessiné et animé dans `cards.js` : `affame` (L'Affamé, XI), `clairon` (Le Clairon, XVI), `choriste` (Le Choriste, III), `greffier` (Le Greffier, VIII), `voix` (La Voix, XVIII). Planches dans `Unity/Assets/_Project/Art/Cards`, cartes fixes dans `ArtDirection/cartes`.
- Carte du chapitre : chaque nom d'étape est posé sur une petite étiquette crème à contour d'encre, dessinée après les chemins, pour qu'aucun pointillé ne traverse un texte (retour de Loïc).
- Chapitres (validés par Loïc le 7 décembre) : L'Échelle, Le Firmament, Le Jardin, La Mer de Verre, La Cité aux Douze Portes, Salem ; prototype = L'Échelle puis Salem. Chaque chapitre cache une zone secrète (étape sombre hors du chemin, reliée par des tirets, picto pyramide et œil) : voir `maquette_carte.png`. Noms et textes définitifs : fil lore.
- Demande de Loïc : chaque carte de chapitre a un décor en rapport avec le lieu, un peu animé comme les cartes. Pour L'Échelle : `mapBackdrop` dans `ui.js` (page lignée, grande échelle qui sort par le haut, petits anges qui grimpent un barreau à la fois, nuages qui glissent, blés qui ondulent, chaussures sur les barreaux), le tout en trait fin peu contrasté derrière les étapes, à 12 images par seconde. `outils/mapvideo.js` en fait une vidéo.
- Demande de Loïc pour tous les décors : un peu animés, avec des détails dérangeants et des clins d'œil complotistes. Dans la carte de L'Échelle : une main immense tient le haut de l'échelle et pianote, une chaussure tombe de là-haut, un œil s'ouvre dans un nuage et dans les blés, une roue d'yeux plane comme une soucoupe et aspire un épi, un ange passe en laissant deux traînées, et la ficelle rouge du Complotiste relie des punaises avec ses notes à l'encre rouge. Jamais les mots humain, homme, femme ou gens dans ces notes.

## Carole Hotel et écran de vote (7 décembre)

Maquettes : `ArtDirection/ecrans-hotel-vote/maquette_hotel.png`, `maquette_tribunal.png`, `maquette_evenement.png` (source : `ui.js`, `drawHotelMock` et `drawVoteMock` ; outil `mockshot2.js`). Pièces : `hotelkit.js` vers `Art/UI` et `Art/Decors`. Principe : plus de listes de boutons, on touche des cartes et des objets. Repères sur une scène de 1920 x 1080, origine en haut à gauche, (centre x, centre y, largeur, hauteur) sauf mention.

Carole Hotel (fond `Art/Decors/fond_hotel.png`) :
- enseigne `hotel_enseigne` (980, 121, 560 x 130), pendue sous le bandeau ;
- la Taupe : planche `flip_taupe`, boucle de repos (243, 462, 318 x 497), penchée de 1 degré ; dessous, cadre crème (245, 789, 370 x 98) avec sa phrase et « +N PV » en vert ;
- la sonnette = bouton « prêt » : `hotel_sonnette` (245, 930, 240 x 140), mot PRÊT dessus ; une fois sonnée : `hotel_sonnette_sonnee` ;
- au centre : `ruban_titre` (868, 246, 780 x 84) « UNE AMÉLIORATION OFFERTE » ; le deck du joueur en une rangée de vraies cartes (largeur 124, pas de 66 px à partir de x 508, y 322 ; resserrer le pas si plus de 10 cartes, deux rangées au-delà de 20) ; la carte touchée se soulève avec `carte_surbrillance` ; dessous, « avant » (688, 701, 196 x 306), une flèche, « après » (1052, 701, 196 x 306) ; bouton jaune AMÉLIORER (870, 960, 260 x 60) ;
- à droite : le Colporteur `flip_colporteur` (1702, 410, 264 x 412) ; « LE COMPTOIR » (1415, 238, 250 x 48) ; cartes à vendre largeur 122 en (1351, 387), (1483, 387), (1351, 635), chacune avec `etiquette_prix_ok` ou `etiquette_prix_grise` 22 px sous la carte ; mentions = `tampon_mention` en (1500, 700) et (1650, 700) avec le nom en rouge, étiquette en (·, 792) ; « oublier une carte » = `corbeille` (1800, 701), étiquette (1800, 792) ;
- en bas à droite : les autres joueurs, `pastille_attente` ou `pastille_pret` + nom, tous les 215 px à partir de x 1270, y 968.

Vote (événement à noms et tribunal ; fond `Art/Decors/fond_vote.png`) :
- `ruban_vocal` (960, 126, 500 x 80) : « VOCAL OUVERT » et le temps restant, seulement quand le vocal est ouvert ;
- à gauche, la carte du lieu (261, 464, 330 x 516) : la Taupe au tribunal, `evenement_guichet` au guichet, sinon une carte crème avec le titre ;
- `panneau_texte` (1155, 275, 1400 x 160) : la question en 30 px, la consigne en 20 px gris ;
- les quatre joueurs sont leurs cartes animées (largeur 210, hauteur 328, centres x 625, 895, 1165, 1435, centre y 562) ; dessous « toi », « a voté » (vert, avec `pastille_pret` au coin), « réfléchit » ;
- on vote en posant son `bulletin` (180 x 124, suit la souris, penché de 7 degrés) sur une carte : cadre jaune autour de la carte choisie ;
- ne nommer personne : `fente` (1726, 560, 264 x 284), « FICHE BLANCHE » au tribunal, « RIEN À DÉCLARER » ailleurs ;
- en bas : « Bulletins : n / 4 » (960, 900) et quatre `bulletin_petit_pose` ou `bulletin_petit_attente` (880 + 54 i, 962).
- Événements à choix sans nom : mêmes fond, carte du lieu et panneau ; chaque choix est une grande fiche crème (largeur 380, hauteur 300) posée sur la table, avec titre, une ligne d'effet et les bulletins déjà posés dessus si le vote est public.

Fin de partie (maquette `ArtDirection/ecrans-hotel-vote/maquette_fin.png`, fond `fond_vote.png`) :
- petit titre rouge (960, 122), grand titre 60 px (960, 182), phrase (960, 246) ;
- à gauche la carte animée de celui qui portait Melchisédech (275, 576, 330 x 516), penchée de 2 degrés ; elle arrive de dos, se retourne, puis `tampon_ordonne` (380 x 110, penché de 11 degrés) s'abat dessus ; dessous sa ligne (flow.over.awards, clé « pretre ») en rouge ;
- les distinctions (flow.over.awards, sauf « pretre » et « meilleur_tour ») : une colonne tous les 250 px à partir de x 640 ; `cocarde` (·, 380, 130 x 170) avec le picto dedans (main_lourde = epee, coup_du_siecle = eclair, moulin = etoile, dernier_mot = crane, paillasson = coeur), titre 17 px (·, 478), carte animée du joueur (largeur 132, centre y 609), le nombre en rouge 44 px (·, 752), la légende 17 px (·, 796) ;
- `ruban_titre` étiré (1140, 916, 1040 x 64) : picto couronne, « LE MEILLEUR TOUR », texte de la clé « meilleur_tour » ;
- boutons REJOUER (jaune, 1530, 1015, 300 x 70) et MENU (crème, 1790, 1015, 180 x 70) ; en gris : chapitres franchis, délivrances, erreurs du tribunal.

Souvenirs après un combat (maquette `ArtDirection/ecrans-hotel-vote/maquette_souvenirs.png`, voile sombre à 90 % sur le combat) :
- ruban jaune VICTOIRE (960, 134, 640 x 76), « +N PIÈCES » à sa droite (flow.reward.goldGained) ;
- le récapitulatif (flow.reward.recap, le même pour tous) : une entrée par héros tous les 360 px à partir de x 330 : petite carte (70 x 109) à gauche, nom, total de dégâts en jaune 38 px qui compte de 0 à sa valeur, barre rouge proportionnelle au meilleur total ; sous le héros concerné, une étiquette crème penchée : « PLUS GROS COUP n » (clé recap_gros_coup, rouge) ou « ENCHAÎNEMENT ×n » (clé recap_enchainement, bleu) ;
- ruban crème « UN SOUVENIR REVIENT » (960, 426, 600 x 60) puis les trois cartes (largeur 264, celle survolée 300 avec cadre jaune), centres x 600, 960, 1320, centre y 712 ;
- PASSER (crème, 1620, 995, 240 x 70) ; en bas à gauche les autres joueurs avec leur pastille.

Écran-titre (maquette `ArtDirection/ecrans-hotel-vote/maquette_titre.png`, fond papier seul) :
- à gauche, quatre cartes de héros en éventail (largeur 250 ; rat en (275, 525) penché de -11 degrés, crapaud (425, 481) -5, hibou (685, 481) +5, serpent (835, 525) +11) et, devant, Melchisédech animé (558, 493, 380 x 594) ;
- un fil rouge part du coin haut droit de sa carte et sort par le haut de l'écran ; `note_complotiste` (1380, 120), penchée de 3 degrés ;
- `titre_melchisedec` (1390, 320, 960 x 260) ;
- boutons 440 x 74 centrés en x 1390, tous les 96 px à partir de y 537 : JOUER SEUL (jaune), CRÉER UNE TABLE, REJOINDRE UNE TABLE, RÉGLAGES, QUITTER ; une petite légende grise à droite des trois premiers.

La table, avant de partir (maquette `maquette_table.png`, fond `fond_vote.png`) :
- bandeau : « LA TABLE », le code de la table au centre avec COPIER (en ligne seulement), RETOUR à droite ;
- « Choisis ta carte » (960, 124) ; les quatre cartes animées (largeur 270, hauteur 422, centres x 385, 775, 1165, 1555, centre y 417) : on touche une carte libre pour la prendre ; cadre jaune autour de la sienne ; sous chaque carte une étiquette épinglée (`etiquette_joueur_jaune` = toi, `_creme` = un autre joueur avec son nom, `_grise` = ROBOT, `_libre` = PRENDRE) ; dessous le nom de la mécanique et les PV, puis une ligne ;
- en bas : PARTIE COURTE / PARTIE COMPLÈTE (deux onglets 300 x 76 en x 400 et 730, y 928), LANCER LA PARTIE (jaune, 1580, 929, 420 x 90 ; pour l'hôte seulement, sinon « en attente de l'hôte ») ; ligne rouge du bas (960, 1024).

## Interface v2 : même construction que les jeux de deck du genre (7 décembre, 17 h 33)

Demandes de Loïc : « regarde des images de comment est construite l'interface de Slay the Spire 2, je veux la même chose pour ce jeu » et « je n'aime pas que le menu soit en haut, on y accède si on fait Échap sinon il n'y est pas ». On reprend la construction des écrans (où sont les choses, leur taille, ce qui est visible), jamais les dessins : tout reste dans notre trait. Maquettes : `ArtDirection/interface-v2/`. Source : `ui.js` (`topBar`, `drawCombatMock2`…), outil `mockshot2.js`. Cette section remplace, là où elles se contredisent, les sections « Écran de combat » et « Carole Hotel et écran de vote ».

Ce qui a été observé sur les captures de référence (1920 x 1080) :
- une barre fine et sombre tout en haut (environ 64 px), avec de petites icônes et des nombres, jamais de phrases : à gauche le personnage, les PV, l'or, puis les objets, puis le genre de salle et le numéro d'étage ; à droite la carte et le deck avec son nombre de cartes ;
- sous la barre, à gauche, une rangée de petites icônes ; en coopération, l'état des autres joueurs est en haut à gauche (PV, énergie, cartes en main) ;
- la scène prend tout l'écran : pas de table ni de bandeau en bas. Les personnages sont debout à gauche, les ennemis à droite, une barre de vie fine sous chacun (le nombre au milieu, l'armure dans un écu au bout gauche, les états en petites icônes dessous), l'intention au-dessus de la tête ;
- la main est posée sur la scène, en éventail, coupée par le bas de l'écran : au repos on ne voit que le haut des cartes (coût, titre, haut de l'image). La carte survolée monte, grandit et se lit en entier ;
- en bas à gauche : l'énergie, et la pioche dans le coin ; en bas à droite : le bouton de fin de tour avec le numéro du tour, la défausse dans le coin, le compte des cartes épuisées au-dessus ;
- événement : une grande image à gauche, le titre en couleur à droite, le texte dessous, puis les choix en larges barres sombres (un titre en gras, une ligne d'effet) ;
- salles (marchand, repos) : une scène avec les personnages, et une grande flèche « continuer » sur le bord droit ;
- choix du personnage : le dessin en grand, une fiche à gauche (nom, PV, or, une phrase, le pouvoir de départ), la rangée des portraits en bas au milieu, une flèche retour à gauche, une coche de validation à droite.

### La barre du haut (sur tous les écrans de la partie)
Pièce `barre_haut_sombre` (1920 x 76, posée en haut). Dessus, de gauche à droite, centres en px :
- (44, 32) l'écusson de ma classe, `signe_<classe>` à 52 px ;
- (104, 32) `picto_coeur` à 34 px, puis « 54/70 » en rouge clair #e8573f, 25 px gras, à partir de x 128 ;
- (262, 32) une pièce (`pastille_compte` à 30 px), puis l'or en ocre à partir de x 286 ;
- la Dîme : `dime_fond` (501, 32, 290 x 52), `picto_oeil` à 34 px en (392, 32), une jauge de 150 x 18 de x 424 à 574 (fond #45424d, plein rouge), le nombre en crème en (608, 33) ;
- (700, 32) le picto du genre d'étape (épée, crâne, point d'interrogation, cœur, œil), puis le numéro de l'étape en crème en (736, 33), puis le chapitre en petites capitales espacées #b9ac8f à partir de x 790 (« II · LE FIRMAMENT ») ;
- à droite : `icone_carte` (1784, 32) et `icone_deck` (1856, 30) avec `pastille_compte` et le nombre de cartes. Survol : l'icône grossit de 10 %. Raccourcis : C pour la carte, D pour le deck.
- Aucun bouton de menu. Échap ouvre le menu (réglages du son, voix off, retour à l'écran-titre, quitter) ; Échap le referme. Les boutons de travail (« 1. Le Rat », « Robots », « Nouvelle partie »…) n'apparaissent plus : touche F1 seulement.
- Sous la barre, à gauche, une ligne par autre joueur, tous les 50 px à partir de y 100 : `signe_<classe>` à 40 px en x 36, une barre de vie de 110 x 18 de x 64 à 174 avec le nombre dedans (14 px), trois points d'énergie (pleins en ocre, vides en gris) à partir de x 192, une petite carte et le nombre de cartes en main en x 251 et 272, `pastille_pret` à 22 px en x 304 quand il a fini son tour. Survol d'une ligne : son nom.

### Combat (maquette `ArtDirection/interface-v2/combat.png`, version du possédé `combat_possede.png`)
- Fond : le papier et la planche animée du chapitre sur toute la scène. Plus de table sombre sous la main : seulement un léger voile de fusain qui s'épaissit vers le bas (de 0 % à y 720 à 36 % à y 1080).
- Ligne de sol à y 694. Les cartes des personnages sont posées dessus (leur bas à y 690).
- Héros groupés à gauche : les trois autres en largeur 180 (x 96, 262, 428), le mien devant en largeur 232 (x 596). Anges à droite : largeur 212 à 224 (x 1170, 1400, 1642 pour trois ; centrer le groupe sur x 1510 s'ils sont moins).
- Sous chaque personnage, à y 706 : barre de vie fine (hauteur 20 ; pièces `barre_fine_fond`, `barre_fine_plein`, `barre_fine_contour`), nombre au milieu en 17 px, `ecu_armure` au bout gauche avec le nombre en crème quand il y a de l'armure. Dessous, à y 750 : les états en petites icônes de 26 px avec leur nombre (force, faiblesse, présages…), sans texte ; le nom de l'état au survol.
- Intention : bulle au-dessus de la tête, 62 px au-dessus de la carte.
- La main : cartes de largeur 208 (hauteur 325), en éventail, centres tous les 168 px autour de x 960, le haut des cartes du milieu à y 908 et celles des bords 7 px plus bas par cran au carré, penchées de 2,6 degrés par cran. Resserrer le pas au-delà de 7 cartes pour rester entre x 380 et 1540. La carte survolée : largeur 280 (hauteur 437), droite, son bas au bas de l'écran (haut à y 644), ses voisines s'écartent de 46 px ; cadre jaune quand elle est jouable.
- Viser : on tire la carte vers un personnage ; une flèche en pointillés rouges qui grossissent part du haut de la carte et se termine par une pointe sur la cible. Une carte sans cible se joue en la lâchant au-dessus de y 620.
- En bas à gauche : l'énergie (163, 890) à 62 % de sa taille, la pioche (62, 1008) à 50 % avec son nombre. En bas à droite : FIN DU TOUR + numéro du tour (bouton jaune 230 x 76, centre (1715, 890)), la défausse (1852, 1008) à 50 %, le nombre de cartes muées dans `case_sombre` (1859, 842). Chez le possédé seulement : l'onglet sombre « POUVOIRS · n » (1715, 798, 230 x 56).
- Le Lecteur : une seule ligne en italique 24 px, en haut au milieu (y 107), sur une bande crème à 82 %, visible le temps de la réplique.
- Ce qui disparaît de l'écran : le grand bandeau crème, le sous-titre du chapitre, le nom de la rencontre, le journal d'actions, les boutons CARTE / DECK / MENU.

### Écran de démarrage, choix de la partie, choix du personnage (7 décembre, 17 h 56)
Demande de Loïc : « regarde sur internet les menus de Slay the Spire 2, je veux la même chose à l'écran de démarrage et au choix des personnages ». Ces maquettes remplacent `maquette_titre.png` et `maquette_table.png` d'`ArtDirection/ecrans-hotel-vote`. Source : `ui.js` (`titleScene`, `drawTitleMock2`, `drawModeMock`, `drawHeroMock`), rendu avec `node mockshot2.js <sortie.png> titre2 | mode | mode_table | perso_<classe>`, pièces avec `node menukit.js <Art/UI> <Art/Decors>`.

Ce qui a été observé sur les captures de référence :
- écran de démarrage : une scène plein écran, le motif principal à droite sur toute la hauteur ; le titre en haut, un peu à gauche du milieu ; sous le titre, une courte liste de mots centrée, sans cadres ni boutons, l'entrée survolée mise en couleur entre deux petits ornements ; le profil du joueur en haut à gauche ; rien d'autre ;
- sous-écrans (choix du mode, réglages) : la même scène, assombrie ; au milieu, des panneaux debout (un titre, une image, deux lignes) ; une languette « retour » collée au bord gauche, vers le bas ; réglages : des onglets en haut, une ligne par réglage (nom à gauche, case ou flèches à droite) ;
- choix du personnage : le fond prend la couleur du personnage ; le personnage en très grand à droite ; à gauche, une fiche sur un panneau sombre translucide (nom en grand, PV et or sur une ligne, deux lignes de description, l'atout de départ avec son icône) ; la rangée de petites vignettes en bas au milieu, celle choisie encadrée et un peu plus haute ; languette « retour » au bord gauche, languette « valider » au bord droit, à la même hauteur.

Écran de démarrage (`ArtDirection/interface-v2/demarrage.png`) :
- Fond : le papier, puis `Art/Decors/fond_titre.png` (1920 x 1080, transparent) : l'horizon à y 900, l'enseigne du Carole au loin à gauche, l'échelle qui monte du sol jusque dans un grand œil (centre (1470, 214)), un fil rouge et une note. La pupille est à part : `titre_pupille` (88 px), posée en (1470, 214), elle suit la souris (déplacement de 26 px au plus) et l'œil cligne toutes les 6 à 9 secondes (écraser la pupille en hauteur pendant 0,12 s). Les quatre Restes sont les planches animées des héros, largeur 92, le bas à y 902, en x 1160 (rat), 1266 (crapaud), 1594 (hibou), 1700 (serpent), penchés de 1 à 2 degrés. Depuis le 24 décembre, le fond est `Resources/Decors/fond_titre.png`, plein, dessiné par `titrepeint.js`.
- Titre : `titre_melchisedec`, ou le texte « MELCHISEDEC » en 100 px gras, espacé de 10 px, centre (660, 330). Dessous : un trait, `picto_oeil` à 80 px de large en (660, 416), un trait ; puis « Il reste toujours un reste. » en 27 px, centre (660, 470).
- Menu : quatre mots centrés sur x 660, à y 620, 682, 744, 806 : JOUER SEUL, JOUER À PLUSIEURS, RÉGLAGES, QUITTER. 34 px gras, espacés de 4 px, encre. L'entrée survolée (ou choisie au clavier, flèches haut et bas, Entrée) passe en rouge, 40 px, entre deux `picto_oeil` de 46 px placés à 52 px du mot. Pas de cadres. Un petit son au survol, un autre au clic.
- En haut à gauche : `signe_<classe>` de la dernière classe jouée à 46 px en (46, 44) et le pseudo en 21 px à partir de x 78. En bas à droite : la version, en 15 px gris.
- JOUER SEUL ouvre le choix de la partie, puis le choix du personnage (les trois autres sont des robots). JOUER À PLUSIEURS ouvre deux panneaux, CRÉER UNE TABLE et REJOINDRE UNE TABLE (`choix_table.png`), puis pour l'hôte le choix de la partie, puis le choix du personnage. RÉGLAGES ouvre le même panneau qu'Échap en partie.

Choix de la partie (`choix_partie.png`) :
- La scène de l'écran de démarrage sous un voile #1d1a23 à 70 %.
- Deux panneaux `panneau_mode` (380 x 620) en x 540 et 1000, y 222 ; celui que la souris touche monte de 16 px et prend `panneau_mode_survol`. Dans chaque panneau : le titre en 28 px gras à 58 px du haut ; `panneau_mode_image` (300 x 280) à 104 px du haut ; le texte en 23 px, centré, à 486 px du haut. PARTIE COURTE : « Deux chapitres : L'Échelle, puis Salem. Pour découvrir. » PARTIE COMPLÈTE : « Six chapitres, de L'Échelle jusqu'au Trône. » L'image : autant de ronds que de chapitres, en montée, le premier ocre, un œil au sommet.
- `languette_retour` collée au bord gauche, centre y 800. Échap fait la même chose.

Choix du personnage (`personnage_rat.png`, `_crapaud`, `_hibou`, `_serpent`) :
- Fond : le papier, puis `Art/Decors/lavis_<classe>.png` (un lavis léger de la couleur de la classe ; fondu de 0,25 s quand on change de vignette).
- À droite : la carte animée du héros, largeur 548 (hauteur 856), coin haut gauche (1176, 74), penchée de 1,7 degré. Quand on change de héros, la carte sort par la droite et la nouvelle entre (0,2 s), avec le son de carte posée.
- À gauche : `fiche_perso` (790 x 430, à 90 % d'opacité) de (146, 280) à (916, 696). Dedans, alignés à gauche sur x 200 : le nom en 78 px gras ocre (y 366) ; `picto_coeur` en (218, 446) puis « 70/70 » en 27 px rouge clair #e8573f ; une pièce en (398, 446) puis l'or de départ en ocre ; deux lignes de description en 25 px crème (y 508 et 544) ; `signe_<classe>` à 64 px en (228, 626), le nom de l'atout en 25 px gras ocre (x 276, y 610) et sa phrase en 21 px crème (y 644).
- En bas : les quatre vignettes `vignette_<classe>` (112 x 140), centres en x 700, 836, 972, 1108, y 926 ; la mienne monte de 14 px sur `vignette_surbrillance` et porte l'étiquette jaune « TOI ». Une vignette prise par un autre joueur est à 40 % d'opacité et porte son nom (`etiquette_joueur_creme`), ou « ROBOT » (`etiquette_joueur_grise`). Cliquer une vignette libre la prend ; survoler une vignette montre sa fiche et sa carte sans la prendre.
- En haut à gauche (à plusieurs seulement) : « TABLE », le code dans une case, « copier » ; puis une ligne par joueur tous les 42 px à partir de y 108 : `signe_<classe>` (ou « ? » tant qu'il n'a pas choisi), le nom, puis « … » ou `pastille_pret`.
- `languette_retour` au bord gauche et `languette_valider` au bord droit, centres y 800, avec « prêt » écrit dessous. La languette verte est grise tant qu'aucune vignette n'est prise. Quand tout le monde est prêt, la partie démarre.
- Tout en bas, en rouge, 19 px, centre (904, 1052) : « Au départ, l'une des cartes sera ordonnée en secret. Elle seule le saura. »
- Les textes des fiches de la maquette sont provisoires : prendre le nom, les PV et la phrase de chaque classe dans les règles.

### Événement, tribunal, Carole Hotel, carte du chapitre (7 décembre, 18 h 20)
Même construction que la référence, dans notre trait. Ces maquettes remplacent `maquette_hotel.png`, `maquette_tribunal.png`, `maquette_evenement.png` d'`ArtDirection/ecrans-hotel-vote` et `ArtDirection/ecran-combat/maquette_carte.png`. Source : `ui.js` (`drawEventMock2`, `drawHotelMock2`, `drawMapMock2`), rendu avec `node mockshot2.js <sortie.png> evenement2 | tribunal2 | hotel2 | hotel2_comptoir | hotel2_amelioration | carte2_<chapitre>`. La barre du haut et les lignes des autres joueurs restent sur tous ces écrans ; la coche d'un joueur veut dire « a voté » ou « a fini ».

Événement (`ArtDirection/interface-v2/evenement.png`) :
- À gauche, la grande image : la carte animée de l'événement, largeur 500 (hauteur 781), coin haut gauche (340, 170), penchée de 1 degré. Planches `Art/Cards/evt_<id>.png` : 36 images de 320 x 500, 6 x 6, 5,73 images par seconde (boucle de 2π secondes). Chaque id des règles a sa planche : balance, arc, champ, trou, gamelle, guichet, marteau, onction, garde, fouille, et les six zones secrètes secret_echelle (La Fabrique), secret_firmament (Le Mur de Glace), secret_jardin (Agartha), secret_mer (Le Triangle), secret_cite (Porte XIII), secret_salem (Le Hangar). Planche contact : `ArtDirection/interface-v2/cartes_evenements.jpg`. Pour un id sans planche : `carte_dos`.
- À droite, centré sur x 1310 : le titre en 50 px gras rouge, espacé de 6 px (y 196) ; le texte en 26 px, lignes tous les 40 px à partir de y 276, largeur 780 au plus ; puis le compte des bulletins (« VOTE SECRET · 3 / 4 » ou « À PATTE LEVÉE · 3 / 4 » en 19 px gris, et dessous un petit bulletin par joueur, `bulletin_pose` ou `bulletin_attendu`, tous les 44 px).
- Les choix : de larges barres sombres `option_barre` (800 x 110, de x 910 à 1710), une tous les 134 px à partir de y 500 (remonter le tout s'il y a plus de trois choix). Dans chaque barre, à 44 px du bord gauche : le titre en 26 px gras ocre, et dessous l'effet en 20 px crème. Survol : `option_barre_survol`, la barre avance de 8 px vers la droite. Mon choix : `option_barre_choisie` (liseré jaune) et `bulletin_mini` posé à 70 px du bord droit ; je peux changer tant que tout le monde n'a pas voté. Vote à patte levée : les écussons `signe_<classe>` de ceux qui ont voté s'alignent au bout droit de la barre choisie. Vote secret : rien d'autre que le compte.
- Désigner un joueur (modes 2 et 5), tribunal : une barre par joueur, hauteur 92, tous les 108 px à partir de y 436 : `signe_<classe>` à 56 px, le nom du héros en gras ocre, le nom du joueur dessous. Ma propre barre est à 45 % et ne se clique pas quand la règle l'interdit. Une dernière barre, séparée de 12 px : « FICHE BLANCHE » ou « RIEN À DÉCLARER ».
- Le possédé seulement : son option en plus (`extraLabel`) est une barre de même forme en #45424d avec `picto_oeil` à gauche, sous les autres.
- Vocal ouvert : `ruban_vocal` en haut au milieu (centre (960, 108)) avec le temps restant.
- Après le vote : les barres s'effacent, la phrase du résultat s'écrit à leur place (26 px), les gains et pertes sautent sur la barre du haut et sur les lignes des joueurs, puis `languette_suite` au bord droit (centre y 950).
- Tribunal (`tribunal.png`) : le même écran, la carte de la Taupe à gauche, « LE TRIBUNAL », vote secret.

Carole Hotel (`hotel.png`, `hotel_comptoir.png`, `hotel_amelioration.png`) :
- Une scène, comme un combat sans ennemis : `fond_hotel` très pâle (rayures), l'enseigne en haut au milieu (centre (960, 138)), le sol à y 812 (plus bas qu'au combat : ici, pas de main). Les héros à gauche aux mêmes x et largeurs qu'au combat, leurs barres de vie à y 824. À l'arrivée, « +16 PV » monte en vert au-dessus de chaque héros soigné, avec le son de soin.
- À droite, deux cartes animées debout sur le sol, largeur 290 : la Taupe en x 1000, le Colporteur en x 1400. Ce sont eux, les boutons : au survol la carte monte de 12 px. Au-dessus de chacune, une pancarte (`pancarte_large` « AMÉLIORER UNE CARTE » avec `etiquette_offert` tant que l'amélioration n'est pas prise, `pancarte` « LE COMPTOIR »), centre y 302. Sous chacune, une réplique en 22 px (y 852).
- `languette_suite` au bord droit, centre y 950, « repartir » dessous : c'est « prêt » (elle remplace la sonnette). Une fois cliquée, elle se grise et ma coche s'allume chez les autres.
- Cliquer le Colporteur ouvre le comptoir : voile #1d1a23 à 88 %, la barre du haut reste (l'or y est), `ruban_titre` « LE COMPTOIR » (centre (960, 132)), les cartes à vendre en rangée (largeur 220, une tous les 270 px à partir de x 330, y 236 ; survolée : largeur 244 et `carte_surbrillance`), `etiquette_prix_ok` ou `etiquette_prix_grise` sous chaque carte (y 622), à droite les deux `tampon_mention` (x 1500 et 1680, y 330) et la `corbeille` (1590, 555) avec leurs étiquettes. `languette_retour` au bord gauche (centre y 950), Échap aussi.
- Cliquer la Taupe ouvre l'amélioration : même voile, `ruban_titre` « UNE AMÉLIORATION OFFERTE », le deck en grille (cartes de largeur 160, 6 par rangée, pas de 178 x 290 à partir de (150, 214) ; molette si plus de 3 rangées), la carte cliquée encadrée ; à droite « avant » (1260, 250) et « après » (1610, 250) en largeur 230 (champs upName, upText, upCost), une flèche entre les deux, le bouton AMÉLIORER (1400, 700, 300 x 76).

Carte du chapitre (`carte.png`, `carte_echelle.png`) :
- Fond : le papier sous un voile #1d1a23 à 16 %. Au milieu, `feuille_carte` (1248 x 1000, posée en (340, 80)) ; dedans, la planche animée du chapitre (`decor_carte_<chapitre>`) à 50 % d'opacité, calée à droite de la feuille pour laisser la place aux étapes.
- On monte : le départ en bas, le gardien en haut. Les règles donnent pour chaque étape sa colonne (0 = départ, la dernière = gardien) et son rang dans la colonne ; l'écran place la colonne c à y = 990 - 158 x c (gardien 14 px plus haut) et, dans une colonne de n étapes, le rang j à x = 850 + (j - (n - 1) / 2) x 280, avec un décalage de +26 px pour les colonnes impaires et -18 px pour les paires. Ne plus utiliser les x et y horizontaux de NodeV.
- Une étape : un rond crème de 38 px de rayon avec son picto à 50 %, sans étiquette (la légende les explique) ; le gardien : 60 px, rouge, avec l'œil. Étape actuelle : ocre, et les quatre petites cartes des héros (38 x 60) à sa gauche. Étapes passées : barrées de rouge. Étapes choisissables : rayons ocres qui tournent lentement. Chemins : pointillés d'encre ; déjà parcourus : points rouges ; ouverts : points ocres qui défilent.
- Vote du chemin (à patte levée) : cliquer une étape qui brille ; l'écusson `signe_<classe>` de chaque votant se pose en haut à droite de l'étape qu'il veut (décalés de 30 px s'ils sont plusieurs). `panneau_chemin` à gauche sous les lignes des joueurs (posé en (24, 288)) : « CHOISISSEZ LE CHEMIN », « Clique une étape qui brille. », « Égalité : le sort décide. », « Votes : 2 / 4 ».
- La zone secrète, quand elle est révélée : `etape_zone_secrete` hors du chemin, vers (1440, 250), reliée par des tirets gris à l'étape qui y mène.
- À droite : `legende_carte` (280 x 460, posée en (1618, 290)) : « LÉGENDE », puis une ligne tous les 56 px à partir de y 404 (picto à 34 px en x 1674, nom en 21 px à partir de x 1710) : Combat, Élite, Mystère, Carole Hotel, Gardien, et le nom de la zone secrète quand elle est révélée.
- Hors vote, la carte s'ouvre avec C ou l'icône de la barre du haut, par-dessus l'écran en cours (même feuille, sans le panneau de vote), et se referme avec C ou Échap.

Fin d'un combat perdu ou gagné, fin de partie : la scène reste, assombrie ; un ruban en haut au milieu avec le titre (`ruban_titre`), une phrase en italique dessous, `languette_suite` au bord droit pour passer à l'écran suivant (souvenirs, ou distinctions de fin de partie). Maquettes à jour : `ArtDirection/interface-v2/souvenirs.png` (le combat reste dessous sous un voile à 90 %, la barre du haut reste, le récapitulatif par héros part de x 290, la coche de ceux qui ont choisi est dans les lignes des joueurs en haut à gauche) et `fin.png` (barre du haut, REJOUER et QUITTER en bas à droite ; QUITTER ramène à l'écran de démarrage). Les repères des sections « Souvenirs après un combat » et « Fin de partie » restent valables pour le reste.

La table à plusieurs : c'est l'écran du choix du personnage, avec en plus en haut à gauche le code de la table et la liste des joueurs (voir `personnage_rat.png`). Pas d'autre écran de table.

### Une illustration par carte (7 décembre, 19 h 50)

Demande de Loïc : plus de pictos d'épées partout ; chaque carte a une image à elle, où le héros de la classe fait ce que dit la carte (le Rat donne un coup de couteau, le Serpent crache…), dans la DA du jeu.

- **Source** : `cardart.js` (à charger après `cards.js`). Trois étages : les quatre héros en petit et articulés (`rat`, `toad`, `owl`, `snake`, avec leurs poses), l'ange d'en face qui encaisse (`angel`), les objets et effets (couteau, babiole, ticket de gage, éclat, flamme, bouclier…), puis **une scène par carte** dans la table `S`, sous l'identifiant de la carte dans les règles (`S.pickpocket`, `S.langue`…). Repère d'une scène : 324 × 224, sol à y 180, la scène est jouée agrandie de 1,16 dans une vignette de papier.
- **Dans le jeu** : `Unity/Assets/_Project/Resources/CardArt/<id>.png` (486 × 336, fond transparent hors de la vignette). Sur la face de carte 384 × 600, l'image se pose sur le panneau du cadre : coin haut gauche à 30 × 80, taille 324 × 224, sous l'étiquette du type. S'il n'y a pas d'image pour une carte, on garde le picto.
- **Outils** : `node artsheet.js <planche.png> [dossier de sortie] [échelle]` (planche contact et une image par carte) ; `node facesheet.js <sortie.png> cartes.json [ids] [colonnes]` (cartes entières, cadre + image + texte). `cartes.json` est la liste des cartes tirée de `ArcanaContent.cs`.
- **En chats** (26 décembre, `Docs/CHATS.md`) : `cardchats.js` rejoue chaque scène de `cardart.js` avec un chat ; `node chatsexport.js <dossier> <yeux.txt> [ids]` écrit `Resources/CardChats` et la place des yeux. Une nouvelle carte a besoin de son chat.
- **État** : les 16 cartes de départ et la Babiole sont faites (`ArtDirection/illustrations-cartes/cartes_de_depart.png`). Les autres suivent par lots.

### Tracer sur la carte du chapitre (7 décembre, 19 h 20)

Demande de Loïc : chaque joueur dessine sur la carte, à une couleur qui lui est propre, pour proposer un chemin. Maquette : `ArtDirection/interface-v2/carte_traces.png` (`node mockshot2.js <sortie.png> carte_traces`).

- **Couleur** : celle de la classe. Rat `#c2412b`, Crapaud `#4f7d55`, Hibou `#d49a16` (jaune foncé, pour se lire sur le papier), Serpent `#2b4f8f`.
- **Règles** (`Deck.Rules.Flow`) : `IntentKind.MapDraw = 16` avec `pts = x0, y0, x1, y1…` et `IntentKind.MapErase = 17` (`a = 1` : seulement le dernier trait). Côté Unity : `PlayerIntent.MapDraw(joueur, points)` (les points voyagent dans `s1`) et `PlayerIntent.Flow(joueur, MapErase)`. Acceptés à toute phase de la partie. Huit traits au plus par joueur (le plus vieux part), quarante points au plus par trait (l'hôte allège). On n'efface que les siens. Tout part quand on change de chapitre.
- **Vue** : `flow.map.strokes` = liste de `{ player, classId, pts }`, la même pour tous, dans l'ordre où ils ont été faits. Les points sont dans le repère 1920 × 1080 de la carte, le même que `flow.map.nodes[i].x / y` (ces deux champs donnent maintenant la position de la carte v2 : le départ en bas, le gardien en haut).
- **À l'écran** : on maintient le clic gauche sur la feuille (ailleurs que sur une étape) et on dessine ; le trait se voit tout de suite chez soi, et part à l'hôte au relâchement (un point tous les 12 px environ suffit). Clic droit sur la feuille : efface mes traits. Les traits passent au-dessus des pointillés et sous les étapes, qui restent cliquables. Le curseur devient le crayon de ma classe (`Art/UI/crayon_<classe>.png`, 40 × 100, pointe au point 20 × 96).
- **Dessin du trait** : la pastille `Art/UI/trait_pastille.png` (blanche, 24 × 24) teintée à la couleur du joueur, posée tous les 4 px le long du trait lissé, à 9 px de large, opacité 0,82, avec un écart de ± 1 px au hasard (graine fixe par trait pour que ça ne grouille pas).
- **Panneau** : sous « CHOISISSEZ LE CHEMIN », un papier (30..318 × 552..804) : « PROPOSE UN CHEMIN », « Maintiens le clic et dessine. », « Clic droit : efface tes traits. », puis l'écusson de chaque joueur suivi d'un petit trait à sa couleur.
- **Robots** : avant de voter, chaque robot trace son plan (deux étapes devant lui) puis vote pour ; il efface son ancien trait à l'étape suivante.

### Le Fez (7 décembre, 19 h)

Événement unique voulu par Loïc (règles : fil combat, `Catalog.Events["fez"]`). Maquette du vote : `ArtDirection/interface-v2/fez.png`. Les cinq porteurs : `fez_porteurs.png`.

- **Dans la vue** : `flow.fez` = siège du porteur (-1 : personne), `flow.seats[i].fez`. Public, jusqu'à la fin de la partie, même dessin pour tous. Au combat final, si `flow.fez == flow.combat.bossPlayer`, c'est Melchisédech qui le porte.
- **Tirage** : une seule fois par partie (`run.CanOffer`). Tant qu'il n'est pas sorti, il a une chance sur trois de passer devant le tirage ordinaire à chaque mystère (une sur deux en partie courte : `FlowOptions.UniqueOdds`), pour qu'une partie le voie presque toujours.
- **Le vote** : écran d'événement ordinaire, une barre par joueur (on peut se désigner), écussons des votants sur la barre qu'ils nomment, ruban du vocal. Grande carte `Art/Cards/evt_fez.png` (36 images, comme les autres). Au résultat : la carte passe à `evt_fez_vide.png` (portemanteau vide, l'ombre garde son chapeau) et la pièce `Art/UI/fez.png` (200 × 200, le chapeau occupe 18..178 × 62..173) vole du haut de la carte à la barre du désigné.
- **Sur le porteur** : planches `Art/Cards/flip_<classe>_fez.png` (rat, crapaud, hibou, serpent) et `flip_melchisedech_fez.png`, même découpage que `flip_<classe>.png` (voir `flipbooks.json`) : le chapeau du héros est remplacé par le fez, qui suit la tête dans toutes les poses. Sur les écussons (lignes des autres joueurs, barre du haut, barres de vote) : la pièce `fez.png` en petit, posée en haut de l'écusson, penchée de 10°.
- **La phrase soufflée** : ligne de journal `kind = "souffle"`, privée (`vis = 1`, `forPlayer` = le porteur). Elle dépend de son camp : ne jamais l'afficher ailleurs que chez lui. Une autre tombe au tribunal si la possession retombe sur le porteur.
- **Combat final** : événement `Buffed` avec `vfx = "fez"` (texte prêt) si la table est aidée ; côté possédé, une note `sceau` de plus et deux cartes « La Poignée de Main » (`CardV.flavor` porte sa ligne d'ambiance).
- Outils : `node outils/flipbooks.js <Art/Cards> fez` (planches des porteurs), `node evtsheet.js <contact.jpg> <Art/Cards>` (toutes les cartes d'événements), `node menukit.js <Art/UI> <Art/Decors>` (la pièce), `node mockshot2.js <sortie.png> fez2` (la maquette), `node outils/one.js <sortie.png> <nom,nom…> [t]` (une ou plusieurs cartes côte à côte).

### « Tu es possédé » (7 décembre, 19 h 05)

Maquette `ArtDirection/interface-v2/possession.png` (`node mockshot2.js <sortie.png> possession2`). Même construction que l'événement, sur la scène assombrie à 90 % : la carte du Possédé à gauche (largeur 500, à 340 × 170), à droite un ruban rouge « LE SORT EST TOMBÉ SUR TOI » (930..1690 × 150..242), la phrase en crème 32 px, un filet, trois lignes avec un petit dessin (œil, crâne, couronne) à partir de y 520 tous les 84 px, une note en gris clair à y 800, et la languette verte « j'accepte » au bord droit (y 950, libellé en crème). Pas de barre du haut.

### Cartes par classe
Les cadres `carte_cadre_<classe>` sont redessinés (mêmes zones, donc rien à changer dans le code) : planche `ArtDirection/cartes-de-classe/cadres_par_classe.png`.

## Un décor par combat

`decors.js` dessine les trente décors de combat (`window.inkUI.fightDecor(ctx, 'ch1_a', phi, f)`), `fightdecor.js` les exporte :
`node fightdecor.js ../../Unity/Assets/_Project/Resources/Decors /tmp/controle` (12 images de 960 x 540, 4 x 3, 6 images par seconde ; passer ensuite `pngquant` pour alléger). Détail dans `Docs/BESTIAIRE.md`, section 6.

## Les coups du Paradis (7 décembre, nuit)

Demande de Loïc : « de superbes et incroyables animations quand c'est le moment des ennemis de faire des dommages ». Quand un ange frappe, on ne voit plus seulement un nombre : un coup dessiné à l'encre s'abat sur la carte du héros visé.

- Dessins : `strikes.js` (`window.drawStrike(ctx, nom, image)`), planches : `outils` `strikesheet.js <dossier>` écrit `Unity/Assets/_Project/Resources/Strikes/coup_<nom>.png`. Aperçu animé : `strikevideo.js`.
- Six coups de plus depuis (même format) : `faux` (elle balaie la carte et la fend en biais), `fleche` (une mire se resserre, la flèche se plante et vibre), `tampon` (il s'abat et laisse sa marque rouge), `gomme` (trois passages, il ne reste que du blanc), `etoile` (une étoile tombe en biais et s'écrase), `vague` (un mur d'eau se lève et s'abat). Liste complète : `FlowContent.StrikeNames`.
- Neuf coups : `main` (la grande main du ciel s'abat à plat), `machoire` (deux rangées de dents se referment), `rayon` (un œil s'ouvre au-dessus et foudroie), `glaive` (une épée tombe, se plante, vibre), `trompette` (elle entre par le coin et souffle la carte), `plumes` (une volée de plumes tranchantes), `roue` (une roue bordée d'yeux roule sur la carte), `corde` (un nœud coulant descend, serre, tire), `calice` (le vin noie la carte : Melchisédech).
- **Un ange, un coup** (Loïc, 24 décembre : « l'épouvantail met des coups de main, il devrait mettre un truc particulier par rapport au fait que c'est un épouvantail »). Dix-neuf coups de plus, tirés de la carte de chaque ange, dans `strikesanges.js` (à charger après `strikes.js`) : `fourche` (Épouvantail), `note` (Choriste), `cisailles` (Jardinier), `mille_yeux` (Gabriel), `aplomb` (Delta), `compte` (Guetteur), `projecteur` (Luminaire), `croissant` (Lune), `verre` (Braise), `fruit` (Raccrocheur), `harpe`, `ecriteau` (Piquet), `miroir` (Reflet), `livre` (Papesse), `epee_feu` (Vivant), `rature` (Greffier), `rideau` (Guichetier), `couverts` (Convive), `cloche` (Tablée).
  - Aucun coup ne sert à deux anges : l'essai `Chaque_ange_a_son_coup` échoue si un nouvel ange n'a pas le sien. Table : `FlowContent.Strikes`.
  - Planches : `node strikesheet.js <dossier> [contact.jpg] anges` (bords fondus). Aperçu : `node strikevideo.js <dossier d'images> anges`.
  - Dans le jeu : chaque coup a son bruit (`CombatScreen.StrikeSounds`), les planches des anges du combat se chargent d'avance (`PreloadStrikes`), essai au clic : lot `AN` (captures `ArtDirection/coups-anges/unity_ange_*`).
- Planche : 4 colonnes × 4 lignes, 16 images de 640 × 800, lues ligne par ligne, à 12 images par seconde. Fond transparent. **La carte visée occupe la boîte x 195 à 445, y 275 à 665 de l'image** (centre 320 × 470) : poser l'image pour que cette boîte recouvre la carte du héros (échelle = largeur de la carte ÷ 250). **L'impact est à l'image 5.**
- Quel ange donne quel coup : la vue le dit, `foes[i].strike` (un héros visé) et `foes[i].strikeAll` (toute la table) ; table dans `FlowContent.StrikeOf`.
- Mise en scène d'un coup (à l'événement `Damaged` dont l'acteur est un ange, vfx `coup_ange`) :
  1. Élan, 0,35 s : la scène s'assombrit de 20 %, l'ange avance de 24 px vers la table et joue son action.
  2. Le coup part (images 0 à 4), ancré sur la carte du héros.
  3. Impact (image 5) : arrêt sur image de 0,09 s, secousse de l'écran selon les dégâts (6 px sous 10, 12 px jusqu'à 20, 18 px au-delà), un éclair clair d'une image, la carte du héros s'écrase (1,07 × 0,92) puis recule de 14 px, poussière, et le nombre de dégâts claque en grand (1,5 fois sa taille pendant une image). **C'est à ce moment, et seulement là, que joue l'effet d'encre de la classe du héros** (griffures du Rat, flaque noire du Crapaud…) : voir plus bas.
  4. Si l'Armure a tout absorbé : pas de recul ni d'effet de classe, des fissures bleues sur le bouclier et le nombre en bleu.
  5. Coup sur toute la table : le même coup sur chaque héros, en cascade (0,08 s d'écart). Plusieurs coups de suite : le coup rejoue, deux fois plus vite à partir du deuxième.
  6. `corde` : la carte du héros est soulevée de 40 px à l'impact. Un clic ou Espace accélère tout (× 3).

## Les effets d'encre des héros : quand ils sont touchés, plus quand ils frappent

Demande de Loïc (7 décembre, 21 h 05) : « les animations de griffure par exemple sur le rat ou le halo noir en rond sur le crapaud c'est bien pour quand il REÇOIT des dommages, pas quand il en donne ».

- `CombatScreen.ShowClassVfx` ne part plus quand un héros joue une carte. Il part quand ce héros **perd des PV** (pas quand son Armure absorbe tout).
- Rat : griffures. Crapaud : flaque noire en rond. Serpent : encre bleue qui ronge. Hibou : ses rayons dorés ne sont pas une blessure, il reçoit donc les griffures quand il est touché ; les rayons restent pour ses bénédictions (une carte qui vise un allié).
- Quand un héros frappe : son pas en avant et son animation de carte, et l'impact sur l'ange visé (éclat, secousse, nombre). Rien sur lui-même.

## Bulles des mots-clés (7 décembre, nuit)

Demande de Loïc : « quand on passe le curseur sur un terme comme "mue" par exemple il y ait une explication claire de ce que ça fait ».

- Textes : `Deck.Rules.Flow.FlowGlossary` (28 mots). `FlowGlossary.For(texteDeLaCarte)` rend les bulles à montrer (quatre au plus, dans l'ordre du texte), `FlowGlossary.Get("armure")` celle d'une icône d'état. Chaque entrée : `name`, `text`, `classId` (couleur du liseré), `suit` (Présage). À appeler sur un texte de carte ou de règle, pas sur un nom.
- Maquette : `ArtDirection/interface-v2/bulles_mots_cles.png` (script `bulles.js`, textes exportés dans `lexique.json`).
- Carte survolée (main, souvenirs à choisir, comptoir, deck) : les bulles s'empilent à droite de la carte (à gauche si elle est trop près du bord), 318 px de large, 14 px entre deux, papier clair, bord à l'encre, liseré de 8 px à la couleur de la classe, titre en petites capitales (23 px), filet, texte en 19 px. Elles apparaissent 0,15 s après le survol et disparaissent avec lui.
- Dans le texte de la carte, les mots expliqués sont en gras.
- Icônes d'état sous un héros ou un ange (Armure, Force, Affaibli, Entaille, Brûlure, Aveu, Gage, Sonné), cierges du Hibou, jauge de Dîme : la même bulle au survol. Sous un ange, sa règle (`ruleName`, `rule`) s'ouvre de la même façon.

## Reliques, coffre, insigne, Le Pari, un seul tribunal (8 décembre)

Règles du fil combat (`/mnt/project-files/combat/RELIQUES_ET_EVENEMENTS.md`), branchées dans le déroulé (`Deck.Rules.Flow`). Demandes de Loïc : combats très durs, événements qui récompensent fort les bons votes et que le possédé peut réduire ; un seul tribunal par partie, à la moitié du jeu ; Le Guichet expliqué en clair.

- **Un seul tribunal** : à l'hôtel d'entre deux chapitres le plus proche du milieu (après le troisième chapitre sur six, entre les deux chapitres d'une partie courte). Rien à changer à l'écran.
- **Règle en clair** : `evt.rules` (non vide pour Le Guichet), à afficher sous le texte d'ambiance, dans un encadré.
- **Reliques portées** : `seats[i].relics` (id, name, text, classId, insigne), publiques. À montrer en petites pastilles près de chaque joueur (barre du haut pour soi, ligne des autres joueurs), bulle au survol (nom + texte).
- **Le coffre** : `evt.stage == 2`, `evt.relics` = une relique par joueur (`allowed` faux : pas pour ma classe ou déjà portée). Chacun clique celle qu'il veut : `PlayerIntent.Flow(joueur, 23, index)` (`-1` : peu importe). `evt.myRelic` = mon souhait, `evt.votedCount` = combien ont choisi. Deux joueurs sur la même : le sort décide, c'est écrit dans le compte rendu.
- **L'insigne** : `evt.stage == 3`, `evt.relicFor` choisit parmi `evt.relics` (trois) : `PlayerIntent.Flow(joueur, 23, index)`. Les autres regardent.
- **Gâcher** (possédé seul) : `evt.canSpoil` vrai, un petit bouton discret « si on me désigne, je gâche (1 Dîme) » : `PlayerIntent.Flow(joueur, 24, 1)`, `0` pour revenir dessus ; `evt.spoil` = son choix du moment. Personne d'autre ne doit le voir.
- **Le Pari** : un vote ordinaire à patte levée (`evt.beforeCombat` vrai), le combat suit aussitôt. Pendant ce combat `combat.wager` est vrai : l'afficher (un jeton « Pari tenu » dans la barre du haut). Clés d'effet : `pari`, `pari_gagne`.
- **Souvenirs offerts par un événement** (L'Offrande) : l'écran des souvenirs s'ouvre comme après un combat.
- **Tant que les écrans du coffre et de l'insigne n'existent pas** : `ArcanaAuthority.RelicScreens = false` (réglage de départ) fait distribuer les reliques toutes seules, personne n'est bloqué. Passer à `true` quand les deux écrans sont faits.
- Dessins des reliques : `Resources/Relics/<id>.png` (256 × 256, fond transparent, un objet par relique ; sources `relics.js`, `relicsheet.js`, planche `ArtDirection/reliques/planche_reliques.png`).
  - Pour en ajouter une sans réécrire les autres : `node relicsheet.js <planche.png> <dossier> 256 <id>` n'écrit que cette image (la planche, elle, est refaite en entier). Fait ainsi le 11 décembre pour le trophée de la Révélation, `diable_par_la_queue` : un bout de queue de diable cloué sur un écusson de bois, comme un trophée de chasse.

## Fioles (8 décembre)

Les fioles sont les potions du jeu : un objet à usage unique, gardé d'un combat à l'autre, trois poches par joueur. Les règles sont dans `Deck.Rules.Arcana` (ArcanaFioles.cs), le déroulé les expose ainsi :

- **Ce que la vue donne.** `seats[i].fioles` (publiques, avec `slot`, `id`, `name`, `text`, `aim`, `rare`, `louche`) et `seats[i].fioleSlots`. En combat, `combat.heroes[i].fioles` porte les mêmes, avec `usable` vrai pour mon héros quand je peux m'en servir. `aim` : 0 pas de cible, 1 on la lance sur un ange, 2 un héros la boit (soi ou un allié).
- **Les gestes.** `UseFiole = 25` (en combat, à son tour : a = poche, b = cible, id d'unité), `PassFiole = 26` (hors combat : a = poche, b = joueur), `DropFiole = 27` (hors combat : a = poche). Dans Unity : `PlayerIntent.Flow(joueur, 25, poche, cible, -1)`.
- **Les lignes du compte rendu.** `kind = "fiole"`, publiques : `vfx = "fiole_trouvee"` après un combat gagné (`actor` = celui qui la reçoit, `key` = id de la fiole), `vfx = "fiole_donnee"` quand on la tend hors combat. En combat, le moteur émet `Buffed` avec `vfx = "fiole"` ou `"fiole_louche"` et la phrase « X fait boire … à Y ».
- **Le comptoir.** Deux articles `kind = "fiole"` chez le Colporteur (`id`, `name`, `text`, `price`, `rare`, `louche`), achetés avec `Buy` comme une carte ; refusé si les poches sont pleines.
- **À l'écran (proposition).** Trois petits flacons sous le portrait de chaque joueur (les miens cliquables : clic puis cible si `aim` vaut 1 ou 2), bulle au survol avec le nom et le texte, liseré violet pour une fiole louche. Une fiole lancée part en cloche vers l'ange et éclate en tache d'encre ; une fiole bue monte en bulles sur la carte du héros. Images : `Resources/Fioles/<id>.png` (17 flacons, 256 × 256, fond transparent), dessinés par `fioles.js` (`window.drawFiole(ctx, id)` dans un carré de 200), exportés par `node fiolesheet.js <contact.png> <dossier> 256` ; planche avec noms et effets : `node fioleplanche.js <sortie.png> <catalogue.json>` (ArtDirection/fioles/planche_fioles.png).

## Les coups des héros (8 décembre)

Le pendant des coups du Paradis : quand une carte d'un héros touche un ange, le coup se dessine à l'encre par-dessus la carte de l'ange. Treize coups : `lame`, `lancer` (Rat), `langue`, `epee`, `choc` (Crapaud), `bec`, `lumiere`, `ombre` (Hibou), `crocs`, `venin`, `feu` (Serpent), `coup` (tout le reste : fiole, relique, carte neutre), `presage` (l'œil qui marque). Depuis le 13 décembre (retour de Loïc : le Chien mordait avec la gueule bleue du Serpent), le Chien et le Poisson ont les leurs : `patte` (la patte s'abat à plat, laisse son empreinte et quatre griffures ; coup par défaut du Chien), `morsure` (sa tête à casquette à hélice arrive de la gauche, mord, secoue, lâche : trous des dents ; ses morsures, clé `morsure_chien`), `nageoire` (la queue jaune gifle la carte, l'eau gicle ; coup par défaut du Poisson), `bulle` (une bulle grossit et éclate ; ses bulles qui éclatent, clé `bulle`), `vague` (une vague se brise sur la carte ; cartes d'eau et clé `peche`).

- **Les cinq cartes de L'Enlèvement (21 décembre)** : `rayon`, `tracteur`, `signal`, `sonde`, `implant` (retour des bêta-testeurs : elles n'avaient pas d'animation). `tracteur` vient d'une ligne `Weakened`, `sonde` d'une ligne `Probed`, `implant` de la ligne `CardPlayed` (il se pose sur celui qui le joue).
- **Planches** : `Resources/Hits/touche_<nom>.png`, 4 × 3, 12 images de 640 × 800, **15 images par seconde**, impact à l'image 3. Même repère que les coups des anges : la carte visée occupe x 195..445, y 275..665 (centre 320 × 470). Les héros sont à gauche, les coups arrivent par la gauche. Sources : `hits.js` (`window.drawHit(ctx, nom, image)`), `hitsheet.js <dossier> [contact.png]`, `hitvideo.js <dossier>` (aperçu : /mnt/project-files/vfx/coups-des-heros.mp4).
- **Quel coup** : chaque ligne du journal `Damaged` ou `MarkApplied` d'un héros sur un ange porte `hit` (FlowEvent.hit), déjà choisi par les règles : `FlowContent.HitOf(carte, classe, enOmbre)` (la carte d'abord, sinon la classe ; le Hibou en Ombre griffe). Vide : rien à dessiner.
- **Mise en scène** (comme dans la vidéo) : le héros avance d'un pas (déjà fait), la planche démarre 0,2 s avant l'instant du coup pour que son image 3 tombe pile dessus ; à l'impact : éclair clair de 1 image sur l'écran, la carte de l'ange recule de 22 px vers la droite et s'écrase un peu (0,92 × 1,06) puis revient en 4 images, secousse de l'écran (16 px, 24 px à partir de 15 dégâts), le nombre grossit d'un coup (× 1,5) puis retombe. Plusieurs touches de la même carte : une planche par touche, décalées de 0,18 s. Coup sur tous les anges : la même planche sur chacun, décalée de 0,08 s.
- **Ne pas confondre** avec les effets d'encre de classe (griffures, flaque, halo) : eux ne partent que quand un héros perd des PV.
- **Blessures qui ne viennent pas de la carte posée** (cierge rouge qui brûle en fin de tour, souffle, combustion, pouvoirs permanents) : les règles lisent la clé d'effet de la ligne avant la dernière carte (`FlowContent.HitOfKey` : cierges et combustion = `feu`, souffle noir = `ombre`, ouroboros = `venin`, mat et doigts = `lancer`, marée = `choc`). Rien à faire côté écran : `hit` est déjà le bon. Le Grand Arcane et la saisie du Gage n'ont pas de `hit` (ils ont leur propre effet), ne pas leur en inventer un.

## Les coups du révélé (18 décembre)

Demande de Loïc du 18 décembre : « ça serait bien que chaque héros en mode révélé ait des animations de combat plus spectaculaires et propres à chaque héros ». Pendant le duel de la Révélation, les cartes du révélé frappaient avec les mêmes planches que le héros loyal. Elles ont maintenant douze coups à elles, deux par héros, aux couleurs des cartes démoniaques (corps sombres, yeux jaunes fendus, cornes crème, vermillon) :

| Héros | Coup de tous les jours | Grand coup |
| --- | --- | --- |
| Rat | `rat_queue` La Queue du Diable : la queue fourchue claque deux fois en croix, puis sa pointe se plante | `rat_eclipse` Les Couteaux de l'Éclipse : son éclipse monte, cinq couteaux en tombent en éventail |
| Crapaud | `crapaud_fleau` Le Fléau : sa langue fait tournoyer une boule à pointes et l'abat | `crapaud_epee` L'Épée du Gouffre : l'épée géante tombe du ciel, le sol se fend et crache des flammes noires |
| Hibou | `hibou_serres` Les Serres : deux pattes empoignent la carte, la secouent et la lacèrent | `hibou_regard` Le Regard : deux yeux immenses s'ouvrent dans le noir, leurs rayons se croisent sur la carte |
| Serpent | `serpent_gueule` La Gueule : la gueule cornue se referme sur la carte, de haut en bas | `serpent_etreinte` L'Étreinte : son corps s'enroule trois fois et serre par à-coups |
| Poisson | `poisson_abysse` La Lanterne des abysses : une petite lumière, puis la gueule d'une baudroie | `poisson_maree` La Marée noire : une vague d'encre pleine d'yeux s'abat |
| Chien | `chien_os` L'Os du Jugement : un os énorme s'abat comme une massue, la carte reste sonnée | `chien_cerbere` Cerbère : trois têtes cornues mordent chacune à son tour |

- **Planches** : `Resources/Hits/touche_revele_<nom>.png`, **5 × 4**, 20 images de 640 × 800, 15 images par seconde, **impact à l'image 6**. Même repère que les coups des héros (carte visée x 195..445, y 275..665, le coup arrive par la gauche ; le jeu retourne la planche quand il vient de la droite). Les quatre bords de chaque image sont fondus (90 px du côté d'où vient le coup, 60 ailleurs) : ces coups sortent du cadre, et le bord tomberait sinon net sur la carte voisine. Sources : `hitsrevele.js` (`window.drawRevealedHit(ctx, nom, image)`), `hitsrevelesheet.js <dossier> [contact.jpg] [noms] [carte visée] [images]`, `hitsrevelevideo.js <dossier d'images>` (aperçu : /mnt/project-files/revele/coups-du-revele.mp4, planche /mnt/project-files/revele/les-douze-coups-du-revele.jpg).
- **Lequel** : `FlowContent.RevealedHitOf(classe, hit, dégâts, vfx)` (test « Le_revele_a_deux_coups_a_lui_par_heros »). Le grand coup part sur les cartes les plus typées (Rat : ce qui se lance ; Crapaud : l'épée et ce qui écrase ; Hibou : la lumière ; Serpent : le crachat et le feu ; Poisson : l'eau qui déferle ; Chien : ce qui mord) ou dès 12 dégâts en une touche (`RevealedBigHit`). Rien de changé pour une marque, ni pour une blessure qui ne vient pas de la carte posée (cierge, souffle, morsure qui saigne : `HitOfKey`).
- **À l'écran** (`CombatScreen.Hits.cs`) : le choix se fait à l'écran, sans rien changer aux lignes des règles (`hit` reste le coup de la carte). Il faut que le coup vienne de la carte démoniaque (son corps chez la table, sa carte de héros chez lui : clé d'unité « :demon: »). Seule la **première touche** de la carte sur chaque cible prend le coup du révélé ; les touches suivantes gardent le petit coup, 0,18 s plus tard. Les ombres des héros loyaux, chez le révélé, gardent les coups ordinaires.
- **Mise en scène** : la planche démarre 0,4 s avant l'impact. À l'impact : **pas d'éclair** (Loïc les a fait retirer), recul de 34 px et écrasement (0,88 × 1,09) en 6 images, secousse 26 px (34 dès 15 dégâts) pendant 0,4 s. **Répliques** aux images où la planche frappe encore (`RevEchoes` : `rat_queue` 8 et 10, `rat_eclipse` 7 et 8, `crapaud_fleau` 8, `hibou_serres` 10, `serpent_etreinte` 8 et 10, `chien_cerbere` 8 et 10) : petit recul de 14 px, secousse 12 px. En duel, le moment du révélé dure jusqu'à la fin de sa planche (0,93 s après l'impact).
- **Essai au clic** : lot TR. Le coup du révélé chez la table doit être une planche de son héros (`DebugRevealedHits`, `DebugLastRevealedHit`), le coup d'une ombre chez lui n'en pose aucune, puis les douze planches sont jouées une à une sur un héros (`DebugPlayRevealedHit`) avec trois captures chacune : `unity_revele_<nom>_1_elan.png`, `_2_impact.png`, `_3_apres.png`.

## Piles consultables et texte « en Ombre » (8 décembre)

- `combat.drawPile` (ma pioche, rangée par nom : l'ordre reste caché), `combat.discardPile`, `combat.exhaustPile` : des listes de cartes comme `deck`. À l'écran : un clic sur le paquet de pioche, la défausse ou le petit tas des cartes parties ouvre la même grille que le deck (touche D), avec le titre et le nombre de cartes.
- Depuis le 24 décembre : `hand[i].fallsOn` (l'ange sur qui la carte tombera, tiré d'avance) et `foes[i].shadowBy` (le Hibou dont l'Ombre le désigne). Écran : `CombatScreen.OwlShadow.cs` (sceau `Ui/designe_sceau` dans le coin haut droit, le gauche étant au portrait du héros choisi ; bord d'encre, lueur au survol). Illustrations d'Ombre : `S.<id>_ombre` dans `cardart.js`, exportées en `CardArt/<id>_ombre.png` (`node artsheet.js contact.png dossier 1.5 <ids>`) ; l'essai `HibouOmbreTests` refuse une carte changée par l'Ombre qui n'a pas la sienne. Sceau et pastille : `etats.js`. Le portrait du Hibou change aussi : une planche par tenue, `CardFlips/flip_hibou<tenue>_ombre.png` (`node flipbooks.js <dossier> only=hibou_ombre,hibou_fez_ombre,hibou_bicorne_ombre,hibou_robot0_ombre,hibou_robot2_ombre,hibou_robot3_ombre`, palette de 128 couleurs), mêmes gestes que la planche de Lumière ; l'écran les échange (`OwlPortrait`) et l'ancienne brûle par-dessus. Une nouvelle tenue de combat du Hibou a besoin de la sienne (`shadowNames` dans `cards.js`).
- `hand[i].shadowText` : pour le Hibou en Ombre, ce que la carte fait vraiment (« En Ombre : 15 dégâts à l'ange désigné. »). À écrire en violet sous le texte normal, cadre de la carte liseré de violet.

## La fin des anges (8 décembre)

Quand un ange tombe, sa carte ne s'efface plus : elle finit d'une de trois façons, dessinées à l'encre. `plumes` (l'ange éclate en plumes, son auréole tombe, rebondit et roule), `dechirure` (la carte se déchire en deux, pour les anges de papier et de bureau), `encre` (la carte fond en tache noire où deux yeux s'attardent, puis coule en flaque, pour les anges de nuit et de faim).

- **Planches** : `Resources/Deaths/mort_<nom>.png`, 4 × 4, 16 images de 640 × 800, 12 images par seconde, même repère de carte que les coups. Sources : `deaths.js` (`window.drawDeath(ctx, nom, image)`), `deathsheet.js`, `deathvideo.js` (aperçu à la fin de /mnt/project-files/vfx/coups-des-heros.mp4).
- **Laquelle** : `foes[i].death` dans la vue du combat (`FlowContent.DeathOf(id de l'ange)`).
- **Mise en scène** : à la ligne `FoeDied`, la planche démarre 2 images après l'impact du dernier coup ; la carte de l'ange disparaît à l'image 1 de la planche (l'image 0 la recouvre d'un éclat) ; sa barre de vie, sa bulle d'intention et ses icônes s'effacent en même temps. Le mot « COUP DE GRÂCE » et le son existants restent. Les autres anges ne se resserrent qu'une fois la planche finie.

## La collection (8 décembre)

Un écran pour feuilleter tout ce que le jeu contient, comme la bibliothèque de cartes des jeux de deck. Il sert à apprendre les cartes des autres classes, à rêver d'une carte rare, et à relire la règle d'un ange.

- **Données** : `ArcanaGame.CodexOf()` (sans partie, pour le menu d'accueil) ou `game.Codex()` : `classes[]` (nom, animal, PV, mécanique, don de départ, `cards[]` rangées de la plus courante à la plus rare), `neutral[]` (cartes communes à tous et malédictions), `boss[]` (cartes de Melchisédech), `relics[]`, `fioles[]`, `foes[]` (nom, PV, `ruleName`, `rule`, `chapter`, `elite`, `boss`, `strike`, `death`), `keywords[]` (le lexique des bulles). Tout est du texte prêt à afficher.
- **Où** : un bouton « Collection » au menu d'accueil et dans le menu Échap. Pendant une partie, l'écran est le même pour tous : il ne dit rien de la partie en cours.
- **Écran** : la grille du deck déjà faite, avec une rangée d'onglets à l'encre en haut : Rat, Crapaud, Hibou, Serpent, Pour tous, Melchisédech, Reliques, Fioles, Anges, Lexique. Pas de panneau plein ni de liste de boutons : papier clair, onglets soulignés d'un trait, l'onglet ouvert à la couleur de la classe.
  - Cartes : les vraies faces (cadre de classe, illustration `CardArt/<id>`, pierre de rareté), mêmes bulles de mots-clés au survol ; un petit titre de rareté sépare les rangées (Départ, Commune, Peu commune, Rare, Légendaire, Mythique, Souvenir interdit, Jetons). Clic droit : la carte améliorée (`upName`, `upText`, `upCost`).
  - Reliques et fioles : l'icône (`Relics/<id>`, `Fioles/<id>`), le nom et le texte dessous, en grille de quatre colonnes.
  - Anges : leur carte animée, PV, nom de la règle en gras et sa phrase ; rangés par chapitre. Au clic, l'ange joue son coup (`strike`) puis sa fin (`death`) sur place, pour le plaisir.
  - Lexique : les mots sur deux colonnes, avec leur pictogramme.
  - **Comment jouer** (ajout du 8 décembre au matin) : un onglet de plus, le premier de la rangée, ouvert par défaut quand on vient du menu d'accueil. `howTo[]` : neuf petites pages (titre, trois ou quatre phrases). Les afficher comme neuf billets de papier numérotés, trois par rangée, un peu de travers, chacun avec un petit dessin à l'encre déjà dans le jeu (les quatre cartes des héros, une carte d'ange, l'œil d'un Présage, la sonnette de l'hôtel, un coffre, l'œil de la possession, le carnet, le marteau du tribunal). Pas de défilement : tout tient sur un écran.
- **Maquette** : `ArtDirection/interface-v2/maquette_collection_rat.png` et `maquette_collection_hibou.png` (script `collection.js <sortie.png> <catalogue.json> [classe]`, catalogue = `dotnet run --project Sim -- arcanes json`). À droite des cartes de départ, une note dit la façon de jouer de la classe (`mechanic`, `mechanicText`), avec un trait à sa couleur.
- **Test des règles** : « La_collection_montre_tout_le_jeu_sans_rien_dire_de_la_partie ».

## Les indices à l'écran (8 décembre)

Demande de Loïc du 7 décembre : des mini-jeux qui donnent à chacun des indices sur le possédé, à débattre au moment du vote. Les règles sont faites (Docs/INDICES.md, `ArcanaGame.Clues.cs`) et se jouent déjà dans la démo du navigateur (`Docs/demo/indices.js`, à lire pour le déroulé exact). Il manque les écrans du jeu ; quand ils marchent, passer `ArcanaAuthority.CluesEnabled` à `true`.

Maquettes dans la DA du jeu : `ArtDirection/indices/maquette_veillee.png` et `maquette_deux_envoyes.png` (script `indices.js <sortie.png> <veillee|envoyes>`). Captures de la démo du navigateur, pour le contenu seulement (pas pour le style) : `ArtDirection/indices/demo_*.png`.

Règle d'or pour ces écrans : papier clair, les quatre cartes des héros en rang au milieu, des **billets de papier un peu de travers** à la place des boutons, des jetons ronds, jamais de panneau plein ni de liste de boutons. Le Lecteur garde sa bande en bas.

- **Épreuve** (`phase` 7, `view.trial`, geste `TrialAct` = 18, micros ouverts) : titre et texte en haut (`trial.title`, `trial.text`), `trial.options` pour les choix, `trial.iAct` dit si c'est à moi, `trial.votedCount` combien ont joué.
  - `tronc` : un tronc de bois dessiné au milieu ; je glisse de 0 à `trial.maxPick` pains (petits jetons à cliquer, a = le nombre). Une ligne dit de qui je verrai la patte (`trial.witnessOf`).
  - `corde` : étape 0, chacun montre deux joueurs (clic sur deux cartes, a = joueur) ; étape 1, les deux encordés (`trial.roped`, reliés par une corde dessinée) choisissent deux billets : tenir (a = 0) ou lâcher (a = 1). Les autres voient « ils choisissent ».
  - `question` : la question de la Taupe, la réponse est un joueur (clic sur sa carte, a = joueur).
  - Les deux envoyés (`garde_manger`, `consigne`, `etabli`) : étape 0 comme la corde ; étape 1, chaque envoyé voit ses deux jetons (`trial.tiles` : 1 Pain, 0 Cendre) en grand et en pose un (a = 0 ou 1 : la place du jeton). Le jeton de l'autre apparaît face cachée dès qu'il est posé, puis les deux se retournent ensemble. Voir la maquette.
- **Veillée** (`phase` 8, `view.vigil`, micros coupés) : lavis bleu très léger, lune, les quatre cartes. Je clique deux joueurs (cercles d'encre numérotés 1 et 2), puis un billet : la Pesée (`VigilAsk` = 19, a = 0, gratuite, `vigil.peseesLeft`) ou le Flair (a = 1, coûte un bon, `vigil.flairsLeft`), b et c = les deux joueurs. La réponse arrive comme une fiche qui se glisse dans le carnet à droite (`view.fiches`, les plus récentes en haut). « Je dors » (`VigilReady` = 21) : un mot souligné à côté d'une bougie qu'on souffle. Pour le possédé seulement : un troisième rang de billets sombres, ses tours (`vigil.tricks`, `vigil.tricksLeft`, geste `VigilTrick` = 20, a = le tour, b = le joueur visé).
- **Au matin** : le registre de la Taupe (`view.register`, quand `known`) : une grande feuille de registre posée sur la table, une ligne par joueur (dégâts, aide, énergie laissée, cartes louches, PV perdus) et ses phrases (`register.lines`) ; si `register.retouched`, une tache « encre fraîche ».
- **Carnet** : une petite icône de carnet dans la barre du haut dès que `view.clues` est vrai, avec le nombre de fiches ; au clic, mes fiches en billets. À garder accessible pendant tous les votes (chemin, événements, tribunal) : c'est là qu'elles servent.
- **Tribunal, dépositions** (`tribunal.stage` 0, geste `Depose` = 22) : chacun pose un billet face cachée devant sa carte : une de ses fiches (a = son `index`), une fiche qu'il écrit lui-même (a = -2, `pts` = genre, joueur, joueur, réponse : mêmes billets que la Veillée) ou « rien à déclarer » (a = -1). À l'étape 1, toutes se retournent en même temps (`tribunal.depositions`), puis le vote habituel.
- **Sons et voix** : clés du Lecteur `epreuve_<id>`, `veillee`, `depositions` (muettes tant qu'aucune réplique n'est enregistrée : ne pas bloquer dessus).

## Éclats de carte (8 décembre)

Deux petits effets pour que gagner une belle carte ou en améliorer une se sente. Planches `Resources/Eclats/<nom>.png`, 4 × 3, 12 images de 640 × 800, 15 images par seconde, temps fort à l'image 3, même repère que les coups (la carte occupe x 195..445, y 275..665). Mêmes réglages d'import que `Resources/Hits`. Sources : `eclats.js` (`window.drawEclat(ctx, nom, image)`), `eclatsheet.js` ; aperçu `ArtDirection/vfx/planche_eclats.png`.

- **`eclat_rare`** (rayons et étoiles, dessinés en blanc cerné d'encre pour être **teintés**) : quand une carte peu commune ou plus rare apparaît à l'écran du butin (« Un souvenir revient »), au comptoir ou dans un événement, la planche joue derrière puis devant elle, teintée à la couleur de sa rareté (les mêmes couleurs que le cartouche : peu commune vert, rare bleu, légendaire or, mythique vermillon). Rien pour une carte de départ ou commune. Légendaire et mythique : planche 1,25 fois plus grande, jouée deux fois de suite, la carte tressaute (1,06 au plus) et un son plus riche. Les cartes arrivent une par une (0,12 s d'écart), la plus rare en dernier. **Peu commune** (reprise du 8 dÃ©cembre) : planche Ã  0,8 de sa taille, jouÃ©e une seule fois, toujours **derriÃ¨re** les cartes (elle ne repasse pas devant et ne couvre jamais le texte d'une carte voisine), opacitÃ© 0,7 ; rare, lÃ©gendaire et mythique inchangÃ©s.
- **`amelioration`** (trait de lumière, « + » doré tamponné, petits « + » qui montent) : quand une carte est améliorée (Carole Hotel, événement), la planche joue sur la carte ; le texte passe de l'ancien au nouveau à l'image 3, avec le son de tampon.
- **Voile des écrans de butin** : sur « Victoire », « Un souvenir revient » et « Une amélioration offerte », le fond est aujourd'hui voilé de sombre. Le remplacer par le voile de papier clair déjà utilisé pour la grille des piles : Loïc veut des écrans clairs.

## L'enquête à l'écran (8 décembre, suite)

Retours de Loïc du 8 décembre au matin : « il manque le côté enquête pour découvrir qui est le traître » et « je ne comprends pas le truc des miettes ». Les règles ont changé (Docs/INDICES.md, sections 1, 2 et « Ajouts du 8 décembre ») : plus de miettes ; après chaque combat gagné, un procès-verbal public et une piste vraie glissée à un seul joueur ; des épingles de soupçon ; un tableau d'enquête. Les écrans des indices déjà faits restent, avec les changements ci-dessous.

Maquette : `ArtDirection/indices/maquette_enquete.png` (script `indices.js <sortie.png> enquete`). Démo du navigateur, pour le contenu seulement : `ArtDirection/indices/demo_enquete-apres-combat.png`, `demo_tableau-enquete.png`.

- **Après chaque combat gagné** (écran de Victoire) : le récapitulatif devient le **procès-verbal**, une feuille de registre un peu de travers : une ligne par joueur, colonnes dégâts, aide, PV perdus, cartes, énergie laissée (`view.reports`, le dernier : `number`, `rows`). Dessous, la ligne publique « La Taupe glisse une piste à <nom> » (`reports[..].holder`, lignes de journal `piste` / `piste_rien`) : un petit billet plié vole vers la carte de ce joueur. Si c'est moi, le billet s'ouvre et je lis ma piste (ligne privée `fiche`, clé `fiche_piste`, et `view.fiches`) avec une phrase : « Dis-la à voix haute, ou raconte autre chose. » Les étiquettes « ENCHAÎNEMENT » et « PLUS GROS COUP » restent, sans rien chevaucher.
- **Épingle** (geste `Pin` = 28, a = joueur, -1 pour retirer ; à tout moment de la partie) : un clic droit sur la carte ou le portrait d'un joueur y plante une épingle à ma couleur ; un second la retire. Tout le monde voit les épingles (`seats[i].pin`, `seats[i].pinnedBy`) : sur les portraits de la colonne de gauche et sur les cartes des héros des écrans de vote. Lignes de journal `soupcon`. Le joueur seul en tête avec deux épingles au moins porte la mention « plus de piste pour lui ».
- **Tableau d'enquête** : il remplace le carnet (même icône dans la barre du haut, ouvrable à tout moment, aussi pendant un combat). Voir la maquette : les quatre cartes en rang avec les épingles ; sous chacune un tampon vert « écarté × n » quand mes fiches l'écartent (`view.board[i].cleared`, privé) ; mes fiches en billets (`view.fiches` ; une fiche de nuit, `nightly`, porte « encre fraîche possible » sur fond plus jaune ; une piste d'après combat porte « piste sûre ») ; à droite le procès-verbal, qu'on feuillette de combat en combat (`view.reports`), avec « La Taupe a glissé la piste de ce combat à <nom> ». Un clic sur une carte du tableau épingle ou retire mon soupçon.
- **Veillée** : la question gratuite n'est plus la Pesée entre deux joueurs. Le billet devient « Une piste de plus » : je choisis un combat parmi les procès-verbaux (petites feuilles « combat n° 2 », « n° 3 »…), geste `VigilAsk` a = 0, b = le numéro du combat ; `vigil.peseesLeft` vaut 0 s'il n'y a encore eu aucun combat (billet grisé). Le Flair ne change pas (deux joueurs, coûte un bon). Possédé : un seul billet sombre, « Retoucher » (`VigilTrick` a = 2, b = joueur) ; « semer » et « s'essuyer » n'existent plus.
- **Registre du matin** : plus de ligne sur les miettes (`register.crumbs` vaut 0, `cleanest` -1 : ne rien afficher pour eux). Garder « encre fraîche » quand `register.retouched`.
- **Dépositions** : « J'en écris une » peut aussi être une piste : `pts = { 3, mesure, forme, n° du combat }` (choisir un combat, une mesure parmi les cinq colonnes, une des quatre formes : pas le premier, pas le dernier, parmi les deux premiers, parmi les deux derniers). Elle n'est acceptée que si elle colle au procès-verbal.
- **Comment jouer** : la page 8 s'appelle maintenant « L'enquête » (le texte vient des règles, rien à faire).

## Assaut général, familiers, la Main de Dieu, trésors (8 décembre, fin de matinée)

Règles du fil combat réunies dans le déroulé (commits 7067c34 et 5e41470). Ce qu'il faut à l'écran :

**Les mots.** Partout « Marque » (plus « Présage ») et « Assaut général » (plus « Grand Arcane »). Les textes viennent des règles ; dans le lexique les identifiants `presage` et `grand_arcane` n'ont pas bougé, seuls leurs noms et leurs phrases ont changé. Nouvelles bulles : `familier`, `morsure_familier`.

**Les quatre cases de l'Assaut, sous chaque ange.** `foes[i].tagged` : quatre cases dans l'ordre Crapaud, Serpent, Hibou, Rat ; ne montrer que celles des classes assises à la table. Case allumée : pastille pleine à la couleur de la classe ; sinon un cercle vide au trait. `foes[i].assaultMissing` : les héros debout qui n'ont pas encore marqué cet ange. Sous les cases, en petit : « manque : Le Rat, Le Hibou ». Quand il n'en manque qu'un, l'écrire à sa couleur et faire battre sa case ; si c'est moi : « il ne manque que toi ». Survol : la bulle `grand_arcane`. Quand l'Assaut part (ligne `GrandArcane`, effet `grand_arcane`, et `hit` = `assaut`) : jouer sur la carte de l'ange la planche `Resources/Hits/touche_assaut.png` (mêmes repères que les autres coups de héros : 4 × 3, 12 images, 15 par seconde, impact à l'image 3 ; quatre traits aux couleurs des héros arrivent ensemble), avec la plus forte secousse du jeu ; les mots « ASSAUT GÉNÉRAL » claquent en travers de l'ange, puis les cases se vident.

**Le familier du Serpent.** `heroes[i].hasFamiliar`, `heroes[i].familiar` (id, name, hp, maxHp, bite, burn, all, text). Trois bêtes bien différentes, animées image par image (demande de Loïc du 10 décembre : « pas juste un jpeg qui bouge pas ») : la **Couleuvre** (petite, verte, ventre crème, nœud papillon rouge, très fière d'elle), l'**Hydre** (motte jaune tachetée à trois têtes qui se chamaillent : la grincheuse, la bêta, la dormeuse) et le **Basilic** (gros, sombre, losanges crème, crête et barbillons de coq, un œil cousu, l'autre qui pétrifie). Une planche par bête : `Resources/Familiers/planche_<id>.png`, 8 × 8 cases de 256 × 256 (2048 × 2048, fond transparent, pieds en 128 × 226), sources `familiersanim.js` (le dessin) et `familiers.js` (l'export : `node familiers.js <dossier> [planche-contact.png]`). Cases : 0–7 repos (boucle calme, 8 i/s), 8–15 fioriture (toutes les 3 à 6 s, au début d'une boucle), 16–27 apparition, 28–37 morsure (les crocs claquent à l'image 5), 38–43 coup reçu, 44–51 nourri, 52–63 mort (dernière case vide) ; les gestes vont à 12 i/s. Il se tient debout sur la carte du Serpent, au-dessus du cartouche du nom (pieds à 16 % du bas de la carte), sa case contre le bord côté anges, haut comme 40 % de la carte du héros : toute sa case reste dans la carte, morsure comprise, pour ne toucher ni le nom, ni la carte voisine, ni l'œil du milieu (retour du PC du 10 décembre ; le lot Q le vérifie). Sous la carte, une petite barre de PV et « Morsure 3 ». Survol : son nom et `text`. Effets (`CombatScreen.Familiar.cs`) : `familier_couleuvre` / `familier_hydre` / `familier_basilic` (il apparaît : œuf qui éclot, motte qui sort d'un trou, crête qui perce le sol ; un ancien familier s'efface à ce moment), `familier_mord` (geste de morsure ; les coups `crocs` sur les anges, lignes suivantes, tombent au claquement des crocs, 5/12 s après le début), `familier_nourri` (il avale, chiffre vert), `familier_encaisse` (il recule et porte le chiffre rouge, à l'instant où le coup de l'ange arrive, pas avant), `familier_tombe` (sa mort : âme qui monte, têtes qui tombent une à une, pierre qui s'effrite), `familier_avale` (il glisse dans la gueule du Serpent). Test au clic : lot Q (`-deck-click-lots Q`), captures dans `ArtDirection/familiers/`.

**La Main de Dieu.** Ennemi `main_dieu` : ajouter `main_dieu` vers `main` dans `GreyboxArt.MonsterCardName`. Six poses, chacune avec sa carte fixe (`Art/Placeholders/carte_<pose>.png`) et sa planche animée (`Art/Cards/flip_<pose>.png`, mêmes repères que les autres, déjà dans `flipbooks.json`) : `main` (5 doigts), `main_4`, `main_3`, `main_2`, `main_poing`, `main_index`. Choix de la pose : si `foes[i].bound >= 0` elle montre un héros, donc `main_index` ; sinon selon `foes[i].counter` (5, 4, 3, 2, et 1 pour le poing). Effets : `doigt_replie` (amount = doigts qui restent : changer de planche avec un petit choc), `poing`, `montre_du_doigt` (target = le héros : jouer sur sa carte la planche `Resources/Strikes/coup_doigt.png`, l'index descend et un cercle rouge pointillé se trace autour de lui ; mêmes repères que les autres coups, 4 × 4, 16 images, 12 par seconde, contact à l'image 5, aucun dégât). Poing fermé, `foes[i].strike` vaut `poing` : planche `Resources/Strikes/coup_poing.png`, à jouer avec une secousse plus forte que les autres coups. Tant que `heroes[i].shown` est vrai, ce héros garde un contour pointillé rouge et l'étiquette « montré du doigt : couvrez-le ». Elle est seule en scène : sa carte peut être 30 % plus grande, au centre.

**Le chemin.** `map.nodes[i].hand` : la Main attend sur ces étapes (toute une colonne, on ne la contourne pas) ; étiquette « LA MAIN ». La main dessinée du chemin se tient au-dessus d'elles. Trois images de la main seule, fond transparent, 512 × 800, poignet en haut (`Art/UI/main_chemin.png` au repos, `main_chemin_levee.png` l'œil rouge, elle prend son élan, `main_chemin_abattue.png` elle vient de frapper ; source `mainchemin.js`) : la poser au-dessus de la colonne, poignet coupé par le haut de l'écran. Quand la table y entre (ligne de journal `main`, clé `main_s_abat`) : la main s'abat sur les pions (une demi-seconde, secousse, pions renversés), puis le combat commence. Le Lecteur a ses répliques (`main_s_abat`).

**Les trésors après un combat.** Événement d'id `tresor` : stage 2 (le coffre, comme le Reliquaire : chacun dit quelle relique il veut), puis stage 3 (un insigne par joueur, l'un après l'autre, `relicFor`). Ce sont les écrans d'événement existants ; il faut seulement vérifier l'enchaînement Victoire, Souvenirs, coffre ou insignes, puis chemin ou hôtel.

**Le procès-verbal.** Deux colonnes de plus, `FightRowV.heldUp` (« a fait attendre l'Assaut ») et `FightRowV.cover` (« a couvert le héros montré »), à n'afficher que si une valeur est non nulle.

**Onze illustrations du Serpent.** `Resources/CardArt/` : oeuf, au_pied, becquee, nid, hydre, restes, donner_de_soi, basilic, ravaler, nichee, charmeur. Depuis le 10 décembre, le familier de ces cartes (et de venin_de_nichee, garde_manger) est une image des bêtes animées du combat (`fam()` dans `cardart.js`, qui lit `familiersanim.js` : `artsheet.js` et `facesheet.js` le chargent ; sans lui, l'ancien dessin vert revient). Aperçus : `ArtDirection/illustrations-cartes/planche_familiers.png`, `ArtDirection/monstres/planche_familiers_seuls.png`, `ArtDirection/monstres/planche_main_de_dieu.png`.

## Intentions expliquées au survol, héros choisi par un ange (11 décembre, soir)

Demandes de Loïc : « on ne comprend pas ce que va faire le boss, on ne peut pas passer la souris dessus pour avoir des explications » ; « pour L'Amoureux il faudrait un symbole avec un cœur ou un portrait cœur de celui qu'il choisit, fais ça pour tous les boss à effet comme lui ».

**Chaque intention s'explique.** `foes[i].intents[j].title` et `.help` : le nom du coup et une phrase complète écrite par les règles (`Rules/Arcana/ArcanaHelp.cs` : qui est visé, combien, ce que ça fait ; pour un « ? », pourquoi on ne le voit pas et qui le voit). La souris sur le dessin ou sur son chiffre ouvre la bulle (`CombatScreen.Flow.cs`, `IntentTip`). `.picto` : la clé du dessin des coups propres à un ange, qui n'avaient qu'un « ? » : `attend` (sablier), `ecluse`, `projecteur`, `tampon`, `rature`, `braise`, `appel` (cloche), `index` → `Resources/Ui/picto_<clé>.png`. `kind` n'a pas changé (les robots comptent dessus). Une intention cachée aux autres mais vue par mon siège (l'Œil de Nuit du Hibou, ou mon propre coup de possédé face cachée) garde son vrai dessin, avec un petit œil dans le coin.

**Le héros choisi.** `foes[i].link` et `.linkHero` : `coeur` (le préféré de l'Amoureux), `miroir` (le modèle d'un Reflet), `regard` (le premier à avoir joué, que le Delta frappe plus fort), `echo` (l'auteur du plus gros coup du tour, que la Voix sans Bouche renvoie) ; `.linkTitle` et `.linkText` : la bulle. Sur l'ange, dans le coin haut gauche de sa carte : le portrait du héros dans un cœur (`lien_coeur_<héros>`) ou dans un rond doré (`lien_rond_<héros>`) avec le petit signe de la règle. Sur le héros, bord gauche de sa carte, sous les étiquettes du haut : un jeton rond avec le même signe. Les deux battent doucement (`CombatScreen.Bonds.cs`). Tout reste dans la colonne de la carte (`DebugBondOverlaps` doit valoir 0).

Images : `node liens.js <dossier>` (formes, signes, dessins des coups : 14 PNG), puis `python3 liens_portraits.py <racine du dépôt>` (les 12 médaillons, portraits du choix des héros découpés dans la forme). Contrôle : test au clic, lot I (`-deck-click-lots I`), captures `ArtDirection/intentions/unity_*.png`.

## Le trophée de la Révélation à l'écran (11 décembre, nuit)

Demande de Loïc : « quand le traître qui se dévoile perd, il faut que les gentils aient un gros bonus, une relique très rare, spéciale, qu'on ne peut avoir que de cette manière ». Les règles donnent « Le Diable par la Queue » (`Rules/Arcana/ArcanaRelics.cs`, `TrophyId`) à chacun des vainqueurs ; l'écran le fête.

**Le moment de gloire.** `UI/CombatScreen.Trophy.cs` : la ligne `trophee` (carte = la relique, source = le vaincu) ouvre une scène de six secondes par-dessus tout (`_topStage`) : la nuit, seize rayons d'or qui tournent, la relique en grand (320 px), « TROPHÉE DE LA RÉVÉLATION », son nom, son effet, sur qui elle a été gagnée, puis le rang des vainqueurs (écusson et nom) et un petit exemplaire qui part vers chacun. Le vaincu lit « Gagné sur toi… Toi, rien. ». Un clic la passe. Pendant la scène, ni raccourci ni bulle dessous, et la cinématique du nouvel hôte attend sa fin (`GreyboxUI`, `_possessionAfterTrophy`).

**La marque.** `RelicV.trophy` : une petite couronne sur un rond d'encre, dans le coin haut gauche de la pastille (barre du haut, colonne des autres) ; la bulle ajoute `RelicV.how` (« Ne se gagne que d'une façon… »). La Collection garde ses 32 reliques en grille et range le trophée à part, tout en bas, sous un titre « Trophée, ne sort d'aucun coffre ».

**L'enjeu dit au possédé.** La bulle du bouton SE RÉVÉLER (`RevealTipText`) et la bulle de Salem `possede_reveler` disent ce que ses vainqueurs gagnent s'il perd.

Contrôle : test au clic, lot TR (`-deck-click-lots TR`), captures `ArtDirection/trophee/unity_*.png` et `ArtDirection/salem/unity_bulle_reveler_trophee.png`.

**Deux retouches après les captures (12 décembre).** Hors combat, les reliques des autres joueurs passent sur la deuxième ligne de leur rangée, après les fioles (`CombatScreen.Top.cs`) : la colonne reste à gauche de x 280 et ne touche plus la feuille du procès-verbal. La bulle de Salem `possede_reveler` tient en quatre lignes, au-dessus de la carte du héros (contrôle chiffré dans le test au clic).

## La feuille des décors d'événements sans bord gauche (12 décembre)

Dans les 37 décors « à feuille » (`Resources/Decors/scene_<lieu>.jpg`), la feuille claire peinte sous la colonne des autres joueurs avait son bord gauche à x 8 à 16. Les fioles de la deuxième ligne de chaque rangée, collées au bord de l'écran (x 6 à 20), étaient à cheval sur ce trait. La feuille sort maintenant de l'écran à gauche : plus de bord gauche, le papier part du bord de l'écran, le ruban adhésif n'a pas bougé.

- Les 37 images ont été retouchées directement, sans nouvel export : entre les rangées 56 et 280, les 20 premières colonnes sont refaites (papier renvoyé en miroir depuis sa droite pour garder le grain, traits du haut et du bas prolongés jusqu'au bord). Le reste de l'image est réencodé avec les mêmes tables (écart mesuré hors de la zone : 48 à 59 dB).
- `scenekit.js` (`FICHE.x0 = -16`) dessine la feuille de la même façon pour un prochain export ; `FICHE.vu` garde l'ancien bord pour l'ombre, le dégradé et le ruban.
- Contrôle : aucune des 37 images n'a plus de trait sombre à x 11 entre les rangées 100 et 270 ; planches des coins regardées une à une.

## Le menu principal est le Livre (12 décembre)

Demande de Loïc : « l'écran du menu principal soit le livre, qu'on clique sur l'œil pour ouvrir le livre et qu'on choisisse si on veut jouer seul ou à plusieurs », puis le choix des héros, l'intro, la cinématique qui désigne le possédé, et le jeu.

- `livremenu.js` (`node livremenu.js <Resources> [maquettes]`) dessine cinq pièces : `Decors/menu_table.jpg` (la table), `Ui/livre_couverture.png` (le plat de la couverture, 948 x 1056 : la moitié droite du livre ouvert, son coin en (960, 12), le dos à gauche, l'œil sans pupille en (489, 446)), `Ui/livre_tranche.png` (l'épaisseur du livre fermé, 980 x 1096, même coin), `Ui/livre_pupille.png` (la pupille qui suit la souris), `Decors/livre_ouvert.png` (le cadre du livre ouvert, 1920 x 1080, pages transparentes de (40, 30) à (1880, 1046), pli à x 960). Deux maquettes : `menu_livre_ferme`, `menu_livre_ouvert`. La table est depuis le 24 décembre celle de `menutable.js` (`node menutable.js <Resources/Decors> [maquette.png <capture>]`) : velours bordeaux, cartes, bougie, clé de la 145 ; la flamme et sa lueur sont vivantes dans le jeu.
- `TitleMenu.Book.cs` : au lancement le Livre est fermé (page `Cover`), réduit à 0,82 au milieu de la table ; l'ancien écran de démarrage est réduit à la place des deux pages, le titre et les cinq choix tiennent sur la page de gauche (milieu x 500, choix à y 590 + 58 par ligne). S'il manque un dessin, l'écran de démarrage s'affiche comme avant.
- L'ouverture (demande du 12 au soir : « il faut qu'il s'ouvre comme un livre pour arriver sur le menu »), 1,7 s : on tire le livre devant soi (0 à 0,5 s), la couverture tourne autour du dos en perspective (0,18 à 1,25 s ; `BookLeaf.cs`, un ruban de 24 colonnes, caméra à 3 200 px) et se pose à gauche, où son revers est la moitié gauche de la double page (le fond peint et le cadre) ; puis on se penche (1,15 à 1,65 s) jusqu'à la double page plein écran. Pendant ce temps la scène vit dans une découpe (`RectMask2D`) : la page de droite seule tant que la couverture est en l'air. Ombres : celle du livre sur la table (pièce douce faite par le code), celle de la couverture levée sur la page de droite. Échap joue l'inverse en 1,35 s ; un clic ou une touche achève le mouvement. Bruits : `Audio/Sons/livre_ouvre.wav` et `livre_ferme.wav` (`cinematiques/son_livre_menu.py`, calés sur ces temps).
- `livreouvre.js` (`node livreouvre.js <Resources> <sortie> [fps]`) : la même ouverture hors d'Unity, mêmes nombres (les triangles en WebGL, comme le jeu ; les ombres mélangées en espace linéaire) : planches de l'ouverture et de la fermeture, film `livre_ouvre.mp4`. À relancer si on change un nombre dans `TitleMenu.Book.cs`.
- `GreyboxUI.Films.cs` : l'intro part au début de la partie, avant la cinématique de la possession, qui attend sa fin (ou qu'on la passe) ; le rôle du possédé ne se lit qu'après.
- Contrôle : `-deck-title-shots` (captures `unity_couverture.png`, `unity_livre_s_ouvre_1.png` à `_5.png` à 0,45, 0,72, 0,84, 1 et 1,4 s, `unity_livre_se_ferme.png`, `unity_demarrage.png` ; lignes « [TITRE] le Livre s'ouvre … couverture à N° »).

## Fioles bien visibles, « Bois-moi » (13 décembre)

Demande de Loïc : les fioles (les seuls objets à usage unique du jeu) « ne sont pas assez visibles, peut-être mettre une note quand on en a un ». Avant : des icônes de 40 px sur la barre sombre, confondues avec les pastilles des reliques ; rien ne signalait une fiole reçue ; la rangée « fioles trouvées » de la feuille du combat se chevauchait ; au combat final, l'écran ne laissait pas boire une fiole.

- En combat, les fioles **pendent à des ficelles** sous la barre, crochets à x 1486, 1570 et 1654 (y 62), flacons de 104 px sur un halo de papier ; elles descendent de la barre au début de chaque combat et se balancent (plus fort, avec une lueur dorée, quand on peut les utiliser ; violette pour une louche). Un crochet nu = une poche vide. Clic sur un flacon : comme avant (cible au besoin). Si une bulle d'intention d'ange entre dans ce coin (la Main de Dieu seule, y 141 à 253), elles passent en 76 px.
- **Le moment** : au plus une fois par tour, quand le Lecteur se tait et que rien ne bouge, la fiole utile toque deux fois et tend une étiquette au bout d'une ficelle : « BOIS-MOI » / « LANCE-MOI » / « VERSE-MOI » et la raison (« il te reste 12 PV », « le coup qui vient te met à terre », « de quoi achever … », « un gardien : c'est le moment »), avec une manicule imprimée. Un clic sur l'étiquette utilise la fiole. Elle reste sous les fioles, à gauche des boutons du possédé (x ≤ 1704) ; avec les fioles en petit, elle passe à leur gauche, retournée.
- Hors combat, trois **poches de papier** à la même place dans la barre ; reliques, pari et carnet passent à leur gauche. Une fiole reçue (trouvée, achetée, tendue par un allié) **s'annonce au milieu** : fiche « NOUVELLE FIOLE » (ou « RARE », « LOUCHE », « LE RAT TE TEND »), nom, effet, voile léger, puis le flacon file dans sa poche (un clic sur le voile l'y envoie tout de suite). Achetée au comptoir : elle saute directement de sa place sur le comptoir.
- La bande du Lecteur en combat est resserrée à x 550 à 1430 ; la rangée « fioles trouvées » de la feuille du combat est refaite en petites fiches (flacon, à qui, par qui).
- `fioleskit.js` (`window.fioleKit`) dessine les pièces ; `fiolesvisibles.js` (`node fiolesvisibles.js <Resources/Ui>`) les exporte : `fiole_crochet.png` (48 x 56), `fiole_poche.png` et `fiole_poche_vide.png` (136 x 120), `fiole_etiquette.png` (560 x 132, le trou en (30, 62)), `fiole_manicule.png` (128 x 60), `fiole_halo.png` (256 x 256).
- `fiolesmaquette.js` (`node fiolesmaquette.js <sortie.png> <combat|nolecteur|possede|arrivee|avant> [fond]`) refait les maquettes sur les captures de `ArtDirection/fioles-visibles/` (où sont aussi les quatre maquettes montrées).
- Unity : `CombatScreen.FiolesVisibles.cs` (fioles suspendues, étiquette, arrivée), `CombatScreen.Fioles.cs` (poches, vols, fioles trouvées, combat final), `Narrator.cs` (bande resserrée). Contrôle : `-deck-click-lots FI` (captures dans `..\fioles-visibles\` : suspendues, BOIS-MOI, après usage, vu du possédé, poches, nouvelle fiole).

## Les trois yeux de Melchisédech à l'écran (13 décembre, soir)

Refonte du possédé (Docs/POSSEDE.md). Dessins : `node yeux.js <maquettes> 1 <Resources/Ui>` écrit les maquettes et les pièces du jeu
(`window.YEUX.pieces` de yeuxkit.js, fond transparent, .meta copiés de porte_neon) :

- `oeil_pret`, `oeil_ferme`, `oeil_perdu` (180) : les trois états d'un œil sur la page noire ; `oeil_vise` : l'anneau rouge de l'œil que souffle le Murmure ;
  `oeil_puce` (48) : la puce des lignes « ce que sait la table » ; `oeil_murmure` (660 x 150) : la bulle rouge du Murmure, sans texte (texte posé par Unity
  à partir de x 94, sur 496 de large).
- `oeil_barre_ouvert|ferme|perdu` (72) : les yeux de la barre du haut, à la place de la jauge de la Dîme (CombatScreen.Top.cs, x 420, 474, 528, 46 px).
- `etat_mauvais_oeil` (128) : la pastille de « L'Œil qui frappe » (nom court VISÉ, chiffre « ×2 »).
- `oeil_ciel_rouge`, `oeil_ciel_or` (420 x 300) : l'œil qui s'ouvre sur la carte visée en combat (rouge : l'Œil qui frappe sur un héros ; or : l'Œil
  qui réveille sur un ange), la paupière s'ouvre de haut en bas (CombatScreen.Eyes.cs, EyeOpens). Il reste sur la carte : rien d'autre n'est recouvert.
  Le bandeau qui dit ce qu'il fait : 900 px de large, de y 96 à 236 au plus (avant les bulles des anges).
- Cartes du combat final : `oeil_frappe`, `oeil_reveil`, `oeil_piege` dans cardart.js (Resources/CardArt, 486 x 336 par `node artsheet.js`).
- La Cène : scenes/cene.js (vote « heros », la table à gauche, pas de carte « Personne »).
- « Déplacer la Porte » (une fois dans la partie, 13 décembre au soir) : `porte_prete`, `porte_faite` (180) au 4e rang de la page noire, plus petit
  que les yeux (96 px, y 190 ; les trois yeux passent à 120 px tous les 128) ; `porte_barre`, `porte_barre_faite` (72) dans le bouton du bas de la carte
  (à la place du sceau, anneau `oeil_vise` quand le Murmure la souffle), dans la ligne vue de toute la table au bas de la carte (barrée une fois faite)
  et à droite des yeux dans la barre du haut (x 596, 42 px). Lot YX : captures 03b à 03f.

## « La Cuirasse » du Crapaud (13 décembre)

Demande de Loïc : à la Forge maximale, une carte spéciale de super armure arrive dans la main du Crapaud, « d'où le fait qu'il ait une armure sur lui sur la carte ». Scène `S.cuirasse` de `cardart.js` : le Crapaud porte la cuirasse bleue de sa carte de héros à Forge 20 (bande rouge en col, liseré doré, deux rivets, deux épaulières), se tape le plastron du poing (éclat jaune, le métal neuf brille), et l'épée de la Forge maximale (`swordF(…, 4)`) est plantée à côté. Exportée par `node artsheet.js <planche.png> <dossier> 1.5 cuirasse` vers `Resources/CardArt/cuirasse.png` (486 × 336). Règle, chiffres et branchement : `Docs/COMBAT.md` (sections 5, 14, 16 et 17).

## effetsimage.js : effets sur l'image entière

`node effetsimage.js <sortie> <livre|combat|lieu|backrooms|paradis> <capture.png>…` passe de vraies captures du jeu dans le même calcul que `Resources/Shaders/LivreImage.shader`. Les forces sont dans `effetsimage.json` ; les recopier dans `UI/ImageFx.cs`. Options : `choc=0.25 x=.4 y=.5` (l'onde d'un gros coup), `fusain=0.55` (mon héros à terre), `nom=_essai`.
