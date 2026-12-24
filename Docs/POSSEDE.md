# Le possédé : les trois yeux de Melchisédech

Demande de Loïc du 13 décembre (17 h 19, ses mots résumés) : l'onglet sombre propose des objectifs irréalisables ; il n'aime ni la Dîme,
ni la fin d'étage où l'on élit un Chef, ni la phase où l'on pioche des cartes dans le deck des autres ; il faut inciter le possédé à se
servir de ses pouvoirs ; « passe en mode super gamedesigner, étonne-moi ». Puis (17 h 20) : « je ne veux pas que ça alourdisse le
gameplay », et certains événements doivent tirer davantage parti du traître.

Une première version (« Finis ton assiette » : cuillères, assiette, Faim, Repas) a été refusée le 13 décembre à 18 h 31 : « ça alourdit
trop le jeu, c'est trop complexe le truc des cuillères, je veux quelque chose de plus simple et plus impactant ». Leçon : un seul concept,
des effets immédiats et visibles, ni compteur ni jauge. D'où les trois yeux.

## La règle, en clair

- Melchisédech prête au possédé **trois yeux**. Chacun s'ouvre **une fois par étage**. Quand un œil s'ouvre, **toute la table voit
  l'effet, jamais qui l'a voulu**.
  - **L'Œil qui frappe** (en combat) : ce tour-ci, les anges font **double dégâts** au héros choisi (lui-même compris : se viser
    soi-même est une bonne fausse piste).
  - **L'Œil qui réveille** (en combat) : un ange blessé, au choix, regagne **la moitié de la vie qu'il a perdue**.
  - **L'Œil qui piège** (sur la grande carte) : un mystère voisin de la table, ou le Trésor, est gâché. Depuis le 21 décembre il ne lâche plus
    d'ange majeur : c'est le travail du sabotage « Lâcher un ange majeur », une seule fois par possédé (retour des bêta-testeurs : « il a pu
    mettre 2 fois des anges majeurs »). La table voit toujours l'ancienne case, et lit seulement qu'un piège a été posé.
- **Un œil qui n'a pas servi avant la Porte est perdu pour l'étage.** Au nouvel étage, les yeux qui restent se rouvrent.
- **Le murmure** : sur sa page noire, le possédé lit à chaque instant le bon moment, chiffres compris (« Maintenant. L'Œil qui frappe
  sur le Crapaud : les anges vont lui faire 14, et 28 avec l'œil. », « … n'a plus que 30 PV. L'Œil qui réveille lui en rendrait 60. »,
  « L'Œil qui piège sur la case au nord : c'est par là que la table voudra passer. », et, s'il traîne, « Tes deux yeux de combat n'ont
  pas encore servi à cet étage. À la Porte, ils se refermeront pour rien. »). C'est l'incitation demandée : il n'a jamais à calculer.
- **Démasqué** (tribunal, Jugement, Révélation vaincue) : **Melchisédech aura un œil de moins au combat final**, tiré au hasard. Pendant
  l'exploration, le nouveau possédé s'en sert quand même (voir « Un nouveau possédé repart entier »). **Un innocent condamné** lui rend
  un œil (un œil perdu revient pour le final ; sinon un œil déjà ouvert à cet étage se rouvre).
