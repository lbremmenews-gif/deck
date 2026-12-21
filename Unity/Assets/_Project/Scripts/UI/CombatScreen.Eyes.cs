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

        /// <summary>La règle d'un œil sans « En combat. » ni « Sur la carte. » au début : la petite ligne au-dessus le dit déjà.</summary>
        private static string EyeBody(F.EyeV e)
        {
            string t = e.text ?? "";
            foreach (string head in new[] { "En combat. ", "Sur la carte. " }) if (t.StartsWith(head)) return t.Substring(head.Length);
            return t;
        }

        /// <summary>La page noire, avec les trois yeux : appelée par ShowSecretPopup quand la vue dit eyesOn.</summary>
        private void ShadowEyes(RectTransform panel, F.FlowView f, F.SecretV s, float W, float H)
        {
            bool inCombat = (F.FlowPhase)f.phase == F.FlowPhase.Combat;

            // ---------------- page de gauche : les trois yeux
            const float lx = -680f, lw = 620f;
            ShadowHead(panel, "TES TROIS YEUX", lx, -270f, lw);
            TextMeshProUGUI per = Txt(panel, "chacun une fois par étage", 14, ShadowDim, false, TextAlignmentOptions.MidlineRight);
            per.fontStyle = FontStyles.Italic;
            Local(per.rectTransform, lx + lw * 0.5f, -270f, lw, 24f);
            var states = new List<string>();
            DebugShadowWhisperEye = -1;
            for (int i = 0; i < s.eyes.Count && i < 3; i++)
            {
                F.EyeV e = s.eyes[i];
                float cy = -176f + i * 128f;   // trois rangs de 128 (146 avant « Déplacer la Porte », qui prend le 4e rang, plus bas)
                string st = e.lost ? "perdu" : e.used ? "ferme" : e.ready ? "pret" : "reserve";
                states.Add(st);
                bool live = st == "pret" || st == "reserve";
                Image icon = Img(panel, live ? "oeil_pret" : "oeil_" + st, e.name);
                if (icon.sprite != null)
                {
                    icon.color = st == "reserve" ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
                    Local(icon.rectTransform, lx + 70f, cy + 4f, 120f, 120f);
                }
                else icon.gameObject.SetActive(false);
                if (st == "pret" && s.whisperEye == e.id)
                {
                    Image ring = Img(panel, "oeil_vise", "Œil soufflé");
                    if (ring.sprite != null) { ring.color = Color.white; Local(ring.rectTransform, lx + 70f, cy + 4f, 120f, 120f); } else ring.gameObject.SetActive(false);
                    DebugShadowWhisperEye = e.id;
                }
                // un œil de combat prêt se clique : la page se ferme et on vise (comme depuis « Pouvoirs maudits »)
                if (st == "pret" && e.combat && inCombat && icon.sprite != null && e.a >= 0)
                {
                    int power = e.a;
                    MakeClickable(icon, () => { ClosePopup(); CancelAim(); _aimPower = power; _aimPowerHero = -1; _aimByClick = true; });
                    HoverLift.Add(icon, icon.rectTransform, new Vector2(0f, -3f));
                    DebugTarget("oeil_" + e.id, icon);
                }

                float tx = lx + 160f, tw = lw - 160f;
                bool dim = !live;
                TextMeshProUGUI n = Txt(panel, e.name, 24, dim ? ShadowDim : UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
                Local(n.rectTransform, tx + tw * 0.5f, cy - 38f, tw, 30f);
                string label, note;
                Color lc;
                switch (st)
                {
                    case "perdu": label = "PERDU"; note = "pas au combat final"; lc = EyeLost; break;
                    case "ferme": label = "DÉJÀ OUVERT"; note = "revient à l'étage suivant"; lc = ShadowDim; break;
                    case "pret": label = "PRÊT"; note = e.combat ? "clique-le pour viser" : "en bas de la carte"; lc = UiKit.Ochre; break;
                    default: label = "EN RÉSERVE"; note = e.combat ? (inCombat ? "pas maintenant" : "au prochain combat") : "sur la carte"; lc = ShadowDim; break;
                }
                TextMeshProUGUI lt = Txt(panel, label, 13, lc, true, TextAlignmentOptions.MidlineRight, 2);
                Local(lt.rectTransform, tx + tw * 0.5f, cy - 38f, tw, 24f);
                TextMeshProUGUI where = Txt(panel, e.combat ? "EN COMBAT" : "SUR LA CARTE", 11, dim ? ShadowDim : EyeSteel, true, TextAlignmentOptions.MidlineLeft, 2);
                Local(where.rectTransform, tx + tw * 0.5f, cy - 13f, tw, 18f);
                TextMeshProUGUI nt = Txt(panel, note, 12, ShadowDim, false, TextAlignmentOptions.MidlineRight);
                nt.fontStyle = FontStyles.Italic;
                Local(nt.rectTransform, tx + tw * 0.5f, cy - 13f, tw, 18f);
                ShadowText(panel, EyeBody(e), 16, dim ? ShadowDim : UiKit.Cream, tx, cy + 1f, tw, 56f);
            }
            DebugShadowEyeStates = string.Join(",", states);
            ShadowDoorRow(panel, f, s, lx, lw, 190f);

            ShadowRule(panel, lx, 246f, lw);
            var low = new List<string> { "<i><color=#b9ac8f>À la Porte, un œil qui n'a pas servi se referme pour rien. Au nouvel étage, les trois se rouvrent.</color></i>" };
            // les quatre sabotages remis à côté des yeux (13 décembre au soir) : ils se jouent au bas de la carte, une ligne ici pour s'en souvenir
            if (f.grid != null && f.grid.on && f.grid.sabotagesLeft >= 0)
            {
                low.Add("<size=40%> </size>");
                low.Add("<color=#c2412b><b><cspace=0.04em>TES QUATRE SABOTAGES</cspace></b></color>  " + (f.grid.sabotagesLeft > 0
                    ? "au bas de la carte, pendant le vote : encore " + f.grid.sabotagesLeft + " dans la partie."
                    : "tous partis."));
            }
            if (s.finalNotes.Count > 0) { low.Add("<size=40%> </size>"); low.Add("<color=#c2412b><b><cspace=0.04em>POUR LE DERNIER COMBAT</cspace></b></color>"); low.AddRange(s.finalNotes.Select(x => "<color=#e0ac35>•</color> " + x)); }
            if (f.clues)
            {
                low.Add("<size=40%> </size>");
                low.Add("<color=#c2412b><b><cspace=0.04em>SOUS LES PORTES</cspace></b></color>");
                low.Add(f.plantsLeft > 0
                    ? "Tu peux glisser " + (f.plantsLeft > 1 ? f.plantsLeft + " pistes" : "une piste") + " de ton choix sous une porte."
                    : "Rien à glisser pour l'instant : tu gagnes une piste à écrire tous les deux combats.");
            }
            bool plant = f.clues && f.plantsLeft > 0 && f.plantOptions.Count > 0;
            ShadowText(panel, string.Join("\n", low), 15, UiKit.Cream, lx, 258f, lw - 60f, plant ? 102f : 134f);   // 60 de moins : le bouton FERMER commence à x 865
            if (plant)
            {
                Button b = KitButton(panel, "bouton_sombre", "GLISSER UNE PISTE SOUS UNE PORTE", 0, 0, 440, 60, 16, UiKit.Cream, () => { ClosePopup(); _plantPick = -1; ShowPlantPopup(); });
                Local((RectTransform)b.transform, -400f, H * 0.5f - 62f, 440, 60);
                DebugTarget("secret:plant", b.targetGraphic);
            }

            // ---------------- page de droite : le Murmure, ce que sait la table, la Révélation
            const float rx = 60f, rw = 620f;
            ShadowHead(panel, "LE MURMURE", rx, -270f, rw);
            TextMeshProUGUI hint = Txt(panel, "il te souffle le bon moment", 14, ShadowDim, false, TextAlignmentOptions.MidlineRight);
            hint.fontStyle = FontStyles.Italic;
            Local(hint.rectTransform, rx + rw * 0.5f, -270f, rw, 24f);
            bool said = !string.IsNullOrEmpty(s.whisper);
            DebugShadowWhisper = s.whisper ?? "";
            Image bubble = Img(panel, "oeil_murmure", "Murmure");
            float bx0 = rx, bTop = -250f;
            if (bubble.sprite != null)
            {
                bubble.color = said ? Color.white : new Color(1f, 1f, 1f, 0.4f);
                Local(bubble.rectTransform, rx + rw * 0.5f, bTop + 70.5f, 620f, 141f);
            }
            else { bubble.sprite = null; bubble.color = new Color(0.54f, 0.16f, 0.11f, said ? 0.9f : 0.35f); Local(bubble.rectTransform, rx + rw * 0.5f, bTop + 70.5f, 600f, 116f); }
            TextMeshProUGUI wt = ShadowText(panel, said ? s.whisper : "Rien à te souffler pour l'instant. Il parle quand un œil peut faire mal.",
                19, said ? UiKit.Cream : ShadowDim, bx0 + 94f, bTop + 16f, 496f, 108f, TextAlignmentOptions.MidlineLeft);
            wt.fontStyle = FontStyles.Italic;
            wt.fontSizeMin = 13f;

            ShadowHead(panel, "CE QUE SAIT LA TABLE", rx, -76f, rw);
            string[] rules =
            {
                "Toute la table voit l'œil s'ouvrir, et ce qu'il fait.",
                "Personne ne sait qui l'a voulu.",
                "Si on te démasque, Melchisédech perd un œil au dernier combat.",
                "Au dernier combat, il ouvre une dernière fois ceux qui lui restent.",
            };
            for (int i = 0; i < rules.Length; i++)
            {
                float y0 = -48f + i * 44f;
                Image dot = Img(panel, "oeil_puce", "Puce");
                if (dot.sprite != null) { dot.color = Color.white; Local(dot.rectTransform, rx + 20f, y0, 32f, 32f); } else dot.gameObject.SetActive(false);
                TextMeshProUGUI rt = ShadowText(panel, rules[i], 17, i == 1 ? UiKit.Ochre : UiKit.Cream, rx + 48f, y0 - 20f, rw - 48f, 40f, TextAlignmentOptions.MidlineLeft);
                if (i == 1) rt.fontStyle = FontStyles.Bold;
            }

            bool reveal = f.seats.Count >= 3;
            if (reveal)
            {
                const float ry = 128f;
                ShadowRule(panel, rx, ry, rw);
                ShadowHead(panel, "LA RÉVÉLATION", rx, ry + 26f, rw);
                TextMeshProUGUI where2 = Txt(panel, f.grid != null && f.grid.canReveal ? "le bouton rouge, en combat" : f.grid != null && f.grid.revealUsed ? "à l'étage suivant" : "en combat, à partir du 2e étage", 14, ShadowDim, false, TextAlignmentOptions.MidlineRight);
                where2.fontStyle = FontStyles.Italic;
                Local(where2.rectTransform, rx + rw * 0.5f, ry + 26f, rw, 24f);
                ShadowText(panel, RevealTipText(), 14, UiKit.Cream, rx, ry + 42f, rw, 92f);
            }
            TextMeshProUGUI foot = Txt(panel, "Aide assez pour qu'on te croie. Ouvre les yeux quand ça fait mal.", 16, ShadowDim, false, TextAlignmentOptions.Center);
            foot.fontStyle = FontStyles.Italic;
            Local(foot.rectTransform, rx + rw * 0.5f, reveal ? 300f : 200f, rw, 26f);
        }

        /// <summary>Pour le test : l'état de « Déplacer la Porte » sur la page noire (« pret », « reserve », « fait » ; vide sans elle).</summary>
        public string DebugShadowDoorState = "";

        /// <summary>
        /// « Déplacer la Porte » (13 décembre au soir) : le 4e rang de la page noire, plus petit que les yeux (ce n'est pas un œil, et il ne sert
        /// qu'une fois par possédé). Une porte entrouverte qui luit quand il est possible, l'anneau rouge quand le Murmure le souffle ;
        /// un clic sur la porte la fait partir, comme le bouton du bas de la carte.
        /// </summary>
        private void ShadowDoorRow(RectTransform panel, F.FlowView f, F.SecretV s, float lx, float lw, float cy)
        {
            DebugShadowDoorState = "";
            F.EyeV d = s.doorMove;
            if (d == null || d.id < 0) return;
            string st = d.used ? "fait" : d.ready ? "pret" : "reserve";
            DebugShadowDoorState = st;
            Image icon = Img(panel, d.used ? "porte_faite" : "porte_prete", d.name);
            if (icon.sprite != null)
            {
                icon.color = st == "reserve" ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
                Local(icon.rectTransform, lx + 70f, cy + 2f, 96f, 96f);
            }
            else icon.gameObject.SetActive(false);
            if (st == "pret" && s.whisperEye == d.id)
            {
                Image ring = Img(panel, "oeil_vise", "Porte soufflée");
                if (ring.sprite != null) { ring.color = Color.white; Local(ring.rectTransform, lx + 70f, cy + 2f, 100f, 100f); } else ring.gameObject.SetActive(false);
                DebugShadowWhisperEye = d.id;
            }
            if (st == "pret" && icon.sprite != null && d.a >= 0)
            {
                int a = d.a;
                MakeClickable(icon, () => { ClosePopup(); PlayFlow(FK.Coup, a); });
                HoverLift.Add(icon, icon.rectTransform, new Vector2(0f, -3f));
                DebugTarget("porte_deplacer", icon);
            }
            float tx = lx + 160f, tw = lw - 160f;
            bool dim = st != "pret";
            TextMeshProUGUI n = Txt(panel, d.name, 22, d.used ? ShadowDim : UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
            Local(n.rectTransform, tx + tw * 0.5f, cy - 30f, tw, 28f);
            string label = st == "fait" ? "DÉJÀ FAIT" : st == "pret" ? "PRÊT" : "EN RÉSERVE";
            TextMeshProUGUI lt = Txt(panel, label, 13, st == "pret" ? UiKit.Ochre : ShadowDim, true, TextAlignmentOptions.MidlineRight, 2);
            Local(lt.rectTransform, tx + tw * 0.5f, cy - 30f, tw, 24f);
            TextMeshProUGUI where = Txt(panel, "SUR LA CARTE  ·  UNE FOIS DANS LA PARTIE", 11, d.used ? ShadowDim : EyeSteel, true, TextAlignmentOptions.MidlineLeft, 2);
            Local(where.rectTransform, tx + tw * 0.5f, cy - 7f, tw, 18f);
            TextMeshProUGUI nt = Txt(panel, st == "fait" ? "plus jamais" : st == "pret" ? "clique la porte" : "au vote", 12, ShadowDim, false, TextAlignmentOptions.MidlineRight);
            nt.fontStyle = FontStyles.Italic;
            Local(nt.rectTransform, tx + tw * 0.5f, cy - 7f, tw, 18f);
            ShadowText(panel, "Elle part loin, sur une case jamais vue. Les annonces ne valent plus rien, et " + (f.grid != null && f.grid.chiefPerFloor ? "le Chef relit la boule." : "on élit un nouveau Chef."), 15, dim ? ShadowDim : UiKit.Cream, tx, cy + 5f, tw, 40f);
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
