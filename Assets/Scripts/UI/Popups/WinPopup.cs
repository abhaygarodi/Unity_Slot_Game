using TMPro;
using UnityEngine;

namespace SlotGame.UI
{
    /// <summary>
    /// Celebration popup for big wins, the jackpot and free spin awards.
    /// </summary>
    public sealed class WinPopup : PopupView
    {
        public enum Celebration
        {
            None,
            BigWin,
            Jackpot,
        }

        [SerializeField] private TMP_Text titleText;
        [SerializeField] private CounterText amountCounter;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private CoinShower coinShower;

        [SerializeField, Min(0)] private int bigWinCoins = 45;
        [SerializeField, Min(0)] private int jackpotCoins = 110;

        public CounterText Amount => amountCounter;

        public void Show(string title, int amount, string amountSuffix, string detail, float countDuration, Celebration celebration)
        {
            titleText.text = title;
            detailText.text = detail;
            amountCounter.SetSuffix(amountSuffix);
            amountCounter.SetImmediate(0);

            Open();
            amountCounter.AnimateTo(amount, countDuration);

            if (coinShower != null && celebration != Celebration.None)
            {
                coinShower.Burst(celebration == Celebration.Jackpot ? jackpotCoins : bigWinCoins);
            }
        }

        protected override void OnClosed()
        {
            amountCounter.CompleteAnimation();
        }
    }
}
