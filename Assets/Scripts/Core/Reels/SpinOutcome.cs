using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>
    /// Where every reel stops for one spin, and which symbol ends up on the payline.
    /// Decided by the RNG before any reel starts moving.
    /// </summary>
    public sealed class SpinOutcome
    {
        private readonly int[] _stopIndices;
        private readonly int[] _paylineSymbols;

        public SpinOutcome(IReadOnlyList<int> stopIndices, IReadOnlyList<int> paylineSymbols)
        {
            if (stopIndices == null)
            {
                throw new ArgumentNullException(nameof(stopIndices));
            }

            if (paylineSymbols == null)
            {
                throw new ArgumentNullException(nameof(paylineSymbols));
            }

            if (stopIndices.Count != paylineSymbols.Count || stopIndices.Count == 0)
            {
                throw new ArgumentException("Expected one stop index and one payline symbol per reel.");
            }

            _stopIndices = Copy(stopIndices);
            _paylineSymbols = Copy(paylineSymbols);
        }

        /// <summary>Stop index for each reel, left to right.</summary>
        public IReadOnlyList<int> StopIndices => _stopIndices;

        /// <summary>Symbol shown on the payline for each reel, left to right.</summary>
        public IReadOnlyList<int> PaylineSymbols => _paylineSymbols;

        public int ReelCount => _stopIndices.Length;

        private static int[] Copy(IReadOnlyList<int> source)
        {
            var copy = new int[source.Count];
            for (int i = 0; i < copy.Length; i++)
            {
                copy[i] = source[i];
            }

            return copy;
        }
    }
}
