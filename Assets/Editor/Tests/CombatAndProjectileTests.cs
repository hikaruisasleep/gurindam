using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Gurindam.Boons;
using Gurindam.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gurindam.Tests.EditMode
{
    public class CombatAndProjectileTests
    {
        private const int TestLayer = 30;
        private static readonly Regex EditModeDestroyError = new Regex("Destroy may not be called from edit mode");

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        private class TestDamageable : MonoBehaviour, IDamageable
        {
            public int HitCount { get; private set; }
            public float TotalDamage { get; private set; }
            public DamageInfo LastDamageInfo { get; private set; }

            public void TakeDamage(DamageInfo damageInfo)
            {
                HitCount++;
                TotalDamage += damageInfo.damage;
                LastDamageInfo = damageInfo;
            }
        }

        [SetUp]
        public void SetUp()
        {
            SetBoonManagerInstance(null);
        }

        [TearDown]
        public void TearDown()
        {
            SetBoonManagerInstance(null);

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();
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

        private BoonManager CreateBoonManager()
        {
            var go = Track(new GameObject("TestBoonManager"));
            var manager = go.AddComponent<BoonManager>();
            InvokePrivate(manager, "Awake");
            return manager;
        }

        private BoonDefinition CreateBoon(BoonPrincess princess, BoonId id)
        {
            var boon = Track(ScriptableObject.CreateInstance<BoonDefinition>());
            var so = new SerializedObject(boon);
            so.FindProperty("princess").enumValueIndex = Array.IndexOf((BoonPrincess[])Enum.GetValues(typeof(BoonPrincess)), princess);
            so.FindProperty("boonId").enumValueIndex = Array.IndexOf((BoonId[])Enum.GetValues(typeof(BoonId)), id);
            so.ApplyModifiedPropertiesWithoutUndo();
            return boon;
        }

        [Test]
        public void Hurtbox_Awake_ConfiguresKinematicNoGravityRigidbody()
        {
            var go = Track(new GameObject("Hurtbox"));
            go.AddComponent<BoxCollider>();
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.useGravity = true;

            var hurtbox = go.AddComponent<Hurtbox>();
            InvokePrivate(hurtbox, "Awake");

            Assert.IsTrue(rb.isKinematic);
            Assert.IsFalse(rb.useGravity);
        }

        [Test]
        public void Hurtbox_Initialize_ScalesRangedSpeedAndMeleeLifetimeWithBoons()
        {
            BoonManager manager = CreateBoonManager();
            manager.GrantBoon(CreateBoon(BoonPrincess.KenangaWangi, BoonId.Kenanga_ProjectileSpeed)); // 1.2x
            manager.GrantBoon(CreateBoon(BoonPrincess.MelurSari, BoonId.Melur_AttackSpeed)); // 1.12x

            var attacker = Track(new GameObject("Attacker"));

            var rangedGo = Track(new GameObject("RangedHurtbox"));
            rangedGo.AddComponent<BoxCollider>();
            rangedGo.AddComponent<Rigidbody>();
            var ranged = rangedGo.AddComponent<Hurtbox>();
            ranged.speed = 10f;
            ranged.ConfigureAttack(HurtboxAttackType.Ranged);
            LogAssert.Expect(LogType.Error, EditModeDestroyError);
            ranged.Initialize(attacker, Vector3.forward);
            Assert.AreEqual(12f, ranged.speed, 0.001f);

            var meleeGo = Track(new GameObject("MeleeHurtbox"));
            meleeGo.AddComponent<BoxCollider>();
            meleeGo.AddComponent<Rigidbody>();
            var melee = meleeGo.AddComponent<Hurtbox>();
            melee.lifetime = 1.12f;
            melee.ConfigureAttack(HurtboxAttackType.Melee);
            LogAssert.Expect(LogType.Error, EditModeDestroyError);
            melee.Initialize(attacker, Vector3.forward);
            Assert.AreEqual(1.0f, melee.lifetime, 0.001f);
        }

        [Test]
        public void Hurtbox_OnTriggerEnter_FiltersByLayerMask_IgnoresNonDamageable_AndPreventsDoubleHit()
        {
            var hurtboxGo = Track(new GameObject("Hurtbox"));
            hurtboxGo.AddComponent<BoxCollider>();
            hurtboxGo.AddComponent<Rigidbody>();
            var hurtbox = hurtboxGo.AddComponent<Hurtbox>();
            hurtbox.damage = 25f;
            hurtbox.targetMask = 1 << TestLayer;
            hurtbox.ConfigureAttack(HurtboxAttackType.Melee);

            var attacker = Track(new GameObject("Attacker"));
            LogAssert.Expect(LogType.Error, EditModeDestroyError);
            hurtbox.Initialize(attacker, Vector3.forward);

            // Wrong layer
            var wrongLayerGo = Track(new GameObject("WrongLayerTarget"));
            wrongLayerGo.layer = 0;
            var wrongCol = wrongLayerGo.AddComponent<BoxCollider>();
            var wrongDmg = wrongLayerGo.AddComponent<TestDamageable>();
            InvokePrivate(hurtbox, "OnTriggerEnter", wrongCol);
            Assert.AreEqual(0, wrongDmg.HitCount);

            // Correct layer, no IDamageable
            var noDmgGo = Track(new GameObject("NoDamageable"));
            noDmgGo.layer = TestLayer;
            var noDmgCol = noDmgGo.AddComponent<BoxCollider>();
            Assert.DoesNotThrow(() => InvokePrivate(hurtbox, "OnTriggerEnter", noDmgCol));

            // Correct layer, with IDamageable on parent and collider on child -> hits once, second trigger ignored
            var parentTarget = Track(new GameObject("ParentTarget"));
            parentTarget.layer = TestLayer;
            var targetDmg = parentTarget.AddComponent<TestDamageable>();
            var childColGo = Track(new GameObject("ChildCollider"));
            childColGo.layer = TestLayer;
            childColGo.transform.SetParent(parentTarget.transform);
            var childCol = childColGo.AddComponent<BoxCollider>();

            InvokePrivate(hurtbox, "OnTriggerEnter", childCol);
            InvokePrivate(hurtbox, "OnTriggerEnter", childCol);
            Assert.AreEqual(1, targetDmg.HitCount);
            Assert.AreEqual(25f, targetDmg.TotalDamage, 0.001f);
        }

        [Test]
        public void Hurtbox_OnTriggerEnter_AppliesMeleeRangedStunSlowAndBackstabModifiers()
        {
            BoonManager manager = CreateBoonManager();
            manager.GrantBoon(CreateBoon(BoonPrincess.MelurSari, BoonId.Melur_MeleeDamage)); // 1.15x
            manager.GrantBoon(CreateBoon(BoonPrincess.TanjungEmbun, BoonId.Tanjung_MeleeStun)); // 0.4s stun
            manager.GrantBoon(CreateBoon(BoonPrincess.KenangaWangi, BoonId.Kenanga_RangedDamage)); // 1.15x
            manager.GrantBoon(CreateBoon(BoonPrincess.TanjungEmbun, BoonId.Tanjung_RangedSlow)); // 2.0s, 0.8x
            manager.GrantBoon(CreateBoon(BoonPrincess.BungaPurnama, BoonId.Bunga_BackstabDamage)); // 1.25x

            var attacker = Track(new GameObject("Attacker"));
            var runtime = attacker.AddComponent<PlayerBoonRuntime>();
            runtime.Initialize(null);

            // Target facing +Z; attack moving +Z hits from behind (Dot = +1 > 0.35 -> backstab)
            var targetBack = Track(new GameObject("TargetBack"));
            targetBack.layer = TestLayer;
            targetBack.transform.forward = Vector3.forward;
            var colBack = targetBack.AddComponent<BoxCollider>();
            var dmgBack = targetBack.AddComponent<TestDamageable>();

            var meleeGo = Track(new GameObject("MeleeHurtbox"));
            meleeGo.AddComponent<BoxCollider>();
            meleeGo.AddComponent<Rigidbody>();
            var melee = meleeGo.AddComponent<Hurtbox>();
            melee.damage = 10f;
            melee.targetMask = 1 << TestLayer;
            melee.ConfigureAttack(HurtboxAttackType.Melee);
            LogAssert.Expect(LogType.Error, EditModeDestroyError);
            melee.Initialize(attacker, Vector3.forward);

            InvokePrivate(melee, "OnTriggerEnter", colBack);
            // 10 * 1.15 (melee) * 1.25 (backstab) = 14.375
            Assert.AreEqual(14.375f, dmgBack.LastDamageInfo.damage, 0.01f);
            Assert.AreEqual(0.4f, dmgBack.LastDamageInfo.stunDuration, 0.001f);
            Assert.AreEqual(0f, dmgBack.LastDamageInfo.slowDuration, 0.001f);
            Assert.AreEqual(1, runtime.ActiveComboHits);

            // Target facing -Z; attack moving +Z hits front (Dot = -1 -> no backstab)
            var targetFront = Track(new GameObject("TargetFront"));
            targetFront.layer = TestLayer;
            targetFront.transform.forward = Vector3.back;
            var colFront = targetFront.AddComponent<BoxCollider>();
            var dmgFront = targetFront.AddComponent<TestDamageable>();

            var rangedGo = Track(new GameObject("RangedHurtbox"));
            rangedGo.AddComponent<BoxCollider>();
            rangedGo.AddComponent<Rigidbody>();
            var ranged = rangedGo.AddComponent<Hurtbox>();
            ranged.damage = 10f;
            ranged.targetMask = 1 << TestLayer;
            ranged.ConfigureAttack(HurtboxAttackType.Ranged);
            LogAssert.Expect(LogType.Error, EditModeDestroyError);
            ranged.Initialize(attacker, Vector3.forward);

            LogAssert.Expect(LogType.Error, EditModeDestroyError); // Destroy(gameObject) on 0 pierce
            InvokePrivate(ranged, "OnTriggerEnter", colFront);
            // 10 * 1.15 (ranged) = 11.5
            Assert.AreEqual(11.5f, dmgFront.LastDamageInfo.damage, 0.01f);
            Assert.AreEqual(2.0f, dmgFront.LastDamageInfo.slowDuration, 0.001f);
            Assert.AreEqual(0.8f, dmgFront.LastDamageInfo.slowMultiplier, 0.001f);
            Assert.AreEqual(0f, dmgFront.LastDamageInfo.stunDuration, 0.001f);
        }

        [Test]
        public void Hurtbox_RangedPierce_DecrementsBeforeDestroying_AndOnDestroyReportsHitCount()
        {
            BoonManager manager = CreateBoonManager();
            manager.GrantBoon(CreateBoon(BoonPrincess.KenangaWangi, BoonId.Kenanga_RangedPierce)); // 1 pierce

            var hurtboxGo = Track(new GameObject("PierceHurtbox"));
            hurtboxGo.AddComponent<BoxCollider>();
            hurtboxGo.AddComponent<Rigidbody>();
            var hurtbox = hurtboxGo.AddComponent<Hurtbox>();
            hurtbox.targetMask = 1 << TestLayer;

            int reportedHits = -1;
            hurtbox.ConfigureAttack(HurtboxAttackType.Ranged, false, hits => reportedHits = hits);
            LogAssert.Expect(LogType.Error, EditModeDestroyError);
            hurtbox.Initialize(null, Vector3.forward);

            var t1 = Track(new GameObject("Target1"));
            t1.layer = TestLayer;
            var c1 = t1.AddComponent<BoxCollider>();
            var d1 = t1.AddComponent<TestDamageable>();

            var t2 = Track(new GameObject("Target2"));
            t2.layer = TestLayer;
            var c2 = t2.AddComponent<BoxCollider>();
            var d2 = t2.AddComponent<TestDamageable>();

            // First hit consumes the 1 pierce (does not destroy)
            InvokePrivate(hurtbox, "OnTriggerEnter", c1);
            Assert.AreEqual(1, d1.HitCount);

            // Second hit has 0 remainingPierces -> calls Destroy(gameObject)
            LogAssert.Expect(LogType.Error, EditModeDestroyError);
            InvokePrivate(hurtbox, "OnTriggerEnter", c2);
            Assert.AreEqual(1, d2.HitCount);

            InvokePrivate(hurtbox, "OnDestroy");
            Assert.AreEqual(2, reportedHits);
        }

        [Test]
        public void EnemyProjectile_AwakeAndInitialize_ConfiguresPhysicsNormalizesDirectionAndHandlesOverrides()
        {
            var projGo = Track(new GameObject("EnemyProjectile"));
            var col = projGo.AddComponent<BoxCollider>();
            col.isTrigger = false;
            var rb = projGo.AddComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.useGravity = true;

            var proj = projGo.AddComponent<EnemyProjectile>();
            InvokePrivate(proj, "Awake");
            Assert.IsTrue(rb.isKinematic);
            Assert.IsFalse(rb.useGravity);
            Assert.IsTrue(col.isTrigger);

            var shooter = Track(new GameObject("Shooter"));
            // Zero direction falls back to Vector3.forward; <= 0 overrides keep defaults
            proj.Initialize(shooter, Vector3.zero, -1f, 0f);
            Assert.Greater(Vector3.Dot(projGo.transform.forward, Vector3.forward), 0.99f);

            // Diagonal direction flattens Y and normalizes; positive overrides apply
            proj.Initialize(shooter, new Vector3(3f, 50f, 4f), 22f, 18f);
            Assert.AreEqual(0f, projGo.transform.forward.y, 0.001f);
            Assert.AreEqual(0.6f, projGo.transform.forward.x, 0.01f);
            Assert.AreEqual(0.8f, projGo.transform.forward.z, 0.01f);
        }

        [Test]
        public void EnemyProjectile_OnTriggerEnter_IgnoresNullAndOwner_DamagesPlayer_AndDestroysOnObstacle()
        {
            var shooter = Track(new GameObject("Shooter"));
            var shooterCol = shooter.AddComponent<BoxCollider>();
            var shooterChild = Track(new GameObject("ShooterChild"));
            shooterChild.transform.SetParent(shooter.transform);
            var shooterChildCol = shooterChild.AddComponent<BoxCollider>();

            var projGo = Track(new GameObject("EnemyProjectile"));
            projGo.AddComponent<BoxCollider>();
            projGo.AddComponent<Rigidbody>();
            var proj = projGo.AddComponent<EnemyProjectile>();
            var so = new SerializedObject(proj);
            so.FindProperty("obstacleMask").intValue = 1 << TestLayer;
            so.ApplyModifiedPropertiesWithoutUndo();
            proj.Initialize(shooter, Vector3.forward, 17f, 12f);

            // Null & owner & owner child are safely ignored
            Assert.DoesNotThrow(() => InvokePrivate(proj, "OnTriggerEnter", new object[] { null }));
            InvokePrivate(proj, "OnTriggerEnter", shooterCol);
            InvokePrivate(proj, "OnTriggerEnter", shooterChildCol);

            // Player target receives DamageInfo and destroys projectile
            var playerGo = Track(new GameObject("Player"));
            playerGo.tag = "Player";
            var playerCol = playerGo.AddComponent<BoxCollider>();
            var playerDmg = playerGo.AddComponent<TestDamageable>();

            LogAssert.Expect(LogType.Error, EditModeDestroyError);
            InvokePrivate(proj, "OnTriggerEnter", playerCol);
            Assert.AreEqual(1, playerDmg.HitCount);
            Assert.AreEqual(17f, playerDmg.LastDamageInfo.damage, 0.001f);
            Assert.AreSame(shooter, playerDmg.LastDamageInfo.attacker);
            Assert.IsFalse(projGo.GetComponent<BoxCollider>().enabled);

            // Second trigger call on consumed projectile does not double-hit
            InvokePrivate(proj, "OnTriggerEnter", playerCol);
            Assert.AreEqual(1, playerDmg.HitCount);

            // Obstacle layer destroys a fresh projectile without damaging
            var proj2Go = Track(new GameObject("EnemyProjectile2"));
            proj2Go.AddComponent<BoxCollider>();
            proj2Go.AddComponent<Rigidbody>();
            var proj2 = proj2Go.AddComponent<EnemyProjectile>();
            var so2 = new SerializedObject(proj2);
            so2.FindProperty("obstacleMask").intValue = 1 << TestLayer;
            so2.ApplyModifiedPropertiesWithoutUndo();
            proj2.Initialize(shooter, Vector3.forward, 17f, 12f);

            var obstacleGo = Track(new GameObject("Obstacle"));
            obstacleGo.layer = TestLayer;
            var obstacleCol = obstacleGo.AddComponent<BoxCollider>();
            LogAssert.Expect(LogType.Error, EditModeDestroyError);
            InvokePrivate(proj2, "OnTriggerEnter", obstacleCol);
            Assert.IsFalse(proj2Go.GetComponent<BoxCollider>().enabled);
        }

        [Test]
        public void PlayerAutoTargeting_NoTargets_ReturnsNull()
        {
            var playerGo = Track(new GameObject("Player"));
            var targeting = playerGo.AddComponent<PlayerAutoTargeting>();
            targeting.enemyLayer = 1 << TestLayer;
            targeting.targetDetectionRadius = 25f;

            Physics.SyncTransforms();
            Assert.IsNull(targeting.GetAutoTarget(Vector3.zero, Vector3.forward * 5f));
        }

        [Test]
        public void PlayerAutoTargeting_PrioritizesConeOverDistance_HealthWithinTolerance_AndDistanceOutsideTolerance()
        {
            var playerGo = Track(new GameObject("Player"));
            playerGo.transform.position = Vector3.zero;
            playerGo.transform.forward = Vector3.forward;

            var targeting = playerGo.AddComponent<PlayerAutoTargeting>();
            targeting.enemyLayer = 1 << TestLayer;
            targeting.targetDetectionRadius = 30f;
            targeting.targetConeThreshold = 0.5f;
            targeting.targetDistanceTolerance = 2.0f;

            Enemy MakeEnemyTarget(string name, Vector3 pos, float hp)
            {
                var go = Track(new GameObject(name));
                go.layer = TestLayer;
                go.transform.position = pos;
                go.AddComponent<BoxCollider>();
                go.AddComponent<Rigidbody>();
                var enemy = go.AddComponent<Enemy>();
                enemy.maxHealth = hp;
                enemy.EnsureInitialized();
                return enemy;
            }

            // Behind player (outside cone) but very close (2m)
            var behindClose = MakeEnemyTarget("BehindClose", new Vector3(0f, 0f, -2f), 10f);
            // In front cone at 8m, higher HP
            var frontHighHp = MakeEnemyTarget("FrontHighHp", new Vector3(0f, 0f, 8f), 100f);
            // In front cone at 9m (within 2.0m tolerance of 8m), lower HP
            var frontLowHp = MakeEnemyTarget("FrontLowHp", new Vector3(0.5f, 0f, 9f), 20f);
            // In front cone at 15m (outside 2.0m tolerance), lowest HP
            var frontFarLowestHp = MakeEnemyTarget("FrontFarLowestHp", new Vector3(0f, 0f, 15f), 5f);

            Physics.SyncTransforms();

            // Aiming forward (+Z): cone beats behindClose; within 2m tolerance, frontLowHp (20 HP) beats frontHighHp (100 HP)
            // and closer beats frontFarLowestHp (15m > 9m + 2m)
            Transform best = targeting.GetAutoTarget(Vector3.zero, new Vector3(0f, 0f, 10f));
            Assert.AreSame(frontLowHp.transform, best);

            // When mouseWorldPos == player position, falls back to player.transform.forward (+Z)
            Transform fallbackBest = targeting.GetAutoTarget(Vector3.zero, Vector3.zero);
            Assert.AreSame(frontLowHp.transform, fallbackBest);

            // Remove low-HP target; frontHighHp (8m) beats frontFarLowestHp (15m) due to distance outside tolerance
            UnityEngine.Object.DestroyImmediate(frontLowHp.gameObject);
            Physics.SyncTransforms();
            Assert.AreSame(frontHighHp.transform, targeting.GetAutoTarget(Vector3.zero, new Vector3(0f, 0f, 10f)));
        }

        [Test]
        public void Enemy_SlowModifier_ReducesChaseVelocityAndExpires()
        {
            var playerGo = Track(new GameObject("Player"));
            playerGo.transform.position = new Vector3(0f, 0f, 10f);

            var enemyGo = Track(new GameObject("Enemy"));
            enemyGo.AddComponent<Rigidbody>();
            var enemy = enemyGo.AddComponent<Enemy>();
            enemy.SetPlayerTarget(playerGo.transform);

            enemy.TickAIForTest(0.05f); // Idle -> Chase
            enemy.TickAIForTest(0.05f);
            float baseSpeed = enemy.DesiredHorizontalVelocity.z;
            Assert.Greater(baseSpeed, 1f);

            enemy.TakeDamage(new DamageInfo
            {
                damage = 5f,
                knockbackForce = 0f,
                slowDuration = 1.0f,
                slowMultiplier = 0.5f,
                attacker = playerGo
            });

            enemy.TickAIForTest(0.1f);
            Assert.AreEqual(baseSpeed * 0.5f, enemy.DesiredHorizontalVelocity.z, 0.05f);

            // Expire slowDuration
            enemy.TickAIForTest(1.1f);
            Assert.AreEqual(baseSpeed, enemy.DesiredHorizontalVelocity.z, 0.05f);
        }

        [Test]
        public void Enemy_LethalDamage_RaisesEnemyKilledEvent_AndIgnoresSubsequentHits()
        {
            var playerGo = Track(new GameObject("Player"));
            var enemyGo = Track(new GameObject("Enemy"));
            enemyGo.AddComponent<Rigidbody>();
            var enemy = enemyGo.AddComponent<Enemy>();
            enemy.maxHealth = 30f;

            int killedCount = 0;
            GameObject killedVictim = null;
            GameObject killedBy = null;
            void OnKilled(GameObject v, GameObject k)
            {
                killedCount++;
                killedVictim = v;
                killedBy = k;
            }

            BoonCombatEvents.OnEnemyKilled += OnKilled;
            try
            {
                LogAssert.Expect(LogType.Error, EditModeDestroyError);
                enemy.TakeDamage(new DamageInfo { damage = 30f, attacker = playerGo });
                Assert.AreEqual(1, killedCount);
                Assert.AreSame(enemyGo, killedVictim);
                Assert.AreSame(playerGo, killedBy);

                // Subsequent hit after death is ignored (no second event, no second Destroy)
                enemy.TakeDamage(new DamageInfo { damage = 50f, attacker = playerGo });
                Assert.AreEqual(1, killedCount);
            }
            finally
            {
                BoonCombatEvents.OnEnemyKilled -= OnKilled;
            }
        }

        [Test]
        public void Enemy_EdgeCases_NonPositiveDeltaTimeIsNoOp_AndFullKnockbackResistancePreventsKnockbackStagger()
        {
            var playerGo = Track(new GameObject("Player"));
            playerGo.transform.position = new Vector3(0f, 0f, 5f);

            var enemyGo = Track(new GameObject("BruteLikeEnemy"));
            enemyGo.AddComponent<Rigidbody>();
            var enemy = enemyGo.AddComponent<Enemy>();
            var so = new SerializedObject(enemy);
            so.FindProperty("knockbackResistance").floatValue = 1.0f;
            so.ApplyModifiedPropertiesWithoutUndo();
            enemy.SetPlayerTarget(playerGo.transform);

            enemy.TickAIForTest(0f);
            enemy.TickAIForTest(-1f);
            Assert.AreEqual(Enemy.EnemyAIState.Idle, enemy.CurrentState);

            enemy.TickAIForTest(0.05f); // Chase
            enemy.TakeDamage(new DamageInfo
            {
                damage = 5f,
                knockbackForce = 20f,
                hitDirection = Vector3.back,
                attacker = playerGo
            });

            Assert.IsFalse(enemy.IsStaggered);
            Assert.AreEqual(Enemy.EnemyAIState.Chase, enemy.CurrentState);
        }
    }
}
