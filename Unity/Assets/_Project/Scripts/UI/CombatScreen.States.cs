using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Les états en clair (demande de Loïc du 8 décembre : « on ne voit pas bien les debuf, il faut que le jeu soit plus lisible »).
    /// Sous chaque ange et chaque héros, une rangée de pastilles : fond rouge pâle pour un malus, vert pâle pour un bonus (pour celui qui
    /// le porte), un picto propre à l'état (Art/UI/etat_<id>.png), son chiffre en gros, et son nom écrit dessous. Au survol : la phrase
    /// des règles, avec les chiffres du moment (FoeV.statuses / HeroV.statuses, déjà rangés malus d'abord).
    /// Quand un état arrive ou grossit, sa pastille saute et un mot s'écrit sur la carte (« +2 BRÛLURE »).
    /// La mise en place est calculée pour que rien ne se chevauche : une rangée avec les noms si elle tient dans la largeur, sinon deux
    /// rangées, sinon des pastilles sans nom (le nom reste dans la bulle).
    /// Les quatre ronds de l'Assaut général et « manque : … » ne sont plus dessinés : la règle est retirée.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Pour le test : pastilles dessinées au dernier affichage, leur liste, le bas de la plus basse (y de scène), les mots écrits.</summary>
        public int DebugStatePills;
        public string DebugStateLine = "";
        public float DebugStateBottom;
        public int DebugStateWords;
        /// <summary>Pour le test : tous les mots d'état écrits, dans l'ordre (« +4 FORGE · L'ÉPÉE GRANDIT · »).</summary>
        public string DebugStateWordLog = "";
        public string DebugLastStateWord = "";
        public float DebugStateWordAt = -10f;
        /// <summary>Pour le test : le centre (en scène) de la première pastille d'un ange, pour la survoler.</summary>
        public Vector2 DebugPillPos;
        /// <summary>Pour le test : n états factices sur chaque ange et chaque héros (mise en place avec 3, 6, 10 états).</summary>
        public int DebugStateStress;
        private static readonly string[] StressFoe = { "sonne", "affaibli", "entaille", "brulure", "aveu", "gage", "expose", "relais", "sape", "force" };
        private static readonly string[] StressHero = { "enferme", "scelle", "isole", "force", "epines", "provocation", "protege", "main_tenue", "brulure_coups", "bis", "ombre", "armure_gardee", "energie", "pioche" };

        private List<F.StatusV> Stress(List<F.StatusV> real, string[] ids)
        {
            if (DebugStateStress <= 0) return real;
            var l = new List<F.StatusV>();
            for (int i = 0; i < DebugStateStress && i < ids.Length; i++)
                l.Add(new F.StatusV { id = ids[i], name = char.ToUpperInvariant(ids[i][0]) + ids[i].Substring(1).Replace('_', ' '), amount = i % 3 == 0 ? 0 : i + 1, bad = i * 2 < DebugStateStress, text = "État factice, pour l'essai de mise en place." });
            return l;
        }
        private float _pillFirstX, _pillFirstY;

        private const float PillW = 72f, PillH = 36f, PillGap = 4f, PillNameH = 15f, PillRowGap = 4f;
        private static readonly Color PillBadInk = UiKit.Hex(0x9c2f1e), PillGoodInk = UiKit.Hex(0x2f5a38);

        private bool _stateAnimate;
        private readonly Dictionary<int, Dictionary<string, int>> _stateSeen = new Dictionary<int, Dictionary<string, int>>();
        private bool _designateSaid;   // « DÉSIGNÉ » déjà écrit sur un ange pendant ce combat

        private string StatePicto(string id)
        {
            string own = "etat_" + id;
            if (_art != null && _art.Ui(own) != null) return own;
            switch (id)
            {
                case "energie": return "picto_eclair";
                case "pioche": return "picto_main";
                case "protege": case "armure_gardee": case "cuirasse": return "picto_bouclier";
                case "brulure_coups": return "etat_brulure";
                case "forge": return "picto_epee";
                default: return "picto_inconnu";
            }
        }

        /// <summary>Le nom court écrit sous la pastille (8 lettres au plus : il tient sous 72 px). Le nom entier est dans la bulle.</summary>
        private static string StateLabel(F.StatusV s)
        {
            switch (s.id)
            {
                case "scelle": return "PORTE";
                case "brulure_coups": return "BRÛLANT";
                case "armure_gardee": return "GARDÉE";
                case "main_tenue": return "TENU";
                case "provocation": return "PROVOQUE";
                case "pioche": return s.bad ? "MAIN −" : "MAIN +";
                case "ombre": return "OMBRE";
                case "bras_droit": return "SANS BRAS";
                case "mauvais_oeil": return "VISÉ";
                case "neuf_vies": return "À L'ABRI";
                default: return Caps(s.name ?? "");
            }
        }

        /// <summary>La demi-largeur de la dernière rangée de pastilles posée.</summary>
        private float _pillsHalf;

        /// <summary>La place en largeur sous une carte : jusqu'à mi-chemin de la voisine du même camp, un peu moins quand ils sont cinq ou six.</summary>
        private float StateSlot(UnitW uw)
        {
            float gap = 400f;
            foreach (UnitW o in _unitsById.Values)
            {
                if (o == uw || o.root == null || o.dead || o.creature || o.hero != uw.hero) continue;
                gap = Mathf.Min(gap, Mathf.Abs(o.center.x - uw.center.x));
            }
            return Mathf.Clamp(gap - (gap < 190f ? 22f : 8f), 110f, uw.hero ? 250f : 320f);
        }

        /// <summary>
        /// Pose les pastilles dans holder (vidé), centrées, la première rangée commençant en haut de holder. Rend la hauteur prise.
        /// slotW : largeur disponible ; maxH : hauteur disponible.
        /// </summary>
        private float StatePills(RectTransform holder, List<F.StatusV> list, float slotW, float maxH, HashSet<string> grown)
        {
            UiKit.Clear(holder);
            if (list == null || list.Count == 0) return 0f;
            int n = list.Count;
            // (rangées, avec les noms, échelle minimale), par ordre de préférence
            var tries = new (int rows, bool names, float min)[]
            {
                (1, true, 0.78f), (2, true, 0.78f), (1, false, 0.6f), (2, false, 0.6f), (3, true, 0.7f), (3, false, 0.45f)
            };
            int perRow = n; float scale = 0.45f; bool names = false; int rowsUsed = 1;
            bool found = false;
            foreach (var t in tries)
            {
                if (t.rows > n) continue;
                int pr = Mathf.CeilToInt(n / (float)t.rows);
                int rows = Mathf.CeilToInt(n / (float)pr);
                float need = pr * PillW + (pr - 1) * PillGap;
                float rowH0 = PillH + (t.names ? PillNameH : 0f);
                float sc = Mathf.Min(1f, Mathf.Min(slotW / need, (maxH - (rows - 1) * PillRowGap) / (rows * rowH0)));
                if (sc < t.min) continue;
                perRow = pr; scale = sc; names = t.names; rowsUsed = rows; found = true;
                break;
            }
            if (!found)
            {
                // trop d'états pour la place : trois rangées sans nom, aussi petites qu'il le faut
                perRow = Mathf.CeilToInt(n / 3f); rowsUsed = Mathf.CeilToInt(n / (float)perRow); names = false;
                float need = perRow * PillW + (perRow - 1) * PillGap;
                scale = Mathf.Clamp(Mathf.Min(slotW / need, (maxH - (rowsUsed - 1) * PillRowGap) / (rowsUsed * PillH)), 0.3f, 1f);
            }
            float pw = PillW * scale, ph = PillH * scale, gap = PillGap * Mathf.Max(0.5f, scale);
            float rowH = ph + (names ? PillNameH * scale : 0f);
            float spread = names ? NameSpread(holder, list, 11f * scale, pw - 2f, (slotW - perRow * pw - (perRow - 1) * gap) / perRow) : 0f;
            _pillsHalf = ((perRow - 1) * (pw + gap + spread) + pw) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                F.StatusV s = list[i];
                int row = i / perRow, col = i % perRow;
                int inRow = Mathf.Min(perRow, n - row * perRow);
                float x = (col - (inRow - 1) * 0.5f) * (pw + gap + spread);
                float y = row * (rowH + PillRowGap) + ph * 0.5f;
                RectTransform cell = UiKit.Rect("État " + s.id, holder);
                Local(cell, x, y, pw, ph);
                if (i == 0) { _pillFirstX = x; _pillFirstY = y; }
                Image bg = Img(cell, s.bad ? "etat_fond_malus" : "etat_fond_bonus", "Fond");
                if (bg.sprite == null) bg.color = s.bad ? new Color(0.96f, 0.80f, 0.74f, 1f) : new Color(0.80f, 0.90f, 0.78f, 1f);
                UiKit.Stretch(bg.rectTransform);
                bool num = s.amount > 0;
                float ps = ph * 0.86f;
                Image p = Img(cell, StatePicto(s.id), "Picto");
                Local(p.rectTransform, num ? -pw * 0.5f + ps * 0.5f + 3f * scale : 0f, -1f * scale, ps, ps);
                if (num)
                {
                    // l'Œil qui frappe : « ×2 » (ou « +50 % ») plutôt que son pourcentage brut
                    string amt = s.id == "mauvais_oeil" ? (s.amount == 100 ? "×2" : "+" + s.amount + "%") : s.amount.ToString();
                    TextMeshProUGUI t = Txt(cell, amt, 25f * scale, UiKit.Ink, true, TextAlignmentOptions.Center);
                    Local(t.rectTransform, ps * 0.5f, -1.5f * scale, pw - ps - 6f * scale, ph);
                    t.enableAutoSizing = true; t.fontSizeMin = 8f; t.fontSizeMax = 25f * scale;
                    t.textWrappingMode = TextWrappingModes.NoWrap;
                    t.raycastTarget = false;
                }
                if (names)
                {
                    TextMeshProUGUI nm = Txt(cell, StateLabel(s), 12f * scale, s.bad ? PillBadInk : PillGoodInk, true, TextAlignmentOptions.Center, 1);
                    Local(nm.rectTransform, 0f, ph * 0.5f + PillNameH * scale * 0.5f, pw - 2f + spread, PillNameH * scale); // un peu plus étroit que la pastille : deux noms voisins (ENTAILLE, BRÛLURE) ne se touchent plus
                    nm.enableAutoSizing = true; nm.fontSizeMin = 6f; nm.fontSizeMax = 12f * scale;
                    nm.textWrappingMode = TextWrappingModes.NoWrap;
                    nm.raycastTarget = false;
                }
                TipOnText(cell, s.name + (num && s.id != "mauvais_oeil" && s.id != "ombre" ? " " + s.amount : ""), s.text);
                if (grown != null && grown.Contains(s.id))
                {
                    // la pastille qui arrive ou grossit saute (l'effet tient tant que la pastille existe : elle est refaite à chaque affichage). Elle part
                    // de sa vraie taille : tant que l'horloge du combat attend (la gueule d'un sabotage), deux neuves restaient gonflées l'une sur l'autre
                    RectTransform crt = cell;
                    var fx = new Fx { rt = crt, t0 = Now, life = 1e6f };
                    fx.tick = (ff, k) =>
                    {
                        if (crt == null) return;
                        float u = Mathf.Clamp01(k / 0.3f);
                        float sc2 = 1f + 0.42f * Mathf.Sin(Mathf.PI * Mathf.Sqrt(u));
                        crt.localScale = new Vector3(sc2, sc2, 1f);
                    };
                    _fxList.Add(fx);
                }
                DebugStatePills++;
            }
            return rowsUsed * rowH + (rowsUsed - 1) * PillRowGap;
        }

        /// <summary>
        /// Dans une autre langue, le nom d'un état est souvent bien plus long que sa pastille (« BESCHATTET », « CONFESSIONE ») et s'écrivait en sept
        /// pixels : les pastilles s'écartent de ce qu'il lui manque, tant que la rangée tient dans sa place. En français, rien ne bouge.
        /// </summary>
        private float NameSpread(RectTransform holder, List<F.StatusV> list, float size, float have, float room)
        {
            if (Deck.Rules.Loc.IsFrench || room <= 0f) return 0f;
            TextMeshProUGUI probe = Txt(holder, "", size, UiKit.Ink, true, TextAlignmentOptions.Center, 1);
            float need = have;
            foreach (F.StatusV s in list) need = Mathf.Max(need, probe.Measure(StateLabel(s)).x + 2f);
            UiKit.Clear(holder); // seul le mètre y est : les pastilles viennent après
            return Mathf.Min(need - have, room);
        }

        /// <summary>Compare les états d'une unité à ceux du dernier affichage : ceux qui arrivent ou grossissent s'écrivent sur sa carte.</summary>
        private HashSet<string> StateChanges(UnitW uw, List<F.StatusV> list)
        {
            var now = new Dictionary<string, int>();
            if (list != null) foreach (F.StatusV s in list) now[s.id] = s.amount;
            HashSet<string> grown = null;
            _stateWordRank = 0;
            if (_stateAnimate && list != null && _stateSeen.TryGetValue(uw.id, out Dictionary<string, int> before))
            {
                int rank = 0;
                foreach (F.StatusV s in list)
                {
                    bool had = before.TryGetValue(s.id, out int old);
                    if (had && s.amount <= old) continue;
                    if (grown == null) grown = new HashSet<string>();
                    grown.Add(s.id);
                    // l'Ombre du Hibou désigne un autre ange après chaque carte : le mot s'écrit une fois par combat, ensuite le sceau qui se pose suffit
                    if (s.id == "designe") { if (_designateSaid) continue; _designateSaid = true; }
                    // « OMBRE » s'écrit quand il y entre ; le compte de ses cartes jouées en Ombre monte ensuite dans la pastille, sans mot
                    if (s.id == "ombre" && had) continue;
                    int diff = s.id == "ombre" ? 0 : had ? s.amount - old : s.amount;
                    // l'Œil qui frappe : son chiffre est un pourcentage (100 = double dégâts), le mot dit « VISÉ ×2 » et pas « +100 VISÉ » (capture du PC, 13 décembre)
                    string word = s.id == "mauvais_oeil" ? StateLabel(s) + (s.amount == 100 ? " ×2" : s.amount > 0 ? " +" + s.amount + " %" : "") : (diff > 0 ? "+" + diff + " " : "") + StateLabel(s);
                    if (rank < 3) StateWord(uw, word, s.bad, StatePicto(s.id), rank++); // trois mots au plus par carte : les autres états sautent seulement dans leur pastille
                }
                _stateWordRank = rank;
            }
            _stateSeen[uw.id] = now;
            // l'épée du Crapaud vient de grandir (ForgeOnCard, juste avant) : son mot se range au-dessus des mots d'état de ce tour
            if (_swordWords.TryGetValue(uw.id, out string sword))
            {
                _swordWords.Remove(uw.id);
                DebugSwordWords++; DebugLastSwordWord = sword; DebugSwordWordRank = Mathf.Min(_stateWordRank, 3);
                StateWord(uw, sword, false, "picto_epee", Mathf.Min(_stateWordRank, 3));
            }
            return grown;
        }
        /// <summary>Le mot « L'ÉPÉE GRANDIT » en attente, par héros : il sort après les mots d'état, une ligne plus haut qu'eux.</summary>
        private readonly Dictionary<int, string> _swordWords = new Dictionary<int, string>();
        /// <summary>Pour le test : mots d'épée écrits, le dernier, et sa ligne (0 : en bas de la carte).</summary>
        public int DebugSwordWords;
        public string DebugLastSwordWord = "";
        public int DebugSwordWordRank;
        private int _stateWordRank;

        /// <summary>Le mot de l'état, sur un papier au bas de la carte, juste au-dessus de sa pastille : il claque, tient une seconde, s'efface.</summary>
        private void StateWord(UnitW target, string word, bool bad, string picto, int rank)
        {
            int uid = target.id;
            float at = Mathf.Clamp(_lastHitAt, Now + 0.05f, Now + 1.4f) + rank * 0.2f;
            DebugStateWords++; DebugLastStateWord = word; DebugStateWordAt = at; DebugStateWordLog += word + " · ";
            At(at, () =>
            {
                if (!_unitsById.TryGetValue(uid, out UnitW uw) || uw.root == null) return;
                RectTransform rt = UiKit.Rect("Mot d'état " + word, _fx);
                float wPx = Mathf.Min(Mathf.Clamp(70f + word.Length * 17f, 150f, 330f), uw.w + 12f); // jamais plus large que la carte : il ne passe pas sur la voisine
                Vector2 c = uw.center + new Vector2(0f, uw.h * 0.5f - 86f - rank * 48f); // au-dessus du nom de la carte (revue PC 23 : il le cachait)
                Place(rt, c.x, c.y, wPx, 42f);
                // 20 décembre (polir) : un petit billet de papier dessiné (billet_papier, bords à demi-taille) au lieu d'un aplat ;
                // picto plus petit et texte plus large : « L'ÉPÉE GRANDIT » sortait du papier sur une carte étroite (revue PC 20)
                Sprite billet = _art != null ? _art.Ui("billet_papier") : null;
                Image paper = Img(rt, "__aucun", "Papier"); paper.sprite = null; paper.color = UiKit.Cream; paper.raycastTarget = false;
                if (billet != null) { paper.sprite = billet; paper.type = Image.Type.Sliced; paper.pixelsPerUnitMultiplier = 2f; paper.color = Color.white; Local(paper.rectTransform, 0, 0, wPx + 8f, 50f); }
                else UiKit.Stretch(paper.rectTransform);
                Image rim = Img(rt, "__aucun", "Trait"); rim.sprite = null; rim.color = bad ? UiKit.Red : UiKit.Green; rim.raycastTarget = false;
                Local(rim.rectTransform, 0, 17f, wPx - 14f, 4f);
                Image p = Img(rt, picto, "Picto");
                Local(p.rectTransform, -wPx * 0.5f + 20f, -1f, 28f, 28f);
                TextMeshProUGUI t = Txt(rt, word, 27, bad ? PillBadInk : PillGoodInk, true, TextAlignmentOptions.Center, 1);
                Local(t.rectTransform, 15f, -2f, wPx - 42f, 38f);
                t.enableAutoSizing = true; t.fontSizeMin = 11; t.fontSizeMax = 27;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.raycastTarget = false;
                var cg = rt.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false;
                var fx = new Fx { rt = rt, t0 = Now, life = 1.5f };
                fx.tick = (ff, k) =>
                {
                    if (rt == null) return;
                    cg.alpha = k < 0.1f ? k / 0.1f : k > 1.1f ? Mathf.Clamp01(1f - (k - 1.1f) / 0.35f) : 1f;
                    float s = k < 0.12f ? 1.3f - 0.3f * (k / 0.12f) : 1f;
                    rt.localScale = new Vector3(s, s, 1f);
                    rt.anchoredPosition = new Vector2(c.x, -(c.y - Step(Mathf.Min(k, 1f)) * 14f));
                };
                _fxList.Add(fx);
            });
        }

        /// <summary>Hors combat : on oublie les états vus (les numéros des unités resservent au combat suivant).</summary>
        private void ForgetStates()
        {
            _stateSeen.Clear();
            _designateSaid = false;
            Juice.ClearChainSlots();
        }

        private void StateDebug(string who, int id, List<F.StatusV> list, float bottom)
        {
            if (list == null || list.Count == 0) return;
            DebugStateLine += (DebugStateLine.Length > 0 ? " | " : "") + who + " " + id + " : " + string.Join(", ", list.Select(s => StateLabel(s) + (s.amount > 0 ? " " + s.amount : "")));
            DebugStateBottom = Mathf.Max(DebugStateBottom, bottom);
        }

        /// <summary>
        /// Jusqu'où descend ce qui s'écrit sous un ange (y de l'écran) : le bouton de fin du tour (y 852) est sous l'ange le plus à
        /// droite ; chez le possédé, le bouton POUVOIRS (x 1356 à 1572, y 864) cachait le nom des pastilles de l'ange d'à côté
        /// (« BRÛLURE », 26 décembre) ; ailleurs, la main commence vers y 925.
        /// </summary>
        private float StateFloor(UnitW uw, float slot)
        {
            float left = uw.center.x - slot * 0.5f, right = uw.center.x + slot * 0.5f;
            return right > 1590f ? 846f : _powersRt != null && right > 1350f && left < 1578f ? 860f : 905f;
        }

        /// <summary>Les états d'un ange, sous sa règle. top : y (depuis le centre de la carte) où commence la première rangée.</summary>
        private void FoeStates(UnitW uw, F.FoeV foe, float top)
        {
            List<F.StatusV> list = foe.alive ? Stress(foe.statuses, StressFoe) : null;
            float slot = StateSlot(uw);
            float maxH = Mathf.Max(PillH * 0.5f, StateFloor(uw, slot) - (uw.center.y + top));
            HashSet<string> grown = StateChanges(uw, list);
            Local(uw.status, 0, top, slot, 2f);
            float used = StatePills(uw.status, list, slot, maxH, grown);
            if (list != null && list.Count > 0 && DebugStateLine.Length == 0) DebugPillPos = new Vector2(uw.center.x + _pillFirstX, uw.center.y + top + _pillFirstY);
            StateDebug("ange", foe.id, list, uw.center.y + top + used);
        }

        /// <summary>
        /// Les états de chaque héros, sous sa barre de vie (sous les étiquettes de son familier s'il en a un). Le compteur « ×N / dégâts »
        /// du tour se range juste dessous : Juice reçoit sa place. À appeler après UpdateFamiliars.
        /// </summary>
        private void HeroStates(F.FlowView f)
        {
            if (f == null || f.combat == null) return;
            // Les étiquettes d'un familier (« Morsure 3 · Brûlure 1 ») débordent sous la carte voisine : toutes les rangées d'états
            // des héros partent donc de la même hauteur, sous la plus basse de ces étiquettes (les héros ont un sol commun).
            float rowY = 0f;
            foreach (F.HeroV h in f.combat.heroes)
            {
                if (!_unitsById.TryGetValue(h.id, out UnitW uw) || uw.root == null) continue;
                float t = uw.center.y + uw.h * 0.5f + 48f;
                if ((h.hasFamiliar && h.familiar != null && !string.IsNullOrEmpty(h.familiar.id)) || FamLabelsShown(h.id))
                {
                    // les étiquettes du familier (sa barre de vie et sa morsure) descendent jusque-là : voir FamiliarLabels et TickFamiliar. Mort dans
                    // les règles, il se lit encore jusqu'au coup qui le tue : les pastilles s'écrivaient dessus (partie du 26 décembre sur le PC)
                    t = uw.center.y + uw.h * 0.5f + FamiliarSize(uw) * 0.117f + 72f;
                }
                rowY = Mathf.Max(rowY, t);
            }
            var rows = new List<(int id, float x, float half, float chain, float floor)>();   // chaque héros : la demi-largeur de ses pastilles, le haut de son compteur
            foreach (F.HeroV h in f.combat.heroes)
            {
                if (!_unitsById.TryGetValue(h.id, out UnitW uw) || uw.root == null || uw.status == null) continue;
                float barY = uw.h * 0.5f + 26f;
                float top = rowY - uw.center.y;
                float slot = StateSlot(uw);
                // sous le héros le plus à gauche : l'orbe d'énergie (160 depuis le 13 décembre : ses pointes commencent vers y 819) ;
                // ailleurs, la main (vers y 925)
                float floor = uw.center.x - slot * 0.5f < 232f ? 812f : 915f;
                if (!h.alive)
                {
                    // à terre : le crâne posé par UpdateUnit reste seul, à sa place d'origine sous la barre
                    _stateSeen.Remove(h.id); _swordWords.Remove(h.id);
                    Local(uw.status, 0, barY + 34f, uw.w, 30f);
                    Juice.ChainSlot(h.id, uw.center.x, uw.center.y + top, floor);
                    continue;
                }
                List<F.StatusV> list = Stress(h.statuses, StressHero);
                if (DebugForgeForce >= 0 && DebugStateStress <= 0 && (h.classId ?? "").ToLowerInvariant() == "crapaud")
                {
                    // pour le test : la Forge forcée s'écrit aussi dans la pastille, comme la vraie
                    list = list != null ? list.Where(x => x.id != "forge").ToList() : new List<F.StatusV>();
                    if (DebugForgeForce > 0) list.Add(new F.StatusV { id = "forge", name = "Forge", amount = DebugForgeForce, bad = false, text = "L'Épée fait " + DebugForgeForce + " dégâts de plus, jusqu'à la fin du combat." });
                }
                int n = list != null ? list.Count : 0;
                // une rangée avec les noms ; si le compteur du tour n'a plus 50 px dessous, les noms sautent (ils restent dans la bulle)
                float maxH = PillH + PillNameH;
                if (uw.center.y + top + maxH + 4f + 50f > floor) maxH = PillH;
                HashSet<string> grown = StateChanges(uw, list);
                Local(uw.status, 0, top, slot, 2f);
                float used = StatePills(uw.status, list, slot, maxH, grown);
                StateDebug("héros", h.id, list, uw.center.y + top + used);
                CellNote(uw, f, h, top + used + 4f); // en prison : la règle, sous la pastille (CombatScreen.Prison.cs)
                float under = Mathf.Max(uw.center.y + top + (n > 0 ? used + 4f : 0f), FamLabelsBottom(h.id) + 4f);
                Juice.ChainSlot(h.id, uw.center.x, under, floor);
                rows.Add((h.id, uw.center.x, n > 0 ? _pillsHalf : 0f, under, floor));
            }
            // le héros le plus à gauche porte des pastilles : entre elles et l'orbe d'énergie, son compteur n'a plus de place (il s'écrivait sur les pointes
            // du soleil). Il se met à côté d'elles, ou se tait si la rangée voisine est trop près. Le compteur du voisin sans pastille, écrit à la même
            // hauteur, descend d'une ligne pour le laisser passer
            foreach (var r in rows)
            {
                if (r.half <= 0f || r.floor > 900f || r.floor - r.chain > 40f) continue;
                float left = r.x + r.half + 8f, right = r.x + 175f;
                foreach (var o in rows)
                {
                    if (o.x <= r.x + 1f || o.x > r.x + 260f) continue;
                    if (o.half > 0f) right = Mathf.Min(right, o.x - o.half - 12f);
                    else Juice.ChainSlot(o.id, o.x, Mathf.Max(o.chain, rowY + 52f), o.floor);
                }
                Juice.ChainSlot(r.id, (left + right) * 0.5f, rowY, rowY + 48f, Mathf.Max(0f, right - left));
            }
        }
    }
}
