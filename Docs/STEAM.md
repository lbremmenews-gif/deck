# Melchisedec sur Steam

État du 21 décembre 2026 (branche `claude/project-thread-3v9wct`).

## Ce qui est branché

- **Steamworks.NET 2025.165.0** (licence MIT), rangé dans `Unity/Packages/com.rlabrecque.steamworks.net` : rien à installer sur le PC.
- **Numéro d'essai 480** (« Spacewar », l'application de test de Valve) dans `Unity/steam_appid.txt`, recopié à côté de `Melchisedec.exe` à chaque build (`Editor/SteamAppIdCopy.cs`). Les amis qui essaient le jeu apparaissent « en jeu sur Spacewar » : c'est normal tant que le jeu n'a pas son numéro.
- **Le jeu en ligne ne change pas** : une table Unity par relais, qu'on rejoint avec son code. Steam ne fait que **porter ce code** :
  - l'hôte crée une table → un **salon Steam entre amis** s'ouvre avec le code dedans ;
  - un ami clique « Rejoindre la partie » dans sa **liste d'amis Steam**, ou accepte une **invitation** → le jeu lit le code et rejoint ;
  - à la table, **INVITER UN AMI** ouvre la fenêtre d'invitation de Steam (Maj+Tab), ou la liste d'amis du jeu si l'overlay n'est pas là ;
  - l'hôte peut passer sa table en **TABLE PUBLIQUE** ; « Rejoindre une table » → **PARTIES PUBLIQUES (STEAM)** liste les tables ouvertes (même version du jeu, pas encore lancées).
  - Sans Steam (Steam fermé, essais automatiques `-deck-…`), tout marche comme avant avec le code.
- **Le nom Steam** sert de nom à la table tant que le joueur ne s'en est pas donné un.
- **Succès** : 11 succès (liste ci-dessous), gardés aussi dans `succes.txt` (dossier de données du jeu) et envoyés à Steam au lancement suivant s'ils ont été gagnés sans Steam. Avec le numéro 480, seuls deux succès de Spacewar servent de témoins (Première page → « ACH_TRAVEL_FAR_SINGLE », Les Restes l'emportent → « ACH_WIN_ONE_GAME »).
- **Sauvegarde d'une partie en cours** (solo et en ligne, côté hôte) : `partie_solo.sav` et `partie_en_ligne.sav`, réécrites toutes les 3 secondes, effacées à la fin de la partie. Billet « UNE PARTIE T'ATTEND » sur l'accueil (solo) et sur « Jouer à plusieurs » (en ligne). En ligne, l'hôte rouvre une table avec un nouveau code ; chaque ami revenu retrouve son héros par son nom ; ceux qui ne reviennent pas peuvent être confiés au robot (menu Échap). Principe : la graine et la liste des gestes (`Authority/GameJournal.cs`), la partie est rejouée en un instant à la reprise. Une sauvegarde ne se relit qu'avec la même version du jeu. Vérification hors Unity : `dotnet run -c Release --project Prototype/AuthorityCheck -- sauvegarde 16 carte` et `sauvegarde-ecrire` / `sauvegarde-lire`.

## Le jour où Loïc a sa page Steamworks (100 $)

1. Mettre le numéro du jeu dans `Unity/steam_appid.txt` et dans `SteamService.RealAppId` (`UI/SteamService.cs`).
2. Créer les succès sur la page Steamworks (Stats & Achievements), avec ces noms d'API exactement :

| Nom d'API | Nom affiché | Comment l'obtenir |
| --- | --- | --- |
| PREMIERE_PARTIE | Première page | Finir une partie. |
| VICTOIRE_RESTES | Les Restes l'emportent | Battre Melchisédech avec la table. |
| VICTOIRE_POSSEDE | Le pain est servi | Gagner en étant le possédé. |
| EXORCISTE | Délivrance | Démasquer le possédé au tribunal. |
| POISSON | Le bocal | Débloquer le Poisson. |
| CHIEN | Sous la table | Débloquer le Chien. |
| COUP_DU_SIECLE | Le coup du siècle | Faire le plus gros coup de la partie. |
| MOULIN | Le moulin | Jouer le plus de cartes en un tour dans la partie. |
| EN_LIGNE | Autour de la table | Finir une partie en ligne avec des amis. |
| QUATRE_HEROS | Toute la ménagerie | Gagner avec le Rat, le Crapaud, le Hibou et le Serpent. |
| TOUTES_PAGES | Le Livre ouvert | Ouvrir toutes les Pages du Livre. |

3. Avec le vrai numéro, un ami qui clique « Rejoindre » sans avoir lancé le jeu le verra démarrer tout seul (avec 480, le jeu doit déjà être ouvert chez lui).
4. Plus tard, si on veut se passer du relais Unity : remplacer le transport par celui de Steam (Steam Networking Sockets). Pas nécessaire pour sortir.
