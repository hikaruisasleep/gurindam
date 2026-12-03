using System.Collections;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Phase 1 (100% - 65% HP) attack sequencer for Cindaku (US-M6).
    /// Runs Silek Harimau, Talisman Fan, and queues Ancestral Thrust (isParryable = true).
    /// </summary>
    [RequireComponent(typeof(CindakuStateMachine))]
    [RequireComponent(typeof(TelegraphHitboxSpawner))]
    public class CindakuPhase1Sequencer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private BossAttackHitbox meleeHitboxPrefab;
        [SerializeField] private BossAttackHitbox projectileHitboxPrefab;

        [Header("Silek Harimau (2-3 chained crescent strikes)")]
        [SerializeField] private int silekComboCount = 3;
        [SerializeField] private float silekAnticipation = 0.65f;
        [SerializeField] private float silekStepForwardSpeed = 6f;
        [SerializeField] private BossHitboxData silekHitboxData = new BossHitboxData
        {
            isParryable = false,
            damage = 15f,
            knockbackForce = 6f,
            activeDuration = 0.25f,
            speed = 0f
        };

        [Header("Talisman Fan (5 tracking -> locked projectiles)")]
        [SerializeField] private int talismanCount = 5;
        [SerializeField] private float talismanTrackDuration = 1.5f;
        [SerializeField] private float talismanSpreadAngle = 60f;
        [SerializeField] private BossHitboxData talismanHitboxData = new BossHitboxData
        {
            isParryable = false,
            damage = 10f,
            knockbackForce = 4f,
            activeDuration = 2.5f,
            speed = 12f
        };

        [Header("Ancestral Thrust (Parryable finisher)")]
        [SerializeField] private float thrustAnticipation = 0.8f;
        [SerializeField] private BossHitboxData thrustHitboxData = new BossHitboxData
        {
            isParryable = true,
            damage = 25f,
            knockbackForce = 10f,
            activeDuration = 0.45f,
            speed = 16f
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

        public void StartPhase1Loop()
        {
            if (activeSequence != null)
            {
                StopCoroutine(activeSequence);
            }
            activeSequence = StartCoroutine(Phase1Routine());
        }

        public void StopPhase1()
        {
            StopAllCoroutines();
            activeSequence = null;
            enabled = false;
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
                StartPhase1Loop();
            }
        }

        private IEnumerator Phase1Routine()
        {
            while (stateMachine.CurrentState != CindakuState.Dead)
            {
                if (stateMachine.CurrentState == CindakuState.Neutral)
                {
                    stateMachine.SetState(CindakuState.NeutralAttack);
                    yield return RunSilekHarimau();
                    yield return RunTalismanFan();
                    yield return RunAncestralThrust();

                    if (stateMachine.CurrentState == CindakuState.NeutralAttack)
                    {
                        stateMachine.SetState(CindakuState.Neutral);
                    }
                }
                yield return new WaitForSeconds(0.5f);
            }
        }

        private IEnumerator RunSilekHarimau()
        {
            for (int i = 0; i < silekComboCount; i++)
            {
                if (stateMachine.CurrentState != CindakuState.NeutralAttack) yield break;

                Quaternion facing = GetFacingRotation();
                telegraphSpawner.SpawnTelegraph(
                    TelegraphShape.Crescent,
                    GetGroundPosition() + facing * Vector3.forward * 1.5f,
                    facing,
                    new Vector3(3f, 1f, 2f),
                    silekAnticipation,
                    meleeHitboxPrefab,
                    silekHitboxData,
                    gameObject);

                float elapsed = 0f;
                while (elapsed < silekAnticipation)
                {
                    if (stateMachine.CurrentState != CindakuState.NeutralAttack) yield break;
                    transform.Translate((facing * Vector3.forward) * (silekStepForwardSpeed * 0.25f * Time.deltaTime), Space.World);
                    elapsed += Time.deltaTime;
                    yield return null;
                }

                yield return new WaitForSeconds(0.25f);
            }
        }

        private IEnumerator RunTalismanFan()
        {
            if (stateMachine.CurrentState != CindakuState.NeutralAttack) yield break;

            GameObject[] markers = new GameObject[talismanCount];
            for (int i = 0; i < talismanCount; i++)
            {
                markers[i] = GameObject.CreatePrimitive(PrimitiveType.Cube);
                markers[i].name = $"TalismanMarker_{i}";
                Destroy(markers[i].GetComponent<Collider>());
                markers[i].transform.localScale = Vector3.one * 0.35f;
            }

            float elapsed = 0f;
            while (elapsed < talismanTrackDuration)
            {
                if (stateMachine.CurrentState != CindakuState.NeutralAttack)
                {
                    CleanupMarkers(markers);
                    yield break;
                }

                Quaternion baseRot = GetFacingRotation();
                float startAngle = -talismanSpreadAngle * 0.5f;
                float step = talismanCount > 1 ? talismanSpreadAngle / (talismanCount - 1) : 0f;

                for (int i = 0; i < talismanCount; i++)
                {
                    Quaternion rot = baseRot * Quaternion.Euler(0f, startAngle + step * i, 0f);
                    markers[i].transform.SetPositionAndRotation(
                        transform.position + Vector3.up * 1.2f + rot * Vector3.forward * 1.5f,
                        rot);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            // Lock trajectory and fire straight.
            for (int i = 0; i < talismanCount; i++)
            {
                if (projectileHitboxPrefab != null && markers[i] != null)
                {
                    BossAttackHitbox proj = Instantiate(
                        projectileHitboxPrefab,
                        markers[i].transform.position,
                        markers[i].transform.rotation);
                    proj.Initialize(gameObject, markers[i].transform.forward, talismanHitboxData);
                }
            }

            CleanupMarkers(markers);
            yield return new WaitForSeconds(0.4f);
        }

        private IEnumerator RunAncestralThrust()
        {
            if (stateMachine.CurrentState != CindakuState.NeutralAttack) yield break;

            Quaternion facing = GetFacingRotation();
            telegraphSpawner.SpawnTelegraph(
                TelegraphShape.Line,
                GetGroundPosition() + facing * Vector3.forward * 4f,
                facing,
                new Vector3(1.5f, 1f, 8f),
                thrustAnticipation,
                meleeHitboxPrefab,
                thrustHitboxData,
                gameObject,
                onParried: () => stateMachine.TriggerParryStagger());

            yield return new WaitForSeconds(thrustAnticipation + thrustHitboxData.activeDuration);
        }

        private Vector3 GetGroundPosition()
        {
            Collider col = GetComponent<Collider>();
            if (col != null) return new Vector3(transform.position.x, col.bounds.min.y, transform.position.z);
            Renderer rend = GetComponent<Renderer>();
            if (rend != null) return new Vector3(transform.position.x, rend.bounds.min.y, transform.position.z);
            return transform.position;
        }

        private Quaternion GetFacingRotation()
        {
            if (playerTransform == null) return transform.rotation;
            Vector3 dir = playerTransform.position - transform.position;
            dir.y = 0f;
            return dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir.normalized) : transform.rotation;
        }

        private static void CleanupMarkers(GameObject[] markers)
        {
            for (int i = 0; i < markers.Length; i++)
            {
                if (markers[i] != null) Destroy(markers[i]);
            }
        }
    }
}
