using System;
using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>Attach to a wicket collider. Reports ball impact only; dismissal adjudication remains separate.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class WicketImpactDetector : MonoBehaviour
    {
        public event Action<Vector3> BallHitWicket;

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.collider.GetComponentInParent<CricketBallPhysics>() == null) return;
            Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            BallHitWicket?.Invoke(point);
        }
    }
}