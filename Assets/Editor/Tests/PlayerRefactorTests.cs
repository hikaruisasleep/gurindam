using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class PlayerRefactorTests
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

    private GameObject CreateTestObject(string name)
    {
        GameObject go = new GameObject(name);
        createdObjects.Add(go);
        return go;
    }

    [Test]
    public void PlayerHealth_TakeDamage_ReducesHealth_TriggersEvents_AndActivatesIframes()
    {
        GameObject go = CreateTestObject("TestPlayerHealth");
        go.AddComponent<Rigidbody>();
        PlayerHealth health = go.AddComponent<PlayerHealth>();
        health.maxHealth = 100f;
        health.iframeDuration = 0.5f;

        float reportedCurrent = -1f;
        float reportedMax = -1f;
        int damageEventCount = 0;

        health.onHealthChanged += (c, m) => { reportedCurrent = c; reportedMax = m; };
        health.onTakeDamage.AddListener(() => damageEventCount++);
        health.Initialize(() => false, null);

        Assert.AreEqual(100f, reportedCurrent);
        Assert.AreEqual(100f, reportedMax);

        health.TakeDamage(new DamageInfo { damage = 25f, knockbackForce = 0f, hitDirection = Vector3.forward, attacker = go });

        Assert.AreEqual(75f, health.CurrentHealth, 0.001f);
        Assert.AreEqual(0.75f, health.HealthPercent, 0.001f);
        Assert.AreEqual(75f, reportedCurrent, 0.001f);
        Assert.AreEqual(1, damageEventCount);
        Assert.IsTrue(health.IsIframeActive);
    }

    [Test]
    public void PlayerHealth_TakeDamage_IgnoredDuringIframes_AndDuringDashInvincibility()
    {
        GameObject go = CreateTestObject("TestPlayerIframes");
        PlayerHealth health = go.AddComponent<PlayerHealth>();
        health.maxHealth = 100f;
        health.iframeDuration = 1.0f;

        bool dashInvincible = true;
        health.Initialize(() => dashInvincible, null);

        // Ignored while dash-invincible
        health.TakeDamage(new DamageInfo { damage = 30f, attacker = go });
        Assert.AreEqual(100f, health.CurrentHealth, 0.001f);

        // Now dash invincibility ends; first hit lands and activates i-frames
        dashInvincible = false;
        health.TakeDamage(new DamageInfo { damage = 30f, attacker = go });
        Assert.AreEqual(70f, health.CurrentHealth, 0.001f);

        // Second hit during i-frames is ignored
        health.TakeDamage(new DamageInfo { damage = 30f, attacker = go });
        Assert.AreEqual(70f, health.CurrentHealth, 0.001f);

        // Tick past iframeDuration
        health.TickIframes(1.1f, 2f);
        Assert.IsFalse(health.IsIframeActive);

        // Third hit lands
        health.TakeDamage(new DamageInfo { damage = 20f, attacker = go });
        Assert.AreEqual(50f, health.CurrentHealth, 0.001f);
    }

    [Test]
    public void PlayerHealth_Death_ClampsToZero_DisablesControls_AndInvokesOnDeath()
    {
        GameObject go = CreateTestObject("TestPlayerDeath");
        PlayerHealth health = go.AddComponent<PlayerHealth>();
        health.maxHealth = 50f;

        bool controlsDisabled = false;
        int deathCount = 0;
        health.onDeath.AddListener(() => deathCount++);
        health.Initialize(() => false, () => controlsDisabled = true);

        health.TakeDamage(new DamageInfo { damage = 999f, attacker = go });

        Assert.AreEqual(0f, health.CurrentHealth, 0.001f);
        Assert.IsTrue(controlsDisabled);
        Assert.AreEqual(1, deathCount);
    }

    [Test]
    public void PlayerDash_SingleAndDoubleDash_CooldownAndChargeReset()
    {
        GameObject go = CreateTestObject("TestPlayerDash");
        Rigidbody rb = go.AddComponent<Rigidbody>();
        PlayerDash dash = go.AddComponent<PlayerDash>();
        dash.dashForce = 35f;
        dash.dashCooldown = 1.0f;
        dash.dashInvincibilityDuration = 0.8f;
        dash.doubleDash = true;
        dash.Initialize();

        // First dash at t = 10s
        dash.TickCooldowns(10f);
        bool dashed1 = dash.TryExecuteDash(true, true, Vector3.forward, 10f);
        Assert.IsTrue(dashed1);
        Assert.AreEqual(1, dash.DashesUsed);
        Assert.IsTrue(dash.IsDashActive(10.5f));
        Assert.IsFalse(dash.IsDashActive(10.9f));

        // Second dash immediately at t = 10.2s (doubleDash = true)
        dash.TickCooldowns(10.2f);
        bool dashed2 = dash.TryExecuteDash(true, true, Vector3.right, 10.2f);
        Assert.IsTrue(dashed2);
        Assert.AreEqual(2, dash.DashesUsed);

        // Third dash at t = 10.5s blocked by cooldown
        dash.TickCooldowns(10.5f);
        bool dashed3 = dash.TryExecuteDash(true, true, Vector3.forward, 10.5f);
        Assert.IsFalse(dashed3);

        // After cooldown (t = 11.3s), charges reset
        dash.TickCooldowns(11.3f);
        Assert.AreEqual(0, dash.DashesUsed);
        bool dashed4 = dash.TryExecuteDash(true, true, Vector3.forward, 11.3f);
        Assert.IsTrue(dashed4);
    }

    [Test]
    public void PlayerDash_CannotDashWhenNotMoving_OrOnCooldown()
    {
        GameObject go = CreateTestObject("TestPlayerDashBlocked");
        go.AddComponent<Rigidbody>();
        PlayerDash dash = go.AddComponent<PlayerDash>();
        dash.doubleDash = false;
        dash.dashCooldown = 1.0f;
        dash.Initialize();

        dash.TickCooldowns(5f);
        Assert.IsFalse(dash.TryExecuteDash(true, false, Vector3.forward, 5f));
        Assert.IsFalse(dash.CanDash);

        Assert.IsTrue(dash.TryExecuteDash(true, true, Vector3.forward, 5f));
        dash.TickCooldowns(5.5f);
        Assert.IsFalse(dash.TryExecuteDash(true, true, Vector3.forward, 5.5f));
    }

    [Test]
    public void PlayerMovement_AcceleratesDecelerates_AndAppliesRangedAimMultipliers()
    {
        GameObject go = CreateTestObject("TestPlayerMovement");
        Rigidbody rb = go.AddComponent<Rigidbody>();
        PlayerMovement movement = go.AddComponent<PlayerMovement>();
        movement.maxSpeed = 10f;
        movement.acceleration = 50f;
        movement.deceleration = 30f;
        movement.Initialize(null);

        // Accelerate normally
        movement.FixedTickMovement(Vector3.forward, false, 0.4f, 0.3f, false, 0.1f);
        Assert.AreEqual(5.0f, rb.linearVelocity.z, 0.001f);
        Assert.IsTrue(movement.IsMoving);

        // Aiming caps speed at maxSpeed * 0.4 = 4.0
        rb.linearVelocity = Vector3.zero;
        movement.FixedTickMovement(Vector3.forward, true, 0.4f, 0.3f, false, 1.0f);
        Assert.AreEqual(4.0f, rb.linearVelocity.z, 0.001f);
    }

    [Test]
    public void PlayerMovement_DashCancel_NegatesMomentumWhenAlignedOpposite()
    {
        GameObject go = CreateTestObject("TestPlayerDashCancel");
        Rigidbody rb = go.AddComponent<Rigidbody>();
        PlayerMovement movement = go.AddComponent<PlayerMovement>();
        movement.maxSpeed = 10f;
        movement.Initialize(null);

        // Moving fast forward (above maxSpeed)
        rb.linearVelocity = Vector3.forward * 25f;
        // Input directly backward -> dot = -1 < -0.7 -> immediate dash cancel
        movement.FixedTickMovement(Vector3.back, false, 0.4f, 0.3f, false, 0.02f);
        Assert.AreEqual(-10f, rb.linearVelocity.z, 0.001f);
    }

    [Test]
    public void PlayerMeleeCombat_ComboAdvancesWraps_AndResetsAfterDelay()
    {
        GameObject go = CreateTestObject("TestPlayerMelee");
        PlayerAnimatorController anim = go.AddComponent<PlayerAnimatorController>();
        anim.Initialize();
        PlayerMeleeCombat melee = go.AddComponent<PlayerMeleeCombat>();
        melee.comboResetDelay = 0.8f;
        melee.normalAttackCombo = new PlayerMeleeCombat.ComboStep[3];

        bool req = true;
        melee.FixedTickMelee(req, () => req = false, Vector3.forward, _ => null, anim, 1.0f);
        Assert.AreEqual(1, anim.meleeAttackStage);
        Assert.AreEqual(1, melee.CurrentComboIndex);
        Assert.IsFalse(req);

        req = true;
        melee.FixedTickMelee(req, () => req = false, Vector3.forward, _ => null, anim, 1.2f);
        Assert.AreEqual(2, anim.meleeAttackStage);
        Assert.AreEqual(2, melee.CurrentComboIndex);

        req = true;
        melee.FixedTickMelee(req, () => req = false, Vector3.forward, _ => null, anim, 1.4f);
        Assert.AreEqual(3, anim.meleeAttackStage);
        Assert.AreEqual(0, melee.CurrentComboIndex);

        // Advance once, then exceed comboResetDelay
        req = true;
        melee.FixedTickMelee(req, () => req = false, Vector3.forward, _ => null, anim, 1.5f);
        Assert.AreEqual(1, melee.CurrentComboIndex);
        melee.TickComboReset(3.0f, 1.5f);
        Assert.AreEqual(0, melee.CurrentComboIndex);
    }

    [Test]
    public void PlayerRangedCombat_ChargeProgress_CancelOnDash_AndCameraZoomSnapback()
    {
        GameObject go = CreateTestObject("TestPlayerRanged");
        PlayerAnimatorController anim = go.AddComponent<PlayerAnimatorController>();
        anim.Initialize();
        PlayerRangedCombat ranged = go.AddComponent<PlayerRangedCombat>();
        ranged.chargedAttackDuration = 1.0f;
        ranged.cameraZoomInSpeed = 8f;
        ranged.Initialize();

        // Start charging at t = 1.0
        ranged.TickRanged(true, true, true, go.transform.position + Vector3.forward * 5f, 1.0f, 0.016f, anim);
        Assert.IsTrue(ranged.IsAimingRanged);
        Assert.IsTrue(anim.isChargingAttack);

        // Half-charged at t = 1.5
        ranged.TickRanged(true, false, true, go.transform.position + Vector3.forward * 5f, 1.5f, 0.016f, anim);
        Assert.AreEqual(0.5f, ranged.CurrentZoomPercent, 0.001f);

        // Cancel on dash
        ranged.CancelAiming(anim, "Dash cancel");
        Assert.IsFalse(ranged.IsAimingRanged);
        Assert.IsFalse(anim.isChargingAttack);

        // Snapback zoom eases back towards 0
        ranged.TickRanged(true, false, false, go.transform.position + Vector3.forward * 5f, 1.6f, 0.5f, anim);
        Assert.AreEqual(0f, ranged.CurrentZoomPercent, 0.001f);
    }

    [Test]
    public void PlayerAnimatorController_StateTransitions_AndLateTickResetsChargeRelease()
    {
        GameObject go = CreateTestObject("TestPlayerAnim");
        PlayerAnimatorController anim = go.AddComponent<PlayerAnimatorController>();
        anim.Initialize();

        anim.SetWalking(true);
        Assert.IsTrue(anim.isWalking);
        anim.SetDashing(true);
        Assert.IsTrue(anim.isDashing);

        anim.StartMeleeStage(2);
        Assert.IsTrue(anim.isMeleeAttack);
        Assert.IsTrue(anim.isMeleeAttack2);
        Assert.AreEqual(2, anim.meleeAttackStage);
        anim.EndMeleeAttack();
        Assert.IsFalse(anim.isMeleeAttack);
        Assert.AreEqual(0, anim.meleeAttackStage);

        anim.TriggerChargeAttackRelease();
        Assert.IsTrue(anim.chargeAttackRelease);
        anim.LateTick();
        Assert.IsFalse(anim.chargeAttackRelease);
    }

    [Test]
    public void PlayerPrefab_AllDecoupledComponentsAndReferencesAreWired()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        Assert.IsNotNull(prefab, "Player.prefab must exist");

        Player player = prefab.GetComponent<Player>();
        PlayerInputHandler input = prefab.GetComponent<PlayerInputHandler>();
        PlayerGroundSuspension susp = prefab.GetComponent<PlayerGroundSuspension>();
        PlayerMovement movement = prefab.GetComponent<PlayerMovement>();
        PlayerDash dash = prefab.GetComponent<PlayerDash>();
        PlayerAutoTargeting targeting = prefab.GetComponent<PlayerAutoTargeting>();
        PlayerMeleeCombat melee = prefab.GetComponent<PlayerMeleeCombat>();
        PlayerRangedCombat ranged = prefab.GetComponent<PlayerRangedCombat>();
        PlayerHealth health = prefab.GetComponent<PlayerHealth>();
        PlayerAnimatorController animCtrl = prefab.GetComponent<PlayerAnimatorController>();

        Assert.IsNotNull(player);
        Assert.IsNotNull(input);
        Assert.IsNotNull(susp);
        Assert.IsNotNull(movement);
        Assert.IsNotNull(dash);
        Assert.IsNotNull(targeting);
        Assert.IsNotNull(melee);
        Assert.IsNotNull(ranged);
        Assert.IsNotNull(health);
        Assert.IsNotNull(animCtrl);

        Assert.IsNotNull(player.rb);
        Assert.IsNotNull(movement.rb);
        Assert.IsNotNull(dash.rb);
        Assert.IsNotNull(susp.rb);
        Assert.IsNotNull(health.rb);
        Assert.IsNotNull(animCtrl.animator);

        Assert.IsNotNull(melee.spawnPoint, "PlayerMeleeCombat.spawnPoint must be wired");
        Assert.IsNotNull(melee.normalAttackCombo);
        Assert.AreEqual(3, melee.normalAttackCombo.Length);
        Assert.IsNotNull(melee.normalAttackCombo[0].prefabsToSpawn[0]);
        Assert.IsNotNull(melee.normalAttackCombo[1].prefabsToSpawn[0]);
        Assert.AreEqual(2, melee.normalAttackCombo[2].prefabsToSpawn.Length);

        Assert.IsNotNull(ranged.rangedAttackPrefab, "PlayerRangedCombat.rangedAttackPrefab must be wired");
        Assert.IsNotNull(ranged.spawnPoint, "PlayerRangedCombat.spawnPoint must be wired");
        Assert.IsNotNull(ranged.aimLineRenderer, "PlayerRangedCombat.aimLineRenderer must be wired");
        Assert.AreEqual(100f, health.maxHealth);
        Assert.AreEqual(10f, movement.maxSpeed);
        Assert.AreEqual(35f, dash.dashForce);
    }
}
