using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// La première feuille du jeu : « pour jouer, il faut être en vocal sur Discord » (texte voulu par Loïc le 8 décembre, refaite le 24).
    /// Quatre héros y parlent à tour de rôle, chacun dans sa bulle ; la bulle rouge, avec un œil, est celle du menteur.
    /// Maquette et images : Docs/maquette-vfx/vocal.js.
    /// </summary>
    public sealed partial class TitleMenu
    {
        private const float VoW = 1040f, VoH = 700f, VoBand = 310f, VoBandW = 1030f, VoCard = 124f, VoCardY = 196f, VoNear = 214f, VoFar = 386f;
        private const float VoBubble = 104f, VoBubbleY = 62f, VoTitleY = 398f, VoTitle = 38f, VoTextY = 512f, VoText = 26f, VoOkY = 618f, VoOkW = 340f, VoOkGap = 30f;
        private const float VoTurn = 0.9f; // le temps de parole de chacun

        private readonly RectTransform[] _voBubbles = new RectTransform[4], _voCards = new RectTransform[4];
        private float _voAt;

        private void DrawDiscord()
        {
            _discordSeen = true;
            RectTransform panel = Sheet("Vocal sur Discord", null, 960f, 540f, VoW, VoH);
            Image shade = Img(panel, null, "Ombre"); shade.color = new Color(0.05f, 0.04f, 0.06f, 0.45f); Local(shade.rectTransform, 12f, 14f, VoW, VoH);
            Image sheet = Img(panel, "paquet_feuille", "Fond"); Stretch(sheet.rectTransform);
            if (sheet.sprite == null) sheet.color = UiKit.Cream;
            const float top = -VoH * 0.5f;
            Image band = Img(panel, "vocal_bande", "Bande"); Local(band.rectTransform, 0f, top + VoBand * 0.5f, VoBandW, VoBand);
            if (band.sprite == null) band.color = UiKit.Hex(0x2b4f8f);

            float[] xs = { -VoFar, -VoNear, VoNear, VoFar }, tilt = { 6f, -4f, 4f, -6f };
            for (int i = 0; i < 4; i++)
            {
                HomeCard(panel, Classes[i], xs[i], top + VoCardY, VoCard, tilt[i]);
                _voCards[i] = panel.GetChild(panel.childCount - 1) as RectTransform;
            }
            int liar = Random.Range(0, 4); // le menteur n'est pas toujours le même
            for (int i = 0; i < 4; i++)
            {
                Image b = Img(panel, "vocal_bulle_" + (i - liar + 7) % 4, "Bulle " + i);
                if (b.sprite == null) b.enabled = false;
                Local(b.rectTransform, xs[i] + 20f, top + VoBubbleY, VoBubble, VoBubble * 0.833f);
                _voBubbles[i] = b.rectTransform;
            }
            _voAt = Time.unscaledTime;

            TextMeshProUGUI title = Txt(panel, DiscordTitle, VoTitle, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
            title.lineSpacing = 6f;
            title.enableAutoSizing = true; title.fontSizeMin = 24f; title.fontSizeMax = VoTitle;
            Local(title.rectTransform, 0f, top + VoTitleY, VoW - 100f, 116f);
            TextMeshProUGUI tx = Txt(panel, DiscordText, VoText, UiKit.Ink, false);
            tx.textWrappingMode = TextWrappingModes.Normal;
            tx.lineSpacing = 12f;
            tx.enableAutoSizing = true; tx.fontSizeMin = 18f; tx.fontSizeMax = VoText;
            Local(tx.rectTransform, 0f, top + VoTextY, VoW - 160f, 88f);

            // côte à côte : rejoindre le Discord du jeu, ou continuer
            Local(DiscordButton(panel, DiscordPlate.Sheet), -(VoOkW + VoOkGap) * 0.5f, top + VoOkY, DcBigW, DcBigH);
            Image ok = Img(panel, "bouton_jaune", "C'est compris");
            Local(ok.rectTransform, (DcBigW + VoOkGap) * 0.5f, top + VoOkY, VoOkW, 84f);
            if (ok.sprite == null) { ok.color = UiKit.Ochre; UiKit.InkOutline(ok.gameObject, 4f); }
            TextMeshProUGUI ot = Txt(ok.rectTransform, "C'EST COMPRIS", 26, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
            Stretch(ot.rectTransform); ot.margin = new Vector4(10f, 0f, 14f, 6f);
            Clickable(ok, CloseDiscord);
            TickVocal();
        }

        /// <summary>Chacun parle à son tour : sa bulle s'ouvre d'un petit rebond et reste ; sa carte se soulève pendant qu'il parle.</summary>
        private void TickVocal()
        {
            if (_voBubbles[0] == null) return;
            float t = Time.unscaledTime - _voAt - 0.35f;
            int talking = t < 0f ? -1 : (int)(t / VoTurn) % 4;
            for (int i = 0; i < 4; i++)
            {
                float own = t - i * VoTurn; // depuis sa première parole
                float open = Mathf.Clamp01(own / 0.2f);
                float s = open <= 0f ? 0f : open < 1f ? 1.15f * Mathf.Sin(open * Mathf.PI * 0.5f) : 1f;
                float turn = talking == i ? Mathf.Repeat(t, VoTurn) / VoTurn : -1f;
                if (turn >= 0f && own >= VoTurn) s += 0.12f * Mathf.Max(0f, Mathf.Sin(turn * Mathf.PI * 3f)) * (1f - turn);
                _voBubbles[i].localScale = new Vector3(s, s, 1f);
                if (_voCards[i] == null) continue;
                float up = turn >= 0f ? 8f * Mathf.Sin(turn * Mathf.PI) : 0f;
                _voCards[i].localScale = Vector3.one * (1f + up * 0.006f);
            }
        }
    }
}
