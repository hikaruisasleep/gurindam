---
type: object
cluster: boss-cindaku
universe: live
status: verified
verified_date: 2026-12-07
verified_ref: feat/enemy-ai-spawner-boss
entity: Assets/Scripts/Boss/Cindaku/BossAttackHitbox.cs
description: Polarity-aware boss hitbox (BossAttackHitbox, BossHitboxData) and deterministic TelegraphHitboxSpawner
---

# Boss Attack Hitbox & Telegraph (`BossAttackHitbox`, `BossHitboxData`, `TelegraphHitboxSpawner`)

Implements polarity-aware boss attack hitboxes (`isParryable` vs unparryable) and deterministic, cancellable ground-telegraph timers (`TelegraphShape`: `Line`, `Cone`, `Crescent`, `Circle`) with `parryLeadIn` support.

## Why this shape

`CindakuBoss` ticks `TelegraphHitboxSpawner` deterministically with ref-counted parry windows (`HasActiveParryWindow`), `MaterialPropertyBlock` tinting, and `CindakuObjectUtility.SafeDestroy`. This removes coroutine leaks, EditMode `Destroy` errors, and `GameObject.Find("Spawner")` coupling.

## Shape

- `BossHitboxData`: `[Serializable]` struct with `isParryable`, `damage`, `knockbackForce`, `activeDuration`, and `speed`.
- `BossAttackHitbox`: trigger collider + kinematic `Rigidbody` with deterministic `Tick(dt)` lifetime and `Cancel()`. If `isParryable && other.GetComponentInParent<Hurtbox>() != null`, it calls `TryParry()` (fires `onParriedCallback` and destroys the hitbox); otherwise it damages `IDamageable` matching `targetMask` once.
- `TelegraphHitboxSpawner`: spawns a greybox primitive (`Cube`/`Cylinder`, collider removed) with `MaterialPropertyBlock`. It opens a ref-counted parry window at `anticipationDuration - parryLeadIn` for parryable attacks; `CancelAll()` clears all pending telegraphs and active hitboxes.

Citations: `Assets/Scripts/Boss/Cindaku/BossHitboxData.cs:10-26`, `Assets/Scripts/Boss/Cindaku/BossAttackHitbox.cs:13-163`, `Assets/Scripts/Boss/Cindaku/TelegraphHitboxSpawner.cs:11-263`

## Connected to

- **owns:** pending telegraphs and spawned `BossAttackHitbox` instances
- **owned-by:** Cindaku boss GameObject & `Cindaku_GreyboxHitbox.prefab`
- **joins:** [hurtbox.md](../combat/hurtbox.md) (parry detection), [damage-contract.md](../combat/damage-contract.md), [cindaku-state-machine.md](cindaku-state-machine.md), [cindaku-phases.md](cindaku-phases.md)
- **looks-like-but-is-not:** `Hurtbox` (player's attack hitbox)

## If you change this

- **Hits:** [cindaku-phases.md](cindaku-phases.md), [cindaku-state-machine.md](cindaku-state-machine.md), [damage-and-stagger.md](../../processes/damage-and-stagger.md), `Cindaku_GreyboxHitbox.prefab`
- **Does not hit:** [enemy.md](../combat/enemy.md), [save-system.md](../progression-flow/save-system.md)

## Surfaces

| Surface | Role |
|---|---|
| `Cindaku_GreyboxHitbox.prefab` | Prefab hosting `BossAttackHitbox` |
| `CindakuBoss`, `ICindakuAttack` modules | Pass `BossHitboxData` to `SpawnTelegraph` or `Initialize` |

## See

- Source: [BossAttackHitbox.cs](../../../Assets/Scripts/Boss/Cindaku/BossAttackHitbox.cs)
- Source: [BossHitboxData.cs](../../../Assets/Scripts/Boss/Cindaku/BossHitboxData.cs)
- Source: [TelegraphHitboxSpawner.cs](../../../Assets/Scripts/Boss/Cindaku/TelegraphHitboxSpawner.cs)
- Prefab: [Cindaku_GreyboxHitbox.prefab](../../../Assets/Prefabs/Boss/Cindaku/Cindaku_GreyboxHitbox.prefab)
