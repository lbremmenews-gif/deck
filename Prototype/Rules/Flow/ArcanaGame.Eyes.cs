using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    // ===================================================================================================
    // Les trois yeux de Melchisédech dans le déroulé : la refonte du possédé du 13 décembre (FlowOptions.Eyes, sur la grande carte).
    // Demande de Loïc : « l'onglet sombre ne propose pas des objectifs réalisables, j'aime pas le système actuel de Dîme, je n'aime pas
    // non plus ma phase de fin d'étage où on élit un chef, la phase où on peut piocher des cartes dans le deck des autres […] il faudrait
    // une indication pour le traître pour l'inciter à utiliser ses pouvoirs », « je ne veux pas que ça alourdisse le gameplay », puis, à une
    // première version faite de cuillères : « c'est trop complexe […] je veux quelque chose de plus simple et plus impactant ».
    //
    // Les règles de combat (l'Œil qui frappe, l'Œil qui réveille, les yeux du combat final) sont dans Arcana/ArcanaEyes.cs. Ici :
    //   - l'Œil qui piège, sur la carte, une fois par étage (GridCoup, FillGrid) ;
    //   - les yeux sont publics (FlowView.eyes) : chacun voit lesquels sont déjà ouverts à cet étage, et lesquels manqueront au combat final ;
    //   - le Murmure : une bulle rouge que le possédé seul lit, qui lui souffle le bon œil au bon moment (SecretV.whisper) ;
    //   - un nouvel étage : les yeux se rouvrent (un œil qui n'a pas servi avant la Porte est perdu pour cet étage) ;
    //   - derrière la Porte d'un étage : un Atout pour chacun (le Conseil n'existe plus) ;
    //   - « Déplacer la Porte », une fois par étage pour toute la table, même si le possédé change (Loïc, 24 décembre) ; au départ (Loïc, 13 décembre au soir : « je veux que le traître ait la possibilité une fois
    //     de changer l'emplacement de la porte dans la game aussi ») : d'un clic, pendant le vote de direction, la Porte de l'étage part
    //     loin (GrandMap.FleeDoor). Toute la table le voit, jamais qui ; les annonces tombent et le Chef relit la boule (sans Chef par étage : on élit).
    //   - « Détourner la table », une fois par étage (Loïc, 24 décembre : « quand il active, c'est lui qui décide où va aller le groupe sur le
    //     prochain tour. En haut, en bas, à gauche ») : pendant le vote de direction, le possédé choisit en secret une direction. Tout le monde
    //     vote comme d'habitude, lui aussi, et la table part où il a dit. L'avis ne sort qu'à ce moment-là, sans dire qui.
    // ===================================================================================================

    /// Un œil de Melchisédech : pour la page noire du possédé (SecretV.eyes) et pour toute la table (FlowView.eyes, sans ready ni a).
    [Serializable]
    public sealed class EyeV
    {
        public int id;                    // ArcanaRun.Eye* : 0 l'Œil qui frappe, 1 l'Œil qui réveille (en combat), 2 l'Œil qui piège (sur la carte)
        public string name = "", text = "";
        public bool combat;               // vrai : en combat (IntentKind.UseVoice, a = 5 frappe ou 6 réveille, b = id du héros ou de l'ange visé) ;
                                          // faux : sur la carte (IntentKind.Coup, a = 0, b = la direction de la case voisine)
        public bool used;                 // déjà ouvert à cet étage (il se rouvre à l'étage suivant)
        public bool noFinal;              // le possédé a été démasqué : Melchisédech n'aura pas cet œil au combat final (en chemin, il sert encore)
        public bool lost;                 // au combat final seulement : cet œil lui manque
        public bool ready;                // possédé seulement : il peut l'ouvrir maintenant
        public int a = -1;                // possédé seulement : le a de l'intention à envoyer
    }

    public sealed partial class ArcanaGame
    {
        /// La règle d'un œil, en clair.
        public string EyeText(int id)
        {
            switch (id)
            {
                case ArcanaRun.EyeFrappe: return "En combat : ce tour-ci, les anges font " + (Cat.Balance.EvilEyePercent == 100 ? "double dégâts" : Cat.Balance.EvilEyePercent + " % de dégâts en plus") + " au héros choisi. La table le voit, sans savoir qui l'a voulu.";
                case ArcanaRun.EyeReveil: return "En combat : un ange au choix regagne " + (Cat.Balance.WakePercent == 50 ? "la moitié" : Cat.Balance.WakePercent + " %") + " de la vie qu'il a perdue.";
                case ArcanaRun.EyePiege: return EyesSab ? "Sur la carte : un mystère voisin (ou le Trésor) est gâché, la table y perd des PV. Elle ne voit rien."
                    : "Sur la carte : une case voisine est piégée. Elle cache un ange majeur de plus au combat, ou un mystère (ou le Trésor) gâché. La table ne voit rien.";
            }
            return "";
        }

        /// Les règles du possédé, en une page (sa page noire, la Collection).
        public string EyesRules() =>
            "Tes trois yeux, une fois par étage chacun : l'Œil qui frappe et l'Œil qui réveille en combat, l'Œil qui piège sur la carte. "
            + "Une fois par étage aussi, tu peux déplacer la Porte, et détourner la table : elle part où tu veux. "
            + "La table voit l'effet, jamais qui. "
            + "Démasqué, tu fais perdre un œil à Melchisédech pour le combat final ; un innocent condamné le lui rend.";

        private bool EyesOn => Run.Eyes;
        /// Pour les mesures : yeux de combat gardés fermés par le silence.
        public int EyesSilenced { get; private set; }
        private ArcanaCombat _eyesLogOf, _eyesBotOf;
        private int _eyesLogAt, _eyesBotRound = -1;

        /// Au début de la partie : ce que le possédé doit savoir, et les textes d'événements qui parlaient encore de Dîme.
        private void EyesStart()
        {
            if (!EyesOn) return;
            EyesReword();
            if (Run.Possessed >= 0) Say("yeux", "Tu portes Melchisédech. " + EyesRules(), 1, Run.Possessed, "yeux_regle");
        }

        /// Les événements écrits pour la Dîme parlent maintenant des yeux (le catalogue est propre à cette partie).
        private void EyesReword()
        {
            foreach (VoteEvent e in Cat.Events.Values) EyesFix(e);
        }

        private static readonly (string, string)[] EyesSwap =
        {
            ("S'il était vraiment possédé, sa bourse secrète perd 1 Dîme (bon pour la table). S'il était innocent, la bourse du possédé gagne 1 Dîme (bon pour Melchisédech). ", ""),
            ("et la table lit seulement « Quelqu'un a payé la Dîme », exactement comme pour un achat ordinaire du possédé. Le malus ne désigne donc personne.", "et la table ne sait pas pourquoi. Le malus ne désigne donc personne."),
            ("Possédé, il peut le trouver « vide » : ça lui coûte 1 Dîme, et comme", "Possédé, il peut le trouver « vide », et comme"),
            ("chaque signature fait monter la Dîme de 1, ce qui sert Melchisédech", "si quelqu'un signe, un œil de Melchisédech se rouvre"),
            ("Lâcher coûte de la Dîme au possédé, et un honnête", "Le possédé peut lâcher exprès, et un honnête"),
            (" (1 Dîme)", ""),
            ("La Dîme monte de 1.", "Un œil de Melchisédech se rouvre."),
            ("la Dîme monte de 1", "un œil de Melchisédech se rouvre"),
            ("Opprobre, et la Dîme monte.", "Opprobre, et Melchisédech retrouve un œil."),
            ("Un innocent ? Il est maudit, et la Dîme monte.", "Un innocent ? Il est maudit, et Melchisédech retrouve un œil."),
            ("et la Dîme monte.", "et un œil de Melchisédech se rouvre."),
            ("la Dîme monte", "un œil de Melchisédech se rouvre"),
        };

        /// Un événement (du catalogue, ou la zone secrète fabriquée à la volée) : plus un mot sur la Dîme, qui n'existe plus avec les yeux.
        /// Loïc, 18 décembre, devant Agartha (« La Dîme monte de 1. ») : « il faut retirer toutes les mentions à ça dans le jeu ».
        private static void EyesFix(VoteEvent e)
        {
            if (e == null) return;
            string Fix(string s)
            {
                if (string.IsNullOrEmpty(s) || !s.Contains("Dîme")) return s;
                foreach (var (a, b) in EyesSwap) s = s.Replace(a, b);
                return s;
            }
            void FixOpt(VoteOption o) { if (o == null) return; o.Label = Fix(o.Label); o.Text = Fix(o.Text); o.Result = Fix(o.Result); }
            e.Text = Fix(e.Text); e.Rules = Fix(e.Rules); e.Why = Fix(e.Why); e.WhisperLoyal = Fix(e.WhisperLoyal); e.WhisperPossessed = Fix(e.WhisperPossessed);
            foreach (VoteOption o in e.Options) FixOpt(o);
            foreach (VoteOption o in e.Tiers) FixOpt(o);
            FixOpt(e.Extra); FixOpt(e.Spoiled); FixOpt(e.Success); FixOpt(e.Failure);
        }

        /// Ce que le possédé a ouvert en combat (ArcanaCombat.EyeLog) : l'œil est fait pour l'étage, même s'il a été gardé fermé par le silence.
        private void EyesLog(ArcanaCombat k)
        {
            if (!EyesOn || k == null || !k.EyesMode) return;
            if (_eyesLogOf != k) { _eyesLogOf = k; _eyesLogAt = 0; }
            for (; _eyesLogAt < k.EyeLog.Count; _eyesLogAt++)
            {
                var e = k.EyeLog[_eyesLogAt];
                int eye = e.op == ShadowOp.OeilFrappe ? ArcanaRun.EyeFrappe : ArcanaRun.EyeReveil;
                if (e.silenced) { Run.EyeUsed[eye] = true; EyesSilenced++; continue; }
                Run.OpenEye(eye);
                Narrate(eye == ArcanaRun.EyeFrappe ? "oeil_frappe" : "oeil_reveil");
            }
        }

        /// Un table ratée (épreuve, événement) : un œil déjà ouvert à cet étage se rouvre. Dit à toute la table, jamais qui y gagne.
        private void TableSlip()
        {
            if (!EyesOn) { Run.DimeGauge++; if (Run.Possessed >= 0) Run.Dime++; return; }
            int e = Run.ReopenEye();
            if (e >= 0) Say("yeux", ArcanaRun.EyeNames[e] + " se rouvre : Melchisédech pourra s'en servir encore une fois à cet étage.", 0, -1, "oeil_rouvert");
        }

        /// Un nouveau possédé : il lit, lui seul, que tout lui revient (ArcanaRun.NewHost, SabSync, RevealCan).
        private void TellNewHost(int seat)
        {
            if (!EyesOn || seat < 0) return;
            Say("yeux", "Tout te revient, comme au premier possédé : tes trois yeux" + (EyesSab ? ", tes sabotages" : "") + ", la table à détourner" + (N >= 3 ? " et la Révélation" : "") + "."
                + (Run.DoorMoveUsed ? " La Porte a déjà bougé à cet étage : tu la déplaceras à l'étage suivant." : ""), 1, seat, "yeux_rendus");
        }

        /// Un nouvel étage : les trois yeux se rouvrent, et toute la table le sait.
        private void EyesNewFloor()
        {
            if (!EyesOn) return;
            Run.EyesNewFloor();
            Say("yeux", "Nouvel étage : Melchisédech rouvre ses trois yeux.", 0, -1, "yeux_rouverts");
            if (Run.Possessed >= 0) Say("yeux", "Tes yeux se rouvrent. Un œil qui n'a pas servi avant la Porte sera perdu pour cet étage.", 1, Run.Possessed, "yeux_rouverts");
        }

        // ---------------------------------------------------------------- l'Œil qui piège

        /// L'Œil qui piège peut-il aussi lâcher un ange majeur ? Plus depuis que les quatre sabotages sont à côté des yeux : la bêta 9 en a
        /// montré deux dans la même partie (« il a pu mettre 2 fois des anges majeurs », 21 décembre), l'un par « Lâcher un ange majeur »,
        /// l'autre par l'Œil, sans que le compte des sabotages bouge. L'ange majeur n'a plus qu'un chemin : son sabotage, une seule fois.
        private bool PiegeFits(MapCase c) => c != null && (Grid.CanSpoil(c) || (!EyesSab && Grid.CanAmbush(c)));

        /// Les directions des cases voisines que l'Œil qui piège peut viser (un mystère ou le Trésor à gâter ; sans les sabotages, un combat aussi).
        private List<int> PiegeDirs()
        {
            var l = new List<int>();
            if (!EyesOn || Grid == null || _gInFinal || !Run.EyeReady(ArcanaRun.EyePiege) || Phase != FlowPhase.GrandMap) return l;
            for (int d = 0; d < 4; d++)
            {
                if (PiegeFits(Grid.Toward(d))) l.Add(d);
            }
            return l;
        }

        /// L'Œil qui piège (a = CoupSpoil, b = direction). Une fois par étage.
        private bool EyeCoup(int p, int sab, int dir)
        {
            if (!GridOn || p != Run.Possessed || sab != CoupSpoil || dir < 0 || dir > 3 || !PiegeDirs().Contains(dir)) return false;
            MapCase c = Grid.Toward(dir);
            bool ok = Grid.CanSpoil(c) ? Grid.Spoil(c) : Grid.Ambush(c);
            if (!ok) return false;
            c.ByEye = true;   // la table lira « l'Œil qui piège » en y entrant, pas un des sabotages de la partie
            Run.OpenEye(ArcanaRun.EyePiege); SabDone++;
            Say("sabotage", "L'Œil qui piège : la case " + DirAt(dir) + " est piégée. Personne d'autre ne sait laquelle.", 1, p, "sabotage");
            Say("yeux", "L'Œil qui piège s'est ouvert : une case voisine est piégée. Personne ne sait laquelle, ni qui l'a voulu.", 0, -1, "oeil_piege");
            Narrate("oeil_piege");
            Omen();
            return true;
        }

        /// L'Œil qui piège dans la vue du possédé (GridV.coups, id 0), les sabotages, « Détourner la table » (id CoupDetour), puis « Déplacer la
        /// Porte » (id CoupDoor).
        private void EyeCoups(GridV g)
        {
            List<int> dirs = PiegeDirs();
            bool used = !Run.EyeReady(ArcanaRun.EyePiege);
            g.coups.Add(new GridCoupV { id = CoupSpoil, name = ArcanaRun.EyeNames[ArcanaRun.EyePiege], text = EyeText(ArcanaRun.EyePiege), cost = 0, used = used, can = dirs.Count > 0, dirs = dirs, left = used ? 0 : 1 });
            if (EyesSab) SabCoups(g, SabEyesBase);   // les sabotages de la partie, s'ils restent avec les yeux
            if (_gInFinal) return;
            g.coups.Add(DetourCoupV());
            g.coups.Add(DoorMoveCoupV());
        }

        // ---------------------------------------------------------------- Déplacer la Porte (une fois par étage)

        /// Le coup « Déplacer la Porte » (IntentKind.Coup, a = CoupDoor, sans case : b est ignoré), et son id dans la page noire et le Murmure.
        public const int CoupDoor = 4, DoorMoveId = 3;
        public const string DoorMoveName = "Déplacer la Porte";
        public static string DoorMoveText(bool chiefPerFloor = true) => "Sur la carte, une fois par étage : la Porte part loin de sa place, sur une case jamais vue. "
            + (chiefPerFloor ? "Les annonces ne valent plus rien, et le Chef doit relire la boule." : "Les annonces ne valent plus rien, et on élit un nouveau Chef.") + " La table le voit, sans savoir qui.";
        /// Pour le simulateur : Portes déplacées par le possédé, distance de la table à la Porte juste avant et juste après (sommes), par étage.
        public int DoorMoves, DoorMoveDistBefore, DoorMoveDistAfter;
        public readonly int[] DoorMoveFloors = new int[8];

        /// Le possédé peut déplacer la Porte maintenant : pendant le vote de direction, si elle n'a pas déjà été déplacée à cet étage (par lui, par le possédé d'avant, ou par un pacte).
        private bool DoorMoveCan() => EyesOn && Grid != null && Grid.Door != null && !_gInFinal && Phase == FlowPhase.GrandMap && Run.Possessed >= 0 && !Run.DoorMoveUsed && Grid.CanFleeDoor;

        private bool DoorMoveCoup(int p)
        {
            if (!GridOn || p != Run.Possessed || !DoorMoveCan()) return false;
            int before = Grid.DoorDistance;
            if (!Grid.FleeDoor()) return false;
            Run.DoorMoveUsed = true;
            DoorMoves++; DoorMoveDistBefore += before; DoorMoveDistAfter += Grid.DoorDistance; DoorMoveFloors[Math.Min(7, Grid.Floor)]++;
            _gFacts.Clear();   // les faits de la Longue-Vue parlaient de l'ancienne place de la Porte
            Say("sabotage", "La Porte est partie à " + Pas(Grid.DoorDistance) + " d'ici. Toi seul sais où.", 1, p, "sabotage");
            Info("La Porte a changé de place", new[]
            {
                "En un clin d'œil, la Porte de l'étage est partie loin de sa place : le possédé l'a voulu. Qui est-ce ? Personne ne le sait.",
                "Toutes les annonces d'avant ne valent plus rien. " + DoorChiefLine,
                LastFloor ? "Elle ne bougera plus." : "Il ne pourra plus le faire avant l'étage suivant."
            }, "porte_deplacee");
            return true;
        }

        /// « Déplacer la Porte » dans la vue du possédé (GridV.coups, après l'Œil qui piège) : un clic, pas de case à viser.
        private GridCoupV DoorMoveCoupV() => new GridCoupV
        {
            id = CoupDoor, name = DoorMoveName, text = DoorMoveText(ChiefPerFloor), cost = 0, used = Run.DoorMoveUsed, can = DoorMoveCan(), left = Run.DoorMoveUsed ? 0 : 1, direct = true
        };

        // ---------------------------------------------------------------- Détourner la table (une fois par étage)

        /// Le coup « Détourner la table » (IntentKind.Coup, a = CoupDetour, b = la direction), et son id dans la page noire et le Murmure.
        public const int CoupDetour = 5, DetourId = 4;
        public const string DetourName = "Détourner la table";
        public const string DetourText = "Sur la carte, une fois par étage : choisis une direction. Au prochain déplacement, la table y va, quel que soit le vote. Elle le verra à ce moment-là, sans savoir qui.";
        public const string DetourTitle = "La table a été détournée";
        /// La direction choisie en secret (-1 : aucune), la case d'où elle vaut, et le possédé qui l'a choisie.
        private int _detourDir = -1, _detourHost = -1;
        private MapCase _detourFrom;
        /// Le dernier déplacement a-t-il été détourné ? (le vote voulait aller ailleurs)
        public bool Detoured { get; private set; }
        /// Pour le simulateur : tables détournées, détours que le vote suivait déjà, distance à la Porte avant et après (sommes), par étage.
        public int Detours, DetoursSpared, DetourDistBefore, DetourDistAfter;
        public readonly int[] DetourFloors = new int[8];

        /// Le détour en attente ; il tombe tout seul si la table a changé de case autrement, ou si Melchisédech a changé d'âme.
        private int DetourDir => _detourDir >= 0 && EyesOn && !_gInFinal && Grid != null && Grid.Pos == _detourFrom && _detourHost == Run.Possessions && !Run.DetourUsed ? _detourDir : -1;

        private bool DetourCan() => EyesOn && Grid != null && !_gInFinal && Phase == FlowPhase.GrandMap && Run.Possessed >= 0 && !Run.DetourUsed;

        /// Les directions qu'il peut choisir (pas celle qu'il a déjà choisie).
        private List<int> DetourDirs()
        {
            var l = new List<int>();
            if (!DetourCan()) return l;
            int now = DetourDir;
            for (int d = 0; d < 4; d++) if (d != now && Grid.Toward(d) != null) l.Add(d);
            return l;
        }

        /// Il choisit, ou change d'avis. Rien ne se voit : la table ne le saura qu'en partant.
        private bool DetourCoup(int p, int dir)
        {
            if (!GridOn || p != Run.Possessed || !DetourDirs().Contains(dir)) return false;
            _detourDir = dir; _detourFrom = Grid.Pos; _detourHost = Run.Possessions;
            Say("sabotage", "Au prochain déplacement, la table partira " + DirAt(dir) + ", quel que soit le vote. Vote comme si de rien n'était.", 1, p, "sabotage");
            return true;
        }

        /// La table part (vote, anneau du Diable ou Chef qui tranche) : le vote est compté, puis le détour l'emporte s'il y en a un. Un détour que
        /// le vote suivait déjà n'est pas dépensé : la table n'en sait rien.
        private MapCase March(int[] votes)
        {
            int dir = DetourDir, before = Grid.Door != null ? Grid.DoorDistance : 0;
            _detourDir = -1; Detoured = false;
            MapCase c = Grid.Move(votes, dir);
            if (dir < 0) return c;
            int want = Grid.Wanted;
            if (want == dir)
            {
                DetoursSpared++;
                Say("sabotage", "La table partait déjà " + DirAt(dir) + " : ton détour n'est pas dépensé.", 1, Run.Possessed, "sabotage");
                return c;
            }
            Run.DetourUsed = true; Detoured = true;
            Detours++; DetourDistBefore += before; DetourDistAfter += Grid.DoorDistance; DetourFloors[Math.Min(7, Grid.Floor)]++;
            Say("sabotage", "Ton détour a marché. " + (LastFloor ? "" : "Tu pourras recommencer à l'étage suivant."), 1, Run.Possessed, "sabotage");
            return c;
        }

        /// La case où la table arrive par un détour : elle s'ouvre quand chacun a lu l'avis (GridResume).
        private MapCase _detourCase;

        /// La table a marché (March) : si elle a été détournée, toute la table le lit d'abord ; puis la case s'ouvre.
        private void Arrive(MapCase c)
        {
            if (!Detoured) { EnterCase(c); return; }
            DropAnnounce();
            _detourCase = c;
            Info(DetourTitle, new[]
            {
                "La table partait " + DirAt(Grid.Wanted) + ". Elle se retrouve " + DirAt(Grid.Took) + ".",
                "Le possédé l'a voulu. Qui est-ce ? Personne ne le sait.",
                LastFloor ? "Il ne pourra plus le faire." : "Il ne pourra plus le faire avant l'étage suivant."
            }, "table_detournee");
        }

        /// « Détourner la table » dans la vue du possédé : il vise une case voisine, comme l'Œil qui piège.
        private GridCoupV DetourCoupV()
        {
            List<int> dirs = DetourDirs();
            return new GridCoupV { id = CoupDetour, name = DetourName, text = DetourText, cost = 0, used = Run.DetourUsed, can = dirs.Count > 0, dirs = dirs, left = Run.DetourUsed ? 0 : 1, aim = DetourDir };
        }

        // ---------------------------------------------------------------- le trésor de la Porte

        /// Derrière la Porte d'un étage, un Atout pour chacun (ils se votaient au Conseil, qui n'existe plus).
        private void DoorAtouts()
        {
            if (_atoutPool == null) InitCouncil();
            var lines = new List<string>();
            var tiles = new List<TileV>();
            for (int i = 0; i < N && _atoutPool.Count > 0; i++)
            {
                string id = _atoutPool[_atoutPool.Count - 1];
                _atoutPool.RemoveAt(_atoutPool.Count - 1);
                var card = new CardInst { Def = Cat.Cards[id] };
                Run.Party[i].Deck.Add(card);
                string says = ArcanaText.Describe(_describer, null, card);
                lines.Add(NameOf(i) + " trouve l'Atout « " + card.Def.Name + " ». " + says);
                tiles.Add(new TileV { kind = "carte", id = card.Def.Id, player = i, tag = NameOf(i), big = card.Def.Name, text = says });
                Say("atout", NameOf(i) + " trouve l'Atout « " + card.Def.Name + " ».", 0, -1, "conseil_atout_donne");
            }
            if (lines.Count == 0) return;
            lines.Insert(0, "Derrière la Porte, sur une marche, il y a un Atout pour chacun.");
            Notice("Derrière la Porte", lines);
            Tiles(tiles.ToArray());
        }

        // ---------------------------------------------------------------- la vue

        private EyeV EyeOf(int id) => new EyeV
        {
            id = id, name = ArcanaRun.EyeNames[id], text = EyeText(id), combat = id != ArcanaRun.EyePiege, used = Run.EyeUsed[id], noFinal = Run.EyeLost[id], lost = Run.EyeLost[id] && _gInFinal
        };

        /// Les yeux sont publics : toute la table voit lesquels sont déjà ouverts à cet étage, et lesquels manqueront au combat final.
        private void FillEyes(FlowView v)
        {
            if (!EyesOn) return;
            v.eyesOn = true;
            v.dime = 0; v.dimeMax = 0;   // plus de Dîme : la jauge publique disparaît
            for (int id = 0; id < ArcanaRun.EyeCount; id++) v.eyes.Add(EyeOf(id));
            v.doorMoveLeft = GridOn && !Run.DoorMoveUsed;
            v.detourLeft = GridOn && !Run.DetourUsed;
        }

        /// La page noire du possédé : les trois yeux (ce qu'il peut ouvrir maintenant) et le Murmure.
        private void FillEyesSecret(SecretV s, int seat)
        {
            s.eyesOn = true; s.canBuy = false; s.objectiveName = ""; s.objectiveText = "";
            s.rules = EyesRules();
            ArcanaCombat k = Phase == FlowPhase.Combat && Combat != null && !Apart && Combat.EyesMode ? Combat : null;
            HeroUnit me = k?.Hero(seat);
            bool canAct = k != null && me != null && me.Alive && me.Possessed && !k.Over && !k.Announcing && !me.Ended;
            for (int id = 0; id < ArcanaRun.EyeCount; id++)
            {
                EyeV e = EyeOf(id);
                switch (id)
                {
                    case ArcanaRun.EyeFrappe: e.a = (int)ShadowOp.OeilFrappe; e.ready = canAct && k.EyesLeft.Contains(ShadowOp.OeilFrappe) && k.VoiceTargets(ShadowOp.OeilFrappe).Count > 0; break;
                    case ArcanaRun.EyeReveil: e.a = (int)ShadowOp.OeilReveil; e.ready = canAct && k.EyesLeft.Contains(ShadowOp.OeilReveil) && k.VoiceTargets(ShadowOp.OeilReveil).Count > 0; break;
                    default: e.a = CoupSpoil; e.ready = PiegeDirs().Count > 0; break;
                }
                s.eyes.Add(e);
            }
            if (GridOn) s.doorMove = new EyeV { id = DoorMoveId, name = DoorMoveName, text = DoorMoveText(ChiefPerFloor), combat = false, used = Run.DoorMoveUsed, ready = DoorMoveCan(), a = CoupDoor };
            if (GridOn)
            {
                s.detour = new EyeV { id = DetourId, name = DetourName, text = DetourText, combat = false, used = Run.DetourUsed, ready = DetourDirs().Count > 0, a = CoupDetour };
                s.detourDir = DetourDir;
            }
            s.eyeReady = s.eyes.Any(x => x.ready);
            Whisper(s, k, canAct ? me : null);
            // le bouton rougeoie aussi quand le Murmure souffle de déplacer la Porte ou de détourner la table (pas tout le temps : c'est toujours possible sur la carte)
            if (s.whisperEye == DoorMoveId || s.whisperEye == DetourId) s.eyeReady = true;
        }

        /// Le Murmure : ce que Melchisédech souffle au possédé, et à lui seul. Le bon œil au bon moment, sinon un rappel.
        private void Whisper(SecretV s, ArcanaCombat k, HeroUnit me)
        {
            int pct = Cat.Balance.EvilEyePercent;
            if (k != null && me != null)
            {
                EyeV frappe = s.eyes[ArcanaRun.EyeFrappe], reveil = s.eyes[ArcanaRun.EyeReveil];
                List<HeroUnit> hit = frappe.ready ? k.AliveHeroes.Where(h => h != me && h.Jailed == 0 && k.IncomingFor(h) > 0).ToList() : new List<HeroUnit>();
                // celui que les coups de ce tour, doublés, mettraient au plus bas
                HeroUnit weak = hit.OrderBy(h => h.Hp + h.Armor - k.IncomingFor(h) * (100 + pct) / 100).ThenBy(h => h.Id).FirstOrDefault();
                if (weak != null && weak.Hp + weak.Armor <= k.IncomingFor(weak) * (100 + pct) / 100 + 6)
                {
                    int inc = k.IncomingFor(weak);
                    s.whisper = "Maintenant. L'Œil qui frappe sur " + weak.Name + " : les anges vont lui faire " + inc + ", et " + inc * (100 + pct) / 100 + " avec l'œil. Il n'a que " + weak.Hp + " PV.";
                    s.whisperEye = ArcanaRun.EyeFrappe; s.whisperTarget = weak.Id;
                    return;
                }
                if (reveil.ready)
                {
                    FoeUnit low = k.AliveFoes.Where(f => f.Hp * 100 <= f.MaxHp * 35).OrderBy(f => f.Hp).ThenBy(f => f.Id).FirstOrDefault();
                    if (low != null)
                    {
                        int back = Math.Min(low.MaxHp - low.Hp, Math.Max(1, (low.MaxHp - low.Hp) * Cat.Balance.WakePercent / 100));
                        s.whisper = low.Name + " n'a plus que " + low.Hp + " PV. L'Œil qui réveille lui en rendrait " + back + ".";
                        s.whisperEye = ArcanaRun.EyeReveil; s.whisperTarget = low.Id;
                        return;
                    }
                }
                HeroUnit big = hit.OrderByDescending(h => k.IncomingFor(h)).ThenBy(h => h.Id).FirstOrDefault();
                if (big != null && k.IncomingFor(big) >= 10)
                {
                    int inc = k.IncomingFor(big);
                    s.whisper = "L'Œil qui frappe sur " + big.Name + " ? Les anges vont lui faire " + inc + " : avec l'œil, " + inc * (100 + pct) / 100 + ".";
                    s.whisperEye = ArcanaRun.EyeFrappe; s.whisperTarget = big.Id;
                    return;
                }
            }
            if (k == null && Grid != null && GridPhase)
            {
                // la table touche presque la Porte : c'est le moment de la déplacer (une fois par étage)
                int near = Grid.DoorDistance;
                if (s.doorMove.ready && near <= 2)
                {
                    s.whisper = near <= 1 ? "La table est à un pas de la Porte. Déplace-la maintenant : tout ce qu'ils savent ne vaudra plus rien."
                        : "La table n'est plus qu'à 2 pas de la Porte. C'est le moment de la déplacer : tu ne le feras qu'une fois à cet étage.";
                    s.whisperEye = DoorMoveId; s.whisperTarget = -1;
                    return;
                }
                // la Porte a déjà bougé : il reste à emmener la table ailleurs, au plus loin d'elle
                if (s.detourDir >= 0)
                {
                    s.whisper = "C'est décidé : la table partira " + DirAt(s.detourDir) + ". Vote comme si de rien n'était.";
                    return;
                }
                if (s.detour.ready && near <= 2)
                {
                    int away = DetourDirs().OrderByDescending(x => GrandMap.Dist(Grid.Toward(x), Grid.Door)).ThenBy(x => x).First();
                    s.whisper = "La table est à " + Pas(near) + " de la Porte. Détourne-la vers " + DirThe(away) + " : elle ira, quel que soit le vote.";
                    s.whisperEye = DetourId; s.whisperTarget = away;
                    return;
                }
                List<int> dirs = PiegeDirs();
                if (dirs.Count > 0)
                {
                    // la case qui mène le plus droit à la Porte : c'est là que la table voudra aller
                    int d = dirs.OrderBy(x => GrandMap.Dist(Grid.Toward(x), Grid.Door)).ThenBy(x => x).First();
                    MapCase c = Grid.Toward(d);
                    s.whisper = "L'Œil qui piège sur la case " + DirAt(d) + " : c'est par là que la table voudra passer. " + (Grid.CanSpoil(c) ? "Ce mystère sera gâché." : "Ce combat aura un ange majeur de plus.");
                    s.whisperEye = ArcanaRun.EyePiege; s.whisperTarget = d;
                    return;
                }
                int idle = Enumerable.Range(0, 2).Count(i => Run.EyeReady(i));
                if (idle > 0 && !LastFloor)
                    s.whisper = (idle == 2 ? "Tes deux yeux de combat n'ont pas encore servi" : "Un de tes yeux de combat n'a pas encore servi") + " à cet étage. À la Porte, ils se refermeront pour rien.";
            }
            // le nouveau possédé, tant qu'il n'a rien touché : il doit savoir que tout lui revient
            if (s.whisper == "" && Run.Possessions > 1 && !_gInFinal && !Run.DetourUsed && !Run.EyeUsed.Any(u => u))
                s.whisper = "Tu n'hérites pas des restes : trois yeux, tes sabotages, tout est à toi, comme au premier.";
        }

        /// Pour l'écran de fin : « 7 yeux ouverts, un perdu ».
        private string EyesOpenedLine()
        {
            int n = Run.EyesOpened.Sum();
            string line = n == 0 ? "aucun œil ouvert" : n == 1 ? "un œil ouvert" : n + " yeux ouverts";
            if (Run.EyesBurst > 0) line += ", " + (Run.EyesBurst == 1 ? "un perdu" : Run.EyesBurst + " perdus");
            return line;
        }

        // ---------------------------------------------------------------- les robots

        /// Le possédé robot ouvre ses yeux de combat, une fois par tour au plus (appelé avant chacun de ses coups).
        private void EyesBot(ArcanaCombat k, HeroUnit h, Rng rng)
        {
            if (!EyesOn || k == null || !k.EyesMode || h == null || !h.Possessed) return;
            if (_eyesBotOf == k && _eyesBotRound == k.Round) return;
            _eyesBotOf = k; _eyesBotRound = k.Round;
            ArcanaBot.EyeBot(k, h, rng);
        }
    }
}
