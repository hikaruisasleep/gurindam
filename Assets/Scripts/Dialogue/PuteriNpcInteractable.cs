using System;
using System.Collections.Generic;
using Gurindam.Boons;
using Gurindam.SaveSystem;
using UnityEngine;

namespace Gurindam.Dialogue
{
    /// <summary>
    /// Hub NPC interaction anchor for a Puteri in Arena.unity.
    /// Registers with <see cref="HubInteractionController"/> on player trigger entry,
    /// selects sequences via <see cref="DialogueSequenceSelector"/>, and turns smoothly to face the player.
    /// </summary>
    public class PuteriNpcInteractable : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private BoonPrincess princess = BoonPrincess.MayangSari;
        [SerializeField] private DialogueSpeaker speaker;

        [Header("Hub Dialogue")]
        [SerializeField] private List<DialogueSequence> hubSequences = new List<DialogueSequence>();
        [SerializeField] private DialogueSequence fallbackSequence;

        [Header("Interaction & Visuals")]
        [SerializeField] private Collider interactionTrigger;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private bool facePlayerOnInteract = true;
        [SerializeField] private float turnSpeed = 8f;
        [SerializeField] private GameObject focusIndicator;

        private Func<string, bool> cachedHasSeenPredicate;
        private bool isTurningToTarget;
        private Quaternion targetVisualRotation;
        private bool isPlayerInRange;

        public BoonPrincess Princess => princess;
        public DialogueSpeaker Speaker => speaker;
        public string DisplayName => speaker != null && !string.IsNullOrEmpty(speaker.DisplayName)
            ? speaker.DisplayName
            : princess.ToString();
        public Transform VisualRoot => visualRoot != null ? visualRoot : transform;
        public IReadOnlyList<DialogueSequence> HubSequences => hubSequences;
        public DialogueSequence FallbackSequence => fallbackSequence;
        public bool IsPlayerInRange => isPlayerInRange;

        private void Reset()
        {
            ResolveInteractionTrigger();
            if (interactionTrigger != null)
            {
                interactionTrigger.isTrigger = true;
            }
        }

        private void Awake()
        {
            cachedHasSeenPredicate = HasSeenInActiveProfile;
            ResolveInteractionTrigger();

            if (interactionTrigger != null)
            {
                interactionTrigger.isTrigger = true;
            }
            else
            {
                Debug.Assert(false, "[PuteriNpcInteractable] interactionTrigger is not assigned.", this);
            }

            if (focusIndicator != null)
            {
                focusIndicator.SetActive(false);
            }
        }

        private void OnDisable()
        {
            CleanupInteractionState();
        }

        private void OnDestroy()
        {
            CleanupInteractionState();
        }

        private void Update()
        {
            if (!isTurningToTarget)
            {
                return;
            }

            Transform targetTransform = VisualRoot;
            float step = Mathf.Max(0.01f, turnSpeed) * Time.unscaledDeltaTime;
            targetTransform.rotation = Quaternion.Slerp(targetTransform.rotation, targetVisualRotation, Mathf.Clamp01(step));

            if (Quaternion.Angle(targetTransform.rotation, targetVisualRotation) <= 0.5f)
            {
                targetTransform.rotation = targetVisualRotation;
                isTurningToTarget = false;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsPlayerBodyCollider(other, out Player player))
            {
                return;
            }

            isPlayerInRange = true;
            HubInteractionController controller = HubInteractionController.ActiveInstance;
            if (controller != null)
            {
                controller.RegisterInRange(this, player);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsPlayerBodyCollider(other, out _))
            {
                return;
            }

            isPlayerInRange = false;
            HubInteractionController controller = HubInteractionController.ActiveInstance;
            if (controller != null)
            {
                controller.UnregisterInRange(this);
            }
        }

        public void SetFocused(bool focused)
        {
            if (focusIndicator != null && focusIndicator.activeSelf != focused)
            {
                focusIndicator.SetActive(focused);
            }
        }

        public void FacePosition(Vector3 worldPosition)
        {
            if (!facePlayerOnInteract)
            {
                return;
            }

            Transform targetTransform = VisualRoot;
            Vector3 direction = worldPosition - targetTransform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            targetVisualRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            isTurningToTarget = true;
        }

        /// <summary>
        /// Resolves this Puteri's total boon route count from <see cref="SaveProfileData"/>,
        /// falling back to <see cref="BoonManager"/> or 0 when no save profile is loaded.
        /// </summary>
        public int ResolveRouteCount()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.ActiveProfile != null)
            {
                return SaveManager.Instance.ActiveProfile.GetPrincessRouteCount(princess.ToString());
            }

            if (BoonManager.Instance != null)
            {
                return BoonManager.Instance.GetPrincessTotalRouteCount(princess);
            }

            return 0;
        }

        /// <summary>
        /// Selects the best hub dialogue sequence for the active save profile's route count and seen state.
        /// </summary>
        public DialogueSequence SelectSequence()
        {
            if (cachedHasSeenPredicate == null)
            {
                cachedHasSeenPredicate = HasSeenInActiveProfile;
            }

            return SelectSequence(ResolveRouteCount(), cachedHasSeenPredicate);
        }

        /// <summary>
        /// Selects the best hub dialogue sequence using explicit route count and seen-state predicate.
        /// </summary>
        public DialogueSequence SelectSequence(int routeCount, Func<string, bool> hasSeenPredicate)
        {
            DialogueSequence best = DialogueSequenceSelector.SelectBestSequence(hubSequences, routeCount, hasSeenPredicate);
            if (best != null)
            {
                return best;
            }

            return fallbackSequence != null && fallbackSequence.Lines != null && fallbackSequence.Lines.Count > 0
                ? fallbackSequence
                : null;
        }

        private void CleanupInteractionState()
        {
            isPlayerInRange = false;
            isTurningToTarget = false;
            SetFocused(false);

            HubInteractionController controller = HubInteractionController.ActiveInstance;
            if (controller != null)
            {
                controller.UnregisterInRange(this);
            }
        }

        private void ResolveInteractionTrigger()
        {
            if (interactionTrigger != null)
            {
                return;
            }

            Transform triggerChild = transform.Find("InteractionTrigger");
            if (triggerChild != null)
            {
                interactionTrigger = triggerChild.GetComponent<Collider>();
                if (interactionTrigger != null)
                {
                    return;
                }
            }

            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null && colliders[i].isTrigger)
                {
                    interactionTrigger = colliders[i];
                    return;
                }
            }
        }

        private static bool HasSeenInActiveProfile(string sequenceId)
        {
            return SaveManager.Instance != null
                && SaveManager.Instance.ActiveProfile != null
                && SaveManager.Instance.ActiveProfile.HasSeenDialogue(sequenceId);
        }

        private static bool IsPlayerBodyCollider(Collider other, out Player player)
        {
            player = null;
            if (other == null || other.isTrigger)
            {
                return false;
            }

            if (other.GetComponent<Hurtbox>() != null)
            {
                return false;
            }

            player = other.GetComponentInParent<Player>();
            if (player != null)
            {
                return true;
            }

            return other.CompareTag("Player");
        }
    }
}
