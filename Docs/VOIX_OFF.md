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

- Un fichier par réplique : `Unity/Assets/_Project/Resources/Audio/VoixOff/<clé>_<numéro>.ogg` (mono, 44,1 kHz, volume égalisé à -18 LUFS). C'est la convention du fil prototype : la clé est celle que le jeu émet, les variantes sont numérotées à partir de 1.
- Les clés que le jeu émet déjà (`ArcanaGame.cs`) sont toutes servies : `chapitre_*`, `victoire`, `gardien_*`, `gardien_vaincu`, `heros_tombe`, `grand_arcane`, `combat_long`, `vote_ouvert`, `vote_desaccord`, `vote_egalite`, `vote_unanime`, `hotel`, `tribunal_ouvert`, `tribunal_rien`, `tribunal_juste`, `tribunal_erreur`, `combat_final`, `fin_restes`, `fin_melchisedech`. Les autres clés de ce document sont des propositions : elles demandent chacune un petit branchement côté jeu.
- Les variantes par bête portent le nom de la bête à la fin de la clé (`heros_tombe_crapaud`). Si la variante existe, le jeu tire une fois sur deux dans la variante, une fois sur deux dans la liste commune.
- Les répliques marquées ④ supposent une table de quatre joueurs (« Vous êtes quatre », « Deux contre deux ») : à écarter quand on joue à deux ou trois. Le champ `table_de_quatre` du JSON le dit.
- La voix : preset « Gideon » de Higgsfield (modèle `elevenlabs_v4`), choisie par Loïc le 2026-12-07 après écoute de trois essais.

## 5. Les répliques (271 répliques, 93 déclencheurs)

Chaque déclencheur est une clé du jeu ; chaque réplique a son fichier `<clé>_<numéro>.ogg`. Priorité : 3 passe toujours et coupe la file, 2 passe si le Lecteur ne parle pas déjà, 1 respecte en plus le temps de repos. Chance : probabilité que la réplique parte quand le déclencheur arrive. ◆ : malaise marqué, à garder rare. ④ : la réplique suppose une table de quatre joueurs, à écarter à deux ou trois.

### Début de partie

**`partie_debut`** · priorité 3 · chance 100 %  
*Début de partie, juste après la cinématique de la possession.*

- `partie_debut_1` ④ Quatre bêtes, un chemin, et une odeur de pain. J'ai déjà lu cette page. Elle ne s'arrange pas.
- `partie_debut_2` On m'a demandé de lire tout ceci à voix haute. Personne n'a précisé pour qui. Allez-y. Je vous regarde.
- `partie_debut_3` ④ Vous êtes quatre. L'un de vous a déjà mangé. Les trois autres vont passer la soirée à le chercher au mauvais endroit.
- `partie_debut_4` Bienvenue. Rangez vos espoirs dans le casier prévu à cet effet. Il n'y a pas de casier.
- `partie_debut_5` Nouvelle lecture. Mêmes bêtes, mêmes erreurs, je suppose. Surprenez-moi. Non, vraiment. Ça me changerait.
- `partie_debut_6` Je précise que je ne suis pas de votre côté. Je ne suis du côté de personne. Je suis au pupitre.

**`partie_reprise`** · priorité 3 · chance 100 %  
*Nouvelle partie lancée après une défaite dans la même session (remplace partie_debut).*

- `partie_reprise_1` Vous revoilà. La page était à peine sèche.
- `partie_reprise_2` Encore vous. J'admire la persévérance. C'est le nom poli de ce que vous faites.
- `partie_reprise_3` On reprend au début. Je connais le texte par cœur. Vous, visiblement, toujours pas.
- `partie_reprise_4` La dernière fois s'est mal terminée. Je le dis pour ceux qui n'écoutaient pas. C'est-à-dire tout le monde.

**`classe_rat`** · priorité 1 · chance 50 %  
*Un joueur verrouille le Rat à l'écran de choix des classes.*

- `classe_rat_1` Le Rat. Un choix qui en dit long. Je ne dirai pas sur quoi.
- `classe_rat_2` Quelqu'un a pris le Rat. Surveillez vos babioles. Et vos attentes.

**`classe_crapaud`** · priorité 1 · chance 50 %  
*Un joueur verrouille le Crapaud.*

- `classe_crapaud_1` Le Crapaud. Gros, lent, couvert d'armure. Enfin quelqu'un qui assume.
- `classe_crapaud_2` Quelqu'un a pris le Crapaud. Il encaissera pour vous. Il vous le rappellera.

**`classe_hibou`** · priorité 1 · chance 50 %  
*Un joueur verrouille le Hibou.*

- `classe_hibou_1` Le Hibou. Celui qui sait tout, et qui le dit trop tard.
- `classe_hibou_2` Quelqu'un a pris le Hibou. Il veille. C'est ce qu'on dit quand on ne fait rien.

**`classe_serpent`** · priorité 1 · chance 50 %  
*Un joueur verrouille le Serpent.*

- `classe_serpent_1` Le Serpent. Personne ne lui fait confiance. Pour une fois, ce ne sera pas à cause du possédé.
- `classe_serpent_2` Quelqu'un a pris le Serpent. Il change de peau à chaque combat. D'avis aussi.

**`classes_choisies`** · priorité 2 · chance 100 %  
*Les quatre classes sont verrouillées, juste avant le tirage du possédé.*

- `classes_choisies_1` Tout le monde a choisi. Le sort va tomber sur l'un de vous. Faites comme si de rien n'était. Vous ferez ça toute la partie.
- `classes_choisies_2` Les rôles sont distribués. Regardez-vous bien. C'est la dernière fois que vous vous faites confiance.

### Chapitres et chemin

**`chapitre_echelle`** · priorité 3 · chance 100 %  
*Carton du chapitre I, L'Échelle.*

- `chapitre_echelle_1` L'Échelle. Montée seulement. Ça tombe bien, vous n'aviez nulle part où redescendre.
- `chapitre_echelle_2` Premier ciel. Des blés, des chaussures, une échelle. On commence doucement. Ça ne durera pas.

**`chapitre_firmament`** · priorité 3 · chance 100 %  
*Carton du chapitre II, Le Firmament.*

