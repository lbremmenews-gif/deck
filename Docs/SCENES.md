# Chaque événement dans son lieu

Demande de Loïc, 10 décembre 2026 : « je veux que chaque event, comme pour les backroom, soit mieux travaillé ».
Comme Les Backrooms (voir BACKROOMS.md), chaque événement quitte le livre : l'écran entier devient le lieu de l'événement,
avec des pièces qui bougent, des bruits, et (quand le vote a des réponses) des réponses qui sont des choses à cliquer dans le lieu.

Maquettes : `/mnt/project-files/evenements/les-19-lieux.png` (planche), `maquettes/<id>.png`, film sonore `les-19-lieux-film.mp4`.

## Les 19 lieux

| Mise en page | Événements |
| --- | --- |
| **objets** : le texte sur l'enseigne du haut, les réponses en grandes cartes au centre (depuis le 22 décembre, voir plus bas) | balance (deux plateaux), arc (un morceau / le pied de l'arc), champ (le manteau, le nid, le chapeau = bulletin en plus du possédé), offrande (le tronc / le manteau à l'enveloppe), pari (le ticket / la porte du combat), archives (le tiroir aux dossiers / les tiroirs du bas), casiers (le casier à enveloppe / le casier à malle), gamelle (le distributeur « Prenez un numéro » / la gamelle), onction (la fiole de gauche / la fiole de droite) |
| **heros** : vote où l'on désigne un joueur ; titre sur l'enseigne du haut (x 500 à 1420, y 72 à 336), les cartes des joueurs entrent dans le lieu, la chose de l'événement est dessinée à gauche (x 40 à 470) | marteau, guichet, trou, garde, reliquaire, couronnement, serrure, enlevement, fez, fouille |

## Les choix à côté du décor (23 décembre)

Demandes de Loïc : le 22 décembre, « mettre les choix des events au milieu de l'écran pas en bas en petit » ; devant de grandes cartes au centre
faites de morceaux de décor, « c vraiment pas beau » ; puis le 23, « c dommage on ne voit plus les décors depuis que tu a mis les choix en gros,
je n'aime pas ça ». Cette partie l'emporte sur ce qui est écrit plus bas.

- **La règle** : le décor est la vedette. Il est en pleine lumière et rien ne couvre ses choses. Les choix sont lisibles, à mi-hauteur, jamais en
  bas ni en grand au milieu. Une chose ne se montre qu'une fois : dans le lieu.
- **Le lieu** : tout ce qui compte se dessine à gauche de x 940. Les choses à choisir y sont, sans étiquette ; pour un joueur (Sacre, Bras
  droit), le signe de son héros est posé dessus. Plus de feuille sous les PV des autres : le voile du jeu (`OthersVeil`) suffit.
- **La colonne** (milieu x 1250, 580 de large, centrée en hauteur entre y 74 et 1010) : ruban du titre, récit, une plaque par réponse (140 de
  haut), la règle avec les bulletins, le ruban du vocal, le bouton du possédé. `S.colonne(x)` la déplace si elle couvre quelque chose (l'Arc : 1340).
- **Plaque** : un numéro sur un soleil (bleu, rouge, vert, ocre dans l'ordre ; « nuit » et « +1 » pour le bulletin du possédé), le nom, une phrase.
- **Avec des héros** : une plaque commune porte leurs cartes animées (`PlaceGroup` : titre et phrase) ; les autres réponses ont des plaques de 104.
- **Survol** : la plaque et sa chose se soulèvent et la chose s'éclaire ; les deux se cliquent. **Après mon vote** : liseré d'or, « TON CHOIX ».
- **La règle affichée** perd la phrase qui dit comment on vote et celles déjà écrites mot pour mot sur une plaque (`ShortRule`).
- **Outil** (`scenekit.js`) : mesures dans `COL`, les mêmes que `PlanColumn` (CombatScreen.Scenes.cs) : changer les deux ensemble. Papiers partagés :
  `Ui/scene_plaque_*`, `scene_billet_recit_1` et `_2`, `scene_billet_regle_0` à `_4` (nombre de lignes). `VOTE=1` devant la commande : après le vote.
- **Comptes rendus** : le Christ et les lieux de la carte gardent leur feuille à droite, sur un second décor (`decorInfo`, `scene_<id>_info.jpg`).
- **Les Backrooms** : la feuille en haut, les trois portes au centre (x 620, 960, 1300), les consignes de micro à droite.
- **Vérifier sans le PC** : `bash Docs/outils/verif-unity/verif.sh` relit tous les scripts Unity avec un vrai compilateur et de faux TextMeshPro.
- Test au clic (lots L, R et Y) : les réponses sont l'une sous l'autre, à mi-hauteur, et leurs choses hors de la colonne.

## Les règles nouvelles des événements plats (10 déc. au soir)

Demande relayée : « donne aussi des règles nouvelles et originales aux événements les plus plats, comme tu l'as fait pour les Backrooms ».
Chiffres dans `Balance` (ArcanaDefs.cs), résolutions dans `ArcanaEvents.cs` (`ResolveScales`, `ResolveChicken`, `ResolveOrdeal`, `ResolveVials`), tests `EvenementsPlatsTests`.

- **La Balance juste** (secret) : chacun pose un caillou. Balance droite (autant de chaque côté, à un près si vous êtes trois) : 10 PV et une carte
  améliorée pour tous. Penchée : seul le côté lourd paie, moins (8 PV à gauche, une carte à droite). On lit le compte de l'urne, jamais qui.
- **La Gamelle** (secret, la poule mouillée) : attendre son tour ou se servir. Personne ne se sert : 8 PV chacun. Un seul : 30 PV pour lui, et tout le
  monde sait qui. Deux ou plus : ça se renverse, 5 PV de moins pour chacun d'eux.
- **Le Trou** (on désigne, l'ordalie) : le Trou mord le désigné (10 PV) sauf une fois sur trois ; il ne mord jamais le possédé, sauf si celui-ci a coché
  « Se laisser mordre quand même » (gratuit). Les autres améliorent deux cartes.
- **L'Onction** (à patte levée, le possédé sait) : deux fioles, une seule bonne (`ArcanaRun.VialGood`). Le possédé lit « Tu le sais, toi : c'est la bonne »
  sur la sienne. Bonne : 1 énergie de plus au premier tour des 3 prochains combats pour tous (`HeroLoadout.AnointFights`). Mauvaise : 6 PV de moins
  pour tous, et la table apprend laquelle était la bonne.

## Retouches après le PC (lot L du 10 déc.)

- `scenekit.js` : une **fiche claire** scotchée sous la colonne des PV (x 12 à 494, y 58 à 280) dans tous les lieux (`S.sansFiche()` pour s'en passer) ;
  rouleau du haut du support parchemin au-dessus du titre ; rouleau du bas de l'enseigne parchemin sous les bulletins ; joints des bandes entre les noms.
- Arc : étiquettes plus larges ; Fez : les mots sont griffés dans le pied ; Guichet : le chemin file vers le guichet, l'enseigne sous la fiche.
- `SceneTag` : le nom d'une réponse tient sur une ligne (il rétrécit), le tampon « TON CHOIX » monte au-dessus du coin droit, les signes des votants
  partent du coin gauche.

Pas encore de lieu : les zones secrètes, la Carte au trésor (elles gardent le livre). Les étapes après le vote (coffre, marteau, résultats) gardent leur écran.

## Le code

- `Unity/.../Scripts/UI/CombatScreen.Scenes.cs` : `SceneOf(id)` lit `Resources/Scenes/scene_<id>.json` (JsonUtility) ;
  `DrawScene` (objets), `DesignateScene` (heros), `SceneLayers` (les calques animés et leurs bruits), `ChoiceCard` (la carte d'une réponse).
- Branchements : `DrawEventV2` (Screens.cs) essaie `DrawScene` juste après les Backrooms ; `DrawDesignateCards` (VoteCards.cs) remplace la page du vote
  par le lieu ; dans un lieu, la phrase de l'enseigne a 128 px de haut au lieu de 86 (`ClueTitle(..., bodyH)`) et le compte des bulletins descend à y 308.
  `Ambience.cs` : pas de bougie ni de poussière du livre sur un lieu.
- Sans le fichier du lieu, l'écran d'avant reste : rien ne casse si un lieu manque.
- Pour les tests : `DebugSceneOn`, `DebugSceneId`, `DebugSceneObjets`, et `DebugTarget("event:<index>")` / `"event:extra"` sur chaque réponse.

## Le fichier d'un lieu (`Resources/Scenes/scene_<id>.json`)

- `layout` : `objets` ou `heros` ; `decor` : l'image de fond (`Resources/Decors/scene_<id>.png`).
- `objets[]` : une réponse = `option` (index ; -9 = bulletin en plus du possédé), `sprite` (Resources/Ui), centre et taille `x y w h`,
  l'image de sa carte `vue`, `cache` si les cartes la couvrent, un balancement `bob bobT phase`, un bruit au survol `son`.
- `calques[]` : une pièce qui bouge = `frames[]` (une image par étape, "" = rien), `durees[]` (secondes, en boucle), `sons[]` (le bruit au début de
  l'étape), `volume`, cadre `x y w h`, point fixe `px py`, rotation `rot rotT` (degrés), balancement `bob bobT bx`, respiration `alphaMin alphaT`,
  `phase`, `devant` (par-dessus les réponses). Un calque sans image et avec un bruit = un bruit qui revient de temps en temps.
- Toutes les horloges partent de `Now` : la première image ne fait pas de bruit, ensuite un bruit part à chaque changement d'étape.

## L'outil

```
cd Docs/maquette-vfx
node scenes.js ../../Unity/Assets/_Project/Resources /tmp/scenes [ids]        # images, JSON, .meta des fichiers neufs, maquettes
FILM=5 node scenes.js ../../Unity/Assets/_Project/Resources /tmp/scenes       # + 5 s d'images par lieu
python3 film_scenes.py ../../Unity/Assets/_Project/Resources /tmp/scenes /tmp/scenes/lieux.mp4 [ids]   # le film, avec les bruits
```

Un lieu = un fichier `Docs/maquette-vfx/scenes/<id>.js` (voir `scenekit.js` : `S.decor`, `S.piece`, `S.objet`, `S.calque`, `S.bruit`,
`S.support`, `S.enseigne`, `S.bande`). Les textes des maquettes sont lus dans `ArcanaContent.cs`.

Bruits neufs (chaine, vent, ronflement, goutte, feu, grillons, ovni, bip) : `python3 Audio/outils/bruitages_scenes.py Unity/Assets/_Project/Resources/Audio/Sons`
(à part de `bruitages.py`, pour ne pas changer le tirage des autres bruits). Les bruits ajoutés après coup (`singes`) sont dans `S2`,
calculés après les autres : les fichiers d'avant ne bougent pas.

## La peinture des lieux (11 décembre, au soir)

Loïc, 11 décembre à 18 h 19 : « je ne les trouve pas beaux, il faut vraiment que ce soit beaucoup plus immersif, et surtout plus joli ».
Tous les lieux ont été repeints (les 19 événements, le Christ, les 15 lieux de la carte, les 18 complots, le Jugement, les Backrooms).
Le 12 décembre, les choses des 15 lieux de la carte (autel, coffre, porte, cloche, sacs, tabourets, longue-vue, manches…) ont été peintes à leur tour : elles étaient
restées en aplats sur leur ciel peint. Pour le métal, le bois rond, le velours : `G.reflet(S, x, r, pts, couleurs, [x0, y0, x1, y1], trait)` (scenes/_carte.js),
avec les teintes `G.BOIS`, `G.OR`, `G.METAL`. Les flammes de l'autel sont les flammes partagées (`S.flamme`).
Rien n'a bougé pour le jeu : même mise en page, mêmes réponses aux mêmes places, même fichier `scene_<id>.json` ; aucun code Unity touché.

- `Docs/maquette-vfx/peinture.js` (`S.P` dans un lieu) : la vraie lumière (`lumiere` : une nuit colorée posée en « multiply », trouée par
  les sources ; `rayon`, `lueur`, `halo`), la profondeur (`brume`, `ombre`, `portee`, `vignette`), les aplats à dégradé qui gardent le
  trait (`forme`), les ciels et les matières (`ciel`, `etoiles`, `lune`, `cumulus`, `collines`, `mur`, `dallage`, `plancher`, `colonne`,
  `rideau`…), et le grain du papier de l'intro sur chaque décor et chaque pièce (`matiere`, `outils/papier.png`).
- Dans un lieu : `S.sansFiche()` avant le décor, puis dans le décor, dans cet ordre : le monde, `P.lumiere(...)`, `S.fiche(x)` (la fiche
  des PV, posée après la lumière pour rester claire), `S.support` ou `S.enseigne`, `S.cartel(x, r)` sur un sol sombre (lieux « heros »),
  `P.vignette`.
- La vie : `S.flamme`, `S.halo` (couleurs feu, froid, vert, rouge, or, blanc, rose), `S.partage('scene_rais' | 'scene_poudre' |
  'scene_nuage', x0, y0, w, h, options)` : des pièces partagées par tous les lieux. Une pièce de lumière ou de poussière se crée avec
  `{ brut: 1 }` (pas de grain), et sa boîte dépasse de l'écran quand la forme est floue, sinon on voit son bord.
- Le Paradis des lieux de la carte : `scenes/_carte.js`, `G.ciel(S, x, { ground, heure, sx, sy })` (heures : matin, soir, or, gris, azur,
  nuit, braise ; le soleil se place derrière le sujet), `G.lumiere(S, x, { cx, cy })`, `G.vie(S, { sx, sy, ground })`.
- Les décors partent en JPEG (`Resources/Decors/scene_<id>.jpg`, `backrooms_piece.jpg`) : avec le grain, un PNG pesait 3 Mo, le JPEG
  300 Ko, sans différence à l'œil. Unity les charge par leur nom ; le `.meta` de l'ancien PNG a suivi (même guid).
- Essai hors du dépôt : `node scenes.js /tmp/res /tmp/maquettes <ids>` avec, dans `/tmp/res`, `Ui.meta`, `Ui/porte_neon.png.meta`,
  `Decors/backrooms_piece.png.meta` et `Audio/voix_off.json.meta` copiés du dépôt.
- Planches : `evenements/refonte/` dans les fichiers du projet.

## Le Christ cosmique (case 13 de la grande carte)

Demande de Loïc du 10 décembre au soir (« et l'event du christ cosmique ? »), traité comme les Backrooms. Ce n'est pas un événement voté
mais un lieu de la carte : `scenes/christ.js` appelle `S.textes({...})` pour donner ses textes à la maquette. Lui debout sur son lit, la
flûte de Pan, l'auréole au bout de son fil (le dessin de `etats.js`, christCard, en grand ×2,6), cinq singes en ronde (8 images × 2 calques,
ceux du fond derrière lui), la lucarne et sa longue-vue, la lampe à lave, l'encens ; bruits `flute` et `singes`.
Règle (`ArcanaGame.ResolveChrist`) : chacun en secret, ses mains (+`ChristHeal` PV) ou la lucarne (la vraie distance jusqu'à la Porte, pour
soi seul : annonce `By = -3`, `PrivateTo`, ligne `GridV.privateLine`) ; s'il y a au moins un croyant, il jure une distance (juste une fois sur
deux). La table lit combien ont cru, jamais qui. Écran : `CombatScreen.Christ.cs` (le vote passe par `DrawScene` avec un `EventV` fabriqué,
le clic envoie `PlaceVote` ; le compte rendu reste dans la chambre, l'encadré « TOI SEUL, PAR LA LUCARNE », CONTINUER). Sans les images, l'écran
de la carte reprend. Test au clic : lot X. Caricature dessinée : jamais de nom ni de photo.

## Les lieux de la grande carte (votes de lieu, comptes rendus, avis)

Demande de Loïc du 10 décembre au soir (captures du Péage, de l'Autel du Prêtre, du Pain rompu : « j'aime pas c'est pas beau », « change
toutes ces interfaces »). Comme le Christ cosmique : chaque écran de lieu de la carte est un lieu plein écran. Sur la carte il n'y a pas de
colonne des PV : ces lieux appellent `S.sansFiche()` et le coin en haut à gauche reste au décor. Ce qui leur est commun (ciel, nuage du sol,
anges couverts d'yeux, écriteau) est dans `scenes/_carte.js` (`window.CARTE`), chargé avant les autres.

- Votes de lieu (phase `Place`, `GridV.placeId`) : `lieu_peage` (l'épée = Se battre, la main pleine de pièces = Payer, les deux cartes au boulet = Porter le fardeau),
  `lieu_sacre` (un tabouret par joueur, la couronne passe de l'un à l'autre), `lieu_longue_vue` (la longue-vue = Regarder, la malle = Fouiller),
  `lieu_bras` (une manche par joueur sur la tringle, le linge = Refuser : la case 9, rangée par le jeu sur la réponse qui commence par « Refuser »).
  Le vote passe par `DrawScene` avec un `EventV` fabriqué (`CombatScreen.MapScenes.cs`, `MapPlaceScene`) ; le clic envoie `PlaceVote` avec
  l'index de la vraie réponse (`_sceneSend`) ; à patte levée, on peut changer d'avis tant que tous n'ont pas voté (`_sceneRevote`).
  Les textes des étiquettes : `PlaceRule` et `PlaceOption`.
- Comptes rendus (phase `MapInfo`, par leur titre, table `CombatScreen.MapScenes`) : `lieu_autel` (L'Autel du Prêtre : pain tiède, mâchoire
  sous la nappe), `lieu_pain` (Le Pain rompu : table mise, chaise reculée), `lieu_gardien` (Le Gardien parle : vaincu, assis, un œil s'ouvre),
  `lieu_porte` (La Porte et La Porte de l'étage : lumière dessous), `lieu_cloche` (La Cloche : elle balance et sonne), `lieu_repousse` (source
  tiède), `lieu_carte_tresor` (parchemin cloué) ; La Longue-Vue et Le Bras droit gardent leur lieu, pièces immobiles. La feuille de
  droite porte le titre, les lignes du jeu et CONTINUER (`grid:ack`). La Nuit a été retirée du jeu : pas de lieu.
- Avis (`Notice`, par leur titre) : `lieu_ange` (Un ange majeur, immense, ses yeux clignent), `lieu_tresor` (Le Trésor, le coffre ouvert),
  `lieu_faussee` (Case faussée, le sol fendu, la Porte qui a sauté), `lieu_nuee` (La nuée, des cartes qui flottent), Le Sacre, La Longue-Vue,
  Le Bras droit. Le lieu immobile sous la feuille, la languette « suite » (`DrawNoticeScene`).
- **Le Péage, refait le 24 décembre** (Loïc : « vraiment moche », « vraiment trop long ») : un ange douanier dans sa guérite, son bras rayé fait la
  barrière. Trois réponses au lieu de six ; le premier qui porte le fardeau règle l'affaire sans attendre les autres ; qui a moins de 25 pièces
  donne tout ce qu'il a ; après, un avis (`Notice`) au lieu d'un compte rendu à refermer à quatre. Sur le décor de l'avis, le bras est levé :
  `S.vue()` dit ce qu'on peint (`jeu`, `nu`, `info`).
- Tous les comptes rendus sont dans `scenes/lieu_rapports.js` (fonction `rapport`, mode `Info` : la maquette dessine CONTINUER).
- La prison de Guantanamen (24 décembre, `Docs/PRISON.md`) : `lieu_prison` (vote et refus : un boulet par joueur, la clé au clou = Refuser, la
  case 9) et `lieu_cle` (compte rendu de la clé : la nuit, le geôlier endormi). L'entrée en prison est un avis en vignettes : un avis qui a des
  vignettes ne passe pas par `DrawNoticeScene`, même si son titre a un lieu.
- La Boîte de Schrödinger (26 décembre, `Docs/CHATS.md`) : `lieu_boite` (vote : la boîte = Ouvrir, le rouleau de ruban = Refermer) et `lieu_chats`
  (compte rendu « Des chats partout »). Les deux partagent leur décor, `scenes/_labo.js`.
- Test au clic : lot Y (`-deck-click-lots Y`) ; le Péage est aussi vérifié au lot M. Sans les images d'un lieu, l'écran d'avant reprend.

## Le compte rendu d'un vote en images (12 décembre, au soir)

Retour de Loïc sur le résultat du Jugement (« ce genre d'écran avec que du texte est illisible », « moins de mots », « agréable à voir »).
Les résultats de vote qui n'ont pas de lieu de la carte ne passent plus par la grande feuille couverte de lignes : `DrawNoticeV2` appelle
`DrawReportCard` (`CombatScreen.Report.cs`) dès que l'avis porte une fiche (`NoticeV.HasCard`) : ruban du titre, les quatre cartes de héros
avec les signes de ceux qui ont voté pour chacun au-dessus (ou une pastille du nombre de voix pour un vote secret), le désigné grandi avec
un tampon (DÉLIVRÉ en vert, INNOCENT en rouge), une phrase courte sur une bande de papier, ce que chacun reçoit en petites cartes (dessin,
nom, une ligne, signe du joueur), et au plus trois lignes courtes. Les votes à options montrent les options en tickets, la gagnante en avant.
La fiche est remplie par les règles : `ArcanaGame.EventCard` (événements votés), `ArcanaGame.TribunalCard` (tribunal), champs `Stamp`,
`Verdict`, `Short` de `EventOutcome` (Jugement : `ArcanaComplots.ResolveJudgement`). Les lignes longues de l'ancien avis restent dans
`NoticeV.lines` (journal, robots, tests). Maquette sans Unity : `python3 outils/compterendu.py <sortie.png> jugement|innocent`.
La salle du Jugement (`scenes/jugement.js`) a été repeinte en tribunal intérieur : marbre rose, vitraux du soir, colonnes à œil, rosace à
œil, bancs vides, robe du juge sans personne, bouc d'or sur le pupitre.

## Le test au clic

`-deck-click-lots L` : chaque lieu se charge (décor, pièces, bruits), chaque calque passe par toutes ses images, les 19 événements s'ouvrent l'un après
l'autre dans leur lieu (captures `ArtDirection/scenes/unity_<id>.png`), puis un vrai clic sur le plateau de gauche de la Balance vote pour lui.

## Le Jugement et les complots (11 décembre)

Demande de Loïc du 11 décembre : « des références à la terre creuse, Agartha, au mur de l'Antarctique, à l'île de Jeffrey Epstein, etc. Mets plein
d'events liés à des théories du complot pour s'en moquer » (et, du 10 au soir, le Jugement une fois par étage). Ton : on se moque des complotistes et
des puissants, jamais de victimes ; rien de sexuel. Règles : `ArcanaComplots.cs`, textes : `ArcanaContent.cs`, tests : `ComplotsTests`.
Planche : `/mnt/project-files/evenements/complots/les-complots.png`, film sonore `les-complots-film.mp4`. Test au clic : lot R (`-deck-click-lots R`).

| Lieu | Règle |
| --- | --- |
| jugement (heros) | Une fois par étage (sauf celui du tribunal) : après la case du 2e pas, quelle qu'elle soit (au 1er mystère jusqu'au 11 décembre : il en prenait la plupart), sinon juste après la Porte. Possédé jugé : jeu du premier jour, une relique pour chacun des autres, nouveau possédé tiré en secret parmi les quatre. Innocent : Opprobre, Dîme +1. |
| mur_glace | Unanimité : tous « Escalader » = coffre de reliques ; sinon 6 PV chacun. |
| agartha | Le possédé sait (comme l'Onction, `Success`/`Failure`) : souvenir d'élite + 8 PV, ou parking (-6 PV). |
| pole (heros) | Confiance : qui tient la corde ; coffre, ou il lâche (1 Dîme ; 15 % par accident) : -10 PV aux autres. |
| ile | Comme l'Offrande : publier le carnet (piste + carte) ; une enveloppe (30 pièces) = « reportée » ; deux = broyeuse, Dîme +1. |
| reptiliens (heros) | Thermomètre (`ColdBlood`) : possédé = sang froid sauf s'il paie 1 Dîme ; honnête 1 fois sur 4. Les autres : carte + 15 pièces. |
| terre_plate | `Majority` : unanimité = tous payés ; sinon la majorité payée, la minorité -6 PV ; 2 contre 2 = rien. |
| illuminati | Personnel : signer = 40 pièces et Dîme +1 ; refuser = une carte. |
| trainees | Secret + bulletin du possédé « PRODUIT B » (-6 PV à tous). |
| lune (heros) | Confiance : l'astronaute prend un souvenir de boss, les autres 25 pièces ; raté = rien. |
| pigeons, agents, chapeau_alu | Personnels : piste ou 2 cartes ; retirer 2 cartes de base ou 30 pièces ; +1 énergie 2 combats ou 25 pièces. |
| pyramides | `Threshold` : 3 porteurs (5 PV chacun) = souvenir de boss pour tous. |
| nibiru, dome | À patte levée, le possédé tranche les égalités. |
| triangle | Le possédé sait, à trois bouées. |
| templiers (heros) | Confiance : souvenir de boss pour tous, ou une boîte de pâté. |
