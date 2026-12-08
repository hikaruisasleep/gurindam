---
type: object
cluster: player
universe: live
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
entity: Assets/Scripts/Player/PlayerMeleeCombat.cs
description: Arbiter's Feather Pen melee combos (lighter, faster strokes), Inscribed Gurindam ranged charge, and auto-targeting
---

# Player Combat (`PlayerMeleeCombat`, `PlayerRangedCombat`, `PlayerAutoTargeting`)

Implements the Scholar's Arbiter's Feather Pen melee combo chain (`PlayerMeleeCombat`, lighter, faster strokes), Inscribed Gurindam charged ranged projectile (`PlayerRangedCombat`), and target selection (`PlayerAutoTargeting`).

## Why this shape

Both melee strikes and ranged projectiles spawn `Hurtbox` prefabs with `Initialize(gameObject, dir)`, unifying damage delivery through one collision component while keeping melee combo state separate from ranged charge/zoom state.

## Shape

- `PlayerMeleeCombat`: cycles `normalAttackCombo` (`ComboStep[]`), resets after `comboResetDelay`, buffers `inputBufferWindow`, rotates toward `autoTargetProvider`, instantiates `Hurtbox` under `spawnPoint`, and triggers pooled `SlashVFXPool` ribbons synced to `BoonStatModifiers.GetAttackSpeedMultiplier()` (stopped on death via `StopActiveSlashVfx()`).
- `PlayerRangedCombat`: holds `AltAttack` to charge over `chargedAttackDuration`, renders `aimLineRenderer` / `aimGhostLineRenderer`, zooms `CinemachineCamera.Lens.OrthographicSize`, and fires `rangedAttackPrefab` on release (cancelled if player dashes).
- `PlayerAutoTargeting`: `Physics.OverlapSphere` on `enemyLayer`, filters `Obstacles` via `Physics.Linecast`, prioritizes aim cone (`targetConeThreshold`), distance (`targetDistanceTolerance`), then lowest `Enemy.CurrentHealth`.

Citations: `Assets/Scripts/Player/PlayerMeleeCombat.cs:8-165`, `Assets/Scripts/Player/PlayerRangedCombat.cs:6-223`, `Assets/Scripts/Player/PlayerAutoTargeting.cs:6-99`

## Connected to

- **owns:** spawns [hurtbox.md](../combat/hurtbox.md) instances and triggers [slash-ribbon-vfx.md](../combat/slash-ribbon-vfx.md) ribbons
- **owned-by:** [player-facade.md](player-facade.md)
- **joins:** [enemy.md](../combat/enemy.md) (`PlayerAutoTargeting` checks `Enemy.CurrentHealth`), [boss-attack-hitbox.md](../boss-cindaku/boss-attack-hitbox.md) (spawned `Hurtbox` parries `isParryable` boss hitboxes)
- **looks-like-but-is-not:** `Hurtbox` (projectile/swing hitbox spawned by combat, not the combat controller itself)

## If you change this

- **Hits:** [hurtbox.md](../combat/hurtbox.md), [slash-ribbon-vfx.md](../combat/slash-ribbon-vfx.md), [player-facade.md](player-facade.md), [damage-and-stagger.md](../../processes/damage-and-stagger.md)
- **Does not hit:** [save-system.md](../progression-flow/save-system.md), [menus.md](../progression-flow/menus.md)

## Surfaces

| Surface | Role |
|---|---|
| `Player.Update` / `FixedUpdate` | Calls `TickRanged`, `TickComboReset`, `FixedTickMelee` |
| `Player.prefab` | Assigns `ComboStep` `Hurtbox` prefabs, `LineRenderer`s, `CinemachineCamera` |

## See

- Source: [PlayerMeleeCombat.cs](../../../Assets/Scripts/Player/PlayerMeleeCombat.cs)
- Source: [PlayerRangedCombat.cs](../../../Assets/Scripts/Player/PlayerRangedCombat.cs)
- Source: [PlayerAutoTargeting.cs](../../../Assets/Scripts/Player/PlayerAutoTargeting.cs)
