using System;
using Gurindam.Boons;
using Gurindam.VFX;
using UnityEngine;

/// <summary>
/// Manages Player melee combo stages, combo reset timing, and Hurtbox spawning.
/// </summary>
public class PlayerMeleeCombat : MonoBehaviour
{
    [Serializable]
    public struct ComboStep
    {
        public Hurtbox[] prefabsToSpawn;
    }

    [Header("Attacking")]
    public ComboStep[] normalAttackCombo;
    public Transform spawnPoint;
    public float comboResetDelay = 1.8f;
    public float inputBufferWindow = 0.3f;

    [Header("Slash Ribbon VFX")]
    [SerializeField] private SlashVFXPool slashVfxPool;
    [SerializeField] private Transform vfxAnchor;
    [SerializeField] private Vector3 vfxLocalOffset = new Vector3(0f, 0.25f, 0.5f);
    [SerializeField] private SlashType[] comboSlashTypes = { SlashType.Diagonal, SlashType.Horizontal, SlashType.Finisher };
    [SerializeField] private float normalSlashScale = 1f;
    [SerializeField] private float finisherSlashScale = 1.25f;
    [SerializeField] private float normalHdrMultiplier = 1f;
    [SerializeField] private float finisherHdrMultiplier = 1.6f;

    private int currentComboIndex = 0;
    private float lastAttackTime = -100f;
    private Hurtbox activeHurtbox;

    private void Awake()
    {
        if (slashVfxPool == null)
        {
            slashVfxPool = GetComponentInChildren<SlashVFXPool>(true);
        }
    }

    public bool HasActiveHurtbox => activeHurtbox != null;
    public int CurrentComboIndex => currentComboIndex;
    public float LastAttackTime => lastAttackTime;

    public void SetSlashVfxPool(SlashVFXPool pool)
    {
        slashVfxPool = pool;
    }

    public void StopActiveSlashVfx()
    {
        slashVfxPool?.StopAllActive();
    }

    public void TickComboReset(float currentTime, float lastAttackInputTime)
    {
        if (currentTime - lastAttackInputTime > comboResetDelay)
        {
            currentComboIndex = 0;
        }
    }

    public void FixedTickMelee(
        bool attackRequested,
        Action consumeAttackRequest,
        Vector3 moveInput,
        Func<Vector3, Transform> autoTargetProvider,
        PlayerAnimatorController animController,
        float currentTime)
    {
        if (activeHurtbox == null && animController != null && animController.meleeAttackStage != 0)
        {
            animController.EndMeleeAttack();
        }

        if (!attackRequested || activeHurtbox != null)
        {
            return;
        }

        consumeAttackRequest?.Invoke();
        if (normalAttackCombo == null || normalAttackCombo.Length == 0)
        {
            return;
        }

        int attackStage = currentComboIndex + 1;
        animController?.StartMeleeStage(attackStage);

        Transform target = autoTargetProvider != null ? autoTargetProvider(moveInput) : null;
        float targetDistance = Mathf.Infinity;
        if (target != null)
        {
            Vector3 attackDirection = target.position - transform.position;
            attackDirection.y = 0f;
            attackDirection.Normalize();

            if (attackDirection != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(attackDirection);
            }

            Vector3 playerPosPlane = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 targetPosPlane = new Vector3(target.position.x, 0f, target.position.z);
            targetDistance = Vector3.Distance(playerPosPlane, targetPosPlane);
        }

        bool isFinisher = currentComboIndex == normalAttackCombo.Length - 1;
        ComboStep currentStep = normalAttackCombo[currentComboIndex];
        if (currentStep.prefabsToSpawn != null)
        {
            foreach (Hurtbox prefab in currentStep.prefabsToSpawn)
            {
                if (prefab != null && spawnPoint != null)
                {
                    Hurtbox newHurtbox = Instantiate(prefab, spawnPoint);

                    if (target != null && targetDistance < spawnPoint.localPosition.z)
                    {
                        Vector3 localTargetPos = spawnPoint.InverseTransformPoint(target.position);
                        newHurtbox.transform.localPosition = new Vector3(
                            localTargetPos.x + newHurtbox.transform.localPosition.x,
                            newHurtbox.transform.localPosition.y,
                            localTargetPos.z + newHurtbox.transform.localPosition.z
                        );
                    }

                    newHurtbox.ConfigureAttack(HurtboxAttackType.Melee, isFinisher);
                    newHurtbox.Initialize(gameObject, newHurtbox.transform.forward);
                    activeHurtbox = newHurtbox;
                }
            }
        }

        SpawnMeleeSlashVfx(currentComboIndex, isFinisher);

        lastAttackTime = currentTime;
        currentComboIndex = (currentComboIndex + 1) % normalAttackCombo.Length;
    }

    private void SpawnMeleeSlashVfx(int comboIndex, bool isFinisher)
    {
        if (slashVfxPool == null)
        {
            return;
        }

        SlashType slashType = isFinisher ? SlashType.Finisher : SlashType.Horizontal;
        if (comboSlashTypes != null && comboSlashTypes.Length > 0)
        {
            slashType = comboSlashTypes[comboIndex % comboSlashTypes.Length];
        }

        Transform anchor = vfxAnchor != null ? vfxAnchor : transform;
        float scale = isFinisher ? finisherSlashScale : normalSlashScale;
        float hdrMult = isFinisher ? finisherHdrMultiplier : normalHdrMultiplier;
        float attackSpeedMult = BoonStatModifiers.GetAttackSpeedMultiplier();
        float playbackSpeed = attackSpeedMult > 0f ? attackSpeedMult : 1f;
        slashVfxPool.SpawnSlash(slashType, anchor, vfxLocalOffset, Vector3.zero, true, scale, hdrMult, playbackSpeed);
    }
}
