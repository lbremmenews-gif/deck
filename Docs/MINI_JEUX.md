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

Avec un possédé, des robots réussissent entre 32 et 57 % du temps à quatre ; sans possédé, 88 à 100 % (`Sim minijeux 500`).

## Comment ça marche

- `Rules/Flow/LiveGame.cs` : les jeux, sans rien d'Unity. L'hôte appelle `Step`, reçoit les mains (`Input`), rend à chacun **sa** vue (`ViewFor`) : ce qu'un
  joueur n'a pas le droit de savoir ne part jamais vers son écran.
- `ArcanaGame.Live.cs` : la consigne (tout le monde dit PRÊT), le tirage, les récompenses. Seul le résultat (« niveau,n,m ») entre dans la partie et la sauvegarde.
- `Authority/ArcanaAuthority.cs` (`LiveTick`), `UI/LocalGameController.cs` (partie seule), `Net/NetTable.cs` (en ligne : 15 images par seconde, 20 mains par seconde).
- Écrans : `UI/CombatScreen.Live.cs` (commun), `UI/CombatScreen.LiveGames.cs` (un `…Build` par jeu). Le fil entre les deux : `UI/LiveLink.cs`.
- Dessins : `Docs/maquette-vfx/minijeux.js`, export `node minijeuxkit.js <Resources/Decors> <Resources/Ui>`. Bruits : `Audio/outils/bruitages_minijeux.py`.
- Aperçu en film sans Unity : `Sim minijeux trace ouija 3 2 > t.json` puis `node minijeuxfilm.js t.json 0 film.mp4`.

## Essayer

- `Melchisedec.exe -minijeu ouija` (ou `statue`, `garde`) ouvre le mini-jeu tout de suite.
- Lot `MJ` de l'essai au clic (`-deck-click-lots MJ`, environ trois minutes) ; captures dans `ArtDirection/mini-jeux/`.

## Ajouter un jeu

Une classe `LiveGame` (règles, vue, robot), son bloc dans `LiveV`, son id dans `LiveGame.Ids` et `Make`, ses textes et sa récompense dans `ArcanaGame.Live.cs`,
son `…Build`, ses mots de fin dans `LiveEndWords`, son titre dans `TileDecors`, et ses essais dans `MiniJeuxTests`.
