# Le Conseil

Phase de discussion et de votes publics, jouée après chaque gardien (boss de chapitre) vaincu, sauf celui du dernier chapitre : après la récompense et le trésor, avant le Carole Hotel. Vocal ouvert. Cinq Conseils dans une partie complète, un dans une partie courte. Demandé par Loïc le 2026-12-08 ; règles choisies par Claude.

Le Conseil ne remplace rien : procès-verbal et piste après chaque combat, Veillée et tribunal unique restent tels quels. Les épingles du Soupçon sont celles du tableau d'enquête.

Ce qui rend les votes sérieux : au combat final le possédé joue Melchisédech, pas son héros. Toute carte de son jeu est perdue pour la table.

## Les cinq étapes

0. **Le Bilan.** Totaux du chapitre par joueur (dégâts, aide = Armure et soins donnés, PV perdus, énergie laissée, cartes jouées), rappel des faits du chapitre, et trois titres remis d'office (égalité = personne) : LA MAIN LOURDE (dégâts, +15 pièces), LA BONNE ÂME (aide, +15 pièces), LE TIRE-AU-FLANC (énergie laissée, 3 au moins : inéligible Chef à ce Conseil). Chacun clique « Vu ».
1. **Le Chef.** Vote à main levée, chacun pour un AUTRE joueur. Chef jusqu'au prochain Conseil. Il tranche les égalités de tous les votes publics (chemin, événements, Conseil) et a droit à une Réquisition. Égalité à l'élection : la voix du Chef sortant, sinon le sort.
2. **Les Atouts.** Deux Atouts face visible (min(2, joueurs − 1)). Pour chacun, vote public pour un AUTRE joueur ; personne n'en reçoit deux au même Conseil ; égalité : le Chef tranche, sinon le sort. Le possédé peut piéger en secret un Atout pas encore donné pour 1 Dîme (une fois par Conseil).
3. **La Réquisition.** Tous les jeux sont visibles. Le Chef seul peut prendre UNE carte dans le jeu d'un joueur et la donner à un autre, jamais de ou vers lui-même ; ou ne rien prendre. Ni Malédiction, ni souvenir interdit (montré face cachée) ; le jeu d'origine garde plus de 6 cartes. Public.
4. **Le Soupçon.** Chacun épingle un joueur ou personne. Le plus épinglé, avec au moins 2 épingles, passe « sous surveillance » jusqu'au prochain Conseil : en combat toute la table voit sa main. Égalité : l'épingle du Chef, sinon personne. Si le surveillé n'est pas le possédé (ou s'il n'y a personne), le possédé touche 1 Dîme en secret (bourse seule, jauge publique inchangée).

**Atout piégé** : la première fois qu'il est joué, il ne fait rien, chaque héros debout perd 6 PV (jamais le dernier), puis la carte est saine. L'événement est public, l'auteur ne l'est pas.

## Les 14 Atouts

Cartes sans classe (`ClassId "atout"`, `Rarity.Atout`, liste `Catalog.Atouts`), jamais dans le butin des classes.

| Id | Nom | Coût | Effet |
| --- | --- | --- | --- |
| atout_braise | La Braise | 0 | 7 dégâts à tous les anges, puis passe dans la main de l'allié choisi. Une fois par tour et par héros. Fin du tour : celui qui la tient perd 7 PV. |
| oeil_taupe | L'Œil de la Taupe | 0 | La main du héros choisi se joue à découvert jusqu'à la fin du combat. Pioche 1. Mue. |
| signal | Le Signal | 2 | Marque l'ange au nom de tous les héros debout : Assaut général immédiat. Mue. |
| atout_transfusion | La Transfusion | 0 | Perds 8 PV, l'allié choisi en récupère 16. |
| bouc | Le Bouc émissaire | 1 | L'allié choisi gagne 14 Armure et encaisse ce tour tous les coups des anges. |
| pot_commun | Le Pot commun | 2 | Tous les héros montent à l'Armure du mieux protégé. |
| vases | Les Vases communicants | 1 | Échange tes PV avec ceux de l'allié choisi. Mue. |
| banquet | Le Banquet | 2 | Chaque héros pioche 2 et gagne 1 énergie. Mue. |
| coup_de_theatre | Coup de théâtre | 1 | Chaque héros défausse sa main et en pioche autant. Mue. |
| temps_mort | Temps mort | 3 | Ce tour, aucun ange n'agit ; un gardien est seulement Affaibli. Mue. |
| tribut | Le Tribut | 0 | Chaque AUTRE héros perd 4 PV. Gagne 2 énergies, pioche 2. |
| courte_paille | La Courte Paille | 1 | 30 dégâts. Un héros tiré au sort, toi compris, perd 8 PV. |
| unisson | L'Unisson | 1 | 4 dégâts, +3 par carte que toute la table a jouée ce tour. |
| a_toi | À toi de jouer | 0 | Donne toute ton énergie à l'allié choisi. Il pioche 1. |

