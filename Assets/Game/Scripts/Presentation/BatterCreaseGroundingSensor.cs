using System.Collections.Generic;
using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Attach to a trigger volume that covers the batter's final approach to one crease.
    /// A smaller safe-zone collider marks the grounded area behind that crease.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class BatterCreaseGroundingSensor : MonoBehaviour
    {
        [SerializeField] private FieldingEvidenceSceneAdapter evidenceAdapter;
        [SerializeField] private Collider safeCreaseZone;
        [SerializeField] private BattingEnd end = BattingEnd.Striker;

        private readonly Dictionary<string, bool> lastReportedByBatter = new Dictionary<string, bool>();
        private string observedDeliveryId;

        public FieldingEvidenceSceneAdapter EvidenceAdapter => evidenceAdapter;
        public BattingEnd End => end;
        public bool HasSafeCreaseZone => safeCreaseZone != null;
        public Collider SafeCreaseZone => safeCreaseZone;

        private void OnEnable()
        {
            Collider trigger = GetComponent<Collider>();
            if (trigger != null) trigger.isTrigger = true;
        }

        private void OnValidate()
        {
            Collider trigger = GetComponent<Collider>();
            if (trigger != null) trigger.isTrigger = true;
        }

        private void Reset()
        {
            Collider trigger = GetComponent<Collider>();
            if (trigger != null) trigger.isTrigger = true;
        }

        private void OnTriggerStay(Collider other)
        {
            BatterGroundingIdentity identity = other != null ? other.GetComponentInParent<BatterGroundingIdentity>() : null;
            if (identity != null) ReportCurrentGroundingState(identity);
        }

        private void OnTriggerExit(Collider other)
        {
            BatterGroundingIdentity identity = other != null ? other.GetComponentInParent<BatterGroundingIdentity>() : null;
            if (identity == null) return;

            // A batter can have separate bat and foot colliders. One part leaving the
            // approach trigger must not mark the batter unsafe while another grounded
            // part is still overlapping the safe crease zone.
            ReportCurrentGroundingState(identity);
        }

        /// <summary>
        /// Reports only state transitions, avoiding per-physics-frame duplicate evidence.
        /// Grounded contact must come from bat/foot collision tracking, never proximity alone.
        /// </summary>
        public bool ReportCurrentGroundingState(BatterGroundingIdentity identity)
        {
            if (identity == null || string.IsNullOrWhiteSpace(identity.BatterId) ||
                evidenceAdapter == null || !evidenceAdapter.HasActiveDelivery)
                return false;

            SyncDelivery();
            bool overlapsSafeZone = OverlapsSafeZone(identity);
            bool groundedBehindCrease = CreaseGroundingPolicy.IsGroundedBehindCrease(
                identity.IsGrounded, overlapsSafeZone);
            return Report(identity, groundedBehindCrease);
        }

        private bool Report(BatterGroundingIdentity identity, bool groundedBehindCrease)
        {
            SyncDelivery();
            if (lastReportedByBatter.TryGetValue(identity.BatterId, out bool prior) &&
                prior == groundedBehindCrease)
                return true;

            if (!evidenceAdapter.ReportCreaseGrounding(identity.BatterId, end, groundedBehindCrease))
                return false;

            lastReportedByBatter[identity.BatterId] = groundedBehindCrease;
            return true;
        }

        private void SyncDelivery()
        {
            string current = evidenceAdapter != null ? evidenceAdapter.ActiveDeliveryId : null;
            if (current == observedDeliveryId) return;
            observedDeliveryId = current;
            lastReportedByBatter.Clear();
        }

        private bool OverlapsSafeZone(BatterGroundingIdentity identity)
        {
            if (safeCreaseZone == null || identity.GroundingParts == null) return false;
            foreach (Collider part in identity.GroundingParts)
            {
                if (part == null || !part.enabled || !part.gameObject.activeInHierarchy) continue;
                if (Physics.ComputePenetration(part, part.transform.position, part.transform.rotation,
                    safeCreaseZone, safeCreaseZone.transform.position, safeCreaseZone.transform.rotation,
                    out _, out _))
                    return true;
            }
            return false;
        }
    }
}