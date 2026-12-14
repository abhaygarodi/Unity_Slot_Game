using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// One symbol cell on a reel. The reel moves and recycles cells; this component only
    /// draws the sprite and plays the win highlight animation.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SymbolView : MonoBehaviour
    {
        // Animator states in SymbolCell.controller.
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int WinState = Animator.StringToHash("Win");

        [SerializeField] private Image icon;
        [SerializeField] private Animator animator;

        private RectTransform _rectTransform;
        private bool _isHighlighted;

        public RectTransform RectTransform
        {
            get
            {
                if (_rectTransform == null)
                {
                    _rectTransform = (RectTransform)transform;
                }

                return _rectTransform;
            }
        }

        public void SetSprite(Sprite sprite)
        {
            if (icon.sprite != sprite)
            {
                icon.sprite = sprite;
            }
        }

        /// <summary>
        /// Cheap stand-in for motion blur: stretches the cell vertically and fades the icon a
        /// little, in proportion to reel speed. <paramref name="amount"/> 0 means at rest.
        /// </summary>
        public void SetMotionBlur(float amount)
        {
            RectTransform.localScale = new Vector3(1f, 1f + amount, 1f);

            Color colour = icon.color;
            colour.a = 1f - amount * 0.6f;
            icon.color = colour;
        }

        public void SetHighlighted(bool highlighted)
        {
            if (_isHighlighted == highlighted)
            {
                return;
            }

            _isHighlighted = highlighted;
            if (animator != null && animator.isActiveAndEnabled)
            {
                animator.Play(highlighted ? WinState : IdleState, 0, 0f);
            }
        }
    }
}
