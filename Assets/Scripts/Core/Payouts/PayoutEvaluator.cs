using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>
    /// Applies the winning rule: the player wins only when <b>all</b> reels show the same
    /// symbol on the payline. The payout comes from that symbol's <see cref="PayRule"/>.
    /// </summary>
    public sealed class PayoutEvaluator
    {
        private readonly Paytable _paytable;

        public PayoutEvaluator(Paytable paytable)
        {
            _paytable = paytable ?? throw new ArgumentNullException(nameof(paytable));
        }

        public Paytable Paytable => _paytable;

        public WinResult Evaluate(IReadOnlyList<int> paylineSymbols, int bet)
        {
            if (paylineSymbols == null || paylineSymbols.Count == 0)
            {
                throw new ArgumentException("At least one payline symbol is required.", nameof(paylineSymbols));
            }

            if (bet < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bet), bet, "Bet must not be negative.");
            }

            int firstSymbol = paylineSymbols[0];
            for (int reel = 1; reel < paylineSymbols.Count; reel++)
            {
                if (paylineSymbols[reel] != firstSymbol)
                {
                    return WinResult.NoWin;
                }
            }

            // A symbol without a pay rule never pays, even as three of a kind.
            if (!_paytable.TryGetRule(firstSymbol, out PayRule rule))
            {
                return WinResult.NoWin;
            }

            int linePayout = checked(bet * rule.Multiplier);
            return new WinResult(firstSymbol, linePayout, rule.FreeSpins, rule.AwardsJackpot);
        }
    }
}
