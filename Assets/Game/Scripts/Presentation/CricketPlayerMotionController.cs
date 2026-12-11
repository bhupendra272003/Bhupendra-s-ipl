using UnityEngine;

namespace IPLLegends.Presentation
{
    public enum CricketPlayerMotionState
    {
        Idle,
        Run,
        Fielding,
        BattingPreparation,
        BattingSwing,
        BowlingDelivery
    }

    /// <summary>
    /// Lightweight, presentation-only motion for the procedural player blockout.
    /// It animates the visual root only; it never changes gameplay transforms or rules.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CricketPlayerMotionController : MonoBehaviour
    {
        private const string VisualRootName = "__PlayerBlockoutVisual";

        [SerializeField] private Transform visualRoot;
        [SerializeField, Min(0.1f)] private float runFrequency = 8f;
        [SerializeField, Min(0.1f)] private float actionDuration = 0.42f;
        [SerializeField, Min(0f)] private float bobHeight = 0.045f;
        [SerializeField, Min(0f)] private float leanAngle = 9f;

        private Vector3 baseLocalPosition;
        private Quaternion baseLocalRotation = Quaternion.identity;
        private float elapsed;
        private bool hasBaseline;

        public CricketPlayerMotionState CurrentState { get; private set; } = CricketPlayerMotionState.Idle;
        public bool HasVisualRoot => visualRoot != null;
        public int StateRevision { get; private set; }
        public float ActionDuration => actionDuration;

        private void Awake()
        {
            if (visualRoot == null)
            {
                Transform found = transform.Find(VisualRootName);
                if (found != null) BindVisualRoot(found);
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Bind or replace the generated visual root and capture its neutral pose.</summary>
        public void BindVisualRoot(Transform target)
        {
            RestoreBaseline();
            visualRoot = target;
            hasBaseline = visualRoot != null;
            if (hasBaseline)
            {
                baseLocalPosition = visualRoot.localPosition;
                baseLocalRotation = visualRoot.localRotation;
            }
        }

        /// <summary>Enter a motion state. Repeating the current state is intentionally idempotent.</summary>
        public void SetState(CricketPlayerMotionState next)
        {
            if (!System.Enum.IsDefined(typeof(CricketPlayerMotionState), next))
                next = CricketPlayerMotionState.Idle;
            if (CurrentState == next) return;
            CurrentState = next;
            StateRevision++;
            elapsed = 0f;
            if (CurrentState == CricketPlayerMotionState.Idle) RestoreBaseline();
        }

        /// <summary>Restart the current motion, including a repeated swing or delivery.</summary>
        public void RestartState(CricketPlayerMotionState state)
        {
            CurrentState = System.Enum.IsDefined(typeof(CricketPlayerMotionState), state)
                ? state : CricketPlayerMotionState.Idle;
            StateRevision++;
            elapsed = 0f;
            if (CurrentState == CricketPlayerMotionState.Idle) RestoreBaseline();
        }

        /// <summary>Deterministic update entry point, also used by regression tests.</summary>
        public void Tick(float deltaTime)
        {
            if (visualRoot == null || !hasBaseline)
            {
                Transform found = transform.Find(VisualRootName);
                if (found != null) BindVisualRoot(found);
            }
            if (!hasBaseline || visualRoot == null) return;
            elapsed += Mathf.Clamp(deltaTime, 0f, 0.1f);

            float bob = 0f;
            float pitch = 0f;
            float yaw = 0f;
            float roll = 0f;
            bool oneShot = false;

            switch (CurrentState)
            {
                case CricketPlayerMotionState.Run:
                    bob = Mathf.Abs(Mathf.Sin(elapsed * runFrequency)) * bobHeight;
                    pitch = -leanAngle;
                    roll = Mathf.Sin(elapsed * runFrequency * 0.5f) * 2f;
                    break;
                case CricketPlayerMotionState.Fielding:
                    bob = -bobHeight * 0.45f;
                    pitch = 17f;
                    break;
                case CricketPlayerMotionState.BattingPreparation:
                    pitch = -5f;
                    yaw = -7f;
                    break;
                case CricketPlayerMotionState.BattingSwing:
                    oneShot = true;
                    {
                        float phase = Mathf.Clamp01(elapsed / actionDuration);
                        float envelope = Mathf.Sin(phase * Mathf.PI);
                        yaw = 48f * envelope;
                        pitch = -14f * envelope;
                        roll = -5f * envelope;
                    }
                    break;
                case CricketPlayerMotionState.BowlingDelivery:
                    oneShot = true;
                    {
                        float phase = Mathf.Clamp01(elapsed / actionDuration);
                        float envelope = Mathf.Sin(phase * Mathf.PI);
                        pitch = -32f * envelope;
                        yaw = 12f * envelope;
                        roll = 9f * envelope;
                        bob = bobHeight * envelope;
                    }
                    break;
            }

            visualRoot.localPosition = baseLocalPosition + Vector3.up * bob;
            visualRoot.localRotation = baseLocalRotation * Quaternion.Euler(pitch, yaw, roll);

            if (oneShot && elapsed >= actionDuration)
                SetState(CricketPlayerMotionState.Idle);
        }

        public void ResetMotion()
        {
            CurrentState = CricketPlayerMotionState.Idle;
            StateRevision++;
            elapsed = 0f;
            RestoreBaseline();
        }

        private void RestoreBaseline()
        {
            if (!hasBaseline || visualRoot == null) return;
            visualRoot.localPosition = baseLocalPosition;
            visualRoot.localRotation = baseLocalRotation;
        }

        private void OnValidate()
        {
            runFrequency = Mathf.Max(0.1f, runFrequency);
            actionDuration = Mathf.Max(0.1f, actionDuration);
            bobHeight = Mathf.Max(0f, bobHeight);
            leanAngle = Mathf.Max(0f, leanAngle);
        }

        private void OnDisable()
        {
            RestoreBaseline();
        }
    }
}