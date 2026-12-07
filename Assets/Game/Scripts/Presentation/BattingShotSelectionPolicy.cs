using System;

namespace IPLLegends.Presentation
{
    public struct BattingShotRecommendation
    {
        public BattingShotType ShotType { get; }
        public float Aggression01 { get; }
        public float Risk01 { get; }
        public string Reason { get; }

        public BattingShotRecommendation(BattingShotType shotType, float aggression01, float risk01, string reason)
        {
            ShotType = shotType;
            Aggression01 = aggression01;
            Risk01 = risk01;
            Reason = reason;
        }
    }

    /// <summary>
    /// Deterministic offline batting decision policy. It recommends a shot class only;
    /// delivery physics, user input, contact timing and scoring remain authoritative.
    /// </summary>
    public static class BattingShotSelectionPolicy
    {
        public static bool TryRecommend(
            float requiredRunRate,
            int wicketsInHand,
            float oversRemaining,
            float boundaryOpportunity01,
            float batterPower01,
            float batterTechnique01,
            out BattingShotRecommendation recommendation)
        {
            recommendation = default;
            if (!IsFinite(requiredRunRate) || requiredRunRate < 0f ||
                wicketsInHand < 0 || wicketsInHand > 10 ||
                !IsFinite(oversRemaining) || oversRemaining < 0f ||
                !IsUnit(boundaryOpportunity01) || !IsUnit(batterPower01) ||
                !IsUnit(batterTechnique01))
                return false;

            float chasePressure = Clamp01(requiredRunRate / 18f);
            float wicketRisk = 1f - wicketsInHand / 10f;
            float opportunity = boundaryOpportunity01;
            float aggression = Clamp01(chasePressure * 0.48f +
                opportunity * 0.32f + batterPower01 * 0.20f);
            float risk = Clamp01(0.55f * wicketRisk +
                0.25f * (1f - batterTechnique01) +
                0.20f * (1f - opportunity));

            if (oversRemaining <= 1f && wicketsInHand <= 2)
                risk = Clamp01(risk + 0.15f);

            BattingShotType shot;
            string reason;
            if (risk >= 0.72f || (wicketsInHand <= 1 && aggression < 0.78f))
            {
                shot = BattingShotType.Defensive;
                reason = "Protect the wicket";
            }
            else if (aggression >= 0.68f && opportunity >= 0.55f &&
                     (wicketsInHand >= 4 || oversRemaining <= 2f))
            {
                shot = BattingShotType.Loft;
                reason = "Attack a favourable boundary opportunity";
            }
            else
            {
                shot = BattingShotType.Ground;
                reason = "Prefer controlled ground scoring";
            }

            recommendation = new BattingShotRecommendation(shot, aggression, risk, reason);
            return true;
        }

        private static bool IsUnit(float value) =>
            IsFinite(value) && value >= 0f && value <= 1f;

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);

        private static float Clamp01(float value) =>
            Math.Max(0f, Math.Min(1f, value));
    }
}