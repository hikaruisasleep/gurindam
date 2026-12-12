# Decision Log

Record decisions that materially affect architecture, feature scope, or the December submission. Newest entries go first.

## 2026-12-13 — Use ASD-STE100-compatible English (~80/20) for agent and documentation work

**Decision:** All agent-related and documentation-related work uses ASD-STE100-compatible English. Target about 80% STE-approved style and vocabulary with about 20% modern English feel. This is a soft target, not a strict compliance gate.

**Scope & exceptions:** Applies to workspace governance, production and user-story docs, system map cards, templates, and agent outputs. Excludes in-game Malay cultural/lore text, code identifiers, verbatim quotes, and historical drafts (`docs/drafts/`).

**Governing rule:** Defined in [_shared/documentation-style.md](../../_shared/documentation-style.md) and routed from [AGENTS.md](../../AGENTS.md) and [_shared/CONTEXT.md](../../_shared/CONTEXT.md).

**Rollout:** Existing documents are not rewritten yet; updates to existing documents await user confirmation.

## 2026-12-07 — Player hit reaction uses 3-stage blowback, Dash Ukemi tech, and major/minor damage threshold

**Decision:** Player hit reactions distinguish between minor knockbacks and full 3-stage blowbacks (`Launch` → `Grounded/Knockdown` → `Getup/Recovery`) via `PlayerBlowback`, with a timed **Dash Ukemi** recovery.

**Design & implementation:**
- **Major vs. minor hits:** Single hits dealing at least `blowbackDamageThreshold` (`20`) trigger an immediate 3-stage blowback (`MajorBlowback`); hits below threshold apply horizontal `MinorKnockback` and accumulate within `damageAccumulationWindow` (`4.5s`) to trigger `AccumulatedBlowback` once the threshold is reached.
- **Dash Ukemi tech:** Pressing Dash within `0.15s` before or after landing from `Launch` bypasses `Grounded` and `Getup`, immediately executing an invulnerable recovery dash in the held input direction.
- **5% Boss shockwave:** Reaching Cindaku's `5%` Final Standoff threshold triggers an immediate forced radial blowback (`ApplyFinalStandoffEntryKnockback`) to prevent parry spawn-camping.

## 2026-12-07 — Cindaku Boss Fight refactored to CindakuBoss facade, modular deterministic attacks, and multi-bar transitions

**Decision:** Replace the fragmented `CindakuPhaseController` and `CindakuPhase1–3Sequencer` MonoBehaviours with a unified `CindakuBoss` facade (mirroring `Player.cs`) driving pure-C# deterministic `ICindakuAttack` modules and multi-bar phase transitions.

**Implications:**
- **Multi-bar transitions:** Reaching the `65%` (Phase 2) and `25%` (Phase 3) notches clamps staggered damage, forces the `1.2s` `Ancestral Repulse` wake-up, and enters an invulnerable `PhaseTransition` that restores full HP. Reaching `5%` (Final Standoff) enters without healing and repeats cleanly if dodged.
- **Interactive Phantom Pack:** `PhantomPackAttack` spawns 3 orbiting `CindakuPhantom` entities (2 fake, 1 real); ranged hits destroy fakes, and hitting the real phantom despawns all fakes and triggers a parryable counter-lunge.
- **Phase 3 dash scaling:** `DualityComboAttack`'s 3rd parryable body dash enforces a minimum dash distance (`10f`, dashing past closer players) and covers longer distances within the same fixed `activeDuration`.

## 2026-11-18 — Character dialogue and power-ups are one connected design experience

**Decision:** Dialogue and power-ups should work together, rather than being treated as unrelated features.

**Design direction:** Inspired by Hades-style character conversations and Elysian Realm's repeated selection of a character's powers. There is one playable protagonist. Other characters provide powers. Repeatedly accepting a character's powers advances that character's route and unlocks stronger powers.

**Implications:**
- Character identity and authored dialogue matter.
- Power acquisition advances route progression.
- Stronger powers unlock through repeated route investment.
- Dialogue may acknowledge route progression and player choices.

**Not decided:** Exact character roster, route thresholds, tier count, power count, persistence rules, and whether routes can be advanced concurrently.

## 2026-11-18 — Enemy population is exclusively managed by EnemySpawner

**Decision:** Enemy population must only be handled by the `EnemySpawner` script.

**Current configuration:** Each standard encounter scene has its own `EnemySpawner`, configured through the Unity Inspector.

**Implications:** New enemy types and spawning patterns must integrate with this architecture. Do not add parallel enemy-population mechanisms without an explicit decision.

## 2026-11-18 — Five standard dungeons are single-room encounters

**Decision / clarification:** A "dungeon" in the current project means one room for one encounter, not a multi-room level.

**Current content:** Five separate scenes use the same general template with different room layouts. A separate boss scene contains an empty colosseum environment.

**Implications:** Track these as encounter rooms. Do not describe them as five complete multi-room dungeons.

## 2026-11-18 — Boss arena is environment-only

**Decision / clarification:** The boss arena is currently an empty colosseum. There is no boss script, boss spawning mechanic, boss AI, or attack pattern.

**Academic constraint:** The professor requires an actual boss encounter.

**Implications:** Boss implementation is required work, not a matter of merely populating the existing arena with an already implemented boss.

## 2026-11-18 — Preserve the supplied feature priority order

**Decision:** The current outstanding-feature priority is:
1. Dialogue system for lore and cultural elements.
2. Actual boss encounter.
3. Power-up system.
4. Multiple enemy types.
5. Better common enemy AI.
6. More sophisticated spawning algorithm.

Reorder only through an explicit decision recorded here.

## 2026-11-18 — Production documentation is separate from the aspirational GDD

**Decision:** Keep the original GDD as a design reference. Use this production documentation to record implementation reality and the scope committed for the academic submission.

**Rationale:** The GDD is acknowledged to be too ambitious for the remaining schedule. The production documents must not inherit every GDD feature as a release requirement.

## Open decisions

- Confirm the professor's complete acceptance criteria.
- Confirm minimum required playable content and game-flow expectations.
- Define dialogue-system acceptance criteria and the initial character roster.
- Define the first character routes and power tiers.
- Define the minimum boss moveset and encounter flow.
- Verify all five standard room scenes and their Inspector-configured spawners.
- Verify scene transitions, start / failure / completion flow, and standalone build.
