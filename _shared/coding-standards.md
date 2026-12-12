# Unity Development & QA Standards

## Serialized Fields

- Use `[SerializeField] private` instead of public fields when external scripts do not need access.
- Validate required references in `Awake()` or `Reset()`.
- Use `Debug.Assert` or conditional logging for missing-reference checks.
- Keep existing serialized field names unless you implement a tested migration.
- Add `[FormerlySerializedAs("oldName")]` when you rename a serialized field that needs migration.
- Avoid unnecessary changes to Inspector-facing component contracts.

## Runtime Performance

- Avoid heap allocations (`GC.Alloc`) in hot paths such as `Update`, `FixedUpdate`, and collision loops.
- Cache component references in `Awake()` or `Start()`.
- Do not call `GetComponent` repeatedly inside `Update()`.
- Use `NonAlloc` physics queries and reusable buffers where appropriate.
- Do not optimize prematurely when profiling shows no bottleneck.

## Editor and Runtime Separation

- Place Editor-only scripts in `Editor/` or an Editor-only assembly.
- Do not reference `UnityEditor` from runtime scripts.
- Do not let Editor utilities become player-build dependencies.

## Scene and Prefab Integrity

- Resolve scene and prefab conflicts inside the Unity Editor.
- Keep prefab overrides and existing object references intact.
- Do not reserialize unrelated assets.
- After you resolve asset conflicts, confirm that scenes load and references resolve.
- Check for duplicate GUIDs when you fix asset integrity issues.

## Testing and Quality Assurance

### Current Testing Status

- **EditMode tests:** Located at `Assets/Editor/Tests/Gurindam.Tests.EditMode.asmdef` (currently `PlayerRefactorTests.cs` and `SaveSystemTests.cs`).
- **PlayMode tests:** No PlayMode test assembly exists yet.
- Never claim tests passed unless you ran them in Unity's Test Runner.

### Future Test Requirements

**EditMode tests:**

- Damage calculations and multipliers
- Combo-chain logic
- Progression cost formulas
- Loot tables

**PlayMode tests:**

- Enemy spawner cycles
- Hurtbox collisions
- Death and respawn lifecycle
- Ink dissolution and scene transitions

### Verification Rules

- Use Unity's actual compilation and testing environment.
- Verify relevant Editor behavior and check the Unity Console for errors.
- List unverified behavior under **Manual Verification Required**.
- Never treat an external compiler run as a substitute for Unity compilation.
