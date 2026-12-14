using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using SlotGame.Core;
using SlotGame.Data;
using TMPro;
using UnityEngine;

namespace SlotGame.UI
{
    /// <summary>
    /// Lists every winning combination and the machine's maths. Rows are generated from the
    /// config, so editing a payout in the inspector updates the paytable automatically.
    /// </summary>
    public sealed class PaytablePopup : PopupView
    {
        [SerializeField] private RectTransform rowContainer;
        [SerializeField] private PaytableRowView rowPrefab;
        [SerializeField] private TMP_Text rulesText;

        private readonly List<PaytableRowView> _rows = new List<PaytableRowView>();

        public void Build(SlotMachineConfig config, RtpReport report)
        {
            foreach (PaytableRowView row in _rows)
            {
                Destroy(row.gameObject);
            }

            _rows.Clear();

            IEnumerable<int> symbolIdsByValue = Enumerable.Range(0, config.Symbols.Count)
                .Where(id => config.Symbols[id] != null)
                .OrderByDescending(id => config.Symbols[id].PayoutMultiplier);

            foreach (int id in symbolIdsByValue)
            {
                SymbolDefinition symbol = config.Symbols[id];
                PaytableRowView row = Instantiate(rowPrefab, rowContainer);
                row.name = $"Row_{symbol.DisplayName}";
                row.Bind(symbol.Sprite, config.ReelCount, DescribeAward(symbol));
                _rows.Add(row);
            }

            rulesText.text =
                $"Line up the same symbol on all {config.ReelCount} reels along the payline to win.\n" +
                $"{Percent(config.JackpotContributionRate)} of every bet feeds the progressive jackpot.\n" +
                $"Hit frequency {Percent(report.HitFrequency)}   •   RTP {Percent(report.ReturnToPlayerExcludingJackpot)} + jackpot";
        }

        public void Show()
        {
            Open();
        }

        private static string DescribeAward(SymbolDefinition symbol)
        {
            var text = new StringBuilder();
            text.Append(symbol.PayoutMultiplier.ToString(CultureInfo.InvariantCulture)).Append("x BET");
            if (symbol.FreeSpinsAwarded > 0)
            {
                text.Append("  +  ").Append(symbol.FreeSpinsAwarded).Append(" FREE SPINS");
            }

            if (symbol.AwardsProgressiveJackpot)
            {
                text.Append("  +  JACKPOT");
            }

            return text.ToString();
        }

        private static string Percent(double fraction)
        {
            return (fraction * 100).ToString("0.0", CultureInfo.InvariantCulture) + "%";
        }
    }
}
