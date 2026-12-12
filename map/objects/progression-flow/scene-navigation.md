---
type: object
cluster: progression-flow
universe: live
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
entity: Assets/Scripts/SceneDoor.cs
description: Room exit trigger (SceneDoor) and open trigger (SceneTeleporter in DungeonTeleporter.cs)
---

# Scene Navigation (`SceneDoor`, `SceneTeleporter`)

Trigger-based scene transitions: `SceneDoor` starts locked and unlocks via `EnemySpawner.onAllWavesCompleted`, while `SceneTeleporter` (in `DungeonTeleporter.cs`) transitions immediately on player trigger entry.

## Why this shape

`SceneDoor` stops players from skipping an active encounter room before waves clear. `SceneTeleporter` acts as an always-open portal (for example, hub → first dungeon).

## Shape

- `SceneDoor`: `[RequireComponent(typeof(Collider))]`, sets `isTrigger = true`, disables the collider when `startLocked = true`. `Unlock()` enables the collider and `showWhenUnlocked` objects; `OnTriggerEnter` checks `other.GetComponentInParent<Player>() != null` and calls `SceneManager.LoadScene(targetSceneName)`.
- `SceneTeleporter` (`DungeonTeleporter.cs`): checks `CompareTag(playerTag)` or `GetComponentInParent<Player>() != null` and calls `SceneManager.LoadScene(targetSceneName)`.

Citations: `Assets/Scripts/SceneDoor.cs:5-49`, `Assets/Scripts/DungeonTeleporter.cs:4-24`

## Connected to

- **owns:** none
- **owned-by:** Arena / Dungeon room scenes
- **joins:** [enemy-spawner.md](../combat/enemy-spawner.md) (`onAllWavesCompleted` → `SceneDoor.Unlock`), [scenes-and-build.md](scenes-and-build.md), [scene-transition.md](../../processes/scene-transition.md)
- **looks-like-but-is-not:** `MainMenuManager` / `PauseMenuManager` (UI-driven scene loads rather than 3D trigger volumes)

## If you change this

- **Hits:** [scenes-and-build.md](scenes-and-build.md) (`targetSceneName` must match `EditorBuildSettings.asset`), [scene-transition.md](../../processes/scene-transition.md)
- **Does not hit:** [save-system.md](save-system.md), [hurtbox.md](../combat/hurtbox.md)

## Surfaces

| Surface | Role |
|---|---|
| `Dungeon 1..5.unity`, `Arena.unity` | Serialize `targetSceneName` and `EnemySpawner.onAllWavesCompleted` → `Unlock()` |

## See

- Source: [SceneDoor.cs](../../../Assets/Scripts/SceneDoor.cs)
- Source: [DungeonTeleporter.cs](../../../Assets/Scripts/DungeonTeleporter.cs)
