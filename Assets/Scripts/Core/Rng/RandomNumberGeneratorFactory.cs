using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Creates the RNG used for real play.
    /// </summary>
    public static class RandomNumberGeneratorFactory
    {
        /// <summary>
        /// Returns a <see cref="CryptoRandomNumberGenerator"/>. If the platform cannot provide a
        /// secure generator, falls back to a PRNG seeded from the clock and a GUID so the game
        /// still runs, and reports that through <paramref name="isCryptographicallySecure"/>.
        /// </summary>
        public static IRandomNumberGenerator CreateSecureOrFallback(out bool isCryptographicallySecure)
        {
            try
            {
                var secureGenerator = new CryptoRandomNumberGenerator();
                secureGenerator.NextInt(2); // Probe once: some platforms only fail on first use.
                isCryptographicallySecure = true;
                return secureGenerator;
            }
            catch (Exception exception) when (exception is PlatformNotSupportedException
                                              || exception is NotSupportedException
                                              || exception is System.Security.Cryptography.CryptographicException)
            {
                isCryptographicallySecure = false;
                int seed = unchecked(Environment.TickCount ^ Guid.NewGuid().GetHashCode());
                return new SeededRandomNumberGenerator(seed);
            }
        }
    }
}
