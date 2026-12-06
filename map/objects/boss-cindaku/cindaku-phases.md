---
type: object
cluster: boss-cindaku
universe: live
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
entity: Assets/Scripts/Boss/Cindaku/CindakuPhaseController.cs
description: Cindaku phase transition controller and Phase 1-3 attack sequencers
---

# Cindaku Phases (`CindakuPhaseController`, `CindakuPhase1/2/3Sequencer`)

Orchestrates Cindaku's progression across Phase 1 (`100%–65%`), Phase 2 (`65%–25%`), Phase 3 (`25%–5%`), and Final Standoff (`5%–0%`) via `CindakuHealth.OnNotchReached`.

## Why this shape

Each phase lives in its own `MonoBehaviour` sequencer enabled/disabled by `CindakuPhaseController`, isolating phase-specific movesets (Silek Harimau / Talisman Fan / Ancestral Thrust → Mist Stalk / Howl Pulse / Phantom Pack → Duality Combo / Final Standoff).

## Shape

- `CindakuPhaseController`: disables `phase2` and `phase3` in `Awake()`, listens to `health.OnNotchReached`, restores full HP at `0.65` and `0.25`, swaps phase tint color, and activates the next sequencer (plus `F2`/`F3`/`F4` debug skips in `#if UNITY_EDITOR || DEVELOPMENT_BUILD`).
- `CindakuPhase1Sequencer`: `StartPhase1Loop()`, chains `Silek Harimau`, `Talisman Fan`, and parryable `Ancestral Thrust`.
- `CindakuPhase2Sequencer`: `EnterPhase2()`, shrinks `currentArenaRadius` by `0.85f`, runs `Mist Stalk`, parryable `Howl Pulse`, and `Phantom Pack`.
- `CindakuPhase3Sequencer`: `EnterPhase3()` (`Duality Combo`) and `TriggerFinalStandoff()` (parryable `finalSlamData`).

Citations: `Assets/Scripts/Boss/Cindaku/CindakuPhaseController.cs:11-109`, `Assets/Scripts/Boss/Cindaku/CindakuPhase1Sequencer.cs:12-80`, `Assets/Scripts/Boss/Cindaku/CindakuPhase2Sequencer.cs:13-80`, `Assets/Scripts/Boss/Cindaku/CindakuPhase3Sequencer.cs:12-80`

## Connected to

- **owns:** phase coroutine loops and phantom objects (`activePhantoms`)
- **owned-by:** Cindaku boss GameObject
- **joins:** [cindaku-health.md](cindaku-health.md), [cindaku-state-machine.md](cindaku-state-machine.md), [boss-attack-hitbox.md](boss-attack-hitbox.md), [cindaku-spawner.md](cindaku-spawner.md)
- **looks-like-but-is-not:** `CindakuStateMachine` (handles stagger/neutral states, not phase moveset sequencing)

## If you change this

- **Hits:** [cindaku-spawner.md](cindaku-spawner.md) (`StartPhase1Loop`), [boss-attack-hitbox.md](boss-attack-hitbox.md), [cindaku-health.md](cindaku-health.md)
- **Does not hit:** [enemy-spawner.md](../combat/enemy-spawner.md), [save-system.md](../progression-flow/save-system.md)

## Surfaces

| Surface | Role |
|---|---|
| `CindakuSpawner` | Calls `phase1.StartPhase1Loop()` on spawn |
| `TelegraphHitboxSpawner` | Spawned by all three sequencers for telegraphed attacks |

## See

- Source: [CindakuPhaseController.cs](../../../Assets/Scripts/Boss/Cindaku/CindakuPhaseController.cs)
- Source: [CindakuPhase1Sequencer.cs](../../../Assets/Scripts/Boss/Cindaku/CindakuPhase1Sequencer.cs)
- Source: [CindakuPhase2Sequencer.cs](../../../Assets/Scripts/Boss/Cindaku/CindakuPhase2Sequencer.cs)
- Source: [CindakuPhase3Sequencer.cs](../../../Assets/Scripts/Boss/Cindaku/CindakuPhase3Sequencer.cs)
