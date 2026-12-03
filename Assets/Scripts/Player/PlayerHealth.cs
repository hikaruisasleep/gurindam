using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Manages Player health, invincibility frames (i-frames), blink feedback, enemy contact damage, and death.
/// </summary>
public class PlayerHealth : MonoBehaviour, IDamageable
{
    public Rigidbody rb;

    [Header("Player Health & I-Frames")]
    public float maxHealth = 100f;
    [SerializeField] private float currentHealth;
    public float iframeDuration = 1.5f;
    [SerializeField] private float iframeTimer = 0f;
    public float iframeBlinkFrequency = 15f;
    private Renderer[] playerRenderers;

    [Header("Player Events")]
    public UnityEvent onTakeDamage = new UnityEvent();
    public UnityEvent onDeath = new UnityEvent();

    public event Action<float, float> onHealthChanged;

    private Func<bool> isDashInvincibleCheck;
    private Action onDeathDisableControls;

    public float CurrentHealth => currentHealth;
    public float HealthPercent => (maxHealth > 0f) ? currentHealth / maxHealth : 0f;
    public bool IsIframeActive => iframeTimer > 0f;

    public void Initialize(Func<bool> dashInvincibleCheck, Action disableControlsCallback)
    {
        isDashInvincibleCheck = dashInvincibleCheck;
        onDeathDisableControls = disableControlsCallback;
        if (rb == null) rb = GetComponent<Rigidbody>();
        currentHealth = maxHealth;
        playerRenderers = GetComponentsInChildren<Renderer>();

        onHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TickIframes(float deltaTime, float currentTime)
    {
        if (iframeTimer > 0f)
        {
            iframeTimer -= deltaTime;
            bool isBlinkVisible = Mathf.FloorToInt(currentTime * iframeBlinkFrequency) % 2 == 0;
            SetRenderersEnabled(isBlinkVisible);
        }
        else
        {
            SetRenderersEnabled(true);
        }
    }

    private void OnCollisionEnter(Collision collision) { HandleEnemyContact(collision.gameObject); }
    private void OnCollisionStay(Collision collision) { HandleEnemyContact(collision.gameObject); }
    private void OnTriggerEnter(Collider other) { HandleEnemyContact(other.gameObject); }
    private void OnTriggerStay(Collider other) { HandleEnemyContact(other.gameObject); }

    private void HandleEnemyContact(GameObject go)
    {
        Enemy enemy = go.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            Vector3 hitDir = (transform.position - go.transform.position).normalized;
            hitDir.y = 0;

            DamageInfo info = new DamageInfo
            {
                damage = enemy.contactDamage,
                knockbackForce = 5f,
                hitDirection = hitDir,
                attacker = go
            };

            TakeDamage(info);
        }
    }

    public void TakeDamage(DamageInfo damageInfo)
    {
        bool isInvincible = (iframeTimer > 0f) || (isDashInvincibleCheck != null && isDashInvincibleCheck());
        if (isInvincible) return;

        currentHealth -= damageInfo.damage;
        currentHealth = Mathf.Max(0f, currentHealth);
        iframeTimer = iframeDuration;

        string attackerName = damageInfo.attacker != null ? damageInfo.attacker.name : "Unknown";
        Debug.Log($"Player took {damageInfo.damage} damage from {attackerName}! HP: {currentHealth}/{maxHealth}");

        onHealthChanged?.Invoke(currentHealth, maxHealth);
        onTakeDamage?.Invoke();

        if (rb != null && damageInfo.knockbackForce > 0f)
        {
            rb.linearVelocity = Vector3.zero;
            rb.AddForce(damageInfo.hitDirection.normalized * damageInfo.knockbackForce, ForceMode.Impulse);
        }

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        Debug.Log("Player has died!");
        onDeathDisableControls?.Invoke();
        onDeath?.Invoke();
    }

    private void SetRenderersEnabled(bool enabledState)
    {
        if (playerRenderers == null) return;
        for (int i = 0; i < playerRenderers.Length; i++)
        {
            if (playerRenderers[i] != null && playerRenderers[i].enabled != enabledState)
            {
                playerRenderers[i].enabled = enabledState;
            }
        }
    }
}