- `chapitre_firmament_1` Le Firmament. Ne touchez pas aux robinets. Je le dis parce que l'un de vous allait le faire.
- `chapitre_firmament_2` Deuxième ciel. C'est humide et ça résonne. Parlez moins fort. On vous entend réfléchir.

**`chapitre_jardin`** · priorité 3 · chance 100 %  
*Carton du chapitre III, Le Jardin.*

- `chapitre_jardin_1` Le Jardin. Ne touchez à rien. On n'a touché à rien. Vous serez les premiers à tout abîmer.
- `chapitre_jardin_2` Troisième ciel. Tout y est parfait depuis toujours. Et puis vous êtes arrivés.

**`chapitre_mer`** · priorité 3 · chance 100 %  
*Carton du chapitre IV, La Mer de Verre.*

- `chapitre_mer_1` La Mer de Verre. Silence. On vous voit. Moi aussi, d'ailleurs. Ce n'est pas un spectacle.
- `chapitre_mer_2` Quatrième ciel. Le sol est une vitre. Ne regardez pas en bas. Vous y êtes déjà passés, et c'était médiocre.

**`chapitre_cite`** · priorité 3 · chance 100 %  
*Carton du chapitre V, La Cité aux Douze Portes.*

- `chapitre_cite_1` La Cité aux Douze Portes. Rien de souillé n'entrera. Essuyez vos pattes. Toutes.
- `chapitre_cite_2` Cinquième ciel. Des millions de chambres, toutes libres. Vous n'avez pas réservé. Ça va quand même poser un problème.

**`chapitre_salem`** · priorité 3 · chance 100 %  
*Carton du chapitre VI, Salem.*

- `chapitre_salem_1` Salem. C'est prêt. On n'attendait plus que vous. C'est dire où nous en sommes.
- `chapitre_salem_2` Dernier ciel. Il n'y a presque plus rien sur la page. Essayez de ne pas la salir.

**`carte_lente`** · priorité 1 · chance 60 %  
*Sur la carte du chapitre, personne n'a choisi de chemin depuis 30 secondes.*

- `carte_lente_1` ④ Deux chemins. Quatre avis. Prenez votre temps. La page ne va pas se tourner toute seule. Enfin, si. Mais plus tard.
- `carte_lente_2` Vous hésitez. C'est touchant. Les deux chemins mènent au même endroit, vous savez. Vers le haut.
- `carte_lente_3` Je pourrais lire autre chose en attendant. Non. Je n'ai que vous. Ça donne une idée de ma journée.
- `carte_lente_4` Choisissez. N'importe lequel. Vous le regretterez de la même façon.

**`zone_secrete`** · priorité 2 · chance 100 %  
*La table entre dans une zone secrète.*

- `zone_secrete_1` Tiens. Cette page n'est pas dans mon exemplaire. Continuez. Faites comme si je n'étais pas là. Je vais faire pareil.
- `zone_secrete_2` Vous n'êtes pas censés être ici. Moi non plus. Nous allons tous nous taire. C'est encore ce que vous faites de mieux.
- `zone_secrete_3` Un endroit qui n'existe pas. Je le lis quand même. On ne me paie pas pour avoir des doutes.

### Combat : ouverture

**`combat_debut`** · priorité 1 · chance 35 %  
*Début d'un combat normal.*

- `combat_debut_1` Des anges. Ils sont polis, ils sont nombreux, et ils ont plus d'yeux que vous d'idées.
- `combat_debut_2` Un combat. Rappel : vous avez trois énergies par tour. Certains d'entre vous en gaspillent quatre.
- `combat_debut_3` Les revoilà. Tâchez de vous coordonner. Je plaisante. Faites comme d'habitude.
- `combat_debut_4` On vous regarde. De partout. Ça ne vous a jamais rendus meilleurs, mais on continue d'essayer.
- `combat_debut_5` Piochez. Avec un peu de chance, vous aurez de bonnes cartes. Avec beaucoup de chance, vous saurez quoi en faire.
- `combat_debut_6` Un ange annonce ce qu'il va faire avant de le faire. Vous devriez essayer entre vous.
- `combat_debut_7` Combat. Je résume la stratégie de la table : chacun pour soi, et on s'étonnera après.
- `combat_debut_8` Ils ne vous veulent aucun mal. Ils veulent vous ranger. C'est différent. C'est pire.

**`combat_elite`** · priorité 2 · chance 70 %  
*Début d'un combat d'élite.*

- `combat_elite_1` Celui-ci est plus gros que les autres. Je le précise au cas où votre plan serait le même.
- `combat_elite_2` Une élite. Le mot veut dire qu'elle est meilleure que vous. Ce n'est pas un grand compliment.
- `combat_elite_3` Je vous conseille de vous parler, cette fois. Je sais. Je demande beaucoup.
- `combat_elite_4` Ah. Ce passage-là. J'aime bien ce passage. Il est court.

**`gardien`** · priorité 3 · chance 100 %  
*Début d'un combat contre un gardien (boss de chapitre) : répliques communes, en plus de celles du gardien.*

- `gardien_1` Un boss. C'est le moment où l'on découvre qui a construit son deck, et qui a ramassé des cartes parce qu'elles étaient jolies.
- `gardien_2` ④ Respirez. Comptez vos cartes. Comptez-vous. Vous êtes toujours quatre. Profitez-en.
- `gardien_3` Voici quelqu'un d'important. Tenez-vous droits. Enfin, comme vous pouvez.
- `gardien_4` Je vais lire lentement. Ce passage est généralement le dernier.

**`gardien_echelle`** · priorité 3 · chance 100 %  
*Avant le gardien de L'Échelle : Gabriel aux Mille Yeux.*

- `gardien_echelle_1` Gabriel. Mille yeux, et pas un seul pour vous trouver intéressants.
- `gardien_echelle_2` Il a dit : ne crains point. Il le dit à chaque fois. Ça n'a jamais rassuré personne.
- `gardien_echelle_3` ④ Gabriel aux Mille Yeux. Vous en avez huit, à vous quatre. Faites le calcul.

**`gardien_firmament`** · priorité 3 · chance 100 %  
*Avant le gardien du Firmament : La Lune.*

- `gardien_firmament_1` La Lune. Elle confirme tout ce qu'on veut. Demandez-lui si vous allez gagner. Vous verrez, elle est charmante.
- `gardien_firmament_2` Voici la Lune. Elle est au bout d'une perche. Ne le lui faites pas remarquer.

