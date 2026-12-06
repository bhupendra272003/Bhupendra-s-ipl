using UnityEngine;
namespace IPLLegends.Presentation
{
    /// <summary>Lightweight follow-camera fallback; replace with Cinemachine shot states later.</summary>
    public sealed class MatchCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 positionOffset = new Vector3(0f, 8f, -13f);
        [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 1.4f, 0f);
        [SerializeField, Min(0.01f)] private float smoothTime = 0.18f;
        [SerializeField] private bool followRotation;
        private Vector3 velocity;
        public void SetTarget(Transform newTarget) { target = newTarget; velocity = Vector3.zero; }
        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 desired = target.position + (followRotation ? target.rotation * positionOffset : positionOffset);
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
            Vector3 direction = target.position + lookAtOffset - transform.position;
            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotation, 1f - Mathf.Exp(-12f * Time.deltaTime));
            }
        }
    }
}
