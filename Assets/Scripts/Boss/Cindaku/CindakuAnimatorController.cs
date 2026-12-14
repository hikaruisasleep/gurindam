using System.Collections.Generic;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Drives Cindaku's Animator parameters from boss state transitions, attack triggers,
    /// and horizontal root displacement without relying on root motion.
    /// </summary>
    public class CindakuAnimatorController : MonoBehaviour
    {
        public const string MoveSpeedParam = "MoveSpeed";
        public const string IsStaggeredParam = "IsStaggered";
        public const string IsDeadParam = "IsDead";
        public const string AttackSwipeParam = "AttackSwipe";
        public const string AttackPunchParam = "AttackPunch";
        public const string AttackJumpParam = "AttackJump";
        public const string RoarParam = "Roar";
        public const string DieParam = "Die";

        public static readonly int MoveSpeedHash = Animator.StringToHash(MoveSpeedParam);
        public static readonly int IsStaggeredHash = Animator.StringToHash(IsStaggeredParam);
        public static readonly int IsDeadHash = Animator.StringToHash(IsDeadParam);
        public static readonly int AttackSwipeHash = Animator.StringToHash(AttackSwipeParam);
        public static readonly int AttackPunchHash = Animator.StringToHash(AttackPunchParam);
        public static readonly int AttackJumpHash = Animator.StringToHash(AttackJumpParam);
        public static readonly int RoarHash = Animator.StringToHash(RoarParam);
        public static readonly int DieHash = Animator.StringToHash(DieParam);

        [Header("Animation")]
        [SerializeField] private Animator animator;
        [SerializeField] private float locomotionDampTime = 0.1f;
        [SerializeField] private float walkSpeedThreshold = 0.25f;
        [SerializeField] private float runSpeedThreshold = 4.5f;

        private readonly HashSet<int> parameterHashes = new HashSet<int>();
        private Vector3 lastPosition;
        private bool hasLastPosition;

        public Animator Animator => animator;
        public float CurrentMoveSpeed { get; private set; }
        public bool IsStaggered { get; private set; }
        public bool IsDead { get; private set; }
        public int LastTriggerHash { get; private set; }

        /// <summary>
        /// Resolves the Animator, disables root motion, caches valid parameter hashes,
        /// and resets tracked locomotion/combat state.
        /// </summary>
        public void Initialize(Transform trackedRoot)
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>(true);
            }

            parameterHashes.Clear();
            if (animator != null)
            {
                animator.applyRootMotion = false;
                if (animator.runtimeAnimatorController != null && animator.isInitialized)
                {
                    AnimatorControllerParameter[] parameters = animator.parameters;
                    for (int i = 0; i < parameters.Length; i++)
                    {
                        parameterHashes.Add(parameters[i].nameHash);
                    }
                }
            }

            lastPosition = trackedRoot != null ? trackedRoot.position : transform.position;
            hasLastPosition = true;

            CurrentMoveSpeed = 0f;
            IsStaggered = false;
            IsDead = false;
            LastTriggerHash = 0;

            SetFloat(MoveSpeedHash, 0f);
            SetBool(IsStaggeredHash, false);
            SetBool(IsDeadHash, false);
        }

        /// <summary>
        /// Updates the normalized locomotion speed parameter from horizontal root displacement.
        /// </summary>
        public void Tick(float dt, Transform trackedRoot)
        {
            if (dt <= 0f || trackedRoot == null)
            {
                return;
            }

            Vector3 currentPosition = trackedRoot.position;
            float speed = 0f;
            if (hasLastPosition)
            {
                float dx = currentPosition.x - lastPosition.x;
                float dz = currentPosition.z - lastPosition.z;
                speed = Mathf.Sqrt(dx * dx + dz * dz) / dt;
            }

            lastPosition = currentPosition;
            hasLastPosition = true;

            float targetNormalized = 0f;
            if (!IsDead && speed >= walkSpeedThreshold)
            {
                if (speed >= runSpeedThreshold)
                {
                    targetNormalized = 1f;
                }
                else if (runSpeedThreshold > walkSpeedThreshold)
                {
                    targetNormalized = Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(walkSpeedThreshold, runSpeedThreshold, speed));
                }
                else
                {
                    targetNormalized = 0.5f;
                }
            }

            float maxDelta = dt / Mathf.Max(0.01f, locomotionDampTime);
            CurrentMoveSpeed = Mathf.MoveTowards(CurrentMoveSpeed, targetNormalized, maxDelta);
            SetFloat(MoveSpeedHash, CurrentMoveSpeed);
        }

        /// <summary>
        /// Synchronizes Animator bools and transition triggers when CindakuState changes.
        /// </summary>
        public void OnStateChanged(CindakuState newState)
        {
            IsStaggered = newState == CindakuState.Staggered;
            SetBool(IsStaggeredHash, IsStaggered);

            IsDead = newState == CindakuState.Dead;
            SetBool(IsDeadHash, IsDead);

            if (newState == CindakuState.PhaseTransition)
            {
                SetTrigger(RoarHash);
            }
            else if (newState == CindakuState.Dead)
            {
                SetTrigger(DieHash);
            }
        }

        /// <summary>
        /// Fires the animation trigger mapped to the started Cindaku attack.
        /// </summary>
        public void OnAttackStarted(string attackName)
        {
            if (IsDead)
            {
                return;
            }

            int triggerHash = attackName switch
            {
                "SilekHarimau" or "TalismanFan" => AttackSwipeHash,
                "AncestralThrust" or "DualityCombo" => AttackPunchHash,
                "MistStalk" or "FinalStandoff" => AttackJumpHash,
                "PhantomPack" => RoarHash,
                _ => AttackPunchHash
            };

            SetTrigger(triggerHash);
        }

        /// <summary>
        /// Triggers a roar animation for wake-up warnings and Final Standoff entry knockback.
        /// </summary>
        public void TriggerWakeUpRoar()
        {
            if (IsDead)
            {
                return;
            }

            SetTrigger(RoarHash);
        }

        private bool CanWriteParameter(int hash)
        {
            return animator != null
                && animator.runtimeAnimatorController != null
                && animator.isInitialized
                && parameterHashes.Contains(hash);
        }

        private void SetFloat(int hash, float value)
        {
            if (CanWriteParameter(hash))
            {
                animator.SetFloat(hash, value);
            }
        }

        private void SetBool(int hash, bool value)
        {
            if (CanWriteParameter(hash))
            {
                animator.SetBool(hash, value);
            }
        }

        private void SetTrigger(int hash)
        {
            LastTriggerHash = hash;
            if (CanWriteParameter(hash))
            {
                animator.SetTrigger(hash);
            }
        }
    }
}
