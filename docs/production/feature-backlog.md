# Feature Backlog

> **Last updated:** 2026-12-15  
> **Ordering:** Open features are ordered by end-to-end game-loop criticality and technical dependencies (`2026-12-14`), followed by completed features.

This ranking shows current priority order, not a claim that every feature is fully scoped or estimated.

## Open Backlog (Planned)

### Priority 1 — Cindaku pre-fight dialogue

**Current state:** Planned (`Seq_Cindaku_BossIntro.asset`, `Speaker_Cindaku.asset`, and `DialogueCanvas` exist in `Dungeon Boss.unity`, but `CindakuSpawner` starts the encounter on a fixed timer without playing the intro sequence).

**Required work areas:**
- Play `Seq_Cindaku_BossIntro.asset` through `DialogueManager` / `DialogueUI` before `CindakuSpawner` calls `CindakuBoss.StartEncounter()`.
- Hold boss combat and timers while the intro dialogue is active.
- Start Phase 1 immediately when the player finishes the final line (with optional skip/repeat rules via `SaveProfileData`).

**Scope guardrails:**
- Keep the existing `CindakuSpawner` and `CindakuBoss.StartEncounter()` contract intact.
- Do not add mid-fight dialogue interruptions during Phase transitions unless explicitly requested.

**Acceptance criteria:** Entering `Dungeon Boss.unity` plays `Seq_Cindaku_BossIntro.asset` through `DialogueUI`, and `CindakuBoss` begins Phase 1 immediately after the final line closes.

### Priority 2 — Pause menu Restart and Quit confirmation dialog

**Current state:** Implemented; EditMode-verified; PlayMode verification pending (`PauseMenuManager` builds and shows a `ConfirmDialog` inside `PauseOverlay` warning that restarting or quitting forfeits the current run; `Cancel` and first `Escape`/`Start` close the dialog without unpausing; verified by `CindakuAndFlowTests`).

**Required work areas:**
- Add a confirmation dialog inside `PauseOverlay` (`Game UI.prefab`) triggered by `Restart` and `Quit to Menu`.
- Warn the player that confirming forfeits the current run.
- Keep `Confirm` and `Cancel` buttons working cleanly while paused (`Time.timeScale == 0f`) without leaking pause state.

**Scope guardrails:**
- Reuse `PauseMenuManager` and `PauseOverlaySetupUtility`; do not add a separate modal manager.

**Acceptance criteria:** Clicking `Restart` or `Quit to Menu` in the pause menu opens a confirmation dialog. Selecting `Cancel` returns to the pause menu; selecting `Confirm` executes the chosen action cleanly.

## Completed Backlog (Implemented; EditMode & PlayMode-verified)

### Completed 1 — Character dialogue system for lore and cultural elements

**Current state:** Implemented; EditMode & PlayMode-verified (`DialogueManager`, `DialogueUI`, `DialogueSequenceSelector`, `SaveProfileData` seen-dialogue persistence, `Speaker_*.asset`, and 5 authored `Seq_*.asset` sequences wired into `Dungeon 1`–`5` and `Dungeon Boss`).

**Design intent:** Hades-style character conversations where characters have identity, personality, authored lines, and continuity across runs.

Dialogue and power acquisition work together. Do not reduce characters to generic lore terminals or plain upgrade vendors.

**Initial scope to define:**
- Character presentation and dialogue UI.
- Starting, advancing, and ending a conversation.
- Authored dialogue sequences.
- Character-specific dialogue lines.
- Conditions that unlock each sequence.
- Persistent tracking of conversation and progression state.
- Integration with the character power-up system.

**Scope guardrails:**
- No procedural dialogue generation.
- No full relationship simulator unless the narrative requires it.
- No branching framework beyond what authored dialogue needs.
- Keep the initial cast and conversation count small.

**Acceptance criteria:** Define from the narrative and academic requirements.

### Completed 2 — Functional boss encounter

**Current state:** Implemented; EditMode & PlayMode-verified (`CindakuBoss`, `CindakuHealth`, `CindakuStateMachine`, `CindakuArenaContext`, `CindakuVisualFeedback`, `CindakuAnimatorController`, `TelegraphHitboxSpawner`, modular `Attacks/*`, `CindakuSpawner`, `CindakuModel` + `Cindaku.controller`, and `CindakuBossTests.cs`).

