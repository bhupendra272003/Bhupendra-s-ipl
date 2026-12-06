using System;

namespace IPLLegends.Rules
{
    /// <summary>Converts field evidence and umpire decisions into one validated scoring outcome.</summary>
    public static class DeliveryAdjudicator
    {
        public static DeliveryOutcome Adjudicate(DeliveryAdjudicationInput input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (string.IsNullOrWhiteSpace(input.strikerId)) throw new ArgumentException("Striker id is required.");
            if (string.IsNullOrWhiteSpace(input.bowlerId)) throw new ArgumentException("Bowler id is required.");
            if (input.batterRuns < 0 || input.completedRuns < 0 || input.runningExtraRuns < 0)
                throw new ArgumentOutOfRangeException(nameof(input), "Run values cannot be negative.");

            int batterRuns = input.batterRuns;
            int extraRuns = input.runningExtraRuns;
            ExtraType extraType = input.runningExtraType;

            if (input.boundary != BoundaryResult.None)
            {
                if (input.completedRuns > 0)
                    throw new InvalidOperationException("A boundary award cannot be combined with completed running runs.");
                if (extraType == ExtraType.Bye || extraType == ExtraType.LegBye)
                {
                    batterRuns = 0;
                    extraRuns = input.boundary == BoundaryResult.Six ? 6 : 4;
                }
                else
                {
                    batterRuns = input.boundary == BoundaryResult.Six ? 6 : 4;
                    extraRuns = 0;
                    extraType = ExtraType.None;
                }
            }
            else if (extraType == ExtraType.Bye || extraType == ExtraType.LegBye)
            {
                batterRuns = 0;
                if (extraRuns == 0) extraRuns = input.completedRuns;
            }
            else if (input.completedRuns > 0 && extraType == ExtraType.None)
            {
                batterRuns = input.completedRuns;
            }

            bool isNoBall = false;
            switch (input.call)
            {
                case DeliveryCall.Wide:
                    if (extraType == ExtraType.Bye || extraType == ExtraType.LegBye)
                        throw new InvalidOperationException("A wide cannot also be scored as byes or leg-byes.");
                    if (input.isWicket && input.wicketKind != WicketKind.RunOut &&
                        input.wicketKind != WicketKind.Stumped && input.wicketKind != WicketKind.HitWicket &&
                        input.wicketKind != WicketKind.ObstructingField)
                        throw new InvalidOperationException("This dismissal is not permitted from a wide in the current rules model.");
                    extraType = ExtraType.Wide;
                    if (input.boundary != BoundaryResult.None)
                    {
                        // A wide reaching the boundary is four wides plus the one-run wide penalty.
                        extraRuns = 4;
                    }
                    else if (input.completedRuns > 0)
                    {
                        // Runs completed while the ball remains a wide are additional wides.
                        extraRuns += input.completedRuns;
                    }
                    batterRuns = 0;
                    break;
                case DeliveryCall.NoBall:
                    if (input.isWicket && input.wicketKind != WicketKind.RunOut &&
                        input.wicketKind != WicketKind.ObstructingField && input.wicketKind != WicketKind.HitBallTwice)
                        throw new InvalidOperationException("This dismissal is not permitted from a no-ball in the current rules model.");
                    if (extraType == ExtraType.Wide)
                        throw new InvalidOperationException("A no-ball cannot also be scored as a wide.");
                    isNoBall = true;
                    if (extraType != ExtraType.Bye && extraType != ExtraType.LegBye)
                        extraType = ExtraType.NoBall;
                    break;
                case DeliveryCall.Fair:
                    if (extraType == ExtraType.Wide || extraType == ExtraType.NoBall)
                        throw new InvalidOperationException("A fair delivery cannot carry a wide/no-ball extras type.");
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(input.call));
            }

            var outcome = new DeliveryOutcome
            {
                strikerId = input.strikerId,
                bowlerId = input.bowlerId,
                batterRuns = batterRuns,
                extraRuns = extraRuns,
                extraType = extraType,
                isNoBall = isNoBall,
                isWicket = input.isWicket,
                wicketKind = input.isWicket ? input.wicketKind : WicketKind.None,
                dismissedPlayerId = input.isWicket ? input.dismissedPlayerId : null
            };
            outcome.Validate();
            return outcome;
        }

        public static BoundaryResult ClassifyBoundary(bool touchedGroundBeforeCrossing) =>
            touchedGroundBeforeCrossing ? BoundaryResult.Four : BoundaryResult.Six;

        public static bool IsCatchOut(bool cleanControl, bool ballTouchedGroundBeforeControl) =>
            cleanControl && !ballTouchedGroundBeforeControl;

        public static bool IsRunOut(bool wicketBrokenBeforeGrounding, bool batterGroundedBehindCrease) =>
            wicketBrokenBeforeGrounding && !batterGroundedBehindCrease;
    }
}