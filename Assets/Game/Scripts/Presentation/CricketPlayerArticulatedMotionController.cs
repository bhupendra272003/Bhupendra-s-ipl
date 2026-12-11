using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Adds lightweight joint pivots to the procedural blockout and poses them from
    /// the existing M128 motion state. Only visual transforms are animated.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CricketPlayerArticulatedMotionController : MonoBehaviour
    {
        [SerializeField] private CricketPlayerMotionController motion;
        [SerializeField] private Transform visualRoot;
        [SerializeField, Min(1f)] private float runSwingAngle = 34f;
        [SerializeField, Min(1f)] private float actionAngle = 58f;

        private Transform[] joints;
        private Quaternion[] neutralRotations;
        private float elapsed;
        private CricketPlayerMotionState lastState;
        private int lastMotionRevision;
        private bool hasLastState;

        public bool IsConfigured
        {
            get
            {
                if (joints == null || joints.Length != 8) return false;
                for (int i = 0; i < joints.Length; i++) if (joints[i] == null) return false;
                return true;
            }
        }

        public void BindVisualRoot(Transform root)
        {
            ResetPose();
            visualRoot = root;
            if (motion == null) motion = GetComponent<CricketPlayerMotionController>();
            if (visualRoot == null) { joints = null; neutralRotations = null; return; }

            // Rebuild only if this visual root has not already been articulated.
            Transform marker = visualRoot.Find("__ArticulatedJoints");
            if (marker == null)
            {
                marker = new GameObject("__ArticulatedJoints").transform;
                marker.SetParent(visualRoot, false);
                BuildLimb("Left Upper Arm", "Left Forearm", marker,
                    new Vector3(-0.23f, 1.43f, 0f), new Vector3(-0.42f, 1.12f, 0.02f), new Vector3(-0.36f, 0.88f, 0.12f));
                BuildLimb("Right Upper Arm", "Right Forearm", marker,
                    new Vector3(0.23f, 1.43f, 0f), new Vector3(0.42f, 1.12f, 0.02f), new Vector3(0.36f, 0.88f, 0.12f));
                BuildLimb("Left Thigh", "Left Shin Pad", marker,
                    new Vector3(-0.12f, 0.88f, 0f), new Vector3(-0.16f, 0.47f, 0f), new Vector3(-0.16f, 0.12f, 0.04f));
                BuildLimb("Right Thigh", "Right Shin Pad", marker,
                    new Vector3(0.12f, 0.88f, 0f), new Vector3(0.16f, 0.47f, 0f), new Vector3(0.16f, 0.12f, 0.04f));

                // Small extremity details must follow their articulated limb rather than
                // remaining behind as detached static objects during a swing or run.
                AttachAccessory("Left Glove", "__Joint_LeftUpperArm/__Joint_LeftForearm", marker);
                AttachAccessory("Right Glove", "__Joint_RightUpperArm/__Joint_RightForearm", marker);
                AttachAccessory("Left Shoe", "__Joint_LeftThigh/__Joint_LeftShinPad", marker);
                AttachAccessory("Right Shoe", "__Joint_RightThigh/__Joint_RightShinPad", marker);
            }

            joints = new Transform[8];
            string[] names = { "__Joint_LeftUpperArm", "__Joint_LeftUpperArm/__Joint_LeftForearm", "__Joint_RightUpperArm", "__Joint_RightUpperArm/__Joint_RightForearm",
                "__Joint_LeftThigh", "__Joint_LeftThigh/__Joint_LeftShinPad", "__Joint_RightThigh", "__Joint_RightThigh/__Joint_RightShinPad" };
            for (int i = 0; i < names.Length; i++) joints[i] = marker.Find(names[i]);
            neutralRotations = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++)
                neutralRotations[i] = joints[i] != null ? joints[i].localRotation : Quaternion.identity;
            elapsed = 0f;
            hasLastState = false;
        }

        private void BuildLimb(string upperName, string lowerName, Transform marker,
            Vector3 start, Vector3 elbow, Vector3 end)
        {
            Transform upperMesh = visualRoot.Find(upperName);
            Transform lowerMesh = visualRoot.Find(lowerName);
            if (upperMesh == null || lowerMesh == null) return;

            Transform upperJoint = CreateJoint("__Joint_" + upperName.Replace(" ", ""), marker, start);
            AttachSegment(upperMesh, upperJoint, elbow - start);
            Transform lowerJoint = CreateJoint("__Joint_" + lowerName.Replace(" ", ""), upperJoint, elbow - start);
            AttachSegment(lowerMesh, lowerJoint, end - elbow);
        }

        private void AttachAccessory(string accessoryName, string jointName, Transform marker)
        {
            Transform accessory = visualRoot.Find(accessoryName);
            Transform joint = marker.Find(jointName);
            if (accessory == null || joint == null) return;
            accessory.SetParent(joint, true);
        }

        private Transform CreateJoint(string label, Transform parent, Vector3 localPosition)
        {
            Transform joint = new GameObject(label).transform;
            joint.SetParent(parent, false);
            joint.localPosition = localPosition;
            joint.localRotation = Quaternion.identity;
            joint.localScale = Vector3.one;
            return joint;
        }

        private static void AttachSegment(Transform segment, Transform joint, Vector3 direction)
        {
            Vector3 originalScale = segment.localScale;
            segment.SetParent(joint, false);
            segment.localPosition = direction * 0.5f;
            segment.localRotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
            segment.localScale = originalScale;
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (!IsConfigured || motion == null) return;
            if (!hasLastState || lastState != motion.CurrentState || lastMotionRevision != motion.StateRevision)
            {
                lastState = motion.CurrentState;
                lastMotionRevision = motion.StateRevision;
                hasLastState = true;
                elapsed = 0f;
            }
            elapsed += Mathf.Clamp(deltaTime, 0f, 0.1f);
            float wave = Mathf.Sin(elapsed * 8f);
            float leftArm = 0f, rightArm = 0f, leftLeg = 0f, rightLeg = 0f;
            float leftElbow = 0f, rightElbow = 0f;

            switch (motion.CurrentState)
            {
                case CricketPlayerMotionState.Run:
                    leftArm = wave * runSwingAngle;
                    rightArm = -wave * runSwingAngle;
                    leftLeg = -wave * runSwingAngle;
                    rightLeg = wave * runSwingAngle;
                    leftElbow = 24f; rightElbow = 24f;
                    break;
                case CricketPlayerMotionState.Fielding:
                    leftArm = -24f; rightArm = -24f;
                    leftLeg = 12f; rightLeg = 12f;
                    leftElbow = 35f; rightElbow = 35f;
                    break;
                case CricketPlayerMotionState.BattingPreparation:
                    leftArm = -22f; rightArm = -38f;
                    leftElbow = 45f; rightElbow = 62f;
                    break;
                case CricketPlayerMotionState.BattingSwing:
                    float swing = GetActionEnvelope();
                    leftArm = -actionAngle * swing;
                    rightArm = actionAngle * swing;
                    leftElbow = 35f * swing; rightElbow = 18f * swing;
                    break;
                case CricketPlayerMotionState.BowlingDelivery:
                    float delivery = GetActionEnvelope();
                    leftArm = -actionAngle * 0.45f * delivery;
                    rightArm = -actionAngle * delivery;
                    leftElbow = 20f * delivery; rightElbow = 12f * delivery;
                    leftLeg = -18f * delivery; rightLeg = 24f * delivery;
                    break;
            }

            SetJoint(0, new Vector3(0f, 0f, leftArm));
            SetJoint(1, new Vector3(leftElbow, 0f, 0f));
            SetJoint(2, new Vector3(0f, 0f, rightArm));
            SetJoint(3, new Vector3(rightElbow, 0f, 0f));
            SetJoint(4, new Vector3(leftLeg, 0f, 0f));
            SetJoint(5, new Vector3(0f, 0f, 0f));
            SetJoint(6, new Vector3(rightLeg, 0f, 0f));
            SetJoint(7, new Vector3(0f, 0f, 0f));
        }

        private float GetActionEnvelope()
        {
            float duration = motion != null ? Mathf.Max(0.1f, motion.ActionDuration) : 0.42f;
            return Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI);
        }

        private void SetJoint(int index, Vector3 euler)
        {
            if (joints[index] != null)
                joints[index].localRotation = neutralRotations[index] * Quaternion.Euler(euler);
        }

        public void ResetPose()
        {
            if (joints == null || neutralRotations == null) return;
            for (int i = 0; i < joints.Length; i++)
                if (joints[i] != null) joints[i].localRotation = neutralRotations[i];
            elapsed = 0f;
        }

        private void OnDisable() { ResetPose(); }
        private void OnDestroy() { ResetPose(); }
    }
}