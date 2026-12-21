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
    /// Le Christ cosmique dans sa chambre, en plein écran (Loïc, 10 décembre au soir : « et l'event du christ cosmique ? », à traiter
    /// comme les Backrooms). Le lieu se dessine comme ceux des événements (Resources/Scenes/scene_christ.json, Docs/maquette-vfx/scenes/christ.js) :
    /// lui debout sur son lit à la flûte de Pan, l'auréole au bout de son fil, cinq singes en ronde à ses pieds ; la lucarne et sa longue-vue.
    /// Deux réponses, chacun pour soi, en secret (ArcanaGame.ResolveChrist) : ses mains (des PV) ou la lucarne (la vraie distance, pour soi seul).
    /// Puis le compte rendu sur la feuille de droite, la ligne « toi seul » dans un encadré, et CONTINUER.
    /// Caricature dessinée : jamais de nom ni de photo. Sans les images, l'écran de la carte reprend (GridPlaceZone, GridInfoZone).
    /// </summary>
    public sealed partial class CombatScreen
    {
        public const string ChristTitle = "Le Christ cosmique";

        /// <summary>Pour les tests : la chambre est à l'écran ; le compte rendu (après les choix) ; la ligne « toi seul » montrée.</summary>
        public bool DebugChristOn { get; private set; }
        public bool DebugChristInfo { get; private set; }
        public string DebugChristPrivate { get; private set; } = "";

        private bool DrawChrist(PlayerView v, F.FlowView f)
        {
            DebugChristOn = false; DebugChristInfo = false; DebugChristPrivate = "";
            F.GridV g = f.grid;
            if (g == null) return false;
            var phase = (F.FlowPhase)f.phase;
            bool place = phase == F.FlowPhase.Place && g.placeId == "christ";
            bool info = phase == F.FlowPhase.MapInfo && g.title == ChristTitle;
            if (!place && !info) return false;
            SceneSpec s = SceneOf("christ");
            if (s == null || s.layout != "objets") return false;
            int me = v.playerId;
            if (place)
            {
                // le vote du lieu, habillé comme un événement « chacun pour soi » : DrawScene pose le décor, les pièces, les étiquettes et la feuille
                var e = new F.EventV
                {
                    id = "christ", title = ChristTitle, text = g.text, mode = 1, personal = true, rules = F.ArcanaGame.ChristRules,
                    myVote = me >= 0 && me < g.votes.Count ? g.votes[me] : -2,
                    votedCount = g.votes.Count(x => x != -2),
                };
                string[] effects = { F.ArcanaGame.ChristBelieveText, F.ArcanaGame.ChristDoubtText };
                for (int i = 0; i < g.options.Count; i++)
                    e.options.Add(new F.OptionV { index = i, label = g.options[i], text = i < effects.Length ? effects[i] : "", allowed = true });
                _sceneClick = FK.PlaceVote;
                bool ok;
                try { ok = DrawScene(f, e); }
                finally { _sceneClick = FK.VoteEvent; }
                if (!ok) return false;
                DebugChristOn = true;
                ChristTune(g);
                return true;
            }
            // le compte rendu : le lieu reste, sans étiquettes ; la feuille de droite dit ce qui s'est passé
            if (!SceneBack(_phase, s.decor)) return false;
            DebugChristOn = true; DebugChristInfo = true;
            DebugSceneOn = true; DebugSceneId = "christ"; DebugSceneObjets = 0;
            SceneLayers(s, false);
            foreach (SceneObjet so in s.objets)
            {
                RectTransform holder = UiKit.Rect("Pièce " + so.option, _phase);
                Place(holder, so.x, so.y, so.w, so.h);
                Image im = Img(holder, so.sprite, "Pièce " + so.option);
                UiKit.Stretch(im.rectTransform);
                im.raycastTarget = false;
                if (im.sprite == null) im.enabled = false;
                if (so.bob != 0f)
                {
                    RectTransform irt = im.rectTransform; SceneObjet sso = so;
                    _mapAnim.Add((now, st) => { if (irt != null) irt.anchoredPosition = new Vector2(0f, -sso.bob * Mathf.Sin((now + sso.phase) * Mathf.PI * 2f / Mathf.Max(0.1f, sso.bobT))); });
                }
            }
            SceneLayers(s, true);
            string mine = g.privateLine ?? "";
            List<string> said = g.lines.Where(l => l != mine).ToList();
            float y = EventHeader(_phase, ChristTitle, string.Join("\n", said), null, 230f);
            if (mine.Length > 0)
            {
                y = RuleBox(_phase, mine, y, "TOI SEUL, PAR LA LUCARNE");
                DebugChristPrivate = mine;
            }
            if (g.acked) WaitLine(_phase, "En attente des autres…", Mathf.Min(y + 64f, 700f), 1310f, 700f);
            else
            {
                Button b = KitButton(_phase, "bouton_jaune", "CONTINUER", 1310f, Mathf.Min(y + 64f, 700f), 300f, 72f, 24f, UiKit.Ink, () => PlayFlow(FK.MapAck));
                DebugTarget("grid:ack", b.targetGraphic);
            }
            ChristTune(g);
            return true;
        }

        /// <summary>Sa flûte, une fois en arrivant dans la chambre (pas à chaque vue redessinée).</summary>
        private void ChristTune(F.GridV g)
        {
            string tune = g.floor + ":" + g.x + ":" + g.y;
            if (tune != _christTune) { _christTune = tune; Sfx.Play("flute", 0.5f, 1f, 0.3f); }
        }
    }
}
