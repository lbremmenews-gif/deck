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
    /// et, pour les votes à réponses, une grande carte par réponse au milieu de l'écran : une vue du lieu sur la chose à choisir (les plateaux de
    /// la Balance, le tronc de l'Offrande…), son nom et ce qu'elle fait. Avant le 22 décembre, c'étaient de petites étiquettes en bas à gauche
    /// (Loïc : « mettre les choix des events au milieu de l'écran, pas en bas en petit »).
    ///
    /// Tout ce qui est propre à un lieu est écrit par l'outil Docs/maquette-vfx/scenes.js dans Resources/Scenes/scene_&lt;id&gt;.json :
    /// où sont les choses, leurs images, leurs horloges et leurs bruits. Ajouter un lieu ne demande donc pas de toucher à ce fichier.
    ///   - layout « objets » : les réponses sont les grandes cartes du milieu (ChoiceCard) ;
    ///   - layout « heros » : les votes où l'on désigne un joueur. Les cartes des joueurs entrent dans le lieu (VoteCards).
    ///     Dans les deux, le titre, le récit, la règle et le compte des bulletins se lisent sur l'enseigne du haut (x 500 à 1420, y 72 à 336).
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
            public string vue = "";     // l'image de sa carte : une vue du lieu, cadrée sur la chose
            public bool cache;          // la rangée de cartes la couvre : elle ne se dessine pas derrière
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
            SceneLayers(s, false);
            // les choses du lieu que les cartes ne couvrent pas restent dans le décor ; le bulletin du possédé, jamais (il est sur sa carte à lui)
            foreach (SceneObjet so in s.objets)
                if (!so.cache && so.option != -9 && e.options.Any(x => x.index == so.option)) ScenePiece(_phase, so, true);
            SceneLayers(s, true);
            SceneSignOver(s.decor);
            // une grande carte par réponse, dans l'ordre des réponses ; celle du possédé ferme la rangée
            var shown = s.objets.Where(so => so.option == -9 ? e.canExtra && !e.extraCast : e.options.Any(x => x.index == so.option))
                                .OrderBy(so => so.option == -9 ? int.MaxValue : so.option).ToList();
            for (int k = 0; k < shown.Count; k++) ChoiceCard(f, e, shown[k], k, shown.Count, voted, open);
            SceneFoot(f, e, voted, open);
            return true;
        }

        // ------------------------------------------------------------------ les grandes cartes de choix
        // Les mêmes mesures que la maquette (Docs/maquette-vfx/scenekit.js, CHOIX) : largeur et écart selon le nombre de cartes, centre à y 610.
        private static readonly float[] ChoiceW = { 0f, 470f, 470f, 400f, 350f, 310f, 266f }, ChoiceGap = { 0f, 0f, 40f, 34f, 28f, 24f, 20f };
        private const float ChoiceY = 610f, ChoiceH = 470f, ChoicePad = 20f, ChoicePic = 232f, ChoiceShadow = 16f;

        /// <summary>Le centre et la largeur de la carte k d'une rangée de n, au milieu de l'écran.</summary>
        public static Rect ChoiceSlot(int k, int n)
        {
            int m = Mathf.Clamp(n, 1, ChoiceW.Length - 1);
            // plus de six réponses (aucun lieu aujourd'hui) : la rangée se serre pour rester à l'écran
            float w = ChoiceW[m], step = Mathf.Min(w + ChoiceGap[m], n > 1 ? (1880f - w) / (n - 1) : w);
            return new Rect(960f + (k - (n - 1) * 0.5f) * step - w * 0.5f, ChoiceY - ChoiceH * 0.5f, w, ChoiceH);
        }

        /// <summary>Le héros d'une réponse qui désigne un joueur (un sac du Péage, une manche du Bras droit, un tabouret du Sacre) : son écusson sur la carte.</summary>
        private Dictionary<int, string> _sceneHero;

        /// <summary>Une réponse : la vue du lieu, le nom en gros, ce qu'elle fait, « TON CHOIX », les signes de ceux qui l'ont votée. Toute la carte se clique.</summary>
        private void ChoiceCard(F.FlowView f, F.EventV e, SceneObjet so, int k, int n, bool voted, bool open)
        {
            int idx = so.option;
            bool extra = idx == -9;
            F.OptionV o = extra ? null : e.options.First(x => x.index == idx);
            bool mine = !extra && voted && e.myVote == idx;
            // dans un lieu à vote de la carte, on peut changer d'avis tant que tout le monde n'a pas voté (_sceneRevote)
            bool can = (!voted || (_sceneRevote && !extra)) && (extra || o.allowed);
            bool dim = (voted && !mine) || (!extra && !o.allowed);
            Rect r = ChoiceSlot(k, n);
            float w = r.width, top = -ChoiceH * 0.5f;
            RectTransform holder = UiKit.Rect("Réponse " + idx, _phase);
            Place(holder, r.center.x, r.center.y, w, ChoiceH);

            Image card = Img(holder, (extra ? "scene_choix_sombre_" : "scene_choix_") + Mathf.Clamp(n, 2, ChoiceW.Length - 1), "Carte " + idx);
            Local(card.rectTransform, 0f, 0f, w + ChoiceShadow * 2f, ChoiceH + ChoiceShadow * 2f);
            Color paper = card.sprite != null ? Color.white : extra ? UiKit.Hex(0x1d1a23) : UiKit.Hex(0xf1ead7);
            card.color = dim ? paper * new Color(0.62f, 0.6f, 0.62f, 1f) : paper;
            Image pic = Img(holder, so.vue, "Vue " + idx);
            Local(pic.rectTransform, 0f, top + ChoicePad + ChoicePic * 0.5f, w - ChoicePad * 2f, ChoicePic);
            if (pic.sprite == null) pic.enabled = false;
            else pic.color = dim ? new Color(0.5f, 0.48f, 0.5f, 1f) : Color.white;

            Color ink = extra ? UiKit.Cream : UiKit.Ink, soft = extra ? UiKit.Cream : SceneEffectInk;
            if (dim) { ink.a = 0.6f; soft.a = 0.6f; }
            string label = extra ? ExtraTitle(e) : o.label;
            string effect = extra ? ExtraEffect(e) : (o.text ?? "");
            // le nom : une ligne à 34, un peu plus petit s'il le faut ; en dessous de 26, il passe sur deux lignes
            float lw = w - 44f, ly = top + ChoicePad + ChoicePic + 40f;
            TextMeshProUGUI tl = Txt(holder, label, 34, ink, true, TextAlignmentOptions.Center);
            tl.textWrappingMode = TextWrappingModes.NoWrap;
            float full = Mathf.Max(1f, tl.GetPreferredValues(label, 4000f, 60f).x), size = Mathf.Min(34f, 34f * lw / full * 0.99f);
            if (size >= 26f) tl.fontSize = size;
            else { tl.textWrappingMode = TextWrappingModes.Normal; tl.lineSpacing = -8f; tl.enableAutoSizing = true; tl.fontSizeMin = 14; tl.fontSizeMax = 27; }
            Local(tl.rectTransform, 0f, ly, lw, 66f);
            if (effect.Length > 0 && !label.ToLowerInvariant().Contains(effect.ToLowerInvariant()))
            {
                float et = ChoicePad + ChoicePic + 90f, room = ChoiceH - et - 22f;
                TextMeshProUGUI te = Txt(holder, KeepTogether(char.ToUpperInvariant(effect[0]) + effect.Substring(1)), 25, soft, false, TextAlignmentOptions.Center);
                te.textWrappingMode = TextWrappingModes.Normal;
                te.enableAutoSizing = true; te.fontSizeMin = 14; te.fontSizeMax = 25;
                Local(te.rectTransform, 0f, top + et + room * 0.5f, w - 60f, room);
            }
            float picBottom = top + ChoicePad + ChoicePic;
            string hero = !extra && _sceneHero != null && _sceneHero.TryGetValue(idx, out string cls) ? cls : "";
            if (hero.Length > 0)
            {
                Image face = Img(holder, "signe_" + hero, "Écusson " + hero);
                if (face.sprite == null) face.enabled = false;
                if (dim) face.color = new Color(0.6f, 0.58f, 0.6f, 1f);
                Local(face.rectTransform, w * 0.5f - ChoicePad - 48f, picBottom - 48f, 78f, 78f);
            }
            if (mine)
            {
                // le tampon barre le bas de l'image, à gauche de l'écusson : ni le nom, ni les signes des votants ne sont touchés
                Image stamp = Img(holder, "__aucun", "Ton choix"); stamp.sprite = null; stamp.color = UiKit.Red;
                Local(stamp.rectTransform, hero.Length > 0 ? -44f : 0f, picBottom - 34f, hero.Length > 0 ? 138f : 190f, hero.Length > 0 ? 36f : 44f);
                stamp.rectTransform.localEulerAngles = new Vector3(0f, 0f, 4f);
                TextMeshProUGUI st = Txt(stamp.rectTransform, "TON CHOIX", hero.Length > 0 ? 17 : 23, UiKit.Cream, true, TextAlignmentOptions.Center, 3);
                UiKit.Stretch(st.rectTransform);
            }
            if (open && !extra)
            {
                List<string> vs = e.ballots.Where(b => b.option == idx).Select(b => ClassOf(f, b.player)).Where(c => c.Length > 0).ToList();
                for (int q = 0; q < vs.Count; q++)
                {
                    // à cheval sur le bord du haut, en partant de la gauche
                    Image sg = Img(holder, "signe_" + vs[q], "Voix");
                    Local(sg.rectTransform, -w * 0.5f + 40f + q * 56f, top + 6f, 54f, 54f);
                }
            }
            if (can)
            {
                FK kind = _sceneClick;   // lu ici : le champ revient à VoteEvent une fois le lieu dessiné
                int send = _sceneSend != null && _sceneSend.TryGetValue(idx, out int real) ? real : idx;   // la case 9 du Bras droit = « Refuser »
                MakeClickable(card, extra ? (Action)(() => PlayFlow(FK.ExtraBallot)) : () => PlayFlow(kind, send));
                HoverLift.Add(card, holder, new Vector2(0f, -12f));
                if (!string.IsNullOrEmpty(so.son)) { string son = so.son; var trig = card.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>(); var en = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter }; en.callback.AddListener(_ => Sfx.Varied(son, 0.35f, 0.06f)); trig.triggers.Add(en); }
            }
            if (extra) DebugTarget("event:extra", card);
            else { DebugTarget("event:" + idx, card); DebugSceneObjets++; }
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

        /// <summary>Le titre, le récit, la règle et le compte sur l'enseigne du haut ; sous les cartes, le ruban du vocal et la ligne d'aide.</summary>
        private void SceneFoot(F.FlowView f, F.EventV e, bool voted, bool open)
        {
            ClueTitle(_phase, e.title, "", "", "");
            DesignateText(e.text, e.rules, 134f);
            BallotLine(e.votedCount, f.playerCount, 308f);
            if (e.vocal) VocalRibbon(_phase, e.id + "|" + e.title, e.discussSeconds, 960f, 896f);
            DebugSilenceRibbon = e.silence;
            if (e.silence) VocalRibbon(_phase, e.id + "|" + e.title, e.discussSeconds, 960f, 896f, "MICROS COUPÉS");
            SpoilButton(_phase, e);
            string foot = voted ? "C'est noté. On attend les autres." : open ? "Clique ta réponse. Tout le monde verra ton choix." : "Clique ta réponse. Personne ne voit laquelle.";
            if (!voted && e.mode == 3) foot = "Clique ta réponse. Il faut que tout le monde soit d'accord.";
            if (voted && _sceneRevote) foot = "C'est noté. Tu peux changer d'avis tant que tous n'ont pas voté.";
            // sur le cartel (x 846 à 1474), à droite du bouton du possédé (x 355 à 825)
            WaitLine(_phase, foot, 962f, 1160f, 580f);
        }

        private static readonly Color SceneEffectInk = UiKit.Hex(0x3e362d);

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
