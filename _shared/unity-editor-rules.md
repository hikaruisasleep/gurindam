# Unity Editor Interaction & Ownership Rules

## Authority and Ownership

Follow this hierarchy when instructions or project state conflict:

1. **User changes (highest authority).** Manual edits made by the user in Unity, an IDE, or external tools take priority. Never overwrite, revert, reformat, or clean them up without permission.
2. **Unity-managed state.** Unity owns generated project files, imported artifacts, serialized Editor data, and `.meta` GUIDs. Do not manually edit Unity-managed state.
3. **Agent changes.** Agents can edit source code, documentation, configuration, and Unity assets through Editor APIs, while respecting user changes and Unity ownership.

Practical rules:

- Run `git status` before you make changes.
- Never discard unrelated uncommitted work.
- Let Unity regenerate generated files.
- Do not reserialize scenes or prefabs that your task does not touch.
- If a requested change conflicts with existing user work, stop and ask.

## Unity Is Not a Plaintext Workspace

Unity scenes, prefabs, ScriptableObjects, and imported assets are structured Editor objects, not ordinary text files.

**Never hand-edit Unity YAML serialization as a substitute for Editor operations.**

Modify these files only through Unity Editor APIs:

- `.unity` scene files
- `.prefab` files
- `.asset` files
- Other Unity-serialized assets and configuration objects

Never edit Unity YAML serialization or fabricate serialized object references by hand.

Unity generates `.meta` files. Never hand-edit them; keep them version-controlled alongside their assets.

## Preferred Editor Integration

Unity MCP is the authoritative tool for inspecting and editing live Unity Editor state. Use MCP to inspect scene hierarchies, components, serialized fields, object references, prefab instances, and diagnostics. Do not read raw YAML instead of inspecting in the Editor. Read C# source files for script logic, not to guess serialized scene state. Use Unity MCP whenever it is available.

Requirements:

- Respect Unity's main-thread restrictions.
- Place Editor-only scripts in an `Editor/` folder or Editor-only assembly.
- Never reference `UnityEditor` in runtime code unless guarded by `#if UNITY_EDITOR`.
- Keep existing object references, component links, and prefab overrides intact.
- Use Undo APIs for reversible Editor changes where appropriate.

If MCP is unavailable or lacks a required operation, do not fall back to hand-editing serialized files. Notify the user and ask for the Editor-side change.

## Inspection Before Modification

Before you modify a scene, prefab, or serialized asset:

1. Inspect the relevant hierarchy.
2. Inspect attached components and serialized properties.
3. Identify prefab instances, inheritance, and overrides.
4. Identify existing object and asset references.
5. Choose the smallest safe change.

After you modify a scene, prefab, or serialized asset:

1. Verify the updated hierarchy.
2. Verify component values and object references.
3. Verify prefab links and overrides.
4. Check the Unity Console for errors or warnings.
5. Save only the intended assets.

Document hierarchy and component changes in your final report.

## Generated Files and Builds

Unity is the authoritative build and compilation environment.

Generated files include:

- `Library/`
- `Temp/`
- `obj/`
- `Logs/`
- `Gurindam.slnx`
- `*.csproj`

Do not maintain or commit these files manually.

Agents must not run:

- `dotnet build`
- `dotnet restore`
- `dotnet test`
- `msbuild`
- `csc`
- `xbuild`
- `nuget restore`
- External IDE build commands

Do not compile Unity assemblies outside the Editor.

Do not launch Unity in `-batchmode` or run `-executeMethod` builds unless the user explicitly asks for it.

When you need a compilation check, use the Unity Editor and inspect its result. If the Editor is unavailable, report that compilation is unverified.

Never claim a build succeeded based on an external compiler.