**`gardien_jardin`** · priorité 3 · chance 100 %  
*Avant le gardien du Jardin : Le Vivant.*

- `gardien_jardin_1` Le Vivant. Trois faces, une épée de feu, et un jardin à garder. Vous avez marché sur la pelouse.
- `gardien_jardin_2` Il a trois visages. Aucun n'a l'air content de vous voir. J'ai vérifié les trois.

**`gardien_mer`** · priorité 3 · chance 100 %  
*Avant le gardien de La Mer de Verre : Le Séraphin.*

- `gardien_mer_1` Le Séraphin. Il se couvre le visage de deux ailes. Ne le prenez pas pour vous. Enfin, si. Un peu.
- `gardien_mer_2` Il tient une braise. Il veut vous la poser sur les lèvres. C'est une politesse, chez eux. Déclinez.

**`gardien_cite`** · priorité 3 · chance 100 %  
*Avant le gardien de La Cité aux Douze Portes : La Justice.*

- `gardien_cite_1` La Justice. Une balance, une épée, un pupitre. Il n'est pas contre vous. Il est au dossier. Le dossier, lui, est contre vous.
- `gardien_cite_2` Un collègue. Lui aussi a un pupitre. Le sien sert à quelque chose.

**`gardien_vaincu`** · priorité 3 · chance 100 %  
*Un gardien (boss de chapitre) est vaincu.*

- `gardien_vaincu_1` Il est à terre. Tous ses yeux sont fermés. Je ne pensais pas lire ça aujourd'hui.
- `gardien_vaincu_2` Vous avez battu quelqu'un d'important. Il y aura des papiers à remplir. Pas par vous. Vous ne savez pas remplir.
- `gardien_vaincu_3` Le gardien est vaincu. Le ciel suivant est ouvert. Je ne vous félicite pas. Ça vous ralentirait.
- `gardien_vaincu_4` Bien. Un ciel de moins. Ne comptez pas ceux qui restent. Ça gâche.

**`combat_final`** · priorité 3 · chance 100 %  
*Début du combat final : le possédé joue Melchisédech, à trois contre un.*

- `combat_final_1` ④ Nous y voilà. Trois contre un. Vous savez enfin qui c'était. Certains diront qu'ils s'en doutaient. Ils mentent.
- `combat_final_2` Melchisédech. Il a fait apporter du pain. C'est la moindre des choses, vu le temps que vous avez mis à monter.
- `combat_final_3` Dernière page. L'un de vous est assis de l'autre côté de la table. Il a l'air mieux installé.
- `combat_final_4` Je ne vous souhaite pas bonne chance. Ce n'est pas écrit.

**`gardien_emballe`** · priorité 2 · chance 100 %  
*Un boss passe sous son seuil et s'emballe (40 % pour Gabriel, 35 % pour Melchisédech).*

- `gardien_emballe_1` Il s'emballe. C'est le signe que vous faisiez quelque chose de bien. Ça ne va pas durer.
- `gardien_emballe_2` Ah. Vous l'avez contrarié. Je n'aurais pas fait ça. Mais je ne fais jamais rien.
- `gardien_emballe_3` Seconde moitié du combat. La première était la moitié facile. Je vous le dis maintenant.

### Combat : pendant le tour

**`tour_dernier`** · priorité 1 · chance 40 %  
*Tous les héros ont terminé leur tour sauf un, depuis 20 secondes.*

- `tour_dernier_1` ④ Trois ont fini. Un réfléchit encore. Je ne dirai pas lequel. Tout le monde le regarde déjà.
- `tour_dernier_2` Prenez votre temps. Vous avez cinq cartes. C'est vrai que c'est beaucoup, cinq.
- `tour_dernier_3` On attend. Les anges attendent. Même eux commencent à trouver ça long, et ils sont éternels.
- `tour_dernier_4` Quelqu'un hésite entre deux cartes. Les deux sont mauvaises. Je vous fais gagner du temps.
- `tour_dernier_5` Si c'est une stratégie, elle est très lente. Si ce n'en est pas une, elle est très lente aussi.
- `tour_dernier_6` Je peux relire le tour d'avant, si vous voulez. Il était aussi long.

**`tour_dernier_rat`** · priorité 1 · chance 40 %  
*Comme tour_dernier, quand le retardataire est le Rat.*

- `tour_dernier_rat_1` Le Rat réfléchit. C'est nouveau. Laissons-lui le temps de s'habituer.

**`tour_dernier_crapaud`** · priorité 1 · chance 40 %  
*Comme tour_dernier, quand le retardataire est le Crapaud.*

- `tour_dernier_crapaud_1` Le Crapaud hésite. Entre une défense et une défense, j'imagine.

**`tour_dernier_hibou`** · priorité 1 · chance 40 %  
*Comme tour_dernier, quand le retardataire est le Hibou.*

- `tour_dernier_hibou_1` Le Hibou médite. Il garde ses cartes pour plus tard. À ce rythme, il n'y aura pas de plus tard.

**`tour_dernier_serpent`** · priorité 1 · chance 40 %  
*Comme tour_dernier, quand le retardataire est le Serpent.*

- `tour_dernier_serpent_1` Le Serpent calcule. Il lui reste de l'énergie, des cartes, et aucune décision.

**`energie_restante`** · priorité 1 · chance 25 %  
*Un héros termine son tour avec 2 énergies ou plus. Seulement si l'énergie des autres est affichée à toute la table.*

- `energie_restante_1` Il restait de l'énergie sur la table. Je le signale. Je ne juge pas. Si. Je juge.
- `energie_restante_2` Fin du tour, et de l'énergie non dépensée. Vous la gardez pour quoi, au juste. Elle ne se garde pas.
- `energie_restante_3` Quelqu'un a fini son tour avec de quoi jouer. Je ne dis pas que c'est louche. Je dis que c'est noté.

**`gros_coup`** · priorité 1 · chance 40 %  
*Un héros perd d'un seul coup 30 % ou plus de ses PV maximum.*

