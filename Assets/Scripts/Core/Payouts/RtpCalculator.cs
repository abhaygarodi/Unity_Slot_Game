using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>
    /// Theoretical maths of the machine, derived exactly from the reel strips and paytable.
    /// </summary>
    public sealed class RtpReport
    {
        public RtpReport(
            IReadOnlyDictionary<int, double> lineProbabilityBySymbol,
            double hitFrequency,
            double baseReturn,
            double freeSpinsPerSpin,
            double spinsPerPaidSpin)
        {
            LineProbabilityBySymbol = lineProbabilityBySymbol;
            HitFrequency = hitFrequency;
            BaseReturn = baseReturn;
            FreeSpinsPerSpin = freeSpinsPerSpin;
            SpinsPerPaidSpin = spinsPerPaidSpin;
        }

        /// <summary>Chance that a single spin lines up three of each symbol.</summary>
        public IReadOnlyDictionary<int, double> LineProbabilityBySymbol { get; }

        /// <summary>Chance that a spin wins anything.</summary>
        public double HitFrequency { get; }

        /// <summary>Expected line win per spin as a fraction of the bet.</summary>
        public double BaseReturn { get; }

        /// <summary>Expected number of free spins awarded per spin.</summary>
        public double FreeSpinsPerSpin { get; }

        /// <summary>Total spins (paid + free) one paid spin leads to on average.</summary>
        public double SpinsPerPaidSpin { get; }

        /// <summary>
        /// Return to player excluding the progressive jackpot pool. In the long run the pool
        /// returns its contribution rate on top of this.
        /// </summary>
        public double ReturnToPlayerExcludingJackpot => BaseReturn * SpinsPerPaidSpin;
    }

    /// <summary>
    /// Computes RTP and hit frequency analytically.
    /// </summary>
    /// <remarks>
    /// Reels are independent and every stop is equally likely, so the chance of three of a
    /// symbol is the product of (stops showing it / strip length) across the reels. Free
    /// spins form a branching process: each spin awards F free spins on average, so one paid
    /// spin leads to 1 + F + F² + … = 1 / (1 − F) spins in total.
    /// </remarks>
    public static class RtpCalculator
    {
        public static RtpReport Calculate(IReadOnlyList<ReelStrip> reels, Paytable paytable)
        {
            if (reels == null || reels.Count == 0)
            {
                throw new ArgumentException("At least one reel is required.", nameof(reels));
            }

            if (paytable == null)
            {
                throw new ArgumentNullException(nameof(paytable));
            }

            var probabilities = new Dictionary<int, double>();
            double hitFrequency = 0;
            double baseReturn = 0;
            double freeSpinsPerSpin = 0;

            foreach (PayRule rule in paytable.Rules)
            {
                double probability = 1;
                foreach (ReelStrip reel in reels)
                {
                    probability *= (double)reel.CountOf(rule.SymbolId) / reel.Length;
                }

                probabilities[rule.SymbolId] = probability;
                hitFrequency += probability;
                baseReturn += probability * rule.Multiplier;
                freeSpinsPerSpin += probability * rule.FreeSpins;
            }

            if (freeSpinsPerSpin >= 1)
            {
                throw new InvalidOperationException("Free spins would never end: expected free spins per spin must be below 1.");
            }

            double spinsPerPaidSpin = 1 / (1 - freeSpinsPerSpin);
            return new RtpReport(probabilities, hitFrequency, baseReturn, freeSpinsPerSpin, spinsPerPaidSpin);
        }
    }
}
