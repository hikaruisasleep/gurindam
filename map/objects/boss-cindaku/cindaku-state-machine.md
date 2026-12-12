---
type: object
cluster: boss-cindaku
universe: live
status: verified
verified_date: 2026-12-07
verified_ref: feat/enemy-ai-spawner-boss
entity: Assets/Scripts/Boss/Cindaku/CindakuStateMachine.cs
description: Cindaku state enum, deterministic stagger timer, two-stage retreat, and wake-up repulse timing
---

# Cindaku State Machine (`CindakuStateMachine`, `CindakuState`)

Drives Cindaku's high-level state (`Neutral`, `NeutralAttack`, `Staggered`, `PhaseTransition`, `Dead`), two-stage stagger movement, wake-up warning (`T - 1.2s`), and `OnWakeUpRepulseReady` recovery.

## Why this shape

`CindakuStateMachine` is a pure deterministic FSM ticked by `CindakuBoss.Tick(dt)`. This removes `Update()` and coroutine race conditions, removes `GameObject.Find("Spawner")` coupling, and makes stagger and wake-up transitions 100% EditMode-testable.

## Shape

- `CindakuEnums.cs`: `CindakuState` (`Neutral`, `NeutralAttack`, `Staggered`, `PhaseTransition`, `Dead`), `CindakuPhase` (`Inactive`, `Phase1`, `Phase2`, `Phase3`, `FinalStandoff`, `Defeated`), `TelegraphShape`.
- `TriggerParryStagger(float? durationOverride = null)` resets `staggerElapsed`, clears `wakeUpWarningTriggered`, and enters `CindakuState.Staggered`.
- `ForceWakeUpSequence()` fast-forwards `staggerElapsed` to `activeStaggerDuration - wakeUpWarningLeadTime` and raises `OnWakeUpWarning`.
- `Tick(dt, bossTransform, playerPosition, hasPlayer)` holds position for `stationaryDuration` (4s), then moves away from `playerPosition` at `retreatSpeed`. It fires `OnWakeUpWarning` at `remaining <= 1.2s`, then fires `OnWakeUpRepulseReady` at `remaining <= 0` and returns to `Neutral` (if still `Staggered`).

Citations: `Assets/Scripts/Boss/Cindaku/CindakuEnums.cs:3-29`, `Assets/Scripts/Boss/Cindaku/CindakuStateMachine.cs:10-143`

## Connected to

- **owns:** `CindakuState`, `IsParryableWindowActive`
- **owned-by:** `CindakuBoss` on `/Cindaku_Greybox`
- **joins:** [cindaku-health.md](cindaku-health.md), [cindaku-phases.md](cindaku-phases.md), [boss-attack-hitbox.md](boss-attack-hitbox.md)
- **looks-like-but-is-not:** `CindakuBoss` (drives phase progression, attacks, and `PhaseTransition` health restore)

## If you change this

- **Hits:** [cindaku-health.md](cindaku-health.md), [cindaku-phases.md](cindaku-phases.md), [damage-and-stagger.md](../../processes/damage-and-stagger.md)
- **Does not hit:** [enemy.md](../combat/enemy.md), [save-system.md](../progression-flow/save-system.md)

## Surfaces

| Surface | Role |
|---|---|
| `CindakuBoss`, `TelegraphHitboxSpawner` | Read/write `CurrentState`, `SetParryWindowActive`, `OnStateChanged`, `OnWakeUpRepulseReady` |

## See

- Source: [CindakuStateMachine.cs](../../../Assets/Scripts/Boss/Cindaku/CindakuStateMachine.cs)
- Source: [CindakuEnums.cs](../../../Assets/Scripts/Boss/Cindaku/CindakuEnums.cs)
