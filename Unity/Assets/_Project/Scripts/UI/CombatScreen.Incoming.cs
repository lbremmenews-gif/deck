using System.Collections.Generic;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    // Confort (21 décembre, Loïc : « plus de quality of life pour les joueurs ») : au-dessus de ma carte, ce que les coups annoncés des
    // anges vont me coûter si rien ne change : « −7 PV » (coups qui me visent ou visent toute la table, moins mon Armure), ou
    // « Ton Armure tient ». Un « ? » quand on ne peut pas tout compter (intention cachée, un allié me couvre, je couvre les autres) ;
    // la bulle au survol dit le détail. Le mouton de « MAnon » prend le premier coup : il n'est pas compté. Rien quand aucun coup ne me vise, quand je suis enfermé ou à terre, ou que mon tour est fini.
    public sealed partial class CombatScreen
    {
        private TextMeshProUGUI _incomingT;
        private Image _incomingPaper;   // un petit papier derrière : le rouge se perdait sur la grange et sur les harpes du décor (24 décembre)
        /// <summary>Pour l'essai : le texte montré au-dessus de ma carte (vide : rien), et le total des coups compté.</summary>
        public string DebugIncoming => _incomingT != null && _incomingT.gameObject.activeSelf ? _incomingT.text : "";
        public int DebugIncomingTotal;
        private string _incomingTip = "", _incomingSheep = "";

        private void UpdateIncoming(PlayerView v)
        {
            F.CombatV c = v != null && v.hasFlow && v.flow != null ? v.flow.combat : null;
            UnitW me = null;
            foreach (UnitW u in _unitsById.Values) if (u.mine && u.hero && !u.dead) { me = u; break; }
            F.HeroV hv = null;
            if (c != null && v.myUnitId >= 0) foreach (F.HeroV h in c.heroes) if (h.id == v.myUnitId) { hv = h; break; }
            int total = 0, spared = 0; bool unsure = false, sheep = hv != null && hv.statuses.Exists(s => s.id == "mouton");
            if (c != null && hv != null && hv.alive && hv.jailed == 0 && !hv.cell)
            {
                foreach (F.FoeV f in c.foes)
                {
                    if (!f.alive) continue;
                    foreach (F.IntentV it in f.intents)
                    {
                        if (it.hidden || it.kind == "inconnu") { unsure = true; continue; }
                        bool mine = it.kind == "attaque" && it.target == hv.id, all = it.kind == "attaque_tous";
                        if (it.kind == "attaque" && it.target != hv.id && hv.taunt) unsure = true; // je couvre un allié : son coup peut m'arriver
                        if (!mine && !all || it.value <= 0) continue;
                        int hits = Mathf.Max(1, it.hits); if (sheep) { sheep = false; spared = it.value; hits--; }
                        total += it.value * hits;
                    }
                }
                if (hv.guardedBy >= 0) unsure = true;
            }
            DebugIncomingTotal = total;
            // revue PC 34 : la Main de Dieu en « inconnu » seule donnait 0 et rien ; un « ? » seul le dit
            bool show = me != null && me.root != null && hv != null && (total > 0 || spared > 0 || unsure) && !v.endedTurn;
            _incomingMe = show ? me : null;
            _incomingLift = hv != null && hv.shown ? HandSignH + 12f : 0f;   // la Main me vise : son étiquette tient le haut de ma carte
            if (!show) { HideIncoming(); return; }
            if (_incomingT == null)
            {
                _incomingPaper = GridBox(_units, new Color(UiKit.Cream.r, UiKit.Cream.g, UiKit.Cream.b, 0.92f), "Papier des coups attendus");
                _incomingPaper.raycastTarget = false;
                Outline edge = _incomingPaper.gameObject.AddComponent<Outline>();
                edge.effectColor = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.8f);
                edge.effectDistance = new Vector2(1.5f, -1.5f);
                _incomingT = Txt(_units, "", 21, UiKit.Ink, true, TextAlignmentOptions.Center);
                _incomingT.name = "Coups attendus";
                _incomingT.raycastTarget = true;
                TipOn(_incomingT.rectTransform, () =>
                {
                    var says = new List<F.KeywordV> { new F.KeywordV { id = "", name = "Coups attendus", text = _incomingTip, classId = "" } };
                    if (_incomingSheep.Length > 0) says.Add(new F.KeywordV { id = "", name = "Mouton", text = _incomingSheep, classId = "" });
                    return says;
                }, false);
            }
            int loss = Mathf.Max(0, total - Mathf.Max(0, hv.armor));
            string q = unsure ? " ?" : "";
            bool fleece = total == 0 && spared > 0 && !unsure;   // tout est pour le mouton
            _incomingT.text = fleece ? "C'est pour ton mouton" : total == 0 ? "?" : loss > 0 ? "<color=#a8321f>−" + loss + " PV</color>" + q : "Ton Armure tient" + q;
            _incomingSheep = spared > 0 && !fleece ? "Le premier coup annoncé (" + spared + ") est pour ton mouton : il n'est pas compté." : "";
            if (fleece) _incomingTip = "Le seul coup annoncé contre toi (" + spared + ") est pour ton mouton. Il dit que c'est prévu.";
            else if (total == 0) _incomingTip = "On ne sait pas encore ce qui va te frapper : une intention est cachée.";
            else _incomingTip = "Les coups annoncés qui te visent ou visent toute la table : " + total + (hv.armor > 0 ? ", moins ton Armure (" + hv.armor + ")" : "") + ". "
                + (loss > 0 ? "Tu perdrais " + loss + " PV si rien ne change." : "Ton Armure les arrête tous.")
                + (unsure ? " Le « ? » : une intention est cachée, ou quelqu'un encaisse à la place d'un autre ; le compte peut changer." : "");
            _incomingT.gameObject.SetActive(true);
            _incomingPaper.gameObject.SetActive(true);
            _incomingPaper.transform.SetAsLastSibling();
            _incomingT.transform.SetAsLastSibling();
            TickIncoming();
        }

        /// <summary>L'étiquette entière, texte et papier : à la fin d'un combat, le papier restait seul, vide, au-dessus de ma carte.</summary>
        private void HideIncoming()
        {
            if (_incomingT == null) return;
            _incomingT.gameObject.SetActive(false);
            _incomingPaper.gameObject.SetActive(false);
        }

        private UnitW _incomingMe;
        private float _incomingLift;

        /// <summary>À chaque image : le texte suit le haut de ma carte, même quand elle monte en surbrillance (revue PC 34).</summary>
        private void TickIncoming()
        {
            if (_incomingT == null || !_incomingT.gameObject.activeSelf || _incomingMe == null) return;
            UnitW me = _incomingMe;
            float top = me.center.y - me.h * 0.5f;
            if (me.body != null) top = Mathf.Min(top, StageRectOf(me.body).yMin);
            Place(_incomingT.rectTransform, me.center.x, top - 30f - _incomingLift, 240f, 30f);
            Place(_incomingPaper.rectTransform, me.center.x, top - 30f - _incomingLift, _incomingT.preferredWidth + 22f, 30f);
        }
    }
}
