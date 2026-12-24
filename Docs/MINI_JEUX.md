# Les événements en mini-jeux

Demande de Loïc, 24 décembre 2026 : « j'aime pas trop les événements où les joueurs doivent juste faire un choix […] j'aime bien où c'est comme une
sorte de mini-jeu, par exemple les backrooms », en rapport avec la pop culture un peu horrifique et les complots. Puis : « Vas-y, on peut essayer tout ça. »

Toute la table joue **en même temps, dans la même scène, moins d'une minute**. Personne n'a toutes les informations : il faut se parler.
Le possédé peut mentir ou tirer dans l'autre sens, et rien ne le montre du doigt.

## Quand

Une case mystère sur deux en devient un, une fois par étage au plus, jamais avant le deuxième pas, jamais deux fois le même dans une partie, à trois
joueurs au moins (`LiveRules`, `Rules/Flow/ArcanaGame.Live.cs`). Le tirage est à part : il ne change pas le reste de la partie.
`FlowOptions.Live` les allume (vrai sur la grande carte).

## Les jeux

| id | Ce qu'on fait | Réussi | À moitié | Raté |
|---|---|---|---|---|
| `ouija` La Planche Ouija | un mot de six lettres ; chacun en connaît une partie ; la goutte suit la moyenne des souris ; clic = souffler une lettre | les 6 lettres : une carte rare chacun | 4 ou 5 lettres : 25 pièces | -6 PV |
| `statue` La Statue | deux anges avancent quand personne ne les regarde ; clic tenu = yeux ouverts, la souris choisit le couloir, clic droit = prévenir | elles sont restées loin : un coffre de reliques | elles étaient près : 30 pièces | touchés : -8 PV |
| `garde` La Garde de Nuit | une caméra chacun, deux portes pour tous, trois mascottes ; clic = porte ou flash, clic droit = crier | aucune intrusion : 50 pièces et une fiole | une : 25 pièces, -4 PV | -4 PV par intrusion |
| `cassette` La Cassette Maudite | une bande de cinq images, puis cinq questions au téléphone ; à chaque image, l'un n'a que de la neige et un autre voit un détail faux ; clic = la réponse que je montre, la plus montrée compte | 4 bonnes réponses : 2 cartes améliorées chacun | 3 : 25 pièces | -7 PV |
| `mandela` L'Effet Mandela | un salon à retenir, le noir, un seul objet a changé, trois fois de suite ; dès le deuxième salon, un joueur reçoit un faux souvenir sans le savoir ; clic = l'objet que je montre | 3 sur 3 : 50 pièces et une fiole | 2 : 25 pièces | -6 PV |
| `zone51` Zone 51 | courir jusqu'au hangar ; clic tenu = courir, lâché = se cacher derrière un cactus en carton ; la lumière fait reculer qui court ; un seul a les jumelles et voit le garde bouger, elles tournent ; clic droit = crier | tous sauf un au hangar : 10 pièces par joueur arrivé et un coffre | la moitié : les pièces | -5 PV |
| `radio` La Radio des Nombres | une voix d'enfant récite le code d'une porte ; chacun n'en capte que deux chiffres, en gardant le clic sur le cadran pour suivre sa station ; une touche ne s'enfonce que si deux joueurs y mettent un doigt ; clic droit sur une touche = crier ce chiffre | la porte s'ouvre : 2 cartes de départ oubliées chacun | trois cinquièmes du code : 25 pièces | -6 PV (trois alarmes, ou trop peu de chiffres) |
| `pape` Le Direct du Pape Reptilien | une caméra chacun sur un morceau du Pape ; quand sa peau glisse, un seul le voit ; clic droit = crier « Maintenant ! », clic = passer à l'antenne ; toute la table sauf un doit cliquer avant que l'écaille disparaisse ; deux clics pour rien = un scandale | 4 preuves sur 6 : 60 pièces, et 25 de plus au plus rapide | 2 ou 3 : 30 pièces, et le scoop | -6 PV (moins de 2 preuves, ou trois scandales et trop peu de preuves) |
| `chambre` La Chambre Rouge | un mot à l'envers s'écrit chez toi (et une voix le dit à l'envers, dans ta langue), il est pour un autre ; clic droit sur la chose = lui dire le mot, clic = toucher la chose qu'on t'a dite ; une chose fausse ou trop de silence, et ton double s'assoit ; la pièce dit alors le mot, qui l'entendait et à qui il était ; toutes les 12 s la lumière vacille et les choses changent de place | 12 mots justes (9 à trois) : le double de sa meilleure carte, chacun | un peu plus de la moitié : 25 pièces | -6 PV (quatre doubles, ou trop peu de mots) |
| `champ` Aux Frontières du Champ | un champ la nuit, dix cachettes ; à chaque fois trois formes dépassent, et une seule n'a ni cornes ni oreilles ; la moitié de la table les voit et crie la cachette (clic), l'autre tient l'appareil photo (clic) et ne voit rien ; une fois sur trois, un témoin de bonne foi la voit ailleurs ; ses traces disent ensuite à tous où elle était ; 14 photos en tout ; à mi-temps, on échange (à trois, chacun a l'appareil à son tour) | 7 bonnes photos (5 à trois) : une piste pour toute la table et 40 pièces chacun | la moitié : 25 pièces | -6 PV |
| `etables` La Porte des Étables | un anneau de pierre et ses douze signes bizarres, trois par famille, qui se ressemblent ; chacun son tour, un joueur a la tablette et voit seul le signe à trouver : il le décrit, ou le dessine dans l'eau (clic tenu), et dit « Non ! » (clic droit sur un signe) ; les autres poussent l'anneau, clic tenu sur le signe qu'ils reconnaissent, jusqu'à ce qu'il arrive en haut et s'engage ; clic droit = « Répète ! » ; le possédé voit toujours la tablette ; après une erreur, tout le monde voit le vrai signe | 6 signes (4 à trois) : une carte OVNI chacun, toutes différentes | 4 signes (3 à trois) : 25 pièces | -6 PV |
| `machin` Le Machin | un objet pris dans un bloc de glace ; tout le monde voit le même, sauf un joueur, la copie, qui en voit un autre qui lui ressemble et ne le sait pas ; clic sur une ligne de la fiche = la dire à tous (deux par bloc), clic sur une coupelle de sang = l'accuser, même la sienne ; dès que tous accusent, l'aiguille pique le sang le plus montré : celui de la copie bondit, et tout le monde voit les deux objets (un mensonge se lit alors) ; sinon on ne sait rien ; trois blocs (quatre à trois joueurs) ; le possédé sait qui est la copie | 2 copies trouvées : une carte de départ de chacun devient une carte rare | 1 copie : 25 pièces | -6 PV |
| `seau` Seau | une marionnette a enchaîné tout le monde dans une salle de bains, un seau de colle et de plumes au-dessus de chaque tête ; trois cadenas chacun, l'un après l'autre ; on ne voit que la forme de sa serrure, et sa clé est au fond de deux autres baignoires, sous les canards et les saucisses ; clic tenu = prendre un objet, le lâcher dehors = le jeter, lâcher une clé sur un joueur = la lui lancer ; clic droit = crier sa forme, ou « J'ai … ! » sur une clé ; les formes vont par deux qui se ressemblent ; une mauvaise clé : trois secondes de moins, la patte qui l'a lancée colle, et tout le monde voit la vraie forme (un mensonge se lit alors) ; chaque cadenas ouvert fait pleuvoir deux objets de plus dans toutes les baignoires ; quand il n'en reste qu'un, huit secondes pour lui ; le possédé voit toutes les serrures | tous libres sauf un : la meilleure carte de chacun devient « Marquée » (en main au début de chaque combat) | la moitié des cadenas : 25 pièces | -6 PV |
| `passager` Le Passager en Trop | au petit déjeuner, à bord d'un vaisseau en forme d'œil, l'œuf s'est ouvert tout seul ; ce qui en est sorti rampe dans les conduits, invisible, et serre les visages ; clic, ou clic tenu, sur un couloir = y aller ; clic droit = montrer un endroit à toute la table ; seul celui qui reste devant l'écran de la salle verte voit où elle est (tout le monde entend le bip) ; serré, on ne bouge plus pendant sept secondes, sauf si un ami vient toucher ; Salem file dès qu'on approche, il se prend en bouchant toutes ses issues, et il saute des bras au bout de neuf secondes ; quand il est dans la navette, dix secondes pour rentrer ; elle ne serre jamais le possédé, et elle va où il crie | Salem à bord et tous rentrés, sauf un au plus : la meilleure carte de chacun devient « Veilleuse » (elle reste en main d'un tour à l'autre) | Salem, ou l'équipage : 25 pièces | -6 PV |

