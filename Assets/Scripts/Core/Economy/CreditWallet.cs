using System;

namespace SlotGame.Core
{
    /// <summary>
    /// The player's credit balance.
    /// </summary>
    public sealed class CreditWallet
    {
        public CreditWallet(int initialBalance)
        {
            if (initialBalance < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(initialBalance), initialBalance, "Balance must not be negative.");
            }

            Balance = initialBalance;
        }

        /// <summary>Raised with the new balance whenever it changes.</summary>
        public event Action<int> BalanceChanged;

        public int Balance { get; private set; }

        public bool CanAfford(int amount)
        {
            return amount >= 0 && amount <= Balance;
        }

        /// <summary>Removes <paramref name="amount"/> if the balance covers it.</summary>
        /// <returns><c>false</c> (and leaves the balance unchanged) if funds are insufficient.</returns>
        public bool TryDebit(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Amount must not be negative.");
            }

            if (amount > Balance)
            {
                return false;
            }

            SetBalance(Balance - amount);
            return true;
        }

        public void Credit(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Amount must not be negative.");
            }

            // Saturate instead of overflowing: a demo balance can never realistically get here.
            long newBalance = Math.Min((long)Balance + amount, int.MaxValue);
            SetBalance((int)newBalance);
        }

        /// <summary>Overwrites the balance (top-ups and game resets).</summary>
        public void SetBalance(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Balance must not be negative.");
            }

            if (amount == Balance)
            {
                return;
            }

            Balance = amount;
            BalanceChanged?.Invoke(Balance);
        }
    }
}
