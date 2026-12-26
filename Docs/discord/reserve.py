"""La réserve de sneak-peeks : un par jour, dans cet ordre (demande de Loïc, 26 décembre 2026 : « passe à un sneak peak par jour »). `construire.py coulisse` publie le suivant.

  nom    son gif : /mnt/project-files/discord/gifs/coulisses/<nom>.gif, filmé dans le vrai jeu par coulisses/filmer.sh. Un post est reconnu à ce nom : ne jamais le changer une fois publié.
  vu     ce que montre l'image, pour qui ne la voit pas
  en, fr le texte. L'anglais en grand, le français dessous en petit.
  votes  les réactions que Salem pose sous le post, pour que chacun vote d'un clic : un emoji ordinaire, ou le nom d'un des nôtres (rat, toad, owl, snake…)
  jour   le jour où il doit partir, s'il est lié à une date (« pour » dit laquelle). Raté, il part dès le lendemain, sauf s'il est « fixe » : son texte ne vaut que ce jour-là.

Pour en ajouter : à la fin, après avoir regardé le gif en entier. Rien de ce qui est dans INTERDITS, et aucun des secrets de Docs/MINI_JEUX.md (« Un secret, jamais dit »).
"""
import re
from datetime import date, timedelta

TOUS_LES = 1   # jours entre deux posts. La tâche programmée passe chaque soir à 18 h 43, heure de Paris : pour changer de rythme, ce nombre suffit
BETES = ('rat', 'toad', 'owl', 'snake')
INTERDITS = re.compile(r"\b(fish|dogs?|poissons?|chiens?|epstein|island|wishlist|hand[- ]drawn|dessin[ée]+ à la main|melchis[eé]dech|twin peaks|x-files|stargate|midsommar|lynch|beta)\b|\b(january|february|march|janvier|février|mars) 2027", re.I)

