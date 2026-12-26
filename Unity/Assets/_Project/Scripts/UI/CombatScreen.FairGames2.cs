using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Les quinze autres stands de la Fête foraine du Diable (demande de Loïc du 20 déc. : « une vingtaine, et à chaque fois 4 tirés au sort »).
    /// Même règle que les cinq premiers (CombatScreen.FairGames.cs) : on est dans la tête du héros (paupières, museau, coiffe, bocal, langue),
    /// ses pattes tiennent la canne, la balle, le cerceau, le plateau ; le jeu rend un score de 0 à 100 (FairSend).
    /// peche · chamboule · bonneteau · roue · marteau · ascenseur · bougies · escargots · ballons · plateau · grandhuit · cartes · erreurs · cornes · pince.
    /// Places : les constantes en capitales de Docs/maquette-vfx/foire2.js (décors foire_&lt;id&gt;, pièces foire_*). L'état de chaque jeu vit dans des champs :
    /// l'écran peut être redessiné en plein jeu, le jeu continue.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private bool _fairHeld;                // le bouton de la souris est tenu (Le Lancer de Cornes)
        public bool? DebugFairHeld;

        private Sprite FSp(string n) => _art != null ? _art.Ui(n) : null;
        private static void FPos(Image im, float x, float y) { if (im != null) im.rectTransform.anchoredPosition = new Vector2(x, -y); }
        private static void FRot(Image im, float cwDeg) { if (im != null) im.rectTransform.localEulerAngles = new Vector3(0, 0, -cwDeg); }
        private static void FScale(Image im, float sx, float sy) { if (im != null) im.rectTransform.localScale = new Vector3(sx, sy, 1f); }
        private float FRand => (float)_fairRng.NextDouble();
        private static float PingPong01(float x) { x = Mathf.Repeat(x, 2f); return x < 1f ? x : 2f - x; }

        /// <summary>Un trait (fil, câble, aiguille) : une boîte dont le pied est en (x0, y0) et qui pointe vers (x1, y1).</summary>
        private Image FairRod(Transform parent, Color c, float w, string name = "Fil")
        {
            Image im = FairBox(parent, 0, 0, w, 10, c, name);
            im.rectTransform.pivot = new Vector2(0.5f, 0f);
            return im;
        }
        private static void FRodSet(Image im, float x0, float y0, float x1, float y1)
        {
            if (im == null) return;
            float dx = x1 - x0, dy = y0 - y1;
            RectTransform rt = im.rectTransform;
            rt.anchoredPosition = new Vector2(x0, -y0); rt.sizeDelta = new Vector2(rt.sizeDelta.x, Mathf.Sqrt(dx * dx + dy * dy));
            rt.localEulerAngles = new Vector3(0, 0, -Mathf.Atan2(dx, dy) * Mathf.Rad2Deg);
        }
        /// <summary>La patte du héros, le bout en haut : elle montre la main (ou tient ce que le jeu lui donne).</summary>
        private Image FairPaw(string hero) => ToyPiece(_phase, "foire_patte_" + hero, 800, 700, 320, 420, 0.5f, 90f / 420f);

        private void Fair2Init(string id)
        {
            switch (id)
            {
                case "peche": PecheInit(); break;
                case "chamboule": ChambInit(); break;
                case "bonneteau": BonnInit(); break;
                case "roue": RoueInit(); break;
                case "marteau": MartInit(); break;
                case "ascenseur": AscInit(); break;
                case "bougies": BougInit(); break;
                case "escargots": EscInit(); break;
                case "ballons": BalInit(); break;
                case "plateau": PlatInit(); break;
                case "grandhuit": HuitInit(); break;
                case "cartes": CartInit(); break;
                case "erreurs": ErrInit(); break;
                case "cornes": CornInit(); break;
                default: PinceInit(); break;
            }
        }

        private void Fair2Build(RectTransform world, string hero, string id)
        {
            switch (id)
            {
                case "peche": PecheBuild(world, hero); break;
                case "chamboule": ChambBuild(world, hero); break;
                case "bonneteau": BonnBuild(world, hero); break;
                case "roue": RoueBuild(world, hero); break;
                case "marteau": MartBuild(world, hero); break;
                case "ascenseur": AscBuild(world, hero); break;
                case "bougies": BougBuild(world, hero); break;
                case "escargots": EscBuild(world, hero); break;
                case "ballons": BalBuild(world, hero); break;
                case "plateau": PlatBuild(world, hero); break;
                case "grandhuit": HuitBuild(world, hero); break;
                case "cartes": CartBuild(world, hero); break;
                case "erreurs": ErrBuild(world, hero); break;
                case "cornes": CornBuild(world, hero); break;
                default: PinceBuild(world, hero); break;
            }
        }

        private string Fair2HudLeft(string id)
        {
            switch (id)
            {
                case "chamboule": return ChambScore() + " pts";
                case "bonneteau": return _bnRight * 20 + " pts";
                case "marteau": return MartScore() + " pts";
                case "ascenseur": return AscScore() + " pts";
                case "bougies": return BougScore() + " pts";
                case "escargots": return Mathf.RoundToInt(_esP * 100f) + " %";
                case "plateau": return _ptGlasses * 20 + " pts";
                case "grandhuit": return HuitScore() + " pts";
                case "cartes": return CartScore() + " pts";
                case "erreurs": return _erFound + " / 7";
                default: return Mathf.Clamp(_fairPoints, 0, 100) + " pts";
            }
        }

        private string Fair2HudRight(string id, float t)
        {
            string secs(float total) => Mathf.CeilToInt(Mathf.Max(0f, total - t)) + " s";
            switch (id)
            {
                case "peche": return secs(PecheTime);
                case "chamboule": return _chBalls + (_chBalls > 1 ? " balles" : " balle");
                case "bonneteau": return "manche " + Mathf.Min(5, _bnRound + 1) + " / 5";
                case "roue": return "tour " + Mathf.Min(5, _rwSpin + 1) + " / 5";
                case "marteau": return "coup " + Mathf.Min(MartSwings, _mtSwing + 1) + " / " + MartSwings;
                case "ascenseur": return _asState == 1 ? "à toi" : "étages : " + (3 + _asRound);
                case "bougies": return secs(BougTime);
                case "escargots": return secs(EscTime);
                case "ballons": return _blDarts + (_blDarts > 1 ? " fléchettes" : " fléchette");
                case "plateau": return secs(PlatTime);
                case "grandhuit": return secs(HuitTime);
                case "cartes": return secs(CartTime);
                case "erreurs": return secs(ErrTime);
                case "cornes": return _cnRings + (_cnRings > 1 ? " cerceaux" : " cerceau");
                default: return _pzTries + (_pzTries > 1 ? " essais" : " essai");
            }
        }

        // ================================================================== LA PÊCHE AUX ÂMES (la baignoire de la suite)
        private const float PecheCx = 960f, PecheCy = 760f, PecheRx = 700f, PecheRy = 210f, PecheTime = 30f;
        private readonly float[] _pcPh = new float[6], _pcW = new float[6], _pcR = new float[6], _pcBack = new float[6], _pcBite = new float[6], _pcBx = new float[6], _pcBy = new float[6];
        private readonly bool[] _pcGold = new bool[6];
        private float _pcHandAt, _pcHandX, _pcHandY, _pcStun, _pcCatchAt = -10f, _pcSplashAt = -10f;

        private void PecheInit()
        {
            for (int i = 0; i < 6; i++) PecheNew(i, -1f + FRand * 1.5f);
            _pcHandAt = 5f; _pcHandX = 960f; _pcHandY = 760f; _pcStun = -10f; _pcCatchAt = -10f; _pcSplashAt = -10f;
        }
        private void PecheNew(int i, float back)
        {
            _pcPh[i] = FRand * Mathf.PI * 2f; _pcW[i] = (0.35f + FRand * 0.4f) * (FRand < 0.5f ? -1f : 1f); _pcR[i] = 0.35f + FRand * 0.55f;
            _pcBack[i] = back; _pcBite[i] = -10f; _pcGold[i] = FRand < 0.16f;
        }
        private Vector2 PecheSoul(int i, float t)
        {
            if (_pcBite[i] > -5f) return new Vector2(_pcBx[i], _pcBy[i]);
            float a = _pcPh[i] + _pcW[i] * t;
            return new Vector2(PecheCx + Mathf.Cos(a) * (PecheRx - 110f) * _pcR[i] + 60f * Mathf.Sin(t * 0.7f + i), PecheCy + Mathf.Sin(a) * (PecheRy - 50f) * _pcR[i]);
        }

        private void PecheBuild(RectTransform world, string hero)
        {
            var souls = new Image[6];
            Sprite sWhite = FSp("foire_ame"), sGold = FSp("foire_ame_or");
            for (int i = 0; i < 6; i++) souls[i] = ToyPiece(world, "foire_ame", 0, 0, 140, 110);
            Image hand = ToyPiece(world, "foire_main_eau", 0, 0, 200, 260, 0.5f, 1f);
            Image splash = ToyPiece(world, "foire_pif", -400, 0, 150, 150);
            Image line = FairRod(world, new Color(0.11f, 0.1f, 0.14f, 0.9f), 3f, "Ligne");
            Image hook = ToyPiece(world, "foire_hamecon", 0, 0, 60, 90, 0.5f, 0.05f);
            Image rod = ToyPiece(_phase, "foire_canne", 0, 0, 120, 760, 40f / 120f, 600f / 760f);
            Image paw = FairPaw(hero);
            float t0 = _fairT0;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0, tt = Mathf.Max(0f, t);
                // l'hameçon reste dans l'eau : la main le promène
                float nx = (_fairMx - PecheCx) / (PecheRx - 50f), ny = (_fairMy - PecheCy) / (PecheRy - 36f), nd = Mathf.Sqrt(nx * nx + ny * ny);
                if (nd > 1f) { nx /= nd; ny /= nd; }
                float hx = PecheCx + nx * (PecheRx - 50f), hy = PecheCy + ny * (PecheRy - 36f);
                bool stunned = now < _pcStun;
                bool biting = false;
                if (t >= 0f && !_fairSent)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        if (tt < _pcBack[i]) continue;
                        if (_pcBite[i] > -5f) { if (tt - _pcBite[i] > 0.75f) { _pcBite[i] = -10f; _pcBack[i] = tt + 0.9f; } else biting = true; continue; }
                        Vector2 p = PecheSoul(i, tt);
                        if (!stunned && (p - new Vector2(hx, hy)).sqrMagnitude < 75f * 75f && !biting) { _pcBite[i] = tt; _pcBx[i] = p.x; _pcBy[i] = p.y; biting = true; Sfx.Play("foire_paupiere", 0.5f, 1.3f); }
                    }
                    bool handUp = tt >= _pcHandAt && tt < _pcHandAt + 1.6f;
                    if (tt >= _pcHandAt + 1.6f) { _pcHandAt = tt + 3.5f + FRand * 2.5f; _pcHandX = PecheCx + (FRand * 2f - 1f) * 480f; _pcHandY = PecheCy + (FRand * 2f - 1f) * 110f; }
                    if (_fairClick && !stunned)
                    {
                        if (handUp && Mathf.Abs(hx - _pcHandX) < 110f && Mathf.Abs(hy - (_pcHandY - 60f)) < 140f)
                        {
                            _fairPoints -= 15; _pcStun = now + 1f; Sfx.Play("foire_faux", 0.8f); Sfx.Play("foire_plouf", 0.8f); FairBad(hx, hy - 120f, "LA MAIN ! −15");
                        }
                        else
                        {
                            int got = -1;
                            for (int i = 0; i < 6; i++) if (_pcBite[i] > -5f) { got = i; break; }
                            if (got >= 0) { _fairPoints += _pcGold[got] ? 25 : 10; _pcCatchAt = now; if (_pcGold[got]) { FairGood(hx, hy - 120f, 25); FairJackpot(hx, hy - 200f, "ÂME EN OR !"); } else FairGood(hx, hy - 120f, 10, _fjCombo >= 2 ? "FERRÉE !" : null); PecheNew(got, tt + 1.4f); }
                            else { Sfx.Varied("foire_plouf", 0.4f, 0.1f); FairPop(hx, hy - 100f, "plouf", new Color(0.75f, 0.85f, 0.8f, 1f)); }
                            _pcSplashAt = now; FPos(splash, hx, hy);
                        }
                    }
                    if (t > PecheTime) FairSend(Mathf.Clamp(_fairPoints, 0, 100));
                }
                for (int i = 0; i < 6; i++)
                {
                    if (souls[i] == null) continue;
                    bool on = tt >= _pcBack[i];
                    souls[i].enabled = on;
                    if (!on) continue;
                    souls[i].sprite = _pcGold[i] ? sGold : sWhite;
                    Vector2 p = PecheSoul(i, tt);
                    float shake = _pcBite[i] > -5f ? 6f * Mathf.Sin(now * 50f) : 0f;
                    FPos(souls[i], p.x + shake, p.y + 4f * Mathf.Sin(now * 3f + i));
                    // une âme nage dans le sens où elle va : on la retourne
                    float dir = Mathf.Sign(-Mathf.Sin(_pcPh[i] + _pcW[i] * tt) * _pcW[i]);
                    FScale(souls[i], dir < 0f ? -1f : 1f, 1f);
                }
                if (hand != null)
                {
                    float u = tt - _pcHandAt, rise = u < 0f || u > 1.6f ? 0f : Mathf.Min(1f, u / 0.25f, (1.6f - u) / 0.3f);
                    hand.enabled = rise > 0f && t >= 0f;
                    FPos(hand, _pcHandX, _pcHandY + 40f + 220f * (1f - rise));
                    hand.color = new Color(1f, 1f, 1f, Mathf.Clamp01(rise * 1.5f));
                    if (stunned) FPos(hand, hx, hy + 40f);
                }
                if (splash != null) { float u = (now - _pcSplashAt) / 0.3f; splash.enabled = u >= 0f && u < 1f; FScale(splash, 0.5f + u, 0.3f + u * 0.5f); }
                float dip = biting ? 10f + 6f * Mathf.Sin(now * 30f) : 0f;
                FPos(hook, hx, hy - 40f + dip);
                // la canne : la poignée en bas de l'écran, le bout au-dessus de l'hameçon
                float gx = 960f + (_fairMx - 960f) * 0.35f, gy = 1110f + 6f * Mathf.Sin(now * 1.7f) - (now - _pcCatchAt < 0.4f ? 40f : 0f);
                float want = Mathf.Atan2(hx - gx, gy - (hy - 280f)) * Mathf.Rad2Deg, rot = want - 5.8f + (biting ? 2f * Mathf.Sin(now * 25f) : 0f);
                if (rod != null) { FPos(rod, gx, gy); FRot(rod, rot); }
                float r = rot * Mathf.Deg2Rad, vx = 60f, vy = 590f, tx = gx + (vx * Mathf.Cos(r) + vy * Mathf.Sin(r)), ty = gy - (-vx * Mathf.Sin(r) + vy * Mathf.Cos(r));
                FRodSet(line, hx, hy - 40f + dip, tx, ty);
                if (paw != null) { FPos(paw, gx, gy - 10f); FRot(paw, rot * 0.6f); }
            });
        }

        // ================================================================== LE CHAMBOULE-TÊTES (trois pyramides de têtes d'anges en fer-blanc)
        private static readonly float[] ChambCx = { 600f, 960f, 1320f };
        private const float ChambBase = 660f, ChambW = 112f, ChambH = 130f;
        private readonly float[] _chFall = new float[18], _chVx = new float[18], _chSpin = new float[18];
        private int _chBalls;
        private float _chThrowAt, _chTx, _chTy, _chLastThrow;
        private bool _chFlying;

        private void ChambInit() { for (int i = 0; i < 18; i++) { _chFall[i] = -1f; _chVx[i] = 0f; _chSpin[i] = 0f; } _chBalls = 6; _chFlying = false; _chLastThrow = -10f; }
        private static int ChambRow(int k) => k < 3 ? 0 : k < 5 ? 1 : 2;
        private static int ChambCol(int k) => k < 3 ? k : k < 5 ? k - 3 : 0;
        private static Vector2 ChambHead(int i) { int p = i / 6, k = i % 6, r = ChambRow(k), c = ChambCol(k); return new Vector2(ChambCx[p] - (3 - r) * 56f + c * ChambW + 56f, ChambBase - (r + 1) * ChambH + 65f); }
        private int ChambDown() => _chFall.Count(f => f >= 0f);
        private int ChambScore() => Mathf.RoundToInt(ChambDown() * 100f / 18f);

        private void ChambBuild(RectTransform world, string hero)
        {
            var heads = new Image[18];
            for (int i = 0; i < 18; i++) { Vector2 c = ChambHead(i); heads[i] = ToyPiece(world, "foire_tete", c.x - 56f, c.y - 65f, 112, 130); }
            Image ball = ToyPiece(world, "foire_boule", -400, 0, 80, 80);
            Image bang = ToyPiece(world, "foire_pif", -400, 0, 160, 160);
            Image paw = FairPaw(hero);
            Image held = ToyPiece(_phase, "foire_boule", 0, 0, 80, 80);
            float t0 = _fairT0, bangAt = -10f;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0;
                if (t >= 0f && !_fairSent)
                {
                    if (_fairClick && !_chFlying && _chBalls > 0)
                    {
                        _chBalls--; _chFlying = true; _chThrowAt = t; _chTx = _fairMx; _chTy = _fairMy; _chLastThrow = t; Sfx.Play("foire_lancer", 0.8f);
                    }
                    if (_chFlying && t - _chThrowAt >= 0.45f)
                    {
                        _chFlying = false; int hit = 0, downBefore = ChambDown();
                        for (int i = 0; i < 18; i++)
                        {
                            if (_chFall[i] >= 0f) continue;
                            Vector2 c = ChambHead(i);
                            if (Mathf.Abs(c.x - _chTx) < 70f && Mathf.Abs(c.y - _chTy) < 78f) { _chFall[i] = t; _chVx[i] = (c.x - _chTx) * 4f + (FRand - 0.5f) * 200f; _chSpin[i] = (FRand - 0.5f) * 720f; hit++; }
                        }
                        // ce qui ne tient plus tombe : une tête a besoin des deux têtes du dessous
                        bool more = hit > 0;
                        while (more)
                        {
                            more = false;
                            for (int i = 0; i < 18; i++)
                            {
                                int p = i / 6, k = i % 6, r = ChambRow(k), c = ChambCol(k);
                                if (_chFall[i] >= 0f || r == 0) continue;
                                int below = r == 1 ? 0 : 3, a = p * 6 + below + c, b = a + 1;
                                if (_chFall[a] >= 0f || _chFall[b] >= 0f) { _chFall[i] = t + 0.1f; _chVx[i] = (FRand - 0.5f) * 300f; _chSpin[i] = (FRand - 0.5f) * 500f; more = true; }
                            }
                        }
                        int fell = ChambDown() - downBefore;
                        if (hit > 0) { Sfx.Varied("foire_ferraille", 0.9f, 0.06f); bangAt = now; FPos(bang, _chTx, _chTy); FairGood(_chTx, _chTy - 80f, fell, fell >= 4 ? "BADABOUM ! ×" + fell : fell >= 2 ? "BOUM ! ×" + fell : "TONK"); if (ChambDown() == 18) FairJackpot(960f, 380f, "TOUT EST TOMBÉ !"); }
                        else { Sfx.Varied("foire_bois", 0.6f, 0.1f); FairBad(_chTx, _chTy, "DANS LE RIDEAU"); }
                    }
                    bool allDown = ChambDown() == 18;
                    if ((_chBalls == 0 && !_chFlying && t - _chLastThrow > 1.6f) || (allDown && t - _chLastThrow > 1.2f) || t > 40f) FairSend(ChambScore());
                }
                for (int i = 0; i < 18; i++)
                {
                    if (heads[i] == null) continue;
                    Vector2 c = ChambHead(i);
                    if (_chFall[i] < 0f || t < _chFall[i]) { FPos(heads[i], c.x - 56f, c.y - 65f); FRot(heads[i], 0f); heads[i].rectTransform.pivot = new Vector2(0f, 1f); continue; }
                    float d = t - _chFall[i];
                    heads[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    FPos(heads[i], c.x + _chVx[i] * d, c.y - 260f * d + 1300f * d * d);
                    FRot(heads[i], _chSpin[i] * d);
                    heads[i].enabled = c.y - 260f * d + 1300f * d * d < 1200f;
                }
                if (ball != null)
                {
                    float u = (t - _chThrowAt) / 0.45f; ball.enabled = _chFlying && u >= 0f && u <= 1f;
                    float sx = 960f + (_chTx - 960f) * 0.2f + 300f;
                    FPos(ball, Mathf.Lerp(sx, _chTx, u), Mathf.Lerp(1000f, _chTy, u) - Mathf.Sin(u * Mathf.PI) * 220f);
                    float s = Mathf.Lerp(1.8f, 0.8f, u); FScale(ball, s, s);
                }
                if (bang != null) { float u = (now - bangAt) / 0.25f; bang.enabled = u >= 0f && u < 1f; FScale(bang, 0.6f + u, 0.6f + u); }
                // la patte tient la balle suivante, en bas à droite ; elle part en avant au lancer
                float thr = Mathf.Clamp01(1f - (t - _chThrowAt) / 0.3f);
                float px = 1260f + (_fairMx - 960f) * 0.25f, py = 930f - thr * 120f + 6f * Mathf.Sin(now * 1.7f);
                if (paw != null) { FPos(paw, px, py); FRot(paw, -14f + thr * 30f); }
                if (held != null) { held.enabled = _chBalls > 0 && !_chFlying; FPos(held, px, py - 10f); FScale(held, 1.6f, 1.6f); }
            });
        }

        // ================================================================== LE BONNETEAU DU DIABLE (trois gobelets, une dent d'or)
        private static readonly float[] BonnX = { 600f, 960f, 1320f };
        private const float BonnY = 700f;
        private readonly int[] _bnSlot = new int[3];
        private readonly List<int> _bnSwaps = new List<int>();   // chaque échange : deux places (a * 3 + b)
        private int _bnRound, _bnRight, _bnTooth, _bnPhase, _bnPick;   // phase : 0 montre, 1 mélange, 2 choisis, 3 révèle
        private float _bnAt, _bnSwapDur;
        private int _bnLure = -1;
        private static readonly string[] BonnLies = { "C'est celui-là. Promis.", "Celui-là. Parole de Diable.", "Fais-moi confiance.", "Je ne mens jamais. Celui-là." };

        private void BonnInit() { _bnRound = 0; _bnRight = 0; BonnRound(0f); }
        private void BonnRound(float t)
        {
            for (int c = 0; c < 3; c++) _bnSlot[c] = c;
            _bnTooth = _fairRng.Next(3); _bnPhase = 0; _bnAt = t; _bnPick = -1; _bnSwaps.Clear(); _bnLure = -1;
            int n = 4 + 2 * _bnRound;
            for (int k = 0; k < n; k++) { int a = _fairRng.Next(3), b = (a + 1 + _fairRng.Next(2)) % 3; _bnSwaps.Add(a * 3 + b); }
            _bnSwapDur = Mathf.Max(0.2f, 0.5f - 0.07f * _bnRound);
        }
        /// <summary>Où est le gobelet c, à l'instant t (pendant le mélange, il glisse en arc vers sa nouvelle place).</summary>
        private Vector3 BonnCup(int c, float t)
        {
            if (_bnPhase != 1) return new Vector3(BonnX[_bnSlot[c]], BonnY, 0f);
            float u = (t - _bnAt) / _bnSwapDur; int k = Mathf.FloorToInt(u); float f = u - k;
            int[] slot = { 0, 1, 2 };
            for (int s = 0; s < k && s < _bnSwaps.Count; s++) { int a = _bnSwaps[s] / 3, b = _bnSwaps[s] % 3; int ca = Array.IndexOf(slot, a), cb = Array.IndexOf(slot, b); slot[ca] = b; slot[cb] = a; }
            if (k >= _bnSwaps.Count) return new Vector3(BonnX[slot[c]], BonnY, 0f);
            int sa = _bnSwaps[k] / 3, sb = _bnSwaps[k] % 3;
            float e = f * f * (3f - 2f * f);
            if (slot[c] == sa) return new Vector3(Mathf.Lerp(BonnX[sa], BonnX[sb], e), BonnY - 70f * Mathf.Sin(e * Mathf.PI), 1f);
            if (slot[c] == sb) return new Vector3(Mathf.Lerp(BonnX[sb], BonnX[sa], e), BonnY + 26f * Mathf.Sin(e * Mathf.PI), -1f);
            return new Vector3(BonnX[slot[c]], BonnY, 0f);
        }

        private void BonnBuild(RectTransform world, string hero)
        {
            Image tooth = ToyPiece(world, "foire_dent_or", 0, 0, 80, 100);
            var cups = new Image[3];
            for (int c = 0; c < 3; c++) cups[c] = ToyPiece(world, "foire_gobelet", 0, 0, 220, 200, 0.5f, 0.7f);
            Image hand = ToyPiece(world, "foire_main_diable", 0, 0, 260, 220, 0.85f, 0.4f);
            Image paw = FairPaw(hero);
            TextMeshProUGUI say = FairTxt(world, "", 460, 880, 1000, 50, 30, UiKit.Cream);
            float t0 = _fairT0, last = -1f;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0, tt = Mathf.Max(0f, t);
                if (t >= 0f && !_fairSent)
                {
                    if (_bnPhase == 0 && tt - _bnAt > 1.6f) { _bnPhase = 1; _bnAt = tt; }
                    else if (_bnPhase == 1)
                    {
                        float u = (tt - _bnAt) / _bnSwapDur; int k = Mathf.FloorToInt(u);
                        if (k != Mathf.FloorToInt(last)) Sfx.Varied("foire_gobelet", 0.35f, 0.1f);
                        last = u;
                        if (k >= _bnSwaps.Count)
                        {
                            // le mélange fini : les places finales
                            int[] slot = { 0, 1, 2 };
                            foreach (int sw in _bnSwaps) { int a = sw / 3, b = sw % 3; int ca = Array.IndexOf(slot, a), cb = Array.IndexOf(slot, b); slot[ca] = b; slot[cb] = a; }
                            for (int c = 0; c < 3; c++) _bnSlot[c] = slot[c];
                            _bnPhase = 2; _bnAt = tt;
                            // dès la 2e manche, le Diable montre un gobelet du doigt : il ment (presque) toujours
                            _bnLure = _bnRound >= 1 ? (_fairRng.Next(6) == 0 ? _bnTooth : (_bnTooth + 1 + _fairRng.Next(2)) % 3) : -1;
                            if (_bnLure >= 0) FairTaunt(BonnLies, true);
                        }
                    }
                    else if (_bnPhase == 2 && _fairClick && _fairMy > 480f && _fairMy < 820f)
                    {
                        for (int c = 0; c < 3; c++)
                            if (Mathf.Abs(_fairMx - BonnX[_bnSlot[c]]) < 115f) { _bnPick = c; _bnPhase = 3; _bnAt = tt; if (c == _bnTooth && _bnLure >= 0 && _bnLure != c) FairTaunt(new[] { "Tu ne m'as pas cru ? Vexé.", "Méfiant. J'aime ça." }, true);
                                else if (c != _bnTooth && c == _bnLure) FairTaunt(new[] { "HA ! Tu m'as cru !", "On ne croit pas le Diable. Leçon gratuite." }, true);
                                if (c == _bnTooth) { _bnRight++; FairGood(BonnX[_bnSlot[c]], BonnY - 260f, 20, _bnRound >= 3 ? "ŒIL DE LYNX !" : "TROUVÉE !"); } else { Sfx.Play("foire_faux", 0.7f); FairBad(BonnX[_bnSlot[c]], BonnY - 260f, "VIDE !"); } break; }
                    }
                    else if (_bnPhase == 3 && tt - _bnAt > 1.5f)
                    {
                        _bnRound++;
                        if (_bnRound >= 5) FairSend(_bnRight * 20); else BonnRound(tt);
                    }
                }
                // le gobelet levé : celui de la dent pendant qu'on montre ; celui choisi et celui de la dent à la fin
                for (int c = 0; c < 3; c++)
                {
                    if (cups[c] == null) continue;
                    Vector3 p = BonnCup(c, tt);
                    float lift = 0f;
                    if (_bnPhase == 0 && c == _bnTooth) lift = Mathf.Clamp01(Mathf.Min((tt - _bnAt) / 0.3f, (1.6f - (tt - _bnAt)) / 0.3f));
                    if (_bnPhase == 3 && (c == _bnPick || c == _bnTooth)) lift = Mathf.Clamp01((tt - _bnAt) / 0.25f);
                    FPos(cups[c], p.x, p.y - 150f * lift);
                    float s = 1f + 0.06f * p.z; FScale(cups[c], s, s);
                    if (p.z > 0f) cups[c].transform.SetSiblingIndex(cups[c].transform.parent.childCount - 3);
                }
                if (tooth != null)
                {
                    Vector3 p = BonnCup(_bnTooth, tt);
                    tooth.enabled = _bnPhase == 0 || _bnPhase == 3;
                    FPos(tooth, p.x - 40f, p.y - 20f);
                }
                if (hand != null)
                {
                    // la main du Diable passe au-dessus des gobelets qu'il échange
                    float hx = 1580f, hy = 380f;
                    if (_bnPhase == 1) { for (int c = 0; c < 3; c++) { Vector3 p = BonnCup(c, tt); if (p.z > 0f) { hx = p.x + 40f; hy = p.y - 200f; } } }
                    else if (_bnPhase == 0) { Vector3 p = BonnCup(_bnTooth, tt); hx = p.x + 40f; hy = p.y - 330f; }
                    else if (_bnPhase == 2 && _bnLure >= 0) { hx = BonnX[_bnSlot[_bnLure]] + 30f; hy = BonnY - 250f - 18f * Mathf.Abs(Mathf.Sin(now * 6f)); }
                    Vector2 cur = hand.rectTransform.anchoredPosition, want = new Vector2(hx, -hy);
                    hand.rectTransform.anchoredPosition = Vector2.Lerp(cur, want, 0.25f);
                    FRot(hand, 8f * Mathf.Sin(now * 3f));
                }
                if (say != null) say.text = t < 0f ? "" : _bnPhase == 0 ? "Regarde bien…" : _bnPhase == 1 ? "" : _bnPhase == 2 ? "Où est la dent ?" : _bnPick == _bnTooth ? "Bien vu." : "Perdu. La maison gagne toujours.";
                if (paw != null) { FPos(paw, _fairMx * 0.8f + 192f, 860f + (_fairMy - 540f) * 0.3f); FRot(paw, (_fairMx - 960f) / 960f * -10f); }
            });
        }

        // ================================================================== LA ROUE DES SUPPLICES (arrêter la roue sur la case d'or)
        private const float RoueCx = 960f, RoueCy = 540f;
        private int _rwSpin, _rwState, _rwSector, _rwGain;   // état : 0 tourne, 1 freine, 2 résultat
        private float _rwSpeed, _rwAt, _rwA0, _rwW0, _rwFinal, _rwTick = -10f;

        private void RoueInit() { _rwSpin = 0; RoueNew(0f); }
        private void RoueNew(float t) { _rwState = 0; _rwAt = t; _rwSpeed = (360f + _rwSpin * 85f + FRand * 60f) * (_rwSpin >= 2 && FRand < 0.5f ? -1f : 1f); _rwA0 = FRand * 360f; _rwSector = int.MinValue; _rwGain = -1; _rwFlick = _rwSpin >= 1 ? t + 0.8f + FRand * 1.6f : -1f; }
        private float _rwFlick = -1f;
        private static readonly string[] RoueSupplice = { "LA DENT D'OR", "LA FOURCHE !", "LE CLOU !", "LE CHAUDRON !", "LA PLUME… (chatouilles)", "LA CLOCHE !", "L'OS !", "L'ŒIL !", "LA CHAÎNE !", "LES CISEAUX !", "LE FEU !", "LE PIQUE !" };
        private float RoueAngle(float t)
        {
            if (_rwState == 0) return _rwA0 + _rwSpeed * Mathf.Max(0f, t - _rwAt);
            if (_rwState == 2) return _rwFinal;
            float u = Mathf.Min(t - _rwAt, 0.9f);
            return _rwA0 + _rwW0 * u - _rwW0 * u * u / 1.8f;
        }

        private void RoueBuild(RectTransform world, string hero)
        {
            Image wheel = ToyPiece(world, "foire_roue", RoueCx - 410f, RoueCy - 410f, 820, 820);
            Image arrow = ToyPiece(world, "foire_roue_fleche", RoueCx - 60f, RoueCy - 430f, 120, 160, 0.5f, 0.1f);
            Image paw = FairPaw(hero);
            TextMeshProUGUI gain = FairTxt(world, "", 1340, 760, 520, 120, 64, UiKit.Ochre);
            float t0 = _fairT0;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0, tt = Mathf.Max(0f, t);
                if (t >= 0f && !_fairSent)
                {
                    // un clic serre le frein : la roue s'arrête en 0,9 s, il faut donc cliquer un peu avant la case d'or
                    // la pichenette du Diable : la roue repart dans l'autre sens, plus vite
                    if (_rwState == 0 && _rwFlick > 0f && tt >= _rwFlick) { _rwA0 = RoueAngle(tt); _rwAt = tt; _rwSpeed = -_rwSpeed * 1.25f; _rwFlick = -1f; Sfx.Play("foire_bois", 0.7f, 1.4f); FairShake(12f); FairPop(RoueCx + 380f, RoueCy - 300f, "pichenette !", UiKit.Red); FairTaunt(new[] { "Oups.", "Ma main a glissé.", "Hé hé." }, true); }
                    if (_rwState == 0 && _fairClick) { _rwA0 = RoueAngle(tt); _rwW0 = _rwSpeed; _rwAt = tt; _rwState = 1; Sfx.Play("foire_bois", 0.6f); }
                    else if (_rwState == 1 && tt - _rwAt >= 0.9f)
                    {
                        _rwFinal = _rwA0 + _rwW0 * 0.45f;
                        float m = Mathf.Repeat(_rwFinal, 360f), d = Mathf.Min(m, 360f - m);
                        _rwGain = d <= 7.5f ? 20 : d <= 15f ? 12 : d <= 30f ? 5 : 0;
                        _fairPoints += _rwGain; _rwState = 2; _rwAt = tt;
                        int sec = Mathf.RoundToInt(m / 30f) % 12, lost = (12 - sec) % 12;
                        if (_rwGain >= 20) FairJackpot(RoueCx, RoueCy - 470f, "LA DENT D'OR !");
                        else if (_rwGain > 0) { Sfx.Play("foire_medaille", 0.8f); FairGood(RoueCx, RoueCy - 470f, _rwGain, "PRESQUE ! +" + _rwGain); }
                        else { Sfx.Play("foire_rate", 0.8f); FairBad(RoueCx, RoueCy - 470f, RoueSupplice[lost]); }
                    }
                    else if (_rwState == 2 && tt - _rwAt > 1.4f)
                    {
                        _rwSpin++;
                        if (_rwSpin >= 5) FairSend(Mathf.Clamp(_fairPoints, 0, 100)); else RoueNew(tt);
                    }
                }
                float ang = t < 0f ? _rwA0 + Mathf.Sin(now) * 4f : RoueAngle(tt);
                int sector = Mathf.FloorToInt((ang + 15f) / 30f);
                if (sector != _rwSector) { if (_rwSector != int.MinValue && t >= 0f) Sfx.Play("foire_roue_clic", 0.25f, 0.9f + FRand * 0.2f); _rwSector = sector; _rwTick = now; }
                FRot(wheel, ang);
                if (arrow != null) FRot(arrow, -12f * Mathf.Clamp01(1f - (now - _rwTick) / 0.08f));
                if (gain != null) gain.text = _rwState == 2 && _rwGain >= 0 ? (_rwGain > 0 ? "+" + _rwGain : "raté") : "";
                if (paw != null) { FPos(paw, 1500f, 900f - (_rwState == 1 && tt - _rwAt < 0.2f ? 80f : 0f) + 6f * Mathf.Sin(now * 1.7f)); FRot(paw, -20f); }
            });
        }

        // ================================================================== LE MARTEAU DU BOURREAU (la tour de force)
        private const float MartX = 1040f, MartY0 = 840f, MartY1 = 170f, MartDialX = 500f, MartDialY = 740f;
        private int _mtSwing, _mtState;
        private float _mtAt, _mtPow, _mtSum;
        private bool _mtRang, _mtSaid;

        private void MartInit() { _mtSwing = 0; _mtState = 0; _mtAt = 0f; _mtPow = 0f; _mtSum = 0f; }
        private const int MartSwings = 6;
        private int MartScore() => Mathf.RoundToInt(_mtSum * 100f / MartSwings);
        private float MartNeedle(float t) => PingPong01((t - _mtAt) * (1.0f + 0.3f * _mtSwing));

        private void MartBuild(RectTransform world, string hero)
        {
            Image needle = ToyPiece(world, "foire_aiguille", 0, 0, 40, 214, 0.5f, 196f / 214f);
            Image puck = ToyPiece(world, "foire_palet", 0, 0, 110, 70);
            Image ding = ToyPiece(world, "foire_pif", -400, 0, 200, 200);
            Image mallet = ToyPiece(_phase, "foire_maillet_" + hero, 0, 0, 598, 728, 330f / 460f, 430f / 560f);
            TextMeshProUGUI word = FairTxt(world, "", 1160, 360, 600, 100, 56, UiKit.Ochre);
            float t0 = _fairT0;
            string[] words = { "MOUCHE", "LARVE", "MOU", "MOYEN", "COSTAUD", "HÉROS", "ANGE", "SAINT", "DIEU" };
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0, tt = Mathf.Max(0f, t);
                float p = _mtState == 0 ? (t < 0f ? 0f : MartNeedle(tt)) : _mtPow;
                if (t >= 0f && !_fairSent)
                {
                    if (_mtState == 0 && _fairClick) { _mtPow = MartNeedle(tt); if (_mtPow >= 0.94f) _mtPow = 1f; _mtState = 1; _mtAt = tt; _mtRang = false; _mtSaid = false; FairShake(10f + 16f * _mtPow); Sfx.Varied("foire_tape", 1f, 0.05f); }
                    else if (_mtState == 1)
                    {
                        float u = tt - _mtAt;
                        if (_mtPow >= 1f && u >= 0.45f && !_mtRang) { _mtRang = true; Sfx.Play("foire_cloche_force", 1f); }
                        if (u >= 0.45f && !_mtSaid) { _mtSaid = true; string w = words[Mathf.Clamp(Mathf.FloorToInt(_mtPow * 8.99f), 0, 8)]; if (_mtPow >= 1f) FairJackpot(MartX, 260f, "DING !!! " + w); else if (_mtPow >= 0.6f) FairGood(MartX + 200f, Mathf.Lerp(MartY0, MartY1, _mtPow), Mathf.RoundToInt(_mtPow * 100f / MartSwings), w + " !"); else FairBad(MartX + 200f, Mathf.Lerp(MartY0, MartY1, _mtPow) - 40f, w + "…"); }
                        if (u > 1.25f) { _mtSum += _mtPow; _mtSwing++; _mtState = 0; _mtAt = tt; if (_mtSwing >= MartSwings) FairSend(MartScore()); }
                    }
                }
                if (needle != null) { FPos(needle, MartDialX, MartDialY); FRot(needle, -90f + 180f * p); }
                // le palet monte d'autant que la force, puis retombe
                float h = 0f, uu = tt - _mtAt;
                if (_mtState == 1) h = uu < 0.45f ? _mtPow * Mathf.Sin(uu / 0.45f * Mathf.PI * 0.5f) : _mtPow * Mathf.Max(0f, 1f - (uu - 0.45f) / 0.8f);
                FPos(puck, MartX, Mathf.Lerp(MartY0, MartY1, h));
                if (ding != null) { float u = (uu - 0.45f) / 0.5f; ding.enabled = _mtState == 1 && _mtPow >= 1f && u >= 0f && u < 1f; FPos(ding, MartX, 110f); FScale(ding, 0.8f + u, 0.8f + u); }
                if (word != null) word.text = _mtState == 1 && uu > 0.45f ? words[Mathf.Clamp(Mathf.FloorToInt(_mtPow * 8.99f), 0, 8)] : "";
                if (mallet != null)
                {
                    float sw = _mtState == 1 ? Mathf.Clamp01(1f - uu / 0.25f) : 0f, raise = _mtState == 0 ? 0.6f + 0.1f * Mathf.Sin(now * 2f) : 0f;
                    FPos(mallet, 1330f, 1100f); FRot(mallet, -50f * raise + 10f * sw - 10f);
                }
            });
        }

        // ================================================================== L'ASCENSEUR (retenir l'ordre des étages)
        private static readonly float[] AscX = { 800f, 960f, 1120f }, AscY = { 420f, 580f, 740f };
        private static readonly string[] AscLabel = { "S", "0", "1", "2", "3", "4", "5", "6", "145" };
        private readonly int[] _asSeq = new int[9];
        private int _asRound, _asState, _asInput, _asDone, _asLit = -1, _asFloor = 1;   // état : 0 montre, 1 à toi, 2 pause
        private float _asAt, _asLitAt = -10f;
        private bool _asFail;

        private void AscInit() { for (int i = 0; i < 9; i++) _asSeq[i] = _fairRng.Next(9); _asRound = 0; _asState = 0; _asAt = 0.4f; _asInput = 0; _asDone = 0; _asLit = -1; _asFail = false; }
        private int AscScore() => Mathf.RoundToInt(_asDone * 100f / 7f);

        private void AscBuild(RectTransform world, string hero)
        {
            var btn = new Image[9];
            Sprite sOff = FSp("foire_bouton"), sOn = FSp("foire_bouton_on");
            for (int i = 0; i < 9; i++)
            {
                btn[i] = ToyPiece(world, "foire_bouton", AscX[i % 3] - 60f, AscY[i / 3] - 60f, 120, 120);
                TextMeshProUGUI lab = FairTxt(world, AscLabel[i], AscX[i % 3] - 60f, AscY[i / 3] + 46f, 120, 30, 20, UiKit.Ink);
                lab.raycastTarget = false;
            }
            Image needle = FairRod(world, UiKit.Ink, 8f, "Aiguille des étages");
            Image paw = FairPaw(hero);
            float t0 = _fairT0;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0, tt = Mathf.Max(0f, t);
                int lit = -1;
                if (t >= 0f && !_fairSent)
                {
                    int len = 3 + _asRound;
                    if (_asState == 0)
                    {
                        float step = Mathf.Lerp(0.58f, 0.4f, _asRound / 6f), u = (tt - _asAt) / step; int k = Mathf.FloorToInt(u);
                        if (u >= 0f && k < len)
                        {
                            if (u - k < 0.7f) lit = _asSeq[k];
                            if (k != _asLit) { _asLit = k; _asFloor = _asSeq[k]; Sfx.Play("foire_bouton", 0.7f, 0.75f + _asSeq[k] * 0.07f); }
                        }
                        else if (k >= len) { _asState = 1; _asInput = 0; _asLit = -1; }
                    }
                    else if (_asState == 1 && _fairClick)
                    {
                        for (int i = 0; i < 9; i++)
                        {
                            if (Mathf.Abs(_fairMx - AscX[i % 3]) > 60f || Mathf.Abs(_fairMy - AscY[i / 3]) > 60f) continue;
                            _asLitAt = now; _asLit = i; _asFloor = i;
                            if (_asSeq[_asInput] == i)
                            {
                                Sfx.Play("foire_bouton", 0.7f, 0.75f + i * 0.07f); _asInput++;
                                if (_asInput >= len) { _asDone++; _asState = 2; _asAt = tt; FairGood(960f, 300f, 14, len >= 7 ? "ÉTAGE " + AscLabel[i] + " ! QUELLE MÉMOIRE" : "DING ! " + len + " ÉTAGES"); }
                                else FairPop(AscX[i % 3], AscY[i / 3] - 70f, AscLabel[i], UiKit.Ochre);
                            }
                            else { _asFail = true; _asState = 2; _asAt = tt; Sfx.Play("foire_faux", 0.8f); Sfx.Play("foire_vent", 0.8f, 0.6f); FairBad(960f, 300f, "CHUTE LIBRE !"); FairShake(30f); }
                            break;
                        }
                    }
                    else if (_asState == 2 && tt - _asAt > 1f)
                    {
                        if (_asFail || _asDone >= 7) FairSend(AscScore());
                        else { _asRound++; _asState = 0; _asAt = tt + 0.2f; _asLit = -1; }
                    }
                    if (_asState == 1 && now - _asLitAt < 0.3f) lit = _asLit;
                }
                for (int i = 0; i < 9; i++) if (btn[i] != null) { btn[i].sprite = i == lit ? sOn : sOff; float s = i == lit ? 0.94f : 1f; FScale(btn[i], s, s); }
                // l'aiguille montre le dernier étage allumé
                float a = Mathf.PI + (_asFloor + 0.5f) / 9f * Mathf.PI, dx = Mathf.Cos(a), dy = Mathf.Sin(a);
                FRodSet(needle, 960f, 210f, 960f + dx * 130f, 210f + dy * 130f);
                if (paw != null) { FPos(paw, _fairMx, _fairMy + 30f + (now - _asLitAt < 0.15f ? 14f : 0f)); FRot(paw, (_fairMx - 960f) / 960f * -12f); }
            });
        }

        // ================================================================== L'ANNIVERSAIRE DU DIABLE (souffler les bougies avant qu'elles fondent)
        private static readonly float[] BougX = { 700f, 800f, 900f, 1020f, 1120f, 1220f, 760f, 880f, 1040f, 1160f }, BougY = { 600f, 580f, 570f, 570f, 580f, 600f, 690f, 700f, 700f, 690f };
        private const float BougTime = 25f;
        private readonly float[] _bgLit = new float[10], _bgOff = new float[10], _bgH = new float[10];
        private int _bgSnuffed, _bgMelted;
        private float _bgPuffAt = -10f, _bgPuffX, _bgPuffY, _bgLast;

        private void BougInit() { for (int i = 0; i < 10; i++) { _bgLit[i] = -1f; _bgOff[i] = FRand * 2f; _bgH[i] = 1f; } _bgSnuffed = 0; _bgMelted = 0; _bgPuffAt = -10f; _bgLast = 0f; }
        private int BougScore() => Mathf.Clamp(Mathf.RoundToInt(_bgSnuffed * 100f / 24f) - 5 * _bgMelted, 0, 100);

        private void BougBuild(RectTransform world, string hero)
        {
            var candle = new Image[10]; var flame = new Image[10];
            for (int i = 0; i < 10; i++) { candle[i] = ToyPiece(world, "foire_bougie", BougX[i] - 30f, BougY[i] - 216f, 60, 220, 0.5f, 216f / 220f); flame[i] = ToyPiece(world, "foire_flamme", 0, 0, 60, 90, 0.5f, 0.95f); }
            Image puff = ToyPiece(world, "foire_souffle", -400, 0, 160, 120);
            float t0 = _fairT0;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0, tt = Mathf.Max(0f, t), dt = Mathf.Clamp(tt - _bgLast, 0f, 0.1f); _bgLast = tt;
                if (t >= 0f && !_fairSent)
                {
                    float melt = 0.85f / Mathf.Lerp(3.6f, 2.6f, tt / BougTime);
                    for (int i = 0; i < 10; i++)
                    {
                        if (_bgLit[i] < 0f) { if (tt >= _bgOff[i]) { _bgLit[i] = tt; Sfx.Play("foire_paupiere", 0.2f, 1.6f); } continue; }
                        _bgH[i] -= melt * dt;
                        if (_bgH[i] <= 0.15f) { _bgMelted++; _bgH[i] = 1f; _bgLit[i] = -1f; _bgOff[i] = tt + 1f; Sfx.Play("foire_brule", 0.5f); FairBad(BougX[i], BougY[i] - 120f, "FONDUE ! −5"); }
                    }
                    if (_fairClick)
                    {
                        int best = -1; float bd = 70f * 70f;
                        for (int i = 0; i < 10; i++)
                        {
                            if (_bgLit[i] < 0f) continue;
                            float fx = BougX[i], fy = BougY[i] - 216f * _bgH[i] - 40f, d = (fx - _fairMx) * (fx - _fairMx) + (fy - _fairMy) * (fy - _fairMy);
                            if (d < bd) { bd = d; best = i; }
                        }
                        _bgPuffAt = now; _bgPuffX = _fairMx; _bgPuffY = _fairMy; Sfx.Varied("foire_souffle", 0.6f, 0.15f);
                        if (best >= 0) { _bgSnuffed++; FairGood(BougX[best], BougY[best] - 216f * _bgH[best] - 90f, 4, _fjCombo >= 3 ? "FFFFOU !" : "fou !"); _bgLit[best] = -1f; _bgOff[best] = tt + 0.7f + FRand * 1.3f; }
                    }
                    if (t > BougTime) FairSend(BougScore());
                }
                for (int i = 0; i < 10; i++)
                {
                    if (candle[i] == null) continue;
                    FScale(candle[i], 1f, _bgH[i]);
                    if (flame[i] == null) continue;
                    bool on = t >= 0f ? _bgLit[i] >= 0f : i % 2 == 0;
                    flame[i].enabled = on;
                    float flick = 1f + 0.12f * Mathf.Sin(now * 17f + i * 3f) + 0.06f * Mathf.Sin(now * 31f + i);
                    FPos(flame[i], BougX[i] + 2f * Mathf.Sin(now * 11f + i), BougY[i] - 216f * _bgH[i] + 4f);
                    FScale(flame[i], 1f, flick);
                }
                if (puff != null)
                {
                    float u = (now - _bgPuffAt) / 0.35f; puff.enabled = u >= 0f && u < 1f;
                    FPos(puff, Mathf.Lerp(960f, _bgPuffX, Mathf.Min(1f, u * 2f)), Mathf.Lerp(1000f, _bgPuffY, Mathf.Min(1f, u * 2f)));
                    FScale(puff, 0.6f + u, 0.6f + u); puff.color = new Color(1f, 1f, 1f, 1f - u);
                }
            });
        }

        // ================================================================== LA COURSE DES ESCARGOTS (en rythme ; le Diable accélère la musique ; une série bien tenue = la bave turbo)
        private const float EscX0 = 220f, EscX1 = 1680f, EscTime = 24f;
        private float _esP, _esSlipAt = -10f, _esPushAt = -10f, _esPhase, _esLast = -1f, _esTurboAt = -10f;
        private int _esLastBeat = -1, _esTic = -1, _esStreak, _esTempo;

        private void EscInit() { _esP = 0f; _esSlipAt = -10f; _esPushAt = -10f; _esLastBeat = -1; _esTic = -1; _esPhase = 0f; _esLast = -1f; _esStreak = 0; _esTempo = 0; _esTurboAt = -10f; }
        // trois allures : 0,46 s, puis 0,38 s à 8 s, puis 0,31 s à 16 s
        private static float EscBeatAt(float t) => t < 8f ? 0.46f : t < 16f ? 0.38f : 0.31f;
        private static readonly string[] EscTempoSay = { "", "On accélère. Tu suis ?", "Plus vite ! PLUS VITE !" };

        private void EscBuild(RectTransform world, string hero)
        {
            Image devil = ToyPiece(world, "foire_escargot_diable", 0, 0, 280, 200, 0.9f, 1f);
            Image mine = ToyPiece(world, "foire_escargot_" + hero, 0, 0, 280, 200, 0.9f, 1f);
            Image beat = ToyPiece(world, "foire_bouton_on", 900, 230, 120, 120);
            Image paw = FairPaw(hero);
            float t0 = _fairT0;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0, tt = Mathf.Max(0f, t);
                float dp = Mathf.Min(1f, tt / EscTime);
                float bl = EscBeatAt(tt);
                if (t >= 0f && !_fairSent)
                {
                    float dt = _esLast < 0f ? 0f : Mathf.Clamp(tt - _esLast, 0f, 0.1f); _esLast = tt;
                    _esPhase += dt / bl;
                    int tempo = tt < 8f ? 0 : tt < 16f ? 1 : 2;
                    if (tempo != _esTempo) { _esTempo = tempo; Sfx.Play("foire_cloche", 0.5f, 1.2f + 0.15f * tempo); FairPop(960f, 330f, tempo == 1 ? "PLUS VITE !" : "ENCORE PLUS VITE !", UiKit.Red); FairShake(10f); FairTaunt(new[] { EscTempoSay[tempo] }, true); }
                    int b = Mathf.FloorToInt(_esPhase);
                    if (b != _esTic) { _esTic = b; Sfx.Play("foire_tic", 0.35f, 0.8f + 0.12f * _esTempo); }
                    if (_fairClick)
                    {
                        int nb = Mathf.RoundToInt(_esPhase); float off = Mathf.Abs(_esPhase - nb) * bl;
                        if (off <= 0.11f && nb != _esLastBeat)
                        {
                            _esLastBeat = nb; _esStreak++;
                            bool turbo = _esStreak >= 8;
                            _esP += 0.019f + Mathf.Min(_esStreak, 8) * 0.0022f; _esPushAt = now;
                            Sfx.Varied("foire_bois", 0.4f, 0.1f);
                            float mx = Mathf.Lerp(EscX0, EscX1, _esP);
                            if (_esStreak == 8) { _esTurboAt = now; FairJackpot(mx, 720f, "BAVE TURBO !"); }
                            else if (_esStreak % 4 == 0) FairGood(mx, 740f, 0, turbo ? "SCHLURP ! ×" + _esStreak : "EN RYTHME ×" + _esStreak);
                        }
                        else
                        {
                            bool hadStreak = _esStreak >= 4; _esStreak = 0;
                            _esP = Mathf.Max(0f, _esP - 0.012f); _esSlipAt = now; Sfx.Play("foire_glisse", 0.6f);
                            FairBad(Mathf.Lerp(EscX0, EscX1, _esP), 760f, hadStreak ? "IL S'EST VAUTRÉ" : "HORS TEMPO");
                        }
                    }
                    if (_esP >= 1f) { FairJackpot(EscX1, 700f, "LA BAVE A GAGNÉ !"); FairSend(100); }
                    else if (t > EscTime) FairSend(Mathf.RoundToInt(_esP * 100f));
                }
                // le Diable avance tout seul, au fond ; le mien, devant (avec un sillage qui brille en turbo)
                FPos(devil, Mathf.Lerp(EscX0, EscX1, dp), 600f + 4f * Mathf.Sin(now * 5f)); FScale(devil, 0.78f, 0.78f);
                float push = Mathf.Clamp01(1f - (now - _esPushAt) / 0.2f), slip = Mathf.Clamp01(1f - (now - _esSlipAt) / 0.4f);
                bool tb = _esStreak >= 8;
                FPos(mine, Mathf.Lerp(EscX0, EscX1, _esP) + push * (tb ? 22f : 10f), 860f);
                FScale(mine, 1f + push * (tb ? 0.16f : 0.08f), 1f - push * 0.06f); FRot(mine, slip * 24f * Mathf.Sin(now * 40f) + (tb ? -6f : 0f));
                mine.color = tb ? Color.Lerp(Color.white, new Color(1f, 0.9f, 0.6f, 1f), 0.5f + 0.5f * Mathf.Sin(now * 18f)) : Color.white;
                if (beat != null) { float u = Mathf.Repeat(_esPhase, 1f), s = t < 0f ? 1f : 1.15f - 0.25f * u; FScale(beat, s, s); beat.color = new Color(1f, 1f, 1f, t < 0f ? 0.5f : 1f - 0.5f * u); }
                if (paw != null) { FPos(paw, 1380f, 940f + push * 40f + 5f * Mathf.Sin(now * 1.7f)); FRot(paw, -30f); }
            });
        }

        // ================================================================== LES BALLONS D'ANGES (ils montent ; on vise devant)
        private const int BalN = 9;
        private readonly float[] _blX = new float[BalN], _blAt = new float[BalN], _blV = new float[BalN], _blPop = new float[BalN];
        private readonly int[] _blKind = new int[BalN];
        private readonly List<Vector3> _blFly = new List<Vector3>();     // (x, y, instant du lancer)
        private readonly List<Vector2> _blStuck = new List<Vector2>();
        private int _blDarts;
        private float _blNext, _blLast = -10f;

        private void BalInit() { for (int i = 0; i < BalN; i++) { _blAt[i] = -100f; _blPop[i] = -10f; } _blFly.Clear(); _blStuck.Clear(); _blDarts = 10; _blNext = 0.2f; _blLast = -10f; }
        private float BalY(int i, float t) => 960f - _blV[i] * (t - _blAt[i]);
        private float BalXAt(int i, float t) => _blX[i] + 26f * Mathf.Sin((t - _blAt[i]) * 1.8f + i);

        private void BalBuild(RectTransform world, string hero)
        {
            var bal = new Image[BalN];
            Sprite[] kinds = { FSp("foire_ballon_0"), FSp("foire_ballon_1"), FSp("foire_ballon_2"), FSp("foire_ballon_3"), FSp("foire_ballon_or") };
            var stuck = new Image[10];
            for (int i = 0; i < 10; i++) { stuck[i] = ToyPiece(world, "foire_flechette", -400, 0, 30, 90, 0.5f, 0.05f); if (stuck[i] != null) stuck[i].enabled = false; }
            for (int i = 0; i < BalN; i++) bal[i] = ToyPiece(world, "foire_ballon_0", 0, 0, 160, 260, 0.5f, 86f / 260f);
            var fly = new Image[4];
            for (int i = 0; i < 4; i++) fly[i] = ToyPiece(world, "foire_flechette", -400, 0, 60, 180, 0.5f, 0.05f);
            var pops = new Image[BalN];
            for (int i = 0; i < BalN; i++) pops[i] = ToyPiece(world, "foire_pif", -400, 0, 200, 200);
            Image paw = FairPaw(hero);
            float t0 = _fairT0;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0, tt = Mathf.Max(0f, t);
                if (t >= 0f && !_fairSent)
                {
                    if (tt >= _blNext)
                    {
                        for (int i = 0; i < BalN; i++)
                            if (BalY(i, tt) < 80f || _blAt[i] < -50f || (tt - _blPop[i] > 0.4f && _blPop[i] >= _blAt[i]))
                            { _blAt[i] = tt; _blX[i] = 360f + FRand * 1200f; _blV[i] = 150f + FRand * 80f + tt * 4f; _blKind[i] = FRand < 0.12f ? 4 : _fairRng.Next(4); _blPop[i] = -10f; break; }
                        _blNext = tt + 0.55f + FRand * 0.35f;
                    }
                    if (_fairClick && _blDarts > 0 && _blFly.Count < 4) { _blDarts--; _blFly.Add(new Vector3(_fairMx, _fairMy, tt)); _blLast = tt; Sfx.Play("foire_lancer", 0.6f, 1.3f); }
                    for (int k = _blFly.Count - 1; k >= 0; k--)
                    {
                        Vector3 f = _blFly[k];
                        if (tt - f.z < 0.35f) continue;
                        _blFly.RemoveAt(k); bool hit = false;
                        for (int i = 0; i < BalN; i++)
                        {
                            if (_blPop[i] >= _blAt[i] || _blAt[i] < -50f) continue;
                            float dx = (f.x - BalXAt(i, tt)) / 70f, dy = (f.y - BalY(i, tt)) / 84f;
                            if (dx * dx + dy * dy < 1f) { _blPop[i] = tt; _fairPoints += _blKind[i] == 4 ? 20 : 10; hit = true; Sfx.Varied("foire_pop", 0.9f, 0.1f); if (_blKind[i] == 4) FairJackpot(f.x, f.y - 60f, "L'ANGE D'OR ! +20"); else FairGood(f.x, f.y - 60f, 10, _fjCombo >= 2 ? "POP !" : null); break; }
                        }
                        if (!hit) { _blStuck.Add(new Vector2(f.x, f.y)); Sfx.Varied("foire_bois", 0.4f, 0.1f); FairBad(f.x, f.y - 40f, "PLOC"); }
                    }
                    if ((_blDarts == 0 && _blFly.Count == 0 && tt - _blLast > 0.9f) || t > 40f) FairSend(Mathf.Clamp(_fairPoints, 0, 100));
                }
                for (int i = 0; i < BalN; i++)
                {
                    if (bal[i] == null) continue;
                    bool alive = t >= 0f && _blAt[i] > -50f && _blPop[i] < _blAt[i] && BalY(i, tt) > 60f;
                    bal[i].enabled = alive;
                    if (alive) { bal[i].sprite = kinds[_blKind[i]]; FPos(bal[i], BalXAt(i, tt), BalY(i, tt)); FRot(bal[i], 5f * Mathf.Sin(tt * 1.8f + i)); }
                    if (pops[i] != null) { float u = (tt - _blPop[i]) / 0.25f; pops[i].enabled = _blPop[i] >= _blAt[i] && u >= 0f && u < 1f; if (pops[i].enabled) { FPos(pops[i], BalXAt(i, _blPop[i]), BalY(i, _blPop[i])); FScale(pops[i], 0.7f + u, 0.7f + u); } }
                }
                for (int k = 0; k < 4; k++)
                {
                    if (fly[k] == null) continue;
                    fly[k].enabled = k < _blFly.Count;
                    if (!fly[k].enabled) continue;
                    Vector3 f = _blFly[k]; float u = Mathf.Clamp01((tt - f.z) / 0.35f);
                    float sx = 1200f + (f.x - 960f) * 0.2f;
                    FPos(fly[k], Mathf.Lerp(sx, f.x, u), Mathf.Lerp(1000f, f.y, u) - Mathf.Sin(u * Mathf.PI) * 80f);
                    float s = Mathf.Lerp(1.3f, 0.5f, u); FScale(fly[k], s, s); FRot(fly[k], Mathf.Atan2(f.x - sx, 1000f - f.y) * Mathf.Rad2Deg);
                }
                for (int k = 0; k < stuck.Length; k++) { if (stuck[k] == null) continue; stuck[k].enabled = k < _blStuck.Count; if (stuck[k].enabled) { FPos(stuck[k], _blStuck[k].x, _blStuck[k].y); FRot(stuck[k], 160f); } }
                if (paw != null) { bool loaded = _blDarts > 0; FPos(paw, 1220f + (_fairMx - 960f) * 0.2f, 930f + (tt - _blLast < 0.25f ? -60f : 0f) + 5f * Mathf.Sin(now * 1.7f)); FRot(paw, -16f); paw.color = loaded ? Color.white : new Color(1f, 1f, 1f, 0.85f); }
            });
        }

        // ================================================================== LE ROOM-SERVICE (porter le plateau de flûtes jusqu'à la chambre 145)
        private const float PlatTime = 30f;
        private float _ptS, _ptV, _ptLast, _ptGustAt, _ptGustDir, _ptFallAt = -10f;
        private int _ptGlasses;

        private void PlatInit() { _ptS = 0f; _ptV = 0f; _ptLast = 0f; _ptGustAt = 4f; _ptGustDir = 1f; _ptGlasses = 5; _ptFallAt = -10f; }

        private void PlatBuild(RectTransform world, string hero)
        {
            Image gust = ToyPiece(world, "foire_main_ange", -600, 0, 420, 520, 0.5f, 1f);
            RectTransform tray = UiKit.Rect("Le plateau", _phase);
            tray.anchorMin = tray.anchorMax = new Vector2(0f, 1f); tray.pivot = new Vector2(0.5f, 0.5f); tray.sizeDelta = new Vector2(10, 10);
            var pawL = ToyPiece(tray, "foire_patte_" + hero, -230 - 160, 10 - 90, 320, 420, 0.5f, 90f / 420f);
            var pawR = ToyPiece(tray, "foire_patte_" + hero, 230 - 160, 10 - 90, 320, 420, 0.5f, 90f / 420f);
            if (pawL != null) { FPos(pawL, -170f, -10f); FRot(pawL, 30f); }
            if (pawR != null) { FPos(pawR, 170f, -10f); FRot(pawR, -30f); FScale(pawR, -1f, 1f); }
            Image plate = ToyPiece(tray, "foire_plateau", -190, -40, 380, 80);
            if (plate != null) FPos(plate, 0f, 0f);
            RectTransform stack = UiKit.Rect("Les flûtes", tray);
            stack.anchorMin = stack.anchorMax = new Vector2(0f, 1f); stack.pivot = new Vector2(0.5f, 0.5f); stack.sizeDelta = new Vector2(10, 10); stack.anchoredPosition = new Vector2(0f, 0f);
            float[] gx = { -120f, -60f, 0f, 60f, 120f };
            var glass = new Image[5];
            for (int i = 0; i < 5; i++) { glass[i] = ToyPiece(stack, "foire_verre", 0, 0, 70, 120, 0.5f, 1f); FPos(glass[i], gx[i], -20f); }
            Image crash = ToyPiece(_phase, "foire_pif", -400, 0, 180, 180);
            float t0 = _fairT0;
            _mapAnim.Add((now, st) =>
            {
                if (world == null || tray == null) return;
                float t = now - t0, tt = Mathf.Max(0f, t), dt = Mathf.Clamp(tt - _ptLast, 0f, 0.05f); _ptLast = tt;
                float tau = Mathf.Clamp((_fairMx - 960f) / 960f, -1f, 1f) * 0.5f;
                if (t >= 0f && !_fairSent)
                {
                    // les flûtes penchent toutes seules ; on rattrape en penchant le plateau de l'autre côté
                    float noise = (Mathf.PerlinNoise(tt * 0.7f, 3.1f) - 0.5f) * (1.2f + tt * 0.05f);
                    float acc = 3.2f * _ptS + 6f * tau + noise - 1.2f * _ptV;
                    if (tt >= _ptGustAt && tt < _ptGustAt + 0.35f) acc += 5f * _ptGustDir;
                    if (tt >= _ptGustAt + 1.2f) { _ptGustAt = tt + 4f + FRand * 3f; _ptGustDir = FRand < 0.5f ? -1f : 1f; }
                    _ptV += acc * dt; _ptS += _ptV * dt;
                    if (Mathf.Abs(_ptS) > 0.55f)
                    {
                        _ptGlasses--; _ptFallAt = now; Sfx.Play("foire_verre", 0.9f); FairBad(960f + Mathf.Sign(_ptS) * 260f, 760f, _ptGlasses > 0 ? "CRASH ! encore " + _ptGlasses : "TOUT PAR TERRE");
                        if (crash != null) FPos(crash, 960f + Mathf.Sign(_ptS) * 260f, 820f);
                        _ptS = 0f; _ptV = 0f;
                        if (_ptGlasses <= 0) FairSend(0);
                    }
                    if (t > PlatTime) { Sfx.Play("foire_cloche", 0.8f); if (_ptGlasses == 5) FairJackpot(960f, 400f, "SERVI. SANS UNE GOUTTE."); FairSend(_ptGlasses * 20); }
                    if (tt >= _ptGustAt && tt - dt < _ptGustAt) { FairPop(960f - _ptGustDir * 420f, 470f, "pousse !", UiKit.Red); Sfx.Play("foire_vent", 0.5f); }
                }
                // on avance dans le couloir : le décor grandit doucement, la tête balance au pas
                float walk = Mathf.Min(1f, tt / PlatTime), bob = t >= 0f ? Mathf.Abs(Mathf.Sin(tt * 4.2f)) * 10f : 0f;
                world.localScale = Vector3.one * (1f + 0.35f * walk); world.pivot = new Vector2(0.5f, 1f - 470f / 1080f);
                world.anchoredPosition = new Vector2(960f, -470f + bob * 0.4f);
                tray.anchoredPosition = new Vector2(960f + (_fairMx - 960f) * 0.05f, -(905f + bob));
                tray.localEulerAngles = new Vector3(0, 0, -tau * Mathf.Rad2Deg);
                // chaque flûte penche sur son pied, posée sur le plateau (la rangée tournée d'un bloc volait au-dessus : revue 46)
                for (int i = 0; i < 5; i++) if (glass[i] != null) FRot(glass[i], _ptS * Mathf.Rad2Deg * 1.3f);
                for (int i = 0; i < 5; i++) if (glass[i] != null) glass[i].enabled = i < _ptGlasses || now - _ptFallAt < 0.01f;
                if (crash != null) { float u = (now - _ptFallAt) / 0.3f; crash.enabled = u >= 0f && u < 1f; FScale(crash, 0.6f + u, 0.6f + u); }
                if (gust != null)
                {
                    float u = tt - _ptGustAt, k = u < 0f || u > 1.2f ? 0f : Mathf.Sin(u / 1.2f * Mathf.PI);
                    gust.enabled = k > 0f && t >= 0f;
                    FPos(gust, 960f - _ptGustDir * 520f, -120f + 520f * k);
                }
            });
        }

        // ================================================================== LE GRAND HUIT (le puits de l'ascenseur ; éviter les mains qui pendent)
        private static readonly float[] HuitLane = { 560f, 960f, 1360f };
        private const float HuitTime = 30f, HuitTravel = 1.6f;
        private const int HuitN = 22;
        private readonly float[] _ghAt = new float[HuitN];
        private readonly int[] _ghLaneOf = new int[HuitN];
        private readonly int[] _ghDone = new int[HuitN];     // 0 à venir, 1 évitée, 2 prise
        private float _ghLane = 1f, _ghHitAt = -10f, _ghLast;

        private void HuitInit()
        {
            float at = 1f; int prev = -1, same = 0;
            for (int i = 0; i < HuitN; i++)
            {
                int l = _fairRng.Next(3); if (l == prev && ++same >= 2) { l = (l + 1 + _fairRng.Next(2)) % 3; same = 0; } else if (l != prev) same = 0;
                prev = l; _ghLaneOf[i] = l; _ghAt[i] = at; _ghDone[i] = 0; at += Mathf.Lerp(1.4f, 0.85f, i / (float)HuitN);
            }
            _ghLane = 1f; _ghHitAt = -10f; _ghLast = 0f;
        }
        private int HuitScore() { int ok = _ghDone.Count(d => d == 1), seen = _ghDone.Count(d => d > 0); return seen == 0 ? 0 : Mathf.RoundToInt(100f * ok / HuitN); }

        private void HuitBuild(RectTransform world, string hero)
        {
            var hands = new Image[6];
            for (int i = 0; i < 6; i++) hands[i] = ToyPiece(world, "foire_main_ange", 0, 0, 420, 520, 0.5f, 1f);
            Image cart = ToyPiece(_phase, "foire_wagon_" + hero, 0, 620, 1920, 460, 0.5f, 1f);
            Image bang = ToyPiece(_phase, "foire_pif_rouge", -400, 0, 300, 300);
            float t0 = _fairT0;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0, tt = Mathf.Max(0f, t), dt = Mathf.Clamp(tt - _ghLast, 0f, 0.05f); _ghLast = tt;
                float want = _fairMx < 700f ? 0f : _fairMx > 1220f ? 2f : 1f;
                _ghLane = Mathf.MoveTowards(_ghLane, want, dt * 6f);
                if (t >= 0f && !_fairSent)
                {
                    for (int i = 0; i < HuitN; i++)
                    {
                        if (_ghDone[i] != 0 || tt < _ghAt[i] + HuitTravel) continue;
                        bool hit = Mathf.Abs(_ghLane - _ghLaneOf[i]) < 0.55f;
                        _ghDone[i] = hit ? 2 : 1;
                        if (hit) { _ghHitAt = now; Sfx.Play("foire_faux", 0.8f); Sfx.Play("foire_tape", 0.8f); FairBad(960f, 520f, "BAFFE !"); FairShake(28f); }
                        else { Sfx.Varied("foire_vent", 0.5f, 0.1f); FairGood(HuitLane[_ghLaneOf[i]], 420f, 0, _fjCombo >= 4 ? "INTOUCHABLE !" : "ouf"); }
                    }
                    if (_ghDone[HuitN - 1] != 0 || t > HuitTime + 2f) FairSend(HuitScore());
                }
                // la caméra glisse d'une voie à l'autre ; le puits tremble
                float shake = Mathf.Clamp01(1f - (now - _ghHitAt) / 0.4f), camX = (_ghLane - 1f) * -260f;
                world.localScale = Vector3.one * 1.18f;   // le puits déborde un peu : quand la caméra glisse, on ne voit jamais son bord
                world.anchoredPosition = new Vector2(960f + camX * 0.5f + shake * 18f * Mathf.Sin(now * 70f), -540f + 3f * Mathf.Sin(now * 13f));
                int slot = 0;
                for (int i = 0; i < HuitN && slot < 6; i++)
                {
                    float u = (tt - _ghAt[i]) / HuitTravel;
                    if (u < 0f || u > 1.12f || t < 0f) continue;
                    Image h = hands[slot++]; if (h == null) continue;
                    h.enabled = true;
                    float z = Mathf.Lerp(0.05f, 1.15f, u * u);
                    float x = 960f + (HuitLane[_ghLaneOf[i]] - 960f) * z * 1.3f, tip = 400f + 260f * z;
                    FPos(h, x, tip); FScale(h, z * 1.1f, z * 1.1f); FRot(h, 6f * Mathf.Sin(now * 2f + i));
                    h.color = new Color(1f, 1f, 1f, Mathf.Clamp01(u * 3f));
                }
                for (; slot < 6; slot++) if (hands[slot] != null) hands[slot].enabled = false;
                if (cart != null) { FPos(cart, 960f - camX * 0.6f, 1100f + 8f * Mathf.Abs(Mathf.Sin(now * 9f)) + shake * 30f); FRot(cart, (want - _ghLane) * 4f); }
                if (bang != null) { float u = (now - _ghHitAt) / 0.3f; bang.enabled = u >= 0f && u < 1f; FPos(bang, 960f, 500f); FScale(bang, 0.8f + u, 0.8f + u); }
            });
        }

        // ================================================================== LA DISEUSE (les paires de cartes)
        private static readonly float[] CartX = { 600f, 840f, 1080f, 1320f }, CartY = { 290f, 530f, 770f };
        private const float CartTime = 45f;
        private readonly int[] _ctFace = new int[12];
        private readonly bool[] _ctUp = new bool[12], _ctDone = new bool[12];
        private readonly float[] _ctFlip = new float[12];
        private int _ctA, _ctB, _ctPairs;
        private float _ctHide;

        private void CartInit()
        {
            for (int i = 0; i < 12; i++) { _ctFace[i] = i / 2; _ctUp[i] = false; _ctDone[i] = false; _ctFlip[i] = -10f; }
            for (int i = 11; i > 0; i--) { int j = _fairRng.Next(i + 1); int x = _ctFace[i]; _ctFace[i] = _ctFace[j]; _ctFace[j] = x; }
            _ctA = -1; _ctB = -1; _ctPairs = 0; _ctHide = -1f;
        }
        private static readonly string[] CartFaceNames = { "L'ŒIL", "LE FEZ", "LA TERRE PLATE", "LE LÉZARD", "L'AURÉOLE", "LA CORNE" };
        private static string FaceName(int k) => CartFaceNames[Mathf.Clamp(k, 0, 5)];
        private int CartScore() => Mathf.Min(100, _ctPairs * 16 + (_ctPairs == 6 ? 4 : 0));

        private void CartBuild(RectTransform world, string hero)
        {
            var card = new Image[12];
            Sprite back = FSp("foire_carte_dos"); var faces = new Sprite[6];
            for (int k = 0; k < 6; k++) faces[k] = FSp("foire_carte_" + k);
            for (int i = 0; i < 12; i++) card[i] = ToyPiece(world, "foire_carte_dos", CartX[i % 4] - 70f, CartY[i / 4] - 107f, 140, 215);
            Image paw = FairPaw(hero);
            float t0 = _fairT0;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0, tt = Mathf.Max(0f, t);
                if (t >= 0f && !_fairSent)
                {
                    if (_ctHide >= 0f && tt >= _ctHide) { _ctUp[_ctA] = false; _ctUp[_ctB] = false; _ctFlip[_ctA] = tt; _ctFlip[_ctB] = tt; _ctA = -1; _ctB = -1; _ctHide = -1f; Sfx.Play("foire_carte", 0.5f); }
                    if (_fairClick && _ctHide < 0f)
                        for (int i = 0; i < 12; i++)
                        {
                            if (_ctUp[i] || _ctDone[i] || Mathf.Abs(_fairMx - CartX[i % 4]) > 70f || Mathf.Abs(_fairMy - CartY[i / 4]) > 107f) continue;
                            _ctUp[i] = true; _ctFlip[i] = tt; Sfx.Varied("foire_carte", 0.7f, 0.15f);
                            if (_ctA < 0) _ctA = i;
                            else
                            {
                                _ctB = i;
                                if (_ctFace[_ctA] == _ctFace[_ctB]) { _ctDone[_ctA] = _ctDone[_ctB] = true; _ctPairs++; FairGood(CartX[i % 4], CartY[i / 4] - 130f, 16, "PAIRE ! " + FaceName(_ctFace[i])); _ctA = -1; _ctB = -1; }
                                else { _ctHide = tt + 0.85f; FairBad(CartX[i % 4], CartY[i / 4] - 130f, "non…"); }
                            }
                            break;
                        }
                    if (_ctPairs == 6) { FairJackpot(960f, 520f, "LE DESTIN EST LU !"); FairSend(CartScore()); }
                    else if (t > CartTime) FairSend(CartScore());
                }
                for (int i = 0; i < 12; i++)
                {
                    if (card[i] == null) continue;
                    float u = Mathf.Clamp01((tt - _ctFlip[i]) / 0.25f);
                    bool shownUp = u < 0.5f ? !_ctUp[i] : _ctUp[i];
                    card[i].sprite = shownUp ? faces[_ctFace[i]] : back;
                    FScale(card[i], Mathf.Abs(Mathf.Cos(u * Mathf.PI)) * 0.98f + 0.02f, 1f);
                    card[i].color = _ctDone[i] ? new Color(1f, 0.93f, 0.7f, 1f) : Color.white;
                }
                if (paw != null) { FPos(paw, _fairMx, _fairMy + 40f); FRot(paw, (_fairMx - 960f) / 960f * -12f); }
            });
        }

        // ================================================================== LA CHAMBRE 145 (sept erreurs entre deux photos)
        private static readonly Vector2[] ErrPts = { new Vector2(150, 110), new Vector2(460, 70), new Vector2(740, 160), new Vector2(300, 330), new Vector2(700, 400), new Vector2(820, 460), new Vector2(170, 520) };
        private const float ErrAx = 40f, ErrBx = 980f, ErrTop = 210f, ErrW = 900f, ErrH = 620f, ErrTime = 40f;
        private readonly bool[] _erGot = new bool[7];
        private int _erFound, _erWrong;
        private float _erMissAt = -10f, _erMissX, _erMissY;

        private void ErrInit() { for (int i = 0; i < 7; i++) _erGot[i] = false; _erFound = 0; _erWrong = 0; _erMissAt = -10f; }
        private static readonly string[] ErrWhat = { "IL REGARDE !", "13 HEURES ?!", "LAMPE VERTE", "UN ŒIL !", "UNE QUEUE !", "DES DENTS !", "RENVERSÉE" };
        private int ErrScore() => Mathf.Clamp(Mathf.RoundToInt(_erFound * 100f / 7f) - 5 * _erWrong, 0, 100);

        private void ErrBuild(RectTransform world, string hero)
        {
            ToyPiece(world, "foire_erreurs_a", ErrAx, ErrTop, ErrW, ErrH, 0f, 0f);
            ToyPiece(world, "foire_erreurs_b", ErrBx, ErrTop, ErrW, ErrH, 0f, 0f);
            var marks = new Image[14];
            for (int i = 0; i < 7; i++) { marks[i] = ToyPiece(world, "foire_rond", ErrAx + ErrPts[i].x - 60f, ErrTop + ErrPts[i].y - 60f, 120, 120); marks[7 + i] = ToyPiece(world, "foire_rond", ErrBx + ErrPts[i].x - 60f, ErrTop + ErrPts[i].y - 60f, 120, 120); }
            Image miss = ToyPiece(world, "foire_pif_rouge", -400, 0, 110, 110);
            Image paw = FairPaw(hero);
            float t0 = _fairT0;
            var gotAt = new float[7];
            for (int i = 0; i < 7; i++) gotAt[i] = _erGot[i] ? -10f : 1e9f;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0;
                if (t >= 0f && !_fairSent)
                {
                    if (_fairClick && _fairMy >= ErrTop && _fairMy <= ErrTop + ErrH)
                    {
                        float lx = _fairMx >= ErrAx && _fairMx <= ErrAx + ErrW ? _fairMx - ErrAx : _fairMx >= ErrBx && _fairMx <= ErrBx + ErrW ? _fairMx - ErrBx : -1f;
                        if (lx >= 0f)
                        {
                            int got = -1; Vector2 p = new Vector2(lx, _fairMy - ErrTop);
                            for (int i = 0; i < 7; i++) if (!_erGot[i] && (ErrPts[i] - p).sqrMagnitude < 58f * 58f) { got = i; break; }
                            if (got >= 0) { _erGot[got] = true; _erFound++; gotAt[got] = now; FairGood(_fairMx, _fairMy - 70f, 14, ErrWhat[got]); }
                            else if (!Enumerable.Range(0, 7).Any(i => _erGot[i] && (ErrPts[i] - p).sqrMagnitude < 58f * 58f)) { _erWrong++; _erMissAt = now; _erMissX = _fairMx; _erMissY = _fairMy; Sfx.Play("foire_faux", 0.6f); FairBad(_fairMx, _fairMy - 60f, "RIEN ICI −5"); }
                        }
                    }
                    if (_erFound >= 7) { FairJackpot(960f, 520f, "LES SEPT !"); FairSend(ErrScore()); }
                    else if (t > ErrTime) FairSend(ErrScore());
                }
                for (int i = 0; i < 7; i++)
                {
                    float u = Mathf.Clamp01((now - gotAt[i]) / 0.25f), s = 1.4f - 0.4f * u;
                    if (marks[i] != null) { marks[i].enabled = _erGot[i]; FScale(marks[i], s, s); }
                    if (marks[7 + i] != null) { marks[7 + i].enabled = _erGot[i]; FScale(marks[7 + i], s, s); }
                }
                if (miss != null) { float u = (now - _erMissAt) / 0.3f; miss.enabled = u >= 0f && u < 1f; FPos(miss, _erMissX, _erMissY); }
                if (paw != null) { FPos(paw, _fairMx, _fairMy + 40f); FRot(paw, (_fairMx - 960f) / 960f * -12f); }
            });
        }

        // ================================================================== LE LANCER DE CORNES (un cerceau sur une corne)
        private static readonly float[] CornRowY = { 360f, 520f, 700f }, CornRowS = { 0.62f, 0.8f, 1f };
        private static readonly int[] CornRowPts = { 15, 10, 5 };
        private static readonly float[][] CornRowX = { new[] { 640f, 800f, 960f, 1120f, 1280f }, new[] { 600f, 840f, 1080f, 1320f }, new[] { 560f, 960f, 1360f } };
        private int _cnRings;
        private bool _cnCharging, _cnFlying;
        private float _cnChargeAt, _cnFlyAt, _cnTx, _cnTy, _cnPow, _cnMissAt = -10f, _cnLast = -10f;
        private readonly List<Vector3> _cnOn = new List<Vector3>();     // les cerceaux posés : (x, y de la pointe, échelle)

        private void CornInit() { _cnRings = 8; _cnCharging = false; _cnFlying = false; _cnOn.Clear(); _cnMissAt = -10f; _cnLast = -10f; }
        private static float CornDepth(float y) => Mathf.Lerp(1.1f, 0.55f, Mathf.InverseLerp(820f, 280f, y));

        private void CornBuild(RectTransform world, string hero)
        {
            var on = new Image[8];
            for (int i = 0; i < 8; i++) { on[i] = ToyPiece(world, "foire_cerceau", -400, 0, 200, 80); if (on[i] != null) on[i].enabled = false; }
            Image ring = ToyPiece(world, "foire_cerceau", -400, 0, 200, 80);
            Image gaugeBack = FairBox(_phase, 60, 760, 40, 220, new Color(0.05f, 0.03f, 0.06f, 0.7f), "Jauge");
            Image gauge = FairBox(_phase, 66, 766, 28, 208, UiKit.Ochre, "Force");
            gauge.rectTransform.pivot = new Vector2(0.5f, 0f); gauge.rectTransform.anchoredPosition = new Vector2(80f, -974f);
            Image paw = FairPaw(hero);
            Image held = ToyPiece(_phase, "foire_cerceau", 0, 0, 200, 80);
            float t0 = _fairT0;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0, tt = Mathf.Max(0f, t);
                float pow = _cnCharging ? PingPong01((tt - _cnChargeAt) * 0.9f) : 0f;
                if (t >= 0f && !_fairSent)
                {
                    if (!_cnFlying && _cnRings > 0)
                    {
                        if (!_cnCharging && (_fairHeld || _fairClick)) { _cnCharging = true; _cnChargeAt = tt; }
                        else if (_cnCharging && !_fairHeld)
                        {
                            _cnCharging = false; _cnFlying = true; _cnFlyAt = tt; _cnPow = pow; _cnRings--; _cnLast = tt;
                            _cnTx = _fairMx; _cnTy = Mathf.Lerp(950f, 250f, pow); Sfx.Play("foire_lancer", 0.7f);
                        }
                    }
                    if (_cnFlying && tt - _cnFlyAt >= 0.65f)
                    {
                        _cnFlying = false; bool hit = false;
                        for (int r = 0; r < 3 && !hit; r++)
                        {
                            float s = CornRowS[r], tip = CornRowY[r] - 80f * s;
                            if (Mathf.Abs(_cnTy - tip) > 46f * s) continue;
                            foreach (float x in CornRowX[r])
                                if (Mathf.Abs(_cnTx - x) < 38f * s) { _fairPoints += CornRowPts[r]; _cnOn.Add(new Vector3(x, tip + 30f * s, s)); hit = true; Sfx.Play("foire_anneau", 0.8f); if (r == 0) FairJackpot(x, tip - 80f, "TOUT AU FOND ! +15"); else FairGood(x, tip - 60f, CornRowPts[r], r == 1 ? "ENCORNÉ ! +10" : "+5"); break; }
                        }
                        if (!hit) { _cnMissAt = tt; Sfx.Varied("foire_bois", 0.5f, 0.1f); FairBad(_cnTx, _cnTy - 60f, _cnPow > 0.97f ? "TROP FORT" : _cnPow < 0.12f ? "TROP MOU" : "CLONK"); }
                    }
                    if ((_cnRings == 0 && !_cnFlying && tt - _cnLast > 1.4f) || t > 50f) FairSend(Mathf.Clamp(_fairPoints, 0, 100));
                }
                for (int i = 0; i < on.Length; i++)
                {
                    if (on[i] == null) continue;
                    on[i].enabled = i < _cnOn.Count;
                    if (on[i].enabled) { Vector3 o = _cnOn[i]; FPos(on[i], o.x, o.y); FScale(on[i], o.z * 0.85f, o.z * 0.85f); }
                }
                if (ring != null)
                {
                    float u = (tt - _cnFlyAt) / 0.65f, miss = tt - _cnMissAt;
                    ring.enabled = (_cnFlying && u >= 0f && u <= 1f) || (miss >= 0f && miss < 0.5f);
                    if (_cnFlying)
                    {
                        float sx = 960f + (_cnTx - 960f) * 0.4f, x = Mathf.Lerp(sx, _cnTx, u), y = Mathf.Lerp(980f, _cnTy, u) - Mathf.Sin(u * Mathf.PI) * (120f + 260f * _cnPow);
                        float s = Mathf.Lerp(1.3f, CornDepth(_cnTy), u);
                        FPos(ring, x, y); FScale(ring, s, s); FRot(ring, Mathf.Sin(u * 12f) * 10f);
                    }
                    else if (miss >= 0f && miss < 0.5f) { float s = CornDepth(_cnTy); FPos(ring, _cnTx, _cnTy + miss * 220f); FScale(ring, s, s); ring.color = new Color(1f, 1f, 1f, 1f - miss * 2f); }
                    if (_cnFlying) ring.color = Color.white;
                }
                if (gauge != null) gauge.rectTransform.sizeDelta = new Vector2(28f, 208f * pow);
                if (gaugeBack != null) { gaugeBack.enabled = _cnCharging; gauge.enabled = _cnCharging; }   // la jauge ne se montre que pendant qu'on tient
                float pull = _cnCharging ? pow : 0f;
                float px = 1500f + (_fairMx - 960f) * 0.12f, py = 930f + pull * 90f + 5f * Mathf.Sin(now * 1.7f);
                if (paw != null) { FPos(paw, px, py); FRot(paw, (_fairMx - 960f) / 960f * -14f); }
                if (held != null) { held.enabled = _cnRings > 0 && !_cnFlying; FPos(held, px, py - 30f); FScale(held, 1.2f, 1.2f); }
            });
        }

        // ================================================================== LA PINCE (une machine à pince ; trois essais)
        private const float PinceRail = 190f, PinceFloor = 830f, PinceChute = 480f, PinceMin = 640f, PinceMax = 1520f;
        private static readonly float[] PinceLotX = { 700f, 900f, 1100f, 1300f, 1460f, 820f, 1200f };
        private static readonly int[] PinceLotKind = { 0, 2, 3, 1, 4, 1, 2 }, PinceLotPts = { 20, 25, 40, 30, 15 };
        private static readonly string[] PinceLotName = { "UNE ÂME", "UN BOCAL DE DENTS", "LE DIABLE EN PELUCHE", "UNE AURÉOLE", "UN ŒIL" };
        private static readonly float[] PinceSlip = { 0.15f, 0.2f, 0.45f, 0.3f, 0.1f };
        private readonly bool[] _pzTaken = new bool[7];
        private int _pzTries, _pzState, _pzGrab, _pzCaught;   // état : 0 bouge, 1 descend, 2 ferme, 3 monte, 4 va au trou, 5 lâche
        private float _pzX, _pzV, _pzAt, _pzLast, _pzSlipAt, _pzFrom;
        private bool _pzSlip;

        private void PinceInit() { for (int i = 0; i < 7; i++) _pzTaken[i] = false; _pzTries = 3; _pzState = 0; _pzGrab = -1; _pzCaught = 0; _pzX = 1000f; _pzV = 0f; _pzAt = 0f; _pzLast = 0f; _pzSlip = false; _pzSlipAt = 0.5f; }
        private static float PinceLotY(int i) => PinceFloor - 90f - (i >= 5 ? 70f : 0f);

        private void PinceBuild(RectTransform world, string hero)
        {
            var lots = new Image[7];
            for (int i = 6; i >= 0; i--) lots[i] = ToyPiece(world, "foire_lot_" + PinceLotKind[i], PinceLotX[i] - 90f, PinceLotY(i) - 90f, 180, 180);
            Image cable = FairRod(world, UiKit.Ink, 5f, "Câble");
            Image claw = ToyPiece(world, "foire_pince_ouverte", 0, 0, 220, 260, 0.5f, 0f);
            Sprite sOpen = FSp("foire_pince_ouverte"), sShut = FSp("foire_pince_fermee");
            Image paw = FairPaw(hero);
            float t0 = _fairT0;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = now - t0, tt = Mathf.Max(0f, t), dt = Mathf.Clamp(tt - _pzLast, 0f, 0.05f); _pzLast = tt;
                float clawY = 300f, u = tt - _pzAt;
                const float down = 1.1f, close = 0.4f, up = 1f, carry = 1.2f;
                float low = PinceFloor - 230f;
                if (t >= 0f && !_fairSent)
                {
                    if (_pzState == 0)
                    {
                        float target = Mathf.Clamp(_fairMx, PinceMin, PinceMax);
                        _pzV += (target - _pzX) * 7f * dt; _pzV *= Mathf.Exp(-3.5f * dt); _pzX += _pzV * dt;
                        if (_fairClick && _pzTries > 0) { _pzState = 1; _pzAt = tt; Sfx.Play("foire_pince", 0.6f); }
                    }
                    else if (_pzState == 1 && u >= down) { _pzState = 2; _pzAt = tt; Sfx.Play("foire_gobelet", 0.5f, 1.4f); }
                    else if (_pzState == 2 && u >= close)
                    {
                        int best = -1; float bd = 80f;
                        for (int i = 0; i < 7; i++) { if (_pzTaken[i]) continue; float d = Mathf.Abs(PinceLotX[i] - _pzX) + (i >= 5 ? 20f : 0f); if (d < bd) { bd = d; best = i; } }
                        _pzGrab = best; _pzSlip = best >= 0 && FRand < PinceSlip[PinceLotKind[best]] + bd / 400f; _pzSlipAt = 0.3f + FRand * 0.5f;
                        if (best >= 0) _pzTaken[best] = true;
                        _pzState = 3; _pzAt = tt; Sfx.Play("foire_pince", 0.6f);
                    }
                    else if (_pzState == 3)
                    {
                        if (_pzGrab >= 0 && _pzSlip && u >= _pzSlipAt) { _pzTaken[_pzGrab] = false; _pzGrab = -1; Sfx.Play("foire_rate", 0.6f); FairBad(_pzX, clawY + 120f, "IL GLISSE… (évidemment)"); }
                        if (u >= up) { _pzState = 4; _pzAt = tt; _pzFrom = _pzX; _pzV = 0f; }
                    }
                    else if (_pzState == 4) { _pzX = Mathf.Lerp(_pzFrom, PinceChute, Mathf.SmoothStep(0f, 1f, u / carry)); if (u >= carry) { _pzState = 5; _pzAt = tt; } }
                    else if (_pzState == 5 && u >= 0.8f)
                    {
                        if (_pzGrab >= 0) { _fairPoints += PinceLotPts[PinceLotKind[_pzGrab]]; _pzCaught++; FairJackpot(PinceChute + 60f, 700f, PinceLotName[PinceLotKind[_pzGrab]] + " ! +" + PinceLotPts[PinceLotKind[_pzGrab]]); }
                        else FairBad(PinceChute + 60f, 700f, "RIEN. LA PINCE EST MOLLE.");
                        _pzGrab = -1; _pzTries--; _pzState = 0; _pzAt = tt; _pzV = 0f;
                        if (_pzTries <= 0) FairSend(Mathf.Clamp(_fairPoints + (_pzCaught == 3 ? 5 : 0), 0, 100));
                    }
                }
                if (_pzState == 1) clawY = Mathf.Lerp(300f, low, u / down);
                else if (_pzState == 2) clawY = low;
                else if (_pzState == 3) clawY = Mathf.Lerp(low, 300f, u / up);
                bool shut = _pzState >= 2 && !(_pzState == 5 && u > 0.15f);
                if (claw != null) { claw.sprite = shut ? sShut : sOpen; FPos(claw, _pzX, clawY); FRot(claw, _pzState == 0 ? -_pzV * 0.02f : 0f); }
                FRodSet(cable, _pzX, clawY + 4f, _pzX, PinceRail);
                for (int i = 0; i < 7; i++)
                {
                    if (lots[i] == null) continue;
                    if (i == _pzGrab && _pzState >= 3)
                    {
                        float y = clawY + 230f;
                        if (_pzState == 5) y = Mathf.Lerp(clawY + 230f, 1150f, Mathf.Clamp01(u / 0.6f) * Mathf.Clamp01(u / 0.6f));
                        FPos(lots[i], _pzX - 90f, y - 90f); lots[i].enabled = y < 1100f;
                    }
                    else { lots[i].enabled = !_pzTaken[i]; FPos(lots[i], PinceLotX[i] - 90f, PinceLotY(i) - 90f); }
                    lots[i].rectTransform.pivot = new Vector2(0f, 1f);
                }
                if (paw != null) { FPos(paw, 1520f + Mathf.Clamp(_pzV * 0.04f, -40f, 40f), 960f + (_pzState == 1 && u < 0.15f ? 30f : 0f)); FRot(paw, -10f + Mathf.Clamp(_pzV * 0.01f, -15f, 15f)); }
            });
        }
    }
}
