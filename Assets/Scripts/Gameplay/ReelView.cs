using System;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Animates one reel: a short strip of pooled <see cref="SymbolView"/> cells scrolled
    /// through a masked window, showing symbols from the real <see cref="ReelStrip"/>.
    /// </summary>
    /// <remarks>
    /// Motion is a small state machine. Every phase is an exact function of elapsed time, so
    /// the animation looks the same at any frame rate:
    /// <list type="number">
    /// <item>Wind-up: the reel kicks back slightly (smoothstep).</item>
    /// <item>Accelerating: constant acceleration up to top speed.</item>
    /// <item>Spinning: constant speed until a stop is requested.</item>
    /// <item>Braking: cubic ease-out whose starting velocity equals the spin speed (no jolt),
    /// aimed slightly past the target stop.</item>
    /// <item>Settling: springs back from the overshoot onto the exact stop.</item>
    /// </list>
    /// The reel never chooses an outcome. It is told which stop to land on, and that stop
    /// was already drawn by the RNG in <see cref="SlotSession"/>.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class ReelView : MonoBehaviour
    {
        private enum Phase
        {
            Idle,
            WindUp,
            Accelerating,
            Spinning,
            Braking,
            Settling,
        }

        [Tooltip("Symbol cells ordered top to bottom. The middle cell sits on the payline at rest.")]
        [SerializeField] private SymbolView[] cells = Array.Empty<SymbolView>();

        [Tooltip("Distance between symbol centres, in canvas units.")]
        [SerializeField, Min(1f)] private float cellHeight = 100f;

        [SerializeField] private ReelMotionSettings motion = new ReelMotionSettings();

        private ReelStrip _strip;
        private Func<int, Sprite> _spriteForSymbol;
        private Phase _phase = Phase.Idle;

        // Reel position in "symbols travelled". Increasing values scroll the strip downwards.
        // At rest it is a whole number n, and strip[n] is the symbol on the payline.
        private double _position;
        private double _phaseStartPosition;
        private float _phaseTime;

        private int? _requestedStop;
        private double _landingPosition;
        private double _brakeDistance;
        private float _brakeDuration;

        /// <summary>Raised when the reel hits its stop (end of braking), before it springs back.</summary>
        public event Action<ReelView> Landed;

        public bool IsSpinning => _phase != Phase.Idle;

        /// <summary>Current speed in symbols per second (0 when idle).</summary>
        public float Speed { get; private set; }

        private int PaylineCellIndex => cells.Length / 2;

        public void Initialize(ReelStrip strip, Func<int, Sprite> spriteForSymbol, int initialStopIndex)
        {
            _strip = strip ?? throw new ArgumentNullException(nameof(strip));
            _spriteForSymbol = spriteForSymbol ?? throw new ArgumentNullException(nameof(spriteForSymbol));
            if (cells.Length == 0)
            {
                throw new InvalidOperationException($"{name}: assign the symbol cells in the inspector.");
            }

            _phase = Phase.Idle;
            _requestedStop = null;
            _position = strip.Wrap(initialStopIndex);
            Speed = 0f;
            SetWinHighlight(false);
            Render();
        }

        public void StartSpin()
        {
            if (_strip == null)
            {
                throw new InvalidOperationException($"{name}: call Initialize before spinning.");
            }

            if (_phase != Phase.Idle)
            {
                return;
            }

            SetWinHighlight(false);
            _requestedStop = null;
            BeginPhase(Phase.WindUp, 0f);
        }

        /// <summary>
        /// Asks the reel to come to rest with <paramref name="stopIndex"/> on the payline.
        /// If the reel has not reached top speed yet, it brakes as soon as it does.
        /// </summary>
        public void Stop(int stopIndex)
        {
            if (_phase == Phase.Idle || _phase == Phase.Braking || _phase == Phase.Settling)
            {
                return;
            }

            _requestedStop = _strip.Wrap(stopIndex);
        }

        public void SetWinHighlight(bool highlighted)
        {
            if (cells.Length > 0)
            {
                cells[PaylineCellIndex].SetHighlighted(highlighted);
            }
        }

        private void Update()
        {
            if (_phase == Phase.Idle)
            {
                return;
            }

            _phaseTime += Time.deltaTime;

            // A long frame can finish more than one phase; keep stepping until a phase still
            // has time left (or the reel is at rest).
            while (StepCurrentPhase())
            {
            }

            Render();
        }

        /// <summary>
        /// Evaluates the current phase at <see cref="_phaseTime"/>.
        /// Returns true if the phase ended and the next one began.
        /// </summary>
        private bool StepCurrentPhase()
        {
            switch (_phase)
            {
                case Phase.WindUp:
                {
                    float duration = motion.WindUpDuration;
                    float t = Mathf.Clamp01(_phaseTime / duration);
                    _position = _phaseStartPosition - motion.WindUpDistance * SmoothStep(t);
                    Speed = 0f;
                    return _phaseTime >= duration && BeginPhase(Phase.Accelerating, _phaseTime - duration);
                }

                case Phase.Accelerating:
                {
                    float duration = motion.AccelerationDuration;
                    float t = Mathf.Min(_phaseTime, duration);
                    double acceleration = motion.MaxSpeed / duration;
                    _position = _phaseStartPosition + 0.5 * acceleration * t * t;
                    Speed = (float)(acceleration * t);
                    return _phaseTime >= duration && BeginPhase(Phase.Spinning, _phaseTime - duration);
                }

                case Phase.Spinning:
                {
                    _position = _phaseStartPosition + motion.MaxSpeed * (double)_phaseTime;
                    Speed = motion.MaxSpeed;
                    if (!_requestedStop.HasValue)
                    {
                        return false;
                    }

                    PlanLanding(_requestedStop.Value);
                    _requestedStop = null;
                    return BeginPhase(Phase.Braking, 0f);
                }

                case Phase.Braking:
                {
                    // Cubic ease-out: p(u) = D·(1 − (1 − u)³). Its velocity starts at 3D/T and
                    // falls smoothly to zero; PlanLanding picks T so 3D/T equals the spin speed.
                    float u = Mathf.Clamp01(_phaseTime / _brakeDuration);
                    float remaining = 1f - u;
                    _position = _phaseStartPosition + _brakeDistance * (1.0 - remaining * remaining * remaining);
                    Speed = (float)(3.0 * _brakeDistance / _brakeDuration) * remaining * remaining;
                    if (_phaseTime < _brakeDuration)
                    {
                        return false;
                    }

                    Landed?.Invoke(this);
                    return BeginPhase(Phase.Settling, _phaseTime - _brakeDuration);
                }

                case Phase.Settling:
                {
                    float duration = motion.SettleDuration;
                    float t = Mathf.Clamp01(_phaseTime / duration);
                    _position = _landingPosition + motion.OvershootDistance * (1f - SmoothStep(t));
                    Speed = 0f;
                    if (_phaseTime < duration)
                    {
                        return false;
                    }

                    // Snap exactly onto the stop and keep the number small to avoid drift.
                    _position = _strip.Wrap((int)Math.Round(_landingPosition));
                    _phase = Phase.Idle;
                    return false;
                }

                default:
                    return false;
            }
        }

        /// <summary>
        /// Prepares the braking curve so the reel lands exactly on <paramref name="targetStop"/>.
        /// </summary>
        /// <remarks>
        /// Waiting for the target symbol to come round naturally could take up to a full turn
        /// of the strip, which would make stop timing uneven. Instead, as on video slots, the
        /// strip is re-indexed while it is a blur at top speed, so that the target is exactly
        /// "brake distance" away. The fractional part of the position is kept, so no cell
        /// visibly jumps. Everything the player can actually read (the symbols slowing down,
        /// the final window and its neighbours) comes from the real strip, in order.
        /// </remarks>
        private void PlanLanding(int targetStop)
        {
            double fraction = _position - Math.Floor(_position);

            // Smallest distance >= the minimum that preserves the current fraction.
            double brakeDistance = Math.Ceiling(motion.MinimumBrakeDistance + fraction) - fraction;

            int turns = (int)Math.Ceiling(brakeDistance / _strip.Length);
            _landingPosition = targetStop + (double)_strip.Length * turns;
            _position = _landingPosition - brakeDistance;

            _brakeDistance = brakeDistance + motion.OvershootDistance;
            _brakeDuration = (float)(3.0 * _brakeDistance / Math.Max(Speed, 0.01f));
        }

        private bool BeginPhase(Phase phase, float carriedTime)
        {
            _phase = phase;
            _phaseStartPosition = _position;
            _phaseTime = carriedTime;
            return true;
        }

        /// <summary>Places every cell for the current reel position.</summary>
        private void Render()
        {
            double basePosition = Math.Floor(_position);
            int baseStop = (int)basePosition;
            float fraction = (float)(_position - basePosition);
            float blur = motion.MotionBlurStretch * Mathf.Clamp01(Speed / motion.MaxSpeed);

            for (int i = 0; i < cells.Length; i++)
            {
                // +1 = one row above the payline. The strip scrolls downwards, so the symbol
                // above the payline is the next one to land on it.
                int rowOffset = PaylineCellIndex - i;
                SymbolView cell = cells[i];
                cell.SetSprite(_spriteForSymbol(_strip.SymbolAt(baseStop + rowOffset)));
                cell.RectTransform.anchoredPosition = new Vector2(0f, (rowOffset - fraction) * cellHeight);
                cell.SetMotionBlur(blur);
            }
        }

        private static float SmoothStep(float t)
        {
            return t * t * (3f - 2f * t);
        }
    }
}
