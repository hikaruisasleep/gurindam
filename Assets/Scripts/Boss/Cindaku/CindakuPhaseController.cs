using UnityEngine;
using UnityEngine.InputSystem;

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
        private CindakuStateMachine stateMachine;
        private CindakuPhase1Sequencer phase1;
        private CindakuPhase2Sequencer phase2;
        private CindakuPhase3Sequencer phase3;

        private void Awake()
        {
            health = GetComponent<CindakuHealth>();
            stateMachine = GetComponent<CindakuStateMachine>();
            phase1 = GetComponent<CindakuPhase1Sequencer>();
            phase2 = GetComponent<CindakuPhase2Sequencer>();
            phase3 = GetComponent<CindakuPhase3Sequencer>();

            if (phase2 != null) phase2.enabled = false;
            if (phase3 != null) phase3.enabled = false;

            health.OnNotchReached += HandleNotchReached;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnNotchReached -= HandleNotchReached;
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void Update()
        {
            if (Keyboard.current == null) return;

            if (Keyboard.current.f2Key.wasPressedThisFrame) { health.SkipToNotch(0.65f); HandleNotchReached(0.65f); }
            else if (Keyboard.current.f3Key.wasPressedThisFrame) { health.SkipToNotch(0.25f); HandleNotchReached(0.25f); }
            else if (Keyboard.current.f4Key.wasPressedThisFrame) { health.SkipToNotch(0.05f); HandleNotchReached(0.05f); }
        }
#endif

        private void HandleNotchReached(float notchPercent)
        {
            if (stateMachine != null && stateMachine.CurrentState == CindakuState.NeutralAttack)
            {
                stateMachine.SetState(CindakuState.Neutral);
            }

            if (notchPercent <= 0.05f)
            {
                Debug.Log("[CindakuPhaseController] Reached 5% HP -> Final Standoff!");
                SetPhaseColor(Color.red);
                if (phase1 != null) phase1.StopPhase1();
                if (phase2 != null) phase2.StopPhase2();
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
                if (phase1 != null) phase1.StopPhase1();
                if (phase2 != null) phase2.StopPhase2();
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
                if (phase1 != null) phase1.StopPhase1();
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
