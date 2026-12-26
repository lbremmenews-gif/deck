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
    ///   - les lieux à vote (Péage, Sacre, Longue-Vue, Bras droit) : le lieu dessiné, les réponses en grandes cartes au milieu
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
            // la prison de Guantanamen (ArcanaGame.Prison.cs) : le vote et le refus, puis l'endroit de la clé
            { F.ArcanaGame.PrisonName, "lieu_prison" }, { F.ArcanaGame.CleName, "lieu_cle" },
            // La Boîte de Schrödinger (ArcanaGame.Cats.cs) : le laboratoire et la boîte qui ronronne, puis le même plein de chats
            { F.ArcanaGame.CatsName, "lieu_boite" }, { F.ArcanaGame.CatsOutName, "lieu_chats" },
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
                case "peage": return "Un seul volontaire suffit. À égalité, le Chef tranche.";
                case "sacre": return "La couronne va à celui qui a le plus de voix. À égalité, le Chef tranche.";
                case "bras": return "À égalité, le Chef tranche.";
                case F.ArcanaGame.PrisonPlace: return "Il sort à l'étage suivant, ou quand la table prend la clé, marquée sur la carte. À égalité, le Chef tranche.";
                default: return "À égalité, le Chef tranche.";
            }
        }

        /// <summary>Le nom d'une réponse et ce qu'elle fait (sous le nom, sur l'étiquette).</summary>
        private static (string label, string text) PlaceOption(string place, int index, string option)
        {
            string o = option ?? "";
            if (place == F.ArcanaGame.PrisonPlace) return o.StartsWith("Refuser", StringComparison.Ordinal) ? ("Refuser", "Personne n'entre, personne ne gagne rien.") : (o, "");
            int cut = o.IndexOf(" : ", StringComparison.Ordinal);
            if (cut > 0) return (o.Substring(0, cut), o.Substring(cut + 3));
            switch (place)
            {
                case "peage":
                    if (index == F.ArcanaGame.TollFight) return (o, "Il y a des cartes à gagner.");
                    if (index == F.ArcanaGame.TollPay) return ("Payer", "Chacun donne " + F.ArcanaGame.TollGold + " pièces, ou sa bourse entière.");
                    return (o, "Toi seul : " + F.ArcanaGame.TollCurses + " cartes mortes dans ton jeu.");
                case "sacre":
                    return (o, "Porte la couronne.");
                case "bras":
                    if (o.StartsWith("Refuser", StringComparison.Ordinal)) return (o, "Personne ne gagne rien.");
                    return (After(o, "Le bras de "), "Il n'a plus d'énergie un tour sur deux.");
                case F.ArcanaGame.CatsPlace: return (o, index == 0 ? "Juste pour voir." : "Trois tours de ruban adhésif, et on n'en parle plus.");
                default: return (o, "");
            }
        }

        /// <summary>Le récit d'un lieu dont les cartes disent déjà le prix et le gain : court.</summary>
        private static string PlaceStory(string place, string text)
        {
            switch (place)
            {
                case "peage": return "Un ange barre la route.";
                case "sacre": return "Une couronne, une seule. Elle hésite.";
                case "bras": return "Un billot, un linge propre. En échange d'un bras, chacun reçoit une relique et " + F.ArcanaGame.BrasUpgrades + " cartes améliorées.";
                case F.ArcanaGame.PrisonPlace: return "Une cellule libre. Si l'un de vous y entre, chacun des autres reçoit " + F.ArcanaGame.PrisonRelics + " reliques et " + F.ArcanaGame.PrisonUpgrades + " cartes améliorées.";
                default: return text;
            }
        }

        /// <summary>Au-dessus des cartes des héros : ce qui attend celui que la table désigne.</summary>
        private static (string title, string text) PlaceGroup(string place)
        {
            switch (place)
            {
                case "sacre": return ("Qui portera la couronne ?", "Il gagne " + F.ArcanaGame.SacreMaxHp + " PV max, un soin complet, " + F.ArcanaGame.SacreUpgrades + " cartes améliorées et une nouvelle carte");
                case "bras": return ("L'un de vous donne son bras", "Il n'a plus d'énergie un tour sur deux");
                case F.ArcanaGame.PrisonPlace: return ("Qui entre en prison ?", "Il se bat depuis sa cellule, sans son jeu");
                default: return ("", "");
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
                id = id, title = g.title, text = PlaceStory(g.placeId, g.text), mode = 0, rules = PlaceRule(g.placeId),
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
            // une réponse qui désigne un joueur est la carte de son héros ; ce qui l'attend se lit une fois, au-dessus
            (_sceneGroupTitle, _sceneGroupText) = PlaceGroup(g.placeId);
            _sceneHero = new Dictionary<int, string>();
            int firstHero = g.placeId == "sacre" || g.placeId == "bras" || g.placeId == F.ArcanaGame.PrisonPlace ? 0 : -1;
            if (firstHero >= 0)
                foreach (var kv in send)
                    if (kv.Key != 9 && kv.Value >= firstHero) _sceneHero[kv.Key] = ClassOf(f, kv.Value - firstHero);
            _sceneClick = FK.PlaceVote; _sceneSend = send; _sceneRevote = true;
            bool ok;
            try { ok = DrawScene(f, e); }
            finally { _sceneClick = FK.VoteEvent; _sceneSend = null; _sceneRevote = false; _sceneHero = null; _sceneGroupTitle = _sceneGroupText = ""; }
            if (!ok) return false;
            DebugMapSceneId = id;
            DebugGridTitle = Caps(g.title);
            DebugGridOptions = e.options.Count;
            return true;
        }

        private bool MapInfoScene(F.FlowView f, F.GridV g)
        {
            if (BriefStage(f, g)) return true;  // les deux pages de règles du début (CombatScreen.BriefStage.cs)
            if (CoupStage(f, g)) return true;   // Napoléon a vendu la couronne : la scène de théâtre (CombatScreen.CoupStage.cs)
            if (NewsStage(f, g)) return true;   // la Porte partie, la table détournée, les enveloppes, la Nuit (CombatScreen.NewsStage.cs)
            if (!MapScenes.TryGetValue(g.title, out string id)) return false;
            SceneSpec s = SceneOf(id);
            if (s == null || !SceneBack(_phase, s.Info)) return false;
            DebugMapSceneId = id; DebugSceneOn = true; DebugSceneId = id; DebugSceneObjets = 0;
            DebugGridTitle = Caps(g.title);
            SceneLayers(s, false);
            SceneStillPieces(_phase, s, true);
            SceneLayers(s, true);
            string mine = g.privateLine ?? "";   // ce que je suis seul à lire (« Le pacte » : j'ai signé, ou ma place est vendue) a sa feuille
            float by = ReportColumn(_phase, g.title, SceneLines(g.lines.Where(l => l != mine)), mine, "POUR TOI SEUL", true);
            if (g.acked) ReportWait(WaitFor(f), by);
            else
            {
                Button b = KitButton(_phase, "bouton_jaune", "CONTINUER", RpX, by, 300f, RpButton, 24f, UiKit.Ink, () => PlayFlow(FK.MapAck));
                DebugTarget("grid:ack", b.targetGraphic);
            }
            return true;
        }

        /// <summary>Les phrases d'un compte rendu, une par paragraphe.</summary>
        private static string SceneLines(IEnumerable<string> lines) => string.Join("\n", lines.Where(s => !string.IsNullOrEmpty(s)));

        /// <summary>Les pièces des réponses, posées sans étiquette ni clic (un compte rendu ou un avis). bob : elles se balancent encore.</summary>
        private void SceneStillPieces(Transform parent, SceneSpec s, bool bob)
        {
            foreach (SceneObjet so in s.objets) ScenePiece(parent, so, bob);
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
            if (notice.tiles != null && notice.tiles.Count > 0) return false;   // un avis en vignettes (l'entrée en prison) reste en vignettes
            SceneSpec s = SceneOf(id);
            if (s == null) return false;
            // un voile plein dessous : rien de l'écran d'en dessous ne se clique à travers le lieu
            Image veil = Img(_noticeLayer, "__aucun", "Voile");
            veil.sprite = null;
            veil.color = new Color(0.114f, 0.102f, 0.137f, 1f);
            PlaceTL(veil.rectTransform, -400, -400, StageW + 800, StageH + 800);
            veil.raycastTarget = true;
            if (!SceneBack(_noticeLayer, s.Info)) { UiKit.Clear(_noticeLayer); return false; }
            SceneStillLayers(_noticeLayer, s, false);
            SceneStillPieces(_noticeLayer, s, false);
            SceneStillLayers(_noticeLayer, s, true);
            ReportColumn(_noticeLayer, notice.title, SceneLines(notice.lines.Take(10)), null, null, false);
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
