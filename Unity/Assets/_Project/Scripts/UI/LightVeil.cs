using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Une ombre chaude et une flaque de lumière de bougie sur une page (shader Deck/UI/LivreOmbre, Resources/Shaders) : en
    /// multiplication, elle ne peut qu'assombrir. Posée sous le contenu d'une page, elle ne touche que son fond. 20 décembre, polir
    /// (bêta-testeurs : « parfois un peu trop austère »). Rien si le shader manque ou pendant un essai « -deck- » (sauf « -deck-lumiere »).
    /// </summary>
    public static class LightVeil
    {
        private static Shader _shader; private static bool _tried;
        private static int _test = -1;

        public static Image Add(Transform parent, Vector4 light, float strength)
        {
            if (parent == null || !Application.isPlaying) return null;
            if (_test < 0)
            {
                _test = 0;
                bool force = false;
                foreach (string a in System.Environment.GetCommandLineArgs()) { if (a == "-deck-lumiere") force = true; else if (a != null && a.StartsWith("-deck-", System.StringComparison.Ordinal)) _test = 1; }
                if (force) _test = 0;
            }
            if (_test == 1) return null;
            if (!_tried) { _tried = true; _shader = Resources.Load<Shader>("Shaders/LivreOmbre"); if (_shader == null) _shader = Shader.Find("Deck/UI/LivreOmbre"); if (_shader != null && !_shader.isSupported) _shader = null; }
            if (_shader == null) return null;
            RectTransform rt = UiKit.Rect("Lumière de la page", parent);
            UiKit.Stretch(rt);
            Image im = rt.gameObject.AddComponent<Image>();
            var mat = new Material(_shader);
            mat.SetVector("_Light", light);
            im.material = mat; im.raycastTarget = false;
            im.color = new Color(1f, 1f, 1f, Mathf.Clamp01(strength));
            return im;
        }
    }
}
