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

## Règle de déblocage

`Unlocks.Earned(outcome, finalFightReached)` : victoire de la table = `poisson` ; victoire du possédé au combat final = `chien`
(une table morte en route ne débloque rien). Toute la table débloque le héros, possédé compris.

La fin de partie le dit dans la vue : `FlowView.over.unlock` (`""`, `"poisson"` ou `"chien"`), `unlockName`, `unlockText`.

Les règles ne lisent ni n'écrivent de fichier. L'écran garde pour chaque joueur une petite liste sur son disque :

- lire : `Unlocks.Parse(texte)` ; écrire : `Unlocks.Format(liste)` (donne `poisson,chien`) ;
- en fin de partie : `if (Unlocks.Add(liste, over.unlock)) { sauver ; montrer l'écran de déblocage }` ;
- au choix du héros : `Unlocks.Open(cat, classId, liste)` dit si le héros est jouable ; sinon carte RETOURNÉE (dos de carte et « ? »), sans dessin, sans nom, sans numéro et sans phrase de déblocage (demande de Loïc du 9 décembre, 15 h 12 : « on ne voit pas du tout la carte, pour plus de mystère »). Même règle dans la Collection.

## Ce qu'il reste à l'écran Unity

- Fichier de profil (par exemple `Application.persistentDataPath/deblocages.txt`), lu au lancement.
- Choix du héros à six cartes (maquette `choix-du-heros-6.png`) ; en ligne, chaque joueur ne peut prendre que ce que SON fichier ouvre.
- Écran « Nouveau héros » après l'écran de fin (maquettes `ecran-deblocage-poisson.png`, `ecran-deblocage-chien.png`).
- Cartes de héros : `Art/Placeholders/carte_poisson.png`, `carte_chien.png` ; poses animées dans `Docs/maquette-vfx/cards.js` (`fish`, `dog`).
- Cadres de cartes : couleurs `#3f8f9a` (Poisson) et `#a5683a` (Chien), motifs dans `Docs/maquette-vfx/ui.js`.
- 74 illustrations déjà dans `Resources/CardArt/<id>.png`.
- États nouveaux, déjà dans `Statuses` : `bulles`, `glissant`, `croc` (héros), `proie` (ange). Coups : `crocs` pour une morsure.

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
