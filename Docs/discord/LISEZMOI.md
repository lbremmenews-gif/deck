# Le Discord de Melchisedec

Demande de Loïc, 25 décembre : un serveur avec des salons par langue, pour discuter et pour trouver des tables de quatre joueurs qui parlent la même langue, plus ce que les créateurs de jeux mettent d'habitude sur leur Discord.

- Lien permanent, pour tout le monde : https://discord.gg/myTv5FXJMW
- Serveur `1586137540077813770` ; Loïc en est le propriétaire, avec le rôle Dev. Le lien des testeurs est dans le salon `équipe` et dans `etat.json`, il ne se partage pas.

## Comment on y écrit

Jamais par le compte de Loïc : Discord interdit de piloter un compte normal et peut le fermer. On passe par **Salem**, un bot (`1586137984527507488`).
Sa clé n'est écrite nulle part ici. Loïc l'a rangée dans l'environnement « Default » du projet (secret réseau, `discord.com`), et le nuage l'ajoute tout seul aux demandes : ne jamais la demander, ne jamais l'afficher.
Salem apparaît hors ligne, c'est normal : aucun programme ne tourne. Tout marche avec les fonctions de Discord, sauf les tables à la demande (plus bas).

## Les fichiers

| Fichier | Ce qu'il fait |
|---|---|
| `textes.py` | tous les textes, dans les sept langues |
| `plan.py` | rôles, salons, droits, étiquettes, filtres, sons, autocollants |
| `reserve.py` | les prochains sneak-peeks : textes, ordre, dates, votes |
| `construire.py` | met le serveur en accord avec les fichiers du dessus ; se relance sans rien créer en double, n'efface rien |
| `coulisses/` | filme des scènes dans le vrai jeu et en fait des gifs ; fabrique la page où Loïc regarde la suite |
| `visuels.js` | dessine les bannières, le portrait de Salem, les emojis et les autocollants avec les outils du jeu |

Images, gifs, sons et numéros des salons (`etat.json`) : `/mnt/project-files/discord/`.

```
python3 construire.py essai                      # à blanc : vérifie les limites de Discord, deux passages de suite
python3 construire.py construire salons,messages # pour de vrai, seulement ces étapes
python3 construire.py tables                     # le fichier de réglage du bot des tables
python3 construire.py verifier                   # ce que voit un nouveau, un Français, un testeur, un modérateur
python3 construire.py annoncer texte.md [image] [news|playtests|soirees]
python3 construire.py coulisse                   # publie le prochain sneak-peek (liste : ce qui vient ; <nom> : celui-là, tout de suite)
ART=/dossier/du/depot node visuels.js <sortie>   # Docs/maquette-vfx vient de claude/project-thread-wz5vjs
```

## Publier une annonce

Loïc donne son texte en français. On le traduit dans les six autres langues (règles dans `Docs/anglais/glossaire.md` : tutoiement, phrases courtes), un paragraphe par langue avec son drapeau, 2000 signes en tout, puis `annoncer`.
Une annonce avec `news`, `playtests` ou `soirees` fait sonner les téléphones : seulement si Loïc le demande.

## Ajouter des images dans « sneak-peeks »

Demande de Loïc, 25 décembre : « ajoute des images dans sneak peak », « tu peux mettre d'autres gif si tu as ». Les gifs vont dans `/mnt/project-files/discord/gifs/` (10 Mo au plus chacun), les captures viennent de `/mnt/project-files/steam/captures/`.
Ajouter un post à la fin de `COULISSES` dans `textes.py` (jamais au milieu : un post est reconnu à son rang), puis `construire messages`. Regarder chaque image avant : ni le Poisson ni le Chien, et « Melchisedec » bien écrit.

## Un sneak-peek par jour

Demandes de Loïc, 26 décembre : « ajoute tout les 3 jours un sneak peak dans le discord », puis « passe à un sneak peak par jour ».

