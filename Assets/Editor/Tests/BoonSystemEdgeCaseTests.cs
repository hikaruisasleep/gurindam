using System;
using System.Collections.Generic;
using System.Reflection;
using Gurindam.Boons;
using Gurindam.SaveSystem;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gurindam.Tests.EditMode
{
    public class BoonSystemEdgeCaseTests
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
            SetSaveManagerInstance(null);
            SetBoonManagerInstance(null);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = savedTimeScale;
            Cursor.visible = savedCursorVisible;
            Cursor.lockState = savedCursorLockMode;

            SetSaveManagerInstance(null);
            SetBoonManagerInstance(null);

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

        private static void SetBoonManagerInstance(BoonManager instance)
        {
            var prop = typeof(BoonManager).GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            prop.SetValue(null, instance);
        }

        private static void SetSaveManagerInstance(SaveManager instance)
        {
            var prop = typeof(SaveManager).GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            prop.SetValue(null, instance);
        }

        private BoonManager CreateBoonManager()
        {
            var go = Track(new GameObject("TestBoonManager"));
            var manager = go.AddComponent<BoonManager>();
            InvokePrivate(manager, "Awake");
            return manager;
        }

        private BoonDefinition CreateBoon(
            BoonPrincess princess,
            BoonId id,
            string displayName = "Test Boon",
            string description = "Test Description",
            float baseValue = 10f,
            float perStackValue = 5f,
            int requiredRouteTier = 0)
        {
            var boon = Track(ScriptableObject.CreateInstance<BoonDefinition>());
            var so = new SerializedObject(boon);
            so.FindProperty("princess").enumValueIndex = Array.IndexOf((BoonPrincess[])Enum.GetValues(typeof(BoonPrincess)), princess);
            so.FindProperty("boonId").enumValueIndex = Array.IndexOf((BoonId[])Enum.GetValues(typeof(BoonId)), id);
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("description").stringValue = description;
            so.FindProperty("baseValue").floatValue = baseValue;
            so.FindProperty("perStackValue").floatValue = perStackValue;
            so.FindProperty("requiredRouteTier").intValue = requiredRouteTier;
            so.ApplyModifiedPropertiesWithoutUndo();
            return boon;
        }

        [Test]
        public void BoonStatModifiers_NoManagerInstance_ReturnsSafeDefaults()
        {
            Assert.IsNull(BoonManager.Instance);

            Assert.AreEqual(0f, BoonStatModifiers.GetMaxHealthBonus(), 0.001f);
            Assert.AreEqual(0f, BoonStatModifiers.GetHealOnKillAmount(), 0.001f);
            Assert.AreEqual(1f, BoonStatModifiers.GetDamageTakenMultiplier(), 0.001f);

            Assert.AreEqual(1f, BoonStatModifiers.GetMeleeDamageMultiplier(), 0.001f);
            Assert.AreEqual(1f, BoonStatModifiers.GetAttackSpeedMultiplier(), 0.001f);
            Assert.IsFalse(BoonStatModifiers.HasComboFinisherAoE());
            Assert.AreEqual(2.5f, BoonStatModifiers.GetComboFinisherAoERadius(), 0.001f);
            Assert.AreEqual(0.5f, BoonStatModifiers.GetComboFinisherAoEDamageMultiplier(), 0.001f);
            Assert.AreEqual(0f, BoonStatModifiers.GetComboScalingPerHit(), 0.001f);

            Assert.AreEqual(1f, BoonStatModifiers.GetRangedDamageMultiplier(), 0.001f);
            Assert.AreEqual(1f, BoonStatModifiers.GetProjectileSpeedMultiplier(), 0.001f);
            Assert.AreEqual(0, BoonStatModifiers.GetRangedPierceCount());
            Assert.AreEqual(0f, BoonStatModifiers.GetMultiHitCooldownRefundSeconds(), 0.001f);
            Assert.AreEqual(1f, BoonStatModifiers.GetRangedChargeDurationMultiplier(), 0.001f);

            Assert.AreEqual(0, BoonStatModifiers.GetExtraDashCharges());
            Assert.AreEqual(1f, BoonStatModifiers.GetDashCooldownMultiplier(), 0.001f);
            Assert.AreEqual(1f, BoonStatModifiers.GetMoveSpeedMultiplier(), 0.001f);
            Assert.IsFalse(BoonStatModifiers.HasDashTrample());
            Assert.AreEqual(0f, BoonStatModifiers.GetDashTrampleDamage(), 0.001f);

            Assert.AreEqual(0f, BoonStatModifiers.GetCritChanceBonus(), 0.001f);
            Assert.AreEqual(1.5f, BoonStatModifiers.GetCritDamageMultiplier(), 0.001f);
            Assert.AreEqual(0f, BoonStatModifiers.GetStaggeredCritChanceBonus(), 0.001f);
            Assert.AreEqual(0f, BoonStatModifiers.GetStaggeredCritDamageBonus(), 0.001f);

            Assert.IsFalse(BoonStatModifiers.HasOneHitShield());
            Assert.AreEqual(30f, BoonStatModifiers.GetShieldRefreshSeconds(), 0.001f);
            Assert.AreEqual(0f, BoonStatModifiers.GetMeleeStunDuration(), 0.001f);
            Assert.AreEqual(0f, BoonStatModifiers.GetRangedSlowDuration(), 0.001f);
            Assert.AreEqual(1f, BoonStatModifiers.GetRangedSlowMultiplier(), 0.001f);

            Assert.AreEqual(1f, BoonStatModifiers.GetBackstabDamageMultiplier(), 0.001f);
            Assert.AreEqual(0f, BoonStatModifiers.GetKillDamageBoostBonus(), 0.001f);
            Assert.AreEqual(4f, BoonStatModifiers.GetKillDamageBoostDuration(), 0.001f);
            Assert.AreEqual(0f, BoonStatModifiers.GetPostDashDamageBoostBonus(), 0.001f);
            Assert.AreEqual(2f, BoonStatModifiers.GetPostDashDamageBoostDuration(), 0.001f);
        }

        [Test]
        public void BoonStatModifiers_GetRarityMultiplier_HandlesAllRaritiesAndInvalidFallback()
        {
            Assert.AreEqual(1.0f, BoonStatModifiers.GetRarityMultiplier(BoonRarity.Common), 0.001f);
            Assert.AreEqual(1.25f, BoonStatModifiers.GetRarityMultiplier(BoonRarity.Rare), 0.001f);
            Assert.AreEqual(1.5f, BoonStatModifiers.GetRarityMultiplier(BoonRarity.Epic), 0.001f);
            Assert.AreEqual(2.0f, BoonStatModifiers.GetRarityMultiplier(BoonRarity.Heroic), 0.001f);
            Assert.AreEqual(1.0f, BoonStatModifiers.GetRarityMultiplier((BoonRarity)99), 0.001f);
        }

        [Test]
        public void BoonStatModifiers_ExtremeStacks_RespectFloorAndCeilingClamps()
        {
            BoonManager manager = CreateBoonManager();

            var dmgRed = CreateBoon(BoonPrincess.MayangSari, BoonId.Mayang_DamageReduction);
            var kenangaCharge = CreateBoon(BoonPrincess.KenangaWangi, BoonId.Kenanga_RangedChargeSpeed);
            var tanjungCharge = CreateBoon(BoonPrincess.TanjungEmbun, BoonId.Tanjung_RangedChargeSpeed);
            var dashCd = CreateBoon(BoonPrincess.CempakaIndah, BoonId.Cempaka_DashCooldown);
            var critChance = CreateBoon(BoonPrincess.KemuningEmas, BoonId.Kemuning_CritChance);
            var shieldRefresh = CreateBoon(BoonPrincess.TanjungEmbun, BoonId.Tanjung_ShieldRefreshReduction);
            var rangedSlow = CreateBoon(BoonPrincess.TanjungEmbun, BoonId.Tanjung_RangedSlow);

            // Grant 1 stack of each charge speed boon first to verify additive cross-princess stacking
            manager.GrantBoon(kenangaCharge);
            manager.GrantBoon(tanjungCharge);
            Assert.AreEqual(0.76f, BoonStatModifiers.GetRangedChargeDurationMultiplier(), 0.001f);

            for (int i = 0; i < 20; i++)
            {
                manager.GrantBoon(dmgRed);
                manager.GrantBoon(kenangaCharge);
                manager.GrantBoon(dashCd);
                manager.GrantBoon(critChance);
                manager.GrantBoon(shieldRefresh);
                manager.GrantBoon(rangedSlow);
            }

            Assert.AreEqual(0.25f, BoonStatModifiers.GetDamageTakenMultiplier(), 0.001f);
            Assert.AreEqual(0.35f, BoonStatModifiers.GetRangedChargeDurationMultiplier(), 0.001f);
            Assert.AreEqual(0.35f, BoonStatModifiers.GetDashCooldownMultiplier(), 0.001f);
            Assert.AreEqual(0.75f, BoonStatModifiers.GetCritChanceBonus(), 0.001f);
            Assert.AreEqual(8f, BoonStatModifiers.GetShieldRefreshSeconds(), 0.001f);
            Assert.AreEqual(0.35f, BoonStatModifiers.GetRangedSlowMultiplier(), 0.001f);
        }

        [Test]
        public void BoonStatModifiers_AllPrincessFormulas_ScaleCorrectly()
        {
            BoonManager manager = CreateBoonManager();

            void Grant(BoonPrincess p, BoonId id, int times)
            {
                var def = CreateBoon(p, id);
                for (int i = 0; i < times; i++) manager.GrantBoon(def);
            }

            Grant(BoonPrincess.MayangSari, BoonId.Mayang_MaxHealth, 2);
            Grant(BoonPrincess.MayangSari, BoonId.Mayang_HealOnKill, 3);
            Assert.AreEqual(50f, BoonStatModifiers.GetMaxHealthBonus(), 0.001f);
            Assert.AreEqual(30f, BoonStatModifiers.GetHealOnKillAmount(), 0.001f);

            Grant(BoonPrincess.MelurSari, BoonId.Melur_MeleeDamage, 2);
            Grant(BoonPrincess.MelurSari, BoonId.Melur_AttackSpeed, 2);
            Grant(BoonPrincess.MelurSari, BoonId.Melur_ComboFinisherAoE, 2);
            Grant(BoonPrincess.MelurSari, BoonId.Melur_ComboScaling, 3);
            Assert.AreEqual(1.30f, BoonStatModifiers.GetMeleeDamageMultiplier(), 0.001f);
            Assert.AreEqual(1.24f, BoonStatModifiers.GetAttackSpeedMultiplier(), 0.001f);
            Assert.IsTrue(BoonStatModifiers.HasComboFinisherAoE());
            Assert.AreEqual(4.0f, BoonStatModifiers.GetComboFinisherAoERadius(), 0.001f);
            Assert.AreEqual(1.0f, BoonStatModifiers.GetComboFinisherAoEDamageMultiplier(), 0.001f);
            Assert.AreEqual(0.12f, BoonStatModifiers.GetComboScalingPerHit(), 0.001f);

            Grant(BoonPrincess.KenangaWangi, BoonId.Kenanga_RangedDamage, 2);
            Grant(BoonPrincess.KenangaWangi, BoonId.Kenanga_ProjectileSpeed, 2);
            Grant(BoonPrincess.KenangaWangi, BoonId.Kenanga_RangedPierce, 3);
            Grant(BoonPrincess.KenangaWangi, BoonId.Kenanga_MultiHitCooldownRefund, 2);
            Assert.AreEqual(1.30f, BoonStatModifiers.GetRangedDamageMultiplier(), 0.001f);
            Assert.AreEqual(1.40f, BoonStatModifiers.GetProjectileSpeedMultiplier(), 0.001f);
            Assert.AreEqual(3, BoonStatModifiers.GetRangedPierceCount());
            Assert.AreEqual(0.8f, BoonStatModifiers.GetMultiHitCooldownRefundSeconds(), 0.001f);

            Grant(BoonPrincess.CempakaIndah, BoonId.Cempaka_ExtraDashCharge, 2);
            Grant(BoonPrincess.CempakaIndah, BoonId.Cempaka_MoveSpeed, 3);
            Grant(BoonPrincess.CempakaIndah, BoonId.Cempaka_DashTrample, 2);
            Assert.AreEqual(2, BoonStatModifiers.GetExtraDashCharges());
            Assert.AreEqual(1.30f, BoonStatModifiers.GetMoveSpeedMultiplier(), 0.001f);
            Assert.IsTrue(BoonStatModifiers.HasDashTrample());
            Assert.AreEqual(24f, BoonStatModifiers.GetDashTrampleDamage(), 0.001f);

            Grant(BoonPrincess.KemuningEmas, BoonId.Kemuning_CritDamage, 2);
            Grant(BoonPrincess.KemuningEmas, BoonId.Kemuning_StaggeredCritBonus, 2);
            Assert.AreEqual(2.0f, BoonStatModifiers.GetCritDamageMultiplier(), 0.001f);
            Assert.AreEqual(0.50f, BoonStatModifiers.GetStaggeredCritChanceBonus(), 0.001f);
            Assert.AreEqual(0.60f, BoonStatModifiers.GetStaggeredCritDamageBonus(), 0.001f);

            Grant(BoonPrincess.TanjungEmbun, BoonId.Tanjung_OneHitShield, 1);
            Grant(BoonPrincess.TanjungEmbun, BoonId.Tanjung_MeleeStun, 1);
            Grant(BoonPrincess.TanjungEmbun, BoonId.Tanjung_RangedSlow, 1);
            Assert.IsTrue(BoonStatModifiers.HasOneHitShield());
            Assert.AreEqual(0.4f, BoonStatModifiers.GetMeleeStunDuration(), 0.001f);
            Assert.AreEqual(2.0f, BoonStatModifiers.GetRangedSlowDuration(), 0.001f);

            Grant(BoonPrincess.TanjungEmbun, BoonId.Tanjung_MeleeStun, 2); // total 3
            Grant(BoonPrincess.TanjungEmbun, BoonId.Tanjung_RangedSlow, 2); // total 3
            Assert.AreEqual(0.8f, BoonStatModifiers.GetMeleeStunDuration(), 0.001f);
            Assert.AreEqual(3.0f, BoonStatModifiers.GetRangedSlowDuration(), 0.001f);

            Grant(BoonPrincess.BungaPurnama, BoonId.Bunga_BackstabDamage, 2);
            Grant(BoonPrincess.BungaPurnama, BoonId.Bunga_KillDamageBoost, 2);
            Grant(BoonPrincess.BungaPurnama, BoonId.Bunga_PostDashDamageBoost, 2);
            Assert.AreEqual(1.50f, BoonStatModifiers.GetBackstabDamageMultiplier(), 0.001f);
            Assert.AreEqual(0.30f, BoonStatModifiers.GetKillDamageBoostBonus(), 0.001f);
            Assert.AreEqual(0.40f, BoonStatModifiers.GetPostDashDamageBoostBonus(), 0.001f);
        }

        [Test]
        public void BoonCombatEvents_RaiseEnemyKilled_HandlesNoSubscribersValidArgsAndNullArgs()
        {
            Assert.DoesNotThrow(() => BoonCombatEvents.RaiseEnemyKilled(null, null));

            GameObject receivedVictim = null;
            GameObject receivedKiller = null;
            int callCount = 0;

            void Handler(GameObject v, GameObject k)
            {
                receivedVictim = v;
                receivedKiller = k;
                callCount++;
            }

            BoonCombatEvents.OnEnemyKilled += Handler;
            try
            {
                var victim = Track(new GameObject("Victim"));
                var killer = Track(new GameObject("Killer"));

                BoonCombatEvents.RaiseEnemyKilled(victim, killer);
                Assert.AreEqual(1, callCount);
                Assert.AreSame(victim, receivedVictim);
                Assert.AreSame(killer, receivedKiller);

                BoonCombatEvents.RaiseEnemyKilled(null, null);
                Assert.AreEqual(2, callCount);
                Assert.IsNull(receivedVictim);
                Assert.IsNull(receivedKiller);
            }
            finally
            {
                BoonCombatEvents.OnEnemyKilled -= Handler;
            }
        }

        [Test]
        public void PlayerBoonRuntime_ComboTracking_CapsBonusAtOne_AndExpiresAfterDelay()
        {
            BoonManager manager = CreateBoonManager();
            manager.GrantBoon(CreateBoon(BoonPrincess.MelurSari, BoonId.Melur_ComboScaling)); // +0.04 per hit

            var playerGo = Track(new GameObject("Player"));
            var runtime = playerGo.AddComponent<PlayerBoonRuntime>();
            runtime.Initialize(null);

            for (int i = 0; i < 50; i++)
            {
                runtime.RegisterHitLanded();
            }

            Assert.AreEqual(50, runtime.ActiveComboHits);
            // 50 * 0.04 = 2.0, clamped to 1.0 -> total multiplier 2.0
            Assert.AreEqual(2.0f, runtime.GetTransientDamageMultiplier(), 0.001f);

            runtime.Tick(3.4f);
            Assert.AreEqual(50, runtime.ActiveComboHits);

            runtime.Tick(0.2f);
            Assert.AreEqual(0, runtime.ActiveComboHits);
            Assert.AreEqual(1.0f, runtime.GetTransientDamageMultiplier(), 0.001f);
        }

        [Test]
        public void PlayerBoonRuntime_DamageResetsOnlyCombo_DeathAndBoonsClearedResetAll()
        {
            BoonManager manager = CreateBoonManager();
            manager.GrantBoon(CreateBoon(BoonPrincess.MelurSari, BoonId.Melur_ComboScaling));
            manager.GrantBoon(CreateBoon(BoonPrincess.BungaPurnama, BoonId.Bunga_KillDamageBoost));
            manager.GrantBoon(CreateBoon(BoonPrincess.BungaPurnama, BoonId.Bunga_PostDashDamageBoost));

            var playerGo = Track(new GameObject("Player"));
            var health = playerGo.AddComponent<PlayerHealth>();
            health.maxHealth = 100f;
            health.Initialize(() => false, null);

            var runtime = playerGo.AddComponent<PlayerBoonRuntime>();
            runtime.Initialize(health);

            runtime.RegisterHitLanded();
            runtime.RegisterDashExecuted();
            BoonCombatEvents.RaiseEnemyKilled(null, playerGo);

            // 1 + 0.04 (combo) + 0.15 (kill) + 0.20 (dash) = 1.39
            Assert.AreEqual(1.39f, runtime.GetTransientDamageMultiplier(), 0.001f);

            // Taking non-lethal damage resets combo only
            health.TakeDamage(new DamageInfo { damage = 10f, attacker = playerGo });
            Assert.AreEqual(0, runtime.ActiveComboHits);
            Assert.AreEqual(1.35f, runtime.GetTransientDamageMultiplier(), 0.001f);

            // Clearing boons resets all transient timers
            manager.ClearRunBoons();
            Assert.AreEqual(1.0f, runtime.GetTransientDamageMultiplier(), 0.001f);

            // Re-grant and test lethal death resets all
            manager.GrantBoon(CreateBoon(BoonPrincess.MelurSari, BoonId.Melur_ComboScaling));
            manager.GrantBoon(CreateBoon(BoonPrincess.BungaPurnama, BoonId.Bunga_KillDamageBoost));
            manager.GrantBoon(CreateBoon(BoonPrincess.BungaPurnama, BoonId.Bunga_PostDashDamageBoost));

            runtime.RegisterHitLanded();
            runtime.RegisterDashExecuted();
            BoonCombatEvents.RaiseEnemyKilled(null, playerGo);
            health.TickIframes(10f, 10f);
            health.TakeDamage(new DamageInfo { damage = 999f, attacker = playerGo });
            Assert.AreEqual(0, runtime.ActiveComboHits);
            Assert.AreEqual(1.0f, runtime.GetTransientDamageMultiplier(), 0.001f);
        }

        [Test]
        public void PlayerBoonRuntime_EnemyKillHealsAndTriggersKillBoost_AndDashTriggersPostDashBoost()
        {
            BoonManager manager = CreateBoonManager();

            var playerGo = Track(new GameObject("Player"));
            var health = playerGo.AddComponent<PlayerHealth>();
            health.maxHealth = 100f;
            health.Initialize(() => false, null);
            health.TakeDamage(new DamageInfo { damage = 40f, attacker = playerGo });
            Assert.AreEqual(60f, health.CurrentHealth, 0.001f);

            var runtime = playerGo.AddComponent<PlayerBoonRuntime>();
            // Re-initialize twice to ensure events are not double-subscribed
            runtime.Initialize(health);
            runtime.Initialize(health);

            // Without Bunga_PostDashDamageBoost, dash does nothing
            runtime.RegisterDashExecuted();
            Assert.AreEqual(1.0f, runtime.GetTransientDamageMultiplier(), 0.001f);

            manager.GrantBoon(CreateBoon(BoonPrincess.MayangSari, BoonId.Mayang_HealOnKill)); // +10 HP
            manager.GrantBoon(CreateBoon(BoonPrincess.BungaPurnama, BoonId.Bunga_KillDamageBoost)); // +0.15 for 4s
            manager.GrantBoon(CreateBoon(BoonPrincess.BungaPurnama, BoonId.Bunga_PostDashDamageBoost)); // +0.20 for 2s

            BoonCombatEvents.RaiseEnemyKilled(null, playerGo);
            Assert.AreEqual(70f, health.CurrentHealth, 0.001f); // healed by 10, not 20
            Assert.AreEqual(1.15f, runtime.GetTransientDamageMultiplier(), 0.001f);

            runtime.RegisterDashExecuted();
            Assert.AreEqual(1.35f, runtime.GetTransientDamageMultiplier(), 0.001f);

            // After 2.1s, post-dash boost expires while kill boost remains
            runtime.Tick(2.1f);
            Assert.AreEqual(1.15f, runtime.GetTransientDamageMultiplier(), 0.001f);

            // After another 2.0s (4.1s total), kill boost expires
            runtime.Tick(2.0f);
            Assert.AreEqual(1.0f, runtime.GetTransientDamageMultiplier(), 0.001f);
        }

        [Test]
        public void PlayerHealth_Heal_EdgeCases_IgnoresNonPositive_IgnoresWhenDead_AndClampsToMax()
        {
            var playerGo = Track(new GameObject("Player"));
            var health = playerGo.AddComponent<PlayerHealth>();
            health.maxHealth = 100f;
            health.Initialize(() => false, null);

            health.TakeDamage(new DamageInfo { damage = 30f, attacker = playerGo });
            Assert.AreEqual(70f, health.CurrentHealth, 0.001f);

            health.Heal(0f);
            health.Heal(-25f);
            Assert.AreEqual(70f, health.CurrentHealth, 0.001f);

            health.Heal(500f);
            Assert.AreEqual(100f, health.CurrentHealth, 0.001f);

            health.TickIframes(10f, 10f);
            health.TakeDamage(new DamageInfo { damage = 500f, attacker = playerGo });
            Assert.AreEqual(0f, health.CurrentHealth, 0.001f);

            health.Heal(50f);
            Assert.AreEqual(0f, health.CurrentHealth, 0.001f);
        }

        [Test]
        public void PlayerHealth_Boons_MaxHealthBonus_DamageReduction_AndOneHitShieldLifecycle()
        {
            BoonManager manager = CreateBoonManager();

            var playerGo = Track(new GameObject("Player"));
            var health = playerGo.AddComponent<PlayerHealth>();
            health.maxHealth = 100f;
            health.iframeDuration = 0.5f;
            health.Initialize(() => false, null);

            // Mid-run max health boon increases both max and current HP
            manager.GrantBoon(CreateBoon(BoonPrincess.MayangSari, BoonId.Mayang_MaxHealth));
            Assert.AreEqual(125f, health.maxHealth, 0.001f);
            Assert.AreEqual(125f, health.CurrentHealth, 0.001f);

            // Damage reduction: 1 stack = 0.9x -> 20 dmg becomes 18
            manager.GrantBoon(CreateBoon(BoonPrincess.MayangSari, BoonId.Mayang_DamageReduction));
            health.TakeDamage(new DamageInfo { damage = 20f, attacker = playerGo });
            Assert.AreEqual(107f, health.CurrentHealth, 0.001f);

            // Expire i-frames and grant OneHitShield
            health.TickIframes(1.0f, 1.0f);
            manager.GrantBoon(CreateBoon(BoonPrincess.TanjungEmbun, BoonId.Tanjung_OneHitShield));

            // First hit is nullified and activates i-frames
            health.TakeDamage(new DamageInfo { damage = 50f, attacker = playerGo });
            Assert.AreEqual(107f, health.CurrentHealth, 0.001f);
            Assert.IsTrue(health.IsIframeActive);

            // Expire i-frames while shield is still recharging (30s)
            health.TickIframes(1.0f, 2.0f);
            health.TickIframes(10.0f, 12.0f); // 11s elapsed, 19s left

            // Hit while recharging deals damage and resets recharge timer to 30s
            health.TakeDamage(new DamageInfo { damage = 10f, attacker = playerGo });
            Assert.AreEqual(98f, health.CurrentHealth, 0.001f); // 10 * 0.9 = 9

            // Advance 20s (< 30s because timer was reset) -> shield still not ready
            health.TickIframes(1.0f, 13.0f);
            health.TickIframes(19.0f, 32.0f);
            health.TakeDamage(new DamageInfo { damage = 10f, attacker = playerGo });
            Assert.AreEqual(89f, health.CurrentHealth, 0.001f);

            // Advance full 30s -> shield refreshes and nullifies next hit
            health.TickIframes(1.0f, 33.0f);
            health.TickIframes(30.0f, 63.0f);
            health.TakeDamage(new DamageInfo { damage = 40f, attacker = playerGo });
            Assert.AreEqual(89f, health.CurrentHealth, 0.001f);

            // Clear boons restores baseMaxHealth (100f) and clamps currentHealth
            manager.ClearRunBoons();
            Assert.AreEqual(100f, health.maxHealth, 0.001f);
            Assert.AreEqual(89f, health.CurrentHealth, 0.001f);
        }

        [Test]
        public void BoonOrb_Interaction_RespectsPlayerTag_InteractMode_AndConsumedGuard()
        {
            var orbGo = Track(new GameObject("TestBoonOrb"));
            var col = orbGo.AddComponent<BoxCollider>();
            col.isTrigger = true;
            var orb = orbGo.AddComponent<BoonOrb>();

            var nonPlayerGo = Track(new GameObject("Enemy"));
            var nonPlayerCol = nonPlayerGo.AddComponent<BoxCollider>();

            var playerGo = Track(new GameObject("Player"));
            playerGo.tag = "Player";
            var playerCol = playerGo.AddComponent<BoxCollider>();

            int callbackCount = 0;
            BoonOrb callbackOrb = null;

            // requireInteractKey = true -> OnTriggerEnter does not fire immediately
            orb.Initialize(BoonPrincess.MelurSari, o => { callbackCount++; callbackOrb = o; });
            InvokePrivate(orb, "OnTriggerEnter", playerCol);
            Assert.AreEqual(0, callbackCount);

            // requireInteractKey = false -> non-Player ignored, Player triggers once
            var so = new SerializedObject(orb);
            so.FindProperty("requireInteractKey").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            orb.Initialize(BoonPrincess.MelurSari, o => { callbackCount++; callbackOrb = o; });
            InvokePrivate(orb, "OnTriggerEnter", nonPlayerCol);
            Assert.AreEqual(0, callbackCount);

            InvokePrivate(orb, "OnTriggerEnter", playerCol);
            Assert.AreEqual(1, callbackCount);
            Assert.AreSame(orb, callbackOrb);
            Assert.AreEqual(BoonPrincess.MelurSari, orb.Princess);

            // Second trigger while consumed is ignored
            InvokePrivate(orb, "OnTriggerEnter", playerCol);
            Assert.AreEqual(1, callbackCount);
        }

        [Test]
        public void BoonOrb_GetBoonTitle_MapsAllSevenPuteriTitles()
        {
            Assert.AreEqual("Boon of the Unyielding Pillar", BoonOrb.GetBoonTitle(BoonPrincess.MayangSari));
            Assert.AreEqual("Boon of the Relentless Tempest", BoonOrb.GetBoonTitle(BoonPrincess.MelurSari));
            Assert.AreEqual("Boon of the Piercing Horizon", BoonOrb.GetBoonTitle(BoonPrincess.KenangaWangi));
            Assert.AreEqual("Boon of the Untraceable Gale", BoonOrb.GetBoonTitle(BoonPrincess.CempakaIndah));
            Assert.AreEqual("Boon of the Fatal Thread", BoonOrb.GetBoonTitle(BoonPrincess.KemuningEmas));
            Assert.AreEqual("Boon of the Still Water", BoonOrb.GetBoonTitle(BoonPrincess.TanjungEmbun));
            Assert.AreEqual("Boon of the Silent Dusk", BoonOrb.GetBoonTitle(BoonPrincess.BungaPurnama));

            Assert.AreEqual("[F]", BoonOrb.FormatKeyPrompt("F"));
            Assert.AreEqual("[F]", BoonOrb.FormatKeyPrompt(null));
        }

        [Test]
        public void BoonOrb_InteractionPrompt_ShowsOnPlayerEnter_HidesOnExit_AndDisplaysTitleAndDefaultKeyF()
        {
            var orbGo = Track(new GameObject("TestBoonOrbPrompt"));
            var col = orbGo.AddComponent<BoxCollider>();
            col.isTrigger = true;
            var orb = orbGo.AddComponent<BoonOrb>();

            var nonPlayerGo = Track(new GameObject("Enemy"));
            var nonPlayerCol = nonPlayerGo.AddComponent<BoxCollider>();

            var playerGo = Track(new GameObject("Player"));
            playerGo.tag = "Player";
            var playerCol = playerGo.AddComponent<BoxCollider>();

            orb.Initialize(BoonPrincess.CempakaIndah, null);

            Assert.IsFalse(orb.IsPromptVisible);
            Assert.IsNotNull(orb.PromptTitleText);
            Assert.IsNotNull(orb.PromptKeyText);
            Assert.AreEqual("Boon of the Untraceable Gale", orb.PromptTitleText.text);
            Assert.AreEqual("F", orb.CurrentInteractKeyLabel);
            Assert.AreEqual("[F]", orb.PromptKeyText.text);

            InvokePrivate(orb, "OnTriggerEnter", nonPlayerCol);
            Assert.IsFalse(orb.IsPromptVisible);

            InvokePrivate(orb, "OnTriggerEnter", playerCol);
            Assert.IsTrue(orb.IsPromptVisible);

            InvokePrivate(orb, "OnTriggerExit", playerCol);
            Assert.IsFalse(orb.IsPromptVisible);
        }

        [Test]
        public void BoonSelectionUI_EmptyPool_ClosesSafelyAndRestoresTimeScale()
        {
            var uiGo = Track(new GameObject("BoonSelectionUI"));
            var rootGo = Track(new GameObject("Root"));
            rootGo.transform.SetParent(uiGo.transform);

            var ui = uiGo.AddComponent<BoonSelectionUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("root").objectReferenceValue = rootGo;
            so.ApplyModifiedPropertiesWithoutUndo();

            Time.timeScale = 0f;
            bool completed = false;
            ui.OpenForPrincess(BoonPrincess.MayangSari, () => completed = true);

            Assert.IsFalse(rootGo.activeSelf);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsTrue(completed);
        }

        [Test]
        public void BoonSelectionUI_FiltersByRouteTier_FallsBackWhenAllLocked_AndSelectGrantsBoon()
        {
            BoonManager manager = CreateBoonManager();

            var tier0Boon = CreateBoon(BoonPrincess.MayangSari, BoonId.Mayang_MaxHealth, "Tier 0", "Base", requiredRouteTier: 0);
            var tier3Boon = CreateBoon(BoonPrincess.MayangSari, BoonId.Mayang_DamageReduction, "Tier 3", "Advanced", requiredRouteTier: 3);

            var uiGo = Track(new GameObject("BoonSelectionUI"));
            var rootGo = Track(new GameObject("Root"));
            rootGo.transform.SetParent(uiGo.transform);

            var headerGo = Track(new GameObject("Header"));
            headerGo.transform.SetParent(rootGo.transform);
            var headerText = headerGo.AddComponent<TextMeshProUGUI>();

            var card0BtnGo = Track(new GameObject("Card0Btn"));
            card0BtnGo.transform.SetParent(rootGo.transform);
            var card0Btn = card0BtnGo.AddComponent<Button>();
            var card0Name = card0BtnGo.AddComponent<TextMeshProUGUI>();

            var card1BtnGo = Track(new GameObject("Card1Btn"));
            card1BtnGo.transform.SetParent(rootGo.transform);
            var card1Btn = card1BtnGo.AddComponent<Button>();

            var ui = uiGo.AddComponent<BoonSelectionUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("root").objectReferenceValue = rootGo;
            so.FindProperty("headerText").objectReferenceValue = headerText;

            var cardsProp = so.FindProperty("cards");
            cardsProp.arraySize = 2;
            cardsProp.GetArrayElementAtIndex(0).FindPropertyRelative("button").objectReferenceValue = card0Btn;
            cardsProp.GetArrayElementAtIndex(0).FindPropertyRelative("nameText").objectReferenceValue = card0Name;
            cardsProp.GetArrayElementAtIndex(1).FindPropertyRelative("button").objectReferenceValue = card1Btn;

            var allBoonsProp = so.FindProperty("allBoons");
            allBoonsProp.arraySize = 2;
            allBoonsProp.GetArrayElementAtIndex(0).objectReferenceValue = tier0Boon;
            allBoonsProp.GetArrayElementAtIndex(1).objectReferenceValue = tier3Boon;
            so.ApplyModifiedPropertiesWithoutUndo();

            bool completed = false;
            ui.OpenForPrincess(BoonPrincess.MayangSari, () => completed = true);

            Assert.IsTrue(rootGo.activeSelf);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            Assert.AreEqual("MayangSari", headerText.text);
            // Only tier0Boon is unlocked at tier 0, so card 0 is active and card 1 is hidden
            Assert.IsTrue(card0BtnGo.activeSelf);
            Assert.IsFalse(card1BtnGo.activeSelf);
            Assert.AreEqual("Tier 0", card0Name.text);

            // Clicking card 0 grants tier0Boon, closes UI, restores timeScale, invokes callback
            card0Btn.onClick.Invoke();
            Assert.AreEqual(1, manager.GetStacks(BoonId.Mayang_MaxHealth));
            Assert.IsFalse(rootGo.activeSelf);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsTrue(completed);

            // Fallback when all boons in pool require higher tier
            allBoonsProp.arraySize = 1;
            allBoonsProp.GetArrayElementAtIndex(0).objectReferenceValue = tier3Boon;
            so.ApplyModifiedPropertiesWithoutUndo();

            ui.OpenForPrincess(BoonPrincess.MayangSari);
            Assert.IsTrue(rootGo.activeSelf);
            Assert.AreEqual("Tier 3", card0Name.text);
            ui.Close();
        }

        [Test]
        public void BoonManager_EdgeCases_NullGrant_NegativeRouteTier_DefinitionLookup_AndSaveIntegration()
        {
            BoonManager manager = CreateBoonManager();

            Assert.DoesNotThrow(() => manager.GrantBoon(null));
            Assert.AreEqual(0, BoonManager.ComputeRouteTier(-5));
            Assert.IsFalse(manager.HasBoon(BoonId.Mayang_MaxHealth));
            Assert.IsNull(manager.GetDefinition(BoonId.Mayang_MaxHealth));

            var boon = CreateBoon(BoonPrincess.KemuningEmas, BoonId.Kemuning_CritChance);
            manager.GrantBoon(boon);
            Assert.IsTrue(manager.HasBoon(BoonId.Kemuning_CritChance));
            Assert.AreSame(boon, manager.GetDefinition(BoonId.Kemuning_CritChance));
            Assert.AreEqual(1, manager.GetPrincessTotalRouteCount(BoonPrincess.KemuningEmas));

            // With SaveManager active, route count persists into SaveProfileData
            var saveGo = Track(new GameObject("TestSaveManager"));
            var saveMgr = saveGo.AddComponent<SaveManager>();
            SetSaveManagerInstance(saveMgr);

            string profileId = "boon_save_" + Guid.NewGuid().ToString("N");
            createdProfileIds.Add(profileId);
            saveMgr.CreateProfile(profileId, "Tester");

            manager.GrantBoon(boon);
            Assert.AreEqual(1, saveMgr.ActiveProfile.GetPrincessRouteCount(BoonPrincess.KemuningEmas.ToString()));
            Assert.AreEqual(1, manager.GetPrincessTotalRouteCount(BoonPrincess.KemuningEmas));
        }

        [Test]
        public void AllBoonDefinitionAssets_HaveMatchingBoonId()
        {
            string[] guids = AssetDatabase.FindAssets("t:BoonDefinition", new[] { "Assets/ScriptableObjects/Boons" });
            Assert.GreaterOrEqual(guids.Length, 27, "Expected all 27 BoonDefinition assets under Assets/ScriptableObjects/Boons.");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                BoonDefinition boon = AssetDatabase.LoadAssetAtPath<BoonDefinition>(path);
                Assert.IsNotNull(boon, $"Failed to load BoonDefinition at {path}");

                string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                Assert.IsTrue(fileName.StartsWith("Boon_", StringComparison.Ordinal), $"Unexpected boon asset filename: {fileName}");
                string expectedEnumName = fileName.Substring("Boon_".Length);
                Assert.IsTrue(Enum.TryParse(expectedEnumName, out BoonId expectedId), $"Could not parse BoonId from {fileName}");
                Assert.AreEqual(expectedId, boon.BoonId, $"Boon asset {fileName} has mismatched BoonId {boon.BoonId}");
            }
        }
    }
}
