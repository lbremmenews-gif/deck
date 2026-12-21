using System.Collections.Generic;
using Deck.Authority;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// L'ambiance des écrans hors combat (demande de Loïc du 10 décembre : « travaille sur l'ambiance des menus hors combat »).
    /// Ces écrans sont les pages du livre de l'intro ; on le lit à la bougie :
    ///  - la page tourne quand on passe d'un écran du livre à un autre (un bruit de papier, une page qui se rabat vers la gauche) ;
    ///  - une lueur chaude assombrit à peine les bords du livre et respire comme une flamme ;
    ///  - quelques grains de poussière flottent dans la lumière ;
    ///  - les jouets des décors (CombatScreen.Toys.cs) bougent seuls de temps en temps : un cadre qui penche, des yeux au carreau,
    ///    une applique qui saute, le sablier qui se retourne. Certains font leur bruit, tout bas.
    /// Rien ici ne prend un clic ni ne change la partie. Tout est calculé depuis l'heure (Now) : un écran redessiné en plein mouvement
    /// le reprend où il en était. Les images viennent de Docs/maquette-vfx/livrekit.js (Resources/Decors/livre_lueur, livre_ombre) ;
    /// sans elles, l'effet correspondant n'existe pas.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Faux : ni page qui tourne, ni lueur, ni poussière, ni jouets qui bougent seuls (pour une capture nette ou un test).</summary>
        public static bool AmbienceOn = true;
        /// <summary>Pour le test : pages tournées, jouets partis seuls, et si la lueur du livre est posée sur l'écran.</summary>
        public int DebugPageTurns, DebugIdleToys;
        public bool DebugBookLight;

        private const float PageTurnTime = 0.6f;
        private string _bookPage = "";
        private float _bookTurnAt = -100f;

        /// <summary>Les jouets de l'écran qui peuvent bouger seuls, et le bruit de chacun (remplis par ToyAnim et ToyHit, vidés à chaque dessin).</summary>
        private readonly List<string> _idleToys = new List<string>();
        private readonly Dictionary<string, (string sound, float volume)> _toySound = new Dictionary<string, (string sound, float volume)>();
        private float _idleNext = -100f;
        private string _idleLast = "";

        /// <summary>Les bruits qu'un jouet peut faire tout seul, tout bas : ceux d'une pièce vide. Ni sonnette, ni marteau, ni murmure (c'est la voix du possédé).</summary>
        private static readonly HashSet<string> IdleSounds = new HashSet<string> { "plume", "feuilles", "cadre", "verre", "paupiere", "carte_pioche", "neon", "cles" };

        /// <summary>Les mouvements qui peuvent partir seuls. Pas la flamme (la souffler éteint l'écran), ni la sonnette, ni le marteau.</summary>
        private static bool IdleMove(ToyMove m)
            => m == ToyMove.Swing || m == ToyMove.Shake || m == ToyMove.Blink || m == ToyMove.Peek || m == ToyMove.Glow || m == ToyMove.Flicker || m == ToyMove.Flip;

        /// <summary>
        /// La page du livre où l'on est, ou vide si l'écran n'est pas dans le livre (hôtel, récompenses, fin de partie).
        /// Toute la marche sur la carte d'un étage est une même page ; un autre étage, un autre événement : une autre page.
        /// </summary>
        private static string BookPageKey(PlayerView v, F.FlowView f)
        {
            if (v == null || f == null || v.over) return "";
            var phase = (F.FlowPhase)f.phase;
            switch (phase)
            {
                case F.FlowPhase.Event: return "Event/" + (f.evt != null ? f.evt.id + "/" + f.evt.stage : "");
                case F.FlowPhase.Tribunal:
                case F.FlowPhase.Trial:
                case F.FlowPhase.Vigil:
                case F.FlowPhase.Council:
                case F.FlowPhase.Bag: return phase.ToString();
                case F.FlowPhase.GrandMap:
                case F.FlowPhase.Election:
                case F.FlowPhase.Lantern:
                case F.FlowPhase.Place:
                case F.FlowPhase.MapInfo: return "Carte/" + (f.grid != null ? f.grid.floor : 0);
            }
            return "";
        }

        /// <summary>Posé en dernier sur l'écran hors combat qui vient d'être dessiné (DrawFlowPhase) : tout ce qui suit passe par-dessus lui.</summary>
        private void Ambience(PlayerView v)
        {
            DebugBookLight = false;
            string key = v != null && v.hasFlow ? BookPageKey(v, v.flow) : "";
            if (AmbienceOn && key.Length > 0 && !(DebugBackroomsRoom && key.StartsWith("Event/backrooms/0")) && !(DebugSceneOn && key.StartsWith("Event/" + DebugSceneId + "/0")) && !(DebugChristOn && key.StartsWith("Carte/"))) // Les Backrooms ne sont plus le livre : ni bougie, ni poussière, ni page qui tourne
            {
                BookLight();
                BookDust();
                if (key != _bookPage)
                {
                    _bookTurnAt = Now;
                    DebugPageTurns++;
                    Sfx.Varied("feuilles", 0.5f, 0.05f);
                }
                PageTurn();
            }
            _bookPage = key;
            if (AmbienceOn) IdleToys();
        }

        /// <summary>Une image de Resources/Decors posée sur tout l'écran, qui ne prend pas les clics. Null si elle manque.</summary>
        private RawImage BookTex(string decor, string name)
        {
            Texture2D t = DecorTex(decor);
            if (t == null) t = GreyboxArt.Extra("Decors/" + decor);
            if (t == null) return null;
            RectTransform rt = UiKit.Rect(name, _phase);
            var ri = rt.gameObject.AddComponent<RawImage>();
            ri.texture = t;
            ri.color = Color.white;
            ri.raycastTarget = false;
            PlaceTL(rt, 0, 0, StageW, StageH);
            return ri;
        }

        /// <summary>La lueur de la bougie : les bords du livre à peine plus sombres et plus chauds, et qui respirent.</summary>
        private void BookLight()
        {
            RawImage glow = BookTex("livre_lueur", "Lueur de la bougie");
            if (glow == null) return;
            DebugBookLight = true;
            System.Action<float> pose = now =>
            {
                if (glow == null) return;
                float a = 0.8f + 0.12f * Mathf.Sin(now * 1.9f) + 0.08f * Mathf.Sin(now * 5.3f + 1.7f);
                glow.color = new Color(1f, 1f, 1f, a);
            };
            pose(Now);
            _mapAnim.Add((now, st) => pose(now));
        }

        private static float Frac(float x) => x - Mathf.Floor(x);

        /// <summary>Douze grains de poussière qui montent lentement dans la lumière. Leur place ne dépend que de l'heure.</summary>
        private void BookDust()
        {
            const int n = 12;
            var dots = new List<Image>();
            for (int i = 0; i < n; i++)
            {
                Image d = Img(_phase, "pastille_nombre", "Poussière");
                if (d.sprite == null) { d.enabled = false; continue; }
                d.raycastTarget = false;
                dots.Add(d);
            }
            if (dots.Count == 0) return;
            System.Action<float> pose = now =>
            {
                for (int i = 0; i < dots.Count; i++)
                {
                    Image d = dots[i];
                    if (d == null) continue;
                    float a = Frac(Mathf.Sin(i * 12.9898f + 1.3f) * 43758.5f), b = Frac(Mathf.Sin(i * 78.233f + 2.1f) * 24634.6f), c = Frac(Mathf.Sin(i * 39.425f + 0.7f) * 12543.1f);
                    float ph = a * 6.283f;
                    float x = Mathf.Repeat(a * StageW + (6f + 10f * b) * now + 26f * Mathf.Sin(now * 0.4f + ph), StageW);
                    float y = Mathf.Repeat(b * StageH - (4f + 7f * c) * now + 14f * Mathf.Sin(now * 0.6f + ph * 2f), StageH);
                    float size = 3f + 4f * c;
                    Place(d.rectTransform, x, y, size, size);
                    d.color = new Color(1f, 0.97f, 0.86f, 0.16f + 0.22f * (0.5f + 0.5f * Mathf.Sin(now * 0.9f + ph * 3f)));
                }
            };
            pose(Now);
            _mapAnim.Add((now, st) => pose(now));
        }

        /// <summary>
        /// La page qui tourne : une feuille de papier nue couvre l'écran et se rabat vers la gauche en 0,6 s, son bord passe de droite à gauche
        /// et découvre la nouvelle page. Une ombre court devant le bord, un pli sombre le suit. Elle ne prend pas les clics.
        /// </summary>
        private void PageTurn()
        {
            float start = _bookTurnAt;
            if (Now - start >= PageTurnTime) return;
            RectTransform prt = UiKit.Rect("Page qui tourne", _phase);
            var page = prt.gameObject.AddComponent<RawImage>();
            Texture2D paper = DecorTex("fond_vote");
            page.texture = paper;
            page.color = paper != null ? Color.white : UiKit.Hex(0xe6dfcc);
            page.raycastTarget = false;
            RawImage shade = BookTex("livre_ombre", "Ombre de la page");
            RawImage curl = BookTex("livre_ombre", "Pli de la page");
            if (curl != null) { curl.uvRect = new Rect(1f, 0f, -1f, 1f); curl.color = new Color(1f, 1f, 1f, 0.6f); }
            RectTransform ert = UiKit.Rect("Bord de la page", _phase);
            var edge = ert.gameObject.AddComponent<Image>();
            edge.color = UiKit.Ink; edge.raycastTarget = false;
            System.Action<float> pose = now =>
            {
                if (prt == null) return;
                float k = Mathf.Clamp01((now - start) / PageTurnTime);
                bool on = k < 1f;
                if (prt.gameObject.activeSelf != on)
                {
                    prt.gameObject.SetActive(on);
                    if (ert != null) ert.gameObject.SetActive(on);
                    if (shade != null) shade.gameObject.SetActive(on);
                    if (curl != null) curl.gameObject.SetActive(on);
                }
                if (!on) return;
                float e = k * k * (3f - 2f * k);
                float x = StageW * (1f - e); // le bord de la page qui tourne
                float w = x + 60f;
                PlaceTL(prt, -60f, -60f, w, StageH + 120f);
                if (paper != null) page.uvRect = new Rect(0f, 0.25f, w / (StageW + 120f), 0.75f);
                if (shade != null) PlaceTL(shade.rectTransform, x, -60f, 170f, StageH + 120f);
                if (curl != null) PlaceTL(curl.rectTransform, x - 110f, -60f, 110f, StageH + 120f);
                if (ert != null) PlaceTL(ert, x - 1f, -60f, 2f, StageH + 120f);
            };
            pose(Now);
            _mapAnim.Add((now, st) => pose(now));
        }

        /// <summary>
        /// De temps en temps, un jouet de l'écran part tout seul (toutes les 6 à 12 secondes, le premier 4 à 7 secondes après l'arrivée),
        /// comme si on l'avait cliqué : même mouvement, son bruit à un tiers du volume s'il fait partie des bruits d'une pièce vide.
        /// Un jouet cliqué il y a moins de 8 secondes est laissé tranquille.
        /// </summary>
        private void IdleToys()
        {
            if (_idleToys.Count == 0) return;
            if (_idleNext < Now - 30f || _idleNext > Now + 30f) _idleNext = Now + Random.Range(4f, 7f);
            _mapAnim.Add((now, st) =>
            {
                if (now < _idleNext || _idleToys.Count == 0) return;
                _idleNext = now + Random.Range(6f, 12f);
                int i = Random.Range(0, _idleToys.Count);
                if (_idleToys[i] == _idleLast && _idleToys.Count > 1) i = (i + 1) % _idleToys.Count;
                string id = _idleToys[i];
                if (ToyAge(id, now) < 8f) return;
                _idleLast = id;
                _toyAt[id] = now;
                DebugIdleToys++;
                if (_toySound.TryGetValue(id, out var s) && IdleSounds.Contains(s.sound)) Sfx.Varied(s.sound, s.volume * 0.3f, 0.05f);
            });
        }
    }
}
