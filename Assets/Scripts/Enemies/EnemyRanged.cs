using UnityEngine;

namespace Gurindam.Enemies
{
    /// <summary>
    /// Ranged caster archetype: maintains preferred distance, kites away if crowded,
    /// telegraphs aim, and fires an <see cref="EnemyProjectile"/>.
    /// </summary>
    public class EnemyRanged : Enemy
    {
        [Header("Ranged Settings")]
        [SerializeField] private EnemyProjectile rangedProjectilePrefab;
        [SerializeField] private Transform rangedFirePoint;
        [SerializeField] private float projectileDamage = 10f;
        [SerializeField] private float projectileSpeed = 11f;

        private EnemyProjectile lastSpawnedProjectile;
        public EnemyProjectile LastSpawnedProjectile => lastSpawnedProjectile;

        private void Reset()
        {
            maxHealth = 40f;
            speed = 2.8f;
            attackRange = 11.5f;
            preferredMinRange = 5.5f;
            telegraphDuration = 0.6f;
            attackDuration = 0.15f;
            recoveryDuration = 0.65f;
            attackCooldown = 1.8f;
            attackLungeSpeed = 0f;
            knockbackResistance = 0f;
        }

        protected override void OnExecuteAttack()
        {
            SetRendererColor(telegraphColor);

            if (rangedProjectilePrefab == null)
            {
                return;
            }

            Vector3 spawnPos = rangedFirePoint != null
                ? rangedFirePoint.position
                : transform.position + Vector3.up * 1.0f + lockedAttackDirection * 0.8f;

            EnemyProjectile inst = Instantiate(rangedProjectilePrefab, spawnPos, Quaternion.LookRotation(lockedAttackDirection));
            inst.Initialize(gameObject, lockedAttackDirection, projectileDamage, projectileSpeed);
            lastSpawnedProjectile = inst;
        }

        protected override void TickAttack(float dt)
        {
            desiredHorizontalVelocity = Vector3.zero;
            FaceDirection(lockedAttackDirection);
        }
    }
}
