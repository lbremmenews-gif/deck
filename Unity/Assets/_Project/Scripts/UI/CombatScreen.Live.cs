using System;
using System.Collections.Generic;
using Deck.Authority;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Les événements en mini-jeux (demande de Loïc du 24 décembre 2026) : ce que les écrans ont en commun. La consigne, puis la scène : la main du
    /// joueur part vers l'hôte (LiveLink.Send), l'image de l'hôte revient quinze fois par seconde et l'écran glisse de l'une à l'autre.
    /// L'état vit dans des champs : l'écran peut être redessiné en plein jeu, le jeu continue. Les jeux : CombatScreen.LiveGames.cs, puis .LiveGames2.cs à .LiveGames16.cs.
    /// Règles : Rules/Flow/LiveGame.cs. Décors et pièces : Docs/maquette-vfx/minijeux.js (mêmes mesures). Notice : Docs/MINI_JEUX.md.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float LiveSendEvery = 1f / 20f, LiveViewEvery = 1f / 15f, LiveStripY = 984f;
        private static readonly Color LiveNight = new Color(0.05f, 0.04f, 0.07f, 1f), LiveRed = new Color(0.78f, 0.24f, 0.17f, 1f);

        private int _liveSeen = -1;            // le numéro du mini-jeu à l'écran
        private F.LiveV _lv, _lvOld;           // la dernière image de l'hôte et celle d'avant
        private float _lvK, _liveT;            // où l'on en est entre les deux, et le temps du jeu qui va avec
        private int _liveAct = -1;             // le geste à envoyer avec la prochaine main
        private float _liveSentAt = -10f;
        private bool _liveHeldSent, _liveRight, _liveEndSeen, _liveStarted;
        private int _liveCount = -1;
        private readonly int[] _liveOld = new int[8];       // les compteurs déjà vus (une lettre gravée, une porte fermée…) : chacun ne sonne qu'une fois
        private readonly Dictionary<int, int> _liveBarkSeen = new Dictionary<int, int>();
        private float _liveShakeAt = -10f, _liveShakeAmp, _liveScareAt = -100f;
        private float _livePopAt = -10f, _livePopX, _livePopY;
        private string _livePopText = "";
        private float _livePopRoom = 1880f; // la largeur où le mot doit tenir (l'écran de télé du Pape : 620)
        private Vector2 _liveClock;         // le centre de la pastille du temps ; loin de l'écran quand le jeu n'en a pas
        private Color _livePopColor;

        /// <summary>Tests : le clic droit, le jeu à l'écran, et ce qui y a été dessiné.</summary>
        public bool DebugLiveRight;
        public string DebugLiveId => Flow != null && Flow.live.on ? Flow.live.id : "";
        /// <summary>Un mini-jeu se joue en ce moment, la consigne est passée : rien ne doit le couvrir.</summary>
        internal static bool LivePlaying(F.FlowView f) => f != null && (F.FlowPhase)f.phase == F.FlowPhase.Live && f.live != null && f.live.stage == 1;
        public F.LiveV DebugLiveView => _lv;
        public int DebugLiveSent { get; private set; }
        /// <summary>Le milieu du bouton PRÊT.</summary>
        public Vector2 DebugLiveReady { get; private set; }
        public int DebugLiveBubbles { get; private set; }

        private static string LiveSignature(F.FlowView f)
        {
            F.LiveInfoV a = f.live;
            return a.id + "|" + a.serial + "|" + a.stage + "|" + a.ready + "|" + string.Join("", a.readys.Select(r => r ? '1' : '0'));
        }

        private void LiveLeave() { _liveSeen = -1; _lv = _lvOld = null; }

        private void DrawLive(PlayerView v, F.FlowView f)
        {
            F.LiveInfoV a = f.live;
            if (a.serial != _liveSeen)
            {
                _liveSeen = a.serial; _lv = _lvOld = null; _liveT = -F.LiveGame.Countdown; _liveAct = -1; _liveSentAt = -10f; _liveHeldSent = _liveEndSeen = _liveStarted = false; _liveCount = -1;
                for (int i = 0; i < _liveOld.Length; i++) _liveOld[i] = -1;
                _liveBarkSeen.Clear(); _liveShakeAt = _livePopAt = -10f; _liveScareAt = -100f; _liveLid = 0f; _liveSaidOpen = false; _liveOpened = false; _livePlanSig = "";
                Sfx.Play("mini_entree", 0.8f);
            }
            if (a.stage == 1 && !_liveStarted)
            {
                // on lisait son deck ou la carte en attendant les autres : le jeu part, la fenêtre se referme, elle le couvrirait
                _liveStarted = true;
                if (_popupOpen) ClosePopup();
                if (_colOpen) CloseCollection();
            }
            // tout ce qui est « le monde » tremble ensemble ; la bande de la table et le temps ne bougent pas
            RectTransform world = UiKit.Rect("Monde du mini-jeu", _phase);
            PlaceTL(world, 0, 0, StageW, StageH);
            FairBox(world, -40, -40, StageW + 80, StageH + 80, LiveNight);
            SceneBack(world, "mini_" + a.id);
            Narrator.Quiet = true; _mapAnim.Add((now, st) => Narrator.Quiet = true);   // pas de phrase du Lecteur ici : sa bande couvre la table
            if (a.stage == 0) { LiveBrief(a, world, f); LiveSeats(f, a); return; }
            _mapAnim.Add((now, st) => LiveTick(now, world));
            RectTransform top = UiKit.Rect("Par-dessus", _phase);
            PlaceTL(top, 0, 0, StageW, StageH);
            _liveClock = new Vector2(-9999f, -9999f);
            switch (a.id)
            {
                case "ouija": OuijaBuild(world, top, f); break;
                case "statue": StatueBuild(world, top); break;
                case "cassette": CassetteBuild(world, top, f); break;
                case "mandela": MandelaBuild(world, top, f); break;
                case "zone51": ZoneBuild(world, top, f); break;
                case "radio": RadioBuild(world, top); break;
                case "pape": PapeBuild(world, top, f); break;
                case "chambre": ChambreBuild(world, top, f); break;
                case "champ": ChampBuild(world, top, f); break;
                case "etables": EtBuild(world, top, f); break;
                case "machin": MaBuild(world, top, f); break;
                case "seau": SeBuild(world, top, f); break;
                case "passager": PaBuild(world, top, f); break;
                case "cube": CuBuild(world, top, f); break;
                case "bois": BoBuild(world, top, f); break;
                case "chaine": ChBuild(world, top, f); break;
                case "tricycle": TcBuild(world, top, f); break;
                case "borgne": BgBuild(world, top, f); break;
                case "sacre": SaBuild(world, top, f); break;
                case "manon": MnBuild(world, top, f); break;
                default: GardeBuild(world, top, f); break;
            }
            LivePopBuild(top);
            LiveSeats(f, a);
            LiveCountBuild(a);
        }

        // ------------------------------------------------------------------ la consigne

        /// <summary>Le lieu en pleine lumière à gauche, la consigne sur un papier à droite : ce qu'il faut faire, ce que fait la souris, ce qu'on gagne.</summary>
        private void LiveBrief(F.LiveInfoV a, RectTransform world, F.FlowView f)
        {
            if (a.id == "ouija") { OuijaCandles(world, null); ToyPiece(world, "mini_ouija_goutte", 640, 720, 187, 216); }
            else if (a.id == "statue") for (int s = 0; s < 2; s++) LiveAngel(ToyPiece(world, "mini_statue_0", 0, 0, 760, 960, 0.5f, 1f), s, 60f);
            else if (a.id == "cassette")
            {
                RectTransform screen = LiveMask(world, "Écran de la télévision", 510, 100, 900, 556);
                RectTransform shot = UiKit.Rect("Image", screen); PlaceTL(shot, 0, 0, 900, 556);
                CassetteShot(shot, 5, 1, 0); ToyPiece(screen, "mini_garde_lignes", 0, 0, 900, 556);
                foreach (float cx in CassetteX) ToyPiece(world, "mini_cassette_bande", cx - 116, 810, 232, 148);
            }
            else if (a.id == "mandela") MandelaThings(world);
            else if (a.id == "zone51")
            {
                List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int skip = Mathf.Max(0, 4 - seats.Count) / 2;
                ZoneLamp(world, false);
                for (int i = 0; i < seats.Count; i++) { int lane = Mathf.Min(3, i + skip), k = i; ZoneRunner z = ZoneMake(world, seats[i], lane); _mapAnim.Add((now, st) => ZonePose(z, k % 2 == 0 ? 1 : 0, 8f + 17f * k, lane, 0, now)); }
            }
            else if (a.id == "radio")
            {
                Action<float> eye = RadioEye(world), needle = RadioNeedle(world); Action<float, bool, float> doll = RadioDoll(world);
                _mapAnim.Add((now, st) => { eye(0.5f + 0.3f * Mathf.Sin(now * 1.4f)); needle(0.5f + 0.28f * Mathf.Sin(now * 0.9f)); doll(now, false, 0f); });
            }
            else if (a.id == "pape") PapeTeaser(world);
            else if (a.id == "chambre") ChambreTeaser(world, f);
            else if (a.id == "champ") ChampTeaser(world);
            else if (a.id == "etables") EtTeaser(world);
            else if (a.id == "machin") MaTeaser(world);
            else if (a.id == "seau") SeTeaser(world, f);
            else if (a.id == "passager") PaTeaser(world, f);
            else if (a.id == "cube") CuTeaser(world, f);
            else if (a.id == "bois") BoTeaser(world, f);
            else if (a.id == "chaine") ChTeaser(world, f);
            else if (a.id == "tricycle") TcTeaser(world);
            else if (a.id == "borgne") BgTeaser(world, f);
            else if (a.id == "sacre") SaTeaser(world, f);
            else if (a.id == "manon") MnTeaser(world, f);
            else { RectTransform tv = GardeTv(world); GardeCam(tv, 0); ToyPiece(tv, "mini_garde_masque_0", 270, 90, 340, 453); ToyPiece(tv, "mini_garde_lignes", 0, 0, 900, 556); }

            LiveBriefSheet(a);
        }

        // ------------------------------------------------------------------ la bande de la table

        /// <summary>Tout en bas, chacun a sa case : son portrait, son nom, et ce qu'il crie, dans une bulle.</summary>
        private void LiveSeats(F.FlowView f, F.LiveInfoV a)
        {
            FairBox(_phase, 0, LiveStripY, StageW, StageH - LiveStripY, new Color(0.05f, 0.04f, 0.07f, 0.96f), "Bande de la table");
            FairBox(_phase, 0, LiveStripY, StageW, 4, UiKit.Ochre);
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList();
            float w = StageW / Mathf.Max(1, seats.Count);
            for (int i = 0; i < seats.Count; i++)
            {
                F.SeatV s = seats[i];
                float x = i * w;
                Texture2D tex = _art != null ? _art.HeroCard(s.classId, out _) : null;
                RectTransform pr = UiKit.Rect("Portrait " + s.name, _phase);
                PlaceTL(pr, x + 18, LiveStripY + 10, 52, 81);
                var ri = pr.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false;
                if (tex == null) ri.color = UiKit.Muted;
                bool me = _v != null && s.player == _v.playerId, ready = a.stage == 0 && s.player < a.readys.Count && a.readys[s.player];
                TextMeshProUGUI name = FairTxt(_phase, Caps(s.name) + (me ? " (TOI)" : ""), x + 88, LiveStripY + 22, w - 110, 50, 24, me ? UiKit.Ochre : UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
                name.enableAutoSizing = true; name.fontSizeMin = 14f; name.fontSizeMax = 24f; name.textWrappingMode = TextWrappingModes.NoWrap;
                if (a.stage == 0)
                {
                    name.text += ready ? "\n<size=70%>EST PRÊT</size>" : "\n<size=70%>LIT LA CONSIGNE</size>";
                    continue;
                }
                Image bubble = ToyPiece(_phase, "mini_bulle", x + 76, LiveStripY - 6, Mathf.Min(w - 84, 396), 99, 0.16f, 1f);
                TextMeshProUGUI said = FairTxt(bubble != null ? bubble.transform : _phase, "", 14, 6, Mathf.Min(w - 84, 396) - 30, 62, 25, UiKit.Ink);
                LiveFit(said, 11f, true);   // une bulle, une ligne : « JE PRENDS LA GAUCHE ! » passait à la ligne et son haut était coupé
                RectTransform br = bubble != null ? bubble.rectTransform : said.rectTransform; int seat = s.player; float at = -10f;
                br.gameObject.SetActive(false);
                _mapAnim.Add((now, st) =>
                {
                    if (br == null || name == null) return;
                    F.LiveBarkV b = _lv != null ? _lv.barks.FirstOrDefault(k => k.seat == seat) : null;
                    bool on = b != null;
                    if (br.gameObject.activeSelf != on) { br.gameObject.SetActive(on); name.enabled = !on; if (on) at = now; }
                    if (!on) return;
                    if (said.text != b.text) { said.text = b.text; at = now; DebugLiveBubbles++; }
                    if (!_liveBarkSeen.TryGetValue(seat, out int seen) || seen != b.serial) { _liveBarkSeen[seat] = b.serial; at = now; Sfx.Play("mini_cri", 0.6f, 0.85f + 0.13f * seat); }
                    float u = Mathf.Clamp01((now - at) / 0.16f);
                    br.localScale = Vector3.one * (0.6f + 0.4f * u + 0.12f * Mathf.Sin(u * Mathf.PI));
                });
            }
        }

        /// <summary>L'écriture se resserre plutôt que de déborder (l'allemand et le russe sont plus longs). oneLine : jamais deux lignes.</summary>
        private static TextMeshProUGUI LiveFit(TextMeshProUGUI t, float min, bool oneLine = false)
        {
            t.fontSizeMax = t.fontSize; t.fontSizeMin = min; t.enableAutoSizing = true;
            if (oneLine) t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        // ------------------------------------------------------------------ la main et l'image

        private void LiveTick(float now, RectTransform world)
        {
            FairReadMouse();
            var mouse = UnityEngine.InputSystem.Mouse.current;
            _liveRight = DebugFairMouse.HasValue ? DebugLiveRight : mouse != null && mouse.rightButton.wasPressedThisFrame;
            DebugLiveRight = false;
            if (_popupOpen || _colOpen) _fairClick = _fairHeld = _liveRight = false;   // le menu est ouvert par-dessus : ses clics ne traversent pas
            // l'image de l'hôte : on glisse de l'avant-dernière à la dernière
            F.LiveV last = LiveLink.View;
            if (last != null && last.serial == _liveSeen)
            {
                _lv = last; _lvOld = LiveLink.Before ?? last;
                // Le temps qui les sépare vraiment : à soixante images par seconde, l'hôte n'en envoie que douze, et glisser en un quinzième de seconde
                // arrêtait tout une image sur cinq. Pas plus d'un dixième : après un accroc de l'hôte, la suivante arrive bien avant.
                float gap = _lv.t > _lvOld.t ? Mathf.Clamp(_lv.t - _lvOld.t, 0.03f, 0.1f) : LiveViewEvery;
                _lvK = Mathf.Clamp01((Time.unscaledTime - LiveLink.At) / gap);
                _liveT = Mathf.Lerp(_lvOld.t, _lv.t, _lvK);
            }
            if (_lv != null && _lv.over && !_liveEndSeen) { _liveEndSeen = true; LiveEndSound(_lv); }
            // ma main part vingt fois par seconde, et tout de suite quand je clique
            if (LiveLink.Send != null && _lv != null && !_lv.over && (_liveAct >= 0 || _fairHeld != _liveHeldSent || Time.unscaledTime - _liveSentAt >= LiveSendEvery))
            {
                LiveLink.Send(new F.LiveInput(_fairMx, _fairMy, _fairHeld, _liveAct));
                _liveAct = -1; _liveHeldSent = _fairHeld; _liveSentAt = Time.unscaledTime; DebugLiveSent++;
            }
            if (world == null) return;
            float s = (now - _liveShakeAt) / 0.45f, amp = s >= 0f && s < 1f ? _liveShakeAmp * (1f - s) : 0f;
            world.anchoredPosition = new Vector2(960f + amp * Mathf.Sin(now * 71f), -540f + amp * Mathf.Cos(now * 57f));
            world.localScale = Vector3.one * (1f + amp / 540f);   // un peu plus grande tant qu'elle tremble : son bord ne découvre jamais le noir
        }

        private void LiveShake(float amp) { _liveShakeAt = Now; _liveShakeAmp = amp; }

        /// <summary>Vrai une seule fois quand un compteur de l'hôte monte. La première valeur vue ne compte pas (l'écran vient d'arriver).</summary>
        private bool LiveNew(int slot, int value)
        {
            int old = _liveOld[slot]; _liveOld[slot] = value;
            return old >= 0 && value > old;
        }

        private static void LivePut(Component c, float x, float y) { ((RectTransform)c.transform).anchoredPosition = new Vector2(x, -y); }

        /// <summary>Un mot qui jaillit (une lettre gravée, une mascotte chassée).</summary>
        private void LivePop(float x, float y, string text, Color c, float room = 1880f) { _livePopRoom = room; _livePopAt = Now; _livePopX = x; _livePopY = y; _livePopText = text; _livePopColor = c; }

        // Le mot est sur un ruban (24 décembre : « SCANDALE ! » se coupait en deux et se perdait dans l'image), à la largeur du mot, sans sortir de l'écran.
        private void LivePopBuild(RectTransform top)
        {
            RectTransform box = UiKit.Rect("Mot", top);
            PlaceTL(box, 0, 0, 700, 128); box.pivot = new Vector2(0.5f, 0.5f);
            var veil = box.gameObject.AddComponent<CanvasGroup>(); veil.blocksRaycasts = false; veil.interactable = false;
            Image rib = Img(box, "ruban_titre", "Ruban"); UiKit.Stretch(rib.rectTransform);
            TextMeshProUGUI t = Txt(box, "", 68, UiKit.Ink, true, TextAlignmentOptions.Center, 5);
            UiKit.Stretch(t.rectTransform); t.textWrappingMode = TextWrappingModes.NoWrap;
            box.gameObject.SetActive(false);
            string shown = ""; float wide = 0f;
            _mapAnim.Add((now, st) =>
            {
                if (box == null) return;
                float u = (now - _livePopAt) / 1.1f; bool on = u >= 0f && u < 1f;
                if (box.gameObject.activeSelf != on) box.gameObject.SetActive(on);
                if (!on) return;
                if (shown != _livePopText)
                {
                    shown = _livePopText; t.text = shown;
                    wide = Mathf.Max(260f, t.Measure(shown).x + 190f); box.sizeDelta = new Vector2(wide, 128f);
                }
                rib.color = _livePopColor;
                t.color = _livePopColor.g > 0.5f ? UiKit.Ink : UiKit.Cream;   // encre sur l'ocre, crème sur le rouge
                veil.alpha = 1f - Mathf.Clamp01((u - 0.75f) / 0.25f);
                float fit = Mathf.Min(1f, _livePopRoom / (wide * 1.05f)), half = wide * fit * 0.55f + 20f; // la place donnée au mot (l'écran de télé du Pape : 620)
                float x = Mathf.Clamp(_livePopX, half, 1920f - half), tall = 64f * fit + 38f, clear = wide * fit * 0.5f + 70f;
                // un mot plus long dans une autre langue (« SBAGLIATO! » pour « RATÉ ! ») ne passe pas sur l'heure : le ruban s'écarte du côté où il est déjà
                if (_livePopY > _liveClock.y - tall && Mathf.Max(150f, _livePopY - 45f) < _liveClock.y + tall && Mathf.Abs(x - _liveClock.x) < clear)
                {
                    float aside = x < _liveClock.x ? _liveClock.x - clear : _liveClock.x + clear;
                    if (aside >= half && aside <= 1920f - half) x = aside;
                }
                LivePut(box, x, Mathf.Max(150f, _livePopY - 60f * u));
                box.localScale = Vector3.one * fit * (u < 0.12f ? 0.5f + 0.65f * u / 0.12f : 1.15f - 0.15f * Mathf.Clamp01((u - 0.12f) / 0.15f));
            });
        }

        /// <summary>Le temps qui reste, sur une pastille noire. Sous le bandeau du décompte (y 400 à 636), elle attend que le jeu parte.</summary>
        private void LiveTimer(RectTransform top, float cx, float cy)
        {
            Image chip = FairBox(top, cx - 62, cy - 38, 124, 76, LiveNight, "Temps");
            UiKit.InkOutline(chip.gameObject, 3f); _liveClock = new Vector2(cx, cy);
            TextMeshProUGUI t = FairTxt(top, "", cx - 62, cy - 38, 124, 76, 48, UiKit.Cream);
            int shown = -1;
            _mapAnim.Add((now, st) =>
            {
                if (t == null || _lv == null) return;
                bool on = !_lv.over && (_liveT >= 0f || cy < 340f || cy > 700f) && (_liveT < 0f || _lv.left > 0f);
                if (chip.gameObject.activeSelf != on) { chip.gameObject.SetActive(on); t.enabled = on; }
                if (!on) return;
                int left = Mathf.CeilToInt(_lv.left);
                if (left == shown) return;
                if (shown > left && left <= 10 && left > 0 && !_lv.over) Sfx.Play("tictac", 0.4f);
                shown = left; t.text = left.ToString(); t.color = left <= 10 ? UiKit.Hex(0xf0624a) : UiKit.Cream;
            });
        }

        /// <summary>Trois, deux, un, avec le geste à faire ; à la fin, une phrase dit comment cela s'est passé.</summary>
        private void LiveCountBuild(F.LiveInfoV a)
        {
            // opaque : rien de ce qu'il couvre ne se lit derrière ses mots. À la Garde, il descend un peu : la ligne de la batterie ne dépasse pas dessous
            Image band = FairBox(_phase, 0, a.id == "garde" ? 440 : 400, StageW, 236, LiveNight, "Bandeau");
            FairBox(band.transform, 0, 0, StageW, 5, UiKit.Ochre); FairBox(band.transform, 0, 231, StageW, 5, UiKit.Ochre);
            TextMeshProUGUI big = FairTxt(band.transform, "", 160, 14, 1600, 128, 96, UiKit.Cream);
            TextMeshProUGUI small = LiveFit(FairTxt(band.transform, "", 260, 142, 1400, 76, 30, UiKit.Cream, false), 20f);
            LiveFit(big, 48f, true);
            float overAt = -1f;
            _mapAnim.Add((now, st) =>
            {
                if (band == null) return;
                bool count = _lv == null || _liveT < 0f, over = _lv != null && _lv.over;
                if (over && overAt < 0f) overAt = now;
                bool word = over && now - overAt > 0.9f && a.id != "manon";   // la dernière image d'abord, la phrase ensuite ; à MAnon, elle s'écrit sur l'écran géant
                if (band.gameObject.activeSelf != (count || word)) band.gameObject.SetActive(count || word);
                if (count)
                {
                    int n = Mathf.Clamp(Mathf.CeilToInt(-_liveT), 1, 3);
                    big.text = n.ToString(); small.text = a.hand;
                    if (n != _liveCount) { _liveCount = n; Sfx.Play("tictac", 0.6f, 0.8f); }
                    float u = 1f - (n + _liveT); big.transform.localScale = Vector3.one * (1f + 0.25f * Mathf.Clamp01(u));
                }
                else if (word)
                {
                    big.transform.localScale = Vector3.one; LivePut(band, 960f, a.id == "zone51" ? 190f : 830f);   // en bas, la dernière image reste visible ; à Zone 51, dans le ciel : on voit qui est au hangar
                    LiveEndWords(_lv, out string b, out string s); big.text = b; small.text = s;
                }
                else if (_liveCount > 0) { _liveCount = 0; Sfx.Play("foire_partez", 0.8f); }
            });
        }

        /// <summary>2 réussi, 1 à moitié, 0 raté : l'hôte l'a dit avec sa dernière image.</summary>
        private static int LiveLevel(F.LiveV v) => v.level;

        private static void LiveEndWords(F.LiveV v, out string big, out string small)
        {
            int l = LiveLevel(v);
            if (v.id == "ouija")
            {
                big = l == 2 ? "« " + v.ouija.slots + " »" : "L'ESPRIT S'EN VA";
                small = l == 2 ? "L'esprit a répondu. Il tient parole." : v.ouija.candles <= 0 ? "La dernière bougie vient de s'éteindre." : "Il n'a pas eu le temps de finir son mot.";
            }
            else if (v.id == "statue")
            {
                big = l == 0 ? "ELLE VOUS A TOUCHÉS" : "VOUS AVEZ TENU";
                small = l == 0 ? "Personne ne regardait à " + (v.statue.touched == 1 ? "droite." : "gauche.") : l == 2 ? "Elles n'ont presque pas bougé." : "Elles étaient tout près.";
            }
            else if (v.id == "cassette")
            {
                big = l == 2 ? "ELLE RACCROCHE" : l == 1 ? "ELLE HÉSITE" : "« SEPT JOURS »";
                small = l == 2 ? "La voix n'a plus rien à demander." : l == 1 ? "La voix hésite, puis raccroche." : "La voix a votre numéro, maintenant.";
            }
            else if (v.id == "mandela")
            {
                big = l == 2 ? "VOUS N'ÊTES PAS FOUS" : l == 1 ? "PRESQUE SÛRS" : "ET SI C'ÉTAIT VOUS ?";
                small = l == 2 ? "Le salon a bien changé, trois fois." : l == 1 ? "Un salon vous a échappé." : "Le salon dit qu'il n'a jamais changé.";
            }
            else if (v.id == "zone51")
            {
                big = v.zone.home >= v.zone.at.Count ? "TOUS AU HANGAR" : v.zone.home == 0 ? "PERSONNE AU HANGAR" : v.zone.home + " AU HANGAR";
                small = l == 2 ? "Ils ne pouvaient pas tous vous arrêter." : l == 1 ? "Les autres sont restés des cactus." : "Finalement, ils pouvaient tous vous arrêter.";
            }
            else if (v.id == "radio")
            {
                bool three = v.radio.strikes >= F.LiveRadio.MaxStrikes;
                big = l == 2 ? "LA PORTE S'OUVRE" : three ? "TROIS ALARMES" : "LA VOIX SE TAIT";
                small = l == 2 ? "Derrière, il y a la même pièce, et la même radio." : three ? "Le clavier ne répond plus." : "Le code est resté incomplet.";
            }
            else if (v.id == "pape")
            {
                bool cut = v.pape.scandals >= F.LivePape.MaxScandals;
                big = cut ? "ANTENNE COUPÉE" : l == 2 ? "LE MONDE A VU" : l == 1 ? "L'IMAGE ÉTAIT FLOUE" : "IL A FINI SON DISCOURS";
                small = l == 2 ? "Le Vatican parle d'un problème d'éclairage." : l == 1 ? "La moitié du monde y croit déjà." : cut ? "Trois scandales, et la foule se lève." : "Personne n'a rien remarqué.";
            }
            else if (v.id == "chambre")
            {
                bool four = v.chambre.doubles.Count >= F.LiveChambre.Chairs;
                big = l == 2 ? "LE RIDEAU S'OUVRE" : l == 1 ? "LE RIDEAU HÉSITE" : four ? "ILS SONT QUATRE" : "LE RIDEAU RETOMBE";
                small = l == 2 ? "Dehors, il s'est passé vingt-cinq minutes. Ou vingt-cinq ans." : l == 1 ? "Vous passez dessous, en rampant." : four ? "Vos doubles se lèvent. Ils vous ressemblent beaucoup." : "Derrière, il y avait un autre rideau.";
            }
            else if (v.id == "champ")
            {
                big = l == 2 ? "ELLE EXISTE" : l == 1 ? "PHOTO FLOUE" : "C'ÉTAIT UNE VACHE";
                small = l == 2 ? "Elle marche debout, et elle n'a pas un poil." : l == 1 ? "On voit une forme. Ou un doigt sur l'objectif." : "Le dossier est refermé. Il sentait la vache.";
            }
            else if (v.id == "etables")
            {
                big = l == 2 ? "DE L'AUTRE CÔTÉ" : l == 1 ? "MAUVAISE ADRESSE" : "PORTE FERMÉE";
                small = l == 2 ? "Il y a une étable. Et une soucoupe garée dedans." : l == 1 ? "Vous sortez par une machine à laver. Tout est propre." : "Quelqu'un l'avait fermée de l'autre côté.";
            }
            else if (v.id == "machin")
            {
                big = l == 2 ? "EN BOCAL" : l == 1 ? "IL EN RESTE" : "LUMIÈRES ÉTEINTES";
                small = l == 2 ? "La tempête s'arrête. Dehors, un bonhomme de neige vous fait signe. Personne ne l'a fait." : l == 1 ? "Une copie est en bocal. Les autres reprennent du thé avec vous." : "Aucune copie n'est en bocal. Et quelqu'un respire juste derrière vous.";
            }
            else if (v.id == "seau")
            {
                big = l == 2 ? "LIBRES" : l == 1 ? "À MOITIÉ LIBRES" : "DES PLUMES PARTOUT";
                small = l == 2 ? "La marionnette boude. Elle avait prévu d'autres seaux." : l == 1 ? "La moitié des cadenas a sauté. Les seaux, eux, sont tombés." : "De loin, on dirait des anges.";
            }
            else if (v.id == "passager")
            {
                big = l == 2 ? "DÉCOLLAGE" : l == 1 ? "PRESQUE TOUS À BORD" : "LA NAVETTE EST PARTIE";
                small = l == 2 ? "Salem est à bord. Il a déjà pris votre place." : l == 1 ? "Il en manque toujours un. C'est souvent Salem." : "Dans l'espace, personne ne vous entend miauler.";
            }
            else if (v.id == "cube")
            {
                big = l == 2 ? "VOUS ÊTES SORTIS" : l == 1 ? "PRESQUE DEHORS" : "ON VOUS REMÉLANGE";
                small = l == 2 ? "Dehors, quelqu'un vous tient dans sa main." : l == 1 ? "On vous a tournés du mauvais côté." : "Quelqu'un s'amuse avec vous, et il n'est pas doué.";
            }
            else if (v.id == "bois")
            {
                big = l == 2 ? "C'EST DANS LA BOÎTE" : l == 1 ? "PLUS DE BANDE" : "AU COIN !";
                small = l == 2 ? "Elle s'est vue dans le film. Elle est allée au coin toute seule." : l == 1 ? "On y voit surtout des arbres, et un nez." : "Toute la classe est punie. Et sans rature.";
            }
            else if (v.id == "chaine")
            {
                big = l == 2 ? "FIN DES PROGRAMMES" : l == 1 ? "UNE PAGE DE PUBLICITÉ" : "RENDEZ LA TÉLÉCOMMANDE";
                small = l == 2 ? "Les fantômes ont rendu l'antenne. Les chaises, elles, vous suivent." : l == 1 ? "La moitié des chaînes remarche. Les fantômes gardent les bonnes." : "Les fantômes ont gardé la télé, et presque tous vos meubles.";
            }
            else if (v.id == "tricycle")
            {
                big = l == 2 ? "DEHORS !" : l == 1 ? "JUSQU'AU HALL" : "À TABLE !";
                small = l == 2 ? "Il fait moins trente. La soupe a gelé avant d'avoir passé la porte." : l == 1 ? "La soupe vous a portés le reste du chemin. Elle manque de sel." : "Les jumelles vous ont gardé une place. Dans le bol.";
            }
            else if (v.id == "borgne")
            {
                big = l == 2 ? "LA PORTE EST OUVERTE" : l == 1 ? "PRESQUE !" : "PLOUF !";
                small = l == 2 ? "Le Borgne avait tout prévu, sauf de remplir les coffres." : l == 1 ? "La carte est trempée. On y devine encore une croix." : "L'orgue joue encore, mais en bulles.";
            }
            else if (v.id == "sacre") { big = "VIVE LA REINE DE MAI !"; small = "Sa robe respire toute seule. Et personne n'a parlé de l'ours."; }   // il y a toujours quelqu'un pour la porter
            else if (v.id == "manon")
            {
                big = l == 2 ? "LE TROUPEAU VOUS SUIT" : l == 1 ? "LA TEMPÊTE EST REPORTÉE" : "DE FAUX MOUTONS !";
                small = l == 2 ? "Il ne sait pas où. Il est sûr que c'est prévu." : l == 1 ? "M a changé la date. C'était prévu." : "Le troupeau a un doute. C'est bien la première fois.";
            }
            else
            {
                big = v.garde.hits >= F.LiveGarde.MaxHits ? "TROIS INTRUSIONS" : "SIX HEURES";
                small = l == 2 ? "Personne n'est entré cette nuit." : v.garde.hits >= F.LiveGarde.MaxHits ? "La garde s'arrête là." : v.garde.hits == 1 ? "Une mascotte est entrée cette nuit." : "Deux mascottes sont entrées cette nuit.";
            }
        }

        private void LiveEndSound(F.LiveV v)
        {
            int l = LiveLevel(v);
            if (v.id == "statue" && l == 0) { _liveScareAt = Now; LiveShake(34f); Sfx.Play("mini_cri_pierre", 1f); }
            else if (v.id == "ouija" && l == 0) { LiveShake(16f); Sfx.Play("mini_souffle", 1f); }
            else if (v.id == "cassette") Sfx.Play("mini_decroche", 1f, 0.8f);
            else if (v.id == "radio" && l == 2) Sfx.Play("mini_porte_forte", 1f);
            else if (v.id == "chambre" && l == 2) Sfx.Play("mini_chambre_ouvre", 1f);
            else if (v.id == "champ" && l == 0) Sfx.Play("mini_champ_meuh", 1f);
            else if (v.id == "etables")
            {
                int n = v.etables.hands.Count;
                if (l == 2) { Sfx.Play("mini_etables_clac", 1f, 0.8f, 0.25f); Sfx.Play("mini_etables_vague", 1f, 1f, 0.55f); for (int s = 0; s < n; s++) Sfx.Play("mini_etables_goutte", 0.8f, 0.9f + 0.07f * s, 1.95f + 0.34f * s); }
                else if (l == 1) Sfx.Play("mini_etables_lessive", 0.9f, 1f, 0.2f);
                else { Sfx.Play("mini_etables_iris", 0.95f, 1f, 0.1f); for (int s = 0; s < n; s++) Sfx.Play("mini_etables_bong", 0.95f, 1.08f - 0.09f * s, 1.02f + 0.36f * s); }
            }
            else if (v.id == "machin")
            {
                if (l == 2) Sfx.Play("mini_machin_calme", 0.9f, 1f, 0.3f); else if (l == 1) Sfx.Play("mini_machin_the", 0.8f, 1f, 0.3f);
                else { Sfx.Play("mini_machin_noir", 1f, 1f, 0.15f); Sfx.Play("mini_machin_souffle", 0.9f, 1f, 1.2f); }
            }
            else if (v.id == "seau")
            {
                int wet = 0; foreach (int open in v.seau.open) if (open < v.seau.locks) { Sfx.Play("mini_seau_splaf", 0.9f, 0.92f + 0.06f * wet, 0.65f + 0.22f * wet); wet++; }   // un seau après l'autre
                if (wet > 0) Sfx.Play("mini_seau_plumes", 0.8f, 1f, 1.1f); if (l == 2) Sfx.Play("mini_seau_porte", 0.9f, 1f, 0.5f); if (l > 0) Sfx.Play("mini_seau_boude", 0.6f, 1f, 1.4f);
            }
            else if (v.id == "passager") { Sfx.Play("mini_passager_depart", 1f, 1f, 0.3f); if (v.passager.cat == 4) Sfx.Play("mini_passager_ronron", 0.7f, 1f, 1.7f); }
            else if (v.id == "cube") { Sfx.Play("mini_cube_dehors", 0.9f, 1f, 0.05f); if (l < 2) { Sfx.Play("mini_cube_tour", 0.9f, 1f, 1.5f); Sfx.Play("mini_cube_tour", 0.9f, 1f, 2.3f); } }
            else if (v.id == "bois")
            {
                Sfx.Play("mini_bois_tombe", 0.9f); Sfx.Play("mini_bois_neige", 0.6f, 1f, 0.5f);
                if (l == 2) Sfx.Play("mini_bois_renifle", 0.8f, 1f, 1.1f); else if (l == 1) Sfx.Play("mini_bois_fuit", 0.7f, 1f, 0.8f); else { Sfx.Play("mini_bois_regle", 1f, 1f, 0.95f); Sfx.Play("mini_bois_coin", 0.7f, 1f, 1.1f); }
            }
            else if (v.id == "chaine")
            {
                if (l == 2) { Sfx.Play("mini_chaine_image_5", 0.7f, 1f, 0.1f); Sfx.Play("mini_chaine_eteint", 1f, 1f, 1.1f); for (int i = 0; i < 5; i++) Sfx.Play("mini_chaine_sautille", 0.7f, 0.9f + 0.08f * (i % 3), 2f + 0.436f * i); }
                else if (l == 1) Sfx.Play("mini_chaine_image_2", 0.8f, 1f, 0.2f); else { Sfx.Play("mini_chaine_avale", 1f, 1f, 0.1f); Sfx.Play("mini_chaine_rire", 0.9f, 1f, 2.3f); }
            }
            else if (v.id == "tricycle")
            {
                if (l == 2) { Sfx.Play("mini_tricycle_sortie", 1f, 1f, 0.12f); Sfx.Play("mini_tricycle_vent", 0.8f, 1f, 0.5f); Sfx.Play("mini_tricycle_gele", 0.8f, 1f, 0.9f); }
                else { Sfx.Play("mini_tricycle_flot", 1f); Sfx.Play(l == 1 ? "mini_tricycle_soupe" : "mini_tricycle_couverts", 0.9f, 1f, 0.75f); if (l == 0) Sfx.Play("mini_tricycle_jumelles", 0.9f, 1f, 1f); }
            }
            else if (v.id == "pape" && l != 1) Sfx.Play(l == 2 ? "mini_foule_oh" : "mini_foule_hou", 0.9f);
            Sfx.Play(l == 2 ? "foire_or" : l == 1 ? "foire_medaille" : "foire_rate", 0.8f, 1f, v.id == "manon" ? 3.45f : 0.9f);   // à MAnon, l'enseigne s'arrête d'abord sur W
        }
    }
}
