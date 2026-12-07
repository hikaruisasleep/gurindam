using System;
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

    private int currentComboIndex = 0;
    private float lastAttackTime = -100f;
    private Hurtbox activeHurtbox;

    public bool HasActiveHurtbox => activeHurtbox != null;
    public int CurrentComboIndex => currentComboIndex;
    public float LastAttackTime => lastAttackTime;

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

        lastAttackTime = currentTime;
        currentComboIndex = (currentComboIndex + 1) % normalAttackCombo.Length;
    }
}
