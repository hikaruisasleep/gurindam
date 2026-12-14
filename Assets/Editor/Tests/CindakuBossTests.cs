using System.Collections.Generic;
using System.Reflection;
using Gurindam.Boss.Cindaku;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gurindam.Tests.EditMode
{
    public class CindakuBossTests
    {
        private readonly List<Object> createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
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

        private (CindakuBoss boss, CindakuHealth health, CindakuStateMachine fsm, CindakuArenaContext arena, GameObject player) CreateBossHarness()
        {
            GameObject playerGo = Track(new GameObject("TestPlayer"));
            playerGo.transform.position = new Vector3(0f, 5f, -5f);

            GameObject centerGo = Track(new GameObject("TestArenaCenter"));
            centerGo.transform.position = new Vector3(0f, 5f, 0f);

            GameObject bossGo = Track(new GameObject("TestCindaku"));
            bossGo.transform.position = new Vector3(0f, 5f, 0f);
            bossGo.AddComponent<BoxCollider>();
            bossGo.AddComponent<MeshRenderer>();
            Rigidbody rb = bossGo.AddComponent<Rigidbody>();
            rb.isKinematic = true;

            CindakuHealth health = bossGo.AddComponent<CindakuHealth>();
            CindakuStateMachine fsm = bossGo.AddComponent<CindakuStateMachine>();
            CindakuArenaContext arena = bossGo.AddComponent<CindakuArenaContext>();
            bossGo.AddComponent<TelegraphHitboxSpawner>();
            bossGo.AddComponent<CindakuVisualFeedback>();
            CindakuBoss boss = bossGo.AddComponent<CindakuBoss>();

            arena.SetArenaCenter(centerGo.transform);
            arena.SetFloorReference(centerGo.transform);
            arena.SetPlayerTransform(playerGo.transform);

            boss.Initialize();
            boss.SetRandomProvider((min, _) => min, (min, _) => min);

            return (boss, health, fsm, arena, playerGo);
        }

        [Test]
        public void CindakuHealth_NonStaggeredNonParry_TakesNoDamage_AndRaisesBlockedHit()
        {
            var (_, health, fsm, _, _) = CreateBossHarness();
            float startHp = health.CurrentHealth;
            int blockedCount = 0;
            health.OnBlockedHit += _ => blockedCount++;

            health.TakeDamage(new DamageInfo { damage = 200f, knockbackForce = 0f });

            Assert.AreEqual(startHp, health.CurrentHealth, 0.001f);
            Assert.AreEqual(1, blockedCount);
            Assert.AreEqual(CindakuState.Neutral, fsm.CurrentState);
        }

        [Test]
        public void CindakuHealth_Staggered_ClampsDamageAtPhaseNotches_65_25_5_LocksNotch_AndDefeatsAtZero()
        {
            var (_, health, fsm, _, _) = CreateBossHarness();
            float maxHp = health.MaxHealth;
            var reachedNotches = new List<float>();
            bool died = false;

            health.OnNotchReached += n => reachedNotches.Add(n);
            health.OnDeath += () => died = true;

            // Enter Staggered and deal massive damage -> clamps at 65% and locks remaining stagger
            fsm.TriggerParryStagger();
            health.IsStaggered = true;
            health.TakeDamage(new DamageInfo { damage = maxHp * 0.9f });
            Assert.AreEqual(maxHp * 0.65f, health.CurrentHealth, 0.01f);
            Assert.IsTrue(health.IsNotchLocked);

            // Further damage while notch-locked in the same stagger is ignored
            health.TakeDamage(new DamageInfo { damage = maxHp * 0.9f });
            Assert.AreEqual(maxHp * 0.65f, health.CurrentHealth, 0.01f);
            Assert.AreEqual(1, reachedNotches.Count);

            // Second stagger -> clamps at 25%
            fsm.SetState(CindakuState.Neutral);
            fsm.TriggerParryStagger();
            health.IsStaggered = true;
            health.TakeDamage(new DamageInfo { damage = maxHp * 0.9f });
            Assert.AreEqual(maxHp * 0.25f, health.CurrentHealth, 0.01f);
            Assert.AreEqual(2, reachedNotches.Count);

            // Third stagger -> clamps at 5%
            fsm.SetState(CindakuState.Neutral);
            fsm.TriggerParryStagger();
            health.IsStaggered = true;
            health.TakeDamage(new DamageInfo { damage = maxHp * 0.9f });
            Assert.AreEqual(maxHp * 0.05f, health.CurrentHealth, 0.01f);
            Assert.AreEqual(3, reachedNotches.Count);

            // Final Standoff stagger (all notches consumed) -> uncapped lethal damage
            fsm.SetState(CindakuState.Neutral);
            fsm.TriggerParryStagger();
            health.IsStaggered = true;
            health.TakeDamage(new DamageInfo { damage = maxHp * 0.2f });
            Assert.AreEqual(0f, health.CurrentHealth, 0.001f);
            Assert.IsTrue(health.IsDead);
            Assert.IsTrue(died);
            Assert.AreEqual(CindakuState.Dead, fsm.CurrentState);
        }

        [Test]
        public void CindakuStateMachine_ParryableBodyWindow_TransitionsNeutralAttackToStaggered()
        {
            var (_, health, fsm, _, _) = CreateBossHarness();
            fsm.SetState(CindakuState.NeutralAttack);
            fsm.SetParryWindowActive(true);

            health.TakeDamage(new DamageInfo { damage = 50f });

            Assert.AreEqual(CindakuState.Staggered, fsm.CurrentState);
            Assert.IsTrue(health.IsStaggered);
            Assert.IsFalse(fsm.IsParryableWindowActive);
            Assert.AreEqual(health.MaxHealth - 50f, health.CurrentHealth, 0.01f);
        }

        [Test]
        public void CindakuStateMachine_TwoStageStagger_RetreatsAfterStationaryAndFiresWakeUp()
        {
            var (boss, _, fsm, _, player) = CreateBossHarness();
            player.transform.position = new Vector3(0f, 5f, -5f);
            boss.transform.position = new Vector3(0f, 5f, 0f);

            int warnings = 0;
            int repulses = 0;
            fsm.OnWakeUpWarning += () => warnings++;
            fsm.OnWakeUpRepulseReady += () => repulses++;

            fsm.TriggerParryStagger(8f);

            // First 4s: stationary
            fsm.Tick(3.5f, boss.transform, player.transform.position, true);
            Assert.IsFalse(fsm.IsRetreatingInStagger);
            Assert.AreEqual(0f, boss.transform.position.z, 0.001f);

            // Stage 2 (4s - 6.8s): retreats away from player (+Z)
            fsm.Tick(2.5f, boss.transform, player.transform.position, true);
            Assert.IsTrue(fsm.IsRetreatingInStagger);
            Assert.Greater(boss.transform.position.z, 0.1f);
            Assert.AreEqual(0, warnings);

            // T - 1.2s warning (elapsed = 6.8s+)
            fsm.Tick(1.0f, boss.transform, player.transform.position, true);
            Assert.AreEqual(1, warnings);
            Assert.AreEqual(0, repulses);

            // T = 0s repulse & neutral recovery
            fsm.Tick(1.1f, boss.transform, player.transform.position, true);
            Assert.AreEqual(1, repulses);
            Assert.AreEqual(CindakuState.Neutral, fsm.CurrentState);
        }

        [Test]
        public void BossAttackHitbox_Polarity_TickExpiry_AndCancel()
        {
            var parryableGo = Track(new GameObject("ParryableHitbox"));
            parryableGo.AddComponent<BoxCollider>();
            parryableGo.AddComponent<Rigidbody>();
            var parryable = parryableGo.AddComponent<BossAttackHitbox>();
            parryable.Initialize(null, Vector3.forward, new BossHitboxData
            {
                isParryable = true,
                damage = 15f,
                knockbackForce = 5f,
                activeDuration = 1f
            });
            Assert.IsTrue(parryable.IsParryable);
            Assert.IsTrue(parryable.IsActive);

            var unparryableGo = Track(new GameObject("UnparryableHitbox"));
            unparryableGo.AddComponent<BoxCollider>();
            unparryableGo.AddComponent<Rigidbody>();
            var unparryable = unparryableGo.AddComponent<BossAttackHitbox>();
            unparryable.Initialize(null, Vector3.forward, new BossHitboxData
            {
                isParryable = false,
                damage = 20f,
                knockbackForce = 8f,
                activeDuration = 0.5f,
                speed = 4f
            });
            Assert.IsFalse(unparryable.IsParryable);

            unparryable.Tick(0.25f);
            Assert.IsTrue(unparryable.IsActive);
            Assert.AreEqual(1f, unparryableGo.transform.position.z, 0.01f);

            unparryable.Tick(0.3f);
            Assert.IsFalse(unparryable.IsActive);
        }

        [Test]
        public void TelegraphHitboxSpawner_ParryLeadIn_AndCancelAll_CleansUpInEditMode()
        {
            var spawnerGo = Track(new GameObject("TelegraphSpawner"));
            var spawner = spawnerGo.AddComponent<TelegraphHitboxSpawner>();
            bool parryWindowState = false;
            spawner.Initialize(active => parryWindowState = active, () => 5f);

            var prefabGo = Track(new GameObject("HitboxPrefab"));
            prefabGo.AddComponent<BoxCollider>();
            prefabGo.AddComponent<Rigidbody>();
            var prefab = prefabGo.AddComponent<BossAttackHitbox>();

            spawner.SpawnTelegraph(
                TelegraphShape.Circle,
                new Vector3(0f, 2f, 0f),
                Quaternion.identity,
                new Vector3(4f, 1f, 4f),
                2.0f,
                prefab,
                new BossHitboxData { isParryable = true, damage = 20f, activeDuration = 0.5f },
                spawnerGo,
                parryLeadIn: 0.6f);

            Assert.AreEqual(1, spawner.ActiveTelegraphCount);
            Assert.IsFalse(parryWindowState);

            // Before lead-in (t = 1.0s): parry window still closed
            spawner.Tick(1.0f);
            Assert.IsFalse(parryWindowState);

            // Inside lead-in (t = 1.5s >= 2.0 - 0.6): parry window opens
            spawner.Tick(0.5f);
            Assert.IsTrue(parryWindowState);
            Assert.IsTrue(spawner.HasActiveParryWindow);

            // CancelAll immediately closes parry window and clears telegraphs
            spawner.CancelAll();
            Assert.AreEqual(0, spawner.ActiveTelegraphCount);
            Assert.IsFalse(parryWindowState);
            Assert.IsFalse(spawner.HasActiveParryWindow);
        }

        [Test]
        public void CindakuBoss_Phase1ToPhase2_MultiBarTransition_RestoresHealthAndShrinksArena()
        {
            var (boss, health, fsm, arena, _) = CreateBossHarness();
            boss.StartEncounter();

            Assert.AreEqual(CindakuPhase.Phase1, boss.CurrentPhase);
            Assert.AreEqual(15f, arena.CurrentArenaRadius, 0.01f);

            // Advance 1 tick to enter SilekHarimau
            boss.TickForTest(0.05f);
            Assert.AreEqual(CindakuState.NeutralAttack, boss.CurrentState);
            Assert.AreEqual("SilekHarimau", boss.ActiveAttack.AttackName);

            // Parry via parry window and push HP to 65% notch
            fsm.SetParryWindowActive(true);
            health.TakeDamage(new DamageInfo { damage = 50f });
            Assert.AreEqual(CindakuState.Staggered, boss.CurrentState);

            health.TakeDamage(new DamageInfo { damage = 500f });
            Assert.AreEqual(health.MaxHealth * 0.65f, health.CurrentHealth, 0.01f);
            Assert.IsTrue(fsm.WakeUpWarningTriggered);

            // Tick past 1.2s wake-up lead time -> Ancestral Repulse -> PhaseTransition (invulnerable + full restore)
            boss.TickForTest(1.3f);
            Assert.AreEqual(CindakuPhase.Phase2, boss.CurrentPhase);
            Assert.AreEqual(CindakuState.PhaseTransition, boss.CurrentState);
            Assert.IsTrue(health.IsInvulnerable);
            Assert.AreEqual(15f * 0.85f, arena.CurrentArenaRadius, 0.01f);

            // Damage during invulnerable PhaseTransition is ignored
            float midRestoreHp = health.CurrentHealth;
            health.TakeDamage(new DamageInfo { damage = 200f });
            Assert.AreEqual(midRestoreHp, health.CurrentHealth, 0.01f);

            // Finish 1.0s transition -> full HP restored and Neutral resumed
            boss.TickForTest(1.1f);
            Assert.AreEqual(CindakuState.Neutral, boss.CurrentState);
            Assert.IsFalse(health.IsInvulnerable);
            Assert.AreEqual(health.MaxHealth, health.CurrentHealth, 0.01f);
        }

        [Test]
        public void PhantomPackAttack_IgnoresMelee_FakeRemovesSelf_RealTriggersParryableCounterLunge()
        {
            var (boss, _, _, arena, _) = CreateBossHarness();
            int counterEvents = 0;
            int parryEvents = 0;
            var context = new CindakuAttackContext(
                boss.transform,
                boss.gameObject,
                arena,
                boss.TelegraphSpawner,
                default,
                () => parryEvents++,
                () => counterEvents++,
                (min, _) => min, // realIndex = 0
                (min, _) => min);

            var attack = new PhantomPackAttack(PhantomPackConfig.Default);
            attack.Enter(context);
            Assert.AreEqual(3, attack.ActivePhantoms.Count);

            CindakuPhantom realPhantom = attack.ActivePhantoms[0];
            CindakuPhantom fakePhantom = attack.ActivePhantoms[1];
            Assert.IsTrue(realPhantom.IsReal);
            Assert.IsFalse(fakePhantom.IsReal);

            // Melee hit (isRanged = false) is ignored
            fakePhantom.TakeDamage(new DamageInfo { damage = 10f, isRanged = false });
            Assert.AreEqual(3, attack.ActivePhantoms.Count);

            // Ranged hit on fake destroys only that fake
            fakePhantom.TakeDamage(new DamageInfo { damage = 10f, isRanged = true });
            Assert.AreEqual(2, attack.ActivePhantoms.Count);
            Assert.IsFalse(attack.IsCounterLungeActive);

            // Ranged hit on real despawns remaining phantoms and triggers parryable counter-lunge
            realPhantom.TakeDamage(new DamageInfo { damage = 10f, isRanged = true });
            Assert.AreEqual(0, attack.ActivePhantoms.Count);
            Assert.AreEqual(1, counterEvents);
            Assert.IsTrue(attack.IsCounterLungeActive);
            Assert.IsTrue(boss.TelegraphSpawner.HasActiveParryWindow);

            attack.Cancel(context);
            boss.TelegraphSpawner.CancelAll();
        }

        [Test]
        public void CindakuBoss_FinalStandoff_RepeatsIfUnparried_AndDiesOnUncappedStagger()
        {
            var (boss, health, fsm, arena, _) = CreateBossHarness();
            boss.StartEncounter();
            boss.DebugSkipToPhase(CindakuPhase.FinalStandoff);

            Assert.AreEqual(CindakuPhase.FinalStandoff, boss.CurrentPhase);
            Assert.AreEqual(6f, arena.CurrentArenaRadius, 0.01f);
            Assert.AreEqual(health.MaxHealth * 0.05f, health.CurrentHealth, 0.01f);

            // Enter FinalStandoff attack
            boss.TickForTest(0.05f);
            Assert.AreEqual("FinalStandoff", boss.ActiveAttack.AttackName);

            // Before parryLeadIn (2.0 - 0.6 = 1.4s): parry window closed; after 1.5s: parry window open
            boss.TickForTest(1.0f);
            Assert.IsFalse(fsm.IsParryableWindowActive);
            boss.TickForTest(0.55f);
            Assert.IsTrue(fsm.IsParryableWindowActive);

            // Let slam + recovery finish without parrying -> returns to Neutral (no deadlock!)
            boss.TickForTest(2.0f);
            Assert.AreEqual(CindakuState.Neutral, boss.CurrentState);
            Assert.IsFalse(fsm.IsParryableWindowActive);

            // Next cycle opens parry window again; parry body hit -> uncapped 8s stagger -> lethal kill
            boss.TickForTest(0.6f); // neutral cooldown -> enters FinalStandoff again
            boss.TickForTest(1.55f); // enters parry lead-in
            Assert.IsTrue(fsm.IsParryableWindowActive);

            health.TakeDamage(new DamageInfo { damage = 20f });
            Assert.AreEqual(CindakuState.Staggered, boss.CurrentState);
            Assert.AreEqual(8.0f, fsm.ActiveStaggerDuration, 0.01f);

            bool defeatedEvent = false;
            boss.OnBossDefeated += () => defeatedEvent = true;

            health.TakeDamage(new DamageInfo { damage = 500f });
            Assert.IsTrue(health.IsDead);
            Assert.AreEqual(CindakuState.Dead, boss.CurrentState);
            Assert.AreEqual(CindakuPhase.Defeated, boss.CurrentPhase);
            Assert.IsTrue(defeatedEvent);
        }

        [Test]
        public void BossHealthBar_AutoBindsToLateActivatedBoss()
        {
            var barGo = Track(new GameObject("LateBossBar"));
            var slider = barGo.AddComponent<Slider>();
            var bar = barGo.AddComponent<BossHealthBar>();
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(BossHealthBar).GetMethod("Awake", flags)?.Invoke(bar, null);
            typeof(BossHealthBar).GetMethod("OnEnable", flags)?.Invoke(bar, null);

            var (_, health, _, _, _) = CreateBossHarness();
            Assert.AreEqual(health.MaxHealth, slider.maxValue, 0.001f);
            Assert.AreEqual(health.CurrentHealth, slider.value, 0.001f);

            typeof(BossHealthBar).GetMethod("OnDisable", flags)?.Invoke(bar, null);
        }

        [Test]
        public void DualityComboAttack_BodyDash_PlayerCloserThanMinDistance_DashesPastPlayerToMinDistance()
        {
            var (boss, _, _, arena, player) = CreateBossHarness();
            boss.transform.position = new Vector3(0f, 5f, 0f);
            player.transform.position = new Vector3(0f, 5f, 3f);

            var context = new CindakuAttackContext(
                boss.transform,
                boss.gameObject,
                arena,
                boss.TelegraphSpawner,
                default,
                () => { });

            DualityComboConfig config = DualityComboConfig.Default;
            var attack = new DualityComboAttack(config);

            // Run 1st and 2nd non-parryable executions
            for (int i = 0; i < 2; i++)
            {
                attack.Enter(context);
                attack.Tick(config.dashDelay + 0.01f, context);
                attack.Tick(config.dashAnticipation + config.linearDashData.activeDuration + 0.01f, context);
            }

            // 3rd execution is parryable body dash; player is at z=3 (< minDashDistance=10)
            attack.Enter(context);
            attack.Tick(config.dashDelay + 0.01f, context);
            attack.Tick(config.dashAnticipation + 0.01f, context);

            // Complete activeDuration (0.4s) -> boss dashes past player to z=10
            bool finished = attack.Tick(config.linearDashData.activeDuration, context);
            Assert.IsTrue(finished);
            Assert.AreEqual(10f, boss.transform.position.z, 0.05f);

            boss.TelegraphSpawner.CancelAll();
        }

        [Test]
        public void DualityComboAttack_BodyDash_PlayerFurtherThanMinDistance_DashesFullDistanceInSameDuration()
        {
            var (boss, _, _, arena, player) = CreateBossHarness();
            boss.transform.position = new Vector3(0f, 5f, 0f);
            player.transform.position = new Vector3(0f, 5f, 18f);

            var context = new CindakuAttackContext(
                boss.transform,
                boss.gameObject,
                arena,
                boss.TelegraphSpawner,
                default,
                () => { });

            DualityComboConfig config = DualityComboConfig.Default;
            var attack = new DualityComboAttack(config);

            // Run 1st and 2nd non-parryable executions
            for (int i = 0; i < 2; i++)
            {
                attack.Enter(context);
                attack.Tick(config.dashDelay + 0.01f, context);
                attack.Tick(config.dashAnticipation + config.linearDashData.activeDuration + 0.01f, context);
            }

            // 3rd execution is parryable body dash; player is at z=18 (> minDashDistance=10)
            attack.Enter(context);
            attack.Tick(config.dashDelay + 0.01f, context);
            attack.Tick(config.dashAnticipation + 0.01f, context);

            // Half activeDuration (0.2s) -> halfway to player (z=9)
            bool midFinished = attack.Tick(config.linearDashData.activeDuration * 0.5f, context);
            Assert.IsFalse(midFinished);
            Assert.AreEqual(9f, boss.transform.position.z, 0.25f);

            // Remaining half activeDuration (0.2s) -> reaches player at z=18 in same total duration
            bool endFinished = attack.Tick(config.linearDashData.activeDuration * 0.5f, context);
            Assert.IsTrue(endFinished);
            Assert.AreEqual(18f, boss.transform.position.z, 0.05f);

            boss.TelegraphSpawner.CancelAll();
        }

        [Test]
        public void CindakuBoss_Reaching5PercentNotch_AppliesBigKnockbackAwayFromBoss()
        {
            var (boss, health, fsm, _, player) = CreateBossHarness();
            boss.transform.position = new Vector3(0f, 5f, 0f);
            player.transform.position = new Vector3(0f, 5f, 1.5f);

            int knockbackEvents = 0;
            boss.OnFinalStandoffKnockback += () => knockbackEvents++;

            boss.StartEncounter();
            health.SkipToNotch(0.25f); // Next active notch is 5%

            fsm.TriggerParryStagger();
            health.TakeDamage(new DamageInfo { damage = health.MaxHealth * 0.99f });

            Assert.AreEqual(1, knockbackEvents);
            Assert.AreEqual(7.0f, player.transform.position.z, 0.1f);
        }

        [Test]
        public void AncestralThrustAttack_UsesDedicatedPrefabWhenAssigned_AndFallsBackToMelee()
        {
            var (boss, _, _, arena, _) = CreateBossHarness();

            var meleeGo = Track(new GameObject("MeleePrefab"));
            meleeGo.AddComponent<BoxCollider>();
            meleeGo.AddComponent<Rigidbody>();
            var meleePrefab = meleeGo.AddComponent<BossAttackHitbox>();

            var thrustGo = Track(new GameObject("ThrustPrefab"));
            thrustGo.AddComponent<BoxCollider>();
            thrustGo.AddComponent<Rigidbody>();
            var thrustPrefab = thrustGo.AddComponent<BossAttackHitbox>();

            // 1. Dedicated ancestralThrustPrefab assigned -> spawns thrustPrefab instance
            var prefabsWithDedicated = new CindakuHitboxPrefabs
            {
                meleeHitboxPrefab = meleePrefab,
                ancestralThrustPrefab = thrustPrefab
            };

            var config = AncestralThrustConfig.Default;
            config.anticipation = 0.05f;
            var contextWithDedicated = new CindakuAttackContext(
                boss.transform,
                boss.gameObject,
                arena,
                boss.TelegraphSpawner,
                prefabsWithDedicated,
                null);

            var attack = new AncestralThrustAttack(config);
            attack.Enter(contextWithDedicated);
            boss.TelegraphSpawner.Tick(config.anticipation + 0.01f);
            Assert.AreEqual(1, boss.TelegraphSpawner.ActiveHitboxCount);
            Assert.IsNotNull(GameObject.Find("ThrustPrefab(Clone)"));
            boss.TelegraphSpawner.CancelAll();

            // 2. ancestralThrustPrefab null -> falls back to meleeHitboxPrefab
            var prefabsFallback = new CindakuHitboxPrefabs
            {
                meleeHitboxPrefab = meleePrefab,
                ancestralThrustPrefab = null
            };
            var contextFallback = new CindakuAttackContext(
                boss.transform,
                boss.gameObject,
                arena,
                boss.TelegraphSpawner,
                prefabsFallback,
                null);

            attack.Enter(contextFallback);
            boss.TelegraphSpawner.Tick(config.anticipation + 0.01f);
            Assert.AreEqual(1, boss.TelegraphSpawner.ActiveHitboxCount);
            Assert.IsNotNull(GameObject.Find("MeleePrefab(Clone)"));
            boss.TelegraphSpawner.CancelAll();
        }

        [Test]
        public void CindakuAnimatorController_AttackNameMapping_CoversAllSevenAttacksAndFallback()
        {
            GameObject go = Track(new GameObject("AnimTestBoss"));
            CindakuAnimatorController anim = go.AddComponent<CindakuAnimatorController>();
            anim.Initialize(go.transform);

            anim.OnAttackStarted("SilekHarimau");
            Assert.AreEqual(CindakuAnimatorController.AttackSwipeHash, anim.LastTriggerHash);

            anim.OnAttackStarted("TalismanFan");
            Assert.AreEqual(CindakuAnimatorController.AttackSwipeHash, anim.LastTriggerHash);

            anim.OnAttackStarted("AncestralThrust");
            Assert.AreEqual(CindakuAnimatorController.AttackPunchHash, anim.LastTriggerHash);

            anim.OnAttackStarted("DualityCombo");
            Assert.AreEqual(CindakuAnimatorController.AttackPunchHash, anim.LastTriggerHash);

            anim.OnAttackStarted("MistStalk");
            Assert.AreEqual(CindakuAnimatorController.AttackJumpHash, anim.LastTriggerHash);

            anim.OnAttackStarted("FinalStandoff");
            Assert.AreEqual(CindakuAnimatorController.AttackJumpHash, anim.LastTriggerHash);

            anim.OnAttackStarted("PhantomPack");
            Assert.AreEqual(CindakuAnimatorController.RoarHash, anim.LastTriggerHash);

            anim.OnAttackStarted("UnknownAttack");
            Assert.AreEqual(CindakuAnimatorController.AttackPunchHash, anim.LastTriggerHash);
        }

        [Test]
        public void CindakuAnimatorController_StateTransitions_UpdateFlagsAndTriggers()
        {
            GameObject go = Track(new GameObject("AnimStateTestBoss"));
            CindakuAnimatorController anim = go.AddComponent<CindakuAnimatorController>();
            anim.Initialize(go.transform);

            anim.OnStateChanged(CindakuState.Staggered);
            Assert.IsTrue(anim.IsStaggered);
            Assert.IsFalse(anim.IsDead);

            anim.TriggerWakeUpRoar();
            Assert.AreEqual(CindakuAnimatorController.RoarHash, anim.LastTriggerHash);

            anim.OnStateChanged(CindakuState.PhaseTransition);
            Assert.IsFalse(anim.IsStaggered);
            Assert.AreEqual(CindakuAnimatorController.RoarHash, anim.LastTriggerHash);

            anim.OnStateChanged(CindakuState.Dead);
            Assert.IsFalse(anim.IsStaggered);
            Assert.IsTrue(anim.IsDead);
            Assert.AreEqual(CindakuAnimatorController.DieHash, anim.LastTriggerHash);

            // Attacks and wake-up roars should be ignored once dead.
            anim.OnAttackStarted("SilekHarimau");
            anim.TriggerWakeUpRoar();
            Assert.AreEqual(CindakuAnimatorController.DieHash, anim.LastTriggerHash);
        }

        [Test]
        public void CindakuAnimatorController_Tick_ComputesNormalizedMoveSpeedAndZeroesOnDeath()
        {
            GameObject go = Track(new GameObject("AnimMoveTestBoss"));
            CindakuAnimatorController anim = go.AddComponent<CindakuAnimatorController>();
            anim.Initialize(go.transform);

            // Stationary -> 0
            anim.Tick(0.2f, go.transform);
            Assert.AreEqual(0f, anim.CurrentMoveSpeed, 0.001f);

            // Fast horizontal move (>= runSpeedThreshold 4.5f) -> ramps to 1.0
            go.transform.position += new Vector3(1.0f, 0f, 0f);
            anim.Tick(0.1f, go.transform);
            Assert.AreEqual(1f, anim.CurrentMoveSpeed, 0.001f);

            // Stationary again -> ramps back down to 0
            anim.Tick(0.2f, go.transform);
            Assert.AreEqual(0f, anim.CurrentMoveSpeed, 0.001f);

            // Dead -> forces target speed to 0 even if root is moved
            anim.OnStateChanged(CindakuState.Dead);
            go.transform.position += new Vector3(2.0f, 0f, 0f);
            anim.Tick(0.1f, go.transform);
            Assert.AreEqual(0f, anim.CurrentMoveSpeed, 0.001f);
        }

        [Test]
        public void CindakuBoss_WithAnimatorController_DrivesLocomotionAttacksStaggerAndDeath()
        {
            var (boss, health, fsm, _, _) = CreateBossHarness();
            CindakuAnimatorController anim = boss.gameObject.AddComponent<CindakuAnimatorController>();
            boss.Initialize();

            Assert.AreSame(anim, boss.AnimatorController);

            boss.StartEncounter();
            boss.TickForTest(0.05f);
            Assert.AreEqual(CindakuState.NeutralAttack, fsm.CurrentState);
            Assert.AreEqual(CindakuAnimatorController.AttackSwipeHash, anim.LastTriggerHash);

            // Parry stagger updates IsStaggered
            fsm.TriggerParryStagger(5.0f);
            Assert.IsTrue(anim.IsStaggered);

            // Crossing 65% notch forces wake-up roar and transitions to PhaseTransition
            health.IsStaggered = true;
            health.TakeDamage(new DamageInfo { damage = health.MaxHealth * 0.5f });
            Assert.AreEqual(CindakuAnimatorController.RoarHash, anim.LastTriggerHash);

            // Defeat sets IsDead and Die trigger
            boss.DebugSkipToPhase(CindakuPhase.FinalStandoff);
            health.IsStaggered = true;
            health.TakeDamage(new DamageInfo { damage = health.MaxHealth });
            Assert.IsTrue(anim.IsDead);
            Assert.AreEqual(CindakuAnimatorController.DieHash, anim.LastTriggerHash);
        }

        [Test]
        public void CindakuVisualFeedback_InitializeAndParryBlink_DoesNotReenableDisabledGreyboxRenderer()
        {
            GameObject bossGo = Track(new GameObject("VisualFeedbackTestBoss"));
            MeshRenderer rootGreybox = bossGo.AddComponent<MeshRenderer>();
            rootGreybox.enabled = false;

            GameObject modelChild = Track(new GameObject("CindakuModel"));
            modelChild.transform.SetParent(bossGo.transform, false);
            MeshRenderer modelRenderer = modelChild.AddComponent<MeshRenderer>();
            modelRenderer.enabled = true;

            CindakuVisualFeedback visualFeedback = bossGo.AddComponent<CindakuVisualFeedback>();
            visualFeedback.Initialize();
            Assert.IsFalse(rootGreybox.enabled);
            Assert.IsTrue(modelRenderer.enabled);

            visualFeedback.ResetVisuals();
            Assert.IsFalse(rootGreybox.enabled);
            Assert.IsTrue(modelRenderer.enabled);

            visualFeedback.TriggerParryBlink();
            Assert.IsFalse(rootGreybox.enabled);
            Assert.IsFalse(modelRenderer.enabled);

            for (int i = 0; i < 10; i++)
            {
                visualFeedback.Tick(0.05f);
            }

            Assert.IsFalse(rootGreybox.enabled);
            Assert.IsTrue(modelRenderer.enabled);
        }
    }
}
