# Decision Log

Record decisions that materially affect architecture, feature scope, or the December submission. Newest entries go first.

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
