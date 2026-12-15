using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Thin coordinator / facade for the modular Player components.
/// Preserves external APIs (IDamageable, health/damage events, animation state properties) and drives deterministic update order.
/// </summary>
public class Player : MonoBehaviour, IDamageable
{
    public Rigidbody rb;

    [Header("Modular Components")]
    [SerializeField] private PlayerInputHandler inputHandler;
    [SerializeField] private PlayerGroundSuspension groundSuspension;
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private PlayerDash dash;
    [SerializeField] private PlayerAutoTargeting autoTargeting;
    [SerializeField] private PlayerMeleeCombat meleeCombat;
    [SerializeField] private PlayerRangedCombat rangedCombat;
    [SerializeField] private PlayerHealth health;
    [SerializeField] private PlayerAnimatorController animatorController;
    [SerializeField] private PlayerWeaponAttachment weaponAttachment;
    [SerializeField] private PlayerBlowback blowback;
    [SerializeField] private Gurindam.Boons.PlayerBoonRuntime boonRuntime;

    [Header("Player Events")]
    public UnityEvent onTakeDamage;
    public UnityEvent onDeath;

    public event Action<float, float> onHealthChanged;

    public Hurtbox rangedAttackPrefab => rangedCombat != null ? rangedCombat.rangedAttackPrefab : null;
    public float maxHealth => health != null ? health.maxHealth : 100f;
    public float HealthPercent => health != null ? health.HealthPercent : 0f;

    public bool isWalking => animatorController != null && animatorController.isWalking;
    public bool isDashing => animatorController != null && animatorController.isDashing;
    public bool isMeleeAttack1 => animatorController != null && animatorController.isMeleeAttack1;
    public bool isMeleeAttack2 => animatorController != null && animatorController.isMeleeAttack2;
    public bool isMeleeAttack3 => animatorController != null && animatorController.isMeleeAttack3;
    public bool isChargingAttack => animatorController != null && animatorController.isChargingAttack;
    public bool chargeAttackRelease => animatorController != null && animatorController.chargeAttackRelease;
    public int meleeAttackStage => animatorController != null ? animatorController.meleeAttackStage : 0;
    public bool isMeleeAttack => animatorController != null && animatorController.isMeleeAttack;
    public PlayerBlowbackState BlowbackState => blowback != null ? blowback.CurrentState : PlayerBlowbackState.None;
    public bool IsInBlowback => blowback != null && blowback.IsActive;
    public bool IsDead => health != null && health.IsDead;

    private Transform mainCamera;
    private bool eventsBound;

    private void Awake()
    {
        ResolveComponents();
    }

