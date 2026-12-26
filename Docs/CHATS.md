# La Boîte de Schrödinger (toutes les cartes deviennent des chats)

Demande de Loïc du 26 décembre : « j'aimerais bien un événement qui fait que toutes les cartes du jeu, comme dans la vidéo TikTok, soient remplacées par
des chats et que ça fasse une petite modification visuelle, pas forcément autre chose. Si, ça pourrait être une petite modification, mais j'ai pas trop
d'idées. » (La vidéo : « Quelqu'un sabote mon jeu », `Docs/reseaux/videos`.)

**Pour le couper** : enlever `Cats = true` de `FlowOptions.GrandMap()` (`Rules/Flow/FlowDefs.cs`, dans `Prototype` et dans `Unity`). Rien d'autre ne
change dans la partie.

## La règle

- Dans un vieux laboratoire, une boîte ronronne. La table vote : l'ouvrir, ou la refermer. Les chats sortent dans les deux cas.
- Jusqu'à la fin de l'étage, toutes les cartes sont des chats : ma main, les paquets, le bazar, mon jeu, la Collection. Nom, coût, texte et couleur ne
  changent pas, on joue comme avant.
- La petite modification (choix de Claude) : un chat retombe sur ses pattes. Le premier héros qui tombe se relève avec 9 PV, une seule fois pour la table.
  Aucun coup d'ange ne l'atteint avant le tour suivant. Pas pendant une Révélation, ni pour un héros en prison.
- À l'étage suivant les chats s'en vont. Il en reste un, sur une carte gagnée de chacun, jusqu'à la fin de la partie (une image, rien d'autre).
- Une fois par partie au plus, après un premier combat et dans les huit premiers pas d'un étage, pour que ça dure quelques combats. Elle ne revient pas
  tant qu'elle est dans les 24 derniers événements vus par la table (deux ou trois parties).
- Mesuré avec les robots (26 décembre) : une table neuve la voit dans 56 % de ses premières parties, puis dans une partie sur six environ, pour trois à
  quatre combats avec des chats (`Sim evenements 150 1`, puis `evenements 40 10`). Elle ne rend pas la partie plus facile : 1 800 parties avec et sans
  (`Sim cartejeu 300`, `CHATS=0` pour la couper), le combat final est atteint dans 7 % des cas avec, 8 % sans, et les combats joués sont 7,8 contre 8,0.

## Ce qu'on voit

- La première main arrive avec ses images ordinaires, puis chaque carte se retourne en miaulant, à une hauteur différente. À la fin de l'étage, l'inverse.
- Chaque carte garde sa scène : le même geste, le même objet, le même ange, joués par un chat. Un chat par héros (roux au bonnet de bouffon, gros matou
  vert couronné, chat crème mitré, chat très long, poisson-chat, chat noir qui se fait passer pour un chien, chat à un œil pour Melchisedec).
- Des oreilles de papier dépassent de toutes les cartes de la main et de la table, anges compris. Elles se couchent quand la carte file, et frémissent.
- Les yeux sont vivants : ils suivent la souris, s'arrondissent quand elle approche, clignent chacun à son heure, et regardent ailleurs si rien ne bouge.
  Quand on s'attarde sur une carte, le chat ferme les yeux de contentement et ronronne (un ronron toutes les vingt secondes au plus). Dans la main, c'est la
  carte levée qu'on caresse (`CatEyes.Held`), même si la souris est restée plus bas, sur sa place au repos.
- Le coup qui devait abattre un héros : sa carte saute, fait un tour complet, retombe, « SUR SES PATTES ». Tant que cette vie est là, une tête de chat
  est dans la barre du haut.
- Le lexique, « Comment jouer » et la Collection ouverte depuis l'accueil gardent les images ordinaires.

## Pour le code

- Règles : `Rules/Flow/ArcanaGame.Cats.cs` (quand, le vote, l'arrivée, le départ, `CatsOdds`), `Rules/Arcana/ArcanaCats.cs` (`CatLuck`, la vie de chat).
  Vues : `FlowView.cats`, `catLife`, `catCard`. Lignes : `chats`, `chats_partent`, et `Revived` avec `vfx` = `neuf_vies`.
- Écran : `UI/CombatScreen.Cats.cs` (quelle image, les cartes qui se retournent, la chute sur les pattes), `UI/CatEyes.cs` (les yeux), `UI/CatEars.cs`
  (les oreilles). Partout ailleurs, une carte demande son image à `CardArt(id)` : c'est là qu'elle devient un chat.
- **Une nouvelle carte** a besoin de son chat : sa scène dans `cardart.js`, puis `node chatsexport.js <dossier> <yeux.txt> <id>` (`Docs/maquette-vfx`),
  `python3 outils/fonddecarte.py - <dossier>/*.png`, et l'image dans `Resources/CardChats` avec un `.meta` copié d'une voisine (nouveau guid). Sa ligne
  s'ajoute à `Resources/CardChats/yeux.txt`. Si son héros est de ceux de `cardart.js`, le chat se fait tout seul ; sinon, une scène dans `cardchats.js`.
  Sans image, la carte garde son dessin ordinaire et le lot CHATS le dit.
- Dessins : `cardchats.js` (les chats, une fonction par héros et les scènes à part), `chatsexport.js` (l'export, les yeux, l'oreille), `etats.js`
  (`neuf_vies`), `scenes/lieu_boite.js` (le vote) et `scenes/lieu_chats.js` (« Des chats partout »).
- Essais : `Rules.Tests/ChatsTests.cs`. Au clic : `-deck-click-lots CHATS`, captures `ArtDirection/chats/unity_chats_*.png` ; les autres lots n'ont
  jamais la boîte (`CatsOdds` à 0), leurs graines n'ont pas changé.
- Le filmer sans Unity : `Docs/outils/clic-du-nuage/Plans.Chats.cs`, sept prises. Une fois `clic.sh chats CHATS` passé :
  `JEU=$DEPOT/Unity/Assets/_Project/ dotnet $CLIC/chats/outil/nuage.dll Chats --prise main --graine 5 --sortie <dossier>` (images JPEG, et `sons.tsv`, les
  bruits que le jeu a joués, à l'image près). `--compte` : la prise à blanc, sans peindre.

## Pour les notes de mise à jour de la bêta où cela arrive

Rubrique « LES CARTES » (déjà traduite), avec l'image `scene_lieu_chats`. L'événement est une surprise : les lignes ne disent pas quand il tombe.
À ajouter dans `TitleMenu.Notes.cs` et dans `Resources/Loc/<langue>.txt` (les caractères chinois sont déjà dans la police du jeu) :

| | Un jour, toutes les cartes seront des chats. | Un chat retombe toujours sur ses pattes. | Caresse une carte, elle ronronne. |
|---|---|---|---|
| en | One day, every card will be a cat. | A cat always lands on its feet. | Pet a card and it purrs. |
| es | Un día, todas las cartas serán gatos. | Un gato siempre cae de pie. | Acaricia una carta y ronronea. |
| it | Un giorno, tutte le carte saranno gatti. | Un gatto cade sempre in piedi. | Accarezza una carta e farà le fusa. |
| de | Eines Tages sind alle Karten Katzen. | Eine Katze landet immer auf den Pfoten. | Streichle eine Karte, und sie schnurrt. |
| ru | Однажды все карты станут котами. | Кот всегда приземляется на лапы. | Погладь карту, и она замурчит. |
| zh | 总有一天，所有卡牌都会变成猫。 | 猫总是四脚着地。 | 摸一摸卡牌，它会打呼噜。 |

La une possible : « Une boîte ronronne. »
