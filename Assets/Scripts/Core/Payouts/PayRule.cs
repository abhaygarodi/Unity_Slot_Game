using System;

namespace SlotGame.Core
{
    /// <summary>
    /// What a line of identical symbols pays.
    /// </summary>
    public readonly struct PayRule
    {
        public PayRule(int symbolId, int multiplier, int freeSpins, bool awardsJackpot)
        {
            if (symbolId < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(symbolId), symbolId, "Symbol id must not be negative.");
            }

            if (multiplier < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(multiplier), multiplier, "Multiplier must not be negative.");
            }

            if (freeSpins < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(freeSpins), freeSpins, "Free spins must not be negative.");
            }

            SymbolId = symbolId;
            Multiplier = multiplier;
            FreeSpins = freeSpins;
            AwardsJackpot = awardsJackpot;
        }

        public int SymbolId { get; }

        /// <summary>Line win = bet × multiplier.</summary>
        public int Multiplier { get; }

        /// <summary>Free spins awarded on top of the line win (bonus feature).</summary>
        public int FreeSpins { get; }

        /// <summary>Whether this line also wins the progressive jackpot pool (bonus feature).</summary>
        public bool AwardsJackpot { get; }
    }
}
