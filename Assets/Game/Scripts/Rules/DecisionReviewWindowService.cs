using System;

namespace IPLLegends.Rules
{
    public enum DecisionReviewWindowState
    {
        Closed,
        AwaitingRequest,
        AwaitingEvidence,
        Resolved,
        Expired
    }

    [Serializable]
    public sealed class DecisionReviewWindowResolution
    {
        public string deliveryId;
        public string requestingTeamId;
        public ReviewableDecision originalDecision;
        public DecisionReviewResult review;
    }

    /// <summary>
    /// Delivery-scoped DRS request window. Credits remain owned by DecisionReviewService;
    /// this class prevents late, duplicate, or stale-delivery review requests.
    /// </summary>
    public sealed class DecisionReviewWindowService
    {
        private readonly DecisionReviewService credits;
        private readonly double requestWindowSeconds;
        private string activeDeliveryId;
        private ReviewableDecision originalDecision;
        private double openedAt;
        private double requestedAt;
        private string requestingTeamId;

        public DecisionReviewWindowState State { get; private set; }
        public string ActiveDeliveryId => activeDeliveryId;
        public ReviewableDecision OriginalDecision => originalDecision;
        public double RequestDeadline => openedAt + requestWindowSeconds;

        public DecisionReviewWindowService(DecisionReviewService credits, int requestWindowSeconds)
        {
            this.credits = credits ?? throw new ArgumentNullException(nameof(credits));
            if (requestWindowSeconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(requestWindowSeconds),
                    "The review request window must be greater than zero.");
            this.requestWindowSeconds = requestWindowSeconds;
            State = DecisionReviewWindowState.Closed;
        }

        public bool TryOpen(string deliveryId, ReviewableDecision umpireDecision, double openedAt,
            out string error)
        {
            error = null;
            if (State == DecisionReviewWindowState.AwaitingRequest ||
                State == DecisionReviewWindowState.AwaitingEvidence)
                return Reject("The previous delivery review window is still active.", out error);
            if (string.IsNullOrWhiteSpace(deliveryId))
                return Reject("A delivery ID is required.", out error);
            if (!Enum.IsDefined(typeof(ReviewableDecision), umpireDecision))
                return Reject("The umpire decision is invalid.", out error);
            if (!IsValidTime(openedAt))
                return Reject("The review window start time is invalid.", out error);

            activeDeliveryId = deliveryId;
            originalDecision = umpireDecision;
            this.openedAt = openedAt;
            requestedAt = 0d;
            requestingTeamId = null;
            State = DecisionReviewWindowState.AwaitingRequest;
            return true;
        }

        public bool TryRequest(string deliveryId, string teamId, double requestTime, out string error)
        {
            error = null;
            if (State != DecisionReviewWindowState.AwaitingRequest)
                return Reject("No review request can be made in the current window state.", out error);
            if (!MatchesActiveDelivery(deliveryId))
                return Reject("The review request does not match the active delivery.", out error);
            if (!IsValidTime(requestTime) || requestTime < openedAt)
                return Reject("The review request time is invalid.", out error);
            if (requestTime > RequestDeadline)
            {
                State = DecisionReviewWindowState.Expired;
                return Reject("The review request window has expired.", out error);
            }

            try
            {
                if (credits.ReviewsRemaining(teamId) <= 0)
                    return Reject("The requesting team has no review credits remaining.", out error);
            }
            catch (ArgumentException)
            {
                return Reject("The requesting team is not playing in this innings.", out error);
            }

            requestingTeamId = teamId;
            requestedAt = requestTime;
            State = DecisionReviewWindowState.AwaitingEvidence;
            return true;
        }

        public bool TryResolve(string deliveryId, ReviewEvidenceResolution evidence, double resolvedAt,
            out DecisionReviewWindowResolution resolution, out string error)
        {
            resolution = null;
            error = null;
            if (State != DecisionReviewWindowState.AwaitingEvidence)
                return Reject("No review is waiting for evidence.", out error);
            if (!MatchesActiveDelivery(deliveryId))
                return Reject("The review evidence does not match the active delivery.", out error);
            if (!Enum.IsDefined(typeof(ReviewEvidenceResolution), evidence))
                return Reject("The review evidence resolution is invalid.", out error);
            if (!IsValidTime(resolvedAt) || resolvedAt < requestedAt)
                return Reject("The review resolution time is invalid.", out error);

            DecisionReviewResult result = credits.RequestReview(requestingTeamId, originalDecision, evidence);
            resolution = new DecisionReviewWindowResolution
            {
                deliveryId = activeDeliveryId,
                requestingTeamId = requestingTeamId,
                originalDecision = originalDecision,
                review = result
            };
            State = DecisionReviewWindowState.Resolved;
            return true;
        }

        public bool TryExpire(double currentTime)
        {
            if (State != DecisionReviewWindowState.AwaitingRequest || !IsValidTime(currentTime) ||
                currentTime <= RequestDeadline)
                return false;
            State = DecisionReviewWindowState.Expired;
            return true;
        }

        private bool MatchesActiveDelivery(string deliveryId)
        {
            return !string.IsNullOrWhiteSpace(deliveryId) &&
                string.Equals(deliveryId, activeDeliveryId, StringComparison.Ordinal);
        }

        private static bool IsValidTime(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0d;
        }

        private static bool Reject(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}
