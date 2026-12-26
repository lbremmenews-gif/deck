# Vidéos verticales pour TikTok, YouTube Shorts et Reels

Tout se fabrique ici, sans Unity ni PC : les dessins sont tracés par programme (canvas), le jeu est filmé par la « caméra du nuage » (le vrai code du jeu qui tourne sous Linux), le son est monté par un script. Format : 1080 x 1920, 60 images par seconde, H.264, AAC, -16 LUFS (crête -2 dBTP).

Les vidéos finies sont dans `/mnt/project-files/reseaux/videos/<en|fr>/` ; les mêmes sans musique sont dans `sans-musique/`, pour poser dessus un son à la mode du réseau.

## Avant de commencer

`. ./env.sh` dit où se trouvent les trois dossiers dont l'atelier a besoin (à adapter) :

| Variable | Ce que c'est |
|---|---|
| `TRAILER` | `Docs/steam/trailer` de la branche `claude/project-thread-wz5vjs` (dessins des héros, polices) |
| `VFX` | `Docs/maquette-vfx` du jeu (cartes de tarot, héros) |
| `UNITY` | `Unity/Assets/_Project` du jeu à filmer |
| `PRISES` | où ranger les images filmées (`~/film/v`) |
| `VOIX` | où ranger les enregistrements (`~/film/voix/<langue>/`) |

La caméra se compile avec `DEPOT=<dépôt du jeu> ./compile.sh` dans `Docs/outils/camera-du-nuage` (17 s). Sans `DEPOT`, elle ne trouve pas les règles du jeu.

Les vidéos de jeu pur et les films 18, 19 et 26 ont besoin de sept plans de plus : copier `camera/Plans.Reseaux.cs` à côté des autres plans de la caméra avant de compiler, puis filmer avec `CAMERA=<dossier de cette caméra> ./filme.sh …`. Ne jamais recompiler pendant qu'elle filme.

| Plan | Ce qu'il joue |
|---|---|
| `Couloir` | le mini-jeu de la statue : qui regarde, quand chacun cligne, à quelle distance elle est (film 31) |
| `Salon` | le mini-jeu du salon : ce qui change dans le noir, ce que chacun dit et vote (film 32) |
| `Tour` | un combat contre un gardien, coup par coup : la main, l'énergie, les points de vie, la souris, la révélation du possédé (film 33) |
| `EvtVote` | un événement du jeu et le vote de chacun (film 24) |
| `TroneFort` | le combat final, où l'un des quatre tient le boss, avec de la Force en plus (`--force 5`) pour que ses coups se voient (films 18 et 19) |
| `ReveleQui` | la Révélation avec le possédé qu'on veut (`--possede 0 --vu 2`), film 18 |
| `Zone` | le mini-jeu de la Zone 51 : qui court, quand la lumière s'allume, qui crie, où regarde la caméra (film 26). `--ordre "30:court/|34:lumiere|150:cam/7.6/836/=800"` se compte en images : l'image, deux points, le geste |

Mémoire et disque : un seul grand tournage à la fois (sinon Linux arrête le programme sans rien dire), jamais pendant un calcul ; après une compilation, arrêter le serveur `VBCSCompiler`, qui garde 1 Go. Un film calculé laisse environ 1 Go d'images dans `/tmp/videos/images/` : les effacer une fois la vidéo contrôlée.

## Les fichiers

