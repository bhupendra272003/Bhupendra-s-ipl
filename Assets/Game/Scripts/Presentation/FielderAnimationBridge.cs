using System.Collections.Generic;
using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Optional Animator adapter for fielders. Missing Animator components or parameters are
    /// ignored, so graybox rigs and incomplete animation controllers remain safe.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FielderAnimationBridge : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private string moveSpeedParameter = "MoveSpeed";
        [SerializeField] private string chasingParameter = "IsChasing";
        [SerializeField] private string possessionParameter = "HasBall";
        [SerializeField] private string sprintBurstTrigger = "SprintBurst";
        [SerializeField] private string diveTrigger = "Dive";
        [SerializeField] private string collectTrigger = "Collect";
        [SerializeField] private string throwTrigger = "Throw";
        [SerializeField] private string recoverTrigger = "Recover";

        private readonly Dictionary<int, AnimatorControllerParameterType> parameterTypes =
            new Dictionary<int, AnimatorControllerParameterType>();

        public bool HasAnimator => animator != null;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            RefreshParameterCache();
        }

        public void Bind(Animator target)
        {
            animator = target;
            RefreshParameterCache();
        }

        public void SetMovement(float speed, bool isChasing)
        {
            SetFloat(moveSpeedParameter, Mathf.Max(0f, speed));
            SetBool(chasingParameter, isChasing);
        }

        public void SetPossession(bool hasBall) => SetBool(possessionParameter, hasBall);
        public void PlaySprintBurst() => SetTrigger(sprintBurstTrigger);
        public void PlayDive() => SetTrigger(diveTrigger);
        public void PlayCollection() => SetTrigger(collectTrigger);
        public void PlayThrow() => SetTrigger(throwTrigger);
        public void PlayRecover() => SetTrigger(recoverTrigger);

        private void RefreshParameterCache()
        {
            parameterTypes.Clear();
            if (animator == null || animator.runtimeAnimatorController == null) return;
            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
                parameterTypes[parameters[i].nameHash] = parameters[i].type;
        }

        private void SetFloat(string parameter, float value)
        {
            if (TryGetParameter(parameter, AnimatorControllerParameterType.Float))
                animator.SetFloat(Animator.StringToHash(parameter), value);
        }

        private void SetBool(string parameter, bool value)
        {
            if (TryGetParameter(parameter, AnimatorControllerParameterType.Bool))
                animator.SetBool(Animator.StringToHash(parameter), value);
        }

        private void SetTrigger(string parameter)
        {
            if (TryGetParameter(parameter, AnimatorControllerParameterType.Trigger))
                animator.SetTrigger(Animator.StringToHash(parameter));
        }

        private bool TryGetParameter(string parameter, AnimatorControllerParameterType expected)
        {
            if (animator == null || animator.runtimeAnimatorController == null ||
                string.IsNullOrWhiteSpace(parameter)) return false;
            int hash = Animator.StringToHash(parameter);
            if (!parameterTypes.TryGetValue(hash, out AnimatorControllerParameterType actual))
            {
                RefreshParameterCache();
                if (!parameterTypes.TryGetValue(hash, out actual)) return false;
            }
            return actual == expected;
        }
    }
}