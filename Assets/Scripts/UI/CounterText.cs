using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace SlotGame.UI
{
    /// <summary>
    /// Shows a credit amount and can count up or down to a new value (the classic "rolling"
    /// win meter).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_Text))]
    public sealed class CounterText : MonoBehaviour
    {
        [SerializeField] private string prefix = string.Empty;
        [SerializeField] private string suffix = string.Empty;

        private TMP_Text _text;
        private Coroutine _animation;
        private int _displayedValue;

        /// <summary>Raised each time the shown number changes during an animation (drives coin-tick audio).</summary>
        public event Action Ticked;

        /// <summary>The value being shown, or counted towards.</summary>
        public int TargetValue { get; private set; }

        public bool IsAnimating => _animation != null;

        private TMP_Text Text
        {
            get
            {
                if (_text == null)
                {
                    _text = GetComponent<TMP_Text>();
                }

                return _text;
            }
        }

        public void SetSuffix(string newSuffix)
        {
            suffix = newSuffix ?? string.Empty;
            Render(_displayedValue);
        }

        public void SetImmediate(int value)
        {
            StopAnimation();
            TargetValue = value;
            Render(value);
        }

        public void AnimateTo(int value, float duration)
        {
            StopAnimation();
            TargetValue = value;
            if (duration <= 0f || value == _displayedValue || !isActiveAndEnabled)
            {
                Render(value);
                return;
            }

            _animation = StartCoroutine(Animate(_displayedValue, value, duration));
        }

        /// <summary>Jumps straight to the end of a running animation.</summary>
        public void CompleteAnimation()
        {
            if (_animation != null)
            {
                StopAnimation();
                Render(TargetValue);
            }
        }

        private IEnumerator Animate(int from, int to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - (1f - t) * (1f - t); // Ease-out: counts fast, then slows down.
                int shown = (int)Math.Round(from + (double)(to - from) * eased);
                if (shown != _displayedValue)
                {
                    Render(shown);
                    Ticked?.Invoke();
                }

                yield return null;
            }

            Render(to);
            _animation = null;
        }

        private void StopAnimation()
        {
            if (_animation != null)
            {
                StopCoroutine(_animation);
                _animation = null;
            }
        }

        private void Render(int value)
        {
            _displayedValue = value;
            Text.text = prefix + value.ToString("N0", CultureInfo.InvariantCulture) + suffix;
        }
    }
}
