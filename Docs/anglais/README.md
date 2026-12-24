# La version anglaise

Le jeu reste écrit en français, partout dans le code. L'anglais est ajouté au moment d'afficher.

- **La table** : `Unity/Assets/_Project/Resources/Loc/en.txt`. Une ligne par phrase : le français, une tabulation, l'anglais.
  `{0}`, `{1}` : un nombre ou un nom qui change (les mêmes trous des deux côtés). `\n` : retour à la ligne. `#` en tête : remarque.
- **Le moteur** : `Prototype/Rules/Runtime/Loc.cs`, copié à l'identique dans `Unity/Assets/_Project/Scripts/Rules/Runtime/Loc.cs`.
- **L'affichage** : `UI/LocText.cs`. `.text` rend toujours le français ; l'écran montre la langue choisie. Le code et les essais au clic n'y voient donc rien.
- **Le choix** : Réglages, ligne LANGUE. Au premier lancement, la langue de l'ordinateur. `-deck-en` force l'anglais, les autres arguments `-deck-…` forcent le français.

## J'ai écrit un nouveau texte en français

1. Ajouter sa ligne dans `en.txt`, à côté des phrases du même fichier.
2. Voir ce qui manque dans le code (quelques secondes) : `dotnet run --project Docs/outils/langue`
3. Voir ce qui manque en jouant (des robots font 6 parties, environ une minute) : `dotnet run -c Release --project Prototype/AuthorityCheck -- anglais 6`
4. `dotnet test Prototype/Rules.Tests --filter AnglaisTests`

Si le point 2 montre un texte que personne ne lit (nom d'objet Unity, journal), ajouter sa ligne à `pas-affiches.txt` ;
`dotnet run --project Docs/outils/langue -- tout` les ajoute tous d'un coup, après relecture de la liste.
Pendant une vraie partie en anglais, le jeu écrit aussi ce qui lui a manqué dans `langue_manquants.txt`, dans son dossier de données.

## Dans le code

- Mesurer un texte : `texte.Measure("français")`, jamais `GetPreferredValues("français")`, sinon la place est celle du français.
- Un `TextMeshProUGUI` fabriqué par Unity (l'invite d'un champ à remplir) ne se traduit pas seul : `ph.text = Loc.T("écris ton nom")`.

## Le ton

Phrases courtes, humour noir, tutoiement français rendu par « you ». Les cartes disent l'ordre d'abord : « Deal 6 damage. »

| Français | Anglais | Français | Anglais |
|---|---|---|---|
| PV | HP | Armure | Block |
| Pioche, Défausse | draw pile, discard pile | Force | Strength |
| Affaibli | Weakened | Marque | Mark |
| Entaille | Gash | Brûlure | Burn |
| Aveu | Confession | Morsure | Bite |
| Gober | Gulp | Mue | Molt |
| Ruse | Trick | Malédiction | Curse |
| Ombre | Shadow | Proie | Prey |
| le possédé | the Possessed | Dîme | Tithe |
| Porte | Door | étage | floor |
| Chef | Chief | tribunal | trial |
| Conseil | Council | Atouts | Trumps |
| Fiole | Vial | Relique | Relic |
| piste | lead | fiche | record |
| Taupe | Mole | Manchot | One-Armed Bandit |
| le Lecteur | the Reader | le Livre | the Book |

## Pas traduit

La voix du Lecteur (sous-titrée en anglais) et les mots dessinés dans les images.
