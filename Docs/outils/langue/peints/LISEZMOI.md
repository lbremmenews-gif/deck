# Les mots peints dans les images

Pancartes, livres, stands, étiquettes, noms au bas des cartes, cinématique du possédé : plus de 330 images portent des mots français.
Ces images ne changent pas. Pour chaque autre langue, le jeu garde seulement les petits morceaux qui diffèrent (environ 3 Mo par langue)
et les pose sur l'image quand il la charge.

| Où | Quoi |
|---|---|
| `mots.txt` | les mots, dans les six langues : **le seul fichier à écrire à la main** (sa notice est en tête) |
| `traduire.js` | fait dessiner n'importe quel outil de `Docs/maquette-vfx` dans une autre langue, sans le modifier |
| `cartes.js` | les noms au bas des cartes et les deux phrases de la cinématique |
| `refaire.py` | redessine, compare, découpe et range tout |
| `sources.txt` | l'empreinte des images françaises (écrit par `refaire.py`) |
| `Unity/Assets/_Project/Resources/Peints/` | les morceaux et leur place (écrit par `refaire.py`) |
| `Unity/Assets/_Project/Scripts/UI/LocArt.cs` | les pose dans le jeu |

## J'ai ajouté ou redessiné une image qui porte un mot

1. La dessiner en français avec son outil, comme d'habitude.
2. `python3 Docs/outils/langue/peints/refaire.py --groupes foire` (le nom de l'outil dans la fonction `commandes` ; sans `--groupes`, tout est redessiné).
   La première fois, tout est redessiné de toute façon : une dizaine de minutes. Il faut Node, Playwright, Python, numpy et Pillow.
3. S'il annonce des « mots peints sans ligne dans mots.txt », les ajouter (noms du jeu : [glossaire](../../../anglais/glossaire.md)), puis recommencer.
4. Ajouter `--planches /tmp/voir` et regarder : une planche par langue, toutes les zones repeintes. Un mot trop petit ou qui déborde se règle dans `mots.txt` (colonne « place », ou `mot^0.8`).
5. `dotnet test Prototype/Rules.Tests --filter MotsPeintsTests`

Cet essai échoue aussi quand une image a changé sans que `refaire.py` soit repassé : sinon, dans les autres langues, elle garderait des morceaux de l'ancienne.

**Avant une bêta** : quand tout est réuni sur une branche, y passer `refaire.py` une fois, sans `--groupes`. Une image toute neuve n'a pas encore ses mots
traduits et aucun essai ne le dit (ils ne voient que les images changées). Une seule branche à la fois : les planches ne se fusionnent pas.
En cas de conflit dans `Resources/Peints` ou `sources.txt`, garder l'une des deux versions puis repasser l'outil.

**Un nouvel outil de dessin** : ajouter sa ligne dans `commandes` (son dossier, sa commande, avec les dossiers de sortie `Decors` et `Ui`).
Seuls les mots écrits avec `fillText` ou `strokeText` se traduisent.
Un dessin où l'on colle une carte de héros : la lire dans `Art/Placeholders/carte_<nom>.png`, et chaque langue reçoit la carte à son nom.

**Une image sans outil** (photo, dessin d'IA) : ne pas y mettre de mot. L'écrire par-dessus dans le jeu, avec `Txt`, comme un texte ordinaire.

« Images que leur outil ne redessine plus à l'identique » : l'image du jeu n'est plus celle que son outil produit. Elle reste en français tant que l'une ou l'autre n'est pas refaite.

## Dans le code

- `LocArt.Load("Decors/nom")` au lieu de `Resources.Load<Texture2D>("Decors/nom")` ; `LocArt.LoadSprite("Ui/nom")` pour une pièce d'interface.
  `GreyboxArt.Extra`, `.Ui`, `.HeroCard` et `.FlipFor` le font déjà.
- Une image tenue par la scène, au moment de la montrer : `LocArt.Of(_art.Card("gabriel"))`.
- Rendre la mémoire : `LocArt.Free(t)` au lieu de `Resources.UnloadAsset(t)`.
- Un dictionnaire d'images déjà chargées : `LocArt.Cache<string, Texture2D>()`, qui se vide quand la langue change.
- Une image est retrouvée par son nom, sans son dossier : deux dessins différents ne doivent pas porter le même.
- En français, rien ne se passe : l'image d'origine revient telle quelle. Si la carte graphique refuse, tout reste en français, avec une ligne `[LANGUES]` dans le journal. Pour tout couper : `LocArt.Off = true`.

## Vérifier dans Unity

`-deck-click-lots MP -deck-en` (puis `-deck-es`, `-deck-it`, `-deck-de`, `-deck-ru`, `-deck-zh`) : une image de chaque sorte est relue sur la carte graphique et comparée,
puis la langue change et revient. Planche à regarder : `ArtDirection/langues/unity_mots_en.png`. Sans argument de langue, le lot vérifie que le français reçoit ses images d'origine.

## Restent en français

La voix du Lecteur (sous-titrée) et le mot à épeler sur la planche Ouija (la table peut parler plusieurs langues à la fois).
