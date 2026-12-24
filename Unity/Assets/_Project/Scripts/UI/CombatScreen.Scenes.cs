using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Chaque événement dans son lieu (demande de Loïc, 10 décembre : « je veux que chaque event, comme pour les backroom, soit mieux travaillé »).
    /// Le livre laisse la place à tout l'écran : un décor dessiné (Resources/Decors/scene_&lt;id&gt;), des pièces qui bougent et font du bruit,
    /// et, pour les votes à réponses, les choses à choisir posées dans le lieu, en pleine lumière (les plateaux de la Balance, le carnet de l'Île…).
    /// Les réponses se lisent sur une colonne de papier, à mi-hauteur, dans la moitié vide du décor : une plaque par réponse, son nom et ce qu'elle
    /// fait. Survoler l'une éclaire l'autre, et les deux se cliquent. (Loïc, 22 décembre : « mettre les choix des events au milieu de l'écran, pas
    /// en bas en petit » ; puis, le 23, devant de grandes cartes au centre : « dommage, on ne voit plus les décors ».) Quand une réponse désigne un
    /// joueur, c'est la carte de son héros, et le signe du héros est posé sur sa chose dans le lieu.
    ///
    /// Tout ce qui est propre à un lieu est écrit par l'outil Docs/maquette-vfx/scenes.js dans Resources/Scenes/scene_&lt;id&gt;.json :
    /// où sont les choses, leurs images, leurs horloges et leurs bruits. Ajouter un lieu ne demande donc pas de toucher à ce fichier.
    ///   - layout « objets » : les choses sont dans le lieu (ScenePiece), les réponses dans la colonne (ChoicePlate, ChoiceHeroes) ;
    ///   - layout « heros » : les votes où l'on désigne un joueur. Les cartes des joueurs entrent dans le lieu (VoteCards).
    ///     Le titre, le récit, la règle et le compte des bulletins se lisent sur l'enseigne du haut (x 500 à 1420, y 72 à 336).
    ///   - decorInfo : le même lieu avec la feuille à droite, pour le compte rendu d'un lieu de la carte (CombatScreen.MapScenes.cs).
    /// Sans le fichier du lieu, l'écran du livre d'avant reste.
    /// </summary>
    public sealed partial class CombatScreen
    {
        [Serializable]
        public sealed class SceneObjet
        {
            public int option;          // l'index de la réponse ; -9 : le bulletin en plus du possédé (Le Champ)
            public string sprite = "";
            public float x, y, w, h;    // centre et taille, en pixels de l'écran 1920 × 1080
            public float bob, bobT = 3f, phase;
            public string son = "";     // le bruit au survol
        }

        [Serializable]
        public sealed class SceneCalque
        {
            public string[] frames = new string[0];   // une image par étape ; "" : rien à l'écran
            public float[] durees = new float[0];      // la durée de chaque étape, en secondes (une boucle)
            public string[] sons = new string[0];      // le bruit qui part au début de l'étape ("" : rien)
            public float volume = 0.4f;
            public float x, y, w, h;
            public float px = 0.5f, py = 0.5f;          // le point fixe de la rotation (0 à 1, y vers le bas)
            public float rot, rotT = 4f, bob, bobT = 3f, bx, alphaMin = 1f, alphaT = 3f, phase;
            public bool devant;                          // par-dessus les réponses
        }

        [Serializable]
        public sealed class SceneSpec
        {
            public string id = "", layout = "objets", decor = "", decorInfo = "";
            /// <summary>Le décor d'un compte rendu : celui qui a la feuille à droite.</summary>
            public string Info => string.IsNullOrEmpty(decorInfo) ? decor : decorInfo;
            public float colonne = 1250f;   // le milieu de la colonne des réponses : dans la moitié du décor laissée vide
            public SceneObjet[] objets = new SceneObjet[0];
            public SceneCalque[] calques = new SceneCalque[0];
        }

        private static readonly Dictionary<string, SceneSpec> _scenes = new Dictionary<string, SceneSpec>();

        /// <summary>Pour les tests : vrai quand l'événement à l'écran est dessiné dans son lieu, et combien de réponses y sont cliquables.</summary>
        public bool DebugSceneOn { get; private set; }
        public int DebugSceneObjets { get; private set; }
        public string DebugSceneId { get; private set; } = "";

        /// <summary>Ce que le clic d'une réponse envoie : le vote d'un événement, ou celui d'un lieu de la carte (le Christ cosmique, CombatScreen.Christ.cs).</summary>
        private FK _sceneClick = FK.VoteEvent;

        /// <summary>La description du lieu d'un événement (Resources/Scenes/scene_&lt;id&gt;.json), ou null.</summary>
        public static SceneSpec SceneOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_scenes.TryGetValue(id, out SceneSpec s)) return s;
            s = null;
            TextAsset ta = Resources.Load<TextAsset>("Scenes/scene_" + id);
            if (ta != null)
            {
                try { s = JsonUtility.FromJson<SceneSpec>(ta.text); }
                catch (Exception ex) { Debug.LogWarning("[SCENE] " + id + " : " + ex.Message); s = null; }
            }
            _scenes[id] = s;
            return s;
        }

        /// <summary>L'étape d'un calque à l'instant t (boucle sur la somme des durées) ; -1 s'il n'a qu'une image fixe.</summary>
        public static int SceneStep(SceneCalque c, float t)
        {
            if (c.durees == null || c.durees.Length == 0 || c.frames.Length <= 1) return 0;
            float total = 0f;
            foreach (float d in c.durees) total += Mathf.Max(0.01f, d);
            float u = ((t + c.phase) % total + total) % total;
            for (int k = 0; k < c.durees.Length; k++) { u -= Mathf.Max(0.01f, c.durees[k]); if (u < 0f) return Mathf.Min(k, c.frames.Length - 1); }
            return c.frames.Length - 1;
        }

        /// <summary>Le décor et ses pièces qui bougent. devant : faux pour les calques sous les réponses, vrai pour ceux du dessus.</summary>
        private void SceneLayers(SceneSpec s, bool devant)
        {
            foreach (SceneCalque c in s.calques)
            {
                if (c.devant != devant || c.frames == null || c.frames.Length == 0) continue;
                SceneCalque cc = c;
                RectTransform holder = UiKit.Rect("Calque " + (c.frames[0] ?? ""), _phase);
                Place(holder, c.x, c.y, c.w, c.h);
                // le point fixe : on garde le même cadre à l'écran
                holder.pivot = new Vector2(c.px, 1f - c.py);
                holder.anchoredPosition += new Vector2((c.px - 0.5f) * c.w, -(c.py - 0.5f) * c.h);
                Vector2 basePos = holder.anchoredPosition;
                var imgs = new Image[c.frames.Length];
                for (int k = 0; k < c.frames.Length; k++)
                {
                    if (string.IsNullOrEmpty(c.frames[k])) continue;
                    // la même image sur deux étapes : une seule Image
                    int same = Array.IndexOf(c.frames, c.frames[k]);
                    if (same < k) { imgs[k] = imgs[same]; continue; }
                    Image im = Img(holder, c.frames[k], c.frames[k]);
                    im.raycastTarget = false;
                    UiKit.Stretch(im.rectTransform);
                    if (im.sprite == null) im.color = new Color(1f, 1f, 1f, 0f);
                    imgs[k] = im;
                }
                int last = -1;
                Action<float, bool> pose = (now, sound) =>
                {
                    if (holder == null) return;
                    int step = SceneStep(cc, now);
                    for (int k = 0; k < imgs.Length; k++) if (imgs[k] != null) imgs[k].enabled = false;
                    if (imgs[step] != null) imgs[step].enabled = true;
                    float a = 1f;
                    if (cc.alphaMin < 1f && cc.alphaT > 0f) a = Mathf.Lerp(cc.alphaMin, 1f, 0.5f + 0.5f * Mathf.Sin((now + cc.phase) * Mathf.PI * 2f / cc.alphaT));
                    if (imgs[step] != null && imgs[step].sprite != null) imgs[step].color = new Color(1f, 1f, 1f, a);
                    float rot = cc.rot != 0f && cc.rotT > 0f ? cc.rot * Mathf.Sin((now + cc.phase) * Mathf.PI * 2f / cc.rotT) : 0f;
                    holder.localEulerAngles = new Vector3(0f, 0f, -rot);
                    float w = cc.bobT > 0f ? Mathf.Sin((now + cc.phase) * Mathf.PI * 2f / cc.bobT) : 0f;
                    holder.anchoredPosition = basePos + new Vector2(cc.bx * w, -cc.bob * w);
                    if (sound && step != last && cc.sons != null && step < cc.sons.Length && !string.IsNullOrEmpty(cc.sons[step]))
                        Sfx.Varied(cc.sons[step], cc.volume, 0.05f);
                    last = step;
                };
                pose(Now, false);
                _mapAnim.Add((now, st) => pose(now, true));
            }
        }

        /// <summary>Un événement à réponses, dessiné dans son lieu (layout « objets »). Faux s'il n'a pas de lieu : le livre reste.</summary>
        private bool DrawScene(F.FlowView f, F.EventV e)
        {
            DebugSceneOn = false; DebugSceneObjets = 0; DebugSceneId = "";
            if (e == null || e.stage != 0) return false;
            SceneSpec s = SceneOf(e.id);
            if (s == null || s.layout != "objets") return false;
            if (!SceneBack(_phase, s.decor)) return false;
            DebugSceneOn = true; DebugSceneId = e.id;
            bool voted = e.myVote != -2;
            bool open = e.mode == 0 || e.mode == 2;
            // les réponses, dans l'ordre ; celle du possédé ferme la colonne
            var shown = s.objets.Where(so => so.option == -9 ? e.canExtra && !e.extraCast : e.options.Any(x => x.index == so.option))
                                .OrderBy(so => so.option == -9 ? int.MaxValue : so.option).Select(so => new Choice { so = so, extra = so.option == -9, o = e.options.FirstOrDefault(x => x.index == so.option) }).ToList();
            foreach (Choice c in shown)
            {
                c.mine = !c.extra && voted && e.myVote == c.so.option;
                c.can = (!voted || (_sceneRevote && !c.extra)) && (c.extra || c.o.allowed);   // dans un lieu de la carte, on change d'avis tant que tous n'ont pas voté
                c.dim = (voted && !c.mine) || (!c.extra && !c.o.allowed);
                if (_sceneHero != null && _sceneHero.TryGetValue(c.so.option, out string cls) && FlipNamed(cls) != null) c.hero = cls;
            }
            SceneLayers(s, false);
            foreach (Choice c in shown) ScenePiece(c);
            SceneLayers(s, true);
            SceneColumn(f, e, s, shown, voted, open);
            return true;
        }

        // ------------------------------------------------------------------ les choix : la chose dans le lieu, sa plaque dans la colonne

        /// <summary>Une réponse à l'écran.</summary>
        private sealed class Choice
        {
            public SceneObjet so; public F.OptionV o; public bool extra, mine, can, dim; public string hero = "";
            public RectTransform piece, plate; public Vector2 pieceAt, plateAt; public Image halo;
        }

        // Les mêmes mesures que la maquette (Docs/maquette-vfx/scenekit.js, COL) : changer les deux ensemble.
        private const float ColW = 580f, ColTop = 74f, ColBottom = 1010f, TitleH = 76f, PlateH = 140f, LowPlateH = 104f, PlateGap = 16f, ColAir = 24f,
            VocalH = 75f, SpoilH = 38f, HeroesH = 344f, HeroesTop = 86f, HeroW = 128f, HeroH = 200f, HeroGap = 12f, PaperEdge = 16f, PlateBand = 130f;
        private static readonly float[] StoryH = { 56f, 56f, 92f }, RuleH = { 58f, 96f, 126f, 162f, 188f };
        private static readonly string[] PlateTints = { "bleu", "rouge", "vert", "ocre" }, LowTints = { "bleu", "ocre" }, PlateNumbers = { "I", "II", "III", "IV", "V", "VI" };
        private static readonly Color SceneSoft = UiKit.Hex(0x4a4038), SceneGold = UiKit.Hex(0xe8c25a), SceneEffectInk = UiKit.Hex(0x2f2822), SceneRust = UiKit.Hex(0x8a3a2a);

        /// <summary>Le haut de chaque morceau de la colonne, centrée dans l'écran.</summary>
        public struct ColumnPlan { public float title, story, choices, rule, vocal, spoil, bottom, plateH; }

        /// <summary>La colonne, de haut en bas : titre, récit, réponses, règle, vocal, bouton du possédé. storyH et ruleH : la hauteur de leurs papiers.</summary>
        public static ColumnPlan PlanColumn(int plates, bool heroes, float storyH, float ruleH, bool vocal, bool spoil)
        {
            var c = new ColumnPlan { plateH = heroes && plates > 0 ? LowPlateH : PlateH };
            float choices = plates * c.plateH + (heroes ? HeroesH : 0f) + (plates + (heroes ? 1 : 0) - 1) * PlateGap;
            float total = TitleH + storyH + ColAir + choices + ColAir + ruleH + (vocal ? 14f + VocalH : 0f) + (spoil ? 12f + SpoilH : 0f);
            float air = ColAir - Mathf.Clamp((total - (ColBottom - ColTop)) * 0.5f, 0f, 16f); // une colonne très pleine se resserre au lieu de descendre
            total -= (ColAir - air) * 2f;
            float y = ColTop + Mathf.Max(0f, (ColBottom - ColTop - total) * 0.5f);
            c.title = y; y += TitleH;
            c.story = y; y += storyH + air;
            c.choices = y; y += choices + air;
            c.rule = y; y += ruleH;
            if (vocal) { c.vocal = y + 14f; y += 14f + VocalH; }
            if (spoil) { c.spoil = y + 12f; y += 12f + SpoilH; }
            c.bottom = y;
            return c;
        }

        /// <summary>Le héros d'une réponse qui désigne un joueur (le fardeau du Péage, le bras, la couronne).</summary>
        private Dictionary<int, string> _sceneHero;
        /// <summary>Ce qui attend le joueur désigné : écrit une seule fois, au-dessus des cartes des héros.</summary>
        private string _sceneGroupTitle = "", _sceneGroupText = "";

        /// <summary>Un texte dans l'écriture des cartes : gothique pour un nom, médiévale lisible pour une phrase.</summary>
        private TextMeshProUGUI SceneText(Transform parent, string s, float size, float min, Color c, bool title, bool wrap)
        {
            LoadCardFonts();
            TMP_FontAsset font = title ? _cardTitleFont : _cardTextFont;
            TextMeshProUGUI t = Txt(parent, s, size, c, title && font == null, TextAlignmentOptions.Center);
            if (font != null) t.font = font;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.enableAutoSizing = true; t.fontSizeMin = min; t.fontSizeMax = size;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Combien de lignes prend un texte de la colonne à sa taille normale.</summary>
        private static int LinesOf(TextMeshProUGUI t, string s, float size, float w)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            t.enableAutoSizing = false; t.fontSize = size;
            float one = Mathf.Max(1f, t.GetPreferredValues("Ag", 4000f, 0f).y), all = t.GetPreferredValues(s, w, 0f).y;
            t.enableAutoSizing = true;
            return Mathf.Max(1, Mathf.RoundToInt(all / one));
        }

        /// <summary>Un papier de la colonne, posé par son milieu et son haut ; son image déborde de l'ombre.</summary>
        private Image Paper(Transform parent, string sprite, string name, float cx, float top, float w, float h, Color plain)
        {
            Image im = Img(parent, sprite, name);
            Place(im.rectTransform, cx, top + h * 0.5f, w + PaperEdge * 2f, h + PaperEdge * 2f);
            im.raycastTarget = false;
            if (im.sprite == null) im.color = plain;
            return im;
        }

        /// <summary>La colonne : le titre sur son ruban, le récit, les réponses, la règle et les bulletins, le ruban du vocal.</summary>
        private void SceneColumn(F.FlowView f, F.EventV e, SceneSpec s, List<Choice> shown, bool voted, bool open)
        {
            float cx = s.colonne > 0f ? s.colonne : 1250f, left = cx - ColW * 0.5f;
            Color plain = UiKit.Hex(0xf1ead7);
            List<Choice> heroes = shown.Where(c => c.hero.Length > 0).ToList();
            string story = KeepTogether(e.text ?? ""), rule = KeepTogether(ShortRule(e.rules, e.options.Select(o => o.text)));
            bool ribbon = e.silence || e.vocal;

            RectTransform papers = UiKit.Rect("Colonne", _phase); UiKit.Stretch(papers);
            TextMeshProUGUI st = SceneText(papers, story, 23f, 16f, SceneSoft, false, true), ru = SceneText(papers, rule, 23f, 15f, UiKit.Ink, false, true);
            int storyLines = Mathf.Clamp(LinesOf(st, story, 23f, ColW - 110f), 1, 2), ruleLines = Mathf.Clamp(LinesOf(ru, rule, 23f, ColW - 56f), 0, 4);
            float storyH = StoryH[storyLines], ruleH = RuleH[ruleLines];
            ColumnPlan at = PlanColumn(shown.Count - heroes.Count, heroes.Count > 0, storyH, ruleH, ribbon, e.canSpoil);

            // le récit, glissé sous le ruban du titre
            if (story.Length > 0) Paper(papers, "scene_billet_recit_" + storyLines, "Récit", cx, at.story - 20f, ColW - 60f, storyH + 20f, plain);
            Place(st.rectTransform, cx, at.story + storyH * 0.5f - 6f, ColW - 110f, storyH - 12f); // l'écriture des cartes tombe 7 px sous son milieu : la 2e ligne touchait le cadre (24 décembre)
            st.transform.SetAsLastSibling();
            Image rib = Img(papers, "ruban_titre", "Ruban");
            rib.raycastTarget = false; rib.color = UiKit.Hex(0xe8573f);
            Place(rib.rectTransform, cx, at.title + TitleH * 0.5f, ColW + 20f, TitleH + 6f);
            TextMeshProUGUI title = SceneText(rib.rectTransform, Proper(e.title), 46f, 24f, UiKit.Cream, true, false);
            Local(title.rectTransform, 0f, -1f, ColW - 90f, 60f);

            // les réponses : les plaques et, à leur place dans l'ordre, le groupe des héros
            float y = at.choices; int number = 0; bool grouped = false;
            foreach (Choice c in shown)
            {
                if (c.hero.Length > 0)
                {
                    if (grouped) continue;
                    grouped = true;
                    ChoiceHeroes(f, e, heroes, cx, y, open);
                    y += HeroesH + PlateGap;
                    continue;
                }
                ChoicePlate(f, e, c, number, cx, y, at.plateH, open);
                if (!c.extra) number++;
                y += at.plateH + PlateGap;
            }

            // la règle, comment on vote, les bulletins
            Paper(papers, "scene_billet_regle_" + ruleLines, "Règle", cx, at.rule, ColW, ruleH, plain);
            Place(ru.rectTransform, cx, at.rule + 12f + (ruleH - 58f) * 0.5f, ColW - 56f, Mathf.Max(20f, ruleH - 50f));
            ru.transform.SetAsLastSibling();
            string foot = voted ? (_sceneRevote ? "C'est noté. Tu peux changer d'avis tant que tous n'ont pas voté." : "C'est noté. On attend les autres.")
                : open ? "À patte levée : tout le monde verra ton choix."
                : e.mode == 3 ? "Vote secret : il faut que tout le monde soit d'accord." : "Vote secret : personne ne verra ton choix.";
            float footY = at.rule + ruleH - 29f, ballots = f.playerCount * 30f;
            TextMeshProUGUI ft = SceneText(papers, foot, 19f, 12f, SceneRust, false, false);
            ft.alignment = TextAlignmentOptions.MidlineLeft;
            PlaceTL(ft.rectTransform, left + 26f, footY - 14f, ColW - 26f - 24f - ballots - 12f, 28f);
            for (int i = 0; i < f.playerCount; i++)
            {
                Image b = Img(papers, "bulletin_petit_pose", "Bulletin");
                b.raycastTarget = false;
                b.color = new Color(1f, 1f, 1f, i < e.votedCount ? 1f : 0.3f);
                Place(b.rectTransform, left + ColW - 24f - ballots + (i + 0.5f) * 30f, footY, 26f, 19f);
            }
            DebugSilenceRibbon = e.silence;
            if (ribbon) VocalRibbon(_phase, e.id + "|" + e.title, e.discussSeconds, cx, at.vocal + VocalH * 0.5f, e.silence ? "MICROS COUPÉS" : "VOCAL OUVERT");
            SpoilButton(_phase, e, cx, at.spoil + SpoilH * 0.5f);
        }

        /// <summary>La plaque d'une réponse : son numéro sur un soleil, son nom en gros, ce qu'elle fait. Toute la plaque se clique.</summary>
        private void ChoicePlate(F.FlowView f, F.EventV e, Choice c, int number, float cx, float top, float h, bool open)
        {
            int idx = c.so.option;
            bool low = h < PlateH;
            RectTransform holder = UiKit.Rect("Réponse " + idx, _phase);
            Place(holder, cx, top + h * 0.5f, ColW, h);
            if (c.mine) ChoiceEdge(holder, 0f, 0f, ColW, h, 7f);
            string tint = c.extra ? "nuit" : low ? LowTints[number % LowTints.Length] : PlateTints[number % PlateTints.Length];
            Image plate = Img(holder, "scene_plaque_" + (low ? "basse_" : "") + tint, "Plaque " + idx);
            Local(plate.rectTransform, 0f, 0f, ColW + PaperEdge * 2f, h + PaperEdge * 2f);
            Color tone = c.dim ? new Color(0.72f, 0.7f, 0.72f, 1f) : Color.white;
            plate.color = plate.sprite != null ? tone : c.extra ? UiKit.Hex(0x241d30) : UiKit.Hex(0xf1ead7) * tone;

            Color ink = c.extra ? UiKit.Cream : UiKit.Ink, soft = c.extra ? UiKit.Cream : SceneEffectInk;
            if (c.dim) { ink.a = 0.75f; soft.a = 0.75f; }
            TextMeshProUGUI n = Txt(holder, c.extra ? "+1" : PlateNumbers[Mathf.Min(number, PlateNumbers.Length - 1)], 28, UiKit.Ink, true, TextAlignmentOptions.Center);
            n.raycastTarget = false;
            Local(n.rectTransform, 64f - ColW * 0.5f, 1f, 60f, 44f);
            string label = c.extra ? ExtraTitle(e) : c.o.label, effect = c.extra ? ExtraEffect(e) : (c.o.text ?? "");
            bool alone = effect.Length == 0 || label.ToLowerInvariant().Contains(effect.ToLowerInvariant());
            float tw = ColW - PlateBand - 12f - 34f, tx = PlateBand + (ColW - PlateBand - 12f) * 0.5f - ColW * 0.5f;
            TextMeshProUGUI tl = SceneText(holder, label, 36f, 20f, ink, true, false);
            Local(tl.rectTransform, tx, alone ? 0f : (low ? 34f : 38f) - h * 0.5f, tw, 46f);
            if (!alone)
            {
                TextMeshProUGUI te = SceneText(holder, KeepTogether(char.ToUpperInvariant(effect[0]) + effect.Substring(1)), 23f, 14f, soft, false, true);
                Local(te.rectTransform, tx, (low ? 70f : 87f) - h * 0.5f, tw, low ? 40f : 70f); // un peu au-dessus du milieu : l'écriture des cartes tombe bas, la 2e ligne frôlait le cadre (24 décembre)
            }
            if (open && !c.extra) ChoiceVoices(f, e, idx, holder, ColW * 0.5f - 34f, -h * 0.5f + 2f, 44f, false);
            if (c.mine) ChoiceStamp(holder, ColW * 0.5f - 96f, h * 0.5f + 2f, 168f);
            c.plate = holder; c.plateAt = holder.anchoredPosition;
            if (c.can) ChoiceClick(c, plate);
            if (c.extra) { DebugTarget("event:extra", plate); return; }
            DebugTarget("event:" + idx, plate);
            DebugSceneObjets++;
        }

        /// <summary>Les réponses qui désignent un joueur : une seule plaque, ce qui l'attend en haut, puis la carte animée et le nom de chaque héros.</summary>
        private void ChoiceHeroes(F.FlowView f, F.EventV e, List<Choice> heroes, float cx, float top, bool open)
        {
            Paper(_phase, "scene_plaque_heros", "Plaque des héros", cx, top, ColW, HeroesH, UiKit.Hex(0xf1ead7));
            TextMeshProUGUI t = SceneText(_phase, _sceneGroupTitle, 32f, 18f, UiKit.Ink, true, false);
            Place(t.rectTransform, cx, top + 36f, ColW - 60f, 42f);
            TextMeshProUGUI s = SceneText(_phase, _sceneGroupText, 21f, 14f, SceneRust, false, false);
            Place(s.rectTransform, cx, top + 66f, ColW - 50f, 28f);
            for (int k = 0; k < heroes.Count; k++)
            {
                Choice c = heroes[k];
                int idx = c.so.option;
                RectTransform holder = UiKit.Rect("Réponse " + idx, _phase);
                Place(holder, cx + (k - (heroes.Count - 1) * 0.5f) * (HeroW + HeroGap), top + HeroesTop + HeroH * 0.5f, HeroW, HeroH);
                if (c.mine) ChoiceEdge(holder, 0f, 0f, HeroW, HeroH, 5f);
                RectTransform card = BigCard(holder, FlipNamed(c.hero), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, HeroW * 0.5f, HeroH * 0.5f, HeroW, HeroH, 0f);
                if (c.dim) card.gameObject.AddComponent<CanvasGroup>().alpha = 0.55f;
                TextMeshProUGUI name = SceneText(holder, c.o.label, 22f, 11f, c.mine ? SceneRust : UiKit.Ink, false, false);
                Local(name.rectTransform, 0f, HeroH * 0.5f + 24f, HeroW + 6f, 28f);
                Image hit = Img(holder, "__aucun", "Clic " + idx); hit.sprite = null; hit.color = new Color(1f, 1f, 1f, 0.004f);
                hit.canvasRenderer.cullTransparentMesh = false;
                Local(hit.rectTransform, 0f, 0f, HeroW, HeroH);
                if (open) ChoiceVoices(f, e, idx, holder, 0f, -HeroH * 0.5f + 2f, 34f, true);
                if (c.mine) ChoiceStamp(holder, 0f, HeroH * 0.5f - 12f, 122f);
                c.plate = holder; c.plateAt = holder.anchoredPosition;
                if (c.can) ChoiceClick(c, hit);
                DebugTarget("event:" + idx, hit);
                DebugSceneObjets++;
            }
        }

        /// <summary>Survoler la plaque ou la chose soulève et éclaire les deux ; cliquer l'une ou l'autre répond.</summary>
        private void ChoiceClick(Choice c, Image hit)
        {
            int idx = c.so.option;
            FK kind = _sceneClick;   // lu ici : le champ revient à VoteEvent une fois le lieu dessiné
            int send = _sceneSend != null && _sceneSend.TryGetValue(idx, out int real) ? real : idx;   // la case 9 du Bras droit = « Refuser »
            hit.raycastTarget = true;
            MakeClickable(hit, c.extra ? (Action)(() => PlayFlow(FK.ExtraBallot)) : () => PlayFlow(kind, send));
            var trig = hit.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            void On(UnityEngine.EventSystems.EventTriggerType type, bool over)
            {
                var en = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = type };
                en.callback.AddListener(_ => ChoiceOver(c, over));
                trig.triggers.Add(en);
            }
            On(UnityEngine.EventSystems.EventTriggerType.PointerEnter, true);
            On(UnityEngine.EventSystems.EventTriggerType.PointerExit, false);
        }

        private void ChoiceOver(Choice c, bool over)
        {
            if (c.plate != null) c.plate.anchoredPosition = c.plateAt + new Vector2(0f, over ? 5f : 0f);
            if (c.piece != null) c.piece.anchoredPosition = c.pieceAt + new Vector2(0f, over ? 8f : 0f);
            if (c.halo != null) c.halo.enabled = c.halo.sprite != null && (over || c.mine);
            if (over && !string.IsNullOrEmpty(c.so.son)) Sfx.Varied(c.so.son, 0.35f, 0.06f);
        }

        /// <summary>Le liseré d'or autour de la réponse que j'ai choisie.</summary>
        private void ChoiceEdge(RectTransform holder, float x, float y, float w, float h, float edge)
        {
            Image im = Img(holder, "__aucun", "Liseré du choix"); im.sprite = null; im.color = SceneGold; im.raycastTarget = false;
            Local(im.rectTransform, x, y, w + edge * 2f, h + edge * 2f);
        }

        private void ChoiceStamp(RectTransform holder, float x, float y, float w)
        {
            Image stamp = Img(holder, "__aucun", "Ton choix"); stamp.sprite = null; stamp.color = UiKit.Red; stamp.raycastTarget = false;
            Local(stamp.rectTransform, x, y, w, w * 0.22f);
            stamp.rectTransform.localEulerAngles = new Vector3(0f, 0f, 3f);
            TextMeshProUGUI st = Txt(stamp.rectTransform, "TON CHOIX", Mathf.RoundToInt(w * 0.118f), UiKit.Cream, true, TextAlignmentOptions.Center, 3);
            st.raycastTarget = false;
            UiKit.Stretch(st.rectTransform);
        }

        /// <summary>À patte levée : les signes de ceux qui ont choisi cette réponse, à cheval sur son bord du haut (centrés, ou serrés à droite).</summary>
        private void ChoiceVoices(F.FlowView f, F.EventV e, int idx, RectTransform holder, float x, float y, float size, bool centred)
        {
            List<string> vs = e.ballots.Where(b => b.option == idx).Select(b => ClassOf(f, b.player)).Where(c => c.Length > 0).ToList();
            for (int q = 0; q < vs.Count; q++)
            {
                Image sg = Img(holder, "signe_" + vs[q], "Voix");
                sg.raycastTarget = false;
                Local(sg.rectTransform, x + (centred ? q - (vs.Count - 1) * 0.5f : q - (vs.Count - 1)) * (size + 2f), y, size, size);
            }
        }

        // les phrases qui disent seulement comment on vote : la ligne du bas le dit déjà
        private static readonly string[] HowToVote = { "En secret.", "À patte levée.", "Vote secret.", "Vote à patte levée.", "Vote à patte levée, pour toute la table.", "Chacun choisit pour soi, en secret." };

        /// <summary>La règle sans la phrase qui dit comment on vote, ni celles déjà écrites mot pour mot sur une plaque. Vide : tout est déjà dit.</summary>
        public static string ShortRule(string rules, IEnumerable<string> said = null)
        {
            string s = (rules ?? "").Trim();
            foreach (string how in HowToVote) if (s.StartsWith(how, StringComparison.Ordinal)) s = s.Substring(how.Length).Trim();
            if (said == null || s.Length == 0) return s;
            var known = new HashSet<string>(said.Where(x => x != null).Select(x => x.Trim()), StringComparer.OrdinalIgnoreCase);
            return string.Join(" ", System.Text.RegularExpressions.Regex.Split(s, "(?<=[.!])\\s+(?=[A-ZÀÂÇÉÈÊÎÔŒ])").Where(x => !known.Contains(x.Trim())));
        }

        /// <summary>La chose d'une réponse, à sa place dans le lieu : elle se balance à son rythme, s'éclaire au survol et se clique comme sa plaque.</summary>
        private void ScenePiece(Choice c)
        {
            SceneObjet so = c.so;
            RectTransform holder = UiKit.Rect("Chose " + so.option, _phase);
            Place(holder, so.x, so.y, so.w, so.h);
            c.piece = holder; c.pieceAt = holder.anchoredPosition;
            c.halo = Img(holder, "scene_halo_or", "Lueur " + so.option);
            c.halo.raycastTarget = false;
            Local(c.halo.rectTransform, 0f, 0f, so.w * 1.5f, so.h * 1.5f);
            c.halo.enabled = c.halo.sprite != null && c.mine;
            Image im = Img(holder, so.sprite, "Pièce " + so.option);
            UiKit.Stretch(im.rectTransform);
            if (im.sprite == null) im.color = new Color(1f, 1f, 1f, 0.004f);
            else im.color = new Color(1f, 1f, 1f, c.dim ? 0.55f : 1f);
            im.raycastTarget = false;
            if (c.hero.Length > 0)
            {
                Image sg = Img(im.rectTransform, "signe_" + c.hero, "Signe de " + c.hero);
                sg.raycastTarget = false;
                if (sg.sprite == null) sg.enabled = false;
                Local(sg.rectTransform, 0f, 0f, 54f, 54f);
            }
            if (c.can) ChoiceClick(c, im);
            DebugTarget("chose:" + so.option, im);
            if (so.bob == 0f) return;
            RectTransform irt = im.rectTransform;
            _mapAnim.Add((now, st) => { if (irt != null) irt.anchoredPosition = new Vector2(0f, -so.bob * Mathf.Sin((now + so.phase) * Mathf.PI * 2f / Mathf.Max(0.1f, so.bobT))); });
        }

        /// <summary>Une chose du lieu, posée sans clic. bob : elle se balance à son rythme.</summary>
        private void ScenePiece(Transform parent, SceneObjet so, bool bob)
        {
            RectTransform holder = UiKit.Rect("Pièce " + so.option, parent);
            Place(holder, so.x, so.y, so.w, so.h);
            Image im = Img(holder, so.sprite, "Pièce " + so.option);
            UiKit.Stretch(im.rectTransform);
            im.raycastTarget = false;
            if (im.sprite == null) { im.enabled = false; return; }
            if (!bob || so.bob == 0f) return;
            RectTransform irt = im.rectTransform; SceneObjet sso = so;
            _mapAnim.Add((now, st) => { if (irt != null) irt.anchoredPosition = new Vector2(0f, -sso.bob * Mathf.Sin((now + sso.phase) * Mathf.PI * 2f / Mathf.Max(0.1f, sso.bobT))); });
        }

        // l'enseigne et le cartel de la ligne du bas, tels qu'ils sont peints dans le décor (scenekit.js, SIGNES)
        private static readonly Rect[] SceneSigns = { new Rect(502f, 75f, 916f, 259f), new Rect(862f, 941f, 596f, 44f) };

        /// <summary>L'enseigne et le cartel repassent par-dessus les pièces qui bougent : une feuille qui vole ne traverse pas la règle.</summary>
        private void SceneSignOver(string decor)
        {
            Texture2D t = DecorTex(decor);
            if (t == null) t = GreyboxArt.Extra("Decors/" + decor);
            if (t == null) return;
            foreach (Rect q in SceneSigns)
            {
                RectTransform rt = UiKit.Rect("Enseigne", _phase);
                var ri = rt.gameObject.AddComponent<RawImage>();
                ri.texture = t; ri.raycastTarget = false;
                ri.uvRect = new Rect(q.x / StageW, 1f - q.yMax / StageH, q.width / StageW, q.height / StageH);
                PlaceTL(rt, q.x, q.y, q.width, q.height);
            }
        }

        private static string ExtraTitle(F.EventV e)
        {
            string lab = e.extraLabel ?? "";
            int cut = lab.IndexOf(" : ", StringComparison.Ordinal);
            return cut > 0 ? lab.Substring(0, cut) : "Bulletin en plus";
        }

        private static string ExtraEffect(F.EventV e)
        {
            string lab = e.extraLabel ?? "";
            int cut = lab.IndexOf(" : ", StringComparison.Ordinal);
            return cut > 0 ? lab.Substring(cut + 3) : lab;
        }

        /// <summary>Le lieu d'un vote où l'on désigne un joueur (layout « heros ») : le décor et ses pièces qui bougent. Faux sans lieu.</summary>
        private bool DesignateScene(F.EventV e)
        {
            DebugSceneOn = false; DebugSceneObjets = 0; DebugSceneId = "";
            SceneSpec s = SceneOf(e != null ? e.id : null);
            if (s == null || s.layout != "heros") return false;
            if (!SceneBack(_phase, s.decor)) return false;
            DebugSceneOn = true; DebugSceneId = e.id;
            SceneLayers(s, false);
            SceneLayers(s, true);
            SceneSignOver(s.decor);
            return true;
        }
    }
}
