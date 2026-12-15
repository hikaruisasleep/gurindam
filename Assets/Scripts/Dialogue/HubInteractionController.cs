using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gurindam.Dialogue
{
    /// <summary>
    /// Scene controller arbitrating proximity focus among Arena Puteri NPCs,
    /// driving <see cref="InteractionPromptUI"/>, and launching hub conversations via <see cref="DialogueManager"/>.
    /// </summary>
    public class HubInteractionController : MonoBehaviour
    {
        public static HubInteractionController ActiveInstance { get; private set; }

        [Header("UI")]
        [SerializeField] private InteractionPromptUI promptUI;
        [SerializeField] private string promptFormat = "[F] Speak with {0}";

        [Header("Timing")]
        [SerializeField] private float postDialogueCooldown = 0.25f;

        private readonly List<PuteriNpcInteractable> inRangeNpcs = new List<PuteriNpcInteractable>(8);

        private PuteriNpcInteractable focusedNpc;
        private PuteriNpcInteractable lastPromptNpc;
        private Player cachedPlayer;
        private Player controlsLockedPlayer;
        private Coroutine reenableControlsCoroutine;
        private float nextAllowedInteractUnscaledTime = -1f;

        public PuteriNpcInteractable FocusedNpc => focusedNpc;
        public int InRangeCount => inRangeNpcs.Count;

        private void Awake()
        {
            if (promptUI == null)
            {
                promptUI = GetComponentInChildren<InteractionPromptUI>(true);
            }

            if (ActiveInstance == null)
            {
                ActiveInstance = this;
            }
        }

        private void OnEnable()
        {
            if (ActiveInstance == null)
            {
                ActiveInstance = this;
            }
        }

        private void OnDisable()
        {
            CleanupActiveState();
            if (ActiveInstance == this)
            {
                ActiveInstance = null;
            }
        }

        private void OnDestroy()
        {
            CleanupActiveState();
            if (ActiveInstance == this)
            {
                ActiveInstance = null;
            }
        }

        private void Update()
        {
            bool dialogueActive = DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive;
            if (dialogueActive || GameplayTimeController.ActivePauseCount > 0)
            {
                HidePromptAndClearFocusVisual();
                return;
            }

            if (inRangeNpcs.Count == 0)
            {
                ClearFocusedNpc();
                return;
            }

            Player player = ResolvePlayer();
            Vector3 playerPos = player != null ? player.transform.position : Vector3.zero;
            PuteriNpcInteractable nearest = SelectClosestInteractable(playerPos);

            if (nearest == null)
            {
                ClearFocusedNpc();
                return;
            }

            UpdateFocusedNpc(nearest);

            if (WasInteractPressedThisFrame())
            {
                TryInteractWithFocused(player);
            }
        }

        public void RegisterInRange(PuteriNpcInteractable npc, Player player = null)
        {
            if (npc == null)
            {
                return;
            }

            if (player != null)
            {
                cachedPlayer = player;
            }

            if (!inRangeNpcs.Contains(npc))
            {
                inRangeNpcs.Add(npc);
            }
        }

        public void UnregisterInRange(PuteriNpcInteractable npc)
        {
            if (npc == null)
            {
                return;
            }

            inRangeNpcs.Remove(npc);
            if (focusedNpc == npc)
            {
                focusedNpc.SetFocused(false);
                focusedNpc = null;
                lastPromptNpc = null;
                promptUI?.Hide();
            }
        }

        /// <summary>
        /// Selects the nearest active interactable NPC on the horizontal XZ plane without allocating.
        /// Prunes null or disabled references safely.
        /// </summary>
        public PuteriNpcInteractable SelectClosestInteractable(Vector3 playerPos)
        {
            PuteriNpcInteractable best = null;
            float bestSqrDist = float.PositiveInfinity;

            for (int i = inRangeNpcs.Count - 1; i >= 0; i--)
            {
                PuteriNpcInteractable candidate = inRangeNpcs[i];
                if (candidate == null || !candidate.isActiveAndEnabled)
                {
                    inRangeNpcs.RemoveAt(i);
                }
            }

            for (int i = 0; i < inRangeNpcs.Count; i++)
            {
                PuteriNpcInteractable candidate = inRangeNpcs[i];
                Vector3 candidatePos = candidate.transform.position;
                float dx = candidatePos.x - playerPos.x;
                float dz = candidatePos.z - playerPos.z;
                float sqrDist = (dx * dx) + (dz * dz);

                if (best == null || sqrDist < bestSqrDist)
                {
                    best = candidate;
                    bestSqrDist = sqrDist;
                }
            }

            return best;
        }

        /// <summary>
        /// Starts the focused Puteri's selected dialogue sequence if no dialogue or pause modal is active.
        /// </summary>
        public bool TryInteractWithFocused(Player playerOverride = null)
        {
            if (focusedNpc == null)
            {
                return false;
            }

            DialogueManager dialogueManager = DialogueManager.Instance;
            if (dialogueManager == null || dialogueManager.IsDialogueActive)
            {
                return false;
            }

            if (GameplayTimeController.ActivePauseCount > 0)
            {
                return false;
            }

            if (Time.unscaledTime < nextAllowedInteractUnscaledTime)
            {
                return false;
            }

            DialogueSequence sequence = focusedNpc.SelectSequence();
            if (sequence == null)
            {
                return false;
            }

            Player player = playerOverride != null ? playerOverride : ResolvePlayer();
            if (player != null)
            {
                if (reenableControlsCoroutine != null)
                {
                    StopCoroutine(reenableControlsCoroutine);
                    reenableControlsCoroutine = null;
                }

                player.CancelActiveCombatForModal();
                player.SetControlsEnabled(false);
                controlsLockedPlayer = player;
                focusedNpc.FacePosition(player.transform.position);
            }

            HidePromptAndClearFocusVisual();
            dialogueManager.StartDialogue(sequence, HandleConversationEnded);
            return true;
        }

        private void HandleConversationEnded()
        {
            nextAllowedInteractUnscaledTime = Time.unscaledTime + Mathf.Max(0f, postDialogueCooldown);

            if (controlsLockedPlayer == null)
            {
                return;
            }

            if (Application.isPlaying && isActiveAndEnabled)
            {
                if (reenableControlsCoroutine != null)
                {
                    StopCoroutine(reenableControlsCoroutine);
                }
                reenableControlsCoroutine = StartCoroutine(ReenablePlayerControlsNextFrame(controlsLockedPlayer));
            }
            else
            {
                controlsLockedPlayer.SetControlsEnabled(true);
                controlsLockedPlayer = null;
            }
        }

        private IEnumerator ReenablePlayerControlsNextFrame(Player player)
        {
            yield return null;
            if (player != null)
            {
                player.SetControlsEnabled(true);
            }

            if (controlsLockedPlayer == player)
            {
                controlsLockedPlayer = null;
            }
            reenableControlsCoroutine = null;
        }

        private void UpdateFocusedNpc(PuteriNpcInteractable nearest)
        {
            if (focusedNpc != nearest)
            {
                if (focusedNpc != null)
                {
                    focusedNpc.SetFocused(false);
                }

                focusedNpc = nearest;
                focusedNpc.SetFocused(true);
            }

            if (promptUI != null && (lastPromptNpc != focusedNpc || !promptUI.IsVisible))
            {
                lastPromptNpc = focusedNpc;
                string label = string.IsNullOrEmpty(promptFormat)
                    ? focusedNpc.DisplayName
                    : string.Format(promptFormat, focusedNpc.DisplayName);
                promptUI.Show(label);
            }
        }

        private void HidePromptAndClearFocusVisual()
        {
            if (focusedNpc != null)
            {
                focusedNpc.SetFocused(false);
            }

            lastPromptNpc = null;
            if (promptUI != null && promptUI.IsVisible)
            {
                promptUI.Hide();
            }
        }

        private void ClearFocusedNpc()
        {
            if (focusedNpc != null)
            {
                focusedNpc.SetFocused(false);
                focusedNpc = null;
            }

            lastPromptNpc = null;
            if (promptUI != null && promptUI.IsVisible)
            {
                promptUI.Hide();
            }
        }

        private void CleanupActiveState()
        {
            if (reenableControlsCoroutine != null)
            {
                StopCoroutine(reenableControlsCoroutine);
                reenableControlsCoroutine = null;
            }

            if (controlsLockedPlayer != null)
            {
                controlsLockedPlayer.SetControlsEnabled(true);
                controlsLockedPlayer = null;
            }

            ClearFocusedNpc();
            inRangeNpcs.Clear();
        }

        private Player ResolvePlayer()
        {
            if (cachedPlayer == null)
            {
                cachedPlayer = FindFirstObjectByType<Player>();
            }

            return cachedPlayer;
        }

        private static bool WasInteractPressedThisFrame()
        {
            bool pressed = false;
            if (Keyboard.current != null)
            {
                pressed |= Keyboard.current.fKey.wasPressedThisFrame;
            }

            if (Gamepad.current != null)
            {
                pressed |= Gamepad.current.buttonSouth.wasPressedThisFrame;
            }

            return pressed;
        }
    }
}
