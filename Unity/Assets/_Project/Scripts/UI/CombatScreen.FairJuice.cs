using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Ce qui rend les vingt stands de la Fête foraine nerveux et drôles (Loïc, 21 déc. : « certains jeux ne sont pas amusants, fais beaucoup fun ») :
    /// les points qui jaillissent du coup, les combos qui montent (le son monte avec), l'écran qui tremble, une pluie de dents sur les beaux coups,
    /// et le Diable qui commente en direct, méchamment. Chaque jeu appelle FairGood / FairBad / FairTaunt à ses moments ; tout le reste se fait ici.
    /// Les pièces sont créées une fois par écran (FairJuiceBuild, après le jeu et avant les paupières) puis recyclées.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const int FjPops = 8, FjTeeth = 14;
        private readonly float[] _fjPopAt = new float[FjPops], _fjPopX = new float[FjPops], _fjPopY = new float[FjPops];
        private readonly string[] _fjPopText = new string[FjPops];
        private readonly Color[] _fjPopCol = new Color[FjPops];
        private readonly float[] _fjTAt = new float[FjTeeth], _fjTX = new float[FjTeeth], _fjTY = new float[FjTeeth], _fjTVx = new float[FjTeeth], _fjTVy = new float[FjTeeth], _fjTSpin = new float[FjTeeth];
        private int _fjPopNext, _fjToothNext, _fjCombo, _fjBest;
        private float _fjShakeAt = -10f, _fjShakeAmp, _fjSayAt = -10f, _fjSayLock = -10f;
        private string _fjSay = "";
        private Vector2 _fjLastOff;

        /// <summary>Le Diable, en direct. Il parle au début, quand on rate, quand on enchaîne, et parfois pour rien.</summary>
        private static readonly string[] FjStart = { "Allez, amuse-moi.", "Je parie une dent que tu rates.", "Montre-moi tes petites pattes.", "Le dernier a pleuré. Fais mieux.", "Ça porte malheur de gagner, tu sais." };
        private static readonly string[] FjMiss = { "Ha !", "Pathétique.", "Ma grand-mère vise mieux. Elle est morte.", "Oh non. Enfin si.", "Tu le fais exprès ?", "Je l'ai noté.", "Encore !", "Délicieux.", "Raté. J'adore.", "On va le dire à la table." };
        private static readonly string[] FjHit = { "Pas mal…", "Hm.", "Chance.", "Tu triches ?", "Ne t'habitue pas.", "Bon. D'accord." };
        private static readonly string[] FjCombo = { "Il est en feu !", "Arrête, tu me ruines !", "QUI T'A APPRIS ÇA ?", "Je vais devoir tricher.", "Insolent !" };
        private static readonly string[] FjLate = { "Plus vite.", "Le temps file. Comme ta vie.", "Tic. Tac.", "Je m'ennuie." };

        /// <summary>Où le Diable parle, stand par stand (x, y, largeur) : jamais sur une cible, un reflet ou une carte à retourner.
        /// Sans ligne ici, la bulle se pose en haut à droite, sur le mur.</summary>
        private static readonly Dictionary<string, Vector3> FjPlaces = new Dictionary<string, Vector3>
        {
            { "tir", new Vector3(1120f, 96f, 540f) },         // au-dessus du panneau des yeux
            { "tape", new Vector3(1410f, 236f, 460f) },       // à droite des trous
            { "glaces", new Vector3(60f, 890f, 560f) },       // au sol, sous les miroirs
            { "peche", new Vector3(580f, 236f, 540f) },       // sur le carrelage, entre le rideau et le robinet
            { "chamboule", new Vector3(1290f, 142f, 560f) },  // au-dessus de la tringle
            { "ballons", new Vector3(1285f, 68f, 400f) },     // au-dessus du liège : les ballons montent depuis le comptoir
            { "plateau", new Vector3(1290f, 128f, 560f) },    // au plafond du couloir
            { "grandhuit", new Vector3(1290f, 128f, 560f) },  // dans le noir, au-dessus de la voie
            { "cartes", new Vector3(1410f, 236f, 460f) },     // à droite des cartes, au-dessus de la boule
            { "erreurs", new Vector3(60f, 890f, 560f) },      // sous les deux chambres
            { "cornes", new Vector3(1330f, 188f, 560f) }      // au-dessus des têtes
        };
        private static readonly Vector3 FjPlace = new Vector3(1290f, 236f, 560f);
        private const float FjBubbleH = 74f;
        private Vector3 FairBubbleAt() => FjPlaces.TryGetValue(_fairId ?? "", out Vector3 at) ? at : FjPlace;

        /// <summary>Tests : le Diable parle tout de suite (sa plus longue moquerie) ; la place de sa bulle à l'écran.</summary>
        public void DebugFairTaunt() => FairTaunt(new[] { FjMiss[2] }, true);
        public Rect DebugFairBubble { get { Vector3 b = FairBubbleAt(); return new Rect(b.x, b.y, b.z, FjBubbleH); } }

        private void FairJuiceReset()
        {
            for (int i = 0; i < FjPops; i++) _fjPopAt[i] = -10f;
            for (int i = 0; i < FjTeeth; i++) _fjTAt[i] = -10f;
            _fjCombo = 0; _fjBest = 0; _fjShakeAt = -10f; _fjSayAt = -10f; _fjSayLock = -10f; _fjSay = ""; _fjLastOff = Vector2.zero;
        }

        /// <summary>Un bon coup : les points jaillissent, le combo monte (le son monte avec), l'écran tressaute ; au-delà de 3 d'affilée, pluie de dents.</summary>
        private void FairGood(float x, float y, int pts, string word = null)
        {
            _fjCombo++; _fjBest = Math.Max(_fjBest, _fjCombo);
            string txt = word ?? (pts > 0 ? "+" + pts : "OUI");
            if (_fjCombo >= 3) txt += "\n<size=60%>COMBO ×" + _fjCombo + "</size>";
            FairPop(x, y, txt, _fjCombo >= 3 ? UiKit.Ochre : UiKit.Cream);
            Sfx.Play("foire_juste", 0.35f, Mathf.Min(2f, 0.9f + 0.08f * _fjCombo));
            FairShake(4f + Mathf.Min(10f, _fjCombo * 1.5f));
            if (_fjCombo >= 3 && _fjCombo % 2 == 1) FairTeeth(x, y, 4 + Mathf.Min(8, _fjCombo));
            if (_fjCombo == 4 || _fjCombo == 8) FairTaunt(FjCombo, true);
            else if (_fjCombo == 1 && _fairRng.Next(4) == 0) FairTaunt(FjHit);
        }

        /// <summary>Un raté : le mot en rouge, le combo cassé, l'écran tremble fort, le Diable se moque.</summary>
        private void FairBad(float x, float y, string word = "RATÉ")
        {
            bool broke = _fjCombo >= 3;
            _fjCombo = 0;
            FairPop(x, y, broke ? word + "\n<size=60%>combo perdu</size>" : word, new Color(0.93f, 0.33f, 0.28f, 1f));
            FairShake(broke ? 22f : 14f);
            if (broke || _fairRng.Next(3) == 0) FairTaunt(FjMiss, broke);
        }

        /// <summary>Un très beau coup (le jackpot d'un stand) : gros mot doré, grosse pluie de dents.</summary>
        private void FairJackpot(float x, float y, string word)
        {
            FairPop(x, y, word, UiKit.Ochre); FairTeeth(x, y, FjTeeth); FairShake(18f);
            Sfx.Play("foire_or", 0.8f);
        }

        private void FairPop(float x, float y, string text, Color c)
        {
            int i = _fjPopNext; _fjPopNext = (_fjPopNext + 1) % FjPops;
            // la moitié de la ligne la plus longue (24 px par signe) : « HORS TEMPO » sortait à gauche au départ des escargots (24 décembre)
            string first = text.Split('\n')[0];
            float half = Mathf.Min(900f, first.Length * 24f + 30f);
            _fjPopAt[i] = Now; _fjPopX[i] = Mathf.Clamp(x, half, StageW - half); _fjPopY[i] = Mathf.Clamp(y, 160f, 900f); _fjPopText[i] = text; _fjPopCol[i] = c;
        }

        private void FairShake(float amp) { if (Now - _fjShakeAt > 0.25f || amp > _fjShakeAmp) { _fjShakeAt = Now; _fjShakeAmp = amp; } }

        private void FairTeeth(float x, float y, int n)
        {
            for (int k = 0; k < n; k++)
            {
                int i = _fjToothNext; _fjToothNext = (_fjToothNext + 1) % FjTeeth;
                float a = (float)(_fairRng.NextDouble() * Math.PI * 2.0), v = 380f + (float)_fairRng.NextDouble() * 520f;
                _fjTAt[i] = Now; _fjTX[i] = x; _fjTY[i] = y; _fjTVx[i] = Mathf.Cos(a) * v; _fjTVy[i] = -Mathf.Abs(Mathf.Sin(a)) * v - 250f; _fjTSpin[i] = ((float)_fairRng.NextDouble() - 0.5f) * 1400f;
            }
            Sfx.Play("foire_dent", 0.5f, 1.1f);
        }

        /// <summary>Le Diable parle (une phrase tirée de la liste) ; il se tait au moins 2,5 s entre deux phrases, sauf si c'est important.</summary>
        private void FairTaunt(string[] pool, bool force = false)
        {
            if (!force && Now < _fjSayLock) return;
            _fjSay = pool[_fairRng.Next(pool.Length)]; _fjSayAt = Now; _fjSayLock = Now + 2.5f;
            Sfx.Play("foire_bouh", 0.25f, 1.6f + (float)_fairRng.NextDouble() * 0.3f);
        }

        /// <summary>Les pièces : les éclats de points, les dents qui volent, la bulle du Diable. Posées au-dessus du jeu, sous les paupières.</summary>
        private void FairJuiceBuild(RectTransform world)
        {
            var pops = new TextMeshProUGUI[FjPops];
            for (int i = 0; i < FjPops; i++) { pops[i] = FairTxt(_phase, "", 0, 0, 420, 140, 58, UiKit.Cream); pops[i].raycastTarget = false; pops[i].textWrappingMode = TextWrappingModes.NoWrap; /* « 13 HEURES ?! » tient sur une ligne */ pops[i].rectTransform.pivot = new Vector2(0.5f, 0.5f); InkHalo.Add(pops[i], 4f, new Color32(20, 12, 20, 255)); }
            var teeth = new Image[FjTeeth];
            for (int i = 0; i < FjTeeth; i++) { teeth[i] = ToyPiece(_phase, "foire_dent", -400, 0, 40, 50); if (teeth[i] != null) teeth[i].enabled = false; }
            // la bulle du Diable, à la place libre de ce stand (FjPlaces)
            Vector3 place = FairBubbleAt();
            Image bubble = FairBox(_phase, place.x, place.y, place.z, FjBubbleH, new Color(0.07f, 0.04f, 0.08f, 0.9f), "Bulle du Diable");
            Image horn = FairBox(_phase, place.x, place.y, 8, FjBubbleH, UiKit.Red, "Bord de la bulle");
            TextMeshProUGUI say = FairTxt(_phase, "", place.x + 22f, place.y + 2f, place.z - 30f, FjBubbleH - 4f, 28, UiKit.Cream, false, TextAlignmentOptions.MidlineLeft);
            say.fontStyle = FontStyles.Italic;
            if (_fjSayAt < -5f && _fjSay.Length == 0) { _fjSay = FjStart[_fairRng.Next(FjStart.Length)]; _fjSayAt = _fairT0 - 0.6f; _fjSayLock = _fairT0 + 3f; }
            float t0 = _fairT0, lateAt = t0 + 14f;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                // l'écran tremble (en plus de ce que le jeu fait de sa scène)
                Vector2 off = Vector2.zero;
                float u = (now - _fjShakeAt) / 0.32f;
                if (u >= 0f && u < 1f) { float a = _fjShakeAmp * (1f - u) * (1f - u); off = new Vector2(Mathf.Sin(now * 83f) * a, Mathf.Cos(now * 71f) * a * 0.7f); }
                world.anchoredPosition += off - _fjLastOff; _fjLastOff = off;
                for (int i = 0; i < FjPops; i++)
                {
                    TextMeshProUGUI p = pops[i]; if (p == null) continue;
                    float k = (now - _fjPopAt[i]) / 0.9f;
                    if (k < 0f || k >= 1f) { if (p.text.Length > 0) p.text = ""; continue; }
                    if (p.text != _fjPopText[i]) p.text = _fjPopText[i];
                    // ça jaillit gros, ça rebondit, ça monte et ça s'efface
                    float pop = k < 0.12f ? Mathf.Lerp(0.3f, 1.35f, k / 0.12f) : k < 0.25f ? Mathf.Lerp(1.35f, 1f, (k - 0.12f) / 0.13f) : 1f;
                    p.rectTransform.anchoredPosition = new Vector2(_fjPopX[i], -(_fjPopY[i] - 90f * k - 40f));
                    p.rectTransform.localScale = Vector3.one * pop; p.rectTransform.localEulerAngles = new Vector3(0, 0, (i % 2 == 0 ? 6f : -6f) * (1f - k));
                    Color c = _fjPopCol[i]; c.a = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f; p.color = c;
                }
                for (int i = 0; i < FjTeeth; i++)
                {
                    Image im = teeth[i]; if (im == null) continue;
                    float d = now - _fjTAt[i];
                    im.enabled = d >= 0f && d < 1.4f;
                    if (!im.enabled) continue;
                    FPos(im, _fjTX[i] + _fjTVx[i] * d, _fjTY[i] + _fjTVy[i] * d + 1100f * d * d); FRot(im, _fjTSpin[i] * d);
                }
                // le Diable s'impatiente si on traîne
                if (now > lateAt && !_fairSent && now - _fjSayAt > 6f) { lateAt = now + 9f; FairTaunt(FjLate); }
                float s = now - _fjSayAt; bool on = _fjSay.Length > 0 && s >= 0f && s < 2.4f && !_fairSent;
                if (bubble != null) { bubble.enabled = on; horn.enabled = on; float pk = Mathf.Clamp01(s / 0.12f); bubble.rectTransform.localScale = new Vector3(1f, on ? 0.6f + 0.4f * pk : 1f, 1f); }
                if (say != null)
                {
                    // la phrase s'écrit lettre à lettre : posée entière (un début de phrase n'est dans aucune table de langue), puis découverte
                    string want = on ? _fjSay : "";
                    if (say.text != want) say.text = want;
                    say.maxVisibleCharacters = on ? Mathf.FloorToInt(s * 40f) + 1 : 0;
                }
            });
        }
    }
}
