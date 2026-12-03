using UnityEngine;

namespace Gurindam.Boss.Cindaku
{
    /// <summary>
    /// Orchestrates phase transitions (Phase 1 -> Phase 2 -> Phase 3 -> Final Standoff)
    /// when CindakuHealth reaches configured phase notches (65%, 25%, 5%).
    /// </summary>
    [RequireComponent(typeof(CindakuHealth))]
    public class CindakuPhaseController : MonoBehaviour
    {
        private CindakuHealth health;
        private CindakuPhase1Sequencer phase1;
        private CindakuPhase2Sequencer phase2;
        private CindakuPhase3Sequencer phase3;

        private void Awake()
        {
            health = GetComponent<CindakuHealth>();
            phase1 = GetComponent<CindakuPhase1Sequencer>();
            phase2 = GetComponent<CindakuPhase2Sequencer>();
            phase3 = GetComponent<CindakuPhase3Sequencer>();

            health.OnNotchReached += HandleNotchReached;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnNotchReached -= HandleNotchReached;
            }
        }

        private void HandleNotchReached(float notchPercent)
        {
            if (notchPercent <= 0.05f)
            {
                Debug.Log("[CindakuPhaseController] Reached 5% HP -> Final Standoff!");
                SetPhaseColor(Color.red);
                if (phase2 != null) phase2.enabled = false;
                if (phase3 != null)
                {
                    phase3.enabled = true;
                    phase3.TriggerFinalStandoff();
                }
            }
            else if (notchPercent <= 0.25f)
            {
                Debug.Log("[CindakuPhaseController] Reached 25% HP -> Phase 3!");
                health.RestoreFullHealth();
                SetPhaseColor(new Color(0.56f, 0.2f, 0.9f)); // Violet
                if (phase2 != null) phase2.enabled = false;
                if (phase3 != null)
                {
                    phase3.enabled = true;
                    phase3.EnterPhase3();
                }
            }
            else if (notchPercent <= 0.65f)
            {
                Debug.Log("[CindakuPhaseController] Reached 65% HP -> Phase 2!");
                health.RestoreFullHealth();
                SetPhaseColor(Color.blue);
                if (phase1 != null) phase1.enabled = false;
                if (phase2 != null)
                {
                    phase2.enabled = true;
                    phase2.EnterPhase2();
                }
            }
        }

        private void SetPhaseColor(Color color)
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].material.color = color;
                }
            }
        }
    }
}
