using System.Collections.Generic;
using System.Reflection;
using Gurindam.Boss.Cindaku;
using NUnit.Framework;
using UnityEngine;

namespace Gurindam.Tests.EditMode
{
    public class CindakuBossTests
    {
        private readonly List<GameObject> createdObjects = new List<GameObject>();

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

        private (CindakuHealth health, CindakuStateMachine fsm) CreateBoss()
        {
            var go = Track(new GameObject("TestCindaku"));
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            var health = go.AddComponent<CindakuHealth>();
            var fsm = go.AddComponent<CindakuStateMachine>();

            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(CindakuHealth).GetMethod("Awake", flags)?.Invoke(health, null);
            typeof(CindakuStateMachine).GetMethod("Awake", flags)?.Invoke(fsm, null);

            return (health, fsm);
        }

        [Test]
        public void CindakuHealth_NonStaggeredNonParry_TakesNoDamage()
        {
            var (health, fsm) = CreateBoss();
            float startHp = health.CurrentHealth;

            health.TakeDamage(new DamageInfo { damage = 200f, knockbackForce = 0f });

            Assert.AreEqual(startHp, health.CurrentHealth, 0.001f);
            Assert.AreEqual(CindakuState.Neutral, fsm.CurrentState);
        }

        [Test]
        public void CindakuHealth_Staggered_ClampsDamageAtPhaseNotches_65_25_5_AndDefeatsAtZero()
        {
            var (health, fsm) = CreateBoss();
            float maxHp = health.MaxHealth;
            var reachedNotches = new List<float>();
            bool died = false;

            health.OnNotchReached += n => reachedNotches.Add(n);
            health.OnDeath += () => died = true;

            // Enter Staggered and deal massive damage -> clamps at 65%
            fsm.TriggerParryStagger();
            Assert.IsTrue(health.IsStaggered);
            health.TakeDamage(new DamageInfo { damage = maxHp * 0.9f });
            Assert.AreEqual(maxHp * 0.65f, health.CurrentHealth, 0.01f);
            Assert.AreEqual(1, reachedNotches.Count);
            Assert.AreEqual(0.65f, reachedNotches[0], 0.001f);

            // Second stagger -> clamps at 25%
            fsm.SetState(CindakuState.Neutral);
            fsm.TriggerParryStagger();
            health.TakeDamage(new DamageInfo { damage = maxHp * 0.9f });
            Assert.AreEqual(maxHp * 0.25f, health.CurrentHealth, 0.01f);
            Assert.AreEqual(2, reachedNotches.Count);
            Assert.AreEqual(0.25f, reachedNotches[1], 0.001f);

            // Third stagger -> clamps at 5%
            fsm.SetState(CindakuState.Neutral);
            fsm.TriggerParryStagger();
            health.TakeDamage(new DamageInfo { damage = maxHp * 0.9f });
            Assert.AreEqual(maxHp * 0.05f, health.CurrentHealth, 0.01f);
            Assert.AreEqual(3, reachedNotches.Count);
            Assert.AreEqual(0.05f, reachedNotches[2], 0.001f);

            // Final Standoff stagger (all notches consumed) -> uncapped lethal damage
            fsm.SetState(CindakuState.Neutral);
            fsm.TriggerParryStagger();
            health.TakeDamage(new DamageInfo { damage = maxHp * 0.2f });
            Assert.AreEqual(0f, health.CurrentHealth, 0.001f);
            Assert.IsTrue(health.IsDead);
            Assert.IsTrue(died);
            Assert.AreEqual(CindakuState.Dead, fsm.CurrentState);
        }

        [Test]
        public void CindakuStateMachine_ParryableBodyWindow_TransitionsNeutralAttackToStaggered()
        {
            var (health, fsm) = CreateBoss();
            fsm.SetState(CindakuState.NeutralAttack);
            fsm.IsParryableWindowActive = true;

            health.TakeDamage(new DamageInfo { damage = 50f });

            Assert.AreEqual(CindakuState.Staggered, fsm.CurrentState);
            Assert.IsTrue(health.IsStaggered);
            Assert.IsFalse(fsm.IsParryableWindowActive);
            Assert.AreEqual(health.MaxHealth - 50f, health.CurrentHealth, 0.01f);
        }

        [Test]
        public void BossAttackHitbox_Polarity_ControlsIsParryable()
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

            var unparryableGo = Track(new GameObject("UnparryableHitbox"));
            unparryableGo.AddComponent<BoxCollider>();
            unparryableGo.AddComponent<Rigidbody>();
            var unparryable = unparryableGo.AddComponent<BossAttackHitbox>();
            unparryable.Initialize(null, Vector3.forward, new BossHitboxData
            {
                isParryable = false,
                damage = 20f,
                knockbackForce = 8f,
                activeDuration = 1f
            });
            Assert.IsFalse(unparryable.IsParryable);
        }
    }
}
