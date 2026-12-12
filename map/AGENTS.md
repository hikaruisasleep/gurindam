# Gurindam System Map

Walkable edit graph for `Assets/` (`7e42ff5` on `main`). `Assets/` is the source of truth; this map cites it and never replaces it.

## Name collisions (read before opening any card)

| Code / File Name | What it actually is | Looks like / differs from |
|---|---|---|
| `Hurtbox` ([Hurtbox.cs](../Assets/Scripts/Hurtbox.cs)) | **Player attack hitbox** (deals damage to enemies/boss) | Not a damage receiver; boss counterpart is `BossAttackHitbox` |
| `DungeonTeleporter.cs` | File defining class **`SceneTeleporter`** | Filename ≠ class name |
| `Dungeon 1..5.unity` | **Single-room encounter scene**, not a multi-room dungeon | Tracked as encounter rooms per [decision-log.md](../docs/production/decision-log.md) |
| `Player` vs `PlayerHealth` | Both implement `IDamageable`; `Player` delegates `TakeDamage` to `PlayerHealth` | `Player` is the facade; `PlayerHealth` owns HP and i-frames |
| Lore vs code names | The Scholar = `Player`; Arbiter's Feather Pen = `PlayerMeleeCombat`; Inscribed Gurindam = `PlayerRangedCombat` | Lore terms live in `docs/`; code uses component names |

## Where to go

| Need | Go to |
|---|---|
| How to walk the map and universe rules | [CONTEXT.md](CONTEXT.md) |
| Find a noun (script, prefab, scene) | [objects/CONTEXT.md](objects/CONTEXT.md) |
| Find a verb (damage, spawn, save, transition) | [processes/CONTEXT.md](processes/CONTEXT.md) |
| "I am changing X — what else moves?" | [effects/CONTEXT.md](effects/CONTEXT.md) |
| Card schema and frontmatter rules | [_meta/schema.md](_meta/schema.md) |
