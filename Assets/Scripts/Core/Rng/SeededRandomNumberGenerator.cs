using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Deterministic pseudo-random generator. The same seed always yields the same sequence,
    /// which makes unit tests and the RTP simulation reproducible. Not used for real play.
    /// </summary>
    public sealed class SeededRandomNumberGenerator : IRandomNumberGenerator
    {
        private readonly Random _random;

        public SeededRandomNumberGenerator(int seed)
        {
            _random = new Random(seed);
        }

        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "Upper bound must be positive.");
            }

            return _random.Next(maxExclusive);
        }
    }
}
