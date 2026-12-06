# Prototype : moteur de règles

Moteur de jeu complet en C# pur, sans dépendance à Unity ni au réseau. Il sera branché dans le projet Unity (Netcode for GameObjects, hôte qui fait autorité) : l'hôte fait tourner ce moteur, les clients envoient des intentions et reçoivent seulement les événements qu'ils ont le droit de voir.

## Contenu

- `Rules/` : le moteur (netstandard2.1, C# 9, compatible Unity). Le `Deck.Rules.asmdef` (sans référence au moteur Unity) permet de copier le dossier tel quel dans `Assets/_Project/Scripts/Rules`.
  - `Definitions/` : les données (cartes, effets, monstres, classes, rencontres, chapitres, objectifs du traître, améliorations). Elles deviendront des ScriptableObjects.
  - `Runtime/Combat.cs` : combat simultané à 4, effets composables, créatures, équipements, réactions, marques, provocation, RNG avec graine.
  - `Runtime/Shadows.cs` : pouvoirs du traître (Murmure, Maléfice, Siphon, Faux pas) et monstre Ombre qui produit les mêmes effets, avec le même texte anonyme.
  - `Runtime/Run.cs` : une partie de 2 chapitres (2 combats, camp secret, boss), récompenses, Forge, Veille.
  - `Runtime/Game.cs` : le traître : tirage secret, objectifs cachés, corruption, vote, repenti, nouveau traître, révélation de fin.
  - `Content/Prototype.cs` : le contenu (4 classes, 9 cartes de départ et 6 récompenses chacune, 3 malédictions, 5 monstres dont l'Ombre et un boss, 8 objectifs).
  - `Bots/` : bot au hasard, bot glouton, bot de partie (alliés et traître) pour tester et équilibrer.
- `Rules.Tests/` : 61 tests xUnit.
- `Sim/` : simulations en console.

Chaque événement a une visibilité : public, privé (un seul joueur) ou hôte seul. `Combat.VisibleTo(events, joueur)` donne ce qu'un joueur a le droit de voir. Le rôle du traître, ses objectifs et l'auteur des sabotages ne sortent jamais de l'hôte avant l'écran de fin.

## Règles chiffrées (valeurs de départ)

| Réglage | Valeur |
| --- | --- |
| Main, énergie | 4 cartes, 3 énergies par tour |
| Monstres selon le nombre de joueurs | +70 % de PV et +30 % de dégâts par héros en plus |
| Force des chapitres | 100 % puis 105 % |
| Charges du traître | 3 par combat, 1 pouvoir par tour |
| Seuil de corruption | 10 |
| Corruption au vote | +1 par voix sur un innocent, +2 si le traître n'est pas démasqué |
| Repos au camp | 30 % des PV max |
| Souiller | -5 PV max pour tout le monde |

## Équilibrage simulé (4 joueurs, 500 parties)

Sans traître, les bots gloutons gagnent 99 % des parties : le danger vient du traître. Avec un traître bot, le résultat dépend du « flair » des alliés au vote (probabilité de voter pour le vrai traître) :

| Flair des alliés | Traître gagne | Démasqué au 1er vote |
| --- | --- | --- |
| 20 % | 89 % | 9 % |
| 40 % | 75 % | 21 % |
| 60 % | 55 % | 39 % |
| 80 % | 35 % | 64 % |

Les bots ne jouent pas comme des humains : ces chiffres servent à vérifier que mieux déduire fait gagner, pas à fixer l'équilibrage final. Le playtest décidera.

## Lancer

Avec le SDK .NET 8, dans ce dossier :

```
dotnet test Rules.Tests
dotnet run --project Sim -- traitre 4 500
dotnet run --project Sim -- partie 4 500
dotnet run --project Sim -- combat 4 500
```
