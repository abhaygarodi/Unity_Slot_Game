using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>
    /// Default maths of the shipped 3-reel machine: symbol ids, reel strips and paytable.
    /// </summary>
    /// <remarks>
    /// This is the single source of truth for the <em>initial</em> values: the editor builder
    /// uses it to create the <c>SlotMachineConfig</c> asset, and the unit tests use it to
    /// verify the RTP. At runtime the game reads the (designer-editable) config asset, and
    /// the in-game paytable recomputes the RTP from whatever the asset contains.
    ///
    /// Design targets: about 1 winning spin in 7 (14.5% hit frequency) and a return to
    /// player of about 92% before the progressive jackpot (about 94% including it).
    /// </remarks>
    public static class ClassicMachineLayout
    {
        public const int Cherry = 0;
        public const int Bell = 1;
        public const int Bar = 2;
        public const int Seven = 3;
        public const int SymbolCount = 4;

        public const int StartingCredits = 1000;
        public const int JackpotSeed = 1000;
        public const double JackpotContributionRate = 0.02;

        public static readonly int[] BetOptions = { 10, 25, 50, 100 };

        public static readonly string[] SymbolNames = { "Cherry", "Bell", "Bar", "Seven" };

        // Short aliases keep the strip tables readable.
        private const int C = Cherry;
        private const int B = Bell;
        private const int R = Bar;
        private const int S = Seven;

        // 20 stops per reel: 10 Cherry, 5 Bell, 3 Bar, 2 Seven. Same symbol counts on every
        // reel, but in a different order, so the reels don't look like copies of each other.
        // Rare symbols are spread out so neighbours above and below the payline vary.
        private static readonly int[][] Strips =
        {
            new[] { C, B, C, R, C, S, C, B, C, R, C, B, C, S, C, B, C, R, C, B },
            new[] { C, R, C, B, C, B, C, S, C, R, C, B, C, B, C, S, C, R, C, B },
            new[] { C, B, C, S, C, R, C, B, C, B, C, R, C, S, C, B, C, R, C, B },
        };

        public static int ReelCount => Strips.Length;

        /// <summary>Symbols of one reel strip, in order.</summary>
        public static IReadOnlyList<int> GetStripSymbols(int reel)
        {
            return Strips[reel];
        }

        public static IReadOnlyList<ReelStrip> CreateReelStrips()
        {
            var reels = new ReelStrip[Strips.Length];
            for (int i = 0; i < Strips.Length; i++)
            {
                reels[i] = new ReelStrip(Strips[i]);
            }

            return reels;
        }

        /// <summary>
        /// Three of a kind on the payline pays bet × multiplier.
        /// Bell also awards free spins; Seven also wins the progressive jackpot.
        /// </summary>
        public static Paytable CreatePaytable()
        {
            return new Paytable(new[]
            {
                new PayRule(Cherry, multiplier: 3, freeSpins: 0, awardsJackpot: false),
                new PayRule(Bell, multiplier: 15, freeSpins: 5, awardsJackpot: false),
                new PayRule(Bar, multiplier: 40, freeSpins: 0, awardsJackpot: false),
                new PayRule(Seven, multiplier: 100, freeSpins: 0, awardsJackpot: true),
            });
        }
    }
}
