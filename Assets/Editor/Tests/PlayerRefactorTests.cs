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
    public void PlayerDash_BlowbackBonusDash_AllowsDashOnCooldown_AndClearsOnUseOrClear()
    {
        GameObject go = CreateTestObject("TestPlayerDashBlowbackBonus");
        go.AddComponent<Rigidbody>();
        PlayerDash dash = go.AddComponent<PlayerDash>();
        dash.doubleDash = false;
        dash.dashCooldown = 1.0f;
        dash.Initialize();

        // Spend normal dash so cooldown is active
        dash.TickCooldowns(5f);
        Assert.IsTrue(dash.TryExecuteDash(true, true, Vector3.forward, 5f));
        dash.TickCooldowns(5.2f);
        Assert.IsFalse(dash.TryExecuteDash(true, true, Vector3.forward, 5.2f));
        Assert.AreEqual(1, dash.DashesUsed);

        // Grant secret blowback dash -> succeeds during cooldown, consumes bonus, keeps normal cooldown intact
        dash.GrantBlowbackBonusDash();
        Assert.IsTrue(dash.HasBlowbackBonusDash);
        Assert.IsTrue(dash.TryExecuteDash(true, true, Vector3.forward, 5.3f));
        Assert.IsFalse(dash.HasBlowbackBonusDash);
        Assert.AreEqual(1, dash.DashesUsed);

        // Next dash while still on cooldown is blocked again
        dash.TickCooldowns(5.4f);
        Assert.IsFalse(dash.TryExecuteDash(true, true, Vector3.forward, 5.4f));

        // Granting then clearing (e.g. end of Grounded -> Getup) removes unused bonus dash
        dash.GrantBlowbackBonusDash();
        Assert.IsTrue(dash.HasBlowbackBonusDash);
        dash.ClearBlowbackBonusDash();
        Assert.IsFalse(dash.HasBlowbackBonusDash);
        Assert.IsFalse(dash.TryExecuteDash(true, true, Vector3.forward, 5.5f));
    }

    [Test]
    public void PlayerDash_SecondWind_AllowsInstantDoubleDashWithoutWaitingForCooldown()
    {
        GameObject mgrGo = CreateTestObject("TestBoonManagerSecondWind");
        var boonMgr = mgrGo.AddComponent<Gurindam.Boons.BoonManager>();
        var awakeMethod = typeof(Gurindam.Boons.BoonManager).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        awakeMethod.Invoke(boonMgr, null);

        var secondWind = AssetDatabase.LoadAssetAtPath<Gurindam.Boons.BoonDefinition>("Assets/ScriptableObjects/Boons/Boon_Cempaka_ExtraDashCharge.asset");
        Assert.IsNotNull(secondWind);
        Assert.AreEqual(Gurindam.Boons.BoonId.Cempaka_ExtraDashCharge, secondWind.BoonId);

        GameObject go = CreateTestObject("TestPlayerDashSecondWind");
        go.AddComponent<Rigidbody>();
        PlayerDash dash = go.AddComponent<PlayerDash>();
        dash.doubleDash = false;
        dash.dashCooldown = 1.0f;
        dash.Initialize();

        boonMgr.GrantBoon(secondWind);
        Assert.AreEqual(1, Gurindam.Boons.BoonStatModifiers.GetExtraDashCharges());

        // Two dashes 0.05s apart execute immediately without waiting for dashCooldown
        dash.TickCooldowns(5.0f);
        Assert.IsTrue(dash.TryExecuteDash(true, true, Vector3.forward, 5.0f));
        dash.TickCooldowns(5.05f);
        Assert.IsTrue(dash.TryExecuteDash(true, true, Vector3.forward, 5.05f));

        // Third dash is blocked until cooldown finishes
        dash.TickCooldowns(5.2f);
        Assert.IsFalse(dash.TryExecuteDash(true, true, Vector3.forward, 5.2f));

        // After full cooldown, instant double-dash is available again
        dash.TickCooldowns(6.1f);
        Assert.IsTrue(dash.TryExecuteDash(true, true, Vector3.forward, 6.1f));
        dash.TickCooldowns(6.15f);
        Assert.IsTrue(dash.TryExecuteDash(true, true, Vector3.forward, 6.15f));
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
        Assert.IsTrue(prefab.CompareTag("Player"), "Player.prefab must be tagged Player");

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
        PlayerBlowback blowback = prefab.GetComponent<PlayerBlowback>();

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
        Assert.IsNotNull(blowback);

        Assert.IsNotNull(player.rb);
        Assert.IsNotNull(movement.rb);
        Assert.IsNotNull(dash.rb);
        Assert.IsNotNull(susp.rb);
        Assert.IsNotNull(health.rb);
        Assert.IsNotNull(blowback.rb);
        Assert.IsNotNull(animCtrl.animator);

        Assert.IsNotNull(melee.spawnPoint, "PlayerMeleeCombat.spawnPoint must be wired");
        Assert.IsNotNull(melee.normalAttackCombo);
        Assert.Greater(melee.normalAttackCombo.Length, 0, "PlayerMeleeCombat.normalAttackCombo must have at least one step");
        for (int i = 0; i < melee.normalAttackCombo.Length; i++)
        {
            var step = melee.normalAttackCombo[i];
            Assert.IsNotNull(step.prefabsToSpawn, $"Combo step {i} prefabsToSpawn must not be null");
            Assert.Greater(step.prefabsToSpawn.Length, 0, $"Combo step {i} must spawn at least one prefab");
            for (int j = 0; j < step.prefabsToSpawn.Length; j++)
            {
                Assert.IsNotNull(step.prefabsToSpawn[j], $"Combo step {i} prefab[{j}] must not be null");
            }
        }

        Assert.IsNotNull(ranged.rangedAttackPrefab, "PlayerRangedCombat.rangedAttackPrefab must be wired");
        Assert.IsNotNull(ranged.spawnPoint, "PlayerRangedCombat.spawnPoint must be wired");
        Assert.IsNotNull(ranged.aimLineRenderer, "PlayerRangedCombat.aimLineRenderer must be wired");
        Assert.Greater(health.maxHealth, 0f, "PlayerHealth.maxHealth must be positive");
        Assert.GreaterOrEqual(health.iframeDuration, 0f, "PlayerHealth.iframeDuration must be non-negative");
        Assert.Greater(movement.maxSpeed, 0f, "PlayerMovement.maxSpeed must be positive");
        Assert.Greater(dash.dashForce, 0f, "PlayerDash.dashForce must be positive");
        Assert.GreaterOrEqual(dash.dashInvincibilityDuration, 0f, "PlayerDash.dashInvincibilityDuration must be non-negative");
        Assert.GreaterOrEqual(dash.dashCooldown, 0f, "PlayerDash.dashCooldown must be non-negative");
        Assert.Greater(blowback.blowbackDamageThreshold, 0f, "PlayerBlowback.blowbackDamageThreshold must be positive");
        Assert.Greater(blowback.damageAccumulationWindow, 0f, "PlayerBlowback.damageAccumulationWindow must be positive");
    }

    [Test]
    public void PlayerBlowback_ThreeStages_Launch_Grounded_Getup_ThenReturnsToNone()
    {
        GameObject go = CreateTestObject("TestPlayerBlowbackStages");
        Rigidbody rb = go.AddComponent<Rigidbody>();
        PlayerBlowback blowback = go.AddComponent<PlayerBlowback>();
        blowback.minLaunchAirTime = 0.1f;
        blowback.groundedDuration = 0.4f;
        blowback.getupDuration = 0.25f;
        blowback.Initialize();

        var stages = new List<PlayerBlowbackState>();
        blowback.OnStateChanged += s => stages.Add(s);

        blowback.TriggerBlowback(Vector3.forward, 12f);
        Assert.AreEqual(PlayerBlowbackState.Launch, blowback.CurrentState);
        Assert.IsTrue(blowback.IsInvulnerable);
        Assert.Greater(rb.linearVelocity.y, 0f);
        Assert.Greater(rb.linearVelocity.z, 0f);

        // Still airborne while vy > 0.5
        blowback.FixedTick(0.06f, false, false, Vector3.zero, 1.0f, null);
        Assert.AreEqual(PlayerBlowbackState.Launch, blowback.CurrentState);

        // Simulate falling and touching ground after minLaunchAirTime
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, -1f, rb.linearVelocity.z);
        blowback.FixedTick(0.06f, true, false, Vector3.zero, 1.1f, null);
        Assert.AreEqual(PlayerBlowbackState.Grounded, blowback.CurrentState);
        Assert.IsTrue(blowback.IsInvulnerable);

        // Advance through Grounded -> Getup
        blowback.FixedTick(0.45f, true, false, Vector3.zero, 1.6f, null);
        Assert.AreEqual(PlayerBlowbackState.Getup, blowback.CurrentState);
        Assert.IsTrue(blowback.IsInvulnerable);

        // Advance through Getup -> None
        blowback.FixedTick(0.30f, true, false, Vector3.zero, 1.9f, null);
        Assert.AreEqual(PlayerBlowbackState.None, blowback.CurrentState);
        Assert.IsFalse(blowback.IsActive);
        Assert.IsFalse(blowback.IsInvulnerable);

        CollectionAssert.AreEqual(
            new[]
            {
                PlayerBlowbackState.Launch,
                PlayerBlowbackState.Grounded,
                PlayerBlowbackState.Getup,
                PlayerBlowbackState.None
            },
            stages);
    }

    [Test]
    public void PlayerBlowback_DashUkemi_PreGroundWindow_BypassesGroundedAndGetup()
    {
        GameObject go = CreateTestObject("TestPlayerUkemiPre");
        Rigidbody rb = go.AddComponent<Rigidbody>();
        PlayerBlowback blowback = go.AddComponent<PlayerBlowback>();
        blowback.minLaunchAirTime = 0.1f;
        blowback.ukemiPreGroundWindow = 0.15f;
        blowback.Initialize();

        int ukemiCount = 0;
        Vector3 ukemiDir = Vector3.zero;
        blowback.OnUkemiTriggered += () => ukemiCount++;

        blowback.TriggerBlowback(Vector3.forward, 10f);

        // Airborne past minLaunchAirTime, press dash just before landing (t = 1.05s)
        rb.linearVelocity = new Vector3(0f, 1f, 10f);
        bool triggeredMidAir = blowback.FixedTick(0.15f, false, true, Vector3.right, 1.05f, dir => ukemiDir = dir);
        Assert.IsFalse(triggeredMidAir);
        Assert.AreEqual(PlayerBlowbackState.Launch, blowback.CurrentState);

        // Land within ukemiPreGroundWindow (t = 1.15s, diff = 0.10s <= 0.15s) -> instant Ukemi!
        rb.linearVelocity = new Vector3(0f, -1f, 10f);
        bool triggeredOnLand = blowback.FixedTick(0.10f, true, false, Vector3.right, 1.15f, dir => ukemiDir = dir);
        Assert.IsTrue(triggeredOnLand);
        Assert.AreEqual(1, ukemiCount);
        Assert.AreEqual(PlayerBlowbackState.None, blowback.CurrentState);
        Assert.AreEqual(Vector3.right, ukemiDir);
    }

    [Test]
    public void PlayerBlowback_DashUkemi_PostGroundWindow_BypassesGroundedAndGetup()
    {
        GameObject go = CreateTestObject("TestPlayerUkemiPost");
        Rigidbody rb = go.AddComponent<Rigidbody>();
        PlayerBlowback blowback = go.AddComponent<PlayerBlowback>();
        blowback.minLaunchAirTime = 0.1f;
        blowback.ukemiPostGroundWindow = 0.15f;
        blowback.Initialize();

        int ukemiCount = 0;
        Vector3 ukemiDir = Vector3.zero;
        blowback.OnUkemiTriggered += () => ukemiCount++;

        blowback.TriggerBlowback(Vector3.forward, 10f);
        rb.linearVelocity = new Vector3(0f, -1f, 10f);
        blowback.FixedTick(0.15f, true, false, Vector3.zero, 1.0f, null);
        Assert.AreEqual(PlayerBlowbackState.Grounded, blowback.CurrentState);

        // Press dash within ukemiPostGroundWindow (0.08s <= 0.15s)
        bool triggered = blowback.FixedTick(0.08f, true, true, Vector3.back, 1.08f, dir => ukemiDir = dir);
        Assert.IsTrue(triggered);
        Assert.AreEqual(1, ukemiCount);
        Assert.AreEqual(PlayerBlowbackState.None, blowback.CurrentState);
        Assert.AreEqual(Vector3.back, ukemiDir);
    }

    [Test]
    public void PlayerBlowback_DashPressedTooEarlyOrTooLate_DoesNotTriggerUkemi()
    {
        GameObject go = CreateTestObject("TestPlayerUkemiMissed");
        Rigidbody rb = go.AddComponent<Rigidbody>();
        PlayerBlowback blowback = go.AddComponent<PlayerBlowback>();
        blowback.minLaunchAirTime = 0.1f;
        blowback.ukemiPreGroundWindow = 0.15f;
        blowback.ukemiPostGroundWindow = 0.15f;
        blowback.groundedDuration = 0.6f;
        blowback.Initialize();

        int ukemiCount = 0;
        blowback.OnUkemiTriggered += () => ukemiCount++;

        blowback.TriggerBlowback(Vector3.forward, 10f);

        // Pressed too early (before minLaunchAirTime) -> ignored
        blowback.FixedTick(0.05f, false, true, Vector3.right, 1.0f, null);

        // Land without valid pre-ground buffer -> enters Grounded
        rb.linearVelocity = new Vector3(0f, -1f, 10f);
        blowback.FixedTick(0.10f, true, false, Vector3.right, 1.1f, null);
        Assert.AreEqual(PlayerBlowbackState.Grounded, blowback.CurrentState);

        // Press dash too late (after ukemiPostGroundWindow = 0.15s) -> no Ukemi
        bool triggered = blowback.FixedTick(0.25f, true, true, Vector3.right, 1.35f, null);
        Assert.IsFalse(triggered);
        Assert.AreEqual(0, ukemiCount);
        Assert.AreEqual(PlayerBlowbackState.Grounded, blowback.CurrentState);
    }

    [Test]
    public void PlayerHealth_NonLethalKnockback_RoutesToBlowbackCallback_LethalDoesNot()
    {
        GameObject go = CreateTestObject("TestPlayerHealthBlowback");
        PlayerHealth health = go.AddComponent<PlayerHealth>();
        health.maxHealth = 100f;
        health.iframeDuration = 0f;

        int blowbackCalls = 0;
        DamageInfo lastBlowback = default;
        health.Initialize(() => false, null, info =>
        {
            blowbackCalls++;
            lastBlowback = info;
        });

        // Non-lethal hit with knockback triggers blowback callback
        health.TakeDamage(new DamageInfo { damage = 20f, knockbackForce = 15f, hitDirection = Vector3.left });
        Assert.AreEqual(1, blowbackCalls);
        Assert.AreEqual(15f, lastBlowback.knockbackForce, 0.001f);

        // Lethal hit does NOT trigger blowback callback
        health.TakeDamage(new DamageInfo { damage = 200f, knockbackForce = 20f, hitDirection = Vector3.left });
        Assert.AreEqual(1, blowbackCalls);
        Assert.AreEqual(0f, health.CurrentHealth, 0.001f);
    }

    [Test]
    public void PlayerBlowback_MajorHitAboveThreshold_TriggersImmediateBlowback()
    {
        GameObject go = CreateTestObject("TestMajorHit");
        Rigidbody rb = go.AddComponent<Rigidbody>();
        PlayerBlowback blowback = go.AddComponent<PlayerBlowback>();
        blowback.blowbackDamageThreshold = 20f;
        blowback.Initialize();

        PlayerHitReaction reaction = blowback.EvaluateDamageHit(20f, Vector3.forward, 12f, 1.0f);

        Assert.AreEqual(PlayerHitReaction.MajorBlowback, reaction);
        Assert.AreEqual(PlayerBlowbackState.Launch, blowback.CurrentState);
        Assert.AreEqual(0f, blowback.AccumulatedMinorDamage, 0.001f);
        Assert.Greater(rb.linearVelocity.y, 0f);
    }

    [Test]
    public void PlayerBlowback_MinorHitBelowThreshold_AppliesKnockbackOnlyWithoutLaunch()
    {
        GameObject go = CreateTestObject("TestMinorHit");
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.useGravity = false;
        PlayerBlowback blowback = go.AddComponent<PlayerBlowback>();
        blowback.blowbackDamageThreshold = 20f;
        blowback.Initialize();

        int evalCount = 0;
        PlayerHitReaction evalReaction = PlayerHitReaction.None;
        float evalDamage = 0f;
        float evalAccum = 0f;
        blowback.OnHitEvaluated += (r, d, a) =>
        {
            evalCount++;
            evalReaction = r;
            evalDamage = d;
            evalAccum = a;
        };

        PlayerHitReaction reaction = blowback.EvaluateDamageHit(10f, Vector3.forward, 8f, 1.0f);

        SimulationMode prevMode = Physics.simulationMode;
        try
        {
            Physics.simulationMode = SimulationMode.Script;
            Physics.Simulate(Time.fixedDeltaTime);
        }
        finally
        {
            Physics.simulationMode = prevMode;
        }

        Assert.AreEqual(1, evalCount);
        Assert.AreEqual(PlayerHitReaction.MinorKnockback, evalReaction);
        Assert.AreEqual(10f, evalDamage, 0.001f);
        Assert.AreEqual(10f, evalAccum, 0.001f);

        Assert.AreEqual(PlayerHitReaction.MinorKnockback, reaction);
        Assert.AreEqual(PlayerBlowbackState.None, blowback.CurrentState);
        Assert.IsFalse(blowback.IsActive);
        Assert.IsFalse(blowback.IsInvulnerable);
        Assert.AreEqual(10f, blowback.AccumulatedMinorDamage, 0.001f);
        Assert.AreEqual(0f, rb.linearVelocity.x, 0.001f);
        Assert.AreEqual(0f, rb.linearVelocity.y, 0.001f);
        Assert.Greater(rb.linearVelocity.z, 0f);
    }

    [Test]
    public void PlayerBlowback_ConsecutiveMinorHitsWithinWindow_TriggerAccumulatedBlowback()
    {
        GameObject go = CreateTestObject("TestAccumulatedBlowback");
        Rigidbody rb = go.AddComponent<Rigidbody>();
        PlayerBlowback blowback = go.AddComponent<PlayerBlowback>();
        blowback.blowbackDamageThreshold = 20f;
        blowback.damageAccumulationWindow = 4.5f;
        blowback.Initialize();

        PlayerHitReaction first = blowback.EvaluateDamageHit(10f, Vector3.forward, 6f, 0.0f);
        Assert.AreEqual(PlayerHitReaction.MinorKnockback, first);
        Assert.AreEqual(PlayerBlowbackState.None, blowback.CurrentState);
        Assert.AreEqual(10f, blowback.AccumulatedMinorDamage, 0.001f);

        PlayerHitReaction second = blowback.EvaluateDamageHit(10f, Vector3.forward, 6f, 2.0f);
        Assert.AreEqual(PlayerHitReaction.AccumulatedBlowback, second);
        Assert.AreEqual(PlayerBlowbackState.Launch, blowback.CurrentState);
        Assert.AreEqual(0f, blowback.AccumulatedMinorDamage, 0.001f);
        Assert.Greater(rb.linearVelocity.y, 0f);
    }

    [Test]
    public void PlayerBlowback_MinorHitsOutsideWindow_ExpireAndDoNotTriggerBlowback()
    {
        GameObject go = CreateTestObject("TestExpiredMinorHits");
        Rigidbody rb = go.AddComponent<Rigidbody>();
        PlayerBlowback blowback = go.AddComponent<PlayerBlowback>();
        blowback.blowbackDamageThreshold = 20f;
        blowback.damageAccumulationWindow = 4.5f;
        blowback.Initialize();

        PlayerHitReaction first = blowback.EvaluateDamageHit(10f, Vector3.forward, 6f, 0.0f);
        Assert.AreEqual(PlayerHitReaction.MinorKnockback, first);
        Assert.AreEqual(10f, blowback.AccumulatedMinorDamage, 0.001f);

        // Second hit at t=5.0s (> 4.5s window) expires the first hit
        PlayerHitReaction second = blowback.EvaluateDamageHit(10f, Vector3.forward, 6f, 5.0f);
        Assert.AreEqual(PlayerHitReaction.MinorKnockback, second);
        Assert.AreEqual(PlayerBlowbackState.None, blowback.CurrentState);
        Assert.AreEqual(10f, blowback.AccumulatedMinorDamage, 0.001f);
        Assert.AreEqual(0f, rb.linearVelocity.y, 0.001f);
    }
}
