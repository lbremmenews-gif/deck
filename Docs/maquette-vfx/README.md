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
