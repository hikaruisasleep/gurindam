using System;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    public enum CindakuState
    {
        Neutral,
        NeutralAttack,
        Staggered,
        Dead
    }

    /// <summary>
    /// Core state machine for Cindaku's stagger loop, two-stage stagger movement, and Ancestral Repulse wake-up.
    /// </summary>
    [RequireComponent(typeof(CindakuHealth))]
    public class CindakuStateMachine : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private BossAttackHitbox ancestralRepulsePrefab;

        [Header("Stagger Timing (US-M1 & US-M2)")]
        [SerializeField, Range(5f, 8f)] private float staggerDuration = 8.0f;
        [SerializeField] private float stationaryDuration = 4.0f;
        [SerializeField] private float retreatSpeed = 2.0f;
        [SerializeField] private float wakeUpWarningLeadTime = 1.2f;

        [Header("Ancestral Repulse")]
        [SerializeField] private BossHitboxData repulseHitboxData = new BossHitboxData
        {
            isParryable = false,
            damage = 10f,
            knockbackForce = 12f,
            activeDuration = 0.25f,
            speed = 0f
        };

        private CindakuHealth health;
        private Rigidbody rb;
        private CindakuState currentState = CindakuState.Neutral;
        private float staggerElapsed;
        private bool wakeUpWarningTriggered;
        private bool hasMinFloorY;
        private float minFloorY;

        public CindakuState CurrentState => currentState;
        public bool IsParryableWindowActive { get; set; }

        public event Action<CindakuState> OnStateChanged;
        public event Action OnWakeUpWarning;

        private void Awake()
        {
            health = GetComponent<CindakuHealth>();
            rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearDamping = 5f;
            }
            health.OnNotchReached += HandleNotchReached;
            health.OnDeath += HandleDeath;

            GameObject spawner = GameObject.Find("Spawner");
            if (spawner != null)
            {
                hasMinFloorY = true;
                minFloorY = spawner.transform.position.y;
            }
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnNotchReached -= HandleNotchReached;
                health.OnDeath -= HandleDeath;
            }
        }

        private void Update()
        {
            if (currentState == CindakuState.Staggered)
            {
                UpdateStaggeredState();
            }
        }

        private void LateUpdate()
        {
            if (hasMinFloorY && transform.position.y < minFloorY)
            {
                Vector3 pos = transform.position;
                pos.y = minFloorY;
                transform.position = pos;
            }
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
                IsParryableWindowActive = false;
            }
            if (newState == CindakuState.Neutral && rb != null && !rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            health.IsStaggered = (newState == CindakuState.Staggered);
            OnStateChanged?.Invoke(currentState);
        }

        /// <summary>
        /// Called when a parryable BossAttackHitbox is parried by the player.
        /// </summary>
        public void TriggerParryStagger()
        {
            if (currentState == CindakuState.Dead)
            {
                return;
            }

            staggerElapsed = 0f;
            wakeUpWarningTriggered = false;
            health.TriggerBlink();
            SetState(CindakuState.Staggered);
        }

        private void UpdateStaggeredState()
        {
            staggerElapsed += Time.deltaTime;
            float remaining = staggerDuration - staggerElapsed;

            // Stage 2 (4s - 8s): slow backward translation away from the player.
            if (staggerElapsed >= stationaryDuration && playerTransform != null)
            {
                Vector3 awayDir = transform.position - playerTransform.position;
                awayDir.y = 0f;
                if (awayDir.sqrMagnitude > 0.001f)
                {
                    transform.Translate(awayDir.normalized * (retreatSpeed * Time.deltaTime), Space.World);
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
                SpawnAncestralRepulse();
                SetState(CindakuState.Neutral);
            }
        }

        private void HandleNotchReached(float notchPercent)
        {
            if (currentState != CindakuState.Staggered)
            {
                return;
            }

            // Immediately force the 1.2s wake-up repulse sequence.
            float minElapsedForWakeUp = Mathf.Max(0f, staggerDuration - wakeUpWarningLeadTime);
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

        private void SpawnAncestralRepulse()
        {
            if (ancestralRepulsePrefab == null)
            {
                return;
            }

            BossAttackHitbox repulse = Instantiate(ancestralRepulsePrefab, transform.position, Quaternion.identity);
            repulse.Initialize(gameObject, transform.forward, repulseHitboxData);
        }

        private void HandleDeath()
        {
            SetState(CindakuState.Dead);
        }
    }
}
