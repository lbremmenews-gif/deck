using System;
using UnityEngine;

namespace Deck.Vfx
{
    /// <summary>
    /// Anime une carte à partir de sa planche (Resources/CardFlips/flip_*.png, Art/Cards avant le 13 décembre ; découpage dans Art/Cards/flipbooks.json) :
    /// boucle de repos en continu, et PlayAttack() joue l'action une fois puis revient au repos.
    /// Les images avancent par pas de 1/12 s, comme le trait saccadé d'InkClock.
    /// Pilote soit un Renderer (bloc de propriétés), soit un matériau (interface).
    /// </summary>
    [ExecuteAlways]
    public sealed class CardFlipbook : MonoBehaviour
    {
        // Valeurs de flipbooks.json.
        public const int Columns = 9, Rows = 6, Fps = 12, IdleFrames = 12, AttackFrames = 42, HitFrame = 20;
        /// <summary>Durée de l'action en secondes.</summary>
        public static float AttackDuration => AttackFrames / (float)Fps;
        /// <summary>Temps entre le début de l'action et le coup (image 20).</summary>
        public static float HitTime => (HitFrame - IdleFrames) / (float)Fps;

        private static readonly int ColsId = Shader.PropertyToID("_Cols");
        private static readonly int RowsId = Shader.PropertyToID("_Rows");
        private static readonly int FrameId = Shader.PropertyToID("_Frame");

        public Renderer meshTarget;
        public Material materialTarget;
        [Tooltip("Décalage de la boucle de repos, pour que les cartes ne respirent pas toutes ensemble.")]
        public int idleOffset;

        /// <summary>Appelé à l'image du coup (20), une fois par action.</summary>
        public event Action OnHit;

        private float _attackStart = -1f;
        private bool _hitSent;
        private int _forcedFrame = -1;
        private MaterialPropertyBlock _block;

        public bool Attacking => _attackStart >= 0f && Clock - _attackStart < AttackDuration;
        public int CurrentFrame { get; private set; }

        private static float Clock => Application.isPlaying ? Time.time : (float)(DateTime.Now.TimeOfDay.TotalSeconds % 3600.0);

        /// <summary>L'image à montrer : repos en boucle, ou action si elle a commencé il y a moins de 3,5 s.
        /// Après une action, la boucle de repos repart dans le temps de l'action (image a modulo 12) : la planche d'action garde le mouvement
        /// de repos pendant le coup (image a = a / 12 s plus loin dans la boucle), le retour au repos se fait donc sans saut (13 décembre).</summary>
        public static int FrameAt(float clock, float attackStart, int idleOffset)
        {
            if (attackStart >= 0f)
            {
                int a = Mathf.FloorToInt((clock - attackStart) * Fps);
                if (a >= 0 && a < AttackFrames) return IdleFrames + a;
                if (a >= AttackFrames) return a % IdleFrames;
            }
            int i = Mathf.FloorToInt(clock * Fps) + idleOffset;
            return ((i % IdleFrames) + IdleFrames) % IdleFrames;
        }

        public void PlayAttack()
        {
            _forcedFrame = -1;
            _attackStart = Clock;
            _hitSent = false;
        }

        /// <summary>Fige une image (captures, réglages).</summary>
        public void SetFrame(int frame) { _forcedFrame = frame; Apply(frame); }

        private void Update()
        {
            if (_forcedFrame >= 0) { Apply(_forcedFrame); return; }
            float now = Clock;
            int frame = FrameAt(now, _attackStart, idleOffset);
            if (_attackStart >= 0f && !_hitSent && frame >= HitFrame && frame < IdleFrames + AttackFrames)
            {
                _hitSent = true;
                OnHit?.Invoke();
            }
            Apply(frame);
        }

        private void Apply(int frame)
        {
            CurrentFrame = frame;
            if (materialTarget != null)
            {
                materialTarget.SetFloat(ColsId, Columns);
                materialTarget.SetFloat(RowsId, Rows);
                materialTarget.SetFloat(FrameId, frame);
            }
            if (meshTarget != null)
            {
                _block ??= new MaterialPropertyBlock();
                meshTarget.GetPropertyBlock(_block);
                _block.SetFloat(ColsId, Columns);
                _block.SetFloat(RowsId, Rows);
                _block.SetFloat(FrameId, frame);
                meshTarget.SetPropertyBlock(_block);
            }
        }
    }
}
