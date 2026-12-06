using UnityEngine;

/// <summary>
/// Manages Player charged ranged attack (Inscribed Gurindam), aim line renderers, and Cinemachine camera zoom.
/// </summary>
public class PlayerRangedCombat : MonoBehaviour
{
    [Header("Ranged Attack (Alt-Attack)")]
    public Hurtbox rangedAttackPrefab;
    public Transform spawnPoint;
    public LineRenderer aimLineRenderer;
    public LineRenderer aimGhostLineRenderer;
    public float chargedAttackDuration = 0.5f;
    public float rangedAttackRange = 10f;
    [SerializeField] private float rangedAttackCooldown = 2.0f;
    public Color chargingColor = Color.red;
    public Color chargedColor = Color.green;
    public Color ghostLineColor = new Color(0.5f, 0.5f, 0.5f, 0.2f);

    [Header("Ranged Aim Movement Modifiers")]
    public float rangedAimSpeedMultiplier = 0.4f;
    public float rangedAimDecelMultiplier = 0.3f;

    [Header("Ranged Aim Camera Zoom")]
    public Unity.Cinemachine.CinemachineCamera virtualCamera;
    public float rangedAimCameraZoomSizeAdd = 1.5f;
    public float cameraZoomInSpeed = 8f;

    private float defaultCameraSize = 5f;
    [SerializeField] private float currentZoomPercent = 0f;
    [SerializeField] private bool isAimingRanged = false;
    [SerializeField] private float altAttackHoldStartTime = 0f;
    private float zoomResetStartPercent = 0f;
    private float zoomInProgress = 1f;
    private bool wasAimingRanged = false;
    private float rangedCooldownTimer = 0f;

    public float EffectiveChargeDuration =>
        chargedAttackDuration * Gurindam.Boons.BoonStatModifiers.GetRangedChargeDurationMultiplier();

    public bool IsAimingRanged => isAimingRanged;
    public float CurrentZoomPercent => currentZoomPercent;

    public void RefundRangedCooldown(float seconds)
    {
        rangedCooldownTimer = Mathf.Max(0f, rangedCooldownTimer - seconds);
    }

    public void Initialize()
    {
        if (virtualCamera != null)
        {
            defaultCameraSize = virtualCamera.Lens.OrthographicSize;
        }

        if (aimLineRenderer != null)
        {
            aimLineRenderer.enabled = false;
            aimLineRenderer.positionCount = 0;
        }
    }

