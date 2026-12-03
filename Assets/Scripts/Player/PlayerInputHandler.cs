using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Polls Player InputSystem actions, buffers attack/dash requests, and computes mouse world aim.
/// </summary>
public class PlayerInputHandler : MonoBehaviour
{
    [Header("Player State")]
    [SerializeField] private bool controlsEnabled = true;

    private InputAction moveAction;
    private InputAction dashAction;
    private InputAction attackAction;
    private InputAction altAttackAction;
    private InputAction skillAction;
    private InputAction ultimateAction;
    private InputAction interactAction;

    private bool dashRequested = false;
    private bool attackRequested = false;
    private float lastAttackInputTime = -100f;

    public bool ControlsEnabled => controlsEnabled;
    public bool DashRequested => dashRequested;
    public bool AttackRequested => attackRequested;
    public float LastAttackInputTime => lastAttackInputTime;
    public bool IsAltAttackPressed => altAttackAction != null && altAttackAction.IsPressed();
    public bool WasAltAttackPressedThisFrame => controlsEnabled && altAttackAction != null && altAttackAction.WasPressedThisFrame();

    public void Initialize()
    {
        if (InputSystem.actions != null)
        {
            moveAction = InputSystem.actions.FindAction("Move");
            dashAction = InputSystem.actions.FindAction("Dash");
            attackAction = InputSystem.actions.FindAction("Attack");
            altAttackAction = InputSystem.actions.FindAction("AltAttack");
            skillAction = InputSystem.actions.FindAction("Skill");
            ultimateAction = InputSystem.actions.FindAction("Ultimate");
            interactAction = InputSystem.actions.FindAction("Interact");
        }
        controlsEnabled = true;
    }

    public void TickInput(float currentTime)
    {
        if (controlsEnabled && dashAction != null && dashAction.WasPressedThisFrame())
        {
            dashRequested = true;
        }

        if (controlsEnabled && attackAction != null && attackAction.WasPressedThisFrame())
        {
            attackRequested = true;
            lastAttackInputTime = currentTime;
        }

        if (controlsEnabled && skillAction != null && skillAction.WasPressedThisFrame())
        {
            Debug.Log("Skill Cast pressed!");
        }
        if (controlsEnabled && ultimateAction != null && ultimateAction.WasPressedThisFrame())
        {
            Debug.Log("Ultimate Cast pressed!");
        }
        if (controlsEnabled && interactAction != null && interactAction.WasPressedThisFrame())
        {
            Debug.Log("Interact Action pressed!");
        }
    }

    public void ClearExpiredAttackBuffer(float currentTime, float inputBufferWindow)
    {
        if (attackRequested && (currentTime - lastAttackInputTime > inputBufferWindow))
        {
            attackRequested = false;
        }
    }

    public Vector2 ReadMoveInput()
    {
        return (controlsEnabled && moveAction != null) ? moveAction.ReadValue<Vector2>() : Vector2.zero;
    }

    public bool ConsumeDashRequest()
    {
        if (!dashRequested) return false;
        dashRequested = false;
        return true;
    }

    public void ConsumeAttackRequest()
    {
        attackRequested = false;
    }

    public void SetControlsEnabled(bool enabledState)
    {
        controlsEnabled = enabledState;
        if (!enabledState)
        {
            dashRequested = false;
            attackRequested = false;
        }
    }

    public Vector3 GetMouseWorldPosition(Transform origin)
    {
        if (Camera.main == null) return origin.position + origin.forward;
        Vector2 screenMousePos = Mouse.current != null ? Mouse.current.position.ReadValue() : (Vector2)Input.mousePosition;
        Ray ray = Camera.main.ScreenPointToRay(screenMousePos);
        Plane plane = new Plane(Vector3.up, origin.position);
        if (plane.Raycast(ray, out float enter))
        {
            return ray.GetPoint(enter);
        }
        return origin.position + origin.forward;
    }
}
