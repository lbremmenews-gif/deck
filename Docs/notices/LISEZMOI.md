# Les notices du zip des amis

Le mode d'emploi livré avec chaque bêta, dans les sept langues : `fr.txt`, `en.txt`, `es.txt`, `it.txt`, `de.txt`, `ru.txt`, `zh.txt`.

**À chaque bêta**, une fois le jeu fabriqué (la version est lue dans `Resources/build.txt`), depuis la racine du dépôt :

    dotnet run -c Release --project Prototype/Sim -- notices <dossier du zip>

Le dossier reçoit `LISEZ-MOI.txt` (français), `README.txt` (anglais) et `README (DE ES IT RU ZH)` (les cinq autres). Les pages de
« Comment jouer » sont ajoutées à la fin de chaque notice, telles que le jeu les affiche : il n'y a plus de `COMMENT_JOUER.txt` à joindre.

**Pour changer un texte** : le changer dans les sept fichiers. Le nom d'un bouton s'écrit `[[JOUER À PLUSIEURS]]`, en français, même dans
les autres langues : le mot du jeu prend sa place. `[[version]]` devient la version écrite sur l'accueil, `[[bêta]]` le titre
de la dernière page des nouveautés (`TitleMenu.Notes.cs`). L'essai
`Les_notices_du_zip_nomment_les_boutons_du_jeu` (LanguesTests) prévient quand un bouton a changé de nom.
