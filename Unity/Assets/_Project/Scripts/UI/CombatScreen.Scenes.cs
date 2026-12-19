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
    /// et, pour les votes à réponses, les réponses sont des choses à cliquer dans le lieu (les deux plateaux de la Balance, le tronc de l'Offrande…).
    ///
    /// Tout ce qui est propre à un lieu est écrit par l'outil Docs/maquette-vfx/scenes.js dans Resources/Scenes/scene_&lt;id&gt;.json :
    /// où sont les choses, leurs images, leurs horloges et leurs bruits. Ajouter un lieu ne demande donc pas de toucher à ce fichier.
    ///   - layout « objets » : la feuille du texte à droite (x 884 à 1742, comme les Backrooms), les réponses dans la moitié gauche ;
    ///   - layout « heros » : les votes où l'on désigne un joueur. Les cartes des joueurs entrent dans le lieu (VoteCards) ;
    ///     le titre se lit sur l'enseigne du haut, la chose de l'événement est dessinée à gauche.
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
            public float tagX, tagY, tagW = 300f, tagH = 110f;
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
            public string id = "", layout = "objets", decor = "";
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
            var tags = new List<Action>();
            foreach (SceneObjet so in s.objets)
            {
                bool extra = so.option == -9;
                F.OptionV o = extra ? null : e.options.FirstOrDefault(x => x.index == so.option);
                if (extra && !(e.canExtra && !e.extraCast)) continue;
                if (!extra && o == null) continue;
                int idx = so.option;
                bool mine = !extra && voted && e.myVote == idx;
                // dans un lieu à vote de la carte, on peut changer d'avis tant que tout le monde n'a pas voté (_sceneRevote)
                bool can = (!voted || (_sceneRevote && !extra)) && (extra || o.allowed);
                // la pièce dans un porteur fixe : le survol soulève le porteur, l'image bouge à son rythme dedans
                RectTransform holder = UiKit.Rect("Réponse " + idx, _phase);
                Place(holder, so.x, so.y, so.w, so.h);
                Image im = Img(holder, so.sprite, "Pièce " + idx);
                UiKit.Stretch(im.rectTransform);
                if (im.sprite == null) im.color = new Color(1f, 1f, 1f, 0.004f);
                else im.color = voted && !mine ? new Color(1f, 1f, 1f, 0.5f) : (!extra && !o.allowed ? new Color(1f, 1f, 1f, 0.45f) : Color.white);
                if (so.bob != 0f)
                {
                    RectTransform irt = im.rectTransform; SceneObjet sso = so;
                    _mapAnim.Add((now, st) => { if (irt != null) irt.anchoredPosition = new Vector2(0f, -sso.bob * Mathf.Sin((now + sso.phase) * Mathf.PI * 2f / Mathf.Max(0.1f, sso.bobT))); });
                }
                // l'étiquette : le nom de la réponse et ce qu'elle fait (posée après les calques de devant : rien ne la cache)
                SceneObjet tso = so; F.OptionV to = o; Image tim = im; RectTransform tholder = holder;
                tags.Add(() => SceneTag(f, e, tso, to, extra, idx, mine, voted, can, open, tim, tholder));
                if (!extra) { DebugTarget("event:" + idx, im); DebugSceneObjets++; }
                else DebugTarget("event:extra", im);
            }
            SceneLayers(s, true);
            foreach (Action t in tags) t();
            SceneFoot(f, e, voted, open);
            return true;
        }

        /// <summary>L'étiquette d'une réponse (son nom, ce qu'elle fait, « TON CHOIX », les signes de ceux qui l'ont votée) et le clic.</summary>
        private void SceneTag(F.FlowView f, F.EventV e, SceneObjet so, F.OptionV o, bool extra, int idx, bool mine, bool voted, bool can, bool open, Image im, RectTransform holder)
        {
            {
                Image tag = Img(_phase, extra ? "scene_etiquette_sombre" : "scene_etiquette", "Étiquette " + idx);
                Place(tag.rectTransform, so.tagX, so.tagY, so.tagW, so.tagH);
                if (tag.sprite == null) tag.color = extra ? new Color(0.114f, 0.102f, 0.137f, 0.9f) : UiKit.Hex(0xf1ead7);
                if (voted && !mine) tag.color = new Color(tag.color.r, tag.color.g, tag.color.b, 0.6f);
                Color ink = extra ? UiKit.Cream : UiKit.Ink;
                string label = extra ? ExtraTitle(e) : o.label;
                string effect = extra ? ExtraEffect(e) : (o.text ?? "");
                // le nom tient sur une ligne et rétrécit s'il le faut : sur deux lignes il débordait au-dessus du cadre (retour du PC, l'Arc)
                TextMeshProUGUI tl = Txt(tag.rectTransform, Caps(label), 18, ink, true, TextAlignmentOptions.Center, 1);
                tl.textWrappingMode = TextWrappingModes.NoWrap;
                tl.enableAutoSizing = true; tl.fontSizeMin = 11; tl.fontSizeMax = 18;
                Local(tl.rectTransform, 10f, -so.tagH * 0.5f + 26f, so.tagW - 64f, 36f);
                if (effect.Length > 0 && !label.ToLowerInvariant().Contains(effect.ToLowerInvariant()))
                {
                    TextMeshProUGUI te = Txt(tag.rectTransform, effect, 15, extra ? UiKit.Cream : SceneEffectInk, false, TextAlignmentOptions.Top);
                    te.textWrappingMode = TextWrappingModes.Normal;
                    te.enableAutoSizing = true; te.fontSizeMin = 11; te.fontSizeMax = 15;
                    Local(te.rectTransform, 14f, 18f, so.tagW - 74f, so.tagH - 54f);
                }
                if (mine)
                {
                    Image stamp = Img(tag.rectTransform, "__aucun", "Ton choix"); stamp.sprite = null; stamp.color = UiKit.Red;
                    // le tampon se pose au-dessus du coin droit, sans mordre le nom de la réponse (retour du PC, la Balance)
                    Local(stamp.rectTransform, so.tagW * 0.5f - 70f, -so.tagH * 0.5f - 15f, 130f, 32f);
                    stamp.rectTransform.localEulerAngles = new Vector3(0f, 0f, -4f);
                    TextMeshProUGUI st = Txt(stamp.rectTransform, "TON CHOIX", 16, UiKit.Cream, true, TextAlignmentOptions.Center, 3);
                    UiKit.Stretch(st.rectTransform);
                }
                if (open && !extra)
                {
                    List<string> vs = e.ballots.Where(b => b.option == idx).Select(b => ClassOf(f, b.player)).Where(c => c.Length > 0).ToList();
                    for (int k = 0; k < vs.Count; k++)
                    {
                        Image sg = Img(_phase, "signe_" + vs[k], "Voix");
                        // les signes partent du coin gauche : le tampon « TON CHOIX » garde le coin droit
                        Place(sg.rectTransform, so.tagX - so.tagW * 0.5f + 24f + k * 40f, so.tagY - so.tagH * 0.5f - 24f, 36, 36);
                    }
                }
                if (can)
                {
                    FK kind = _sceneClick;   // lu ici : le champ revient à VoteEvent une fois le lieu dessiné
                    int send = _sceneSend != null && _sceneSend.TryGetValue(idx, out int real) ? real : idx;   // la case 9 du Bras droit = « Refuser »
                    Action click = extra ? (Action)(() => PlayFlow(FK.ExtraBallot)) : () => PlayFlow(kind, send);
                    MakeClickable(im, click);
                    MakeClickable(tag, click);
                    HoverLift.Add(im, holder, new Vector2(0f, -8f));
                    HoverLift.Add(tag, tag.rectTransform, new Vector2(0f, -4f));
                    if (!string.IsNullOrEmpty(so.son)) { string son = so.son; var trig = im.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>(); var en = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter }; en.callback.AddListener(_ => Sfx.Varied(son, 0.35f, 0.06f)); trig.triggers.Add(en); }
                }
            }
        }

        /// <summary>Le haut de la feuille : ruban, titre, texte, règle, bouton du possédé, compte des bulletins, ligne du bas.</summary>
        private void SceneFoot(F.FlowView f, F.EventV e, bool voted, bool open)
        {
            if (e.vocal) VocalRibbon(_phase, e.id + "|" + e.title, e.discussSeconds, 1310f, 108f);
            DebugSilenceRibbon = e.silence;
            if (e.silence) VocalRibbon(_phase, e.id + "|" + e.title, e.discussSeconds, 1310f, 108f, "MICROS COUPÉS");
            float y = EventHeader(_phase, e.title, e.text, null);
            y = RuleBox(_phase, e.rules, y);
            SpoilButton(_phase, e, 1310f, 946f);
            BallotCount(_phase, !open, e.votedCount, f.playerCount, y + 40f);
            string foot = voted ? "C'est noté. On attend les autres." : open ? "Clique ta réponse dans le lieu. Tout le monde verra ton choix." : "Clique ta réponse dans le lieu. Personne ne voit laquelle.";
            if (!voted && e.mode == 3) foot = "Clique ta réponse. Il faut que tout le monde soit d'accord.";
            if (voted && _sceneRevote) foot = "C'est noté. Tu peux changer d'avis tant que tous n'ont pas voté.";
            TextMeshProUGUI ft = Txt(_phase, foot, 19, CountGrey, false);
            ft.fontStyle = FontStyles.Italic;
            Place(ft.rectTransform, 1310, Mathf.Min(y + 130f, 900f), 760, 30);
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
            return true;
        }
    }
}
