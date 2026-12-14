using System;
using System.Collections.Generic;
using System.Linq;

namespace SlotGame.Core
{
    /// <summary>
    /// The ordered, circular band of symbols printed on one reel (the "virtual reel strip").
    /// </summary>
    /// <remarks>
    /// Symbols are identified by integer ids (the index of the symbol in the machine config).
    /// The RNG picks a <em>stop index</em> on the strip uniformly at random. Rarer symbols
    /// simply appear fewer times on the strip, which is how real slot machines weight
    /// outcomes while keeping every stop equally likely.
    /// </remarks>
    public sealed class ReelStrip
    {
        private readonly int[] _symbols;

        public ReelStrip(IEnumerable<int> symbols)
        {
            if (symbols == null)
            {
                throw new ArgumentNullException(nameof(symbols));
            }

            _symbols = symbols.ToArray();
            if (_symbols.Length == 0)
            {
                throw new ArgumentException("A reel strip needs at least one symbol.", nameof(symbols));
            }

            if (_symbols.Any(symbol => symbol < 0))
            {
                throw new ArgumentException("Symbol ids must not be negative.", nameof(symbols));
            }
        }

        /// <summary>Number of stops on the strip.</summary>
        public int Length => _symbols.Length;

        /// <summary>The symbols in strip order.</summary>
        public IReadOnlyList<int> Symbols => _symbols;

        /// <summary>
        /// Symbol at a stop. The strip is circular, so any integer (including negative ones
        /// and values past the end) wraps around.
        /// </summary>
        public int SymbolAt(int stopIndex)
        {
            return _symbols[Wrap(stopIndex)];
        }

        /// <summary>Maps any integer onto a valid stop index in [0, Length).</summary>
        public int Wrap(int index)
        {
            int remainder = index % _symbols.Length;
            return remainder < 0 ? remainder + _symbols.Length : remainder;
        }

        /// <summary>How many stops show <paramref name="symbolId"/>.</summary>
        public int CountOf(int symbolId)
        {
            int count = 0;
            foreach (int symbol in _symbols)
            {
                if (symbol == symbolId)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
