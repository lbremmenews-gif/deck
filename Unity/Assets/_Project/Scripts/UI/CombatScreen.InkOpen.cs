using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // La tache d'encre qui ouvre un combat (21 décembre, polir : « des effets d'ombre et de lumière », sortir de l'aspect amateur).
    // Quand un combat commence, l'écran se couvre d'encre (Ink, jamais de blanc) et une tache claire s'ouvre au milieu, s'agrandit en
    // accélérant et découvre la scène, pendant que les anges se retournent. Dessin Resources/Ui/tache_ouverture (1024 px : encre partout,
    // trou irrégulier de 0,13 de rayon avec des coulures, outil Docs/maquette-vfx/tache_ouverture.py). L'image grandit de 700 à 24 000 px ;
    // tant qu'elle est plus petite que l'écran, quatre aplats d'encre couvrent le reste. 0,9 s en tout ; coupée pendant les essais « -deck- ».
    // Revue PC 32 : les aplats sont des enfants de la tache (ils tournent avec elle : plus de coins ni de bandes claires le long du carré),
    // taillés dans l'encre du même dessin (même teinte que la tache), et la couche passe sur la Toile du dessus (le sous-titre du Lecteur
    // restait par-dessus l'encre).
    public sealed partial class CombatScreen
    {
        /// <summary>Essai : la tache s'ouvre même avec des arguments « -deck- » (-deck-ouverture).</summary>
        public static bool InkOpenForce;
        private RectTransform _inkOpenLayer, _inkOpenBlot;
        private CanvasGroup _inkOpenCg;
        private float _inkOpenAt = -10f;
        private bool _inkOpenHeld;
        private const float InkOpenLife = 0.9f, InkOpenX = 960f, InkOpenY = 520f, InkOpenS0 = 700f, InkOpenS1 = 24000f;
        /// <summary>Débord des aplats autour du carré de la tache (assez pour couvrir l'écran depuis le plus petit carré, quel que soit l'angle).</summary>
        private const float InkOpenFar = 4000f;
        /// <summary>Jusque-là, la tache couvre encore tout l'écran.</summary>
        private const float InkOpenHole = 0.14f;
        /// <summary>Au-delà, le combat n'attend plus une page laissée ouverte : les cartes des autres s'entasseraient derrière elle.</summary>
        private const float InkPageMost = 10f;
        private float _inkPageFor, _inkPageLast;     // depuis combien de temps on lit cette page
        private bool _inkUnderPage;
        /// <summary>Pour l'essai : combien de fois la tache s'est ouverte, et si elle est à l'écran.</summary>
        public int DebugInkOpens;
        public bool DebugInkOpenShown => _inkOpenLayer != null && _inkOpenLayer.gameObject.activeSelf;
        /// <summary>Tests : la tache attend, cachée, qu'une page ouverte avec le combat soit lue.</summary>
        public bool DebugInkUnderPage => DebugInkOpenShown && _inkUnderPage;

        /// <summary>
        /// Une page à lire s'ouvre avec le combat (« Un ange majeur » : le possédé l'avait lâché là). Elle se lit d'abord ; l'encre tombe quand on la
        /// referme, puis s'ouvre sur le combat, qui attendait (Juice.Hold, tenu par GreyboxUI). Avant (partie jouée comme un joueur, 26 décembre), la
        /// tache restait sur la page, figée par la gueule d'un sabotage qui attendait elle aussi : un écran noir, et la page dans un petit trou.
        /// </summary>
        public bool PageHoldsFight => DebugInkOpenShown && NoticeOpen && Now - _inkOpenAt < InkOpenHole && _inkPageFor < InkPageMost;

        private void InkOpen()
        {
            if (!Application.isPlaying || (TestArgs && !InkOpenForce)) return;
            Sprite sp = _art != null ? _art.Ui("tache_ouverture") : null;
            if (sp == null || _stage == null) return;
            if (_inkOpenLayer == null)
            {
                _inkOpenLayer = UiKit.Rect("Tache d'encre de l'ouverture", _topStage != null ? _topStage : _stage);
                UiKit.Stretch(_inkOpenLayer);
                _inkOpenCg = _inkOpenLayer.gameObject.AddComponent<CanvasGroup>();
                _inkOpenCg.blocksRaycasts = false; _inkOpenCg.interactable = false;
                Image blot = Img(_inkOpenLayer, "tache_ouverture", "Tache");
                blot.raycastTarget = false;
                _inkOpenBlot = blot.rectTransform;
                // l'encre autour : un coin du dessin (encre pleine) étiré, enfant de la tache ; 2 px de recouvrement sur son bord
                Rect tr = sp.textureRect;
                Texture tex = sp.texture;
                var uv = new Rect((tr.x + 8f) / tex.width, (tr.y + 8f) / tex.height, 24f / tex.width, 24f / tex.height);
                const float E = InkOpenFar, o = 2f;
                InkOpenFill(uv, tex, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(-E, -o), new Vector2(E, E));  // au-dessus
                InkOpenFill(uv, tex, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(-E, -E), new Vector2(E, o));  // en dessous
                InkOpenFill(uv, tex, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-E, -o), new Vector2(o, o));  // à gauche
                InkOpenFill(uv, tex, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-o, -o), new Vector2(E, o));  // à droite
            }
            _inkOpenAt = Now; _inkOpenHeld = false; _inkUnderPage = false; _inkPageFor = 0f;
            DebugInkOpens++;
            _inkOpenLayer.gameObject.SetActive(true);
            TickInkOpen(Now);
        }

        /// <summary>La page lue avant le combat se referme : l'encre prend sa place dans l'image même (le combat se voyait un instant entre les deux).</summary>
        private void InkAfterPage()
        {
            if (!DebugInkUnderPage || Now - _inkOpenAt >= InkOpenHole) return;
            _inkUnderPage = false; _inkOpenCg.alpha = 1f;
        }

        private void InkOpenFill(Rect uv, Texture tex, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            RectTransform rt = UiKit.Rect("Encre autour", _inkOpenBlot);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
            RawImage ri = rt.gameObject.AddComponent<RawImage>();
            ri.texture = tex; ri.uvRect = uv; ri.raycastTarget = false;
        }

        private void TickInkOpen(float now)
        {
            if (_inkOpenLayer == null || !_inkOpenLayer.gameObject.activeSelf) return;
            float t = now - _inkOpenAt;
            if (t >= InkOpenLife || t < 0f) { _inkOpenLayer.gameObject.SetActive(false); return; }
            _inkOpenLayer.SetAsLastSibling();
            if (_omenLayer != null) _omenLayer.SetAsLastSibling(); // la gueule d'un sabotage s'ouvre sur l'encre, puis l'encre s'ouvre sur le combat
            if (Juice.Held) _inkOpenHeld = true;
            if (!NoticeOpen) _inkUnderPage = false;
            else if (t < InkOpenHole)
            {
                float real = Time.realtimeSinceStartup;
                if (_inkUnderPage && !InputBlocked) _inkPageFor += Mathf.Min(0.25f, real - _inkPageLast);   // l'entracte, qui la cache, ne compte pas
                _inkPageLast = real; _inkUnderPage = true;
            }
            if (_inkUnderPage) { _inkOpenCg.alpha = 0f; return; }
            // l'encre tombe (0,05 s), la tache attend un souffle, puis s'ouvre en accélérant ; les derniers instants s'effacent. Sous l'entracte, elle
            // est déjà tombée : la page de l'ange s'efface sur l'encre, pas sur le combat (elle le montrait un instant avant qu'il commence)
            _inkOpenCg.alpha = (_inkOpenHeld ? 1f : Mathf.Clamp01(t / 0.05f)) * Mathf.Clamp01((InkOpenLife - t) / 0.15f);
            float u = Mathf.Clamp01((t - InkOpenHole) / (InkOpenLife - InkOpenHole));
            float s = InkOpenS0 * Mathf.Pow(InkOpenS1 / InkOpenS0, Mathf.Pow(u, 1.6f));
            Place(_inkOpenBlot, InkOpenX, InkOpenY, s, s);
            _inkOpenBlot.localEulerAngles = new Vector3(0, 0, 12f * u);
        }
    }
}
