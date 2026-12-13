using System;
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
    /// Écrans hors combat, interface v2 : événement et tribunal (grande carte animée à gauche, titre rouge, larges barres sombres),
    /// comptes rendus (ruban, phrase, languette « suite »). La barre du haut et les lignes des autres joueurs restent au-dessus.
    /// Repères au pixel : Docs/maquette-vfx/README.md, section « Événement, tribunal, Carole Hotel, carte du chapitre ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        private static readonly Color CountGrey = UiKit.Hex(0x6f6559);
        private static Dictionary<string, string> _heroNames;

        private static string HeroName(string cls)
        {
            if (_heroNames == null)
            {
                _heroNames = new Dictionary<string, string>();
                try
                {
                    foreach (var kv in Deck.Rules.Arcana.ArcanaContent.Build().Classes) _heroNames[kv.Key] = kv.Value.Name;
                }
                catch (Exception) { }
            }
            return _heroNames.TryGetValue(cls ?? "", out string n) ? n : "Le " + (cls ?? "");
        }

        private Texture2D DecorTex(string name)
        {
            if (_art != null && _art.decors != null)
                foreach (Texture2D t in _art.decors) if (t != null && t.name == name) return t;
            // Les décors de Art/Decors sont rangés dans Resources/Decors depuis le 13 décembre (« jeu trop lourd ») :
            // chargés à la demande au lieu d'être tous en mémoire dès l'ouverture de la scène.
            return string.IsNullOrEmpty(name) ? null : GreyboxArt.Extra("Decors/" + name);
        }

        private Texture2D FlipNamed(string id)
        {
            if (_art == null || _art.flips == null) return null;
            foreach (Texture2D t in _art.flips) if (t != null && t.name == "flip_" + id) return t;
            // les héros à débloquer (Poisson, Chien) : leurs planches sont dans Resources/CardFlips, hors de la scène
            return string.IsNullOrEmpty(id) ? null : GreyboxArt.Extra("CardFlips/flip_" + id);
        }

        /// <summary>Le papier clair des écrans hors combat (sans la ligne de sol), qui arrête aussi les clics vers le combat.</summary>
        private void PaperBack(Transform parent, string decor = "fond_vote", float alpha = 1f)
        {
            RectTransform rt = UiKit.Rect("Papier", parent);
            var ri = rt.gameObject.AddComponent<RawImage>();
            Texture2D t = DecorTex(decor);
            ri.texture = t;
            if (decor == "fond_vote") ri.uvRect = new Rect(0f, 0.25f, 1f, 0.75f);
            ri.color = t != null ? new Color(1f, 1f, 1f, alpha) : UiKit.Hex(0xe6dfcc);
            PlaceTL(rt, -60, -60, StageW + 120, StageH + 120);
            ri.raycastTarget = true;
            // Tout écran de papier est une page du livre de l'intro ; un écran qui a son propre décor (SceneBack) le recouvre avec le sien.
            if (decor == "fond_vote" && alpha >= 1f) BookMargins(parent);
        }

        /// <summary>
        /// La marge rouge du livre de l'intro (Resources/Decors/livre_marges, livrekit.js), posée sur un écran de papier. Elle commence sous la
        /// colonne des PV et il n'y en a pas à droite, où sort la languette « suite ». Rien sans l'image.
        /// </summary>
        private void BookMargins(Transform parent)
        {
            Texture2D m = DecorTex("livre_marges");
            if (m == null) m = GreyboxArt.Extra("Decors/livre_marges");
            if (m == null) return;
            RectTransform mr = UiKit.Rect("Marges du livre", parent);
            var mi = mr.gameObject.AddComponent<RawImage>();
            mi.texture = m;
            mi.color = Color.white;
            mi.raycastTarget = false;
            PlaceTL(mr, 0, 0, StageW, StageH);
        }

        /// <summary>
        /// Un titre d'écran dans l'écriture gothique des titres de cartes : tous les écrans hors combat parlent alors comme les cartes.
        /// Le texte repasse en minuscules (les capitales gothiques se lisent mal), sans espacement ; l'écriture est plus étroite que l'ancienne,
        /// le titre tient donc toujours dans sa case. Polices absentes : le titre reste comme avant.
        /// </summary>
        private TextMeshProUGUI Gothic(TextMeshProUGUI t, string plain)
        {
            LoadCardFonts();
            if (t == null || _cardTitleFont == null) return t;
            t.font = _cardTitleFont;
            t.fontStyle = FontStyles.Normal;
            t.characterSpacing = 0f;
            t.text = Proper(plain);
            return t;
        }

        /// <summary>« LE BAGAGE » devient « Le bagage » ; un titre déjà écrit en minuscules ne change pas.</summary>
        private static string Proper(string s)
        {
            if (string.IsNullOrEmpty(s) || s != s.ToUpperInvariant() || s == s.ToLowerInvariant()) return s;
            string low = s.ToLowerInvariant();
            return char.ToUpperInvariant(low[0]) + low.Substring(1);
        }

        /// <summary>
        /// Un décor de lieu, posé exactement sur la scène (1920 x 1080, sans le débord du papier) : Art/Decors ou Resources/Decors/nom.png.
        /// Rend faux, sans rien poser, si l'image manque : l'écran garde alors son papier.
        /// </summary>
        private bool SceneBack(Transform parent, string decor)
        {
            Texture2D t = DecorTex(decor);
            if (t == null) t = GreyboxArt.Extra("Decors/" + decor);
            if (t == null) return false;
            RectTransform rt = UiKit.Rect("Décor " + decor, parent);
            var ri = rt.gameObject.AddComponent<RawImage>();
            ri.texture = t;
            ri.color = Color.white;
            ri.raycastTarget = true;
            PlaceTL(rt, 0, 0, StageW, StageH);
            return true;
        }

        /// <summary>Une grande carte animée posée sur le papier : planche (colonnes x rangées), ombre légère, inclinaison.</summary>
        private RectTransform BigCard(Transform parent, Texture2D sheet, int cols, int rows, int frames, float fps, float cx, float cy, float w, float h, float tilt)
        {
            RectTransform holder = UiKit.Rect("Grande carte", parent);
            Place(holder, cx, cy, w, h);
            holder.localEulerAngles = new Vector3(0, 0, -tilt);
            Image shade = Img(holder, "__aucun", "Ombre");
            shade.sprite = null;
            shade.color = new Color(0.114f, 0.102f, 0.137f, 0.22f);
            Local(shade.rectTransform, 10, 12, w, h);
            if (sheet != null)
            {
                SheetPlayer p = SheetPlayer.Make(holder, "Planche", sheet, cols, rows);
                p.frames = frames;
                p.fps = fps;
                Local((RectTransform)p.transform, 0, 0, w, h);
            }
            else
            {
                Image back = Img(holder, "carte_dos", "Dos");
                Local(back.rectTransform, 0, 0, w, h);
            }
            return holder;
        }

        /// <summary>Compte des bulletins : « VOTE SECRET · 3 / 4 » et un petit bulletin par joueur.</summary>
        private void BallotCount(Transform parent, bool secret, int voted, int total, float y)
        {
            TextMeshProUGUI t = Txt(parent, (secret ? "VOTE SECRET" : "À PATTE LEVÉE") + "   ·   " + voted + " / " + total, 19, CountGrey, true, TextAlignmentOptions.Center, 6);
            Place(t.rectTransform, 1310, y, 760, 30);
            for (int i = 0; i < total; i++)
            {
                Image b = Img(parent, i < voted ? "bulletin_pose" : "bulletin_attendu", "Bulletin");
                Place(b.rectTransform, 1310 + (i - (total - 1) * 0.5f) * 44f, y + 40f, 40, 29);
            }
        }

        private sealed class BarSpec
        {
            public string title = "", effect = "", sign, picto;
            public bool mine, dim, dark, clickable = true;
            public List<string> voters;
            public Action click;
        }

        /// <summary>Une large barre de choix (800 de large, x 910 à 1710) : titre ocre, effet crème, écusson ou picto à gauche.</summary>
        private RectTransform OptionBar(Transform parent, float top, float h, BarSpec s)
        {
            RectTransform holder = UiKit.Rect("Choix " + s.title, parent);
            Place(holder, 1310, top + h * 0.5f, 800, h);
            Image bg = Img(holder, s.mine ? "option_barre_choisie" : (s.dark ? "option_barre_survol" : "option_barre"), "Barre");
            if (s.mine) Local(bg.rectTransform, 0, 0, 824, h + 24f * h / 110f);
            else Local(bg.rectTransform, 0, 0, 800, h);
            if (bg.sprite == null) bg.color = s.dark ? UiKit.Hex(0x45424d) : UiKit.Hex(0x2b2833);
            if (s.dim)
            {
                var cg = holder.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0.45f;
                cg.blocksRaycasts = false;
            }
            float pad = 44f;
            if (!string.IsNullOrEmpty(s.sign) || !string.IsNullOrEmpty(s.picto))
            {
                Image ic = Img(holder, !string.IsNullOrEmpty(s.sign) ? "signe_" + s.sign : s.picto, "Écusson");
                float sz = !string.IsNullOrEmpty(s.sign) ? 60f : 44f;
                Local(ic.rectTransform, -400f + 56f, 0, sz, !string.IsNullOrEmpty(s.sign) ? sz : sz * 0.66f);
                if (!string.IsNullOrEmpty(s.sign) && SeatHasFez(s.sign)) FezBadge(holder, -400f + 56f, 0, sz, true);
                pad = 104f;
            }
            bool two = !string.IsNullOrEmpty(s.effect);
            float textW = 800f - pad - 130f;
            TextMeshProUGUI tt = Txt(holder, s.title, 26, UiKit.Ochre, true, TextAlignmentOptions.MidlineLeft, 1);
            Local(tt.rectTransform, -400f + pad + textW * 0.5f, two ? -h * 0.16f : 0f, textW, 36);
            tt.enableAutoSizing = true; tt.fontSizeMin = 16; tt.fontSizeMax = 26;
            if (two)
            {
                TextMeshProUGUI et = Txt(holder, s.effect, 20, UiKit.Cream, false, TextAlignmentOptions.MidlineLeft);
                Local(et.rectTransform, -400f + pad + textW * 0.5f, h * 0.17f, textW, 30);
                et.enableAutoSizing = true; et.fontSizeMin = 13; et.fontSizeMax = 20;
            }
            if (s.voters != null)
                for (int i = 0; i < s.voters.Count; i++)
                {
                    Image v = Img(holder, "signe_" + s.voters[i], "Votant");
                    Local(v.rectTransform, 400f - 44f - i * 46f - (s.mine ? 76f : 0f), 0, 40, 40);
                }
            if (s.mine)
            {
                Image bm = Img(holder, "bulletin_mini", "Mon bulletin");
                Local(bm.rectTransform, 400f - 70f, 0, 64, 47);
            }
            if (s.clickable && s.click != null && !s.dim)
            {
                Action a = s.click;
                MakeClickable(bg, () => a());
                if (!s.mine) HoverLift.Add(bg, holder, new Vector2(8f, 0f), s.dark ? null : (_art != null ? _art.Ui("option_barre_survol") : null));
            }
            return holder;
        }

        private void VocalRibbon(Transform parent, string key, int seconds, float cx = 960f, float cy = 108f, string label = "VOCAL OUVERT")
        {
            Image r = Img(parent, "ruban_vocal", label == "VOCAL OUVERT" ? "Vocal ouvert" : "Ruban");
            Place(r.rectTransform, cx, cy, 470, 75);
            if (r.sprite == null) r.color = UiKit.Red;
            TextMeshProUGUI t = Txt(r.rectTransform, label, 23, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft, 5);
            Local(t.rectTransform, -40, 0, 250, 44);
            _vocalT = Txt(r.rectTransform, "", 23, UiKit.Cream, true, TextAlignmentOptions.MidlineRight, 2);
            Local(_vocalT.rectTransform, 125, 0, 90, 44);
            if (key != _vocalKey) { _vocalKey = key; _vocalEnd = Now + Mathf.Max(0, seconds); }
        }

        /// <summary>Titre rouge et texte, à droite ; rend le y sous le texte.</summary>
        private float EventHeader(Transform parent, string title, string text, string sub)
        {
            TextMeshProUGUI t = Txt(parent, Caps(title), 50, UiKit.Red, true, TextAlignmentOptions.Center, 6);
            Place(t.rectTransform, 1310, 192, 860, 70);
            t.enableAutoSizing = true; t.fontSizeMin = 30; t.fontSizeMax = 50;
            Gothic(t, title);
            float y = 254f;
            if (!string.IsNullOrEmpty(text))
            {
                TextMeshProUGUI b = Txt(parent, text, 26, UiKit.Ink, false, TextAlignmentOptions.Top);
                b.textWrappingMode = TextWrappingModes.Normal;
                b.lineSpacing = 8f;
                if (b.GetPreferredValues(text, 780f, 0f).y > 5.4f * 26f * 1.3f) b.fontSize = 22; // plus de cinq lignes : le récit passe à 22 px
                float th = Mathf.Min(b.GetPreferredValues(text, 780f, 0f).y, 210f);
                PlaceTL(b.rectTransform, 920, y, 780, th + 6f);
                if (th >= 210f) { b.enableAutoSizing = true; b.fontSizeMin = 18; b.fontSizeMax = 26; }
                y += th;
            }
            if (!string.IsNullOrEmpty(sub))
            {
                TextMeshProUGUI s = Txt(parent, sub, 20, CountGrey, false, TextAlignmentOptions.Top);
                s.textWrappingMode = TextWrappingModes.Normal;
                float sh = Mathf.Min(s.GetPreferredValues(sub, 780f, 0f).y, 90f);
                PlaceTL(s.rectTransform, 920, y + 10f, 780, sh + 4f);
                y += sh + 10f;
            }
            return y;
        }

        private static float BarsTop(float wanted, float headerBottom, int n, float step, float h)
        {
            float top = Mathf.Max(wanted, headerBottom);
            float last = top + (n - 1) * step + h;
            if (last > 995f) top = Mathf.Max(headerBottom - 20f, 995f - (n - 1) * step - h); // le sous-titre du bas commence vers y 1010
            return top;
        }

        private string SeatLine(F.FlowView f, int player, int me)
        {
            if (player == me) return "c'est toi";
            F.SeatV s = f.seats.FirstOrDefault(x => x.player == player);
            if (s == null) return "";
            return string.Equals(s.name, HeroName(s.classId), StringComparison.OrdinalIgnoreCase) ? "robot" : s.name;
        }

        private string ClassOf(F.FlowView f, int player)
        {
            F.SeatV s = f.seats.FirstOrDefault(x => x.player == player);
            return s != null ? s.classId : "";
        }

        // ------------------------------------------------------------------ événement

        /// <summary>Tests : le ruban « MICROS COUPÉS » des Backrooms est à l'écran.</summary>
        public bool DebugSilenceRibbon;

        /// <summary>Tests : l'écran des Backrooms est la pièce jaune en plein écran, et le nombre de portes à cliquer.</summary>
        public bool DebugBackroomsRoom;
        public int DebugBackroomsDoors;
        private static readonly string[] BackroomDoors = { "porte_neon", "porte_entrouverte", "porte_sortie" };

        /// <summary>
        /// Les Backrooms en plein écran (retour de Loïc, 10 décembre : « tout l'espace sur l'écran doit faire penser aux backrooms »).
        /// Le décor Resources/Decors/backrooms_piece (backrooms.js) : papier peint jaune, néons, moquette, et une feuille scotchée au mur où
        /// s'écrivent le texte, la règle et le compte des bulletins. À gauche, les trois portes sont les réponses : on clique une porte
        /// (Resources/Ui/porte_*.png), dans l'ordre propre à chaque joueur. Un voile sombre passe par à-coups : le néon grésille.
        /// Rend faux, sans rien poser, si ce n'est pas cet événement ou si le décor manque : l'écran ordinaire (le livre) prend le relais.
        /// </summary>
        private static readonly string[] BackroomEyes = { "oeil_porte_ouvert", "oeil_porte_mi", "oeil_porte_ferme" };
        private static readonly Color BackroomFlavor = new Color(0.33f, 0.29f, 0.25f, 1f);
        /// <summary>Pour les tests : l'état du néon cassé (0 éteint, 1 allumé, 2 étincelle) et de l'œil (0 ouvert, 1 à demi, 2 fermé, 3 éteint).</summary>
        public int DebugBackroomsNeon { get; private set; }
        public int DebugBackroomsEye { get; private set; }
        private int _brNeon = 1, _brEye;

        /// <summary>Le néon cassé, sur une boucle de 7 s (la même horloge que la maquette, Docs/maquette-vfx/backrooms.js) :
        /// il tient 2 s, clignote, reste mort près de 2 s, puis repart en deux étincelles.</summary>
        public static int BackroomNeon(float t)
        {
            float u = t % 7f;
            if (u < 2f) return 1; if (u < 2.08f) return 0; if (u < 2.16f) return 1; if (u < 2.22f) return 0; if (u < 2.4f) return 1;
            if (u < 4.2f) return 0; if (u < 4.26f) return 2; if (u < 4.4f) return 0; if (u < 4.46f) return 2; if (u < 4.5f) return 1; if (u < 4.56f) return 0;
            return 1;
        }

        /// <summary>L'œil de la porte entrouverte, sur une boucle de 11 s : il cligne, puis se ferme lentement, s'éteint près de 3 s, et revient.</summary>
        public static int BackroomEye(float t)
        {
            float u = t % 11f;
            if (u >= 1.5f && u < 1.58f) return 1; if (u >= 1.58f && u < 1.68f) return 2; if (u >= 1.68f && u < 1.76f) return 1;
            if (u < 5f) return 0; if (u < 5.25f) return 1; if (u < 5.9f) return 2; if (u < 8.6f) return 3; if (u < 8.9f) return 2; if (u < 9.05f) return 1;
            return 0;
        }

        private bool DrawBackrooms(F.FlowView f, F.EventV e)
        {
            DebugBackroomsRoom = false; DebugBackroomsDoors = 0;
            if (e == null || !e.doors || e.stage != 0) return false;
            if (!SceneBack(_phase, "backrooms_piece")) return false;
            DebugBackroomsRoom = true;
            bool voted = e.myVote != -2;
            Image neonOn = null, neonOff = null, neonSpark = null; var eye = new Image[3];
            for (int k = 0; k < e.options.Count && k < 3; k++)
            {
                F.OptionV o = e.options[k];
                int idx = o.index;
                string sprite = BackroomDoors[idx >= 0 && idx < BackroomDoors.Length ? idx : 0];
                bool ajar = sprite == "porte_entrouverte";
                bool mine = voted && e.myVote == idx;
                Image door = Img(_phase, sprite, "Porte " + idx);
                Place(door.rectTransform, 190f + k * 260f, 642f, 260f, 700f);
                if (door.sprite != null) door.color = voted && !mine ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
                // les textes des portes : plus gros et plus foncés (sur le PC ils sortaient plus pâles que sur la maquette)
                TextMeshProUGUI name = Txt(door.rectTransform, Caps(o.label), ajar ? 17 : 19, UiKit.Ink, true, TextAlignmentOptions.Center, 1);
                name.textWrappingMode = TextWrappingModes.Normal;
                Local(name.rectTransform, ajar ? -22f : 0f, -151f, ajar ? 164f : 196f, 56f);
                TextMeshProUGUI flavor = Txt(door.rectTransform, o.text, 16, BackroomFlavor, false, TextAlignmentOptions.Top);
                flavor.textWrappingMode = TextWrappingModes.Normal;
                flavor.fontStyle = FontStyles.Italic;
                Local(flavor.rectTransform, ajar ? -22f : 0f, -56f, ajar ? 158f : 196f, 112f);
                if (sprite == "porte_neon")
                {
                    // le néon cassé (retour de Loïc, 10 décembre) : il pend de travers au-dessus de la porte, s'éteint, se rallume en claquant
                    neonOn = Img(door.rectTransform, "neon_casse_allume", "Néon cassé allumé"); neonOn.raycastTarget = false;
                    neonOff = Img(door.rectTransform, "neon_casse_eteint", "Néon cassé éteint"); neonOff.raycastTarget = false;
                    neonSpark = Img(door.rectTransform, "neon_etincelle", "Étincelle du néon"); neonSpark.raycastTarget = false;
                    Local(neonOn.rectTransform, 0f, -285f, 260f, 130f); Local(neonOff.rectTransform, 0f, -285f, 260f, 130f);
                    Local(neonSpark.rectTransform, 60f, -264f, 60f, 60f);
                }
                if (ajar)
                {
                    // l'œil dans le noir (retour de Loïc, 10 décembre) : il cligne, se ferme, s'éteint, puis revient
                    for (int q = 0; q < 3; q++)
                    {
                        eye[q] = Img(door.rectTransform, BackroomEyes[q], "Œil de la porte " + q); eye[q].raycastTarget = false;
                        Local(eye[q].rectTransform, 89f, 30f, 48f, 40f);
                    }
                }
                if (mine)
                {
                    Image tag = Img(door.rectTransform, "__aucun", "Ta porte"); tag.sprite = null; tag.color = UiKit.Red;
                    Local(tag.rectTransform, ajar ? -22f : 0f, 150f, 150f, 40f);
                    TextMeshProUGUI tt = Txt(tag.rectTransform, "TA PORTE", 18, UiKit.Cream, true, TextAlignmentOptions.Center, 3);
                    UiKit.Stretch(tt.rectTransform);
                }
                if (!voted)
                {
                    MakeClickable(door, () => PlayFlow(FK.VoteEvent, idx));
                    HoverLift.Add(door, door.rectTransform, new Vector2(0f, -8f));
                }
                DebugTarget("event:" + idx, door);
                DebugBackroomsDoors++;
            }
            // quand le néon cassé s'éteint, toute la pièce perd un peu de lumière : un voile sombre (il ne prend pas les clics)
            Image veil = Img(_phase, "__aucun", "Néon qui grésille"); veil.sprite = null; veil.raycastTarget = false;
            veil.color = new Color(0.08f, 0.07f, 0.02f, 0f);
            PlaceTL(veil.rectTransform, 0, 0, StageW, StageH);
            Action<float, bool> pose = (now, sound) =>
            {
                if (veil == null) return;
                int n = BackroomNeon(now), y = BackroomEye(now);
                veil.color = new Color(0.08f, 0.07f, 0.02f, n == 0 ? 0.14f : 0f);
                if (neonOn != null) neonOn.enabled = n != 0;
                if (neonOff != null) neonOff.enabled = n == 0;
                if (neonSpark != null) neonSpark.enabled = n == 2;
                float u = now % 11f;
                float a = u >= 5.25f && u < 5.9f ? 1f - (u - 5.25f) / 0.65f : u >= 8.6f && u < 8.9f ? (u - 8.6f) / 0.3f : 1f;
                for (int q = 0; q < 3; q++)
                    if (eye[q] != null) { eye[q].enabled = y == q; eye[q].color = new Color(1f, 1f, 1f, a); }
                DebugBackroomsNeon = n; DebugBackroomsEye = y;
                if (sound && neonOn != null && n != _brNeon)
                {
                    // le petit bruit : un claquement sec quand il lâche, un bourdonnement plus grave quand il repart
                    if (n == 0 && _brNeon == 1 && now % 7f < 2.1f) Sfx.Play("neon", 0.3f, 1.3f);
                    else if (n == 2) Sfx.Play("neon", 0.45f, 0.8f + 0.1f * Mathf.Sin(now * 3f));
                }
                if (sound && eye[0] != null && y == 1 && _brEye == 0 && u >= 5f) Sfx.Play("paupiere", 0.3f, 0.9f);
                _brNeon = n; _brEye = y;
            };
            pose(Now, false);
            _mapAnim.Add((now, st) => pose(now, true));

            DebugSilenceRibbon = e.silence;
            if (e.silence) VocalRibbon(_phase, e.id + "|" + e.title, e.discussSeconds, 1310f, 108f, "MICROS COUPÉS");
            float y = EventHeader(_phase, e.title, e.text, null);
            y = RuleBox(_phase, e.rules, y);
            // le bouton du possédé : au bas de la feuille (à y 1044 il passait sous la ligne du Lecteur, retour du PC)
            SpoilButton(_phase, e, 1310f, 946f);
            BallotCount(_phase, true, e.votedCount, f.playerCount, y + 40f);
            // une phrase courte : la longue débordait de la feuille (x 884 à 1742), et la règle dit déjà que l'ordre change
            TextMeshProUGUI foot = Txt(_phase, voted ? "Tu as pris ta porte. On attend les autres, sans un mot." : "Clique une porte. Personne ne voit laquelle.", 19, CountGrey, false);
            foot.fontStyle = FontStyles.Italic;
            Place(foot.rectTransform, 1310, Mathf.Min(y + 130f, 900f), 760, 30);
            GuideDouble(foot); // la bulle de Salem le redit et se pose dessus
            return true;
        }

        private void DrawEventV2(PlayerView v, F.FlowView f)
        {
            F.EventV e = f.evt;
            int me = v.playerId;
            DebugBackroomsRoom = false;
            PaperBack(_phase);
            if (e.stage == 2) { DrawChestV2(v, f, e); return; }
            if (e.stage == 3) { DrawInsigniaV2(v, f, e); return; }
            // Les Backrooms prennent tout l'écran : plus de livre, la pièce jaune et ses trois portes à cliquer
            if (DrawBackrooms(f, e)) return;
            // chaque événement dans son lieu (10 déc.) : les réponses sont des choses à cliquer dans le décor
            bool cardsVote0 = e.stage == 0 && (e.mode == 2 || e.mode == 5);
            if (!cardsVote0 && DrawScene(f, e)) return;
            if (!cardsVote0) { DebugSceneOn = false; DebugSceneId = ""; }
            Texture2D sheet = _art != null ? _art.EventSheet(e.id) : null;
            bool cardsVote = e.stage == 0 && (e.mode == 2 || e.mode == 5);
            // Le livre du Lecteur (9 déc., identité des écrans hors combat) : la carte est posée sur la page de gauche d'un grand livre ouvert,
            // le texte et les réponses s'écrivent sur la page de droite. Sans l'image (Resources/Decors/livre_lecteur), le papier nu reste.
            bool book = !cardsVote && SceneBack(_phase, "livre_lecteur");
            if (book) BookToys();
            // la carte commence à y 275 : au-dessus, la colonne des PV et ses reliques vont jusqu'à x 490 et y 270 (retour du PC, 10 décembre)
            if (!cardsVote) BigCard(_phase, sheet, 6, 6, 36, 5.73f, 590, 612, 432, 675, 1f);
            // la page où l'on nomme pose son ruban elle-même, par-dessus son décor (sinon la page le cachait : retour du PC, 10 déc.)
            // dans le livre, le ruban se pose sur la page de droite, au-dessus du titre (il était à cheval sur la pliure, x 884 : retour du PC)
            if (e.vocal && !cardsVote) VocalRibbon(_phase, e.id + "|" + e.title, e.discussSeconds, book ? 1310f : 960f);
            // Les Backrooms : le contraire du vocal. Le même ruban, pour dire de se taire, avec son compte à rebours (même place que le vocal).
            DebugSilenceRibbon = e.silence && e.stage == 0 && !cardsVote;
            if (DebugSilenceRibbon) VocalRibbon(_phase, e.id + "|" + e.title, e.discussSeconds, book ? 1310f : 960f, 108f, "MICROS COUPÉS");

            if (e.stage == 1) { DrawHammerV2(v, f, e, me); return; }

            bool designate = e.mode == 2 || e.mode == 5;
            bool open = e.mode == 0 || e.mode == 2;
            string text = e.text;
            string rule = null;
            if (designate)
                foreach (string mark in new[] { " Le désigné", " La désignée", " Le nommé" })
                {
                    int cut = text.IndexOf(mark, StringComparison.Ordinal);
                    if (cut > 0) { rule = text.Substring(cut + 1); text = text.Substring(0, cut); break; }
                }
            if (cardsVote) { DrawDesignateCards(v, f, e, text, rule, open); return; }
            float y = EventHeader(_phase, e.title, text, rule);
            y = RuleBox(_phase, e.rules, y);
            SpoilButton(_phase, e);
            bool ruled = !string.IsNullOrEmpty(e.rules);
            float countY = y + (ruled ? 40f : 56f);
            BallotCount(_phase, !open, e.votedCount, f.playerCount, countY);
            float under = countY + (ruled ? 66f : 76f);
            bool voted = e.myVote != -2;
            var bars = new List<(BarSpec spec, bool sep)>();
            foreach (F.OptionV o in e.options)
            {
                F.OptionV opt = o;
                var s = new BarSpec { mine = voted && e.myVote == o.index, click = () => PlayFlow(FK.VoteEvent, opt.index) };
                if (designate && o.index >= 0)
                {
                    s.sign = o.text;
                    s.title = Caps(HeroName(o.text));
                    s.effect = SeatLine(f, o.index, me);
                    s.dim = !o.allowed;
                }
                else if (designate)
                {
                    s.title = Caps(o.label);
                    s.effect = "Tu ne nommes personne.";
                }
                else
                {
                    s.title = o.label;
                    s.effect = o.text.Length > 0 && !o.label.ToLowerInvariant().Contains(o.text.ToLowerInvariant()) ? o.text : "";
                    s.dim = !o.allowed;
                }
                if (open)
                    s.voters = e.ballots.Where(b => b.option == o.index).Select(b => ClassOf(f, b.player)).Where(c => c.Length > 0).ToList();
                bars.Add((s, designate && o.index < 0));
            }
            if (e.canExtra && !e.extraCast)
            {
                string lab = e.extraLabel ?? "";
                int cut = lab.IndexOf(" : ", StringComparison.Ordinal);
                var s = new BarSpec
                {
                    title = cut > 0 ? lab.Substring(0, cut) : "Bulletin en plus",
                    effect = cut > 0 ? lab.Substring(cut + 3) : lab,
                    dark = true, picto = "picto_oeil",
                    click = () => PlayFlow(FK.ExtraBallot)
                };
                bars.Add((s, true));
            }
            float h = designate ? 92f : 110f, step = designate ? 108f : 134f;
            int seps = bars.Count(b => b.sep);
            float top = BarsTop(designate ? 436f : 500f, under, bars.Count, step, h + seps * 12f / Mathf.Max(1, bars.Count));
            if (bars.Count > 1 && top + (bars.Count - 1) * step + h + seps * 12f > 995f) step = Mathf.Max(h + 6f, (995f - h - seps * 12f - top) / (bars.Count - 1));
            if (bars.Count > 0 && top + (bars.Count - 1) * step + h + seps * 12f > 995f)
            {
                // Une règle en clair prend de la place : les barres s'affinent pour tenir au-dessus du bas de l'écran.
                step = Mathf.Max(62f, (995f - top - seps * 12f) / bars.Count);
                h = Mathf.Max(56f, step - 8f);
            }
            float yy = top;
            foreach (var b in bars)
            {
                if (b.sep) yy += 12f;
                OptionBar(_phase, yy, h, b.spec);
                yy += step;
            }
            string foot = e.doors ? "Personne ne voit ta porte. Chez les autres, elles ne sont pas dans cet ordre." : e.mode == 3 ? "Il faut l'unanimité." : (e.mode == 5 ? "Personne ne voit le nom que tu écris." : "En cas d'égalité, le sort décide.");
            if (yy - step + h + 50f < 1005f)
            {
                TextMeshProUGUI ft = Txt(_phase, foot, 20, CountGrey, false);
                Place(ft.rectTransform, 1310, yy - step + h + 50f, 800, 30);
            }
        }

        /// <summary>Le Marteau : celui qui le tient choisit une cible (une barre par joueur), puis la sanction (une barre par sanction).</summary>
        private void DrawHammerV2(PlayerView v, F.FlowView f, F.EventV e, int me)
        {
            if (e.judge != me)
            {
                EventHeader(_phase, e.title, "Le Marteau est entre les mains de " + SeatName(e.judge) + ".", "Tout le monde recule d'un pas.");
                return;
            }
            if (_hammerTarget < 0)
            {
                float y = EventHeader(_phase, e.title, "Tu tiens le Marteau. Qui frappes-tu ?", null);
                var others = f.seats.Where(s => s.player != me).ToList();
                float top = BarsTop(436f, y + 40f, others.Count, 108f, 92f);
                foreach (F.SeatV s in others)
                {
                    int target = s.player;
                    OptionBar(_phase, top, 92f, new BarSpec { sign = s.classId, title = Caps(HeroName(s.classId)), effect = s.name, click = () => { _hammerTarget = target; Redraw(); } });
                    top += 108f;
                }
                return;
            }
            float y2 = EventHeader(_phase, e.title, "Tu frappes " + SeatName(_hammerTarget) + ". Comment ?", null);
            float t2 = BarsTop(436f, y2 + 40f, e.sanctions.Count + 1, 108f, 92f);
            foreach (F.OptionV sanc in e.sanctions)
            {
                F.OptionV sc = sanc;
                OptionBar(_phase, t2, 92f, new BarSpec { title = Caps(sc.label), effect = sc.text, click = () => { int t0 = _hammerTarget; _hammerTarget = -1; PlayFlow(FK.Hammer, t0, sc.index); } });
                t2 += 108f;
            }
            OptionBar(_phase, t2 + 12f, 92f, new BarSpec { title = "UNE AUTRE CIBLE", effect = "Revenir au choix du joueur.", dark = true, click = () => { _hammerTarget = -1; Redraw(); } });
        }

        // ------------------------------------------------------------------ tribunal

        private void DrawTribunalV2(PlayerView v, F.FlowView f)
        {
            int me = v.playerId;
            F.TribunalV tr0 = f.tribunal;
            if (tr0.stage == 0) { DrawDepositionsV2(v, f); return; }
            DrawTribunalCards(v, f);
        }

        // ------------------------------------------------------------------ compte rendu (résultat d'un vote, d'un événement)

        /// <summary>Tests : la feuille du dernier panneau « notice » (x, y, largeur, hauteur en pixels de scène).</summary>
        public Rect DebugNoticeSheet;

        private void DrawNoticeV2(int seat, F.NoticeV notice)
        {
            // un avis de la carte (Un ange majeur, le Trésor, le Sacre…) se lit dans son lieu, en plein écran (CombatScreen.MapScenes.cs)
            if (DrawNoticeScene(seat, notice)) return;
            // « Je conteste ! » : la boule montrée à toute la table et le tampon MENTEUR ou VRAI (CombatScreen.Contest.cs)
            if (DrawContestCard(seat, notice)) return;
            // le compte rendu d'un vote : en images, avec peu de mots (CombatScreen.Report.cs)
            if (DrawReportCard(seat, notice)) return;
            DebugNoticeSceneId = "";
            int id = notice.id;
            Image veil = Img(_noticeLayer, "__aucun", "Voile");
            veil.sprite = null;
            // 0,82 avant : le mélange se fait en espace linéaire, le papier de l'écran du dessous ne tombait qu'à mi-gris et ses mots
            // se lisaient autour de la feuille (« QUI SERA CHEF ? » sous le compte rendu de la Balance, captures du 12 décembre)
            veil.color = new Color(0.114f, 0.102f, 0.137f, 0.94f);
            PlaceTL(veil.rectTransform, -400, -400, StageW + 800, StageH + 800);
            veil.raycastTarget = true;
            // Lisibilité (captures du PC, 8 décembre) : le texte s'écrivait en crème à même le décor, par-dessus les cartes.
            // Il tient maintenant sur une feuille de papier opaque, à l'encre, le ruban du titre juste au-dessus.
            int n = Mathf.Min(10, notice.lines.Count);
            string text = string.Join("\n", notice.lines.Take(n));
            int rows = 0;
            foreach (string l in notice.lines.Take(n)) rows += Mathf.Max(1, Mathf.CeilToInt((l ?? "").Length / 84f));
            float sheetH = Mathf.Clamp(rows * 36f + 84f, 220f, 680f);
            float top = Mathf.Max(262f, 600f - sheetH * 0.5f);
            DebugNoticeSheet = new Rect(340f, top, 1240f, sheetH);
            Image shade = Img(_noticeLayer, "__aucun", "Ombre de la feuille"); shade.sprite = null;
            shade.color = new Color(0f, 0f, 0f, 0.35f);
            PlaceTL(shade.rectTransform, 348f, top + 10f, 1240f, sheetH);
            shade.raycastTarget = false;
            Image sheet = Img(_noticeLayer, "__aucun", "Feuille"); sheet.sprite = null;
            sheet.color = UiKit.Cream;
            PlaceTL(sheet.rectTransform, 340f, top, 1240f, sheetH);
            UiKit.InkOutline(sheet.gameObject, 4f);
            sheet.raycastTarget = false;
            PaperGrain(sheet.rectTransform);
            Image rib = Img(_noticeLayer, "ruban_titre", "Ruban");
            Place(rib.rectTransform, 960, top - 54f, 780, 84);
            rib.color = UiKit.Hex(0xe8573f);
            TextMeshProUGUI t = Txt(rib.rectTransform, Caps(notice.title), 32, UiKit.Cream, true, TextAlignmentOptions.Center, 7);
            Local(t.rectTransform, 0, -2, 640, 60);
            t.enableAutoSizing = true; t.fontSizeMin = 18; t.fontSizeMax = 32;
            TextMeshProUGUI body = Txt(_noticeLayer, text, 26, UiKit.Ink, false, TextAlignmentOptions.Midline);
            PlaceTL(body.rectTransform, 380f, top + 30f, 1160f, sheetH - 60f);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.lineSpacing = 14f;
            body.enableAutoSizing = true; body.fontSizeMin = 15; body.fontSizeMax = 26;
            body.fontStyle = FontStyles.Italic;
            body.raycastTarget = false;
            // sous la languette, le mot « suite » sur un fond plein : il ne se mêle plus au mot de l'écran du dessous (« repartir »)
            Image wordBack = Img(_noticeLayer, "__aucun", "Fond du mot"); wordBack.sprite = null;
            wordBack.color = new Color(0.114f, 0.102f, 0.137f, 1f);
            Place(wordBack.rectTransform, 1846, 1028, 170, 34);
            wordBack.raycastTarget = false;
            Action ok = () => { _noticeSeen[seat] = id; ClearNotice(); };
            SuiteTab(_noticeLayer, "suite", ok);
        }

        /// <summary>La languette « suite » au bord droit (centre y 950), avec son mot dessous.</summary>
        private Image SuiteTab(Transform parent, string word, Action click, bool grey = false, bool dark = true)
        {
            Image tab = Img(parent, "languette_suite", "Suite");
            Place(tab.rectTransform, 1920 - 95 + 10, 950, 190, 120);
            if (tab.sprite == null) tab.color = UiKit.Ochre;
            if (grey) tab.color = new Color(0.55f, 0.55f, 0.55f, 1f);
            else
            {
                MakeClickable(tab, click);
                HoverLift.Add(tab, tab.rectTransform, new Vector2(-8f, 0f));
            }
            TextMeshProUGUI w = Txt(parent, word, 19, dark ? UiKit.Cream : UiKit.Ink, false);
            Place(w.rectTransform, 1846, 1028, 160, 30);
            return tab;
        }
    }
}
