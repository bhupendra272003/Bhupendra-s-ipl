using System;
using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Touch-facing scorekeeper/umpire bridge. It never awards a wicket from a button:
    /// the fielding pipeline must prove catches/run-outs from delivery-scoped scene evidence.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class M33UmpireAdjudicationController : MonoBehaviour
    {
        [SerializeField] private MatchFlowCoordinator matchFlow;
        [SerializeField] private FieldingEvidenceSceneAdapter evidenceAdapter;

        public string LastMessage { get; private set; } = "Waiting for a settled delivery.";
        public event Action<string> MessageChanged;

        /// <summary>
        /// True only while a settled delivery has no unresolved run, completed run or boundary.
        /// The adjudicator remains responsible for checking whether the selected dismissal is legal.
        /// </summary>
        public bool CanSubmitNonFieldingDismissal
        {
            get
            {
                return matchFlow != null && evidenceAdapter != null &&
                    matchFlow.State == MatchFlowState.AwaitingAdjudication &&
                    evidenceAdapter.HasActiveDelivery && evidenceAdapter.RunningState != null &&
                    evidenceAdapter.RunningState.AttemptState != RunningAttemptState.Running &&
                    evidenceAdapter.RunningState.CompletedRuns == 0 &&
                    !evidenceAdapter.SceneBoundaryResult.HasValue &&
                    !evidenceAdapter.HasCleanCatchDecision(DeliveryCall.Fair) &&
                    !evidenceAdapter.HasRunOutDecision;
            }
        }

        public bool SubmitDot() => Submit(DeliveryCall.Fair, BoundaryResult.None, 0, ExtraType.None, 0);
        public bool SubmitRuns(int runs) => Submit(DeliveryCall.Fair, BoundaryResult.None, runs, ExtraType.None, 0);
        public bool SubmitBoundary(BoundaryResult boundary) => Submit(DeliveryCall.Fair, boundary, 0, ExtraType.None, 0);
        public bool SubmitWide() => Submit(DeliveryCall.Wide, BoundaryResult.None, 0, ExtraType.None, 0);
        public bool SubmitNoBall() => Submit(DeliveryCall.NoBall, BoundaryResult.None, 0, ExtraType.None, 0);
        public bool SubmitBye() => Submit(DeliveryCall.Fair, BoundaryResult.None, 0, ExtraType.Bye, 1);
        public bool SubmitLegBye() => Submit(DeliveryCall.Fair, BoundaryResult.None, 0, ExtraType.LegBye, 1);

        public bool SubmitBowled() => SubmitNonFieldingDismissal(WicketKind.Bowled);
        public bool SubmitLBW() => SubmitNonFieldingDismissal(WicketKind.LBW);
        public bool SubmitStumped() => SubmitNonFieldingDismissal(WicketKind.Stumped);
        public bool SubmitHitWicket() => SubmitNonFieldingDismissal(WicketKind.HitWicket);

        /// <summary>
        /// Applies a completed legality resolution to the active delivery. Fair-ball run/boundary
        /// adjudication remains with the scorekeeper; only wide/no-ball calls are auto-submitted.
        /// </summary>
        public bool SubmitResolvedLegality(M33LegalityResolution resolution)
        {
            if (resolution == null || resolution.status == M33LegalityResolutionStatus.Incomplete)
                return Reject(resolution == null
                    ? "No delivery-legality resolution was supplied."
                    : resolution.reason);
            if (resolution.status == M33LegalityResolutionStatus.Fair)
                return Reject("Delivery is legal; record the ball outcome separately.");
            if (resolution.status != M33LegalityResolutionStatus.Wide &&
                resolution.status != M33LegalityResolutionStatus.NoBall)
                return Reject("Unsupported delivery-legality result.");
            if (string.IsNullOrWhiteSpace(resolution.deliveryId) || evidenceAdapter == null ||
                !string.Equals(resolution.deliveryId, evidenceAdapter.ActiveDeliveryId, StringComparison.Ordinal))
                return Reject("Delivery-legality evidence does not match the active delivery.");
            return Submit(resolution.call, BoundaryResult.None, 0, ExtraType.None, 0);
        }

        /// <summary>
        /// Builds legality from the active scene sensor after the ball settles, then submits
        /// only a resolved wide/no-ball. Incomplete sensor evidence is safely rejected.
        /// </summary>
        public bool SubmitObservedLegality()
        {
            if (evidenceAdapter == null || evidenceAdapter.LegalitySensor == null)
                return Reject("The delivery-legality scene sensor is not connected.");
            if (matchFlow == null || matchFlow.State != MatchFlowState.AwaitingAdjudication)
                return Reject("Wait until the ball has settled before resolving delivery legality.");
            M33DeliveryLegalityEvidence evidence;
            if (!evidenceAdapter.LegalitySensor.TryBuildEvidence(out evidence))
                return Reject("No active delivery-legality evidence is available.");
            M33LegalityResolution resolution = M33DeliveryLegalityResolver.Resolve(evidence);
            return SubmitResolvedLegality(resolution);
        }

        private bool SubmitNonFieldingDismissal(WicketKind wicketKind)
        {
            if (matchFlow == null || evidenceAdapter == null || !evidenceAdapter.HasActiveDelivery)
                return Reject("No active delivery is available for this dismissal.");
            if (matchFlow.State != MatchFlowState.AwaitingAdjudication)
                return Reject("Wait until the ball has settled before recording a dismissal.");
            if (wicketKind != WicketKind.Bowled && wicketKind != WicketKind.LBW &&
                wicketKind != WicketKind.Stumped && wicketKind != WicketKind.HitWicket)
                return Reject("This control only supports bowled, LBW, stumped and hit-wicket dismissals.");
            if (evidenceAdapter.RunningState == null ||
                evidenceAdapter.RunningState.AttemptState == RunningAttemptState.Running ||
                evidenceAdapter.RunningState.CompletedRuns > 0 ||
                evidenceAdapter.SceneBoundaryResult.HasValue ||
                evidenceAdapter.HasCleanCatchDecision(DeliveryCall.Fair) ||
                evidenceAdapter.HasRunOutDecision)
                return Reject("Resolve the running attempt, boundary or fielding-dismissal evidence before a non-fielding dismissal.");

            try
            {
                DeliveryAdjudicationInput input = M33UmpireDecisionBuilder.Build(
                    matchFlow.ActiveStrikerId, matchFlow.ActiveBowlerId, DeliveryCall.Fair,
                    BoundaryResult.None, 0, 0, ExtraType.None, 0);
                input.isWicket = true;
                input.wicketKind = wicketKind;
                input.dismissedPlayerId = matchFlow.ActiveStrikerId;
                InningsSnapshot result = evidenceAdapter.SubmitNonFieldingDismissal(input);
                SetMessage("Recorded " + wicketKind + ": " + result.runs + "/" + result.wickets + ".");
                return true;
            }
            catch (Exception exception) when (exception is InvalidOperationException ||
                                              exception is ArgumentException ||
                                              exception is ArgumentOutOfRangeException)
            {
                return Reject(exception.Message);
            }
        }

        private bool Submit(DeliveryCall call, BoundaryResult boundary, int batterRuns,
            ExtraType extraType, int defaultExtraRuns)
        {
            if (matchFlow == null || evidenceAdapter == null)
                return Reject("Umpire controls are not connected to the match evidence adapter.");
            if (matchFlow.State != MatchFlowState.AwaitingAdjudication)
                return Reject("Wait until the ball has settled before recording the result.");
            if (!evidenceAdapter.HasActiveDelivery || evidenceAdapter.RunningState == null)
                return Reject("No active delivery evidence is available.");

            int completedRuns = evidenceAdapter.RunningState.CompletedRuns;
            bool physicalBoundaryEvidencePresent = evidenceAdapter.SceneBoundaryResult.HasValue;
            if (physicalBoundaryEvidencePresent)
                boundary = evidenceAdapter.SceneBoundaryResult.Value;

            bool cleanCatchEvidenceCanDismiss = evidenceAdapter.HasCleanCatchDecision(call) && boundary == BoundaryResult.None;
            bool wicketBreakEvidenceCanDismiss = evidenceAdapter.HasRunOutDecision && boundary == BoundaryResult.None;
            bool physicalDismissalEvidencePresent = cleanCatchEvidenceCanDismiss || wicketBreakEvidenceCanDismiss;
            if (evidenceAdapter.RunningState.AttemptState == RunningAttemptState.Running &&
                !physicalDismissalEvidencePresent && !physicalBoundaryEvidencePresent)
                return Reject("Resolve or cancel the active running attempt, or provide valid catch/run-out/boundary evidence, before adjudicating.");

            if (boundary != BoundaryResult.None && completedRuns > 0)
                return Reject("This rules profile cannot combine a boundary award with separately completed runs.");

            // Manual run buttons must not add batter runs on top of a physical catch/run-out.
            // Completed runs remain available for a run-out because they are backed by crease evidence.
            if (cleanCatchEvidenceCanDismiss) { extraType = ExtraType.None; defaultExtraRuns = 0; }
            int extraRuns = defaultExtraRuns;
            if ((extraType == ExtraType.Bye || extraType == ExtraType.LegBye) && completedRuns > 0)
                extraRuns = completedRuns;

            DeliveryAdjudicationInput input;
            try
            {
                input = M33UmpireDecisionBuilder.Build(matchFlow.ActiveStrikerId,
                    matchFlow.ActiveBowlerId, call, boundary,
                    completedRuns > 0 || physicalDismissalEvidencePresent ? 0 : batterRuns,
                    completedRuns, extraType, extraRuns);
                InningsSnapshot result = evidenceAdapter.SubmitAfterBallSettled(input);
                SetMessage("Recorded: " + result.runs + "/" + result.wickets + " after " +
                    (result.legalBalls / 6) + "." + (result.legalBalls % 6) + " overs.");
                return true;
            }
            catch (Exception exception) when (exception is InvalidOperationException ||
                                              exception is ArgumentException ||
                                              exception is ArgumentOutOfRangeException)
            {
                return Reject(exception.Message);
            }
        }

        private bool Reject(string message)
        {
            SetMessage("Not recorded: " + message);
            return false;
        }

        private void SetMessage(string message)
        {
            LastMessage = message;
            Action<string> handlers = MessageChanged;
            if (handlers == null) return;
            foreach (Action<string> handler in handlers.GetInvocationList())
            {
                try { handler(message); }
                catch { /* UI observers cannot change a scoring decision. */ }
            }
        }
    }
}