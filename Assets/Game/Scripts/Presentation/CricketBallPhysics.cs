using System;
using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>Physics-driven cricket ball prototype. Match engine owns runs, wickets and legal-ball rules.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public sealed class CricketBallPhysics : MonoBehaviour
    {
        [Header("Aerodynamics")]
        [SerializeField, Min(0f)] private float airDrag = 0.015f;
        [SerializeField, Min(0f)] private float lateralSwing = 0f;
        [SerializeField, Min(0f)] private float magnusCoefficient = 0.0008f;
        [SerializeField, Min(0f)] private float maximumMagnusAcceleration = 7f;
        [Header("Ball")]
        [SerializeField, Min(0.01f)] private float radius = 0.036f;
        [SerializeField] private bool resetOnAwake = true;

        private Rigidbody body;
        private Vector3 spinAxis = Vector3.up;
        private float spinStrength;
        private Vector3 swingAxis = Vector3.right;
        private bool launched;

        public event Action<Collision> Bounced;
        public event Action<Vector3> Stopped;

        public Rigidbody Body => body;
        public bool IsLaunched => launched;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.useGravity = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearDamping = airDrag;
            SphereCollider sphere = GetComponent<SphereCollider>();
            sphere.radius = radius;
            if (resetOnAwake) body.linearVelocity = Vector3.zero;
        }

        public void ConfigureAerodynamics(float swingAmount, Vector3 swingDirection, Vector3 spinAxisDirection, float spinAmount)
        {
            lateralSwing = Mathf.Max(0f, swingAmount);
            swingAxis = swingDirection.sqrMagnitude > 0.001f ? swingDirection.normalized : Vector3.right;
            spinAxis = spinAxisDirection.sqrMagnitude > 0.001f ? spinAxisDirection.normalized : Vector3.up;
            spinStrength = Mathf.Max(0f, spinAmount);
        }

        public void Launch(Vector3 initialVelocity, Vector3 angularVelocity)
        {
            if (body == null) body = GetComponent<Rigidbody>();
            body.isKinematic = false;
            body.linearVelocity = initialVelocity;
            body.angularVelocity = angularVelocity;
            launched = true;
        }

        public void ResetBall(Vector3 worldPosition)
        {
            if (body == null) body = GetComponent<Rigidbody>();
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = worldPosition;
            body.rotation = Quaternion.identity;
            body.Sleep();
            launched = false;
        }

        private void FixedUpdate()
        {
            if (!launched || body == null || body.isKinematic) return;
            Vector3 velocity = body.linearVelocity;
            float speed = velocity.magnitude;
            if (speed < 0.05f) return;

            Vector3 direction = velocity / speed;
            if (lateralSwing > 0f)
                body.AddForce(swingAxis * lateralSwing, ForceMode.Acceleration);

            if (spinStrength > 0f && magnusCoefficient > 0f)
            {
                Vector3 magnus = Vector3.Cross(spinAxis, direction) * (magnusCoefficient * spinStrength * speed * speed);
                body.AddForce(Vector3.ClampMagnitude(magnus, maximumMagnusAcceleration), ForceMode.Acceleration);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!launched) return;
            Bounced?.Invoke(collision);
        }

        private void OnCollisionStay(Collision collision)
        {
            if (!launched || body == null) return;
            if (body.linearVelocity.sqrMagnitude < 0.0025f)
            {
                launched = false;
                Stopped?.Invoke(body.position);
            }
        }
    }
}
