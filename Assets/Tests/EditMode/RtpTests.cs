using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    /// <summary>
    /// Verifies the machine's maths: the analytical RTP and a Monte Carlo simulation that
    /// plays half a million real spins through <see cref="SlotSession"/> must agree.
    /// </summary>
    public sealed class RtpTests
    {
        [Test]
        public void ClassicLayout_TheoreticalValues()
        {
            RtpReport report = RtpCalculator.Calculate(ClassicMachineLayout.CreateReelStrips(), ClassicMachineLayout.CreatePaytable());

            // (10/20)^3 + (5/20)^3 + (3/20)^3 + (2/20)^3
            Assert.AreEqual(0.125 + 0.015625 + 0.003375 + 0.001, report.HitFrequency, 1e-12);
            // 3*0.125 + 15*0.015625 + 40*0.003375 + 100*0.001
            Assert.AreEqual(0.844375, report.BaseReturn, 1e-12);
            // 5 free spins * 0.015625
            Assert.AreEqual(0.078125, report.FreeSpinsPerSpin, 1e-12);
            Assert.AreEqual(0.844375 / (1 - 0.078125), report.ReturnToPlayerExcludingJackpot, 1e-12);
            Assert.That(report.ReturnToPlayerExcludingJackpot, Is.InRange(0.88, 0.96));
        }

        [Test]
        public void Simulation_MatchesTheoreticalRtp()
        {
            const int paidSpins = 500000;
            const int bet = 10;

            var reels = ClassicMachineLayout.CreateReelStrips();
            var paytable = ClassicMachineLayout.CreatePaytable();
            var wallet = new CreditWallet(int.MaxValue / 2);
            // Contribution rate 0 so the jackpot doesn't distort the line-win RTP being measured.
            var jackpot = new ProgressiveJackpot(0, 0);
            var session = new SlotSession(
                new SpinOutcomeGenerator(reels, new SeededRandomNumberGenerator(20261216)),
                new PayoutEvaluator(paytable),
                wallet,
                jackpot);

            long totalStaked = 0;
            long totalLineWins = 0;
            long winningSpins = 0;
            long totalSpins = 0;

            for (int i = 0; i < paidSpins; i++)
            {
                totalStaked += bet;
                do
                {
                    SpinRound round = session.Spin(bet);
                    totalSpins++;
                    totalLineWins += round.Win.LinePayout;
                    if (round.Win.IsWin)
                    {
                        winningSpins++;
                    }
                }
                while (session.HasFreeSpins);
            }

            RtpReport report = RtpCalculator.Calculate(reels, paytable);
            double measuredRtp = (double)totalLineWins / totalStaked;
            double measuredHitFrequency = (double)winningSpins / totalSpins;

            // Standard error of the measured RTP over 500k spins is about 0.007.
            Assert.AreEqual(report.ReturnToPlayerExcludingJackpot, measuredRtp, 0.03);
            Assert.AreEqual(report.HitFrequency, measuredHitFrequency, 0.003);
            Assert.AreEqual(report.SpinsPerPaidSpin, (double)totalSpins / paidSpins, 0.01);
        }
    }
}
