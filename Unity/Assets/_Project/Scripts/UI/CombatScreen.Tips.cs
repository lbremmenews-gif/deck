using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using KW = Deck.Rules.Flow.KeywordV;
using Glossary = Deck.Rules.Flow.FlowGlossary;

namespace Deck.UI
{
    /// <summary>
    /// Bulles des mots-clés : au survol d'une carte (main, souvenirs, comptoir, deck), ses mots s'expliquent à côté ;
    /// au survol d'une icône d'état (Armure, Force, Affaibli, Marques…), d'un cierge, de la Dîme ou de la règle d'un ange, la même bulle.
    /// Repères : Docs/maquette-vfx/README.md, « Bulles des mots-clés » ; maquette ArtDirection/interface-v2/bulles_mots_cles.png.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float TipW = 318f, TipGap = 14f, TipDelay = 0.15f;
        public int DebugTipBoxes => _tipLayer != null && _tipShown ? _tipLayer.childCount : 0;
        /// <summary>Tests : pourquoi aucune bulle ne s'ouvre (cinématique, fenêtre, scène du pas, carte survolée, souris).</summary>
        public string DebugTipState => "souris " + MouseMock() + ", entrée bloquée " + InputBlocked + ", fenêtre " + (_popupOpen && _popup != null) + ", scène du pas " + (_stepLayer != null)
            + ", carte survolée " + (_hover != null && _hover.root != null) + ", zone " + (_tipKey != null) + ", montrée " + _tipShown + ", zones " + _tipZones.Count;

        private sealed class TipZone
        {
            public RectTransform rt;
            public Func<List<KW>> get;
            public bool card;      // carte : bulles à côté de la carte ; sinon : sous l'icône
            public float w;        // largeur de la bulle (0 = TipW) : la bulle du soleil d'énergie tient dans le vide à gauche de la main
            public float floor;    // bas à ne pas dépasser (0 = le bas utile de l'écran) : la bulle d'énergie reste au-dessus de la main
        }

        private readonly List<TipZone> _tipZones = new List<TipZone>();
        private RectTransform _tipLayer;
        private object _tipKey;
        private float _tipSince;
        private bool _tipShown;
        private Rect _tipArea; // la place des bulles ouvertes (vide si aucune)

        /// <summary>Une zone qui ouvre des bulles au survol.</summary>
        private void TipOn(RectTransform rt, Func<List<KW>> get, bool card, float w = 0f, float floor = 0f)
        {
            if (rt == null || get == null) return;
            _tipZones.Add(new TipZone { rt = rt, get = get, card = card, w = w, floor = floor });
        }

        // largeur de la bulle en cours de construction (TipW, ou celle de la zone)
        private float _tipWNow = TipW;

        /// <summary>La première bulle d'une carte Pouvoir (Loïc, 23 décembre, devant Babioles Aiguisées : « ça devrait être marqué que ça
        /// améliore pendant tout le combat »).</summary>
        private static KW PowerTip => new KW { id = "pouvoir", name = "Pouvoir", text = "Joué une fois, son effet dure jusqu'à la fin du combat." };

        private void TipOnCard(RectTransform face, string text, bool power = false) => TipOn(face, () =>
        {
            var l = new List<KW>(Glossary.For(text ?? ""));
            if (power) l.Insert(0, PowerTip);
            while (l.Count > 4) l.RemoveAt(l.Count - 1);
            return l;
        }, true);
        private void TipOnWord(RectTransform icon, string id) => TipOn(icon, () => { KW k = Glossary.Get(id); return k != null ? new List<KW> { k } : new List<KW>(); }, false);

        /// <summary>Une bulle faite à la main (la règle d'un ange, par exemple).</summary>
        private void TipOnText(RectTransform icon, string title, string text, string classId = "")
            => TipOn(icon, () => new List<KW> { new KW { id = "", name = title, text = text, classId = classId ?? "" } }, false);

        /// <summary>Les mots du lexique en gras dans le texte d'une carte.</summary>
        private static string BoldKeywords(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            foreach (KW k in Glossary.For(text, 12))
            {
                string stem = k.name;
                if (stem.Length > 4 && (stem.EndsWith("er") || stem.EndsWith("re"))) stem = stem.Substring(0, stem.Length - 1);
                var rx = new Regex(@"(?<![\p{L}>])(" + Regex.Escape(stem) + @"[\p{L}]*)", RegexOptions.CultureInvariant);
                text = rx.Replace(text, "<b>$1</b>", 1);
            }
            return text;
        }

