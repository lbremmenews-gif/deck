using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// La couleur derrière le dessin d'une carte (24 décembre : des bêta-testeurs trouvaient le jeu « trop austère », et une main de cinq cartes était cinq fois
    /// le même papier crème). Les illustrations sont détourées (Docs/maquette-vfx/outils/fonddecarte.py) : la couleur se glisse dessous et dit la sorte
    /// de carte d'un coup d'œil. Corail : attaque ; bleu : parade ; violet : pouvoir ; or : Melchisédech ; gris : malédiction.
    /// Une image qui a son propre fond (les cartes du Hibou en Ombre, une nuit) le garde : elle cache la couleur.
    /// </summary>
    public static class CardTint
    {
        public const string BackName = "Couleur du dessin";
        private static readonly Color Attack = UiKit.Hex(0xe8946a), Parry = UiKit.Hex(0x8fb4d6), Power = UiKit.Hex(0xb39ad2), Boss = UiKit.Hex(0xd9b04a), Curse = UiKit.Hex(0xa39f9a);

        /// <summary>La couleur d'une sorte de carte : « attaque » (règles) ou « Attaque » (écran).</summary>
        public static Color Of(string kind)
        {
            string k = (kind ?? "").ToLowerInvariant();
            if (k.StartsWith("attaque")) return Attack;
            if (k.StartsWith("parade")) return Parry;
            if (k.StartsWith("pouvoir")) return Power;
            if (k.StartsWith("boss") || k.StartsWith("melch")) return Boss;
            return Curse;
        }

        private static Dictionary<string, string> _kinds;

        /// <summary>La même, d'après l'image seule (vignettes des avis, notes) : la sorte de la carte qui porte ce nom ; or si aucune.</summary>
        public static Color OfArt(string id)
        {
            if (_kinds == null)
            {
                _kinds = new Dictionary<string, string>();
                F.CodexV all = F.ArcanaGame.CodexOf();
                foreach (F.CodexClassV c in all.classes) foreach (F.CardV v in c.cards) _kinds[v.id] = v.kind;
                foreach (F.CardV v in all.neutral) _kinds[v.id] = v.kind;
                foreach (F.CardV v in all.boss) _kinds[v.id] = v.kind;
            }
            return !string.IsNullOrEmpty(id) && _kinds.TryGetValue(id, out string k) ? Of(k) : Boss;
        }

        /// <summary>Glisse la couleur sous un dessin déjà posé : même place, même recadrage. À appeler après l'avoir placé.</summary>
        public static RawImage Back(RawImage art, Color color)
        {
            if (art == null) return null;
            RectTransform from = art.rectTransform, rt = UiKit.Rect(BackName, from.parent);
            rt.anchorMin = from.anchorMin; rt.anchorMax = from.anchorMax; rt.pivot = from.pivot;
            rt.anchoredPosition = from.anchoredPosition; rt.sizeDelta = from.sizeDelta;
            rt.localRotation = from.localRotation; rt.localScale = from.localScale;
            rt.SetSiblingIndex(from.GetSiblingIndex());
            var back = rt.gameObject.AddComponent<RawImage>();
            back.texture = GreyboxArt.Extra("Ui/carte_fond_dessin"); back.uvRect = art.uvRect;
            back.color = color; back.raycastTarget = false;
            if (back.texture == null) back.enabled = false;   // sans l'image : le papier, comme avant
            return back;
        }
    }
}
