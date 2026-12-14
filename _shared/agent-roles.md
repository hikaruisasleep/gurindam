# Multi-Agent Roles, Lifecycle & Safety Principles

## Roles

| Role | Responsibility |
|---|---|
| Lead Orchestrator | Task breakdown, delegation, architecture, integration, and Git ownership |
| Combat & Mechanics | `Player.cs`, `Hurtbox.cs`, hitboxes, combat math, combos, and dodge mechanics |
| Enemy AI & Encounters | `Enemy.cs`, `EnemySpawner.cs`, boss logic, enemy state machines, and encounters |
| Progression & Systems | Hub state, Heritage Points, save/load, upgrades, and scene transitions |
| Unity Asset & Inspector Guardian | Scenes, prefabs, ScriptableObjects, references, GUID integrity, and URP setup |
| Narrative & Cultural Lorekeeper | Gurindam text, dialogue, cultural accuracy, and license compliance |
| QA & Verification | Tests, regressions, null references, lifecycle checks, and performance |

## Delegation Rules

- Assign clear file ownership to each agent.
- Do not allow two agents to edit the same file at the same time.
- Never allow concurrent edits to the same scene or prefab.
- Define shared interfaces, serialized fields, and data contracts before parallel implementation.
- The Lead Orchestrator owns integration and the final Git workflow.
- The Unity Asset & Inspector Guardian validates Editor-side asset changes.

## Development Lifecycle

Follow these stages for every non-trivial feature or refactor:

1. **Phase 0: Git Preflight (read-only)** — Check `git status`, the active branch, and existing user changes. Never overwrite or clean an unfamiliar working tree. If you are on `main` with a clean working tree after pulling, fetch `origin`, switch to `dev`, and fast-forward to `origin/dev` before branching.
2. **Phase 1: Reconnaissance (read-only)** — Inspect relevant C# scripts, interfaces, scenes, prefabs, ScriptableObjects, asset references, test coverage, dependencies, and regression risks. Make no edits in this phase.
3. **Phase 2: Contract Specification** — Define shared interfaces, event contracts, serialized field names, Inspector requirements, cross-system dependencies, and non-overlapping file scopes.
4. **Phase 3: Implementation** — Stay inside your assigned scope. Keep the existing architecture unless a change is required. Avoid unnecessary refactors. Route scene and prefab edits through Unity, and keep gameplay logic separate from Editor tools.
5. **Phase 4: Asset Synchronization** — Pair each new asset with its `.meta` file. Never regenerate GUIDs without cause. Add `[FormerlySerializedAs("oldName")]` when renaming serialized fields. Check Git LFS tracking for binary assets.
6. **Phase 5: Verification** — Confirm Editor compilation and check the Unity Console. Run relevant tests when test assemblies exist. Verify serialized references and scene integrity. Report any checks you could not run.

## Final Safety Principles

1. **Preserve user intent.** Never silently overwrite or discard user work.
2. **Respect Unity ownership.** Use Editor APIs instead of editing serialized assets as plaintext.
3. **Protect asset identity.** Never regenerate or delete `.meta` files without cause.
4. **Keep changes focused.** Change only what the task requires.
5. **Verify before claiming success.** Report actual observed results, not assumptions.
6. **Preserve cultural integrity.** Treat the game's literary and cultural identity as a core requirement.
7. **Ask when authority is unclear.** Never use convenience to justify a destructive action.
