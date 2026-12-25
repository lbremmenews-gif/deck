"""Tous les textes du Discord de Melchisedec, dans les sept langues du jeu (25 décembre).

Règles : tutoiement, phrases courtes, humour noir ; les mots du jeu viennent de Docs/anglais/glossaire.md et des tables Resources/Loc ;
les accroches sont celles de la page Steam. Rien ici ne dévoile les deux héros cachés, et rien ne promet ce qui n'est pas décidé.
{lfg}, {chat}, {t1}… sont remplacés par les vrais salons au moment de la construction (construire.py).
Une phrase entre [[ ]] ne s'affiche que si le bot des tables est sur le serveur : sans lui, « Créer une table » n'ouvre rien.
Limites de Discord : nom de salon 100 signes, sujet 1024 (forum 4096), étiquette 20, message 2000, message « à blocs » 4000 en tout.
"""

LANGUES = ['fr', 'en', 'es', 'it', 'de', 'ru', 'zh']

# ---------------------------------------------------------------- les coins par langue
COINS = {
    'fr': dict(
        drapeau='🇫🇷', nom='Français', categorie='🇫🇷 FRANÇAIS',
        choix='Discuter et trouver des tables de 4 en français. Coche aussi tes autres langues.',
        accueil='📖・bienvenue', chat='💬・discussion', lfg='🃏・trouver-une-table', salon='🛋️ Le Salon',
        tables=['🐀 Table du Rat', '🐸 Table du Crapaud', '🦉 Table du Hibou', '🐍 Table du Serpent'], creer='➕ Créer une table', table='🃏 Table $#',
        sujet_accueil='Le coin français : par où commencer.', sujet_chat='Pour parler du jeu, et du reste.',
        sujet_lfg="Une table, c’est quatre joueurs. Dans le titre : l’heure et les places libres (« Ce soir 21 h (Paris), il manque 2 joueurs »). "
                  "Choisis au moins une étiquette. À quatre, installez-vous à une table vocale et mets l’étiquette « complet ».",
        etiquettes=['maintenant', 'plus tard', '1 place', '2 places', '3 places', 'débutants bienvenus', 'sans micro', 'complet'],
        bloc1="# Bienvenue au Carole Hotel\nJe suis Salem, le chat de l’hôtel. Je dors beaucoup, mais ta chambre est prête. Dans ce coin, on parle français.\n\n"
              "**Melchisedec** est un jeu de cartes à quatre, sur PC. Quatre bêtes montent au Paradis pour l’abattre. L’une d’elles est possédée, et sourit comme les autres. "
              "Tu construis ton deck, tu frappes des anges couverts d’yeux, tu votes, et tu te trompes de coupable.",
        bloc2="### Par où commencer\nTrouver trois joueurs : {lfg}\nJouer à voix haute : {t1} {t2} {t3} {t4}\n-# Quatre tables, quatre chaises par table.[[ Toutes prises ? Entre dans {creer} : une nouvelle table s’ouvre et t’y emmène.]]\n"
              "Parler sans jouer : {salon}\nÉcrire : {chat}",
        autres="### Tu parles une autre langue ?\nOuvre <id:customize> et coche-la aussi : son coin s’ouvre à côté de celui-ci, et tu trouves des tables dans les deux. Tu changes quand tu veux.",
        bloc3="### On nous demande souvent\n**Quand sort le jeu ?** Au premier trimestre 2027, sur PC, avec Steam.\n"
              "**Faut-il être quatre ?** C’est mieux. Des robots prennent les chaises vides.\n"
              "**Et le vocal ?** Le jeu n’en a pas : on se parle ici, à table. C’est là que tout se décide.\n"
              "**Il me manque des salons.** Ouvre <id:browse> et coche tout ton coin.\n"
              "**J’ai trouvé un bug.** Raconte-le dans {bugs}, en français si tu veux.",
        bloc4="-# Les règles de la maison tiennent en sept lignes : {regles}",
        lfg_titre='Comment trouver une table de 4',
        lfg_texte="**1. Cherche.** Une table t’attend peut-être déjà dans la liste.\n"
                  "**2. Sinon, ouvre la tienne.** Crée un post. En titre, l’heure et les places libres : `Ce soir 21 h (Paris), il manque 2 joueurs`. Ajoute une étiquette.\n"
                  "**3. À quatre, asseyez-vous.** Prenez une table vocale libre : {t1} {t2} {t3} {t4}. Il y a quatre chaises, pas une de plus.[[ Toutes prises ? {creer} en ouvre une nouvelle, qui disparaît une fois vide.]]\n"
                  "**4. L’hôte crée la partie en ligne** et donne le code dans la discussion de la table. Les autres collent le code dans le jeu.\n"
                  "**5. C’est plein ?** Mets l’étiquette « complet ».\n\n"
                  "🌐 Tu joues aussi dans une autre langue ? Coche-la dans <id:customize> : ses tables s’ajoutent aux tiennes.\n"
                  "🔔 Pour savoir quand une table s’ouvre : appui long (ou clic droit) sur ce salon, puis Notifications.\n"
                  "🎙️ Pas de micro ? Écris-le dans le titre. Tu auras l’air suspect, c’est normal.\n"
                  "-# Tout le monde doit avoir la même version du jeu. Elle est écrite dans le menu.",
        ouvre="Coche le français, et toutes les autres langues que tu parles : chacune ouvre son coin, pour discuter et pour jouer à quatre."),
    'en': dict(
        drapeau='🇬🇧', nom='English', categorie='🇬🇧 ENGLISH',
        choix='Chat and find tables of 4 in English. Tick your other languages too.',
        accueil='📖・welcome', chat='💬・chat', lfg='🃏・find-a-table', salon='🛋️ The Lounge',
        tables=['🐀 The Rat’s Table', '🐸 The Toad’s Table', '🦉 The Owl’s Table', '🐍 The Snake’s Table'], creer='➕ Create a table', table='🃏 Table $#',
        sujet_accueil='The English corner: where to start.', sujet_chat='Talk about the game, and everything else.',
        sujet_lfg="A table is four players. In the title: the time and the free seats (“Tonight 9 PM (London), 2 seats left”). "
                  "Pick at least one tag. Once you are four, sit down at a voice table and add the “full” tag.",
        etiquettes=['now', 'later', '1 seat', '2 seats', '3 seats', 'beginners welcome', 'no mic', 'full'],
        bloc1="# Welcome to the Carole Hotel\nI’m Salem, the hotel cat. I sleep a lot, but your room is ready. In this corner, we speak English.\n\n"
              "**Melchisedec** is a card game for four, on PC. Four beasts climb to Heaven to tear it down. One of them is possessed, and smiles like the others. "
              "You build your deck, you strike angels covered in eyes, you vote, and you blame the wrong one.",
        bloc2="### Where to start\nFind three players: {lfg}\nPlay out loud: {t1} {t2} {t3} {t4}\n-# Four tables, four chairs each.[[ All taken? Step into {creer}: a new table opens and takes you there.]]\n"
              "Talk without playing: {salon}\nWrite: {chat}",
        autres="### Do you speak another language?\nOpen <id:customize> and tick it too: its corner opens next to this one, and you find tables in both. Change it whenever you like.",
        bloc3="### People often ask\n**When is it out?** First quarter of 2027, on PC, through Steam.\n"
              "**Do we have to be four?** It’s better. Bots take the empty chairs.\n"
              "**What about voice?** The game has none of its own: you talk here, at the table. That’s where everything is decided.\n"
              "**Some channels are missing.** Open <id:browse> and tick your whole corner.\n"
              "**I found a bug.** Tell us in {bugs}.",
        bloc4="-# The house rules fit in seven lines: {regles}",
        lfg_titre='How to find a table of 4',
        lfg_texte="**1. Look around.** A table may already be waiting for you in the list.\n"
                  "**2. If not, open your own.** Create a post. In the title, the time and the free seats: `Tonight 9 PM (London), 2 seats left`. Add a tag.\n"
                  "**3. Once you are four, sit down.** Take a free voice table: {t1} {t2} {t3} {t4}. There are four chairs, not one more.[[ All taken? {creer} opens a new one. It vanishes once empty.]]\n"
                  "**4. The host creates the online game** and gives the code in the table’s chat. The others paste the code in the game.\n"
                  "**5. Full?** Add the “full” tag.\n\n"
                  "🌐 Do you also play in another language? Tick it in <id:customize>: its tables join yours.\n"
                  "🔔 To know when a table opens: long-press (or right-click) this channel, then Notifications.\n"
                  "🎙️ No microphone? Say so in the title. You will look suspicious. That’s normal.\n"
                  "-# Everyone needs the same version of the game. It is written in the menu.",
        ouvre="Tick English, and every other language you speak: each one opens its own corner, to chat and to play in fours."),
    'es': dict(
        drapeau='🇪🇸', nom='Español', categorie='🇪🇸 ESPAÑOL',
        choix='Charlar y encontrar mesas de 4 en español. Marca también tus otros idiomas.',
        accueil='📖・bienvenida', chat='💬・charla', lfg='🃏・buscar-mesa', salon='🛋️ El Salón',
        tables=['🐀 Mesa de la Rata', '🐸 Mesa del Sapo', '🦉 Mesa del Búho', '🐍 Mesa de la Serpiente'], creer='➕ Crear una mesa', table='🃏 Mesa $#',
        sujet_accueil='El rincón en español: por dónde empezar.', sujet_chat='Para hablar del juego, y de lo demás.',
        sujet_lfg="Una mesa son cuatro jugadores. En el título: la hora y los sitios libres («Esta noche a las 21 h (España), faltan 2 jugadores»). "
                  "Elige al menos una etiqueta. Con cuatro jugadores, a sentarse en una mesa de voz: añade la etiqueta «completo».",
        etiquettes=['ahora', 'más tarde', '1 sitio', '2 sitios', '3 sitios', 'novatos bienvenidos', 'sin micro', 'completo'],
        bloc1="# Te damos la bienvenida al Carole Hotel\nSoy Salem, el gato del hotel. Duermo mucho, pero tu habitación está lista. En este rincón se habla español.\n\n"
              "**Melchisedec** es un juego de cartas para cuatro, en PC. Cuatro bestias suben al Paraíso para derribarlo. Una de ellas está poseída, y sonríe como las demás. "
              "Construyes tu mazo, golpeas a ángeles cubiertos de ojos, votas y acusas a quien no era.",
        bloc2="### Por dónde empezar\nEncontrar a tres jugadores: {lfg}\nJugar en voz alta: {t1} {t2} {t3} {t4}\n-# Cuatro mesas, cuatro sillas por mesa.[[ ¿Todas ocupadas? Entra en {creer}: se abre una mesa nueva y te lleva a ella.]]\n"
              "Hablar sin jugar: {salon}\nEscribir: {chat}",
        autres="### ¿Hablas otro idioma?\nAbre <id:customize> y márcalo también: su rincón se abre junto a este y encuentras mesas en los dos. Cámbialo cuando quieras.",
        bloc3="### Nos preguntan a menudo\n**¿Cuándo sale el juego?** En el primer trimestre de 2027, en PC, con Steam.\n"
              "**¿Hay que ser cuatro?** Es mejor. Los bots ocupan las sillas vacías.\n"
              "**¿Y el chat de voz?** El juego no tiene: se habla aquí, en la mesa. Ahí se decide todo.\n"
              "**Me faltan canales.** Abre <id:browse> y marca todo tu rincón.\n"
              "**He encontrado un error.** Cuéntalo en {bugs}, en español si quieres.",
        bloc4="-# Las normas de la casa caben en siete líneas: {regles}",
        lfg_titre='Cómo encontrar una mesa de 4',
        lfg_texte="**1. Busca.** Quizá ya te espera una mesa en la lista.\n"
                  "**2. Si no, abre la tuya.** Crea una publicación. En el título, la hora y los sitios libres: `Esta noche a las 21 h (España), faltan 2 jugadores`. Añade una etiqueta.\n"
                  "**3. Con cuatro jugadores, a sentarse.** En una mesa de voz libre: {t1} {t2} {t3} {t4}. Hay cuatro sillas, ni una más.[[ ¿Todas ocupadas? {creer} abre otra, que desaparece al quedarse vacía.]]\n"
                  "**4. El anfitrión crea la partida en línea** y da el código en el chat de la mesa. Los demás pegan el código en el juego.\n"
                  "**5. ¿Mesa llena?** Pon la etiqueta «completo».\n\n"
                  "🌐 ¿También juegas en otro idioma? Márcalo en <id:customize>: sus mesas se suman a las tuyas.\n"
                  "🔔 Para saber cuándo se abre una mesa: mantén pulsado este canal (o clic derecho) y entra en Notificaciones.\n"
                  "🎙️ ¿Sin micrófono? Dilo en el título. Levantarás sospechas. Es normal.\n"
                  "-# Todos necesitan la misma versión del juego. Está escrita en el menú.",
        ouvre="Marca español y todos los demás idiomas que hables: cada uno abre su rincón, para charlar y para jugar de cuatro en cuatro."),
    'it': dict(
        drapeau='🇮🇹', nom='Italiano', categorie='🇮🇹 ITALIANO',
        choix='Chiacchierare e trovare tavoli da 4 in italiano. Spunta anche le altre lingue che parli.',
        accueil='📖・benvenuti', chat='💬・chiacchiere', lfg='🃏・cerca-un-tavolo', salon='🛋️ Il Salotto',
        tables=['🐀 Tavolo del Ratto', '🐸 Tavolo del Rospo', '🦉 Tavolo del Gufo', '🐍 Tavolo del Serpente'], creer='➕ Crea un tavolo', table='🃏 Tavolo $#',
        sujet_accueil='L’angolo italiano: da dove iniziare.', sujet_chat='Per parlare del gioco, e di tutto il resto.',
        sujet_lfg="Un tavolo sono quattro giocatori. Nel titolo: l’ora e i posti liberi (“Stasera alle 21, mancano 2 giocatori”). "
                  "Scegli almeno un’etichetta. In quattro, sedetevi a un tavolo vocale e aggiungi l’etichetta “al completo”.",
        etiquettes=['adesso', 'più tardi', '1 posto', '2 posti', '3 posti', 'principianti ok', 'senza microfono', 'al completo'],
        bloc1="# Benvenuti al Carole Hotel\nSono Salem, il gatto dell’hotel. Dormo molto, ma la tua stanza è pronta. In questo angolo si parla italiano.\n\n"
              "**Melchisedec** è un gioco di carte per quattro, su PC. Quattro bestie salgono in Paradiso per abbatterlo. Una di loro è posseduta, e sorride come le altre. "
              "Costruisci il tuo mazzo, colpisci angeli coperti di occhi, voti, e accusi chi non c’entra niente.",
        bloc2="### Da dove iniziare\nTrovare tre giocatori: {lfg}\nGiocare ad alta voce: {t1} {t2} {t3} {t4}\n-# Quattro tavoli, quattro sedie per tavolo.[[ Tutti occupati? Entra in {creer}: si apre un nuovo tavolo e ti ci porta.]]\n"
              "Parlare senza giocare: {salon}\nScrivere: {chat}",
        autres="### Parli un’altra lingua?\nApri <id:customize> e spunta anche quella: il suo angolo si apre accanto a questo e trovi tavoli in entrambi. Cambi quando vuoi.",
        bloc3="### Ce lo chiedono spesso\n**Quando esce il gioco?** Nel primo trimestre del 2027, su PC, con Steam.\n"
              "**Bisogna essere in quattro?** È meglio. I bot occupano le sedie vuote.\n"
              "**E la chat vocale?** Il gioco non ne ha una: si parla qui, al tavolo. È lì che si decide tutto.\n"
              "**Mi mancano dei canali.** Apri <id:browse> e spunta tutto il tuo angolo.\n"
              "**Ho trovato un bug.** Raccontalo in {bugs}, in italiano se vuoi.",
        bloc4="-# Le regole della casa stanno in sette righe: {regles}",
        lfg_titre='Come trovare un tavolo da 4',
        lfg_texte="**1. Cerca.** Forse un tavolo ti aspetta già nella lista.\n"
                  "**2. Altrimenti, apri il tuo.** Crea un post. Nel titolo, l’ora e i posti liberi: `Stasera alle 21, mancano 2 giocatori`. Aggiungi un’etichetta.\n"
                  "**3. In quattro, sedetevi.** Prendete un tavolo vocale libero: {t1} {t2} {t3} {t4}. Ci sono quattro sedie, non una di più.[[ Tutti occupati? {creer} ne apre un altro, che sparisce quando è vuoto.]]\n"
                  "**4. L’host crea la partita online** e dà il codice nella chat del tavolo. Gli altri incollano il codice nel gioco.\n"
                  "**5. È pieno?** Metti l’etichetta “al completo”.\n\n"
                  "🌐 Giochi anche in un’altra lingua? Spuntala in <id:customize>: i suoi tavoli si aggiungono ai tuoi.\n"
                  "🔔 Per sapere quando si apre un tavolo: tieni premuto questo canale (o clic destro), poi Notifiche.\n"
                  "🎙️ Niente microfono? Scrivilo nel titolo. Desterai sospetti. È normale.\n"
                  "-# Tutti devono avere la stessa versione del gioco. È scritta nel menu.",
        ouvre="Spunta l’italiano e tutte le altre lingue che parli: ognuna apre il suo angolo, per chiacchierare e per giocare in quattro."),
    'de': dict(
        drapeau='🇩🇪', nom='Deutsch', categorie='🇩🇪 DEUTSCH',
        choix='Reden und Vierertische finden, auf Deutsch. Hake auch deine anderen Sprachen an.',
        accueil='📖・willkommen', chat='💬・plauderecke', lfg='🃏・tisch-finden', salon='🛋️ Der Salon',
        tables=['🐀 Rattentisch', '🐸 Krötentisch', '🦉 Eulentisch', '🐍 Schlangentisch'], creer='➕ Tisch erstellen', table='🃏 Tisch $#',
        sujet_accueil='Die deutsche Ecke: wo du anfängst.', sujet_chat='Zum Reden über das Spiel und alles andere.',
        sujet_lfg="Ein Tisch, das sind vier Spieler. In den Titel gehören die Uhrzeit und die freien Plätze („Heute 21 Uhr, 2 Plätze frei“). "
                  "Wähle mindestens ein Tag. Sobald ihr zu viert seid, setzt euch an einen Sprachtisch und füge das Tag „voll“ hinzu.",
        etiquettes=['jetzt', 'später', '1 Platz', '2 Plätze', '3 Plätze', 'Anfänger willkommen', 'ohne Mikro', 'voll'],
        bloc1="# Willkommen im Carole Hotel\nIch bin Salem, der Kater des Hotels. Ich schlafe viel, aber dein Zimmer ist fertig. In dieser Ecke wird Deutsch gesprochen.\n\n"
              "**Melchisedec** ist ein Kartenspiel für vier, auf dem PC. Vier Tiere steigen ins Paradies auf, um es zu stürzen. Eines von ihnen ist besessen und lächelt wie die anderen. "
              "Du baust dein Deck, triffst Engel voller Augen, stimmst ab und beschuldigst den Falschen.",
        bloc2="### Wo du anfängst\nDrei Mitspieler finden: {lfg}\nMit Stimme spielen: {t1} {t2} {t3} {t4}\n-# Vier Tische, vier Stühle pro Tisch.[[ Alle besetzt? Geh in {creer}: Ein neuer Tisch öffnet sich, und du sitzt schon dran.]]\n"
              "Reden, ohne zu spielen: {salon}\nSchreiben: {chat}",
        autres="### Sprichst du noch eine Sprache?\nÖffne <id:customize> und hake sie auch an: Ihre Ecke öffnet sich neben dieser, und du findest Tische in beiden. Ändern kannst du das jederzeit.",
        bloc3="### Oft gefragt\n**Wann erscheint das Spiel?** Im ersten Quartal 2027, auf dem PC, über Steam.\n"
              "**Müssen wir zu viert sein?** Besser ist es. Bots nehmen die leeren Stühle.\n"
              "**Und der Sprachchat?** Das Spiel hat keinen eigenen: Geredet wird hier, am Tisch. Dort entscheidet sich alles.\n"
              "**Mir fehlen Kanäle.** Öffne <id:browse> und hake deine ganze Ecke an.\n"
              "**Ich habe einen Bug gefunden.** Erzähl davon in {bugs}, gern auf Deutsch.",
        bloc4="-# Die Hausregeln passen in sieben Zeilen: {regles}",
        lfg_titre='So findest du einen Vierertisch',
        lfg_texte="**1. Schau nach.** Vielleicht wartet in der Liste schon ein Tisch auf dich.\n"
                  "**2. Sonst eröffne deinen eigenen.** Erstelle einen Post. In den Titel gehören die Uhrzeit und die freien Plätze: `Heute 21 Uhr, 2 Plätze frei`. Füge ein Tag hinzu.\n"
                  "**3. Zu viert? Setzt euch.** Nehmt einen freien Sprachtisch: {t1} {t2} {t3} {t4}. Es gibt vier Stühle, keinen mehr.[[ Alle besetzt? {creer} öffnet einen neuen. Er verschwindet, sobald er leer ist.]]\n"
                  "**4. Der Host erstellt das Online-Spiel** und schreibt den Code in den Chat des Tisches. Die anderen fügen den Code im Spiel ein.\n"
                  "**5. Voll?** Setz das Tag „voll“.\n\n"
                  "🌐 Du spielst auch in einer anderen Sprache? Hake sie in <id:customize> an: Ihre Tische kommen zu deinen dazu.\n"
                  "🔔 Du willst wissen, wann ein Tisch aufgeht: Halte diesen Kanal gedrückt (oder Rechtsklick), dann Benachrichtigungen.\n"
                  "🎙️ Kein Mikrofon? Schreib es in den Titel. Das wirkt verdächtig. Das ist normal.\n"
                  "-# Alle brauchen dieselbe Version des Spiels. Sie steht im Menü.",
        ouvre="Hake Deutsch an und jede andere Sprache, die du sprichst: Jede öffnet ihre eigene Ecke, zum Reden und zum Spielen zu viert."),
    'ru': dict(
        drapeau='🇷🇺', nom='Русский', categorie='🇷🇺 РУССКИЙ',
        choix='Общаться и находить столы на четверых на русском. Отметь и другие свои языки.',
        accueil='📖・добро-пожаловать', chat='💬・общение', lfg='🃏・найти-стол', salon='🛋️ Гостиная',
        tables=['🐀 Стол Крысы', '🐸 Стол Жабы', '🦉 Стол Совы', '🐍 Стол Змеи'], creer='➕ Создать стол', table='🃏 Стол $#',
        sujet_accueil='Русский уголок: с чего начать.', sujet_chat='Здесь говорят об игре и обо всём остальном.',
        sujet_lfg="Стол — это четыре игрока. В заголовке: время и свободные места («Сегодня в 21:00 по Москве, нужны ещё двое»). "
                  "Выбери хотя бы одну метку. Когда вас четверо, садитесь за голосовой стол и добавь метку «стол полон».",
        etiquettes=['сейчас', 'позже', '1 место', '2 места', '3 места', 'новичкам рады', 'без микрофона', 'стол полон'],
        bloc1="# Добро пожаловать в Carole Hotel\nЯ Салем, кот этого отеля. Я много сплю, но твоя комната готова. В этом уголке говорят по-русски.\n\n"
              "**Melchisedec** — карточная игра на четверых для ПК. Четыре зверя поднимаются в Рай, чтобы его разрушить. Один из них одержим и улыбается, как все. "
              "Ты собираешь колоду, бьёшь ангелов, покрытых глазами, голосуешь и обвиняешь не того.",
        bloc2="### С чего начать\nНайти троих игроков: {lfg}\nИграть вслух: {t1} {t2} {t3} {t4}\n-# Четыре стола, по четыре стула.[[ Все заняты? Зайди в {creer}: откроется новый стол, и ты сразу окажешься за ним.]]\n"
              "Поговорить без игры: {salon}\nПисать: {chat}",
        autres="### Говоришь ещё на одном языке?\nОткрой <id:customize> и отметь и его: рядом откроется его уголок, и столы найдутся в обоих. Менять можно когда угодно.",
        bloc3="### Нас часто спрашивают\n**Когда выйдет игра?** В первом квартале 2027 года, на ПК, в Steam.\n"
              "**Обязательно играть вчетвером?** Так лучше. Пустые стулья займут боты.\n"
              "**А голосовой чат?** В самой игре его нет: разговаривают здесь, за столом. Там всё и решается.\n"
              "**Не хватает каналов.** Открой <id:browse> и отметь весь свой уголок.\n"
              "**Нашлась ошибка.** Расскажи о ней в {bugs}, можно по-русски.",
        bloc4="-# Правила дома умещаются в семь строк: {regles}",
        lfg_titre='Как найти стол на четверых',
        lfg_texte="**1. Посмотри вокруг.** Может, в списке тебя уже ждёт стол.\n"
                  "**2. Если нет, открой свой.** Создай публикацию. В заголовке напиши время и сколько мест свободно: `Сегодня в 21:00 по Москве, нужны ещё двое`. Добавь метку.\n"
                  "**3. Вас четверо? Садитесь.** Займите свободный голосовой стол: {t1} {t2} {t3} {t4}. Стульев четыре, ни одним больше.[[ Все заняты? {creer} откроет новый. Он исчезнет, когда опустеет.]]\n"
                  "**4. Хост создаёт сетевую партию** и пишет код в чат стола. Остальные вставляют код в игре.\n"
                  "**5. Всё занято?** Поставь метку «стол полон».\n\n"
                  "🌐 Играешь и на другом языке? Отметь его в <id:customize>: его столы добавятся к твоим.\n"
                  "🔔 Чтобы узнавать о новых столах: нажми и удерживай этот канал (или правый клик), затем «Уведомления».\n"
                  "🎙️ Нет микрофона? Напиши об этом в заголовке. Будешь выглядеть подозрительно. Это нормально.\n"
                  "-# У всех должна быть одна и та же версия игры. Она указана в меню.",
        ouvre="Отметь русский и все остальные языки, на которых говоришь: каждый открывает свой уголок, чтобы общаться и играть вчетвером."),
    'zh': dict(
        drapeau='🇨🇳', nom='中文', categorie='🇨🇳 中文',
        choix='用中文聊天，找人凑齐四人桌。你会说的其他语言也请勾选。',
        accueil='📖・欢迎', chat='💬・闲聊', lfg='🃏・组队开桌', salon='🛋️ 休息室',
        tables=['🐀 老鼠桌', '🐸 蟾蜍桌', '🦉 猫头鹰桌', '🐍 蛇桌'], creer='➕ 创建新桌', table='🃏 $#号桌',
        sujet_accueil='中文角落：从这里开始。', sujet_chat='聊游戏，也聊别的。',
        sujet_lfg="一桌四个人。标题里写上时间和空位（“今晚9点，缺2人”）。至少选一个标签。凑齐四个人后，找一张语音桌坐下，再加上“已满”标签。",
        etiquettes=['现在开', '稍后开', '缺1人', '缺2人', '缺3人', '欢迎新手', '无麦', '已满'],
        bloc1="# 欢迎来到 Carole Hotel\n我是塞勒姆，这家酒店的猫。我很爱睡觉，但你的房间已经准备好了。这个角落说中文。\n\n"
              "**Melchisedec** 是一款四人卡牌游戏，在 PC 上玩。四只野兽登上天堂，要把它推翻。其中一只被附身了，却和大家一样微笑。"
              "你组建牌组，攻击满身是眼睛的天使，投票，然后怪错人。",
        bloc2="### 从哪里开始\n找三个玩家：{lfg}\n开麦玩：{t1} {t2} {t3} {t4}\n-# 四张桌子，每桌四把椅子。[[都坐满了？进入 {creer}：会开出一张新桌子，直接把你带过去。]]\n"
              "只聊天不玩：{salon}\n打字：{chat}",
        autres="### 你还会说别的语言吗？\n打开 <id:customize>，把它也勾上：它的角落会在旁边打开，两边的桌子你都能找到。随时可以改。",
        bloc3="### 常见问题\n**游戏什么时候发售？** 2027年第一季度，PC 平台，Steam 发售。\n"
              "**一定要四个人吗？** 最好是。空椅子由机器人来坐。\n"
              "**有语音吗？** 游戏本身没有语音：大家在这里的桌子上说话。一切都在那里决定。\n"
              "**我少了几个频道。** 打开 <id:browse>，勾选你的整个角落。\n"
              "**我发现了一个错误。** 在 {bugs} 告诉我们，写中文就行。",
        bloc4="-# 酒店守则只有七行：{regles}",
        lfg_titre='怎样凑齐一桌四个人',
        lfg_texte="**1. 先找找看。** 列表里可能已经有一桌在等你。\n"
                  "**2. 没有的话，自己开一桌。** 发一个帖子。标题写上时间和空位：`今晚9点，缺2人`。加上标签。\n"
                  "**3. 四个人到齐，就坐下。** 找一张空的语音桌：{t1} {t2} {t3} {t4}。四把椅子，一把也不多。[[都坐满了？{creer} 会开一张新桌，人走光就消失。]]\n"
                  "**4. 房主创建在线对局**，把代码发在这张桌子的聊天里。其他人在游戏里粘贴代码。\n"
                  "**5. 坐满了？** 加上“已满”标签。\n\n"
                  "🌐 也用别的语言玩？在 <id:customize> 里勾上它：那边的桌子也会加进你的列表。\n"
                  "🔔 想知道什么时候有人开桌：长按（或右键点击）这个频道，打开通知设置。\n"
                  "🎙️ 没有麦克风？写在标题里。你会看起来很可疑。这很正常。\n"
                  "-# 所有人的游戏版本必须相同。版本号写在菜单里。",
        ouvre="勾选中文，也勾选你会说的其他语言：每种语言都会打开自己的角落，可以聊天，也可以四人开桌。"),
}
# les emojis des huit étiquettes d'une table, dans l'ordre ci-dessus
ETIQUETTES_TABLE = ['⚡', '📅', '1️⃣', '2️⃣', '3️⃣', '🐣', '🔇', '🔒']