    public void TickRanged(
        bool controlsEnabled,
        bool altPressedThisFrame,
        bool altIsPressed,
        Vector3 mouseWorldPos,
        float currentTime,
        float deltaTime,
        PlayerAnimatorController animController)
    {
        if (rangedCooldownTimer > 0f)
        {
            rangedCooldownTimer = Mathf.Max(0f, rangedCooldownTimer - deltaTime);
        }

        if (controlsEnabled && altPressedThisFrame && rangedCooldownTimer <= 0f)
        {
            isAimingRanged = true;
            altAttackHoldStartTime = currentTime;
            animController?.StartChargingAttack();

            if (aimLineRenderer != null)
            {
                aimLineRenderer.positionCount = 2;
                aimLineRenderer.enabled = true;
            }
            if (aimGhostLineRenderer != null)
            {
                aimGhostLineRenderer.positionCount = 2;
                aimGhostLineRenderer.enabled = true;
            }
        }

        if (isAimingRanged)
        {
            Vector3 playerFootPos = transform.position;
            Vector3 aimDir = mouseWorldPos - playerFootPos;
            aimDir.y = 0f;
            aimDir.Normalize();
            if (aimDir == Vector3.zero)
            {
                aimDir = transform.forward;
            }

            Vector3 targetAimPos = playerFootPos + aimDir * rangedAttackRange;
            float effCharge = EffectiveChargeDuration;
            float chargePercent = effCharge > 0f ? Mathf.Clamp01((currentTime - altAttackHoldStartTime) / effCharge) : 1f;
            bool isCharged = chargePercent >= 1.0f;

            if (aimGhostLineRenderer != null)
            {
                aimGhostLineRenderer.SetPosition(0, playerFootPos);
                aimGhostLineRenderer.SetPosition(1, targetAimPos);

                Color currentGhostColor = isCharged ? chargedColor : ghostLineColor;
                aimGhostLineRenderer.startColor = currentGhostColor;
                aimGhostLineRenderer.endColor = currentGhostColor;
            }

            if (aimLineRenderer != null)
            {
                Vector3 currentTargetPos = Vector3.Lerp(playerFootPos, targetAimPos, chargePercent);
                Vector3 yOffset = Vector3.up * 0.01f;
                aimLineRenderer.SetPosition(0, playerFootPos + yOffset);
                aimLineRenderer.SetPosition(1, currentTargetPos + yOffset);

                Color currentColor = isCharged ? chargedColor : chargingColor;
                aimLineRenderer.startColor = currentColor;
                aimLineRenderer.endColor = currentColor;
            }

            transform.rotation = Quaternion.LookRotation(aimDir);

            if (!altIsPressed)
            {
                isAimingRanged = false;
                animController?.StopChargingAttack();

                DisableAimRenderers();

                if (currentTime - altAttackHoldStartTime >= EffectiveChargeDuration)
                {
                    FireRangedAttack(targetAimPos);
                    animController?.TriggerChargeAttackRelease();
                }
                else
                {
                    animController?.CancelChargeAttackRelease();
                    Debug.Log($"Ranged attack cancelled: charged for {currentTime - altAttackHoldStartTime:F2}s (minimum is {chargedAttackDuration}s).");
                }
            }
        }

        if (isAimingRanged)
        {
            float effDur = EffectiveChargeDuration;
            currentZoomPercent = effDur > 0f ? Mathf.Clamp01((currentTime - altAttackHoldStartTime) / effDur) : 1f;
            wasAimingRanged = true;
        }
        else
        {
            if (wasAimingRanged)
            {
                wasAimingRanged = false;
                zoomResetStartPercent = currentZoomPercent;
                zoomInProgress = 0f;
            }

            if (zoomInProgress < 1f)
            {
                zoomInProgress = Mathf.Min(1f, zoomInProgress + cameraZoomInSpeed * deltaTime);
                float t = zoomInProgress;
                float easedProgress = 1f - (1f - t) * (1f - t) * (1f - t);
                currentZoomPercent = Mathf.Lerp(zoomResetStartPercent, 0f, easedProgress);
            }
            else
            {
                currentZoomPercent = 0f;
            }
        }

        if (virtualCamera != null)
        {
            float targetSize = Mathf.Lerp(defaultCameraSize, defaultCameraSize + rangedAimCameraZoomSizeAdd, currentZoomPercent);
            var lens = virtualCamera.Lens;
            lens.OrthographicSize = targetSize;
            virtualCamera.Lens = lens;
        }
    }

    public void CancelAiming(PlayerAnimatorController animController, string reason = null)
    {
        if (!isAimingRanged) return;

        isAimingRanged = false;
        animController?.CancelChargeAttackRelease();
        animController?.StopChargingAttack();
        DisableAimRenderers();

        if (!string.IsNullOrEmpty(reason))
        {
            Debug.Log(reason);
        }
    }

    private void DisableAimRenderers()
    {
        if (aimLineRenderer != null)
        {
            aimLineRenderer.enabled = false;
            aimLineRenderer.positionCount = 0;
        }
        if (aimGhostLineRenderer != null)
        {
            aimGhostLineRenderer.enabled = false;
            aimGhostLineRenderer.positionCount = 0;
        }
    }

    private void FireRangedAttack(Vector3 targetPosition)
    {
        if (rangedAttackPrefab == null) return;

        Vector3 spawnPos = spawnPoint != null ? spawnPoint.position : transform.position;
        Vector3 fireDir = targetPosition - spawnPos;
        fireDir.y = 0f;
        fireDir.Normalize();

        if (fireDir == Vector3.zero)
        {
            fireDir = transform.forward;
        }

        rangedCooldownTimer = rangedAttackCooldown;
        Hurtbox projectile = Instantiate(rangedAttackPrefab, spawnPos, Quaternion.LookRotation(fireDir));
        projectile.ConfigureAttack(HurtboxAttackType.Ranged, false, HandleRangedProjectileFinished);
        projectile.Initialize(gameObject, fireDir);

        Debug.Log("Fired Ranged Attack (Inscribed Gurindam) towards: " + targetPosition);
    }

    private void HandleRangedProjectileFinished(int hitCount)
    {
        if (hitCount >= 2)
        {
            float refund = Gurindam.Boons.BoonStatModifiers.GetMultiHitCooldownRefundSeconds();
            if (refund > 0f)
            {
                RefundRangedCooldown(refund);
            }
        }
    }
}
