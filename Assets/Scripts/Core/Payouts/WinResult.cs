namespace SlotGame.Core
{
    /// <summary>
    /// Result of evaluating the payline for one spin.
    /// </summary>
    public readonly struct WinResult
    {
        public const int NoSymbol = -1;

        public static readonly WinResult NoWin = new WinResult(NoSymbol, 0, 0, false);

        public WinResult(int symbolId, int linePayout, int freeSpinsAwarded, bool awardsJackpot)
        {
            SymbolId = symbolId;
            LinePayout = linePayout;
            FreeSpinsAwarded = freeSpinsAwarded;
            AwardsJackpot = awardsJackpot;
        }

        /// <summary>True when every reel shows the same symbol on the payline.</summary>
        public bool IsWin => SymbolId != NoSymbol;

        /// <summary>The matching symbol, or <see cref="NoSymbol"/>.</summary>
        public int SymbolId { get; }

        /// <summary>Credits from the paytable (bet × multiplier), excluding any jackpot.</summary>
        public int LinePayout { get; }

        public int FreeSpinsAwarded { get; }

        public bool AwardsJackpot { get; }
    }
}
