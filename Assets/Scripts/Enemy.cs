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
    private Transform playerXf;
    private Rigidbody rb;
    private float knockbackTimer = 0f;
    public float knockbackDuration = 0.2f;
    private float stunTimer = 0f;
    private float slowTimer = 0f;
    private float slowMultiplier = 1f;
    private bool isDead = false;

    public bool IsStaggered => stunTimer > 0f || knockbackTimer > 0f;


    void Start()
    {
        currentHealth = maxHealth;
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
        if (isDead) return;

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

        // Apply physics knockback & suspend AI movement
        if (rb != null && damageInfo.knockbackForce > 0f)
        {
            rb.linearVelocity = Vector3.zero; // Clear existing movement
            rb.AddForce(damageInfo.hitDirection.normalized * damageInfo.knockbackForce, ForceMode.Impulse);
            knockbackTimer = knockbackDuration;
        }

        if (currentHealth <= 0f)
        {
            isDead = true;
            Gurindam.Boons.BoonCombatEvents.RaiseEnemyKilled(gameObject, damageInfo.attacker);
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
        }

        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
        }

        if (slowTimer > 0f)
        {
            slowTimer -= Time.deltaTime;
            if (slowTimer <= 0f)
            {
                slowMultiplier = 1f;
            }
        }
    }

    void FixedUpdate()
    {
        // Suspend movement logic while taking knockback
        if (knockbackTimer > 0f) return;

        if (stunTimer > 0f)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        if (playerXf != null)
        {
            Vector3 direction = (playerXf.position - transform.position).normalized;
            direction.y = 0;

            if (direction.sqrMagnitude > 0.001f)
            {
                // Set Rigidbody velocity for movement (retains gravity)
                Vector3 targetVelocity = direction * (speed * slowMultiplier);
                rb.linearVelocity = new Vector3(targetVelocity.x, rb.linearVelocity.y, targetVelocity.z);

                transform.rotation = Quaternion.LookRotation(direction);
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