# ---------------------------------------------------------------- les règles, une page par langue
REGLES = {
    'fr': "## 🇫🇷 Les règles de la maison\n**1. On s’accuse dans le jeu, jamais en vrai.** Le mensonge reste à table. Insultes, harcèlement et haine : dehors.\n"
          "**2. On se moque des complots, pas des gens.** Ici, les reptiliens sont une blague. Pas de propagande, pas de guerre de politique ou de religion.\n"
          "**3. Rien de sexuel, de choquant ou d’illégal.** Pseudo et photo de profil compris.\n"
          "**4. Pas de pub, pas d’arnaque,** pas de messages privés non demandés.\n"
          "**5. Les surprises du jeu se cachent** entre deux barres : `||comme ceci||`.\n"
          "**6. Chaque coin a sa langue.** Dans les salons communs, toutes sont les bienvenues.\n"
          "**7. L’équipe tranche.** Un problème ? Appelle {mod}.",
    'en': "## 🇬🇧 House rules\n**1. We accuse in the game, never for real.** Lies stay at the table. Insults, harassment and hate: out.\n"
          "**2. We laugh at conspiracies, not at people.** Here, reptilians are a joke. No propaganda, no wars about politics or religion.\n"
          "**3. Nothing sexual, shocking or illegal.** Names and profile pictures included.\n"
          "**4. No ads, no scams,** no unsolicited private messages.\n"
          "**5. Hide the game’s surprises** between bars: `||like this||`.\n"
          "**6. Each corner has its language.** In the shared channels, all are welcome.\n"
          "**7. The team decides.** A problem? Call {mod}.",
    'es': "## 🇪🇸 Normas de la casa\n**1. Se acusa en el juego, nunca de verdad.** Las mentiras se quedan en la mesa. Insultos, acoso y odio: fuera.\n"
          "**2. Nos reímos de las conspiraciones, no de la gente.** Aquí los reptilianos son un chiste. Nada de propaganda ni de guerras de política o religión.\n"
          "**3. Nada sexual, desagradable o ilegal.** Nombre y foto de perfil incluidos.\n"
          "**4. Ni publicidad ni estafas,** ni mensajes privados que nadie ha pedido.\n"
          "**5. Las sorpresas del juego se esconden** entre barras: `||así||`.\n"
          "**6. Cada rincón tiene su idioma.** En los canales comunes, todos son bienvenidos.\n"
          "**7. El equipo decide.** ¿Un problema? Llama a {mod}.",
    'it': "## 🇮🇹 Regole della casa\n**1. Ci si accusa nel gioco, mai sul serio.** Le bugie restano al tavolo. Insulti, molestie e odio: fuori.\n"
          "**2. Si ride dei complotti, non delle persone.** Qui i rettiliani sono uno scherzo. Niente propaganda, niente guerre di politica o religione.\n"
          "**3. Niente di sessuale, scioccante o illegale.** Nome e foto del profilo compresi.\n"
          "**4. Niente pubblicità, niente truffe,** niente messaggi privati non richiesti.\n"
          "**5. Le sorprese del gioco si nascondono** tra due barre: `||così||`.\n"
          "**6. Ogni angolo ha la sua lingua.** Nei canali comuni sono tutte benvenute.\n"
          "**7. Decide lo staff.** Un problema? Chiama {mod}.",
    'de': "## 🇩🇪 Hausregeln\n**1. Beschuldigt wird im Spiel, nie in echt.** Lügen bleiben am Tisch. Beleidigungen, Belästigung und Hass: raus.\n"
          "**2. Wir lachen über Verschwörungen, nicht über Menschen.** Reptiloide sind hier ein Witz. Keine Propaganda, keine Kriege um Politik oder Religion.\n"
          "**3. Nichts Sexuelles, Schockierendes oder Illegales.** Das gilt auch für Namen und Profilbild.\n"
          "**4. Keine Werbung, kein Betrug,** keine ungebetenen Privatnachrichten.\n"
          "**5. Überraschungen aus dem Spiel versteckst du** zwischen Strichen: `||so||`.\n"
          "**6. Jede Ecke hat ihre Sprache.** In den gemeinsamen Kanälen sind alle willkommen.\n"
          "**7. Das Team entscheidet.** Ein Problem? Ruf {mod}.",
    'ru': "## 🇷🇺 Правила дома\n**1. Обвиняем в игре, а не всерьёз.** Ложь остаётся за столом. Оскорбления, травля и ненависть: за дверь.\n"
          "**2. Смеёмся над заговорами, а не над людьми.** Рептилоиды здесь шутка. Никакой пропаганды, никаких войн о политике и религии.\n"
          "**3. Ничего сексуального, шокирующего или незаконного.** Имя и аватар тоже считаются.\n"
          "**4. Без рекламы, без мошенничества,** без непрошеных личных сообщений.\n"
          "**5. Сюрпризы игры прячем** между чертами: `||вот так||`.\n"
          "**6. У каждого уголка свой язык.** В общих каналах рады всем.\n"
          "**7. Решает команда.** Проблема? Зови {mod}.",
    'zh': "## 🇨🇳 酒店守则\n**1. 只在游戏里互相指责，绝不当真。** 谎话留在桌上。辱骂、骚扰、仇恨言论：请出去。\n"
          "**2. 我们嘲笑阴谋论，不嘲笑人。** 在这里，蜥蜴人只是个笑话。不要宣传，不要为政治或宗教吵架。\n"
          "**3. 禁止色情、惊吓或违法内容。** 昵称和头像也算。\n"
          "**4. 不打广告，不诈骗，** 不乱发私信。\n"
          "**5. 游戏里的惊喜请藏起来，** 用两条竖线：`||像这样||`。\n"
          "**6. 每个角落有自己的语言。** 公共频道里，什么语言都欢迎。\n"
          "**7. 一切由管理团队决定。** 有问题？叫 {mod}。",
}
REGLES_INDEX = "### 📜 Your language · Ta langue · Tu idioma · La tua lingua · Deine Sprache · Твой язык · 你的语言"
REGLES_PIED = "-# Discord’s own rules apply here too: [Terms](https://discord.com/terms) · [Community Guidelines](https://discord.com/guidelines)"

