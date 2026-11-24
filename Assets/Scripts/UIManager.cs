using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// Only knows how to DISPLAY things. It contains no game rules.
    /// It listens to the wallet events and updates the texts.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Wallet")]
        [SerializeField] private WalletManager wallet;
        [SerializeField] private Text balanceText;
        [SerializeField] private Text betText;

        [Header("Feedback")]
        [SerializeField] private Text winText;
        [SerializeField] private Text messageText;

        [Header("Buttons")]
        [SerializeField] private Button spinButton;
        [SerializeField] private Button betUpButton;
        [SerializeField] private Button betDownButton;

        [Header("Popup")]
        [SerializeField] private GameObject popupPanel;
        [SerializeField] private Text popupText;

        private Coroutine pulseRoutine;

        private void Start()
        {
            wallet.BalanceChanged += OnBalanceChanged;
            wallet.BetChanged += OnBetChanged;

            OnBalanceChanged(wallet.Balance);
            OnBetChanged(wallet.CurrentBet);
            SetWin(0);
            HidePopup();
        }

        private void OnDestroy()
        {
            if (wallet != null)
            {
                wallet.BalanceChanged -= OnBalanceChanged;
                wallet.BetChanged -= OnBetChanged;
            }
        }

        private void OnBalanceChanged(int balance) { balanceText.text = "Balance: " + balance; }
        private void OnBetChanged(int bet) { betText.text = "Bet: " + bet; }

        public void ShowMessage(string message) { messageText.text = message; }

        public void SetWin(int amount) { winText.text = "Win: " + amount; }

        /// <summary>Locks all buttons during a spin so the player cannot start two spins or change the bet.</summary>
        public void SetControlsInteractable(bool interactable)
        {
            spinButton.interactable = interactable;
            betUpButton.interactable = interactable;
            betDownButton.interactable = interactable;
        }

        /// <summary>Little scale "pop" on the win text.</summary>
        public void PulseWin()
        {
            if (pulseRoutine != null)
            {
                StopCoroutine(pulseRoutine);
            }
            pulseRoutine = StartCoroutine(PulseRoutine(winText.transform));
        }

        private IEnumerator PulseRoutine(Transform target)
        {
            const float duration = 0.8f;
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float scale = 1f + 0.35f * Mathf.Abs(Mathf.Sin(time / duration * Mathf.PI * 3f));
                target.localScale = Vector3.one * scale;
                yield return null;
            }
            target.localScale = Vector3.one;
        }

        public void ShowPopup(string message)
        {
            popupText.text = message;
            popupPanel.SetActive(true);
        }

        public void HidePopup() { popupPanel.SetActive(false); }
    }
}