        private Rect StageRectOf(RectTransform rt)
        {
            var w = new Vector3[4];
            rt.GetWorldCorners(w);
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (Vector3 p in w)
            {
                Vector3 l = _stage.InverseTransformPoint(p);
                float x = l.x + StageW * 0.5f, y = StageH * 0.5f - l.y;
                minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
            }
            return new Rect(minX, minY, maxX - minX, maxY - minY);
        }

        /// <summary>À chaque image : quelle zone est survolée, et les bulles qui vont avec.</summary>
        private void TickTips(float now)
        {
            if (_stage == null) return;
            if (_tipLayer == null)
            {
                _tipLayer = Layer("Bulles des mots-clés");
            }
            _tipLayer.SetAsLastSibling();
            _tipZones.RemoveAll(z => z.rt == null);
            Vector2 m = MouseMock();
            object key = null; Rect area = default; Func<List<KW>> get = null; bool card = false; float wide = TipW, under = 0f;
            // La carte survolée dans la main passe avant tout le reste.
            if (_hover != null && _hover.root != null && _hover.state == 0 && _drag == null && !(_popupOpen && _popup != null)) // revue PC 38 : une fenêtre ouverte (D) ne garde pas la bulle de la carte de la main
            {
                CardW h = _hover;
                key = h; area = StageRectOf(h.root); card = true;
                get = () =>
                {
                    // Son coût a changé : la première bulle dit pourquoi (tampon « REFUSÉ », Étiquette…).
                    Deck.Rules.Flow.CardV m = FlowCard(h.data.instanceId);
                    // en Ombre, les bulles expliquent le texte écrit sur la carte (« ange désigné »), pas celui de la Lumière
                    var l = new List<KW>(Glossary.For(m != null && !string.IsNullOrEmpty(m.shadowFull) ? m.shadowFull : h.data.text ?? ""));
                    if (m != null && m.kind == "pouvoir") l.Insert(0, PowerTip);
                    if (m != null && m.baseCost >= 0 && !string.IsNullOrEmpty(m.costWhy))
                        l.Insert(0, new KW { id = "cout", name = "Coûte " + h.data.cost + " au lieu de " + m.baseCost, text = m.costWhy });
                    while (l.Count > 4) l.RemoveAt(l.Count - 1); // quatre bulles au plus, comme ailleurs
                    return l;
                };
            }
            else if (!InputBlocked)
            {
                bool fought = _v != null && _hud != null && (_v.phase != "Combat" || _v.over);
                // la bulle de Salem est une feuille posée devant : ce qu'elle couvre ne répond pas (la souris sur « COMPRIS » ouvrait la bulle d'un sabotage écrit dessous)
                bool salem = _guideBubble != null && StageRectOf(_guideBubble).Contains(m);
                for (int i = _tipZones.Count - 1; i >= 0; i--)
                {
                    TipZone z = _tipZones[i];
                    if (!z.rt.gameObject.activeInHierarchy) continue;
                    // une fenêtre ouverte (onglet sombre, carnet, carte…) cache les bulles de ce qui est dessous : celle d'une case restait par-dessus
                    if (_popupOpen && _popup != null && !z.rt.IsChildOf(_popup)) continue;
                    // la scène du pas ou la pancarte d'étage passe devant (au-dessus de la couche des bulles) : la bulle d'une case dessous
                    // se dessinait derrière, et son bas dépassait sous la feuille (PC, bêta n° 3 : « qu'il y a dessous. », « Carole Hotels. »).
                    // Ses propres cases ne parlent pas non plus : elle ne dure que deux secondes, et la bulle restait posée sur la page d'après
                    if (_stepLayer != null) continue;
                    // de même pour un compte rendu plein écran : la bulle d'une case de la carte restait posée sur ses papiers (revue 46, la Planche Ouija)
                    if (NoticeOpen && !z.rt.IsChildOf(_noticeLayer)) continue;
                    if (salem && !z.rt.IsChildOf(_guideLayer)) continue;
                    // combat fini : la scène reste sous la feuille de Victoire, mais ses boutons et ses anges ne parlent plus (revue 47 : « FIN DU TOUR »)
                    if (fought && (z.rt.IsChildOf(_hud) || z.rt.IsChildOf(_units))) continue;
                    Rect r = StageRectOf(z.rt);
                    if (!r.Contains(m)) continue;
                    key = z; area = r; get = z.get; card = z.card; wide = z.w > 0f ? z.w : TipW; under = z.floor;
                    break;
                }
            }
            if (!ReferenceEquals(key, _tipKey)) { _tipKey = key; _tipSince = now; HideTips(); }
            if (key == null || _tipShown || now - _tipSince < TipDelay) return;
            List<KW> list = get();
            if (list == null || list.Count == 0) { _tipShown = true; return; }
            ShowTips(list, area, card, wide, under);
        }

