# Melchisédech : le système de combat

Ce document décrit le combat tel qu'il est codé dans `Prototype/Rules/Arcana/` (moteur C#, 16 tests) et jouable dans la démo navigateur (`Docs/demo/index.html`). Tous les chiffres viennent du moteur ; l'équilibrage a été réglé sur 2 000 parties simulées par configuration.

## 1. Ce que font les meilleurs jeux, et ce qu'on en garde

| Jeu | Ce qui marche | Ce qu'on reprend |
| --- | --- | --- |
| SPAM (Steam 2902720) | 4 cartes toujours sur la table, pas de pioche ni de mana. Chaque pouvoir a un anneau de recharge. Boutique tous les 2 tours : 1 amélioration parmi 3. Les points d'élément s'accumulent toute la partie. | La base exacte demandée par Loïc : 4 cartes, recharges, boutique de greffes « 1 parmi 3 », accumulation qui récompense de se concentrer. |
| Slay the Spire (1 et 2, coop à 4) | Intentions des monstres visibles : chaque tour est un petit problème à résoudre. En coop, les meilleures cartes ciblent un allié ou réagissent à ce que jouent les autres. | Intentions visibles. Des pouvoirs qui ciblent un allié (Absolution, Fausse Pièce) et des effets qui dépendent des autres. |
| Balatro | Des multiplicateurs qu'on voit monter, un déclenchement en cascade avec du son et de l'écran qui tremble. C'est ce qui se clippe. | Le Grand Arcane : un compteur à quatre quartiers visible sur chaque monstre, qui explose quand il est plein. |
| Monster Train | Les statuts s'empilent et se multiplient entre clans. | Les Présages se combinent deux à deux (six réactions nommées). |
| Inscryption | Le jeu ment au joueur, la table elle-même est inquiétante. | La Voix sans Bouche : un monstre qui fait exactement ce que fait le possédé, pour que le doute soit permanent. |
| Backpack Battles | Les objets se renforcent par voisinage : on lit sa « build » d'un coup d'œil. | Les greffes s'affichent sur la carte, visibles de tous. La build de chacun est publique, donc discutable. |
| Among Us, Secret Hitler, Blood on the Clocktower | Le traître gagne quand ses mauvais coups ressemblent à de la malchance ou à de la maladresse. Les infos publiques incomplètes font parler. Les bons joueurs se font accuser à tort. | Chaque sabotage a un alibi : un choix de greffe défendable, une cible « presque bonne », un effet anonyme qu'un monstre produit aussi. |

Trois règles de conception en découlent :

1. **Un seul objectif d'équipe, visible à l'écran.** Les quatre classes remplissent ensemble la même roue. Tout le monde voit qui y contribue et qui n'y contribue pas.
2. **Tout sabotage doit pouvoir se plaider.** Le possédé n'a aucune action « interdite » : il fait des choix légaux, un peu moins bons.
3. **Un moment fort toutes les deux minutes.** Grand Arcane, sauvetage in extremis du Pape, Bonneteau qui retourne une attaque : chacun a sa mise en scène.

## 2. Le tour de jeu

