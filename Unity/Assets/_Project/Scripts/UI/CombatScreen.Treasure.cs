using System;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// La chambre au trésor (24 décembre, « trop austère ») : le coffre et les insignes. Un fond violet, des rayons d'or qui sortent du grand
    /// coffre ouvert, et chaque relique sur sa feuille : le dessin, son nom en gothique, sa phrase. Une relique d'une autre bête dit pour qui elle est.
    /// Images (tresor_coffre, tresor_sol) et maquette : Docs/maquette-vfx/tresor.js, qui lit les mesures Tr… ci-dessous.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float TrY = 466f, TrH = 424f, TrW = 352f;                          // les feuilles
        private const float TrChestY = 852f, TrChestW = 600f, TrChestH = 330f;           // le coffre, par son milieu
        private const float TrFloorY = 890f, TrRaysY = 752f, TrRaysSize = 2700f;         // le haut du sol, la bouche du coffre
        private const float TrAnyX = 1500f, TrAnyY = 776f;                               // « peu importe »
        private static readonly Color TrWall = UiKit.Hex(0x43315f), TrGold = UiKit.Hex(0x6b4c56), TrGrey = UiKit.Hex(0xbfb5a3), TrStamp = UiKit.Hex(0xddd2b8), TrSoft = UiKit.Hex(0x4a4038);

        private string _trSeen = "";   // les reliques déjà tombées sur leur feuille : un vote qui redessine l'écran ne les fait pas retomber

        /// <summary>Le mur, l'or qui rayonne, le sol et le coffre, puis le titre et la phrase.</summary>
        private void TreasureRoom(string title, string line)
        {
            if (_othersSig != "grille" && _v != null) DrawOthers(_v);   // la colonne des vies laisse la place
            Image wall = Img(_phase, "__aucun", "Mur du trésor"); wall.sprite = null; wall.color = TrWall; wall.raycastTarget = true;
            PlaceTL(wall.rectTransform, -400, -400, StageW + 800, StageH + 800);
            Image rays = Img(_phase, "notes_rayons", "Rayons d'or"); rays.raycastTarget = false;
            if (rays.sprite == null) rays.enabled = false;
            rays.color = TrGold;
            Place(rays.rectTransform, StageW * 0.5f, TrRaysY, TrRaysSize, TrRaysSize);
            RectTransform rrt = rays.rectTransform;
            _fezAnim.Add(now =>
            {
                if (rrt == null) return false;
                rrt.localEulerAngles = new Vector3(0f, 0f, Mathf.Floor(now * 8f) * 0.2f % 360f);
                return true;
            });
            Image halo = ToyPiece(_phase, "jouet_halo", StageW * 0.5f - 520f, TrRaysY - 420f, 1040f, 840f);
            if (halo != null) ToyAnim(halo.rectTransform, halo, "lueur_tresor", ToyMove.Glow);
            Image floor = Img(_phase, "tresor_sol", "Sol"); floor.raycastTarget = false;
            PlaceTL(floor.rectTransform, 0f, TrFloorY - 90f, StageW, StageH - TrFloorY + 90f);
            if (floor.sprite == null) floor.enabled = false;
            Image chest = Img(_phase, "tresor_coffre", "Coffre"); chest.raycastTarget = false;
            Place(chest.rectTransform, StageW * 0.5f, TrChestY, TrChestW, TrChestH);
            if (chest.sprite == null) chest.enabled = false;
            Image coin = ToyPiece(_phase, "jouet_piece", StageW * 0.5f - 32f, TrRaysY - 38f, 64f, 64f, 0.5f, 1f);
            if (coin != null) { ToyHit(coin, "piece_coffre", "or", 0.6f); ToyAnim(coin.rectTransform, null, "piece_coffre", ToyMove.Hop, 1.2f); }

            TextMeshProUGUI t = Gothic(Txt(_phase, title, 66, UiKit.Cream, false, TextAlignmentOptions.Center), title);
            t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMin = 34; t.fontSizeMax = 66;
            Place(t.rectTransform, 960, 128, 1200, 80);
            TextMeshProUGUI sub = Txt(_phase, line, 26, UiKit.Cream, false, TextAlignmentOptions.Center);
            sub.enableAutoSizing = true; sub.fontSizeMin = 17; sub.fontSizeMax = 26;
            Place(sub.rectTransform, 960, 200, 1500, 38);
        }

        /// <summary>Une relique sur sa feuille. « off » : elle n'est pas pour moi, sa feuille est grise et un tampon dit pour qui.</summary>
        private void TreasureSheet(F.RelicV r, int i, int n, bool mine, bool off, Action click, bool drop)
        {
            float x = RelicX(i, n), w = Mathf.Min(TrW, Mathf.Min(380f, 1500f / Mathf.Max(1, n)) - 22f);
            RectTransform holder = UiKit.Rect("Relique posée " + r.name, _phase);
            Place(holder, x, TrY, w, TrH);
            RectTransform sheet = Ticket(holder, "", "", "", w * 0.5f, TrH * 0.5f, w, TrH, i % 2 == 0 ? -0.6f : 0.7f, null, false, false, mine);
            if (off) { Image paper = sheet.Find("Papier")?.GetComponent<Image>(); if (paper != null) paper.color = TrGrey; }
            RectTransform icon = RelicIcon(sheet, r, w * 0.5f, 124f, 188f, false);
            if (icon != null)
            {
                if (off) icon.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
                else
                {
                    // la relique se balance doucement, chacune à son rythme (la rotation seulement : HoverLift garde la main sur la position)
                    float ph = Mathf.Abs((r.name ?? "").GetHashCode() % 997) * 0.01f;
                    _mapAnim.Add((now, st) => { if (icon != null) icon.localEulerAngles = new Vector3(0, 0, 2.2f * Mathf.Sin(now * 1.3f + ph)); });
                }
            }
            TextMeshProUGUI nm = Gothic(Txt(sheet, r.name, 36, UiKit.Ink, false, TextAlignmentOptions.Center), r.name);
            nm.textWrappingMode = TextWrappingModes.NoWrap; nm.enableAutoSizing = true; nm.fontSizeMin = 20; nm.fontSizeMax = 36;
            Local(nm.rectTransform, 0f, 38f, w - 40f, 48f);
            TextMeshProUGUI tx = Txt(sheet, BoldKeywords(KeepTogether(r.text)), 23, TrSoft, false, TextAlignmentOptions.Center);
            tx.textWrappingMode = TextWrappingModes.Normal; tx.enableAutoSizing = true; tx.fontSizeMin = 15; tx.fontSizeMax = 23;
            Local(tx.rectTransform, 0f, 130f, w - 52f, 126f);
            if (!string.IsNullOrEmpty(r.classId) && !off)
            {
                Image sign = Img(sheet, "signe_" + r.classId, "Pour ma bête"); sign.raycastTarget = false;
                Local(sign.rectTransform, w * 0.5f - 34f, -TrH * 0.5f + 34f, 46f, 46f);
                if (sign.sprite == null) sign.enabled = false;
            }
            if (off)
            {
                Image under = Img(sheet, "__aucun", "Papier sous le tampon"); under.sprite = null; under.color = TrStamp; under.raycastTarget = false;
                Local(under.rectTransform, 0f, -60f, Mathf.Min(290f, w - 30f) - 16f, 56f);
                under.rectTransform.localEulerAngles = new Vector3(0, 0, 7f);
                Image stamp = PvImg(sheet, "pv_tampon", "Pour qui", new Color(0, 0, 0, 0)); stamp.raycastTarget = false;
                Local(stamp.rectTransform, 0f, -60f, Mathf.Min(290f, w - 30f), 72f);
                stamp.rectTransform.localEulerAngles = new Vector3(0, 0, 7f);
                TextMeshProUGUI who = Txt(stamp.rectTransform, string.IsNullOrEmpty(r.classId) ? "PAS POUR TOI" : "POUR " + Caps(HeroName(r.classId)), 25, UiKit.Red, true, TextAlignmentOptions.Center, 2);
                Local(who.rectTransform, 0, 0, Mathf.Min(290f, w - 30f) - 44f, 46f);
                who.enableAutoSizing = true; who.fontSizeMin = 13; who.fontSizeMax = 25;
            }
            if (mine)
            {
                Image rib = Img(sheet, "ruban_titre", "Mon choix"); rib.raycastTarget = false; rib.color = UiKit.Hex(0xe8573f);
                Local(rib.rectTransform, 0f, -TrH * 0.5f + 2f, 260f, 52f);
                TextMeshProUGUI tc = Txt(rib.rectTransform, "TON CHOIX", 21, UiKit.Cream, true, TextAlignmentOptions.Center, 2);
                Local(tc.rectTransform, 0, -1, 190f, 34f); tc.enableAutoSizing = true; tc.fontSizeMin = 13; tc.fontSizeMax = 21;
            }
            Image hit = Img(holder, "__aucun", "Zone"); hit.sprite = null; hit.color = new Color(1f, 1f, 1f, 0f);
            Local(hit.rectTransform, 0f, 0f, w, TrH);
            TipOnCard(hit.rectTransform, r.text);
            if (click != null)
            {
                MakeClickable(hit, click);
                HoverLift.Add(hit, sheet, new Vector2(0f, 10f));
            }
            if (drop) TileDrop.Add(holder, 0.12f + i * 0.14f, true);
        }

        private bool TreasureFirst(F.EventV e)
        {
            string key = e.stage + "|" + string.Join(",", e.relics.Select(r => r.id));
            if (key == _trSeen) return false;
            _trSeen = key;
            return true;
        }

        /// <summary>L'écran du coffre ou des insignes : la colonne des vies, à gauche, s'efface.</summary>
        private static bool TreasureUp(F.FlowView f) => f != null && (F.FlowPhase)f.phase == F.FlowPhase.Event && f.evt != null && (f.evt.stage == 2 || f.evt.stage == 3);

        /// <summary>Le coffre : une relique par joueur ; chacun clique celle qu'il veut (ou « peu importe »).</summary>
        private void DrawChestV2(PlayerView v, F.FlowView f, F.EventV e)
        {
            TreasureRoom(string.IsNullOrEmpty(e.title) ? "Le coffre" : e.title, "Choisis ta relique. Si deux joueurs veulent la même, le sort décide.");
            bool drop = TreasureFirst(e);
            int n = e.relics.Count;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                F.RelicV r = e.relics[i];
                TreasureSheet(r, i, n, e.myRelic == i, !r.allowed, r.allowed ? () => PlayFlow(FK.PickRelic, idx) : (Action)null, drop);
            }
            bool any = e.myRelic == -1;
            KitButton(_phase, any ? "bouton_jaune" : "bouton_creme", "PEU IMPORTE", TrAnyX, TrAnyY, 300, 74, 27, UiKit.Ink, () => PlayFlow(FK.PickRelic, -1));
            TextMeshProUGUI ct = Txt(_phase, any ? "Ton choix : peu importe" : e.votedCount + " / " + f.playerCount + " ont choisi", 23, UiKit.Cream, true, TextAlignmentOptions.Center);
            Place(ct.rectTransform, TrAnyX, TrAnyY + 62f, 460, 32);
        }

        /// <summary>L'insigne : un seul joueur choisit parmi trois ; les autres regardent.</summary>
        private void DrawInsigniaV2(PlayerView v, F.FlowView f, F.EventV e)
        {
            bool chooser = e.relicFor == v.playerId;
            TreasureRoom(string.IsNullOrEmpty(e.title) ? "L'insigne" : e.title, chooser ? "Choisis ton insigne." : SeatName(e.relicFor) + " choisit son insigne.");
            bool drop = TreasureFirst(e);
            int n = e.relics.Count;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                TreasureSheet(e.relics[i], i, n, false, false, chooser ? () => PlayFlow(FK.PickRelic, idx) : (Action)null, drop);
            }
        }
    }
}
