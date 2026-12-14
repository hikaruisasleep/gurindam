using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Unified coordinator / facade for Cindaku Boss Fight (mirrors Player.cs).
    /// Drives deterministic phase progression, state transitions, modular ICindakuAttack execution,
    /// parry-break stagger, Ancestral Repulse, and multi-bar PhaseTransition recovery.
    /// </summary>
    [RequireComponent(typeof(CindakuHealth))]
    [RequireComponent(typeof(CindakuStateMachine))]
    [RequireComponent(typeof(CindakuArenaContext))]
    [RequireComponent(typeof(TelegraphHitboxSpawner))]
    public class CindakuBoss : MonoBehaviour
    {
        [Header("Modular Components")]
        [SerializeField] private CindakuHealth health;
        [SerializeField] private CindakuStateMachine stateMachine;
        [SerializeField] private CindakuArenaContext arena;
        [SerializeField] private TelegraphHitboxSpawner telegraphSpawner;
        [SerializeField] private CindakuVisualFeedback visualFeedback;
        [SerializeField] private CindakuAnimatorController animatorController;
        [SerializeField] private Rigidbody rb;

        [Header("Hitbox Prefabs")]
        [SerializeField] private CindakuHitboxPrefabs hitboxPrefabs;

        [Header("Ancestral Repulse")]
        [SerializeField] private BossHitboxData ancestralRepulseData = new BossHitboxData
        {
            isParryable = false,
            damage = 10f,
            knockbackForce = 12f,
            activeDuration = 0.25f,
            speed = 0f
        };

        [Header("Encounter Pacing")]
        [SerializeField] private float neutralAttackCooldown = 0.5f;
        [SerializeField] private float phaseTransitionDuration = 1.0f;
        [SerializeField] private float finalStandoffTransitionDuration = 0.5f;

        [Header("Attack Configurations")]
        [SerializeField] private SilekHarimauConfig silekHarimauConfig = SilekHarimauConfig.Default;
        [SerializeField] private TalismanFanConfig talismanFanConfig = TalismanFanConfig.Default;
        [SerializeField] private AncestralThrustConfig ancestralThrustConfig = AncestralThrustConfig.Default;
        [SerializeField] private MistStalkConfig mistStalkConfig = MistStalkConfig.Default;
        [SerializeField] private PhantomPackConfig phantomPackConfig = PhantomPackConfig.Default;
        [SerializeField] private DualityComboConfig dualityComboConfig = DualityComboConfig.Default;
        [SerializeField] private FinalStandoffConfig finalStandoffConfig = FinalStandoffConfig.Default;

        private ICindakuAttack[] phase1Attacks;
        private ICindakuAttack[] phase2Attacks;
        private ICindakuAttack[] phase3Attacks;
        private ICindakuAttack[] finalStandoffAttacks;
        private DualityComboAttack dualityAttack;

        private CindakuAttackContext attackContext;
        private ICindakuAttack activeAttack;
        private CindakuPhase currentPhase = CindakuPhase.Inactive;
        private int phaseAttackIndex;
        private float neutralCooldownTimer;

        private bool hasPendingPhaseTransition;
        private CindakuPhase pendingPhase;
        private bool pendingFullRestore;
        private float transitionTimer;
        private float transitionTotalDuration;
        private Vector3 transitionStartPos;
        private Vector3 transitionTargetPos;

        private static readonly RaycastHit[] knockbackRaycastBuffer = new RaycastHit[8];

        private bool initialized;
        private bool eventsBound;
        private Func<int, int, int> customRandomInt;
        private Func<float, float, float> customRandomFloat;

        public CindakuPhase CurrentPhase => currentPhase;
        public CindakuState CurrentState => stateMachine != null ? stateMachine.CurrentState : CindakuState.Neutral;
        public CindakuHealth Health => health;
        public CindakuStateMachine StateMachine => stateMachine;
        public CindakuArenaContext Arena => arena;
        public TelegraphHitboxSpawner TelegraphSpawner => telegraphSpawner;
        public CindakuVisualFeedback VisualFeedback => visualFeedback;
        public CindakuAnimatorController AnimatorController => animatorController;
        public ICindakuAttack ActiveAttack => activeAttack;

        public event Action<CindakuPhase> OnPhaseChanged;
        public event Action<CindakuState> OnStateChanged;
        public event Action<string> OnAttackStarted;
        public event Action OnPhantomCounterTriggered;
        public event Action OnFinalStandoffKnockback;
        public event Action OnBossDefeated;

        private void Awake()
        {
            Initialize();
        }

        public void Initialize()
        {
            ResolveComponents();
            ConfigureRigidbody();

            if (!initialized)
            {
                RebuildAttackRoster();
                initialized = true;
            }

            arena.Initialize(transform);
            telegraphSpawner.Initialize(HandleParryWindowChanged, () => arena.FloorY);
            stateMachine.Initialize();
            health.Initialize(() => stateMachine.IsParryableWindowActive, HandleParryTriggered);
            visualFeedback?.Initialize();
            animatorController?.Initialize(transform);

            BindEvents();
            RebuildAttackContext();
        }

        private void OnDestroy()
        {
            CancelActiveCombat();
            UnbindEvents();
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            HandleDebugHotkeys();
#endif
            Tick(Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (arena != null)
            {
                transform.position = arena.ClampToFloor(transform.position);
            }
        }

        public void StartEncounter()
        {
            if (!initialized)
            {
                Initialize();
            }

            if (currentPhase != CindakuPhase.Inactive)
            {
                return;
            }

            SetPhase(CindakuPhase.Phase1);
            transform.rotation = arena.GetFacingToPlayer(transform.position, transform.rotation);
            stateMachine.SetState(CindakuState.Neutral);
            neutralCooldownTimer = 0f;
        }

        public void TickForTest(float dt)
        {
            Tick(dt);
        }

        public void SetRandomProvider(Func<int, int, int> intRange, Func<float, float, float> floatRange)
        {
            customRandomInt = intRange;
            customRandomFloat = floatRange;
            RebuildAttackContext();
        }

        public void Tick(float dt)
        {
            if (!initialized)
            {
                Initialize();
            }

            visualFeedback?.Tick(dt);
            animatorController?.Tick(dt, transform);
            telegraphSpawner.Tick(dt);

            if (dt <= 0f || CurrentState == CindakuState.Dead)
            {
                return;
            }

            switch (CurrentState)
            {
                case CindakuState.Staggered:
                    stateMachine.Tick(dt, transform, arena.PlayerPosition, arena.HasPlayer);
                    break;

                case CindakuState.PhaseTransition:
                    TickPhaseTransition(dt);
                    break;

                case CindakuState.NeutralAttack:
                    if (activeAttack == null)
                    {
                        stateMachine.SetState(CindakuState.Neutral);
                        break;
                    }

                    if (activeAttack.Tick(dt, attackContext))
                    {
                        activeAttack = null;
                        phaseAttackIndex++;
                        neutralCooldownTimer = neutralAttackCooldown;
                        stateMachine.SetState(CindakuState.Neutral);
                    }
                    break;

                case CindakuState.Neutral:
                    if (currentPhase == CindakuPhase.Inactive || currentPhase == CindakuPhase.Defeated)
                    {
                        break;
                    }

                    neutralCooldownTimer -= dt;
                    if (neutralCooldownTimer <= 0f)
                    {
                        StartNextAttack();
                    }
                    break;
            }
        }

        public void DebugSkipToPhase(CindakuPhase targetPhase)
        {
            if (!initialized)
            {
                Initialize();
            }

            if (CurrentState == CindakuState.Dead)
            {
                return;
            }

            CancelActiveCombat();
            hasPendingPhaseTransition = false;
            health.CancelHealthRestore();
            health.IsInvulnerable = false;
            health.IsNotchLocked = false;

            switch (targetPhase)
            {
                case CindakuPhase.Phase2:
                    health.SkipToNotch(0.65f);
                    health.SetHealthPercentImmediate(1f);
                    break;
                case CindakuPhase.Phase3:
                    health.SkipToNotch(0.25f);
                    health.SetHealthPercentImmediate(1f);
                    break;
                case CindakuPhase.FinalStandoff:
                    health.SkipToNotch(0.05f);
                    health.SetHealthPercentImmediate(0.05f);
                    break;
                default:
                    health.SetHealthPercentImmediate(1f);
                    break;
            }

            SetPhase(targetPhase);
            stateMachine.SetState(CindakuState.Neutral);
            neutralCooldownTimer = 0f;
        }

        private void ResolveComponents()
        {
            if (health == null) health = GetComponent<CindakuHealth>();
            if (stateMachine == null) stateMachine = GetComponent<CindakuStateMachine>();
            if (arena == null) arena = GetComponent<CindakuArenaContext>();
            if (telegraphSpawner == null) telegraphSpawner = GetComponent<TelegraphHitboxSpawner>();
            if (visualFeedback == null) visualFeedback = GetComponent<CindakuVisualFeedback>();
            if (animatorController == null) animatorController = GetComponent<CindakuAnimatorController>();
            if (rb == null) rb = GetComponent<Rigidbody>();
        }

        private void ConfigureRigidbody()
        {
            if (rb != null)
            {
                rb.linearDamping = 5f;
            }
        }

        private void RebuildAttackRoster()
        {
            dualityAttack = new DualityComboAttack(dualityComboConfig);
            phase1Attacks = new ICindakuAttack[]
            {
                new SilekHarimauAttack(silekHarimauConfig),
                new TalismanFanAttack(talismanFanConfig),
                new AncestralThrustAttack(ancestralThrustConfig)
            };
            phase2Attacks = new ICindakuAttack[]
            {
                new MistStalkAttack(mistStalkConfig),
                new PhantomPackAttack(phantomPackConfig)
            };
            phase3Attacks = new ICindakuAttack[]
            {
                dualityAttack
            };
            finalStandoffAttacks = new ICindakuAttack[]
            {
                new FinalStandoffAttack(finalStandoffConfig)
            };
        }

        private void RebuildAttackContext()
        {
            attackContext = new CindakuAttackContext(
                transform,
                gameObject,
                arena,
                telegraphSpawner,
                hitboxPrefabs,
                HandleParryTriggered,
                () => OnPhantomCounterTriggered?.Invoke(),
                customRandomInt,
                customRandomFloat);
        }

        private void BindEvents()
        {
            if (eventsBound)
            {
                return;
            }

            health.OnNotchReached += HandleNotchReached;
            health.OnDamageApplied += HandleDamageApplied;
            health.OnBlockedHit += HandleBlockedHit;
            health.OnDeath += HandleDeath;

            stateMachine.OnStateChanged += HandleStateChanged;
            stateMachine.OnWakeUpWarning += HandleWakeUpWarning;
            stateMachine.OnWakeUpRepulseReady += HandleWakeUpRepulseReady;

            eventsBound = true;
        }

        private void UnbindEvents()
        {
            if (!eventsBound)
            {
                return;
            }

            if (health != null)
            {
                health.OnNotchReached -= HandleNotchReached;
                health.OnDamageApplied -= HandleDamageApplied;
                health.OnBlockedHit -= HandleBlockedHit;
                health.OnDeath -= HandleDeath;
            }

            if (stateMachine != null)
            {
                stateMachine.OnStateChanged -= HandleStateChanged;
                stateMachine.OnWakeUpWarning -= HandleWakeUpWarning;
                stateMachine.OnWakeUpRepulseReady -= HandleWakeUpRepulseReady;
            }

            eventsBound = false;
        }

        private void StartNextAttack()
        {
            ICindakuAttack[] roster = GetRosterForPhase(currentPhase);
            if (roster == null || roster.Length == 0)
            {
                return;
            }

            int index = phaseAttackIndex % roster.Length;
            activeAttack = roster[index];
            stateMachine.SetState(CindakuState.NeutralAttack);
            activeAttack.Enter(attackContext);
            animatorController?.OnAttackStarted(activeAttack.AttackName);
            OnAttackStarted?.Invoke(activeAttack.AttackName);
        }

        private ICindakuAttack[] GetRosterForPhase(CindakuPhase phase)
        {
            return phase switch
            {
                CindakuPhase.Phase1 => phase1Attacks,
                CindakuPhase.Phase2 => phase2Attacks,
                CindakuPhase.Phase3 => phase3Attacks,
                CindakuPhase.FinalStandoff => finalStandoffAttacks,
                _ => null
            };
        }

        private void SetPhase(CindakuPhase newPhase)
        {
            currentPhase = newPhase;
            phaseAttackIndex = 0;

            if (newPhase == CindakuPhase.Phase3)
            {
                dualityAttack?.ResetCounter();
            }

            arena.ApplyPhaseBounds(newPhase);
            visualFeedback?.SetPhaseVisual(newPhase);
            OnPhaseChanged?.Invoke(currentPhase);
        }

        private void HandleParryWindowChanged(bool active)
        {
            if (stateMachine != null)
            {
                stateMachine.SetParryWindowActive(active);
            }
            visualFeedback?.SetParryWindowVisual(active);
        }

        private void HandleParryTriggered()
        {
            if (CurrentState == CindakuState.Dead)
            {
                return;
            }

            CancelActiveCombat();
            visualFeedback?.TriggerParryBlink();

            float? staggerOverride = currentPhase == CindakuPhase.FinalStandoff
                ? finalStandoffConfig.uncappedStaggerDuration
                : (float?)null;

            // Set IsStaggered before invoking health/state callbacks so parry body hits apply damage cleanly.
            health.IsStaggered = true;
            stateMachine.TriggerParryStagger(staggerOverride);
        }

        private void HandleBlockedHit(DamageInfo damageInfo)
        {
            ApplyKnockback(damageInfo, health.NonParryKnockbackMultiplier);
        }

        private void HandleDamageApplied(DamageInfo damageInfo, bool wasParryHit)
        {
            if (wasParryHit)
            {
                ApplyKnockback(damageInfo, 1f);
            }
        }

        private void HandleNotchReached(float notchPercent)
        {
            CindakuPhase targetPhase;
            bool restoreFull;

            if (notchPercent <= 0.05f)
            {
                targetPhase = CindakuPhase.FinalStandoff;
                restoreFull = false;
                ApplyFinalStandoffEntryKnockback();
            }
            else if (notchPercent <= 0.25f)
            {
                targetPhase = CindakuPhase.Phase3;
                restoreFull = true;
            }
            else
            {
                targetPhase = CindakuPhase.Phase2;
                restoreFull = true;
            }

            hasPendingPhaseTransition = true;
            pendingPhase = targetPhase;
            pendingFullRestore = restoreFull;

            if (CurrentState == CindakuState.Staggered)
            {
                stateMachine.ForceWakeUpSequence();
            }
            else
            {
                CancelActiveCombat();
                BeginPendingPhaseTransition();
            }
        }

        private void HandleWakeUpWarning()
        {
            visualFeedback?.TriggerWakeUpWarning();
            animatorController?.TriggerWakeUpRoar();
        }

        private void HandleWakeUpRepulseReady()
        {
            SpawnAncestralRepulse();

            if (hasPendingPhaseTransition)
            {
                BeginPendingPhaseTransition();
            }
        }

        private void BeginPendingPhaseTransition()
        {
            hasPendingPhaseTransition = false;
            CancelActiveCombat();

            SetPhase(pendingPhase);
            health.IsInvulnerable = true;

            transitionTotalDuration = pendingFullRestore
                ? Mathf.Max(0.05f, phaseTransitionDuration)
                : Mathf.Max(0.05f, finalStandoffTransitionDuration);
            transitionTimer = transitionTotalDuration;
            transitionStartPos = transform.position;
            transitionTargetPos = arena.GetGroundPosition(arena.ArenaCenter);

            if (pendingFullRestore)
            {
                health.StartHealthRestore(transitionTotalDuration);
            }

            stateMachine.SetState(CindakuState.PhaseTransition);
        }

        private void TickPhaseTransition(float dt)
        {
            transitionTimer -= dt;
            float t = transitionTotalDuration > 0f
                ? Mathf.Clamp01((transitionTotalDuration - Mathf.Max(0f, transitionTimer)) / transitionTotalDuration)
                : 1f;
            transform.position = Vector3.Lerp(transitionStartPos, transitionTargetPos, t);

            bool restoreDone = !pendingFullRestore || health.TickHealthRestore(dt);
            if (transitionTimer <= 0f && restoreDone)
            {
                health.IsInvulnerable = false;
                health.IsNotchLocked = false;
                neutralCooldownTimer = 0.25f;
                stateMachine.SetState(CindakuState.Neutral);
            }
        }

        private void HandleStateChanged(CindakuState newState)
        {
            if (health != null)
            {
                health.IsStaggered = (newState == CindakuState.Staggered);
            }

            if (newState == CindakuState.Neutral && rb != null && !rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            OnStateChanged?.Invoke(newState);
            animatorController?.OnStateChanged(newState);
        }

        private void HandleDeath()
        {
            hasPendingPhaseTransition = false;
            health.CancelHealthRestore();
            CancelActiveCombat();
            currentPhase = CindakuPhase.Defeated;
            stateMachine.SetState(CindakuState.Dead);
            OnPhaseChanged?.Invoke(currentPhase);
            OnBossDefeated?.Invoke();
        }

        private void SpawnAncestralRepulse()
        {
            if (hitboxPrefabs.ancestralRepulsePrefab == null)
            {
                return;
            }

            BossAttackHitbox repulse = Instantiate(
                hitboxPrefabs.ancestralRepulsePrefab,
                transform.position,
                Quaternion.identity);
            repulse.Initialize(
                gameObject,
                transform.forward,
                ancestralRepulseData,
                minFloorY: arena.FloorY);
        }

        private void ApplyFinalStandoffEntryKnockback()
        {
            float knockbackForce = finalStandoffConfig.entryKnockbackForce > 0f
                ? finalStandoffConfig.entryKnockbackForce
                : FinalStandoffConfig.DefaultEntryKnockbackForce;
            float pushDistance = finalStandoffConfig.entryPushDistance > 0f
                ? finalStandoffConfig.entryPushDistance
                : FinalStandoffConfig.DefaultEntryPushDistance;

            if (arena != null && arena.HasPlayer && arena.PlayerTransform != null)
            {
                Transform playerTransform = arena.PlayerTransform;
                Vector3 awayDir = playerTransform.position - transform.position;
                awayDir.y = 0f;
                if (awayDir.sqrMagnitude <= 0.0001f)
                {
                    awayDir = -transform.forward;
                    awayDir.y = 0f;
                }
                if (awayDir.sqrMagnitude <= 0.0001f)
                {
                    awayDir = Vector3.back;
                }
                awayDir.Normalize();

                float safePush = pushDistance;
                int hitCount = Physics.RaycastNonAlloc(
                    playerTransform.position + Vector3.up * 0.5f,
                    awayDir,
                    knockbackRaycastBuffer,
                    pushDistance + 0.6f,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore);

                for (int i = 0; i < hitCount; i++)
                {
                    Collider col = knockbackRaycastBuffer[i].collider;
                    if (col == null) continue;
                    if (col.transform.IsChildOf(playerTransform) || col.transform.IsChildOf(transform)) continue;
                    safePush = Mathf.Min(safePush, Mathf.Max(0f, knockbackRaycastBuffer[i].distance - 0.6f));
                }

                if (safePush > 0f)
                {
                    playerTransform.position += awayDir * safePush;
                }

                if (playerTransform.TryGetComponent<Player>(out Player player))
                {
                    player.TriggerBlowback(awayDir, knockbackForce);
                }
                else if (playerTransform.TryGetComponent<Rigidbody>(out Rigidbody playerRb) && !playerRb.isKinematic)
                {
                    playerRb.linearVelocity = new Vector3(0f, playerRb.linearVelocity.y, 0f);
                    playerRb.AddForce(awayDir * knockbackForce, ForceMode.Impulse);
                }
            }

            visualFeedback?.TriggerWakeUpWarning();
            animatorController?.TriggerWakeUpRoar();
            OnFinalStandoffKnockback?.Invoke();
        }

        private void ApplyKnockback(DamageInfo damageInfo, float multiplier)
        {
            if (damageInfo.knockbackForce <= 0f || multiplier <= 0f)
            {
                return;
            }

            Vector3 knockbackDir = damageInfo.attacker != null
                ? transform.position - damageInfo.attacker.transform.position
                : -transform.forward;
            knockbackDir.y = 0f;

            if (knockbackDir.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            knockbackDir.Normalize();
            float force = damageInfo.knockbackForce * multiplier;

            if (rb != null && !rb.isKinematic)
            {
                rb.AddForce(knockbackDir * force, ForceMode.Impulse);
            }
            else
            {
                transform.Translate(knockbackDir * (force * 0.1f), Space.World);
            }
        }

        private void CancelActiveCombat()
        {
            if (activeAttack != null)
            {
                activeAttack.Cancel(attackContext);
                activeAttack = null;
            }

            if (telegraphSpawner != null)
            {
                telegraphSpawner.CancelAll();
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void HandleDebugHotkeys()
        {
            if (Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.f2Key.wasPressedThisFrame)
            {
                DebugSkipToPhase(CindakuPhase.Phase2);
            }
            else if (Keyboard.current.f3Key.wasPressedThisFrame)
            {
                DebugSkipToPhase(CindakuPhase.Phase3);
            }
            else if (Keyboard.current.f4Key.wasPressedThisFrame)
            {
                DebugSkipToPhase(CindakuPhase.FinalStandoff);
            }
        }
#endif
    }
}