    private void ResolveComponents()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        if (inputHandler == null) inputHandler = GetComponent<PlayerInputHandler>();
        if (groundSuspension == null) groundSuspension = GetComponent<PlayerGroundSuspension>();
        if (movement == null) movement = GetComponent<PlayerMovement>();
        if (dash == null) dash = GetComponent<PlayerDash>();
        if (autoTargeting == null) autoTargeting = GetComponent<PlayerAutoTargeting>();
        if (meleeCombat == null) meleeCombat = GetComponent<PlayerMeleeCombat>();
        if (rangedCombat == null) rangedCombat = GetComponent<PlayerRangedCombat>();
        if (health == null) health = GetComponent<PlayerHealth>();
        if (animatorController == null) animatorController = GetComponent<PlayerAnimatorController>();
        if (weaponAttachment == null) weaponAttachment = GetComponent<PlayerWeaponAttachment>();
        if (blowback == null) blowback = GetComponent<PlayerBlowback>();
        if (blowback == null) blowback = gameObject.AddComponent<PlayerBlowback>();
        if (boonRuntime == null) boonRuntime = GetComponent<Gurindam.Boons.PlayerBoonRuntime>();
        if (boonRuntime == null) boonRuntime = gameObject.AddComponent<Gurindam.Boons.PlayerBoonRuntime>();
    }

    private void Start()
    {
        ResolveComponents();
        mainCamera = Camera.main != null ? Camera.main.transform : null;

        BindHealthEvents();

        inputHandler?.Initialize();
        blowback?.Initialize();
        health?.Initialize(
            () => (dash != null && dash.IsDashActive(Time.time)) || (blowback != null && blowback.IsInvulnerable),
            () => SetControlsEnabled(false),
            HandleBlowbackDamage);
        rangedCombat?.Initialize();
        groundSuspension?.Initialize();
        movement?.Initialize(mainCamera);
        dash?.Initialize();
        animatorController?.Initialize();
        weaponAttachment?.Initialize(animatorController);
        boonRuntime?.Initialize(health);

        BindBlowbackEvents();
    }

    private void OnDestroy()
    {
        if (eventsBound && health != null)
        {
            health.onHealthChanged -= HandleHealthChanged;
            health.onTakeDamage.RemoveListener(HandleTakeDamage);
            health.onDeath.RemoveListener(HandleDeath);
            eventsBound = false;
        }
        UnbindBlowbackEvents();
    }

    private void BindHealthEvents()
    {
        if (eventsBound || health == null) return;
        health.onHealthChanged += HandleHealthChanged;
        health.onTakeDamage.AddListener(HandleTakeDamage);
        health.onDeath.AddListener(HandleDeath);
        eventsBound = true;
    }

    private void HandleHealthChanged(float current, float max) => onHealthChanged?.Invoke(current, max);
    private void HandleTakeDamage() => onTakeDamage?.Invoke();
    private void HandleDeath()
    {
        rangedCombat?.CancelAiming(animatorController, "Ranged attack cancelled: player died.");
        blowback?.ResetState();
        meleeCombat?.StopActiveSlashVfx();
        weaponAttachment?.HideImmediate();
        animatorController?.TriggerDeath();
        onDeath?.Invoke();

        PlayerDeathHandler deathHandler = FindFirstObjectByType<PlayerDeathHandler>();
        deathHandler?.OnPlayerDeath();
    }

    private void BindBlowbackEvents()
    {
        if (blowback == null) return;
        blowback.OnStateChanged -= HandleBlowbackStateChanged;
        blowback.OnStateChanged += HandleBlowbackStateChanged;
        blowback.OnLaunched -= HandleBlowbackLaunched;
        blowback.OnLaunched += HandleBlowbackLaunched;
        blowback.OnUkemiTriggered -= HandleUkemiTriggered;
        blowback.OnUkemiTriggered += HandleUkemiTriggered;
    }

    private void UnbindBlowbackEvents()
    {
        if (blowback == null) return;
        blowback.OnStateChanged -= HandleBlowbackStateChanged;
        blowback.OnLaunched -= HandleBlowbackLaunched;
        blowback.OnUkemiTriggered -= HandleUkemiTriggered;
    }

    private void HandleBlowbackStateChanged(PlayerBlowbackState state)
    {
        animatorController?.SetBlowbackState(state);

        if (state == PlayerBlowbackState.Launch)
        {
            dash?.GrantBlowbackBonusDash();
        }
        else if (state == PlayerBlowbackState.Getup || state == PlayerBlowbackState.None)
        {
            dash?.ClearBlowbackBonusDash();
        }
    }

    private void HandleBlowbackLaunched(Vector3 _, float __)
    {
        rangedCombat?.CancelAiming(animatorController, "Ranged attack cancelled: player blown back.");
    }

    private void HandleUkemiTriggered()
    {
        animatorController?.TriggerUkemi();
    }

    private void HandleBlowbackDamage(DamageInfo damageInfo)
    {
        blowback?.EvaluateDamageHit(damageInfo.damage, damageInfo.hitDirection, damageInfo.knockbackForce, Time.time);
    }

    public void TriggerBlowback(Vector3 direction, float force)
    {
        blowback?.TriggerBlowback(direction, force);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || IsDead) return;

        if (Gurindam.Dialogue.DialogueManager.Instance != null &&
            Gurindam.Dialogue.DialogueManager.Instance.LastDialogueEndedFrame == Time.frameCount)
        {
            inputHandler?.ConsumeAttackRequest();
            inputHandler?.ConsumeDashRequest();
            return;
        }

        float currentTime = Time.time;

        dash?.TickCooldowns(currentTime);
        inputHandler?.TickInput(currentTime);

        if (meleeCombat != null && inputHandler != null)
        {
            meleeCombat.TickComboReset(currentTime, inputHandler.LastAttackInputTime);
            inputHandler.ClearExpiredAttackBuffer(currentTime, meleeCombat.inputBufferWindow);
        }

        if (rangedCombat != null && inputHandler != null && !IsInBlowback)
        {
            rangedCombat.TickRanged(
                inputHandler.ControlsEnabled,
                inputHandler.WasAltAttackPressedThisFrame,
                inputHandler.IsAltAttackPressed,
                inputHandler.GetMouseWorldPosition(transform),
                currentTime,
                Time.deltaTime,
                animatorController);
        }

        health?.TickIframes(Time.deltaTime, currentTime);
        blowback?.PruneExpiredMinorHits(currentTime);
        boonRuntime?.Tick(Time.deltaTime);
    }

    private void FixedUpdate()
    {
        if (Time.timeScale <= 0f || IsDead) return;

        float currentTime = Time.time;
        bool isDashActive = dash != null && dash.IsDashActive(currentTime);
        bool isBlowbackLaunching = blowback != null && blowback.IsLaunching;

        groundSuspension?.FixedTickSuspension(isDashActive, isBlowbackLaunching);
        dash?.UpdateCollisionPhasing(currentTime);
        dash?.TickDashTrample(currentTime);

        Vector2 moveValue = inputHandler != null ? inputHandler.ReadMoveInput() : Vector2.zero;
        Vector3 moveInput = movement != null ? movement.ComputeCameraRelativeMoveInput(moveValue) : Vector3.zero;

        if (blowback != null && blowback.IsActive)
        {
            bool dashRequested = inputHandler != null && inputHandler.ConsumeDashRequest();
            inputHandler?.ConsumeAttackRequest();
            bool isGrounded = groundSuspension == null || groundSuspension.IsGrounded;

            blowback.FixedTick(Time.fixedDeltaTime, isGrounded, dashRequested, moveInput, currentTime, ukemiDir =>
            {
                dash?.ExecuteUkemiDash(ukemiDir, currentTime, () =>
                {
                    rangedCombat?.CancelAiming(animatorController, "Ranged attack cancelled: ukemi dash.");
                    animatorController?.TriggerDash();
                    boonRuntime?.RegisterDashExecuted();
                });
            });

            animatorController?.SetWalking(false);
            animatorController?.SetDashing(dash != null && dash.IsDashActive(currentTime));
            return;
        }

        bool isAimingRanged = rangedCombat != null && rangedCombat.IsAimingRanged;
        bool hasActiveHurtbox = meleeCombat != null && meleeCombat.HasActiveHurtbox;

        if (movement != null)
        {
            float speedMult = rangedCombat != null ? rangedCombat.rangedAimSpeedMultiplier : 0.4f;
            float decelMult = rangedCombat != null ? rangedCombat.rangedAimDecelMultiplier : 0.3f;
            movement.FixedTickMovement(moveInput, isAimingRanged, speedMult, decelMult, hasActiveHurtbox, Time.fixedDeltaTime);
        }

        bool isMoving = movement != null && movement.IsMoving;
        bool dashingNow = isDashActive;
        bool walkingNow = isMoving && !dashingNow;

        animatorController?.SetWalking(walkingNow);
        animatorController?.SetDashing(dashingNow);

        if (dash != null && inputHandler != null)
        {
            bool dashRequested = inputHandler.ConsumeDashRequest();
            Vector3 dashDirection = moveInput != Vector3.zero ? moveInput : transform.forward;
            dash.TryExecuteDash(dashRequested, isMoving, dashDirection, currentTime, () =>
            {
                rangedCombat?.CancelAiming(animatorController, "Ranged attack cancelled: player dashed.");
                animatorController?.TriggerDash();
                boonRuntime?.RegisterDashExecuted();
            });
        }

        if (meleeCombat != null && inputHandler != null)
        {
            meleeCombat.FixedTickMelee(
                inputHandler.AttackRequested,
                inputHandler.ConsumeAttackRequest,
                moveInput,
                GetAutoTarget,
                animatorController,
                currentTime);
        }
    }

    private void LateUpdate()
    {
        animatorController?.LateTick();
    }

    public Transform GetAutoTarget(Vector3 moveInput)
    {
        if (autoTargeting == null) return null;
        Vector3 mouseWorldPos = inputHandler != null
            ? inputHandler.GetMouseWorldPosition(transform)
            : transform.position + transform.forward;
        return autoTargeting.GetAutoTarget(moveInput, mouseWorldPos);
    }

    public void TakeDamage(DamageInfo damageInfo)
    {
        health?.TakeDamage(damageInfo);
    }

    public void SetControlsEnabled(bool enabledState)
    {
        inputHandler?.SetControlsEnabled(enabledState);
    }

    /// <summary>
    /// Cancels active ranged aiming, stops melee slash VFX, clears buffered combat inputs,
    /// and halts horizontal velocity/walking animation when opening a modal such as hub dialogue.
    /// </summary>
    public void CancelActiveCombatForModal()
    {
        rangedCombat?.CancelAiming(animatorController, "Ranged attack cancelled: modal opened.");
        meleeCombat?.StopActiveSlashVfx();
        inputHandler?.ConsumeAttackRequest();
        inputHandler?.ConsumeDashRequest();
        animatorController?.SetWalking(false);

        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }
    }
}