- **Le combat final** : Melchisédech garde dans sa main, dès le premier tour, **les yeux qui lui restent**, en cartes à 0 énergie
  qu'il joue quand il veut (une fois chacune) : l'Œil qui frappe (annoncé au-dessus du héros visé), l'Œil qui réveille (le plus blessé
  de son camp, lui compris, regagne la moitié de ce qu'il a perdu), l'Œil qui piège (Le Greffier le rejoint). Ses PV de base : 900 (au lieu du Règne, de la
  Dîme, de l'Alliance et des Sceaux).

## Un nouveau possédé repart entier (retour des bêta-testeurs, 21 décembre)

« Le deuxième traître a moins de fun comparé au premier, car il ne peut plus rien faire si le premier a tout utilisé. »

- À chaque changement d'hôte (tribunal, Jugement, Révélation vaincue, pacte avec le Diable), le nouveau possédé retrouve **ses trois yeux
  fermés, Détourner la table, la Révélation et ses sabotages** (`ArcanaRun.NewHost`, `ArcanaRun.Possessions`). **Pas « Déplacer la Porte »** si elle
  a déjà bougé à cet étage (Loïc, 24 décembre : « à chaque fois qu'il y a un nouveau [traître], déplacer la porte », c'était trop).
- **La Révélation** : une fois par possédé, et une seule par étage pour la table (`RevealSpent`, `ArcanaGame.Map.cs`).
- Il lit en secret ce qu'il retrouve (journal privé, clé `yeux_rendus`). La table ne lit rien de plus.
- La table garde sa récompense : l'œil perdu manque à Melchisédech au combat final (`EyeV.noFinal`).
- Mesures (2 × 200 parties, anges à 100 % des coups) : 11,2 coups pour le premier possédé, 7,7 à 7,9 pour les suivants, à qui il reste
  moins d'étages.
- Essais : `Prototype/Rules.Tests/DeuxiemePossedeTests.cs`.

## Déplacer la Porte (une fois par étage)

Demande de Loïc du 13 décembre à 20 h 51 : « je veux que le traître ait la possibilité une fois de changer l'emplacement de la porte
dans la game aussi » (comme après un pacte avec le Diable).

- **Une fois par étage, quel que soit le possédé** (depuis le 24 décembre ; `DoorMoveUsed`, remis à zéro par `EyesNewFloor`), sur la grande carte, pendant le vote de direction, le possédé clique « Déplacer la Porte ». Pas de case à
  choisir : la Porte de l'étage part **loin de sa place** (3 cases au moins), sur une case que la table n'a pas vue, et **jamais plus près de la
  table** qu'avant (0 à 2 pas de plus, `GrandMap.FleeDoor` ; 1 à 3 jusqu'au 24 décembre, quand elle ne bougeait qu'une fois par possédé).
- C'est le seul coup qui bouge encore la Porte : le sabotage **« Fausser la Porte » n'existe plus** avec les yeux (`ArcanaGame.SabGone`). La Porte
  part aussi seule après un pacte avec le Diable ; ce déplacement compte pour celui de l'étage.
- **Toute la table le voit, jamais qui** : avis « La Porte a changé de place » (« En un clin d'œil, la Porte de l'étage est partie loin
  de sa place : le possédé l'a voulu. Qui est-ce ? Personne ne le sait. »). **Toutes les annonces tombent**, les faits de la Longue-Vue aussi,
  et **le Chef de l'étage relit la boule** (depuis le Chef par étage du 13 décembre au soir, voir Docs/CHEF.md ; sans lui, on élisait un
  nouveau Chef). Le possédé lit en secret à combien de pas elle est partie.
- La table sait s'il peut encore le faire (`FlowView.doorMoveLeft`), comme elle voit les yeux ouverts.
- **Le murmure** le souffle au bon moment : « La table est à un pas de la Porte. Déplace-la maintenant : tout ce
  qu'ils savent ne vaudra plus rien. » (à 2 pas ou moins ; le bouton de la page noire rougeoie alors).
- Robots : le possédé s'en sert dès que la table est à 2 pas de la Porte ou moins (`ArcanaGame.BotsDoorMoveDist`, variables PORTE_FUIT,
  PORTE_ETAGE, FUITE_GAIN, FUITE_LOIN du Sim).

## Détourner la table (une fois par étage)

Demande de Loïc du 24 décembre : « j'aimerais que ce soit une fois et que l'autre pouvoir, ce soit que quand il active, c'est lui qui décide où
va aller le groupe sur le prochain tour. En haut, en bas, à gauche, c'est lui qui décidera. » Il remplace « Fausser la Porte ».

- Pendant le vote de direction, le possédé clique « Détourner la table », puis une direction (ou la case). Lui seul le sait ; il peut changer
  d'avis jusqu'au départ, et vote comme tout le monde.
- **La table vote, puis part où il a voulu.** Avis pour tous, « La table a été détournée » : l'écriteau voulu (raturé), l'écriteau pris (en
  rouge), jamais qui. La case s'ouvre quand chacun a lu (`ArcanaGame.March`, `Arrive`). Il l'emporte aussi sur l'anneau du Diable.
- Si le vote allait déjà là, rien n'est dépensé et la table n'en sait rien.
- Une fois par étage ; un nouveau possédé le retrouve. Toute la table voit s'il lui en reste un (`FlowView.detourLeft`) : ligne du bas de la
  carte et petite flèche de la barre du haut.
- **Le murmure** le souffle quand la table est à 2 pas de la Porte ou moins et que la Porte a déjà bougé.
- Robots : même moment (`ArcanaGame.BotsDetourDist`, variable DETOUR du Sim, -1 : jamais).
- Mesures (2 × 200 parties, graines 0 et 600, ANGES_COUPS=100), avant → après : pas par partie 25 à 32 → 27 ; Porte déplacée 1,0 → 1,9 fois ;
  table détournée 1,7 fois ; combat final atteint 22 à 25 % → 16 à 18 % ; la table gagne 3 à 4 % → 1 %. Les robots ne se parlent pas et le
  boss final renforcé pèse le plus : à relire avec de vraies parties. Avec l'ancien éloignement de la Porte (`FleeGain = 1`) : 38 pas par partie.

