using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// The heads-up display: credit/bet/win/jackpot readouts, the message panel on the cabinet
    /// and the control buttons. It shows state and reports clicks, nothing more; all
    /// decisions belong to <c>SlotMachineController</c>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudView : MonoBehaviour
    {
        public enum MessageTone
        {
            Info,
            Win,
            Warning,
        }

        public enum SpinButtonState
        {
            /// <summary>Ready for a paid spin.</summary>
            Ready,

            /// <summary>Ready, and the next spin is free.</summary>
            FreeSpin,

            /// <summary>Reels are spinning; pressing slams them to a stop.</summary>
            Stop,

            /// <summary>Result is being presented; not clickable.</summary>
            Busy,
        }

        private static readonly int PulseState = Animator.StringToHash("Pulse");
        private static readonly int IdleState = Animator.StringToHash("Idle");

        [Header("Readouts")]
        [SerializeField] private CounterText creditsCounter;
        [SerializeField] private CounterText winCounter;
        [SerializeField] private CounterText jackpotCounter;
        [SerializeField] private TMP_Text betText;
        [SerializeField] private GameObject freeSpinsBadge;
        [SerializeField] private TMP_Text freeSpinsText;
        [SerializeField] private TMP_Text messageText;

        [Header("Buttons")]
        [SerializeField] private Button spinButton;
        [SerializeField] private TMP_Text spinButtonLabel;
        [SerializeField] private Animator spinButtonAnimator;
        [SerializeField] private Button betDecreaseButton;
        [SerializeField] private Button betIncreaseButton;
        [SerializeField] private Button paytableButton;
        [SerializeField] private Button soundButton;
        [SerializeField] private TMP_Text soundButtonLabel;
        [SerializeField] private Button resetButton;

        [Header("Message Colours")]
        [SerializeField] private Color infoColour = new Color(1f, 0.86f, 0.45f);
        [SerializeField] private Color winColour = new Color(0.55f, 1f, 0.5f);
        [SerializeField] private Color warningColour = new Color(1f, 0.5f, 0.42f);

        private Coroutine _messagePunch;
        private SpinButtonState _spinButtonState = (SpinButtonState)(-1);

        public event Action SpinClicked;
        public event Action BetDecreaseClicked;
        public event Action BetIncreaseClicked;
        public event Action PaytableClicked;
        public event Action SoundClicked;
        public event Action ResetClicked;

        public CounterText Credits => creditsCounter;

        public CounterText Win => winCounter;

        public CounterText Jackpot => jackpotCounter;

        private void Awake()
        {
            Bind(spinButton, () => SpinClicked?.Invoke());
            Bind(betDecreaseButton, () => BetDecreaseClicked?.Invoke());
            Bind(betIncreaseButton, () => BetIncreaseClicked?.Invoke());
            Bind(paytableButton, () => PaytableClicked?.Invoke());
            Bind(soundButton, () => SoundClicked?.Invoke());
            Bind(resetButton, () => ResetClicked?.Invoke());
        }

        public void SetBet(int bet, bool canDecrease, bool canIncrease)
        {
            betText.text = bet.ToString("N0", CultureInfo.InvariantCulture);
            betDecreaseButton.interactable = canDecrease;
            betIncreaseButton.interactable = canIncrease;
        }

        public void SetSpinButtonState(SpinButtonState state)
        {
            if (state == _spinButtonState)
            {
                return;
            }

            _spinButtonState = state;
            spinButton.interactable = state != SpinButtonState.Busy;
            switch (state)
            {
                case SpinButtonState.Ready:
                    spinButtonLabel.text = "SPIN";
                    break;
                case SpinButtonState.FreeSpin:
                    spinButtonLabel.text = "FREE SPIN";
                    break;
                case SpinButtonState.Stop:
                    spinButtonLabel.text = "STOP";
                    break;
                case SpinButtonState.Busy:
                    spinButtonLabel.text = "SPIN";
                    break;
            }

            // A gentle "breathing" pulse invites the next spin whenever the machine is ready.
            bool pulse = state == SpinButtonState.Ready || state == SpinButtonState.FreeSpin;
            if (spinButtonAnimator != null && spinButtonAnimator.isActiveAndEnabled)
            {
                spinButtonAnimator.Play(pulse ? PulseState : IdleState, 0, 0f);
            }
        }

        /// <summary>Paytable and reset are only available between spins.</summary>
        public void SetMenuButtonsInteractable(bool interactable)
        {
            paytableButton.interactable = interactable;
            resetButton.interactable = interactable;
        }

        public void SetFreeSpins(int remaining)
        {
            freeSpinsBadge.SetActive(remaining > 0);
            freeSpinsText.text = remaining == 1 ? "1 FREE SPIN LEFT" : $"{remaining} FREE SPINS LEFT";
        }

        public void SetMuted(bool muted)
        {
            soundButtonLabel.text = muted ? "SOUND: OFF" : "SOUND: ON";
        }

        public void ShowMessage(string message, MessageTone tone)
        {
            messageText.text = message;
            messageText.color = tone switch
            {
                MessageTone.Win => winColour,
                MessageTone.Warning => warningColour,
                _ => infoColour,
            };

            if (_messagePunch != null)
            {
                StopCoroutine(_messagePunch);
            }

            _messagePunch = StartCoroutine(PunchScale(messageText.rectTransform));
        }

        /// <summary>Quick scale "pop" so a new message catches the eye.</summary>
        private static IEnumerator PunchScale(RectTransform target)
        {
            const float duration = 0.25f;
            const float strength = 0.14f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scale = 1f + strength * Mathf.Sin(t * Mathf.PI) * (1f - t);
                target.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            target.localScale = Vector3.one;
        }

        private static void Bind(Button button, UnityAction action)
        {
            if (button == null)
            {
                return;
            }

            button.onClick.AddListener(action);

            // Buttons are for mouse/touch only; keyboard shortcuts are handled separately.
            // Without this, a clicked button stays "selected" and Space would also submit it,
            // firing the action twice.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
        }
    }
}
