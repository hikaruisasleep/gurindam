# The Origin of Gurindam — Workspace Context

Start at [AGENTS.md](AGENTS.md) and open only the shelf that your task needs. Do not load all of `_shared/`, `docs/`, or `map/` at once.

## Layers

| Layer | Where | Role |
|---|---|---|
| L0 | [AGENTS.md](AGENTS.md) | Root identity and task routing |
| L1 | `CONTEXT.md` (this file), [map/AGENTS.md](map/AGENTS.md) | Workspace overview and subsystem routing |
| L2 | [_shared/CONTEXT.md](_shared/CONTEXT.md), [docs/CONTEXT.md](docs/CONTEXT.md), [map/CONTEXT.md](map/CONTEXT.md) | Area contracts and shelves |
| L3 | `_shared/*.md`, `_templates/*.md` | Stable factory rules and blank templates |
| L4 | `docs/production/`, `docs/userstories/`, `map/objects/`, `map/processes/` | Living records, specs, and verified codebase cards |

## Authority & Truth

- **Code & Assets:** `Assets/`, `Packages/`, and `ProjectSettings/` are the source of truth for implementation; `map/` cites them and never replaces them.
- **Production Scope:** [docs/PROJECT.md](docs/PROJECT.md) defines the documentation authority hierarchy (`release-scope.md` → `project-status.md` → `feature-backlog.md` → `decision-log.md` → `drafts/`).

## Verification Commands

Run from the workspace root:

- Regenerate system map indexes (never hand-edit `_index.md`):
  ```powershell
  python -I _tools/index.py map/objects/player map/objects/combat map/objects/boss-cindaku map/objects/progression-flow map/processes
  ```
- Verify every relative link and contract input resolves:
  ```powershell
  python -I _tools/links.py --skip Assets --skip Library --skip Packages --skip ProjectSettings --skip Temp --skip Logs --skip UserSettings --skip _preserved
  ```