## Ce qui disparaît (en mode « yeux », celui de la grande carte)

Les objectifs secrets de l'onglet sombre, la Dîme et sa boutique, les cinq Voix (Murmure, Grippe, Dissonance, Faux pas, Maléfice), le
Conseil après chaque gardien (l'élection du Chef qui réquisitionne une carte dans le deck d'un autre, l'épinglage) et les bonus
invisibles de la fin. Les Atouts que le Conseil faisait voter sont donnés **derrière la Porte** : un chacun, sans vote.

L'élection du Chef de la grande carte (celui qui voit autour et lit la boule) reste : c'est la carte, pas le possédé. Depuis le 13
décembre au soir, il est élu pour tout l'étage (Conclaves, Suite présidentielle, minuteur : Docs/CHEF.md).

## Ce qui reste

La Révélation, le Diable de la chambre 145 (l'acheteur repart avec tous ses pouvoirs), le Manchot, les fausses pistes, le tribunal,
le Jugement. Les événements qui parlaient de Dîme parlent des yeux : là où « la Dîme montait », **un œil déjà ouvert se rouvre**
(ArcanaGame.Eyes.cs, EyesReword). Le Tour de Garde confié au possédé renforce toujours les anges du combat suivant ; l'avis dit
« Cette nuit, quelqu'un a ouvert la porte ».

## La Cène (un événement qui joue avec le traître)

Une longue table, treize couverts, un pain devant chaque assiette. Chacun tend son pain, **en secret**, à un autre joueur ; **chaque pain
reçu rend 6 PV**. Le possédé peut **empoisonner le sien** : celui qui le mange **perd 10 PV** au lieu d'en gagner. La table lit combien de
pains chacun a reçus et qui a mordu dans le pain empoisonné, **jamais qui l'a tendu**. Mais chacun sait à qui il a donné le sien : si
deux joueurs jurent avoir nourri celui qui n'a reçu qu'un pain, l'un des deux ment. Seulement en mode « yeux », à 3 joueurs au moins.

## Les chiffres (Balance)

`EvilEyePercent = 100` (double dégâts), `WakePercent = 50`, `EyesFinalHp = 900` (× `FinalHpPercent` 80 % depuis le 23 décembre), `CeneBread = 6`, `CenePoison = 10`.
Robots (Sim) : `ArcanaBot.EyeFrappeOdds = 30`, `EyeReveilOdds = 35`, `EyeSelfOdds = 12` (variables FRAPPE, REVEIL, SOI ; YEUX=0 pour
l'ancien possédé).

## Mesures (600 parties de robots, grande carte)

| | la table gagne | final atteint / gagné | Melchisédech |
|---|---|---|---|
| ancien possédé (YEUX=0) | 49 % | 77 % / 64 % | 1 546 PV |
| trois yeux, 900 PV | 48 à 49 % | 73 à 76 % / 64 à 65 % | ~1 170 PV |
| trois yeux + La Cène | 47 à 50 % | 73 à 77 % / 64 à 65 % | ~1 172 PV |

Déplacer la Porte (3 × 600 parties, mêmes graines) : sans ce pouvoir, la table gagne 48,7 % (50, 47, 49) ; avec, le robot possédé
s'en servant dès le premier étage, 47,7 % (44, 50, 49), et 50 % s'il le garde pour le dernier étage (50, 50, 50). La table était à 2 pas
de la Porte, elle se retrouve à 4. La partie s'allonge de 4 pas au premier étage (27 → 31 pas, 14,7 → 16,2 combats) : la table perd du
temps et tout ce qu'elle savait, mais l'équilibre ne bouge pas (plus de combats, c'est aussi plus de cartes et de reliques).

Yeux ouverts par partie : frappe 2,3, réveille 2,05, piège 2,4. Au final, Melchisédech a 1,96 œil en moyenne : la table gagne le final
66 à 69 % contre 2 yeux, 48 à 56 % contre 3. Les yeux pèsent, l'équilibre d'ensemble ne bouge pas.

## Où c'est écrit

- Règles : `Prototype/Rules/Arcana/ArcanaEyes.cs` (yeux, combat, cartes du final), `Prototype/Rules/Flow/ArcanaGame.Eyes.cs` (déroulé,
  murmure, page noire, carte, Déplacer la Porte, Détourner la table), `GrandMap.cs` (`FleeDoor`, `FleeAway = 3`, `FleeGain = 0`, `Move(votes, detour)`), `ArcanaEvents.cs` (`ResolveBread`), `ArcanaContent.cs` (événement « cene ») ; copie exacte dans
  `Unity/Assets/_Project/Scripts/Rules`.
- Vues : `SecretV.eyesOn / eyes / eyeReady / whisper / whisperEye / whisperTarget`, `FlowView.eyesOn / eyes`, `EyeV`.
  Voix d'écran : `voiceOptions` 5 (Œil qui frappe, cible un héros) et 6 (Œil qui réveille, cible un ange blessé).
  Carte : le coup `GridCoupV` d'id 0 (« L'Œil qui piège ») et celui d'id 4 (`ArcanaGame.CoupDoor`, « Déplacer la Porte », `direct` :
  d'un clic, sans case). Page noire : `SecretV.doorMove` (un `EyeV` d'id 3 = `ArcanaGame.DoorMoveId`, `a` = 4) ; `whisperEye = 3`
  quand le murmure souffle de déplacer la Porte. Public : `FlowView.doorMoveLeft`. « Détourner la table » : coup d'id 5 (`CoupDetour`, b = la
  direction, `GridCoupV.aim` = celle déjà choisie), `SecretV.detour` (id 4 = `DetourId`) et `detourDir` ; l'avis remplit `GridV.detourWant / detourTook`. La Cène : `evt.mode = 5` (noms), sans « Rien à déclarer »,
  `evt.canSpoil / spoil / spoilLabel` pour le poison du possédé.
- Lecteur : `oeil_frappe`, `oeil_reveil`, `oeil_piege`, `cene_poison`, `cene_bonne`, `porte_deplacee`, `table_detournee` (sous-titres, `Audio/voix_off.json`).
- Essais : `Prototype/Rules.Tests/EyesTests.cs`, `CeneTests.cs`, `DeplacerPorteTests.cs`, `DetournerTableTests.cs`.

## Un tribunal à chaque fin d'étage (demande de Loïc du 14 décembre)

« Du coup il faut un tribunal à chaque fin d'étage. » Règle (`GrandMapRules.TribunalEveryFloor`, vrai dans `FlowOptions.GrandMap()`) :
dès que la Porte d'un étage est tombée, avant de monter, la table tient le tribunal (vote, verdict). Pas après
la dernière Porte : derrière, c'est Melchisédech. Avec 3 étages, cela fait donc 2 tribunaux (fin de l'étage 1, fin de l'étage 2).
Il remplace le tribunal unique en arrivant au dernier étage et le Jugement (qui faisait doublon : deux procès pour le même étage, c'est
lourd). Démasqué : Melchisédech perd un œil pour le final, la table se soigne, un autre devient possédé. Innocent condamné : l'Opprobre, et
Melchisédech retrouve un œil. Sim : `TRIBUNAL_ETAGE=0` pour l'ancien déroulé.

Textes du tribunal sans accord sur le nom d'un joueur : « X portait Melchisédech : délivrance. », « X n'avait rien mangé, et reçoit
l'Opprobre », verdicts « C'était la bonne âme. » / « Ce n'était pas la bonne âme. ».

Vue : `GridV.tribunalEveryFloor` (vrai), `GridV.tribunals` (tribunaux déjà tenus). La ligne du bas de la carte qui disait « tribunal à
l'étage 3 » doit dire « tribunal à la fin de l'étage » (écran, fil prototype).

### Anges renforcés : la table perd 65 % des parties (demande de Loïc du même matin)

Le tribunal à chaque étage aide la table (robots, 3 × 600 parties) : 44, 42, 45 % avant ; 50, 51, 51 % après (1,71 tribunal par
partie, possédés démasqués 1,19 par partie : les robots jugent bien). Loïc veut 35 % : `Balance.FoeHpPercent` 93 → 99,
`FoeDamagePercent` 95 → 100. Résultat : 35, 34, 35 % (final atteint 62 à 67 %, gagné 52 à 54 %). Les coups ont une marche à 100 :
de 95 à 99, les petits coups perdent 1 point à l'arrondi et rien ne bouge (99 / 99 = 46 %) ; à 100, +1 par coup. Le réglage fin se
fait donc sur les PV. Autres essais (coups / PV) : 100 / 95 = 39 % ; 100 / 97 = 36 à 38 % ; 100 / 100 = 32 à 36 %.

Essais : `Prototype/Rules.Tests/TribunalEtageTests.cs`.