# ---------------------------------------------------------------- la page d'accueil, commune
ACCUEIL_1 = ("# Welcome to the Carole Hotel\n**Four climb to Heaven. One of them is lying.**\n"
             "Melchisedec is a card game for four, with a traitor at the table. Four beasts climb to Heaven to tear it down. One of them is possessed, and smiles like the others.")
ACCUEIL_2 = ("### 1. Pick your languages, one or several: <id:customize>\n" + '\n'.join(COINS[l]['drapeau'] + ' ' + COINS[l]['ouvre'] for l in LANGUES)
             + "\n-# Already here? It works at any time: <id:customize>, at the top of the channel list. · Déjà là ? C’est au même endroit, quand tu veux.")
ACCUEIL_3 = ("### 2. Look around\n{annonces} the big news\n{coulisses} the game, before everyone else\n{bonjour} in any language\n{strategie} {theories} {creations} {divers} the rest of the hotel\n"
             "{bugs} {idees} {aide} write in your language, we read all seven")
ACCUEIL_4 = "### 3. The essentials\n🗓️ First quarter of 2027\n💻 PC, on Steam\n👥 Four players. Bots take the empty chairs.\n🔊 No voice chat in the game: you talk here, at the voice tables."
# Les boutons sous la page d'accueil : (nom, adresse, image). Vide tant que les pages ne sont pas ouvertes et que Loïc n'a pas dit oui pour les montrer.
LIENS = []
ACCUEIL_5 = "-# The house rules, in seven languages: {regles}"

