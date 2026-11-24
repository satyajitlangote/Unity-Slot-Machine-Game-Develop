using System.Collections.Generic;

namespace SlotGame
{
    /// <summary>Immutable result of one spin.</summary>
    public readonly struct SpinResult
    {
        public readonly bool IsWin;
        public readonly SymbolData WinningSymbol;
        public readonly int Payout;

        public SpinResult(bool isWin, SymbolData winningSymbol, int payout)
        {
            IsWin = isWin;
            WinningSymbol = winningSymbol;
            Payout = payout;
        }
    }

    /// <summary>
    /// Single responsibility: decide if a spin is a win and how much it pays.
    /// Rule: player wins when ALL reels show the same symbol.
    /// Payout = bet x symbol.PayoutMultiplier.
    /// </summary>
    public class WinEvaluator
    {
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

            return new SpinResult(true, first, bet * first.PayoutMultiplier);
        }
    }
}
