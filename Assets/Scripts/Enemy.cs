using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Enemy : MonoBehaviour, IDamageable
{
    public enum EnemyAIState
    {
        Idle,
        Chase,
        Strafe,
        Telegraph,
        Attack,
        Recovery,
        Staggered
    }

    [Header("Stats")]
    public float maxHealth = 50f;
    [SerializeField] private float currentHealth;
    public float CurrentHealth => currentHealth;
    public float contactDamage = 10f;

    [Header("Visual Feedback")]
    public Renderer modelRenderer;
    public Color hitColor = Color.red;
    private Color originalColor;
    private bool hasOriginalColor;
    private MaterialPropertyBlock colorPropertyBlock;
    private static readonly int BaseColorShaderId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorShaderId = Shader.PropertyToID("_Color");
    public float flashDuration = 0.15f;

    [Header("Simple Chase AI")]
    [SerializeField] protected float speed = 3.0f;
    [SerializeField] protected float stoppingDistance = 0f; // 0 for melee, 8 for ranged
    [SerializeField] protected float retreatDistance = 0f;  // 0 for melee, 4 for ranged
    protected Transform playerXf;
    protected Rigidbody rb;
    private float knockbackTimer = 0f;
    public float knockbackDuration = 0.2f;
    private float stunTimer = 0f;
    private float slowTimer = 0f;
    private float slowMultiplier = 1f;
    private bool isDead = false;

    [Header("Combat AI")]
    [SerializeField] protected float detectionRange = 20f;
    [SerializeField] protected float attackRange = 2.2f;
    [SerializeField] protected float preferredMinRange = 0f;
    [SerializeField] protected float telegraphDuration = 0.5f;
    [SerializeField] protected float attackDuration = 0.25f;
    [SerializeField] protected float recoveryDuration = 0.55f;
    [SerializeField] protected float attackCooldown = 1.4f;
    [SerializeField] protected float strafeDuration = 0.7f;
    [SerializeField] protected float strafeSpeedMultiplier = 0.6f;
    [SerializeField] protected float attackLungeSpeed = 7f;
    [SerializeField] protected float attackDamage = 12f;
    [SerializeField] protected float attackHitRadius = 1.8f;
    [SerializeField] protected float attackKnockback = 6f;
    [SerializeField] [Range(0f, 1f)] protected float knockbackResistance = 0f;
    [SerializeField] protected float separationRadius = 1.6f;
    [SerializeField] protected float separationWeight = 1.4f;
    [SerializeField] protected Color telegraphColor = new Color(1f, 0.72f, 0.12f, 1f);

    private static readonly Collider[] separationBuffer = new Collider[16];

    protected EnemyAIState aiState = EnemyAIState.Idle;
    protected float stateTimer = 0f;
    protected float attackCooldownTimer = 0f;
    protected int strafeSign = 1;
    protected Vector3 lockedAttackDirection = Vector3.forward;
    protected Vector3 desiredHorizontalVelocity = Vector3.zero;
    protected bool hitFlashing = false;
    private float hitFlashTimer = 0f;
    private bool attackExecutedThisCycle = false;
    private Player cachedPlayerComp;

    public bool IsStaggered => stunTimer > 0f || knockbackTimer > 0f;
    public EnemyAIState CurrentState => aiState;
    public bool IsDead => isDead;
    public Vector3 LockedAttackDirection => lockedAttackDirection;
    public Vector3 DesiredHorizontalVelocity => desiredHorizontalVelocity;

    protected virtual void Awake()
    {
        EnsureInitialized();
    }

    protected virtual void Start()
    {
        EnsureInitialized();
        if (playerXf == null)
        {
            Player player = FindFirstObjectByType<Player>();
            if (player != null)
            {
                playerXf = player.transform;
            }
        }
    }

    public void EnsureInitialized()
    {
        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }

        if (currentHealth <= 0f && !isDead)
        {
            currentHealth = maxHealth;
        }

        if (modelRenderer != null && !hasOriginalColor && modelRenderer.sharedMaterial != null)
        {
            originalColor = modelRenderer.sharedMaterial.color;
            hasOriginalColor = true;
        }
    }

    public void SetPlayerTarget(Transform target)
    {
        playerXf = target;
    }
    public void TakeDamage(DamageInfo damageInfo)
    {
        if (isDead) return;
        EnsureInitialized();

        currentHealth -= damageInfo.damage;
        string attackerName = damageInfo.attacker != null ? damageInfo.attacker.name : "Unknown";
        Debug.Log($"{gameObject.name} took {damageInfo.damage} damage from {attackerName}! HP: {currentHealth}/{maxHealth}");

        FlashRed();

        if (damageInfo.stunDuration > 0f)
        {
            stunTimer = Mathf.Max(stunTimer, damageInfo.stunDuration);
        }

        if (damageInfo.slowDuration > 0f && damageInfo.slowMultiplier > 0f)
        {
            slowTimer = Mathf.Max(slowTimer, damageInfo.slowDuration);
            slowMultiplier = Mathf.Min(slowMultiplier, damageInfo.slowMultiplier);
        }

        float effectiveKnockback = damageInfo.knockbackForce * (1f - Mathf.Clamp01(knockbackResistance));
        if (rb != null && effectiveKnockback > 0f)
        {
            rb.linearVelocity = Vector3.zero;
            Vector3 dir = damageInfo.hitDirection;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
            {
                rb.AddForce(dir.normalized * effectiveKnockback, ForceMode.Impulse);
            }
            knockbackTimer = knockbackDuration;
        }

        if (stunTimer > 0f || knockbackTimer > 0f)
        {
            EnterStaggeredState();
        }

        if (currentHealth <= 0f)
        {
            isDead = true;
            Gurindam.Boons.BoonCombatEvents.RaiseEnemyKilled(gameObject, damageInfo.attacker);
            Die();
        }
    }

    private void EnterStaggeredState()
    {
        aiState = EnemyAIState.Staggered;
        stateTimer = 0f;
        desiredHorizontalVelocity = Vector3.zero;
        attackExecutedThisCycle = false;
        if (!hitFlashing)
        {
            RestoreOriginalColor();
        }
    }
    private void FlashRed()
    {
        if (modelRenderer != null)
        {
            SetRendererColor(hitColor);
            hitFlashing = true;
            hitFlashTimer = flashDuration;
        }
    }

    protected void RestoreOriginalColor()
    {
        if (modelRenderer != null && hasOriginalColor)
        {
            SetRendererColor(originalColor);
        }
    }

    protected void SetRendererColor(Color color)
    {
        if (modelRenderer == null) return;
        if (Application.isPlaying)
        {
            if (colorPropertyBlock == null)
            {
                colorPropertyBlock = new MaterialPropertyBlock();
            }

            modelRenderer.GetPropertyBlock(colorPropertyBlock);
            Material sharedMat = modelRenderer.sharedMaterial;
            if (sharedMat != null)
            {
                if (sharedMat.HasProperty(BaseColorShaderId))
                {
                    colorPropertyBlock.SetColor(BaseColorShaderId, color);
                }
                if (sharedMat.HasProperty(ColorShaderId))
                {
                    colorPropertyBlock.SetColor(ColorShaderId, color);
                }
            }
            else
            {
                colorPropertyBlock.SetColor(BaseColorShaderId, color);
                colorPropertyBlock.SetColor(ColorShaderId, color);
            }
            modelRenderer.SetPropertyBlock(colorPropertyBlock);
        }
    }
    private void Die()
    {
        Debug.Log($"{gameObject.name} has died!");
        Destroy(gameObject);
    }

    protected virtual void Update()
    {
        TickTimersAndAI(Time.deltaTime);
    }

    public void TickAIForTest(float dt)
    {
        EnsureInitialized();
        TickTimersAndAI(dt);
    }

    private void TickTimersAndAI(float dt)
    {
        if (isDead || dt <= 0f) return;

        if (hitFlashing)
        {
            hitFlashTimer -= dt;
            if (hitFlashTimer <= 0f)
            {
                hitFlashing = false;
                if (aiState == EnemyAIState.Telegraph)
                {
                    SetRendererColor(telegraphColor);
                }
                else
                {
                    RestoreOriginalColor();
                }
            }
        }

        if (knockbackTimer > 0f)
        {
            knockbackTimer = Mathf.Max(0f, knockbackTimer - dt);
        }

        if (stunTimer > 0f)
        {
            stunTimer = Mathf.Max(0f, stunTimer - dt);
        }

        if (slowTimer > 0f)
        {
            slowTimer -= dt;
            if (slowTimer <= 0f)
            {
                slowTimer = 0f;
                slowMultiplier = 1f;
            }
        }

        if (attackCooldownTimer > 0f)
        {
            attackCooldownTimer = Mathf.Max(0f, attackCooldownTimer - dt);
        }

        if (IsStaggered)
        {
            aiState = EnemyAIState.Staggered;
            desiredHorizontalVelocity = Vector3.zero;
            return;
        }

        if (aiState == EnemyAIState.Staggered)
        {
            aiState = EnemyAIState.Chase;
            stateTimer = 0f;
        }

        if (playerXf == null)
        {
            aiState = EnemyAIState.Idle;
            desiredHorizontalVelocity = Vector3.zero;
            return;
        }

        if (cachedPlayerComp == null || cachedPlayerComp.transform != playerXf)
        {
            cachedPlayerComp = playerXf.GetComponent<Player>();
        }
        if (cachedPlayerComp != null && cachedPlayerComp.IsInBlowback)
        {
            if (aiState != EnemyAIState.Idle && !hitFlashing)
            {
                RestoreOriginalColor();
            }
            aiState = EnemyAIState.Idle;
            desiredHorizontalVelocity = Vector3.zero;
            return;
        }

        Vector3 toPlayer = playerXf.position - transform.position;
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude;

        switch (aiState)
        {
            case EnemyAIState.Idle:
                desiredHorizontalVelocity = Vector3.zero;
                if (dist <= detectionRange)
                {
                    aiState = EnemyAIState.Chase;
                    stateTimer = 0f;
                }
                break;

            case EnemyAIState.Chase:
                TickChase(dt, toPlayer, dist);
                break;

            case EnemyAIState.Strafe:
                TickStrafe(dt, toPlayer, dist);
                break;

            case EnemyAIState.Telegraph:
                stateTimer -= dt;
                desiredHorizontalVelocity = Vector3.zero;
                if (stateTimer <= 0f)
                {
                    aiState = EnemyAIState.Attack;
                    stateTimer = attackDuration;
                    attackExecutedThisCycle = false;
                    OnExecuteAttack();
                    attackExecutedThisCycle = true;
                }
                break;

            case EnemyAIState.Attack:
                TickAttack(dt);
                stateTimer -= dt;
                if (stateTimer <= 0f)
                {
                    OnEnterRecovery();
                }
                break;

            case EnemyAIState.Recovery:
                desiredHorizontalVelocity = Vector3.zero;
                stateTimer -= dt;
                if (stateTimer <= 0f)
                {
                    aiState = EnemyAIState.Chase;
                    stateTimer = 0f;
                }
                break;
        }
    }

    protected virtual void TickChase(float dt, Vector3 toPlayer, float dist)
    {
        if (dist > detectionRange * 1.25f)
        {
            aiState = EnemyAIState.Idle;
            desiredHorizontalVelocity = Vector3.zero;
            return;
        }

        float minRetreat = Mathf.Max(preferredMinRange, retreatDistance);
        if (minRetreat > 0f && dist < minRetreat)
        {
            Vector3 away = dist > 0.001f ? -toPlayer.normalized : -transform.forward;
            ApplyDesiredMove(away, speed * slowMultiplier);
            FaceDirection(-away);
            return;
        }

        if (dist <= attackRange)
        {
            if (attackCooldownTimer <= 0f)
            {
                EnterTelegraphState(toPlayer);
                return;
            }

            strafeSign = (GetInstanceID() & 1) == 0 ? 1 : -1;
            aiState = EnemyAIState.Strafe;
            stateTimer = strafeDuration;
            desiredHorizontalVelocity = Vector3.zero;
            return;
        }

        if (stoppingDistance > 0f && dist <= stoppingDistance)
        {
            desiredHorizontalVelocity = Vector3.zero;
            FaceDirection(toPlayer);
            return;
        }

        Vector3 dir = dist > 0.001f ? toPlayer / dist : transform.forward;
        Vector3 combined = (dir + ComputeSeparationVector() * separationWeight).normalized;
        ApplyDesiredMove(combined, speed * slowMultiplier);
        FaceDirection(dir);
    }

    protected virtual void TickStrafe(float dt, Vector3 toPlayer, float dist)
    {
        if (dist > attackRange * 1.35f)
        {
            aiState = EnemyAIState.Chase;
            stateTimer = 0f;
            return;
        }

        if (attackCooldownTimer <= 0f)
        {
            EnterTelegraphState(toPlayer);
            return;
        }

        Vector3 dir = dist > 0.001f ? toPlayer / dist : transform.forward;
        FaceDirection(dir);

        Vector3 moveDir;
        if (preferredMinRange > 0f && dist < preferredMinRange)
        {
            moveDir = (-dir + ComputeSeparationVector() * separationWeight).normalized;
        }
        else
        {
            Vector3 tangent = new Vector3(-dir.z, 0f, dir.x) * strafeSign;
            moveDir = (tangent + ComputeSeparationVector() * separationWeight).normalized;
        }

        ApplyDesiredMove(moveDir, speed * strafeSpeedMultiplier * slowMultiplier);

        stateTimer -= dt;
        if (stateTimer <= 0f)
        {
            aiState = EnemyAIState.Chase;
            stateTimer = 0f;
        }
    }
    protected void EnterTelegraphState(Vector3 toPlayer)
    {
        aiState = EnemyAIState.Telegraph;
        stateTimer = telegraphDuration;
        desiredHorizontalVelocity = Vector3.zero;

        Vector3 dir = toPlayer;
        dir.y = 0f;
        lockedAttackDirection = dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward;
        FaceDirection(lockedAttackDirection);
        OnEnterTelegraph();
    }

    protected virtual void OnEnterTelegraph()
    {
        if (!hitFlashing)
        {
            SetRendererColor(telegraphColor);
        }
    }

    protected virtual void OnExecuteAttack()
    {
        if (!hitFlashing)
        {
            RestoreOriginalColor();
        }

        DealMeleeHitToPlayer(attackDamage, attackHitRadius, attackKnockback);
    }

    protected virtual void TickAttack(float dt)
    {
        ApplyDesiredMove(lockedAttackDirection, attackLungeSpeed * slowMultiplier);
        FaceDirection(lockedAttackDirection);
    }

    protected virtual void OnEnterRecovery()
    {
        aiState = EnemyAIState.Recovery;
        stateTimer = recoveryDuration;
        attackCooldownTimer = attackCooldown;
        desiredHorizontalVelocity = Vector3.zero;
        if (!hitFlashing)
        {
            RestoreOriginalColor();
        }
    }

    protected bool DealMeleeHitToPlayer(float damage, float radius, float knockback)
    {
        if (playerXf == null) return false;

        Vector3 diff = playerXf.position - transform.position;
        diff.y = 0f;
        if (diff.sqrMagnitude > radius * radius)
        {
            return false;
        }

        IDamageable damageable = playerXf.GetComponent<IDamageable>();
        if (damageable == null)
        {
            damageable = playerXf.GetComponentInParent<IDamageable>();
        }

        if (damageable == null) return false;

        Vector3 hitDir = diff.sqrMagnitude > 0.0001f ? diff.normalized : lockedAttackDirection;
        damageable.TakeDamage(new DamageInfo
        {
            damage = damage,
            knockbackForce = knockback,
            hitDirection = hitDir,
            attacker = gameObject
        });
        return true;
    }

    protected void ApplyDesiredMove(Vector3 direction, float moveSpeed)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.0001f)
        {
            desiredHorizontalVelocity = direction.normalized * moveSpeed;
        }
        else
        {
            desiredHorizontalVelocity = Vector3.zero;
        }
    }

    protected void FaceDirection(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direction.normalized);
        }
    }

    protected Vector3 ComputeSeparationVector()
    {
        if (separationRadius <= 0f) return Vector3.zero;

        int count = Physics.OverlapSphereNonAlloc(transform.position, separationRadius, separationBuffer);
        Vector3 push = Vector3.zero;
        for (int i = 0; i < count; i++)
        {
            Collider col = separationBuffer[i];
            if (col == null) continue;
            if (col.transform == transform || col.transform.IsChildOf(transform)) continue;
            if (col.GetComponentInParent<Enemy>() == null) continue;

            Vector3 away = transform.position - col.transform.position;
            away.y = 0f;
            float sqr = away.sqrMagnitude;
            if (sqr > 0.0001f && sqr < separationRadius * separationRadius)
            {
                float dist = Mathf.Sqrt(sqr);
                push += away / (dist * dist);
            }
        }

        return push;
    }

    protected virtual void FixedUpdate()
    {
        if (rb == null) return;

        if (knockbackTimer > 0f) return;

        if (stunTimer > 0f)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        rb.linearVelocity = new Vector3(desiredHorizontalVelocity.x, rb.linearVelocity.y, desiredHorizontalVelocity.z);
    }
}
