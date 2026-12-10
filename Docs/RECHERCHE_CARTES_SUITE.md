# Suite de la recherche : faire sentir le deckbuilding et les synergies

État au 8 décembre 2026, après les retours de Loïc du jour : « la partie deckbuilding est trop absente », « il faut que les synergies soient satisfaisantes », et le retrait de l'Assaut général (« c'est nul, on ne voit pas bien »). Ce document complète `Docs/RECHERCHE_CARTES.md`. Il part du jeu tel qu'il est sur la branche du combat (commit 5886e27 : paquets de 3 cartes, Bagage, Maîtrise, grande carte) et ne fixe aucune carte : c'est le fil du combat qui décide.

Méthode : 5 000 parties de robots sur la grande carte (`arcanes carte 5000`), avec une sonde locale qui compte, carte par carte, combien de fois elle est jouée, ce qu'elle fait, et si le deck qui la porte gagne. Puis quatre essais où je change une seule chose. Les robots jouent moins bien que des humains, surtout les styles subtils : les chiffres disent où regarder, pas quoi conclure seul.

---

## 1. En bref

1. **On meurt avant d'avoir construit.** Une partie sur huit (12 %) se termine au premier combat, avec le jeu de départ. Aucun paquet n'a encore été choisi.
2. **La montée en puissance existe, puis s'arrête.** Les dégâts par tour triplent entre le 1er et le 5e combat (15 puis 40), puis ne gagnent plus que 5 % par combat. Après le 5e combat, choisir des cartes ne change presque plus rien à ce qu'on ressent.
3. **Les decks finissent d'un seul style.** 14 cartes sur 18 viennent du même style, et presque rien d'un autre. Or les choix les plus intéressants du genre sont les cartes qui servent deux plans.
4. **Les styles « de mise en place » perdent.** Le Double, la Mue, Clair-Obscur, le Sang, la Veille et les Babioles gagnent 41 à 48 % ; le Confessionnal, le Four, l'Oursin et le Bonneteau 64 à 73 %. Les perdants ont tous des cartes qui coûtent de l'énergie sans rien faire tout de suite.
5. **Les combos entre joueurs ne se voient pas assez.** L'Assaut général est parti parce qu'il était automatique et illisible. Il faut le remplacer par des combos voulus, signés et comptés.

Les huit propositions de la section 4 répondent à ces cinq points.

---

## 2. Ce que disent 5 000 parties

### 2.1 La courbe d'une partie

| Combat | Parties encore en vie | Dégâts par tour et par héros | Cartes jouées par tour | Tours à 40 dégâts ou plus |
| --- | --- | --- | --- | --- |
| 1er | 100 % | 15 | 3,3 | 2 % |
| 2e | 88 % | 22 | 3,7 | 11 % |
| 3e | 78 % | 31 | 4,6 | 26 % |
| 4e | 71 % | 37 | 4,9 | 35 % |
| 5e | 60 % | 40 | 5,1 | 38 % |
| 6e | 45 % | 44 | 5,1 | 40 % |
| 7e et plus | 29 % | 45 à 47 | 5,0 | 43 % |

Lecture : du 1er au 4e combat, chaque paquet se sent. À partir du 5e, on ajoute des cartes à un deck déjà formé, et le tour ressemble au précédent. Casey Yano, co-créateur de Slay the Spire, le dit à sa façon : il a refusé un mode sans fin parce que « le deckbuilding devient moins excitant à mesure que la partie s'allonge ».

### 2.2 Les styles

Victoires des joueurs loyaux selon le style de leur bagage (moyenne : 54 %).

| Classe | Gagnent souvent | Gagnent peu |
| --- | --- | --- |
| Crapaud | L'Oursin (riposte) 65 % | La Forge 51 %, La Scie 53 %, Le Rocher 54 % |
| Rat | Le Bonneteau (enchaînement) 64 % | Le Double 41 %, La Pluie (babioles) 48 %, La Saisie 55 % |
| Hibou | Le Confessionnal (aveu) 73 % | Clair-Obscur 45 %, La Longue Nuit (veille) 48 %, Le Berger 59 %, Les Cierges 60 % |
| Serpent | Le Four (brûlure) 68 %, La Bête 61 % | La Mue 42 %, Le Sang 47 % |

Le Grand Feu (alambic) n'a pas de paquet de départ : il n'apparaît presque jamais (41 joueurs sur 15 000).

Ce qui sépare les deux colonnes, quand on lit les trois cartes du bagage :

