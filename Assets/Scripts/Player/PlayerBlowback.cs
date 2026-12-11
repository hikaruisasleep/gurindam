using System;
using System.Collections.Generic;
using UnityEngine;

public enum PlayerBlowbackState
{
    None,
    Launch,
    Grounded,
    Getup
}

public enum PlayerHitReaction
{
    None,
    MinorKnockback,
    MajorBlowback,
    AccumulatedBlowback
}

/// <summary>
/// Manages 3-stage player blowback (Launch -> Grounded/Knockdown -> Getup/Recovery)
/// and Dash Ukemi tech (timed dash on landing bypasses Grounded and Getup).
/// </summary>
public class PlayerBlowback : MonoBehaviour
{
    public const float DefaultBlowbackDamageThreshold = 20f;
    public const float DefaultDamageAccumulationWindow = 4.5f;
    public const float DefaultMinorKnockbackMultiplier = 1.0f;

    private struct TimedDamage
    {
        public float time;
        public float damage;
    }

    public Rigidbody rb;

    [Header("Damage Threshold (Major vs Minor Hits)")]
    public float blowbackDamageThreshold = DefaultBlowbackDamageThreshold;
    public float damageAccumulationWindow = DefaultDamageAccumulationWindow;
    public float minorKnockbackMultiplier = DefaultMinorKnockbackMultiplier;

    [Header("Stage 1: Launch")]
    public float horizontalForceScale = 1.4f;
    public float minLaunchHorizontalSpeed = 10f;
    public float maxLaunchHorizontalSpeed = 28f;
    public float baseLaunchUpwardVelocity = 6.5f;
    public float upwardForceScale = 0.15f;
    public float maxLaunchUpwardVelocity = 11f;
    public float launchAirDrag = 1.5f;
    public float minLaunchAirTime = 0.08f;
    public float maxLaunchDuration = 2.0f;

    [Header("Stage 2: Grounded / Knockdown")]
    public float groundedDuration = 0.65f;
    public float groundedFriction = 22f;

    [Header("Stage 3: Getup / Recovery")]
    public float getupDuration = 0.35f;

    [Header("Dash Ukemi Tech")]
    public float ukemiPreGroundWindow = 0.35f;
    public float ukemiPostGroundWindow = 0.35f;
    public bool invulnerableDuringLaunchAndGrounded = true;

    private PlayerBlowbackState currentState = PlayerBlowbackState.None;
    private float stageElapsed;
    private float bufferedUkemiPressTime = -999f;
    private readonly List<TimedDamage> recentMinorHits = new List<TimedDamage>(8);
    private float accumulatedMinorDamage;

    public PlayerBlowbackState CurrentState => currentState;
    public bool IsActive => currentState != PlayerBlowbackState.None;
    public bool IsLaunching => currentState == PlayerBlowbackState.Launch;
    public bool IsGroundedKnockdown => currentState == PlayerBlowbackState.Grounded;
    public bool IsGettingUp => currentState == PlayerBlowbackState.Getup;
    public bool IsInvulnerable => invulnerableDuringLaunchAndGrounded &&
        (currentState == PlayerBlowbackState.Launch ||
         currentState == PlayerBlowbackState.Grounded ||
         currentState == PlayerBlowbackState.Getup);
    public float StageElapsed => stageElapsed;
    public float AccumulatedMinorDamage => accumulatedMinorDamage;
    public float EffectiveDamageThreshold => blowbackDamageThreshold > 0f ? blowbackDamageThreshold : DefaultBlowbackDamageThreshold;
    public float EffectiveAccumulationWindow => damageAccumulationWindow > 0f ? damageAccumulationWindow : DefaultDamageAccumulationWindow;
    public bool IsInPostGroundUkemiWindow =>
        currentState == PlayerBlowbackState.Grounded && stageElapsed <= ukemiPostGroundWindow;

