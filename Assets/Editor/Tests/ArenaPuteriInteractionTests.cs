using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using Gurindam.Boons;
using Gurindam.Dialogue;
using Gurindam.SaveSystem;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gurindam.Tests.EditMode
{
    public class ArenaPuteriInteractionTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private readonly List<string> createdProfileIds = new List<string>();
        private string tempSavesDir;
        private float savedTimeScale;
        private float savedFixedDeltaTime;
        private bool savedCursorVisible;
        private CursorLockMode savedCursorLockMode;

        [SetUp]
        public void SetUp()
        {
            savedTimeScale = Time.timeScale;
            savedFixedDeltaTime = Time.fixedDeltaTime;
            savedCursorVisible = Cursor.visible;
            savedCursorLockMode = Cursor.lockState;

            GameplayTimeController.ResetAll();
            Time.timeScale = 1f;

            tempSavesDir = Path.Combine(Path.GetTempPath(), "GurindamArenaPuteriTests_" + Guid.NewGuid().ToString("N"));
            SaveProfileStorage.SavesDirectoryOverride = tempSavesDir;

            SetStaticProperty(typeof(DialogueManager), "Instance", null);
            SetStaticProperty(typeof(SaveManager), "Instance", null);
            SetStaticProperty(typeof(BoonManager), "Instance", null);
            SetStaticProperty(typeof(HubInteractionController), "ActiveInstance", null);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                GameplayTimeController.ResetAll();
                Time.timeScale = savedTimeScale;
                Time.fixedDeltaTime = savedFixedDeltaTime;
                Cursor.visible = savedCursorVisible;
                Cursor.lockState = savedCursorLockMode;

                SetStaticProperty(typeof(DialogueManager), "Instance", null);
                SetStaticProperty(typeof(SaveManager), "Instance", null);
                SetStaticProperty(typeof(BoonManager), "Instance", null);
                SetStaticProperty(typeof(HubInteractionController), "ActiveInstance", null);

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

                if (!string.IsNullOrEmpty(tempSavesDir) && Directory.Exists(tempSavesDir))
                {
                    Directory.Delete(tempSavesDir, true);
                }
            }
            finally
            {
                SaveProfileStorage.SavesDirectoryOverride = null;
            }
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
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

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Expected private field {target.GetType().Name}.{fieldName}");
            return (T)field.GetValue(target);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Expected private field {target.GetType().Name}.{fieldName}");
            field.SetValue(target, value);
        }

        private static void SetStaticProperty(Type type, string propertyName, object value)
        {
            PropertyInfo prop = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(prop, $"Expected static property {type.Name}.{propertyName}");
            prop.SetValue(null, value);
        }

        private DialogueSpeaker CreateSpeaker(string displayName, string subtitle = "")
        {
            var speaker = Track(ScriptableObject.CreateInstance<DialogueSpeaker>());
            var so = new SerializedObject(speaker);
            so.FindProperty("speakerId").stringValue = displayName.ToLowerInvariant().Replace(" ", "_");
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("subtitle").stringValue = subtitle;
            so.ApplyModifiedPropertiesWithoutUndo();
            return speaker;
        }

        private DialogueSequence CreateSequence(
            string id,
            int minRouteCount,
            bool playOnce,
            bool pauseGameplay,
            DialogueSpeaker speaker,
            params string[] lines)
        {
            var seq = Track(ScriptableObject.CreateInstance<DialogueSequence>());
            var so = new SerializedObject(seq);
            so.FindProperty("sequenceId").stringValue = id;
            so.FindProperty("minRouteCount").intValue = minRouteCount;
            so.FindProperty("playOnce").boolValue = playOnce;
            so.FindProperty("pauseGameplay").boolValue = pauseGameplay;

            SerializedProperty linesProp = so.FindProperty("lines");
            linesProp.arraySize = lines != null ? lines.Length : 0;
            if (lines != null)
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    SerializedProperty elem = linesProp.GetArrayElementAtIndex(i);
                    elem.FindPropertyRelative("speaker").objectReferenceValue = speaker;
                    elem.FindPropertyRelative("portraitOverride").objectReferenceValue = null;
                    elem.FindPropertyRelative("text").stringValue = lines[i];
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return seq;
        }

        private (InteractionPromptUI ui, GameObject root, CanvasGroup cg, TMP_Text text) CreatePromptUI()
        {
            var uiGo = Track(new GameObject("InteractionPromptUI"));
            var rootGo = Track(new GameObject("PromptRoot"));
            rootGo.transform.SetParent(uiGo.transform);
            var cg = rootGo.AddComponent<CanvasGroup>();

            var textGo = Track(new GameObject("PromptText"));
            textGo.transform.SetParent(rootGo.transform);
            var text = textGo.AddComponent<TextMeshProUGUI>();

            var ui = uiGo.AddComponent<InteractionPromptUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("root").objectReferenceValue = rootGo;
            so.FindProperty("canvasGroup").objectReferenceValue = cg;
            so.FindProperty("promptText").objectReferenceValue = text;
            so.ApplyModifiedPropertiesWithoutUndo();

            InvokePrivate(ui, "Awake");
            return (ui, rootGo, cg, text);
        }

        private (HubInteractionController controller, InteractionPromptUI promptUI) CreateHubController()
        {
            var (promptUI, _, _, _) = CreatePromptUI();
            var controllerGo = Track(new GameObject("HubInteractionController"));
            var controller = controllerGo.AddComponent<HubInteractionController>();
            var so = new SerializedObject(controller);
            so.FindProperty("promptUI").objectReferenceValue = promptUI;
            so.FindProperty("promptFormat").stringValue = "[F] Speak with {0}";
            so.FindProperty("postDialogueCooldown").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();

            InvokePrivate(controller, "Awake");
            InvokePrivate(controller, "OnEnable");
            return (controller, promptUI);
        }

        private (PuteriNpcInteractable npc, GameObject focusIndicator, SphereCollider trigger) CreateNpc(
            BoonPrincess princess,
            Vector3 position,
            DialogueSpeaker speaker,
            DialogueSequence fallback,
            params DialogueSequence[] sequences)
        {
            var npcGo = Track(new GameObject($"NPC_{princess}"));
            npcGo.transform.position = position;

            var triggerGo = Track(new GameObject("InteractionTrigger"));
            triggerGo.transform.SetParent(npcGo.transform, false);
            var trigger = triggerGo.AddComponent<SphereCollider>();
            trigger.isTrigger = false; // Awake must enforce true

            var focusGo = Track(new GameObject("FocusIndicator"));
            focusGo.transform.SetParent(npcGo.transform, false);
            focusGo.SetActive(true);

            var npc = npcGo.AddComponent<PuteriNpcInteractable>();
            var so = new SerializedObject(npc);
            BoonPrincess[] values = (BoonPrincess[])Enum.GetValues(typeof(BoonPrincess));
            so.FindProperty("princess").enumValueIndex = Array.IndexOf(values, princess);
            so.FindProperty("speaker").objectReferenceValue = speaker;
            so.FindProperty("fallbackSequence").objectReferenceValue = fallback;
            so.FindProperty("interactionTrigger").objectReferenceValue = trigger;
            so.FindProperty("focusIndicator").objectReferenceValue = focusGo;

            SerializedProperty seqsProp = so.FindProperty("hubSequences");
            seqsProp.arraySize = sequences != null ? sequences.Length : 0;
            if (sequences != null)
            {
                for (int i = 0; i < sequences.Length; i++)
                {
                    seqsProp.GetArrayElementAtIndex(i).objectReferenceValue = sequences[i];
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            InvokePrivate(npc, "Awake");
            return (npc, focusGo, trigger);
        }

        private DialogueManager CreateDialogueManager()
        {
            var uiGo = Track(new GameObject("DialogueUI"));
            var rootGo = Track(new GameObject("Root"));
            rootGo.transform.SetParent(uiGo.transform);
            var bodyGo = Track(new GameObject("Body"));
            bodyGo.transform.SetParent(rootGo.transform);
            var bodyText = bodyGo.AddComponent<TextMeshProUGUI>();

            var dialogueUI = uiGo.AddComponent<DialogueUI>();
            var uiSo = new SerializedObject(dialogueUI);
            uiSo.FindProperty("root").objectReferenceValue = rootGo;
            uiSo.FindProperty("dialogueText").objectReferenceValue = bodyText;
            uiSo.ApplyModifiedPropertiesWithoutUndo();
            InvokePrivate(dialogueUI, "Awake");

            var mgrGo = Track(new GameObject("DialogueManager"));
            var mgr = mgrGo.AddComponent<DialogueManager>();
            var mgrSo = new SerializedObject(mgr);
            mgrSo.FindProperty("dialogueUI").objectReferenceValue = dialogueUI;
            mgrSo.FindProperty("manageCursor").boolValue = false;
            mgrSo.ApplyModifiedPropertiesWithoutUndo();
            InvokePrivate(mgr, "Awake");
            return mgr;
        }

        [Test]
        public void HubInteractionController_ArbitratesClosestNpc_AndUnregistersOnDisableOrDestroy()
        {
            var (controller, _) = CreateHubController();
            var speakerA = CreateSpeaker("Mayang Sari");
            var speakerB = CreateSpeaker("Melur Sari");

            var (npcA, focusA, triggerA) = CreateNpc(BoonPrincess.MayangSari, new Vector3(2f, 0f, 0f), speakerA, null);
            var (npcB, focusB, _) = CreateNpc(BoonPrincess.MelurSari, new Vector3(5f, 0f, 0f), speakerB, null);

            Assert.IsTrue(triggerA.isTrigger, "Awake must enforce trigger collider.");
            Assert.IsFalse(focusA.activeSelf, "Awake must deactivate focus indicator.");

            controller.RegisterInRange(npcA);
            controller.RegisterInRange(npcB);
            Assert.AreEqual(2, controller.InRangeCount);

            // Closer to npcA
            Assert.AreSame(npcA, controller.SelectClosestInteractable(Vector3.zero));
            // Closer to npcB
            Assert.AreSame(npcB, controller.SelectClosestInteractable(new Vector3(4.5f, 0f, 0f)));

            // Simulate OnDisable on npcA -> unregisters cleanly and turns off focus indicator
            npcA.SetFocused(true);
            Assert.IsTrue(focusA.activeSelf);
            InvokePrivate(npcA, "OnDisable");
            Assert.IsFalse(focusA.activeSelf);
            Assert.AreEqual(1, controller.InRangeCount);
            Assert.AreSame(npcB, controller.SelectClosestInteractable(Vector3.zero));

            // Simulate OnDestroy on npcB -> clears remaining entry
            InvokePrivate(npcB, "OnDestroy");
            Assert.AreEqual(0, controller.InRangeCount);
            Assert.IsNull(controller.SelectClosestInteractable(Vector3.zero));
            Assert.IsFalse(focusB.activeSelf);
        }

        [Test]
        public void PuteriNpcInteractable_SelectSequence_PersistsDisjointHubSeenId_AndHandlesMissingManagers()
        {
            var speaker = CreateSpeaker("Mayang Sari");
            var hubIntro = CreateSequence("hub_mayangsari_intro", 0, false, true, speaker, "Welcome to the sanctuary.", "Return safely.");
            var hubOneShot = CreateSequence("hub_mayangsari_route1", 1, true, true, speaker, "You carry my blessing well.");
            var fallback = CreateSequence("hub_mayangsari_fallback", 0, false, true, speaker, "Stay strong, Scholar.");

            var (npc, _, _) = CreateNpc(BoonPrincess.MayangSari, Vector3.zero, speaker, fallback, hubOneShot, hubIntro);

            // Null SaveManager & null BoonManager -> safe fallback to routeCount 0
            Assert.AreEqual(0, npc.ResolveRouteCount());
            Assert.AreSame(hubIntro, npc.SelectSequence());

            // Set up isolated SaveManager (still no BoonManager, matching initial Arena load)
            var saveGo = Track(new GameObject("TestSaveManager"));
            var saveMgr = saveGo.AddComponent<SaveManager>();
            SetStaticProperty(typeof(SaveManager), "Instance", saveMgr);

            string profileId = "arena_hub_" + Guid.NewGuid().ToString("N");
            createdProfileIds.Add(profileId);
            saveMgr.CreateProfile(profileId, "Scholar", "Arena");

            // Mark Dungeon boon ID seen -> must NOT collide with hub_* sequence IDs
            saveMgr.ActiveProfile.MarkDialogueSeen("boon_mayangsari_intro");
            Assert.IsFalse(saveMgr.ActiveProfile.HasSeenDialogue("hub_mayangsari_intro"));

            // Advance route count in SaveProfileData without BoonManager
            saveMgr.ActiveProfile.IncrementPrincessRoute(BoonPrincess.MayangSari.ToString());
            Assert.AreEqual(1, npc.ResolveRouteCount());
            Assert.AreSame(hubOneShot, npc.SelectSequence());

            // Run hub conversation through HubInteractionController -> DialogueManager -> SaveProfileData
            DialogueManager dlgMgr = CreateDialogueManager();
            var (controller, promptUI) = CreateHubController();
            controller.RegisterInRange(npc);
            SetPrivateField(controller, "focusedNpc", npc);

            Assert.IsTrue(controller.TryInteractWithFocused());
            Assert.IsTrue(dlgMgr.IsDialogueActive);
            Assert.IsFalse(promptUI.IsVisible);

            dlgMgr.AdvanceOrSkip();
            Assert.IsFalse(dlgMgr.IsDialogueActive);
            Assert.IsTrue(saveMgr.ActiveProfile.HasSeenDialogue("hub_mayangsari_route1"));
            Assert.IsTrue(saveMgr.ActiveProfile.HasSeenDialogue("boon_mayangsari_intro"));

            // Verify persistence to temp disk storage
            Assert.IsTrue(SaveProfileStorage.TryLoad(profileId, out SaveProfileData reloaded));
            Assert.IsTrue(reloaded.HasSeenDialogue("hub_mayangsari_route1"));
            Assert.AreEqual(1, reloaded.GetPrincessRouteCount(BoonPrincess.MayangSari.ToString()));

            // After one-shot route1 is seen, repeatable hubIntro is chosen next
            Assert.AreSame(hubIntro, npc.SelectSequence());

            // When all hubSequences are playOnce & seen, fallbackSequence is returned
            var (onlyOneShotNpc, _, _) = CreateNpc(BoonPrincess.MayangSari, Vector3.one, speaker, fallback, hubOneShot);
            Assert.AreSame(fallback, onlyOneShotNpc.SelectSequence());
        }

        [Test]
        public void DialogueManager_ReentryGuard_AndStackedPauseOneFrameGraceGuard()
        {
            DialogueManager mgr = CreateDialogueManager();
            var speaker = CreateSpeaker("Tanjung Embun");
            var seqA = CreateSequence("hub_tanjung_a", 0, false, true, speaker, "Line A1", "Line A2");
            var seqB = CreateSequence("hub_tanjung_b", 0, false, true, speaker, "Line B1");

            bool seqBCompleted = false;
            mgr.StartDialogue(seqA);
            Assert.IsTrue(mgr.IsDialogueActive);
            Assert.AreEqual(1, GameplayTimeController.ActivePauseCount);

            // Re-entrant StartDialogue logs warning and does NOT replace active dialogue
            LogAssert.Expect(LogType.Warning, new Regex("StartDialogue called while dialogue is already active"));
            mgr.StartDialogue(seqB, () => seqBCompleted = true);
            Assert.IsTrue(mgr.IsDialogueActive);
            Assert.IsFalse(seqBCompleted);

            // Outer pause (e.g. PauseMenuManager) stacks on top -> ActivePauseCount == 2
            var outerPauseOwner = new object();
            GameplayTimeController.AcquirePause(outerPauseOwner, 0f);
            Assert.AreEqual(2, GameplayTimeController.ActivePauseCount);

            InvokePrivate(mgr, "Update");
            Assert.IsTrue(GetPrivateField<bool>(mgr, "wasBlockedByOuterPause"));

            // Outer pause releases -> first Update clears grace flag without advancing dialogue
            GameplayTimeController.ReleasePause(outerPauseOwner);
            Assert.AreEqual(1, GameplayTimeController.ActivePauseCount);

            InvokePrivate(mgr, "Update");
            Assert.IsFalse(GetPrivateField<bool>(mgr, "wasBlockedByOuterPause"));
            Assert.IsTrue(mgr.IsDialogueActive);
            Assert.AreEqual(0, GetPrivateField<int>(mgr, "currentLineIndex"));

            mgr.EndDialogue();
            Assert.IsFalse(mgr.IsDialogueActive);
            Assert.AreEqual(Time.frameCount, mgr.LastDialogueEndedFrame);
            Assert.AreEqual(0, GameplayTimeController.ActivePauseCount);
        }

        [Test]
        public void Player_CancelActiveCombatForModal_AndSameFrameDialogueCloseSuppression()
        {
            var playerGo = Track(new GameObject("TestPlayer"));
            var rb = playerGo.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.linearVelocity = new Vector3(4f, -1.5f, 3f);

            var inputHandler = playerGo.AddComponent<PlayerInputHandler>();
            var rangedCombat = playerGo.AddComponent<PlayerRangedCombat>();
            var meleeCombat = playerGo.AddComponent<PlayerMeleeCombat>();
            var animController = playerGo.AddComponent<PlayerAnimatorController>();
            var health = playerGo.AddComponent<PlayerHealth>();
            var player = playerGo.AddComponent<Player>();

            InvokePrivate(player, "Awake");
            inputHandler.Initialize();
            animController.Initialize();
            rangedCombat.Initialize();
            health.Initialize(() => false, null);

            // Simulate active ranged aim, walking, and buffered attack/dash
            SetPrivateField(rangedCombat, "isAimingRanged", true);
            SetPrivateField(inputHandler, "attackRequested", true);
            SetPrivateField(inputHandler, "dashRequested", true);
            animController.SetWalking(true);

            player.CancelActiveCombatForModal();

            Assert.IsFalse(rangedCombat.IsAimingRanged);
            Assert.IsFalse(inputHandler.AttackRequested);
            Assert.IsFalse(inputHandler.DashRequested);
            Assert.IsFalse(animController.isWalking);
            Assert.AreEqual(0f, rb.linearVelocity.x, 0.001f);
            Assert.AreEqual(-1.5f, rb.linearVelocity.y, 0.001f);
            Assert.AreEqual(0f, rb.linearVelocity.z, 0.001f);

            // Same-frame dialogue close suppresses attack/dash inputs in Player.Update
            DialogueManager dlgMgr = CreateDialogueManager();
            var speaker = CreateSpeaker("Kemuning Emas");
            var seq = CreateSequence("hub_kemuning_close", 0, false, true, speaker, "Farewell.");
            dlgMgr.StartDialogue(seq);
            dlgMgr.EndDialogue();
            Assert.AreEqual(Time.frameCount, dlgMgr.LastDialogueEndedFrame);

            SetPrivateField(inputHandler, "attackRequested", true);
            SetPrivateField(inputHandler, "dashRequested", true);

            InvokePrivate(player, "Update");

            Assert.IsFalse(inputHandler.AttackRequested, "Attack request must be cleared on the frame dialogue closes.");
            Assert.IsFalse(inputHandler.DashRequested, "Dash request must be cleared on the frame dialogue closes.");
        }

        [Test]
        public void InteractionPromptUI_ShowHide_NullSpeakerFallback_AndTriggerIgnoresHurtbox()
        {
            var (ui, root, cg, text) = CreatePromptUI();

            Assert.IsFalse(ui.IsVisible);
            Assert.IsFalse(root.activeSelf);
            Assert.AreEqual(0f, cg.alpha, 0.001f);

            ui.Show("[F] Speak with Cempaka Indah");
            Assert.IsTrue(ui.IsVisible);
            Assert.IsTrue(root.activeSelf);
            Assert.AreEqual(1f, cg.alpha, 0.001f);
            Assert.IsFalse(cg.interactable);
            Assert.IsFalse(cg.blocksRaycasts);
            Assert.AreEqual("[F] Speak with Cempaka Indah", text.text);

            Assert.DoesNotThrow(() => ui.Show(null));
            Assert.AreEqual(string.Empty, ui.CurrentText);

            ui.Hide();
            Assert.IsFalse(ui.IsVisible);
            Assert.IsFalse(root.activeSelf);
            Assert.AreEqual(0f, cg.alpha, 0.001f);

            // Null speaker falls back to BoonPrincess enum name
            var (nullSpeakerNpc, _, _) = CreateNpc(BoonPrincess.BungaPurnama, Vector3.zero, null, null);
            Assert.AreEqual("BungaPurnama", nullSpeakerNpc.DisplayName);

            // Trigger must ignore player attack Hurtbox triggers
            var (controller, _) = CreateHubController();
            var hurtboxGo = Track(new GameObject("MeleeHurtbox"));
            var hurtboxCol = hurtboxGo.AddComponent<BoxCollider>();
            hurtboxCol.isTrigger = true;
            hurtboxGo.AddComponent<Rigidbody>();
            hurtboxGo.AddComponent<Hurtbox>();

            InvokePrivate(nullSpeakerNpc, "OnTriggerEnter", hurtboxCol);
            Assert.AreEqual(0, controller.InRangeCount);
            Assert.IsFalse(nullSpeakerNpc.IsPlayerInRange);
        }
    }
}
