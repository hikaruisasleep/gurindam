# December 2026 Release Scope

> **Target deadline:** 2026-12-31  
> **Last updated:** 2026-11-18  
> **Status:** Draft — confirm against the professor's full acceptance criteria.

## 1. Release objective

Deliver a complete, demonstrable Gurindam build by December 31, 2026, that meets all academic submission requirements.

The professor requires a functional boss encounter.

The build must show both action-game foundations and Malay cultural identity. It does not need every feature from the original GDD unless the professor's criteria require it.

## 2. Priority order supplied by the project owner

1. Dialogue system for lore and cultural elements.
2. Actual boss encounter.
3. Power-up system.
4. Multiple enemy types.
5. Better common enemy AI.
6. More sophisticated spawning algorithm.

This order is the current product priority. Confirm release inclusion and acceptance criteria for each item.

## 3. Proposed release boundary

### Required outcomes

- [ ] A standalone build launches and plays.
- [ ] The player can complete the game flow from start to an ending state.
- [ ] Player movement and melee/ranged combat work reliably in the release build.
- [ ] Standard encounters start, progress, and complete cleanly.
- [ ] The required boss encounter works and can be defeated.
- [ ] The dialogue system delivers the required lore and cultural content.
- [ ] Character dialogue and power acquisition work together in the core loop.
- [ ] The build passes testing on the target machine/platform.
- [ ] Academic docs and demo materials are ready.

### Candidate scope reductions (not yet approved)

- Limit the initial character roster.
- Limit each character to a small set of powers and progression tiers.
- Use a small, readable boss moveset instead of many elaborate phases.
- Add only the enemy archetypes needed to make encounters distinct.
- Keep the existing scene-local `EnemySpawner` architecture.
- Defer advanced spawn geometries that do not improve the final encounters.
- Defer elaborate affinity systems, branching dialogue trees, and large-scale roguelite progression.

### Not automatically required

GDD items are not release commitments by default:

- Every planned region or environment.
- A large cast of characters.
- A large power or boon catalogue.
- Complex power synergies.
- Extensive branching dialogue.
- Multiple boss encounters.
- Procedural content generation.
- Generalized AI or encounter frameworks.

## 4. Release gate

A feature is release-ready only when:
1. It meets its agreed acceptance criteria.
2. It works inside the integrated game flow, not only in an isolated test scene.
3. It passes testing in a standalone build.
4. All known blocking defects are resolved.

## 5. Production schedule

Do not assign hour estimates or weekly commitments until the Unity project is opened and the existing scenes, build flow, and systems are tested.

Time is short. Reserve time for integration, bug fixing, build checks, academic docs, and the final demo. Feature work must not consume the entire schedule up to the deadline.

## 6. Questions that must be resolved

- What exact deliverables does the professor require besides a boss encounter?
- Is there a minimum number of playable rooms?
- Does the game need a complete start-to-finish loop, or is a vertical slice accepted?
- What is the target platform and build format?
- What is the minimum cultural content expected in the playable build?
- How many characters and powers are needed to demonstrate dialogue and route progression?
- What supporting materials (report, video, slides, live demo) must accompany the build?