ANNONCE = '\n'.join([
    "🇬🇧 **The hotel is open.** This is the official Discord of Melchisedec. The game comes out in the first quarter of 2027, on PC. The big news will be posted here.",
    "🇫🇷 **L’hôtel est ouvert.** Voici le Discord officiel de Melchisedec. Le jeu sort au premier trimestre 2027, sur PC. Les grandes nouvelles seront affichées ici.",
    "🇪🇸 **El hotel está abierto.** Este es el Discord oficial de Melchisedec. El juego sale en el primer trimestre de 2027, en PC. Las grandes noticias se publicarán aquí.",
    "🇮🇹 **L’hotel è aperto.** Questo è il Discord ufficiale di Melchisedec. Il gioco esce nel primo trimestre del 2027, su PC. Le grandi novità saranno pubblicate qui.",
    "🇩🇪 **Das Hotel ist offen.** Das ist der offizielle Discord von Melchisedec. Das Spiel erscheint im ersten Quartal 2027 auf dem PC. Die großen Neuigkeiten stehen hier.",
    "🇷🇺 **Отель открыт.** Это официальный Discord игры Melchisedec. Игра выйдет в первом квартале 2027 года на ПК. Главные новости будут здесь.",
    "🇨🇳 **酒店开门了。** 这里是 Melchisedec 的官方 Discord。游戏将于2027年第一季度在 PC 上发售。重要消息都会发布在这里。"])
