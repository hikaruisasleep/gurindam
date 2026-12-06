# Unity Editor Interaction & Ownership Rules

## Authority and Ownership

When instructions or project state conflict, follow this hierarchy:

1. **User changes (highest authority).** Manual changes made by the user in Unity, an IDE, or external tools are authoritative. Never overwrite, revert, reformat, or clean them up without permission.
2. **Unity-managed state.** Unity owns generated project files, imported artifacts, serialized Editor data, and `.meta` GUID generation. Do not manually manipulate Unity-managed state.
3. **Agent changes.** Agents may modify source code, documentation, configuration, and Unity assets through appropriate Editor APIs, provided they respect user changes and Unity ownership.

Practical rules:

- Inspect `git status` before making changes.
- Never discard unrelated uncommitted work.
- Prefer letting Unity regenerate generated files.
- Do not reserialize scenes or prefabs that the task does not involve.
- If a requested change conflicts with existing user work, stop and ask.

## Unity Is Not a Plaintext Workspace

Unity scenes, prefabs, ScriptableObjects, and imported assets are structured Editor objects, not ordinary text documents.

**Never directly manipulate Unity serialization as a substitute for Editor operations.**

The following files must be modified through Unity Editor APIs:

- `.unity` scene files
- `.prefab` files
- `.asset` files
- Other Unity-serialized assets and configuration objects

Never manually edit Unity YAML serialization or fabricate serialized object references.

`.meta` files are Unity-generated and must never be hand-edited. They are version-controlled and must accompany their corresponding assets.

## Preferred Editor Integration

Unity MCP is the authoritative interface for inspecting and modifying live Unity Editor state. Agents should use MCP to inspect scene hierarchies, components, serialized fields, object references, prefab instances, and diagnostics. Do not use raw YAML inspection as a substitute for Editor inspection. Use source-code inspection for script logic, not to infer the current serialized state of scene objects. Use the Unity Editor through the configured MCP integration whenever available.

Requirements:

- Respect Unity's main-thread restrictions.
- Use Editor-only scripts within an `Editor/` folder or Editor-only assembly.
- Never introduce `UnityEditor` dependencies into runtime code unless guarded by `#if UNITY_EDITOR`.
- Preserve existing object references, component relationships, and prefab overrides.
- Use Undo APIs for reversible Editor modifications where appropriate.

If MCP is unavailable or does not expose the required operation, do not silently fall back to manually editing serialized files. Notify the user and request the necessary Editor-side operation.

## Inspection Before Modification

Before modifying a scene, prefab, or serialized asset:

1. Inspect the relevant hierarchy.
2. Inspect attached components and serialized properties.
3. Identify prefab instances, inheritance, and overrides.
4. Identify existing object and asset references.
5. Determine the smallest safe modification.

After modification:

1. Verify the resulting hierarchy.
2. Verify component values and object references.
3. Verify prefab relationships and overrides.
4. Check the Unity Console.
5. Save only the intended assets.

Document relevant hierarchy and component changes in the final report.

## Generated Files and Builds

Unity is the authoritative build and compilation environment.

Generated files include:

- `Library/`
- `Temp/`
- `obj/`
- `Logs/`
- `Gurindam.slnx`
- `*.csproj`

These files must not be manually maintained or committed.

Agents must not run:

- `dotnet build`
- `dotnet restore`
- `dotnet test`
- `msbuild`
- `csc`
- `xbuild`
- `nuget restore`
- IDE build commands

Do not compile Unity assemblies outside the Editor.

Do not launch Unity in `-batchmode` or use `-executeMethod` for builds unless the user explicitly requests it.

When a compilation check is needed, use the Unity Editor and inspect its actual result. If the Editor is unavailable, report that compilation remains unverified.

Never claim a successful build based on an external compiler.