**Required work areas:**
- Boss entity and health/damage integration.
- Encounter setup and spawning.
- Boss state and AI logic.
- At least one functional, readable attack pattern.
- Telegraphing and attack resolution.
- Damage, defeat, and completion handling.
- Integration with the full game flow.

**Scope guardrails:**
- Prioritize a functional, readable fight over a large moveset.
- Extra phases and attacks are optional unless required by the design or professor.
- Test the boss inside the existing colosseum scene.

**Acceptance criteria:** The player enters the arena, fights the boss, reads and responds to its attacks, defeats it, and reaches a clear completion state.

### Completed 3 — Character-associated power-up system

**Current state:** Implemented; EditMode & PlayMode-verified (Puteri Tujuh `BoonManager`, `BoonDefinition`, `BoonSelectionUI` with route-tier unlocking, rarity scaling, and runtime `EventSystem` fallback, `BoonOrb` world-space Puteri boon title + `[F]` prompt, `BoonOrbSpawner` dialogue-before-boon hookup, `PlayerBoonRuntime`, and `SaveProfileData` route persistence wired into `Dungeon 1`–`5` with scene `EventSystem` objects).

**Design intent:** A character-route progression system inspired by Hades and Elysian Realm's repeated selection of one character's powers.

There is one playable protagonist. Other characters grant powers. Accepting powers from a character advances that character's route and unlocks stronger powers.

**Core loop:**
1. The player meets or speaks with a character.
2. The character offers a power selection.
3. The player chooses a power from that character.
4. The power modifies the player's combat abilities.
5. The choice advances that character's route progress.
6. Route progress unlocks stronger tiers or more powers.
7. Later dialogue can reference the player's route progress.

**Initial scope recommendation:**
- A small cast of characters.
- A small, authored power pool per character.
- A simple route progress counter.
- A small number of unlock tiers.
- Clear prerequisites and readable power effects.
- Persistence matched to the run and encounter structure.

**Scope guardrails:**
- Do not build a large boon catalogue.
- Do not build a complex synergy graph for the first release.
- Do not add a relationship or affinity simulator unless needed.
- Keep power effects compatible with the existing combat system.

**Acceptance criteria:** Define after confirming the run persistence model and initial character roster.

### Completed 4 — Multiple enemy types

**Current state:** Implemented; EditMode & PlayMode-verified (`EnemyCharger`, `EnemyRanged`, `EnemyBrute`, `EnemyProjectile`, and prefabs in `Assets/Prefabs/Enemies/` configured across `Dungeon 1`–`5`).

**Design intent:** Add distinct enemy archetypes that create different combat situations.

**Architecture constraint:** Only `EnemySpawner` controls enemy population. Configure each room's spawner in that scene's Inspector.

**Scope guardrails:**
- Prefer a few mechanically distinct archetypes over cosmetic variants.
- Reuse shared health, damage, and movement systems where practical.
- Spawn new enemy types only through `EnemySpawner`.

**Acceptance criteria:** Define after selecting the final enemy archetypes.

### Completed 5 — Better common enemy AI

**Current state:** Implemented; EditMode & PlayMode-verified (`Enemy.cs` updated with `EnemyAIState` (`Idle`, `Chase`, `Strafe`, `Telegraph`, `Attack`, `Recovery`, `Staggered`), `OverlapSphereNonAlloc` separation, and knockback resistance).

**Design intent:** Improve common-enemy behavior to create readable, engaging combat.

**Scope guardrails:**
- Improve only behaviors that raise encounter quality.
- Do not build a general AI framework without a clear need.
- Keep AI behavior compatible with the existing enemy and spawner setup.

**Acceptance criteria:** Define after testing the current AI and logging its gaps.

### Completed 6 — More sophisticated spawning algorithm

**Current state:** Implemented; EditMode & PlayMode-verified (`EnemySpawner` + `SpawnPatternCalculator` supporting 7 patterns, mixed `WaveSpawnEntry` composition, and anti-overlap spacing across `Dungeon 1`–`5`).

**Potential enhancements:**
- More spawn geometries.
- Support for mixed enemy types.
- More flexible per-wave setup if needed.