RESERVE = [
    dict(nom='sacre', vu='Four beasts in white dresses jump over a garland full of eyes; the Owl is crowned, and the Rat looks out of a bear',
         en='**Midsomnia.** Jump over the garland, keep your flowers, stay awake. The last one standing wears the crown. Nobody has mentioned the bear.',
         fr='**Midsommeil.** Saute par-dessus la guirlande, garde tes fleurs, ne t’endors pas. Le dernier debout porte la couronne. Personne n’a parlé de l’ours.'),
    dict(nom='bug2000', jour='2026-12-31', pour='le réveillon', votes=('🕛', '🔌'), vu='A bunker full of canned food, a beige computer that reads 23:59, and a hand that cannot choose',
         en='**The Y2K Bug.** A bunker full of canned food, and a beige computer that still reads 23:59. The table votes in secret, and the possessed may slip in an extra ballot.\n🕛 Let midnight strike: a fine keepsake each, and it hurts a little\n🔌 Unplug it: 25 coins each, and a quiet life',
         fr='**Le Bug de l’An 2000.** Un bunker plein de conserves, et un ordinateur beige qui affiche toujours 23:59. La table vote en secret, et le possédé peut glisser un bulletin de plus.\n🕛 Laisser sonner minuit : un beau souvenir chacun, et ça pique un peu\n🔌 Débrancher : 25 pièces chacun, et la paix'),
    dict(nom='passager', vu='A spaceship shaped like an eye: something clings to a face in a corridor, and a black cat runs away',
         en='**One Passenger Too Many.** Something jumped out of the breakfast egg. Only the player who stays at the screen can see it. And before you leave the ship, you still have to catch the cat.\n-# The cat was doing fine, thank you.',
         fr='**Le Passager en Trop.** Quelque chose est sorti de l’œuf du petit déjeuner. Seul celui qui reste devant l’écran le voit. Et avant de quitter le vaisseau, il faut encore attraper le chat.\nLe chat allait très bien, merci.'),
    dict(nom='couronnement', jour='2027-01-06', pour='l’Épiphanie', votes=BETES, vu='A crown shines on a cushion, and a hand hesitates between the four beasts',
         en='**The Coronation.** On a cushion, something too beautiful for you. It only wants one head. Choose well: if you give it to the possessed, you will hear about it again in the final fight. Who gets it?',
         fr='**Le Couronnement.** Sur un coussin, quelque chose de trop beau pour vous. Il ne veut qu’une tête. Choisissez bien : si vous le donnez au possédé, vous en reparlerez au combat final. Qui le reçoit ?'),
    dict(nom='epouvantail', vu='Scythes, then crows and straw, fall on the four beasts',
         en='**A picnic in Heaven.** The Reaper brought his scythe. The Scarecrow brought his friends.',
         fr='**Pique-nique au Paradis.** Le Moissonneur a apporté sa faux. L’Épouvantail a apporté ses amis.'),
    dict(nom='mandela', votes=('🕘', '🖼️', '🌷', '🐱'), vu='A hotel lounge with a fireplace. The lights go out, and when they come back on, one thing is different',
         en='**What changed?** The lights go out for two seconds, and one thing in this lounge is no longer the same.\n🕘 The clock\n🖼️ The portrait\n🌷 The flowers\n🐱 The cat\n-# The answer: ||the portrait has lost its monocle. In the game, one of you remembers it wrong, and does not know it.||',
         fr='**Qu’est-ce qui a changé ?** La lumière s’éteint deux secondes, et dans ce salon une chose n’est plus pareille : l’horloge, le portrait, les fleurs ou le chat ?\nLa réponse : ||le portrait a perdu son monocle. Dans le jeu, l’un de vous s’en souvient mal, et ne le sait pas.||'),
    dict(nom='forge', vu='The Toad strikes an angel with a sword that grows at every blow, then puts on a suit of armor',
         en='**The Toad owns one sword.** It could buy another. It prefers to make this one bigger.',
         fr='**Le Crapaud n’a qu’une épée.** Il pourrait en acheter une autre. Il préfère agrandir celle-là.'),
    dict(nom='pigeons', votes=('🌾', '🔌'), vu='Pigeons with antennas recharge on a power line at sunset, next to a sign: birds aren’t real',
         en='**The Pigeons.** On a power line, pigeons are recharging. One goes “beep”: battery full.\n🌾 Feed it: it tells you something true about the possessed, and only you\n🔌 Unplug it: you upgrade two cards',
         fr='**Les Pigeons.** Sur un fil électrique, des pigeons se rechargent. L’un fait « bip » : batterie pleine.\n🌾 Le nourrir : il te dit une chose vraie sur le possédé, à toi seul\n🔌 Le débrancher : tu améliores deux cartes'),
    dict(nom='garde', vu='A security screen at 4 AM: a fried egg with too many teeth waves at the camera, then something scratches at the door',
         en='**The Night Shift.** One camera each, two doors for everyone, and three mascots who would like to come in. This would be a good time to talk to each other.',
         fr='**La Garde de Nuit.** Une caméra chacun, deux portes pour tout le monde, et trois mascottes qui voudraient bien entrer. Ce serait le moment de vous parler.'),
    dict(nom='porte', vu='A bell rings above a paper stage, and a yellow door runs away on two little legs',
         en='**The exit has legs.** There is only one Door per floor. Somebody rang the bell, and it heard. Nobody cheated this time. Probably.',
         fr='**La sortie a des jambes.** Il n’y a qu’une Porte par étage. Quelqu’un a sonné la cloche, et elle a entendu. Cette fois, personne n’a triché. Sans doute.'),
    dict(nom='terre_plate', votes=('🍕', '🌍'), vu='A meeting room with a flat globe, a banner, and a hand that hesitates between two truths',
         en='**The Flat Earth Society.** Members all around the globe. “The truth is whatever the majority signs”: the bigger side is paid for its opinion, the other one bleeds.\n🍕 The Earth is flat\n🌍 The Earth is round',
         fr='**La Société de la Terre Plate.** Des membres tout autour du globe. « La vérité, c’est ce que la majorité signe » : le camp le plus nombreux est payé pour son avis, l’autre saigne.\n🍕 La Terre est plate\n🌍 La Terre est ronde'),
    dict(nom='chambre', jour='2027-02-24', pour='un clin d’œil que les amateurs verront', vu='Red curtains, a black and white zigzag floor, and a word written backwards, meant for the Owl',
         en='**The Red Room.** In here, they speak backwards, and the word you receive is always meant for someone else. .drow taht meht lleT',
         fr='**La Chambre Rouge.** Ici, on parle à l’envers, et le mot que tu reçois est toujours pour quelqu’un d’autre. .iul-el-siD'),
    dict(nom='familiers', vu='An egg hatches at the feet of the Snake: a green snake in a bow tie, then a yellow hydra, then a black basilisk bite an angel',
         en='**The Snake does not bite.** It has staff for that. In order: a Grass Snake in a bow tie, a Hydra whose third head is asleep, and a Basilisk. Do not look at the Basilisk.',
         fr='**Le Serpent ne mord pas.** Il a des employés pour ça. Dans l’ordre : une Couleuvre en nœud papillon, une Hydre dont la troisième tête dort, et un Basilic. Ne regardez pas le Basilic.'),
    dict(nom='radio', jour='2027-02-13', pour='la Journée mondiale de la radio', vu='A doll with a sunflower for a head sits on an old radio; two fingers press a key, and an alarm goes off',
         en='**The Numbers Station.** A child’s voice recites the code of a door. Each of you hears two digits. Every key needs two fingers, and they cannot both be yours.\n-# This table did not open the door.',
         fr='**La Radio des Nombres.** Une voix d’enfant récite le code d’une porte. Chacun n’entend que deux chiffres. Chaque touche demande deux doigts, et ils ne peuvent pas être tous les deux à toi.\nCette table-là n’a pas ouvert la porte.'),
    dict(nom='foire', jour='2027-02-09', pour='Mardi gras', vu='Five stands of a funfair: ghosts fished out of a bathtub, a tray of glasses in a red corridor, a snail race, a birthday cake',
         en='**The Devil’s Funfair.** Twenty stands, four per visit, and you pay in teeth. The first try is free. It is always free.',
         fr='**La Fête foraine du Diable.** Vingt stands, quatre par visite, et on paie en dents. Le premier essai est gratuit. Il l’est toujours.'),
    dict(nom='cassette', vu='An old television shows a fly on a fried egg, a red phone rings, and four players do not agree on what they saw',
         en='**The Cursed Tape.** You all watch a tape. Then the phone rings, and a voice asks how many flies there were. You did not all watch the same tape.',
         fr='**La Cassette Maudite.** Vous regardez tous une cassette. Puis le téléphone sonne, et une voix demande combien il y avait de mouches. Vous n’avez pas tous regardé la même.'),
    dict(nom='amoureux', jour='2027-02-14', fixe=True, pour='la Saint-Valentin', vu='An angel with a heart on its card shoots an arrow through the whole table, in a garden full of apples',
         en='**Happy Valentine’s Day.** This is the Lover. It falls for whoever hurt it the most, and it proves it with arrows.',
         fr='**Bonne Saint-Valentin.** Voici l’Amoureux. Il s’éprend de celui qui l’a le plus blessé, et il le lui prouve avec des flèches.'),
    dict(nom='lune', jour='2027-01-22', pour='la pleine lune', votes=BETES, vu='A film set: a Moon made of tinfoil, a flag, a camera, and a hand that hesitates between the four beasts',
         en='**The Moon Studio.** A hangar, a Moon made of tinfoil, a flag that waves without wind. One take only. Who plays the astronaut?',
         fr='**Le Studio Lunaire.** Un hangar, une Lune en papier alu, un drapeau qui flotte sans vent. Une seule prise. Qui joue l’astronaute ?'),
    dict(nom='ombre', vu='The Owl turns purple, opens two red eyes and tears an angel’s card apart',
         en='**The Owl has two moods.** By day, it blesses you. By night, it sends the bill.',
         fr='**Le Hibou a deux humeurs.** Le jour, il te bénit. La nuit, il envoie la facture.'),
    dict(nom='chaine', vu='An old television between a doll in an armchair and a pile of chairs: a snowman does the weather, chairs dance, then the end of transmission',
         en='**The Ghost Channel.** Tonight on television: snow everywhere, a soup that is watching you, four chairs, one of them possessed, and the snail race, live, day three. There is a ghost on every channel, and it takes several paws to catch one.',
         fr='**La Chaîne Fantôme.** Ce soir à la télévision : de la neige partout, une soupe qui vous regarde, quatre chaises dont une possédée, et la course d’escargots, en direct, troisième jour. Il y a un fantôme sur chaque chaîne, et il faut plusieurs pattes pour en attraper un.'),
    dict(nom='gabriel', vu='An angel covered in eyes sends its own eyes at the four beasts',
         en='**Gabriel of the Thousand Eyes.** You have eight, between the four of you. Do the math.',
         fr='**Gabriel aux Mille Yeux.** Vous en avez huit, à vous quatre. Faites le calcul.'),
    dict(nom='pacte', vu='At night in a hotel corridor, a hooded guest knocks at room 145; the Devil unrolls a contract, and in the morning four beasts look at each other',
         en='**Room 145.** A gentleman with horns sells one single thing: the seat of the possessed. 250 coins, no questions. In the morning, the whole table learns that somebody signed. Never who.',
         fr='**La chambre 145.** Un monsieur à cornes vend une seule chose : la place du possédé. 250 pièces, sans poser de questions. Au matin, toute la table apprend que quelqu’un a signé. Jamais qui.'),
    dict(nom='agents', votes=('📸', '🕶️'), vu='Two men in black suits under a street lamp, a silver pen, a case full of dark glasses, and a hand that hesitates',
         en='**The Men in Black.** “Look over here. You never saw anything.”\n📸 Look at the flash: you forget two basic cards\n🕶️ Put on dark glasses: you gain 30 coins',
         fr='**Les Agents en Noir.** « Regardez ici. Vous n’avez jamais rien vu. »\n📸 Regarder le flash : tu oublies deux cartes de base\n🕶️ Mettre des lunettes noires : tu gagnes 30 pièces'),
    dict(nom='borgne', vu='The skeleton of a pirate plays an organ made of teeth while four beasts complete a torn map; then a door opens on empty chests',
         en='**One-Eye’s Treasure.** You hold your pieces of the map the wrong way round: everyone can see them except you. One wrong note on the organ, and the floor has one slab less.\n-# One-Eye had thought of everything, except filling the chests.',
         fr='**Le Trésor du Borgne.** Tu tiens tes morceaux de carte à l’envers : tout le monde les voit, sauf toi. Une fausse note à l’orgue, et le sol a une dalle de moins.\nLe Borgne avait tout prévu, sauf de remplir les coffres.'),
    dict(nom='langues', jour='2027-02-21', pour='la Journée de la langue maternelle', vu='The same travel agency in English, French, Spanish, Italian, German, Russian and Chinese',
         en='**Finland does not exist, in seven languages.** Finnish is not one of them.',
         fr='**La Finlande n’existe pas, en sept langues.** Le finnois n’en fait pas partie.'),
    dict(nom='karaoke', jour='2027-01-08', pour='l’anniversaire du King', votes=BETES, vu='A purple karaoke bar, a white suit, a microphone, and a hand that hesitates between the four beasts',
         en='**The King’s Karaoke.** “I’m his look-alike. Since 1977.” One of you has to sing, and the possessed can sing off-key on purpose. Who takes the mic?',
         fr='**Le Karaoké du King.** « Je suis son sosie. Depuis 1977. » L’un de vous doit chanter, et le possédé peut chanter faux exprès. Qui prend le micro ?'),
    dict(nom='machin', vu='A hedgehog in a block of ice, or was it a cactus? A needle pricks four bowls of blood, and one of them jumps',
         en='**The Thingy.** You all describe the object in the ice. One of you is a copy, sees something else, and does not know it. There is a needle for that.',
         fr='**Le Machin.** Vous décrivez tous l’objet pris dans la glace. L’un de vous est une copie, voit autre chose, et ne le sait pas. Il y a une aiguille pour ça.'),
    dict(nom='ophanim', vu='A wheel covered in eyes rolls over the four beasts',
         en='**The Ophanim.** Wheels within wheels, covered in eyes. We did not make that up, it is in the Bible. They also roll.',
         fr='**L’Ophanim.** Des roues dans des roues, couvertes d’yeux. On n’invente rien, c’est dans la Bible. En plus, ça roule.'),
    dict(nom='etables', vu='A big stone ring with strange signs around a pool of water; someone draws in it, the others push the wrong sign, and a gate opens on a saucer in a stable',
         en='**The Stablegate.** One of you sees the sign, and draws it in the water. The others have to recognize the drawing. We apologize in advance to your friendships.',
         fr='**La Porte des Étables.** Un seul voit le signe, et le dessine dans l’eau. Les autres doivent reconnaître le dessin. Pardon d’avance à vos amitiés.'),
    dict(nom='nibiru', jour='2027-01-19', pour='un mardi, forcément', votes=('🎉', '⛏️'), vu='A red planet in a purple sky, a prophet’s sign that says Tuesday, a cake, a shovel, and a hand that hesitates',
         en='**Nibiru.** “END OF THE WORLD TUESDAY.” The earlier dates are crossed out.\n🎉 Party before the end: everyone recovers 10 HP and loses 30 coins\n⛏️ Dig a shelter: everyone loses 4 HP and upgrades two cards',
         fr='**Nibiru.** « FIN DU MONDE MARDI. » Les dates d’avant sont barrées.\n🎉 Faire la fête avant la fin : chacun récupère 10 PV et perd 30 pièces\n⛏️ Creuser un abri : chacun perd 4 PV et améliore deux cartes'),
    dict(nom='champ', vu='A field at night, three cows, a red barn, dark shapes behind the haystack, and a camera that keeps missing',
         en='**The Hay-Files.** Half of you can see the thing. The other half has the camera. So far, our best photo shows a finger.',
         fr='**Aux Frontières du Champ.** La moitié d’entre vous voit la chose. L’autre moitié a l’appareil photo. Pour l’instant, notre meilleure photo montre un doigt.'),
]