    public event Action<PlayerBlowbackState> OnStateChanged;
    public event Action<PlayerHitReaction, float, float> OnHitEvaluated;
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
        ClearAccumulatedMinorHits();
        SetState(PlayerBlowbackState.None);
    }

    public void PruneExpiredMinorHits(float currentTime)
    {
        if (recentMinorHits.Count == 0)
        {
            accumulatedMinorDamage = 0f;
            return;
        }

        float window = EffectiveAccumulationWindow;
        bool changed = false;
        for (int i = recentMinorHits.Count - 1; i >= 0; i--)
        {
            float age = currentTime - recentMinorHits[i].time;
            if (age > window || age < 0f)
            {
                recentMinorHits.RemoveAt(i);
                changed = true;
            }
        }

        if (changed)
        {
            RecomputeAccumulatedMinorDamage();
        }
    }

    public PlayerHitReaction EvaluateDamageHit(float damageTaken, Vector3 hitDirection, float knockbackForce, float currentTime)
    {
        PruneExpiredMinorHits(currentTime);
        float threshold = EffectiveDamageThreshold;

        if (damageTaken >= threshold)
        {
            ClearAccumulatedMinorHits();
            TriggerBlowback(hitDirection, knockbackForce);
            OnHitEvaluated?.Invoke(PlayerHitReaction.MajorBlowback, damageTaken, 0f);
            return PlayerHitReaction.MajorBlowback;
        }

        if (damageTaken > 0f)
        {
            recentMinorHits.Add(new TimedDamage { time = currentTime, damage = damageTaken });
            accumulatedMinorDamage += damageTaken;

            if (accumulatedMinorDamage >= threshold)
            {
                ClearAccumulatedMinorHits();
                TriggerBlowback(hitDirection, knockbackForce);
                OnHitEvaluated?.Invoke(PlayerHitReaction.AccumulatedBlowback, damageTaken, 0f);
                return PlayerHitReaction.AccumulatedBlowback;
            }

            ApplyMinorKnockback(hitDirection, knockbackForce);
            OnHitEvaluated?.Invoke(PlayerHitReaction.MinorKnockback, damageTaken, accumulatedMinorDamage);
            return PlayerHitReaction.MinorKnockback;
        }

        if (knockbackForce > 0f)
        {
            ApplyMinorKnockback(hitDirection, knockbackForce);
            OnHitEvaluated?.Invoke(PlayerHitReaction.MinorKnockback, 0f, accumulatedMinorDamage);
            return PlayerHitReaction.MinorKnockback;
        }

        return PlayerHitReaction.None;
    }

    public void TriggerBlowback(Vector3 hitDirection, float knockbackForce)
    {
        ClearAccumulatedMinorHits();
        Vector3 launchDir = ResolveHorizontalDirection(hitDirection, -transform.forward);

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

    private void ApplyMinorKnockback(Vector3 hitDirection, float knockbackForce)
    {
        if (rb == null || rb.isKinematic || knockbackForce <= 0f)
        {
            return;
        }

        Vector3 dir = ResolveHorizontalDirection(hitDirection, -transform.forward);
        float mult = minorKnockbackMultiplier > 0f ? minorKnockbackMultiplier : DefaultMinorKnockbackMultiplier;
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        rb.AddForce(dir * (knockbackForce * mult), ForceMode.Impulse);
    }

    private void ClearAccumulatedMinorHits()
    {
        recentMinorHits.Clear();
        accumulatedMinorDamage = 0f;
    }

    private void RecomputeAccumulatedMinorDamage()
    {
        float total = 0f;
        for (int i = 0; i < recentMinorHits.Count; i++)
        {
            total += recentMinorHits[i].damage;
        }
        accumulatedMinorDamage = total;
    }

    private static Vector3 ResolveHorizontalDirection(Vector3 primary, Vector3 fallback)
    {
        Vector3 dir = primary;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
        {
            return dir.normalized;
        }

        dir = fallback;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
        {
            return dir.normalized;
        }

        return Vector3.back;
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
