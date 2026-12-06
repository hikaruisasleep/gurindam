using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Greybox attack hitbox for Cindaku with polarity (parryable vs unparryable).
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
        private bool hasMinFloorY;
        private float minFloorY;

        public bool IsParryable => isParryable;

        private void Awake()
        {
            Rigidbody rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            Collider col = GetComponent<Collider>();
            col.isTrigger = true;

            GameObject spawner = GameObject.Find("Spawner");
            if (spawner != null)
            {
                hasMinFloorY = true;
                minFloorY = spawner.transform.position.y;
            }
        }

        public void Initialize(GameObject attacker, Vector3 direction, BossHitboxData data, Action onParried = null)
        {
            this.attacker = attacker;
            this.moveDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            this.isParryable = data.isParryable;
            this.damage = data.damage;
            this.knockbackForce = data.knockbackForce;
            this.activeDuration = Mathf.Max(0.01f, data.activeDuration);
            this.speed = data.speed;
            this.onParriedCallback = onParried;
            this.hasBeenParried = false;
            this.hitTargets.Clear();

            if (Application.isPlaying)
            {
                Destroy(gameObject, this.activeDuration);
            }
        }

        private void Update()
        {
            if (speed > 0f)
            {
                transform.Translate(moveDirection * (speed * Time.deltaTime), Space.World);
            }

            if (hasMinFloorY && transform.position.y < minFloorY)
            {
                Vector3 pos = transform.position;
                pos.y = minFloorY;
                transform.position = pos;
            }
        }

        /// <summary>
        /// Called by the player's parry collider when it overlaps this hitbox.
        /// Returns true if the parry-break succeeded.
        /// </summary>
        public bool TryParry()
        {
            if (!isParryable || hasBeenParried)
            {
                return false;
            }

            hasBeenParried = true;
            Debug.Log("[BossAttackHitbox] PARRY SUCCESS!");
            onParriedCallback?.Invoke();
            Destroy(gameObject);
            return true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (hasBeenParried)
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
