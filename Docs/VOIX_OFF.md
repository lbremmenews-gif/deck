# Melchisedec : la voix off

> Demande de Loïc (2026-12-07) : « une voix off à la Stanley Parable qui de temps en temps, avec beaucoup de cynisme, se moque un peu des joueurs dans les combats ou si les joueurs ne sont pas d'accord sur les votes ».
> Ce document est généré à partir de `Audio/voix_off.src.txt` par `python3 Audio/outils/construire_voix.py`. Pour changer une réplique, modifier la source puis relancer le script.
> La version lisible par le jeu est `Audio/voix_off.json`. La musique et le branchement dans Unity sont dans [AUDIO.md](AUDIO.md).

## 1. Qui parle : le Lecteur

Le monde du jeu est un Livre. Quelqu'un le lit à voix haute : **le Lecteur**. C'est un employé à son pupitre. On lui a demandé de lire cette page, il l'a déjà lue beaucoup trop de fois, et il n'attend plus rien des quatre bêtes qui la traversent.

- Il est **pince-sans-rire** : ton plat, phrases courtes, jamais de point d'exclamation. Il ne crie pas, il constate.
- Il **vouvoie la table** et parle des héros à la troisième personne (« Le Crapaud hésite »), comme on lit un texte.
- Il se moque des joueurs, jamais du jeu, jamais de la foi. Ses rares compliments lui coûtent.
- Il n'est **ni Dieu, ni un ange, ni Melchisédech**. La Voix s'est tue (c'est le Silence) : lui n'est qu'un lecteur de service. Qui l'a mis là, et pour qui il lit, on ne le dit jamais.
- L'inspiration donnée par Loïc est un *principe* (un narrateur qui commente et se moque). Aucune réplique, aucun nom et aucune situation d'un autre jeu n'est repris. La voix est une voix de synthèse, elle n'imite aucun comédien.

## 2. Ce qu'il ne fait jamais

1. **Il n'explique rien.** Règle 1 du lore : « Aucun narrateur n'explique. » Il commente la partie, pas l'histoire. Quelques répliques frôlent le lore (« Ils veulent vous ranger », « C'est un poste, voyez-vous »), toujours comme une blague qui marche sans rien savoir.
2. **Il ne dit jamais les mots interdits** : « humain », « homme », « femme », « gens ». Il dit « le possédé », jamais « traître ». Il ne nomme pas Dieu. Le script le vérifie automatiquement.
3. **Il ne révèle rien sur le possédé.** C'est la règle la plus importante pour le jeu :
   - il ne réagit qu'à ce que **toute la table voit** (une carte jouée, un décompte de vote, des PV, un Présage). Jamais à une main, à un bulletin secret, à une Voix dont on connaîtrait l'auteur ;
   - **tout le monde entend la même réplique au même moment** (c'est l'hôte qui la tire au sort et l'envoie aux quatre) ;
   - ses sous-entendus (« regardez bien qui n'a pas l'air surpris ») sont tirés au hasard, sans lien avec la vérité. Il sème le doute de façon égale. Il prétend savoir, il ne donne jamais d'indice.
4. **Il ne couvre pas les joueurs.** Quand le vocal de groupe est ouvert (votes, tribunal), il parle au résultat, pas pendant le débat, sauf les répliques prévues pour un débat qui s'éternise.

## 3. Quand il parle : « de temps en temps »

Loïc a demandé une voix qui intervient de temps en temps. Les réglages proposés :

| Réglage | Valeur | Pourquoi |
|---|---|---|
| Temps de repos entre deux répliques | 40 secondes | Pour qu'il reste une surprise. |
| Répliques de priorité 3 (chapitre, tribunal, égalité au vote, fin) | passent toujours | Ce sont les moments que Loïc a cités. |
| Répliques de priorité 2 | passent si le Lecteur ne parle pas déjà | Événements rares (héros à terre, Grand Arcane). |
| Répliques de priorité 1 | respectent le temps de repos et leur chance | Les piques du quotidien. |
| Une même réplique | jamais deux fois dans la même partie | Tirage sans remise par déclencheur, remis à zéro quand tout est passé. |
| Par tour de combat | une réplique au plus | Sinon il fatigue. |
| Option du joueur | Voix off : souvent, parfois, jamais | « Parfois » divise les chances par deux. |

Chaque réplique s'affiche aussi en **sous-titre**, dans la marge de la page, en écriture penchée. Le sous-titre de Melchisédech peut changer d'orthographe d'une fois à l'autre, comme dans le reste du jeu.

## 4. Les fichiers

- Un fichier par réplique : `Unity/Assets/_Project/Audio/VoixOff/vo_<déclencheur>_<numéro>.ogg` (mono, 44,1 kHz, volume égalisé).
- Les variantes par bête portent le nom de la bête à la fin du déclencheur (`heros_tombe_crapaud`). Si la variante existe, le jeu tire une fois sur deux dans la variante, une fois sur deux dans la liste commune.
- La voix : preset « Gideon » de Higgsfield (modèle `elevenlabs_v4`), choisie par Loïc le 2026-12-07 après écoute de trois essais.

## 5. Les répliques (256 répliques, 87 déclencheurs)

Priorité : 3 passe toujours et coupe la file, 2 passe si le Lecteur ne parle pas déjà, 1 respecte en plus le temps de repos. Chance : probabilité que la réplique parte quand le déclencheur arrive.

### Début de partie

**`partie_debut`** · priorité 3 · chance 100 %  
*Début de partie, juste après la cinématique de la possession.*

- `01` Quatre bêtes, un chemin, et une odeur de pain. J'ai déjà lu cette page. Elle ne s'arrange pas.
- `02` On m'a demandé de lire tout ceci à voix haute. Personne n'a précisé pour qui. Allez-y. Je vous regarde.
- `03` Vous êtes quatre. L'un de vous a déjà mangé. Les trois autres vont passer la soirée à le chercher au mauvais endroit.
- `04` Bienvenue. Rangez vos espoirs dans le casier prévu à cet effet. Il n'y a pas de casier.
- `05` Nouvelle lecture. Mêmes bêtes, mêmes erreurs, je suppose. Surprenez-moi. Non, vraiment. Ça me changerait.
- `06` Je précise que je ne suis pas de votre côté. Je ne suis du côté de personne. Je suis au pupitre.

**`partie_reprise`** · priorité 3 · chance 100 %  
*Nouvelle partie lancée après une défaite dans la même session (remplace partie_debut).*

- `01` Vous revoilà. La page était à peine sèche.
- `02` Encore vous. J'admire la persévérance. C'est le nom poli de ce que vous faites.
- `03` On reprend au début. Je connais le texte par cœur. Vous, visiblement, toujours pas.
- `04` La dernière fois s'est mal terminée. Je le dis pour ceux qui n'écoutaient pas. C'est-à-dire tout le monde.

**`classe_rat`** · priorité 1 · chance 50 %  
*Un joueur verrouille le Rat à l'écran de choix des classes.*

- `01` Le Rat. Un choix qui en dit long. Je ne dirai pas sur quoi.
- `02` Quelqu'un a pris le Rat. Surveillez vos babioles. Et vos attentes.

**`classe_crapaud`** · priorité 1 · chance 50 %  
*Un joueur verrouille le Crapaud.*

- `01` Le Crapaud. Gros, lent, couvert d'armure. Enfin quelqu'un qui assume.
- `02` Quelqu'un a pris le Crapaud. Il encaissera pour vous. Il vous le rappellera.

**`classe_hibou`** · priorité 1 · chance 50 %  
*Un joueur verrouille le Hibou.*

- `01` Le Hibou. Celui qui sait tout, et qui le dit trop tard.
- `02` Quelqu'un a pris le Hibou. Il veille. C'est ce qu'on dit quand on ne fait rien.

**`classe_serpent`** · priorité 1 · chance 50 %  
*Un joueur verrouille le Serpent.*

- `01` Le Serpent. Personne ne lui fait confiance. Pour une fois, ce ne sera pas à cause du possédé.
- `02` Quelqu'un a pris le Serpent. Il change de peau à chaque combat. D'avis aussi.

**`classes_choisies`** · priorité 2 · chance 100 %  
*Les quatre classes sont verrouillées, juste avant le tirage du possédé.*

- `01` Tout le monde a choisi. Le sort va tomber sur l'un de vous. Faites comme si de rien n'était. Vous ferez ça toute la partie.
- `02` Les rôles sont distribués. Regardez-vous bien. C'est la dernière fois que vous vous faites confiance.

### Chapitres et chemin

**`chapitre_1`** · priorité 3 · chance 100 %  
*Carton du chapitre I, L'Échelle.*

- `01` L'Échelle. Montée seulement. Ça tombe bien, vous n'aviez nulle part où redescendre.
- `02` Premier ciel. Des blés, des chaussures, une échelle. On commence doucement. Ça ne durera pas.

**`chapitre_2`** · priorité 3 · chance 100 %  
*Carton du chapitre II, Le Firmament.*

- `01` Le Firmament. Ne touchez pas aux robinets. Je le dis parce que l'un de vous allait le faire.
- `02` Deuxième ciel. C'est humide et ça résonne. Parlez moins fort. On vous entend réfléchir.

**`chapitre_3`** · priorité 3 · chance 100 %  
*Carton du chapitre III, Le Jardin.*

- `01` Le Jardin. Ne touchez à rien. On n'a touché à rien. Vous serez les premiers à tout abîmer.
- `02` Troisième ciel. Tout y est parfait depuis toujours. Et puis vous êtes arrivés.

**`chapitre_4`** · priorité 3 · chance 100 %  
*Carton du chapitre IV, La Mer de Verre.*

- `01` La Mer de Verre. Silence. On vous voit. Moi aussi, d'ailleurs. Ce n'est pas un spectacle.
- `02` Quatrième ciel. Le sol est une vitre. Ne regardez pas en bas. Vous y êtes déjà passés, et c'était médiocre.

**`chapitre_5`** · priorité 3 · chance 100 %  
*Carton du chapitre V, La Cité aux Douze Portes.*

- `01` La Cité aux Douze Portes. Rien de souillé n'entrera. Essuyez vos pattes. Toutes.
- `02` Cinquième ciel. Des millions de chambres, toutes libres. Vous n'avez pas réservé. Ça va quand même poser un problème.

**`chapitre_6`** · priorité 3 · chance 100 %  
*Carton du chapitre VI, Salem.*

- `01` Salem. C'est prêt. On n'attendait plus que vous. C'est dire où nous en sommes.
- `02` Dernier ciel. Il n'y a presque plus rien sur la page. Essayez de ne pas la salir.

**`carte_lente`** · priorité 1 · chance 60 %  
*Sur la carte du chapitre, personne n'a choisi de chemin depuis 30 secondes.*

- `01` Deux chemins. Quatre avis. Prenez votre temps. La page ne va pas se tourner toute seule. Enfin, si. Mais plus tard.
- `02` Vous hésitez. C'est touchant. Les deux chemins mènent au même endroit, vous savez. Vers le haut.
- `03` Je pourrais lire autre chose en attendant. Non. Je n'ai que vous. Ça donne une idée de ma journée.
- `04` Choisissez. N'importe lequel. Vous le regretterez de la même façon.

**`zone_secrete`** · priorité 2 · chance 100 %  
*La table entre dans une zone secrète.*

- `01` Tiens. Cette page n'est pas dans mon exemplaire. Continuez. Faites comme si je n'étais pas là. Je vais faire pareil.
- `02` Vous n'êtes pas censés être ici. Moi non plus. Nous allons tous nous taire. C'est encore ce que vous faites de mieux.
- `03` Un endroit qui n'existe pas. Je le lis quand même. On ne me paie pas pour avoir des doutes.

### Combat : ouverture

**`combat_debut`** · priorité 1 · chance 35 %  
*Début d'un combat normal.*

- `01` Des anges. Ils sont polis, ils sont nombreux, et ils ont plus d'yeux que vous d'idées.
- `02` Un combat. Rappel : vous avez trois énergies par tour. Certains d'entre vous en gaspillent quatre.
- `03` Les revoilà. Tâchez de vous coordonner. Je plaisante. Faites comme d'habitude.
- `04` On vous regarde. De partout. Ça ne vous a jamais rendus meilleurs, mais on continue d'essayer.
- `05` Piochez. Avec un peu de chance, vous aurez de bonnes cartes. Avec beaucoup de chance, vous saurez quoi en faire.
- `06` Un ange annonce ce qu'il va faire avant de le faire. Vous devriez essayer entre vous.
- `07` Combat. Je résume la stratégie de la table : chacun pour soi, et on s'étonnera après.
- `08` Ils ne vous veulent aucun mal. Ils veulent vous ranger. C'est différent. C'est pire.

**`combat_elite`** · priorité 2 · chance 70 %  
*Début d'un combat d'élite.*

- `01` Celui-ci est plus gros que les autres. Je le précise au cas où votre plan serait le même.
- `02` Une élite. Le mot veut dire qu'elle est meilleure que vous. Ce n'est pas un grand compliment.
- `03` Je vous conseille de vous parler, cette fois. Je sais. Je demande beaucoup.
- `04` Ah. Ce passage-là. J'aime bien ce passage. Il est court.

**`combat_boss`** · priorité 3 · chance 100 %  
*Début d'un combat de boss de chapitre qui n'a pas ses propres répliques.*

- `01` Un boss. C'est le moment où l'on découvre qui a construit son deck, et qui a ramassé des cartes parce qu'elles étaient jolies.
- `02` Respirez. Comptez vos cartes. Comptez-vous. Vous êtes toujours quatre. Profitez-en.
- `03` Voici quelqu'un d'important. Tenez-vous droits. Enfin, comme vous pouvez.
- `04` Je vais lire lentement. Ce passage est généralement le dernier.

**`boss_gabriel`** · priorité 3 · chance 100 %  
*Début du combat contre Gabriel aux Mille Yeux.*

- `01` Gabriel. Mille yeux, et pas un seul pour vous trouver intéressants.
- `02` Il a dit : ne crains point. Il le dit à chaque fois. Ça n'a jamais rassuré personne.
- `03` Gabriel aux Mille Yeux. Vous en avez huit, à vous quatre. Faites le calcul.

**`boss_melchisedech`** · priorité 3 · chance 100 %  
*Début du combat final : le possédé joue Melchisédech, à trois contre un.*

- `01` Nous y voilà. Trois contre un. Vous savez enfin qui c'était. Certains diront qu'ils s'en doutaient. Ils mentent.
- `02` Melchisédech. Il a fait apporter du pain. C'est la moindre des choses, vu le temps que vous avez mis à monter.
- `03` Dernière page. L'un de vous est assis de l'autre côté de la table. Il a l'air mieux installé.
- `04` Je ne vous souhaite pas bonne chance. Ce n'est pas écrit.

**`boss_emballe`** · priorité 2 · chance 100 %  
*Un boss passe sous son seuil et s'emballe (40 % pour Gabriel, 35 % pour Melchisédech).*

- `01` Il s'emballe. C'est le signe que vous faisiez quelque chose de bien. Ça ne va pas durer.
- `02` Ah. Vous l'avez contrarié. Je n'aurais pas fait ça. Mais je ne fais jamais rien.
- `03` Seconde moitié du combat. La première était la moitié facile. Je vous le dis maintenant.

### Combat : pendant le tour

**`tour_dernier`** · priorité 1 · chance 40 %  
*Tous les héros ont terminé leur tour sauf un, depuis 20 secondes.*

- `01` Trois ont fini. Un réfléchit encore. Je ne dirai pas lequel. Tout le monde le regarde déjà.
- `02` Prenez votre temps. Vous avez cinq cartes. C'est vrai que c'est beaucoup, cinq.
- `03` On attend. Les anges attendent. Même eux commencent à trouver ça long, et ils sont éternels.
- `04` Quelqu'un hésite entre deux cartes. Les deux sont mauvaises. Je vous fais gagner du temps.
- `05` Si c'est une stratégie, elle est très lente. Si ce n'en est pas une, elle est très lente aussi.
- `06` Je peux relire le tour d'avant, si vous voulez. Il était aussi long.

**`tour_dernier_rat`** · priorité 1 · chance 40 %  
*Comme tour_dernier, quand le retardataire est le Rat.*

- `01` Le Rat réfléchit. C'est nouveau. Laissons-lui le temps de s'habituer.

**`tour_dernier_crapaud`** · priorité 1 · chance 40 %  
*Comme tour_dernier, quand le retardataire est le Crapaud.*

- `01` Le Crapaud hésite. Entre une défense et une défense, j'imagine.

**`tour_dernier_hibou`** · priorité 1 · chance 40 %  
*Comme tour_dernier, quand le retardataire est le Hibou.*

- `01` Le Hibou médite. Il garde ses cartes pour plus tard. À ce rythme, il n'y aura pas de plus tard.

**`tour_dernier_serpent`** · priorité 1 · chance 40 %  
*Comme tour_dernier, quand le retardataire est le Serpent.*

- `01` Le Serpent calcule. Il lui reste de l'énergie, des cartes, et aucune décision.

**`energie_restante`** · priorité 1 · chance 25 %  
*Un héros termine son tour avec 2 énergies ou plus. Seulement si l'énergie des autres est affichée à toute la table.*

- `01` Il restait de l'énergie sur la table. Je le signale. Je ne juge pas. Si. Je juge.
- `02` Fin du tour, et de l'énergie non dépensée. Vous la gardez pour quoi, au juste. Elle ne se garde pas.
- `03` Quelqu'un a fini son tour avec de quoi jouer. Je ne dis pas que c'est louche. Je dis que c'est noté.

**`gros_coup`** · priorité 1 · chance 40 %  
*Un héros perd d'un seul coup 30 % ou plus de ses PV maximum.*

- `01` Ça, c'était annoncé. C'était écrit au-dessus de sa tête. En gros.
- `02` Aïe. Enfin, aïe pour vous. Moi, je trouve que la page gagne en rythme.
- `03` L'ange avait prévenu. Quelqu'un pouvait bloquer. Personne ne l'a fait. C'est beau, une équipe.
- `04` Un coup pareil, ça se voyait venir de trois ciels plus bas.
- `05` Je note : encaisser avec le visage. Technique audacieuse. Peu reprise depuis.

**`gros_coup_crapaud`** · priorité 1 · chance 40 %  
*Comme gros_coup, quand c'est le Crapaud qui encaisse.*

- `01` Le Crapaud a tout pris. C'est son travail. Il le fait mal, mais il le fait.

**`gros_coup_rat`** · priorité 1 · chance 40 %  
*Comme gros_coup, quand c'est le Rat.*

- `01` Le Rat a pris le coup. Il est petit, pourtant. Il fallait viser.

**`gros_coup_hibou`** · priorité 1 · chance 40 %  
*Comme gros_coup, quand c'est le Hibou.*

- `01` Le Hibou l'avait vu venir. Il voit tout venir. Ça ne l'a pas aidé.

**`gros_coup_serpent`** · priorité 1 · chance 40 %  
*Comme gros_coup, quand c'est le Serpent.*

- `01` Le Serpent a pris cher. Il muera. C'est ce qu'il fait quand ça va mal. Il mue souvent.

**`pv_bas`** · priorité 1 · chance 40 %  
*Un héros passe sous 25 % de ses PV.*

- `01` Quelqu'un, ici, tient debout par habitude.
- `02` Je ne veux inquiéter personne, mais l'un de vous est surtout composé de regrets, à ce stade.
- `03` Il serait temps de soigner quelqu'un. Ou de lui dire au revoir. Les deux se défendent.
- `04` Il lui reste très peu de vie. Et trois camarades. C'est-à-dire très peu de vie.

**`heros_tombe`** · priorité 2 · chance 80 %  
*Un héros tombe à 0 PV.*

- `01` Un de moins. Vous étiez quatre. C'était écrit page un. Il faut suivre.
- `02` Il est tombé. Il reviendra avec un point de vie et beaucoup de rancune.
- `03` Et voilà. Je l'avais dit. Je ne l'avais pas dit, mais je l'avais pensé très fort.
- `04` Quelqu'un vient de tomber. Regardez bien qui n'a pas l'air surpris.
- `05` Une bête à terre. Les trois autres font semblant d'avoir tout tenté.

**`heros_tombe_crapaud`** · priorité 2 · chance 80 %  
*Comme heros_tombe, quand c'est le Crapaud.*

- `01` Le Crapaud est tombé. Celui qui devait encaisser pour tout le monde. Vous voilà bien.

**`heros_tombe_rat`** · priorité 2 · chance 80 %  
*Comme heros_tombe, quand c'est le Rat.*

- `01` Le Rat est tombé. Ses babioles sont à qui veut. Personne ne veut.

**`heros_tombe_hibou`** · priorité 2 · chance 80 %  
*Comme heros_tombe, quand c'est le Hibou.*

- `01` Le Hibou est tombé. Il veillait sur vous. Personne ne veillait sur lui. C'est d'une logique.

**`heros_tombe_serpent`** · priorité 2 · chance 80 %  
*Comme heros_tombe, quand c'est le Serpent.*

- `01` Le Serpent est tombé. Cette fois, ce n'est pas une mue. J'ai vérifié.

**`armure_perdue`** · priorité 1 · chance 30 %  
*Un héros perd 15 points d'armure ou plus en fin de tour sans avoir été attaqué.*

- `01` Beaucoup d'armure. Contre rien du tout. La prudence est une vertu. Ici, elles finissent toutes mal.
- `02` Personne ne vous attaquait. Vous vous êtes protégé quand même. On n'est jamais trop seul.
- `03` Toute cette armure pour un ange qui regardait ailleurs.

**`acharnement`** · priorité 1 · chance 40 %  
*Un ennemi est achevé par un coup qui fait au moins trois fois ses PV restants.*

- `01` Il ne lui restait presque rien. Vous avez tout mis. Le message est passé.
- `02` C'était beaucoup. Il était déjà en train de partir.
- `03` La prochaine fois, gardez-en pour le suivant. Il y a toujours un suivant.

**`grand_arcane`** · priorité 2 · chance 80 %  
*Un Grand Arcane éclate.*

- `01` Le Grand Arcane. Tous les Présages, un seul ennemi, au bon moment. Je relis. Oui. C'est bien vous. C'est écrit.
- `02` Vous vous êtes coordonnés. Je ne sais pas quoi dire. Ça ne m'arrive jamais.
- `03` Bien. Voilà. Ne me regardez pas comme ça. J'ai dit bien. Une fois.
- `04` Un Grand Arcane. Si l'un de vous sabote cette table, il s'y prend très mal.
- `05` C'était presque beau. Je retire presque. Non. Je le laisse.

**`grand_arcane_rate`** · priorité 2 · chance 60 %  
*Il ne manquait qu'un seul Présage sur un ennemi, et un Présage s'efface avant que le dernier arrive.*

- `01` Il manquait un Présage. Un seul. Quelqu'un ne l'avait pas pioché, sans doute. C'est toujours la faute de la pioche.
- `02` On y était presque. Presque, c'est le mot préféré de cette table.
- `03` Le Grand Arcane n'aura pas lieu. Ne cherchez pas le coupable. Si. Cherchez. C'est le jeu.

**`entraide`** · priorité 1 · chance 15 %  
*Un héros donne de l'armure, de la force, de l'énergie ou un soin à un allié.*

- `01` Il a aidé un camarade. Par bonté. Ou pour qu'on s'en souvienne au tribunal.
- `02` Un geste généreux. Notez-le. Ce genre de chose sert d'alibi, plus tard.
- `03` De l'entraide. Comme c'est suspect.

**`voix_murmure`** · priorité 1 · chance 30 %  
*Une Voix est annoncée à la table (« Une voix murmure… »), quel que soit son auteur.*

- `01` Une voix a murmuré. Ce n'était pas moi. Moi, je parle distinctement.
- `02` Une voix murmure. Peut-être l'un de vous. Peut-être pas. Je sais lequel des deux. Je garde ça pour moi.
- `03` Encore un murmure. Vous vous regardez tous. C'est exactement ce qu'il voulait. S'il existe.

**`combat_long`** · priorité 1 · chance 100 %  
*Le combat atteint son huitième tour (une fois par combat).*

- `01` Tour huit. Je précise que les anges ne se fatiguent pas. Vous, si. Ça s'entend.
- `02` Ce combat dure. J'ai lu des chapitres entiers plus courts que ce tour.
- `03` Vous y êtes encore. Eux aussi. À ce stade, c'est une colocation.
- `04` On m'avait promis une demi-heure. Environ.

### Combat : les quatre bêtes

**`crapaud_armure`** · priorité 1 · chance 30 %  
*Le Crapaud joue sa troisième carte d'armure du tour.*

- `01` Le Crapaud se protège. Encore. Un jour il attaquera, et ce sera un événement.
- `02` Le Crapaud garde son armure. Il la garde très bien. Les autres, moins.

**`crapaud_provoque`** · priorité 1 · chance 30 %  
*Le Crapaud joue une provocation.*

- `01` Le Crapaud provoque un ange. C'est courageux. C'est le mot qu'on emploie juste avant regrettable.

**`rat_babioles`** · priorité 1 · chance 30 %  
*Le Rat joue sa cinquième carte du tour.*

- `01` Le Rat a joué beaucoup de cartes. Aucune ne faisait grand-chose. C'était très animé.
- `02` Encore une babiole. Le Rat joue comme on vide ses poches.

**`rat_gage`** · priorité 1 · chance 20 %  
*Le Rat pose un Gage.*

- `01` Le Rat pose un Gage. Il parie sur la fin de quelqu'un d'autre. Enfin un qui a compris le jeu.

**`hibou_passif`** · priorité 1 · chance 30 %  
*Le Hibou termine son tour en ayant joué une carte ou moins.*

- `01` Le Hibou garde ses cartes pour plus tard. Ce n'est plus une main, c'est une collection.
- `02` Le Hibou n'a presque rien joué. Il attend le bon moment. Il l'attend depuis le début.

**`hibou_benit`** · priorité 1 · chance 20 %  
*Le Hibou bénit un allié.*

- `01` Le Hibou bénit un camarade. Au hasard, je crois. La bénédiction aussi a l'air surprise.

**`hibou_intention`** · priorité 1 · chance 30 %  
*Début d'un tour où un ange cache son intention, avec un Hibou à la table.*

- `01` Le Hibou voit ce que l'ange prépare. Il va vous le dire. Ou pas. Fiez-vous à lui. Vous n'avez que ça.

**`serpent_mue`** · priorité 1 · chance 20 %  
*Le Serpent joue une carte à Mue.*

- `01` Le Serpent brûle une carte. Elle ne reviendra pas. Il a l'air sûr de lui. Il a toujours l'air sûr de lui.

**`serpent_brulure`** · priorité 1 · chance 20 %  
*Le Serpent pose de la Brûlure.*

- `01` Du poison. Le Serpent ne tue personne, il attend que ça se fasse. C'est une forme de politesse.

**`serpent_x`** · priorité 1 · chance 40 %  
*Le Serpent dépense toute son énergie dans un sort à X.*

- `01` Le Serpent a tout dépensé dans un seul sort. On appelle ça un plan, quand ça marche.

### Combat : la fin

**`combat_gagne`** · priorité 1 · chance 50 %  
*Combat gagné.*

- `01` Vous avez gagné. Je relis la phrase. Elle est correcte.
- `02` Victoire. Ne vous habituez pas.
- `03` Les anges sont à terre, les yeux fermés. Vous êtes debout, les yeux ouverts. Ça ne prouve rien.
- `04` C'est gagné. Chacun de vous pense que c'est grâce à lui. Trois d'entre vous se trompent. Peut-être quatre.
- `05` Bien joué. Je dis ça à la table. Individuellement, ce serait malhonnête.
- `06` Fin du combat. Choisissez un souvenir. Prenez le plus beau, comme d'habitude. Ne lisez surtout pas ce qu'il fait.
- `07` Vous avez gagné. C'est une mauvaise nouvelle pour l'un d'entre vous. Il sourit quand même. Regardez.
- `08` Suivant.

**`combat_gagne_juste`** · priorité 2 · chance 80 %  
*Combat gagné avec au moins un héros à terre, ou toute la table sous 30 % de PV.*

- `01` Vous appelez ça une victoire. Soit. Moi, j'appelle ça un sursis. Mais c'est vous qui tenez les cartes.
- `02` Gagné. De justesse. À la prochaine page, il n'y aura plus de justesse.
- `03` Vous avez survécu. Le verbe est exact. Je n'en choisirais pas un plus flatteur.
- `04` C'était laid. Ça compte quand même. C'est tout le charme de ce livre.

**`combat_gagne_propre`** · priorité 2 · chance 80 %  
*Combat gagné en trois tours ou moins, ou sans qu'aucun héros perde de PV.*

- `01` Rapide. Propre. Je cherche une remarque. Laissez-moi un instant. Non. Rien. C'est agaçant.
- `02` Pas une égratignure. Qui êtes-vous, et qu'avez-vous fait des quatre autres.
- `03` Déjà fini. Les anges n'ont pas eu le temps d'être polis.

**`butin_rien`** · priorité 1 · chance 50 %  
*Un joueur ne prend aucun souvenir après un combat.*

- `01` Il n'a rien pris. Trois souvenirs offerts, et rien. Il préfère ne pas se souvenir. Je le comprends.
- `02` Aucune carte. C'est de la discipline, ou de la bouderie. D'ici, on ne distingue pas.

**`butin_lent`** · priorité 1 · chance 40 %  
*Un joueur met plus de 30 secondes à choisir son souvenir alors que les autres ont fini.*

- `01` Trois cartes. Vous n'en prenez qu'une. Ce n'est pas un mariage. Choisissez.
- `02` Il lit les cartes. Toutes. En entier. C'est bien le premier.

**`defaite`** · priorité 3 · chance 100 %  
*Toute la table est tombée.*

- `01` Voilà. Tout le monde est tombé. Retour à la marge. Je referme.
- `02` C'est fini. Je le savais dès la page un, mais on m'a demandé de tout lire.
- `03` Quatre bêtes, aucune debout. L'un de vous a gagné, d'ailleurs. Félicitez-le. Vous saurez enfin qui c'est.
- `04` Défaite. Ne soyez pas tristes. Il reste toujours un reste. C'est écrit en tout petit.
- `05` Vous êtes tombés. Ensemble. C'est la seule chose que vous aurez réussie en équipe.
- `06` Fin. On passe la gomme. Soufflez sur les pelures en sortant.

### Votes des événements

**`vote_ouvert`** · priorité 1 · chance 50 %  
*Un vote d'événement s'ouvre.*

- `01` Un vote. Mon moment préféré. Quatre bêtes qui découvrent qu'elles ne sont d'accord sur rien.
- `02` Vous allez voter. Parlez-vous d'abord. Mentez-vous, plutôt. C'est plus honnête.
- `03` Ne jugez point. Votez quand même. Ce n'est pas de moi. C'est affiché partout.
- `04` Une décision collective. Qu'est-ce qui pourrait mal tourner. À part l'un de vous.
- `05` Écoutez bien qui plaide pour quoi. Vous ne retiendrez rien, mais ça vous occupera.

**`vote_lent`** · priorité 1 · chance 50 %  
*Un vote est ouvert depuis 20 secondes et il manque encore des bulletins.*

- `01` On attend un bulletin. Un seul. Quelqu'un pèse le pour, le contre, et sa couverture.
- `02` Vous débattez. C'est bien. Aucun de vous n'écoute, mais le volume est là.
- `03` Ce n'est qu'un vote. Vous en raterez d'autres.
- `04` Je peux voter à votre place. Non. Je ne peux pas. J'aurais mieux voté, c'est tout.
- `05` Le temps passe. Celui qui hésite a l'air coupable. Celui qui n'hésite pas aussi. Bon courage.

**`vote_egalite`** · priorité 3 · chance 100 %  
*Résultat d'un vote : égalité, deux contre deux.*

- `01` Deux contre deux. Une table coupée en deux. Ici, c'est presque une tradition.
- `02` Égalité. Le sort décidera. Il décide mieux que vous. Il n'a pas d'avis, lui.
- `03` Deux pour, deux contre. Et dans l'un des deux camps, quelqu'un sourit. Je ne dis pas lequel. Je ne sais pas sourire.
- `04` Vous n'êtes d'accord sur rien. C'est la première chose que vous faites ensemble.
- `05` Moitié, moitié. Vous aviez une chance sur deux de vous entendre, et vous l'avez prise à l'envers.
- `06` Égalité parfaite. On tire au sort. Comme pour le reste.

**`vote_3_1`** · priorité 2 · chance 100 %  
*Résultat d'un vote : trois contre un (vote public ou secret).*

- `01` Trois d'accord, un contre. Soit il sait quelque chose, soit il ne sait rien. Dans les deux cas, méfiance.
- `02` Un seul a voté autrement. Du courage, de la bêtise, ou une mission. Je vous laisse trier.
- `03` La majorité a parlé. Elle a souvent tort, mais elle a parlé plus fort.
- `04` Trois contre un. Le un boude. Les trois se félicitent. Personne n'a relu la question.

**`vote_3_1_public`** · priorité 2 · chance 100 %  
*Trois contre un dans un vote à patte levée (on voit qui a voté quoi).*

- `01` Trois contre un. Il y en a toujours un. Regardez-le bien. Ou ne le regardez pas. C'est peut-être juste le seul à avoir lu.
- `02` Quelqu'un n'est pas d'accord. Retenez son nom. Vous voterez contre lui plus tard, par principe.
- `03` Il a voté seul, devant tout le monde. C'est soit très honnête, soit très bien joué. Je vous laisse dans le doute, il vous va bien.

**`vote_3_1_secret`** · priorité 2 · chance 100 %  
*Trois contre un dans un vote à bulletin secret (on ne voit que le décompte).*

- `01` Trois contre un, à bulletin secret. L'un de vous sait qu'il est le un. Il fait très bien semblant.
- `02` Un bulletin contre. Pas de nom dessus. Vous allez quand même en trouver un. Vous trouvez toujours.

**`vote_unanime`** · priorité 2 · chance 70 %  
*Résultat d'un vote : les quatre bulletins sont identiques.*

- `01` Unanimité. Quatre bulletins identiques. Ça ne veut pas dire que vous êtes d'accord. Ça veut dire que l'un de vous est patient.
- `02` Tous d'accord. C'est louche. C'est même la chose la plus louche que vous ayez faite.
- `03` Quatre voix, un seul avis. Je ne pensais pas lire ça un jour. Je le relirai ce soir, pour être sûr.
- `04` Vous avez tous voté pareil. Y compris celui qui voulait le contraire. Bravo à lui.

**`vote_bloque`** · priorité 3 · chance 100 %  
*Vote à l'unanimité : un seul refus fait tout échouer.*

- `01` Trois oui. Un non. Un seul bulletin, et tout s'arrête. Quelqu'un, ici, a beaucoup de pouvoir et très peu de visage.
- `02` Il suffisait d'être tous d'accord. C'était trop demander. Ça l'a toujours été.
- `03` Quelqu'un a dit non. Peut-être par prudence. Dites-vous ça. Vous dormirez mieux.
- `04` Un refus anonyme. Chacun jure que ce n'est pas lui. Il y a donc un menteur, ou un bulletin très indépendant.

**`vote_bulletin_en_trop`** · priorité 3 · chance 100 %  
*Le décompte affiche cinq bulletins pour quatre votants.*

- `01` Cinq bulletins. Quatre votants. Je ne suis pas fort en calcul. Vous non plus, apparemment.
- `02` Il y a un bulletin de trop. Quelqu'un a triché. Rassurez-vous, vous ne saurez jamais qui.

**`vote_designe`** · priorité 2 · chance 80 %  
*Vote « Désigner » : un joueur vient d'être désigné par les autres.*

- `01` Vous avez pointé quelqu'un du doigt. Ou de la patte. Ça vous vient naturellement, je trouve.
- `02` Il a été désigné. À la majorité. C'est le mot qu'on emploie pour ne pas dire : par les autres.
- `03` Un petit bouc émissaire, en attendant le grand. Vous vous échauffez.

**`vote_girouette`** · priorité 1 · chance 60 %  
*Dans un vote à patte levée, un joueur change deux fois d'avis avant la clôture.*

- `01` Il a changé d'avis. Deux fois. Les convictions, ici, tiennent moins longtemps que l'armure.
- `02` Pour, puis contre, puis pour. Une girouette. Les girouettes, au moins, on sait d'où vient le vent.

### Tribunal

**`tribunal_ouvert`** · priorité 3 · chance 100 %  
*Le tribunal s'ouvre au Carole Hotel.*

- `01` Le tribunal. Salle du petit-déjeuner. Vous allez accuser un ami entre le thé et le café.
- `02` Écrivez un nom. Ou rien. Personne ne voit qui écrit. C'est ce qui rend la chose si agréable.
- `03` C'est l'heure de juger. Vous n'avez aucune preuve. Ça ne vous a jamais arrêtés.
- `04` Rappel : l'un de vous est possédé. Les trois autres jouent seulement mal. La nuance est mince. Bon courage.
- `05` Regardez-vous. Souvenez-vous de qui a mal joué. Tout le monde a mal joué. Voilà qui n'aide pas.
- `06` De la mesure dont vous mesurez. C'est écrit en haut. Vous ne lisez jamais ce qui est écrit en haut.

**`tribunal_long`** · priorité 1 · chance 60 %  
*Le débat du tribunal dure depuis plus de 90 secondes.*

- `01` Vous parlez depuis longtemps. Celui qui parle le plus n'a pas forcément quelque chose à cacher. Il a forcément quelque chose à dire, hélas.
- `02` J'entends beaucoup de : je le sens. C'est une preuve, chez vous.
- `03` Quelqu'un se défend très bien. Trop bien. Ou alors juste bien. Vous ne saurez pas. C'est le sel de la chose.

**`tribunal_sans_majorite`** · priorité 3 · chance 100 %  
*Tribunal : des noms ont été écrits, mais aucune majorité.*

- `01` Deux voix ne font pas un jugement. Elles font un soupçon. Vous repartez avec. Il tiendra chaud.
- `02` Pas de majorité. Vous n'arrivez même pas à vous mettre d'accord sur qui détester.
- `03` Personne n'est condamné. Le possédé vous remercie. Il ne le dira pas. Il est occupé à avoir l'air soulagé, comme vous.
- `04` Des noms partout, une décision nulle part. C'est un tribunal, ou un tirage au sort.
- `05` Vous avez chacun votre coupable. C'est commode. Ça évite de discuter.

**`tribunal_personne`** · priorité 3 · chance 100 %  
*Tribunal : personne n'a écrit de nom.*

- `01` Personne n'a écrit de nom. Quelle confiance. Quelle naïveté. Je confonds toujours les deux.
- `02` Aucun bulletin. Vous vous aimez trop. Ou vous vous craignez trop. Le résultat est le même sur la fiche.
- `03` Vous n'avez jugé personne. C'est noté. Dans les deux colonnes.

**`tribunal_innocent`** · priorité 3 · chance 100 %  
*Tribunal : un innocent est condamné.*

- `01` Un innocent. Vous avez condamné un innocent. À la majorité. Avec conviction. Je suis presque ému.
- `02` Ce n'était pas lui. Il vous l'avait dit. Vous avez trouvé qu'il le disait mal.
- `03` Raté. Le possédé a dû trouver ça délicieux. Il n'a rien eu à faire. Vous jugez très bien tout seuls.
- `04` Vous avez chassé le mauvais. Il reste parmi vous, avec une malédiction et de très bonnes raisons de vous en vouloir.
- `05` Erreur judiciaire. La première. Je ne compte pas les suivantes, je n'ai que deux mains.
- `06` Ce n'était pas lui. Présentez vos excuses. Non. Laissez. Vous les feriez mal.

**`tribunal_trouve`** · priorité 3 · chance 100 %  
*Tribunal : le possédé est démasqué (et le sort retombe sur un autre).*

- `01` C'était lui. Vous avez trouvé. Je relis. Oui. Ne me demandez pas comment vous avez fait. Vous ne le savez pas non plus.
- `02` Démasqué. Félicitations. Il tousse, il est délivré, et le sort retombe déjà sur un autre. Vous avez gagné une page.
- `03` Bravo. Vous aviez raison. Ça vous arrive. Ne changez rien, surtout. Vous ne saviez pas ce que vous faisiez.
- `04` Il est délivré. C'est donc le seul d'entre vous dont on soit sûr. Les trois autres, en revanche.
- `05` Trouvé. Et aussitôt remplacé. C'est un poste, voyez-vous. Il est toujours pourvu.

### Carole Hotel et boutique

**`hotel_arrivee`** · priorité 2 · chance 100 %  
*La table arrive au Carole Hotel.*

- `01` Le Carole Hotel. Les draps sont propres. Je n'ai pas dit qu'ils étaient à vous.
- `02` Un hôtel. Enfin un endroit où personne ne veut vous ranger. On veut seulement vous faire payer.
- `03` Vous avez une chambre. Ne lisez pas le numéro. Ne demandez pas pourquoi. Dormez.
- `04` Le Carole. Trois étoiles. Deux sont tombées. La troisième hésite.
- `05` ◆ Reposez-vous. La tenancière ne vous regardera pas. Elle a ses raisons. Elles sont cousues.

**`boutique_entree`** · priorité 1 · chance 60 %  
*Un joueur ouvre la boutique du Colporteur.*

- `01` Le Colporteur. Un chat. Il vend des mentions. Il ne dit pas d'où elles viennent. Ne demandez pas ce qu'il y a dans les bocaux.
- `02` Achetez quelque chose. Ou regardez les bocaux en faisant semblant de comprendre. Tout le monde fait ça.
- `03` Il propose d'améliorer une carte. Il ne propose pas de vous améliorer, vous. Il connaît ses limites.

**`boutique_rien`** · priorité 1 · chance 40 %  
*Un joueur quitte la boutique sans rien acheter.*

- `01` Il n'a rien acheté. Il économise. Pour quoi, on se le demande. Il n'y a pas de chapitre où l'on rembourse.
- `02` Rien. Le chat vous regarde partir. Il ne dit rien. C'est pire.

### La Dîme

**`dime_monte`** · priorité 1 · chance 40 %  
*La Dîme monte d'un cran ou plus.*

- `01` La Dîme monte. Une paupière s'ouvre un peu plus. Ce n'est rien. Il en reste.
- `02` Un cran de plus. Je ne vous dis pas ce qui se passe à dix. Continuez comme ça, vous verrez bien.
- `03` La Dîme a encore monté. Quelqu'un s'en réjouit. Il a la même tête que vous.

**`dime_haute`** · priorité 2 · chance 100 %  
*La Dîme atteint 8 pour la première fois de la partie.*

- `01` Huit crans sur dix. À ce rythme, je range mon pupitre avant la fin du chapitre.
- `02` La paupière est presque ouverte. Je vous conseillerais bien de vous dépêcher, mais vous êtes déjà en retard.

### Fins et à-côtés

**`victoire_allies`** · priorité 3 · chance 100 %  
*Les alliés battent Melchisédech.*

- `01` Vous avez gagné. C'est écrit. Je l'ai relu trois fois. Je ne comprends pas, mais c'est écrit.
- `02` Fin. Vous êtes arrivés en haut. Je n'ai plus de page. Je ne sais pas quoi faire de mes mains.
- `03` Bravo. Sincèrement. Ne le répétez pas.

**`victoire_possede`** · priorité 3 · chance 100 %  
*Le possédé gagne le combat final.*

- `01` Le possédé a gagné. Seul contre trois. On lui avait pourtant laissé toutes ses chances de perdre.
- `02` Trois contre un, et c'est le un qui reste. Vous aviez l'avantage du nombre. Seulement du nombre.
- `03` C'est fini. L'un de vous a très bien joué. Depuis le début. Contre vous.

**`inactivite`** · priorité 1 · chance 100 %  
*Personne n'a rien fait depuis 60 secondes, hors vote et tribunal (au plus une fois toutes les cinq minutes).*

- `01` Je suis toujours là. Je le précise parce que, pour vous, on se pose la question.
- `02` Personne ne joue. C'est encore ce que vous faites avec le moins de dégâts.
- `03` J'attends. J'ai l'éternité. C'est le seul avantage du poste.

**`depart`** · priorité 2 · chance 100 %  
*Un joueur quitte la partie pour revenir au menu.*

- `01` Vous partez. Bien. Je marque la page. Elle n'en avait pas besoin, vous n'êtes pas allés loin.
- `02` À bientôt. Vous reviendrez. Ils reviennent tous. C'est la seule chose qui me fasse peur.
