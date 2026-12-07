using System;
using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Detects an actual wicket break from configured bail/stump rigid transforms.
    /// Ball impact alone is not sufficient. Assign at least one bail or the stump root,
    /// tune thresholds for the wicket prefab, and set the attacked end in the Inspector.
    /// </summary>
    public sealed class WicketBreakStateSensor : MonoBehaviour
    {
        [SerializeField] private Transform bailA;
        [SerializeField] private Transform bailB;
        [SerializeField] private Transform stumpRoot;
        [SerializeField] private BattingEnd attackedEnd = BattingEnd.Striker;
        [SerializeField, Min(0.01f)] private float bailDisplacementThreshold = 0.12f;
        [SerializeField, Min(0.01f)] private float stumpDisplacementThreshold = 0.18f;
        [SerializeField, Range(1f, 90f)] private float rotationThresholdDegrees = 20f;

        private Vector3 bailAStartPosition;
        private Vector3 bailBStartPosition;
        private Vector3 stumpStartPosition;
        private Quaternion bailAStartRotation;
        private Quaternion bailBStartRotation;
        private Quaternion stumpStartRotation;
        private string responsibleFielderId;
        private bool hasBroken;

        public BattingEnd AttackedEnd => attackedEnd;
        public bool IsConfigured => bailA != null || bailB != null || stumpRoot != null;
        public bool HasBroken => hasBroken;
        public event Action<string, BattingEnd, double> WicketActuallyBroken;

        private void OnEnable() => ResetForNextDelivery();

        /// <summary>Called by the match evidence adapter before each delivery.</summary>
        public void ResetForNextDelivery()
        {
            bailAStartPosition = bailA != null ? bailA.position : Vector3.zero;
            bailBStartPosition = bailB != null ? bailB.position : Vector3.zero;
            stumpStartPosition = stumpRoot != null ? stumpRoot.position : Vector3.zero;
            bailAStartRotation = bailA != null ? bailA.rotation : Quaternion.identity;
            bailBStartRotation = bailB != null ? bailB.rotation : Quaternion.identity;
            stumpStartRotation = stumpRoot != null ? stumpRoot.rotation : Quaternion.identity;
            responsibleFielderId = null;
            hasBroken = false;
        }

        /// <summary>Set by the fielder's confirmed collection/throw animation event.</summary>
        public void SetResponsibleFielder(string fielderId)
        {
            responsibleFielderId = string.IsNullOrWhiteSpace(fielderId) ? null : fielderId;
        }

        private void FixedUpdate()
        {
            if (hasBroken || !IsConfigured || string.IsNullOrWhiteSpace(responsibleFielderId))
                return;

            if (!IsDisplaced(bailA, bailAStartPosition, bailAStartRotation, bailDisplacementThreshold) &&
                !IsDisplaced(bailB, bailBStartPosition, bailBStartRotation, bailDisplacementThreshold) &&
                !IsDisplaced(stumpRoot, stumpStartPosition, stumpStartRotation, stumpDisplacementThreshold))
                return;

            hasBroken = true;
            Action<string, BattingEnd, double> handlers = WicketActuallyBroken;
            if (handlers == null) return;

            double timestamp = Time.timeAsDouble;
            foreach (Action<string, BattingEnd, double> handler in handlers.GetInvocationList())
            {
                try { handler(responsibleFielderId, attackedEnd, timestamp); }
                catch { /* Scene observers cannot alter the physical break state. */ }
            }
        }

        private bool IsDisplaced(Transform part, Vector3 startPosition,
            Quaternion startRotation, float displacementThreshold)
        {
            if (part == null) return false;
            return Vector3.Distance(part.position, startPosition) >= displacementThreshold ||
                Quaternion.Angle(part.rotation, startRotation) >= rotationThresholdDegrees;
        }
    }
}