| Bagage | Les trois cartes | Ce qu'elles font tout de suite |
| --- | --- | --- |
| Le Double | Faux Jumeau, Bis !, Singerie | Rien : elles copient. Avec un jeu de départ, copier une attaque à 6 pour 1 énergie ne rapporte rien. |
| La Peau Morte | Mue, Vieille Peau, Anneaux | Aucun dégât. Les cartes qui paient la Mue (Cendres, Ouroboros, Bûcher) arrivent plus tard. |
| Le Sang | Saignée, Morsure Profonde, Ventouse | On perd des PV alors que les anges frappent toute la table à chaque tour. |
| Le Confessionnal | Sermon, Sermon, Pénitence | 7 dégâts, et chaque Aveu protège toute la table dès ce tour. |
| Le Four | Venin, Braise, Catalyseur | De la Brûlure qui ronge dès ce tour, sur tous les anges pour Braise. |

### 2.3 Ce que j'ai essayé

| Essai | Résultat | Ce que j'en retiens |
| --- | --- | --- |
| Remplacer une carte de chaque bagage faible par une carte qui paie (Cendres, Bric-à-Brac, Dernier Souffle, Ombre Portée, Coup de Bec, Meute) | Pire : les six styles perdent 3 à 7 points. | Ici, survivre passe avant le combo. Une carte qui paie ne vaut rien si elle chasse la défense du bagage. |
| Donner le bagage amélioré aux six styles faibles (les cartes de mise en place coûtent alors 0) | Les six styles gagnent 6 à 9 points (Double 41 → 49, Mue 42 → 49, Sang 47 → 53), les autres bougent peu. | **Une mise en place gratuite ou qui rend quelque chose tout de suite rattrape une bonne partie de l'écart.** |
| Donner le bagage amélioré à tout le monde | Tout le monde monte de 10 à 18 points ; l'écart entre styles reste de 20 points. | L'écart n'est pas qu'une question de puissance : il est dans la forme des cartes. |

Cartes presque jamais jouées alors qu'elles sont dans le deck : Crever l'Abcès (moins d'une fois par partie), La Moufle, Sifflement, Gifle Palmée.

---

## 3. Ce que font les autres jeux pour que construire son deck se sente

| Jeu | Ce qu'il fait | Ce qu'on en tire |
| --- | --- | --- |
| **Slay the Spire 2, mode Blitz** (novembre 2026) | Une partie courte sans carte ni or. Chaque acte : une relique ancienne, un combat facile, un combat normal, le Marchand, une élite, un trésor, un repos, le boss. Le Marchand propose 6 services et on en prend 3 : retirer une carte, transformer une carte, en améliorer une, en améliorer deux au hasard, un enchantement, une relique, des potions, et toujours un service maudit (plus fort, mais avec une Malédiction). Les récompenses donnent parfois deux tirages de cartes. | Exactement notre problème : peu de cases, donc **chaque arrêt doit modifier le deck de plusieurs façons**. Et le premier combat est toujours facile. |
| **Monster Train 1 et 2** | Entre deux combats, on passe chez des marchands qui améliorent une carte (deux emplacements par carte) ou la **dupliquent**. La duplication d'une carte améliorée est le plus grand moment d'une partie. | Un verbe de fin de partie : dupliquer une carte qu'on a construite. |
| **Inscryption** | On **fusionne** deux cartes, on transfère un sigle de l'une à l'autre, on renforce une carte au feu avec le risque de la perdre. | Des verbes qui travaillent le deck existant au lieu de le grossir. |
| **Roguebook** | Les auteurs récompensent les gros decks au lieu de les punir : grossir le deck débloque des talents. | Si l'on veut que chaque paquet compte, il faut que la taille du deck rapporte aussi quelque chose. |
| **Balatro** | Chaque boutique modifie des cartes existantes (sceaux, éditions, copies, destructions), pas seulement ajoute. | Même leçon : modifier vaut ajouter. |
| **Teamfight Tactics** | Les synergies sont des paliers visibles (2, 4, 6) et on voit en permanence combien il en manque. | Notre Maîtrise est déjà un palier visible. Il manque des paliers pour les decks à deux styles. |

---

## 4. Huit propositions

Classées par effet attendu sur ce que Loïc a reproché. Chacune dit le problème mesuré, l'idée, d'où elle vient, et ce qu'en fait le possédé.

### 4.1 Un premier combat sans mort

- **Problème** : 12 % des parties finissent avant le premier paquet.
- **Idée** : le premier combat de la partie est toujours tiré parmi des rencontres faciles (des anges à 60 % de leurs PV, une seule attaque de zone au plus). Personne ne doit perdre avec le jeu de départ.
- **D'où** : Slay the Spire (les trois premiers combats viennent d'une liste facile) et le mode Blitz (« combat facile » en premier, à chaque acte).
- **Possédé** : rien à saboter ici, et c'est voulu : le premier combat apprend à jouer.

### 4.2 Une carte de mise en place rend toujours quelque chose tout de suite