Avec un possédé, des robots réussissent entre un quart et trois quarts du temps à quatre ; sans possédé, 87 à 100 % (`Sim minijeux 500`).
Ils ne rendent la partie ni plus facile ni plus dure : sur 600 parties de robots avec et sans eux, même étage atteint (1,75), même pas où la table meurt
(25 et 26), autant de combats (8,6 et 8,7), dix pièces de plus en arrivant à l'hôtel (`Sim cartejeu 300`, et `MINIJEUX=0` pour les retirer).

## Comment ça marche

- `Rules/Flow/LiveGame.cs` : les jeux, sans rien d'Unity. L'hôte appelle `Step`, reçoit les mains (`Input`), rend à chacun **sa** vue (`ViewFor`) : ce qu'un
  joueur n'a pas le droit de savoir ne part jamais vers son écran.
- `ArcanaGame.Live.cs` : la consigne (tout le monde dit PRÊT), le tirage, les récompenses. Seul le résultat (« niveau,n,m ») entre dans la partie et la sauvegarde.
- `Authority/ArcanaAuthority.cs` (`LiveTick`), `UI/LocalGameController.cs` (partie seule), `Net/NetTable.cs` (en ligne : 15 images par seconde, 20 mains par seconde).
- Règles : `Rules/Flow/LiveGame.cs` (moteur, lot 1), `Rules/Flow/LiveGame2.cs` (lot 2), `Rules/Flow/LiveGame3.cs` (lot 3), `Rules/Flow/LiveGame4.cs` (lot 4), `Rules/Flow/LiveGame5.cs` (lot 5), `Rules/Flow/LiveGame6.cs` (lot 6 ; ses signes, `LiveSigns.cs`, sont écrits par `node signes.js` : ne pas les changer à la main), `Rules/Flow/LiveGame7.cs` (lot 7), `Rules/Flow/LiveGame8.cs` (lot 8), `Rules/Flow/LiveGame9.cs` (lot 9 ; le plan du vaisseau, `Vaisseau`, a les mêmes nombres que `minijeux9.js`).
- Écrans : `UI/CombatScreen.Live.cs` (commun), `UI/CombatScreen.LiveGames.cs`, `.LiveGames2.cs`, `.LiveGames3.cs`, `.LiveGames4.cs`, `.LiveGames5.cs`, `.LiveGames6.cs`, `.LiveGames7.cs`, `.LiveGames8.cs` et `.LiveGames9.cs` (un `…Build` par jeu) ; `UI/LiveStroke.cs`, un trait à main levée. Le fil entre les deux : `UI/LiveLink.cs`.
- Pendant un mini-jeu, le Lecteur se tait (`Narrator.Quiet`) : sa bande couvrirait celle de la table. Les textes passent par `LiveFit` : ils se resserrent au lieu de déborder.
- Dessins : `Docs/maquette-vfx/minijeux.js`, `minijeux2.js`, `minijeux3.js`, `minijeux4.js`, `minijeux5.js`, `minijeux6.js`, `minijeux7.js`, `minijeux8.js`, `minijeux9.js` et `signes.js`, export `node minijeuxkit.js <Resources/Decors> <Resources/Ui>` (`ONLY=zone51` : les images dont le nom contient ce mot). Bruits : `Audio/outils/bruitages_minijeux.py`
  (les chiffres de la radio et les mots à l'envers de la Chambre Rouge, dans les sept langues, demandent `espeak-ng` ; un mot en plus, `chambre_` : seulement les bruits dont le nom le contient).
- Musique : `zone_secrete` pour tous, sauf la Chambre Rouge, Aux Frontières du Champ, la Porte des Étables, le Machin, Seau et le Passager en Trop, qui ont la leur (`ArcanaGame.Music`, `Audio/outils/musique_minijeux.py`).
- Aperçu en film sans Unity : `Sim minijeux trace ouija 3 2 > t.json` puis `node minijeuxfilm.js t.json 0 film.mp4`. La consigne du film lit les textes dans `ArcanaGame.Live.cs` et `CombatScreen.LiveBrief.cs`.

## Essayer

- `Melchisedec.exe -minijeu ouija` (ou `statue`, `garde`, `cassette`, `mandela`, `zone51`, `radio`, `pape`, `chambre`, `champ`, `etables`, `machin`, `seau`, `passager`) ouvre le mini-jeu tout de suite.
- Lot `MJ` de l'essai au clic (`-deck-click-lots MJ`, environ une minute par jeu) ; captures dans `ArtDirection/mini-jeux/`.

## Ajouter un jeu

Une classe `LiveGame` (règles, vue, robot), son bloc dans `LiveV`, son id dans `LiveGame.Ids` et `Make`, ses textes et sa récompense dans `ArcanaGame.Live.cs`,
sa souris et sa couleur dans `LbGames` (`CombatScreen.LiveBrief.cs` ; la règle fait trois phrases, le mode d'emploi une phrase par geste), son `…Build`,
ses mots de fin dans `LiveEndWords`, et ses essais dans `MiniJeuxTests`. Tant que son écran n'existe pas, son id reste aussi dans `LiveGame.Drafts` : il n'est jamais tiré au sort.
