using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Le Lexique de la Collection, refait en imagier le 24 décembre. Avant : une cinquantaine de définitions à la file, sur deux colonnes
    /// (Loïc, 19 décembre : « tous les textes c'est tout collé, tout serré »). Maintenant, comme « Comment jouer » : les chapitres à gauche,
    /// une seule page à droite, et pour chaque mot une vignette, son nom et sa phrase.
    /// Les phrases viennent toujours des règles (FlowGlossary) ; ici, seulement le rangement et l'image de chaque mot.
    /// Maquette, mêmes mesures et mêmes images (lues dans ce fichier) : node Docs/maquette-vfx/lexique.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float LxTop = 136f, LxBottom = 818f, LxLeft = 40f, LxColStep = 648f, LxColW = 616f, LxRowMax = 214f;

        // Un chapitre : son titre, la couleur de ses vignettes, puis « mot:image ». L'image est une illustration de carte (c/…, Resources/CardArt,
        // déjà encadrée) ou un picto (Art/UI, Resources/Ui) posé sur la couleur ; après un point-virgule, une couleur propre à ce mot.
        private static readonly (string title, string hue, string[] words)[] LexChapters =
        {
            ("Les cartes", "d79a2b", new[] { "mue:c/mue", "veille:c/veillee", "ruse:c/entourloupe", "copie:c/faux_jumeau", "ephemere:jouet_sablier", "defausse:pile_defausse",
                "injouable:picto_rature", "malediction:picto_crane", "rodage:c/aiguisees" }),
            ("Les états", "4d7f56", new[] { "armure:picto_bouclier", "force:etat_force", "affaibli:etat_affaibli", "sonne:etat_sonne", "deja_vu:etat_deja_vu" }),
            ("Les Marques", "4d7f56", new[] { "presage:picto_tampon;f0e4c6", "entaille:etat_entaille;4f7d55", "brulure:etat_brulure;2b4f8f", "aveu:etat_aveu;d49a16", "gage:etat_gage;c2412b" }),
            ("Le bazar de Salem", "f0e4c6", new[] { "mention_vive:mention_vive", "mention_lourde:mention_lourde", "mention_veilleuse:mention_veilleuse", "mention_marquee:mention_marquee",
                "mention_vorace:mention_vorace", "mention_brouillonne:mention_brouillonne" }),
            ("Rat, Crapaud, Hibou", "4f7d55", new[] { "babiole:c/babiole", "forge:c/coup_d_enclume", "epee:c/epee", "ombre:etat_ombre;d49a16", "designe:designe_sceau;f0e4c6", "lumiere:orbe_energie;4b3a63" }),
            ("Le Serpent", "2b4f8f", new[] { "familier:c/nichee", "morsure_familier:c/venin_de_nichee", "gober:c/gueule_beante", "bouchee:c/bouchee", "ventre:etat_ventre;f0e4c6" }),
            ("Poisson et Chien", "3f8f9a", new[] { "glissant:etat_glissant;f0e4c6", "bulle:etat_bulles", "repeche:c/belle_prise", "mordre:c/montrer_les_crocs", "croc:etat_croc;a5683a", "proie:etat_proie;f0e4c6" }),
            ("Le possédé", "4b3a63", new[] { "voix:picto_echo;f0e4c6", "yeux:etat_mauvais_oeil", "oeil_frappe:c/oeil_frappe", "oeil_reveil:c/oeil_reveil", "oeil_piege:c/oeil_piege", "deplacer_porte:porte_prete", "detourner_table:boussole_cadran" }),
            ("Le Chef et l'hôtel", "2c4f9e", new[] { "chef_etage:picto_couronne", "conclave:case_conclave", "suite_presidentielle:hotel_enseigne_neon", "chef_a_vie:bicorne;c2412b", "enveloppe:enveloppe" }),
        };

        // la couleur du bandeau de chaque chapitre, dans l'ordre
        private static readonly int[] LexBands = { 0xb5771d, 0x4d7f56, 0xc2412b, 0x8a5a2b, 0xa5482f, 0x2b4f8f, 0x2f7d88, 0x4b3a63, 0x2c4f9e };

        // La bulle d'une carte dit d'où vient la mention ; sur la page du bazar, une seule ligne le dit pour les six.
        private const string LexSalem = " Mention du bazar de Salem, pour toute la partie.";

        /// <summary>Un chapitre à l'écran : son titre et ses mots, avec leur image et leur couleur.</summary>
        private sealed class LexPage { public string Title; public List<(F.KeywordV word, string image, string hue)> Words = new List<(F.KeywordV, string, string)>(); }

        public int DebugLexiconCount => _codex != null ? LexPages().Count : 0;
        /// <summary>Pour le test : les mots des règles qui n'ont pas de chapitre ici (ils tombent dans « Le reste »).</summary>
        public string DebugLexiconUnsorted = "";

        /// <summary>Les chapitres à montrer. Les mots d'un héros pas encore débloqué restent cachés, comme son onglet ; un mot neuf des règles va dans « Le reste ».</summary>
        private List<LexPage> LexPages()
        {
            DebugLexiconUnsorted = "";
            var left = _codex.keywords.ToDictionary(k => k.id);
            bool Hidden(F.KeywordV k) => k.classId.Length > 0 && !Profile.Open(k.classId);
            var pages = new List<LexPage>();
            foreach (var ch in LexChapters)
            {
                var page = new LexPage { Title = ch.title };
                foreach (string w in ch.words)
                {
                    string[] p = w.Split(':'), look = p[1].Split(';');
                    if (!left.TryGetValue(p[0], out F.KeywordV k)) continue;
                    left.Remove(p[0]);
                    if (!Hidden(k)) page.Words.Add((k, look[0], look.Length > 1 ? look[1] : ch.hue));
                }
                if (ch.title == "Poisson et Chien" && page.Words.Count > 0 && page.Words.All(q => q.word.classId == page.Words[0].word.classId))
                    page.Title = page.Words[0].word.classId == "chien" ? "Le Chien" : "Le Poisson";
                if (page.Words.Count > 0) pages.Add(page);
            }
            var rest = new LexPage { Title = "Le reste" };
            foreach (F.KeywordV k in _codex.keywords.Where(k => left.ContainsKey(k.id) && !Hidden(k))) { rest.Words.Add((k, "picto_inconnu", "f0e4c6")); DebugLexiconUnsorted += " " + k.id; }
            if (rest.Words.Count > 0) pages.Add(rest);
            return pages;
        }

        private float DrawLexicon(RectTransform c)
        {
            _htRows.Clear(); DebugHowToMissing = ""; DebugHowToOverflow = false;
            List<LexPage> pages = LexPages();
            _htPage = Mathf.Clamp(_htPage, 0, pages.Count - 1);
            for (int i = 0; i < pages.Count; i++) HowToRow(c, i, pages[i].Title);

            RectTransform page = HowToPaper(c);
            HowToBand(page, pages[_htPage].Title, LexBands[_htPage % LexBands.Length]);

            var words = pages[_htPage].Words;
            if (words[0].word.text.EndsWith(LexSalem))
            {
                TextMeshProUGUI note = Txt(page, "Salem les ajoute à tes cartes, pour toute la partie.", 23, UiKit.Cream, false, TextAlignmentOptions.MidlineRight);
                note.fontStyle = FontStyles.Italic;
                HtAt(note.rectTransform, HtPageW - LxLeft - 350f, HtHeadH * 0.5f + 2f, 700f, 36f);
            }
            int rows = (words.Count + 1) / 2;
            float step = Mathf.Min(LxRowMax, (LxBottom - LxTop) / rows), tileW = rows > 3 ? 160f : 200f;
            for (int i = 0; i < words.Count; i++)
            {
                float x = LxLeft + (i % 2) * LxColStep, y = LxTop + (i / 2) * step + step * 0.5f;
                LexWord(page, words[i].word, words[i].image, words[i].hue, x, y, tileW, step, 0.04f + i * 0.045f);
                if (i % 2 != 0 || i / 2 == rows - 1) continue;
                Image line = Img(page, "notes_trait", "Trait"); HtAt(line.rectTransform, HtPageW * 0.5f, y + step * 0.5f, HtPageW - 2f * LxLeft, line.sprite != null ? 8f : 1.5f);
                line.color = line.sprite != null ? new Color(1f, 1f, 1f, 0.28f) : new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.2f);
            }
            HowToInkIn(page);
            DebugCollectionCards = _codex.keywords.Count;
            DebugCollectionLast = "lexique:" + pages.Count;
            return 820f; // tout tient dans la vue : rien à faire défiler
        }

        /// <summary>Un mot : sa vignette (x : son bord gauche, y : son milieu), son nom et sa phrase à droite.</summary>
        private void LexWord(RectTransform page, F.KeywordV k, string image, string hue, float x, float y, float tileW, float rowH, float at)
        {
            float tileH = tileW * 336f / 486f; // la forme des illustrations de cartes
            var inks = new List<Graphic>();
            if (image.StartsWith("c/"))
            {
                Texture2D tex = GreyboxArt.Extra("CardArt/" + image.Substring(2));
                RectTransform r = UiKit.Rect("Vignette " + k.name, page); HtAt(r, x + tileW * 0.5f, y, tileW * 1.08f, tileH * 1.08f); // ces dessins ont une marge vide autour de leur cadre
                var ri = r.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false;
                if (tex == null) { ri.color = UiKit.Muted; DebugHowToMissing += " " + image; }
                else inks.Add(CardTint.Back(ri, UiKit.Hex(System.Convert.ToInt32(hue, 16))));
                inks.Add(ri);
            }
            else
            {
                Image flat = Img(page, "__aucun", "Couleur"); flat.sprite = null; flat.color = UiKit.Hex(System.Convert.ToInt32(hue, 16)); flat.raycastTarget = false;
                HtAt(flat.rectTransform, x + tileW * 0.5f, y, tileW * 0.955f, tileH * 0.94f);
                Image frame = Img(page, "lexique_cadre", "Cadre"); HtAt(frame.rectTransform, x + tileW * 0.5f, y, tileW, tileH);
                if (frame.sprite == null) { frame.enabled = false; DebugHowToMissing += " lexique_cadre"; }
                Image pic = Img(page, image, "Vignette " + k.name); pic.preserveAspect = true; pic.color = Color.white;
                HtAt(pic.rectTransform, x + tileW * 0.5f, y, tileW * 0.8f, tileH * 0.76f);
                if (pic.sprite == null) { pic.enabled = false; DebugHowToMissing += " " + image; }
                inks.Add(flat); inks.Add(frame); inks.Add(pic);
            }

            string say = k.text.EndsWith(LexSalem) ? k.text.Substring(0, k.text.Length - LexSalem.Length) : k.text;
            float tx = x + tileW + 24f, tw = LxColW - tileW - 24f;
            TextMeshProUGUI n = Txt(page, k.name, 27, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            TextMeshProUGUI t = Txt(page, say, 21, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            t.textWrappingMode = TextWrappingModes.Normal; t.lineSpacing = 6f;
            float room = rowH - 18f - 38f, size = 21f, h = t.Measure(say, tw, 0f).y;
            while (h > room && size > 16f) { size -= 0.5f; t.fontSize = size; h = t.Measure(say, tw, 0f).y; }
            if (h > room + 2f) DebugHowToOverflow = true;
            float top = y - (38f + h) * 0.5f; // le nom et la phrase, centrés ensemble sur la vignette
            HtAt(n.rectTransform, tx + tw * 0.5f, top + 17f, tw, 36f);
            HtAt(t.rectTransform, tx + tw * 0.5f, top + 38f + h * 0.5f, tw, h + 2f);
            inks.Add(n); inks.Add(t);
            _htRows.Add((inks.ToArray(), at));
        }
    }
}
