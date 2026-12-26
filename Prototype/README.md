# Prototype : moteur de règles

Moteur de jeu complet en C# pur, sans dépendance à Unity ni au réseau. Il sera branché dans le projet Unity (Netcode for GameObjects, hôte qui fait autorité) : l'hôte fait tourner ce moteur, les clients envoient des intentions et reçoivent seulement les événements qu'ils ont le droit de voir.

## Contenu

- `Rules/` : le moteur (netstandard2.1, C# 9, compatible Unity). Le `Deck.Rules.asmdef` (sans référence au moteur Unity) permet de copier le dossier tel quel dans `Assets/_Project/Scripts/Rules`.
  - `Definitions/` : les données (cartes, effets, monstres, classes, rencontres, chapitres, objectifs du traître, améliorations). Elles deviendront des ScriptableObjects.
  - `Runtime/Combat.cs` : combat simultané à 4, effets composables, créatures, équipements, réactions, marques, provocation, RNG avec graine.
  - `Runtime/Shadows.cs` : pouvoirs du traître (Murmure, Maléfice, Siphon, Faux pas) et monstre Ombre qui produit les mêmes effets, avec le même texte anonyme.
  - `Runtime/Run.cs` : une partie de 2 chapitres (combat, embranchement, camp secret, boss), butin qui remplace ou améliore une des 4 cartes, Forge (qui peut aussi brûler une malédiction), Veille.
  - `Runtime/RunMap.cs` : la carte du chapitre à chemins (les joueurs votent à chaque embranchement, égalité tirée au sort) et les événements aléatoires (choix secret de chacun, options réservées au traître annoncées anonymement).
  - `Runtime/Game.cs` : le traître : tirage secret, objectifs cachés, corruption, vote, repenti, nouveau traître, révélation de fin.
  - `Content/Prototype.cs` : le contenu (4 classes avec un deck de 4 cartes toujours en main et 9 à 11 cartes de butin chacune, 3 malédictions, 5 monstres dont l'Ombre et un boss, 6 événements, 8 objectifs).
  - `Bots/` : bot au hasard, bot glouton, bot de partie (alliés et traître) pour tester et équilibrer.
- `Rules.Tests/` : 66 tests xUnit.
- `Sim/` : simulations en console.

Chaque événement a une visibilité : public, privé (un seul joueur) ou hôte seul. `Combat.VisibleTo(events, joueur)` donne ce qu'un joueur a le droit de voir. Le rôle du traître, ses objectifs et l'auteur des sabotages ne sortent jamais de l'hôte avant l'écran de fin.

## Règles chiffrées (valeurs de départ)

| Réglage | Valeur |
| --- | --- |
| Main, énergie | les 4 cartes du deck à chaque tour, 3 énergies par tour |
| Butin après combat | 3 cartes proposées : en prendre une à la place d'une des 4, ou améliorer une des 4 |
| Carte du chapitre | combat, puis choix entre un combat et un événement, camp, boss |
| Monstres selon le nombre de joueurs | +70 % de PV et +30 % de dégâts par héros en plus |
| Force des chapitres | 100 % puis 105 % |
| Charges du traître | 3 par combat, 1 pouvoir par tour |
| Seuil de corruption | 10 |
| Corruption au vote | +1 par voix sur un innocent, +2 si le traître n'est pas démasqué |
| Repos au camp | 30 % des PV max |
| Souiller | -5 PV max pour tout le monde |

## Équilibrage simulé (4 joueurs, 500 parties)

Sans traître, les bots gloutons gagnent presque toutes les parties : le danger vient du traître. Avec un traître bot, le résultat dépend du « flair » des alliés au vote (probabilité de voter pour le vrai traître) :

| Flair des alliés | Traître gagne | Démasqué au 1er vote |
| --- | --- | --- |
| 20 % | 85 % | 8 % |
| 40 % | 69 % | 18 % |
| 60 % | 48 % | 38 % |
| 80 % | 23 % | 67 % |

Les cartes à pouvoirs avec recharge, leurs passifs et la boutique de greffes sont conçus à part (voir `Docs/COMBAT.md` quand il sera ajouté) et remplaceront le système d'énergie actuel.

Les bots ne jouent pas comme des humains : ces chiffres servent à vérifier que mieux déduire fait gagner, pas à fixer l'équilibrage final. Le playtest décidera.

## Lancer

Avec le SDK .NET 8, dans ce dossier :

```
dotnet test Rules.Tests
dotnet run --project Sim -- traitre 4 500
dotnet run --project Sim -- partie 4 500
dotnet run --project Sim -- combat 4 500
```

## Combat à deck : `Rules/Arcana/`

Le combat façon Slay the Spire (pioche, main, défausse, énergie) est dans `Rules/Arcana/` (namespace `Deck.Rules.Arcana`) : 4 classes de 26 cartes, Présages et Grand Arcane, cartes d'Accord, cartes louches, Voix du possédé, votes d'événements (`VoteSession`), tribunal (`Tribunal`) et entre-combats (`ArcanaRun`). Il est indépendant de l'ancien `Combat` et n'est pas encore branché dans `Run`. Design : `Docs/COMBAT.md`. Effets visuels : `Docs/VFX.md`.

```
dotnet run --project Sim -- arcanes tout 1000     # campagnes de bots, équilibrage
dotnet run --project Sim -- arcanes exemple 11    # un combat raconté
dotnet run --project Sim -- arcanes cartes        # toutes les cartes en tableau
dotnet run --project Sim -- arcanes json          # export pour la démo navigateur
```
