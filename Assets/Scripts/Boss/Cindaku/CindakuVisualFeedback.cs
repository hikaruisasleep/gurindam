using System;
using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Handles greybox phase tinting, parry blink feedback, and Track B audiovisual event seams
    /// using MaterialPropertyBlock (zero material instance leaks and zero coroutines).
    /// </summary>
    public class CindakuVisualFeedback : MonoBehaviour
    {
        [Header("Phase Colors (Greybox Track A)")]
        [SerializeField] private bool applyPhaseColorTint = true;
        [SerializeField] private Color phase1Color = Color.white;
        [SerializeField] private Color phase2Color = Color.blue;
        [SerializeField] private Color phase3Color = new Color(0.56f, 0.2f, 0.9f);
        [SerializeField] private Color finalStandoffColor = Color.red;

        [Header("Parry Blink")]
        [SerializeField] private int blinkToggleCount = 6;
        [SerializeField] private float blinkInterval = 0.05f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private Renderer[] cachedRenderers;
        private MaterialPropertyBlock propertyBlock;
        private int remainingBlinkToggles;
        private float blinkTimer;
        private bool renderersVisible = true;

        public event Action<CindakuPhase> OnPhaseVisualChanged;
        public event Action OnParryBlinkTriggered;
        public event Action OnWakeUpWarningVisual;
        public event Action<bool> OnParryWindowVisualChanged;

        public void Initialize()
        {
            if (cachedRenderers != null && !renderersVisible)
            {
                SetRenderersEnabled(true);
            }

            Renderer[] allRenderers = GetComponentsInChildren<Renderer>(true);
            int enabledCount = 0;
            for (int i = 0; i < allRenderers.Length; i++)
            {
                if (allRenderers[i] != null && allRenderers[i].enabled)
                {
                    enabledCount++;
                }
            }

            cachedRenderers = new Renderer[enabledCount];
            int writeIndex = 0;
            for (int i = 0; i < allRenderers.Length; i++)
            {
                if (allRenderers[i] != null && allRenderers[i].enabled)
                {
                    cachedRenderers[writeIndex++] = allRenderers[i];
                }
            }

            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }

            ResetVisuals();
        }

        public void SetPhaseVisual(CindakuPhase phase)
        {
            Color targetColor = phase switch
            {
                CindakuPhase.Phase2 => phase2Color,
                CindakuPhase.Phase3 => phase3Color,
                CindakuPhase.FinalStandoff => finalStandoffColor,
                _ => phase1Color
            };

            if (applyPhaseColorTint)
            {
                ApplyColor(targetColor);
            }
            OnPhaseVisualChanged?.Invoke(phase);
        }

        public void TriggerParryBlink()
        {
            remainingBlinkToggles = Mathf.Max(2, blinkToggleCount);
            blinkTimer = blinkInterval;
            SetRenderersEnabled(false);
            OnParryBlinkTriggered?.Invoke();
        }

        public void TriggerWakeUpWarning()
        {
            OnWakeUpWarningVisual?.Invoke();
        }

        public void SetParryWindowVisual(bool active)
        {
            OnParryWindowVisualChanged?.Invoke(active);
        }

        public void Tick(float dt)
        {
            if (remainingBlinkToggles <= 0 || dt <= 0f)
            {
                return;
            }

            blinkTimer -= dt;
            if (blinkTimer > 0f)
            {
                return;
            }

            blinkTimer += blinkInterval;
            remainingBlinkToggles--;
            SetRenderersEnabled(!renderersVisible);

            if (remainingBlinkToggles <= 0 && !renderersVisible)
            {
                SetRenderersEnabled(true);
            }
        }

        public void ResetVisuals()
        {
            remainingBlinkToggles = 0;
            blinkTimer = 0f;
            SetRenderersEnabled(true);
            if (applyPhaseColorTint)
            {
                ApplyColor(phase1Color);
            }
        }

        private void ApplyColor(Color color)
        {
            if (cachedRenderers == null || cachedRenderers.Length == 0)
            {
                return;
            }

            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }

            for (int i = 0; i < cachedRenderers.Length; i++)
            {
                Renderer rend = cachedRenderers[i];
                if (rend == null) continue;

                rend.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(BaseColorId, color);
                propertyBlock.SetColor(ColorId, color);
                rend.SetPropertyBlock(propertyBlock);
            }
        }

        private void SetRenderersEnabled(bool enabled)
        {
            renderersVisible = enabled;
            if (cachedRenderers == null)
            {
                return;
            }

            for (int i = 0; i < cachedRenderers.Length; i++)
            {
                if (cachedRenderers[i] != null)
                {
                    cachedRenderers[i].enabled = enabled;
                }
            }
        }
    }
}
