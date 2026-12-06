using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>Attach to the cricket ball. Configure the ground layer mask in the Inspector.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class BallGroundContactTracker : MonoBehaviour
    {
        [SerializeField] private LayerMask groundLayers;
        public bool HasTouchedGround { get; private set; }

        private void OnCollisionEnter(Collision collision)
        {
            if (IsGround(collision.collider.gameObject.layer)) HasTouchedGround = true;
        }

        private void OnCollisionStay(Collision collision)
        {
            if (IsGround(collision.collider.gameObject.layer)) HasTouchedGround = true;
        }

        public void ResetGroundContact() => HasTouchedGround = false;

        private bool IsGround(int layer) => (groundLayers.value & (1 << layer)) != 0;
    }
}