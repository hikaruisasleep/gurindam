using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gurindam.Boons
{
    /// <summary>
    /// World-space orb representing one of the 4 offered Puteri after clearing all waves.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BoonOrb : MonoBehaviour
    {
        [SerializeField] private bool requireInteractKey = true;

        private BoonPrincess princess;
        private Action<BoonOrb> onInteracted;
        private bool playerInRange;
        private bool consumed;

        public BoonPrincess Princess => princess;

        public void Initialize(BoonPrincess assignedPrincess, Action<BoonOrb> interactedCallback)
        {
            princess = assignedPrincess;
            onInteracted = interactedCallback;
            consumed = false;
        }

        private void Update()
        {
            if (consumed || !playerInRange || !requireInteractKey || GameplayTimeController.HasActivePause)
            {
                return;
            }

            bool interactPressed = (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
                                || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
            if (interactPressed)
            {
                Interact();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (consumed || !IsPlayerCollider(other))
            {
                return;
            }

            playerInRange = true;
            if (!requireInteractKey)
            {
                Interact();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (IsPlayerCollider(other))
            {
                playerInRange = false;
            }
        }

        private static bool IsPlayerCollider(Collider other)
        {
            return other.CompareTag("Player") || other.GetComponentInParent<Player>() != null;
        }

        private void Interact()
        {
            if (consumed)
            {
                return;
            }

            consumed = true;
            onInteracted?.Invoke(this);
        }
    }
}
