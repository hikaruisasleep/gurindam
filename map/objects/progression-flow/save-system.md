---
type: object
cluster: progression-flow
universe: live
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
entity: Assets/Scripts/SaveSystem/SaveManager.cs
description: Persistent DontDestroyOnLoad profile manager, data schema, and atomic JSON storage
---

# Save System (`SaveManager`, `SaveProfileData`, `SaveProfileStorage`)

Manages multi-profile save/load, play-time tracking, Heritage Points, unlocked abilities, and Gurindam fragments (`Gurindam.SaveSystem`), backed by atomic `.tmp` + `File.Replace` `.bak` JSON persistence.

## Why this shape

Atomic temp-file + backup replacement in `SaveProfileStorage` protects progression against interrupted saves, while `DontDestroyOnLoad` `SaveManager.Instance` persists across scene loads and auto-saves on pause/quit.

## Shape

- `SaveManager`: singleton (`DontDestroyOnLoad`), tracks `ActiveProfile`, increments `playTimeSeconds` in `Update()`, auto-saves in `OnApplicationPause`/`OnApplicationQuit`, and exposes idempotent `UnlockAbility` / `CollectGurindamFragment` plus `AddHeritagePoints` and `SetCurrentScene`.
- `SaveProfileData`: `[Serializable]` DTO (`schemaVersion = 1`, `profileId`, `profileName`, `lastPlayedUtc`, `playTimeSeconds`, `currentSceneName`, `heritagePoints`, `unlockedAbilities`, `collectedGurindamFragments`).
- `SaveProfileStorage`: static helper writing `Application.persistentDataPath/Saves/<sanitizedId>.json` via `.tmp` + `File.Replace(..., .bak)`.

Citations: `Assets/Scripts/SaveSystem/SaveManager.cs:10-153`, `Assets/Scripts/SaveSystem/SaveProfileData.cs:11-38`, `Assets/Scripts/SaveSystem/SaveProfileStorage.cs:11-151`

## Connected to

- **owns:** `SaveProfileData` files under `Application.persistentDataPath/Saves/`
- **owned-by:** `save-selection.unity` (`SaveData` GameObject)
- **joins:** [scenes-and-build.md](scenes-and-build.md) (`currentSceneName`), [save-load-profile.md](../../processes/save-load-profile.md)
- **looks-like-but-is-not:** `PlayerPrefs` (not used; profile persistence is JSON files)

## If you change this

- **Hits:** [save-load-profile.md](../../processes/save-load-profile.md), [SaveSystemTests.cs](../../../Assets/Editor/Tests/SaveSystemTests.cs), `SaveProfileData` JSON schema compatibility
- **Does not hit:** [player-facade.md](../player/player-facade.md), [enemy.md](../combat/enemy.md), [cindaku-state-machine.md](../boss-cindaku/cindaku-state-machine.md)

## Surfaces

| Surface | Role |
|---|---|
| `save-selection.unity` | Instantiates `SaveManager` |
| `SaveSystemTests.cs` | EditMode tests for `SaveProfileStorage` and `SaveManager` |

## See

- Source: [SaveManager.cs](../../../Assets/Scripts/SaveSystem/SaveManager.cs)
- Source: [SaveProfileData.cs](../../../Assets/Scripts/SaveSystem/SaveProfileData.cs)
- Source: [SaveProfileStorage.cs](../../../Assets/Scripts/SaveSystem/SaveProfileStorage.cs)
- Tests: [SaveSystemTests.cs](../../../Assets/Editor/Tests/SaveSystemTests.cs)
