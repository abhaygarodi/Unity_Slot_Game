using System;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// The cabinet's pull lever: clickable, and animated (sprite swap via Lever.controller)
    /// whenever a spin starts, however that spin was requested.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LeverView : MonoBehaviour
    {
        private static readonly int PullState = Animator.StringToHash("Pull");

        [SerializeField] private Animator animator;

        [Tooltip("Invisible button covering the lever. The lever art spans the whole cabinet " +
                 "image, so it cannot be its own click target.")]
        [SerializeField] private Button handle;

        public event Action Clicked;

        private void Awake()
        {
            if (handle != null)
            {
                handle.onClick.AddListener(OnHandleClicked);
                handle.navigation = new Navigation { mode = Navigation.Mode.None };
            }
        }

        private void OnDestroy()
        {
            if (handle != null)
            {
                handle.onClick.RemoveListener(OnHandleClicked);
            }
        }

        public void PlayPull()
        {
            if (animator != null && animator.isActiveAndEnabled)
            {
                animator.Play(PullState, 0, 0f);
            }
        }

        private void OnHandleClicked()
        {
            Clicked?.Invoke();
        }
    }
}
