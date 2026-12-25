# La caméra du nuage

Fait tourner le vrai jeu (code `UI`, `Authority`, `Rules`, `Vfx` du dépôt, sans une ligne changée) sur une machine Linux sans Unity ni carte graphique,
et le filme image par image. Un petit moteur maison remplace Unity : objets et composants, canevas, TextMeshPro, souris, et les shaders du jeu
(`CardInk`, `LivreImage`, `PowerVfx`…) traduits en SkSL pour SkiaSharp. Le résultat a été comparé à l'œil aux captures du PC de la bêta 14 : presque identique.

Ce n'est pas une capture de Unity : le dire quand on s'en sert.

- `compile.sh` : compile (.NET 8, paquet SkiaSharp 3.116.1) avec le jeu de ce dépôt. Pour filmer une autre version : `DEPOT=/autre/depot ./compile.sh`, puis `JEU=/autre/depot/Unity/Assets/_Project/` devant les commandes.
- `rapide.sh <plan> <nom> [options]` : essai léger d'un plan, une planche de vignettes.
- `essais.sh <fichier>` : plusieurs essais à la fois, une ligne « nom|plan options ».
- `image.sh <plan> <nom> "<n1 n2>"` : quelques images en plein format.
- `tourne.sh <plan> <nom> [options]` : tourne le plan en 1920 x 1080 à 60 images par seconde (quatre caméras en parallèle, environ 5 images par seconde en tout),
  avec la liste des sons joués par le jeu (`.sons.tsv` : image, seconde, son, volume, hauteur, retard, genre, fichier) et les repères (`.reperes.tsv`).
- `prise.sh`, `tournage.sh`, `prises.txt` : les prises du trailer Steam, rangées image par image en anglais et en français pour `Docs/steam/trailer`.
- `refilmer.sh <prise> <langue> <a-b>` : retourne seulement quelques images d'une prise, quand un mot a changé dans le jeu.
- `locart.py` : les mots peints dans les images (`UI/LocArt.cs`) se copient avec la carte graphique ; `compile.sh` en écrit une version pour Skia (`LocArt.cs`, hors du dépôt).
- `Plans*.cs` : les plans. `Regie.cs` : met une vraie partie dans l'état voulu (combat, main, vies, possédé). `Cadre` (dans `Programme.cs`) : cadrages, coupes, secousses.

Options utiles : `--langue en`, `--cadre x/y/zoom`, `--souris x/y` (la range hors du plan), `--propre` (sans les bandeaux de papier du haut),
`--cherche mot` (dit à quelles images et à quel endroit ce mot est écrit à l'écran ; les mots peints dans les images n'y sont pas),
`--robot 1` (dans un mini-jeu, le robot du jeu tient la souris), `--joue "…"` (la partition : `@n` attend l'image n, `carte:cible`, `tous`, `autres`, `anges`, `zx/y/zoom`).
Exemple sans rien écrire : `dotnet bin/Release/net8.0/nuage.dll Jeu --rencontre ch3_boss --heros crapaud --main epee,langue --joue epee:0 --forge 80 --pv 260`.

Pas traduits : `Deck/Possession` et `Deck/AngelEyes` (blancs à l'écran). Les films (`FilmPlayer`) ne se jouent pas : ils se rendent avec `Docs/maquette-vfx/cinematiques`.
