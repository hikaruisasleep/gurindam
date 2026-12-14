# The Origin of Gurindam

Unity 6.2 (`6000.2.10f1` URP) 3D action-roguelite grounded in Malay cultural heritage; GPLv3 code ([LICENSE](LICENSE)) and CC BY-NC-SA 4.0 assets/lore ([LICENSE-ASSETS](LICENSE-ASSETS)).

## Where things live

| Folder | What it holds |
|---|---|
| [CONTEXT.md](CONTEXT.md) | L1 workspace router, authority hierarchy, and verification commands |
| `_shared/` | L3 factory rules: Unity Editor, coding standards, domain rules, Git, agent roles, documentation style |
| `map/` | System map: verified edit graph of `Assets/` (`objects/`, `processes/`, `effects/`) |
| `docs/` | Production status, release scope, backlog, decisions, user stories, and drafts |
| `_templates/` | Blank ICM card and contract templates |
| `_tools/` | Standard-library Python checks (`index.py`, `links.py`) |
| `Assets/`, `Packages/`, `ProjectSettings/` | **Unity-owned** runtime, scenes, prefabs, and project settings (never restructured for ICM) |

Root `README.md`, `LICENSE`, `LICENSE-ASSETS`, and Unity's required directories remain at root by design.

## Route by task

| If you are | Go to |
|---|---|
| orienting in the workspace | [CONTEXT.md](CONTEXT.md) |
| editing scenes, prefabs, `.meta`, or checking builds | [unity-editor-rules.md](_shared/unity-editor-rules.md) |
| writing or reviewing C# scripts or EditMode tests | [coding-standards.md](_shared/coding-standards.md) |
| working on combat, saves, lore, licensing, or LFS | [domain-rules.md](_shared/domain-rules.md) |
| branching, committing, syncing, or reporting | [git-workflow.md](_shared/git-workflow.md) |
| coordinating agents or planning phases | [agent-roles.md](_shared/agent-roles.md) |
| writing or updating docs, plans, or agent files | [documentation-style.md](_shared/documentation-style.md) |
| mapping impact or finding scripts/scenes | [map/AGENTS.md](map/AGENTS.md) |
| checking scope, backlog, status, or user stories | [docs/CONTEXT.md](docs/CONTEXT.md) |

## Hard rules

- Never hand-edit `.unity`, `.prefab`, `.asset`, or `.meta` files; use Unity Editor / Unity MCP.
- Never run external C# compilers (`dotnet`, `msbuild`, `csc`) or unrequested `-batchmode` builds.
- Never work directly on `main` or `dev`. If you are on `main` with a clean working tree after pulling, automatically fetch `origin`, switch to `dev`, and fast-forward to `origin/dev` before branching. Merge to `main` only on explicit user request, and do not push feature branches to `origin` without permission.

## Language convention

Use ASD-STE100-compatible English (~80% STE-approved, ~20% modern English feel) for all agent-related and documentation-related work; see [_shared/documentation-style.md](_shared/documentation-style.md).
