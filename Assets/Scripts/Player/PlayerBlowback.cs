using System;
using UnityEngine;

public enum PlayerBlowbackState
{
    None,
    Launch,
    Grounded,
    Getup
}

/// <summary>
/// Manages 3-stage player blowback (Launch -> Grounded/Knockdown -> Getup/Recovery)
/// and Dash Ukemi tech (timed dash on landing bypasses Grounded and Getup).
/// </summary>
public class PlayerBlowback : MonoBehaviour
{
    public Rigidbody rb;

    [Header("Stage 1: Launch")]
    public float horizontalForceScale = 1.4f;
    public float minLaunchHorizontalSpeed = 10f;
    public float maxLaunchHorizontalSpeed = 28f;
    public float baseLaunchUpwardVelocity = 6.5f;
    public float upwardForceScale = 0.15f;
    public float maxLaunchUpwardVelocity = 11f;
    public float launchAirDrag = 1.5f;
    public float minLaunchAirTime = 0.12f;
    public float maxLaunchDuration = 2.0f;

    [Header("Stage 2: Grounded / Knockdown")]
    public float groundedDuration = 0.65f;
    public float groundedFriction = 22f;

    [Header("Stage 3: Getup / Recovery")]
    public float getupDuration = 0.35f;

    [Header("Dash Ukemi Tech")]
    public float ukemiPreGroundWindow = 0.15f;
    public float ukemiPostGroundWindow = 0.15f;
    public bool invulnerableDuringLaunchAndGrounded = true;

    private PlayerBlowbackState currentState = PlayerBlowbackState.None;
    private float stageElapsed;
    private float bufferedUkemiPressTime = -999f;

    public PlayerBlowbackState CurrentState => currentState;
    public bool IsActive => currentState != PlayerBlowbackState.None;
    public bool IsLaunching => currentState == PlayerBlowbackState.Launch;
    public bool IsGroundedKnockdown => currentState == PlayerBlowbackState.Grounded;
    public bool IsGettingUp => currentState == PlayerBlowbackState.Getup;
    public bool IsInvulnerable => invulnerableDuringLaunchAndGrounded &&
        (currentState == PlayerBlowbackState.Launch || currentState == PlayerBlowbackState.Grounded);
    public float StageElapsed => stageElapsed;
    public bool IsInPostGroundUkemiWindow =>
        currentState == PlayerBlowbackState.Grounded && stageElapsed <= ukemiPostGroundWindow;

    public event Action<PlayerBlowbackState> OnStateChanged;
    public event Action<Vector3, float> OnLaunched;
    public event Action OnLanded;
    public event Action OnUkemiTriggered;
    public event Action OnRecovered;

