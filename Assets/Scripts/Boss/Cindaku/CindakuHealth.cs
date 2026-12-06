using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Boss HP controller with configurable phase notches that clamp beatdown damage during StaggeredState.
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
        private Renderer[] renderers;
        private Rigidbody rb;
        private CindakuStateMachine stateMachine;
        private Coroutine blinkCoroutine;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public float HealthPercent => maxHealth > 0f ? currentHealth / maxHealth : 0f;
        public bool IsStaggered { get; set; }
        public bool IsDead => currentHealth <= 0f;

        public event Action<float, float> OnHealthChanged;
        public event Action<float> OnNotchReached;
        public event Action OnDeath;

        private void Awake()
        {
            currentHealth = maxHealth;
            phaseNotches.Sort((a, b) => b.CompareTo(a));
            nextNotchIndex = 0;
            renderers = GetComponentsInChildren<Renderer>();
            rb = GetComponent<Rigidbody>();
            stateMachine = GetComponent<CindakuStateMachine>();
        }

        public void TakeDamage(DamageInfo damageInfo)
        {
            if (IsDead || damageInfo.damage <= 0f)
            {
                return;
            }

            bool isParryHit = stateMachine != null && stateMachine.IsParryableWindowActive;
            if (isParryHit)
            {
                Debug.Log("[CindakuHealth] Parried via body hit!");
                stateMachine.TriggerParryStagger();
            }

            // Non-parry hits while not staggered deal no damage and reduced knockback.
            if (!IsStaggered && !isParryHit)
            {
                ApplyKnockback(damageInfo, nonParryKnockbackMultiplier);
                return;
            }

            float newHealth = currentHealth - damageInfo.damage;

            // Clamp damage at the next active phase notch while staggered.
            if (IsStaggered && nextNotchIndex < phaseNotches.Count)
            {
                float notchHealth = maxHealth * Mathf.Clamp01(phaseNotches[nextNotchIndex]);
                if (newHealth <= notchHealth)
                {
                    newHealth = notchHealth;
                    float reachedNotch = phaseNotches[nextNotchIndex];
                    nextNotchIndex++;
                    currentHealth = newHealth;
                    OnHealthChanged?.Invoke(currentHealth, maxHealth);
                    OnNotchReached?.Invoke(reachedNotch);
                    return;
                }
            }

            currentHealth = Mathf.Max(0f, newHealth);
            Debug.Log($"[CindakuHealth] Took {damageInfo.damage} damage. HP: {currentHealth}/{maxHealth}");
            if (isParryHit)
            {
                ApplyKnockback(damageInfo, 1f);
            }
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (currentHealth <= 0f)
            {
                Gurindam.Boons.BoonCombatEvents.RaiseEnemyKilled(gameObject, damageInfo.attacker);
                OnDeath?.Invoke();
            }
        }

        private void ApplyKnockback(DamageInfo damageInfo, float multiplier)
        {
            if (damageInfo.knockbackForce <= 0f || multiplier <= 0f) return;

            Vector3 knockbackDir = damageInfo.attacker != null
                ? transform.position - damageInfo.attacker.transform.position
                : -transform.forward;
            knockbackDir.y = 0f;

            if (knockbackDir.sqrMagnitude <= 0.0001f) return;
            knockbackDir.Normalize();

            float force = damageInfo.knockbackForce * multiplier;
            if (rb != null && !rb.isKinematic)
            {
                rb.AddForce(knockbackDir * force, ForceMode.Impulse);
            }
            else
            {
                transform.Translate(knockbackDir * (force * 0.1f), Space.World);
            }
        }

        public void RestoreFullHealth(float duration = 1.0f)
        {
            StartCoroutine(RestoreHealthRoutine(duration));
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

        private System.Collections.IEnumerator RestoreHealthRoutine(float duration)
        {
            float startHealth = currentHealth;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
                currentHealth = Mathf.Lerp(startHealth, maxHealth, t);
                OnHealthChanged?.Invoke(currentHealth, maxHealth);
                yield return null;
            }
            currentHealth = maxHealth;
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            Player player = FindFirstObjectByType<Player>();
            if (player != null)
            {
                Vector3 awayDir = player.transform.position - transform.position;
                awayDir.y = 0f;
                if (awayDir.sqrMagnitude > 0.0001f)
                {
                    player.transform.position += awayDir.normalized * 2.5f;
                }
            }

            GameObject spawner = GameObject.Find("Spawner");
            if (spawner != null && rb != null && !rb.isKinematic)
            {
                Vector3 toSpawner = spawner.transform.position - transform.position;
                toSpawner.y = 0f;
                if (toSpawner.sqrMagnitude > 0.0001f)
                {
                    rb.AddForce(toSpawner.normalized * 8f, ForceMode.Impulse);
                }
            }
        }

        public void TriggerBlink()
        {
            if (renderers == null || renderers.Length == 0) return;
            if (blinkCoroutine != null) StopCoroutine(blinkCoroutine);
            blinkCoroutine = StartCoroutine(BlinkRoutine());
        }

        private System.Collections.IEnumerator BlinkRoutine()
        {
            for (int i = 0; i < 3; i++)
            {
                SetRenderersEnabled(false);
                yield return new WaitForSeconds(0.05f);
                SetRenderersEnabled(true);
                yield return new WaitForSeconds(0.05f);
            }
            blinkCoroutine = null;
        }

        private void SetRenderersEnabled(bool enabled)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].enabled = enabled;
            }
        }
    }
}