- `gros_coup_1` Ça, c'était annoncé. C'était écrit au-dessus de sa tête. En gros.
- `gros_coup_2` Aïe. Enfin, aïe pour vous. Moi, je trouve que la page gagne en rythme.
- `gros_coup_3` L'ange avait prévenu. Quelqu'un pouvait bloquer. Personne ne l'a fait. C'est beau, une équipe.
- `gros_coup_4` Un coup pareil, ça se voyait venir de trois ciels plus bas.
- `gros_coup_5` Je note : encaisser avec le visage. Technique audacieuse. Peu reprise depuis.

**`gros_coup_crapaud`** · priorité 1 · chance 40 %  
*Comme gros_coup, quand c'est le Crapaud qui encaisse.*

- `gros_coup_crapaud_1` Le Crapaud a tout pris. C'est son travail. Il le fait mal, mais il le fait.

**`gros_coup_rat`** · priorité 1 · chance 40 %  
*Comme gros_coup, quand c'est le Rat.*

- `gros_coup_rat_1` Le Rat a pris le coup. Il est petit, pourtant. Il fallait viser.

**`gros_coup_hibou`** · priorité 1 · chance 40 %  
*Comme gros_coup, quand c'est le Hibou.*

- `gros_coup_hibou_1` Le Hibou l'avait vu venir. Il voit tout venir. Ça ne l'a pas aidé.

**`gros_coup_serpent`** · priorité 1 · chance 40 %  
*Comme gros_coup, quand c'est le Serpent.*

- `gros_coup_serpent_1` Le Serpent a pris cher. Il muera. C'est ce qu'il fait quand ça va mal. Il mue souvent.

**`pv_bas`** · priorité 1 · chance 40 %  
*Un héros passe sous 25 % de ses PV.*

- `pv_bas_1` Quelqu'un, ici, tient debout par habitude.
- `pv_bas_2` Je ne veux inquiéter personne, mais l'un de vous est surtout composé de regrets, à ce stade.
- `pv_bas_3` Il serait temps de soigner quelqu'un. Ou de lui dire au revoir. Les deux se défendent.
- `pv_bas_4` ④ Il lui reste très peu de vie. Et trois camarades. C'est-à-dire très peu de vie.

**`heros_tombe`** · priorité 2 · chance 80 %  
*Un héros tombe à 0 PV.*

- `heros_tombe_1` ④ Un de moins. Vous étiez quatre. C'était écrit page un. Il faut suivre.
- `heros_tombe_2` Il est tombé. Il reviendra avec un point de vie et beaucoup de rancune.
- `heros_tombe_3` Et voilà. Je l'avais dit. Je ne l'avais pas dit, mais je l'avais pensé très fort.
- `heros_tombe_4` Quelqu'un vient de tomber. Regardez bien qui n'a pas l'air surpris.
- `heros_tombe_5` ④ Une bête à terre. Les trois autres font semblant d'avoir tout tenté.

**`heros_tombe_crapaud`** · priorité 2 · chance 80 %  
*Comme heros_tombe, quand c'est le Crapaud.*

- `heros_tombe_crapaud_1` Le Crapaud est tombé. Celui qui devait encaisser pour tout le monde. Vous voilà bien.

**`heros_tombe_rat`** · priorité 2 · chance 80 %  
*Comme heros_tombe, quand c'est le Rat.*

- `heros_tombe_rat_1` Le Rat est tombé. Ses babioles sont à qui veut. Personne ne veut.

**`heros_tombe_hibou`** · priorité 2 · chance 80 %  
*Comme heros_tombe, quand c'est le Hibou.*

- `heros_tombe_hibou_1` Le Hibou est tombé. Il veillait sur vous. Personne ne veillait sur lui. C'est d'une logique.

**`heros_tombe_serpent`** · priorité 2 · chance 80 %  
*Comme heros_tombe, quand c'est le Serpent.*

- `heros_tombe_serpent_1` Le Serpent est tombé. Cette fois, ce n'est pas une mue. J'ai vérifié.

**`armure_perdue`** · priorité 1 · chance 30 %  
*Un héros perd 15 points d'armure ou plus en fin de tour sans avoir été attaqué.*

- `armure_perdue_1` Beaucoup d'armure. Contre rien du tout. La prudence est une vertu. Ici, elles finissent toutes mal.
- `armure_perdue_2` Personne ne vous attaquait. Vous vous êtes protégé quand même. On n'est jamais trop seul.
- `armure_perdue_3` Toute cette armure pour un ange qui regardait ailleurs.

**`acharnement`** · priorité 1 · chance 40 %  
*Un ennemi est achevé par un coup qui fait au moins trois fois ses PV restants.*

- `acharnement_1` Il ne lui restait presque rien. Vous avez tout mis. Le message est passé.
- `acharnement_2` C'était beaucoup. Il était déjà en train de partir.
- `acharnement_3` La prochaine fois, gardez-en pour le suivant. Il y a toujours un suivant.

**`grand_arcane`** · priorité 2 · chance 80 %  
*Un Grand Arcane éclate.*

- `grand_arcane_1` Le Grand Arcane. Tous les Présages, un seul ennemi, au bon moment. Je relis. Oui. C'est bien vous. C'est écrit.
- `grand_arcane_2` Vous vous êtes coordonnés. Je ne sais pas quoi dire. Ça ne m'arrive jamais.
- `grand_arcane_3` Bien. Voilà. Ne me regardez pas comme ça. J'ai dit bien. Une fois.
- `grand_arcane_4` Un Grand Arcane. Si l'un de vous sabote cette table, il s'y prend très mal.
- `grand_arcane_5` C'était presque beau. Je retire presque. Non. Je le laisse.

**`grand_arcane_rate`** · priorité 2 · chance 60 %  
*Il ne manquait qu'un seul Présage sur un ennemi, et un Présage s'efface avant que le dernier arrive.*

- `grand_arcane_rate_1` Il manquait un Présage. Un seul. Quelqu'un ne l'avait pas pioché, sans doute. C'est toujours la faute de la pioche.
- `grand_arcane_rate_2` On y était presque. Presque, c'est le mot préféré de cette table.
- `grand_arcane_rate_3` Le Grand Arcane n'aura pas lieu. Ne cherchez pas le coupable. Si. Cherchez. C'est le jeu.

**`entraide`** · priorité 1 · chance 15 %  
*Un héros donne de l'armure, de la force, de l'énergie ou un soin à un allié.*

