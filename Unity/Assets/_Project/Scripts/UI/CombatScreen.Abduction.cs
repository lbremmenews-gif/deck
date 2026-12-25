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
    /// « L'Enlèvement » à l'écran (demande de Loïc du 8 décembre : un héros est enlevé par l'ovni et revient avec un membre robot).
    /// Quand les règles envoient l'événement « enlevement » (siège enlevé, membre remplacé), une scène de cinq secondes passe
    /// par-dessus tout : la campagne endormie, la soucoupe qui descend, le rayon vert, la carte du héros qui monte dedans, puis qui retombe
    /// avec son membre en fer-blanc, et une phrase. Un clic la passe. Le compte rendu du vote attend dessous.
    /// Dessin de la soucoupe : Resources/Ovni/soucoupe.png (source Docs/maquette-vfx/etats.js).
    /// </summary>
    public sealed partial class CombatScreen
    {
        private RectTransform _abductLayer;
        private static Texture2D _saucerTex;
        private static readonly Color AlienGreen = UiKit.Hex(0xa6d13c);

        /// <summary>Pour le test : nombre de scènes d'enlèvement jouées, planche du retour, et heure de la dernière.</summary>
        public int DebugAbductions;
        public string DebugAbductionSheet = "";
        public string DebugAbductionLine = "";
        public bool DebugAbductionOpen => _abductLayer != null;

        /// <summary>Appelé à chaque vue : si l'ovni vient de passer, la scène se joue.</summary>
        private void DrawAbduction(F.FlowView f, IReadOnlyList<EventLine> newLines, int me)
        {
            if (newLines == null || f == null) return;
            foreach (EventLine l in newLines)
                if (l.kind == "enlevement" && l.targetId >= 0) { AbductionShow(f, l.targetId, l.amount, me); return; }
        }

        /// <summary>Pour le test : rejoue la scène pour ce siège et ce membre (0 bras gauche, 1 bras droit, 2 et 3 les jambes).</summary>
        public void DebugAbduction(int seat, int limb)
        {
            F.FlowView f = Flow;
            if (f != null) AbductionShow(f, seat, limb, _v != null ? _v.playerId : -1);
        }

        /// <summary>Une nouvelle partie commence sur le même écran : la scène de la partie d'avant ne reste pas par-dessus, à prendre les clics.</summary>
        public void ForgetAbduction()
        {
            if (_abductLayer != null) Destroy(_abductLayer.gameObject);   // son animation voit que son calque n'est plus là, et s'arrête
            _abductLayer = null;
        }

        private static string AbductionLimb(string cls, int limb)
        {
            if (cls == "serpent") return "le bout de la queue en fer-blanc";
            if (cls == "poisson") return "une nageoire en fer-blanc";
            if (cls == "chien") return limb <= 1 ? "une patte avant en fer-blanc" : "une patte arrière en fer-blanc";
            if (limb <= 1) return cls == "hibou" ? "une aile en fer-blanc" : "un bras en fer-blanc";
            return cls == "hibou" ? "une patte en fer-blanc" : "une jambe en fer-blanc";
        }

        /// <summary>Un des deux tableaux de la campagne, plein écran ; rien si l'image manque (le voile de nuit reste).</summary>
        private RawImage AbductionField(RectTransform layer, string decor)
        {
            Texture2D tex = GreyboxArt.Extra("Decors/" + decor);
            if (tex == null) return null;
            RectTransform rt = UiKit.Rect("Campagne", layer);
            var ri = rt.gameObject.AddComponent<RawImage>();
            ri.texture = tex; ri.raycastTarget = false;
            Place(rt, 960, 540, StageW, StageH);
            return ri;
        }

        private void AbductionShow(F.FlowView f, int seat, int limb, int me)
        {
            if (_topStage == null) return;
            if (_abductLayer != null) Destroy(_abductLayer.gameObject);
            string cls = (ClassOf(f, seat) ?? "").ToLowerInvariant();
            Texture2D before = FlipNamed(cls);
            Texture2D after = before != null ? (RobotVariant(before, limb) ?? before) : null;
            string who = ClueName(f, seat, me);
            // au milieu d'une phrase, « Le Rat » s'écrit « le Rat »
            string mid = who.StartsWith("Le ") || who.StartsWith("La ") || who.StartsWith("Les ") ? char.ToLowerInvariant(who[0]) + who.Substring(1) : who;
            string taken = seat == me ? "La soucoupe t'emporte." : "La soucoupe emporte " + mid + ".";
            string back = (seat == me ? "Tu reviens avec " : who + " revient avec ") + AbductionLimb(cls, limb) + ".";
            DebugAbductions++; DebugAbductionSheet = after != null ? after.name : ""; DebugAbductionLine = back;

            RectTransform layer = UiKit.Rect("Enlèvement", _topStage);
            layer.anchorMin = layer.anchorMax = new Vector2(0f, 1f);
            layer.pivot = new Vector2(0f, 1f);
            layer.sizeDelta = new Vector2(StageW, StageH);
            layer.anchoredPosition = Vector2.zero;
            _abductLayer = layer;
            var cg = layer.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            // la nuit : un voile plein, qui prend aussi les clics (un clic passe la scène)
            Image veil = Img(layer, "__aucun", "Nuit");
            veil.sprite = null;
            veil.color = new Color(0.114f, 0.102f, 0.137f, 1f); // plein : en espace linéaire, 0,95 laissait lire l'écran du dessous
            UiKit.Stretch(veil.rectTransform); veil.rectTransform.offsetMin = new Vector2(-400f, -400f); veil.rectTransform.offsetMax = new Vector2(400f, 400f);
            veil.raycastTarget = true;

            // la campagne endormie, puis la même éclairée par la soucoupe : les vaches se réveillent (dessins : Docs/maquette-vfx/enlevement.js)
            AbductionField(layer, "enlevement_nuit");
            RawImage lit = AbductionField(layer, "enlevement_rayon");
            if (lit != null) lit.color = new Color(1f, 1f, 1f, 0f);

            // le rayon : un cône vert acide, de la trappe de la soucoupe jusqu'au rond couché dans les blés, et des épis qui s'envolent dedans
            RectTransform beam = UiKit.Rect("Rayon", layer);
            Place(beam, 960, 605, 760, 740);
            var beamCg = beam.gameObject.AddComponent<CanvasGroup>();
            beamCg.alpha = 0f; beamCg.blocksRaycasts = false;
            Image cone = Img(beam, "enlevement_faisceau", "Lumière");
            if (cone.sprite == null) cone.color = new Color(AlienGreen.r, AlienGreen.g, AlienGreen.b, 0.2f);
            Local(cone.rectTransform, 0, 0, 760, 740);
            cone.raycastTarget = false;
            var straws = new RectTransform[_art != null && _art.Ui("enlevement_brin") != null ? 9 : 0];
            for (int i = 0; i < straws.Length; i++)
            {
                Image s = Img(beam, "enlevement_brin", "Épi"); s.raycastTarget = false;
                straws[i] = s.rectTransform;
                Local(straws[i], 0, 330, 36, 72);
            }

            // la carte du héros (elle monte), puis la même avec son membre en fer-blanc (elle retombe)
            const float cardW = 300f, cardH = 469f, groundY = 690f, hatchY = 250f;
            RectTransform cardA = BigCard(layer, before, 9, 6, 12, 12f, 960, groundY, cardW, cardH, 0f);
            RectTransform cardB = BigCard(layer, after, 9, 6, 12, 12f, 960, hatchY, cardW, cardH, 0f);
            cardB.gameObject.SetActive(false);

            // la soucoupe, par-dessus les cartes : elles disparaissent derrière elle
            if (_saucerTex == null) _saucerTex = Resources.Load<Texture2D>("Ovni/soucoupe");
            RectTransform saucer = UiKit.Rect("Soucoupe", layer);
            var sri = saucer.gameObject.AddComponent<RawImage>();
            sri.texture = _saucerTex;
            sri.raycastTarget = false;
            if (_saucerTex == null) sri.color = new Color(0.72f, 0.76f, 0.77f);
            const float saucerY = 170f;
            Place(saucer, 960, -200, 600, 300);

            // la phrase, en bas, sous la carte (la carte s'arrête à y 925), sur sa bande de papier
            Image strip = Img(layer, "__aucun", "Bande de la phrase"); strip.sprite = null; strip.color = UiKit.Cream; strip.raycastTarget = false;
            Place(strip.rectTransform, 960, 988, 860, 62);
            UiKit.InkOutline(strip.gameObject, 4f);
            TextMeshProUGUI line = Txt(layer, taken, 34, UiKit.Ink, false, TextAlignmentOptions.Center);
            line.fontStyle = FontStyles.Italic;
            line.enableAutoSizing = true; line.fontSizeMin = 20; line.fontSizeMax = 34;
            Place(line.rectTransform, 960, 986, 800, 54);
            line.raycastTarget = false;

            float start = Now;
            bool skipped = false, landed = false, lifted = false, swapped = false;
            MakeClickable(veil, () => { if (!skipped) { skipped = true; start = Mathf.Min(start, Now - 5.2f); } });
            Sfx.Play("presage", 0.7f, 0.7f);

            _fezAnim.Add(now =>
            {
                if (layer == null) return false;
                float t = now - start;
                // 0 à 0,5 s : la nuit tombe, la soucoupe descend
                cg.alpha = t < 5.2f ? Mathf.Clamp01(t / 0.35f) : Mathf.Clamp01(1f - (t - 5.2f) / 0.45f);
                float down = Mathf.Clamp01(t / 0.7f);
                float sy = Mathf.Lerp(-200f, saucerY, 1f - Mathf.Pow(1f - down, 3f));
                // elle se balance doucement, et repart vers le haut à la fin
                float sway = Mathf.Sin(now * 2.1f) * 14f;
                if (t > 4.6f) sy = Mathf.Lerp(saucerY, -260f, Mathf.Clamp01((t - 4.6f) / 0.6f));
                Place(saucer, 960f + sway, sy + Mathf.Sin(now * 3.3f) * 5f, 600, 300);
                saucer.localEulerAngles = new Vector3(0, 0, Mathf.Sin(now * 2.1f) * 2.5f);
                // 0,6 s : le rayon s'allume ; il s'éteint quand le héros est reposé
                float on = Mathf.Clamp01((t - 0.6f) / 0.25f) * (t > 3.9f ? Mathf.Clamp01(1f - (t - 3.9f) / 0.3f) : 1f);
                beamCg.alpha = on * (0.88f + 0.12f * Mathf.Sin(now * 17f));
                if (lit != null) lit.color = new Color(1f, 1f, 1f, on); // sans trembler : la vache endormie se verrait à travers la vache debout
                for (int i = 0; i < straws.Length; i++)
                {
                    // chacun monte à son pas, de plus en plus près du milieu, et disparaît sous la trappe
                    float u = Mathf.Repeat(t * (0.3f + 0.05f * (i % 4)) + i * 0.37f, 1f), side = (i % 2 == 0 ? -1f : 1f) * (0.35f + 0.6f * ((i * 0.618f) % 1f));
                    straws[i].anchoredPosition = new Vector2(side * Mathf.Lerp(310f, 50f, u) + Mathf.Sin(now * 2f + i) * 8f, Mathf.Lerp(-320f, 330f, u));
                    straws[i].localEulerAngles = new Vector3(0f, 0f, now * (i % 2 == 0 ? 70f : -55f) + i * 40f);
                    float z = Mathf.Lerp(1f, 0.4f, u); straws[i].localScale = new Vector3(z, z, 1f);
                }
                // 0,9 à 2,1 s : la carte monte dans le rayon, rapetisse et tourne un peu
                if (t < 2.1f)
                {
                    float k = Mathf.Clamp01((t - 0.9f) / 1.2f);
                    float e = k * k;
                    float y = Mathf.Lerp(groundY, hatchY, e);
                    float s = Mathf.Lerp(1f, 0.3f, e);
                    Place(cardA, 960f + Mathf.Sin(now * 9f) * 6f * k, y, cardW, cardH);
                    cardA.localScale = new Vector3(s, s, 1f);
                    cardA.localEulerAngles = new Vector3(0, 0, Mathf.Sin(now * 5f) * 7f * k);
                    if (k > 0f && !lifted) { lifted = true; Sfx.Play("viser", 0.7f, 0.8f); }
                }
                else if (!swapped)
                {
                    swapped = true;
                    cardA.gameObject.SetActive(false);
                    Sfx.Play("marteau", 0.6f, 1.25f); // on bricole, là-haut
                }
                // 2,1 à 2,7 s : la soucoupe tremble (rien d'autre à l'écran)
                if (t >= 2.1f && t < 2.7f) saucer.localEulerAngles = new Vector3(0, 0, Mathf.Sin(now * 40f) * 3f);
                // 2,7 à 3,4 s : il retombe, avec son membre en fer-blanc ; petit rebond à l'arrivée
                if (t >= 2.7f)
                {
                    if (!cardB.gameObject.activeSelf) cardB.gameObject.SetActive(true);
                    float k = Mathf.Clamp01((t - 2.7f) / 0.7f);
                    float e = 1f - Mathf.Pow(1f - k, 2f);
                    float y = Mathf.Lerp(hatchY, groundY, e);
                    float s = Mathf.Lerp(0.3f, 1f, e);
                    if (k >= 1f)
                    {
                        float b = Mathf.Clamp01((t - 3.4f) / 0.35f);
                        s *= 1f + Mathf.Sin(b * Mathf.PI) * 0.06f;
                        if (!landed) { landed = true; line.text = back; Sfx.Play("armure", 0.8f, 0.8f); }
                    }
                    Place(cardB, 960f, y, cardW, cardH);
                    cardB.localScale = new Vector3(s, s, 1f);
                }
                if (t > 5.7f)
                {
                    Destroy(layer.gameObject);
                    if (_abductLayer == layer) _abductLayer = null;
                    return false;
                }
                return true;
            });
        }
    }
}
