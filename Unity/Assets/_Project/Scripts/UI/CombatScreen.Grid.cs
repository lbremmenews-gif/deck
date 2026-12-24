using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// La grande carte (refonte décidée par Loïc le 8 décembre : « plus de chapitres, une grande carte, on part du centre, on élit un chef
    /// qui dit à combien de cases se trouve Melchisédech »). Un seul écran pour les cinq phases de carte :
    /// à gauche le plateau de 9 x 9 cases (face cachée, vues, traversées, où est la table, les annonces posées dessus) ;
    /// à droite ce qu'il faut faire maintenant (montrer une direction, élire le Chef, lire la boule de voyance, voter un lieu, lire ce qui s'est passé),
    /// puis tout ce qui a été dit sur la Porte (cocher une annonce allume les cases à cette distance), puis les coups du possédé.
    /// Vue : FlowView.grid (GridV). Intentions : MapMove, Elect, Announce, Coup, PlaceVote, MapAck.
    /// Contrat : /mnt/project-files/grande-carte/CONTRAT_VUE.md (fil « Refondre le jeu en grande carte ouverte »).
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Pour le test : cases dessinées, cases vues, cases allumées par les annonces cochées, lignes d'annonces, boutons de direction.</summary>
        public int DebugGridCases, DebugGridSeen, DebugGridLit, DebugGridAnnounces, DebugGridDirs, DebugGridCoups;
        /// <summary>Pour le test : nombre d'agrafes du chemin dessinées sur le plateau.</summary>
        public int DebugGridTrail;
        /// <summary>Pour le test : nombre de cases face cachée qui portent le motif de l'étage.</summary>
        public int DebugGridMotifs;
        public string DebugGridPhase = "", DebugGridTitle = "";

        // Le plateau de l'intro (10 déc.) : une feuille crème de 14 px de marge autour des cases (x 66 à 836, y 198 à 968), les empreintes des pas
        // au-dessus d'elle (y 168 à 196), les étages dessous (y 982 à 1016).
        private const float GridX0 = 80f, GridY0 = 212f, GridCell = 88f;
        private const float GridRx = 950f, GridRw = 930f;
        /// <summary>Le côté de la place du plateau à l'écran : les cases grandissent pour la remplir. Une carte qui n'est pas carrée (le 2e et le 3e étage
        /// depuis le 22 décembre) la remplit dans sa plus grande dimension et s'y centre dans l'autre.</summary>
        private const float GridSide = 742f;
        public const float DebugGridSide = GridSide;
        /// <summary>Les lignes de la carte (une vue d'avant le 22 décembre n'en dit rien : la carte est carrée).</summary>
        public static int GridRows(F.GridV g) => g.rows > 0 ? g.rows : Mathf.Max(1, g.n);
        /// <summary>La plus grande des deux dimensions de la carte : c'est elle qui donne la taille d'une case.</summary>
        public static int GridSpan(F.GridV g) => Mathf.Max(1, Mathf.Max(g.n, GridRows(g)));
        /// <summary>Le coin haut gauche des cases, dans une place carrée posée en (x0, y0) : la carte y est centrée.</summary>
        private static Vector2 GridOrigin(F.GridV g, float x0, float y0, float cell) =>
            new Vector2(x0 + (GridSpan(g) - Mathf.Max(1, g.n)) * cell * 0.5f, y0 + (GridSpan(g) - GridRows(g)) * cell * 0.5f);
        private float _gridCellNow = GridCell;
        private Vector2 _gridOriginNow = new Vector2(GridX0, GridY0);
        /// <summary>Pour le test : le côté d'une case du plateau de l'écran de la carte, en ce moment.</summary>
        public float DebugGridCell => _gridCellNow;
        /// <summary>Pour le test : le mot « cases sombres : toi seul les vois » est posé (vue du possédé seulement).</summary>
        public bool DebugGridDarkNote;
        private readonly HashSet<string> _gridChecked = new HashSet<string>();
        private string _gridKey = "";
        private int _gridElectPick = -2;

        private static readonly string[] GridRegionNames = { "", "L'Échelle", "Le Firmament", "Le Jardin", "La Mer de Verre", "La Cité", "Salem" };
        private static readonly int[] GridRegionHex = { 0x8a8478, 0xb9a07a, 0x7f9fc4, 0x7fae7a, 0x6fb3b0, 0xc79a5a, 0xb8736a };
        private static readonly string[] GridDirNames = { "NORD", "EST", "SUD", "OUEST" };
        private static readonly string[] GridDirThe = { "le nord", "l'est", "le sud", "l'ouest" };
        private static readonly int[] GridDx = { 0, 1, 0, -1 }, GridDy = { -1, 0, 1, 0 };
        private int _gridCrownFor = -99;      // le Chef dessiné la dernière fois (-99 : rien encore)
        private float _gridCrownAt = -100f;   // l'heure où la couronne a changé de tête
        private const float CrownPop = 0.7f;
        /// <summary>Pour le test : la Nuit est tombée sur l'écran de la carte (papier assombri).</summary>
        public bool DebugGridNight;
        /// <summary>Pour le test : force le pas où la Nuit tombe (-1 : celui des règles), pour photographier la carte de nuit.</summary>
        public int DebugGridNightAt = -1;
        public void DebugSetGridNight(int at) { DebugGridNightAt = at; RedrawFlow(); }
        /// <summary>Pour le test : nombre de fois où la couronne est tombée sur un nouveau Chef.</summary>
        public int DebugGridCrowns;
        private int _gridCoupPick = -1;   // le sabotage choisi par le possédé, en attente de sa case (-1 : aucun)
        /// <summary>Pour le test : boutons de direction proposés pour le sabotage choisi.</summary>
        public int DebugGridSabDirs, DebugGridRigged, DebugGridCoupsDone, DebugGridSabLeft = -1;
        public int DebugGridCoupPick => _gridCoupPick;
        private static readonly Color GridViolet = UiKit.Hex(0x8a5fd0);
        private static readonly Color GridDark = UiKit.Hex(0x2a2630), GridBack = UiKit.Hex(0x3a3640), GridSeenPaper = UiKit.Hex(0xf1e7cf), GridDonePaper = UiKit.Hex(0xd6ccb4);
        private static readonly Color GridGold = UiKit.Hex(0xd49a16);

        private static bool GridPhaseOf(F.FlowPhase p)
            => p == F.FlowPhase.GrandMap || p == F.FlowPhase.Election || p == F.FlowPhase.Lantern || p == F.FlowPhase.Place || p == F.FlowPhase.MapInfo;

        private static string GridKindName(int k)
        {
            switch (k)
            {
                case 1: return "Le départ";
                case 2: return "Combat";
                case 3: return "Combat d'élite";
                case 4: return "Événement";
                case 5: return "Nuée";
                case 6: return "Coffre";
                case 7: return "Carole Hotel";
                case 8: return "Gardien";
                case 9: return "Zone secrète";
                case 10: return "Le Sacre";
                case 11: return "La Cloche";
                case 12: return "L'Autel du Prêtre";
                case 13: return "Le Christ cosmique";
                case 14: return "La Porte";
                case 15: return "Le Bras droit";
                case 16: return "La Repousse";
                case 17: return "Le Trésor";
                case 18: return "Le Conclave";
                case 19: return "La Fête foraine du Diable";
                case 20: return "La Clé";
                default: return "Face cachée";
            }
        }

        private static string GridKindShort(int k)
        {
            switch (k)
            {
                case 1: return "DÉPART";
                case 2: return "COMBAT";
                case 3: return "ÉLITE";
                case 4: return "ÉVÉNEMENT";
                case 5: return "NUÉE";
                case 6: return "COFFRE";
                case 7: return "HÔTEL";
                case 8: return "GARDIEN";
                case 9: return "SECRET";
                case 10: return "SACRE";
                case 11: return "CLOCHE";
                case 12: return "AUTEL";
                case 13: return "CHRIST";
                case 14: return "PORTE";
                case 15: return "BRAS";
                case 16: return "REPOUSSE";
                case 17: return "TRÉSOR";
                case 18: return "CONCLAVE";
                case 19: return "FÊTE FORAINE";
                case 20: return "CLÉ";
                default: return "";
            }
        }

        private static string GridKindPicto(int k)
        {
            switch (k)
            {
                case 1: return "picto_fleche";
                case 2: return "picto_epee";
                case 3: return "picto_crane";
                case 4: return "picto_inconnu";
                case 5: return "case_nuee";
                case 6: return "case_coffre";
                case 7: return "picto_coeur";
                case 8: return "picto_oeil";
                case 9: return "case_secret";
                case 10: return "picto_couronne";
                case 11: return "case_cloche";
                case 12: return "case_autel";
                case 13: return "case_christ";
                case 14: return "etat_scelle";
                case 15: return "etat_bras_droit";
                case 16: return "picto_goutte";
                case 17: return "case_tresor";
                case 18: return "case_conclave";
                case 19: return "case_foire";
                case 20: return "case_cle";
                default: return "";
            }
        }

        private static string GridKindText(int k, F.GridV g = null)
        {
            bool floors = g != null && g.floors > 1;
            if (floors)
                switch (k)
                {
                    case 7: return "On s'y soigne : c'est presque le seul endroit où regagner de la vie. On peut aussi y améliorer et retirer des cartes.";
                    case 8: return "Un combat dur. Une fois vaincu, le Gardien dit la vraie distance jusqu'à la Porte de l'étage.";
                    case 14: return g.floor < g.floors - 1 ? "La Porte de l'étage, gardée par un sous-boss." : "La dernière Porte : Melchisédech et le combat final.";
                    case 0: return (g.seesAround ? "Case face cachée. Le Chef voit les quatre cases autour ; celle-ci est plus loin. " : "Case face cachée. Seul le Chef voit les cases autour. ") + GridFarSight();
                }
            switch (k)
            {
                case 1: return "La table est partie d'ici.";
                case 2: return "Un combat contre des anges. Après la victoire, chacun choisit un paquet de cartes.";
                case 3: return "Un combat plus dur, mieux payé.";
                case 4: return "Une rencontre et un choix à voter. Parfois autre chose.";
                case 5: return "Rien à combattre. Chacun améliore une carte gagnée, ou perd une carte de départ.";
                case 6: return "Un coffre qui contient une relique.";
                case 7: return "On s'y repose, on y améliore ou on y retire des cartes.";
                case 8: return "Un combat dur. Une fois vaincu, le Gardien dit la vraie distance jusqu'à la Porte.";
                case 9: return "Un événement rare, qu'on ne trouve qu'ici.";
                case 10: return "Une couronne, une seule : la table choisit qui la porte.";
                case 11: return "Si elle sonne, la Porte bouge et tout ce qui a été annoncé avant ne vaut plus rien.";
                case 12: return "Un piège : chacun y perd des PV et Melchisédech se renforce pour le combat final.";
                case 13: return "Chacun choisit en secret : ses mains (" + F.ArcanaGame.ChristHeal + " PV), ou la lucarne (la vraie distance, pour soi seul). Puis il jure une distance, vraie une fois sur deux.";
                case 14: return "Melchisédech la garde. Y entrer lance le combat final.";
                case 15: return "La table peut y donner le bras de l'un des siens, contre une relique et des cartes améliorées.";
                case 16: return "Une source tiède : le bras donné y repousse.";
                case 18: return "Le Conclave : on y revote pour le Chef de l'étage. En cas d'égalité, le Chef actuel garde sa place.";
                case 19: return "La Fête foraine du Diable : des mini-jeux, et des dents à gagner puis à échanger. Elle est loin : chaque pas rend les anges plus forts.";
                case 17: return "Le Trésor : chacun y gagne " + F.ArcanaGame.TresorHeal + " PV et une carte améliorée, et la table une relique. Mais chaque pas rend les anges plus forts.";
                case 20: return "La clé de la prison : en y entrant, la table libère le prisonnier. Mais chaque pas rend les anges plus forts.";
                default: return "On ne voit que les cases voisines de la table. " + GridFarSight();
            }
        }

        /// <summary>
        /// La couleur propre à chaque sorte de case (24 décembre) : on lit la carte d'un coup d'œil, et elle n'est plus d'une seule teinte par étage.
        /// Rouge : ce qui frappe fort. Cobalt : un événement. Ocre : ce qui se ramasse. Le combat ordinaire garde la couleur de l'étage.
        /// </summary>
        private static bool GridKindHue(int k, out Color hue)
        {
            switch (k)
            {
                case 3: case 8: case 14: hue = UiKit.Hex(0xb03426); return true;             // élite, Gardien, Porte
                case 4: hue = UiKit.Hex(0x2f56a0); return true;                              // événement
                case 5: hue = UiKit.Hex(0x8fa3b5); return true;                              // nuée
                case 6: case 10: case 11: case 13: case 17: case 20: hue = UiKit.Hex(0xd0921f); return true; // coffre, Sacre, Cloche, Christ, Trésor, clé
                case 9: hue = UiKit.Hex(0xa58fd0); return true;                              // zone secrète
                case 12: hue = UiKit.Hex(0x8e2f3f); return true;                             // autel
                case 15: hue = UiKit.Hex(0x8a5a34); return true;                             // le Bras droit
                case 16: hue = UiKit.Hex(0x3f8f8a); return true;                             // la Repousse
                case 18: hue = UiKit.Hex(0x7f9a55); return true;                             // Conclave
                case 19: hue = UiKit.Hex(0xb84a7a); return true;                             // fête foraine
                default: hue = UiKit.Hex(0xd9a08c); return false;                            // combat, départ, hôtel, face cachée
            }
        }

        /// <summary>Le fond d'une case : sombre tant que la table ne la voit pas, claire ensuite, grise une fois traversée ; toujours à la couleur de sa sorte.</summary>
        private static Color GridCaseColor(F.GridCaseV c, Color region)
        {
            bool own = GridKindHue(c.kind, out Color hue);
            if (c.kind == 0 || !c.seen) return own ? Color.Lerp(GridBack, hue, 0.62f) : Color.Lerp(GridBack, region, 0.4f);
            if (c.kind == 1 || c.kind == 7) return c.done ? GridDonePaper : GridSeenPaper;    // le départ et l'hôtel restent en papier
            return Color.Lerp(c.done ? GridDonePaper : GridSeenPaper, hue, c.done ? 0.14f : own ? 0.46f : 0.34f);
        }

        private Image GridBox(Transform parent, Color c, string name)
        {
            Image im = Img(parent, "__aucun", name);
            im.sprite = null;
            im.color = c;
            return im;
        }

        /// <summary>Un cadre de couleur autour d'une case (quatre traits).</summary>
        private void GridFrame(Transform top, float s, Color col, float px)
        {
            // le cadre de l'intro : un seul trait aux coins ronds, tracé à la main (Resources/Ui/case_cadre, blanc, teinté ici)
            Sprite hand = _art != null ? _art.Ui("case_cadre") : null;
            if (hand != null)
            {
                Image f = Img(top, "case_cadre", "Cadre");
                f.color = col; f.raycastTarget = false;
                float side = (s - px) * 128f / 112f;
                Local(f.rectTransform, 0, 0, side, side);
                return;
            }
            Image a = GridBox(top, col, "Cadre haut"); Local(a.rectTransform, 0, -s * 0.5f + px * 0.5f, s, px);
            Image b = GridBox(top, col, "Cadre bas"); Local(b.rectTransform, 0, s * 0.5f - px * 0.5f, s, px);
            Image c = GridBox(top, col, "Cadre gauche"); Local(c.rectTransform, -s * 0.5f + px * 0.5f, 0, px, s);
            Image d = GridBox(top, col, "Cadre droit"); Local(d.rectTransform, s * 0.5f - px * 0.5f, 0, px, s);
        }

        private static string GridAnnKey(F.GridAnnounceV a) => a.x + "," + a.y + "," + a.val + "," + a.by + "," + a.step;

        /// <summary>Le nom du lieu d'une case : aux étages, tout l'étage porte le même nom.</summary>
        private static string GridRegionName(F.GridV g, int region)
            => g != null && g.floors > 1 && !string.IsNullOrEmpty(g.floorName) ? g.floorName : GridRegionNames[Mathf.Clamp(region, 0, 6)];

        /// <summary>Un cadre de couleur autour d'un rectangle (quatre traits).</summary>
        private void GridFrameRect(Transform top, float w, float h, Color col, float px)
        {
            Image a = GridBox(top, col, "Cadre haut"); Local(a.rectTransform, 0, -h * 0.5f + px * 0.5f, w, px);
            Image b = GridBox(top, col, "Cadre bas"); Local(b.rectTransform, 0, h * 0.5f - px * 0.5f, w, px);
            Image c = GridBox(top, col, "Cadre gauche"); Local(c.rectTransform, -w * 0.5f + px * 0.5f, 0, px, h);
            Image d = GridBox(top, col, "Cadre droit"); Local(d.rectTransform, w * 0.5f - px * 0.5f, 0, px, h);
        }

        private Color GridAuthorColor(F.FlowView f, int by)
        {
            if (by == -1) return UiKit.Ink;
            if (by == -2) return GridGold;
            if (by == -3) return UiKit.Red;
            F.SeatV s = f.seats.FirstOrDefault(x => x.player == by);
            return s != null ? ClassInk(s.classId) : UiKit.Ink;
        }

        private string GridAuthorName(F.FlowView f, int by, int me)
            => by == -1 ? "De source sûre" : by == -2 ? "Le Christ cosmique" : by == -3 ? "Toi seul l'as vu" : ClueName(f, by, me);

        /// <summary>Ce qui change l'écran de la carte (pour ne le redessiner que quand il le faut).</summary>
        private static string GridSignature(F.FlowView f)
        {
            F.GridV g = f.grid;
            var sb = new StringBuilder();
            sb.Append(g.floor).Append('/').Append(g.n).Append('x').Append(g.rows).Append('/').Append(g.theme).Append(g.seesAround ? 'v' : '-').Append(g.ballReady ? 'b' : '-').Append(g.announceWaiting ? 'a' : '-').Append(g.conclave ? 'C' : '-').Append('|');
            sb.Append(g.x).Append(',').Append(g.y).Append('|').Append(g.steps).Append('|').Append(g.chief).Append('|').Append(g.since).Append('|').Append(g.doorMoves)
              .Append('|').Append(g.lantern).Append('|').Append(g.placeId).Append('|').Append(g.title).Append('|').Append(g.acked).Append('|').Append(g.dime).Append(g.fog)
              .Append('|').Append(g.outgoing).Append('|').Append(g.lostArm).Append('|').Append(g.doorX).Append(',').Append(g.doorY).Append('|');
            foreach (int x in g.votes) sb.Append(x).Append(',');
            sb.Append('|');
            foreach (int d in g.dirs) sb.Append(d);
            sb.Append('|').Append(g.announces.Count).Append(':');
            foreach (F.GridAnnounceV a in g.announces) sb.Append(a.old ? 'o' : 'n');
            sb.Append('|').Append(g.facts.Count).Append('|').Append(g.lines.Count).Append('|').Append(g.options.Count).Append('|');
            foreach (F.SeatV s in f.seats) sb.Append(s.ready ? '1' : '0').Append(s.prison ? 'p' : '-');
            sb.Append('|').Append(g.cases.Count(c => c.kind != 0)).Append('/').Append(g.cases.Count(c => c.done)).Append('|');
            foreach (F.GridCoupV c in g.coups) { sb.Append(c.can ? '1' : '0').Append(c.used ? 'u' : '-').Append(c.left).Append(c.aim); foreach (int d in c.dirs) sb.Append(d); sb.Append(','); }
            sb.Append('|').Append(g.cases.Count(c => c.rigged)).Append('/').Append(g.cases.Count(c => c.trap));
            sb.Append('|').Append(f.doorMoveLeft ? 'P' : '-').Append(f.detourLeft ? 'D' : '-').Append(g.detourWant).Append('/').Append(g.detourTook).Append(f.secret != null ? f.secret.whisperEye : -9);   // « Déplacer la Porte », « Détourner la table » : la ligne de la table, l'anneau du Murmure
            sb.Append('|').Append(DebugForceMyDir);   // tests : la direction montrée comme choisie (sinon l'écran n'était pas redessiné)
            // le Chef tranche, « Je conteste ! », les sabotages de la partie à côté des yeux (13 décembre au soir)
            sb.Append('|').Append(g.chiefDecides ? 'T' : 't').Append(g.routeWaiting ? 'r' : '-').Append(g.canContest ? 'c' : '-').Append(g.contestUsed ? 'u' : '-')
              .Append(g.contest != null ? g.contest.by : -1).Append('/').Append(g.sabotagesLeft)
              .Append('|').Append(g.ringHolder).Append(g.ringLeft).Append(g.ringUsed ? 'u' : '-').Append(g.canRing ? 'a' : '-');
            return sb.ToString();
        }

        // ------------------------------------------------------------------ l'écran

        private void DrawGridV2(PlayerView v, F.FlowView f)
        {
            F.GridV g = f.grid;
            int me = v.playerId;
            var phase = (F.FlowPhase)f.phase;
            string key = f.phase + "|" + g.floor + "|" + g.steps + "|" + g.chief + "|" + g.since;
            if (key != _gridKey) { _gridKey = key; _gridElectPick = -2; }
            DebugBallShown = false; DebugBallWaits = false; DebugBallTroubled = false; DebugBallNumber = -1; DebugBallHint = false; DebugBallLeft = -1; DebugCompass = false; DebugCompassCall = false; DebugCompassCount = "";
            // la boule troublée : le trouble part à l'instant où un autre Chef la lit ; le possédé garde en tête qu'elle l'était, pour la voir violette
            if (phase != F.FlowPhase.Lantern) _gridFogWas = g.fog;
            DebugGridPhase = phase.ToString();
            DebugGridDirs = 0; DebugGridCoups = 0; DebugGridAnnounces = 0; DebugGridSabDirs = 0; DebugGridRigged = 0; DebugGridCoupsDone = 0; DebugGridSabLeft = -1; DebugGridSeals = 0; DebugGridDoorButton = ""; DebugGridDoorLine = ""; DebugGridDetourButton = ""; DebugGridDetourLine = ""; DebugDetourSigns = ""; DebugGridSixCoups = false; DebugGridSabDrops = -1;
            DebugContestButton = ""; DebugContestLabel = ""; DebugRouteLine = "";   // chez le Chef, ni bouton ni ligne d'un écran d'avant (6e passage)
            PaperBack(_phase);
            // le Christ cosmique dans sa chambre, en plein écran (10 déc. au soir) ; sans ses images, la carte reste
            if (DrawChrist(v, f)) return;
            // les autres lieux de la carte aussi (Loïc, 10 déc. au soir : « change toutes ces interfaces ») : CombatScreen.MapScenes.cs
            if (DrawMapScene(v, f)) return;
            // La table (9 déc., identité des écrans hors combat) : la carte et la feuille du Chef sont deux feuilles posées sur une table sombre.
            // Sans l'image (Resources/Decors/table_carte), le papier nu reste.
            // Le livre (10 déc., demande de Loïc : « que la map de l'intro soit la même dans le jeu ») : la double page de l'intro, le plateau
            // sur la page de gauche, ce qu'il faut faire sur la page de droite. Sans l'image (Resources/Decors/livre_carte), la table reste.
            bool book = SceneBack(_phase, "livre_carte");
            bool table = !book && SceneBack(_phase, "table_carte");
            // La Nuit : quand elle est tombée, tout le papier s'assombrit ; les trois derniers pas avant elle, le compte passe au rouge.
            // (retirée le 10 décembre à la demande de Loïc : g.night vaut 0 et rien ne s'affiche ; le test peut encore la forcer, DebugGridNightAt)
            int nightAt = DebugGridNightAt >= 0 ? DebugGridNightAt : g.night;
            int nightLeft = nightAt > 0 ? nightAt - g.steps : 999;
            bool nightOn = nightAt > 0 && nightLeft <= 0;
            DebugGridNight = nightOn;
            if (nightOn)
            {
                Image nv = GridBox(_phase, new Color(0.10f, 0.11f, 0.22f, 0.34f), "Nuit"); // à 0,18 (espace linéaire) le papier ne passait que de 215 à ~200 : on ne voyait pas la Nuit
                PlaceTL(nv.rectTransform, -200f, 66f, StageW + 400f, StageH + 400f);
                nv.raycastTarget = false;
            }

            // À gauche : le nom de l'étage, où en est la marche, puis le plateau.
            bool floors = g.floors > 1;
            float cell = GridSide / GridSpan(g);
            _gridCellNow = cell; _gridOriginNow = GridOrigin(g, GridX0, GridY0, cell);
            string place = floors && !string.IsNullOrEmpty(g.floorName) ? Caps(g.floorName) : "LE PARADIS";
            TextMeshProUGUI head = Txt(_phase, place, 34, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 4);
            head.enableAutoSizing = true; head.fontSizeMin = 22; head.fontSizeMax = 44;
            head.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceTL(head.rectTransform, GridX0, 80f, 400f, 56f);
            Gothic(head, floors && !string.IsNullOrEmpty(g.floorName) ? g.floorName : "Le Paradis");
            string region = g.cases.Where(c => c.x == g.x && c.y == g.y).Select(c => GridRegionNames[Mathf.Clamp(c.region, 0, 6)]).FirstOrDefault() ?? "";
            bool darkNote = f.possessed || (floors && g.seesAround);
            DebugGridDarkNote = darkNote;
            // (24 décembre, polissage) le pas, l'Éveil et l'étage sont déjà dans la barre du haut et sous le plateau : la ligne « Pas 5 · … » ne
            // redit plus rien. À droite du nom du lieu, un seul mot : les cases sombres, ou le tribunal qui attend.
            bool brief = floors && nightAt <= 0;
            if (!brief && darkNote)
            {
                // le possédé voit toute la carte, le Chef les cases autour : un mot dit ce que veulent dire les cases sombres (Loïc s'y est trompé sur une capture)
                TextMeshProUGUI dark = Txt(_phase, "cases sombres : toi seul les vois", 14, CountGrey, false, TextAlignmentOptions.MidlineRight);
                dark.fontStyle = FontStyles.Italic;
                dark.enableAutoSizing = true; dark.fontSizeMin = 11; dark.fontSizeMax = 14;
                dark.textWrappingMode = TextWrappingModes.NoWrap;
                PlaceTL(dark.rectTransform, GridX0 + 556f, 134f, GridSide - 556f, 26f);
            }
            // un tribunal à chaque fin d'étage (Loïc, 14 décembre) : juste après la Porte, avant de monter ; rien au dernier étage (derrière la Porte, Melchisédech)
            string trib = floors && g.tribunalEveryFloor ? (g.floor < g.floors - 1 ? "  ·  tribunal à la fin de l'étage" : "")
                : floors ? (g.floor < g.tribunalFloor ? "  ·  tribunal à l'étage " + (g.tribunalFloor + 1) : "") : (g.tribunalDone ? "" : "  ·  tribunal au pas " + g.tribunalAt);
            string status = "Pas " + g.steps + (nightAt <= 0 ? "" : "  ·  " + (nightOn ? "la Nuit est tombée" : nightLeft <= 3 ? "la Nuit tombe dans " + nightLeft + " pas" : "la Nuit tombe au pas " + nightAt)) + trib;
            DebugGridStatus = status;
            string beside = darkNote ? "Cases sombres : toi seul les vois" : trib.Length > 0 ? "Tribunal à la fin de l'étage" : "Dernier étage";
            if (brief && !darkNote && trib.Length > 0 && !g.tribunalEveryFloor) beside = "Tribunal à l'étage " + (g.tribunalFloor + 1);
            TextMeshProUGUI st = Txt(_phase, brief ? beside : status, 20, nightLeft <= 3 ? UiKit.Red : UiKit.Ink, nightLeft <= 3, TextAlignmentOptions.MidlineLeft);
            st.enableAutoSizing = true; st.fontSizeMin = 13; st.fontSizeMax = 20;
            st.textWrappingMode = TextWrappingModes.NoWrap;
            if (brief)
            {
                st.alignment = TextAlignmentOptions.MidlineRight; st.fontStyle = FontStyles.Italic;
                PlaceTL(st.rectTransform, GridX0 + 410f, 94f, GridSide - 410f, 32f);
            }
            else PlaceTL(st.rectTransform, GridX0, 132f, darkNote ? 544f : GridSide, 30f);
            TipOnText(st.rectTransform, "La marche", nightAt <= 0
                ? (floors && trib.Length > 0 ? "Derrière la Porte, un tribunal, puis l'étage suivant. " : "") + "Plus la table marche, plus les anges sont forts, et Melchisédech aussi."
                : floors
                ? "Plus la table marche, plus les anges sont forts. Au pas " + g.night + " de l'étage, la Nuit tombe : le gardien de la Porte vient à vous, plus fort."
                : "Plus la table marche, plus les anges sont forts. Au pas " + g.night + ", la Nuit tombe : Melchisédech vient à vous, plus fort.");
            GridBoard(_phase, v, f, GridX0, GridY0, cell, phase == F.FlowPhase.GrandMap);
            GridPips(_phase, GridX0 + GridSide + 14f, GridY0 - 30f, DebugGridNightAt >= 0 ? DebugGridNightAt : g.night, g.steps, nightOn);
            if (floors) GridFloors(_phase, g, GridX0, GridY0 + GridSide + 28f, GridSide);
            else GridLegend(_phase, GridX0, GridY0 + GridSide + 38f, GridSide);
            FeltPen(_phase, f, GridX0 + 40f, GridY0 - 42f); // couché au-dessus du plateau, à gauche des empreintes (elles commencent à x 375 au plus tôt)
            if (DebugGridPips == 0) GridAwake(_phase, g, GridY0 - 42f); else DebugGridAwake = "";   // la Nuit forcée par un essai garde ses empreintes

            // À droite : ce qu'il faut faire maintenant. Le titre s'écrit dans l'écriture gothique des cartes, comme au tribunal et au Conseil
            // (plain : le même en minuscules ; title, en capitales, reste ce que lisent les tests). subTip : la règle entière, au survol de la ligne.
            string title, sub, plain = null, subTip = null;
            switch (phase)
            {
                case F.FlowPhase.GrandMap:
                    title = "OÙ ALLER ?"; plain = "Où aller ?";
                    // « Le Chef tranche » (Loïc, 13 décembre au soir : « aller met ça ») : plus de vote, le Chef choisit seul ; les autres parlent et peuvent contester
                    // l'anneau de commandement du Diable (fête foraine) : allumé, son porteur choisit seul, sans vote
                    if (g.ringHolder >= 0 && g.ringLeft > 0)
                    {
                        sub = g.ringHolder == me ? "Ton anneau commande : clique une direction, la table part tout de suite. On ne vote plus, encore " + g.ringLeft + " fois."
                            : "L'anneau du Diable commande : " + SeatName(g.ringHolder) + " choisit seul la direction, encore " + g.ringLeft + " fois. Dites-lui ce que vous en pensez.";
                        break;
                    }
                    if (g.chiefDecides && g.chief >= 0)
                    {
                        sub = g.chief == me ? "Tu tranches seul : clique une direction."
                            : g.seesAround ? "Le Chef choisit seul la direction. Pousse-le où tu veux, sans te trahir."
                            : "Le Chef choisit seul la direction. Son chiffre peut se contester.";
                        subTip = "Le Chef choisit seul où va la table. S'il est trop lent (" + F.ArcanaGame.RouteSeconds + " s après son annonce), la table élit un autre Chef."
                            + (g.contestOn ? " « Je conteste ! », une fois par étage : la boule s'affiche pour tous. S'il a menti, le Chef tombe ; sinon, celui qui conteste perd " + g.contestHurt + " PV." : "");
                        break;
                    }
                    // aux étages, seul le Chef voit les cases autour (décision de Loïc du 9 décembre) : chacun lit ce que ça change pour lui
                    sub = !floors ? "Chacun montre une direction. À égalité, le Chef tranche."
                        : g.chief == me ? "Toi seul vois les cases autour : dis-le à la table. À égalité, tu tranches."
                        : g.seesAround ? "Tu vois toute la carte : ne te trahis pas. Chacun montre une direction."
                        : "Seul le Chef voit les cases autour. La majorité l'emporte.";
                    break;
                case F.FlowPhase.Election:
                    if (g.conclave)
                    {
                        // le Conclave (Chef de l'étage, 13 décembre au soir) : on revote pour le Chef en place, rééligible ; les votes seront lus en clair
                        title = "LE CONCLAVE"; plain = "Le Conclave";
                        sub = "On revote pour le Chef de l'étage. Votez pour lui pour le garder. Les votes seront lus.";
                        subTip = F.ArcanaGame.ConclaveRules + " On ne vote pas pour soi ; on peut voter blanc. Les votes sont lus par tous.";
                        break;
                    }
                    title = "QUI SERA CHEF ?"; plain = "Qui sera Chef ?";
                    // Loïc, 13 décembre : « c'est vraiment laid, rends ça beau » ; une ligne courte, la règle entière au survol
                    sub = g.chiefPerFloor ? "Il sera Chef pour tout l'étage, jusqu'à la Porte. Lui seul verra les cases autour. Vote secret."
                        : floors ? "Lui seul lira la boule et verra les cases autour. Vote secret." : "Lui seul lira la boule de voyance. Vote secret.";
                    subTip = g.chiefPerFloor ? string.Join(" ", F.ArcanaGame.ChiefRules) + " On ne vote pas pour soi" + (g.outgoing >= 0 ? ", ni pour le Chef sortant" : "") + ". Le vote est secret."
                        : "Le Chef lit seul la boule : le nombre de pas jusqu'à la Porte" + (floors ? ". Lui seul voit les cases autour" : "") + ". On ne vote pas pour soi" + (g.outgoing >= 0 ? ", ni pour le Chef sortant" : "") + ". Vote secret.";
                    break;
                case F.FlowPhase.Lantern:
                    title = "LA BOULE DE VOYANCE"; plain = "La boule de voyance";
                    sub = g.lantern >= 0 ? "Toi seul vois ce chiffre. Dis la vérité, ou autre chose."
                        : g.ballReady ? "Tu es le Chef. Toi seul liras le chiffre, puis tu annonces ce que tu veux."
                        : GridAuthorName(f, g.chief, me) + " lit la boule. Lui seul voit le chiffre : écoutez ce qu'il annonce.";
                    break;
                case F.FlowPhase.Place:
                    title = Caps(g.title); plain = g.title;
                    sub = g.text;
                    break;
                default:
                    title = Caps(g.title); plain = g.title;
                    sub = "";
                    break;
            }
            DebugGridTitle = title;
            TextMeshProUGUI tt = Txt(_phase, title, 38, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 3);
            tt.enableAutoSizing = true; tt.fontSizeMin = 22; tt.fontSizeMax = 38;
            PlaceTL(tt.rectTransform, GridRx, 82f, 740f, 50f); // s'arrête avant l'« onglet sombre » du possédé (x 1708 à 1904, y 82 à 126)
            if (!string.IsNullOrEmpty(plain)) { Gothic(tt, plain); tt.fontSizeMax = 46; }
            if (!string.IsNullOrEmpty(sub))
            {
                TextMeshProUGUI sb = Txt(_phase, sub, 21, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                sb.fontStyle = FontStyles.Italic;
                sb.textWrappingMode = TextWrappingModes.Normal;
                sb.enableAutoSizing = true; sb.fontSizeMin = 14; sb.fontSizeMax = 21;
                PlaceTL(sb.rectTransform, GridRx, 132f, GridRw - 20f, 60f);
                if (subTip != null)
                {
                    // la boîte suit la ligne écrite (une ligne) : la bulle ne s'ouvre pas sous les cartes
                    sb.rectTransform.sizeDelta = new Vector2(Mathf.Min(GridRw - 20f, sb.Measure(sub).x + 8f), 30f);
                    PlaceTL(sb.rectTransform, GridRx, 134f, sb.rectTransform.sizeDelta.x, 30f);
                    TipOnText(sb.rectTransform, "Le Chef", subTip);
                }
            }
            // l'élection : les cartes des héros portent les noms et qui a voté, la rangée des joueurs se retire (elle redisait la même chose)
            bool electCards = phase == F.FlowPhase.Election && GridElectStage;
            // l'avis « Le Chef de l'étage » (13 décembre au soir) prend toute la page de droite : quatre lignes à lire avant la première élection
            bool chiefInfo = phase == F.FlowPhase.MapInfo && GridChiefInfo(g);
            chiefInfo |= phase == F.FlowPhase.MapInfo && GridMoleInfo(g);   // l'avis de la Taupe, au tout début : la page entière aussi
            if (electCards || chiefInfo) GridCrownTrack(g); else GridSeats(f, g, me);
            switch (phase)
            {
                case F.FlowPhase.GrandMap: GridMoveZone(f, g, me); break;
                case F.FlowPhase.Election: GridElectZone(f, g, me); break;
                case F.FlowPhase.Lantern: GridLanternZone(f, g, me); break;
                case F.FlowPhase.Place: GridPlaceZone(f, g, me); break;
                default: GridInfoZone(f, g, me); break;
            }
            if (!chiefInfo) GridSaid(f, g, me);   // les avis du début : rien n'a encore été dit
            // l'anneau du Diable après les annonces : leurs lignes cliquables couvrent toute la largeur et prenaient le clic du bouton ALLUMER (PC, 19 décembre)
            if (phase == F.FlowPhase.GrandMap) GridRing(f, g, me);
            GridBottom(f, g, me);
            if (table) GridTableToys();
        }

        /// <summary>La rangée des joueurs : signe, nom, couronne du Chef, pastille « a répondu ».</summary>
        private void GridSeats(F.FlowView f, F.GridV g, int me)
        {
            GridCrownTrack(g);
            // à l'encre (pièces de pagekit.js) : pas de billet ni de cadre, un trait sous la rangée ; le lavis jaune n'apparaît qu'au nouveau Chef
            bool ink = GridInk;
            Color rest = ink ? new Color(1f, 1f, 1f, 0f) : GridSeenPaper, flash = ink ? Color.white : UiKit.Ochre;
            for (int i = 0; i < f.seats.Count; i++)
            {
                F.SeatV s = f.seats[i];
                float cx = GridSeatX(i);
                Image chip = ink ? Img(_phase, "lavis_jaune", "Joueur " + s.name) : GridBox(_phase, GridSeenPaper, "Joueur " + s.name);
                if (ink) chip.color = rest;
                Place(chip.rectTransform, cx, 226f, 222f, 56f);
                if (!ink) UiKit.InkOutline(chip.gameObject, 2f);
                Image sign = Img(chip.transform, "signe_" + s.classId, "Signe");
                Local(sign.rectTransform, -86f, 0f, ink ? 44f : 40f, ink ? 44f : 40f);
                if (s.prison) CellBadge(chip.transform, -86f, 0f, ink ? 44f : 40f, true);
                float bars = s.prison ? 5f : 0f; // la grille va jusqu'au bord de son image, l'écusson non : le nom s'écarte d'autant (revue 46)
                bool chief = g.chief == s.player;
                TextMeshProUGUI nm = Txt(chip.transform, ClueName(f, s.player, me), 19, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
                nm.enableAutoSizing = true; nm.fontSizeMin = 14; nm.fontSizeMax = 21;
                string word = s.prison ? "en prison" : s.lostArm ? "sans bras" : ""; // la couronne dit « Chef » : le mot n'est plus écrit dessous
                Local(nm.rectTransform, (chief ? -9f : 10f) + bars * 0.5f, word.Length > 0 ? -11f : 0f, (chief ? 106f : 144f) - bars, 28f);
                if (word.Length > 0)
                {
                    TextMeshProUGUI tag = Txt(chip.transform, word, 16, CountGrey, false, TextAlignmentOptions.MidlineLeft);
                    Local(tag.rectTransform, -6f + bars, 14f, 112f, 22f);
                }
                if (chief)
                {
                    Image crown = Img(chip.transform, "picto_couronne", "Chef");
                    Local(crown.rectTransform, 67f, 0f, 27f, 27f); // de l'air entre le nom et la couronne
                    // un Chef vient d'être élu : la couronne tombe sur son nom, son billet s'éclaire un instant (même si l'écran se redessine entre-temps)
                    float since = Now - _gridCrownAt;
                    if (since >= 0f && since < CrownPop)
                    {
                        RectTransform crt = crown.rectTransform;
                        Image paper = chip;
                        float t0 = _gridCrownAt;
                        _fezAnim.Add(now =>
                        {
                            if (crt == null || paper == null) return false;
                            float u = Mathf.Clamp01((now - t0) / CrownPop);
                            float drop = 1f - Mathf.Pow(1f - Mathf.Clamp01(u / 0.55f), 3f);
                            float k = Mathf.Lerp(2.6f, 1f, drop) + (u > 0.55f ? Mathf.Sin((u - 0.55f) / 0.45f * Mathf.PI) * 0.18f : 0f);
                            crt.localScale = new Vector3(k, k, 1f);
                            paper.color = Color.Lerp(flash, rest, Mathf.Clamp01(u * 1.2f));
                            if (u >= 1f) { crt.localScale = Vector3.one; paper.color = rest; return false; }
                            return true;
                        });
                    }
                }
                Image p = Img(chip.transform, ink ? (s.ready ? "coche_encre" : "attente_encre") : s.ready ? "pastille_pret" : "pastille_attente", "Prêt");
                Local(p.rectTransform, 94f, 0f, 24f, 24f);
            }
            if (ink && f.seats.Count > 0)
            {
                Image line = Img(_phase, "souligne_encre", "Trait sous les joueurs");
                PlaceTL(line.rectTransform, GridRx, 260f, GridRw - 20f, 8f);
            }
        }

        /// <summary>Un nouveau Chef (pas au premier affichage, ni quand le siège se vide) : on note l'heure, la couronne tombera sur son nom.
        /// Aussi pendant l'élection, où la rangée n'est pas dessinée : sinon le premier Chef de la partie n'aurait pas sa couronne.</summary>
        private void GridCrownTrack(F.GridV g)
        {
            if (g.chief == _gridCrownFor) return;
            bool pop = _gridCrownFor != -99 && g.chief >= 0;
            _gridCrownFor = g.chief;
            if (pop) { _gridCrownAt = Now; DebugGridCrowns++; Sfx.Play("vote_resultat", 0.6f, 1.0f); }
        }

        private static float GridSeatX(int i) => GridRx + 111f + i * 232f;

        private void GridSigns(IEnumerable<F.SeatV> who, float cx, float cy, float size)
        {
            List<F.SeatV> list = who.ToList();
            for (int k = 0; k < list.Count; k++)
            {
                Image sg = Img(_phase, "signe_" + list[k].classId, "Vote de " + list[k].name);
                Place(sg.rectTransform, cx + (k - (list.Count - 1) * 0.5f) * (size + 4f), cy, size, size);
            }
        }

        // ------------------------------------------------------------------ 20 : la direction

        private void GridMoveZone(F.FlowView f, F.GridV g, int me)
        {
            if (GridInk) { GridMoveRose(f, g, me); return; }
            Vector2[] pos = { new Vector2(1415f, 372f), new Vector2(1670f, 505f), new Vector2(1415f, 560f), new Vector2(1160f, 505f) };
            int mine = me >= 0 && me < g.votes.Count ? g.votes[me] : -2;
            for (int d = 0; d < 4; d++)
            {
                int dd = d;
                bool can = g.dirs.Contains(d) && GridCanRoute(g, me);
                F.GridCaseV to = g.cases.FirstOrDefault(c => c.x == g.x + GridDx[dd] && c.y == g.y + GridDy[dd]);
                string cap = !g.dirs.Contains(d) || to == null ? "le bord de la carte" : to.done ? "déjà traversée" : to.kind == 0 ? (g.floors > 1 && !g.seesAround ? "seul le Chef la voit" : "face cachée") : GridKindName(to.kind);
                Button b = KitButton(_phase, mine == d ? "bouton_jaune" : "bouton_creme", GridDirNames[d], pos[d].x, pos[d].y, 220f, 76f, 24f, UiKit.Ink,
                    can ? () => PlayFlow(FK.MapMove, dd) : (Action)null);
                if (!can) b.interactable = false;
                else { DebugTarget("grid:dir" + d, b.targetGraphic); DebugGridDirs++; }
                TextMeshProUGUI ct = Txt(_phase, cap, 18, can ? UiKit.Ink : CountGrey, false);
                ct.fontStyle = FontStyles.Italic;
                ct.enableAutoSizing = true; ct.fontSizeMin = 12; ct.fontSizeMax = 18;
                Place(ct.rectTransform, pos[d].x, pos[d].y + 52f, 240f, 24f);
                GridSigns(f.seats.Where(s => s.player < g.votes.Count && g.votes[s.player] == dd), pos[d].x, pos[d].y + 80f, 26f);
            }
            TextMeshProUGUI hint = Txt(_phase, mine >= 0 ? "Tu montres le " + GridDirNames[mine].ToLowerInvariant() + ".\nTu peux encore changer." : "Clique une direction,\nou une case voisine.", 16, CountGrey, false);
            hint.fontStyle = FontStyles.Italic;
            Place(hint.rectTransform, 1415f, 494f, 236f, 44f);
        }

        // ------------------------------------------------------------------ 21 : l'élection

        private void GridElectZone(F.FlowView f, F.GridV g, int me)
        {
            if (GridElectStage) { GridElectCards(f, g, me); return; }
            if (GridInk) { GridElectSeals(f, g, me); return; }
            F.SeatV mine = f.seats.FirstOrDefault(s => s.player == me);
            bool voted = mine != null && mine.ready;
            for (int i = 0; i < f.seats.Count; i++)
            {
                F.SeatV s = f.seats[i];
                float cx = GridSeatX(i);
                Image sign = Img(_phase, "signe_" + s.classId, "Candidat " + s.name);
                Place(sign.rectTransform, cx, 352f, 72f, 72f);
                bool can = s.player != me && s.player != g.outgoing;
                if (!can)
                {
                    sign.color = new Color(1f, 1f, 1f, 0.4f);
                    TextMeshProUGUI no = Txt(_phase, s.player == me ? "toi" : "Chef sortant", 18, CountGrey, false);
                    no.fontStyle = FontStyles.Italic;
                    Place(no.rectTransform, cx, 430f, 210f, 30f);
                    continue;
                }
                int target = s.player;
                bool picked = voted && _gridElectPick == target;
                Button b = KitButton(_phase, picked ? "bouton_jaune" : "bouton_creme", picked ? "MON VOTE" : "VOTER", cx, 430f, 200f, 64f, 21f, UiKit.Ink,
                    voted ? (Action)null : () => { _gridElectPick = target; PlayFlow(FK.Elect, target); });
                if (voted) b.interactable = false;
                else DebugTarget("grid:elect" + target, b.targetGraphic);
            }
            bool blank = voted && _gridElectPick == -1;
            Button w = KitButton(_phase, blank ? "bouton_jaune" : "bouton_creme", "VOTE BLANC", 1415f, 520f, 260f, 60f, 20f, UiKit.Ink,
                voted ? (Action)null : () => { _gridElectPick = -1; PlayFlow(FK.Elect, -1); });
            if (voted) w.interactable = false;
            else DebugTarget("grid:elect-1", w.targetGraphic);
            int n = f.seats.Count(s => s.ready);
            WaitLine(_phase, (voted ? "Tu as voté. " : "Clique « Voter » sous un autre joueur. ") + n + " vote" + (n > 1 ? "s" : "") + " sur " + f.seats.Count + ".", 606f, 1415f, 900f);
        }

        // ------------------------------------------------------------------ 22 : la boule de voyance

        /// <summary>Pour le test : la boule est à l'écran, elle attend le clic du Chef, la brume est violette (troublée, vue du possédé),
        /// le chiffre qu'elle montre (-1 : rien), le nombre de fois où elle s'est éclairée, le nombre de chiffres que le Chef peut annoncer.</summary>
        public bool DebugBallShown, DebugBallWaits, DebugBallTroubled;
        public int DebugBallNumber = -1, DebugBallReveals, DebugBallSays;
        private string _ballRevealKey = "";
        private float _ballRevealAt = -100f;
        private bool _gridFogWas;
        private const float BallPop = 0.9f;

        /// <summary>Demande de Loïc (9 décembre) : « une espèce d'animation de boule de voyance que le joueur doit cliquer dessus pour que ça lui
        /// dise le nombre de cases qui le sépare de la porte ». Le Chef touche la boule (MapAck), elle s'éclaire pour lui seul, puis il annonce
        /// ce qu'il veut à la table. Les autres voient le Chef penché dessus, sans le chiffre.</summary>
        private void GridLanternZone(F.FlowView f, F.GridV g, int me)
        {
            bool chief = g.chief == me;
            bool troubled = f.possessed && !chief && (_gridFogWas || g.fog);
            PagePlate(PnViolet);   // l'enluminure violette derrière la boule (CombatScreen.Compass.cs)
            DebugBallShown = true; DebugBallWaits = g.ballReady; DebugBallNumber = g.lantern; DebugBallTroubled = troubled; DebugBallSays = 0;
            if (g.lantern < 0)
            {
                if (g.ballReady)
                {
                    // le Chef : la boule attend son clic (les rayons battent, elle respire)
                    const float size = 290f;
                    RectTransform ball = GridBall(_phase, 1415f, 450f, size, true, -1, false);
                    Image hit = GridBox(ball, new Color(1f, 1f, 1f, 0f), "Toucher la boule");
                    Local(hit.rectTransform, 0f, -BallGlassY * size, 0.72f * size, 0.72f * size);
                    MakeClickable(hit, () => PlayFlow(FK.MapAck));
                    DebugTarget("grid:ball", hit);
                    BallHint(() => PlayFlow(FK.MapAck));
                    // le décompte, sous la boule (ses rayons s'arrêtent vers y 607 quand elle respire ; « Annonces » commence à y 663)
                    TextMeshProUGUI left = Txt(_phase, "", 20, UiKit.Cream, true, TextAlignmentOptions.Center);
                    left.textWrappingMode = TextWrappingModes.NoWrap;
                    left.enableAutoSizing = true; left.fontSizeMin = 14; left.fontSizeMax = 20;
                    Place(left.rectTransform, 1415f, 618f, 520f, 28f);
                    BallCountdown(g, left, "Encore {0} s, sinon " + TimeoutWho(f) + ".");
                    return;
                }
                GridBall(_phase, 1415f, 430f, 260f, false, -1, troubled);
                string wait = troubled ? "Tu as troublé la boule : elle ment de 2 pas à ce Chef, sans qu'il le sache."
                    : g.ballWaiting ? "Le Chef doit cliquer la boule, puis annoncer un chiffre à la table." : "Le Chef a lu la boule. La table attend son annonce.";
                TextMeshProUGUI wl = WaitLine(_phase, wait, 600f, GridRx + PnW * 0.5f, PnW - 70f);
                wl.color = UiKit.Cream;
                if (g.ballWaiting || g.announceWaiting) BallCountdown(g, wl, wait + " Encore {0} s, sinon " + TimeoutWho(f) + ".");
                return;
            }
            // le Chef a touché la boule : le chiffre s'allume (une seule fois par lecture, même si l'écran se redessine entre-temps)
            string key = g.floor + ":" + g.totalSteps + ":" + g.x + "," + g.y + ":" + g.doorMoves + ":" + g.chief;
            if (key != _ballRevealKey) { _ballRevealKey = key; _ballRevealAt = Now; DebugBallReveals++; Sfx.Play("vote_resultat", 0.7f, 1.25f); }
            GridBall(_phase, 1108f, 466f, 270f, false, g.lantern, false);
            // le chiffre est écrit en grand dans la boule : la ligne qui le répétait est partie (24 décembre), les boutons ont pris sa place
            TextMeshProUGUI l2 = Txt(_phase, "Ce que tu annonces à la table :", 24, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
            l2.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceTL(l2.rectTransform, 1270f, 312f, 560f, 34f);
            // on ne peut pas être plus loin que d'un coin à l'autre : 12 pas sur une carte de 7 sur 7, 9 sur une de 6 sur 5
            int max = Mathf.Clamp(g.n + GridRows(g) - 2, 4, 16);
            for (int k = 1; k <= max; k++)
            {
                int say = k;
                int col = (k - 1) % 4, row = (k - 1) / 4;
                Button b = KitButton(_phase, "bouton_creme", k.ToString(), 1335f + col * 146f, 386f + row * 64f, 136f, 56f, 28f, UiKit.Ink, () => PlayFlow(FK.Announce, say));
                DebugTarget("grid:say" + k, b.targetGraphic);
                DebugBallSays++;
            }
            // le second décompte (Loïc, 13 décembre au soir : « s'il met trop longtemps […] à donner le nombre de pas, ça élit un nouveau chef ») :
            // sous la dernière rangée de chiffres, au-dessus de « Annonces » (y 663)
            if (g.announceWaiting)
            {
                int rows = (max + 3) / 4;
                TextMeshProUGUI left = Txt(_phase, "", 21, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
                left.textWrappingMode = TextWrappingModes.NoWrap;
                left.enableAutoSizing = true; left.fontSizeMin = 15; left.fontSizeMax = 21;
                PlaceTL(left.rectTransform, 1270f, 386f + (rows - 1) * 64f + 38f, 566f, 28f);
                BallCountdown(g, left, "Encore {0} s, sinon " + TimeoutWho(f) + ".");
            }
        }

        /// <summary>Ce qui arrive à un Chef trop lent : à deux, l'autre devient Chef ; sinon la table en élit un autre (13 décembre au soir).</summary>
        private static string TimeoutWho(F.FlowView f) => f.seats.Count <= 2 ? "l'autre devient Chef" : "la table élit un autre Chef";

        /// <summary>« Le Chef tranche » : moi seul (le Chef) choisis la direction ; sans cette règle, chacun montre la sienne.</summary>
        private static bool GridCanRoute(F.GridV g, int me) => !g.chiefDecides || g.chief < 0 || g.chief == me;

        /// <summary>Pour le test : l'indication « clique la boule » est à l'écran, à gauche de la boule ; secondes du décompte affichées.</summary>
        public bool DebugBallHint;
        public int DebugBallLeft = -1;

        private string _ballClockKey;
        private float _ballClockAt;

        /// <summary>Le décompte de la boule (demande de Loïc, 9 décembre au soir : « si le chef ne clique pas sur la boule au bout de 15 s,
        /// ça donne le rôle de chef à un autre joueur aléatoire »). L'hôte tient le vrai chrono (ArcanaAuthority.BallClock) ; l'écran compte
        /// depuis qu'il voit cette attente (même case, même Chef) et réécrit « format » chaque seconde ({0} = secondes restantes).</summary>
        private void BallCountdown(F.GridV g, TextMeshProUGUI t, string format)
        {
            string key = g.floor + ":" + g.totalSteps + ":" + g.x + "," + g.y + ":" + g.doorMoves + ":" + g.chief + (g.announceWaiting ? ":annonce" : "") + (g.routeWaiting ? ":route" : "");
            if (key != _ballClockKey) { _ballClockKey = key; _ballClockAt = Now; }
            int secs = g.waitSeconds > 0 ? g.waitSeconds : F.ArcanaGame.BallSeconds;   // 15 s pour la boule, 30 s pour l'annonce, 30 s pour la direction (le Chef tranche)
            float at = _ballClockAt;
            int shown = -1;
            _fezAnim.Add(now =>
            {
                if (t == null) return false;
                // un film à l'écran, ou l'intro de la partie (FilmPlayer) : le décompte attend, comme celui de l'hôte (BallClock.HoldUntil)
                if (Time.unscaledTime < Deck.Authority.ArcanaAuthority.BallClock.HoldUntil) { at = now; _ballClockAt = now; }
                int left = Mathf.Max(0, Mathf.CeilToInt(secs - (now - at)));
                if (left != shown)
                {
                    shown = left; DebugBallLeft = left;
                    t.text = string.Format(format, left);
                    if (left <= 5) t.color = DebugBallShown ? WsGold : UiKit.Red;   // sur l'enluminure violette, le rouge ne se lirait pas
                }
                return true;
            });
        }

        /// <summary>Retour des bêta-testeurs (Loïc, 9 décembre au soir) : « ajoute une indication à côté de la boule de la voyante pour dire au
        /// chef de groupe de cliquer dessus ». À gauche de la boule, entre le plateau (fini à x 848) et la boule (dès x 1270) : deux lignes
        /// en gras, puis une flèche rouge qui va et vient vers la boule (elle se clique aussi).</summary>
        private void BallHint(System.Action click)
        {
            DebugBallHint = true;
            TextMeshProUGUI who = Txt(_phase, "À TOI, CHEF :", 22, WsGold, true, TextAlignmentOptions.Center, 2);
            who.textWrappingMode = TextWrappingModes.NoWrap;
            Place(who.rectTransform, 1118f, 366f, 270f, 30f);
            TextMeshProUGUI what = Txt(_phase, "CLIQUE LA BOULE", 28, UiKit.Cream, true, TextAlignmentOptions.Center, 2);
            what.textWrappingMode = TextWrappingModes.NoWrap;
            what.enableAutoSizing = true; what.fontSizeMin = 18; what.fontSizeMax = 28;
            Place(what.rectTransform, 1118f, 400f, 270f, 36f);
            Image arrow = Img(_phase, "fleche_suite", "Flèche vers la boule");
            arrow.color = Color.white;
            Place(arrow.rectTransform, 1118f, 452f, 140f, 51f);
            MakeClickable(arrow, click);
            RectTransform ar = arrow.rectTransform;
            Vector2 home = ar.anchoredPosition;
            float t0 = Now;
            _fezAnim.Add(now =>
            {
                if (ar == null) return false;
                // elle pousse vers la boule puis revient, au rythme de la boule qui respire
                float p = 0.5f + 0.5f * Mathf.Sin((now - t0) * 3.2f);
                ar.anchoredPosition = home + new Vector2(14f * p, 0f);
                return true;
            });
            TextMeshProUGUI why = Txt(_phase, "elle te dira, à toi seul, à combien de pas est la Porte", 19, UiKit.Cream, false, TextAlignmentOptions.Center);
            why.fontStyle = FontStyles.Italic;
            why.textWrappingMode = TextWrappingModes.Normal;
            Place(why.rectTransform, 1118f, 528f, 264f, 78f);
        }

        /// <summary>Où est le centre du verre dans l'image de la boule (au-dessus du centre, en part du côté) et son rayon.</summary>
        private const float BallGlassY = 0.05625f, BallGlassR = 0.34f;

        /// <summary>La boule de voyance : des rayons, un socle, un globe de verre, de la brume qui tourne dedans, un reflet.
        /// « waits » : elle attend le clic du Chef (les rayons battent, la boule respire). « number » ≥ 0 : le chiffre se lit dans le verre.
        /// « troubled » : le verre est violet (le possédé l'a troublée ; lui seul la voit ainsi).</summary>
        private RectTransform GridBall(Transform parent, float cx, float cy, float size, bool waits, int number, bool troubled)
        {
            RectTransform root = UiKit.Rect("Boule de voyance", parent);
            Place(root, cx, cy, size, size);
            float gy = BallGlassY * size;
            // une pièce dont l'image manque ne se dessine pas (au lieu d'un carré crème par-dessus le reste)
            Image Piece(string sprite, string name, float y, float w)
            {
                Image im = Img(root, sprite, name);
                Local(im.rectTransform, 0f, y, w, w);
                if (im.sprite == null) im.enabled = false;
                return im;
            }
            Image rays = Piece("boule_rayons", "Rayons", -gy, size);
            rays.color = new Color(1f, 1f, 1f, waits || number >= 0 ? 1f : 0f);
            Piece("boule_socle", "Socle", 0f, size);
            Piece("boule_verre", "Verre", 0f, size);
            Image glow = Piece("boule_lueur", "Lueur", 0f, size);
            Color tint = troubled ? GridViolet : UiKit.Cream;
            float glowRest = troubled ? 0.5f : number >= 0 ? 0.55f : 0f;
            glow.color = new Color(tint.r, tint.g, tint.b, glowRest);
            float m = size * 0.68f;   // la brume tient dans le verre : elle peut tourner sans masque
            Image mistA = Piece("boule_brume", "Brume", -gy, m);
            Image mistB = Piece("boule_brume", "Brume lente", -gy, m * 0.72f);
            mistB.rectTransform.localEulerAngles = new Vector3(0f, 0f, 60f);
            TextMeshProUGUI num = null, unit = null;
            if (number >= 0)
            {
                num = Txt(root, number.ToString(), size * 0.30f, UiKit.Red, true);
                Local(num.rectTransform, 0f, -gy - size * 0.03f, size * 0.56f, size * 0.36f);
                unit = Txt(root, "PAS", size * 0.07f, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
                Local(unit.rectTransform, 0f, -gy + size * 0.165f, size * 0.4f, size * 0.1f);
            }
            Piece("boule_reflet", "Reflet", 0f, size);
            // trois éclats qui clignent autour, quand le Chef la consulte sous les yeux de la table
            var sparks = new List<RectTransform>();
            if (!waits && number < 0)
            {
                float[] sx = { -0.37f, 0.39f, 0.26f }, sy = { -0.36f, -0.25f, -0.47f }, sw = { 0.11f, 0.09f, 0.07f };
                for (int i = 0; i < 3; i++)
                {
                    Image sp = Img(root, "boule_eclat", "Éclat");
                    Local(sp.rectTransform, sx[i] * size, sy[i] * size, sw[i] * size, sw[i] * size);
                    if (sp.sprite == null) sp.enabled = false;
                    sparks.Add(sp.rectTransform);
                }
            }
            float t0 = Now, revealAt = _ballRevealAt;
            RectTransform ra = mistA.rectTransform, rb = mistB.rectTransform, rr = rays.rectTransform;
            float speed = number >= 0 ? 12f : waits ? 24f : 58f;   // degrés par seconde : lente quand elle attend, vive quand le Chef la consulte
            _fezAnim.Add(now =>
            {
                if (root == null) return false;
                float t = now - t0;
                ra.localEulerAngles = new Vector3(0f, 0f, -t * speed);
                rb.localEulerAngles = new Vector3(0f, 0f, 60f + t * speed * 0.6f);
                if (waits)
                {
                    float p = 0.5f + 0.5f * Mathf.Sin(t * 3.2f);
                    float k = 1f + 0.03f * p;
                    root.localScale = new Vector3(k, k, 1f);
                    float rk = 0.96f + 0.1f * p;
                    rr.localScale = new Vector3(rk, rk, 1f);
                    rays.color = new Color(1f, 1f, 1f, 0.55f + 0.45f * p);
                }
                for (int i = 0; i < sparks.Count; i++)
                {
                    float sk = Mathf.Abs(Mathf.Sin(t * 2.1f + i * 1.3f));
                    sparks[i].localScale = new Vector3(sk, sk, 1f);
                }
                if (num != null)
                {
                    // la boule s'éclaire : un éclair crème remplit le verre, la brume s'écarte, le chiffre en sort
                    float u = Mathf.Clamp01((now - revealAt) / BallPop);
                    float flash = u < 0.25f ? u / 0.25f : 1f - (u - 0.25f) / 0.75f;
                    glow.color = new Color(tint.r, tint.g, tint.b, Mathf.Lerp(glowRest, 1f, flash));
                    float pop = u < 0.6f ? Mathf.Lerp(0.2f, 1.15f, 1f - Mathf.Pow(1f - u / 0.6f, 3f)) : Mathf.Lerp(1.15f, 1f, (u - 0.6f) / 0.4f);
                    num.rectTransform.localScale = new Vector3(pop, pop, 1f);
                    num.alpha = Mathf.Clamp01(u / 0.3f);
                    unit.alpha = Mathf.Clamp01((u - 0.4f) / 0.3f);
                    Color mist = new Color(1f, 1f, 1f, Mathf.Lerp(0.9f, 0.26f, u));
                    mistA.color = mist; mistB.color = mist;
                    float rk = 1f + 0.12f * flash;
                    rr.localScale = new Vector3(rk, rk, 1f);
                }
                return true;
            });
            // un jouet : quand la boule n'attend pas le clic du Chef, on peut la toucher pour rien, elle tinte et tremble
            if (!waits)
            {
                ToyZoneIn(root, "boule", 0.72f * size, 0.72f * size, "verre", 0.5f, -gy);
                ToyAnim(root, null, "boule", ToyMove.Shake, 0.7f);
            }
            return root;
        }

        // ------------------------------------------------------------------ 23 : un lieu à vote

        /// <summary>Pour le test : nombre de réponses posées sur le lieu à vote.</summary>
        public int DebugGridOptions;

        private void GridPlaceZone(F.FlowView f, F.GridV g, int me)
        {
            int mine = me >= 0 && me < g.votes.Count ? g.votes[me] : -2;
            // à six réponses, les boutons se serrent pour finir au-dessus de la ligne d'attente (y 638)
            int n = Mathf.Min(g.options.Count, 6);
            float step = n > 5 ? 51f : 62f, bh = n > 5 ? 46f : 54f;
            DebugGridOptions = n;
            for (int i = 0; i < n; i++)
            {
                int opt = i;
                float y = 336f + i * step;
                Button b = KitButton(_phase, mine == i ? "bouton_jaune" : "bouton_creme", g.options[i], GridRx + 360f, y, 700f, bh, 20f, UiKit.Ink, () => PlayFlow(FK.PlaceVote, opt));
                TextMeshProUGUI lab = b.GetComponentInChildren<TextMeshProUGUI>();
                if (lab != null) { lab.enableAutoSizing = true; lab.fontSizeMin = 12; lab.fontSizeMax = 20; }
                DebugTarget("grid:opt" + i, b.targetGraphic);
                GridSigns(f.seats.Where(s => s.player < g.votes.Count && g.votes[s.player] == opt), GridRx + 800f, y, 26f);
            }
            WaitLine(_phase, mine >= 0 ? "Tu as voté. Tu peux encore changer tant que tous n'ont pas voté." : "Vote à patte levée. À égalité, le Chef tranche.", 638f, 1415f, 900f);
        }

        // ------------------------------------------------------------------ 24 : ce qui vient de se passer

        /// <summary>Tests : nombre de petits singes qui dansent autour de la carte du Christ cosmique.</summary>
        public int DebugChristMonkeys;

        /// <summary>Retours de Loïc : 9 décembre au soir, le Christ cosmique « sur un lit avec des petits singes qui tournent et dansent autour
        /// de lui » ; 10 décembre, « debout sur le lit avec les singes autour de lui ». La carte le montre debout sur l'édredon ; cinq singes
        /// dansent en rond autour de ses jambes, sur le lit (cx, cy : centre de la ronde, à hauteur de ses pieds). Ceux du fond sont plus petits
        /// et s'effacent quand ils passent derrière lui. Chacun alterne ses deux pas de danse et sautille. La ronde reste sur la carte.</summary>
        private void ChristMonkeys(float cx, float cy)
        {
            Sprite a = _art != null ? _art.Ui("singe_danse_a") : null, b = _art != null ? _art.Ui("singe_danse_b") : null;
            DebugChristMonkeys = 0;
            if (a == null || b == null) return;
            const int count = 5;
            // rx : la ronde déborde un peu le matelas (±55 à ±66 px) sans sortir de la carte (±94) ; ry : assez de profondeur pour que deux singes
            // du même côté ne se montent pas dessus (ceux du fond dansent sur la tête de lit) ; lift : le centre de l'image est 17 px au-dessus des pattes
            const float rx = 72f, ry = 30f, size = 44f, lift = 17f, behind = 34f;
            var monkeys = new List<Image>();
            for (int i = 0; i < count; i++)
            {
                Image m = Img(_phase, "singe_danse_a", "Petit singe " + (i + 1));
                Place(m.rectTransform, cx, cy - lift, size, size);
                m.raycastTarget = false;
                monkeys.Add(m);
                DebugChristMonkeys++;
            }
            float t0 = Now;
            Vector2 home = monkeys[0].rectTransform.anchoredPosition;
            _fezAnim.Add(now =>
            {
                if (monkeys[0] == null) return false;
                float t = now - t0;
                for (int i = 0; i < monkeys.Count; i++)
                {
                    Image m = monkeys[i];
                    if (m == null) continue;
                    float ang = t * 0.55f + i * Mathf.PI * 2f / count;
                    float x = Mathf.Cos(ang) * rx, front = Mathf.Sin(ang);     // front : 1 devant le lit, -1 contre la tête de lit
                    float hop = Mathf.Abs(Mathf.Sin(t * 7f + i * 1.7f)) * 6f;
                    m.rectTransform.anchoredPosition = home + new Vector2(x, -(front * ry) + hop);
                    float k = 0.8f + 0.2f * (front + 1f) * 0.5f;
                    m.rectTransform.localScale = new Vector3(front > 0f ? -k : k, k, 1f);   // il regarde dans le sens où il tourne
                    // derrière lui : il disparaît derrière la robe, puis revient de l'autre côté
                    float hide = front < 0f ? Mathf.Clamp01((behind - Mathf.Abs(x)) / 14f) * Mathf.Clamp01(-front * 4f) : 0f;
                    m.color = new Color(1f, 1f, 1f, 1f - hide);
                    m.sprite = ((int)((t + i * 0.13f) / 0.28f)) % 2 == 0 ? a : b;
                }
                return true;
            });
        }

        /// <summary>Tests : la carte illustrée posée à côté du lieu qu'on lit (« carte_christ » ou rien).</summary>
        public string DebugGridCard = "";
        /// <summary>La case du Christ cosmique où sa flûte a déjà joué (une fois par arrivée, pas à chaque redessin).</summary>
        private string _christTune = "";

        /// <summary>La hauteur du bouton CONTINUER des deux avis du début : ils ont toute la page (rien n'a encore été dit sur la Porte).</summary>
        private const float InfoButtonY = 736f;

        /// <summary>L'avis « Le Chef de l'étage » (ArcanaGame.ChiefRules), lu par toute la table avant la toute première élection.</summary>
        private static bool GridChiefInfo(F.GridV g) => g.title == "Le Chef de l'étage" && g.lines.Count == F.ArcanaGame.ChiefRules.Length;

        /// <summary>L'avis « Les pistes de la Taupe » (ArcanaGame.MoleRules), le tout premier de la partie.</summary>
        private static bool GridMoleInfo(F.GridV g) => g.title == F.ArcanaGame.MoleTitle;

        /// <summary>Pour le test : lignes dessinées de l'avis de la Taupe (0 sinon) et la plus petite taille de texte qu'il a prise.</summary>
        public int DebugMoleInfoRows;
        public float DebugMoleInfoSize;

        /// <summary>
        /// L'avis « Les pistes de la Taupe » (Loïc, 22 décembre : « préciser au début que le traître peut donner de fausses pistes »). La carte de la
        /// Taupe à gauche, trois lignes à droite ; celle du possédé qui échange la piste est en rouge et en gras. CONTINUER dessous.
        /// </summary>
        private void GridMoleInfoZone(F.FlowView f, F.GridV g)
        {
            const float top = 208f, step = 146f, cardW = 262f, cardH = 409f;
            // la Taupe debout sur le sol ocre des candidats
            Image ground = Img(_phase, "sol_chef", "Sol ocre"); ground.raycastTarget = false;
            if (ground.sprite == null) ground.enabled = false;
            Place(ground.rectTransform, GridRx + 154f, top + 392f, 330f, 120f);
            BigCard(_phase, FlipNamed("taupe"), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, GridRx + 154f, top + 200f, cardW, cardH, -2f);
            float tx = GridRx + 350f, tw = GridRw - 372f;
            DebugMoleInfoRows = 0; DebugMoleInfoSize = 99f;
            for (int i = 0; i < g.lines.Count && i < 3; i++)
            {
                bool warn = i == 1;
                TextMeshProUGUI t = Txt(_phase, warn ? "<b>" + g.lines[i] + "</b>" : g.lines[i], 28, warn ? UiKit.Red : UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                t.textWrappingMode = TextWrappingModes.Normal;
                t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = 28;
                t.lineSpacing = 2f;
                PlaceTL(t.rectTransform, tx, top + i * step, tw, step - 14f);
                t.ForceMeshUpdate();
                DebugMoleInfoSize = Mathf.Min(DebugMoleInfoSize, t.fontSize);
                DebugMoleInfoRows++;
            }
            if (g.acked) { WaitLine(_phase, WaitFor(f), InfoButtonY, 1415f, 900f); return; }
            Button b = KitButton(_phase, "bouton_jaune", "CONTINUER", 1415f, InfoButtonY, 320f, 74f, 27f, UiKit.Ink, () => PlayFlow(FK.MapAck));
            DebugTarget("grid:ack", b.targetGraphic);
        }

        /// <summary>Pour le test : l'avis du Chef de l'étage est dessiné en quatre lignes (0 sinon) ; la plus petite taille de texte qu'il a prise.</summary>
        public int DebugChiefInfoRows;
        public float DebugChiefInfoSize;

        /// <summary>
        /// L'avis « Le Chef de l'étage » (demande de Loïc du 13 décembre au soir : « expliquons bien au début du jeu qu'on va élire un chef, que c'est
        /// pour tout l'étage […] explique bien aussi que seul le chef peut voir les cases alentour et donner le nombre de pas »). Quatre lignes
        /// numérotées sur la page de droite, chacune avec son dessin (la couronne, la boule, l'œil du possédé, la chapelle du Conclave), la première
        /// phrase en gras ; la troisième (le possédé peut mentir) en rouge. CONTINUER dessous.
        /// </summary>
        private void GridChiefInfoZone(F.FlowView f, F.GridV g)
        {
            string[] icons = { "picto_couronne", "picto_boule", "picto_oeil", "case_conclave" };
            // 19 décembre : plus de Conclave ; la quatrième ligne parle de Napoléon, qui vend la place pour toute la partie : son bicorne
            if (g.lines.Count > 3 && g.lines[3].Contains("Napoléon")) icons[3] = "bicorne";
            const float top = 158f, step = 128f, iconX = GridRx + 52f;
            // chaque dessin sur une case de la carte, à sa couleur (24 décembre)
            Color[] hues = { UiKit.Hex(0x4f76b8), UiKit.Hex(0x8a72bd), UiKit.Hex(0xc9574a), UiKit.Hex(0x7f9f6a) };
            Sprite tile = _art != null ? _art.Ui("case_tuile") : null;
            float tx = GridRx + 128f, tw = GridRw - 150f;
            DebugChiefInfoRows = 0; DebugChiefInfoSize = 99f;
            for (int i = 0; i < g.lines.Count && i < 4; i++)
            {
                float cy = top + i * step + step * 0.5f - 6f;
                if (tile != null)
                {
                    Image back = Img(_phase, "case_tuile", "Case " + (i + 1)); back.raycastTarget = false; back.color = hues[i];
                    Place(back.rectTransform, iconX, cy, 98f, 98f);
                }
                Image ic = Img(_phase, icons[i], "Dessin " + (i + 1));
                if (ic.sprite == null) ic.enabled = false;
                Place(ic.rectTransform, iconX, cy, 64f, 64f);
                ic.raycastTarget = false;
                string line = g.lines[i];
                bool warn = i == 2;
                int cut = line.IndexOf(". ");
                string rich = warn ? "<b>" + line + "</b>" : cut > 0 ? "<b>" + line.Substring(0, cut + 1) + "</b>" + line.Substring(cut + 1) : "<b>" + line + "</b>";
                TextMeshProUGUI t = Txt(_phase, rich, 25, warn ? UiKit.Red : UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                t.textWrappingMode = TextWrappingModes.Normal;
                t.enableAutoSizing = true; t.fontSizeMin = 15; t.fontSizeMax = 25;
                t.lineSpacing = 2f;
                PlaceTL(t.rectTransform, tx, top + i * step, tw, step - 12f);
                t.ForceMeshUpdate();
                DebugChiefInfoSize = Mathf.Min(DebugChiefInfoSize, t.fontSize);
                DebugChiefInfoRows++;
            }
            if (g.acked) { WaitLine(_phase, WaitFor(f), InfoButtonY, 1415f, 900f); return; }
            Button b = KitButton(_phase, "bouton_jaune", "CONTINUER", 1415f, InfoButtonY, 320f, 74f, 27f, UiKit.Ink, () => PlayFlow(FK.MapAck));
            DebugTarget("grid:ack", b.targetGraphic);
        }

        /// <summary>Pour le test : l'avis « La table a été détournée » montrait ses deux écriteaux (« 0>2 » : voulu au nord, partie au sud) ; vide sans lui.</summary>
        public string DebugDetourSigns = "";

        /// <summary>
        /// L'avis « La table a été détournée » : les écriteaux du vote, celui que la table voulait (raturé), une flèche, celui où elle est partie
        /// (en rouge) ; dessous, les lignes de l'avis.
        /// </summary>
        private void GridDetourInfoZone(F.FlowView f, F.GridV g)
        {
            const float y = 386f, x1 = GridRx + 210f, x2 = GridRx + 640f;
            GridDetourSign(g.detourWant, false, "LA TABLE VOULAIT", x1, y);
            GridDetourSign(g.detourTook, true, "ELLE EST PARTIE", x2, y);
            Image arrow = Img(_phase, "picto_fleche", "Détour");
            if (arrow.sprite != null)
            {
                Place(arrow.rectTransform, (x1 + x2) * 0.5f, y, 56f, 56f);
                arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);   // le dessin pointe vers le haut
                arrow.raycastTarget = false;
            }
            else arrow.gameObject.SetActive(false);
            DebugDetourSigns = g.detourWant + ">" + g.detourTook;
            TextMeshProUGUI t = Txt(_phase, string.Join("\n", g.lines), 23, UiKit.Ink, false, TextAlignmentOptions.Top);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.paragraphSpacing = 22f;
            t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = 23;
            PlaceTL(t.rectTransform, GridRx, 446f, GridRw - 30f, 126f);
            if (g.acked) { WaitLine(_phase, WaitFor(f), 612f, 1415f, 900f); return; }
            Button b = KitButton(_phase, "bouton_jaune", "CONTINUER", 1415f, 616f, 300f, 66f, 24f, UiKit.Ink, () => PlayFlow(FK.MapAck));
            DebugTarget("grid:ack", b.targetGraphic);
        }

        /// <summary>Un écriteau de direction (les mêmes que pendant le vote), son titre au-dessus : en rouge s'il est pris, raturé sinon.</summary>
        private void GridDetourSign(int d, bool taken, string title, float cx, float cy)
        {
            if (d < 0 || d > 3) return;
            const float h = 76f;
            float w = d % 2 == 0 ? 230f : 280f;   // les proportions des dessins (400 × 132, 472 × 128)
            TextMeshProUGUI cap = Txt(_phase, title, 18, taken ? UiKit.Red : CountGrey, true, TextAlignmentOptions.Center, 2);
            Place(cap.rectTransform, cx, cy - h * 0.5f - 20f, 340f, 26f);
            RectTransform box = UiKit.Rect("Écriteau " + GridDirNames[d], _phase);
            Place(box, cx, cy, w, h);
            foreach (string part in taken ? new[] { "panneau_dir_", "panneau_dir_rouge_" } : new[] { "panneau_dir_" })
            {
                Image plate = Img(box, part + d, "Papier");
                if (plate.sprite == null) { plate.gameObject.SetActive(false); continue; }
                Local(plate.rectTransform, 0f, 0f, w, h);
                if (!taken) plate.color = new Color(1f, 1f, 1f, 0.7f);
            }
            TextMeshProUGUI lab = Txt(box, GridDirNames[d], 26, taken ? UiKit.Red : UiKit.Ink, true, TextAlignmentOptions.Center, 4);
            Local(lab.rectTransform, d == 1 ? -17f : d == 3 ? 17f : 0f, d == 0 ? 11f : d == 2 ? -11f : 0f, 160f, 36f);
            if (taken) return;
            Image cross = Img(box, "panneau_dir_barre_" + d, "Raturé");
            if (cross.sprite == null) { cross.gameObject.SetActive(false); return; }
            Local(cross.rectTransform, 0f, 0f, w, h);
            cross.color = new Color(1f, 1f, 1f, 0.45f);   // pâle, sous le nom : on lit encore où elle voulait aller
            lab.transform.SetAsLastSibling();
        }

        private void GridInfoZone(F.FlowView f, F.GridV g, int me)
        {
            DebugChiefInfoRows = 0; DebugMoleInfoRows = 0;
            if (GridMoleInfo(g)) { GridMoleInfoZone(f, g); return; }
            if (GridChiefInfo(g)) { GridChiefInfoZone(f, g); return; }
            if (g.detourTook >= 0) { GridDetourInfoZone(f, g); return; }
            // Le faux Christ cosmique a sa carte (une caricature dessinée, sans nom ni photo) : elle se pose à gauche du texte.
            float tx = GridRx, tw = GridRw - 30f;
            F.GridCaseV here = g.cases.FirstOrDefault(c => c.x == g.x && c.y == g.y);
            DebugGridCard = "";
            if (here != null && here.kind == 13)
            {
                Image card = Img(_phase, "carte_christ", "Carte du Christ cosmique");
                if (card.sprite != null)
                {
                    PlaceTL(card.rectTransform, GridRx, 322f, 188f, 300f);
                    card.rectTransform.localEulerAngles = new Vector3(0f, 0f, 1.5f);
                    card.raycastTarget = false;
                    tx += 216f; tw -= 216f;
                    DebugGridCard = "carte_christ";
                    ChristMonkeys(GridRx + 94f, 518f);   // ses pieds, sur l'édredon (y 48 de la carte, 0,94 px par unité)
                    string tune = g.floor + ":" + g.x + ":" + g.y;
                    if (tune != _christTune) { _christTune = tune; Sfx.Play("flute", 0.5f, 1f, 0.3f); }
                }
                else card.enabled = false;
            }
            TextMeshProUGUI t = Txt(_phase, string.Join("\n\n", g.lines), 24, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.lineSpacing = 4f;
            t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = 24;
            PlaceTL(t.rectTransform, tx, 322f, tw, 210f);
            if (g.acked) { WaitLine(_phase, WaitFor(f), 590f, 1415f, 900f); return; }
            Button b = KitButton(_phase, "bouton_jaune", "CONTINUER", 1415f, 590f, 300f, 72f, 24f, UiKit.Ink, () => PlayFlow(FK.MapAck));
            DebugTarget("grid:ack", b.targetGraphic);
        }

        // ------------------------------------------------------------------ ce qui a été dit sur la Porte

        private void GridSaid(F.FlowView f, F.GridV g, int me)
        {
            List<F.GridAnnounceV> rows = g.announces.OrderBy(a => a.old ? 1 : 0).ThenByDescending(a => a.step).ToList();
            int factRows = Mathf.Min(2, g.facts.Count);
            // 5 lignes au plus : la dernière finit (y 872) au-dessus des coups du possédé (y 890) ; 4 quand ils sont six, sur deux rangs (dès y 852)
            int max = (GridSixCoups(g) ? 4 : 5) - factRows;
            // l'élection prend plus de place (24 décembre) : la liste descend et ne garde que les deux dernières lignes, le reste se compte à droite
            float dy = (F.FlowPhase)f.phase == F.FlowPhase.Election && GridElectStage ? ElectSaidDy : 0f;
            if (dy > 0f) { max = GridSixCoups(g) ? 1 : 2; factRows = Mathf.Min(max - Mathf.Min(1, rows.Count), factRows); max -= factRows; }
            int more = Mathf.Max(0, rows.Count - max);
            bool ink = GridInk;
            TextMeshProUGUI h = Txt(_phase, "CE QUI A ÉTÉ DIT SUR LA PORTE" + (more > 0 && !ink ? "  (+ " + more + " plus anciennes)" : ""), 19, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 3);
            PlaceTL(h.rectTransform, GridRx, 663f + dy, GridRw - 20f, 26f);
            if (ink)
            {
                // à l'encre (13 décembre, « rends ça beau ») : le titre dans l'écriture des cartes, souligné ; à droite, en petit, comment s'en servir
                if (Gothic(h, "Ce qui a été dit sur la Porte").font == _cardTitleFont && _cardTitleFont != null) { h.fontSize = 27f; h.rectTransform.sizeDelta = new Vector2(440f, 34f); PlaceTL(h.rectTransform, GridRx, 658f + dy, 440f, 34f); }
                Image ul = Img(_phase, "souligne_encre", "Trait sous le titre");
                PlaceTL(ul.rectTransform, GridRx, 690f + dy, 400f, 6f);
                bool anyLive = rows.Any(x => !x.old);
                string how = (anyLive ? "coche : ses cases s'allument" : "") + (anyLive && more > 0 ? "  ·  " : "") + (more > 0 ? "+ " + more + " plus ancienne" + (more > 1 ? "s" : "") : "");
                if (how.Length > 0)
                {
                    TextMeshProUGUI hw = Txt(_phase, how, 17, CountGrey, false, TextAlignmentOptions.MidlineRight);
                    hw.fontStyle = FontStyles.Italic;
                    hw.textWrappingMode = TextWrappingModes.NoWrap;
                    hw.enableAutoSizing = true; hw.fontSizeMin = 13; hw.fontSizeMax = 17;
                    PlaceTL(hw.rectTransform, GridRx + 450f, 664f + dy, GridRw - 20f - 450f, 24f);
                }
            }
            float w = GridRw - 20f;
            int shown = Mathf.Min(rows.Count, max);
            for (int i = 0; i < shown; i++)
            {
                F.GridAnnounceV a = rows[i];
                string k = GridAnnKey(a);
                bool on = !a.old && _gridChecked.Contains(k);
                float y = 712f + dy + i * 36f;
                Image row = GridBox(_phase, on && !ink ? new Color(0.95f, 0.75f, 0.2f, 0.32f) : new Color(1f, 1f, 1f, 0f), "Annonce " + i);
                PlaceTL(row.rectTransform, GridRx, y - 16f, w, 32f);
                if (ink)
                {
                    // une annonce cochée : un coup de lavis jaune, comme au surligneur ; la case est tracée à l'encre
                    if (on) { Image wash = Img(row.transform, "lavis_jaune", "Surligné"); wash.raycastTarget = false; Local(wash.rectTransform, 0f, 0f, w, 30f); }
                    Image box = Img(row.transform, on ? "case_encre_cochee" : "case_encre", "Case à cocher");
                    box.raycastTarget = false;
                    if (a.old) box.color = new Color(1f, 1f, 1f, 0.45f);
                    Local(box.rectTransform, -w * 0.5f + 16f, 0f, 26f, 26f);
                }
                else
                {
                    Image box = GridBox(row.transform, a.old ? GridDonePaper : GridSeenPaper, "Case à cocher");
                    Local(box.rectTransform, -w * 0.5f + 16f, 0f, 22f, 22f);
                    UiKit.InkOutline(box.gameObject, 2f);
                    if (on) { Image tick = GridBox(box.transform, UiKit.Ink, "Coché"); Local(tick.rectTransform, 0f, 0f, 12f, 12f); }
                }
                string tag = a.old ? "  (ne vaut plus rien : la Porte a bougé)" : a.by == -3 ? "  (sûre, toi seul)" : a.sure ? "  (sûre)" : a.by == -2 ? "  (juste une fois sur deux)" : "";
                F.SeatV author = a.by >= 0 ? f.seats.FirstOrDefault(x => x.player == a.by) : null;
                TextMeshProUGUI t;
                if (ink)
                {
                    // le sceau de qui l'a dit, puis ce qu'il a dit en gros, puis qui et quand en petit (avant : « Pas 1 · Toi : la Porte est à 4 pas »)
                    Image who = author != null ? Img(row.transform, "signe_" + author.classId, "Qui") : Img(row.transform, "pastille_nombre", "Qui");
                    if (author == null) who.color = GridAuthorColor(f, a.by);
                    if (a.old) who.color = new Color(who.color.r, who.color.g, who.color.b, 0.45f);
                    Local(who.rectTransform, -w * 0.5f + 50f, 0f, author != null ? 28f : 20f, author != null ? 28f : 20f);
                    string grey = "#" + ColorUtility.ToHtmlStringRGB(CountGrey);
                    t = Txt(row.transform, "<b>à " + a.val + " pas</b><size=85%><color=" + grey + "><i>   " + GridAuthorName(f, a.by, me) + ", au pas " + a.step + tag + "</i></color></size>",
                        21, a.old ? CountGrey : UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                    t.richText = true;
                    if (a.old) t.fontStyle = FontStyles.Strikethrough;
                    Local(t.rectTransform, 44f, 0f, w - 96f, 30f);
                }
                else
                {
                    Image dot = Img(row.transform, "pastille_nombre", "Qui");
                    dot.color = GridAuthorColor(f, a.by);
                    Local(dot.rectTransform, -w * 0.5f + 46f, 0f, 20f, 20f);
                    t = Txt(row.transform, "Pas " + a.step + "  ·  " + GridAuthorName(f, a.by, me) + " : la Porte est à " + a.val + " pas" + tag, 19, a.old ? CountGrey : UiKit.Ink, a.sure && !a.old, TextAlignmentOptions.MidlineLeft);
                    if (a.old) t.fontStyle = FontStyles.Italic | FontStyles.Strikethrough;
                    Local(t.rectTransform, 34f, 0f, w - 80f, 28f);
                }
                t.enableAutoSizing = true; t.fontSizeMin = 13; t.fontSizeMax = ink ? 21 : 19;
                if (!a.old)
                {
                    MakeClickable(row, () => { if (!_gridChecked.Remove(k)) _gridChecked.Add(k); Redraw(); });
                    DebugTarget("grid:ann" + i, row);
                }
                DebugGridAnnounces++;
            }
            for (int j = 0; j < factRows; j++)
            {
                float y = 712f + dy + (shown + j) * 36f;
                TextMeshProUGUI t = Txt(_phase, "La Longue-Vue : " + g.facts[g.facts.Count - factRows + j], 18, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                t.fontStyle = FontStyles.Italic;
                t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 18;
                PlaceTL(t.rectTransform, GridRx + 4f, y - 14f, w - 8f, 28f);
            }
            if (shown == 0 && factRows == 0)
            {
                TextMeshProUGUI none = Txt(_phase, "Rien encore. Le Chef lira la boule de voyance et dira un chiffre.", 19, CountGrey, false, TextAlignmentOptions.MidlineLeft);
                none.fontStyle = FontStyles.Italic;
                PlaceTL(none.rectTransform, GridRx + 4f, 698f + dy, w - 8f, 28f);
            }
        }

        // ------------------------------------------------------------------ le bas : les coups du possédé, ou un mot d'aide

        private void GridBottom(F.FlowView f, F.GridV g, int me)
        {
            float w = GridRw - 20f;
            if (g.coups.Count == 0)
            {
                // « Coche une annonce » ne se dit que s'il y a une annonce à cocher (capture du 9 décembre : la phrase sortait dès le départ)
                bool anySaid = g.announces.Any(x => !x.old);
                bool inkBottom = GridInk && _art.Ui("sabot_reste") != null;
                // à l'encre (13 décembre, « rends ça beau ») : plus de phrases d'aide en bas. « Coche une annonce » est écrit en petit à côté du
                // titre de la liste, le feutre dit comment il marche au survol (il porte son nom au-dessus du plateau).
                if (!inkBottom)
                {
                    // deux phrases courtes, une ligne chacune (les quatre lignes d'avant chargeaient le bas de l'écran)
                    string felt = "Feutre : garde le clic enfoncé pour dessiner sur la carte, vu de tous. Clic droit : efface ton trait.";
                    TextMeshProUGUI hint = Txt(_phase, anySaid ? "Coche une annonce : les cases à cette distance s'allument. Coches-en deux pour les recouper.\n" + felt : felt, 17, CountGrey, false, TextAlignmentOptions.TopLeft);
                    hint.fontStyle = FontStyles.Italic;
                    hint.textWrappingMode = TextWrappingModes.Normal;
                    hint.enableAutoSizing = true; hint.fontSizeMin = 13; hint.fontSizeMax = 17;
                    PlaceTL(hint.rectTransform, GridRx, anySaid ? 944f : 972f, w, anySaid ? 66f : 38f); // deux lignes au plus, au-dessus de la ligne du lecteur (y 1022)
                }
                // Loïc, 10 décembre au soir : « j'ai l'impression qu'il peut les utiliser plus qu'une fois par partie ». Toute la table
                // voit combien de sabotages hors combat il reste au possédé (cases et boule ensemble), jamais lesquels.
                if (g.sabLeft >= 0 && f.eyesOn)
                {
                    float dy = inkBottom ? 966f : anySaid ? 914f : 942f;
                    // les sabotages remis à côté des trois yeux (question de Loïc, 13 décembre à 23 h 12) : toute la table voit combien il en reste
                    if (g.sabotagesLeft >= 0) GridSabDrops(g.sabotagesLeft, dy - 34f, inkBottom);
                    GridDoorLine(f, dy, w);
                }
                else if (g.sabLeft >= 0)
                {
                    string why = "Le possédé a trois sabotages de cases, une fois chacun (gâter un événement, lâcher un ange majeur, fausser la Porte), et peut troubler la boule " + F.ArcanaGame.BallSabotages + " fois. On ne sait jamais lequel est parti. Un nouveau possédé les retrouve tous.";
                    if (inkBottom)
                    {
                        // une goutte de cire rouge par sabotage qui lui reste, un rond vide barré par sabotage parti (les mêmes pour tous)
                        int total = Mathf.Max(g.sabLeft, 3 + F.ArcanaGame.BallSabotages);
                        TextMeshProUGUI sab = Txt(_phase, "SABOTAGES DU POSSÉDÉ", 17, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 2);
                        sab.textWrappingMode = TextWrappingModes.NoWrap;
                        PlaceTL(sab.rectTransform, GridRx, 966f, 290f, 28f);
                        float sx = GridRx + Mathf.Min(290f, sab.Measure("SABOTAGES DU POSSÉDÉ").x) + 22f;
                        for (int k = 0; k < total; k++)
                        {
                            Image drop = Img(_phase, k < g.sabLeft ? "sabot_reste" : "sabot_parti", k < g.sabLeft ? "Sabotage qui lui reste" : "Sabotage parti");
                            Place(drop.rectTransform, sx + k * 30f, 980f, 26f, 26f);
                        }
                        TextMeshProUGUI left = Txt(_phase, g.sabLeft == 0 ? "plus aucun" : "", 17, CountGrey, false, TextAlignmentOptions.MidlineLeft);
                        left.fontStyle = FontStyles.Italic;
                        left.textWrappingMode = TextWrappingModes.NoWrap;
                        PlaceTL(left.rectTransform, sx + total * 30f + 6f, 966f, 260f, 28f);
                        // la bulle s'ouvre sur toute la ligne
                        Image hitS = Img(_phase, "__aucun", "Sabotages du possédé (survol)");
                        hitS.sprite = null; hitS.color = new Color(1f, 1f, 1f, 0.004f);
                        PlaceTL(hitS.rectTransform, GridRx, 962f, sx + total * 30f + 230f - GridRx, 36f);
                        TipOnText(hitS.rectTransform, "Les sabotages du possédé", why);
                    }
                    else
                    {
                        string sl = g.sabLeft == 0 ? "LE POSSÉDÉ N'A PLUS DE SABOTAGE DANS CETTE PARTIE" : "LE POSSÉDÉ  ·  ENCORE " + g.sabLeft + " SABOTAGE" + (g.sabLeft > 1 ? "S" : "") + " DANS LA PARTIE";
                        TextMeshProUGUI sab = Txt(_phase, sl, 15, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 2);
                        sab.enableAutoSizing = true; sab.fontSizeMin = 11; sab.fontSizeMax = 15;
                        PlaceTL(sab.rectTransform, GridRx, anySaid ? 914f : 942f, w, 26f);
                        TipOnText(sab.rectTransform, "Les sabotages du possédé", why);
                    }
                    DebugGridSabLeft = g.sabLeft;
                }
                return;
            }
            // Les sabotages (demande de Loïc, 8 décembre au soir) : gratuits, une fois chacun, sur une case voisine. Le possédé en choisit un,
            // puis clique une case voisine cerclée de violet sur le plateau, ou sa direction ici.
            bool six = GridSixCoups(g);
            float top = six ? 852f : 890f;
            Image strip = GridBox(_phase, GridDark, "Sabotages du possédé");
            PlaceTL(strip.rectTransform, GridRx, top, w, 1006f - top); // au-dessus de la ligne du lecteur (y 1022)
            F.GridCoupV pick = GridCoupPicked(g);
            bool four = g.coups.Count > 3;
            bool eyes = f.eyesOn;
            string labText = pick == null && six
                ? "TES POUVOIRS SUR LA CARTE"
                : pick == null && eyes
                ? "TES POUVOIRS SUR LA CARTE  ·  la Porte part d'un clic  ·  les autres visent une case voisine"
                : pick == null
                ? (four ? "TES SABOTAGES  ·  choisis-en un, puis une case voisine  ·  la boule se trouble d'un clic" : "TES SABOTAGES  ·  une fois chacun  ·  choisis-en un, puis une case voisine")
                : Caps(pick.name) + (eyes && pick.id == F.ArcanaGame.CoupDetour ? "  ·  où ira la table au prochain déplacement ?" : "  ·  clique une case cerclée de violet, ou sa direction");
            TextMeshProUGUI lab = Txt(_phase, labText, 18, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft, 2);
            lab.enableAutoSizing = true; lab.fontSizeMin = 13; lab.fontSizeMax = 18;
            PlaceTL(lab.rectTransform, GridRx + 14f, top + 4f, w - 28f, 26f);
            DebugGridSixCoups = six;
            if (pick != null)
            {
                // les directions permises, puis ANNULER
                int id = pick.id, nd = pick.dirs.Count;
                float bw = Mathf.Min(170f, (w - 28f) / (nd + 1) - 10f), step = bw + 10f, bx = GridRx + 14f + bw * 0.5f;
                for (int i = 0; i < nd; i++)
                {
                    int d = pick.dirs[i];
                    Button db = KitButton(_phase, "bouton_sombre", d >= 0 && d < GridDirNames.Length ? Caps(GridDirNames[d]) : "?", bx + i * step, 960f, bw, 64f, 17f, UiKit.Cream, () => { _gridCoupPick = -1; PlayFlow(FK.Coup, id, d); });
                    DebugTarget("grid:sab" + d, db.targetGraphic);
                    DebugGridSabDirs++;
                }
                Button cancel = KitButton(_phase, "bouton_creme", "ANNULER", bx + nd * step, 960f, bw, 64f, 16f, UiKit.Ink, () => { _gridCoupPick = -1; Redraw(); });
                DebugTarget("grid:sabcancel", cancel.targetGraphic);
                return;
            }
            // six coups avec les yeux, trois sabotages, le détour et la Porte : deux rangs de trois, plus bas (54 de haut au lieu de 64)
            int n = Mathf.Min(six ? 6 : 4, g.coups.Count);
            float cw = six ? 286f : four ? 216f : 290f, cstep = six ? 294f : four ? 224f : 302f, cx0 = GridRx + (six ? 157f : four ? 122f : 152f);
            float bh = six ? 54f : 64f;
            for (int i = 0; i < n; i++)
            {
                F.GridCoupV c = g.coups[i];
                int id = c.id;
                // avec les yeux, les sabotages de la carte ont les ids SabEyesBase + 0 à 3 (sans « Fausser la Porte », parti le 24 décembre) : ils se dessinent comme sans les yeux
                bool sabE = eyes && id >= F.ArcanaGame.SabEyesBase && id <= F.ArcanaGame.SabEyesBase + F.ArcanaGame.CoupBall;
                int sabK = sabE ? id - F.ArcanaGame.SabEyesBase : id;
                bool ball = (!eyes || sabE) && sabK == F.ArcanaGame.CoupBall;   // « Troubler la boule » : pas de case à montrer, il part d'un clic, deux fois par partie
                // « Déplacer la Porte » (les trois yeux, 13 décembre au soir) : d'un clic aussi, une fois par étage
                bool doorC = eyes && id == F.ArcanaGame.CoupDoor, direct = c.direct || ball;
                // « Détourner la table » (Loïc, 24 décembre) : il choisit la direction du prochain déplacement, et peut encore en changer
                bool detourC = eyes && id == F.ArcanaGame.CoupDetour, aimed = detourC && !c.used && c.aim >= 0 && c.aim < 4;
                bool eyeC = eyes && !sabE && !doorC && !detourC;   // l'Œil qui piège
                float bx = six ? cx0 + (i % 3) * cstep : cx0 + i * cstep, by = six ? (i < 3 ? 914f : 972f) : 960f;
                bool ok = c.can && !c.used && (direct || c.dirs.Count > 0);
                // Deux lignes par bouton, à la même taille pour les quatre : le nom, puis où il en est (capture du 9 décembre : « · fait »
                // au bout du nom rapetissait un bouton sur deux, et un sabotage impossible ici ressemblait à un sabotage déjà fait).
                string state = c.used ? (eyeC ? "déjà ouvert" : "fait") : ball && g.fog ? "déjà troublée" : ball ? (c.left > 1 ? "encore " + c.left + " fois" : "encore 1 fois")
                    : aimed ? "vers " + GridDirThe[c.aim] + ", au départ" : doorC || detourC ? (ok ? "une fois par étage" : "pas maintenant") : !ok ? "aucune case voisine" : eyeC ? "une fois par étage" : "une fois";
                string label = c.name + "\n<size=88%><i>" + state + "</i></size>";
                Action act = !ok ? (Action)null : direct ? () => { _gridCoupPick = -1; PlayFlow(FK.Coup, id); } : () => { _gridCoupPick = id; Redraw(); };
                Button b = KitButton(_phase, "bouton_sombre", label, bx, by, cw, bh, four ? 14f : 16f, UiKit.Cream, act);
                TextMeshProUGUI bl = b.GetComponentInChildren<TextMeshProUGUI>();
                if (bl != null) { bl.richText = true; bl.textWrappingMode = TextWrappingModes.NoWrap; bl.margin = new Vector4(6f, 0f, 12f, 8f); }
                // le sceau de cire du sabotage, à gauche dans le bouton (les mêmes que dans l'onglet sombre) : le nom passe à sa droite,
                // sur deux lignes s'il le faut, à la même taille pour les quatre
                // avec les yeux : le petit œil (l'Œil qui piège) ou la porte, sur un rond de nuit, à la place du sceau
                string eyeSeal = !eyes || sabE ? null : detourC ? (c.used ? "detour_barre_fait" : "detour_barre") : doorC ? (c.used ? "porte_barre_faite" : "porte_barre") : "oeil_barre_" + (c.used ? "ferme" : "ouvert");
                bool whispered = ok && f.secret != null && (doorC && f.secret.whisperEye == F.ArcanaGame.DoorMoveId || detourC && !aimed && f.secret.whisperEye == F.ArcanaGame.DetourId);
                if (bl != null && (eyes && !sabE ? GridEyeSealOn(b, eyeSeal, whispered, cw, six) : ShadowSealOn(b, sabK, c.used, cw)))
                {
                    bl.textWrappingMode = TextWrappingModes.Normal; bl.characterSpacing = 0f; bl.fontSize = four ? 13f : 15f;
                    bl.alignment = TextAlignmentOptions.MidlineLeft; bl.margin = new Vector4(58f, 0f, 14f, six ? 6f : 8f);
                    // deux rangs de trois : la place d'écrire plus grand, un nom par ligne
                    if (six) { bl.textWrappingMode = TextWrappingModes.NoWrap; bl.enableAutoSizing = true; bl.fontSizeMin = 13f; bl.fontSizeMax = 17f; bl.lineSpacing = -6f; }
                    DebugGridSeals++;
                }
                if (!ok) { b.interactable = false; var cg = b.gameObject.AddComponent<CanvasGroup>(); cg.alpha = ball && g.fog || aimed ? 0.8f : 0.5f; }
                else DebugTarget("grid:coup" + id, b.targetGraphic);
                if (doorC) DebugGridDoorButton = (c.used ? "fait" : ok ? "pret" : "reserve") + (whispered ? ",souffle" : "");
                if (detourC) DebugGridDetourButton = (c.used ? "fait" : aimed ? "vise" + c.aim : ok ? "pret" : "reserve") + (whispered ? ",souffle" : "");
                string why = doorC
                    ? (c.used ? " Déjà fait à cet étage." : !ok ? " Seulement pendant le vote de direction." : " C'est gratuit.")
                    : detourC
                    ? (c.used ? " Déjà fait à cet étage." : aimed ? " C'est décidé : la table ira vers " + GridDirThe[c.aim] + "." + (ok ? " Tu peux encore changer." : "") : !ok ? " Seulement pendant le vote de direction." : " C'est gratuit.")
                    : eyeC
                    ? (c.used ? " Déjà ouvert à cet étage : il se rouvre à l'étage suivant." : !ok ? " Aucune case voisine ne s'y prête pour l'instant." : " C'est gratuit, une fois par étage.")
                    : ball
                    ? (c.used ? " Tu l'as déjà fait deux fois." : g.fog ? " La boule est déjà troublée." : !ok ? " Pas pendant que le Chef lit la boule." : " C'est gratuit. Il te reste " + c.left + " fois.")
                    : (c.used ? " Tu l'as déjà fait." : !ok ? " Aucune case voisine ne s'y prête pour l'instant." : " C'est gratuit, une seule fois.");
                TipOnText((RectTransform)b.transform, c.name, c.text + why);
                DebugGridCoups++; if (c.used) DebugGridCoupsDone++;
            }
        }

        /// <summary>Pour le test : sceaux de cire posés dans les boutons de sabotage au dernier affichage.</summary>
        public int DebugGridSeals;
        /// <summary>Pour le test : le bas de la carte portait six coups sur deux rangs (les yeux, les sabotages, le détour et la Porte).</summary>
        public bool DebugGridSixCoups;
        /// <summary>Pour le test : la ligne du haut de la carte (« Pas N · la Nuit … · tribunal à la fin de l'étage »).</summary>
        public string DebugGridStatus = "";
        /// <summary>Pour le test : avec les yeux, le nombre de sabotages de la carte montré à toute la table (-1 : pas de ligne).</summary>
        public int DebugGridSabDrops = -1;

        /// <summary>Le possédé a plus de quatre coups sur la carte (l'Œil qui piège, trois sabotages, le détour, la Porte) : deux rangs de trois.</summary>
        private static bool GridSixCoups(F.GridV g) => g.coups.Count > 4;

        /// <summary>
        /// Avec les yeux et les sabotages, au bas de la carte, pour toute la table : une goutte de cire rouge par sabotage qui reste
        /// au possédé, un rond barré par sabotage parti (jamais lesquels), comme sans les yeux.
        /// </summary>
        private void GridSabDrops(int left, float y, bool ink)
        {
            // avec les yeux, « Fausser la Porte » n'existe plus (ArcanaGame.SabGone) : deux sabotages de cases, et la boule
            int total = Mathf.Max(left, 2 + F.ArcanaGame.BallSabotages);
            string why = "En plus de ses trois yeux, le possédé a trois sabotages : gâter un événement, lâcher un ange majeur (une fois chacun), et troubler la boule " + F.ArcanaGame.BallSabotages + " fois. On ne sait jamais lequel est parti. Un nouveau possédé les retrouve tous.";
            TextMeshProUGUI sab = Txt(_phase, "SABOTAGES DU POSSÉDÉ", 17, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 2);
            sab.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceTL(sab.rectTransform, GridRx, y, 290f, 28f);
            float sx = GridRx + Mathf.Min(290f, sab.Measure("SABOTAGES DU POSSÉDÉ").x) + 22f;
            bool art = ink && _art.Ui("sabot_reste") != null;
            for (int k = 0; k < total; k++)
            {
                Image drop = art ? Img(_phase, k < left ? "sabot_reste" : "sabot_parti", k < left ? "Sabotage qui lui reste" : "Sabotage parti")
                                 : Img(_phase, "pastille_nombre", k < left ? "Sabotage qui lui reste" : "Sabotage parti");
                if (!art) drop.color = k < left ? UiKit.Red : new Color(CountGrey.r, CountGrey.g, CountGrey.b, 0.45f);
                Place(drop.rectTransform, sx + k * 30f, y + 14f, art ? 26f : 18f, art ? 26f : 18f);
            }
            TextMeshProUGUI lt = Txt(_phase, left == 0 ? "plus aucun" : "", 17, CountGrey, false, TextAlignmentOptions.MidlineLeft);
            lt.fontStyle = FontStyles.Italic;
            lt.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceTL(lt.rectTransform, sx + total * 30f + 6f, y, 260f, 28f);
            Image hitS = Img(_phase, "__aucun", "Sabotages du possédé (survol)");
            hitS.sprite = null; hitS.color = new Color(1f, 1f, 1f, 0.004f);
            PlaceTL(hitS.rectTransform, GridRx, y - 4f, sx + total * 30f + 230f - GridRx, 36f);
            TipOnText(hitS.rectTransform, "Les sabotages du possédé", why);
            DebugGridSabDrops = left;
        }
        /// <summary>Pour le test : le bouton « Déplacer la Porte » du possédé (« pret », « reserve », « fait », suivi de « ,souffle » si le Murmure le souffle) ;
        /// la ligne vue de toute la table (« encore » ou « fait ») ; vides sans eux. Pareil pour « Détourner la table », dont le bouton dit aussi
        /// « vise » quand une direction est déjà choisie.</summary>
        public string DebugGridDoorButton = "", DebugGridDoorLine = "", DebugGridDetourButton = "", DebugGridDetourLine = "";

        /// <summary>Avec les yeux : le petit dessin du pouvoir dans son bouton (œil ou porte, sur un rond de nuit), et l'anneau rouge si le Murmure le souffle.</summary>
        private bool GridEyeSealOn(Button b, string sprite, bool whispered, float bw, bool small = false)
        {
            Sprite sp = _art != null && sprite != null ? _art.Ui(sprite) : null;
            if (sp == null || b == null) return false;
            Image seal = Img(b.transform, sprite, "Pouvoir");
            seal.color = Color.white;
            float sz = small ? 40f : 44f;
            Local(seal.rectTransform, -bw * 0.5f + 30f, small ? 2f : 3f, sz, sz);
            if (whispered)
            {
                Image ring = Img(b.transform, "oeil_vise", "Soufflé par le Murmure");
                if (ring.sprite != null) { ring.color = Color.white; Local(ring.rectTransform, -bw * 0.5f + 30f, small ? 2f : 3f, sz + 12f, sz + 12f); } else ring.gameObject.SetActive(false);
            }
            return true;
        }

        /// <summary>
        /// Avec les yeux, au bas de la carte, pour toute la table : ce que le possédé peut encore faire à cet étage, déplacer la Porte et
        /// détourner la table (une fois chacun). Un petit dessin et un nom par pouvoir, en rouge ; une fois fait, le dessin et le nom sont barrés.
        /// </summary>
        private void GridDoorLine(F.FlowView f, float y, float w)
        {
            TextMeshProUGUI head = Txt(_phase, "LE POSSÉDÉ PEUT ENCORE", 17, f.doorMoveLeft || f.detourLeft ? UiKit.Red : CountGrey, true, TextAlignmentOptions.MidlineLeft, 2);
            head.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceTL(head.rectTransform, GridRx, y, 330f, 28f);
            float x = GridRx + Mathf.Min(330f, head.preferredWidth) + 16f;
            x = GridPowerLeft("porte_barre", "porte_barre_faite", F.ArcanaGame.DoorMoveName, f.doorMoveLeft, DoorLeftTip(f), x, y) + 20f;
            GridPowerLeft("detour_barre", "detour_barre_fait", F.ArcanaGame.DetourName, f.detourLeft, DetourLeftTip(f), x, y);
            DebugGridDoorLine = f.doorMoveLeft ? "encore" : "fait";
            DebugGridDetourLine = f.detourLeft ? "encore" : "fait";
        }

        /// <summary>Un pouvoir de la ligne ci-dessus : son dessin, son nom (barrés s'il est parti), sa bulle. Rend le bord droit.</summary>
        private float GridPowerLeft(string sprite, string spriteDone, string name, bool left, string tip, float x, float y)
        {
            Image icon = Img(_phase, left ? sprite : spriteDone, name);
            if (icon.sprite != null) { icon.color = Color.white; Place(icon.rectTransform, x + 15f, y + 14f, 30f, 30f); x += 36f; } else icon.gameObject.SetActive(false);
            TextMeshProUGUI t = Txt(_phase, left ? Caps(name) : "<s>" + Caps(name) + "</s>", 17, left ? UiKit.Red : CountGrey, true, TextAlignmentOptions.MidlineLeft, 1);
            t.richText = true; t.textWrappingMode = TextWrappingModes.NoWrap;
            float tw = Mathf.Min(290f, t.preferredWidth + 4f);
            t.enableAutoSizing = true; t.fontSizeMin = 13; t.fontSizeMax = 17;
            PlaceTL(t.rectTransform, x, y, tw, 28f);
            TipOnText(t.rectTransform, name, tip);
            return x + tw;
        }

        /// <summary>Quand un pouvoir de l'étage est parti : à l'étage suivant, s'il y en a un.</summary>
        private static string FloorDoneTip(F.FlowView f)
            => f.grid != null && f.grid.floor >= f.grid.floors - 1 ? "Le possédé l'a déjà fait. C'est le dernier étage : il ne pourra plus. " : "Le possédé l'a déjà fait. Il pourra recommencer à l'étage suivant. ";

        /// <summary>« Déplacer la Porte », pour toute la table (la ligne du bas de la carte et la barre du haut).</summary>
        private static string DoorLeftTip(F.FlowView f)
            => (f.doorMoveLeft ? "Le possédé peut encore le faire, une fois à cet étage. " : FloorDoneTip(f))
                + "Pendant le vote de direction, il envoie la Porte loin de sa place, sur une case jamais vue. "
                + (f.grid != null && f.grid.chiefPerFloor ? "Les annonces ne valent plus rien, et le Chef doit relire la boule." : "Les annonces ne valent plus rien, et on élit un nouveau Chef.") + " Personne ne sait qui l'a fait.";

        /// <summary>« Détourner la table », pour toute la table (mêmes endroits).</summary>
        private static string DetourLeftTip(F.FlowView f)
            => (f.detourLeft ? "Le possédé peut encore le faire, une fois à cet étage. " : FloorDoneTip(f))
                + "Il choisit en secret où ira la table au prochain déplacement, quel que soit le vote. Vous le verrez en partant, sans savoir qui.";

        /// <summary>Le sabotage que le possédé a choisi et dont il doit encore montrer la case (null : aucun, ou il n'est plus possible).</summary>
        private F.GridCoupV GridCoupPicked(F.GridV g)
        {
            if (_gridCoupPick < 0) return null;
            F.GridCoupV c = g.coups.FirstOrDefault(x => x.id == _gridCoupPick);
            if (c == null || !c.can || c.used || c.dirs.Count == 0) { _gridCoupPick = -1; return null; }   // « can » dit déjà : phase du vote, et une case voisine s'y prête
            return c;
        }

        // ------------------------------------------------------------------ le plateau

        private void GridBoard(Transform parent, PlayerView v, F.FlowView f, float x0, float y0, float cell, bool vote, bool noHere = false)
        {
            F.GridV g = f.grid;
            int me = v.playerId;
            int n = Mathf.Max(1, g.n), rows = GridRows(g);
            Vector2 origin = GridOrigin(g, x0, y0, cell); x0 = origin.x; y0 = origin.y;
            // Le plateau de l'intro (Resources/Ui : plateau_feuille, case_tuile, pion_epingle ; Docs/maquette-vfx/livrekit.js) : une feuille crème
            // cernée d'encre, des cases aux coins ronds, sombres face cachée et crème une fois découvertes, l'épingle rouge là où est la table.
            // Sans ces images, l'ancien plateau à cases carrées reste.
            Sprite tile = _art != null ? _art.Ui("case_tuile") : null;
            bool intro = tile != null;
            float s = intro ? Mathf.Round(cell * 0.9f) : cell - 6f;
            // la case n'a pas la même taille à chaque étage : étiquettes, pastilles et flèches grandissent avec la case (dessinées pour une case de 88)
            float k = Mathf.Clamp(cell / 88f, 0.9f, 1.8f), kk = Mathf.Min(k, 1.5f);
            _feltCols = n; _feltRows = rows;
            DebugGridCases = 0; DebugGridSeen = 0; DebugGridLit = 0; DebugGridTrail = 0; DebugGridMotifs = 0;
            // le motif de l'étage, très pâle, sur chaque case face cachée : l'échelle, l'étoile, la feuille, les vagues, le tampon, la coupe
            string motif = g.floors > 1 && g.theme >= 1 && g.theme <= 6 ? "motif_etage_" + g.theme : null;
            List<F.GridAnnounceV> lit = g.announces.Where(a => !a.old && _gridChecked.Contains(GridAnnKey(a))).ToList();
            int myDir = vote && me >= 0 && me < g.votes.Count ? g.votes[me] : -2;
            if (vote && DebugForceMyDir >= 0) myDir = DebugForceMyDir;
            Sprite sheetArt = intro && _art != null ? _art.Ui("plateau_feuille") : null;
            Image sheet = GridBox(parent, sheetArt != null ? Color.white : GridDark, "Plateau");
            if (sheetArt != null)
            {
                // l'image fait 800 de côté pour une feuille de 770 posée en (6, 6) ; la feuille dépasse les cases de 14
                sheet.sprite = sheetArt;
                float qx = (n * cell + 28f) / 770f, qy = (rows * cell + 28f) / 770f;
                PlaceTL(sheet.rectTransform, x0 - 14f - 6f * qx, y0 - 14f - 6f * qy, 800f * qx, 800f * qy);
            }
            else PlaceTL(sheet.rectTransform, x0 - 6f, y0 - 6f, n * cell + 12f, rows * cell + 12f);

            // 1. le fond de chaque case
            var backs = new Dictionary<int, Image>();
            foreach (F.GridCaseV c in g.cases)
            {
                float cx = x0 + (c.x + 0.5f) * cell, cy = y0 + (c.y + 0.5f) * cell;
                Color region = UiKit.Hex(GridRegionHex[Mathf.Clamp(c.region, 0, 6)]);
                // face cachée pour la table (le possédé, lui, voit quand même ce qu'il y a dessous : c.kind != 0 et c.seen faux)
                Image bg = GridBox(parent, GridCaseColor(c, region), "Case " + c.x + "," + c.y);
                if (intro) bg.sprite = tile;
                Place(bg.rectTransform, cx, cy, s, s);
                backs[c.x + c.y * n] = bg;
                DebugGridCases++;
            }
            // 2. le chemin fait : une agrafe à cheval sur le bord entre deux cases traversées. Elle ne va plus d'un centre à l'autre :
            //    le trait passait sous le dessin et à travers le mot de la case (capture du 9 décembre).
            int hereIdx = g.x + g.y * n;
            for (int i = 1; i < g.trail.Count; i++)
            {
                int a = g.trail[i - 1], b = g.trail[i];
                // pendant le vote, une flèche verte est posée sur chaque bord de la case où l'on est : pas d'agrafe dessous
                if (vote && (a == hereIdx || b == hereIdx)) continue;
                float ax = x0 + (a % n + 0.5f) * cell, ay = y0 + (a / n + 0.5f) * cell, bx = x0 + (b % n + 0.5f) * cell, by = y0 + (b / n + 0.5f) * cell;
                Image seg = GridBox(parent, new Color(0.114f, 0.102f, 0.137f, 0.5f), "Chemin");
                bool flat = Mathf.Abs(ay - by) < 1f;
                float tw = 7f * kk, len = cell * 0.24f;
                Place(seg.rectTransform, (ax + bx) * 0.5f, (ay + by) * 0.5f, flat ? len : tw, flat ? tw : len);
                DebugGridTrail++;
            }
            // 3. ce qu'on voit sur chaque case
            foreach (F.GridCaseV c in g.cases)
            {
                float cx = x0 + (c.x + 0.5f) * cell, cy = y0 + (c.y + 0.5f) * cell;
                Image bg = backs[c.x + c.y * n];
                bool here = c.x == g.x && c.y == g.y;
                bool door = g.doorX == c.x && g.doorY == c.y;
                Color region = UiKit.Hex(GridRegionHex[Mathf.Clamp(c.region, 0, 6)]);
                RectTransform top = UiKit.Rect("Dessus " + c.x + "," + c.y, parent);
                Place(top, cx, cy, s, s);
                if (c.kind != 0)
                {
                    DebugGridSeen++;
                    bool secret = !c.seen; // la table ne la voit pas : seul le possédé (toute la carte) ou le Chef (les quatre voisines) la voit
                    if (!secret && !(intro && g.floors > 1)) // aux étages, toutes les cases ont la même région : pas de trait
                    {
                        // (coins ronds : le trait de région s'arrête avant eux et remonte au-dessus du cerne)
                        Image strip = GridBox(top, region, "Région");
                        if (intro) Local(strip.rectTransform, 0f, s * 0.5f - 4f * k - 5f, s * 0.74f, 6f * k);
                        else Local(strip.rectTransform, 0f, s * 0.5f - 4f * k, s, 8f * k);
                    }
                    Image ic = Img(top, GridKindPicto(c.kind), "Picto");
                    Local(ic.rectTransform, 0f, (intro ? -12f : -9f) * k, s * 0.5f, s * 0.5f);
                    if (ic.sprite == null || (intro && here)) ic.enabled = false; // là où est la table, l'épingle prend la place du dessin
                    else if (c.done) ic.color = new Color(1f, 1f, 1f, 0.45f);
                    else if (secret) ic.color = new Color(1f, 1f, 1f, 0.8f);
                    if (c.rigged) DebugGridRigged++;
                    TextMeshProUGUI lab = Txt(top, c.rigged ? "FAUSSÉE" : GridKindShort(c.kind), 12, c.trap || c.rigged || door ? (secret ? UiKit.Hex(0xffb09a) : UiKit.Hex(0x8e1f14)) : secret ? UiKit.Cream : c.done ? CountGrey : UiKit.Ink, true);
                    lab.enableAutoSizing = true; lab.fontSizeMin = 8; lab.fontSizeMax = Mathf.Min(12f * k, 17f); // sur la carte de 5, les mots restent sobres et ne touchent pas les bords
                    Local(lab.rectTransform, 0f, s * 0.5f - 19f * k - (intro ? 5f : 0f), s - 12f * k, 16f * k);
                }
                else if (motif != null)
                {
                    Image wm = Img(top, motif, "Motif de l'étage");
                    if (wm.sprite == null) wm.enabled = false;
                    else { wm.color = new Color(1f, 1f, 1f, 0.16f); Local(wm.rectTransform, 0f, 0f, s * 0.5f, s * 0.5f); DebugGridMotifs++; }
                }
                else if (intro)
                {
                    // sans motif d'étage : le losange du dos des cases de l'intro
                    Image dm = Img(top, "case_losange", "Losange");
                    if (dm.sprite == null) dm.enabled = false;
                    else { dm.color = new Color(1f, 1f, 1f, 0.7f); dm.raycastTarget = false; Local(dm.rectTransform, 0f, 0f, s * 0.44f, s * 0.44f); }
                }
                string tipTitle = GridKindName(c.kind) + (c.done ? " (traversée)" : "");
                string tipText = GridKindText(c.kind, g);
                if (c.kind != 0 && !c.seen) tipText += f.possessed
                    ? " La table ne voit pas encore cette case : toi seul sais ce qu'il y a dessous."
                    : " Tu la vois parce que tu es le Chef : le reste de la table, non. Dis-leur ce que tu veux.";
                if (c.trap && c.seen) tipText += " La table, elle, croit voir : " + GridKindName(c.mask).ToLowerInvariant() + ".";
                if (c.rigged) tipText += " Tu as faussé cette case : si la table y entre, la Porte saute ailleurs sur la carte.";
                if (door) tipText = "La Porte est ici. Toi seul le sais. " + tipText;
                TipOnText(bg.rectTransform, tipTitle + "  ·  " + GridRegionName(g, c.region), tipText);

                bool isLit = lit.Count > 0 && lit.All(a => Mathf.Abs(c.x - a.x) + Mathf.Abs(c.y - a.y) == a.val);
                if (isLit)
                {
                    Image glow = GridBox(top, new Color(0.95f, 0.75f, 0.2f, c.kind == 0 ? 0.55f : 0.3f), "Compatible");
                    if (intro) glow.sprite = tile;
                    Local(glow.rectTransform, 0f, 0f, s, s);
                    glow.transform.SetAsFirstSibling();
                    GridFrame(top, s, UiKit.Ochre, 5f);
                    DebugGridLit++;
                }
                if (door) GridFrame(top, s, UiKit.Red, 4f);
                if (here && !noHere)   // noHere : la scène du pas dessine elle-même ce cadre, qui glisse d'une case à l'autre
                {
                    GridFrame(top, s + 6f, UiKit.Red, 6f);
                    GridPin(top, s);
                    GridHereTag(top, s, kk);
                }
                // les annonces faites depuis cette case : un rond par annonce, à la couleur de celui qui l'a dite, dans les coins du haut
                // (la plus récente à droite, la précédente à gauche) : au milieu, elles couvraient le dessin de la case, la flèche verte de la
                // case voisine ou la tête de l'épingle (capture du PC, 13 décembre : « ICI » et l'annonce à moitié cachées).
                // Là où est la table, « ICI » prend le coin gauche : la plus récente seule, en miroir ; les autres reviennent quand la table repart.
                List<F.GridAnnounceV> said = g.announces.Where(a => a.x == c.x && a.y == c.y).OrderByDescending(a => a.step).Take(here ? 1 : 2).ToList();
                for (int q = 0; q < said.Count; q++)
                {
                    F.GridAnnounceV a = said[q];
                    Image dot = Img(top, "pastille_nombre", "Annonce " + a.val);
                    Color col = GridAuthorColor(f, a.by);
                    dot.color = a.old ? new Color(col.r, col.g, col.b, 0.4f) : col;
                    float ds = (here ? GridHereTagW : 24f) * kk;
                    if (here) Local(dot.rectTransform, s * GridHereInset - ds * 0.5f, -s * GridHereInset + ds * 0.5f, ds, ds);
                    else Local(dot.rectTransform, (q == 0 ? 1f : -1f) * (s * 0.5f - 14f * kk), -s * 0.5f + 14f * kk, ds, ds);
                    TextMeshProUGUI nt = Txt(dot.transform, a.val.ToString(), 13f * kk * ds / (24f * kk), UiKit.Cream, true);
                    UiKit.Stretch(nt.rectTransform);
                }
            }
            // 3 bis. les traits de feutre de tous, par-dessus les cases ; chaque case reçoit les gestes du feutre (pas dans la scène du pas),
            //    et la feuille dessous aussi : un trait commencé entre deux cases ou sur le bord ne partait pas (Loïc, 13 décembre :
            //    « on ne peut dessiner sur la carte que si on commence à le faire depuis une case, entre ça bug »)
            FeltLayer(parent, x0, y0, cell, noHere ? null : backs.Values.Append(sheet));
            // 4. les directions : une flèche sur le bord de la case, et la case voisine se clique
            F.GridCoupV sab = vote ? GridCoupPicked(g) : null;
            if (sab != null)
            {
                // un sabotage est choisi : ses cases voisines sont cerclées de violet et se cliquent ; on ne vote pas une direction en même temps
                int sid = sab.id;
                foreach (int d in sab.dirs)
                {
                    int dd = d;
                    if (d < 0 || d > 3) continue;
                    int tx = g.x + GridDx[d], ty = g.y + GridDy[d];
                    if (tx < 0 || ty < 0 || tx >= n || ty >= rows || !backs.TryGetValue(tx + ty * n, out Image target)) continue;
                    MakeClickable(target, () => { if (FeltJustDrew) return; _gridCoupPick = -1; PlayFlow(FK.Coup, sid, dd); });
                    DebugTarget("grid:sabcase" + d, target);
                    RectTransform ring = UiKit.Rect("Cible du sabotage", parent);
                    Place(ring, x0 + (tx + 0.5f) * cell, y0 + (ty + 0.5f) * cell, s, s);
                    GridFrame(ring, s + 4f, GridViolet, 6f);
                }
            }
            else if (vote && GridCanRoute(g, me))
            {
                foreach (int d in g.dirs)
                {
                    int dd = d;
                    int tx = g.x + GridDx[d], ty = g.y + GridDy[d];
                    if (tx < 0 || ty < 0 || tx >= n || ty >= rows || !backs.TryGetValue(tx + ty * n, out Image target)) continue;
                    MakeClickable(target, () => { if (FeltJustDrew) return; PlayFlow(FK.MapMove, dd); });
                    DebugTarget("grid:case" + d, target);
                    float hx = x0 + (g.x + 0.5f) * cell, hy = y0 + (g.y + 0.5f) * cell;
                    Image arrow = Img(parent, "picto_fleche", "Vers le " + GridDirNames[d].ToLowerInvariant());
                    // à cheval sur le bord, entre l'épingle et la case voisine : sa tige s'arrête au-dessus de la tête de l'épingle, sa pointe
                    // dans l'espace entre les cases, avant le bord de la voisine (capture du PC, 13 décembre : à 32, la pointe mordait de 2 ou
                    // 3 px sur ce bord). La direction choisie ne grandit plus (44 : elle mordait sur l'épingle) : elle reste pleine, les autres pâlissent.
                    GridArrowFit(s, cell, kk, out float size, out float off);
                    Place(arrow.rectTransform, hx + GridDx[d] * off, hy + GridDy[d] * off, size, size);
                    arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f * d);
                    if (myDir >= 0 && myDir != d) arrow.color = new Color(1f, 1f, 1f, 0.6f);   // à 0,45 on les devinait à peine sur le cadre rouge (PC, 13 déc.)
                }
            }
        }

        /// <summary>Tests (lot V) : montre cette direction comme choisie par moi pendant le vote (−1 : le vrai vote).</summary>
        public static int DebugForceMyDir = -1;

        /// <summary>
        /// La taille et la place (distance au centre de la case) des flèches de direction. Mesuré sur la capture du PC du 13 décembre
        /// (carte de 7, case de 95) : la tête de l'épingle monte à 0,384 de la case, le bord dessiné de la case voisine commence à
        /// cell − 0,468 de la case ; l'image picto_fleche va de 0,383 (bout de la tige) à 0,398 (pointe) de sa taille autour de son centre.
        /// La flèche tient entre les deux, avec 2 px côté épingle et 3 px côté voisine ; au plus 32 (carte de 5 : 37, de 7 : 26, de 9 : 18).
        /// </summary>
        private static void GridArrowFit(float s, float cell, float kk, out float size, out float off)
        {
            // 3 px côté voisine : son bord dessiné ondule, à 1,5 la flèche de l'ouest le touchait (PC, 13 décembre)
            float inner = 0.384f * s + 2f, tip = cell - 0.468f * s - 3f;
            size = Mathf.Clamp((tip - inner) / 0.781f, 12f, 32f * kk);
            off = inner + 0.383f * size + Mathf.Max(0f, (tip - inner) - 0.781f * size) * 0.5f;
        }

        // L'étiquette « ICI » et l'annonce de la case où est la table : chacune dans un coin du haut, en dedans du cadre rouge
        // (le trait dessiné de case_cadre s'arrête à 0,433 de la case dans les coins), sans toucher la tête de l'épingle au milieu.
        private const float GridHereInset = 0.41f, GridHereTagW = 20f;

        /// <summary>L'étiquette rouge « ICI » dans le coin haut gauche de la case où est la table (plateau et scène du pas).</summary>
        private void GridHereTag(Transform top, float s, float kk)
        {
            float w = GridHereTagW * kk, h = 17f * kk;
            Image tag = GridBox(top, UiKit.Red, "Ici");
            Local(tag.rectTransform, -s * GridHereInset + w * 0.5f, -s * GridHereInset + h * 0.5f, w, h);
            TextMeshProUGUI it = Txt(tag.transform, "ICI", 11f * kk, UiKit.Cream, true);
            it.enableAutoSizing = true; it.fontSizeMin = 7f; it.fontSizeMax = 11f * kk;
            UiKit.Stretch(it.rectTransform);
        }

        /// <summary>L'épingle rouge de l'intro, plantée dans la case où est la table (rien sans l'image Resources/Ui/pion_epingle).</summary>
        private void GridPin(Transform top, float s)
        {
            Image pin = Img(top, "pion_epingle", "Épingle");
            if (pin.sprite == null) { pin.enabled = false; return; }
            pin.raycastTarget = false;
            // sa pointe s'arrête au-dessus du mot de la case (« DÉPART » se lisait « DE…ART » : retour du PC, 10 décembre)
            Local(pin.rectTransform, 0f, -s * 0.17f, s * 0.32f, s * 0.32f * 112f / 72f);
        }

        /// <summary>
        /// Les pas avant la Nuit, comme dans l'intro : une empreinte par pas (pleine une fois fait), et au bout le soleil, qui devient l'éclipse
        /// quand la Nuit est tombée. right : le bord droit de la rangée. Rien sans les images (Resources/Ui/pas_vide, pas_fait).
        /// </summary>
        private void GridPips(Transform parent, float right, float y, int night, int steps, bool nightOn)
        {
            DebugGridPips = 0;
            if (_art == null || _art.Ui("pas_vide") == null || _art.Ui("pas_fait") == null || (night <= 0 && !nightOn)) return;
            // la Nuit tombée sans nombre de pas connu : l'éclipse seule (retour du PC, 10 décembre)
            int n = Mathf.Clamp(night, 0, 16);
            float gap = n > 0 ? Mathf.Min(34f, 420f / n) : 34f, x = right - 52f - (n - 1) * gap;
            for (int i = 0; i < n; i++)
            {
                Image p = Img(parent, i < steps ? "pas_fait" : "pas_vide", "Pas " + (i + 1));
                p.raycastTarget = false;
                Place(p.rectTransform, x + i * gap, y + (i % 2 == 0 ? -4f : 4f), 30f, 21f);
                p.rectTransform.localEulerAngles = new Vector3(0f, 0f, i % 2 == 0 ? 14f : -14f);
                DebugGridPips++;
            }
            Image sun = Img(parent, nightOn ? "etat_ombre" : "orbe_energie", nightOn ? "Éclipse" : "Soleil");
            if (sun.sprite == null) { sun.enabled = false; return; }
            sun.raycastTarget = false;
            Place(sun.rectTransform, right - 18f, y, 36f, 36f);
        }
        /// <summary>Pour le test : le chiffre écrit au bout de la jauge de l'Éveil (« +45 % »), vide sans jauge.</summary>
        public string DebugGridAwake = "";
        /// <summary>Les pas de toute la partie qui remplissent la jauge de l'Éveil jusqu'au bout (au-delà, elle reste pleine).</summary>
        private const int AwakeFullSteps = 40;

        /// <summary>
        /// L'Éveil des anges, au-dessus du plateau, à droite du feutre (x 270 à 822 ; le feutre finit à x 248, le plateau commence à y 196).
        /// Loïc, 20 décembre : « il faut que les monstres soient de plus en plus forts à force que les joueurs se déplacent, pour punir le
        /// fait de ne pas trouver vite la porte ». Chaque pas de la partie fait monter la jauge et le « +N % » ; la bulle dit la règle.
        /// Les empreintes de la Nuit (GridPips) prenaient cette place ; sans la Nuit (retirée le 10 décembre), elle était vide.
        /// </summary>
        private void GridAwake(Transform parent, F.GridV g, float y)
        {
            DebugGridAwake = "";
            if (g == null) return;
            int steps = Mathf.Max(0, g.totalSteps);
            Color red = UiKit.Hex(0xb8452f);
            Image eye = Img(parent, "picto_oeil", "Éveil");
            if (eye.sprite != null) { Place(eye.rectTransform, 286f, y, 38f, 25f); eye.color = red; eye.raycastTarget = false; }
            else eye.enabled = false;
            TextMeshProUGUI lab = Txt(parent, "ÉVEIL DES ANGES", 17, CountGrey, true, TextAlignmentOptions.MidlineLeft, 1);
            lab.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceTL(lab.rectTransform, 312f, y - 12f, 196f, 24f);
            lab.raycastTarget = false;
            const float bx = 516f, bw = 210f, bh = 16f;
            Image track = GridBox(parent, new Color(0.11f, 0.10f, 0.14f, 0.22f), "Jauge de l'Éveil");
            PlaceTL(track.rectTransform, bx, y - bh * 0.5f, bw, bh);
            track.raycastTarget = false;
            float fill = Mathf.Clamp01(steps / (float)AwakeFullSteps);
            if (fill > 0f)
            {
                Image bar = GridBox(parent, red, "Éveil rempli");
                PlaceTL(bar.rectTransform, bx, y - bh * 0.5f, bw * fill, bh);
                bar.raycastTarget = false;
            }
            // un cran tous les 10 pas : on voit la jauge avancer pas à pas
            for (int t = 10; t < AwakeFullSteps; t += 10)
            {
                Image tick = GridBox(parent, new Color(0.96f, 0.93f, 0.86f, 0.9f), "Cran " + t);
                PlaceTL(tick.rectTransform, bx + bw * t / AwakeFullSteps - 1f, y - bh * 0.5f, 2f, bh);
                tick.raycastTarget = false;
            }
            string val = "+" + g.awake + " %";
            TextMeshProUGUI num = Txt(parent, val, 22, red, true, TextAlignmentOptions.MidlineRight);
            num.textWrappingMode = TextWrappingModes.NoWrap;
            PlaceTL(num.rectTransform, 732f, y - 15f, GridX0 + GridSide - 732f, 30f);
            num.raycastTarget = false;
            // la bulle, sur toute la rangée
            Image hit = GridBox(parent, new Color(0f, 0f, 0f, 0f), "Bulle de l'Éveil");
            PlaceTL(hit.rectTransform, 270f, y - 13f, GridX0 + GridSide - 270f, 26f);
            hit.raycastTarget = true;
            TipOnText(hit.rectTransform, "L'Éveil des anges",
                "Chaque pas sur la carte réveille les anges, pour toute la partie. Après " + steps + " pas, leur vie et leurs coups atteignent "
                + val + " de leur force de départ. Plus la table tarde à trouver la Porte, plus les combats sont durs.");
            DebugGridAwake = val;
        }

        /// <summary>Pour le test : combien d'empreintes de pas sont dessinées au-dessus du plateau.</summary>
        public int DebugGridPips;

        /// <summary>Ce que la table voit de loin, d'après le réglage des règles (GrandMapRules.SeeGardiens, SeeHotels, SeeChrist).</summary>
        private static string GridFarSight()
        {
            var k = new F.GrandMapRules();
            var far = new List<string>();
            if (k.SeeGardiens) far.Add("les Gardiens");
            if (k.SeeHotels) far.Add("les Carole Hotels");
            if (k.SeeChrist) far.Add("le Christ cosmique");
            if (far.Count == 0) return "Tout le reste se découvre en marchant.";
            return "On voit de loin : " + string.Join(", ", far) + ".";
        }

        /// <summary>Pour le test : nombre de cases de l'échelle des étages dessinées, et l'étage cerclé (1 = le premier ; 0 : pas d'échelle).</summary>
        public int DebugGridFloorBoxes, DebugGridFloorNow;

        /// <summary>Sous le plateau : l'échelle des étages (demande de Loïc, 9 décembre : des étages, le dernier est celui de Melchisédech ; trois depuis le soir du 9).
        /// Ceux d'avant, celui où est la table (cerclé de rouge, avec son nom et sa couleur), ceux d'après.</summary>
        private void GridFloors(Transform parent, F.GridV g, float x0, float y, float w)
        {
            int n = Mathf.Max(1, g.floors);
            const float gap = 8f, h = 34f;
            bool nowLast = g.floor >= n - 1;
            float wide = nowLast ? 360f : 300f, lastW = nowLast ? 0f : 196f;
            int others = n - 1 - (nowLast ? 0 : 1);
            float small = others > 0 ? (w - wide - lastW - gap * (n - 1)) / others : 0f;
            float x = x0;
            DebugGridFloorBoxes = 0; DebugGridFloorNow = g.floor + 1;
            for (int i = 0; i < n; i++)
            {
                bool cur = i == g.floor, past = i < g.floor, last = i == n - 1;
                float bw = cur ? wide : last ? lastW : small;
                Image box = GridBox(parent, cur ? GridSeenPaper : past ? GridDonePaper : GridBack, "Étage " + (i + 1));
                PlaceTL(box.rectTransform, x, y, bw, h);
                if (cur) GridFrameRect(box.transform, bw, h, UiKit.Red, 4f);
                float pad = 10f;
                if (cur)
                {
                    Image chip = GridBox(box.transform, UiKit.Hex(GridRegionHex[Mathf.Clamp(g.theme, 0, 6)]), "Couleur de l'étage");
                    Local(chip.rectTransform, -bw * 0.5f + 17f, 0f, 14f, 14f);
                    UiKit.InkOutline(chip.gameObject, 2f);
                    pad = 38f; // la pastille de couleur (jusqu'à 24 px du bord) puis un vrai blanc avant le mot : il la touchait presque
                }
                // au dernier étage, la case dit les deux noms : le lieu (comme le titre de la carte) et celui qui garde sa Porte
                string label = last && !cur ? "MELCHISÉDECH" : "ÉTAGE " + (i + 1) + (cur ? "  ·  " + Caps(g.floorName) + (last ? "  ·  MELCHISÉDECH" : "") : past ? "  ·  PASSÉ" : "");
                TextMeshProUGUI t = Txt(box.transform, label, cur ? 18 : 16, cur ? UiKit.Ink : past ? CountGrey : UiKit.Cream, cur || last, TextAlignmentOptions.Center, 1);
                t.enableAutoSizing = true; t.fontSizeMin = 11; t.fontSizeMax = cur ? 18 : 16;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                if (cur) Local(t.rectTransform, (pad - 12f) * 0.5f, 0f, bw - pad - 12f, h - 8f);
                else Local(t.rectTransform, 0f, 0f, bw - 12f, h - 8f);
                TipOnText(box.rectTransform, "Les étages", "Le Paradis a " + n + " étages. À chacun, une Porte gardée par un sous-boss. Tout en haut, Melchisédech."
                    + (cur ? " Vous êtes ici." : past ? " Celui-ci est derrière vous." : ""));
                DebugGridFloorBoxes++;
                x += bw + gap;
            }
        }

        /// <summary>Sous le plateau : les six régions et leur couleur.</summary>
        private void GridLegend(Transform parent, float x0, float y, float w)
        {
            // chaque nom prend sa largeur, l'écart restant est réparti : « Le Firmament » et « La Mer de Verre » ne touchent plus leur voisin
            var texts = new List<TextMeshProUGUI>();
            float used = 0f;
            for (int r = 1; r <= 6; r++)
            {
                TextMeshProUGUI t = Txt(parent, GridRegionNames[r], 15, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                float tw = Mathf.Ceil(t.Measure(GridRegionNames[r]).x) + 4f;
                texts.Add(t);
                used += 20f + tw;
            }
            float size = 15f;
            if (used > w) { size = Mathf.Max(11f, 15f * w / used); }
            float gap = Mathf.Max(8f, (w - used * size / 15f) / 5f);
            float x = x0;
            for (int r = 1; r <= 6; r++)
            {
                TextMeshProUGUI t = texts[r - 1];
                t.fontSize = size;
                float tw = Mathf.Ceil(t.Measure(GridRegionNames[r]).x) + 4f;
                Image chip = GridBox(parent, UiKit.Hex(GridRegionHex[r]), "Région " + GridRegionNames[r]);
                PlaceTL(chip.rectTransform, x, y - 7f, 14f, 14f);
                PlaceTL(t.rectTransform, x + 20f, y - 11f, tw, 22f);
                x += 20f + tw + gap;
            }
        }

        // la carte en grand (C) : le nom de l'étage à gauche, le plateau au milieu, les étages dessous (Docs/maquette-vfx/cartegrande.js lit ces mesures)
        private const float CgSide = 812f, CgX = 554f, CgY = 108f, CgTextX = 277f, CgTextW = 470f, CgFloorY = 466f, CgNameY = 546f, CgRightX = 1643f, CgMotifY = 460f, CgMotif = 300f, CgHintY = 680f;
        // le pas : à droite, la direction, la case où la table arrive, son nom
        private const float CgDirY = 366f, CgCaseY = 516f, CgCase = 190f, CgKindY = 672f;

        /// <summary>La carte par-dessus l'écran en cours (C, ou l'icône de la carte) : le plateau seul, pour regarder. Depuis le 24 décembre,
        /// sur un fond plein à la couleur de l'étage (comme son affiche, GridStep.cs), et non plus dans une boîte crème par-dessus l'écran voilé.</summary>
        private void ShowGridOverlay()
        {
            F.FlowView f = Flow;
            if (f == null || f.grid == null || !f.grid.on || _v == null) return;
            ClosePopup();
            _popupOpen = true;
            RectTransform root = UiKit.Rect(MapOverlayName, _popup);
            UiKit.Stretch(root);
            F.GridV g = f.grid;
            bool floors = g.floors > 1;
            Color ground;
            Image veil = GridStageOn(root, g, out ground);
            veil.raycastTarget = true;
            var vb = veil.gameObject.AddComponent<Button>();
            vb.transition = Selectable.Transition.None;
            vb.onClick.AddListener(ClosePopup);
            float cell = CgSide / GridSpan(g);
            Sprite motif = floors && g.theme >= 1 && g.theme <= 6 && _art != null ? _art.Ui("motif_etage_" + g.theme) : null;
            if (motif != null)
            {
                Image m = Img(root, "motif_etage_" + g.theme, "Motif de l'étage"); m.raycastTarget = false; m.preserveAspect = true;
                m.color = UiKit.Glow(ground, 0.45f);
                Place(m.rectTransform, CgRightX, CgMotifY, CgMotif, CgMotif);
            }
            GridBoard(root, _v, f, CgX, CgY, cell, false);
            if (floors) GridFloors(root, g, CgX, CgY + CgSide + 30f, CgSide);
            else GridLegend(root, CgX, CgY + CgSide + 44f, CgSide);
            GridOverlayText(root, "C ou Échap pour refermer", 22, false, CgRightX, CgHintY, 400f, 36f);
        }

        /// <summary>Le fond plein à la couleur de l'étage, sous la barre du haut, ses rayons, et le nom de l'étage à gauche : la carte en grand et le pas.</summary>
        private Image GridStageOn(RectTransform root, F.GridV g, out Color ground)
        {
            bool floors = g.floors > 1;
            ground = Color.Lerp(UiKit.Hex(GridRegionHex[Mathf.Clamp(g.theme, 0, 6)]), UiKit.Ink, 0.34f);
            Image flat = GridBox(root, ground, "Fond de l'étage");
            PlaceTL(flat.rectTransform, -400f, 62f, StageW + 800f, StageH + 400f); // la barre du haut reste visible
            RectTransform frame = UiKit.Rect("Rayons, sous la barre", root);
            PlaceTL(frame, -400f, 62f, StageW + 800f, StageH);
            frame.gameObject.AddComponent<RectMask2D>();
            Image rays = Img(frame, "notes_rayons", "Rayons"); rays.raycastTarget = false;
            if (rays.sprite == null) rays.enabled = false;
            rays.color = UiKit.Glow(ground, NsRays);
            Local(rays.rectTransform, 0f, CgY + CgSide * 0.5f - 62f - StageH * 0.5f, NsRaysSize, NsRaysSize);
            GridOverlayText(root, floors ? "ÉTAGE " + (g.floor + 1) + " SUR " + g.floors : "LA CARTE", 26, true, CgTextX, CgFloorY, CgTextW, 40f);
            string place = floors && !string.IsNullOrEmpty(g.floorName) ? g.floorName : "Le Paradis";
            Gothic(GridOverlayText(root, Caps(place), 66, true, CgTextX, CgNameY, CgTextW, 86f), place);
            return flat;
        }

        private TextMeshProUGUI GridOverlayText(Transform parent, string s, float size, bool bold, float cx, float cy, float w, float h)
        {
            TextMeshProUGUI t = Txt(parent, s, size, UiKit.Cream, bold, TextAlignmentOptions.Center, bold ? 4 : 0);
            Place(t.rectTransform, cx, cy, w, h);
            t.enableAutoSizing = true; t.fontSizeMin = Mathf.Min(size, 14f); t.fontSizeMax = size;
            t.textWrappingMode = TextWrappingModes.NoWrap; t.raycastTarget = false;
            return t;
        }
    }
}
