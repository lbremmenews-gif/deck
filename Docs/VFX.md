# Melchisedec : les effets visuels du combat à deck

Version du 7 décembre 2026. Remplace la liste de l'ancien système.

Deux registres, décidés par Loïc : les **cartes** sont en tarot minimaliste (gros trait noir tremblé, aplats, papier crème) ; les **effets et animations** sont à l'encre et au fusain, sur papier, avec une animation saccadée à 8 images par seconde.

## 1. Comment le moteur demande un effet

Chaque événement du combat porte une clé `Vfx`.

- Pour une carte jouée (`CardPlayed`) et pour les dégâts qu'elle fait, la clé est **l'identifiant de la carte** (`langue`, `babiole`, `bucher`…). L'affichage retrouve la famille de l'effet avec le plan de jeu de la carte (`Archetype`) et son type (`Kind`), donnés par le catalogue. Une carte peut ensuite recevoir son effet sur mesure sans toucher aux règles.
- Pour un effet de règle, la clé est fixe (liste en section 3).

## 2. Les familles d'effets des cartes

Une famille par plan de jeu. Douze familles suffisent pour 112 cartes ; les légendaires ont en plus leur effet à elles (section 4).

| Classe | Plan de jeu (`Archetype`) | Effet | Couleur |
|---|---|---|---|
| Crapaud | `carapace` | Des plaques d'encre épaisse se posent en écailles autour du héros, une par tranche de 5 d'Armure. Quand il frappe avec, les plaques partent d'un bloc vers la cible et le papier se gondole sous le choc. | bleu cobalt |
| Crapaud | `entaille` | Un trait de plume rapide en travers de la cible, qui reste comme une rature. Chaque Entaille ajoute une rature ; chaque coup suivant les fait saigner d'encre rouge. | vermillon |
| Crapaud | `riposte` | Des pointes de fusain hérissent la silhouette du héros. Quand un ange se pique, la pointe casse et l'éclat lui revient. | noir, éclat blanc |
| Rat | `babioles` | Un petit objet dessiné (clou, dé, bouton) traverse l'écran en trois images et claque. En rafale, ils laissent des traînées qui se croisent. | ocre |
| Rat | `enchainement` | Un compteur de traits (bâtons comptés par cinq) se remplit au-dessus du Rat à chaque carte ; le Final les efface tous d'un seul geste vers la cible. | ocre, puis blanc |
| Rat | `gage` | Un sceau de cire tombe sur l'ennemi et grossit. Une jauge fine sous sa barre de vie monte à la rencontre des PV. | or terni |
| Hibou | `veille` | La carte gardée brûle à petit feu dans la main : une auréole de fusain qui s'épaissit à chaque tour. Quand elle part, l'auréole part avec elle. | sauge, puis blanc |
| Hibou | `benediction` | Un fil d'encre claire part du Hibou vers l'allié, et une plume se pose sur lui. Le fil reste visible une seconde : toute la table voit qui a aidé qui. | crème, or |
| Hibou | `aveu` | Une bouche s'ouvre dans la tache de l'ennemi et laisse couler une ligne d'écriture illisible. Chaque héros qui frappe ensuite reçoit une goutte de cette encre en armure. | violet pâle |
| Serpent | `mue` | La carte se plisse comme une peau, se détache du papier et tombe en cendre. La cendre s'accumule en bas de l'écran pendant le combat. | gris, braise orange |
| Serpent | `brulure` | Le papier roussit sous l'ennemi ; le bord de la brûlure avance d'un cran à chaque tour, puis recule. | orange, noir |
| Serpent | `alambic` | Des bulles d'encre montent le long de la silhouette du Serpent ; l'énergie gagnée s'allume comme une veilleuse. | vert, jaune |
| Toutes | `accord` | Un fil d'encre relie les deux joueurs concernés pendant tout l'effet. | crème |
| Toutes | `louche` | Le même effet que la famille que la carte imite, avec une seule différence : pendant deux images, le trait bave. Assez discret pour être raté, assez net pour qu'on puisse le revoir en vidéo. | — |

## 3. Les effets de règle