- **Le rendez-vous** : une tâche programmée du fil « Créer le Discord du jeu », nommée « Sneak-peek Discord, tous les jours », chaque soir à 18 h 43, heure de Paris. Elle lance `construire.py coulisse`. Pour changer de rythme, changer `TOUS_LES` dans `reserve.py` (jours entre deux posts) : la tâche peut rester quotidienne, le programme refuse les soirs où ce n'est pas l'heure.
- **La réserve**, `reserve.py` : les posts partent dans l'ordre du fichier, sauf ceux qui ont leur jour (le réveillon, l'Épiphanie, la pleine lune, la Saint-Valentin…), qui l'attendent. `construire.py coulisse liste` donne le calendrier et les soirs sans rien.
- **Jamais deux fois** : ce qui est parti est noté dans `etat.json` (`messages`, `reserve_<nom>`), et l'heure d'un message se lit dans son numéro. Le programme refuse un deuxième post le même jour, puis relit chez Discord ce qu'il vient d'envoyer.
- **Enlever un post** : effacer son entrée dans `reserve.py`. Les suivants avancent d'un cran, ceux qui ont une date la gardent.
- **Corriger un post déjà parti** : corriger `reserve.py`, puis `construire.py coulisse <nom>`.
- **La page où Loïc regarde la suite**, privée : https://claude.ai/artifact/3Xgw8c235cXfEyfbDLsp2A. `python3 coulisses/page.py <dossier>` la refabrique, et on republie le dossier à la même adresse. Il peut y laisser un commentaire.

### Remplir la réserve, quand un soir sans rien arrive dans les dix jours

1. `coulisses/installer.sh` prépare l'atelier hors du dépôt (moins d'une minute) : la dernière bêta du jeu et la caméra du nuage, qui filme le vrai code du jeu sans Unity ni PC.
2. Choisir des scènes et les écrire dans `coulisses/prises.txt`, une ligne par prise : `nom|cadres|fenêtres|langue|plan et options`. Cadres : `image:x/y/zoom` dans un écran de 1920 x 1080. Fenêtres : les images à garder, à 60 par seconde. Plusieurs lignes du même nom se suivent dans le même gif.
   - `Hesite` (Plans.Discord.cs) : un lieu où la table vote, la souris hésite et ne clique jamais. `Live` : un mini-jeu joué par les robots ; `--muets 1` les fait taire quand ils crieraient la réponse. `Jeu` : un combat, avec sa rencontre, sa main et les cartes jouées. `Stand` : un stand de la fête foraine.
3. `PLANCHE=1 ./filmer.sh <nom>` donne une planche de vignettes en quelques secondes, pour choisir les fenêtres. Puis `./filmer.sh <nom>` fait le gif, 8 Mo au plus.
4. Regarder chaque gif en entier : ni le Poisson ni le Chien (héros cachés, avec leurs cartes et leurs reliques), ni les secrets de `Docs/MINI_JEUX.md`, ni l'événement de l'île, « Melchisedec » bien écrit. Le texte doit dire ce que montre l'image, et la règle exacte du jeu.
5. Copier les gifs dans `/mnt/project-files/discord/gifs/coulisses/`, écrire les posts à la fin de `reserve.py`, puis `construire.py essai` : toute la réserve passe à blanc, avec les limites de Discord, les mots interdits et les dates.
6. Refabriquer la page, la republier, enregistrer dans la branche.

Deux gifs ne viennent pas de `prises.txt` : `porte` (`/mnt/project-files/cinematiques/animation_porte_deplacee_apercu.mp4`, de 7,55 s à 11,95 s) et `pacte` (`/mnt/project-files/diable/film-pacte-pour-toute-la-table.mp4`, de 0,6 s à 10,6 s), coupés à 20 images par seconde puis passés dans `gif.py`.
Pas encore montrés seuls : la Zone 51, le pape à la télévision, le tricycle, le Casse-Tête, Au Coin du Bois, Seau, une trentaine de lieux où l'on vote, la plupart des anges, les styles de deck du Rat. Le 1er avril mérite quelque chose.

## Les tables à la demande

Demande de Loïc, 25 décembre : « pouvoir creer des salons dans sa langue si toutes les tables sont prises, genre en allant dans un salon creer un salon ». Discord ne sait pas le faire seul, et Salem ne tourne pas en continu. On s'appuie sur **Auto Voice Channels** (`479393422705426432`), un bot public au code ouvert.

