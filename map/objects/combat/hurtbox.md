---
type: object
cluster: combat
universe: live
status: verified
verified_date: 2026-12-07
verified_ref: refactor/cindaku-boss
entity: Assets/Scripts/Hurtbox.cs
description: Player melee/ranged attack hitbox prefab driver (not a damage receiver)
---

# Hurtbox (`Hurtbox`)

Player attack hitbox component (despite the name "Hurtbox") spawned by `PlayerMeleeCombat` and `PlayerRangedCombat` to move forward, filter by `targetMask`, and deal `DamageInfo` once per `IDamageable` target.

## Why this shape

An isolated kinematic `Rigidbody` stops child collider events from bubbling up to the `Player`'s `Rigidbody`. `HashSet<IDamageable> hitTargets` prevents hitting the same target twice in one swing or projectile.

## Shape

- `[RequireComponent(typeof(Collider))]` and `[RequireComponent(typeof(Rigidbody))]` (`isKinematic = true`, `useGravity = false`).
- `ConfigureAttack(HurtboxAttackType, bool comboFinisher, Action<int> finishedCallback)` sets `AttackType` (`Melee`, `Ranged`, `Other`), finisher AoE eligibility, and hit-count callback.
- `Initialize(GameObject attacker, Vector3 direction)` applies boon speed, pierce, and lifetime scaling, then schedules `Destroy(gameObject, lifetime)`.
- `Update()` moves along `Vector3.forward * speed * Time.deltaTime`.
- `OnTriggerEnter` checks `targetMask`, computes boon-modified damage, crit, and backstab, sets `isRanged = attackType == HurtboxAttackType.Ranged`, and calls `damageable.TakeDamage(info)` once per target.

Citations: `Assets/Scripts/Hurtbox.cs:7-146`

## Connected to

- **owns:** none
- **owned-by:** spawned by [player-combat.md](../player/player-combat.md)
- **joins:** [damage-contract.md](damage-contract.md), [boss-attack-hitbox.md](../boss-cindaku/boss-attack-hitbox.md) (`BossAttackHitbox.OnTriggerEnter` detects `Hurtbox` to trigger parry-break)
- **looks-like-but-is-not:** `BossAttackHitbox` (boss attack hitbox; `Hurtbox` is the player's attack hitbox)

## If you change this

- **Hits:** [player-combat.md](../player/player-combat.md), [boss-attack-hitbox.md](../boss-cindaku/boss-attack-hitbox.md) (parry check uses `GetComponentInParent<Hurtbox>()`), `Assets/Prefabs/Hurtbox/*.prefab`
- **Does not hit:** [enemy-spawner.md](enemy-spawner.md), [save-system.md](../progression-flow/save-system.md)

## Surfaces

| Surface | Role |
|---|---|
| `Hurtbox_Diagonal1/2`, `Hurtbox_Horizontal`, `Hurtbox_Vertical`, `Hurtbox_Projectile` | Prefab variants configured with damage, speed, lifetime, and `targetMask` |
| `BossAttackHitbox` | Checks `other.GetComponentInParent<Hurtbox>()` for parry-break |

## See

- Source: [Hurtbox.cs](../../../Assets/Scripts/Hurtbox.cs)
- Prefab: [Hurtbox_Horizontal.prefab](../../../Assets/Prefabs/Hurtbox/Hurtbox_Horizontal.prefab)
- Prefab: [Hurtbox_Projectile.prefab](../../../Assets/Prefabs/Hurtbox/Hurtbox_Projectile.prefab)
