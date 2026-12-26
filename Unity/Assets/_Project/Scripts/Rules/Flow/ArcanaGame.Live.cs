using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// Les réglages des événements en mini-jeux (les tests et le Sim les changent avant d'y entrer).
    public sealed class LiveRules
    {
        /// Share : la part des événements qui se jouent, en % (0 : jamais). Loïc, 25 décembre 2026 : « pour la prochaine bêta, je veux que la moitié des
        /// event joués par les joueurs soit interactif », « que ça tombe à 50 / 50 ». Jamais au tout premier pas de la partie (FirstStep), ni à moins
        /// de MinPlayers joueurs, ni deux fois le même dans une partie tant qu'il en reste d'autres.
        public int Share = 50, FirstStep = 2, MinPlayers = 3;
        // La Planche Ouija : le mot entier, une carte rare chacun ; les deux tiers, des pièces ; sinon l'esprit se venge.
        public int OuijaGold = 25, OuijaHurt = 6;
        // La Statue : loin toutes les deux, un coffre de reliques ; tenu jusqu'au bout, des pièces ; touché, des PV.
        public int StatueGold = 30, StatueHurt = 8;
        // La Garde de Nuit : une mascotte entrée au plus, la paie double et une fiole ; deux, la paie ; trois, le canapé est plein, et on dort par terre.
        public int GardeGold = 25, GardeHurt = 6;
        // La Cassette Maudite : quatre bonnes réponses sur cinq, des cartes améliorées ; trois, des pièces ; sinon la voix rappelle.
        public int CassetteUpgrades = 2, CassetteGold = 25, CassetteHurt = 7;
        // L'Effet Mandela : trois salons sur trois, la double paie et une fiole ; deux, la paie ; sinon la tête tourne.
        public int MandelaGold = 25, MandelaHurt = 6;
        // Zone 51 : chacun touche ZoneGold par joueur arrivé ; toute la table, ou presque, ouvre aussi un coffre ; trop peu, les gardes tirent.
        public int ZoneGold = 10, ZoneHurt = 5;
        // La Radio des Nombres : le code entier ouvre la porte, et chacun oublie des cartes de départ ; cinq chiffres sur huit, des pièces ; sinon la voix récite vos noms.
        public int RadioForget = 2, RadioGold = 25, RadioHurt = 6;
        // Le Direct du Pape Reptilien : quatre preuves sur six, la double paie ; deux, la paie ; le plus rapide touche en plus le scoop ; sinon la foule se fâche.
        public int PapeGold = 30, PapeHurt = 6;
        // La Chambre Rouge : tous les mots, le double de sa meilleure carte chacun ; la moitié, des pièces ; quatre doubles assis avant cela, des PV.
        public int ChambreGold = 25, ChambreHurt = 6;
        // Aux Frontières du Champ : la fausse vache photographiée assez de fois, une piste lue à toute la table et des pièces ; un peu moins, des pièces ; sinon des PV.
        public int ChampWin = 40, ChampGold = 25, ChampHurt = 6;
        // La Porte des Étables : toute l'adresse, une carte de la soucoupe chacun ; un peu plus de la moitié, des pièces ; sinon la porte est fermée de l'autre côté.
        public int EtablesGold = 25, EtablesHurt = 6;
        // Le Machin : trouvé deux fois, une carte de départ de chacun se change en carte rare ; une seule fois, des pièces ; jamais, il mord tout le monde.
        public int MachinGold = 25, MachinHurt = 6;
        // Seau : tout le monde libre, ou tous sauf un, chacun accroche sa meilleure carte à sa main (Marquée) ; la moitié des cadenas, des pièces ; sinon la colle s'arrache.
        public int SeauGold = 25, SeauHurt = 6;
        // Le Passager en Trop : Salem dans la navette, il s'endort sur la meilleure carte de chacun (Veilleuse) ; attrapé, puis perdu, des pièces ; jamais attrapé, des PV.
        public int PassagerGold = 25, PassagerHurt = 6;
        // Le Casse-Tête : trois salles passées, la table sort avec le plan (les cases à CubeSight pas se retournent pour tout le monde) et des pièces ; deux, des pièces ; sinon des PV.
        public int CubeSight = 2, CubeWin = 40, CubeGold = 25, CubeHurt = 6;
        // Au Coin du Bois : assez de film, la Maîtresse note une carte de chacun, et elle a la main lourde (mention « Lourde » : +3) ; la moitié, des pièces ; sinon des lignes à copier.
        public int BoisGold = 25, BoisHurt = 6;
        // La Chaîne Fantôme : toutes les chaînes libérées, les chaises suivent la table (ChaineFights combats, une par ange) ; la moitié, des pièces ; sinon on cherche la télécommande.
        public int ChaineFights = 3, ChaineHit = 12, ChaineGold = 25, ChaineHurt = 6;
        // Pas Très Brillant : dehors, la table arrive sans bruit au prochain combat (les anges passent leur premier tour) ; la moitié des couloirs, des pièces ; sinon la soupe est brûlante.
        public int TricycleFights = 1, TricycleGold = 25, TricycleHurt = 6;
        // Le Trésor du Borgne : toute la carte, la case du Trésor se marque pour toute la table, et des pièces ; un peu plus de la moitié, la case seulement ; sinon des PV.
        // Un trésor est l'un des rares endroits où l'on se soigne : ce mini-jeu a donc BorgneTickets chances au tirage quand les autres en ont une, et un événement
        // à lire sur TresorOdds reste la Carte au trésor d'avant, tant que la table n'a pas joué le Borgne dans cette partie.
        public int BorgneWin = 40, BorgneHurt = 6, BorgneTickets = 3, TresorOdds = 5;
        // Midsommeil : le dernier debout porte la couronne du Sacre (ArcanaGame.Map.cs) ; le premier endormi finit dans le costume de l'ours, avec un cachet.
        public int SacreBear = 20;
        // MAnon : sept ordres sur dix réussis, des moutons suivent la table (ManonFights combats, le premier coup reçu par chacun est pour eux) ; la moitié, des pièces ; sinon le troupeau charge.
        public int ManonFights = 3, ManonGold = 25, ManonHurt = 6;
    }

    /// Ce que la vue d'un joueur dit du mini-jeu (FlowView.live). La scène elle-même (LiveV) arrive à part, plusieurs fois par seconde.
    [Serializable]
    public sealed class LiveInfoV
    {
        public bool on;
        public string id = "";
        public int serial;                 // monte à chaque mini-jeu : l'écran repart de zéro quand il change
        public int stage;                  // 0 : la consigne, chacun dit « prêt » ; 1 : on joue
        public string title = "", rule = "", hand = "";   // le nom, la règle, et ce que fait la souris
        public string whisper = "";        // ce que Melchisédech souffle au possédé, à lui seul
        public string prize = "";          // ce qu'on gagne en réussissant
        public bool ready;
        public List<bool> readys = new List<bool>();
    }

    /// Les événements en mini-jeux, dans le déroulé (LiveGame.cs pour les jeux eux-mêmes ; notice Docs/MINI_JEUX.md).
    /// La consigne d'abord : quand tout le monde est prêt, le jeu part. Chez l'hôte (LiveHeld), il tourne en temps réel et son résultat arrive par
    /// LiveEnd, qui n'est pas une intention : aucun joueur ne peut l'envoyer. Sans hôte (essais, simulateur), des robots le jouent d'un coup.
    public sealed partial class ArcanaGame
    {
        public readonly LiveRules LiveK = new LiveRules();
        /// Vrai : quelqu'un fait tourner le mini-jeu en temps réel et donnera le résultat (LiveEnd).
        public bool LiveHeld;
        /// Le mini-jeu en cours (null : aucun, ou la consigne est encore à l'écran).
        public LiveGame LiveNow { get; private set; }
        public string LiveId { get; private set; } = "";
        /// Pour le Sim et les tests : chaque mini-jeu joué et son niveau (2 réussi, 1 à moitié, 0 raté).
        public readonly List<KeyValuePair<string, int>> LivePlayed = new List<KeyValuePair<string, int>>();
        private bool[] _liveReady = new bool[0];
        private int _liveSerial;

        /// Ce que dit la consigne d'un mini-jeu : son nom, sa règle, ce que fait la souris, le souffle au possédé.
        private sealed class LiveText { public string Title, Rule, Hand, Whisper; }
        private static readonly Dictionary<string, LiveText> LiveTexts = new Dictionary<string, LiveText>
        {
            { "ouija", new LiveText { Title = "La Planche Ouija",
                Rule = "Écrivez le mot de l'esprit, lettre après lettre.",
                Hand = "Tire la goutte vers la bonne lettre, avec les autres.",
                Whisper = "Toi, tu connais tout le mot. Tire doucement de travers : personne ne sent quel doigt triche." } },
            { "statue", new LiveText { Title = "La Statue",
                Rule = "Ne quittez jamais les deux statues des yeux.",
                Hand = "Garde le clic pour ouvrir les yeux, à gauche ou à droite.",
                Whisper = "Dis que tu regardes, et garde les yeux fermés. Personne ne voit les tiens." } },
            { "garde", new LiveText { Title = "La Garde de Nuit",
                Rule = "Ne laissez entrer aucune mascotte : chacun surveille la porte d'un autre.",
                Hand = "Une mascotte sur ta télé ? Clique la télé pour prévenir. Ça sonne ? Clique ta porte pour la fermer.",
                Whisper = "Ne dis rien, ou préviens pour rien : sa porte se coince. Mais on saura toujours qui surveillait." } },
            { "cassette", new LiveText { Title = "La Cassette Maudite",
                Rule = "Regardez bien la bande, puis répondez aux questions.",
                Hand = "Clique la réponse : la plus choisie compte.",
                Whisper = "Ta bande est la vraie, toujours. Raconte-leur un autre film." } },
            { "mandela", new LiveText { Title = "L'Effet Mandela",
                Rule = "Retenez ce salon, puis trouvez l'objet qui a changé.",
                Hand = "Clique l'objet qui a changé : le plus choisi compte.",
                Whisper = "Je te dirai le vrai objet. Défends plutôt le faux souvenir d'un autre." } },
            { "zone51", new LiveText { Title = "Zone 51",
                Rule = "Courez au hangar, mais jamais dans la lumière.",
                Hand = "Garde le clic pour courir, lâche-le pour te cacher.",
                Whisper = "Quand tu as les jumelles, tais-toi. Et crie « Stop ! » quand il n'y a rien." } },
            { "radio", new LiveText { Title = "La Radio des Nombres",
                Rule = "La poupée dit un nombre : il faut pile ce nombre de pattes sur le bouton.",
                Hand = "Garde le clic enfoncé pour poser ta patte. Relâche si vous êtes trop.",
                Whisper = "Pose ou retire ta patte au dernier moment. Personne ne voit à qui elles sont." } },
            { "pape", new LiveText { Title = "Le Direct du Pape Reptilien",
                Rule = "Prenez le Pape en photo quand ses écailles se voient.",
                Hand = "Des écailles sur ton écran : clique. Un autre en voit : clique aussi, si tu le crois.",
                Whisper = "Clique quand il n'y a pas d'écailles : s'ils te croient, c'est un scandale. Une mouche fait une bonne excuse." } },
            { "chambre", new LiveText { Title = "La Chambre Rouge",
                Rule = "Un mot s'écrit à l'envers : touchez tous le bon objet.",
                Hand = "Clique l'objet du mot. Attention : ta patte aussi va à l'envers !",
                Whisper = "Toi, ta patte va droit. Si l'un d'eux se trompe, trompe-toi aussi : à deux erreurs, le mot est perdu." } },
            { "champ", new LiveText { Title = "Aux Frontières du Champ",
                Rule = "Une de ces vaches est fausse : photographiez-la tous ensemble.",
                Hand = "Une vache se met debout, ou boit du thé : clique-la.",
                Whisper = "Toi, tu sais laquelle est fausse. Montre-en une autre, et jure que tu l'as vue debout." } },
            { "etables", new LiveText { Title = "La Porte des Étables",
                Rule = "L'un de vous dessine le signe, les autres le trouvent.",
                Hand = "Tu as la tablette : garde le clic, et dessine dans l'eau. Sinon, clique le même signe sur l'anneau.",
                Whisper = "Toi, tu vois toujours la tablette. Dessine de travers, ou clique le signe qui lui ressemble." } },
            { "machin", new LiveText { Title = "Le Machin",
                Rule = "L'un de vous voit un autre objet que les autres : trouvez qui.",
                Hand = "Clique une phrase vraie pour ton objet. Puis clique le sang de celui qui voit autre chose.",
                Whisper = "Toi, tu sais qui c'est. Fais piquer quelqu'un d'autre. Mais à la fin, une phrase fausse se voit." } },
            { "seau", new LiveText { Title = "Seau",
                Rule = "Trouvez les clés avant que les seaux se renversent.",
                Hand = "Clique un objet pour le jeter, une clé pour libérer un ami.",
                Whisper = "Garde leurs clés : clique tout, sauf elles. Mais à la fin, on verra dans quelles baignoires elles étaient." } },
            { "passager", new LiveText { Title = "Le Passager en Trop",
                Rule = "Attrapez Salem le chat et ramenez-le à la navette.",
                Hand = "Clique où tu veux aller.",
                Whisper = "La chose ne te serrera jamais, toi. Fais semblant de courir, et laisse filer Salem." } },
            { "cube", new LiveText { Title = "Le Casse-Tête",
                Rule = "Trouvez ensemble la seule porte qui n'est pas piégée.",
                Hand = "Une porte te regarde ? C'est un piège : clique-la. Puis clique la porte sans croix : c'est la sortie.",
                Whisper = "Toi, tu connais la bonne porte. Mets ta croix dessus : tu diras que tu as mal vu." } },
            { "bois", new LiveText { Title = "Au Coin du Bois",
                Rule = "Filmez la Maîtresse : seule la caméra la voit.",
                Hand = "Tu as la caméra ? Garde la Maîtresse dans le cadre. On crie ton nom ? Elle est derrière toi : clique !",
                Whisper = "Toi, tu la vois toujours. Filme à côté, ou crie le mauvais nom. Au coin, personne ne te soupçonne." } },
            { "chaine", new LiveText { Title = "La Chaîne Fantôme",
                Rule = "Un fantôme se cache dans la neige : posez toutes vos pattes dessus.",
                Hand = "Bouge ta patte doucement : les étincelles lui font peur.",
                Whisper = "Toi, tu le vois partout. Arrive trop vite, comme par accident : il se sauvera." } },
            { "tricycle", new LiveText { Title = "Pas Très Brillant",
                Rule = "Fuyez la soupe : chacun tient une commande du tricycle.",
                Hand = "Clique pour utiliser ta commande : elle change à chaque virage.",
                Whisper = "Toi, tourne au mauvais moment, ou pédale mollement : on ne voit jamais qui tient quoi." } },
            { "borgne", new LiveText { Title = "Le Trésor du Borgne",
                Rule = "Trouvez l'autre moitié du dessin : l'un de vous l'a en main.",
                Hand = "Elle est chez un ami : clique-la pour la lui montrer. On te montre une des tiennes : clique-la, si tu le crois.",
                Whisper = "Toi, tu vois aussi les tiennes. Montre une moitié qui ressemble : tu diras que tu as mal vu." } },
            { "sacre", new LiveText { Title = "Midsommeil",
                Rule = "Sautez quand la guirlande passe : le dernier debout porte la couronne.",
                Hand = "Clique pour sauter. Clic droit sur un danseur : il saute malgré lui.",
                Whisper = "Toi, tu tires les rubans deux fois plus souvent. Fais tomber celui qui a le plus besoin de la couronne." } },
            { "manon", new LiveText { Title = "MAnon",
                Rule = "Obéis à M, jamais à W.",
                Hand = "Clique quand l'enseigne montre un M. Ne touche à rien quand elle montre un W.",
                Whisper = "M, c'est moi. Clique sur la corde quand tu veux : l'enseigne se retourne. Trois fois, pas plus." } }
        };

        /// Ceux qui ont leur propre musique (« mini_ » et l'id) ; les autres gardent celle des zones secrètes.
        private static readonly string[] LiveMusic = { "chambre", "champ", "etables", "machin", "seau", "passager", "cube", "bois", "chaine", "tricycle", "borgne", "sacre", "manon" };
        public static string LiveTitle(string id) => LiveTexts[id].Title;
        private string LivePrize(string id)
        {
            switch (id)
            {
                case "ouija": return "Une carte rare chacun.";
                case "statue": return "Un coffre de reliques.";
                case "garde": return LiveK.GardeGold * 2 + " pièces et une fiole chacun.";
                case "cassette": return LiveK.CassetteUpgrades + " cartes améliorées chacun.";
                case "mandela": return LiveK.MandelaGold * 2 + " pièces et une fiole chacun.";
                case "radio": return LiveK.RadioForget + " cartes de départ oubliées chacun.";
                case "pape": return LiveK.PapeGold * 2 + " pièces chacun.";
                case "chambre": return "Chacun reçoit le double de sa meilleure carte.";
                case "champ": return "Une piste pour toute la table, et " + LiveK.ChampWin + " pièces chacun.";
                case "etables": return "Une carte venue d'ailleurs, chacun.";
                case "machin": return "Une carte de départ de chacun devient une carte rare.";
                case "seau": return "La meilleure carte de chacun commence en main.";
                case "passager": return "Une carte de chacun ne quitte plus sa main.";
                case "cube": return "Le plan des alentours, et " + LiveK.CubeWin + " pièces chacun.";
                case "bois": return "Une carte de chacun : +3 dégâts ou Armure.";
                case "chaine": return "Une chaise sur chaque ange, pendant " + LiveK.ChaineFights + " combats.";
                case "tricycle": return "Les anges passent un tour au prochain combat.";
                case "borgne": return "La case du Trésor, et " + LiveK.BorgneWin + " pièces chacun.";
                case "sacre": return "La couronne : +" + SacreMaxHp + " PV max et un soin complet.";
                case "manon": return "Pendant " + LiveK.ManonFights + " combats, un mouton prend ton premier coup.";
                default: return LiveK.ZoneGold + " pièces par joueur arrivé, et un coffre.";
            }
        }

        /// Les événements de la partie, comptés à mesure : ceux qui se jouent (les mini-jeux, les Backrooms) et ceux où l'on choisit, ou qu'on lit (les
        /// événements votés, les lieux à vote, la prison, le Péage, la Carte au trésor). Combats, pièges, coffres, hôtels et tribunaux n'en sont pas.
        public int EventsPlayed { get; private set; }
        public int EventsChosen { get; private set; }

        private bool LiveOn => Opt.Live && N >= LiveK.MinPlayers && LiveK.Share > 0;

        /// Ce mystère se joue-t-il ? Le côté en retard passe ; à égalité, pile ou face. À tout moment de la partie, un événement sur deux se joue, même
        /// quand la table vient de croiser des lieux qui ne sont que des choix. Un tirage à part (graine, étage, pas) : le reste de la partie n'y touche pas.
        private bool MysteryPlays()
        {
            if (!LiveOn || Grid.TotalSteps < LiveK.FirstStep) return false;
            int late = EventsChosen * LiveK.Share - EventsPlayed * (100 - LiveK.Share);
            return late != 0 ? late > 0 : LiveDice(11).Next(100) < LiveK.Share;
        }

        private Rng LiveDice(ulong salt) => new Rng(_seed * 1237UL + (ulong)Grid.Floor * 7717UL + (ulong)Grid.Steps * 131UL + salt);

        /// Le mini-jeu de ce mystère : jamais deux fois le même dans une partie, d'abord ceux que cette table n'a pas vus aux parties d'avant, et quand
        /// elle les a tous vus, un des OldestEvents vus il y a le plus longtemps (la mémoire de l'hôte va du plus ancien au plus récent).
        private void StartLiveDraw()
        {
            List<string> all = LiveGame.Ids.Where(id => Array.IndexOf(LiveGame.Drafts, id) < 0 && Array.IndexOf(LiveGame.Placed, id) < 0 && (id != "borgne" || Grid.CanPlaceTresor)).ToList();
            List<string> pool = all.Where(id => LivePlayed.All(k => k.Key != id)).ToList();
            if (pool.Count == 0) pool = all;
            List<string> fresh = pool.Where(id => Fresh("mini_" + id)).ToList();
            pool = fresh.Count > 0 ? fresh : pool.OrderBy(id => Opt.RecentEvents.IndexOf("mini_" + id)).Take(OldestEvents).ToList();
            if (pool.Contains("borgne")) pool.AddRange(Enumerable.Repeat("borgne", LiveK.BorgneTickets - 1));
            StartLive(pool[LiveDice(17).Next(pool.Count)]);
        }

        /// Un événement à lire sur combien est la Carte au trésor (0 : aucun) : bien moins souvent quand elle peut aussi se jouer.
        private int TresorOdds => Grid.K.TresorOdds <= 0 ? 0 : !LiveOn ? Grid.K.TresorOdds : LivePlayed.Any(k => k.Key == "borgne") ? 0 : LiveK.TresorOdds;

        /// Pour les tests, les captures et l'essai direct (-minijeu ouija) : ouvre ce mini-jeu tout de suite, où que soit la table.
        public void ForceLive(string id) { if (Started && Phase != FlowPhase.Over && Phase != FlowPhase.Bag && Array.IndexOf(LiveGame.Ids, id) >= 0) StartLive(id); }

        private void StartLive(string id)
        {
            Phase = FlowPhase.Live;
            EventsPlayed++;
            LiveId = id; LiveNow = null; _liveSerial++;
            _liveReady = new bool[N];
            if (!_eventsShown.Contains("mini_" + id)) _eventsShown.Add("mini_" + id);
            Say("evenement", LiveTitle(id) + ".", 0, -1, "mini_" + id);
        }

        private bool LiveIntent(FlowIntent it)
        {
            if (it.Kind != IntentKind.LiveReady || LiveNow != null || _liveReady.Length != N || _liveReady[it.player]) return false;
            _liveReady[it.player] = true;
            if (_liveReady.Any(r => !r)) return true;
            LiveNow = LiveGame.Make(LiveId, N, Run.Possessed, _seed * 31UL + (ulong)_liveSerial * 2654435761UL, _liveSerial, Enumerable.Range(0, N).Select(NameOf));
            if (!LiveHeld) LiveEnd(LiveNow.PlayOut().Encode());
            return true;
        }

        /// Le résultat du mini-jeu, donné par l'hôte (ou rejoué par la sauvegarde). Rend faux si aucun mini-jeu n'est en cours.
        public bool LiveEnd(string code)
        {
            if (Phase != FlowPhase.Live || LiveNow == null) return false;
            LiveResult r = LiveResult.Decode(code);
            string id = LiveId;
            LiveNow = null; LiveId = ""; _liveReady = new bool[0];
            LivePlayed.Add(new KeyValuePair<string, int>(id, r.Level));
            var lines = new List<string>(); var tiles = new List<TileV>(); var changes = new List<DeckChangeV>();
            bool chest = false; int crowned = -1;
            if (id == "ouija") OuijaEnd(r, lines, tiles);
            else if (id == "statue") chest = StatueEnd(r, lines, tiles);
            else if (id == "cassette") CassetteEnd(r, lines, tiles, changes);
            else if (id == "mandela") MandelaEnd(r, lines, tiles);
            else if (id == "zone51") chest = ZoneEnd(r, lines, tiles);
            else if (id == "radio") RadioEnd(r, lines, tiles);
            else if (id == "pape") PapeEnd(r, lines, tiles);
            else if (id == "chambre") ChambreEnd(r, lines, tiles);
            else if (id == "champ") ChampEnd(r, lines, tiles);
            else if (id == "etables") EtablesEnd(r, lines, tiles);
            else if (id == "machin") MachinEnd(r, lines, tiles);
            else if (id == "seau") SeauEnd(r, lines, tiles);
            else if (id == "passager") PassagerEnd(r, lines, tiles);
            else if (id == "cube") CubeEnd(r, lines, tiles);
            else if (id == "bois") BoisEnd(r, lines, tiles);
            else if (id == "chaine") ChaineEnd(r, lines, tiles);
            else if (id == "tricycle") TricycleEnd(r, lines, tiles);
            else if (id == "borgne") BorgneEnd(r, lines, tiles);
            else if (id == "sacre") crowned = SacreEnd(r, lines, tiles, changes);
            else if (id == "manon") ManonEnd(r, lines, tiles);
            else GardeEnd(r, lines, tiles);
            Say("evenement", lines[0], 0, -1, r.Level == 2 ? "mini_gagne" : r.Level == 1 ? "mini_moitie" : "mini_rate");
            Notice(LiveTitle(id), lines);
            Tiles(tiles.ToArray());
            // les cartes améliorées se lisent ensuite, dans leur propre message (ArcanaGame.Changes.cs)
            if (changes.Count > 0) ChangesNotice(LiveTitle(id), "Voici les cartes améliorées.", changes);
            if (chest) { _treasureChest = true; if (StartTreasure()) return true; }
            if (crowned >= 0) { StartReward(false, 1, new List<int> { crowned }, false, true); return true; }   // la carte qu'il choisit, comme au vote
            GridOrMapResume();
            return true;
        }

        private void LivePay(int gold) { foreach (HeroLoadout l in Run.Party) l.Gold += gold; }
        private void LiveHurt(int n) { for (int i = 0; i < N; i++) Hurt(i, n); }

        private void OuijaEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string found = r.N + " lettre" + (r.N > 1 ? "s" : "") + " sur 6";
            if (r.Level == 2)
            {
                lines.Add("Le mot est complet. L'esprit tient parole : chacun reçoit une carte rare.");
                tiles.Add(PictureTile("mini_ouija_planche", "La planche", "Le mot est complet", "L'esprit tient parole."));
                for (int i = 0; i < N; i++)
                {
                    ArcanaCard d = FairCard(i, Rarity.Rare);
                    if (d == null) continue;
                    Run.Party[i].Deck.Add(new CardInst { Def = d });
                    lines.Add(NameOf(i) + " reçoit « " + d.Name + " ».");
                    tiles.Add(new TileV { kind = "carte", id = d.Id, player = i, tag = NameOf(i), big = d.Name, text = "Elle rejoint son jeu." });
                }
            }
            else if (r.Level == 1)
            {
                LivePay(LiveK.OuijaGold);
                lines.Add("L'esprit n'a dit que " + found + ". Il laisse " + LiveK.OuijaGold + " pièces à chacun.");
                tiles.Add(PictureTile("mini_ouija_planche", "La planche", found, "L'esprit est parti avant la fin."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.OuijaGold + " pièces", "Il les a oubliées sur la table."));
            }
            else
            {
                LiveHurt(LiveK.OuijaHurt);
                lines.Add("L'esprit se fâche : chacun perd " + LiveK.OuijaHurt + " PV.");
                tiles.Add(PictureTile("mini_ouija_planche", "La planche", found, "L'esprit se fâche."));
                tiles.Add(PictureTile("mini_ouija_bougie_0", "Pour chacun", "-" + LiveK.OuijaHurt + " PV", "La dernière bougie s'est éteinte."));
            }
            // ce que la planche a senti : jamais un nom, et rien du tout quand personne n'a insisté
            if (r.M >= 4)
            {
                lines.Add("Un doigt a tiré à l'envers pendant " + r.M + " secondes.");
                tiles.Add(PictureTile("mini_ouija_goutte", "La goutte a senti", r.M + " secondes à l'envers", "Un doigt tirait contre les autres."));
            }
        }

        private bool StatueEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            if (r.Level == 2)
            {
                lines.Add("Les deux statues sont restées loin. Elles gardaient un coffre.");
                tiles.Add(PictureTile("mini_statue_0", "Les statues", "Elles sont restées loin", "Elles gardaient un coffre."));
                return true;
            }
            if (r.Level == 1)
            {
                LivePay(LiveK.StatueGold);
                lines.Add("Vous avez tenu, mais elles étaient tout près. Chacun ramasse " + LiveK.StatueGold + " pièces en fuyant.");
                tiles.Add(PictureTile("mini_statue_1", "Les statues", "Elles étaient tout près", "Vous avez tenu jusqu'au bout."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.StatueGold + " pièces", "Elles étaient tombées du socle."));
                return false;
            }
            LiveHurt(LiveK.StatueHurt);
            string side = r.M == 1 ? "de droite" : "de gauche";
            lines.Add("La statue " + side + " vous a touchés : chacun perd " + LiveK.StatueHurt + " PV.");
            tiles.Add(PictureTile("mini_statue_2", "Les statues", "Celle " + side, "Personne ne la regardait."));
            tiles.Add(PictureTile("mini_statue_main", "Pour chacun", "-" + LiveK.StatueHurt + " PV", "Sa main est froide."));
            return false;
        }

        private void GardeEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string mask = "mini_garde_masque_" + Math.Min(2, LiveGarde.LastOf(r.M));
            if (r.N == 0) { lines.Add("Six heures. Personne n'est entré."); tiles.Add(PictureTile(mask, "La nuit", "Personne n'est entré", "Les mascottes sont rentrées dormir.")); }
            else if (r.N == 1) { lines.Add("Six heures. Une seule mascotte est entrée, et elle dort sur le canapé."); tiles.Add(PictureTile(mask, "La nuit", "Une mascotte", "Elle dort déjà sur le canapé.")); }
            else if (r.N == 2) { lines.Add("Six heures. Deux mascottes sont entrées, et elles gardent la télécommande."); tiles.Add(PictureTile(mask, "La nuit", "Deux mascottes", "Elles se disputent la télécommande.")); }
            else { lines.Add("Trois mascottes sur le canapé : la garde s'arrête là."); tiles.Add(PictureTile(mask, "La nuit", "Trois mascottes", "Il n'y a plus de place sur le canapé.")); }
            if (r.Level == 0)
            {
                LiveHurt(LiveK.GardeHurt);
                lines.Add("Vous dormez par terre : chacun perd " + LiveK.GardeHurt + " PV.");
                tiles.Add(PictureTile("mini_garde_canape", "Pour chacun", "-" + LiveK.GardeHurt + " PV", "Vous dormez par terre."));
            }
            else
            {
                int gold = r.Level == 2 ? LiveK.GardeGold * 2 : LiveK.GardeGold;
                LivePay(gold);
                lines.Add("La Taupe paie la garde : " + gold + " pièces chacun.");
                tiles.Add(PictureTile("enveloppe_pieces_25", "La paie", gold + " pièces chacun", "La Taupe compte deux fois."));
            }
            if (r.Level == 2) LiveFioles(lines, tiles, "Trouvées dans la buanderie.");
            if (r.N > 0) GardeBlame(r, tiles);
        }

        /// Quand elles entrent : qui les avait sur sa télé sans rien dire à temps, et qui n'a pas fermé sa porte. Une étourderie, ou pas.
        private void GardeBlame(LiveResult r, List<TileV> tiles)
        {
            int[] all = Enumerable.Range(0, Math.Min(4, N)).ToArray();
            int eye = all.OrderByDescending(s => LiveGarde.MuteOf(r.M, s)).First(), door = all.OrderByDescending(s => LiveGarde.AjarOf(r.M, s)).First(), saw = LiveGarde.MuteOf(r.M, eye), open = LiveGarde.AjarOf(r.M, door);
            if (saw > 0) tiles.Add(PictureTile("mini_garde_tele", "Devant sa télé", NameOf(eye), saw == 1 ? "Une mascotte est passée sous ses yeux." : saw + " mascottes sont passées sous ses yeux."));
            if (open > 0) tiles.Add(PictureTile("mini_garde_sonnette_1", "Ça sonnait", NameOf(door), open == 1 ? "Sa porte est restée ouverte." : "Sa porte est restée ouverte, " + open + " fois."));
        }

        /// Une fiole au hasard pour chacun ; ceux qui ont les poches pleines n'en ont pas.
        private void LiveFioles(List<string> lines, List<TileV> tiles, string where)
        {
            int full = 0;
            for (int i = 0; i < N; i++)
            {
                Fiole f = Run.RandomFiole();
                if (f == null || !Run.AddFiole(i, f.Id)) { full++; continue; }
                lines.Add(NameOf(i) + " reçoit une fiole : " + f.Name + ".");
            }
            if (full < N) tiles.Add(PictureTile("manchot_fiole", "En prime", "Une fiole chacun", full > 0 ? "Sauf ceux qui ont les poches pleines." : where));
        }

        private void CassetteEnd(LiveResult r, List<string> lines, List<TileV> tiles, List<DeckChangeV> changes)
        {
            string good = r.N + (r.N > 1 ? " bonnes réponses" : " bonne réponse");
            if (r.Level == 2)
            {
                lines.Add("La voix raccroche, un peu vexée. Chacun améliore " + LiveK.CassetteUpgrades + " cartes.");
                tiles.Add(PictureTile("mini_cassette_bande", "La cassette", good, "La voix raccroche, un peu vexée."));
                for (int i = 0; i < N; i++) UpgradeSome(i, LiveK.CassetteUpgrades, changes);
                tiles.Add(PictureTile("mini_cassette_telephone", "Pour chacun", LiveK.CassetteUpgrades + " cartes améliorées", "Elle voulait juste parler à quelqu'un."));
                return;
            }
            if (r.Level == 1)
            {
                LivePay(LiveK.CassetteGold);
                lines.Add("La voix hésite, puis raccroche. Il y avait " + LiveK.CassetteGold + " pièces pour chacun dans la boîte.");
                tiles.Add(PictureTile("mini_cassette_bande", "La cassette", good, "La voix hésite, puis raccroche."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.CassetteGold + " pièces", "Elles étaient dans la boîte."));
                return;
            }
            LiveHurt(LiveK.CassetteHurt);
            lines.Add("« Il vous reste sept jours. » Chacun perd " + LiveK.CassetteHurt + " PV, et les jours commencent.");
            tiles.Add(PictureTile("mini_cassette_bande", "La cassette", good, "« Il vous reste sept jours. »"));
            tiles.Add(PictureTile("mini_cassette_telephone", "Pour chacun", "-" + LiveK.CassetteHurt + " PV", "Elle a votre numéro, maintenant."));
        }

        private void MandelaEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string found = r.N + (r.N > 1 ? " objets retrouvés" : " objet retrouvé");
            if (r.Level == 2)
            {
                LivePay(LiveK.MandelaGold * 2);
                lines.Add("Vos souvenirs sont les bons. Chacun reçoit " + LiveK.MandelaGold * 2 + " pièces.");
                tiles.Add(PictureTile("mini_mandela_portrait_1", "Le salon", found, "Il a toujours eu ce monocle."));
                tiles.Add(PictureTile("enveloppe_pieces_50", "Pour chacun", LiveK.MandelaGold * 2 + " pièces", "Vous vous souveniez de 40."));
                LiveFioles(lines, tiles, "Elles ont toujours été là.");
            }
            else if (r.Level == 1)
            {
                LivePay(LiveK.MandelaGold);
                lines.Add("Deux salons sur trois. Chacun reçoit " + LiveK.MandelaGold + " pièces.");
                tiles.Add(PictureTile("mini_mandela_portrait_0", "Le salon", found, "Il n'a jamais eu de monocle."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.MandelaGold + " pièces", "Vous vous souveniez de 50."));
            }
            else
            {
                LiveHurt(LiveK.MandelaHurt);
                lines.Add("Personne ne se souvient de la même chose : chacun perd " + LiveK.MandelaHurt + " PV.");
                tiles.Add(PictureTile("mini_mandela_portrait_0", "Le salon", found, "Il n'a jamais eu de monocle."));
                tiles.Add(PictureTile("mini_mandela_horloge_0", "Pour chacun", "-" + LiveK.MandelaHurt + " PV", "La tête vous tourne."));
            }
        }

        private bool ZoneEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string home = r.N == 0 ? "Personne n'est entré" : r.N == 1 ? "Un seul est entré" : r.N >= N ? "Vous êtes tous entrés" : r.N + " sont entrés";
            int gold = r.N * LiveK.ZoneGold;
            tiles.Add(PictureTile("mini_zone51_hangar", "Le hangar", home, r.Level == 2 ? "Ils ne pouvaient pas tous vous arrêter." : "Ils pouvaient presque tous vous arrêter."));
            lines.Add(home + (r.Level == 2 ? " : ils ne pouvaient pas tous vous arrêter." : "."));
            if (r.Level == 0)
            {
                LiveHurt(LiveK.ZoneHurt);
                lines.Add("Les gardes tirent du gros sel : chacun perd " + LiveK.ZoneHurt + " PV.");
                tiles.Add(PictureTile("mini_zone51_jumelles_1", "Pour chacun", "-" + LiveK.ZoneHurt + " PV", "Les gardes tirent du gros sel."));
            }
            if (gold > 0)
            {
                LivePay(gold);
                lines.Add("Chacun reçoit " + gold + " pièces, frappées d'une petite tête verte.");
                tiles.Add(PictureTile("enveloppe_pieces_25", "Le butin", gold + " pièces chacun", LiveK.ZoneGold + " par joueur arrivé."));
            }
            return r.Level == 2;
        }

        private void RadioEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string code = r.N + (r.N > 1 ? " chiffres" : " chiffre") + " sur " + LiveRadio.Code;
            if (r.Level == 2)
            {
                lines.Add("La porte s'ouvre, et vous vous réveillez. Chacun a oublié " + LiveK.RadioForget + " cartes de départ.");
                tiles.Add(PictureTile("mini_radio_porte_1", "La porte", "Elle s'est ouverte", "Derrière, il y avait la même pièce, et la même radio."));
                for (int i = 0; i < N; i++)
                {
                    var gone = new List<CardInst>();
                    for (int k = 0; k < LiveK.RadioForget; k++) { int at = Run.BasicIndex(i); if (at < 0) break; gone.Add(Run.Party[i].Deck[at]); Run.Party[i].Deck.RemoveAt(at); }
                    if (gone.Count == 0) continue;
                    string first = gone[0].Def.Name, second = gone.Count > 1 ? gone[1].Def.Name : null;
                    lines.Add(second == null ? NameOf(i) + " oublie « " + first + " »."
                        : second == first ? NameOf(i) + " oublie deux fois « " + first + " »."
                        : NameOf(i) + " oublie « " + first + " » et « " + second + " ».");
                    tiles.Add(new TileV
                    {
                        kind = "carte", id = gone[0].Def.Id, player = i, tag = NameOf(i), big = first,
                        text = second == null ? "Elle est oubliée." : second == first ? "Elle est oubliée deux fois." : "Elle est oubliée, avec « " + second + " ».",
                    });
                }
            }
            else if (r.Level == 1)
            {
                LivePay(LiveK.RadioGold);
                lines.Add("La voix s'est tue avant la fin. Chacun trouve " + LiveK.RadioGold + " pièces dans le tiroir de la radio.");
                tiles.Add(PictureTile("mini_radio_poupee", "Le code", code, "La voix s'est tue avant la fin."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.RadioGold + " pièces", "Elles étaient dans le tiroir de la radio."));
            }
            else
            {
                LiveHurt(LiveK.RadioHurt);
                lines.Add("La voix récite vos noms, maintenant. Chacun perd " + LiveK.RadioHurt + " PV.");
                tiles.Add(PictureTile("mini_radio_poupee", "Le code", code, "La voix récite vos noms, maintenant."));
                tiles.Add(PictureTile("mini_radio_alarme_1", "Pour chacun", "-" + LiveK.RadioHurt + " PV", "Vous aviez déjà entendu cette voix."));
            }
        }

        private void PapeEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string proofs = r.N == 0 ? "Aucune preuve" : r.N + (r.N > 1 ? " preuves sur " : " preuve sur ") + LivePape.NeedWin;
            if (r.Level == 0)
            {
                LiveHurt(LiveK.PapeHurt);
                lines.Add((r.M >= LivePape.MaxScandals ? "Trois scandales : la foule se fâche. " : "Le monde n'a rien vu, et la foule se fâche. ") + "Chacun perd " + LiveK.PapeHurt + " PV.");
                tiles.Add(PictureTile("mini_pape_oeil_0", "À l'antenne", proofs, "Le monde entier a regardé un vieux monsieur lire."));
                tiles.Add(PictureTile("mini_pape_chaise", "Pour chacun", "-" + LiveK.PapeHurt + " PV", "La foule lance ses chaises pliantes."));
                return;
            }
            int gold = r.Level == 2 ? LiveK.PapeGold * 2 : LiveK.PapeGold; LivePay(gold);
            lines.Add((r.Level == 2 ? "Le monde entier a vu les écailles." : "Les images sont floues, mais elles se vendent.") + " Chacun reçoit " + gold + " pièces.");
            tiles.Add(PictureTile("mini_pape_oeil_1", "À l'antenne", proofs, r.Level == 2 ? "Le Vatican parle d'un problème d'éclairage." : "Les experts y voient une serviette mouillée."));
            tiles.Add(PictureTile("enveloppe_pieces_50", "Pour chacun", gold + " pièces", "Toutes les télés ont payé."));
        }

        private void ChambreEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string words = r.N == 0 ? "Aucun mot juste" : r.N + (r.N > 1 ? " mots justes" : " mot juste"); int chairs = r.M >> 12; string sat = chairs == 0 ? "Aucun double assis" : chairs == 1 ? "Un double assis" : chairs + " doubles assis";
            // celui qui s'est trompé le plus souvent, s'il y en a un devant les autres
            int Wrong(int s) => r.M >> (3 * s) & 7; int worst = Enumerable.Range(0, Math.Min(4, N)).OrderByDescending(Wrong).First(); bool alone = Wrong(worst) > 0 && Enumerable.Range(0, Math.Min(4, N)).Count(s => Wrong(s) == Wrong(worst)) == 1; string errors = Wrong(worst) == 1 ? "Une erreur" : Wrong(worst) + " erreurs";
            if (r.Level == 2)
            {
                lines.Add("Le rideau s'ouvre. Vos doubles vous laissent quelque chose en partant.");
                tiles.Add(PictureTile("mini_chambre_cafe", "Le rideau", "Il s'est ouvert", words + ". " + (alone ? NameOf(worst) + " : " + errors.ToLowerInvariant() : sat) + "."));
                for (int i = 0; i < N; i++)
                {
                    CardInst best = BestCard(i); if (best == null) continue;
                    Run.Party[i].Deck.Add(new CardInst { Def = best.Def, Up = best.Up, Mention = best.Mention, Perm = best.Perm });
                    lines.Add(NameOf(i) + " reçoit le double de « " + best.Def.Name + " ».");
                    tiles.Add(new TileV { kind = "carte", id = best.Def.Id, player = i, tag = NameOf(i), big = best.Def.Name, text = best.Up ? "La même, déjà améliorée." : "La même, exactement." });
                }
            }
            else if (r.Level == 1)
            {
                LivePay(LiveK.ChambreGold);
                lines.Add("Vous passez en rampant sous le rideau. Chacun ramasse " + LiveK.ChambreGold + " pièces dans les plis.");
                tiles.Add(PictureTile("mini_chambre_fauteuil", "Les fauteuils", sat, words + ". Le rideau s'est arrêté à mi-hauteur."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.ChambreGold + " pièces", "Elles étaient dans les plis du rideau."));
            }
            else
            {
                LiveHurt(LiveK.ChambreHurt);
                lines.Add("Vos doubles sortent à votre place un moment. Chacun perd " + LiveK.ChambreHurt + " PV.");
                tiles.Add(PictureTile("mini_chambre_fauteuil", "Les fauteuils", sat, words + "."));
                tiles.Add(PictureTile("mini_chambre_miroir", "Pour chacun", "-" + LiveK.ChambreHurt + " PV", "Personne n'a vu la différence."));
            }
            if (alone && r.Level < 2) tiles.Add(HeroTile(worst, "Le plus à l'envers", errors + "."));
        }

        private void ChampEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string good = r.N == 0 ? "Aucune bonne photo" : r.N + (r.N > 1 ? " bonnes photos" : " bonne photo");
            // celui qui a montré le plus de vraies vaches, s'il y en a un devant les autres
            int Cows(int s) => r.M >> (3 * s) & 7; int worst = Enumerable.Range(0, Math.Min(4, N)).OrderByDescending(Cows).First(); bool alone = Cows(worst) > 0 && Enumerable.Range(0, Math.Min(4, N)).Count(s => Cows(s) == Cows(worst)) == 1;
            if (r.Level == 2)
            {
                LivePay(LiveK.ChampWin);
                lines.Add("Elle existe. La Taupe achète vos photos : chacun reçoit " + LiveK.ChampWin + " pièces.");
                tiles.Add(PictureTile("mini_champ_photo_1", "Le dossier", good, "Elle marche debout, et elle n'a pas un poil."));
                tiles.Add(PictureTile("enveloppe_pieces_50", "Pour chacun", LiveK.ChampWin + " pièces", "La Taupe achète vos photos."));
                // une vraie piste, au dos d'une photo ; s'il n'y a plus rien de neuf à dire, la Taupe paie le dérangement
                if (ShowPublicPiste())
                {
                    Fiche f = _publicPistes[_publicPistes.Count - 1];
                    lines.Add("Au dos d'une photo, il y a une piste pour toute la table.");
                    lines.Add(FicheText(f.Kind, f.A, f.B, f.Answer));
                    tiles.Add(PisteTile(f, "Une piste pour tous", "mini_champ_appareil"));
                }
                else { LivePay(ClueConsolation); lines.Add("La Taupe n'a rien de neuf à dire. Elle paie le dérangement : " + ClueConsolation + " pièces chacun."); }
            }
            else if (r.Level == 1)
            {
                LivePay(LiveK.ChampGold);
                lines.Add("Les photos sont floues, mais elles se vendent. Chacun reçoit " + LiveK.ChampGold + " pièces.");
                tiles.Add(PictureTile("mini_champ_photo_0", "Le dossier", good, "On voit une forme. Ou un doigt sur l'objectif."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.ChampGold + " pièces", "Un journal les a prises pour sa une."));
            }
            else
            {
                LiveHurt(LiveK.ChampHurt);
                lines.Add("Version officielle : c'était un ballon-sonde. Chacun perd " + LiveK.ChampHurt + " PV.");
                tiles.Add(PictureTile("mini_champ_photo_2", "Le dossier", good, "Version officielle : un ballon-sonde."));
                tiles.Add(PictureTile("mini_champ_vache_1", "Pour chacun", "-" + LiveK.ChampHurt + " PV", "La vache n'aime pas les flashs."));
            }
            if (alone) tiles.Add(HeroTile(worst, "Fan de vaches", Cows(worst) == 1 ? "Une vraie vache montrée." : Cows(worst) + " vraies vaches montrées."));
        }

        private void EtablesEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string good = r.N == 0 ? "Aucun signe engagé" : r.N + (r.N > 1 ? " signes engagés" : " signe engagé");
            if (r.Level == 2)
            {
                lines.Add("La porte s'ouvre. De l'autre côté, il y a une étable, et une soucoupe garée dedans.");
                tiles.Add(PictureTile("mini_etables_etable", "De l'autre côté", "Une étable", "Une soucoupe y est garée depuis 1947."));
                // les cartes de la soucoupe, une différente chacun ; sauf « Le Membre Neuf », qui va avec un membre qu'on n'a pas perdu
                List<ArcanaCard> saucer = Cat.Cards.Values.Where(c => c.Archetype == "ovni" && c.Id != "implant").OrderBy(c => c.Id, StringComparer.Ordinal).ToList(); Rng.Shuffle(saucer);
                for (int i = 0; i < N && saucer.Count > 0; i++)
                {
                    ArcanaCard d = saucer[i % saucer.Count]; Run.Party[i].Deck.Add(new CardInst { Def = d });
                    lines.Add(NameOf(i) + " reçoit « " + d.Name + " ».");
                    tiles.Add(new TileV { kind = "carte", id = d.Id, player = i, tag = NameOf(i), big = d.Name, text = "Elle était dans la soucoupe." });
                }
            }
            else if (r.Level == 1)
            {
                LivePay(LiveK.EtablesGold);
                lines.Add("L'adresse était presque bonne. Vous sortez par une machine à laver, avec " + LiveK.EtablesGold + " pièces chacun.");
                tiles.Add(PictureTile("mini_etables_hublot", "De l'autre côté", "La buanderie", good + ". Vous sortez par une machine à laver."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.EtablesGold + " pièces", "Elles tournaient avec les chaussettes."));
                EtablesBlame(r, tiles);
            }
            else
            {
                LiveHurt(LiveK.EtablesHurt);
                lines.Add("La porte était fermée de l'autre côté. Bong. Chacun perd " + LiveK.EtablesHurt + " PV.");
                tiles.Add(PictureTile("mini_etables_iris", "L'adresse", good, "La porte était fermée de l'autre côté."));
                tiles.Add(PictureTile("mini_etables_bosse", "Pour chacun", "-" + LiveK.EtablesHurt + " PV", "Bong. Bong. Bong. Bong."));
                EtablesBlame(r, tiles);
            }
        }

        /// Quand la porte ne s'est pas ouverte : qui dessinait les signes ratés, et qui cliquait le plus souvent à côté. Une maladresse, ou pas.
        private void EtablesBlame(LiveResult r, List<TileV> tiles)
        {
            int Bad(int s) => r.M >> (2 * s) & 3; int Off(int s) => r.M >> (8 + 3 * s) & 7; int[] all = Enumerable.Range(0, Math.Min(4, N)).ToArray();
            int pen = all.OrderByDescending(Bad).First(), eye = all.OrderByDescending(Off).First();
            if (Bad(pen) > 0) tiles.Add(PictureTile("mini_etables_dessin", "Le pire dessin", NameOf(pen), Bad(pen) == 1 ? "Un signe raté avec sa tablette." : Bad(pen) + " signes ratés avec sa tablette."));
            if (Off(eye) > 1) tiles.Add(PictureTile("mini_etables_loupe", "L'œil le moins sûr", NameOf(eye), Off(eye) + " fois sur le mauvais signe."));
        }

        private void MachinEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string found = r.N == 0 ? "Aucun machin trouvé" : r.N + (r.N > 1 ? " machins trouvés" : " machin trouvé");
            if (r.Level == 2)
            {
                lines.Add("Les machins sont en bocal. Ils imitent encore : une carte de départ de chacun devient rare.");
                tiles.Add(PictureTile("mini_machin_bocal_plein", "En bocal", found, "Ils font semblant d'être des cornichons."));
                for (int i = 0; i < N; i++)
                {
                    ArcanaCard d = FairCard(i, Rarity.Rare); if (d == null) continue;
                    int at = Run.BasicIndex(i); string was = at < 0 ? "" : Run.Party[i].Deck[at].Def.Name; if (at >= 0) Run.Party[i].Deck.RemoveAt(at);
                    Run.Party[i].Deck.Add(new CardInst { Def = d });
                    lines.Add(at < 0 ? NameOf(i) + " reçoit « " + d.Name + " »." : NameOf(i) + " : « " + was + " » devient « " + d.Name + " ».");
                    tiles.Add(new TileV { kind = "carte", id = d.Id, player = i, tag = NameOf(i), big = d.Name, text = at < 0 ? "Elle rejoint son jeu." : "Avant, c'était « " + was + " »." });
                }
            }
            else if (r.Level == 1)
            {
                LivePay(LiveK.MachinGold);
                lines.Add("Un seul machin est en bocal. Il rend " + LiveK.MachinGold + " pièces à chacun : il les avait avalées.");
                tiles.Add(PictureTile("mini_machin_bocal_plein", "En bocal", found, "Les autres courent encore dans la station."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.MachinGold + " pièces", "Le machin les avait avalées."));
                MachinBlame(r, tiles);
            }
            else
            {
                LiveHurt(LiveK.MachinHurt);
                lines.Add("Aucun machin n'est en bocal. La nuit, quelqu'un mord : chacun perd " + LiveK.MachinHurt + " PV.");
                tiles.Add(PictureTile("mini_machin_bocal", "En bocal", found, "Le bocal est vide. Ou bien il imite un bocal vide."));
                tiles.Add(PictureTile("mini_machin_sang", "Pour chacun", "-" + LiveK.MachinHurt + " PV", "La nuit, quelqu'un mord."));
                MachinBlame(r, tiles);
            }
        }

        /// Quand il en reste : qui a montré le plus souvent un sang normal, et qui a choisi une phrase fausse. Une étourderie, ou pas.
        private void MachinBlame(LiveResult r, List<TileV> tiles)
        {
            int Wrong(int s) => r.M >> (2 * s) & 3; int False(int s) => r.M >> (8 + 2 * s) & 3; int[] all = Enumerable.Range(0, Math.Min(4, N)).ToArray();
            int off = all.OrderByDescending(Wrong).First(), lie = all.OrderByDescending(False).First();
            if (Wrong(off) > 1) tiles.Add(PictureTile("mini_machin_pique", "A visé à côté", NameOf(off), Wrong(off) + " fois sur un sang normal."));
            if (False(lie) > 0) tiles.Add(PictureTile("mini_machin_faux", "A dit faux", NameOf(lie), False(lie) == 1 ? "Une phrase fausse, vue par tous." : False(lie) + " phrases fausses, vues par tous."));
        }

        private void SeauEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string open = r.N == 0 ? "Aucun cadenas ouvert" : r.N + (r.N > 1 ? " cadenas ouverts" : " cadenas ouvert");
            if (r.Level == 2)
            {
                lines.Add("La porte s'ouvre, et vous gardez les chaînes : chacun accroche une carte à sa main.");
                tiles.Add(PictureTile("mini_seau_cadenas_1", "Les cadenas", open, "La marionnette boude. Elle avait prévu d'autres seaux."));
                Mention marked = Cat.Mentions["marquee"];
                for (int i = 0; i < N; i++)
                {
                    CardInst best = BestCard(i, c => c.Mention == null && ArcanaRun.MentionFits(c.Def, marked)); if (best == null) continue;
                    Run.SetMention(i, Run.Party[i].Deck.IndexOf(best), marked.Id);
                    lines.Add(NameOf(i) + " : « " + best.Def.Name + " » sera toujours en main au début d'un combat.");
                    tiles.Add(new TileV { kind = "carte", id = best.Def.Id, player = i, tag = NameOf(i), big = best.Def.Name, text = "Marquée : en main au début de chaque combat." });
                }
                for (int i = 0; i < N; i++) if ((r.M >> i & 1) == 1) lines.Add(NameOf(i) + " reçoit quand même son seau. Les plumes, ça tient chaud.");
                SeauKeepers(r, lines);
            }
            else if (r.Level == 1)
            {
                LivePay(LiveK.SeauGold);
                lines.Add("La moitié des cadenas a sauté. La marionnette paie la serpillière : " + LiveK.SeauGold + " pièces chacun.");
                tiles.Add(PictureTile("mini_seau_cadenas_1", "Les cadenas", open, "Les autres seaux se sont renversés."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.SeauGold + " pièces", "C'est pour la serpillière."));
                SeauKeepers(r, lines);
            }
            else
            {
                LiveHurt(LiveK.SeauHurt);
                lines.Add("Les seaux se renversent. La colle s'arrache d'un coup : chacun perd " + LiveK.SeauHurt + " PV.");
                tiles.Add(PictureTile("mini_seau_seau_1", "Les seaux", open, "Des plumes partout. De loin, on dirait des anges."));
                tiles.Add(PictureTile("mini_seau_plume_0", "Pour chacun", "-" + LiveK.SeauHurt + " PV", "La colle s'arrache d'un coup."));
                SeauKeepers(r, lines);
            }
        }

        /// Chez qui dormait encore la clé de chacun de ceux qui sont restés sous leur seau : deux baignoires, et l'une des deux est peut-être celle d'un menteur.
        private void SeauKeepers(LiveResult r, List<string> lines)
        {
            for (int i = 0; i < N; i++)
            {
                List<string> who = Enumerable.Range(0, N).Where(o => (r.M >> 4 + 4 * i & 1 << o) != 0).Select(NameOf).ToList();
                if (who.Count == 1) lines.Add("La clé de " + NameOf(i) + " dormait chez " + who[0] + ".");
                else if (who.Count > 1) lines.Add("La clé de " + NameOf(i) + " dormait chez " + who[0] + " et chez " + who[1] + ".");
            }
        }

        private void PassagerEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string hugs = r.N == 0 ? "Aucun câlin" : r.N + (r.N > 1 ? " câlins" : " câlin");
            if (r.Level == 2)
            {
                lines.Add("Salem est sauvé. Il s'endort sur une carte de chacun, et elle ne bouge plus.");
                string bearer = r.M > 0 && r.M <= N ? NameOf(r.M - 1) + " l'a porté jusqu'à la navette. Salem ronronne." : "Il ne dit pas merci. Il ronronne."; if (r.M > 0 && r.M <= N) lines.Add(bearer);
                tiles.Add(PictureTile("mini_passager_salem_0", "Salem", "À bord", bearer));
                Mention kept = Cat.Mentions["veilleuse"];
                for (int i = 0; i < N; i++)
                {
                    CardInst best = BestCard(i, c => c.Mention == null && ArcanaRun.MentionFits(c.Def, kept)); if (best == null) continue;
                    Run.SetMention(i, Run.Party[i].Deck.IndexOf(best), kept.Id);
                    lines.Add(NameOf(i) + " : « " + best.Def.Name + " » restera en main d'un tour à l'autre.");
                    tiles.Add(new TileV { kind = "carte", id = best.Def.Id, player = i, tag = NameOf(i), big = best.Def.Name, text = "Veilleuse : reste en main d'un tour à l'autre." });
                }
            }
            else if (r.Level == 1)
            {
                LivePay(LiveK.PassagerGold);
                lines.Add("La navette part sans Salem. Il y avait une caisse à bord : " + LiveK.PassagerGold + " pièces chacun.");
                tiles.Add(PictureTile("mini_passager_salem_2", "Salem", "Resté là-haut", "Il vous regarde partir. Il s'en souviendra."));
                tiles.Add(PictureTile("mini_passager_chose_0", "La chose", hugs, "Au visage, et sans demander."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.PassagerGold + " pièces", "La caisse de bord."));
            }
            else
            {
                LiveHurt(LiveK.PassagerHurt);
                lines.Add("La navette part sans vous. La chose est très affectueuse : chacun perd " + LiveK.PassagerHurt + " PV.");
                tiles.Add(PictureTile("mini_passager_chose_0", "La chose", hugs, "Au visage, et sans demander."));
                tiles.Add(PictureTile("mini_passager_oeuf", "Pour chacun", "-" + LiveK.PassagerHurt + " PV", "Demain, pas d'œuf au petit déjeuner."));
            }
        }

        private void CubeEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string rooms = r.N == 0 ? "Aucune salle passée" : r.N + (r.N > 1 ? " salles passées" : " salle passée");
            if (r.Level == 2)
            {
                LivePay(LiveK.CubeWin); int shown = Grid != null ? Grid.ShowAround(LiveK.CubeSight) : 0;
                lines.Add("Vous sortez de la boîte, et le plan était imprimé dessous. Chacun trouve aussi " + LiveK.CubeWin + " pièces.");
                tiles.Add(PictureTile("mini_cube_jouet_0", "La sortie", rooms, "Dehors, quelqu'un jouait avec la boîte."));
                if (shown > 0)
                {
                    lines.Add(shown > 1 ? shown + " cases autour de vous se retournent pour toute la table." : "Une case autour de vous se retourne pour toute la table.");
                    tiles.Add(PictureTile("mini_cube_plan", "Le plan", shown + (shown > 1 ? " cases retournées" : " case retournée"), "S'il reste un trou, ce n'est pas une erreur."));
                }
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.CubeWin + " pièces", "Coincées entre deux salles."));
            }
            else if (r.Level == 1)
            {
                LivePay(LiveK.CubeGold);
                lines.Add("La boîte se lasse et vous recrache. Chacun ramasse " + LiveK.CubeGold + " pièces, un peu carrées.");
                tiles.Add(PictureTile("mini_cube_jouet_0", "La boîte", rooms, "Elle se lasse et vous recrache."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.CubeGold + " pièces", "Elles sont un peu carrées."));
            }
            else
            {
                LiveHurt(LiveK.CubeHurt);
                lines.Add("Quelqu'un remélange la boîte, et vous êtes dedans : chacun perd " + LiveK.CubeHurt + " PV.");
                tiles.Add(PictureTile("mini_cube_jouet_1", "La boîte", rooms, "Quelqu'un la remélange."));
                tiles.Add(PictureTile("mini_cube_botte", "Pour chacun", "-" + LiveK.CubeHurt + " PV", "Et une botte dans la figure."));
            }
        }

        private void BoisEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string film = r.N + (r.N > 1 ? " secondes filmées" : " seconde filmée");
            if (r.Level == 2)
            {
                lines.Add("Elle s'est vue dans le film, et file au coin. Elle note une carte chacun : elle a la main lourde.");
                tiles.Add(PictureTile("mini_bois_punie", "La Maîtresse", "Au coin", "Elle n'aime pas du tout son profil."));
                Mention heavy = Cat.Mentions["lourde"];
                for (int i = 0; i < N; i++)
                {
                    CardInst best = BestCard(i, c => c.Mention == null && ArcanaRun.MentionFits(c.Def, heavy)); if (best == null) continue;
                    Run.SetMention(i, Run.Party[i].Deck.IndexOf(best), heavy.Id);
                    lines.Add(NameOf(i) + " : « " + best.Def.Name + " » fait 3 de plus, pour toujours.");
                    tiles.Add(new TileV { kind = "carte", id = best.Def.Id, player = i, tag = NameOf(i), big = best.Def.Name, text = "Lourde : +3 dégâts ou Armure." });
                }
            }
            else if (r.Level == 1)
            {
                LivePay(LiveK.BoisGold);
                lines.Add("Le film s'arrête au milieu. Elle a oublié sa boîte de bons points : " + LiveK.BoisGold + " pièces chacun.");
                tiles.Add(PictureTile("mini_bois_cassette", "Le film", film, "On y voit surtout des arbres, et un nez."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.BoisGold + " pièces", "Contre dix bons points."));
            }
            else
            {
                LiveHurt(LiveK.BoisHurt);
                lines.Add("Toute la classe est punie : cent lignes à copier. Chacun perd " + LiveK.BoisHurt + " PV, surtout au poignet.");
                tiles.Add(PictureTile("mini_bois_cassette", "Le film", film, "On y voit surtout des arbres, et un nez."));
                tiles.Add(PictureTile("mini_bois_regle", "Pour chacun", "-" + LiveK.BoisHurt + " PV", "Cent lignes à copier, sans rature."));
            }
            // le bonnet d'âne : qui y est allé le plus souvent
            int Times(int s) => r.M >> (3 * s) & 7; int worst = Enumerable.Range(0, N).OrderByDescending(Times).First();
            if (Times(worst) > 0) tiles.Add(PictureTile("mini_bois_bonnet", "Le bonnet d'âne", NameOf(worst), Times(worst) == 1 ? "Une fois au coin." : Times(worst) + " fois au coin."));
        }

        private void ChaineEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string freed = r.N == 0 ? "Aucune chaîne libérée" : r.N + (r.N > 1 ? " chaînes libérées" : " chaîne libérée");
            if (r.Level == 2)
            {
                Run.ChairFights = LiveK.ChaineFights; Run.ChairHit = LiveK.ChaineHit;
                lines.Add("Toutes les chaînes remarchent. Les chaises ont pris goût au voyage : elles vous suivent.");
                lines.Add("Pendant " + LiveK.ChaineFights + " combats, une chaise tombe sur chaque ange : " + LiveK.ChaineHit + " dégâts.");
                tiles.Add(PictureTile("mini_chaine_linge", "La télé", freed, "Il n'y a rien à voir, mais c'est net."));
                tiles.Add(PictureTile("mini_chaine_chaise", "Pour toute la table", "Les chaises vous suivent", LiveK.ChaineFights + " combats : " + LiveK.ChaineHit + " dégâts à chaque ange."));
            }
            else if (r.Level == 1)
            {
                LivePay(LiveK.ChaineGold);
                lines.Add("Une chaîne sur deux remarche, et c'est de la publicité. Chacun trouve " + LiveK.ChaineGold + " pièces dans le canapé.");
                tiles.Add(PictureTile("mini_chaine_linge", "La télé", freed, "Surtout de la publicité."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.ChaineGold + " pièces", "Elles étaient dans le canapé."));
            }
            else
            {
                LiveHurt(LiveK.ChaineHurt);
                lines.Add("Les fantômes gardent la télé, et la télécommande. Chacun perd " + LiveK.ChaineHurt + " PV à la chercher.");
                tiles.Add(PictureTile("mini_chaine_linge", "La télé", freed, "Ils regardent la neige. Ils adorent."));
                tiles.Add(PictureTile("mini_chaine_telecommande", "Pour chacun", "-" + LiveK.ChaineHurt + " PV", "Elle était sous un meuble. Vous aussi."));
            }
            // la patte électrique : qui a fait peur au plus de fantômes
            int Zaps(int s) => r.M >> (3 * s) & 7; int worst = Enumerable.Range(0, N).OrderByDescending(Zaps).First();
            if (Zaps(worst) > 0) tiles.Add(PictureTile("mini_chaine_jus_0", "La patte électrique", NameOf(worst), Zaps(worst) == 1 ? "Un fantôme en tremble encore." : Zaps(worst) + " fantômes en tremblent encore."));
        }

        private void TricycleEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string ridden = r.N == 0 ? "Aucun couloir passé" : r.N + (r.N > 1 ? " couloirs passés" : " couloir passé"); int dinners = r.M & 7, bumps = r.M >> 3 & 15;
            if (r.Level == 2)
            {
                Run.QuietFights = LiveK.TricycleFights;
                lines.Add("Vous êtes dehors. Derrière vous, la soupe a gelé en pleine vague.");
                lines.Add("Au prochain combat, vous arrivez en tricycle, sur la moquette : les anges passent leur premier tour.");
                tiles.Add(PictureTile("mini_tricycle_tricycle", "La course", ridden, "Il manque deux pédales et une roue."));
                tiles.Add(PictureTile("mini_tricycle_moquette", "Pour toute la table", "Sans un bruit", "Au prochain combat, les anges passent leur premier tour."));
            }
            else if (r.Level == 1)
            {
                LivePay(LiveK.TricycleGold);
                lines.Add("La soupe vous porte jusqu'au hall. Chacun y repêche " + LiveK.TricycleGold + " pièces, un peu collantes.");
                tiles.Add(PictureTile("mini_tricycle_tricycle", "La course", ridden, "La soupe a fait le reste du chemin."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.TricycleGold + " pièces", "Elles étaient au fond du bol."));
            }
            else
            {
                LiveHurt(LiveK.TricycleHurt);
                lines.Add("La soupe vous rattrape. Elle est brûlante, et les jumelles ont sorti les cuillères : chacun perd " + LiveK.TricycleHurt + " PV.");
                tiles.Add(PictureTile("mini_tricycle_tricycle", "La course", ridden, "La soupe allait plus vite."));
                tiles.Add(PictureTile("mini_tricycle_bol", "Pour chacun", "-" + LiveK.TricycleHurt + " PV", "Il fallait souffler dessus."));
            }
            if (dinners > 0) tiles.Add(PictureTile("mini_tricycle_jumelles", "Chez les jumelles", dinners + (dinners > 1 ? " dîners" : " dîner"), "Elles ont gardé vos serviettes."));
            if (bumps > 0) tiles.Add(PictureTile("mini_tricycle_chariot", "Dans le décor", bumps + (bumps > 1 ? " chocs" : " choc"), "Le personnel de l'hôtel a tout noté."));
            // qui tenait la poignée juste avant : une maladresse, ou pas
            int Faults(int s) => r.M >> (7 + 2 * s) & 3; int worst = Enumerable.Range(0, Math.Min(4, N)).OrderByDescending(Faults).First();
            if (Faults(worst) > 0) tiles.Add(PictureTile("mini_tricycle_poignee", "Le pire coup de guidon", NameOf(worst), Faults(worst) == 1 ? "Un choc, juste après son coup de guidon." : Faults(worst) + " chocs, juste après ses coups de guidon."));
        }

        /// La croix est trouvée : la case du Trésor se marque sur la carte de tous, comme avec la Carte au trésor (TreasureMap). Rend faux s'il n'y a plus de place où la mettre.
        private bool BorgneCross(List<string> lines, List<TileV> tiles, string found, string note)
        {
            MapCase t = Grid.PlaceTresor(); if (t == null) return false;
            TreasureMaps++; string far = "à " + Pas(GrandMap.Dist(t, Grid.Pos)) + " d'ici";
            lines.Add(found + far + ", marqué sur la carte de tous.");
            lines.Add("Là-bas, chacun gagnera " + TresorHeal + " PV et une carte améliorée, et la table une relique.");
            tiles.Add(PictureTile("mini_borgne_croix", "Le Trésor", char.ToUpperInvariant(far[0]) + far.Substring(1), note));
            tiles.Add(PictureTile("tresor_coffre", "Là-bas", "+" + TresorHeal + " PV chacun", "Une carte améliorée chacun, et une relique pour la table."));
            return true;
        }

        private void BorgneEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string placed = r.N == 0 ? "Aucun dessin recollé" : r.N + (r.N > 1 ? " dessins recollés" : " dessin recollé") + " sur " + LiveBorgne.Goal; bool fell = (r.M >> 12 & 1) != 0;
            if (r.Level == 2)
            {
                int gold = LiveK.BorgneWin; if (!BorgneCross(lines, tiles, "« Merci ! Mais le trésor est sur une autre case » : ", "C'était écrit sur la pancarte.")) { lines.Add("« Merci ! Mais le trésor est sur une autre case. » Vous la connaissiez déjà."); gold += LiveK.BorgneWin / 2; }
                LivePay(gold);
                lines.Add("Sous la pancarte, chacun ramasse " + gold + " pièces.");
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", gold + " pièces", "Le Borgne ne les a pas vues tomber."));
            }
            else if (r.Level == 1)
            {
                if (!BorgneCross(lines, tiles, "La carte a des trous, mais on devine le trésor : ", "Il manque des morceaux, mais on devine.")) { LivePay(LiveK.BorgneWin / 2); lines.Add("Vous connaissiez déjà la croix. Chacun ramasse " + LiveK.BorgneWin / 2 + " pièces en partant."); tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.BorgneWin / 2 + " pièces", "Le Borgne ne les a pas vues tomber.")); }
            }
            else
            {
                LiveHurt(LiveK.BorgneHurt);
                lines.Add((fell ? "Le sol s'est écroulé" : "La marée est montée") + " avant la fin : chacun perd " + LiveK.BorgneHurt + " PV.");
                tiles.Add(PictureTile("mini_borgne_bateau", "La carte", placed, "Le reste est au fond de l'eau."));
                tiles.Add(PictureTile("mini_borgne_dalle_0", "Pour chacun", "-" + LiveK.BorgneHurt + " PV", fell ? "Il n'y avait plus de sol." : "Il fallait savoir nager."));
            }
            // le perroquet : qui a montré le plus de mauvaises moitiés, s'il y en a un devant les autres
            int Wrong(int s) => r.M >> (3 * s) & 7; int worst = Enumerable.Range(0, Math.Min(4, N)).OrderByDescending(Wrong).First();
            if (Wrong(worst) > 0 && Enumerable.Range(0, Math.Min(4, N)).Count(s => Wrong(s) == Wrong(worst)) == 1) tiles.Add(PictureTile("mini_borgne_perroquet_0", "Le perroquet a tout vu", NameOf(worst), Wrong(worst) == 1 ? "Une mauvaise moitié montrée." : Wrong(worst) + " mauvaises moitiés montrées."));
        }

        /// Quelqu'un gagne toujours : rend son siège. Les autres n'ont rien, sauf le premier endormi, qui a porté l'ours.
        private int SacreEnd(LiveResult r, List<string> lines, List<TileV> tiles, List<DeckChangeV> changes)
        {
            int win = Math.Min(N - 1, r.N & 7), bear = r.N >> 3 & 7; Crown(win, changes);
            lines.Add(NameOf(win) + " porte la couronne : +" + SacreMaxHp + " PV max, un soin complet et une nouvelle carte.");
            tiles.Add(PictureTile("mini_sacre_couronne", "La couronne", NameOf(win), "+" + SacreMaxHp + " PV max, un soin complet et " + SacreUpgrades + " cartes améliorées."));
            if (bear < N && bear != win)
            {
                Run.Party[bear].Gold += LiveK.SacreBear;
                lines.Add(NameOf(bear) + " finit dans le costume de l'ours, pour " + LiveK.SacreBear + " pièces. Personne n'en parle.");
                tiles.Add(PictureTile("mini_sacre_costume", "Dans l'ours", NameOf(bear), LiveK.SacreBear + " pièces de cachet. Personne n'en parle."));
            }
            // qui a tiré le plus de rubans, et combien de fois quelqu'un en est tombé
            int Pulled(int s) => r.M >> (4 * s) & 15; int Tripped(int s) => r.M >> (16 + 3 * s) & 7; int most = Enumerable.Range(0, Math.Min(4, N)).OrderByDescending(Pulled).First(), fell = Tripped(most);
            if (Pulled(most) > 1) tiles.Add(PictureTile("mini_sacre_ruban", "La patte la plus baladeuse", NameOf(most), Pulled(most) + " rubans tirés, et " + (fell == 0 ? "personne n'est tombé." : fell + (fell > 1 ? " chutes." : " chute."))));
            return win;
        }

        private void ManonEnd(LiveResult r, List<string> lines, List<TileV> tiles)
        {
            string done = r.N == 0 ? "Aucun ordre compris" : r.N + (r.N > 1 ? " ordres" : " ordre") + " sur " + LiveManon.Orders;
            if (r.Level == 2)
            {
                Run.SheepFights = LiveK.ManonFights;
                lines.Add("Le troupeau vous a choisis. Il vous suit, sans savoir où, et il est sûr que c'est prévu.");
                lines.Add("Pendant " + LiveK.ManonFights + " combats, un mouton prend le premier coup à la place de chacun.");
                tiles.Add(PictureTile("mini_manon_enseigne_0", "Les ordres", done, "Depuis, ils ne jurent que par W."));
                tiles.Add(PictureTile("mini_manon_mouton_0", "Pour toute la table", "Des moutons vous suivent", LiveK.ManonFights + " combats : le premier coup est pour eux."));
            }
            else if (r.Level == 1)
            {
                LivePay(LiveK.ManonGold);
                lines.Add("La tempête est reportée. On vous rembourse le billet : " + LiveK.ManonGold + " pièces chacun.");
                tiles.Add(PictureTile("mini_manon_enseigne_0", "Les ordres", done, "M a changé la date. C'était prévu."));
                tiles.Add(PictureTile("enveloppe_pieces_25", "Pour chacun", LiveK.ManonGold + " pièces", "Le billet disait : non remboursable."));
            }
            else
            {
                LiveHurt(LiveK.ManonHurt);
                lines.Add("« De faux moutons ! » Le troupeau charge : chacun perd " + LiveK.ManonHurt + " PV.");
                tiles.Add(PictureTile("mini_manon_enseigne_0", "Les ordres", done, "Le troupeau a compris, lui : il a tout fait."));
                tiles.Add(PictureTile("mini_manon_mouton_0", "Pour chacun", "-" + LiveK.ManonHurt + " PV", "C'est doux, un mouton. Deux cents, moins."));
            }
            // le plus tondu ; et, si la corde a servi, toute la table l'apprend, sans savoir qui l'a tirée
            int Errors(int s) => r.M >> (3 * s) & 7; int pulls = r.M >> 12 & 3, bald = Enumerable.Range(0, Math.Min(4, N)).OrderByDescending(Errors).First();
            if (Errors(bald) > 0) tiles.Add(PictureTile("mini_manon_touffe", "Le plus tondu", NameOf(bald), Errors(bald) == 1 ? "Une erreur, une touffe." : Errors(bald) + " erreurs."));
            if (pulls > 0) tiles.Add(PictureTile("mini_manon_poignee", "Quelqu'un a tiré la corde", pulls == 1 ? "Une fois" : pulls + " fois", "C'est l'un de vous. M ne dira pas qui."));
        }

        /// La meilleure carte d'un joueur : la plus rare, améliorée si possible, au hasard entre les égales. Jamais une malédiction, un Atout ou un jeton.
        private CardInst BestCard(int seat, Func<CardInst, bool> also = null)
        {
            List<CardInst> ok = Run.Party[seat].Deck.Where(c => (also == null || also(c)) && !c.Token && c.Def.Kind != CardKind.Malediction && c.Def.Rarity != Rarity.Atout && c.Def.Rarity != Rarity.Jeton && c.Def.Rarity != Rarity.Interdit).ToList();
            if (ok.Count == 0) return null;
            int Worth(CardInst c) => ArcanaCombat.RarityRank(c.Def.Rarity) * 2 + (c.Up ? 1 : 0);
            int top = ok.Max(Worth); List<CardInst> best = ok.Where(c => Worth(c) == top).ToList();
            return best[Rng.Next(best.Count)];
        }

        private void FillLive(FlowView v, int seat)
        {
            LiveInfoV l = v.live;
            l.on = Phase == FlowPhase.Live && LiveId.Length > 0;
            if (!l.on) return;
            l.id = LiveId; l.serial = _liveSerial; l.stage = LiveNow == null ? 0 : 1;
            l.title = LiveTitle(LiveId); l.rule = LiveTexts[LiveId].Rule; l.hand = LiveTexts[LiveId].Hand; l.prize = LivePrize(LiveId);
            if (seat == Run.Possessed) l.whisper = LiveTexts[LiveId].Whisper;
            l.ready = _liveReady.Length > seat && _liveReady[seat];
            l.readys = _liveReady.ToList();
        }
    }
}
