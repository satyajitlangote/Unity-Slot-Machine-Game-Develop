using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Runs a large number of simulated spins straight through
    /// <see cref="RandomSymbolSelector"/> and <see cref="WinEvaluator"/> (no animation, no UI)
    /// and compares the measured win rate / return-to-player against the analytic expectation
    /// of the configured paytable. Use it to prove the game is fair before shipping.
    /// </summary>
    public static class RngSimulationRunner
    {
        private const int SpinCount = 100000;
        private const int Bet = 10;
        private const string SymbolFolder = "Assets/ScriptableObjects/";

        /// <summary>How far the measurement may drift from theory before we warn (percentage points).</summary>
        private const double WinRateTolerance = 0.5;
        private const double RtpTolerance = 1.5;

        [MenuItem("Slot Game/4. Run RNG Simulation (100,000 spins)")]
        public static void Run()
        {
            List<SymbolData> symbols = LoadSymbols();
            int totalWeight = 0;
            foreach (SymbolData symbol in symbols)
            {
                totalWeight += symbol.Weight;
            }

            var selector = new RandomSymbolSelector(symbols);
            var evaluator = new WinEvaluator();
            var indexOf = new Dictionary<SymbolData, int>(symbols.Count);
            for (int i = 0; i < symbols.Count; i++)
            {
                indexOf[symbols[i]] = i;
            }

            var winsPerSymbol = new int[symbols.Count];
            var outcome = new List<SymbolData>(3);
            long totalWagered = 0;
            long totalPaid = 0;
            int wins = 0;

            for (int spin = 0; spin < SpinCount; spin++)
            {
                outcome.Clear();
                outcome.Add(selector.Pick());
                outcome.Add(selector.Pick());
                outcome.Add(selector.Pick());

                SpinResult result = evaluator.Evaluate(outcome, Bet);
                totalWagered += Bet;

                if (result.IsWin)
                {
                    wins++;
                    totalPaid += result.Payout;
                    winsPerSymbol[indexOf[result.WinningSymbol]]++;
                }
            }

            double measuredWinRate = 100.0 * wins / SpinCount;
            double measuredRtp = 100.0 * totalPaid / totalWagered;
            double expectedWinRate = 0.0;
            double expectedRtp = 0.0;

            foreach (SymbolData symbol in symbols)
            {
                double chance = (double)symbol.Weight / totalWeight;
                double tripleChance = chance * chance * chance;
                expectedWinRate += 100.0 * tripleChance;
                expectedRtp += 100.0 * tripleChance * symbol.PayoutMultiplier;
            }

            var report = new StringBuilder();
            report.AppendLine("=== Slot Game RNG simulation (" + SpinCount.ToString("N0", CultureInfo.InvariantCulture) + " spins, bet " + Bet + ") ===");
            report.AppendLine("Measured win rate : " + Fmt(measuredWinRate) + " %   (theory " + Fmt(expectedWinRate) + " %)");
            report.AppendLine("Measured RTP      : " + Fmt(measuredRtp) + " %   (theory " + Fmt(expectedRtp) + " %)");
            report.AppendLine("Wins              : " + wins + " of " + SpinCount);

            report.AppendLine("--- Wins per symbol ---");
            for (int i = 0; i < symbols.Count; i++)
            {
                report.AppendLine(
                    "  " + Pad(symbols[i].DisplayName) +
                    " weight " + symbols[i].Weight.ToString().PadLeft(3) +
                    "  payout x" + symbols[i].PayoutMultiplier.ToString().PadLeft(2) +
                    "  wins " + winsPerSymbol[i].ToString().PadLeft(6));
            }

            bool winRateOk = System.Math.Abs(measuredWinRate - expectedWinRate) <= WinRateTolerance;
            bool rtpOk = System.Math.Abs(measuredRtp - expectedRtp) <= RtpTolerance;
            report.AppendLine(winRateOk && rtpOk
                ? "RESULT: PASS - measured values match the paytable theory."
                : "RESULT: CHECK - measured values drifted further than the allowed tolerance.");

            Debug.Log(report.ToString());

            if (!winRateOk || !rtpOk)
            {
                Debug.LogWarning("Slot Game: RNG simulation drifted outside tolerance. Re-run it; a single run should be within " +
                                 Fmt(WinRateTolerance) + " pp (win rate) and " + Fmt(RtpTolerance) + " pp (RTP).");
            }
        }

        /// <summary>Uses the authored assets when they exist, otherwise the canonical paytable in memory.</summary>
        private static List<SymbolData> LoadSymbols()
        {
            string[] names = { "Seven", "Bell", "Cherry", "Bar" };
            var symbols = new List<SymbolData>(names.Length);

            foreach (string name in names)
            {
                SymbolData asset = AssetDatabase.LoadAssetAtPath<SymbolData>(SymbolFolder + name + ".asset");
                if (asset != null)
                {
                    symbols.Add(asset);
                }
            }

            if (symbols.Count == names.Length)
            {
                return symbols;
            }

            // Same numbers as SlotSetupTools: Seven x50/w5, Bell x20/w15, Cherry x10/w30, Bar x5/w50.
            symbols.Clear();
            symbols.Add(CreateInMemory("Seven", 50, 5));
            symbols.Add(CreateInMemory("Bell", 20, 15));
            symbols.Add(CreateInMemory("Cherry", 10, 30));
            symbols.Add(CreateInMemory("Bar", 5, 50));
            return symbols;
        }

        private static SymbolData CreateInMemory(string displayName, int payoutMultiplier, int weight)
        {
            SymbolData data = ScriptableObject.CreateInstance<SymbolData>();
            data.Configure(displayName, null, payoutMultiplier, weight);
            return data;
        }

        private static string Fmt(double value)
        {
            return value.ToString("F2", CultureInfo.InvariantCulture);
        }

        private static string Pad(string text)
        {
            return text.PadRight(8);
        }
    }
}
