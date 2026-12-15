# Decision Log

Record decisions that affect architecture, feature scope, or the December submission. Put newest entries first.

## 2026-12-15 — Full game-flow manual playtest findings and Hurtbox visual state

**Decision:** Record the manual full-run playtest results and add pause-exit confirmation to the open backlog:
1. **Full game flow verified (with gaps noted):** End-to-end progression (`Arena` → `Dungeon 1`–`5` → `Dungeon Boss` → Victory → `Ending`) passed manual playtesting. Save creation/deletion remains untested, and the Options menu remains empty and untested.
2. **Pause confirmation dialog required:** Add a confirmation dialog for `Restart` and `Quit to Menu` in `PauseMenuManager` because both actions forfeit the current run (tracked as Priority 2 in [feature-backlog.md](feature-backlog.md)).
3. **`Hurtbox` `Renderer` components disabled by design:** Keep `Renderer` components disabled on player `Hurtbox` objects so debug hitbox meshes stay hidden in gameplay.
4. **Known open issue:** Intermittent player jumping/flying physics bugs still occur without a predictable repro; tracked in [project-status.md](project-status.md).

## 2026-12-15 — Runtime resilience for SceneDoor and BoonSelectionUI, world-space BoonOrb prompt, and in-place locomotion clips

**Decision:** Apply four targeted stability and presentation updates ahead of full end-to-end playtesting:
1. **`SceneDoor` runtime auto-binding and repair utility:** `SceneDoor.OnEnable()` resolves the scene `EnemySpawner` and subscribes `Unlock()` to `onAllWavesCompleted` automatically. `DungeonBacklogWiringUtility` also provides `Gurindam/Dungeon/Repair SceneDoor Event Wiring` to replace broken serialized `GameObject` targets in `Dungeon 2`, `4`, and `5`.
2. **`EventSystem` wiring and `BoonSelectionUI` runtime fallback:** Add `EventSystem` (`InputSystemUIInputModule`) to `Dungeon 1`–`5` and `Dungeon Boss` via `EnsureEventSystemsAcrossAllDungeons()`, and keep a runtime `EventSystem` fallback inside `BoonSelectionUI` so boon cards remain clickable even if a scene omits one.
3. **World-space `BoonOrb` interaction prompt:** `BoonOrb` displays a camera-billboarded two-line world-space prompt (`Boon of the <Puteri Title>` and `[F]`) when the player enters trigger range. It reads `InputSystem.actions` `"Interact"` with `Key.F` and `Gamepad.buttonSouth` fallbacks, and honors `GameplayTimeController.HasActivePause`.
4. **In-place `NORMAL HUMAN PACK` locomotion clips:** Remove Hips travel-axis root translation in Blender for `Running Forward`, `Running Backward`, and 4-way `standing aim walk` clips, and rebuild Humanoid descriptions in Unity so code-driven `moveSpeed` controls locomotion without loop snapback.

**Rationale:** Prevents softlocks in dungeon progression and boon UI selection, gives clear world-space affordance for each Puteri orb, and aligns character locomotion animation with runtime movement speed.

## 2026-12-14 — Scope and architecture decisions for Boon dialogue, speaker portraits, and Arena Puteri NPCs

