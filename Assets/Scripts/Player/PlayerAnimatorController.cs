using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Manages Player Animator parameter hashes, animation state properties, and animation UnityEvents.
/// </summary>
public class PlayerAnimatorController : MonoBehaviour
{
    [Header("Animation")]
    public Animator animator;

    [Header("Animation States")]
    [SerializeField] private bool _isWalking = false;
    [SerializeField] private bool _isDashing = false;
    [SerializeField] private bool _isMeleeAttack1 = false;
    [SerializeField] private bool _isMeleeAttack2 = false;
    [SerializeField] private bool _isMeleeAttack3 = false;
    [SerializeField] private bool _isChargingAttack = false;
    [SerializeField] private bool _chargeAttackRelease = false;
    [SerializeField] private int _meleeAttackStage = 0;
    [SerializeField] private bool _isBlowback = false;
    [SerializeField] private int _blowbackStage = 0;

    public bool isWalking { get => _isWalking; private set => _isWalking = value; }
    public bool isDashing { get => _isDashing; private set => _isDashing = value; }
    public bool isMeleeAttack1 { get => _isMeleeAttack1; private set => _isMeleeAttack1 = value; }
    public bool isMeleeAttack2 { get => _isMeleeAttack2; private set => _isMeleeAttack2 = value; }
    public bool isMeleeAttack3 { get => _isMeleeAttack3; private set => _isMeleeAttack3 = value; }
    public bool isChargingAttack { get => _isChargingAttack; private set => _isChargingAttack = value; }
    public bool chargeAttackRelease { get => _chargeAttackRelease; private set => _chargeAttackRelease = value; }
    public int meleeAttackStage { get => _meleeAttackStage; private set => _meleeAttackStage = value; }
    public bool isMeleeAttack => _isMeleeAttack1 || _isMeleeAttack2 || _isMeleeAttack3;
    public bool isBlowback { get => _isBlowback; private set => _isBlowback = value; }
    public int blowbackStage { get => _blowbackStage; private set => _blowbackStage = value; }

    [Header("Animation Events")]
    public UnityEvent<bool> onWalkingStateChanged;
    public UnityEvent<bool> onDashingStateChanged;
    public UnityEvent onDashStart;
    public UnityEvent onMeleeAttack1;
    public UnityEvent onMeleeAttack2;
    public UnityEvent onMeleeAttack3;
    public UnityEvent<int> onMeleeAttack;
    public UnityEvent onMeleeAttackEnd;
    public UnityEvent<bool> onChargingAttackStateChanged;
    public UnityEvent onChargeAttackRelease;

    private readonly HashSet<int> animatorParamHashes = new HashSet<int>();
    static readonly int AnimIsWalking = Animator.StringToHash("isWalking");
    static readonly int AnimIsDashing = Animator.StringToHash("isDashing");
    static readonly int AnimDashTrigger = Animator.StringToHash("dash");
    static readonly int AnimIsMeleeAttack = Animator.StringToHash("isMeleeAttack");
    static readonly int AnimIsMeleeAttack1 = Animator.StringToHash("isMeleeAttack1");
    static readonly int AnimIsMeleeAttack2 = Animator.StringToHash("isMeleeAttack2");
    static readonly int AnimIsMeleeAttack3 = Animator.StringToHash("isMeleeAttack3");
    static readonly int AnimMeleeAttack1 = Animator.StringToHash("meleeAttack1");
    static readonly int AnimMeleeAttack2 = Animator.StringToHash("meleeAttack2");
    static readonly int AnimMeleeAttack3 = Animator.StringToHash("meleeAttack3");
    static readonly int AnimMeleeAttackStage = Animator.StringToHash("meleeAttackStage");
    static readonly int AnimIsChargingAttack = Animator.StringToHash("isChargingAttack");
    static readonly int AnimChargeAttackRelease = Animator.StringToHash("chargeAttackRelease");
    static readonly int AnimIsBlowback = Animator.StringToHash("isBlowback");
    static readonly int AnimBlowbackStage = Animator.StringToHash("blowbackStage");
    static readonly int AnimUkemiTrigger = Animator.StringToHash("ukemi");
    static readonly int AnimDieTrigger = Animator.StringToHash("die");

