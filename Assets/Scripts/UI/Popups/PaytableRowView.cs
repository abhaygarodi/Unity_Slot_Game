using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>One paytable line: the winning combination and what it pays.</summary>
    [DisallowMultipleComponent]
    public sealed class PaytableRowView : MonoBehaviour
    {
        [SerializeField] private Image[] icons = new Image[0];
        [SerializeField] private TMP_Text payoutText;

        public void Bind(Sprite sprite, int reelCount, string payout)
        {
            for (int i = 0; i < icons.Length; i++)
            {
                icons[i].sprite = sprite;
                icons[i].gameObject.SetActive(i < reelCount);
            }

            payoutText.text = payout;
        }
    }
}
