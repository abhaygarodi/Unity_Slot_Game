namespace SlotGame.Core
{
    /// <summary>
    /// Everything that happened in one settled spin. The presentation layer only reads this,
    /// it never decides anything itself.
    /// </summary>
    public sealed class SpinRound
    {
        public SpinRound(
            SpinOutcome outcome,
            WinResult win,
            int stake,
            bool wasFreeSpin,
            int jackpotWon,
            int freeSpinsRemaining,
            int balanceAfter)
        {
            Outcome = outcome;
            Win = win;
            Stake = stake;
            WasFreeSpin = wasFreeSpin;
            JackpotWon = jackpotWon;
            FreeSpinsRemaining = freeSpinsRemaining;
            BalanceAfter = balanceAfter;
        }

        public SpinOutcome Outcome { get; }

        public WinResult Win { get; }

        /// <summary>The bet this spin was played at (free spins use the bet that triggered them).</summary>
        public int Stake { get; }

        /// <summary>True if no credits were taken for this spin.</summary>
        public bool WasFreeSpin { get; }

        /// <summary>Credits won from the progressive pool (0 unless the jackpot hit).</summary>
        public int JackpotWon { get; }

        /// <summary>Line win plus jackpot.</summary>
        public int TotalPayout => Win.LinePayout + JackpotWon;

        /// <summary>Free spins left after this spin, including any it just awarded.</summary>
        public int FreeSpinsRemaining { get; }

        /// <summary>Wallet balance once the spin is fully settled.</summary>
        public int BalanceAfter { get; }

        /// <summary>Balance after the stake was taken but before winnings were paid (for the HUD).</summary>
        public int BalanceBeforePayout => BalanceAfter - TotalPayout;
    }
}
