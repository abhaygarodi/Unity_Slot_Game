namespace SlotGame.Core
{
    /// <summary>
    /// A source of uniformly distributed random integers.
    /// </summary>
    /// <remarks>
    /// Game logic depends on this abstraction rather than on a concrete generator, so the
    /// shipped game can use a cryptographically secure RNG while unit tests and the RTP
    /// simulation use a seeded, reproducible one.
    /// </remarks>
    public interface IRandomNumberGenerator
    {
        /// <summary>Returns a uniformly distributed integer in the range [0, <paramref name="maxExclusive"/>).</summary>
        /// <param name="maxExclusive">Exclusive upper bound. Must be greater than zero.</param>
        int NextInt(int maxExclusive);
    }
}