NOTES = "🛠️ Every new version of the game will leave its notes here. For now, the angels are ahead."
# Un tas = des images (fichier, ce qu'on y voit pour qui ne voit pas), puis la légende. Les gifs sont dans discord/gifs, les captures dans steam/captures.
# On ajoute à la fin : le dernier tas est celui qu'on voit en ouvrant le salon.
COULISSES = [
    ([('combats.gif', 'Four beasts fighting angels with cards')], "**Fight together.** Everyone plays at the same time, and your cards set up theirs. The numbers become indecent. That is the point."),
    ([('traitre.gif', 'A fight that suddenly goes wrong for the players')], "**Betray quietly.** In secret, the possessed ruins everything. Everybody sees the disaster. Nobody knows who wanted it. Everybody has a theory."),
    ([('tribunal.gif', 'The four beasts at the trial, and the vote')], "**Vote, and regret.** At the end of each floor, the trial votes. Condemn an innocent, and Melchisedec is the one who thanks you."),
    ([('deck.gif', 'Choosing a card, upgrading a card, then the slot machine')], "**A deck without limits.** Cards to upgrade, relics, vials, a merchant cat, and a slot machine that bites."),
    ([('paradis.gif', 'Endless yellow corridors, a red pill and a blue pill, a reptilian gala, a loch, a flying saucer')], "**A very deranged Heaven.** Corridors that do not end, two pills, a gala where nobody is a reptile, and something hovering above the cows."),
    ([('mini-jeux.gif', 'A tricycle in a hotel corridor, cardboard cactuses, a pope on television, a cube, a forest, a bathroom')], "**Mini-games where nobody sees everything.** Each of you holds one piece of the truth. Ask yourselves why one of you keeps giving such bad advice."),
    ([('01_combat_soucoupe.jpg', 'A fight: a flying saucer hits an angel'), ('02_le_possede_revele.jpg', 'The Owl, unmasked, shoots lasers from its eyes'),
      ('07_la_main_de_dieu.jpg', 'A fight against the Hand of God'), ('10_l_oeil_qui_frappe.jpg', 'An eye opens on the Snake, who takes double damage')],
     "**Straight from the game.** A saucer that takes sides, an Owl who stopped pretending, the Hand of God, and an eye that opens on the wrong friend.\n-# These pictures are in French. The game speaks seven languages."),
    ([('boss.gif', 'The Toad turns into a demon, then into Melchisedec, and fights the three others')], "**Your best friend is the final boss.** In the last fight, the possessed takes Melchisedec’s place and plays against their former friends. One against three."),
    ([('08_le_carole_hotel.jpg', 'The lobby of the Carole Hotel, a mole and a black cat at the desk'), ('09_la_fete_foraine_du_diable.jpg', 'The Devil and the stands of his funfair'),
      ('06_le_tir_aux_yeux.jpg', 'A shooting gallery where the targets are eyes'), ('04_le_gala_des_reptiliens.jpg', 'A lizard in a dinner jacket holds a thermometer')],
     "**Places you will visit.** The Carole Hotel, the Devil’s Funfair, the shooting gallery, the Reptilian Gala. Breakfast is not included."),
    ([('livre.gif', 'A blue book with an eye opens on the menu of the game')], "**The menu is a Book.** Click on the eye to open it. It was already looking at you."),
    ([('bazar.gif', 'The lobby of the hotel, then the shop of the cat')], "**Salem’s Bazaar.** Everything has a price. The cat already knows yours."),
    ([('foire.gif', 'The funfair, then a rifle shooting at eyes that open')], "**The eye shooting gallery.** The last player cried. Do better."),
    ([('statue.gif', 'A stone angel comes closer in a hotel corridor each time the eyes close')], "**Do not all blink at once.** Two corridors, four players, and something that only moves when nobody is looking."),
    ([('oeil.gif', 'A big red eye chooses one of four pairs of eyes')], "**Four climb to Heaven. One of them is lying.**"),
    ([('toi.gif', 'The big red eye chooses, then looks at you')], "**This time, it might be you.**"),
]

