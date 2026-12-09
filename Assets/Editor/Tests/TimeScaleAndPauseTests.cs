using System.Collections.Generic;
using System.Reflection;
using Gurindam.Boons;
using Gurindam.Dialogue;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Gurindam.Tests.EditMode
{
    public class TimeScaleAndPauseTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private float savedTimeScale;
        private float savedFixedDeltaTime;
        private bool savedAudioPause;
        private bool savedCursorVisible;
        private CursorLockMode savedCursorLockMode;

        [SetUp]
        public void SetUp()
        {
            savedTimeScale = Time.timeScale;
            savedFixedDeltaTime = Time.fixedDeltaTime;
            savedAudioPause = AudioListener.pause;
            savedCursorVisible = Cursor.visible;
            savedCursorLockMode = Cursor.lockState;

            GameplayTimeController.ResetAll();
            AudioListener.pause = false;
        }

        [TearDown]
        public void TearDown()
        {
            GameplayTimeController.ResetAll();
            Time.timeScale = savedTimeScale;
            Time.fixedDeltaTime = savedFixedDeltaTime;
            AudioListener.pause = savedAudioPause;
            Cursor.visible = savedCursorVisible;
            Cursor.lockState = savedCursorLockMode;

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();
        }

        private T Track<T>(T obj) where T : Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"Expected private method {target.GetType().Name}.{methodName}");
            method.Invoke(target, args);
        }

        [Test]
        public void GameplayTimeController_RefCountedPause_RestoresPriorScaleOnlyWhenAllReleased()
        {
            Time.timeScale = 0.75f;
            var sourceA = new object();
            var sourceB = new object();

            GameplayTimeController.AcquirePause(sourceA, 0f);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            Assert.AreEqual(1, GameplayTimeController.ActivePauseCount);

            GameplayTimeController.AcquirePause(sourceB, 0f);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            Assert.AreEqual(2, GameplayTimeController.ActivePauseCount);

            GameplayTimeController.ReleasePause(sourceA);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            Assert.IsTrue(GameplayTimeController.HasActivePause);

            GameplayTimeController.ReleasePause(sourceB);
            Assert.AreEqual(0.75f, Time.timeScale, 0.001f);
            Assert.IsFalse(GameplayTimeController.HasActivePause);
        }

        [Test]
        public void GameplayTimeController_AcquireWhileZero_DoesNotTrapUnpausedScaleAtZero()
        {
            Time.timeScale = 0f;
            var source = new object();

            GameplayTimeController.AcquirePause(source, 0f);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);

            GameplayTimeController.ReleasePause(source);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
        }

        [Test]
        public void GameplayTimeController_SlowdownPauseAndReset_NeverLeaksReducedFixedDeltaTime()
        {
            float baseline = GameplayTimeController.BaselineFixedDeltaTime;
            var deathSource = new object();
            var pauseSource = new object();

            GameplayTimeController.SetSlowdown(deathSource, 0.01f);
            Assert.AreEqual(0.01f, Time.timeScale, 0.001f);
            Assert.AreEqual(baseline * 0.01f, Time.fixedDeltaTime, 0.00001f);

            // Pausing mid-slowdown restores baseline fixedDeltaTime
            GameplayTimeController.AcquirePause(pauseSource, 0f);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            Assert.AreEqual(baseline, Time.fixedDeltaTime, 0.0001f);

            // ResetAll (e.g. Restart / Quit) restores both timeScale and fixedDeltaTime
            GameplayTimeController.ResetAll();
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.AreEqual(baseline, Time.fixedDeltaTime, 0.0001f);
        }

        [Test]
        public void PauseMenuManager_PreservesSerializedOverlayOnSceneLoaded_AndFindsInactiveOverlay()
        {
            var mgrGo = Track(new GameObject("PauseMenuManager"));
            var overlayGo = Track(new GameObject("PauseOverlay"));
            overlayGo.SetActive(false);

            var mgr = mgrGo.AddComponent<PauseMenuManager>();
            var so = new SerializedObject(mgr);
            so.FindProperty("pauseOverlay").objectReferenceValue = overlayGo;
            so.FindProperty("manageCursor").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            InvokePrivate(mgr, "OnSceneLoaded", SceneManager.GetActiveScene(), LoadSceneMode.Single);

            var serializedOverlay = new SerializedObject(mgr).FindProperty("pauseOverlay").objectReferenceValue;
            Assert.AreSame(overlayGo, serializedOverlay);

            // Now clear reference and verify inactive-aware ResolveSceneReferences still finds it
            so.FindProperty("pauseOverlay").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();

            InvokePrivate(mgr, "ResolveSceneReferences");
            serializedOverlay = new SerializedObject(mgr).FindProperty("pauseOverlay").objectReferenceValue;
            Assert.AreSame(overlayGo, serializedOverlay);
        }

        [Test]
        public void PauseMenuManager_MissingOverlay_DoesNotFreezeTimeScale()
        {
            var mgrGo = Track(new GameObject("PauseMenuManager_NoOverlay"));
            var mgr = mgrGo.AddComponent<PauseMenuManager>();
            var so = new SerializedObject(mgr);
            so.FindProperty("manageCursor").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            LogAssert.Expect(LogType.Warning, "[PauseMenuManager] Cannot pause: pauseOverlay is not assigned or found in the active scene.");
            mgr.Pause();

            Assert.IsFalse(mgr.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsFalse(AudioListener.pause);
        }

        [Test]
        public void PauseMenuManager_PauseAndResumeDuringDialogue_KeepsTimeFrozenForDialogue()
        {
            var mgrGo = Track(new GameObject("PauseMenuManager"));
            var overlayGo = Track(new GameObject("PauseOverlay"));
            overlayGo.SetActive(false);

            var mgr = mgrGo.AddComponent<PauseMenuManager>();
            var so = new SerializedObject(mgr);
            so.FindProperty("pauseOverlay").objectReferenceValue = overlayGo;
            so.FindProperty("manageCursor").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            var dialogueOwner = new object();
            GameplayTimeController.AcquirePause(dialogueOwner, 0f);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);

            mgr.Pause();
            mgr.Resume();

            // Dialogue still holds its pause lock, so gameplay remains frozen
            Assert.AreEqual(0f, Time.timeScale, 0.001f);

            GameplayTimeController.ReleasePause(dialogueOwner);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
        }

        [Test]
        public void DialogueManager_And_BoonSelectionUI_OnDestroy_ReleaseTimePause()
        {
            var uiGo = Track(new GameObject("DialogueUI"));
            var dialogueUi = uiGo.AddComponent<DialogueUI>();

            var dlgGo = Track(new GameObject("DialogueManager"));
            var dlgMgr = dlgGo.AddComponent<DialogueManager>();
            var dlgSo = new SerializedObject(dlgMgr);
            dlgSo.FindProperty("dialogueUI").objectReferenceValue = dialogueUi;
            dlgSo.FindProperty("manageCursor").boolValue = false;
            dlgSo.ApplyModifiedPropertiesWithoutUndo();

            var speaker = Track(ScriptableObject.CreateInstance<DialogueSpeaker>());
            var seq = Track(ScriptableObject.CreateInstance<DialogueSequence>());
            var seqSo = new SerializedObject(seq);
            seqSo.FindProperty("sequenceId").stringValue = "test_destroy";
            seqSo.FindProperty("pauseGameplay").boolValue = true;
            var linesProp = seqSo.FindProperty("lines");
            linesProp.arraySize = 1;
            linesProp.GetArrayElementAtIndex(0).FindPropertyRelative("speaker").objectReferenceValue = speaker;
            linesProp.GetArrayElementAtIndex(0).FindPropertyRelative("text").stringValue = "Hello";
            seqSo.ApplyModifiedPropertiesWithoutUndo();

            dlgMgr.StartDialogue(seq);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);

            InvokePrivate(dlgMgr, "OnDestroy");
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            // BoonSelectionUI OnDestroy cleanup
            var boon = Track(ScriptableObject.CreateInstance<BoonDefinition>());
            var boonSo = new SerializedObject(boon);
            boonSo.FindProperty("princess").enumValueIndex = (int)BoonPrincess.MayangSari;
            boonSo.FindProperty("displayName").stringValue = "Test Boon";
            boonSo.ApplyModifiedPropertiesWithoutUndo();

            var boonUiGo = Track(new GameObject("BoonSelectionUI"));
            var rootGo = Track(new GameObject("Root"));
            rootGo.transform.SetParent(boonUiGo.transform);
            var btnGo = Track(new GameObject("Card0Btn"));
            btnGo.transform.SetParent(rootGo.transform);
            var btn = btnGo.AddComponent<Button>();

            var boonUi = boonUiGo.AddComponent<BoonSelectionUI>();
            var uiSo = new SerializedObject(boonUi);
            uiSo.FindProperty("root").objectReferenceValue = rootGo;
            var cardsProp = uiSo.FindProperty("cards");
            cardsProp.arraySize = 2;
            cardsProp.GetArrayElementAtIndex(0).FindPropertyRelative("button").objectReferenceValue = btn;
            var poolProp = uiSo.FindProperty("allBoons");
            poolProp.arraySize = 1;
            poolProp.GetArrayElementAtIndex(0).objectReferenceValue = boon;
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            boonUi.OpenForPrincess(BoonPrincess.MayangSari);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);

            InvokePrivate(boonUi, "OnDestroy");
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
        }
    }
}
