using UnityEngine;
using UnityEngine.UI;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Updates a UI Slider to reflect CindakuHealth's current HP,
    /// automatically binding to late-spawned bosses via CindakuHealth.OnAnyBossHealthActivated.
    /// </summary>
    [RequireComponent(typeof(Slider))]
    public class BossHealthBar : MonoBehaviour
    {
        [SerializeField] private CindakuHealth bossHealth;
        private Slider slider;

        private void Awake()
        {
            slider = GetComponent<Slider>();
        }

        private void OnEnable()
        {
            CindakuHealth.OnAnyBossHealthActivated += HandleAnyBossActivated;

            if (bossHealth == null)
            {
                bossHealth = FindFirstObjectByType<CindakuHealth>();
            }

            if (bossHealth != null)
            {
                Bind(bossHealth);
            }
        }

        private void OnDisable()
        {
            CindakuHealth.OnAnyBossHealthActivated -= HandleAnyBossActivated;
            Unbind();
        }

        public void Bind(CindakuHealth health)
        {
            if (bossHealth != null && bossHealth != health)
            {
                bossHealth.OnHealthChanged -= HandleHealthChanged;
            }

            bossHealth = health;
            if (bossHealth != null)
            {
                bossHealth.OnHealthChanged -= HandleHealthChanged;
                bossHealth.OnHealthChanged += HandleHealthChanged;
                HandleHealthChanged(bossHealth.CurrentHealth, bossHealth.MaxHealth);
            }
        }

        private void Unbind()
        {
            if (bossHealth != null)
            {
                bossHealth.OnHealthChanged -= HandleHealthChanged;
            }
        }

        private void HandleAnyBossActivated(CindakuHealth activatedHealth)
        {
            if (bossHealth == null || !bossHealth.gameObject.activeInHierarchy || bossHealth.IsDead)
            {
                Bind(activatedHealth);
            }
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (slider != null)
            {
                slider.maxValue = max;
                slider.value = current;
            }
        }
    }
}
