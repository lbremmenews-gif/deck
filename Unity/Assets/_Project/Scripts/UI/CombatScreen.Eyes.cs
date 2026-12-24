using System.Collections.Generic;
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
    /// « Les trois yeux de Melchisédech » (refonte du possédé du 13 décembre, Docs/POSSEDE.md) : ce que l'écran en montre.
    ///  - la page noire du possédé : ses trois yeux à gauche (prêt, déjà ouvert, perdu), le Murmure et « ce que sait la table » à droite
    ///    (maquette ArtDirection : les_trois_yeux_page_noire.jpg, dessins Docs/maquette-vfx/yeux.js) ;
    ///  - le signet « ONGLET SOMBRE » qui rougeoie quand un œil peut s'ouvrir ;
    ///  - en combat, pour toute la table : l'œil qui s'ouvre sur la carte visée (rouge sur un héros, or sur un ange) et un bandeau de papier
    ///    qui dit ce qu'il fait, sans jamais dire qui l'a voulu.
    /// La barre du haut (les trois yeux à la place de la Dîme) est dans CombatScreen.Top.cs.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private static readonly Color EyeSteel = UiKit.Hex(0x9fb0c4), EyeLost = UiKit.Hex(0xd98a76);

        /// <summary>Pour le test : les états des yeux sur la page noire (« pret », « reserve », « ferme », « perdu »), l'œil soufflé, le Murmure.</summary>
        public string DebugShadowEyeStates = "";
        public int DebugShadowWhisperEye = -1;
        public string DebugShadowWhisper = "";
        /// <summary>Pour le test : le dernier œil ouvert vu en combat (« mauvais_oeil » ou « oeil_reveil »), sur quelle unité, et son bandeau.</summary>
        public string DebugEyeFx = "";
        public int DebugEyeFxTarget = -1;
        public string DebugEyeStrip = "";
        public float DebugEyeFxAt = -10f;

        /// <summary>La règle d'un œil, sans « En combat : » ni « Sur la carte : » (la ligne au-dessus le dit) ni ce que la page de droite dit déjà.</summary>
        private static string EyeBody(F.EyeV e)
        {
            string t = e.text ?? "";
            foreach (string head in new[] { "En combat : ", "Sur la carte : " })
                if (t.StartsWith(head, System.StringComparison.Ordinal) && t.Length > head.Length) { t = t.Substring(head.Length); t = char.ToUpper(t[0]) + t.Substring(1); break; }
            int seen = t.IndexOf(" La table le voit", System.StringComparison.Ordinal);
            return seen > 0 ? t.Substring(0, seen) : t;
        }

        /// <summary>
        /// Un pouvoir de la page noire : le dessin à gauche, le nom et son état sur une ligne, où et quand sur la suivante, puis ce qu'il fait.
        /// Rend le dessin (null sans image) : c'est lui qu'on clique.
        /// </summary>
        private Image ShadowPower(RectTransform panel, string sprite, float size, bool faint, bool whispered, string name, string state, Color stateInk,
                                  string when, string body, bool dim, float lx, float lw, float cy)
        {
            Image icon = Img(panel, sprite, name);
            bool art = icon.sprite != null;
            if (art) { icon.color = faint ? new Color(1f, 1f, 1f, 0.5f) : Color.white; Local(icon.rectTransform, lx + 70f, cy, size, size); }
            else icon.gameObject.SetActive(false);
            if (whispered)
            {
                Image ring = Img(panel, "oeil_vise", "Soufflé : " + name);
                if (ring.sprite != null) { ring.color = Color.white; Local(ring.rectTransform, lx + 70f, cy, size + 4f, size + 4f); } else ring.gameObject.SetActive(false);
            }
            float tx = lx + 160f, tw = lw - 160f;
            TextMeshProUGUI n = Txt(panel, name, 25, dim ? ShadowDim : UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
            Local(n.rectTransform, tx + tw * 0.5f, cy - 40f, tw, 32f);
            TextMeshProUGUI st = Txt(panel, state, 14, stateInk, true, TextAlignmentOptions.MidlineRight, 2);
            Local(st.rectTransform, tx + tw * 0.5f, cy - 40f, tw, 24f);
            TextMeshProUGUI wt = Txt(panel, when, 16, dim ? ShadowDim : EyeSteel, false, TextAlignmentOptions.MidlineLeft);
            wt.fontStyle = FontStyles.Italic;
            Local(wt.rectTransform, tx + tw * 0.5f, cy - 13f, tw, 22f);
            ShadowText(panel, KeepTogether(body), 18, dim ? ShadowDim : UiKit.Cream, tx, cy + 6f, tw, 50f);
            return art ? icon : null;
        }

        /// <summary>
        /// La page noire, avec les trois yeux : appelée par ShowSecretPopup quand la vue dit eyesOn. Refaite le 21 décembre (Loïc : « tous les textes
        /// c'est tout collé, tout serré, je veux plus voir de texte comme ça, et plus concis aussi ») : à gauche les quatre pouvoirs, à droite le
        /// Murmure, ce que sait la table en deux lignes, la Révélation en trois dessins et le dernier combat en lignes courtes (finalShort).
        /// </summary>
        private void ShadowEyes(RectTransform panel, F.FlowView f, F.SecretV s, float W, float H)
        {
            bool inCombat = (F.FlowPhase)f.phase == F.FlowPhase.Combat;
            bool jailed = _v != null && f.seats.Any(x => x.player == _v.playerId && x.prison);   // en prison : ni œil de combat, ni Révélation

            // ---------------- page de gauche : les trois yeux et la Porte, quatre rangs de 134
            const float lx = -680f, lw = 620f, row0 = -186f, rowStep = 134f;
            ShadowHead(panel, "TES TROIS YEUX", lx, -270f, lw);
            TextMeshProUGUI per = Txt(panel, "chacun une fois par étage", 16, ShadowDim, false, TextAlignmentOptions.MidlineRight);
            per.fontStyle = FontStyles.Italic;
            Local(per.rectTransform, lx + lw * 0.5f, -270f, lw, 24f);
            var states = new List<string>();
            DebugShadowWhisperEye = -1;
            for (int i = 0; i < s.eyes.Count && i < 3; i++)
            {
                F.EyeV e = s.eyes[i];
                string st = e.lost ? "perdu" : e.used ? "ferme" : e.ready ? "pret" : "reserve";
                states.Add(st);
                bool live = st == "pret" || st == "reserve", whispered = st == "pret" && s.whisperEye == e.id;
                string label, when;
                Color ink;
                switch (st)
                {
                    case "perdu": label = "PERDU"; when = "Il manquera au dernier combat."; ink = EyeLost; break;
                    case "ferme": label = "DÉJÀ OUVERT"; when = "Il se rouvre à l'étage suivant."; ink = ShadowDim; break;
                    case "pret": label = "PRÊT"; when = e.combat ? "Clique-le pour viser." : "Au bas de la carte."; ink = UiKit.Ochre; break;
                    default: label = "EN RÉSERVE"; when = !e.combat ? "Sur la carte, pendant le vote." : jailed ? "Pas depuis la prison." : inCombat ? "En combat, mais pas maintenant." : "Au prochain combat."; ink = ShadowDim; break;
                }
                Image icon = ShadowPower(panel, live ? "oeil_pret" : "oeil_" + st, 120f, st == "reserve", whispered, e.name, label, ink, when, EyeBody(e), !live, lx, lw, row0 + i * rowStep);
                if (whispered) DebugShadowWhisperEye = e.id;
                // un œil de combat prêt se clique : la page se ferme et on vise (comme depuis « Pouvoirs maudits »)
                if (st == "pret" && e.combat && inCombat && icon != null && e.a >= 0)
                {
                    int power = e.a;
                    MakeClickable(icon, () => { ClosePopup(); CancelAim(); _aimPower = power; _aimPowerHero = -1; _aimByClick = true; });
                    HoverLift.Add(icon, icon.rectTransform, new Vector2(0f, -3f));
                    DebugTarget("oeil_" + e.id, icon);
                }
            }
            DebugShadowEyeStates = string.Join(",", states);
            ShadowDoorRow(panel, f, s, lx, lw, row0 + 3f * rowStep);

            // dessous, deux rappels côte à côte : ce qui se joue au bas de la carte (le détour, les sabotages) et la fausse piste
            bool sabs = f.grid != null && f.grid.on && f.grid.sabotagesLeft >= 0;
            if (sabs || f.clues) ShadowRule(panel, lx, 298f, lw);
            if (sabs) ShadowNote(panel, "AU BAS DE LA CARTE", ShadowMapLine(f, s), lx, 310f);
            if (f.clues) ShadowNote(panel, "TA FAUSSE PISTE", PlantLine(f), sabs ? lx + 320f : lx, 310f);
            PlantButton(panel, f, H * 0.5f - 58f);

            // ---------------- page de droite : le Murmure, ce que sait la table, la Révélation, le dernier combat
            const float rx = 60f, rw = 620f;
            ShadowHead(panel, "LE MURMURE", rx, -270f, rw);
            bool said = !string.IsNullOrEmpty(s.whisper);
            DebugShadowWhisper = s.whisper ?? "";
            Image bubble = Img(panel, "oeil_murmure", "Murmure");
            const float bTop = -250f;
            if (bubble.sprite != null)
            {
                bubble.color = said ? Color.white : new Color(1f, 1f, 1f, 0.4f);
                Local(bubble.rectTransform, rx + rw * 0.5f, bTop + 70.5f, 620f, 141f);
            }
            else { bubble.sprite = null; bubble.color = new Color(0.54f, 0.16f, 0.11f, said ? 0.9f : 0.35f); Local(bubble.rectTransform, rx + rw * 0.5f, bTop + 70.5f, 600f, 116f); }
            TextMeshProUGUI wt = ShadowText(panel, KeepTogether(said ? s.whisper : "Rien à te souffler pour l'instant."),
                19, said ? UiKit.Cream : ShadowDim, rx + 94f, bTop + 16f, 496f, 108f, TextAlignmentOptions.MidlineLeft);
            wt.fontStyle = FontStyles.Italic;
            wt.fontSizeMin = 13f;

            ShadowHead(panel, "CE QUE SAIT LA TABLE", rx, -82f, rw);
            ShadowLine(panel, "En combat, elle voit l'œil s'ouvrir, jamais qui l'a voulu.", rx, -48f, rw);
            ShadowLine(panel, "Si elle te démasque, Melchisédech perd un œil.", rx, -14f, rw);

            float y = 22f;
            if (f.seats.Count >= 3)
            {
                ShadowRule(panel, rx, y, rw);
                ShadowHead(panel, "LA RÉVÉLATION", rx, y + 28f, rw);
                TextMeshProUGUI where = Txt(panel, jailed ? "pas depuis la prison" : f.grid != null && f.grid.canReveal ? "le bouton rouge, en combat" : f.grid != null && f.grid.revealUsed ? "à l'étage suivant" : "en combat, à partir du 2e étage", 16, ShadowDim, false, TextAlignmentOptions.MidlineRight);
                where.fontStyle = FontStyles.Italic;
                Local(where.rectTransform, rx + rw * 0.5f, y + 28f, rw, 24f);
                // le détail (le trophée des vainqueurs, la réserve de PV) reste dans la bulle du bouton SE RÉVÉLER
                ShadowStep(panel, "oeil_ciel_rouge", "Tu te révèles", "Toi contre la table, une seule fois, avec ton propre deck.", rx + 98f, y + 44f);
                ShadowStep(panel, "picto_couronne", "Si tu gagnes", "La partie est à toi.", rx + 310f, y + 44f);
                ShadowStep(panel, "oeil_ferme", "Si tu perds", "Tu reprends ton premier deck, et Melchisédech change d'hôte.", rx + 522f, y + 44f);
                y = 258f;
            }
            if (s.finalShort.Count > 0)
            {
                ShadowRule(panel, rx, y, rw);
                ShadowHead(panel, "LE DERNIER COMBAT", rx, y + 28f, rw);
                for (int i = 0; i < s.finalShort.Count && i < 4; i++) ShadowLine(panel, s.finalShort[i], rx, y + 60f + i * 30f, rw);
            }
        }

        /// <summary>Une ligne de la page noire : une petite paupière, une phrase courte. Le texte commence après le bouton FERMER (x 100).</summary>
        private void ShadowLine(RectTransform panel, string text, float x, float y, float w)
        {
            Image dot = Img(panel, "oeil_puce", "Puce");
            if (dot.sprite != null) { dot.color = Color.white; Local(dot.rectTransform, x + 62f, y, 26f, 26f); } else dot.gameObject.SetActive(false);
            ShadowText(panel, text, 18, UiKit.Cream, x + 86f, y - 14f, w - 86f, 28f, TextAlignmentOptions.MidlineLeft);
        }

        /// <summary>Un rappel au bas de la page de gauche : le mot rouge, une ligne dessous.</summary>
        private void ShadowNote(RectTransform panel, string head, string text, float x, float y)
        {
            ShadowHead(panel, head, x, y + 10f, 300f);
            ShadowText(panel, text, 17, UiKit.Cream, x, y + 24f, 300f, 26f, TextAlignmentOptions.MidlineLeft);
        }

        /// <summary>« AU BAS DE LA CARTE » : ce qu'il lui reste à y jouer, le détour (ou la direction déjà choisie) et les sabotages.</summary>
        private static string ShadowMapLine(F.FlowView f, F.SecretV s)
        {
            int n = f.grid.sabotagesLeft;
            string sab = n > 1 ? n + " sabotages" : n == 1 ? "un sabotage" : "";
            bool detour = s.detour != null && s.detour.id >= 0 && !s.detour.used;
            if (detour && s.detourDir >= 0 && s.detourDir < 4) return "Détour vers " + GridDirThe[s.detourDir] + (n > 0 ? ", et " + sab + "." : ".");
            if (detour) return n > 0 ? "Un détour, et " + sab + "." : "Encore un détour.";
            return n > 0 ? "Encore " + sab + "." : "Plus rien à cet étage.";
        }

        /// <summary>Un temps de la Révélation : un dessin, deux ou trois mots, une phrase dessous.</summary>
        private void ShadowStep(RectTransform panel, string sprite, string title, string text, float cx, float y)
        {
            const float w = 192f;
            Image im = Img(panel, sprite, title);
            if (im.sprite == null) im.enabled = false;
            im.color = Color.white;
            im.preserveAspect = true;
            Local(im.rectTransform, cx, y + 38f, 92f, 66f);
            TextMeshProUGUI t = Txt(panel, title, 19, UiKit.Ochre, true, TextAlignmentOptions.Center);
            Local(t.rectTransform, cx, y + 88f, w, 26f);
            ShadowText(panel, KeepTogether(text), 16, UiKit.Cream, cx - w * 0.5f, y + 104f, w, 82f, TextAlignmentOptions.Top);
        }

        /// <summary>Pour le test : l'état de « Déplacer la Porte » sur la page noire (« pret », « reserve », « fait » ; vide sans elle).</summary>
        public string DebugShadowDoorState = "";

        /// <summary>
        /// « Déplacer la Porte » (13 décembre au soir) : le 4e rang de la page noire (ce n'est pas un œil ; une fois par étage).
        /// Une porte entrouverte qui luit quand il est possible, l'anneau rouge quand le Murmure le souffle ; un clic sur la porte la fait partir,
        /// comme le bouton du bas de la carte.
        /// </summary>
        private void ShadowDoorRow(RectTransform panel, F.FlowView f, F.SecretV s, float lx, float lw, float cy)
        {
            DebugShadowDoorState = "";
            F.EyeV d = s.doorMove;
            if (d == null || d.id < 0) return;
            string st = d.used ? "fait" : d.ready ? "pret" : "reserve";
            DebugShadowDoorState = st;
            bool whispered = st == "pret" && s.whisperEye == d.id;
            Image icon = ShadowPower(panel, d.used ? "porte_faite" : "porte_prete", 100f, st == "reserve", whispered, d.name,
                st == "fait" ? "DÉJÀ FAIT" : st == "pret" ? "PRÊT" : "EN RÉSERVE", st == "pret" ? UiKit.Ochre : ShadowDim,
                st == "fait" ? "Déjà déplacée à cet étage." : st == "pret" ? "Clique la porte, une fois par étage." : "Pendant le vote, une fois par étage.",
                "Elle change de case. Les annonces ne valent plus rien, et " + (f.grid != null && f.grid.chiefPerFloor ? "le Chef relit la boule." : "on élit un nouveau Chef."),
                d.used, lx, lw, cy);
            if (whispered) DebugShadowWhisperEye = d.id;
            if (st == "pret" && icon != null && d.a >= 0)
            {
                int a = d.a;
                MakeClickable(icon, () => { ClosePopup(); PlayFlow(FK.Coup, a); });
                HoverLift.Add(icon, icon.rectTransform, new Vector2(0f, -3f));
                DebugTarget("porte_deplacer", icon);
            }
        }

        // ------------------------------------------------------------------ le signet qui rougeoie

        private Image _eyeGlow;

        /// <summary>Un œil de Melchisédech peut s'ouvrir maintenant : un petit œil rouge bat à gauche du signet « ONGLET SOMBRE ».</summary>
        private void SyncEyeGlow(F.FlowView f)
        {
            bool on = _secretTab != null && f != null && f.secret != null && f.secret.active && f.secret.eyesOn && f.secret.eyeReady;
            if (!on)
            {
                if (_eyeGlow != null) { DestroyNow(_eyeGlow.gameObject); _eyeGlow = null; }
                return;
            }
            if (_eyeGlow != null) return;
            _eyeGlow = Img(_secretTab, "oeil_barre_ouvert", "Un œil peut s'ouvrir");
            if (_eyeGlow.sprite == null) { DestroyNow(_eyeGlow.gameObject); _eyeGlow = null; return; }
            Local(_eyeGlow.rectTransform, -98f - 22f, -2f, 38f, 38f);
            _eyeGlow.raycastTarget = false;
        }

        /// <summary>Chaque image : le petit œil du signet bat doucement (rouge plus ou moins vif).</summary>
        private void TickEyeGlow()
        {
            if (_eyeGlow == null) return;
            float k = 0.5f + 0.5f * Mathf.Sin(Now * 4f);
            _eyeGlow.color = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.45f, 1f), k);
            float sc = 1f + 0.08f * k;
            _eyeGlow.rectTransform.localScale = new Vector3(sc, sc, 1f);
        }

        // ------------------------------------------------------------------ en combat : l'œil s'ouvre, toute la table le voit

        private RectTransform _eyeStripRt;

        /// <summary>
        /// Une ligne de combat d'un œil (« mauvais_oeil » sur un héros, « oeil_reveil » sur un ange, ou sans cible) : à l'instant at,
        /// l'œil s'ouvre sur la carte visée (la paupière s'ouvre de haut en bas), reste ouvert un moment, puis se referme ; un bandeau
        /// de papier en haut de l'écran dit ce qu'il fait. Rend l'instant où l'œil est grand ouvert.
        /// </summary>
        private float EyeOpens(Deck.Authority.EventLine l, float at)
        {
            bool frappe = l.vfx == "mauvais_oeil";
            string title = frappe ? "L'ŒIL QUI FRAPPE" : "L'ŒIL QUI RÉVEILLE";
            string text = l.text ?? "";
            int target = l.targetId;
            At(at, () =>
            {
                DebugEyeFx = l.vfx; DebugEyeFxTarget = target; DebugEyeFxAt = Now;
                if (Application.isPlaying) { Juice.Flash(frappe ? UiKit.Red : UiKit.Ochre, 0.14f, 0.18f); if (frappe) Juice.Shake(5f, 0.2f); }
                Sfx.Play("possession", 0.55f);
                EyeStrip(title, text);
                if (target >= 0 && _unitsById.TryGetValue(target, out UnitW uw) && uw.root != null && !uw.dead) EyeOnCard(uw, frappe);
            });
            return at + 0.35f;
        }

        /// <summary>L'œil sur la carte : centré sur elle, un peu plus large qu'elle ; il ne sort pas de la carte en hauteur.</summary>
        /// <summary>Après le retour d'EyeOpens (0,35 s après l'ouverture), le temps qu'il reste à l'œil sur la carte avant d'être refermé (0,32 + 1,5 + 0,3).</summary>
        private const float EyeCloseAfter = 1.8f;

        private void EyeOnCard(UnitW uw, bool red)
        {
            Image eye = Img(uw.root, red ? "oeil_ciel_rouge" : "oeil_ciel_or", "Œil qui s'ouvre");
            if (eye.sprite == null) { DestroyNow(eye.gameObject); return; }
            float w = Mathf.Max(120f, uw.w * 1.15f), h = w * 300f / 420f;
            if (h > uw.h * 0.9f) { h = uw.h * 0.9f; w = h * 420f / 300f; }
            Local(eye.rectTransform, 0f, 0f, w, h);
            eye.raycastTarget = false;
            RectTransform rt = eye.rectTransform;
            rt.localScale = new Vector3(1f, 0.05f, 1f);
            float start = Now;
            const float open = 0.32f, hold = 1.5f, close = 0.3f;
            _fezAnim.Add(now =>
            {
                if (rt == null) return false;
                float k = now - start;
                float sy = k < open ? Mathf.SmoothStep(0.05f, 1f, k / open) : k < open + hold ? 1f : Mathf.Lerp(1f, 0.05f, (k - open - hold) / close);
                float pulse = k > open && k < open + hold ? 1f + 0.04f * Mathf.Sin((k - open) * 9f) : 1f;
                rt.localScale = new Vector3(pulse, sy * pulse, 1f);
                if (k > open + hold + close) { Destroy(rt.gameObject); return false; }
                return true;
            });
        }

        /// <summary>
        /// Le bandeau de papier de l'œil, en haut au milieu : 900 px de large (il ne touche pas le cadre des alliés à gauche) et assez haut
        /// pour finir avant les bulles des anges (haut vers 241). Le titre en rouge, puis la phrase de la règle. 6 secondes.
        /// </summary>
        private void EyeStrip(string title, string text)
        {
            if (_topStage == null) return;
            if (_eyeStripRt != null) Destroy(_eyeStripRt.gameObject);
            RectTransform strip = UiKit.Rect("Bandeau de l'œil", _topStage);
            strip.anchorMin = strip.anchorMax = new Vector2(0f, 1f);
            strip.pivot = new Vector2(0.5f, 0.5f);
            _eyeStripRt = strip;
            const float sw = 900f, top = 96f;
            Image paper = Img(strip, "panneau_chemin", "Papier");
            UiKit.Stretch(paper.rectTransform);
            if (paper.sprite == null) paper.color = UiKit.Cream;
            string body = "<color=#c2412b><b><cspace=0.18em>" + title + "</cspace></b></color>\n" + text;
            DebugEyeStrip = title + " | " + text;
            TextMeshProUGUI t = Txt(strip, body, 20, UiKit.Ink, false, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.Normal;
            float tw = sw - 140f, th = t.GetPreferredValues(body, tw, 0f).y;
            float sh = Mathf.Min(140f, Mathf.Max(96f, th + 36f));
            if (th + 36f > sh) { t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = 20f; th = sh - 36f; }
            strip.sizeDelta = new Vector2(sw, sh);
            strip.anchoredPosition = new Vector2(960f, -(top + sh * 0.5f));
            Local(t.rectTransform, 0, 0, tw, th + 4f);
            var cg = strip.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            float start = Now;
            const float seconds = 6f;
            _fezAnim.Add(now =>
            {
                if (strip == null) return false;
                float k = now - start;
                // la bande du Lecteur est au même endroit en combat : sa phrase attend, cachée, comme pour une bulle de Salem
                // (capture du PC, 13 décembre : la phrase du Lecteur dépassait derrière le bandeau de l'Œil qui réveille)
                if (k < seconds) Narrator.Yield = true;
                cg.alpha = k < 0.3f ? k / 0.3f : k > seconds - 0.5f ? Mathf.Clamp01(1f - (k - seconds + 0.5f) / 0.5f) : 1f;
                if (k > seconds) { Destroy(strip.gameObject); if (_eyeStripRt == strip) _eyeStripRt = null; return false; }
                return true;
            });
        }

        /// <summary>Pour le test : rejoue l'ouverture d'un œil sur une unité (comme une vraie ligne de combat), avec sa phrase.</summary>
        public void DebugOpenEye(string vfx, int target, string text)
        {
            var l = new Deck.Authority.EventLine { vfx = vfx, targetId = target, text = text, kind = vfx == "mauvais_oeil" ? "Cursed" : "Healed" };
            EyeOpens(l, Now);
        }
    }
}
