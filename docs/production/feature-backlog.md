# Feature Backlog

> **Last updated:** 2026-12-14  
> **Ordering:** Open features are ordered by end-to-end game-loop criticality and technical dependencies (`2026-12-14`), followed by completed features.

This ranking shows current priority order, not a claim that every feature is fully scoped or estimated.

## Open Backlog (Planned)

### Priority 1 — Proper save/load UI

**Current state:** Planned (`SaveManager`, `SaveProfileStorage`, and `save-selection.unity` exist, but `save-selection.unity` needs a complete player-facing save/load interface).

**Required work areas:**
- Upgrade `save-selection.unity` to list profiles from `SaveManager` / `SaveProfileStorage` with metadata (profile name, play time, heritage points, route progress, and last scene).
- Wire Create, Load, and Delete (with confirmation prompt) actions to `SaveManager`.
- Show clear error feedback if a profile is corrupt or fails validation, and allow fallback/recovery handling.

**Scope guardrails:**
- Use `SaveManager` and `SaveProfileStorage` directly without bypassing `SaveProfileData` validation.
- Keep slot layout simple and readable (fixed or clean scrollable list).

**Acceptance criteria:** The player can create, inspect, load, and delete save profiles in `save-selection.unity`, and loading a profile restores its persisted state into gameplay cleanly.

### Priority 2 — Cindaku pre-fight dialogue

**Current state:** Planned (`Seq_Cindaku_BossIntro.asset`, `Speaker_Cindaku.asset`, and `DialogueCanvas` exist in `Dungeon Boss.unity`, but `CindakuSpawner` starts the encounter on a fixed timer without playing the intro sequence).

**Required work areas:**
- Play `Seq_Cindaku_BossIntro.asset` through `DialogueManager` / `DialogueUI` before `CindakuSpawner` calls `CindakuBoss.StartEncounter()`.
- Hold boss combat and timers while the intro dialogue is active.
- Start Phase 1 immediately when the player finishes the final line (with optional skip/repeat rules via `SaveProfileData`).

**Scope guardrails:**
- Keep the existing `CindakuSpawner` and `CindakuBoss.StartEncounter()` contract intact.
- Do not add mid-fight dialogue interruptions during Phase transitions unless explicitly requested.

**Acceptance criteria:** Entering `Dungeon Boss.unity` plays `Seq_Cindaku_BossIntro.asset` through `DialogueUI`, and `CindakuBoss` begins Phase 1 immediately after the final line closes.

### Priority 3 — Victory screen

**Current state:** Planned (`CindakuBoss.OnBossDefeated` fires on defeat in `Dungeon Boss.unity`, but no victory UI overlay is wired to handle completion).

**Required work areas:**
- Create a victory overlay UI and bind it to `CindakuBoss.OnBossDefeated` in `Dungeon Boss.unity`.
- Display run summary details (boss defeated status, active boons, and Puteri route progress).
- Add navigation buttons to continue to the ending, return to `Arena.unity`, or return to `mainmenu.unity`, releasing any `GameplayTimeController` pause on exit.

**Scope guardrails:**
- Reuse `GameplayTimeController` so time scale resets cleanly across scene transitions.
- Keep the summary screen focused on clear run outcomes rather than full leaderboard analytics.

**Acceptance criteria:** Defeating Cindaku displays the victory screen cleanly, pauses gameplay without leaking time scale, and lets the player transition out without softlocking.

### Priority 4 — Game ending

**Current state:** Planned (No post-Cindaku ending sequence, epilogue, or credits flow exists yet).

**Required work areas:**
- Author and wire the post-Cindaku ending sequence (closing dialogue or narrative epilogue and completion/credits screen).
- Record run-clear state in `SaveProfileData` via `SaveManager`.
- Transition cleanly back to `mainmenu.unity` or `Arena.unity` when the ending finishes.

**Scope guardrails:**
- Reuse `DialogueManager` / `DialogueUI` for closing lines where practical instead of building a separate cutscene framework.
- Keep ending scope achievable within the `2026-12-31` academic deadline.

**Acceptance criteria:** After defeating Cindaku and continuing past the victory state, the ending sequence plays to completion, saves run-clear progress, and returns cleanly to the menu or hub.

### Priority 5 — Boon dialogue lines

**Current state:** Planned (`Seq_*.asset` sequences exist only for `MayangSari`, `MelurSari`, `KenangaWangi`, and `Cindaku`; `BungaPurnama`, `CempakaIndah`, `TanjungEmbun`, and `KemuningEmas` have no sequences yet).

