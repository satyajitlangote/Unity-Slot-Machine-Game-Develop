using UnityEngine;

namespace SlotGame
{
    /// <summary>
    /// Data container for one slot symbol (Seven, Cherry, Bell, BAR...).
    /// Using a ScriptableObject keeps game balance (payout, weight) out of code,
    /// so a designer can tweak numbers in the Inspector without touching scripts.
    /// </summary>
    [CreateAssetMenu(fileName = "NewSymbol", menuName = "Slot Game/Symbol Data")]
    public class SymbolData : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private Sprite sprite;

        [Tooltip("Win amount = bet x this multiplier (when all 3 reels show this symbol).")]
        [SerializeField, Min(1)] private int payoutMultiplier = 5;

        [Tooltip("Higher weight = appears more often. Rare symbols get a low weight.")]
        [SerializeField, Min(1)] private int weight = 10;

        public string DisplayName => displayName;
        public Sprite Sprite => sprite;
        public int PayoutMultiplier => payoutMultiplier;
        public int Weight => weight;

        /// <summary>Used by the editor setup tool to fill the asset from code.</summary>
        public void Configure(string name, Sprite symbolSprite, int multiplier, int symbolWeight)
        {
            displayName = name;
            sprite = symbolSprite;
            payoutMultiplier = multiplier;
            weight = symbolWeight;
        }
    }
}
