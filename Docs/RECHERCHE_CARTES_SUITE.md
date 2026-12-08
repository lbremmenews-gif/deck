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

## 5. Pour refaire les mesures

La sonde est un fichier local (`Prototype/Sim/Probe.cs` plus trois lignes dans `ArcanaSim.cs`), pas poussé sur la branche du combat pour ne pas la gêner. Elle tient en 120 lignes : je peux la remettre au fil du combat s'il la veut. Variables utilisées pour les essais : `PACKSET` (changer les cartes d'un bagage) et `BAGUP` (bagage amélioré pour certains styles).

## 6. Sources

- Mode Blitz de Slay the Spire 2 : https://slaythespire.wiki.gg/wiki/Slay_the_Spire_2:Blitz et https://pixelpulsegameworld.com/patchnotes/blitz-dread-byrdpip-evolution-sl2-shorter-sessions
- Casey Yano sur la taille du réservoir de cartes et les parties longues : https://www.pcgamer.com/games/roguelike/slay-the-spire-2-dev-says-an-early-idea-was-to-actually-reduce-the-card-pool-but-players-hated-it-we-need-new-stuff/
- Roguebook, des decks plus gros récompensés : https://www.gamedeveloper.com/design/tackling-deckbuilding-design-in-abrakam-s-roguebook
- Coop de Slay the Spire 2 (personnages lents déconseillés) : https://sts2guides.com/en/guides/coop-multiplayer.html
- Les autres jeux (Monster Train, Inscryption, Balatro, Teamfight Tactics) : voir `Docs/RECHERCHE_CARTES.md`.
