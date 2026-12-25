# L'atelier du trailer Steam

Le trailer de 92,5 s et les neuf petites vidéos de la page, en code : 1920 x 1080, 60 images par seconde, 144 temps par minute. **Un temps = 25 images**, toutes les durées des scripts sont en temps.
Trois matières : le vrai jeu filmé par la caméra du nuage (`Docs/outils/camera-du-nuage`), des plans dessinés en code dans le trait du jeu, une bande-son montée par un script.

## Les fichiers

- `atelier.js` : ouvre un Chromium (Playwright), charge le moteur des cinématiques du dépôt puis les fichiers ci-dessous, sort des images. Ses commandes sont en tête du fichier.
- `base.js` : le temps, les prises du jeu, les lettres. `plan.js`, `dessins.js`, `heros.js`, `melchi.js` : l'œil, les yeux, le fil, les quatre héros, Melchisedec.
- `actes1.js`, `actes2.js`, `actes3.js` : le montage, dans l'ordre. `gags.js`, `neufs.js` : tricycle, Backrooms, pilules, île, soucoupe. `decors.js` : découpe les décors du jeu dans `pieces/`.
- `boucles.js` : les petites vidéos de la page. Avec `LENT=1.5`, la version ralentie, celle que Loïc a retenue le 25 décembre (« La version ralentie est top », puis, après avoir vu les neuf nouvelles scènes : « Je prefere les anciennes ralenties »).
- `monte_neuves.py` : neuf autres petites vidéos, faites de scènes du jeu qui ne sont pas dans le trailer (tournées par `camera-du-nuage/neuves.sh`). Non retenues pour la page ; bonnes pour Discord ou les réseaux.
- `rendre.sh`, `refaire.sh`, `encoder.sh`, `recoller.sh`, `boucles.sh` : images, morceaux à refaire, fichier final, fichier final dont seule la fin a changé, petites vidéos.
- `pieces.py <en>` : les cartes de `pieces/` avec leur nom dans la langue du film (`pieces_en/`), prises dans les mots peints du jeu.
- `apercu.py` : la page web qui montre le trailer et la description avec ses petites vidéos à leur place (`python apercu.py <dossier steam du projet> <sortie>`). `comparer.py` : la même page avec une barre en bas qui change les petites vidéos sur place, pour comparer des versions.
- `son/` : `mixe.py`, `evenements.tsv`, `NOTES.md`.

Tous les textes sont écrits en deux langues au même endroit : `L('anglais', 'français')`.

## Refaire

Il faut Node avec Playwright, Python avec numpy et scipy, ffmpeg, et les prises du jeu.
Chemins par défaut, à changer par variables d'environnement : prises dans `~/film/prises` (`PRISES`), musiques dans `~/film/mus` (`MUSIQUE`), images dans `~/rendu` (`RENDU`).
Les deux musiques et les prises déjà tournées ne sont pas dans le dépôt : elles sont dans les fichiers du projet, `steam/trailer/atelier/`. Le script `deballer.sh` qui les accompagne les remet en place. Sans elles, retourner les prises avec `Docs/outils/camera-du-nuage/tournage.sh` (listes `prises*.txt`, environ 8 minutes par prise).

1. Regarder : `LANGUE=fr node atelier.js temps "18.5,21.6,30" 3 640` → `out/planche.jpg`.
2. Si une scène filmée a changé de place ou de vitesse : `./carte.sh`, puis `python son/mixe.py --mesure`. Les sons écrits à la main se déplacent dans `son/evenements.tsv`.
3. `./rendre.sh en` et `./rendre.sh fr` (environ 4 minutes par langue sur quatre cœurs), ou seulement les morceaux touchés : `./refaire.sh "en fr" "68-76 186-190"`.
4. `./encoder.sh fr trailer-fr.mp4`, environ 10 minutes. Si seule la fin a changé : `./recoller.sh fr ancien.mp4 5150 trailer-fr.mp4` garde l'ancien fichier jusqu'à l'image 5150 (une image clé) et n'encode que la suite, en 40 secondes.
5. `./boucles.sh` : les petites vidéos en MP4, WebM et GIF, dans les deux langues. Une seule : `LANGUES=en ./boucles.sh 6-boss`.
   La version ralentie (la bonne) : tourner d'abord les prises au ralenti, `../../outils/camera-du-nuage/lent.sh fr` puis `lent.sh en`, et enlever les images figées du tricycle : `defige.py tricycle fr 198:146 390:90` (de même en `en`). Ensuite :
   `LENT=1.5 PRISES=~/film/lent RENDU=~/rendu/lent SORTIE=~/rendu/lent/petites-videos CRF=26 CRF_WEBM=45 ./boucles.sh`. `2-combats` est la plus lourde : `GARDE=1 CRF=28 CRF_WEBM=50 IPS_GIF=12 COULEURS_GIF=80` la garde sous 5 Mo, et son GIF sous 10 Mo (Discord).
   Les nouvelles scènes : `camera-du-nuage/neuves.sh fr`, puis `python monte_neuves.py fr ~/rendu/neuf`.
6. Un mot a changé dans le jeu : `Docs/outils/camera-du-nuage/refilmer.sh` retourne les seules images où il se voit (les sons ne bougent pas), puis `refaire.sh` et `recoller.sh`. Vérifier avec `--cherche mot` qu'il ne reste nulle part.

Dans la version anglaise, les noms des cartes et les panneaux sont ceux du jeu traduit (`UI/LocArt.cs`, `Resources/Peints`) : filmer avec une version du jeu qui les a (25 décembre au soir, ou après).
Pour les cartes de héros dans Seau et Midsommeil, il faut en plus que `Docs/outils/langue/peints/refaire.py` soit passé après la réunion des branches. Le 25 décembre, ce n'était pas fait :
les quatre `mini_seau_heros_*.png` anglaises ont été dessinées par `minijeuxkit.js` (`ONLY=seau_heros LANGUE=en CARTES=… node -r traduire.js`) et mises à la place des françaises le temps de la prise.

## Règles suivies

- Pas d'image fixe zoomée, pas d'éclair blanc plein écran, pas de voix, lisible sans le son.
- Tout ce qui ressemble au jeu EST le jeu : son code, ses règles, filmé image par image sans Unity. Les plans dessinés ne se font jamais passer pour lui. Deux retouches seulement (`TR.retouches`) : les deux phrases de la gueule noire, reposées pour rester lisibles (`actes2.js`, `actes3.js`).
- Un texte reste à l'écran au moins 0,3 s + 0,045 s par lettre, à partir de son premier mot (retour de Loïc du 25 décembre : quelques textes passaient trop vite).
- Une vidéo de la description Steam dure 12 s au plus et pèse moins de 5 Mo, 15 Mo en tout pour la page (doc Steamworks, « store/page/assets », lue le 25 décembre).
- Les petites vidéos sont plus lentes que le trailer (retour de Loïc du 25 décembre : « trop rapide »). Pour ralentir, filmer plus d'images (`--ips 90`), jamais étirer ni répéter celles qu'on a.
- Les trois indices sont vraiment dans l'image dès le premier passage.