# ---------------------------------------------------------------- les premiers mots de Salem dans les salons communs
BONJOUR = "👋 Say hello, in any language. Tell us your favourite beast, and who you already suspect."
STRATEGIE = "🧠 First question. The fight goes wrong and everybody has a theory. Who do you accuse first: the Rat who got rich, the Toad who came too late, the Owl who says nothing, or the Snake who burned the wrong angel?"
THEORIES = "🕯️ Only beasts are left, and nobody at the hotel wants to talk about the humans. Where did they go? Write your theory here, and hide the big secrets between ||bars||."
CREATIONS = "🎨 Drawings, memes, clips, tinfoil hats: pin them to this wall."
DIVERS = "🎲 Everything else. The cat does not judge. The angels do."
AIDE = '\n'.join(["🛟 A problem with the game or with this server? Explain it here, in your language. Say which version you have (it is written in the game’s menu) and what you already tried.",
                  "🇫🇷 Un souci avec le jeu ou avec ce serveur ? Raconte-le ici, dans ta langue. Dis quelle version tu as (elle est écrite dans le menu) et ce que tu as déjà essayé."])
SUJETS = dict(accueil='Start here: pick your language, find your way around.', regles='Seven rules, seven languages.', annonces='The big news about Melchisedec.',
              notes='What changes in the game, version by version.', coulisses='The game, before everyone else.', bonjour='Say hello, in any language.',
              strategie='Decks, synergies, betrayals. How to win, and how to make sure they lose.', theories='The lore, the angels, the missing humans. Hide the big secrets between ||bars||.',
              creations='Fan art, memes, clips, streams.', divers='Everything that is not the game.', aide='Trouble installing, launching or joining? Ask here, in your language.')

