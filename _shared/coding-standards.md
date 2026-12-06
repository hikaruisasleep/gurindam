# Unity Development & QA Standards

## Serialized Fields

- Prefer `[SerializeField] private` over public fields when external exposure is unnecessary.
- Validate required references in `Awake()` or `Reset()`.
- Use `Debug.Assert` or appropriate conditional logging.
- Preserve serialized field names unless a tested migration is implemented.
- Use `[FormerlySerializedAs("oldName")]` when renaming serialized fields that require migration.
- Avoid unnecessary changes to Inspector-facing component contracts.

## Runtime Performance

- Avoid heap allocations (`GC.Alloc`) in performance-sensitive hot paths such as `Update`, `FixedUpdate`, and collision loops.
- Cache component references in `Awake()` or `Start()`.
- Do not repeatedly call `GetComponent` in `Update()`.
- Prefer `NonAlloc` physics queries and reusable buffers where appropriate.
- Avoid premature optimization when profiling does not justify it.

## Editor and Runtime Separation

- Editor-only scripts belong in `Editor/` or Editor-only assemblies.
- Runtime scripts must not depend on `UnityEditor`.
- Editor utilities must not accidentally become player-build dependencies.

## Scene and Prefab Integrity

- Resolve scene and prefab conflicts inside Unity.
- Preserve prefab overrides and existing references.
- Do not reserialize unrelated assets.
- After resolving asset conflicts, verify that scenes load and references resolve.
- Check for duplicate GUIDs when resolving asset integrity issues.

## Testing and Quality Assurance

### Current Testing Status

- **EditMode tests:** Present at `Assets/Editor/Tests/Gurindam.Tests.EditMode.asmdef` (currently `PlayerRefactorTests.cs` and `SaveSystemTests.cs`).
- **PlayMode tests:** No PlayMode test assembly currently exists.
- Do not claim tests passed unless they have actually been executed in Unity's Test Runner.

### Future Test Requirements

**EditMode tests:**

- Damage calculations and multipliers.
- Combo-chain logic.
- Progression cost formulas.
- Loot tables.

**PlayMode tests:**

- Enemy spawner cycles.
- Hurtbox collisions.
- Death and respawn lifecycle.
- Ink dissolution and scene transitions.

### Verification Rules

- Use Unity's actual compilation and testing environment.
- Verify relevant Editor behavior.
- Check the Console for errors.
- Record unverified functionality under **Manual Verification Required**.
- Do not substitute external compilation for Unity compilation.
