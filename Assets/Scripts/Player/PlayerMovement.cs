using UnityEngine;

/// <summary>
/// Handles camera-relative horizontal movement, acceleration/deceleration, dash momentum steering/cancel, and facing rotation.
/// </summary>
public class PlayerMovement : MonoBehaviour
{
    public Rigidbody rb;

    [Header("Movement")]
    public float maxSpeed = 5.0f;
    public float acceleration = 50.0f;
    public float deceleration = 5.0f;
    public float dashDeceleration = 70.0f;
    public float dashTurnSpeed = 4.0f;
    [SerializeField] private bool isMoving = false;

    private Transform mainCamera;

    public bool IsMoving => isMoving;

    public void Initialize(Transform cameraTransform)
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        mainCamera = cameraTransform;
    }

    public Vector3 ComputeCameraRelativeMoveInput(Vector2 moveValue)
    {
        Vector3 forward = mainCamera != null ? mainCamera.forward : Vector3.forward;
        Vector3 right = mainCamera != null ? mainCamera.right : Vector3.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        return (forward * moveValue.y) + (right * moveValue.x);
    }

    public void FixedTickMovement(
        Vector3 moveInput,
        bool isAimingRanged,
        float rangedAimSpeedMultiplier,
        float rangedAimDecelMultiplier,
        bool hasActiveHurtbox,
        float fixedDeltaTime)
    {
        if (rb == null) return;

        float speedMult = Gurindam.Boons.BoonStatModifiers.GetMoveSpeedMultiplier();
        float activeMaxSpeed = (isAimingRanged ? (maxSpeed * rangedAimSpeedMultiplier) : maxSpeed) * speedMult;
        Vector3 targetVelocity = moveInput * activeMaxSpeed;

        Vector3 currentHorizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        Vector3 newHorizontalVelocity;

        if (currentHorizontalVelocity.magnitude > activeMaxSpeed)
        {
            if (moveInput.sqrMagnitude > 0.01f && !hasActiveHurtbox)
            {
                Vector3 inputDir = moveInput.normalized;
                float alignment = Vector3.Dot(currentHorizontalVelocity.normalized, inputDir);

                if (alignment < -0.7f)
                {
                    // Dash-cancel: Negate dash momentum completely and move in input direction immediately
                    newHorizontalVelocity = targetVelocity;
                }
                else
                {
                    // Rotate the velocity vector towards the input direction (preserves magnitude)
                    Vector3 rotatedVelocity = Vector3.RotateTowards(
                        currentHorizontalVelocity,
                        inputDir * currentHorizontalVelocity.magnitude,
                        dashTurnSpeed * fixedDeltaTime,
                        0f
                    );

                    // Decelerate the magnitude down towards the walking maxSpeed
                    newHorizontalVelocity = Vector3.MoveTowards(
                        rotatedVelocity,
                        inputDir * activeMaxSpeed,
                        dashDeceleration * fixedDeltaTime
                    );
                }
            }
            else
            {
                // No input: decelerate straight to zero at the dash deceleration rate
                newHorizontalVelocity = Vector3.MoveTowards(currentHorizontalVelocity, Vector3.zero, dashDeceleration * fixedDeltaTime);
            }
        }
        else
        {
            // Standard walking physics
            float activeDecel = isAimingRanged ? (deceleration * rangedAimDecelMultiplier) : deceleration;
            float currentAccel = (currentHorizontalVelocity.sqrMagnitude > targetVelocity.sqrMagnitude) ? activeDecel : acceleration;
            newHorizontalVelocity = Vector3.MoveTowards(currentHorizontalVelocity, targetVelocity, currentAccel * fixedDeltaTime);
        }

        rb.linearVelocity = new Vector3(newHorizontalVelocity.x, rb.linearVelocity.y, newHorizontalVelocity.z);

        if (moveInput.sqrMagnitude > 0.01f && !hasActiveHurtbox && !isAimingRanged)
        {
            transform.rotation = Quaternion.LookRotation(moveInput);
        }

        isMoving = (moveInput.sqrMagnitude > 0.01f) || (currentHorizontalVelocity.sqrMagnitude > 0.005f);
    }
}
