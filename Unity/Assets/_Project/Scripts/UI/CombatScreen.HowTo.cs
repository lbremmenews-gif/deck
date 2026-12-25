using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// « Comment jouer », refait le 24 décembre. Avant : neuf billets serrés, tout le texte d'un coup (Loïc, 19 décembre : « tous les textes
    /// c'est tout collé, tout serré »). Maintenant, un livre d'images : les chapitres à gauche, une seule page ouverte à droite, avec une
    /// grande image et trois à cinq lignes aérées. Le dernier chapitre montre les touches, dessinées.
    /// On tourne les pages au clic, à la molette ou avec les flèches haut et bas.
    /// Maquette, mêmes mesures et mêmes images (lues dans ce fichier) : node Docs/maquette-vfx/commentjouer.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float HtListX = 76f, HtListW = 396f, HtRowY = 24f, HtRowStep = 83f, HtRowH = 70f;     // repère : la vue de la Collection (son haut est à y 196 de l'écran)
        private const float HtPageX = 500f, HtPageY = 16f, HtPageW = 1344f, HtPageH = 838f, HtBandW = 1284f, HtBandH = 330f, HtPad = 30f;
        private const float HtTitleY = 420f, HtLinesY = 468f, HtLinesH = 336f, HtHeadH = 112f;

        private int _htPage;
        private float _htWheelAt;
        private readonly List<(Graphic[] g, float at)> _htRows = new List<(Graphic[], float)>();
        public int DebugHowToPage => _htPage;
        /// <summary>Pour le test : les images introuvables de la page ouverte (vide : tout est là), et si un texte déborde.</summary>
        public string DebugHowToMissing = "";
        public bool DebugHowToOverflow;
        public int DebugHowToCount => _codex != null ? Mathf.Min(_codex.howTo.Count, 9) + 1 : 0;

        // L'image de chaque page, en pixels du bandeau (1284 x 330, 0 en haut à gauche), une pièce par entrée :
        //   d,décor,gauche,haut,largeur    le décor (Resources/Decors) et la part qu'on en garde (0 à 1)
        //   r,couleur                      une affiche de couleur et ses rayons, comme les notes de mise à jour
        //   c,carte,x,y,largeur,angle      une carte de tarot (GreyboxArt)
        //   f,carte,x,y,largeur,angle      une vraie carte du jeu, par son id
        //   u,dessin,x,y,largeur,hauteur,angle
        //   t,texte,x,y,taille,couleur     un mot, en gras
        private static readonly Dictionary<string, string[]> HowToScenes = new Dictionary<string, string[]>
        {
            ["Le but"] = new[] { "d,fond_titre,0,0,1", "c,rat,150,246,150,-10", "c,crapaud,290,226,150,-4", "c,hibou,430,226,150,3", "c,serpent,570,244,150,9" },
            ["Ton tour"] = new[] { "r,2f6d78", "u,orbe_energie,170,166,230,230,0", "t,3,170,164,76,15131a",
                "f,esquive,470,238,190,-9", "f,pickpocket,640,214,190,-4", "f,flechette,810,206,190,0", "f,coup_fourre,980,214,190,4", "f,cape,1150,238,190,9" },
            ["Les anges"] = new[] { "d,scene_lieu_sacre,0,0.1,1", "c,gabriel,250,250,172,-4", "c,roue,510,250,172,2", "c,seraphin,770,250,172,-2", "c,cherubin,1030,250,172,4",
                "u,bulle_intention,250,62,132,104,0", "u,picto_epee,226,52,54,54,0", "t,12,276,52,30,c2412b", "u,bulle_intention,770,62,132,104,0", "u,picto_epee,746,52,54,54,0", "t,18,796,52,30,c2412b" },
            ["Les Marques et les états"] = new[] { "r,4d7f56", "u,notes_disque,204,136,190,190,0", "u,etat_entaille,204,136,140,140,0", "t,Entaille,204,276,34,efe4c8",
                "u,notes_disque,496,136,190,190,0", "u,etat_brulure,496,136,132,132,0", "t,Brûlure,496,276,34,efe4c8",
                "u,notes_disque,788,136,190,190,0", "u,etat_aveu,788,140,132,132,0", "t,Aveu,788,276,34,efe4c8",
                "u,notes_disque,1080,136,190,190,0", "u,etat_gage,1080,136,132,132,0", "t,Gage,1080,276,34,efe4c8" },
            ["Les étages"] = new[] { "r,2c4f9e",
                "u,case_tuile,132,190,150,150,0", "u,picto_inconnu,132,190,96,96,0", "u,case_tuile,302,190,150,150,0", "u,case_coffre,302,190,104,104,0", "u,case_tuile,472,190,150,150,0",
                "u,case_tuile,642,190,150,150,0", "u,picto_inconnu,642,190,96,96,0", "u,case_tuile,812,190,150,150,0", "u,picto_coeur,812,190,96,96,0", "u,case_tuile,982,190,150,150,0", "u,picto_inconnu,982,190,96,96,0",
                "u,porte_prete,1166,180,250,250,0", "u,pion_epingle,472,144,80,124,0", "u,hotel_enseigne,812,66,300,70,0" },
            ["Le Chef et la boule"] = new[] { "r,4b3a63", "c,hibou,260,254,196,-4", "u,picto_couronne,246,58,128,128,-6", "u,boule_rayons,642,140,330,330,0", "u,boule_verre,642,150,270,270,0", "u,boule_brume,642,150,250,250,0", "u,boule_socle,642,160,290,290,0",
                "u,bulle_intention_large,1040,150,360,190,0", "t,4 pas !,1040,128,50,15131a" },
            ["Ton deck et ta vie"] = new[] { "d,hall_carole,0,0.06,1", "f,esquive,210,214,180,-5", "f,chapardage,420,200,180,0", "f,pickpocket,630,214,180,5", "u,picto_coeur,1060,190,220,220,0" },
            ["Le possédé"] = new[] { "r,8d1f16", "c,possede,270,252,216,-3", "u,oeil_ciel_rouge,620,160,330,236,0", "u,oeil_ciel_rouge,860,160,330,236,0", "u,oeil_ciel_rouge,1100,160,330,236,0" },
            ["L'enquête et le tribunal"] = new[] { "r,d79a2b", "u,foire_taupe,230,196,250,288,0", "u,bulletin,560,160,290,200,-4", "t,Le Rat ?,556,134,40,15131a", "u,jouet_marteau,830,170,300,195,0", "c,melchisedech,1110,250,200,4" },
        };

        /// <summary>Les touches : (ce qui est écrit sur la touche, ce qu'elle fait).</summary>
        private static readonly (string key, string what)[] HowToKeys =
        {
            ("1 à 0", "Jouer la carte de ce rang"), ("E", "Finir le tour"),
            ("Clic droit", "Reposer la carte visée"), ("C", "La carte de l'étage"),
            ("D", "Ton deck"), ("Échap", "Le menu et les réglages"),
            ("Flèches", "Feuilleter la Collection"), ("Espace 2 s", "Passer une cinématique"),
        };

        /// <summary>« Comment jouer » et le Lexique (CombatScreen.Lexicon.cs) se lisent une page à la fois ; les autres onglets défilent.</summary>
        private bool ColIsBook => _colTab == 0 || _colTab == 10;

        /// <summary>Ouvre une page de « Comment jouer » (0 à 8 : les règles ; 9 : les touches) ou du Lexique.</summary>
        public void HowToGo(int page)
        {
            if (!_colOpen || !ColIsBook) return;
            page = Mathf.Clamp(page, 0, Mathf.Max(0, (_colTab == 0 ? DebugHowToCount : DebugLexiconCount) - 1));
            if (page == _htPage) return;
            _htPage = page;
            Sfx.Varied("onglet", 0.6f, 0.05f);
            DrawCollection();
        }

        /// <summary>La molette tourne les pages, une à la fois (un coup de molette envoie plusieurs crans).</summary>
        private bool HowToWheel(float px)
        {
            if (!ColIsBook) return false;
            if (Time.unscaledTime - _htWheelAt < 0.16f) return true;
            _htWheelAt = Time.unscaledTime;
            HowToGo(_htPage + (px > 0f ? 1 : -1));
            return true;
        }

        private float DrawHowTo(RectTransform c)
        {
            _htRows.Clear(); DebugHowToMissing = ""; DebugHowToOverflow = false;
            int rules = Mathf.Min(_codex.howTo.Count, 9);
            _htPage = Mathf.Clamp(_htPage, 0, rules);
            for (int i = 0; i <= rules; i++) HowToRow(c, i, i < rules ? _codex.howTo[i].title : "Les touches");

            RectTransform page = HowToPaper(c);
            if (_htPage < rules) HowToRules(page, _codex.howTo[_htPage]); else HowToTouches(page);
            HowToInkIn(page);
            DebugCollectionLast = "comment_jouer:" + _codex.howTo.Count;
            return 820f; // tout tient dans la vue : rien à faire défiler
        }

        /// <summary>La feuille de droite, où s'ouvre une page.</summary>
        private RectTransform HowToPaper(RectTransform c)
        {
            RectTransform page = UiKit.Rect("Page ouverte", c);
            PlaceTL(page, HtPageX, HtPageY, HtPageW, HtPageH);
            Image paper = Img(page, "aide_page", "Papier");
            if (paper.sprite != null) Local(paper.rectTransform, 0, 0, HtPageW + 60f, HtPageH + 60f);
            else { paper.color = UiKit.Cream; UiKit.Stretch(paper.rectTransform); UiKit.InkOutline(paper.gameObject, 4f); }
            return page;
        }

        /// <summary>Les lignes de la page (_htRows) s'encrent l'une après l'autre.</summary>
        private void HowToInkIn(RectTransform page)
        {
            float t0 = Time.unscaledTime;
            HowToInk(0f);
            _colAnims.Add(now => { if (page == null) return false; float t = Time.unscaledTime - t0; HowToInk(t); return t < 1.2f; });
        }

        private void HowToInk(float t)
        {
            foreach (var r in _htRows)
            {
                float a = Mathf.Clamp01((t - r.at) / 0.18f);
                foreach (Graphic g in r.g) { if (g == null) continue; if (g is TMP_Text tx) tx.alpha = a; else g.canvasRenderer.SetAlpha(a); }
            }
        }

        /// <summary>Un chapitre de la colonne de gauche : son chiffre romain et son titre ; celui qu'on lit est sur une étiquette rouge.</summary>
        private void HowToRow(RectTransform c, int i, string title)
        {
            bool on = i == _htPage; int idx = i;
            RectTransform row = UiKit.Rect("Chapitre " + title, c);
            PlaceTL(row, HtListX, HtRowY + i * HtRowStep, HtListW, HtRowH);
            Image back = Img(row, on ? "aide_chapitre_rouge" : "aide_chapitre", "Étiquette");
            if (back.sprite == null) back.color = on ? UiKit.Red : UiKit.Cream; else back.color = Color.white;
            UiKit.Stretch(back.rectTransform);
            MakeClickable(back, () => HowToGo(idx));
            if (!on) HoverLift.Add(back, row, new Vector2(8f, 0f));
            TextMeshProUGUI num = Txt(row, Roman(i + 1), 26, on ? UiKit.Cream : UiKit.Red, true, TextAlignmentOptions.Center, 1);
            Local(num.rectTransform, -HtListW * 0.5f + 46f, -1f, 72f, 40f);
            TextMeshProUGUI t = Txt(row, title, 23, on ? UiKit.Cream : UiKit.Ink, on, TextAlignmentOptions.MidlineLeft);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true; t.fontSizeMin = 15; t.fontSizeMax = 23;
            Local(t.rectTransform, 40f, -1f, HtListW - 108f, 40f);
        }

        /// <summary>Le haut d'une page sans image : un bandeau de couleur à rayons, le titre en crème (celui des réglages, bandeau_reglages).</summary>
        private void HowToBand(RectTransform page, string title, int hue)
        {
            Image band = Img(page, "bandeau_reglages", "Bandeau"); band.color = UiKit.Hex(hue); band.raycastTarget = false;
            HtAt(band.rectTransform, HtPageW * 0.5f, HtHeadH * 0.5f, HtPageW + 8f, HtHeadH + 8f);
            TextMeshProUGUI t = HowToTitle(page, title, HtHeadH * 0.5f + 2f);
            t.color = UiKit.Cream;
        }

        private TextMeshProUGUI HowToTitle(RectTransform page, string title, float y)
        {
            TextMeshProUGUI t = Txt(page, title, 54, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            Gothic(t, title);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            HtAt(t.rectTransform, HtPageW * 0.5f, y, HtPageW - 2f * HtPad - 12f, 70f);
            return t;
        }

        /// <summary>Pose une pièce par son centre, en pixels de la page (0, 0 en haut à gauche).</summary>
        private static void HtAt(RectTransform rt, float x, float y, float w, float h) => Local(rt, x - HtPageW * 0.5f, y - HtPageH * 0.5f, w, h);

        private void HowToRules(RectTransform page, F.HowToV rule)
        {
            RectTransform band = UiKit.Rect("Image", page);
            HtAt(band, HtPageW * 0.5f, HtPad + HtBandH * 0.5f, HtBandW, HtBandH);
            HowToScene(band, HowToScenes.TryGetValue(rule.title, out string[] scene) ? scene : new[] { "r,2c4f9e", "u,picto_oeil,642,165,260,170,0" });
            Image frame = Img(page, "aide_cadre", "Cadre"); HtAt(frame.rectTransform, HtPageW * 0.5f, HtPad + HtBandH * 0.5f, HtBandW, HtBandH);
            if (frame.sprite == null) frame.enabled = false;
            HowToTitle(page, rule.title, HtTitleY);

            // une idée par ligne ; les pages de l'ancienne partie en chapitres n'ont qu'un paragraphe : il passe à la ligne tout seul
            string[] lines = (rule.text ?? "").Split('\n');
            float textW = HtPageW - 2f * HtPad - 60f, x = HtPad + 54f;
            if (lines.Length < 2)
            {
                TextMeshProUGUI p = Txt(page, rule.text, 27, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                p.lineSpacing = 18f; p.enableAutoSizing = true; p.fontSizeMin = 20; p.fontSizeMax = 27;
                HtAt(p.rectTransform, HtPageW * 0.5f, HtLinesY + 10f + HtLinesH * 0.5f, HtPageW - 2f * HtPad - 12f, HtLinesH);
                _htRows.Add((new Graphic[] { p }, 0.05f));
                return;
            }
            float step = Mathf.Min(68f, HtLinesH / lines.Length), wide = 0f, fs = 28f;
            var texts = new List<TextMeshProUGUI>();
            foreach (string l in lines)
            {
                TextMeshProUGUI t = Txt(page, l, fs, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                wide = Mathf.Max(wide, t.Measure(l).x);
                texts.Add(t);
            }
            if (wide > textW) fs = Mathf.Floor(fs * textW / wide * 2f) * 0.5f;
            if (fs < 20f) DebugHowToOverflow = true;
            float y = HtLinesY + step * 0.5f;
            for (int i = 0; i < texts.Count; i++, y += step)
            {
                texts[i].fontSize = fs;
                HtAt(texts[i].rectTransform, x + textW * 0.5f, y, textW + 6f, step);
                Image dot = Img(page, "notes_puce", "Puce"); HtAt(dot.rectTransform, HtPad + 22f, y, 22f, 22f);
                if (dot.sprite == null) dot.color = UiKit.Red;
                _htRows.Add((new Graphic[] { dot, texts[i] }, 0.05f + i * 0.07f));
                if (i == texts.Count - 1) break;
                Image line = Img(page, "notes_trait", "Trait"); HtAt(line.rectTransform, x + textW * 0.5f, y + step * 0.5f, textW, line.sprite != null ? 8f : 1.5f);
                line.color = line.sprite != null ? new Color(1f, 1f, 1f, 0.28f) : new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.2f);
            }
        }

        /// <summary>La page des touches : huit touches dessinées, sur deux colonnes, et ce qu'elles font.</summary>
        private void HowToTouches(RectTransform page)
        {
            HowToBand(page, "Les touches", 0x2b4f8f);
            for (int i = 0; i < HowToKeys.Length; i++)
            {
                float cx = HtPad + 20f + (i % 2) * 640f, y = 226f + (i / 2) * 136f;
                bool big = HowToKeys[i].key.Length > 2;
                float w = big ? 186f : 92f;
                Image cap = Img(page, big ? "aide_touche_large" : "aide_touche", "Touche " + HowToKeys[i].key);
                HtAt(cap.rectTransform, cx + 93f, y, w, 88f);
                if (cap.sprite == null) { cap.color = UiKit.Cream; UiKit.InkOutline(cap.gameObject, 4f); }
                TextMeshProUGUI k = Txt(page, HowToKeys[i].key, big ? 25 : 34, UiKit.Ink, true, TextAlignmentOptions.Center);
                k.textWrappingMode = TextWrappingModes.NoWrap;
                HtAt(k.rectTransform, cx + 93f, y - 6f, w - 16f, 50f);
                TextMeshProUGUI t = Txt(page, HowToKeys[i].what, 25, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                t.enableAutoSizing = true; t.fontSizeMin = 19; t.fontSizeMax = 25;
                HtAt(t.rectTransform, cx + 206f + 200f, y - 4f, 400f, 76f);
                _htRows.Add((new Graphic[] { cap, k, t }, 0.04f + i * 0.04f));
            }
            TextMeshProUGUI note = Txt(page, "Les chiffres et E se coupent dans les Réglages.", 23, UiKit.Muted, false, TextAlignmentOptions.MidlineLeft);
            note.fontStyle = FontStyles.Italic;
            HtAt(note.rectTransform, HtPageW * 0.5f, 776f, HtPageW - 2f * HtPad - 40f, 40f);
        }

        /// <summary>Compose l'image d'une page à partir de sa liste de pièces (HowToScenes). Rien n'y reçoit le clic.</summary>
        private void HowToScene(RectTransform band, string[] scene)
        {
            band.gameObject.AddComponent<RectMask2D>();
            CanvasGroup still = band.gameObject.AddComponent<CanvasGroup>(); still.blocksRaycasts = false; still.interactable = false;
            float N(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            Color Hue(string s) => UiKit.Hex(Convert.ToInt32(s, 16));
            void At(RectTransform rt, string[] p, float w, float h, float rot)
            {
                Local(rt, N(p[2]) - HtBandW * 0.5f, N(p[3]) - HtBandH * 0.5f, w, h);
                if (rot != 0f) rt.localEulerAngles = new Vector3(0f, 0f, -rot);
            }
            foreach (string piece in scene)
            {
                string[] p = piece.Split(',');
                switch (p[0])
                {
                    case "d":
                    {
                        Texture2D tex = GreyboxArt.Extra("Decors/" + p[1]);
                        if (tex == null) { DebugHowToMissing += " " + p[1]; break; }
                        RectTransform r = UiKit.Rect("Décor", band); UiKit.Stretch(r);
                        var ri = r.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false;
                        float uw = N(p[4]), uh = uw * tex.width * (HtBandH / HtBandW) / tex.height;
                        ri.uvRect = new Rect(N(p[2]), 1f - N(p[3]) - uh, uw, uh);
                        break;
                    }
                    case "r":
                    {
                        Image flat = Img(band, "__aucun", "Couleur"); flat.sprite = null; flat.color = Hue(p[1]); UiKit.Stretch(flat.rectTransform);
                        Image rays = Img(band, "notes_rayons", "Rayons");
                        if (rays.sprite == null) { rays.enabled = false; break; }
                        rays.color = UiKit.Glow(flat.color, 0.16f); Local(rays.rectTransform, 0f, 40f, 1500f, 1500f);
                        RectTransform spin = rays.rectTransform;
                        _colAnims.Add(now => { if (spin == null) return false; spin.localEulerAngles = new Vector3(0f, 0f, Mathf.Floor(Time.unscaledTime * 8f) * 0.4f % 360f); return true; });
                        break;
                    }
                    case "c":
                    {
                        Texture2D tex = LocArt.Of(HowToCard(p[1]));
                        if (tex == null) { DebugHowToMissing += " " + p[1]; break; }
                        float w = N(p[4]);
                        RectTransform r = UiKit.Rect("Carte " + p[1], band); At(r, p, w, w * 1.5625f, N(p[5]));
                        Image shade = Img(r, "__aucun", "Ombre"); shade.sprite = null; shade.color = new Color(0.03f, 0.02f, 0.01f, 0.3f); Local(shade.rectTransform, 5f, 7f, w, w * 1.5625f);
                        RectTransform face = UiKit.Rect("Dessin", r); UiKit.Stretch(face);
                        var ri = face.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false;
                        break;
                    }
                    case "f":
                    {
                        F.CardV card = _codex.classes.SelectMany(k => k.cards).Concat(_codex.neutral).FirstOrDefault(k => k.id == p[1]);
                        if (card == null) { DebugHowToMissing += " " + p[1]; break; }
                        RectTransform face = BuildFace(band, "Carte " + card.name, card.classId, FlowType(card.kind), card.glyph, card.name, card.text, card.cost, out _, out Image glow, out _, card.id, card);
                        if (glow != null) glow.enabled = false;
                        At(face, p, FaceW, FaceH, N(p[5]));
                        float s = N(p[4]) / FaceW; face.localScale = new Vector3(s, s, 1f);
                        break;
                    }
                    case "u":
                    {
                        Image im = Img(band, p[1], "Dessin " + p[1]);
                        if (im.sprite == null) { im.enabled = false; DebugHowToMissing += " " + p[1]; break; }
                        im.color = Color.white; im.preserveAspect = true;
                        At(im.rectTransform, p, N(p[4]), N(p[5]), N(p[6]));
                        break;
                    }
                    case "t":
                    {
                        TextMeshProUGUI t = Txt(band, p[1], N(p[4]), Hue(p[5]), true, TextAlignmentOptions.Center);
                        t.textWrappingMode = TextWrappingModes.NoWrap;
                        At(t.rectTransform, p, 320f, N(p[4]) * 1.6f, 0f);
                        break;
                    }
                }
            }
        }

        private Texture2D HowToCard(string key)
        {
            if (_art == null) return null;
            switch (key)
            {
                case "rat": return _art.rat; case "crapaud": return _art.crapaud; case "hibou": return _art.hibou; case "serpent": return _art.serpent;
                case "gabriel": return _art.gabriel; case "roue": return _art.roue; case "seraphin": return _art.seraphin; case "cherubin": return _art.cherubin;
                case "melchisedech": return _art.melchisedech; case "possede": return _art.possede;
            }
            return _art.Card(key);
        }
    }
}
