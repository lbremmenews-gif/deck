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
    ///  - l'onglet sombre du possédé, ses pouvoirs en cartes : CombatScreen.Onglet.cs (dessins des yeux : Docs/maquette-vfx/yeux.js) ;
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
        public bool DebugEyeStripUp => _eyeStripRt != null;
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

        /// <summary>Pour le test : l'état de « Déplacer la Porte » sur la page noire (« pret », « reserve », « fait » ; vide sans elle).</summary>
        public string DebugShadowDoorState = "";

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
            float tw = sw - 140f, th = t.Measure(body, tw, 0f).y;
            float sh = Mathf.Min(140f, Mathf.Max(96f, th + 36f));
            if (th + 36f > sh) { t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = 20f; th = sh - 36f; }
            strip.sizeDelta = new Vector2(sw, sh);
            strip.anchoredPosition = new Vector2(960f, -(top + sh * 0.5f));
            Local(t.rectTransform, 0, 0, tw, th + 4f);
            var cg = strip.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            float start = Now, gone = -1f;
            const float seconds = 6f, leave = 0.25f;
            _fezAnim.Add(now =>
            {
                if (strip == null) return false;
                float k = now - start;
                // le combat est fini : le bandeau s'en va, sans attendre ses six secondes (parties entières du 26 décembre : il restait sur la carte et les récompenses)
                if (gone < 0f && !(_v != null && _v.phase == "Combat" && !_v.over) && now >= _finaleUntil) gone = now;
                if (gone >= 0f)
                {
                    cg.alpha = Mathf.Min(cg.alpha, 1f - (now - gone) / leave);
                    if (now - gone < leave) return true;
                    Destroy(strip.gameObject); if (_eyeStripRt == strip) _eyeStripRt = null;
                    return false;
                }
                Juice.TakeBand();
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
