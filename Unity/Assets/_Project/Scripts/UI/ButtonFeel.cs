using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Le toucher des boutons (Loïc, 19 décembre : « mets un bon coup de polish au jeu, que ça fasse moins amateur »).
    /// Tous les boutons dessinés du jeu (les pièces « bouton_jaune », « bouton_rouge », « bouton_creme », « bouton_sombre ») répondent
    /// à la main : ils gonflent à peine sous la souris (4 %), s'enfoncent au clic (5 %) et reviennent avec un petit rebond.
    /// Un seul objet pour tout le jeu, qui regarde ce qu'il y a sous la souris : aucun écran n'a rien à faire.
    /// Rien d'autre ne bouge (ni les cartes, ni les cases, ni les onglets : ils ont déjà leurs survols). Jamais pendant un essai
    /// (lancé avec un argument « -deck-… ») : les captures restent les mêmes. <see cref="On"/> le coupe.
    /// </summary>
    public sealed class ButtonFeel : MonoBehaviour
    {
        public static ButtonFeel Instance { get; private set; }
        /// <summary>Faux : les boutons ne bougent plus.</summary>
        public static bool On = true;
        /// <summary>Pour un essai qui veut le voir quand même.</summary>
        public static bool ForceOn;

        private const float Hover = 1.04f, Press = 0.95f, Stiff = 420f, Damp = 24f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Instance != null || Application.isBatchMode) return;
            var go = new GameObject("Toucher des boutons");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ButtonFeel>();
        }

        private bool _testRun;
        private RectTransform _target;
        private Vector3 _base = Vector3.one;
        private float _k = 1f, _v;
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private PointerEventData _ped;
        private EventSystem _pedEs;

        /// <summary>Pour les essais : le nom du bouton sous la souris, et son gonflement du moment.</summary>
        public string DebugTarget => _target != null ? _target.name : "";
        public float DebugScale => _k;

        private void Awake()
        {
            foreach (string a in System.Environment.GetCommandLineArgs())
                if (a != null && a.StartsWith("-deck-", System.StringComparison.Ordinal)) _testRun = true;
        }

        private void LateUpdate()
        {
            bool active = On && (ForceOn || !_testRun);
            Mouse mouse = Mouse.current;
            RectTransform over = active && mouse != null ? Find(mouse.position.ReadValue()) : null;
            if (over != _target)
            {
                Release();
                _target = over;
                if (_target != null) { _base = _target.localScale; _k = 1f; _v = 0f; }
            }
            if (_target == null) return;
            float want = mouse != null && mouse.leftButton.isPressed ? Press : Hover;
            // un ressort amorti : il dépasse à peine son but, puis se pose
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            _v += ((want - _k) * Stiff - _v * Damp) * dt;
            _k += _v * dt;
            _target.localScale = new Vector3(_base.x * _k, _base.y * _k, _base.z);
        }

        private void Release()
        {
            if (_target != null) _target.localScale = _base;   // le bouton quitté retrouve sa taille tout de suite
            _target = null;
        }

        private void OnDisable() => Release();

        /// <summary>Le bouton dessiné sous la souris, ou rien : ce qui se clique là, s'il porte une pièce « bouton_… » et s'il est actif.</summary>
        private RectTransform Find(Vector2 screen)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return null;
            if (_ped == null || _pedEs != es) { _ped = new PointerEventData(es); _pedEs = es; }
            _ped.position = screen;
            _hits.Clear();
            es.RaycastAll(_ped, _hits);
            if (_hits.Count == 0 || _hits[0].gameObject == null) return null;
            GameObject h = ExecuteEvents.GetEventHandler<IPointerClickHandler>(_hits[0].gameObject);
            if (h == null) return null;
            var sel = h.GetComponent<Selectable>();
            if (sel != null && !(sel.IsInteractable() && sel.isActiveAndEnabled)) return null;
            var im = h.GetComponent<Image>();
            if (im == null || im.sprite == null || !im.sprite.name.StartsWith("bouton_", System.StringComparison.Ordinal)) return null;
            return h.transform as RectTransform;
        }
    }
}
