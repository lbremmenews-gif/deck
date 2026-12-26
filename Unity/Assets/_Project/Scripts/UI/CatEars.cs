using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Deux oreilles de papier qui dépassent derrière le haut d'une carte, tant que les cartes sont des chats (Docs/CHATS.md) : elles se dressent quand la
    /// carte devient un chat, se couchent quand elle file, et l'une ou l'autre frémit de temps en temps. Image : Ui/chat_oreille, la gauche ; la droite est son reflet.
    /// </summary>
    public sealed class CatEars : MonoBehaviour
    {
        public const string Name = "Oreilles de chat";
        private const float Grow = 0.34f;   // le temps de se dresser, ou de rentrer

        private RectTransform _left, _right;
        private float _upAt, _downAt, _lean, _speed, _tilt;
        private Vector3 _was;
        private bool _seen;
        private int _seed;
        private float _roomLeft = 1f, _roomRight = 1f;

        /// <summary>
        /// Ce qui est posé juste au-dessus d'une oreille (un bouton) : pour son pied et sa demi-largeur, la hauteur à ne pas dépasser (float.MaxValue : rien).
        /// L'oreille se baisse au lieu de passer sur le bouton.
        /// </summary>
        public System.Func<Vector3, float, float> Ceiling;

        /// <summary>
        /// Donne ses oreilles à une carte de w × h centrée sur « card » (elles passent derrière tout le reste). up : l'heure où elles se dressent
        /// (dans le passé : elles y sont déjà) ; down : celle où elles rentrent.
        /// </summary>
        public static CatEars On(RectTransform card, float w, float h, Sprite ear, float up, float down = float.MaxValue)
        {
            if (card == null || ear == null) return null;
            Off(card);
            RectTransform rt = UiKit.Rect(Name, card);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero; rt.anchoredPosition = Vector2.zero;
            rt.SetAsFirstSibling();
            CatEars me = rt.gameObject.AddComponent<CatEars>();
            me._left = me.Ear(ear, -1f, w, h); me._right = me.Ear(ear, 1f, w, h);
            me._upAt = up; me._downAt = down;
            me._seed = 17; foreach (char c in card.name) me._seed = unchecked(me._seed * 31 + c);
            me.LateUpdate();
            return me;
        }

        /// <summary>La carte tombe : ses oreilles rentrent à cette heure-là.</summary>
        public static void Down(RectTransform card, float at)
        {
            Transform had = card != null ? card.Find(Name) : null;
            if (had != null) had.GetComponent<CatEars>()._downAt = at;
        }

        public static void Off(RectTransform card)
        {
            Transform had = card != null ? card.Find(Name) : null;
            if (had == null) return;
            had.name = "";   // Destroy n'agit qu'à la fin de l'image : que personne ne la retrouve d'ici là
            if (Application.isPlaying) Destroy(had.gameObject); else DestroyImmediate(had.gameObject);
        }

        private RectTransform Ear(Sprite ear, float side, float w, float h)
        {
            RectTransform rt = UiKit.Rect(side < 0f ? "Gauche" : "Droite", transform);
            Image im = rt.gameObject.AddComponent<Image>();
            im.sprite = ear; im.raycastTarget = false;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            float size = w * 0.3f;
            rt.sizeDelta = new Vector2(size, size * 0.875f);
            rt.anchoredPosition = new Vector2(side * w * 0.31f, h * 0.5f - size * 0.2f);   // le pied de l'oreille reste caché par la carte
            return rt;
        }

        private void LateUpdate()
        {
            if (_left == null) return;
            float now = Juice.Now, dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.1f);
            // le vent de la course : l'oreille part en arrière et revient en se balançant
            Vector3 at = transform.position;
            float unit = Mathf.Max(0.0001f, transform.lossyScale.x), moved = _seen ? (at.x - _was.x) / unit / dt : 0f;
            _was = at; _seen = true;
            float want = Mathf.Clamp(moved * 0.012f, -26f, 26f);
            _speed += ((want - _lean) * 260f - _speed * 15f) * dt; _lean = Mathf.Clamp(_lean + _speed * dt, -34f, 34f);
            float up = Rise(now - _upAt) * (1f - Mathf.Clamp01((now - _downAt) / (Grow * 0.6f)));
            _roomLeft = Mathf.MoveTowards(_roomLeft, Room(_left), dt * 7f); _roomRight = Mathf.MoveTowards(_roomRight, Room(_right), dt * 7f);
            Pose(_left, -1f, Mathf.Min(up, _roomLeft), now, 1); Pose(_right, 1f, Mathf.Min(up, _roomRight), now, 2);
        }

        /// <summary>La part de sa hauteur qu'une oreille peut prendre sans toucher ce qu'il y a au-dessus d'elle.</summary>
        private float Room(RectTransform ear)
        {
            if (Ceiling == null) return 1f;
            float unit = Mathf.Max(0.0001f, transform.lossyScale.y), top = Ceiling(ear.position, ear.sizeDelta.x * 0.25f * unit); // une oreille est un triangle : sa pointe est étroite
            return top >= float.MaxValue ? 1f : Mathf.Clamp01((top - ear.position.y) / (ear.sizeDelta.y * unit));
        }

        private void Pose(RectTransform ear, float side, float up, float now, int which)
        {
            ear.localScale = new Vector3(-side * (0.7f + 0.3f * Mathf.Min(up, 1f)), Mathf.Max(0f, up), 1f);
            ear.localEulerAngles = new Vector3(0f, 0f, _lean + side * Twitch(now, which));
        }

        /// <summary>Elle jaillit, dépasse un peu, se pose.</summary>
        private static float Rise(float t)
        {
            if (t <= 0f) return 0f;
            float k = t / Grow;
            return k >= 1f ? 1f : 1f - Mathf.Exp(-5f * k) * Mathf.Cos(k * 7f) * (1f - k);
        }

        /// <summary>Un frémissement toutes les cinq à dix secondes : deux coups secs vers le bas, chaque oreille à son heure.</summary>
        private float Twitch(float now, int which)
        {
            float every = 5f + 5f * CatEyes.Dice(_seed, which, 0, 1), t = now + every * CatEyes.Dice(_seed, which, 0, 2);
            t -= Mathf.Floor(t / every) * every;
            if (t > 0.42f) return 0f;
            return 17f * Mathf.Abs(Mathf.Sin(t / 0.42f * Mathf.PI * 2f)) * (1f - t / 0.6f);
        }
    }
}
