# Melchisedec : la voix off

> Demande de Loïc (2026-12-07) : « une voix off à la Stanley Parable qui de temps en temps, avec beaucoup de cynisme, se moque un peu des joueurs dans les combats ou si les joueurs ne sont pas d'accord sur les votes ».
> Ce document est généré à partir de `Audio/voix_off.src.txt` par `python3 Audio/outils/construire_voix.py`. Pour changer une réplique, modifier la source puis relancer le script.
> La version lisible par le jeu est `Audio/voix_off.json`. La musique et le branchement dans Unity sont dans [AUDIO.md](AUDIO.md).

## 1. Qui parle : le Lecteur

Le monde du jeu est un Livre. Quelqu'un le lit à voix haute : **le Lecteur**. C'est un employé à son pupitre. On lui a demandé de lire cette page, il l'a déjà lue beaucoup trop de fois, et il n'attend plus rien des quatre bêtes qui la traversent.

- Il est **pince-sans-rire** : ton plat, phrases courtes, jamais de point d'exclamation. Il ne crie pas, il constate.
- Il **vouvoie la table** et parle des héros à la troisième personne (« Le Crapaud hésite »), comme on lit un texte.
- Il se moque des joueurs, jamais du jeu, jamais de la foi. Ses rares compliments lui coûtent.
- Il n'est **ni Dieu, ni un ange, ni Melchisedec**. La Voix s'est tue (c'est le Silence) : lui n'est qu'un lecteur de service. Qui l'a mis là, et pour qui il lit, on ne le dit jamais.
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

Chaque réplique s'affiche aussi en **sous-titre**, dans la marge de la page, en écriture penchée. Le nom s'écrit « Melchisedec », comme le titre du jeu, dans toutes les langues ; la voix dit « Melkisédek ».

## 4. Les fichiers

- Un fichier par réplique : `Unity/Assets/_Project/Resources/Audio/VoixOff/<clé>_<numéro>.ogg` (mono, 44,1 kHz, volume égalisé à -18 LUFS). C'est la convention du fil prototype : la clé est celle que le jeu émet, les variantes sont numérotées à partir de 1.
- Les clés que le jeu émet déjà (`ArcanaGame.cs`) sont toutes servies : `chapitre_*`, `victoire`, `gardien_*`, `gardien_vaincu`, `heros_tombe`, `grand_arcane`, `combat_long`, `vote_ouvert`, `vote_desaccord`, `vote_egalite`, `vote_unanime`, `hotel`, `tribunal_ouvert`, `tribunal_rien`, `tribunal_juste`, `tribunal_erreur`, `combat_final`, `fin_restes`, `fin_melchisedech`. Les autres clés de ce document sont des propositions : elles demandent chacune un petit branchement côté jeu.
- Les variantes par bête portent le nom de la bête à la fin de la clé (`heros_tombe_crapaud`). Si la variante existe, le jeu tire une fois sur deux dans la variante, une fois sur deux dans la liste commune.
- Les répliques marquées ④ supposent une table de quatre joueurs (« Vous êtes quatre », « Deux contre deux ») : à écarter quand on joue à deux ou trois. Le champ `table_de_quatre` du JSON le dit.
- La voix : preset « Gideon » de Higgsfield (modèle `elevenlabs_v4`), choisie par Loïc le 2026-12-07 après écoute de trois essais.