- `entraide_1` Il a aidé un camarade. Par bonté. Ou pour qu'on s'en souvienne au tribunal.
- `entraide_2` Un geste généreux. Notez-le. Ce genre de chose sert d'alibi, plus tard.
- `entraide_3` De l'entraide. Comme c'est suspect.

**`voix_murmure`** · priorité 1 · chance 30 %  
*Une Voix est annoncée à la table (« Une voix murmure… »), quel que soit son auteur.*

- `voix_murmure_1` Une voix a murmuré. Ce n'était pas moi. Moi, je parle distinctement.
- `voix_murmure_2` Une voix murmure. Peut-être l'un de vous. Peut-être pas. Je sais lequel des deux. Je garde ça pour moi.
- `voix_murmure_3` Encore un murmure. Vous vous regardez tous. C'est exactement ce qu'il voulait. S'il existe.

**`combat_long`** · priorité 1 · chance 100 %  
*Le combat traîne : septième tour atteint (une fois par combat).*

- `combat_long_1` Ce combat s'éternise. Je précise que les anges ne se fatiguent pas. Vous, si. Ça s'entend.
- `combat_long_2` Ce combat dure. J'ai lu des chapitres entiers plus courts que ce tour.
- `combat_long_3` Vous y êtes encore. Eux aussi. À ce stade, c'est une colocation.
- `combat_long_4` On m'avait promis une demi-heure. Environ.

### Combat : les quatre bêtes

**`crapaud_armure`** · priorité 1 · chance 30 %  
*Le Crapaud joue sa troisième carte d'armure du tour.*

- `crapaud_armure_1` Le Crapaud se protège. Encore. Un jour il attaquera, et ce sera un événement.
- `crapaud_armure_2` Le Crapaud garde son armure. Il la garde très bien. Les autres, moins.

**`crapaud_provoque`** · priorité 1 · chance 30 %  
*Le Crapaud joue une provocation.*

- `crapaud_provoque_1` Le Crapaud provoque un ange. C'est courageux. C'est le mot qu'on emploie juste avant regrettable.

**`rat_babioles`** · priorité 1 · chance 30 %  
*Le Rat joue sa cinquième carte du tour.*

- `rat_babioles_1` Le Rat a joué beaucoup de cartes. Aucune ne faisait grand-chose. C'était très animé.
- `rat_babioles_2` Encore une babiole. Le Rat joue comme on vide ses poches.

**`rat_gage`** · priorité 1 · chance 20 %  
*Le Rat pose un Gage.*

- `rat_gage_1` Le Rat pose un Gage. Il parie sur la fin de quelqu'un d'autre. Enfin un qui a compris le jeu.

**`hibou_passif`** · priorité 1 · chance 30 %  
*Le Hibou termine son tour en ayant joué une carte ou moins.*

- `hibou_passif_1` Le Hibou garde ses cartes pour plus tard. Ce n'est plus une main, c'est une collection.
- `hibou_passif_2` Le Hibou n'a presque rien joué. Il attend le bon moment. Il l'attend depuis le début.

**`hibou_benit`** · priorité 1 · chance 20 %  
*Le Hibou bénit un allié.*

- `hibou_benit_1` Le Hibou bénit un camarade. Au hasard, je crois. La bénédiction aussi a l'air surprise.

**`hibou_intention`** · priorité 1 · chance 30 %  
*Début d'un tour où un ange cache son intention, avec un Hibou à la table.*

- `hibou_intention_1` Le Hibou voit ce que l'ange prépare. Il va vous le dire. Ou pas. Fiez-vous à lui. Vous n'avez que ça.

**`serpent_mue`** · priorité 1 · chance 20 %  
*Le Serpent joue une carte à Mue.*

- `serpent_mue_1` Le Serpent brûle une carte. Elle ne reviendra pas. Il a l'air sûr de lui. Il a toujours l'air sûr de lui.

**`serpent_brulure`** · priorité 1 · chance 20 %  
*Le Serpent pose de la Brûlure.*

- `serpent_brulure_1` Du poison. Le Serpent ne tue personne, il attend que ça se fasse. C'est une forme de politesse.

**`serpent_x`** · priorité 1 · chance 40 %  
*Le Serpent dépense toute son énergie dans un sort à X.*

- `serpent_x_1` Le Serpent a tout dépensé dans un seul sort. On appelle ça un plan, quand ça marche.

### Combat : la fin

**`victoire`** · priorité 1 · chance 50 %  
*Combat gagné.*

- `victoire_1` Vous avez gagné. Je relis la phrase. Elle est correcte.
- `victoire_2` Victoire. Ne vous habituez pas.
- `victoire_3` Les anges sont à terre, les yeux fermés. Vous êtes debout, les yeux ouverts. Ça ne prouve rien.
- `victoire_4` ④ C'est gagné. Chacun de vous pense que c'est grâce à lui. Trois d'entre vous se trompent. Peut-être quatre.
- `victoire_5` Bien joué. Je dis ça à la table. Individuellement, ce serait malhonnête.
- `victoire_6` Fin du combat. Choisissez un souvenir. Prenez le plus beau, comme d'habitude. Ne lisez surtout pas ce qu'il fait.
- `victoire_7` Vous avez gagné. C'est une mauvaise nouvelle pour l'un d'entre vous. Il sourit quand même. Regardez.
- `victoire_8` Suivant.

**`victoire_juste`** · priorité 2 · chance 80 %  
*Combat gagné avec au moins un héros à terre, ou toute la table sous 30 % de PV.*

- `victoire_juste_1` Vous appelez ça une victoire. Soit. Moi, j'appelle ça un sursis. Mais c'est vous qui tenez les cartes.
- `victoire_juste_2` Gagné. De justesse. À la prochaine page, il n'y aura plus de justesse.
- `victoire_juste_3` Vous avez survécu. Le verbe est exact. Je n'en choisirais pas un plus flatteur.
- `victoire_juste_4` C'était laid. Ça compte quand même. C'est tout le charme de ce livre.

**`victoire_propre`** · priorité 2 · chance 80 %  
*Combat gagné en trois tours ou moins, ou sans qu'aucun héros perde de PV.*

