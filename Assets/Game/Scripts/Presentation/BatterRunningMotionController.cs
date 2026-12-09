using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Moves the two graybox batter proxies between safe-crease zones while a run attempt
    /// is active. The evidence adapter still decides whether the run is completed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BatterRunningMotionController : MonoBehaviour
    {
        [SerializeField] private FieldingEvidenceSceneAdapter evidenceAdapter;
        [SerializeField] private Collider strikerSafeZone;
        [SerializeField] private Collider nonStrikerSafeZone;
        [SerializeField, Min(0.5f)] private float runningSpeed = 7.5f;
        [SerializeField, Min(0.05f)] private float arrivalRadius = 0.16f;

        private Rigidbody body;
        private bool wasRunning;
        private int activeAttemptSequence = -1;
        private Collider activeTargetZone;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (body != null)
            {
                body.isKinematic = false;
                body.useGravity = false;
                body.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            }
        }

        private void FixedUpdate()
        {
            BatterRunningState runningState = evidenceAdapter != null
                ? evidenceAdapter.RunningState : null;
            if (evidenceAdapter == null || !evidenceAdapter.HasActiveDelivery ||
                runningState == null || runningState.AttemptState != RunningAttemptState.Running)
            {
                wasRunning = false;
                activeAttemptSequence = -1;
                activeTargetZone = null;
                return;
            }

            // Latch the opposite crease at the beginning of each attempt. Use a monotonic
            // attempt token rather than its timestamp: two starts can legitimately occur
            // in the same frame and therefore share the same Time.timeAsDouble value.
            int currentAttemptSequence = runningState.AttemptSequence;
            if (!wasRunning || currentAttemptSequence != activeAttemptSequence)
            {
                Collider currentSafe = FindNearestSafeZone();
                activeTargetZone = currentSafe == strikerSafeZone ? nonStrikerSafeZone : strikerSafeZone;
                activeAttemptSequence = currentAttemptSequence;
                wasRunning = true;
            }
            if (activeTargetZone == null) return;

            Vector3 target = activeTargetZone.bounds.center - new Vector3(0f, 0.08f, 0f);
            target.y = body != null ? body.position.y : transform.position.y;
            Vector3 current = body != null ? body.position : transform.position;
            Vector3 next = Vector3.MoveTowards(current, target, runningSpeed * Time.fixedDeltaTime);
            if (body != null) body.MovePosition(next);
            else transform.position = next;
            if ((next - target).sqrMagnitude <= arrivalRadius * arrivalRadius)
            {
                if (body != null) body.MovePosition(target);
                else transform.position = target;
                Physics.SyncTransforms();
            }
        }

        private Collider FindNearestSafeZone()
        {
            if (strikerSafeZone == null) return nonStrikerSafeZone;
            if (nonStrikerSafeZone == null) return strikerSafeZone;
            float strikerDistance = (transform.position - strikerSafeZone.bounds.center).sqrMagnitude;
            float nonStrikerDistance = (transform.position - nonStrikerSafeZone.bounds.center).sqrMagnitude;
            return strikerDistance <= nonStrikerDistance ? strikerSafeZone : nonStrikerSafeZone;
        }

        private void OnValidate()
        {
            runningSpeed = Mathf.Max(0.5f, runningSpeed);
            arrivalRadius = Mathf.Max(0.05f, arrivalRadius);
        }
    }
}
