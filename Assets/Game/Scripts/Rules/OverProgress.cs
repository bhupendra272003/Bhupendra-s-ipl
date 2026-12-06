using System;
namespace IPLLegends.Rules
{
    /// <summary>Tracks legal balls; wides and no-balls do not advance the over.</summary>
    [Serializable]
    public sealed class OverProgress
    {
        public int legalBallsInCurrentOver { get; private set; }
        public int completedOvers { get; private set; }

        /// <summary>True only when this delivery advances the innings into a new over.</summary>
        public static bool HasOverCompleted(int previousLegalBalls, int currentLegalBalls)
        {
            return currentLegalBalls > previousLegalBalls &&
                   currentLegalBalls / 6 > previousLegalBalls / 6;
        }

        public bool RegisterDelivery(bool isWide, bool isNoBall)
        {
            if (isWide && isNoBall) throw new ArgumentException("A delivery cannot be both wide and no-ball in this M1 model.");
            if (!isWide && !isNoBall) legalBallsInCurrentOver++;
            if (legalBallsInCurrentOver < 6) return false;
            legalBallsInCurrentOver = 0;
            completedOvers++;
            return true;
        }
        public void Reset() { legalBallsInCurrentOver = 0; completedOvers = 0; }
    }
}
