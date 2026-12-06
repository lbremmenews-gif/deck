# Prototype : moteur de règles

Moteur de combat en C# pur, sans dépendance à Unity ni au réseau. Il sera branché plus tard dans le projet Unity (Netcode for GameObjects, hôte qui fait autorité).

- `Rules/` : le moteur (netstandard2.1, C# 9, compatible Unity). Contient un `Deck.Rules.asmdef` avec `noEngineReferences` pour être copié tel quel dans `Assets/_Project/Scripts/Rules`.
  - `Definitions/` : les définitions de données (cartes, effets, monstres, classes, rencontres). Elles deviendront des ScriptableObjects.
  - `Runtime/` : l'état du combat, les effets composables, la RNG avec graine, les événements avec visibilité (public, privé, hôte seul).
  - `Content/` : le contenu du prototype : les 4 classes avec leurs 9 cartes de départ, 2 monstres, 1 malédiction. Les PV et les dégâts des monstres augmentent avec le nombre de joueurs (+70 % de PV et +30 % de dégâts par héros en plus).
  - `Bots/` : un bot qui joue au hasard, pour tester seul.
- `Rules.Tests/` : tests xUnit.
- `Sim/` : simulation en console d'un combat, plus statistiques sur N parties.

Le moteur reçoit des intentions (`Play(joueur, carte, cible)`, `EndTurn(joueur)`) et renvoie des événements. Les cartes jouées s'appliquent tout de suite ; les monstres agissent quand tous les joueurs ont fini leur tour.

## Lancer

Avec le SDK .NET 8 :

```
dotnet test Rules.Tests
dotnet run --project Sim -- 1 500
```

Le premier argument de `Sim` est le nombre de joueurs, le second le nombre de parties simulées.
