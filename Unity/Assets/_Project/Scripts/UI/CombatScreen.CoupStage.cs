using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// L'avis « Coup d'État » (Napoléon a vendu la place de Chef) sur la scène de théâtre (24 décembre, polissage) : avant, trois phrases en petit
    /// sur la page de droite de la carte. Maintenant : Napoléon et son acheteur coiffé du bicorne, un sceau « 250 », et la feuille à droite.
    /// Mesures Ce… lues par Docs/maquette-vfx/coup.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float CeRibY = 232f, CeCardY = 604f, CeHeroX = 700f, CeHeroW = 332f, CeHeroH = 518f, CePigX = 386f, CePigY = 668f, CePigW = 226f, CePigH = 353f;
        private const float CeSheetX = 1322f, CeSheetY = 610f, CeSheetW = 700f, CeSheetH = 540f, CeBand = 74f, CeTextH = 324f;

        private bool CoupStage(F.FlowView f, F.GridV g)
        {
            if (g.title != "Coup d'État" || f.bicorne < 0) return false;
            F.SeatV buyer = f.seats.FirstOrDefault(s => s.player == f.bicorne);
            Texture2D pig = GreyboxArt.Extra("CardFlips/flip_napoleon");
            if (buyer == null || pig == null) return false;
            DebugGridTitle = Caps(g.title);
            int cols = Deck.Vfx.CardFlipbook.Columns, rows = Deck.Vfx.CardFlipbook.Rows;
            Stage(_phase, NsRed, CeCardY, 52f);

            Image rib = Img(_phase, "ruban_titre", "Ruban"); rib.raycastTarget = false; rib.color = UiKit.Hex(0xe0ac35);
            Place(rib.rectTransform, 960f, CeRibY, 760f, 104f);
            TextMeshProUGUI head = Txt(rib.rectTransform, g.title, 48, UiKit.Ink, true, TextAlignmentOptions.Center);
            Gothic(head, g.title);
            Local(head.rectTransform, 0f, 3f, 580f, 66f); head.enableAutoSizing = true; head.fontSizeMin = 28; head.fontSizeMax = 48;

            // le vendeur derrière, l'acheteur devant : sa carte porte déjà le bicorne
            BigCard(_phase, pig, cols, rows, 12, 12f, CePigX, CePigY, CePigW, CePigH, -5f).name = "Napoléon";
            Texture2D plain = FlipNamed(buyer.classId), hat = BicorneVariant(plain);
            RectTransform hero = BigCard(_phase, hat != null ? hat : plain, cols, rows, 12, 12f, CeHeroX, CeCardY, CeHeroW, CeHeroH, 2f);
            hero.name = "Chef à vie";
            TileDrop.Add(hero, 0.15f, true);

            RectTransform sheet = UiKit.Rect("Feuille", _phase);
            Place(sheet, CeSheetX, CeSheetY, CeSheetW, CeSheetH);
            Image paper = Img(sheet, "paquet_feuille", "Papier"); paper.raycastTarget = false;
            if (paper.sprite == null) paper.color = UiKit.Cream;
            UiKit.Stretch(paper.rectTransform);
            Image band = Img(sheet, "paquet_bandeau", "Bandeau"); band.raycastTarget = false; band.color = UiKit.Hex(0x2f548f);
            Local(band.rectTransform, 0f, -(CeSheetH - CeBand) * 0.5f, CeSheetW, CeBand);
            string who = ClueName(f, buyer.player, _v != null ? _v.playerId : -1);
            TextMeshProUGUI nm = Txt(band.rectTransform, Caps(who), 30, UiKit.Cream, true, TextAlignmentOptions.Center, 3);
            Local(nm.rectTransform, 0f, 0f, CeSheetW - 60f, 48f); nm.enableAutoSizing = true; nm.fontSizeMin = 18; nm.fontSizeMax = 30;

            TextMeshProUGUI t = Txt(sheet, string.Join("\n", g.lines), 27, UiKit.Ink, false, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.paragraphSpacing = 26f; t.lineSpacing = 4f;
            t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = 27;
            Local(t.rectTransform, 0f, -CeSheetH * 0.5f + CeBand + 14f + CeTextH * 0.5f, CeSheetW - 96f, CeTextH);

            float by = CeSheetY + CeSheetH * 0.5f - 58f;
            if (g.acked) { WaitLine(_phase, WaitFor(f), by, CeSheetX, CeSheetW - 80f); return true; }
            Button b = KitButton(_phase, "bouton_jaune", "CONTINUER", CeSheetX, by, 320f, 76f, 26f, UiKit.Ink, () => PlayFlow(FK.MapAck));
            DebugTarget("grid:ack", b.targetGraphic);
            return true;
        }
    }
}
