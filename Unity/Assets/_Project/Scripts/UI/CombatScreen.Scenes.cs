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
    /// et, pour les votes à réponses, une lame de tarot par réponse au milieu de l'écran, dans la même main que les cartes des héros : la chose
    /// à choisir (les plateaux de la Balance, le tronc de l'Offrande…) sur un soleil, son nom et ce qu'elle fait. Le lieu reste derrière, dans
    /// la pénombre. (Loïc, 22 décembre : « mettre les choix des events au milieu de l'écran », puis, devant la première version faite de
    /// morceaux de décor recadrés : « c'est vraiment pas beau ».) Quand une réponse désigne un joueur, c'est la carte de son héros.
    ///
    /// Tout ce qui est propre à un lieu est écrit par l'outil Docs/maquette-vfx/scenes.js dans Resources/Scenes/scene_&lt;id&gt;.json :
    /// où sont les choses, leurs images, leurs horloges et leurs bruits. Ajouter un lieu ne demande donc pas de toucher à ce fichier.
    ///   - layout « objets » : les réponses sont les cartes du milieu (ChoiceCard, ChoiceHero), le titre est sur un ruban ;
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
            public string carte = "";   // l'image posée sur sa carte de choix
            public float kx, ky, kw, kh, tourne;   // où : par rapport au centre du champ de couleur, et de combien elle est tournée (degrés)
            public string teinte = "bleu";         // la couleur de sa carte (Ui/scene_lame_<teinte>)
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
            public bool fiche;          // la colonne des PV des autres est à l'écran : sa feuille claire se pose sur la pénombre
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
        private void SceneLayers(SceneSpec s, bool devant, bool dusk = false)
        {
            Color tone = dusk ? SceneDusk : Color.white;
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
                    if (imgs[step] != null && imgs[step].sprite != null) imgs[step].color = new Color(tone.r, tone.g, tone.b, a);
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
            // le décor d'un vote est déjà peint dans la pénombre ; ses pièces qui bougent prennent la même. Les choses à choisir sont sur les cartes.
            SceneLayers(s, false, true);
            SceneLayers(s, true, true);
            if (s.fiche)
            {
                Image pv = Img(_phase, "scene_fiche_pv", "Feuille des PV");
                pv.raycastTarget = false;
                if (pv.sprite == null) pv.enabled = false;
                PlaceTL(pv.rectTransform, 0f, 0f, 540f, 320f);
            }
            // une carte par réponse, dans l'ordre des réponses ; celle du possédé ferme la rangée
            var shown = s.objets.Where(so => so.option == -9 ? e.canExtra && !e.extraCast : e.options.Any(x => x.index == so.option))
                                .OrderBy(so => so.option == -9 ? int.MaxValue : so.option).ToList();
            bool Hero(SceneObjet so) => _sceneHero != null && _sceneHero.TryGetValue(so.option, out string cls) && FlipNamed(cls) != null;
            int heroes = shown.Count(Hero), before = heroes > 0 ? shown.FindIndex(Hero) : shown.Count;
            List<ChoiceSlot> slots = ChoiceSlots(before, heroes, shown.Count - before - heroes);
            for (int k = 0; k < shown.Count; k++)
            {
                if (slots[k].hero) ChoiceHero(f, e, shown[k], slots[k], voted, open);
                else ChoiceCard(f, e, shown[k], slots[k], voted, open);
            }
            if (heroes > 0) ChoiceGroup(slots[before], slots[before + heroes - 1]);
            SceneWords(f, e, voted, open, heroes > 0);
            return true;
        }

        // ------------------------------------------------------------------ les cartes de choix
        // Les mêmes mesures que la maquette (Docs/maquette-vfx/scenekit.js, LAME et HEROS) : changer les deux ensemble.
        private const float LameW = 380f, LameH = 490f, LameY = 541f, LameGap = 44f, LameShadow = 18f;
        private const float FieldX = 20f, FieldY = 20f, FieldW = 340f, FieldH = 252f, NameY = 314f, EffectTop = 364f, EffectBottom = 470f, WordsW = 312f;
        /// <summary>La pénombre des pièces qui bougent (PENOMBRE dans scenekit.js).</summary>
        private static readonly Color SceneDusk = new Color(0.45f, 0.44f, 0.47f, 1f);
        private static readonly Color SceneSoft = UiKit.Hex(0xd9cdb4), SceneGold = UiKit.Hex(0xe8c25a), SceneEffectInk = UiKit.Hex(0x2f2822);

        /// <summary>Une place dans la rangée : son centre, sa taille à l'écran, et l'échelle d'une carte de choix.</summary>
        public struct ChoiceSlot { public float x, y, w, h, zoom; public bool hero; }

        /// <summary>
        /// La rangée du milieu de l'écran : des cartes de choix, puis (Péage, Sacre, Bras droit) le groupe des cartes des héros, puis le reste.
        /// Sans héros, les cartes gardent leur taille jusqu'à quatre et se serrent au-delà.
        /// </summary>
        public static List<ChoiceSlot> ChoiceSlots(int before, int heroes, int after)
        {
            var row = new List<ChoiceSlot>();
            int n = before + after;
            if (heroes <= 0)
            {
                float z = n > 0 ? Mathf.Min(1f, 1800f / (n * LameW + (n - 1) * LameGap)) : 1f;
                for (int k = 0; k < n; k++) row.Add(new ChoiceSlot { x = 960f + (k - (n - 1) * 0.5f) * (LameW + LameGap) * z, y = LameY, w = LameW * z, h = LameH * z, zoom = z });
                return row;
            }
            float hw = n > 0 ? 238f : 272f, hh = n > 0 ? 372f : 425f, hg = n > 0 ? 18f : 34f, zoom = 0.86f, cw = LameW * zoom, cg = 26f, apart = 70f;
            float Side(int c) => c > 0 ? c * cw + (c - 1) * cg + apart : 0f;
            float x = 960f - (Side(before) + heroes * hw + (heroes - 1) * hg + Side(after)) * 0.5f;
            for (int k = 0; k < before; k++) { row.Add(new ChoiceSlot { x = x + cw * 0.5f, y = LameY, w = cw, h = LameH * zoom, zoom = zoom }); x += cw + cg; }
            if (before > 0) x += apart - cg;
            for (int k = 0; k < heroes; k++) { row.Add(new ChoiceSlot { x = x + hw * 0.5f, y = LameY, w = hw, h = hh, zoom = 1f, hero = true }); x += hw + hg; }
            x += apart - hg;
            for (int k = 0; k < after; k++) { row.Add(new ChoiceSlot { x = x + cw * 0.5f, y = LameY, w = cw, h = LameH * zoom, zoom = zoom }); x += cw + cg; }
            return row;
        }

        /// <summary>Le héros d'une réponse qui désigne un joueur (le fardeau du Péage, le bras, la couronne) : sa carte prend la place de la carte de choix.</summary>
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

        /// <summary>Une réponse : la chose sur son soleil, le nom en gros, ce qu'elle fait. Toute la carte se clique.</summary>
        private void ChoiceCard(F.FlowView f, F.EventV e, SceneObjet so, ChoiceSlot slot, bool voted, bool open)
        {
            int idx = so.option;
            bool extra = idx == -9;
            F.OptionV o = extra ? null : e.options.First(x => x.index == idx);
            bool mine = !extra && voted && e.myVote == idx;
            bool can = ChoiceOpen(voted, extra, extra || o.allowed);
            bool dim = (voted && !mine) || (!extra && !o.allowed);
            RectTransform holder = UiKit.Rect("Réponse " + idx, _phase);
            Place(holder, slot.x, slot.y, LameW, LameH);
            holder.localScale = new Vector3(slot.zoom, slot.zoom, 1f);
            if (mine) ChoiceGlow(holder, LameW, LameH);

            Color tone = dim ? new Color(0.5f, 0.48f, 0.52f, 1f) : Color.white;
            Image card = Img(holder, "scene_lame_" + (extra ? "nuit" : string.IsNullOrEmpty(so.teinte) ? "bleu" : so.teinte), "Carte " + idx);
            Local(card.rectTransform, 0f, 0f, LameW + LameShadow * 2f, LameH + LameShadow * 2f);
            card.color = card.sprite != null ? tone : extra ? UiKit.Hex(0x241d30) : UiKit.Hex(0xf1ead7) * tone;
            Image pic = Img(holder, so.carte, "Chose " + idx);
            pic.raycastTarget = false;
            float px = FieldX + FieldW * 0.5f - LameW * 0.5f, py = FieldY + FieldH * 0.5f - LameH * 0.5f;
            // l'image se tourne autour du centre du champ, pas du sien
            float turn = so.tourne * Mathf.Deg2Rad, cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
            Local(pic.rectTransform, px + so.kx * cos - so.ky * sin, py + so.kx * sin + so.ky * cos, so.kw, so.kh);
            pic.rectTransform.localEulerAngles = new Vector3(0f, 0f, -so.tourne);
            if (pic.sprite == null) pic.enabled = false; else pic.color = tone;
            if (so.bob != 0f && pic.enabled)
            {
                RectTransform prt = pic.rectTransform; Vector2 at = prt.anchoredPosition; float amp = Mathf.Clamp(Mathf.Abs(so.bob), 2f, 5f) * Mathf.Sign(so.bob), every = Mathf.Max(0.3f, so.bobT), phase = so.phase;
                _mapAnim.Add((now, st) => { if (prt != null) prt.anchoredPosition = at + new Vector2(0f, -amp * Mathf.Sin((now + phase) * Mathf.PI * 2f / every)); });
            }

            Color ink = extra ? UiKit.Cream : UiKit.Ink, soft = extra ? UiKit.Cream : SceneEffectInk;
            if (dim) { ink.a = 0.7f; soft.a = 0.7f; }
            string label = extra ? ExtraTitle(e) : o.label, effect = extra ? ExtraEffect(e) : (o.text ?? "");
            // le nom : une ligne à 40, un peu plus petit s'il le faut ; en dessous de 29, il passe sur deux lignes
            TextMeshProUGUI tl = SceneText(holder, label, 40f, 18f, ink, true, false);
            tl.enableAutoSizing = false; tl.fontSize = 40f;
            float lw = WordsW + 16f, fit = 40f * lw / Mathf.Max(1f, tl.GetPreferredValues(label, 4000f, 60f).x) * 0.99f;
            if (fit >= 29f) tl.fontSize = Mathf.Min(40f, fit);
            else { tl.textWrappingMode = TextWrappingModes.Normal; tl.lineSpacing = -14f; tl.enableAutoSizing = true; tl.fontSizeMax = 32f; }
            Local(tl.rectTransform, 0f, NameY - LameH * 0.5f, lw, 62f);
            if (effect.Length > 0 && !label.ToLowerInvariant().Contains(effect.ToLowerInvariant()))
            {
                TextMeshProUGUI te = SceneText(holder, KeepTogether(char.ToUpperInvariant(effect[0]) + effect.Substring(1)), 28f, 15f, soft, false, true);
                Local(te.rectTransform, 0f, (EffectTop + EffectBottom) * 0.5f - LameH * 0.5f, WordsW, EffectBottom - EffectTop);
            }
            if (mine) ChoiceStamp(holder, FieldY + FieldH - 24f - LameH * 0.5f);
            if (open && !extra) ChoiceVoices(f, e, idx, holder, -LameH * 0.5f + 4f, 56f);
            if (can) ChoiceClick(card, holder, so, extra);
            ChoiceTarget(idx, card);
        }

        /// <summary>Une réponse qui désigne un joueur : la carte animée de son héros, son nom dessous.</summary>
        private void ChoiceHero(F.FlowView f, F.EventV e, SceneObjet so, ChoiceSlot slot, bool voted, bool open)
        {
            int idx = so.option;
            F.OptionV o = e.options.First(x => x.index == idx);
            bool mine = voted && e.myVote == idx, dim = (voted && !mine) || !o.allowed;
            RectTransform holder = UiKit.Rect("Réponse " + idx, _phase);
            Place(holder, slot.x, slot.y, slot.w, slot.h);
            if (mine) ChoiceGlow(holder, slot.w, slot.h);
            RectTransform card = BigCard(holder, FlipNamed(_sceneHero[idx]), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, slot.w * 0.5f, slot.h * 0.5f, slot.w, slot.h, 0f);
            if (dim) card.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
            TextMeshProUGUI name = SceneText(_phase, o.label, 27f, 14f, mine ? SceneGold : UiKit.Cream, false, false);
            Place(name.rectTransform, slot.x, slot.y + slot.h * 0.5f + 30f, slot.w + 8f, 34f);
            Image hit = Img(holder, "__aucun", "Clic " + idx); hit.sprite = null; hit.color = new Color(1f, 1f, 1f, 0.004f);
            hit.canvasRenderer.cullTransparentMesh = false;
            Local(hit.rectTransform, 0f, 0f, slot.w, slot.h);
            if (mine) ChoiceStamp(holder, slot.h * 0.5f - 66f);
            if (open) ChoiceVoices(f, e, idx, holder, -slot.h * 0.5f + 6f, 50f);
            if (ChoiceOpen(voted, false, o.allowed)) ChoiceClick(hit, holder, so, false);
            ChoiceTarget(idx, hit);
        }

        /// <summary>Peut-on encore cliquer ? Dans un lieu à vote de la carte, on change d'avis tant que tout le monde n'a pas voté (_sceneRevote).</summary>
        private bool ChoiceOpen(bool voted, bool extra, bool allowed) => (!voted || (_sceneRevote && !extra)) && allowed;

        private void ChoiceClick(Image hit, RectTransform holder, SceneObjet so, bool extra)
        {
            int idx = so.option;
            FK kind = _sceneClick;   // lu ici : le champ revient à VoteEvent une fois le lieu dessiné
            int send = _sceneSend != null && _sceneSend.TryGetValue(idx, out int real) ? real : idx;   // la case 9 du Bras droit = « Refuser »
            MakeClickable(hit, extra ? (Action)(() => PlayFlow(FK.ExtraBallot)) : () => PlayFlow(kind, send));
            HoverLift.Add(hit, holder, new Vector2(0f, -12f));
            if (string.IsNullOrEmpty(so.son)) return;
            string son = so.son;
            var trig = hit.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var en = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
            en.callback.AddListener(_ => Sfx.Varied(son, 0.35f, 0.06f));
            trig.triggers.Add(en);
        }

        private void ChoiceTarget(int idx, Image hit)
        {
            if (idx == -9) { DebugTarget("event:extra", hit); return; }
            DebugTarget("event:" + idx, hit);
            DebugSceneObjets++;
        }

        /// <summary>La lueur dorée derrière la carte que j'ai choisie.</summary>
        private void ChoiceGlow(RectTransform holder, float w, float h)
        {
            Image glow = Img(holder, "scene_halo_or", "Lueur du choix");
            glow.raycastTarget = false;
            if (glow.sprite == null) glow.enabled = false;
            Local(glow.rectTransform, 0f, 0f, w * 1.9f, h * 1.6f);
            // un liseré d'or tout autour, net
            Image edge = Img(holder, "__aucun", "Liseré du choix"); edge.sprite = null; edge.color = SceneGold; edge.raycastTarget = false;
            Local(edge.rectTransform, 0f, 0f, w + 14f, h + 14f);
        }

        private void ChoiceStamp(RectTransform holder, float y)
        {
            Image stamp = Img(holder, "__aucun", "Ton choix"); stamp.sprite = null; stamp.color = UiKit.Red; stamp.raycastTarget = false;
            Local(stamp.rectTransform, 0f, y, 196f, 44f);
            stamp.rectTransform.localEulerAngles = new Vector3(0f, 0f, 4f);
            TextMeshProUGUI st = Txt(stamp.rectTransform, "TON CHOIX", 23, UiKit.Cream, true, TextAlignmentOptions.Center, 3);
            st.raycastTarget = false;
            UiKit.Stretch(st.rectTransform);
        }

        /// <summary>À patte levée : les signes de ceux qui ont choisi cette carte, à cheval sur son bord du haut.</summary>
        private void ChoiceVoices(F.FlowView f, F.EventV e, int idx, RectTransform holder, float y, float size)
        {
            List<string> vs = e.ballots.Where(b => b.option == idx).Select(b => ClassOf(f, b.player)).Where(c => c.Length > 0).ToList();
            for (int q = 0; q < vs.Count; q++)
            {
                Image sg = Img(holder, "signe_" + vs[q], "Voix");
                sg.raycastTarget = false;
                Local(sg.rectTransform, (q - (vs.Count - 1) * 0.5f) * (size + 2f), y, size, size);
            }
        }

        /// <summary>Au-dessus des cartes des héros : ce qui attend celui qu'on désigne, entre deux filets d'or.</summary>
        private void ChoiceGroup(ChoiceSlot first, ChoiceSlot last)
        {
            if (string.IsNullOrEmpty(_sceneGroupTitle)) return;
            float left = first.x - first.w * 0.5f, right = last.x + last.w * 0.5f, mid = (left + right) * 0.5f, y = first.y - first.h * 0.5f - 62f;
            TextMeshProUGUI t = SceneText(_phase, _sceneGroupTitle, 38f, 20f, UiKit.Cream, true, false);
            Place(t.rectTransform, mid, y, right - left - 160f, 48f);
            float half = Mathf.Min((right - left - 160f) * 0.5f, t.GetPreferredValues(_sceneGroupTitle, 4000f, 60f).x * 0.5f) + 26f;
            void Edge(float x0, float y0, float w, float h) { Image im = Img(_phase, "__aucun", "Filet"); im.sprite = null; im.color = SceneGold; im.raycastTarget = false; PlaceTL(im.rectTransform, x0, y0, w, h); }
            Edge(left, y - 1.5f, mid - half - left, 3f); Edge(mid + half, y - 1.5f, right - mid - half, 3f);
            Edge(left, y - 1.5f, 3f, 27f); Edge(right - 3f, y - 1.5f, 3f, 27f);
            if (string.IsNullOrEmpty(_sceneGroupText)) return;
            TextMeshProUGUI s = SceneText(_phase, _sceneGroupText, 23f, 15f, SceneGold, false, false);
            Place(s.rectTransform, mid, y + 36f, right - left, 30f);
        }

        // les phrases qui disent seulement comment on vote : la ligne du bas le dit déjà
        private static readonly string[] HowToVote = { "En secret.", "À patte levée.", "Vote secret.", "Vote à patte levée.", "Vote à patte levée, pour toute la table.", "Chacun choisit pour soi, en secret." };

        /// <summary>La règle sans la phrase qui dit seulement comment on vote. Vide : il n'y a rien de plus à savoir que les cartes.</summary>
        public static string ShortRule(string rules)
        {
            string s = (rules ?? "").Trim();
            foreach (string how in HowToVote) if (s.StartsWith(how, StringComparison.Ordinal)) s = s.Substring(how.Length).Trim();
            return s;
        }

        /// <summary>Une règle trop longue pour une ligne se coupe à la fin d'une phrase, au plus près du milieu ; sinon le texte passe seul à la ligne.</summary>
        private void SceneRule(string rule, float y)
        {
            if (string.IsNullOrEmpty(rule)) return;
            const float w = 1240f;
            TextMeshProUGUI t = SceneText(_phase, rule, 26f, 16f, UiKit.Cream, false, true);
            t.enableAutoSizing = false; t.fontSize = 26f;
            float Wide(string s) => t.GetPreferredValues(s, 8000f, 60f).x;
            string text = KeepTogether(rule);
            if (Wide(rule) > w)
            {
                string[] parts = System.Text.RegularExpressions.Regex.Split(rule, "(?<=[.!])\\s+(?=[A-ZÀÂÇÉÈÊÎÔŒ])");
                float best = float.MaxValue;
                for (int i = 1; i < parts.Length; i++)
                {
                    string a = string.Join(" ", parts.Take(i)), b = string.Join(" ", parts.Skip(i));
                    float m = Mathf.Max(Wide(a), Wide(b));
                    if (m < best && m <= w * 1.18f) { best = m; text = a + "\n" + b; }
                }
                t.fontSize = best < float.MaxValue ? Mathf.Min(26f, 26f * w / best) : 24f;
            }
            t.text = text;
            t.enableAutoSizing = true; t.fontSizeMax = t.fontSize;
            Place(t.rectTransform, 960f, y, w + 24f, 68f);
        }

        /// <summary>Le titre sur son ruban et le récit ; sous les cartes, la règle, le ruban du vocal, comment on vote et les bulletins.</summary>
        private void SceneWords(F.FlowView f, F.EventV e, bool voted, bool open, bool heroes)
        {
            Image rib = Img(_phase, "ruban_titre", "Ruban");
            rib.raycastTarget = false;
            Place(rib.rectTransform, 960f, 121f, 680f, 88f);
            rib.color = UiKit.Hex(0xe8573f);
            TextMeshProUGUI title = SceneText(rib.rectTransform, Proper(e.title), 52f, 26f, UiKit.Cream, true, false);
            Local(title.rectTransform, 0f, -2f, 550f, 66f);
            if (!string.IsNullOrEmpty(e.text))
            {
                TextMeshProUGUI story = SceneText(_phase, KeepTogether(e.text), 23f, 17f, SceneSoft, false, true);
                story.alignment = TextAlignmentOptions.Top;
                PlaceTL(story.rectTransform, 530f, 178f, 860f, 74f);
            }
            SceneRule(ShortRule(e.rules), heroes ? 838f : 828f);
            DebugSilenceRibbon = e.silence;
            if (e.silence) VocalRibbon(_phase, e.id + "|" + e.title, e.discussSeconds, 960f, 902f, "MICROS COUPÉS");
            else if (e.vocal) VocalRibbon(_phase, e.id + "|" + e.title, e.discussSeconds, 960f, 902f);
            SpoilButton(_phase, e, 400f, 902f);
            string foot = voted ? (_sceneRevote ? "C'est noté. Tu peux changer d'avis tant que tous n'ont pas voté." : "C'est noté. On attend les autres.")
                : open ? "À patte levée : tout le monde verra ta carte."
                : e.mode == 3 ? "Vote secret : il faut que tout le monde soit d'accord." : "Vote secret : personne ne verra ta carte.";
            TextMeshProUGUI ft = SceneText(_phase, foot, 22f, 15f, SceneSoft, false, false);
            Place(ft.rectTransform, 960f, 966f, 900f, 30f);
            for (int i = 0; i < f.playerCount; i++)
            {
                Image b = Img(_phase, "bulletin_petit_pose", "Bulletin");
                b.raycastTarget = false;
                b.color = new Color(1f, 1f, 1f, i < e.votedCount ? 1f : 0.28f);
                Place(b.rectTransform, 960f + (i - (f.playerCount - 1) * 0.5f) * 32f, 996f, 26f, 19f);
            }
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
