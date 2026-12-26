# Héros à débloquer : le Poisson et le Chien

Demande de Loïc (9 décembre) : le Poisson se débloque pour les parties suivantes quand les gentils ont vaincu
Melchisédech ; le Chien quand le traître tue les gentils avec Melchisédech. Le Chien porte une casquette à hélice.

## Les deux héros

| | Le Poisson (`poisson`) | Le Chien (`chien`) |
|---|---|---|
| Arcane | XVII · L'Étoile | XI · La Force |
| PV | 66 | 76 |
| Inné | Respiration : chaque énergie non dépensée devient une bulle de 5 | Bon Chien : il mord la cible de la première Attaque de chaque allié (2 + Croc, 8 au plus) |
| Styles | Les Bulles (dégâts qui éclatent au début de son prochain tour), L'Anguille (Glissant : le prochain coup d'ange passe à côté), La Pêche (repêcher ses cartes les plus chères) | La Meute (morsures, Croc qui grossit), La Traque (une Proie prend +2), Le Chien de Garde (encaisse pour les autres) |
| Départ | Coup de Nageoire ×5, Plongeon ×5 | Coup de Patte ×5, En Boule ×5 |
| Cartes | 37 | 37 |

Ni l'un ni l'autre ne pose de Marque (`HeroClass.NoSuit`).

## Règle de déblocage : cinq morceaux de carte

Demande de Loïc (26 décembre) : « quand on gagne des runs, côté gentil pour le poisson, côté méchant pour le chien, on gagne à l'écran un
morceau déchiré de la carte du héros. Et quand on a, par exemple, fait 5 victoires côté gentil, on a les 5 morceaux déchirés du poisson qui
sont reconstitués, et ça le débloque. » (Avant : une seule victoire ouvrait le héros à toute la table.)

- **Qui gagne quoi** : une partie gagnée par la table donne un morceau du Poisson à chaque joueur non possédé ; une partie gagnée par le possédé
  lui donne, à lui seul, un morceau du Chien. Une partie perdue ne donne rien. Chacun a ses morceaux, sur sa machine.
- **Combien** : `Unlocks.Pieces` (`Rules/Arcana/ArcanaNewHeroes.cs`). Changer ce seul nombre suffit : la déchirure, les phrases et les écrans suivent.
  On n'est possédé qu'une partie sur quatre : le Chien demande donc plus de parties que le Poisson.
- **La vue** : `FlowView.over.piece` (`""`, `"poisson"` ou `"chien"`), propre à chaque siège (`Unlocks.Earned(outcome, possessed, seat)`).
- **Le fichier** : `deblocages.txt`, un par joueur, tenu par `UI/Profile.cs` : `poisson:2,chien` (deux morceaux du Poisson, le Chien entier).
  Un héros écrit sans nombre est entier : ceux qui l'avaient déjà débloqué le gardent.
- **Les succès Steam** POISSON et CHIEN tombent au dernier morceau, une fois la carte recollée à l'écran : la bulle de Steam ne doit pas dire la surprise avant.
- **Les codes de triche** de la bêta ouvrent le héros sans toucher aux morceaux : on continue à les gagner, et à voir leur écran à chaque victoire.

### Les écrans

- **Fin de partie** (`UI/CombatScreen.Unlock.cs`) : après le film, avant la Page du Livre. Le morceau tombe en voltigeant, se plaque à sa place, l'adhésif
  le tient, une phrase dit ce qu'on y voit et combien de victoires il manque. Au dernier, la carte tremble, l'adhésif saute, les déchirures se
  referment en or, et le héros arrive (« Nouveau héros »). Un clic passe la scène.
- **Choix du héros** (`TitleMenu.DrawLockedHero`) : la fiche « Classé secret » reste, la carte retournée montre les morceaux déjà gagnés, et les
  vignettes portent un petit « 2 / 5 » (celles de la feuille CODES DE TRICHE aussi). Tant qu'on n'a rien gagné, on ne voit rien du héros (demande de Loïc du 9 décembre : « pour plus de mystère »).
