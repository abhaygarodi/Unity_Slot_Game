using System;

namespace SlotGame.Core
{
    /// <summary>
    /// The authoritative game model, in the role a game server plays for a real slot machine.
    /// </summary>
    /// <remarks>
    /// A spin is settled in a single step: take the stake (or use a free spin), fund the
    /// jackpot, draw the outcome from the RNG, evaluate it, and pay the wallet. Only then
    /// does the presentation layer animate the reels towards the already-known result. The
    /// animation therefore cannot influence the outcome, and an interrupted animation (tab
    /// closed mid-spin) cannot lose a win.
    /// </remarks>
    public sealed class SlotSession
    {
        private readonly SpinOutcomeGenerator _outcomeGenerator;
        private readonly PayoutEvaluator _payoutEvaluator;

        public SlotSession(
            SpinOutcomeGenerator outcomeGenerator,
            PayoutEvaluator payoutEvaluator,
            CreditWallet wallet,
            ProgressiveJackpot jackpot)
        {
            _outcomeGenerator = outcomeGenerator ?? throw new ArgumentNullException(nameof(outcomeGenerator));
            _payoutEvaluator = payoutEvaluator ?? throw new ArgumentNullException(nameof(payoutEvaluator));
            Wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            Jackpot = jackpot ?? throw new ArgumentNullException(nameof(jackpot));
        }

        public CreditWallet Wallet { get; }

        public ProgressiveJackpot Jackpot { get; }

        public int FreeSpinsRemaining { get; private set; }

        /// <summary>Bet used for free spins: the bet of the spin that triggered them.</summary>
        public int FreeSpinBet { get; private set; }

        public bool HasFreeSpins => FreeSpinsRemaining > 0;

        public bool CanSpin(int bet)
        {
            return HasFreeSpins || (bet > 0 && Wallet.CanAfford(bet));
        }

        /// <summary>Plays one spin with a real RNG outcome.</summary>
        public SpinRound Spin(int bet)
        {
            return Resolve(bet, null);
        }

        /// <summary>Plays one spin that lands <paramref name="symbolId"/> on every reel (debug/demo only).</summary>
        public SpinRound SpinForced(int bet, int symbolId)
        {
            return Resolve(bet, symbolId);
        }

        /// <summary>Restores free spins from a save file.</summary>
        public void RestoreFreeSpins(int remaining, int bet)
        {
            if (remaining < 0 || bet < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(remaining), "Free spin state must not be negative.");
            }

            FreeSpinsRemaining = bet > 0 ? remaining : 0;
            FreeSpinBet = FreeSpinsRemaining > 0 ? bet : 0;
        }

        public void ClearFreeSpins()
        {
            FreeSpinsRemaining = 0;
            FreeSpinBet = 0;
        }

        private SpinRound Resolve(int requestedBet, int? forcedSymbolId)
        {
            if (!CanSpin(requestedBet))
            {
                throw new InvalidOperationException("Cannot spin: insufficient credits and no free spins.");
            }

            // 1. Pay for the spin: either consume a free spin or debit the wallet.
            bool isFreeSpin = HasFreeSpins;
            int stake;
            if (isFreeSpin)
            {
                stake = FreeSpinBet;
                FreeSpinsRemaining--;
            }
            else
            {
                stake = requestedBet;
                Wallet.TryDebit(stake);
                Jackpot.Contribute(stake); // Only real wagers fund the progressive pool.
            }

            // 2. Draw the outcome and evaluate the payline.
            SpinOutcome outcome = forcedSymbolId.HasValue
                ? _outcomeGenerator.GenerateForced(forcedSymbolId.Value)
                : _outcomeGenerator.Generate();
            WinResult win = _payoutEvaluator.Evaluate(outcome.PaylineSymbols, stake);

            // 3. Settle: jackpot, wallet, and any free spins (re-triggers keep the same bet).
            int jackpotWon = win.AwardsJackpot ? Jackpot.Claim() : 0;
            int totalPayout = win.LinePayout + jackpotWon;
            if (totalPayout > 0)
            {
                Wallet.Credit(totalPayout);
            }

            if (win.FreeSpinsAwarded > 0)
            {
                if (!isFreeSpin)
                {
                    FreeSpinBet = stake;
                }

                FreeSpinsRemaining += win.FreeSpinsAwarded;
            }

            if (FreeSpinsRemaining == 0)
            {
                FreeSpinBet = 0;
            }

            return new SpinRound(outcome, win, stake, isFreeSpin, jackpotWon, FreeSpinsRemaining, Wallet.Balance);
        }
    }
}
