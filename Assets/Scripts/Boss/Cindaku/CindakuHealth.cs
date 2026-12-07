using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Boss HP controller with configurable phase notches that clamp beatdown damage during StaggeredState.
    /// Supports multi-bar phase transitions via deterministic StartHealthRestore / TickHealthRestore.
    /// </summary>
    public class CindakuHealth : MonoBehaviour, IDamageable
    {
        [Header("Health")]
        [SerializeField] private float maxHealth = 1000f;

        [Header("Knockback")]
        [SerializeField, Range(0f, 1f)] private float nonParryKnockbackMultiplier = 0.35f;

        [Header("Phase Notches (0..1, descending)")]
        [SerializeField] private List<float> phaseNotches = new List<float> { 0.65f, 0.25f, 0.05f };

        private float currentHealth;
        private int nextNotchIndex;
        private bool isStaggered;
        private Func<bool> parryWindowChecker;
        private Action onParryBodyHit;

        private float restoreStartHealth;
        private float restoreDuration;
        private float restoreElapsed;

        public static event Action<CindakuHealth> OnAnyBossHealthActivated;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public float HealthPercent => maxHealth > 0f ? currentHealth / maxHealth : 0f;
        public bool IsDead => currentHealth <= 0f;
        public bool IsInvulnerable { get; set; }
        public bool IsNotchLocked { get; set; }
        public bool IsRestoringHealth { get; private set; }
        public float NonParryKnockbackMultiplier => nonParryKnockbackMultiplier;
        public bool HasRemainingNotches => nextNotchIndex < phaseNotches.Count;

        public bool IsStaggered
        {
            get => isStaggered;
            set
            {
                if (value && !isStaggered)
                {
                    IsNotchLocked = false;
                }
                isStaggered = value;
            }
        }

        public event Action<float, float> OnHealthChanged;
        public event Action<float> OnNotchReached;
        public event Action<DamageInfo, bool> OnDamageApplied;
        public event Action<DamageInfo> OnBlockedHit;
        public event Action OnDeath;

        private void OnEnable()
        {
            OnAnyBossHealthActivated?.Invoke(this);
        }

        public void Initialize(Func<bool> isParryWindowActive = null, Action onParryBodyHitCallback = null)
        {
            parryWindowChecker = isParryWindowActive;
            onParryBodyHit = onParryBodyHitCallback;

            currentHealth = maxHealth;
            phaseNotches.Sort((a, b) => b.CompareTo(a));
            nextNotchIndex = 0;
            isStaggered = false;
            IsInvulnerable = false;
            IsNotchLocked = false;
            IsRestoringHealth = false;

            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnAnyBossHealthActivated?.Invoke(this);
        }

        public void TakeDamage(DamageInfo damageInfo)
        {
            if (IsDead || IsInvulnerable || damageInfo.damage <= 0f)
            {
                return;
            }

            bool isParryHit = parryWindowChecker != null && parryWindowChecker();
            if (isParryHit)
            {
                Debug.Log("[CindakuHealth] Parried via body hit!");
                onParryBodyHit?.Invoke();
            }

            // Non-parry hits while not staggered deal no damage and trigger reduced knockback.
            if (!IsStaggered && !isParryHit)
            {
                OnBlockedHit?.Invoke(damageInfo);
                return;
            }

            if (IsNotchLocked && !isParryHit)
            {
                return;
            }

            float newHealth = currentHealth - damageInfo.damage;

            // Clamp damage at the next active phase notch while staggered.
            if (IsStaggered && nextNotchIndex < phaseNotches.Count)
            {
                float notchHealth = maxHealth * Mathf.Clamp01(phaseNotches[nextNotchIndex]);
                if (newHealth <= notchHealth)
                {
                    float reachedNotch = phaseNotches[nextNotchIndex];
                    nextNotchIndex++;
                    currentHealth = notchHealth;
                    IsNotchLocked = true;
                    OnDamageApplied?.Invoke(damageInfo, isParryHit);
                    OnHealthChanged?.Invoke(currentHealth, maxHealth);
                    OnNotchReached?.Invoke(reachedNotch);
                    return;
                }
            }

            currentHealth = Mathf.Max(0f, newHealth);
            Debug.Log($"[CindakuHealth] Took {damageInfo.damage} damage. HP: {currentHealth}/{maxHealth}");
            OnDamageApplied?.Invoke(damageInfo, isParryHit);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (currentHealth <= 0f)
            {
                Gurindam.Boons.BoonCombatEvents.RaiseEnemyKilled(gameObject, damageInfo.attacker);
                OnDeath?.Invoke();
            }
        }

        public void StartHealthRestore(float duration = 1.0f)
        {
            restoreStartHealth = currentHealth;
            restoreDuration = Mathf.Max(0f, duration);
            restoreElapsed = 0f;

            if (restoreDuration <= 0f)
            {
                currentHealth = maxHealth;
                IsRestoringHealth = false;
                OnHealthChanged?.Invoke(currentHealth, maxHealth);
                return;
            }

            IsRestoringHealth = true;
        }

        public bool TickHealthRestore(float dt)
        {
            if (!IsRestoringHealth)
            {
                return true;
            }

            if (dt > 0f)
            {
                restoreElapsed += dt;
            }

            float t = restoreDuration > 0f ? Mathf.Clamp01(restoreElapsed / restoreDuration) : 1f;
            currentHealth = Mathf.Lerp(restoreStartHealth, maxHealth, t);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (t >= 1f)
            {
                currentHealth = maxHealth;
                IsRestoringHealth = false;
                return true;
            }

            return false;
        }

        public void CancelHealthRestore()
        {
            IsRestoringHealth = false;
        }

        public void SetHealthPercentImmediate(float percent)
        {
            IsRestoringHealth = false;
            currentHealth = Mathf.Clamp01(percent) * maxHealth;
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public void SkipToNotch(float notchPercent)
        {
            for (int i = 0; i < phaseNotches.Count; i++)
            {
                if (phaseNotches[i] >= notchPercent)
                {
                    nextNotchIndex = i + 1;
                }
            }
        }
    }
}