- Chaque coin a un salon vocal « ➕ Créer une table ». Qui y entre est emmené dans « 🃏 Table 5 » (quatre places, dans sa langue), effacée quand elle est vide. Les noms sont dans `textes.py` (`creer` et `table`).
- **Prix** : gratuit sous 100 membres ; de 100 à 9 999, un an offert à partir de l'ajout du bot, puis 18 $ par an (30 $ à partir de 1 000). Sans paiement, il s'arrête, rien n'est effacé.
- **L'installer** (Loïc seul le peut) : le lien d'ajout, puis `/import` dans Discord avec le fichier que fabrique `construire.py tables`. Lien, sans droit d'administrateur ni de gestion des rôles : `https://discord.com/oauth2/authorize?client_id=479393422705426432&scope=bot%20applications.commands&permissions=17845264&guild_id=1586137540077813770&disable_guild_select=true`
- **Ses droits** : seulement les rubriques des langues et leurs salons vocaux ; ailleurs il ne voit rien. Discord n'accepte des droits à son nom qu'une fois qu'il est sur le serveur : en l'attendant, chaque rubrique de langue et son « Créer une table » sont ouverts à tous. Dès qu'il est arrivé, relancer `construire salons,messages,invitations` : les portes se ferment, et les phrases entre `[[ ]]` des textes, qui parlent de ces tables, s'affichent.
- Il avertit que « Manage Roles » lui manque : c'est voulu. Sans ce droit, la nouvelle table prend les droits de sa rubrique, exactement ce qu'on veut.

## Montrer les pages YouTube, TikTok et les autres

Remplir `LIENS` dans `textes.py`, puis `construire messages` : les boutons apparaissent sous la page d'accueil. À faire quand les pages sont ouvertes et que Loïc a dit oui.

## Choix faits, et pourquoi

- **Une langue, un coin.** À l'arrivée, Discord demande les langues et donne les rôles qui ouvrent les coins. Sans rôle, le coin est invisible. On peut en cocher plusieurs, à l'arrivée comme plus tard (« Salons et rôles », en haut de la liste) ; Loïc l'a redemandé le 25 décembre parce que rien ne le disait, donc la question, les réponses et les pages d'accueil le disent en toutes lettres. Pas de bouton vers cette page : son adresse ne marche pas sur téléphone, `<id:customize>` si. Chacun voit une vingtaine de salons, pas quatre-vingts.
- **Trouver une table** se fait dans un forum, avec des étiquettes (maintenant, 2 places, débutants bienvenus, complet…). Les posts s'archivent après un jour sans réponse. On s'assoit ensuite à une des quatre tables vocales, limitées à quatre places.
- **Salons communs en anglais**, parce que les sept langues s'y croisent. On peut y écrire dans la sienne.
- **Pas de `@everyone`** pour les membres, vérification moyenne (e-mail vérifié et cinq minutes d'attente), images contrôlées par Discord, quatre filtres automatiques dont les alertes arrivent dans `journal`.
- Rien ne dévoile les deux héros cachés, rien ne promet une date plus précise que le premier trimestre 2027.

## Pièges rencontrés

- Un forum ou un salon d'annonces n'existe qu'une fois le mode Communauté ouvert, et ce mode veut déjà un salon de règles et un salon privé pour ses messages.
- Tous les rôles neufs naissent au rang 1. Pour les ranger, il faut mettre le rôle de Salem dans la même liste, tout en haut, sinon Discord refuse.
- « Étiquette obligatoire » ne se règle qu'après la création du forum.
- Discord ajoute lui-même une règle « Block Mention Spam » : elle ne se modifie pas, il faut créer la sienne, qui la remplace.
- Un salon invisible sans rôle est accepté dans les questions d'arrivée, à condition de donner aussi le rôle.
- Un salon créé après l'arrivée d'un membre n'apparaît pas dans sa liste, même s'il a le droit de le voir. C'est pour ça que chaque réponse à la question des langues donne aussi la rubrique entière, et que les pages d'accueil disent où cocher les salons manquants.
- Les réponses des membres aux questions d'arrivée tiennent aux numéros des questions : `construire questions` les garde.
- Changer les droits d'une rubrique change aussi ceux des salons qui avaient exactement les mêmes : `construire salons` les renvoie tous derrière.
- `cdn.discordapp.com` reste fermé dans le nuage : on peut poster des images, pas les relire.
