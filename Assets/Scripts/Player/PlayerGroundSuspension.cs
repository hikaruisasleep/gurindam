using UnityEngine;

/// <summary>
/// Handles virtual spring suspension, stair/slope hugging, airborne gravity, and CapsuleCollider step clearance.
/// </summary>
public class PlayerGroundSuspension : MonoBehaviour
{
    public Rigidbody rb;

    [Header("Ground & Stair Suspension")]
    [SerializeField] private bool autoAdjustCollider = true;
    [SerializeField] private float stepClearance = 0.35f;
    [SerializeField] private float rideHeight = 1.0f;
    [SerializeField] private float suspensionStrength = 250f;
    [SerializeField] private float suspensionDamper = 30f;
    [SerializeField] private float probeRadius = 0.25f;
    [SerializeField] private float maxStepDown = 0.4f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float airborneGravityMultiplier = 2f;

    public bool IsGrounded { get; private set; }

    public void Initialize()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();

        if (groundLayer.value == 0)
        {
            groundLayer = ~LayerMask.GetMask("Player", "Ignore Raycast");
        }

        CapsuleCollider col = GetComponent<CapsuleCollider>();
        if (col != null && autoAdjustCollider)
        {
            // Elevate the bottom of the capsule collider by stepClearance, keeping head height identical.
            // This ensures step risers and floor unevenness never physically collide with the capsule.
            col.height = Mathf.Max(col.radius * 2f, col.height - stepClearance);
            col.center += new Vector3(0f, stepClearance * 0.5f, 0f);
        }
    }

    public void FixedTickSuspension(bool isDashActive, bool suppressSuspension = false)
    {
        if (rb == null) return;

        Vector3 horizontalVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        float speed = horizontalVel.magnitude;
        float lookaheadDist = Mathf.Min(speed * Time.fixedDeltaTime, 0.4f);
        Vector3 forwardOffset = speed > 0.1f ? horizontalVel.normalized * lookaheadDist : Vector3.zero;
        Vector3 probeOrigin = suppressSuspension ? transform.position : transform.position + forwardOffset;

        float targetDist = rideHeight - probeRadius;
        // Scale maximum downward reach dynamically with horizontal speed so fast movement down slopes/stairs stays grounded
        float dynamicStepDown = maxStepDown + speed * Time.fixedDeltaTime * 1.5f;
        float maxDist = suppressSuspension ? (targetDist + 0.12f) : (targetDist + dynamicStepDown);

        bool isGrounded = Physics.SphereCast(
            probeOrigin, probeRadius, Vector3.down, out RaycastHit groundHit,
            maxDist, groundLayer, QueryTriggerInteraction.Ignore);
        IsGrounded = isGrounded;

        if (suppressSuspension)
        {
            if (airborneGravityMultiplier > 1f)
            {
                rb.AddForce(Physics.gravity * (airborneGravityMultiplier - 1f), ForceMode.Acceleration);
            }
            return;
        }

        if (isGrounded)
        {
            float currentDist = groundHit.distance > 0f ? groundHit.distance : 0f;
            float error = targetDist - currentDist;
            float vy = rb.linearVelocity.y;

            // Critically damped spring force + gravity compensation to prevent sag
            float springForce = (error * suspensionStrength) - (vy * suspensionDamper) - Physics.gravity.y;
            rb.AddForce(Vector3.up * springForce, ForceMode.Acceleration);

            // Step/stair assists: only active when moving horizontally
            if (speed > 0.5f)
            {
                if (error > 0.02f)
                {
                    // Ascending: lift capsule to glide over upcoming step/slope
                    float neededClimbVy = error / Time.fixedDeltaTime;
                    if (rb.linearVelocity.y < neededClimbVy)
                    {
                        rb.linearVelocity = new Vector3(rb.linearVelocity.x, neededClimbVy, rb.linearVelocity.z);
                    }
                }
                else if (error < -0.06f)
                {
                    // Descending: smoothly pull downward to hug descending slope/stairs and eliminate coyote time
                    float neededDescendVy = Mathf.Clamp(error / (Time.fixedDeltaTime * 1.5f), -35f, 0f);
                    if (rb.linearVelocity.y > neededDescendVy)
                    {
                        rb.linearVelocity = new Vector3(rb.linearVelocity.x, neededDescendVy, rb.linearVelocity.z);
                    }
                }
            }

            // Once at or above ride height during a dash, suppress upward velocity so slope impacts cannot launch
            if (isDashActive && error <= 0f && rb.linearVelocity.y > 0f)
            {
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            }
        }
        else
        {
            if (airborneGravityMultiplier > 1f)
            {
                // Extra gravity when genuinely airborne for snappy, responsive falls
                rb.AddForce(Physics.gravity * (airborneGravityMultiplier - 1f), ForceMode.Acceleration);
            }

            // If airborne during a dash, suppress any upward launch velocity
            if (isDashActive && rb.linearVelocity.y > 0f)
            {
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            }
        }
    }
}
