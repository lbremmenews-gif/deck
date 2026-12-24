using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// « La prison de Guantanamen » à l'écran (Loïc, 24 décembre ; la règle : Rules/Flow/ArcanaGame.Prison.cs). Le vote, le refus et la clé sont
    /// des lieux de la carte (CombatScreen.MapScenes.cs, scene_lieu_prison et scene_lieu_cle) ; l'entrée en prison est un avis en vignettes
    /// (CombatScreen.Tiles.cs), suivi des cartes améliorées (CombatScreen.Changes.cs).
    ///
    /// Ici, le combat (Loïc, 24 décembre, 11 h 49 : « ça serait bien qu'en combat, on voit que la personne soit emprisonnée, qu'il y a un truc
    /// qui le montre »). Toute la table le voit, du premier coup d'œil :
    ///  - sa carte n'est plus la même : le héros est dans sa cellule, en pyjama rayé, un boulet au pied (CardFlips/flip_(classe)_prison) ;
    ///  - une cage est fermée autour : des barreaux, une chaîne, un cadenas, et la pancarte « EN PRISON » au-dessus ;
    ///  - elle tombe du ciel au début de chaque combat, et ses barreaux tremblent quand il joue ;
    ///  - dans la colonne des joueurs, trois barreaux sur son écusson.
    /// La pastille « En prison », sous la carte, dit la règle. Dessins : Docs/maquette-vfx/cards.js (PRISON) et etats.js (prison_*).
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Pour les tests : le héros dans la cage (-1 : aucun), sa planche, ses barreaux, sa pancarte, les écussons grillagés et les coups dans les barreaux.</summary>
        public int DebugCellHero = -1;
        public string DebugPrisonSheet { get { UnitW u = Caged(); return u?.card != null && u.card.texture != null ? u.card.texture.name : ""; } }
        public int DebugCageBars { get { UnitW u = Caged(); return u != null ? u.cage.bars.Length : 0; } }
        public string DebugCageSign { get { UnitW u = Caged(); return u?.cage.sign != null ? u.cage.sign.text : ""; } }
        public int DebugCellBadges, DebugCageRattles;
        private UnitW Caged() => _unitsById.Values.FirstOrDefault(u => u.cage != null && u.cage.root != null);

        // ------------------------------------------------------------------ sa carte : le même héros, dans sa cellule

        /// <summary>Les héros en cellule dans ce combat : unité → classe.</summary>
        private readonly Dictionary<int, string> _cells = new Dictionary<int, string>();
        private static readonly Dictionary<string, Texture2D> PrisonSheets = new Dictionary<string, Texture2D>();

        private void SyncCells(PlayerView v)
        {
            _cells.Clear();
            F.CombatV c = v != null && v.hasFlow && v.flow != null ? v.flow.combat : null;
            if (c == null) return;
            foreach (F.HeroV h in c.heroes)
                if (h.cell && h.alive) _cells[h.id] = (h.classId ?? "").ToLowerInvariant();
        }

        /// <summary>La planche du prisonnier, chargée seulement quand quelqu'un est en prison (sans planche : sa carte ordinaire, dans la cage).</summary>
        private static Texture2D PrisonSheet(string cls)
        {
            if (string.IsNullOrEmpty(cls)) return null;
            if (!PrisonSheets.TryGetValue(cls, out Texture2D t) || t == null) { t = Resources.Load<Texture2D>("CardFlips/flip_" + cls + "_prison"); PrisonSheets[cls] = t; }
            return t;
        }

        /// <summary>Plus personne en prison : on rend la mémoire de la planche.</summary>
        private static void ReleasePrisonSheets()
        {
            if (PrisonSheets.Count == 0) return;
            foreach (Texture2D t in PrisonSheets.Values) if (t != null) Resources.UnloadAsset(t);
            PrisonSheets.Clear();
        }

        // ------------------------------------------------------------------ la cage

        private sealed class CageW
        {
            public RectTransform root, padlock;
            public CanvasGroup group;
            public RectTransform[] bars;
            public float[] barX;
            public TextMeshProUGUI sign;
            public float fallAt = -100f, rattleAt = -100f, seenAct, force = 1f; // chute, dernier tremblement, dernière action vue, sa force
        }

        /// <summary>Où passent les barreaux (la carte fait 512 de large) : jamais sur les yeux du héros, on doit le reconnaître.</summary>
        private static readonly Dictionary<string, float[]> CageBarsAt = new Dictionary<string, float[]>
        {
            { "rat", new[] { 90f, 173f, 256f, 339f, 422f } }, { "crapaud", new[] { 108f, 207f, 305f, 404f } }, { "hibou", new[] { 92f, 174f, 256f, 338f, 420f } },
            { "serpent", new[] { 108f, 207f, 305f, 404f } }, { "poisson", new[] { 82f, 172f, 262f, 352f, 442f } }, { "chien", new[] { 84f, 170f, 256f, 342f, 428f } }
        };
        private const float CageBarY = -64f, CageHigh = 560f, CageFall = 0.34f, CageWait = 0.8f;
        /// <summary>Un combat vient de commencer devant moi : la cage du prisonnier tombe, au lieu d'être déjà là.</summary>
        private bool _cageDrop;
        /// <summary>Essai : la cage tombe même avec des arguments « -deck- ».</summary>
        public static bool CageFallForce;

        /// <summary>La cage autour de la carte du prisonnier, tant que cell est vrai.</summary>
        private void CellMark(UnitW uw, F.HeroV h)
        {
            if (!h.cell || !h.alive)
            {
                if (uw.cage != null) { if (uw.cage.root != null) DestroyNow(uw.cage.root.gameObject); uw.cage = null; }
                if (DebugCellHero == h.id) DebugCellHero = -1;
                return;
            }
            DebugCellHero = h.id;
            if (uw.cage == null || uw.cage.root == null) BuildCage(uw, h);
            if (!_cageDrop) return;
            _cageDrop = false;
            if (Application.isPlaying && (CageFallForce || !TestArgs)) DropCage(uw, CageWait); // le temps que la tache d'encre s'ouvre
        }

        private void BuildCage(UnitW uw, F.HeroV h)
        {
            float k = uw.w / 512f;
            var c = new CageW { root = UiKit.Rect("Cage de la prison", uw.body), seenAct = uw.actStart };
            Local(c.root, 0f, 0f, uw.w, uw.h);
            c.group = c.root.gameObject.AddComponent<CanvasGroup>();
            c.group.blocksRaycasts = false; c.group.interactable = false;
            // juste au-dessus de la carte : la pastille du tour et l'étiquette du nom du joueur passent devant
            if (uw.card != null) c.root.SetSiblingIndex(uw.card.transform.GetSiblingIndex() + 1);
            Image Piece(string sprite, string name, float x, float y, float w, float hh)
            {
                Image im = Img(c.root, sprite, name);
                if (im.sprite == null) im.enabled = false;
                Local(im.rectTransform, x * k, y * k, w * k, hh * k);
                return im;
            }
            // les barreaux d'abord : le bâti passe sur leurs deux bouts (mesures de etats.js, comptées depuis le milieu de la carte)
            float[] xs = CageBarsAt.TryGetValue((h.classId ?? "").ToLowerInvariant(), out float[] own) ? own : CageBarsAt["rat"];
            c.bars = new RectTransform[xs.Length];
            c.barX = new float[xs.Length];
            for (int i = 0; i < xs.Length; i++)
            {
                c.barX[i] = (xs[i] - 256f) * k;
                c.bars[i] = Piece("prison_barre", "Barreau", xs[i] - 256f, CageBarY, 44f, 712f).rectTransform;
            }
            Piece("prison_cage", "Bâti", 0f, -52f, 572f, 956f);
            c.padlock = Piece("prison_cadenas", "Chaîne et cadenas", 0f, 181f, 300f, 190f).rectTransform;
            RectTransform plate = Piece("prison_pancarte", "Pancarte", 0f, -494f, 480f, 132f).rectTransform;
            c.sign = Txt(plate, "EN PRISON", 60f * k, UiKit.Cream, true, TextAlignmentOptions.Center, 2f);
            Local(c.sign.rectTransform, 0f, 0f, 372f * k, 84f * k);
            c.sign.enableAutoSizing = true; c.sign.fontSizeMin = 8f; c.sign.fontSizeMax = 60f * k;
            c.sign.raycastTarget = false;
            F.StatusV why = h.statuses.FirstOrDefault(s => s.id == "enferme");
            if (why != null) TipOnText(plate, why.name, why.text);
            uw.cage = c;
        }

        /// <summary>Elle tombe d'en haut dans « wait » secondes, rebondit une fois et fait sonner toute sa ferraille.</summary>
        private void DropCage(UnitW uw, float wait)
        {
            CageW c = uw.cage;
            c.fallAt = Now + wait;
            c.rattleAt = c.fallAt + CageFall;
            c.force = 1.7f;
            Sfx.Play("foire_ferraille", 0.6f, 0.62f, wait + CageFall);
            Sfx.Play("chaine", 0.55f, 0.9f, wait + CageFall + 0.06f);
        }

        /// <summary>Essai : la cage retombe tout de suite.</summary>
        public bool DebugDropCage() { UnitW u = Caged(); if (u == null) return false; DropCage(u, 0f); return true; }

        /// <summary>À chaque image : la cage tient debout toute seule, le héros vit derrière, et les barreaux tremblent quand il joue.</summary>
        private void TickCage(UnitW uw, float now, float boil)
        {
            CageW c = uw.cage;
            if (c.root == null) { uw.cage = null; return; }
            // il ne bondit pas hors de sa cellule : son élan et son souffle restent derrière les barreaux
            uw.body.localEulerAngles = Vector3.zero;
            uw.body.anchoredPosition = Vector2.zero;
            uw.body.localScale = Vector3.one;
            if (uw.card != null)
            {
                RectTransform card = uw.card.rectTransform;
                card.localEulerAngles = new Vector3(0f, 0f, boil);
                card.anchoredPosition = new Vector2(uw.actOff.x * 0.25f, -uw.actOff.y * 0.5f);
            }
            float s = uw.w / 172f;
            if (uw.actStart != c.seenAct)
            {
                // il vient de jouer : il cogne contre les barreaux, à l'instant du coup
                c.seenAct = uw.actStart;
                c.rattleAt = uw.actStart + (uw.actKind == 0 ? Deck.Vfx.CardFlipbook.HitTime : 0.12f);
                c.force = 1f;
                DebugCageRattles++;
                Sfx.Varied("foire_ferraille", 0.3f, 0.08f, Mathf.Max(0f, c.rattleAt - now));
            }
            float t = now - c.fallAt, up = 0f;
            if (t < 0f) up = CageHigh;
            else if (t < CageFall) up = CageHigh * (1f - t * t / (CageFall * CageFall));
            else if (t < CageFall + 0.22f) up = 15f * Bump((t - CageFall) / 0.22f);
            else if (t < CageFall + 0.34f) up = 4f * Bump((t - CageFall - 0.22f) / 0.12f);
            c.root.anchoredPosition = new Vector2(0f, up * s);
            c.group.alpha = t < 0f ? 0f : Mathf.Clamp01(t / 0.08f);
            float r = now - c.rattleAt;
            for (int i = 0; i < c.bars.Length; i++)
            {
                float q = r - i * 0.04f; // de gauche à droite, comme une tasse qu'on passe dessus
                float dx = q >= 0f && q < 0.8f ? Mathf.Sin(q * 64f + i) * 3f * c.force * Mathf.Exp(-5.5f * q) : 0f;
                c.bars[i].anchoredPosition = new Vector2(c.barX[i] + dx * s, -CageBarY * uw.w / 512f);
            }
            float swing = r >= 0f && r < 1.4f ? Mathf.Sin(r * 15f) * 4f * c.force * Mathf.Exp(-3f * r) : 0f;
            c.padlock.localEulerAngles = new Vector3(0f, 0f, swing);
        }

        /// <summary>Trois barreaux sur l'écusson d'un prisonnier (colonne des joueurs en combat, rangée de la carte).</summary>
        private void CellBadge(Transform parent, float cx, float cy, float size, bool local)
        {
            Image g = Img(parent, "prison_grille", "Barreaux");
            if (g.sprite == null) g.enabled = false;
            if (local) Local(g.rectTransform, cx, cy, size, size); else Place(g.rectTransform, cx, cy, size, size);
        }

        /// <summary>Pour les tests : le mot du prisonnier sous sa pastille, vide quand il n'est pas affiché.</summary>
        public string DebugCellNote = "";

        /// <summary>
        /// Le mot du prisonnier, sous la pastille de sa propre carte et dans l'écriture de la règle des anges : au premier tour de chaque combat,
        /// jusqu'à sa première carte (le compteur « ×N / dégâts » prend alors la place). Avant la revue 46, un bandeau au-dessus de la main :
        /// une carte levée passait dessus. top : y (depuis le centre de la carte) où il commence.
        /// </summary>
        private void CellNote(UnitW uw, F.FlowView f, F.HeroV h, float top)
        {
            DestroyChildren(uw.root, "Mot de la cellule");
            if (h.id != f.combat.myHero) return;
            DebugCellNote = "";
            if (!h.cell || f.combat.round > 1 || _v == null || _v.endedTurn || _v.discardCount > 0) return;
            const float wide = 300f, high = 46f;
            TextMeshProUGUI t = Txt(uw.root, "Rien ne t'atteint.\nTon jeu t'attend dehors.", 17, UiKit.Hex(0xa3301e), false, TextAlignmentOptions.Top, 1);
            t.gameObject.name = "Mot de la cellule";
            t.textWrappingMode = TextWrappingModes.Normal;
            t.enableAutoSizing = true; t.fontSizeMin = 12f; t.fontSizeMax = 17f;
            t.outlineWidth = 0.2f; t.outlineColor = UiKit.Cream;
            t.raycastTarget = false;
            Local(t.rectTransform, 0f, top + high * 0.5f, wide, high);
            DebugCellNote = t.text;
        }
    }
}