**Architecture constraint:** `EnemySpawner` remains the sole authority for enemy population. Each room keeps its own Inspector-configured spawner.

**Scope guardrails:**
- Do not refactor to a central encounter database or add ScriptableObjects just for neatness.
- Add only the spawn features that actual encounters require.
- Do not let spawner work delay boss or dialogue deliverables.

**Acceptance criteria:** Define from the final encounter designs.

### Completed 7 — Proper save/load UI

**Current state:** Implemented; EditMode & PlayMode-verified (`SaveSelectionUI`, 3-slot `SaveProfileStorage.TryInspectSlot`, `SaveProfileData.runsCleared`/`totalDeaths`, `SaveSelectionUISetupUtility`, `save-selection.unity`, and `SaveSystemTests`).

**Required work areas:**
- List 3 profile slots in `save-selection.unity` from `SaveManager` / `SaveProfileStorage` with slot status (`Empty`, `Valid`, or `Corrupt`) and metadata (`runsCleared`, `totalDeaths`, heritage points, and route progress).
- Wire Create, Load, and Delete (with confirmation prompt) actions to `SaveManager`.
- Show clear error feedback and recovery/delete options when a slot fails validation.

**Acceptance criteria:** The player can create, inspect, load, and delete save profiles across 3 slots in `save-selection.unity`, and loading a profile restores persisted state cleanly.

### Completed 8 — Victory screen

**Current state:** Implemented; EditMode & PlayMode-verified (`VictoryScreenUI`, `BoonManager.GetActiveBoonSummaries`, `VictoryScreenCanvas.prefab` in `Dungeon Boss.unity`, and `VictoryAndEndingTests`).

**Required work areas:**
- Bind `VictoryScreenUI` to `CindakuBoss.OnBossDefeated` in `Dungeon Boss.unity`.
- Show boss defeat status, active boons, and Puteri route progress.
- Add navigation buttons to continue to `Ending.unity`, return to `Arena.unity`, or return to `mainmenu.unity`, releasing `GameplayTimeController` pauses on exit.

**Acceptance criteria:** Defeating Cindaku opens the victory overlay cleanly, pauses gameplay without leaking time scale, and transitions out without softlocking.

### Completed 9 — Game ending

**Current state:** Implemented; EditMode & PlayMode-verified (`GameEndingController`, `VictoryAndEndingSetupUtility`, `Seq_Ending_Epilogue.asset`, `Assets/Scenes/Ending.unity` registered in `EditorBuildSettings.scenes`, and `VictoryAndEndingTests`).

**Required work areas:**
- Play `Seq_Ending_Epilogue.asset` through `DialogueManager` / `DialogueUI` in `Ending.unity`, then show the credits overlay.
- Record run-clear state (`runsCleared`) in `SaveProfileData` via `SaveManager`.
- Provide clean transitions back to `Arena.unity` or `mainmenu.unity`.

**Acceptance criteria:** After continuing from the victory screen, `Ending.unity` plays the epilogue and credits, saves run-clear progress, and returns cleanly to the menu or hub.

### Completed 10 — Dialogue on Arena respawn

**Current state:** Implemented; EditMode & PlayMode-verified (`RunStateManager` pending respawn flag, `PlayerDeathHandler` `RecordDeath()` + `GOver` `ReturnToArenaButton`, `ArenaRespawnDialogueTrigger`, `Speaker_Placeholder.asset`, `Seq_Arena_Respawn_First.asset`, `Seq_Arena_Respawn_Repeat.asset` in `Arena.unity`, and `ArenaRespawnDialogueTests`).

**Required work areas:**
- Track post-death return state in `RunStateManager` when `PlayerDeathHandler` returns from `GOver` to `Arena.unity`.
- Trigger `Seq_Arena_Respawn_First.asset` or `Seq_Arena_Respawn_Repeat.asset` once through `DialogueManager` / `DialogueUI` via `ArenaRespawnDialogueTrigger`.
- Consume the pending respawn flag so initial game boot and normal hub visits do not replay the sequence.

**Acceptance criteria:** After player death and return to `Arena.unity`, the respawn dialogue plays once through `DialogueUI` and clears its flag so unrelated loads stay silent.

### Completed 11 — Boon dialogue lines (approved lean scope)

