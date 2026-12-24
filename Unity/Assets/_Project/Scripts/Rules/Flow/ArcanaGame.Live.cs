using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// Les réglages des événements en mini-jeux (les tests et le Sim les changent avant d'y entrer).
    public sealed class LiveRules
    {
        /// Une case mystère sur Odds en devient un, une fois par étage au plus, jamais avant le pas FirstStep, jamais deux fois le même dans une partie.
        public int Odds = 2, FirstStep = 2, MinPlayers = 3;
        // La Planche Ouija : le mot entier, une carte rare chacun ; les deux tiers, des pièces ; sinon l'esprit se venge.
        public int OuijaGold = 25, OuijaHurt = 6;
        // La Statue : loin toutes les deux, un coffre de reliques ; tenu jusqu'au bout, des pièces ; touché, des PV.
        public int StatueGold = 30, StatueHurt = 8;
        // La Garde de Nuit : personne n'est entré, la paie double et une fiole ; une seule intrusion, la paie ; chaque intrusion coûte des PV.
        public int GardeGold = 25, GardeHurt = 4;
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
        private int _liveSerial, _liveFloor = -1;

        public static string LiveTitle(string id) => id == "ouija" ? "La Planche Ouija" : id == "statue" ? "La Statue" : "La Garde de Nuit";
        private static string LiveRule(string id) =>
            id == "ouija" ? "Un esprit répond par un mot de six lettres. Chacun de vous en connaît une partie. Posez tous la goutte sur la bonne lettre, dans l'ordre. À la troisième erreur, il s'en va."
            : id == "statue" ? "Deux anges de pierre vous attendent, un dans chaque couloir. Ils avancent dès que personne ne les regarde. Vos yeux se fatiguent : relayez-vous à voix haute."
            : "Chacun surveille une seule caméra. Trois mascottes rôdent et veulent entrer. Dites où elles sont, et fermez la bonne porte. Une porte fermée vide la batterie.";
        private static string LiveHand(string id) =>
            id == "ouija" ? "Ta souris tire la goutte. Clique une lettre pour la souffler aux autres."
            : id == "statue" ? "Garde le clic enfoncé pour ouvrir les yeux. Ta souris choisit le couloir. Clic droit : prévenir les autres."
            : "Clique une porte pour la fermer ou l'ouvrir. Clique une mascotte pour l'éblouir. Clic droit : crier où elle est.";
        private static string LiveWhisper(string id) =>
            id == "ouija" ? "Toi, tu connais tout le mot. Tire doucement de travers : personne ne sent quel doigt triche."
            : id == "statue" ? "Dis que tu regardes, et garde les yeux fermés. Personne ne voit les tiens."
            : "Crie la mauvaise porte, ou crie trop tard. On croira que tu as mal vu.";
        private string LivePrize(string id) =>
            id == "ouija" ? "Une carte rare chacun." : id == "statue" ? "Un coffre de reliques." : LiveK.GardeGold * 2 + " pièces et une fiole chacun.";

        /// Un mini-jeu prend-il la place de ce mystère ? Un tirage à part (graine de la partie, étage, pas) : le reste de la partie ne change pas.
        private bool StartLiveMaybe()
        {
            if (!Opt.Live || N < LiveK.MinPlayers || LiveK.Odds <= 0 || Grid.Steps < LiveK.FirstStep || _liveFloor == Grid.Floor) return false;
            var rng = new Rng(_seed * 1237UL + (ulong)Grid.Floor * 7717UL + (ulong)Grid.Steps * 131UL + 11UL);
            if (rng.Next(LiveK.Odds) != 0) return false;
            List<string> pool = LiveGame.Ids.Where(id => LivePlayed.All(k => k.Key != id)).ToList();
            if (pool.Count == 0) return false;
            List<string> fresh = pool.Where(id => Fresh("mini_" + id)).ToList();
            if (fresh.Count > 0) pool = fresh;
            _liveFloor = Grid.Floor;
            StartLive(pool[rng.Next(pool.Count)]);
            return true;
        }

        /// Pour les tests, les captures et l'essai direct (-minijeu ouija) : ouvre ce mini-jeu tout de suite, où que soit la table.
        public void ForceLive(string id) { if (Started && Phase != FlowPhase.Over && Phase != FlowPhase.Bag && Array.IndexOf(LiveGame.Ids, id) >= 0) StartLive(id); }

        private void StartLive(string id)
        {
            Phase = FlowPhase.Live;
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
            var lines = new List<string>(); var tiles = new List<TileV>();
            bool chest = false;
            if (id == "ouija") OuijaEnd(r, lines, tiles);
            else if (id == "statue") chest = StatueEnd(r, lines, tiles);
            else GardeEnd(r, lines, tiles);
            Say("evenement", lines[0], 0, -1, r.Level == 2 ? "mini_gagne" : r.Level == 1 ? "mini_moitie" : "mini_rate");
            Notice(LiveTitle(id), lines);
            Tiles(tiles.ToArray());
            if (chest) { _treasureChest = true; if (StartTreasure()) return true; }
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
            string got = r.N == 0 ? "Personne n'est entré" : r.N == 1 ? "Une intrusion" : r.N + " intrusions";
            int gold = r.Level == 2 ? LiveK.GardeGold * 2 : r.Level == 1 ? LiveK.GardeGold : 0, hurt = r.N * LiveK.GardeHurt;
            lines.Add(r.Level == 2 ? "Six heures. Personne n'est entré." : r.N >= LiveGarde.MaxHits ? "C'est la troisième intrusion : la garde s'arrête là." : "Six heures. " + got + " cette nuit.");
            tiles.Add(PictureTile("mini_garde_masque_" + (r.N % 3), "La nuit", got, r.Level == 2 ? "Les mascottes sont rentrées dormir." : "Elles voulaient juste jouer."));
            if (hurt > 0)
            {
                LiveHurt(hurt);
                lines.Add("Chacun perd " + hurt + " PV.");
                tiles.Add(PictureTile("mini_garde_porte", "Pour chacun", "-" + hurt + " PV", "Il fallait fermer la porte."));
            }
            if (gold > 0)
            {
                LivePay(gold);
                lines.Add("La Taupe paie la garde : " + gold + " pièces chacun.");
                tiles.Add(PictureTile("enveloppe_pieces_25", "La paie", gold + " pièces chacun", "La Taupe compte deux fois."));
            }
            if (r.Level < 2) return;
            int full = 0;
            for (int i = 0; i < N; i++)
            {
                Fiole f = Run.RandomFiole();
                if (f == null || !Run.AddFiole(i, f.Id)) { full++; continue; }
                lines.Add(NameOf(i) + " reçoit une fiole : " + f.Name + ".");
            }
            if (full < N) tiles.Add(PictureTile("manchot_fiole", "En prime", "Une fiole chacun", full > 0 ? "Sauf ceux qui ont les poches pleines." : "Trouvées dans la buanderie."));
        }

        private void FillLive(FlowView v, int seat)
        {
            LiveInfoV l = v.live;
            l.on = Phase == FlowPhase.Live && LiveId.Length > 0;
            if (!l.on) return;
            l.id = LiveId; l.serial = _liveSerial; l.stage = LiveNow == null ? 0 : 1;
            l.title = LiveTitle(LiveId); l.rule = LiveRule(LiveId); l.hand = LiveHand(LiveId); l.prize = LivePrize(LiveId);
            if (seat == Run.Possessed) l.whisper = LiveWhisper(LiveId);
            l.ready = _liveReady.Length > seat && _liveReady[seat];
            l.readys = _liveReady.ToList();
        }
    }
}
