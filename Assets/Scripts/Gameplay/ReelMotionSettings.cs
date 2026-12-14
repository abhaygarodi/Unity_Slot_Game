using System;
using UnityEngine;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Tunable feel of a reel's spin. Distances are measured in symbols, times in seconds.
    /// </summary>
    [Serializable]
    public sealed class ReelMotionSettings
    {
        [Tooltip("Top speed in symbols per second.")]
        [SerializeField, Min(1f)] private float maxSpeed = 22f;

        [Tooltip("How far the reel kicks backwards before it starts (classic mechanical wind-up).")]
        [SerializeField, Min(0f)] private float windUpDistance = 0.3f;

        [SerializeField, Min(0.01f)] private float windUpDuration = 0.12f;

        [Tooltip("Time to reach top speed after the wind-up.")]
        [SerializeField, Min(0.01f)] private float accelerationDuration = 0.25f;

        [Tooltip("Minimum number of symbols the reel travels while braking.")]
        [SerializeField, Min(0.5f)] private float minimumBrakeDistance = 3f;

        [Tooltip("How far the reel overshoots its stop before springing back.")]
        [SerializeField, Min(0f)] private float overshootDistance = 0.22f;

        [SerializeField, Min(0.01f)] private float settleDuration = 0.18f;

        [Tooltip("Vertical stretch applied to symbols at top speed (fake motion blur).")]
        [SerializeField, Range(0f, 1f)] private float motionBlurStretch = 0.3f;

        public float MaxSpeed => maxSpeed;

        public float WindUpDistance => windUpDistance;

        public float WindUpDuration => windUpDuration;

        public float AccelerationDuration => accelerationDuration;

        public float MinimumBrakeDistance => minimumBrakeDistance;

        public float OvershootDistance => overshootDistance;

        public float SettleDuration => settleDuration;

        public float MotionBlurStretch => motionBlurStretch;
    }
}