- Chaque héros a **4 cartes, toujours disponibles**. Pas de pioche, pas d'énergie.
- Chaque carte a **un pouvoir actif avec une recharge** (1 = chaque tour, 3 = un tour sur trois, etc.) et **un passif** permanent.
- Les 4 joueurs jouent **en même temps**. À son tour, un joueur active autant de cartes prêtes qu'il veut, dans l'ordre qu'il veut, puis valide.
- Les **intentions des monstres sont visibles** (qui ils attaquent, de combien).
- Fin du tour des héros : **les Présages se révèlent** (brûlures, réactions, Grand Arcane), puis les monstres agissent, puis les recharges baissent de 1 et l'armure retombe à 0.
- Les **ultimes** (une carte par classe, celle qui porte le numéro d'arcane) ne sont pas prêts au premier tour.

## 3. Les Présages et le Grand Arcane

Chaque classe pose sur les monstres un Présage, une des quatre enseignes du Tarot :

| Enseigne | Présage | Classe | Effet seul |
| --- | --- | --- | --- |
| Épée | Entaille | Crapaud | Chaque coup reçu par le monstre fait +1 dégât par Entaille. Ne disparaît pas. |
| Bâton | Brûlure | Serpent | En fin de tour, le monstre subit autant de dégâts que de Brûlures, puis en perd 1. |
| Coupe | Aveu | Hibou | Le premier coup de chaque héros sur ce monstre, à chaque tour, soigne ce héros d'autant de PV que d'Aveux. |
| Denier | Dette | Rat | S'accumule sans limite. Le Rat l'encaisse avec Le Mat : 4 dégâts par Dette. |

**Réactions à deux** (en fin de tour, sans rien consommer) :

| Présages | Réaction | Effet |
| --- | --- | --- |
| Épée + Bâton | Forge | La Brûlure fait +2 dégâts par Entaille. |
| Bâton + Denier | Contagion | +1 Brûlure sur tous les autres monstres. |
| Bâton + Coupe | Encens | Tous les héros récupèrent 1 PV. |
| Épée + Coupe | Sacrement | +2 armure pour tous les héros avant l'attaque des monstres. |
| Épée + Denier | Rançon | La Dette du monstre grossit de 1. |
| Coupe + Denier | Simonie | À partir de 4 Aveux + Dettes, le monstre frappe 25 % moins fort ce tour. |

**Tierce** : trois Présages différents sur un monstre font, en plus, autant de dégâts que le total des Présages.

**Grand Arcane** : quand un monstre porte **au moins 2 de chacun des quatre Présages** en fin de tour, tout explose. Le monstre subit **3 dégâts par Présage**, les autres monstres la moitié, il est sonné (les boss frappent à moitié), chaque héros récupère 3 PV, et la roue se vide.

C'est le cœur du jeu : la roue à quatre quartiers est affichée sous chaque monstre, et chacun voit quel quartier manque. Avec une équipe qui se concentre sur la même cible, le premier Grand Arcane tombe au tour 2. Le Rat a un vrai dilemme : encaisser sa Dette tout de suite avec Le Mat, ou la laisser pour le Grand Arcane.

À moins de 4 joueurs, il faut aligner les Présages des classes présentes.

## 4. Les quatre classes

**Crapaud, le Guerrier (VII · Le Chariot, Épée).** Le mur. Il lit les intentions : son coup de base frappe plus fort les monstres qui s'apprêtent à attaquer, et sa provocation se joue le tour où les gros coups tombent. 58 PV.

| Carte | Recharge | Pouvoir | Passif |
| --- | --- | --- | --- |
| **Coup de Langue** | chaque tour | 5 dégâts. Pose 1 Entaille. | *Gobe-mouche.* +3 dégâts contre un monstre qui s'apprête à attaquer. |
| **Peau de Pierre** | tous les 3 tours | Provoque tous les monstres. +8 armure. | *Carapace hargneuse.* Chaque coup encaissé par ton armure donne 1 Rage (max 3). Ton prochain coup fait +3 par Rage. |
| **Écrasement** | tous les 3 tours, prête au tour 2 | 9 dégâts, +4 par type de Présage sur la cible. | *Marécage.* Tu commences chaque combat avec 5 armure. |
| **VII · Le Chariot** | tous les 5 tours, prête au tour 3 | 6 dégâts à tous les monstres. Pose 2 Entailles à tous. | *Second souffle.* La première fois que tu passes sous la moitié de tes PV, cette carte est prête. |

Cartes de butin (remplacent une des quatre) :

| Carte | Recharge | Pouvoir | Passif |
| --- | --- | --- | --- |
| **L'Enclume** | tous les 2 tours | 8 dégâts. Pose 3 Entailles. | *Fil du rasoir.* Chaque fois que tu poses des Entailles, tu en poses 1 de plus. |
| **Gobe-Tout** | tous les 3 tours | 12 dégâts. Vole l'armure de la cible. | *Peau épaisse.* +2 armure chaque fois que tu actives une carte. |
| **Rempart de Vase** | tous les 3 tours | +6 armure à toute l'équipe. Provoque. | *Douves.* Tu commences chaque combat avec 8 armure. |

**Rat, le Bouffon (0 · Le Mat, Denier).** Le tricheur. Sa première carte de chaque tour est anonyme pour les autres, ce qui en fait le suspect permanent. Il copie le dernier pouvoir d'un allié et retourne les intentions des monstres. 42 PV.

| Carte | Recharge | Pouvoir | Passif |
| --- | --- | --- | --- |
| **Pickpocket** | chaque tour | 3 dégâts. Pose 2 Dettes. | *Héritage.* Quand un monstre endetté meurt, sa Dette passe à un autre monstre. |
| **Bonneteau** | tous les 3 tours, prête au tour 2 | Échange l'intention de la cible avec celle du monstre le moins dangereux. Pose 2 Dettes. | *Main leste.* Ta première carte de chaque tour est jouée anonymement : les autres voient « Quelqu'un ». |
| **Fausse Pièce** | tous les 2 tours | Copie le dernier pouvoir joué par un allié ce tour, greffes comprises. | *Esquive.* +1 armure chaque fois que tu actives une carte. |
| **0 · Le Mat** | tous les 4 tours, prête au tour 2 | Encaisse toute la Dette de la cible : 4 dégâts par Dette. | *Magot.* Tu gagnes 1 armure par Dette encaissée. |

Cartes de butin (remplacent une des quatre) :

| Carte | Recharge | Pouvoir | Passif |
| --- | --- | --- | --- |
| **L'Usurier** | tous les 2 tours | Pose 2 Dettes à tous les monstres. | *Taux variable.* Chaque fois que tu poses des Dettes, tu en poses 1 de plus. |
| **Grelots** | tous les 2 tours | 3 coups de 1 à 5 dégâts. Pose 1 Dette. | *Pirouette.* +1 armure chaque fois que tu actives une carte. |
| **Poche Percée** | tous les 3 tours | Réduit de 1 toutes les recharges d'un allié. | *Main leste.* Ta première carte de chaque tour est jouée anonymement. |

**Hibou, le Prêtre (V · Le Pape, Coupe).** Le soigneur. Son passif Tournée récompense de changer de cible à chaque soin : un Hibou qui soigne toujours le même, ou jamais celui qui en a besoin, se voit. 44 PV.

| Carte | Recharge | Pouvoir | Passif |
| --- | --- | --- | --- |
| **Hululement** | chaque tour | Soigne 3 PV et donne 2 armure à un allié. | *Tournée.* +2 soin si la cible n'est pas celle de ton soin précédent. |
| **Confession** | tous les 2 tours | 4 dégâts. Pose 2 Aveux. | *Œil de nuit.* Les intentions cachées des monstres sont révélées à toute l'équipe. |
| **Absolution** | tous les 3 tours, prête au tour 2 | Purifie les cartes maudites d'un allié, réduit de 2 sa plus longue recharge, +3 armure. | *Bénédiction.* Un allié que tu soignes fait +2 dégâts à son prochain coup. |
| **V · Le Pape** | tous les 5 tours, prête au tour 3 | Soigne 5 PV à toute l'équipe. Personne ne peut mourir ce tour. | *Veille.* Quand un allié passe sous 25 % de ses PV, la recharge de cette carte baisse de 1. |

Cartes de butin (remplacent une des quatre) :

| Carte | Recharge | Pouvoir | Passif |
| --- | --- | --- | --- |
| **Calice Plein** | tous les 2 tours | Pose 4 Aveux. | *Longue confession.* Chaque fois que tu poses des Aveux, tu en poses 1 de plus. |
| **Matines** | tous les 3 tours | +5 armure à toute l'équipe. Le prochain coup de chacun fait +3. | *Tournée.* +3 soin si la cible n'est pas celle de ton soin précédent. |
| **Encensoir** | tous les 2 tours | 6 dégâts. Soigne 5 PV à l'allié le plus blessé. | *Œil de nuit.* Les intentions cachées des monstres sont révélées à toute l'équipe. |

**Serpent, le Mage (I · Le Bateleur, Bâton).** L'accélérateur. Il empile les Brûlures, annule une action ennemie, et son ultime déclenche les Présages tout de suite au lieu d'attendre la fin du tour. 40 PV.

| Carte | Recharge | Pouvoir | Passif |
| --- | --- | --- | --- |
| **Crachat de Braise** | chaque tour | 2 dégâts. Pose 2 Brûlures. | *Venin ardent.* Chaque fois que tu poses des Brûlures, tu en poses 1 de plus. |
| **Mue de Fumée** | tous les 3 tours | Pose 1 Brûlure à tous les monstres et les affaiblit de 25 % ce tour. | *Nuée.* +1 Brûlure s'il reste au moins 3 monstres. |
| **Regard Hypnotique** | tous les 4 tours, prête au tour 2 | Annule l'action de la cible ce tour. 4 dégâts. | *Alchimie.* Tes coups font +2 par type de Présage sur la cible. |
| **I · Le Bateleur** | tous les 5 tours, prête au tour 3 | 8 dégâts, puis les Présages de la cible se déclenchent tout de suite. | *Braises.* Les Brûlures font 2 dégâts de plus à chaque fin de tour. |

Cartes de butin (remplacent une des quatre) :

| Carte | Recharge | Pouvoir | Passif |
| --- | --- | --- | --- |
| **Brasier** | tous les 3 tours | Pose 7 Brûlures. | *Venin ardent.* Chaque fois que tu poses des Brûlures, tu en poses 1 de plus. |
| **Constriction** | tous les 3 tours | Affaiblit la cible de 50 % ce tour. 6 dégâts. | *Alchimie.* Tes coups font +2 par type de Présage sur la cible. |
| **Alambic** | tous les 2 tours | 4 dégâts, +5 par type de Présage sur la cible. | *Tisons.* Les Brûlures font 1 dégât de plus à chaque fin de tour. |

## 5. Le Colporteur : la boutique de greffes

Tous les **3 tours** de combat, le Colporteur passe. Chaque joueur reçoit **3 greffes tirées du deck de sa classe** (8 greffes par classe) et peut en poser une sur une de ses cartes, **2 greffes au plus par carte**. Les greffes restent pour toute la partie. L'offre est privée, **le choix est annoncé à tout le monde**.

Chaque deck contient 6 greffes saines et **2 greffes pièges**. Un piège n'est pas une arnaque : son texte dit la vérité, et il a l'air d'un bon coup (plus de dégâts tout de suite). Mais il casse la mécanique d'équipe : il dévore les Présages, les éparpille, ou tire au hasard. Tout le monde voit passer des pièges (deux offres sur trois en contiennent au moins un), donc en prendre un n'est pas une preuve. En prendre deux commence à se voir.

**Deck du Crapaud**

| Greffe | Rareté | Effet | |
| --- | --- | --- | --- |
| Aiguisé | Commune | +3 dégâts. |  |
| Marteau | Commune | Pose 1 Entaille de plus sur la cible. |  |
| Réflexes | Commune | Recharge -1. |  |
| Carapace | Commune | +2 armure chaque fois que tu actives une carte. |  |
| Tambour de guerre | Rare | Le prochain coup de chaque allié fait +2. |  |
| Roue du Chariot | Légendaire | 4 dégâts aux autres monstres. |  |
| Gloutonnerie | Rare | +6 dégâts. Dévore ensuite tous les Présages de la cible (1 dégât chacun). | **piège** |
| Furie aveugle | Commune | +5 dégâts, mais la cible est tirée au hasard. | **piège** |

**Deck du Rat**

| Greffe | Rareté | Effet | |
| --- | --- | --- | --- |
| Intérêts | Commune | Pose 1 Dette de plus sur la cible. |  |
| Doigts agiles | Commune | Recharge -1. |  |
| Lame cachée | Commune | +3 dégâts. |  |
| Recel | Rare | Vole l'armure de la cible. |  |
| Complice | Rare | +3 armure à l'allié le plus blessé. |  |
| Jackpot | Légendaire | Un coup de plus : 1 à 12 dégâts. |  |
| Encaissement immédiat | Rare | Encaisse tout de suite la Dette de la cible : 2 dégâts par Dette. | **piège** |
| Monnaie de singe | Commune | +3 dégâts. Les Présages de cette carte tombent sur des monstres au hasard. | **piège** |

**Deck du Hibou**

| Greffe | Rareté | Effet | |
| --- | --- | --- | --- |
| Baume | Commune | +3 soin. |  |
| Vêpres | Commune | Recharge -1. |  |
| Calice | Commune | Pose 1 Aveu de plus sur la cible. |  |
| Plumes d'acier | Commune | +3 armure à l'allié le plus blessé. |  |
| Sermon | Rare | Le prochain coup de chaque allié fait +2. |  |
| Miracle | Légendaire | Réduit de 1 la plus longue recharge de chaque allié. |  |
| Charité aveugle | Commune | +5 soin, mais l'allié soigné est tiré au hasard. | **piège** |
| Purification | Rare | +4 dégâts. Efface les autres Présages de la cible (sauf les Aveux). | **piège** |

**Deck du Serpent**

| Greffe | Rareté | Effet | |
| --- | --- | --- | --- |
| Tison | Commune | Pose 1 Brûlure de plus sur la cible. |  |
| Sang froid | Commune | Recharge -1. |  |
| Crocs | Commune | +3 dégâts. |  |
| Écailles | Commune | +2 armure chaque fois que tu actives une carte. |  |
| Miroir de fumée | Rare | Affaiblit la cible de 25 % ce tour. |  |
| Ouroboros | Légendaire | Pose 1 Brûlure à tous les monstres. |  |
| Combustion | Rare | Les Brûlures de la cible explosent tout de suite : 2 dégâts chacune. | **piège** |
| Éparpillement | Commune | +3 dégâts. Les Présages de cette carte tombent sur des monstres au hasard. | **piège** |

## 6. Synergies entre classes

- **Le Grand Arcane** demande les quatre classes sur la même cible. C'est la synergie principale.
- **Crapaud + Serpent (Forge).** Chaque Entaille ajoute 2 dégâts à la Brûlure de fin de tour. Le Chariot pose 2 Entailles à tous les monstres juste avant une Mue de Fumée.
- **Hibou + tout le monde (Aveu, Bénédiction).** Chaque héros qui frappe un monstre « confessé » se soigne. Un allié soigné par le Hibou frappe +2 au coup suivant.
- **Hibou + ultimes (Absolution).** Réduit de 2 la plus longue recharge d'un allié : le Chariot ou le Bateleur reviennent plus tôt. Elle retire aussi les malédictions posées par le possédé.
- **Rat + n'importe qui (Fausse Pièce).** Copie le dernier pouvoir joué par un allié, greffes comprises. L'ordre de jeu compte : « joue ton Chariot, je le copie ».
- **Rat + Crapaud (Rançon, Bonneteau).** Les Entailles font grossir la Dette. Le Bonneteau envoie la plus grosse attaque sur un monstre qui ne faisait rien, pendant que le Crapaud provoque le reste.
- **Serpent (Le Bateleur).** Déclenche les Présages tout de suite : un Grand Arcane en plein tour, avant que le Greffier n'efface la roue.
- **Alchimie (Serpent) et Écrasement (Crapaud).** Leurs coups font plus de dégâts par type de Présage sur la cible : ils récompensent la roue pleine même avant l'explosion.

## 7. Le possédé : saboter sans se faire prendre

Le traître est une âme possédée par Melchisédech. Il a trois familles d'outils, de la plus discrète à la plus risquée.

**1. Mal jouer, légalement.** Poser son Présage sur le mauvais monstre (« je préparais le suivant »). Garder son ultime (« je l'économisais pour le boss »). Soigner celui qui en a le moins besoin. Encaisser la Dette un tour trop tôt. Ne pas provoquer le tour où le gros coup tombe.

**2. Les greffes pièges.** Voir la section 5. C'est le sabotage le plus rentable et le plus défendable, parce qu'il est permanent et que le choix se plaide.

**3. Les Voix.** 3 charges par combat, une par tour. L'effet s'affiche pour tous comme « Une voix… », sans auteur.

| Voix | Effet | Alibi |
| --- | --- | --- |
| Murmure | La plus grosse attaque d'un monstre se tourne vers l'allié choisi. | Les monstres changent déjà de cible quand le Crapaud provoque. |
| Engourdissement | +2 tours de recharge sur une carte d'un allié. | L'Ophanim et Melchisédech font pareil à toute l'équipe. |
| Parjure | Efface le Présage le plus faible d'un monstre : la roue ne se remplit pas. | Gabriel le fait, le Greffier efface toute la roue. |
| Stigmate | Maudit une carte d'un allié : passif éteint, recharge +1 jusqu'à la fin du combat. Le Hibou peut la purifier. | La Voix sans Bouche le fait. |
| Faux pas | Le prochain soin ou bouclier du possédé part sur un autre allié au hasard. | La greffe « Charité aveugle » fait la même chose. |

**La Voix sans Bouche** est un monstre dont l'intention est cachée et qui produit exactement ces effets, avec le même texte. Tant qu'elle est en vie, une voix peut venir d'elle. Le Hibou, avec Œil de nuit, révèle ses intentions : si le Hibou annonce « elle attaque ce tour » et qu'une voix frappe quand même, il y a un possédé dans la pièce. C'est un indice que seule une classe peut donner, et le Hibou peut mentir s'il est le possédé.

**Ce qui trahit le possédé** (tout est public) : la roue qui ne se remplit jamais du même quartier, les greffes qu'il a choisies, les petits carrés de recharge de ses cartes visibles sous son portrait (un ultime prêt depuis trois tours et jamais joué), et la première carte anonyme du Rat.

**Écran de fin** : la liste complète des voix utilisées, tour par tour, avec leur auteur. Le moteur les enregistre toutes.

## 8. L'hôtel : le camp entre les combats

Le camp est un hôtel délabré tenu par un animal. Tout le monde choisit **en secret, en même temps**, une chambre ; le registre du tenancier affiche ensuite **ce qui a été pris, sans dire par qui**.

| Chambre | Effet | Ce que voit le groupe |
| --- | --- | --- |
| La Chambre (repos) | +30 % de PV. | « Un client a dormi. » |
| L'Atelier (forge) | Améliore une de ses 4 cartes : recharge -1 ou effet +30 %. | « On a entendu marteler. » |
| Le Comptoir (greffe) | Une offre du Colporteur hors combat : 1 greffe parmi 3. | Le nom de la greffe choisie, avec son auteur. |
| Le Judas (veille) | Renonce au soin pour un indice vrai, tiré dans le journal du moteur : « le possédé n'est pas le Rat », « une voix a été lancée au tour 3 du dernier combat », « quelqu'un a pris une greffe piège ». | « Quelqu'un a veillé. » |
| L'Ascenseur (pari) | Monte à un étage au hasard : une carte de butin, ou une malédiction sur une de ses cartes au prochain combat. | Le résultat, sans l'auteur. |
| **Chambre 14 (possédé seulement)** | Souille l'hôtel : tout le monde perd 5 PV max, ou la prochaine boutique de chaque allié contient 2 pièges. Compte comme une chambre normale dans le registre. | « Une chambre n'a pas été faite. » |

Ce qui sert la déduction : le registre donne **le compte des chambres**. Si trois joueurs jurent avoir dormi et que le registre n'affiche que deux repos, quelqu'un ment. Le possédé doit donc choisir quelle chambre il prétendra avoir prise, et un vrai dormeur peut le contredire. Un joueur qui a veillé peut aussi mentir sur son indice, mais l'indice vrai est stocké et montré à l'écran de fin.

**Le tenancier** vend une fois par séjour, contre des PV max ou une greffe, **la clé d'une chambre** : le joueur voit ce qu'un autre joueur a réellement choisi. C'est la seule vérification directe du jeu, et elle coûte cher.

Remarque : le Cecil Hotel est un lieu réel, lié à des drames réels et à des personnes réelles. Pour une sortie Steam, je conseille un hôtel inventé qui en garde l'ambiance (un nom, une enseigne, une histoire à nous), à décider avec le fil qui écrit l'histoire.

## 9. Bestiaire : le Paradis

| Monstre | PV (à 4) | Schéma d'actions | Rôle |
| --- | --- | --- | --- |

| **Chérubin Affamé**. Un visage d'enfant, trop de dents. | 150 | attaque 18, attaque 11×2, armure 20 | Chair à canon agressive. Apprend à lire les intentions. |
| **Le Clairon**. Un ange dont la tête est une trompette. | 190 | attaque tous 13, attaque 29, force +3 | Frappe tout le groupe : la provocation du Crapaud ne suffit pas. |
| **Choriste**. Chante, et les plaies des anges se referment. | 95 | attaque 16, soigne les monstres de 18, attaque 18 | Soigneur ennemi : à tuer en premier ou à sonner. |
| **Le Greffier**. Raye des noms dans le Livre de Vie. | 170 | attaque 18, attaque 23, efface tous les Présages | Efface la roue tous les 3 tours : il faut déclencher le Grand Arcane avant. |
| **Voix sans Bouche**. Un écho de Melchisédech. Fait exactement ce que ferait le possédé. | 120 | voix (caché), attaque 21, voix (caché), attaque 16×2 | Alibi du possédé. Intentions cachées, sauf pour le Hibou. |
| **L'Ophanim**. Élite. Des roues dans des roues, couvertes d'yeux. | 645 | attaque 36, engourdit une carte de chaque héros, attaque tous 21, armure 35, attaque 23×2 | Élite. Engourdit toute l'équipe, encaisse beaucoup. Insensible à l'hypnose (frappe à moitié). |
| **Gabriel aux Mille Yeux**. Boss. L'annonciateur. Il vous a vus venir. | 1120 | attaque tous 18, attaque 42, efface un Présage, attaque 21×2, force +3, attaque tous 23. Enragé : attaque tous 29, attaque 52, efface tous les Présages, attaque 26×2 | Boss du chapitre 1. Efface un Présage, se renforce, s'enrage sous 40 % de PV. |
| **Melchisédech**. Boss final. Roi de Salem, prêtre sans père ni mère, sans commencement ni fin. | 1430 | attaque 47, engourdit une carte de chaque héros, attaque tous 26, voix (caché), attaque 29×2, force +4. Enragé : attaque tous 34, attaque 62, efface un Présage, attaque 34×2 | Boss final. Engourdit, lance des voix, s'enrage sous 35 % de PV. |

Rencontres du prototype : Le Parvis (2 Chérubins, 1 Choriste), Le Chœur (Clairon, 2 Choristes), Le Greffe (Greffier, Chérubin, Clairon), L'Écho (Voix sans Bouche, 2 Chérubins), L'Ophanim (élite, avec 1 Choriste), Gabriel (boss, avec 1 Voix sans Bouche), Melchisédech (boss final, avec 1 Greffier).

Pistes pour Melchisédech en boss final, à coder ensuite : il n'a « ni commencement ni fin », donc sa barre de vie n'a pas de bout visible ; il parle par la bouche du possédé (au moment de l'enrage, le possédé encore caché reçoit une charge de voix en plus) ; et il propose à chaque joueur, en privé, un marché qui soigne ce joueur et blesse le groupe.

## 10. Équilibrage : ce que disent les simulations

2 000 parties par ligne, bots qui jouent les 4 héros. « Coordonnés » : ils visent tous la même cible. « Chacun pour soi » : cibles au hasard. « Possédé » : un bot qui sabote discrètement (vise à côté une fois sur deux, prend les pièges, lance ses voix).

Combats isolés, équipe neuve et coordonnée :

| Combat | Victoires | Tours | PV restants | Grands Arcanes |
| --- | --- | --- | --- | --- |
| Le Parvis | 100 % | 4,1 | 76 % | 1,2 |
| Le Chœur | 100 % | 4,3 | 79 % | 1,0 |
| Le Greffe | 100 % | 5,3 | 77 % | 1,8 |
| L'Écho | 100 % | 4,5 | 88 % | 1,4 |
| L'Ophanim (élite) | 100 % | 9,2 | 81 % | 3,5 |
| Gabriel (boss) | 91 % | 12,4 | 54 % | 3,8 |
| Melchisédech (boss final) | 99 % | 15,0 | 47 % | 7,3 |

Chapitre complet (3 combats, élite, hôtel, boss) :

| Équipe | Chapitre gagné | Tours | Grands Arcanes |
| --- | --- | --- | --- |
| 4 coordonnés | 98,6 % | 23,8 | 7,4 |
| 4 chacun pour soi | 86,7 % | 31,1 | 3,7 |
| 3 coordonnés + 1 possédé | 89,1 % | 28,2 | 3,3 |
| possédé = Crapaud | 87,4 % | 28,5 | 5,0 |
| possédé = Rat | 94,4 % | 25,6 | 2,5 |
| possédé = Hibou | 90,6 % | 30,8 | 3,0 |
| possédé = Serpent | 80,2 % | 27,5 | 2,5 |

Ce qu'il faut en lire :

- **La coordination paie.** Sur Gabriel seul : 91 % contre 73 %, et deux fois plus de Grands Arcanes. Les bots coordonnés sont un plafond bas, des humains qui se parlent feront mieux.
- **Le possédé pèse autant qu'une équipe qui ne se parle pas**, sans jamais faire un geste interdit. Il divise par deux le nombre de Grands Arcanes. C'est le niveau voulu : il ne gagne pas le combat à lui seul, il use le groupe pour ses objectifs de corruption et pour le boss.
- **Les quatre classes sabotent à peu près autant** (80 à 94 %). Le Rat possédé est le plus faible, le Serpent le plus fort : à corriger au playtest, par exemple en donnant au Rat une cinquième voix.
- **Melchisédech est trop facile** pour un boss final à forces égales (99 %). C'est normal ici : il est simulé avec une équipe neuve au chapitre 1. Les chapitres suivants montent la force des monstres (réglage `StrengthPercent`) ; ses mécaniques propres restent à écrire.
- À 3, 2 et 1 joueurs, les PV et dégâts des monstres sont réduits (68/74 %, 42/50 %, 14/18 %) : 96 %, 93 % et 56 % de chapitres gagnés. Le solo reste provisoire.

Refaire les chiffres : `dotnet run --project Prototype/Sim -- arcanes tout 2000`.

## 11. Pour le fil Unity

- Le moteur est dans `Prototype/Rules/Arcana/` (namespace `Deck.Rules.Arcana`), sans dépendance à Unity. Il ne touche pas à l'ancien `Combat` ni à `Run`.
- Entrées : `ArcanaCombat.Activate(joueur, carte, cible)`, `EndTurn(joueur)`, `ChooseGraft(joueur, offre, carte)`, `UseShadow(joueur, voix, cible, carte)`.
- Sorties : une liste d'`ArcanaEvent` avec `Kind`, `Actor`, `Target`, `Amount`, `Vfx` (la clé d'effet visuel, voir `Docs/VFX.md`) et une visibilité (public, privé, hôte seul). `VisibleTo(events, joueur)` filtre ce qu'un client a le droit de recevoir.
- Noms dans le code : Engourdissement = `ShadowOp.Grippe`, Parjure = `ShadowOp.Dissonance`, Stigmate = `ShadowOp.Malefice`. Les identifiants des monstres sont restés ceux d'avant le changement d'univers (`rongeur` = Chérubin, `hurleur` = Clairon, `larve` = Choriste, `gomme` = Greffier, `ombre` = Voix sans Bouche, `pendu` = Ophanim, `lune` = Gabriel, `diable` = Melchisédech).
- `ArcanaCombat.Loadouts()` rend l'état des 4 héros (PV, cartes, greffes) à réinjecter au combat suivant.
- Reste à faire côté règles : brancher ce combat dans `Run` à la place de l'ancien, l'amélioration de carte à l'Atelier, les chambres de l'hôtel, les mécaniques propres à Melchisédech.
