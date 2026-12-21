# Melchisedec : la musique et le son

> Demande de Loïc (2026-12-07) : « il me faut une musique en fond en fonction des combats, du chapitre, etc. Et aussi une voix off à la Stanley Parable. »
> Ce document couvre la musique et le branchement dans le jeu. Le script de la voix off est dans [VOIX_OFF.md](VOIX_OFF.md).
> Sources : `Audio/musique.json` (les 28 pistes et leurs consignes de génération), `Audio/voix_off.json` (les répliques, lisibles par le jeu).

## 1. En une minute

- **28 pistes de musique** : un thème de menu, une piste « carte » et une piste « combat » pour chacun des six chapitres, l'élite, les gardiens, la Révélation en deux parties, le combat final en deux parties, le Carole Hotel, le tribunal, les événements, la boutique, les zones secrètes, deux musiques de fin et quatre jingles.
- **271 répliques de voix off** dites par « le Lecteur », rangées par clé de jeu.
- Tout a été produit avec Higgsfield (musique : `elevenlabs_music_v2_5` ; voix : `elevenlabs_v4`, preset « Gideon » choisi par Loïc).
- Les fichiers portent **le nom de la clé que le jeu émet** (`ArcanaGame.cs`, fil prototype) : `Resources/Audio/Musique/<clé>.ogg` et `Resources/Audio/VoixOff/<clé>_<numéro>.ogg`. Il n'y a rien à renommer.

## 2. La direction musicale

**Un petit ensemble de chambre bancal.** Le monde du jeu est dessiné à la main sur du papier : la musique est jouée à la main par peu de monde, un peu faux, enregistrée de près. Les instruments qui reviennent partout : un harmonium qui respire, un piano droit légèrement désaccordé, une contrebasse à l'archet, une boîte à musique, un chœur sans paroles qui tient une note, une trompette au loin. Jamais de grand orchestre de cinéma, jamais de synthétiseur (sauf dans les zones secrètes, exprès : elles ne sont pas dans le Livre).

