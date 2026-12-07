using UnityEngine;

namespace Gurindam.Boons
{
    /// <summary>
    /// Tracks transient per-run player boon state (combo hits, kill damage boost, post-dash boost).
    /// </summary>
    public class PlayerBoonRuntime : MonoBehaviour
    {
        private const float ComboExpireSeconds = 3.5f;

        private PlayerHealth playerHealth;
        private float comboTimer;
        private float killBoostTimer;
        private float postDashBoostTimer;

        public int ActiveComboHits { get; private set; }

        public void Initialize(PlayerHealth health)
        {
            Unsubscribe();
            playerHealth = health;

            BoonCombatEvents.OnEnemyKilled += HandleEnemyKilled;

            if (playerHealth != null)
            {
                playerHealth.onTakeDamage.AddListener(ResetCombo);
                playerHealth.onDeath.AddListener(ResetAll);
            }

            if (BoonManager.Instance != null)
            {
                BoonManager.Instance.OnBoonsCleared += ResetAll;
            }
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        private void Unsubscribe()
        {
            BoonCombatEvents.OnEnemyKilled -= HandleEnemyKilled;

            if (playerHealth != null)
            {
                playerHealth.onTakeDamage.RemoveListener(ResetCombo);
                playerHealth.onDeath.RemoveListener(ResetAll);
            }

            if (BoonManager.Instance != null)
            {
                BoonManager.Instance.OnBoonsCleared -= ResetAll;
            }
        }

        public void Tick(float deltaTime)
        {
            if (ActiveComboHits > 0)
            {
                comboTimer -= deltaTime;
                if (comboTimer <= 0f)
                {
                    ActiveComboHits = 0;
                    comboTimer = 0f;
                }
            }

            if (killBoostTimer > 0f)
            {
                killBoostTimer = Mathf.Max(0f, killBoostTimer - deltaTime);
            }

            if (postDashBoostTimer > 0f)
            {
                postDashBoostTimer = Mathf.Max(0f, postDashBoostTimer - deltaTime);
            }
        }

        public void RegisterHitLanded()
        {
            ActiveComboHits++;
            comboTimer = ComboExpireSeconds;
        }

        public void RegisterDashExecuted()
        {
            if (BoonStatModifiers.GetPostDashDamageBoostBonus() > 0f)
            {
                postDashBoostTimer = BoonStatModifiers.GetPostDashDamageBoostDuration();
            }
        }

        public float GetTransientDamageMultiplier()
        {
            float comboBonus = Mathf.Min(1.0f, ActiveComboHits * BoonStatModifiers.GetComboScalingPerHit());
            float killBonus = killBoostTimer > 0f ? BoonStatModifiers.GetKillDamageBoostBonus() : 0f;
            float dashBonus = postDashBoostTimer > 0f ? BoonStatModifiers.GetPostDashDamageBoostBonus() : 0f;
            return 1f + comboBonus + killBonus + dashBonus;
        }

        private void HandleEnemyKilled(GameObject victim, GameObject killer)
        {
            float healAmount = BoonStatModifiers.GetHealOnKillAmount();
            if (healAmount > 0f)
            {
                playerHealth?.Heal(healAmount);
            }

            if (BoonStatModifiers.GetKillDamageBoostBonus() > 0f)
            {
                killBoostTimer = BoonStatModifiers.GetKillDamageBoostDuration();
            }
        }

        private void ResetCombo()
        {
            ActiveComboHits = 0;
            comboTimer = 0f;
        }

        private void ResetAll()
        {
            ActiveComboHits = 0;
            comboTimer = 0f;
            killBoostTimer = 0f;
            postDashBoostTimer = 0f;
        }
    }
}
