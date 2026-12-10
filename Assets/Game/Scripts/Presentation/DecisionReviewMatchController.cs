using System;
using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>Orchestrates one delivery's LBW review request, evidence resolution and scoring.</summary>
    [DisallowMultipleComponent]
    public sealed class DecisionReviewMatchController : MonoBehaviour
    {
        [SerializeField] private MatchFlowCoordinator matchFlow;
        [SerializeField] private FieldingEvidenceSceneAdapter evidenceAdapter;
        [SerializeField] private LbwReviewEvidenceSceneSensor lbwEvidenceSensor;
        [SerializeField] private M33UmpireAdjudicationController umpireController;
        [SerializeField] private ReviewedDecisionScoringBridge scoringBridge;
        [SerializeField, Min(1)] private int requestWindowSeconds = 15;
        [SerializeField, Min(0)] private int reviewsPerTeamPerInnings = 2;

        private DecisionReviewService credits;
        private DecisionReviewWindowService window;
        private int configuredInnings;
        private string configuredBattingTeam;
        private string configuredBowlingTeam;

        public event Action<string> MessageChanged;
        public bool IsReviewWindowOpen => window != null &&
            (window.State == DecisionReviewWindowState.AwaitingRequest ||
             window.State == DecisionReviewWindowState.AwaitingEvidence);

        public bool CanRequestForBattingTeam
        {
            get
            {
                if (window == null || window.State != DecisionReviewWindowState.AwaitingRequest ||
                    !EnsureReviewServices())
                    return false;
                return LbwReviewRequestPolicy.CanRequest(matchFlow.CurrentBattingTeamId,
                    matchFlow.CurrentBattingTeamId, matchFlow.CurrentBowlingTeamId,
                    ReviewableDecision.Out, out _) &&
                    credits.ReviewsRemaining(matchFlow.CurrentBattingTeamId) > 0;
            }
        }

        public string ReviewButtonLabel
        {
            get
            {
                if (!IsReviewWindowOpen || window.State != DecisionReviewWindowState.AwaitingRequest)
                    return "REVIEW LBW";
                double remaining = Math.Max(0d, window.RequestDeadline - Time.timeAsDouble);
                int creditsLeft = EnsureReviewServices()
                    ? credits.ReviewsRemaining(matchFlow.CurrentBattingTeamId) : 0;
                return "REVIEW LBW  " + matchFlow.CurrentBattingTeamId + "  " +
                    Math.Ceiling(remaining) + "s  (" + creditsLeft + ")";
            }
        }

        private void Update()
        {
            if (window == null || window.State != DecisionReviewWindowState.AwaitingRequest) return;
            if (!window.TryExpire(Time.timeAsDouble)) return;
            bool scored = umpireController != null && umpireController.SubmitLBW();
            Publish(scored ? "Review window expired; original LBW out decision stands." :
                "Review window expired. " + (umpireController != null ? umpireController.LastMessage : "Umpire controller is missing."));
        }

        public bool TryOpenLbwOutReviewWindow(out string error)
        {
            error = null;
            if (matchFlow == null || evidenceAdapter == null || lbwEvidenceSensor == null ||
                umpireController == null || scoringBridge == null)
                return Reject("The LBW review flow is not fully connected.", out error);
            if (matchFlow.State != MatchFlowState.AwaitingAdjudication ||
                !evidenceAdapter.HasActiveDelivery ||
                !string.Equals(matchFlow.ActiveDeliveryId, evidenceAdapter.ActiveDeliveryId, StringComparison.Ordinal))
                return Reject("A review window requires the settled active delivery.", out error);
            if (!umpireController.CanSubmitNonFieldingDismissal)
                return Reject("Resolve running, boundary or fielding evidence before starting an LBW review.", out error);
            if (!EnsureReviewServices())
                return Reject("The innings review-credit service could not be configured.", out error);
            if (window != null && (window.State == DecisionReviewWindowState.AwaitingRequest ||
                                   window.State == DecisionReviewWindowState.AwaitingEvidence))
                return Reject("A review window is already active for this delivery.", out error);

            if (!window.TryOpen(matchFlow.ActiveDeliveryId, ReviewableDecision.Out,
                    Time.timeAsDouble, out error))
                return false;
            Publish("LBW out is provisional. Batting team has " + requestWindowSeconds +
                " seconds to request a review.");
            return true;
        }

        public bool TryRequestReviewForBattingTeam(out string error)
        {
            error = null;
            if (!CanRequestForBattingTeam)
                return Reject("The batting team has no eligible review request available.", out error);
            string deliveryId = matchFlow.ActiveDeliveryId;
            string battingTeamId = matchFlow.CurrentBattingTeamId;
            if (!lbwEvidenceSensor.TryBuildEvidence(out LbwReviewEvidence evidence, out error))
                return Reject(error ?? "LBW evidence is incomplete; the request was not submitted.", out error);
            if (!window.TryRequest(deliveryId, battingTeamId, Time.timeAsDouble, out error))
                return Reject(error, out error);

            if (!LbwReviewEvidenceResolver.TryResolve(deliveryId, matchFlow.ActiveStrikerId,
                    WicketKind.LBW, ReviewableDecision.Out, evidence,
                    out ReviewEvidenceResolution evidenceResolution, out error))
                evidenceResolution = ReviewEvidenceResolution.Inconclusive;

            if (!window.TryResolve(deliveryId, evidenceResolution, Time.timeAsDouble,
                    out DecisionReviewWindowResolution resolution, out string resolveError))
                return Reject(resolveError, out error);

            DeliveryCall reviewedDeliveryCall = evidence.isNoBall ? DeliveryCall.NoBall :
                evidence.isWide ? DeliveryCall.Wide : DeliveryCall.Fair;
            if (!scoringBridge.Submit(resolution,
                    resolution.review.finalDecision == ReviewableDecision.Out ? WicketKind.LBW : WicketKind.None,
                    reviewedDeliveryCall, out string scoringError))
                return Reject(scoringError, out error);

            Publish(FormatResolution(resolution));
            return true;
        }

        private bool EnsureReviewServices()
        {
            if (matchFlow == null ||
                string.IsNullOrWhiteSpace(matchFlow.CurrentBattingTeamId) ||
                string.IsNullOrWhiteSpace(matchFlow.CurrentBowlingTeamId) ||
                matchFlow.CurrentBattingTeamId == matchFlow.CurrentBowlingTeamId)
                return false;

            if (credits != null && configuredInnings == matchFlow.ActiveInningsNumber &&
                configuredBattingTeam == matchFlow.CurrentBattingTeamId &&
                configuredBowlingTeam == matchFlow.CurrentBowlingTeamId)
                return window != null;

            try
            {
                configuredInnings = matchFlow.ActiveInningsNumber;
                configuredBattingTeam = matchFlow.CurrentBattingTeamId;
                configuredBowlingTeam = matchFlow.CurrentBowlingTeamId;
                credits = new DecisionReviewService(configuredBattingTeam, configuredBowlingTeam,
                    configuredInnings, reviewsPerTeamPerInnings);
                window = new DecisionReviewWindowService(credits, requestWindowSeconds);
                return true;
            }
            catch (ArgumentException)
            {
                credits = null;
                window = null;
                return false;
            }
        }

        private static string FormatResolution(DecisionReviewWindowResolution resolution)
        {
            string ruling = resolution.review.resolution == ReviewResolution.Inconclusive
                ? "inconclusive; original call upheld"
                : resolution.review.resolution.ToString().ToLowerInvariant();
            return "LBW review " + ruling + "; " +
                resolution.review.finalDecision.ToString().ToUpperInvariant() + ".";
        }

        private void Publish(string message)
        {
            Action<string> handlers = MessageChanged;
            if (handlers == null) return;
            foreach (Action<string> handler in handlers.GetInvocationList())
            {
                try { handler(message); }
                catch { /* UI observers cannot alter match decisions. */ }
            }
        }

        private static bool Reject(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}
