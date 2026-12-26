# Les pages du jeu sur YouTube, TikTok, Instagram et X

Les images et les textes des pages de Melchisedec. Même idée partout : quatre volets de couleur, un héros par volet, le ruban crème qui porte le nom du jeu. Photo de profil : l'œil-soleil de la page Steam, plus serré pour se lire dans un rond de 40 pixels (la même que l'icône du Discord).

Tout est composé avec les dessins du trailer (`Docs/steam/trailer`) : ce dossier ne marche que sur une branche qui les contient.

## Les fichiers

- `images/` : les fichiers prêts à téléverser. `photo-de-profil.png`, `youtube-banniere-EN.jpg` (et `-FR`), `youtube-banniere-animee.mp4`, `x-banniere.jpg`, `bluesky-banniere.jpg`.
- `textes.json` : le nom, le pseudo, les descriptions, les bios (anglais et français), le trailer sur YouTube, l'état de chaque compte. `apercu.py` s'arrête si un texte dépasse ce que son réseau accepte : bio TikTok 80, Instagram 150, X 160, description YouTube 1000.
- `compositions.js` : les images et le film. `atelier.js` : le navigateur qui les dessine. `reseaux.js` et `film.js` : les commandes. `exporter.py` : la taille et le poids voulus par chaque réseau. `apercu.py` : la page d'aperçu avec les textes à copier.

## Refaire

Il faut Node avec Playwright, Python avec Pillow, ffmpeg.

    node reseaux.js tout /tmp/png && LANGUE=fr node reseaux.js youtube-banniere /tmp/png
    python3 exporter.py /tmp/png images
    node film.js planche youtube-banniere-animee "0.3,1.6,2.9,7,11.9,17" /tmp/planche.jpg
    node film.js youtube-banniere-animee images/youtube-banniere-animee.mp4        (40 secondes sur quatre cœurs)
    cd ../maquette-vfx && node steam.js /tmp/png photo_de_profil_1024
    python3 apercu.py images /tmp/page

## Le jour où la page Steam ouvre

Écrire son adresse dans `textes.json`, `liens.steam`, puis relancer `apercu.py`. Les textes qui finissent par `_steam` prennent la place des autres, Steam devient le premier lien et le Discord le deuxième. Reporter ensuite ces textes sur YouTube, TikTok et Instagram ; Loïc fait X. Dans `trailer`, remplacer `{steam}` et `{discord}` par les adresses.

YouTube et Instagram parlent anglais, TikTok parle français : il choisit son public d'après le pays du compte. Si ses vues viennent d'ailleurs, prendre `bio_en`.

## Ce que chaque réseau montre (vérifié le 25 décembre 2026)

- YouTube, bannière 2560 x 1440, 6 Mo au plus : le téléphone montre 1546 x 423 au milieu, l'ordinateur toute la largeur sur 423 de haut, la télévision tout. Les têtes et le nom tiennent donc dans la zone du téléphone ; la phrase de gauche et de droite est pour l'ordinateur ; l'œil du haut et les yeux du bas pour la télévision.
- YouTube, bannière vidéo (depuis le 15 décembre 2026) : une vidéo horizontale de la chaîne, publique ou non répertoriée, 6 à 30 secondes en boucle, sans le son. La télévision garde l'image fixe.
- X, 1500 x 500 : la photo de profil couvre le bas à gauche. Le nom du jeu est décalé à droite pour ça.
- X interdit de piloter son site par un programme : la page X se remplit à la main.
- Instagram : la bio se règle sur ordinateur, le lien seulement dans l'application du téléphone (Modifier le profil, Liens).
- TikTok : le pseudo ne se change qu'une fois tous les 30 jours, le nom affiché tous les 7 jours.

## Ce que YouTube bloque sur une chaîne neuve (aide de YouTube, lue le 26 décembre 2026)

- Sans rien faire : publier, mettre des liens en haut de la chaîne (ils sont cliquables).
- Avec un code reçu par téléphone : mettre ses propres couvertures, publier plus de 15 minutes.
- Avec en plus une vidéo du visage ou une pièce d'identité (réponse en 24 heures environ, 30 jours d'attente après un refus), ou une chaîne déjà active : épingler un commentaire, rendre cliquable un lien sous une vidéo longue, attacher une « vidéo associée » à un Short.
- Sous un Short, une adresse n'est jamais cliquable. La vidéo associée est la seule sortie : la régler sur le trailer, qui porte le lien Steam.
