---
type: object
cluster: boss-cindaku
universe: live
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
entity: Assets/Scripts/Boss/Cindaku/CindakuStateMachine.cs
description: Cindaku state enum, stagger timer, two-stage retreat, and Ancestral Repulse wake-up
---

# Cindaku State Machine (`CindakuStateMachine`, `CindakuState`)

Drives Cindaku's high-level state (`Neutral`, `NeutralAttack`, `Staggered`, `Dead`), two-stage stagger movement, wake-up warning (`T - 1.2s`), and `Ancestral Repulse` knockback on recovery.

## Why this shape

Centralizing `Staggered` timing and `IsParryableWindowActive` in one state machine lets `CindakuHealth` and all three phase sequencers pause/resume attacks cleanly without duplicating stagger timers.

## Shape

- `[RequireComponent(typeof(CindakuHealth))]`.
- `TriggerParryStagger()` resets `staggerElapsed`, triggers `health.TriggerBlink()`, and enters `CindakuState.Staggered`.
- `UpdateStaggeredState()`: stationary for `stationaryDuration` (4s), then translates away from `playerTransform` at `retreatSpeed`; fires `OnWakeUpWarning` at `remaining <= 1.2s`; at `remaining <= 0` spawns unparryable `ancestralRepulsePrefab` and returns to `Neutral`.
- Clamps `transform.position.y >= minFloorY` from `GameObject.Find("Spawner")` in `LateUpdate()`.

Citations: `Assets/Scripts/Boss/Cindaku/CindakuStateMachine.cs:6-150`

## Connected to

- **owns:** `CindakuState`, `IsParryableWindowActive`
- **owned-by:** Cindaku boss GameObject
- **joins:** [cindaku-health.md](cindaku-health.md) (`OnNotchReached`, `OnDeath`, `IsStaggered`), [cindaku-phases.md](cindaku-phases.md) (`OnStateChanged`), [boss-attack-hitbox.md](boss-attack-hitbox.md) (`ancestralRepulsePrefab`)
- **looks-like-but-is-not:** `CindakuPhaseController` (manages phase transitions 1→2→3→Standoff, not per-frame stagger state)

## If you change this

- **Hits:** [cindaku-health.md](cindaku-health.md), [cindaku-phases.md](cindaku-phases.md), [damage-and-stagger.md](../../processes/damage-and-stagger.md)
- **Does not hit:** [enemy.md](../combat/enemy.md), [save-system.md](../progression-flow/save-system.md)

## Surfaces

| Surface | Role |
|---|---|
| `CindakuHealth`, `CindakuPhase1/2/3Sequencer`, `TelegraphHitboxSpawner` | Read/write `CurrentState`, `IsParryableWindowActive`, `OnStateChanged` |

## See

- Source: [CindakuStateMachine.cs](../../../Assets/Scripts/Boss/Cindaku/CindakuStateMachine.cs)
