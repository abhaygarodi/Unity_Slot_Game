using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using SlotGame.Audio;
using SlotGame.Core;
using SlotGame.Data;
using SlotGame.Persistence;
using SlotGame.UI;
using UnityEngine;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Runs the game loop: player input → model (<see cref="SlotSession"/>) → reel animation →
    /// result presentation. This is the only class that knows about every other part; each
    /// part (reels, HUD, popups, audio) only does its own job.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SlotMachineController : MonoBehaviour
    {
        private enum MachineState
        {
            Idle,
            Spinning,
            PresentingResult,
        }

        [Header("Configuration")]
        [SerializeField] private SlotMachineConfig config;

        [Header("Machine")]
        [SerializeField] private ReelView[] reels = Array.Empty<ReelView>();
        [SerializeField] private LeverView lever;

        [Header("UI")]
        [SerializeField] private HudView hud;
        [SerializeField] private WinPopup winPopup;
        [SerializeField] private ConfirmPopup confirmPopup;
        [SerializeField] private PaytablePopup paytablePopup;

        [Header("Audio")]
        [SerializeField] private SlotAudio slotAudio;

        [Header("Spin Timing (seconds)")]
        [Tooltip("Delay between reels starting, for a rolling start.")]
        [SerializeField, Min(0f)] private float reelStartInterval = 0.08f;

        [Tooltip("All reels spin at least this long before the first one stops.")]
        [SerializeField, Min(0f)] private float minimumSpinTime = 0.75f;

        [Tooltip("Delay between reels stopping, left to right.")]
        [SerializeField, Min(0f)] private float reelStopInterval = 0.3f;

        [Tooltip("Delay between reels stopping when the player hits STOP.")]
        [SerializeField, Min(0f)] private float quickStopInterval = 0.07f;

        [Tooltip("Extra spin time for the last reel while a valuable win is still possible.")]
        [SerializeField, Min(0f)] private float anticipationTime = 1.2f;

        [Header("Result Timing (seconds)")]
        [SerializeField, Min(0f)] private float smallWinCountTime = 0.9f;
        [SerializeField, Min(0f)] private float bigWinCountTime = 2f;
        [SerializeField, Min(0f)] private float jackpotCountTime = 3f;
        [SerializeField, Min(0f)] private float popupAutoCloseTime = 4.5f;
        [SerializeField, Min(0f)] private float freeSpinAutoStartDelay = 0.8f;

        [Header("Reviewer Test Mode")]
        [Tooltip("Number keys 1-4 force the next spin to land three of that symbol, so every " +
                 "feature (free spins, big win, jackpot) can be checked quickly.")]
        [SerializeField] private bool allowForcedOutcomes = true;

        private readonly SaveService _saveService = new SaveService();

        private SlotSession _session;
        private IRandomNumberGenerator _random;
        private IReadOnlyList<ReelStrip> _reelStrips;
        private RtpReport _rtpReport;
        private MachineState _state = MachineState.Idle;
        private int _betIndex;
        private bool _quickStopRequested;
        private bool _skipPresentationRequested;
        private int? _forcedSymbolId;

        private int CurrentBet => config.BetOptions[_betIndex];

        private bool AnyPopupOpen => winPopup.IsOpen || confirmPopup.IsOpen || paytablePopup.IsOpen;

        // ------------------------------------------------------------------ lifecycle

        private void Awake()
        {
            _reelStrips = config.CreateReelStrips();
            if (_reelStrips.Count != reels.Length)
            {
                Debug.LogError($"[SlotMachine] Config defines {_reelStrips.Count} reel strips but the scene has {reels.Length} reels.", this);
                enabled = false;
                return;
            }

            _random = RandomNumberGeneratorFactory.CreateSecureOrFallback(out bool isSecure);
            if (isSecure)
            {
                Debug.Log("[SlotMachine] Outcomes use the platform's cryptographically secure RNG.");
            }
            else
            {
                Debug.LogWarning("[SlotMachine] Secure RNG unavailable on this platform; falling back to a time-seeded PRNG.");
            }

            Paytable paytable = config.CreatePaytable();
            SaveData save = _saveService.LoadOrDefault(config);
            var wallet = new CreditWallet(save.credits);
            var jackpot = new ProgressiveJackpot(config.JackpotSeed, config.JackpotContributionRate, save.jackpotPool);

            _session = new SlotSession(new SpinOutcomeGenerator(_reelStrips, _random), new PayoutEvaluator(paytable), wallet, jackpot);
            _session.RestoreFreeSpins(save.freeSpinsRemaining, save.freeSpinBet);
            _betIndex = Mathf.Clamp(save.betIndex, 0, config.BetOptions.Count - 1);
            _rtpReport = RtpCalculator.Calculate(_reelStrips, paytable);

            slotAudio.SetMuted(save.muted);
        }

        private void OnEnable()
        {
            hud.SpinClicked += RequestSpin;
            hud.BetDecreaseClicked += DecreaseBet;
            hud.BetIncreaseClicked += IncreaseBet;
            hud.PaytableClicked += TogglePaytable;
            hud.SoundClicked += ToggleSound;
            hud.ResetClicked += RequestReset;
            hud.Win.Ticked += OnWinMeterTicked;
            lever.Clicked += RequestSpin;
            foreach (ReelView reel in reels)
            {
                reel.Landed += OnReelLanded;
            }
        }

        private void OnDisable()
        {
            hud.SpinClicked -= RequestSpin;
            hud.BetDecreaseClicked -= DecreaseBet;
            hud.BetIncreaseClicked -= IncreaseBet;
            hud.PaytableClicked -= TogglePaytable;
            hud.SoundClicked -= ToggleSound;
            hud.ResetClicked -= RequestReset;
            hud.Win.Ticked -= OnWinMeterTicked;
            lever.Clicked -= RequestSpin;
            foreach (ReelView reel in reels)
            {
                reel.Landed -= OnReelLanded;
            }
        }

        private void Start()
        {
            for (int i = 0; i < reels.Length; i++)
            {
                reels[i].Initialize(_reelStrips[i], config.GetSprite, _random.NextInt(_reelStrips[i].Length));
            }

            paytablePopup.Build(config, _rtpReport);
            RefreshReadouts();
            RefreshControls();
            hud.Win.SetImmediate(0);
            hud.ShowMessage(_session.HasFreeSpins ? "FREE SPINS WAITING - PRESS SPIN" : "PULL THE LEVER OR PRESS SPACE", HudView.MessageTone.Info);
        }

        // ------------------------------------------------------------------ player commands

        /// <summary>
        /// The one "action" button: spins when idle, slams the reels to a stop while spinning,
        /// and skips the win presentation while it plays.
        /// </summary>
        public void RequestSpin()
        {
            switch (_state)
            {
                case MachineState.Spinning:
                    _quickStopRequested = true;
                    return;
                case MachineState.PresentingResult:
                    _skipPresentationRequested = true;
                    return;
            }

            if (!AnyPopupOpen)
            {
                TryStartSpin();
            }
        }

        public void ChangeBet(int direction)
        {
            if (_state != MachineState.Idle || _session.HasFreeSpins || AnyPopupOpen)
            {
                return;
            }

            int newIndex = Mathf.Clamp(_betIndex + Math.Sign(direction), 0, config.BetOptions.Count - 1);
            if (newIndex == _betIndex)
            {
                return;
            }

            _betIndex = newIndex;
            slotAudio.Play(SoundEffect.ButtonClick);
            Save();
            RefreshControls();
        }

        public void TogglePaytable()
        {
            if (paytablePopup.IsOpen)
            {
                paytablePopup.Close();
            }
            else if (_state == MachineState.Idle && !AnyPopupOpen)
            {
                slotAudio.Play(SoundEffect.ButtonClick);
                paytablePopup.Show();
            }
        }

        public void ToggleSound()
        {
            slotAudio.SetMuted(!slotAudio.IsMuted);
            slotAudio.Play(SoundEffect.ButtonClick);
            hud.SetMuted(slotAudio.IsMuted);
            Save();
        }

        public void CloseOpenPopup()
        {
            if (winPopup.IsOpen)
            {
                winPopup.Close();
            }

            if (paytablePopup.IsOpen)
            {
                paytablePopup.Close();
            }

            if (confirmPopup.IsOpen)
            {
                confirmPopup.Close();
            }
        }

        /// <summary>Reviewer test mode: the next spin lands three of <paramref name="symbolId"/>.</summary>
        public void ForceNextOutcome(int symbolId)
        {
            if (!allowForcedOutcomes || symbolId < 0 || symbolId >= config.Symbols.Count || _state != MachineState.Idle)
            {
                return;
            }

            _forcedSymbolId = symbolId;
            string symbolName = config.GetSymbol(symbolId).DisplayName.ToUpperInvariant();
            hud.ShowMessage($"TEST MODE: NEXT SPIN LANDS 3 x {symbolName}", HudView.MessageTone.Warning);
        }

        private void IncreaseBet()
        {
            ChangeBet(+1);
        }

        private void DecreaseBet()
        {
            ChangeBet(-1);
        }

        private void RequestReset()
        {
            if (_state != MachineState.Idle || AnyPopupOpen)
            {
                return;
            }

            slotAudio.Play(SoundEffect.ButtonClick);
            confirmPopup.Show(
                "RESET GAME?",
                $"Credits go back to {FormatCredits(config.StartingCredits)} and the jackpot to {FormatCredits(config.JackpotSeed)}.",
                ResetGame);
        }

        // ------------------------------------------------------------------ spin flow

        private void TryStartSpin()
        {
            if (!_session.CanSpin(CurrentBet))
            {
                if (TryLowerBetToAffordable())
                {
                    RefreshControls();
                    hud.ShowMessage("NOT ENOUGH CREDITS - BET LOWERED", HudView.MessageTone.Warning);
                }
                else
                {
                    OfferTopUp();
                }

                return;
            }

            // The outcome is drawn and fully settled here, before any animation starts.
            SpinRound round;
            if (_forcedSymbolId.HasValue && allowForcedOutcomes)
            {
                round = _session.SpinForced(CurrentBet, _forcedSymbolId.Value);
            }
            else
            {
                round = _session.Spin(CurrentBet);
            }

            _forcedSymbolId = null;
            Save();
            StartCoroutine(PlayRound(round));
        }

        private IEnumerator PlayRound(SpinRound round)
        {
            _state = MachineState.Spinning;
            _quickStopRequested = false;
            _skipPresentationRequested = false;

            SetWinHighlights(false);
            lever.PlayPull();
            slotAudio.Play(SoundEffect.LeverPull);
            slotAudio.SetReelLoopActive(true);

            // The stake leaves the meter now; winnings are only revealed once the reels stop.
            hud.SetSpinButtonState(HudView.SpinButtonState.Stop);
            hud.SetMenuButtonsInteractable(false);
            hud.SetBet(round.Stake, false, false);
            hud.SetFreeSpins(round.FreeSpinsRemaining - round.Win.FreeSpinsAwarded);
            hud.Credits.SetImmediate(round.BalanceBeforePayout);
            hud.Win.SetImmediate(0);
            hud.Jackpot.SetImmediate(round.JackpotWon > 0 ? round.JackpotWon : _session.Jackpot.Pool);
            hud.ShowMessage(round.WasFreeSpin ? "FREE SPIN - GOOD LUCK!" : "GOOD LUCK!", HudView.MessageTone.Info);

            // 1. Rolling start, left to right.
            for (int i = 0; i < reels.Length; i++)
            {
                reels[i].StartSpin();
                yield return WaitUnlessQuickStop(reelStartInterval);
            }

            // 2. Guaranteed spin time, unless the player slams STOP.
            yield return WaitUnlessQuickStop(minimumSpinTime);

            // 3. Stop the reels left to right. If every reel but the last already shows a
            //    valuable symbol, the last reel spins longer to build tension.
            bool buildAnticipation = ShouldBuildAnticipation(round.Outcome);
            for (int i = 0; i < reels.Length; i++)
            {
                bool isLastReel = i == reels.Length - 1;
                if (isLastReel && buildAnticipation && !_quickStopRequested)
                {
                    hud.ShowMessage("COME ON...!", HudView.MessageTone.Warning);
                    slotAudio.SetAnticipationActive(true);
                    yield return WaitUnlessQuickStop(anticipationTime);
                    slotAudio.SetAnticipationActive(false);
                }

                reels[i].Stop(round.Outcome.StopIndices[i]);
                if (!isLastReel)
                {
                    yield return WaitUnlessQuickStop(reelStopInterval);
                }
            }

            while (AnyReelSpinning())
            {
                yield return null;
            }

            slotAudio.SetReelLoopActive(false);
            slotAudio.SetAnticipationActive(false);

            // 4. Present the (already settled) result.
            _state = MachineState.PresentingResult;
            hud.SetSpinButtonState(HudView.SpinButtonState.Busy);
            yield return PresentResult(round);

            _state = MachineState.Idle;
            _skipPresentationRequested = false;
            RefreshControls();

            if (_session.HasFreeSpins)
            {
                yield return AutoStartFreeSpin();
            }
            else if (!_session.CanSpin(config.BetOptions[0]))
            {
                OfferTopUp();
            }
        }

        private IEnumerator PresentResult(SpinRound round)
        {
            WinResult win = round.Win;
            if (!win.IsWin)
            {
                hud.Credits.SetImmediate(round.BalanceAfter);
                hud.ShowMessage(IsNearMiss(round.Outcome) ? "SO CLOSE! SPIN AGAIN" : "NO WIN - SPIN AGAIN", HudView.MessageTone.Info);
                yield break;
            }

            string symbolName = config.GetSymbol(win.SymbolId).DisplayName.ToUpperInvariant();
            bool isJackpot = round.JackpotWon > 0;
            bool isBigWin = !isJackpot && round.TotalPayout >= round.Stake * config.BigWinMultiplier;
            float countTime = isJackpot ? jackpotCountTime : isBigWin ? bigWinCountTime : smallWinCountTime;

            SetWinHighlights(true);
            slotAudio.Play(isJackpot ? SoundEffect.Jackpot : isBigWin ? SoundEffect.WinBig : SoundEffect.WinSmall);
            hud.ShowMessage($"3 x {symbolName}!  WIN {FormatCredits(round.TotalPayout)}", HudView.MessageTone.Win);
            hud.Win.AnimateTo(round.TotalPayout, countTime);
            hud.Credits.AnimateTo(round.BalanceAfter, countTime);

            if (isJackpot)
            {
                winPopup.Show("JACKPOT!", round.TotalPayout, string.Empty,
                    $"3 x {symbolName}: {FormatCredits(win.LinePayout)} + progressive pool {FormatCredits(round.JackpotWon)}",
                    countTime, WinPopup.Celebration.Jackpot);
                yield return WaitForPopup(winPopup);
            }
            else if (isBigWin)
            {
                winPopup.Show("BIG WIN!", round.TotalPayout, string.Empty,
                    $"3 x {symbolName} pays {round.TotalPayout / Math.Max(1, round.Stake)}x your bet",
                    countTime, WinPopup.Celebration.BigWin);
                yield return WaitForPopup(winPopup);
            }
            else
            {
                yield return WaitUnlessSkipped(countTime);
            }

            hud.Win.CompleteAnimation();
            hud.Credits.CompleteAnimation();
            hud.Jackpot.AnimateTo(_session.Jackpot.Pool, 0.6f);

            if (win.FreeSpinsAwarded > 0)
            {
                slotAudio.Play(SoundEffect.FreeSpins);
                hud.SetFreeSpins(round.FreeSpinsRemaining);
                winPopup.Show("FREE SPINS!", win.FreeSpinsAwarded, win.FreeSpinsAwarded == 1 ? " SPIN" : " SPINS",
                    $"Played automatically at {FormatCredits(round.Stake)} credits each",
                    0.6f, WinPopup.Celebration.None);
                yield return WaitForPopup(winPopup);
            }
        }

        private IEnumerator AutoStartFreeSpin()
        {
            hud.ShowMessage($"FREE SPINS: {_session.FreeSpinsRemaining} LEFT", HudView.MessageTone.Win);
            yield return new WaitForSeconds(freeSpinAutoStartDelay);

            // Wait politely if the player opened the paytable in the meantime.
            while (AnyPopupOpen)
            {
                yield return null;
            }

            if (_state == MachineState.Idle && _session.HasFreeSpins)
            {
                TryStartSpin();
            }
        }

        private IEnumerator WaitUnlessQuickStop(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < (_quickStopRequested ? Mathf.Min(seconds, quickStopInterval) : seconds))
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        private IEnumerator WaitUnlessSkipped(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds && !_skipPresentationRequested)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            _skipPresentationRequested = false;
        }

        private IEnumerator WaitForPopup(PopupView popup)
        {
            float elapsed = 0f;
            while (popup.IsOpen)
            {
                elapsed += Time.unscaledDeltaTime;
                if (elapsed >= popupAutoCloseTime || _skipPresentationRequested)
                {
                    popup.Close();
                }

                yield return null;
            }

            _skipPresentationRequested = false;
        }

        // ------------------------------------------------------------------ rules for presentation

        /// <summary>
        /// True when every reel except the last shows the same, sufficiently valuable symbol.
        /// This only decides whether to add suspense; the outcome is already fixed.
        /// </summary>
        private bool ShouldBuildAnticipation(SpinOutcome outcome)
        {
            if (!FirstReelsMatch(outcome))
            {
                return false;
            }

            int symbolId = outcome.PaylineSymbols[0];
            return config.GetSymbol(symbolId).PayoutMultiplier >= config.AnticipationMinimumMultiplier;
        }

        private static bool IsNearMiss(SpinOutcome outcome)
        {
            return FirstReelsMatch(outcome);
        }

        /// <summary>True when all reels except the last show the same symbol.</summary>
        private static bool FirstReelsMatch(SpinOutcome outcome)
        {
            if (outcome.ReelCount < 2)
            {
                return false;
            }

            for (int reel = 1; reel < outcome.ReelCount - 1; reel++)
            {
                if (outcome.PaylineSymbols[reel] != outcome.PaylineSymbols[0])
                {
                    return false;
                }
            }

            return true;
        }

        // ------------------------------------------------------------------ economy actions

        private bool TryLowerBetToAffordable()
        {
            if (_session.HasFreeSpins)
            {
                return false;
            }

            for (int i = _betIndex - 1; i >= 0; i--)
            {
                if (_session.Wallet.CanAfford(config.BetOptions[i]))
                {
                    _betIndex = i;
                    Save();
                    return true;
                }
            }

            return false;
        }

        private void OfferTopUp()
        {
            if (confirmPopup.IsOpen)
            {
                return;
            }

            hud.ShowMessage("OUT OF CREDITS", HudView.MessageTone.Warning);
            confirmPopup.Show(
                "OUT OF CREDITS",
                $"Top up with {FormatCredits(config.StartingCredits)} free demo credits?",
                () =>
                {
                    _session.Wallet.SetBalance(_session.Wallet.Balance + config.StartingCredits);
                    Save();
                    RefreshReadouts();
                    RefreshControls();
                    hud.ShowMessage("CREDITS TOPPED UP - GOOD LUCK!", HudView.MessageTone.Win);
                });
        }

        private void ResetGame()
        {
            _session.Wallet.SetBalance(config.StartingCredits);
            _session.Jackpot.Reset();
            _session.ClearFreeSpins();
            _betIndex = config.DefaultBetIndex;
            _forcedSymbolId = null;
            Save();

            SetWinHighlights(false);
            RefreshReadouts();
            RefreshControls();
            hud.Win.SetImmediate(0);
            hud.ShowMessage("NEW GAME - GOOD LUCK!", HudView.MessageTone.Info);
        }

        // ------------------------------------------------------------------ helpers

        private void RefreshReadouts()
        {
            hud.Credits.SetImmediate(_session.Wallet.Balance);
            hud.Jackpot.SetImmediate(_session.Jackpot.Pool);
        }

        private void RefreshControls()
        {
            bool betLocked = _session.HasFreeSpins; // Free spins are played at the bet that triggered them.
            hud.SetBet(betLocked ? _session.FreeSpinBet : CurrentBet,
                !betLocked && _betIndex > 0,
                !betLocked && _betIndex < config.BetOptions.Count - 1);
            hud.SetFreeSpins(_session.FreeSpinsRemaining);
            hud.SetSpinButtonState(_session.HasFreeSpins ? HudView.SpinButtonState.FreeSpin : HudView.SpinButtonState.Ready);
            hud.SetMenuButtonsInteractable(true);
            hud.SetMuted(slotAudio.IsMuted);
        }

        private void SetWinHighlights(bool highlighted)
        {
            foreach (ReelView reel in reels)
            {
                reel.SetWinHighlight(highlighted);
            }
        }

        private bool AnyReelSpinning()
        {
            foreach (ReelView reel in reels)
            {
                if (reel.IsSpinning)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnReelLanded(ReelView reel)
        {
            slotAudio.Play(SoundEffect.ReelStop);
        }

        private void OnWinMeterTicked()
        {
            slotAudio.PlayCoinTick();
        }

        private void Save()
        {
            _saveService.Save(new SaveData
            {
                credits = _session.Wallet.Balance,
                jackpotPool = _session.Jackpot.ExactPool,
                freeSpinsRemaining = _session.FreeSpinsRemaining,
                freeSpinBet = _session.FreeSpinBet,
                betIndex = _betIndex,
                muted = slotAudio.IsMuted,
            });
        }

        private static string FormatCredits(int amount)
        {
            return amount.ToString("N0", CultureInfo.InvariantCulture);
        }
    }
}
