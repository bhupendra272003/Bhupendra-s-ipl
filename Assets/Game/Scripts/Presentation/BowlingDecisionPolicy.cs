using System;

namespace IPLLegends.Presentation
{
    public enum BowlingPlanType { Fast, Swing, Seam, OffSpin, LegSpin }
    public enum BowlingLengthPlan { Yorker, Full, Good, Short }
    public enum BowlingLinePlan { OffStump, MiddleStump, LegStump, Body }

    public struct BowlingRecommendation
    {
        public BowlingPlanType Delivery { get; }
        public BowlingLengthPlan Length { get; }
        public BowlingLinePlan Line { get; }
        public float Power01 { get; }
        public float Risk01 { get; }
        public string Reason { get; }

        public BowlingRecommendation(BowlingPlanType delivery, BowlingLengthPlan length,
            BowlingLinePlan line, float power01, float risk01, string reason)
        {
            Delivery = delivery;
            Length = length;
            Line = line;
            Power01 = power01;
            Risk01 = risk01;
            Reason = reason;
        }
    }

    /// <summary>
    /// Deterministic offline bowling decision policy. It recommends a delivery plan;
    /// the existing launch controller, legality sensors and match adjudicator remain authoritative.
    /// </summary>
    public static class BowlingDecisionPolicy
    {
        public static bool TryRecommend(float batterAggression01, float batterFootwork01,
            float batterSpinWeakness01, float batterPaceWeakness01, float pitchGrip01,
            float requiredRunRate, int legalBallsRemaining, int wicketsInHand,
            int bowlerOversUsed, int bowlerOverLimit, out BowlingRecommendation recommendation)
        {
            recommendation = default;
            if (!IsUnit(batterAggression01) || !IsUnit(batterFootwork01) ||
                !IsUnit(batterSpinWeakness01) || !IsUnit(batterPaceWeakness01) ||
                !IsUnit(pitchGrip01) || !IsFinite(requiredRunRate) || requiredRunRate < 0f ||
                legalBallsRemaining < 0 || wicketsInHand < 0 || wicketsInHand > 10 ||
                bowlerOversUsed < 0 || bowlerOverLimit < 1 || bowlerOversUsed >= bowlerOverLimit)
                return false;

            bool pressure = requiredRunRate >= 10f || legalBallsRemaining <= 12;
            bool spinFavoured = pitchGrip01 >= 0.62f && batterSpinWeakness01 >= batterPaceWeakness01;
            BowlingPlanType delivery = spinFavoured
                ? (batterFootwork01 < 0.45f ? BowlingPlanType.LegSpin : BowlingPlanType.OffSpin)
                : (batterPaceWeakness01 >= 0.58f ? BowlingPlanType.Swing : BowlingPlanType.Fast);

            BowlingLengthPlan length;
            BowlingLinePlan line;
            if (batterAggression01 >= 0.72f && batterFootwork01 < 0.55f)
            {
                length = BowlingLengthPlan.Short;
                line = BowlingLinePlan.Body;
            }
            else if (pressure && wicketsInHand <= 3)
            {
                length = BowlingLengthPlan.Yorker;
                line = BowlingLinePlan.OffStump;
            }
            else if (batterFootwork01 >= 0.72f && spinFavoured)
            {
                length = BowlingLengthPlan.Full;
                line = BowlingLinePlan.MiddleStump;
            }
            else
            {
                length = BowlingLengthPlan.Good;
                line = BowlingLinePlan.OffStump;
            }

            float aggression = Clamp01((requiredRunRate / 16f) * 0.45f +
                batterAggression01 * 0.25f + (wicketsInHand <= 3 ? 0.2f : 0.05f));
            float risk = Clamp01(0.2f + aggression * 0.35f +
                (length == BowlingLengthPlan.Yorker ? 0.2f : 0f) +
                (delivery == BowlingPlanType.Swing ? 0.1f : 0f));
            float power = Clamp01(0.68f + aggression * 0.22f);
            string reason = spinFavoured ? "Exploit spin weakness and pitch grip" :
                pressure ? "Attack the stumps under chase pressure" :
                "Build pressure with a controlled stock delivery";

            recommendation = new BowlingRecommendation(delivery, length, line, power, risk, reason);
            return true;
        }

        private static bool IsUnit(float value) => IsFinite(value) && value >= 0f && value <= 1f;
        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));
    }
}