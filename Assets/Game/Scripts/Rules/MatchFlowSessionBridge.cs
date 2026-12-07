using System;
using System.Collections.Generic;

namespace IPLLegends.Rules
{
    /// <summary>
    /// Coordinates the deterministic delivery state machine with fielding adjudication and the
    /// authoritative match session. It contains no Unity dependencies and can be driven by a scene.
    /// </summary>
    public sealed class MatchFlowSessionBridge
    {
        private readonly MatchFlowStateMachine flow;
        private readonly MatchSessionCoordinator session;
        private readonly FieldingDeliveryPipeline fielding;

        public MatchFlowStateMachine Flow => flow;
        public MatchSessionCoordinator Session => session;

        public MatchFlowSessionBridge(MatchFlowStateMachine flow,
            MatchSessionCoordinator session, FieldingDeliveryPipeline fielding = null)
        {
            this.flow = flow ?? throw new ArgumentNullException(nameof(flow));
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.fielding = fielding ?? new FieldingDeliveryPipeline();
        }

        public bool TryStartDelivery() => flow.TryStartDelivery();

        public bool MarkBallSettled() => flow.MarkBallSettled();

        public FieldingDeliveryResult RegisterSettledDelivery(string deliveryId,
            DeliveryAdjudicationInput input, CatchEvidence catchEvidence,
            BatterRunningState batters, WicketBreakEvidence wicketBreak,
            IList<CreaseGroundingEvidence> groundingEvidence, string nonStrikerId)
        {
            if (flow.State != MatchFlowState.AwaitingAdjudication)
                throw new InvalidOperationException("The ball must settle before its delivery can be registered.");

            string activeNonStrikerId = batters == null ? nonStrikerId : batters.NonStrikerId;
            FieldingDeliveryResult result = fielding.ResolveAndRegister(deliveryId, input,
                catchEvidence, batters, wicketBreak, groundingEvidence, session, activeNonStrikerId);

            bool overComplete = result.Snapshot.legalBalls > 0 &&
                                result.Snapshot.legalBalls % 6 == 0;
            flow.MarkDeliveryScored(result.Snapshot.isComplete, overComplete, result.Outcome.isWicket);
            return result;
        }

        public bool CompleteBatterChange() => flow.CompleteBatterChange();

        public bool CompleteBowlerChange() => flow.CompleteBowlerChange();
    }
}