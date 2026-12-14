using System;
using Gurindam.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gurindam.Dialogue
{
    /// <summary>
    /// Coordinates dialogue playback, input advancement, gameplay pause, and speech/boon hooks.
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        [Header("UI")]
        [SerializeField] private DialogueUI dialogueUI;

        [Header("Input")]
        [Tooltip("Optional explicit advance/skip action. Leave empty to poll Space, Enter, or Left Click.")]
        [SerializeField] private InputActionReference advanceAction;
        [SerializeField] private bool pollAdvanceKeys = true;

        [Header("Cursor")]
        [SerializeField] private bool manageCursor = true;

        private DialogueSequence activeSequence;
        private int currentLineIndex;
        private Action onSequenceComplete;
        private bool didPauseTime;
        private bool wasBlockedByOuterPause;
        private bool cursorWasVisible;
        private CursorLockMode previousCursorLockMode;

        public bool IsDialogueActive => activeSequence != null;
        public bool IsLineTyping { get; set; }
        public int LastDialogueEndedFrame { get; private set; } = -1;

        public event Action<DialogueSequence> OnDialogueStarted;
        public event Action<DialogueSequence> OnDialogueEnded;
        public event Action<DialogueLine, TMP_Text> OnLineStarted;
        public event Action OnLineSkipRequested;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Debug.Assert(dialogueUI != null, "[DialogueManager] dialogueUI is not assigned.", this);
        }

        private void OnEnable()
        {
            if (advanceAction != null && advanceAction.action != null)
            {
                advanceAction.action.performed += OnAdvanceActionPerformed;
                advanceAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (advanceAction != null && advanceAction.action != null)
            {
                advanceAction.action.performed -= OnAdvanceActionPerformed;
            }
        }

        private void OnDestroy()
        {
            if (didPauseTime)
            {
                GameplayTimeController.ReleasePause(this);
                didPauseTime = false;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!IsDialogueActive)
            {
                wasBlockedByOuterPause = false;
                return;
            }

            if (IsBlockedByOuterPause())
            {
                wasBlockedByOuterPause = true;
                return;
            }

            if (wasBlockedByOuterPause)
            {
                wasBlockedByOuterPause = false;
                return;
            }

            if (!pollAdvanceKeys)
            {
                return;
            }

            bool pressed = false;
            if (Keyboard.current != null)
            {
                pressed |= Keyboard.current.spaceKey.wasPressedThisFrame
                        || Keyboard.current.enterKey.wasPressedThisFrame
                        || Keyboard.current.numpadEnterKey.wasPressedThisFrame;
            }

            if (Mouse.current != null)
            {
                pressed |= Mouse.current.leftButton.wasPressedThisFrame;
            }

            if (pressed)
            {
                AdvanceOrSkip();
            }
        }

        private void OnAdvanceActionPerformed(InputAction.CallbackContext context)
        {
            if (!IsDialogueActive)
            {
                return;
            }

            if (IsBlockedByOuterPause())
            {
                wasBlockedByOuterPause = true;
                return;
            }

            if (wasBlockedByOuterPause)
            {
                return;
            }

            AdvanceOrSkip();
        }

        private bool IsBlockedByOuterPause()
        {
            return didPauseTime
                ? GameplayTimeController.ActivePauseCount > 1
                : GameplayTimeController.HasActivePause;
        }

        /// <summary>
        /// Starts playing a <see cref="DialogueSequence"/>. Invokes <paramref name="onComplete"/> when finished.
        /// </summary>
        public void StartDialogue(DialogueSequence sequence, Action onComplete = null)
        {
            if (IsDialogueActive)
            {
                Debug.LogWarning("[DialogueManager] StartDialogue called while dialogue is already active.", this);
                return;
            }

            if (sequence == null || sequence.Lines == null || sequence.Lines.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }

            activeSequence = sequence;
            currentLineIndex = 0;
            onSequenceComplete = onComplete;
            IsLineTyping = false;
            wasBlockedByOuterPause = false;

            if (sequence.PauseGameplay)
            {
                GameplayTimeController.AcquirePause(this, 0f);
                didPauseTime = true;
            }

            if (manageCursor)
            {
                cursorWasVisible = Cursor.visible;
                previousCursorLockMode = Cursor.lockState;
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }

            if (dialogueUI != null)
            {
                dialogueUI.Show();
            }

            OnDialogueStarted?.Invoke(activeSequence);
            ShowCurrentLine();
        }

        /// <summary>
        /// Skips the current typewriter reveal if typing, or advances to the next line.
        /// </summary>
        public void AdvanceOrSkip()
        {
            if (!IsDialogueActive)
            {
                return;
            }

            if (IsLineTyping)
            {
                IsLineTyping = false;
                OnLineSkipRequested?.Invoke();
                dialogueUI?.SetContinueIndicatorVisible(true);
                return;
            }

            currentLineIndex++;
            if (currentLineIndex < activeSequence.Lines.Count)
            {
                ShowCurrentLine();
            }
            else
            {
                EndDialogue();
            }
        }

        /// <summary>
        /// Immediately ends the active dialogue sequence and restores gameplay state.
        /// </summary>
        public void EndDialogue()
        {
            if (!IsDialogueActive)
            {
                return;
            }

            DialogueSequence finishedSequence = activeSequence;
            Action callback = onSequenceComplete;

            activeSequence = null;
            currentLineIndex = 0;
            onSequenceComplete = null;
            IsLineTyping = false;
            wasBlockedByOuterPause = false;
            LastDialogueEndedFrame = Time.frameCount;

            if (dialogueUI != null)
            {
                dialogueUI.Hide();
            }

            if (didPauseTime)
            {
                GameplayTimeController.ReleasePause(this);
                didPauseTime = false;
            }

            if (manageCursor)
            {
                Cursor.visible = cursorWasVisible;
                Cursor.lockState = previousCursorLockMode;
            }

            if (finishedSequence != null &&
                !string.IsNullOrEmpty(finishedSequence.SequenceId) &&
                SaveManager.Instance != null &&
                SaveManager.Instance.ActiveProfile != null)
            {
                if (SaveManager.Instance.ActiveProfile.MarkDialogueSeen(finishedSequence.SequenceId))
                {
                    SaveManager.Instance.SaveActiveProfile();
                }
            }

            OnDialogueEnded?.Invoke(finishedSequence);
            callback?.Invoke();
        }

        private void ShowCurrentLine()
        {
            DialogueLine line = activeSequence.Lines[currentLineIndex];
            if (dialogueUI != null)
            {
                dialogueUI.BindLine(line);
                dialogueUI.SetContinueIndicatorVisible(!IsLineTyping);
            }

            OnLineStarted?.Invoke(line, dialogueUI != null ? dialogueUI.DialogueText : null);
        }
    }
}
