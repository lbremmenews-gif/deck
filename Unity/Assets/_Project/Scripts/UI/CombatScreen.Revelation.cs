using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// La Révélation (demande de Loïc du 9 décembre ; règles : ArcanaGame.Map.cs, GridReveal). Une fois par partie, en plein combat,
    /// le possédé peut se révéler : il passe du côté des anges et combat la table sous sa forme démoniaque.
    /// À l'écran :
    ///  - chez le possédé seulement, un bouton rouge « SE RÉVÉLER » sous « ONGLET SOMBRE », tant que la règle le permet (grid.canReveal).
    ///    Le geste ne se reprend pas : il faut cliquer deux fois (« SÛR ? RECLIQUE », quatre secondes).
    ///  - chez tous, le bandeau sombre « … SE RÉVÈLE » (le même que « Quelque chose d'horrible va se passer »), à la ligne « revelation ».
    ///  - pendant ce combat, la carte tenue par le révélé est sa forme démoniaque (Resources/CardFlips/flip_&lt;classe&gt;_demon :
    ///    arcane XV, ciel rouge, cornes, yeux fendus) à la place du portrait de Melchisédech.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private RectTransform _revealBtn;
        private TextMeshProUGUI _revealT;
        private float _revealArmedAt = -10f;
        private const float RevealArm = 4f;
        private string _demonClass = "";
        private static readonly Dictionary<string, Texture2D> DemonSheets = new Dictionary<string, Texture2D>();

        /// <summary>Pour le test : le bouton est-il à l'écran, son texte, les clics reçus, les bandeaux joués, la planche démoniaque posée.</summary>
        public bool DebugRevealButton => _revealBtn != null;
        public string DebugRevealLabel => _revealT != null ? _revealT.text : "";
        public int DebugRevealClicks, DebugRevealSent, DebugRevelations;
        public string DebugDemonSheet = "";
        public void DebugRevealClick() => OnRevealClick();
        private RectTransform _revealLocked;
        /// <summary>Pour le test : le bouton éteint du premier étage (« RÉVÉLER : ÉTAGE 2 »).</summary>
        public bool DebugRevealLocked => _revealLocked != null;

        private static bool InRevelation(F.FlowView f) => f != null && f.grid != null && f.grid.on && f.grid.revelation;

        /// <summary>
        /// La bulle du bouton SE RÉVÉLER : ce que le possédé risque et ce qu'il gagne. Depuis le 11 décembre, perdre ce combat
        /// donne un trophée à chacun de ses vainqueurs : il doit le savoir avant de cliquer (CombatScreen.Trophy.cs).
        /// </summary>
        public string RevealTipText()
        {
            string stake = TrophyStake();
            return "Une seule fois dans la partie. Tu quittes la table et tu prends la place des anges, sous ta forme démoniaque, avec les cartes de Melchisédech. "
                + "Si tu gagnes ce combat, la partie est finie : tu l'emportes. Si tu le perds, tu reviens avec ton jeu du premier jour, "
                + (stake.Length > 0 ? stake + ", " : "") + "et Melchisédech entre dans l'un de vous, au hasard.";
        }

        /// <summary>À chaque vue : le bouton du possédé, et la ligne « revelation » qui lance le bandeau.</summary>
        private void SyncReveal(PlayerView v, F.FlowView f, IReadOnlyList<EventLine> newLines)
        {
            bool can = v != null && f != null && v.phase == "Combat" && !v.over && f.grid != null && f.grid.on && f.grid.canReveal;
            // Loïc, 11 déc. (bêta n° 4) : « on ne peut plus se révéler ». Au premier étage la règle l'interdit (retour des bêta-testeurs du 9 déc.),
            // et rien ne le disait : le possédé voit maintenant le bouton éteint, avec l'étage où il s'allume.
            bool later = !can && v != null && f != null && v.phase == "Combat" && !v.over && f.possessed && f.seats.Count >= 3 && f.grid != null && f.grid.on
                && !f.grid.revelation && !f.combat.final && f.grid.floor < F.ArcanaGame.RevealFirstFloor && f.grid.floors > F.ArcanaGame.RevealFirstFloor;
            if (!later)
            {
                if (_revealLocked != null) { DestroyNow(_revealLocked.gameObject); _revealLocked = null; }
            }
            else if (_revealLocked == null)
            {
                string floor = (F.ArcanaGame.RevealFirstFloor + 1).ToString();
                Button off = KitButton(_banner, "bouton_rouge", "RÉVÉLER : ÉTAGE " + floor, 1806, 156, 196, 44, 13, UiKit.Cream, null);
                off.interactable = false;
                _revealLocked = (RectTransform)off.transform;
                _revealLocked.name = "Se révéler (plus tard)";
                _revealLocked.gameObject.AddComponent<CanvasGroup>().alpha = 0.85f;
                TipOnText(_revealLocked, "Se révéler : à l'étage " + floor,
                    "Tu ne peux pas encore quitter la table. À partir de l'étage " + floor + ", ce bouton s'allume pendant les combats : une seule fois dans la partie, tu prends la place des anges, sous ta forme démoniaque.");
            }
            if (!can)
            {
                if (_revealBtn != null) { DestroyNow(_revealBtn.gameObject); _revealBtn = null; _revealT = null; }
                _revealArmedAt = -10f;
            }
            else if (_revealBtn == null)
            {
                // sous « ONGLET SOMBRE » (1806, 104) : le coin haut droit du combat est libre, au-dessus des bulles des anges
                Button b = KitButton(_banner, "bouton_rouge", "SE RÉVÉLER", 1806, 156, 196, 44, 13, UiKit.Cream, OnRevealClick);
                _revealBtn = (RectTransform)b.transform;
                _revealBtn.name = "Se révéler";
                _revealT = b.GetComponentInChildren<TextMeshProUGUI>();
                DebugTarget("reveal", b.targetGraphic);
                TipOnText(_revealBtn, "Se révéler", RevealTipText());
            }
            if (newLines == null) return;
            foreach (EventLine l in newLines)
            {
                if (l.kind != "revelation") continue;
                string said = l.text ?? "";
                int dot = said.IndexOf('.');
                string banner = dot > 0 ? said.Substring(0, dot) : "Le possédé se révèle";
                DebugRevelations++;
                // le film de la Révélation (une version par héros) passe d'abord ; le bandeau et le son viennent à sa fin
                if (RevelationFilm(f, () => { OmenShow(banner); Sfx.Play("tribunal", 0.8f, 0.8f); })) return;
                OmenShow(banner);
                Sfx.Play("tribunal", 0.8f, 0.8f);
                return;
            }
        }

        private void OnRevealClick()
        {
            DebugRevealClicks++;
            if (_revealBtn == null) return;
            if (Now - _revealArmedAt <= RevealArm)
            {
                // deuxième clic : c'est dit
                _revealArmedAt = -10f;
                DebugRevealSent++;
                PlayFlow(FK.Reveal);
                return;
            }
            _revealArmedAt = Now;
            if (_revealT != null) _revealT.text = "SÛR ? RECLIQUE";
            float armed = _revealArmedAt;
            _fezAnim.Add(now =>
            {
                if (_revealBtn == null || _revealArmedAt != armed) return false;
                if (now - armed <= RevealArm) return true;
                _revealArmedAt = -10f;
                if (_revealT != null) _revealT.text = "SE RÉVÉLER";
                return false;
            });
        }

        /// <summary>Avant de poser les cartes : la classe du révélé, si le combat en cours est celui de la Révélation.</summary>
        private void SyncDemon(PlayerView v)
        {
            _demonClass = "";
            F.FlowView f = v != null && v.hasFlow ? v.flow : null;
            if (!InRevelation(f) || f.grid.revealer < 0) return;
            F.SeatV s = f.seats.FirstOrDefault(x => x.player == f.grid.revealer);
            if (s != null) _demonClass = (s.classId ?? "").ToLowerInvariant();
        }

        /// <summary>Pour le test : ce qui est dessiné par-dessus la carte du révélé (Graphic actif et visible qui couvre son centre et passe après elle).</summary>
        public string DebugDemonCover()
        {
            UnitW d = _unitsById.Values.FirstOrDefault(u => u.key.Contains(":demon:"));
            if (d == null || d.card == null) return "pas de carte démoniaque";
            Vector3 c = d.card.rectTransform.TransformPoint(d.card.rectTransform.rect.center);
            Graphic[] all = _root.GetComponentsInChildren<Graphic>(false);
            int me = System.Array.IndexOf(all, d.card);
            var over = new List<string>();
            for (int i = me + 1; i < all.Length; i++)
            {
                Graphic g = all[i];
                if (!g.enabled || g.color.a < 0.05f || g.canvasRenderer.GetInheritedAlpha() < 0.05f) continue;
                Vector3 lp = g.rectTransform.InverseTransformPoint(c);
                if (!g.rectTransform.rect.Contains(new Vector2(lp.x, lp.y))) continue;
                over.Add((g.transform.parent != null ? g.transform.parent.name + "/" : "") + g.name + " a" + (g.color.a * g.canvasRenderer.GetInheritedAlpha()).ToString("0.00"));
            }
            // les autres toiles (effets, juice) : tout ce qui couvre le même point de l'écran
            Canvas cv = d.card.canvas;
            Camera cam = cv != null && cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.worldCamera : null;
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, c);
            foreach (Graphic g in Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None))
            {
                if (g.transform.IsChildOf(_root) || !g.enabled || !g.gameObject.activeInHierarchy || g.color.a < 0.05f || g.canvasRenderer.GetInheritedAlpha() < 0.05f) continue;
                Canvas gc = g.canvas;
                Camera gcam = gc != null && gc.renderMode != RenderMode.ScreenSpaceOverlay ? gc.worldCamera : null;
                if (!RectTransformUtility.RectangleContainsScreenPoint(g.rectTransform, sp, gcam)) continue;
                over.Add("[" + (gc != null ? gc.name : "?") + "] " + (g.transform.parent != null ? g.transform.parent.name + "/" : "") + g.name);
            }
            return over.Count == 0 ? "rien" : string.Join(" · ", over.Take(14));
        }

        /// <summary>La carte « &lt;nom&gt;, révélé » prend la forme démoniaque de sa classe ; les autres cartes : rien.</summary>
        private string DemonFor(UnitView u, string kind)
        {
            if (kind != "m" || _demonClass.Length == 0 || u == null) return "";
            return (u.name ?? "").EndsWith(", révélé") ? _demonClass : "";
        }

        private static Texture2D DemonSheet(string cls)
        {
            if (string.IsNullOrEmpty(cls)) return null;
            if (!DemonSheets.TryGetValue(cls, out Texture2D t) || t == null) { t = Resources.Load<Texture2D>("CardFlips/flip_" + cls + "_demon"); DemonSheets[cls] = t; }
            return t;
        }
    }
}
