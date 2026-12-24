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
    /// L'onglet sombre du possédé, avec les trois yeux (24 décembre, polissage ; Loïc : « tous les textes c'est tout collé, tout serré »). Avant :
    /// huit rubriques en petit sur une double page noire. Maintenant : ses pouvoirs sont des cartes de tarot noires sur la scène violette, l'état
    /// écrit en haut, et une carte prête se joue d'un clic. Le Murmure parle au-dessus, deux rappels dessous. Les règles qui ne changent jamais
    /// (ce que sait la table, la Révélation, le dernier combat) ont leur page, « COMMENT GAGNER ».
    /// Images et maquettes : Docs/maquette-vfx/onglet-sombre.js, qui lit les mesures Os….
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float OsTitleY = 144f, OsSubY = 190f, OsSayY = 266f, OsSayW = 1300f, OsSayH = 112f;
        private const float OsCardY = 582f, OsCardW = 340f, OsCardH = 470f, OsStep = 366f, OsBand = 58f, OsPicY = 146f, OsPic = 156f, OsNameY = 254f, OsWhenY = 290f, OsBodyY = 314f, OsBodyH = 132f;
        private const float OsNoteY = 880f, OsNoteW = 700f, OsNoteH = 84f, OsNoteDx = 364f, OsFootY = 990f;
        private const float OsRuleY = 576f, OsRuleH = 640f, OsSideW = 420f, OsMidW = 570f, OsSideDx = 522f;

        /// <summary>Tests : la dernière page ouverte, 1 les pouvoirs, 2 « Comment gagner ».</summary>
        public int DebugOngletPage { get; private set; }

        private void OngletScene()
        {
            ClosePopup();
            _popupOpen = true;
            DebugShadowOpen = true; DebugShadowSeals = DebugShadowSealsDone = 0; DebugShadowObjective = "";
            Stage(_popup, 2, OsCardY, 0f);
            TextMeshProUGUI title = Txt(_popup, "Onglet sombre", 60, UiKit.Cream, true, TextAlignmentOptions.Center);
            Place(title.rectTransform, 960f, OsTitleY, 1100f, 88f);
            TextMeshProUGUI sub = Txt(_popup, "Toi seul vois cette page.", 23, UiKit.Cream, false, TextAlignmentOptions.Center);
            sub.fontStyle = FontStyles.Italic;
            Place(sub.rectTransform, 960f, OsSubY, 1000f, 36f);
            Gothic(title, DebugOngletPage == 2 ? "Comment gagner" : "Onglet sombre");
        }

        /// <summary>Première page : le Murmure, les pouvoirs en cartes, ce qui reste à jouer sur la carte et la fausse piste.</summary>
        private void OngletPowers(F.FlowView f, F.SecretV s)
        {
            DebugOngletPage = 1;
            OngletScene();
            bool inCombat = (F.FlowPhase)f.phase == F.FlowPhase.Combat;
            bool jailed = _v != null && f.seats.Any(x => x.player == _v.playerId && x.prison);   // en prison : ni œil de combat, ni Révélation

            // le Murmure : ce que Melchisédech souffle maintenant
            bool said = !string.IsNullOrEmpty(s.whisper);
            DebugShadowWhisper = s.whisper ?? "";
            Image say = Img(_popup, "onglet_murmure", "Murmure"); say.raycastTarget = false;
            if (say.sprite == null) say.color = UiKit.Hex(0x7d2219);
            Place(say.rectTransform, 960f, OsSayY, OsSayW, OsSayH);
            TextMeshProUGUI wt = Txt(say.rectTransform, KeepTogether(said ? s.whisper : "Rien à te souffler pour l'instant."), 25, UiKit.Cream, false, TextAlignmentOptions.MidlineLeft);
            wt.fontStyle = FontStyles.Italic; wt.textWrappingMode = TextWrappingModes.Normal;
            Local(wt.rectTransform, 52f, -9f, OsSayW - 210f, OsSayH - 46f);
            wt.enableAutoSizing = true; wt.fontSizeMin = 14f; wt.fontSizeMax = 25f;

            F.EyeV d = s.doorMove;
            bool door = d != null && d.id >= 0;
            int n = Mathf.Min(3, s.eyes.Count) + (door ? 1 : 0), at = 0;
            var states = new List<string>();
            DebugShadowWhisperEye = -1;
            for (int i = 0; i < s.eyes.Count && i < 3; i++)
            {
                F.EyeV e = s.eyes[i];
                string st = e.lost ? "perdu" : e.used ? "ferme" : e.ready ? "pret" : "reserve";
                states.Add(st);
                bool whispered = st == "pret" && s.whisperEye == e.id;
                if (whispered) DebugShadowWhisperEye = e.id;
                string label, when;
                switch (st)
                {
                    case "perdu": label = "PERDU"; when = "Il manquera au dernier combat."; break;
                    case "ferme": label = "DÉJÀ OUVERT"; when = "Il se rouvre à l'étage suivant."; break;
                    case "pret": label = "PRÊT"; when = e.combat ? "Clique-le pour viser." : "Au bas de la carte."; break;
                    default: label = "EN RÉSERVE"; when = !e.combat ? "Sur la carte, pendant le vote." : jailed ? "Pas depuis la prison." : inCombat ? "En combat, mais pas maintenant." : "Au prochain combat."; break;
                }
                // un œil de combat prêt se clique : la page se ferme et on vise (comme depuis « Pouvoirs maudits »)
                int power = e.a;
                Action aim = st == "pret" && e.combat && inCombat && e.a >= 0 ? () => { ClosePopup(); CancelAim(); _aimPower = power; _aimPowerHero = -1; _aimByClick = true; } : (Action)null;
                OngletCard(at++, n, st == "pret" || st == "reserve" ? "oeil_pret" : "oeil_" + st, st, label, e.name, when, EyeBody(e), whispered, "oeil_" + e.id, aim);
            }
            DebugShadowEyeStates = string.Join(",", states);

            // « Déplacer la Porte » (13 décembre au soir) : ce n'est pas un œil, mais il se joue pareil, une fois par étage
            DebugShadowDoorState = "";
            if (door)
            {
                string st = d.used ? "fait" : d.ready ? "pret" : "reserve";
                DebugShadowDoorState = st;
                bool whispered = st == "pret" && s.whisperEye == d.id;
                if (whispered) DebugShadowWhisperEye = d.id;
                int a = d.a;
                OngletCard(at, n, d.used ? "porte_faite" : "porte_prete", st, st == "fait" ? "DÉJÀ FAIT" : st == "pret" ? "PRÊT" : "EN RÉSERVE", d.name,
                    st == "fait" ? "Déjà déplacée à cet étage." : st == "pret" ? "Clique la porte." : "Sur la carte, pendant le vote.",
                    "Elle change de case. Les annonces ne valent plus rien, et " + (f.grid != null && f.grid.chiefPerFloor ? "le Chef relit la boule." : "on élit un nouveau Chef."),
                    whispered, "porte_deplacer", st == "pret" && a >= 0 ? () => { ClosePopup(); PlayFlow(FK.Coup, a); } : (Action)null);
            }

            bool sabs = f.grid != null && f.grid.on && f.grid.sabotagesLeft >= 0, both = sabs && f.clues;
            if (sabs) OngletNote("AU BAS DE LA CARTE", ShadowMapLine(f, s), both ? -OsNoteDx : 0f, null, null);
            if (f.clues) OngletNote("TA FAUSSE PISTE", PlantLine(f), both ? OsNoteDx : 0f, f.plantsLeft <= 0 ? null : f.plantTarget >= 0 ? "CHANGER" : "DONNER", () => { ClosePopup(); ShowPlantPopup(); });

            KitButton(_popup, "bouton_sombre", "COMMENT GAGNER", 960f - 135f, OsFootY, 330f, 68f, 21, UiKit.Cream, () => OngletRules(f, s));
            KitButton(_popup, "bouton_creme", "FERMER", 960f + 185f, OsFootY, 230f, 68f, 21, UiKit.Ink, ClosePopup);
        }

        /// <summary>Un pouvoir : une carte noire, son état sur le bandeau, son dessin, son nom, quand il se joue, ce qu'il fait. Prête : elle se lève et se clique.</summary>
        private void OngletCard(int i, int n, string pic, string state, string label, string name, string when, string body, bool whispered, string target, Action go)
        {
            bool ready = state == "pret", gone = state == "ferme" || state == "fait" || state == "perdu";
            RectTransform place = UiKit.Rect("Pouvoir " + name, _popup), card = UiKit.Rect("Dessus", place); // TileDrop tient la place, le survol lève le dessus
            Place(place, 960f + (i - (n - 1) * 0.5f) * OsStep, OsCardY, OsCardW, OsCardH);
            UiKit.Stretch(card);
            Image back = Img(card, ready ? "onglet_carte_on" : "onglet_carte", "Carte");
            if (back.sprite == null) back.color = ShadowNight;
            UiKit.Stretch(back.rectTransform);
            const float top = -OsCardH * 0.5f;
            Color ink = gone ? UiKit.Hex(0xa59c8c) : UiKit.Cream;

            TextMeshProUGUI st = Txt(card, label, 21, ready ? UiKit.Ink : state == "perdu" ? EyeLost : UiKit.Hex(0xcfc4ab), true, TextAlignmentOptions.Center, 3);
            Local(st.rectTransform, 0f, top + OsBand * 0.5f + 5f, OsCardW - 50f, 34f);
            OngletFit(st, 13f, 21f, false);

            Image icon = Img(card, pic, name); icon.raycastTarget = false; icon.preserveAspect = true;
            if (icon.sprite == null) icon.enabled = false; else if (!ready) icon.color = new Color(1f, 1f, 1f, gone ? 0.55f : 0.8f);
            Local(icon.rectTransform, 0f, top + OsPicY, OsPic, OsPic);
            if (whispered)
            {
                Image ring = Img(card, "oeil_vise", "Soufflé : " + name); ring.raycastTarget = false;
                if (ring.sprite == null) ring.enabled = false;
                Local(ring.rectTransform, 0f, top + OsPicY, OsPic + 8f, OsPic + 8f);
            }

            TextMeshProUGUI nm = Txt(card, name, 28, ink, true, TextAlignmentOptions.Center);
            Local(nm.rectTransform, 0f, top + OsNameY, OsCardW - 44f, 40f);
            OngletFit(nm, 17f, 28f, false);
            TextMeshProUGUI w = Txt(card, when, 18, ready ? UiKit.Ochre : gone ? ink : EyeSteel, false, TextAlignmentOptions.Center);
            w.fontStyle = FontStyles.Italic;
            Local(w.rectTransform, 0f, top + OsWhenY, OsCardW - 44f, 28f);
            OngletFit(w, 12f, 18f, false);
            TextMeshProUGUI t = Txt(card, KeepTogether(body), 21, ink, false, TextAlignmentOptions.Center);
            Local(t.rectTransform, 0f, top + OsBodyY + OsBodyH * 0.5f, OsCardW - 60f, OsBodyH);
            OngletFit(t, 13f, 21f, true);

            TileDrop.Add(place, i * 0.07f, true);
            if (go == null) return;
            back.raycastTarget = true;
            MakeClickable(back, go);
            HoverLift.Add(back, card, new Vector2(0f, -8f));
            DebugTarget(target, back);
        }

        /// <summary>Un rappel sous les cartes : le mot rouge, une phrase courte, et parfois un bouton.</summary>
        private void OngletNote(string head, string text, float dx, string button, Action go)
        {
            RectTransform slip = UiKit.Rect("Rappel " + head, _popup);
            Place(slip, 960f + dx, OsNoteY, OsNoteW, OsNoteH);
            Image paper = Img(slip, "onglet_rappel", "Papier"); paper.raycastTarget = false;
            if (paper.sprite == null) paper.color = UiKit.Cream;
            UiKit.Stretch(paper.rectTransform);
            float room = OsNoteW - 60f - (button != null ? 190f : 0f), x = -OsNoteW * 0.5f + 32f + room * 0.5f;
            TextMeshProUGUI h = Txt(slip, head, 18, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 3);
            Local(h.rectTransform, x, -19f, room, 28f);
            OngletFit(h, 11f, 18f, false);
            TextMeshProUGUI t = Txt(slip, text, 22, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
            Local(t.rectTransform, x, 13f, room, 34f);
            OngletFit(t, 13f, 22f, false);
            if (button == null) return;
            Button b = KitButton(slip, "bouton_jaune", button, 0, 0, 176, 58, 18, UiKit.Ink, go);
            Local((RectTransform)b.transform, OsNoteW * 0.5f - 112f, 0f, 176f, 58f);
            OngletFit(b.GetComponentInChildren<TextMeshProUGUI>(), 11f, 18f, false);
            DebugTarget("secret:plant", b.targetGraphic);
        }

        /// <summary>Seconde page, « Comment gagner » : ce que sait la table, la Révélation, le dernier combat.</summary>
        private void OngletRules(F.FlowView f, F.SecretV s)
        {
            DebugOngletPage = 2;
            OngletScene();
            bool jailed = _v != null && f.seats.Any(x => x.player == _v.playerId && x.prison);
            RectTransform know = OngletSheet("CE QUE SAIT LA TABLE", -OsSideDx, OsSideW, UiKit.Hex(0x2f548f));
            OngletLines(know, OsSideW, new[] { "En combat, elle voit l'œil s'ouvrir, jamais qui l'a voulu.", "Si elle te démasque, Melchisédech perd un œil." });
            if (f.seats.Count >= 3)
            {
                RectTransform mid = OngletSheet("LA RÉVÉLATION", 0f, OsMidW, UiKit.Hex(0xa8321f));
                // le détail (le trophée des vainqueurs, la réserve de PV) reste dans la bulle du bouton SE RÉVÉLER
                OngletStep(mid, 0, "oeil_ciel_rouge", "Tu te révèles", "Toi contre la table, une seule fois, avec ton propre deck.");
                OngletStep(mid, 1, "picto_couronne", "Si tu gagnes", "La partie est à toi.");
                OngletStep(mid, 2, "oeil_ferme_encre", "Si tu perds", "Tu reprends ton premier deck, et Melchisédech change d'hôte.");
                TextMeshProUGUI where = Txt(mid, jailed ? "pas depuis la prison" : f.grid != null && f.grid.canReveal ? "le bouton rouge, en combat" : f.grid != null && f.grid.revealUsed ? "à l'étage suivant" : "en combat, à partir du 2e étage", 21, UiKit.Hex(0x5a5048), false, TextAlignmentOptions.Center);
                where.fontStyle = FontStyles.Italic;
                Local(where.rectTransform, 0f, OsRuleH * 0.5f - 46f, OsMidW - 60f, 34f);
                OngletFit(where, 14f, 21f, false);
            }
            RectTransform last = OngletSheet("LE DERNIER COMBAT", OsSideDx, OsSideW, UiKit.Hex(0x5d4585));
            OngletLines(last, OsSideW, s.finalShort.Count > 0 ? s.finalShort.Take(4).ToArray() : new[] { "Reste caché : tu y joueras Melchisédech." });
            KitButton(_popup, "bouton_sombre", "MES POUVOIRS", 960f - 135f, OsFootY, 330f, 68f, 21, UiKit.Cream, () => OngletPowers(f, s));
            KitButton(_popup, "bouton_creme", "FERMER", 960f + 185f, OsFootY, 230f, 68f, 21, UiKit.Ink, ClosePopup);
        }

        private RectTransform OngletSheet(string head, float dx, float w, Color hue)
        {
            RectTransform sheet = UiKit.Rect("Feuille " + head, _popup);
            Place(sheet, 960f + dx, OsRuleY, w, OsRuleH);
            Image paper = Img(sheet, "paquet_feuille", "Papier"); paper.raycastTarget = false;
            if (paper.sprite == null) paper.color = UiKit.Cream;
            UiKit.Stretch(paper.rectTransform);
            Image band = Img(sheet, "paquet_bandeau", "Bandeau"); band.raycastTarget = false; band.color = hue;
            Local(band.rectTransform, 0f, -OsRuleH * 0.5f + 38f, w, 76f);
            TextMeshProUGUI t = Txt(band.rectTransform, head, 25, UiKit.Cream, true, TextAlignmentOptions.Center, 2);
            Local(t.rectTransform, 0f, 0f, w - 44f, 44f);
            OngletFit(t, 15f, 25f, false);
            return sheet;
        }

        /// <summary>Des phrases courtes, une par ligne de la feuille, chacune sous sa petite paupière.</summary>
        private void OngletLines(RectTransform sheet, float w, IList<string> lines)
        {
            float room = OsRuleH - 76f - 30f, step = room / Mathf.Max(2, lines.Count), y0 = -OsRuleH * 0.5f + 76f + 14f;
            for (int i = 0; i < lines.Count; i++)
            {
                float y = y0 + i * step;
                Image dot = Img(sheet, "oeil_ciel_rouge", "Puce"); dot.raycastTarget = false; dot.preserveAspect = true;
                if (dot.sprite == null) dot.enabled = false;
                Local(dot.rectTransform, 0f, y + 46f, 124f, 88f);
                TextMeshProUGUI t = Txt(sheet, KeepTogether(lines[i]), 26, UiKit.Ink, false, TextAlignmentOptions.Top);
                Local(t.rectTransform, 0f, y + 94f + (step - 104f) * 0.5f, w - 70f, step - 104f);
                OngletFit(t, 13f, 26f, true);
            }
        }

        /// <summary>Un temps de la Révélation : le dessin à gauche, deux ou trois mots, une phrase dessous.</summary>
        private void OngletStep(RectTransform sheet, int i, string sprite, string title, string text)
        {
            const float step = 150f, tw = OsMidW - 210f;
            float y = -OsRuleH * 0.5f + 76f + 26f + i * step + step * 0.5f;
            Image im = Img(sheet, sprite, title); im.raycastTarget = false; im.preserveAspect = true;
            if (im.sprite == null) im.enabled = false;
            Local(im.rectTransform, -OsMidW * 0.5f + 92f, y, 108f, 84f);
            float x = OsMidW * 0.5f - 36f - tw * 0.5f;
            TextMeshProUGUI t = Txt(sheet, title, 27, UiKit.Hex(0xa8321f), true, TextAlignmentOptions.MidlineLeft);
            Local(t.rectTransform, x, y - 38f, tw, 38f);
            OngletFit(t, 17f, 27f, false);
            TextMeshProUGUI b = Txt(sheet, KeepTogether(text), 23, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            Local(b.rectTransform, x, y + 28f, tw, 90f);
            OngletFit(b, 14f, 23f, true);
        }

        private static void OngletFit(TextMeshProUGUI t, float min, float max, bool wrap)
        {
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.enableAutoSizing = true; t.fontSizeMin = min; t.fontSizeMax = max;
            t.raycastTarget = false;
        }
    }
}
