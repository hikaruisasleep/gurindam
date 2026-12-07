---
type: object
cluster: combat
universe: live
status: verified
verified_date: 2026-12-06
verified_ref: 7e42ff5
entity: Assets/Scripts/Enemy.cs
description: Standard enemy chase AI/health and screen-flash/camera-shake hit feedback
---

# Enemy & Hit Feedback (`Enemy`, `DamageFeedbackEffects`)

Basic chase enemy implementing `IDamageable` (`Enemy`), paired with UI screen-flash and camera-shake feedback (`DamageFeedbackEffects`) that listens to `Player.onTakeDamage`.

## Why this shape

`Enemy` keeps common-enemy combat minimal (direct chase in `FixedUpdate`, knockback suspension timer, red flash on hit, `Destroy` on 0 HP), while `DamageFeedbackEffects` auto-subscribes to `Player` so damage juice works across scenes without per-enemy wiring.

## Shape

- `Enemy`: caches `Player` transform on `Start()`; `TakeDamage` decrements `currentHealth`, flashes `modelRenderer`, applies `Impulse` knockback while setting `knockbackTimer`, and calls `Destroy(gameObject)` at `<= 0`.
- `DamageFeedbackEffects`: auto-binds `Camera.main` and `Player.onTakeDamage` on `Start()`, unbinds on `OnDestroy()`, and runs `FlashRoutine` + `ShakeRoutine` coroutines.

Citations: `Assets/Scripts/Enemy.cs:4-118`, `Assets/Scripts/DamageFeedbackEffects.cs:5-147`

## Connected to

- **owns:** none
- **owned-by:** spawned by [enemy-spawner.md](enemy-spawner.md) (`Enemy_Durjana.prefab`, `Enemy_Goblin.prefab`)
- **joins:** [damage-contract.md](damage-contract.md), [player-health-death.md](../player/player-health-death.md) (`PlayerHealth` reads `Enemy.contactDamage`), [player-combat.md](../player/player-combat.md) (`PlayerAutoTargeting` reads `Enemy.CurrentHealth`)
- **looks-like-but-is-not:** `CindakuHealth` / `CindakuStateMachine` (boss uses its own state machine and phase notches, not `Enemy.cs`)

## If you change this

- **Hits:** [player-health-death.md](../player/player-health-death.md) (`contactDamage`), [player-combat.md](../player/player-combat.md) (`CurrentHealth`), `Enemy_Durjana.prefab`, `Enemy_Goblin.prefab`
- **Does not hit:** [cindaku-state-machine.md](../boss-cindaku/cindaku-state-machine.md), [save-system.md](../progression-flow/save-system.md)

## Surfaces

| Surface | Role |
|---|---|
| `Enemy_Durjana.prefab`, `Enemy_Goblin.prefab` | Enemy prefab instances |
| `Game UI.prefab` / scene Camera | Hosts `DamageFeedbackEffects` |

## See

- Source: [Enemy.cs](../../../Assets/Scripts/Enemy.cs)
- Source: [DamageFeedbackEffects.cs](../../../Assets/Scripts/DamageFeedbackEffects.cs)
- Prefab: [Enemy_Durjana.prefab](../../../Assets/Prefabs/Enemy_Durjana.prefab)
- Prefab: [Enemy_Goblin.prefab](../../../Assets/Prefabs/Enemy_Goblin.prefab)
