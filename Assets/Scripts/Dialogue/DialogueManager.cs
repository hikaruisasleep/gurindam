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

        [Header("Typewriter")]
        [SerializeField] private bool enableTypewriter = true;
        [SerializeField] private float charactersPerSecond = 45f;

        private DialogueSequence activeSequence;
        private int currentLineIndex;
        private Action onSequenceComplete;
        private bool didPauseTime;
        private bool wasBlockedByOuterPause;
        private bool cursorWasVisible;
        private CursorLockMode previousCursorLockMode;
        private int totalLineCharacters;
        private float revealedCharactersFloat;
        private int lastVisibleCharacterCount;
        private int lineStartedFrame = -1;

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

            if (IsLineTyping)
            {
                TickTypewriter(Time.unscaledDeltaTime);
            }

            if (!pollAdvanceKeys || Time.frameCount == lineStartedFrame)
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
                CompleteCurrentLineTyping(invokeSkipEvent: true);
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

        /// <summary>
        /// Advances the active typewriter reveal by <paramref name="unscaledDeltaTime"/> seconds.
        /// Exposed for deterministic EditMode testing.
        /// </summary>
        public void TickTypewriter(float unscaledDeltaTime)
        {
            if (!IsDialogueActive || !IsLineTyping || unscaledDeltaTime <= 0f)
            {
                return;
            }

            if (charactersPerSecond <= 0f || totalLineCharacters <= 0)
            {
                CompleteCurrentLineTyping(invokeSkipEvent: false);
                return;
            }

            revealedCharactersFloat += charactersPerSecond * unscaledDeltaTime;
            int visibleCount = Mathf.Min(totalLineCharacters, Mathf.FloorToInt(revealedCharactersFloat));

            if (visibleCount != lastVisibleCharacterCount)
            {
                lastVisibleCharacterCount = visibleCount;
                dialogueUI?.SetVisibleCharacterCount(visibleCount);
            }

            if (visibleCount >= totalLineCharacters)
            {
                CompleteCurrentLineTyping(invokeSkipEvent: false);
            }
        }

        /// <summary>
        /// Explicitly starts typewriter reveal for the currently bound line.
        /// Automatically invoked during PlayMode when <see cref="enableTypewriter"/> is enabled.
        /// </summary>
        public void BeginTypewriterForCurrentLine()
        {
            if (!IsDialogueActive || dialogueUI == null)
            {
                return;
            }

            totalLineCharacters = dialogueUI.GetTotalCharacterCount();
            if (totalLineCharacters <= 0 || charactersPerSecond <= 0f)
            {
                CompleteCurrentLineTyping(invokeSkipEvent: false);
                return;
            }

            revealedCharactersFloat = 0f;
            lastVisibleCharacterCount = 0;
            IsLineTyping = true;
            dialogueUI.SetVisibleCharacterCount(0);
            dialogueUI.SetContinueIndicatorVisible(false);
        }

        private void CompleteCurrentLineTyping(bool invokeSkipEvent)
        {
            IsLineTyping = false;
            lastVisibleCharacterCount = totalLineCharacters;
            dialogueUI?.RevealFullLine();
            dialogueUI?.SetContinueIndicatorVisible(true);

            if (invokeSkipEvent)
            {
                OnLineSkipRequested?.Invoke();
            }
        }

        private void ShowCurrentLine()
        {
            lineStartedFrame = Time.frameCount;
            DialogueLine line = activeSequence.Lines[currentLineIndex];
            IsLineTyping = false;

            if (dialogueUI != null)
            {
                dialogueUI.BindLine(line);
                if (enableTypewriter && charactersPerSecond > 0f && Application.isPlaying && !string.IsNullOrEmpty(line.Text))
                {
                    BeginTypewriterForCurrentLine();
                }
                else
                {
                    dialogueUI.RevealFullLine();
                    dialogueUI.SetContinueIndicatorVisible(true);
                }
            }

            OnLineStarted?.Invoke(line, dialogueUI != null ? dialogueUI.DialogueText : null);
        }
    }
}
