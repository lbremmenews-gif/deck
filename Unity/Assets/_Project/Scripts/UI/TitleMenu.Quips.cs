using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // La petite phrase du héros (20 décembre, polir : les bêta-testeurs trouvent le jeu « parfois un peu trop austère »).
    // Sur la page du choix du héros, quand sa grande carte arrive, le héros lance une phrase dans une bulle de bande dessinée
    // (Resources/Ui/bulle_parole en neuf tranches + bulle_parole_queue, Docs/maquette-vfx/bulleparole.js), posée à gauche du haut de la carte
    // et qui bouge avec elle ; elle reste trois secondes puis s'efface. Rien pour un héros pas encore débloqué, ni à la table en ligne (fiche plus large).
    public partial class TitleMenu
    {
        private static readonly System.Collections.Generic.Dictionary<string, string[]> Quips = new System.Collections.Generic.Dictionary<string, string[]>
        {
            { "rat", new[] { "Je n'ai rien pris. Vérifie quand même.", "Une carte de plus dans la manche." } },
            { "crapaud", new[] { "Croâ. Pardon. Bonjour.", "Je frappe d'abord. Je réfléchis après." } },
            { "hibou", new[] { "Je t'ai vu arriver.", "Hou. Je sais des choses." } },
            { "serpent", new[] { "Ssssalut.", "Fais-moi confiance. Ssssi." } },
            { "poisson", new[] { "Blub. (Il est ravi.)", "On monte ? J'ai pris mon bocal." } },
            { "chien", new[] { "Ouaf ! On y va ? On y va ?", "L'hélice, c'est pour monter plus vite." } },
        };

        private RectTransform _quip;
        private CanvasGroup _quipFade;
        /// <summary>Pour l'essai : la phrase du héros montrée en ce moment (vide : aucune).</summary>
        public string DebugQuip { get; private set; } = "";

        /// <summary>Après la grande carte (DrawHero) : sa bulle, enfant de la carte (elle glisse et penche avec elle).</summary>
        private void HeroQuip(string cls, bool open)
        {
            _quip = null; DebugQuip = "";
            if (!open || _bigCard == null || _tableSeats != null || !Quips.TryGetValue(cls, out string[] lines)) return;
            Sprite body = _art != null ? _art.Ui("bulle_parole") : null, tail = _art != null ? _art.Ui("bulle_parole_queue_droite") : null;
            if (body == null || tail == null) return;
            string line = lines[Random.Range(0, lines.Length)];
            float cardH = _bigCard.sizeDelta.y > 1f ? _bigCard.sizeDelta.y : 822f;

            _quip = UiKit.Rect("Phrase du héros", _bigCard);
            _quip.anchorMin = _quip.anchorMax = new Vector2(0.5f, 0.5f);
            _quip.pivot = new Vector2(1f, 0.5f);   // pivot côté carte : la bulle sort de la carte en sautant
            _quipFade = _quip.gameObject.AddComponent<CanvasGroup>();
            _quipFade.blocksRaycasts = false; _quipFade.interactable = false;

            TextMeshProUGUI t = Txt(_quip, line, 24, UiKit.Ink, false);
            t.fontStyle = FontStyles.Italic;
            float w = Mathf.Clamp(t.preferredWidth + 52f, 200f, 340f), h = 74f;
            if (t.preferredWidth + 52f > 340f) { t.textWrappingMode = TextWrappingModes.Normal; h = 104f; }
            // à gauche du haut de la carte, sur la marge vide de la fiche (à droite du nom du héros, y 170 à 245 à l'écran) ;
            // revue PC 25 : elle mordait de 30 à 40 px sur le cadre de la carte et sa pointe tombait à côté. Elle s'arrête maintenant
            // 10 px avant la carte (340 de large au plus : « LE CRAPAUD » finit à x 800) et sa pointe sort du bord droit jusqu'à la carte.
            _quip.sizeDelta = new Vector2(w, h);
            _quip.anchoredPosition = new Vector2(-548f * 0.5f - 10f, cardH * 0.5f - 153f + h * 0.5f); // le pivot est au milieu du bord droit
            _quip.localEulerAngles = new Vector3(0f, 0f, 2.5f);

            Image bi = Img(_quip, "bulle_parole", "Bulle");
            bi.type = Image.Type.Sliced; bi.pixelsPerUnitMultiplier = 2f;
            UiKit.Stretch(bi.rectTransform);
            bi.transform.SetAsFirstSibling();
            Image ti = Img(_quip, "bulle_parole_queue_droite", "Pointe");
            RectTransform tr = ti.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(1f, 0.5f);
            tr.pivot = new Vector2(0f, 1f);
            tr.sizeDelta = new Vector2(48f, 44f);
            tr.anchoredPosition = new Vector2(-9f, 16f);   // sa gauche crème recouvre le bord droit ; la pointe arrive 35 px plus loin, sur la carte
            UiKit.Stretch(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(22f, 10f); t.rectTransform.offsetMax = new Vector2(-22f, -10f);
            t.alignment = TextAlignmentOptions.Center;
            t.transform.SetAsLastSibling();

            _quip.localScale = Vector3.zero;
            DebugQuip = line;
        }

        /// <summary>Chaque image sur la page du héros : la bulle saute à 0,3 s, reste, s'efface entre 3,2 et 3,6 s.</summary>
        private void TickHeroQuip()
        {
            if (_quip == null) return;
            float t = Time.time - _cardIn - 0.3f;
            float s = t <= 0f ? 0f : t < 0.12f ? Mathf.Lerp(0.2f, 1.12f, t / 0.12f) : t < 0.22f ? Mathf.Lerp(1.12f, 1f, (t - 0.12f) / 0.1f) : 1f;
            _quip.localScale = new Vector3(s, s, 1f);
            _quipFade.alpha = 1f - Mathf.Clamp01((t - 2.9f) / 0.4f);
            if (t > 3.4f) { Destroy(_quip.gameObject); _quip = null; DebugQuip = ""; }
        }
    }
}