**Required work areas:**
- Author `DialogueSequence` (`Seq_*.asset`) lines for `BungaPurnama`, `CempakaIndah`, `TanjungEmbun`, and `KemuningEmas`.
- Expand route-tier follow-up sequences for `MayangSari`, `MelurSari`, and `KenangaWangi`.
- Wire all seven Puteri pools into `BoonOrbSpawner.princessDialogues`.

**Scope guardrails:**
- Keep each sequence concise and authored by hand; do not add procedural dialogue generation.
- Match each Puteri's cultural identity and boon theme.

**Acceptance criteria:** Every Puteri `BoonOrb` plays an authored dialogue sequence before opening `BoonSelectionUI`, and later route tiers select progression-specific lines.

### Priority 6 — Boon dialogue portraits

**Current state:** Planned (`Speaker_*.asset` files exist in `Assets/ScriptableObjects/Dialogue/Speakers/`, and `DialogueUI` has `portraitImage`, but speaker portrait sprites need creation and assignment).

**Required work areas:**
- Prepare portrait sprite assets for all seven Puteri and Cindaku.
- Assign each portrait sprite to its `Assets/ScriptableObjects/Dialogue/Speakers/Speaker_*.asset`.
- Verify aspect ratio, framing, and `DialogueUI.portraitImage` display across dialogue lines.

**Scope guardrails:**
- Reuse existing `DialogueUI.portraitImage` and `DialogueSpeaker` fields without changing the dialogue schema.
- One base portrait per speaker is sufficient unless emotional variants are explicitly needed.

**Acceptance criteria:** Every dialogue line displays the matching character portrait in `DialogueUI` without distortion or missing-sprite blanks.

### Priority 7 — Arena Puteri interactions

**Current state:** Planned (`NPC_7 PUTRI` character models exist in `Assets/Art/Characters/NPC_7 PUTRI/`, but interactive NPCs and `DialogueCanvas` are not placed in `Arena.unity`).

**Required work areas:**
- Place and wire interactive Puteri NPCs in `Arena.unity` using `Assets/Art/Characters/NPC_7 PUTRI/`.
- Add proximity interaction triggers and prompts that call `DialogueManager` / `DialogueUI`.
- Select sequences by route progress and seen state via `DialogueSequenceSelector` and `SaveProfileData`.

**Scope guardrails:**
- Reuse `DialogueManager`, `DialogueUI`, and `DialogueSequenceSelector` without building a separate hub dialogue system.
- Keep hub interactions focused on conversation and route continuity rather than full vendor menus.

**Acceptance criteria:** The player approaches a Puteri in `Arena.unity`, starts a conversation, advances all lines, and sees seen-dialogue state persist across runs.

### Priority 8 — Dialogue on Arena respawn

**Current state:** Planned (`PlayerDeathHandler` reloads `Arena.unity`, and `DialogueCanvas` is not yet wired to trigger a post-death respawn sequence).

**Required work areas:**
- Track post-death return state in `RunStateManager` or `SaveProfileData` when `PlayerDeathHandler` transitions back to `Arena.unity`.
- Trigger an authored respawn `DialogueSequence` through `DialogueManager` / `DialogueUI` on respawn arrival.
- Clear the pending respawn flag so normal hub visits do not replay the sequence.

**Scope guardrails:**
- Reuse `DialogueManager` and `DialogueSequenceSelector` without building a custom respawn cutscene system.
- Do not trigger respawn dialogue on initial game launch or menu return.

**Acceptance criteria:** After player death and return to `Arena.unity`, a respawn dialogue plays once through `DialogueUI`, advances cleanly, and does not replay on unrelated scene loads.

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

**Current state:** Implemented; EditMode & PlayMode-verified (Puteri Tujuh `BoonManager`, `BoonDefinition`, `BoonSelectionUI` with route-tier unlocking and rarity scaling, `BoonOrbSpawner` dialogue-before-boon hookup, `PlayerBoonRuntime`, and `SaveProfileData` route persistence wired into `Dungeon 1`–`5`).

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

## Backlog management rules

- Keep this priority order unless an explicit decision changes it.
- Give each feature a testable acceptance criterion before calling it complete.
- You can reduce a feature's scope, but never silently redefine reduced scope as complete.
- Record priority or scope changes in `decision-log.md`.