        /// <summary>La carte levée (survolée, visée ou tenue) ; vide si aucune.</summary>
        private Rect LiftedArea()
        {
            CardW c = _drag ?? _aimCard ?? _hover;
            if (c == null || c.root == null || c.state != 0) return default;
            float w = FaceW * c.scale, h = FaceH * c.scale;
            return new Rect(c.pos.x - w * 0.5f, c.pos.y - h * 0.5f, w, h);
        }

        /// <summary>Le bouton survolé vient d'être cliqué : sa bulle se ferme et ne revient qu'au prochain survol.</summary>
        private void DropTipOf(RectTransform rt)
        {
            if (!(_tipKey is TipZone z) || z.rt != rt) return;
            HideTips();
            _tipShown = true;
        }

        private void HideTips()
        {
            _tipShown = false;
            _tipArea = default;
            if (_tipLayer != null) UiKit.Clear(_tipLayer);
        }

        /// <summary>Pour le test : le titre et le texte de la dernière bulle montrée au survol.</summary>
        public string DebugTipLastTitle = "", DebugTipLastText = "";

        private void ShowTips(List<KW> list, Rect area, bool card, float wide = TipW, float under = 0f)
        {
            _tipShown = true;
            _tipWNow = Mathf.Max(wide, TitleRoom(list));
            if (list.Count > 0 && list[0] != null) { DebugTipLastTitle = list[0].name ?? ""; DebugTipLastText = list[0].text ?? ""; }
            UiKit.Clear(_tipLayer);
            var boxes = new List<(RectTransform rt, float h)>();
            foreach (KW k in list) boxes.Add(TipBox(k));
            float total = 0f; foreach (var b in boxes) total += b.h; total += TipGap * (boxes.Count - 1);
            float x, y;
            // le bas utile : au-dessus de la ligne du Lecteur (sous-titres, y 1022 et plus), sinon la bulle passe dessous
            // (capture du 10 décembre : la bulle d'un onglet d'étage était coupée par la bande de narration)
            float bottom = StageH - 60f;
            if (card)
            {
                bool right = area.xMax + 16f + _tipWNow <= StageW - 12f;
                x = right ? area.xMax + 16f : area.xMin - 16f - _tipWNow;
                // au bazar (revue PC 25) : la pile ne descend pas plus bas que la carte, sinon elle cache l'étiquette du prix de la voisine
                float floor = _bazar && _hotelView == 1 ? Mathf.Min(bottom, area.yMax + 12f) : bottom;
                if (under > 0f) floor = Mathf.Min(floor, under); // revue PC 36 : la bulle d'énergie finit au-dessus de la main (y 915)
                y = Mathf.Clamp(area.yMin, 12f, Mathf.Max(12f, floor - total));
            }
            else
            {
                x = Mathf.Clamp(area.center.x - _tipWNow * 0.5f, 12f, StageW - 12f - _tipWNow);
                y = area.yMax + 10f;
                // une icône du bas de l'écran (pastilles d'état sous les cartes, y 700 et plus) : la bulle descend sous le nom écrit sous
                // la pastille (revue PC 28 : elle cachait « GAGE ») et s'écarte du bouton FIN DU TOUR (revue PC 29 : posée au-dessus,
                // elle cachait le nom et la vie des anges)
                if (area.yMin >= 700f)
                {
                    y = area.yMax + 26f;
                    if (_endRt != null && _endRt.gameObject.activeInHierarchy)
                    {
                        Rect end = StageRectOf(_endRt);
                        end.xMin -= 12f; end.yMin -= 40f; // et l'étiquette « E » posée au-dessus du bouton
                        if (new Rect(x, y, _tipWNow, total).Overlaps(end)) x = Mathf.Max(12f, end.xMin - _tipWNow);
                    }
                }
                if (y + total > bottom) y = Mathf.Max(12f, area.yMin - 10f - total);
            }
            _tipArea = new Rect(x, y, _tipWNow, total);
            foreach (var b in boxes)
            {
                PlaceTL(b.rt, x, y, _tipWNow, b.h);
                y += b.h + TipGap;
            }
        }

