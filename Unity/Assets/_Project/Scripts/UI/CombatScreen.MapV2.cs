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
    /// Carte du chapitre, interface v2 : une feuille posée sur le papier, on monte du départ (en bas) au gardien (en haut).
    /// Pendant le vote du chemin : panneau à gauche, écussons des votants sur les étapes. Hors vote, la même feuille s'ouvre
    /// par-dessus l'écran en cours avec C ou l'icône de la barre du haut.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const string MapOverlayName = "Carte du chapitre (C)";

        private void DrawMapV2(PlayerView v, F.FlowView f)
        {
            PaperBack(_phase);
            Image veil = Img(_phase, "__aucun", "Voile");
            veil.sprite = null;
            veil.color = new Color(0.114f, 0.102f, 0.137f, 0.16f);
            PlaceTL(veil.rectTransform, -60, -60, StageW + 120, StageH + 120);
            MapSheet(_phase, v, f, true);
        }

        /// <summary>La carte par-dessus l'écran en cours (C, ou l'icône de la carte) : la même feuille, sans le panneau de vote.</summary>
        private void ShowMapOverlay()
        {
            F.FlowView f = Flow;
            if (f != null && f.grid != null && f.grid.on) { ShowGridOverlay(); return; } // la grande carte : le plateau de 9 x 9 cases
            if (f == null || f.map == null || f.map.nodes.Count == 0) { ShowMapPopupOld(); return; }
            ClosePopup();
            _popupOpen = true;
            RectTransform root = UiKit.Rect(MapOverlayName, _popup);
            UiKit.Stretch(root);
            Image veil = Img(root, "__aucun", "Voile");
            veil.sprite = null;
            veil.color = new Color(0.114f, 0.102f, 0.137f, 0.62f);
            PlaceTL(veil.rectTransform, -200, 66, StageW + 400, StageH + 400);
            veil.raycastTarget = true;
            var vb = veil.gameObject.AddComponent<Button>();
            vb.transition = Selectable.Transition.None;
            vb.onClick.AddListener(ClosePopup);
            MapSheet(root, _v, f, false);
            TextMeshProUGUI hint = Txt(root, "C ou Échap pour refermer", 18, UiKit.Cream, false);
            Place(hint.rectTransform, 174, 600, 300, 30);
        }

        public void DebugMap(bool open) { if (open) ShowMapOverlay(); else ClosePopup(); }

        private bool MapOverlayOpen => _popupOpen && _popup != null && _popup.Find(MapOverlayName) != null;

        private static Vector2 NodePos(F.NodeV n, Dictionary<int, List<F.NodeV>> cols, int lastCol)
        {
            List<F.NodeV> col = cols[n.column];
            int j = col.IndexOf(n), k = col.Count;
            float x = 850f + (j - (k - 1) * 0.5f) * 280f + (n.column % 2 == 1 ? 26f : -18f);
            float y = 990f - 158f * n.column - (n.column == lastCol ? 14f : 0f);
            return new Vector2(x, y);
        }

        private void MapSheet(Transform parent, PlayerView v, F.FlowView f, bool vote)
        {
            // La feuille, et dedans la planche animée du chapitre à 50 %, calée à droite.
            Image sheet = Img(parent, "feuille_carte", "Feuille");
            PlaceTL(sheet.rectTransform, 340, 80, 1248, 1000);
            if (sheet.sprite == null) { sheet.color = UiKit.Cream; UiKit.InkOutline(sheet.gameObject, 5f); }
            sheet.raycastTarget = true;
            Texture2D mapSheet = _art != null ? _art.Decor("carte", f.chapterId) : null;
            if (mapSheet != null)
            {
                RectTransform clip = UiKit.Rect("Décor (masque)", parent);
                PlaceTL(clip, 362, 100, 1204, 960);
                clip.gameObject.AddComponent<RectMask2D>();
                SheetPlayer sp = SheetPlayer.Make(clip, "Décor de la carte", mapSheet);
                var ri = sp.GetComponent<RawImage>();
                ri.color = new Color(1f, 1f, 1f, 0.5f);
                float h = 960f, w = h * (mapSheet.width / 4f) / (mapSheet.height / 6f);
                var rt = (RectTransform)sp.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.sizeDelta = new Vector2(w, h);
                rt.anchoredPosition = new Vector2(490f, 0f);
            }

            var nodes = f.map.nodes.Where(n => n.kind != (int)F.NodeKind.Secret).ToList();
            var cols = new Dictionary<int, List<F.NodeV>>();
            foreach (F.NodeV n in nodes)
            {
                if (!cols.TryGetValue(n.column, out var l)) cols[n.column] = l = new List<F.NodeV>();
                l.Add(n);
            }
            foreach (var l in cols.Values) l.Sort((a, b) => a.row.CompareTo(b.row));
            int lastCol = cols.Count > 0 ? cols.Keys.Max() : 0;
            var pos = new Dictionary<int, Vector2>();
            foreach (F.NodeV n in nodes) pos[n.id] = n.x != 0f || n.y != 0f ? new Vector2(n.x, n.y) : NodePos(n, cols, lastCol);
            F.NodeV secret = f.map.nodes.FirstOrDefault(n => n.kind == (int)F.NodeKind.Secret);
            if (secret != null && f.map.secretRevealed) pos[secret.id] = secret.x != 0f || secret.y != 0f ? new Vector2(secret.x, secret.y) : new Vector2(1440f, 250f);
            var byId = f.map.nodes.ToDictionary(n => n.id);

            RectTransform paths = UiKit.Rect("Chemins", parent);
            UiKit.Stretch(paths);
            foreach (F.NodeV n in f.map.nodes)
                foreach (int m in n.next)
                {
                    if (!pos.ContainsKey(n.id) || !pos.ContainsKey(m) || !byId.TryGetValue(m, out F.NodeV to)) continue;
                    if (to.kind == (int)F.NodeKind.Secret) { Dashes(paths, pos[n.id], pos[m], new Color(0.25f, 0.24f, 0.27f, 0.75f)); continue; }
                    bool walked = (n.state == 1 || n.state == 2) && (to.state == 1 || to.state == 2);
                    bool offer = n.state == 2 && to.state == 3;
                    Color col = walked ? UiKit.Red : offer ? UiKit.Ochre : UiKit.Ink;
                    Dots(paths, pos[n.id], pos[m], col, walked || offer ? 13f : 7f, offer);
                }
            StrokeLayer(parent, sheet);

            bool canVote = vote && f.map.myVote < 0 && f.map.options.Count > 0;
            foreach (F.NodeV n in f.map.nodes)
            {
                if (!pos.TryGetValue(n.id, out Vector2 p)) continue;
                var kind = (F.NodeKind)n.kind;
                bool boss = kind == F.NodeKind.Boss, isSecret = kind == F.NodeKind.Secret;
                float r = boss ? 60f : isSecret ? 46f : 38f;
                int opt = vote ? f.map.options.IndexOf(n.id) : -1;
                if (n.state == 3)
                {
                    Image rays = Img(parent, "orbe_energie", "Rayons");
                    Place(rays.rectTransform, p.x, p.y, r * 3.5f, r * 3.5f);
                    if (vote && !canVote) rays.color = new Color(1, 1, 1, f.map.myVote == opt ? 1f : 0.35f);
                    _spinners.Add(rays.rectTransform);
                }
                Image node = Img(parent, isSecret ? "etape_zone_secrete" : "pastille_nombre", "Étape " + n.label);
                Place(node.rectTransform, p.x, p.y, r * 2f, r * 2f);
                if (!isSecret)
                {
                    node.color = n.state == 2 ? UiKit.Ochre : boss ? UiKit.Red : UiKit.Cream;
                    Image pic = Img(node.transform, boss ? "picto_oeil" : NodePicto(n.kind), "Picto");
                    if (boss) Local(pic.rectTransform, 0, 0, r * 1.3f, r * 0.85f);
                    else Local(pic.rectTransform, 0, 0, r, r);
                }
                if (n.state == 1 && !boss)
                {
                    Image strike = Img(node.transform, "__aucun", "Barré");
                    strike.sprite = null;
                    strike.color = UiKit.Red;
                    Local(strike.rectTransform, 0, 0, r * 2.1f, 5f);
                    strike.rectTransform.localEulerAngles = new Vector3(0, 0, 38f);
                }
                if (n.state == 3 && canVote && opt >= 0)
                {
                    int idx = opt;
                    MakeClickable(node, () => PlayFlow(FK.VotePath, idx));
                    _hoverables.Add((node.rectTransform, 1f, null));
                }
                // Patte levée : l'écusson de chaque votant en haut à droite de l'étape qu'il veut.
                if (opt >= 0)
                {
                    var voters = f.map.ballots.Where(b => b.option == opt).ToList();
                    for (int k = 0; k < voters.Count; k++)
                    {
                        Image s = Img(parent, "signe_" + ClassOf(f, voters[k].player), "Votant");
                        Place(s.rectTransform, p.x + r * 0.85f + k * 30f, p.y - r * 0.85f, 42, 42);
                    }
                }
                // Étape actuelle : les quatre petites cartes des héros, à sa gauche.
                if (n.state == 2)
                {
                    int i = 0;
                    foreach (F.SeatV s in f.seats)
                    {
                        float cx = p.x - r - 26f - 44f + (i % 2) * 42f, cy = p.y - 32f + (i / 2) * 64f;
                        MiniOn(parent, s.player, new Vector2(cx, cy), 38f, 0f);
                        i++;
                    }
                }
            }

            if (!_handFalling) MapHand(parent, f, pos); else _mapPos = pos;
            // La légende, à droite.
            Image leg = Img(parent, "legende_carte", "Légende");
            PlaceTL(leg.rectTransform, 1618, 290, 280, 460);
            if (leg.sprite == null) { leg.color = UiKit.Cream; UiKit.InkOutline(leg.gameObject, 4f); }
            TextMeshProUGUI lt = Txt(parent, "LÉGENDE", 23, UiKit.Ink, true, TextAlignmentOptions.Center, 7);
            Place(lt.rectTransform, 1758, 342, 260, 34);
            var rows = new List<(string picto, string name)>
            {
                ("picto_epee", "Combat"), ("picto_crane", "Élite"), ("picto_inconnu", "Mystère"), ("picto_coeur", "Carole Hotel"), ("picto_oeil", "Gardien")
            };
            if (f.map.secretRevealed && !string.IsNullOrEmpty(f.map.secretName)) rows.Add(("etape_zone_secrete", f.map.secretName));
            for (int i = 0; i < rows.Count; i++)
            {
                float y = 404f + i * 56f;
                Image pi = Img(parent, rows[i].picto, "Légende " + rows[i].name);
                Place(pi.rectTransform, 1674, y, 34, rows[i].picto == "picto_oeil" ? 22 : 34);
                TextMeshProUGUI nt = Txt(parent, rows[i].name, 21, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                // un nom long (« La Fabrique de Nuages ») passe sur deux lignes au lieu de sortir du papier
                PlaceTL(nt.rectTransform, 1706, y - 25, 168, 50);
                nt.textWrappingMode = TextWrappingModes.Normal; nt.lineSpacing = -12f;
                nt.enableAutoSizing = true; nt.fontSizeMin = 13; nt.fontSizeMax = 21;
            }

            if (!vote) return;
            // Le panneau du vote, à gauche sous les lignes des joueurs.
            Image box = Img(parent, "panneau_chemin", "Vote du chemin");
            PlaceTL(box.rectTransform, 24, 288, 300, 244);
            if (box.sprite == null) { box.color = UiKit.Cream; UiKit.InkOutline(box.gameObject, 4f); }
            TextMeshProUGUI vt = Txt(parent, canVote ? "CHOISISSEZ\nLE CHEMIN" : "TA PATTE\nEST LEVÉE", 23, UiKit.Ink, true, TextAlignmentOptions.Center, 6);
            Place(vt.rectTransform, 174, 352, 260, 66);
            vt.lineSpacing = -8f;
            TextMeshProUGUI vs = Txt(parent, "Clique une étape qui brille.\nEn cas d'égalité, le sort décide.", 18, UiKit.Ink, false, TextAlignmentOptions.Center);
            Place(vs.rectTransform, 174, 428, 248, 54);
            vs.textWrappingMode = TextWrappingModes.NoWrap; vs.enableAutoSizing = true; vs.fontSizeMin = 12; vs.fontSizeMax = 18; // de l'air avant les bords du panneau
            TextMeshProUGUI vc = Txt(parent, "Votes : " + f.map.votedCount + " / " + f.playerCount, 22, UiKit.Ink, true, TextAlignmentOptions.Center);
            Place(vc.rectTransform, 174, 486, 260, 32);
            DrawHowToDraw(parent, f);
        }

        private void MiniOn(Transform parent, int player, Vector2 p, float w, float rot)
        {
            Texture2D tex = _art != null ? _art.HeroCard(SeatClass(player), out _) : null;
            RectTransform hr = UiKit.Rect("Héros " + SeatName(player), parent);
            Place(hr, p.x, p.y, w, w * 1.5625f);
            hr.localEulerAngles = new Vector3(0, 0, rot);
            var ri = hr.gameObject.AddComponent<RawImage>();
            ri.texture = tex;
            ri.raycastTarget = false;
            if (tex == null) ri.color = UiKit.Muted;
            UiKit.InkOutline(hr.gameObject, 2f);
        }

        /// <summary>Pointillés d'un rond à l'autre, sans passer sous les ronds ; les chemins ouverts défilent doucement.</summary>
        private void Dots(Transform parent, Vector2 a, Vector2 b, Color color, float size, bool moving)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 1f) return;
            Vector2 u = d / len;
            Vector2 a2 = a + u * 44f, b2 = b - u * 44f;
            float l2 = (b2 - a2).magnitude;
            float step = size * 2.3f;
            int n = Mathf.Max(1, Mathf.FloorToInt(l2 / step));
            var dots = new List<RectTransform>();
            for (int i = 0; i <= n; i++)
            {
                Image dot = Img(parent, "visee_point", "Point");
                dot.color = color;
                Vector2 p = Vector2.Lerp(a2, b2, i / (float)n);
                Place(dot.rectTransform, p.x, p.y, size, size);
                dots.Add(dot.rectTransform);
            }
            if (!moving) return;
            _mapAnim.Add((now, st) =>
            {
                float k = Mathf.Repeat(st * 0.6f, 1f);
                for (int i = 0; i < dots.Count; i++)
                {
                    if (dots[i] == null) return;
                    Vector2 p = Vector2.Lerp(a2, b2, Mathf.Clamp01((i + k) / (n + 1f)));
                    dots[i].anchoredPosition = new Vector2(p.x, -p.y);
                }
            });
        }

        private void Dashes(Transform parent, Vector2 a, Vector2 b, Color color)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            Vector2 u = d / Mathf.Max(1f, len);
            float ang = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg;
            for (float s = 50f; s < len - 50f; s += 44f)
            {
                Image dash = Img(parent, "__aucun", "Tiret");
                dash.sprite = null;
                dash.color = color;
                Vector2 p = a + u * s;
                Place(dash.rectTransform, p.x, p.y, 22, 4);
                dash.rectTransform.localEulerAngles = new Vector3(0, 0, ang);
            }
        }
    }
}
