# L'essai au clic, sans le PC

Fait passer le vrai essai au clic du jeu (`UI/ClickTest.cs`, celui de `-deck-click-test`) sur une machine Linux, sans Unity ni carte graphique :
la souris de l'essai clique, les robots jouent, chaque contrôle s'écrit dans le journal et chaque photo est peinte. Le PC de Loïc chauffe : tout ce
qui passe ici n'est plus à lancer chez lui.

- `clic.sh <nom> [lots] [options]` compile le jeu de ce dépôt puis lance l'essai. Exemples : `./clic.sh mj MJ`, `./clic.sh deux MJ -deck-mj sacre,borgne`,
  `./clic.sh mj5 MJ -deck-seed 5` (un autre possédé, un autre tirage), `./clic.sh tout` (l'essai complet).
- Il affiche le compte, puis les échecs à regarder. Journal : `/tmp/clic-du-nuage/<nom>.log`. Photos : `/tmp/clic-du-nuage/<nom>/photos` (du JPEG sous un nom en `.png`).
- Une autre version du jeu : `DEPOT=/autre/depot ./clic.sh …`, utile pour savoir si un échec existait déjà avant un changement.
- Il faut .NET 8 et la **caméra du nuage** (`Docs/outils/camera-du-nuage`, le petit moteur qui remplace Unity). Si elle n'est pas dans ce dépôt, le script la
  prend dans la branche `claude/project-thread-wz5vjs`, et dit quoi taper si elle manque. Il travaille sur une copie : la caméra elle-même n'est pas touchée.
- `adapte.py` ajoute à cette copie ce que l'essai demande en plus (souris et clavier virtuels, photos, volume qui sort) ;
  `Plans.Clic.cs` lance le jeu comme le fait le jeu exporté.

Vitesse : un mini-jeu prend une vingtaine de secondes, un lot de une à trois minutes. Deux ou trois essais à la fois, pas plus (2 à 4 Go de mémoire chacun).

## Ce qu'il ne dit pas

Ce n'est pas Unity. Une bêta se vérifie encore une fois sur le PC, mais en court : le démarrage, un combat, un mini-jeu, le jeu à deux machines.

- Les effets sur l'image entière (`ImageFx`) ne passent pas : deux échecs attendus au lot PO, que le script met à part.
- Les films ne se jouent pas : les lots A et G (`-deck-films`) restent pour le PC.
- Pas de vrai son : « on l'entend vraiment » veut dire ici qu'une musique joue avec un volume au-dessus de zéro.
- L'heure avance d'un soixantième de seconde par image, quel que soit le temps de calcul : un essai donne toujours le même résultat, mais deux gestes que
  sépare un long calcul sur le PC se suivent ici sans attendre.
- `Deck/Possession` et `Deck/AngelEyes` sont peints en blanc, et la vitesse d'affichage ne se mesure pas.