    public void Initialize()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        ResetState();
    }

    public void ResetState()
    {
        stageElapsed = 0f;
        bufferedUkemiPressTime = -999f;
        SetState(PlayerBlowbackState.None);
    }

    public void TriggerBlowback(Vector3 hitDirection, float knockbackForce)
    {
        Vector3 launchDir = hitDirection;
        launchDir.y = 0f;
        if (launchDir.sqrMagnitude <= 0.0001f)
        {
            launchDir = -transform.forward;
            launchDir.y = 0f;
        }
        if (launchDir.sqrMagnitude <= 0.0001f)
        {
            launchDir = Vector3.back;
        }
        launchDir.Normalize();

        float clampedForce = Mathf.Max(0f, knockbackForce);
        float horizontalSpeed = Mathf.Clamp(
            clampedForce * horizontalForceScale,
            minLaunchHorizontalSpeed,
            maxLaunchHorizontalSpeed);
        float upwardSpeed = Mathf.Clamp(
            baseLaunchUpwardVelocity + clampedForce * upwardForceScale,
            baseLaunchUpwardVelocity,
            maxLaunchUpwardVelocity);

        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = new Vector3(
                launchDir.x * horizontalSpeed,
                upwardSpeed,
                launchDir.z * horizontalSpeed);
        }

        transform.rotation = Quaternion.LookRotation(-launchDir);
        stageElapsed = 0f;
        bufferedUkemiPressTime = -999f;
        SetState(PlayerBlowbackState.Launch);
        OnLaunched?.Invoke(launchDir, horizontalSpeed);
    }

    public bool FixedTick(
        float dt,
        bool isGrounded,
        bool dashPressed,
        Vector3 moveInput,
        float currentTime,
        Action<Vector3> onUkemiExecute)
    {
        if (currentState == PlayerBlowbackState.None || dt <= 0f)
        {
            return false;
        }

        stageElapsed += dt;

        switch (currentState)
        {
            case PlayerBlowbackState.Launch:
                return TickLaunch(dt, isGrounded, dashPressed, moveInput, currentTime, onUkemiExecute);

            case PlayerBlowbackState.Grounded:
                return TickGrounded(dt, dashPressed, moveInput, onUkemiExecute);

            case PlayerBlowbackState.Getup:
                TickGetup();
                return false;
        }

        return false;
    }

    private bool TickLaunch(
        float dt,
        bool isGrounded,
        bool dashPressed,
        Vector3 moveInput,
        float currentTime,
        Action<Vector3> onUkemiExecute)
    {
        if (dashPressed && stageElapsed >= minLaunchAirTime)
        {
            bufferedUkemiPressTime = currentTime;
        }

        if (rb != null && !rb.isKinematic)
        {
            Vector3 vel = rb.linearVelocity;
            Vector3 horiz = new Vector3(vel.x, 0f, vel.z);
            horiz = Vector3.MoveTowards(horiz, Vector3.zero, launchAirDrag * dt);
            rb.linearVelocity = new Vector3(horiz.x, vel.y, horiz.z);
        }

        float vy = rb != null ? rb.linearVelocity.y : 0f;
        bool landed = (stageElapsed >= minLaunchAirTime && isGrounded && vy <= 0.5f) ||
                      stageElapsed >= maxLaunchDuration;
        if (!landed)
        {
            return false;
        }

        OnLanded?.Invoke();

        if ((currentTime - bufferedUkemiPressTime) <= ukemiPreGroundWindow)
        {
            ExecuteUkemi(moveInput, onUkemiExecute);
            return true;
        }

        stageElapsed = 0f;
        SetState(PlayerBlowbackState.Grounded);
        return false;
    }

    private bool TickGrounded(
        float dt,
        bool dashPressed,
        Vector3 moveInput,
        Action<Vector3> onUkemiExecute)
    {
        if (dashPressed && stageElapsed <= ukemiPostGroundWindow)
        {
            ExecuteUkemi(moveInput, onUkemiExecute);
            return true;
        }

        if (rb != null && !rb.isKinematic)
        {
            Vector3 vel = rb.linearVelocity;
            Vector3 horiz = new Vector3(vel.x, 0f, vel.z);
            horiz = Vector3.MoveTowards(horiz, Vector3.zero, groundedFriction * dt);
            rb.linearVelocity = new Vector3(horiz.x, vel.y, horiz.z);
        }

        if (stageElapsed >= groundedDuration)
        {
            stageElapsed = 0f;
            SetState(PlayerBlowbackState.Getup);
        }

        return false;
    }

    private void TickGetup()
    {
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }

        if (stageElapsed >= getupDuration)
        {
            stageElapsed = 0f;
            SetState(PlayerBlowbackState.None);
            OnRecovered?.Invoke();
        }
    }

    private void ExecuteUkemi(Vector3 moveInput, Action<Vector3> onUkemiExecute)
    {
        Vector3 ukemiDir = moveInput;
        ukemiDir.y = 0f;
        if (ukemiDir.sqrMagnitude <= 0.01f)
        {
            ukemiDir = transform.forward;
            ukemiDir.y = 0f;
        }
        if (ukemiDir.sqrMagnitude <= 0.0001f)
        {
            ukemiDir = Vector3.forward;
        }
        ukemiDir.Normalize();

        bufferedUkemiPressTime = -999f;
        stageElapsed = 0f;
        SetState(PlayerBlowbackState.None);
        OnUkemiTriggered?.Invoke();
        onUkemiExecute?.Invoke(ukemiDir);
    }

    private void SetState(PlayerBlowbackState newState)
    {
        if (currentState == newState)
        {
            return;
        }

        currentState = newState;
        OnStateChanged?.Invoke(currentState);
    }
}