- **Problème** : les six styles qui perdent sont ceux dont les cartes coûtent de l'énergie sans effet immédiat. L'essai du bagage amélioré (mise en place à 0) leur rend 6 à 9 points.
- **Règle proposée** : une carte qui prépare (copier, Muer, changer de forme, garder sa main, perdre des PV) coûte 0 **ou** donne en plus « pioche 1 » ou 4 à 6 Armure.
- **Cartes concernées** : Faux Jumeau, Bis !, Singerie (coûtent 1 et ne font rien seules), Mue, Clair-Obscur, Saignée (rend 2 cartes mais coûte 3 PV : ajouter 3 Armure), Poignée de Babioles.
- **D'où** : la grille de Slay the Spire 2 (« une carte à 0 fait la moitié d'une carte à 1 »), et les guides de sa coop, qui déconseillent de réunir des personnages lents à démarrer parce que les ennemis frappent tout le monde.
- **Possédé** : aucun changement, ces cartes restent plaidables (« je préparais »).

### 4.3 Des cartes pont entre deux styles d'une même classe

- **Problème** : 14 cartes sur 18 d'un seul style. Le choix de récompense se résume à « mon style ou pas ».
- **Idée** : pour chaque classe, une carte par paire de styles (six par classe), qui **compte pour la Maîtrise des deux styles**. Elle peut sortir en troisième carte d'un paquet de son style. Les decks à deux styles deviennent possibles sans renoncer à la Maîtrise.
- **Exemples originaux à retravailler** :

| Classe | Pont | Idée de carte |
| --- | --- | --- |
| Crapaud | Rocher + Forge | **Enclume de Vase** (1) : Forge égale à la moitié de ton Armure. |
| Crapaud | Scie + Oursin | **Verrue Tranchante** (pouvoir, 1) : qui te frappe reçoit 1 Entaille. |
| Rat | Saisie + Double | **Faux Billet** (0) : copie la dernière carte jouée ; la copie pose aussi 4 Gages. |
| Rat | Pluie + Bonneteau | **Menue Monnaie** (1) : défausse ta main, une Babiole par carte défaussée. (Tempête de Babioles fait déjà presque ça : la ranger dans les deux styles suffit.) |
| Hibou | Cierges + Longue Nuit | **Cire Lente** (pouvoir, 1) : chaque carte gardée en main à la fin du tour nourrit ton plus vieux cierge de 2. |
| Hibou | Clair-Obscur + Confessionnal | **Ombre de l'Aveu** (1) : 2 Aveux ; en Ombre, 2 dégâts par Aveu sur la cible. |
| Serpent | Peau Morte + Bête | Les Restes existe déjà et le fait : la ranger dans les deux styles. |
| Serpent | Four + Sang | **Sang Brûlant** (0) : perds 3 PV, pose 6 Brûlures. |

- **D'où** : Slay the Spire (les meilleures cartes servent deux plans), Monster Train (deux clans par partie, on cherche les ponts), Teamfight Tactics (une unité porte deux traits).
- **Possédé** : un deck à deux styles est plus difficile à lire, donc un mauvais choix se plaide mieux. C'est un bon bruit.

### 4.4 Après le 5e combat, on ne fait plus qu'ajouter : changer de verbe

- **Problème** : la courbe de puissance s'aplatit au 5e combat.
- **Idée** : à partir du 5e combat (ou après le premier gardien), l'écran de victoire propose, à la place d'un des trois paquets, **un service** parmi : *Dupliquer* une carte de son deck (la copie garde son amélioration), *Fusionner* deux exemplaires de la même carte en une version plus forte, *Transformer* une carte en carte du même style d'une rareté au-dessus.
- **D'où** : Monster Train (duplication), Inscryption (fusion, transfert), Blitz (transformer, retirer, améliorer).
- **Possédé** : dupliquer une carte louche, ou fusionner la mauvaise carte. Visible, mais plaidable.

### 4.5 Le Comptoir de la grande carte, sur le modèle du Marchand de Blitz

