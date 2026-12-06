# Project Status

> **Last updated:** 2026-12-07  
> **Confidence:** Code-inspected & EditMode-verified (`feat/backlog-sprint`). Update status to **Implemented** only after in-Editor PlayMode verification.

## 1. Project snapshot

| Area | Known state | Status |
|---|---|---|
| Player character | One playable character | Existing |
| Player movement | Movement implementation exists | Implemented; EditMode-verified; PlayMode regression pending |
| Melee combat | Combat implementation exists | Implemented; EditMode-verified; PlayMode regression pending |
| Ranged combat | Combat implementation exists | Implemented; EditMode-verified; PlayMode regression pending |
| Common enemy | `Enemy` AI state machine (`Idle`, `Chase`, `Strafe`, `Telegraph`, `Attack`, `Recovery`, `Staggered`) with separation | Existing, EditMode-verified; PlayMode verification pending |
| Multiple enemy types | `EnemyCharger`, `EnemyRanged`, `EnemyBrute`, `EnemyProjectile` + prefabs in `Assets/Prefabs/Enemies/` | Existing, EditMode-verified; PlayMode verification pending |
| Enemy spawning | `EnemySpawner` + `SpawnPatternCalculator` (7 patterns, mixed `WaveSpawnEntry` composition, anti-overlap) | Existing, EditMode-verified; PlayMode verification pending |
| Standard encounter rooms | Five separate scenes using the same general template with different room layouts | Existing; encounter verification pending |
| Boss arena (`Dungeon Boss.unity`) | Scene + `CindakuSpawner` / `CindakuStateMachine` / `CindakuHealth` / Phase 1–3 sequencers | Existing, EditMode-verified; PlayMode verification pending |
| Boss implementation | Cindaku Track A greybox state machine, parry-break, and phase 1–3 sequencers in `Assets/Scripts/Boss/Cindaku/` | Existing, EditMode-verified; PlayMode verification pending |
| Save / profile system | `SaveManager`, `SaveProfileData` (incl. dialogue/route tracking), `SaveProfileStorage` + `SaveSystemTests.cs` | Existing, EditMode-verified; PlayMode verification pending |
| Character dialogue | `DialogueManager`, `DialogueUI`, `DialogueSequenceSelector`, `Speaker_*.asset`, and `Seq_*.asset` sequences | Existing, EditMode-verified; PlayMode verification pending |
| Character-associated power-ups | Puteri Tujuh `BoonManager`, `BoonOrbSpawner` (dialogue-before-boon), `BoonSelectionUI` (route tier unlocking), `PlayerBoonRuntime` | Existing, EditMode-verified; PlayMode verification pending |

## 2. Enemy spawning architecture

The current architecture is scene-configured:

- Each standard encounter room is a separate Unity scene.
- Each scene has its own `EnemySpawner` component.
- The scene's `EnemySpawner` is configured through the Unity Inspector.
- Enemy population **must only be handled by `EnemySpawner`**.

Potential future enhancements include additional spawning shapes and support for spawning different enemy types. These are not assumed to be implemented.

Do not introduce a second enemy-population pathway (for example, ad hoc enemy placement or unrelated scene scripts) without an explicit architecture decision.

## 3. Encounter-room inventory

| Environment | What is known | What remains to verify |
|---|---|---|
| Standard room 1 | Separate scene; shared room template | Spawner configuration, playability, encounter completion |
| Standard room 2 | Separate scene; shared room template | Spawner configuration, playability, encounter completion |
| Standard room 3 | Separate scene; shared room template | Spawner configuration, playability, encounter completion |
| Standard room 4 | Separate scene; shared room template | Spawner configuration, playability, encounter completion |
| Standard room 5 | Separate scene; shared room template | Spawner configuration, playability, encounter completion |
| Boss arena | Empty colosseum | Entire boss encounter implementation |

A room scene is not considered a completed encounter until its spawn configuration, gameplay, win/clear condition, and transitions have been tested.

## 4. Important unknowns

These are deliberately left open rather than guessed:

- Whether all five standard rooms currently run from start to encounter completion.
- Whether all room spawners have valid Inspector configurations.
- Whether a scene-selection or progression flow connects the rooms.
- Whether a complete start-to-finish game loop currently exists.
- The exact boss concept, moveset, and required cultural/narrative role.
- The exact number of characters and powers needed for the first release.
- The professor's full acceptance criteria beyond the required boss encounter.
- Packaging, performance, build, and testing status.

## 5. Verification checklist

- [ ] Open the project in the target Unity version without blocking errors.
- [ ] Play each of the five standard encounter scenes.
- [ ] Verify each scene's `EnemySpawner` Inspector configuration.
- [ ] Verify that enemy population is exclusively controlled by `EnemySpawner`.
- [ ] Verify encounter start, wave progression, and clear conditions.
- [ ] Verify player death / failure handling.
- [ ] Verify scene transitions and the complete game flow.
- [ ] Verify the boss arena is still environment-only until boss implementation begins.
- [ ] Produce and test a standalone build.
