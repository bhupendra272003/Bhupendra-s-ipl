using System;
using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Simple fielding-chase prototype. Attach to a fielder root with a Rigidbody
    /// or leave it kinematic and move its transform; match logic owns catches/run-outs.
    /// </summary>
    public sealed class FielderChaseController : MonoBehaviour
    {
        [SerializeField] private Transform ballTarget;
        [SerializeField] private Rigidbody body;
        [SerializeField, Min(0.1f)] private float moveSpeed = 5.5f;
        [SerializeField, Min(0.1f)] private float turnSpeed = 8f;
        [SerializeField, Min(0.1f)] private float stoppingDistance = 0.75f;
        [SerializeField] private bool useRigidbodyMovement = true;

        public event Action<Vector3> ReachedBallArea;
        private bool chasing;
        private bool arrivalRaised;

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody>();
        }

        public void SetTarget(Transform target)
        {
            ballTarget = target;
            chasing = target != null;
            arrivalRaised = false;
        }

        public void SetChasing(bool value)
        {
            chasing = value && ballTarget != null;
            if (!chasing) arrivalRaised = false;
        }

        private void FixedUpdate()
        {
            if (!chasing || ballTarget == null) return;
            Vector3 offset = ballTarget.position - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance <= stoppingDistance)
            {
                if (!arrivalRaised)
                {
                    arrivalRaised = true;
                    ReachedBallArea?.Invoke(ballTarget.position);
                }
                return;
            }

            Vector3 direction = offset / distance;
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            if (useRigidbodyMovement && body != null && !body.isKinematic)
            {
                body.MoveRotation(Quaternion.Slerp(body.rotation, targetRotation, turnSpeed * Time.fixedDeltaTime));
                body.MovePosition(body.position + direction * moveSpeed * Time.fixedDeltaTime);
            }
            else
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Time.fixedDeltaTime);
                transform.position += direction * moveSpeed * Time.fixedDeltaTime;
            }
        }
    }
}
