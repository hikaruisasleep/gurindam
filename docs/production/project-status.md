# Project Status

> **Last updated:** 2026-12-15  
> **Milestone:** Vertical Slice (`0.1-vslice`) — **Complete**  
> **Confidence:** EditMode-verified (including `BoonSystemEdgeCaseTests` 16/16 and `CindakuAndFlowTests` 11/11) and in-Editor PlayMode-verified on `dev` (`aaddf6e`, `34961ee`, `926e785`, `2a86402`, `ab62001`).

## 1. Project snapshot

| Area | Known state | Status |
|---|---|---|
| Player character | One playable character | Existing |
| Player movement | Movement + `PlayerBlowback` (3-stage `Launch` → `Grounded` → `Getup`, Dash Ukemi tech, major/minor damage threshold + rolling accumulation window) + in-place `NORMAL HUMAN PACK` locomotion clips (`Running Forward`, `Running Backward`, and 4-way `standing aim walk`) | Implemented; EditMode-verified; PlayMode regression pending |
| Melee combat | Melee combat system (`Hurtbox` `Renderer` components intentionally disabled) | Implemented; EditMode & PlayMode-verified |
| Ranged combat | Ranged combat system | Implemented; EditMode-verified; PlayMode regression pending |
| Common enemy | `Enemy` AI state machine (`Idle`, `Chase`, `Strafe`, `Telegraph`, `Attack`, `Recovery`, `Staggered`) with separation | Implemented; EditMode & PlayMode-verified |
| Multiple enemy types | `EnemyCharger`, `EnemyRanged`, `EnemyBrute`, `EnemyProjectile` + prefabs in `Assets/Prefabs/Enemies/` | Implemented; EditMode & PlayMode-verified |
| Enemy spawning | `EnemySpawner` + `SpawnPatternCalculator` (7 patterns, mixed `WaveSpawnEntry` composition, anti-overlap) wired across `Dungeon 1`–`5` | Implemented; EditMode & PlayMode-verified |
| Standard encounter rooms | Five scenes (`Dungeon 1`–`5`) wired with `EnemySpawner`, `SceneDoor` (`Door_To_X`, runtime `onAllWavesCompleted` auto-binding + `Repair SceneDoor Event Wiring` utility), `EnemySpawner`-owned `BoonOrbSpawner` (all 7 Puteri pools), child `BoonManager` on `Game Manager.prefab`, `EventSystem` (`InputSystemUIInputModule`), `DialogueCanvas`, `BoonSelectionCanvas`, and `GOver` | Implemented; EditMode & PlayMode-verified |
| Boss arena (`Dungeon Boss.unity`) | Scene wired with `CindakuBoss`, `CindakuSpawner`, `BossHealthBar`, `CindakuArenaContext`, `CindakuModel` + `Cindaku.controller`, `EventSystem` (`InputSystemUIInputModule`), `DialogueCanvas`, `VictoryScreenCanvas.prefab`, and `PlayerBoonRuntime` | Implemented; EditMode & PlayMode-verified |
| Boss implementation | `CindakuBoss` facade + `CindakuHealth`, `CindakuStateMachine`, `CindakuArenaContext`, `CindakuVisualFeedback`, `CindakuAnimatorController`, `TelegraphHitboxSpawner`, and modular `Attacks/*` in `Assets/Scripts/Boss/Cindaku/` | Implemented; EditMode & PlayMode-verified |
| Save / profile system | `SaveSelectionUI`, 3-slot `SaveProfileStorage.TryInspectSlot`, `SaveProfileData.runsCleared`/`totalDeaths`, `SaveSelectionUISetupUtility`, `save-selection.unity`, and `SaveSystemTests.cs` | Implemented; EditMode & PlayMode-verified |
| Victory screen & Ending scene (`Ending.unity`) | `VictoryScreenUI`, `BoonManager.GetActiveBoonSummaries`, `GameEndingController`, `VictoryAndEndingSetupUtility`, `Seq_Ending_Epilogue.asset`, `Assets/Scenes/Ending.unity`, and `VictoryAndEndingTests.cs` | Implemented; EditMode & PlayMode-verified |
| Arena respawn dialogue (`Arena.unity`) | `RunStateManager` pending respawn flag, `PlayerDeathHandler` `RecordDeath()` + `GOver` `ReturnToArenaButton`, `ArenaRespawnDialogueTrigger`, `Speaker_Placeholder.asset`, `Seq_Arena_Respawn_First.asset`, `Seq_Arena_Respawn_Repeat.asset`, and `ArenaRespawnDialogueTests.cs` | Implemented; EditMode & PlayMode-verified |
| Character dialogue | `DialogueManager` (re-entry & stacked-pause grace guards), `DialogueUI`, `DialogueSequenceSelector`, `9` `Speaker_*.asset` (7 Puteri, Cindaku, Placeholder), `21` Lean English Puteri boon `Seq_*.asset`, `7` `Hub/Seq_*_Hub_Intro.asset`, `Seq_Arena_Respawn_*`, `Seq_Ending_Epilogue`, and `Seq_Cindaku_BossIntro` wired across `Arena`, `Ending`, `Dungeon 1`–`5`, and `Dungeon Boss` | Implemented; EditMode & PlayMode-verified |
| Dialogue portraits | Placeholder blank 512x512 RGBA PNG sprites (`Assets/Art/UI/Portraits/Portrait_*.png`, Git LFS) wired to `Speaker_*.asset` files and `DialogueCanvas.prefab` (`preserveAspect = true`); ready for drop-in final art swap | Implemented (placeholder scope); EditMode & PlayMode-verified |
| Character-associated power-ups | Puteri Tujuh `BoonManager` (dedicated child GO on `Game Manager.prefab`), `BoonOrbSpawner` (all 7 Puteri dialogue-before-boon on `EnemySpawner`), `BoonOrb` (world-space 2-line Puteri boon title + `[F]` prompt, `Interact` action with `F` + Gamepad South fallback and `GameplayTimeController.HasActivePause` guard), `BoonSelectionUI` (route tier unlocking + runtime `EventSystem` fallback), `PlayerBoonRuntime` wired into `Dungeon 1`–`5` | Implemented; EditMode & PlayMode-verified |
| Arena hub NPCs | `7` static `.blend` `NPC_Puteri_*.prefab` instances under `PuteriTujuh_NPCs` in `Arena.unity`, `PuteriNpcInteractable`, `HubInteractionController`, `InteractionPromptCanvas.prefab` (`[F]` prompt above Health Bar), and shared `DialogueCanvas.prefab` | Implemented (lean hub scope); EditMode & PlayMode-verified |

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

