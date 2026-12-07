---
type: object
cluster: progression-flow
universe: live
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
entity: ProjectSettings/EditorBuildSettings.asset
description: Unity scene inventory and EditorBuildSettings build list (flags Settings.unity omission)
---

# Scenes & Build Settings (`Assets/Scenes/**`, `EditorBuildSettings.asset`)

Tracks the 10 `.unity` scenes on `main` against the 9 scenes enabled in `ProjectSettings/EditorBuildSettings.asset`.

## Why this shape

`SceneManager.LoadScene` fails in player builds for any scene omitted from `EditorBuildSettings.asset` (checked by `MainMenuManager.LoadScene` via `Application.CanStreamedLevelBeLoaded`).

## Shape

Enabled in `EditorBuildSettings.asset` (`live`, indices 0–8):
1. `mainmenu.unity`, `save-selection.unity`, `Arena.unity`
2. `Dungeon 1.unity` .. `Dungeon 5.unity`, `Dungeon Boss.unity`

Present on disk but **NOT** in `EditorBuildSettings.asset` (`leftover` / unbuilt):
- `Assets/Scenes/Settings.unity` (referenced by `MainMenuManager.SettingsSceneName = "Settings"`, so `doButtonSettings()` works in Editor only unless added to Build Settings).

Citations: `ProjectSettings/EditorBuildSettings.asset:1-38`, `Assets/Scripts/MainMenuManager.cs:19,91`

## Connected to

- **owns:** build scene list
- **owned-by:** `ProjectSettings/EditorBuildSettings.asset`
- **joins:** [menus.md](menus.md), [scene-navigation.md](scene-navigation.md), [save-system.md](save-system.md)
- **looks-like-but-is-not:** `docs/drafts/` scene names (`Overgrown Castles`, `Burning Bridge`, `Flooded Straits` are aspirational/`ghost`)

## If you change this

- **Hits:** [menus.md](menus.md), [scene-navigation.md](scene-navigation.md), [scene-transition.md](../../processes/scene-transition.md)
- **Does not hit:** [player-locomotion.md](../player/player-locomotion.md), [hurtbox.md](../combat/hurtbox.md)

## Surfaces

| Surface | Role |
|---|---|
| `MainMenuManager`, `PauseMenuManager`, `SceneDoor`, `SceneTeleporter`, `SaveManager` | Load or store scene names |

## See

- Build Settings: [EditorBuildSettings.asset](../../../ProjectSettings/EditorBuildSettings.asset)
- Main Menu: [mainmenu.unity](../../../Assets/Scenes/mainmenu.unity)
- Arena: [Arena.unity](../../../Assets/Scenes/Arena.unity)
- Boss Arena: `<../../../Assets/Scenes/Dungeon/Dungeon Boss.unity>`
