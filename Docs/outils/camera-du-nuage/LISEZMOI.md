# La caméra du nuage

Fait tourner le vrai jeu (code `UI`, `Authority`, `Rules`, `Vfx` du dépôt, sans une ligne changée) sur une machine Linux sans Unity ni carte graphique,
et le filme image par image. Un petit moteur maison remplace Unity : objets et composants, canevas, TextMeshPro, souris, et les shaders du jeu
(`CardInk`, `LivreImage`, `PowerVfx`…) traduits en SkSL pour SkiaSharp. Le résultat a été comparé à l'œil aux captures du PC de la bêta 14 : presque identique.

Ce n'est pas une capture de Unity : le dire quand on s'en sert.

- `compile.sh` : compile (.NET 8, paquet SkiaSharp 3.116.1). Le chemin du dépôt est dans `nuage.csproj` (`<Depot>`).
- `rapide.sh <plan> <nom> [options]` : essai léger d'un plan, une planche de vignettes.
- `essais.sh <fichier>` : plusieurs essais à la fois, une ligne « nom|plan options ».
- `tourne.sh <plan> <nom> [options]` : tourne le plan en 1920 x 1080 à 60 images par seconde (quatre caméras en parallèle, environ 5 images par seconde en tout),
  avec la liste des sons joués par le jeu (`.sons.tsv`) et les repères (`.reperes.tsv`).
- `Plans*.cs` : les plans. `Regie.cs` : met une vraie partie dans l'état voulu (combat, main, vies, possédé). `Cadre` (dans `Programme.cs`) : cadrages, coupes, secousses.
- Exemple sans rien écrire : `nuage Jeu --rencontre ch3_boss --heros crapaud --main epee,langue --joue epee:0 --forge 80 --pv 260`.

Pas traduits : `Deck/Possession` et `Deck/AngelEyes` (blancs à l'écran). Les films (`FilmPlayer`) ne se jouent pas : ils se rendent avec `Docs/maquette-vfx/cinematiques`.
