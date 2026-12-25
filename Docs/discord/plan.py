"""Le plan du serveur Discord : rôles, salons, droits, filtres. Les textes sont dans textes.py, la construction dans construire.py."""
import textes as T

# ---------------------------------------------------------------- les droits de Discord
_NOMS = ("CREATE_INSTANT_INVITE KICK_MEMBERS BAN_MEMBERS ADMINISTRATOR MANAGE_CHANNELS MANAGE_GUILD ADD_REACTIONS VIEW_AUDIT_LOG PRIORITY_SPEAKER STREAM VIEW_CHANNEL SEND_MESSAGES "
         "SEND_TTS_MESSAGES MANAGE_MESSAGES EMBED_LINKS ATTACH_FILES READ_MESSAGE_HISTORY MENTION_EVERYONE USE_EXTERNAL_EMOJIS VIEW_GUILD_INSIGHTS CONNECT SPEAK MUTE_MEMBERS DEAFEN_MEMBERS "
         "MOVE_MEMBERS USE_VAD CHANGE_NICKNAME MANAGE_NICKNAMES MANAGE_ROLES MANAGE_WEBHOOKS MANAGE_GUILD_EXPRESSIONS USE_APPLICATION_COMMANDS REQUEST_TO_SPEAK MANAGE_EVENTS MANAGE_THREADS "
         "CREATE_PUBLIC_THREADS CREATE_PRIVATE_THREADS USE_EXTERNAL_STICKERS SEND_MESSAGES_IN_THREADS USE_EMBEDDED_ACTIVITIES MODERATE_MEMBERS VIEW_CREATOR_MONETIZATION_ANALYTICS USE_SOUNDBOARD "
         "CREATE_GUILD_EXPRESSIONS CREATE_EVENTS USE_EXTERNAL_SOUNDS SEND_VOICE_MESSAGES _47 SET_VOICE_CHANNEL_STATUS SEND_POLLS USE_EXTERNAL_APPS PIN_MESSAGES BYPASS_SLOWMODE").split()
BIT = {n: 1 << i for i, n in enumerate(_NOMS)}


def droits(noms):
    return sum(BIT[n] for n in noms.split())


# Un membre ordinaire peut tout faire pour parler et jouer. Retirés par rapport aux réglages d'origine : prévenir tout le monde d'un coup,
# ajouter des emojis ou des événements au serveur, ouvrir des fils privés, faire parler des applications d'ailleurs.
MEMBRE = droits("CREATE_INSTANT_INVITE ADD_REACTIONS STREAM VIEW_CHANNEL SEND_MESSAGES EMBED_LINKS ATTACH_FILES READ_MESSAGE_HISTORY USE_EXTERNAL_EMOJIS CONNECT SPEAK USE_VAD CHANGE_NICKNAME "
                "USE_APPLICATION_COMMANDS REQUEST_TO_SPEAK CREATE_PUBLIC_THREADS USE_EXTERNAL_STICKERS SEND_MESSAGES_IN_THREADS USE_EMBEDDED_ACTIVITIES USE_SOUNDBOARD USE_EXTERNAL_SOUNDS "
                "SEND_VOICE_MESSAGES SET_VOICE_CHANNEL_STATUS SEND_POLLS")
MODERATEUR = droits("KICK_MEMBERS BAN_MEMBERS VIEW_AUDIT_LOG MANAGE_MESSAGES MENTION_EVERYONE MUTE_MEMBERS DEAFEN_MEMBERS MOVE_MEMBERS MANAGE_NICKNAMES MANAGE_THREADS MODERATE_MEMBERS "
                    "MANAGE_EVENTS CREATE_EVENTS PIN_MESSAGES BYPASS_SLOWMODE")
ECRIRE = droits("SEND_MESSAGES SEND_MESSAGES_IN_THREADS CREATE_PUBLIC_THREADS CREATE_PRIVATE_THREADS")
VOIR = droits("VIEW_CHANNEL")
# Auto Voice Channels, le bot qui ouvre une table de plus quand on entre dans « Créer une table ». Il n'a de droits que sur les salons vocaux des sept langues ; ailleurs il ne voit rien.
BOT_TABLES, TABLES = '479393422705426432', droits("VIEW_CHANNEL CONNECT MANAGE_CHANNELS MOVE_MEMBERS SEND_MESSAGES EMBED_LINKS")

