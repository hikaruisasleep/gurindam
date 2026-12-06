---
type: process
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
consumes: [../objects/combat/enemy-spawner.md]
produces: [../objects/combat/enemy.md, ../objects/progression-flow/scene-navigation.md]
description: Scene-configured EnemySpawner wave cycle through enemy defeat and SceneDoor unlock
---

# Enemy Wave Spawning

Populates standard encounter rooms sequentially from Inspector-configured `Wave` entries in `EnemySpawner` and unlocks room exit doors upon completion.

## Input → Movement → Output

On room `Start()`, `EnemySpawner` locates `Player` and counts down `minSecondsBetweenWaves` (`Waiting`). Each wave calculates `Circle`/`Arc`/`Cross` positions, validates them against `minSpawnRadius`/ground/NavMesh, and instantiates `wave.enemyPrefab` (`Spawning` → `Active`). Once all spawned enemies are destroyed (`null`), `OnWaveComplete()` advances to the next wave or invokes `onAllWavesCompleted` (`Finished`), unlocking `SceneDoor`.

## Why this shape

Keeping `EnemySpawner` as the single Inspector-configured population authority per room prevents desynchronized wave counts and ensures `onAllWavesCompleted` reliably gates `SceneDoor.Unlock()`.

## Steps

1. `EnemySpawner.Start()` sets `countdown = minSecondsBetweenWaves` and caches `playerXf` (`Assets/Scripts/EnemySpawner.cs:56-72`).
2. In `Waiting`, once `countdown <= 0`, `SpawnWave(waves[currentWaveIndex])` enters `Spawning` (`Assets/Scripts/EnemySpawner.cs:93-106,130-151`).
3. `SpawnEnemy` computes `CalculateRawSpawnPosition` (`Circle`, `Arc`, `Cross`) and `ValidateSpawnPosition`, instantiates `wave.enemyPrefab`, and tracks it in `enemies` (`Assets/Scripts/EnemySpawner.cs:153-250`).
4. In `Active`, `Update()` prunes `null` entries; when `enemies.Count == 0`, `OnWaveComplete()` starts the next wave or invokes `onAllWavesCompleted` (`Assets/Scripts/EnemySpawner.cs:78-128`).
5. `SceneDoor.Unlock()` (bound via Inspector `UnityEvent`) enables the exit trigger (`Assets/Scripts/SceneDoor.cs:24-28`).

## If you change this

- **Hits:** `EnemySpawner.cs`, `SceneDoor.cs`, room scene Inspector `waves` lists
- **Does not hit:** `CindakuSpawner` (boss room uses its own delayed spawn), `SaveManager`

## Surfaces

| Surface | Role |
|---|---|
| `Dungeon 1..5.unity`, `Arena.unity` | Configure `waves` and bind `onAllWavesCompleted` → `SceneDoor.Unlock` |

## See

- Objects: [enemy-spawner.md](../objects/combat/enemy-spawner.md), [enemy.md](../objects/combat/enemy.md), [scene-navigation.md](../objects/progression-flow/scene-navigation.md)
- Source: [EnemySpawner.cs](../../Assets/Scripts/EnemySpawner.cs)
