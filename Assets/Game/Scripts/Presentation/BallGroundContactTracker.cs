using System;
using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>Attach to the cricket ball. Configure the ground layer mask in the Inspector.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class BallGroundContactTracker : MonoBehaviour
    {
        [SerializeField] private LayerMask groundLayers;
        public bool HasTouchedGround { get; private set; }
        public event Action<double> GroundContactRecorded;

        private void OnCollisionEnter(Collision collision) => RecordIfGround(collision);
        private void OnCollisionStay(Collision collision) => RecordIfGround(collision);

        public void ResetGroundContact() => HasTouchedGround = false;

        private void RecordIfGround(Collision collision)
        {
            if (!IsGround(collision.collider.gameObject.layer) || HasTouchedGround) return;
            HasTouchedGround = true;
            GroundContactRecorded?.Invoke(Time.timeAsDouble);
        }

        private bool IsGround(int layer) => (groundLayers.value & (1 << layer)) != 0;
    }
}