## 4. Important unknowns and known issues

Leave these open until verified or resolved:

- Save creation and deletion flow in `save-selection.unity` (manual verification pending).
- Options/Settings menu (still empty and untested).
- Intermittent player jumping/flying physics bug (still occurs during play; no predictable repro yet).
- Whether standalone build packaging and performance meet target-machine expectations.
- The professor's full acceptance criteria beyond the required boss encounter.

## 5. Verification checklist

- [x] Open the project in the target Unity version without blocking errors.
- [x] Play each of the five standard encounter scenes (`Dungeon 1`–`5`).
- [x] Verify each scene's `EnemySpawner` Inspector setup.
- [x] Verify that only `EnemySpawner` spawns enemies.
- [x] Verify encounter start, wave progression, and clear conditions (`SceneDoor` unlock + `BoonOrbSpawner` + Dialogue + Portraits + Boon selection verified in `Dungeon 1` & `Dungeon 3`; Arena Puteri hub interactions verified in `Arena.unity`).
- [x] Verify player death and failure handling (`GOver` + `ReturnToArenaButton` + Arena respawn dialogue verified in PlayMode).
- [x] Verify scene transitions and the full game flow (`Arena` → `Dungeon 1`–`5` → `Dungeon Boss` → Victory → `Ending` manually verified; save creation/deletion untested and options menu still empty/untested).
- [x] PlayMode-verify Cindaku Phases 1–3, Final Standoff, and animations in `Dungeon Boss.unity` (Player blowback / Dash Ukemi combat regression pending manual playtest).
- [x] Build and test a standalone executable (`Builds/0.1-vslice`).
