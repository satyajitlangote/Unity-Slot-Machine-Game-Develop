using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SlotGame
{
    /// <summary>
    /// The "conductor". It does not draw or calculate by itself, it coordinates:
    /// Wallet (bet) -> RNG (result) -> Reels (animation) -> WinEvaluator -> Wallet/UI (payout).
    /// </summary>
    public class SlotMachineController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Reel[] reels;
        [SerializeField] private WalletManager wallet;
        [SerializeField] private UIManager ui;
        [SerializeField] private AudioManager audioManager; // optional

        [Header("Feedback (optional)")]
        [Tooltip("Swings the lever every time a spin starts.")]
        [SerializeField] private LeverAnimator lever;
        [Tooltip("Flashes the pay line when the spin is a win.")]
        [SerializeField] private WinLineFlash winLine;

        [Header("Symbols (used by the RNG)")]
        [SerializeField] private List<SymbolData> symbols = new List<SymbolData>();

        [Header("Timing (seconds)")]
        [SerializeField] private float minSpinTime = 1.2f;
        [SerializeField] private float delayBetweenReelStops = 0.5f;
        [Tooltip("Pause between the last reel stop and the next automatic free spin.")]
        [SerializeField, Min(0.1f)] private float delayBeforeFreeSpin = 0.8f;

        [Header("Bonus: free spins")]
        [Tooltip("Three of this symbol on the pay line grant free spins (BAR by default).")]
        [SerializeField] private SymbolData freeSpinSymbol;
        [SerializeField, Min(1)] private int freeSpinsAwarded = 3;

        private RandomSymbolSelector selector;
        private WinEvaluator evaluator;

        /// <summary>Reused for every spin so the spin loop never allocates.</summary>
        private readonly List<SymbolData> outcome = new List<SymbolData>(3);

        private bool isSpinning;
        private int stoppedReelCount;
        private int freeSpinsRemaining;

        private void Awake()
        {
            selector = new RandomSymbolSelector(symbols);
            evaluator = new WinEvaluator(freeSpinSymbol, freeSpinsAwarded);
        }

        // ---- Methods below are hooked to UI buttons (OnClick) in the Inspector ----

        public void OnSpinPressed()
        {
            // The free-spin chain keeps isSpinning true, so a stray click never interrupts it.
            if (!isSpinning && freeSpinsRemaining == 0)
            {
                StartCoroutine(SpinRoutine(false));
            }
        }

        public void OnBetUpPressed()
        {
            if (!isSpinning) wallet.IncreaseBet();
        }

        public void OnBetDownPressed()
        {
            if (!isSpinning) wallet.DecreaseBet();
        }

        public void OnRestartPressed()
        {
            if (isSpinning)
            {
                return; // never reset the wallet in the middle of a spin
            }

            freeSpinsRemaining = 0;
            wallet.ResetWallet();
            ui.SetWin(0);
            ui.HidePopup();
            ui.ShowMessage("Press SPIN to play");
        }

        // ---------------------------------------------------------------------------

        private void OnReelStopped()
        {
            stoppedReelCount++;
            if (audioManager != null) audioManager.PlayReelStop();
        }

        private bool AllReelsStopped()
        {
            return stoppedReelCount == reels.Length;
        }

        /// <summary>
        /// One spin. <paramref name="useFreeSpin"/> marks the automatic spins granted by the
        /// bonus: they cost nothing but pay exactly like a normal spin.
        /// </summary>
        private IEnumerator SpinRoutine(bool useFreeSpin)
        {
            if (useFreeSpin)
            {
                freeSpinsRemaining--;
            }
            else if (!wallet.TryPlaceBet())
            {
                ui.ShowMessage("Not enough balance for this bet!");
                yield break; // controls were never disabled, nothing to restore
            }

            isSpinning = true;
            stoppedReelCount = 0;
            ui.SetControlsInteractable(false);
            ui.SetWin(0);
            ui.ShowMessage(useFreeSpin ? "FREE SPIN! (" + freeSpinsRemaining + " left)" : "Spinning...");
            if (lever != null) lever.Pull();
            if (audioManager != null) audioManager.PlaySpin();

            // 1) Decide the outcome FIRST (RNG). Animation only visualizes it.
            outcome.Clear();
            for (int i = 0; i < reels.Length; i++)
            {
                outcome.Add(selector.Pick());
            }

            // 2) Start all reels.
            foreach (Reel reel in reels)
            {
                reel.StartSpin();
            }
            yield return new WaitForSeconds(minSpinTime);

            // 3) Stop reels one after another (left -> right) for a realistic feel.
            for (int i = 0; i < reels.Length; i++)
            {
                reels[i].StopOn(outcome[i], OnReelStopped);
                yield return new WaitForSeconds(delayBetweenReelStops);
            }
            yield return new WaitUntil(AllReelsStopped);

            // 4) Evaluate and pay.
            SpinResult result = evaluator.Evaluate(outcome, wallet.CurrentBet);
            if (result.IsWin)
            {
                wallet.AddWinnings(result.Payout);
                ui.SetWinAnimated(result.Payout);
                ui.PulseWin();
                if (winLine != null) winLine.Flash();

                string message = "3 x " + result.WinningSymbol.DisplayName + "! You win " + result.Payout;
                if (result.FreeSpinsAwarded > 0)
                {
                    freeSpinsRemaining += result.FreeSpinsAwarded;
                    message += "  +" + result.FreeSpinsAwarded + " FREE SPINS!";
                }

                ui.ShowMessage(message);
                if (audioManager != null) audioManager.PlayWin();
            }
            else
            {
                ui.ShowMessage("No match. Try again!");
                if (audioManager != null) audioManager.PlayLose();
            }

            // 5) Free-spin chain: keep the controls locked and play the next one automatically.
            //    The chain always terminates because freeSpinsRemaining is decremented first.
            if (freeSpinsRemaining > 0)
            {
                yield return new WaitForSeconds(delayBeforeFreeSpin);
                StartCoroutine(SpinRoutine(true));
                yield break;
            }

            isSpinning = false;
            ui.SetControlsInteractable(true);

            // 6) Game over check.
            if (!wallet.CanAffordBet())
            {
                ui.ShowPopup("Out of coins!\nPlay again?");
            }
        }
    }
}
