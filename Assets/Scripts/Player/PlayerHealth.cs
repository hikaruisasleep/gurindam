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
    private Action<DamageInfo> onBlowbackRequested;
    private float baseMaxHealth;
    private bool shieldReady;
    private float shieldRefreshTimer;
    private bool isDead;

    public float CurrentHealth => currentHealth;
    public float HealthPercent => (maxHealth > 0f) ? currentHealth / maxHealth : 0f;
    public bool IsIframeActive => iframeTimer > 0f;
    public bool IsDead => isDead;
    public bool ShieldReady => shieldReady;
    public float ShieldRefreshTimer => shieldRefreshTimer;

    public void Initialize(Func<bool> dashInvincibleCheck, Action disableControlsCallback, Action<DamageInfo> blowbackCallback = null)
    {
        isDashInvincibleCheck = dashInvincibleCheck;
        onDeathDisableControls = disableControlsCallback;
        onBlowbackRequested = blowbackCallback;
        if (rb == null) rb = GetComponent<Rigidbody>();
        baseMaxHealth = maxHealth;
        maxHealth = baseMaxHealth + Gurindam.Boons.BoonStatModifiers.GetMaxHealthBonus();

        if (RunStateManager.TryRestorePlayerHealth(out float savedHealth, out bool savedShieldReady, out float savedShieldRefreshTimer) && savedHealth > 0f)
        {
            currentHealth = Mathf.Clamp(savedHealth, 0f, maxHealth);
            if (Gurindam.Boons.BoonStatModifiers.HasOneHitShield())
            {
                shieldReady = savedShieldReady;
                shieldRefreshTimer = Mathf.Max(0f, savedShieldRefreshTimer);
            }
            else
            {
                shieldReady = false;
                shieldRefreshTimer = 0f;
            }
        }
        else
        {
            currentHealth = maxHealth;
            shieldReady = Gurindam.Boons.BoonStatModifiers.HasOneHitShield();
            shieldRefreshTimer = 0f;
        }

        isDead = false;
        playerRenderers = GetComponentsInChildren<Renderer>();

        if (Gurindam.Boons.BoonManager.Instance != null)
        {
            Gurindam.Boons.BoonManager.Instance.OnBoonGranted -= HandleBoonGranted;
            Gurindam.Boons.BoonManager.Instance.OnBoonsCleared -= HandleBoonsCleared;
            Gurindam.Boons.BoonManager.Instance.OnBoonGranted += HandleBoonGranted;
            Gurindam.Boons.BoonManager.Instance.OnBoonsCleared += HandleBoonsCleared;
        }

        onHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void OnDestroy()
    {
        if (Gurindam.Boons.BoonManager.Instance != null)
        {
            Gurindam.Boons.BoonManager.Instance.OnBoonGranted -= HandleBoonGranted;
            Gurindam.Boons.BoonManager.Instance.OnBoonsCleared -= HandleBoonsCleared;
        }
    }

    private void HandleBoonGranted(Gurindam.Boons.BoonDefinition boon, int stacks)
    {
        float newMax = baseMaxHealth + Gurindam.Boons.BoonStatModifiers.GetMaxHealthBonus();
        if (newMax > maxHealth)
        {
            float delta = newMax - maxHealth;
            maxHealth = newMax;
            currentHealth = Mathf.Min(maxHealth, currentHealth + delta);
            onHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        if (boon != null && boon.BoonId == Gurindam.Boons.BoonId.Tanjung_OneHitShield && stacks == 1)
        {
            shieldReady = true;
            shieldRefreshTimer = 0f;
        }
    }

    private void HandleBoonsCleared()
    {
        maxHealth = baseMaxHealth;
        currentHealth = Mathf.Min(currentHealth, maxHealth);
        shieldReady = false;
        shieldRefreshTimer = 0f;
        onHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TickIframes(float deltaTime, float currentTime)
    {
        if (Gurindam.Boons.BoonStatModifiers.HasOneHitShield() && !shieldReady)
        {
            shieldRefreshTimer -= deltaTime;
            if (shieldRefreshTimer <= 0f)
            {
                shieldReady = true;
            }
        }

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
        if (enemy != null && !enemy.IsDead)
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
        if (currentHealth <= 0f) return;
        if (float.IsNaN(damageInfo.damage) || float.IsInfinity(damageInfo.damage) || damageInfo.damage < 0f) return;

        bool isInvincible = (iframeTimer > 0f) || (isDashInvincibleCheck != null && isDashInvincibleCheck());
        if (isInvincible) return;

        if (Gurindam.Boons.BoonStatModifiers.HasOneHitShield())
        {
            if (shieldReady)
            {
                shieldReady = false;
                shieldRefreshTimer = Gurindam.Boons.BoonStatModifiers.GetShieldRefreshSeconds();
                iframeTimer = iframeDuration;
                Debug.Log("Dewdrop Ward nullified the hit!");
                return;
            }

            // Reset refresh timer if hit while recharging
            shieldRefreshTimer = Gurindam.Boons.BoonStatModifiers.GetShieldRefreshSeconds();
        }

        float finalDamage = damageInfo.damage * Gurindam.Boons.BoonStatModifiers.GetDamageTakenMultiplier();
        currentHealth -= finalDamage;
        currentHealth = Mathf.Max(0f, currentHealth);
        iframeTimer = iframeDuration;

        string attackerName = damageInfo.attacker != null ? damageInfo.attacker.name : "Unknown";
        Debug.Log($"Player took {damageInfo.damage} damage from {attackerName}! HP: {currentHealth}/{maxHealth}");

        onHealthChanged?.Invoke(currentHealth, maxHealth);
        onTakeDamage?.Invoke();

        if (currentHealth > 0f && (finalDamage > 0f || damageInfo.knockbackForce > 0f))
        {
            if (onBlowbackRequested != null)
            {
                DamageInfo resolvedInfo = damageInfo;
                resolvedInfo.damage = finalDamage;
                onBlowbackRequested.Invoke(resolvedInfo);
            }
            else if (rb != null && damageInfo.knockbackForce > 0f)
            {
                rb.linearVelocity = Vector3.zero;
                rb.AddForce(damageInfo.hitDirection.normalized * damageInfo.knockbackForce, ForceMode.Impulse);
            }
        }

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (amount <= 0f || currentHealth <= 0f) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        onHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void Die()
    {
        isDead = true;
        RunStateManager.Instance?.ResetRunState();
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