- **Problème** : sur la grande carte, on ne combat qu'un pas sur trois. Moins de paquets, donc moins de deckbuilding.
- **Idée** : une case Comptoir (ou le Colporteur à l'hôtel) propose 5 services, on en prend 2 : retirer, améliorer, transformer, dupliquer, une mention (greffe), et **un service maudit** (une Rare tout de suite, mais une Malédiction dans le deck).
- **D'où** : le Marchand de Blitz (6 services, on en prend 3, dont un maudit).
- **Possédé** : le service maudit est le terrain parfait. Le possédé le prend avec plaisir (une Malédiction ne le gêne pas, il peut même la glisser par Passe-Passe), un loyal le prend parce qu'il veut sa Rare. La table ne sait pas qui a pris quoi si le choix est secret, seulement le résultat.

### 4.6 Signer et compter les combos entre joueurs

- **Problème** : l'Assaut général partait tout seul et ne disait rien de qui avait aidé. Loïc l'a retiré. Il reste une quinzaine de combos voulus (Langue Collante, Relais, Décoction, Singerie, Hululement, Meute, Peau Offerte…), mais rien ne les met en scène.
- **Idée en trois morceaux** :
  1. **Une étiquette signée sur l'ange** : « Tenu par le Crapaud : ×2 », « Relais du Rat », « Décoction du Serpent ». La liste d'états lisibles existe déjà (`FoeView.Statuses`) : il suffit d'y écrire l'auteur.
  2. **Le chiffre qui revient au passeur** : quand un allié profite du combo, un petit « +18 » vole vers le portrait de celui qui l'a préparé.
  3. **Le bilan de fin de combat** : pour chaque joueur, « dégâts faits » et « dégâts offerts » (passes décisives), « coups encaissés pour un autre ».
- **D'où** : les « passes décisives » des jeux d'équipe, et ma loi n° 9 (« en coop, la passe vaut le but »).
- **Possédé** : c'est un cadeau pour l'enquête. Un joueur qui n'offre jamais rien se voit, mais un possédé malin offre beaucoup de petites passes inutiles. Le bilan nourrit les dépositions du tribunal sans rien prouver seul.

### 4.7 L'écran de récompense montre les liens

- **Problème** : un joueur qui débute ne voit pas pourquoi une carte irait avec son deck.
- **Idée** : sous chaque carte proposée, une ligne « va avec : Écrasement, Forteresse » qui cite 1 à 3 cartes de son deck qui la paient ou la nourrissent (les liens se calculent par les mots-clés : Armure, Entaille, Mue, copie, Babiole, cierge…). La Maîtrise affichée reste.
- **D'où** : Teamfight Tactics (on voit en permanence ce qui manque au palier), Balatro (les jokers disent ce qu'ils comptent).
- **Possédé** : aucun effet.

### 4.8 Un œil sur l'équilibre, avec prudence

- **Styles à surveiller au jeu réel** : Le Double, La Peau Morte, Clair-Obscur, Le Sang (trop faibles chez les robots) ; Le Confessionnal (Sermon, le meilleur bagage, 73 %).
- **Cartes qui ne servent presque jamais** : Crever l'Abcès, La Moufle, Sifflement. Les rendre utiles hors de leur cas rare (Crever l'Abcès : « si tu n'as aucune Malédiction : pioche 2 ») ou les retirer.
- **Le Grand Feu** n'a pas de bagage. Soit on lui en donne un (Alambic, Déluge de Feu, Sifflement), soit on range ses cartes ailleurs.

---

## 4 bis. Réponse au fil du combat : cartes pont chiffrées et Le Double

Demande du fil du combat, après le commit bc7aa31 : des cartes pont chiffrées pour toutes les paires, et une idée pour Le Double. Les chiffres suivent la grille du jeu (1 énergie : 6 dégâts ou 5 Armure ; une Peu commune vaut un peu plus quand sa condition est remplie). Toutes les cartes neuves sont des Peu communes, sauf mention.

### Le Double : Singerie copie la plus grosse carte de la table

**Ce qui cloche.** Une copie vaut le coût de la carte copiée moins le coût de la carte qui copie. Or le deck du Rat est fait de cartes à 0 et à 1 : Faux Jumeau et Bis ! ne trouvent rien qui vaille la peine. Singerie, elle, copie « la dernière carte jouée par un allié » : le Rat joue après les autres, mais la dernière carte d'un allié est souvent une petite carte (une pioche, une Babiole), pas son gros coup.

**Ce qui marche.** Singerie copie **la carte la plus chère jouée par un allié ce tour** (pour un humain : au choix parmi les cartes jouées par les alliés ce tour). Mesuré sur 4 000 parties, rien d'autre ne change :

| Version | Le Double | Table entière |
| --- | --- | --- |
| Actuelle (bc7aa31) | 44 % | 56 % |
| Singerie copie la plus grosse carte d'un allié | **56 %** | 59 % |
| Les copies restent en main jusqu'à être jouées | 47 % | 57 % |
| Les deux | 56 % | 59 % |

Le Double rejoint la moyenne par une seule phrase changée, et il devient ce qu'il promettait : **le Rat qui imite la table**. « Joue ton Écrasement avant moi » est un combo à deux, lisible, qui se dit au micro. Garder les copies en main n'apporte presque rien : inutile de compliquer.

Pour aller au bout de l'idée, deux autres cartes du style pourraient regarder la table plutôt que la main du Rat :
- **Faux Jumeau** : « Copie la carte la plus chère de ta main **ou** la carte la plus chère jouée par un allié ce tour. Pioche 1. »
- **Sosies** : « Copie chaque carte à 2 énergie ou plus jouée par tes alliés ce tour. Mue. » (À la place de copier toute sa propre main, qui ne contient que des petites cartes.)

