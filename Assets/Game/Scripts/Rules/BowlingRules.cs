using System;
using IPLLegends.Core;

namespace IPLLegends.Rules
{
    /// <summary>Single quota authority for human, AI and simulated matches.</summary>
    public static class BowlingRules
    {
        public static int GetMaxOversPerBowler(int inningsOvers)
        {
            switch (inningsOvers)
            {
                case 5: return 1;
                case 10: return 2;
                case 20: return 4;
                default: throw new ArgumentOutOfRangeException(nameof(inningsOvers), "Supported formats are 5, 10 and 20 overs.");
            }
        }
        public static int GetMaxOversPerBowler(MatchFormat format) => GetMaxOversPerBowler((int)format);
        public static bool CanStartOver(int inningsOvers, int completedOversByBowler)
        {
            if (completedOversByBowler < 0) throw new ArgumentOutOfRangeException(nameof(completedOversByBowler));
            return completedOversByBowler < GetMaxOversPerBowler(inningsOvers);
        }
        public static void EnsureCanStartOver(int inningsOvers, int completedOversByBowler)
        {
            if (!CanStartOver(inningsOvers, completedOversByBowler))
                throw new InvalidOperationException("This bowler has reached the maximum overs quota for this format.");
        }
    }
}
