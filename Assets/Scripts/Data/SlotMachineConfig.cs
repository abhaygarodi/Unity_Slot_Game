using System;
using System.Collections.Generic;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame.Data
{
    /// <summary>
    /// All tunable data for the machine: symbols, reel strips, bets and jackpot settings.
    /// Converts itself into the pure C# model types used by <see cref="SlotSession"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "SlotMachineConfig", menuName = "Slot Game/Slot Machine Config", order = 1)]
    public sealed class SlotMachineConfig : ScriptableObject
    {
        /// <summary>The ordered symbols printed on one reel.</summary>
        [Serializable]
        public sealed class ReelStripDefinition
        {
            [SerializeField] private SymbolDefinition[] stops = Array.Empty<SymbolDefinition>();

            public IReadOnlyList<SymbolDefinition> Stops => stops;
        }

        [Header("Symbols")]
        [Tooltip("Every symbol used by the machine. A symbol's id is its index in this list.")]
        [SerializeField] private SymbolDefinition[] symbols = Array.Empty<SymbolDefinition>();

        [Header("Reels")]
        [Tooltip("One strip per reel, top to bottom in strip order. Every stop is equally likely, " +
                 "so a symbol's frequency on the strip sets how often it lands.")]
        [SerializeField] private ReelStripDefinition[] reelStrips = Array.Empty<ReelStripDefinition>();

        [Header("Economy")]
        [SerializeField, Min(0)] private int startingCredits = ClassicMachineLayout.StartingCredits;
        [SerializeField] private int[] betOptions = { 10, 25, 50, 100 };
        [SerializeField, Min(0)] private int defaultBetIndex;

        [Header("Progressive Jackpot")]
        [SerializeField, Min(0)] private int jackpotSeed = ClassicMachineLayout.JackpotSeed;
        [Tooltip("Share of every paid bet that goes into the jackpot pool.")]
        [SerializeField, Range(0f, 0.2f)] private float jackpotContributionRate = (float)ClassicMachineLayout.JackpotContributionRate;

        [Header("Presentation")]
        [Tooltip("Wins of at least bet × this value get the BIG WIN celebration.")]
        [SerializeField, Min(1)] private int bigWinMultiplier = 20;
        [Tooltip("When the first reels line up a symbol paying at least this multiplier, the last reel spins longer.")]
        [SerializeField, Min(0)] private int anticipationMinimumMultiplier = 10;

        public IReadOnlyList<SymbolDefinition> Symbols => symbols;

        public int ReelCount => reelStrips.Length;

        public int StartingCredits => startingCredits;

        public IReadOnlyList<int> BetOptions => betOptions;

        public int DefaultBetIndex => Mathf.Clamp(defaultBetIndex, 0, Mathf.Max(0, betOptions.Length - 1));

        public int JackpotSeed => jackpotSeed;

        public float JackpotContributionRate => jackpotContributionRate;

        public int BigWinMultiplier => bigWinMultiplier;

        public int AnticipationMinimumMultiplier => anticipationMinimumMultiplier;

        public SymbolDefinition GetSymbol(int symbolId)
        {
            return symbols[symbolId];
        }

        public Sprite GetSprite(int symbolId)
        {
            return symbols[symbolId] != null ? symbols[symbolId].Sprite : null;
        }

        /// <summary>Builds the model reel strips, translating symbol assets into symbol ids.</summary>
        public IReadOnlyList<ReelStrip> CreateReelStrips()
        {
            var strips = new ReelStrip[reelStrips.Length];
            for (int reel = 0; reel < reelStrips.Length; reel++)
            {
                IReadOnlyList<SymbolDefinition> stops = reelStrips[reel].Stops;
                var ids = new int[stops.Count];
                for (int stop = 0; stop < stops.Count; stop++)
                {
                    int id = Array.IndexOf(symbols, stops[stop]);
                    if (id < 0)
                    {
                        throw new InvalidOperationException(
                            $"{name}: reel {reel + 1}, stop {stop} uses a symbol that is missing from the Symbols list.");
                    }

                    ids[stop] = id;
                }

                strips[reel] = new ReelStrip(ids);
            }

            return strips;
        }

        public Paytable CreatePaytable()
        {
            var rules = new List<PayRule>(symbols.Length);
            for (int id = 0; id < symbols.Length; id++)
            {
                SymbolDefinition symbol = symbols[id];
                if (symbol != null)
                {
                    rules.Add(new PayRule(id, symbol.PayoutMultiplier, symbol.FreeSpinsAwarded, symbol.AwardsProgressiveJackpot));
                }
            }

            return new Paytable(rules);
        }

        private void OnValidate()
        {
            for (int i = 0; i < symbols.Length; i++)
            {
                if (symbols[i] == null)
                {
                    Debug.LogWarning($"{name}: symbol slot {i} is empty.", this);
                }
            }

            if (betOptions.Length == 0)
            {
                Debug.LogWarning($"{name}: add at least one bet option.", this);
            }
        }
    }
}
