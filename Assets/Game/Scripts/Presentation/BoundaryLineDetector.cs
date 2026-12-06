using System;
using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>Place a trigger volume just beyond the boundary rope, spanning the playable boundary edge.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class BoundaryLineDetector : MonoBehaviour
    {
        [SerializeField] private bool disableAfterFirstCrossing = true;
        private bool crossed;

        public event Action<BoundaryCrossing> BoundaryCrossed;

        private void Reset()
        {
            Collider trigger = GetComponent<Collider>();
            trigger.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (crossed) return;
            BallGroundContactTracker tracker = other.GetComponentInParent<BallGroundContactTracker>();
            if (tracker == null) return;

            crossed = true;
            BoundaryCrossed?.Invoke(new BoundaryCrossing(tracker.HasTouchedGround));
            if (disableAfterFirstCrossing) enabled = false;
        }

        public void ResetForNextDelivery()
        {
            crossed = false;
            enabled = true;
        }
    }
}