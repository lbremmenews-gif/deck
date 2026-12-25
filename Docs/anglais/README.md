# Les langues du jeu

Français, anglais (21 décembre), espagnol, italien, allemand, russe et chinois simplifié (24 décembre).
Le jeu reste écrit en français, partout dans le code. La traduction est ajoutée au moment d'afficher.

- **Les tables** : `Unity/Assets/_Project/Resources/Loc/en.txt`, `es.txt`, `it.txt`, `de.txt`, `ru.txt`, `zh.txt`. Une ligne par phrase : le français, une tabulation, la traduction.
  `{0}`, `{1}` : un nombre ou un nom qui change (les mêmes trous des deux côtés). `\n` : retour à la ligne. `#` en tête : remarque.
  `3 [carta|cartas]` : le mot suit le nombre d'avant ; trois formes en russe, `[карта|карты|карт]`.
- **Le secours** : une phrase absente d'une table s'affiche en anglais. Seul `en.txt` doit être complet ; il n'y a rien à recopier dans les autres.
- **Le moteur** : `Prototype/Rules/Runtime/Loc.cs`, copié à l'identique dans `Unity/Assets/_Project/Scripts/Rules/Runtime/Loc.cs`.
- **L'affichage** : `UI/LocText.cs`. `.text` rend toujours le français ; l'écran montre la langue choisie. Le code et les essais au clic n'y voient donc rien.
- **Le choix** : Réglages, page LANGUE. Au premier lancement, la langue de l'ordinateur (l'anglais si le jeu ne la parle pas).
  `-deck-en`, `-deck-es`, `-deck-it`, `-deck-de`, `-deck-ru`, `-deck-zh` forcent une langue ; les autres arguments `-deck-…` forcent le français.
- **Les polices** : le russe et le chinois ont les leurs, accrochées par `UI/LocFonts.cs` derrière celles du jeu (`Resources/Loc/Polices`, fabriquées par `Tools/polices/make_loc_fonts.py`).

## J'ai écrit un nouveau texte en français

1. Ajouter sa ligne dans `en.txt`, à côté des phrases du même fichier, puis dans les cinq autres si possible (mots du jeu : [glossaire.md](glossaire.md)).
2. Voir ce qui manque dans le code (quelques secondes) : `dotnet run --project Docs/outils/langue`, et `-- es` pour l'espagnol, etc.
3. Voir ce qui manque en jouant (des robots font 6 parties, environ une minute) : `dotnet run -c Release --project Prototype/AuthorityCheck -- anglais 6`,
   et `-- langue es 6` pour une autre langue.
4. `dotnet test Prototype/Rules.Tests --filter "AnglaisTests|LanguesTests"`

Les cartes, reliques, fioles, événements et « Comment jouer » doivent être traduits partout : l'essai le vérifie. Pour le reste, l'anglais dépanne.
Si l'essai dit qu'un caractère chinois manque à la police, relancer `Tools/polices/make_loc_fonts.py`.

Si le point 2 montre un texte que personne ne lit (nom d'objet Unity, journal), ajouter sa ligne à `pas-affiches.txt` ;
`dotnet run --project Docs/outils/langue -- tout` les ajoute tous d'un coup, après relecture de la liste.
Pendant une vraie partie, le jeu écrit aussi ce qui lui a manqué dans `langue_manquants.txt`, dans son dossier de données (la langue, puis le texte).

Ce que l'outil ne voit pas : un mot seul sans accent (« INVITER »), et une phrase qu'un modèle trop vague traduit à moitié. Pour les attraper, afficher les phrases en chinois et chercher celles où il reste des lettres latines. Le remède est toujours le même : la phrase exacte dans les six tables.

## Dans le code

- Mesurer un texte : `texte.Measure("français")`, jamais `GetPreferredValues("français")`, sinon la place est celle du français.
- Un `TextMeshProUGUI` fabriqué par Unity (l'invite d'un champ à remplir) ne se traduit pas seul : `ph.text = Loc.T("écris ton nom")`.
- Une traduction plus longue que sa boîte rapetisse toute seule, juste avant d'être dessinée, jamais sous 60 % (`LocFit`, dans `UI/LocText.cs`). Le français ne bouge jamais. Pour tout couper : `LocFit.On = false`.
- Pendant une vraie partie, le jeu écrit les textes les plus serrés dans `langue_serres_xx.txt`, à côté de `langue_manquants.txt` (la taille gardée, puis le texte). Sous 75 %, mieux vaut raccourcir la traduction.
- Voir la place sans ouvrir Unity : `dotnet run --project Docs/outils/langue -- place de` (`place de tout` montre aussi les textes dont la boîte n'a pas pu être lue).

## Le ton

Phrases courtes, humour noir, tutoiement français rendu par « you ». Les cartes disent l'ordre d'abord : « Deal 6 damage. »
Les cinq autres langues : [glossaire.md](glossaire.md).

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

La voix du Lecteur (en français, sous-titrée) et les mots dessinés dans les images.
