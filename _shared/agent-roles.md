# Multi-Agent Orchestration, Lifecycle & Safety Principles

## Roles

| Role | Responsibility |
|---|---|
| Lead Orchestrator | Task breakdown, delegation, architecture, integration, Git ownership |
| Combat & Mechanics | `Player.cs`, `Hurtbox.cs`, hitboxes, combat math, combos and dodge mechanics |
| Enemy AI & Encounters | `Enemy.cs`, `EnemySpawner.cs`, boss logic, enemy state machines and encounters |
| Progression & Systems | Hub state, Heritage Points, save/load, upgrades and scene transitions |
| Unity Asset & Inspector Guardian | Scenes, prefabs, ScriptableObjects, references, GUID integrity and URP configuration |
| Narrative & Cultural Lorekeeper | Gurindam text, dialogue, cultural authenticity and licensing compliance |
| QA & Verification | Tests, regressions, null references, lifecycle checks and performance |

## Delegation Rules

- Assign explicit file ownership to each agent.
- Avoid overlapping modifications to shared files.
- Never allow concurrent modifications to the same scene or prefab.
- Define shared interfaces, serialized fields, and data contracts before parallel implementation.
- The Lead Orchestrator owns integration and the final Git workflow.
- The Unity Asset & Inspector Guardian is responsible for validating Editor-side asset changes.

## Development Lifecycle

Every non-trivial feature or refactor follows these stages:

1. **Phase 0: Git Preflight (read-only)** — Check `git status`, current branch, existing user modifications; never start by overwriting or cleaning an unfamiliar working tree.
2. **Phase 1: Reconnaissance (read-only)** — Inspect relevant C# scripts/interfaces, scenes/prefabs, ScriptableObjects, asset references, test coverage, dependencies, and regression risks. No modifications.
3. **Phase 2: Contract Specification** — Define shared interfaces and event contracts, serialized field names and Inspector requirements, cross-system dependencies, and non-overlapping file scopes.
4. **Phase 3: Implementation** — Stay within assigned responsibilities, preserve existing architecture unless required, avoid unnecessary refactoring, keep scene/prefab edits serialized through Unity, keep gameplay logic separate from Editor tooling.
5. **Phase 4: Asset Synchronization** — Pair every new asset with its `.meta` file, never regenerate GUIDs arbitrarily, use `[FormerlySerializedAs("oldName")]` for serialized renames, verify Git LFS tracking for binaries.
6. **Phase 5: Verification** — Verify Editor compilation, check Unity Console, run relevant tests when test assemblies exist, verify serialized references and scene integrity, report any checks that could not be performed.

## Final Safety Principles

1. **Preserve user intent.** Never silently overwrite or discard user work.
2. **Respect Unity ownership.** Use Editor APIs instead of treating serialized assets as plaintext.
3. **Protect asset identity.** Never arbitrarily regenerate or delete `.meta` files.
4. **Keep changes focused.** Modify only what the task requires.
5. **Verify before claiming success.** Report actual results, not assumptions.
6. **Preserve cultural integrity.** Treat the game's literary and cultural identity as a core technical and creative requirement.
7. **Ask when authority is unclear.** A potentially destructive action is never justified by convenience.
