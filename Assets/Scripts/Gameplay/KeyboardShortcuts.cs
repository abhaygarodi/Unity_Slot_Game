using UnityEngine;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Keyboard controls, kept apart from the controller so input handling can be swapped
    /// (e.g. for the new Input System) without touching game flow.
    /// </summary>
    /// <remarks>
    /// Space / Enter: spin, stop reels early, or skip the win presentation.
    /// Left / Right (or Down / Up): change bet.  P: paytable.  M: mute.  Esc: close popup.
    /// 1–4: reviewer test mode, forces the next spin to land three of that symbol.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class KeyboardShortcuts : MonoBehaviour
    {
        [SerializeField] private SlotMachineController machine;

#if ENABLE_LEGACY_INPUT_MANAGER
        private static readonly KeyCode[] ForceSymbolKeys =
        {
            KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5,
            KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9,
        };

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                machine.RequestSpin();
            }

            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.UpArrow))
            {
                machine.ChangeBet(+1);
            }

            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.DownArrow))
            {
                machine.ChangeBet(-1);
            }

            if (Input.GetKeyDown(KeyCode.P))
            {
                machine.TogglePaytable();
            }

            if (Input.GetKeyDown(KeyCode.M))
            {
                machine.ToggleSound();
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                machine.CloseOpenPopup();
            }

            for (int i = 0; i < ForceSymbolKeys.Length; i++)
            {
                if (Input.GetKeyDown(ForceSymbolKeys[i]))
                {
                    machine.ForceNextOutcome(i);
                }
            }
        }
#else
        private void Awake()
        {
            Debug.LogWarning("[KeyboardShortcuts] Keyboard shortcuts need the legacy Input Manager " +
                             "(Project Settings > Player > Active Input Handling).");
        }
#endif
    }
}
