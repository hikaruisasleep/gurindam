using System;
using System.Collections.Generic;
using Gurindam.Boons;
using Gurindam.Boss.Cindaku;
using UnityEngine;

public enum HurtboxAttackType
{
    Melee,
    Ranged,
    Other
}

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class Hurtbox : MonoBehaviour
{
    [Header("Damage Stats")]
    public float damage = 10f;
    public float knockbackForce = 5f;
    public float lifetime = 0.5f;
    public float speed = 5f;

    [Header("Targeting")]
    [Tooltip("Which layers should this hurtbox damage?")]
    public LayerMask targetMask;

    private static readonly Collider[] aoeOverlapBuffer = new Collider[24];

    private Vector3 moveDirection;
    private GameObject attacker;
    private PlayerBoonRuntime boonRuntime;
    private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();

    private HurtboxAttackType attackType = HurtboxAttackType.Other;
    private bool isComboFinisher;
    private int remainingPierces;
    private bool finisherAoETriggered;
    private bool consumed;
    private Collider cachedCollider;
    private Action<int> onFinishedWithHitCount;

    public HurtboxAttackType AttackType => attackType;

    private void Awake()
    {
        // Get or add Rigidbody at runtime to isolate collision events from the Player's Rigidbody
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        rb.isKinematic = true;
        rb.useGravity = false;
        cachedCollider = GetComponent<Collider>();
    }

    public void ConfigureAttack(HurtboxAttackType type, bool comboFinisher = false, Action<int> finishedCallback = null)
    {
        attackType = type;
        isComboFinisher = comboFinisher;
        onFinishedWithHitCount = finishedCallback;
    }

    // Call this immediately after instantiating to configure the hurtbox
    public void Initialize(GameObject attacker, Vector3 direction)
    {
        this.attacker = attacker;
        this.moveDirection = direction.normalized;
        this.boonRuntime = attacker != null ? attacker.GetComponent<PlayerBoonRuntime>() : null;
        this.consumed = false;

        if (attackType == HurtboxAttackType.Ranged)
        {
            speed *= BoonStatModifiers.GetProjectileSpeedMultiplier();
            remainingPierces = BoonStatModifiers.GetRangedPierceCount();
        }
        else if (attackType == HurtboxAttackType.Melee)
        {
            float attackSpeedMult = BoonStatModifiers.GetAttackSpeedMultiplier();
            if (attackSpeedMult > 0f)
            {
                lifetime /= attackSpeedMult;
            }
        }

        // Auto-destruct after its lifetime expires
        Destroy(gameObject, lifetime);
    }

    private void OnDestroy()
    {
        onFinishedWithHitCount?.Invoke(hitTargets.Count);
    }

    void Update()
    {
        // Move the hurtbox forward
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (consumed) return;

        if (attacker != null && (other.gameObject == attacker || other.transform.IsChildOf(attacker.transform)))
        {
            return;
        }

        // Check if the hit object is in the target mask
        if (((1 << other.gameObject.layer) & targetMask) != 0)
        {
            // Find the damageable component (either on this object or its parent)
            IDamageable damageable = other.GetComponentInParent<IDamageable>();

            if (damageable != null && !hitTargets.Contains(damageable))
            {
                hitTargets.Add(damageable); // Prevent double-hitting this entity

                float finalDamage = ComputeModifiedDamage(damageable, out bool isCrit);

                DamageInfo info = new DamageInfo
                {
                    damage = finalDamage,
                    knockbackForce = this.knockbackForce,
                    hitDirection = this.moveDirection,
                    attacker = this.attacker,
                    isCritical = isCrit,
                    stunDuration = attackType == HurtboxAttackType.Melee ? BoonStatModifiers.GetMeleeStunDuration() : 0f,
                    slowDuration = attackType == HurtboxAttackType.Ranged ? BoonStatModifiers.GetRangedSlowDuration() : 0f,
                    slowMultiplier = attackType == HurtboxAttackType.Ranged ? BoonStatModifiers.GetRangedSlowMultiplier() : 1f,
                    isRanged = attackType == HurtboxAttackType.Ranged
                };
                damageable.TakeDamage(info);
                boonRuntime?.RegisterHitLanded();

                if (attackType == HurtboxAttackType.Melee &&
                    isComboFinisher &&
                    !finisherAoETriggered &&
                    BoonStatModifiers.HasComboFinisherAoE())
                {
                    finisherAoETriggered = true;
                    TriggerFinisherAoE(other.transform.position, finalDamage * BoonStatModifiers.GetComboFinisherAoEDamageMultiplier());
                }

                if (attackType == HurtboxAttackType.Ranged)
                {
                    if (remainingPierces > 0)
                    {
                        remainingPierces--;
                    }
                    else
                    {
                        consumed = true;
                        if (cachedCollider == null)
                        {
                            cachedCollider = GetComponent<Collider>();
                        }
                        if (cachedCollider != null)
                        {
                            cachedCollider.enabled = false;
                        }
                        Destroy(gameObject);
                    }
                }
            }
        }
    }

    private float ComputeModifiedDamage(IDamageable damageable, out bool isCrit)
    {
        float finalDamage = this.damage;

        if (attackType == HurtboxAttackType.Melee)
        {
            finalDamage *= BoonStatModifiers.GetMeleeDamageMultiplier();
        }
        else if (attackType == HurtboxAttackType.Ranged)
        {
            finalDamage *= BoonStatModifiers.GetRangedDamageMultiplier();
        }

        if (boonRuntime != null)
        {
            finalDamage *= boonRuntime.GetTransientDamageMultiplier();
        }

        // Backstab (Bunga Purnama)
        Component targetComp = damageable as Component;
        if (targetComp != null)
        {
            Vector3 targetForward = targetComp.transform.forward;
            targetForward.y = 0f;
            Vector3 attackDir = moveDirection;
            attackDir.y = 0f;
            if (targetForward.sqrMagnitude > 0.001f && attackDir.sqrMagnitude > 0.001f &&
                Vector3.Dot(targetForward.normalized, attackDir.normalized) > 0.35f)
            {
                finalDamage *= BoonStatModifiers.GetBackstabDamageMultiplier();
            }
        }

        // Crit (Kemuning Emas)
        bool isStaggered = (damageable is Enemy enemy && enemy.IsStaggered) ||
                           (damageable is CindakuHealth boss && boss.IsStaggered);
        float critChance = BoonStatModifiers.GetCritChanceBonus() + (isStaggered ? BoonStatModifiers.GetStaggeredCritChanceBonus() : 0f);
        float critMult = BoonStatModifiers.GetCritDamageMultiplier() + (isStaggered ? BoonStatModifiers.GetStaggeredCritDamageBonus() : 0f);
        isCrit = critChance > 0f && UnityEngine.Random.value < critChance;
        if (isCrit)
        {
            finalDamage *= critMult;
        }

        return finalDamage;
    }

    private void TriggerFinisherAoE(Vector3 origin, float aoeDamage)
    {
        float radius = BoonStatModifiers.GetComboFinisherAoERadius();
        int count = Physics.OverlapSphereNonAlloc(origin, radius, aoeOverlapBuffer, targetMask);
        for (int i = 0; i < count; i++)
        {
            Collider col = aoeOverlapBuffer[i];
            if (col == null) continue;
            if (attacker != null && (col.gameObject == attacker || col.transform.IsChildOf(attacker.transform))) continue;

            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target == null || hitTargets.Contains(target)) continue;

            hitTargets.Add(target);
            DamageInfo aoeInfo = new DamageInfo
            {
                damage = aoeDamage,
                knockbackForce = this.knockbackForce * 0.5f,
                hitDirection = (col.transform.position - origin).normalized,
                attacker = this.attacker,
                stunDuration = BoonStatModifiers.GetMeleeStunDuration()
            };
            target.TakeDamage(aoeInfo);
        }
    }
}
