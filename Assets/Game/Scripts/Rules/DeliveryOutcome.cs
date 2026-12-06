using System;

namespace IPLLegends.Rules
{
    public enum ExtraType { None, Wide, NoBall, Bye, LegBye }
    public enum WicketKind { None, Bowled, Caught, LBW, RunOut, Stumped, HitWicket, RetiredOut, ObstructingField, HitBallTwice }

    /// <summary>One completed delivery as adjudicated by the match/physics layer.</summary>
    [Serializable]
    public sealed class DeliveryOutcome
    {
        public string strikerId;
        public string bowlerId;
        public int batterRuns;
        public int extraRuns;
        public ExtraType extraType;
        // Separate penalty flag allows a no-ball to also carry byes or leg-byes.
        public bool isNoBall;
        public bool isWicket;
        public WicketKind wicketKind;
        public string dismissedPlayerId;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(strikerId)) throw new ArgumentException("Striker id is required.");
            if (string.IsNullOrWhiteSpace(bowlerId)) throw new ArgumentException("Bowler id is required.");
            if (batterRuns < 0 || batterRuns > 6) throw new ArgumentOutOfRangeException(nameof(batterRuns));
            if (extraRuns < 0 || extraRuns > 6) throw new ArgumentOutOfRangeException(nameof(extraRuns));
            if (extraType == ExtraType.Wide && batterRuns != 0)
                throw new InvalidOperationException("A wide cannot be credited as batter runs.");
            if ((extraType == ExtraType.Bye || extraType == ExtraType.LegBye) && batterRuns != 0)
                throw new InvalidOperationException("Bye and leg-bye runs cannot also be credited to the batter.");
            if (isNoBall && extraType == ExtraType.Wide)
                throw new InvalidOperationException("A delivery cannot be both a wide and a no-ball.");
            if (extraType == ExtraType.None && extraRuns != 0)
                throw new InvalidOperationException("Extra runs require an extras type.");
            if (extraType == ExtraType.Wide && extraRuns < 0) throw new InvalidOperationException("Wide runs cannot be negative.");
            if (isWicket && (wicketKind == WicketKind.None || string.IsNullOrWhiteSpace(dismissedPlayerId)))
                throw new InvalidOperationException("A wicket requires a dismissal kind and dismissed player.");
            if (!isWicket && wicketKind != WicketKind.None)
                throw new InvalidOperationException("Wicket kind must be None when no wicket falls.");
        }

        public bool IsNoBall => isNoBall || extraType == ExtraType.NoBall;
        public bool IsLegalBall => extraType != ExtraType.Wide && !IsNoBall;
        public int PenaltyExtra => extraType == ExtraType.Wide || IsNoBall ? 1 : 0;
        public int TotalRuns => batterRuns + extraRuns + PenaltyExtra;
        public int BowlerConcededRuns => batterRuns + PenaltyExtra +
            (extraType == ExtraType.Bye || extraType == ExtraType.LegBye ? 0 : extraRuns);
        public bool CountsAsBallFaced => extraType != ExtraType.Wide;
        public bool CreditsBowlerWithWicket => isWicket &&
            (wicketKind == WicketKind.Bowled || wicketKind == WicketKind.Caught ||
             wicketKind == WicketKind.LBW || wicketKind == WicketKind.Stumped ||
             wicketKind == WicketKind.HitWicket);
    }
}