using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Polarity-aware boss attack hitbox for Cindaku (parryable vs unparryable)
    /// with deterministic lifetime tracking and EditMode-safe cleanup.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public class BossAttackHitbox : MonoBehaviour
    {
        [Header("Polarity & Stats")]
        [SerializeField] private bool isParryable;
        [SerializeField] private float damage = 15f;
        [SerializeField] private float knockbackForce = 6f;
        [SerializeField] private float activeDuration = 0.5f;
        [SerializeField] private float speed = 0f;

        [Header("Targeting")]
        [SerializeField] private LayerMask targetMask;

        private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
        private GameObject attacker;
        private Vector3 moveDirection = Vector3.forward;
        private Action onParriedCallback;
        private bool hasBeenParried;
        private bool hasExpired;
        private float elapsed;
        private bool hasMinFloorY;
        private float minFloorY;

        public bool IsParryable => isParryable;
        public bool IsActive => !hasBeenParried && !hasExpired;

        private void Awake()
        {
            Rigidbody rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            Collider col = GetComponent<Collider>();
            col.isTrigger = true;
        }

        public void Initialize(
            GameObject attacker,
            Vector3 direction,
            BossHitboxData data,
            Action onParried = null,
            float? minFloorY = null)
        {
            this.attacker = attacker;
            moveDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            isParryable = data.isParryable;
            damage = data.damage;
            knockbackForce = data.knockbackForce;
            activeDuration = Mathf.Max(0.01f, data.activeDuration);
            speed = data.speed;
            onParriedCallback = onParried;
            hasBeenParried = false;
            hasExpired = false;
            elapsed = 0f;
            hitTargets.Clear();

            if (minFloorY.HasValue)
            {
                hasMinFloorY = true;
                this.minFloorY = minFloorY.Value;
            }
            else
            {
                hasMinFloorY = false;
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            if (!IsActive || dt <= 0f)
            {
                return;
            }

            if (speed > 0f)
            {
                transform.Translate(moveDirection * (speed * dt), Space.World);
            }

            if (hasMinFloorY && transform.position.y < minFloorY)
            {
                Vector3 pos = transform.position;
                pos.y = minFloorY;
                transform.position = pos;
            }

            elapsed += dt;
            if (elapsed >= activeDuration)
            {
                hasExpired = true;
                CindakuObjectUtility.SafeDestroy(gameObject);
            }
        }

        public void Cancel()
        {
            if (!IsActive)
            {
                return;
            }

            hasExpired = true;
            CindakuObjectUtility.SafeDestroy(gameObject);
        }

        /// <summary>
        /// Called by the player's parry collider or Hurtbox overlap.
        /// Returns true if the parry-break succeeded.
        /// </summary>
        public bool TryParry()
        {
            if (!isParryable || hasBeenParried || hasExpired)
            {
                return false;
            }

            hasBeenParried = true;
            Debug.Log("[BossAttackHitbox] PARRY SUCCESS!");
            onParriedCallback?.Invoke();
            CindakuObjectUtility.SafeDestroy(gameObject);
            return true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsActive || other == null)
            {
                return;
            }

            // A normal player attack (Hurtbox) overlapping a parryable boss hitbox triggers a parry-break.
            if (isParryable && other.GetComponentInParent<Hurtbox>() != null)
            {
                TryParry();
                return;
            }

            if (((1 << other.gameObject.layer) & targetMask) == 0)
            {
                return;
            }

            IDamageable damageable = other.GetComponentInParent<IDamageable>();
            if (damageable == null || hitTargets.Contains(damageable))
            {
                return;
            }

            hitTargets.Add(damageable);
            DamageInfo info = new DamageInfo
            {
                damage = damage,
                knockbackForce = knockbackForce,
                hitDirection = moveDirection,
                attacker = attacker
            };
            damageable.TakeDamage(info);
        }
    }
}
