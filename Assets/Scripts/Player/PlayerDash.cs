using System;
using UnityEngine;

/// <summary>
/// Manages Player dash execution, single/double dash charges, cooldowns, invincibility window, and layer phasing.
/// </summary>
public class PlayerDash : MonoBehaviour
{
    public Rigidbody rb;

    [Header("Dash")]
    public float dashForce = 35.0f;
    public float dashCooldown = 1.0f;
    [UnityEngine.Serialization.FormerlySerializedAs("dashDuration")]
    public float dashInvincibilityDuration = 0.2f;
    [SerializeField] private float lastDashTime = -99f;
    [SerializeField] private bool canDash = false;
    [SerializeField] private float dashCooldownTimer = 0f;

    [Header("Double Dash Options")]
    public bool doubleDash = false;
    [SerializeField] private int dashesUsed = 0;
    [SerializeField] private float firstDashTime = -99f;
    [SerializeField] private float cooldownStartTime = -99f;

    [Header("Phasing Layers")]
    public LayerMask enemyLayer;
    public LayerMask ObjectPhasingLayer;

    public bool CanDash => canDash;
    public float DashCooldownTimer => dashCooldownTimer;
    public int DashesUsed => dashesUsed;

    public void Initialize()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
    }

    public bool IsDashActive(float currentTime)
    {
        return currentTime - lastDashTime < dashInvincibilityDuration;
    }

    public void TickCooldowns(float currentTime)
    {
        float effectiveCooldown = dashCooldown * Gurindam.Boons.BoonStatModifiers.GetDashCooldownMultiplier();
        dashCooldownTimer = Mathf.Max(0f, effectiveCooldown - (currentTime - cooldownStartTime));

        int maxDashes = (doubleDash ? 2 : 1) + Gurindam.Boons.BoonStatModifiers.GetExtraDashCharges();
        if (dashesUsed >= maxDashes && dashCooldownTimer <= 0f)
        {
            dashesUsed = 0;
        }
        else if (maxDashes > 1 && dashesUsed > 0 && dashesUsed < maxDashes && currentTime - firstDashTime >= effectiveCooldown)
        {
            dashesUsed = 0;
        }
    }

    public void UpdateCollisionPhasing(float currentTime)
    {
        bool isDashActive = IsDashActive(currentTime);
        int enemyLayerIndex = GetLayerFromMask(enemyLayer);
        int objectPhasingIndex = GetLayerFromMask(ObjectPhasingLayer);
        Physics.IgnoreLayerCollision(gameObject.layer, enemyLayerIndex, isDashActive);
        Physics.IgnoreLayerCollision(gameObject.layer, objectPhasingIndex, isDashActive);
    }

    public bool TryExecuteDash(bool dashRequested, bool isMoving, Vector3 dashDirection, float currentTime, Action onDashExecuted = null)
    {
        canDash = (dashCooldownTimer <= 0f) && isMoving;

        if (!dashRequested || !canDash)
        {
            return false;
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.AddForce(dashDirection.normalized * dashForce, ForceMode.Impulse);
        }

        lastDashTime = currentTime;
        onDashExecuted?.Invoke();

        dashesUsed++;
        if (dashesUsed == 1)
        {
            firstDashTime = currentTime;
        }

        int maxDashes = doubleDash ? 2 : 1;
        if (dashesUsed >= maxDashes)
        {
            cooldownStartTime = currentTime;
        }

        return true;
    }

    private static int GetLayerFromMask(LayerMask mask)
    {
        int maskValue = mask.value;
        for (int i = 0; i < 32; i++)
        {
            if (((1 << i) & maskValue) != 0)
            {
                return i;
            }
        }
        return 0;
    }
}
