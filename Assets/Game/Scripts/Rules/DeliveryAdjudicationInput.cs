using System;

namespace IPLLegends.Rules
{
    public enum DeliveryCall { Fair, Wide, NoBall }
    public enum BoundaryResult { None, Four, Six }

    /// <summary>Evidence gathered by gameplay; the adjudicator converts it into a scoreable outcome.</summary>
    [Serializable]
    public sealed class DeliveryAdjudicationInput
    {
        public string strikerId;
        public string bowlerId;
        public int batterRuns;
        public int completedRuns;
        public ExtraType runningExtraType;
        public int runningExtraRuns;
        public DeliveryCall call;
        public BoundaryResult boundary;
        public bool isWicket;
        public WicketKind wicketKind;
        public string dismissedPlayerId;
    }

    public struct BoundaryCrossing
    {
        public bool TouchedGroundBeforeBoundary { get; }
        public BoundaryResult Result => TouchedGroundBeforeBoundary ? BoundaryResult.Four : BoundaryResult.Six;
        public BoundaryCrossing(bool touchedGroundBeforeBoundary) =>
            TouchedGroundBeforeBoundary = touchedGroundBeforeBoundary;
    }
}