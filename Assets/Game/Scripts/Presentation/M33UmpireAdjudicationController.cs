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

        public bool SubmitDot() => Submit(DeliveryCall.Fair, BoundaryResult.None, 0, ExtraType.None, 0);
        public bool SubmitRuns(int runs) => Submit(DeliveryCall.Fair, BoundaryResult.None, runs, ExtraType.None, 0);
        public bool SubmitBoundary(BoundaryResult boundary) => Submit(DeliveryCall.Fair, boundary, 0, ExtraType.None, 0);
        public bool SubmitWide() => Submit(DeliveryCall.Wide, BoundaryResult.None, 0, ExtraType.None, 0);
        public bool SubmitNoBall() => Submit(DeliveryCall.NoBall, BoundaryResult.None, 0, ExtraType.None, 0);
        public bool SubmitBye() => Submit(DeliveryCall.Fair, BoundaryResult.None, 0, ExtraType.Bye, 1);
        public bool SubmitLegBye() => Submit(DeliveryCall.Fair, BoundaryResult.None, 0, ExtraType.LegBye, 1);

        private bool Submit(DeliveryCall call, BoundaryResult boundary, int batterRuns,
            ExtraType extraType, int defaultExtraRuns)
        {
            if (matchFlow == null || evidenceAdapter == null)
                return Reject("Umpire controls are not connected to the match evidence adapter.");
            if (matchFlow.State != MatchFlowState.AwaitingAdjudication)
                return Reject("Wait until the ball has settled before recording the result.");
            if (!evidenceAdapter.HasActiveDelivery || evidenceAdapter.RunningState == null)
                return Reject("No active delivery evidence is available.");

            if (evidenceAdapter.RunningState.AttemptState == RunningAttemptState.Running)
                return Reject("Resolve or cancel the active running attempt before adjudicating this delivery.");

            int completedRuns = evidenceAdapter.RunningState.CompletedRuns;
            if (evidenceAdapter.SceneBoundaryResult.HasValue)
                boundary = evidenceAdapter.SceneBoundaryResult.Value;
            if (boundary != BoundaryResult.None && completedRuns > 0)
                return Reject("This rules profile cannot combine a boundary award with separately completed runs.");

            bool cleanCatchEvidenceCanDismiss = evidenceAdapter.HasCatchEvidence && call == DeliveryCall.Fair && boundary == BoundaryResult.None;
            bool wicketBreakEvidenceCanDismiss = evidenceAdapter.HasWicketBreakEvidence && boundary == BoundaryResult.None;
            bool physicalDismissalEvidencePresent = cleanCatchEvidenceCanDismiss || wicketBreakEvidenceCanDismiss;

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