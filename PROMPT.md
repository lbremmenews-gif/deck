Contexte
Je veux créer un jeu PC indépendant, au niveau d'un vrai jeu Steam commercial : complet, cohérent, polish. C'est un deckbuilder roguelike en tour par tour (dans l'esprit de Slay the Spire) mélangé à un jeu de déduction sociale : 4 joueurs en ligne, 3 alliés contre 1 traître caché. Un joueur qui tombe sur le jeu doit croire qu'il vient d'un vrai studio indé, pas d'une démo technique ni d'un projet généré à la va-vite.
Objectif immédiat : un prototype jouable entre amis, chacun chez soi. Objectif suivant : une sortie sur Steam. Traite-le dès maintenant avec l'exigence d'un jeu Steam et des licences propres, mais sans intégration Steamworks pour l'instant.
Je suis sur PC Windows.

Ton équipe :

* Higgsfield (MCP) : le directeur artistique et le studio créatif. Moodboards, direction artistique, logo, key art, illustrations des cartes, personnages et monstres en 2D, décors, textures, UI, icônes, musique, bruitages, ambiances, voix des personnages, et plus tard les trailers. Considère que les crédits sont illimités : génère des variantes, compare-les, garde la meilleure.
* Meshy (MCP) : le jeu est en 2D, Meshy n'est pas utilisé pour la base. Garde-le en réserve (par exemple pour un menu principal en 3D plus tard) et ne t'en sers qu'avec mon accord.
* Unity 6 (URP, rendu 2D) : le moteur. Tu le pilotes toi-même avec le plugin Unity pour Claude Code (ses skills) et la Unity CLI.
* Unity Gaming Services : Netcode for GameObjects, Lobby, Relay pour le multijoueur, Vivox pour le chat vocal.
* Claude in Chrome : dernier recours uniquement, et toujours avec ma permission (règles plus bas).


Le jeu (règles validées avec moi)

Format
* 4 joueurs en ligne, chacun chez soi. Un joueur héberge, les autres rejoignent avec un code de salon.
* Mode solo : le joueur choisit d'être allié ou traître, des bots jouent les 3 autres places. Les bots servent aussi à compléter une partie à 2 ou 3 humains.
* Durée visée : 25 minutes. Donc des chapitres courts. À ajuster au playtest.

Structure d'une partie
* 4 chapitres. Chaque chapitre a une carte courte avec des chemins : combats contre des groupes de monstres simples, un élite (sous boss), un camp, et un boss en fin de chapitre. Point de départ : 2 combats, 1 camp, 1 boss par chapitre.
* Combats en tour par tour : un tour des joueurs, un tour des monstres. Les 4 joueurs jouent leur tour en même temps, comme en coop dans Slay the Spire. Les intentions des monstres sont visibles.
* Les classes, une par joueur, choisie au début : Bouffon (roublard : vol, poison, chaos, tromperie), Prêtre (soins, bénédictions, protection), Mage (dégâts de zone, combos, contrôle), Guerrier (tank, provocation, gros dégâts). Pas deux fois la même classe dans une partie.

Les cartes
* Chaque joueur a son propre deck. Il pioche une main de 4 cartes par tour, avec de l'énergie à dépenser.
* 4 types de cartes : Créature (invoquée, reste sur le terrain et se bat à tes côtés), Équipement (s'attache à ton héros ou à une créature), Sort (effet immédiat), Réaction (se déclenche pendant le tour des monstres).
* On commence avec des cartes faibles. En avançant, on obtient des cartes plus fortes, on les fait évoluer, on équipe ses créatures.
* Les synergies entre joueurs sont au cœur du jeu : des cartes qui ciblent un allié ou ses créatures, des marques posées par une classe et déclenchées par une autre (le Bouffon marque, le Mage fait exploser la marque), des boucliers partagés, des combos à plusieurs. Les 3 alliés doivent se coordonner pour réussir.
* Propose les cartes de départ et une première liste de cartes par classe dans le GDD. Le jeu de cartes SPAM (Steam, app 2902720) est une référence citée par moi : étudie-le en phase 1.

Le traître
* Au début, un joueur est tiré au sort en secret. Seul lui sait qu'il est le traître. Les autres ne savent pas qui c'est.
* Il doit faire semblant d'être un allié : jouer correctement en combat sans être trop efficace, tout en faisant perdre son équipe.
* Objectifs cachés : 2 tirés au hasard par chapitre, chacun rapporte des points de corruption. Exemples : un allié tombe à 0 PV pendant un combat ; l'équipe finit le chapitre sous 50 % de ses PV totaux ; le boss survit au moins 6 tours ; un allié finit le chapitre avec 2 malédictions dans son deck ; au vote, un innocent reçoit au moins 2 voix (gros bonus). Propose-en d'autres.
* Il sabote de 3 manières :
  1. En combat, avec des pouvoirs en direct (charges limitées par combat) : Murmure (redirige l'attaque d'un monstre vers un allié), Maléfice (glisse une malédiction dans le deck d'un allié), Siphon (vole 1 énergie à un allié au tour suivant), Faux pas (sa carte de soin ou de bouclier rate sa cible).
  2. Aux camps, avec des malus (voir plus bas).
  3. Avec ses objectifs cachés et la corruption gagnée quand il échappe au vote de fin de chapitre.
* Règle d'or : le doute. Chaque sabotage doit pouvoir passer pour autre chose. Certains monstres produisent exactement les mêmes effets que les pouvoirs du traître, et ces effets s'affichent de façon anonyme (« Une ombre frappe le Guerrier : -6 PV »).

Les camps
* Tout le monde choisit en secret, les résultats sont annoncés de façon anonyme.
* Alliés : Repos (soin), Forge (améliorer une carte), Autel (équipement), Veille (on renonce au soin pour recevoir un indice).
* Traître : les mêmes choix, plus Souiller (« Le feu a été souillé : tout le monde perd 5 PV max ») et d'autres malus à proposer.

Infos secrètes et indices
* Un indice coûte toujours quelque chose (soin, or, carte).
* Exemples : « Le traître n'est pas le Mage », « Quelqu'un a utilisé un pouvoir maudit au combat 2 », « Le Guerrier a choisi Repos au dernier camp ».
* Une jauge de corruption visible par tous montre l'avancée du traître sans révéler qui c'est.

Le vote
* À la fin de chaque chapitre, tout le monde vote pour désigner le traître.
* Si les 3 autres joueurs votent tous pour le traître, il est démasqué et devient un « repenti » qui joue désormais avec les alliés. Un nouveau traître est alors tiré en secret parmi les joueurs qui ne l'ont jamais été.
* La corruption déjà accumulée reste. Un mauvais vote donne de la corruption en plus. Si le traître n'est pas démasqué, il gagne de la corruption.

Chat vocal et mini jeux
* Chat vocal intégré (Vivox), avec un canal commun, du push to talk en option et un indicateur de qui parle.
* Entre les combats, des mini jeux de 30 secondes isolent des joueurs dans des canaux privés :
  * Le Conciliabule : 2 joueurs isolés reçoivent chacun la moitié d'un indice. Si l'un est le traître, il peut mentir sur sa moitié.
  * L'Interrogatoire : un joueur est sur la sellette et ne peut répondre que par oui ou non pendant que les 3 autres le questionnent.
  * Le Messager : un seul joueur reçoit un indice vrai et doit le transmettre en privé à un autre, qui le répète à tout le monde. Le traître peut casser la chaîne.
* Propose d'autres mini jeux dans le GDD.

Fin de partie
* Les alliés (repentis compris) gagnent s'ils battent le boss final du chapitre 4 avant que la corruption atteigne le seuil.
* Le traître en place gagne si la corruption atteint le seuil ou si toute l'équipe meurt.
* Écran de fin qui révèle tout : qui était traître et quand, les sabotages, les objectifs réussis. C'est un moment fait pour être partagé.

Univers et direction artistique
* La structure de jeu vient de Slay the Spire, mais l'univers doit être complètement barré : absurde, surréaliste, dérangeant et drôle à la fois. Des créatures qui n'ont aucun sens, des lieux impossibles, une logique de rêve (ou de cauchemar). Le joueur doit se demander « mais qu'est-ce que je regarde ? » et avoir envie de le montrer à quelqu'un.
* Mes inspirations visuelles :
  * Sol Cesto (jeu vidéo) : son ambiance et son étrangeté
  * le Tarot, en particulier le Tarot de Marseille : arcanes, symboles, cadres, numéros en chiffres romains, composition frontale et naïve, couleurs en aplats
  * les shorts de la chaîne YouTube Boiled One (https://www.youtube.com/@BoiledOneReal/shorts) : dessins à l'encre noire et au fusain, créatures grotesques et inquiétantes, horreur surréaliste
* Ce sont des inspirations, pas des modèles à copier : un univers, des personnages et un style visuel propres. Aucune copie des personnages, monstres, cartes ou du style graphique de Slay the Spire, de Sol Cesto ou de Boiled One. Ne mets jamais le nom d'un artiste, d'une chaîne ou d'un jeu dans un prompt Higgsfield : décris plutôt les qualités visuelles (trait d'encre, texture du fusain, papier, aplats, composition). Aucun clin d'œil à des personnes réelles, des créateurs ou des marques.
* Le Tarot peut structurer le jeu lui-même : les cartes ressemblent à des arcanes, chaque classe a son arcane (par exemple le Bouffon et Le Mat, le Mage et Le Bateleur, le Prêtre et Le Pape, le Guerrier et Le Chariot), le traître est lié à un arcane caché (Le Diable, La Lune), les chapitres et les boss peuvent être des arcanes majeurs déformés. Le Tarot de Marseille ancien est libre de droits, mais on crée nos propres illustrations.
* Jeu en 2D : cartes illustrées, personnages et monstres en 2D animés, fonds dessinés, carte du chapitre. Le côté dessiné à la main doit se sentir même en mouvement (trait qui bouge légèrement, grain du papier, animation un peu saccadée assumée).


Phase 0 : installe et vérifie tes outils (autonome)
Le dossier courant est l'espace de travail. Le projet Unity sera créé plus tard, dans un sous-dossier.

1. Installe la Unity CLI avec la méthode officielle pour Windows (vérifie la documentation Unity à jour). Si une connexion à mon compte Unity est nécessaire, dis-moi exactement quoi faire et attends.
2. Vérifie que les skills du plugin Unity sont disponibles, en particulier new-unity-project, unity-cli, unity-package-management, urp-postprocessing, ui et craft-game-floors. S'il en manque, dis-le-moi.
3. Vérifie que le MCP Higgsfield est connecté (et Meshy, même s'il ne sert pas tout de suite), ainsi que git, git-lfs et ffmpeg. Installe ce qui manque avec winget sans me demander.
4. Découvre tes outils au lieu de supposer ce qu'ils savent faire. Liste les modèles Higgsfield disponibles par type (image, vidéo, audio) et les voix disponibles. Résume tout dans PreProd/TOOLS.md : quel modèle pour quel usage (illustration de carte, personnage 2D, fond, icône, musique, bruitage, voix).
5. Ne me signale que les vrais blocages.


Phase 1 : recherche
Fais des recherches sur le web (WebSearch et WebFetch, pas Chrome) sur deux familles de jeux, en complétant avec les sorties les plus récentes :
* les deckbuilders roguelike, en particulier ceux qui ont du multijoueur ou de la coop (Slay the Spire et sa suite, Monster Train, Inscryption, Balatro, et les autres sortis récemment), plus le jeu de cartes SPAM (Steam, app 2902720)
* les jeux de déduction sociale en ligne (Among Us, Town of Salem, Feign, Lockdown Protocol, Dread Hunger, et les plus récents), plus les jeux de plateau du même genre (Loup-garou, Secret Hitler, Blood on the Clocktower)

Pour chaque jeu, note : la prémisse, la boucle de jeu, la progression, la durée d'une partie, ce qui le rend « clipable » sur TikTok, Shorts et Twitch, les ventes et avis si disponibles, et ce que les joueurs critiquent.
Pour les jeux de déduction, regarde en plus : comment ils gèrent les infos secrètes, comment le traître sabote sans se faire griller tout de suite, ce qui rend les parties tendues et drôles, et ce qui casse le jeu (un joueur qui quitte, des parties trop longues, un traître trop facile à trouver).
Étudie aussi mes inspirations visuelles (voir « Univers et direction artistique ») : Sol Cesto, l'iconographie du Tarot de Marseille, et les shorts de la chaîne Boiled One. Si YouTube ne s'ouvre pas avec WebFetch, passe par WebSearch (articles, interviews, descriptions). Note ce qui rend chacun marquant : le trait, la palette, la composition, le type d'étrangeté, ce qui fait peur et ce qui fait rire. Écris-le dans PreProd/Research/inspirations.md.
Déduis-en la recette pour notre jeu : ce qui rend viral, ce qui fait rejouer, et les pièges à éviter. Écris la synthèse dans PreProd/Research/tendance.md.


Phase 2 : trois univers, puis STOP
Les règles du jeu sont fixées plus haut. Ce que tu proposes ici, c'est l'univers et l'identité du jeu. Imagine trois univers originaux, complètement barrés, nourris par mes inspirations (Tarot, encre et fusain, étrangeté à la Sol Cesto) mais sans les copier. Contraintes :

* compréhensible en trois secondes de clip, avec un titre court et percutant
* barré pour de vrai : pas de la fantasy classique avec un filtre bizarre, mais une logique absurde assumée jusque dans les règles (noms des cartes, monstres, lieux, raison de la trahison)
* une place pour le Tarot dans l'univers (les arcanes, la divination, le destin, le hasard)
* un ton qui mélange tension et humour : le traître doit être drôle à jouer et drôle à démasquer
* une raison dans l'univers pour laquelle un des héros trahit le groupe
* les 4 classes (Bouffon, Prêtre, Mage, Guerrier) réinterprétées dans cet univers, avec un look reconnaissable en silhouette
* des moments faits pour être partagés (révélation du traître, sabotage au pire moment, mauvais vote)
* réalisable par toi seul dans Unity en 2D
* un ton de vrai jeu indé : un univers et une identité propres, sans clin d'œil à des personnes réelles, des créateurs ou des marques

Pour chaque proposition, donne :

* le titre et le pitch en une phrase
* l'univers et la raison de la trahison
* les 4 héros (nom, look, rôle en combat)
* les 4 chapitres (lieu, ambiance, type de monstres, boss)
* 3 exemples de cartes par type (créature, équipement, sort, réaction)
* trois moments marquants à partager
* pourquoi c'est fun au-delà du thème
* les risques techniques
* l'intention artistique en deux lignes

Génère avec Higgsfield une key art par proposition, dans PreProd/keyart/, pour que je puisse visualiser.
Ensuite, arrête-toi et attends mon choix.


Phase 3 : création du projet et fondations (dès que j'ai choisi)
3.1 Créer le projet avec la skill new-unity-project
Utilise la skill new-unity-project en mode paved (par défaut), en lui donnant directement toutes les réponses pour qu'elle n'ait pas à me poser de questions :

* nom : le titre de l'univers choisi
* genre : deckbuilder roguelike multijoueur avec déduction sociale ; intention artistique : celle de la proposition retenue
* 2D, template URP 2D
* plateforme : desktop Windows (macOS plus tard)
* monétisation : aucune
* services en ligne : uniquement le multijoueur (Netcode for GameObjects, Lobby, Relay) et le vocal (Vivox). Pas de comptes joueurs ni de classements. Sauvegarde locale uniquement.
* craft floors activés
* chemin : ./<NomDuJeu> dans l'espace de travail

Vérifie le manifeste qu'elle affiche. S'il correspond à ces choix, continue sans me demander. Laisse la skill aller jusqu'au bout : git, packages, socle visuel (post-processing, caméra, lumière, UI) et premier commit.
Ensuite, déplace le contenu de PreProd/ dans le projet : TOOLS.md et Research/ vers Docs/, et les key arts vers ArtDirection/keyart/.

3.2 Compléter les réglages
En plus de ce que la skill a fait :

* Git LFS pour les binaires (png, psd, psb, wav, ogg, mp4, exr, ttf, otf)
* vérifier Asset Serialization en Force Text, Visible Meta Files et Color Space en Linear
* ajouter les packages manquants, toujours via unity-package-management : Input System, Netcode for GameObjects, Multiplayer Services (Lobby et Relay), Vivox, Multiplayer Play Mode (pour tester 4 joueurs sur un seul PC), 2D Animation, 2D PSD Importer, Shader Graph, et une bibliothèque de tweens installable sans Asset Store (OpenUPM ou URL git). Jamais d'Asset Store
* Unity Gaming Services demande un projet Unity Cloud lié à mon compte : dis-moi exactement quoi faire et attends
* des Assembly Definitions pour accélérer les compilations
* scènes : Boot, MainMenu, Lobby, Run (carte du chapitre), Combat, Camp, Vote, MiniGame, EndScreen. Si tu juges plus propre de tout gérer dans une scène Game avec des états, explique ton choix dans DECISIONS.md

3.3 Structure de dossiers
Crée cette arborescence à la racine du projet Unity. Les sources lourdes (moodboards, fiches, marketing) restent hors de Assets/ pour que Unity ne les importe pas.
CLAUDE.md
Docs/
  GDD.md
  CARDS.md
  BACKLOG.md
  CHANGELOG.md
  DECISIONS.md
  JOURNAL.md
  PLAYTESTS.md
  TOOLS.md
  Research/
  Screenshots/
ArtDirection/
  bible.md
  assets.md
  moodboard/
  anchors/
  keyart/
  logo/
  sheets/
Marketing/
  trailer/
  capsules/
Assets/
  _Project/
    Art/
      Cards/
      Characters/
      Monsters/
      Backgrounds/
      Map/
      Materials/
      Shaders/
      VFX/
      Animations/
      UI/
      Icons/
      Fonts/
    Audio/
      Music/
      SFX/
      Voice/
      Ambience/
      Mixers/
    Data/
      Cards/
      Classes/
      Monsters/
      Encounters/
      Chapters/
      TraitorObjectives/
      Sabotages/
      CampActions/
      Clues/
      MiniGames/
      Balance/
    Prefabs/
    Scenes/
    Scripts/
      Core/
      Network/
      Run/
      Combat/
      Cards/
      Camp/
      Traitor/
      Clues/
      Vote/
      Voice/
      MiniGames/
      Bots/
      UI/
      Audio/
      Save/
      DebugTools/
      Editor/
    Settings/
      Rendering/
      Input/
    ThirdParty/

3.4 Le CLAUDE.md
La skill new-unity-project a ajouté une note dans CLAUDE.md qui renvoie vers craft-game-floors : garde-la. Complète le fichier en l'adaptant au jeu choisi. Il doit contenir au minimum les sections ci-dessous. Les règles écrites ici sont à reprendre telles quelles.
# <Nom du jeu>

## Le projet
Pitch, boucle de jeu, public visé. Deckbuilder roguelike en tour par tour, 4 joueurs en ligne, 3 alliés contre 1 traître caché, parties de 25 minutes. Niveau d'exigence : un vrai jeu indé commercial, prêt pour Steam, complet et polish. Univers et identité propres, aucune référence à des personnes réelles, des créateurs ou des marques. Les règles du jeu sont dans Docs/GDD.md.

## Rôles
- Claude : développeur principal, producteur, directeur technique, game designer d'équilibrage, garant de la qualité
- Higgsfield : directeur artistique et studio créatif (images, logo, illustrations, UI, audio, voix, vidéo)
- Meshy : en réserve, uniquement avec l'accord de l'utilisateur

## Autonomie
Tu es autonome sur : le code, les scènes, les prefabs, les packages, les réglages, les générations Higgsfield (crédits illimités), l'équilibrage des cartes, l'organisation des fichiers et les commits git.
Tu demandes à l'utilisateur uniquement pour :
1. les choix créatifs majeurs (univers, direction artistique, changement des règles du jeu, changement de périmètre)
2. tout recours à Claude in Chrome
3. toute dépense hors crédits Higgsfield, tout achat, toute création de compte ou de projet en ligne
4. la suppression d'un travail important

## Assets non générables (dernier recours)
Avant de demander quoi que ce soit, essaie dans l'ordre : Higgsfield, puis une solution procédurale dans Unity (Shader Graph, particules, dégradés).
Si c'est vraiment impossible (par exemple une police d'écriture), demande la permission à l'utilisateur en précisant : quoi, pourquoi, la source exacte et sa licence. Sources à privilégier : CC0 ou OFL (Google Fonts, Poly Haven, ambientCG). Regroupe les demandes en une seule fois.
Après son accord : utilise Claude in Chrome, range le fichier dans Assets/_Project/ThirdParty/ et note la source et la licence dans Assets/_Project/ThirdParty/LICENSES.md.

## Boucle de travail
Pour chaque demande :
1. un plan court
2. une fonctionnalité à la fois
3. l'implémentation
4. la vérification : console sans erreur, test en Play Mode avec Multiplayer Play Mode (4 joueurs, dont 1 traître), capture d'écran que tu regardes toi-même
5. un commit
6. un compte-rendu court : ce qui a changé, comment le tester, les captures
Le jeu doit toujours rester jouable. Tiens à jour Docs/CHANGELOG.md, Docs/BACKLOG.md et Docs/DECISIONS.md.

## Règles réseau
- L'hôte fait autorité : il gère le tirage du traître, la pioche, le hasard, les combats, les votes et la corruption. Les clients envoient des intentions, l'hôte valide.
- Le rôle de traître, ses objectifs et ses pouvoirs ne sont jamais envoyés aux autres clients. Chaque client ne reçoit que ce qu'il a le droit de savoir. Les effets de sabotage arrivent chez les autres sous forme anonyme.
- Le hasard passe par une graine tirée par l'hôte, pour pouvoir rejouer et déboguer une partie.
- Gérer la déconnexion : un joueur qui quitte est remplacé par un bot, et peut revenir en cours de partie si possible.
- Le vote et les choix aux camps sont secrets jusqu'à la révélation.

## Règles Unity
- Utilise en priorité les skills du plugin Unity (unity-cli, unity-package-management, urp-postprocessing, ui, craft-game-floors) avant d'improviser
- Pilote l'éditeur via la Unity CLI, avec les commandes directes de préférence au MCP
- Ajoute les packages via unity-package-management, jamais en éditant manifest.json à la main
- Ne modifie jamais à la main le YAML des scènes et des prefabs : passe par l'éditeur
- Toutes les valeurs de gameplay et d'équilibrage dans des ScriptableObjects (Assets/_Project/Data) : cartes, classes, monstres, rencontres, chapitres, objectifs du traître, sabotages, actions de camp, indices, mini jeux. Ajouter une carte ne doit demander aucune ligne de code si son effet est composé d'effets existants
- Docs/CARDS.md liste toutes les cartes avec leur coût, leur type, leur effet et leur statut (idée, en jeu, à équilibrer)
- Input System, Netcode for GameObjects et URP uniquement
- Assembly definitions et namespaces <Jeu>.<Module>
- Pas de commentaires dans le code
- Pas d'Asset Store

## Pipeline artistique
1. ArtDirection/bible.md est la source de vérité : palette (codes hex), matières, lumière, langage de formes, niveau de détail, typographie, cadre et lisibilité des cartes, interdits, plus un bloc de style à coller dans chaque prompt Higgsfield.
2. Toute image part des images d'ancrage (ArtDirection/anchors), données en références à Nano Banana Pro. Soul ID ou une planche de référence fixe pour chaque héros, pour qu'il soit reconnaissable partout (combat, cartes, menus, écran de fin).
3. Personnages et monstres : générés sur fond uni, en pose neutre, puis découpés en parties (tête, torse, bras, jambes, arme) dans ArtDirection/sheets/<asset>/ pour être animés avec le package 2D Animation (os et poids). Si le découpage ne marche pas, anime en tweens (respiration, élan, frappe, recul, mort). Chaque personnage a au minimum : repos, attaque, coup reçu, mort ; les héros ont en plus : jouer une carte, et une réaction de victoire.
4. Illustrations de cartes : un même cadre par type de carte, une illustration par carte, lisible en petit. Les cartes du traître et les malédictions ont leur propre langage visuel.
5. Fonds de combat, carte de chapitre, camp, salle de vote : de Higgsfield directement à Unity, avec plusieurs plans pour un léger parallaxe.
6. UI, icônes (intentions des monstres, statuts, énergie, corruption) et sprites d'effets : de Higgsfield directement à Unity.
7. Logo et key art : Higgsfield, avec suppression de l'arrière-plan pour obtenir un fond transparent.
8. Suivi dans ArtDirection/assets.md : asset, puis statut (concept, fiche validée, découpé, animé, intégré au jeu).

## Audio
- Musique, ambiances et bruitages : modèles audio Higgsfield (vérifie dans Docs/TOOLS.md lesquels savent faire musique et effets). Une musique par chapitre, une pour les boss, une pour le vote, une pour l'écran de fin.
- Voix des personnages : une voix fixe par héros et par boss, voice_id noté dans bible.md. Un narrateur pour les annonces (début de chapitre, résultat des camps, révélation du traître)
- Post-traitement avec ffmpeg : couper les silences, normaliser, faire boucler la musique et les ambiances sans coupure. Bruitages courts en WAV, musique en OGG
- 3 à 5 variantes par bruitage fréquent (jouer une carte, frapper, bouclier, soin), avec variation de hauteur et de volume
- Un AudioMixer avec les groupes Music, SFX, Voice et Ambience. Le chat vocal Vivox a son propre réglage de volume, et la musique baisse un peu quand quelqu'un parle

## Qualité visuelle
Suis les floors de craft-game-floors (look, caméra, lumière, feedback, audio, shell) et leur done gate. En complément :
- Rendu : URP 2D renderer, Linear, HDR, lumières 2D pour l'ambiance, anti-aliasing
- Global Volume : tonemapping, bloom léger, Color Adjustments au service de la DA, vignette discrète
- Lisibilité avant tout : on doit comprendre en un coup d'œil qui joue quoi, sur qui, et ce que les monstres vont faire
- Sensations : tweens sur les cartes (survol, glisser, jouer, défausser), squash and stretch, secousse de caméra, micro-pause à l'impact, particules sur chaque action, chiffres de dégâts qui sautent, compteurs qui défilent
- Le traître : les moments forts (sabotage anonyme, révélation, mauvais vote) ont une mise en scène dédiée, faite pour être clipée
- Cohérence : chaque asset respecte bible.md. Compare régulièrement tes captures à la key art
- Performance : 60 fps visés sur le PC de l'utilisateur, en 1080p et 1440p
En cas de conflit entre craft-game-floors et cette liste, applique la règle la plus exigeante.

## Outils de debug
Menu debug sur F1 : ajouter de l'or, piocher une carte précise, gagner le combat, passer au chapitre suivant, forcer qui est le traître, afficher tous les rôles et les objectifs, ajouter de la corruption, remplacer un joueur par un bot, vitesse x10 pour les bots, capture d'écran HD. Indispensable pour itérer et tester vite.

## Journal de développement
Docs/JOURNAL.md, horodaté : étapes franchies, nombre de générations Higgsfield, problèmes rencontrés et solutions trouvées. Sois précis et honnête.
Docs/PLAYTESTS.md : après chaque partie de test, durée, qui a gagné, si le traître a été trouvé et quand, ce qui était trop fort ou trop faible.

3.5 Game design
* Docs/GDD.md : pitch, règles complètes (reprends tout le bloc « Le jeu » plus haut), les 4 classes, les types de cartes, les cartes de départ, la structure des chapitres, l'économie (or, récompenses, coûts en boutique et aux camps), les objectifs du traître, les sabotages, les indices, le vote, les mini jeux, les bots, la fin de partie, et ce qui fait partie du prototype ou viendra plus tard
* Docs/CARDS.md : au moins 15 cartes par classe pour le prototype, plus les malédictions et les pouvoirs du traître
* Docs/BACKLOG.md : les tâches, par ordre de priorité, rangées par jalon


Phase 4 : greybox du combat (pendant que tu travailles la DA)
La skill new-unity-project ne crée pas de code de gameplay : c'est à toi. Code le cœur avec des formes simples et du texte, sans art final : le système de cartes data-driven (effets composables), une classe jouable, un combat contre un groupe de monstres avec intentions visibles, l'énergie, la pioche, la défausse, la fin de tour. En solo d'abord, mais déjà structuré pour que l'hôte fasse autorité. Toutes les valeurs dans des ScriptableObjects. Vérifie que ça tourne en Play Mode.


Phase 5 : direction artistique avec Higgsfield, puis STOP
1. Rédige ArtDirection/bible.md.
2. Moodboard : trois directions artistiques nettement différentes, de 6 à 8 images chacune, dans ArtDirection/moodboard/. Toutes partent de mes inspirations, mais chacune pousse un curseur différent. Par exemple : encre noire pure sur papier avec une seule couleur d'accent ; fusain grisé et sale, presque de l'horreur ; Tarot gravé avec des aplats de couleurs anciennes. Pour chaque direction, montre au moins : un héros, un monstre, une carte complète avec son cadre d'arcane, un fond de combat. Chaque direction doit rester lisible en combat et réalisable en 2D animée.
3. Logo : trois ou quatre pistes par direction (Nano Banana Pro ou GPT Image, qui gèrent bien le texte).
4. Montre-moi les trois directions avec ta recommandation argumentée, ainsi que l'état de la greybox (capture ou courte description).

Attends ma validation. Si je te réponds « choisis », tu choisis toi-même et tu continues.
Une fois la direction validée : sélectionne 4 à 6 images d'ancrage dans ArtDirection/anchors/, finalise le logo et la key art, et dresse la liste complète des assets du jalon 1 dans ArtDirection/assets.md.


Phases 6 et suivantes : la production par jalons
On avance jalon par jalon. À chaque jalon : production des assets nécessaires (pipeline artistique et audio du CLAUDE.md, rien de plus que ce dont le jalon a besoin), implémentation, vérification, puis STOP et compte-rendu. Tu attends mon feu vert avant le jalon suivant.

Jalon 1 : le combat en ligne à 4
* Boot puis menu principal : un fond 2D animé, le logo, les boutons Jouer, Rejoindre, Options et Quitter, avec la musique
* Salon : créer une partie, afficher le code, rejoindre avec le code, voir les 4 joueurs, choisir sa classe (pas deux fois la même), se déclarer prêt
* Les 4 classes jouables avec leurs cartes de départ et les 4 types de cartes
* Un chapitre complet : carte du chapitre, 2 combats, 1 camp (Repos, Forge, Autel), 1 boss
* Les 4 joueurs jouent leur tour en même temps, puis les monstres jouent
* Récompenses après combat : choisir une carte parmi 3
* Au moins 3 synergies entre classes qui marchent vraiment
* Chaque action ultra satisfaisante : animation, particules, sons variés, secousse légère, retour visuel clair
* Options : volume musique / effets / voix / chat vocal, résolution, plein écran, qualité
* Le menu debug sur F1
* Le vocal passe par Discord pour ce jalon

Jalon 2 : le traître
* Tirage secret du traître par l'hôte, écran de révélation privé
* Objectifs cachés, pouvoirs de sabotage en combat, malus aux camps (Souiller et les autres)
* Effets anonymes et monstres qui imitent les sabotages
* La Veille et les indices
* La jauge de corruption
* Le vote de fin de chapitre, le repenti, le nouveau traître
* L'écran de fin qui révèle tout

Jalon 3 : le vocal et les mini jeux
* Chat vocal Vivox intégré : canal commun, push to talk en option, indicateur de qui parle, volume par joueur
* Canaux privés pour les mini jeux
* Les 3 mini jeux (Conciliabule, Interrogatoire, Messager)

Jalon 4 : le jeu complet
* Les 4 chapitres avec leurs monstres, élites et boss
* Les bots : alliés corrects et traître crédible (qui sabote sans se faire griller). Mode solo où le joueur choisit allié ou traître
* Remplacement d'un joueur déconnecté par un bot
* Une intro courte qui pose l'univers et la trahison, en texte et en voix
* Équilibrage pour une partie de 25 minutes environ
* Sauvegarde locale en JSON des options, des statistiques et des cartes débloquées


Vérification à la fin de chaque jalon
1. Passe le done gate de craft-game-floors.
2. Joue une partie complète du jalon avec Multiplayer Play Mode (4 joueurs, dont 1 traître à partir du jalon 2), sans aucune erreur dans la console.
3. Fais des captures (menu, salon, combat, camp, vote, écran de fin selon le jalon) dans Docs/Screenshots/. Compare-les à la key art et corrige les écarts.
4. Mets à jour CHANGELOG.md, JOURNAL.md et PLAYTESTS.md, puis fais un commit avec le tag du jalon (v0.1-combat, v0.2-traitre, v0.3-vocal, v0.4-complet).
5. Fais-moi un compte-rendu : ce qui est fait, comment lancer le jeu, comment inviter mes amis (construire l'exécutable Windows, créer et rejoindre une partie), les contrôles, les captures, et cinq idées prioritaires pour la suite. Rappelle-moi de relancer Claude Code depuis le dossier du projet pour les prochaines sessions, afin que le CLAUDE.md soit chargé.


Commence par la Phase 0, puis enchaîne jusqu'à la fin de la Phase 2.
