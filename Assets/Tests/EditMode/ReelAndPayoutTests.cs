using System;
using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    public sealed class ReelAndPayoutTests
    {
        private const int Cherry = ClassicMachineLayout.Cherry;
        private const int Bell = ClassicMachineLayout.Bell;
        private const int Bar = ClassicMachineLayout.Bar;
        private const int Seven = ClassicMachineLayout.Seven;

        private PayoutEvaluator _evaluator;

        [SetUp]
        public void SetUp()
        {
            _evaluator = new PayoutEvaluator(ClassicMachineLayout.CreatePaytable());
        }

        [Test]
        public void ReelStrip_WrapsNegativeAndOverflowingIndices()
        {
            var strip = new ReelStrip(new[] { 0, 1, 2, 3 });
            Assert.AreEqual(3, strip.SymbolAt(-1));
            Assert.AreEqual(0, strip.SymbolAt(4));
            Assert.AreEqual(2, strip.SymbolAt(10));
            Assert.AreEqual(1, strip.SymbolAt(-7));
        }

        [Test]
        public void ReelStrip_RejectsEmptyStrip()
        {
            Assert.Throws<ArgumentException>(() => new ReelStrip(new int[0]));
        }

        [Test]
        public void ClassicLayout_EveryReelHasExpectedSymbolCounts()
        {
            foreach (ReelStrip reel in ClassicMachineLayout.CreateReelStrips())
            {
                Assert.AreEqual(20, reel.Length);
                Assert.AreEqual(10, reel.CountOf(Cherry));
                Assert.AreEqual(5, reel.CountOf(Bell));
                Assert.AreEqual(3, reel.CountOf(Bar));
                Assert.AreEqual(2, reel.CountOf(Seven));
            }
        }

        [TestCase(Cherry, 10, 30)]
        [TestCase(Bell, 10, 150)]
        [TestCase(Bar, 25, 1000)]
        [TestCase(Seven, 10, 1000)]
        public void ThreeOfAKind_PaysBetTimesMultiplier(int symbol, int bet, int expectedPayout)
        {
            WinResult result = _evaluator.Evaluate(new[] { symbol, symbol, symbol }, bet);

            Assert.IsTrue(result.IsWin);
            Assert.AreEqual(symbol, result.SymbolId);
            Assert.AreEqual(expectedPayout, result.LinePayout);
        }

        [Test]
        public void MixedSymbols_DoNotWin()
        {
            WinResult result = _evaluator.Evaluate(new[] { Seven, Seven, Cherry }, 100);

            Assert.IsFalse(result.IsWin);
            Assert.AreEqual(0, result.LinePayout);
            Assert.AreEqual(WinResult.NoSymbol, result.SymbolId);
        }

        [Test]
        public void ThreeBells_AwardFreeSpins_AndThreeSevens_AwardJackpot()
        {
            Assert.AreEqual(5, _evaluator.Evaluate(new[] { Bell, Bell, Bell }, 10).FreeSpinsAwarded);
            Assert.IsTrue(_evaluator.Evaluate(new[] { Seven, Seven, Seven }, 10).AwardsJackpot);
            Assert.IsFalse(_evaluator.Evaluate(new[] { Bar, Bar, Bar }, 10).AwardsJackpot);
        }

        [Test]
        public void SymbolWithoutPayRule_NeverPays()
        {
            WinResult result = _evaluator.Evaluate(new[] { 42, 42, 42 }, 10);
            Assert.IsFalse(result.IsWin);
        }

        [Test]
        public void Paytable_RejectsDuplicateRules()
        {
            Assert.Throws<ArgumentException>(() => new Paytable(new[]
            {
                new PayRule(Cherry, 3, 0, false),
                new PayRule(Cherry, 5, 0, false),
            }));
        }

        [Test]
        public void Generator_StopsMatchPaylineSymbols()
        {
            var reels = ClassicMachineLayout.CreateReelStrips();
            var generator = new SpinOutcomeGenerator(reels, new SeededRandomNumberGenerator(7));
            for (int spin = 0; spin < 1000; spin++)
            {
                SpinOutcome outcome = generator.Generate();
                for (int reel = 0; reel < reels.Count; reel++)
                {
                    Assert.AreEqual(reels[reel].SymbolAt(outcome.StopIndices[reel]), outcome.PaylineSymbols[reel]);
                }
            }
        }

        [Test]
        public void Generator_ForcedOutcome_LandsRequestedSymbolOnEveryReel()
        {
            var reels = ClassicMachineLayout.CreateReelStrips();
            var generator = new SpinOutcomeGenerator(reels, new SeededRandomNumberGenerator(3));
            SpinOutcome outcome = generator.GenerateForced(Seven);

            for (int reel = 0; reel < reels.Count; reel++)
            {
                Assert.AreEqual(Seven, outcome.PaylineSymbols[reel]);
                Assert.AreEqual(Seven, reels[reel].SymbolAt(outcome.StopIndices[reel]));
            }
        }
    }
}