**La page blanchit en montant, la musique aussi.** L'Échelle est le ciel le plus dessiné : sa musique est la plus fournie. À chaque ciel on retire quelque chose. À la Mer de Verre il ne reste qu'une note tenue (c'est écrit dans le lore). À Salem, quelques notes de piano et beaucoup de silence.

**Sacré, poli, et légèrement inquiétant.** Les anges sont polis : leur musique est belle. C'est ce qui la rend menaçante. L'humour vient du décalage (une valse de salle d'attente dans la Cité), jamais de la moquerie du religieux.

**Carte et combat vont par deux.** Dans un chapitre, la piste « carte » et la piste « combat » sont dans la même tonalité, et le tempo du combat est le double (ou proche) de celui de la carte. On passe de l'une à l'autre par un fondu sans que ça jure.

**Deux combats qui ne ressemblent à rien d'autre.** (Revu le 13 décembre : Loïc trouvait la berceuse d'avant « hors sujet » pour ces deux combats.)
- **La Révélation** est un tango de trahison : harmonium et accordéon en coups secs, un violon seul féroce, une horloge qui tique, des claquements de mains, une cloche. Le soupçon devient une guerre ouverte, à un contre trois. Dans la seconde partie, la danse macabre s'emballe (violon faux, clavecin, timbales, une cloche à chaque mesure).
- **Melchisédech** est sacré et horrible : une toccata d'orgue sans répit, un chœur d'enfants qui ne chante que des voyelles (angélique puis gémissant), timbales, cloches, et une petite boîte à musique cassée qui remonte sans cesse. Dans la seconde partie, les roues du Trône tournent : ostinato tournoyant à 6/8, cloches en grappes, la boîte à musique jouée trop vite et fausse au-dessus de la tempête.

## 3. Les pistes

| Clé (nom du fichier) | Titre | Où on l'entend | Durée | Tonalité, tempo | En une phrase |
|---|---|---|---|---|---|
| `menu` | Il reste toujours un reste | Écran titre, menus, salon | 1 min 30 | ré mineur, 66 | Le thème du jeu : un cantique un peu de travers. |
| `carte_echelle` | L'Échelle | Chapitre I : carte, événements, butin | 1 min 30 | ré mineur, 72 | Vielle à roue, mandoline, grelot, vent dans les blés, une trompette qui s'accorde au loin. |
| `combat_echelle` | La Moisson | Chapitre I : combats | 2 min | ré mineur, 144 | Une danse paysanne macabre, pieds et mains qui frappent. |
| `carte_firmament` | Le Firmament | Chapitre II : carte | 1 min 30 | si mineur, 60 | Vibraphone à l'archet dans une piscine vide, des gouttes, un chœur immobile. |
| `combat_firmament` | Promesse tenue | Chapitre II : combats | 2 min | si mineur, 120 | Marimba et cordes pincées, des tuyaux qui cognent, la note du chœur qui enfle. |
| `carte_jardin` | Le Jardin | Chapitre III : carte | 1 min 30 | fa majeur, 80 | Une berceuse trop jolie, avec de temps en temps une fausse note que personne ne corrige. |
| `combat_jardin` | Ne touchez à rien | Chapitre III : combats | 2 min | fa mineur, 132 | La comptine s'emballe, des sécateurs servent de percussions. |
| `carte_mer` | La Mer de Verre | Chapitre IV : carte | 1 min 30 | une note tenue (mi) | Un harmonica de verre, une seule note, la glace qui craque. |
| `combat_mer` | On vous voit | Chapitre IV : combats | 2 min | mi mineur, 100 | La note ne s'arrête pas ; du verre frappé, un cœur, des trompettes qui attendent. |
| `carte_cite` | La Cité aux Douze Portes | Chapitre V : carte | 1 min 30 | sol mineur, 96 | Une valse de salle d'attente, des néons, des tampons. |
| `combat_cite` | Au dossier | Chapitre V : combats | 2 min | sol mineur, 126 | Une marche de bureau : machine à écrire, tampons, cuivres secs. |
| `carte_salem` | Salem | Chapitre VI : carte | 1 min 30 | la mineur, 54 | Quelques notes de piano, un harmonium qui respire, du blanc. |
| `combat_salem` | La Tablée | Chapitre VI : combats | 2 min | la mineur, 108 | Un combat à table : retenu, jamais fort, des couverts sur la porcelaine. |
| `elite` | La Roue | Combats d'élite | 1 min 30 | ré mineur, 150 | Un motif qui tourne sans fin, comme l'Ophanim. |
| `boss_echelle` (copié en `boss_firmament`, `boss_jardin`, `boss_mer`, `boss_cite`) | Ne crains point | Gardiens de chapitre | 2 min | ré mineur, 140 | Orgue, grand chœur, trompettes : une annonciation devenue menace. |
| `revelation` | Le Bouc | La Révélation (duel du révélé contre la table), première partie | 2 min | do mineur, 144 | Tango de trahison : harmonium, violon seul, horloge, claquements. |
| `revelation_2` | Plus personne ne ment | La Révélation, quand le combat s'emballe | 2 min | do mineur, 168 | Danse macabre affolée, cloche à chaque mesure. |
| `melchisedech` | Pour toujours | Combat final, première partie | 2 min | la mineur, 144 | Toccata d'orgue, chœur d'enfants sans paroles, boîte à musique cassée. |
| `melchisedech_2` | Les roues du Trône | Combat final, quand il s'emballe | 2 min | la mineur, 160 | Ostinato tournoyant, cloches, boîte à musique trop rapide et fausse. |
| `hotel` | Carole Hotel | Camp : repos, amélioration | 2 min | do mineur, 84 | Un jazz de hall d'hôtel sur un vieux gramophone, avec un peu de friture. |
| `tribunal` | De la mesure dont vous mesurez | Tribunal | 1 min 30 | do mineur, 70 | Une habanera sournoise, une cuillère sur une tasse en guise d'horloge. |
| `evenement` | À patte levée | Événements du chemin et leurs votes | 1 min | ré mineur, 88 | Une question qui ne se résout pas : boîte à musique, tic-tac. |
| `boutique` | Le Colporteur | Boutique du chat | 1 min | sol mineur, 108 | Une petite valse à l'accordéon, des bocaux qui tintent. |
| `zone_secrete` | Hors registre | Zones secrètes | 1 min | mi mineur, 90 | Radio à ondes courtes, thérémine, vieux documentaire sur l'inexpliqué. |
| `fin_restes` | Le Pain | Fin : les Restes gagnent | 1 min | ré majeur, 66 | Le thème du jeu, enfin résolu. |
| `fin_melchisedech` | La Droite | Fin : le possédé gagne | 1 min | la mineur, 80 | La berceuse, seule, très calme. |
| `jingle_possession` | Le sort est tombé | Cinématique de la possession | 15 s | ré mineur | Un chœur qui inspire, un orgue grave, une cloche. |
| `jingle_victoire` | La bonne carte | Fin d'un combat gagné | 6 s | ré majeur | Coup de timbale, montée de tympanon et de clavecin, cuivres et cordes, grand accord qui résonne avec les cloches. (Refaite le 21 décembre : les bêta-testeurs n'aimaient pas la petite fanfare fausse d'avant.) |
| `jingle_defaite` | La Marge | Toute la table est tombée | 20 s | ré mineur | L'harmonium qui s'affaisse, puis une gomme sur du papier. |
| `jingle_verdict` | La Taupe a compté | Résultat du tribunal | 2 s | do mineur | Une sonnette de réception, un accord grave. |

Les pistes qui tournent en boucle ont été préparées pour ça : la fin du fichier est fondue dans son début, on peut donc cocher « Loop » sur l'AudioSource. Les fins et les jingles se jouent une fois.

## 4. Quelle musique à quel moment

| Moment du jeu | Musique |
|---|---|
| Écran titre, salon, choix des classes | `menu` |
| Cinématique de la possession | `jingle_possession` (le reste se tait) |
| Carte du chapitre, butin | `carte_<chapitre>` |
| Événement et vote | `evenement` (la piste de carte reprend ensuite) |
| Combat | `combat_<chapitre>` |
| Combat d'élite | `elite` |
| Gardien du chapitre | `boss_<chapitre>` |
| La Révélation (duel) | `revelation`, puis `revelation_2` au 4e tour, dès qu'un ange enrage ou que le corps du révélé tombe à moitié (fondu de 2 secondes, sans retour) |
| Combat final | `melchisedech`, puis `melchisedech_2` au 4e tour ou dès qu'un ange enrage (fondu de 2 secondes, sans retour) |
| Combat gagné | `jingle_victoire`, puis retour à la carte |
| Toute la table tombe | `jingle_defaite`, puis `fin_melchisedech` |
| Carole Hotel | `hotel` ; dans la boutique, `boutique` |
| Tribunal | `tribunal` ; à l'annonce du résultat, `jingle_verdict` |
| Zone secrète | `zone_secrete` |
| Fins | `fin_restes` ou `fin_melchisedech` |

Deux détails venus du lore :

- **Chambre 81 du Carole Hotel** (la chambre silencieuse) : la musique se coupe net quand on y entre.
- **La Mer de Verre** : la musique de carte n'est qu'une note tenue. C'est voulu.

## 5. Pour brancher le son (fil Unity)

Ce sont des propositions : le fil prototype possède le code Unity.

- **Trois bus de volume** dans un AudioMixer : Musique, Voix off, Effets. Un curseur par bus dans les options, plus l'option « Voix off : souvent, parfois, jamais ».
- **Deux sources pour la musique**, pour fondre l'une dans l'autre : 1,5 seconde entre carte et combat, 2 secondes vers `revelation_2` et `melchisedech_2`, coupure nette pour les jingles.
- **La musique s'efface devant les voix** : -8 dB pendant que le Lecteur parle, -6 dB tant que le vocal de groupe est ouvert (votes, tribunal).
- **Le Lecteur est le même pour tous** : l'hôte choisit la réplique (clé et numéro) et l'envoie aux autres joueurs, pour que tout le monde entende la même au même moment. Les règles (temps de repos, priorités, tirage sans remise, répliques marquées ④ écartées à moins de quatre joueurs) sont dans VOIX_OFF.md, section 3, et les réglages de chaque clé dans `Audio/voix_off.json`.
- **Sous-titres** : le texte de chaque réplique est dans `Audio/voix_off.json` (champ `texte`).
- **Réglages d'import** : musique en « Streaming », Vorbis ; voix en « Compressed In Memory », mono.

## 6. Comment c'est fabriqué

- Musique : Higgsfield, modèle `elevenlabs_music_v2_5`, une génération par piste, consignes en anglais dans `Audio/musique.json`. Coût mesuré : 0,145 crédit par seconde, soit environ 340 crédits pour les 28 pistes.
- Voix : Higgsfield, modèle `elevenlabs_v4`, preset « Gideon ». Les répliques sont générées par paquets d'une dizaine puis découpées. Coût : environ 115 crédits pour les 271 répliques.
- Contrôles faits automatiquement sur chaque fichier : durée, volume (égalisé), absence de blanc, et pour la voix une transcription automatique comparée au texte prévu.
- **Limite à connaître** : ces contrôles ne remplacent pas une oreille. Claude ne peut pas écouter les fichiers. L'ambiance des musiques et le ton du Lecteur doivent être jugés par Loïc, et une piste qui ne convient pas se régénère en changeant sa consigne.
- Pour refaire une piste ou une réplique : modifier `Audio/musique.json` ou `Audio/voix_off.src.txt`, relancer la génération sur Higgsfield, remplacer le fichier du même nom.
- **Avant une sortie commerciale** : relire les conditions d'utilisation de Higgsfield pour la musique et les voix générées (droits d'exploitation commerciale selon l'abonnement). Ce point n'a pas été vérifié.
