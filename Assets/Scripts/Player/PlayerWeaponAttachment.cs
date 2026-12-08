using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Attaches and toggles the Scholar's Feather Pen (or weapon prefab/instance) on the hand bone
/// during melee attacks and optional charged-attack states.
/// </summary>
public class PlayerWeaponAttachment : MonoBehaviour
{
    private static readonly string[] DefaultHandBoneAliases =
    {
        "RightHand",
        "Hand_R",
        "hand.R",
        "mixamorig:RightHand"
    };

    [Header("References")]
    [SerializeField] private PlayerAnimatorController animatorController;
    [SerializeField] private Animator targetAnimator;
    [SerializeField] private GameObject weaponPrefab;
    [SerializeField] private GameObject existingWeaponInstance;

    [Header("Hand Socket")]
    [SerializeField] private Transform handSocket;
    [SerializeField] private HumanBodyBones handBone = HumanBodyBones.RightHand;
    [SerializeField] private string fallbackBoneName = "RightHand";
    [SerializeField] private Vector3 gripLocalPosition = Vector3.zero;
    [SerializeField] private Vector3 gripLocalEulerAngles = Vector3.zero;
    [SerializeField] private Vector3 gripLocalScale = Vector3.one;

    [Header("Idle & Holster")]
    [SerializeField] private bool hideWhenIdle = true;
    [SerializeField] private Transform holsterSocket;
    [SerializeField] private Vector3 holsterLocalPosition = Vector3.zero;
    [SerializeField] private Vector3 holsterLocalEulerAngles = Vector3.zero;
    [SerializeField] private Vector3 holsterLocalScale = Vector3.one;
    [SerializeField] private bool showDuringChargedAttack = false;

    private GameObject weaponInstance;
    private Transform resolvedHandSocket;
    private bool initialized;
    private bool eventsBound;
    private bool isEquippedInHand;
    private bool isMeleeActive;
    private bool isChargeActive;

    public bool IsEquippedInHand => isEquippedInHand;
    public Transform ResolvedHandSocket => resolvedHandSocket;
    public GameObject WeaponInstance => weaponInstance;

    private void Start()
    {
        Initialize();
    }

    private void OnDestroy()
    {
        UnbindEvents();
    }

    /// <summary>
    /// Configures references for EditMode tests or runtime injection before calling Initialize().
    /// </summary>
    public void ConfigureForTest(
        PlayerAnimatorController controller,
        Transform explicitHandSocket,
        GameObject weaponInstanceOrPrefab,
        bool hideIdle = true,
        Transform holster = null,
        bool showOnCharge = false)
    {
        animatorController = controller;
        handSocket = explicitHandSocket;
        if (weaponInstanceOrPrefab != null && weaponInstanceOrPrefab.scene.IsValid())
        {
            existingWeaponInstance = weaponInstanceOrPrefab;
            weaponPrefab = null;
        }
        else
        {
            weaponPrefab = weaponInstanceOrPrefab;
            existingWeaponInstance = null;
        }

        hideWhenIdle = hideIdle;
        holsterSocket = holster;
        showDuringChargedAttack = showOnCharge;
    }

    /// <summary>
    /// Updates local grip offsets applied when the weapon is equipped to the hand socket.
    /// </summary>
    public void SetGripOffsets(Vector3 localPos, Vector3 localEuler, Vector3 localScale)
    {
        gripLocalPosition = localPos;
        gripLocalEulerAngles = localEuler;
        gripLocalScale = localScale;
    }

    /// <summary>
    /// Updates local holster offsets applied when hideWhenIdle is false and holsterSocket is assigned.
    /// </summary>
    public void SetHolsterOffsets(Vector3 localPos, Vector3 localEuler, Vector3 localScale)
    {
        holsterLocalPosition = localPos;
        holsterLocalEulerAngles = localEuler;
        holsterLocalScale = localScale;
    }

    /// <summary>
    /// Resolves the hand socket, creates or binds the weapon instance, subscribes to animator events,
    /// and sets the initial idle state. Idempotent.
    /// </summary>
    public void Initialize(PlayerAnimatorController controllerOverride = null)
    {
        if (controllerOverride != null)
        {
            animatorController = controllerOverride;
        }

        if (initialized)
        {
            BindEvents();
            return;
        }

        initialized = true;

        if (animatorController == null)
        {
            animatorController = GetComponent<PlayerAnimatorController>();
        }

        if (targetAnimator == null)
        {
            targetAnimator = animatorController != null && animatorController.animator != null
                ? animatorController.animator
                : GetComponentInChildren<Animator>(true);
        }

        resolvedHandSocket = ResolveHandSocket();
        EnsureWeaponInstance();
        BindEvents();
        UnequipToIdle();
    }

    /// <summary>
    /// Equips the weapon to the resolved hand socket with configured grip offsets and activates it.
    /// </summary>
    public void EquipToHand()
    {
        if (!initialized)
        {
            Initialize();
        }

        if (weaponInstance == null)
        {
            return;
        }

        if (resolvedHandSocket == null)
        {
            resolvedHandSocket = ResolveHandSocket();
        }

        if (resolvedHandSocket != null)
        {
            weaponInstance.transform.SetParent(resolvedHandSocket, false);
        }

        weaponInstance.transform.localPosition = gripLocalPosition;
        weaponInstance.transform.localRotation = Quaternion.Euler(gripLocalEulerAngles);
        weaponInstance.transform.localScale = gripLocalScale;
        weaponInstance.SetActive(true);
        isEquippedInHand = true;
    }

