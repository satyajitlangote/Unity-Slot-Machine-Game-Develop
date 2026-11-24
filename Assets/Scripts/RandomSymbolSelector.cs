using System.Collections.Generic;

namespace SlotGame
{
    /// <summary>
    /// The RNG of the game. Picks a symbol using weighted probability.
    /// The result is decided HERE, before any animation plays; the reels
    /// then animate and land on this result. This keeps outcomes fair and
    /// independent from frame rate or animation timing.
    /// </summary>
    public class RandomSymbolSelector
    {
        private readonly System.Random random;
        private readonly IReadOnlyList<SymbolData> symbols;
        private readonly int totalWeight;

        /// <param name="seed">Optional fixed seed (useful for testing). Null = unpredictable.</param>
        public RandomSymbolSelector(IReadOnlyList<SymbolData> symbols, int? seed = null)
        {
            this.symbols = symbols;
            random = seed.HasValue ? new System.Random(seed.Value) : new System.Random();

            foreach (SymbolData symbol in symbols)
            {
                totalWeight += symbol.Weight;
            }
        }

        /// <summary>Weighted random pick: roll a number, walk the cumulative weights.</summary>
        public SymbolData Pick()
        {
            int roll = random.Next(totalWeight); // 0 .. totalWeight-1
            int cumulative = 0;

            foreach (SymbolData symbol in symbols)
            {
                cumulative += symbol.Weight;
                if (roll < cumulative)
                {
                    return symbol;
                }
            }

            return symbols[symbols.Count - 1]; // safety fallback, should never be reached
        }
    }
}