- `victoire_propre_1` Rapide. Propre. Je cherche une remarque. Laissez-moi un instant. Non. Rien. C'est agaçant.
- `victoire_propre_2` ④ Pas une égratignure. Qui êtes-vous, et qu'avez-vous fait des quatre autres.
- `victoire_propre_3` Déjà fini. Les anges n'ont pas eu le temps d'être polis.

**`butin_rien`** · priorité 1 · chance 50 %  
*Un joueur ne prend aucun souvenir après un combat.*

- `butin_rien_1` Il n'a rien pris. Trois souvenirs offerts, et rien. Il préfère ne pas se souvenir. Je le comprends.
- `butin_rien_2` Aucune carte. C'est de la discipline, ou de la bouderie. D'ici, on ne distingue pas.

**`butin_lent`** · priorité 1 · chance 40 %  
*Un joueur met plus de 30 secondes à choisir son souvenir alors que les autres ont fini.*

- `butin_lent_1` Trois cartes. Vous n'en prenez qu'une. Ce n'est pas un mariage. Choisissez.
- `butin_lent_2` Il lit les cartes. Toutes. En entier. C'est bien le premier.

**`defaite`** · priorité 3 · chance 100 %  
*Toute la table est tombée.*

- `defaite_1` Voilà. Tout le monde est tombé. Retour à la marge. Je referme.
- `defaite_2` C'est fini. Je le savais dès la page un, mais on m'a demandé de tout lire.
- `defaite_3` ④ Quatre bêtes, aucune debout. L'un de vous a gagné, d'ailleurs. Félicitez-le. Vous saurez enfin qui c'est.
- `defaite_4` Défaite. Ne soyez pas tristes. Il reste toujours un reste. C'est écrit en tout petit.
- `defaite_5` Vous êtes tombés. Ensemble. C'est la seule chose que vous aurez réussie en équipe.
- `defaite_6` Fin. On passe la gomme. Soufflez sur les pelures en sortant.

### Votes des événements

**`vote_ouvert`** · priorité 1 · chance 50 %  
*Un vote d'événement s'ouvre.*

- `vote_ouvert_1` ④ Un vote. Mon moment préféré. Quatre bêtes qui découvrent qu'elles ne sont d'accord sur rien.
- `vote_ouvert_2` Vous allez voter. Parlez-vous d'abord. Mentez-vous, plutôt. C'est plus honnête.
- `vote_ouvert_3` Ne jugez point. Votez quand même. Ce n'est pas de moi. C'est affiché partout.
- `vote_ouvert_4` Une décision collective. Qu'est-ce qui pourrait mal tourner. À part l'un de vous.
- `vote_ouvert_5` Écoutez bien qui plaide pour quoi. Vous ne retiendrez rien, mais ça vous occupera.

**`vote_lent`** · priorité 1 · chance 50 %  
*Un vote est ouvert depuis 20 secondes et il manque encore des bulletins.*

- `vote_lent_1` On attend un bulletin. Un seul. Quelqu'un pèse le pour, le contre, et sa couverture.
- `vote_lent_2` Vous débattez. C'est bien. Aucun de vous n'écoute, mais le volume est là.
- `vote_lent_3` Ce n'est qu'un vote. Vous en raterez d'autres.
- `vote_lent_4` Je peux voter à votre place. Non. Je ne peux pas. J'aurais mieux voté, c'est tout.
- `vote_lent_5` Le temps passe. Celui qui hésite a l'air coupable. Celui qui n'hésite pas aussi. Bon courage.

**`vote_egalite`** · priorité 3 · chance 100 %  
*Résultat d'un vote : égalité, deux contre deux.*

- `vote_egalite_1` ④ Deux contre deux. Une table coupée en deux. Ici, c'est presque une tradition.
- `vote_egalite_2` Égalité. Le sort décidera. Il décide mieux que vous. Il n'a pas d'avis, lui.
- `vote_egalite_3` ④ Deux pour, deux contre. Et dans l'un des deux camps, quelqu'un sourit. Je ne dis pas lequel. Je ne sais pas sourire.
- `vote_egalite_4` Vous n'êtes d'accord sur rien. C'est la première chose que vous faites ensemble.
- `vote_egalite_5` Moitié, moitié. Vous aviez une chance sur deux de vous entendre, et vous l'avez prise à l'envers.
- `vote_egalite_6` Égalité parfaite. On tire au sort. Comme pour le reste.

**`vote_desaccord`** · priorité 2 · chance 100 %  
*Résultat d'un vote : les joueurs n'ont pas tous voté pareil (hors égalité). Répliques valables quel que soit le décompte.*

- `vote_desaccord_1` Vous n'êtes pas d'accord. Je note. Je note toujours. Ça fera un joli dossier pour le tribunal.
- `vote_desaccord_2` Des avis différents. Chez vous, ça s'appelle un débat. Chez nous, ça s'appelle un indice.
- `vote_desaccord_3` Le vote est passé. Pas à l'unanimité. Quelqu'un, ici, voulait autre chose. Il s'en souviendra. Vous aussi, j'espère.
- `vote_desaccord_4` La majorité a parlé. Elle a souvent tort, mais elle a parlé plus fort.

**`vote_3_1`** · priorité 2 · chance 100 %  
*Variante de vote_desaccord quand le décompte est trois contre un (vote public ou secret).*

- `vote_3_1_1` Trois d'accord, un contre. Soit il sait quelque chose, soit il ne sait rien. Dans les deux cas, méfiance.
- `vote_3_1_2` Un seul a voté autrement. Du courage, de la bêtise, ou une mission. Je vous laisse trier.
- `vote_3_1_3` Trois contre un. Le un boude. Les trois se félicitent. Personne n'a relu la question.

**`vote_3_1_public`** · priorité 2 · chance 100 %  
*Trois contre un dans un vote à patte levée (on voit qui a voté quoi).*

- `vote_3_1_public_1` Trois contre un. Il y en a toujours un. Regardez-le bien. Ou ne le regardez pas. C'est peut-être juste le seul à avoir lu.
- `vote_3_1_public_2` Quelqu'un n'est pas d'accord. Retenez son nom. Vous voterez contre lui plus tard, par principe.
- `vote_3_1_public_3` Il a voté seul, devant tout le monde. C'est soit très honnête, soit très bien joué. Je vous laisse dans le doute, il vous va bien.

**`vote_3_1_secret`** · priorité 2 · chance 100 %  
*Trois contre un dans un vote à bulletin secret (on ne voit que le décompte).*