    /// <summary>
    /// Returns the weapon to its idle state (hidden when hideWhenIdle is true, or holstered if configured).
    /// </summary>
    public void UnequipToIdle()
    {
        isEquippedInHand = false;

        if (weaponInstance == null)
        {
            return;
        }

        if (hideWhenIdle)
        {
            weaponInstance.SetActive(false);
            return;
        }

        if (holsterSocket != null)
        {
            weaponInstance.transform.SetParent(holsterSocket, false);
            weaponInstance.transform.localPosition = holsterLocalPosition;
            weaponInstance.transform.localRotation = Quaternion.Euler(holsterLocalEulerAngles);
            weaponInstance.transform.localScale = holsterLocalScale;
        }

        weaponInstance.SetActive(true);
    }

    /// <summary>
    /// Immediately hides the weapon (e.g. on player death).
    /// </summary>
    public void HideImmediate()
    {
        isMeleeActive = false;
        isChargeActive = false;
        isEquippedInHand = false;

        if (weaponInstance != null)
        {
            weaponInstance.SetActive(false);
        }
    }

    private void EnsureWeaponInstance()
    {
        if (weaponInstance != null)
        {
            return;
        }

        if (existingWeaponInstance != null)
        {
            weaponInstance = existingWeaponInstance;
        }
        else if (weaponPrefab != null)
        {
            Transform parent = resolvedHandSocket != null ? resolvedHandSocket : transform;
            weaponInstance = Instantiate(weaponPrefab, parent);
            weaponInstance.name = weaponPrefab.name;
        }
    }

    private Transform ResolveHandSocket()
    {
        if (handSocket != null)
        {
            return handSocket;
        }

        if (targetAnimator != null && targetAnimator.isHuman)
        {
            Transform humanBone = targetAnimator.GetBoneTransform(handBone);
            if (humanBone != null)
            {
                return humanBone;
            }
        }

        Transform searchRoot = targetAnimator != null ? targetAnimator.transform : transform;
        if (!string.IsNullOrEmpty(fallbackBoneName))
        {
            Transform exact = FindBoneRecursive(searchRoot, fallbackBoneName, exactMatch: true);
            if (exact != null)
            {
                return exact;
            }

            Transform partial = FindBoneRecursive(searchRoot, fallbackBoneName, exactMatch: false);
            if (partial != null)
            {
                return partial;
            }
        }

        for (int i = 0; i < DefaultHandBoneAliases.Length; i++)
        {
            Transform alias = FindBoneRecursive(searchRoot, DefaultHandBoneAliases[i], exactMatch: true);
            if (alias != null)
            {
                return alias;
            }
        }

        return null;
    }

    private static Transform FindBoneRecursive(Transform root, string targetName, bool exactMatch)
    {
        if (root == null || string.IsNullOrEmpty(targetName))
        {
            return null;
        }

        if (exactMatch)
        {
            if (string.Equals(root.name, targetName, StringComparison.OrdinalIgnoreCase))
            {
                return root;
            }
        }
        else if (root.name.IndexOf(targetName, StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return root;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindBoneRecursive(root.GetChild(i), targetName, exactMatch);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private void BindEvents()
    {
        if (eventsBound || animatorController == null)
        {
            return;
        }

        if (animatorController.onMeleeAttack == null) animatorController.onMeleeAttack = new UnityEvent<int>();
        if (animatorController.onMeleeAttackEnd == null) animatorController.onMeleeAttackEnd = new UnityEvent();
        if (animatorController.onChargingAttackStateChanged == null) animatorController.onChargingAttackStateChanged = new UnityEvent<bool>();

        animatorController.onMeleeAttack.AddListener(HandleMeleeAttackStart);
        animatorController.onMeleeAttackEnd.AddListener(HandleMeleeAttackEnd);
        animatorController.onChargingAttackStateChanged.AddListener(HandleChargingStateChanged);
        eventsBound = true;
    }

    private void UnbindEvents()
    {
        if (!eventsBound || animatorController == null)
        {
            return;
        }

        animatorController.onMeleeAttack?.RemoveListener(HandleMeleeAttackStart);
        animatorController.onMeleeAttackEnd?.RemoveListener(HandleMeleeAttackEnd);
        animatorController.onChargingAttackStateChanged?.RemoveListener(HandleChargingStateChanged);
        eventsBound = false;
    }

    private void HandleMeleeAttackStart(int _)
    {
        isMeleeActive = true;
        EquipToHand();
    }

    private void HandleMeleeAttackEnd()
    {
        isMeleeActive = false;
        if (showDuringChargedAttack && isChargeActive)
        {
            EquipToHand();
            return;
        }

        UnequipToIdle();
    }

    private void HandleChargingStateChanged(bool charging)
    {
        isChargeActive = charging;
        if (!showDuringChargedAttack)
        {
            return;
        }

        if (charging)
        {
            EquipToHand();
        }
        else if (!isMeleeActive)
        {
            UnequipToIdle();
        }
    }
}
