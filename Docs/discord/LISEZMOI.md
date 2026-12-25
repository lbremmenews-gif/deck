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
| `construire.py` | met le serveur en accord avec les deux premiers ; se relance sans rien créer en double, n'efface rien |
| `visuels.js` | dessine les bannières, le portrait de Salem, les emojis et les autocollants avec les outils du jeu |

Images, gifs, sons et numéros des salons (`etat.json`) : `/mnt/project-files/discord/`.

```
python3 construire.py essai                      # à blanc : vérifie les limites de Discord, deux passages de suite
python3 construire.py construire salons,messages # pour de vrai, seulement ces étapes
python3 construire.py tables                     # le fichier de réglage du bot des tables
python3 construire.py verifier                   # ce que voit un nouveau, un Français, un testeur, un modérateur
python3 construire.py annoncer texte.md [image] [news|playtests|soirees]
ART=/dossier/du/depot node visuels.js <sortie>   # Docs/maquette-vfx vient de claude/project-thread-wz5vjs
```

## Publier une annonce

Loïc donne son texte en français. On le traduit dans les six autres langues (règles dans `Docs/anglais/glossaire.md` : tutoiement, phrases courtes), un paragraphe par langue avec son drapeau, 2000 signes en tout, puis `annoncer`.
Une annonce avec `news`, `playtests` ou `soirees` fait sonner les téléphones : seulement si Loïc le demande.

## Ajouter des images dans « sneak-peeks »

Demande de Loïc, 25 décembre : « ajoute des images dans sneak peak », « tu peux mettre d'autres gif si tu as ». Les gifs vont dans `/mnt/project-files/discord/gifs/` (10 Mo au plus chacun), les captures viennent de `/mnt/project-files/steam/captures/`.
Ajouter un post à la fin de `COULISSES` dans `textes.py` (jamais au milieu : un post est reconnu à son rang), puis `construire messages`. Regarder chaque image avant : ni le Poisson ni le Chien, et « Melchisedec » bien écrit.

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
