using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Base class for modal popups. Handles opening/closing, input blocking and the shared
    /// show/hide animation (Popup.controller); subclasses add their own content.
    /// </summary>
    /// <remarks>
    /// The popup GameObject stays active at all times. Visibility comes from the Animator
    /// (CanvasGroup alpha + panel scale) and input from <see cref="CanvasGroup.blocksRaycasts"/>.
    /// Deactivating the object would reset its Animator mid-transition.
    /// </remarks>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class PopupView : MonoBehaviour
    {
        // Animator states in Popup.controller. States are played directly by name, so there
        // are no triggers that could be left set and fire unexpectedly later.
        private static readonly int ShowState = Animator.StringToHash("Show");
        private static readonly int HideState = Animator.StringToHash("Hide");

        [SerializeField] private Animator animator;
        [SerializeField] private Button closeButton;

        private CanvasGroup _canvasGroup;

        public event Action<PopupView> Closed;

        public bool IsOpen { get; private set; }

        protected virtual void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _canvasGroup.alpha = 0f;
            SetInteractive(false);

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Close);
                closeButton.navigation = new Navigation { mode = Navigation.Mode.None };
            }
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            SetInteractive(false);
            PlayState(HideState);
            OnClosed();
            Closed?.Invoke(this);
        }

        /// <summary>Waits until the popup is closed, closing it automatically after a timeout.</summary>
        public IEnumerator WaitUntilClosed(float autoCloseAfterSeconds)
        {
            float elapsed = 0f;
            while (IsOpen)
            {
                elapsed += Time.unscaledDeltaTime;
                if (elapsed >= autoCloseAfterSeconds)
                {
                    Close();
                }

                yield return null;
            }
        }

        protected void Open()
        {
            IsOpen = true;
            SetInteractive(true);
            PlayState(ShowState);
        }

        /// <summary>Called right after the popup starts closing.</summary>
        protected virtual void OnClosed()
        {
        }

        protected static void DisableKeyboardNavigation(Button button)
        {
            if (button != null)
            {
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            }
        }

        private void PlayState(int stateHash)
        {
            if (animator != null && animator.isActiveAndEnabled)
            {
                animator.Play(stateHash, 0, 0f);
            }
            else
            {
                // No animator: fall back to an instant show/hide.
                _canvasGroup.alpha = IsOpen ? 1f : 0f;
            }
        }

        private void SetInteractive(bool interactive)
        {
            _canvasGroup.interactable = interactive;
            _canvasGroup.blocksRaycasts = interactive;
        }
    }
}