- `vote_3_1_secret_1` Trois contre un, à bulletin secret. L'un de vous sait qu'il est le un. Il fait très bien semblant.
- `vote_3_1_secret_2` Un bulletin contre. Pas de nom dessus. Vous allez quand même en trouver un. Vous trouvez toujours.

**`vote_unanime`** · priorité 2 · chance 70 %  
*Résultat d'un vote : les quatre bulletins sont identiques.*

- `vote_unanime_1` ④ Unanimité. Quatre bulletins identiques. Ça ne veut pas dire que vous êtes d'accord. Ça veut dire que l'un de vous est patient.
- `vote_unanime_2` Tous d'accord. C'est louche. C'est même la chose la plus louche que vous ayez faite.
- `vote_unanime_3` ④ Quatre voix, un seul avis. Je ne pensais pas lire ça un jour. Je le relirai ce soir, pour être sûr.
- `vote_unanime_4` Vous avez tous voté pareil. Y compris celui qui voulait le contraire. Bravo à lui.

**`vote_bloque`** · priorité 3 · chance 100 %  
*Vote à l'unanimité : un seul refus fait tout échouer.*

- `vote_bloque_1` ④ Trois oui. Un non. Un seul bulletin, et tout s'arrête. Quelqu'un, ici, a beaucoup de pouvoir et très peu de visage.
- `vote_bloque_2` Il suffisait d'être tous d'accord. C'était trop demander. Ça l'a toujours été.
- `vote_bloque_3` Quelqu'un a dit non. Peut-être par prudence. Dites-vous ça. Vous dormirez mieux.
- `vote_bloque_4` Un refus anonyme. Chacun jure que ce n'est pas lui. Il y a donc un menteur, ou un bulletin très indépendant.

**`vote_bulletin_en_trop`** · priorité 3 · chance 100 %  
*Le décompte affiche cinq bulletins pour quatre votants.*

- `vote_bulletin_en_trop_1` ④ Cinq bulletins. Quatre votants. Je ne suis pas fort en calcul. Vous non plus, apparemment.
- `vote_bulletin_en_trop_2` Il y a un bulletin de trop. Quelqu'un a triché. Rassurez-vous, vous ne saurez jamais qui.

**`vote_designe`** · priorité 2 · chance 80 %  
*Vote « Désigner » : un joueur vient d'être désigné par les autres.*

- `vote_designe_1` Vous avez pointé quelqu'un du doigt. Ou de la patte. Ça vous vient naturellement, je trouve.
- `vote_designe_2` Il a été désigné. À la majorité. C'est le mot qu'on emploie pour ne pas dire : par les autres.
- `vote_designe_3` Un petit bouc émissaire, en attendant le grand. Vous vous échauffez.

**`vote_girouette`** · priorité 1 · chance 60 %  
*Dans un vote à patte levée, un joueur change deux fois d'avis avant la clôture.*

- `vote_girouette_1` Il a changé d'avis. Deux fois. Les convictions, ici, tiennent moins longtemps que l'armure.
- `vote_girouette_2` Pour, puis contre, puis pour. Une girouette. Les girouettes, au moins, on sait d'où vient le vent.

### Tribunal

**`tribunal_ouvert`** · priorité 3 · chance 100 %  
*Le tribunal s'ouvre au Carole Hotel.*

- `tribunal_ouvert_1` Le tribunal. Salle du petit-déjeuner. Vous allez accuser un ami entre le thé et le café.
- `tribunal_ouvert_2` Écrivez un nom. Ou rien. Personne ne voit qui écrit. C'est ce qui rend la chose si agréable.
- `tribunal_ouvert_3` C'est l'heure de juger. Vous n'avez aucune preuve. Ça ne vous a jamais arrêtés.
- `tribunal_ouvert_4` ④ Rappel : l'un de vous est possédé. Les trois autres jouent seulement mal. La nuance est mince. Bon courage.
- `tribunal_ouvert_5` Regardez-vous. Souvenez-vous de qui a mal joué. Tout le monde a mal joué. Voilà qui n'aide pas.
- `tribunal_ouvert_6` De la mesure dont vous mesurez. C'est écrit en haut. Vous ne lisez jamais ce qui est écrit en haut.

**`tribunal_long`** · priorité 1 · chance 60 %  
*Le débat du tribunal dure depuis plus de 90 secondes.*

- `tribunal_long_1` Vous parlez depuis longtemps. Celui qui parle le plus n'a pas forcément quelque chose à cacher. Il a forcément quelque chose à dire, hélas.
- `tribunal_long_2` J'entends beaucoup de : je le sens. C'est une preuve, chez vous.
- `tribunal_long_3` Quelqu'un se défend très bien. Trop bien. Ou alors juste bien. Vous ne saurez pas. C'est le sel de la chose.

**`tribunal_rien`** · priorité 3 · chance 100 %  
*Tribunal : des noms ont été écrits, mais aucune majorité.*

- `tribunal_rien_1` Deux voix ne font pas un jugement. Elles font un soupçon. Vous repartez avec. Il tiendra chaud.
- `tribunal_rien_2` Pas de majorité. Vous n'arrivez même pas à vous mettre d'accord sur qui détester.
- `tribunal_rien_3` Personne n'est condamné. Le possédé vous remercie. Il ne le dira pas. Il est occupé à avoir l'air soulagé, comme vous.
- `tribunal_rien_4` Des noms partout, une décision nulle part. C'est un tribunal, ou un tirage au sort.
- `tribunal_rien_5` Vous avez chacun votre coupable. C'est commode. Ça évite de discuter.

**`tribunal_personne`** · priorité 3 · chance 100 %  
*Tribunal : personne n'a écrit de nom.*

- `tribunal_personne_1` Personne n'a écrit de nom. Quelle confiance. Quelle naïveté. Je confonds toujours les deux.
- `tribunal_personne_2` Aucun bulletin. Vous vous aimez trop. Ou vous vous craignez trop. Le résultat est le même sur la fiche.
- `tribunal_personne_3` Vous n'avez jugé personne. C'est noté. Dans les deux colonnes.

**`tribunal_erreur`** · priorité 3 · chance 100 %  
*Tribunal : un innocent est condamné.*