**Current state:** Implemented; EditMode & PlayMode-verified (`21` English-only `Seq_<Puteri>_*.asset` files — `3` per Puteri: `Intro` repeatable fallback at `minRoute=0`, `Route1` at `minRoute=1`, `Route2` at `minRoute=3` — authored via `PuteriBoonDialogueAuthoringUtility`, wired into `EnemySpawner.BoonOrbSpawner` across `Dungeon 1`–`5.unity` via `DungeonBacklogWiringUtility`, `BoonOrb` world-space Puteri title + `[F]` prompt unified on `Interact` / `F` + Gamepad South, `EventSystem` wired across `Dungeon 1`–`5` and `Dungeon Boss`, `BoonManager` isolated on a dedicated child GameObject of `Game Manager.prefab`, and verified by `BoonDialogueAssetIntegrityTests`, `BoonSystemEdgeCaseTests`, and `Dungeon 1.unity` PlayMode).

**Approved scope note:** Reduced to lean `3` sequences per Puteri in English only (keeping proper names, without Malay couplets or Tier 3 / separate repeat assets) per the `2026-12-14` scope decision in [decision-log.md](decision-log.md).

**Acceptance criteria:** Every Puteri `BoonOrb` plays an authored dialogue sequence before `BoonSelectionUI` opens, and route tiers `0`, `1`, and `3` select progression-specific lines without returning `null`.

### Completed 12 — Boon dialogue portraits (approved placeholder scope)

**Current state:** Implemented; EditMode & PlayMode-verified (placeholder blank 512x512 RGBA PNG sprites in `Assets/Art/UI/Portraits/Portrait_*.png` tracked via Git LFS, configured as `Sprite` without mipmaps and wired to `Speaker_*.asset` files including `Speaker_Placeholder.asset` via `DialoguePortraitUtility`, `DialogueCanvas.prefab` + `DialogueUI.Awake()` enforce `preserveAspect = true`, verified by `DialoguePortraitAssetTests` + `Arena.unity` / `Dungeon 1.unity` PlayMode screenshots).

**Approved scope note:** Uses clean dark-parchment/gold-bordered placeholder blank portrait cards ready for drop-in art replacement later (preserving `.meta` GUIDs) per the `2026-12-14` scope decision in [decision-log.md](decision-log.md). Final character artwork remains a Track B art swap.

**Acceptance criteria:** Every dialogue line displays its speaker's assigned portrait sprite in `DialogueUI` with `preserveAspect = true`, no distortion, and no missing-sprite blanks.

### Completed 13 — Arena Puteri interactions (approved lean hub scope)

**Current state:** Implemented; EditMode & PlayMode-verified (`7` `NPC_Puteri_*.prefab` assets using existing `.blend` models placed in `Arena.unity` under `PuteriTujuh_NPCs`, `7` English-only hub sequences in `Assets/ScriptableObjects/Dialogue/Sequences/Hub/Seq_<Puteri>_Hub_Intro.asset` with disjoint `hub_*` IDs, `PuteriNpcInteractable` + `HubInteractionController` + `InteractionPromptUI` in `InteractionPromptCanvas.prefab` using `F` + Gamepad South, `DialogueCanvas.prefab` shared with `ArenaRespawnDialogueTrigger` in `Arena.unity`, plus `DialogueManager` re-entry / stacked-pause 1-frame grace guard and `Player.CancelActiveCombatForModal()`, verified by `ArenaPuteriInteractionTests` + `Arena.unity` PlayMode).

**Approved scope note:** Uses `1` repeatable English hub sequence per Puteri and static `.blend` poses with smooth yaw-turn toward the player (no hub animations or `.fbx` conversion) per the `2026-12-14` scope decision in [decision-log.md](decision-log.md).

**Acceptance criteria:** The player approaches any of the seven Puteri in `Arena.unity`, sees the `[F]` prompt above the HUD, plays and advances the hub conversation with portrait display and pause protection, and persists seen state cleanly across saves.

## Backlog management rules

- Keep this priority order unless an explicit decision changes it.
- Give each feature a testable acceptance criterion before calling it complete.
- You can reduce a feature's scope, but never silently redefine reduced scope as complete.
- Record priority or scope changes in `decision-log.md`.
