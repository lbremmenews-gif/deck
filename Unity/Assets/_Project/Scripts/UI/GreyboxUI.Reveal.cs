using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// « Tu es possédé », interface v2 : la scène assombrie, le ruban, la carte du Possédé animée, le texte à l'encre crème,
    /// la languette verte à droite pour accepter. La cinématique de l'œil passe avant (rien ne change là-dessus).
    /// </summary>
    public sealed partial class GreyboxUI
    {
        private void DrawRevealV2(int playerId)
        {
            Rect r = _overlay.rect;
            float s = Mathf.Min(r.width / 1920f, r.height / 1080f);
            if (s <= 0f) s = 1f;
            Image dim = Pic(_overlay, null, "Voile");
            dim.color = new Color(0.165f, 0.149f, 0.184f, 1f); // voile plein et uniforme : la teinte que donne le noir d'encre à 90 % sur le papier (un voile translucide laissait voir la carte en dessous)
            dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = dim.rectTransform.offsetMax = Vector2.zero;
            dim.raycastTarget = true;
            RectTransform stage = UiKit.Rect("Scène", _overlay);
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(1920f, 1080f);
            stage.localScale = new Vector3(s, s, 1f);

            // Maquette possession.png : la carte à gauche, à droite le ruban, la phrase, un filet, trois lignes, une note.
            Texture2D flip = null;
            if (_art != null && _art.flips != null)
                foreach (Texture2D t in _art.flips) if (t != null && t.name == "flip_possede") flip = t;
            if (flip == null) flip = GreyboxArt.Extra("CardFlips/flip_possede"); // planches rangées dans Resources/CardFlips (13 décembre)
            RectTransform card = UiKit.Rect("Le Possédé", stage);
            At(card, 340 + 250, 170 + 390, 500, 781);
            card.localEulerAngles = new Vector3(0, 0, 1f);
            Image shade = Pic(card, null, "Ombre");
            shade.color = new Color(0.08f, 0.07f, 0.1f, 0.35f);
            shade.rectTransform.anchorMin = shade.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            shade.rectTransform.sizeDelta = new Vector2(500, 781);
            shade.rectTransform.anchoredPosition = new Vector2(10, -12);
            if (flip != null)
            {
                SheetPlayer sp = SheetPlayer.Make(card, "Planche", flip, Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows);
                sp.frames = 12; sp.fps = 12f;
                var rt = (RectTransform)sp.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            else
            {
                RectTransform still = UiKit.Rect("Carte", card);
                still.anchorMin = Vector2.zero; still.anchorMax = Vector2.one; still.offsetMin = still.offsetMax = Vector2.zero;
                var ri = still.gameObject.AddComponent<RawImage>();
                ri.texture = _art != null ? LocArt.Of(_art.possede) : null;
                ri.raycastTarget = false;
            }

            Image rib = Pic(stage, "ruban_titre", "Ruban");
            At(rib.rectTransform, 1310, 196, 760, 92);
            rib.color = UiKit.Hex(0xc2412b);
            // 600 px et un espacement de 5 : à 8, le titre remplissait tout le ruban et touchait sa pointe de droite (capture du 12 décembre)
            TextMeshProUGUI ribT = Label(rib.rectTransform, "LE SORT EST TOMBÉ SUR TOI", 34, UiKit.Cream, true, 0, -2, 600, 60, 5f);
            ribT.enableAutoSizing = true; ribT.fontSizeMin = 24f; ribT.fontSizeMax = 34f;

            string phrase = TraitorRevealText.StartsWith("Le sort est tombé sur toi. ") ? TraitorRevealText.Substring(27) : TraitorRevealText;
            phrase = phrase.Replace("toujours, ", "toujours,\n");
            TextMeshProUGUI line = Label(stage, phrase, 32, UiKit.Cream, false, 1310 - 960, 350 - 540, 820, 110, 0f);
            line.lineSpacing = 6f;
            Image rule = Pic(stage, null, "Filet");
            rule.color = UiKit.Hex(0x6f6559);
            At(rule.rectTransform, 1310, 440, 400, 3);

            string[] pictos = { "picto_oeil", "picto_crane", "picto_couronne" };
            string[] lines = { "Personne d'autre ne le sait.", "Fais tomber la table sans te faire prendre au tribunal.", "Au combat final, c'est toi qui tiendras Melchisédech." };
            for (int i = 0; i < 3; i++)
            {
                float y = 520f + i * 84f;
                Image pi = Pic(stage, pictos[i], "Picto");
                At(pi.rectTransform, 970, y, 44, i == 0 ? 30 : 42);
                TextMeshProUGUI l = Label(stage, lines[i], 27, UiKit.Cream, false, 0, 0, 760, 40, 0f);
                l.alignment = TextAlignmentOptions.MidlineLeft;
                At(l.rectTransform, 1012 + 380, y, 760, 40);
            }
            Label(stage, "Ton onglet secret s'ouvre en haut à droite : tout ce que Melchisédech te prête.", 21, UiKit.Hex(0xb9ac8f), false, 1310 - 960, 798 - 540, 860, 32, 0f);

            Image tab = Pic(stage, "languette_valider", "J'accepte");
            At(tab.rectTransform, 1920 - 95 + 10, 950, 190, 120);
            if (tab.sprite == null) tab.color = UiKit.Green;
            tab.raycastTarget = true;
            var b = tab.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            int p = playerId;
            b.onClick.AddListener(() => { Sfx.Play("clic", 0.6f); MarkRevealSeen(p); });
            HoverLift.Add(tab, tab.rectTransform, new Vector2(-8f, 0f));
            Label(stage, "j'accepte", 19, UiKit.Cream, false, 1846 - 960, 1028 - 540, 160, 30, 0f);
        }

        private Image Pic(Transform parent, string sprite, string name)
        {
            RectTransform rt = UiKit.Rect(name, parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = sprite != null && _art != null ? _art.Ui(sprite) : null;
            im.raycastTarget = false;
            return im;
        }

        /// <summary>Place dans la scène 1920 × 1080 (centre, y vers le bas).</summary>
        private static void At(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(cx - 960f, 540f - cy);
        }

        private TextMeshProUGUI Label(Transform parent, string text, float size, Color c, bool bold, float x, float y, float w, float h, float spacing)
        {
            TextMeshProUGUI t = UiKit.Text(parent, text, size, c);
            if (_art != null) { TMP_FontAsset f = bold && _art.fontBold != null ? _art.fontBold : _art.font; if (f != null) t.font = f; }
            t.alignment = TextAlignmentOptions.Center;
            t.characterSpacing = spacing;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
            return t;
        }
    }
}