- `tribunal_erreur_1` Un innocent. Vous avez condamné un innocent. À la majorité. Avec conviction. Je suis presque ému.
- `tribunal_erreur_2` Ce n'était pas lui. Il vous l'avait dit. Vous avez trouvé qu'il le disait mal.
- `tribunal_erreur_3` Raté. Le possédé a dû trouver ça délicieux. Il n'a rien eu à faire. Vous jugez très bien tout seuls.
- `tribunal_erreur_4` Vous avez chassé le mauvais. Il reste parmi vous, avec une malédiction et de très bonnes raisons de vous en vouloir.
- `tribunal_erreur_5` Erreur judiciaire. La première. Je ne compte pas les suivantes, je n'ai que deux mains.
- `tribunal_erreur_6` Ce n'était pas lui. Présentez vos excuses. Non. Laissez. Vous les feriez mal.

**`tribunal_juste`** · priorité 3 · chance 100 %  
*Tribunal : le possédé est démasqué (et le sort retombe sur un autre).*

- `tribunal_juste_1` C'était lui. Vous avez trouvé. Je relis. Oui. Ne me demandez pas comment vous avez fait. Vous ne le savez pas non plus.
- `tribunal_juste_2` Démasqué. Félicitations. Il tousse, il est délivré, et le sort retombe déjà sur un autre. Vous avez gagné une page.
- `tribunal_juste_3` Bravo. Vous aviez raison. Ça vous arrive. Ne changez rien, surtout. Vous ne saviez pas ce que vous faisiez.
- `tribunal_juste_4` ④ Il est délivré. C'est donc le seul d'entre vous dont on soit sûr. Les trois autres, en revanche.
- `tribunal_juste_5` Trouvé. Et aussitôt remplacé. C'est un poste, voyez-vous. Il est toujours pourvu.

### Carole Hotel et boutique

**`hotel`** · priorité 2 · chance 100 %  
*La table arrive au Carole Hotel.*

- `hotel_1` Le Carole Hotel. Les draps sont propres. Je n'ai pas dit qu'ils étaient à vous.
- `hotel_2` Un hôtel. Enfin un endroit où personne ne veut vous ranger. On veut seulement vous faire payer.
- `hotel_3` Vous avez une chambre. Ne lisez pas le numéro. Ne demandez pas pourquoi. Dormez.
- `hotel_4` Le Carole. Trois étoiles. Deux sont tombées. La troisième hésite.
- `hotel_5` ◆ Reposez-vous. La tenancière ne vous regardera pas. Elle a ses raisons. Elles sont cousues.

**`boutique_entree`** · priorité 1 · chance 60 %  
*Un joueur ouvre la boutique du Colporteur.*

- `boutique_entree_1` Le Colporteur. Un chat. Il vend des mentions. Il ne dit pas d'où elles viennent. Ne demandez pas ce qu'il y a dans les bocaux.
- `boutique_entree_2` Achetez quelque chose. Ou regardez les bocaux en faisant semblant de comprendre. Tout le monde fait ça.
- `boutique_entree_3` Il propose d'améliorer une carte. Il ne propose pas de vous améliorer, vous. Il connaît ses limites.

**`boutique_rien`** · priorité 1 · chance 40 %  
*Un joueur quitte la boutique sans rien acheter.*

- `boutique_rien_1` Il n'a rien acheté. Il économise. Pour quoi, on se le demande. Il n'y a pas de chapitre où l'on rembourse.
- `boutique_rien_2` Rien. Le chat vous regarde partir. Il ne dit rien. C'est pire.

### La Dîme

**`dime_monte`** · priorité 1 · chance 40 %  
*La Dîme monte d'un cran ou plus.*

- `dime_monte_1` La Dîme monte. Une paupière s'ouvre un peu plus. Ce n'est rien. Il en reste.
- `dime_monte_2` Un cran de plus. Je ne vous dis pas ce qui se passe à dix. Continuez comme ça, vous verrez bien.
- `dime_monte_3` La Dîme a encore monté. Quelqu'un s'en réjouit. Il a la même tête que vous.

**`dime_haute`** · priorité 2 · chance 100 %  
*La Dîme atteint 8 pour la première fois de la partie.*

- `dime_haute_1` Huit crans sur dix. À ce rythme, je range mon pupitre avant la fin du chapitre.
- `dime_haute_2` La paupière est presque ouverte. Je vous conseillerais bien de vous dépêcher, mais vous êtes déjà en retard.

### Fins et à-côtés

**`fin_restes`** · priorité 3 · chance 100 %  
*Les alliés battent Melchisédech.*

- `fin_restes_1` Vous avez gagné. C'est écrit. Je l'ai relu trois fois. Je ne comprends pas, mais c'est écrit.
- `fin_restes_2` Fin. Vous êtes arrivés en haut. Je n'ai plus de page. Je ne sais pas quoi faire de mes mains.
- `fin_restes_3` Bravo. Sincèrement. Ne le répétez pas.

**`fin_melchisedech`** · priorité 3 · chance 100 %  
*Le possédé gagne le combat final.*

- `fin_melchisedech_1` ④ Le possédé a gagné. Seul contre trois. On lui avait pourtant laissé toutes ses chances de perdre.
- `fin_melchisedech_2` ④ Trois contre un, et c'est le un qui reste. Vous aviez l'avantage du nombre. Seulement du nombre.
- `fin_melchisedech_3` C'est fini. L'un de vous a très bien joué. Depuis le début. Contre vous.

**`inactivite`** · priorité 1 · chance 100 %  
*Personne n'a rien fait depuis 60 secondes, hors vote et tribunal (au plus une fois toutes les cinq minutes).*

- `inactivite_1` Je suis toujours là. Je le précise parce que, pour vous, on se pose la question.
- `inactivite_2` Personne ne joue. C'est encore ce que vous faites avec le moins de dégâts.
- `inactivite_3` J'attends. J'ai l'éternité. C'est le seul avantage du poste.

**`depart`** · priorité 2 · chance 100 %  
*Un joueur quitte la partie pour revenir au menu.*

- `depart_1` Vous partez. Bien. Je marque la page. Elle n'en avait pas besoin, vous n'êtes pas allés loin.
- `depart_2` À bientôt. Vous reviendrez. Ils reviennent tous. C'est la seule chose qui me fasse peur.
