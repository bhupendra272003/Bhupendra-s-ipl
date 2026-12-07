using System;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Converts the existing batting and bowling recommendation policies into the same
    /// command objects consumed by the touch-input pipeline. This is a deterministic,
    /// offline decision adapter; a scene-level CPU director must decide when to submit
    /// the returned commands. It never changes score, wickets, innings or physics.
    /// </summary>
    public static class OfflineOpponentDecisionService
    {
        public static bool TryCreateBattingCommand(
            float requiredRunRate,
            int wicketsInHand,
            float oversRemaining,
            float boundaryOpportunity01,
            float batterPower01,
            float batterTechnique01,
            ShotDirection preferredDirection,
            float commandTime,
            out BattingShotCommand command,
            out BattingShotRecommendation recommendation)
        {
            command = null;
            recommendation = default;
            if (!IsFinite(commandTime) ||
                !Enum.IsDefined(typeof(ShotDirection), preferredDirection))
                return false;

            if (!BattingShotSelectionPolicy.TryRecommend(
                requiredRunRate, wicketsInHand, oversRemaining,
                boundaryOpportunity01, batterPower01, batterTechnique01,
                out recommendation))
                return false;

            command = new BattingShotCommand(
                recommendation.ShotType, preferredDirection, commandTime);
            return true;
        }

        public static bool TryCreateBowlingCommand(
            float batterAggression01,
            float batterFootwork01,
            float batterSpinWeakness01,
            float batterPaceWeakness01,
            float pitchGrip01,
            float requiredRunRate,
            int legalBallsRemaining,
            int wicketsInHand,
            int bowlerOversUsed,
            int bowlerOverLimit,
            float commandTime,
            out BowlingDeliveryCommand command,
            out BowlingRecommendation recommendation)
        {
            command = null;
            recommendation = default;
            if (!IsFinite(commandTime)) return false;

            if (!BowlingDecisionPolicy.TryRecommend(
                batterAggression01, batterFootwork01,
                batterSpinWeakness01, batterPaceWeakness01, pitchGrip01,
                requiredRunRate, legalBallsRemaining, wicketsInHand,
                bowlerOversUsed, bowlerOverLimit, out recommendation))
                return false;

            command = new BowlingDeliveryCommand(
                ToDeliveryType(recommendation.Delivery),
                ToLine01(recommendation.Line),
                ToLength01(recommendation.Length),
                recommendation.Power01,
                commandTime);
            return true;
        }

        private static BowlingDeliveryType ToDeliveryType(BowlingPlanType plan)
        {
            switch (plan)
            {
                case BowlingPlanType.Swing: return BowlingDeliveryType.Swing;
                case BowlingPlanType.Seam: return BowlingDeliveryType.Seam;
                case BowlingPlanType.OffSpin: return BowlingDeliveryType.OffSpin;
                case BowlingPlanType.LegSpin: return BowlingDeliveryType.LegSpin;
                default: return BowlingDeliveryType.Fast;
            }
        }

        // The launcher interpolates from the yorker marker (0) to the short marker (1).
        private static float ToLength01(BowlingLengthPlan plan)
        {
            switch (plan)
            {
                case BowlingLengthPlan.Yorker: return 0.05f;
                case BowlingLengthPlan.Full: return 0.25f;
                case BowlingLengthPlan.Short: return 0.90f;
                default: return 0.50f;
            }
        }

        // The pitch target pad uses -1 for left, 0 for centre and +1 for right.
        private static float ToLine01(BowlingLinePlan plan)
        {
            switch (plan)
            {
                case BowlingLinePlan.MiddleStump: return 0f;
                case BowlingLinePlan.LegStump: return 0.30f;
                case BowlingLinePlan.Body: return 0.55f;
                default: return -0.30f;
            }
        }

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}