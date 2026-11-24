using System;
using UnityEngine;

namespace SlotGame
{
    /// <summary>Owns the player's balance and current bet. Raises events so the UI can react.</summary>
    public class WalletManager : MonoBehaviour
    {
        [SerializeField] private int startingBalance = 1000;
        [SerializeField] private int[] betOptions = { 10, 50, 100 };

        private int betIndex;

        public int Balance { get; private set; }
        public int CurrentBet => betOptions[betIndex];

        public event Action<int> BalanceChanged;
        public event Action<int> BetChanged;

        private void Awake()
        {
            ResetWallet();
        }

        public void ResetWallet()
        {
            Balance = startingBalance;
            betIndex = 0;
            BalanceChanged?.Invoke(Balance);
            BetChanged?.Invoke(CurrentBet);
        }

        public bool CanAffordBet()
        {
            return Balance >= CurrentBet;
        }

        /// <summary>Deducts the bet. Returns false (and changes nothing) if balance is too low.</summary>
        public bool TryPlaceBet()
        {
            if (!CanAffordBet())
            {
                return false;
            }

            Balance -= CurrentBet;
            BalanceChanged?.Invoke(Balance);
            return true;
        }

        public void AddWinnings(int amount)
        {
            Balance += amount;
            BalanceChanged?.Invoke(Balance);
        }

        public void IncreaseBet()
        {
            if (betIndex < betOptions.Length - 1)
            {
                betIndex++;
                BetChanged?.Invoke(CurrentBet);
            }
        }

        public void DecreaseBet()
        {
            if (betIndex > 0)
            {
                betIndex--;
                BetChanged?.Invoke(CurrentBet);
            }
        }
    }
}
