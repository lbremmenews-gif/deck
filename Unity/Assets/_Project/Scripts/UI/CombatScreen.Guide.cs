using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Salem guide le premier joueur pendant la partie (demande de Loïc du 10 décembre) : à chaque situation nouvelle, une bulle dit
    /// quoi faire ; « COMPRIS » la range pour toujours, « NE PLUS M'AIDER » coupe le guide. Les textes, les places et le réglage :
    /// SalemGuide.cs. Ici : quelle bulle va avec ce que montre l'écran (GuideKey), et sa vie à l'écran (TickGuide).
    /// La bulle ne bloque rien : on peut jouer sans la lire. Elle se cache sous une fenêtre, la collection, le tableau d'enquête
    /// et la scène du pas. Une bulle restée quatre secondes à l'écran compte comme lue quand la situation passe.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private RectTransform _guideLayer, _guideBubble;
        private string _guideKey = "";
        private float _guideSince, _guideNextAt, _guideH;
        private const string GuideBye = "__au_revoir";
        private bool _guideTop;   // la bulle à l'écran est posée en haut (combat) : elle prend la bande du Lecteur

        /// <summary>Tests : la bulle à l'écran (vide : aucune).</summary>
        public string DebugGuideKey => _guideBubble != null ? _guideKey : "";

        /// <summary>La situation du moment qui a encore quelque chose à apprendre au joueur ; null : rien à dire.</summary>
        private string GuideKey()
        {
            F.FlowView f = Flow;
            if (_v == null || f == null || _v.over) return null;
            string First(params string[] keys)
            {
                foreach (string k in keys) if (k != null && !SalemGuide.Seen(k)) return k;
                return null;
            }
            switch ((F.FlowPhase)f.phase)
            {
                case F.FlowPhase.Bag:
                    return f.bag != null && f.bag.mine < 0 ? First("bagage") : null;
                case F.FlowPhase.Election:
                    return First(f.possessed ? "possede" : null, "election");
                case F.FlowPhase.Lantern:
                    if (f.grid == null) return null;
                    return First(f.possessed ? "possede" : null, f.grid.ballReady || f.grid.lantern >= 0 ? "boule_chef" : "boule_autres");
                case F.FlowPhase.GrandMap:
                    if (f.grid == null) return null;
                    return First(f.possessed ? "possede" : null, "carte", f.grid.totalSteps >= 1 ? "carte_hotel" : null);
                case F.FlowPhase.Place:
                    return First("lieu");
                case F.FlowPhase.Combat:
                {
                    F.CombatV c = f.combat;
                    if (c == null) return null;
                    if (c.iAmBoss) return First("melchisedech");
                    if (f.grid != null && f.grid.revelation) return null; // le combat de la Révélation a ses propres écrans
                    F.HeroV me = null;
                    foreach (F.HeroV h in c.heroes) if (h.id == c.myHero) me = h;
                    if (me == null || !me.alive || me.ended || c.announcing) return null;
                    bool stuck = c.energy <= 0 || !c.hand.Exists(k => k.playable);
                    // dans l'ordre : jouer une carte, lire les anges, finir son tour ; au tour suivant, les mots expliqués au survol
                    return First("combat_cartes", me.played >= 1 || stuck ? "combat_anges" : null, stuck ? "combat_fin" : null,
                        c.round >= 2 ? "combat_mots" : null);
                }
                case F.FlowPhase.Reward:
                    if (f.reward == null || f.reward.done) return null;
                    return First(f.reward.packSize > 1 ? "paquets" : "souvenir");
                case F.FlowPhase.Event:
                    return f.evt != null && f.evt.stage == 0 && f.evt.myVote == -2 ? First("evenement") : null;
                case F.FlowPhase.Hotel:
                    if (f.hotel == null || f.hotel.ready) return null;
                    return _hotelView == 1 ? First("bazar") : _hotelView == 0 ? First("hotel") : null;
                case F.FlowPhase.Trial:
                    return First("epreuve");
                case F.FlowPhase.Vigil:
                    return f.vigil != null && !f.vigil.ready ? First("veillee") : null;
                case F.FlowPhase.Tribunal:
                    if (f.tribunal == null) return null;
                    if (f.tribunal.stage == 0) return f.tribunal.deposed ? null : First("depositions");
                    return f.tribunal.myVote == -2 ? First("tribunal") : null;
                case F.FlowPhase.Council:
                    return First("conseil");
                default:
                    return null;
            }
        }

        /// <summary>À chaque image : la bulle qui va avec l'écran, son arrivée, sa respiration, sa sortie.</summary>
        private void TickGuide(float now)
        {
            if (_stage == null || _popup == null) return;
            bool hidden = _popupOpen || _colOpen || _colOnly || InputBlocked || DebugBoardOpen || _stepLayer != null || NoticeOpen;
            string key = SalemGuide.Enabled && !hidden ? GuideKey() : null;
            if (_guideBubble != null && _guideKey == GuideBye)
            {
                // l'au revoir de Salem : cinq secondes, ou « COMPRIS »
                if (hidden || now - _guideSince >= 5f) DropGuide();
            }
            else if (_guideBubble != null && key != _guideKey)
            {
                // la situation est passée : lue si la bulle a eu le temps d'être lue (cachée par une fenêtre : elle reviendra)
                if (!hidden && now - _guideSince >= 4f) SalemGuide.MarkSeen(_guideKey);
                DropGuide();
                _guideNextAt = now + 0.35f;
            }
            if (_guideBubble == null)
            {
                if (key == null || now < _guideNextAt) return;
                SalemGuide.Tip tip = SalemGuide.Get(key);
                if (tip == null) return;
                if (_guideLayer == null) _guideLayer = Layer("Salem");
                _guideKey = key; _guideSince = now;
                _guideBubble = SalemGuide.Build(_guideLayer, _art, tip, GuideOk, GuideOff, out _guideH);
                SalemGuide.Place(_guideBubble, tip, _guideH, StageW, StageH);
                _guideTop = !tip.bottom;
                Sfx.Varied("miaou", 0.35f, 0.08f);
            }
            // une bulle posée en haut (combat) prend la bande du Lecteur : sa phrase attend que la bulle s'en aille
            Narrator.Yield = _guideTop;
            // sous les fenêtres (menu Échap, deck), au-dessus de tout le reste de la partie
            _guideLayer.SetSiblingIndex(Mathf.Max(0, _popup.GetSiblingIndex() - 1));
            // la bulle arrive en grossissant un peu ; Salem respire
            float k = Mathf.Clamp01((now - _guideSince) / 0.18f);
            float s = 0.92f + 0.08f * (1f - (1f - k) * (1f - k));
            _guideBubble.localScale = new Vector3(s, s, 1f);
            RectTransform cat = SalemGuide.CatOf(_guideBubble);
            if (cat != null) cat.localScale = new Vector3(1f, 1f + 0.015f * Mathf.Sin(now * 2.2f), 1f);
        }

        private void DropGuide()
        {
            if (_guideBubble != null) DestroyNow(_guideBubble.gameObject);
            _guideBubble = null;
            _guideTop = false;
            Narrator.Yield = false;
        }

        /// <summary>« COMPRIS » : cette bulle ne reviendra plus ; la suivante arrive.</summary>
        private void GuideOk()
        {
            if (_guideKey != GuideBye) SalemGuide.MarkSeen(_guideKey);
            DropGuide();
            _guideNextAt = Now + 0.5f;
        }

        /// <summary>« NE PLUS M'AIDER » : Salem se tait. Il revient par le menu Échap.</summary>
        private void GuideOff()
        {
            SalemGuide.Tip from = SalemGuide.Get(_guideKey);
            SalemGuide.Wanted = false;
            DropGuide();
            if (from == null || _guideLayer == null) return;
            var bye = new SalemGuide.Tip { key = GuideBye, text = "Entendu, je me tais. Si tu changes d'avis : Échap, puis CONSEILS DE SALEM.", x = from.x, y = from.y, bottom = from.bottom };
            _guideKey = GuideBye; _guideSince = Now;
            _guideBubble = SalemGuide.Build(_guideLayer, _art, bye, DropGuide, null, out _guideH);
            SalemGuide.Place(_guideBubble, bye, _guideH, StageW, StageH);
            _guideTop = !bye.bottom;
        }

        /// <summary>Le réglage, dans le menu Échap : oui ou non, et « tout redire ».</summary>
        private void GuideMenuRow(RectTransform panel, float y)
        {
            TextMeshProUGUI l = Txt(panel, "CONSEILS DE SALEM", 20, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            Local(l.rectTransform, -200f, y, 240f, 40f);
            bool on = SalemGuide.Wanted;
            Button yes = KitButton(panel, on ? "onglet_jaune" : "onglet_creme", "OUI", 0, 0, 90, 50, 16, UiKit.Ink, () => { SalemGuide.Wanted = true; ShowMenuPopup(); });
            Center(yes, -5f, y);
            Button no = KitButton(panel, on ? "onglet_creme" : "onglet_jaune", "NON", 0, 0, 90, 50, 16, UiKit.Ink, () => { SalemGuide.Wanted = false; DropGuide(); ShowMenuPopup(); });
            Center(no, 90f, y);
            Button again = KitButton(panel, "onglet_creme", "TOUT REDIRE", 0, 0, 170, 50, 15, UiKit.Ink, () => { SalemGuide.Restart(); ClosePopup(); });
            Center(again, 230f, y);
        }
    }
}
