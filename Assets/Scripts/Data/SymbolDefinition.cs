using UnityEngine;

namespace SlotGame.Data
{
    /// <summary>
    /// Designer-editable description of one reel symbol: its art and what three of it pay.
    /// </summary>
    [CreateAssetMenu(fileName = "Symbol", menuName = "Slot Game/Symbol Definition", order = 0)]
    public sealed class SymbolDefinition : ScriptableObject
    {
        [Tooltip("Name shown in the paytable and win messages.")]
        [SerializeField] private string displayName = "Symbol";

        [SerializeField] private Sprite sprite;

        [Header("Three of a kind on the payline")]
        [Tooltip("Line win = bet × multiplier.")]
        [SerializeField, Min(0)] private int payoutMultiplier = 1;

        [Tooltip("Bonus feature: free spins awarded on top of the line win.")]
        [SerializeField, Min(0)] private int freeSpinsAwarded;

        [Tooltip("Bonus feature: also wins the whole progressive jackpot pool.")]
        [SerializeField] private bool awardsProgressiveJackpot;

        public string DisplayName => displayName;

        public Sprite Sprite => sprite;

        public int PayoutMultiplier => payoutMultiplier;

        public int FreeSpinsAwarded => freeSpinsAwarded;

        public bool AwardsProgressiveJackpot => awardsProgressiveJackpot;
    }
}
