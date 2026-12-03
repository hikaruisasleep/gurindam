using UnityEngine;
using UnityEngine.UI;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Updates a UI Slider to reflect CindakuHealth's current HP.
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
            if (bossHealth == null)
            {
                bossHealth = FindFirstObjectByType<CindakuHealth>();
            }

            if (bossHealth != null)
            {
                bossHealth.OnHealthChanged += HandleHealthChanged;
                HandleHealthChanged(bossHealth.CurrentHealth, bossHealth.MaxHealth);
            }
        }

        private void OnDisable()
        {
            if (bossHealth != null)
            {
                bossHealth.OnHealthChanged -= HandleHealthChanged;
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
