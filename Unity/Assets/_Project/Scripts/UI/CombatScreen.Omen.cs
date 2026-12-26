using System;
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
    /// (ArcanaGame.Map.cs, Omen) ; ici, depuis le 24 décembre, une gueule pleine de dents s'ouvre en travers de
    /// l'écran, la phrase est dedans, deux yeux s'ouvrent au fond, et trois secondes après elle se referme d'un coup sec (Resources/Ui/gueule_machoire,
    /// Docs/maquette-vfx/gueule.js). Elle ne prend aucun clic : le vote continue dessous.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private RectTransform _omenLayer;
        private bool _omenThreat;
        /// <summary>
        /// Un combat commence pendant que la gueule annonce un sabotage : le combat attend qu'elle se referme (Juice.Hold, tenu par GreyboxUI), sinon elle
        /// passait devant la tache d'encre, les chaises qui tombent et les anges qui se retournent. (« … SE RÉVÈLE », en plein combat, n'arrête rien.)
        /// Jamais pendant le trophée de la Révélation : il avance à l'horloge du combat et la gueule l'attend ; à s'attendre l'un l'autre, le jeu restait figé.
        /// Ni sous une page à lire, que la gueule attend aussi : c'est la page qui retient le combat, et pas plus longtemps qu'il ne faut (PageHoldsFight).
        /// </summary>
        public bool OmenHoldsFight => _omenLayer != null && _omenThreat && !TrophyOpen && !NoticeOpen && _v != null && _v.phase == "Combat" && !_v.over;
        private const float OmenLife = 2.9f, OmenFade = 0.35f, OmenRead = 1.8f;
        // la gueule : son milieu, la hauteur d'une mâchoire et de sa gencive, l'écart entre le milieu et la gencive quand elle est ouverte, puis ce qu'elle dit
        private const float OmY = 520f, OmJawH = 200f, OmGum = 112f, OmOpen = 138f, OmLineY = -20f, OmSubY = 40f, OmEyeX = 780f;

        /// <summary>Pour le test : nombre de bandeaux joués, la phrase du dernier, et s'il est encore à l'écran.</summary>
        public int DebugOmens;
        public string DebugOmenText = "", DebugOmenRest = "";
        public bool DebugOmenOpen => _omenLayer != null;
        /// <summary>… et si on la voit (elle peut attendre, cachée, qu'une page soit lue).</summary>
        public bool DebugOmenShown => _omenLayer != null && _omenLayer.GetComponent<CanvasGroup>().alpha > 0.05f;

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
            if (said != null) { OmenShow(said, rest); _omenThreat = true; }
        }

        /// <summary>Pour le test : rejoue le bandeau.</summary>
        public void DebugOmen() { OmenShow("Quelque chose d'horrible va se passer."); _omenThreat = true; }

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
            _omenLayer = layer; _omenThreat = false;
            var cg = layer.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f; cg.blocksRaycasts = false; cg.interactable = false;

            // l'écran s'assombrit un peu, sous la barre du haut
            Image veil = GridBox(layer, new Color(0.114f, 0.102f, 0.137f, 0.42f), "Voile");
            PlaceTL(veil.rectTransform, -400f, 66f, StageW + 800f, StageH + 400f);

            // la gueule : le noir du fond, et une mâchoire en haut, la même retournée en bas
            RectTransform band = UiKit.Rect("Bandeau", layer);
            Place(band, StageW * 0.5f, OmY, StageW + 800f, OmOpen * 2f);
            Image ink = GridBox(band, UiKit.Hex(0x17111a), "Fond de la gueule");
            Local(ink.rectTransform, 0f, 0f, StageW + 800f, OmOpen * 2f + 20f);
            bool teeth = _art != null && _art.Ui("gueule_machoire") != null;
            RectTransform upper = UiKit.Rect("Mâchoire du haut", band), lower = UiKit.Rect("Mâchoire du bas", band);
            foreach (RectTransform jaw in new[] { upper, lower })
            {
                bool up = jaw == upper;
                Local(jaw, 0f, 0f, StageW, OmJawH);
                if (!teeth)
                {
                    Image edge = GridBox(jaw, UiKit.Red, "Filet");   // sans l'image : deux filets rouges, comme avant
                    Local(edge.rectTransform, 0f, up ? OmGum - OmJawH * 0.5f : OmJawH * 0.5f - OmGum, StageW + 800f, 4f);
                    continue;
                }
                // écran plus large que 16/9 : la mâchoire continue en miroir de chaque côté
                for (int side = -1; side <= 1; side++)
                {
                    Image j = Img(jaw, "gueule_machoire", "Dents"); j.raycastTarget = false;
                    Local(j.rectTransform, side * StageW, 0f, StageW, OmJawH);
                    j.rectTransform.localScale = new Vector3((side == 0 ? 1f : -1f) * (up ? 1f : -1f), up ? 1f : -1f, 1f);
                }
            }
            // l'écart entre les deux gencives : de 0 (fermée) à 1 (ouverte)
            Action<float> gape = k =>
            {
                float reach = Mathf.LerpUnclamped(OmGum * 0.36f, OmOpen, k);
                Local(upper, 0f, -reach - OmGum + OmJawH * 0.5f, StageW, OmJawH);
                Local(lower, 0f, reach + OmGum - OmJawH * 0.5f, StageW, OmJawH);
                Local(ink.rectTransform, 0f, 0f, StageW + 800f, reach * 2f + 20f);
            };

            // la phrase, en capitales, sans son point : les lettres s'écartent lentement
            string plain = said.TrimEnd('.', ' ');
            // taille fixe (pas d'ajustement automatique : il ferait rapetisser les lettres pendant qu'elles s'écartent)
            TextMeshProUGUI line = Txt(band, Caps(plain), 66, UiKit.Cream, true, TextAlignmentOptions.Center, 4);
            line.textWrappingMode = TextWrappingModes.NoWrap;
            Local(line.rectTransform, 0f, string.IsNullOrEmpty(rest) ? 0f : OmLineY, 1400f, 96f);
            Gothic(line, plain);
            line.enableAutoSizing = false;
            float wide = line.Measure(line.text).x * 1.12f;   // la place des lettres qui s'écartent
            if (wide > 1400f) line.fontSize *= 1400f / wide;
            // dessous, petit : combien de sabotages il lui reste pour la partie (jamais lesquels)
            TextMeshProUGUI sub = null;
            if (!string.IsNullOrEmpty(rest))
            {
                sub = Txt(band, rest, 24, UiKit.Cream, false, TextAlignmentOptions.Center);
                sub.fontStyle = FontStyles.Italic;
                sub.textWrappingMode = TextWrappingModes.NoWrap;
                Local(sub.rectTransform, 0f, OmSubY, 1300f, 36f);
                sub.enableAutoSizing = true; sub.fontSizeMin = 14; sub.fontSizeMax = 24;
            }

            // deux yeux aux bouts du bandeau : ils s'ouvrent après la phrase
            var eyes = new List<RectTransform>();
            for (int side = -1; side <= 1; side += 2)
            {
                Image eye = Img(band, "picto_oeil", "Œil");
                if (eye.sprite == null) { eye.enabled = false; continue; }
                Local(eye.rectTransform, side * OmEyeX, 0f, 104f, 68f);
                eye.rectTransform.localScale = new Vector3(1f, 0f, 1f);
                eyes.Add(eye.rectTransform);
            }

            // son temps à elle : l'horloge du combat s'arrête pendant qu'elle est là (OmenHoldsFight)
            float t = 0f, last = Time.realtimeSinceStartup;
            bool shut = false, heard = false;
            _fezAnim.Add(_ =>
            {
                if (layer == null) return false;
                float real = Time.realtimeSinceStartup;
                // une page pleine (l'entracte de l'ange aux yeux, un film), la scène du pas ou la pancarte d'un étage passe devant : la gueule attend et se
                // rouvre après, sauf si sa phrase a déjà été lue. (La case d'un sabotage se découvre en même temps qu'elle : elle s'ouvrait derrière la
                // carte. Jamais quand c'est elle que le combat attend : la scène du pas avance à l'horloge du combat.) Une page à lire aussi, même au
                // combat, car elle ne tient qu'à un clic : la gueule couvrait le verdict du tribunal (essai du 26 décembre sur le PC)
                if (InputBlocked || PageToRead || (_stepLayer != null && !OmenHoldsFight))
                {
                    last = real; cg.alpha = 0f;
                    t = t >= OmenRead ? OmenLife + OmenFade : 0f;
                    return true;
                }
                t += Mathf.Min(0.25f, real - last) * Juice.AnimSpeed;   // une image qui traîne (le décor du combat se charge) ne lui mange pas sa phrase
                last = real;
                if (!heard) { heard = true; Sfx.Play("murmure", 0.9f, 0.7f); Sfx.Play("malus", 0.45f, 0.6f); }
                if (t >= OmenLife + OmenFade)
                {
                    if (_omenLayer == layer) _omenLayer = null;
                    Destroy(layer.gameObject);
                    return false;
                }
                cg.alpha = t < OmenLife ? Mathf.Clamp01(t / 0.18f) : Mathf.Clamp01(1f - (t - OmenLife) / OmenFade);
                // la gueule s'ouvre d'un coup, dépasse un peu, respire ; à la fin, elle claque
                float shutAt = OmenLife - 0.16f, open = Mathf.Clamp01(t / 0.3f);
                float k = 1f - Mathf.Pow(1f - open, 3f) + 0.12f * Mathf.Sin(open * Mathf.PI);
                if (open >= 1f) k += 0.02f * Mathf.Sin(Mathf.Floor((t - 0.3f) * 8f) / 8f * 3f);
                float bite = Mathf.Clamp01((t - shutAt) / 0.12f);
                gape(Mathf.Lerp(k, 0f, bite * bite));
                if (bite >= 1f && !shut) { shut = true; Sfx.Play("morsure", 0.7f, 0.75f); }
                // la phrase arrive juste après, puis ses lettres s'écartent lentement jusqu'à la fin
                float said01 = 1f - Mathf.Clamp01((t - shutAt) / 0.06f);
                line.alpha = Mathf.Clamp01((t - 0.16f) / 0.3f) * said01;
                if (sub != null) sub.alpha = Mathf.Clamp01((t - 0.7f) / 0.3f) * 0.85f * said01;
                line.characterSpacing = Mathf.Lerp(4f, 11f, Mathf.Clamp01(t / OmenLife));
                // les yeux s'ouvrent à la demi-seconde
                float lid = Mathf.Clamp01((t - 0.5f) / 0.22f) * said01;
                foreach (RectTransform e in eyes) if (e != null) e.localScale = new Vector3(1f, lid, 1f);
                return true;
            });
        }
    }
}