        /// <summary>
        /// La largeur qu'il faut pour que le plus long titre tienne sur sa ligne sans devenir minuscule. Seulement dans une autre langue :
        /// « COMBATTIMENTO D'ÉLITE (ATTRAVERSATA)  ·  IL GIARDINO » sortait du papier, même en petites lettres.
        /// </summary>
        private float TitleRoom(List<KW> list)
        {
            if (Deck.Rules.Loc.IsFrench) return 0f;
            float need = 0f;
            TextMeshProUGUI probe = Txt(_tipLayer, "", 15, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 2); // effacé avec les bulles d'avant
            foreach (KW k in list) if (k != null && !string.IsNullOrEmpty(k.name)) need = Mathf.Max(need, probe.Measure(Caps(k.name)).x);
            return Mathf.Min(need + 46f, 480f);
        }

        /// <summary>Une bulle : papier clair, bord à l'encre, liseré à la couleur de la classe, titre en capitales, filet, texte.</summary>
        private (RectTransform, float) TipBox(KW k)
        {
            RectTransform box = UiKit.Rect("Bulle " + k.name, _tipLayer);
            box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);
            TextMeshProUGUI body = Txt(box, k.text ?? "", 19, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            float textW = _tipWNow - 22f - 20f;
            float th = body.Measure(k.text ?? "", textW, 0f).y;
            float h = 20f + 30f + 10f + th + 18f;
            Image shadow = Img(box, "__aucun", "Ombre"); shadow.sprite = null; shadow.color = new Color(0f, 0f, 0f, 0.22f);
            Image ink = Img(box, "__aucun", "Bord"); ink.sprite = null; ink.color = UiKit.Ink;
            Image paper = Img(box, "__aucun", "Papier"); paper.sprite = null; paper.color = UiKit.Cream;
            Color cls = string.IsNullOrEmpty(k.classId) ? UiKit.Ink : ClassInk(k.classId);
            Image stripe = Img(box, "__aucun", "Liseré"); stripe.sprite = null; stripe.color = cls;
            Image rule = Img(box, "__aucun", "Filet"); rule.sprite = null; rule.color = UiKit.Ink;
            TextMeshProUGUI title = Txt(box, Caps(k.name ?? ""), 23, string.IsNullOrEmpty(k.classId) ? UiKit.Ink : cls, true, TextAlignmentOptions.MidlineLeft, 2);
            title.enableAutoSizing = true; title.fontSizeMin = 13; title.fontSizeMax = 23;
            body.transform.SetAsLastSibling();
            // positions depuis le coin haut gauche de la bulle (_tipWNow × h)
            void TL(RectTransform r, float x, float y, float w, float hh)
            {
                r.anchorMin = r.anchorMax = new Vector2(0f, 1f); r.pivot = new Vector2(0f, 1f);
                r.sizeDelta = new Vector2(w, hh); r.anchoredPosition = new Vector2(x, -y);
            }
            TL(shadow.rectTransform, 6f, 6f, _tipWNow, h);
            TL(ink.rectTransform, 0f, 0f, _tipWNow, h);
            TL(paper.rectTransform, 3f, 3f, _tipWNow - 6f, h - 6f);
            TL(stripe.rectTransform, 3f, 3f, 8f, h - 6f);
            // 20 décembre (polir) : le billet de papier dessiné (billet_papier, neuf tranches) remplace l'aplat cerné ; le liseré de la
            // classe devient un trait tremblé posé dans la marge, et non plus une barre pleine
            Sprite billet = _art != null ? _art.Ui("billet_papier") : null;
            if (billet != null)
            {
                shadow.enabled = false; ink.enabled = false;
                paper.sprite = billet; paper.type = Image.Type.Sliced; paper.color = Color.white;
                TL(paper.rectTransform, -8f, -8f, _tipWNow + 16f, h + 18f);
                stripe.color = new Color(cls.r, cls.g, cls.b, 0.85f);
                TL(stripe.rectTransform, 10f, 16f, 4f, h - 32f);
            }
            TL(title.rectTransform, 22f, 18f, textW, 30f);
            TL(rule.rectTransform, 22f, 50f, textW, 2f);
            TL(body.rectTransform, 22f, 60f, textW, th + 4f);
            return (box, h);
        }
    }
}
