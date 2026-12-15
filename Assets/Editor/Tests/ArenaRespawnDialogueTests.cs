using System;
using System.Collections.Generic;
using System.Reflection;
using Gurindam.Dialogue;
using Gurindam.SaveSystem;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gurindam.Tests.EditMode
{
    public class ArenaRespawnDialogueTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private readonly List<string> createdProfileIds = new List<string>();
        private float savedTimeScale;
        private bool savedCursorVisible;
        private CursorLockMode savedCursorLockMode;

        [SetUp]
        public void SetUp()
        {
            savedTimeScale = Time.timeScale;
            savedCursorVisible = Cursor.visible;
            savedCursorLockMode = Cursor.lockState;
            Time.timeScale = 1f;

            SetStaticProperty(typeof(RunStateManager), "Instance", null);
            SetStaticProperty(typeof(DialogueManager), "Instance", null);
            SetStaticProperty(typeof(SaveManager), "Instance", null);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = savedTimeScale;
            Cursor.visible = savedCursorVisible;
            Cursor.lockState = savedCursorLockMode;

            SetStaticProperty(typeof(RunStateManager), "Instance", null);
            SetStaticProperty(typeof(DialogueManager), "Instance", null);
            SetStaticProperty(typeof(SaveManager), "Instance", null);

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            for (int i = 0; i < createdProfileIds.Count; i++)
            {
                SaveProfileStorage.Delete(createdProfileIds[i]);
            }
            createdProfileIds.Clear();
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null)
            {
                createdObjects.Add(obj);
            }
            return obj;
        }

        private static void SetStaticProperty(Type type, string propertyName, object value)
        {
            PropertyInfo prop = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(prop, $"Expected static property {type.Name}.{propertyName}");
            prop.SetValue(null, value);
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"Expected private method {target.GetType().Name}.{methodName}");
            method.Invoke(target, args);
        }

        private RunStateManager CreateRunStateManager()
        {
            GameObject go = Track(new GameObject("RunStateManager"));
            RunStateManager manager = go.AddComponent<RunStateManager>();
            InvokePrivate(manager, "Awake");
            return manager;
        }

        private SaveManager CreateSaveManagerWithProfile(string profilePrefix)
        {
            GameObject go = Track(new GameObject("SaveManager"));
            SaveManager saveManager = go.AddComponent<SaveManager>();
            SetStaticProperty(typeof(SaveManager), "Instance", saveManager);

            string profileId = $"{profilePrefix}_{Guid.NewGuid():N}";
            createdProfileIds.Add(profileId);
            SaveProfileData profile = saveManager.CreateProfile(profileId, "Tester");
            Assert.IsNotNull(profile);
            return saveManager;
        }

        private DialogueManager CreateDialogueManager()
        {
            GameObject uiGo = Track(new GameObject("DialogueUI"));
            GameObject rootGo = Track(new GameObject("Root"));
            rootGo.transform.SetParent(uiGo.transform);
            CanvasGroup cg = rootGo.AddComponent<CanvasGroup>();

            GameObject portraitGo = Track(new GameObject("Portrait"));
            portraitGo.transform.SetParent(rootGo.transform);
            Image portrait = portraitGo.AddComponent<Image>();

            GameObject nameGo = Track(new GameObject("Name"));
            nameGo.transform.SetParent(rootGo.transform);
            TextMeshProUGUI nameText = nameGo.AddComponent<TextMeshProUGUI>();

            GameObject subtitleGo = Track(new GameObject("Subtitle"));
            subtitleGo.transform.SetParent(rootGo.transform);
            TextMeshProUGUI subtitleText = subtitleGo.AddComponent<TextMeshProUGUI>();

            GameObject bodyGo = Track(new GameObject("Body"));
            bodyGo.transform.SetParent(rootGo.transform);
            TextMeshProUGUI bodyText = bodyGo.AddComponent<TextMeshProUGUI>();

            GameObject continueGo = Track(new GameObject("Continue"));
            continueGo.transform.SetParent(rootGo.transform);

            DialogueUI ui = uiGo.AddComponent<DialogueUI>();
            SerializedObject uiSo = new SerializedObject(ui);
            uiSo.FindProperty("root").objectReferenceValue = rootGo;
            uiSo.FindProperty("canvasGroup").objectReferenceValue = cg;
            uiSo.FindProperty("portraitImage").objectReferenceValue = portrait;
            uiSo.FindProperty("speakerNameText").objectReferenceValue = nameText;
            uiSo.FindProperty("speakerSubtitleText").objectReferenceValue = subtitleText;
            uiSo.FindProperty("dialogueText").objectReferenceValue = bodyText;
            uiSo.FindProperty("continueIndicator").objectReferenceValue = continueGo;
            uiSo.ApplyModifiedPropertiesWithoutUndo();
            InvokePrivate(ui, "Awake");

            GameObject mgrGo = Track(new GameObject("DialogueManager"));
            DialogueManager mgr = mgrGo.AddComponent<DialogueManager>();
            SerializedObject mgrSo = new SerializedObject(mgr);
            mgrSo.FindProperty("dialogueUI").objectReferenceValue = ui;
            mgrSo.ApplyModifiedPropertiesWithoutUndo();
            InvokePrivate(mgr, "Awake");
            return mgr;
        }

        private DialogueSequence CreateSequence(string id, bool playOnce, string lineText)
        {
            DialogueSpeaker speaker = Track(ScriptableObject.CreateInstance<DialogueSpeaker>());
            SerializedObject speakerSo = new SerializedObject(speaker);
            speakerSo.FindProperty("speakerId").stringValue = "placeholder";
            speakerSo.ApplyModifiedPropertiesWithoutUndo();

            DialogueSequence seq = Track(ScriptableObject.CreateInstance<DialogueSequence>());
            SerializedObject seqSo = new SerializedObject(seq);
            seqSo.FindProperty("sequenceId").stringValue = id;
            seqSo.FindProperty("playOnce").boolValue = playOnce;
            seqSo.FindProperty("pauseGameplay").boolValue = false;
            seqSo.FindProperty("minRouteCount").intValue = 0;

            SerializedProperty linesProp = seqSo.FindProperty("lines");
            linesProp.arraySize = 1;
            SerializedProperty lineProp = linesProp.GetArrayElementAtIndex(0);
            lineProp.FindPropertyRelative("speaker").objectReferenceValue = speaker;
            lineProp.FindPropertyRelative("text").stringValue = lineText;
            seqSo.ApplyModifiedPropertiesWithoutUndo();
            return seq;
        }

        private ArenaRespawnDialogueTrigger CreateTrigger(params DialogueSequence[] sequences)
        {
            GameObject go = Track(new GameObject("ArenaRespawnDialogueTrigger"));
            ArenaRespawnDialogueTrigger trigger = go.AddComponent<ArenaRespawnDialogueTrigger>();
            SerializedObject so = new SerializedObject(trigger);
            SerializedProperty listProp = so.FindProperty("respawnSequences");
            listProp.arraySize = sequences.Length;
            for (int i = 0; i < sequences.Length; i++)
            {
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = sequences[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return trigger;
        }

        [Test]
        public void PendingArenaRespawnDialogue_IsOneShot_AndNotClearedByResetRunState()
        {
            RunStateManager rsm = CreateRunStateManager();

            Assert.IsFalse(RunStateManager.ConsumePendingArenaRespawnDialogue());

            RunStateManager.MarkPendingArenaRespawnDialogue();
            rsm.ResetRunState();

            Assert.IsTrue(RunStateManager.ConsumePendingArenaRespawnDialogue(), "ResetRunState should not clear pending respawn dialogue.");
            Assert.IsFalse(RunStateManager.ConsumePendingArenaRespawnDialogue(), "Consume should be one-shot.");

            RunStateManager.MarkPendingArenaRespawnDialogue();
            RunStateManager.ClearPendingArenaRespawnDialogue();
            Assert.IsFalse(RunStateManager.ConsumePendingArenaRespawnDialogue(), "ClearPendingArenaRespawnDialogue should clear the flag.");
        }

        [Test]
        public void PendingArenaRespawnDialogue_ClearedWhenTransitioningToMenuScenes_PreservedForArena()
        {
            CreateRunStateManager();

            RunStateManager.MarkPendingArenaRespawnDialogue();
            RunStateManager.PrepareForSceneTransition("Arena", null);
            Assert.IsTrue(RunStateManager.ConsumePendingArenaRespawnDialogue(), "Transitioning to Arena should preserve pending respawn dialogue.");

            RunStateManager.MarkPendingArenaRespawnDialogue();
            RunStateManager.PrepareForSceneTransition("mainmenu", null);
            Assert.IsFalse(RunStateManager.ConsumePendingArenaRespawnDialogue(), "Transitioning to mainmenu should clear pending respawn dialogue.");

            RunStateManager.MarkPendingArenaRespawnDialogue();
            RunStateManager.PrepareForSceneTransition("save-selection", null);
            Assert.IsFalse(RunStateManager.ConsumePendingArenaRespawnDialogue(), "Transitioning to save-selection should clear pending respawn dialogue.");
        }

        [Test]
        public void ArenaRespawnDialogueTrigger_DoesNotFireOnInitialBoot_WhenPendingFlagIsFalse()
        {
            CreateRunStateManager();
            DialogueManager dialogueManager = CreateDialogueManager();
            DialogueSequence firstSeq = CreateSequence("arena_respawn_first", true, "First respawn");
            ArenaRespawnDialogueTrigger trigger = CreateTrigger(firstSeq);

            InvokePrivate(trigger, "Start");

            Assert.IsFalse(dialogueManager.IsDialogueActive, "Initial Arena boot without pending flag must not start dialogue.");
        }

        [Test]
        public void ArenaRespawnDialogueTrigger_SelectsFirstThenRepeatSequence()
        {
            CreateRunStateManager();
            SaveManager saveManager = CreateSaveManagerWithProfile("respawn_test");
            DialogueManager dialogueManager = CreateDialogueManager();

            DialogueSequence firstSeq = CreateSequence("arena_respawn_first", true, "First respawn");
            DialogueSequence repeatSeq = CreateSequence("arena_respawn_repeat", false, "Repeat respawn");
            ArenaRespawnDialogueTrigger trigger = CreateTrigger(firstSeq, repeatSeq);

            DialogueSequence started = null;
            dialogueManager.OnDialogueStarted += seq => started = seq;

            RunStateManager.MarkPendingArenaRespawnDialogue();
            InvokePrivate(trigger, "Start");

            Assert.IsTrue(dialogueManager.IsDialogueActive);
            Assert.AreSame(firstSeq, started, "First respawn should select the unseen playOnce sequence.");
            Assert.IsFalse(RunStateManager.ConsumePendingArenaRespawnDialogue(), "Triggering should consume the pending flag.");

            dialogueManager.EndDialogue();
            Assert.IsTrue(saveManager.ActiveProfile.HasSeenDialogue("arena_respawn_first"));

            started = null;
            RunStateManager.MarkPendingArenaRespawnDialogue();
            InvokePrivate(trigger, "Start");

            Assert.IsTrue(dialogueManager.IsDialogueActive);
            Assert.AreSame(repeatSeq, started, "Subsequent respawns should fall back to the repeat sequence.");
        }
    }
}
