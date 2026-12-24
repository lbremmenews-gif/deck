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
    /// Les cinq jeux de la Fête foraine du Diable, vus par les yeux du héros : ses paupières s'ouvrent, son museau dépasse en bas, sa coiffe en haut,
    /// ses pattes tiennent la carabine, l'anneau, le maillet, la barre du wagon. Le Poisson voit tout à travers son bocal ; le Hibou tourne la tête ;
    /// la langue du Crapaud part vers le clic.
    /// tir Le Tir aux Yeux · queue La Queue du Diable · tape Tape-Diablotins · train Le Train fantôme · glaces Le Palais des Glaces.
    /// Les quinze autres stands (une fête en tire 4 sur 20) : CombatScreen.FairGames2.cs. Le jeu se choisit d'après l'id de la porte (FairV.ids).
    /// L'état de chaque jeu vit dans des champs : l'écran peut être redessiné en plein jeu (un autre joueur gagne une médaille), le jeu continue.
    /// À la fin, l'écran envoie son score de 0 à 100 (FairScore) ; l'hôte donne la médaille et les dents (Rules/Flow/ArcanaGame.Fair.cs).
    /// </summary>
    public sealed partial class CombatScreen
    {
        private int _fairGame = -1, _fairSerialSeen = -1;   // _fairGame : la porte où je joue (0 à 3, l'ordre de la fête)
        private string _fairId = "";           // le jeu derrière cette porte (FairRules.Ids : tir, queue, …, pince)
        private int _fairKind = -1;            // 0 à 4 : un des cinq premiers jeux (ce fichier) ; -1 : un des quinze autres (CombatScreen.FairGames2.cs)
        private static readonly string[] FairFirstFive = { "tir", "queue", "tape", "train", "glaces" };
        private float _fairT0;                 // le « partez » (après le décompte)
        private bool _fairSent;
        private int _fairPoints;               // ce que le jeu en cours a marqué (son sens dépend du jeu)
        private System.Random _fairRng = new System.Random(1);
        private float _fairMx = 960f, _fairMy = 540f;
        private bool _fairClick;
        private float _fairTongueAt = -10f, _fairTongueX, _fairTongueY;
        private const float FairCountdown = 2.4f;

        /// <summary>Tests : finir le jeu en cours avec ce score ; le score en cours ; une souris tenue par l'essai.</summary>
        public void DebugFairFinish(int score) { if (_fairGame >= 0) FairSend(score); }
        public string DebugFairId => _fairId;
        public int DebugFairPoints => _fairPoints;
        public Vector2? DebugFairMouse;
        public bool DebugFairClickNow;
        public float DebugFairTime => Now - _fairT0;

        private void FairSend(int score)
        {
            if (_fairSent || _fairGame < 0) return;
            _fairSent = true;
            PlayFlow(FK.FairScore, _fairGame, Mathf.Clamp(score, 0, 100));
        }

        /// <summary>La main du joueur dans le repère de la scène (1920 x 1080, y vers le bas), et s'il vient de cliquer.</summary>
        private void FairReadMouse()
        {
            _fairClick = false;
            if (DebugFairMouse.HasValue) { _fairMx = DebugFairMouse.Value.x; _fairMy = DebugFairMouse.Value.y; _fairClick = DebugFairClickNow; DebugFairClickNow = false; _fairHeld = DebugFairHeld ?? false; return; }
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null || _phase == null) return;
            Canvas cv = _phase.GetComponentInParent<Canvas>();
            Camera cam = cv != null && cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_phase, mouse.position.ReadValue(), cam, out Vector2 lp))
            {
                _fairMx = Mathf.Clamp(lp.x - _phase.rect.xMin, 0f, StageW); _fairMy = Mathf.Clamp(_phase.rect.yMax - lp.y, 0f, StageH);
            }
            _fairClick = mouse.leftButton.wasPressedThisFrame;
            _fairHeld = DebugFairHeld ?? mouse.leftButton.isPressed;
        }

        private void DrawFairGame(PlayerView v, F.FlowView f)
        {
            F.FairV a = f.fair;
            if (a.serial != _fairSerialSeen || _fairGame != a.playing)
            {
                _fairSerialSeen = a.serial; _fairGame = a.playing; _fairSent = false; _fairPoints = 0;
                _fairT0 = Now + FairCountdown;
                _fairRng = new System.Random(a.serial * 7919 + v.playerId * 131 + 17);
                FairJuiceReset();
                _fairId = _fairGame >= 0 && _fairGame < a.ids.Length ? a.ids[_fairGame] : (_fairGame >= 0 && _fairGame < 5 ? FairFirstFive[_fairGame] : "tir");
                _fairKind = Array.IndexOf(FairFirstFive, _fairId);
                switch (_fairKind) { case 0: TirInit(); break; case 1: QueueInit(); break; case 2: TapeInit(); break; case 3: TrainInit(); break; case 4: GlaceInit(); break; default: Fair2Init(_fairId); break; }
                Sfx.Play("foire_cloche", 0.8f);
            }
            string hero = FairHero();
            // la scène du jeu : tout ce qui est « le monde » ; le Hibou la penche en tournant la tête
            RectTransform world = UiKit.Rect("Monde du stand", _phase);
            PlaceTL(world, 0, 0, StageW, StageH);
            if (!SceneBack(world, "foire_" + _fairId)) FairBox(world, 0, 0, StageW, StageH, new Color(0.08f, 0.05f, 0.09f, 1f));
            // le premier rappel de chaque image : lire la main
            _mapAnim.Add((now, st) => FairReadMouse());
            switch (_fairKind) { case 0: TirBuild(world, hero); break; case 1: QueueBuild(world, hero); break; case 2: TapeBuild(world, hero); break; case 3: TrainBuild(world, hero); break; case 4: GlaceBuild(world, hero); break; default: Fair2Build(world, hero, _fairId); break; }
            FairJuiceBuild(world);
            FairFirstPerson(world, hero);
            FairHud(a);
        }

        /// <summary>Ce qui fait « je suis dans sa tête » : le museau en bas, la coiffe en haut, le bocal du Poisson, les paupières qui s'ouvrent, la tête qui respire.</summary>
        private void FairFirstPerson(RectTransform world, string hero)
        {
            Image nose = _fairId == "train" || _fairId == "grandhuit" ? null : ToyPiece(_phase, "foire_museau_" + hero, 660, 900, 600, 200, 0.5f, 1f);
            if (nose != null && world != null) nose.transform.SetSiblingIndex(world.GetSiblingIndex() + 1);   // sous les pattes et ce qu'elles tiennent
            Image hat = _fairId == "grandhuit" ? null : ToyPiece(_phase, "foire_coiffe_" + hero, 0, -6, 1920, 220, 0.5f, 0f);   // dans le puits noir du Grand Huit, la coiffe flottait
            Image bowl = hero == "poisson" ? ToyPiece(_phase, "foire_bocal", 0, 0, 1920, 1080) : null;
            // la langue du Crapaud : un trait rose du bas de l'écran jusqu'au clic
            Image tongue = hero == "crapaud" ? FairBox(_phase, 0, 0, 10, 16, new Color(0.91f, 0.52f, 0.48f, 1f), "Langue") : null;
            if (tongue != null) { tongue.rectTransform.pivot = new Vector2(0.5f, 0f); tongue.enabled = false; }
            // les paupières : deux volets de la couleur du héros (le Serpent les ouvre sur les côtés)
            Color lid = hero == "crapaud" ? UiKit.Green : hero == "serpent" ? UiKit.Blue : hero == "poisson" ? UiKit.Red : hero == "hibou" ? UiKit.Hex(0xe2d6b6) : hero == "chien" ? UiKit.Hex(0xe6c59c) : UiKit.Hex(0xd9c2a2);
            bool side = hero == "serpent";
            Image lidA = FairBox(_phase, 0, 0, side ? 960 : 1920, side ? 1080 : 540, lid, "Paupière"), lidB = FairBox(_phase, side ? 960 : 0, side ? 0 : 540, side ? 960 : 1920, side ? 1080 : 540, lid, "Paupière");
            Image edgeA = FairBox(lidA.transform, 0, 0, 10, 10, UiKit.Ink), edgeB = FairBox(lidB.transform, 0, 0, 10, 10, UiKit.Ink);
            RectTransform ea = edgeA.rectTransform, eb = edgeB.rectTransform;
            if (side) { ea.anchorMin = new Vector2(1, 0); ea.anchorMax = new Vector2(1, 1); eb.anchorMin = new Vector2(0, 0); eb.anchorMax = new Vector2(0, 1); ea.sizeDelta = eb.sizeDelta = new Vector2(10, 0); }
            else { ea.anchorMin = new Vector2(0, 0); ea.anchorMax = new Vector2(1, 0); eb.anchorMin = new Vector2(0, 1); eb.anchorMax = new Vector2(1, 1); ea.sizeDelta = eb.sizeDelta = new Vector2(0, 10); }
            ea.anchoredPosition = eb.anchoredPosition = Vector2.zero;
            float t0 = _fairT0, blinkAt = _fairT0 + 6f + (float)_fairRng.NextDouble() * 4f;
            bool owl = hero == "hibou", dog = hero == "chien";
            _mapAnim.Add((now, st) =>
            {
                if (lidA == null || lidB == null) return;
                // l'ouverture des yeux pendant le décompte, puis un clignement de temps en temps
                float open = Mathf.Clamp01((now - (t0 - FairCountdown)) / 0.9f);
                open = 1f - (1f - open) * (1f - open);
                if (now > blinkAt) { float b = (now - blinkAt) / 0.16f; if (b >= 1f) blinkAt = now + 5f + ((now * 7.3f) % 5f); else open = Mathf.Abs(b * 2f - 1f) * 0.55f + 0.45f; }
                if (side) { lidA.rectTransform.anchoredPosition = new Vector2(480f - 980f * open, -540f); lidB.rectTransform.anchoredPosition = new Vector2(1440f + 980f * open, -540f); }
                else { lidA.rectTransform.anchoredPosition = new Vector2(960f, -270f + 560f * open); lidB.rectTransform.anchoredPosition = new Vector2(960f, -810f - 560f * open); }
                // la tête respire ; le Chien halète ; le Hibou penche le monde quand il regarde sur le côté
                float breath = Mathf.Sin(now * (dog ? 7f : 1.7f)) * (dog ? 5f : 4f);
                if (nose != null) nose.rectTransform.anchoredPosition = new Vector2(960f + (_fairMx - 960f) * 0.04f, -(1100f + breath));
                if (hat != null) hat.rectTransform.anchoredPosition = new Vector2(960f - (_fairMx - 960f) * 0.02f, 6f + breath * 0.5f);
                // le Hibou tourne la tête comme un hibou : ses aigrettes et son bec penchent avec la main
                if (owl) { float tilt = -(_fairMx - 960f) / 960f * 7f; if (hat != null) hat.rectTransform.localEulerAngles = new Vector3(0, 0, tilt * 0.5f); if (nose != null) nose.rectTransform.localEulerAngles = new Vector3(0, 0, tilt * 2f); }
                if (bowl != null) bowl.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(now * 0.9f) * 0.8f);
                if (tongue != null)
                {
                    if (_fairClick && now >= t0) { _fairTongueAt = now; _fairTongueX = _fairMx; _fairTongueY = _fairMy; }
                    float u = (now - _fairTongueAt) / 0.22f;
                    tongue.enabled = u >= 0f && u < 1f;
                    if (tongue.enabled)
                    {
                        float k = u < 0.4f ? u / 0.4f : 1f - (u - 0.4f) / 0.6f, dx = _fairTongueX - 960f, dy = 1080f - _fairTongueY;
                        RectTransform tr = tongue.rectTransform;
                        tr.anchoredPosition = new Vector2(960f, -1080f); tr.sizeDelta = new Vector2(16f, Mathf.Sqrt(dx * dx + dy * dy) * k);
                        tr.localEulerAngles = new Vector3(0, 0, -Mathf.Atan2(dx, dy) * Mathf.Rad2Deg);
                    }
                }
            });
        }

        /// <summary>Le bas de l'écran : le nom du stand, le score, le temps ; au milieu, le décompte.</summary>
        private void FairHud(F.FairV a)
        {
            FairBox(_phase, 0, 1010, StageW, 70, new Color(0.04f, 0.02f, 0.05f, 0.93f), "Bande du stand");   // presque opaque : le museau du héros ne se voit pas à travers le titre
            FairTxt(_phase, _fairGame < a.names.Length ? Caps(a.names[_fairGame]) : "", 560, 1022, 800, 44, 28, UiKit.Cream);
            TextMeshProUGUI left = FairTxt(_phase, "", 60, 1020, 460, 48, 32, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
            TextMeshProUGUI right = FairTxt(_phase, "", 1400, 1020, 460, 48, 32, UiKit.Cream, true, TextAlignmentOptions.MidlineRight);
            TextMeshProUGUI count = FairTxt(_phase, "", 660, 380, 600, 220, 190, UiKit.Cream);
            Image ruleBox = FairBox(_phase, 340, 632, 1240, 66, new Color(0.07f, 0.04f, 0.08f, 0.86f), "Bande de la consigne"); ruleBox.raycastTarget = false;   // elle s'écrivait sur les paupières du tir (24 décembre)
            TextMeshProUGUI rule = FairTxt(_phase, _fairGame < a.rules.Length ? a.rules[_fairGame] : "", 360, 620, 1200, 90, 30, UiKit.Cream, false);
            float ruleH = Mathf.Min(120f, rule.GetPreferredValues(rule.text, 1200f, 0f).y + 26f); PlaceTL(ruleBox.rectTransform, 340, 665f - ruleH * 0.5f, 1240, ruleH);
            float t0 = _fairT0; int game = _fairKind; string id = _fairId; int last = -1;
            _mapAnim.Add((now, st) =>
            {
                if (left == null) return;
                float t = now - t0;
                if (t < 0f)
                {
                    int n = Mathf.CeilToInt(-t / (FairCountdown / 3f));
                    count.text = n.ToString(); float u = (-t % (FairCountdown / 3f)) / (FairCountdown / 3f);
                    count.rectTransform.localScale = Vector3.one * (0.8f + 0.4f * u);
                    if (n != last) { last = n; Sfx.Play("foire_tic", 0.7f, 1f + 0.12f * (3 - n)); }
                }
                else { if (count.text.Length > 0) { count.text = ""; Sfx.Play("foire_partez", 0.8f); } rule.alpha = Mathf.Clamp01(1f - t * 0.8f); ruleBox.color = new Color(0.07f, 0.04f, 0.08f, 0.86f * rule.alpha); }
                left.text = game >= 0 ? FairHudLeft(game) : Fair2HudLeft(id); right.text = _fairSent ? "…" : game >= 0 ? FairHudRight(game, Mathf.Max(0f, t)) : Fair2HudRight(id, Mathf.Max(0f, t));
            });
        }

        private string FairHudLeft(int game)
        {
            switch (game)
            {
                case 0: return Mathf.Min(100, _fairPoints) + " pts";
                case 1: return QueueScore() + " pts";
                case 2: return TapeScore() + " pts";
                case 3: return _trainStage == 0 ? "Retiens-les." : _trainRight + " / 3";
                default: return _glaceRights * 20 + " pts";
            }
        }

        private string FairHudRight(int game, float t)
        {
            switch (game)
            {
                case 0: return _tirBullets + (_tirBullets > 1 ? " balles" : " balle");
                case 1: return Mathf.CeilToInt(Mathf.Max(0f, QueueTime - t)) + " s";
                case 2: return Mathf.CeilToInt(Mathf.Max(0f, TapeTime - t)) + " s";
                case 3: return _trainStage == 0 ? Mathf.Clamp(Mathf.FloorToInt((t - TrainLead) / TrainGap) + 1, 1, 5) + " / 5" : "question " + Mathf.Min(3, _trainQ + 1) + " / 3";
                default: return "miroir " + Mathf.Min(5, _glaceRound + 1) + " / 5";
            }
        }

        // ================================================================== 0 · LE TIR AUX YEUX
        private static readonly float[] TirX = { 420f, 780f, 1140f, 1500f }, TirY = { 300f, 490f, 680f };
        private const float TirTime = 32f, TirGoldY = 150f;
        private readonly float[] _tirOpen = new float[12], _tirClose = new float[12], _tirDead = new float[12];
        private int _tirBullets;
        private float _tirNext, _tirGoldAt, _tirShotAt, _tirEndAt;
        private bool _tirGoldHit;

        private void TirInit()
        {
            for (int i = 0; i < 12; i++) { _tirOpen[i] = -1f; _tirClose[i] = -1f; _tirDead[i] = -10f; }
            _tirBullets = 12; _tirNext = 0.3f; _tirGoldAt = 5f; _tirGoldHit = false; _tirShotAt = -10f; _tirEndAt = -1f;
        }

        private float TirGoldX(float t) { float u = (t - _tirGoldAt) / 2.4f; return u < 0f || u > 1f ? -999f : 300f + 1320f * u; }

        private void TirBuild(RectTransform world, string hero)
        {
            var eyes = new Image[12];
            for (int i = 0; i < 12; i++) eyes[i] = ToyPiece(world, "foire_oeil_ferme", TirX[i % 4] - 120, TirY[i / 4] - 75, 240, 150);
            Sprite sOpen = _art != null ? _art.Ui("foire_oeil_ouvert") : null, sShut = _art != null ? _art.Ui("foire_oeil_ferme") : null, sDead = _art != null ? _art.Ui("foire_oeil_creve") : null;
            Image gold = ToyPiece(world, "foire_oeil_or", -400, TirGoldY - 75, 240, 150);
            Image flash = ToyPiece(world, "foire_pif", -400, 0, 130, 130);
            Image sight = ToyPiece(_phase, "foire_viseur", 900, 480, 120, 120);
            Image gun = ToyPiece(_phase, "foire_carabine_" + hero, 650, 380, 620, 760, 0.5f, 1f);
            var bullets = new List<Image>();
            for (int i = 0; i < 12; i++) { Image b = ToyPiece(_phase, "foire_balle", 1560 + i * 26, 936, 24, 46); if (b != null) bullets.Add(b); }
            float t0 = _fairT0;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0;
                if (t >= 0f && !_fairSent)
                {
                    // les paupières s'ouvrent, de plus en plus brièvement
                    if (t >= _tirNext)
                    {
                        var shut = Enumerable.Range(0, 12).Where(i => _tirClose[i] < t && t - _tirDead[i] > 0.7f).ToList();
                        if (shut.Count > 0) { int i = shut[_fairRng.Next(shut.Count)]; _tirOpen[i] = t; _tirClose[i] = t + Mathf.Lerp(1.6f, 1.05f, t / TirTime) + (float)_fairRng.NextDouble() * 0.3f; Sfx.Play("foire_paupiere", 0.35f, 0.9f + (i % 4) * 0.08f); }
                        _tirNext = t + Mathf.Lerp(0.85f, 0.5f, t / TirTime) + (float)_fairRng.NextDouble() * 0.25f;
                    }
                    if (t > _tirGoldAt + 2.4f) { _tirGoldAt = t + 4f + (float)_fairRng.NextDouble() * 3f; _tirGoldHit = false; }
                    if (_fairClick && _tirBullets > 0 && _tirEndAt < 0f)
                    {
                        _tirBullets--; _tirShotAt = now; Sfx.Varied("foire_tir", 0.9f, 0.05f);
                        float gx = TirGoldX(t); bool hit = false;
                        if (!_tirGoldHit && Mathf.Abs(_fairMx - gx) < 80f && Mathf.Abs(_fairMy - TirGoldY) < 56f) { _tirGoldHit = true; _fairPoints += 20; hit = true; FairJackpot(_fairMx, _fairMy, "L'ŒIL D'OR !"); }
                        else
                            for (int i = 0; i < 12; i++)
                            {
                                float dx = (_fairMx - TirX[i % 4]) / 100f, dy = (_fairMy - TirY[i / 4]) / 60f;
                                if (t < _tirClose[i] && t - _tirOpen[i] > 0.08f && dx * dx + dy * dy < 1f) { _tirClose[i] = -1f; _tirDead[i] = t; _fairPoints += 10; hit = true; Sfx.Varied("foire_touche", 0.9f, 0.08f); FairGood(_fairMx, _fairMy, 10, _fjCombo >= 2 ? "SPLOTCH !" : null); break; }
                            }
                        if (!hit) FairBad(_fairMx, _fairMy, "À CÔTÉ");
                        if (flash != null && hit) { flash.rectTransform.anchoredPosition = new Vector2(_fairMx, -_fairMy); }
                        if (_tirBullets == 0) _tirEndAt = t + 0.9f;
                    }
                    if (_tirEndAt < 0f && t > TirTime) _tirEndAt = t;
                    if (_tirEndAt >= 0f && t >= _tirEndAt) FairSend(Mathf.Min(100, _fairPoints));
                }
                for (int i = 0; i < 12; i++)
                {
                    if (eyes[i] == null) continue;
                    bool dead = t - _tirDead[i] < 0.7f, open = t >= 0f && t < _tirClose[i];
                    eyes[i].sprite = dead ? sDead : open ? sOpen : sShut;
                    float pop = open ? Mathf.Clamp01((t - _tirOpen[i]) / 0.1f) : 1f;
                    eyes[i].rectTransform.localScale = new Vector3(1f, dead ? 1f : 0.6f + 0.4f * pop, 1f);
                }
                if (gold != null) { float gx = TirGoldX(t); gold.enabled = gx > -900f && !_tirGoldHit; gold.rectTransform.anchoredPosition = new Vector2(gx, -(TirGoldY + 10f * Mathf.Sin(t * 9f))); }
                if (flash != null) { float u = (now - _tirShotAt) / 0.18f; flash.enabled = u >= 0f && u < 1f && flash.rectTransform.anchoredPosition.x > 0f; flash.rectTransform.localScale = Vector3.one * (0.6f + u); }
                if (sight != null) sight.rectTransform.anchoredPosition = new Vector2(_fairMx, -_fairMy);
                if (gun != null)
                {
                    // la carabine part du bas de l'écran et pointe la mire ; elle recule au coup
                    float recoil = Mathf.Clamp01(1f - (now - _tirShotAt) / 0.2f), bx = 960f + (_fairMx - 960f) * 0.62f, by = 1150f + 46f * recoil + 5f * Mathf.Sin(now * 1.7f);
                    RectTransform g = gun.rectTransform;
                    g.anchoredPosition = new Vector2(bx, -by);
                    g.localEulerAngles = new Vector3(0, 0, -Mathf.Atan2(_fairMx - bx, by - _fairMy) * Mathf.Rad2Deg - 4f * recoil);
                    float reach = Mathf.Clamp((by - _fairMy - 70f) / 740f, 0.6f, 1.25f);
                    g.localScale = new Vector3(1.05f, reach, 1f);
                }
                for (int i = 0; i < bullets.Count; i++) bullets[i].enabled = i < _tirBullets;
            });
        }

        // ================================================================== 1 · LA QUEUE DU DIABLE
        private const float QueueX0 = 220f, QueueX1 = 1640f, QueueY = 560f, QueueTime = 30f, QueueGap = 30f;
        private float _queueProg, _queueBurnAt;
        private int _queueBurns;
        private bool _queueArmed;

        private void QueueInit() { _queueProg = QueueX0; _queueBurnAt = -10f; _queueBurns = 0; _queueArmed = false; }

        private int QueueScore() => Mathf.Clamp(Mathf.RoundToInt(100f * (_queueProg - QueueX0) / (QueueX1 - QueueX0)) - 12 * _queueBurns, 0, 100);

        /// <summary>La hauteur de la queue en x, à l'instant t : elle ondule, de plus en plus fort vers le derrière du Diable.</summary>
        private static float QueueAt(float x, float t)
        {
            float u = Mathf.Clamp01((x - QueueX0) / (QueueX1 - QueueX0)), amp = 36f + 96f * u;
            return QueueY + amp * Mathf.Sin(x * 0.0085f + t * 1.5f) + 24f * Mathf.Sin(x * 0.021f - t * 2.3f) * (0.4f + u);
        }

        private void QueueBuild(RectTransform world, string hero)
        {
            const int N = 72;
            var seg = new Image[N];
            for (int i = N - 1; i >= 0; i--) seg[i] = ToyPiece(world, "foire_segment", 0, 0, 52, 52);
            Image tip = ToyPiece(world, "foire_pointe", 0, 0, 120, 120);
            Image burn = ToyPiece(world, "foire_pif_rouge", -400, 0, 170, 170);
            Image ring = ToyPiece(_phase, "foire_anneau_" + hero, 0, 0, 300, 620, 0.5f, 80f / 620f);
            Color done = new Color(1f, 0.82f, 0.35f, 1f);
            float t0 = _fairT0;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0, tt = Mathf.Max(0f, t);
                float y = QueueAt(_fairMx, tt), d = Mathf.Abs(_fairMy - y);
                if (t >= 0f && !_fairSent)
                {
                    bool onTail = _fairMx >= QueueX0 - 30f && _fairMx <= QueueX1 + 10f, near = _fairMx <= _queueProg + 46f;
                    if (!_queueArmed) { if (onTail && near && d <= QueueGap - 4f && now - _queueBurnAt > 0.5f) { _queueArmed = true; Sfx.Play("foire_anneau", 0.6f); } }
                    else if (!onTail || !near || d > QueueGap)
                    {
                        // l'anneau a touché la queue (ou l'a lâchée) : ça brûle, et on recule un peu
                        _queueArmed = false; _queueBurns++; _queueBurnAt = now; _queueProg = Mathf.Max(QueueX0, _queueProg - 70f); Sfx.Varied("foire_brule", 0.9f, 0.06f); FairBad(_fairMx, _fairMy - 60f, "AÏE ! ÇA BRÛLE");
                        if (burn != null) burn.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(_fairMx, QueueX0, QueueX1), -QueueAt(Mathf.Clamp(_fairMx, QueueX0, QueueX1), tt));
                    }
                    else _queueProg = Mathf.Max(_queueProg, Mathf.Min(_fairMx, QueueX1));
                    if (_queueProg >= QueueX1 - 2f || t > QueueTime) { if (_queueProg >= QueueX1 - 2f) FairJackpot(QueueX1 - 100f, QueueY - 120f, "AU BOUT !"); FairSend(QueueScore()); }
                }
                bool hurt = now - _queueBurnAt < 0.35f;
                for (int i = 0; i < N; i++)
                {
                    if (seg[i] == null) continue;
                    float x = Mathf.Lerp(QueueX0, QueueX1, i / (float)(N - 1)), sy = QueueAt(x, tt) + (hurt ? 9f * Mathf.Sin(now * 60f + i) : 0f);
                    seg[i].rectTransform.anchoredPosition = new Vector2(x, -sy);
                    seg[i].color = x <= _queueProg ? done : Color.white;
                }
                if (tip != null) { tip.rectTransform.anchoredPosition = new Vector2(QueueX0 - 50f, -QueueAt(QueueX0, tt)); tip.rectTransform.localEulerAngles = new Vector3(0, 0, 8f * Mathf.Sin(tt * 3f)); }
                if (burn != null) { float u = (now - _queueBurnAt) / 0.35f; burn.enabled = u >= 0f && u < 1f; burn.rectTransform.localScale = Vector3.one * (0.7f + u * 0.7f); }
                if (ring != null)
                {
                    ring.rectTransform.anchoredPosition = new Vector2(_fairMx + (hurt ? 8f * Mathf.Sin(now * 70f) : 0f), -_fairMy);
                    ring.rectTransform.localEulerAngles = new Vector3(0, 0, -(_fairMx - 960f) / 960f * 14f);
                    ring.color = _queueArmed ? Color.white : new Color(1f, 1f, 1f, t < 0f ? 1f : 0.72f);
                }
            });
        }

        // ================================================================== 2 · TAPE-DIABLOTINS
        private static readonly float[] TapeRowY = { 330f, 560f, 810f }, TapeRowS = { 0.82f, 0.94f, 1.08f };
        private const float TapeTime = 25f;
        private readonly float[] _tapeUp = new float[9], _tapeDur = new float[9], _tapeHit = new float[9];
        private readonly int[] _tapeKind = new int[9];
        private int _tapeHits, _tapeMoles;
        private float _tapeNext, _tapeSwingAt;

        private void TapeInit() { for (int i = 0; i < 9; i++) { _tapeUp[i] = -10f; _tapeDur[i] = 0f; _tapeHit[i] = -10f; _tapeKind[i] = 0; } _tapeHits = 0; _tapeMoles = 0; _tapeNext = 0.2f; _tapeSwingAt = -10f; }

        private int TapeScore() => Mathf.Clamp(_tapeHits * 4 - _tapeMoles * 10, 0, 100);
        private static float TapeHoleX(int i) => 960f + (i % 3 - 1) * 400f * TapeRowS[i / 3];

        /// <summary>De combien la bête du trou i dépasse (0 à 1), à l'instant t.</summary>
        private float TapeRise(int i, float t)
        {
            float u = t - _tapeUp[i];
            if (u < 0f || u > _tapeDur[i]) return 0f;
            if (_tapeHit[i] >= _tapeUp[i]) return Mathf.Clamp01(1f - (t - _tapeHit[i]) / 0.25f) * Mathf.Clamp01((_tapeHit[i] - _tapeUp[i]) / 0.12f);
            return Mathf.Min(Mathf.Clamp01(u / 0.12f), Mathf.Clamp01((_tapeDur[i] - u) / 0.12f));
        }

        private void TapeBuild(RectTransform world, string hero)
        {
            var beast = new Image[9];
            Sprite imp = _art != null ? _art.Ui("foire_diablotin") : null, impKo = _art != null ? _art.Ui("foire_diablotin_ko") : null, mole = _art != null ? _art.Ui("foire_taupe") : null, moleKo = _art != null ? _art.Ui("foire_taupe_ko") : null;
            for (int i = 0; i < 9; i++)
            {
                float s = TapeRowS[i / 3], hx = TapeHoleX(i), hy = TapeRowY[i / 3];
                RectTransform mask = UiKit.Rect("Trou " + i, world);
                PlaceTL(mask, hx - 130 * s, hy - 260 * s, 260 * s, 268 * s);
                mask.gameObject.AddComponent<RectMask2D>();
                beast[i] = ToyPiece(mask, "foire_diablotin", 30 * s, 270 * s, 200 * s, 230 * s, 0.5f, 0f);
                ToyPiece(world, "foire_trou_devant", hx - 170 * s, hy - 10 * s, 340 * s, 90 * s);
            }
            Image star = ToyPiece(world, "foire_pif", -400, 0, 190, 190);
            Image mallet = ToyPiece(_phase, "foire_maillet_" + hero, 0, 0, 598, 728, 330f / 460f, 430f / 560f);
            float t0 = _fairT0, starAt = -10f;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0;
                if (t >= 0f && !_fairSent)
                {
                    if (t >= _tapeNext && t < TapeTime - 0.4f)
                    {
                        var free = Enumerable.Range(0, 9).Where(i => t - _tapeUp[i] > _tapeDur[i] + 0.25f).ToList();
                        if (free.Count > 0)
                        {
                            int i = free[_fairRng.Next(free.Count)];
                            _tapeUp[i] = t; _tapeDur[i] = Mathf.Lerp(1.05f, 0.62f, t / TapeTime); _tapeKind[i] = _fairRng.Next(100) < 15 ? 1 : 0; _tapeHit[i] = -10f;
                            Sfx.Play(_tapeKind[i] == 1 ? "foire_taupe_sort" : "foire_sort", 0.4f, 0.9f + (i % 3) * 0.1f);
                        }
                        _tapeNext = t + Mathf.Lerp(0.62f, 0.34f, t / TapeTime);
                    }
                    if (_fairClick)
                    {
                        _tapeSwingAt = now; bool hit = false;
                        for (int i = 8; i >= 0 && !hit; i--)
                        {
                            float s = TapeRowS[i / 3], hx = TapeHoleX(i), hy = TapeRowY[i / 3];
                            if (_tapeHit[i] >= _tapeUp[i] || TapeRise(i, t) < 0.35f) continue;
                            if (Mathf.Abs(_fairMx - hx) > 120f * s || _fairMy < hy - 230f * s || _fairMy > hy + 30f * s) continue;
                            hit = true; _tapeHit[i] = t; starAt = now;
                            if (_tapeKind[i] == 1) { _tapeMoles++; Sfx.Play("foire_taupe", 0.9f); FairBad(hx, hy - 200f * s, "PAS LA TAUPE !"); } else { _tapeHits++; Sfx.Varied("foire_tape", 0.9f, 0.1f); FairGood(hx, hy - 200f * s, 4, _fjCombo >= 4 ? "BONK !" : null); }
                            if (star != null) { star.rectTransform.anchoredPosition = new Vector2(hx, -(hy - 150f * s)); star.color = _tapeKind[i] == 1 ? new Color(1f, 0.45f, 0.4f, 1f) : Color.white; }
                        }
                        if (!hit) Sfx.Varied("foire_bois", 0.6f, 0.08f);
                    }
                    if (t > TapeTime) FairSend(TapeScore());
                }
                for (int i = 0; i < 9; i++)
                {
                    if (beast[i] == null) continue;
                    float s = TapeRowS[i / 3], rise = t < 0f ? 0f : TapeRise(i, t); bool ko = _tapeHit[i] >= _tapeUp[i];
                    beast[i].sprite = _tapeKind[i] == 1 ? (ko ? moleKo : mole) : (ko ? impKo : imp);
                    beast[i].rectTransform.anchoredPosition = new Vector2(130f * s, -(270f * s - 232f * s * rise));
                }
                if (star != null) { float u = (now - starAt) / 0.22f; star.enabled = u >= 0f && u < 1f; star.rectTransform.localScale = Vector3.one * (0.6f + u * 0.8f); }
                if (mallet != null)
                {
                    // le maillet suit la main ; au clic il s'abat (il tourne autour de la patte)
                    float u = (now - _tapeSwingAt) / 0.2f, swing = u >= 0f && u < 1f ? (u < 0.35f ? u / 0.35f : 1f - (u - 0.35f) / 0.65f) : 0f;
                    RectTransform m = mallet.rectTransform;
                    m.anchoredPosition = new Vector2(_fairMx + 234f, -(_fairMy + 390f));
                    m.localEulerAngles = new Vector3(0, 0, -26f * (1f - swing));
                }
            });
        }

        // ================================================================== 3 · LE TRAIN FANTÔME
        private const float TrainLead = 1.6f, TrainGap = 2.3f;
        private static readonly string[] TrainNames = { "au fez", "à l'auréole", "cornu", "couronné", "au chapeau d'alu", "à hélice", "aux lunettes noires", "à queue de lézard" };
        private readonly int[] _trainSeq = new int[5], _trainSide = new int[5];
        private readonly int[][] _trainOpt = { new int[4], new int[4], new int[4] };
        private readonly int[] _trainAns = new int[3];
        private int _trainStage, _trainQ, _trainRight, _trainAsk, _trainLastOk = -1;

        /// <summary>Tests : le spectre à cliquer pour répondre juste à la question en cours, et le centre de la carte du choix k.</summary>
        public int DebugTrainGood => _trainStage == 1 && _trainQ < 3 ? Array.IndexOf(_trainOpt[_trainQ], _trainAns[_trainQ]) : -1;
        public Vector2 DebugTrainCard(int k) => new Vector2(390f + k * 380f, 560f);

        private void TrainInit()
        {
            var all = Enumerable.Range(0, 8).OrderBy(_ => _fairRng.Next()).ToList();
            for (int i = 0; i < 5; i++) { _trainSeq[i] = all[i]; _trainSide[i] = _fairRng.Next(2) == 0 ? -1 : 1; }
            var absent = all.Skip(5).ToList();
            _trainStage = 0; _trainQ = 0; _trainRight = 0; _trainLastOk = -1;
            // 1 : qui est passé le premier ? 2 : qui n'était pas là ? 3 : qui venait juste après X ?
            _trainAns[0] = _trainSeq[0]; FairShuffle(_trainOpt[0], new[] { _trainSeq[0], _trainSeq[1], _trainSeq[3], _trainSeq[4] });
            _trainAns[1] = absent[0]; FairShuffle(_trainOpt[1], new[] { absent[0], _trainSeq[1], _trainSeq[2], _trainSeq[4] });
            _trainAsk = 1 + _fairRng.Next(3); _trainAns[2] = _trainSeq[_trainAsk + 1];
            var others = Enumerable.Range(0, 5).Where(k => k != _trainAsk && k != _trainAsk + 1).Select(k => _trainSeq[k]).Take(2).ToList();
            FairShuffle(_trainOpt[2], new[] { _trainAns[2], others[0], others[1], absent[1] });
        }

        private void FairShuffle(int[] into, int[] from)
        {
            var l = from.OrderBy(_ => _fairRng.Next()).ToList();
            for (int i = 0; i < into.Length; i++) into[i] = l[i];
        }

        private void TrainAnswer(int kind)
        {
            if (_trainStage != 1 || _trainQ > 2 || _fairSent) return;
            bool ok = kind == _trainAns[_trainQ];
            _trainLastOk = ok ? 1 : 0; if (ok) _trainRight++;
            Sfx.Play(ok ? "foire_juste" : "foire_faux", 0.9f);
            if (ok) FairGood(960f, 420f, 33, "BIEN VU !"); else FairBad(960f, 420f, "NON. C'ÉTAIT L'AUTRE.");
            _trainQ++;
            if (_trainQ > 2) FairSend(_trainRight == 3 ? 100 : _trainRight * 33);
            Redraw();
        }

        private void TrainBuild(RectTransform world, string hero)
        {
            float t0 = _fairT0;
            if (_trainStage == 1)
            {
                // l'interrogatoire : la question, quatre draps
                FairBox(world, 0, 0, StageW, StageH, new Color(0.02f, 0.01f, 0.03f, 0.72f));
                int q = Mathf.Min(2, _trainQ);
                string ask = q == 0 ? "Qui est passé le premier ?" : q == 1 ? "Qui n'était PAS dans le train ?" : "Qui venait juste après le spectre " + TrainNames[_trainSeq[_trainAsk]] + " ?";
                if (_trainQ > 2) ask = "Le Diable compte tes réponses…";
                FairTxt(world, ask, 260, 150, 1400, 70, 46, UiKit.Cream);
                if (_trainLastOk >= 0) FairTxt(world, _trainLastOk == 1 ? "Juste." : "Raté.", 760, 228, 400, 44, 30, _trainLastOk == 1 ? UiKit.Ochre : UiKit.Red);
                for (int k = 0; k < 4 && _trainQ <= 2; k++)
                {
                    int kind = _trainOpt[q][k]; float cx = 390f + k * 380f;
                    Image card = FairBox(world, cx - 160, 290, 320, 470, new Color(0.13f, 0.08f, 0.15f, 1f), "Choix " + k);
                    MakeClickable(card, () => TrainAnswer(kind));
                    HoverLift.Add(card, card.rectTransform, new Vector2(0f, 14f));
                    ToyPiece(card.transform, "foire_spectre_" + kind, 10, 62, 300, 383);
                    TextMeshProUGUI nm = FairTxt(card.transform, TrainNames[kind], 10, 12, 300, 44, 24, UiKit.Cream, false); // en haut : en bas, le wagon passait dessus (24 décembre)
                    nm.raycastTarget = false;
                }
            }
            else
            {
                var arches = new Image[4];
                for (int i = 0; i < 4; i++) arches[i] = ToyPiece(world, "foire_arche", 260, -30, 1400, 1000, 0.5f, 0.5f);
                var ghosts = new Image[5];
                for (int i = 0; i < 5; i++) { ghosts[i] = ToyPiece(world, "foire_spectre_" + _trainSeq[i], 780, 240, 360, 460); if (ghosts[i] != null) ghosts[i].enabled = false; }
                var said = new bool[5];
                _mapAnim.Add((now, st) =>
                {
                    if (world == null) return;
                    float t = now - t0;
                    for (int i = 0; i < 4; i++)
                    {
                        if (arches[i] == null) continue;
                        float u = ((Mathf.Max(0f, t) * 0.55f + i * 0.25f) % 1f), s = 0.16f * Mathf.Pow(11f, u);
                        arches[i].rectTransform.anchoredPosition = new Vector2(960f, -(470f + 30f * s));
                        arches[i].rectTransform.localScale = Vector3.one * s;
                        arches[i].color = new Color(1f, 1f, 1f, Mathf.Clamp01(u * 5f) * Mathf.Clamp01((1f - u) * 6f));
                        arches[i].transform.SetSiblingIndex(1 + Mathf.FloorToInt(u * 3.99f));
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        if (ghosts[i] == null) continue;
                        float u = (t - TrainLead - i * TrainGap) / (TrainGap * 0.92f);
                        ghosts[i].enabled = u > 0f && u < 1f;
                        if (!ghosts[i].enabled) continue;
                        if (!said[i]) { said[i] = true; Sfx.Play("foire_bouh", 0.7f, 0.85f + 0.07f * _trainSeq[i]); }
                        float e = u * u, s = 0.12f + 1.5f * e;
                        ghosts[i].rectTransform.anchoredPosition = new Vector2(960f + _trainSide[i] * (30f + 760f * e), -(470f + 40f * e + 14f * Mathf.Sin(t * 5f + i)));
                        ghosts[i].rectTransform.localScale = Vector3.one * s;
                        ghosts[i].color = new Color(1f, 1f, 1f, Mathf.Clamp01(u * 6f));
                        ghosts[i].transform.SetAsLastSibling();
                    }
                    if (t > TrainLead + 5 * TrainGap + 0.4f && _trainStage == 0) { _trainStage = 1; Sfx.Play("foire_cloche", 0.8f); Redraw(); }
                });
            }
            // le wagonnet, et mes pattes sur la barre : il tangue tant que ça roule
            Image cart = ToyPiece(_phase, "foire_wagon_" + hero, 0, 620, 1920, 460, 0.5f, 1f);
            bool ride = _trainStage == 0;
            _mapAnim.Add((now, st) =>
            {
                if (cart == null) return;
                float k = ride && now >= t0 ? 1f : 0.15f;
                cart.rectTransform.anchoredPosition = new Vector2(960f + 5f * k * Mathf.Sin(now * 13f), -(1080f + 14f - 9f * k * Mathf.Abs(Mathf.Sin(now * 8.5f))));
                cart.rectTransform.localEulerAngles = new Vector3(0, 0, 1.2f * k * Mathf.Sin(now * 3.1f));
            });
        }

        // ================================================================== 4 · LE PALAIS DES GLACES
        private const float GlaceRoundTime = 9f;
        private int _glaceRound, _glaceImp, _glaceRights, _glaceCrack = -1;
        private float _glaceT0, _glaceCrackAt = -10f;
        private bool _glaceCrackOk;
        private readonly List<Vector3> _glaceTrail = new List<Vector3>();   // (ox, oy, instant) : où j'étais, pour le reflet en retard

        /// <summary>Tests : le miroir de l'imposteur, et le centre du miroir i.</summary>
        public int DebugGlaceImpostor => _glaceImp;
        public Vector2 DebugGlaceMirror(int i) => new Vector2(260f + i * 350f, 490f);

        private void GlaceInit() { _glaceRound = 0; _glaceRights = 0; _glaceCrack = -1; _glaceCrackAt = -10f; _glaceImp = _fairRng.Next(5); _glaceT0 = _fairT0; _glaceTrail.Clear(); }

        private void GlacePick(int i)
        {
            if (_fairSent || _glaceRound > 4 || Now < _fairT0 || Now - _glaceCrackAt < 0.7f) return;
            bool ok = i == _glaceImp;
            if (ok) _glaceRights++;
            _glaceCrack = i < 0 ? _glaceImp : i; _glaceCrackOk = ok; _glaceCrackAt = Now;
            Sfx.Play(ok ? "foire_miroir" : "foire_faux", 0.9f);
            if (ok) FairGood(_fairMx, _fairMy - 80f, 20, "CRAAAC !"); else FairBad(_fairMx, _fairMy - 80f, i < 0 ? "TROP LENT" : "C'ÉTAIT TOI !");
            _glaceRound++; _glaceImp = _fairRng.Next(5); _glaceT0 = Now + 0.7f;
            if (_glaceRound > 4) FairSend(_glaceRights * 20);
            Redraw();
        }

        private Vector2 GlacePast(float now, float lag)
        {
            for (int i = _glaceTrail.Count - 1; i >= 0; i--) if (_glaceTrail[i].z <= now - lag) return new Vector2(_glaceTrail[i].x, _glaceTrail[i].y);
            return _glaceTrail.Count > 0 ? new Vector2(_glaceTrail[0].x, _glaceTrail[0].y) : Vector2.zero;
        }

        private void GlaceBuild(RectTransform world, string hero)
        {
            var refl = new Image[5]; Image red = null;
            int imp = _glaceImp, round = Mathf.Min(4, _glaceRound);
            for (int i = 0; i < 5; i++)
            {
                float mx = 110f + i * 350f; int idx = i;
                RectTransform glass = UiKit.Rect("Miroir " + i, world);
                PlaceTL(glass, mx, 230, 300, 520);
                glass.gameObject.AddComponent<RectMask2D>();
                Image hit = FairBox(glass, 0, 0, 300, 520, UiKit.Hex(0xb9d2d6), "Verre");
                MakeClickable(hit, () => GlacePick(idx));
                refl[i] = ToyPiece(glass, "foire_reflet_" + hero, -45, -50, 390, 676);
                if (refl[i] != null) refl[i].raycastTarget = false;
                if (i == imp && round == 4) { red = ToyPiece(glass, "foire_reflet_" + hero + "_rouge", -45, -50, 390, 676); if (red != null) red.enabled = false; }
                if (i == _glaceCrack && Now - _glaceCrackAt < 0.7f) { Image cr = ToyPiece(glass, "foire_fissure", 0, 0, 300, 520); if (cr != null) cr.color = _glaceCrackOk ? Color.white : new Color(1f, 0.5f, 0.45f, 1f); }
                ToyPiece(world, "foire_cadre", mx - 30, 140, 360, 640);
            }
            Image paw = ToyPiece(_phase, "foire_patte_" + hero, 800, 700, 320, 420, 0.5f, 90f / 420f);
            TextMeshProUGUI ask = FairTxt(_phase, "Bouge. Lequel n'est pas toi ?", 460, 842, 1000, 50, 32, UiKit.Cream);
            float t0 = _fairT0; int crack = _glaceCrack; float crackAt = _glaceCrackAt;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float ox = Mathf.Clamp((_fairMx - 960f) / 960f, -1f, 1f) * 44f, oy = Mathf.Clamp((_fairMy - 540f) / 540f, -1f, 1f) * 30f;
                _glaceTrail.Add(new Vector3(ox, oy, now));
                while (_glaceTrail.Count > 2 && _glaceTrail[1].z < now - 1.2f) _glaceTrail.RemoveAt(0);
                // l'imposteur triche à sa façon, de plus en plus finement : à l'envers, en retard, sans lever la tête…
                Vector2 fake;
                switch (round)
                {
                    case 0: fake = new Vector2(-ox, oy); break;
                    case 1: fake = GlacePast(now, 0.5f); break;
                    case 2: fake = new Vector2(ox, 0f); break;
                    case 3: fake = GlacePast(now, 0.26f); break;
                    default: fake = GlacePast(now, 0.14f); break;
                }
                for (int i = 0; i < 5; i++)
                {
                    if (refl[i] == null) continue;
                    Vector2 o = i == imp ? fake : new Vector2(ox, oy);
                    // un miroir renvoie la main : le reflet va du même côté de l'écran que moi
                    refl[i].rectTransform.anchoredPosition = new Vector2(150f + o.x, -(288f + o.y));
                    if (i == imp && red != null) { red.rectTransform.anchoredPosition = refl[i].rectTransform.anchoredPosition; red.enabled = (now % 2.6f) < 0.14f; }
                }
                if (paw != null) paw.rectTransform.anchoredPosition = new Vector2(_fairMx * 0.85f + 144f, -(900f + (_fairMy - 540f) * 0.2f));
                if (crack >= 0 && now - crackAt >= 0.7f && now - crackAt < 0.8f && _glaceCrack == crack) { _glaceCrack = -1; Redraw(); return; }
                if (!_fairSent && now >= t0 && _glaceRound <= 4 && now - _glaceT0 > GlaceRoundTime) GlacePick(-1);
                if (ask != null) ask.alpha = now < t0 ? 0f : 1f;
            });
        }
    }
}
