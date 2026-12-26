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
- **Les mots peints dans les images** : `Resources/Peints`, posés par `UI/LocArt.cs`. Mode d'emploi : [Docs/outils/langue/peints/LISEZMOI.md](../outils/langue/peints/LISEZMOI.md).
- **Les mots écrits dans les films** : les films sont les mêmes dans toutes les langues. `UI/FilmWords.cs` pose le mot traduit par-dessus, à la même place et au même instant : la pancarte du nouvel étage
  (films `passage_*`) et celle de la Porte qui change de place (films `porte_*`). Pour couper : `FilmWords.Off = true`. Ses pièces (`Resources/Ui/film_*.png`) viennent de `Docs/maquette-vfx/cinematiques/cartouche.js`.
  Les noms qui bougent avec les cartes (« LE RAT », « GABRIEL », « À VENDRE » et « VENDU »…, films `fusion_*`, `fin_*`, `defaite_*`, `revelation_*`, `coup_d_etat_*`, `intro_*`) sont récrits image par image :
  `UI/FilmLabels.cs` recouvre les lettres françaises avec le fond du film, écrit le mot traduit, et repose le film là où quelque chose passe devant. Leur place et leur dessin (`Resources/Films`) viennent de
  `Docs/maquette-vfx/cinematiques/noms.js`, à relancer quand un de ces films bouge autrement (`PARTS=4 node noms.js fin`, un quart d'heure pour toutes les familles), ou quand un nom change dans `mots.txt` (`node noms.js mots`, dix secondes). Essai : `MotsDesFilmsTests`. Le nom du boss reste « MELCHISEDEC ».
- **Les polices** : le russe et le chinois ont les leurs, accrochées par `UI/LocFonts.cs` derrière celles du jeu (`Resources/Loc/Polices`, fabriquées par `Tools/polices/make_loc_fonts.py`).

## J'ai écrit un nouveau texte en français

1. Ajouter sa ligne dans `en.txt`, à côté des phrases du même fichier, puis dans les cinq autres si possible (mots du jeu : [glossaire.md](glossaire.md)).
2. Voir ce qui manque dans le code (quelques secondes) : `dotnet run --project Docs/outils/langue`, et `-- es` pour l'espagnol, etc.
3. Voir ce qui manque en jouant (des robots font 6 parties, environ une minute) : `dotnet run -c Release --project Prototype/AuthorityCheck -- anglais 6`,
   et `-- langue es 6` pour une autre langue.
4. `dotnet test Prototype/Rules.Tests --filter "AnglaisTests|LanguesTests|MotsPeintsTests"`

Les cartes, reliques, fioles, événements et « Comment jouer » doivent être traduits partout : l'essai le vérifie. Pour le reste, l'anglais dépanne.
Si l'essai dit qu'un caractère chinois manque à la police, relancer `Tools/polices/make_loc_fonts.py`.

Si le point 2 montre un texte que personne ne lit (nom d'objet Unity, journal), ajouter sa ligne à `pas-affiches.txt` ;
`dotnet run --project Docs/outils/langue -- tout` les ajoute tous d'un coup, après relecture de la liste.
Pendant une vraie partie, le jeu écrit aussi ce qui lui a manqué dans `langue_manquants.txt`, dans son dossier de données (la langue, puis le texte).

Ce que l'outil ne voit pas : un mot seul sans accent (« INVITER »), et une phrase qu'un modèle trop vague traduit à moitié. Pour les attraper, afficher les phrases en chinois et chercher celles où il reste des lettres latines. Le remède est toujours le même : la phrase exacte dans les six tables.

## J'ai changé `Loc.cs` ou des traductions

Un petit changement du moteur peut en déplacer cent autres. Avant, puis après :

```
dotnet run -c Release --project Prototype/AuthorityCheck -- langue es 6 manquants.txt 4242 paires.txt && cut -f2 paires.txt > textes.txt   # une fois : 6 000 textes de vraies parties
dotnet run -c Release --project Docs/outils/langue -- relire textes.txt avant    # dix secondes : chaque texte, tel qu'il s'affiche dans les sept langues
diff avant/de.txt apres/de.txt
```

## Comment une phrase trouve sa traduction

Le moteur essaie dans cet ordre et s'arrête au premier succès. Inutile donc d'écrire une ligne pour chaque cas.

1. La ligne exacte, en majuscules ou non : « QUITTER » trouve « Quitter ».
2. La même avec d'autres nombres : « Inflige 12 dégâts. » trouve « Inflige 6 dégâts. ». Si le mot change avec le nombre : `[step|steps]`.
3. Une phrase à trous, la plus précise d'abord : `{0} joue {1} sur {2}.` Chaque trou est traduit à part. Un trou ne passe jamais à la ligne suivante, sauf si la ligne de la table contient `\n`.
4. Une phrase écrite avec ses balises passe avant la même sans elles : `<b>à {0} pas</b>…`. C'est le moyen de changer l'ordre des mots autour d'un gras ou d'une couleur.
5. Des morceaux : ligne par ligne, phrase par phrase, puis de chaque côté de « , », « : », « · », « et ». La ponctuation suit la langue : « DIEU ! » n'a besoin que de « DIEU ».
6. Rien ne va : un mot inconnu passe pour le nom d'un joueur et reste tel quel. C'est ainsi qu'un « Sinon, » français restait devant une phrase traduite. Le remède : la phrase entière dans la table.
7. La ligne anglaise, puis le français.

## Dans le code

- Mesurer un texte : `texte.Measure("français")`, jamais `GetPreferredValues("français")`, sinon la place est celle du français.
- Un texte écrit lettre par lettre : poser la phrase entière, puis la dévoiler avec `maxVisibleCharacters`. « Le Hibou dit la vér » n'est dans aucune table.
- Un texte que le code coupe ou assemble : traduire d'abord (`Loc.T`), couper ensuite, et poser le morceau avec `LocText.PutShown(texte, morceau)`.
- Une phrase posée en deux textes (« TU MONTRES », et dessous « LE NORD ») : la traduction du premier doit se lire avec le second (« DU ZEIGST NACH », « NORDEN »). Mieux : un seul texte.
- L'article reste avec le mot qui change : « l'est », « le nord », jamais « le » + la direction (« Tu montres le est »).
- Un `TextMeshProUGUI` fabriqué par Unity (l'invite d'un champ à remplir) ne se traduit pas seul : `ph.text = Loc.T("écris ton nom")`.
- Une traduction plus longue que sa boîte rapetisse toute seule, juste avant d'être dessinée, jamais sous 60 % (`LocFit`, dans `UI/LocText.cs`). Le français ne bouge jamais. Pour tout couper : `LocFit.On = false`.
- Pendant une vraie partie, le jeu écrit les textes les plus serrés dans `langue_serres_xx.txt`, à côté de `langue_manquants.txt` (la taille gardée, puis le texte). Sous 75 %, mieux vaut raccourcir la traduction.
- Voir la place sans ouvrir Unity : `dotnet run --project Docs/outils/langue -- place de` (`place de tout` montre aussi les textes dont la boîte n'a pas pu être lue).
- Voir tous les écrans du jeu dans une langue, sans Unity ni le PC, et ce qui y déborde : [Docs/outils/langue/ecrans/LISEZMOI.md](../outils/langue/ecrans/LISEZMOI.md).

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
| bulletin (de vote) | ballot | voter blanc | to abstain |
| visé | targeted | pas (sur la carte) | step |
| Taupe | Mole | Manchot | One-Armed Bandit |
| le Lecteur | the Reader | le Livre | the Book |
| souvenir | keepsake | combat (le nom) | combat ; « fight » est le verbe |
| la Révélation | the Revelation | le révélé | the revealed one |
| robot | bot | Pari | Wager |
| bocal du Poisson | fishbowl | un pain (Pain, le jeton) | a loaf (Bread) |
| Rodage | Practice | l'Auriculaire | the Pinky |
| nuée | cloud | épreuve (mini-jeu) | challenge ; « trial » est le tribunal |
| tenir Melchisedec | to control him | fausser (la Porte, une case) | to rig |

- **Un héros** se dit « they » : « They gain 3 Block. » Seules la présentation des classes et les lignes « The Rat ends its turn » gardent « it », et le Lecteur dit « he ».
- **Encore 3 tours** : « 3 more turns » ou « 3 left », jamais « still 3 ». **Une fois sur deux** : « half the time ».
- **Maintiens le clic** : « Hold the mouse button ». **Clic droit** : « Right-click ».
- **Le tribunal vote** : « the table holds a trial » ; un procès ne vote pas.
- **Chacun** : « Everyone gains 20 coins ». « Each » vient après la quantité (« 20 coins each ») ou devant un nom (« each hero »), jamais seul en tête de phrase.
- **Moitié plus fort** : « 50% harder », « 50% more damage » ; « à moitié » : « half damage ». **Le prochain coup d'ange** : « the next blow from an angel ».
- **Les annonces ne valent plus rien** : « are then worth nothing » quand on explique la règle, « are worthless now » quand cela vient d'arriver.
- **Le possessif** : « The Rat's hand », jamais « the hand of The Rat ». « of » reste quand le trou peut recevoir le nom d'un ange ou d'une relique, parfois long : « An eye of Gabriel of the Thousand Eyes closes ».
- **Montrer une direction** : « pick a direction ». **Les fioles** n'ont pas de « The » : « The Rat drinks Candle Syrup. » Seules « The Mole's Herbal Tea » et « The Fathers' Liqueur » le gardent.
- **PV laissés aux anges** : ceux que le héros a perdus, « HP lost to the angels ». Une première traduction disait l'inverse : relire une phrase courte avec le code sous les yeux.
- **Les noms courts trompent** : lire la règle et l'image de la carte avant de traduire. « À l'Œil » (le Chien) veut dire surveiller, pas gratuit ; « Crochet » (le Serpent) est une dent, « Venom Fang » ; « Croc-en-Jambe » (le Chien) mord, « Croche-Patte » (le Rat) fait trébucher ; « Provocation » se dit « Taunt ». Deux cartes ne portent jamais le même nom dans une langue.

## Pas traduit

La voix du Lecteur (en français, sous-titrée) et le mot à épeler sur la planche Ouija.
