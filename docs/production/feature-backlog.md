# Feature Backlog

> **Last updated:** 2026-12-14  
> **Ordering:** Follows the priority order supplied by the project owner.

This ranking shows current priority order, not a claim that every feature is fully scoped or estimated.

## Priority 1 — Character dialogue system for lore and cultural elements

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

## Priority 2 — Functional boss encounter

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

## Priority 3 — Character-associated power-up system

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

## Priority 4 — Multiple enemy types

**Current state:** Implemented; EditMode & PlayMode-verified (`EnemyCharger`, `EnemyRanged`, `EnemyBrute`, `EnemyProjectile`, and prefabs in `Assets/Prefabs/Enemies/` configured across `Dungeon 1`–`5`).

**Design intent:** Add distinct enemy archetypes that create different combat situations.

**Architecture constraint:** Only `EnemySpawner` controls enemy population. Configure each room's spawner in that scene's Inspector.

**Scope guardrails:**
- Prefer a few mechanically distinct archetypes over cosmetic variants.
- Reuse shared health, damage, and movement systems where practical.
- Spawn new enemy types only through `EnemySpawner`.

**Acceptance criteria:** Define after selecting the final enemy archetypes.

## Priority 5 — Better common enemy AI

**Current state:** Implemented; EditMode & PlayMode-verified (`Enemy.cs` updated with `EnemyAIState` (`Idle`, `Chase`, `Strafe`, `Telegraph`, `Attack`, `Recovery`, `Staggered`), `OverlapSphereNonAlloc` separation, and knockback resistance).

**Design intent:** Improve common-enemy behavior to create readable, engaging combat.

**Scope guardrails:**
- Improve only behaviors that raise encounter quality.
- Do not build a general AI framework without a clear need.
- Keep AI behavior compatible with the existing enemy and spawner setup.

**Acceptance criteria:** Define after testing the current AI and logging its gaps.

## Priority 6 — More sophisticated spawning algorithm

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
