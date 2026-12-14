using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Progressive jackpot pool (bonus feature): a fixed share of every paid bet is added to
    /// the pool, and the whole pool is paid out when the jackpot symbol lines up. The pool
    /// then restarts from its seed amount.
    /// </summary>
    public sealed class ProgressiveJackpot
    {
        // Stored as a double so that fractional contributions (e.g. 2% of a 10-credit bet)
        // accumulate exactly instead of being lost to integer rounding.
        private double _pool;

        public ProgressiveJackpot(int seedAmount, double contributionRate)
            : this(seedAmount, contributionRate, seedAmount)
        {
        }

        public ProgressiveJackpot(int seedAmount, double contributionRate, double currentPool)
        {
            if (seedAmount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(seedAmount), seedAmount, "Seed must not be negative.");
            }

            if (contributionRate < 0 || contributionRate > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(contributionRate), contributionRate, "Rate must be between 0 and 1.");
            }

            SeedAmount = seedAmount;
            ContributionRate = contributionRate;
            _pool = Math.Max(currentPool, seedAmount);
        }

        public int SeedAmount { get; }

        /// <summary>Share of each paid bet added to the pool (0.02 = 2%).</summary>
        public double ContributionRate { get; }

        /// <summary>Whole credits currently in the pool.</summary>
        public int Pool => (int)Math.Min(Math.Floor(_pool), int.MaxValue);

        /// <summary>Exact pool value including fractions, for saving and restoring.</summary>
        public double ExactPool => _pool;

        public void Contribute(int bet)
        {
            if (bet < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bet), bet, "Bet must not be negative.");
            }

            _pool += bet * ContributionRate;
        }

        /// <summary>Pays out the whole credits in the pool and reseeds it.</summary>
        /// <returns>The number of credits won.</returns>
        public int Claim()
        {
            int won = Pool;
            double leftoverFraction = _pool - won;
            _pool = SeedAmount + leftoverFraction;
            return won;
        }

        public void Reset()
        {
            _pool = SeedAmount;
        }
    }
}
