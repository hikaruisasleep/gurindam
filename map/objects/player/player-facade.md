---
type: object
cluster: player
universe: live
status: verified
verified_date: 2026-12-07
verified_ref: refactor/cindaku-boss
entity: Assets/Scripts/Player.cs
description: Player coordinator facade, InputSystem polling, and Animator parameter driver
---

# Player Facade (`Player`, `PlayerInputHandler`, `PlayerAnimatorController`)

Thin coordinator (`Player`) that owns deterministic update order across modular `Player*` components, `InputSystem` action polling (`PlayerInputHandler`), and Animator parameter and event state (`PlayerAnimatorController`).

## Why this shape

Splitting input, locomotion, combat, health, and animation into sibling `MonoBehaviour`s while keeping `Player` as the single public facade preserves scene and prefab `IDamageable` and `UnityEvent` bindings without a monolithic script.

## Shape

- `Player`: initializes all modules in `Start()`, forwards `onHealthChanged` / `onTakeDamage` / `onDeath` from `PlayerHealth`, routes non-lethal knockback to `PlayerBlowback`, and ticks `Update` → `FixedUpdate` → `LateUpdate` in fixed order (halting normal movement and combat while `IsInBlowback`).
- `PlayerInputHandler`: binds `Move`, `Dash`, `Attack`, `AltAttack`, `Skill`, `Ultimate`, `Interact` via `InputSystem.actions`, buffers attack and dash inputs, and raycasts mouse aim onto the horizontal player plane.
- `PlayerAnimatorController`: caches `Animator` parameter hashes and exposes `isWalking`, `isDashing`, `isMeleeAttack1..3`, `isChargingAttack`, `chargeAttackRelease`, `meleeAttackStage`, `isBlowback`, `blowbackStage`, and `TriggerUkemi()`.

Citations: `Assets/Scripts/Player.cs:9-209`, `Assets/Scripts/Player/PlayerInputHandler.cs:7-120`, `Assets/Scripts/Player/PlayerAnimatorController.cs:8-160`

## Connected to

- **owns:** [player-locomotion.md](player-locomotion.md), [player-combat.md](player-combat.md), [player-health-death.md](player-health-death.md)
- **owned-by:** `Assets/Prefabs/Player.prefab`
- **joins:** [damage-contract.md](../combat/damage-contract.md) (`Player` implements `IDamageable` and delegates to `PlayerHealth.TakeDamage`)
- **looks-like-but-is-not:** `PlayerHealth` (both implement `IDamageable`; `Player` is the public facade, `PlayerHealth` owns HP and i-frames)

## If you change this

- **Hits:** [player-locomotion.md](player-locomotion.md), [player-combat.md](player-combat.md), [player-health-death.md](player-health-death.md), `Player.prefab` Inspector bindings
- **Does not hit:** [enemy-spawner.md](../combat/enemy-spawner.md), [save-system.md](../progression-flow/save-system.md)

## Surfaces

| Surface | Role |
|---|---|
| `Player.prefab` | Serializes modular component references and `UnityEvent`s |
| `PlayerHealthBar`, `DamageFeedbackEffects`, `Enemy`, `SceneDoor`, `SceneTeleporter` | Read `Player` events or detect `Player` in parent |

## See

- Source: [Player.cs](../../../Assets/Scripts/Player.cs)
- Source: [PlayerInputHandler.cs](../../../Assets/Scripts/Player/PlayerInputHandler.cs)
- Source: [PlayerAnimatorController.cs](../../../Assets/Scripts/Player/PlayerAnimatorController.cs)
- Prefab: [Player.prefab](../../../Assets/Prefabs/Player.prefab)
