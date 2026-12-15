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
    public class DialogueSystemTests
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
            SetDialogueManagerInstance(null);
            SetSaveManagerInstance(null);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = savedTimeScale;
            Cursor.visible = savedCursorVisible;
            Cursor.lockState = savedCursorLockMode;

            SetDialogueManagerInstance(null);
            SetSaveManagerInstance(null);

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
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"Expected private method {target.GetType().Name}.{methodName}");
            method.Invoke(target, args);
        }

        private static void SetDialogueManagerInstance(DialogueManager instance)
        {
            var prop = typeof(DialogueManager).GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            prop.SetValue(null, instance);
        }

        private static void SetSaveManagerInstance(SaveManager instance)
        {
            var prop = typeof(SaveManager).GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            prop.SetValue(null, instance);
        }

        private Sprite CreateTestSprite(string name)
        {
            var tex = Track(new Texture2D(4, 4));
            var sprite = Track(Sprite.Create(tex, new Rect(0, 0, 4, 4), Vector2.one * 0.5f));
            sprite.name = name;
            return sprite;
        }

        private DialogueSpeaker CreateSpeaker(string displayName, string subtitle, Sprite defaultPortrait = null)
        {
            var speaker = Track(ScriptableObject.CreateInstance<DialogueSpeaker>());
            var so = new SerializedObject(speaker);
            so.FindProperty("speakerId").stringValue = displayName.ToLowerInvariant();
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("subtitle").stringValue = subtitle;
            so.FindProperty("defaultPortrait").objectReferenceValue = defaultPortrait;
            so.ApplyModifiedPropertiesWithoutUndo();
            return speaker;
        }

        private DialogueSequence CreateSequence(
            string id,
            int minRouteCount,
            bool playOnce,
            bool pauseGameplay,
            params (DialogueSpeaker speaker, Sprite portraitOverride, string text)[] lines)
        {
            var seq = Track(ScriptableObject.CreateInstance<DialogueSequence>());
            var so = new SerializedObject(seq);
            so.FindProperty("sequenceId").stringValue = id;
            so.FindProperty("minRouteCount").intValue = minRouteCount;
            so.FindProperty("playOnce").boolValue = playOnce;
            so.FindProperty("pauseGameplay").boolValue = pauseGameplay;

            var linesProp = so.FindProperty("lines");
            linesProp.arraySize = lines != null ? lines.Length : 0;
            if (lines != null)
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    var elem = linesProp.GetArrayElementAtIndex(i);
                    elem.FindPropertyRelative("speaker").objectReferenceValue = lines[i].speaker;
                    elem.FindPropertyRelative("portraitOverride").objectReferenceValue = lines[i].portraitOverride;
                    elem.FindPropertyRelative("text").stringValue = lines[i].text;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return seq;
        }

        private (DialogueUI ui, GameObject root, CanvasGroup cg, Image portrait, TMP_Text nameText, TMP_Text subtitleText, TMP_Text bodyText, GameObject continueIndicator) CreateDialogueUI()
        {
            var uiGo = Track(new GameObject("DialogueUI"));
            var rootGo = Track(new GameObject("Root"));
            rootGo.transform.SetParent(uiGo.transform);
            var cg = rootGo.AddComponent<CanvasGroup>();

            var portraitGo = Track(new GameObject("Portrait"));
            portraitGo.transform.SetParent(rootGo.transform);
            var portrait = portraitGo.AddComponent<Image>();

            var nameGo = Track(new GameObject("Name"));
            nameGo.transform.SetParent(rootGo.transform);
            var nameText = nameGo.AddComponent<TextMeshProUGUI>();

            var subtitleGo = Track(new GameObject("Subtitle"));
            subtitleGo.transform.SetParent(rootGo.transform);
            var subtitleText = subtitleGo.AddComponent<TextMeshProUGUI>();

            var bodyGo = Track(new GameObject("Body"));
            bodyGo.transform.SetParent(rootGo.transform);
            var bodyText = bodyGo.AddComponent<TextMeshProUGUI>();

            var continueGo = Track(new GameObject("Continue"));
            continueGo.transform.SetParent(rootGo.transform);

            var ui = uiGo.AddComponent<DialogueUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("root").objectReferenceValue = rootGo;
            so.FindProperty("canvasGroup").objectReferenceValue = cg;
            so.FindProperty("portraitImage").objectReferenceValue = portrait;
            so.FindProperty("speakerNameText").objectReferenceValue = nameText;
            so.FindProperty("speakerSubtitleText").objectReferenceValue = subtitleText;
            so.FindProperty("dialogueText").objectReferenceValue = bodyText;
            so.FindProperty("continueIndicator").objectReferenceValue = continueGo;
            so.ApplyModifiedPropertiesWithoutUndo();

            InvokePrivate(ui, "Awake");
            return (ui, rootGo, cg, portrait, nameText, subtitleText, bodyText, continueGo);
        }

        private DialogueManager CreateDialogueManager(DialogueUI ui)
        {
            var go = Track(new GameObject("DialogueManager"));
            var mgr = go.AddComponent<DialogueManager>();
            var so = new SerializedObject(mgr);
            so.FindProperty("dialogueUI").objectReferenceValue = ui;
            so.ApplyModifiedPropertiesWithoutUndo();
            InvokePrivate(mgr, "Awake");
            return mgr;
        }

        [Test]
        public void DialogueLine_ResolvePortrait_PrefersOverride_FallsBackToSpeaker_AndHandlesNulls()
        {
            var defaultSprite = CreateTestSprite("Default");
            var overrideSprite = CreateTestSprite("Override");
            var speakerWithPortrait = CreateSpeaker("Mayang", "Princess", defaultSprite);
            var speakerNoPortrait = CreateSpeaker("Anon", "", null);

            // Both null
            var seqEmpty = CreateSequence("s1", 0, false, false, (null, null, "Hi"));
            Assert.IsNull(seqEmpty.Lines[0].ResolvePortrait());

            // Speaker with no portrait
            var seqNoPortrait = CreateSequence("s2", 0, false, false, (speakerNoPortrait, null, "Hi"));
            Assert.IsNull(seqNoPortrait.Lines[0].ResolvePortrait());

            // Falls back to speaker default portrait
            var seqDefault = CreateSequence("s3", 0, false, false, (speakerWithPortrait, null, "Hi"));
            Assert.AreSame(defaultSprite, seqDefault.Lines[0].ResolvePortrait());

            // Prefers override over speaker default
            var seqOverride = CreateSequence("s4", 0, false, false, (speakerWithPortrait, overrideSprite, "Hi"));
            Assert.AreSame(overrideSprite, seqOverride.Lines[0].ResolvePortrait());
        }

        [Test]
        public void DialogueUI_ShowHide_BindLine_AndContinueIndicator_HandleValidAndNullInputs()
        {
            var (ui, root, cg, portrait, nameText, subtitleText, bodyText, continueInd) = CreateDialogueUI();

            // Awake calls Hide()
            Assert.IsFalse(root.activeSelf);
            Assert.AreEqual(0f, cg.alpha, 0.001f);
            Assert.IsFalse(cg.interactable);
            Assert.IsFalse(cg.blocksRaycasts);

            ui.Show();
            Assert.IsTrue(root.activeSelf);
            Assert.AreEqual(1f, cg.alpha, 0.001f);
            Assert.IsTrue(cg.interactable);
            Assert.IsTrue(cg.blocksRaycasts);

            // BindLine(null) is a safe no-op
            Assert.DoesNotThrow(() => ui.BindLine(null));

            var defaultSprite = CreateTestSprite("MayangPortrait");
            var speakerWithSub = CreateSpeaker("Mayang Sari", "Puteri Pertama", defaultSprite);
            var speakerNoSub = CreateSpeaker("Cindaku", "", null);
            var seq = CreateSequence(
                "ui_test",
                0,
                false,
                true,
                (speakerWithSub, null, "First line"),
                (speakerNoSub, null, null));

            ui.BindLine(seq.Lines[0]);
            Assert.AreSame(defaultSprite, portrait.sprite);
            Assert.IsTrue(portrait.enabled);
            Assert.AreEqual("Mayang Sari", nameText.text);
            Assert.AreEqual("Puteri Pertama", subtitleText.text);
            Assert.IsTrue(subtitleText.gameObject.activeSelf);
            Assert.AreEqual("First line", bodyText.text);
            Assert.AreEqual(int.MaxValue, bodyText.maxVisibleCharacters);

            // Speaker with empty subtitle and null portrait hides subtitle & disables portrait
            ui.BindLine(seq.Lines[1]);
            Assert.IsNull(portrait.sprite);
            Assert.IsFalse(portrait.enabled);
            Assert.AreEqual("Cindaku", nameText.text);
            Assert.IsFalse(subtitleText.gameObject.activeSelf);
            Assert.AreEqual(string.Empty, bodyText.text);

            ui.SetContinueIndicatorVisible(false);
            Assert.IsFalse(continueInd.activeSelf);
            ui.SetContinueIndicatorVisible(true);
            Assert.IsTrue(continueInd.activeSelf);

            ui.Hide();
            Assert.IsFalse(root.activeSelf);
            Assert.AreEqual(0f, cg.alpha, 0.001f);
        }

        [Test]
        public void DialogueManager_NullOrEmptySequence_InvokesCompleteImmediatelyWithoutActivating()
        {
            var (ui, root, _, _, _, _, _, _) = CreateDialogueUI();
            var mgr = CreateDialogueManager(ui);

            bool completedNull = false;
            mgr.StartDialogue(null, () => completedNull = true);
            Assert.IsTrue(completedNull);
            Assert.IsFalse(mgr.IsDialogueActive);
            Assert.IsFalse(root.activeSelf);

            var emptySeq = CreateSequence("empty", 0, false, true);
            bool completedEmpty = false;
            mgr.StartDialogue(emptySeq, () => completedEmpty = true);
            Assert.IsTrue(completedEmpty);
            Assert.IsFalse(mgr.IsDialogueActive);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
        }

        [Test]
        public void DialogueManager_MultiLinePlayback_TypewriterSkip_PauseRestore_AndSaveMarkSeen()
        {
            var (ui, root, _, _, _, _, _, _) = CreateDialogueUI();
            var mgr = CreateDialogueManager(ui);

            var saveGo = Track(new GameObject("TestSaveManager"));
            var saveMgr = saveGo.AddComponent<SaveManager>();
            SetSaveManagerInstance(saveMgr);

            string profileId = "dlg_save_" + Guid.NewGuid().ToString("N");
            createdProfileIds.Add(profileId);
            saveMgr.CreateProfile(profileId, "Scholar");

            var speaker = CreateSpeaker("Kenanga", "Puteri");
            var seq = CreateSequence(
                "seq_multi",
                0,
                true,
                true,
                (speaker, null, "Line 1"),
                (speaker, null, "Line 2"));

            var startedLines = new List<string>();
            int skipCount = 0;
            bool startedEvent = false;
            bool endedEvent = false;
            bool completedCallback = false;

            mgr.OnDialogueStarted += s => startedEvent = s == seq;
            mgr.OnLineStarted += (line, _) => startedLines.Add(line.Text);
            mgr.OnLineSkipRequested += () => skipCount++;
            mgr.OnDialogueEnded += s => endedEvent = s == seq;

            Time.timeScale = 0.75f;
            mgr.StartDialogue(seq, () => completedCallback = true);

            Assert.IsTrue(startedEvent);
            Assert.IsTrue(mgr.IsDialogueActive);
            Assert.IsTrue(root.activeSelf);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            CollectionAssert.AreEqual(new[] { "Line 1" }, startedLines);

            // Simulate active typewriter: first AdvanceOrSkip skips typing without advancing line
            mgr.IsLineTyping = true;
            mgr.AdvanceOrSkip();
            Assert.IsFalse(mgr.IsLineTyping);
            Assert.AreEqual(1, skipCount);
            Assert.AreEqual(1, startedLines.Count);

            // Second AdvanceOrSkip advances to Line 2
            mgr.AdvanceOrSkip();
            CollectionAssert.AreEqual(new[] { "Line 1", "Line 2" }, startedLines);
            Assert.IsTrue(mgr.IsDialogueActive);

            // Third AdvanceOrSkip ends dialogue, restores previous timeScale, and marks seen
            mgr.AdvanceOrSkip();
            Assert.IsFalse(mgr.IsDialogueActive);
            Assert.IsFalse(root.activeSelf);
            Assert.AreEqual(0.75f, Time.timeScale, 0.001f);
            Assert.IsTrue(endedEvent);
            Assert.IsTrue(completedCallback);
            Assert.IsTrue(saveMgr.ActiveProfile.HasSeenDialogue("seq_multi"));
        }

        [Test]
        public void DialogueManager_NonPausingSequence_DoesNotAlterTimeScale_AndIdleCallsAreNoOps()
        {
            var (ui, _, _, _, _, _, _, _) = CreateDialogueUI();
            var mgr = CreateDialogueManager(ui);

            // Idle calls should be safe no-ops
            Assert.DoesNotThrow(() => mgr.AdvanceOrSkip());
            Assert.DoesNotThrow(() => mgr.EndDialogue());

            var speaker = CreateSpeaker("Melur", "Puteri");
            var seq = CreateSequence("non_pause", 0, false, false, (speaker, null, "Quick line"));

            Time.timeScale = 1.25f;
            mgr.StartDialogue(seq);
            Assert.AreEqual(1.25f, Time.timeScale, 0.001f);

            mgr.EndDialogue();
            Assert.IsFalse(mgr.IsDialogueActive);
            Assert.AreEqual(1.25f, Time.timeScale, 0.001f);
        }

        [Test]
        public void DialogueSequenceSelector_EdgeCases_NullEmptyPool_ZeroLineSeqs_NullPredicate_AllPlayOnceSeen_AndTiebreak()
        {
            Assert.IsNull(DialogueSequenceSelector.SelectBestSequence(null, 0, null));
            Assert.IsNull(DialogueSequenceSelector.SelectBestSequence(new List<DialogueSequence>(), 0, null));

            var speaker = CreateSpeaker("Test", "");
            var zeroLineSeq = CreateSequence("zero", 0, false, false);
            var gatedSeq = CreateSequence("gated", 5, false, false, (speaker, null, "Gated"));
            var lowRoute = CreateSequence("low", 0, true, false, (speaker, null, "Low"));
            var highRoute = CreateSequence("high", 2, true, false, (speaker, null, "High"));
            var noIdSeq = CreateSequence("", 0, true, false, (speaker, null, "NoId"));

            // Null + zero-line + route-gated only -> null
            Assert.IsNull(DialogueSequenceSelector.SelectBestSequence(
                new List<DialogueSequence> { null, zeroLineSeq, gatedSeq },
                2,
                _ => false));

            // Null predicate treats all valid sequences as unseen and picks highest minRouteCount
            var bestNullPred = DialogueSequenceSelector.SelectBestSequence(
                new List<DialogueSequence> { lowRoute, highRoute },
                3,
                null);
            Assert.AreSame(highRoute, bestNullPred);

            // All playOnce sequences seen -> null
            var seenAll = new HashSet<string> { "low", "high" };
            Assert.IsNull(DialogueSequenceSelector.SelectBestSequence(
                new List<DialogueSequence> { lowRoute, highRoute },
                5,
                seenAll.Contains));

            // Sequence with empty SequenceId is never marked seen even if predicate returns true for everything
            var bestNoId = DialogueSequenceSelector.SelectBestSequence(
                new List<DialogueSequence> { noIdSeq },
                0,
                _ => true);
            Assert.AreSame(noIdSeq, bestNoId);
        }

        [Test]
        public void DialogueManager_Typewriter_RevealsLettersOverTime_ClickSkipsToFullText_ThenAdvances()
        {
            var (ui, _, _, _, _, _, bodyText, continueIndicator) = CreateDialogueUI();
            var mgr = CreateDialogueManager(ui);
            var so = new SerializedObject(mgr);
            so.FindProperty("charactersPerSecond").floatValue = 10f; // 10 chars/sec -> 0.5s = 5 chars
            so.ApplyModifiedPropertiesWithoutUndo();

            var speaker = CreateSpeaker("Mayang Sari", "THE UNYIELDING PILLAR");
            var seq = CreateSequence("seq_typewriter", 0, false, false,
                (speaker, null, "Hello Scholar!"),
                (speaker, null, "Second line."));

            int skipCount = 0;
            mgr.OnLineSkipRequested += () => skipCount++;

            mgr.StartDialogue(seq);
            mgr.BeginTypewriterForCurrentLine();

            Assert.IsTrue(mgr.IsLineTyping);
            Assert.AreEqual(0, bodyText.maxVisibleCharacters);
            Assert.IsFalse(continueIndicator.activeSelf);

            // After 0.5s at 10 chars/sec -> 5 characters visible, still typing
            mgr.TickTypewriter(0.5f);
            Assert.IsTrue(mgr.IsLineTyping);
            Assert.AreEqual(5, bodyText.maxVisibleCharacters);
            Assert.IsFalse(continueIndicator.activeSelf);

            // Clicking while typing reveals full text without advancing line
            mgr.AdvanceOrSkip();
            Assert.IsFalse(mgr.IsLineTyping);
            Assert.AreEqual(int.MaxValue, bodyText.maxVisibleCharacters);
            Assert.IsTrue(continueIndicator.activeSelf);
            Assert.AreEqual(1, skipCount);
            Assert.AreEqual("Hello Scholar!", bodyText.text);

            // Clicking after full text is shown advances to Line 2
            mgr.AdvanceOrSkip();
            Assert.IsTrue(mgr.IsDialogueActive);
            Assert.AreEqual("Second line.", bodyText.text);

            // Letting typewriter finish naturally reveals full line and shows continue indicator
            mgr.BeginTypewriterForCurrentLine();
            Assert.IsTrue(mgr.IsLineTyping);
            mgr.TickTypewriter(2.0f);
            Assert.IsFalse(mgr.IsLineTyping);
            Assert.AreEqual(int.MaxValue, bodyText.maxVisibleCharacters);
            Assert.IsTrue(continueIndicator.activeSelf);

            // Final click ends dialogue
            mgr.AdvanceOrSkip();
            Assert.IsFalse(mgr.IsDialogueActive);
        }
    }
}
