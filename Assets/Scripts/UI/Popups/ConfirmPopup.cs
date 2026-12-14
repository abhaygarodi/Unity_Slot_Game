using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Yes/No question popup, e.g. "Out of credits: top up?" or "Reset game?".
    /// </summary>
    public sealed class ConfirmPopup : PopupView
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;

        private Action _onConfirm;

        protected override void Awake()
        {
            base.Awake();
            confirmButton.onClick.AddListener(Confirm);
            cancelButton.onClick.AddListener(Close);
            DisableKeyboardNavigation(confirmButton);
            DisableKeyboardNavigation(cancelButton);
        }

        public void Show(string title, string message, Action onConfirm)
        {
            titleText.text = title;
            messageText.text = message;
            _onConfirm = onConfirm;
            Open();
        }

        private void Confirm()
        {
            // Close() clears the callback, so grab it first.
            Action callback = _onConfirm;
            Close();
            callback?.Invoke();
        }

        protected override void OnClosed()
        {
            _onConfirm = null;
        }
    }
}