    public void Initialize()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
        animatorParamHashes.Clear();
        if (animator != null)
        {
            foreach (var p in animator.parameters)
            {
                animatorParamHashes.Add(p.nameHash);
            }
        }
    }

    public void SetWalking(bool walkingNow)
    {
        if (walkingNow != isWalking)
        {
            isWalking = walkingNow;
            onWalkingStateChanged?.Invoke(isWalking);
            SetAnimBool(AnimIsWalking, isWalking);
        }
    }

    public void SetDashing(bool dashingNow)
    {
        if (dashingNow != isDashing)
        {
            isDashing = dashingNow;
            onDashingStateChanged?.Invoke(isDashing);
            SetAnimBool(AnimIsDashing, isDashing);
        }
    }

    public void TriggerDash()
    {
        onDashStart?.Invoke();
        SetAnimTrigger(AnimDashTrigger);
    }

    public void StartMeleeStage(int attackStage)
    {
        meleeAttackStage = attackStage;
        isMeleeAttack1 = (attackStage == 1);
        isMeleeAttack2 = (attackStage == 2);
        isMeleeAttack3 = (attackStage == 3);

        onMeleeAttack?.Invoke(attackStage);
        if (attackStage == 1) onMeleeAttack1?.Invoke();
        else if (attackStage == 2) onMeleeAttack2?.Invoke();
        else if (attackStage == 3) onMeleeAttack3?.Invoke();

        SetAnimBool(AnimIsMeleeAttack, true);
        SetAnimBool(AnimIsMeleeAttack1, isMeleeAttack1);
        SetAnimBool(AnimIsMeleeAttack2, isMeleeAttack2);
        SetAnimBool(AnimIsMeleeAttack3, isMeleeAttack3);
        SetAnimInt(AnimMeleeAttackStage, meleeAttackStage);
        SetAnimTrigger(attackStage == 1 ? AnimMeleeAttack1 : (attackStage == 2 ? AnimMeleeAttack2 : AnimMeleeAttack3));
    }

    public void EndMeleeAttack()
    {
        meleeAttackStage = 0;
        isMeleeAttack1 = false;
        isMeleeAttack2 = false;
        isMeleeAttack3 = false;
        onMeleeAttackEnd?.Invoke();
        SetAnimBool(AnimIsMeleeAttack, false);
        SetAnimBool(AnimIsMeleeAttack1, false);
        SetAnimBool(AnimIsMeleeAttack2, false);
        SetAnimBool(AnimIsMeleeAttack3, false);
        SetAnimInt(AnimMeleeAttackStage, 0);
    }

    public void StartChargingAttack()
    {
        isChargingAttack = true;
        chargeAttackRelease = false;
        onChargingAttackStateChanged?.Invoke(true);
        SetAnimBool(AnimIsChargingAttack, true);
        SetAnimBool(AnimChargeAttackRelease, false);
        ResetAnimTrigger(AnimChargeAttackRelease);
    }

    public void StopChargingAttack()
    {
        if (isChargingAttack)
        {
            isChargingAttack = false;
            onChargingAttackStateChanged?.Invoke(false);
            SetAnimBool(AnimIsChargingAttack, false);
        }
    }

    public void TriggerChargeAttackRelease()
    {
        chargeAttackRelease = true;
        onChargeAttackRelease?.Invoke();
        SetAnimTrigger(AnimChargeAttackRelease);
        SetAnimBool(AnimChargeAttackRelease, true);
    }

    public void CancelChargeAttackRelease()
    {
        chargeAttackRelease = false;
        SetAnimBool(AnimChargeAttackRelease, false);
        ResetAnimTrigger(AnimChargeAttackRelease);
    }

    public void SetBlowbackState(PlayerBlowbackState state)
    {
        bool active = state != PlayerBlowbackState.None;
        int stage = (int)state;
        if (isBlowback != active || blowbackStage != stage)
        {
            isBlowback = active;
            blowbackStage = stage;
            SetAnimBool(AnimIsBlowback, isBlowback);
            SetAnimInt(AnimBlowbackStage, blowbackStage);
        }
    }

    public void TriggerUkemi()
    {
        SetAnimTrigger(AnimUkemiTrigger);
    }

    public void TriggerDeath()
    {
        SetAnimTrigger(AnimDieTrigger);
    }

    public void LateTick()
    {
        chargeAttackRelease = false;
        SetAnimBool(AnimChargeAttackRelease, false);
    }

    private void SetAnimBool(int hash, bool value)
    {
        if (animator != null && animatorParamHashes.Contains(hash))
        {
            animator.SetBool(hash, value);
        }
    }

    private void SetAnimTrigger(int hash)
    {
        if (animator != null && animatorParamHashes.Contains(hash))
        {
            animator.SetTrigger(hash);
        }
    }

    private void ResetAnimTrigger(int hash)
    {
        if (animator != null && animatorParamHashes.Contains(hash))
        {
            animator.ResetTrigger(hash);
        }
    }

    private void SetAnimInt(int hash, int value)
    {
        if (animator != null && animatorParamHashes.Contains(hash))
        {
            animator.SetInteger(hash, value);
        }
    }
}
