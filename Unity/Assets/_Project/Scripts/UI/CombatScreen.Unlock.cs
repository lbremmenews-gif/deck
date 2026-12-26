using System;
using System.Collections.Generic;
using Deck.Rules.Arcana;
using Deck.Vfx;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// L'écran « Morceau de carte » (demande de Loïc du 26 décembre : à chaque partie gagnée, « on gagne à l'écran un morceau déchiré de la carte du
    /// héros » ; cinq victoires, et « on a les 5 morceaux déchirés qui sont reconstitués, et ça le débloque »). Quand la fin de partie dit que ce joueur
    /// l'a gagnée (FlowView.over.piece : le Poisson avec la table, le Chien en possédé), il passe entre le film et la Page du Livre : le morceau tombe
    /// en voltigeant, se plaque à sa place sur la carte retournée, l'adhésif le tient, une phrase dit ce qu'on y voit et combien il en manque.
    /// Au dernier morceau, la carte tremble, l'adhésif saute, les déchirures se referment en or : c'est la carte entière, et « Nouveau héros ».
    /// Le morceau est écrit dans le fichier du joueur (Profile) dès que la fin de partie arrive, que l'écran soit regardé ou non.
    /// La carte et ses morceaux : TornCard.cs, TornShapes.cs. La règle : Rules/Arcana/ArcanaNewHeroes.cs (Unlocks).
    /// </summary>
    public sealed partial class CombatScreen
    {
        private bool _unlockChecked, _unlockSung, _unlockWhole;
        private string _unlockShow = "";
        private int _unlockPiece, _unlockBeat;
        private float _unlockAt, _unlockWholeAt;
        private static string _endPaid = "";   // la dernière fin de partie qui a donné son morceau et sa page

        // l'heure de chaque chose, en secondes depuis le lever du rideau
        private const float UnFall = 0.7f, UnHover = 2.3f, UnSlam = 2.62f, UnLand = 2.75f, UnTape = 3.05f, UnTapeStep = 0.26f;
        private const float UnTremble = 3.7f, UnPeel = 4.2f, UnSnap = 5.0f, UnHeal = 5.2f, UnWhole = 6.1f, UnDawn = 0.45f, UnAct = 0.9f;
        // la carte à gauche, les mots à droite
        private const float UnCardX = 560f, UnCardY = 592f, UnCardK = 0.97f, UnX = 1270f;

        /// <summary>Pour le test : écrans montrés, le héros et le numéro du morceau du dernier, la carte est-elle entière, l'écran est-il là.</summary>
        public int DebugUnlockScreens, DebugUnlockPiece;
        public string DebugUnlockShown = "";
        public bool DebugUnlockOpen => _unlockShow.Length > 0;
        public bool DebugUnlockWhole => _unlockWhole;
        public void DebugCloseUnlock() { if (_unlockShow.Length > 0) { _unlockShow = ""; Redraw(); } }
        /// <summary>
        /// Pour le test, à l'écran de fin de partie seulement (après DebugSkipEndIntro) : montre le morceau n de ce héros (« poisson » ou « chien »), sans toucher
        /// au fichier du joueur ; le dernier : la carte entière, « Nouveau héros ». play : avec toute la scène, sinon déjà posé. « unlock:continuer » le referme.
        /// </summary>
        public void DebugShowUnlock(string id, int piece = Unlocks.Pieces, bool play = false)
        {
            _unlockChecked = true; _unlockSung = false; _unlockShow = id ?? ""; _unlockPiece = piece; _unlockPlay = play;
            Redraw();
        }
        private bool _unlockPlay;

        /// <summary>Hors de l'écran de fin : on oublie (une nouvelle partie pourra donner un autre morceau).</summary>
        private void UnlockForget() { _unlockChecked = false; _unlockSung = false; _unlockWhole = false; _unlockShow = ""; _steamOverDone = _steamHeroDone = false; }

        private bool _steamOverDone, _steamHeroDone;

        /// <summary>Les succès Steam de cette fin de partie (SteamAchievements.GameOver), une fois par partie.</summary>
        private void SteamOverCheck(F.FlowView f)
        {
            if (_steamOverDone) return;
            _steamOverDone = true;
            try { SteamAchievements.GameOver(f, _seats != null && !_seats.LocalSeats); }
            catch (Exception e) { Debug.LogWarning("[SUCCÈS] " + e.Message); }
        }

        /// <summary>Les succès Steam du Poisson et du Chien, une fois par partie : quand la carte est recollée à l'écran, pas avant (la bulle de Steam dirait la surprise).</summary>
        private void SteamHeroCheck()
        {
            if (_steamHeroDone) return;
            _steamHeroDone = true;
            try { SteamAchievements.Heroes(); }
            catch (Exception e) { Debug.LogWarning("[SUCCÈS] " + e.Message); }
        }

        /// <summary>Dès que la fin de partie arrive, avant même que le dernier coup se joue à l'écran : le morceau et la Page du Livre gagnés sont écrits dans les
        /// fichiers du joueur, une seule fois par partie. Coupé d'Internet puis revenu à la table, un ami retrouve la même fin : elle ne lui donne rien de plus.</summary>
        private void PrizeCheck(F.FlowView f)
        {
            if (_unlockChecked && _pageChecked) return;
            string end = EndPrint(f);
            bool paid = end == _endPaid && _seats != null && !_seats.LocalSeats;
            _endPaid = end;
            if (!_unlockChecked) { _unlockPiece = paid || f.over.piece.Length == 0 ? 0 : Profile.AddPiece(f.over.piece); _unlockShow = _unlockPiece > 0 ? f.over.piece : ""; _unlockPlay = false; }
            if (!_pageChecked) { _pageShow = !paid && f.over.pageWon ? Profile.AddPage() : 0; _pageView = null; }
            _unlockChecked = _pageChecked = true;
        }

        /// <summary>De quoi reconnaître une fin de partie : qui a gagné, qui était possédé, les héros et les chiffres de chacun (pas les noms : un ami qui s'en va change le sien).</summary>
        private static string EndPrint(F.FlowView f)
        {
            F.OverV o = f.over;
            string s = o.winner + "|" + o.possessedPlayer + "|" + f.player + "|" + o.exorcisms + "|" + o.wrongVerdicts;
            foreach (F.SeatV p in f.seats) s += "|" + p.classId;
            foreach (F.AwardV a in o.awards) s += "|" + a.key + "," + a.player + "," + a.amount;
            return s;
        }

        private static string UnlockStory(string id) => id == "poisson"
            ? "Les Restes ont fait tomber Melchisedec.\nDans les décombres du Paradis,\nun bocal est resté debout."
            : "Melchisedec a gagné. Le pain est servi.\nSous la table, quelqu'un attendait les restes.";

        private static string UnlockPitch(string id) => id == "poisson"
            ? "Il souffle des bulles qui éclatent au tour suivant,\nglisse entre les coups\net repêche ses meilleures cartes."
            : "Il mord l'ange que ses alliés attaquent,\ntraque une Proie\net encaisse les coups à la place des autres.";

        /// <summary>Dessine l'écran s'il y en a un à montrer. Vrai : il occupe l'écran (la feuille de fin attend CONTINUER).</summary>
        private bool DrawUnlock(F.OverV o)
        {
            if (_unlockShow.Length == 0) return false;
            string id = _unlockShow;
            bool last = _unlockPiece >= Unlocks.Pieces, still = TestArgs && !_unlockPlay;
            if (!_unlockSung)   // une fois, même si l'écran est redessiné
            {
                _unlockSung = true; DebugUnlockScreens++;
                _unlockAt = still ? -1000f : Now; _unlockBeat = still ? 100 : 0;
                _unlockWhole = still && last; _unlockWholeAt = -1000f;
                Sfx.Play("feuilles", 0.7f);
            }
            DebugUnlockShown = id; DebugUnlockPiece = _unlockPiece;
            if (_v != null && _othersSig != "grille") DrawOthers(_v);   // la colonne des vies s'efface du rideau
            // violet tant qu'on ne sait pas qui c'est ; puis la couleur du héros se lève : l'eau du Poisson, le rouge du Chien
            const int secret = 2;
            int hue = !_unlockWhole ? secret : id == ArcanaContent.Poisson ? 0 : NsRed;
            if (_unlockWhole && Now - _unlockWholeAt < UnDawn)
            {
                Stage(_phase, secret, UnCardY, 52f, UnCardX);
                RectTransform dawn = UiKit.Rect("Couleur du héros", _phase); UiKit.Stretch(dawn);
                CanvasGroup cg = dawn.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0f;
                Stage(dawn, hue, UnCardY, 52f, UnCardX);
                _fezAnim.Add(now => { if (cg == null) return false; cg.alpha = Mathf.Clamp01((now - _unlockWholeAt) / UnDawn); return cg.alpha < 1f; });
            }
            else Stage(_phase, hue, UnCardY, 52f, UnCardX);
            if (_unlockWhole) DrawWholeHero(id); else DrawPiece(id, last);
            StageOpens(_phase, hue, 52f, _unlockAt);
            return true;
        }

        private void CloseUnlock() { _unlockShow = ""; Redraw(); }

        // ---------------------------------------------------------------- un morceau de plus

        private void DrawPiece(string id, bool last)
        {
            // un clic n'importe où : le morceau se pose tout de suite, puis la carte se referme
            Image veil = Img(_phase, "__aucun", "Passer"); veil.sprite = null; veil.color = new Color(0f, 0f, 0f, 0f); veil.raycastTarget = true;
            UiKit.Stretch(veil.rectTransform);
            var skip = veil.gameObject.AddComponent<Button>(); skip.transition = Selectable.Transition.None;
            skip.onClick.AddListener(() =>
            {
                float t = Now - _unlockAt;
                if (t < UnSlam) _unlockAt = Now - UnSlam;
                else if (last && t > UnLand && t < UnSnap) _unlockAt = Now - UnSnap;
            });

            TornCard card = TornCard.Make(_phase, _art, id, _unlockPiece);
            var root = (RectTransform)card.transform;
            Place(root, UnCardX, UnCardY, TornShapes.W, TornShapes.H);
            root.localScale = new Vector3(UnCardK, UnCardK, 1f);
            TornCard.Bit fresh = card.Bits.Count > 0 ? card.Bits[card.Bits.Count - 1] : null;
            RectTransform scraps = UiKit.Rect("Miettes de papier", root); UiKit.Stretch(scraps);

            // les mots
            Image rib = Img(_phase, "ruban_titre", "Ruban"); rib.raycastTarget = false; rib.color = UiKit.Hex(0xe8573f);
            Place(rib.rectTransform, UnX, 256, 640, 78);
            TextMeshProUGUI head = Txt(rib.rectTransform, "MORCEAU DE CARTE", 32, UiKit.Cream, true, TextAlignmentOptions.Center, 5);
            Local(head.rectTransform, 0, -2, 500, 56); head.enableAutoSizing = true; head.fontSizeMin = 18; head.fontSizeMax = 32;
            string Count(int n) => n + " sur " + Unlocks.Pieces;
            TextMeshProUGUI count = Gothic(Txt(_phase, "", 138, UiKit.Cream, false, TextAlignmentOptions.Center), Count(_unlockPiece));
            count.textWrappingMode = TextWrappingModes.NoWrap; count.enableAutoSizing = true; count.fontSizeMin = 60; count.fontSizeMax = 138;
            Place(count.rectTransform, UnX, 390, 780, 160);
            RectTransform words = UiKit.Rect("Mots", _phase); UiKit.Stretch(words);
            CanvasGroup say = words.gameObject.AddComponent<CanvasGroup>();
            TextMeshProUGUI t1 = Txt(words, KeepTogether(fresh != null ? fresh.shape.says : ""), 40, UiKit.Cream, false, TextAlignmentOptions.Center);
            t1.fontStyle = FontStyles.Italic; t1.textWrappingMode = TextWrappingModes.NoWrap; t1.lineSpacing = 6f;   // les retours à la ligne sont dans les phrases : une ligne trop longue rapetisse, elle ne se coupe pas
            t1.enableAutoSizing = true; t1.fontSizeMin = 22; t1.fontSizeMax = 40;
            Place(t1.rectTransform, UnX, 540, 800, 116);
            if (!last)
            {
                Image line = Img(words, "__aucun", "Trait"); line.sprite = null; line.color = UiKit.Ochre; line.raycastTarget = false;
                Place(line.rectTransform, UnX, 616, 240, 5);
                // au tout premier morceau, d'où il sort et comment en gagner d'autres ; ensuite, seulement ce qui reste à faire
                void Say(string shown, float y, float h)
                {
                    TextMeshProUGUI t2 = Txt(words, "", 31, UiKit.Cream, false, TextAlignmentOptions.Center);
                    LocText.PutShown(t2, shown);
                    t2.textWrappingMode = TextWrappingModes.NoWrap; t2.enableAutoSizing = true; t2.fontSizeMin = 18; t2.fontSizeMax = 31;
                    Place(t2.rectTransform, UnX, y, 810, h);
                }
                if (_unlockPiece > 1) Say(Deck.Rules.Loc.T(TornShapes.Left(id, _unlockPiece)), 732, 96);
                else
                {
                    Say(Deck.Rules.Loc.T("Quelqu'un a déchiré la carte d'un héros.") + "\n" + Deck.Rules.Loc.T(TornShapes.How(id)), 690, 122);
                    Say(Deck.Rules.Loc.T("Rassemble les " + Unlocks.Pieces + " morceaux,\net ce héros est à toi."), 799, 84);
                }
                Button go = KitButton(words, "bouton_jaune", "CONTINUER", UnX, 908, 320, 80, 31, UiKit.Ink, CloseUnlock);
                DebugTarget("unlock:continuer", go.targetGraphic);
            }

            bool turned = false;
            int shown = -1;
            _fezAnim.Add(now =>
            {
                if (root == null || fresh == null) return false;
                float t = now - _unlockAt;
                // le morceau qui arrive
                fresh.paper.gameObject.SetActive(t > UnFall);
                if (t < UnLand) Flutter(fresh, t); else if (t < UnSnap || !last) fresh.Rest();
                for (int i = 0; i < fresh.tapes.Count; i++)
                {
                    float k = Mathf.Clamp01((t - UnTape - i * UnTapeStep) / 0.09f);
                    fresh.tapes[i].gameObject.SetActive(k > 0f);
                    fresh.tapes[i].localScale = Vector3.one * Mathf.Lerp(1.7f, 1f, k);
                }
                // le choc : toute la carte s'enfonce et se balance
                float hit = t - UnLand, swing = hit > 0f && hit < 0.45f ? (1f - hit / 0.45f) : 0f;
                float knock = hit > 0f && hit < 0.16f ? Mathf.Sin(hit / 0.16f * Mathf.PI) : 0f;
                root.localScale = Vector3.one * (UnCardK * (1f - 0.035f * knock));
                root.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(hit * 34f) * 1.1f * swing * swing);
                // le compte : l'ancien nombre se retourne
                int n = t < UnLand + 0.1f ? _unlockPiece - 1 : _unlockPiece;
                if (n != shown) { shown = n; count.text = Count(n); }
                float flip = Mathf.Abs(t - UnLand - 0.1f) / 0.12f;
                count.rectTransform.localScale = new Vector3(1f, flip < 1f ? Mathf.Max(0.04f, flip) : 1f, 1f);
                count.alpha = Mathf.Clamp01((t - 0.5f) / 0.3f);
                say.alpha = Mathf.Clamp01((t - UnLand - 0.35f) / 0.35f); say.interactable = say.blocksRaycasts = say.alpha > 0.5f;
                Beats(card, fresh, scraps, id, last, t);
                if (last && t > UnTremble) Mend(card, root, t);
                if (!last || t < UnWhole || turned) return true;
                turned = true;
                _unlockWhole = true; _unlockWholeAt = Now;
                Redraw();
                return false;
            });
        }

        /// <summary>Le morceau tombe comme une feuille : de grands balancements qui s'apaisent, il plane au-dessus de sa place, prend de l'élan, se plaque.</summary>
        private static void Flutter(TornCard.Bit b, float t)
        {
            float k = Mathf.Clamp01((t - UnFall) / (UnHover - UnFall)), calm = 1f - k, sway = k * Mathf.PI * 3.1f + 0.6f;
            float above = (-320f - UnCardY) / UnCardK - (b.shape.centre.y - TornShapes.H * 0.5f), ease = 1f - Mathf.Pow(calm, 1.7f);   // il part juste au-dessus de l'écran
            var at = new Vector2(Mathf.Sin(sway) * 250f * Mathf.Pow(calm, 1.1f), Mathf.Lerp(above, -44f, ease) - Mathf.Abs(Mathf.Cos(sway)) * 70f * calm);
            float angle = Mathf.Cos(sway) * 46f * Mathf.Pow(calm, 0.9f), size = Mathf.Lerp(1.62f, 1.2f, ease), height = Mathf.Lerp(120f, 46f, k);
            float up = Mathf.Clamp01((t - UnHover) / (UnSlam - UnHover)); up = up * up * (3f - 2f * up);
            at.y -= 30f * up; size += 0.1f * up; height += 18f * up; angle -= 5f * up;
            float down = Mathf.Clamp01((t - UnSlam) / (UnLand - UnSlam)); down *= down;
            b.Pose(Vector2.Lerp(at, b.rest, down), Mathf.Lerp(angle, b.tilt, down), Mathf.Lerp(size, 1f, down), Mathf.Lerp(height, 0f, down));
        }

        /// <summary>Ce qui arrive une seule fois, à son heure : les bruits, les miettes de papier.</summary>
        private void Beats(TornCard card, TornCard.Bit fresh, RectTransform scraps, string id, bool last, float t)
        {
            // un clic a sauté son heure : il passe sans bruit
            bool Once(int beat, float at) { if (_unlockBeat != beat || t < at) return false; _unlockBeat = beat + 1; return t < at + 0.3f; }
            if (Once(0, UnFall)) Sfx.Play("morceau_chute", 0.8f);
            if (Once(1, UnLand))
            {
                Sfx.Play("morceau_pose");
                // une note de plus à chaque morceau : l'accord du héros se complète (ré majeur avec les Restes, la mineur avec Melchisedec)
                int[] chord = id == ArcanaContent.Poisson ? new[] { 0, 4, 7, 12, 16 } : new[] { -5, -2, 2, 7, 10 };
                Sfx.Play("morceau_note", 0.75f, Mathf.Pow(2f, chord[Mathf.Clamp(_unlockPiece - 1, 0, chord.Length - 1)] / 12f), 0.05f);
                Scraps(scraps, fresh, 16);
            }
            for (int i = 0; i < 2; i++) if (Once(2 + i, UnTape + i * UnTapeStep - 0.1f) && i < fresh.tapes.Count) Sfx.Varied("scotch", 0.75f, 0.08f);
            if (!last) return;
            if (Once(4, UnTremble)) Sfx.Play("carte_tremble");
            if (Once(5, UnSnap)) { Sfx.Play("morceau_pose", 0.9f, 1.12f); foreach (TornCard.Bit b in card.Bits) Scraps(scraps, b, 5); }
            if (Once(6, UnHeal)) Sfx.Play("carte_refaite");
        }

        /// <summary>Le dernier morceau est là : la carte tremble, l'adhésif saute, les morceaux se rejoignent, les déchirures se referment en or.</summary>
        private static void Mend(TornCard card, RectTransform root, float t)
        {
            float rise = Mathf.Clamp01((t - UnTremble) / (UnSnap - UnTremble)), snap = Mathf.Clamp01((t - UnSnap) / 0.12f), heal = Mathf.Clamp01((t - UnHeal) / (UnWhole - UnHeal));
            int step = Mathf.FloorToInt(t * 26f);
            for (int i = 0; i < card.Bits.Count; i++)
            {
                TornCard.Bit b = card.Bits[i];
                Vector2 jump = new Vector2(TornShapes.Chance(step, i * 3 + 1) - 0.5f, TornShapes.Chance(step, i * 3 + 2) - 0.5f) * (9f * rise * rise * (1f - snap));
                // juste avant de se rejoindre, ils s'écartent : ils prennent leur élan
                float open = 1f + 2.6f * Mathf.Clamp01((rise - 0.72f) / 0.28f);
                b.Pose((b.rest * open + jump) * (1f - snap), b.tilt * (1f - snap), 1f, 0f);
                b.rim.Heal = heal;
                for (int k = 0; k < b.tapes.Count; k++)
                {
                    RectTransform tape = b.tapes[k];
                    float off = t - UnPeel - (i * 2 + k) * 0.075f;
                    if (off <= 0f) continue;
                    // il se décolle d'un coup et tombe
                    Vector3 home = b.shape.tapes[k];
                    float side = home.x < TornShapes.W * 0.5f ? -1f : 1f;
                    tape.anchoredPosition = new Vector2(home.x + side * 260f * off, -home.y + 330f * off - 1500f * off * off);
                    tape.localEulerAngles = new Vector3(0f, 0f, -home.z - side * 420f * off);
                    tape.GetComponent<TornLayer>().color = new Color(1f, 1f, 1f, Mathf.Clamp01(1.4f - off * 1.6f));
                }
            }
            float grow = heal * heal;
            root.localScale = Vector3.one * (UnCardK * (1f - 0.03f * Mathf.Sin(snap * Mathf.PI) + 0.05f * grow));
            root.localEulerAngles = Vector3.zero;
        }

        /// <summary>Des miettes de papier sautent de la déchirure.</summary>
        private void Scraps(RectTransform layer, TornCard.Bit b, int count)
        {
            Color[] colors = { UiKit.Cream, UiKit.Hex(0xfdf8ea), UiKit.Cream, UiKit.Ochre };
            var edges = new List<int>();
            for (int i = 0; i < b.shape.rip.Length; i++) if (b.shape.rip[i] > 0) edges.Add(i);
            if (edges.Count == 0) return;
            float t0 = Now;
            for (int i = 0; i < count; i++)
            {
                float Any(int k) => TornShapes.Chance(i * 7 + k, _unlockPiece * 31 + b.shape.edge.Length);
                Vector2 from = b.shape.edge[edges[Mathf.FloorToInt(Any(0) * (edges.Count - 1))]], way = (from - b.shape.centre).normalized;
                RectTransform rt = UiKit.Rect("Miette", layer);
                Image im = rt.gameObject.AddComponent<Image>(); im.raycastTarget = false; im.color = colors[i % colors.Length];
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(7f + 11f * Any(1), 5f + 8f * Any(2));
                float speed = 160f + 420f * Any(3), life = 0.5f + 0.45f * Any(4), spin = (Any(5) - 0.5f) * 1400f, lift = 120f + 260f * Any(6);
                _fezAnim.Add(now =>
                {
                    if (rt == null) return false;
                    float s = now - t0;
                    if (s > life) { Destroy(rt.gameObject); return false; }
                    rt.anchoredPosition = new Vector2(from.x + way.x * speed * s, -from.y - way.y * speed * s + lift * s - 1100f * s * s);
                    rt.localEulerAngles = new Vector3(0f, 0f, spin * s);
                    rt.localScale = Vector3.one * Mathf.Clamp01((life - s) * 5f);
                    return true;
                });
            }
        }

        // ---------------------------------------------------------------- la carte entière

        /// <summary>« Nouveau héros » (9 décembre) : sa carte animée joue son action, son nom, d'où il vient, ce qu'il sait faire.</summary>
        private void DrawWholeHero(string id)
        {
            float at = _unlockWholeAt;
            bool fresh = Now - at < 0.3f;   // l'écran arrive ; redessiné plus tard, tout est déjà posé
            // une gerbe d'or derrière la carte
            Image burst = Img(_phase, "notes_rayons", "Gerbe"); burst.raycastTarget = false;
            if (burst.sprite == null) burst.enabled = false;
            burst.color = UiKit.Ochre;
            Place(burst.rectTransform, UnCardX, UnCardY, 1440, 1440);
            const float h = TornShapes.H * UnCardK, w = TornShapes.W * UnCardK;
            RectTransform card = BigCard(_phase, FlipNamed(id), CardFlipbook.Columns, CardFlipbook.Rows, 12, 12f, UnCardX, UnCardY, w, h, 0f);
            SheetPlayer sheet = card.GetComponentInChildren<SheetPlayer>();
            float real = Time.realtimeSinceStartup + UnAct;
            if (sheet != null && fresh) { sheet.hold = true; sheet.frames = CardFlipbook.Columns * CardFlipbook.Rows; }
            bool acted = !fresh;
            RectTransform brt = burst.rectTransform;
            _fezAnim.Add(now =>
            {
                if (card == null) return false;
                float t = now - at, pop = Mathf.Clamp01(t / 0.42f);
                float k = 1f + 0.05f * (1f - pop) + 0.10f * Mathf.Sin(pop * Mathf.PI) * (1f - pop);
                card.localScale = new Vector3(k, k, 1f);
                float open = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.5f), 3f);
                brt.localScale = Vector3.one * (0.25f + 0.75f * open);
                brt.localEulerAngles = new Vector3(0f, 0f, -Mathf.Floor(now * 12f) * 0.35f % 360f);
                Color c = UiKit.Ochre; c.a = Mathf.Lerp(0.9f, 0.26f, Mathf.Clamp01((t - 0.3f) / 0.9f)); burst.color = c;
                if (sheet == null || !fresh) return true;
                // la carte entière joue l'action du héros une fois : le Chien aboie, le Poisson souffle sa grosse bulle
                float clock = Time.realtimeSinceStartup;
                sheet.Show(CardFlipbook.FrameAt(clock, clock >= real ? real : -1f, 0));
                if (!acted && clock >= real + CardFlipbook.HitTime) { acted = true; Sfx.Play(id == ArcanaContent.Poisson ? "splash" : "morsure"); }
                return true;
            });
            if (fresh) { Confetti(); SteamHeroCheck(); }

            Image rib = Img(_phase, "ruban_titre", "Ruban"); rib.raycastTarget = false; rib.color = UiKit.Ochre;
            Place(rib.rectTransform, UnX, 252, 640, 78);
            TextMeshProUGUI head = Txt(rib.rectTransform, "NOUVEAU HÉROS", 34, UiKit.Ink, true, TextAlignmentOptions.Center, 8);
            Local(head.rectTransform, 0, -2, 500, 56); head.enableAutoSizing = true; head.fontSizeMin = 18; head.fontSizeMax = 34;
            string name = HeroName(id);
            TextMeshProUGUI n = Gothic(Txt(_phase, "", 124, UiKit.Cream, false, TextAlignmentOptions.Center), name);
            n.textWrappingMode = TextWrappingModes.NoWrap; n.enableAutoSizing = true; n.fontSizeMin = 60; n.fontSizeMax = 124;
            Place(n.rectTransform, UnX, 378, 780, 150);
            Image line = Img(_phase, "__aucun", "Trait"); line.sprite = null; line.color = UiKit.Ochre; line.raycastTarget = false;
            Place(line.rectTransform, UnX, 470, 400, 6);
            // d'où il vient, puis ce qu'il sait faire : deux boîtes, elles ne peuvent pas se toucher
            TextMeshProUGUI story = Txt(_phase, UnlockStory(id), 32, UiKit.Cream, false, TextAlignmentOptions.Center);
            story.fontStyle = FontStyles.Italic;
            Place(story.rectTransform, UnX, 556, 800, 138);
            TextMeshProUGUI pitch = Txt(_phase, UnlockPitch(id), 32, UiKit.Cream, false, TextAlignmentOptions.Center);
            Place(pitch.rectTransform, UnX, 706, 800, 138);
            foreach (TextMeshProUGUI t in new[] { story, pitch }) { t.textWrappingMode = TextWrappingModes.NoWrap; t.lineSpacing = 6f; t.enableAutoSizing = true; t.fontSizeMin = 19; t.fontSizeMax = 32; }
            TextMeshProUGUI play = Txt(_phase, "Tu peux le jouer dès la prochaine partie.", 29, UiKit.Ochre, true, TextAlignmentOptions.Center);
            Place(play.rectTransform, UnX, 812, 800, 42); play.enableAutoSizing = true; play.fontSizeMin = 19; play.fontSizeMax = 29;
            Button go = KitButton(_phase, "bouton_jaune", "CONTINUER", UnX, 908, 320, 80, 31, UiKit.Ink, CloseUnlock);
            DebugTarget("unlock:continuer", go.targetGraphic);
            if (!fresh) return;
            int i = 0;
            foreach (RectTransform rt in new[] { rib.rectTransform, n.rectTransform, line.rectTransform, story.rectTransform, pitch.rectTransform, play.rectTransform }) TileDrop.Add(rt, 0.12f + 0.13f * i++);
            TileDrop.Add((RectTransform)go.transform, 0.12f + 0.13f * i, true);
        }
    }
}
