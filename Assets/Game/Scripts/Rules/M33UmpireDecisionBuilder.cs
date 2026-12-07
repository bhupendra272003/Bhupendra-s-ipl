using System;
using IPLLegends.Rules;

namespace IPLLegends.Rules
{
    /// <summary>Builds a validated scorekeeper/umpire input; physical catch, run-out and boundary evidence
    /// is still resolved by FieldingDeliveryPipeline before the scorer is allowed to commit.</summary>
    public static class M33UmpireDecisionBuilder
    {
        public static DeliveryAdjudicationInput Build(string strikerId, string bowlerId,
            DeliveryCall call, BoundaryResult boundary, int batterRuns, int completedRuns,
            ExtraType runningExtraType, int runningExtraRuns)
        {
            if (string.IsNullOrWhiteSpace(strikerId)) throw new ArgumentException("Striker ID is required.", nameof(strikerId));
            if (string.IsNullOrWhiteSpace(bowlerId)) throw new ArgumentException("Bowler ID is required.", nameof(bowlerId));
            if (!Enum.IsDefined(typeof(DeliveryCall), call)) throw new ArgumentOutOfRangeException(nameof(call));
            if (!Enum.IsDefined(typeof(BoundaryResult), boundary)) throw new ArgumentOutOfRangeException(nameof(boundary));
            if (!Enum.IsDefined(typeof(ExtraType), runningExtraType)) throw new ArgumentOutOfRangeException(nameof(runningExtraType));
            if (batterRuns < 0 || batterRuns > 6) throw new ArgumentOutOfRangeException(nameof(batterRuns));
            if (completedRuns < 0 || completedRuns > 6) throw new ArgumentOutOfRangeException(nameof(completedRuns));
            if (runningExtraRuns < 0 || runningExtraRuns > 6) throw new ArgumentOutOfRangeException(nameof(runningExtraRuns));
            if (boundary != BoundaryResult.None && completedRuns > 0)
                throw new InvalidOperationException("A boundary result cannot be combined with separately completed runs in the current M33 rules profile.");
            if (call == DeliveryCall.Wide && (runningExtraType == ExtraType.Bye || runningExtraType == ExtraType.LegBye))
                throw new InvalidOperationException("A wide cannot also be recorded as byes or leg-byes.");
            if (call == DeliveryCall.NoBall && runningExtraType == ExtraType.Wide)
                throw new InvalidOperationException("A no-ball cannot also be recorded as a wide.");
            if (call == DeliveryCall.Fair && (runningExtraType == ExtraType.Wide || runningExtraType == ExtraType.NoBall))
                throw new InvalidOperationException("A fair delivery cannot carry wide/no-ball extras.");

            return new DeliveryAdjudicationInput
            {
                strikerId = strikerId,
                bowlerId = bowlerId,
                call = call,
                boundary = boundary,
                batterRuns = batterRuns,
                completedRuns = completedRuns,
                runningExtraType = runningExtraType,
                runningExtraRuns = runningExtraRuns,
                isWicket = false,
                wicketKind = WicketKind.None
            };
        }
    }
}