def texte(p):
    """Le message entier. Discord ne met en petit que la ligne qui commence par « -# » : on le redit à chaque ligne du français."""
    return p['en'] + '\n' + '\n'.join('-# ' + ('🇫🇷 ' if k == 0 else '') + ligne for k, ligne in enumerate(p['fr'].split('\n')))


def fichier(p):
    """Le nom que voit celui qui enregistre l'image, d'après le titre anglais."""
    return 'melchisedec-' + re.sub(r'[^a-z0-9]+', '-', re.search(r'\*\*(.+?)\*\*', p['en'])[1].lower().replace('’', '')).strip('-') + '.gif'


def suivant(partis, aujourdhui, reserve=RESERVE):
    """Celui dont c'est le jour, ou dont c'était le jour depuis la dernière fois ; sinon le premier qui n'est pas parti, en laissant attendre ceux qui ont une date devant eux."""
    reste = [(p, (aujourdhui - date.fromisoformat(p['jour'])).days if 'jour' in p else None) for p in reserve if p['nom'] not in partis]
    du_jour = [p for p, retard in reste if retard is not None and (-(TOUS_LES // 2) <= retard <= 0 or retard > 0 and not p.get('fixe'))]
    return next(iter(du_jour + [p for p, retard in reste if retard is None]), None)


def calendrier(partis, depuis):
    """Les prochains rendez-vous après celui de « depuis » : [(date, post)]. Un jour sans rien à publier est sauté."""
    partis, jour, prevus = set(partis), depuis, []
    while any(p['nom'] not in partis for p in RESERVE) and (jour - depuis).days < 400:
        jour += timedelta(TOUS_LES); p = suivant(partis, jour)
        if p: prevus.append((jour, p)); partis.add(p['nom'])
    return prevus


def trous(prevus):
    """Les soirs où il n'y aurait rien, avant le dernier post prévu."""
    jours = {jour for jour, _ in prevus}
    return [d for d in (prevus[0][0] + timedelta(k) for k in range(0, (prevus[-1][0] - prevus[0][0]).days, TOUS_LES)) if d not in jours] if prevus else []
