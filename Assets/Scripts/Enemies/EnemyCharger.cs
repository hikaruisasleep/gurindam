using UnityEngine;

namespace Gurindam.Enemies
{
    /// <summary>
    /// Rusher archetype: telegraphs a locked lane and charges rapidly across the arena,
    /// leaving a clear recovery window if dodged.
    /// </summary>
    public class EnemyCharger : Enemy
    {
        [Header("Charger Settings")]
        [SerializeField] private float chargeSpeed = 13.5f;
        [SerializeField] private float chargeHitRadius = 1.5f;
        [SerializeField] private float chargeDamage = 15f;
        [SerializeField] private float chargeKnockback = 8f;

        private bool dealtChargeHit;

        private void Reset()
        {
            maxHealth = 60f;
            speed = 3.2f;
            attackRange = 7.5f;
            preferredMinRange = 0f;
            telegraphDuration = 0.65f;
            attackDuration = 0.45f;
            recoveryDuration = 1.1f;
            attackCooldown = 2.0f;
            attackLungeSpeed = 13.5f;
            knockbackResistance = 0.15f;
        }

        protected override void OnEnterTelegraph()
        {
            base.OnEnterTelegraph();
            dealtChargeHit = false;
        }

        protected override void OnExecuteAttack()
        {
            if (modelRenderer != null)
            {
                SetRendererColor(hitColor);
            }
            dealtChargeHit = DealMeleeHitToPlayer(chargeDamage, chargeHitRadius, chargeKnockback);
        }

        protected override void TickAttack(float dt)
        {
            ApplyDesiredMove(lockedAttackDirection, chargeSpeed);
            FaceDirection(lockedAttackDirection);

            if (!dealtChargeHit)
            {
                dealtChargeHit = DealMeleeHitToPlayer(chargeDamage, chargeHitRadius, chargeKnockback);
            }
        }
    }
}
