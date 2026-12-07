---
type: object
cluster: combat
universe: live
status: verified
verified_date: 2026-12-07
verified_ref: refactor/cindaku-boss
entity: Assets/Scripts/Interfaces/IDamageable.cs
description: Shared damage payload struct (DamageInfo) and receiver interface (IDamageable)
---

# Damage Contract (`IDamageable`, `DamageInfo`)

Defines the single polymorphic damage contract (`IDamageable.TakeDamage(DamageInfo)`) shared across Player, Enemy, and Boss Cindaku.

## Why this shape

A minimal interface + value-type `DamageInfo` decouples hitboxes (`Hurtbox`, `BossAttackHitbox`) from concrete receiver types (`Player`, `PlayerHealth`, `Enemy`, `CindakuHealth`).

## Shape

- `DamageInfo`: `float damage`, `float knockbackForce`, `Vector3 hitDirection`, `GameObject attacker`, `bool isCritical`, `float stunDuration`, `float slowDuration`, `float slowMultiplier`, `bool isRanged`.
- `IDamageable`: `void TakeDamage(DamageInfo damageInfo)`.

Citations: `Assets/Scripts/Interfaces/IDamageable.cs:2-17`

## Connected to

- **owns:** none
- **owned-by:** none (shared interface)
- **joins:** [player-facade.md](../player/player-facade.md), [player-health-death.md](../player/player-health-death.md), [enemy.md](enemy.md), [cindaku-health.md](../boss-cindaku/cindaku-health.md), [hurtbox.md](hurtbox.md), [boss-attack-hitbox.md](../boss-cindaku/boss-attack-hitbox.md)
- **looks-like-but-is-not:** `BossHitboxData` (configures boss hitbox properties including `isParryable`, whereas `DamageInfo` is the runtime hit payload)

## If you change this

- **Hits:** Every `IDamageable` implementer and every hitbox caller (`Hurtbox`, `BossAttackHitbox`, `PlayerHealth` contact damage)
- **Does not hit:** `EnemySpawner`, `SaveSystem`, menus, scene navigation

## Surfaces

| Surface | Role |
|---|---|
| `Player`, `PlayerHealth`, `Enemy`, `CindakuHealth`, `CindakuPhantom` | Implement `IDamageable` |
| `Hurtbox`, `BossAttackHitbox`, `PlayerHealth.HandleEnemyContact` | Construct and send `DamageInfo` |

## See

- Source: [IDamageable.cs](../../../Assets/Scripts/Interfaces/IDamageable.cs)
