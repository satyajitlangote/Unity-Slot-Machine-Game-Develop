using System.Collections.Generic;

namespace SlotGame
{
    /// <summary>Immutable result of one spin.</summary>
    public readonly struct SpinResult
    {
        public readonly bool IsWin;
        public readonly SymbolData WinningSymbol;
        public readonly int Payout;

        /// <summary>Free spins granted by this spin (0 when the bonus symbol did not land).</summary>
        public readonly int FreeSpinsAwarded;

        public SpinResult(bool isWin, SymbolData winningSymbol, int payout, int freeSpinsAwarded = 0)
        {
            IsWin = isWin;
            WinningSymbol = winningSymbol;
            Payout = payout;
            FreeSpinsAwarded = freeSpinsAwarded;
        }
    }

    /// <summary>
    /// Single responsibility: decide if a spin is a win and how much it pays.
    /// Rule: player wins when ALL reels show the same symbol.
    /// Payout = bet x symbol.PayoutMultiplier.
    /// Bonus: three of the configured bonus symbol also grant free spins.
    /// </summary>
    public class WinEvaluator
    {
        private readonly SymbolData freeSpinSymbol;
        private readonly int freeSpinsAwarded;

        /// <param name="freeSpinSymbol">Symbol that grants free spins when three land together. Null = no bonus.</param>
        /// <param name="freeSpinsAwarded">How many free spins that symbol grants.</param>
        public WinEvaluator(SymbolData freeSpinSymbol = null, int freeSpinsAwarded = 0)
        {
            this.freeSpinSymbol = freeSpinSymbol;
            this.freeSpinsAwarded = freeSpinsAwarded;
        }

        /// <summary>Evaluates the three symbols that landed on the pay line.</summary>
        public SpinResult Evaluate(IReadOnlyList<SymbolData> reelResults, int bet)
        {
            SymbolData first = reelResults[0];

            for (int i = 1; i < reelResults.Count; i++)
            {
                if (reelResults[i] != first)
                {
                    return new SpinResult(false, null, 0);
                }
            }

            // Bonus check: a normal BAR win still pays, and additionally triggers free spins.
            int bonusFreeSpins = (freeSpinSymbol != null && first == freeSpinSymbol) ? freeSpinsAwarded : 0;

            return new SpinResult(true, first, bet * first.PayoutMultiplier, bonusFreeSpins);
        }
    }
}
