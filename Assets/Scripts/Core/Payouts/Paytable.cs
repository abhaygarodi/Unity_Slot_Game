using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>
    /// Lookup from symbol id to its <see cref="PayRule"/>.
    /// </summary>
    public sealed class Paytable
    {
        private readonly Dictionary<int, PayRule> _rules = new Dictionary<int, PayRule>();

        public Paytable(IEnumerable<PayRule> rules)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            foreach (PayRule rule in rules)
            {
                if (_rules.ContainsKey(rule.SymbolId))
                {
                    throw new ArgumentException($"Symbol {rule.SymbolId} has more than one pay rule.", nameof(rules));
                }

                _rules.Add(rule.SymbolId, rule);
            }
        }

        public IEnumerable<PayRule> Rules => _rules.Values;

        public bool TryGetRule(int symbolId, out PayRule rule)
        {
            return _rules.TryGetValue(symbolId, out rule);
        }
    }
}