# ---------------------------------------------------------------- les rôles, du plus haut au plus bas
ROLES = [
    dict(cle='dev', nom='Dev', couleur=0xc2412b, a_part=True, droits=droits('ADMINISTRATOR')),
    dict(cle='mod', nom='Moderator', couleur=0xe0ac35, a_part=True, droits=MODERATEUR, appelable=True),
    dict(cle='beta', nom='Beta tester', couleur=0x7fb2b4, a_part=True),
    dict(cle='rat', nom='Rat', couleur=0xe8604a), dict(cle='toad', nom='Toad', couleur=0x5fa06b), dict(cle='owl', nom='Owl', couleur=0xd49a16),
    dict(cle='snake', nom='Snake', couleur=0x4f7fd1), dict(cle='suspect', nom='Suspect', couleur=0x9a84cf),
    *[dict(cle='langue_' + l, nom=T.COINS[l]['nom']) for l in T.LANGUES],
    dict(cle='news', nom='News'), dict(cle='playtests', nom='Playtests'), dict(cle='soirees', nom='Game nights'),
]

# ---------------------------------------------------------------- les salons
TEXTE, VOCAL, CATEGORIE, ANNONCES, FORUM = 0, 2, 4, 5, 15
TOUS = 'tous'   # @everyone


def _lecture():   # tout le monde lit, seule l'équipe écrit
    return {TOUS: (0, ECRIRE)}


def _reserve(*roles):   # caché, sauf pour ces rôles
    return {TOUS: (0, VOIR), **{r: (VOIR, 0) for r in roles}}


def _coin(l):   # « attend » : ouvert à tous tant que le bot des tables n'est pas arrivé, car Discord n'accepte des droits à son nom qu'une fois qu'il est là, et il doit voir ces salons en arrivant
    c, ferme, lecture = T.COINS[l], _reserve('langue_' + l, 'mod'), {TOUS: (0, VOIR), 'langue_' + l: (VOIR, ECRIRE), 'mod': (VOIR | ECRIRE, 0)}
    vocal = {**ferme, 'tables': (TABLES, 0)}
    return dict(cle='coin_' + l, nom=c['categorie'], droits=vocal, attend=True, salons=[
        dict(cle='accueil_' + l, nom=c['accueil'], type=TEXTE, sujet=c['sujet_accueil'], droits=lecture),
        dict(cle='chat_' + l, nom=c['chat'], type=TEXTE, sujet=c['sujet_chat'], droits=ferme),
        dict(cle='lfg_' + l, nom=c['lfg'], type=FORUM, sujet=c['sujet_lfg'], droits=ferme, etiquettes=[(n, e, False) for n, e in zip(c['etiquettes'], T.ETIQUETTES_TABLE)],
             reaction='✋', tri=1, archive=1440, etiquette_obligatoire=True),
        dict(cle='salon_' + l, nom=c['salon'], type=VOCAL),
        *[dict(cle=f't{i + 1}_{l}', nom=n, type=VOCAL, places=4) for i, n in enumerate(c['tables'])],
        dict(cle='creer_' + l, nom=c['creer'], type=VOCAL, places=4, attend=True)])