BUGS = '\n'.join([
    "🇬🇧 One post per bug. What were you doing, what happened, which hero, which version (it is written in the menu)? A screenshot or a video helps a lot. Write in your language.",
    "🇫🇷 Un post par bug. Que faisais-tu, que s’est-il passé, quel héros, quelle version (elle est écrite dans le menu) ? Une capture ou une vidéo aide beaucoup. Écris dans ta langue.",
    "🇪🇸 Una publicación por error. ¿Qué hacías, qué pasó, qué héroe, qué versión (está escrita en el menú)? Una captura o un vídeo ayuda mucho. Escribe en tu idioma.",
    "🇮🇹 Un post per ogni bug. Che cosa facevi, che cosa è successo, quale eroe, quale versione (è scritta nel menu)? Uno screenshot o un video aiuta molto. Scrivi nella tua lingua.",
    "🇩🇪 Ein Post pro Bug. Was hast du gemacht, was ist passiert, welcher Held, welche Version (sie steht im Menü)? Ein Screenshot oder Video hilft sehr. Schreib in deiner Sprache.",
    "🇷🇺 Одна публикация на одну ошибку. Что происходило, что пошло не так, какой герой, какая версия (она указана в меню)? Скриншот или видео очень помогут. Пиши на своём языке.",
    "🇨🇳 一个帖子只写一个错误。当时在做什么，发生了什么，用的哪个英雄，哪个版本（写在菜单里）？有截图或视频更好。用你的语言写就行。"])