| Clé | Quand | Effet |
|---|---|---|
| `marque_epee`, `marque_baton`, `marque_coupe`, `marque_denier` | Un Présage est posé | L'enseigne se dessine sur la roue de l'ennemi ; le quartier s'allume quand le seuil est atteint. |
| `grand_arcane` | Les quatre Présages sont au seuil | Arrêt sur image. Les quatre enseignes se rejoignent au centre, une grande carte d'arcane se retourne plein écran, puis déflagration : l'encre de tout l'écran est aspirée vers l'ennemi et recrachée. Le papier reste blanc une demi-seconde. |
| `grand_arcane_echo` | Les autres ennemis en prennent la moitié | Onde d'encre qui traverse le rang. |
| `saisie` | Le Gage dépasse les PV | Le sceau de cire se referme sur l'ennemi comme un cachet, et on le range dans un tiroir dessiné. |
| `burn_tick`, `epidemie`, `combustion` | La Brûlure ronge | Le bord roussi avance, des trous apparaissent dans la silhouette. |
| `aveu_armure` | Un Aveu protège un héros | La goutte d'encre violette vient se poser sur lui. |
| `langue` | Langue Collante | Une langue d'encre rose tient l'ennemi ; tant qu'elle est là, les coups des autres laissent une double trace. |
| `relais` | Une Attaque est jouée deux fois | L'image du coup se dédouble, décalée de deux images. |
| `decoction` | Les coups d'un allié posent des Brûlures | Ses traits deviennent orange pour le tour. |
| `passe` | Le Grelot change de main | La carte vole d'une main à l'autre en tintant ; elle grossit à vue d'œil. |
| `ruse` | Une carte se joue toute seule | Elle sort de la défausse par le coin, comme tirée par un fil. |
| `mue` | Une carte est Muée | Voir la famille `mue`. |
| `armure`, `soin`, `force`, `energie`, `pouvoir`, `sape`, `affaibli`, `provocation`, `veillee`, `resurrection` | Effets courants | Petits effets courts, une demi-seconde, toujours sur la silhouette concernée. |
| `cuirasse` | La Forge du Crapaud atteint 20 (`Buffed`, la carte « La Cuirasse » arrive dans sa main), puis à la fin de chacun de ses tours une fois la carte jouée (`ArmorGained`) | À l'arrivée : un coup de marteau sur l'enclume, des étincelles, et la carte qui file dans sa main ; la cuirasse est déjà dessinée sur sa carte de héros (Forge 20). À chaque fin de tour : la cuirasse brille un instant et le bouclier d'Armure monte (« +N »). |
| `coup_ange` | Un ange frappe | L'œil de l'ange s'ouvre grand, un trait part de la pupille. |
| `verrues` | Un ange se pique | Voir la famille `riposte`. |
| `etourdi`, `purge`, `parasite`, `stigmate` | Malus | Étoiles au fusain ; gomme qui efface la roue ; tache qui se colle à une carte ; croix rouge sur une carte. |
| `voix_murmure`, `voix_fauxpas`, `voix_parjure`, `voix_grippe`, `voix_stigmate` | Une Voix (possédé ou monstre) | L'écran s'assombrit sur les bords, une bouche sans visage s'ouvre au centre et la phrase s'écrit toute seule. Jamais d'origine visible : l'effet part du centre de l'écran, pas d'un joueur. |
| `mort`, `chute`, `victoire`, `defaite`, `devore`, `main_basse`, `tapage` | Fins et cartes louches | L'ange se froisse comme une feuille ; le héros tombe hors du cadre ; les Présages sont avalés par une tache. |

## 4. Les légendaires : un moment à elles

| Carte | Effet |
|---|---|
| VII · Le Chariot | Deux roues d'encre traversent l'écran ; une roue de plus par allié qui a frappé avant. |
| Séisme | Le papier se déchire à l'horizontale sous tous les ennemis. |
| Carapace Éternelle | Les plaques d'armure cessent de tomber : elles se soudent en une coquille dessinée d'un seul trait. |
| 0 · Le Mat | Un petit chien d'encre suit le Rat et mord un ennemi à chaque carte. |
| Éventail | La Babiole se déploie en éventail de traits. |
| Le Grelot | Voir `passe`. Le tintement monte d'un ton à chaque passage. |
| Le Pompon | Le sceau de cire éclate et ses morceaux frappent. |
| V · Le Pape | La main du Hibou s'entoure d'un cadre doré : plus rien n'en sort. |
| Dies Irae | Une colonne de texte tombe du haut de l'écran sur chaque ennemi ; double colonne sur ceux qui ont avoué. |
| Miracle | Une veilleuse s'allume devant chaque joueur en même temps. |
| I · Le Bateleur | La première carte du tour laisse un double fantôme qui la rejoue. |
| Bûcher des Vanités | Toute la cendre accumulée en bas de l'écran depuis le début du combat se soulève et retombe en feu. Plus on a Mué, plus le feu est haut. |
| Déluge de Feu | Autant de vagues que d'énergie dépensée, de gauche à droite. |
| Épidémie | Toutes les brûlures de l'écran avancent d'un coup. |

## 5. Montrer qui a fait quoi

Un combo réussi doit créditer celui qui a fait la passe autant que celui qui frappe. Quand un bonus vient d'un autre joueur (Entaille, Langue Collante, Décoction, Force donnée, Relais), le chiffre de dégâts s'affiche en deux parties : la part de la carte, puis « +12 grâce au Crapaud » dans sa couleur. C'est satisfaisant pour le passeur, et c'est une information de plus pour le tribunal.

