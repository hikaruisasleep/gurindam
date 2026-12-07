# Feature Backlog

> **Last updated:** 2026-12-07  
> **Ordering:** Preserves the priority order supplied by the project owner.

The ranking below is the current priority order, not a claim that every feature has already been fully estimated or decomposed.

## Priority 1 — Character dialogue system for lore and cultural elements

**Current state:** Existing, EditMode-verified; in-Editor PlayMode verification pending (`DialogueManager`, `DialogueUI`, `DialogueSequenceSelector`, `SaveProfileData` seen-dialogue persistence, `Speaker_*.asset`, and 5 authored `Seq_*.asset` sequences).

**Design intent:** Hades-style character conversations, where characters have identity, personality, authored dialogue, and continuity across encounters.

Dialogue and power acquisition are intended to work together. Characters should not be reduced to generic lore terminals or disconnected upgrade vendors.

**Initial scope to define:**
- Character presentation and dialogue UI.
- Starting, advancing, and ending a conversation.
- Authored dialogue sequences.
- Character-specific dialogue content.
- Conditions for making dialogue available.
- Persistent tracking of relevant conversation/progression state.
- Integration with the character-associated power system.

**Scope guardrails:**
- No procedural dialogue generation.
- No full relationship simulator unless required by the authored narrative.
- No branching narrative framework beyond what the actual dialogue content needs.
- Keep the initial cast and conversation count deliberately small.

**Acceptance criteria:** To be defined from the actual narrative and academic requirements.

## Priority 2 — Functional boss encounter

**Current state:** Existing, EditMode-verified; in-Editor PlayMode verification pending (`CindakuBoss`, `CindakuHealth`, `CindakuStateMachine`, `CindakuArenaContext`, `CindakuVisualFeedback`, `BossAttackHitbox`, `TelegraphHitboxSpawner`, modular `Attacks/*`, `CindakuSpawner`, and `CindakuBossTests.cs`).

**Required work areas:**
- Boss entity and health/damage integration.
- Encounter initialization and spawning.
- Boss state / AI logic.
- At least one functional, readable attack pattern.
- Telegraphing and attack resolution.
- Damage, defeat, and encounter-completion handling.
- Integration with the game's overall flow.

**Scope guardrails:**
- A functional, readable encounter takes priority over a large moveset.
- Additional phases and attacks are optional unless required by the final design or professor.
- Boss implementation must be tested in the existing colosseum scene.

**Acceptance criteria:** The player can enter the arena, fight the boss, understand and respond to its attack, defeat it, and reach a clear completion state.

## Priority 3 — Character-associated power-up system

**Current state:** Existing, EditMode-verified; in-Editor PlayMode verification pending (Puteri Tujuh `BoonManager`, `BoonDefinition`, `BoonSelectionUI` with route-tier unlocking & rarity scaling, `BoonOrbSpawner` dialogue-before-boon hookup, `PlayerBoonRuntime`, and `SaveProfileData` route persistence).

**Design intent:** A character-route progression system inspired by Hades and Elysian Realm's repeated selection of a character's powers.

There is one playable protagonist. Other characters are sources of powers. Repeatedly accepting powers associated with a character advances that character's route and unlocks stronger powers.

**Core loop:**
1. The player encounters or interacts with a character.
2. The character presents an available power or selection.
3. The player chooses a power associated with that character.
4. The acquired power changes the player's combat capabilities.
5. The choice advances that character's route progression.
6. Route progression unlocks stronger tiers or additional powers.
7. Later dialogue can acknowledge the player's route progression.

**Initial scope recommendation:**
- A small number of characters.
- A small, authored power pool per character.
- A simple route progression counter or equivalent.
- A limited number of unlock tiers.
- Clear prerequisites and readable power effects.
- Persistence appropriate to the intended run / encounter structure.

**Scope guardrails:**
- Do not build a huge boon catalogue.
- Do not build a complex synergy graph for the first release.
- Do not add a relationship/affinity simulation unless it is necessary.
- Keep power effects compatible with the existing combat architecture.

**Acceptance criteria:** To be defined after the run/encounter persistence model and initial character roster are confirmed.

## Priority 4 — Multiple enemy types

**Current state:** Existing, EditMode-verified; in-Editor PlayMode verification pending (`EnemyCharger`, `EnemyRanged`, `EnemyBrute`, `EnemyProjectile`, and prefabs in `Assets/Prefabs/Enemies/`).

**Design intent:** Add distinct enemy archetypes that create meaningfully different encounter situations.

**Architecture constraint:** Enemy population remains exclusively controlled by `EnemySpawner`. Each room's spawner is configured through that scene's Inspector.

**Scope guardrails:**
- Prefer a small number of mechanically distinct archetypes over many cosmetic variants.
- Reuse common health, damage, and other suitable shared infrastructure where practical.
- New enemy types must be spawnable through the existing `EnemySpawner` architecture.

**Acceptance criteria:** To be defined after enemy archetypes are selected.

## Priority 5 — Better common enemy AI

**Current state:** Existing, EditMode-verified; in-Editor PlayMode verification pending (`Enemy.cs` upgraded with `EnemyAIState` (`Idle`, `Chase`, `Strafe`, `Telegraph`, `Attack`, `Recovery`, `Staggered`), `OverlapSphereNonAlloc` separation, and knockback resistance).

**Design intent:** Improve common-enemy behavior enough to create readable, engaging combat.

**Scope guardrails:**
- Improve only behaviors that materially improve encounter quality.
- Avoid building a generalized AI framework without a demonstrated need.
- Keep behavior compatible with the existing enemy and spawning architecture.

**Acceptance criteria:** To be defined after the current AI is tested and its shortcomings are documented.

## Priority 6 — More sophisticated spawning algorithm

**Current state:** Existing, EditMode-verified; in-Editor PlayMode verification pending (`EnemySpawner` + `SpawnPatternCalculator` supporting 7 patterns, mixed `WaveSpawnEntry` composition, and anti-overlap spacing).

**Potential enhancements:**
- Additional spawn geometries.
- Support for different enemy types.
- More expressive per-wave composition and configuration, if needed.

**Architecture constraint:** `EnemySpawner` remains the sole authority for enemy population. Each room retains its own Inspector-configured spawner.

**Scope guardrails:**
- Do not refactor to a centralized encounter database or introduce ScriptableObjects solely for architectural neatness.
- Add only the spawning capabilities required by actual encounter designs.
- Do not let spawning sophistication delay the boss or dialogue deliverables.

**Acceptance criteria:** To be defined based on the final encounter designs.

## Backlog management rules

- Preserve the priority ordering unless an explicit decision changes it.
- Every feature must have a testable acceptance criterion before being called complete.
- A feature can be reduced in scope without being silently redefined as complete.
- Record changes to priority or release commitment in `decision-log.md`.
