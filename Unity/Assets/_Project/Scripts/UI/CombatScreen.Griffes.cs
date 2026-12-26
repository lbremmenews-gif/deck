using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Le bas de la carte, côté possédé (24 décembre, polissage). Avant : une bande sombre de six boutons serrés, deux lignes de texte dans chacun.
    /// Maintenant, une main de petites cartes noires : un cachet de cire et un nom. Cire rouge : un sabotage, pour toute la partie. Cire violette :
    /// un pouvoir de l'étage. Le reste (où il en est, ce qu'il fait) se lit au survol. Un pouvoir qui vise pose la question et montre les cases voisines.
    /// Pour la table : ce que le possédé peut encore faire, avec les mêmes cachets. Images : griffe_*, Docs/maquette-vfx/griffes.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float GfHeadY = 854f, GfCardY = 942f, GfCardW = 144f, GfCardH = 130f, GfStep = 153.2f, GfSealY = 42f, GfSeal = 70f, GfNameY = 97f, GfNameH = 40f, GfTagW = 62f, GfTagH = 28f;
        private const float GfLeftHeadY = 898f, GfLeftY = 960f, GfLeftSeal = 62f, GfLeftStep = 312f;

        /// <summary>Le cachet d'un coup : violet pour les pouvoirs de l'étage (l'œil, le détour, la Porte), rouge pour les sabotages.</summary>
        private static string GriffeSeal(F.GridCoupV c, bool eyes)
        {
            if (!eyes) return "ombre_sceau_" + c.id;
            if (c.id >= F.ArcanaGame.SabEyesBase && c.id <= F.ArcanaGame.SabEyesBase + F.ArcanaGame.CoupBall) return "ombre_sceau_" + (c.id - F.ArcanaGame.SabEyesBase);
            return c.id == F.ArcanaGame.CoupDoor ? "griffe_porte" : c.id == F.ArcanaGame.CoupDetour ? "griffe_detour" : "griffe_oeil";
        }

        private void GriffeHead(string title, float y, Transform into = null)
        {
            TextMeshProUGUI h = Txt(into != null ? into : _phase, title, 19, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            if (Gothic(h, title).font == _cardTitleFont && _cardTitleFont != null) h.fontSize = 27f;
            PlaceTL(h.rectTransform, GridRx, y - 17f, 480f, 34f);
            OngletFit(h, 15f, h.fontSize, false);
        }

        /// <summary>Le possédé : sa main de pouvoirs, ou la question de celui qu'il vient de choisir.</summary>
        private void GridPowers(F.FlowView f, F.GridV g)
        {
            bool eyes = f.eyesOn;
            DebugGridSixCoups = GridSixCoups(g);
            F.GridCoupV pick = GridCoupPicked(g);
            if (pick != null) { GriffeAim(g, pick, eyes); return; }

            GriffeHead("Tes pouvoirs sur la carte", GfHeadY);
            if (eyes)
            {
                TextMeshProUGUI how = Txt(_phase, "cire rouge : pour toute la partie  ·  violette : à chaque étage", 17, CountGrey, false, TextAlignmentOptions.MidlineRight);
                how.fontStyle = FontStyles.Italic;
                PlaceTL(how.rectTransform, GridRx + 400f, GfHeadY - 12f, GridRw - 420f, 24f);
                OngletFit(how, 12f, 17f, false);
            }
            for (int i = 0; i < Mathf.Min(6, g.coups.Count); i++)
            {
                F.GridCoupV c = g.coups[i];
                int id = c.id;
                bool sabE = eyes && id >= F.ArcanaGame.SabEyesBase && id <= F.ArcanaGame.SabEyesBase + F.ArcanaGame.CoupBall;
                bool ball = (!eyes || sabE) && (sabE ? id - F.ArcanaGame.SabEyesBase : id) == F.ArcanaGame.CoupBall;
                bool door = eyes && id == F.ArcanaGame.CoupDoor, detour = eyes && id == F.ArcanaGame.CoupDetour, eye = eyes && !sabE && !door && !detour;
                bool direct = c.direct || ball, ok = c.can && !c.used && (direct || c.dirs.Count > 0);
                bool aimed = detour && !c.used && c.aim >= 0 && c.aim < 4;
                bool whispered = ok && f.secret != null && (door && f.secret.whisperEye == F.ArcanaGame.DoorMoveId || detour && !aimed && f.secret.whisperEye == F.ArcanaGame.DetourId);
                string tag = c.used ? null : aimed ? Caps(GridDirNames[c.aim]) : ball && c.left > 1 ? "×" + c.left : null;
                Action act = !ok ? (Action)null : direct ? () => { _gridCoupPick = -1; PlayFlow(FK.Coup, id); } : () => { _gridCoupPick = id; Redraw(); };
                Image card = GriffeCard(i, GriffeSeal(c, eyes), c.name, ok, c.used, whispered, tag, act);
                if (ok) DebugTarget("grid:coup" + id, card);
                if (door) DebugGridDoorButton = (c.used ? "fait" : ok ? "pret" : "reserve") + (whispered ? ",souffle" : "");
                if (detour) DebugGridDetourButton = (c.used ? "fait" : aimed ? "vise" + c.aim : ok ? "pret" : "reserve") + (whispered ? ",souffle" : "");
                string why = door
                    ? (c.used ? " Déjà fait à cet étage." : !ok ? " Seulement pendant le vote de direction." : " C'est gratuit.")
                    : detour
                    ? (c.used ? " Déjà fait à cet étage." : aimed ? " C'est décidé : la table ira vers " + GridDirThe[c.aim] + "." + (ok ? " Tu peux encore changer." : "") : !ok ? " Seulement pendant le vote de direction." : " C'est gratuit.")
                    : eye
                    ? (c.used ? " Déjà ouvert à cet étage : il se rouvre à l'étage suivant." : !ok ? " Aucune case voisine ne s'y prête pour l'instant." : " C'est gratuit, une fois par étage.")
                    : ball
                    ? (c.used ? " Tu l'as déjà fait deux fois." : g.fog ? " La boule est déjà troublée." : !ok ? " Pas pendant que le Chef lit la boule." : " C'est gratuit. Il te reste " + c.left + " fois.")
                    : (c.used ? " Tu l'as déjà fait." : !ok ? " Aucune case voisine ne s'y prête pour l'instant." : " C'est gratuit, une seule fois.");
                TipOnText(card.rectTransform, c.name, c.text + why);
                DebugGridCoups++;
                if (c.used) DebugGridCoupsDone++;
            }
        }

        /// <summary>Un pouvoir qui vise : lui à gauche, puis les cases voisines qu'il peut toucher, et ANNULER au bout.</summary>
        private void GriffeAim(F.GridV g, F.GridCoupV pick, bool eyes)
        {
            GriffeHead(eyes && pick.id == F.ArcanaGame.CoupDetour ? "Où ira la table au prochain pas ?" : "Sur quelle case ?", GfHeadY);
            GriffeCard(0, GriffeSeal(pick, eyes), pick.name, true, false, false, null, null);
            int id = pick.id, slot = 1;
            foreach (int d in pick.dirs)
            {
                int dd = d;
                if (d < 0 || d >= GridDirNames.Length) continue;
                RectTransform top = GriffePlace(slot++, "griffe_papier", GridDirNames[d], out Image hit);
                F.GridCaseV to = g.cases.FirstOrDefault(c => c.x == g.x + GridDx[dd] && c.y == g.y + GridDy[dd]);
                if (to != null) { Image mini = GridMiniCase(top, to, g, 0f, 0f, 60f); Local(mini.rectTransform, 0f, GfSealY - GfCardH * 0.5f + 4f, 60f, 60f); }
                TextMeshProUGUI t = Txt(top, GridDirNames[d], 20, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
                Local(t.rectTransform, 0f, GfNameY - GfCardH * 0.5f + 2f, GfCardW - 32f, 32f);
                OngletFit(t, 12f, 20f, false);
                MakeClickable(hit, () => { _gridCoupPick = -1; PlayFlow(FK.Coup, id, dd); });
                HoverLift.Add(hit, top, new Vector2(0f, -7f));
                DebugTarget("grid:sab" + d, hit);
                DebugGridSabDirs++;
            }
            Button cancel = KitButton(_phase, "bouton_creme", "ANNULER", GridRx + GfCardW * 0.5f + slot * GfStep, GfCardY, GfCardW, 64f, 17f, UiKit.Ink, () => { _gridCoupPick = -1; Redraw(); });
            DebugTarget("grid:sabcancel", cancel.targetGraphic);
        }

        /// <summary>La place d'une petite carte dans la rangée : le fond, qui reçoit la souris et ne bouge pas, et le dessus, qui se lève au survol.</summary>
        private RectTransform GriffePlace(int slot, string sprite, string name, out Image hit)
        {
            hit = GridBox(_phase, new Color(1f, 1f, 1f, 0f), "Pouvoir " + name);
            Place(hit.rectTransform, GridRx + GfCardW * 0.5f + slot * GfStep, GfCardY, GfCardW, GfCardH);
            RectTransform top = UiKit.Rect("Dessus", hit.transform);
            UiKit.Stretch(top);
            Image back = Img(top, sprite, "Carte");
            back.raycastTarget = false;
            if (back.sprite == null) back.color = sprite == "griffe_papier" ? UiKit.Cream : GridDark;
            UiKit.Stretch(back.rectTransform);
            return top;
        }

        private Image GriffeCard(int slot, string seal, string name, bool ready, bool used, bool whispered, string tag, Action go)
        {
            RectTransform top = GriffePlace(slot, ready ? "griffe_carte_on" : "griffe_carte", name, out Image hit);
            Image wax = Img(top, seal, "Cachet");
            wax.raycastTarget = false;
            if (wax.sprite == null) wax.enabled = false; else { DebugGridSeals++; wax.color = new Color(1f, 1f, 1f, used ? 0.35f : ready ? 1f : 0.6f); }
            Local(wax.rectTransform, 0f, GfSealY - GfCardH * 0.5f, GfSeal, GfSeal);
            if (used)
            {
                Image done = Img(top, "ombre_fait", "Déjà fait");
                done.raycastTarget = false;
                if (done.sprite == null) done.enabled = false;
                Local(done.rectTransform, 0f, GfSealY - GfCardH * 0.5f, GfSeal, GfSeal);
            }
            if (whispered)
            {
                Image ring = Img(top, "oeil_vise", "Soufflé par le Murmure");
                ring.raycastTarget = false;
                if (ring.sprite == null) ring.enabled = false;
                Local(ring.rectTransform, 0f, GfSealY - GfCardH * 0.5f, GfSeal + 14f, GfSeal + 14f);
            }
            TextMeshProUGUI t = Txt(top, name, 16, ready ? UiKit.Cream : UiKit.Hex(0xa59c8c), true, TextAlignmentOptions.Center);
            t.lineSpacing = -14f;
            Local(t.rectTransform, 0f, GfNameY - GfCardH * 0.5f, GfCardW - 32f, GfNameH);
            OngletFit(t, 10f, 16f, true);
            if (tag != null)
            {
                Image tk = Img(top, "griffe_ticket", "Où il en est");
                tk.raycastTarget = false;
                if (tk.sprite == null) tk.color = UiKit.Ochre;
                Local(tk.rectTransform, GfCardW * 0.5f - GfTagW * 0.5f + 5f, -GfCardH * 0.5f + GfTagH * 0.5f - 5f, GfTagW, GfTagH);
                TextMeshProUGUI tt = Txt(tk.transform, tag, 17, UiKit.Ink, true, TextAlignmentOptions.Center);
                Local(tt.rectTransform, 0f, -1f, GfTagW - 12f, GfTagH - 4f);
                OngletFit(tt, 9f, 17f, false);
            }
            if (go == null) return hit;
            MakeClickable(hit, go);
            HoverLift.Add(hit, top, new Vector2(0f, -7f));
            return hit;
        }

        /// <summary>Pour le reste de la table : la Porte et le détour (une fois par étage), et les sabotages qui restent (jamais lesquels).</summary>
        private void GridPowersLeft(F.FlowView f, F.GridV g)
        {
            // un seul bloc : la bulle de Salem se pose à sa place et le cache le temps d'être lue, au lieu d'en couper les mots (26 décembre)
            RectTransform block = UiKit.Rect("Ce qui reste au possédé", _phase); UiKit.Stretch(block);
            GuideDouble(block);
            GriffeHead("Ce que le possédé peut encore faire", GfLeftHeadY, block);
            GriffeLeft(block, 0, "griffe_porte", F.ArcanaGame.DoorMoveName, f.doorMoveLeft, DoorLeftTip(f));
            GriffeLeft(block, 1, "griffe_detour", F.ArcanaGame.DetourName, f.detourLeft, DetourLeftTip(f));
            DebugGridDoorLine = f.doorMoveLeft ? "encore" : "fait";
            DebugGridDetourLine = f.detourLeft ? "encore" : "fait";
            if (g.sabotagesLeft < 0) return;
            // avec les yeux, « Fausser la Porte » n'existe plus (ArcanaGame.SabGone) : deux sabotages de cases, et la boule
            int left = g.sabotagesLeft, total = Mathf.Max(left, 2 + F.ArcanaGame.BallSabotages);
            float x = GridRx + 2f * GfLeftStep;
            TextMeshProUGUI t = Txt(block, "Sabotages", 20, left == 0 ? CountGrey : UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            if (left == 0) t.fontStyle |= FontStyles.Strikethrough;
            PlaceTL(t.rectTransform, x, GfLeftY - 30f, 280f, 28f);
            OngletFit(t, 13f, 20f, false);
            for (int k = 0; k < total; k++)
            {
                Image drop = Img(block, k < left ? "sabot_reste" : "sabot_parti", k < left ? "Sabotage qui lui reste" : "Sabotage parti");
                drop.raycastTarget = false;
                Place(drop.rectTransform, x + 15f + k * 36f, GfLeftY + 17f, 32f, 32f);
            }
            Image hit = GridBox(block, new Color(1f, 1f, 1f, 0f), "Sabotages du possédé (survol)");
            PlaceTL(hit.rectTransform, x - 6f, GfLeftY - 34f, 286f, 72f);
            TipOnText(hit.rectTransform, "Les sabotages du possédé", "En plus de ses trois yeux, le possédé a quatre sabotages : gâter un événement, lâcher un ange majeur (une fois chacun), et troubler la boule " + F.ArcanaGame.BallSabotages + " fois. On ne sait jamais lequel est parti. Un nouveau possédé les retrouve tous.");
            DebugGridSabDrops = left;
        }

        private void GriffeLeft(Transform block, int slot, string seal, string name, bool left, string tip)
        {
            float x = GridRx + slot * GfLeftStep, tw = GfLeftStep - GfLeftSeal - 34f;
            Image wax = Img(block, seal, name);
            wax.raycastTarget = false;
            if (wax.sprite == null) wax.enabled = false; else wax.color = new Color(1f, 1f, 1f, left ? 1f : 0.35f);
            Place(wax.rectTransform, x + GfLeftSeal * 0.5f, GfLeftY, GfLeftSeal, GfLeftSeal);
            TextMeshProUGUI t = Txt(block, name, 20, left ? UiKit.Ink : CountGrey, true, TextAlignmentOptions.MidlineLeft);
            if (!left) t.fontStyle |= FontStyles.Strikethrough;
            PlaceTL(t.rectTransform, x + GfLeftSeal + 12f, GfLeftY - 28f, tw, 56f);
            OngletFit(t, 13f, 20f, true);
            Image hit = GridBox(block, new Color(1f, 1f, 1f, 0f), name + " (survol)");
            PlaceTL(hit.rectTransform, x, GfLeftY - 34f, GfLeftStep - 16f, 68f);
            TipOnText(hit.rectTransform, name, tip);
        }
    }
}
