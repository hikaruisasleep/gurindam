---
type: object
cluster: boss-cindaku
universe: live
status: verified
verified_date: 2026-12-07
verified_ref: feat/enemy-ai-spawner-boss
entity: Assets/Scripts/Boss/Cindaku/CindakuSpawner.cs
description: Delayed boss spawn/activation trigger that starts CindakuBoss encounter
---

# Cindaku Spawner (`CindakuSpawner`)

Waits `spawnDelay` seconds after scene load, instantiates or activates `cindakuPrefabOrInstance` (`CindakuBoss`), and calls `StartEncounter()`.

## Why this shape

Separating boss entrance delay and prefab-vs-scene-instance activation from `CindakuBoss` lets `Dungeon Boss.unity` use either an inactive scene object or a prefab without modifying boss combat logic.

## Shape

- `Start()` coroutine yields `WaitForSeconds(spawnDelay)` (default `5.0f`).
- Checks `cindakuPrefabOrInstance.gameObject.scene.IsValid()` to decide between `Instantiate` at `spawnPoint` vs `SetActive(true)`.
- Assigns `SpawnedBoss` and calls `instance.StartEncounter()`.

Citations: `Assets/Scripts/Boss/Cindaku/CindakuSpawner.cs:9-41`

## Connected to

- **owns:** `SpawnedBoss`
- **owned-by:** `Dungeon Boss.unity` (`/Game Manager`)
- **joins:** [cindaku-phases.md](cindaku-phases.md) (`StartEncounter`)
- **looks-like-but-is-not:** `EnemySpawner` (handles multi-wave standard enemies, not the boss)

## If you change this

- **Hits:** [cindaku-phases.md](cindaku-phases.md)
- **Does not hit:** [enemy-spawner.md](../combat/enemy-spawner.md), [save-system.md](../progression-flow/save-system.md)

## Surfaces

| Surface | Role |
|---|---|
| `Dungeon Boss.unity` | Hosts `CindakuSpawner` on `/Game Manager`, `spawnPoint` = `/Spawner` |

## See

- Source: [CindakuSpawner.cs](../../../Assets/Scripts/Boss/Cindaku/CindakuSpawner.cs)
- Scene: `<../../../Assets/Scenes/Dungeon/Dungeon Boss.unity>`