## 6. Le combat final et la Dîme

| Clef `vfx` | Quand | Ce qu'on doit voir |
|---|---|---|
| `dime_benir`, `dime_aiguiser`, `dime_renfort`, `dime_sacre` | Début d'un combat, quand un achat du possédé s'applique (ou quand la table a confié le Tour de Garde au possédé) | L'écran s'assombrit une seconde, un bandeau violet sans auteur : « Quelqu'un a payé la Dîme ». Jamais de portrait, jamais de couleur de classe : rien ne doit désigner un joueur. |
| `sceau` | Entrée dans la Salle du Trône, une fois par bonus de Melchisédech (Règne, « Pour toujours », Sceaux, Dîme gardée) | Un cachet de cire violet se pose sur le Trône, un par un, avec son texte. C'est la révélation de toute la partie du possédé : laisser le temps de lire. |
| `trone` | Melchisédech passe sous la moitié de ses PV | Les deux roues d'yeux derrière le Trône se mettent à tourner vite, secousse, fond sombre. |
| `sceau_silence` | Le premier Grand Arcane sur Melchisédech est étouffé | Le tampon « Grand Arcane » commence à tomber et s'efface avant de toucher la table. Bandeau « Grand Arcane étouffé ». |
| `fez` | Entrée dans la Salle du Trône, quand le porteur du Fez est resté loyal | Le fez rouge se soulève de la tête du porteur, salue, et se repose. Bandeau « Le Fez », une pulsation claire sur toute la table, les trois jauges d'énergie gagnent un cran. Si au contraire c'est le possédé qui le porte, l'effet passe par `sceau` comme ses autres bonus, et le fez est dessiné sur la chaise haute. |
| `poignee` | Melchisédech joue « La Poignée de Main » (clé `voix_grippe` à l'application) | Une manche vide sort des habits et serre la main de chaque héros, l'un après l'autre. Chaque jauge d'énergie perd un cran, avec un petit bruit de gant mouillé. |
| identifiant d'une carte de Melchisédech (`petite_main`, `caprice`, `colere`, `habits`, `dent_de_lait`, `prenom`, `trou_de_memoire`, `berceuse`, `il_a_faim`, `roues`, `sans_pere`) | La carte est posée (annonce), puis jouée après le tour de la table | À l'annonce : la carte se pose au-dessus de Melchisédech, face visible (plus de carte face cachée depuis le 18 décembre). À la résolution : bandeau violet au nom de la carte, puis l'effet. Les Roues du Trône frappent avec la planche `coup_roue` (la roue d'yeux roule sur chaque héros) au lieu de la grande main : `FlowContent.BossStrikeOf(carte)`. |
| identifiant d'une carte d'hôte (`hote_dos`, `hote_enclume`, `hote_doigts`, `hote_dette`, `hote_serres`, `hote_yeux`, `hote_langue`, `hote_souffle`, `hote_bulle`, `hote_peau`, `hote_flair`, `hote_balle`) | Melchisédech pose puis joue une carte du héros qu'il porte (12 décembre) | Comme ses autres cartes. Sur l'illustration, ce qu'il a pris au héros sort de ses habits vides : le dos du Crapaud, les doigts du Rat, les serres et les yeux du Hibou, la langue du Serpent, le Poisson dans la manche, la tête du Chien. |
| `vol_armure` | Les Doigts du Rat | Le bouclier du héros visé file vers les habits vides ; sa jauge d'Armure se vide d'un coup. |
| `gage_heros`, `saisie_heros` | La Dette du Rat ; puis le héros tombe parce que ses PV ont atteint son Gage | Une étiquette de gage se noue au cou du héros, avec un trait doré sur sa barre de vie ; à la saisie, la ficelle se tend et le héros est tiré à terre. |
| `brulure_heros`, `burn_tick` | La Langue du Serpent, le Souffle du Serpent ; puis la Brûlure qui ronge un héros à la fin de son tour | Une petite flamme se pose sur chaque héros (elle grandit d'un coup au Souffle) ; à chaque fin de tour, elle mord sa barre de vie. |
| `bulle_noire`, `bulle_noire_eclate` | La Bulle du Poisson ; puis elle éclate à la fin du tour suivant du héros | Une bulle sombre avec un sablier monte au-dessus du héros et y reste ; elle éclate en éclaboussure noire. |
| `piquants`, `glissant`, `proie_heros`, `balle` | Le Dos du Crapaud (et chaque fois qu'il pique), la Peau du Poisson, le Flair du Chien, la Balle du Chien | Des épines sortent des habits ; des gouttes coulent des habits et les coups glissent ; un cercle rouge en pointillés autour du héros devenu la Proie ; la carte d'avant revient dans la gueule du Chien et se rejoue. |
| `duel` | Révélation : un camp passe la main à l'autre ; une carte jouée par l'autre camp | Bandeau « Il joue son tour » ou « La table joue son tour ». La carte jouée par l'autre camp se montre en grand une seconde, au-dessus de l'ombre ou du corps qui l'a jouée. |

Melchisédech se dessine comme une chaise haute et noire au bout de la table, deux roues d'yeux derrière, et dessus les habits du prêtre, trop grands et vides (longue robe crème, étole rouge), un seul œil là où devrait être le visage. Le Trône lui-même ne se voit que de dos (canon du lore).

## 7. Sensations de jeu (ce que la démo fait, à reprendre dans Unity)

Loïc veut un jeu « vraiment amusant et satisfaisant ». Ce qui suit est dans la démo navigateur (`Docs/demo`) et se sent tout de suite :

- **Chaque carte fait un bruit et un geste.** La carte jouée quitte la main et vole vers sa cible en rapetissant (un tiers de seconde). Un son court par type d'événement : carte, coup (plus grave et plus long quand le coup est gros), armure, soin, Présage (une note par Présage), mort d'un ange, Voix (deux notes graves désaccordées).
- **L'enchaînement se compte.** Sous le héros qui joue : « ×4 » et le total de dégâts de son tour. Le chiffre grossit et rougit à 5 puis à 8 cartes, la note monte à chaque carte, bandeau « Enchaînement ×5 », « Déchaînement ×8 », « Carnage : 100 dégâts en un tour ».
- **Les gros coups pèsent.** Au-dessus de 25 dégâts : flash du fond et chiffre plus gros ; au-dessus de 30 : chiffre géant. La barre de PV laisse une traînée jaune qui fond avec un quart de seconde de retard, pour qu'on voie ce qu'on vient d'enlever.
- **Le Grand Arcane est le sommet.** Accord de six notes qui monte, tampon plein écran, puis le coup grave et la secousse.
- **On voit qui a fait quoi.** Après chaque combat, une ligne : dégâts par joueur, plus gros coup, plus long enchaînement. C'est gratifiant, et c'est aussi une pièce au dossier pour le tribunal (« tu n'as presque rien fait à ce combat »).
- **Le rythme.** Les tours des robots vont vite (un tiers de seconde par carte), le tour des anges est plus lent et plus lourd. Rien ne doit durer plus d'une seconde et demie, sauf le Grand Arcane.

## 8. Les Présages qui sautent, les souvenirs interdits

| Clef `vfx` | Quand | Ce qu'on doit voir |
|---|---|---|
| `saut` | Un ange meurt en portant des Présages : ils passent à l'ange vivant le plus marqué | Les jetons de Présage quittent la roue du mort et volent en arc vers celle du voisin. Bandeau « Les Présages sautent ». Si cela complète la roue, le Grand Arcane part aussitôt. |
| `porte` | La Porte (Crapaud) | Un battant noir se ferme devant le Crapaud. Tant qu'il est fermé, sa vignette ne peut pas être ciblée par un allié. |
| `moufle` | La Moufle (Rat), puis le coup détourné | Un fil rouge relie les deux héros. Quand le coup mortel arrive, il suit le fil jusqu'au Rat. |
| `cloche` | La Cloche (Hibou) | Une onde part du Hibou et rapproche les quatre vignettes. Les intentions d'attaque des anges passent toutes à « tout le monde ». |
| `neuf_heures`, `coupe` | Neuf Heures (Serpent) | Une ligne horizontale coupe l'ange en deux, la barre de PV perd sa moitié d'un coup. Puis une carte du deck du Serpent sort, se coupe en deux et tombe. |

Un souvenir interdit ne montre son texte qu'à celui qui le reçoit. Les autres voient un dos de carte, et l'effet.

## 9. Le Fez

Le fez est un objet de la partie, pas un effet : une fois posé, il se voit **tout le temps** sur la tête de son porteur (portrait, carte de héros, écran de vote, tribunal). Rouge vermillon, contour noir tremblé, un gland noir qui pend sur le côté et se balance d'une image à l'autre. Il ne dit jamais pour qui il travaille : même dessin sur un loyal et sur le possédé.

- **Le vote** : un portemanteau seul sur le papier, le fez dessus. Quand la table a tranché, le fez saute du portemanteau à la tête du désigné, et le portemanteau reste vide jusqu'à la fin de la partie.
- **Au combat final** : si le porteur est à la table, effet `fez` (plus haut). S'il tient Melchisédech, le fez est posé sur la chaise haute, au-dessus de l'œil, sous l'auréole : c'est la seule tache rouge en haut du dessin, on doit la voir avant de lire le texte.
- Dans la démo navigateur : fonction `drawFez` de `Docs/demo/ui.js`.
