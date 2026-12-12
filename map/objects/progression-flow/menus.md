---
type: object
cluster: progression-flow
universe: live
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
entity: Assets/Scripts/MainMenuManager.cs
description: Title/menu navigation (MainMenuManager) and gameplay pause/timeScale overlay (PauseMenuManager)
---

# Menus (`MainMenuManager`, `PauseMenuManager`)

Drives title, save-selection, and settings button navigation (`MainMenuManager`) and the in-game pause/resume/restart/quit overlay with `Time.timeScale` and `AudioListener.pause` control (`PauseMenuManager`).

## Why this shape

Keeping menu scene routing separate from in-game pause state localizes `Time.timeScale = 0f` and `AudioListener.pause` cleanup inside `PauseMenuManager.OnDisable()`. This ensures scene transitions never leave the game frozen or muted.

## Shape

- `MainMenuManager`: `UnityEvent` entry points `doButtonPlay()`, `doButtonContinue()`, `doButtonSettings()`, `doButtonBack()`, `doButtonQuit()`. Checks `Application.CanStreamedLevelBeLoaded(sceneName)` in player builds before `SceneManager.LoadScene`.
- `PauseMenuManager`: toggles on `pauseAction` or Escape/Gamepad Start (`Update`), sets `Time.timeScale = 0f`, `AudioListener.pause = true`, unlocks cursor, and restores state in `Resume()` / `OnDisable()` before `doButtonRestart()` or `doButtonQuitToMenu()`.

Citations: `Assets/Scripts/MainMenuManager.cs:14-102`, `Assets/Scripts/PauseMenuManager.cs:16-160`

## Connected to

- **owns:** `pauseOverlay` visibility, cursor lock state, `AudioListener.pause`
- **owned-by:** menu scenes (`mainmenu.unity`, `save-selection.unity`, `Settings.unity`) and `Game UI.prefab`
- **joins:** [scenes-and-build.md](scenes-and-build.md), [player-health-death.md](../player/player-health-death.md) (both mutate `Time.timeScale`), [scene-transition.md](../../processes/scene-transition.md)
- **looks-like-but-is-not:** `PlayerDeathHandler` (handles defeat slow-motion freeze and Game Over overlay, not user pause)

## If you change this

- **Hits:** [scenes-and-build.md](scenes-and-build.md), [scene-transition.md](../../processes/scene-transition.md), UI `Button.OnClick()` Inspector bindings
- **Does not hit:** [enemy.md](../combat/enemy.md), [cindaku-state-machine.md](../boss-cindaku/cindaku-state-machine.md)

## Surfaces

| Surface | Role |
|---|---|
| `Game UI.prefab`, `Game Manager.prefab` | UI and manager prefabs |
| `mainmenu.unity`, `save-selection.unity`, `Settings.unity` | Bind `MainMenuManager` `doButton*` methods |

## See

- Source: [MainMenuManager.cs](../../../Assets/Scripts/MainMenuManager.cs)
- Source: [PauseMenuManager.cs](../../../Assets/Scripts/PauseMenuManager.cs)
- Prefab: `<../../../Assets/Prefabs/Game UI.prefab>`
