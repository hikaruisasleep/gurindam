# How to Walk the System Map

1. Start at [AGENTS.md](AGENTS.md) for name collisions and routing.
2. Jump to [objects/CONTEXT.md](objects/CONTEXT.md), [processes/CONTEXT.md](processes/CONTEXT.md), or [effects/CONTEXT.md](effects/CONTEXT.md).
3. Inside a cluster, read its generated `_index.md` first — never slurp the whole `objects/` tree.
4. Open only the card(s) you need, then follow `See` links directly to `Assets/`.

## Universes

| Universe | Meaning |
|---|---|
| `live` | In force on `main` (`7e42ff5`). Implement and cite against these. |
| `leftover` | Present on disk, not on the main build/flow path (e.g. `Settings.unity` not in `EditorBuildSettings.asset`). |
| `ghost` | Described in `docs/drafts/` or `docs/production/feature-backlog.md` but not implemented in `Assets/`. |

## Verification convention

Every card marked `status: verified` carries `verified_date` and `verified_ref` (`7e42ff5`) and cites `path:line` against `Assets/` or `ProjectSettings/`. Never edit `_index.md` by hand; regenerate via `_tools/index.py` and check links via `_tools/links.py` (commands in [../CONTEXT.md](../CONTEXT.md)).
