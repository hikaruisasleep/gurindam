using System.Collections;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Phase 3 & Climax (25% - 0% HP) attack sequencer for Cindaku (US-M8).
    /// Handles Duality Combo and Final Standoff (5% HP).
    /// </summary>
    [RequireComponent(typeof(CindakuStateMachine))]
    [RequireComponent(typeof(TelegraphHitboxSpawner))]
    public class CindakuPhase3Sequencer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform arenaCenter;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private BossAttackHitbox circleHazardPrefab;
        [SerializeField] private BossAttackHitbox linearDashPrefab;
        [SerializeField] private BossAttackHitbox finalSlamPrefab;

        [Header("Duality Combo")]
        [SerializeField] private float dashDelay = 0.3f;
        [SerializeField] private BossHitboxData circleHazardData = new BossHitboxData
        {
            isParryable = false,
            damage = 15f,
            knockbackForce = 6f,
            activeDuration = 0.3f,
            speed = 0f
        };
        [SerializeField] private BossHitboxData linearDashData = new BossHitboxData
        {
            isParryable = false,
            damage = 20f,
            knockbackForce = 8f,
            activeDuration = 0.4f,
            speed = 26f
        };

        [Header("Final Standoff (5% HP)")]
        [SerializeField] private float finalStandoffRadius = 6f;
        [SerializeField] private float finalSlamWindup = 2.0f;
        [SerializeField] private BossHitboxData finalSlamData = new BossHitboxData
        {
            isParryable = true,
            damage = 40f,
            knockbackForce = 14f,
            activeDuration = 0.5f,
            speed = 0f
        };

        private CindakuStateMachine stateMachine;
        private TelegraphHitboxSpawner telegraphSpawner;
        private Coroutine activeSequence;

        private void Awake()
        {
            stateMachine = GetComponent<CindakuStateMachine>();
            telegraphSpawner = GetComponent<TelegraphHitboxSpawner>();
            stateMachine.OnStateChanged += HandleStateChanged;
        }

        private void OnDestroy()
        {
            if (stateMachine != null)
            {
                stateMachine.OnStateChanged -= HandleStateChanged;
            }
        }

        public void EnterPhase3()
        {
            if (activeSequence != null) StopCoroutine(activeSequence);
            activeSequence = StartCoroutine(Phase3Routine());
        }

        public void TriggerFinalStandoff()
        {
            if (activeSequence != null) StopCoroutine(activeSequence);
            activeSequence = StartCoroutine(FinalStandoffRoutine());
        }

        private void HandleStateChanged(CindakuState newState)
        {
            if (!enabled) return;

            if (newState == CindakuState.Staggered || newState == CindakuState.Dead)
            {
                if (activeSequence != null)
                {
                    StopCoroutine(activeSequence);
                    activeSequence = null;
                }
            }
            else if (newState == CindakuState.Neutral && activeSequence == null)
            {
                activeSequence = StartCoroutine(Phase3Routine());
            }
        }

        private IEnumerator Phase3Routine()
        {
            while (stateMachine.CurrentState != CindakuState.Dead)
            {
                if (stateMachine.CurrentState == CindakuState.Neutral)
                {
                    stateMachine.SetState(CindakuState.NeutralAttack);
                    yield return RunDualityCombo();

                    if (stateMachine.CurrentState == CindakuState.NeutralAttack)
                    {
                        stateMachine.SetState(CindakuState.Neutral);
                    }
                }
                yield return new WaitForSeconds(0.5f);
            }
        }

        private IEnumerator RunDualityCombo()
        {
            if (stateMachine.CurrentState != CindakuState.NeutralAttack) yield break;

            Vector3 targetPos = playerTransform != null ? playerTransform.position : transform.position;
            Quaternion dashRot = playerTransform != null
                ? Quaternion.LookRotation((playerTransform.position - transform.position).normalized)
                : transform.rotation;

            // Ground-circle telegraph.
            telegraphSpawner.SpawnTelegraph(
                TelegraphShape.Circle,
                targetPos,
                Quaternion.identity,
                new Vector3(4f, 1f, 4f),
                0.8f,
                circleHazardPrefab,
                circleHazardData,
                gameObject);

            // Delayed (0.3s) linear dash hitbox.
            yield return new WaitForSeconds(dashDelay);
            if (stateMachine.CurrentState != CindakuState.NeutralAttack) yield break;

            telegraphSpawner.SpawnTelegraph(
                TelegraphShape.Line,
                transform.position + dashRot * Vector3.forward * 5f,
                dashRot,
                new Vector3(2f, 1f, 10f),
                0.7f,
                linearDashPrefab,
                linearDashData,
                gameObject);

            yield return new WaitForSeconds(0.7f + linearDashData.activeDuration);
        }

        private IEnumerator FinalStandoffRoutine()
        {
            stateMachine.SetState(CindakuState.NeutralAttack);
            Vector3 center = arenaCenter != null ? arenaCenter.position : Vector3.zero;
            transform.position = center;

            // 2.0s arena-covering slam wind-up with active isParryable = true window.
            telegraphSpawner.SpawnTelegraph(
                TelegraphShape.Circle,
                center,
                Quaternion.identity,
                new Vector3(finalStandoffRadius * 2f, 1f, finalStandoffRadius * 2f),
                finalSlamWindup,
                finalSlamPrefab,
                finalSlamData,
                gameObject,
                onParried: () => stateMachine.TriggerParryStagger());

            yield return new WaitForSeconds(finalSlamWindup + finalSlamData.activeDuration);
        }
    }
}
