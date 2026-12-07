---
type: object
cluster: player
universe: live
status: verified
verified_date: 2026-12-07
verified_ref: refactor/cindaku-boss
entity: Assets/Scripts/Player/PlayerMovement.cs
description: Camera-relative movement, dash charges/phasing, 3-stage blowback with Dash Ukemi, and spring ground suspension
---

# Player Locomotion (`PlayerMovement`, `PlayerDash`, `PlayerGroundSuspension`, `PlayerBlowback`)

Handles camera-relative horizontal velocity (`PlayerMovement`), impulse dashing with invincibility and layer phasing (`PlayerDash`), virtual spring stair/slope suspension (`PlayerGroundSuspension`), and 3-stage blowback + Dash Ukemi tech (`PlayerBlowback`).

## Why this shape

Using a spring-suspended `CapsuleCollider` (elevated by `stepClearance`) avoids physical snagging on stairs/slopes while keeping `Rigidbody` velocity responsive for dash-cancels and knockback.

## Shape

- `PlayerMovement`: computes camera-relative XZ input, applies acceleration/deceleration, supports dash-cancel when input opposes velocity (`alignment < -0.7f`), and suppresses rotation during active melee `Hurtbox` or ranged aiming.
- `PlayerDash`: manages `dashForce`, `dashCooldown`, `dashInvincibilityDuration` (formerly `dashDuration`), optional `doubleDash`, `ExecuteUkemiDash(...)` for immediate Ukemi recovery, and toggles `Physics.IgnoreLayerCollision` against `enemyLayer` and `ObjectPhasingLayer`.
- `PlayerGroundSuspension`: `SphereCast` downward with lookahead to update `IsGrounded`, apply critically damped spring force (suppressed during `PlayerBlowback.IsLaunching`), stair climb/descend assist, and extra `airborneGravityMultiplier`.
- `PlayerBlowback`: 3-stage blowback (`Launch` → `Grounded` → `Getup` → `None`) with `IsInvulnerable` during `Launch`/`Grounded` and **Dash Ukemi** (`ukemiPreGroundWindow` / `ukemiPostGroundWindow` = `0.15s`) that bypasses `Grounded` and `Getup` on a well-timed dash press. Also evaluates `EvaluateDamageHit` against `blowbackDamageThreshold` (`20f`) and `damageAccumulationWindow` (`4.5s`): major hits (`>= threshold`) trigger immediate blowback, while minor hits (`< threshold`) apply horizontal `MinorKnockback` and accumulate within the rolling window to trigger `AccumulatedBlowback` once the threshold is reached.

Citations: `Assets/Scripts/Player/PlayerMovement.cs:6-109`, `Assets/Scripts/Player/PlayerDash.cs:7-113`, `Assets/Scripts/Player/PlayerGroundSuspension.cs:6-113`

## Connected to

- **owns:** none
- **owned-by:** [player-facade.md](player-facade.md)
- **joins:** [player-health-death.md](player-health-death.md) (`dash.IsDashActive` supplies dash invincibility check), [player-combat.md](player-combat.md) (`IsAimingRanged` & `HasActiveHurtbox` constrain speed/rotation)
- **looks-like-but-is-not:** `Player.cs` (orchestrates `FixedTickMovement` / `FixedTickSuspension`, does not compute physics)

## If you change this

- **Hits:** [player-facade.md](player-facade.md), [player-health-death.md](player-health-death.md), `Player.prefab` physics/layer settings
- **Does not hit:** [cindaku-health.md](../boss-cindaku/cindaku-health.md), [save-system.md](../progression-flow/save-system.md)

## Surfaces

| Surface | Role |
|---|---|
| `Player.FixedUpdate` | Drives `FixedTickSuspension`, `UpdateCollisionPhasing`, `FixedTickMovement`, `TryExecuteDash` |
| `PlayerRefactorTests.cs` | EditMode tests for dash/movement/suspension |

## See

- Source: [PlayerMovement.cs](../../../Assets/Scripts/Player/PlayerMovement.cs)
- Source: [PlayerDash.cs](../../../Assets/Scripts/Player/PlayerDash.cs)
- Source: [PlayerGroundSuspension.cs](../../../Assets/Scripts/Player/PlayerGroundSuspension.cs)
- Source: [PlayerBlowback.cs](../../../Assets/Scripts/Player/PlayerBlowback.cs)
- Tests: [PlayerRefactorTests.cs](../../../Assets/Editor/Tests/PlayerRefactorTests.cs)
