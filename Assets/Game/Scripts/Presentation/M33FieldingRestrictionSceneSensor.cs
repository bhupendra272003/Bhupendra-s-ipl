using System;
using System.Collections.Generic;
using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Evaluates the fielding-circle count at the instant a delivery is released.
    /// The match/rules controller supplies the active phase and its configured outside-circle
    /// allowance; this sensor only measures calibrated fielder transforms and never selects rules.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class M33FieldingRestrictionSceneSensor : MonoBehaviour
    {
        [Header("Calibrated fielding layout")]
        [SerializeField] private Transform circleCenter;
        [SerializeField, Min(0.01f)] private float innerCircleRadius = 27.43f;
        [SerializeField] private Transform[] fielderPositions = new Transform[0];
        [SerializeField, Min(1)] private int requiredFielderCount = 11;
        [SerializeField] private M33CompetitionRuleObservationRelay observationRelay;

        private readonly HashSet<string> evaluatedDeliveries = new HashSet<string>();

        public int ConfiguredFielderCount => fielderPositions == null ? 0 : fielderPositions.Length;
        public bool IsConfigured => circleCenter != null && innerCircleRadius > 0f &&
            requiredFielderCount > 0 && fielderPositions != null &&
            fielderPositions.Length == requiredFielderCount && observationRelay != null;

        /// <summary>
        /// Counts fielders outside the calibrated inner circle. A fielder exactly on the
        /// boundary is treated as inside. Missing or duplicate transforms make the sample invalid.
        /// </summary>
        public bool TryCountFieldersOutsideCircle(out int outsideCount)
        {
            outsideCount = 0;
            if (circleCenter == null || innerCircleRadius <= 0f || requiredFielderCount <= 0 ||
                fielderPositions == null || fielderPositions.Length != requiredFielderCount)
                return false;

            var unique = new HashSet<Transform>();
            for (int i = 0; i < fielderPositions.Length; i++)
            {
                Transform fielder = fielderPositions[i];
                if (fielder == null || !unique.Add(fielder))
                    return false;

                Vector3 offset = Vector3.ProjectOnPlane(fielder.position - circleCenter.position,
                    circleCenter.up);
                if (offset.sqrMagnitude > innerCircleRadius * innerCircleRadius)
                    outsideCount++;
            }

            return true;
        }

        /// <summary>
        /// Call at the delivery-release instant, not after fielders have begun reacting.
        /// maxOutsideCircle must come from the active competition phase/rules profile.
        /// The method reports exactly one result for a delivery and refuses incomplete layouts.
        /// </summary>
        public bool EvaluateAtDeliveryRelease(string deliveryId, string phaseId, int maxOutsideCircle)
        {
            if (!IsConfigured || string.IsNullOrWhiteSpace(deliveryId) ||
                string.IsNullOrWhiteSpace(phaseId) || maxOutsideCircle < 0 ||
                evaluatedDeliveries.Contains(deliveryId))
                return false;

            int outsideCount;
            if (!TryCountFieldersOutsideCircle(out outsideCount))
                return false;

            bool breached = outsideCount > maxOutsideCircle;
            if (!observationRelay.ReportFieldingRestriction(breached))
                return false;

            evaluatedDeliveries.Add(deliveryId);
            LastEvaluatedDeliveryId = deliveryId;
            LastEvaluatedPhaseId = phaseId;
            LastOutsideCircleCount = outsideCount;
            LastAllowedOutsideCircle = maxOutsideCircle;
            LastRestrictionBreached = breached;
            return true;
        }

        public string LastEvaluatedDeliveryId { get; private set; }
        public string LastEvaluatedPhaseId { get; private set; }
        public int LastOutsideCircleCount { get; private set; }
        public int LastAllowedOutsideCircle { get; private set; }
        public bool LastRestrictionBreached { get; private set; }

        /// <summary>Clear per-match duplicate protection when a new match is loaded.</summary>
        public void ResetForNewMatch()
        {
            evaluatedDeliveries.Clear();
            LastEvaluatedDeliveryId = null;
            LastEvaluatedPhaseId = null;
            LastOutsideCircleCount = 0;
            LastAllowedOutsideCircle = 0;
            LastRestrictionBreached = false;
        }
    }
}
