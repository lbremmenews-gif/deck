using System.Linq;
using UnityEngine;
using F = Deck.Rules.Flow;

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

            NewsRibbon(g.title, 760f);

            // le vendeur derrière, l'acheteur devant : sa carte porte déjà le bicorne
            BigCard(_phase, pig, cols, rows, 12, 12f, CePigX, CePigY, CePigW, CePigH, -5f).name = "Napoléon";
            Texture2D plain = FlipNamed(buyer.classId), hat = BicorneVariant(plain);
            RectTransform hero = BigCard(_phase, hat != null ? hat : plain, cols, rows, 12, 12f, CeHeroX, CeCardY, CeHeroW, CeHeroH, 2f);
            hero.name = "Chef à vie";
            if (StageFirst(g)) TileDrop.Add(hero, 0.15f, true);

            NewsSheet(f, g, Caps(ClueName(f, buyer.player, _v != null ? _v.playerId : -1)), UiKit.Hex(0x2f548f)); // CombatScreen.NewsStage.cs
            return true;
        }
    }
}