Possédé : le Rat possédé copie la mauvaise carte (une Armure quand il fallait un coup), ou attend que l'allié joue sa grosse carte… et copie autre chose. Plaidable, et visible avec le temps.

Essai rangé dans `/mnt/project-files/recherche/essai-double.diff` (variable `DBL=a`).

### Cartes pont : 32 paires, 14 déjà couvertes, 18 cartes neuves

Règle commune : une carte pont porte **deux styles** et compte pour la Maîtrise des deux (dans le code, un second champ, par exemple `ArcanaCard.Archetype2`). Elle peut sortir en troisième carte d'un paquet de l'un ou l'autre de ses styles.

**Le Crapaud** (Rocher, Scie, Oursin, Forge : 6 paires)

| Paire | Carte | Coût | Effet | Améliorée |
| --- | --- | --- | --- | --- |
| Rocher + Oursin | Gonflement (existe) | 2 | 12 Armure, qui te frappe subit 4. | |
| Rocher + Forge | Ventre-Fourneau (existe) | 1 | 7 Armure, Forge 4. | |
| Scie + Forge | Fil du Rasoir (existe, Rare) | 1 | L'Épée pose des Entailles. | |
| Rocher + Scie | **Carapace Tranchante** | 1 | 6 Armure. Pose 1 Entaille par tranche de 5 Armure que tu as. | 9 Armure. |
| Scie + Oursin | **Verrues Tranchantes** (pouvoir) | 1 | Chaque fois qu'un ange te frappe, il reçoit 1 Entaille. | Coûte 0. |
| Oursin + Forge | **Rancune Forgée** (pouvoir, Rare) | 1 | Chaque fois qu'un ange te blesse : Forge 2. | Forge 3. |

**Le Rat** (Pluie, Bonneteau, Saisie, Double : 6 paires)

| Paire | Carte | Coût | Effet | Améliorée |
| --- | --- | --- | --- | --- |
| Pluie + Bonneteau | Tempête de Babioles (existe) | 1 | Défausse ta main, une Babiole par carte. | |
| Pluie + Double | Bric-à-Brac (existe, Rare) | 1 | Plus fort par carte créée ce tour, Babioles et copies comprises. | |
| Pluie + Saisie | **Menue Monnaie** (pouvoir) | 1 | Tes Babioles posent aussi 2 Gages. | 3 Gages. |
| Bonneteau + Saisie | **Ardoise** | 1 | 4 dégâts. Pose 3 Gages par Attaque déjà jouée ce tour. | 4 Gages par Attaque. |
| Bonneteau + Double | **Tour de Main** | 1 | Pioche 2. Copie la carte la plus chère de ta main. | Coûte 0. |
| Saisie + Double | **Faux Billet** (Rare) | 1 | Double le Gage de la cible. Mue. | Coûte 0. |

**Le Hibou** (Clair-Obscur, Longue Nuit, Confessionnal, Cierges, Berger : 10 paires)

| Paire | Carte | Coût | Effet | Améliorée |
| --- | --- | --- | --- | --- |
| Clair-Obscur + Berger | Office des Ténèbres (existe, Rare) | 2 | Armure pour tous, ou dégâts à tous en Ombre. | |
| Longue Nuit + Confessionnal | Dies Irae (existe, Légendaire) | 3 | Veille, double sur les anges qui ont avoué. | |
| Longue Nuit + Cierges | Veillée aux Chandelles (existe, Rare) | 1 | Les cierges agissent deux fois si tu gardes 2 cartes. | |
| Longue Nuit + Berger | Bénédiction (existe) | 1 | Veille, un héros gagne 8 Armure. | |
| Clair-Obscur + Longue Nuit | **Nuit Gardée** | 1 | Veille. Un héros gagne 5 Armure, +3 par tour passé dans ta main. (En Ombre, elle devient des dégâts, comme toute Armure du Hibou.) | 7 Armure. |
| Clair-Obscur + Confessionnal | **Ombre de l'Aveu** | 1 | 2 Aveux. En Ombre : 3 dégâts par Aveu sur la cible. | 3 Aveux. |
| Clair-Obscur + Cierges | **Mèche Noire** | 1 | Allume un cierge blanc. En Ombre : allume aussi un cierge rouge. | Coûte 0. |
| Confessionnal + Cierges | **Cire de Confession** | 1 | Allume un cierge rouge. 1 Aveu sur TOUS les anges. | 2 Aveux. |
| Confessionnal + Berger | **Pénitence Partagée** | 1 | 2 Aveux sur la cible. Un allié pioche 1. | 3 Aveux. |
| Cierges + Berger | **Cierge Offert** (Rare) | 1 | Allume un cierge blanc. Un allié gagne 1 énergie. | Coûte 0. |

