using System;
using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Applies a resolved non-fielding DRS decision to the current settled delivery.
    /// The review resolver must validate its evidence before this method is called.
    /// </summary>
    public sealed class ReviewedDecisionScoringBridge : MonoBehaviour
    {
        [SerializeField] private MatchFlowCoordinator matchFlow;
        [SerializeField] private FieldingEvidenceSceneAdapter evidenceAdapter;

        public bool Submit(DecisionReviewWindowResolution resolution, WicketKind reviewedWicketKind,
            out string error)
        {
            return Submit(resolution, reviewedWicketKind, DeliveryCall.Fair, out error);
        }

        public bool Submit(DecisionReviewWindowResolution resolution, WicketKind reviewedWicketKind,
            DeliveryCall deliveryCall, out string error)
        {
            error = null;
            if (matchFlow == null || evidenceAdapter == null)
                return Reject("The reviewed-decision scoring bridge is not connected.", out error);
            if (matchFlow.State != MatchFlowState.AwaitingAdjudication ||
                !evidenceAdapter.HasActiveDelivery)
                return Reject("A reviewed decision can only be applied to a settled active delivery.", out error);
            if (!string.Equals(matchFlow.ActiveDeliveryId, evidenceAdapter.ActiveDeliveryId,
                    StringComparison.Ordinal))
                return Reject("Match flow and fielding evidence refer to different deliveries.", out error);

            try
            {
                int completedRuns = evidenceAdapter.RunningState != null
                    ? evidenceAdapter.RunningState.CompletedRuns : 0;
                DeliveryAdjudicationInput input = ReviewedDecisionInputBuilder.Build(resolution,
                    matchFlow.ActiveDeliveryId, matchFlow.ActiveStrikerId, matchFlow.ActiveBowlerId,
                    deliveryCall, completedRuns, reviewedWicketKind);
                InningsSnapshot score = evidenceAdapter.SubmitReviewedDecision(input);
                error = "Recorded reviewed decision: " + score.runs + "/" + score.wickets + ".";
                return true;
            }
            catch (Exception exception) when (exception is InvalidOperationException ||
                                              exception is ArgumentException ||
                                              exception is ArgumentOutOfRangeException)
            {
                return Reject(exception.Message, out error);
            }
        }

        private static bool Reject(string message, out string error)
        {
            error = "Not recorded: " + message;
            return false;
        }
    }
}
