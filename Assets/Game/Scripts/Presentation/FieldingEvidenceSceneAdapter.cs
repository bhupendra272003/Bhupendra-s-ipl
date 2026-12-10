using System;
using System.Collections.Generic;
using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    public enum FielderSceneActionKind { Collection, Throw }

    [Serializable]
    public sealed class FielderSceneActionEvidence
    {
        public string deliveryId;
        public string fielderId;
        public FielderSceneActionKind action;
        public double timestamp;
        public Vector3 ballPosition;
    }

    /// <summary>
    /// Scene-facing evidence adapter for M33. Animation events and crease/wicket trigger
    /// relays report physical facts here; this component never changes the score directly.
    /// Submit is accepted only after MatchFlowCoordinator reports a settled delivery.
    /// </summary>
    public sealed class FieldingEvidenceSceneAdapter : MonoBehaviour
    {
        [SerializeField] private MatchFlowCoordinator matchFlow;
        [SerializeField] private BallGroundContactTracker ballGroundContact;
        [SerializeField] private BoundaryLineDetector boundaryDetector;
        [SerializeField] private WicketBreakStateSensor[] wicketBreakSensors;
        [SerializeField] private M33DeliveryLegalitySceneSensor legalitySensor;
        [SerializeField] private M33CompetitionRuleEvidenceSceneBridge competitionRuleBridge;

        private readonly List<CreaseGroundingEvidence> grounding = new List<CreaseGroundingEvidence>();
        private readonly List<FielderSceneActionEvidence> fielderActions = new List<FielderSceneActionEvidence>();
        private string deliveryId;
        private BatterRunningState batters;
        private CatchEvidence catchEvidence;
        private WicketBreakEvidence wicketBreak;
        private bool boundaryReached;
        private BoundaryResult? sceneBoundaryResult;

        public MatchFlowCoordinator MatchFlow => matchFlow;
        public BallGroundContactTracker BallGroundContact => ballGroundContact;
        public BoundaryLineDetector BoundaryDetector => boundaryDetector;
        public M33DeliveryLegalitySceneSensor LegalitySensor => legalitySensor;
        public M33CompetitionRuleEvidenceSceneBridge CompetitionRuleBridge => competitionRuleBridge;
        public WicketBreakStateSensor[] WicketBreakSensors => wicketBreakSensors;
        public bool HasActiveDelivery => !string.IsNullOrWhiteSpace(deliveryId);
        public bool HasCatchEvidence => catchEvidence != null;
        public bool HasWicketBreakEvidence => wicketBreak != null;
        public bool HasCleanCatchDecision(DeliveryCall call) => HasActiveDelivery &&
            CatchAdjudicationService.Resolve(deliveryId, catchEvidence, call).IsOut;
        public bool HasRunOutDecision => HasActiveDelivery && batters != null &&
            new RunOutAdjudicationService().Resolve(deliveryId, batters, wicketBreak, grounding).IsOut;
        public string ActiveDeliveryId => deliveryId;
        public BatterRunningState RunningState => batters;
        public int GroundingEvidenceCount => grounding.Count;
        public int FielderActionCount => fielderActions.Count;
        public BoundaryResult? SceneBoundaryResult => sceneBoundaryResult;
        public bool HasBoundaryBeenReached => boundaryReached;
        public event Action<FielderSceneActionEvidence> FielderActionReported;

        private void OnEnable()
        {
            if (ballGroundContact != null)
                ballGroundContact.GroundContactRecorded += HandleBallGroundContact;
            if (boundaryDetector != null)
                boundaryDetector.BoundaryCrossed += HandleBoundaryCrossed;
            if (wicketBreakSensors != null)
                foreach (WicketBreakStateSensor sensor in wicketBreakSensors)
                    if (sensor != null) sensor.WicketActuallyBroken += HandleWicketActuallyBroken;
            if (matchFlow != null)
            {
                matchFlow.StateChanged += HandleMatchFlowStateChanged;
                if (matchFlow.State == MatchFlowState.BallInFlight) BeginCurrentDelivery();
            }
        }

        private void OnDisable()
        {
            if (ballGroundContact != null)
                ballGroundContact.GroundContactRecorded -= HandleBallGroundContact;
            if (boundaryDetector != null)
                boundaryDetector.BoundaryCrossed -= HandleBoundaryCrossed;
            if (wicketBreakSensors != null)
                foreach (WicketBreakStateSensor sensor in wicketBreakSensors)
                    if (sensor != null) sensor.WicketActuallyBroken -= HandleWicketActuallyBroken;
            if (matchFlow != null)
                matchFlow.StateChanged -= HandleMatchFlowStateChanged;
        }

        /// <summary>Start a delivery using the active player identities exposed by MatchFlowCoordinator.</summary>
        public bool BeginCurrentDelivery()
        {
            if (matchFlow == null) return false;
            string activeId = matchFlow.ActiveDeliveryId;
            if (string.IsNullOrWhiteSpace(activeId)) return false;
            return BeginDelivery(activeId, matchFlow.ActiveStrikerId, matchFlow.ActiveNonStrikerId);
        }

        private void HandleMatchFlowStateChanged(MatchFlowState state)
        {
            if (state == MatchFlowState.BallInFlight && !HasActiveDelivery)
                BeginCurrentDelivery();
        }
        /// <summary>Call once after the match coordinator successfully launches a delivery.</summary>
        public bool BeginDelivery(string id, string strikerId, string nonStrikerId)
        {
            if (HasActiveDelivery || matchFlow == null || matchFlow.State != MatchFlowState.BallInFlight ||
                string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(strikerId) ||
                string.IsNullOrWhiteSpace(nonStrikerId) || strikerId == nonStrikerId || (legalitySensor != null && !legalitySensor.IsConfigured))
                return false;

            deliveryId = id;
            batters = new BatterRunningState(strikerId, nonStrikerId);
            catchEvidence = null;
            wicketBreak = null;
            boundaryReached = false;
            sceneBoundaryResult = null;
            grounding.Clear();
            fielderActions.Clear();
            if (ballGroundContact != null) ballGroundContact.ResetGroundContact();
            if (boundaryDetector != null) boundaryDetector.ResetForNextDelivery();
            if (legalitySensor != null && !legalitySensor.BeginDelivery(id))
            {
                deliveryId = null;
                batters = null;
                return false;
            }
            if (competitionRuleBridge != null)
            {
                string requestedOverId = matchFlow.ActiveOverId;
                string previousOverId = competitionRuleBridge.ActiveOverId;
                if (!string.Equals(previousOverId, requestedOverId, StringComparison.Ordinal))
                {
                    if (!string.IsNullOrWhiteSpace(previousOverId) && !competitionRuleBridge.EndOver(previousOverId))
                    {
                        if (legalitySensor != null) legalitySensor.EndDelivery(id);
                        deliveryId = null; batters = null;
                        return false;
                    }
                    if (!competitionRuleBridge.BeginOver(requestedOverId))
                    {
                        if (legalitySensor != null) legalitySensor.EndDelivery(id);
                        deliveryId = null; batters = null;
                        return false;
                    }
                }
                if (!competitionRuleBridge.BeginDelivery(id))
                {
                    if (legalitySensor != null) legalitySensor.EndDelivery(id);
                    deliveryId = null; batters = null;
                    return false;
                }
            }
            if (wicketBreakSensors != null)
                foreach (WicketBreakStateSensor sensor in wicketBreakSensors)
                    if (sensor != null) sensor.ResetForNextDelivery();
            return true;
        }

        /// <summary>Forward completed observations from the bowling-action and fielding-position rule systems.</summary>
        public bool ReportCompetitionRuleFacts(bool illegalDeliveryAction, bool wasShortPitchedDelivery,
            bool fieldingRestrictionWasBreached)
        {
            return HasActiveDelivery && competitionRuleBridge != null &&
                competitionRuleBridge.ReportDeliveryFacts(deliveryId, illegalDeliveryAction,
                    wasShortPitchedDelivery, fieldingRestrictionWasBreached);
        }

        public bool ReportIllegalDeliveryAction(bool confirmed)
        {
            return HasActiveDelivery && competitionRuleBridge != null &&
                competitionRuleBridge.ReportIllegalDeliveryAction(deliveryId, confirmed);
        }

        public bool ReportShortPitchedDelivery(bool confirmed)
        {
            return HasActiveDelivery && competitionRuleBridge != null &&
                competitionRuleBridge.ReportShortPitchedDelivery(deliveryId, confirmed);
        }

        public bool ReportFieldingRestriction(bool breached)
        {
            return HasActiveDelivery && competitionRuleBridge != null &&
                competitionRuleBridge.ReportFieldingRestriction(deliveryId, breached);
        }

        /// <summary>Commit all enabled additional rule checks for this delivery to the legality sensor.</summary>
        public bool CompleteCompetitionRuleChecks()
        {
            return HasActiveDelivery && competitionRuleBridge != null &&
                competitionRuleBridge.CompleteDeliveryChecks(deliveryId);
        }

        /// <summary>Submit an authoritative non-fielding dismissal through the normal match scoring path.</summary>
        public InningsSnapshot SubmitNonFieldingDismissal(DeliveryAdjudicationInput input)
        {
            if (!HasActiveDelivery || matchFlow == null || matchFlow.State != MatchFlowState.AwaitingAdjudication)
                throw new InvalidOperationException("A dismissal can only be submitted after the ball has settled.");
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (!input.isWicket || input.wicketKind == WicketKind.None ||
                input.wicketKind == WicketKind.Caught || input.wicketKind == WicketKind.RunOut)
                throw new InvalidOperationException("Only non-fielding dismissal kinds may use this submission path.");
            InningsSnapshot snapshot = matchFlow.SubmitAdjudication(input);
            ClearDelivery();
            return snapshot;
        }

        /// <summary>
        /// Submit a DRS-resolved non-fielding decision through the authoritative match scorer.
        /// Fielding and boundary evidence cannot be discarded through this path.
        /// </summary>
        public InningsSnapshot SubmitReviewedDecision(DeliveryAdjudicationInput input)
        {
            if (!HasActiveDelivery || matchFlow == null || matchFlow.State != MatchFlowState.AwaitingAdjudication)
                throw new InvalidOperationException("A reviewed decision can only be submitted after the ball has settled.");
            if (input == null) throw new ArgumentNullException(nameof(input));
            if ((input.isWicket && input.wicketKind != WicketKind.Bowled &&
                 input.wicketKind != WicketKind.LBW && input.wicketKind != WicketKind.Stumped &&
                 input.wicketKind != WicketKind.HitWicket) ||
                (!input.isWicket && input.wicketKind != WicketKind.None))
                throw new InvalidOperationException("Only a reviewed non-fielding decision may use this submission path.");
            if (boundaryReached || sceneBoundaryResult.HasValue ||
                HasCleanCatchDecision(DeliveryCall.Fair) || HasRunOutDecision)
                throw new InvalidOperationException("Resolve boundary or fielding evidence through the fielding adjudication path.");
            if (batters != null && batters.AttemptState == RunningAttemptState.Running)
                throw new InvalidOperationException("Resolve the active running attempt before applying a review.");

            InningsSnapshot snapshot = matchFlow.SubmitAdjudication(input);
            ClearDelivery();
            return snapshot;
        }

        /// <summary>Called by the RUN input/animation relay when the batters commit to a run.</summary>
        public bool ReportRunStarted()
        {
            return HasActiveDelivery && batters != null && batters.StartRun(Time.timeAsDouble);
        }

        /// <summary>Report a controlled pickup; chase proximity alone is not a collection.</summary>
        public bool ReportFielderCollection(string fielderId, Vector3 ballPosition, bool controlled)
        {
            return ReportFielderAction(fielderId, FielderSceneActionKind.Collection, ballPosition, controlled);
        }

        /// <summary>Report a throw only from the animation/physics release event.</summary>
        public bool ReportFielderThrow(string fielderId, Vector3 ballPosition, bool ballReleased)
        {
            return ReportFielderAction(fielderId, FielderSceneActionKind.Throw, ballPosition, ballReleased);
        }

        private bool ReportFielderAction(string fielderId, FielderSceneActionKind action, Vector3 ballPosition, bool confirmed)
        {
            if (!HasActiveDelivery || !confirmed || string.IsNullOrWhiteSpace(fielderId) ||
                float.IsNaN(ballPosition.x) || float.IsInfinity(ballPosition.x) ||
                float.IsNaN(ballPosition.y) || float.IsInfinity(ballPosition.y) ||
                float.IsNaN(ballPosition.z) || float.IsInfinity(ballPosition.z)) return false;
            var evidence = new FielderSceneActionEvidence
            { deliveryId = deliveryId, fielderId = fielderId, action = action,
              timestamp = Time.timeAsDouble, ballPosition = ballPosition };
            fielderActions.Add(evidence);
            if (wicketBreakSensors != null &&
                (action == FielderSceneActionKind.Collection || action == FielderSceneActionKind.Throw))
                foreach (WicketBreakStateSensor sensor in wicketBreakSensors)
                    if (sensor != null) sensor.SetResponsibleFielder(fielderId);
            Action<FielderSceneActionEvidence> handlers = FielderActionReported;
            if (handlers != null)
            {
                foreach (Action<FielderSceneActionEvidence> handler in handlers.GetInvocationList())
                {
                    try { handler(evidence); }
                    catch { /* Presentation observers cannot affect adjudication or scoring. */ }
                }
            }
            return true;
        }
        /// <summary>Called by the fielder-hand trigger only after the ball is demonstrably secured.</summary>
        public bool ReportCatchControl(string batterId, string fielderId, bool controlled)
        {
            if (!HasActiveDelivery || !controlled || string.IsNullOrWhiteSpace(batterId) ||
                string.IsNullOrWhiteSpace(fielderId) || boundaryReached)
                return false;

            catchEvidence = new CatchEvidence
            {
                deliveryId = deliveryId,
                batterId = batterId,
                fielderId = fielderId,
                controlTimestamp = Time.timeAsDouble,
                groundContactTimestamp = ballGroundContact != null && ballGroundContact.HasTouchedGround
                    ? ballGroundContact.LastGroundContactTimestamp : double.PositiveInfinity,
                controlled = true,
                boundaryAlreadyReached = false
            };
            return true;
        }

        /// <summary>Called by the boundary sensor when the ball has crossed the rope.</summary>
        public void ReportBoundaryReached()
        {
            if (!HasActiveDelivery) return;
            boundaryReached = true;
            if (catchEvidence != null) catchEvidence.boundaryAlreadyReached = true;
        }

        /// <summary>Accept the four/six classification produced by the existing boundary sensor.</summary>
        public bool ReportBoundaryCrossing(BoundaryCrossing crossing)
        {
            if (!HasActiveDelivery) return false;
            sceneBoundaryResult = crossing.Result;
            ReportBoundaryReached();
            return true;
        }

        private void HandleBoundaryCrossed(BoundaryCrossing crossing)
        {
            ReportBoundaryCrossing(crossing);
        }

        /// <summary>
        /// Called by a wicket-break animation/physics relay only after stump/bail separation
        /// has been confirmed. A ball impact event by itself must never call this method.
        /// </summary>
        public bool ReportWicketActuallyBroken(string fielderId, BattingEnd attackedEnd, bool actuallyBroken)
        {
            if (!HasActiveDelivery || !actuallyBroken || string.IsNullOrWhiteSpace(fielderId) ||
                !Enum.IsDefined(typeof(BattingEnd), attackedEnd))
                return false;

            wicketBreak = new WicketBreakEvidence
            {
                deliveryId = deliveryId,
                fielderId = fielderId,
                attackedEnd = attackedEnd,
                timestamp = Time.timeAsDouble,
                wicketActuallyBroken = true
            };
            return true;
        }

        /// <summary>
        /// Called by a batter-foot/crease trigger relay. The trigger must distinguish the
        /// correct end and whether the batter's grounded bat/body is behind the crease.
        /// </summary>
        public bool ReportCreaseGrounding(string batterId, BattingEnd end, bool groundedBehindCrease)
        {
            if (!HasActiveDelivery || string.IsNullOrWhiteSpace(batterId) ||
                !Enum.IsDefined(typeof(BattingEnd), end))
                return false;

            double timestamp = Time.timeAsDouble;
            grounding.Add(new CreaseGroundingEvidence
            {
                deliveryId = deliveryId,
                batterId = batterId,
                end = end,
                timestamp = timestamp,
                groundedBehindCrease = groundedBehindCrease
            });
            // Unsafe/short-of-crease evidence is relevant to run-out adjudication but must not
            // count as a completed run. Only confirmed safe grounding advances running state.
            if (groundedBehindCrease && batters != null) batters.RecordGrounding(batterId, end, timestamp);
            return true;
        }

        /// <summary>
        /// Submit the collected scene evidence through the existing authoritative match-flow
        /// coordinator. Evidence is retained if validation fails so the caller can diagnose it.
        /// </summary>
        public InningsSnapshot SubmitAfterBallSettled(DeliveryAdjudicationInput input)
        {
            if (!HasActiveDelivery || matchFlow == null || matchFlow.State != MatchFlowState.AwaitingAdjudication)
                throw new InvalidOperationException("A fielding delivery can only be submitted after the ball has settled.");
            if (input == null) throw new ArgumentNullException(nameof(input));

            if (boundaryReached && input.boundary == BoundaryResult.None)
                throw new InvalidOperationException("Boundary sensor evidence must be adjudicated as a boundary before submission.");
            if (sceneBoundaryResult.HasValue && input.boundary != sceneBoundaryResult.Value)
                throw new InvalidOperationException("Adjudication boundary result does not match the physical boundary sensor evidence.");

            InningsSnapshot snapshot = matchFlow.SubmitFieldingAdjudication(
                deliveryId, input, catchEvidence, batters, wicketBreak, grounding);
            ClearDelivery();
            return snapshot;
        }

        public void CancelUnresolvedDelivery()
        {
            if (matchFlow != null && matchFlow.State == MatchFlowState.BallInFlight)
                ClearDelivery();
        }

        private void HandleWicketActuallyBroken(string fielderId, BattingEnd attackedEnd, double timestamp)
        {
            if (!HasActiveDelivery || wicketBreak != null || string.IsNullOrWhiteSpace(fielderId) ||
                !Enum.IsDefined(typeof(BattingEnd), attackedEnd) ||
                double.IsNaN(timestamp) || double.IsInfinity(timestamp))
                return;

            wicketBreak = new WicketBreakEvidence
            {
                deliveryId = deliveryId,
                fielderId = fielderId,
                attackedEnd = attackedEnd,
                timestamp = timestamp,
                wicketActuallyBroken = true
            };
        }

        private void HandleBallGroundContact(double timestamp)
        {
            if (catchEvidence != null && double.IsPositiveInfinity(catchEvidence.groundContactTimestamp))
                catchEvidence.groundContactTimestamp = timestamp;
        }

        private void ClearDelivery()
        {
            if (competitionRuleBridge != null && !string.IsNullOrWhiteSpace(deliveryId) &&
                string.Equals(competitionRuleBridge.ActiveDeliveryId, deliveryId, StringComparison.Ordinal))
                competitionRuleBridge.CancelDelivery(deliveryId);
            if (legalitySensor != null && !string.IsNullOrWhiteSpace(deliveryId))
                legalitySensor.EndDelivery(deliveryId);
            deliveryId = null;
            batters = null;
            catchEvidence = null;
            wicketBreak = null;
            boundaryReached = false;
            sceneBoundaryResult = null;
            grounding.Clear();
            fielderActions.Clear();
        }
    }
}
