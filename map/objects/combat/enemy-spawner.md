---
type: object
cluster: combat
universe: live
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
entity: Assets/Scripts/EnemySpawner.cs
description: Sole Inspector-configured wave spawner for standard encounter rooms
---

# Enemy Spawner (`EnemySpawner`, `Wave`, `SpawnPattern`, `SpawnerState`)

Scene-configured wave spawner (`EnemySpawner`) that is the sole authorized system for spawning enemies in standard encounter rooms.

## Why this shape

Per [decision-log.md](../../../docs/production/decision-log.md), each encounter room owns one Inspector-configured `EnemySpawner`. This keeps wave setup and room clear events (`onAllWavesCompleted`) consistent without ad hoc enemy placement.

## Shape

- `Wave`: `waveName`, `enemyPrefab`, `enemyCount`, `spawnDelaySeconds`, `pattern` (`Circle` | `Arc` | `Cross`), and pattern sizes.
- `EnemySpawner`: state machine `Waiting → Spawning → Active → Finished`. Validates spawn points with optional `NavMesh.SamplePosition`, `minSpawnRadius`, and ground raycast; polls `enemies[i] == null` in `Active` and invokes `onAllWavesCompleted` when all waves end.

Citations: `Assets/Scripts/EnemySpawner.cs:7-250`

## Connected to

- **owns:** spawned [enemy.md](enemy.md) instances
- **owned-by:** each encounter room scene (`Dungeon 1..5.unity`, `Arena.unity`)
- **joins:** [scene-navigation.md](../progression-flow/scene-navigation.md) (`onAllWavesCompleted` wires to `SceneDoor.Unlock` in Inspector)
- **looks-like-but-is-not:** `CindakuSpawner` (spawns or activates the Cindaku boss in `Dungeon Boss.unity`, not wave enemies)

## If you change this

- **Hits:** [enemy-wave-spawning.md](../../processes/enemy-wave-spawning.md), [scene-navigation.md](../progression-flow/scene-navigation.md), scene Inspector `waves` lists
- **Does not hit:** [cindaku-spawner.md](../boss-cindaku/cindaku-spawner.md), [save-system.md](../progression-flow/save-system.md)

## Surfaces

| Surface | Role |
|---|---|
| `Dungeon 1..5.unity`, `Arena.unity` | Configure `waves` and `onAllWavesCompleted` -> `SceneDoor.Unlock` |

## See

- Source: [EnemySpawner.cs](../../../Assets/Scripts/EnemySpawner.cs)
