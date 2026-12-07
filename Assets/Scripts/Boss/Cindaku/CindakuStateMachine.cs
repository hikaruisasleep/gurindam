using System;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Deterministic state machine for Cindaku's high-level combat state,
    /// two-stage stagger movement, wake-up warning (T - 1.2s), and repulse timing.
    /// </summary>
    public class CindakuStateMachine : MonoBehaviour
    {
        [Header("Stagger Timing (US-M1 & US-M2)")]
        [SerializeField, Range(5f, 8f)] private float staggerDuration = 8.0f;
        [SerializeField] private float stationaryDuration = 4.0f;
        [SerializeField] private float retreatSpeed = 2.0f;
        [SerializeField] private float wakeUpWarningLeadTime = 1.2f;

        private CindakuState currentState = CindakuState.Neutral;
        private bool isParryableWindowActive;
        private float staggerElapsed;
        private float activeStaggerDuration;
        private bool wakeUpWarningTriggered;

        public CindakuState CurrentState => currentState;
        public bool IsParryableWindowActive => isParryableWindowActive;
        public float StaggerElapsed => staggerElapsed;
        public float ActiveStaggerDuration => activeStaggerDuration;
        public float StaggerRemaining => Mathf.Max(0f, activeStaggerDuration - staggerElapsed);
        public bool IsRetreatingInStagger => currentState == CindakuState.Staggered && staggerElapsed >= stationaryDuration;
        public bool WakeUpWarningTriggered => wakeUpWarningTriggered;

        public event Action<CindakuState> OnStateChanged;
        public event Action OnWakeUpWarning;
        public event Action OnWakeUpRepulseReady;
        public event Action<bool> OnParryWindowChanged;

        public void Initialize()
        {
            currentState = CindakuState.Neutral;
            isParryableWindowActive = false;
            staggerElapsed = 0f;
            activeStaggerDuration = staggerDuration;
            wakeUpWarningTriggered = false;
        }

        public void SetParryWindowActive(bool active)
        {
            if (isParryableWindowActive == active)
            {
                return;
            }

            isParryableWindowActive = active;
            OnParryWindowChanged?.Invoke(isParryableWindowActive);
        }

        public void SetState(CindakuState newState)
        {
            if (currentState == CindakuState.Dead || currentState == newState)
            {
                return;
            }

            currentState = newState;
            if (newState != CindakuState.NeutralAttack)
            {
                SetParryWindowActive(false);
            }

            OnStateChanged?.Invoke(currentState);
        }

        /// <summary>
        /// Transitions Cindaku into Staggered state with an optional duration override (e.g. uncapped 8.0s Final Standoff).
        /// </summary>
        public void TriggerParryStagger(float? durationOverride = null)
        {
            if (currentState == CindakuState.Dead)
            {
                return;
            }

            activeStaggerDuration = durationOverride.HasValue
                ? Mathf.Max(0.1f, durationOverride.Value)
                : staggerDuration;
            staggerElapsed = 0f;
            wakeUpWarningTriggered = false;
            SetState(CindakuState.Staggered);
        }

        /// <summary>
        /// Immediately fast-forwards Staggered state to the wake-up warning window (T - 1.2s).
        /// </summary>
        public void ForceWakeUpSequence()
        {
            if (currentState != CindakuState.Staggered)
            {
                return;
            }

            float minElapsedForWakeUp = Mathf.Max(0f, activeStaggerDuration - wakeUpWarningLeadTime);
            if (staggerElapsed < minElapsedForWakeUp)
            {
                staggerElapsed = minElapsedForWakeUp;
            }

            if (!wakeUpWarningTriggered)
            {
                wakeUpWarningTriggered = true;
                OnWakeUpWarning?.Invoke();
            }
        }

        public void Tick(float dt, Transform bossTransform, Vector3 playerPosition, bool hasPlayer)
        {
            if (currentState != CindakuState.Staggered || dt <= 0f)
            {
                return;
            }

            staggerElapsed += dt;
            float remaining = activeStaggerDuration - staggerElapsed;

            // Stage 2 (4s - 8s): slow backward translation away from the player.
            if (staggerElapsed >= stationaryDuration && hasPlayer && bossTransform != null)
            {
                Vector3 awayDir = bossTransform.position - playerPosition;
                awayDir.y = 0f;
                if (awayDir.sqrMagnitude > 0.001f)
                {
                    bossTransform.Translate(awayDir.normalized * (retreatSpeed * dt), Space.World);
                }
            }

            // Wake-up warning at T - 1.2s.
            if (!wakeUpWarningTriggered && remaining <= wakeUpWarningLeadTime)
            {
                wakeUpWarningTriggered = true;
                OnWakeUpWarning?.Invoke();
            }

            // Wake-up repulse at T = 0s.
            if (remaining <= 0f)
            {
                OnWakeUpRepulseReady?.Invoke();
                if (currentState == CindakuState.Staggered)
                {
                    SetState(CindakuState.Neutral);
                }
            }
        }
    }
}
