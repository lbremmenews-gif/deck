# Tous les écrans, dans chaque langue, sans le PC

Un texte plus long qu'en français sort de sa boîte, en touche un autre ou devient trop petit. Cet outil joue l'essai au clic du jeu (`UI/ClickTest.cs`)
sous Linux, sans Unity, et note ce que chaque écran montre : chaque texte, ses mots affichés, sa place, sa taille. Il compare ensuite la langue au français
et ne sort que ce qui est nettement pire.

```
cd Docs/outils/langue/ecrans
git fetch --depth 1 origin claude/project-thread-wz5vjs    # une fois : la caméra du nuage, le petit moteur qui remplace Unity
./ecrans.sh compile                                        # une à deux minutes
./ecrans.sh lots fr; ./ecrans.sh lots de                   # une dizaine de minutes par langue, tous les lots ; ou quelques-uns : lots de S FO MJ
python3 compare.py de                                      # les défauts, du pire au moindre ; ou quelques lots : compare.py de S FO MJ
./ecrans.sh voir de FO 4152                                # peint ce que compare.py nomme « FO/suivi/004152 n4152 »
./ecrans.sh voir de FO - 52                                # peint la photo de l'essai « FO/avis/… n52 »
```

- **Après un changement des tables seulement**, pas besoin de recompiler : le jeu les lit dans le dépôt. Relancer les lots touchés.
- **Lire compare.py** : beaucoup de lignes sont sans gravité (une animation prise au vol, un texte posé exprès sur une image), surtout au lot O, une partie entière
  jouée au hasard. Regarder l'image avant de corriger.
  Le remède, dans l'ordre : une traduction plus courte, puis la boîte du texte, jamais une phrase coupée.
- **Les restes de français** : le jeu les écrit à la fin de chaque lot dans `<langue>/<lot>/langue_manquants.txt`, comme chez un joueur.
- `releve.patch` ajoute le relevé à la caméra du nuage (surtout `Releve.cs`). Il est fait pour la version écrite dans `ecrans.sh`.
- L'essai au clic lui-même, avec ses photos et la partie en ligne : `Docs/outils/clic-du-nuage` (fil des mini-jeux).

Ce qu'il ne dit pas : ce n'est pas Unity. Les films ne s'y jouent pas, et les effets sur l'image entière non plus (deux échecs attendus au lot PO).
