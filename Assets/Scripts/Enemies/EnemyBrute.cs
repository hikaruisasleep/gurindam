using UnityEngine;

namespace Gurindam.Enemies
{
    /// <summary>
    /// Heavy bruiser archetype: high HP, strong knockback resistance, slow wind-up,
    /// and a wide radial ground slam with a clear recovery window.
    /// </summary>
    public class EnemyBrute : Enemy
    {
        [Header("Brute Slam Settings")]
        [SerializeField] private float slamRadius = 3.2f;
        [SerializeField] private float slamDamage = 20f;
        [SerializeField] private float slamKnockback = 10f;

        private void Reset()
        {
            maxHealth = 120f;
            speed = 2.1f;
            attackRange = 2.8f;
            preferredMinRange = 0f;
            telegraphDuration = 0.85f;
            attackDuration = 0.25f;
            recoveryDuration = 1.2f;
            attackCooldown = 2.2f;
            attackLungeSpeed = 0f;
            knockbackResistance = 0.65f;
        }

        protected override void OnExecuteAttack()
        {
            if (!hitFlashing)
            {
                RestoreOriginalColor();
            }
            DealMeleeHitToPlayer(slamDamage, slamRadius, slamKnockback);
        }

        protected override void TickAttack(float dt)
        {
            desiredHorizontalVelocity = Vector3.zero;
            FaceDirection(lockedAttackDirection);
        }
    }
}
