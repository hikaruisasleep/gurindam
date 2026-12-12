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

Both melee strikes and ranged shots spawn `Hurtbox` prefabs with `Initialize(gameObject, dir)`. This unifies damage delivery in one collision component while keeping melee combo state separate from ranged charge and camera zoom state.

## Shape

- `PlayerMeleeCombat`: cycles `normalAttackCombo` (`ComboStep[]`), resets after `comboResetDelay`, buffers `inputBufferWindow`, rotates toward `autoTargetProvider`, spawns `Hurtbox` under `spawnPoint`, and plays pooled `SlashVFXPool` ribbons synced to `BoonStatModifiers.GetAttackSpeedMultiplier()` (stopped on death via `StopActiveSlashVfx()`).
- `PlayerRangedCombat`: holds `AltAttack` to charge over `chargedAttackDuration`, draws `aimLineRenderer` / `aimGhostLineRenderer`, zooms `CinemachineCamera.Lens.OrthographicSize`, and fires `rangedAttackPrefab` on release (cancelled if the player dashes).
- `PlayerAutoTargeting`: runs `Physics.OverlapSphere` on `enemyLayer`, filters `Obstacles` with `Physics.Linecast`, and ranks targets by aim cone (`targetConeThreshold`), distance (`targetDistanceTolerance`), and lowest `Enemy.CurrentHealth`.

Citations: `Assets/Scripts/Player/PlayerMeleeCombat.cs:8-165`, `Assets/Scripts/Player/PlayerRangedCombat.cs:6-223`, `Assets/Scripts/Player/PlayerAutoTargeting.cs:6-99`

## Connected to

- **owns:** spawns [hurtbox.md](../combat/hurtbox.md) instances and triggers [slash-ribbon-vfx.md](../combat/slash-ribbon-vfx.md) ribbons
- **owned-by:** [player-facade.md](player-facade.md)
- **joins:** [enemy.md](../combat/enemy.md) (`PlayerAutoTargeting` reads `Enemy.CurrentHealth`), [boss-attack-hitbox.md](../boss-cindaku/boss-attack-hitbox.md) (spawned `Hurtbox` parries `isParryable` boss hitboxes)
- **looks-like-but-is-not:** `Hurtbox` (projectile/swing hitbox spawned by combat, not the combat controller)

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
