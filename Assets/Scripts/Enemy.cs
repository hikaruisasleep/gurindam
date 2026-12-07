using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Enemy : MonoBehaviour, IDamageable
{
    [Header("Stats")]
    public float maxHealth = 50f;
    [SerializeField] private float currentHealth;
    public float CurrentHealth => currentHealth;
    public float contactDamage = 10f;

    [Header("Visual Feedback")]
    public Renderer modelRenderer;
    public Color hitColor = Color.red;
    private Color originalColor;
    public float flashDuration = 0.15f;

    [Header("Simple Chase AI")]
    [SerializeField] private float speed = 3.0f;
    [SerializeField] private float stoppingDistance = 0f; // 0 for melee, 8 for ranged
    [SerializeField] private float retreatDistance = 0f;  // 0 for melee, 4 for ranged
    private Transform playerXf;
    private Rigidbody rb;
    private float knockbackTimer = 0f;
    public float knockbackDuration = 0.2f;

    [Header("Ranged Attack")]
    public HurtboxEnemy projectilePrefab;
    public Transform firePoint;
    public float attackRange = 10f;
    public float attackCooldown = 2.5f;
    private float attackTimer = 0f;

    void Start()
    {
        currentHealth = maxHealth;
        attackTimer = attackCooldown;
        rb = GetComponent<Rigidbody>();
        if (modelRenderer != null)
            originalColor = modelRenderer.material.color;
        Player player = FindFirstObjectByType<Player>();
        if (player != null)
        {
            playerXf = player.transform;
        }
    }

    // 2. Implement the TakeDamage method required by the IDamageable interface
    public void TakeDamage(DamageInfo damageInfo)
    {
        currentHealth -= damageInfo.damage;
        Debug.Log($"{gameObject.name} took {damageInfo.damage} damage from {damageInfo.attacker.name}! HP: {currentHealth}/{maxHealth}");

        FlashRed();

        // Apply physics knockback & suspend AI movement
        if (rb != null && damageInfo.knockbackForce > 0f)
        {
            rb.linearVelocity = Vector3.zero; // Clear existing movement
            rb.AddForce(damageInfo.hitDirection.normalized * damageInfo.knockbackForce, ForceMode.Impulse);
            knockbackTimer = knockbackDuration;
        }

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void FlashRed()
    {
        if (modelRenderer != null)
        {
            modelRenderer.material.color = hitColor;
            Invoke(nameof(ResetColor), flashDuration);
        }
    }

    private void ResetColor()
    {
        if (modelRenderer != null)
        {
            modelRenderer.material.color = originalColor;
        }
    }

    private void Die()
    {
        Debug.Log($"{gameObject.name} has died!");

        // Trigger death animations, spawn loot, or spawn particles here...

        Destroy(gameObject);
    }

    void Update()
    {
        // Decrement knockback suspension timer
        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.deltaTime;
            return;
        }

        if (projectilePrefab != null && playerXf != null)
        {
            Vector3 toPlayer = playerXf.position - transform.position;
            toPlayer.y = 0f;

            if (toPlayer.magnitude <= attackRange)
            {
                attackTimer -= Time.deltaTime;
                if (attackTimer <= 0f)
                {
                    ShootRanged(toPlayer.normalized);
                    attackTimer = attackCooldown;
                }
            }
        }
    }

    private void ShootRanged(Vector3 fireDir)
    {
        if (fireDir == Vector3.zero) fireDir = transform.forward;

        Vector3 spawnPos = firePoint != null
            ? firePoint.position
            : transform.position + Vector3.up * 1f + fireDir * 0.8f;

        HurtboxEnemy projectile = Instantiate(projectilePrefab, spawnPos, Quaternion.LookRotation(fireDir));
        projectile.Initialize(gameObject, fireDir);
    }

    void FixedUpdate()
    {
        // Suspend movement logic while taking knockback
        if (knockbackTimer > 0f) return;

        if (playerXf != null)
        {
            Vector3 toPlayer = playerXf.position - transform.position;
            toPlayer.y = 0;
            float distance = toPlayer.magnitude;
            Vector3 direction = distance > 0.001f ? toPlayer / distance : Vector3.zero;

            if (direction.sqrMagnitude > 0.001f)
            {
                // Always rotate to face the player
                transform.rotation = Quaternion.LookRotation(direction);
                if (distance > stoppingDistance)
                {
                    Vector3 targetVelocity = direction * speed;
                    rb.linearVelocity = new Vector3(targetVelocity.x, rb.linearVelocity.y, targetVelocity.z);
                }
                else if (distance < retreatDistance)
                {
                    Vector3 targetVelocity = -direction * speed;
                    rb.linearVelocity = new Vector3(targetVelocity.x, rb.linearVelocity.y, targetVelocity.z);
                }
                else
                {
                    rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                }
            }
            else
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            }
        }
        else
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }
    }
}