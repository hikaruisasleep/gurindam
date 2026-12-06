---
type: process
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
consumes: [../objects/progression-flow/menus.md, ../objects/progression-flow/scene-navigation.md, ../objects/progression-flow/scenes-and-build.md]
produces: [../objects/progression-flow/scenes-and-build.md]
description: Menu/trigger scene loading and Time.timeScale cleanup across transitions
---

# Scene Transition

Transitions between menus, Arena, encounter rooms, and the boss room via `MainMenuManager`, `PauseMenuManager`, `SceneDoor`, and `SceneTeleporter` while resetting `Time.timeScale`.

## Input → Movement → Output

A UI button (`MainMenuManager` / `PauseMenuManager`) or 3D trigger (`SceneDoor` / `SceneTeleporter`) requests a target scene name. `PauseMenuManager.OnDisable()` restores `Time.timeScale = 1f` and `AudioListener.pause = false` if disabled mid-pause, and `PlayerDeathHandler.Start()` resets `Time.timeScale = 1f` on the newly loaded scene. `SceneManager.LoadScene` loads the target scene from `EditorBuildSettings.asset`.

## Why this shape

Both `PauseMenuManager` and `PlayerDeathHandler` mutate `Time.timeScale` to `0f`; resetting `Time.timeScale` on `OnDisable()` and `Start()` prevents a restart or menu quit from leaving the next scene frozen.

## Steps

1. Menu navigation calls `MainMenuManager.LoadScene(sceneName)` (checks `Application.CanStreamedLevelBeLoaded` in player builds) (`Assets/Scripts/MainMenuManager.cs:82-101`).
2. Gameplay pause/restart/quit routes through `PauseMenuManager`, whose `OnDisable()` calls `Resume()` if `isPaused` (`Assets/Scripts/PauseMenuManager.cs:74-86`).
3. Room exits trigger `SceneDoor.OnTriggerEnter` (once unlocked) or `SceneTeleporter.OnTriggerEnter` (`Assets/Scripts/SceneDoor.cs:41-48`, `Assets/Scripts/DungeonTeleporter.cs:12-23`).
4. On scene load, `PlayerDeathHandler.Start()` resets `Time.timeScale = 1f` and `Time.fixedDeltaTime = defaultFixedDeltaTime` (`Assets/Scripts/PlayerDeathHandler.cs:16-29`).

## If you change this

- **Hits:** `MainMenuManager`, `PauseMenuManager`, `SceneDoor`, `SceneTeleporter`, `PlayerDeathHandler`, `EditorBuildSettings.asset`
- **Does not hit:** `Hurtbox`, `Enemy`, `CindakuHealth`

## Surfaces

| Surface | Role |
|---|---|
| `ProjectSettings/EditorBuildSettings.asset` | Authoritative list of scenes loadable in player builds |

## See

- Objects: [menus.md](../objects/progression-flow/menus.md), [scene-navigation.md](../objects/progression-flow/scene-navigation.md), [scenes-and-build.md](../objects/progression-flow/scenes-and-build.md), [player-health-death.md](../objects/player/player-health-death.md)
- Source: [MainMenuManager.cs](../../Assets/Scripts/MainMenuManager.cs)