**Le Serpent** (Four, Peau Morte, Sang, Bête, Grand Feu : 10 paires)

| Paire | Carte | Coût | Effet | Améliorée |
| --- | --- | --- | --- | --- |
| Four + Peau Morte | Feu Follet (existe) | 0 | Éphémère, Brûlures. | |
| Peau Morte + Bête | Les Restes (existe) | 1 | Chaque Mue nourrit le familier. | |
| Peau Morte + Grand Feu | Alambic (existe) | 0 | 2 énergie, Mue. | |
| Four + Grand Feu | Déluge de Feu (existe, Légendaire) | X | X fois dégâts et Brûlures à tous. | |
| Sang + Bête | Donner de Soi (existe) | 0 | Perds 3 PV, le familier mord. | |
| Four + Sang | **Sang Brûlant** | 0 | Perds 2 PV. 5 Brûlures. | 7 Brûlures. |
| Four + Bête | **Venin de Nichée** | 1 | Ton familier mord la cible. Elle reçoit 3 Brûlures. (Sans familier : invoque une Couleuvre.) | 5 Brûlures. |
| Peau Morte + Sang | **Mue Sanglante** | 0 | Perds 2 PV. Mue une carte de ta main. Pioche 2. | Perds 1 PV. |
| Sang + Grand Feu | **Sang pour Feu** | 0 | Perds 4 PV. Gagne 2 énergie. Mue. | Perds 3 PV. |
| Bête + Grand Feu | **Gaver** (Rare) | X | Coûte X. Ton familier mord X fois. | X + 1 morsures. |

**Ce qui demande du code neuf** : trois pouvoirs (Verrues Tranchantes : « frappé → Entaille » ; Rancune Forgée : « blessé → Forge », sur le modèle de Rancune ; Menue Monnaie : « Babiole → Gage », sur le modèle de Babioles Aiguisées) et une échelle « par tranche de 5 Armure » (Carapace Tranchante : `Scale.Armor` avec `Div = 5` ; le champ `Fx.Div` existe déjà, reste à vérifier qu'il s'applique à cette échelle). Tout le reste se fait avec les effets existants (`Mark`, `DoubleMark`, `CopyPick`, `Draw`, `Light`, `Bite`, `LoseHp`, `Energy`, `IfShadow`, `X`).

## 4 ter. 9 décembre : les cartes pont codées et mesurées, et le Sang sous « la vie est rare »

Après le « reprend » de Loïc, j'ai codé les cartes pont de la section 4 bis sur la tête du fil du combat (8105fb3), puis mesuré 10 000 parties par version (grande carte, robots). Le commit est prêt à reprendre : `/mnt/project-files/recherche/cartes-pont.patch` (`git am`), 304 tests verts dont 13 neufs.

### Ce qui a changé en codant

- **Verrues Tranchantes pose 2 Entailles, pas 1.** L'Entaille baisse de 1 juste après le tour des anges : avec 1 Entaille par coup reçu, la carte ne faisait littéralement rien. Avec 2, chaque ange qui frappe garde +1 Entaille par tour, qui s'empile. Améliorée : coûte 0.
- **Faux Billet n'est plus une carte pont.** Avec le second style « Double », Le Double perdait 3,6 points : le billet sortait dans ses paquets à la place de vraies cartes de copie. Il reste une Rare de Saisie (« double le Gage, Mue »). La paire Saisie + Double attend une meilleure idée.
- **Sang pour Feu** : « Perds 3 PV, gagne 2 énergie, pioche 1, Mue » au lieu de « perds 4 PV, gagne 2 énergie, Mue », qui faisait moins bien que l'Alambic pour plus cher.
- **Gaver** : « Coûte X. Ton familier gagne 4 PV, puis mord X fois » (améliorée : 6 PV). Le moteur ne savait pas faire mordre X fois : c'est ajouté.
- **Pénitence Partagée** : une carte ne peut viser qu'un ange ou un allié ; c'est donc « le héros le plus blessé pioche 1 ».

### Mesures (10 000 parties par colonne, victoire des joueurs loyaux)

| Style | Avant (8105fb3) | Avec les ponts | Écart |
| --- | --- | --- | --- |
| Moyenne | 43,5 % | 48,0 % | +4,5 |
| Confessionnal (aveu) | 47 | 58 | +11 |
| Bonneteau (enchainement) | 43 | 54 | +10 |
| Clair-Obscur (formes) | 38 | 49 | +10 |
| Pluie (babioles) | 35 | 44 | +9 |
| Scie (entaille) | 38 | 47 | +9 |
| Rocher (carapace) | 46 | 52 | +6 |
| Bête (familier) | 48 | 54 | +6 |
| Longue Nuit (veille) | 39 | 44 | +5 |
| Oursin (riposte) | 57 | 62 | +5 |
| Grand Feu (alambic) | 43 | 47 | +5 |
| Peau Morte (mue) | 36 | 39 | +4 |
| Le Double | 44 | 43 | -1 |
| Saisie (gage) | 38 | 39 | +1 |
| Four (brulure) | 55 | 55 | 0 |
| Berger (benediction) | 55 | 56 | +1 |
| Cierges | 47 | 45 | -2 |
| Forge | 40 | 40 | 0 |
| **Sang** | **34** | **36** | +1 |

