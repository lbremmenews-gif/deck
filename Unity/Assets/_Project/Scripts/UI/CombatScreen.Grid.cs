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
    /// à droite ce qu'il faut faire maintenant (montrer une direction, élire le Chef, lire la Lanterne, voter un lieu, lire ce qui s'est passé),
    /// puis tout ce qui a été dit sur la Porte (cocher une annonce allume les cases à cette distance), puis les coups du possédé.
    /// Vue : FlowView.grid (GridV). Intentions : MapMove, Elect, Announce, Coup, PlaceVote, MapAck.
    /// Contrat : /mnt/project-files/grande-carte/CONTRAT_VUE.md (fil « Refondre le jeu en grande carte ouverte »).
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Pour le test : cases dessinées, cases vues, cases allumées par les annonces cochées, lignes d'annonces, boutons de direction.</summary>
        public int DebugGridCases, DebugGridSeen, DebugGridLit, DebugGridAnnounces, DebugGridDirs, DebugGridCoups;
        public string DebugGridPhase = "", DebugGridTitle = "";

        private const float GridX0 = 56f, GridY0 = 176f, GridCell = 88f; // 88 : la légende des régions tient au-dessus de la ligne du lecteur
        private const float GridRx = 950f, GridRw = 930f;
        /// <summary>Pour le test : le mot « cases sombres : toi seul les vois » est posé (vue du possédé seulement).</summary>
        public bool DebugGridDarkNote;
        private readonly HashSet<string> _gridChecked = new HashSet<string>();
        private string _gridKey = "";
        private int _gridElectPick = -2;

        private static readonly string[] GridRegionNames = { "", "L'Échelle", "Le Firmament", "Le Jardin", "La Mer de Verre", "La Cité", "Salem" };
        private static readonly int[] GridRegionHex = { 0x8a8478, 0xb9a07a, 0x7f9fc4, 0x7fae7a, 0x6fb3b0, 0xc79a5a, 0xb8736a };
        private static readonly string[] GridDirNames = { "NORD", "EST", "SUD", "OUEST" };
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
        public int DebugGridSabDirs, DebugGridRigged, DebugGridCoupsDone;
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
                default: return "";
            }
        }

        private static string GridKindText(int k)
        {
            switch (k)
            {
                case 1: return "La table est partie d'ici.";
                case 2: return "Des anges. Après la victoire, chacun choisit un paquet de cartes.";
                case 3: return "Un combat plus dur, mieux payé.";
                case 4: return "Une rencontre et un choix à voter. Parfois autre chose.";
                case 5: return "Rien à combattre. Chacun améliore une carte gagnée ; s'il n'en a pas, une carte de départ sort de son jeu.";
                case 6: return "Un coffre : une relique.";
                case 7: return "On s'y repose, on y améliore ou on y retire des cartes.";
                case 8: return "Un combat dur. Vaincu, le Gardien dit la vraie distance jusqu'à la Porte, et la table tient Conseil.";
                case 9: return "Un événement rare, qu'on ne trouve qu'ici.";
                case 10: return "Une couronne, une seule : la table choisit qui la porte.";
                case 11: return "Si elle sonne, la Porte bouge et tout ce qui a été annoncé avant ne vaut plus rien.";
                case 12: return "Un piège : chacun y perd des PV et Melchisédech se renforce pour le combat final.";
                case 13: return "Il jure une distance jusqu'à la Porte. Il a raison une fois sur deux.";
                case 14: return "Melchisédech la garde. Y entrer lance le combat final.";
                case 15: return "La table peut y donner le bras de l'un des siens, contre une relique et des cartes améliorées.";
                case 16: return "Une source tiède : le bras donné y repousse.";
                default: return "On ne voit que les cases voisines de la table. " + GridFarSight();
            }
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
            Image a = GridBox(top, col, "Cadre haut"); Local(a.rectTransform, 0, -s * 0.5f + px * 0.5f, s, px);
            Image b = GridBox(top, col, "Cadre bas"); Local(b.rectTransform, 0, s * 0.5f - px * 0.5f, s, px);
            Image c = GridBox(top, col, "Cadre gauche"); Local(c.rectTransform, -s * 0.5f + px * 0.5f, 0, px, s);
            Image d = GridBox(top, col, "Cadre droit"); Local(d.rectTransform, s * 0.5f - px * 0.5f, 0, px, s);
        }

        private static string GridAnnKey(F.GridAnnounceV a) => a.x + "," + a.y + "," + a.val + "," + a.by + "," + a.step;

        private Color GridAuthorColor(F.FlowView f, int by)
        {
            if (by == -1) return UiKit.Ink;
            if (by == -2) return GridGold;
            F.SeatV s = f.seats.FirstOrDefault(x => x.player == by);
            return s != null ? ClassInk(s.classId) : UiKit.Ink;
        }

        private string GridAuthorName(F.FlowView f, int by, int me)
            => by == -1 ? "Un Gardien" : by == -2 ? "Le Christ cosmique" : ClueName(f, by, me);

        /// <summary>Ce qui change l'écran de la carte (pour ne le redessiner que quand il le faut).</summary>
        private static string GridSignature(F.FlowView f)
        {
            F.GridV g = f.grid;
            var sb = new StringBuilder();
            sb.Append(g.x).Append(',').Append(g.y).Append('|').Append(g.steps).Append('|').Append(g.chief).Append('|').Append(g.since).Append('|').Append(g.doorMoves)
              .Append('|').Append(g.lantern).Append('|').Append(g.placeId).Append('|').Append(g.title).Append('|').Append(g.acked).Append('|').Append(g.dime).Append(g.fog)
              .Append('|').Append(g.outgoing).Append('|').Append(g.lostArm).Append('|').Append(g.doorX).Append(',').Append(g.doorY).Append('|');
            foreach (int x in g.votes) sb.Append(x).Append(',');
            sb.Append('|');
            foreach (int d in g.dirs) sb.Append(d);
            sb.Append('|').Append(g.announces.Count).Append(':');
            foreach (F.GridAnnounceV a in g.announces) sb.Append(a.old ? 'o' : 'n');
            sb.Append('|').Append(g.facts.Count).Append('|').Append(g.lines.Count).Append('|').Append(g.options.Count).Append('|');
            foreach (F.SeatV s in f.seats) sb.Append(s.ready ? '1' : '0');
            sb.Append('|').Append(g.cases.Count(c => c.kind != 0)).Append('/').Append(g.cases.Count(c => c.done)).Append('|');
            foreach (F.GridCoupV c in g.coups) { sb.Append(c.can ? '1' : '0').Append(c.used ? 'u' : '-'); foreach (int d in c.dirs) sb.Append(d); sb.Append(','); }
            sb.Append('|').Append(g.cases.Count(c => c.rigged)).Append('/').Append(g.cases.Count(c => c.trap));
            return sb.ToString();
        }

        // ------------------------------------------------------------------ l'écran

        private void DrawGridV2(PlayerView v, F.FlowView f)
        {
            F.GridV g = f.grid;
            int me = v.playerId;
            var phase = (F.FlowPhase)f.phase;
            string key = f.phase + "|" + g.steps + "|" + g.chief + "|" + g.since;
            if (key != _gridKey) { _gridKey = key; _gridElectPick = -2; }
            DebugGridPhase = phase.ToString();
            DebugGridDirs = 0; DebugGridCoups = 0; DebugGridAnnounces = 0; DebugGridSabDirs = 0; DebugGridRigged = 0; DebugGridCoupsDone = 0;
            PaperBack(_phase);
            // La Nuit : quand elle est tombée, tout le papier s'assombrit ; les trois derniers pas avant elle, le compte passe au rouge.
            int nightLeft = (DebugGridNightAt >= 0 ? DebugGridNightAt : g.night) - g.steps;
            bool nightOn = nightLeft <= 0;
            DebugGridNight = nightOn;
            if (nightOn)
            {
                Image nv = GridBox(_phase, new Color(0.10f, 0.11f, 0.22f, 0.34f), "Nuit"); // à 0,18 (espace linéaire) le papier ne passait que de 215 à ~200 : on ne voyait pas la Nuit
                PlaceTL(nv.rectTransform, -200f, 66f, StageW + 400f, StageH + 400f);
                nv.raycastTarget = false;
            }

            // À gauche : le nom du lieu, où en est la marche, puis le plateau.
            TextMeshProUGUI head = Txt(_phase, "LE PARADIS", 34, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(head.rectTransform, GridX0, 84f, 400f, 44f);
            string region = g.cases.Where(c => c.x == g.x && c.y == g.y).Select(c => GridRegionNames[Mathf.Clamp(c.region, 0, 6)]).FirstOrDefault() ?? "";
            TextMeshProUGUI where = Txt(_phase, Caps(region), 19, CountGrey, true, TextAlignmentOptions.MidlineRight, 4);
            PlaceTL(where.rectTransform, GridX0 + 420f, 90f, GridCell * 9f - 420f, 32f);
            if (f.possessed)
            {
                // le possédé voit toute la carte : un mot dit ce que veulent dire les cases sombres (Loïc s'y est trompé sur une capture)
                TextMeshProUGUI dark = Txt(_phase, "cases sombres : toi seul les vois", 14, CountGrey, false, TextAlignmentOptions.MidlineLeft);
                dark.fontStyle = FontStyles.Italic;
                dark.enableAutoSizing = true; dark.fontSizeMin = 11; dark.fontSizeMax = 14;
                dark.textWrappingMode = TextWrappingModes.NoWrap;
                PlaceTL(dark.rectTransform, GridX0 + 266f, 96f, 250f, 26f);
                DebugGridDarkNote = true;
            }
            else DebugGridDarkNote = false;
            string status = "Pas " + g.steps + "  ·  " + (nightOn ? "la Nuit est tombée" : nightLeft <= 3 ? "la Nuit tombe dans " + nightLeft + " pas" : "la Nuit tombe au pas " + g.night)
                + (g.tribunalDone ? "" : "  ·  tribunal au pas " + g.tribunalAt);
            TextMeshProUGUI st = Txt(_phase, status, 20, nightLeft <= 3 ? UiKit.Red : UiKit.Ink, nightLeft <= 3, TextAlignmentOptions.MidlineLeft);
            st.enableAutoSizing = true; st.fontSizeMin = 14; st.fontSizeMax = 20;
            PlaceTL(st.rectTransform, GridX0, 132f, GridCell * 9f, 30f);
            TipOnText(st.rectTransform, "La marche", "Plus la table marche, plus les anges sont forts. Au pas " + g.night + ", la Nuit tombe : Melchisédech vient à vous, et il a eu le temps de se préparer.");
            GridBoard(_phase, v, f, GridX0, GridY0, GridCell, phase == F.FlowPhase.GrandMap);
            GridLegend(_phase, GridX0, GridY0 + GridCell * 9f + 24f, GridCell * 9f);
            FeltPen(_phase, f, 900f, GridY0 + 44f);

            // À droite : ce qu'il faut faire maintenant.
            string title, sub;
            switch (phase)
            {
                case F.FlowPhase.GrandMap:
                    title = "OÙ ALLER ?";
                    sub = "Chacun montre une direction, à patte levée. La majorité l'emporte ; à égalité, le Chef tranche.";
                    break;
                case F.FlowPhase.Election:
                    title = "QUI SERA CHEF ?";
                    sub = "Le Chef lit seul la Lanterne : elle dit à combien de pas se trouve la Porte. On ne vote pas pour soi" + (g.outgoing >= 0 ? ", ni pour le Chef sortant" : "") + ". Le vote est secret.";
                    break;
                case F.FlowPhase.Lantern:
                    title = "LA LANTERNE";
                    sub = g.lantern >= 0 ? "Toi seul vois ce chiffre. Annonce à la table ce que tu veux : la vérité, ou autre chose."
                        : GridAuthorName(f, g.chief, me) + " lit la Lanterne. Le chiffre n'est vu que du Chef : écoutez ce qu'il annonce.";
                    break;
                case F.FlowPhase.Place:
                    title = Caps(g.title);
                    sub = g.text;
                    break;
                default:
                    title = Caps(g.title);
                    sub = "";
                    break;
            }
            DebugGridTitle = title;
            TextMeshProUGUI tt = Txt(_phase, title, 38, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 3);
            tt.enableAutoSizing = true; tt.fontSizeMin = 22; tt.fontSizeMax = 38;
            PlaceTL(tt.rectTransform, GridRx, 82f, 740f, 50f); // s'arrête avant l'« onglet sombre » du possédé (x 1708 à 1904, y 82 à 126)
            if (!string.IsNullOrEmpty(sub))
            {
                TextMeshProUGUI sb = Txt(_phase, sub, 21, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                sb.fontStyle = FontStyles.Italic;
                sb.textWrappingMode = TextWrappingModes.Normal;
                sb.enableAutoSizing = true; sb.fontSizeMin = 14; sb.fontSizeMax = 21;
                PlaceTL(sb.rectTransform, GridRx, 136f, GridRw - 20f, 82f);
            }
            GridSeats(f, g, me);
            switch (phase)
            {
                case F.FlowPhase.GrandMap: GridMoveZone(f, g, me); break;
                case F.FlowPhase.Election: GridElectZone(f, g, me); break;
                case F.FlowPhase.Lantern: GridLanternZone(f, g, me); break;
                case F.FlowPhase.Place: GridPlaceZone(f, g, me); break;
                default: GridInfoZone(f, g, me); break;
            }
            GridSaid(f, g, me);
            GridBottom(f, g, me);
        }

        /// <summary>La rangée des joueurs : signe, nom, couronne du Chef, pastille « a répondu ».</summary>
        private void GridSeats(F.FlowView f, F.GridV g, int me)
        {
            // un nouveau Chef (pas au premier affichage, ni quand le siège se vide) : on note l'heure, la couronne tombera
            if (g.chief != _gridCrownFor)
            {
                bool pop = _gridCrownFor != -99 && g.chief >= 0;
                _gridCrownFor = g.chief;
                if (pop) { _gridCrownAt = Now; DebugGridCrowns++; Sfx.Play("vote_resultat", 0.6f, 1.0f); }
            }
            for (int i = 0; i < f.seats.Count; i++)
            {
                F.SeatV s = f.seats[i];
                float cx = GridSeatX(i);
                Image chip = GridBox(_phase, GridSeenPaper, "Joueur " + s.name);
                Place(chip.rectTransform, cx, 258f, 222f, 56f);
                UiKit.InkOutline(chip.gameObject, 2f);
                Image sign = Img(chip.transform, "signe_" + s.classId, "Signe");
                Local(sign.rectTransform, -86f, 0f, 40f, 40f);
                bool chief = g.chief == s.player;
                TextMeshProUGUI nm = Txt(chip.transform, ClueName(f, s.player, me), 19, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
                nm.enableAutoSizing = true; nm.fontSizeMin = 12; nm.fontSizeMax = 19;
                Local(nm.rectTransform, -6f, chief || s.lostArm ? -10f : 0f, 112f, 26f);
                if (chief || s.lostArm)
                {
                    TextMeshProUGUI tag = Txt(chip.transform, (chief ? "Chef" : "") + (chief && s.lostArm ? " · " : "") + (s.lostArm ? "sans bras" : ""), 14, CountGrey, false, TextAlignmentOptions.MidlineLeft);
                    Local(tag.rectTransform, -6f, 13f, 112f, 20f);
                }
                if (chief)
                {
                    Image crown = Img(chip.transform, "picto_couronne", "Chef");
                    Local(crown.rectTransform, 64f, 0f, 28f, 28f);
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
                            paper.color = Color.Lerp(UiKit.Ochre, GridSeenPaper, Mathf.Clamp01(u * 1.2f));
                            if (u >= 1f) { crt.localScale = Vector3.one; paper.color = GridSeenPaper; return false; }
                            return true;
                        });
                    }
                }
                Image p = Img(chip.transform, s.ready ? "pastille_pret" : "pastille_attente", "Prêt");
                Local(p.rectTransform, 94f, 0f, 24f, 24f);
            }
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
            Vector2[] pos = { new Vector2(1415f, 372f), new Vector2(1670f, 505f), new Vector2(1415f, 560f), new Vector2(1160f, 505f) };
            int mine = me >= 0 && me < g.votes.Count ? g.votes[me] : -2;
            for (int d = 0; d < 4; d++)
            {
                int dd = d;
                bool can = g.dirs.Contains(d);
                F.GridCaseV to = g.cases.FirstOrDefault(c => c.x == g.x + GridDx[dd] && c.y == g.y + GridDy[dd]);
                string cap = !can || to == null ? "le bord de la carte" : to.done ? "déjà traversée" : to.kind == 0 ? "face cachée" : GridKindName(to.kind);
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

        // ------------------------------------------------------------------ 22 : la Lanterne

        private void GridLanternZone(F.FlowView f, F.GridV g, int me)
        {
            Image flame = Img(_phase, "picto_flamme", "Lanterne");
            if (g.lantern < 0)
            {
                Place(flame.rectTransform, 1415f, 400f, 110f, 110f);
                WaitLine(_phase, "La table attend l'annonce du Chef.", 520f, 1415f, 900f);
                return;
            }
            Place(flame.rectTransform, 1150f, 380f, 84f, 84f);
            TextMeshProUGUI l1 = Txt(_phase, "La Lanterne montre : la Porte est à", 22, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
            PlaceTL(l1.rectTransform, 1210f, 326f, 620f, 30f);
            TextMeshProUGUI num = Txt(_phase, g.lantern + " PAS", 68, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 3);
            PlaceTL(num.rectTransform, 1210f, 358f, 620f, 80f);
            TextMeshProUGUI l2 = Txt(_phase, "Ce que tu annonces à la table :", 20, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(l2.rectTransform, GridRx, 456f, 700f, 28f);
            for (int k = 1; k <= 16; k++)
            {
                int say = k;
                int col = (k - 1) % 8, row = (k - 1) / 8;
                Button b = KitButton(_phase, "bouton_creme", k.ToString(), GridRx + 56f + col * 114f, 522f + row * 68f, 104f, 58f, 24f, UiKit.Ink, () => PlayFlow(FK.Announce, say));
                DebugTarget("grid:say" + k, b.targetGraphic);
            }
        }

        // ------------------------------------------------------------------ 23 : un lieu à vote

        private void GridPlaceZone(F.FlowView f, F.GridV g, int me)
        {
            int mine = me >= 0 && me < g.votes.Count ? g.votes[me] : -2;
            int n = Mathf.Min(g.options.Count, 5);
            for (int i = 0; i < n; i++)
            {
                int opt = i;
                float y = 336f + i * 62f;
                Button b = KitButton(_phase, mine == i ? "bouton_jaune" : "bouton_creme", g.options[i], GridRx + 360f, y, 700f, 54f, 20f, UiKit.Ink, () => PlayFlow(FK.PlaceVote, opt));
                TextMeshProUGUI lab = b.GetComponentInChildren<TextMeshProUGUI>();
                if (lab != null) { lab.enableAutoSizing = true; lab.fontSizeMin = 12; lab.fontSizeMax = 20; }
                DebugTarget("grid:opt" + i, b.targetGraphic);
                GridSigns(f.seats.Where(s => s.player < g.votes.Count && g.votes[s.player] == opt), GridRx + 800f, y, 26f);
            }
            WaitLine(_phase, mine >= 0 ? "Tu as voté. Tu peux encore changer tant que tous n'ont pas voté." : "Vote à patte levée. À égalité, le Chef tranche.", 638f, 1415f, 900f);
        }

        // ------------------------------------------------------------------ 24 : ce qui vient de se passer

        /// <summary>Tests : la carte illustrée posée à côté du lieu qu'on lit (« carte_christ » ou rien).</summary>
        public string DebugGridCard = "";

        private void GridInfoZone(F.FlowView f, F.GridV g, int me)
        {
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
                }
                else card.enabled = false;
            }
            TextMeshProUGUI t = Txt(_phase, string.Join("\n\n", g.lines), 24, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.lineSpacing = 4f;
            t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = 24;
            PlaceTL(t.rectTransform, tx, 322f, tw, 210f);
            if (g.acked) { WaitLine(_phase, "En attente des autres…", 590f, 1415f, 900f); return; }
            Button b = KitButton(_phase, "bouton_jaune", "CONTINUER", 1415f, 590f, 300f, 72f, 24f, UiKit.Ink, () => PlayFlow(FK.MapAck));
            DebugTarget("grid:ack", b.targetGraphic);
        }

        // ------------------------------------------------------------------ ce qui a été dit sur la Porte

        private void GridSaid(F.FlowView f, F.GridV g, int me)
        {
            List<F.GridAnnounceV> rows = g.announces.OrderBy(a => a.old ? 1 : 0).ThenByDescending(a => a.step).ToList();
            int factRows = Mathf.Min(2, g.facts.Count);
            int max = 5 - factRows; // 5 lignes au plus : la dernière finit (y 872) au-dessus des coups du possédé (y 890)
            int more = Mathf.Max(0, rows.Count - max);
            TextMeshProUGUI h = Txt(_phase, "CE QUI A ÉTÉ DIT SUR LA PORTE" + (more > 0 ? "  (+ " + more + " plus anciennes)" : ""), 19, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 3);
            PlaceTL(h.rectTransform, GridRx, 663f, GridRw - 20f, 26f);
            float w = GridRw - 20f;
            int shown = Mathf.Min(rows.Count, max);
            for (int i = 0; i < shown; i++)
            {
                F.GridAnnounceV a = rows[i];
                string k = GridAnnKey(a);
                bool on = !a.old && _gridChecked.Contains(k);
                float y = 712f + i * 36f;
                Image row = GridBox(_phase, on ? new Color(0.95f, 0.75f, 0.2f, 0.32f) : new Color(1f, 1f, 1f, 0f), "Annonce " + i);
                PlaceTL(row.rectTransform, GridRx, y - 16f, w, 32f);
                Image box = GridBox(row.transform, a.old ? GridDonePaper : GridSeenPaper, "Case à cocher");
                Local(box.rectTransform, -w * 0.5f + 16f, 0f, 22f, 22f);
                UiKit.InkOutline(box.gameObject, 2f);
                if (on) { Image tick = GridBox(box.transform, UiKit.Ink, "Coché"); Local(tick.rectTransform, 0f, 0f, 12f, 12f); }
                Image dot = Img(row.transform, "pastille_nombre", "Qui");
                dot.color = GridAuthorColor(f, a.by);
                Local(dot.rectTransform, -w * 0.5f + 46f, 0f, 20f, 20f);
                string tag = a.old ? "  (ne vaut plus rien : la Porte a bougé)" : a.sure ? "  (sûre)" : a.by == -2 ? "  (juste une fois sur deux)" : "";
                TextMeshProUGUI t = Txt(row.transform, "Pas " + a.step + "  ·  " + GridAuthorName(f, a.by, me) + " : la Porte est à " + a.val + " pas" + tag, 19, a.old ? CountGrey : UiKit.Ink, a.sure && !a.old, TextAlignmentOptions.MidlineLeft);
                if (a.old) t.fontStyle = FontStyles.Italic | FontStyles.Strikethrough;
                t.enableAutoSizing = true; t.fontSizeMin = 13; t.fontSizeMax = 19;
                Local(t.rectTransform, 34f, 0f, w - 80f, 28f);
                if (!a.old)
                {
                    MakeClickable(row, () => { if (!_gridChecked.Remove(k)) _gridChecked.Add(k); Redraw(); });
                    DebugTarget("grid:ann" + i, row);
                }
                DebugGridAnnounces++;
            }
            for (int j = 0; j < factRows; j++)
            {
                float y = 712f + (shown + j) * 36f;
                TextMeshProUGUI t = Txt(_phase, "La Longue-Vue : " + g.facts[g.facts.Count - factRows + j], 18, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                t.fontStyle = FontStyles.Italic;
                t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 18;
                PlaceTL(t.rectTransform, GridRx + 4f, y - 14f, w - 8f, 28f);
            }
            if (shown == 0 && factRows == 0)
            {
                TextMeshProUGUI none = Txt(_phase, "Rien encore. Le Chef lira la Lanterne et dira un chiffre.", 19, CountGrey, false, TextAlignmentOptions.MidlineLeft);
                none.fontStyle = FontStyles.Italic;
                PlaceTL(none.rectTransform, GridRx + 4f, 698f, w - 8f, 28f);
            }
        }

        // ------------------------------------------------------------------ le bas : les coups du possédé, ou un mot d'aide

        private void GridBottom(F.FlowView f, F.GridV g, int me)
        {
            float w = GridRw - 20f;
            if (g.coups.Count == 0)
            {
                TextMeshProUGUI hint = Txt(_phase, "Coche une annonce : les cases à cette distance s'allument sur la carte. Coches-en deux : seules restent celles qui vont avec les deux.\nFeutre : maintiens le clic sur la carte et dessine, tout le monde voit tes traits. Clic droit : ton dernier trait s'efface.", 17, CountGrey, false, TextAlignmentOptions.TopLeft);
                hint.fontStyle = FontStyles.Italic;
                hint.textWrappingMode = TextWrappingModes.Normal;
                hint.enableAutoSizing = true; hint.fontSizeMin = 13; hint.fontSizeMax = 17;
                PlaceTL(hint.rectTransform, GridRx, 898f, w, 112f); // quatre lignes au plus, au-dessus de la ligne du lecteur (y 1022)
                return;
            }
            // Les sabotages (demande de Loïc, 8 décembre au soir) : gratuits, une fois chacun, sur une case voisine. Le possédé en choisit un,
            // puis clique une case voisine cerclée de violet sur le plateau, ou sa direction ici.
            Image strip = GridBox(_phase, GridDark, "Sabotages du possédé");
            PlaceTL(strip.rectTransform, GridRx, 890f, w, 116f); // au-dessus de la ligne du lecteur (y 1022)
            F.GridCoupV pick = GridCoupPicked(g);
            string labText = pick == null
                ? "TES SABOTAGES  ·  une fois chacun  ·  choisis-en un, puis une case voisine"
                : Caps(pick.name) + "  ·  clique une case cerclée de violet, ou sa direction";
            TextMeshProUGUI lab = Txt(_phase, labText, 16, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft, 2);
            lab.enableAutoSizing = true; lab.fontSizeMin = 11; lab.fontSizeMax = 16;
            PlaceTL(lab.rectTransform, GridRx + 14f, 894f, w - 28f, 26f);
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
            int n = Mathf.Min(3, g.coups.Count);
            for (int i = 0; i < n; i++)
            {
                F.GridCoupV c = g.coups[i];
                int id = c.id;
                bool ok = c.can && !c.used && c.dirs.Count > 0;
                Button b = KitButton(_phase, "bouton_sombre", c.used ? c.name + "  ·  fait" : c.name, GridRx + 152f + i * 302f, 960f, 290f, 64f, 17f, UiKit.Cream, ok ? () => { _gridCoupPick = id; Redraw(); } : (Action)null);
                TextMeshProUGUI bl = b.GetComponentInChildren<TextMeshProUGUI>();
                if (bl != null) { bl.enableAutoSizing = true; bl.fontSizeMin = 11; bl.fontSizeMax = 17; }
                if (!ok) { b.interactable = false; var cg = b.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.5f; }
                else DebugTarget("grid:coup" + id, b.targetGraphic);
                string why = c.used ? " Déjà fait dans cette partie." : !ok ? " Aucune case voisine ne s'y prête pour l'instant." : " Gratuit, une seule fois dans la partie.";
                TipOnText((RectTransform)b.transform, c.name, c.text + why);
                DebugGridCoups++; if (c.used) DebugGridCoupsDone++;
            }
        }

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
            int n = Mathf.Max(1, g.n);
            float s = cell - 6f;
            DebugGridCases = 0; DebugGridSeen = 0; DebugGridLit = 0;
            List<F.GridAnnounceV> lit = g.announces.Where(a => !a.old && _gridChecked.Contains(GridAnnKey(a))).ToList();
            int myDir = vote && me >= 0 && me < g.votes.Count ? g.votes[me] : -2;
            Image sheet = GridBox(parent, GridDark, "Plateau");
            PlaceTL(sheet.rectTransform, x0 - 6f, y0 - 6f, n * cell + 12f, n * cell + 12f);

            // 1. le fond de chaque case
            var backs = new Dictionary<int, Image>();
            foreach (F.GridCaseV c in g.cases)
            {
                float cx = x0 + (c.x + 0.5f) * cell, cy = y0 + (c.y + 0.5f) * cell;
                Color region = UiKit.Hex(GridRegionHex[Mathf.Clamp(c.region, 0, 6)]);
                // face cachée pour la table (le possédé, lui, voit quand même ce qu'il y a dessous : c.kind != 0 et c.seen faux)
                Image bg = GridBox(parent, c.kind == 0 || !c.seen ? Color.Lerp(GridBack, region, 0.4f) : c.done ? GridDonePaper : GridSeenPaper, "Case " + c.x + "," + c.y);
                Place(bg.rectTransform, cx, cy, s, s);
                backs[c.x + c.y * n] = bg;
                DebugGridCases++;
            }
            // 2. le chemin fait, d'un trait
            for (int i = 1; i < g.trail.Count; i++)
            {
                int a = g.trail[i - 1], b = g.trail[i];
                float ax = x0 + (a % n + 0.5f) * cell, ay = y0 + (a / n + 0.5f) * cell, bx = x0 + (b % n + 0.5f) * cell, by = y0 + (b / n + 0.5f) * cell;
                Image seg = GridBox(parent, new Color(0.114f, 0.102f, 0.137f, 0.38f), "Chemin");
                bool flat = Mathf.Abs(ay - by) < 1f;
                Place(seg.rectTransform, (ax + bx) * 0.5f, (ay + by) * 0.5f, flat ? Mathf.Abs(ax - bx) + 5f : 5f, flat ? 5f : Mathf.Abs(ay - by) + 5f);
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
                    bool secret = !c.seen; // le possédé seul la voit
                    if (!secret)
                    {
                        Image strip = GridBox(top, region, "Région");
                        Local(strip.rectTransform, 0f, s * 0.5f - 4f, s, 8f);
                    }
                    Image ic = Img(top, GridKindPicto(c.kind), "Picto");
                    Local(ic.rectTransform, 0f, -9f, s * 0.5f, s * 0.5f);
                    if (ic.sprite == null) ic.enabled = false;
                    else if (c.done) ic.color = new Color(1f, 1f, 1f, 0.45f);
                    else if (secret) ic.color = new Color(1f, 1f, 1f, 0.8f);
                    if (c.rigged) DebugGridRigged++;
                    TextMeshProUGUI lab = Txt(top, c.rigged ? "FAUSSÉE" : GridKindShort(c.kind), 12, c.trap || c.rigged || door ? (secret ? UiKit.Hex(0xff9a80) : UiKit.Red) : secret ? UiKit.Cream : c.done ? CountGrey : UiKit.Ink, true);
                    lab.enableAutoSizing = true; lab.fontSizeMin = 8; lab.fontSizeMax = 12;
                    Local(lab.rectTransform, 0f, s * 0.5f - 19f, s - 6f, 16f);
                }
                string tipTitle = GridKindName(c.kind) + (c.done ? " (traversée)" : "");
                string tipText = GridKindText(c.kind);
                if (c.kind != 0 && !c.seen) tipText += " La table ne voit pas encore cette case : toi seul sais ce qu'il y a dessous.";
                if (c.trap && c.seen) tipText += " La table, elle, croit voir : " + GridKindName(c.mask).ToLowerInvariant() + ".";
                if (c.rigged) tipText += " Tu as faussé cette case : si la table y entre, la Porte saute ailleurs sur la carte.";
                if (door) tipText = "La Porte est ici. Toi seul le sais. " + tipText;
                TipOnText(bg.rectTransform, tipTitle + "  ·  " + GridRegionNames[Mathf.Clamp(c.region, 0, 6)], tipText);

                bool isLit = lit.Count > 0 && lit.All(a => Mathf.Abs(c.x - a.x) + Mathf.Abs(c.y - a.y) == a.val);
                if (isLit)
                {
                    Image glow = GridBox(top, new Color(0.95f, 0.75f, 0.2f, c.kind == 0 ? 0.55f : 0.3f), "Compatible");
                    Local(glow.rectTransform, 0f, 0f, s, s);
                    glow.transform.SetAsFirstSibling();
                    GridFrame(top, s, UiKit.Ochre, 5f);
                    DebugGridLit++;
                }
                if (door) GridFrame(top, s, UiKit.Red, 4f);
                if (here && !noHere)   // noHere : la scène du pas dessine elle-même ce cadre, qui glisse d'une case à l'autre
                {
                    GridFrame(top, s + 6f, UiKit.Red, 6f);
                    Image tag = GridBox(top, UiKit.Red, "Ici");
                    Local(tag.rectTransform, -s * 0.5f + 19f, -s * 0.5f + 12f, 32f, 17f);
                    TextMeshProUGUI it = Txt(tag.transform, "ICI", 11, UiKit.Cream, true);
                    UiKit.Stretch(it.rectTransform);
                }
                // les annonces faites depuis cette case : un rond par annonce, à la couleur de celui qui l'a dite
                List<F.GridAnnounceV> said = g.announces.Where(a => a.x == c.x && a.y == c.y).OrderByDescending(a => a.step).Take(3).ToList();
                for (int k = 0; k < said.Count; k++)
                {
                    F.GridAnnounceV a = said[k];
                    Image dot = Img(top, "pastille_nombre", "Annonce " + a.val);
                    Color col = GridAuthorColor(f, a.by);
                    dot.color = a.old ? new Color(col.r, col.g, col.b, 0.4f) : col;
                    Local(dot.rectTransform, s * 0.5f - 14f - k * 23f, -s * 0.5f + 14f, 24f, 24f);
                    TextMeshProUGUI nt = Txt(dot.transform, a.val.ToString(), 13, UiKit.Cream, true);
                    UiKit.Stretch(nt.rectTransform);
                }
            }
            // 3 bis. les traits de feutre de tous, par-dessus les cases ; chaque case reçoit les gestes du feutre (pas dans la scène du pas)
            FeltLayer(parent, x0, y0, n * cell, noHere ? null : backs.Values);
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
                    if (tx < 0 || ty < 0 || tx >= n || ty >= n || !backs.TryGetValue(tx + ty * n, out Image target)) continue;
                    MakeClickable(target, () => { if (FeltJustDrew) return; _gridCoupPick = -1; PlayFlow(FK.Coup, sid, dd); });
                    DebugTarget("grid:sabcase" + d, target);
                    RectTransform ring = UiKit.Rect("Cible du sabotage", parent);
                    Place(ring, x0 + (tx + 0.5f) * cell, y0 + (ty + 0.5f) * cell, s, s);
                    GridFrame(ring, s + 4f, GridViolet, 6f);
                }
            }
            else if (vote)
            {
                foreach (int d in g.dirs)
                {
                    int dd = d;
                    int tx = g.x + GridDx[d], ty = g.y + GridDy[d];
                    if (tx < 0 || ty < 0 || tx >= n || ty >= n || !backs.TryGetValue(tx + ty * n, out Image target)) continue;
                    MakeClickable(target, () => { if (FeltJustDrew) return; PlayFlow(FK.MapMove, dd); });
                    DebugTarget("grid:case" + d, target);
                    float hx = x0 + (g.x + 0.5f) * cell, hy = y0 + (g.y + 0.5f) * cell;
                    Image arrow = Img(parent, "picto_fleche", "Vers le " + GridDirNames[d].ToLowerInvariant());
                    float size = myDir == d ? 44f : 32f;
                    Place(arrow.rectTransform, hx + GridDx[d] * cell * 0.5f, hy + GridDy[d] * cell * 0.5f, size, size);
                    arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f * d);
                    if (myDir >= 0 && myDir != d) arrow.color = new Color(1f, 1f, 1f, 0.55f);
                }
            }
        }

        /// <summary>Ce que la table voit de loin, d'après le réglage des règles (GrandMapRules.SeeGardiens, SeeHotels, SeeChrist).</summary>
        private static string GridFarSight()
        {
            var k = new F.GrandMapRules();
            var far = new List<string>();
            if (k.SeeGardiens) far.Add("les Gardiens");
            if (k.SeeHotels) far.Add("les Carole Hotels");
            if (k.SeeChrist) far.Add("le Christ cosmique");
            if (far.Count == 0) return "Tout le reste se découvre en marchant.";
            return "Se voient de loin : " + string.Join(", ", far) + ".";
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
                float tw = Mathf.Ceil(t.GetPreferredValues(GridRegionNames[r]).x) + 4f;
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
                float tw = Mathf.Ceil(t.GetPreferredValues(GridRegionNames[r]).x) + 4f;
                Image chip = GridBox(parent, UiKit.Hex(GridRegionHex[r]), "Région " + GridRegionNames[r]);
                PlaceTL(chip.rectTransform, x, y - 7f, 14f, 14f);
                PlaceTL(t.rectTransform, x + 20f, y - 11f, tw, 22f);
                x += 20f + tw + gap;
            }
        }

        /// <summary>La carte par-dessus l'écran en cours (C, ou l'icône de la carte) : le plateau seul, pour regarder.</summary>
        private void ShowGridOverlay()
        {
            F.FlowView f = Flow;
            if (f == null || f.grid == null || !f.grid.on || _v == null) return;
            ClosePopup();
            _popupOpen = true;
            RectTransform root = UiKit.Rect(MapOverlayName, _popup);
            UiKit.Stretch(root);
            Image veil = GridBox(root, new Color(0.114f, 0.102f, 0.137f, 0.62f), "Voile");
            PlaceTL(veil.rectTransform, -200f, 66f, StageW + 400f, StageH + 400f);
            veil.raycastTarget = true;
            var vb = veil.gameObject.AddComponent<Button>();
            vb.transition = Selectable.Transition.None;
            vb.onClick.AddListener(ClosePopup);
            float cell = 86f, x0 = (StageW - cell * 9f) * 0.5f, y0 = 150f; // 86 : légende et feuille finissent au-dessus de la ligne du lecteur
            Image paper = GridBox(root, UiKit.Hex(0xe6dfcc), "Feuille");
            PlaceTL(paper.rectTransform, x0 - 30f, 84f, cell * 9f + 60f, 66f + cell * 9f + 50f);
            UiKit.InkOutline(paper.gameObject, 4f);
            TextMeshProUGUI title = Txt(root, "LE PARADIS  ·  PAS " + f.grid.steps, 26, UiKit.Ink, true, TextAlignmentOptions.Center, 4);
            Place(title.rectTransform, StageW * 0.5f, 114f, cell * 9f, 40f);
            GridBoard(root, _v, f, x0, y0, cell, false);
            GridLegend(root, x0, y0 + cell * 9f + 22f, cell * 9f);
            TextMeshProUGUI hint = Txt(root, "C ou Échap pour refermer", 15, CountGrey, false, TextAlignmentOptions.MidlineRight);
            Place(hint.rectTransform, x0 + cell * 9f - 110f, 114f, 220f, 26f); // dans la feuille, en haut à droite : ni sur le plateau de gauche ni sur sa légende
        }
    }
}
