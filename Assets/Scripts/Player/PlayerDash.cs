using System;
using System.Collections.Generic;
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

    [Header("Dash Trample")]
    [SerializeField] private float trampleRadius = 1.25f;

    private readonly Collider[] trampleBuffer = new Collider[16];
    private readonly HashSet<IDamageable> trampledThisDash = new HashSet<IDamageable>();
    private bool hasBlowbackBonusDash;

    public bool CanDash => canDash;
    public float DashCooldownTimer => dashCooldownTimer;
    public int DashesUsed => dashesUsed;
    public bool HasBlowbackBonusDash => hasBlowbackBonusDash;

    public void GrantBlowbackBonusDash()
    {
        hasBlowbackBonusDash = true;
    }

    public void ClearBlowbackBonusDash()
    {
        hasBlowbackBonusDash = false;
    }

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
        SetLayerMaskCollisionIgnore(gameObject.layer, enemyLayer, isDashActive);
        SetLayerMaskCollisionIgnore(gameObject.layer, ObjectPhasingLayer, isDashActive);
    }

    private void OnDisable()
    {
        ResetCollisionPhasing();
    }

    private void OnDestroy()
    {
        ResetCollisionPhasing();
    }

    private void ResetCollisionPhasing()
    {
        SetLayerMaskCollisionIgnore(gameObject.layer, enemyLayer, false);
        SetLayerMaskCollisionIgnore(gameObject.layer, ObjectPhasingLayer, false);
    }

    private static void SetLayerMaskCollisionIgnore(int sourceLayer, LayerMask mask, bool ignore)
    {
        int maskValue = mask.value;
        if (maskValue == 0) return;

        for (int i = 0; i < 32; i++)
        {
            if (((1 << i) & maskValue) != 0)
            {
                Physics.IgnoreLayerCollision(sourceLayer, i, ignore);
            }
        }
    }

    public bool TryExecuteDash(bool dashRequested, bool isMoving, Vector3 dashDirection, float currentTime, Action onDashExecuted = null)
    {
        int maxDashes = (doubleDash ? 2 : 1) + Gurindam.Boons.BoonStatModifiers.GetExtraDashCharges();
        bool hasChargeAvailable = dashesUsed < maxDashes;
        bool useBonusDash = hasBlowbackBonusDash;
        canDash = (hasChargeAvailable || dashCooldownTimer <= 0f || useBonusDash) && isMoving;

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
        trampledThisDash.Clear();
        onDashExecuted?.Invoke();

        if (useBonusDash)
        {
            hasBlowbackBonusDash = false;
            return true;
        }

        if (dashesUsed >= maxDashes && dashCooldownTimer <= 0f)
        {
            dashesUsed = 0;
        }

        dashesUsed++;
        if (dashesUsed == 1)
        {
            firstDashTime = currentTime;
        }

        if (dashesUsed >= maxDashes)
        {
            cooldownStartTime = currentTime;
        }

        return true;
    }

    /// <summary>
    /// Executes an immediate Ukemi recovery dash without requiring prior movement or consuming a normal dash charge.
    /// </summary>
    public void ExecuteUkemiDash(Vector3 dashDirection, float currentTime, Action onDashExecuted = null)
    {
        hasBlowbackBonusDash = false;
        Vector3 dir = dashDirection;
        dir.y = 0f;
        if (dir.sqrMagnitude <= 0.0001f)
        {
            dir = transform.forward;
            dir.y = 0f;
        }
        if (dir.sqrMagnitude <= 0.0001f)
        {
            dir = Vector3.forward;
        }
        dir.Normalize();

        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.AddForce(dir * dashForce, ForceMode.Impulse);
        }

        transform.rotation = Quaternion.LookRotation(dir);
        lastDashTime = currentTime;
        trampledThisDash.Clear();
        onDashExecuted?.Invoke();
    }

    public void TickDashTrample(float currentTime)
    {
        if (!IsDashActive(currentTime) || !Gurindam.Boons.BoonStatModifiers.HasDashTrample())
        {
            return;
        }

        float trampleDamage = Gurindam.Boons.BoonStatModifiers.GetDashTrampleDamage();
        int count = Physics.OverlapSphereNonAlloc(transform.position, trampleRadius, trampleBuffer, enemyLayer);
        for (int i = 0; i < count; i++)
        {
            Collider col = trampleBuffer[i];
            if (col == null) continue;

            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target == null || trampledThisDash.Contains(target) || ReferenceEquals(target, gameObject)) continue;

            Component targetComp = target as Component;
            if (targetComp != null && targetComp.gameObject == gameObject) continue;

            trampledThisDash.Add(target);
            DamageInfo info = new DamageInfo
            {
                damage = trampleDamage,
                knockbackForce = 2f,
                hitDirection = transform.forward,
                attacker = gameObject
            };
            target.TakeDamage(info);
        }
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
        return -1;
    }
}