- **La carte déchirée** : `UI/TornCard.cs` (l'affichage) et `UI/TornShapes.cs` (où elle se déchire, dans quel ordre les morceaux reviennent, leurs phrases).
  Aucune image en plus : chaque morceau est une fenêtre sur la planche animée du héros, il bouge donc déjà.
- **Les bruits** : `python3 Audio/outils/bruitages_morceaux.py Unity/Assets/_Project/Resources/Audio/Sons` (une note par morceau : cinq morceaux font l'accord du héros).
- **À l'essai** : `CombatScreen.DebugShowUnlock("chien", 3, true)` sur l'écran de fin montre le troisième morceau du Chien, avec toute la scène ;
  `Profile.DebugSet("poisson:3")` prête trois morceaux, sans toucher au fichier du joueur. Lots N et PG de l'essai au clic, et l'essai des menus.

### Pour les notes de mise à jour de la bêta où cela arrive

Rubrique « LES HÉROS » (déjà traduite), avec une image qui ne montre ni le Poisson ni le Chien : ils restent un secret pour qui ne les a pas.
À ajouter dans `TitleMenu.Notes.cs` et dans `Resources/Loc/<langue>.txt` :

| | Chaque victoire rend un morceau de leur carte. | Cinq morceaux, et le héros est à toi. | Un héros déjà débloqué le reste. |
|---|---|---|---|
| en | Each victory gives back a piece of their card. | Five pieces, and the hero is yours. | A hero you already unlocked stays yours. |
| es | Cada victoria devuelve un trozo de su carta. | Cinco trozos, y el héroe es tuyo. | Un héroe ya desbloqueado sigue siendo tuyo. |
| it | Ogni vittoria restituisce un pezzo della loro carta. | Cinque pezzi, e l'eroe è tuo. | Un eroe già sbloccato resta tuo. |
| de | Jeder Sieg bringt ein Stück ihrer Karte zurück. | Fünf Stücke, und der Held gehört dir. | Ein schon freigeschalteter Held bleibt dir. |
| ru | Каждая победа возвращает обрывок их карты. | Пять обрывков, и герой твой. | Уже открытый герой остаётся твоим. |
| zh | 每次胜利都能找回一块他们的卡牌碎片。 | 集齐五块碎片，英雄就归你了。 | 已经解锁的英雄仍然归你。 |

La une possible : « Les héros cachés se gagnent en morceaux. »

## Dessins

- Cartes de héros : `Resources/Heroes/carte_poisson.png`, `carte_chien.png` ; planches animées `Resources/CardFlips/flip_poisson.png`, `flip_chien.png` ;
  poses dans `Docs/maquette-vfx/cards.js` (`fish`, `dog`).
- Cadres de cartes : couleurs `#3f8f9a` (Poisson) et `#a5683a` (Chien), motifs dans `Docs/maquette-vfx/ui.js`.
- 74 illustrations dans `Resources/CardArt/<id>.png`.
- États : `bulles`, `glissant`, `croc` (héros), `proie` (ange). Coups : `crocs` pour une morsure.

## Équilibre (robots, 600 parties entières par ligne, table d'entrée = 53 %)

| Remplace | Poisson | Chien | Pour comparer |
|---|---|---|---|
| le Crapaud | 40 % | 46 % | un second Rat : 48 % |
| le Rat | 46 % | 51 % | |
| le Hibou | 35 % | 35 % | un second Rat ou Serpent : 36 % |
| le Serpent | 55 % | 55 % | |

*Mesuré le 9 décembre. Le Chien a été baissé le 21 décembre (« le chien est trop fort ») : voir le début de `COMBAT.md`.*

Le Chien est au niveau des héros d'entrée. Le Poisson est un peu en dessous avec des robots, qui jouent mal les effets
à retardement : à juger avec de vrais joueurs. Pour mesurer : `HEROS=poisson,rat,hibou,serpent dotnet run -c Release --project Prototype/Sim -- cartejeu 600`.
