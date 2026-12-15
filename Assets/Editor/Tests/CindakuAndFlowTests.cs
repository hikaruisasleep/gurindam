using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Gurindam.Boons;
using Gurindam.Boss.Cindaku;
using Gurindam.SaveSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Gurindam.Tests.EditMode
{
    public class CindakuAndFlowTests
    {
        private const int TestLayer = 30;
        private static readonly Regex EditModeDestroyError = new Regex("Destroy may not be called from edit mode");

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private readonly List<string> createdProfileIds = new List<string>();
        private float savedTimeScale;
        private bool savedAudioPause;
        private bool savedCursorVisible;
        private CursorLockMode savedCursorLockMode;

        private class TestDamageable : MonoBehaviour, IDamageable
        {
            public int HitCount { get; private set; }
            public DamageInfo LastDamageInfo { get; private set; }

            public void TakeDamage(DamageInfo damageInfo)
            {
                HitCount++;
                LastDamageInfo = damageInfo;
            }
        }

        [SetUp]
        public void SetUp()
        {
            savedTimeScale = Time.timeScale;
            savedAudioPause = AudioListener.pause;
            savedCursorVisible = Cursor.visible;
            savedCursorLockMode = Cursor.lockState;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = savedTimeScale;
            AudioListener.pause = savedAudioPause;
            Cursor.visible = savedCursorVisible;
            Cursor.lockState = savedCursorLockMode;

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

        private (CindakuHealth health, CindakuStateMachine fsm) CreateBoss()
        {
            var go = Track(new GameObject("TestCindaku"));
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            var health = go.AddComponent<CindakuHealth>();
            var fsm = go.AddComponent<CindakuStateMachine>();

            fsm.Initialize();
            health.Initialize(() => fsm.IsParryableWindowActive, () => fsm.TriggerParryStagger());
            fsm.OnStateChanged += s => health.IsStaggered = (s == CindakuState.Staggered);
            return (health, fsm);
        }

        [Test]
        public void CindakuHealth_EdgeCases_IgnoresZeroNegativeAndPostDeathDamage_SkipToNotch_AndDeathRaisesBoonEvent()
        {
            var (health, fsm) = CreateBoss();
            float startHp = health.CurrentHealth;
            int changedCount = 0;
            health.OnHealthChanged += (_, _) => changedCount++;

            fsm.TriggerParryStagger();

            // Zero and negative damage are ignored
            health.TakeDamage(new DamageInfo { damage = 0f });
            health.TakeDamage(new DamageInfo { damage = -50f });
            Assert.AreEqual(startHp, health.CurrentHealth, 0.001f);
            Assert.AreEqual(0, changedCount);

            // SkipToNotch(0.25f) bypasses 0.65 and 0.25 notches, leaving only 0.05
            health.SkipToNotch(0.25f);
            var reached = new List<float>();
            health.OnNotchReached += n => reached.Add(n);

            health.TakeDamage(new DamageInfo { damage = health.MaxHealth * 0.99f });
            Assert.AreEqual(health.MaxHealth * 0.05f, health.CurrentHealth, 0.01f);
            CollectionAssert.AreEqual(new[] { 0.05f }, reached);

            // Next stagger with no notches left kills boss and raises BoonCombatEvents.OnEnemyKilled
            int killEventCount = 0;
            GameObject killedVictim = null;
            GameObject killedBy = null;
            void OnKilled(GameObject v, GameObject k)
            {
                killEventCount++;
                killedVictim = v;
                killedBy = k;
            }

            var attacker = Track(new GameObject("PlayerAttacker"));
            BoonCombatEvents.OnEnemyKilled += OnKilled;
            try
            {
                fsm.SetState(CindakuState.Neutral);
                fsm.TriggerParryStagger();
                health.TakeDamage(new DamageInfo { damage = health.MaxHealth, attacker = attacker });

                Assert.IsTrue(health.IsDead);
                Assert.AreEqual(0f, health.CurrentHealth, 0.001f);
                Assert.AreEqual(0f, health.HealthPercent, 0.001f);
                Assert.AreEqual(1, killEventCount);
                Assert.AreSame(health.gameObject, killedVictim);
                Assert.AreSame(attacker, killedBy);

                // Post-death damage is ignored
                int before = changedCount;
                health.TakeDamage(new DamageInfo { damage = 100f, attacker = attacker });
                Assert.AreEqual(before, changedCount);
                Assert.AreEqual(1, killEventCount);
            }
            finally
            {
                BoonCombatEvents.OnEnemyKilled -= OnKilled;
            }
        }

        [Test]
        public void CindakuStateMachine_EdgeCases_IdempotentSetState_DeadIsTerminal_AndNotchForcesWakeUpWarning()
        {
            var (health, fsm) = CreateBoss();

            int stateChangeCount = 0;
            fsm.OnStateChanged += _ => stateChangeCount++;

            // Setting same state is a no-op
            fsm.SetState(CindakuState.Neutral);
            Assert.AreEqual(0, stateChangeCount);

            // Leaving NeutralAttack clears IsParryableWindowActive
            fsm.SetState(CindakuState.NeutralAttack);
            fsm.SetParryWindowActive(true);
            fsm.SetState(CindakuState.Neutral);
            Assert.IsFalse(fsm.IsParryableWindowActive);

            // Notch reached while Staggered fires OnWakeUpWarning immediately
            int wakeWarnings = 0;
            fsm.OnWakeUpWarning += () => wakeWarnings++;
            fsm.TriggerParryStagger();
            health.IsStaggered = true;
            health.TakeDamage(new DamageInfo { damage = health.MaxHealth * 0.5f }); // hits 65% notch
            fsm.ForceWakeUpSequence();
            Assert.AreEqual(1, wakeWarnings);

            // Dead state is terminal: SetState and TriggerParryStagger are ignored
            fsm.SetState(CindakuState.Dead);
            int changesAtDeath = stateChangeCount;
            fsm.SetState(CindakuState.Neutral);
            fsm.TriggerParryStagger();
            Assert.AreEqual(CindakuState.Dead, fsm.CurrentState);
            Assert.AreEqual(changesAtDeath, stateChangeCount);
        }

        [Test]
        public void CindakuBoss_InitializeAndDebugSkipToFinalStandoff_SetsNeutralAndShrinksArena()
        {
            var go = Track(new GameObject("CindakuPhaseTest"));
            go.AddComponent<Rigidbody>().isKinematic = true;
            var health = go.AddComponent<CindakuHealth>();
            var fsm = go.AddComponent<CindakuStateMachine>();
            var arena = go.AddComponent<CindakuArenaContext>();
            go.AddComponent<TelegraphHitboxSpawner>();
            go.AddComponent<CindakuVisualFeedback>();
            var boss = go.AddComponent<CindakuBoss>();

            boss.Initialize();
            boss.StartEncounter();
            Assert.AreEqual(CindakuPhase.Phase1, boss.CurrentPhase);

            fsm.SetState(CindakuState.NeutralAttack);
            boss.DebugSkipToPhase(CindakuPhase.FinalStandoff);

            Assert.AreEqual(CindakuPhase.FinalStandoff, boss.CurrentPhase);
            Assert.AreEqual(CindakuState.Neutral, fsm.CurrentState);
            Assert.AreEqual(6f, arena.CurrentArenaRadius, 0.01f);
            Assert.AreEqual(health.MaxHealth * 0.05f, health.CurrentHealth, 0.01f);
        }

        [Test]
        public void BossAttackHitbox_TryParry_AndOnTriggerEnter_EdgeCases()
        {
            // Unparryable TryParry returns false
            var unparryGo = Track(new GameObject("Unparryable"));
            unparryGo.AddComponent<BoxCollider>();
            unparryGo.AddComponent<Rigidbody>();
            var unparry = unparryGo.AddComponent<BossAttackHitbox>();
            var soUnparry = new SerializedObject(unparry);
            soUnparry.FindProperty("targetMask").intValue = 1 << TestLayer;
            soUnparry.ApplyModifiedPropertiesWithoutUndo();
            InvokePrivate(unparry, "Awake");
            unparry.Initialize(null, Vector3.zero, new BossHitboxData
            {
                isParryable = false,
                damage = 20f,
                knockbackForce = 5f,
                activeDuration = 0f // clamped to 0.01f
            });
            Assert.IsFalse(unparry.TryParry());

            // Hurtbox overlapping unparryable hitbox does NOT parry it
            var hurtboxGo = Track(new GameObject("PlayerHurtbox"));
            hurtboxGo.AddComponent<BoxCollider>();
            hurtboxGo.AddComponent<Rigidbody>();
            hurtboxGo.AddComponent<Hurtbox>();
            var hurtboxCol = hurtboxGo.GetComponent<BoxCollider>();
            InvokePrivate(unparry, "OnTriggerEnter", hurtboxCol);
            Assert.IsFalse(unparry.TryParry());

            // Layer mask filter & no double-hit on target
            var wrongLayerTarget = Track(new GameObject("WrongLayer"));
            wrongLayerTarget.layer = 0;
            var wrongCol = wrongLayerTarget.AddComponent<BoxCollider>();
            var wrongDmg = wrongLayerTarget.AddComponent<TestDamageable>();
            InvokePrivate(unparry, "OnTriggerEnter", wrongCol);
            Assert.AreEqual(0, wrongDmg.HitCount);

            var validTarget = Track(new GameObject("ValidPlayer"));
            validTarget.layer = TestLayer;
            var validCol = validTarget.AddComponent<BoxCollider>();
            var validDmg = validTarget.AddComponent<TestDamageable>();
            InvokePrivate(unparry, "OnTriggerEnter", validCol);
            InvokePrivate(unparry, "OnTriggerEnter", validCol);
            Assert.AreEqual(1, validDmg.HitCount);
            Assert.AreEqual(20f, validDmg.LastDamageInfo.damage, 0.001f);

            // Parryable hitbox: TryParry succeeds once, invokes callback, and rejects second parry
            var parryGo = Track(new GameObject("Parryable"));
            parryGo.AddComponent<BoxCollider>();
            parryGo.AddComponent<Rigidbody>();
            var parry = parryGo.AddComponent<BossAttackHitbox>();
            int parriedCount = 0;
            parry.Initialize(null, Vector3.forward, new BossHitboxData
            {
                isParryable = true,
                damage = 15f,
                activeDuration = 1f
            }, () => parriedCount++);

            Assert.IsTrue(parry.TryParry());
            Assert.AreEqual(1, parriedCount);
            Assert.IsFalse(parry.TryParry());

            // Hurtbox overlapping a fresh parryable hitbox triggers TryParry
            var parry2Go = Track(new GameObject("Parryable2"));
            parry2Go.AddComponent<BoxCollider>();
            parry2Go.AddComponent<Rigidbody>();
            var parry2 = parry2Go.AddComponent<BossAttackHitbox>();
            int parried2 = 0;
            parry2.Initialize(null, Vector3.forward, new BossHitboxData
            {
                isParryable = true,
                damage = 15f,
                activeDuration = 1f
            }, () => parried2++);

            InvokePrivate(parry2, "OnTriggerEnter", hurtboxCol);
            Assert.AreEqual(1, parried2);
        }

        [Test]
        public void BossHealthBar_OnEnableSubscribesAndSyncsSlider_OnDisableUnsubscribes()
        {
            var (bossHealth, fsm) = CreateBoss();

            var barGo = Track(new GameObject("BossHealthBar"));
            var slider = barGo.AddComponent<Slider>();
            var bar = barGo.AddComponent<BossHealthBar>();
            var so = new SerializedObject(bar);
            so.FindProperty("bossHealth").objectReferenceValue = bossHealth;
            so.ApplyModifiedPropertiesWithoutUndo();

            InvokePrivate(bar, "Awake");
            InvokePrivate(bar, "OnEnable");
            Assert.AreEqual(bossHealth.MaxHealth, slider.maxValue, 0.001f);
            Assert.AreEqual(bossHealth.MaxHealth, slider.value, 0.001f);

            fsm.TriggerParryStagger();
            bossHealth.TakeDamage(new DamageInfo { damage = 150f });
            Assert.AreEqual(bossHealth.CurrentHealth, slider.value, 0.001f);

            // After OnDisable, further HP changes do not update slider
            InvokePrivate(bar, "OnDisable");
            float frozenValue = slider.value;
            bossHealth.TakeDamage(new DamageInfo { damage = 100f });
            Assert.AreEqual(frozenValue, slider.value, 0.001f);
        }

        [Test]
        public void PauseMenuManager_PauseResumeToggle_Idempotency_AndOnDisableAutoResumes()
        {
            var mgrGo = Track(new GameObject("PauseMenuManager"));
            var overlayGo = Track(new GameObject("PauseOverlay"));
            overlayGo.SetActive(true);

            var mgr = mgrGo.AddComponent<PauseMenuManager>();
            var so = new SerializedObject(mgr);
            so.FindProperty("pauseOverlay").objectReferenceValue = overlayGo;
            so.FindProperty("manageCursor").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            InvokePrivate(mgr, "Awake");
            Assert.IsFalse(mgr.IsPaused);
            Assert.IsFalse(overlayGo.activeSelf);

            // Resume while not paused is a safe no-op
            mgr.Resume();
            Assert.IsFalse(mgr.IsPaused);

            mgr.Pause();
            Assert.IsTrue(mgr.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            Assert.IsTrue(AudioListener.pause);
            Assert.IsTrue(overlayGo.activeSelf);

            // Second Pause is idempotent
            mgr.Pause();
            Assert.IsTrue(mgr.IsPaused);

            mgr.doButtonResume();
            Assert.IsFalse(mgr.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsFalse(AudioListener.pause);
            Assert.IsFalse(overlayGo.activeSelf);

            mgr.TogglePause();
            Assert.IsTrue(mgr.IsPaused);

            // OnDisable while paused automatically resumes
            InvokePrivate(mgr, "OnDisable");
            Assert.IsFalse(mgr.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsFalse(AudioListener.pause);
        }

        [Test]
        public void PauseMenuManager_RestartAndQuit_ShowConfirmationDialog_CancelAndTogglePauseCloseCleanly()
        {
            var mgrGo = Track(new GameObject("PauseMenuManagerConfirm"));
            var overlayGo = Track(new GameObject("PauseOverlay", typeof(RectTransform)));

            var mgr = mgrGo.AddComponent<PauseMenuManager>();
            var so = new SerializedObject(mgr);
            so.FindProperty("pauseOverlay").objectReferenceValue = overlayGo;
            so.FindProperty("manageCursor").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            InvokePrivate(mgr, "Awake");
            mgr.Pause();
            Assert.IsTrue(mgr.IsPaused);
            Assert.IsFalse(mgr.IsConfirmationOpen);

            // Restart opens confirmation dialog and stays paused
            mgr.doButtonRestart();
            Assert.IsTrue(mgr.IsPaused);
            Assert.IsTrue(mgr.IsConfirmationOpen);
            Assert.AreEqual(PauseMenuManager.PendingExitAction.Restart, mgr.CurrentPendingAction);
            Assert.AreEqual("Restart Run?", mgr.ConfirmTitleText.text);
            StringAssert.Contains("forfeit", mgr.ConfirmMessageText.text);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);

            // Cancel closes confirmation and stays paused
            mgr.doButtonCancelExit();
            Assert.IsTrue(mgr.IsPaused);
            Assert.IsFalse(mgr.IsConfirmationOpen);
            Assert.AreEqual(PauseMenuManager.PendingExitAction.None, mgr.CurrentPendingAction);

            // Quit opens confirmation dialog
            mgr.doButtonQuitToMenu();
            Assert.IsTrue(mgr.IsConfirmationOpen);
            Assert.AreEqual(PauseMenuManager.PendingExitAction.QuitToMenu, mgr.CurrentPendingAction);
            Assert.AreEqual("Quit to Menu?", mgr.ConfirmTitleText.text);
            StringAssert.Contains("forfeit", mgr.ConfirmMessageText.text);

            // First TogglePause closes confirmation without unpausing
            mgr.TogglePause();
            Assert.IsTrue(mgr.IsPaused);
            Assert.IsFalse(mgr.IsConfirmationOpen);

            // Second TogglePause resumes cleanly
            mgr.TogglePause();
            Assert.IsFalse(mgr.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsFalse(AudioListener.pause);
        }

        [Test]
        public void SceneDoor_AwakeLockedAndUnlocked_AndUnlockTogglesColliderAndVisuals()
        {
            var doorGo = Track(new GameObject("SceneDoor"));
            var col = doorGo.AddComponent<BoxCollider>();
            col.isTrigger = false;
            var visualGo = Track(new GameObject("DoorVisual"));

            var door = doorGo.AddComponent<SceneDoor>();
            var so = new SerializedObject(door);
            so.FindProperty("startLocked").boolValue = true;
            var visualsProp = so.FindProperty("showWhenUnlocked");
            visualsProp.arraySize = 2;
            visualsProp.GetArrayElementAtIndex(0).objectReferenceValue = visualGo;
            visualsProp.GetArrayElementAtIndex(1).objectReferenceValue = null; // null entry must not throw
            so.ApplyModifiedPropertiesWithoutUndo();

            InvokePrivate(door, "Awake");
            Assert.IsTrue(col.isTrigger);
            Assert.IsFalse(col.enabled);
            Assert.IsFalse(visualGo.activeSelf);

            door.Unlock();
            Assert.IsTrue(col.enabled);
            Assert.IsTrue(visualGo.activeSelf);
        }

        [Test]
        public void SceneDoor_AutoUnlocksWhenEnemySpawnerCompletesAllWaves_AndUnsubscribesOnDisable()
        {
            var spawnerGo = Track(new GameObject("EnemySpawner"));
            var spawner = spawnerGo.AddComponent<EnemySpawner>();

            var doorGo = Track(new GameObject("SceneDoor_Auto"));
            var col = doorGo.AddComponent<BoxCollider>();
            var visualGo = Track(new GameObject("DoorVisual_Auto"));

            var door = doorGo.AddComponent<SceneDoor>();
            var so = new SerializedObject(door);
            so.FindProperty("startLocked").boolValue = true;
            var visualsProp = so.FindProperty("showWhenUnlocked");
            visualsProp.arraySize = 1;
            visualsProp.GetArrayElementAtIndex(0).objectReferenceValue = visualGo;
            so.ApplyModifiedPropertiesWithoutUndo();

            InvokePrivate(door, "Awake");
            InvokePrivate(door, "OnEnable");

            Assert.IsFalse(col.enabled);
            Assert.IsFalse(visualGo.activeSelf);

            spawner.onAllWavesCompleted.Invoke();

            Assert.IsTrue(col.enabled);
            Assert.IsTrue(visualGo.activeSelf);

            // Second door unsubscribes on OnDisable and stays locked when event fires
            var door2Go = Track(new GameObject("SceneDoor_Disabled"));
            var col2 = door2Go.AddComponent<BoxCollider>();
            var visual2Go = Track(new GameObject("DoorVisual_Disabled"));

            var door2 = door2Go.AddComponent<SceneDoor>();
            var so2 = new SerializedObject(door2);
            so2.FindProperty("startLocked").boolValue = true;
            var visuals2Prop = so2.FindProperty("showWhenUnlocked");
            visuals2Prop.arraySize = 1;
            visuals2Prop.GetArrayElementAtIndex(0).objectReferenceValue = visual2Go;
            so2.ApplyModifiedPropertiesWithoutUndo();

            InvokePrivate(door2, "Awake");
            InvokePrivate(door2, "OnEnable");
            InvokePrivate(door2, "OnDisable");

            spawner.onAllWavesCompleted.Invoke();

            Assert.IsFalse(col2.enabled);
            Assert.IsFalse(visual2Go.activeSelf);
        }

        [Test]
        public void PlayerHealthBar_UpdateHealthBar_ComputesRatioAndGuardsZeroOrNegativeMaxHealth()
        {
            var barGo = Track(new GameObject("PlayerHealthBar"));
            var slider = barGo.AddComponent<Slider>();
            var bar = barGo.AddComponent<PlayerHealthBar>();
            InvokePrivate(bar, "Awake");

            InvokePrivate(bar, "UpdateHealthBar", 45f, 100f);
            Assert.AreEqual(0.45f, slider.value, 0.001f);

            // Zero or negative maxHealth must not divide by zero or overwrite slider
            InvokePrivate(bar, "UpdateHealthBar", 50f, 0f);
            Assert.AreEqual(0.45f, slider.value, 0.001f);

            InvokePrivate(bar, "UpdateHealthBar", 50f, -10f);
            Assert.AreEqual(0.45f, slider.value, 0.001f);
        }

        [Test]
        public void SaveSystem_EdgeCases_InvalidSaveArgs_SanitizedProfileId_MissingDelete_MalformedTimestamp_AndEmptyKeys()
        {
            // Invalid Save calls log error and return false
            LogAssert.Expect(LogType.Error, new Regex("Cannot save null profile"));
            Assert.IsFalse(SaveProfileStorage.Save(null));

            LogAssert.Expect(LogType.Error, new Regex("Cannot save null profile"));
            Assert.IsFalse(SaveProfileStorage.Save(new SaveProfileData { profileId = "   " }));

            // Exists / Delete on empty or missing profiles
            Assert.IsFalse(SaveProfileStorage.Exists("   "));
            Assert.IsFalse(SaveProfileStorage.Delete(string.Empty));
            Assert.IsFalse(SaveProfileStorage.Delete("missing_" + Guid.NewGuid().ToString("N")));

            // Invalid filename characters in profileId are sanitized
            string rawId = "test:invalid/id_" + Guid.NewGuid().ToString("N");
            createdProfileIds.Add(rawId);
            Assert.IsTrue(SaveProfileStorage.Save(new SaveProfileData { profileId = rawId, profileName = "Sanitized" }));
            Assert.IsTrue(SaveProfileStorage.Exists(rawId));
            Assert.IsTrue(SaveProfileStorage.TryLoad(rawId, out SaveProfileData loaded));
            Assert.AreEqual("Sanitized", loaded.profileName);

            // SaveProfileData edge cases: malformed timestamp & empty keys
            var data = new SaveProfileData { lastPlayedUtc = "not-a-timestamp" };
            Assert.AreEqual(DateTime.MinValue, data.GetLastPlayedUtc());
            Assert.IsFalse(data.HasSeenDialogue(""));
            Assert.IsFalse(data.MarkDialogueSeen(""));
            Assert.AreEqual(0, data.GetPrincessRouteCount(""));
            Assert.AreEqual(0, data.IncrementPrincessRoute(""));

            // SaveManager without active profile handles mutators safely
            var mgrGo = Track(new GameObject("SaveManagerNoProfile"));
            var mgr = mgrGo.AddComponent<SaveManager>();
            Assert.IsFalse(mgr.SaveActiveProfile());
            mgr.AddHeritagePoints(50);
            Assert.IsFalse(mgr.UnlockAbility("Ability"));
            Assert.IsFalse(mgr.CollectGurindamFragment("Frag"));

            string pId = "mgr_edge_" + Guid.NewGuid().ToString("N");
            createdProfileIds.Add(pId);
            mgr.CreateProfile(pId, "   "); // whitespace profileName falls back to pId
            Assert.AreEqual(pId, mgr.ActiveProfile.profileName);
            mgr.AddHeritagePoints(0);
            Assert.AreEqual(0, mgr.ActiveProfile.heritagePoints);
            Assert.IsFalse(mgr.UnlockAbility(""));
            Assert.IsFalse(mgr.CollectGurindamFragment(""));
        }

        [Test]
        public void SpawnPatternCalculator_EdgeCases_ZeroCount_ZeroForward_RadiusBelowMin_AndResolveOverlapEdgeCases()
        {
            SpawnPattern[] patterns = (SpawnPattern[])Enum.GetValues(typeof(SpawnPattern));
            foreach (SpawnPattern pattern in patterns)
            {
                Vector3 offset = SpawnPatternCalculator.CalculateOffset(
                    pattern,
                    0,
                    0, // zero totalCount should clamp to 1 without DivideByZero
                    Vector3.zero, // zero forward should fall back to Vector3.forward
                    1f, // below minSpawnRadius
                    90f,
                    1f,
                    5f,
                    0);

                Assert.IsFalse(float.IsNaN(offset.x) || float.IsNaN(offset.y) || float.IsNaN(offset.z), $"NaN for {pattern}");
                Assert.GreaterOrEqual(offset.magnitude, 4.99f, $"Min radius violated for {pattern}");
            }

            // ResolveOverlap with null, empty, or non-positive spacing returns candidate unchanged
            Vector3 candidate = new Vector3(1f, 2f, 3f);
            Assert.AreEqual(candidate, SpawnPatternCalculator.ResolveOverlap(candidate, null, 2f, Vector3.zero, 4f));
            Assert.AreEqual(candidate, SpawnPatternCalculator.ResolveOverlap(candidate, new List<Vector3>(), 2f, Vector3.zero, 4f));
            Assert.AreEqual(candidate, SpawnPatternCalculator.ResolveOverlap(candidate, new List<Vector3> { candidate }, 0f, Vector3.zero, 4f));
        }
    }
}
