# Project Status

> **Last updated:** 2026-12-07  
> **Confidence:** Code-inspected and EditMode-verified (`refactor/cindaku-boss`). Change status to **Implemented** only after in-Editor PlayMode verification.

## 1. Project snapshot

| Area | Known state | Status |
|---|---|---|
| Player character | One playable character | Existing |
| Player movement | Movement + `PlayerBlowback` (3-stage `Launch` → `Grounded` → `Getup`, Dash Ukemi tech, major/minor damage threshold + rolling accumulation window) | Implemented; EditMode-verified; PlayMode regression pending |
| Melee combat | Melee combat system | Implemented; EditMode-verified; PlayMode regression pending |
| Ranged combat | Ranged combat system | Implemented; EditMode-verified; PlayMode regression pending |
| Common enemy | `Enemy` AI state machine (`Idle`, `Chase`, `Strafe`, `Telegraph`, `Attack`, `Recovery`, `Staggered`) with separation | Existing, EditMode-verified; PlayMode verification pending |
| Multiple enemy types | `EnemyCharger`, `EnemyRanged`, `EnemyBrute`, `EnemyProjectile` + prefabs in `Assets/Prefabs/Enemies/` | Existing, EditMode-verified; PlayMode verification pending |
| Enemy spawning | `EnemySpawner` + `SpawnPatternCalculator` (7 patterns, mixed `WaveSpawnEntry` composition, anti-overlap) | Existing, EditMode-verified; PlayMode verification pending |
| Standard encounter rooms | Five scenes built from one room template with different layouts | Existing; encounter verification pending |
| Boss arena (`Dungeon Boss.unity`) | Scene wired with `CindakuBoss`, `CindakuSpawner`, `BossHealthBar`, `CindakuArenaContext`, and `Cindaku_GreyboxHitbox` | Existing, EditMode-verified; PlayMode verification pending |
| Boss implementation | `CindakuBoss` facade + `CindakuHealth`, `CindakuStateMachine`, `CindakuArenaContext`, `CindakuVisualFeedback`, `TelegraphHitboxSpawner`, and modular `Attacks/*` (including `PhantomPack` and 5% Final Standoff entry blowback) in `Assets/Scripts/Boss/Cindaku/` | Existing, EditMode-verified; PlayMode verification pending |
| Save / profile system | `SaveManager`, `SaveProfileData` (including dialogue/route tracking), `SaveProfileStorage` + `SaveSystemTests.cs` | Existing, EditMode-verified; PlayMode verification pending |
| Character dialogue | `DialogueManager`, `DialogueUI`, `DialogueSequenceSelector`, `Speaker_*.asset`, and `Seq_*.asset` sequences | Existing, EditMode-verified; PlayMode verification pending |
| Character-associated power-ups | Puteri Tujuh `BoonManager`, `BoonOrbSpawner` (dialogue-before-boon), `BoonSelectionUI` (route tier unlocking), `PlayerBoonRuntime` | Existing, EditMode-verified; PlayMode verification pending |

## 2. Enemy spawning architecture

The current architecture is scene-configured:

- Each standard encounter room is a separate Unity scene.
- Each scene holds its own `EnemySpawner` component.
- Configure each scene's `EnemySpawner` in the Unity Inspector.
- **Only `EnemySpawner` handles enemy population.**

Planned future enhancements include more spawn shapes and multi-type enemy spawning. Do not assume these are implemented.

Never add a second enemy-population path (such as ad hoc scene placement or unrelated scripts) without an explicit architecture decision.

## 3. Encounter-room inventory

| Environment | What is known | What remains to verify |
|---|---|---|
| Standard room 1 | Separate scene; shared room template | Spawner setup, playability, encounter completion |
| Standard room 2 | Separate scene; shared room template | Spawner setup, playability, encounter completion |
| Standard room 3 | Separate scene; shared room template | Spawner setup, playability, encounter completion |
| Standard room 4 | Separate scene; shared room template | Spawner setup, playability, encounter completion |
| Standard room 5 | Separate scene; shared room template | Spawner setup, playability, encounter completion |
| Boss arena | Wired with `CindakuBoss` / `CindakuSpawner` / `BossHealthBar` | PlayMode tuning across Phases 1–3 + Final Standoff, and Track B audiovisual polish |

A room scene is not complete until its spawn setup, combat, clear condition, and transitions pass testing.

## 4. Important unknowns

Leave these open until verified:

- Whether all five standard rooms run from start to encounter completion.
- Whether all room spawners have valid Inspector setups.
- Whether a scene-selection or progression flow connects the rooms.
- Whether a full start-to-finish game loop exists.
- The exact boss concept, moveset, and required cultural/narrative role.
- The exact count of characters and powers needed for the first release.
- The professor's full acceptance criteria beyond the required boss encounter.
- Packaging, performance, build, and testing status.

## 5. Verification checklist

- [ ] Open the project in the target Unity version without blocking errors.
- [ ] Play each of the five standard encounter scenes.
- [ ] Verify each scene's `EnemySpawner` Inspector setup.
- [ ] Verify that only `EnemySpawner` spawns enemies.
- [ ] Verify encounter start, wave progression, and clear conditions.
- [ ] Verify player death and failure handling.
- [ ] Verify scene transitions and the full game flow.
- [ ] PlayMode-verify Cindaku Phases 1–3, Final Standoff, and Player blowback / Dash Ukemi in `Dungeon Boss.unity`.
- [ ] Build and test a standalone executable.