S = T.SUJETS
PLAN = [
    dict(cle='maison', nom='👁️ MELCHISEDEC', droits=_lecture(), salons=[
        dict(cle='accueil', nom='📜・start-here', type=TEXTE, sujet=S['accueil']),
        dict(cle='regles', nom='⚖️・rules', type=TEXTE, sujet=S['regles']),
        dict(cle='annonces', nom='📣・announcements', type=ANNONCES, sujet=S['annonces']),
        dict(cle='notes', nom='🛠️・patch-notes', type=ANNONCES, sujet=S['notes']),
        dict(cle='coulisses', nom='🎬・sneak-peeks', type=TEXTE, sujet=S['coulisses'])]),
    *[_coin(l) for l in T.LANGUES],
    # « Text Channels » et « general », créés par Discord avec le serveur : on les renomme, on ne les efface pas
    dict(cle='commun', nom='🌍 EVERYONE', adopte='1586137540795310260', salons=[
        dict(cle='bonjour', nom='👋・say-hello', type=TEXTE, sujet=S['bonjour'], adopte='1586137540795310262'),
        dict(cle='strategie', nom='🧠・strategy', type=TEXTE, sujet=S['strategie']),
        dict(cle='theories', nom='🕯️・theories', type=TEXTE, sujet=S['theories']),
        dict(cle='creations', nom='🎨・creations', type=TEXTE, sujet=S['creations']),
        dict(cle='divers', nom='🎲・off-topic', type=TEXTE, sujet=S['divers'])]),
    dict(cle='atelier', nom='🔧 HELP THE GAME', salons=[
        dict(cle='bugs', nom='🐛・bug-reports', type=FORUM, sujet=T.BUGS, etiquettes=T.BUGS_ETIQUETTES, reaction='✋', tri=0, archive=10080, etiquette_obligatoire=True),
        dict(cle='idees', nom='💡・ideas', type=FORUM, sujet=T.IDEES, etiquettes=T.IDEES_ETIQUETTES, reaction='👍', tri=0, archive=10080, etiquette_obligatoire=True),
        dict(cle='aide', nom='🛟・help', type=TEXTE, sujet=S['aide'])]),
    dict(cle='hotel', nom='🏨 CAROLE HOTEL', adopte='1586137540795310261', salons=[
        dict(cle='hall', nom='🛎️ Lobby', type=VOCAL, adopte='1586137540795310263'),
        dict(cle='chambre145', nom='🛏️ Room 145 (AFK)', type=VOCAL)]),
    dict(cle='coin_beta', nom='🧪 BETA', droits=_reserve('beta', 'mod'), salons=[
        dict(cle='beta_versions', nom='🧪・beta-versions', type=TEXTE, sujet='Les versions d’essai. · Test versions.', droits={TOUS: (0, VOIR), 'beta': (VOIR, ECRIRE), 'mod': (VOIR | ECRIRE, 0)}),
        dict(cle='beta_chat', nom='🧪・beta-chat', type=TEXTE, sujet='Entre testeurs. · Between testers.'),
        dict(cle='beta_avis', nom='🧪・beta-feedback', type=FORUM, sujet=T.BETA_AVIS, etiquettes=[(n, e, False) for n, e in T.BETA_ETIQUETTES], reaction='👍', tri=0, archive=10080),
        dict(cle='beta_t1', nom='🧪 Table 1', type=VOCAL, places=4), dict(cle='beta_t2', nom='🧪 Table 2', type=VOCAL, places=4)]),
    dict(cle='bureau', nom='🗝️ ÉQUIPE', droits=_reserve('mod'), salons=[
        dict(cle='equipe', nom='🗝️・équipe', type=TEXTE, sujet='Entre nous. Le mode d’emploi du serveur est épinglé.'),
        dict(cle='journal', nom='📓・journal', type=TEXTE, sujet='Ce que Salem a bloqué, et les alertes de Discord.'),
        dict(cle='bureau_vocal', nom='🗝️ Bureau', type=VOCAL)]),
]
# l'ordre à l'écran : l'équipe tout en haut (elle seule voit sa rubrique), l'accueil, les testeurs, les langues, puis les salons communs
PLAN.sort(key=lambda c: {'bureau': 0, 'maison': 1, 'coin_beta': 2}.get(c['cle'], 3))
# les salons ouverts à tous dès l'arrivée (Discord en veut sept, dont cinq où l'on peut écrire)
PAR_DEFAUT = ['accueil', 'regles', 'annonces', 'notes', 'coulisses', 'bonjour', 'strategie', 'theories', 'creations', 'divers', 'bugs', 'idees', 'aide', 'hall', 'chambre145']

# ---------------------------------------------------------------- les filtres automatiques de Discord (une seule règle par type, sauf « mots »)
MOTS, SPAM, LISTES, MENTIONS = 1, 3, 4, 5
FILTRES = [
    dict(cle='insultes', nom='Insultes racistes et mots sexuels', type=LISTES, donnees=dict(presets=[2, 3], allow_list=[]), mot="The Carole Hotel does not allow that word."),
    dict(cle='spam', nom='Spam', type=SPAM, donnees={}, mot="That looks like spam to the cat."),
    dict(cle='mentions', nom='Trop de personnes appelées d’un coup', type=MENTIONS, donnees=dict(mention_total_limit=6, mention_raid_protection_enabled=True), mot="Too many people called at once.", pause=600),
    dict(cle='pub', nom='Invitations et arnaques', type=MOTS, mot="No ads and no scams here (rule 4).",
         donnees=dict(keyword_filter=['*discord.gg/*', '*discord.com/invite/*', '*discordapp.com/invite/*', '*free nitro*', '*nitro for free*', '*nitro gratuit*', '*nitro gratis*', '*steam gift 50*',
                                      '*steamcommunlty*', '*steamcommunnity*', '*steamcommmunity*', '*dlscord*', '*discorcl*'], regex_patterns=[], allow_list=[])),
]

# ---------------------------------------------------------------- autocollants (cinq places offertes) et sons de table (huit places offertes)
AUTOCOLLANTS = [('rat', 'The Rat', 'A rat in a jester’s hat, knife in paw.', 'rat'), ('toad', 'The Toad', 'A crowned toad and a sword far too big.', 'frog'), ('owl', 'The Owl', 'An owl in a tiara. It knows.', 'owl'),
                ('snake', 'The Snake', 'A snake in a hat, at its magic table.', 'snake'), ('salem', 'Salem', 'The cat of the Carole Hotel, behind his counter.', 'black_cat')]
# les bruits du jeu (Resources/Audio) : le chat, le marteau du tribunal, le doigt accusateur… à jouer dans les tables vocales
SONS = [('meow', 'Salem', '🐈‍⬛'), ('gavel', 'Gavel', '🔨'), ('accuse', 'It’s you!', '👉'), ('verdict', 'Verdict', '⚖️'), ('hotel_bell', 'Hotel bell', '🛎️'), ('devil_laugh', 'Devil’s laugh', '😈'), ('carnage', 'Carnage', '💥'), ('jackpot', 'Jackpot', '🎰')]