- `films/NN-nom.js` : un fichier par vidéo. `V.films.<nom> = { images, dessine(c, f, langue), sons(), musique(), voix(), jeu() }`.
- `socle.js` : le format, les héros, les textes, les prises du jeu. `shorts.js` : ce qui sert aux shorts racontés (répliques, sous-titres mot à mot, faux commentaires, gros plans des héros, panoramiques). `blocs.js` : le faux moteur de jeu en blocs gris. `chats.js` : les cartes en chats.
- `troupe.js` : les personnages des vidéos 12 à 22 dans le trait des héros (le Diable, Mamie, Salem en grand), les yeux d'anges, les fioles, les vrais décors des événements (`V.decor`).
- `souhait.js` : la fin de chaque vidéo, le nom, « 4 joueurs, 1 traître » et le bouton « wishlist » cliqué pendant qu'un personnage le demande (`V.appel`, `V.souhait`). Le mot « Steam » est écrit, jamais son logo. À publier seulement une fois la page Steam en ligne.
- `aligne.py` : découpe tout seul un enregistrement où plusieurs scènes se suivent, à partir du texte (`voix/textes/`).
- `atelier.js` charge aussi les vrais dessins du mini-jeu du tricycle sous le nom `tc_…` (film 20).
- `prises.txt` : la liste des prises du jeu (taille, cadre, fenêtres d'images, scène et gestes).
- `voix/<short>.<langue>.txt` : où couper chaque réplique dans l'enregistrement, sa vitesse et ses sous-titres. `voix.py` en fait les sons et le `.json` lu par le film.

Les enregistrements bruts (voix, musiques) sont gardés dans `/mnt/project-files/reseaux/videos/atelier/` : les recopier dans `~/film/voix` et `~/film/mus` sur une machine neuve. Les images filmées se refont avec `filme.sh`.

## Les formats qui resservent

- **L'appel entre amis** (film 26) : quatre webcams en haut, le jeu en dessous, celui qui parle prend de la place, un gros plan plein écran sur chaque blague. Il marche avec n'importe quel mini-jeu : changer les prises (`P`), ce que fait chacun (`FAIT`) et les mines (`K`).
- **Le débat** (films 21 à 24) : une deuxième voix attaque, le développeur répond, trois crans, une chute sans voix.
- **Le classement** (film 25) : un narrateur solennel, quelqu'un qui le coupe, un compteur qui monte.
- **La troupe** (films 12 à 22, la recette de Vedinad suivie à la lettre) : 0 à 2 s, quelqu'un attaque « ton jeu » ; 2 à 4 s, le développeur réagit ; avant 8 s, le jeu en une phrase ; trois crans qui montent ; un noir ; une chute sans voix ; l'appel collé à la blague. Un plan toutes les 1,4 s, 28 à 38 s en tout. Modèles à copier : `18-boss.js`, `20-tricycle.js`.
- **Le jeu pur** (films 31 à 33) : aucune voix, le vrai jeu, une règle écrite en gros, une trahison à la fin.

Le costume de cactus se pose sur n'importe quel héros : `V.cactus` dans un cadre, `V.cactusEn` en plein écran (`net: 1.5`).

## Fabriquer ou refaire une vidéo

```
./filme.sh en s_vote                      # une prise en grand (30 à 100 s) ; ESSAI=20 pour une planche en 8 s
python3 voix.py 23-sabotage fr            # coupe les voix, écrit les temps
LANGUE=fr BROUILLON=1 node atelier.js planche sabotage 48 12 170     # planche de contrôle dans /tmp/videos
./video.sh sabotage fr                    # rend, mixe, encode (4 min) ; SON=1 pour refaire seulement le son
node atelier.js manque salon              # les images du jeu dont le film a besoin et qui ne sont pas filmées
AJOUT=112-118 ./filme.sh fr p_salon       # filme seulement ces images-là, en plus
python3 controle.py video.mp4             # format, niveau, images manquantes, noirs, arrêts sur image, éclairs
DE=108 A=155 ./video.sh sabotage fr       # ne refait que ces images-là
./raccord.sh sabotage fr                  # ne refait que la fin (le bouton), sans rien recalculer d'autre
python3 controle.py son *.mp4             # dit si le son est tout de suite au bon niveau, et s'il y reste
```

Les films s'accrochent aux répliques (`t.vote`, `fin.rat`) et aux groupes de mots (`mot('taper', 1)`) : si une voix change de durée, tout se décale tout seul. Une traduction doit donc garder le même nombre de groupes par réplique ; sinon, le dire dans le film avec `L(3, 4)`.

`son.py` affiche une ligne « clarté » : l'écart entre la voix et tout le reste, en décibels, réplique par réplique. Sous 8, on n'entend pas bien le texte : baisser ou décaler les bruits à cet endroit.

Dans `prises.txt`, un cadre s'écrit `image:x/y/zoom` ; la caméra voit 1920 / zoom points de large, et jamais plus de 1080 de haut : une prise en 1080 x 1920 demande un zoom d'au moins 3,16. Plusieurs cadres séparés par des virgules font une coupe franche à l'image dite.

## Le mixage

Demande de Loïc : « que ce soit direct le son au bon niveau, pas trop faible ou trop fort ». Toutes les vidéos sortent donc à -16 LUFS, crête -2 dBTP, chaque réplique à -17 LUFS, la musique et les bruits creusés sous les voix. `controle.py son` écrit « À REVOIR » si le départ (de 0,4 à 1,4 s) sort de -20 à -13 LUFS, si un coup dépasse -11, ou si trois secondes descendent sous -23.

## Les couvertures

`./couvertures.sh fr` sort une couverture par vidéo (1080 x 1920, au nom de la vidéo) et la grille telle qu'un téléphone la montre. Elles sont dans `films/90-couvertures.js` : une image reprise d'un film, débarrassée de ses mots, et un titre de deux à quatre mots. Une vidéo neuve : ajouter une ligne à la liste `COUV`. TikTok et Instagram coupent la grille en 3:4 : l'essentiel tient entre y = 240 et y = 1680. Les finies sont dans `/mnt/project-files/reseaux/videos/couvertures/<en|fr>/`.

## Le poids

`video.sh` plafonne le débit pour qu'aucun fichier ne dépasse 62 Mo : l'application TikTok d'Android refuse au-delà de 72 Mo. Ne pas retirer ce plafond, les vidéos de plus de 45 s montaient à 87 Mo.

## La page pour tout regarder

La page à montrer, avec les vingt-deux vidéos : https://claude.ai/artifact/5SMyXjUbQzki5dUJFrDGrq. Loïc l'a rendue publique et y fait ajouter les nouvelles vidéos (il l'a demandé le 26 décembre). Deux autres existent encore : les 12 à 22 seules, privée, https://claude.ai/artifact/3YdKm84Fmhokf3y5vPXsLf, et les 01 à 11 d'avant le nouveau mixage, publique, https://claude.ai/artifact/RjhjbrVjrUEJ7fec5KnBuS. Une page publique ne change qu'avec l'accord de Loïc.

Leur source est `page/index.html`, avec les vingt-deux vidéos dans la liste `V`, rangées par numéro, de 01 à 22 (Loïc, 26 décembre : « il sont pas dans l'ordre dans la page »). L'ordre de publication est dans le document des textes : 14, 12, 03, 06, 19, 10, 13, 20, 22, 07, 16, 04, 18, 11, 15, 08, 09, 21, 05, 17, 01, 02. `./page.sh ~/page-videos` prépare la page entière (copies légères en 720 x 1280, vignettes, polices) ; `./page.sh ~/page-suite 12 13 14` n'y montre que ces vidéos-là. Une vidéo neuve : d'abord sa ligne dans `V`. L'envoi se fait en plusieurs fois, 64 Mio au plus chacune, dans la même page ; seuls les fichiers neufs sont à envoyer, `index.html` en dernier pour que la page ne nomme jamais une vidéo absente. Une page entière pèse 256 Mio au plus, et les vingt-deux vidéos en font 246 : à la prochaine, monter `crf` d'un cran dans `page.sh` (réglage `REGLAGE`, une vingtaine de minutes pour tout refaire) ou ouvrir une deuxième page. Les vidéos livrées, elles, ne changent pas. La mention « Nouvelle » va aux numéros à partir de `NEUVES`, dans `page/index.html`.

## Le jeu trafiqué

`./truque.sh` fabrique deux copies du jeu où seules des images changent (toutes les cartes en chats, la tête du Hibou partout). On filme avec `JEU=$HOME/film/jeux/chats/ ./filme.sh …`. Le vrai jeu n'est jamais touché.

Options utiles de la caméra pour ces mises en scène : `--forge 9999`, `--pv 300000,90`, `Proces --accuse N --retour M --possede N` (qui est accusé, pour qui il vote, qui est vraiment possédé : le verdict en dépend).

## Les voix

Higgsfield, modèle `elevenlabs_v4`, un dialogue entier par génération (environ 5 crédits par short) : Hibou « John », Crapaud « Sterling », Rat « Miles », Serpent « Vesper », le Paradis et le Lecteur « Gideon », Mamie « Nora », le Diable « Alistair ». Les cris sont souvent incompréhensibles : vérifier par reconnaissance de la parole, et changer de mot plutôt que d'insister (« Fuyez ! » est devenu « On se tire ! »).

## Contrôler

`video.sh` s'arrête si une image du jeu manque : sans ça, elle sort en violet dans la vidéo. `controle.py` se passe sur le fichier fini. Il doit dire -16 LUFS, -2 dBTP, « bon niveau », aucune image manquante, et jamais plus de trois éclairs par seconde.

## Ce qu'il ne faut pas faire

- Pas de trait qui tremble tout seul : les graines de hasard sont fixes.
- Pas de plan fixe qui zoome lentement, pas de travelling avant-arrière.
- Rien d'important au-dessus de y = 120, sous y = 1600, ni à droite de x = 960 entre y = 900 et y = 1600 : les boutons des réseaux passent par là.
- Pas de Poisson ni de Chien (héros à débloquer), pas de date plus précise que « début 2027 », pas de faux chiffres présentés comme vrais.
