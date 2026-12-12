# How to Walk the System Map

1. Start at [AGENTS.md](AGENTS.md) for name collisions and routing.
2. Jump to [objects/CONTEXT.md](objects/CONTEXT.md), [processes/CONTEXT.md](processes/CONTEXT.md), or [effects/CONTEXT.md](effects/CONTEXT.md).
3. Inside a cluster, read its generated `_index.md` first. Never load the entire `objects/` tree at once.
4. Open only the card(s) you need, then follow `See` links directly to `Assets/`.

## Universes

| Universe | Meaning |
|---|---|
| `live` | Active on `main` (`7e42ff5`). Implement and cite against these. |
| `leftover` | Present on disk, outside the main build or flow path (for example, `Settings.unity` not in `EditorBuildSettings.asset`). |
| `ghost` | Described in `docs/drafts/` or `docs/production/feature-backlog.md`, not implemented in `Assets/`. |

## Verification convention

Every card marked `status: verified` carries `verified_date` and `verified_ref` (`7e42ff5`) and cites `path:line` against `Assets/` or `ProjectSettings/`. Never edit `_index.md` by hand; regenerate it with `_tools/index.py` and verify links with `_tools/links.py` (commands in [../CONTEXT.md](../CONTEXT.md)).