Les ponts aident surtout des styles faibles (Pluie, Scie, Clair-Obscur, Longue Nuit). La table gagne 4,5 points : le fil du combat devra durcir un peu les anges pour revenir à sa cible. Le Confessionnal monte vite (58 %) : à surveiller, sans y toucher tant que l'Oursin est à 62 %.

### « La vie est rare » écrase le Sang, et lui seul

Même code, mêmes parties, avec l'ancien réglage de soins (`SOIN=15,30,0`) puis le nouveau. On regarde chaque style **par rapport à la moyenne** de sa colonne, pour ne garder que l'effet propre à chaque style :

- **Sang : -10 points** par rapport à la moyenne. C'est le seul style vraiment touché. Normal : il paie en PV, et ces PV ne reviennent plus.
- Cierges -5 (le cierge blanc soigne, et ce soin est plafonné), Scie -3, Forge -2.
- Ceux qui y gagnent : Grand Feu +7, Oursin +6, Bête +3. Ils évitent les coups au lieu de les soigner.

C'est ce que font les autres jeux du genre : quand le soin devient rare, **éviter le coup vaut plus que le réparer**, et les cartes qui se paient en PV doivent rendre quelque chose (dans Slay the Spire, le Sang de l'Ironclad s'appuie sur ses soins de fin de combat). Dans Melchisedec il ne reste presque plus de soin : le style du Sang n'a plus de quoi rembourser.

### Une règle qui sauve le Sang sans trahir Loïc : le sang versé revient si on gagne vite

Loïc veut que les gentils perdent s'ils traînent. Plutôt qu'un soin, une règle qui **récompense la vitesse** :

> « Si le combat est gagné en 5 tours ou moins, chaque héros récupère les PV que **ses propres cartes** lui ont fait perdre pendant ce combat. »

Les coups des anges ne sont jamais rendus. Une table lente ne récupère rien. Le Sang devient le style qui **joue vite** : il brûle sa vie pour finir le combat avant le 6e tour.

