using System;
namespace IPLLegends.Rules
{
 public enum DeliveryCall { Fair, Wide, NoBall }
 public enum BoundaryResult { None, Four, Six }
 [Serializable] public sealed class DeliveryAdjudicationInput
 {
  public string strikerId, bowlerId;
  public int batterRuns, completedRuns, runningExtraRuns;
  public ExtraType runningExtraType;
  public DeliveryCall call;
  public BoundaryResult boundary;
  public bool isWicket;
  public WicketKind wicketKind;
  public string dismissedPlayerId, fielderId, assistFielderId;
 }
 public struct BoundaryCrossing
 {
  public bool TouchedGroundBeforeBoundary { get; }
  public BoundaryResult Result => TouchedGroundBeforeBoundary ? BoundaryResult.Four : BoundaryResult.Six;
  public BoundaryCrossing(bool touchedGroundBeforeBoundary) => TouchedGroundBeforeBoundary = touchedGroundBeforeBoundary;
 }
}