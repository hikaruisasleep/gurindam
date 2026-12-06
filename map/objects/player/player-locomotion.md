---
type: object
cluster: player
universe: live
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
entity: Assets/Scripts/Player/PlayerMovement.cs
description: Camera-relative movement, dash charges/phasing, and spring ground suspension
---

# Player Locomotion (`PlayerMovement`, `PlayerDash`, `PlayerGroundSuspension`)

Handles camera-relative horizontal velocity (`PlayerMovement`), impulse dashing with invincibility and layer phasing (`PlayerDash`), and virtual spring stair/slope suspension (`PlayerGroundSuspension`).

## Why this shape

Using a spring-suspended `CapsuleCollider` (elevated by `stepClearance`) avoids physical snagging on stairs/slopes while keeping `Rigidbody` velocity responsive for dash-cancels and knockback.

## Shape

- `PlayerMovement`: computes camera-relative XZ input, applies acceleration/deceleration, supports dash-cancel when input opposes velocity (`alignment < -0.7f`), and suppresses rotation during active melee `Hurtbox` or ranged aiming.
- `PlayerDash`: manages `dashForce`, `dashCooldown`, `dashInvincibilityDuration` (formerly `dashDuration`), optional `doubleDash`, and toggles `Physics.IgnoreLayerCollision` against `enemyLayer` and `ObjectPhasingLayer`.
- `PlayerGroundSuspension`: `SphereCast` downward with lookahead to apply critically damped spring force, stair climb/descend assist, and extra `airborneGravityMultiplier`.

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
- Tests: [PlayerRefactorTests.cs](../../../Assets/Editor/Tests/PlayerRefactorTests.cs)