**Decision:** Lock in reduced release scope and runtime architecture for Backlog Priorities 5, 6, and 7 ahead of the `2026-12-31` deadline:
1. **Placeholder blank portraits (Priority 6):** Ship `8` clean 512x512 RGBA PNG placeholder portrait cards (`Assets/Art/UI/Portraits/Portrait_*.png`, Git LFS, `Sprite` import without mipmaps) wired to all `8` `Speaker_*.asset` files and `DialogueCanvas.prefab` (`preserveAspect = true`), keeping GUIDs stable for drop-in final art replacement later.
2. **Lean English-only dialogue depth (Priorities 5 & 7):** Author `3` boon sequences per Puteri (`Intro` repeatable at `minRoute=0`, `Route1` at `minRoute=1`, `Route2` at `minRoute=3` = `21` boon sequences) and `1` repeatable hub sequence per Puteri (`Hub/Seq_<Puteri>_Hub_Intro.asset` with disjoint `hub_*` IDs = `7` hub sequences) in English only (keeping proper character and cultural names; no Malay couplets or pantun).
3. **Unified `F` interact keybinding and HUD prompt:** Bind both `BoonOrb` and `HubInteractionController` to `F` + Gamepad South (aligned with `InputSystem_Actions.inputactions` `Player/Interact`, avoiding collision with `E` = `Player/Skill`). Display hub prompts in a dedicated `InteractionPromptCanvas.prefab` bottom-center pill raised above the Health Bar (`anchoredPosition.y = 140`).
4. **Static `.blend` NPC poses:** Reference existing `Assets/Art/Characters/NPC_7 PUTRI/*/*.blend` assets as-is in `NPC_Puteri_*.prefab` with smooth yaw-turn toward the player on interaction; skip hub animations and `.fbx` conversion for December.
5. **Single `BoonOrbSpawner` on `EnemySpawner` and isolated `BoonManager` child:** Keep `BoonOrbSpawner` exclusively on each Dungeon scene's `EnemySpawner` (`Dungeon 1`–`5.unity`, never duplicated on `Game Manager.prefab`). Move `BoonManager` (`DontDestroyOnLoad` singleton) off `Game Manager.prefab` root onto a dedicated `"BoonManager"` child GameObject so `BoonManager.Awake()` deduplication never destroys `EnemySpawner`, `PlayerDeathHandler`, or `PauseMenuManager` across dungeon transitions.

**Rationale:** Delivers the complete Puteri Tujuh dialogue, portrait, and sanctuary hub loop cleanly before `2026-12-31` while reserving schedule margin for remaining critical-path items (save/load UI, Cindaku pre-fight intro, victory screen, and game ending) and preventing duplicate orb spawns or `DontDestroyOnLoad` teardown regressions.

## 2026-12-14 — Re-sort feature backlog after PlayMode verification of Priorities 1–6

**Decision:** Move the six PlayMode-verified features into `Completed Backlog` and rank the eight remaining `Open Backlog` items by end-to-end game-loop criticality and dependencies:
1. Proper save/load UI (`save-selection.unity`).
2. Cindaku pre-fight dialogue (`Dungeon Boss.unity`).
3. Victory screen (`Dungeon Boss.unity`).
4. Game ending (post-Cindaku epilogue, completion recording, and return flow).
5. Boon dialogue lines (all seven Puteri pools).
6. Boon dialogue portraits (`Speaker_*.asset` sprites).
7. Arena Puteri interactions (`Arena.unity`).
8. Dialogue on Arena respawn (`PlayerDeathHandler` → `Arena.unity`).

**Rationale:** Close the playable start-to-finish loop (save/load entry, boss intro, victory, and ending) before expanding boon dialogue assets and hub interactions.

## 2026-12-13 — Use ASD-STE100-compatible English (~80/20) for agent and documentation work

**Decision:** All agent-related and documentation-related work uses ASD-STE100-compatible English. Target about 80% STE-approved style and vocabulary with about 20% modern English feel. This is a soft target, not a strict compliance gate.

**Scope & exceptions:** Applies to workspace governance, production and user-story docs, system map cards, templates, and agent outputs. Excludes in-game Malay cultural/lore text, code identifiers, verbatim quotes, and historical drafts (`docs/drafts/`).

**Governing rule:** Defined in [_shared/documentation-style.md](../../_shared/documentation-style.md) and routed from [AGENTS.md](../../AGENTS.md) and [_shared/CONTEXT.md](../../_shared/CONTEXT.md).

**Rollout:** Existing in-scope documentation is updated to match this standard (`docs/drafts/` remains unchanged).

## 2026-12-07 — Player hit reaction uses 3-stage blowback, Dash Ukemi tech, and major/minor damage threshold

**Decision:** Player hit reactions separate minor knockbacks from full 3-stage blowbacks (`Launch` → `Grounded/Knockdown` → `Getup/Recovery`) through `PlayerBlowback`, with a timed **Dash Ukemi** recovery.

**Design & implementation:**
- **Major vs. minor hits:** Single hits that deal at least `blowbackDamageThreshold` (`20`) trigger an immediate 3-stage blowback (`MajorBlowback`). Smaller hits apply horizontal `MinorKnockback` and accumulate within `damageAccumulationWindow` (`4.5s`) to trigger `AccumulatedBlowback` at threshold.
- **Dash Ukemi tech:** Pressing Dash within `0.15s` before or after landing from `Launch` skips `Grounded` and `Getup`, and runs an invulnerable recovery dash in the held input direction.
- **5% Boss shockwave:** Reaching Cindaku's `5%` Final Standoff threshold triggers an immediate radial blowback (`ApplyFinalStandoffEntryKnockback`) to prevent parry spawn-camping.

