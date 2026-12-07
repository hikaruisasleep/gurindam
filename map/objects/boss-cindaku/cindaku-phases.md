---
type: object
cluster: boss-cindaku
universe: live
status: verified
verified_date: 2026-12-07
verified_ref: refactor/cindaku-boss
entity: Assets/Scripts/Boss/Cindaku/CindakuBoss.cs
description: Unified CindakuBoss facade, arena context, visual feedback, and modular ICindakuAttack modules
---

# Cindaku Boss & Modular Attacks (`CindakuBoss`, `CindakuArenaContext`, `CindakuVisualFeedback`, `Attacks/*`)

Orchestrates Cindaku's progression across `Phase1` (`100%–65%`), `Phase2` (`65%–25%`, full bar restore), `Phase3` (`25%–5%`, full bar restore), and `FinalStandoff` (`5%–0%`, no restore) via a unified `CindakuBoss` facade (mirroring `Player.cs`) and pure-C# deterministic `ICindakuAttack` modules.

## Why this shape

Replacing the four separate phase MonoBehaviours (`CindakuPhaseController`, `CindakuPhase1/2/3Sequencer`) with `CindakuBoss` + `ICindakuAttack` modules eliminates coroutine cancellation bugs, centralizes `PhaseTransition` invulnerability and `Ancestral Repulse` spawning, isolates scene geometry in `CindakuArenaContext`, and provides Track B audiovisual event seams in `CindakuVisualFeedback`.

## Shape

- `CindakuBoss`: resolves `CindakuHealth`, `CindakuStateMachine`, `CindakuArenaContext`, `TelegraphHitboxSpawner`, `CindakuVisualFeedback`; drives deterministic `Tick(dt)` (`TickForTest(dt)`), `StartEncounter()`, `DebugSkipToPhase(CindakuPhase)`, `F2`/`F3`/`F4` debug hotkeys, and immediate 5% Final Standoff entry blowback (`OnFinalStandoffKnockback` → `Player.TriggerBlowback`).
- `CindakuArenaContext`: holds `arenaCenter`, `playerTransform`, `floorReference`, and phase bounds (`15f` → `12.75f` → `6f`).
- `CindakuVisualFeedback`: `MaterialPropertyBlock` phase tinting and deterministic parry blink (`Track B` event seams).
- `Attacks/`: `SilekHarimauAttack`, `TalismanFanAttack`, `AncestralThrustAttack`, `MistStalkAttack`, `PhantomPackAttack` (+ `CindakuPhantom` ranged-hit counter-lunge), `DualityComboAttack` (min dash distance `10f` + fixed-duration scaling on 3rd parryable body dash), `FinalStandoffAttack`.

Citations: `Assets/Scripts/Boss/Cindaku/CindakuBoss.cs:13-485`, `Assets/Scripts/Boss/Cindaku/CindakuArenaContext.cs:8-115`, `Assets/Scripts/Boss/Cindaku/CindakuVisualFeedback.cs:10-141`

## Connected to

- **owns:** `ICindakuAttack` roster, `CindakuAttackContext`, `CindakuPhantom` clones, `TalismanFan` markers
- **owned-by:** `/Cindaku_Greybox` in `Dungeon Boss.unity`
- **joins:** [cindaku-health.md](cindaku-health.md), [cindaku-state-machine.md](cindaku-state-machine.md), [boss-attack-hitbox.md](boss-attack-hitbox.md), [cindaku-spawner.md](cindaku-spawner.md)
- **looks-like-but-is-not:** `CindakuStateMachine` (handles stagger/neutral/transition states, not phase attack selection)

## If you change this

- **Hits:** [cindaku-spawner.md](cindaku-spawner.md) (`StartEncounter`), [boss-attack-hitbox.md](boss-attack-hitbox.md), [cindaku-health.md](cindaku-health.md)
- **Does not hit:** [enemy-spawner.md](../combat/enemy-spawner.md), [save-system.md](../progression-flow/save-system.md)

## Surfaces

| Surface | Role |
|---|---|
| `CindakuSpawner` | Calls `instance.StartEncounter()` on spawn |
| `TelegraphHitboxSpawner` | Spawned and ticked deterministically by `CindakuBoss` |
| `CindakuBossSetupUtility` | Editor menu `Gurindam/Boss/Setup Cindaku Boss on Selected Object` |

## See

- Source: [CindakuBoss.cs](../../../Assets/Scripts/Boss/Cindaku/CindakuBoss.cs)
- Source: [CindakuArenaContext.cs](../../../Assets/Scripts/Boss/Cindaku/CindakuArenaContext.cs)
- Source: [CindakuVisualFeedback.cs](../../../Assets/Scripts/Boss/Cindaku/CindakuVisualFeedback.cs)
- Source: [PhantomPackAttack.cs](../../../Assets/Scripts/Boss/Cindaku/Attacks/PhantomPackAttack.cs)
