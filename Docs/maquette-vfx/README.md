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