Chaque Atout a une scène à dessiner dans `ArcanaCard.Scene`.

## Équilibre (robots)

`dotnet run -c Release --project Prototype/Sim -- conseil 900`

| Format | Table sans Conseil | Avec Conseil |
| --- | --- | --- |
| Partie courte (900) | 61 % | 56 % |
| Six chapitres (300) | 55 % | 57 % |

Partie complète : 4,4 Conseils, surveillance posée à 55 % des Conseils et sur le possédé 82 % de ces fois, 0,53 Réquisition par Conseil, 0,77 piège posé et 0,62 sauté par Conseil, 7 % des Atouts finissent chez le possédé.

## Pour l'écran (Unity)

- Phase `FlowPhase.Council = 9`, musique « evenement », `voiceChat` vrai. Option `FlowOptions.Council` (vrai par défaut, il faut 3 joueurs au moins). Dans Unity, `ArcanaAuthority.CouncilScreens` coupe ou ouvre le Conseil (true depuis que l'écran existe).
- Vue `FlowView.council` (`CouncilV`) : `number`, `stage` (0 à 4), `title`, `text`, `rules` (la règle de l'étape en clair, à afficher telle quelle), `rows` (le Bilan), `titles`, `minutes`, `candidates`, `myVote`, `votedCount`, `ballots` (qui vote pour qui), `atouts`, `atoutIndex`, `atoutTo`, `canTrap`, `trapCost`, `trapped` (possédé seul), `chief`, `decks` (Réquisition : `CardV.takeable`), `iAct`, `lines`. Aussi `FlowView.chief`, `FlowView.watched`, `SeatV.chief`, `SeatV.watched`, `HeroV.open`, `HeroV.openHand`, `CardV.atout`, `CardV.trapped` (possédé seul), cadre de carte « atout ».
- Intentions : `IntentKind.Council = 30` (étape 0 : a = 0 « vu » ; 1 : a = joueur élu ; 2 : a = destinataire de l'Atout courant ; 3, Chef seul : a = joueur source ou −1, b = index dans son jeu, c = destinataire ; 4 : a = joueur épinglé ou −1) et `IntentKind.CouncilTrap = 31` (possédé, étape 2 : a = index de l'Atout ou −1).
- Journal : lignes de kind « conseil » (clés conseil, conseil_chef, conseil_chef_elu, conseil_atout, conseil_atout_donne, conseil_requisition_ouverte, conseil_requisition, conseil_requisition_rien, conseil_soupcon, conseil_surveillance) ; au possédé seul, kind « dime » (conseil_dime, conseil_surveille). Voix off : clé « conseil ». En combat, un piège qui saute émet `AEvent.Cursed` avec le vfx `atout_piege`.
- Code : `Prototype/Rules/Flow/ArcanaGame.Council.cs`, `Prototype/Rules/Arcana/ArcanaAtouts.cs`, tests `Prototype/Rules.Tests/CouncilTests.cs`.

## L'écran dans le jeu (Unity)

`Unity/Assets/_Project/Scripts/UI/CombatScreen.Council.cs`, écrit hors du PC le 8 décembre 2026, à vérifier à l'écran.

- Sur le papier du tribunal : titre de l'étape, les cinq étapes en petit dessous (faites barrées, en cours en rouge), et en bas la règle de l'étape (`council.rules`) dans un cartouche.
- Le Bilan : feuille de chiffres à gauche (en rouge, ceux qui valent un titre), les trois titres à droite, les faits du chapitre dessous, languette « vu ».
- Le Chef, les Atouts, le Soupçon : le rang de cartes du tribunal (`VoteCards`), signes des votants au-dessus de chaque carte, mentions sous les noms (Chef, Tire-au-flanc, Atout reçu, sous surveillance). Aux Atouts, la carte en jeu est à gauche ; le possédé a un billet sombre pour la piéger. Au Soupçon, la fente « Personne ».
- La Réquisition : un rang de petites cartes par joueur ; une carte survolée se lit en grand à droite ; le Chef clique une carte puis « pour untel », ou la languette « ne rien prendre ».
- En combat : une étiquette « voir sa main » sur la carte du joueur surveillé ouvre sa main (`HeroV.openHand`).
- Cadre des Atouts : `Art/UI/carte_cadre_atout.png` ; images : `Resources/CardArt/<id>.png`. Voix off : déclencheur « conseil » dans `Audio/voix_off.json`.
- Test au clic : `ClickTest.LotConseil` (captures dans `ArtDirection/conseil/`).

## Démo du navigateur

`Docs/demo/conseil.js` (écran), Atouts portés dans `engine.js`. Sur l'écran-titre : « Essayer tout de suite le Conseil ». Dans une partie normale, un Conseil après II · Le Chœur et un après Gabriel. Captures : `/mnt/project-files/conseil/`.

## Laissé de côté

Le « Toast » secret (récompenser un joueur en cachette) et le « Pacte » entre deux joueurs : idées proposées à Loïc, pas faites, pour ne pas alourdir le Conseil.
