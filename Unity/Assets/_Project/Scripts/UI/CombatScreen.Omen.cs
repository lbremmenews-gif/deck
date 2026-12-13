using System.Collections.Generic;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// « Quelque chose d'horrible va se passer » (demande de Loïc du 9 décembre) : quand le possédé active un sabotage hors combat,
    /// toute la table lit cette phrase. Ni qui, ni quoi, ni où. Les règles envoient l'événement public « menace »
    /// (ArcanaGame.Map.cs, Omen) ; ici, un bandeau sombre traverse l'écran trois secondes, deux yeux s'ouvrent à ses bouts,
    /// et les lettres s'écartent lentement. Il ne prend aucun clic : le vote continue dessous.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private RectTransform _omenLayer;
        private const float OmenLife = 2.9f, OmenFade = 0.35f;

        /// <summary>Pour le test : nombre de bandeaux joués, la phrase du dernier, et s'il est encore à l'écran.</summary>
        public int DebugOmens;
        public string DebugOmenText = "", DebugOmenRest = "";
        public bool DebugOmenOpen => _omenLayer != null;

        /// <summary>Appelé à chaque vue : si un sabotage vient d'être activé, le bandeau passe.</summary>
        private void DrawOmen(IReadOnlyList<EventLine> newLines)
        {
            if (newLines == null) return;
            string said = null, rest = "";
            foreach (EventLine l in newLines)
            {
                if (l.kind == "menace" && said == null) said = l.text;
                // Loïc, 10 décembre au soir, croyait que le possédé refaisait ses sabotages : le compte qui reste passe sous la phrase
                if (l.kind == "menace_reste") rest = l.text;
            }
            if (said != null) OmenShow(said, rest);
        }

        /// <summary>Pour le test : rejoue le bandeau.</summary>
        public void DebugOmen() => OmenShow("Quelque chose d'horrible va se passer.");

        private void OmenShow(string text, string rest = "")
        {
            if (_topStage == null) return;
            if (_omenLayer != null) Destroy(_omenLayer.gameObject);
            string said = string.IsNullOrEmpty(text) ? "Quelque chose d'horrible va se passer." : text;
            DebugOmens++; DebugOmenText = said; DebugOmenRest = rest ?? "";

            RectTransform layer = UiKit.Rect("Menace", _topStage);
            layer.anchorMin = layer.anchorMax = new Vector2(0f, 1f);
            layer.pivot = new Vector2(0f, 1f);
            layer.sizeDelta = new Vector2(StageW, StageH);
            layer.anchoredPosition = Vector2.zero;
            _omenLayer = layer;
            var cg = layer.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f; cg.blocksRaycasts = false; cg.interactable = false;

            // l'écran s'assombrit un peu, sous la barre du haut
            Image veil = GridBox(layer, new Color(0.114f, 0.102f, 0.137f, 0.42f), "Voile");
            PlaceTL(veil.rectTransform, -400f, 66f, StageW + 800f, StageH + 400f);

            // le bandeau : une bande d'encre d'un bord à l'autre, deux filets rouges
            const float cy = 520f, bh = 150f;
            RectTransform band = UiKit.Rect("Bandeau", layer);
            Place(band, StageW * 0.5f, cy, StageW + 800f, bh);
            Image ink = GridBox(band, new Color(0.114f, 0.102f, 0.137f, 0.96f), "Encre");
            Local(ink.rectTransform, 0f, 0f, StageW + 800f, bh);
            Image top = GridBox(band, UiKit.Red, "Filet du haut");
            Local(top.rectTransform, 0f, -bh * 0.5f + 8f, StageW + 800f, 4f);
            Image bottom = GridBox(band, UiKit.Red, "Filet du bas");
            Local(bottom.rectTransform, 0f, bh * 0.5f - 8f, StageW + 800f, 4f);

            // la phrase, en capitales, sans son point : les lettres s'écartent lentement
            string caps = Caps(said.TrimEnd('.', ' '));
            // taille fixe (pas d'ajustement automatique : il ferait rapetisser les lettres pendant qu'elles s'écartent)
            TextMeshProUGUI line = Txt(band, caps, 46, UiKit.Cream, true, TextAlignmentOptions.Center, 4);
            line.textWrappingMode = TextWrappingModes.NoWrap;
            Local(line.rectTransform, 0f, string.IsNullOrEmpty(rest) ? 0f : -14f, 1380f, 80f);
            // dessous, petit : combien de sabotages il lui reste pour la partie (jamais lesquels)
            TextMeshProUGUI sub = null;
            if (!string.IsNullOrEmpty(rest))
            {
                sub = Txt(band, rest, 22, UiKit.Cream, false, TextAlignmentOptions.Center);
                sub.fontStyle = FontStyles.Italic;
                sub.textWrappingMode = TextWrappingModes.NoWrap;
                Local(sub.rectTransform, 0f, 40f, 1300f, 32f);
            }

            // deux yeux aux bouts du bandeau : ils s'ouvrent après la phrase
            var eyes = new List<RectTransform>();
            for (int side = -1; side <= 1; side += 2)
            {
                Image eye = Img(band, "picto_oeil", "Œil");
                if (eye.sprite == null) { eye.enabled = false; continue; }
                Local(eye.rectTransform, side * 760f, 0f, 104f, 68f);
                eye.rectTransform.localScale = new Vector3(1f, 0f, 1f);
                eyes.Add(eye.rectTransform);
            }

            float start = Now;
            Sfx.Play("murmure", 0.9f, 0.7f);
            Sfx.Play("malus", 0.45f, 0.6f);
            _fezAnim.Add(now =>
            {
                if (layer == null) return false;
                float t = now - start;
                if (t >= OmenLife + OmenFade)
                {
                    if (_omenLayer == layer) _omenLayer = null;
                    Destroy(layer.gameObject);
                    return false;
                }
                cg.alpha = t < OmenLife ? Mathf.Clamp01(t / 0.18f) : Mathf.Clamp01(1f - (t - OmenLife) / OmenFade);
                // le bandeau s'ouvre comme une fente, puis ne bouge plus
                float open = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.28f), 3f);
                band.localScale = new Vector3(1f, Mathf.Lerp(0.08f, 1f, open), 1f);
                // la phrase arrive juste après, puis ses lettres s'écartent lentement jusqu'à la fin
                line.alpha = Mathf.Clamp01((t - 0.16f) / 0.3f);
                if (sub != null) sub.alpha = Mathf.Clamp01((t - 0.7f) / 0.3f) * 0.85f;
                line.characterSpacing = Mathf.Lerp(4f, 11f, Mathf.Clamp01(t / OmenLife));
                // les yeux s'ouvrent à la demi-seconde
                float lid = Mathf.Clamp01((t - 0.5f) / 0.22f);
                foreach (RectTransform e in eyes) if (e != null) e.localScale = new Vector3(1f, lid, 1f);
                return true;
            });
        }
    }
}
