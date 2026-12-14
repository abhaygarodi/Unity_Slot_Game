using System;
using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    public sealed class RandomNumberGeneratorTests
    {
        [Test]
        public void Crypto_ReturnsValuesWithinRange()
        {
            using (var random = new CryptoRandomNumberGenerator())
            {
                for (int i = 0; i < 10000; i++)
                {
                    int value = random.NextInt(20);
                    Assert.That(value, Is.InRange(0, 19));
                }
            }
        }

        [Test]
        public void Crypto_UpperBoundOfOne_AlwaysReturnsZero()
        {
            using (var random = new CryptoRandomNumberGenerator())
            {
                Assert.AreEqual(0, random.NextInt(1));
            }
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void Crypto_NonPositiveUpperBound_Throws(int maxExclusive)
        {
            using (var random = new CryptoRandomNumberGenerator())
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => random.NextInt(maxExclusive));
            }
        }

        /// <summary>
        /// Chi-square goodness-of-fit test: every stop on a 20-stop reel should come up equally
        /// often. With 19 degrees of freedom, a statistic above 60 has a probability of about
        /// 3 in a million for a fair generator, so this test is effectively never flaky.
        /// </summary>
        [Test]
        public void Crypto_IsUniformAcrossReelStops()
        {
            const int buckets = 20;
            const int samples = 200000;
            var counts = new int[buckets];
            using (var random = new CryptoRandomNumberGenerator())
            {
                for (int i = 0; i < samples; i++)
                {
                    counts[random.NextInt(buckets)]++;
                }
            }

            double expected = (double)samples / buckets;
            double chiSquare = 0;
            foreach (int count in counts)
            {
                chiSquare += (count - expected) * (count - expected) / expected;
            }

            Assert.Less(chiSquare, 60.0, $"Distribution looks biased (chi-square = {chiSquare:F1}).");
        }

        [Test]
        public void Seeded_SameSeed_ProducesSameSequence()
        {
            var first = new SeededRandomNumberGenerator(1234);
            var second = new SeededRandomNumberGenerator(1234);
            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(first.NextInt(1000), second.NextInt(1000));
            }
        }

        [Test]
        public void Factory_ProvidesSecureGeneratorInEditor()
        {
            IRandomNumberGenerator random = RandomNumberGeneratorFactory.CreateSecureOrFallback(out bool isSecure);
            Assert.IsTrue(isSecure);
            Assert.IsInstanceOf<CryptoRandomNumberGenerator>(random);
        }
    }
}
