using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Phase 2 (65% - 25% HP) attack sequencer for Cindaku (US-M7).
    /// Handles ~15% arena shrink, Mist Stalk + Howl Pulse, and Phantom Pack.
    /// </summary>
    [RequireComponent(typeof(CindakuStateMachine))]
    [RequireComponent(typeof(TelegraphHitboxSpawner))]
    public class CindakuPhase2Sequencer : MonoBehaviour
    {
        [Header("Arena Bounds")]
        [SerializeField] private Transform arenaCenter;
        [SerializeField] private float baseArenaRadius = 15f;
        [SerializeField] private float phase2ShrinkFactor = 0.85f; // ~15% shrink

        [Header("Hitbox Prefabs")]
        [SerializeField] private BossAttackHitbox dashHitboxPrefab;
        [SerializeField] private BossAttackHitbox howlPulseOuterRingPrefab;

        [Header("Mist Stalk")]
        [SerializeField] private int mistStalkDashes = 3;
        [SerializeField] private float feintInterval = 0.45f;
        [SerializeField] private BossHitboxData mistDashData = new BossHitboxData
        {
            isParryable = false,
            damage = 20f,
            knockbackForce = 8f,
            activeDuration = 0.6f,
            speed = 24f
        };
        [SerializeField] private BossHitboxData howlPulseOuterData = new BossHitboxData
        {
            isParryable = true,
            damage = 18f,
            knockbackForce = 10f,
            activeDuration = 0.5f,
            speed = 0f
        };

        [Header("Phantom Pack")]
        [SerializeField] private float phantomOrbitRadius = 6f;
        [SerializeField] private float phantomOrbitSpeed = 90f;

        private CindakuStateMachine stateMachine;
        private TelegraphHitboxSpawner telegraphSpawner;
        private Coroutine activeSequence;
        private float currentArenaRadius;
        private readonly List<GameObject> activePhantoms = new List<GameObject>();

        public float CurrentArenaRadius => currentArenaRadius;

        private void Awake()
        {
            stateMachine = GetComponent<CindakuStateMachine>();
            telegraphSpawner = GetComponent<TelegraphHitboxSpawner>();
            currentArenaRadius = baseArenaRadius;
            stateMachine.OnStateChanged += HandleStateChanged;
        }

        private void OnDestroy()
        {
            if (stateMachine != null)
            {
                stateMachine.OnStateChanged -= HandleStateChanged;
            }
            CleanupPhantoms();
        }

        public void EnterPhase2()
        {
            currentArenaRadius = baseArenaRadius * phase2ShrinkFactor;
            if (activeSequence != null) StopCoroutine(activeSequence);
            activeSequence = StartCoroutine(Phase2Routine());
        }

        public void StopPhase2()
        {
            StopAllCoroutines();
            activeSequence = null;
            CleanupPhantoms();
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
                CleanupPhantoms();
            }
            else if (newState == CindakuState.Neutral && activeSequence == null)
            {
                activeSequence = StartCoroutine(Phase2Routine());
            }
        }

        private IEnumerator Phase2Routine()
        {
            while (stateMachine.CurrentState != CindakuState.Dead)
            {
                if (stateMachine.CurrentState == CindakuState.Neutral)
                {
                    stateMachine.SetState(CindakuState.NeutralAttack);
                    yield return RunMistStalk();
                    yield return RunPhantomPack();

                    if (stateMachine.CurrentState == CindakuState.NeutralAttack)
                    {
                        stateMachine.SetState(CindakuState.Neutral);
                    }
                }
                yield return new WaitForSeconds(0.5f);
            }
        }

        private IEnumerator RunMistStalk()
        {
            Vector3 center = arenaCenter != null ? arenaCenter.position : Vector3.zero;

            for (int d = 0; d < mistStalkDashes; d++)
            {
                if (stateMachine.CurrentState != CindakuState.NeutralAttack) yield break;

                // Pick perimeter spawn and feint 1-2 times.
                int feints = Random.Range(1, 3);
                Vector3 spawnPos = center;
                Quaternion dashRot = Quaternion.identity;

                for (int f = 0; f <= feints; f++)
                {
                    float angle = Random.Range(0f, 360f);
                    Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * currentArenaRadius;
                    spawnPos = center + offset;
                    dashRot = Quaternion.LookRotation((center - spawnPos).normalized);
                    transform.SetPositionAndRotation(spawnPos, dashRot);
                    yield return new WaitForSeconds(feintInterval);
                }

                // Dash across arena.
                telegraphSpawner.SpawnTelegraph(
                    TelegraphShape.Line,
                    center,
                    dashRot,
                    new Vector3(2f, 1f, currentArenaRadius * 2f),
                    0.6f,
                    dashHitboxPrefab,
                    mistDashData,
                    gameObject);

                yield return new WaitForSeconds(0.6f + mistDashData.activeDuration);
            }

            // End 3rd dash in center arena with Howl Pulse (outer ring isParryable = true).
            if (stateMachine.CurrentState == CindakuState.NeutralAttack)
            {
                transform.position = center;
                telegraphSpawner.SpawnTelegraph(
                    TelegraphShape.Circle,
                    center,
                    Quaternion.identity,
                    new Vector3(currentArenaRadius * 1.5f, 1f, currentArenaRadius * 1.5f),
                    0.8f,
                    howlPulseOuterRingPrefab,
                    howlPulseOuterData,
                    gameObject,
                    onParried: () => stateMachine.TriggerParryStagger());

                yield return new WaitForSeconds(0.8f + howlPulseOuterData.activeDuration);
            }
        }

        private IEnumerator RunPhantomPack()
        {
            if (stateMachine.CurrentState != CindakuState.NeutralAttack) yield break;

            Vector3 center = arenaCenter != null ? arenaCenter.position : Vector3.zero;
            GameObject spawner = GameObject.Find("Spawner");
            if (spawner != null)
            {
                center.y = spawner.transform.position.y + 1f;
            }
            int realIndex = Random.Range(0, 3);

            for (int i = 0; i < 3; i++)
            {
                GameObject phantom = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                phantom.name = i == realIndex ? "Phantom_Real" : $"Phantom_Fake_{i}";
                activePhantoms.Add(phantom);
            }

            float elapsed = 0f;
            float duration = 3.0f;
            while (elapsed < duration && stateMachine.CurrentState == CindakuState.NeutralAttack)
            {
                for (int i = 0; i < activePhantoms.Count; i++)
                {
                    if (activePhantoms[i] == null) continue;
                    float angle = (i * 120f) + (elapsed * phantomOrbitSpeed);
                    Vector3 pos = center + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * phantomOrbitRadius;
                    activePhantoms[i].transform.position = pos;
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            CleanupPhantoms();
        }

        private void CleanupPhantoms()
        {
            for (int i = 0; i < activePhantoms.Count; i++)
            {
                if (activePhantoms[i] != null) Destroy(activePhantoms[i]);
            }
            activePhantoms.Clear();
        }
    }
}
