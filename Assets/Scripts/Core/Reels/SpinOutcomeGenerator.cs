using System;
using System.Collections.Generic;
using System.Linq;

namespace SlotGame.Core
{
    /// <summary>
    /// Turns random numbers into reel stops.
    /// </summary>
    public sealed class SpinOutcomeGenerator
    {
        private readonly ReelStrip[] _reels;
        private readonly IRandomNumberGenerator _random;

        public SpinOutcomeGenerator(IReadOnlyList<ReelStrip> reels, IRandomNumberGenerator random)
        {
            if (reels == null || reels.Count == 0)
            {
                throw new ArgumentException("At least one reel is required.", nameof(reels));
            }

            _reels = reels.ToArray();
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public IReadOnlyList<ReelStrip> Reels => _reels;

        /// <summary>
        /// Picks an independent, uniformly random stop on every reel. This is the only place
        /// where real outcomes are created.
        /// </summary>
        public SpinOutcome Generate()
        {
            var stops = new int[_reels.Length];
            var symbols = new int[_reels.Length];
            for (int reel = 0; reel < _reels.Length; reel++)
            {
                stops[reel] = _random.NextInt(_reels[reel].Length);
                symbols[reel] = _reels[reel].SymbolAt(stops[reel]);
            }

            return new SpinOutcome(stops, symbols);
        }

        /// <summary>
        /// Debug/demo helper: lands <paramref name="symbolId"/> on the payline of every reel
        /// (choosing randomly among the stops that show it). Lets a reviewer trigger rare
        /// features such as the jackpot on demand. Never called during normal play.
        /// </summary>
        public SpinOutcome GenerateForced(int symbolId)
        {
            var stops = new int[_reels.Length];
            var symbols = new int[_reels.Length];
            for (int reel = 0; reel < _reels.Length; reel++)
            {
                ReelStrip strip = _reels[reel];
                var candidates = new List<int>();
                for (int stop = 0; stop < strip.Length; stop++)
                {
                    if (strip.SymbolAt(stop) == symbolId)
                    {
                        candidates.Add(stop);
                    }
                }

                if (candidates.Count == 0)
                {
                    throw new ArgumentException($"Symbol {symbolId} does not appear on reel {reel}.", nameof(symbolId));
                }

                stops[reel] = candidates[_random.NextInt(candidates.Count)];
                symbols[reel] = symbolId;
            }

            return new SpinOutcome(stops, symbols);
        }
    }
}