| Réglage (avec les ponts) | Sang | Moyenne |
| --- | --- | --- |
| Rien (aujourd'hui) | 34 % | 47 % |
| La moitié revient, toujours | 49 % | 51 % |
| **Tout revient si gagné en 5 tours ou moins** | **49 %** | 51 % |
| Tout revient si gagné en 4 tours ou moins | 46 % | 50 % |

Le Sang remonte de 15 points, au niveau de la moyenne. La table gagne aussi un peu (+3,5), parce que les autres styles ont aussi des cartes qui coûtent des PV (Saignée, Donner de Soi). C'est codé mais **éteint** (`Balance.SelfBleedReturnPercent = 100` et `SelfBleedFastRounds = 5` pour l'allumer ; variables `SANGRETOUR` et `SANGVITE` dans le Sim). C'est un choix de règle autour de la décision de Loïc, à lui de le valider. À l'écran, il faudrait compter les tours restants (« Sang versé : 6, rendu si l'ange tombe avant le tour 6 »).

## 4 quater. 9 décembre au soir : la Saisie et la Forge, les deux styles les plus bas

Mesures sur la tête aa2a09c du fil du combat, deux séries de 10 000 parties chacune (graines décalées avec `SEEDOFF`), moyenne de la table 53 à 54 %. Au départ, la Saisie (Gage du Rat) est à 44 % et la Forge (l'Épée du Crapaud) à 48-49 %.

**Pourquoi la Saisie perd.** Le Gage ne sert que lorsqu'il atteint les PV de l'ange, et la saisie n'a lieu qu'à la fin du tour des héros. Tant que le seuil n'est pas atteint, le Gage ne fait rien, alors que les anges frappent. Toutes les cartes du style sont entre 44 et 49 % de victoires.

| Essai | Saisie (série 1 / série 2) | Table |
| --- | --- | --- |
| Rien | 44,1 / 43,9 | 53,0 / 53,9 |
| Saisie immédiate : l'ange est saisi dès que son Gage atteint ses PV, pendant le tour | 45,9 / 47,1 | 53,2 / 54,9 |
| Plus de Gage : Mise en Gage 11, Chapardage 7 Gages, Surenchère 10 | 47,1 / 50,4 | 53,5 / 55,4 |
| **Les deux** | **51,6 / 50,9** | 54,4 / 55,7 |

La saisie immédiate rapporte peu en chiffres, mais elle change la façon de jouer. « J'ai mis 20 Gages, descends-le sous 20 ! » : l'allié qui tape voit l'ange tomber sous son coup. C'est exactement le combo à deux, lisible et satisfaisant, que Loïc demande. Je conseille les deux ensemble. À l'écran, il faudrait un trait sur la barre de vie de l'ange, à la hauteur de son Gage. Essai : `/mnt/project-files/recherche/essai-saisie-immediate.diff` (variable `SAISIE=1`).

**Pourquoi la Forge perd.** L'Épée fait presque tous les dégâts du style, et elle repart de zéro à chaque combat : la mise en place est trop lente.

| Essai | Forge (série 1 / série 2) | Table |
| --- | --- | --- |
| Rien | 47,8 / 48,7 | 53,0 / 53,9 |
| L'Épée coûte 1 au lieu de 2 | 69,5 / 69,4 | 58,4 / 59,2 |
| Forge +1 (Coup d'Enclume 4, Ventre-Fourneau 5, Main sur la Garde 3) | 50,5 / 51,8 | 54,0 / 54,8 |
| **Forge +2 (Coup d'Enclume 5, Ventre-Fourneau 6, Main sur la Garde 4)** | **54,5 / 56,8** | 54,6 / 55,6 |

L'Épée à 1 énergie est beaucoup trop forte, à ne pas faire. Forge +2 met le style à la moyenne. Forge +1 ne fait que la moitié du chemin.

### Pourquoi l'Oursin domine (tête c915900)

L'Oursin (riposte) gagne 70 à 71 % de ses parties, pour une moyenne de 56 à 57 %. Ses meilleures cartes sont celles qui **protègent toute la table** : Tous Derrière Moi (9 Armure à chaque héros pour 2 énergie, soit 36 Armure ; 75 % de victoires), Renfort (10 Armure à un allié pour 1 énergie, le double de la grille ; 71 %). Viennent ensuite les épines (Verrues, Peau de Crapaud, Gonflement). Depuis « la vie est rare », chaque PV évité compte jusqu'à la fin de la partie : protéger la table est ce qui vaut le plus. Le Berger du Hibou, l'autre style qui protège la table, est d'ailleurs deuxième (64-66 %).

| Essai (deux séries de 10 000 parties) | Oursin | Table |
| --- | --- | --- |
| Rien | 70,1 / 70,7 | 55,8 / 56,8 |
| Moins d'Armure pour la table : Tous Derrière Moi 6, Renfort 8 | 65,5 / 64,9 | 54,7 / 55,7 |
| Moins d'épines : Verrues 2, Gonflement 3, Peau de Crapaud 3 | 67,1 / 66,9 | 54,7 / 56,2 |
| **Les deux, Tous Derrière Moi à 7** | **63,8 / 64,3** | 54,1 / 55,8 |

Je conseille la dernière ligne. L'Oursin reste un style fort et garde son rôle (« je prends les coups pour les autres ») ; il n'est plus qu'à 3 points environ au-dessus du Berger. La table perd 1 à 1,5 point, parce qu'un Oursin protège ses trois alliés.

## 5. Pour refaire les mesures

La sonde est un fichier local (`Prototype/Sim/Probe.cs` plus trois lignes dans `ArcanaSim.cs`), pas poussé sur la branche du combat pour ne pas la gêner. Elle tient en 120 lignes : je peux la remettre au fil du combat s'il la veut. Variables utilisées pour les essais : `PACKSET` (changer les cartes d'un bagage) et `BAGUP` (bagage amélioré pour certains styles).

## 6. Sources

- Mode Blitz de Slay the Spire 2 : https://slaythespire.wiki.gg/wiki/Slay_the_Spire_2:Blitz et https://pixelpulsegameworld.com/patchnotes/blitz-dread-byrdpip-evolution-sl2-shorter-sessions
- Casey Yano sur la taille du réservoir de cartes et les parties longues : https://www.pcgamer.com/games/roguelike/slay-the-spire-2-dev-says-an-early-idea-was-to-actually-reduce-the-card-pool-but-players-hated-it-we-need-new-stuff/
- Roguebook, des decks plus gros récompensés : https://www.gamedeveloper.com/design/tackling-deckbuilding-design-in-abrakam-s-roguebook
- Coop de Slay the Spire 2 (personnages lents déconseillés) : https://sts2guides.com/en/guides/coop-multiplayer.html
- Le soin rare dans Slay the Spire 2 (prévenir plutôt que soigner) : https://allthings.how/slay-the-spire-2-healing-explained
- Pression du temps et usure dans les jeux coopératifs de crise : https://www.skeletoncodemachine.com/p/crisis-management
- Les autres jeux (Monster Train, Inscryption, Balatro, Teamfight Tactics) : voir `Docs/RECHERCHE_CARTES.md`.
