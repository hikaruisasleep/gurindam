# December 2026 Release Scope

> **Target deadline:** 2026-12-31  
> **Last updated:** 2026-11-18  
> **Status:** Draft — confirm against the professor's complete acceptance criteria.

## 1. Release objective

Deliver a complete, demonstrable Gurindam build by December 31, 2026, that satisfies the academic submission requirements.

A functional boss encounter is explicitly required by the professor.

The game should demonstrate both its action-game foundations and its Malay cultural / narrative identity. The release is not required to realize every ambition in the original GDD unless the professor's criteria explicitly demand it.

## 2. Priority order supplied by the project owner

1. Dialogue system for lore and cultural elements.
2. Actual boss encounter.
3. Power-up system.
4. Multiple enemy types.
5. Better common enemy AI.
6. More sophisticated spawning algorithm.

This order is the current product priority. Release inclusion and final acceptance criteria still need to be confirmed for each item.

## 3. Proposed release boundary

### Required outcomes

- [ ] A standalone build can be launched and played.
- [ ] The player can complete the intended game flow from its starting point to an ending / completion state.
- [ ] Existing player movement and melee / ranged combat work reliably in the release build.
- [ ] Standard encounters can start, progress, and complete.
- [ ] The required boss encounter is functional and defeatable.
- [ ] The dialogue system delivers the required lore and cultural content.
- [ ] Character dialogue and character-associated power acquisition work together in the intended core loop.
- [ ] The build is tested on the intended target machine / platform.
- [ ] Academic documentation and demonstration materials are ready.

### Candidate scope reductions (not yet approved)

- Limit the initial character roster.
- Limit each character to a small number of powers and progression tiers.
- Use a small, readable boss moveset rather than multiple elaborate phases.
- Add only the enemy archetypes needed to make encounters meaningfully distinct.
- Retain the existing scene-local `EnemySpawner` architecture.
- Defer advanced spawn geometries that do not materially improve the final encounters.
- Defer elaborate affinity, branching dialogue, and large-scale roguelite progression.

### Not automatically required

The following are not release commitments merely because they appear in the GDD:

- Every planned region or environment.
- A large cast of characters.
- A large power / boon catalogue.
- Complex power synergies.
- Extensive branching dialogue.
- Multiple boss encounters.
- Procedural content generation.
- Generalized AI or encounter frameworks.

## 4. Release gate

A feature is release-ready only when:
1. Its agreed acceptance criteria are met.
2. It works in the integrated game flow, not only in an isolated test scene.
3. It has been tested in a standalone build.
4. Known blocking defects are resolved.

## 5. Production schedule

Do not assign hour estimates or weekly commitments until the current Unity project has been opened and the existing scenes, build flow, and systems have been tested.

The remaining time is short. Reserve explicit time for integration, bug fixing, build verification, academic documentation, and the final demonstration. Feature implementation must not consume the entire period up to the submission date.

## 6. Questions that must be resolved

- What exact deliverables does the professor require besides a boss encounter?
- Is there a required minimum number of playable rooms?
- Does the game need a complete beginning-to-ending loop, or is a vertical slice accepted?
- What is the required target platform and build format?
- What is the minimum expected cultural content in the playable build?
- How many characters and powers are necessary to demonstrate the dialogue / route progression concept?
- What evidence (report, video, presentation, live demo) must accompany the build?
