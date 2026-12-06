# Project Status

> **Last updated:** 2026-12-06  
> **Confidence:** Code-inspected baseline (`5c477a9`). Update status to **Implemented** only after in-Editor playtest verification.

## 1. Project snapshot

| Area | Known state | Status |
|---|---|---|
| Player character | One playable character | Existing |
| Player movement | Movement implementation exists | Implemented; regression testing pending |
| Melee combat | Combat implementation exists | Implemented; regression testing pending |
| Ranged combat | Combat implementation exists | Implemented; regression testing pending |
| Common enemy | Basic enemy implementation exists | Implemented, but AI is basic |
| Enemy spawning | `EnemySpawner` handles enemy population | Implemented, subject to in-game verification |
| Standard encounter rooms | Five separate scenes using the same general template with different room layouts | Existing; encounter verification pending |
| Boss arena (`Dungeon Boss.unity`) | Scene + `CindakuSpawner` / `CindakuStateMachine` / `CindakuHealth` / Phase 1–3 sequencers | Existing, verification pending |
| Boss implementation | Cindaku Track A greybox state machine, parry-break, and phase 1–3 sequencers exist in `Assets/Scripts/Boss/Cindaku/` | Existing, verification pending |
| Save / profile system | `SaveManager`, `SaveProfileData`, `SaveProfileStorage` + `SaveSystemTests.cs` | Existing, verification pending |
| Character dialogue | No dialogue system | Unimplemented |
| Character-associated power-ups | No power-up system | Unimplemented |
| Multiple enemy types | Not implemented | Unimplemented |
| Improved common enemy AI | Current AI is basic | Incomplete / planned |
| More sophisticated spawning | Current spawning exists; enhancements are planned | Incomplete / planned |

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
