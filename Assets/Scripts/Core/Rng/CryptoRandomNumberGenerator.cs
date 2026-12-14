using System;
using System.Security.Cryptography;

namespace SlotGame.Core
{
    /// <summary>
    /// Production RNG backed by the platform's cryptographically secure generator (CSPRNG).
    /// </summary>
    /// <remarks>
    /// Unlike <see cref="System.Random"/> or <c>UnityEngine.Random</c>, a CSPRNG cannot be
    /// predicted from previously observed outcomes, which is what "fair and unpredictable"
    /// means for a slot machine. In WebGL builds the runtime maps this onto the browser's
    /// <c>crypto.getRandomValues</c>.
    /// </remarks>
    public sealed class CryptoRandomNumberGenerator : IRandomNumberGenerator, IDisposable
    {
        private const ulong TwoToThe32 = 1UL << 32;

        private readonly RandomNumberGenerator _generator = RandomNumberGenerator.Create();
        private readonly byte[] _buffer = new byte[sizeof(uint)];

        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "Upper bound must be positive.");
            }

            if (maxExclusive == 1)
            {
                return 0;
            }

            // Taking a raw 32-bit value modulo N favours small results whenever 2^32 is not a
            // multiple of N ("modulo bias"). Rejection sampling removes the bias: only values
            // below the largest multiple of N that fits in 32 bits are accepted, anything above
            // is redrawn. For N = 20 a redraw happens about once in a billion calls.
            ulong range = (ulong)maxExclusive;
            ulong acceptBelow = TwoToThe32 - (TwoToThe32 % range);

            while (true)
            {
                _generator.GetBytes(_buffer);
                uint sample = BitConverter.ToUInt32(_buffer, 0);
                if (sample < acceptBelow)
                {
                    return (int)(sample % range);
                }
            }
        }

        public void Dispose()
        {
            _generator.Dispose();
        }
    }
}
