using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// L'Assaut général, sous chaque ange : quatre cases (Crapaud, Serpent, Hibou, Rat ; seulement les classes à la table), pleines à la
    /// couleur de la classe quand ce héros a marqué l'ange, un cercle vide sinon ; dessous, en petit, « manque : … ». Quand il n'en manque
    /// qu'un, sa case bat et son nom est à sa couleur (« il ne manque que toi »). Survol : la bulle du lexique « grand_arcane ».
    /// Repères : Docs/maquette-vfx/README.md, « Assaut général, familiers, la Main de Dieu, trésors ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        private static readonly string[] AssaultOrder = { "crapaud", "serpent", "hibou", "rat" };

        /// <summary>Pour le test : le texte « manque : … » du premier ange vivant.</summary>
        public string DebugAssaultLine = "";
        public int DebugAssaultCases;

        /// <summary>
        /// La ligne GrandArcane (hit « assaut », targetId = l'ange) : la planche touche_assaut sur sa carte, impact à l'image 3 ;
        /// à l'impact, les cases pleines se vident (Feel fait la secousse et les mots). Rend l'heure de l'impact.
        /// </summary>
        private float AssaultFx(EventLine l, float at)
        {
            if (string.IsNullOrEmpty(l.hit) || !_unitsById.TryGetValue(l.targetId, out UnitW uw) || !uw.monster) return at;
            float impact = at + HitImpact / HitFps;
            DebugAssaultImpactAt = impact;
            SpawnHit(l.hit, l.targetId, at);
            int target = l.targetId;
            _assaultHold[target] = impact + 0.4f;
            At(impact, () =>
            {
                DebugLastHeroHitAt = Now; DebugLastHeroHit = l.hit;
                if (!_unitsById.TryGetValue(target, out UnitW u) || u.root == null) return;
                u.recoilStart = Now; u.recoilAmp = 34f; u.recoilLife = 6f / 15f;
                u.squashStart = Now; u.squashX = -0.12f; u.squashY = 0.09f; u.squashLife = 6f / 15f;
                Transform row = u.root.Find("Assaut général");
                if (row == null) return;
                foreach (Transform cell in row)
                {
                    Transform full = cell.Find("Pleine");
                    if (full == null) continue;
                    var rt = (RectTransform)full;
                    var fx = new Fx { rt = rt, t0 = Now, life = 0.35f };
                    fx.tick = (ff, t) => { if (rt == null) return; float s = Mathf.Clamp01(1f - t / 0.3f); rt.localScale = new Vector3(s, s, 1f); };
                    _fxList.Add(fx);
                }
            });
            DebugAssaultFx++;
            return impact;
        }
        public int DebugAssaultFx;
        public float DebugAssaultImpactAt = -10f;

        /// <summary>Pour le test : rejoue une ligne GrandArcane (hit « assaut ») sur le premier ange vivant.</summary>
        public bool DebugAssault()
        {
            F.FoeV foe = _v != null && _v.hasFlow && _v.flow != null && _v.flow.combat != null ? _v.flow.combat.foes.FirstOrDefault(x => x.alive) : null;
            if (foe == null) return false;
            Animate(new[] { new EventLine { kind = "GrandArcane", hit = "assaut", targetId = foe.id, text = "" } });
            return true;
        }
        private readonly Dictionary<int, float> _assaultHold = new Dictionary<int, float>();

        private static string ShortName(string n) { n = n ?? ""; foreach (string a in new[] { "Le ", "La ", "L'" }) if (n.StartsWith(a)) return n.Substring(a.Length); return n; }

        private void AssaultRow(UnitW uw, F.FoeV foe, F.FlowView f)
        {
            // un Assaut en cours sur cet ange : garder les cases pleines jusqu'à ce qu'elles se vident à l'impact
            if (_assaultHold.TryGetValue(foe.id, out float hold) && Now < hold && uw.root.Find("Assaut général") != null) return;
            DestroyChildren(uw.root, "Assaut général");
            if (!foe.alive || foe.tagged == null || foe.tagged.Count < 4 || f.combat == null) return;
            var present = new HashSet<string>(f.combat.heroes.Select(h => h.classId));
            var idx = Enumerable.Range(0, 4).Where(k => present.Contains(AssaultOrder[k])).ToList();
            if (idx.Count == 0) return;
            float barY = uw.h * 0.5f + 26f;
            RectTransform row = UiKit.Rect("Assaut général", uw.root);
            Local(row, 0, barY + 76f, 200f, 52f);
            Image hover = Img(row, "__aucun", "Survol"); hover.sprite = null; hover.color = new Color(1, 1, 1, 0.004f);
            hover.canvasRenderer.cullTransparentMesh = false;
            Local(hover.rectTransform, 0, 0, 200f, 52f);
            TipOnWord(row, "grand_arcane");
            var missing = foe.assaultMissing.Select(id => f.combat.heroes.FirstOrDefault(h => h.id == id)).Where(h => h != null).ToList();
            bool lastOne = missing.Count == 1;
            const float d = 22f, step = 30f;
            float x0 = -(idx.Count - 1) * step * 0.5f;
            for (int j = 0; j < idx.Count; j++)
            {
                int k = idx[j];
                string cls = AssaultOrder[k];
                Color col = ClassInk(cls);
                float x = x0 + j * step;
                RectTransform cell = UiKit.Rect("Case " + cls, row);
                Local(cell, x, -12f, d, d);
                if (foe.tagged[k])
                {
                    Image rim = Img(cell, "pastille_nombre", "Bord"); rim.color = UiKit.Ink; Local(rim.rectTransform, 0, 0, d, d);
                    Image dot = Img(cell, "pastille_nombre", "Pleine"); dot.color = col; Local(dot.rectTransform, 0, 0, d - 4f, d - 4f);
                }
                else
                {
                    Image rim = Img(cell, "pastille_nombre", "Cercle"); rim.color = UiKit.Ink; Local(rim.rectTransform, 0, 0, d, d);
                    Image hole = Img(cell, "pastille_nombre", "Vide"); hole.color = UiKit.Hex(0xefe6d2); Local(hole.rectTransform, 0, 0, d - 5f, d - 5f);
                    if (lastOne && missing[0].classId == cls)
                    {
                        // la case qui manque bat
                        var fx = new Fx { rt = cell, t0 = Now, life = 1e6f };
                        fx.tick = (ff, t) => { if (cell == null) return; float s = 1f + 0.22f * Mathf.Max(0f, Mathf.Sin(t * 7f)); cell.localScale = new Vector3(s, s, 1f); };
                        _fxList.Add(fx);
                    }
                }
                foreach (Graphic g in cell.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            }
            DebugAssaultCases = idx.Count;
            string line;
            if (missing.Count == 0) line = "";
            else if (lastOne)
            {
                F.HeroV m = missing[0];
                string hex = ColorUtility.ToHtmlStringRGB(ClassInk(m.classId));
                line = _v != null && m.player == _v.playerId ? "<color=#" + hex + "><b>il ne manque que toi</b></color>" : "il ne manque que <color=#" + hex + "><b>" + ShortName(m.name) + "</b></color>";
            }
            // personne n'a encore marqué cet ange : les cases vides suffisent, pas de liste des quatre noms sous chaque ange
            else line = idx.Any(k => foe.tagged[k]) ? "manque : " + string.Join(", ", missing.Select(h => ShortName(h.name))) : "";
            if (line.Length > 0)
            {
                TextMeshProUGUI t = Txt(row, line, 13, UiKit.Ink, false, TextAlignmentOptions.Center);
                t.outlineWidth = 0.2f; t.outlineColor = UiKit.Cream;
                Local(t.rectTransform, 0, 16f, uw.w + 6f, 22f);
                t.enableAutoSizing = true; t.fontSizeMin = 9; t.fontSizeMax = 13;
                t.raycastTarget = false;
            }
            if (DebugAssaultLine.Length == 0 || foe == f.combat.foes.FirstOrDefault(x => x.alive)) DebugAssaultLine = System.Text.RegularExpressions.Regex.Replace(line, "<.*?>", "");
        }
    }
}
