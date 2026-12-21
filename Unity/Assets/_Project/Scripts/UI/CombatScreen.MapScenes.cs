using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Deck.Authority;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Les lieux de la grande carte en plein écran, comme le Christ cosmique (Loïc, 10 décembre au soir, sur des captures du Péage, de l'Autel
    /// du Prêtre et du Pain rompu : « j'aime pas c'est pas beau, rend ça agréable à regarder », « change toutes ces interfaces »).
    ///   - les lieux à vote (Péage, Sacre, Longue-Vue, Bras droit) : le lieu dessiné, les réponses sont des choses à cliquer dedans
    ///     (DrawScene, comme un événement à patte levée) ; on peut changer d'avis tant que tout le monde n'a pas voté ;
    ///   - les comptes rendus (écran MapInfo : Autel du Prêtre, Pain rompu, Gardien, Nuit, Porte, Cloche…) : le lieu, et ce qui s'est passé
    ///     sur la feuille de droite, avec CONTINUER ;
    ///   - les avis qui passent par-dessus (Un ange majeur, le Trésor, le Sacre…) : le même lieu, immobile, avec la languette « suite ».
    /// Chaque lieu est écrit par Docs/maquette-vfx/scenes.js (scenes/lieu_*.js) dans Resources/Scenes/scene_lieu_&lt;id&gt;.json.
    /// Sans le fichier, l'écran d'avant reste. « Où aller ? », l'élection du Chef, la rangée des joueurs et « ce qui a été dit » restent
    /// ceux de l'écran de la carte (fil prototype).
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Le titre d'un compte rendu ou d'un avis de la carte → son lieu.</summary>
        public static readonly Dictionary<string, string> MapScenes = new Dictionary<string, string>
        {
            { "Le Péage", "lieu_peage" }, { "Le Sacre", "lieu_sacre" }, { "La Longue-Vue", "lieu_longue_vue" }, { "Le Bras droit", "lieu_bras" },
            { "La Repousse", "lieu_repousse" }, { "L'Autel du Prêtre", "lieu_autel" }, { "Le Pain rompu", "lieu_pain" }, { "Un ange majeur", "lieu_ange" },
            { "Le Trésor", "lieu_tresor" }, { "La Carte au trésor", "lieu_carte_tresor" }, { "Le Gardien parle", "lieu_gardien" },
            { "La Porte", "lieu_porte" }, { "La Porte de l'étage", "lieu_porte" }, { "La Cloche", "lieu_cloche" }, { "Case faussée", "lieu_faussee" },
            { "La nuée", "lieu_nuee" },
            // l'avis du pacte du Diable (ArcanaGame.Devil.cs) : sa chambre, le contrat signé au mur (Resources/Scenes/scene_lieu_pacte.json, écrit à la main)
            { "Le pacte", "lieu_pacte" },
        };

        /// <summary>Pour les tests : le lieu de la carte à l'écran (« lieu_peage »…), dans un vote, un compte rendu ou un avis.</summary>
        public string DebugMapSceneId { get; private set; } = "";
        public string DebugNoticeSceneId { get; private set; } = "";

        /// <summary>Le clic d'une réponse dans un lieu : la case de l'objet → l'index de la réponse (le « Refuser » du Bras droit est la case 9).</summary>
        private Dictionary<int, int> _sceneSend;
        /// <summary>Vrai dans un lieu à vote de la carte : on peut changer d'avis tant que tout le monde n'a pas voté.</summary>
        private bool _sceneRevote;

        /// <summary>Un lieu de la carte en plein écran (vote ou compte rendu). Faux sans lieu : l'écran de la carte reste.</summary>
        private bool DrawMapScene(PlayerView v, F.FlowView f)
        {
            DebugMapSceneId = "";
            F.GridV g = f.grid;
            if (g == null) return false;
            var phase = (F.FlowPhase)f.phase;
            if (phase == F.FlowPhase.Place && !string.IsNullOrEmpty(g.placeId)) return MapPlaceScene(v, f, g);
            if (phase == F.FlowPhase.MapInfo && !string.IsNullOrEmpty(g.title)) return MapInfoScene(f, g);
            return false;
        }

        private static string PlaceRule(string place)
        {
            switch (place)
            {
                case "peage": return "Vote à patte levée. Chaque sac désigne un joueur, qui portera le fardeau : " + F.ArcanaGame.TollCurses + " cartes mortes dans son jeu. Nul ne le porte sans l'avoir voté lui-même. En cas d'égalité, le Chef tranche.";
                case "sacre": return "Vote à patte levée. La couronne va à celui qui a le plus de voix. À égalité, le Chef tranche.";
                case "bras": return "Vote à patte levée pour le bras d'un joueur, ou pour rien. À égalité, le Chef tranche.";
                default: return "Vote à patte levée. À égalité, le Chef tranche.";
            }
        }

        /// <summary>Le nom d'une réponse et ce qu'elle fait (sous le nom, sur l'étiquette).</summary>
        private static (string label, string text) PlaceOption(string place, int index, string option)
        {
            string o = option ?? "";
            int cut = o.IndexOf(" : ", StringComparison.Ordinal);
            if (cut > 0) return (o.Substring(0, cut), o.Substring(cut + 3));
            switch (place)
            {
                case "peage":
                    if (index == 0) return (o, "Les anges attaquent : un combat ordinaire.");
                    if (index == 1) return (o, "Pas de combat, pas de cartes non plus.");
                    // « Le fardeau pour Le Rat » : sur le sac, son nom suffit (ce que porte le sac est dit dans la règle)
                    return (After(o, "pour "), "");
                case "sacre":
                    return (o, "");
                case "bras":
                    if (o.StartsWith("Refuser", StringComparison.Ordinal)) return (o, "Le billot reste propre. Personne ne gagne rien.");
                    return (After(o, "Le bras de "), "Il n'a plus d'énergie un tour sur deux.");
                default: return (o, "");
            }
        }

        private static string After(string s, string head)
        {
            int at = s.IndexOf(head, StringComparison.Ordinal);
            return at >= 0 ? s.Substring(at + head.Length) : s;
        }

        private bool MapPlaceScene(PlayerView v, F.FlowView f, F.GridV g)
        {
            string id = "lieu_" + g.placeId;
            SceneSpec s = SceneOf(id);
            if (s == null || s.layout != "objets") return false;
            int me = v.playerId;
            // chaque objet du lieu est une case ; la case 9 est « Refuser » (le Bras droit), les autres sont l'index de la réponse
            var send = new Dictionary<int, int>();
            foreach (SceneObjet so in s.objets)
            {
                int real = so.option == 9 ? g.options.FindIndex(o => o.StartsWith("Refuser", StringComparison.Ordinal)) : so.option;
                if (real >= 0 && real < g.options.Count && !send.ContainsKey(so.option)) send[so.option] = real;
            }
            Func<int, int> slotOf = real => { foreach (var kv in send) if (kv.Value == real) return kv.Key; return -1; };
            int mine = me >= 0 && me < g.votes.Count ? g.votes[me] : -2;
            var e = new F.EventV
            {
                id = id, title = g.title, text = g.text, mode = 0, rules = PlaceRule(g.placeId),
                myVote = mine < 0 ? -2 : slotOf(mine),
                votedCount = g.votes.Count(x => x != -2),
            };
            foreach (var kv in send.OrderBy(kv => kv.Value))
            {
                var (label, text) = PlaceOption(g.placeId, kv.Value, g.options[kv.Value]);
                e.options.Add(new F.OptionV { index = kv.Key, label = label, text = text, allowed = true });
            }
            for (int i = 0; i < g.votes.Count; i++)
                if (g.votes[i] >= 0) e.ballots.Add(new F.BallotV { player = i, option = slotOf(g.votes[i]) });
            _sceneClick = FK.PlaceVote; _sceneSend = send; _sceneRevote = true;
            bool ok;
            try { ok = DrawScene(f, e); }
            finally { _sceneClick = FK.VoteEvent; _sceneSend = null; _sceneRevote = false; }
            if (!ok) return false;
            DebugMapSceneId = id;
            DebugGridTitle = Caps(g.title);
            DebugGridOptions = e.options.Count;
            return true;
        }

        private bool MapInfoScene(F.FlowView f, F.GridV g)
        {
            if (!MapScenes.TryGetValue(g.title, out string id)) return false;
            SceneSpec s = SceneOf(id);
            if (s == null || !SceneBack(_phase, s.decor)) return false;
            DebugMapSceneId = id; DebugSceneOn = true; DebugSceneId = id; DebugSceneObjets = 0;
            DebugGridTitle = Caps(g.title);
            SceneLayers(s, false);
            SceneStillPieces(_phase, s, true);
            SceneLayers(s, true);
            float y = EventHeader(_phase, g.title, SceneLines(g.lines), null);
            float by = Mathf.Min(y + 70f, 760f);
            if (g.acked) WaitLine(_phase, "En attente des autres…", by, 1310f, 700f);
            else
            {
                Button b = KitButton(_phase, "bouton_jaune", "CONTINUER", 1310f, by, 300f, 72f, 24f, UiKit.Ink, () => PlayFlow(FK.MapAck));
                DebugTarget("grid:ack", b.targetGraphic);
            }
            return true;
        }

        /// <summary>Les lignes d'un compte rendu : une ligne vide entre elles si elles tiennent, serrées sinon.</summary>
        private static string SceneLines(IEnumerable<string> lines)
        {
            List<string> l = lines.Where(s => !string.IsNullOrEmpty(s)).ToList();
            return string.Join(l.Sum(s => s.Length) < 240 ? "\n\n" : "\n", l);
        }

        /// <summary>Les pièces des réponses, posées sans étiquette ni clic (un compte rendu ou un avis). bob : elles se balancent encore.</summary>
        private void SceneStillPieces(Transform parent, SceneSpec s, bool bob)
        {
            foreach (SceneObjet so in s.objets)
            {
                RectTransform holder = UiKit.Rect("Pièce " + so.option, parent);
                Place(holder, so.x, so.y, so.w, so.h);
                Image im = Img(holder, so.sprite, "Pièce " + so.option);
                UiKit.Stretch(im.rectTransform);
                im.raycastTarget = false;
                if (im.sprite == null) { im.enabled = false; continue; }
                if (bob && so.bob != 0f)
                {
                    RectTransform irt = im.rectTransform; SceneObjet sso = so;
                    _mapAnim.Add((now, st) => { if (irt != null) irt.anchoredPosition = new Vector2(0f, -sso.bob * Mathf.Sin((now + sso.phase) * Mathf.PI * 2f / Mathf.Max(0.1f, sso.bobT))); });
                }
            }
        }

        /// <summary>Les calques d'un lieu, immobiles (leur première image) : pour un avis, posé par-dessus l'écran du dessous.</summary>
        private void SceneStillLayers(Transform parent, SceneSpec s, bool devant)
        {
            foreach (SceneCalque c in s.calques)
            {
                if (c.devant != devant || c.frames == null || c.frames.Length == 0) continue;
                string fr = c.frames[Mathf.Clamp(SceneStep(c, 0f), 0, c.frames.Length - 1)];
                if (string.IsNullOrEmpty(fr)) continue;
                Image im = Img(parent, fr, fr);
                Place(im.rectTransform, c.x, c.y, c.w, c.h);
                im.raycastTarget = false;
                if (im.sprite == null) im.enabled = false;
            }
        }

        /// <summary>Un avis de la carte dans son lieu : le lieu immobile, le texte sur la feuille de droite, la languette « suite ». Faux sans lieu.</summary>
        private bool DrawNoticeScene(int seat, F.NoticeV notice)
        {
            DebugNoticeSceneId = "";
            if (notice == null || string.IsNullOrEmpty(notice.title) || !MapScenes.TryGetValue(notice.title, out string id)) return false;
            SceneSpec s = SceneOf(id);
            if (s == null) return false;
            // un voile plein dessous : rien de l'écran d'en dessous ne se clique à travers le lieu
            Image veil = Img(_noticeLayer, "__aucun", "Voile");
            veil.sprite = null;
            veil.color = new Color(0.114f, 0.102f, 0.137f, 1f);
            PlaceTL(veil.rectTransform, -400, -400, StageW + 800, StageH + 800);
            veil.raycastTarget = true;
            if (!SceneBack(_noticeLayer, s.decor)) { UiKit.Clear(_noticeLayer); return false; }
            SceneStillLayers(_noticeLayer, s, false);
            SceneStillPieces(_noticeLayer, s, false);
            SceneStillLayers(_noticeLayer, s, true);
            EventHeader(_noticeLayer, notice.title, SceneLines(notice.lines.Take(10)), null);
            DebugNoticeSheet = new Rect(884f, 150f, 858f, 836f);
            DebugNoticeSceneId = id;
            int id0 = notice.id;
            Image wordBack = Img(_noticeLayer, "__aucun", "Fond du mot"); wordBack.sprite = null;
            wordBack.color = new Color(0.114f, 0.102f, 0.137f, 1f);
            Place(wordBack.rectTransform, 1846, 1028, 170, 34);
            wordBack.raycastTarget = false;
            SuiteTab(_noticeLayer, "suite", () => { _noticeSeen[seat] = id0; ClearNotice(); });
            return true;
        }
    }
}
