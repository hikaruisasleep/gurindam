---
type: process
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
consumes: [../objects/progression-flow/save-system.md]
produces: [../objects/progression-flow/save-system.md]
description: Profile creation, loading, progression mutation, and atomic JSON persistence
---

# Save and Load Profile

Creates, loads, updates, and atomically saves `SaveProfileData` across scenes via the `DontDestroyOnLoad` `SaveManager` singleton and `SaveProfileStorage`.

## Input → Movement → Output

UI or gameplay code calls `CreateProfile`, `LoadProfile`, `AddHeritagePoints`, `UnlockAbility`, `CollectGurindamFragment`, or `SaveActiveProfile` on `SaveManager.Instance`. `SaveProfileStorage` serializes `SaveProfileData` to JSON under `Application.persistentDataPath/Saves/`, writing `.tmp` before replacing `.json` (and keeping `.bak`). Events (`OnProfileLoaded`, `OnProfileSaved`, `OnProfileDeleted`) notify listeners.

## Why this shape

Writing to `.tmp` and calling `File.Replace` with `.bak` prevents partial-write corruption if the game exits mid-save. `OnApplicationPause` and `OnApplicationQuit` provide automatic save hooks.

## Steps

1. `SaveManager.Awake()` sets the singleton `Instance` and calls `DontDestroyOnLoad(gameObject)` (`Assets/Scripts/SaveSystem/SaveManager.cs:25-35`).
2. `CreateProfile` / `LoadProfile` / `SaveActiveProfile` delegate to `SaveProfileStorage.Save` or `TryLoad` (`Assets/Scripts/SaveSystem/SaveManager.cs:61-103`).
3. `SaveProfileStorage.Save` sanitizes `profileId`, updates `lastPlayedUtc`, writes `.tmp`, and replaces the target `.json` with `.bak` via `File.Replace` (`Assets/Scripts/SaveSystem/SaveProfileStorage.cs:32-68`).
4. Progression helpers (`AddHeritagePoints`, `UnlockAbility`, `CollectGurindamFragment`) update `ActiveProfile` idempotently (`Assets/Scripts/SaveSystem/SaveManager.cs:124-146`).

## If you change this

- **Hits:** `SaveManager.cs`, `SaveProfileData.cs`, `SaveProfileStorage.cs`, `SaveSystemTests.cs`
- **Does not hit:** `Player`, `Enemy`, `CindakuStateMachine`, `Hurtbox`

## Surfaces

| Surface | Role |
|---|---|
| `save-selection.unity` | Hosts `SaveData` (`SaveManager`) |
| `SaveSystemTests.cs` | Verifies round-trip, delete, and idempotency |

## See

- Objects: [save-system.md](../objects/progression-flow/save-system.md)
- Source: [SaveManager.cs](../../Assets/Scripts/SaveSystem/SaveManager.cs)
- Tests: [SaveSystemTests.cs](../../Assets/Editor/Tests/SaveSystemTests.cs)
