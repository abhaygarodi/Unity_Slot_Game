using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlotGame.Audio
{
    public enum SoundEffect
    {
        ButtonClick,
        LeverPull,
        ReelStop,
        WinSmall,
        WinBig,
        Jackpot,
        FreeSpins,
        CoinTick,
    }

    /// <summary>
    /// Plays the machine's sound effects. One-shots share a single source; the reel spin hum
    /// and the anticipation siren are looping sources that are switched on and off.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SlotAudio : MonoBehaviour
    {
        [Serializable]
        private sealed class SoundEntry
        {
            [SerializeField] private SoundEffect effect;
            [SerializeField] private AudioClip clip;
            [SerializeField, Range(0f, 1f)] private float volume = 1f;

            public SoundEffect Effect => effect;

            public AudioClip Clip => clip;

            public float Volume => volume;
        }

        [SerializeField] private AudioSource effectsSource;
        [SerializeField] private AudioSource reelLoopSource;
        [SerializeField] private AudioSource anticipationSource;
        [SerializeField] private SoundEntry[] sounds = Array.Empty<SoundEntry>();

        [Tooltip("Minimum time between coin ticks while a win counts up.")]
        [SerializeField, Min(0f)] private float coinTickInterval = 0.055f;

        private readonly Dictionary<SoundEffect, SoundEntry> _soundsByEffect = new Dictionary<SoundEffect, SoundEntry>();
        private float _lastCoinTickTime = float.NegativeInfinity;

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            foreach (SoundEntry entry in sounds)
            {
                if (entry != null && entry.Clip != null)
                {
                    _soundsByEffect[entry.Effect] = entry;
                }
            }
        }

        public void Play(SoundEffect effect)
        {
            if (IsMuted || effectsSource == null || !_soundsByEffect.TryGetValue(effect, out SoundEntry entry))
            {
                return;
            }

            effectsSource.PlayOneShot(entry.Clip, entry.Volume);
        }

        /// <summary>Coin tick for rolling win meters, rate-limited so fast counts don't turn into noise.</summary>
        public void PlayCoinTick()
        {
            if (Time.unscaledTime - _lastCoinTickTime < coinTickInterval)
            {
                return;
            }

            _lastCoinTickTime = Time.unscaledTime;
            Play(SoundEffect.CoinTick);
        }

        public void SetReelLoopActive(bool active)
        {
            SetLoopActive(reelLoopSource, active);
        }

        public void SetAnticipationActive(bool active)
        {
            SetLoopActive(anticipationSource, active);
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            foreach (AudioSource source in new[] { effectsSource, reelLoopSource, anticipationSource })
            {
                if (source != null)
                {
                    source.mute = muted;
                }
            }
        }

        private static void SetLoopActive(AudioSource source, bool active)
        {
            if (source == null)
            {
                return;
            }

            if (active && !source.isPlaying)
            {
                source.Play();
            }
            else if (!active && source.isPlaying)
            {
                source.Stop();
            }
        }
    }
}
