using System;
using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    public sealed class SlotSessionTests
    {
        private const int Bet = 10;

        private CreditWallet _wallet;
        private ProgressiveJackpot _jackpot;
        private SlotSession _session;

        [SetUp]
        public void SetUp()
        {
            _wallet = new CreditWallet(1000);
            _jackpot = new ProgressiveJackpot(1000, 0.02);
            var generator = new SpinOutcomeGenerator(ClassicMachineLayout.CreateReelStrips(), new SeededRandomNumberGenerator(99));
            _session = new SlotSession(generator, new PayoutEvaluator(ClassicMachineLayout.CreatePaytable()), _wallet, _jackpot);
        }

        [Test]
        public void PaidSpin_DebitsStake_AndCreditsWinnings()
        {
            SpinRound round = _session.Spin(Bet);

            Assert.IsFalse(round.WasFreeSpin);
            Assert.AreEqual(Bet, round.Stake);
            Assert.AreEqual(1000 - Bet + round.TotalPayout, _wallet.Balance);
            Assert.AreEqual(_wallet.Balance, round.BalanceAfter);
            Assert.AreEqual(1000 - Bet, round.BalanceBeforePayout);
        }

        [Test]
        public void PaidSpin_FundsTheJackpot()
        {
            _session.SpinForced(Bet, ClassicMachineLayout.Cherry);
            Assert.AreEqual(1000 + Bet * 0.02, _jackpot.ExactPool, 1e-9);
        }

        [Test]
        public void ThreeSevens_PayLineWinPlusWholeJackpot_ThenReseedPool()
        {
            _jackpot = new ProgressiveJackpot(1000, 0.02, 2500);
            var generator = new SpinOutcomeGenerator(ClassicMachineLayout.CreateReelStrips(), new SeededRandomNumberGenerator(1));
            _session = new SlotSession(generator, new PayoutEvaluator(ClassicMachineLayout.CreatePaytable()), _wallet, _jackpot);

            SpinRound round = _session.SpinForced(Bet, ClassicMachineLayout.Seven);

            Assert.AreEqual(Bet * 100, round.Win.LinePayout);
            Assert.AreEqual(2500, round.JackpotWon); // 2500 + 0.2 contribution, whole credits only
            Assert.AreEqual(1000 - Bet + Bet * 100 + 2500, _wallet.Balance);
            Assert.AreEqual(1000, _jackpot.Pool);
        }

        [Test]
        public void ThreeBells_AwardFreeSpins_PlayedAtTriggeringBet_WithoutDebit()
        {
            SpinRound trigger = _session.SpinForced(50, ClassicMachineLayout.Bell);
            Assert.AreEqual(5, trigger.FreeSpinsRemaining);
            Assert.AreEqual(50, _session.FreeSpinBet);

            int balanceAfterTrigger = _wallet.Balance;
            double poolAfterTrigger = _jackpot.ExactPool;

            // The requested bet is ignored while free spins are active.
            SpinRound freeSpin = _session.SpinForced(10, ClassicMachineLayout.Cherry);

            Assert.IsTrue(freeSpin.WasFreeSpin);
            Assert.AreEqual(50, freeSpin.Stake);
            Assert.AreEqual(4, freeSpin.FreeSpinsRemaining);
            Assert.AreEqual(balanceAfterTrigger + 50 * 3, _wallet.Balance);
            Assert.AreEqual(poolAfterTrigger, _jackpot.ExactPool, 1e-9, "Free spins must not fund the jackpot.");
        }

        [Test]
        public void FreeSpins_CanRetrigger()
        {
            _session.SpinForced(Bet, ClassicMachineLayout.Bell);
            SpinRound retrigger = _session.SpinForced(Bet, ClassicMachineLayout.Bell);

            Assert.IsTrue(retrigger.WasFreeSpin);
            Assert.AreEqual(5 - 1 + 5, retrigger.FreeSpinsRemaining);
        }

        [Test]
        public void FreeSpinBet_IsClearedWhenFreeSpinsRunOut()
        {
            _session.RestoreFreeSpins(1, 25);
            _session.SpinForced(Bet, ClassicMachineLayout.Cherry);

            Assert.IsFalse(_session.HasFreeSpins);
            Assert.AreEqual(0, _session.FreeSpinBet);
        }

        [Test]
        public void CannotSpin_WithoutCreditsOrFreeSpins()
        {
            _wallet.SetBalance(5);

            Assert.IsFalse(_session.CanSpin(Bet));
            Assert.Throws<InvalidOperationException>(() => _session.Spin(Bet));
            Assert.AreEqual(5, _wallet.Balance, "A rejected spin must not touch the wallet.");
        }

        [Test]
        public void FreeSpins_CanBePlayedWithAnEmptyWallet()
        {
            _wallet.SetBalance(0);
            _session.RestoreFreeSpins(2, 10);

            Assert.IsTrue(_session.CanSpin(Bet));
            Assert.DoesNotThrow(() => _session.Spin(Bet));
        }

        [Test]
        public void Wallet_RejectsOverdraft()
        {
            var wallet = new CreditWallet(20);
            Assert.IsFalse(wallet.TryDebit(25));
            Assert.AreEqual(20, wallet.Balance);
            Assert.IsTrue(wallet.TryDebit(20));
            Assert.AreEqual(0, wallet.Balance);
        }

        [Test]
        public void Wallet_RaisesBalanceChanged()
        {
            var wallet = new CreditWallet(100);
            int observed = -1;
            wallet.BalanceChanged += balance => observed = balance;

            wallet.Credit(50);

            Assert.AreEqual(150, observed);
        }

        [Test]
        public void Jackpot_AccumulatesFractionalContributions()
        {
            var jackpot = new ProgressiveJackpot(1000, 0.02);
            for (int i = 0; i < 5; i++)
            {
                jackpot.Contribute(10); // 0.2 credits each
            }

            Assert.AreEqual(1001, jackpot.Pool);
        }
    }
}
