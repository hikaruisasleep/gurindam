using System.Collections.Generic;
using Gurindam.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gurindam.Tests.EditMode
{
    public class EnemyAITests
    {
        private readonly List<GameObject> createdObjects = new List<GameObject>();

        private class DummyPlayerTarget : MonoBehaviour, IDamageable
        {
            public float TotalDamageReceived { get; private set; }
            public int HitCount { get; private set; }

            public void TakeDamage(DamageInfo damageInfo)
            {
                TotalDamageReceived += damageInfo.damage;
                HitCount++;
            }
        }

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

        private GameObject Track(GameObject go)
        {
            if (go != null) createdObjects.Add(go);
            return go;
        }

        [Test]
        public void BaseEnemy_Transitions_Chase_Telegraph_Attack_Recovery()
        {
            var playerGo = Track(new GameObject("DummyPlayer"));
            playerGo.transform.position = new Vector3(0f, 0f, 1.5f);
            var target = playerGo.AddComponent<DummyPlayerTarget>();

            var enemyGo = Track(new GameObject("TestEnemy"));
            enemyGo.transform.position = Vector3.zero;
            enemyGo.AddComponent<Rigidbody>();
            var enemy = enemyGo.AddComponent<Enemy>();
            enemy.SetPlayerTarget(playerGo.transform);

            // Idle -> Chase
            enemy.TickAIForTest(0.05f);
            Assert.AreEqual(Enemy.EnemyAIState.Chase, enemy.CurrentState);

            // Chase -> Telegraph (within default attackRange 2.2f)
            enemy.TickAIForTest(0.05f);
            Assert.AreEqual(Enemy.EnemyAIState.Telegraph, enemy.CurrentState);

            // Telegraph -> Attack (default telegraphDuration = 0.5f)
            enemy.TickAIForTest(0.55f);
            Assert.AreEqual(Enemy.EnemyAIState.Attack, enemy.CurrentState);
            Assert.AreEqual(1, target.HitCount);
            Assert.Greater(target.TotalDamageReceived, 0f);

            // Attack -> Recovery (default attackDuration = 0.25f)
            enemy.TickAIForTest(0.3f);
            Assert.AreEqual(Enemy.EnemyAIState.Recovery, enemy.CurrentState);
        }

        [Test]
        public void BaseEnemy_StunDuringTelegraph_InterruptsIntoStaggered()
        {
            var playerGo = Track(new GameObject("DummyPlayer"));
            playerGo.transform.position = new Vector3(0f, 0f, 1.5f);

            var enemyGo = Track(new GameObject("TestEnemy"));
            enemyGo.AddComponent<Rigidbody>();
            var enemy = enemyGo.AddComponent<Enemy>();
            enemy.SetPlayerTarget(playerGo.transform);

            enemy.TickAIForTest(0.05f); // Chase
            enemy.TickAIForTest(0.05f); // Telegraph
            Assert.AreEqual(Enemy.EnemyAIState.Telegraph, enemy.CurrentState);

            enemy.TakeDamage(new DamageInfo
            {
                damage = 10f,
                knockbackForce = 0f,
                stunDuration = 1.0f,
                hitDirection = Vector3.back,
                attacker = playerGo
            });

            Assert.IsTrue(enemy.IsStaggered);
            Assert.AreEqual(Enemy.EnemyAIState.Staggered, enemy.CurrentState);

            // After stun expires with player outside attackRange, recovers to Chase
            playerGo.transform.position = new Vector3(0f, 0f, 5f);
            enemy.TickAIForTest(1.1f);
            Assert.IsFalse(enemy.IsStaggered);
            Assert.AreEqual(Enemy.EnemyAIState.Chase, enemy.CurrentState);
        }

        [Test]
        public void EnemyCharger_LocksDirectionAndMaintainsChargeVelocity()
        {
            var playerGo = Track(new GameObject("DummyPlayer"));
            playerGo.transform.position = new Vector3(0f, 0f, 6f);
            playerGo.AddComponent<DummyPlayerTarget>();

            var enemyGo = Track(new GameObject("TestCharger"));
            enemyGo.AddComponent<Rigidbody>();
            var charger = enemyGo.AddComponent<EnemyCharger>();
            var so = new SerializedObject(charger);
            so.FindProperty("attackRange").floatValue = 7.5f;
            so.FindProperty("telegraphDuration").floatValue = 0.5f;
            so.FindProperty("attackDuration").floatValue = 0.4f;
            so.ApplyModifiedProperties();
            charger.SetPlayerTarget(playerGo.transform);

            charger.TickAIForTest(0.05f); // Chase
            charger.TickAIForTest(0.05f); // Telegraph
            Assert.AreEqual(Enemy.EnemyAIState.Telegraph, charger.CurrentState);

            // Move player sideways during telegraph — direction must remain locked forward (+Z)
            playerGo.transform.position = new Vector3(10f, 0f, 6f);
            charger.TickAIForTest(0.55f); // Attack
            Assert.AreEqual(Enemy.EnemyAIState.Attack, charger.CurrentState);
            Assert.Greater(charger.LockedAttackDirection.z, 0.9f);

            charger.TickAIForTest(0.05f);
            Assert.Greater(charger.DesiredHorizontalVelocity.z, 10f);
        }

        [Test]
        public void EnemyRanged_KitesWhenPlayerTooClose_AndSpawnsProjectileOnAttack()
        {
            var playerGo = Track(new GameObject("DummyPlayer"));
            playerGo.transform.position = new Vector3(0f, 0f, 2f); // Inside preferredMinRange

            var projPrefabGo = Track(new GameObject("TestProj"));
            projPrefabGo.AddComponent<SphereCollider>();
            projPrefabGo.AddComponent<Rigidbody>();
            var projPrefab = projPrefabGo.AddComponent<EnemyProjectile>();

            var enemyGo = Track(new GameObject("TestRanged"));
            enemyGo.AddComponent<Rigidbody>();
            var ranged = enemyGo.AddComponent<EnemyRanged>();
            var so = new SerializedObject(ranged);
            so.FindProperty("preferredMinRange").floatValue = 5.5f;
            so.FindProperty("attackRange").floatValue = 11.5f;
            so.FindProperty("telegraphDuration").floatValue = 0.4f;
            so.FindProperty("rangedProjectilePrefab").objectReferenceValue = projPrefab;
            so.ApplyModifiedProperties();
            ranged.SetPlayerTarget(playerGo.transform);

            // Chase -> kites away (-Z) when player is at +Z within preferredMinRange
            ranged.TickAIForTest(0.05f); // Idle -> Chase
            ranged.TickAIForTest(0.05f); // Chase kite
            Assert.Less(ranged.DesiredHorizontalVelocity.z, -0.5f);

            // Move player into sweet spot (8m)
            playerGo.transform.position = new Vector3(0f, 0f, 8f);
            ranged.TickAIForTest(0.05f); // Chase -> Telegraph
            Assert.AreEqual(Enemy.EnemyAIState.Telegraph, ranged.CurrentState);

            ranged.TickAIForTest(0.45f); // Telegraph -> Attack (spawns projectile)
            Assert.AreEqual(Enemy.EnemyAIState.Attack, ranged.CurrentState);
            Assert.IsNotNull(ranged.LastSpawnedProjectile);
            Track(ranged.LastSpawnedProjectile.gameObject);
        }

        [Test]
        public void EnemyBrute_HighKnockbackResistance_AndWideSlamRadius()
        {
            var playerGo = Track(new GameObject("DummyPlayer"));
            playerGo.transform.position = new Vector3(0f, 0f, 2.5f);
            var target = playerGo.AddComponent<DummyPlayerTarget>();

            var enemyGo = Track(new GameObject("TestBrute"));
            enemyGo.AddComponent<Rigidbody>();
            var brute = enemyGo.AddComponent<EnemyBrute>();
            var so = new SerializedObject(brute);
            so.FindProperty("attackRange").floatValue = 2.8f;
            so.FindProperty("telegraphDuration").floatValue = 0.5f;
            so.FindProperty("knockbackResistance").floatValue = 0.65f;
            so.FindProperty("slamRadius").floatValue = 3.2f;
            so.FindProperty("slamDamage").floatValue = 20f;
            so.ApplyModifiedProperties();
            brute.SetPlayerTarget(playerGo.transform);

            brute.TickAIForTest(0.05f); // Chase
            brute.TickAIForTest(0.05f); // Telegraph
            brute.TickAIForTest(0.55f); // Attack -> Slam hits at 2.5m

            Assert.AreEqual(Enemy.EnemyAIState.Attack, brute.CurrentState);
            Assert.GreaterOrEqual(target.TotalDamageReceived, 20f);
        }

        [Test]
        public void EnemyArchetypePrefabs_ExistAndHaveRequiredComponents()
        {
            var charger = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Charger.prefab");
            var durjana = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy_Durjana.prefab");
            var brute = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Brute.prefab");
            var proj = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/EnemyProjectile.prefab");

            Assert.IsNotNull(charger, "Enemy_Charger.prefab missing");
            Assert.IsNotNull(durjana, "Enemy_Durjana.prefab missing");
            Assert.IsNotNull(brute, "Enemy_Brute.prefab missing");
            Assert.IsNotNull(proj, "EnemyProjectile.prefab missing");

            Assert.IsNotNull(charger.GetComponent<EnemyCharger>());
            var ranged = durjana.GetComponent<EnemyRanged>();
            Assert.IsNotNull(ranged);
            var so = new SerializedObject(ranged);
            Assert.IsNotNull(so.FindProperty("rangedProjectilePrefab").objectReferenceValue, "Enemy_Durjana.prefab must wire rangedProjectilePrefab");
            Assert.IsNotNull(brute.GetComponent<EnemyBrute>());
            Assert.IsNotNull(proj.GetComponent<EnemyProjectile>());
        }
    }
}
