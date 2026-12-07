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
