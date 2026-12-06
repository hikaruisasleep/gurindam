---
type: object
cluster: boss-cindaku
universe: live
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
entity: Assets/Scripts/Boss/Cindaku/CindakuSpawner.cs
description: Delayed boss spawn/activation trigger that starts Cindaku Phase 1
---

# Cindaku Spawner (`CindakuSpawner`)

Waits `spawnDelay` seconds after scene load, instantiates or activates `cindakuPrefabOrInstance` (`CindakuPhase1Sequencer`), and calls `StartPhase1Loop()`.

## Why this shape

Separating boss entrance delay and prefab-vs-scene-instance activation from `CindakuPhase1Sequencer` lets `Dungeon Boss.unity` use either an inactive scene object or a prefab without modifying phase logic.

## Shape

- `Start()` coroutine yields `WaitForSeconds(spawnDelay)` (default `5.0f`).
- Checks `cindakuPrefabOrInstance.gameObject.scene.IsValid()` to decide between `Instantiate` at `spawnPoint` vs `SetActive(true)`.
- Calls `instance.StartPhase1Loop()`.

Citations: `Assets/Scripts/Boss/Cindaku/CindakuSpawner.cs:9-39`

## Connected to

- **owns:** none
- **owned-by:** `Dungeon Boss.unity` (`Spawner` GameObject — also queried by `GameObject.Find("Spawner")` for `minFloorY`!)
- **joins:** [cindaku-phases.md](cindaku-phases.md) (`StartPhase1Loop`)
- **looks-like-but-is-not:** `EnemySpawner` (handles multi-wave standard enemies, not the boss)

## If you change this

- **Hits:** [cindaku-phases.md](cindaku-phases.md), and if the GameObject named `"Spawner"` moves/renames, [cindaku-state-machine.md](cindaku-state-machine.md) and [boss-attack-hitbox.md](boss-attack-hitbox.md) (`GameObject.Find("Spawner")` floor clamp)
- **Does not hit:** [enemy-spawner.md](../combat/enemy-spawner.md), [save-system.md](../progression-flow/save-system.md)

## Surfaces

| Surface | Role |
|---|---|
| `Dungeon Boss.unity` | Hosts `CindakuSpawner` on `"Spawner"` |

## See

- Source: [CindakuSpawner.cs](../../../Assets/Scripts/Boss/Cindaku/CindakuSpawner.cs)
- Scene: `<../../../Assets/Scenes/Dungeon/Dungeon Boss.unity>`
