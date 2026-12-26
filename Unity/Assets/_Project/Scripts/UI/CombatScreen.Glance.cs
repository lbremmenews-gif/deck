using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Deck.Rules.Arcana;

namespace Deck.UI
{
    /// <summary>
    /// La main d'un coup d'œil (24 décembre, confort) : au repos, on ne voit que le haut des cartes, donc ni les dégâts ni l'Armure. Une petite
    /// étiquette les écrit sur l'image : rouge à l'épée, bleue au bouclier. Elle suit le chiffre du moment (vert s'il a monté, rouge s'il a baissé,
    /// comme dans le texte) et s'efface dès que la carte se lève et se lit en entier. Lecture de la phrase : ArcanaGlance (règles).
    /// Images et maquette, mêmes mesures : node Docs/maquette-vfx/coupdoeil.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // dans le repère 384 × 600 de la carte, depuis son centre ; en haut à droite de l'image (30..354 × 80..304), le Rodage étant à gauche
        private const float GlW = 122f, GlH = 56f, GlX = 104f, GlY = -186f, GlStep = 60f, GlStub = 46f;

        /// <summary>Pour les essais : les étiquettes posées depuis le début, et la dernière.</summary>
        public int DebugGlances;
        public string DebugGlanceText = "";

        private void Glance(CardW c)
        {
            Deck.Rules.Flow.CardV meta = FlowCard(c.data.instanceId);
            bool shadow = meta != null && !string.IsNullOrEmpty(meta.shadowFull);
            string text = shadow ? meta.shadowFull : c.data.text, basis = meta == null ? "" : shadow ? meta.shadowBase : meta.textBase;
            string hit = ArcanaGlance.Damage(text), guard = ArcanaGlance.Armor(text);
            if (hit.Length + guard.Length == 0) return;
            RectTransform box = UiKit.Rect("Coup d'œil", c.root);
            Local(box, 0f, 0f, FaceW, FaceH);
            c.glance = box.gameObject.AddComponent<CanvasGroup>();
            c.glance.blocksRaycasts = false; c.glance.interactable = false;
            float y = GlY;
            if (hit.Length > 0) { GlanceTag(box, "main_degats", hit, ArcanaGlance.Damage(basis), y); y += GlStep; }
            if (guard.Length > 0) GlanceTag(box, "main_armure", guard, ArcanaGlance.Armor(basis), y);
        }

        private void GlanceTag(RectTransform box, string sprite, string label, string before, float y)
        {
            Image tag = Img(box, sprite, "Étiquette");
            tag.raycastTarget = false;
            if (tag.sprite == null) tag.color = UiKit.Cream;
            Local(tag.rectTransform, GlX, y, GlW, GlH);
            int now = ArcanaGlance.Total(label), was = ArcanaGlance.Total(before);
            TextMeshProUGUI t = Txt(tag.transform, label, 38, was == 0 || now == was ? UiKit.Ink : now > was ? NumberUp : NumberDown, true, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true; t.fontSizeMin = 20; t.fontSizeMax = 38;
            Local(t.rectTransform, GlStub * 0.5f, 0f, GlW - GlStub - 12f, GlH - 8f);
            DebugGlances++; DebugGlanceText = label;
        }

        /// <summary>L'étiquette n'est là que sur une carte au repos : dès que la carte grandit (survol, visée) ou part, sa phrase prend le relais.</summary>
        private static void TickGlance(CardW c)
        {
            if (c.glance == null) return;
            float a = c.state == 0 ? Mathf.Clamp01((0.64f - c.scale) / 0.06f) : 0f;
            if (!Mathf.Approximately(c.glance.alpha, a)) c.glance.alpha = a;
        }
    }
}