## 2026-12-07 — Cindaku Boss Fight refactored to CindakuBoss facade, modular deterministic attacks, and multi-bar transitions

**Decision:** Replace the fragmented `CindakuPhaseController` and `CindakuPhase1–3Sequencer` MonoBehaviours with one `CindakuBoss` facade (mirroring `Player.cs`) that drives deterministic `ICindakuAttack` modules and multi-bar phase transitions.

**Implications:**
- **Multi-bar transitions:** Reaching `65%` (Phase 2) or `25%` (Phase 3) clamps staggered damage, forces the `1.2s` `Ancestral Repulse` wake-up, and enters an invulnerable `PhaseTransition` that restores full HP. Reaching `5%` (Final Standoff) enters without healing and repeats cleanly if dodged.
- **Interactive Phantom Pack:** `PhantomPackAttack` spawns 3 orbiting `CindakuPhantom` entities (2 fake, 1 real). Ranged hits destroy fakes; hitting the real phantom despawns all fakes and triggers a parryable counter-lunge.
- **Phase 3 dash scaling:** `DualityComboAttack`'s 3rd parryable body dash enforces a minimum dash distance (`10f`, dashing past closer players) and covers longer distances within the same `activeDuration`.

## 2026-11-18 — Character dialogue and power-ups are one connected design experience

**Decision:** Dialogue and power-ups work together as one connected feature, not two separate systems.

**Design direction:** Inspired by Hades-style conversations and Elysian Realm's repeated selection of one character's powers. There is one playable protagonist. Other characters grant powers. Accepting powers from a character advances that character's route and unlocks stronger powers.

**Implications:**
- Character identity and authored dialogue matter.
- Power choices advance route progression.
- Stronger powers unlock through repeated route investment.
- Dialogue can acknowledge route progress and player choices.

**Not decided:** Exact character roster, route thresholds, tier count, power count, persistence rules, and concurrent route advancement.

## 2026-11-18 — Enemy population is exclusively managed by EnemySpawner

**Decision:** Only `EnemySpawner` manages enemy population.

**Current configuration:** Each standard encounter scene has its own `EnemySpawner`, configured in the Unity Inspector.

**Implications:** New enemy types and spawn patterns must integrate with `EnemySpawner`. Do not add parallel enemy-spawning systems without an explicit decision.

## 2026-11-18 — Five standard dungeons are single-room encounters

**Decision / clarification:** A "dungeon" in this project means one room for one encounter, not a multi-room level.

**Current content:** Five scenes share one room template with different layouts. A separate boss scene holds an empty colosseum environment.

**Implications:** Track these scenes as encounter rooms. Do not describe them as multi-room dungeons.

## 2026-11-18 — Boss arena is environment-only

**Decision / clarification:** The boss arena is an empty colosseum with no boss script, spawn logic, AI, or attack pattern.

**Academic constraint:** The professor requires an actual boss encounter.

**Implications:** Boss implementation is required work, not just placing an existing boss into the arena.

## 2026-11-18 — Preserve the supplied feature priority order

**Decision:** Keep this priority order for open features:
1. Dialogue system for lore and cultural elements.
2. Actual boss encounter.
3. Power-up system.
4. Multiple enemy types.
5. Better common enemy AI.
6. More sophisticated spawning algorithm.

Change this order only through a recorded decision.

## 2026-11-18 — Production documentation is separate from the aspirational GDD

**Decision:** Keep the original GDD as a design reference. Use these production docs to track implementation reality and the committed academic scope.

**Rationale:** The GDD is too large for the remaining schedule. Production docs must not inherit every GDD feature as a release requirement.

## Open decisions

- Confirm the professor's full acceptance criteria.
- Confirm minimum playable content and game-flow rules.
- Define dialogue-system acceptance criteria and the initial character roster.
- Define the first character routes and power tiers.
- Define the minimum boss moveset and encounter flow.
- Verify all five standard room scenes and their Inspector-configured spawners.
- Verify scene transitions, start/failure/completion flow, and standalone builds.