IDEES = '\n'.join([
    "🇬🇧 One post per idea. Look first: if someone already had it, vote with 👍 instead of writing it twice. A card, a beast, an angel, a cruel trick: we read everything, we won’t do everything.",
    "🇫🇷 Un post par idée. Regarde d’abord : si quelqu’un l’a déjà eue, vote avec 👍 plutôt que de l’écrire deux fois. Une carte, une bête, un ange, un sale coup : on lit tout, on ne fera pas tout.",
    "🇪🇸 Una publicación por idea. Mira primero: si alguien ya la tuvo, vota con 👍 en vez de escribirla dos veces. Una carta, una bestia, un ángel, una jugarreta: lo leemos todo, no lo haremos todo.",
    "🇮🇹 Un post per ogni idea. Guarda prima: se qualcuno l’ha già avuta, vota con 👍 invece di scriverla due volte. Una carta, una bestia, un angelo, un tiro mancino: leggiamo tutto, non faremo tutto.",
    "🇩🇪 Ein Post pro Idee. Schau zuerst: Hatte sie schon jemand, stimm mit 👍 ab, statt sie zweimal zu schreiben. Eine Karte, ein Tier, ein Engel, eine Gemeinheit: Wir lesen alles, wir machen nicht alles.",
    "🇷🇺 Одна публикация на одну идею. Сначала посмотри: если она уже была, поставь 👍, а не пиши дважды. Карта, зверь, ангел, подлянка: читаем всё, сделаем не всё.",
    "🇨🇳 一个帖子只写一个点子。先看看：如果有人提过，就点 👍，不用再写一遍。一张牌、一只野兽、一个天使、一个阴招：我们都会看，但不一定都会做。"])
BUGS_TITRE, IDEES_TITRE = 'Read me first · À lire d’abord', 'Read me first · À lire d’abord'
BUGS_ETIQUETTES = [('crash', '💥', False), ('blocked', '🧱', False), ('display', '👁️', False), ('sound', '🔊', False), ('online', '🌐', False), ('card or rule', '🃏', False),
                   ('translation', '🗣️', False), ('fixed', '✅', True), ('looking into it', '🔧', True), ('duplicate', '♻️', True)]
IDEES_ETIQUETTES = [('cards', '🃏', False), ('heroes', '🐀', False), ('angels', '👼', False), ('events', '🎪', False), ('interface', '🖥️', False), ('traitor', '🎭', False),
                    ('languages', '🗣️', False), ('planned', '📌', True), ('done', '✅', True), ('not planned', '🚫', True)]

# ---------------------------------------------------------------- les questions posées à l'arrivée
QUESTIONS = dict(
    langue="Which languages do you speak? Tick them all. · Quelles langues parles-tu ? Coche-les toutes.",
    bete="Which beast are you? · Quelle bête es-tu ?",
    reveil="When should Salem wake you up? · Quand Salem doit-il te réveiller ?")
BETES = [('rat', 'The Rat', 'Jester. Steals, gambles, chains the blows.'), ('toad', 'The Toad', 'Warrior. A crown, some armour, and a sword far too big.'),
         ('owl', 'The Owl', 'Priest. Hears confessions, claws from the shadows.'), ('snake', 'The Snake', 'Magician. Starts the fire, keeps strange pets.'),
         ('suspect', 'I’d rather not say', 'Noted. That is exactly what the possessed would say.')]
REVEILS = [('news', '📣', 'News', 'The release date, the videos, the big announcements'), ('playtests', '🧪', 'Playtests', 'When we need players to try something'),
           ('soirees', '🎉', 'Game nights', 'When everybody plays on the same evening')]

# ---------------------------------------------------------------- l'équipe et les testeurs
DESCRIPTION = 'Four climb to Heaven. One of them is lying. A card game for 4 with a traitor. FR EN ES IT DE RU ZH'
SALEM = 'The cat of the Carole Hotel. He runs the Discord of Melchisedec, and sleeps the rest of the time. He never answers.'
BETA_VERSIONS = "🧪 Les versions d’essai arrivent ici. Ce que tu vois dans ces salons reste entre testeurs.\n🇬🇧 Test versions land here. What you see in these channels stays between testers."
BETA_AVIS = ("Un post par retour : ce que tu as aimé, ce qui t’a ennuyé, ce que tu n’as pas compris. Écris le numéro de version (il est dans le menu).\n"
             "🇬🇧 One post per piece of feedback: what you liked, what bored you, what you did not understand. Give the version number (it is in the menu).")
BETA_ETIQUETTES = [('bug', '🐛'), ('équilibre · balance', '⚖️'), ('pas clair · unclear', '❓'), ('bien · good', '❤️'), ('idée · idea', '💡')]
EQUIPE_1 = ("# Mode d’emploi du serveur\nIl n’y a que l’équipe ici. Garde ce message, il est épinglé.\n"
            "### Annoncer quelque chose\nÉcris dans {annonces}, puis appuie sur « Publier » sous ton message : les serveurs qui te suivent le reçoivent aussi. "
            "Pour prévenir les gens qui l’ont demandé, commence par {news}. Pour une partie d’essai, {playtests}. Pour une soirée, {soirees}.\n"
            "Plus simple : envoie ton texte en français à Claude, il le traduit dans les sept langues et le fait poster par Salem.\n"
            "### Faire entrer du monde\nLien pour tout le monde, il ne s’éteint jamais : {invitation}\nLien pour tes testeurs, il ouvre aussi le coin {beta_versions} : {invitation_beta}\n"
            "-# Le second est à donner en privé, un ami à la fois.")
EQUIPE_2 = ("### Avoir de l’aide\nClic droit sur un membre, puis Rôles : {mod} lui permet d’effacer un message, de faire taire ou d’exclure. Une personne de confiance par langue, c’est l’idéal.\n"
            "### Suivre les bugs et les idées\nOuvre un post dans {bugs} ou {idees} et change son étiquette : « fixed », « planned », « done »…\n"
            "### Ce que Salem surveille tout seul\nLes insultes racistes ou sexuelles, le spam, les liens d’invitation vers d’autres serveurs et les fausses offres de Nitro. Ce qu’il bloque s’affiche dans {journal}.\n"
            "[[### Les tables en plus\nEntrer dans {creer_fr} ouvre une table de quatre, qui s’efface quand elle est vide ; pareil dans chaque langue. C’est le travail du bot Auto Voice Channels : gratuit sous 100 membres, offert un an au-delà, puis 18 $ par an. Si tu ne payes pas, rien n’est effacé, il s’arrête.\n]]"
            "### Quelqu’un parle plusieurs langues ?\nQu’il ouvre <id:customize>, tout en haut de la liste, et coche les autres. Ça marche à l’arrivée comme après.\n"
            "### Moins de salons dans ta liste\nEn haut de la liste, <id:browse> : décoche les langues que tu ne lis pas. Ça ne change rien pour les autres.\n"
            "### Voir le serveur comme un nouveau\nSur ordinateur : Paramètres du serveur, « Intégration », puis « Aperçu » en haut. Discord te montre les questions d’arrivée comme un nouveau joueur les voit.")
