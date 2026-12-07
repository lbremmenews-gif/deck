# Melchisédech : effets visuels des pouvoirs

Chaque `ArcanaEvent` du moteur porte une clé `Vfx`. Ce document dit quoi montrer pour chaque clé. La démo `Docs/demo/index.html` en est la maquette animée : les shaders GLSL sont dans `Docs/demo/shaders.js` (un seul fragment shader, 10 effets) et se portent presque tels quels en HLSL pour URP 2D (un quad plein écran en `Blend One OneMinusSrcAlpha`, ou un quad par effet).

## Principes

1. **Tout est encre, fusain et papier.** Pas de particules lumineuses génériques. Un effet est une tache, un trait, une hachure ou un aplat de couleur du Tarot (bleu Épée `#294d85`, rouge Bâton `#c43a1c`, vert Coupe `#2a7f66`, or Denier `#d19a12`, violet des Voix `#4b1f6e`, encre `#15120f`, papier `#e7dcc4`).
2. **Le trait tremble à 8 images par seconde.** Les silhouettes, les bords de taches et le bruit du papier sont recalculés 8 fois par seconde (`floor(time * 8) / 8`), jamais en continu. C'est ce qui donne l'animation saccadée assumée.
3. **Trois niveaux d'intensité.** Petit (pose d'un Présage, 0,2 s, local), moyen (coup, réaction, 0,5 s, secousse légère), grand (Grand Arcane, voix, mort d'un boss : plein écran, arrêt sur image, secousse forte).
4. **Chaque couleur dit qui a agi.** Un coup du Crapaud est une entaille blanche bordée d'encre, du Serpent une flamme, du Hibou un rayon, du Rat une pluie de pièces. On sait qui a frappé sans lire le journal, sauf pour la carte anonyme du Rat, volontairement neutre.
5. **Le sabotage a son propre langage.** Violet, sans source, avec un œil qui s'ouvre une fraction de seconde. Le même effet exactement pour le possédé et pour la Voix sans Bouche.

## Fond et écran

| Élément | Recette |
| --- | --- |
| Papier | Couleur papier × bruit fibreux (fbm étiré 1:30) + grain par pixel rafraîchi à 8 i/s. Taches d'humidité en fbm basse fréquence. |
| Bords | Lavis d'encre qui avance depuis les bords (fbm animé lentement × distance au centre), plus hachures diagonales au fusain dans la zone de transition. |
| `uDark` | Monte à 1 quand une voix frappe, redescend en 1 s : le lavis devient violet et gagne vers le centre. |
| `uPulse` | Monte sur une réaction (0,5) et sur un Grand Arcane (1,6) : le centre du papier s'éclaire en or. |
| Secousse | Translation + rotation de la caméra, 0,45 s (coup reçu par un héros) ou 0,9 s (Grand Arcane, héros à terre). |
| Arrêt sur image | 0,9 s de pause du jeu au Grand Arcane, 0,08 s sur tout coup de 25 dégâts et plus. |

## Effets par clé

| Clé `Vfx` | Quand | Effet |
| --- | --- | --- |
| `hit` | Coup d'un héros | Selon la classe de l'auteur. **Crapaud** : entaille (type 4), un trait blanc qui balaie en diagonale en 0,15 s, bordé d'encre irrégulière, avec projection de gouttes. **Serpent** : flamme (type 1). **Hibou** : rayons (type 3). **Rat** : pièces (type 2). À 12 dégâts et plus, ajouter une tache d'encre (type 0) derrière. Le monstre recule de 5 px et tourne de 2°. Chiffre de dégât qui saute, en rouge, plus gros à partir de 30. |
| `suit_epee` | Entaille posée | Petite entaille (type 4, échelle 0,7). Le quartier Épée de la roue grossit puis revient. |
| `suit_baton` | Brûlure posée | Petite flamme (type 1) : fbm qui monte, cœur jaune, bord rouge, liseré d'encre carbonisée, braises. |
| `suit_coupe` | Aveu posé | Rayons verts et blancs (type 3) : 7 rayons fins qui tournent lentement, halo. |
| `suit_denier` | Dette posée | Deux anneaux d'or qui s'élargissent et 7 pièces qui tournent sur elles-mêmes en retombant (type 2). |
| `burn` | Brûlure de fin de tour, Combustion | Flamme (type 1), échelle selon les dégâts. |
| `forge` | Réaction Épée + Bâton | Flamme + bandeau « Forge » rouge au-dessus du monstre. Le papier pulse. |
| `contagion` | Réaction Bâton + Denier | Une flamme part du monstre vers chacun des autres. |
| `encens` | Réaction Bâton + Coupe | Rayons (type 3) sur le monstre, puis soin sur chaque héros. |
| `sacrement` | Réaction Épée + Coupe | Anneau hachuré (type 6) sur chaque héros. |
| `rancon`, `simonie` | Réactions avec Denier | Pièces (type 2). |
| `tierce` | Trois Présages | Tache d'encre (type 0) large, bandeau « Tierce ». |
| `grand_arcane` | Les quatre Présages alignés | **Le grand moment.** 1) Éclair blanc plein écran, 0,2 s. 2) Depuis le monstre, un soleil de Tarot : 16 rayons en aplats qui tournent, partagés en quatre quarts aux couleurs des quatre enseignes, qui s'étendent à tout l'écran en 0,5 s. 3) Deux ondes de choc en trait d'encre. 4) Un tampon « GRAND ARCANE » qui s'abat de travers au centre (échelle 3 vers 1 en 0,2 s, bordure double). 5) Arrêt sur image 0,9 s, secousse forte. 6) Quatre impacts, un par enseigne, sur le monstre, puis le chiffre de dégâts en très gros. 7) Les autres monstres reçoivent une tache d'encre (`grand_arcane_splash`). Son : quatre notes, une par enseigne, puis un accord. |
| `debt` | Le Mat, Encaissement | Pluie de pièces large (type 2, échelle 1,8), bandeau « Encaissé : N ». |
| `crush` | Écrasement, Alambic | Tache d'encre (type 0) écrasée verticalement. |
| `armor` | Armure gagnée | Anneau fin au trait de fusain avec hachures à l'intérieur (type 6), chiffre bleu. |
| `taunt` | Provocation | Même anneau, plus large, autour du Crapaud. Les étiquettes d'intention des monstres se tournent vers lui. |
| `heal` | Soin | Rayons (type 3) et chiffre vert. |
| `ward`, `ward_save` | Le Pape, sauvetage | Rayons très larges sur tout le groupe. Au sauvetage : bandeau « Sauvé ! » et ralenti de 0,3 s. C'est un moment à clipper. |
| `stun` | Regard Hypnotique | Spirale violette (type 8) qui tourne sur le monstre, puis une spirale au trait reste dessinée au-dessus de sa tête tant qu'il est sonné. |
| `weak` | Affaiblissement | Le monstre se désature et son étiquette d'intention affiche le nouveau chiffre. |
| `swap` | Bonneteau | Les deux étiquettes d'intention se croisent en arc, pièces, bandeau « Bonneteau ! ». |
| `empower`, `haste`, `cleanse`, `second_wind`, `graft` | Bonus, recharge, purification, greffe | Étoile à quatre branches dorée (type 9), courte. Pour `graft` : la greffe vient se coudre sur la carte avec un point de fil noir. |
| `murmure`, `grippe`, `dissonance`, `malefice`, `fauxpas`, `purge` | Voix du possédé ou d'un monstre | Fumée violette en volutes (type 5) qui se referme sur la cible pendant 1,3 s, un œil clair qui s'ouvre et cligne au centre, tout l'écran s'assombrit (`uDark`). Bandeau violet « Une voix… ». Aucune ligne ne relie l'effet à un héros. |
| `devour`, `purify` | Greffes pièges qui mangent les Présages | Tache d'encre qui avale les quartiers de la roue un par un. Ligne violette dans le journal : c'est un indice public. |
| `foe_hit`, `foe_hit_all` | Coup d'un monstre | Grosse tache d'encre sur le héros, secousse, chiffre rouge. |
| `death` | Mort d'un monstre | Deux taches d'encre, la silhouette se dissout (flou + chute de 20 px + plumes). |
| `downed` | Héros à terre | Portrait désaturé, secousse forte, silence d'une demi-seconde. |
| `shop` | Le Colporteur | Les cartes des joueurs se soulèvent, un panneau papier descend. |

## Dessin des personnages

- **Silhouettes à l'encre pleine**, bord recalculé 8 fois par seconde avec un bruit de 6 à 16 % du rayon (voir `blob()` dans `Docs/demo/ui.js`).
- **Les anges ont trop d'yeux.** Yeux blancs en ellipse, pupille noire qui tressaute. Sur les ailes, sur les roues de l'Ophanim, en colonne sur le corps de Gabriel.
- **Auréoles en aplat or**, seule couleur vive sur les monstres.
- **Hachures claires** dans les masses noires pour le fusain.
- **Héros** : médaillon rond à la couleur de leur enseigne, animal en silhouette.

## Cartes

- Cadre double trait, numéro d'arcane en chiffres romains pour l'ultime, enseigne au centre.
- **Prête** : la carte se soulève au survol. **Jouée** : elle bondit de 34 px, grossit de 8 % et tourne de 2° avant de retomber.
- **En recharge** : désaturée, avec un tampon rond noir qui porte le nombre de tours restants à la place de l'enseigne.
- **Maudite** : aplat violet.
- **Greffes** : petites étiquettes or cousues en bas de la carte.
